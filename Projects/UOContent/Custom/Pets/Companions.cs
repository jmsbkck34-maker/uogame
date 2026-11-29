using Server.Mobiles;

namespace Server.Custom.Pets;

/// <summary>
/// Shard custom: companions (cats and dogs). Anyone can tame one, every time, with no Animal Taming or
/// Animal Lore needed, and anyone can lore one. They start at 25 hits, 25 str, 25 dex, 15 int.
/// Wild ones already in the world are brought to those stats at start; tamed ones are left alone.
/// </summary>
public static class Companions
{
    public const int StartHits = 25;
    public const int StartStr = 25;
    public const int StartDex = 25;
    public const int StartInt = 15;

    public static bool IsCompanion(BaseCreature c) => c is Cat or Dog;

    public static void ApplyStartStats(BaseCreature c)
    {
        c.SetStr(StartStr);
        c.SetDex(StartDex);
        c.SetInt(StartInt);
        c.SetHits(StartHits);
        c.MinTameSkill = 0.0;
    }

    public static void Initialize()
    {
        var n = 0;
        foreach (var m in World.Mobiles.Values)
        {
            if (m is BaseCreature { Controlled: false, IsDeadPet: false } bc && IsCompanion(bc) &&
                (bc.RawStr != StartStr || bc.HitsMaxSeed != StartHits || bc.MinTameSkill != 0.0))
            {
                ApplyStartStats(bc);
                n++;
            }
        }

        if (n > 0)
        {
            Server.Logging.LogFactory.GetLogger(typeof(Companions))
                .Information("Companions: {Count} wild cats and dogs set to starting stats", n);
        }
    }
}
