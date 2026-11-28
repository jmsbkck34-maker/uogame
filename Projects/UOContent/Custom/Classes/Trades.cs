using System;

namespace Server.Custom.Classes;

/// <summary>
/// Shard custom: the crafting skills are "Trades". They don't count toward the 700 skill cap, so a
/// character can learn them on top of a full combat template. Each trade still stops at its own cap.
/// Turn off with shard.skills.tradesExempt = false.
/// </summary>
public static class Trades
{
    public static bool Enabled => ServerConfiguration.GetSetting("shard.skills.tradesExempt", true);

    public static readonly SkillName[] All =
    {
        SkillName.Alchemy, SkillName.Blacksmith, SkillName.Fletching, SkillName.Carpentry, SkillName.Cooking,
        SkillName.Inscribe, SkillName.Tailoring, SkillName.Tinkering, SkillName.Cartography
    };

    public static bool IsTrade(SkillName skill) => Enabled && Array.IndexOf(All, skill) >= 0;

    public static bool IsTrade(Skill skill) => skill != null && IsTrade(skill.SkillName);

    /// <summary>Skill points (tenths) that count toward the cap: everything except trades.</summary>
    public static int CountedTotal(Server.Skills skills)
    {
        var total = skills.Total;
        if (!Enabled)
        {
            return total;
        }

        foreach (var name in All)
        {
            total -= skills[name].BaseFixedPoint;
        }

        return Math.Max(total, 0);
    }

    /// <summary>Points (tenths) the skill can still gain before the total cap stops it.</summary>
    public static int FreePoints(Mobile m, Skill skill) =>
        IsTrade(skill) ? int.MaxValue / 4 : Math.Max(m.Skills.Cap - CountedTotal(m.Skills), 0);

    /// <summary>Total trade points (tenths).</summary>
    public static int TradeTotal(Server.Skills skills)
    {
        var total = 0;
        foreach (var name in All)
        {
            total += skills[name].BaseFixedPoint;
        }

        return total;
    }
}
