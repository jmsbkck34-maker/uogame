using System;
using System.Collections.Generic;
using Server.Mobiles;

namespace Server.Custom.Creatures;

/// <summary>
/// Shard custom: creature reskins. Common creatures switch to the shard's own art (tools/animforge/models)
/// as soon as that model is built: the server's body table then lists the body, and every creature of
/// that type takes it when it spawns (and existing ones when the server starts). Creatures whose art isn't
/// built yet keep their normal look, so the table can list the whole batch in advance.
/// Turn off with shard.creatures.reskins = false (no further creatures are changed).
/// </summary>
public static class CreatureModels
{
    public static bool Enabled => ServerConfiguration.GetSetting("shard.creatures.reskins", true);

    // Reskin batch 1 (see "Monster Reskins.md"): monsters 1198-1214, wildlife 1215-1224.
    private static readonly Dictionary<Type, int> _bodies = new()
    {
        [typeof(Orc)] = 1198,
        [typeof(Ettin)] = 1199,
        [typeof(Troll)] = 1200,
        [typeof(Ogre)] = 1201,
        [typeof(Lizardman)] = 1202,
        [typeof(Ratman)] = 1203,
        [typeof(HeadlessOne)] = 1204,
        [typeof(Skeleton)] = 1205,
        [typeof(Zombie)] = 1206,
        [typeof(Ghoul)] = 1207,
        [typeof(Harpy)] = 1208,
        [typeof(GiantSpider)] = 1209,
        [typeof(Gazer)] = 1210,
        [typeof(Gargoyle)] = 1211,
        [typeof(Corpser)] = 1212,
        [typeof(Reaper)] = 1213,
        [typeof(WaterElemental)] = 1214,

        [typeof(GreyWolf)] = 1215,
        [typeof(TimberWolf)] = 1216,
        [typeof(BrownBear)] = 1217,
        [typeof(BlackBear)] = 1218,
        [typeof(GrizzlyBear)] = 1219,
        [typeof(Cougar)] = 1220,
        [typeof(Panther)] = 1221,
        [typeof(Hind)] = 1222,
        [typeof(GreatHart)] = 1223,
        [typeof(Boar)] = 1224
    };

    public static void Initialize()
    {
        EventSink.ServerStarted += () =>
        {
            var changed = 0;
            foreach (var m in World.Mobiles.Values)
            {
                if (m is BaseCreature bc && Apply(bc))
                {
                    changed++;
                }
            }

            if (changed > 0)
            {
                Server.Logging.LogFactory.GetLogger(typeof(CreatureModels)).Information("Shard: reskinned {Count} creatures.", changed);
            }
        };
    }

    private static bool Built(int body) => new Body(body).Type != BodyType.Empty;

    /// <summary>Gives the creature its shard model if one is built. Returns true if it changed.</summary>
    public static bool Apply(BaseCreature bc)
    {
        if (!Enabled || bc.Deleted || bc.IsDeadPet || !_bodies.TryGetValue(bc.GetType(), out var body) || bc.Body == body ||
            !Built(body))
        {
            return false;
        }

        bc.Body = body;
        bc.Hue = 0; // a drawn model: a hue would tint all of it
        return true;
    }
}
