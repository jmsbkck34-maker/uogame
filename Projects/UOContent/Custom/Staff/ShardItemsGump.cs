using System;
using Server.Custom.Contracts;
using Server.Custom.Deeds;
using Server.Custom.Events;
using Server.Gumps;
using Server.Mobiles;
using Server.Network;

namespace Server.Custom.Staff;

/// <summary>Shard custom: second page of the owner panel. Hands out custom items and places event objects.</summary>
public class ShardItemsGump : DynamicGump
{
    private record Entry(string Label, Func<Mobile, Item> Make, bool PlaceAtFeet);

    private static readonly Entry[] _entries =
    {
        new("Pet bonding deed", _ => new PetBondingDeed(), false),
        new("Follower slot deed", _ => new FollowerSlotDeed(), false),
        new("Slayer deed (random)", _ => new SlayerDeed(), false),
        new("House storage deed", _ => new HouseStorageDeed(), false),
        new("Ageless house deed", _ => new AgelessHouseDeed(), false),
        new("Champion perk (altar reset)", _ => new ChampionPerkDeed(), false),
        new("Skill scroll (random skill)", _ => new ShardSkillScroll(), false),
        new("Monster contract (orcs)", _ => new MonsterContract("Orc", 10, 2000), false),
        new("Place raffle stone here", _ => new RaffleStone(), true),
        new("Place slot machine here", _ => new SlotMachine(), true),
        new("Place auction stone here", _ => new AuctionStone(), true),
        new("Place kill totem here (1,000 kills)", _ => new Bosses.KillTotem(), true)
    };

    private const int BtnInformant = 900;
    private const int BtnRda = 901;
    private const int BtnBack = 902;
    private const int BtnDungeons = 903;
    private const int BtnHub = 904;

    private readonly PlayerMobile _pm;

    public override bool Singleton => true;

    public ShardItemsGump(PlayerMobile pm) : base(60, 60) => _pm = pm;

    protected override void BuildLayout(ref DynamicGumpBuilder builder)
    {
        var height = 90 + (_entries.Length + 5) * 24;
        builder.AddPage();
        builder.AddBackground(0, 0, 340, height, 9270);
        builder.AddAlphaRegion(10, 10, 320, height - 20);
        builder.AddHtml(20, 18, 300, 20, "<BASEFONT COLOR=#FFD700><CENTER><BIG>Items and Events</BIG></CENTER></BASEFONT>");

        var y = 50;
        for (var i = 0; i < _entries.Length; i++)
        {
            builder.AddButton(25, y, 4005, 4007, i + 1);
            builder.AddHtml(60, y + 2, 260, 20, $"<BASEFONT COLOR=#FFFFFF>{_entries[i].Label}</BASEFONT>");
            y += 24;
        }

        builder.AddButton(25, y, 4005, 4007, BtnInformant);
        builder.AddHtml(60, y + 2, 260, 20, "<BASEFONT COLOR=#FFFFFF>Place house informant (Norton) here</BASEFONT>");
        y += 24;

        builder.AddButton(25, y, 4005, 4007, BtnRda);
        builder.AddHtml(60, y + 2, 260, 20, "<BASEFONT COLOR=#FFFFFF>Start a dungeon adventure now</BASEFONT>");
        y += 24;

        builder.AddButton(25, y, 4005, 4007, BtnDungeons);
        builder.AddHtml(60, y + 2, 260, 20, "<BASEFONT COLOR=#FFFFFF>Rebuild custom dungeons (portals, spawns, bosses)</BASEFONT>");
        y += 24;

        builder.AddButton(25, y, 4005, 4007, BtnHub);
        builder.AddHtml(60, y + 2, 260, 20, "<BASEFONT COLOR=#FFFFFF>Remove West Britain Bank hub (vendors, shelf)</BASEFONT>");
        y += 24;

        builder.AddButton(25, y, 4014, 4016, BtnBack);
        builder.AddHtml(60, y + 2, 260, 20, "<BASEFONT COLOR=#FFFFFF>Back to panel</BASEFONT>");
    }

    public override void OnResponse(NetState state, in RelayInfo info)
    {
        if (info.ButtonID == 0 || !ShardControlPanel.IsShardOwner(_pm))
        {
            return;
        }

        switch (info.ButtonID)
        {
            case BtnBack:
                _pm.SendGump(new ShardControlGump(_pm));
                return;
            case BtnInformant:
                new HouseInformant().MoveToWorld(_pm.Location, _pm.Map);
                _pm.SendMessage("Norton the informant has been placed.");
                break;
            case BtnHub:
                _pm.SendMessage(0x3F, $"Bank hub removed ({Hub.BankHub.Clear()} vendors and shelves). Use [supply for the shelf.");
                break;
            case BtnDungeons:
                Dungeons.ShardDungeons.Build(_pm);
                break;
            case BtnRda:
                _pm.SendMessage(DungeonAdventures.Start() ? "A dungeon adventure has begun. Type [rda for its location." : "An adventure is already running.");
                break;
            default:
                {
                    var index = info.ButtonID - 1;
                    if (index >= 0 && index < _entries.Length)
                    {
                        var entry = _entries[index];
                        var item = entry.Make(_pm);
                        if (entry.PlaceAtFeet)
                        {
                            item.MoveToWorld(_pm.Location, _pm.Map);
                        }
                        else
                        {
                            _pm.AddToBackpack(item);
                        }

                        _pm.SendMessage($"{entry.Label}: done.");
                    }

                    break;
                }
        }

        _pm.SendGump(new ShardItemsGump(_pm));
    }
}
