using System;
using System.Collections.Generic;
using ModernUO.Serialization;
using Server.Items;
using Server.Mobiles;

namespace Server.Custom.Misc;

/// <summary>
/// Shard custom: [organizeme. Sorts the loose items in the player's backpack into labeled, colored
/// bags by kind (reagents, potions, gems, resources, weapons, armor ...). Stacks merge as they go in.
/// Bags made by an earlier [organizeme are reused. Gold, checks, keys, other containers and items
/// that can't be moved stay where they are.
/// </summary>
public static class OrganizeMe
{
    private record Category(string Name, int Hue);

    private static readonly Category Reagents = new("Reagents", 0x48D);
    private static readonly Category Potions = new("Potions", 0x21);
    private static readonly Category Healing = new("Bandages", 0x3B2);
    private static readonly Category Scrolls = new("Scrolls", 0x480);
    private static readonly Category Gems = new("Gems", 0x489);
    private static readonly Category Resources = new("Resources", 0x972);
    private static readonly Category Ammo = new("Arrows and bolts", 0x59B);
    private static readonly Category Weapons = new("Weapons", 0x455);
    private static readonly Category Armor = new("Armor", 0x3E9);
    private static readonly Category Clothing = new("Clothing", 0x4F2);
    private static readonly Category Jewelry = new("Jewelry", 0x8A5);
    private static readonly Category Tools = new("Tools", 0x96D);
    private static readonly Category Food = new("Food", 0x2E);
    private static readonly Category Books = new("Books and runes", 0x485);
    private static readonly Category Shard = new("Shard items", 0x8A5);
    private static readonly Category Misc = new("Miscellaneous", 0x3BF);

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

    private static Category Classify(Item item) =>
        item switch
        {
            Gold or BankCheck or Key or KeyRing or Container => null, // stay loose
            BaseReagent => Reagents,
            BasePotion => Potions,
            Bandage => Healing,
            SpellScroll or BlankScroll => Scrolls,
            Arrow or Bolt => Ammo,
            BaseWeapon => Weapons,
            BaseArmor => Armor,
            BaseClothing => Clothing,
            BaseJewel => Jewelry,
            BaseTool or BaseHarvestTool => Tools,
            Server.Items.Food => Food,
            Spellbook or Runebook or RecallRune or BaseBook => Books,
            BaseIngot or BaseOre or Log or Board or BaseHides or BaseLeather or BaseGranite or Cloth or BoltOfCloth
                or UncutCloth or Feather or Shaft or Bone or Sand or Wool or Cotton or Flax => Resources,
            _ when _gemTypes.Contains(item.GetType()) => Gems,
            _ when item.GetType().Namespace?.StartsWith("Server.Custom", StringComparison.Ordinal) == true => Shard,
            _ => Misc
        };

    public static void Organize(PlayerMobile pm)
    {
        if (pm.Backpack is not { } pack)
        {
            return;
        }

        if (_lastUse.TryGetValue(pm, out var last) && Core.Now - last < TimeSpan.FromSeconds(5))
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

        // Bags from an earlier [organizeme, by category name.
        var bags = new Dictionary<string, List<OrganizerBag>>();
        foreach (var item in pack.Items)
        {
            if (item is OrganizerBag bag && bag.Category != null)
            {
                if (!bags.TryGetValue(bag.Category, out var list))
                {
                    bags[bag.Category] = list = new List<OrganizerBag>();
                }

                list.Add(bag);
            }
        }

        // Copy first: moving items changes pack.Items.
        var loose = new List<Item>(pack.Items);
        var moved = 0;
        var newBags = 0;
        var leftOver = 0;

        foreach (var item in loose)
        {
            if (item.Deleted || item.Parent != pack || !item.Movable || item is OrganizerBag)
            {
                continue;
            }

            var category = Classify(item);
            if (category == null)
            {
                continue;
            }

            if (!bags.TryGetValue(category.Name, out var list))
            {
                bags[category.Name] = list = new List<OrganizerBag>();
            }

            var placed = false;
            foreach (var bag in list)
            {
                if (bag.TryDropItem(pm, item, false, false))
                {
                    placed = true;
                    break;
                }
            }

            if (!placed)
            {
                // Need a new bag. It goes into the pack first, so the pack must have room for it.
                var bag = new OrganizerBag(category.Name, category.Hue);
                if (!pack.TryDropItem(pm, bag, false, false))
                {
                    bag.Delete();
                    leftOver++;
                    continue;
                }

                list.Add(bag);
                newBags++;

                if (!bag.TryDropItem(pm, item, false, false))
                {
                    leftOver++;
                    continue;
                }
            }

            moved++;
        }

        pm.PlaySound(0x48);

        if (moved == 0)
        {
            pm.SendMessage("Your backpack is already organized.");
            return;
        }

        var msg = $"Organized {moved} item{(moved == 1 ? "" : "s")}";
        msg += newBags > 0 ? $", with {newBags} new bag{(newBags == 1 ? "" : "s")}." : ".";
        if (leftOver > 0)
        {
            msg += $" {leftOver} item{(leftOver == 1 ? "" : "s")} didn't fit and stayed loose.";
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
