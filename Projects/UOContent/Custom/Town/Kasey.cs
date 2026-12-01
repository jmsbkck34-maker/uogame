using System;
using System.Collections.Generic;
using ModernUO.CodeGeneratedEvents;
using ModernUO.Serialization;
using Server.Collections;
using Server.Custom.Pets;
using Server.Items;
using Server.Mobiles;

namespace Server.Custom.Town;

/// <summary>
/// Shard custom flavour: Kasey, the crazy cat lady of Britain. She keeps a daily round by the game clock (market,
/// the butcher's for scraps, the park, the tavern, asleep by the tavern fire), always trailed by her five cats
/// (Clipsy, Shadow, Midnight, Marble and Sesame).
/// She remembers the players she has met and greets them by name, with a remark on what's with them: their
/// companion (she adores cats, loves dogs and misses her own, is baffled by chickens), their hero, their armour, a big kill in the
/// last half hour, being a ghost or a murderer. Now and then she talks to her cats or passes on gossip.
/// Say "cats", "news" or "adopt" near her; a player without a companion can adopt a kitten from her.
/// Model: body 1008 (tools/animforge/models/kasey: the female archmage in white); white robe and hat until it's built.
/// One is placed at start; [add Kasey puts another anywhere.
/// </summary>
[SerializationGenerator(0, false)]
public partial class Kasey : BaseCreature
{
    public const int ModelBody = 1008;
    private const int GreetRange = 3;
    private const long PlayerCooldownMs = 120_000;
    private const long TalkCooldownMs = 6_000;
    private const long TravelGiveUpMs = 180_000;

    // Her five cats (named by the owner), each with its own coat colour.
    public static readonly (string Name, int Hue)[] Cats =
    {
        ("Clipsy", 1108),   // fluffy, soft charcoal ("light black")
        ("Shadow", 1175),   // black
        ("Midnight", 1109), // blue-black
        ("Marble", 1850),   // fluffy, warm brown
        ("Sesame", 1813)    // tan-brown
    };

    // Her day by Britain's clock: (from hour, place, what she's doing).
    private static readonly (int From, Point3D Spot, string Doing)[] Day =
    {
        (5, new Point3D(1452, 1695, 0), "market"),   // by the West Britain bank
        (10, new Point3D(1449, 1723, 0), "butcher"), // scraps for the cats
        (13, new Point3D(1469, 1668, 0), "park"),    // by the provisioner
        (18, new Point3D(1427, 1716, 0), "tavern"),
        (23, new Point3D(1427, 1716, 0), "asleep")   // dozing by the tavern fire
    };

    private static readonly List<Kasey> _all = new();
    private static readonly Dictionary<PlayerMobile, long> _nextGreet = new();

    private Point3D _dest;
    private long _travelSince;
    private long _nextTalk;
    private long _nextAmbient;
    private string _doing;

    [Constructible]
    public Kasey() : base(AIType.AI_Vendor, FightMode.None, 2)
    {
        Female = true;
        Name = "Kasey";
        Title = "the crazy cat lady";
        // Not Blessed: the client paints blessed mobiles gold. IsInvulnerable keeps her unhurt.
        SetStr(60);
        SetDex(50);
        SetInt(90);
        SpeechHue = 0x58;

        if (new Body(ModelBody).Type != BodyType.Empty)
        {
            Body = ModelBody;
            Hue = 0;
        }
        else
        {
            Body = 0x191;
            Hue = Race.Human.RandomSkinHue();
            AddItem(new Robe(1153) { Movable = false }); // white
            AddItem(new WizardsHat(1153) { Movable = false });
            AddItem(new Sandals { Movable = false });
            HairItemID = 0x203D; // long hair, grey
            HairHue = 0x3B2;
        }

        _all.Add(this);
    }

    public override bool ClickTitle => true;
    public override bool CanTeach => false;
    public override bool IsInvulnerable => true;

    public bool Asleep => _doing == "asleep";

    [AfterDeserialization]
    private void AfterDeserialization()
    {
        Blessed = false; // made blessed before (gold in the client)
        _all.Add(this);
    }

    public override void OnDelete()
    {
        _all.Remove(this);
        foreach (var cat in CatsOf(this))
        {
            cat.Delete();
        }

        base.OnDelete();
    }

    // ------------------------------------------------------------------ start-up and her day

    public static void Initialize()
    {
        // Staff: [callkasey brings Kasey (and her cats) to you, making her if there isn't one. She heads back to her
        // round when the next part of her day begins (or stays put while you're near, chatting).
        CommandSystem.Register("CallKasey", AccessLevel.GameMaster, e =>
        {
            var from = e.Mobile;
            if (from.Map == null || from.Map == Map.Internal)
            {
                return;
            }

            var k = _all.Count > 0 ? _all[0] : new Kasey();
            var spot = Prologue.PrologueCamp.FindSpot(from.Map, from.Location, 2);
            k.MoveToWorld(spot, from.Map);
            k._dest = spot;
            k._travelSince = Core.TickCount;
            k.Home = spot;
            k.CantWalk = false;
            k.EnsureCats();
            foreach (var cat in CatsOf(k))
            {
                cat.MoveToWorld(Prologue.PrologueCamp.FindSpot(from.Map, spot, 2), from.Map);
            }

            Effects.SendLocationParticles(EffectItem.Create(spot, from.Map, EffectItem.DefaultDuration), 0x3728, 10, 10, 2023);
            k.Say("Oh! Where am I? Clipsy, did you do this?");
        });

        EventSink.ServerStarted += () =>
        {
            if (_all.Count == 0)
            {
                var k = new Kasey();
                var map = Map.Felucca;
                var spot = Prologue.PrologueCamp.FindSpot(map, Day[0].Spot, 4);
                k.MoveToWorld(spot, map);
            }

            foreach (var k in _all.ToArray())
            {
                k.EnsureCats();
            }

            Timer.DelayCall(TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(1), Tick);
        };
    }

    private static void Tick()
    {
        try
        {
            foreach (var k in _all.ToArray())
            {
                if (!k.Deleted && k.Map != null && k.Map != Map.Internal)
                {
                    k.Think();
                }
            }
        }
        catch (Exception e)
        {
            Server.Logging.LogFactory.GetLogger(typeof(Kasey)).Error(e, "Kasey tick failed");
        }
    }

    private void Think()
    {
        var now = Core.TickCount;
        Clock.GetTime(Map, X, Y, out int hours, out int _);
        var (_, spot, doing) = Day[^1];
        foreach (var d in Day)
        {
            if (hours >= d.From)
            {
                (_, spot, doing) = d;
            }
        }

        if (hours < Day[0].From)
        {
            (_, spot, doing) = Day[^1]; // after midnight: still asleep
        }

        if (doing != _doing)
        {
            var leaving = _doing != null && spot != _dest;
            _doing = doing;
            _dest = spot;
            _travelSince = now;
            Home = spot;
            RangeHome = 3;
            CantWalk = false;
            if (leaving)
            {
                Say(doing switch
                {
                    "butcher" => "Come along, darlings, the butcher's saving us the good scraps!",
                    "park" => "Park time! Everybody stay together. Sesame, that means you.",
                    "tavern" => "Supper time, my loves. Follow Mummy to the tavern.",
                    "asleep" => "*yawns* Bedtime, babies.",
                    _ => "Off to market, kitties! Keep up!"
                });
            }
        }

        if (!InRange(_dest, 2))
        {
            if (now - _travelSince > TravelGiveUpMs)
            {
                // Stuck in the streets: she gets there anyway (and so do the cats).
                MoveToWorld(Prologue.PrologueCamp.FindSpot(Map, _dest, 3), Map);
                foreach (var cat in CatsOf(this))
                {
                    cat.MoveToWorld(Prologue.PrologueCamp.FindSpot(Map, Location, 2), Map);
                }
            }
            else
            {
                AIObject?.MoveToPoint(_dest, 1);
            }
        }
        else if (Asleep)
        {
            CantWalk = true; // dozing in her chair
        }

        foreach (var cat in CatsOf(this))
        {
            cat.Trail(this);
        }

        Ambient(now);
    }

    private void EnsureCats()
    {
        var have = new HashSet<string>();
        foreach (var c in CatsOf(this))
        {
            have.Add(c.Name);
        }

        foreach (var (name, hue) in Cats)
        {
            if (!have.Contains(name))
            {
                var cat = new KaseysCat(this, name, hue);
                cat.MoveToWorld(Prologue.PrologueCamp.FindSpot(Map, Location, 2), Map);
            }
        }
    }

    public static List<KaseysCat> CatsOf(Kasey k)
    {
        var list = new List<KaseysCat>();
        foreach (var c in KaseysCat.All)
        {
            if (c.Lady == k && !c.Deleted)
            {
                list.Add(c);
            }
        }

        return list;
    }

    // ------------------------------------------------------------------ talking

    private bool CanTalk(long now) => now >= _nextTalk;

    private void Talk(string text, long now)
    {
        _nextTalk = now + TalkCooldownMs;
        Say(text);
    }

    private void Ambient(long now)
    {
        if (now < _nextAmbient)
        {
            return;
        }

        _nextAmbient = now + 45_000 + Utility.Random(45_000);
        var anyone = false;
        foreach (var m in GetMobilesInRange(12))
        {
            if (m is PlayerMobile { Hidden: false })
            {
                anyone = true;
                break;
            }
        }

        if (!anyone || !CanTalk(now))
        {
            return;
        }

        var cats = CatsOf(this);
        var cat = cats.Count > 0 ? cats[Utility.Random(cats.Count)].Name : "Sesame";
        if (Asleep)
        {
            Talk(Utility.RandomList("*snores softly*", $"*mumbles in her sleep: no, {cat}, that's my pillow*",
                "*a cat shifts on her lap; she smiles in her sleep*"), now);
            return;
        }

        Talk(Utility.RandomList(
            $"{cat}, don't you DARE.",
            "Clipsy, your fur is EVERYWHERE. How is there always more of it?",
            "Marble, you great fluffy lump, get off the bread cart.",
            "Shadow? Midnight? Which one of you is which in this light...",
            "Who's a good kitty? All of you. Every single one.",
            $"One, two, three... six? No. Five. {cat}, stop moving.",
            $"{cat} caught a mouse this morning. Brought me half. Such a thoughtful baby.",
            "The Gatekeeper by the bank wants five thousand gold for a gate. Five thousand! That's a lot of fish.",
            "They say the Gem's power gets into animals. Well, it got into my cats years ago. Look at them.",
            "Have you heard? Folk are riding war-cats now. Riding a cat! Where was that when I was a girl?",
            "Kaelin from the Lycaeum came by once. Lovely woman. Sneezed the whole time, poor thing.",
            "Somebody in this town keeps a chicken as a pet. A chicken! And they call ME odd.",
            $"*scratches {cat} behind the ears*",
            "Never trust anyone who doesn't like cats. Or dogs. I'm not fussy, I love them all.",
            "I miss my old dog some days. He used to walk me to market. Now these five do. Well, four. Clipsy wanders.",
            $"*looks at a passing dog wistfully, then scoops up {cat}* You're still my favourite. Today."), now);
    }

    public override void OnMovement(Mobile m, Point3D oldLocation)
    {
        base.OnMovement(m, oldLocation);

        if (m is not PlayerMobile pm || pm.Hidden || pm.AccessLevel > AccessLevel.Player && pm.Hidden ||
            !pm.InRange(this, GreetRange) || Utility.InRange(oldLocation, Location, GreetRange) || !CanSee(pm) || !InLOS(pm))
        {
            return;
        }

        var now = Core.TickCount;
        if (now < _nextGreet.GetValueOrDefault(pm) || !CanTalk(now))
        {
            return;
        }

        _nextGreet[pm] = now + PlayerCooldownMs;
        Greet(pm, now);
    }

    private void Greet(PlayerMobile pm, long now)
    {
        Direction = GetDirectionTo(pm);

        if (Asleep)
        {
            if (Utility.RandomBool())
            {
                Talk(Utility.RandomList("Mmh... five more minutes, Midnight...", "*opens one eye, sees you, closes it again*"), now);
            }

            return;
        }

        if (!KaseyMemory.HasMet(pm))
        {
            Introduce(pm, now);
            return;
        }

        var name = pm.Name;
        var remark = Remark(pm);
        Talk(remark != null
            ? $"{Utility.RandomList($"{name}!", $"Oh, {name}, hello!", $"There's {name}!", $"{name}, dear!")} {remark}"
            : Utility.RandomList($"{name}! The cats missed you. Well, Clipsy did.", $"Hello again, {name}. Mind the tails.",
                $"{name}! Come and say hello to the babies."), now);
    }

    private void Introduce(PlayerMobile pm, long now)
    {
        KaseyMemory.Meet(pm);
        var cats = CatsOf(this);
        var names = cats.Count switch
        {
            0 => "my babies",
            1 => cats[0].Name,
            _ => string.Join(", ", cats.ConvertAll(c => c.Name).ToArray(), 0, cats.Count - 1) + " and " + cats[^1].Name
        };
        Talk($"Oh! A new face. I'm Kasey. And these are {names}. Say hello, darlings!", now);
        Timer.DelayCall(TimeSpan.FromSeconds(3), () =>
        {
            if (!Deleted && pm.InRange(this, 8))
            {
                Say($"And you are... {pm.Name}? Lovely. I'll remember. The cats will too.");
            }
        });
    }

    /// <summary>One remark about what the player has with them, or null.</summary>
    private string Remark(PlayerMobile pm)
    {
        var options = new List<string>();

        if (!pm.Alive)
        {
            return Utility.RandomList("Ooh! You're a ghost! Midnight, don't stare, it's rude.",
                "You've gone all see-through, dear. Go and find a healer before the cats get ideas.");
        }

        if (pm.Murderer)
        {
            return "The cats don't like you. And the cats are never wrong.";
        }

        if (KaseyMemory.RecentKill(pm) is { } kill)
        {
            options.Add($"They say you killed {kill}! Was it fluffy? Tell me it wasn't fluffy.");
            options.Add($"The whole market's talking about you and {kill}. Shadow hid under the cart.");
        }

        BaseCreature pet = null;
        foreach (var c in Companions.OwnedBy(pm))
        {
            if (!c.IsStabled && !c.IsDeadPet && c.Map == pm.Map && c.InRange(pm, 10))
            {
                pet = c;
                break;
            }
        }

        if (pet != null)
        {
            var evolved = CompanionEvolution.IsEvolved(pet);
            options.Add(pet switch
            {
                Cat when evolved => $"{pet.Name}! Look how BIG you've grown! Who's a magnificent kitty? You are!",
                Cat => $"Oh, look at {pet.Name}! What a beauty. {pet.Name} and Midnight would get on, I just know it.",
                Chicken when evolved => "Gracious. That's the biggest hen I've ever seen. Sesame, no. NO chasing.",
                Chicken => $"Is that... a chicken? Following you? And they call ME odd. Hello, {pet.Name}.",
                _ when evolved => $"Look at {pet.Name}, big as a pony! Oh, I do miss having a dog. Gently with my babies, now.",
                _ => Utility.RandomList(
                    $"A dog! Oh, come here, {pet.Name}. *ruffles its ears* I had a dog once. I still miss him.",
                    $"{pet.Name}! Good dog. Who's a good dog? Don't tell the cats I said that.",
                    $"Oh, {pet.Name} reminds me of my old dog. Same eyes. *sniffs* The cats are lovely, but a dog is a dog.")
            });
        }
        else
        {
            options.Add("No pet at all? Say 'adopt' and you can have a kitten. Well. I'd miss them. But you could.");
        }

        if (HeroCompanion.Of(pm) is { Deleted: false } hero && hero.InRange(pm, 10))
        {
            options.Add($"And you've brought your Lycaeum friend. Does {hero.Name} like cats? Everyone should like cats.");
        }

        if (pm.FindItemOnLayer(Layer.InnerTorso) is BaseArmor chest)
        {
            options.Add(chest.MaterialType switch
            {
                ArmorMaterialType.Plate or ArmorMaterialType.Dragon => "All that metal! The cats hate the clanking.",
                ArmorMaterialType.Chainmail or ArmorMaterialType.Ringmail =>
                    "Chainmail. Sesame got a claw caught in some once. Never again.",
                _ => "Sensible leathers. Good for scratches, I always say."
            });
        }
        else
        {
            options.Add("No armour? Brave. Or a mage. Or both.");
        }

        Clock.GetTime(Map, X, Y, out int hours, out int _);
        if (hours >= 20 || hours < 5)
        {
            options.Add("Out late? Me too. The cats keep me up.");
        }

        return options.Count > 0 ? options[Utility.Random(options.Count)] : null;
    }

    public override void OnDoubleClick(Mobile from)
    {
        if (from is PlayerMobile pm && pm.InRange(this, 4))
        {
            _nextGreet.Remove(pm);
            _nextTalk = 0;
            Greet(pm, Core.TickCount);
            return;
        }

        base.OnDoubleClick(from);
    }

    public override bool HandlesOnSpeech(Mobile from) => from is PlayerMobile && from.InRange(this, 4);

    public override void OnSpeech(SpeechEventArgs e)
    {
        if (e.Handled || e.Mobile is not PlayerMobile pm || !pm.InRange(this, 4))
        {
            base.OnSpeech(e);
            return;
        }

        var said = e.Speech.ToLowerInvariant();
        var now = Core.TickCount;

        if (Asleep)
        {
            if (said.Contains("kasey") || said.Contains("wake"))
            {
                e.Handled = true;
                Talk("*snorts awake* Wha-? Oh. It's night, dear. Come back in the morning. *goes back to sleep*", now);
            }

            return;
        }

        if (said.Contains("adopt") || said.Contains("kitten"))
        {
            e.Handled = true;
            Adopt(pm, now);
        }
        else if (said.Contains("cat"))
        {
            e.Handled = true;
            var cats = CatsOf(this);
            var cat = cats.Count > 0 ? cats[Utility.Random(cats.Count)].Name : "Sesame";
            Talk(Utility.RandomList(
                $"Cats? Oh, you've come to the right woman. {cat} is my favourite. Don't tell the others.",
                $"I had eleven once. Now just these five. Well, five that follow me. {cat}, don't look at me like that.",
                "A cat chooses you, dear. You don't choose a cat. That's the whole secret."), now);
        }
        else if (said.Contains("news") || said.Contains("gossip") || said.Contains("rumor") || said.Contains("rumour"))
        {
            e.Handled = true;
            _nextAmbient = 0;
            _nextTalk = 0;
            Ambient(now);
        }
        else if (said.Contains("hello") || said.Contains("hail") || said.Contains("kasey") || said.Contains("name"))
        {
            e.Handled = true;
            _nextGreet.Remove(pm);
            _nextTalk = 0;
            Greet(pm, now);
        }
        else
        {
            base.OnSpeech(e);
        }
    }

    // A player with no companion can adopt one of her kittens (a normal cat companion, level 1).
    private void Adopt(PlayerMobile pm, long now)
    {
        var owned = Companions.OwnedBy(pm);
        if (owned.Count > 0)
        {
            Talk($"You've already got {owned[0].Name}, dear. One at a time, I always say. Well, I don't. But you should.", now);
            return;
        }

        if (pm.Followers + 1 > pm.FollowersMax)
        {
            Talk("You've got too many hangers-on already, dear. A kitten needs attention.", now);
            return;
        }

        var kitten = new Cat { Name = Utility.RandomList("Button", "Smudge", "Tiny", "Socks", "Beans", "Muffin") };
        kitten.MoveToWorld(Prologue.PrologueCamp.FindSpot(Map, pm.Location, 1), Map);
        kitten.SetControlMaster(pm);
        kitten.ControlTarget = pm;
        kitten.ControlOrder = OrderType.Follow;
        Talk($"Here. This is {kitten.Name}. Be good to each other. *sniffs* I'm not crying. It's the fur.", now);
        Companions.OnTamed(pm, kitten);
    }
}

/// <summary>One of Kasey's cats: follows her about, can't be tamed or hurt.</summary>
[SerializationGenerator(0, false)]
public partial class KaseysCat : Cat
{
    public static readonly List<KaseysCat> All = new();

    [SerializableField(0)]
    private Kasey _lady;

    // The shard's cat model (models/cat): her cats aren't plain Cats, so the reskin doesn't pick them up.
    private const int CatModel = 1311;

    public KaseysCat(Kasey lady, string name, int hue)
    {
        _lady = lady;
        Name = name;
        // Not Blessed: the client paints blessed mobiles gold. IsInvulnerable keeps it unhurt.
        Tamable = false;
        if (new Body(CatModel).Type != BodyType.Empty)
        {
            Body = CatModel;
        }

        Hue = hue;
        All.Add(this);
    }

    public override bool IsInvulnerable => true;
    public override bool CanBeRenamedBy(Mobile from) => false;

    [AfterDeserialization]
    private void AfterDeserialization()
    {
        if (_lady == null || _lady.Deleted)
        {
            Timer.DelayCall(Delete);
            return;
        }

        Blessed = false; // made blessed before (gold in the client)
        All.Add(this);
    }

    public override void OnDelete()
    {
        All.Remove(this);
        base.OnDelete();
    }

    /// <summary>Stays within a few steps of Kasey; catches up if left far behind.</summary>
    public void Trail(Kasey k)
    {
        if (Map != k.Map || !InRange(k, 14))
        {
            MoveToWorld(Prologue.PrologueCamp.FindSpot(k.Map, k.Location, 2), k.Map);
            return;
        }

        Home = k.Location;
        RangeHome = 3;
        if (!InRange(k, 4))
        {
            AIObject?.MoveToPoint(k.Location, 2);
        }
    }
}

/// <summary>Who Kasey has met (saved), and each player's biggest kill in the last half hour (not saved).</summary>
public class KaseyMemory : GenericPersistence
{
    private static readonly HashSet<PlayerMobile> _met = new();
    private static readonly Dictionary<PlayerMobile, (string Name, int Fame, long Until)> _kills = new();
    private static KaseyMemory _persistence;

    public KaseyMemory() : base("ShardKasey", 10)
    {
    }

    public static void Configure() => _persistence = new KaseyMemory();

    public static bool HasMet(PlayerMobile pm) => _met.Contains(pm);

    public static void Meet(PlayerMobile pm) => _met.Add(pm);

    public static string RecentKill(PlayerMobile pm) =>
        _kills.TryGetValue(pm, out var k) && Core.TickCount < k.Until ? k.Name : null;

    [OnEvent(nameof(CreatureEvents.CreatureDeathEvent))]
    public static void OnCreatureDeath(BaseCreature bc)
    {
        if (bc.Controlled || bc.Summoned || bc.Fame < 1500 || string.IsNullOrEmpty(bc.Name))
        {
            return;
        }

        PlayerMobile top = null;
        var most = 0;
        foreach (var de in bc.DamageEntries.ByDescending())
        {
            if (de.Damager is PlayerMobile pm && de.DamageGiven > most)
            {
                top = pm;
                most = de.DamageGiven;
            }
        }

        if (top == null)
        {
            return;
        }

        var now = Core.TickCount;
        if (!_kills.TryGetValue(top, out var old) || now >= old.Until || bc.Fame >= old.Fame)
        {
            _kills[top] = (bc.Name, bc.Fame, now + 30 * 60 * 1000);
        }
    }

    public override void Serialize(IGenericWriter writer)
    {
        writer.WriteEncodedInt(0);
        var live = new List<PlayerMobile>();
        foreach (var pm in _met)
        {
            if (!pm.Deleted)
            {
                live.Add(pm);
            }
        }

        writer.WriteEncodedInt(live.Count);
        foreach (var pm in live)
        {
            writer.Write(pm);
        }
    }

    public override void Deserialize(IGenericReader reader)
    {
        reader.ReadEncodedInt();
        var count = reader.ReadEncodedInt();
        for (var i = 0; i < count; i++)
        {
            if (reader.ReadEntity<PlayerMobile>() is { } pm)
            {
                _met.Add(pm);
            }
        }
    }
}
