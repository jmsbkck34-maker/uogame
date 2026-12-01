using System;
using System.Collections.Generic;
using System.Linq;
using Server.Custom.Boosts;
using Server.Mobiles;
using Server.Regions;

namespace Server.Custom.Invasions;

/// <summary>
/// Shard custom: town invasions. Waves of monsters attack a town, followed by a boss.
/// Town guards stand down while the invasion runs. Players who kill enough invaders
/// are rewarded when the invasion ends.
/// Staff: [invasion start [town] [force], [invasion stop. Players: [invasions.
/// </summary>
public static class Invasions
{
    private record Town(string Name, Point3D Center);

    private record Force(string Name, string[] Minions, string BossType, string BossName);

    // Approximate Felucca town centers. Edit as needed.
    private static readonly Town[] _towns =
    {
        new("Britain", new Point3D(1475, 1645, 20)),
        new("Minoc", new Point3D(2500, 520, 0)),
        new("Vesper", new Point3D(2900, 690, 0)),
        new("Trinsic", new Point3D(1900, 2770, 0)),
        new("Yew", new Point3D(545, 990, 0)),
        new("Moonglow", new Point3D(4440, 1130, 5)),
        new("Skara Brae", new Point3D(600, 2140, 0)),
        new("Cove", new Point3D(2240, 1200, 0))
    };

    private static readonly Force[] _forces =
    {
        new("Orc Horde", new[] { "Orc", "OrcishMage", "OrcishLord", "OrcCaptain" }, "OrcishLord", "the Orc Warlord"),
        new("Undead Legion", new[] { "Skeleton", "Zombie", "SkeletalKnight", "Lich" }, "LichLord", "the Bone King"),
        new("Daemon Host", new[] { "Imp", "Gargoyle", "Daemon" }, "Balron", "the Daemon Prince"),
        new("Ratman Swarm", new[] { "Ratman", "RatmanArcher", "RatmanMage" }, "Troll", "the Ratman Chieftain")
    };

    private static Invasion _current;
    private static Timer _scheduler;

    public static bool AutoEnabled { get; private set; }
    public static TimeSpan Interval { get; private set; }
    public static int WaveSize { get; private set; }
    public static int Waves { get; private set; }
    public static int MinKillsForReward { get; private set; }
    public static TimeSpan MaxDuration { get; private set; }

    public static void Configure()
    {
        AutoEnabled = ServerConfiguration.GetOrUpdateSetting("shard.invasions.autoEnabled", true);
        Interval = ServerConfiguration.GetOrUpdateSetting("shard.invasions.interval", TimeSpan.FromHours(6));
        WaveSize = ServerConfiguration.GetOrUpdateSetting("shard.invasions.waveSize", 20);
        Waves = ServerConfiguration.GetOrUpdateSetting("shard.invasions.waves", 3);
        MinKillsForReward = ServerConfiguration.GetOrUpdateSetting("shard.invasions.minKillsForReward", 5);
        MaxDuration = ServerConfiguration.GetOrUpdateSetting("shard.invasions.maxDuration", TimeSpan.FromHours(1));
    }

    public static void Initialize()
    {
        CommandSystem.Register("Invasion", AccessLevel.GameMaster, OnInvasionCommand);
        CommandSystem.Register("Invasions", AccessLevel.Player, e => e.Mobile.SendMessage(GetStatus()));

        // Invaders left over from before a restart are removed.
        Timer.StartTimer(TimeSpan.FromSeconds(30), CleanupOrphans);

        if (AutoEnabled)
        {
            _scheduler = Timer.DelayCall(Interval, Interval, () =>
            {
                if (_current == null)
                {
                    Start(null, null);
                }
            });
        }
    }

    public static bool IsInvader(Mobile m) => m is BaseCreature { Title: Invasion.InvaderTitle };

    public static string GetStatus() =>
        _current == null
            ? "There is no invasion right now."
            : $"The {_current.Force.Name} is attacking {_current.Town.Name}! Wave {_current.Wave}/{Waves}" +
              (_current.BossSpawned ? " (boss)" : "") + $", {_current.AliveCount} invaders remain.";

    public static bool Start(string townName, string forceName)
    {
        if (_current != null)
        {
            return false;
        }

        var town = townName == null
            ? _towns.RandomElement()
            : _towns.FirstOrDefault(t => t.Name.Replace(" ", "").Equals(townName.Replace(" ", ""), StringComparison.OrdinalIgnoreCase));

        var force = forceName == null
            ? _forces.RandomElement()
            : _forces.FirstOrDefault(f => f.Name.Replace(" ", "").Contains(forceName, StringComparison.OrdinalIgnoreCase));

        if (town == null || force == null)
        {
            return false;
        }

        _current = new Invasion(town, force);
        _current.Begin();
        return true;
    }

    public static void Stop(bool victory)
    {
        var inv = _current;
        _current = null;
        inv?.End(victory);
    }

    /// <summary>Called by ShardDeathEvents for every creature death.</summary>
    public static void OnCreatureDeath(BaseCreature bc, List<DamageStore> rights)
    {
        if (_current == null || !IsInvader(bc))
        {
            return;
        }

        _current.OnInvaderDeath(bc, rights);
    }

    private static void CleanupOrphans()
    {
        if (_current != null)
        {
            return;
        }

        var orphans = new List<Mobile>();
        foreach (var m in World.Mobiles.Values)
        {
            if (IsInvader(m))
            {
                orphans.Add(m);
            }
        }

        foreach (var m in orphans)
        {
            m.Delete();
        }
    }

    private static void OnInvasionCommand(CommandEventArgs e)
    {
        var sub = e.Length > 0 ? e.GetString(0).ToLowerInvariant() : "";
        switch (sub)
        {
            case "start":
                {
                    var town = e.Length > 1 ? e.GetString(1) : null;
                    var force = e.Length > 2 ? e.GetString(2) : null;
                    if (!Start(town, force))
                    {
                        e.Mobile.SendMessage(
                            _current != null
                                ? "An invasion is already running."
                                : $"Unknown town or force. Towns: {string.Join(", ", _towns.Select(t => t.Name.Replace(" ", "")))}. " +
                                  $"Forces: {string.Join(", ", _forces.Select(f => f.Name.Split(' ')[0]))}."
                        );
                    }

                    break;
                }
            case "stop":
                {
                    Stop(false);
                    e.Mobile.SendMessage("Invasion stopped.");
                    break;
                }
            default:
                {
                    e.Mobile.SendMessage("Usage: [invasion start [town] [force] | [invasion stop");
                    e.Mobile.SendMessage(GetStatus());
                    break;
                }
        }
    }

    private class Invasion
    {
        public const string InvaderTitle = "[Invader]";

        private readonly HashSet<BaseCreature> _alive = new();
        private readonly Dictionary<PlayerMobile, int> _kills = new();
        private readonly List<GuardedRegion> _disabledGuards = new();
        private Timer _tick;
        private DateTime _waveStarted;
        private readonly DateTime _started = Core.Now;

        public Town Town { get; }
        public Force Force { get; }
        public int Wave { get; private set; }
        public bool BossSpawned { get; private set; }
        public int AliveCount => _alive.Count;

        public Invasion(Town town, Force force)
        {
            Town = town;
            Force = force;
        }

        public void Begin()
        {
            if (Region.Find(Town.Center, Map.Felucca)?.GetRegion<GuardedRegion>() is { } guarded && !guarded.GuardsDisabled)
            {
                guarded.GuardsDisabled = true;
                _disabledGuards.Add(guarded);
            }

            World.Broadcast(0x22, false, $"The {Force.Name} is invading {Town.Name}! The guards have fled. Defend the town!");
            NextWave();
            _tick = Timer.DelayCall(TimeSpan.FromSeconds(15), TimeSpan.FromSeconds(15), Tick);
        }

        private void Tick()
        {
            _alive.RemoveWhere(m => m.Deleted || !m.Alive);

            if (Core.Now - _started > MaxDuration)
            {
                World.Broadcast(0x22, false, $"The {Force.Name} withdraws from {Town.Name}.");
                Stop(false);
                return;
            }

            if (BossSpawned)
            {
                return; // ends when the boss dies
            }

            // Next wave when most of this wave is dead, or after 10 minutes.
            if (_alive.Count <= WaveSize / 4 || Core.Now - _waveStarted > TimeSpan.FromMinutes(10))
            {
                NextWave();
            }
        }

        private void NextWave()
        {
            _waveStarted = Core.Now;

            if (Wave >= Waves)
            {
                BossSpawned = true;
                var boss = SpawnOne(Force.BossType);
                if (boss != null)
                {
                    boss.Name = Force.BossName;
                    boss.HitsMaxSeed = boss.HitsMax * 8;
                    boss.Hits = boss.HitsMax;
                    boss.SetDamage(boss.DamageMin * 2, boss.DamageMax * 2);
                    Bosses.BossLook.Apply(boss);
                    World.Broadcast(0x22, false, $"{Force.BossName} has arrived in {Town.Name}!");
                }
                else
                {
                    Stop(true);
                }

                return;
            }

            Wave++;
            for (var i = 0; i < WaveSize; i++)
            {
                SpawnOne(Force.Minions.RandomElement());
            }

            World.Broadcast(0x22, false, $"Wave {Wave} of the {Force.Name} strikes {Town.Name}!");
        }

        private BaseCreature SpawnOne(string typeName)
        {
            var type = AssemblyHandler.FindTypeByName(typeName);
            if (type == null || !typeof(BaseCreature).IsAssignableFrom(type))
            {
                return null;
            }

            BaseCreature bc;
            try
            {
                bc = (BaseCreature)Activator.CreateInstance(type);
            }
            catch
            {
                return null;
            }

            bc.Title = InvaderTitle;
            bc.Tamable = false;
            bc.RangeHome = 15;

            var map = Map.Felucca;
            for (var attempt = 0; attempt < 20; attempt++)
            {
                var x = Town.Center.X + Utility.RandomMinMax(-15, 15);
                var y = Town.Center.Y + Utility.RandomMinMax(-15, 15);
                var z = map.GetAverageZ(x, y);
                if (map.CanSpawnMobile(x, y, z))
                {
                    bc.Home = new Point3D(x, y, z);
                    bc.MoveToWorld(bc.Home, map);
                    _alive.Add(bc);
                    return bc;
                }
            }

            bc.Delete();
            return null;
        }

        public void OnInvaderDeath(BaseCreature bc, List<DamageStore> rights)
        {
            _alive.Remove(bc);

            foreach (var ds in rights)
            {
                if (ds.m_HasRight && ds.m_Mobile is PlayerMobile pm)
                {
                    _kills[pm] = _kills.GetValueOrDefault(pm) + 1;
                    break; // credit the top damager
                }
            }

            if (BossSpawned && bc.Name == Force.BossName)
            {
                World.Broadcast(0x3F, false, $"{Force.BossName} has fallen! {Town.Name} is saved!");
                Stop(true);
            }
        }

        public void End(bool victory)
        {
            _tick?.Stop();

            foreach (var region in _disabledGuards)
            {
                region.GuardsDisabled = false;
            }

            foreach (var m in _alive.ToList())
            {
                if (!m.Deleted)
                {
                    m.Delete();
                }
            }

            if (!victory)
            {
                return;
            }

            var gold = ServerConfiguration.GetSetting("shard.invasions.rewardGold", 2500);
            var minutes = ServerConfiguration.GetSetting("shard.invasions.rewardBoostMinutes", 60);
            var ranked = _kills.Where(k => k.Value >= MinKillsForReward).OrderByDescending(k => k.Value).ToList();

            for (var i = 0; i < ranked.Count; i++)
            {
                var (pm, kills) = ranked[i];
                if (pm.Deleted)
                {
                    continue;
                }

                Achievements.ShardAchievements.Add(pm, Achievements.AchievementCounter.InvasionVictories);

                var bonus = i < 3 ? 2 : 1; // top three defenders get double gold
                Banker.Deposit(pm, gold * bonus);
                pm.BankBox?.DropItem(BoostScroll.CreateRandom(minutes));
                pm.SendMessage(
                    0x3F,
                    $"For slaying {kills} invaders, {gold * bonus:N0} gold and a boost scroll have been placed in your bank."
                );
            }
        }
    }
}
