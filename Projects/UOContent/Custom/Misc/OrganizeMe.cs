using System;
using System.Collections.Generic;
using ModernUO.CodeGeneratedEvents;
using ModernUO.Serialization;
using Server.Items;
using Server.Mobiles;

namespace Server.Custom.Misc;

/// <summary>
/// Shard custom: [organizeme, for the grid backpack. Empties every ordinary bag in the backpack (bags, plain
/// pouches, backpacks, old organizer bags) into the backpack itself, merging stacks and removing the empty
/// bags, then sorts everything into grid order by kind: gold, bandages, potions, reagents, scrolls, ammo,
/// weapons, armor, clothing, jewelry, tools, resources, gems, food, books, shard items, the rest. Trapped
/// pouches, keyrings and other special containers stay. Bags are also emptied at login.
/// The grid backpack shows items in the order of their container position, so the order is saved.
/// </summary>
public static class OrganizeMe
{
    // Grid order: position (X, Y) in the backpack encodes the slot, read row by row by the client grid.
    private const int GridX = 44;
    private const int GridY = 65;
    private const int PerRow = 100;

    private static readonly HashSet<Type> _gemTypes = new()
    {
        typeof(Amber), typeof(Amethyst), typeof(Citrine), typeof(Diamond), typeof(Emerald),
        typeof(Ruby), typeof(Sapphire), typeof(StarSapphire), typeof(Tourmaline)
    };

    private static readonly Dictionary<Mobile, DateTime> _lastUse = new();

    public static void Initialize()
    {
        CommandSystem.Register("OrganizeMe", AccessLevel.Player, e =>
        {
            if (e.Mobile is PlayerMobile pm)
            {
                Organize(pm);
            }
        });
    }

    [OnEvent(nameof(PlayerMobile.PlayerLoginEvent))]
    public static void OnLogin(PlayerMobile pm)
    {
        if (pm.Backpack != null)
        {
            var emptied = FlattenBags(pm, pm.Backpack, out _);
            if (emptied > 0)
            {
                pm.SendMessage(0x3B2, $"Emptied {emptied} bag{(emptied == 1 ? "" : "s")} into your backpack (no bags in bags). [organizeme sorts it.");
            }
        }
    }

    // Lower sorts first.
    private static int Order(Item item) =>
        item switch
        {
            Gold or BankCheck => 0,
            Bandage => 1,
            BasePotion => 2,
            BaseReagent => 3,
            SpellScroll or BlankScroll => 4,
            Arrow or Bolt => 5,
            BaseWeapon => 6,
            BaseArmor => 7,
            BaseClothing => 8,
            BaseJewel => 9,
            BaseTool or BaseHarvestTool => 10,
            BaseIngot or BaseOre or Log or Board or BaseHides or BaseLeather or BaseGranite or Cloth or BoltOfCloth
                or UncutCloth or Feather or Shaft or Bone or Sand or Wool or Cotton or Flax => 11,
            _ when _gemTypes.Contains(item.GetType()) => 12,
            Server.Items.Food => 13,
            Spellbook or Runebook or RecallRune or BaseBook => 14,
            Key or KeyRing => 15,
            _ when item.GetType().Namespace?.StartsWith("Server.Custom", StringComparison.Ordinal) == true => 16,
            Container => 18,
            _ => 17
        };

    /// <summary>An ordinary bag that gets emptied into the backpack (special containers stay).</summary>
    private static bool IsPlainBag(Item item) =>
        item is OrganizerBag or Bag or Backpack ||
        item is Pouch { TrapType: TrapType.None };

    /// <summary>Moves everything out of ordinary bags (and bags inside them) into the pack; removes the empty bags.</summary>
    public static int FlattenBags(Mobile m, Container pack, out int leftInBags)
    {
        leftInBags = 0;
        var emptied = 0;
        foreach (var bag in new List<Item>(pack.Items))
        {
            if (bag is not Container c || !IsPlainBag(c) || !c.Movable)
            {
                continue;
            }

            FlattenBags(m, c, out _); // bags inside this bag first
            foreach (var item in new List<Item>(c.Items))
            {
                if (!pack.TryDropItem(m, item, false, false))
                {
                    leftInBags++;
                }
            }

            if (c.Items.Count == 0)
            {
                c.Delete();
                emptied++;
            }
        }

        return emptied;
    }

    public static void Organize(PlayerMobile pm)
    {
        if (pm.Backpack is not { } pack)
        {
            return;
        }

        if (_lastUse.TryGetValue(pm, out var last) && Core.Now - last < TimeSpan.FromSeconds(3))
        {
            pm.SendMessage("You just organized your backpack. Wait a few seconds.");
            return;
        }

        _lastUse[pm] = Core.Now;

        if (!pm.Alive)
        {
            pm.SendMessage("You can't do that while dead.");
            return;
        }

        var emptied = FlattenBags(pm, pack, out var leftInBags);

        // Merge matching stacks (potions, reagents, ammo...) that are lying side by side.
        var loose = new List<Item>(pack.Items);
        for (var i = 0; i < loose.Count; i++)
        {
            var a = loose[i];
            if (a.Deleted || !a.Stackable)
            {
                continue;
            }

            for (var j = i + 1; j < loose.Count; j++)
            {
                var b = loose[j];
                if (!b.Deleted && b.Stackable && b.GetType() == a.GetType() && b.ItemID == a.ItemID && b.Hue == a.Hue &&
                    a.StackWith(pm, b, false))
                {
                    // b was merged into a (and deleted)
                }
            }
        }

        var items = new List<Item>(pack.Items);
        items.Sort((a, b) =>
        {
            var c = Order(a).CompareTo(Order(b));
            if (c == 0)
            {
                c = string.CompareOrdinal(a.GetType().Name, b.GetType().Name);
            }

            if (c == 0)
            {
                c = a.Hue.CompareTo(b.Hue);
            }

            return c != 0 ? c : a.Serial.CompareTo(b.Serial);
        });

        for (var i = 0; i < items.Count; i++)
        {
            items[i].Location = new Point3D(GridX + i % PerRow, GridY + i / PerRow, 0);
        }

        pm.PlaySound(0x48);
        var msg = $"Sorted {items.Count} item{(items.Count == 1 ? "" : "s")} into your backpack grid";
        msg += emptied > 0 ? $" and emptied {emptied} bag{(emptied == 1 ? "" : "s")}." : ".";
        if (leftInBags > 0)
        {
            msg += $" {leftInBags} item{(leftInBags == 1 ? "" : "s")} didn't fit and stayed in a bag.";
        }

        pm.SendMessage(0x3F, msg);
    }
}

/// <summary>A bag made by [organizeme. It remembers its category so later runs reuse it.</summary>
[SerializationGenerator(0, false)]
public partial class OrganizerBag : Bag
{
    [SerializableField(0)]
    [SerializedCommandProperty(AccessLevel.GameMaster)]
    private string _category;

    [Constructible]
    public OrganizerBag() : this("Miscellaneous", 0)
    {
    }

    public OrganizerBag(string category, int hue)
    {
        _category = category;
        Hue = hue;
    }

    public override string DefaultName => _category == null ? "a bag" : $"a bag of {_category.ToLowerInvariant()}";
}
