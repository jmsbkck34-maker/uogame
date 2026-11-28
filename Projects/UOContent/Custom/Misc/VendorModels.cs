using System;
using System.Collections.Generic;
using Server.Mobiles;

namespace Server.Custom.Misc;

/// <summary>
/// Shard custom: town vendors in the shard's own art. Each vendor type has three colour variants
/// (tools/animforge/models/&lt;type&gt;-a, -b, -c); every vendor gets one at random and keeps it.
/// Applied when the server starts and when a vendor spawns (BaseVendor.CheckMorph).
/// Turn off with shard.vendors.customModels = false (vendors go back to normal humans).
/// </summary>
public static class VendorModels
{
    public static bool Enabled => ServerConfiguration.GetSetting("shard.vendors.customModels", true);

    private static readonly Dictionary<Type, int[]> _bodies = new()
    {
        [typeof(Blacksmith)] = new[] { 1076, 1077, 1078 },
        [typeof(BlacksmithGuildmaster)] = new[] { 1076, 1077, 1078 },
        [typeof(Mage)] = new[] { 1079, 1080, 1081 },
        [typeof(MageGuildmaster)] = new[] { 1079, 1080, 1081 },
        [typeof(Tailor)] = new[] { 1082, 1083, 1084 },
        [typeof(TailorGuildmaster)] = new[] { 1082, 1083, 1084 },
        [typeof(Alchemist)] = new[] { 1085, 1086, 1087 }
    };

    private static readonly HashSet<int> _allBodies = new();

    static VendorModels()
    {
        foreach (var bodies in _bodies.Values)
        {
            _allBodies.UnionWith(bodies);
        }
    }

    public static void Apply(BaseVendor vendor)
    {
        if (vendor.Deleted || vendor.Map == null || vendor.Map == Map.Internal)
        {
            return;
        }

        if (!Enabled || !_bodies.TryGetValue(vendor.GetType(), out var bodies))
        {
            // Turned off (or not a covered type): undo a custom look.
            if (_allBodies.Contains(vendor.Body))
            {
                vendor.Body = vendor.Race.AliveBody(vendor);
                vendor.Hue = vendor.Race.RandomSkinHue();
            }

            return;
        }

        if (Array.IndexOf(bodies, (int)vendor.Body) >= 0)
        {
            return; // already has its variant
        }

        vendor.Body = bodies[Utility.Random(bodies.Length)];
        vendor.Hue = 0; // a hue would tint the whole drawn model, skin and clothes alike
    }
}
