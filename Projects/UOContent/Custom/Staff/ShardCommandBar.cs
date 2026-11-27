using ModernUO.CodeGeneratedEvents;
using Server.Gumps;
using Server.Mobiles;
using Server.Network;

namespace Server.Custom.Staff;

/// <summary>
/// Shard custom: an on-screen bar of one-click command buttons. Everyone sees the player
/// commands; characters with staff access also see the staff commands. It stays on screen
/// after each click. Toggle it with [cmdbar. Shown automatically at login unless
/// shard.commandBar.showOnLogin is false.
/// </summary>
public class ShardCommandBar : DynamicGump
{
    private record Cmd(string Label, string Command, AccessLevel Level);

    private static readonly Cmd[] _commands =
    {
        new("Achievements", "Achievements", AccessLevel.Player),
        new("Boosts", "Boosts", AccessLevel.Player),
        new("Murder penalty", "StatLoss", AccessLevel.Player),
        new("Pet level", "PetLevel", AccessLevel.Player),
        new("Invasion status", "Invasions", AccessLevel.Player),
        new("Dungeon adventure", "RDA", AccessLevel.Player),
        new("Choose title", "Title", AccessLevel.Player),
        new("Send mail", "Mail", AccessLevel.Player),
        new("Help", "Help", AccessLevel.Player),

        new("Go (travel menu)", "Go", AccessLevel.Counselor),
        new("Where am I", "Where", AccessLevel.Counselor),
        new("Teleport (click)", "Tele", AccessLevel.GameMaster),
        new("Hide", "Hide", AccessLevel.GameMaster),
        new("Unhide", "Unhide", AccessLevel.GameMaster),
        new("Props (inspect)", "Props", AccessLevel.Counselor),
        new("Add (menu)", "Add", AccessLevel.GameMaster),
        new("Delete (click)", "Delete", AccessLevel.GameMaster),
        new("Kill (click)", "Kill", AccessLevel.GameMaster),
        new("Resurrect (click)", "Resurrect", AccessLevel.GameMaster),
        new("Start invasion", "Invasion start", AccessLevel.GameMaster),
        new("Stop invasion", "Invasion stop", AccessLevel.GameMaster),
        new("Save world", "Save", AccessLevel.Administrator),
        new("Admin menu", "Admin", AccessLevel.Administrator)
    };

    private const int RowHeight = 20;
    private const int ShardButton = 1000;

    private readonly PlayerMobile _pm;

    public override bool Singleton => true;

    public ShardCommandBar(PlayerMobile pm) : base(10, 150) => _pm = pm;

    public static bool ShowOnLogin { get; private set; }

    public static void Configure()
    {
        ShowOnLogin = ServerConfiguration.GetOrUpdateSetting("shard.commandBar.showOnLogin", true);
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

    protected override void BuildLayout(ref DynamicGumpBuilder builder)
    {
        var owner = ShardControlPanel.IsShardOwner(_pm);
        var rows = owner ? 1 : 0;
        foreach (var c in _commands)
        {
            if (_pm.AccessLevel >= c.Level)
            {
                rows++;
            }
        }

        var height = 40 + rows * RowHeight + 10;

        builder.AddPage();
        builder.AddBackground(0, 0, 170, height, 9270);
        builder.AddAlphaRegion(8, 8, 154, height - 16);
        builder.AddHtml(10, 12, 150, 18, "<BASEFONT COLOR=#FFD700><CENTER>Commands</CENTER></BASEFONT>");

        var y = 36;
        if (owner)
        {
            builder.AddButton(14, y, 2117, 2118, ShardButton);
            builder.AddHtml(34, y - 2, 130, 18, "<BASEFONT COLOR=#FF9933>Shard panel</BASEFONT>");
            y += RowHeight;
        }

        for (var i = 0; i < _commands.Length; i++)
        {
            var c = _commands[i];
            if (_pm.AccessLevel < c.Level)
            {
                continue;
            }

            var color = c.Level == AccessLevel.Player ? "#FFFFFF" : "#88CCFF";

            builder.AddButton(14, y, 2117, 2118, i + 1);
            builder.AddHtml(34, y - 2, 130, 18, $"<BASEFONT COLOR={color}>{c.Label}</BASEFONT>");
            y += RowHeight;
        }
    }

    public override void OnResponse(NetState state, in RelayInfo info)
    {
        if (info.ButtonID == 0)
        {
            return; // closed: reopen with [cmdbar
        }

        if (info.ButtonID == ShardButton)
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
