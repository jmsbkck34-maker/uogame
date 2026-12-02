using System;
using System.Collections.Generic;
using Server.Mobiles;
using Server.Network;

namespace Server.Custom.Pets;

/// <summary>
/// Where companions stand and when they run:
/// - any companion (cat, dog, hero) runs off when badly hurt, and comes back once it has recovered;
/// - healer and mage heroes keep behind you when following, and fight from range.
/// Runs at the start of the pet's AI tick; returning true spends that tick.
/// </summary>
public static class CompanionMovement
{
    private const double FleeBelow = 0.25;   // start running under 25% hits
    private const double SafeAbove = 0.60;   // come back at 60%
    private const int FleeMaxMs = 25000;     // never run for more than this
    private const int FleeCooldownMs = 15000; // after coming back, fight at least this long before running again
    public const int CasterRange = 6;

    private sealed class FleeState
    {
        public Mobile Threat;
        public long Until;
    }

    private static readonly Dictionary<BaseCreature, FleeState> _fleeing = new();
    private static readonly Dictionary<BaseCreature, long> _cooldown = new();
    private static readonly Dictionary<BaseCreature, long> _nextKite = new();
    private static readonly Dictionary<BaseCreature, long> _nextAggro = new();
    private static readonly Dictionary<BaseCreature, long> _nextChase = new();

    private static readonly (int X, int Y)[] Offsets =
        { (0, -1), (1, -1), (1, 0), (1, 1), (0, 1), (-1, 1), (-1, 0), (-1, -1) };

    public static bool Applies(BaseCreature c) =>
        c is { Controlled: true, IsDeadPet: false, Deleted: false } && (Companions.IsCompanion(c) || c is HeroCompanion);

    public static bool IsFleeing(BaseCreature c) => c != null && _fleeing.ContainsKey(c);

    // Heroes that fight from range: healer, mage and archer. They stay behind you and keep their distance.
    public static bool IsCaster(BaseCreature c) => c is HeroCompanion { Role: HeroRole.Healer or HeroRole.Mage or HeroRole.Archer };

    /// <summary>
    /// A cat, dog or chicken on Follow or Guard goes after a monster that is fleeing from a fight with its owner
    /// (or with the pet) and keeps after it until it dies, escapes out of sight, or the owner gives another order.
    /// </summary>
    private static bool ChaseFleeing(BaseCreature c, Mobile owner)
    {
        // A chase that runs too far from the owner is called off: back to following.
        if (c.ControlOrder == OrderType.Attack && !c.InRange(owner, 20))
        {
            c.Combatant = null;
            c.ControlTarget = owner;
            c.ControlOrder = OrderType.Follow;
            return false;
        }

        if (c.ControlOrder is not (OrderType.Follow or OrderType.Guard) || !owner.Alive || !c.InRange(owner, 12))
        {
            return false;
        }

        if (c.Combatant is Mobile current && !current.Deleted && current.Alive)
        {
            return false;
        }

        BaseCreature best = null;
        var bestDist = int.MaxValue;
        foreach (var m in c.GetMobilesInRange(12))
        {
            if (m is not BaseCreature foe || foe == c || foe.Controlled || foe.Summoned && foe.SummonMaster != null ||
                !foe.Alive || foe.Deleted || foe.Hidden || foe.Blessed || foe.AIObject?.Action != ActionType.Flee ||
                !FoughtWith(foe, owner, c) || !c.InLOS(foe))
            {
                continue;
            }

            var dist = (int)c.GetDistanceToSqrt(foe);
            if (dist < bestDist)
            {
                best = foe;
                bestDist = dist;
            }
        }

        if (best == null)
        {
            return false;
        }

        c.IssueOrder(OrderType.Attack, null, best);
        c.PublicOverheadMessage(MessageType.Regular, 0x3B2, false, "*gives chase*");
        return true;
    }

    private static bool FoughtWith(Mobile foe, Mobile owner, Mobile pet)
    {
        foreach (var a in foe.Aggressors)
        {
            if (a.Attacker == owner || a.Attacker == pet)
            {
                return true;
            }
        }

        foreach (var a in foe.Aggressed)
        {
            if (a.Defender == owner || a.Defender == pet)
            {
                return true;
            }
        }

        return foe.Combatant == owner || foe.Combatant == pet;
    }

    /// <summary>Called by BaseAI.Obey before the pet's orders run.</summary>
    public static bool Tick(BaseCreature c, BaseAI ai)
    {
        try
        {
            return TickInner(c, ai);
        }
        catch (Exception e)
        {
            Console.WriteLine($"CompanionMovement: {e}");
            _fleeing.Remove(c);
            return false;
        }
    }

    private static bool TickInner(BaseCreature c, BaseAI ai)
    {
        if (!Applies(c) || c.Map == null || c.Map == Map.Internal || c.ControlMaster is not { } owner)
        {
            _fleeing.Remove(c);
            _nextKite.Remove(c);
            _cooldown.Remove(c);
            _nextAggro.Remove(c);
            _nextChase.Remove(c);
            return false;
        }

        var now = Core.TickCount;

        // Companions never hold aggro: whatever targets them turns on their owner instead.
        if (Companions.IsCompanion(c) && now >= _nextAggro.GetValueOrDefault(c))
        {
            _nextAggro[c] = now + 400;
            PassAggro(c, owner);
        }

        if (_fleeing.TryGetValue(c, out var st))
        {
            if (c.Hits >= c.HitsMax * SafeAbove || now >= st.Until || c.ControlOrder == OrderType.Stay)
            {
                EndFlee(c, owner, now);
                return false;
            }

            Flee(c, ai, owner, st);
            return true;
        }

        if (ShouldStartFlee(c, now))
        {
            StartFlee(c, owner, now);
            Flee(c, ai, owner, _fleeing[c]);
            return true;
        }

        // Companions: a monster that fought you or the pet and is now running away gets chased down.
        if (Companions.IsCompanion(c) && now >= _nextChase.GetValueOrDefault(c))
        {
            _nextChase[c] = now + 500;
            if (ChaseFleeing(c, owner))
            {
                return false; // the Attack order runs this tick
            }
        }

        // Companions: now and then, run off to play with a rat, a chicken... (CompanionPlay).
        if (Companions.IsCompanion(c))
        {
            return CompanionPlay.Tick(c, owner, now, (d, run) => Step(c, ai, d, run));
        }

        if (!IsCaster(c))
        {
            return false;
        }

        c.RangeFight = CasterRange;

        // In a fight: back off when something gets close (the mage AI then casts from range).
        if (c.Combatant is Mobile foe && !foe.Deleted && foe.Alive && foe.Map == c.Map)
        {
            if (c.InRange(foe, 2) && !c.Paralyzed && !c.Frozen && now >= _nextKite.GetValueOrDefault(c))
            {
                _nextKite[c] = now + 1200; // a step, then a chance to cast
                return Step(c, ai, Opposite(c.GetDirectionTo(foe)), true);
            }

            return false;
        }

        // Following: stay a few steps behind you, not at your elbow.
        if (c.ControlOrder is OrderType.Follow && c.ControlTarget == owner && c.InRange(owner, 12) && c.Map == owner.Map)
        {
            var back = c is HeroCompanion { Role: HeroRole.Healer } ? 2 : 3;
            var (dx, dy) = Offsets[(int)Opposite(owner.Direction & Direction.Mask)];
            var spot = new Point2D(owner.X + dx * back, owner.Y + dy * back);
            var dist = Math.Max(Math.Abs(c.X - spot.X), Math.Abs(c.Y - spot.Y));
            if (dist <= 0)
            {
                c.Direction = owner.Direction & Direction.Mask;
                return true;
            }

            // Let the normal follow handle long distances; here we just settle into place.
            if (!c.InRange(owner, 7))
            {
                return false;
            }

            var dir = c.GetDirectionTo(spot.X, spot.Y);
            return Step(c, ai, dir, dist > 2 || owner.Direction.HasFlag(Direction.Running)) ||
                   c.InRange(spot, 1); // blocked next to the spot: good enough, don't crowd you
        }

        return false;
    }

    /// <summary>Monsters fighting the pet (because it attacked first, or they picked it) go for the owner.</summary>
    private static void PassAggro(BaseCreature pet, Mobile owner)
    {
        if (!owner.Alive || owner.Deleted || owner.Hidden || owner.Map != pet.Map || owner.Blessed)
        {
            return;
        }

        void Redirect(Mobile m)
        {
            if (m is BaseCreature { Controlled: false, Summoned: false, Deleted: false, Alive: true } bc && bc.Combatant == pet &&
                bc.Map == owner.Map && bc.InRange(owner, 18) && bc.CanBeHarmful(owner, false))
            {
                bc.Combatant = owner;
                bc.Warmode = true;
            }
        }

        foreach (var info in pet.Aggressors)
        {
            Redirect(info.Attacker);
        }

        foreach (var info in pet.Aggressed)
        {
            Redirect(info.Defender);
        }
    }

    // ------------------------------------------------------------------ invisibility while it runs

    private static readonly HashSet<BaseCreature> _veiled = new();

    public static bool IsVeiled(BaseCreature c) => _veiled.Contains(c);
    private static readonly Dictionary<HeroCompanion, long> _nextVeil = new();
    private const int VeilCooldownMs = 45000;
    private const int VeilMs = 20000;

    private static void CoverRetreat(BaseCreature fleeing, Mobile owner)
    {
        if (fleeing.Deleted || !_fleeing.ContainsKey(fleeing) || owner is not PlayerMobile pm ||
            HeroCompanion.Of(pm) is not { Role: HeroRole.Healer or HeroRole.Mage } hero ||
            hero.Deleted || hero.IsDeadPet || !hero.Alive || hero.Map != fleeing.Map || !hero.InRange(fleeing, 12) ||
            hero.Paralyzed || hero.Frozen || Core.TickCount < _nextVeil.GetValueOrDefault(hero))
        {
            return;
        }

        _nextVeil[hero] = Core.TickCount + VeilCooldownMs;
        hero.Direction = hero.GetDirectionTo(fleeing);
        hero.Say("An Lor Xen");
        hero.Animate(17, 7, 1, true, false, 0); // casting

        Timer.DelayCall(TimeSpan.FromSeconds(1.0), () =>
        {
            if (fleeing.Deleted || !fleeing.Alive || fleeing.IsDeadPet)
            {
                return;
            }

            Effects.SendLocationParticles(
                Server.Items.EffectItem.Create(new Point3D(fleeing.X, fleeing.Y, fleeing.Z + 16), fleeing.Map, Server.Items.EffectItem.DefaultDuration),
                0x376A, 10, 15, 5045);
            fleeing.PlaySound(0x3C4);
            fleeing.Combatant = null;
            fleeing.Warmode = false;
            fleeing.Hidden = true;
            _veiled.Add(fleeing);
            owner.SendMessage(0x3F, fleeing == hero
                ? $"{hero.Name} vanishes to catch their breath."
                : $"{hero.Name} turns {fleeing.Name} invisible while it recovers.");

            // Monsters that were on it lose it.
            foreach (var info in fleeing.Aggressors)
            {
                if (info.Attacker is BaseCreature { Controlled: false } m && m.Combatant == fleeing)
                {
                    m.Combatant = null;
                }
            }

            Timer.DelayCall(TimeSpan.FromMilliseconds(VeilMs), () =>
            {
                if (_veiled.Remove(fleeing) && fleeing.Hidden && !fleeing.Deleted)
                {
                    fleeing.RevealingAction();
                }
            });
        });
    }

    private static bool ShouldStartFlee(BaseCreature c, long now)
    {
        if (c.Hits >= c.HitsMax * FleeBelow || c.ControlOrder == OrderType.Stay || now < _cooldown.GetValueOrDefault(c))
        {
            return false;
        }

        return c.Combatant != null || c.Aggressors.Count > 0;
    }

    private static void StartFlee(BaseCreature c, Mobile owner, long now)
    {
        var threat = c.Combatant as Mobile ?? c.FindMostRecentDamager(false);
        _fleeing[c] = new FleeState { Threat = threat, Until = now + FleeMaxMs };

        c.Combatant = null;
        c.Warmode = false;
        c.ControlOrder = OrderType.Follow;
        c.ControlTarget = owner;

        var line = c is HeroCompanion
            ? Utility.RandomList("*falls back, badly hurt*", "I need a moment!", "Cover me!")
            : $"*{c.Name} runs off, badly hurt*";
        c.PublicOverheadMessage(MessageType.Emote, 0x22, false, line);
        owner.SendMessage(0x22, $"{c.Name} is badly hurt and runs from the fight. Heal it, or it comes back once it recovers.");

        // A healer or mage hero hides it (or itself) with an invisibility spell.
        Timer.DelayCall(TimeSpan.FromSeconds(0.5), () => CoverRetreat(c, owner));
    }

    private static void EndFlee(BaseCreature c, Mobile owner, long now)
    {
        _fleeing.Remove(c);
        if (_veiled.Remove(c) && c.Hidden && !c.Deleted)
        {
            c.RevealingAction(); // out of hiding once it's ready again
        }

        _cooldown[c] = now + FleeCooldownMs;
        if (c.ControlOrder != OrderType.Stay)
        {
            c.ControlOrder = OrderType.Follow;
            c.ControlTarget = owner;
        }

        if (c.Hits >= c.HitsMax * SafeAbove)
        {
            c.PublicOverheadMessage(MessageType.Emote, 0x3B2, false, $"*{c.Name} is ready again*");
        }
    }

    private static void Flee(BaseCreature c, BaseAI ai, Mobile owner, FleeState st)
    {
        c.Combatant = null;
        c.Warmode = false;

        var threat = st.Threat;
        if (threat is { Deleted: false, Alive: true } && threat.Map == c.Map && c.InRange(threat, 12))
        {
            // Away from the threat; if that's blocked, try the two sides.
            var away = Opposite(c.GetDirectionTo(threat));
            if (!Step(c, ai, away, true) && !Step(c, ai, Turn(away, 1), true))
            {
                Step(c, ai, Turn(away, -1), true);
            }

            return;
        }

        // Out of reach: go to you and wait there to be healed.
        if (owner.Map == c.Map && !c.InRange(owner, 2))
        {
            Step(c, ai, c.GetDirectionTo(owner), true);
        }
    }

    private static bool Step(BaseCreature c, BaseAI ai, Direction d, bool run)
    {
        var dir = d & Direction.Mask;
        if (run)
        {
            dir |= Direction.Running;
        }

        return ai.DoMoveImpl(dir, true) is not MoveResult.Blocked;
    }

    private static Direction Opposite(Direction d) => (Direction)(((int)(d & Direction.Mask) + 4) & 7);

    private static Direction Turn(Direction d, int by) => (Direction)(((int)(d & Direction.Mask) + by + 8) & 7);
}
