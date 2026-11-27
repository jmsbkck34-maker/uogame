using System;
using System.Collections.Generic;
using Server.Mobiles;
using Server.Regions;

namespace Server.Custom.Skills;

/// <summary>
/// Shard custom: skill gain chance depends on where the player is.
/// Dungeons are faster, houses are slower, and "no gain" areas (such as the
/// West Britain bank, to stop AFK bank macroing) give no gains at all.
/// Multipliers are percentages in modernuo.json (100 = normal).
/// </summary>
public static class SkillGainZones
{
    private static double _dungeon;
    private static double _house;
    private static double _default;
    private static readonly List<(Map Map, Rectangle2D Area)> _noGainAreas = new();

    public static bool Enabled { get; private set; }

    public static void Configure()
    {
        Enabled = ServerConfiguration.GetOrUpdateSetting("shard.skillGain.zonesEnabled", true);
        _dungeon = ServerConfiguration.GetOrUpdateSetting("shard.skillGain.dungeonPercent", 150) / 100.0;
        _house = ServerConfiguration.GetOrUpdateSetting("shard.skillGain.housePercent", 75) / 100.0;
        _default = ServerConfiguration.GetOrUpdateSetting("shard.skillGain.defaultPercent", 100) / 100.0;

        // Format: "Map:x1,y1,x2,y2;Map:x1,y1,x2,y2". Default is roughly the West Britain bank area.
        var areas = ServerConfiguration.GetOrUpdateSetting("shard.skillGain.noGainAreas", "Felucca:1410,1670,1445,1700");
        ParseAreas(areas);
    }

    private static void ParseAreas(string value)
    {
        _noGainAreas.Clear();
        if (string.IsNullOrWhiteSpace(value))
        {
            return;
        }

        foreach (var entry in value.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var parts = entry.Split(':', 2);
            if (parts.Length != 2)
            {
                continue;
            }

            var map = Map.Parse(parts[0]);
            var nums = parts[1].Split(',', StringSplitOptions.TrimEntries);
            if (map == null || map == Map.Internal || nums.Length != 4 ||
                !int.TryParse(nums[0], out var x1) || !int.TryParse(nums[1], out var y1) ||
                !int.TryParse(nums[2], out var x2) || !int.TryParse(nums[3], out var y2))
            {
                Console.WriteLine($"Shard: ignoring invalid skill no-gain area '{entry}'");
                continue;
            }

            _noGainAreas.Add((map, new Rectangle2D(new Point2D(x1, y1), new Point2D(x2 + 1, y2 + 1))));
        }
    }

    /// <summary>Multiplier applied to the skill gain chance. Non-players are not affected.</summary>
    public static double GetMultiplier(Mobile from)
    {
        if (!Enabled || from is not PlayerMobile || from.AccessLevel > AccessLevel.Player)
        {
            return 1.0;
        }

        foreach (var (map, area) in _noGainAreas)
        {
            if (from.Map == map && area.Contains(from.Location))
            {
                return 0.0;
            }
        }

        var region = from.Region;

        if (region.IsPartOf<HouseRegion>())
        {
            return _house;
        }

        if (region.IsPartOf<DungeonRegion>())
        {
            return _dungeon;
        }

        return _default;
    }
}
