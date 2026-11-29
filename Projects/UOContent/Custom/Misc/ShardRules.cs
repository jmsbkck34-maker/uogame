using System;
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
    /// <summary>The shard is Felucca-only, so Young players may recall and gate (stock rules forbid Felucca travel while Young).</summary>
    public static bool YoungMayTravel => ServerConfiguration.GetSetting("shard.rules.youngMayTravel", true);

    public static bool OnePvPCharacterPerIP { get; private set; }

    /// <summary>UOR-style PvP: a player's stats count as if their total were this while fighting players (0 = off).</summary>
    public static int PvpStatCap { get; private set; }

    /// <summary>
    /// For now only horses can be ridden (shard.mounts.horsesOnly): other mounts still need full-size riding
    /// art for the class models. Staff can ride anything.
    /// </summary>
    public static bool MountAllowed(object mount, Mobile from)
    {
        if (from.AccessLevel > AccessLevel.Player || !ServerConfiguration.GetSetting("shard.mounts.horsesOnly", true) ||
            mount is Horse or Server.Mobiles.EtherealHorse)
        {
            return true;
        }

        from.SendMessage(0x22, "Only horses can be ridden for now.");
        return false;
    }

    /// <summary>UOR-style PvP: leveled pets fight players and their pets without their level bonuses.</summary>
    public static bool PvpBasePets { get; private set; }

    /// <summary>Percent of the normal stamina loss a player takes when a monster hits them (100 = normal).</summary>
    public static int MobStaminaLossPercent { get; private set; }

    /// <summary>Stamina-loss multiplier for a hit from <paramref name="from"/>: reduced for monsters, normal for players and their pets.</summary>
    public static double StaminaLossScale(Mobile from) =>
        from is BaseCreature && GetPlayerOwner(from) == null ? MobStaminaLossPercent / 100.0 : 1.0;

    // Mobiles whose stats are currently lowered for PvP; swept so regen and the status bar recover afterwards.
    private static readonly HashSet<Mobile> _pvpLowered = new();

    public static void Configure()
    {
        OnePvPCharacterPerIP = ServerConfiguration.GetOrUpdateSetting("shard.rules.onePvPCharacterPerIP", true);

        // UOR-style PvP: skills above this count as this while fighting a player or a player's pet (0 = off).
        var cap = ServerConfiguration.GetOrUpdateSetting("shard.rules.pvpSkillCap", 100.0);
        Skill.PvpSkillCap = cap;
        Skill.PvpCapCheck = cap > 0 ? m => m is PlayerMobile pm && InPvpCombat(pm) : null;

        PvpStatCap = ServerConfiguration.GetOrUpdateSetting("shard.rules.pvpStatCap", 225);
        PvpBasePets = ServerConfiguration.GetOrUpdateSetting("shard.rules.pvpBasePets", true);
        MobStaminaLossPercent = ServerConfiguration.GetOrUpdateSetting("shard.rules.mobStaminaLossPercent", 50);
    }

    public static void Initialize()
    {
        Timer.StartTimer(TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(2), SweepLowered);
    }

    /// <summary>
    /// How much of a stat to take away while this player fights players: stats are scaled down
    /// proportionally so the raw total counts as <see cref="PvpStatCap"/> (stat cap scrolls do nothing in PvP).
    /// </summary>
    public static int GetPvpStatReduction(PlayerMobile pm, StatType stat)
    {
        if (PvpStatCap <= 0 || pm.AccessLevel > AccessLevel.Player)
        {
            return 0;
        }

        var total = pm.RawStr + pm.RawDex + pm.RawInt;
        if (total <= PvpStatCap || !InPvpCombat(pm))
        {
            return 0;
        }

        var raw = stat switch
        {
            StatType.Str => pm.RawStr,
            StatType.Dex => pm.RawDex,
            _ => pm.RawInt
        };

        MarkLowered(pm);
        return raw - raw * PvpStatCap / total;
    }

    /// <summary>Remembers a mobile whose maximums just dropped for PvP and refreshes it once, outside the getter.</summary>
    public static void MarkLowered(Mobile m)
    {
        if (_pvpLowered.Add(m))
        {
            Timer.StartTimer(() => Refresh(m));
        }
    }

    private static void Refresh(Mobile m)
    {
        if (m.Deleted)
        {
            return;
        }

        m.CheckStatTimers(); // clamps hits/stam/mana to the new maximums, or restarts regen
        m.Delta(MobileDelta.Stat | MobileDelta.Hits | MobileDelta.Stam | MobileDelta.Mana);
    }

    private static void SweepLowered()
    {
        if (_pvpLowered.Count == 0)
        {
            return;
        }

        List<Mobile> done = null;
        foreach (var m in _pvpLowered)
        {
            if (m.Deleted || !InPvpCombat(m))
            {
                (done ??= new List<Mobile>()).Add(m);
            }
        }

        if (done == null)
        {
            return;
        }

        foreach (var m in done)
        {
            _pvpLowered.Remove(m);
            Refresh(m);
        }
    }

    /// <summary>The player who owns this mobile: itself for a player, the master for a pet or summon.</summary>
    public static PlayerMobile GetPlayerOwner(Mobile m) =>
        m as PlayerMobile ?? (m is BaseCreature bc ? bc.GetMaster() as PlayerMobile : null);

    /// <summary>True while a player, or a player's pet, is fighting another player or another player's pet.</summary>
    public static bool InPvpCombat(Mobile m)
    {
        var owner = GetPlayerOwner(m);
        return owner != null &&
               (HasPlayerSide(owner, m.Aggressors, true) || HasPlayerSide(owner, m.Aggressed, false));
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
