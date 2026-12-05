using System;
using System.Collections.Generic;
using Server.Items;
using Server.Mobiles;

namespace Server.Custom.Creatures;

/// <summary>
/// Shard custom: people drawn on the 3D pre-class bodies (1072 male, 1007 female; tools/animforge/build3d.py). The client
/// draws whatever armour they wear as layers in every move, and their real weapon in hand - so these NPCs are dressed in
/// real armour pieces, not painted. Guards (Mobiles/Guards), hero companions (HeroCompanion) and the armoured classes
/// (ShardClasses) use the same bodies. Turn off with shard.npc3d = false (they keep their drawn townsfolk models).
/// </summary>
public static class Human3D
{
    public const int MaleBody = 1072, FemaleBody = 1007;

    public static bool Enabled => ServerConfiguration.GetSetting("shard.npc3d", true);

    public static bool Available => new Body(MaleBody).Type == BodyType.Human;

    /// <summary>
    /// The body for this gender: the hand-drawn figure when it's built and on (shard.classes.drawnFigure; its worn
    /// chest piece or robe picks the drawn outfit in the client), else the 3D body, else the plain human body.
    /// </summary>
    public static int BodyFor(bool female)
    {
        var drawn = female ? Classes.ShardClasses.FemaleDrawnBody : Classes.ShardClasses.DrawnBody;
        if (Enabled && Classes.ShardClasses.DrawnFigure && new Body(drawn).Type == BodyType.Human)
        {
            return drawn;
        }

        return Enabled && Available ? female ? FemaleBody : MaleBody : female ? 0x191 : 0x190;
    }

    public static bool Is3D(int body) =>
        body is MaleBody or FemaleBody or Classes.ShardClasses.DrawnBody or Classes.ShardClasses.FemaleDrawnBody;

    /// <summary>Town guards: Mixamo's castle guard (helm, red tabard), rendered like the 3D bodies (body 1888).</summary>
    public const int GuardBody = 1888;

    public static int GuardBodyFor(bool female) =>
        Enabled && new Body(GuardBody).Type == BodyType.Human ? GuardBody : BodyFor(female);

    // Who gets dressed how. Each piece is a real item the client draws (material from its name, slot from its layer).
    private static readonly Dictionary<Type, Action<BaseCreature>> _outfits = new()
    {
        // whole matched sets: a few odd pieces left them looking like the plain pre-class player (owner, 2 Dec)
        [typeof(OrderGuard)] = m => Full(m, Plate, 0),
        [typeof(ChaosGuard)] = m => Full(m, Plate, 1109), // black plate
    };

    private static readonly Func<Item>[] Leather =
        { () => new LeatherCap(), () => new LeatherChest(), () => new LeatherArms(), () => new LeatherGloves(), () => new LeatherLegs() };
    private static readonly Func<Item>[] Studded =
        { () => new LeatherCap(), () => new StuddedChest(), () => new StuddedArms(), () => new StuddedGloves(), () => new StuddedLegs() };
    private static readonly Func<Item>[] Chain =
        { () => new ChainCoif(), () => new ChainChest(), () => new RingmailArms(), () => new RingmailGloves(), () => new ChainLegs() };
    private static readonly Func<Item>[] Plate =
        { () => new PlateHelm(), () => new PlateChest(), () => new PlateArms(), () => new PlateGloves(), () => new PlateLegs() };
    private static readonly Func<Item>[] Bone =
        { () => new BoneHelm(), () => new BoneChest(), () => new BoneArms(), () => new BoneGloves(), () => new BoneLegs() };

    public static bool Handles(BaseCreature bc) => _outfits.ContainsKey(bc.GetType());

    /// <summary>Puts one of the listed people on the 3D body and dresses them; true if it changed.</summary>
    public static bool Apply(BaseCreature bc)
    {
        if (!Enabled || !Available || !_outfits.TryGetValue(bc.GetType(), out var dress))
        {
            return false;
        }

        if (Is3D(bc.Body))
        {
            // already dressed: only moves between the 3D body and the drawn figure (same armour, other art)
            var want = BodyFor(bc.Female);
            if (bc.Body == want)
            {
                return false;
            }

            bc.Body = want;
            return true;
        }

        bc.Body = BodyFor(bc.Female);
        bc.Hue = 0; // a skin hue would tint the whole drawn body
        dress(bc);
        return true;
    }

    /// <summary>Takes off the armour Apply put on (it can't be moved, so it's never a player's or loot).</summary>
    public static void Undress(BaseCreature m)
    {
        foreach (var item in new List<Item>(m.Items))
        {
            if (item is BaseArmor { Movable: false })
            {
                item.Delete();
            }
        }
    }

    /// <summary>A whole matched set (guards, paladins), optionally dyed.</summary>
    private static void Full(BaseCreature m, Func<Item>[] set, int hue)
    {
        foreach (var make in set)
        {
            Wear(m, make(), hue);
        }
    }

    /// <summary>A few mismatched pieces from the given sets (brigands, savages): each one looks a little different.</summary>
    private static void Mixed(BaseCreature m, int pieces, params Func<Item>[][] sets)
    {
        var slots = new List<int> { 0, 1, 2, 3, 4 };
        for (var i = 0; i < pieces && slots.Count > 0; i++)
        {
            var s = slots[Utility.Random(slots.Count)];
            slots.Remove(s);
            Wear(m, sets[Utility.Random(sets.Length)][s](), 0);
        }
    }

    private static void Wear(BaseCreature m, Item item, int hue)
    {
        var old = m.FindItemOnLayer(item.Layer);
        if (old != null)
        {
            old.Delete(); // trousers under leggings, a shirt under a chest piece: the armour replaces them
        }

        item.Movable = false; // dressing, not loot
        if (hue != 0)
        {
            item.Hue = hue;
        }

        m.AddItem(item);
    }
}
