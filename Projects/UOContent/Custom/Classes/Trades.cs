using System;

namespace Server.Custom.Classes;

/// <summary>
/// Shard custom: two skill pools. <b>Profession</b> skills (the crafting trades plus mining,
/// lumberjacking and fishing) share their own cap, shard.skills.professionCap (300.0). Every other skill
/// is a <b>combat</b> skill and counts toward the normal 700 cap. Gaining in one pool never lowers a skill
/// in the other. Turn off with shard.skills.tradesExempt = false (one shared cap, as in standard UO).
/// </summary>
public static class Trades
{
    public static bool Enabled => ServerConfiguration.GetSetting("shard.skills.tradesExempt", true);

    /// <summary>The profession pool's cap, in tenths (3000 = 300.0).</summary>
    public static int ProfessionCap => (int)(ServerConfiguration.GetSetting("shard.skills.professionCap", 300.0) * 10);

    public static readonly SkillName[] All =
    {
        SkillName.Alchemy, SkillName.Blacksmith, SkillName.Fletching, SkillName.Carpentry, SkillName.Cooking,
        SkillName.Inscribe, SkillName.Tailoring, SkillName.Tinkering, SkillName.Cartography,
        SkillName.Mining, SkillName.Fishing // Lumberjacking is a fighting skill now (Warlord axes)
    };

    public static bool IsTrade(SkillName skill) => Enabled && Array.IndexOf(All, skill) >= 0;

    public static bool IsTrade(Skill skill) => skill != null && IsTrade(skill.SkillName);

    /// <summary>Combat pool total (tenths): everything except profession skills.</summary>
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

    /// <summary>Profession pool total (tenths).</summary>
    public static int TradeTotal(Server.Skills skills)
    {
        var total = 0;
        foreach (var name in All)
        {
            total += skills[name].BaseFixedPoint;
        }

        return total;
    }

    /// <summary>The pool a skill belongs to: its total and cap (tenths).</summary>
    public static (int Total, int Cap) Pool(Mobile m, Skill skill) =>
        IsTrade(skill) ? (TradeTotal(m.Skills), ProfessionCap) : (CountedTotal(m.Skills), m.Skills.Cap);

    /// <summary>Points (tenths) the skill can still gain before its pool's cap stops it.</summary>
    public static int FreePoints(Mobile m, Skill skill)
    {
        var (total, cap) = Pool(m, skill);
        return Math.Max(cap - total, 0);
    }

    /// <summary>Whether two skills are in the same pool (a skill set to go down only makes room in its own pool).</summary>
    public static bool SamePool(Skill a, Skill b) => IsTrade(a) == IsTrade(b);
}
