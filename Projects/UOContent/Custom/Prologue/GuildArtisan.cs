using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using ModernUO.CodeGeneratedEvents;
using ModernUO.Serialization;
using Server.Engines.Craft;
using Server.Engines.Spawners;
using Server.Gumps;
using Server.Items;
using Server.Mobiles;
using Server.Network;
using Server.Targeting;

namespace Server.Custom.Prologue;

public enum ArtisanKind
{
    Smith,   // Blacksmithy and Bowcraft: weapons, metal armor, shields
    Tailor,  // Tailoring: cloth clothing
    Leather  // Tailoring: leather, studded and bone armor
}

/// <summary>
/// Shard custom: Guild Artisans take commissions, so crafting skills are never required. A smith stands
/// at every blacksmith, a tailor at every tailor and a leatherworker at every tanner (placed by
/// ArtisanPlacement). Order anything a player crafter can make in that trade, in any material a crafter
/// could use, exceptional, after a short wait (shard.commission.wait). Weapons and armor can be ordered
/// magic: damage (Ruin to Vanquishing), accuracy (Accurate to Supremely Accurate) and protection
/// (Defense to Invulnerability), each tier costing more. Artisans also repair gear. Paid from the bank.
/// </summary>
[SerializationGenerator(0, false)]
public partial class GuildArtisan : PrologueNpc
{
    public const int ModelBody = 1004; // the Crafter model (tools/animforge/models/crafter)

    [Constructible(AccessLevel.Developer)]
    public GuildArtisan() : this("Tobias", "the Guild Artisan", ModelBody)
    {
    }

    protected GuildArtisan(string name, string title, int body) : base(name, title, 0x190)
    {
        Body = body;
        Hue = 0; // a drawn model: a skin hue would tint all of it
    }

    public virtual ArtisanKind Kind => ArtisanKind.Smith;

    protected virtual int Model => ModelBody;

    [AfterDeserialization]
    private void AfterDeserialization()
    {
        Body = Model;
        Hue = 0;
    }

    protected override void Talk(PlayerMobile pm) => pm.SendGump(new CommissionGump(pm, this));

    public override bool OnDragDrop(Mobile from, Item dropped)
    {
        if (dropped is KaelinsLetter && from is PlayerMobile pm)
        {
            if (StarterQuest.DeliverLetter(pm, this))
            {
                dropped.Delete();
                return true;
            }

            return false;
        }

        return base.OnDragDrop(from, dropped);
    }
}

/// <summary>The Guild Tailor: cloth clothing, at every tailor.</summary>
[SerializationGenerator(0, false)]
public partial class TailorArtisan : GuildArtisan
{
    [Constructible(AccessLevel.Developer)]
    public TailorArtisan() : base(NameList.RandomName("female"), "the Guild Tailor", 1082)
    {
    }

    public override ArtisanKind Kind => ArtisanKind.Tailor;
    protected override int Model => 1082; // tailor-a
}

/// <summary>The Guild Leatherworker: leather, studded and bone armor, at every tanner.</summary>
[SerializationGenerator(0, false)]
public partial class LeatherArtisan : GuildArtisan
{
    [Constructible(AccessLevel.Developer)]
    public LeatherArtisan() : base(NameList.RandomName("male"), "the Guild Leatherworker", 1166)
    {
    }

    public override ArtisanKind Kind => ArtisanKind.Leather;
    protected override int Model => 1166; // tanner-a
}

/// <summary>
/// Puts a Guild Artisan of the right trade next to every blacksmith, tailor and tanner spawner on
/// Felucca when the server starts (skipping any that already have one nearby). Tobias at the Britain
/// blacksmith counts as that blacksmith's smith.
/// </summary>
public static class ArtisanPlacement
{
    public static void Initialize()
    {
        EventSink.ServerStarted += () => Timer.DelayCall(TimeSpan.FromSeconds(2), Place);
    }

    private static ArtisanKind? KindFor(string spawned) => spawned?.ToLowerInvariant() switch
    {
        "blacksmith" or "blacksmithguildmaster" => ArtisanKind.Smith,
        "tailor" or "tailorguildmaster"         => ArtisanKind.Tailor,
        "tanner"                                => ArtisanKind.Leather,
        _                                       => null
    };

    public static void Place()
    {
        var existing = new List<GuildArtisan>();
        foreach (var m in World.Mobiles.Values)
        {
            if (m is GuildArtisan a && !a.Deleted && a.Map == Map.Felucca)
            {
                existing.Add(a);
            }
        }

        var spots = new List<(ArtisanKind Kind, Point3D Location)>();
        foreach (var item in World.Items.Values)
        {
            if (item is not BaseSpawner spawner || spawner.Map != Map.Felucca)
            {
                continue;
            }

            foreach (var entry in spawner.Entries)
            {
                if (KindFor(entry.SpawnedName) is { } kind)
                {
                    spots.Add((kind, spawner.Location));
                }
            }
        }

        var placed = 0;
        foreach (var (kind, loc) in spots)
        {
            if (existing.Exists(a => a.Kind == kind && a.InRange(loc, 12)))
            {
                continue;
            }

            GuildArtisan artisan = kind switch
            {
                ArtisanKind.Tailor  => new TailorArtisan(),
                ArtisanKind.Leather => new LeatherArtisan(),
                _                   => new GuildArtisan(NameList.RandomName("male"))
            };

            var spot = PrologueCamp.FindSpot(Map.Felucca, new Point3D(loc.X + 2, loc.Y + 1, loc.Z), 3);
            artisan.Home = spot;
            artisan.RangeHome = 0;
            artisan.Direction = Direction.South;
            artisan.MoveToWorld(spot, Map.Felucca);
            existing.Add(artisan);
            placed++;
        }

        if (placed > 0)
        {
            Server.Logging.LogFactory.GetLogger(typeof(ArtisanPlacement)).Information("Shard: placed {Count} Guild Artisans.", placed);
            PrologueCamp.WriteMarkers();
        }
    }
}

public partial class GuildArtisan
{
    /// <summary>A smith with another name, for towns other than Britain.</summary>
    public GuildArtisan(string name) : this(name, "the Guild Artisan", ModelBody)
    {
    }
}

/// <summary>What the artisans can make, read from the player crafting menus, and what it costs.</summary>
public static class CommissionCatalog
{
    public record Material(string Name, Type ResourceType);

    public record Entry(int Id, string Category, string Name, int SystemId, CraftItem CraftItem, List<Material> Materials);

    public static readonly string[] Categories = { "Weapons", "Armor", "Shields", "Clothing" };

    public static int BasePrice => ServerConfiguration.GetSetting("shard.commission.price", 500);
    public static int MaterialStepPercent => ServerConfiguration.GetSetting("shard.commission.materialStepPercent", 50);
    public static TimeSpan Wait => ServerConfiguration.GetSetting("shard.commission.wait", TimeSpan.FromMinutes(1));
    public static int MaxOrders => ServerConfiguration.GetSetting("shard.commission.maxOrders", 5);
    public static int RepairPerPoint => ServerConfiguration.GetSetting("shard.commission.repairPerPoint", 5);
    private static int MagicPricePercent => ServerConfiguration.GetSetting("shard.commission.magicPricePercent", 100);

    // Magic tiers: index 0 = none. A Vanquishing, Supremely Accurate weapon adds 14,500 to the base price.
    public static readonly string[] DamageNames = { "None", "Ruin", "Might", "Force", "Power", "Vanquishing" };
    public static readonly int[] DamageCost = { 0, 600, 1200, 2500, 4500, 8500 };
    public static readonly string[] AccuracyNames = { "None", "Accurate", "Surpassingly", "Eminently", "Exceedingly", "Supremely" };
    public static readonly int[] AccuracyCost = { 0, 400, 900, 1800, 3200, 6000 };
    public static readonly string[] ProtectionNames = { "None", "Defense", "Guarding", "Hardening", "Fortification", "Invulnerability" };
    public static readonly int[] ProtectionCost = { 0, 500, 1100, 2300, 4200, 8000 };

    private static List<Entry> _entries;

    public static CraftSystem System(int id) => id switch
    {
        0 => DefBlacksmithy.CraftSystem,
        1 => DefBowFletching.CraftSystem,
        _ => DefTailoring.CraftSystem
    };

    public static List<Entry> Entries => _entries ??= Build();

    /// <summary>Which artisan makes an item: smiths make blacksmithing and bowcraft; tailoring splits into cloth and leather.</summary>
    public static bool Offers(ArtisanKind kind, Entry e) => kind switch
    {
        ArtisanKind.Smith   => e.SystemId is 0 or 1,
        ArtisanKind.Tailor  => e.SystemId == 2 && e.Category == "Clothing",
        _                   => e.SystemId == 2 && e.Category != "Clothing"
    };

    public static List<string> CategoriesFor(ArtisanKind kind)
    {
        var list = new List<string>();
        foreach (var c in Categories)
        {
            if (Entries.Exists(e => e.Category == c && Offers(kind, e)))
            {
                list.Add(c);
            }
        }

        return list;
    }

    public static bool IsWeapon(Entry e) => typeof(BaseWeapon).IsAssignableFrom(e.CraftItem.ItemType);

    public static bool IsArmor(Entry e) => typeof(BaseArmor).IsAssignableFrom(e.CraftItem.ItemType);

    private static List<Entry> Build()
    {
        var list = new List<Entry>();
        var seen = new HashSet<Type>();
        for (var sysId = 0; sysId < 3; sysId++)
        {
            var sys = System(sysId);
            if (sys == null)
            {
                continue;
            }

            foreach (var ci in sys.CraftItems)
            {
                var t = ci.ItemType;
                var category =
                    typeof(BaseShield).IsAssignableFrom(t) ? "Shields" :
                    typeof(BaseArmor).IsAssignableFrom(t) ? "Armor" :
                    typeof(BaseWeapon).IsAssignableFrom(t) ? "Weapons" :
                    typeof(BaseClothing).IsAssignableFrom(t) ? "Clothing" : null;

                if (category == null || !seen.Add(t) || ci.Resources.Count == 0)
                {
                    continue;
                }

                list.Add(new Entry(list.Count, category, Label(t), sysId, ci, MaterialsFor(sys, ci)));
            }
        }

        list.Sort((a, b) => string.CompareOrdinal(a.Name, b.Name));
        for (var i = 0; i < list.Count; i++)
        {
            list[i] = list[i] with { Id = i };
        }

        return list;
    }

    private static List<Material> MaterialsFor(CraftSystem sys, CraftItem ci)
    {
        var main = ci.Resources[0].ItemType;
        var col = ci.UseSubRes2 ? sys.CraftSubRes2 : sys.CraftSubRes;

        // Colored materials change the item only for armor (and for everything once AOS rules are on).
        var colorMatters = Core.AOS || typeof(BaseArmor).IsAssignableFrom(ci.ItemType);
        var list = new List<Material>();
        if (colorMatters && col.Init && col.Count > 0 && col.ResType != null && col.ResType.IsAssignableFrom(main))
        {
            foreach (var sub in col)
            {
                list.Add(new Material(CraftResources.GetName(CraftResources.GetFromType(sub.ItemType)) ?? sub.ItemType.Name, sub.ItemType));
            }
        }

        if (list.Count == 0)
        {
            list.Add(new Material("Standard", main));
        }

        return list;
    }

    private static string Label(Type t) => Regex.Replace(t.Name, "(?<=[a-z])(?=[A-Z])", " ");

    public static int MaterialPrice(int materialIndex) => BasePrice * (100 + MaterialStepPercent * materialIndex) / 100;

    public static int Price(int materialIndex, int damage, int accuracy, int protection) =>
        MaterialPrice(materialIndex) +
        (DamageCost[Math.Clamp(damage, 0, 5)] + AccuracyCost[Math.Clamp(accuracy, 0, 5)] +
         ProtectionCost[Math.Clamp(protection, 0, 5)]) * MagicPricePercent / 100;

    public static string Describe(Entry e, int materialIndex, int damage, int accuracy, int protection)
    {
        var parts = new List<string>();
        var mat = e.Materials[Math.Clamp(materialIndex, 0, e.Materials.Count - 1)].Name;
        if (accuracy > 0)
        {
            parts.Add(AccuracyNames[accuracy] + (accuracy > 1 ? " accurate" : ""));
        }

        if (mat != "Standard")
        {
            parts.Add(mat.ToLowerInvariant());
        }

        parts.Add(e.Name.ToLowerInvariant());
        if (damage > 0)
        {
            parts.Add("of " + DamageNames[damage].ToLowerInvariant());
        }

        if (protection > 0)
        {
            parts.Add("of " + ProtectionNames[protection].ToLowerInvariant());
        }

        return "an exceptional " + string.Join(" ", parts);
    }

    public static Item Make(PlayerMobile pm, Entry e, int materialIndex, int damage, int accuracy, int protection)
    {
        var sys = System(e.SystemId);
        var material = e.Materials[Math.Clamp(materialIndex, 0, e.Materials.Count - 1)];
        if (Activator.CreateInstance(e.CraftItem.ItemType) is not Item item)
        {
            return null;
        }

        // The same finishing a player's crafting does, at exceptional quality, without the maker's mark.
        if (item is ICraftable craftable)
        {
            craftable.OnCraft(2, false, pm, sys, material.ResourceType, null, e.CraftItem, 0);
        }

        switch (item)
        {
            case BaseWeapon w:
                w.Crafter = "the Guild Artisan";
                w.DamageLevel = (WeaponDamageLevel)Math.Clamp(damage, 0, 5);
                w.AccuracyLevel = (WeaponAccuracyLevel)Math.Clamp(accuracy, 0, 5);
                w.Identified = true;
                break;
            case BaseArmor a:
                a.Crafter = "the Guild Artisan";
                a.ProtectionLevel = (ArmorProtectionLevel)Math.Clamp(protection, 0, 5);
                a.Identified = true;
                break;
            case BaseClothing c:
                c.Crafter = "the Guild Artisan";
                break;
        }

        return item;
    }

    // ------------------------------------------------------------------ repair

    public static void BeginRepair(PlayerMobile pm, Mobile artisan)
    {
        pm.SendMessage("Target the item you want repaired (it must be in your backpack or worn).");
        pm.BeginTarget(-1, false, TargetFlags.None, (from, targeted) =>
        {
            if (targeted is not Item item || targeted is not IDurability d ||
                !(item.IsChildOf(pm.Backpack) || item.Parent == pm))
            {
                pm.SendMessage("That can't be repaired here.");
                return;
            }

            if (artisan.Deleted || !pm.InRange(artisan, 5))
            {
                pm.SendMessage("You are too far from the artisan.");
                return;
            }

            var missing = d.MaxHitPoints - d.HitPoints;
            if (missing <= 0)
            {
                artisan.SayTo(pm, "That's in perfect shape already.");
                return;
            }

            var cost = Math.Max(1, missing * RepairPerPoint);
            if (!Banker.Withdraw(pm, cost))
            {
                artisan.SayTo(pm, $"That'll be {cost:N0} gold, from your bank.");
                return;
            }

            d.HitPoints = d.MaxHitPoints;
            pm.PlaySound(0x2A);
            artisan.SayTo(pm, $"Good as new. {cost:N0} gold, thank you.");
        });
    }
}

/// <summary>Saved commission orders per character.</summary>
public class CommissionOrders : GenericPersistence
{
    public record Order(string TypeName, int MaterialIndex, DateTime ReadyAt, int Damage = 0, int Accuracy = 0, int Protection = 0);

    private static readonly Dictionary<PlayerMobile, List<Order>> _orders = new();
    private static CommissionOrders _persistence;

    public CommissionOrders() : base("CommissionOrders", 10)
    {
    }

    public static void Configure() => _persistence = new CommissionOrders();

    public static List<Order> Get(PlayerMobile pm) =>
        _orders.TryGetValue(pm, out var list) ? list : _orders[pm] = new List<Order>();

    public static CommissionCatalog.Entry Find(Order o) =>
        CommissionCatalog.Entries.Find(e => e.CraftItem.ItemType.FullName == o.TypeName);

    public static void Place(PlayerMobile pm, CommissionCatalog.Entry e, int materialIndex, int damage, int accuracy, int protection, Mobile artisan)
    {
        var orders = Get(pm);
        if (orders.Count >= CommissionCatalog.MaxOrders)
        {
            artisan.SayTo(pm, $"I can only work on {CommissionCatalog.MaxOrders} orders for you at a time.");
            return;
        }

        var price = CommissionCatalog.Price(materialIndex, damage, accuracy, protection);
        if (!Banker.Withdraw(pm, price))
        {
            artisan.SayTo(pm, $"That one's {price:N0} gold, from your bank.");
            return;
        }

        orders.Add(new Order(e.CraftItem.ItemType.FullName, materialIndex, Core.Now + CommissionCatalog.Wait, damage, accuracy, protection));
        artisan.SayTo(pm, $"{CommissionCatalog.Describe(e, materialIndex, damage, accuracy, protection)} for {price:N0} gold. " +
                          $"Come back in {CommissionCatalog.Wait.TotalMinutes:0.#} minute(s); any Guild Artisan can hand it over.");
        pm.PlaySound(0x2A);
    }

    /// <summary>Hands over every finished order. Returns how many.</summary>
    public static int Collect(PlayerMobile pm)
    {
        var orders = Get(pm);
        var done = 0;
        for (var i = orders.Count - 1; i >= 0; i--)
        {
            var o = orders[i];
            if (o.ReadyAt > Core.Now)
            {
                continue;
            }

            orders.RemoveAt(i);
            var entry = Find(o);
            var item = entry == null ? null : CommissionCatalog.Make(pm, entry, o.MaterialIndex, o.Damage, o.Accuracy, o.Protection);
            if (item == null)
            {
                // Can't be made any more: refund.
                Banker.Deposit(pm, CommissionCatalog.Price(o.MaterialIndex, o.Damage, o.Accuracy, o.Protection));
                continue;
            }

            if (!pm.PlaceInBackpack(item))
            {
                pm.BankBox.DropItem(item);
                pm.SendMessage($"Your backpack is full: the {entry.Name.ToLowerInvariant()} went to your bank.");
            }

            done++;
        }

        return done;
    }

    [OnEvent(nameof(PlayerMobile.PlayerDeletedEvent))]
    public static void OnPlayerDeleted(Mobile m)
    {
        if (m is PlayerMobile pm)
        {
            _orders.Remove(pm);
        }
    }

    public override void Serialize(IGenericWriter writer)
    {
        writer.WriteEncodedInt(1); // version 1: magic tiers
        var players = new List<(PlayerMobile, List<Order>)>();
        foreach (var (pm, list) in _orders)
        {
            if (list.Count > 0)
            {
                players.Add((pm, list));
            }
        }

        writer.WriteEncodedInt(players.Count);
        foreach (var (pm, list) in players)
        {
            writer.Write(pm);
            writer.WriteEncodedInt(list.Count);
            foreach (var o in list)
            {
                writer.Write(o.TypeName);
                writer.WriteEncodedInt(o.MaterialIndex);
                writer.Write(o.ReadyAt);
                writer.WriteEncodedInt(o.Damage);
                writer.WriteEncodedInt(o.Accuracy);
                writer.WriteEncodedInt(o.Protection);
            }
        }
    }

    public override void Deserialize(IGenericReader reader)
    {
        var version = reader.ReadEncodedInt();
        var players = reader.ReadEncodedInt();
        for (var i = 0; i < players; i++)
        {
            var pm = reader.ReadEntity<PlayerMobile>();
            var count = reader.ReadEncodedInt();
            var list = new List<Order>();
            for (var j = 0; j < count; j++)
            {
                var type = reader.ReadString();
                var material = reader.ReadEncodedInt();
                var ready = reader.ReadDateTime();
                var (dmg, acc, prot) = version >= 1
                    ? (reader.ReadEncodedInt(), reader.ReadEncodedInt(), reader.ReadEncodedInt())
                    : (0, 0, 0);
                list.Add(new Order(type, material, ready, dmg, acc, prot));
            }

            if (pm != null)
            {
                _orders[pm] = list;
            }
        }
    }
}

public class CommissionGump : DynamicGump
{
    private enum Page { Main, List, Material, Magic }

    private const int PerPage = 20;

    private readonly PlayerMobile _pm;
    private readonly GuildArtisan _artisan;
    private readonly Page _page;
    private readonly string _category;
    private readonly int _listPage;
    private readonly int _entryId;
    private readonly int _material;
    private readonly int _damage;
    private readonly int _accuracy;
    private readonly int _protection;

    public override bool Singleton => true;

    public CommissionGump(PlayerMobile pm, GuildArtisan artisan) : this(pm, artisan, Page.Main, null, 0, -1, 0, 0, 0, 0)
    {
    }

    private CommissionGump(
        PlayerMobile pm, GuildArtisan artisan, Page page, string category, int listPage, int entryId,
        int material, int damage, int accuracy, int protection
    ) : base(80, 60)
    {
        _pm = pm;
        _artisan = artisan;
        _page = page;
        _category = category;
        _listPage = listPage;
        _entryId = entryId;
        _material = material;
        _damage = damage;
        _accuracy = accuracy;
        _protection = protection;
    }

    private CommissionGump With(Page page, string category = null, int? listPage = null, int? entryId = null,
        int? material = null, int? damage = null, int? accuracy = null, int? protection = null) =>
        new(_pm, _artisan, page, category ?? _category, listPage ?? _listPage, entryId ?? _entryId,
            material ?? _material, damage ?? _damage, accuracy ?? _accuracy, protection ?? _protection);

    private List<CommissionCatalog.Entry> InCategory() =>
        CommissionCatalog.Entries.FindAll(e => e.Category == _category && CommissionCatalog.Offers(_artisan.Kind, e));

    protected override void BuildLayout(ref DynamicGumpBuilder b)
    {
        b.AddPage();
        b.AddBackground(0, 0, 560, 480, 9270);
        b.AddAlphaRegion(10, 10, 540, 460);
        b.AddHtml(20, 20, 520, 26, $"<BASEFONT COLOR=#FFD700><CENTER><BIG><B>{_artisan.Name}, {_artisan.Title}</B></BIG></CENTER></BASEFONT>");

        switch (_page)
        {
            case Page.Main:
                BuildMain(ref b);
                break;
            case Page.List:
                BuildList(ref b);
                break;
            case Page.Material:
                BuildMaterial(ref b);
                break;
            default:
                BuildMagic(ref b);
                break;
        }
    }

    private void BuildMain(ref DynamicGumpBuilder b)
    {
        var trade = _artisan.Kind switch
        {
            ArtisanKind.Tailor  => "clothing",
            ArtisanKind.Leather => "leather, studded and bone armor",
            _                   => "weapons, metal armor and shields"
        };
        b.AddHtml(30, 55, 500, 60,
            $"<BASEFONT COLOR=#FFFFFF>I make {trade}, exceptional, the same as any master crafter. Prices start at " +
            $"{CommissionCatalog.BasePrice:N0} gold from your bank; finer materials and magic cost more.</BASEFONT>");

        var cats = CommissionCatalog.CategoriesFor(_artisan.Kind);
        var y = 120;
        for (var i = 0; i < cats.Count; i++)
        {
            b.AddButton(30, y, 4005, 4007, 10 + Array.IndexOf(CommissionCatalog.Categories, cats[i]));
            b.AddHtml(65, y + 2, 200, 22, $"<BASEFONT COLOR=#FFFFFF><BIG>{cats[i]}</BIG></BASEFONT>");
            y += 32;
        }

        b.AddButton(300, 120, 4011, 4013, 2);
        b.AddHtml(335, 122, 200, 22, "<BASEFONT COLOR=#FFFFFF><BIG>Repair an item</BIG></BASEFONT>");

        var orders = CommissionOrders.Get(_pm);
        y = 270;
        b.AddHtml(30, y, 500, 22, $"<BASEFONT COLOR=#FFD700>Your orders ({orders.Count}/{CommissionCatalog.MaxOrders}):</BASEFONT>");
        y += 24;
        var ready = 0;
        foreach (var o in orders)
        {
            var e = CommissionOrders.Find(o);
            var name = e == null ? "an old order" : CommissionCatalog.Describe(e, o.MaterialIndex, o.Damage, o.Accuracy, o.Protection);
            var left = o.ReadyAt - Core.Now;
            var state = left <= TimeSpan.Zero ? "<BASEFONT COLOR=#00FF00>ready</BASEFONT>" : $"<BASEFONT COLOR=#FF8800>{Math.Ceiling(left.TotalSeconds)}s</BASEFONT>";
            ready += left <= TimeSpan.Zero ? 1 : 0;
            b.AddHtml(45, y, 480, 20, $"<BASEFONT COLOR=#FFFFFF>{name}</BASEFONT> - {state}");
            y += 20;
        }

        if (orders.Count == 0)
        {
            b.AddHtml(45, y, 480, 20, "<BASEFONT COLOR=#AAAAAA>None.</BASEFONT>");
        }

        if (ready > 0)
        {
            b.AddButton(30, 430, 4023, 4025, 3);
            b.AddHtml(65, 432, 300, 22, $"<BASEFONT COLOR=#00FF00>Collect {ready} finished order(s)</BASEFONT>");
        }

        b.AddButton(400, 430, 4014, 4016, 4);
        b.AddHtml(435, 432, 100, 22, "<BASEFONT COLOR=#FFFFFF>Refresh</BASEFONT>");
    }

    private void BuildList(ref DynamicGumpBuilder b)
    {
        var list = InCategory();
        var pages = Math.Max(1, (list.Count + PerPage - 1) / PerPage);
        var page = Math.Clamp(_listPage, 0, pages - 1);

        b.AddHtml(30, 55, 500, 22, $"<BASEFONT COLOR=#FFD700>{_category} (page {page + 1}/{pages})</BASEFONT>");
        for (var i = page * PerPage; i < Math.Min(list.Count, (page + 1) * PerPage); i++)
        {
            var n = i - page * PerPage;
            var x = 30 + n / 10 * 260;
            var y = 85 + n % 10 * 32;
            b.AddButton(x, y, 4005, 4007, 1000 + list[i].Id);
            b.AddHtml(x + 35, y + 2, 220, 22, $"<BASEFONT COLOR=#FFFFFF>{list[i].Name}</BASEFONT>");
        }

        if (page > 0)
        {
            b.AddButton(250, 430, 4014, 4016, 5);
            b.AddHtml(285, 432, 60, 22, "<BASEFONT COLOR=#FFFFFF>Prev</BASEFONT>");
        }

        if (page < pages - 1)
        {
            b.AddButton(360, 430, 4005, 4007, 6);
            b.AddHtml(395, 432, 60, 22, "<BASEFONT COLOR=#FFFFFF>Next</BASEFONT>");
        }

        b.AddButton(30, 430, 4014, 4016, 1);
        b.AddHtml(65, 432, 100, 22, "<BASEFONT COLOR=#FFFFFF>Back</BASEFONT>");
    }

    private void BuildMaterial(ref DynamicGumpBuilder b)
    {
        var e = CommissionCatalog.Entries[_entryId];
        b.AddHtml(30, 55, 500, 22, $"<BASEFONT COLOR=#FFD700>Exceptional {e.Name}: choose the material</BASEFONT>");
        for (var i = 0; i < e.Materials.Count; i++)
        {
            var y = 90 + i * 32;
            b.AddButton(30, y, 4005, 4007, 2000 + i);
            b.AddHtml(65, y + 2, 250, 22, $"<BASEFONT COLOR=#FFFFFF>{e.Materials[i].Name}</BASEFONT>");
            b.AddHtml(320, y + 2, 180, 22, $"<BASEFONT COLOR=#FFD700>{CommissionCatalog.MaterialPrice(i):N0} gold</BASEFONT>");
        }

        b.AddButton(30, 430, 4014, 4016, 1);
        b.AddHtml(65, 432, 100, 22, "<BASEFONT COLOR=#FFFFFF>Back</BASEFONT>");
    }

    private void BuildMagic(ref DynamicGumpBuilder b)
    {
        var e = CommissionCatalog.Entries[_entryId];
        var weapon = CommissionCatalog.IsWeapon(e);
        b.AddHtml(30, 55, 500, 22, $"<BASEFONT COLOR=#FFD700>Exceptional {e.Name}: add magic? (optional)</BASEFONT>");

        void Row(ref DynamicGumpBuilder gb, int y, string title, string[] names, int[] costs, int selected, int baseId)
        {
            gb.AddHtml(30, y, 500, 20, $"<BASEFONT COLOR=#FFFFFF><B>{title}</B></BASEFONT>");
            for (var i = 0; i < names.Length; i++)
            {
                var x = 30 + i % 3 * 165;
                var ry = y + 24 + i / 3 * 26;
                gb.AddButton(x, ry, i == selected ? 4006 : 4005, 4007, baseId + i);
                var price = costs[i] > 0 ? $" +{costs[i] * ServerConfiguration.GetSetting("shard.commission.magicPricePercent", 100) / 100:N0}" : "";
                gb.AddHtml(x + 35, ry + 2, 130, 20,
                    $"<BASEFONT COLOR={(i == selected ? "#00FF00" : "#CCCCCC")}>{names[i]}{price}</BASEFONT>");
            }
        }

        if (weapon)
        {
            Row(ref b, 90, "Damage", CommissionCatalog.DamageNames, CommissionCatalog.DamageCost, _damage, 3000);
            Row(ref b, 190, "Accuracy", CommissionCatalog.AccuracyNames, CommissionCatalog.AccuracyCost, _accuracy, 3100);
        }
        else
        {
            Row(ref b, 90, "Protection", CommissionCatalog.ProtectionNames, CommissionCatalog.ProtectionCost, _protection, 3200);
        }

        var price = CommissionCatalog.Price(_material, _damage, _accuracy, _protection);
        b.AddHtml(30, 320, 500, 40,
            $"<BASEFONT COLOR=#FFFFFF>{CommissionCatalog.Describe(e, _material, _damage, _accuracy, _protection)}</BASEFONT>");
        b.AddButton(30, 380, 4023, 4025, 3300);
        b.AddHtml(65, 382, 400, 22, $"<BASEFONT COLOR=#00FF00><BIG>Order it for {price:N0} gold</BIG></BASEFONT>");

        b.AddButton(30, 430, 4014, 4016, 1);
        b.AddHtml(65, 432, 100, 22, "<BASEFONT COLOR=#FFFFFF>Back</BASEFONT>");
    }

    public override void OnResponse(NetState state, in RelayInfo info)
    {
        var id = info.ButtonID;
        if (id == 0 || _artisan.Deleted || !_pm.InRange(_artisan, 5))
        {
            return;
        }

        var cats = CommissionCatalog.Categories;
        switch (id)
        {
            case 1:
                _pm.SendGump(_page is Page.Material or Page.Magic
                    ? With(Page.List, entryId: -1, material: 0, damage: 0, accuracy: 0, protection: 0)
                    : new CommissionGump(_pm, _artisan));
                return;
            case 2:
                CommissionCatalog.BeginRepair(_pm, _artisan);
                return;
            case 3:
                var n = CommissionOrders.Collect(_pm);
                _artisan.SayTo(_pm, n > 0 ? "Here you are. Fine work, if I say so myself." : "Nothing's finished yet.");
                _pm.SendGump(new CommissionGump(_pm, _artisan));
                return;
            case 4:
                _pm.SendGump(new CommissionGump(_pm, _artisan));
                return;
            case 5 or 6:
                _pm.SendGump(With(Page.List, listPage: _listPage + (id == 6 ? 1 : -1)));
                return;
            case 3300 when _entryId >= 0:
                CommissionOrders.Place(_pm, CommissionCatalog.Entries[_entryId], _material, _damage, _accuracy, _protection, _artisan);
                _pm.SendGump(new CommissionGump(_pm, _artisan));
                return;
        }

        if (id >= 10 && id < 10 + cats.Length)
        {
            _pm.SendGump(With(Page.List, cats[id - 10], 0, -1));
        }
        else if (id >= 1000 && id < 1000 + CommissionCatalog.Entries.Count)
        {
            var e = CommissionCatalog.Entries[id - 1000];
            if (!CommissionCatalog.Offers(_artisan.Kind, e))
            {
                return;
            }

            if (e.Materials.Count > 1)
            {
                _pm.SendGump(With(Page.Material, entryId: e.Id, material: 0));
            }
            else
            {
                NextAfterMaterial(e, 0);
            }
        }
        else if (id >= 2000 && id < 2100 && _entryId >= 0)
        {
            var e = CommissionCatalog.Entries[_entryId];
            if (id - 2000 < e.Materials.Count)
            {
                NextAfterMaterial(e, id - 2000);
            }
        }
        else if (id >= 3000 && id <= 3005)
        {
            _pm.SendGump(With(Page.Magic, damage: id - 3000));
        }
        else if (id >= 3100 && id <= 3105)
        {
            _pm.SendGump(With(Page.Magic, accuracy: id - 3100));
        }
        else if (id >= 3200 && id <= 3205)
        {
            _pm.SendGump(With(Page.Magic, protection: id - 3200));
        }
    }

    /// <summary>Weapons and armor go on to the magic page; clothing is ordered straight away.</summary>
    private void NextAfterMaterial(CommissionCatalog.Entry e, int material)
    {
        if (CommissionCatalog.IsWeapon(e) || CommissionCatalog.IsArmor(e))
        {
            _pm.SendGump(new CommissionGump(_pm, _artisan, Page.Magic, _category, _listPage, e.Id, material, 0, 0, 0));
            return;
        }

        CommissionOrders.Place(_pm, e, material, 0, 0, 0, _artisan);
        _pm.SendGump(new CommissionGump(_pm, _artisan));
    }
}
