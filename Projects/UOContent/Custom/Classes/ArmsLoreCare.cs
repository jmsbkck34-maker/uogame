namespace Server.Custom.Classes;

/// <summary>
/// Shard: Arms Lore looks after your gear. Each point is a 0.5% chance that a hit doesn't wear your weapon, armour
/// or shield (50% less durability loss at GM). Everyone with the skill gets it.
/// </summary>
public static class ArmsLoreCare
{
    public static bool Saves(Mobile m) =>
        m != null && Utility.RandomDouble() * 100 < m.Skills[SkillName.ArmsLore].Value * 0.5;
}
