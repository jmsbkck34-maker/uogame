using System;
using System.Text.RegularExpressions;
using Server.Engines.Craft;
using Server.Items;

namespace Server.Custom.Crafting;

/// <summary>
/// Shard custom: pick any potion of a family (heal, cure, refresh, agility, strength, poison, explosion) and
/// the alchemist brews the best tier they can: the highest tier they have reagents for with at least a
/// 50% success chance (shard.alchemy.bestTierChancePercent). Below GM, if that tier is too easy to teach
/// anything (skill at or above its maximum), it moves up to the next tier that still gives skill gains,
/// so practice never stalls. Skill gain itself is the classic UOR rule: you only learn from items still
/// below their maximum skill, and the harder the item (lower success), the faster you learn.
/// Turn off with shard.alchemy.bestTier = false.
/// </summary>
public static class PotionTiers
{
    private static readonly Type[][] _families =
    {
        new[] { typeof(LesserHealPotion), typeof(HealPotion), typeof(GreaterHealPotion) },
        new[] { typeof(LesserCurePotion), typeof(CurePotion), typeof(GreaterCurePotion) },
        new[] { typeof(RefreshPotion), typeof(TotalRefreshPotion) },
        new[] { typeof(AgilityPotion), typeof(GreaterAgilityPotion) },
        new[] { typeof(StrengthPotion), typeof(GreaterStrengthPotion) },
        new[] { typeof(LesserPoisonPotion), typeof(PoisonPotion), typeof(GreaterPoisonPotion), typeof(DeadlyPoisonPotion) },
        new[] { typeof(LesserExplosionPotion), typeof(ExplosionPotion), typeof(GreaterExplosionPotion) }
    };

    public static bool Enabled => ServerConfiguration.GetSetting("shard.alchemy.bestTier", true);

    /// <summary>Potions stack (shard.potions.stack); stock rules only stack them from Mondain's Legacy on.</summary>
    public static bool PotionsStack => ServerConfiguration.GetSetting("shard.potions.stack", true);

    public static void Initialize()
    {
        // Potions made before this setting were saved as non-stacking: make them stack too.
        EventSink.ServerStarted += () =>
        {
            if (!PotionsStack)
            {
                return;
            }

            foreach (var item in World.Items.Values)
            {
                if (item is BasePotion { Stackable: false } potion)
                {
                    potion.Stackable = true;
                }
            }
        };
    }
    private static double MinChance => ServerConfiguration.GetSetting("shard.alchemy.bestTierChancePercent", 50) / 100.0;

    /// <summary>The tier to brew instead of <paramref name="chosen"/> (or <paramref name="chosen"/> itself).</summary>
    public static CraftItem Pick(Mobile from, CraftItem chosen, CraftSystem system, Type typeRes)
    {
        if (!Enabled || system is not DefAlchemy || from.Backpack == null)
        {
            return chosen;
        }

        var family = Array.Find(_families, f => Array.IndexOf(f, chosen.ItemType) >= 0);
        if (family == null)
        {
            return chosen;
        }

        // Tiers you can attempt right now (skill above the minimum, reagents and bottles in your pack), lowest first.
        var tiers = new CraftItem[family.Length];
        var chances = new double[family.Length];
        var any = false;
        for (var i = 0; i < family.Length; i++)
        {
            var ci = system.CraftItems.SearchFor(family[i]);
            if (ci == null || !HasResources(from, ci))
            {
                continue;
            }

            var chance = ci.GetSuccessChance(from, typeRes, system, false, out var allSkills);
            if (!allSkills || chance <= 0)
            {
                continue;
            }

            tiers[i] = ci;
            chances[i] = chance;
            any = true;
        }

        if (!any)
        {
            return chosen; // nothing makeable: let the normal craft explain what's missing
        }

        // Highest tier with a good chance; otherwise the lowest you can attempt.
        var pick = -1;
        for (var i = family.Length - 1; i >= 0; i--)
        {
            if (tiers[i] != null && chances[i] >= MinChance)
            {
                pick = i;
                break;
            }
        }

        if (pick < 0)
        {
            pick = Array.FindIndex(tiers, t => t != null);
        }

        // Below GM: never brew something too easy to learn from if a harder tier is possible.
        var alchemy = from.Skills[SkillName.Alchemy];
        if (alchemy.Base < alchemy.Cap && alchemy.Lock == SkillLock.Up && !CanGain(tiers[pick], alchemy.Base))
        {
            for (var i = pick + 1; i < family.Length; i++)
            {
                if (tiers[i] != null && CanGain(tiers[i], alchemy.Base))
                {
                    pick = i;
                    break;
                }
            }
        }

        var result = tiers[pick];
        if (result != chosen)
        {
            from.SendMessage(0x59, $"You brew the best you can: {Pretty(result.ItemType)} ({chances[pick]:P0} chance).");
        }

        return result;
    }

    private static bool CanGain(CraftItem ci, double skill)
    {
        foreach (var s in ci.Skills)
        {
            if (s.SkillToMake == SkillName.Alchemy)
            {
                return skill < s.MaxSkill;
            }
        }

        return false;
    }

    private static bool HasResources(Mobile from, CraftItem ci)
    {
        foreach (var res in ci.Resources)
        {
            if (from.Backpack.GetAmount(res.ItemType) < res.Amount)
            {
                return false;
            }
        }

        return true;
    }

    private static string Pretty(Type t) => Regex.Replace(t.Name.Replace("Potion", " Potion"), "(?<=[a-z])(?=[A-Z])", " ");
}
