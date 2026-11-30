using System;
using ModernUO.Serialization;
using Server.Spells;

namespace Server.Items;

[SerializationGenerator(0, false)]
public abstract partial class BaseStrengthPotion : BasePotion
{
    public BaseStrengthPotion(PotionEffect effect) : base(0xF09, effect)
    {
    }

    public abstract int StrOffset { get; }
    public abstract TimeSpan Duration { get; }

    public override bool CanDrink(Mobile from)
    {
        if (!base.CanDrink(from))
        {
            return false;
        }

        // TODO: Verify scaled; is it offset, duration, or both?
        var offset = Scale(from, StrOffset);
        if (!SpellHelper.AddStatOffset(from, StatType.Str, offset, Duration))
        {
            from.SendLocalizedMessage(502173); // You are already under a similar effect.
            return false;
        }

        // Shard: show it in the buffs panel, like the spell.
        (from as Mobiles.PlayerMobile)?.AddBuff(new Server.Engines.BuffIcons.BuffInfo(Server.Engines.BuffIcons.BuffIcon.Strength, 1075845, Duration, $"+{offset}"));

        from.FixedEffect(0x375A, 10, 15);
        from.PlaySound(0x1E7);
        return true;
    }

    public override void Drink(Mobile from)
    {
        PlayDrinkEffect(from);
    }
}
