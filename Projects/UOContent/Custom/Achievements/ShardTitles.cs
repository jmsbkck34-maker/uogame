using Server.Gumps;
using Server.Mobiles;
using Server.Network;

namespace Server.Custom.Achievements;

/// <summary>
/// Shard custom: titles. [title lets a player pick any achievement they have unlocked as the
/// title shown with their name, or clear it.
/// </summary>
public static class ShardTitles
{
    public static void Initialize()
    {
        CommandSystem.Register("Title", AccessLevel.Player, e =>
        {
            if (e.Mobile is PlayerMobile pm)
            {
                pm.SendGump(new TitleGump(pm));
            }
        });
    }
}

public class TitleGump : DynamicGump
{
    private readonly PlayerMobile _pm;

    public override bool Singleton => true;

    public TitleGump(PlayerMobile pm) : base(120, 120) => _pm = pm;

    protected override void BuildLayout(ref DynamicGumpBuilder builder)
    {
        var count = 0;
        foreach (var a in ShardAchievements.All)
        {
            if (ShardAchievements.IsUnlocked(_pm, a.Id))
            {
                count++;
            }
        }

        var height = 90 + (count + 1) * 24;
        builder.AddPage();
        builder.AddBackground(0, 0, 300, height, 9270);
        builder.AddAlphaRegion(10, 10, 280, height - 20);
        builder.AddHtml(20, 18, 260, 20, "<BASEFONT COLOR=#FFD700><CENTER><BIG>Choose a Title</BIG></CENTER></BASEFONT>");
        builder.AddHtml(20, 42, 260, 20, $"<BASEFONT COLOR=#AAAAAA>Current: {(string.IsNullOrEmpty(_pm.Title) ? "none" : _pm.Title)}</BASEFONT>");

        var y = 68;
        builder.AddButton(25, y, 4017, 4019, 1);
        builder.AddHtml(60, y + 2, 220, 20, "<BASEFONT COLOR=#FFFFFF>No title</BASEFONT>");
        y += 24;

        foreach (var a in ShardAchievements.All)
        {
            if (!ShardAchievements.IsUnlocked(_pm, a.Id))
            {
                continue;
            }

            builder.AddButton(25, y, 4005, 4007, 100 + a.Id);
            builder.AddHtml(60, y + 2, 220, 20, $"<BASEFONT COLOR=#FFFFFF>{a.Name}</BASEFONT>");
            y += 24;
        }

        if (count == 0)
        {
            builder.AddHtml(20, y + 4, 260, 20, "<BASEFONT COLOR=#AAAAAA>Unlock achievements to earn titles.</BASEFONT>");
        }
    }

    public override void OnResponse(NetState state, in RelayInfo info)
    {
        if (info.ButtonID == 1)
        {
            _pm.Title = null;
            _pm.SendMessage("Your title has been cleared.");
            return;
        }

        var id = info.ButtonID - 100;
        foreach (var a in ShardAchievements.All)
        {
            if (a.Id == id && ShardAchievements.IsUnlocked(_pm, id))
            {
                _pm.Title = $"the {a.Name}";
                _pm.SendMessage(0x3F, $"You are now known as {_pm.Name} the {a.Name}.");
                return;
            }
        }
    }
}
