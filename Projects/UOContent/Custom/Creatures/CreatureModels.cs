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
    private static readonly Dictionary<Type, int[]> _bodies = new()
    {
        [typeof(Orc)] = new[] { 1198 },
        [typeof(Ettin)] = new[] { 1199 },
        [typeof(Troll)] = new[] { 1200 },
        [typeof(Ogre)] = new[] { 1201 },
        [typeof(Lizardman)] = new[] { 1202 },
        [typeof(Ratman)] = new[] { 1203 },
        [typeof(HeadlessOne)] = new[] { 1204 },
        [typeof(Skeleton)] = new[] { 1205 },
        [typeof(Zombie)] = new[] { 1206 },
        [typeof(Ghoul)] = new[] { 1207 },
        [typeof(Harpy)] = new[] { 1208 },
        [typeof(GiantSpider)] = new[] { 1209 },
        [typeof(Gazer)] = new[] { 1210 },
        [typeof(Gargoyle)] = new[] { 1211 },
        [typeof(Corpser)] = new[] { 1212 },
        [typeof(Reaper)] = new[] { 1213 },
        [typeof(WaterElemental)] = new[] { 1214 },

        // Wolves: one design in brown and grey; the Dire Wolf is always the reddish one.
        [typeof(GreyWolf)] = new[] { 1215, 1216 },
        [typeof(TimberWolf)] = new[] { 1215, 1216 },
        [typeof(DireWolf)] = new[] { 1225 },
        // Bears: one design in light brown, dark brown and black.
        [typeof(BrownBear)] = new[] { 1217, 1218, 1219 },
        [typeof(BlackBear)] = new[] { 1217, 1218, 1219 },
        [typeof(GrizzlyBear)] = new[] { 1217, 1218, 1219 },
        [typeof(Cougar)] = new[] { 1220 },
        [typeof(Panther)] = new[] { 1221 },
        [typeof(Hind)] = new[] { 1222 },
        [typeof(GreatHart)] = new[] { 1223 },
        [typeof(Boar)] = new[] { 1224 }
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
        if (!Enabled || bc.Deleted || bc.IsDeadPet || !_bodies.TryGetValue(bc.GetType(), out var bodies) ||
            Array.IndexOf(bodies, (int)bc.Body) >= 0)
        {
            return false;
        }

        var built = Array.FindAll(bodies, Built);
        if (built.Length == 0)
        {
            return false;
        }

        bc.Body = built[Utility.Random(built.Length)];
        bc.Hue = 0; // a drawn model: a hue would tint all of it
        return true;
    }
}
