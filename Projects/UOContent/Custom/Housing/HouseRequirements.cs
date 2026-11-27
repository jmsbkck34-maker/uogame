using System;
using Server.Accounting;
using Server.Mobiles;

namespace Server.Custom.Housing;

/// <summary>
/// Shard custom: an account must earn the right to own a house.
/// Requires a minimum of combined skill points across all characters on the account,
/// and a minimum total time played on the account. One house per account is already
/// enforced by the core house code.
/// </summary>
public static class HouseRequirements
{
    public static bool Enabled { get; private set; }
    public static int MinAccountSkillPoints { get; private set; }
    public static TimeSpan MinAccountGameTime { get; private set; }

    public static void Configure()
    {
        Enabled = ServerConfiguration.GetOrUpdateSetting("shard.housing.requirementsEnabled", true);
        MinAccountSkillPoints = ServerConfiguration.GetOrUpdateSetting("shard.housing.minAccountSkillPoints", 1200);
        MinAccountGameTime = ServerConfiguration.GetOrUpdateSetting("shard.housing.minAccountGameTime", TimeSpan.FromHours(24));
    }

    /// <summary>Total skill points (whole points, not tenths) over every character on the account.</summary>
    public static double GetAccountSkillPoints(Mobile m)
    {
        if (m.Account is not Account acct)
        {
            return m.Skills.Total / 10.0;
        }

        var total = 0;
        for (var i = 0; i < acct.Length; i++)
        {
            if (acct[i] is { } ch)
            {
                total += ch.Skills.Total;
            }
        }

        return total / 10.0;
    }

    public static TimeSpan GetAccountGameTime(Mobile m)
    {
        if (m.Account is not Account acct)
        {
            return TimeSpan.Zero;
        }

        var time = acct.TotalGameTime;

        // TotalGameTime is only updated at logout, so include the current session.
        if (m is PlayerMobile { NetState: not null } pm)
        {
            time += Core.Now - pm.SessionStart;
        }

        return time;
    }

    /// <summary>Returns true if the mobile may place a house. Sends the reason when it may not.</summary>
    public static bool CheckCanPlace(Mobile from)
    {
        if (!Enabled || from.AccessLevel >= AccessLevel.GameMaster)
        {
            return true;
        }

        var skills = GetAccountSkillPoints(from);
        if (skills < MinAccountSkillPoints)
        {
            from.SendMessage(
                0x22,
                $"Your account needs {MinAccountSkillPoints:N0} combined skill points across all characters to own a house. You have {skills:N1}."
            );
            return false;
        }

        var played = GetAccountGameTime(from);
        if (played < MinAccountGameTime)
        {
            var remaining = MinAccountGameTime - played;
            from.SendMessage(
                0x22,
                $"Your account must have {MinAccountGameTime.TotalHours:N0} hours of play time to own a house. You need {(int)remaining.TotalHours}h {remaining.Minutes}m more."
            );
            return false;
        }

        return true;
    }
}
