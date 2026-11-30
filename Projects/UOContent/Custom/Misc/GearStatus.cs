using System;
using System.Collections.Generic;
using ModernUO.CodeGeneratedEvents;
using Server.Custom.Classes;
using Server.Gumps;
using Server.Items;
using Server.Mobiles;
using Server.Network;

namespace Server.Custom.Misc;

/// <summary>
/// Shard custom: [gear, a paperdoll-style window of everything you wear with each piece's durability
/// (green / yellow / red bar and hit points). It updates while open, and you get a warning when a worn
/// piece drops below 25% and again below 10%.
/// </summary>
public static class GearStatus
{
    // Worn slots, head to toe.
    public static readonly (Layer Layer, string Label)[] Slots =
    {
        (Layer.Helm, "Head"), (Layer.Neck, "Neck"), (Layer.Earrings, "Ears"), (Layer.InnerTorso, "Chest"),
        (Layer.MiddleTorso, "Tunic"), (Layer.OuterTorso, "Robe"), (Layer.Shirt, "Shirt"), (Layer.Cloak, "Cloak"),
        (Layer.Arms, "Arms"), (Layer.Gloves, "Hands"), (Layer.Bracelet, "Wrist"), (Layer.Ring, "Ring"),
        (Layer.OneHanded, "Weapon"), (Layer.TwoHanded, "Off-hand"), (Layer.Waist, "Waist"), (Layer.InnerLegs, "Legs"),
        (Layer.Pants, "Pants"), (Layer.OuterLegs, "Skirt"), (Layer.Shoes, "Feet"), (Layer.Talisman, "Talisman")
    };

    private static readonly HashSet<PlayerMobile> _open = new();
    private static readonly Dictionary<PlayerMobile, int> _shown = new();
    private static readonly Dictionary<Item, int> _warned = new();

    public static void Configure()
    {
        CommandSystem.Register("Gear", AccessLevel.Player, e =>
        {
            if (e.Mobile is PlayerMobile pm)
            {
                Open(pm);
            }
        });
    }

    public static void Initialize() => Timer.DelayCall(TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(2), Tick);

    public static void Open(PlayerMobile pm)
    {
        _open.Add(pm);
        _shown[pm] = Snapshot(pm);
        pm.SendGump(new GearStatusGump(pm));
    }

    public static void Closed(PlayerMobile pm)
    {
        _open.Remove(pm);
        _shown.Remove(pm);
    }

    /// <summary>(hit points, max) for gear that wears down; null for anything that doesn't.</summary>
    public static (int Hits, int Max)? Durability(Item item) => item switch
    {
        BaseWeapon w when w is not Fists => (w.HitPoints, w.MaxHitPoints),
        BaseArmor a                      => (a.HitPoints, a.MaxHitPoints),
        BaseClothing c                   => (c.HitPoints, c.MaxHitPoints),
        BaseJewel j                      => (j.HitPoints, j.MaxHitPoints),
        _                                => null
    };

    private static int Snapshot(PlayerMobile pm)
    {
        var hash = 17;
        foreach (var slot in Slots)
        {
            var item = pm.FindItemOnLayer(slot.Layer);
            hash = hash * 31 + (item?.Serial.GetHashCode() ?? 0);
            if (item != null && Durability(item) is { } d)
            {
                hash = hash * 31 + d.Hits * 1000 + d.Max;
            }
        }

        return hash;
    }

    private static void Tick()
    {
        foreach (var ns in NetState.Instances)
        {
            if (ns.Mobile is not PlayerMobile pm || !pm.Alive)
            {
                continue;
            }

            Warn(pm);

            if (_open.Contains(pm))
            {
                var now = Snapshot(pm);
                if (!_shown.TryGetValue(pm, out var was) || was != now)
                {
                    _shown[pm] = now;
                    pm.SendGump(new GearStatusGump(pm));
                }
            }
        }

        if (_warned.Count > 2000)
        {
            _warned.Clear();
        }
    }

    // One warning when a worn piece drops below 25%, another below 10%; resets once it's repaired.
    private static void Warn(PlayerMobile pm)
    {
        foreach (var slot in Slots)
        {
            var item = pm.FindItemOnLayer(slot.Layer);
            if (item == null || Durability(item) is not { Max: > 0 } d)
            {
                continue;
            }

            var pct = d.Hits * 100 / d.Max;
            var level = pct < 10 ? 2 : pct < 25 ? 1 : 0;
            _warned.TryGetValue(item, out var warned);
            if (level > warned)
            {
                var name = item.Name ?? slot.Label.ToLower();
                pm.SendMessage(level == 2 ? 0x22 : 0x35,
                    $"Your {name} is {(level == 2 ? "nearly broken" : "badly worn")} ({d.Hits}/{d.Max}). Type [gear to see all your gear.");
            }

            if (level != warned)
            {
                _warned[item] = level;
            }
        }
    }

    [OnEvent(nameof(PlayerMobile.PlayerLoginEvent))]
    public static void OnLogin(PlayerMobile pm) => Closed(pm);
}

public class GearStatusGump : DynamicGump
{
    private const int Width = 300;
    private const int FrameHeight = 194; // the game frame's bottom bar, inside its padding
    private readonly PlayerMobile _pm;

    public override bool Singleton => true;

    public GearStatusGump(PlayerMobile pm) : base(560, 300) => _pm = pm;

    protected override void BuildLayout(ref DynamicGumpBuilder b)
    {
        var rows = new List<(string Label, (int Hits, int Max) D)>();
        foreach (var (layer, label) in GearStatus.Slots)
        {
            if (_pm.FindItemOnLayer(layer) is { } item && GearStatus.Durability(item) is { Max: > 0 } d)
            {
                rows.Add((label, d));
            }
        }

        var mend = CraftingProfession.Level(_pm) >= 6;

        // Sized to the game frame's bottom bar: full height; one column, or two when there are many pieces.
        const int height = FrameHeight;
        var cols = rows.Count > 6 ? 2 : 1;
        var perCol = Math.Max(1, (rows.Count + cols - 1) / cols);
        var room = height - 34 - (mend ? 28 : 8);
        var row = Math.Clamp(room / perCol, 14, 22);
        var colW = (Width - 20) / cols;

        b.AddPage();
        b.AddBackground(0, 0, Width, height, 9270);
        b.AddAlphaRegion(6, 6, Width - 12, height - 12);
        b.AddHtml(12, 9, 150, 18, "<BASEFONT COLOR=#FFD700>Gear</BASEFONT>");

        if (rows.Count == 0)
        {
            b.AddHtml(12, 30, Width - 24, 18, "<BASEFONT COLOR=#888888>Nothing worn wears down.</BASEFONT>");
        }

        for (var i = 0; i < rows.Count; i++)
        {
            var (label, d) = rows[i];
            var x = 10 + i / perCol * colW;
            var y = 30 + i % perCol * row;
            var pct = Math.Clamp(d.Hits * 100 / d.Max, 0, 100);
            var color = pct < 10 ? "#FF4444" : pct < 25 ? "#FF9933" : pct < 60 ? "#FFE066" : "#66FF66";
            var labelW = colW * 30 / 100;
            var barW = colW * 34 / 100;
            b.AddHtml(x, y, labelW, 18, $"<BASEFONT COLOR=#BBBBBB>{label}</BASEFONT>");
            b.AddImageTiled(x + labelW, y + 5, barW, 7, 0x805);
            b.AddImageTiled(x + labelW, y + 5, Math.Max(1, pct * barW / 100), 7, pct < 25 ? 0x808 : 0x806);
            b.AddHtml(x + labelW + barW + 4, y, colW - labelW - barW - 6, 18, $"<BASEFONT COLOR={color}>{d.Hits}/{d.Max}</BASEFONT>");
        }

        if (mend)
        {
            b.AddButton(12, height - 26, 0x15E1, 0x15E5, 1);
            b.AddHtml(30, height - 28, 120, 18, "<BASEFONT COLOR=#FFFFFF>Mend gear</BASEFONT>");
        }
    }

    public override void OnResponse(NetState state, in RelayInfo info)
    {
        if (info.ButtonID == 0)
        {
            GearStatus.Closed(_pm);
            return;
        }

        if (info.ButtonID == 1)
        {
            CraftingProfession.MendGear(_pm);
        }

        GearStatus.Open(_pm);
    }
}
