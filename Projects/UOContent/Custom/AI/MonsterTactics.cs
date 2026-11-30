using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Server.Items;
using Server.Mobiles;
using Server.Network;

namespace Server.Custom.AI;

/// <summary>
/// Shard custom: wild creatures fight as groups. Works for every creature family (orcs, undead, reptiles, giants,
/// elementals...: the families slayer weapons use), on top of their normal AI.
///
/// - Support casters heal their own kind: a creature with Magery 50+ mends the most hurt ally of its family nearby
///   (under 60% health), with a short chant first.
/// - Leaders hold the group together: when a lord, captain, chieftain, king or warlord dies, its family nearby
///   breaks and flees for a few seconds.
/// - Brutes telegraph a heavy blow: big melee creatures (300+ hit points) now and then rear back, shout, and swing
///   1.5 seconds later. Step out of reach and it misses; stay and it hits for double.
/// Setting: shard.ai.tactics (on). Pets, summons and companions never use these.
/// </summary>
public static class MonsterTactics
{
    private sealed class State
    {
        public long NextHeal;
        public long NextBlow;
    }

    private static readonly ConditionalWeakTable<BaseCreature, State> _state = new();
    private static readonly Dictionary<Type, int> _family = new();
    private static bool _enabled = true;

    public static void Configure() => _enabled = ServerConfiguration.GetOrUpdateSetting("shard.ai.tactics", true);

    /// <summary>The creature's family: the slayer group that slays it, or its own kind.</summary>
    public static int FamilyOf(BaseCreature c)
    {
        var t = c.GetType();
        if (_family.TryGetValue(t, out var f))
        {
            return f;
        }

        f = -1 - (t.GetHashCode() & 0xFFFFFF); // own kind
        var groups = SlayerGroup.Groups;
        for (var i = 0; i < groups.Length; i++)
        {
            if (groups[i].Super?.Slays(c) == true)
            {
                f = i;
                break;
            }

            foreach (var e in groups[i].Entries)
            {
                if (e.Slays(c))
                {
                    f = i;
                    break;
                }
            }

            if (f >= 0)
            {
                break;
            }
        }

        _family[t] = f;
        return f;
    }

    private static bool Wild(BaseCreature c) =>
        c is { Deleted: false, Alive: true, Controlled: false, Summoned: false, IsDeadPet: false } &&
        c.Map != null && c.Map != Map.Internal && c.ControlMaster == null;

    public static bool IsLeader(BaseCreature c)
    {
        var n = c.GetType().Name;
        return n.Contains("Lord") || n.Contains("Captain") || n.Contains("Chieftain") || n.Contains("King") ||
               n.Contains("Warlord") || n.Contains("Leader") || n.Contains("Overseer");
    }

    private static bool IsBrute(BaseCreature c) => c.AI == AIType.AI_Melee && c.HitsMax >= 300;

    /// <summary>Called from BaseCreature.OnThink.</summary>
    public static void Think(BaseCreature c)
    {
        if (!_enabled || c.Combatant == null || !Wild(c))
        {
            return;
        }

        var s = _state.GetValue(c, _ => new State());
        var now = Core.TickCount;

        if (now - s.NextHeal >= 0 && c.Skills.Magery.Value >= 50.0 && c.Mana >= 11 && !c.Paralyzed && c.Spell == null)
        {
            TryHealAlly(c, s, now);
        }

        if (now - s.NextBlow >= 0 && IsBrute(c) && !c.Paralyzed)
        {
            TryHeavyBlow(c, s, now);
        }
    }

    private static void TryHealAlly(BaseCreature c, State s, long now)
    {
        var family = FamilyOf(c);
        BaseCreature best = null;
        var bestRatio = 0.6;
        foreach (var b in c.GetMobilesInRange<BaseCreature>(8))
        {
            if (b == c || !Wild(b) || FamilyOf(b) != family || !c.InLOS(b))
            {
                continue;
            }

            var ratio = (double)b.Hits / Math.Max(1, b.HitsMax);
            if (ratio < bestRatio)
            {
                best = b;
                bestRatio = ratio;
            }
        }

        if (best == null)
        {
            s.NextHeal = now + 2000; // nobody to heal: look again soon
            return;
        }

        s.NextHeal = now + Utility.RandomMinMax(6000, 9000);
        c.Mana -= 11;
        c.PublicOverheadMessage(MessageType.Emote, 0x3B2, false, "*chants a word of mending*");
        var target = best;
        Timer.DelayCall(TimeSpan.FromSeconds(1.5), () =>
        {
            if (!Wild(c) || !Wild(target) || !c.InRange(target, 10))
            {
                return;
            }

            var amount = Math.Clamp(target.HitsMax / 5, 15, 60);
            target.Heal(amount);
            target.FixedParticles(0x376A, 9, 32, 5005, EffectLayer.Waist);
            target.PlaySound(0x1F2);
        });
    }

    private static void TryHeavyBlow(BaseCreature c, State s, long now)
    {
        if (c.Combatant is not Mobile target || !c.InRange(target, 1) || !c.CanBeHarmful(target))
        {
            s.NextBlow = now + 2000;
            return;
        }

        s.NextBlow = now + Utility.RandomMinMax(15000, 25000);
        c.PublicOverheadMessage(MessageType.Emote, 0x22, false, "*rears back for a crushing blow!*");
        c.PlaySound(c.GetAngerSound());
        c.Freeze(TimeSpan.FromSeconds(1.5));
        Timer.DelayCall(TimeSpan.FromSeconds(1.5), () =>
        {
            if (!Wild(c) || target.Deleted || !target.Alive)
            {
                return;
            }

            if (!c.InRange(target, 1) || !c.CanBeHarmful(target) || !c.InLOS(target))
            {
                target.SendMessage(0x3F, "You step clear of the blow.");
                return;
            }

            c.DoHarmful(target);
            var damage = Utility.RandomMinMax(c.DamageMin, c.DamageMax) * 2;
            AOS.Damage(target, c, Math.Max(5, damage), 100, 0, 0, 0, 0);
            target.SendMessage(0x22, "The crushing blow lands!");
            target.PlaySound(0x13C);
        });
    }

    /// <summary>Called from BaseCreature.OnDeath: a fallen leader's family loses heart.</summary>
    public static void OnDeath(BaseCreature c)
    {
        if (!_enabled || c.Controlled || c.Summoned || !IsLeader(c) || c.Map == null)
        {
            return;
        }

        var family = FamilyOf(c);
        var first = true;
        foreach (var b in c.GetMobilesInRange<BaseCreature>(14))
        {
            if (b == c || !Wild(b) || FamilyOf(b) != family || IsLeader(b) || b.Combatant == null && !b.Warmode)
            {
                continue;
            }

            b.BeginFlee(TimeSpan.FromSeconds(Utility.RandomMinMax(8, 12)));
            if (first)
            {
                b.PublicOverheadMessage(MessageType.Emote, 0x3B2, false, "*breaks and runs as its leader falls!*");
                first = false;
            }
        }
    }
}
