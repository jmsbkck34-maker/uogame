using System;
using System.Collections.Generic;
using Server.Mobiles;

namespace Server.Custom.Talismans;

/// <summary>
/// Hunter and Shapeshifter: picking a creature with Tracking marks its whole kind (all orcs) for a few minutes; your
/// hits on that kind deal +0.2% damage per Tracking point (+20% at GM).
/// </summary>
public static partial class TalismanSystem
{
    private static readonly TimeSpan TrackedTime = TimeSpan.FromMinutes(5);
    private static readonly Dictionary<Mobile, (Type Kind, DateTime Until)> _tracked = new();

    /// <summary>From the Tracking gump, when a creature is picked.</summary>
    public static void OnTracked(PlayerMobile pm, Mobile target)
    {
        if (target is not BaseCreature || GetActive(pm) is not { Kind: TalismanKind.Hunter or TalismanKind.Shapeshifter })
        {
            return;
        }

        _tracked[pm] = (target.GetType(), Core.Now + TrackedTime);
        pm.SendMessage(0x59B, $"You study the tracks: your blows find {target.Name}'s kind more easily for a while.");
    }

    private static int TrackedBonus(Mobile attacker, Mobile defender) =>
        attacker is PlayerMobile pm && _tracked.TryGetValue(pm, out var tr) && Core.Now < tr.Until &&
        defender.GetType() == tr.Kind && GetActive(pm) is { Kind: TalismanKind.Hunter or TalismanKind.Shapeshifter }
            ? (int)(pm.Skills[SkillName.Tracking].Value * 0.2)
            : 0;

    /// <summary>
    /// Shapeshifter: in a beast form, Animal Lore adds +0.5% melee damage per point (+50% at GM), with a staff or bare
    /// hands, and trains as you fight.
    /// </summary>
    private static int FormLoreBonus(PlayerMobile pm, Server.Items.BaseWeapon weapon)
    {
        if (weapon is Server.Items.BaseRanged)
        {
            return 0;
        }

        pm.CheckSkill(SkillName.AnimalLore, 0.0, pm.Skills[SkillName.AnimalLore].Cap);
        return (int)(pm.Skills[SkillName.AnimalLore].Value * 0.5);
    }
}
