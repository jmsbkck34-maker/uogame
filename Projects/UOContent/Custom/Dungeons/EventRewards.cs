using System;
using System.Collections.Generic;
using ModernUO.Serialization;
using Server.Items;
using Server.Mobiles;

namespace Server.Custom.Dungeons;

/// <summary>
/// Shard custom: what an event dungeon's miniboss drops. Everyone with looting rights (up to
/// six players, most damage first) is a winner:
///   * top damager: a 120 power scroll, 15,000 gold to the bank, and a chance at an
///     Ascendant power scroll (raises a skill cap to 125, beyond the normal 120);
///   * every winner: chances at a 110/115 power scroll and a stat cap scroll;
///   * one random winner: that dungeon's unique weapon or armor piece, and sometimes its
///     cosmetic cloak for another winner.
/// Chances are shard.eventDungeons.* settings.
/// </summary>
public static class EventRewards
{
    private static int MaxWinners => ServerConfiguration.GetSetting("shard.eventDungeons.maxWinners", 6);
    private static int TopGold => ServerConfiguration.GetSetting("shard.eventDungeons.topDamagerGold", 15000);
    private static int AscendantChance => ServerConfiguration.GetSetting("shard.eventDungeons.ascendantScrollChancePercent", 10);
    private static int PowerScrollChance => ServerConfiguration.GetSetting("shard.eventDungeons.powerScrollChancePercent", 40);
    private static int StatScrollChance => ServerConfiguration.GetSetting("shard.eventDungeons.statScrollChancePercent", 15);
    private static int CosmeticChance => ServerConfiguration.GetSetting("shard.eventDungeons.cosmeticChancePercent", 35);
    private static int BrightSigilChance => ServerConfiguration.GetSetting("shard.eventDungeons.brightSigilChancePercent", 30);
    private static int RadiantSigilChance => ServerConfiguration.GetSetting("shard.eventDungeons.radiantSigilChancePercent", 15);

    public static void Give(ShardDungeons.DungeonInfo dungeon, List<DamageStore> rights)
    {
        var winners = new List<PlayerMobile>();
        foreach (var ds in rights)
        {
            if (ds.m_HasRight && ds.m_Mobile is PlayerMobile pm && !winners.Contains(pm))
            {
                winners.Add(pm);
                if (winners.Count >= MaxWinners)
                {
                    break;
                }
            }
        }

        if (winners.Count == 0)
        {
            return;
        }

        var top = winners[0];
        Deliver(top, PowerScroll.CreateRandom(20, 20), "a legendary power scroll");
        if (Utility.Random(100) < AscendantChance)
        {
            Deliver(top, new AscendantPowerScroll(PowerScroll.Skills.RandomElement()), "an ASCENDANT power scroll");
            World.Broadcast(0x8A5, false, $"{top.Name} has claimed an Ascendant power scroll from {dungeon.Name}!");
        }

        if (TopGold > 0)
        {
            Banker.Deposit(top, TopGold);
            top.SendMessage(0x3F, $"For dealing the most damage, {TopGold:N0} gold has been placed in your bank.");
        }

        foreach (var pm in winners)
        {
            if (Utility.Random(100) < PowerScrollChance)
            {
                Deliver(pm, PowerScroll.CreateRandom(10, 15), "a power scroll");
            }

            if (Utility.Random(100) < StatScrollChance)
            {
                Deliver(pm, new StatCapScroll(Utility.RandomBool() ? 230 : 235), "a stat cap scroll");
            }

            // Talisman sigils: bright for the winners, sometimes radiant for the top damager
            var prefer = (pm.Talisman as Talismans.AscendantTalisman)?.Kind;
            if (Utility.Random(100) < BrightSigilChance)
            {
                var sigil = Talismans.SigilStone.CreateRandom(Talismans.SigilQuality.Bright, prefer);
                Deliver(pm, sigil, sigil.DefaultName);
            }

            if (pm == top && Utility.Random(100) < RadiantSigilChance)
            {
                var sigil = Talismans.SigilStone.CreateRandom(Talismans.SigilQuality.Radiant, prefer);
                Deliver(pm, sigil, sigil.DefaultName);
            }

            Achievements.ShardAchievements.Add(pm, Achievements.AchievementCounter.BossKills);
        }

        var set = UniqueSet(dungeon.Name);
        var lucky = winners.RandomElement();
        var unique = set.Gear.RandomElement()();
        Deliver(lucky, unique, unique.Name);
        World.Broadcast(0x8A5, false, $"{lucky.Name} has claimed {unique.Name} from {dungeon.Name}!");

        if (set.Cosmetic != null && Utility.Random(100) < CosmeticChance)
        {
            var other = winners.Count > 1 ? winners.Find(w => w != lucky) ?? lucky : lucky;
            var cosmetic = set.Cosmetic();
            Deliver(other, cosmetic, cosmetic.Name);
        }
    }

    private static void Deliver(PlayerMobile pm, Item item, string what)
    {
        if (pm.PlaceInBackpack(item))
        {
            pm.SendMessage(0x8A5, $"You receive {what}!");
        }
        else
        {
            pm.BankBox?.DropItem(item);
            pm.SendMessage(0x8A5, $"You receive {what}! (Your pack was full: it is in your bank.)");
        }
    }

    // ---------------------------------------------------------------- unique items

    public record Set(Func<Item>[] Gear, Func<Item> Cosmetic);

    private static Item Weapon(BaseWeapon w, string name, int hue, SlayerName slayer)
    {
        w.Name = name;
        w.Hue = hue;
        w.DamageLevel = WeaponDamageLevel.Vanq;
        w.AccuracyLevel = WeaponAccuracyLevel.Supremely;
        w.DurabilityLevel = WeaponDurabilityLevel.Indestructible;
        w.Slayer = slayer;
        w.Identified = true;
        return w;
    }

    private static Item Armor(BaseArmor a, string name, int hue)
    {
        a.Name = name;
        a.Hue = hue;
        a.ProtectionLevel = ArmorProtectionLevel.Invulnerability;
        a.Durability = ArmorDurabilityLevel.Indestructible;
        a.Identified = true;
        return a;
    }

    private static Item Cloak(string name, int hue) => new Cloak { Name = name, Hue = hue, LootType = LootType.Blessed };

    public static Set UniqueSet(string dungeon)
    {
        if (dungeon.Contains("Crypt", StringComparison.OrdinalIgnoreCase))
        {
            return new Set(
                new Func<Item>[]
                {
                    () => Weapon(new Scythe(), "Gravewarden's Scythe", 0x497, SlayerName.Silver),
                    () => Armor(new BoneHelm(), "Crown of the Drowned King", 0x455)
                },
                () => Cloak("Shroud of the Sunken Crypt", 0x497)
            );
        }

        if (dungeon.Contains("Wyrm", StringComparison.OrdinalIgnoreCase))
        {
            return new Set(
                new Func<Item>[]
                {
                    () => Weapon(new Halberd(), "Wyrmfang", 0x489, SlayerName.DragonSlaying),
                    () => Armor(new HeaterShield(), "Wyrmscale Bulwark", 0x489)
                },
                () => Cloak("Mantle of Embers", 0x489)
            );
        }

        if (dungeon.Contains("Frost", StringComparison.OrdinalIgnoreCase))
        {
            return new Set(
                new Func<Item>[]
                {
                    () => Weapon(new Bow(), "Rimeheart", 0x480, SlayerName.ElementalBan),
                    () => Armor(new PlateHelm(), "Frostbound Visage", 0x480)
                },
                () => Cloak("Cloak of the Frost Hollow", 0x480)
            );
        }

        if (dungeon.Contains("Bloodmoss", StringComparison.OrdinalIgnoreCase))
        {
            return new Set(
                new Func<Item>[]
                {
                    () => Weapon(new ExecutionersAxe(), "Warchief's Cleaver", 0x485, SlayerName.OrcSlaying),
                    () => Armor(new OrcHelm(), "Bloodmoss War Helm", 0x485)
                },
                () => Cloak("Bloodmoss War Banner Cloak", 0x485)
            );
        }

        return new Set(
            new Func<Item>[] { () => Weapon(new WarHammer(), "Fledgling's Mallet", 0x48D, SlayerName.None) },
            () => Cloak("Fledgling's Cape", 0x48D)
        );
    }
}

/// <summary>
/// Shard custom: a power scroll that raises a skill cap to 125, above the normal 120. Only
/// event dungeon masters drop it.
/// </summary>
[SerializationGenerator(0, false)]
public partial class AscendantPowerScroll : PowerScroll
{
    [Constructible(AccessLevel.Developer)]
    public AscendantPowerScroll(SkillName skill = SkillName.Swords) : base(skill, 125.0)
    {
        Hue = 0x8A5;
        LootType = LootType.Regular;
    }

    public override void OnSingleClick(Mobile from)
    {
        LabelTo(from, $"an ascendant power scroll of {GetSkillName()} (125 Skill)");
    }

    public override void AddNameProperty(IPropertyList list)
    {
        list.Add($"an ascendant power scroll of {GetSkillName()} (125 Skill)");
    }
}
