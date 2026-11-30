using System;
using System.Collections.Generic;
using ModernUO.CodeGeneratedEvents;
using Server.Custom.Classes;
using Server.Custom.Prologue;
using Server.Gumps;
using Server.Mobiles;
using Server.Network;

namespace Server.Custom.Talismans;

/// <summary>
/// Shard custom: Class Trials. Each Ascendant Talisman remembers the heroes who walked its path before, and it
/// sets its bearer three trials. Slay worthy foes with your own class talisman worn (your pets, summons and
/// provoked creatures count, and so does helping a friend). Rewards: a sigil stone for your class (Faint, Bright,
/// Radiant) and talisman levels. Trial 1 opens with your class, trial 2 after Act I, trial 3 after Act II.
/// [trials shows them.
/// </summary>
public static class ClassTrials
{
    public record Trial(string Title, int Count, int MinFame, string Foes, SigilQuality Sigil, int Levels, int AfterAct);

    public static readonly Trial[] Trials =
    {
        new("The First Trial: Proving", 20, 1500, "worthy foes (fame 1,500 or more: orc captains, trolls, ettins...)",
            SigilQuality.Faint, 1, 0),
        new("The Second Trial: Mastery", 12, 5000, "strong foes (fame 5,000 or more: drakes, executioners, liches...)",
            SigilQuality.Bright, 1, 1),
        new("The Third Trial: Ascension", 5, 12000, "mighty foes (fame 12,000 or more: dragons, daemons, ogre lords, lich lords...)",
            SigilQuality.Radiant, 2, 2)
    };

    // What the talisman says about its path: the old heroes of Britannia it remembers.
    public static string PathLore(TalismanKind kind) => kind switch
    {
        TalismanKind.Archmage => "The talisman hums with the memory of the mages of Moonglow, who studied under the Lycaeum's " +
                                 "dome while Mondain's Gem still burned. They learned that power is only half of magic; " +
                                 "the other half is knowing when to let it loose.",
        TalismanKind.Bulwark => "The talisman remembers the shield-bearers of Trinsic, who held the city walls through the " +
                                "long nights of the Age of Darkness. None of them were the strongest. All of them stood.",
        TalismanKind.Warlord => "The talisman remembers the champions of Jhelom's dueling pits, who learned Valor the hard " +
                                "way: by losing, standing up, and fighting again.",
        TalismanKind.Hunter => "The talisman remembers the rangers of Yew and the Deep Forest, who could put an arrow through " +
                               "a gap in a lich's ribs at sixty paces and never boasted of it.",
        TalismanKind.Assassin => "The talisman remembers the quiet ones of Buccaneer's Den, who served the crown in ways the " +
                                 "crown never spoke of. They struck once, and they did not miss.",
        TalismanKind.Cleric => "The talisman remembers the healers of Britain and the monks of Empath Abbey, who walked into " +
                               "plague towns when everyone else walked out. Compassion, carried in both hands.",
        TalismanKind.Bard => "The talisman remembers the bards of Britain's Conservatory, whose songs turned armies on " +
                             "each other and put dragons to sleep. A good tune is a weapon, and the best ones are kind.",
        TalismanKind.Beastmaster => "The talisman remembers the beast-friends of Spiritwood and the Druid groves, who never " +
                                    "owned an animal in their lives. They walked beside them.",
        TalismanKind.Summoner => "The talisman remembers the summoners who studied the forbidden pages of the Lycaeum, the " +
                                 "ones who called the elements and sent them home again. The second part is the hard part.",
        TalismanKind.Crafter => "The talisman remembers the smiths of Minoc and the shipwrights of Vesper, who built the " +
                                "blades and hulls every hero relied on and asked for no song in return.",
        TalismanKind.Shapeshifter => "The talisman remembers the wild ones of the Deep Forest, who wore the shapes of wolf and " +
                                     "bear and learned what each could teach before they took the next.",
        _ => "The talisman remembers those who walked this path before you."
    };

    private class State
    {
        public int Done;  // trials finished, 0..3
        public int Count; // progress on the current trial
    }

    private class TrialsPersistence : GenericPersistence
    {
        public TrialsPersistence() : base("ShardClassTrials", 10)
        {
        }

        public override void Serialize(IGenericWriter writer)
        {
            writer.WriteEncodedInt(0);
            var live = new List<(PlayerMobile, State)>();
            foreach (var (pm, s) in _states)
            {
                if (!pm.Deleted)
                {
                    live.Add((pm, s));
                }
            }

            writer.WriteEncodedInt(live.Count);
            foreach (var (pm, s) in live)
            {
                writer.Write(pm);
                writer.WriteEncodedInt(s.Done);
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
                var s = new State { Done = reader.ReadEncodedInt(), Count = reader.ReadEncodedInt() };
                if (pm != null)
                {
                    _states[pm] = s;
                }
            }
        }
    }

    private static readonly Dictionary<PlayerMobile, State> _states = new();

    // Character travel (Custom/Travel/CharacterTravel.cs).
    internal static void RegisterTravelTrials() => Server.Custom.Travel.CharacterTravel.Register("trials",
        pm => Server.Custom.Travel.CharacterTravel.Out(_states, pm), (pm, n) => Server.Custom.Travel.CharacterTravel.In(_states, pm, n));
    private static TrialsPersistence _persistence;

    public static void Configure()
    {
        _persistence = new TrialsPersistence();
        CommandSystem.Register("Trials", AccessLevel.Player, e =>
        {
            if (e.Mobile is PlayerMobile pm)
            {
                pm.SendGump(new ClassTrialsGump(pm));
            }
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

    public static int DoneCount(PlayerMobile pm) => Get(pm).Done;

    public static int Progress(PlayerMobile pm) => Get(pm).Count;

    /// <summary>The trial the player is on, or null when all three are done.</summary>
    public static Trial Current(PlayerMobile pm) => Get(pm).Done < Trials.Length ? Trials[Get(pm).Done] : null;

    public static bool IsOpen(PlayerMobile pm, Trial t) => StoryQuests.CurrentActIndex(pm) >= t.AfterAct;

    private static AscendantTalisman ClassTalisman(PlayerMobile pm) =>
        ShardClasses.GetClass(pm) is { } cls && TalismanSystem.GetWorn(pm) is { } t && t.Kind == cls ? t : null;

    /// <summary>ShardDeathEvents: a worthy kill counts for every player with looting rights on that trial.</summary>
    public static void OnCreatureDeath(BaseCreature bc, List<DamageStore> rights)
    {
        if (bc.Controlled || bc.Summoned || rights == null)
        {
            return;
        }

        foreach (var ds in rights)
        {
            if (!ds.m_HasRight || ds.m_Mobile is not PlayerMobile pm)
            {
                continue;
            }

            var t = Current(pm);
            if (t == null || !IsOpen(pm, t) || bc.Fame < t.MinFame || ClassTalisman(pm) == null)
            {
                continue;
            }

            var s = Get(pm);
            if (s.Count >= t.Count)
            {
                continue;
            }

            s.Count++;
            pm.SendMessage(0x8A5, s.Count >= t.Count
                ? $"Your talisman warms: {t.Title} is complete. Type [trials to claim your reward."
                : $"{t.Title}: {s.Count}/{t.Count}.");
        }
    }

    public static void Claim(PlayerMobile pm)
    {
        var t = Current(pm);
        var s = Get(pm);
        if (t == null || s.Count < t.Count)
        {
            return;
        }

        var talisman = ClassTalisman(pm);
        if (talisman == null)
        {
            pm.SendMessage(0x22, "Wear your class talisman to claim it.");
            return;
        }

        s.Done++;
        s.Count = 0;

        // A sigil stone for your class.
        var options = new List<SigilKind>();
        foreach (var info in TalismanDefs.Sigils)
        {
            if (info.Talisman == talisman.Kind)
            {
                options.Add(info.Kind);
            }
        }

        if (options.Count > 0)
        {
            pm.AddToBackpack(new SigilStone(options.RandomElement(), t.Sigil));
        }

        // Talisman levels: a full level's worth of experience for each.
        for (var i = 0; i < t.Levels && talisman.TalismanLevel < TalismanDefs.MaxLevel; i++)
        {
            talisman.AddExperience(pm, Math.Max(1, TalismanDefs.ExperienceToNext(talisman.TalismanLevel) - talisman.Experience));
        }

        pm.FixedParticles(0x376A, 9, 32, 5030, EffectLayer.Waist);
        pm.PlaySound(0x5B5);
        pm.SendMessage(0x8A5,
            $"{t.Title} is behind you. The heroes your talisman remembers give you a {TalismanDefs.QualityName(t.Sigil)} sigil " +
            $"stone and {(t.Levels == 1 ? "a talisman level" : $"{t.Levels} talisman levels")}.");

        if (Current(pm) is { } next && !IsOpen(pm, next))
        {
            pm.SendMessage(0x8A5, $"The next trial opens after Act {(next.AfterAct == 1 ? "I" : "II")} of the story.");
        }
    }

    [OnEvent(nameof(PlayerMobile.PlayerDeletedEvent))]
    public static void OnPlayerDeleted(Mobile m)
    {
        if (m is PlayerMobile pm)
        {
            _states.Remove(pm);
        }
    }
}

public class ClassTrialsGump : DynamicGump
{
    private readonly PlayerMobile _pm;

    public override bool Singleton => true;

    public ClassTrialsGump(PlayerMobile pm) : base(90, 70) => _pm = pm;

    protected override void BuildLayout(ref DynamicGumpBuilder b)
    {
        const int width = 440;
        const int height = 360;
        b.AddPage();
        b.AddBackground(0, 0, width, height, 9270);
        b.AddAlphaRegion(8, 8, width - 16, height - 16);

        var cls = ShardClasses.GetClass(_pm);
        b.AddHtml(15, 12, width - 30, 20,
            $"<BASEFONT COLOR=#FFD700><B>Class Trials{(cls != null ? $": {ShardClasses.ClassName(cls.Value)}" : "")}</B></BASEFONT>");

        if (cls == null)
        {
            b.AddHtml(15, 40, width - 30, 40, "<BASEFONT COLOR=#BBBBBB>Choose your class first. Its talisman will set your trials.</BASEFONT>");
            return;
        }

        b.AddHtml(15, 36, width - 30, 70, $"<BASEFONT COLOR=#DDDDDD><I>{ClassTrials.PathLore(cls.Value)}</I></BASEFONT>");

        var y = 112;
        var done = ClassTrials.DoneCount(_pm);
        for (var i = 0; i < ClassTrials.Trials.Length; i++)
        {
            var t = ClassTrials.Trials[i];
            string colour, status;
            if (i < done)
            {
                colour = "#66FF66";
                status = "Complete";
            }
            else if (i == done && ClassTrials.IsOpen(_pm, t))
            {
                colour = "#FFFFFF";
                var p = ClassTrials.Progress(_pm);
                status = p >= t.Count ? "Ready to claim" : $"{p}/{t.Count}";
            }
            else
            {
                colour = "#888888";
                status = i == done ? $"Opens after Act {(t.AfterAct == 1 ? "I" : "II")}" : "Locked";
            }

            b.AddHtml(15, y, 300, 20, $"<BASEFONT COLOR={colour}><B>{t.Title}</B></BASEFONT>");
            b.AddHtml(300, y, 125, 20, $"<DIV ALIGN=RIGHT><BASEFONT COLOR={colour}>{status}</BASEFONT></DIV>");
            b.AddHtml(15, y + 18, width - 30, 36,
                $"<BASEFONT COLOR=#AAAAAA>Slay {t.Count} {t.Foes} with your talisman worn. Reward: a " +
                $"{TalismanDefs.QualityName(t.Sigil)} sigil stone and {(t.Levels == 1 ? "a talisman level" : $"{t.Levels} talisman levels")}.</BASEFONT>");
            y += 62;
        }

        if (ClassTrials.Current(_pm) is { } cur && ClassTrials.IsOpen(_pm, cur) && ClassTrials.Progress(_pm) >= cur.Count)
        {
            b.AddButton(15, height - 34, 0xFA5, 0xFA7, 1);
            b.AddHtml(48, height - 33, 200, 20, "<BASEFONT COLOR=#66FF66>Claim your reward</BASEFONT>");
        }
        else
        {
            b.AddHtml(15, height - 33, width - 30, 20,
                "<BASEFONT COLOR=#888888>Pets, summons and provoked creatures count, and so does helping a friend.</BASEFONT>");
        }
    }

    public override void OnResponse(NetState state, in RelayInfo info)
    {
        if (info.ButtonID == 1)
        {
            ClassTrials.Claim(_pm);
            _pm.SendGump(new ClassTrialsGump(_pm));
        }
    }
}
