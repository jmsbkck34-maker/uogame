using System.Collections.Generic;
using ModernUO.CodeGeneratedEvents;
using Server.Mobiles;
using Server.Multis;

namespace Server.Custom;

/// <summary>
/// Shard custom: small saved store shared by several custom systems
/// (one-time flags per player such as the starter kit and holiday gifts, and house upgrade counts).
/// </summary>
public class ShardData : GenericPersistence
{
    private static readonly Dictionary<PlayerMobile, HashSet<string>> _flags = new();

    // Character travel (Custom/Travel/CharacterTravel.cs).
    internal static void RegisterTravelFlags() => Server.Custom.Travel.CharacterTravel.Register("flags",
        pm => Server.Custom.Travel.CharacterTravel.Out(_flags, pm), (pm, n) => Server.Custom.Travel.CharacterTravel.In(_flags, pm, n));
    private static readonly Dictionary<BaseHouse, int> _houseUpgrades = new();
    private static ShardData _persistence;

    public ShardData() : base("ShardData", 10)
    {
    }

    public static void Configure() => _persistence = new ShardData();

    public static bool HasFlag(PlayerMobile pm, string flag) =>
        _flags.TryGetValue(pm, out var set) && set.Contains(flag);

    /// <summary>Sets a flag. Returns false if it was already set.</summary>
    public static bool SetFlag(PlayerMobile pm, string flag)
    {
        if (!_flags.TryGetValue(pm, out var set))
        {
            _flags[pm] = set = new HashSet<string>();
        }

        return set.Add(flag);
    }

    /// <summary>Returns (without removing) every flag that starts with the prefix.</summary>
    public static List<string> PeekFlagsWithPrefix(PlayerMobile pm, string prefix)
    {
        var found = new List<string>();
        if (_flags.TryGetValue(pm, out var set))
        {
            foreach (var flag in set)
            {
                if (flag.StartsWith(prefix, System.StringComparison.Ordinal))
                {
                    found.Add(flag);
                }
            }
        }

        return found;
    }

    /// <summary>Removes and returns every flag that starts with the prefix (used for queued messages).</summary>
    public static List<string> TakeFlagsWithPrefix(PlayerMobile pm, string prefix)
    {
        var taken = new List<string>();
        if (!_flags.TryGetValue(pm, out var set))
        {
            return taken;
        }

        foreach (var flag in set)
        {
            if (flag.StartsWith(prefix, System.StringComparison.Ordinal))
            {
                taken.Add(flag);
            }
        }

        foreach (var flag in taken)
        {
            set.Remove(flag);
        }

        taken.Sort(System.StringComparer.Ordinal);
        return taken;
    }

    public static int GetHouseUpgrades(BaseHouse house) => _houseUpgrades.GetValueOrDefault(house);

    public static void SetHouseUpgrades(BaseHouse house, int count) => _houseUpgrades[house] = count;

    [OnEvent(nameof(PlayerMobile.PlayerDeletedEvent))]
    public static void OnPlayerDeleted(Mobile m)
    {
        if (m is PlayerMobile pm)
        {
            _flags.Remove(pm);
        }
    }

    public override void Serialize(IGenericWriter writer)
    {
        writer.WriteEncodedInt(0); // version

        writer.WriteEncodedInt(_flags.Count);
        foreach (var (pm, set) in _flags)
        {
            writer.Write(pm);
            writer.WriteEncodedInt(set.Count);
            foreach (var flag in set)
            {
                writer.Write(flag);
            }
        }

        var houses = new List<(BaseHouse, int)>();
        foreach (var (house, count) in _houseUpgrades)
        {
            if (!house.Deleted)
            {
                houses.Add((house, count));
            }
        }

        writer.WriteEncodedInt(houses.Count);
        foreach (var (house, count) in houses)
        {
            writer.Write(house);
            writer.WriteEncodedInt(count);
        }
    }

    public override void Deserialize(IGenericReader reader)
    {
        reader.ReadEncodedInt(); // version

        var players = reader.ReadEncodedInt();
        for (var i = 0; i < players; i++)
        {
            var pm = reader.ReadEntity<PlayerMobile>();
            var count = reader.ReadEncodedInt();
            var set = new HashSet<string>();
            for (var j = 0; j < count; j++)
            {
                set.Add(reader.ReadString());
            }

            if (pm != null)
            {
                _flags[pm] = set;
            }
        }

        var houses = reader.ReadEncodedInt();
        for (var i = 0; i < houses; i++)
        {
            var house = reader.ReadEntity<BaseHouse>();
            var count = reader.ReadEncodedInt();
            if (house != null)
            {
                _houseUpgrades[house] = count;
            }
        }
    }
}
