using Server.Engines.Craft;
using Server.Items;

namespace Server.Custom.Crafting;

/// <summary>
/// Shard custom: crafters at or above the legendary skill (120 by default, reachable with power
/// scrolls) have a small chance that an exceptional weapon or armor piece comes out legendary:
/// top magic levels, indestructible, and a gold hue.
/// </summary>
public static class LegendaryCrafting
{
    public static bool Enabled { get; private set; }
    public static double RequiredSkill { get; private set; }
    public static int ChancePercent { get; private set; }

    public static void Configure()
    {
        Enabled = ServerConfiguration.GetOrUpdateSetting("shard.legendaryCrafting.enabled", true);
        RequiredSkill = ServerConfiguration.GetOrUpdateSetting("shard.legendaryCrafting.requiredSkill", 120);
        ChancePercent = ServerConfiguration.GetOrUpdateSetting("shard.legendaryCrafting.chancePercent", 3);
    }

    public static void OnCrafted(Mobile from, CraftSystem system, Item item, int quality)
    {
        if (!Enabled || quality < 2 || item is not (BaseWeapon or BaseArmor))
        {
            return;
        }

        if (from.Skills[system.MainSkill].Value < RequiredSkill || Utility.Random(100) >= ChancePercent)
        {
            return;
        }

        switch (item)
        {
            case BaseWeapon weapon:
                weapon.DamageLevel = WeaponDamageLevel.Vanq;
                weapon.AccuracyLevel = WeaponAccuracyLevel.Supremely;
                weapon.DurabilityLevel = WeaponDurabilityLevel.Indestructible;
                break;
            case BaseArmor armor:
                armor.ProtectionLevel = ArmorProtectionLevel.Invulnerability;
                armor.Durability = ArmorDurabilityLevel.Indestructible;
                break;
        }

        item.Hue = 0x8A5;
        from.PlaySound(0x1F7);
        from.SendMessage(0x35, "Your masterwork shines with legendary power!");
        Achievements.ShardAchievements.Add(from, Achievements.AchievementCounter.LegendaryCrafts);
    }
}
