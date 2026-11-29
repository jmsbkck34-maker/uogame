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
        [typeof(Alchemist)] = new[] { 1085, 1086, 1087 },
        [typeof(Weaver)] = new[] { 1082, 1083, 1084 }, // shares the Tailor look
        [typeof(InnKeeper)] = new[] { 1100, 1101, 1102 },
        [typeof(Armorer)] = new[] { 1103, 1104, 1105 },
        [typeof(Weaponsmith)] = new[] { 1106, 1107, 1108 },
        [typeof(Banker)] = new[] { 1109, 1110, 1111 },
        [typeof(Minter)] = new[] { 1112, 1113, 1114 },
        [typeof(Provisioner)] = new[] { 1115, 1116, 1117 },
        [typeof(Cobbler)] = new[] { 1118, 1119, 1120 },
        [typeof(Fisherman)] = new[] { 1121, 1122, 1123 },
        [typeof(Butcher)] = new[] { 1124, 1125, 1126 },
        [typeof(Healer)] = new[] { 1127, 1128, 1129 },
        [typeof(HealerGuildmaster)] = new[] { 1127, 1128, 1129 },
        [typeof(WanderingHealer)] = new[] { 1127, 1128, 1129 },
        [typeof(TavernKeeper)] = new[] { 1130, 1131, 1132 },
        [typeof(Barkeeper)] = new[] { 1130, 1131, 1132 }, // shares the Tavern Keeper look
        [typeof(Waiter)] = new[] { 1133, 1134, 1135 },
        [typeof(Cook)] = new[] { 1136, 1137, 1138 },
        [typeof(Baker)] = new[] { 1139, 1140, 1141 },
        [typeof(AnimalTrainer)] = new[] { 1142, 1143, 1144 },
        [typeof(Shipwright)] = new[] { 1145, 1146, 1147 },
        [typeof(Herbalist)] = new[] { 1148, 1149, 1150 },
        [typeof(Carpenter)] = new[] { 1151, 1152, 1153 },
        [typeof(Architect)] = new[] { 1154, 1155, 1156 },
        [typeof(RealEstateBroker)] = new[] { 1154, 1155, 1156 }, // shares the Architect look
        [typeof(Mapmaker)] = new[] { 1157, 1158, 1159 },
        [typeof(Tinker)] = new[] { 1160, 1161, 1162 },
        [typeof(TinkerGuildmaster)] = new[] { 1160, 1161, 1162 },
        [typeof(Jeweler)] = new[] { 1163, 1164, 1165 },
        [typeof(Tanner)] = new[] { 1166, 1167, 1168 },
        [typeof(Furtrader)] = new[] { 1166, 1167, 1168 }, // shares the Tanner look
        [typeof(CustomHairstylist)] = new[] { 1169, 1170, 1171 },
        [typeof(Scribe)] = new[] { 1172, 1173, 1174 },
        [typeof(Bowyer)] = new[] { 1175, 1176, 1177 },
        [typeof(RangerGuildmaster)] = new[] { 1175, 1176, 1177 }, // shares the Bowyer look
        [typeof(Farmer)] = new[] { 1178, 1179, 1180 },
        [typeof(Rancher)] = new[] { 1178, 1179, 1180 }, // shares the Farmer look
        [typeof(Beekeeper)] = new[] { 1178, 1179, 1180 }, // shares the Farmer look
        [typeof(Bard)] = new[] { 1181, 1182, 1183 },
        [typeof(BardGuildmaster)] = new[] { 1181, 1182, 1183 },
        [typeof(WarriorGuildmaster)] = new[] { 1184, 1185, 1186 },
        [typeof(MinerGuildmaster)] = new[] { 1187, 1188, 1189 },
        [typeof(ThiefGuildmaster)] = new[] { 1190, 1191, 1192 },
        [typeof(FisherGuildmaster)] = new[] { 1121, 1122, 1123 }, // shares the Fisherman look
        [typeof(MerchantGuildmaster)] = new[] { 1115, 1116, 1117 } // shares the Provisioner look
    };

    private static readonly HashSet<int> _allBodies = new();

    // Blacksmiths hammer now and then while idle (people action 6, "fidget2", 8 frames; was monster misc1).
    private static readonly int[] _hammerBodies = { 1076, 1077, 1078 };
    private const int HammerAction = 6;
    private const int HammerFrames = 8;
    private static readonly HashSet<BaseVendor> _smiths = new();
    private static Timer _idleTimer;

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
            Track(vendor);
            return; // already has its variant
        }

        vendor.Body = bodies[Utility.Random(bodies.Length)];
        vendor.Hue = 0; // a hue would tint the whole drawn model, skin and clothes alike
        Track(vendor);
    }

    /// <summary>Starts the idle animations (called from BaseVendor.CheckMorph via Apply).</summary>
    private static void Track(BaseVendor vendor)
    {
        if (Array.IndexOf(_hammerBodies, (int)vendor.Body) >= 0)
        {
            _smiths.Add(vendor);
            _idleTimer ??= Timer.DelayCall(TimeSpan.FromSeconds(4), TimeSpan.FromSeconds(4), IdleTick);
        }
    }

    private static void IdleTick()
    {
        _smiths.RemoveWhere(v => v.Deleted || Array.IndexOf(_hammerBodies, (int)v.Body) < 0);
        foreach (var v in _smiths)
        {
            if (v.Alive && v.Combatant == null && v.Map != null && v.Map != Map.Internal && Utility.RandomDouble() < 0.4)
            {
                v.Animate(HammerAction, HammerFrames, 1, true, false, 0);
            }
        }
    }
}
