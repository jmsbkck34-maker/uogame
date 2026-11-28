using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Server.Custom.Boosts;
using Server.Custom.Bosses;
using Server.Custom.Deeds;
using Server.Custom.Dungeons;
using Server.Custom.Talismans;
using Server.Gumps;
using Server.Items;
using Server.Mobiles;
using Server.Network;

namespace Server.Custom.Shop;

/// <summary>
/// Shard custom: the shard shop. Players type [shop anywhere to buy the shard's own items
/// (deeds, scrolls, boosts, talismans, sigils, event uniques) with gold from their bank.
/// Prices live in Configuration/shard-shop.json (written with defaults on first start; set a price
/// to 0 to stop selling that item). Restart the server after editing it.
/// </summary>
public static class ShardShop
{
    public record Variant(string Name, Func<Item> Make);

    /// <summary>One thing for sale. If <see cref="Variants"/> is set, the buyer picks one of them.</summary>
    public record Product(string Id, string Category, string Name, string Description, int DefaultPrice, Func<Item> Make,
        Func<List<Variant>> Variants = null)
    {
        public int Price => _prices.TryGetValue(Id, out var p) ? p : DefaultPrice;

        // With classes on, talismans come from the class choice and the shrine, not the shop.
        public bool ForSale => Price > 0 && !(Server.Custom.Classes.ShardClasses.Enabled && Id is "talisman" or "talismanCodex");
        public int ItemId { get; set; }
        public int Hue { get; set; }
    }

    private static readonly Dictionary<string, int> _prices = new(StringComparer.OrdinalIgnoreCase);
    private static List<Product> _products;
    private static List<string> _categories;

    public static bool Enabled { get; private set; }

    private static string ConfigPath => Path.Combine(Core.BaseDirectory, "Configuration", "shard-shop.json");

    public static void Configure()
    {
        Enabled = ServerConfiguration.GetOrUpdateSetting("shard.shop.enabled", true);
    }

    public static void Initialize()
    {
        // After the world has loaded: building the catalog creates (and deletes) sample items.
        LoadPrices();

        CommandSystem.Register("Shop", AccessLevel.Player, e =>
        {
            if (e.Mobile is not PlayerMobile pm)
            {
                return;
            }

            if (!Enabled)
            {
                pm.SendMessage("The shard shop is closed.");
                return;
            }

            pm.SendGump(new ShardShopGump(pm));
        });
    }

    public static List<Product> Products => _products ??= Build();

    public static List<string> Categories
    {
        get
        {
            if (_categories == null)
            {
                _categories = new List<string>();
                foreach (var p in Products)
                {
                    if (p.ForSale && !_categories.Contains(p.Category))
                    {
                        _categories.Add(p.Category);
                    }
                }
            }

            return _categories;
        }
    }

    // ------------------------------------------------------------------ catalog

    private static List<Product> Build()
    {
        var list = new List<Product>
        {
            // Deeds
            new("petBonding", "Deeds", "Pet bonding deed", "Instantly bonds one of your pets", 250_000, () => new PetBondingDeed()),
            new("followerSlot", "Deeds", "Follower slot deed", "+1 follower slot for this character", 500_000, () => new FollowerSlotDeed()),
            new("slayerDeed", "Deeds", "Slayer deed", "Adds the slayer of your choice to a weapon", 100_000, () => new SlayerDeed(), SlayerVariants),
            new("houseStorage", "Deeds", "House storage deed", "Raises a house's storage", 300_000, () => new HouseStorageDeed()),
            new("agelessHouse", "Deeds", "Ageless house deed", "A house that never decays", 1_000_000, () => new AgelessHouseDeed()),
            new("championPerk", "Deeds", "Champion perk deed", "Resets a champion altar", 250_000, () => new ChampionPerkDeed()),

            // Scrolls
            new("skillScroll", "Scrolls", "Skill scroll (+1.0)", "Raises the skill of your choice by 1.0", 25_000,
                () => new ShardSkillScroll(), SkillScrollVariants),
            new("ascendantPS", "Scrolls", "Ascendant power scroll (125)", "Raises a skill cap to 125", 5_000_000,
                () => new AscendantPowerScroll(), AscendantVariants),

            // Boosts
            new("boost", "Boosts", "Boost scroll (1 hour)", "Skill gain, wealth, harvest, pet XP and more", 50_000,
                () => new BoostScroll(), BoostVariants),
            new("bossCrystals", "Boosts", "Summoning crystals (10)", "Offer at a boss altar to raise its boss", 100_000,
                () => new BossCrystal(10)),

            // Talismans
            new("talisman", "Talismans", "Ascendant talisman", "Binds to the first character who wears it", 500_000,
                () => new AscendantTalisman(), TalismanVariants),
            new("talismanCodex", "Talismans", "Talisman Codex", "Holds up to 5 talismans in the talisman slot", 100_000,
                () => new TalismanCodex()),
            new("sigilFaint", "Talismans", "Faint sigil stone", "Unlocks a sigil (it levels to 15 with use), or +1 level to one you have", 100_000,
                () => new SigilStone(), () => SigilVariants(SigilQuality.Faint)),
            new("sigilBright", "Talismans", "Bright sigil stone", "Unlocks a sigil, or +2 levels to one you have", 500_000,
                () => new SigilStone(), () => SigilVariants(SigilQuality.Bright)),
            new("sigilRadiant", "Talismans", "Radiant sigil stone", "Unlocks a sigil, or +3 levels to one you have", 2_000_000,
                () => new SigilStone(), () => SigilVariants(SigilQuality.Radiant)),
        };

        // Event dungeon uniques: each piece is its own product.
        foreach (var dungeon in new[] { "Sunken Crypt", "Wyrmdeep Caverns", "Frost Hollow", "Bloodmoss Warrens", "Fledgling" })
        {
            var set = EventRewards.UniqueSet(dungeon);
            for (var i = 0; i < set.Gear.Length; i++)
            {
                var make = set.Gear[i];
                AddUnique(list, make, 2_000_000, "Unique weapon or armor from an event dungeon");
            }

            AddUnique(list, set.Cosmetic, 500_000, "Blessed cloak from an event dungeon");
        }

        // Read each product's art for the shop window.
        foreach (var p in list)
        {
            try
            {
                var sample = p.Make();
                p.ItemId = sample.ItemID;
                p.Hue = sample.Hue;
                sample.Delete();
            }
            catch
            {
                // ignore: shown without a picture
            }
        }

        return list;
    }

    private static void AddUnique(List<Product> list, Func<Item> make, int price, string description)
    {
        var sample = make();
        var name = sample.Name ?? sample.GetType().Name;
        sample.Delete();

        var id = "unique:" + name.Replace(" ", "").Replace("'", "");
        list.Add(new Product(id, "Event uniques", name, description, price, make));
    }

    private static List<Variant> SlayerVariants()
    {
        var v = new List<Variant>();
        foreach (SlayerName s in Enum.GetValues(typeof(SlayerName)))
        {
            if (s != SlayerName.None)
            {
                var slayer = s;
                v.Add(new Variant(Spaced(s.ToString()), () => new SlayerDeed(slayer)));
            }
        }

        return v;
    }

    private static List<Variant> SkillScrollVariants()
    {
        var v = new List<Variant>();
        for (var i = 0; i < SkillInfo.Table.Length; i++)
        {
            var skill = (SkillName)i;
            v.Add(new Variant(SkillInfo.Table[i].Name, () => new ShardSkillScroll(skill)));
        }

        v.Sort((a, b) => string.CompareOrdinal(a.Name, b.Name));
        return v;
    }

    private static List<Variant> AscendantVariants()
    {
        var v = new List<Variant>();
        foreach (var skill in PowerScroll.Skills)
        {
            var s = skill;
            v.Add(new Variant(SkillInfo.Table[(int)s].Name, () => new AscendantPowerScroll(s)));
        }

        v.Sort((a, b) => string.CompareOrdinal(a.Name, b.Name));
        return v;
    }

    private static List<Variant> BoostVariants()
    {
        var v = new List<Variant>();
        foreach (BoostType b in Enum.GetValues(typeof(BoostType)))
        {
            var boost = b;
            v.Add(new Variant(Spaced(b.ToString()), () => new BoostScroll(boost)));
        }

        return v;
    }

    private static List<Variant> TalismanVariants()
    {
        var v = new List<Variant>();
        foreach (TalismanKind k in Enum.GetValues(typeof(TalismanKind)))
        {
            var kind = k;
            var info = TalismanDefs.Get(kind);
            v.Add(new Variant($"{info.Name} ({info.Style})", () => new AscendantTalisman(kind)));
        }

        return v;
    }

    private static List<Variant> SigilVariants(SigilQuality quality)
    {
        var v = new List<Variant>();
        foreach (SigilKind k in Enum.GetValues(typeof(SigilKind)))
        {
            var kind = k;
            var info = TalismanDefs.Get(kind);
            if (!Server.Custom.Classes.ShardClasses.IsSelectable(info.Talisman))
            {
                continue; // Crafter is a profession now
            }

            v.Add(new Variant($"{info.Name} ({TalismanDefs.Get(info.Talisman).Name})", () => new SigilStone(kind, quality)));
        }

        return v;
    }

    private static string Spaced(string s)
    {
        var sb = new System.Text.StringBuilder();
        for (var i = 0; i < s.Length; i++)
        {
            if (i > 0 && char.IsUpper(s[i]) && !char.IsUpper(s[i - 1]))
            {
                sb.Append(' ');
            }

            sb.Append(s[i]);
        }

        return sb.ToString();
    }

    // ------------------------------------------------------------------ prices file

    private static void LoadPrices()
    {
        _prices.Clear();
        try
        {
            if (File.Exists(ConfigPath))
            {
                var saved = JsonSerializer.Deserialize<Dictionary<string, int>>(File.ReadAllText(ConfigPath));
                if (saved != null)
                {
                    foreach (var (k, p) in saved)
                    {
                        _prices[k] = p;
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Shard shop: could not read {ConfigPath}: {ex.Message}. Using default prices.");
            _prices.Clear();
            return;
        }

        // Write the file back with any new products added at their default price.
        var changed = false;
        var all = new SortedDictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var (k, p) in _prices)
        {
            all[k] = p;
        }

        foreach (var p in Products)
        {
            if (!all.ContainsKey(p.Id))
            {
                all[p.Id] = p.DefaultPrice;
                changed = true;
            }
        }

        if (changed)
        {
            try
            {
                File.WriteAllText(ConfigPath, JsonSerializer.Serialize(all, new JsonSerializerOptions { WriteIndented = true }));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Shard shop: could not write {ConfigPath}: {ex.Message}");
            }
        }
    }

    // ------------------------------------------------------------------ buying

    public static void Buy(PlayerMobile pm, Product product, Variant variant)
    {
        var price = product.Price;
        if (!product.ForSale)
        {
            pm.SendMessage("That is not for sale.");
            return;
        }

        if (!Banker.Withdraw(pm, price))
        {
            pm.SendMessage(0x22, $"You need {price:N0} gold in your bank.");
            return;
        }

        var item = variant != null ? variant.Make() : product.Make();
        var name = variant != null ? $"{product.Name}: {variant.Name}" : product.Name;

        if (pm.PlaceInBackpack(item))
        {
            pm.SendMessage(0x3F, $"You bought {name} for {price:N0} gold.");
        }
        else
        {
            pm.BankBox.DropItem(item);
            pm.SendMessage(0x3F, $"You bought {name} for {price:N0} gold. Your pack was full: it is in your bank.");
        }
    }
}

public class ShardShopGump : DynamicGump
{
    private const int PerPage = 12;
    private const int VariantsPerPage = 16;

    private const int BtnBack = 1;
    private const int BtnPrev = 2;
    private const int BtnNext = 3;
    private const int BtnConfirm = 4;
    private const int BtnCategory = 100;
    private const int BtnProduct = 1000;
    private const int BtnVariant = 5000;

    private readonly PlayerMobile _pm;
    private readonly string _category;
    private readonly ShardShop.Product _product;
    private readonly ShardShop.Variant _variant;
    private readonly bool _confirm;
    private readonly int _page;

    public override bool Singleton => true;

    public ShardShopGump(
        PlayerMobile pm, string category = null, ShardShop.Product product = null, ShardShop.Variant variant = null,
        bool confirm = false, int page = 0
    ) : base(80, 60)
    {
        _pm = pm;
        _category = category;
        _product = product;
        _variant = variant;
        _confirm = confirm;
        _page = page;
    }

    private static string Gold(int amount) => $"{amount:N0} gp";

    protected override void BuildLayout(ref DynamicGumpBuilder builder)
    {
        const int width = 520;
        const int height = 520;

        builder.AddPage();
        builder.AddBackground(0, 0, width, height, 9270);
        builder.AddAlphaRegion(10, 10, width - 20, height - 20);
        builder.AddHtml(20, 18, width - 40, 20, "<BASEFONT COLOR=#FFD700><CENTER><BIG>Shard Shop</BIG></CENTER></BASEFONT>");
        builder.AddHtml(
            20, 40, width - 40, 20,
            $"<BASEFONT COLOR=#AAAAAA><CENTER>Paid from your bank. Your bank: {Gold(Banker.GetBalance(_pm))}</CENTER></BASEFONT>"
        );

        if (_confirm && _product != null)
        {
            BuildConfirm(ref builder);
        }
        else if (_product?.Variants != null)
        {
            BuildVariants(ref builder);
        }
        else if (_category != null)
        {
            BuildCategory(ref builder);
        }
        else
        {
            BuildCategories(ref builder);
        }

        if (_category != null || _product != null)
        {
            builder.AddButton(25, height - 40, 4014, 4016, BtnBack);
            builder.AddHtml(60, height - 38, 100, 20, "<BASEFONT COLOR=#FFFFFF>Back</BASEFONT>");
        }
    }

    private void BuildCategories(ref DynamicGumpBuilder builder)
    {
        var y = 80;
        var cats = ShardShop.Categories;
        for (var i = 0; i < cats.Count; i++)
        {
            builder.AddButton(40, y, 4005, 4007, BtnCategory + i);
            builder.AddHtml(80, y + 2, 380, 20, $"<BASEFONT COLOR=#FFFFFF><BIG>{cats[i]}</BIG></BASEFONT>");
            y += 36;
        }

        if (cats.Count == 0)
        {
            builder.AddHtml(40, y, 440, 20, "<BASEFONT COLOR=#AAAAAA>Nothing is for sale right now.</BASEFONT>");
        }
    }

    private List<ShardShop.Product> CategoryProducts()
    {
        var list = new List<ShardShop.Product>();
        foreach (var p in ShardShop.Products)
        {
            if (p.Category == _category && p.ForSale)
            {
                list.Add(p);
            }
        }

        return list;
    }

    private void BuildCategory(ref DynamicGumpBuilder builder)
    {
        builder.AddHtml(20, 62, 480, 20, $"<BASEFONT COLOR=#FFD700><CENTER>{_category}</CENTER></BASEFONT>");

        var products = CategoryProducts();
        var start = _page * PerPage;
        var y = 88;
        for (var i = start; i < products.Count && i < start + PerPage; i++)
        {
            var p = products[i];
            builder.AddButton(25, y + 6, 4005, 4007, BtnProduct + i);
            if (p.ItemId > 0)
            {
                builder.AddItem(60, y, p.ItemId, p.Hue);
            }

            builder.AddHtml(110, y, 270, 20, $"<BASEFONT COLOR=#FFFFFF>{p.Name}</BASEFONT>");
            builder.AddHtml(110, y + 16, 300, 20, $"<BASEFONT COLOR=#AAAAAA>{p.Description}</BASEFONT>");
            builder.AddHtml(380, y, 120, 20, $"<BASEFONT COLOR=#FFD700><DIV ALIGN=RIGHT>{Gold(p.Price)}</DIV></BASEFONT>");
            y += 34;
        }

        Paging(ref builder, products.Count, PerPage);
    }

    private void BuildVariants(ref DynamicGumpBuilder builder)
    {
        builder.AddHtml(
            20, 62, 480, 20,
            $"<BASEFONT COLOR=#FFD700><CENTER>{_product.Name}: {Gold(_product.Price)} each. Choose one:</CENTER></BASEFONT>"
        );

        var variants = _product.Variants();
        var start = _page * VariantsPerPage;
        for (var i = start; i < variants.Count && i < start + VariantsPerPage; i++)
        {
            var slot = i - start;
            var x = slot < VariantsPerPage / 2 ? 25 : 270;
            var y = 90 + slot % (VariantsPerPage / 2) * 40;
            builder.AddButton(x, y, 4005, 4007, BtnVariant + i);
            builder.AddHtml(x + 35, y + 2, 200, 36, $"<BASEFONT COLOR=#FFFFFF>{variants[i].Name}</BASEFONT>");
        }

        Paging(ref builder, variants.Count, VariantsPerPage);
    }

    private void BuildConfirm(ref DynamicGumpBuilder builder)
    {
        var name = _variant != null ? $"{_product.Name}: {_variant.Name}" : _product.Name;
        if (_product.ItemId > 0)
        {
            builder.AddItem(240, 100, _product.ItemId, _product.Hue);
        }

        builder.AddHtml(20, 170, 480, 20, $"<BASEFONT COLOR=#FFFFFF><CENTER><BIG>{name}</BIG></CENTER></BASEFONT>");
        builder.AddHtml(20, 196, 480, 20, $"<BASEFONT COLOR=#AAAAAA><CENTER>{_product.Description}</CENTER></BASEFONT>");
        builder.AddHtml(20, 230, 480, 20, $"<BASEFONT COLOR=#FFD700><CENTER>Price: {Gold(_product.Price)}</CENTER></BASEFONT>");

        builder.AddButton(190, 280, 4023, 4025, BtnConfirm);
        builder.AddHtml(225, 282, 120, 20, "<BASEFONT COLOR=#00FF00>Buy it</BASEFONT>");
    }

    private void Paging(ref DynamicGumpBuilder builder, int count, int perPage)
    {
        if (_page > 0)
        {
            builder.AddButton(300, 480, 4014, 4016, BtnPrev);
            builder.AddHtml(335, 482, 60, 20, "<BASEFONT COLOR=#FFFFFF>Prev</BASEFONT>");
        }

        if ((_page + 1) * perPage < count)
        {
            builder.AddButton(420, 480, 4005, 4007, BtnNext);
            builder.AddHtml(455, 482, 60, 20, "<BASEFONT COLOR=#FFFFFF>Next</BASEFONT>");
        }
    }

    public override void OnResponse(NetState state, in RelayInfo info)
    {
        var id = info.ButtonID;
        if (id == 0 || !ShardShop.Enabled)
        {
            return;
        }

        switch (id)
        {
            case BtnBack:
                if (_confirm && _product?.Variants != null)
                {
                    _pm.SendGump(new ShardShopGump(_pm, _category, _product));
                }
                else if (_product != null)
                {
                    _pm.SendGump(new ShardShopGump(_pm, _category));
                }
                else
                {
                    _pm.SendGump(new ShardShopGump(_pm));
                }

                return;
            case BtnPrev:
                _pm.SendGump(new ShardShopGump(_pm, _category, _product, _variant, _confirm, Math.Max(0, _page - 1)));
                return;
            case BtnNext:
                _pm.SendGump(new ShardShopGump(_pm, _category, _product, _variant, _confirm, _page + 1));
                return;
            case BtnConfirm:
                if (_product != null)
                {
                    ShardShop.Buy(_pm, _product, _variant);
                    _pm.SendGump(new ShardShopGump(_pm, _category, _product, _variant, true));
                }

                return;
        }

        if (id >= BtnVariant && _product?.Variants != null)
        {
            var variants = _product.Variants();
            var i = id - BtnVariant;
            if (i < variants.Count)
            {
                _pm.SendGump(new ShardShopGump(_pm, _category, _product, variants[i], true));
            }

            return;
        }

        if (id >= BtnProduct && _category != null)
        {
            var products = CategoryProducts();
            var i = id - BtnProduct;
            if (i < products.Count)
            {
                var p = products[i];
                _pm.SendGump(new ShardShopGump(_pm, _category, p, null, p.Variants == null));
            }

            return;
        }

        if (id >= BtnCategory)
        {
            var i = id - BtnCategory;
            if (i < ShardShop.Categories.Count)
            {
                _pm.SendGump(new ShardShopGump(_pm, ShardShop.Categories[i]));
            }
        }
    }
}
