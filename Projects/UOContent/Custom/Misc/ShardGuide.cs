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
        new("The Stranger's Echo (start here)",
            "Mondain is dead and his Gem of Immortality lies shattered. Each world is one shard of it, and you are a " +
            "<B>Shardwalker</B>. Your story starts with <B>Kaelin the scholar</B> beside the West Britain Bank:<BR><BR>" +
            "1. Talk to Kaelin and take her letter to <B>Tobias, the Guild Artisan</B>.<BR>" +
            "2. Slay 10 creatures in the wilds.<BR>" +
            "3. Speak with the <B>class mentors</B>: Mariah (Archmage), Dupre (Bulwark), Geoffrey (Warlord), " +
            "Shamino (Hunter), Raven (Assassin), Sister Ellara (Cleric), Iolo (Bard), Wyll (Beastmaster), " +
            "Morwen (Summoner) and Thessaly (Shapeshifter). Hilde at the Tinker guild teaches the crafting profession. " +
            "Each lends a try-out talisman for 10 minutes.<BR>" +
            "4. Away from town, use the <B>shard of Mondain's Gem</B> Kaelin gives you and slay the Gem-Twisted Chieftain.<BR>" +
            "5. Choose your <B>class</B> at the Talisman Shrine, then return to Kaelin for her reward.<BR><BR>" +
            "The <B>quest tracker</B> panel shows your objective; its <B>Point the way</B> button puts an arrow on the next NPC. " +
            "Type <B>[tracker</B> to show or hide it, or <B>[prologue</B> to see the objective in chat."),
        new("The story: three acts",
            "After the prologue, <B>Kaelin</B> carries the story on. <B>Act I: Mondain's Remnant</B> (Covetous and Shame), " +
            "<B>Act II: Minax and the Time Doors</B> (Deceit, Destard and Hythloth) and <B>Act III: Exodus</B> (Fire and Ice).<BR><BR>" +
            "Each act: Kaelin's briefing, enemies that ambush you in the wilds, two dungeon hunts (your quarry finds you " +
            "inside), and a boss you call with a key item from Kaelin. Bring friends: everyone who helps gets the credit, " +
            "and bosses grow with the group. Rewards: gold and a sigil stone for your class.<BR><BR>" +
            "The quest tracker and <B>[quest</B> show your objective."),
        new("Classes and skills",
            "Your class is <B>permanent</B>. You choose it at the Talisman Shrine after Kaelin's trial, and you " +
            "receive that class's talisman, bound to you. Only talismans of your class work for you.<BR><BR>" +
            "Each class suggests seven starting skills. Swap any of them before you confirm. They start at 25 and you " +
            "train them from there.<BR><BR>" +
            "<B>Skills:</B> combat skills share the 700 cap; crafting and gathering skills (the 9 trades plus Mining, " +
            "Lumberjacking and Fishing) have their own 300 cap. Type <B>[myskills</B> for the shard's skill window.<BR><BR>" +
            "<B>Crafting profession:</B> everyone has it, whatever their class. It levels from crafting and gathering and " +
            "unlocks perks (<B>[profession</B>). You never need it: <B>Tobias, the Guild Artisan</B> makes any weapon, armor, " +
            "shield or clothing a master crafter could, exceptional, in about a minute. He also repairs gear."),
        new("Getting started",
            "Welcome! This shard plays by <B>Publish 16</B> rules in <B>Felucca</B>, with factions, champion " +
            "spawns and power scrolls, plus many shard features listed on the left.<BR><BR>" +
            "New characters get a <B>starter kit</B> (gold, reagents, leather armor). Visit the " +
            "<B>West Britain Bank</B>: Kaelin, the class mentors, Tobias the Guild Artisan and the Talisman Shrine stand outside.<BR><BR>" +
            "Useful commands: <B>[guide</B> (this book), <B>[shop</B> (buy shard items with bank gold), <B>[cmdbar</B> (one-click command buttons), " +
            "<B>[rifts</B>, <B>[rda</B>, <B>[invasions</B>, <B>[boosts</B>, <B>[achievements</B>. " +
            "See <I>Player commands</I> for the full list."),
        new("Event dungeons (rifts)",
            "Five custom dungeons are sealed until a rift opens. Slaying a powerful creature (dragons, daemons, " +
            "liches, balrons and the like) has a small chance to tear a rift open where it died; the whole shard " +
            "is told. Type <B>[rifts</B> to find open rifts.<BR><BR>" +
            "Inside, every kill counts toward the dungeon's master. When enough creatures fall, the master rises. " +
            "Its slayers win a legendary power scroll, gold, chances at power scrolls and stat cap scrolls, the " +
            "dungeon's unique weapon or armor, and rarely an <B>Ascendant power scroll</B> that raises a skill to 125. " +
            "The rift collapses 45 minutes after it opens (5 minutes after the master dies), and anyone left " +
            "inside is sent to the West Britain Bank."),
        new("Champions and power scrolls",
            "Champion spawns work as on Publish 16 Felucca: clear the waves around the altar to raise the " +
            "champion, and its killers can win <B>power scrolls</B> (110 to 120). Event dungeon masters also " +
            "drop power scrolls, stat cap scrolls and the shard-only <B>Ascendant</B> 125 scroll."),
        new("Ascendant talismans",
            "Your talisman is your <B>class</B> (see <I>Classes and skills</I>). Lost it? The <B>Talisman Shrine</B> at the " +
            "West Britain Bank grants a new one of your class after the <B>Trial of Might</B> (slay 150 creatures with " +
            "400+ hit points), or sells one. Five classes: <B>Archmage</B> " +
            "(spells), <B>Bulwark</B> (tank), <B>Warlord</B> (melee), <B>Hunter</B> (archery) and <B>Assassin</B> " +
            "(one-handed weapons and poison).<BR><BR>" +
            "Wear it in your talisman slot. After 10 minutes of attuning (or a 5,000 gold tribute) it gives its bonus " +
            "and gains experience from the damage you deal with its style, up to level 10.<BR><BR>" +
            "<B>Bulwark</B> cuts creature damage, stops any single creature hit (weapons, breath, spells, specials) " +
            "from taking more than 30% of your max hits at level 10, and after you parry, your next melee hit deals up to " +
            "+10% damage. <B>Warlord</B> hits harder but takes up to 10% more damage from creatures. <B>Hunter</B> gives " +
            "up to +20% archery damage and +20% hit chance. <B>Archmage</B> gives up to +20% spell damage and 20% " +
            "cheaper spells. <B>Assassin</B> gives up to +20% one-handed weapon damage, +20% poison damage and a 20% chance " +
            "per hit to refill all of your weapon's poison charges.<BR><BR>" +
            "<B>Sigils</B> are abilities: sigil stones drop from paragons, powerful creatures, bosses and event " +
            "dungeon masters. Double-click a stone and target your talisman. Up to four sigils can be on at once " +
            "(slots open at levels 1, 3, 6 and 9). One stone unlocks a sigil for good; it then levels as it triggers, all the " +
            "way to level 15. A stone for a sigil you already have adds levels at once: faint +1, bright +2, radiant +3. " +
            "Six identical stones fuse into a better one (<B>[fusesigils</B>).<BR><BR>" +
            "<B>Talisman Codex:</B> characters from before classes may still have one. It only runs talismans of your class.<BR><BR>" +
            "<B>[talisman</B> opens your codex or talisman. <B>[sigil 1</B> to <B>[sigil 4</B> use your usable sigils (good on " +
            "Razor hotkeys). Talismans never work against players, and fighting a player makes them attune again."),
        new("Bosses and adventures",
            "<B>Boss altars:</B> monsters in dungeons drop summoning crystals; offer enough at an altar to summon " +
            "its boss.<BR><BR><B>Kill totems:</B> slay creatures near a totem and its boss appears after enough " +
            "kills.<BR><BR><B>Dungeon adventures:</B> every 45 to 90 minutes a powerful boss appears in a random " +
            "dungeon for an hour. Type <B>[rda</B> to find it. Top damage earns gold, boosts and a chance at a deed."),
        new("Town invasions",
            "Every 6 hours an army of orcs, undead, daemons or ratmen attacks a town in waves. Kill at least 5 " +
            "invaders to earn gold and a boost when the town is saved. Type <B>[invasions</B> to see where."),
        new("Paragons and contracts",
            "<B>Paragons</B> are golden, tougher versions of monsters with better loot; they appear in Felucca " +
            "dungeons.<BR><BR><B>Monster contracts</B> drop rarely from monsters: slay the number of creatures " +
            "on the contract, then double-click it to collect the gold."),
        new("West Britain Bank",
            "Kaelin's camp, the class mentors, Tobias the Guild Artisan and the Talisman Shrine stand outside the " +
            "West Britain Bank. Buy supplies from the town's shops or the <B>[shop</B>. Skills don't gain inside the bank."),
        new("Boosts",
            "Boost scrolls drop from bosses, invasions and adventures: Skill Gain, Wealth, Bountiful Harvest, " +
            "Pet XP, Animal Affinity, Craftsmanship and Plentiful Bounty. Double-click to start one. Timers keep " +
            "running while you are offline and stack up to 4 hours. Type <B>[boosts</B> to see yours."),
        new("Skills and gains",
            "Skills gain 50% faster in dungeons and a little slower in houses; there is no gain inside the West " +
            "Britain Bank. Rare <B>skill scrolls</B> (+1.0 to a skill) drop from tougher monsters."),
        new("Pets",
            "Pets level up from kills, up to level 30, growing stronger as they go (<B>[petlevel</B>). Deeds can " +
            "bond a pet or add an extra follower slot (up to 6)."),
        new("Achievements and titles",
            "Kills, crafting, gathering and more count toward achievements with rewards. Type " +
            "<B>[achievements</B> to see your progress and <B>[title</B> to wear a title you have earned."),
        new("PvP, factions and murderers",
            "Felucca is open PvP. <B>Factions</B> are active: join at a faction stronghold.<BR><BR>" +
            "<B>UOR rules in PvP:</B> while you are fighting a player or a player's pet, skills above 100 (power scrolls) " +
            "count as 100, stats count as a 225 total (stat cap scrolls do nothing), leveled pets fight at their " +
            "unleveled strength, and talismans and sigils do nothing.<BR><BR>" +
            "Murderers suffer timed stat and skill loss (<B>[statloss</B>). Victims can post bounties, and a " +
            "murderer's carved head can be turned in to the guards. A beheaded murderer has 4 minutes to buy the " +
            "head back.<BR><BR>House rules: up to 3 accounts per household, and only one character per household " +
            "may fight other players at a time. Corpses can't be carved in Orc Cave or the Orc Fortress."),
        new("Housing",
            "Placing a house needs 1,200 skill points on your account and 24 hours played. Deeds add storage or " +
            "make a house ageless. Norton the informant sells the location of houses about to collapse."),
        new("Crafting",
            "At 120 skill, crafters have a small chance to make a <B>legendary</B> weapon or armor piece. Swamp " +
            "dragon barding can be crafted."),
        new("Fun and trade",
            "Raffle stones, slot machines and the auction stone; <B>[mail</B> sends an item to a player's bank " +
            "(100 gold postage); holiday gift boxes arrive at login during festivals."),
        new("Razor Enhanced scripts",
            "The shard's client comes with <B>Razor Enhanced</B> and a pack of scripts made for this shard, in " +
            "<I>RazorEnhanced\\Scripts\\Shard</I>: healing and bandage loops, potions, recall home, targeting, " +
            "weapon swap, trap pouches, skill trainers, lumberjacking, mining, fishing, sailing and more.<BR><BR>" +
            "In Razor Enhanced open <B>Scripting</B>, click <B>Add</B>, pick a script and press Play. Put favorites " +
            "on keys in the <B>Hot Keys</B> tab. Read <I>README.txt</I> in that folder for the full list. Please " +
            "stay at your keyboard while a looping script runs."),
        new("Player commands",
            "<B>[guide</B> this guide<BR><B>[tracker</B> show or hide the quest tracker<BR><B>[myskills</B> combat and profession skills<BR><B>[profession</B> your crafting profession<BR><B>[quest</B> your quest objective<BR><B>[classlook</B> switch between your class look and showing your gear<BR><B>[prologue</B> your starter quest objective<BR><B>[shop</B> the Shard Shop<BR><B>[organizeme</B> sort your backpack into bags<BR><B>[cmdbar</B> on-screen command buttons<BR>" +
            "<B>[rifts</B> open event dungeon rifts<BR><B>[rda</B> current dungeon adventure boss<BR>" +
            "<B>[invasions</B> current town invasion<BR><B>[boosts</B> your active boosts<BR>" +
            "<B>[petlevel</B> a pet's level<BR><B>[achievements</B> your achievements<BR>" +
            "<B>[title</B> choose a title<BR><B>[mail</B> send an item to a player's bank<BR>" +
            "<B>[talisman</B> your talisman<BR><B>[sigil 1-4</B> use a talisman sigil<BR>" +
            "<B>[fusesigils</B> fuse six identical sigils<BR>" +
            "<B>[statloss</B> your murder penalty")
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

        pm.SendMessage(0x8A5, "Welcome! Type [guide to see this shard's features, and [rifts for open event dungeons.");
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
