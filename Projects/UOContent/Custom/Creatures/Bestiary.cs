using System;
using System.Collections.Generic;
using Server.Engines.Spawners;
using Server.Logging;
using Server.Mobiles;

namespace Server.Custom.Creatures;

/// <summary>
/// Shard custom: the bestiary review decisions (UO Shard Docs\Bestiary\decisions.csv).
/// COMBINE: the merged creature's spawn entries become the survivor, and every new survivor gets the
///   average stats of all the creatures in its group (sampled at startup, +/-10% variation).
/// REMOVE: taken out of the spawns.
/// Runs at every server start (safe to repeat). Wild ones of merged or removed kinds are cleared so the
/// spawners refill correctly; tamed pets are never touched. Turn off with shard.bestiary.enabled = false.
/// </summary>
public static class Bestiary
{
    private static readonly ILogger logger = LogFactory.GetLogger(typeof(Bestiary));

    // merged kind -> survivor
    private static readonly Dictionary<Type, Type> _merges = new()
    {
        [typeof(DeepSeaSerpent)] = typeof(SeaSerpent),
        [typeof(GrizzlyBear)] = typeof(BrownBear),
        [typeof(BlackBear)] = typeof(BrownBear),
        [typeof(GreyWolf)] = typeof(TimberWolf),
        [typeof(JackRabbit)] = typeof(Rabbit)
    };

    private static readonly HashSet<Type> _removed = new() { typeof(Dolphin), typeof(SeaHorse) };

    private record Averages(double Str, double Dex, double Int, double Hits, double Stam, double Mana, double DamageMin,
        double DamageMax, double Armor, double Fame, double Karma, Dictionary<SkillName, double> Skills);

    private static readonly Dictionary<Type, Averages> _averages = new();

    public static bool Enabled => ServerConfiguration.GetSetting("shard.bestiary.enabled", true);

    public static void Initialize()
    {
        EventSink.ServerStarted += () =>
        {
            if (!Enabled)
            {
                return;
            }

            ComputeAverages();
            ApplyToSpawners();
        };
    }

    private static void ApplyToSpawners()
    {
        var renamed = 0;
        var removed = 0;
        var names = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (from, to) in _merges)
        {
            names[from.Name] = to.Name;
        }

        var removedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var t in _removed)
        {
            removedNames.Add(t.Name);
        }

        var spawners = new List<BaseSpawner>();
        foreach (var item in World.Items.Values)
        {
            if (item is BaseSpawner s)
            {
                spawners.Add(s);
            }
        }

        foreach (var spawner in spawners)
        {
            foreach (var entry in new List<SpawnerEntry>(spawner.Entries))
            {
                if (removedNames.Contains(entry.SpawnedName))
                {
                    spawner.RemoveEntry(entry);
                    removed++;
                }
                else if (names.TryGetValue(entry.SpawnedName, out var survivor))
                {
                    entry.SpawnedName = survivor;
                    renamed++;
                }
            }
        }

        // Wild ones of merged or removed kinds: cleared, so the spawners refill with the survivors.
        var cleared = 0;
        foreach (var m in new List<Mobile>(World.Mobiles.Values))
        {
            if (m is BaseCreature { Controlled: false, Summoned: false, IsStabled: false } bc && !bc.Deleted &&
                (_merges.ContainsKey(bc.GetType()) || _removed.Contains(bc.GetType())))
            {
                bc.Delete();
                cleared++;
            }
        }

        if (renamed + removed + cleared > 0)
        {
            logger.Information("Shard: bestiary: {Renamed} spawn entries merged, {Removed} removed, {Cleared} wild creatures cleared.",
                renamed, removed, cleared);
        }
    }

    // Average stats over every kind in a merge group (survivor included), sampled from fresh instances.
    private static void ComputeAverages()
    {
        var groups = new Dictionary<Type, List<Type>>();
        foreach (var (from, to) in _merges)
        {
            if (!groups.TryGetValue(to, out var list))
            {
                groups[to] = list = new List<Type> { to };
            }

            list.Add(from);
        }

        foreach (var (survivor, kinds) in groups)
        {
            var samples = new List<BaseCreature>();
            foreach (var kind in kinds)
            {
                for (var i = 0; i < 20; i++)
                {
                    if (Activator.CreateInstance(kind) is BaseCreature bc)
                    {
                        samples.Add(bc);
                    }
                }
            }

            if (samples.Count == 0)
            {
                continue;
            }

            double Avg(Func<BaseCreature, double> f)
            {
                var sum = 0.0;
                foreach (var s in samples)
                {
                    sum += f(s);
                }

                return sum / samples.Count;
            }

            var skills = new Dictionary<SkillName, double>();
            foreach (SkillName sk in Enum.GetValues(typeof(SkillName)))
            {
                var avg = Avg(s => (int)sk < s.Skills.Length ? s.Skills[sk].Base : 0);
                if (avg > 0)
                {
                    skills[sk] = avg;
                }
            }

            _averages[survivor] = new Averages(
                Avg(s => s.RawStr), Avg(s => s.RawDex), Avg(s => s.RawInt), Avg(s => s.HitsMax), Avg(s => s.StamMax),
                Avg(s => s.ManaMax), Avg(s => s.DamageMin), Avg(s => s.DamageMax), Avg(s => s.VirtualArmor),
                Avg(s => s.Fame), Avg(s => s.Karma), skills);

            foreach (var s in samples)
            {
                s.Delete();
            }
        }
    }

    /// <summary>Called when a creature spawns: survivors of a merge get the group's average stats.</summary>
    public static void OnSpawn(BaseCreature bc)
    {
        if (!Enabled || bc.Controlled || !_averages.TryGetValue(bc.GetType(), out var a))
        {
            return;
        }

        static int Vary(double v) => Math.Max(1, (int)Math.Round(v * (0.9 + Utility.RandomDouble() * 0.2)));

        bc.RawStr = Vary(a.Str);
        bc.RawDex = Vary(a.Dex);
        bc.RawInt = Vary(a.Int);
        bc.SetHits(Vary(a.Hits));
        bc.SetStam(Vary(a.Stam));
        bc.SetMana(Vary(a.Mana));
        var min = Vary(a.DamageMin);
        bc.SetDamage(min, Math.Max(min, Vary(a.DamageMax)));
        bc.VirtualArmor = Vary(a.Armor);
        bc.Fame = (int)a.Fame;
        bc.Karma = (int)a.Karma;
        foreach (var (sk, v) in a.Skills)
        {
            bc.Skills[sk].Base = Math.Round(v * (0.95 + Utility.RandomDouble() * 0.1), 1);
        }

        bc.Hits = bc.HitsMax;
        bc.Stam = bc.StamMax;
        bc.Mana = bc.ManaMax;
    }
}
