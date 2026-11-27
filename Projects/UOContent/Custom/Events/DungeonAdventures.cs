using System;
using System.Collections.Generic;
using Server.Custom.Boosts;
using Server.Custom.Bosses;
using Server.Gumps;
using Server.Mobiles;

namespace Server.Custom.Events;

/// <summary>
/// Shard custom: Random Dungeon Adventures. On a timer, a strengthened boss appears at a random
/// dungeon location (taken from the [go location list) and is announced to everyone. Whoever
/// helps kill it gets a boost scroll; the top damager also gets gold and a chance at a deed.
/// It leaves if nobody kills it in time.
/// Staff: [rda start | [rda stop. Players: [rda to see where the current boss is.
/// </summary>
public static class DungeonAdventures
{
    private const string AdventureTitle = "[Adventure Boss]";

    private static BaseCreature _boss;
    private static string _where;
    private static DateTime _expires;
    private static Timer _timer;

    public static bool Enabled { get; private set; }
    public static TimeSpan MinInterval { get; private set; }
    public static TimeSpan MaxInterval { get; private set; }
    public static TimeSpan Lifetime { get; private set; }
    private static string[] _bossTypes;

    public static void Configure()
    {
        Enabled = ServerConfiguration.GetOrUpdateSetting("shard.rda.enabled", true);
        MinInterval = ServerConfiguration.GetOrUpdateSetting("shard.rda.minInterval", TimeSpan.FromMinutes(45));
        MaxInterval = ServerConfiguration.GetOrUpdateSetting("shard.rda.maxInterval", TimeSpan.FromMinutes(90));
        Lifetime = ServerConfiguration.GetOrUpdateSetting("shard.rda.lifetime", TimeSpan.FromMinutes(60));
        _bossTypes = ServerConfiguration.GetOrUpdateSetting(
                "shard.rda.bossTypes",
                "Balron,AncientWyrm,LichLord,Titan,ShadowWyrm,BloodElemental,PoisonElemental,WhiteWyrm,ElderGazer"
            )
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }

    public static void Initialize()
    {
        CommandSystem.Register("RDA", AccessLevel.Player, OnCommand);

        // Remove adventure bosses left over from before a restart.
        Timer.StartTimer(TimeSpan.FromSeconds(30), () =>
        {
            var orphans = new List<Mobile>();
            foreach (var m in World.Mobiles.Values)
            {
                if (m is BaseCreature { Title: AdventureTitle } && m != _boss)
                {
                    orphans.Add(m);
                }
            }

            foreach (var m in orphans)
            {
                m.Delete();
            }
        });

        if (Enabled)
        {
            ScheduleNext();
        }
    }

    private static void ScheduleNext()
    {
        _timer?.Stop();
        var span = MinInterval + TimeSpan.FromSeconds(Utility.Random((int)Math.Max(1, (MaxInterval - MinInterval).TotalSeconds)));
        _timer = Timer.DelayCall(span, () =>
        {
            Start();
            ScheduleNext();
        });
    }

    private static void OnCommand(CommandEventArgs e)
    {
        var arg = e.Length > 0 ? e.GetString(0).ToLowerInvariant() : "";
        if (e.Mobile.AccessLevel >= AccessLevel.GameMaster && arg == "start")
        {
            e.Mobile.SendMessage(Start() ? $"Adventure boss spawned at {_where}." : "Could not start an adventure (one may already be running).");
            return;
        }

        if (e.Mobile.AccessLevel >= AccessLevel.GameMaster && arg == "stop")
        {
            End("The adventure boss has been dismissed.");
            return;
        }

        e.Mobile.SendMessage(
            IsActive ? $"{_boss.Name} lurks in {_where} for another {Murder.MurderPenalty.FormatTime(_expires - Core.Now)}." : "No dungeon adventure is active."
        );
    }

    public static bool IsActive => _boss is { Deleted: false, Alive: true };

    public static bool Start()
    {
        if (IsActive)
        {
            return false;
        }

        var spots = new List<(string Name, Point3D Location)>();
        var root = GoLocations.GetLocations(Map.Felucca)?.Root;
        if (root?.Categories != null)
        {
            foreach (var cat in root.Categories)
            {
                if (cat.Name == "Dungeons")
                {
                    Collect(cat, "", spots);
                }
            }
        }

        if (spots.Count == 0)
        {
            return false;
        }

        for (var attempt = 0; attempt < 10; attempt++)
        {
            var (name, loc) = spots.RandomElement();
            var boss = Create(_bossTypes.RandomElement());
            if (boss == null)
            {
                continue;
            }

            var map = Map.Felucca;
            for (var tries = 0; tries < 20; tries++)
            {
                var x = loc.X + Utility.RandomMinMax(-6, 6);
                var y = loc.Y + Utility.RandomMinMax(-6, 6);
                var z = map.GetAverageZ(x, y);
                if (map.CanSpawnMobile(x, y, z))
                {
                    boss.Home = new Point3D(x, y, z);
                    boss.RangeHome = 8;
                    boss.MoveToWorld(boss.Home, map);
                    _boss = boss;
                    _where = name;
                    _expires = Core.Now + Lifetime;
                    Timer.DelayCall(Lifetime, () =>
                    {
                        if (_boss == boss && IsActive)
                        {
                            End($"{boss.Name} has vanished from {name}.");
                        }
                    });

                    World.Broadcast(0x22, false, $"Adventure! {boss.Name} has appeared in {name}. Type [rda for details.");
                    return true;
                }
            }

            boss.Delete();
        }

        return false;
    }

    private static void Collect(GoCategory cat, string prefix, List<(string, Point3D)> spots)
    {
        var label = prefix.Length == 0 ? cat.Name : $"{prefix} {cat.Name}";
        if (cat.Locations != null)
        {
            foreach (var loc in cat.Locations)
            {
                spots.Add(($"{label} ({loc.Name})".Replace("Dungeons ", ""), loc.Location));
            }
        }

        if (cat.Categories != null)
        {
            foreach (var sub in cat.Categories)
            {
                Collect(sub, label, spots);
            }
        }
    }

    private static BaseCreature Create(string typeName)
    {
        var type = AssemblyHandler.FindTypeByName(typeName);
        if (type == null || !typeof(BaseCreature).IsAssignableFrom(type))
        {
            return null;
        }

        try
        {
            var bc = (BaseCreature)Activator.CreateInstance(type);
            var hits = Math.Max(1, bc.HitsMax * 4);
            bc.Name = $"{StripArticle(bc.Name ?? typeName)} the Dread";
            bc.Title = AdventureTitle;
            bc.HitsMaxSeed = hits;
            bc.Hits = bc.HitsMax;
            bc.SetDamage(bc.DamageMin * 2, bc.DamageMax * 2);
            bc.Hue = 0x4001;
            bc.Tamable = false;
            bc.Fame *= 2;
            return bc;
        }
        catch
        {
            return null;
        }
    }

    private static string StripArticle(string name)
    {
        foreach (var article in new[] { "a ", "an ", "the " })
        {
            if (name.StartsWith(article, StringComparison.OrdinalIgnoreCase))
            {
                name = name[article.Length..];
                break;
            }
        }

        return name.Length > 0 ? char.ToUpperInvariant(name[0]) + name[1..] : name;
    }

    private static void End(string message)
    {
        if (_boss is { Deleted: false })
        {
            _boss.Delete();
        }

        _boss = null;
        World.Broadcast(0x3B2, false, message);
    }

    /// <summary>Called by ShardDeathEvents for every creature death.</summary>
    public static void OnCreatureDeath(BaseCreature bc, List<DamageStore> rights)
    {
        if (bc != _boss)
        {
            return;
        }

        _boss = null;
        World.Broadcast(0x3F, false, $"{bc.Name} has been slain in {_where}!");

        var minutes = ServerConfiguration.GetSetting("shard.rda.rewardBoostMinutes", 60);
        var gold = ServerConfiguration.GetSetting("shard.rda.topDamagerGold", 5000);

        bc.Corpse?.DropItem(new BossCrystal(Utility.RandomMinMax(3, 8)));

        PlayerMobile top = null;
        foreach (var ds in rights)
        {
            if (!ds.m_HasRight || ds.m_Mobile is not PlayerMobile pm)
            {
                continue;
            }

            top ??= pm;
            if (!pm.PlaceInBackpack(BoostScroll.CreateRandom(minutes)))
            {
                pm.BankBox?.DropItem(BoostScroll.CreateRandom(minutes));
            }

            pm.SendMessage(0x3F, "You receive a boost scroll for defeating the adventure boss.");
        }

        if (top == null)
        {
            return;
        }

        Banker.Deposit(top, gold);
        top.SendMessage(0x3F, $"{gold:N0} gold has been placed in your bank for dealing the most damage.");

        if (Utility.Random(100) < ServerConfiguration.GetSetting("shard.rda.deedChancePercent", 25))
        {
            Item deed = Utility.Random(4) switch
            {
                0 => new Deeds.PetBondingDeed(),
                1 => new Deeds.SlayerDeed(),
                2 => new Deeds.ChampionPerkDeed(),
                _ => new Deeds.ShardSkillScroll()
            };
            top.BankBox?.DropItem(deed);
            top.SendMessage(0x35, "A rare reward has been placed in your bank!");
        }
    }
}
