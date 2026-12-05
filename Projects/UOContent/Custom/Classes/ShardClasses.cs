using System;
using System.Collections.Generic;
using ModernUO.CodeGeneratedEvents;
using Server.Custom.Talismans;
using Server.Mobiles;
using Server.Targeting;

namespace Server.Custom.Classes;

/// <summary>
/// Shard custom: character classes. Each class is one of the Ascendant talisman kinds. A character
/// picks a class once, permanently (at the Talisman Shrine for now; at the end of the starter quest
/// later), receives that class's bound talisman, and starts a suggested set of skills (the player can
/// swap any of them) at shard.classes.startSkill (25). Only talismans of your own class work for you.
/// Staff are not limited. Turn off with shard.classes.enabled = false.
/// </summary>
public static class ShardClasses
{
    private const string FlagPrefix = "class:";

    public const int SkillSlots = 7;

    public static bool Enabled => ServerConfiguration.GetSetting("shard.classes.enabled", true);

    public static double StartSkill => ServerConfiguration.GetSetting("shard.classes.startSkill", 50.0);

    /// <summary>Players without a class wear the pre-class body (tools/animforge/models/preclass-human).</summary>
    public const int PreclassBody = 1072;
    public const int FemalePreclassBody = 1007;

    // The first pre-class body number clashed with an official gargoyle weapon animation.
    private const int OldPreclassBody = 1040;

    public static bool PreclassLook => ServerConfiguration.GetSetting("shard.classes.preclassBody", true);

    /// <summary>
    /// The hand-drawn starting figure (tools/animforge/guides/preclass-2d-drawn; man 2012, woman 2013). Its armour sets
    /// and robes are whole drawn bodies the client swaps in by the worn chest piece or robe. On by default once the art
    /// is built; shard.classes.drawnFigure = false goes back to the 3D figure.
    /// </summary>
    public const int DrawnBody = 2012, FemaleDrawnBody = 2013;

    public static bool DrawnFigure => ServerConfiguration.GetSetting("shard.classes.drawnFigure", true);

    /// <summary>The starting-look body for this player: the drawn figure if built and on, else the 3D one.</summary>
    public static int StartingBody(PlayerMobile pm)
    {
        if (DrawnFigure && BodyAvailable(pm.Female ? FemaleDrawnBody : DrawnBody))
        {
            return pm.Female ? FemaleDrawnBody : DrawnBody;
        }

        return pm.Female && BodyAvailable(FemalePreclassBody) ? FemalePreclassBody : PreclassBody;
    }

    /// <summary>Off by default: the shard ships its own ClassicUO build, which draws mounts under the shard's player bodies. Turn on for stock clients.</summary>
    public static bool MountSwap => ServerConfiguration.GetSetting("shard.classes.mountSwap", false);

    /// <summary>
    /// Sets the player's body: the pre-class body until a class is chosen, the normal human body after.
    /// Staff and dead players are left alone. Called on login, class changes and resurrection.
    /// </summary>
    public static void ApplyLook(PlayerMobile pm)
    {
        if (!pm.Alive)
        {
            return;
        }

        var player = Enabled && pm.AccessLevel < AccessLevel.GameMaster;
        var cls = GetClass(pm);
        ClassGear.Enforce(pm);
        int wanted;

        // The stock client draws no mount under custom bodies, so riders show their normal body (with their
        // gear). The shard's own client build draws the mount: then turn this off with [mountswap off.
        if (pm.Mounted && MountSwap)
        {
            if (!IsShardPlayerBody(pm.Body))
            {
                return;
            }

            wanted = pm.Race.AliveBody(pm);
        }
        else if (player && cls == null && PreclassLook)
        {
            wanted = StartingBody(pm);
        }
        else if (player && cls != null && (cls == TalismanKind.Adventurer || ShardData.HasFlag(pm, PreclassLookFlag)))
        {
            wanted = StartingBody(pm);
        }
        else if (player && cls != null && WantsClassLook(pm) && BodyAvailable(ClassBodyFor(cls.Value, pm.Female)))
        {
            wanted = ClassBodyFor(cls.Value, pm.Female);
        }
        else if (IsShardPlayerBody(pm.Body))
        {
            wanted = pm.Race.AliveBody(pm); // back to the normal human body, which shows worn gear
        }
        else
        {
            return; // already a normal body (or a staff disguise): leave it
        }

        if (pm.Body != wanted)
        {
            pm.Body = wanted;
        }
    }

    // ------------------------------------------------------------------ class looks

    /// <summary>
    /// Each class's player model (tools/animforge/models, kind "people"). A class only switches to its
    /// model once the art is built: the server's body table then lists the body as Human.
    /// </summary>
    public static int ClassBody(TalismanKind kind) => kind switch
    {
        TalismanKind.Archmage => 1074,
        TalismanKind.Bulwark  => 1075,
        TalismanKind.Warlord  => 1088,
        TalismanKind.Hunter   => 1089,
        TalismanKind.Assassin => 1090,
        TalismanKind.Summoner => 1073, // lantern-summoner-people
        TalismanKind.Cleric   => 1091,
        TalismanKind.Bard     => 1092,
        TalismanKind.Beastmaster => 1093,
        TalismanKind.Shapeshifter => 1094,
        _                     => 0     // no player model (Crafter is a profession)
    };

    public static bool ClassBodyAvailable(TalismanKind kind) =>
        ClassBody(kind) > 0 && new Body(ClassBody(kind)).Type == BodyType.Human;

    /// <summary>Which gender each class's player model shows (one per class for now).</summary>
    private static string ModelGender(TalismanKind kind) => kind switch
    {
        TalismanKind.Summoner or TalismanKind.Hunter or TalismanKind.Cleric or TalismanKind.Shapeshifter => "female",
        _ => "male" // Archmage, Bulwark, Warlord, Assassin, Bard and Beastmaster
    };

    /// <summary>For the class choice: what a character of this class will look like.</summary>
    public static string LookLabel(TalismanKind kind) =>
        !ClassBodyAvailable(kind) ? "Class look: your own (no model yet)"
        : HasBothGenders(kind) ? "Class look: male and female models"
        : $"Class look: {ModelGender(kind)} model";

    /// <summary>
    /// Second-gender models (tools/animforge/models/*-female, *-male): a character of that gender gets this
    /// body; otherwise the class's main model is used whatever the character's gender.
    /// </summary>
    private static readonly Dictionary<(TalismanKind Kind, bool Female), int> _genderBodies = new()
    {
        [(TalismanKind.Archmage, true)]      = 1095, // archmage-player-female
        [(TalismanKind.Cleric, false)]       = 1096, // cleric-player-male
        [(TalismanKind.Summoner, false)]     = 1097, // summoner-player-male
        [(TalismanKind.Bulwark, true)]       = 1098, // bulwark-player-female
        [(TalismanKind.Warlord, true)]       = 1099, // warlord-player-female
        [(TalismanKind.Hunter, false)]       = 1193, // hunter-player-male
        [(TalismanKind.Assassin, true)]      = 1194, // assassin-player-female
        [(TalismanKind.Bard, true)]          = 1195, // bard-player-female
        [(TalismanKind.Beastmaster, true)]   = 1196, // beastmaster-player-female
        [(TalismanKind.Shapeshifter, false)] = 1197  // shapeshifter-player-male
    };

    private static bool BodyAvailable(int body) => body > 0 && new Body(body).Type == BodyType.Human;

    /// <summary>The class body for a character of this gender: their own gender's model if drawn, else the main one.</summary>
    public static int ClassBodyFor(TalismanKind kind, bool female) =>
        _genderBodies.TryGetValue((kind, female), out var b) && BodyAvailable(b) ? b : ClassBody(kind);


    private static bool HasBothGenders(TalismanKind kind) =>
        _genderBodies.TryGetValue((kind, ModelGender(kind) != "female"), out var b) && BodyAvailable(b);

    public static bool IsShardPlayerBody(Body body)
    {
        if (body == PreclassBody || body == FemalePreclassBody || body == OldPreclassBody || body == DrawnBody || body == FemaleDrawnBody)
        {
            return true;
        }

        foreach (TalismanKind k in Enum.GetValues(typeof(TalismanKind)))
        {
            if (body == ClassBody(k))
            {
                return true;
            }
        }

        foreach (var b in _genderBodies.Values)
        {
            if (body == b)
            {
                return true;
            }
        }

        return false;
    }

    private const string GearLookFlag = "classlook:gear";

    /// <summary>On by default; [classlook switches between the class model and the gear-showing human body.</summary>
    public static bool WantsClassLook(PlayerMobile pm) => !ShardData.HasFlag(pm, GearLookFlag);

    private const string PreclassLookFlag = "classlook:preclass";

    /// <summary>The three looks a character with a class can pick ([class, [classlook, [preclass).</summary>
    public enum Look { Class, Preclass, Gear }

    public static Look CurrentLook(PlayerMobile pm) =>
        ShardData.HasFlag(pm, PreclassLookFlag) ? Look.Preclass : WantsClassLook(pm) ? Look.Class : Look.Gear;

    public static void SetLook(PlayerMobile pm, Look look)
    {
        var cls = GetClass(pm);
        if (cls == null)
        {
            pm.SendMessage("You don't have a class yet. Choose one at the Talisman Shrine first.");
            return;
        }

        if (!pm.Alive)
        {
            pm.SendMessage("You can't change your look while dead.");
            return;
        }

        ShardData.TakeFlagsWithPrefix(pm, GearLookFlag);
        ShardData.TakeFlagsWithPrefix(pm, PreclassLookFlag);
        if (look == Look.Gear)
        {
            ShardData.SetFlag(pm, GearLookFlag);
        }
        else if (look == Look.Preclass)
        {
            ShardData.SetFlag(pm, PreclassLookFlag);
        }

        ApplyLook(pm);
        pm.SendMessage(0x8A5, look switch
        {
            Look.Gear => "You now show your gear. Type [class to change your look.",
            Look.Preclass => "You take the starting look; it shows the weapon you hold. Type [class to change your look.",
            _ => ClassBodyAvailable(cls.Value)
                ? $"You take the look of the {cls.Value}. Type [class to change your look."
                : $"The {cls.Value} look isn't ready yet; you'll take it as soon as it is."
        });
        pm.FixedParticles(0x376A, 9, 20, 5030, EffectLayer.Waist);
        pm.PlaySound(0x1F7);
    }

    private static void ToggleClassLook(PlayerMobile pm) =>
        SetLook(pm, CurrentLook(pm) == Look.Class ? Look.Gear : Look.Class);

    private static void TogglePreclassLook(PlayerMobile pm) =>
        SetLook(pm, CurrentLook(pm) == Look.Preclass ? Look.Class : Look.Preclass);

    private const string ClassSkillFlag = "classskill:";

    /// <summary>
    /// The skills this player picked for their class. Players who chose before this was recorded: their seven
    /// highest non-trade skills (what they've actually trained).
    /// </summary>
    public static List<SkillName> ClassSkills(PlayerMobile pm)
    {
        var list = new List<SkillName>();
        foreach (var flag in ShardData.PeekFlagsWithPrefix(pm, ClassSkillFlag))
        {
            if (Enum.TryParse<SkillName>(flag[ClassSkillFlag.Length..], out var s) && !list.Contains(s))
            {
                list.Add(s);
            }
        }

        if (list.Count > 0)
        {
            return list;
        }

        var all = new List<Skill>();
        for (var i = 0; i < pm.Skills.Length; i++)
        {
            var sk = pm.Skills[i];
            if (sk != null && !Trades.IsTrade(sk.SkillName) && InEra(sk.SkillName))
            {
                all.Add(sk);
            }
        }

        all.Sort((a, b) => b.BaseFixedPoint.CompareTo(a.BaseFixedPoint));
        for (var i = 0; i < Math.Min(7, all.Count); i++)
        {
            list.Add(all[i].SkillName);
        }

        return list;
    }

    /// <summary>Average of the player's class skills (base values, so gear and buffs don't count).</summary>
    public static double ClassSkillAverage(PlayerMobile pm)
    {
        var skills = ClassSkills(pm);
        if (skills.Count == 0)
        {
            return 0;
        }

        var sum = 0.0;
        foreach (var s in skills)
        {
            sum += pm.Skills[s].Base;
        }

        return sum / skills.Count;
    }

    /// <summary>The suggested skills for each class, in the order shown.</summary>
    public static SkillName[] Suggested(TalismanKind kind) => kind switch
    {
        TalismanKind.Archmage => new[]
        {
            SkillName.Magery, SkillName.EvalInt, SkillName.Meditation, SkillName.MagicResist,
            SkillName.Wrestling, SkillName.Poisoning, SkillName.Hiding
        },
        TalismanKind.Bulwark => new[]
        {
            SkillName.Swords, SkillName.Tactics, SkillName.Parry, SkillName.Anatomy,
            SkillName.Healing, SkillName.MagicResist, SkillName.ArmsLore
        },
        TalismanKind.Warlord => new[]
        {
            SkillName.Swords, SkillName.Tactics, SkillName.Anatomy, SkillName.Healing,
            SkillName.MagicResist, SkillName.Lumberjacking, SkillName.ArmsLore
        },
        TalismanKind.Hunter => new[]
        {
            SkillName.Archery, SkillName.Tactics, SkillName.Anatomy, SkillName.Healing,
            SkillName.MagicResist, SkillName.Hiding, SkillName.Tracking
        },
        TalismanKind.Cleric => new[]
        {
            SkillName.Healing, SkillName.Anatomy, SkillName.Magery, SkillName.Meditation,
            SkillName.MagicResist, SkillName.Macing, SkillName.Tactics
        },
        TalismanKind.Bard => new[]
        {
            SkillName.Musicianship, SkillName.Provocation, SkillName.Peacemaking, SkillName.Discordance,
            SkillName.Magery, SkillName.MagicResist, SkillName.Swords
        },
        TalismanKind.Beastmaster => new[]
        {
            SkillName.AnimalTaming, SkillName.AnimalLore, SkillName.Veterinary, SkillName.MagicResist,
            SkillName.Magery, SkillName.Meditation, SkillName.Wrestling
        },
        TalismanKind.Summoner => new[]
        {
            SkillName.Magery, SkillName.EvalInt, SkillName.Meditation, SkillName.SpiritSpeak,
            SkillName.MagicResist, SkillName.Wrestling, SkillName.Hiding
        },
        TalismanKind.Crafter => new[]
        {
            SkillName.Mining, SkillName.Lumberjacking, SkillName.Macing, SkillName.Tactics,
            SkillName.Anatomy, SkillName.Healing, SkillName.MagicResist
        },
        TalismanKind.Shapeshifter => new[]
        {
            SkillName.Macing, SkillName.Tactics, SkillName.Anatomy, SkillName.AnimalLore,
            SkillName.MagicResist, SkillName.Healing, SkillName.Tracking
        },
        TalismanKind.Adventurer => new[]
        {
            SkillName.Swords, SkillName.Tactics, SkillName.Anatomy, SkillName.Healing,
            SkillName.Magery, SkillName.MagicResist, SkillName.Parry
        },
        _ => new[]
        {
            SkillName.Fencing, SkillName.Tactics, SkillName.Anatomy, SkillName.Poisoning,
            SkillName.Hiding, SkillName.Stealth, SkillName.MagicResist
        }
    };

    /// <summary>Skills a player may pick for a class slot: anything in this era except trades.</summary>
    public static List<SkillName> Pickable()
    {
        var list = new List<SkillName>();
        foreach (SkillName s in Enum.GetValues(typeof(SkillName)))
        {
            if (!Trades.IsTrade(s) && InEra(s))
            {
                list.Add(s);
            }
        }

        list.Sort((a, b) => string.CompareOrdinal(SkillInfo.Table[(int)a].Name, SkillInfo.Table[(int)b].Name));
        return list;
    }

    private static bool InEra(SkillName s) => s switch
    {
        SkillName.Necromancy or SkillName.Focus or SkillName.Chivalry => Core.AOS,
        SkillName.Bushido or SkillName.Ninjitsu                         => Core.SE,
        SkillName.Spellweaving                                          => Core.ML,
        SkillName.Mysticism or SkillName.Imbuing or SkillName.Throwing  => Core.SA,
        _                                                               => true
    };

    public static string SkillLabel(SkillName s) => SkillInfo.Table[(int)s].Name;

    // ------------------------------------------------------------------ class storage

    public static TalismanKind? GetClass(PlayerMobile pm)
    {
        foreach (var flag in ShardData.PeekFlagsWithPrefix(pm, FlagPrefix))
        {
            if (Enum.TryParse<TalismanKind>(flag[FlagPrefix.Length..], out var kind))
            {
                return kind;
            }
        }

        return null;
    }

    private static void SetClassFlag(PlayerMobile pm, TalismanKind? kind)
    {
        ShardData.TakeFlagsWithPrefix(pm, FlagPrefix);
        if (kind != null)
        {
            ShardData.SetFlag(pm, FlagPrefix + kind.Value);
        }
    }

    public static string ClassName(TalismanKind kind) => kind.ToString();

    /// <summary>Crafter became the crafting profession (CraftingProfession); it can't be chosen as a class.</summary>
    public static bool IsSelectable(TalismanKind kind) => kind != TalismanKind.Crafter;

    public static int SelectableCount
    {
        get
        {
            var n = 0;
            foreach (var t in TalismanDefs.Talismans)
            {
                n += IsSelectable(t.Kind) ? 1 : 0;
            }

            return n;
        }
    }

    /// <summary>Whether this mobile may use a talisman of this kind. Gives the reason when not.</summary>
    public static bool CanUse(Mobile m, TalismanKind kind, out string reason)
    {
        reason = null;
        if (!Enabled || m is not PlayerMobile pm || pm.AccessLevel >= AccessLevel.GameMaster)
        {
            return true;
        }

        var cls = GetClass(pm);
        if (cls == null)
        {
            reason = "You have no class yet. Choose one at the Talisman Shrine.";
            return false;
        }

        if (cls.Value != kind)
        {
            reason = $"That talisman belongs to the {ClassName(kind)} class. You are a {ClassName(cls.Value)}.";
            return false;
        }

        return true;
    }

    public static bool CanUse(Mobile m, TalismanKind kind) => CanUse(m, kind, out _);

    /// <summary>A mentor's borrowed try-out talisman works for anyone without a class yet.</summary>
    public static bool CanUse(Mobile m, AscendantTalisman t, out string reason)
    {
        if (t is Prologue.TrialTalisman && m is PlayerMobile pm && GetClass(pm) == null)
        {
            reason = null;
            return true;
        }

        return CanUse(m, t.Kind, out reason);
    }

    /// <summary>Whether the starter quest is done far enough to choose (when the quest is required).</summary>
    public static bool RequireQuest => ServerConfiguration.GetSetting("shard.classes.requireQuest", true);

    public static bool MayChoose(PlayerMobile pm, out string reason)
    {
        reason = null;
        if (GetClass(pm) != null)
        {
            reason = "You have already chosen your class.";
            return false;
        }

        if (RequireQuest && pm.AccessLevel < AccessLevel.GameMaster && !Prologue.StarterQuest.ReadyToChoose(pm))
        {
            reason = "Finish Kaelin's trial before you choose your class. Speak with Kaelin the scholar near the West Britain Bank.";
            return false;
        }

        return true;
    }

    // ------------------------------------------------------------------ choosing

    /// <summary>Makes the class permanent, raises the chosen skills and hands out the class talisman.</summary>
    public static bool Choose(PlayerMobile pm, TalismanKind kind, SkillName[] skills)
    {
        if (GetClass(pm) != null)
        {
            pm.SendMessage(0x22, "You have already chosen your class. It can't be changed.");
            return false;
        }

        if (!IsSelectable(kind))
        {
            pm.SendMessage(0x22, "That isn't a class you can choose.");
            return false;
        }

        SetClassFlag(pm, kind);
        foreach (var name in skills)
        {
            ShardData.SetFlag(pm, ClassSkillFlag + name); // remembered for the story's skill checks
        }

        foreach (var borrowed in Prologue.TrialTalisman.FindAll(pm))
        {
            borrowed.Delete();
        }

        var target = (int)Math.Round(StartSkill * 10);
        var raised = new List<string>();
        foreach (var name in skills)
        {
            var skill = pm.Skills[name];
            var gain = Math.Min(target, skill.CapFixedPoint) - skill.BaseFixedPoint;
            gain = Math.Min(gain, Trades.FreePoints(pm, skill));
            if (gain > 0)
            {
                skill.BaseFixedPoint += gain;
                raised.Add(SkillLabel(name));
            }
        }

        if (!OwnsTalisman(pm, kind))
        {
            var t = new AscendantTalisman(kind) { BoundTo = pm };
            TalismanSystem.GiveBearForm(t);
            pm.AddToBackpack(t);
        }

        BeastmasterPetToken.GiveOnce(pm); // Beastmasters start with a beast-bond token

        pm.SendMessage(0x8A5, $"You are now a {ClassName(kind)}. This choice is permanent.");
        if (raised.Count > 0)
        {
            pm.SendMessage(0x8A5, $"Your training begins: {string.Join(", ", raised)} start at {StartSkill:0}.");
        }

        pm.SendMessage(0x8A5,
            $"Your {TalismanDefs.Get(kind).Name} is in your backpack. Wear it in your talisman slot; it grows with you.");
        ApplyLook(pm);
        pm.FixedParticles(0x376A, 9, 32, 5030, EffectLayer.Waist);
        pm.PlaySound(0x1F7);
        Prologue.QuestTracker.Refresh(pm);
        return true;
    }

    public static bool OwnsTalisman(PlayerMobile pm, TalismanKind kind)
    {
        if (pm.Talisman is AscendantTalisman worn && worn.Kind == kind)
        {
            return true;
        }

        if (pm.Talisman is TalismanCodex wornCodex && wornCodex.FindKind(kind) != null)
        {
            return true;
        }

        if (pm.Backpack == null)
        {
            return false;
        }

        foreach (var t in pm.Backpack.FindItemsByType<AscendantTalisman>())
        {
            if (t.Kind == kind)
            {
                return true;
            }
        }

        foreach (var c in pm.Backpack.FindItemsByType<TalismanCodex>())
        {
            if (c.FindKind(kind) != null)
            {
                return true;
            }
        }

        return false;
    }

    // ------------------------------------------------------------------ login and staff command

    /// <summary>
    /// Characters from before classes existed: a character already using a talisman becomes that class.
    /// Everyone else is reminded to choose.
    /// </summary>
    [OnEvent(nameof(PlayerMobile.PlayerLoginEvent))]
    public static void OnLogin(PlayerMobile pm)
    {
        // Crafter is now a profession: characters who chose it pick a class again.
        if (GetClass(pm) is { } old && !IsSelectable(old))
        {
            SetClassFlag(pm, null);
            pm.SendMessage(0x8A5,
                "Crafting is now a profession every character has (type [profession). Your Crafter class has been " +
                "cleared: choose a new class at the Talisman Shrine in Kaelin's Sanctum.");
        }

        BeastmasterPetToken.GiveOnce(pm);

        if (GetClass(pm) == TalismanKind.Shapeshifter)
        {
            if (pm.Backpack != null)
            {
                foreach (var own in pm.Backpack.FindItemsByType<AscendantTalisman>())
                {
                    TalismanSystem.GiveBearForm(own);
                }
            }

            if (pm.Talisman is AscendantTalisman wornShifter)
            {
                TalismanSystem.GiveBearForm(wornShifter);
            }
        }

        if (!Enabled || pm.AccessLevel >= AccessLevel.GameMaster || GetClass(pm) != null)
        {
            ApplyLook(pm);
            return;
        }

        var worn = pm.Talisman switch
        {
            AscendantTalisman t => t,
            TalismanCodex c     => c.Active,
            _                   => null
        };

        if (worn != null && (worn.BoundTo == null || worn.BoundTo == pm))
        {
            SetClassFlag(pm, worn.Kind);
            ApplyLook(pm);
            pm.SendMessage(0x8A5,
                $"Talismans are now classes. You were using the {worn.Info.Name}, so you are now a {ClassName(worn.Kind)}. " +
                "Only talismans of your class work for you.");
            return;
        }

        ApplyLook(pm);

        if (!Prologue.StarterQuest.ReadyToChoose(pm))
        {
            return; // the starter quest greets them instead
        }

        pm.SendMessage(0x8A5, "You haven't chosen a class yet. Visit the Talisman Shrine at the West Britain Bank.");
    }

    public static void Configure()
    {
        CommandSystem.Register("MountSwap", AccessLevel.Administrator, e =>
        {
            var arg = e.Length > 0 ? e.GetString(0).ToLowerInvariant() : "";
            if (arg is not ("on" or "off"))
            {
                e.Mobile.SendMessage($"Mount swap is {(MountSwap ? "on" : "off")}. Usage: [mountswap on|off");
                return;
            }

            ServerConfiguration.SetSetting("shard.classes.mountSwap", arg == "on" ? "True" : "False");
            foreach (var ns in Server.Network.NetState.Instances)
            {
                if (ns.Mobile is PlayerMobile p)
                {
                    ApplyLook(p);
                }
            }

            e.Mobile.SendMessage(0x3F, arg == "on"
                ? "Mount swap on: riders show their normal body (for the stock client)."
                : "Mount swap off: riders keep their class look (needs the shard's own client build).");
        });

        CommandSystem.Register("ClassLook", AccessLevel.Player, e =>
        {
            if (e.Mobile is PlayerMobile pm)
            {
                ToggleClassLook(pm);
            }
        });

        CommandSystem.Register("Look", AccessLevel.Player, e =>
        {
            if (e.Mobile is PlayerMobile pm)
            {
                SetLook(pm, CurrentLook(pm) switch
                {
                    Look.Class => Look.Preclass,
                    Look.Preclass => Look.Gear,
                    _ => Look.Class
                });
            }
        });

        CommandSystem.Register("PreClass", AccessLevel.Player, e =>
        {
            if (e.Mobile is PlayerMobile pm)
            {
                TogglePreclassLook(pm);
            }
        });

        CommandSystem.Register("SetClass", AccessLevel.GameMaster, e =>
        {
            TalismanKind? kind = null;
            var arg = e.Length > 0 ? e.GetString(0) : "";
            if (!arg.Equals("none", StringComparison.OrdinalIgnoreCase))
            {
                if (!Enum.TryParse<TalismanKind>(arg, true, out var k))
                {
                    e.Mobile.SendMessage($"Usage: [SetClass <{string.Join("|", Enum.GetNames(typeof(TalismanKind)))}|none>");
                    return;
                }

                kind = k;
            }

            e.Mobile.SendMessage("Target the player.");
            e.Mobile.Target = new SetClassTarget(kind);
        });
    }

    private class SetClassTarget : Target
    {
        private readonly TalismanKind? _kind;

        public SetClassTarget(TalismanKind? kind) : base(-1, false, TargetFlags.None) => _kind = kind;

        protected override void OnTarget(Mobile from, object targeted)
        {
            if (targeted is not PlayerMobile pm)
            {
                from.SendMessage("That is not a player.");
                return;
            }

            SetClassFlag(pm, _kind);
            ApplyLook(pm);
            from.SendMessage(0x3F, _kind == null ? $"{pm.Name} has no class now." : $"{pm.Name} is now a {_kind}.");
        }
    }
}
