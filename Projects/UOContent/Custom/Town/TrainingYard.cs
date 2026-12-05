using System;
using Server.Items;

namespace Server.Custom.Town;

/// <summary>
/// Shard: a training yard outside the Britain smithy (owner, 5 Dec 2026). Two training dummies for melee weapons and an
/// archery butte for bows and crossbows, all training weapon skills up to 50 (the stock ones stop at 25). Placed at
/// startup if missing, on the nearest open outdoor ground (walkable, nothing overhead) to the smithy. Staff can move
/// them with [move; once placed they stay where they are.
/// </summary>
public static class TrainingYard
{
    public const double MaxSkill = 50.0;

    private static readonly Point3D Smithy = new(1418, 1547, 30); // the Britain blacksmith's spawn point

    public static void Initialize()
    {
        EventSink.ServerStarted += Place;
    }

    private static void Place()
    {
        var map = Map.Felucca;
        if (map == null)
        {
            return;
        }

        // already there (or moved by staff): only lift the caps of any stock ones nearby
        var found = false;
        foreach (var item in map.GetItemsInRange(Smithy, 20))
        {
            if (item is TrainingDummy d && d.MaxSkill < MaxSkill && d.Map == map)
            {
                d.MaxSkill = MaxSkill;
            }

            if (item is TrainingDummy { Name: "a training dummy (to 50)" } or ArcheryButte { Name: "an archery butte (to 50)" })
            {
                found = true;
            }
        }

        if (found)
        {
            return;
        }

        if (!FindSpot(map, out var spot))
        {
            Console.WriteLine("Shard: training yard: no open outdoor spot near the Britain smithy; place one with [add TrainingDummy");
            return;
        }

        var d1 = new TrainingDummy(0x1074) { Movable = false, Name = "a training dummy (to 50)", MaxSkill = MaxSkill };
        var d2 = new TrainingDummy(0x1074) { Movable = false, Name = "a training dummy (to 50)", MaxSkill = MaxSkill };
        var butte = new ArcheryButte(0x100A) { Movable = false, Name = "an archery butte (to 50)", MaxSkill = MaxSkill };
        d1.MoveToWorld(spot, map);
        d2.MoveToWorld(new Point3D(spot.X + 2, spot.Y, spot.Z), map);
        butte.MoveToWorld(new Point3D(spot.X + 4, spot.Y, spot.Z), map);
        Console.WriteLine($"Shard: training yard placed outside the Britain smithy at {spot}.");
    }

    // Five tiles in a row (dummy, gap, dummy, gap, butte), each walkable, at one height, with nothing overhead; the
    // nearest such row to the smithy, from 4 tiles out (outside its walls) to 14.
    private static bool FindSpot(Map map, out Point3D spot)
    {
        for (var r = 4; r <= 14; r++)
        {
            for (var dy = -r; dy <= r; dy++)
            {
                for (var dx = -r; dx <= r; dx++)
                {
                    if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != r)
                    {
                        continue;
                    }

                    int x = Smithy.X + dx, y = Smithy.Y + dy;
                    var z = map.GetAverageZ(x, y);
                    var ok = true;
                    for (var i = 0; i < 5 && ok; i++)
                    {
                        ok = map.GetAverageZ(x + i, y) == z && map.CanFit(x + i, y, z, 16, false, true) && Outdoors(map, x + i, y, z)
                             && map.CanFit(x + i, y + 1, z, 16, false, true); // room to stand in front
                    }

                    if (ok)
                    {
                        spot = new Point3D(x, y, z);
                        return true;
                    }
                }
            }
        }

        spot = Point3D.Zero;
        return false;
    }

    private static bool Outdoors(Map map, int x, int y, int z)
    {
        foreach (var tile in map.Tiles.GetStaticAndMultiTiles(x, y))
        {
            if (tile.Z > z + 4)
            {
                return false; // a roof, floor above, or anything overhead: inside a building
            }
        }

        return true;
    }
}
