using System;
using System.Collections.Generic;
using ModernUO.CodeGeneratedEvents;
using Server.Gumps;
using Server.Items;
using Server.Mobiles;
using Server.Network;

namespace Server.Custom.Classes;

/// <summary>
/// Shard custom: the crafting profession. Every character has it alongside their class. It levels 1 to 10
/// from crafting (more for exceptional items) and gathering, and unlocks perks as it grows:
///   every level   +2% chance to craft exceptional items
///   level 2       Bountiful Harvest: mining, lumberjacking and fishing can yield double
///   level 4       Gem Sense: gathering can turn up a gem
///   level 5       Salvage: creatures you kill can leave ingots or leather
///   level 6       [mendgear: repair everything you're wearing to full (cooldown)
///   level 7       Masterwork: exceptional weapons and armor can come out magic (Ruin/Defense at 7 .. Power/Fortification at 10)
/// [profession (or Hilde at the Britain Tinker guild) shows your progress. Turn off with shard.profession.enabled = false.
/// </summary>
public class CraftingProfession : GenericPersistence
{
    public const int MaxLevel = 10;

    private static readonly Dictionary<PlayerMobile, (int Level, int Xp)> _progress = new();
    private static readonly Dictionary<PlayerMobile, DateTime> _mendReady = new();
    private static CraftingProfession _persistence;

    public CraftingProfession() : base("CraftingProfession", 10)
    {
    }

    public static bool Enabled => ServerConfiguration.GetSetting("shard.profession.enabled", true);
    private static double XpRate => ServerConfiguration.GetSetting("shard.profession.experienceRatePercent", 100) / 100.0;

    public static readonly (int Level, string Name, string Text)[] Perks =
    {
        (1, "Fine Hands", "+2% chance to craft exceptional items per profession level"),
        (2, "Bountiful Harvest", "Mining, lumberjacking and fishing can yield double"),
        (4, "Gem Sense", "Gathering can turn up a gem"),
        (5, "Salvage", "Creatures you kill can leave ingots or leather"),
        (6, "Mend Gear", "[mendgear repairs everything you wear to full (every few minutes)"),
        (7, "Masterwork", "Exceptional weapons and armor can come out magic: Ruin/Defense at 7 up to Power/Fortification at 10")
    };

    public static void Configure()
    {
        _persistence = new CraftingProfession();
        CommandSystem.Register("Profession", AccessLevel.Player, e =>
        {
            if (e.Mobile is PlayerMobile pm)
            {
                pm.SendGump(new ProfessionGump(pm));
            }
        });
        CommandSystem.Register("MendGear", AccessLevel.Player, e =>
        {
            if (e.Mobile is PlayerMobile pm)
            {
                MendGear(pm);
            }
        });
    }

    public static int Level(PlayerMobile pm) => _progress.TryGetValue(pm, out var p) ? p.Level : 1;

    public static int Xp(PlayerMobile pm) => _progress.TryGetValue(pm, out var p) ? p.Xp : 0;

    public static int XpToNext(int level) => level >= MaxLevel ? 0 : (int)(1000 * Math.Pow(level + 1, 1.5));

    private static bool Has(PlayerMobile pm, int perkLevel) => Enabled && Level(pm) >= perkLevel;

    private static void AddXp(PlayerMobile pm, int amount)
    {
        if (!Enabled || amount <= 0)
        {
            return;
        }

        var (level, xp) = _progress.TryGetValue(pm, out var p) ? p : (1, 0);
        if (level >= MaxLevel)
        {
            return;
        }

        xp += (int)(amount * XpRate);
        var leveled = false;
        while (level < MaxLevel && xp >= XpToNext(level))
        {
            xp -= XpToNext(level);
            level++;
            leveled = true;
        }

        _progress[pm] = (level, level >= MaxLevel ? 0 : xp);

        if (leveled)
        {
            pm.SendMessage(0x973, $"Your crafting profession has reached level {level}!");
            foreach (var perk in Perks)
            {
                if (perk.Level == level)
                {
                    pm.SendMessage(0x973, $"New perk: {perk.Name}. {perk.Text}.");
                }
            }

            pm.PlaySound(0x1F7);
        }
    }

    // ------------------------------------------------------------------ hooks

    /// <summary>Extra exceptional chance (CraftItem).</summary>
    public static double ExceptionalBonus(Mobile from) =>
        from is PlayerMobile pm && Enabled ? 0.02 * Level(pm) : 0;

    /// <summary>After an item is crafted: experience and Masterwork.</summary>
    public static void OnCrafted(Mobile from, Item item, int quality)
    {
        if (from is not PlayerMobile pm || item == null || !Enabled)
        {
            return;
        }

        AddXp(pm, quality >= 2 ? 120 : 60);

        var level = Level(pm);
        if (quality < 2 || level < 7 || Utility.Random(100) >= 5 + 2 * level)
        {
            return;
        }

        var tier = Math.Min(4, level - 6); // 1 (Ruin/Defense) at 7 .. 4 (Power/Fortification) at 10
        switch (item)
        {
            case BaseWeapon w:
                w.DamageLevel = (WeaponDamageLevel)tier;
                w.Identified = true;
                break;
            case BaseArmor a:
                a.ProtectionLevel = (ArmorProtectionLevel)tier;
                a.Identified = true;
                break;
            default:
                return;
        }

        pm.SendMessage(0x973, "Masterwork! Your craft comes out touched with magic.");
        pm.PlaySound(0x1F5);
    }

    /// <summary>Harvested resources (HarvestSystem): experience, Gem Sense and Bountiful Harvest.</summary>
    public static int ApplyHarvest(Mobile from, int amount)
    {
        if (from is not PlayerMobile pm || !Enabled)
        {
            return amount;
        }

        AddXp(pm, 30);
        var level = Level(pm);

        if (level >= 4 && Utility.Random(100) < 2 + level / 2)
        {
            pm.AddToBackpack(Loot.RandomGem());
            pm.SendMessage(0x973, "You spot a gem among the rubble.");
        }

        if (level >= 2 && Utility.Random(100) < 5 + 2 * level)
        {
            pm.SendMessage(0x973, "A bountiful harvest!");
            return amount * 2;
        }

        return amount;
    }

    /// <summary>Salvage: creatures you kill can leave ingots or leather.</summary>
    public static void OnCreatureDeath(BaseCreature bc, PlayerMobile top)
    {
        if (top == null || !Has(top, 5) || bc.Corpse is not { Deleted: false } corpse || Utility.Random(100) >= 10 + 2 * Level(top))
        {
            return;
        }

        var amount = Utility.RandomMinMax(2, 4) + Level(top) / 3;
        corpse.DropItem(Utility.RandomBool() ? new IronIngot(amount) : new Leather(amount));
    }

    public static void MendGear(PlayerMobile pm)
    {
        if (!Has(pm, 6))
        {
            pm.SendMessage("You need crafting profession level 6 to mend your gear like that. Type [profession to see your level.");
            return;
        }

        if (_mendReady.TryGetValue(pm, out var ready) && Core.Now < ready)
        {
            pm.SendMessage($"You can mend your gear again in {(int)(ready - Core.Now).TotalSeconds} seconds.");
            return;
        }

        var repaired = 0;
        foreach (var item in pm.Items)
        {
            if (item is IDurability d && d.HitPoints < d.MaxHitPoints)
            {
                d.HitPoints = d.MaxHitPoints;
                repaired++;
            }
        }

        if (repaired == 0)
        {
            pm.SendMessage("Everything you wear is in perfect shape.");
            return;
        }

        _mendReady[pm] = Core.Now + TimeSpan.FromSeconds(Math.Max(120, 360 - 20 * Level(pm)));
        pm.SendMessage(0x973, $"You mend {repaired} item(s) to full.");
        pm.PlaySound(0x2A);
    }

    // ------------------------------------------------------------------ save

    [OnEvent(nameof(PlayerMobile.PlayerDeletedEvent))]
    public static void OnPlayerDeleted(Mobile m)
    {
        if (m is PlayerMobile pm)
        {
            _progress.Remove(pm);
        }
    }

    public override void Serialize(IGenericWriter writer)
    {
        writer.WriteEncodedInt(0);
        writer.WriteEncodedInt(_progress.Count);
        foreach (var (pm, p) in _progress)
        {
            writer.Write(pm);
            writer.WriteEncodedInt(p.Level);
            writer.WriteEncodedInt(p.Xp);
        }
    }

    public override void Deserialize(IGenericReader reader)
    {
        reader.ReadEncodedInt();
        var count = reader.ReadEncodedInt();
        for (var i = 0; i < count; i++)
        {
            var pm = reader.ReadEntity<PlayerMobile>();
            var level = reader.ReadEncodedInt();
            var xp = reader.ReadEncodedInt();
            if (pm != null)
            {
                _progress[pm] = (level, xp);
            }
        }
    }
}

public class ProfessionGump : DynamicGump
{
    private readonly PlayerMobile _pm;

    public override bool Singleton => true;

    public ProfessionGump(PlayerMobile pm) : base(80, 60) => _pm = pm;

    protected override void BuildLayout(ref DynamicGumpBuilder b)
    {
        var level = CraftingProfession.Level(_pm);
        var next = CraftingProfession.XpToNext(level);
        var height = 190 + CraftingProfession.Perks.Length * 40;

        b.AddPage();
        b.AddBackground(0, 0, 520, height, 9270);
        b.AddAlphaRegion(10, 10, 500, height - 20);
        b.AddHtml(20, 20, 480, 26, "<BASEFONT COLOR=#FFD700><CENTER><BIG><B>Crafting Profession</B></BIG></CENTER></BASEFONT>");
        b.AddHtml(30, 55, 460, 40,
            "<BASEFONT COLOR=#FFFFFF>Every Shardwalker has it, whatever their class. It grows from crafting (more for exceptional " +
            "work) and from mining, lumberjacking and fishing. Trades and gathering skills don't count toward your skill cap.</BASEFONT>");
        b.AddHtml(30, 100, 460, 22,
            level >= CraftingProfession.MaxLevel
                ? $"<BASEFONT COLOR=#00FF00><BIG>Level {level} (master)</BIG></BASEFONT>"
                : $"<BASEFONT COLOR=#FFD700><BIG>Level {level}</BIG></BASEFONT><BASEFONT COLOR=#AAAAAA>  {CraftingProfession.Xp(_pm):N0} / {next:N0} to level {level + 1}</BASEFONT>");

        var y = 135;
        foreach (var perk in CraftingProfession.Perks)
        {
            var open = level >= perk.Level;
            var color = open ? "#00FF00" : "#888888";
            b.AddHtml(30, y, 460, 20, $"<BASEFONT COLOR={color}><B>{perk.Name}</B> (level {perk.Level})</BASEFONT>");
            b.AddHtml(45, y + 18, 445, 20, $"<BASEFONT COLOR={(open ? "#FFFFFF" : "#888888")}>{perk.Text}</BASEFONT>");
            y += 40;
        }
    }
}
