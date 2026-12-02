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
        ["the Crypt Queen"] = 1360,       // royal gold (Ancient Lich; was the Crypt King)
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

    /// <summary>Bosses on their own Mixamo models (tools/animforge/build3d.py, "3d/prebuilt models"): body per boss.</summary>
    private static readonly Dictionary<string, int> _models = new()
    {
        ["the Winter Tyrant"] = 1897, // the horned blue-furred beast (boss1)
        ["the Crypt Queen"] = 1898,   // the crowned sorceress queen (boss2)
        ["the Bone King"] = 1899,     // the gaunt grey warlord (boss3)
        ["the Daemon Prince"] = 1955  // the horned daemon
    };

    public static bool IsBoss(Mobile m) => m?.Name != null && _hues.ContainsKey(m.Name);

    /// <summary>Gives a boss its colour; call after MoveToWorld. Unlisted names keep their normal colour.</summary>
    public static void Apply(BaseCreature boss)
    {
        if (boss?.Name != null && _hues.TryGetValue(boss.Name, out var hue))
        {
            boss.Hue = hue;
        }

        if (boss?.Name != null && _models.TryGetValue(boss.Name, out var model) && new Body(model).Type == BodyType.Human)
        {
            boss.Body = model;
            boss.Hue = 0; // a detailed model keeps its own colours (a hue would tint all of it)
        }

        if (boss?.Name != null && _brutes.Contains(boss.Name) && new Body(BruteBody).Type == BodyType.Human)
        {
            boss.Body = BruteBody;
        }
    }
}
