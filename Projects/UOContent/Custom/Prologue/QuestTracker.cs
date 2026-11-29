using System;
using Server.Custom.Classes;
using Server.Custom.Talismans;
using Server.Gumps;
using Server.Mobiles;
using Server.Network;

namespace Server.Custom.Prologue;

/// <summary>
/// Shard custom: the quest tracker. A small on-screen panel with your current quest objective that
/// updates as you progress. "Point the way" puts the client's quest arrow on the next NPC, and the
/// arrow follows the quest to each new NPC. [tracker shows or hides the panel.
/// </summary>
public static class QuestTracker
{
    private const string HiddenFlag = "tracker:hidden";

    public static void Configure()
    {
        CommandSystem.Register("Tracker", AccessLevel.Player, e =>
        {
            if (e.Mobile is not PlayerMobile pm)
            {
                return;
            }

            if (ShardData.HasFlag(pm, HiddenFlag))
            {
                ShardData.TakeFlagsWithPrefix(pm, HiddenFlag);
                Refresh(pm);
            }
            else
            {
                Hide(pm);
                pm.SendMessage("Quest tracker hidden. Type [tracker to show it again.");
            }
        });
    }

    public static void Hide(PlayerMobile pm)
    {
        ShardData.SetFlag(pm, HiddenFlag);
        pm.CloseGump<QuestTrackerGump>();
    }

    /// <summary>Redraws the tracker (and moves the arrow) after any quest change.</summary>
    public static void Refresh(PlayerMobile pm)
    {
        if (pm.NetState == null)
        {
            return;
        }

        var done = StarterQuest.StepOf(pm) == PrologueStep.Done && !StoryQuests.HasActive(pm);
        var target = done ? null : Target(pm);

        // A tracker arrow already showing follows the quest to its next NPC.
        if (pm.QuestArrow is TrackerArrow arrow && arrow.Target != target)
        {
            pm.QuestArrow = target == null ? null : new TrackerArrow(pm, target);
        }

        if (done || ShardData.HasFlag(pm, HiddenFlag) || !StarterQuest.Enabled)
        {
            pm.CloseGump<QuestTrackerGump>();
            return;
        }

        pm.SendGump(new QuestTrackerGump(pm));
    }

    public static void Point(PlayerMobile pm)
    {
        var target = Target(pm);
        if (target == null)
        {
            pm.SendMessage("This objective isn't at one place. Head out into the wilds.");
            return;
        }

        pm.QuestArrow = new TrackerArrow(pm, target);
        var via = target is KaelinScholar && !KaelinSanctum.IsInside(pm) ? " (through the red gate by the West Britain Bank)" : "";
        pm.SendMessage(0x8A5, $"The arrow points to {target.Name}{via}. Right-click the arrow to clear it.");
    }

    /// <summary>Who the current objective sends you to, or null when it's out in the wilds.</summary>
    public static Mobile Target(PlayerMobile pm)
    {
        if (StarterQuest.StepOf(pm) == PrologueStep.Done)
        {
            if (StoryQuests.OnHunt(pm))
            {
                return StoryFoe.Nearest(pm); // dungeon hunt: point at the quarry once it has appeared
            }

            return StoryQuests.HasActive(pm) && StoryQuests.NeedsKaelin(pm) ? Find<KaelinScholar>(pm, _ => true) : null;
        }

        switch (StarterQuest.StepOf(pm))
        {
            case PrologueStep.Arrive:
                return Find<KaelinScholar>(pm, _ => true);
            case PrologueStep.Letter:
                return Find<GuildArtisan>(pm, _ => true);
            case PrologueStep.Mentors:
                return Find<ClassMentor>(pm, m => ShardClasses.IsSelectable(m.Kind) && !StarterQuest.MentorVisited(pm, m.Kind));
            case PrologueStep.Trial:
                return pm.Backpack?.FindItemByType<MondainsGemShard>() == null ? Find<KaelinScholar>(pm, _ => true) : null;
            case PrologueStep.Choose:
                // The shrine stands beside Kaelin, so she marks the way either way.
                return Find<KaelinScholar>(pm, _ => true);
            default:
                return null;
        }
    }

    /// <summary>The nearest NPC of a type on Felucca that matches.</summary>
    private static Mobile Find<T>(PlayerMobile pm, Predicate<T> match) where T : Mobile
    {
        Mobile best = null;
        var bestDist = double.MaxValue;
        foreach (var m in World.Mobiles.Values)
        {
            if (m is T t && !m.Deleted && m.Map == Map.Felucca && match(t))
            {
                var d = m.GetDistanceToSqrt(pm);
                if (d < bestDist)
                {
                    best = m;
                    bestDist = d;
                }
            }
        }

        return best;
    }

    /// <summary>Where the arrow should point: Kaelin is in the Sanctum, so from outside it points at the gate.</summary>
    /// <summary>
    /// Keeps a tracker arrow on a moving target (the dungeon quarry). With start, shows the arrow even if
    /// there wasn't one (right-clicking it still clears it until the next quarry appears).
    /// </summary>
    public static void Follow(PlayerMobile pm, bool start = false)
    {
        var target = Target(pm);
        if (target == null)
        {
            return;
        }

        if (pm.QuestArrow is TrackerArrow arrow && arrow.Running && arrow.Target == target)
        {
            var spot = ArrowSpot(pm, target);
            arrow.Update(spot.X, spot.Y);
        }
        else if (start || pm.QuestArrow is TrackerArrow { Running: true })
        {
            pm.QuestArrow = new TrackerArrow(pm, target);
        }

        if (start)
        {
            Refresh(pm);
        }
    }

    private static Point3D ArrowSpot(PlayerMobile pm, Mobile t) =>
        t is KaelinScholar && !KaelinSanctum.IsInside(pm) ? KaelinSanctum.BankGateSpot : t.Location;

    private class TrackerArrow : QuestArrow
    {
        public TrackerArrow(PlayerMobile m, Mobile t) : base(m, t, ArrowSpot(m, t).X, ArrowSpot(m, t).Y)
        {
        }

        public override void OnClick(bool rightClick)
        {
            if (rightClick)
            {
                Stop();
            }
        }
    }
}

public class QuestTrackerGump : DynamicGump
{
    private readonly PlayerMobile _pm;

    public override bool Singleton => true;

    public QuestTrackerGump(PlayerMobile pm) : base(15, 130)
    {
        _pm = pm;
    }

    private static int StepNumber(PrologueStep step) => Math.Min((int)step + 1, 6);

    protected override void BuildLayout(ref DynamicGumpBuilder builder)
    {
        var step = StarterQuest.StepOf(_pm);
        var hasTarget = QuestTracker.Target(_pm) != null;
        var story = step == PrologueStep.Done && StoryQuests.HasActive(_pm);
        var title = story ? StoryQuests.CurrentAct(_pm).Title : "The Stranger's Echo";
        var progress = story
            ? $"Step {StoryQuests.StepNumber(_pm)} of {StoryQuests.StepTotal(_pm)}"
            : $"Step {StepNumber(step)} of 6";
        var objective = story ? StoryQuests.Objective(_pm) : StarterQuest.Objective(_pm);

        builder.AddPage();
        builder.AddBackground(0, 0, 270, 150, 9270);
        builder.AddAlphaRegion(8, 8, 254, 134);
        builder.AddHtml(16, 14, 240, 20, $"<BASEFONT COLOR=#FFD700><B>{title}</B></BASEFONT>");
        builder.AddHtml(16, 32, 240, 18, $"<BASEFONT COLOR=#AAAAAA>{progress}</BASEFONT>");
        builder.AddHtml(16, 52, 240, 60, $"<BASEFONT COLOR=#FFFFFF>{objective}</BASEFONT>");

        if (hasTarget)
        {
            builder.AddButton(14, 118, 4005, 4007, 1);
            builder.AddHtml(48, 120, 110, 18, "<BASEFONT COLOR=#00FF00>Point the way</BASEFONT>");
        }

        builder.AddButton(178, 118, 4017, 4019, 2);
        builder.AddHtml(212, 120, 50, 18, "<BASEFONT COLOR=#AAAAAA>Hide</BASEFONT>");
    }

    public override void OnResponse(NetState state, in RelayInfo info)
    {
        switch (info.ButtonID)
        {
            case 1:
                QuestTracker.Point(_pm);
                _pm.SendGump(new QuestTrackerGump(_pm));
                break;
            case 2:
                QuestTracker.Hide(_pm);
                _pm.SendMessage("Quest tracker hidden. Type [tracker to show it again.");
                break;
        }
    }
}
