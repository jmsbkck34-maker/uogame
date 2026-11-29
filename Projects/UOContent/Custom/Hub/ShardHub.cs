using System;
using System.Collections.Generic;
using ModernUO.CodeGeneratedEvents;
using Server.Custom.Classes;
using Server.Custom.Prologue;
using Server.Custom.Talismans;
using Server.Gumps;
using Server.Mobiles;
using Server.Network;

namespace Server.Custom.Hub;

/// <summary>
/// Shard custom: the Shard Hub, one bar for everything the shard adds. Buttons open the guide, your journey
/// (story, Virtues, Class Trials), companion, skills, gear, assist, scripts, shop, events and the full command list.
/// It opens at login, folds down to a small tab, and the client remembers where you drag it. [hub toggles it.
/// </summary>
public static class ShardHub
{
    public record Entry(string Label, string Command, string Tip);

    public static readonly Entry[] Entries =
    {
        new("Guide", "Guide", "The shard guide: every feature explained"),
        new("Journey", null, "Your story, Virtues and Class Trials"),
        new("Companion", "CompanionBar", "Your companions' nameplates: summon and give orders"),
        new("Hero", "Hero", "Your hero companion"),
        new("Skills", "MySkills", "Your skills"),
        new("Gear", "Gear", "Gear condition"),
        new("Assist", "Assist", "The built-in assistant"),
        new("Scripts", "Scripts", "Your scripts and macros"),
        new("Shop", "Shop", "The Shard Shop"),
        new("Events", null, "Rifts, invasions and the dungeon adventure"),
        new("Commands", "CmdBar", "Every command, in one place")
    };

    private static readonly HashSet<PlayerMobile> _folded = new();
    private static readonly HashSet<PlayerMobile> _hidden = new();

    public static void Configure()
    {
        CommandSystem.Register("Hub", AccessLevel.Player, e =>
        {
            if (e.Mobile is not PlayerMobile pm)
            {
                return;
            }

            if (_hidden.Remove(pm) || !pm.HasGump<ShardHubGump>())
            {
                Open(pm);
            }
            else
            {
                _hidden.Add(pm);
                pm.CloseGump<ShardHubGump>();
                pm.SendMessage("Shard Hub hidden. Type [hub to bring it back.");
            }
        });
        CommandSystem.Register("Journey", AccessLevel.Player, e =>
        {
            if (e.Mobile is PlayerMobile pm)
            {
                pm.SendGump(new JourneyGump(pm));
            }
        });
    }

    [OnEvent(nameof(PlayerMobile.PlayerLoginEvent))]
    public static void OnLogin(PlayerMobile pm) => Timer.DelayCall(TimeSpan.FromSeconds(2), () =>
    {
        if (!_hidden.Contains(pm))
        {
            Open(pm);
        }
    });

    public static bool IsFolded(PlayerMobile pm) => _folded.Contains(pm);

    public static void Open(PlayerMobile pm)
    {
        if (pm.NetState != null)
        {
            pm.SendGump(new ShardHubGump(pm));
        }
    }

    public static void ToggleFold(PlayerMobile pm)
    {
        if (!_folded.Remove(pm))
        {
            _folded.Add(pm);
        }

        Open(pm);
    }

    public static void Run(PlayerMobile pm, int index)
    {
        var e = Entries[index];
        switch (e.Label)
        {
            case "Journey":
                pm.SendGump(new JourneyGump(pm));
                break;
            case "Events":
                CommandSystem.Handle(pm, $"{CommandSystem.Prefix}rifts");
                CommandSystem.Handle(pm, $"{CommandSystem.Prefix}invasions");
                CommandSystem.Handle(pm, $"{CommandSystem.Prefix}rda");
                break;
            default:
                CommandSystem.Handle(pm, $"{CommandSystem.Prefix}{e.Command}");
                break;
        }
    }
}

public class ShardHubGump : DynamicGump
{
    private const int Cell = 72;
    private readonly PlayerMobile _pm;

    public override bool Singleton => true;

    public ShardHubGump(PlayerMobile pm) : base(200, 4)
    {
        _pm = pm;
    }

    protected override void BuildLayout(ref DynamicGumpBuilder b)
    {
        b.SetNoClose(); // right-click won't lose it; use the fold button or [hub
        b.AddPage();
        if (ShardHub.IsFolded(_pm))
        {
            b.AddBackground(0, 0, 84, 34, 9270);
            b.AddButton(10, 8, 0xFA5, 0xFA7, 99);
            b.AddHtml(42, 9, 40, 20, "<BASEFONT COLOR=#FFD700><B>Hub</B></BASEFONT>");
            return;
        }

        var entries = ShardHub.Entries;
        var width = 40 + entries.Length * Cell;
        b.AddBackground(0, 0, width, 34, 9270);
        b.AddButton(8, 8, 0xFAE, 0xFB0, 99); // fold
        for (var i = 0; i < entries.Length; i++)
        {
            var x = 36 + i * Cell;
            b.AddButton(x, 9, 0x845, 0x846, 1 + i);
            b.AddHtml(x + 14, 7, Cell - 14, 20, $"<BASEFONT COLOR=#FFFFFF>{entries[i].Label}</BASEFONT>");
        }
    }

    public override void OnResponse(NetState state, in RelayInfo info)
    {
        var id = info.ButtonID;
        if (id == 99)
        {
            ShardHub.ToggleFold(_pm);
            return;
        }

        ShardHub.Open(_pm); // pressing a button closes a gump: put the bar back first
        if (id >= 1 && id <= ShardHub.Entries.Length)
        {
            ShardHub.Run(_pm, id - 1);
        }
    }
}

/// <summary>Journey: where you are in the story, your Virtues and your Class Trials, with links to each.</summary>
public class JourneyGump : DynamicGump
{
    private readonly PlayerMobile _pm;

    public override bool Singleton => true;

    public JourneyGump(PlayerMobile pm) : base(150, 80) => _pm = pm;

    protected override void BuildLayout(ref DynamicGumpBuilder b)
    {
        const int width = 460;
        const int height = 330;
        b.AddPage();
        b.AddBackground(0, 0, width, height, 9270);
        b.AddAlphaRegion(8, 8, width - 16, height - 16);
        b.AddHtml(15, 12, width - 30, 20, "<BASEFONT COLOR=#FFD700><B>Your Journey</B></BASEFONT>");

        // Story.
        string story;
        if (StarterQuest.StepOf(_pm) != PrologueStep.Done)
        {
            story = $"<B>The Stranger's Echo</B> (prologue): {StarterQuest.Objective(_pm)}";
        }
        else if (StoryQuests.HasActive(_pm))
        {
            var act = StoryQuests.CurrentActIndex(_pm);
            story = $"<B>{StoryQuests.CurrentAct(_pm).Title}</B>, step {StoryQuests.StepNumber(_pm)} of {StoryQuests.StepTotal(_pm)}: " +
                    $"{StoryQuests.Objective(_pm)}<BR><BASEFONT COLOR=#AAAAAA>Class skill average " +
                    $"{ShardClasses.ClassSkillAverage(_pm):0.0} (this act needs {StoryQuests.RequiredAverage(act):0}).</BASEFONT>";
        }
        else
        {
            story = "<B>The story is complete.</B> Mondain, Minax and Exodus are ended in your shard.";
        }

        b.AddHtml(15, 38, width - 30, 20, "<BASEFONT COLOR=#66CCFF><B>Story</B></BASEFONT>");
        b.AddHtml(15, 58, width - 30, 80, $"<BASEFONT COLOR=#FFFFFF>{story}</BASEFONT>", scrollbar: true);
        b.AddButton(15, 142, 0xFA5, 0xFA7, 1);
        b.AddHtml(48, 143, 200, 20, "<BASEFONT COLOR=#FFFFFF>Show the quest tracker</BASEFONT>");

        // Virtues.
        var attained = VirtueErrands.AttainedCount(_pm);
        b.AddHtml(15, 172, width - 30, 20,
            $"<BASEFONT COLOR=#66CCFF><B>The Eight Virtues</B></BASEFONT><BASEFONT COLOR=#BBBBBB>: {attained}/{VirtueErrands.All.Length} attained" +
            $"{(attained < VirtueErrands.All.Length ? " (all eight open Act III)" : "")}</BASEFONT>");
        var virtues = new List<string>();
        for (var i = 0; i < VirtueErrands.All.Length; i++)
        {
            var e = VirtueErrands.All[i];
            virtues.Add(VirtueErrands.IsAttained(_pm, i) ? $"<BASEFONT COLOR=#FFD700>{e.Virtue}</BASEFONT>" : $"<BASEFONT COLOR=#777777>{e.Virtue}</BASEFONT>");
        }

        b.AddHtml(15, 192, width - 30, 20, string.Join(" · ", virtues));
        b.AddButton(15, 214, 0xFA5, 0xFA7, 2);
        b.AddHtml(48, 215, 200, 20, "<BASEFONT COLOR=#FFFFFF>Virtue Errands</BASEFONT>");

        // Class trials.
        var trial = ClassTrials.Current(_pm);
        var trialText = ShardClasses.GetClass(_pm) == null
            ? "Choose your class to begin your trials."
            : trial == null
                ? "All three trials are complete."
                : ClassTrials.IsOpen(_pm, trial)
                    ? $"{trial.Title}: {ClassTrials.Progress(_pm)}/{trial.Count}"
                    : $"{trial.Title} opens after Act {(trial.AfterAct == 1 ? "I" : "II")}.";
        b.AddHtml(15, 246, width - 30, 20,
            $"<BASEFONT COLOR=#66CCFF><B>Class Trials</B></BASEFONT><BASEFONT COLOR=#BBBBBB>: {ClassTrials.DoneCount(_pm)}/3 · {trialText}</BASEFONT>");
        b.AddButton(15, 268, 0xFA5, 0xFA7, 3);
        b.AddHtml(48, 269, 200, 20, "<BASEFONT COLOR=#FFFFFF>Class Trials</BASEFONT>");

        b.AddHtml(15, 300, width - 30, 20,
            "<BASEFONT COLOR=#888888>Your paperdoll's virtue pentagram opens the Virtue Errands too.</BASEFONT>");
    }

    public override void OnResponse(NetState state, in RelayInfo info)
    {
        switch (info.ButtonID)
        {
            case 1:
                CommandSystem.Handle(_pm, $"{CommandSystem.Prefix}tracker");
                break;
            case 2:
                _pm.SendGump(new VirtueErrandsGump(_pm));
                break;
            case 3:
                _pm.SendGump(new ClassTrialsGump(_pm));
                break;
        }
    }
}
