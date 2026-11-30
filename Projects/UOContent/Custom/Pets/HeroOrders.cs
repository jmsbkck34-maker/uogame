using System;
using System.Collections.Generic;
using Server.Items;
using Server.Mobiles;
using Server.Spells;

namespace Server.Custom.Pets;

/// <summary>
/// Spoken orders for healer and mage heroes, and the hero stepping aside when other players are in the world.
///
/// Say near your hero (healer or mage):
///   "mark this"         it asks for a blank rune; drop one on it and it marks the rune where you stand
///   "recall to &lt;name&gt;"  it recalls you (and your companions) to the rune or runebook entry with that name
///   "gate to &lt;name&gt;"    it opens a gate there for 30 seconds
/// The usual travel rules apply (no recall out of a fight, into a dungeon where not allowed, and so on). It uses the
/// hero's mana: 11 to mark or recall, 40 for a gate.
///
/// Playing with others: while another player is in the world (they joined you, or you joined them), heroes say
/// their help isn't needed, wait in Kaelin's sanctum, and come back when you're on your own again.
/// </summary>
public partial class HeroCompanion
{
    private const string AwayFlag = "heroaway";
    private PlayerMobile _awaitingRune;
    private long _awaitingUntil;
    private long _nextSpell;

    private bool Mystic => _role is HeroRole.Healer or HeroRole.Mage;

    public override bool HandlesOnSpeech(Mobile from) => from == _owner && InRange(from, 14) || base.HandlesOnSpeech(from);

    public override void OnSpeech(SpeechEventArgs e)
    {
        if (!e.Handled && e.Mobile == _owner && Mystic && !IsDeadPet && Alive && Map == _owner.Map && InRange(_owner, 14))
        {
            var said = e.Speech.Trim();
            var lower = said.ToLowerInvariant();
            if (lower is "mark this" or "mark")
            {
                e.Handled = true;
                AskForRune();
                return;
            }

            if (lower.StartsWith("recall to ", StringComparison.Ordinal))
            {
                e.Handled = true;
                CastTravel(said["recall to ".Length..].Trim(), false);
                return;
            }

            if (lower.StartsWith("gate to ", StringComparison.Ordinal))
            {
                e.Handled = true;
                CastTravel(said["gate to ".Length..].Trim(), true);
                return;
            }
        }

        base.OnSpeech(e);
    }

    // ------------------------------------------------------------------ mark

    private void AskForRune()
    {
        if (!SpellHelper.CheckTravel(_owner, TravelCheckType.Mark, out _))
        {
            Say("This place won't hold a mark, I'm afraid.");
            return;
        }

        _awaitingRune = _owner;
        _awaitingUntil = Core.TickCount + 30000;
        Say("Hand me a blank rune and I'll mark this spot.");
    }

    private bool TakeRune(Mobile from, RecallRune rune)
    {
        if (_awaitingRune != from || Core.TickCount > _awaitingUntil)
        {
            Say("A rune? Say \"mark this\" first, where you want it marked.");
            return false;
        }

        _awaitingRune = null;
        if (!SpellHelper.CheckTravel(from, TravelCheckType.Mark, out _))
        {
            Say("This place won't hold a mark, I'm afraid.");
            return false;
        }

        if (!UseMana(11))
        {
            return false;
        }

        Say("Kal Por Ylem");
        Animate(17, 7, 1, true, false, 0);
        rune.Mark(from);
        from.AddToBackpack(rune);
        PlaySound(0x1FA);
        Effects.SendLocationEffect(from.Location, from.Map, 14201, 16);
        from.SendMessage(0x3F, $"{Name} marks the rune here and hands it back.");
        return true;
    }

    // ------------------------------------------------------------------ recall / gate

    private void CastTravel(string name, bool gate)
    {
        if (name.Length == 0)
        {
            Say(gate ? "A gate to where? Say \"gate to\" and the name of a rune." : "Recall to where? Say \"recall to\" and the name of a rune.");
            return;
        }

        if (!Find(_owner, name, out var loc, out var map, out var label))
        {
            Say($"I can't find a rune called \"{name}\" in your runebooks.");
            return;
        }

        if (Core.TickCount < _nextSpell)
        {
            Say("Give me a moment to gather my strength.");
            return;
        }

        if (SpellHelper.CheckCombat(_owner) || Combatant != null)
        {
            Say("Not in the middle of a fight!");
            return;
        }

        var from = gate ? TravelCheckType.GateFrom : TravelCheckType.RecallFrom;
        var to = gate ? TravelCheckType.GateTo : TravelCheckType.RecallTo;
        if (!SpellHelper.CheckTravel(_owner, from, out _) || !SpellHelper.CheckTravel(_owner, map, loc, to, out _))
        {
            Say("The way there is barred to my magic.");
            return;
        }

        if (!UseMana(gate ? 40 : 11))
        {
            return;
        }

        _nextSpell = Core.TickCount + 4000;
        Say(gate ? "Vas Rel Por" : "Kal Ort Por");
        Animate(17, 7, 1, true, false, 0);
        var owner = _owner;
        Timer.DelayCall(TimeSpan.FromSeconds(gate ? 2.0 : 1.5), () =>
        {
            if (Deleted || owner?.Deleted != false || !owner.Alive || SpellHelper.CheckCombat(owner))
            {
                return;
            }

            if (gate)
            {
                var spot = Prologue.PrologueCamp.FindSpot(Map, new Point3D(X + 1, Y, Z), 2);
                var g = new Moongate(loc, map, false) { Hue = 0x48D, Name = $"a gate to {label}" };
                g.MoveToWorld(spot, Map);
                Effects.PlaySound(spot, Map, 0x20E);
                Timer.DelayCall(TimeSpan.FromSeconds(30), () =>
                {
                    if (!g.Deleted)
                    {
                        g.Delete();
                    }
                });
                owner.SendMessage(0x3F, $"{Name} opens a gate to {label}. It closes in 30 seconds.");
            }
            else
            {
                BaseCreature.TeleportPets(owner, loc, map);
                owner.PlaySound(0x1FC);
                owner.MoveToWorld(loc, map);
                owner.PlaySound(0x1FC);
                owner.SendMessage(0x3F, $"{Name} recalls you to {label}.");
            }
        });
    }

    private bool UseMana(int cost)
    {
        if (Mana < cost)
        {
            Say("My mana is spent. Give me a little while.");
            return false;
        }

        Mana -= cost;
        return true;
    }

    /// <summary>A marked rune or runebook entry in the owner's pack whose name matches (exact first, then partial).</summary>
    private static bool Find(PlayerMobile pm, string name, out Point3D loc, out Map map, out string label)
    {
        loc = Point3D.Zero;
        map = null;
        label = null;
        var candidates = new List<(string Desc, Point3D Loc, Map Map)>();
        if (pm.Backpack == null)
        {
            return false;
        }

        foreach (var book in pm.Backpack.FindItemsByType<Runebook>())
        {
            foreach (var entry in book.Entries)
            {
                if (entry.Map != null && entry.Map != Map.Internal)
                {
                    candidates.Add((entry.Description ?? "", entry.Location, entry.Map));
                }
            }
        }

        foreach (var rune in pm.Backpack.FindItemsByType<RecallRune>())
        {
            if (rune.Marked && rune.TargetMap != null)
            {
                candidates.Add((rune.Description ?? "", rune.Target, rune.TargetMap));
            }
        }

        var wanted = name.Trim();
        foreach (var exact in new[] { true, false })
        {
            foreach (var (desc, l, m) in candidates)
            {
                if (exact ? desc.Equals(wanted, StringComparison.OrdinalIgnoreCase) :
                        desc.Contains(wanted, StringComparison.OrdinalIgnoreCase))
                {
                    loc = l;
                    map = m;
                    label = desc.Length > 0 ? desc : wanted;
                    return true;
                }
            }
        }

        return false;
    }

    // ------------------------------------------------------------------ stepping aside when others are here

    public static void Initialize()
    {
        Timer.DelayCall(TimeSpan.FromSeconds(15), TimeSpan.FromSeconds(10), () =>
        {
            try
            {
                CheckCompany();
            }
            catch (Exception e)
            {
                Console.WriteLine($"HeroCompanion: {e}");
            }
        });
    }

    private static void CheckCompany()
    {
        var players = 0;
        foreach (var ns in Network.NetState.Instances)
        {
            if (ns.Mobile is PlayerMobile { AccessLevel: AccessLevel.Player })
            {
                players++;
            }
        }

        foreach (var h in new List<HeroCompanion>(_byOwner.Values))
        {
            if (h.Deleted || h._owner == null || h._owner.Deleted)
            {
                continue;
            }

            var away = ShardData.HasFlag(h._owner, AwayFlag);
            if (players >= 2 && !away)
            {
                StepAside(h);
            }
            else if (players < 2 && away)
            {
                ComeBack(h);
            }
        }
    }

    public static bool IsAway(PlayerMobile pm) => ShardData.HasFlag(pm, AwayFlag);

    private static void StepAside(HeroCompanion h)
    {
        ShardData.SetFlag(h._owner, AwayFlag);
        h.Unsummon();
        h.Combatant = null;
        h.Warmode = false;
        h.ControlOrder = OrderType.Stay;
        if (h.Map != null && h.Map != Map.Internal)
        {
            h.Say("I see my help is not needed right now. I'll wait with Kaelin.");
            Effects.SendLocationParticles(EffectItem.Create(h.Location, h.Map, EffectItem.DefaultDuration), 0x3728, 10, 10, 2023);
        }

        var spot = Prologue.PrologueCamp.FindSpot(Map.Felucca, new Point3D(Prologue.KaelinSanctum.KaelinSpot.X + 2,
            Prologue.KaelinSanctum.KaelinSpot.Y + 1, Prologue.KaelinSanctum.KaelinSpot.Z), 3);
        h.Home = spot;
        h.MoveToWorld(spot, Map.Felucca);
        h._owner.SendMessage(0x3F, $"{h.Name} waits in Kaelin's sanctum while other adventurers are with you.");
    }

    private static void ComeBack(HeroCompanion h)
    {
        foreach (var _ in ShardData.TakeFlagsWithPrefix(h._owner, AwayFlag))
        {
        }

        h.ControlOrder = OrderType.Follow;
        h.ControlTarget = h._owner;
        if (h._owner.NetState != null)
        {
            Call(h._owner, false);
            h.Say("Kaelin says you could use a hand again. Here I am.");
        }
    }

    // Recall runes dropped on the hero: the "mark this" answer.
    private bool OnDropRune(Mobile from, Item dropped) =>
        dropped is RecallRune rune && from == _owner && Mystic && TakeRune(from, rune);
}
