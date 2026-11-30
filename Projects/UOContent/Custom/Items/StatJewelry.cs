using System;
using ModernUO.Serialization;
using Server.Items;

namespace Server.Custom.Items;

/// <summary>
/// Shard custom: rings and necklaces that raise one stat (Strength, Dexterity or Intelligence) by 1 to 5 while worn.
/// They drop as the jewellery share of magic loot (LootPack, pre-AOS), stronger from stronger monsters; staff can
/// [add StatRing Str 5 / [add StatNecklace Dex 3. A ring and a necklace together give up to +10.
/// </summary>
public static class StatJewelry
{
    public const int MaxBonus = 5;

    public static string StatName(StatType s) => s switch
    {
        StatType.Str => "strength",
        StatType.Dex => "dexterity",
        _            => "intelligence"
    };

    public static StatType RandomStat() => Utility.Random(3) switch
    {
        0 => StatType.Str,
        1 => StatType.Dex,
        _ => StatType.Int
    };

    /// <summary>A random stat ring or necklace with the given bonus (1-5).</summary>
    public static Item Random(int bonus)
    {
        var stat = RandomStat();
        bonus = Math.Clamp(bonus, 1, MaxBonus);
        return Utility.RandomBool() ? new StatRing(stat, bonus) : new StatNecklace(stat, bonus);
    }

    internal static string ModName(Item item) => $"StatJewel{item.Serial}";

    internal static void Apply(Item item, StatType stat, int bonus)
    {
        if (item.Parent is Mobile m && bonus > 0)
        {
            m.RemoveStatMod(ModName(item));
            m.AddStatMod(new StatMod(stat, ModName(item), bonus, TimeSpan.Zero));
        }
    }

    internal static void Remove(Item item, IEntity parent)
    {
        if (parent is Mobile m)
        {
            m.RemoveStatMod(ModName(item));
        }
    }
}

[SerializationGenerator(0, false)]
public partial class StatRing : BaseRing
{
    [SerializableField(0)]
    [SerializedCommandProperty(AccessLevel.GameMaster)]
    private StatType _stat;

    [SerializableField(1)]
    [SerializedCommandProperty(AccessLevel.GameMaster)]
    private int _bonus;

    [Constructible]
    public StatRing() : this(StatJewelry.RandomStat(), Utility.RandomMinMax(1, StatJewelry.MaxBonus))
    {
    }

    [Constructible]
    public StatRing(StatType stat, int bonus) : base(0x108A)
    {
        _stat = stat;
        _bonus = Math.Clamp(bonus, 1, StatJewelry.MaxBonus);
        Hue = stat switch { StatType.Str => 0x21, StatType.Dex => 0x59, _ => 0x5F };
    }

    public override string DefaultName => $"ring of {StatJewelry.StatName(_stat)} +{_bonus}";

    public override void OnAdded(IEntity parent)
    {
        base.OnAdded(parent);
        StatJewelry.Apply(this, _stat, _bonus);
    }

    public override void OnRemoved(IEntity parent)
    {
        base.OnRemoved(parent);
        StatJewelry.Remove(this, parent);
    }

    [AfterDeserialization]
    private void ReapplyBonus() => Timer.DelayCall(() => StatJewelry.Apply(this, _stat, _bonus));
}

[SerializationGenerator(0, false)]
public partial class StatNecklace : BaseNecklace
{
    [SerializableField(0)]
    [SerializedCommandProperty(AccessLevel.GameMaster)]
    private StatType _stat;

    [SerializableField(1)]
    [SerializedCommandProperty(AccessLevel.GameMaster)]
    private int _bonus;

    [Constructible]
    public StatNecklace() : this(StatJewelry.RandomStat(), Utility.RandomMinMax(1, StatJewelry.MaxBonus))
    {
    }

    [Constructible]
    public StatNecklace(StatType stat, int bonus) : base(0x1088)
    {
        _stat = stat;
        _bonus = Math.Clamp(bonus, 1, StatJewelry.MaxBonus);
        Hue = stat switch { StatType.Str => 0x21, StatType.Dex => 0x59, _ => 0x5F };
    }

    public override string DefaultName => $"necklace of {StatJewelry.StatName(_stat)} +{_bonus}";

    public override void OnAdded(IEntity parent)
    {
        base.OnAdded(parent);
        StatJewelry.Apply(this, _stat, _bonus);
    }

    public override void OnRemoved(IEntity parent)
    {
        base.OnRemoved(parent);
        StatJewelry.Remove(this, parent);
    }

    [AfterDeserialization]
    private void ReapplyBonus() => Timer.DelayCall(() => StatJewelry.Apply(this, _stat, _bonus));
}
