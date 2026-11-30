using System;
using System.Collections.Generic;
using System.Reflection;
using Server.Items;
using Server.Logging;

namespace Server.Custom.Combat;

/// <summary>
/// Shard custom: the game's own, smaller set of weapons, armour and shields.
///
/// Weapons (12): Katana, Broadsword, Double Axe / Quarter Staff, Mace, War Hammer / Dagger, Kryss, Spear / Bow,
/// Crossbow, Heavy Crossbow. Armour: leather, studded leather, chainmail and plate (plus cloth), in that order of
/// protection; bone becomes studded leather, dragon becomes plate, ringmail chain. Shields (3): Buckler, Metal Kite
/// Shield, Heater Shield.
///
/// Every other kind turns into its replacement (WeaponSet.Map.cs and ArmorSet.Map.cs, made by tools/design), keeping
/// what made it that piece: material, quality, magic, slayers, poison, crafter, engraving, durability, name, colour.
/// The replacement's own numbers apply. Pieces already in the world convert at startup; new ones (loot, crafting,
/// vendors, creature gear) right after they're made. Tools, artifacts, house lock-downs and out-of-world items
/// (vendor display copies) are left alone. Settings: shard.weapons.twelve, shard.armor.fewer (both on).
/// </summary>
public static partial class GearSet
{
    private static readonly ILogger logger = LogFactory.GetLogger(typeof(GearSet));
    private static readonly Dictionary<Type, Type> _replace = new();
    private static readonly HashSet<Type> _kept = new();
    private static bool _weapons, _armor;

    // Copied from the old piece, in this order (the colour last: setting a material recolours).
    private static readonly string[] Carried =
    [
        "Quality", "Resource", "DamageLevel", "AccuracyLevel", "DurabilityLevel", "ProtectionLevel", "Durability",
        "Slayer", "Slayer2", "Poison", "PoisonCharges", "Crafter", "PlayerConstructed", "Identified", "EngravedText",
        "MaxHitPoints", "HitPoints", "LootType", "Insured", "BlessedFor", "Movable", "Name", "Hue"
    ];

    public static void Configure()
    {
        _weapons = ServerConfiguration.GetOrUpdateSetting("shard.weapons.twelve", true);
        _armor = ServerConfiguration.GetOrUpdateSetting("shard.armor.fewer", true);
        if (_weapons)
        {
            Load(WeaponReplacements, WeaponKept);
        }

        if (_armor)
        {
            Load(ArmorReplacements, ArmorKept);
        }
    }

    private static void Load((string Old, string New)[] map, string[] kept)
    {
        foreach (var (oldName, newName) in map)
        {
            if (Find(oldName) is { } o && Find(newName) is { } n)
            {
                _replace[o] = n;
            }
        }

        foreach (var name in kept)
        {
            if (Find(name) is { } k)
            {
                _kept.Add(k);
            }
        }
    }

    public static void Initialize()
    {
        if (_replace.Count == 0)
        {
            return;
        }

        var old = new List<Item>();
        foreach (var item in World.Items.Values)
        {
            if (_replace.ContainsKey(item.GetType()))
            {
                old.Add(item);
            }
        }

        var done = 0;
        foreach (var item in old)
        {
            if (Convert(item) != null)
            {
                done++;
            }
        }

        if (old.Count > 0)
        {
            logger.Information("Shard: {Done} of {Count} old weapons, armour pieces and shields turned into the shard's own.",
                done, old.Count);
        }
    }

    private static Type Find(string name) =>
        AssemblyHandler.FindTypeByFullName($"Server.Items.{name}") ?? AssemblyHandler.FindTypeByName(name);

    public static bool IsKept(Type t) => _kept.Contains(t);

    /// <summary>The kind an old weapon, armour piece or shield turns into; null for the shard's own (and anything else).</summary>
    public static Type ReplacementFor(Type t) => t != null && _replace.TryGetValue(t, out var n) ? n : null;

    /// <summary>Called by every new weapon and armour piece: an old kind is swapped right after it's placed.</summary>
    public static void OnCreated(Item item)
    {
        if (World.Running && _replace.ContainsKey(item.GetType()))
        {
            Timer.DelayCall(() => Convert(item));
        }
    }

    /// <summary>Swaps the piece for its replacement in the same place; returns the new one (null if left alone).</summary>
    public static Item Convert(Item old)
    {
        if (old == null || old.Deleted || !_replace.TryGetValue(old.GetType(), out var type) ||
            old.IsLockedDown || old.IsSecure)
        {
            return null; // house lock-downs keep what they are: the house tracks those items itself
        }

        if (old.Parent == null && (old.Map == null || old.Map == Map.Internal))
        {
            return null; // out of the world (a vendor's display copy, a template): it converts once it's placed
        }

        Item fresh;
        try
        {
            fresh = (Item)Activator.CreateInstance(type);
        }
        catch (Exception e)
        {
            logger.Warning("Shard: couldn't make a {Type}: {Error}", type.Name, e.Message);
            return null;
        }

        foreach (var name in Carried)
        {
            var from = old.GetType().GetProperty(name, BindingFlags.Instance | BindingFlags.Public);
            var to = type.GetProperty(name, BindingFlags.Instance | BindingFlags.Public);
            if (from?.CanRead != true || to?.CanWrite != true || to.SetMethod?.IsPublic != true ||
                !to.PropertyType.IsAssignableFrom(from.PropertyType))
            {
                continue;
            }

            try
            {
                var value = from.GetValue(old);

                // A material only carries over within its own kind (metal to metal, leather to leather): bone
                // armour is "iron" and dragon armour "scales", which studded leather and plate can't be made of.
                if (value is CraftResource res && to.GetValue(fresh) is CraftResource own &&
                    CraftResources.GetType(res) != CraftResources.GetType(own))
                {
                    continue;
                }

                to.SetValue(fresh, value);
            }
            catch
            {
                // a property this piece doesn't take: leave its own value
            }
        }

        var parent = old.Parent;
        var location = old.Location;
        var map = old.Map;
        var layer = old.Layer;
        old.Delete();

        switch (parent)
        {
            case Mobile m:
                {
                    // Worn: put the new one on the same body part (no requirement check: it was already worn).
                    if (fresh.Layer is Layer.Invalid)
                    {
                        fresh.Layer = layer;
                    }

                    if (m.FindItemOnLayer(fresh.Layer) == null)
                    {
                        m.AddItem(fresh);
                    }
                    else if (m.Backpack is { } pack)
                    {
                        pack.DropItem(fresh);
                    }
                    else
                    {
                        fresh.MoveToWorld(m.Location, m.Map);
                    }

                    break;
                }
            case Container c:
                {
                    c.AddItem(fresh);
                    fresh.Location = location;
                    break;
                }
            default:
                {
                    fresh.MoveToWorld(location, map);
                    break;
                }
        }

        return fresh;
    }
}
