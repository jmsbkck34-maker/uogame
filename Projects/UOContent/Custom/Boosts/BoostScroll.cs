using System;
using ModernUO.Serialization;
using Server.Mobiles;

namespace Server.Custom.Boosts;

/// <summary>Shard custom: a consumable scroll that starts a timed boost when used.</summary>
[SerializationGenerator(0)]
public partial class BoostScroll : Item
{
    [InvalidateProperties]
    [SerializableField(0)]
    [SerializedCommandProperty(AccessLevel.GameMaster)]
    private BoostType _boostType;

    [InvalidateProperties]
    [SerializableField(1)]
    [SerializedCommandProperty(AccessLevel.GameMaster)]
    private int _minutes;

    [Constructible]
    public BoostScroll() : this(Utility.RandomList(Enum.GetValues<BoostType>()))
    {
    }

    [Constructible]
    public BoostScroll(BoostType boostType, int minutes = 60) : base(0x1F4C)
    {
        _boostType = boostType;
        _minutes = Math.Max(1, minutes);
        Hue = GetHue(boostType);
        Weight = 1.0;
        LootType = LootType.Regular;
    }

    public static BoostScroll CreateRandom(int minutes = 60) =>
        new(Utility.RandomList(Enum.GetValues<BoostType>()), minutes);

    private static int GetHue(BoostType type) => type switch
    {
        BoostType.SkillGain => 0x48D,
        BoostType.Wealth    => 0x8A5,
        BoostType.Harvest   => 0x59B,
        BoostType.PetXP     => 0x501,
        BoostType.AnimalAffinity => 0x55D,
        BoostType.Craftsmanship  => 0x973,
        BoostType.PlentifulBounty => 0x8A0,
        _                   => 0
    };

    public override string DefaultName =>
        $"a {ShardBoosts.GetName(_boostType)} boost scroll ({Murder.MurderPenalty.FormatTime(TimeSpan.FromMinutes(_minutes))})";

    public override void OnSingleClick(Mobile from)
    {
        base.OnSingleClick(from);
        LabelTo(from, ShardBoosts.GetDescription(_boostType));
    }

    public override void OnDoubleClick(Mobile from)
    {
        if (from is not PlayerMobile pm)
        {
            return;
        }

        if (!IsChildOf(from.Backpack))
        {
            from.SendLocalizedMessage(1042001); // That must be in your pack for you to use it.
            return;
        }

        if (!ShardBoosts.Activate(pm, _boostType, TimeSpan.FromMinutes(_minutes)))
        {
            from.SendMessage(
                $"Your {ShardBoosts.GetName(_boostType)} boost is already at the maximum of {Murder.MurderPenalty.FormatTime(ShardBoosts.MaxStack)}."
            );
            return;
        }

        from.PlaySound(0x1E9);
        from.FixedParticles(0x375A, 9, 20, 5016, EffectLayer.Waist);
        from.SendMessage(
            0x3F,
            $"{ShardBoosts.GetName(_boostType)} boost active ({ShardBoosts.GetDescription(_boostType)}). " +
            $"Time left: {Murder.MurderPenalty.FormatTime(ShardBoosts.GetRemaining(pm, _boostType))}. Type [boosts to check."
        );

        Delete();
    }
}
