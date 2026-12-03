using System;
using System.Collections.Generic;
using ModernUO.CodeGeneratedEvents;
using Server.Gumps;
using Server.Mobiles;
using Server.Network;

namespace Server.Custom.Staff;

/// <summary>
/// Shard custom: an on-screen box of one-click command buttons, grouped by section in two columns.
/// Everyone sees the player commands; characters with staff access also see the staff commands. It stays
/// on screen after each click; the arrow in the corner shrinks it to its title. Toggle it with [cmdbar.
/// Opened from the "Commands" button on the shard bar (your nameplate); shown at login only if
/// shard.commandBar.showOnLogin is true.
/// </summary>
public class ShardCommandBar : DynamicGump
{
    private record Cmd(string Section, string Label, string Command, AccessLevel Level);

    private static readonly Cmd[] _commands =
    {
        new("Character", "My skills", "MySkills", AccessLevel.Player),
        new("Character", "Skill tracker", "SkillTracker", AccessLevel.Player),
        new("Character", "Gear condition", "Gear", AccessLevel.Player),
        new("Character", "Profession", "Profession", AccessLevel.Player),
        new("Character", "Class look", "ClassLook", AccessLevel.Player),
        new("Character", "Choose title", "Title", AccessLevel.Player),
        new("Character", "Achievements", "Achievements", AccessLevel.Player),
        new("Character", "Murder penalty", "StatLoss", AccessLevel.Player),

        new("Play", "Assist bar", "Assist", AccessLevel.Player),
        new("Play", "Bandage", "Bandage", AccessLevel.Player),
        new("Play", "My scripts", "Scripts", AccessLevel.Player),
        new("Play", "Stop script", "StopScript", AccessLevel.Player),
        new("Play", "Import script", "ImportScript", AccessLevel.Player),
        new("Play", "My companion", "Companion", AccessLevel.Player),
        new("Play", "Call companion", "CallCompanion", AccessLevel.Player),
        new("Play", "Companion bar", "CompanionBar", AccessLevel.Player),
        new("Play", "Hero companion", "Hero", AccessLevel.Player),
        new("Play", "Call hero", "CallHero", AccessLevel.Player),
        new("Adventure", "Your journey", "Journey", AccessLevel.Player),
        new("Adventure", "Virtue errands", "Errands", AccessLevel.Player),
        new("Adventure", "Class trials", "Trials", AccessLevel.Player),
        new("Play", "Organize pack", "OrganizeMe", AccessLevel.Player),
        new("Play", "Mend gear", "MendGear", AccessLevel.Player),
        new("Play", "Shop", "Shop", AccessLevel.Player),
        new("Play", "Send mail", "Mail", AccessLevel.Player),

        new("Adventure", "Quest", "Quest", AccessLevel.Player),
        new("Adventure", "Starter quest", "Prologue", AccessLevel.Player),
        new("Adventure", "Invasions", "Invasions", AccessLevel.Player),
        new("Adventure", "Rifts", "Rifts", AccessLevel.Player),
        new("Adventure", "Dungeon adventure", "RDA", AccessLevel.Player),
        new("Adventure", "Pet level", "PetLevel", AccessLevel.Player),
        new("Adventure", "Boosts", "Boosts", AccessLevel.Player),

        new("Talisman", "Talisman codex", "Talisman", AccessLevel.Player),
        new("Talisman", "Use sigil", "Sigil", AccessLevel.Player),
        new("Talisman", "Fuse sigils", "FuseSigils", AccessLevel.Player),

        new("Help", "Shard guide", "Guide", AccessLevel.Player),
        new("Help", "Help", "Help", AccessLevel.Player),
        new("Help", "Time", "Time", AccessLevel.Player),

        new("Staff", "Go (travel menu)", "Go", AccessLevel.Counselor),
        new("Staff", "Where am I", "Where", AccessLevel.Counselor),
        new("Staff", "Teleport (click)", "Tele", AccessLevel.GameMaster),
        new("Staff", "Hide", "Hide", AccessLevel.GameMaster),
        new("Staff", "Unhide", "Unhide", AccessLevel.GameMaster),
        new("Staff", "Props (inspect)", "Props", AccessLevel.Counselor),
        new("Staff", "Add (menu)", "Add", AccessLevel.GameMaster),
        new("Staff", "Delete (click)", "Delete", AccessLevel.GameMaster),
        new("Staff", "Kill (click)", "Kill", AccessLevel.GameMaster),
        new("Staff", "Resurrect (click)", "Resurrect", AccessLevel.GameMaster),
        new("Staff", "Start invasion", "Invasion start", AccessLevel.GameMaster),
        new("Staff", "Stop invasion", "Invasion stop", AccessLevel.GameMaster),
        new("Staff", "Respawn all", "global respawn", AccessLevel.GameMaster),
        new("Staff", "Save world", "Save", AccessLevel.Administrator),
        new("Staff", "Admin menu", "Admin", AccessLevel.Administrator)
    };

    // Sideways: a row of section tabs, and the chosen section's commands in a short grid below (fits the
    // bottom panel of the game frame).
    private const int RowHeight = 20;
    private const int ColumnWidth = 130;
    private const int Rows = 3;
    private const int TabWidth = 84;
    private const int ShardButton = 1000;
    private const int CollapseButton = 1001;
    private const int TabButton = 2000;

    private static readonly HashSet<PlayerMobile> _collapsed = new();
    private static readonly Dictionary<PlayerMobile, string> _tab = new();

    private readonly PlayerMobile _pm;

    public override bool Singleton => true;

    public ShardCommandBar(PlayerMobile pm) : base(10, 150) => _pm = pm;

    public static bool ShowOnLogin { get; private set; }

    public static void Configure()
    {
        ShowOnLogin = ServerConfiguration.GetOrUpdateSetting("shard.commandBar.showOnLogin", false);
    }

    public static void Initialize()
    {
        CommandSystem.Register("CmdBar", AccessLevel.Player, e =>
        {
            if (e.Mobile is not PlayerMobile pm)
            {
                return;
            }

            if (pm.HasGump<ShardCommandBar>())
            {
                pm.CloseGump<ShardCommandBar>();
            }
            else
            {
                pm.SendGump(new ShardCommandBar(pm));
            }
        });
    }

    [OnEvent(nameof(PlayerMobile.PlayerLoginEvent))]
    public static void OnLogin(PlayerMobile pm)
    {
        if (ShowOnLogin)
        {
            pm.SendGump(new ShardCommandBar(pm));
        }
    }

    private List<string> Sections()
    {
        var list = new List<string>();
        foreach (var c in _commands)
        {
            if (_pm.AccessLevel >= c.Level && !list.Contains(c.Section))
            {
                list.Add(c.Section);
            }
        }

        return list;
    }

    protected override void BuildLayout(ref DynamicGumpBuilder builder)
    {
        var collapsed = _collapsed.Contains(_pm);
        var sections = Sections();
        if (!_tab.TryGetValue(_pm, out var tab) || !sections.Contains(tab))
        {
            tab = sections.Count > 0 ? sections[0] : null;
        }

        var shown = new List<int>();
        for (var i = 0; i < _commands.Length; i++)
        {
            if (_commands[i].Section == tab && _pm.AccessLevel >= _commands[i].Level)
            {
                shown.Add(i);
            }
        }

        var owner = ShardControlPanel.IsShardOwner(_pm);
        var cols = Math.Max(1, (shown.Count + Rows - 1) / Rows);
        var tabsWidth = 100 + sections.Count * TabWidth + (owner ? 110 : 0) + 36;
        var width = Math.Max(tabsWidth, 20 + cols * ColumnWidth);
        var height = collapsed ? 36 : 40 + Rows * RowHeight + 8;

        builder.AddPage();
        builder.AddBackground(0, 0, width, height, 9270);
        builder.AddAlphaRegion(8, 8, width - 16, height - 16);
        builder.AddHtml(12, 11, 90, 18, "<BASEFONT COLOR=#FFD700><B>Commands</B></BASEFONT>");
        builder.AddButton(width - 30, 10, collapsed ? 0x15E2 : 0x15E0, collapsed ? 0x15E6 : 0x15E4, CollapseButton);

        // Tabs, left to right.
        for (var t = 0; t < sections.Count; t++)
        {
            var x = 100 + t * TabWidth;
            var on = sections[t] == tab && !collapsed;
            builder.AddButton(x, 10, on ? 0xFA7 : 0xFA5, 0xFA7, TabButton + t);
            builder.AddHtml(x + 32, 11, TabWidth - 34, 18,
                $"<BASEFONT COLOR={(on ? "#FFD700" : "#C8A24A")}>{sections[t]}</BASEFONT>");
        }

        if (owner)
        {
            var x = 100 + sections.Count * TabWidth + 6;
            builder.AddButton(x, 12, 2117, 2118, ShardButton);
            builder.AddHtml(x + 20, 10, 90, 18, "<BASEFONT COLOR=#FF9933>Shard panel</BASEFONT>");
        }

        if (collapsed)
        {
            return;
        }

        // The section's commands: three rows, as many columns as needed.
        for (var k = 0; k < shown.Count; k++)
        {
            var c = _commands[shown[k]];
            var x = 12 + k / Rows * ColumnWidth;
            var y = 40 + k % Rows * RowHeight;
            var color = c.Level == AccessLevel.Player ? "#FFFFFF" : "#88CCFF";
            builder.AddButton(x + 2, y, 2117, 2118, shown[k] + 1);
            builder.AddHtml(x + 22, y - 2, ColumnWidth - 24, 18, $"<BASEFONT COLOR={color}>{c.Label}</BASEFONT>");
        }
    }

    public override void OnResponse(NetState state, in RelayInfo info)
    {
        if (info.ButtonID == 0)
        {
            return; // closed: reopen with [cmdbar
        }

        if (info.ButtonID == CollapseButton)
        {
            if (!_collapsed.Remove(_pm))
            {
                _collapsed.Add(_pm);
            }
        }
        else if (info.ButtonID >= TabButton)
        {
            var sections = Sections();
            var t = info.ButtonID - TabButton;
            if (t < sections.Count)
            {
                _tab[_pm] = sections[t];
                _collapsed.Remove(_pm);
            }
        }
        else if (info.ButtonID == ShardButton)
        {
            if (ShardControlPanel.IsShardOwner(_pm))
            {
                _pm.SendGump(new ShardControlGump(_pm));
            }
        }
        else
        {
            var index = info.ButtonID - 1;
            if (index >= 0 && index < _commands.Length && _pm.AccessLevel >= _commands[index].Level)
            {
                CommandSystem.Handle(_pm, $"{CommandSystem.Prefix}{_commands[index].Command}");
            }
        }

        // Stay on screen.
        _pm.SendGump(new ShardCommandBar(_pm));
    }
}
