using System;
using System.Collections.Generic;
using ModernUO.CodeGeneratedEvents;
using ModernUO.Serialization;
using Server.Custom.Boosts;
using Server.Custom.Classes;
using Server.Gumps;
using Server.Items;
using Server.Mobiles;
using Server.Network;

namespace Server.Custom.Prologue;

/// <summary>
/// Shard custom: Virtue Errands, side quests that help you grow strong enough for the next story act.
/// Each of the eight Virtues has its town, and each town has an errand: hunt a kind of creature, or gather
/// something it needs. The errand grows harder with your story act. Turn it in inside that town for gold, a
/// skill gain boost and a Virtue Tome (+skill to one of your class skills). Three at a time; each can be done
/// again after a rest (shard.errands.cooldownMinutes, 120). [errands opens the list.
/// As in the Stranger's own quest to become the Avatar, finishing a town's errand once attains its Virtue, and all
/// Eight Virtues must be attained before Kaelin opens Act III (Exodus).
/// </summary>
public static class VirtueErrands
{
    public record Task(string Label, Type[] Types, int Count, bool Collect);

    public record Errand(string Virtue, string Town, string Title, string Lore, Task[] Tiers);

    public static readonly Errand[] All =
    {
        new("Honesty", "Moonglow", "The Lycaeum's Ink",
            "The scholars of the Lycaeum keep the truth written down, as Honesty asks of them. Since the Gem's " +
            "slivers returned, their ink fades from the page overnight. They brew it again from reagents, and they " +
            "never have enough.",
            new Task[]
            {
                new("black pearls", new[] { typeof(BlackPearl) }, 30, true),
                new("bloodmoss", new[] { typeof(Bloodmoss) }, 60, true),
                new("mandrake roots", new[] { typeof(MandrakeRoot) }, 100, true)
            }),
        new("Compassion", "Britain", "Bandages for the Poor",
            "Lord British's city is rich, but its poor sleep by the healers' door, hurt by the things that walk the " +
            "roads at night. Compassion asks only that you help. The healers need bandages, many of them.",
            new Task[]
            {
                new("bandages", new[] { typeof(Bandage) }, 30, true),
                new("bandages", new[] { typeof(Bandage) }, 60, true),
                new("bandages", new[] { typeof(Bandage) }, 100, true)
            }),
        new("Valor", "Jhelom", "The Warbands",
            "Jhelom's fighters live by Valor, and they say so loudly. Lately they say it in the taverns, while the " +
            "warbands grow bolder in the hills. Show them what Valor looks like.",
            new Task[]
            {
                new("orcs", new[] { typeof(Orc), typeof(OrcishMage), typeof(OrcCaptain) }, 12, false),
                new("trolls", new[] { typeof(Troll), typeof(FrostTroll) }, 8, false),
                new("ogre lords or cyclopes", new[] { typeof(OgreLord), typeof(Cyclops) }, 5, false)
            }),
        new("Justice", "Yew", "Wrongdoers of the Deep Forest",
            "Yew's court judges fairly, as Justice demands, but it can't judge those it can't catch. Bring the " +
            "forest's wrongdoers to an end, and the court will remember your name.",
            new Task[]
            {
                new("brigands", new[] { typeof(Brigand) }, 8, false),
                new("executioners", new[] { typeof(Executioner) }, 6, false),
                new("daemons", new[] { typeof(Daemon) }, 4, false)
            }),
        new("Sacrifice", "Minoc", "The Miners' Burden",
            "Minoc's miners give their lives to the mountains, and Sacrifice is their virtue. The mountains have " +
            "started giving back: stone that walks, and worse. Clear the passes so the miners can work.",
            new Task[]
            {
                new("earth elementals", new[] { typeof(EarthElemental) }, 6, false),
                new("stone gargoyles", new[] { typeof(StoneGargoyle) }, 5, false),
                new("titans", new[] { typeof(Titan) }, 3, false)
            }),
        new("Honor", "Trinsic", "The Paladins' Watch",
            "The paladins of Trinsic keep Honor, and they keep watch over the swamps to the south. Their numbers are " +
            "thin this year. Stand a watch with them.",
            new Task[]
            {
                new("lizardmen or ratmen", new[] { typeof(Lizardman), typeof(Ratman) }, 12, false),
                new("ophidian warriors", new[] { typeof(OphidianWarrior) }, 8, false),
                new("wyverns", new[] { typeof(Wyvern) }, 5, false)
            }),
        new("Spirituality", "Skara Brae", "Rest for the Restless",
            "Skara Brae remembers its dead, and Spirituality teaches that every soul deserves its rest. Some of " +
            "them aren't resting. The Gem's slivers keep them walking. Lay them down.",
            new Task[]
            {
                new("skeletons or zombies", new[] { typeof(Skeleton), typeof(Zombie) }, 15, false),
                new("wraiths, spectres or mummies", new[] { typeof(Wraith), typeof(Spectre), typeof(Mummy) }, 10, false),
                new("liches or bone knights", new[] { typeof(Lich), typeof(LichLord), typeof(BoneKnight), typeof(SkeletalKnight) }, 6, false)
            }),
        new("Humility", "Magincia", "Fish for the Humble",
            "Magincia was once destroyed for its pride, and the people who rebuilt it live humbly. They ask for " +
            "nothing, which is why no one gives them anything. Bring fish for their tables.",
            new Task[]
            {
                new("fish", new[] { typeof(Fish) }, 20, true),
                new("fish", new[] { typeof(Fish) }, 40, true),
                new("fish", new[] { typeof(Fish) }, 60, true)
            })
    };

    public const int MaxActive = 3;
    private static readonly int[] _gold = { 600, 1500, 3000 };
    private static readonly double[] _tome = { 1.0, 1.5, 2.0 };

    private static int CooldownMinutes => ServerConfiguration.GetSetting("shard.errands.cooldownMinutes", 120);

    public class Active
    {
        public int Tier;
        public int Count;
    }

    private class Player
    {
        public readonly Dictionary<int, Active> Active = new();
        public readonly Dictionary<int, DateTime> Rest = new();
        public readonly HashSet<int> Attained = new();
    }

    private class ErrandsPersistence : GenericPersistence
    {
        public ErrandsPersistence() : base("ShardVirtueErrands", 10)
        {
        }

        public override void Serialize(IGenericWriter writer) => VirtueErrands.Serialize(writer);

        public override void Deserialize(IGenericReader reader) => VirtueErrands.Deserialize(reader);
    }

    private static ErrandsPersistence _persistence;

    public static bool IsAttained(PlayerMobile pm, int index) => Of(pm).Attained.Contains(index);

    public static int AttainedCount(PlayerMobile pm) => Of(pm).Attained.Count;

    public static bool AllAttained(PlayerMobile pm) => AttainedCount(pm) >= All.Length;

    public static string Missing(PlayerMobile pm)
    {
        var list = new List<string>();
        for (var i = 0; i < All.Length; i++)
        {
            if (!IsAttained(pm, i))
            {
                list.Add($"{All[i].Virtue} ({All[i].Town})");
            }
        }

        return string.Join(", ", list);
    }

    private static readonly Dictionary<PlayerMobile, Player> _players = new();

    // Character travel (Custom/Travel/CharacterTravel.cs).
    internal static void RegisterTravelVirtues() => Server.Custom.Travel.CharacterTravel.Register("virtues", pm =>
    {
        if (!_players.TryGetValue(pm, out var p))
        {
            return null;
        }

        var active = new System.Text.Json.Nodes.JsonObject();
        foreach (var (k, a) in p.Active)
        {
            active[k.ToString()] = new System.Text.Json.Nodes.JsonArray(a.Tier, a.Count);
        }

        var rest = new System.Text.Json.Nodes.JsonObject();
        foreach (var (k, t) in p.Rest)
        {
            rest[k.ToString()] = t.Ticks;
        }

        var attained = new System.Text.Json.Nodes.JsonArray();
        foreach (var v in p.Attained)
        {
            attained.Add(v);
        }

        return new System.Text.Json.Nodes.JsonObject { ["active"] = active, ["rest"] = rest, ["attained"] = attained };
    }, (pm, n) =>
    {
        _players.Remove(pm);
        if (n is not System.Text.Json.Nodes.JsonObject o)
        {
            return;
        }

        var p = new Player();
        if (o["active"] is System.Text.Json.Nodes.JsonObject active)
        {
            foreach (var (k, v) in active)
            {
                if (int.TryParse(k, out var key) && v is System.Text.Json.Nodes.JsonArray a)
                {
                    p.Active[key] = new Active { Tier = (int)a[0], Count = (int)a[1] };
                }
            }
        }

        if (o["rest"] is System.Text.Json.Nodes.JsonObject rest)
        {
            foreach (var (k, v) in rest)
            {
                if (int.TryParse(k, out var key) && v != null)
                {
                    p.Rest[key] = new DateTime((long)v);
                }
            }
        }

        if (o["attained"] is System.Text.Json.Nodes.JsonArray att)
        {
            foreach (var v in att)
            {
                p.Attained.Add((int)v);
            }
        }

        _players[pm] = p;
    });

    public static void Configure()
    {
        _persistence = new ErrandsPersistence();
        CommandSystem.Register("Errands", AccessLevel.Player, e =>
        {
            if (e.Mobile is PlayerMobile pm)
            {
                pm.SendGump(new VirtueErrandsGump(pm));
            }
        });
    }

    private static Player Of(PlayerMobile pm)
    {
        if (!_players.TryGetValue(pm, out var p))
        {
            _players[pm] = p = new Player();
        }

        return p;
    }

    /// <summary>Errands grow with the story: the act you're on (or the last, once all are done).</summary>
    public static int TierFor(PlayerMobile pm) => Math.Clamp(StoryQuests.CurrentActIndex(pm), 0, 2);

    public static Active ActiveOf(PlayerMobile pm, int index) => Of(pm).Active.GetValueOrDefault(index);

    public static int ActiveCount(PlayerMobile pm) => Of(pm).Active.Count;

    public static TimeSpan RestLeft(PlayerMobile pm, int index) =>
        Of(pm).Rest.TryGetValue(index, out var until) && until > Core.Now ? until - Core.Now : TimeSpan.Zero;

    public static int Progress(PlayerMobile pm, int index)
    {
        var a = ActiveOf(pm, index);
        if (a == null)
        {
            return 0;
        }

        var task = All[index].Tiers[a.Tier];
        return task.Collect ? Math.Min(task.Count, CountCarried(pm, task)) : Math.Min(task.Count, a.Count);
    }

    public static bool Done(PlayerMobile pm, int index) =>
        ActiveOf(pm, index) is { } a && Progress(pm, index) >= All[index].Tiers[a.Tier].Count;

    public static void Accept(PlayerMobile pm, int index)
    {
        var p = Of(pm);
        if (p.Active.ContainsKey(index))
        {
            return;
        }

        if (p.Active.Count >= MaxActive)
        {
            pm.SendMessage(0x22, $"You can carry {MaxActive} errands at a time. Finish or drop one first.");
            return;
        }

        var rest = RestLeft(pm, index);
        if (rest > TimeSpan.Zero)
        {
            pm.SendMessage(0x22, $"{All[index].Town} has no new need yet. Come back in {Math.Ceiling(rest.TotalMinutes)} minutes.");
            return;
        }

        var tier = TierFor(pm);
        p.Active[index] = new Active { Tier = tier };
        var e = All[index];
        var t = e.Tiers[tier];
        pm.SendMessage(0x8A5, $"{e.Title} ({e.Virtue}): {(t.Collect ? "gather" : "slay")} {t.Count} {t.Label}, then return to {e.Town}.");
    }

    public static void Drop(PlayerMobile pm, int index)
    {
        if (Of(pm).Active.Remove(index))
        {
            pm.SendMessage($"You set aside {All[index].Title}.");
        }
    }

    public static void TurnIn(PlayerMobile pm, int index)
    {
        var a = ActiveOf(pm, index);
        if (a == null)
        {
            return;
        }

        var e = All[index];
        var task = e.Tiers[a.Tier];
        if (!Done(pm, index))
        {
            pm.SendMessage(0x22, $"Not yet: {Progress(pm, index)}/{task.Count} {task.Label}.");
            return;
        }

        if (!pm.Region.IsPartOf(e.Town))
        {
            pm.SendMessage(0x22, $"Bring it to {e.Town}: the people there are waiting for you.");
            return;
        }

        if (task.Collect && !Consume(pm, task))
        {
            pm.SendMessage(0x22, $"You need {task.Count} {task.Label} in your pack.");
            return;
        }

        var p = Of(pm);
        p.Active.Remove(index);
        p.Rest[index] = Core.Now + TimeSpan.FromMinutes(CooldownMinutes);
        var firstTime = p.Attained.Add(index);

        Banker.Deposit(pm, _gold[a.Tier]);
        pm.AddToBackpack(new BoostScroll(BoostType.SkillGain, 30));
        pm.AddToBackpack(new VirtueTome(e.Virtue, _tome[a.Tier]));
        pm.FixedParticles(0x376A, 9, 32, 5030, EffectLayer.Waist);
        pm.PlaySound(0x5B5);
        pm.SendMessage(0x8A5,
            $"{e.Town} thanks you, in the name of {e.Virtue}. {_gold[a.Tier]:N0} gold is in your bank, and you're " +
            $"given a skill gain scroll and a Tome of {e.Virtue} (+{_tome[a.Tier]:0.0} to a class skill).");

        if (firstTime)
        {
            pm.SendMessage(0x8A5, p.Attained.Count >= All.Length
                ? "You have attained all Eight Virtues, as the Stranger once did. Kaelin will want to hear of it."
                : $"You have attained {e.Virtue} ({p.Attained.Count}/{All.Length} Virtues).");
            pm.FixedParticles(0x373A, 10, 15, 5018, EffectLayer.Head);
        }
    }

    private static bool Matches(Task task, Type type)
    {
        foreach (var t in task.Types)
        {
            if (t.IsAssignableFrom(type))
            {
                return true;
            }
        }

        return false;
    }

    private static int CountCarried(PlayerMobile pm, Task task)
    {
        if (pm.Backpack == null)
        {
            return 0;
        }

        var n = 0;
        foreach (var item in pm.Backpack.FindItemsByType<Item>())
        {
            if (Matches(task, item.GetType()))
            {
                n += item.Amount;
            }
        }

        return n;
    }

    private static bool Consume(PlayerMobile pm, Task task)
    {
        if (CountCarried(pm, task) < task.Count)
        {
            return false;
        }

        var left = task.Count;
        foreach (var item in pm.Backpack.FindItemsByType<Item>())
        {
            if (left <= 0)
            {
                break;
            }

            if (!Matches(task, item.GetType()))
            {
                continue;
            }

            if (item.Amount > left)
            {
                item.Amount -= left;
                left = 0;
            }
            else
            {
                left -= item.Amount;
                item.Delete();
            }
        }

        return true;
    }

    /// <summary>ShardDeathEvents: a kill counts for every player with looting rights who has a matching hunt.</summary>
    public static void OnCreatureDeath(BaseCreature bc, List<DamageStore> rights)
    {
        if (bc.Controlled || bc.Summoned || rights == null)
        {
            return;
        }

        foreach (var ds in rights)
        {
            if (!ds.m_HasRight || ds.m_Mobile is not PlayerMobile pm || !_players.TryGetValue(pm, out var p))
            {
                continue;
            }

            foreach (var (index, a) in p.Active)
            {
                var e = All[index];
                var task = e.Tiers[a.Tier];
                if (task.Collect || a.Count >= task.Count || !Matches(task, bc.GetType()))
                {
                    continue;
                }

                a.Count++;
                pm.SendMessage(0x8A5, a.Count >= task.Count
                    ? $"{e.Title}: done! Return to {e.Town}."
                    : $"{e.Title}: {a.Count}/{task.Count} {task.Label}.");
            }
        }
    }

    // ------------------------------------------------------------------ saving

    private static void Serialize(IGenericWriter writer)
    {
        writer.WriteEncodedInt(1);
        var live = new List<(PlayerMobile, Player)>();
        foreach (var (pm, p) in _players)
        {
            if (!pm.Deleted)
            {
                live.Add((pm, p));
            }
        }

        writer.WriteEncodedInt(live.Count);
        foreach (var (pm, p) in live)
        {
            writer.Write(pm);
            writer.WriteEncodedInt(p.Active.Count);
            foreach (var (i, a) in p.Active)
            {
                writer.WriteEncodedInt(i);
                writer.WriteEncodedInt(a.Tier);
                writer.WriteEncodedInt(a.Count);
            }

            writer.WriteEncodedInt(p.Rest.Count);
            foreach (var (i, until) in p.Rest)
            {
                writer.WriteEncodedInt(i);
                writer.Write(until);
            }

            writer.WriteEncodedInt(p.Attained.Count);
            foreach (var i in p.Attained)
            {
                writer.WriteEncodedInt(i);
            }
        }
    }

    private static void Deserialize(IGenericReader reader)
    {
        var version = reader.ReadEncodedInt();
        var count = reader.ReadEncodedInt();
        for (var n = 0; n < count; n++)
        {
            var pm = reader.ReadEntity<PlayerMobile>();
            var p = new Player();
            var active = reader.ReadEncodedInt();
            for (var i = 0; i < active; i++)
            {
                var index = reader.ReadEncodedInt();
                var a = new Active { Tier = reader.ReadEncodedInt(), Count = reader.ReadEncodedInt() };
                if (index < All.Length)
                {
                    p.Active[index] = a;
                }
            }

            var rest = reader.ReadEncodedInt();
            for (var i = 0; i < rest; i++)
            {
                var index = reader.ReadEncodedInt();
                p.Rest[index] = reader.ReadDateTime();
            }

            if (version >= 1)
            {
                var attained = reader.ReadEncodedInt();
                for (var i = 0; i < attained; i++)
                {
                    p.Attained.Add(reader.ReadEncodedInt());
                }
            }

            if (pm != null)
            {
                _players[pm] = p;
            }
        }
    }

    [OnEvent(nameof(PlayerMobile.PlayerDeletedEvent))]
    public static void OnPlayerDeleted(Mobile m)
    {
        if (m is PlayerMobile pm)
        {
            _players.Remove(pm);
        }
    }
}

/// <summary>[errands: the eight Virtue Errands, with Accept / Turn in / Drop and the lore behind each.</summary>
public class VirtueErrandsGump : DynamicGump
{
    private readonly PlayerMobile _pm;
    private readonly int _details;

    public override bool Singleton => true;

    public VirtueErrandsGump(PlayerMobile pm, int details = -1) : base(80, 60)
    {
        _pm = pm;
        _details = details;
    }

    protected override void BuildLayout(ref DynamicGumpBuilder b)
    {
        const int width = 520;
        var extra = _details >= 0 ? 110 : 0;
        var height = 116 + VirtueErrands.All.Length * 40 + extra;
        var tier = VirtueErrands.TierFor(_pm);

        b.AddPage();
        b.AddBackground(0, 0, width, height, 9270);
        b.AddAlphaRegion(8, 8, width - 16, height - 16);
        b.AddHtml(15, 12, width - 30, 20, "<BASEFONT COLOR=#FFD700><B>Virtue Errands</B></BASEFONT>");
        b.AddHtml(250, 12, width - 265, 20,
            $"<DIV ALIGN=RIGHT><BASEFONT COLOR=#66CCFF>Virtues attained: {VirtueErrands.AttainedCount(_pm)}/{VirtueErrands.All.Length}</BASEFONT></DIV>");
        b.AddHtml(15, 32, width - 30, 40,
            $"<BASEFONT COLOR=#AAAAAA>The towns of the Eight Virtues need help, and helping them makes you stronger. " +
            $"Up to {VirtueErrands.MaxActive} at a time; turn each in inside its town. Errands grow with your story act " +
            $"(now: {(tier + 1) switch { 1 => "I", 2 => "II", _ => "III" }}). All eight must be attained before Act III.</BASEFONT>");

        var y = 76;
        for (var i = 0; i < VirtueErrands.All.Length; i++)
        {
            var e = VirtueErrands.All[i];
            var a = VirtueErrands.ActiveOf(_pm, i);
            var task = e.Tiers[a?.Tier ?? tier];

            b.AddButton(15, y, 0xFB7, 0xFB9, 300 + i); // details
            var mark = VirtueErrands.IsAttained(_pm, i) ? "<BASEFONT COLOR=#FFD700> ✦</BASEFONT>" : "";
            b.AddHtml(48, y, 250, 20, $"<BASEFONT COLOR=#66CCFF><B>{e.Virtue}</B></BASEFONT>{mark}<BASEFONT COLOR=#FFFFFF> · {e.Title}</BASEFONT>");
            var what = $"{(task.Collect ? "Gather" : "Slay")} {task.Count} {task.Label} · {e.Town}";

            string status;
            if (a != null)
            {
                var done = VirtueErrands.Done(_pm, i);
                status = done
                    ? $"<BASEFONT COLOR=#66FF66>Done: return to {e.Town}</BASEFONT>"
                    : $"<BASEFONT COLOR=#FFFFAA>{VirtueErrands.Progress(_pm, i)}/{task.Count}</BASEFONT>";
                b.AddButton(380, y, 0xFA5, 0xFA7, 100 + i);
                b.AddHtml(413, y + 1, 50, 20, $"<BASEFONT COLOR=#FFFFFF>{(done ? "Turn in" : "Check")}</BASEFONT>");
                b.AddButton(465, y, 0xFB1, 0xFB3, 200 + i);
            }
            else if (VirtueErrands.RestLeft(_pm, i) is var rest && rest > TimeSpan.Zero)
            {
                status = $"<BASEFONT COLOR=#888888>{e.Town} rests: {Math.Ceiling(rest.TotalMinutes)} min</BASEFONT>";
            }
            else
            {
                status = "<BASEFONT COLOR=#BBBBBB>Available</BASEFONT>";
                b.AddButton(380, y, 0xFA8, 0xFAA, 1 + i);
                b.AddHtml(413, y + 1, 60, 20, "<BASEFONT COLOR=#FFFFFF>Accept</BASEFONT>");
            }

            b.AddHtml(48, y + 18, 330, 20, $"<BASEFONT COLOR=#AAAAAA>{what}</BASEFONT>");
            b.AddHtml(250, y + 18, 125, 20, $"<DIV ALIGN=RIGHT>{status}</DIV>");
            y += 40;
        }

        b.AddButton(width - 150, height - 30, 0xFAB, 0xFAD, 900);
        b.AddHtml(width - 118, height - 29, 110, 20, "<BASEFONT COLOR=#AAAAAA>Classic virtues</BASEFONT>");

        if (_details >= 0)
        {
            var e = VirtueErrands.All[_details];
            b.AddImageTiled(15, y + 2, width - 30, 1, 0x2488);
            b.AddHtml(15, y + 8, width - 30, 100,
                $"<BASEFONT COLOR=#66CCFF><B>{e.Virtue}: {e.Title}</B></BASEFONT><BR><BASEFONT COLOR=#DDDDDD>{e.Lore}</BASEFONT>",
                background: false, scrollbar: true);
        }
    }

    public override void OnResponse(NetState state, in RelayInfo info)
    {
        var id = info.ButtonID;
        if (id == 0)
        {
            return;
        }

        if (id == 900)
        {
            Server.Engines.Virtues.VirtueGump.OpenClassic(_pm);
            return;
        }

        var count = VirtueErrands.All.Length;
        var details = _details;
        if (id >= 1 && id <= count)
        {
            VirtueErrands.Accept(_pm, id - 1);
        }
        else if (id >= 100 && id < 100 + count)
        {
            VirtueErrands.TurnIn(_pm, id - 100);
        }
        else if (id >= 200 && id < 200 + count)
        {
            VirtueErrands.Drop(_pm, id - 200);
        }
        else if (id >= 300 && id < 300 + count)
        {
            details = details == id - 300 ? -1 : id - 300;
        }

        _pm.SendGump(new VirtueErrandsGump(_pm, details));
    }
}

/// <summary>A Virtue Errand reward: read it to add skill to one of your class skills (up to the skill's cap).</summary>
[SerializationGenerator(0, false)]
public partial class VirtueTome : Item
{
    [SerializableField(0)]
    private string _virtue;

    [SerializableField(1)]
    private double _points;

    [Constructible(AccessLevel.GameMaster)]
    public VirtueTome() : this("Valor", 1.0)
    {
    }

    public VirtueTome(string virtue, double points) : base(0x0FF4)
    {
        _virtue = virtue;
        _points = points;
        Name = $"a Tome of {virtue} (+{points:0.0} skill)";
        Hue = 0x8A5;
        Weight = 1.0;
    }

    public override void OnDoubleClick(Mobile from)
    {
        if (from is not PlayerMobile pm || !IsChildOf(pm.Backpack))
        {
            from.SendLocalizedMessage(1042001); // That must be in your pack for you to use it.
            return;
        }

        pm.SendGump(new VirtueTomeGump(pm, this));
    }

    public void Study(PlayerMobile pm, SkillName name)
    {
        if (Deleted || !IsChildOf(pm.Backpack))
        {
            return;
        }

        var skill = pm.Skills[name];
        var want = Math.Min((int)Math.Round(_points * 10), skill.CapFixedPoint - skill.BaseFixedPoint);
        if (skill.Lock != SkillLock.Up)
        {
            pm.SendMessage(0x22, $"{skill.Name} is set not to rise: click its arrow in your skills window to point it up first.");
            return;
        }

        // Room in the skill's own pool (combat 700 / profession 300), plus what skills set to go down in that
        // pool can give up, like a normal gain. (It used to count trades against the combat cap.)
        var free = Trades.FreePoints(pm, skill);
        var fromDown = 0;
        foreach (var other in pm.Skills)
        {
            if (other != skill && other.Lock == SkillLock.Down && Trades.SamePool(other, skill))
            {
                fromDown += other.BaseFixedPoint;
            }
        }

        var gain = Math.Min(want, free + fromDown);
        if (gain <= 0)
        {
            pm.SendMessage(0x22, want <= 0
                ? $"{skill.Name} is already at its cap."
                : $"Your skills are at their total cap: set a skill you don't need to go down (its arrow) to make room for {skill.Name}.");
            return;
        }

        // Take what the pool can't hold from the skills set to go down.
        var needed = gain - free;
        foreach (var other in pm.Skills)
        {
            if (needed <= 0)
            {
                break;
            }

            if (other != skill && other.Lock == SkillLock.Down && Trades.SamePool(other, skill) && other.BaseFixedPoint > 0)
            {
                var take = Math.Min(needed, other.BaseFixedPoint);
                other.BaseFixedPoint -= take;
                needed -= take;
            }
        }

        skill.BaseFixedPoint += gain;
        pm.SendMessage(0x8A5, $"You study the Tome of {_virtue}: {skill.Name} +{gain / 10.0:0.0}.");
        pm.FixedParticles(0x375A, 9, 20, 5016, EffectLayer.Waist);
        pm.PlaySound(0x1F5);
        Delete();
    }
}

public class VirtueTomeGump : DynamicGump
{
    private readonly PlayerMobile _pm;
    private readonly VirtueTome _tome;
    private readonly List<SkillName> _skills;

    public VirtueTomeGump(PlayerMobile pm, VirtueTome tome) : base(120, 100)
    {
        _pm = pm;
        _tome = tome;
        _skills = ShardClasses.ClassSkills(pm);
    }

    protected override void BuildLayout(ref DynamicGumpBuilder b)
    {
        var height = 60 + _skills.Count * 24;
        b.AddPage();
        b.AddBackground(0, 0, 280, height, 9270);
        b.AddAlphaRegion(8, 8, 264, height - 16);
        b.AddHtml(15, 12, 250, 20, "<BASEFONT COLOR=#FFD700><B>Which skill will you study?</B></BASEFONT>");
        var y = 38;
        for (var i = 0; i < _skills.Count; i++)
        {
            var s = _pm.Skills[_skills[i]];
            b.AddButton(15, y, 0xFA5, 0xFA7, 1 + i);
            b.AddHtml(48, y + 1, 220, 20, $"<BASEFONT COLOR=#FFFFFF>{s.Name}</BASEFONT><BASEFONT COLOR=#AAAAAA> ({s.Base:0.0})</BASEFONT>");
            y += 24;
        }
    }

    public override void OnResponse(NetState state, in RelayInfo info)
    {
        var i = info.ButtonID - 1;
        if (i >= 0 && i < _skills.Count)
        {
            _tome.Study(_pm, _skills[i]);
        }
    }
}
