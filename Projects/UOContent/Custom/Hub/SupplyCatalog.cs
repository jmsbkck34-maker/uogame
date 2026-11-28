using System;
using System.Collections.Generic;
using Server.Gumps;
using Server.Items;
using Server.Mobiles;
using Server.Network;

namespace Server.Custom.Hub;

/// <summary>
/// Shard custom: the supply shelf's catalog of every weapon, armor piece, shield and crafting
/// resource for this era. The weapon and armor lists are found by scanning the item classes:
/// only plain items (no artifacts or named items) with classic art are listed, and armor made
/// of Age of Shadows materials is left out. Players click to take; takes are limited per hour.
/// </summary>
public static class SupplyCatalog
{
    public record Entry(string Name, Func<Item> Make);

    public record Category(string Name, List<Entry> Entries);

    private static List<Category> _categories;
    private static readonly Dictionary<Mobile, Queue<DateTime>> _takes = new();

    public static int TakesPerHour => ServerConfiguration.GetSetting("shard.supply.catalogTakesPerHour", 40);

    public static List<Category> Categories => _categories ??= Build();

    private static List<Category> Build()
    {
        var weapons = new SortedDictionary<string, List<Entry>>();
        var armor = new SortedDictionary<string, List<Entry>>();
        var seenArt = new HashSet<int>();

        foreach (var asm in AssemblyHandler.Assemblies)
        {
            foreach (var type in asm.GetTypes())
            {
                if (type.IsAbstract || !typeof(BaseWeapon).IsAssignableFrom(type) && !typeof(BaseArmor).IsAssignableFrom(type))
                {
                    continue;
                }

                var factory = DefaultFactory(type);
                if (factory == null)
                {
                    continue;
                }

                Item sample;
                try
                {
                    sample = factory();
                }
                catch
                {
                    continue;
                }

                try
                {
                    // Plain, classic-era items only: no unique names or hues, classic art, one entry per graphic.
                    if (sample.Name != null || sample.Hue != 0 || sample.ItemID >= 0x2000 || !seenArt.Add(sample.ItemID))
                    {
                        continue;
                    }

                    var label = sample.ItemData.Name;
                    if (string.IsNullOrWhiteSpace(label))
                    {
                        label = type.Name;
                    }

                    var entry = new Entry(Capitalize(label), factory);

                    switch (sample)
                    {
                        case BaseWeapon w:
                            Add(weapons, WeaponGroup(w), entry);
                            break;
                        case BaseShield:
                            Add(armor, "Shields", entry);
                            break;
                        case BaseArmor a when a.MaterialType is ArmorMaterialType.Leather or ArmorMaterialType.Studded
                            or ArmorMaterialType.Bone or ArmorMaterialType.Ringmail or ArmorMaterialType.Chainmail
                            or ArmorMaterialType.Plate:
                            Add(armor, $"{a.MaterialType} armor", entry);
                            break;
                    }
                }
                finally
                {
                    sample.Delete();
                }
            }
        }

        var list = new List<Category>();
        foreach (var (name, entries) in weapons)
        {
            entries.Sort((a, b) => string.CompareOrdinal(a.Name, b.Name));
            list.Add(new Category(name, entries));
        }

        foreach (var (name, entries) in armor)
        {
            entries.Sort((a, b) => string.CompareOrdinal(a.Name, b.Name));
            list.Add(new Category(name, entries));
        }

        list.Add(new Category("Crafting resources", Resources()));
        return list;
    }

    /// <summary>Creates the item using a public constructor whose parameters are all optional.</summary>
    private static Func<Item> DefaultFactory(Type type)
    {
        foreach (var ctor in type.GetConstructors())
        {
            var ps = ctor.GetParameters();
            if (Array.TrueForAll(ps, p => p.IsOptional))
            {
                var args = Array.ConvertAll(ps, p => p.DefaultValue);
                return () => (Item)ctor.Invoke(args);
            }
        }

        return null;
    }

    private static string WeaponGroup(BaseWeapon w)
    {
        if (w.Skill == SkillName.Archery)
        {
            return "Weapons: archery";
        }

        return w.Type switch
        {
            WeaponType.Axe      => "Weapons: axes",
            WeaponType.Polearm  => "Weapons: polearms",
            WeaponType.Staff    => "Weapons: staves",
            WeaponType.Bashing  => "Weapons: maces",
            WeaponType.Piercing => "Weapons: fencing",
            _                   => "Weapons: swords"
        };
    }

    private static List<Entry> Resources()
    {
        Entry R(string name, int amount, Func<Item> make) => new($"{amount} {name}", () =>
        {
            var item = make();
            if (item.Stackable)
            {
                item.Amount = amount;
            }

            return item;
        });

        return new List<Entry>
        {
            R("iron ingots", 500, () => new IronIngot()),
            R("dull copper ingots", 200, () => new DullCopperIngot()),
            R("shadow iron ingots", 200, () => new ShadowIronIngot()),
            R("copper ingots", 200, () => new CopperIngot()),
            R("bronze ingots", 200, () => new BronzeIngot()),
            R("gold ingots", 200, () => new GoldIngot()),
            R("agapite ingots", 200, () => new AgapiteIngot()),
            R("verite ingots", 200, () => new VeriteIngot()),
            R("valorite ingots", 200, () => new ValoriteIngot()),
            R("logs", 500, () => new Log()),
            R("boards", 500, () => new Board()),
            R("cut leather", 500, () => new Leather()),
            R("hides", 200, () => new Hides()),
            R("cut cloth", 500, () => new Cloth()),
            R("bolts of cloth", 20, () => new BoltOfCloth()),
            R("spools of thread", 100, () => new SpoolOfThread()),
            R("piles of wool", 50, () => new Wool()),
            R("bales of cotton", 50, () => new Cotton()),
            R("bundles of flax", 50, () => new Flax()),
            R("feathers", 500, () => new Feather()),
            R("arrow shafts", 500, () => new Shaft()),
            R("bones", 100, () => new Bone()),
            R("sand", 100, () => new Sand()),
            R("granite", 50, () => new Granite()),
            R("blank scrolls", 200, () => new BlankScroll()),
            R("empty bottles", 100, () => new Bottle()),
            R("kindling", 100, () => new Kindling())
        };
    }

    /// <summary>
    /// Shard custom: catalog weapons come out Vanquishing, Supremely Accurate, Indestructible;
    /// armor and shields come out Invulnerability, Indestructible (shard.supply.invulGear).
    /// </summary>
    private static void MakeMagic(Item item)
    {
        if (!ServerConfiguration.GetSetting("shard.supply.invulGear", true))
        {
            return;
        }

        switch (item)
        {
            case BaseWeapon w:
                w.DamageLevel = WeaponDamageLevel.Vanq;
                w.AccuracyLevel = WeaponAccuracyLevel.Supremely;
                w.DurabilityLevel = WeaponDurabilityLevel.Indestructible;
                w.Identified = true;
                break;
            case BaseArmor a:
                a.ProtectionLevel = ArmorProtectionLevel.Invulnerability;
                a.Durability = ArmorDurabilityLevel.Indestructible;
                a.Identified = true;
                break;
        }
    }

    private static void Add(SortedDictionary<string, List<Entry>> dict, string key, Entry e)
    {
        if (!dict.TryGetValue(key, out var list))
        {
            dict[key] = list = new List<Entry>();
        }

        list.Add(e);
    }

    private static string Capitalize(string s) => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s[1..];

    public static bool TryTake(Mobile m, Entry entry)
    {
        if (!_takes.TryGetValue(m, out var times))
        {
            _takes[m] = times = new Queue<DateTime>();
        }

        while (times.Count > 0 && Core.Now - times.Peek() > TimeSpan.FromHours(1))
        {
            times.Dequeue();
        }

        if (m.AccessLevel == AccessLevel.Player && times.Count >= TakesPerHour)
        {
            var wait = times.Peek() + TimeSpan.FromHours(1) - Core.Now;
            m.SendMessage($"You have taken {TakesPerHour} items this hour. Try again in {Murder.MurderPenalty.FormatTime(wait)}.");
            return false;
        }

        times.Enqueue(Core.Now);
        var item = entry.Make();
        MakeMagic(item);
        m.AddToBackpack(item);
        m.SendMessage(0x3F, $"You take: {entry.Name}.");
        return true;
    }
}

public class SupplyCatalogGump : DynamicGump
{
    private const int PerPage = 16;
    private const int BtnBack = 1;
    private const int BtnPrev = 2;
    private const int BtnNext = 3;
    private const int BtnCategoryBase = 100;
    private const int BtnEntryBase = 1000;

    private readonly PlayerMobile _pm;
    private readonly SupplyShelf _shelf;
    private readonly int _category; // -1 = category list
    private readonly int _page;

    public override bool Singleton => true;

    public SupplyCatalogGump(PlayerMobile pm, SupplyShelf shelf, int category = -1, int page = 0) : base(120, 80)
    {
        _pm = pm;
        _shelf = shelf;
        _category = category;
        _page = page;
    }

    protected override void BuildLayout(ref DynamicGumpBuilder builder)
    {
        var cats = SupplyCatalog.Categories;

        builder.AddPage();
        builder.AddBackground(0, 0, 440, 520, 9270);
        builder.AddAlphaRegion(10, 10, 420, 500);

        if (_category < 0)
        {
            builder.AddHtml(20, 18, 400, 20, "<BASEFONT COLOR=#FFD700><CENTER><BIG>Supply Catalog</BIG></CENTER></BASEFONT>");
            builder.AddHtml(20, 40, 400, 20, $"<BASEFONT COLOR=#AAAAAA><CENTER>Up to {SupplyCatalog.TakesPerHour} items per hour</CENTER></BASEFONT>");
            var y = 66;
            for (var i = 0; i < cats.Count; i++)
            {
                builder.AddButton(25, y, 4005, 4007, BtnCategoryBase + i);
                builder.AddHtml(60, y + 2, 360, 20, $"<BASEFONT COLOR=#FFFFFF>{cats[i].Name} ({cats[i].Entries.Count})</BASEFONT>");
                y += 26;
            }

            builder.AddButton(25, 480, 4014, 4016, BtnBack);
            builder.AddHtml(60, 482, 200, 20, "<BASEFONT COLOR=#FFFFFF>Back to kits</BASEFONT>");
            return;
        }

        var cat = cats[_category];
        var pages = Math.Max(1, (cat.Entries.Count + PerPage - 1) / PerPage);
        builder.AddHtml(20, 18, 400, 20, $"<BASEFONT COLOR=#FFD700><CENTER><BIG>{cat.Name}</BIG></CENTER></BASEFONT>");

        var row = 50;
        for (var i = _page * PerPage; i < cat.Entries.Count && i < (_page + 1) * PerPage; i++)
        {
            builder.AddButton(25, row, 4005, 4007, BtnEntryBase + i);
            builder.AddHtml(60, row + 2, 360, 20, $"<BASEFONT COLOR=#FFFFFF>{cat.Entries[i].Name}</BASEFONT>");
            row += 26;
        }

        builder.AddButton(25, 480, 4014, 4016, BtnBack);
        builder.AddHtml(60, 482, 100, 20, "<BASEFONT COLOR=#FFFFFF>Categories</BASEFONT>");

        if (_page > 0)
        {
            builder.AddButton(290, 480, 4014, 4016, BtnPrev);
        }

        builder.AddHtml(325, 482, 50, 20, $"<BASEFONT COLOR=#AAAAAA>{_page + 1}/{pages}</BASEFONT>");

        if (_page < pages - 1)
        {
            builder.AddButton(380, 480, 4005, 4007, BtnNext);
        }
    }

    public override void OnResponse(NetState state, in RelayInfo info)
    {
        if (info.ButtonID == 0 || _shelf.Deleted || !_pm.InRange(_shelf.GetWorldLocation(), 3))
        {
            return;
        }

        var cats = SupplyCatalog.Categories;
        switch (info.ButtonID)
        {
            case BtnBack:
                _pm.SendGump(_category < 0 ? new SupplyShelfGump(_pm, _shelf) : new SupplyCatalogGump(_pm, _shelf));
                return;
            case BtnPrev:
                _pm.SendGump(new SupplyCatalogGump(_pm, _shelf, _category, Math.Max(0, _page - 1)));
                return;
            case BtnNext:
                _pm.SendGump(new SupplyCatalogGump(_pm, _shelf, _category, _page + 1));
                return;
        }

        if (info.ButtonID >= BtnEntryBase && _category >= 0)
        {
            var index = info.ButtonID - BtnEntryBase;
            if (index < cats[_category].Entries.Count)
            {
                SupplyCatalog.TryTake(_pm, cats[_category].Entries[index]);
            }

            _pm.SendGump(new SupplyCatalogGump(_pm, _shelf, _category, _page));
            return;
        }

        var c = info.ButtonID - BtnCategoryBase;
        if (c >= 0 && c < cats.Count)
        {
            _pm.SendGump(new SupplyCatalogGump(_pm, _shelf, c));
        }
    }
}
