using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using ModernUO.CodeGeneratedEvents;
using ModernUO.Serialization;
using Server.Engines.Craft;
using Server.Gumps;
using Server.Items;
using Server.Mobiles;
using Server.Network;
using Server.Targeting;

namespace Server.Custom.Prologue;

/// <summary>
/// Shard custom: the Guild Artisan takes commissions, so crafting skills are never required. Order any
/// weapon, armor piece, shield or clothing a player crafter can make, in any material the crafter could
/// use. It comes out exceptional, exactly as a 100-skill crafter would make it, after a short wait
/// (shard.commission.wait, 1 minute). He also repairs gear to full. Paid from the bank.
/// Settings: shard.commission.price (500), shard.commission.materialStepPercent (50),
/// shard.commission.wait, shard.commission.maxOrders (5), shard.commission.repairPerPoint (5).
/// </summary>
[SerializationGenerator(0, false)]
public partial class GuildArtisan : PrologueNpc
{
    public const int ModelBody = 1004; // the Crafter model (tools/animforge/models/crafter)

    [Constructible(AccessLevel.Developer)]
    public GuildArtisan() : base("Tobias", "the Guild Artisan", 0x190)
    {
        Body = ModelBody;
        AddItem(new FullApron(0x455));
        AddItem(new Shirt(0x3B2));
        AddItem(new LongPants(0x1BB));
        AddItem(new Boots());
        AddItem(new SmithHammer());
    }

    [AfterDeserialization]
    private void AfterDeserialization() => Body = ModelBody;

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

/// <summary>What the artisan can make, read from the player crafting menus.</summary>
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

    private static List<Entry> _entries;

    public static CraftSystem System(int id) => id switch
    {
        0 => DefBlacksmithy.CraftSystem,
        1 => DefBowFletching.CraftSystem,
        _ => DefTailoring.CraftSystem
    };

    public static List<Entry> Entries => _entries ??= Build();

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

    public static int Price(int materialIndex) => BasePrice * (100 + MaterialStepPercent * materialIndex) / 100;

    public static Item Make(PlayerMobile pm, Entry e, int materialIndex)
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
            case BaseWeapon w:   w.Crafter = "the Guild Artisan"; break;
            case BaseArmor a:    a.Crafter = "the Guild Artisan"; break;
            case BaseClothing c: c.Crafter = "the Guild Artisan"; break;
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
    public record Order(string TypeName, int MaterialIndex, DateTime ReadyAt);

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

    public static void Place(PlayerMobile pm, CommissionCatalog.Entry e, int materialIndex, Mobile artisan)
    {
        var orders = Get(pm);
        if (orders.Count >= CommissionCatalog.MaxOrders)
        {
            artisan.SayTo(pm, $"I can only work on {CommissionCatalog.MaxOrders} orders for you at a time.");
            return;
        }

        var price = CommissionCatalog.Price(materialIndex);
        if (!Banker.Withdraw(pm, price))
        {
            artisan.SayTo(pm, $"That one's {price:N0} gold, from your bank.");
            return;
        }

        orders.Add(new Order(e.CraftItem.ItemType.FullName, materialIndex, Core.Now + CommissionCatalog.Wait));
        var mat = e.Materials[materialIndex].Name;
        artisan.SayTo(pm, $"An exceptional {(mat == "Standard" ? "" : mat.ToLowerInvariant() + " ")}{e.Name.ToLowerInvariant()}. " +
                          $"Come back in {CommissionCatalog.Wait.TotalMinutes:0.#} minute(s).");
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
            var item = entry == null ? null : CommissionCatalog.Make(pm, entry, o.MaterialIndex);
            if (item == null)
            {
                Banker.Deposit(pm, CommissionCatalog.Price(o.MaterialIndex)); // can't be made any more: refund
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
        writer.WriteEncodedInt(0);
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
            }
        }
    }

    public override void Deserialize(IGenericReader reader)
    {
        reader.ReadEncodedInt();
        var players = reader.ReadEncodedInt();
        for (var i = 0; i < players; i++)
        {
            var pm = reader.ReadEntity<PlayerMobile>();
            var count = reader.ReadEncodedInt();
            var list = new List<Order>();
            for (var j = 0; j < count; j++)
            {
                list.Add(new Order(reader.ReadString(), reader.ReadEncodedInt(), reader.ReadDateTime()));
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
    private enum Page { Main, List, Material }

    private const int PerPage = 20;

    private readonly PlayerMobile _pm;
    private readonly GuildArtisan _artisan;
    private readonly Page _page;
    private readonly string _category;
    private readonly int _listPage;
    private readonly int _entryId;

    public override bool Singleton => true;

    public CommissionGump(PlayerMobile pm, GuildArtisan artisan) : this(pm, artisan, Page.Main, null, 0, -1)
    {
    }

    private CommissionGump(PlayerMobile pm, GuildArtisan artisan, Page page, string category, int listPage, int entryId)
        : base(80, 60)
    {
        _pm = pm;
        _artisan = artisan;
        _page = page;
        _category = category;
        _listPage = listPage;
        _entryId = entryId;
    }

    private List<CommissionCatalog.Entry> InCategory() =>
        CommissionCatalog.Entries.FindAll(e => e.Category == _category);

    protected override void BuildLayout(ref DynamicGumpBuilder b)
    {
        b.AddPage();
        b.AddBackground(0, 0, 560, 480, 9270);
        b.AddAlphaRegion(10, 10, 540, 460);
        b.AddHtml(20, 20, 520, 26, "<BASEFONT COLOR=#FFD700><CENTER><BIG><B>Tobias, the Guild Artisan</B></BIG></CENTER></BASEFONT>");

        switch (_page)
        {
            case Page.Main:
                BuildMain(ref b);
                break;
            case Page.List:
                BuildList(ref b);
                break;
            default:
                BuildMaterial(ref b);
                break;
        }
    }

    private void BuildMain(ref DynamicGumpBuilder b)
    {
        b.AddHtml(30, 55, 500, 60,
            "<BASEFONT COLOR=#FFFFFF>Tell me what you need and I'll make it exceptional, the same as any master crafter. " +
            $"Prices start at {CommissionCatalog.BasePrice:N0} gold, paid from your bank. Finer metals cost more.</BASEFONT>");

        var y = 120;
        for (var i = 0; i < CommissionCatalog.Categories.Length; i++)
        {
            b.AddButton(30, y, 4005, 4007, 10 + i);
            b.AddHtml(65, y + 2, 200, 22, $"<BASEFONT COLOR=#FFFFFF><BIG>{CommissionCatalog.Categories[i]}</BIG></BASEFONT>");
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
            var name = e == null ? "an old order" : $"{(e.Materials[Math.Min(o.MaterialIndex, e.Materials.Count - 1)].Name is var m && m != "Standard" ? m + " " : "")}{e.Name}";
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
            b.AddHtml(320, y + 2, 180, 22, $"<BASEFONT COLOR=#FFD700>{CommissionCatalog.Price(i):N0} gold</BASEFONT>");
        }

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
                _pm.SendGump(_page == Page.Material
                    ? new CommissionGump(_pm, _artisan, Page.List, _category, _listPage, -1)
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
                _pm.SendGump(new CommissionGump(_pm, _artisan, Page.List, _category, _listPage + (id == 6 ? 1 : -1), -1));
                return;
        }

        if (id >= 10 && id < 10 + cats.Length)
        {
            _pm.SendGump(new CommissionGump(_pm, _artisan, Page.List, cats[id - 10], 0, -1));
        }
        else if (id >= 1000 && id < 1000 + CommissionCatalog.Entries.Count)
        {
            var e = CommissionCatalog.Entries[id - 1000];
            if (e.Materials.Count == 1)
            {
                CommissionOrders.Place(_pm, e, 0, _artisan);
                _pm.SendGump(new CommissionGump(_pm, _artisan));
            }
            else
            {
                _pm.SendGump(new CommissionGump(_pm, _artisan, Page.Material, _category, _listPage, e.Id));
            }
        }
        else if (id >= 2000 && _entryId >= 0)
        {
            var e = CommissionCatalog.Entries[_entryId];
            var mat = id - 2000;
            if (mat < e.Materials.Count)
            {
                CommissionOrders.Place(_pm, e, mat, _artisan);
            }

            _pm.SendGump(new CommissionGump(_pm, _artisan));
        }
    }
}
