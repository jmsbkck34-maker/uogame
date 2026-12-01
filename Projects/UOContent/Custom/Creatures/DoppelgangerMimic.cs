using System;
using System.Collections.Generic;
using ModernUO.Serialization;
using Server.Mobiles;

namespace Server.Custom.Creatures;

/// <summary>
/// Shard custom: the Doppleganger becomes a copy of the player it sees - body, skin, hair, name and a look-alike
/// of everything they wear (MimicCopy pieces: can't be taken, never dropped, gone when it dies). It picks its
/// combatant if that's a player, otherwise the nearest player in sight, and switches when that changes.
/// Before it has seen anyone it stands in as a plain Archmage (CreatureModels).
/// </summary>
public static class DoppelgangerMimic
{
    private const int Range = 12;
    private static readonly TimeSpan CheckEvery = TimeSpan.FromSeconds(2);
    private static readonly Dictionary<Mobile, (Mobile Target, DateTime Next)> _state = new();

    public static bool IsCopying(Mobile m) => _state.TryGetValue(m, out var s) && s.Target != null;

    /// <summary>Called from the Doppleganger's OnThink.</summary>
    public static void Think(BaseCreature dop)
    {
        if (dop.Deleted || !dop.Alive || dop.Map == null || dop.Map == Map.Internal)
        {
            return;
        }

        _state.TryGetValue(dop, out var s);
        if (Core.Now < s.Next)
        {
            return;
        }

        var target = PickTarget(dop);
        _state[dop] = (target ?? s.Target, Core.Now + CheckEvery);
        if (target != null && target != s.Target)
        {
            Copy(dop, target);
        }
    }

    private static PlayerMobile PickTarget(BaseCreature dop)
    {
        if (dop.Combatant is PlayerMobile c && c.Alive && c.AccessLevel == AccessLevel.Player && dop.InRange(c, Range))
        {
            return c;
        }

        PlayerMobile best = null;
        var bestDist = double.MaxValue;
        foreach (var m in dop.GetMobilesInRange(Range))
        {
            if (m is PlayerMobile pm && pm.Alive && !pm.Hidden && pm.AccessLevel == AccessLevel.Player && dop.InLOS(pm))
            {
                var d = dop.GetDistanceToSqrt(pm);
                if (d < bestDist)
                {
                    best = pm;
                    bestDist = d;
                }
            }
        }

        return best;
    }

    private static bool Copyable(Layer layer) => layer switch
    {
        Layer.Invalid or Layer.Backpack or Layer.Bank or Layer.Mount or Layer.Hair or Layer.FacialHair or
            Layer.ShopBuy or Layer.ShopResale or Layer.ShopSell => false,
        _ => (int)layer < (int)Layer.Mount || layer == Layer.Talisman
    };

    public static void Copy(BaseCreature dop, Mobile who)
    {
        Strip(dop);

        dop.Body = who.Body;
        dop.Hue = who.Hue;
        dop.Female = who.Female;
        dop.Name = who.Name;
        dop.HairItemID = who.HairItemID;
        dop.HairHue = who.HairHue;
        dop.FacialHairItemID = who.FacialHairItemID;
        dop.FacialHairHue = who.FacialHairHue;

        foreach (var item in who.Items.ToArray())
        {
            if (Copyable(item.Layer) && dop.FindItemOnLayer(item.Layer) == null)
            {
                dop.EquipItem(new MimicCopy(item));
            }
        }

        dop.PublicOverheadMessage(MessageType.Regular, 0x3B2, false, "*its shape ripples and becomes yours*");
    }

    /// <summary>Removes the look-alike pieces (on death, or before copying someone else).</summary>
    public static void Strip(Mobile dop)
    {
        foreach (var item in dop.Items.ToArray())
        {
            if (item is MimicCopy)
            {
                item.Delete();
            }
        }
    }

    public static void Forget(Mobile dop) => _state.Remove(dop);
}

/// <summary>A look-alike of something a player wears, worn by a Doppleganger. Not real gear.</summary>
[SerializationGenerator(0, false)]
public partial class MimicCopy : Item
{
    public MimicCopy(Item original) : base(original.ItemID)
    {
        Layer = original.Layer;
        Hue = original.Hue;
        Name = original.Name;
        Movable = false;
        LootType = LootType.Blessed;
    }

    public override bool DisplayLootType => false;

    public override bool OnDragLift(Mobile from) => false;

    [AfterDeserialization]
    private void AfterDeserialization()
    {
        // Only meaningful on a living Doppleganger.
        if (Parent is not Doppleganger)
        {
            Timer.StartTimer(Delete);
        }
    }
}
