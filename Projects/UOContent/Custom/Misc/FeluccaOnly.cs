using System.Collections.Generic;
using Server.Custom.Prologue;
using Server.Items;
using Server.Mobiles;
using Server.Multis;

namespace Server.Custom.Misc;

/// <summary>
/// Shard custom: the world is Felucca only. The other facets (Trammel, Ilshenar, Malas, Tokuno, Ter Mur)
/// stay registered so stock code that names them keeps working, but nothing reaches them:
/// - a player (not staff) who lands on another facet by any route (Help, a rune, a gate, a quest, a
///   teleporter, logging in there) is moved straight back to Felucca: the same spot from Trammel (same
///   land), otherwise Kaelin's Sanctum;
/// - at server start, everything left on the other facets (spawners, creatures, decoration) is deleted,
///   and Felucca teleporters that lead off Felucca are removed. Players' houses and anything in them are kept.
/// Turn off with shard.world.feluccaOnly = false.
/// </summary>
public static class FeluccaOnly
{
    public static bool Enabled { get; private set; }

    public static void Configure()
    {
        Enabled = ServerConfiguration.GetOrUpdateSetting("shard.world.feluccaOnly", true);
    }

    public static void Initialize()
    {
        if (Enabled)
        {
            EventSink.ServerStarted += Sweep;
        }
    }

    private static bool OffFelucca(Map map) => map != null && map != Map.Felucca && map != Map.Internal;

    /// <summary>Called from PlayerMobile.OnMapChange.</summary>
    public static void CheckPlayer(Mobile m)
    {
        if (!Enabled || m.AccessLevel > AccessLevel.Player || !OffFelucca(m.Map))
        {
            return;
        }

        // After the current move finishes (a teleport or login is still in progress).
        Timer.StartTimer(() => SendHome(m));
    }

    private static void SendHome(Mobile m)
    {
        if (m.Deleted || m.AccessLevel > AccessLevel.Player || !OffFelucca(m.Map))
        {
            return;
        }

        var from = m.Map;
        var dest = KaelinSanctum.ArrivalSpot;

        if (from == Map.Trammel && Map.Felucca.CanSpawnMobile(m.Location))
        {
            dest = m.Location;
        }

        BaseCreature.TeleportPets(m, dest, Map.Felucca);
        m.MoveToWorld(dest, Map.Felucca);
        m.SendMessage(0x8A5, "Only Felucca remains of the world. You find yourself back on its soil.");
    }

    private static void Sweep()
    {
        var items = new List<Item>();
        var mobiles = new List<Mobile>();
        var players = new List<Mobile>();

        foreach (var item in World.Items.Values)
        {
            if (item.Parent != null || item.Deleted)
            {
                continue;
            }

            if (item.Map == Map.Felucca &&
                (item is Teleporter tp && OffFelucca(tp.MapDest) || item is Moongate gate && OffFelucca(gate.TargetMap)))
            {
                items.Add(item); // a link off Felucca
            }
            else if (OffFelucca(item.Map) && !IsPlayerProperty(item))
            {
                items.Add(item);
            }
        }

        foreach (var m in World.Mobiles.Values)
        {
            if (m.Deleted || !OffFelucca(m.Map))
            {
                continue;
            }

            if (m.Player)
            {
                players.Add(m);
            }
            else if (m is not BaseCreature { Controlled: true } && m is not BaseCreature { Summoned: true })
            {
                mobiles.Add(m);
            }
        }

        foreach (var m in mobiles)
        {
            m.Delete();
        }

        foreach (var item in items)
        {
            item.Delete();
        }

        // Logged-out players sit on the internal map, so these are only ones parked there by staff tools.
        foreach (var m in players)
        {
            CheckPlayer(m);
        }

        if (items.Count + mobiles.Count > 0)
        {
            Server.Logging.LogFactory.GetLogger(typeof(FeluccaOnly)).Information(
                "Shard: Felucca only, removed {Items} items and {Mobiles} creatures from the other facets.",
                items.Count, mobiles.Count);
        }
    }

    private static bool IsPlayerProperty(Item item)
    {
        if (item is BaseHouse house)
        {
            return house.Owner != null;
        }

        return BaseHouse.FindHouseAt(item) is { Owner: not null };
    }
}
