using System;
using System.Collections.Generic;
using System.Reflection;
using Server.Items;
using Server.Logging;

namespace Server.Custom.Combat;

/// <summary>
/// Shard custom: the game's 12 weapons (3 per fighting skill: fast, balanced, two-handed).
///
/// Every other weapon kind turns into its replacement (WeaponSet.Map.cs, made by tools/design/weapon_set.py), keeping
/// what made it that weapon: material, quality, magic levels, slayers, poison, crafter, engraving, durability, name
/// and colour. The replacement's own damage, speed and strength requirement apply. Weapons already in the world are
/// converted at startup; new ones (loot, crafting, vendors, creature gear, [add) the moment after they're made.
/// Tools and artifacts are left alone. Setting: shard.weapons.twelve (default on).
/// </summary>
public static partial class WeaponSet
{
    private static readonly ILogger logger = LogFactory.GetLogger(typeof(WeaponSet));
    private static readonly Dictionary<Type, Type> _replace = new();
    private static readonly HashSet<Type> _kept = new();
    private static bool _enabled;

    // Copied from the old weapon, in this order (the colour last: setting a material recolours).
    private static readonly string[] Carried =
    [
        "Quality", "Resource", "DamageLevel", "AccuracyLevel", "DurabilityLevel", "Slayer", "Slayer2", "Poison",
        "PoisonCharges", "Crafter", "PlayerConstructed", "Identified", "EngravedText", "MaxHitPoints", "HitPoints",
        "LootType", "Insured", "BlessedFor", "Movable", "Name", "Hue"
    ];

    public static void Configure()
    {
        _enabled = ServerConfiguration.GetOrUpdateSetting("shard.weapons.twelve", true);
        foreach (var (oldName, newName) in Replacements)
        {
            if (Find(oldName) is { } o && Find(newName) is { } n)
            {
                _replace[o] = n;
            }
        }

        foreach (var name in Kept)
        {
            if (Find(name) is { } k)
            {
                _kept.Add(k);
            }
        }
    }

    public static void Initialize()
    {
        if (!_enabled)
        {
            return;
        }

        // Weapons already in the world (worn, carried, banked, in containers and on the ground).
        var old = new List<BaseWeapon>();
        foreach (var item in World.Items.Values)
        {
            if (item is BaseWeapon w && _replace.ContainsKey(w.GetType()))
            {
                old.Add(w);
            }
        }

        var done = 0;
        foreach (var w in old)
        {
            if (Convert(w) != null)
            {
                done++;
            }
        }

        if (done > 0 || old.Count > 0)
        {
            logger.Information("Shard: {Done} of {Count} old weapons turned into the shard's 12.", done, old.Count);
        }
    }

    private static Type Find(string name) =>
        AssemblyHandler.FindTypeByFullName($"Server.Items.{name}") ?? AssemblyHandler.FindTypeByName(name);

    public static bool IsKept(Type t) => _kept.Contains(t);

    public static Type ReplacementFor(Type t) => _enabled && _replace.TryGetValue(t, out var n) ? n : null;

    /// <summary>Called by every new weapon: an old kind is swapped for its replacement right after it's placed.</summary>
    public static void OnCreated(BaseWeapon w)
    {
        if (_enabled && World.Running && _replace.ContainsKey(w.GetType()))
        {
            Timer.DelayCall(() => Convert(w));
        }
    }

    /// <summary>Swaps the weapon for its replacement in the same place; returns the new weapon (null if left alone).</summary>
    public static BaseWeapon Convert(BaseWeapon old)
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

        BaseWeapon fresh;
        try
        {
            fresh = (BaseWeapon)Activator.CreateInstance(type);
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
                to.SetValue(fresh, from.GetValue(old));
            }
            catch
            {
                // a property this weapon doesn't take: leave its own value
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
                    // Worn: put the new one in the same hand (no strength check: it was already being worn).
                    fresh.Layer = fresh.Layer is Layer.OneHanded or Layer.TwoHanded ? fresh.Layer : layer;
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
