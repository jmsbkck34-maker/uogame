using ModernUO.CodeGeneratedEvents;
using ModernUO.Serialization;
using Server.Gumps;
using Server.Mobiles;
using Server.Network;

namespace Server.Custom.Misc;

/// <summary>
/// Shard custom: the in-game shard guide. [guide (or double-clicking the Shard Guide book that
/// every character is given once) shows every custom feature and how to try it.
/// </summary>
public static class ShardGuide
{
    public record Topic(string Title, string Html);

    public static readonly Topic[] Topics =
    {
        new("Start here",
            "Mondain is dead and his Gem of Immortality lies shattered. Each world is one shard of it, and you are a " +
            "<B>Shardwalker</B>, carrying a sliver of the Gem. Your story starts with <B>Kaelin the scholar</B> in his " +
            "<B>Sanctum</B>: take the red gate beside the <B>West Britain Bank</B> (your Shardwalker's Runebook is marked " +
            "for both ends).<BR><BR>" +
            "<B>The Stranger's Echo</B> (the prologue):<BR>" +
            "1. Talk to Kaelin and take his letter to <B>Tobias, the Guild Artisan</B>.<BR>" +
            "2. Slay 10 creatures in the wilds.<BR>" +
            "3. Meet the <B>class mentors</B>; each lends a try-out talisman for 10 minutes.<BR>" +
            "4. Away from town, use the <B>shard of Mondain's Gem</B> and slay the Gem-Twisted Chieftain.<BR>" +
            "5. Choose your <B>class</B> at the Talisman Shrine, then return to Kaelin.<BR><BR>" +
            "The <B>quest tracker</B> shows your objective, and <B>Point the way</B> puts an arrow on it ([tracker). " +
            "The <B>Shard Hub</B> bar at the top of your screen opens everything else."),
        new("The Shard Hub",
            "The <B>Shard Hub</B> is the row of buttons along the bottom of the world view: one place for everything this " +
            "shard adds.<BR><BR>" +
            "<B>Guide</B> this book · <B>Journey</B> your story, Virtues and Class Trials · <B>Companion</B> your cat, dog or chicken · " +
            "<B>Hero</B> your hero companion · <B>Skills</B> your skills · <B>Gear</B> gear condition · <B>Assist</B> the " +
            "built-in assistant · <B>Scripts</B> your macros · <B>Shop</B> the Shard Shop · <B>Events</B> rifts, invasions " +
            "and the dungeon adventure · <B>Commands</B> every command as buttons.<BR><BR>" +
            "The <B>command bar</B> (top right of the world view) has the same commands in tabs. <B>[hub</B> hides or shows " +
            "the Hub, <B>[journey</B> opens your journey, <B>[cmdbar</B> the command bar."),
        new("The game screen",
            "The game is one screen: the world in the middle, with panels around it that hold everything in a fixed place.<BR><BR>" +
            "<B>Left:</B> your portrait, your <B>player bar</B> (health, mana and stamina, Str/Dex/Int with their locks, your " +
            "gold, weight and the rest of the info bar, and buttons for the paperdoll, backpack, skills, journal, maps, " +
            "options and help), then your companion and hero plates and any party members.<BR>" +
            "<B>Right:</B> the minimap, quest tracker, skill tracker and the assistant, then target health bars.<BR>" +
            "<B>Bottom:</B> your backpack, your <B>buffs</B> (with time left), your gear's condition, the journal and your " +
            "hotbar.<BR><BR>" +
            "Windows you open (paperdoll, skills, books, other bags, the world map) open at fixed spots over the world. " +
            "<B>Edit layout</B> (bottom corner of the right panel) lets you nudge pieces; <B>Lock layout</B> keeps them, " +
            "<B>Reset</B> puts everything back. Type <B>-frame</B> to turn the frame off or on.<BR><BR>" +
            "Handy: double-click gear in your backpack to put it on; double-click your own corpse to take everything back."),
        new("Playing with friends",
            "Everyone installs the game. One player <B>hosts</B>: \"Host a game for friends\" opens their world to others and " +
            "shows a <B>join code</B> (copied to the clipboard). Friends use \"Join a friend's game\", paste the code and " +
            "choose which of their characters to bring.<BR><BR>" +
            "<B>Only people with the code get in:</B> it carries the world's secret key, and the game logs friends in with " +
            "it by itself. Share it only with friends. To lock out everyone who has the old code, delete host-key.txt in " +
            "the game folder and host again.<BR><BR>" +
            "<B>Your character travels with you.</B> In a friend's world you make a new character and your traveller takes its " +
            "place: stats, skills, class, story and Virtues, everything you wear and carry, your companion and your hero. " +
            "Progress made there comes home with you: the world you play in keeps sending your character back to your " +
            "computer, and your own world picks it up next time. Bank boxes stay in each world. <B>[travelsave</B> " +
            "refreshes your character's travel copy now.<BR><BR>" +
            "While other players are in the world, hero companions wait with Kaelin and come back when you're alone.<BR><BR>" +
            "Can't connect? The host's router must let friends in: the game asks it automatically, but some routers refuse. " +
            "Then forward port 2595 (TCP) to the host's computer, or all use a free VPN such as Tailscale."),
        new("The story: three acts",
            "After the prologue, Kaelin carries the story on: <B>Act I: Mondain's Remnant</B> (Covetous, Shame), " +
            "<B>Act II: Minax and the Time Doors</B> (Deceit, Destard, Hythloth) and <B>Act III: Exodus</B> (Fire, Ice).<BR><BR>" +
            "Each act has Kaelin's briefing, trouble in the wilds (Act I: cultist ambushes; Act II: <B>time doors</B> you must " +
            "fight off and seal by hand; Act III: Exodus constructs), dungeon hunts where your quarry waits deep inside " +
            "(the arrow shows the way, one at a time), and a boss. You <B>build the boss's summoning item</B> from pieces " +
            "that monsters drop: four ruby shards in Shame; the bow, blade and teeth of the Chrono Key from Deceit, " +
            "Destard and Hythloth; lens glass from Ice and its frame from Fire. Double-click a piece to put it together.<BR><BR>" +
            "<B>To begin an act</B>, your class skills (the seven you picked with your class) must average " +
            "<B>50</B> (Act I), <B>75</B> (Act II) or <B>85</B> (Act III), and Act III needs all <B>Eight Virtues</B>. " +
            "If you're short, Kaelin will tell you to grow stronger.<BR><BR>" +
            "Bring friends: everyone who helps gets the credit, and bosses grow with the group. Rewards: gold and a " +
            "sigil stone for your class. <B>[quest</B> shows your objective and your skill average."),
        new("The Eight Virtues",
            "As the Stranger did before becoming the Avatar, you must walk the <B>Eight Virtues</B>. Each Virtue's town " +
            "asks a favour, a <B>Virtue Errand</B>: Honesty (Moonglow), Compassion (Britain), Valor (Jhelom), Justice (Yew), " +
            "Sacrifice (Minoc), Honor (Trinsic), Spirituality (Skara Brae) and Humility (Magincia).<BR><BR>" +
            "Errands are hunts or gathering, and grow harder with your story act. Turn each in <B>inside its town</B> for " +
            "gold, a skill gain scroll and a <B>Tome</B> of that Virtue (+1 to +2 to a class skill you choose). Up to three " +
            "at a time; each can be done again after two hours. Finishing one the first time <B>attains</B> its Virtue, " +
            "and all eight open Act III.<BR><BR>" +
            "<B>[errands</B>, the Hub's Journey button, or the <B>virtue pentagram</B> on your paperdoll."),
        new("Classes and skills",
            "Your class is <B>permanent</B>: Archmage, Bulwark, Warlord, Hunter, Assassin, Cleric, Bard, Beastmaster, " +
            "Summoner, Crafter or Shapeshifter. Choose it at the Talisman Shrine; you receive its talisman, bound to you.<BR><BR>" +
            "Each class suggests seven skills; swap any before you confirm. They start at 25. Combat skills share the " +
            "700 cap; trades and gathering skills have their own 300 cap.<BR><BR>" +
            "<B>[myskills</B> (also the Skills button) is the shard's skill window: tick <B>Track</B> on the skills you're " +
            "working on and <B>[skilltracker</B> shows only those, with what you've gained this session.<BR><BR>" +
            "<B>Crafting profession</B> ([profession): everyone has it, it levels from crafting and gathering and unlocks " +
            "perks. <B>Tobias, the Guild Artisan</B> makes and repairs gear if you'd rather not craft."),
        new("Talismans, sigils and Class Trials",
            "Wear your class talisman in the talisman slot. After 10 minutes of attuning (or a 5,000 gold tribute) it gives " +
            "its class bonus and gains experience from what you do with its style, up to level 10. Lost it? The Talisman " +
            "Shrine grants a new one after the Trial of Might, or sells one.<BR><BR>" +
            "<B>Sigils</B> are abilities: sigil stones drop from paragons, powerful creatures, bosses and event dungeon " +
            "masters. Double-click a stone and target your talisman. Up to four sigils at once (slots open at levels 1, 3, " +
            "6 and 9); each levels to 15. Six identical stones fuse into a better one ([fusesigils). [sigil 1-4 use them.<BR><BR>" +
            "<B>Class Trials</B> ([trials): your talisman remembers the heroes of its path and sets three trials: slay worthy, " +
            "strong and then mighty foes with it worn. Rewards: a Faint, Bright and Radiant sigil stone for your class and " +
            "talisman levels. The second opens after Act I, the third after Act II.<BR><BR>" +
            "Talismans never work against players."),
        new("Companions",
            "Tame a <B>cat, a dog or a chicken</B>: anyone can, every time, with no skill needed. One companion per player. " +
            "They come in many coat colours.<BR><BR>" +
            "Companions level from <B>1 to 100</B>, from kills they help with and half of what you kill near them, ending near " +
            "a tamed dragon: dogs tough, cats quick, chickens plucky (in between, they shrug off magic, and lay you an egg now " +
            "and then). They <B>bond</B> at level 2. When tamed you pick one <B>trait</B> for " +
            "life: Guardian, Hunter, Nimble, Mender or Tracker.<BR><BR>" +
            "The <B>companion bar</B> shows its health and level, with Call, Follow, Guard, Stay, Attack and Info. Lost it? " +
            "<B>Call</B> brings it; it also follows you through recalls, gates, moongates and dungeon stairs. All the " +
            "usual pet commands work.<BR><BR>" +
            "<B>Healing:</B> bandages use your Healing or Veterinary, whichever is better; companions heal slowly at rest; " +
            "drop their favourite food on them (meat, fish for cats, grain or fruit for chickens) to heal a quarter, every 30 seconds.<BR><BR>" +
            "<B>[companion</B>, <B>[companionbar</B>, <B>[callcompanion</B>.<BR><BR>" +
            "<B>Hero companion:</B> once the prologue is done, Kaelin sends a sworn warden of the Lycaeum with you. Pick " +
            "its role: <B>Warden</B> (a tank that taunts what attacks you), <B>Lifekeeper</B> (heals and cures you), " +
            "<B>Spellwright</B> (attack spells) or <B>Ranger</B> (arrows). Kaelin suggests the one your class lacks: a " +
            "healer for tanks, a tank for mages. You can have a hero and a companion. Heroes level to 100, pick a " +
            "<B>talent</B> every 10 levels, wear any gear you drop on them, and chat as you travel. <B>[hero</B>, <B>[callhero</B>."),
        new("Warbeasts",
            "<I>A Shardwalker carries a trace of the Gem's power. The animals that bond with one slowly drink it in: they grow " +
            "with every battle shared, and at last the power wakes them into something older. The ranger orders of old " +
            "Sosaria rode such beasts to war, armoured cats, hounds and fowl the size of ponies, and every one was thought lost when " +
            "the Gem shattered. Kaelin has read of them. She did not expect to see one.</I><BR><BR>" +
            "<B>Growing:</B> your companion grows a little bigger with every level, up to level 25.<BR><BR>" +
            "<B>Awakening (level 26):</B> the cat becomes a <B>Warcat</B>, the dog a <B>Warhound</B>, the chicken a <B>Warfowl</B>: armoured war-beasts with " +
            "the same name, coat, trait and strength.<BR><BR>" +
            "<B>Riding (level 50):</B> the Warbeast takes a war saddle and can carry you. <B>Double-click it</B> (or " +
            "<B>[ride</B>) to ride; double-click yourself to get off. Not in the middle of a fight. Your hero rides beside you."),
        new("Other pets and mounts",
            "Other tamed pets level up from kills, up to level 30 ([petlevel). Deeds can bond a pet or add a follower slot. " +
            "Horses can be ridden, and Warbeasts from level 50 (see Warbeasts)."),
        new("The built-in assistant",
            "This shard has its own assistant, so you don't need Razor. <B>[assist</B> (the Hub's Assist button) opens the " +
            "assist bar: toggles for auto <B>bandage</B>, <B>potions</B>, <B>loot</B>, <B>gather</B>, <B>craft</B>, " +
            "<B>train</B> and auto-<B>attack</B> the nearest enemy, plus tabs of actions.<BR><BR>" +
            "<B>Hotkeys:</B> every action has a command, <B>[a &lt;key&gt;</B>; put it on a key with a ClassicUO macro (Say). " +
            "<B>[bandage</B> heals with a countdown timer over your head.<BR><BR>" +
            "The damage numbers over enemies show your <B>total damage dealt</B> to them."),
        new("Scripts and macros",
            "<B>[scripts</B> opens your scripts: write your own in a simple language (say, cast, skill, bandage, target, use, " +
            "wait, if / while / for and more; Help lists everything), or add the examples.<BR><BR>" +
            "<B>Record</B> a script while you play ([record / [stoprecord): spells, skills, items you use, targets and " +
            "pauses are written down for you.<BR><BR>" +
            "<B>Import</B> Razor Enhanced <B>.py</B> scripts (or our .txt scripts): put them in the <B>Scripts</B> folder next " +
            "to the game and press Import ([importscript). Lines it can't convert are kept as notes.<BR><BR>" +
            "<B>Hotkey</B> a script with a ClassicUO macro: Say <B>[run name</B>. Press it again to turn it off; you'll see " +
            "ON or OFF."),
        new("Your character",
            "<B>Backpack:</B> a resizable grid (drag its corner). Bags don't go inside bags. <B>[organizeme</B> sorts " +
            "everything into the grid and merges stacks.<BR><BR>" +
            "<B>Paperdoll:</B> shows your class look ([classlook to show your gear instead).<BR><BR>" +
            "<B>Gear condition:</B> <B>[gear</B> is a small window of your equipment's durability, with warnings when " +
            "something is about to break.<BR><BR>" +
            "<B>Food:</B> eating heals a little and refreshes stamina. Your body follows your eating: stay stuffed and you " +
            "fill out, go hungry and you slim down, slowly ([build).<BR><BR>" +
            "<B>Potions</B> come in their classic colours, stack, and drinking one frees your off-hand for you."),
        new("Event dungeons (rifts)",
            "Five custom dungeons are sealed until a rift opens. Slaying a powerful creature (dragons, daemons, liches, " +
            "balrons and the like) has a small chance to tear a rift open; everyone is told. <B>[rifts</B> finds them.<BR><BR>" +
            "Inside, every kill counts toward the dungeon's master. Its slayers win a legendary power scroll, gold, power " +
            "and stat cap scroll chances, the dungeon's unique weapon or armor, and rarely an <B>Ascendant power scroll</B> " +
            "(a skill to 125). The rift closes 45 minutes after it opens."),
        new("Champions and power scrolls",
            "Champion spawns work as on Publish 16: clear the waves around the altar to raise the champion; its killers can " +
            "win <B>power scrolls</B> (110 to 120). Event dungeon masters also drop power scrolls, stat cap scrolls and the " +
            "shard-only Ascendant 125 scroll."),
        new("Bosses and adventures",
            "<B>Boss altars:</B> dungeon monsters drop summoning crystals; offer enough at an altar to summon its boss.<BR>" +
            "<B>Kill totems:</B> slay creatures near a totem and its boss appears.<BR>" +
            "<B>Dungeon adventures:</B> every 45 to 90 minutes a powerful boss appears in a random dungeon for an hour " +
            "(<B>[rda</B>)."),
        new("Town invasions",
            "Every 6 hours an army of orcs, undead, daemons or ratmen attacks a town in waves. Kill at least 5 invaders to " +
            "earn gold and a boost when the town is saved (<B>[invasions</B>)."),
        new("Paragons and contracts",
            "<B>Paragons</B> are golden, tougher monsters with better loot. <B>Monster contracts</B> drop rarely: slay the " +
            "creatures on the contract, then double-click it to collect."),
        new("Boosts and skill gains",
            "Boost scrolls (Skill Gain, Wealth, Bountiful Harvest, Pet XP, Animal Affinity, Craftsmanship, Plentiful Bounty) " +
            "drop from bosses, invasions, adventures and errands. Their timers run while you're offline and stack to 4 hours " +
            "(<B>[boosts</B>).<BR><BR>" +
            "Skills gain 50% faster in dungeons and a little slower in houses; there's no gain inside the West Britain Bank. " +
            "Rare <B>skill scrolls</B> (+1.0) drop from tougher monsters."),
        new("The world",
            "The whole game is <B>Felucca</B>, in summer. Help's <I>stuck</I> option always keeps you in Felucca.<BR><BR>" +
            "<B>Housing:</B> placing a house needs 1,200 skill points on your account and 24 hours played. Deeds add storage " +
            "or make a house ageless. Norton the informant sells the location of houses about to collapse."),
        new("PvP and murderers",
            "Felucca is open PvP, with <B>factions</B>. While you fight a player or a player's pet, skills over 100 count as " +
            "100, stats as a 225 total, leveled pets at their base strength, and talismans do nothing.<BR><BR>" +
            "Murderers suffer timed stat and skill loss (<B>[statloss</B>). Victims can post bounties, and a murderer's " +
            "head can be turned in to the guards."),
        new("Crafting",
            "At 120 skill, crafters have a small chance to make a <B>legendary</B> weapon or armor piece. When you craft a " +
            "potion, the menu makes the <B>best one you can</B> while you still gain skill. Swamp dragon barding can be crafted."),
        new("Fun and trade",
            "Raffle stones, slot machines and the auction stone; <B>[mail</B> sends an item to a player's bank (100 gold " +
            "postage); holiday gift boxes arrive at login during festivals; <B>[achievements</B> and <B>[title</B>."),
        new("Player commands",
            "<B>[hub</B> the Shard Hub · <B>[journey</B> your journey · <B>[guide</B> this guide · <B>[cmdbar</B> every " +
            "command as buttons<BR><BR>" +
            "<B>Story:</B> [quest · [tracker · [prologue · [errands · [trials<BR>" +
            "<B>Character:</B> [myskills · [skilltracker · [profession · [classlook · [gear · [build · [organizeme · " +
            "[talisman · [sigil 1-4 · [fusesigils<BR>" +
            "<B>Companion:</B> [companion · [companionbar · [callcompanion · [petlevel<BR>" +
            "<B>Assist and scripts:</B> [assist · [a &lt;key&gt; · [bandage · [scripts · [run name · [stopscript · [record · " +
            "[stoprecord · [importscript<BR>" +
            "<B>World:</B> [rifts · [rda · [invasions · [boosts · [shop · [mail · [achievements · [title · [statloss")
    };

    public static void Initialize()
    {
        CommandSystem.Register("Guide", AccessLevel.Player, e => e.Mobile.SendGump(new ShardGuideGump()));
    }

    [OnEvent(nameof(PlayerMobile.PlayerLoginEvent))]
    public static void OnLogin(PlayerMobile pm)
    {
        if (ShardData.SetFlag(pm, "guidebook"))
        {
            pm.AddToBackpack(new ShardGuideBook());
            pm.SendMessage(0x8A5, "A Shard Guide book has been placed in your backpack. Double-click it any time.");
        }

        pm.SendMessage(0x8A5, "Welcome! The Shard Hub at the top of your screen opens everything; [guide explains it all.");
    }
}

/// <summary>
/// Shard custom: a blessed book that opens the shard guide when double-clicked.
/// </summary>
[SerializationGenerator(0, false)]
public partial class ShardGuideBook : Item
{
    [Constructible]
    public ShardGuideBook() : base(0x0FF2)
    {
        Name = "the Shard Guide";
        Hue = 0x8A5;
        LootType = LootType.Blessed;
    }

    public override double DefaultWeight => 0.0;

    // Books handed out before this change were saved with their old weight.
    [AfterDeserialization]
    private void AfterDeserialization()
    {
        Weight = 0.0;
        LootType = LootType.Blessed;
    }

    public override void OnDoubleClick(Mobile from)
    {
        from.SendGump(new ShardGuideGump());
    }
}

public class ShardGuideGump : DynamicGump
{
    private const int Width = 900;
    private const int RowHeight = 30;
    private const int ListWidth = 270;
    private readonly int _topic;

    public override bool Singleton => true;

    public ShardGuideGump(int topic = 0) : base(40, 20) => _topic = topic;

    protected override void BuildLayout(ref DynamicGumpBuilder builder)
    {
        var topics = ShardGuide.Topics;
        var height = 70 + topics.Length * RowHeight + 20;
        var textX = 25 + ListWidth + 20;
        var textWidth = Width - textX - 25;

        builder.AddPage();
        builder.AddBackground(0, 0, Width, height, 9270);
        builder.AddAlphaRegion(10, 10, Width - 20, height - 20);
        builder.AddHtml(20, 20, Width - 40, 30,
            "<BASEFONT COLOR=#FFD700 SIZE=7><CENTER><BIG><B>Shard Guide</B></BIG></CENTER></BASEFONT>");

        var y = 64;
        for (var i = 0; i < topics.Length; i++)
        {
            builder.AddButton(25, y, i == _topic ? 4006 : 4005, 4007, i + 1);
            var color = i == _topic ? "#FFD700" : "#FFFFFF";
            builder.AddHtml(62, y + 2, ListWidth - 40, 26, $"<BASEFONT COLOR={color}><BIG>{topics[i].Title}</BIG></BASEFONT>");
            y += RowHeight;
        }

        var t = topics[_topic];
        builder.AddHtml(textX, 64, textWidth, 30, $"<BASEFONT COLOR=#FFD700><BIG><B>{t.Title}</B></BIG></BASEFONT>");
        builder.AddHtml(textX, 100, textWidth, height - 125,
            $"<BASEFONT COLOR=#FFFFFF><BIG>{t.Html}</BIG></BASEFONT>", scrollbar: true);
    }

    public override void OnResponse(NetState state, in RelayInfo info)
    {
        var i = info.ButtonID - 1;
        if (i >= 0 && i < ShardGuide.Topics.Length)
        {
            state.Mobile?.SendGump(new ShardGuideGump(i));
        }
    }
}
