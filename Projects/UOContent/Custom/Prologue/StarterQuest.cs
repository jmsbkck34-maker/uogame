using System;
using System.Collections.Generic;
using ModernUO.CodeGeneratedEvents;
using Server.Custom.Classes;
using Server.Custom.Talismans;
using Server.Items;
using Server.Mobiles;
using Server.Regions;

namespace Server.Custom.Prologue;

/// <summary>
/// Shard custom: the prologue, "The Stranger's Echo". New characters arrive beside Kaelin at the
/// West Britain Bank and work through it (Tobias and the mentors are at Britain's shops):
///   1. Talk to Kaelin the scholar. She gives you a letter.
///   2. Hand the letter to the Guild Artisan (who takes commissions).
///   3. Slay 10 creatures anywhere.
///   4. Speak with every class mentor (each lends a 10-minute try-out talisman).
///   5. Use the shard of Mondain's Gem away from town to call out the Gem-Twisted Chieftain, and slay it.
///   6. Choose your class at the Talisman Shrine (permanent), then return to Kaelin for her reward.
/// Settings: shard.prologue.enabled, shard.prologue.huntKills (10), shard.prologue.rewardGold (5000),
/// shard.prologue.startAtCamp (new characters are moved to the camp on their first login).
/// </summary>
public enum PrologueStep
{
    Arrive,
    Letter,
    Hunt,
    Mentors,
    Trial,
    Choose,
    Done
}

public class StarterQuest : GenericPersistence
{
    private class State
    {
        public PrologueStep Step;
        public int Kills;
        public int Mentors; // bit per TalismanKind
    }

    private static readonly Dictionary<PlayerMobile, State> _states = new();

    // Character travel (Custom/Travel/CharacterTravel.cs).
    internal static void RegisterTravelPrologue() => Server.Custom.Travel.CharacterTravel.Register("prologue",
        pm => Server.Custom.Travel.CharacterTravel.Out(_states, pm), (pm, n) => Server.Custom.Travel.CharacterTravel.In(_states, pm, n));
    private static StarterQuest _persistence;

    public StarterQuest() : base("StarterQuest", 10)
    {
    }

    public static bool Enabled => ServerConfiguration.GetSetting("shard.prologue.enabled", true);
    public static int HuntKills => ServerConfiguration.GetSetting("shard.prologue.huntKills", 10);
    public static int RewardGold => ServerConfiguration.GetSetting("shard.prologue.rewardGold", 5000);
    public static bool StartAtCamp => ServerConfiguration.GetSetting("shard.prologue.startAtCamp", true);

    public static int AllMentors
    {
        get
        {
            var bits = 0;
            foreach (var t in TalismanDefs.Talismans)
            {
                if (ShardClasses.IsSelectable(t.Kind))
                {
                    bits |= 1 << (int)t.Kind;
                }
            }

            return bits;
        }
    }

    public static void Configure()
    {
        _persistence = new StarterQuest();

        CommandSystem.Register("Prologue", AccessLevel.Player, e =>
        {
            if (e.Mobile is PlayerMobile pm)
            {
                pm.SendMessage(0x8A5, $"The Stranger's Echo: {Objective(pm)}");
            }
        });

        CommandSystem.Register("SetPrologue", AccessLevel.GameMaster, e =>
        {
            if (e.Length < 1 || !Enum.TryParse<PrologueStep>(e.GetString(0), true, out var step))
            {
                e.Mobile.SendMessage($"Usage: [SetPrologue <{string.Join("|", Enum.GetNames(typeof(PrologueStep)))}>, then target a player.");
                return;
            }

            e.Mobile.SendMessage("Target the player.");
            e.Mobile.BeginTarget(-1, false, Targeting.TargetFlags.None, (from, targeted) =>
            {
                if (targeted is PlayerMobile pm)
                {
                    var s = Get(pm);
                    s.Step = step;
                    s.Kills = 0;
                    QuestTracker.Refresh(pm);
                    from.SendMessage(0x3F, $"{pm.Name}'s prologue is now at {step}.");
                }
            });
        });
    }

    private static State Get(PlayerMobile pm)
    {
        if (!_states.TryGetValue(pm, out var s))
        {
            _states[pm] = s = new State();
        }

        return s;
    }

    public static PrologueStep StepOf(PlayerMobile pm) => _states.TryGetValue(pm, out var s) ? s.Step : PrologueStep.Arrive;

    public static bool ReadyToChoose(PlayerMobile pm) => !Enabled || StepOf(pm) >= PrologueStep.Choose;

    public static bool MentorVisited(PlayerMobile pm, TalismanKind kind) =>
        _states.TryGetValue(pm, out var s) && (s.Mentors & (1 << (int)kind)) != 0;

    public static string Objective(PlayerMobile pm)
    {
        var s = Get(pm);
        return s.Step switch
        {
            PrologueStep.Arrive  => "Speak with Kaelin the scholar in his Sanctum (the red gate beside the West Britain Bank).",
            PrologueStep.Letter  => "Give Kaelin's letter to Tobias at the Britain blacksmith (drop it on him; see your world map).",
            PrologueStep.Hunt    => $"Slay creatures in the wilds: {s.Kills}/{HuntKills}.",
            PrologueStep.Mentors => $"Speak with the class mentors around Britain ({MentorCount(s)}/{ShardClasses.SelectableCount}; see your world map).",
            PrologueStep.Trial   => "Away from town, use the shard of Mondain's Gem and slay the Gem-Twisted Chieftain.",
            PrologueStep.Choose  => ShardClasses.GetClass(pm) == null
                ? "Choose your class at the Talisman Shrine (the red crystal beside Kaelin), then speak with Kaelin."
                : "Return to Kaelin.",
            _                    => "Complete. Kaelin will have more for you soon."
        };
    }

    private static int MentorCount(State s)
    {
        var n = 0;
        for (var i = 0; i < TalismanDefs.Talismans.Length; i++)
        {
            if ((s.Mentors & AllMentors & (1 << i)) != 0)
            {
                n++;
            }
        }

        return n;
    }

    private static void Advance(PlayerMobile pm, PrologueStep step)
    {
        var s = Get(pm);
        s.Step = step;
        s.Kills = 0;

        // Mentors visited early count, so skip ahead if all of them are done.
        if (step == PrologueStep.Mentors && (s.Mentors & AllMentors) == AllMentors)
        {
            s.Step = PrologueStep.Trial;
        }

        pm.SendMessage(0x8A5, $"The Stranger's Echo: {Objective(pm)}");
        pm.PlaySound(0x5B6);
        QuestTracker.Refresh(pm);
    }

    // ------------------------------------------------------------------ step actions

    /// <summary>Kaelin's first conversation: hand over the letter.</summary>
    public static void Begin(PlayerMobile pm)
    {
        if (StepOf(pm) != PrologueStep.Arrive)
        {
            return;
        }

        pm.AddToBackpack(new KaelinsLetter());
        KaelinSanctum.GiveRunebook(pm);
        Advance(pm, PrologueStep.Letter);
    }

    public static bool DeliverLetter(PlayerMobile pm, Mobile artisan)
    {
        if (StepOf(pm) != PrologueStep.Letter)
        {
            artisan.SayTo(pm, "A letter from Kaelin? I've read it already, friend. Keep it as a keepsake.");
            return false;
        }

        artisan.SayTo(pm, "From Kaelin, is it? Then you're the Shardwalker. Bring me gold and I'll make you anything a master smith or tailor could.");
        Advance(pm, PrologueStep.Hunt);
        return true;
    }

    public static void ReplaceLetter(PlayerMobile pm)
    {
        if (StepOf(pm) == PrologueStep.Letter && pm.Backpack?.FindItemByType<KaelinsLetter>() == null)
        {
            pm.AddToBackpack(new KaelinsLetter());
        }
    }

    public static void OnCreatureDeath(BaseCreature bc, List<DamageStore> rights)
    {
        if (!Enabled || bc is GemTwistedChieftain)
        {
            return;
        }

        foreach (var ds in rights)
        {
            if (!ds.m_HasRight || ds.m_Mobile is not PlayerMobile pm || StepOf(pm) != PrologueStep.Hunt)
            {
                continue;
            }

            var s = Get(pm);
            s.Kills++;
            if (s.Kills >= HuntKills)
            {
                pm.SendMessage(0x8A5, "You've proven you can hold your own. Kaelin wants you to meet the mentors.");
                Advance(pm, PrologueStep.Mentors);
            }
            else
            {
                if (s.Kills % 2 == 0)
                {
                    pm.SendMessage(0x8A5, $"The Stranger's Echo: {s.Kills}/{HuntKills} creatures slain.");
                }

                QuestTracker.Refresh(pm);
            }
        }
    }

    public static void VisitMentor(PlayerMobile pm, TalismanKind kind)
    {
        if (!ShardClasses.IsSelectable(kind))
        {
            return;
        }

        var s = Get(pm);
        var bit = 1 << (int)kind;
        if ((s.Mentors & bit) != 0)
        {
            return;
        }

        s.Mentors |= bit;
        if (s.Step == PrologueStep.Mentors)
        {
            if ((s.Mentors & AllMentors) == AllMentors)
            {
                pm.SendMessage(0x8A5, "You've met every mentor. Return to Kaelin.");
                Advance(pm, PrologueStep.Trial);
            }
            else
            {
                pm.SendMessage(0x8A5, $"The Stranger's Echo: {MentorCount(s)}/{ShardClasses.SelectableCount} mentors met.");
                QuestTracker.Refresh(pm);
            }
        }
    }

    /// <summary>Kaelin hands over the gem shard for the trial (again, if it was lost).</summary>
    public static void GiveTrialShard(PlayerMobile pm)
    {
        if (StepOf(pm) == PrologueStep.Trial && pm.Backpack?.FindItemByType<MondainsGemShard>() == null)
        {
            pm.AddToBackpack(new MondainsGemShard());
            QuestTracker.Refresh(pm);
        }
    }

    public static void OnChieftainSlain(PlayerMobile pm)
    {
        if (StepOf(pm) != PrologueStep.Trial)
        {
            return;
        }

        pm.Backpack?.FindItemByType<MondainsGemShard>()?.Delete();
        pm.SendMessage(0x8A5, "The chieftain falls, and the gem's corruption fades from it. You are ready.");
        Advance(pm, PrologueStep.Choose);
    }

    /// <summary>After the class is chosen: Kaelin's reward and the hook for Act I.</summary>
    public static bool Finish(PlayerMobile pm)
    {
        if (StepOf(pm) != PrologueStep.Choose || ShardClasses.GetClass(pm) == null)
        {
            return false;
        }

        Get(pm).Step = PrologueStep.Done;
        if (RewardGold > 0)
        {
            Banker.Deposit(pm, RewardGold);
            pm.SendMessage(0x8A5, $"Kaelin's reward of {RewardGold:N0} gold has been placed in your bank.");
        }

        pm.SendMessage(0x8A5, "The Stranger's Echo is complete.");
        QuestTracker.Refresh(pm);
        pm.FixedParticles(0x376A, 9, 32, 5030, EffectLayer.Waist);
        pm.PlaySound(0x5B5);
        return true;
    }

    // ------------------------------------------------------------------ arrival

    [OnEvent(nameof(PlayerMobile.PlayerLoginEvent))]
    public static void OnLogin(PlayerMobile pm)
    {
        if (!Enabled || pm.AccessLevel >= AccessLevel.GameMaster)
        {
            return;
        }

        // Brand-new characters step out of a moongate at the camp. Older characters keep their place.
        if (StartAtCamp && pm.GameTime < TimeSpan.FromMinutes(5) && ShardData.SetFlag(pm, "prologue:arrived"))
        {
            var spot = PrologueCamp.ArrivalSpot();
            pm.MoveToWorld(spot, Map.Felucca);
            Effects.SendLocationEffect(spot, Map.Felucca, 0x1AF3, 30, 10, 0x21);
            pm.PlaySound(0x20E);
        }

        KaelinSanctum.GiveRunebook(pm);

        if (StepOf(pm) == PrologueStep.Done && StoryQuests.HasActive(pm))
        {
            pm.SendMessage(0x8A5, $"{StoryQuests.CurrentAct(pm).Title}: {StoryQuests.Objective(pm)} (type [quest any time)");
            Timer.DelayCall(TimeSpan.FromSeconds(2), () => QuestTracker.Refresh(pm));
        }

        if (StepOf(pm) != PrologueStep.Done)
        {
            pm.SendMessage(0x8A5, $"The Stranger's Echo: {Objective(pm)} (type [tracker to show or hide the quest tracker)");
            Timer.DelayCall(TimeSpan.FromSeconds(2), () => QuestTracker.Refresh(pm));
        }
    }

    public static bool CanSummonHere(PlayerMobile pm) => !pm.Region.IsPartOf<GuardedRegion>() && !pm.Region.IsPartOf<HouseRegion>();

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
            writer.WriteEncodedInt((int)s.Step);
            writer.WriteEncodedInt(s.Kills);
            writer.WriteEncodedInt(s.Mentors);
        }
    }

    public override void Deserialize(IGenericReader reader)
    {
        reader.ReadEncodedInt();
        var count = reader.ReadEncodedInt();
        for (var i = 0; i < count; i++)
        {
            var pm = reader.ReadEntity<PlayerMobile>();
            var s = new State
            {
                Step = (PrologueStep)reader.ReadEncodedInt(),
                Kills = reader.ReadEncodedInt(),
                Mentors = reader.ReadEncodedInt()
            };

            if (pm != null)
            {
                _states[pm] = s;
            }
        }
    }
}
