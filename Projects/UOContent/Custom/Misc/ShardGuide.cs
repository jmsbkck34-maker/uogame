using ModernUO.CodeGeneratedEvents;
using Server.Gumps;
using Server.Mobiles;
using Server.Network;

namespace Server.Custom.Misc;

/// <summary>
/// Shard custom: [guide shows every custom feature of the shard and how to try it.
/// Players are reminded of it when they log in.
/// </summary>
public static class ShardGuide
{
    public record Topic(string Title, string Html);

    public static readonly Topic[] Topics =
    {
        new("Event dungeons (rifts)",
            "Five custom dungeons are sealed until a rift opens. Slaying a powerful creature (dragons, daemons, " +
            "liches, balrons and the like) has a small chance to tear a rift open where it died; the whole shard " +
            "is told. Type <B>[rifts</B> to find open rifts.<BR><BR>" +
            "Inside, every kill counts toward the dungeon's master. When enough creatures fall, the master rises. " +
            "Its slayers win a legendary power scroll, gold, chances at power scrolls and stat cap scrolls, the " +
            "dungeon's unique weapon or armor, and rarely an <B>Ascendant power scroll</B> that raises a skill to 125. " +
            "The rift collapses 45 minutes after it opens (5 minutes after the master dies)."),
        new("West Britain Bank hub",
            "A row of vendors stands outside the West Britain Bank, next to a <B>supply shelf</B>: double-click it " +
            "for free kits (reagents, healing, arrows, tools, food) every few hours, and its <B>Catalog</B> for any " +
            "weapon, armor piece or crafting resource."),
        new("Dungeon bosses and crystals",
            "Monsters in dungeons drop <B>summoning crystals</B>. Offer them at a boss altar to summon its boss. " +
            "Type <B>[rda</B> to find the current Random Dungeon Adventure boss, which appears in a random dungeon " +
            "every hour or so."),
        new("Boosts",
            "Boost scrolls drop from bosses: Skill Gain, Wealth, Bountiful Harvest, Pet XP, Animal Affinity, " +
            "Craftsmanship and Plentiful Bounty. Double-click to start one. Type <B>[boosts</B> to see yours."),
        new("Skills and gains",
            "Skills gain 50% faster in dungeons and a little slower in houses; there is no gain inside the West " +
            "Britain Bank. Rare <B>skill scrolls</B> (+1.0) drop from tougher monsters."),
        new("Pets",
            "Pets level up from kills, up to level 30 (<B>[petlevel</B>). Deeds can bond a pet or add a sixth " +
            "follower slot."),
        new("Achievements and titles",
            "Type <B>[achievements</B> to see your progress and <B>[title</B> to wear a title you have earned."),
        new("Murderers and bounties",
            "Murderers suffer timed stat and skill loss (<B>[statloss</B>). Victims can post bounties, and a " +
            "murderer's carved head can be turned in to the guards. A beheaded murderer has 4 minutes to buy the " +
            "head back."),
        new("Housing",
            "Placing a house needs 1,200 skill points on your account and 24 hours played. Norton the informant " +
            "sells the location of houses about to collapse."),
        new("Fun and trade",
            "Raffle stones, slot machines and the auction stone; <B>[mail</B> sends an item to a player's bank; " +
            "holiday gift boxes arrive at login during festivals; monster contracts pay for slaying creatures."),
        new("Crafting",
            "At 120 skill, crafters have a small chance to make a <B>legendary</B> weapon or armor piece. Swamp " +
            "dragon barding can be crafted.")
    };

    public static void Initialize()
    {
        CommandSystem.Register("Guide", AccessLevel.Player, e => e.Mobile.SendGump(new ShardGuideGump()));
    }

    [OnEvent(nameof(PlayerMobile.PlayerLoginEvent))]
    public static void OnLogin(PlayerMobile pm)
    {
        pm.SendMessage(0x8A5, "Welcome! Type [guide to see this shard's features, and [rifts for open event dungeons.");
    }
}

public class ShardGuideGump : DynamicGump
{
    private readonly int _topic;

    public override bool Singleton => true;

    public ShardGuideGump(int topic = 0) : base(80, 60) => _topic = topic;

    protected override void BuildLayout(ref DynamicGumpBuilder builder)
    {
        var topics = ShardGuide.Topics;
        builder.AddPage();
        builder.AddBackground(0, 0, 640, 440, 9270);
        builder.AddAlphaRegion(10, 10, 620, 420);
        builder.AddHtml(20, 18, 600, 20, "<BASEFONT COLOR=#FFD700><CENTER><BIG>Shard Guide</BIG></CENTER></BASEFONT>");

        var y = 50;
        for (var i = 0; i < topics.Length; i++)
        {
            builder.AddButton(20, y, i == _topic ? 4006 : 4005, 4007, i + 1);
            var color = i == _topic ? "#FFD700" : "#FFFFFF";
            builder.AddHtml(55, y + 2, 180, 20, $"<BASEFONT COLOR={color}>{topics[i].Title}</BASEFONT>");
            y += 32;
        }

        var t = topics[_topic];
        builder.AddHtml(250, 50, 370, 22, $"<BASEFONT COLOR=#FFD700><BIG>{t.Title}</BIG></BASEFONT>");
        builder.AddHtml(250, 78, 370, 340, $"<BASEFONT COLOR=#FFFFFF>{t.Html}</BASEFONT>", scrollbar: true);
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
