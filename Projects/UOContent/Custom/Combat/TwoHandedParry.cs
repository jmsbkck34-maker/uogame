using System;
using Server.Items;

namespace Server.Custom.Combat;

/// <summary>
/// Shard custom: parrying with a two-handed weapon (pre-AOS only allowed shields). It works like a Metal Kite shield
/// (armour 16) at half the chance: (Parry - 32) / 100 / 2, at least 0.5%, so 34% at GM Parry. A block takes the same
/// damage off as that shield would (8 from a melee hit, 16 from an arrow), shows the block flash, can raise Parry and
/// sets off the Bulwark talisman's riposte. Bows and crossbows can't parry.
/// Dials: shard.combat.twoHandedParryScale (0.5 = half as good as the shield; 0 turns it off),
/// shard.combat.twoHandedParryArmor (16, the shield it's measured against).
/// </summary>
public static class TwoHandedParry
{
    public static double Scale => ServerConfiguration.GetSetting("shard.combat.twoHandedParryScale", 0.5);
    public static int ReferenceArmor => ServerConfiguration.GetSetting("shard.combat.twoHandedParryArmor", 16);

    /// <summary>Damage after the defender's two-handed weapon tries to parry the attacker's weapon.</summary>
    public static int OnHit(Mobile defender, BaseWeapon attackerWeapon, int damage)
    {
        if (defender == null || damage <= 0 || Scale <= 0 ||
            defender.Weapon is not BaseWeapon own || own is BaseRanged || own.Layer != Layer.TwoHanded ||
            defender.FindItemOnLayer(Layer.TwoHanded) is BaseShield)
        {
            return damage;
        }

        var ar = ReferenceArmor;
        var chance = Math.Max(0.01, (defender.Skills.Parry.Value - ar * 2.0) / 100.0) * Scale;

        if (!defender.CheckSkill(SkillName.Parry, chance))
        {
            return damage;
        }

        damage -= Math.Min(damage, attackerWeapon?.Skill == SkillName.Archery ? ar : ar / 2);
        defender.FixedEffect(0x37B9, 10, 16);
        Talismans.TalismanSystem.OnParry(defender, attackerWeapon?.Parent as Mobile);
        return damage;
    }
}
