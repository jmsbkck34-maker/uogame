using System.Collections.Generic;
using Server.Mobiles;

namespace Server.Custom.Bosses;

/// <summary>
/// Shard custom: each named boss has its own colour, different from the creature it's made from (a crimson Arch
/// Demon instead of a purple Balron). Applied after the boss enters the world, because the creature's model swap
/// (Creatures/CreatureModels) sets its normal colour on entering; CreatureModels leaves named bosses alone, so the
/// colour also survives restarts. Hues measured from hues.mul for an even dark-to-light ramp.
/// A boss whose name isn't listed keeps its normal colour.
/// </summary>
public static class BossLook
{
    private static readonly Dictionary<string, int> _hues = new()
    {
        ["the Arch Demon"] = 34,          // crimson (boss altar's default Balron)
        ["the Crypt King"] = 1360,        // royal gold (Ancient Lich)
        ["Vyrathax the Undying"] = 33,    // blood red (Ancient Wyrm)
        ["the Winter Tyrant"] = 1265,     // deep ice blue (Ice Fiend)
        ["Grubnak the Warlord"] = 44,     // war-paint rust (Ogre Lord)
        ["Old Grumbleguts"] = 467,        // bog green (Ettin)
        ["the Orc Warlord"] = 33,         // blood red (Orcish Lord)
        ["the Bone King"] = 20,           // deep violet (Lich Lord)
        ["the Daemon Prince"] = 1259,     // hellfire orange (Balron)
        ["the Ratman Chieftain"] = 387    // plague teal (Troll)
    };

    /// <summary>
    /// Bosses drawn on the 3D brute (tools/animforge/models/brute-3d, body 1885): the big humanoids. Their colour above
    /// tints the brute's grey-green skin.
    /// </summary>
    public const int BruteBody = 1885;

    private static readonly HashSet<string> _brutes = new()
    {
        "Grubnak the Warlord", "Old Grumbleguts", "the Orc Warlord", "the Ratman Chieftain"
    };

    public static bool IsBoss(Mobile m) => m?.Name != null && _hues.ContainsKey(m.Name);

    /// <summary>Gives a boss its colour; call after MoveToWorld. Unlisted names keep their normal colour.</summary>
    public static void Apply(BaseCreature boss)
    {
        if (boss?.Name != null && _hues.TryGetValue(boss.Name, out var hue))
        {
            boss.Hue = hue;
        }

        if (boss?.Name != null && _brutes.Contains(boss.Name) && new Body(BruteBody).Type == BodyType.Human)
        {
            boss.Body = BruteBody;
        }
    }
}
