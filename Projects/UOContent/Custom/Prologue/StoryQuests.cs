using System;
using System.Collections.Generic;
using ModernUO.CodeGeneratedEvents;
using ModernUO.Serialization;
using Server.Custom.Classes;
using Server.Custom.Talismans;
using Server.Gumps;
using Server.Items;
using Server.Mobiles;
using Server.Network;
using Server.Regions;

namespace Server.Custom.Prologue;

/// <summary>
/// Shard custom: the main story after the prologue, told by Kaelin in three acts:
///   Act I   "Mondain's Remnant"            (Covetous, Shame)
///   Act II  "Minax and the Time Doors"     (Deceit, Destard, Hythloth)
///   Act III "Exodus"                       (Fire, Ice)
/// Each act: Kaelin's briefing, an ambush step in the wilds, two dungeon hunts, a boss called with a key
/// item inside a dungeon, and a return to Kaelin for the reward. Quest enemies spawn for the player who
/// needs them (personal, despawn after 15 minutes, gone on a restart); anyone who helps kill one gets the
/// credit too. Settings: shard.story.enabled, shard.story.ambushChancePercent (35).
/// </summary>
public enum StoryStepKind
{
    Briefing,   // talk to Kaelin to start the act
    Ambush,     // kill creatures in the wilds; quest enemies ambush you
    DungeonHunt, // enter a dungeon; quest enemies appear near you
    DungeonBoss, // Kaelin gives a key; use it inside a dungeon to call the boss
    Return,     // back to Kaelin for the reward
    TimeDoors   // Act II: time doors open near you in the wilds; beat back what comes through, then seal the door
}

public enum FoeProfile
{
    Cultist, CultCaptain, GemElemental, Herald,
    TimeLost, DoorKeeper, TimeDrake, EchoOfMinax,
    Construct, Overseer, PowerCore, Exodus
}

public record StoryStep(
    StoryStepKind Kind, string Objective, string Kaelin, int Count = 1, string Region = null,
    FoeProfile Foe = FoeProfile.Cultist, int Batch = 1, string KeyName = null, StoryPieceDef[] Pieces = null
);

/// <summary>A piece of a boss key: dropped by creatures in Region; Need of them; ItemId/Hue for its look.</summary>
public record StoryPieceDef(string Name, string Plural, string Region, int Need, int ItemId, int Hue);

public record StoryAct(string Title, StoryStep[] Steps, int RewardGold, SigilQuality RewardSigil, string Epilogue);

public class StoryQuests : GenericPersistence
{
    // ------------------------------------------------------------------ the story

    public static readonly StoryAct[] Acts =
    {
        new("Act I: Mondain's Remnant", new StoryStep[]
        {
            new(StoryStepKind.Briefing, "Speak with Kaelin in his Sanctum.",
                "The chieftain was a warning. Mondain's old followers call themselves the Cult of the Ruby. Mondain made his " +
                "Gem from a great ruby, and when the Gem shattered, slivers of that ruby fell into every shard. The cult " +
                "gathers them. With enough, they believe they can call Mondain back through the shards.<BR><BR>" +
                "Cultists have been seen on the roads, and they hunt anyone carrying a sliver of the Gem. That means you. " +
                "Let them find you, and take their fragments."),
            new(StoryStepKind.Ambush, "Take ruby fragments from the cultists who ambush you in the wilds ({0}/{1}).",
                "Hunt in the wilds, away from town. The cultists will come to you. Bring me five fragments.",
                Count: 5, Foe: FoeProfile.Cultist),
            new(StoryStepKind.DungeonHunt, "Go to Covetous and slay Varrek, captain of the cult.",
                "Five fragments, all cut the same way. These came from one workshop. The cult has a captain, Varrek, who " +
                "keeps his band in Covetous. Go there. He'll come for you once you're inside.",
                Region: "Covetous", Foe: FoeProfile.CultCaptain),
            new(StoryStepKind.DungeonHunt, "In Shame, destroy the gem-bound elementals guarding the ritual ({0}/{1}).",
                "Varrek's orders name a place: Shame. The cult has bound elementals there with ruby slivers to guard a " +
                "ritual. Break the guard first.",
                Count: 3, Region: "Shame", Foe: FoeProfile.GemElemental),
            new(StoryStepKind.DungeonBoss, "In Shame, use the Stranger's Ward to break the ritual and face the Herald of Mondain.",
                "The guard is broken, and the ritual is nearly complete. The Stranger once broke a ritual like this with a " +
                "ward cut from the Gem itself. The creatures of Shame have been feeding on ruby slivers: kill them and take " +
                "the shards from their remains. Four will do. Fit them together into a ward and use it inside Shame. It will " +
                "drag the ritual's master into the open.",
                Region: "Shame", Foe: FoeProfile.Herald, KeyName: "the Stranger's Ward",
                Pieces: new StoryPieceDef[] { new("a ruby ward shard", "ruby ward shards", "Shame", 4, 0x0F13, 0x21) }),
            new(StoryStepKind.Return, "Return to Kaelin.",
                "The Herald is gone, and the ritual with it. Mondain stays dead, in this shard at least.")
        }, 15000, SigilQuality.Bright,
            "Something else stirred while you fought. Doors are opening in the air, doors to other times. Only one person " +
            "ever walked through time like that: Minax, Mondain's apprentice. When you're ready, come back to me."),

        new("Act II: Minax and the Time Doors", new StoryStep[]
        {
            new(StoryStepKind.Briefing, "Speak with Kaelin in his Sanctum.",
                "Minax learned her master's arts and made them her own. When the Stranger defeated her, her fortress, " +
                "Shadowguard, fell out of time entirely. Now its doors are opening into our shard, and soldiers from " +
                "other ages are stepping through, lost and furious. Stop them before the doors open wide."),
            new(StoryStepKind.TimeDoors,
                "Close the time doors that open near you in the wilds ({0}/{1}): beat back what comes through, then double-click the door to seal it.",
                "The soldiers aren't the real danger. The doors are. They open wherever the sliver you carry goes, out in " +
                "the wilds, and every moment one stays open more soldiers come through. Fight off what comes out, then " +
                "push the door shut with your own hands. Close three, and we'll learn who keeps them.",
                Count: 3, Foe: FoeProfile.TimeLost),
            new(StoryStepKind.DungeonHunt, "Go to Deceit and slay the Keeper of the Time Door.",
                "Each soldier wore the same brand: a door within a door. Something keeps these doors, and it hides in " +
                "Deceit. Find it.",
                Region: "Deceit", Foe: FoeProfile.DoorKeeper),
            new(StoryStepKind.DungeonHunt, "In Destard, slay the time-twisted drakes ({0}/{1}).",
                "With the Keeper gone, the doors are wild. Drakes from some other age have come through in Destard, " +
                "twisted by the passage. Put them down.",
                Count: 3, Region: "Destard", Foe: FoeProfile.TimeDrake),
            new(StoryStepKind.DungeonBoss, "In Hythloth, use the Chrono Key to open Minax's door and face the Echo of Minax.",
                "One door is still open, deep in Hythloth. Minax herself is lost, but an echo of her holds that door. Only a " +
                "Chrono Key opens it, and when the Keeper died his key broke in three. The bow fell in Deceit, the blade in " +
                "Destard, the teeth in Hythloth, and the creatures there carry them off. Find all three, put the key back " +
                "together, and use it inside Hythloth.",
                Region: "Hythloth", Foe: FoeProfile.EchoOfMinax, KeyName: "a Chrono Key",
                Pieces: new StoryPieceDef[]
                {
                    new("the bow of the Chrono Key", "bow of the Chrono Key", "Deceit", 1, 0x100E, 0x4F2),
                    new("the blade of the Chrono Key", "blade of the Chrono Key", "Destard", 1, 0x1012, 0x4F2),
                    new("the teeth of the Chrono Key", "teeth of the Chrono Key", "Hythloth", 1, 0x1013, 0x4F2)
                }),
            new(StoryStepKind.Return, "Return to Kaelin.",
                "The last door is shut. Minax's echo is gone.")
        }, 25000, SigilQuality.Radiant,
            "Before it faded, the echo laughed and spoke a name: Exodus. Mondain and Minax had a child, part spell, part " +
            "machine. It's waking on the Isle of Fire. This is the last of them. Come back when you're ready."),

        new("Act III: Exodus", new StoryStep[]
        {
            new(StoryStepKind.Briefing, "Speak with Kaelin in his Sanctum.",
                "Exodus was never born. It was built, from Mondain's magic and Minax's hatred, and it thinks like a " +
                "machine. Its constructs are already walking our roads. Destroy them, and we'll follow them home."),
            new(StoryStepKind.Ambush, "Destroy the Exodus constructs that hunt you in the wilds ({0}/{1}).",
                "The constructs track the Gem's slivers too. Hunt in the wilds and they'll come.",
                Count: 6, Foe: FoeProfile.Construct),
            new(StoryStepKind.DungeonHunt, "Go to the Fire dungeon and destroy the Exodus Overseer.",
                "The constructs' cores all hum toward the Fire dungeon. Something there directs them, an Overseer. " +
                "Break it.",
                Region: "Fire", Foe: FoeProfile.Overseer),
            new(StoryStepKind.DungeonHunt, "In the Ice dungeon, shatter Exodus's power cores ({0}/{1}).",
                "The Overseer drew its power from cores buried in ice, where they can't overheat. Shatter them, and " +
                "Exodus will have to come out itself.",
                Count: 3, Region: "Ice", Foe: FoeProfile.PowerCore),
            new(StoryStepKind.DungeonBoss, "In the Fire dungeon, use the Stranger's Lens to draw out Exodus.",
                "Exodus hides from every eye but one: the Stranger's Lens. It was broken long ago. Its glass lies frozen in " +
                "the Ice dungeon, and its brass frame was carried into the Fire dungeon by what lives there. Bring two pieces " +
                "of the glass and the frame, fit them together, and use the lens inside the Fire dungeon. Bring friends if " +
                "you can.",
                Region: "Fire", Foe: FoeProfile.Exodus, KeyName: "the Stranger's Lens",
                Pieces: new StoryPieceDef[]
                {
                    new("a shard of lens glass", "shards of lens glass", "Ice", 2, 0x0F21, 0x480),
                    new("the brass lens frame", "brass lens frame", "Fire", 1, 0x1053, 0x8A5)
                }),
            new(StoryStepKind.Return, "Return to Kaelin.",
                "Exodus is broken. Mondain, Minax, Exodus: all three, ended in your shard.")
        }, 50000, SigilQuality.Radiant,
            "Your shard is free of them, Shardwalker. The Gem's slivers are quiet. There are other shards, though, and " +
            "other stories. Rest a while. I'll call if I need you.")
    };

    // ------------------------------------------------------------------ state

    private class State
    {
        public int Act;
        public int Step;
        public int Count;
    }

    private static readonly Dictionary<PlayerMobile, State> _states = new();

    // Character travel (Custom/Travel/CharacterTravel.cs).
    internal static void RegisterTravelStory() => Server.Custom.Travel.CharacterTravel.Register("story",
        pm => Server.Custom.Travel.CharacterTravel.Out(_states, pm), (pm, n) => Server.Custom.Travel.CharacterTravel.In(_states, pm, n));
    private static readonly Dictionary<PlayerMobile, DateTime> _nextSpawn = new();
    private static StoryQuests _persistence;

    public StoryQuests() : base("StoryQuests", 10)
    {
    }

    public static bool Enabled => ServerConfiguration.GetSetting("shard.story.enabled", true);

    /// <summary>Class skill average needed to start each act and to call its boss (shard.story.actNSkillAverage).</summary>
    public static double RequiredAverage(int act) =>
        ServerConfiguration.GetSetting($"shard.story.act{act + 1}SkillAverage", act switch { 0 => 50.0, 1 => 75.0, _ => 85.0 });

    private static bool MeetsSkill(PlayerMobile pm, int act, out string why)
    {
        var need = RequiredAverage(act);
        var have = ShardClasses.ClassSkillAverage(pm);
        why = $"{Acts[act].Title} needs your class skills to average {need:0} (yours: {have:0.0}). " +
              $"Your class skills: {string.Join(", ", ShardClasses.ClassSkills(pm).ConvertAll(ShardClasses.SkillLabel))}.";
        return have >= need || pm.AccessLevel > AccessLevel.Player;
    }
    private static int AmbushChance => ServerConfiguration.GetSetting("shard.story.ambushChancePercent", 35);

    public static void Configure()
    {
        _persistence = new StoryQuests();

        CommandSystem.Register("Quest", AccessLevel.Player, e =>
        {
            if (e.Mobile is PlayerMobile pm)
            {
                pm.SendMessage(0x8A5, StarterQuest.StepOf(pm) != PrologueStep.Done
                    ? $"The Stranger's Echo: {StarterQuest.Objective(pm)}"
                    : HasActive(pm)
                        ? $"{CurrentAct(pm).Title}: {Objective(pm)} (Class skill average {ShardClasses.ClassSkillAverage(pm):0.0}, " +
                          $"this act needs {RequiredAverage(Get(pm).Act):0}.)"
                        : "You've finished every story quest. Well done, Shardwalker.");
            }
        });

        CommandSystem.Register("SetStory", AccessLevel.GameMaster, e =>
        {
            if (e.Length < 2)
            {
                e.Mobile.SendMessage("Usage: [SetStory <act 1-3, or 4 = all done> <step 1-6>, then target a player.");
                return;
            }

            var act = Math.Clamp(e.GetInt32(0), 1, Acts.Length + 1) - 1;
            var step = Math.Max(0, e.GetInt32(1) - 1);
            e.Mobile.SendMessage("Target the player.");
            e.Mobile.BeginTarget(-1, false, Targeting.TargetFlags.None, (from, targeted) =>
            {
                if (targeted is PlayerMobile pm)
                {
                    var s = Get(pm);
                    s.Act = act;
                    s.Step = act < Acts.Length ? Math.Min(step, Acts[act].Steps.Length - 1) : 0;
                    s.Count = 0;
                    QuestTracker.Refresh(pm);
                    from.SendMessage(0x3F, $"{pm.Name}: {(HasActive(pm) ? $"{CurrentAct(pm).Title}, step {s.Step + 1}" : "all acts done")}.");
                }
            });
        });
    }

    public static void Initialize()
    {
        Timer.StartTimer(TimeSpan.FromSeconds(4), TimeSpan.FromSeconds(4), DungeonTick);
    }

    private static State Get(PlayerMobile pm)
    {
        if (!_states.TryGetValue(pm, out var s))
        {
            _states[pm] = s = new State();
        }

        return s;
    }

    /// <summary>A story act is under way (the prologue is done and not every act is finished).</summary>
    public static bool HasActive(PlayerMobile pm) =>
        Enabled && StarterQuest.StepOf(pm) == PrologueStep.Done && Get(pm).Act < Acts.Length;

    public static StoryAct CurrentAct(PlayerMobile pm) => Acts[Get(pm).Act];

    /// <summary>The act the player is on (0-based; Acts.Length once all are done).</summary>
    public static int CurrentActIndex(PlayerMobile pm) => Get(pm).Act;

    /// <summary>Act III (Exodus) waits until all Eight Virtues are attained through the Virtue Errands.</summary>
    private static bool MeetsVirtues(PlayerMobile pm, int act, out string why)
    {
        why = null;
        if (act < 2 || VirtueErrands.AllAttained(pm) || pm.AccessLevel > AccessLevel.Player)
        {
            return true;
        }

        why = $"Virtues attained: {VirtueErrands.AttainedCount(pm)}/{VirtueErrands.All.Length}. Still to attain: " +
              $"{VirtueErrands.Missing(pm)}. Type [errands.";
        return false;
    }

    private static StoryStep CurrentStep(PlayerMobile pm, out State s)
    {
        s = Get(pm);
        return HasActive(pm) ? Acts[s.Act].Steps[s.Step] : null;
    }

    /// <summary>True while the current step is a dungeon hunt (the tracker points at the quarry).</summary>
    public static bool OnHunt(PlayerMobile pm) => CurrentStep(pm, out _)?.Kind == StoryStepKind.DungeonHunt;

    public static int StepNumber(PlayerMobile pm) => Get(pm).Step + 1;

    public static int StepTotal(PlayerMobile pm) => CurrentAct(pm).Steps.Length;

    public static string Objective(PlayerMobile pm)
    {
        var step = CurrentStep(pm, out var s);
        if (step == null)
        {
            return "Every story quest is complete.";
        }

        var text = string.Format(step.Objective, s.Count, step.Count);
        if (step.Kind == StoryStepKind.DungeonBoss && FindKey(pm) == null)
        {
            text = step.Pieces == null
                ? $"Get {step.KeyName} from Kaelin, then: " + text
                : $"Collect {PiecesText(pm, step)} from the creatures there, double-click a piece to make {step.KeyName}, then: " + text;
        }

        return text;
    }

    /// <summary>Who the tracker arrow points at: Kaelin when the next step is to talk to him.</summary>
    public static bool NeedsKaelin(PlayerMobile pm)
    {
        var step = CurrentStep(pm, out _);
        return step != null && (step.Kind is StoryStepKind.Briefing or StoryStepKind.Return ||
                                step.Kind == StoryStepKind.DungeonBoss && step.Pieces == null && FindKey(pm) == null);
    }

    private static void Advance(PlayerMobile pm)
    {
        var s = Get(pm);
        s.Step++;
        s.Count = 0;
        pm.PlaySound(0x5B6);
        if (HasActive(pm))
        {
            pm.SendMessage(0x8A5, $"{CurrentAct(pm).Title}: {Objective(pm)}");
        }

        QuestTracker.Refresh(pm);
    }

    // ------------------------------------------------------------------ Kaelin

    public static string KaelinText(PlayerMobile pm, out string button)
    {
        button = null;
        if (Pets.HeroCompanion.CanOffer(pm))
        {
            button = "Choose a companion";
            return Pets.HeroCompanion.OfferText(pm);
        }

        var step = CurrentStep(pm, out var s);
        if (step == null)
        {
            return Acts[^1].Epilogue;
        }

        switch (step.Kind)
        {
            case StoryStepKind.Briefing:
                if (!MeetsVirtues(pm, s.Act, out var virtues))
                {
                    return "Not yet. Exodus can't be faced by someone who hasn't walked the Eight Virtues. The Stranger " +
                           "attained every one of them before facing what Mondain and Minax left behind, and so must you. " +
                           "The towns of the Virtues need help: go to them, and come back to me." +
                           $"<BR><BR><I>{virtues}</I>";
                }

                if (!MeetsSkill(pm, s.Act, out var why))
                {
                    return "You must grow stronger, Shardwalker. What waits in this act would end you as you are now. " +
                           "Train, and come back to me when you're ready. The towns of the Virtues need help, and helping " +
                           $"them will make you stronger: type [errands.<BR><BR><I>{why}</I>";
                }

                button = $"Begin {Acts[s.Act].Title}";
                return step.Kaelin;
            case StoryStepKind.DungeonBoss when step.Pieces == null && FindKey(pm) == null:
                button = $"Take {step.KeyName}";
                return step.Kaelin;
            case StoryStepKind.Return:
                button = "Claim your reward";
                return step.Kaelin;
            default:
                return step.Kaelin + $"<BR><BR><I>{Objective(pm)}</I>";
        }
    }

    public static void KaelinButton(PlayerMobile pm, Mobile kaelin)
    {
        if (Pets.HeroCompanion.CanOffer(pm))
        {
            pm.SendGump(new Pets.HeroRoleGump(pm));
            return;
        }

        var step = CurrentStep(pm, out var s);
        if (step == null)
        {
            return;
        }

        switch (step.Kind)
        {
            case StoryStepKind.Briefing:
                if (!MeetsVirtues(pm, s.Act, out var virtues))
                {
                    kaelin.SayTo(pm, "Walk the Eight Virtues first, Shardwalker.");
                    pm.SendMessage(0x22, virtues);
                    return;
                }

                if (!MeetsSkill(pm, s.Act, out var why))
                {
                    kaelin.SayTo(pm, "You must grow stronger, Shardwalker. Come back when you're ready.");
                    pm.SendMessage(0x22, why);
                    return;
                }

                kaelin.SayTo(pm, "Go carefully, Shardwalker.");
                Advance(pm);
                break;
            case StoryStepKind.DungeonBoss when step.Pieces == null && FindKey(pm) == null:
                pm.AddToBackpack(new StoryKey(s.Act, s.Step, step.KeyName));
                kaelin.SayTo(pm, $"Here: {step.KeyName}. Use it inside {step.Region}.");
                QuestTracker.Refresh(pm);
                break;
            case StoryStepKind.Return:
                Reward(pm, Acts[s.Act]);
                s.Act++;
                s.Step = 0;
                s.Count = 0;
                QuestTracker.Refresh(pm);
                break;
        }
    }

    private static void Reward(PlayerMobile pm, StoryAct act)
    {
        Banker.Deposit(pm, act.RewardGold);
        pm.SendMessage(0x8A5, $"{act.Title} is complete! {act.RewardGold:N0} gold has been placed in your bank.");

        // A sigil stone for your own class.
        if (ShardClasses.GetClass(pm) is { } cls)
        {
            var options = new List<SigilKind>();
            foreach (var info in TalismanDefs.Sigils)
            {
                if (info.Talisman == cls)
                {
                    options.Add(info.Kind);
                }
            }

            if (options.Count > 0)
            {
                pm.AddToBackpack(new SigilStone(options.RandomElement(), act.RewardSigil));
                pm.SendMessage(0x8A5, $"Kaelin gives you a {TalismanDefs.QualityName(act.RewardSigil)} sigil stone for your class.");
            }
        }

        pm.SendMessage(0x8A5, act.Epilogue);
        pm.FixedParticles(0x376A, 9, 32, 5030, EffectLayer.Waist);
        pm.PlaySound(0x5B5);
    }

    // ------------------------------------------------------------------ keys and bosses

    private static StoryKey FindKey(PlayerMobile pm)
    {
        var s = Get(pm);
        if (pm.Backpack == null)
        {
            return null;
        }

        foreach (var key in pm.Backpack.FindItemsByType<StoryKey>())
        {
            if (key.Act == s.Act && key.Step == s.Step)
            {
                return key;
            }
        }

        return null;
    }

    public static void UseKey(PlayerMobile pm, StoryKey key)
    {
        var step = CurrentStep(pm, out var s);
        if (step == null || step.Kind != StoryStepKind.DungeonBoss || key.Act != s.Act || key.Step != s.Step)
        {
            pm.SendMessage("It's quiet. This isn't the time for it.");
            return;
        }

        if (!pm.Region.IsPartOf(step.Region))
        {
            pm.SendMessage(0x22, $"Nothing answers here. Use it inside {step.Region}.");
            return;
        }

        if (!MeetsSkill(pm, s.Act, out var why))
        {
            pm.SendMessage(0x22, $"{key.Name} stays cold in your hand. {why}");
            return;
        }

        if (StoryFoe.ActiveFor(pm) > 0)
        {
            pm.SendMessage(0x22, "Your foe is already here!");
            return;
        }

        Spawn(pm, step.Foe, s, 1);
        pm.SendMessage(0x22, $"{key.Name} flares, and something answers!");
    }

    // ------------------------------------------------------------------ boss key pieces

    private static int PieceCount(PlayerMobile pm, State s, int index)
    {
        var n = 0;
        if (pm.Backpack != null)
        {
            foreach (var piece in pm.Backpack.FindItemsByType<StoryPiece>())
            {
                if (piece.Act == s.Act && piece.Step == s.Step && piece.Index == index)
                {
                    n++;
                }
            }
        }

        return n;
    }

    private static string PiecesText(PlayerMobile pm, StoryStep step)
    {
        var s = Get(pm);
        var parts = new List<string>();
        for (var i = 0; i < step.Pieces.Length; i++)
        {
            var d = step.Pieces[i];
            parts.Add($"{(d.Need > 1 ? d.Plural : d.Name)} {Math.Min(PieceCount(pm, s, i), d.Need)}/{d.Need} ({d.Region})");
        }

        return string.Join(", ", parts);
    }

    /// <summary>A creature died where a boss key piece can drop: a chance for each player who still needs one there.</summary>
    private static void TryDropPiece(BaseCreature bc, PlayerMobile pm)
    {
        var step = CurrentStep(pm, out var s);
        if (step?.Kind != StoryStepKind.DungeonBoss || step.Pieces == null || FindKey(pm) != null || bc.Controlled || bc.Summoned)
        {
            return;
        }

        var region = Region.Find(bc.Location, bc.Map);
        for (var i = 0; i < step.Pieces.Length; i++)
        {
            var d = step.Pieces[i];
            if (!region.IsPartOf(d.Region) || PieceCount(pm, s, i) >= d.Need)
            {
                continue;
            }

            // Tougher creatures are likelier to carry one.
            var chance = Math.Clamp(15 + bc.Fame / 400, 15, 40);
            if (Utility.Random(100) >= chance)
            {
                return;
            }

            pm.AddToBackpack(new StoryPiece(s.Act, s.Step, i, d.Name, d.ItemId, d.Hue));
            pm.SendMessage(0x8A5, $"You find {d.Name}! {CurrentAct(pm).Title}: {Objective(pm)}");
            pm.PlaySound(0x5B4);
            QuestTracker.Refresh(pm);
            return;
        }
    }

    /// <summary>Double-clicking a piece: with every piece in your pack, they become the boss key.</summary>
    public static void Assemble(PlayerMobile pm, StoryPiece clicked)
    {
        var step = CurrentStep(pm, out var s);
        if (step?.Kind != StoryStepKind.DungeonBoss || step.Pieces == null || clicked.Act != s.Act || clicked.Step != s.Step)
        {
            pm.SendMessage("It doesn't fit with anything you're looking for now.");
            return;
        }

        if (FindKey(pm) != null)
        {
            pm.SendMessage($"You already have {step.KeyName}.");
            return;
        }

        for (var i = 0; i < step.Pieces.Length; i++)
        {
            if (PieceCount(pm, s, i) < step.Pieces[i].Need)
            {
                pm.SendMessage(0x22, $"You still need more: {PiecesText(pm, step)}.");
                return;
            }
        }

        var used = new int[step.Pieces.Length];
        foreach (var piece in pm.Backpack.FindItemsByType<StoryPiece>())
        {
            if (piece.Act == s.Act && piece.Step == s.Step && piece.Index < used.Length &&
                used[piece.Index] < step.Pieces[piece.Index].Need)
            {
                used[piece.Index]++;
                piece.Delete();
            }
        }

        pm.AddToBackpack(new StoryKey(s.Act, s.Step, step.KeyName));
        pm.FixedParticles(0x376A, 9, 32, 5030, EffectLayer.Waist);
        pm.PlaySound(0x5B5);
        pm.SendMessage(0x8A5, $"The pieces fit together: you now hold {step.KeyName}. Use it inside {step.Region}.");
        QuestTracker.Refresh(pm);
    }

    // ------------------------------------------------------------------ spawning foes

    /// <summary>Ambush steps: killing creatures in the wilds can draw the act's enemies to you.</summary>
    public static void OnCreatureDeath(BaseCreature bc, List<DamageStore> rights)
    {
        if (!Enabled || bc is StoryFoe)
        {
            return;
        }

        foreach (var ds in rights)
        {
            if (!ds.m_HasRight || ds.m_Mobile is not PlayerMobile pm || !pm.Alive)
            {
                continue;
            }

            TryDropPiece(bc, pm);

            var step = CurrentStep(pm, out var s);
            if (step?.Kind != StoryStepKind.Ambush || pm.Region.IsPartOf<GuardedRegion>() || pm.Region.IsPartOf<HouseRegion>() ||
                StoryFoe.ActiveFor(pm) > 0 || _nextSpawn.TryGetValue(pm, out var next) && Core.Now < next ||
                Utility.Random(100) >= AmbushChance)
            {
                continue;
            }

            Spawn(pm, step.Foe, s, Math.Min(2, step.Count - s.Count));
            pm.SendMessage(0x22, "You're being hunted! Enemies close in on the sliver you carry.");
        }
    }

    /// <summary>Dungeon hunt steps: quest enemies appear near you once you're inside the dungeon.</summary>
    private static void DungeonTick()
    {
        if (!Enabled)
        {
            return;
        }

        foreach (var ns in NetState.Instances)
        {
            if (ns.Mobile is not PlayerMobile { Alive: true } pm)
            {
                continue;
            }

            var step = CurrentStep(pm, out var s);
            if (step?.Kind == StoryStepKind.TimeDoors)
            {
                DoorTick(pm, s);
                continue;
            }

            if (step?.Kind == StoryStepKind.DungeonHunt && StoryFoe.ActiveFor(pm) > 0)
            {
                QuestTracker.Follow(pm); // keep the arrow on the quarry as it moves
                continue;
            }

            if (step?.Kind != StoryStepKind.DungeonHunt || !pm.Region.IsPartOf(step.Region) ||
                _nextSpawn.TryGetValue(pm, out var next) && Core.Now < next)
            {
                continue;
            }

            // The quarry waits somewhere deep in the dungeon (at one of its creature spawn points, well away
            // from you, on any level); the tracker's arrow shows the way.
            var count = Math.Min(step.Batch, step.Count - s.Count);
            if (DeepSpot(pm, step.Region) is { } deep)
            {
                Spawn(pm, step.Foe, s, count, deep);
                QuestTracker.Follow(pm, true);
                pm.SendMessage(0x22, step.Count == 1
                    ? "You sense your quarry somewhere deeper in the dungeon. Follow the arrow."
                    : s.Count == 0
                        ? "You sense one of them somewhere deeper in the dungeon. Follow the arrow."
                        : "Another one stirs somewhere else in the dungeon. Follow the arrow.");
            }
            else
            {
                Spawn(pm, step.Foe, s, count);
                pm.SendMessage(0x22, step.Count == 1 ? "You've been found. Your quarry comes for you!" : "Your quarry stirs around you!");
            }
        }
    }

    // ------------------------------------------------------------------ Act II: time doors

    private static readonly Dictionary<PlayerMobile, TimeDoor> _doors = new();
    private static readonly Dictionary<PlayerMobile, DateTime> _nextDoor = new();

    private static bool InWilds(PlayerMobile pm) =>
        pm.Map == Map.Felucca && !pm.Region.IsPartOf<GuardedRegion>() && !pm.Region.IsPartOf<HouseRegion>() &&
        !pm.Region.IsPartOf<DungeonRegion>();

    private static void DoorTick(PlayerMobile pm, State s)
    {
        if (_doors.TryGetValue(pm, out var door) && !door.Deleted)
        {
            door.Tick();
            return;
        }

        _doors.Remove(pm);
        if (!InWilds(pm) || _nextDoor.TryGetValue(pm, out var next) && Core.Now < next || Utility.Random(100) >= 25)
        {
            return;
        }

        // Somewhere 5-8 tiles away that you can stand on.
        Point3D? spot = null;
        for (var tries = 0; tries < 10 && spot == null; tries++)
        {
            var angle = Utility.RandomDouble() * Math.PI * 2;
            var dist = Utility.RandomMinMax(5, 8);
            var p = new Point3D(pm.X + (int)(Math.Cos(angle) * dist), pm.Y + (int)(Math.Sin(angle) * dist), pm.Z);
            var z = pm.Map.GetAverageZ(p.X, p.Y);
            if (pm.Map.CanSpawnMobile(p.X, p.Y, z))
            {
                spot = new Point3D(p.X, p.Y, z);
            }
        }

        if (spot == null)
        {
            return;
        }

        door = new TimeDoor(pm, s.Act, s.Step);
        door.MoveToWorld(spot.Value, pm.Map);
        _doors[pm] = door;
        _nextDoor[pm] = Core.Now + TimeSpan.FromSeconds(Utility.RandomMinMax(60, 120));
        Effects.PlaySound(spot.Value, pm.Map, 0x20E);
        pm.SendMessage(0x22, "The air tears open nearby: a time door! Soldiers pour through.");
        Spawn(pm, FoeProfile.TimeLost, s, 2, spot.Value, true);
    }

    /// <summary>The door asks for another soldier while it stays open (capped by the door).</summary>
    internal static void DoorReinforce(PlayerMobile pm, TimeDoor door)
    {
        var step = CurrentStep(pm, out var s);
        if (step?.Kind != StoryStepKind.TimeDoors || s.Act != door.Act || s.Step != door.Step)
        {
            door.Delete();
            return;
        }

        Spawn(pm, FoeProfile.TimeLost, s, 1, door.Location, true);
        door.PublicOverheadMessage(MessageType.Regular, 0x4F2, false, "*another soldier steps through*");
    }

    /// <summary>The player sealed their door.</summary>
    internal static void DoorSealed(PlayerMobile pm, TimeDoor door)
    {
        _doors.Remove(pm);
        var step = CurrentStep(pm, out var s);
        if (step?.Kind != StoryStepKind.TimeDoors || s.Act != door.Act || s.Step != door.Step)
        {
            return;
        }

        s.Count++;
        _nextDoor[pm] = Core.Now + TimeSpan.FromSeconds(Utility.RandomMinMax(45, 90));
        if (s.Count >= step.Count)
        {
            pm.SendMessage(0x8A5, "The last door slams shut. The air is still again.");
            Advance(pm);
        }
        else
        {
            pm.SendMessage(0x8A5, $"{Acts[s.Act].Title}: {Objective(pm)}");
            QuestTracker.Refresh(pm);
        }
    }

    // Creature spawn points per dungeon region: always reachable spots, on every level.
    private static readonly Dictionary<string, List<Point3D>> _spawnPoints = new();

    private static Point3D? DeepSpot(PlayerMobile pm, string region)
    {
        var key = $"{pm.Map}/{region}";
        if (!_spawnPoints.TryGetValue(key, out var points))
        {
            points = new List<Point3D>();
            foreach (var item in World.Items.Values)
            {
                if (item is Server.Engines.Spawners.BaseSpawner && item.Map == pm.Map && item.Parent == null &&
                    Region.Find(item.Location, item.Map).IsPartOf(region))
                {
                    points.Add(item.Location);
                }
            }

            _spawnPoints[key] = points;
        }

        var far = points.FindAll(p => pm.GetDistanceToSqrt(p) >= 30);
        if (far.Count == 0)
        {
            far = points.FindAll(p => pm.GetDistanceToSqrt(p) >= 15);
        }

        if (far.Count == 0)
        {
            far = points.FindAll(p => pm.GetDistanceToSqrt(p) >= 8); // small dungeon: anywhere not on top of you
        }

        return far.Count == 0 ? null : PrologueCamp.FindSpot(pm.Map, far[Utility.Random(far.Count)], 4);
    }

    private static void Spawn(PlayerMobile pm, FoeProfile profile, State s, int count, Point3D? at = null, bool attack = false)
    {
        _nextSpawn[pm] = Core.Now + TimeSpan.FromSeconds(30);

        // Bosses grow with the number of players around.
        var players = 0;
        foreach (var m in pm.GetMobilesInRange(15))
        {
            if (m is PlayerMobile { Alive: true })
            {
                players++;
            }
        }

        for (var i = 0; i < Math.Max(1, count); i++)
        {
            var foe = new StoryFoe(profile, pm, s.Act, s.Step, Math.Max(1, players));
            var near = at ?? pm.Location;
            var spot = PrologueCamp.FindSpot(pm.Map, new Point3D(near.X + Utility.RandomMinMax(-3, 3), near.Y + Utility.RandomMinMax(-3, 3), near.Z), 4);
            foe.MoveToWorld(spot, pm.Map);
            Effects.SendLocationParticles(EffectItem.Create(spot, pm.Map, EffectItem.DefaultDuration), 0x3728, 10, 10, 0x21, 0, 2023, 0);
            if (at == null || attack)
            {
                foe.Combatant = pm; // spawned beside you (or out of a time door): it attacks; deep ones wait to be found
            }
        }

        pm.PlaySound(0x217);
    }

    /// <summary>A quest enemy died: credit the players at that step who helped (and its owner if nearby).</summary>
    public static void OnFoeSlain(StoryFoe foe, PlayerMobile owner, Map map, Point3D loc, List<DamageStore> rights)
    {
        var credited = new HashSet<PlayerMobile>();
        if (owner is { Deleted: false } && owner.Map == map && owner.InRange(loc, 24))
        {
            credited.Add(owner);
        }

        foreach (var ds in rights)
        {
            if (ds.m_HasRight && ds.m_Mobile is PlayerMobile pm)
            {
                credited.Add(pm);
            }
        }

        foreach (var pm in credited)
        {
            var step = CurrentStep(pm, out var s);
            if (step == null || s.Act != foe.Act || s.Step != foe.Step || step.Foe != foe.Profile)
            {
                continue;
            }

            if (step.Kind == StoryStepKind.TimeDoors)
            {
                if (StoryFoe.ActiveFor(pm) == 0 && _doors.TryGetValue(pm, out var door) && !door.Deleted)
                {
                    pm.SendMessage(0x8A5, "Nothing is coming through right now: double-click the time door to seal it!");
                }

                continue;
            }

            if (step.Kind == StoryStepKind.DungeonBoss)
            {
                FindKey(pm)?.Delete();
                pm.SendMessage(0x8A5, "Your foe is destroyed!");
                Advance(pm);
                continue;
            }

            s.Count++;
            if (s.Count >= step.Count)
            {
                Advance(pm);
            }
            else
            {
                pm.SendMessage(0x8A5, $"{Acts[s.Act].Title}: {Objective(pm)}");
                QuestTracker.Refresh(pm);
            }
        }
    }

    // ------------------------------------------------------------------ save

    [OnEvent(nameof(PlayerMobile.PlayerDeletedEvent))]
    public static void OnPlayerDeleted(Mobile m)
    {
        if (m is PlayerMobile pm)
        {
            _states.Remove(pm);
        }
    }

    public override void Serialize(IGenericWriter writer)
    {
        writer.WriteEncodedInt(0);
        writer.WriteEncodedInt(_states.Count);
        foreach (var (pm, s) in _states)
        {
            writer.Write(pm);
            writer.WriteEncodedInt(s.Act);
            writer.WriteEncodedInt(s.Step);
            writer.WriteEncodedInt(s.Count);
        }
    }

    public override void Deserialize(IGenericReader reader)
    {
        reader.ReadEncodedInt();
        var count = reader.ReadEncodedInt();
        for (var i = 0; i < count; i++)
        {
            var pm = reader.ReadEntity<PlayerMobile>();
            var s = new State { Act = reader.ReadEncodedInt(), Step = reader.ReadEncodedInt(), Count = reader.ReadEncodedInt() };
            if (pm != null)
            {
                _states[pm] = s;
            }
        }
    }
}

// ====================================================================== key items

/// <summary>The item Kaelin gives for a boss step; use it inside the right dungeon.</summary>
[SerializationGenerator(0, false)]
public partial class StoryKey : Item
{
    [SerializableField(0)]
    private int _act;

    [SerializableField(1)]
    private int _step;

    [Constructible(AccessLevel.GameMaster)]
    public StoryKey() : this(0, 4, "the Stranger's Ward")
    {
    }

    // Act I: a pale gem (the ward). Act II: a gold key. Act III: a crystal lens.
    public StoryKey(int act, int step, string name) : base(act switch { 0 => 0x1F1C, 1 => 0x100F, _ => 0x0E2D })
    {
        _act = act;
        _step = step;
        Name = name;
        Hue = act switch { 0 => 0x47E, 1 => 0x4F2, _ => 0x8A5 };
        LootType = LootType.Blessed;
        Weight = 1.0;
    }

    public override void OnDoubleClick(Mobile from)
    {
        if (from is PlayerMobile pm && IsChildOf(pm.Backpack))
        {
            StoryQuests.UseKey(pm, this);
        }
        else
        {
            from.SendLocalizedMessage(1042001); // That must be in your pack for you to use it.
        }
    }
}

/// <summary>
/// Act II: a time door in the wilds. Soldiers come through it (two at once, then one every 20 seconds, six at most);
/// once none are alive, its owner double-clicks it and holds it shut for 3 seconds. Gone after 10 minutes or a restart.
/// </summary>
[SerializationGenerator(0, false)]
public partial class TimeDoor : Item
{
    private const int MaxSoldiers = 6;

    private PlayerMobile _owner;
    private int _soldiers = 2;
    private long _nextSoldier;
    private bool _sealing;
    private readonly long _expires;

    public int Act { get; private set; }
    public int Step { get; private set; }

    public TimeDoor() : base(0x0F6C)
    {
        Movable = false;
    }

    public TimeDoor(PlayerMobile owner, int act, int step) : base(0x0F6C)
    {
        _owner = owner;
        Act = act;
        Step = step;
        Name = "a time door";
        Hue = 0x4F2;
        Movable = false;
        Light = LightType.Circle300;
        _nextSoldier = Core.TickCount + 20000;
        _expires = Core.TickCount + 10 * 60 * 1000;
        Timer.DelayCall(TimeSpan.FromMinutes(10), () => { if (!Deleted) { Delete(); } }); // even if its owner logs out
    }

    /// <summary>Called every few seconds by the story timer while the owner is on the doors step.</summary>
    public void Tick()
    {
        if (_owner == null || _owner.Deleted || Core.TickCount > _expires || _owner.Map != Map || !_owner.InRange(this, 40))
        {
            _owner?.SendMessage(0x22, "The time door closes on its own, somewhere behind you.");
            Delete();
            return;
        }

        if (!_sealing && _soldiers < MaxSoldiers && Core.TickCount >= _nextSoldier && StoryFoe.ActiveFor(_owner) < 3)
        {
            _soldiers++;
            _nextSoldier = Core.TickCount + 20000;
            StoryQuests.DoorReinforce(_owner, this);
        }
    }

    public override void OnDoubleClick(Mobile from)
    {
        if (from != _owner)
        {
            from.SendMessage("The door pulls at you, but it isn't yours to close.");
            return;
        }

        if (!from.InRange(this, 2))
        {
            from.SendMessage("Get closer to push the door shut.");
            return;
        }

        if (StoryFoe.ActiveFor(_owner) > 0)
        {
            from.SendMessage(0x22, "Soldiers are still coming through! Beat them back first.");
            return;
        }

        if (_sealing)
        {
            return;
        }

        _sealing = true;
        var hits = from.Hits;
        from.SendMessage(0x59, "You throw your weight against the door...");
        from.PublicOverheadMessage(MessageType.Emote, 0x59, false, "*pushes the time door shut*");
        Timer.DelayCall(TimeSpan.FromSeconds(3), () =>
        {
            _sealing = false;
            if (Deleted || !from.Alive || !from.InRange(this, 2) || from.Hits < hits || StoryFoe.ActiveFor(_owner) > 0)
            {
                from.SendMessage(0x22, "The door shoves back open! Try again.");
                return;
            }

            Effects.SendLocationParticles(Server.Items.EffectItem.Create(Location, Map, Server.Items.EffectItem.DefaultDuration),
                0x3728, 10, 10, 0x4F2, 0, 2023, 0);
            Effects.PlaySound(Location, Map, 0x1FE);
            var owner = _owner;
            Delete();
            StoryQuests.DoorSealed(owner, this);
        });
    }

    [AfterDeserialization]
    private void AfterDeserialization() => Timer.DelayCall(TimeSpan.Zero, Delete); // not kept over a restart
}

/// <summary>A piece of a boss key, dropped by creatures in a dungeon; double-click to put the key together.</summary>
[SerializationGenerator(0, false)]
public partial class StoryPiece : Item
{
    [SerializableField(0)]
    private int _act;

    [SerializableField(1)]
    private int _step;

    [SerializableField(2)]
    private int _index;

    [Constructible(AccessLevel.GameMaster)]
    public StoryPiece() : this(0, 4, 0, "a ruby ward shard", 0x0F13, 0x21)
    {
    }

    public StoryPiece(int act, int step, int index, string name, int itemId, int hue) : base(itemId)
    {
        _act = act;
        _step = step;
        _index = index;
        Name = name;
        Hue = hue;
        LootType = LootType.Blessed;
        Weight = 1.0;
    }

    public override void OnDoubleClick(Mobile from)
    {
        if (from is PlayerMobile pm && IsChildOf(pm.Backpack))
        {
            StoryQuests.Assemble(pm, this);
        }
        else
        {
            from.SendLocalizedMessage(1042001); // That must be in your pack for you to use it.
        }
    }
}

// ====================================================================== quest enemies

/// <summary>One class for every story enemy; its look and stats come from its profile. Not kept over a restart.</summary>
[SerializationGenerator(0, false)]
public partial class StoryFoe : BaseCreature
{
    private static readonly Dictionary<PlayerMobile, HashSet<StoryFoe>> _active = new();

    public FoeProfile Profile { get; private set; }
    public int Act { get; private set; }
    public int Step { get; private set; }

    private PlayerMobile _owner;
    private Timer _despawn;
    private long _nextSpecial;

    [Constructible(AccessLevel.GameMaster)]
    public StoryFoe() : this(FoeProfile.Cultist, null, 0, 1, 1)
    {
    }

    public StoryFoe(FoeProfile profile, PlayerMobile owner, int act, int step, int players)
        : base(profile is FoeProfile.Cultist or FoeProfile.Herald or FoeProfile.DoorKeeper or FoeProfile.EchoOfMinax
            ? AIType.AI_Mage
            : AIType.AI_Melee)
    {
        Profile = profile;
        Act = act;
        Step = step;
        _owner = owner;
        Setup(profile, Math.Max(1, players));

        if (owner != null)
        {
            if (!_active.TryGetValue(owner, out var set))
            {
                _active[owner] = set = new HashSet<StoryFoe>();
            }

            set.Add(this);
            _despawn = Timer.DelayCall(TimeSpan.FromMinutes(15), () =>
            {
                if (!Deleted && Alive)
                {
                    Delete();
                }
            });
        }
    }

    /// <summary>The player's nearest living quest enemy, or null.</summary>
    public static StoryFoe Nearest(PlayerMobile pm)
    {
        if (!_active.TryGetValue(pm, out var set))
        {
            return null;
        }

        StoryFoe best = null;
        var bestDist = double.MaxValue;
        foreach (var f in set)
        {
            if (f.Deleted || !f.Alive || f.Map != pm.Map)
            {
                continue;
            }

            var d = pm.GetDistanceToSqrt(f);
            if (d < bestDist)
            {
                bestDist = d;
                best = f;
            }
        }

        return best;
    }

    public static int ActiveFor(PlayerMobile pm)
    {
        if (!_active.TryGetValue(pm, out var set))
        {
            return 0;
        }

        set.RemoveWhere(f => f.Deleted || !f.Alive);
        return set.Count;
    }

    private bool IsBoss => Profile is FoeProfile.Herald or FoeProfile.EchoOfMinax or FoeProfile.Exodus;

    private void Setup(FoeProfile p, int players)
    {
        // name, body, hue, str/dex/int, hits, damage, skill, fame
        (string name, int body, int hue, int hits, int dmgMin, int dmgMax, double skill, int fame) d = p switch
        {
            FoeProfile.Cultist      => ("a cultist of Mondain", Utility.RandomBool() ? 0x190 : 0x191, 0, 125, 6, 10, 60, 2000),
            FoeProfile.CultCaptain  => ("Varrek, captain of the cult", 0x190, 0, 450, 12, 18, 85, 6000),
            FoeProfile.GemElemental => ("a gem-bound elemental", 14, 0x21, 230, 10, 16, 75, 4000),
            FoeProfile.Herald       => ("the Herald of Mondain", 1001, 0, 900, 12, 18, 95, 15000),
            FoeProfile.TimeLost     => ("a time-lost soldier", 147, 0x4F2, 190, 10, 15, 80, 4000),
            FoeProfile.DoorKeeper   => ("the Keeper of the Time Door", 9, 0x4F2, 650, 14, 20, 95, 10000),
            FoeProfile.TimeDrake    => ("a time-twisted drake", 60, 0x4F2, 340, 12, 18, 90, 7000),
            FoeProfile.EchoOfMinax  => ("the Echo of Minax", 0x191, 0, 1400, 14, 22, 110, 20000),
            FoeProfile.Construct    => ("an Exodus construct", 752, 0, 230, 12, 16, 85, 5000),
            FoeProfile.Overseer     => ("the Exodus Overseer", 752, 0x8A5, 850, 16, 24, 100, 15000),
            FoeProfile.PowerCore    => ("a power core of Exodus", 0xDC, 0x21, 280, 12, 18, 90, 7000),
            _                       => ("Exodus", 752, 0x455, 2600, 22, 32, 115, 25000)
        };

        Name = d.name;
        Body = d.body;
        Hue = d.hue != 0 ? d.hue : d.body is 0x190 or 0x191 ? Race.Human.RandomSkinHue() : 0;
        Female = d.body == 0x191;

        var hits = IsBoss ? (int)(d.hits * (1 + 0.5 * (players - 1))) : d.hits;
        SetStr(150, 200);
        SetDex(80, 100);
        SetInt(p is FoeProfile.Cultist or FoeProfile.Herald or FoeProfile.DoorKeeper or FoeProfile.EchoOfMinax ? 300 : 60);
        SetHits(hits);
        SetDamage(d.dmgMin, d.dmgMax);
        SetSkill(SkillName.Wrestling, d.skill);
        SetSkill(SkillName.Tactics, d.skill);
        SetSkill(SkillName.MagicResist, d.skill * 0.8);
        SetSkill(SkillName.Magery, d.skill);
        SetSkill(SkillName.EvalInt, d.skill * 0.8);
        SetSkill(SkillName.Meditation, 80);
        Fame = d.fame;
        Karma = -d.fame;
        VirtualArmor = 20 + (int)(d.skill / 4);
        BaseSoundID = d.body switch { 14 => 268, 9 => 357, 60 => 362, 147 => 451, 752 => 541, 0xDC => 0x211, 1001 => 0x48D, _ => -1 };

        if (p == FoeProfile.PowerCore)
        {
            CantWalk = true; // a core doesn't move
        }

        if (d.body is 0x190 or 0x191)
        {
            Utility.AssignRandomHair(this);
            switch (p)
            {
                case FoeProfile.Cultist:
                    AddItem(new Robe(0x21));
                    AddItem(new Sandals(0x455));
                    break;
                case FoeProfile.CultCaptain:
                    AddItem(new PlateChest { Hue = 0x21, Movable = false });
                    AddItem(new PlateLegs { Hue = 0x21, Movable = false });
                    AddItem(new Cloak(0x21));
                    AddItem(new Broadsword { Movable = false });
                    break;
                default:
                    AddItem(new Robe(0x455));
                    AddItem(new WizardsHat(0x455));
                    break;
            }
        }
    }

    public override bool AlwaysMurderer => true;

    public override void OnThink()
    {
        base.OnThink();
        if (Combatant is not Mobile target || !Alive || Core.TickCount < _nextSpecial)
        {
            return;
        }

        switch (Profile)
        {
            case FoeProfile.Herald:
                // The lantern calls skeletons (two at most at once).
                _nextSpecial = Core.TickCount + Utility.RandomMinMax(15000, 22000);
                var skeleton = new Skeleton { Team = Team };
                skeleton.MoveToWorld(Location, Map);
                skeleton.Combatant = target;
                Say("*the lantern flares violet*");
                Timer.DelayCall(TimeSpan.FromMinutes(2), () => skeleton.Delete());
                break;
            case FoeProfile.EchoOfMinax when InRange(target, 12):
                // She steps through time to her target.
                _nextSpecial = Core.TickCount + Utility.RandomMinMax(12000, 18000);
                Effects.SendLocationParticles(EffectItem.Create(Location, Map, EffectItem.DefaultDuration), 0x3728, 10, 10, 0, 0, 2023, 0);
                MoveToWorld(target.Location, target.Map);
                Effects.SendLocationParticles(EffectItem.Create(Location, Map, EffectItem.DefaultDuration), 0x3728, 10, 10, 0, 0, 5023, 0);
                PlaySound(0x1FE);
                Say("*steps out of another moment*");
                break;
            case FoeProfile.Exodus:
                // A pulse of energy hits everyone close by.
                _nextSpecial = Core.TickCount + Utility.RandomMinMax(12000, 16000);
                Say("*Exodus discharges its core*");
                FixedParticles(0x3709, 10, 30, 5052, EffectLayer.LeftFoot);
                PlaySound(0x208);
                foreach (var m in GetMobilesInRange(4))
                {
                    if (m != this && m.Alive && (m.Player || m is BaseCreature { Controlled: true }) && CanBeHarmful(m))
                    {
                        DoHarmful(m);
                        m.Damage(Utility.RandomMinMax(20, 35), this);
                    }
                }

                break;
        }
    }

    public override void OnDeath(Container c)
    {
        // Read everything first: the creature is deleted during base.OnDeath.
        var map = Map;
        var loc = Location;
        var rights = GetLootingRights(DamageEntries, HitsMax);

        base.OnDeath(c);

        c.DropItem(new Gold(IsBoss ? Utility.RandomMinMax(2500, 4000) : Utility.RandomMinMax(150, 450)));
        if (IsBoss || Utility.RandomDouble() < 0.25)
        {
            c.DropItem(Loot.RandomGem());
        }

        StoryQuests.OnFoeSlain(this, _owner, map, loc, rights);
    }

    public override void OnDelete()
    {
        _despawn?.Stop();
        if (_owner != null && _active.TryGetValue(_owner, out var set))
        {
            set.Remove(this);
        }

        base.OnDelete();
    }

    [AfterDeserialization]
    private void AfterDeserialization() => Timer.DelayCall(TimeSpan.Zero, Delete); // personal foes aren't kept over a restart
}
