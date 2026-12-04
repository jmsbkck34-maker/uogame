using System;
using System.Collections.Generic;
using ModernUO.Serialization;
using Server.Custom.Classes;
using Server.Custom.Talismans;
using Server.Gumps;
using Server.Items;
using Server.Mobiles;
using Server.Network;

namespace Server.Custom.Prologue;

// ====================================================================== placement and map pins

/// <summary>
/// Places the prologue NPCs where they belong: Kaelin beside the West Britain Bank (where new
/// characters arrive), Tobias at the Britain blacksmith, and each class mentor at the matching Britain
/// shop. Missing NPCs are put back and misplaced ones are moved when the server starts.
/// [BuildPrologue deletes and re-places them all.
/// It also writes ClientData/shard-markers.csv (world map pins for ClassicUO), which the client
/// package copies to ClassicUO/Data/Client.
/// </summary>
public static class PrologueCamp
{
    public record Spot(Point3D Location, string Place);

    public static readonly Spot Kaelin = new(KaelinSanctum.KaelinSpot, "Kaelin's Sanctum");
    public static readonly Spot Artisan = new(new Point3D(1419, 1547, 30), "Britain Blacksmith");

    public static Spot Mentor(TalismanKind kind) => kind switch
    {
        TalismanKind.Archmage => new Spot(new Point3D(1486, 1550, 30), "Britain Mage guild"),
        TalismanKind.Bulwark  => new Spot(new Point3D(1448, 1647, 10), "Britain Armorer"),
        TalismanKind.Warlord  => new Spot(new Point3D(1482, 1584, 20), "Britain Weaponsmith"),
        TalismanKind.Hunter   => new Spot(new Point3D(1471, 1578, 20), "Britain Bowyer"),
        TalismanKind.Cleric   => new Spot(new Point3D(1472, 1611, 20), "Britain Healer"),
        TalismanKind.Bard     => new Spot(new Point3D(1456, 1557, 30), "Britain Bard guild"),
        TalismanKind.Beastmaster => new Spot(new Point3D(1511, 1543, 25), "Britain stables"),
        TalismanKind.Summoner => new Spot(new Point3D(1591, 1654, 10), "east Britain mage shop"),
        TalismanKind.Crafter  => new Spot(new Point3D(1423, 1654, 10), "Britain Tinker guild"),
        TalismanKind.Shapeshifter => new Spot(new Point3D(1389, 1655, 30), "west Britain stables"),
        _                     => new Spot(new Point3D(1499, 1659, 27), "Britain Alchemist")
    };

    public static string MarkerFile => System.IO.Path.Combine(Core.BaseDirectory, "ClientData", "shard-markers.csv");

    public static void Initialize()
    {
        EventSink.ServerStarted += () =>
        {
            Place(false);
            Timer.DelayCall(TimeSpan.FromSeconds(5), WriteMarkers); // after the shrine has placed itself
        };

        CommandSystem.Register("BuildPrologue", AccessLevel.Developer, e =>
        {
            Place(true);
            ArtisanPlacement.Place();
            WriteMarkers();
            e.Mobile.SendMessage(0x3F, "Prologue NPCs re-placed: Kaelin at the bank, Tobias at the blacksmith, mentors at their shops.");
        });
    }

    public static Point3D ArrivalSpot() => FindSpot(Map.Felucca, KaelinSanctum.ArrivalSpot, 3);

    private static void Place(bool rebuild)
    {
        var map = Map.Felucca;
        var existing = new List<Mobile>();
        foreach (var m in World.Mobiles.Values)
        {
            if (m is KaelinScholar or ClassMentor || m.GetType() == typeof(GuildArtisan) && m.Name == "Tobias")
            {
                existing.Add(m);
            }
        }

        if (rebuild)
        {
            foreach (var m in existing)
            {
                m.Delete();
            }

            existing.Clear();
        }

        Ensure(existing.Find(m => m is KaelinScholar), () => new KaelinScholar(), Kaelin.Location, map);
        // Tobias, the Britain smith (the other artisans are placed by ArtisanPlacement).
        Ensure(existing.Find(m => m.GetType() == typeof(GuildArtisan) && m.Name == "Tobias"), () => new GuildArtisan(), Artisan.Location, map);
        foreach (var info in TalismanDefs.Talismans)
        {
            var kind = info.Kind;
            Ensure(existing.Find(m => m is ClassMentor cm && cm.Kind == kind), () => new ClassMentor(kind), Mentor(kind).Location, map);
        }
    }

    /// <summary>Creates the NPC if missing, or moves it if it stands somewhere else.</summary>
    private static void Ensure(Mobile npc, Func<BaseCreature> create, Point3D p, Map map)
    {
        if (npc != null && npc.Map == map && npc.InRange(p, 3))
        {
            return;
        }

        var spot = FindSpot(map, p, 3);
        var bc = npc as BaseCreature ?? create();
        bc.Home = spot;
        bc.RangeHome = 0;
        bc.Direction = Direction.South;
        bc.MoveToWorld(spot, map);
    }

    /// <summary>A free tile near p: first at p's own height (floors inside buildings), then at ground level.</summary>
    public static Point3D FindSpot(Map map, Point3D p, int range)
    {
        for (var r = 0; r <= range; r++)
        {
            for (var dx = -r; dx <= r; dx++)
            {
                for (var dy = -r; dy <= r; dy++)
                {
                    var x = p.X + dx;
                    var y = p.Y + dy;
                    if (map.CanSpawnMobile(x, y, p.Z))
                    {
                        return new Point3D(x, y, p.Z);
                    }

                    var z = map.GetAverageZ(x, y);
                    if (map.CanSpawnMobile(x, y, z))
                    {
                        return new Point3D(x, y, z);
                    }
                }
            }
        }

        return p;
    }

    /// <summary>
    /// World map pins in ClassicUO's marker format (x,y,map,name,icon,color,zoom), at the spots where
    /// the NPCs actually stand.
    /// </summary>
    public static void WriteMarkers()
    {
        var lines = new List<string> { "# Shard quest locations. Written by the server (PrologueCamp); do not edit." };

        void Pin(Point3D p, string name, string color) => lines.Add($"{p.X},{p.Y},0,{name},,{color},3");

        foreach (var m in World.Mobiles.Values)
        {
            if (m.Map != Map.Felucca)
            {
                continue;
            }

            switch (m)
            {
                case GuildArtisan ga:
                    Pin(m.Location, $"{ga.Name} - {ga.Title} (commissions)", "yellow");
                    break;
                case ClassMentor { Kind: TalismanKind.Crafter } cm:
                    Pin(m.Location, $"{cm.Name} - crafting profession", "yellow");
                    break;
                case ClassMentor cm:
                    Pin(m.Location, $"{cm.Name} - {cm.Kind} mentor", "purple");
                    break;
            }
        }

        // Kaelin and the shrine are in the Sanctum (off the map); pin the gate that leads there.
        foreach (var item in World.Items.Values)
        {
            if (item is Dungeons.ShardPortal { Label: KaelinSanctum.GateLabel } gate && gate.Map == Map.Felucca)
            {
                Pin(gate.Location, "Gate to Kaelin's Sanctum (Kaelin, Talisman Shrine)", "green");
            }
        }

        try
        {
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(MarkerFile)!);
            System.IO.File.WriteAllLines(MarkerFile, lines);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Shard: could not write {MarkerFile}: {ex.Message}");
        }
    }
}

// ====================================================================== NPC base

/// <summary>A friendly, invulnerable NPC who stands in one place.</summary>
[SerializationGenerator(0, false)]
public abstract partial class PrologueNpc : BaseCreature
{
    protected PrologueNpc(string name, string title, int body = 0x191) : base(AIType.AI_Animal, FightMode.None)
    {
        InitStats(80, 80, 80);
        Body = body;
        Female = body == 0x191;
        Name = name;
        Title = title;
        Hue = Race.Human.RandomSkinHue();
        Blessed = true;
        CantWalk = true;
        Utility.AssignRandomHair(this);
    }

    public override bool ClickTitle => true;
    public override bool CanTeach => false;

    public override void OnDoubleClick(Mobile from)
    {
        if (from is PlayerMobile pm && pm.InRange(this, 4))
        {
            Talk(pm);
        }
    }

    protected abstract void Talk(PlayerMobile pm);
}

// ====================================================================== Kaelin

/// <summary>Kaelin, the Lycaeum scholar who guides new Shardwalkers through the prologue.</summary>
[SerializationGenerator(0, false)]
public partial class KaelinScholar : PrologueNpc
{
    public const int ModelBody = 1080; // mage-b, the teal scholar with a book (tools/animforge/models)

    [Constructible(AccessLevel.Developer)]
    public KaelinScholar() : base("Kaelin", "the Lycaeum scholar", 0x190)
    {
        Body = ModelBody;
        Hue = 0; // a drawn model: a skin hue would tint all of it
        AddItem(new Robe(0x4F2));
        AddItem(new Sandals());
        AddItem(new Spellbook());
    }

    [AfterDeserialization]
    private void AfterDeserialization()
    {
        Body = ModelBody;
        Female = false;
        Hue = 0;
    }

    protected override void Talk(PlayerMobile pm) => pm.SendGump(new KaelinGump(pm, this));
}

public class KaelinGump : DynamicGump
{
    private readonly PlayerMobile _pm;
    private readonly KaelinScholar _kaelin;

    public override bool Singleton => true;

    public KaelinGump(PlayerMobile pm, KaelinScholar kaelin) : base(80, 60)
    {
        _pm = pm;
        _kaelin = kaelin;
    }

    private string Text(out string button)
    {
        button = null;
        var step = StarterQuest.StepOf(_pm);
        switch (step)
        {
            case PrologueStep.Arrive:
                button = "I'll help";
                return "You came through the red moongate, didn't you? I saw it flicker.<BR><BR>" +
                       "Listen. Mondain is dead. The Stranger shattered his Gem of Immortality, and when it broke, " +
                       "the world broke with it into countless shards. This is one of them. Most folk never notice. " +
                       "But you crossed between shards and kept your mind. That makes you a <B>Shardwalker</B>.<BR><BR>" +
                       "Shards of the Gem are still loose in this world, and Mondain's creatures are still twisted by them. " +
                       "I need someone who can walk between worlds. First, take this letter to Tobias, the Guild Artisan, at the " +
                       "Britain blacksmith. The red gate here leads to Britain, and the runebook I'll give you leads back. " +
                       "He'll make your gear, so you never need to swing a smith's hammer unless you want to.";
            case PrologueStep.Letter:
                button = "Lost the letter?";
                return "Take my letter to Tobias, the Guild Artisan, at the Britain blacksmith in the north of the city. Drop it on him. " +
                       "He's pinned on your world map.";
            case PrologueStep.Hunt:
                return "Good. Now show me you can survive out there. Slay creatures in the wilds outside town: " +
                       $"{StarterQuest.Objective(_pm)}<BR><BR>Britain's shops and your [shop have anything you need.";
            case PrologueStep.Mentors:
                return "You've done well. The class mentors have come to Britain, each a keeper of a sliver of the Gem: " +
                       "Mariah at the Mage guild (Archmage), Dupre at the Armorer (Bulwark), Geoffrey at the Weaponsmith (Warlord), " +
                       "Shamino at the Bowyer (Hunter), Raven at the Alchemist (Assassin), Sister Ellara at the Healer (Cleric), " +
                       "Iolo at the Bard guild (Bard), Wyll at the north stables (Beastmaster), Morwen at the east mage shop (Summoner) " +
                       "and Thessaly at the west stables (Shapeshifter). They're all pinned on your world map. " +
                       "(Hilde at the Tinker guild teaches the crafting profession, which everyone has whatever their class.) " +
                       "Speak with each of them. They'll each lend you a sliver to try for a few minutes. " +
                       "Choose with care: the sliver you finally bind will be yours forever.";
            case PrologueStep.Trial:
                button = "Give me the shard";
                return "One last test. This is a raw shard of Mondain's Gem. Out in the wilds, away from the town guards, " +
                       "use it. Its call will draw out the <B>Gem-Twisted Chieftain</B>, a lizardman Mondain bent to his will " +
                       "long ago, still drunk on the Gem's power. Slay it, and the shard's corruption breaks.";
            case PrologueStep.Choose when ShardClasses.GetClass(_pm) == null:
                return "You've done it. Now touch the <B>Talisman Shrine</B>, the red crystal beside me, and choose your class. " +
                       "Take your time. Once the sliver binds to you, it never lets go.";
            case PrologueStep.Choose:
                button = "Claim your reward";
                return $"So you walk the path of the {ShardClasses.GetClass(_pm)}. It suits you.<BR><BR>" +
                       "Here is something for your trouble. And Shardwalker... the chieftain wasn't alone. Mondain's old " +
                       "followers are gathering pieces of his ruby, the stone his Gem was made from. If they find enough, " +
                       "they may try to call him back through the shards. When you're ready, I'll need you again.";
            default:
                return StoryQuests.KaelinText(_pm, out button);
        }
    }

    protected override void BuildLayout(ref DynamicGumpBuilder builder)
    {
        var text = Text(out var button);
        builder.AddPage();
        builder.AddBackground(0, 0, 520, 380, 9270);
        builder.AddAlphaRegion(10, 10, 500, 360);
        builder.AddHtml(20, 20, 480, 26, "<BASEFONT COLOR=#FFD700><CENTER><BIG><B>Kaelin, the Lycaeum Scholar</B></BIG></CENTER></BASEFONT>");
        builder.AddHtml(30, 55, 460, 250, $"<BASEFONT COLOR=#FFFFFF>{text}</BASEFONT>", scrollbar: true);
        var objective = StarterQuest.StepOf(_pm) == PrologueStep.Done ? StoryQuests.Objective(_pm) : StarterQuest.Objective(_pm);
        builder.AddHtml(30, 310, 460, 22, $"<BASEFONT COLOR=#AAAAAA>Objective: {objective}</BASEFONT>");

        if (button != null)
        {
            builder.AddButton(30, 338, 4005, 4007, 1);
            builder.AddHtml(65, 340, 300, 22, $"<BASEFONT COLOR=#00FF00>{button}</BASEFONT>");
        }
    }

    public override void OnResponse(NetState state, in RelayInfo info)
    {
        if (info.ButtonID != 1 || _kaelin.Deleted || !_pm.InRange(_kaelin, 5))
        {
            return;
        }

        switch (StarterQuest.StepOf(_pm))
        {
            case PrologueStep.Arrive:
                StarterQuest.Begin(_pm);
                _kaelin.SayTo(_pm, "Tobias works at the Britain blacksmith, north of here. Check your world map.");
                break;
            case PrologueStep.Letter:
                StarterQuest.ReplaceLetter(_pm);
                break;
            case PrologueStep.Trial:
                StarterQuest.GiveTrialShard(_pm);
                _kaelin.SayTo(_pm, "Careful. It hums when it's hungry.");
                break;
            case PrologueStep.Choose:
                if (StarterQuest.Finish(_pm))
                {
                    _kaelin.SayTo(_pm, "Go well, Shardwalker.");
                }
                break;
            case PrologueStep.Done:
                StoryQuests.KaelinButton(_pm, _kaelin);
                break;
        }

        _pm.SendGump(new KaelinGump(_pm, _kaelin));
    }
}

// ====================================================================== class mentors

/// <summary>One mentor per class. Explains the class and lends a 10-minute try-out talisman.</summary>
[SerializationGenerator(0, false)]
public partial class ClassMentor : PrologueNpc
{
    [SerializableField(0)]
    [SerializedCommandProperty(AccessLevel.GameMaster)]
    private TalismanKind _kind;

    [Constructible(AccessLevel.Developer)]
    public ClassMentor(TalismanKind kind = TalismanKind.Archmage) : base(MentorName(kind), $"mentor of the {kind}", MentorBody(kind))
    {
        _kind = kind;
        Dress(kind);
        Look();
    }

    private static string MentorName(TalismanKind kind) => kind switch
    {
        TalismanKind.Archmage => "Mariah",
        TalismanKind.Bulwark  => "Dupre",
        TalismanKind.Warlord  => "Geoffrey",
        TalismanKind.Hunter   => "Shamino",
        TalismanKind.Cleric   => "Sister Ellara",
        TalismanKind.Bard     => "Iolo",
        TalismanKind.Beastmaster => "Wyll",
        TalismanKind.Summoner => "Morwen",
        TalismanKind.Crafter  => "Hilde",
        TalismanKind.Shapeshifter => "Thessaly",
        _                     => "Raven"
    };

    // Each mentor wears their class's own player model (tools/animforge/models/*-player*), in their own gender.
    // The Crafter has no class model, so Hilde keeps the crafter model; an Adventurer mentor is on the 3D pre-class
    // body, which draws the gear she wears.
    private static int MentorBody(TalismanKind kind) => kind switch
    {
        TalismanKind.Archmage     => 1095, // archmage-player-female (Mariah)
        TalismanKind.Bulwark      => 1075, // bulwark-player (Dupre)
        TalismanKind.Warlord      => 1088, // warlord-player (Geoffrey)
        TalismanKind.Hunter       => 1193, // hunter-player-male (Shamino)
        TalismanKind.Assassin     => 1194, // assassin-player-female (Raven)
        TalismanKind.Cleric       => 1091, // cleric-player (Sister Ellara)
        TalismanKind.Bard         => 1092, // bard-player (Iolo)
        TalismanKind.Beastmaster  => 1093, // beastmaster-player (Wyll)
        TalismanKind.Summoner     => 1073, // lantern-summoner-people (Morwen)
        TalismanKind.Shapeshifter => 1094, // shapeshifter-player (Thessaly)
        TalismanKind.Crafter      => 1004, // crafter (Hilde)
        _                         => Server.Custom.Creatures.Human3D.BodyFor(true)
    };

    private static bool MentorFemale(TalismanKind kind) => kind is TalismanKind.Archmage or TalismanKind.Assassin
        or TalismanKind.Cleric or TalismanKind.Summoner or TalismanKind.Shapeshifter or TalismanKind.Crafter
        or TalismanKind.Adventurer;

    [AfterDeserialization]
    private void AfterDeserialization() => Look();

    // A drawn model: a skin hue would tint all of it.
    private void Look()
    {
        Body = MentorBody(_kind);
        Female = MentorFemale(_kind);
        Hue = 0;
    }

    private void Dress(TalismanKind kind)
    {
        switch (kind)
        {
            case TalismanKind.Archmage:
                AddItem(new Robe(0x4F2));
                AddItem(new WizardsHat(0x4F2));
                AddItem(new Sandals());
                break;
            case TalismanKind.Bulwark:
                AddItem(new PlateChest());
                AddItem(new PlateLegs());
                AddItem(new PlateArms());
                AddItem(new HeaterShield());
                AddItem(new Broadsword());
                break;
            case TalismanKind.Warlord:
                AddItem(new ChainChest());
                AddItem(new ChainLegs());
                AddItem(new RingmailArms());
                AddItem(new Boots());
                AddItem(new Halberd());
                break;
            case TalismanKind.Hunter:
                AddItem(new LeatherChest());
                AddItem(new LeatherLegs());
                AddItem(new Cloak(0x59B));
                AddItem(new Boots());
                AddItem(new Bow());
                break;
            case TalismanKind.Cleric or TalismanKind.Bard or TalismanKind.Beastmaster or TalismanKind.Summoner
                or TalismanKind.Crafter or TalismanKind.Shapeshifter:
                break; // their model is drawn in full
            default:
                AddItem(new StuddedChest());
                AddItem(new LeatherLegs());
                AddItem(new Cloak(0x455));
                AddItem(new Bandana(0x455));
                AddItem(new Kryss());
                break;
        }
    }

    protected override void Talk(PlayerMobile pm)
    {
        if (!ShardClasses.IsSelectable(_kind))
        {
            SayTo(pm, "Every Shardwalker can learn a craft. Here's how far you've come.");
            pm.SendGump(new ProfessionGump(pm));
            return;
        }

        StarterQuest.VisitMentor(pm, _kind);
        pm.SendGump(new MentorGump(pm, this));
    }
}

public class MentorGump : DynamicGump
{
    private readonly PlayerMobile _pm;
    private readonly ClassMentor _mentor;

    public override bool Singleton => true;

    public MentorGump(PlayerMobile pm, ClassMentor mentor) : base(80, 60)
    {
        _pm = pm;
        _mentor = mentor;
    }

    private static string Pitch(TalismanKind kind) => kind switch
    {
        TalismanKind.Archmage =>
            "The Gem was made by magic, and magic is how you master it. An Archmage's spells hit harder and cost less, " +
            "and their sigils call lightning, drain life and shield the caster with mana. Keep your armor light.",
        TalismanKind.Bulwark =>
            "Someone has to stand in front. A Bulwark takes less from every creature, no single blow can fell them, " +
            "and a good parry turns into a strike. If you want to outlast anything, walk this path with me.",
        TalismanKind.Warlord =>
            "Why block when you can end the fight? A Warlord hits harder every level, at the price of taking a bit more. " +
            "Flurries, cleaves and battle cries. Simple, and glorious.",
        TalismanKind.Hunter =>
            "I've walked the Lands of Danger and Despair with only a bow. A Hunter shoots truer and harder, pins prey in place " +
            "and rains arrows on packs. Keep your distance and nothing reaches you.",
        TalismanKind.Cleric =>
            "Every sliver of the Gem wounds something. Ours heals. A Cleric's bandages and prayers mend more with every " +
            "level, and their sigils shield, cleanse and restore whole groups. The undead fear us most of all.",
        TalismanKind.Bard =>
            "A song can end a fight before it starts, or start one between your enemies. A Bard's music grows surer " +
            "with every level: lullabies, discord that echoes through a crowd, and hymns that make your friends bolder.",
        TalismanKind.Summoner =>
            "The dead don't rest easily in a broken world, and the lantern knows how to call them. A Summoner's " +
            "summons hit harder and last longer with every level. Wisps, bones and spirits: let them stand between you and harm.",
        TalismanKind.Crafter =>
            "Swords break and armor dents, but a good crafter never runs short. Your hammer finds exceptional work more " +
            "often, the ground gives up more ore and gems, and now and then your best work comes out with real magic in it.",
        TalismanKind.Shapeshifter =>
            "Why wear the skin you were born in? Take the wolf's speed, the bear's strength or the drake's fire-blood. " +
            "A Shapeshifter fights hardest in beast form, heals there, and can call the pack to howl beside them.",
        TalismanKind.Beastmaster =>
            "I don't fight alone, and neither will you. A Beastmaster's pets grow stronger and tougher as the sliver " +
            "grows, follow you in larger packs, and answer the call of the wild when you need them most.",
        _ =>
            "Not every fight is fair, so don't fight fair. An Assassin strikes from shadow with a light blade and poison " +
            "that never runs dry. Exploit weakness, gut your mark, vanish in smoke."
    };

    protected override void BuildLayout(ref DynamicGumpBuilder builder)
    {
        var kind = _mentor.Kind;
        var info = TalismanDefs.Get(kind);
        var hasClass = ShardClasses.GetClass(_pm) != null;

        builder.AddPage();
        builder.AddBackground(0, 0, 520, 360, 9270);
        builder.AddAlphaRegion(10, 10, 500, 340);
        builder.AddItem(25, 20, info.ItemId, info.Hue);
        builder.AddHtml(70, 20, 430, 26,
            $"<BASEFONT COLOR=#FFD700><BIG><B>{_mentor.Name}, Mentor of the {kind}</B></BIG></BASEFONT>");
        builder.AddHtml(70, 46, 430, 22, $"<BASEFONT COLOR=#AAAAAA>{info.Style}</BASEFONT>");
        builder.AddHtml(30, 80, 460, 110, $"<BASEFONT COLOR=#FFFFFF>{Pitch(kind)}</BASEFONT>");
        builder.AddHtml(30, 190, 460, 44, $"<BASEFONT COLOR=#FFD700>{info.Bonus}</BASEFONT>");

        var skills = new List<string>();
        foreach (var s in ShardClasses.Suggested(kind))
        {
            skills.Add(ShardClasses.SkillLabel(s));
        }

        builder.AddHtml(30, 240, 460, 44,
            $"<BASEFONT COLOR=#AAAAAA>Suggested skills: {string.Join(", ", skills)}. You can swap any of them when you choose.</BASEFONT>");

        if (!hasClass)
        {
            builder.AddButton(30, 310, 4005, 4007, 1);
            builder.AddHtml(65, 312, 420, 22,
                $"<BASEFONT COLOR=#00FF00>Borrow a try-out sliver ({TrialTalisman.Minutes} minutes)</BASEFONT>");
        }
    }

    public override void OnResponse(NetState state, in RelayInfo info)
    {
        if (info.ButtonID != 1 || _mentor.Deleted || !_pm.InRange(_mentor, 5) || ShardClasses.GetClass(_pm) != null)
        {
            return;
        }

        TrialTalisman.Lend(_pm, _mentor.Kind);
        _mentor.SayTo(_pm, "Wear it in your talisman slot and go find something to fight.");
    }
}

// ====================================================================== items

/// <summary>A borrowed class talisman: level 3 with two sigils, gone after a few minutes.</summary>
[SerializationGenerator(0, false)]
public partial class TrialTalisman : AscendantTalisman
{
    public static int Minutes => ServerConfiguration.GetSetting("shard.prologue.tryoutMinutes", 10);

    private Timer _expire;

    public TrialTalisman(TalismanKind kind) : base(kind)
    {
        TalismanLevel = 3;
        var slots = TalismanDefs.OpenSlots(3);
        foreach (SigilKind s in Enum.GetValues(typeof(SigilKind)))
        {
            if (slots > 0 && TalismanDefs.Get(s).Talisman == kind)
            {
                AddSigilState(new SigilState { Kind = s, Level = 5, Cap = 5, Active = true });
                slots--;
            }
        }

        SaveSigils();
        _expire = Timer.DelayCall(TimeSpan.FromMinutes(Minutes), Expire);
    }

    public override string DefaultName => $"borrowed {Info.Name}";

    public static void Lend(PlayerMobile pm, TalismanKind kind)
    {
        // One try-out at a time: return any other borrowed sliver first.
        foreach (var old in FindAll(pm))
        {
            old.Delete();
        }

        pm.AddToBackpack(new TrialTalisman(kind));
        pm.SendMessage(0x8A5, $"You borrow a {TalismanDefs.Get(kind).Name} for {Minutes} minutes. It works the moment you wear it.");
    }

    public static List<TrialTalisman> FindAll(PlayerMobile pm)
    {
        var list = new List<TrialTalisman>();
        if (pm.Talisman is TrialTalisman worn)
        {
            list.Add(worn);
        }

        if (pm.Backpack != null)
        {
            foreach (var t in pm.Backpack.FindItemsByType<TrialTalisman>())
            {
                list.Add(t);
            }
        }

        return list;
    }

    private void Expire()
    {
        if (RootParent is Mobile m)
        {
            m.SendMessage(0x8A5, "The borrowed sliver fades back to its mentor.");
        }

        Delete();
    }

    public override void OnAdded(IEntity parent)
    {
        base.OnAdded(parent);
        if (parent is PlayerMobile)
        {
            BoundTo = null; // never binds
            AttuneNow();    // and needs no attunement wait
        }
    }

    public override void OnDelete()
    {
        _expire?.Stop();
        base.OnDelete();
    }

    [AfterDeserialization]
    private void AfterDeserialization() => Timer.DelayCall(TimeSpan.Zero, Delete); // try-outs don't survive a restart
}

/// <summary>Kaelin's letter of introduction, for the Guild Artisan.</summary>
[SerializationGenerator(0, false)]
public partial class KaelinsLetter : Item
{
    [Constructible]
    public KaelinsLetter() : base(0x14ED)
    {
        Hue = 0x4F2;
        LootType = LootType.Blessed;
        Weight = 0.1;
    }

    public override string DefaultName => "Kaelin's letter to the Guild Artisan";

    public override void OnDoubleClick(Mobile from) =>
        from.SendMessage("The letter is sealed. Drop it on the Guild Artisan beside the West Britain Bank.");
}

/// <summary>The raw gem shard used to call out the trial boss.</summary>
[SerializationGenerator(0, false)]
public partial class MondainsGemShard : Item
{
    private DateTime _nextUse;

    [Constructible]
    public MondainsGemShard() : base(0x1F1C)
    {
        Hue = 0x21;
        LootType = LootType.Blessed;
        Weight = 1.0;
    }

    public override string DefaultName => "a shard of Mondain's Gem";

    public override void OnDoubleClick(Mobile from)
    {
        if (from is not PlayerMobile pm || !IsChildOf(pm.Backpack))
        {
            from.SendLocalizedMessage(1042001); // That must be in your pack for you to use it.
            return;
        }

        if (StarterQuest.StepOf(pm) != PrologueStep.Trial)
        {
            pm.SendMessage("The shard is quiet.");
            return;
        }

        if (!StarterQuest.CanSummonHere(pm))
        {
            pm.SendMessage(0x22, "The shard won't answer here. Go out into the wilds, away from the town guards.");
            return;
        }

        if (GemTwistedChieftain.HasActive(pm))
        {
            pm.SendMessage(0x22, "The chieftain is already hunting you.");
            return;
        }

        if (Core.Now < _nextUse)
        {
            pm.SendMessage("The shard is still dim. Try again in a moment.");
            return;
        }

        _nextUse = Core.Now + TimeSpan.FromSeconds(30);
        var spot = PrologueCamp.FindSpot(pm.Map, new Point3D(pm.X + 3, pm.Y + 3, pm.Z), 4);
        var boss = new GemTwistedChieftain(pm);
        boss.MoveToWorld(spot, pm.Map);
        Effects.SendLocationParticles(EffectItem.Create(spot, pm.Map, EffectItem.DefaultDuration), 0x3728, 10, 10, 0x21, 0, 2023, 0);
        pm.PlaySound(0x217);
        pm.SendMessage(0x22, "The shard flares red. Something answers its call!");
        boss.Combatant = pm;
    }
}

// ====================================================================== trial boss

/// <summary>The prologue's trial: a lizardman chieftain twisted by the Gem. Beatable by a new character.</summary>
[SerializationGenerator(0, false)]
public partial class GemTwistedChieftain : BaseCreature
{
    private static readonly Dictionary<PlayerMobile, GemTwistedChieftain> _active = new();

    [SerializableField(0)]
    private PlayerMobile _owner;

    private Timer _despawn;

    [Constructible(AccessLevel.GameMaster)]
    public GemTwistedChieftain() : this(null)
    {
    }

    public GemTwistedChieftain(PlayerMobile owner) : base(AIType.AI_Melee)
    {
        _owner = owner;
        Name = "the Gem-Twisted Chieftain";
        Body = 0x21; // lizardman
        BaseSoundID = 417;
        Hue = 0x21;

        SetStr(160, 180);
        SetDex(70, 80);
        SetInt(40, 50);
        SetHits(180, 200);
        SetDamage(5, 10);

        SetSkill(SkillName.MagicResist, 40.0);
        SetSkill(SkillName.Tactics, 55.0);
        SetSkill(SkillName.Wrestling, 55.0);

        Fame = 2500;
        Karma = -2500;
        VirtualArmor = 20;

        if (owner != null)
        {
            _active[owner] = this;
            _despawn = Timer.DelayCall(TimeSpan.FromMinutes(15), Fade);
        }
    }

    public override string CorpseName => "a gem-twisted chieftain corpse";

    public static bool HasActive(PlayerMobile pm) => _active.TryGetValue(pm, out var c) && !c.Deleted && c.Alive;

    public override void GenerateLoot()
    {
        AddLoot(LootPack.Average);
    }

    private void Fade()
    {
        if (!Deleted && Alive)
        {
            _owner?.SendMessage(0x8A5, "The chieftain's form flickers and fades. Use the shard again when you're ready.");
            Delete();
        }
    }

    public override void OnDeath(Container c)
    {
        // Read everything first: the creature is deleted (and loses its map and location) during base.OnDeath.
        var map = Map;
        var loc = Location;
        var rights = GetLootingRights(DamageEntries, HitsMax);

        base.OnDeath(c);
        c.DropItem(new Gold(500));

        // The player who called it gets credit if they were nearby; anyone who helped kill it does too.
        if (_owner is { Deleted: false } owner && owner.Map == map && owner.InRange(loc, 24))
        {
            StarterQuest.OnChieftainSlain(owner);
        }

        foreach (var ds in rights)
        {
            if (ds.m_HasRight && ds.m_Mobile is PlayerMobile pm && pm != _owner)
            {
                StarterQuest.OnChieftainSlain(pm);
            }
        }
    }

    public override void OnDelete()
    {
        _despawn?.Stop();
        if (_owner != null && _active.TryGetValue(_owner, out var c) && c == this)
        {
            _active.Remove(_owner);
        }

        base.OnDelete();
    }

    [AfterDeserialization]
    private void AfterDeserialization() => Timer.DelayCall(TimeSpan.Zero, Delete); // summoned per player; not kept over a restart
}
