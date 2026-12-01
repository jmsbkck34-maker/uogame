using System;
using System.Collections.Generic;
using ModernUO.Serialization;
using Server.Engines.Spawners;
using Server.Items;
using Server.Mobiles;
using Server.Network;

namespace Server.Custom.Dungeons;

/// <summary>
/// Shard custom: the custom dungeons are event dungeons. They stay closed (no spawns, no way in)
/// until a player kills a high-end creature, which has a small chance to tear open a rift on
/// the spot. While a rift is open the dungeon spawns; every kill inside counts toward its
/// miniboss. The miniboss drops special rewards (see <see cref="EventRewards"/>), then the
/// rift collapses and anyone still inside is sent to West Britain Bank.
/// Staff: [EventDungeon (status, open, close, boss). Players: [rifts.
/// </summary>
public static class EventDungeons
{
    public class ActiveEvent
    {
        public ShardDungeons.DungeonInfo Dungeon;
        public Point3D RiftLocation;
        public Map RiftMap;
        public EventRift Rift;
        public DateTime Ends;
        public int Kills;
        public int KillsNeeded;
        public BaseCreature Boss;
        public bool BossSlain;
        public Timer Timer;
        public bool Warned10;
        public bool Warned2;
    }

    private static readonly Dictionary<string, ActiveEvent> _active = new();
    private static DateTime _nextTrigger;

    // ---------------------------------------------------------------- settings
    private static bool Enabled => ServerConfiguration.GetSetting("shard.eventDungeons.enabled", true);
    private static int MinFame => ServerConfiguration.GetSetting("shard.eventDungeons.triggerMinFame", 15000);
    private static int ChancePerThousand => ServerConfiguration.GetSetting("shard.eventDungeons.triggerChancePerThousand", 30);
    private static int MaxOpen => ServerConfiguration.GetSetting("shard.eventDungeons.maxOpenAtOnce", 1);
    private static TimeSpan Duration => ServerConfiguration.GetSetting("shard.eventDungeons.duration", TimeSpan.FromMinutes(45));
    private static TimeSpan Cooldown => ServerConfiguration.GetSetting("shard.eventDungeons.cooldownBetweenRifts", TimeSpan.FromMinutes(60));
    private static TimeSpan AfterBoss => ServerConfiguration.GetSetting("shard.eventDungeons.closeAfterBoss", TimeSpan.FromMinutes(5));
    private static int KillsForBoss => ServerConfiguration.GetSetting("shard.eventDungeons.killsForBoss", 200);
    private static int YoungKillsForBoss => ServerConfiguration.GetSetting("shard.eventDungeons.youngKillsForBoss", 60);

    public static IReadOnlyDictionary<string, ActiveEvent> Active => _active;

    public static void Initialize()
    {
        CommandSystem.Register("EventDungeon", AccessLevel.GameMaster, OnStaffCommand);
        CommandSystem.Register("Rifts", AccessLevel.Player, e => ShowRifts(e.Mobile));
        EventSink.ServerStarted += ConvertToEventMode;
    }

    public static bool IsOpen(string dungeon) => _active.ContainsKey(dungeon);

    public static ShardDungeons.DungeonInfo DungeonAt(Point3D p, Map map)
    {
        if (map != Map.Felucca)
        {
            return null;
        }

        foreach (var d in ShardDungeons.Dungeons)
        {
            if (p.X >= d.Area.X1 && p.X <= d.Area.X2 && p.Y >= d.Area.Y1 && p.Y <= d.Area.Y2)
            {
                return d;
            }
        }

        return null;
    }

    // ---------------------------------------------------------------- startup

    /// <summary>
    /// Every start: closes all dungeons (event state doesn't survive a restart), removes the old
    /// permanent town portals and kill totems, and stops the dungeon spawners.
    /// </summary>
    private static void ConvertToEventMode()
    {
        var remove = new List<Item>();
        var spawners = new List<BaseSpawner>();
        foreach (var item in World.Items.Values)
        {
            switch (item)
            {
                case EventRift:
                case Bosses.KillTotem { DungeonTag.Length: > 0 }:
                case ShardPortal p when DungeonAt(p.Location, p.Map) == null && DungeonAt(p.Destination, p.DestinationMap) != null:
                    remove.Add(item);
                    break;
                case BaseSpawner s when s.Name?.StartsWith(ShardDungeons.Tag, StringComparison.Ordinal) == true:
                    spawners.Add(s);
                    break;
            }
        }

        foreach (var item in remove)
        {
            item.Delete();
        }

        foreach (var s in spawners)
        {
            s.Stop();
            s.RemoveSpawns();
        }

        if (remove.Count + spawners.Count > 0)
        {
            Console.WriteLine($"Shard: event dungeons closed ({spawners.Count} spawners stopped, {remove.Count} old portals/totems removed).");
        }
    }

    // ---------------------------------------------------------------- deaths

    /// <summary>Called by <see cref="ShardDeathEvents"/> for every creature death.</summary>
    public static void OnCreatureDeath(BaseCreature bc, PlayerMobile topPlayer, List<DamageStore> rights)
    {
        var deathSpot = bc.Location;
        var dungeon = DungeonAt(deathSpot, bc.Map);

        if (dungeon != null)
        {
            if (_active.TryGetValue(dungeon.Name, out var ev))
            {
                if (bc == ev.Boss)
                {
                    BossSlain(ev, rights);
                }
                else if (!ev.BossSlain && ev.Boss == null)
                {
                    ev.Kills++;
                    if (ev.Kills >= ev.KillsNeeded)
                    {
                        SpawnBoss(ev);
                    }
                    else if (ev.Kills % 25 == 0)
                    {
                        Tell(ev, 0x3B2, $"The rift trembles: {ev.Kills} of {ev.KillsNeeded} creatures slain.");
                    }
                }
            }

            return;
        }

        if (!Enabled || topPlayer == null || bc.Fame < MinFame || bc.Map != Map.Felucca ||
            _active.Count >= MaxOpen || Core.Now < _nextTrigger || Utility.Random(1000) >= ChancePerThousand)
        {
            return;
        }

        var pool = new List<ShardDungeons.DungeonInfo>();
        foreach (var d in ShardDungeons.Dungeons)
        {
            if (!d.YoungOnly && !_active.ContainsKey(d.Name))
            {
                pool.Add(d);
            }
        }

        if (pool.Count > 0)
        {
            Open(pool.RandomElement(), deathSpot, bc.Map, topPlayer);
        }
    }

    // ---------------------------------------------------------------- open / boss / close

    public static ActiveEvent Open(ShardDungeons.DungeonInfo d, Point3D riftSpot, Map map, Mobile openedBy)
    {
        if (_active.ContainsKey(d.Name))
        {
            return null;
        }

        var ev = new ActiveEvent
        {
            Dungeon = d,
            RiftLocation = riftSpot,
            RiftMap = map,
            Ends = Core.Now + Duration,
            KillsNeeded = d.YoungOnly ? YoungKillsForBoss : KillsForBoss
        };
        _active[d.Name] = ev;

        foreach (var s in Spawners(d))
        {
            s.Start();
            s.Respawn();
        }

        ev.Rift = new EventRift(d.Name, new Point3D(d.Entrance.X, d.Entrance.Y, d.Entrance.Z));
        ev.Rift.MoveToWorld(riftSpot, map);
        Effects.PlaySound(riftSpot, map, 0x20E);
        Effects.SendLocationEffect(riftSpot, map, 0x3728, 30, 10, 0x47E, 0);

        var where = Region.Find(riftSpot, map)?.Name is { Length: > 0 } name ? $"in {name}" : $"at {riftSpot.X}, {riftSpot.Y}";
        World.Broadcast(
            0x47E,
            false,
            $"A rift to {d.Name} has torn open {where}! Slay {ev.KillsNeeded} of its creatures to draw out its master. " +
            $"It closes in {(int)Duration.TotalMinutes} minutes. (Type [rifts to find it.)"
        );
        openedBy?.SendMessage(0x47E, "The death throes of your foe tear a rift in the world!");

        ev.Timer = Timer.DelayCall(TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(30), () => Tick(ev));
        return ev;
    }

    private static void Tick(ActiveEvent ev)
    {
        var left = ev.Ends - Core.Now;
        if (left <= TimeSpan.Zero)
        {
            Close(ev, ev.BossSlain ? "The rift collapses." : "The rift collapses before its master could be defeated.");
            return;
        }

        if (!ev.Warned10 && left <= TimeSpan.FromMinutes(10) && !ev.BossSlain)
        {
            ev.Warned10 = true;
            Tell(ev, 0x22, $"The rift to {ev.Dungeon.Name} grows unstable: 10 minutes remain.");
        }

        if (!ev.Warned2 && left <= TimeSpan.FromMinutes(2))
        {
            ev.Warned2 = true;
            Tell(ev, 0x22, "The rift is collapsing! Two minutes until everyone inside is cast out.");
        }
    }

    private static void SpawnBoss(ActiveEvent ev)
    {
        var info = ev.Dungeon.Boss;
        var type = info?.Type != null ? AssemblyHandler.FindTypeByName(info.Type) : null;
        if (type == null || !typeof(BaseCreature).IsAssignableFrom(type))
        {
            Tell(ev, 0x22, "[Staff] This dungeon has no valid boss type in ShardDungeons.json.");
            return;
        }

        var boss = (BaseCreature)Activator.CreateInstance(type);
        boss.Name = info.Name ?? boss.Name;
        boss.HitsMaxSeed = Math.Max(1, boss.HitsMax * 4);
        boss.Hits = boss.HitsMax;
        boss.SetDamage(boss.DamageMin * 2, boss.DamageMax * 2);
        boss.Fame = Math.Max(boss.Fame * 2, 20000);
        boss.Karma = -Math.Abs(boss.Fame);
        boss.Tamable = false;

        var room = ev.Dungeon.Rooms[ev.Dungeon.BossRoom];
        var spot = ShardDungeons.FindSpot(Map.Felucca, new Point3D(room.Cx, room.Cy, 0), 4);
        boss.Home = spot;
        boss.RangeHome = 12;
        boss.MoveToWorld(spot, Map.Felucca);
        Bosses.BossLook.Apply(boss); // after the model swap on entering the world
        ev.Boss = boss;

        Effects.PlaySound(spot, Map.Felucca, 0x29);
        Effects.SendLocationEffect(spot, Map.Felucca, 0x3709, 30, 10, 0x47E, 0);
        World.Broadcast(0x22, false, $"{Capitalize(boss.Name)} has risen in {ev.Dungeon.Name}!");
    }

    private static void BossSlain(ActiveEvent ev, List<DamageStore> rights)
    {
        ev.BossSlain = true;
        ev.Boss = null;
        World.Broadcast(0x3F, false, $"The master of {ev.Dungeon.Name} has been slain! The rift will collapse shortly.");
        EventRewards.Give(ev.Dungeon, rights);

        var closeAt = Core.Now + AfterBoss;
        if (closeAt < ev.Ends)
        {
            ev.Ends = closeAt;
        }

        ev.Warned10 = true;
        ev.Warned2 = ev.Ends - Core.Now <= TimeSpan.FromMinutes(2);
    }

    public static void Close(ActiveEvent ev, string message)
    {
        if (!_active.Remove(ev.Dungeon.Name))
        {
            return;
        }

        ev.Timer?.Stop();
        ev.Rift?.Delete();

        if (ev.Boss is { Deleted: false } boss)
        {
            boss.Delete();
        }

        foreach (var s in Spawners(ev.Dungeon))
        {
            s.Stop();
            s.RemoveSpawns();
        }

        // Send everyone (and their corpses and pets) to the West Britain Bank portal spot.
        var town = ShardDungeons.FindSpot(
            Map.Felucca,
            new Point3D(ev.Dungeon.TownPortal.X, ev.Dungeon.TownPortal.Y, ev.Dungeon.TownPortal.Z),
            6
        );
        var bounds = AreaOf(ev.Dungeon);
        var players = new List<Mobile>();
        var corpses = new List<Item>();
        foreach (var m in Map.Felucca.GetMobilesInBounds(bounds))
        {
            if (m.Player)
            {
                players.Add(m);
            }
        }

        foreach (var item in Map.Felucca.GetItemsInBounds(bounds))
        {
            if (item is Corpse { Owner: PlayerMobile })
            {
                corpses.Add(item);
            }
        }

        foreach (var m in players)
        {
            m.SendMessage(0x22, message);
            BaseCreature.TeleportPets(m, town, Map.Felucca);
            m.MoveToWorld(town, Map.Felucca);
        }

        foreach (var c in corpses)
        {
            c.MoveToWorld(town, Map.Felucca);
        }

        World.Broadcast(0x3B2, false, $"The rift to {ev.Dungeon.Name} has closed.");
        _nextTrigger = Core.Now + Cooldown;
    }

    public static void CloseAll(string message)
    {
        foreach (var ev in new List<ActiveEvent>(_active.Values))
        {
            Close(ev, message);
        }

        _nextTrigger = Core.Now;
    }

    // ---------------------------------------------------------------- helpers

    private static string Capitalize(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s[1..];

    private static Rectangle2D AreaOf(ShardDungeons.DungeonInfo d) =>
        new(new Point2D(d.Area.X1, d.Area.Y1), new Point2D(d.Area.X2 + 1, d.Area.Y2 + 1));

    private static List<BaseSpawner> Spawners(ShardDungeons.DungeonInfo d)
    {
        var list = new List<BaseSpawner>();
        var prefix = $"{ShardDungeons.Tag}: {d.Name} ";
        foreach (var item in World.Items.Values)
        {
            if (item is BaseSpawner s && s.Name?.StartsWith(prefix, StringComparison.Ordinal) == true)
            {
                list.Add(s);
            }
        }

        return list;
    }

    private static void Tell(ActiveEvent ev, int hue, string text)
    {
        foreach (var ns in NetState.Instances)
        {
            if (ns.Mobile is { } m && DungeonAt(m.Location, m.Map) == ev.Dungeon)
            {
                m.SendMessage(hue, text);
            }
        }
    }

    private static string Describe(ActiveEvent ev)
    {
        var left = ev.Ends - Core.Now;
        var progress = ev.BossSlain ? "master slain" : ev.Boss != null ? "master has risen" : $"{ev.Kills}/{ev.KillsNeeded} kills";
        var where = (ev.RiftMap == null ? null : Region.Find(ev.RiftLocation, ev.RiftMap)?.Name) is { Length: > 0 } name ? $"{name} ({ev.RiftLocation.X}, {ev.RiftLocation.Y})" : $"{ev.RiftLocation.X}, {ev.RiftLocation.Y}";
        return $"{ev.Dungeon.Name}: rift at {where}, {progress}, closes in {Murder.MurderPenalty.FormatTime(left)}";
    }

    private static void ShowRifts(Mobile m)
    {
        if (_active.Count == 0)
        {
            m.SendMessage("No rifts are open. Slaying powerful creatures may tear one open.");
            return;
        }

        foreach (var ev in _active.Values)
        {
            m.SendMessage(0x47E, Describe(ev));
        }
    }

    private static void OnStaffCommand(CommandEventArgs e)
    {
        var m = e.Mobile;
        var sub = e.Length > 0 ? e.GetString(0).ToLowerInvariant() : "status";
        var rest = e.Length > 1 ? string.Join(" ", e.Arguments, 1, e.Length - 1) : "";

        switch (sub)
        {
            case "open":
                {
                    var d = Find(rest);
                    if (d == null)
                    {
                        m.SendMessage($"Usage: [EventDungeon open <name>. Dungeons: {Names()}");
                        return;
                    }

                    if (Open(d, m.Location, m.Map, null) == null)
                    {
                        m.SendMessage($"{d.Name} is already open.");
                    }

                    return;
                }
            case "close":
                {
                    var list = new List<ActiveEvent>();
                    foreach (var ev in _active.Values)
                    {
                        if (rest.Length == 0 || rest == "all" || ev.Dungeon.Name.Contains(rest, StringComparison.OrdinalIgnoreCase))
                        {
                            list.Add(ev);
                        }
                    }

                    foreach (var ev in list)
                    {
                        Close(ev, "A staff member has closed the rift.");
                    }

                    _nextTrigger = Core.Now; // staff closing doesn't start the cooldown
                    m.SendMessage($"Closed {list.Count} rift(s).");
                    return;
                }
            case "boss":
                {
                    var d = DungeonAt(m.Location, m.Map);
                    if (d == null || !_active.TryGetValue(d.Name, out var ev) || ev.Boss != null || ev.BossSlain)
                    {
                        m.SendMessage("Stand inside an open event dungeon whose master hasn't appeared yet.");
                        return;
                    }

                    ev.Kills = ev.KillsNeeded;
                    SpawnBoss(ev);
                    return;
                }
            case "reset":
                _nextTrigger = Core.Now;
                m.SendMessage("Rift cooldown cleared.");
                return;
            default:
                m.SendMessage($"Event dungeons: {(Enabled ? "on" : "off")}. A {ChancePerThousand / 10.0:0.#}% chance per kill of a creature with {MinFame:N0}+ fame.");
                m.SendMessage(_nextTrigger > Core.Now ? $"Next rift possible in {Murder.MurderPenalty.FormatTime(_nextTrigger - Core.Now)}." : "A rift can open now.");
                ShowRifts(m);
                m.SendMessage("Commands: [EventDungeon open <name> | close [name|all] | boss | reset");
                return;
        }
    }

    private static ShardDungeons.DungeonInfo Find(string text)
    {
        if (text.Length == 0)
        {
            return null;
        }

        foreach (var d in ShardDungeons.Dungeons)
        {
            if (d.Name.Contains(text, StringComparison.OrdinalIgnoreCase))
            {
                return d;
            }
        }

        return null;
    }

    private static string Names()
    {
        var names = new List<string>();
        foreach (var d in ShardDungeons.Dungeons)
        {
            names.Add(d.Name);
        }

        return string.Join(", ", names);
    }
}

/// <summary>Shard custom: a temporary rift into an event dungeon. Removed when the event ends (or at restart).</summary>
[SerializationGenerator(0)]
public partial class EventRift : Item
{
    [SerializableField(0)]
    private string _dungeon;

    [SerializableField(1)]
    private Point3D _destination;

    public EventRift(string dungeon, Point3D destination) : base(0xDDA)
    {
        Movable = false;
        Light = LightType.Circle300;
        Hue = 0x47E;
        _dungeon = dungeon;
        _destination = destination;
    }

    public override string DefaultName => $"a rift to {_dungeon}";

    public override bool OnMoveOver(Mobile m)
    {
        if (!m.Player || !EventDungeons.IsOpen(_dungeon))
        {
            return true;
        }

        if (m.Criminal || m.Spell != null)
        {
            m.SendMessage("You cannot use the rift right now.");
            return true;
        }

        BaseCreature.TeleportPets(m, _destination, Map.Felucca);
        m.MoveToWorld(_destination, Map.Felucca);
        m.PlaySound(0x1FE);
        return false;
    }
}
