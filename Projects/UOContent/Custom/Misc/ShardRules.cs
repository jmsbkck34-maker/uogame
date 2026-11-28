using System.Collections.Generic;
using Server.Mobiles;
using Server.Network;

namespace Server.Custom.Misc;

/// <summary>
/// Shard custom: player-versus-player rules.
/// One character per household in PvP: a player cannot attack another player while another
/// of their own characters (same IP address) has been in combat with a player recently.
/// </summary>
public static class ShardRules
{
    public static bool OnePvPCharacterPerIP { get; private set; }

    public static void Configure()
    {
        OnePvPCharacterPerIP = ServerConfiguration.GetOrUpdateSetting("shard.rules.onePvPCharacterPerIP", true);

        // UOR-style PvP: skills above this count as this while fighting a player or a player's pet (0 = off).
        var cap = ServerConfiguration.GetOrUpdateSetting("shard.rules.pvpSkillCap", 100.0);
        Skill.PvpSkillCap = cap;
        Skill.PvpCapCheck = cap > 0 ? m => m is PlayerMobile pm && InPvpCombat(pm) : null;
    }

    /// <summary>Returns false (and explains why) if this harmful action breaks the multi-client PvP rule.</summary>
    public static bool CheckPvP(PlayerMobile from, Mobile target, bool message)
    {
        if (!OnePvPCharacterPerIP || target is not PlayerMobile || target == from ||
            from.AccessLevel > AccessLevel.Player || from.NetState?.Address == null)
        {
            return true;
        }

        var address = from.NetState.Address;
        foreach (var ns in NetState.Instances)
        {
            if (ns.Mobile is not PlayerMobile other || other == from || !address.Equals(ns.Address))
            {
                continue;
            }

            if (InPlayerCombat(other))
            {
                if (message)
                {
                    from.SendMessage(0x22, $"Only one character per household may fight other players. {other.Name} is already in combat.");
                }

                return false;
            }
        }

        return true;
    }

    /// <summary>True while a player is in combat (2 minute aggression) with another player or a player's pet or summon.</summary>
    public static bool InPvpCombat(PlayerMobile pm) =>
        HasPlayerSide(pm, pm.Aggressors, true) || HasPlayerSide(pm, pm.Aggressed, false);

    private static bool HasPlayerSide(PlayerMobile pm, List<AggressorInfo> list, bool attacker)
    {
        if (list == null)
        {
            return false;
        }

        for (var i = 0; i < list.Count; i++)
        {
            var info = list[i];
            var other = attacker ? info.Attacker : info.Defender;
            var owner = other is BaseCreature bc ? bc.GetMaster() : other;
            if (owner is PlayerMobile && owner != pm && !info.Expired)
            {
                return true;
            }
        }

        return false;
    }

    private static bool InPlayerCombat(Mobile m) => HasPlayerEntry(m.Aggressors, true) || HasPlayerEntry(m.Aggressed, false);

    private static bool HasPlayerEntry(List<AggressorInfo> list, bool attacker)
    {
        if (list == null)
        {
            return false;
        }

        foreach (var info in list)
        {
            var other = attacker ? info.Attacker : info.Defender;
            if (!info.Expired && other is PlayerMobile)
            {
                return true;
            }
        }

        return false;
    }
}
