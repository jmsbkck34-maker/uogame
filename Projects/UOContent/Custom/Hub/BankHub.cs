using System;
using System.Collections.Generic;
using ModernUO.Serialization;
using Server.Engines.Spawners;
using Server.Gumps;
using Server.Items;
using Server.Mobiles;
using Server.Network;

namespace Server.Custom.Hub;

/// <summary>
/// Shard custom: the West Britain Bank hub. [BuildHub places a row of vendor NPCs (on 1-mobile
/// spawners so they come back if killed or deleted) and a free supply shelf outside the bank.
/// Running it again replaces what it placed before.
/// </summary>
public static class BankHub
{
    public const string Tag = "ShardHub";

    // Vendors stand still side by side in one row on the street south of the bank.
    private static readonly string[] _vendors =
    {
        "Mage", "Alchemist", "Herbalist", "Healer", "Provisioner", "Blacksmith", "Weaponsmith", "Armorer", "Bowyer",
        "Tailor", "Tinker", "Carpenter", "Scribe", "AnimalTrainer", "Fisherman", "Jeweler", "Baker", "Butcher"
    };

    private const int RowY = 1700;
    private const int RowStartX = 1420;
    private const int RowSpacing = 1;

    // Area the hub occupies, used to find vendors from an earlier build.
    private static readonly Rectangle2D _hubArea = new(new Point2D(1405, 1694), new Point2D(1450, 1712));

    private static readonly Point3D _shelfSpot = new(1443, 1695, 0);

    /// <summary>The vendor row and supply shelf are off by default (single-player start). [supply opens the shelf for staff.</summary>
    public static bool Enabled => ServerConfiguration.GetSetting("shard.hub.enabled", false);

    public static void Initialize()
    {
        CommandSystem.Register("BuildHub", AccessLevel.Developer, e => Build(e.Mobile));
        CommandSystem.Register("ClearHub", AccessLevel.Developer, e =>
        {
            var n = Clear();
            e.Mobile.SendMessage(0x3F, $"West Britain Bank hub removed ({n} vendors and shelves).");
        });

        // Staff: the supply shelf's kits and catalog, from anywhere.
        CommandSystem.Register("Supply", AccessLevel.GameMaster, e =>
        {
            if (e.Mobile is PlayerMobile pm)
            {
                pm.SendGump(new SupplyShelfGump(pm, null));
            }
        });

        // With the hub off, remove any vendor row or shelf left from an earlier build.
        EventSink.ServerStarted += () =>
        {
            if (!Enabled)
            {
                var n = Clear();
                if (n > 0)
                {
                    Server.Logging.LogFactory.GetLogger(typeof(BankHub)).Information("Shard: removed the bank hub ({Count} vendors and shelves).", n);
                }
            }
        };
    }

    /// <summary>Deletes every supply shelf and the stationary hub vendors. Returns how many.</summary>
    public static int Clear()
    {
        var old = new List<IEntity>();
        foreach (var item in World.Items.Values)
        {
            if (item is SupplyShelf || item.Name?.StartsWith(Tag, StringComparison.Ordinal) == true)
            {
                old.Add(item);
            }
        }

        foreach (var m in Map.Felucca.GetMobilesInBounds(_hubArea))
        {
            if (m is BaseVendor { CantWalk: true })
            {
                old.Add(m);
            }
        }

        foreach (var e in old)
        {
            if (e is BaseSpawner spawner)
            {
                spawner.RemoveSpawns();
            }

            e.Delete();
        }

        return old.Count;
    }

    public static void Build(Mobile from)
    {
        var old = new List<Item>();
        foreach (var item in World.Items.Values)
        {
            if (item is SupplyShelf || item.Name?.StartsWith(Tag, StringComparison.Ordinal) == true)
            {
                old.Add(item);
            }
        }

        foreach (var item in old)
        {
            if (item is BaseSpawner spawner)
            {
                spawner.RemoveSpawns();
            }

            item.Delete();
        }

        // Remove stationary vendors placed by an earlier build.
        var oldVendors = new List<Mobile>();
        foreach (var m in Map.Felucca.GetMobilesInBounds(_hubArea))
        {
            if (m is BaseVendor { CantWalk: true })
            {
                oldVendors.Add(m);
            }
        }

        foreach (var m in oldVendors)
        {
            m.Delete();
        }

        var map = Map.Felucca;
        var placed = 0;
        for (var i = 0; i < _vendors.Length; i++)
        {
            var type = AssemblyHandler.FindTypeByName(_vendors[i]);
            if (type == null || !typeof(BaseVendor).IsAssignableFrom(type))
            {
                from.SendMessage($"Unknown vendor type {_vendors[i]}.");
                continue;
            }

            var x = RowStartX + i * RowSpacing;
            var spot = new Point3D(x, RowY, map.GetAverageZ(x, RowY));
            var vendor = (BaseVendor)Activator.CreateInstance(type);
            vendor.CantWalk = true;
            vendor.Home = spot;
            vendor.RangeHome = 0;
            vendor.Direction = Direction.North;
            vendor.MoveToWorld(spot, map);
            placed++;
        }

        new SupplyShelf().MoveToWorld(FindSpot(map, _shelfSpot, 2), map);
        from.SendMessage(0x3F, $"West Britain Bank hub built: {placed} vendors and a supply shelf. Type [save to keep it.");
    }

    private static Point3D FindSpot(Map map, Point3D p, int range)
    {
        for (var r = 0; r <= range; r++)
        {
            for (var dx = -r; dx <= r; dx++)
            {
                for (var dy = -r; dy <= r; dy++)
                {
                    var x = p.X + dx;
                    var y = p.Y + dy;
                    var z = map.GetAverageZ(x, y);
                    if (map.CanSpawnMobile(x, y, z))
                    {
                        return new Point3D(x, y, z);
                    }
                }
            }
        }

        return p;
    }
}

/// <summary>
/// Shard custom: a free supply shelf. Each character can take each kit once per cooldown.
/// Staff place it with [add SupplyShelf (or [BuildHub).
/// </summary>
[SerializationGenerator(0)]
public partial class SupplyShelf : Item
{
    public record Kit(string Name, string Description, Func<Item[]> Make);

    public static readonly Kit[] Kits =
    {
        new("Reagents", "50 of each mage reagent", () => new Item[]
        {
            new BlackPearl(50), new Bloodmoss(50), new Garlic(50), new Ginseng(50),
            new MandrakeRoot(50), new Nightshade(50), new SulfurousAsh(50), new SpidersSilk(50)
        }),
        new("Healing", "100 bandages, 5 greater heal and 5 greater cure potions", () => new Item[]
        {
            new Bandage(100), Stack<GreaterHealPotion>(5), Stack<GreaterCurePotion>(5), Stack<RefreshPotion>(5)
        }),
        new("Archery", "200 arrows and 200 bolts", () => new Item[] { new Arrow(200), new Bolt(200) }),
        new("Gathering tools", "pickaxe, shovel, hatchet, fishing pole", () => new Item[]
        {
            new Pickaxe(), new Shovel(), new Hatchet(), new FishingPole()
        }),
        new("Crafting tools", "smith hammer, tinker tools, sewing kit, scissors", () => new Item[]
        {
            new SmithHammer(), new TinkerTools(), new SewingKit(), new Scissors()
        }),
        new("Travel", "10 blank recall runes and a spellbook", () => new Item[]
        {
            Stack<RecallRune>(10), new Spellbook()
        }),
        new("Food", "10 bread loaves and 10 cooked birds", () => new Item[] { new BreadLoaf(10), new CookedBird(10) })
    };

    private static Item Stack<T>(int count) where T : Item, new()
    {
        var bag = new Bag { Name = $"a bag of {count} {typeof(T).Name}" };
        for (var i = 0; i < count; i++)
        {
            bag.DropItem(new T());
        }

        return bag;
    }

    public static TimeSpan Cooldown => ServerConfiguration.GetSetting("shard.supply.cooldown", TimeSpan.FromHours(4));

    [Constructible(AccessLevel.GameMaster)]
    public SupplyShelf() : base(0x1E76)
    {
        Movable = false;
        Hue = 0x8A5;
    }

    public override string DefaultName => "a supply shelf";

    public override void OnSingleClick(Mobile from)
    {
        base.OnSingleClick(from);
        LabelTo(from, "free supplies: double-click");
    }

    public override void OnDoubleClick(Mobile from)
    {
        if (!from.InRange(GetWorldLocation(), 3))
        {
            from.SendLocalizedMessage(500446); // That is too far away.
            return;
        }

        if (from is PlayerMobile pm)
        {
            pm.SendGump(new SupplyShelfGump(pm, this));
        }
    }

    /// <summary>Time left before this character can take the kit again (zero if available).</summary>
    public static TimeSpan GetWait(PlayerMobile pm, int kit)
    {
        foreach (var flag in ShardData.PeekFlagsWithPrefix(pm, $"supply:{kit}:"))
        {
            if (long.TryParse(flag[(flag.LastIndexOf(':') + 1)..], out var ticks))
            {
                var ready = new DateTime(ticks) + Cooldown;
                if (ready > Core.Now)
                {
                    return ready - Core.Now;
                }
            }
        }

        return TimeSpan.Zero;
    }

    public static void Take(PlayerMobile pm, int kit)
    {
        var wait = GetWait(pm, kit);
        if (wait > TimeSpan.Zero)
        {
            pm.SendMessage($"You can take that kit again in {Murder.MurderPenalty.FormatTime(wait)}.");
            return;
        }

        ShardData.TakeFlagsWithPrefix(pm, $"supply:{kit}:");
        ShardData.SetFlag(pm, $"supply:{kit}:{Core.Now.Ticks}");

        var bag = new Bag { Name = $"{Kits[kit].Name} supplies", Hue = 0x8A5 };
        foreach (var item in Kits[kit].Make())
        {
            bag.DropItem(item);
        }

        pm.AddToBackpack(bag);
        pm.SendMessage(0x3F, $"You take the {Kits[kit].Name.ToLowerInvariant()} kit.");
    }
}

public class SupplyShelfGump : DynamicGump
{
    private readonly PlayerMobile _pm;
    private readonly SupplyShelf _shelf;

    public override bool Singleton => true;

    public SupplyShelfGump(PlayerMobile pm, SupplyShelf shelf) : base(120, 120)
    {
        _pm = pm;
        _shelf = shelf;
    }

    /// <summary>At a shelf: in range of it. Without one ([supply): staff only.</summary>
    public static bool CanUse(PlayerMobile pm, SupplyShelf shelf) =>
        shelf == null ? pm.AccessLevel >= AccessLevel.GameMaster : !shelf.Deleted && pm.InRange(shelf.GetWorldLocation(), 3);

    protected override void BuildLayout(ref DynamicGumpBuilder builder)
    {
        var height = 120 + SupplyShelf.Kits.Length * 40;
        builder.AddPage();
        builder.AddBackground(0, 0, 420, height, 9270);
        builder.AddAlphaRegion(10, 10, 400, height - 20);
        builder.AddHtml(20, 18, 380, 20, "<BASEFONT COLOR=#FFD700><CENTER><BIG>Supply Shelf</BIG></CENTER></BASEFONT>");
        builder.AddHtml(
            20,
            40,
            380,
            20,
            $"<BASEFONT COLOR=#AAAAAA><CENTER>Free kits, each once every {Murder.MurderPenalty.FormatTime(SupplyShelf.Cooldown)}</CENTER></BASEFONT>"
        );

        var y = 66;
        for (var i = 0; i < SupplyShelf.Kits.Length; i++)
        {
            var kit = SupplyShelf.Kits[i];
            var wait = SupplyShelf.GetWait(_pm, i);
            var ready = wait <= TimeSpan.Zero;

            if (ready)
            {
                builder.AddButton(25, y, 4005, 4007, i + 1);
            }

            var status = ready ? "" : $" <BASEFONT COLOR=#FF6666>({Murder.MurderPenalty.FormatTime(wait)})</BASEFONT>";
            builder.AddHtml(60, y, 340, 20, $"<BASEFONT COLOR=#FFFFFF>{kit.Name}</BASEFONT>{status}");
            builder.AddHtml(60, y + 17, 340, 20, $"<BASEFONT COLOR=#AAAAAA>{kit.Description}</BASEFONT>");
            y += 40;
        }

        builder.AddButton(25, y + 4, 4011, 4013, CatalogButton);
        builder.AddHtml(60, y + 6, 340, 20, "<BASEFONT COLOR=#FFD700>Catalog: Vanquishing weapons, Invulnerability armor, crafting resources</BASEFONT>");
    }

    private const int CatalogButton = 500;

    public override void OnResponse(NetState state, in RelayInfo info)
    {
        if (info.ButtonID == CatalogButton && CanUse(_pm, _shelf))
        {
            _pm.SendGump(new SupplyCatalogGump(_pm, _shelf));
            return;
        }

        var index = info.ButtonID - 1;
        if (index < 0 || index >= SupplyShelf.Kits.Length || !CanUse(_pm, _shelf))
        {
            return;
        }

        SupplyShelf.Take(_pm, index);
        _pm.SendGump(new SupplyShelfGump(_pm, _shelf));
    }
}
