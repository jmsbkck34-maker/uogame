using System;
using System.Collections.Generic;
using Server.Gumps;
using Server.Mobiles;
using Server.Network;

namespace Server.Custom.Staff;

/// <summary>
/// Shard custom: teleport browser for the owner control panel. Lists every location in
/// Data/Locations/felucca.json (the same list as [go), grouped by category, and works in
/// Player mode as well as Owner mode.
/// </summary>
public class ShardTeleportGump : DynamicGump
{
    private const int PerPage = 14;
    private const int BtnBack = 1;
    private const int BtnPrev = 2;
    private const int BtnNext = 3;
    private const int BtnPanel = 4;
    private const int BtnCategoryBase = 100;
    private const int BtnLocationBase = 1000;

    private readonly PlayerMobile _pm;
    private readonly GoCategory _category;
    private readonly int _page;

    public override bool Singleton => true;

    public ShardTeleportGump(PlayerMobile pm, GoCategory category = null, int page = 0) : base(60, 60)
    {
        _pm = pm;
        _category = category ?? GoLocations.GetLocations(Map.Felucca)?.Root;
        _page = page;
    }

    private List<(bool IsCategory, int Index, string Name)> Entries()
    {
        var list = new List<(bool, int, string)>();
        if (_category == null)
        {
            return list;
        }

        for (var i = 0; i < (_category.Categories?.Length ?? 0); i++)
        {
            list.Add((true, i, _category.Categories[i].Name));
        }

        for (var i = 0; i < (_category.Locations?.Length ?? 0); i++)
        {
            list.Add((false, i, _category.Locations[i].Name));
        }

        return list;
    }

    private string GetPath()
    {
        var parts = new List<string>();
        for (var c = _category; c != null; c = c.Parent)
        {
            parts.Insert(0, c.Name);
        }

        return string.Join(" > ", parts);
    }

    protected override void BuildLayout(ref DynamicGumpBuilder builder)
    {
        var entries = Entries();
        var pages = Math.Max(1, (entries.Count + PerPage - 1) / PerPage);

        builder.AddPage();
        builder.AddBackground(0, 0, 360, 470, 9270);
        builder.AddAlphaRegion(10, 10, 340, 450);
        builder.AddHtml(20, 18, 320, 20, "<BASEFONT COLOR=#FFD700><CENTER><BIG>Teleport</BIG></CENTER></BASEFONT>");
        builder.AddHtml(20, 40, 320, 20, $"<BASEFONT COLOR=#AAAAAA>{GetPath()}</BASEFONT>");

        if (_category == null)
        {
            builder.AddHtml(20, 70, 320, 40, "<BASEFONT COLOR=#FF6666>No location data found (Data/Locations/felucca.json).</BASEFONT>");
            return;
        }

        var y = 66;
        for (var i = _page * PerPage; i < entries.Count && i < (_page + 1) * PerPage; i++)
        {
            var (isCategory, index, name) = entries[i];
            if (isCategory)
            {
                builder.AddButton(25, y, 4005, 4007, BtnCategoryBase + index);
                builder.AddHtml(60, y + 2, 270, 20, $"<BASEFONT COLOR=#FFD700>{name} ></BASEFONT>");
            }
            else
            {
                builder.AddButton(25, y, 4008, 4010, BtnLocationBase + index);
                builder.AddHtml(60, y + 2, 270, 20, $"<BASEFONT COLOR=#FFFFFF>{name}</BASEFONT>");
            }

            y += 26;
        }

        if (_category.Parent != null)
        {
            builder.AddButton(25, 430, 4014, 4016, BtnBack);
            builder.AddHtml(60, 432, 60, 20, "<BASEFONT COLOR=#FFFFFF>Up</BASEFONT>");
        }

        builder.AddButton(115, 430, 4011, 4013, BtnPanel);
        builder.AddHtml(150, 432, 60, 20, "<BASEFONT COLOR=#FFFFFF>Panel</BASEFONT>");

        if (_page > 0)
        {
            builder.AddButton(230, 430, 4014, 4016, BtnPrev);
        }

        builder.AddHtml(262, 432, 50, 20, $"<BASEFONT COLOR=#AAAAAA>{_page + 1}/{pages}</BASEFONT>");

        if (_page < pages - 1)
        {
            builder.AddButton(305, 430, 4005, 4007, BtnNext);
        }
    }

    public override void OnResponse(NetState state, in RelayInfo info)
    {
        if (info.ButtonID == 0 || _category == null || !ShardControlPanel.IsShardOwner(_pm))
        {
            return;
        }

        switch (info.ButtonID)
        {
            case BtnBack:
                _pm.SendGump(new ShardTeleportGump(_pm, _category.Parent));
                return;
            case BtnPrev:
                _pm.SendGump(new ShardTeleportGump(_pm, _category, Math.Max(0, _page - 1)));
                return;
            case BtnNext:
                _pm.SendGump(new ShardTeleportGump(_pm, _category, _page + 1));
                return;
            case BtnPanel:
                _pm.SendGump(new ShardControlGump(_pm));
                return;
        }

        if (info.ButtonID >= BtnLocationBase)
        {
            var index = info.ButtonID - BtnLocationBase;
            if (index < (_category.Locations?.Length ?? 0))
            {
                var loc = _category.Locations[index];
                _pm.MoveToWorld(loc.Location, Map.Felucca);
                _pm.SendMessage($"Teleported to {loc.Name}.");
            }

            _pm.SendGump(new ShardTeleportGump(_pm, _category, _page));
            return;
        }

        if (info.ButtonID >= BtnCategoryBase)
        {
            var index = info.ButtonID - BtnCategoryBase;
            if (index < (_category.Categories?.Length ?? 0))
            {
                _pm.SendGump(new ShardTeleportGump(_pm, _category.Categories[index]));
            }
        }
    }
}
