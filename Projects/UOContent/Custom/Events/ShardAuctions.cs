using System;
using System.Collections.Generic;
using ModernUO.Serialization;
using Server.Gumps;
using Server.Items;
using Server.Mobiles;
using Server.Network;
using Server.Targeting;

namespace Server.Custom.Events;

/// <summary>
/// Shard custom: community auction house. Staff place auction stones ([add AuctionStone).
/// Players double-click a stone to browse, bid (paid from the bank, refunded if outbid) or sell
/// an item from their backpack. When an auction ends the item goes to the winner's bank and
/// the gold, minus a small fee, to the seller's bank. Unsold items go back to the seller.
/// </summary>
public class ShardAuctions : GenericPersistence
{
    public class Auction
    {
        public int Id;
        public Mobile Seller;
        public Item Item;
        public int MinBid;
        public int CurrentBid;
        public Mobile HighBidder;
        public DateTime Ends;

        public int NextMinimumBid => HighBidder == null ? MinBid : CurrentBid + Math.Max(1, CurrentBid / 20);
    }

    private static readonly List<Auction> _auctions = new();
    private static int _nextId = 1;
    private static ShardAuctions _persistence;

    public static int FeePercent => ServerConfiguration.GetSetting("shard.auctions.feePercent", 5);
    public static int MaxPerSeller => ServerConfiguration.GetSetting("shard.auctions.maxPerSeller", 5);

    public ShardAuctions() : base("ShardAuctions", 10)
    {
    }

    public static IReadOnlyList<Auction> Auctions => _auctions;

    public static void Configure() => _persistence = new ShardAuctions();

    public static void Initialize() => Timer.StartTimer(TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(1), CheckEnded);

    public static Auction Find(int id) => _auctions.Find(a => a.Id == id);

    public static bool Create(Mobile seller, Item item, int minBid, TimeSpan duration)
    {
        var count = 0;
        foreach (var a in _auctions)
        {
            if (a.Seller == seller)
            {
                count++;
            }
        }

        if (count >= MaxPerSeller)
        {
            seller.SendMessage($"You may only have {MaxPerSeller} auctions at a time.");
            return false;
        }

        item.Internalize();
        _auctions.Add(new Auction
        {
            Id = _nextId++,
            Seller = seller,
            Item = item,
            MinBid = Math.Max(1, minBid),
            Ends = Core.Now + duration
        });

        seller.SendMessage(0x3F, $"Your item is up for auction for {Custom.Murder.MurderPenalty.FormatTime(duration)}.");
        return true;
    }

    public static void Bid(Mobile bidder, Auction a, int amount)
    {
        if (!_auctions.Contains(a) || Core.Now >= a.Ends)
        {
            bidder.SendMessage("That auction has ended.");
            return;
        }

        if (a.Seller == bidder)
        {
            bidder.SendMessage("You cannot bid on your own auction.");
            return;
        }

        if (amount < a.NextMinimumBid)
        {
            bidder.SendMessage($"The minimum bid is {a.NextMinimumBid:N0} gold.");
            return;
        }

        if (!Banker.Withdraw(bidder, amount))
        {
            bidder.SendMessage($"You need {amount:N0} gold in your bank to bid.");
            return;
        }

        if (a.HighBidder != null)
        {
            Banker.Deposit(a.HighBidder, a.CurrentBid);
            Notify(a.HighBidder, $"You have been outbid on an auction. Your {a.CurrentBid:N0} gold has been returned to your bank.");
        }

        a.HighBidder = bidder;
        a.CurrentBid = amount;

        // Bids in the last 5 minutes extend the auction so nobody can snipe it.
        if (a.Ends - Core.Now < TimeSpan.FromMinutes(5))
        {
            a.Ends = Core.Now + TimeSpan.FromMinutes(5);
        }

        bidder.SendMessage(0x3F, $"You are the high bidder at {amount:N0} gold.");
    }

    private static void CheckEnded()
    {
        for (var i = _auctions.Count - 1; i >= 0; i--)
        {
            var a = _auctions[i];
            if (Core.Now < a.Ends)
            {
                continue;
            }

            _auctions.RemoveAt(i);
            if (a.Item == null || a.Item.Deleted)
            {
                if (a.HighBidder != null)
                {
                    Banker.Deposit(a.HighBidder, a.CurrentBid);
                }

                continue;
            }

            if (a.HighBidder is { Deleted: false } winner && winner.BankBox != null)
            {
                winner.BankBox.DropItem(a.Item);
                Notify(winner, $"You won an auction for {a.CurrentBid:N0} gold. The item is in your bank box.");

                var payout = a.CurrentBid - a.CurrentBid * FeePercent / 100;
                if (a.Seller is { Deleted: false } seller)
                {
                    Banker.Deposit(seller, payout);
                    Notify(seller, $"Your auction sold for {a.CurrentBid:N0} gold. {payout:N0} gold (after a {FeePercent}% fee) is in your bank.");
                }
            }
            else if (a.Seller is { Deleted: false, BankBox: not null } seller)
            {
                seller.BankBox.DropItem(a.Item);
                Notify(seller, "Your auction ended without bids. The item has been returned to your bank box.");
            }
            else
            {
                a.Item.Delete();
            }
        }
    }

    private static void Notify(Mobile m, string text)
    {
        if (m.NetState != null)
        {
            m.SendMessage(0x35, text);
        }
        else if (m is PlayerMobile pm)
        {
            ShardData.SetFlag(pm, $"mail:{Core.Now.Ticks}:{text}");
        }
    }

    public override void Serialize(IGenericWriter writer)
    {
        writer.WriteEncodedInt(0); // version
        writer.WriteEncodedInt(_nextId);
        writer.WriteEncodedInt(_auctions.Count);
        foreach (var a in _auctions)
        {
            writer.WriteEncodedInt(a.Id);
            writer.Write(a.Seller);
            writer.Write(a.Item);
            writer.WriteEncodedInt(a.MinBid);
            writer.WriteEncodedInt(a.CurrentBid);
            writer.Write(a.HighBidder);
            writer.Write(a.Ends);
        }
    }

    public override void Deserialize(IGenericReader reader)
    {
        reader.ReadEncodedInt(); // version
        _nextId = reader.ReadEncodedInt();
        var count = reader.ReadEncodedInt();
        for (var i = 0; i < count; i++)
        {
            var a = new Auction
            {
                Id = reader.ReadEncodedInt(),
                Seller = reader.ReadEntity<Mobile>(),
                Item = reader.ReadEntity<Item>(),
                MinBid = reader.ReadEncodedInt(),
                CurrentBid = reader.ReadEncodedInt(),
                HighBidder = reader.ReadEntity<Mobile>(),
                Ends = reader.ReadDateTime()
            };

            if (a.Item != null)
            {
                _auctions.Add(a);
            }
        }
    }
}

[SerializationGenerator(0)]
public partial class AuctionStone : Item
{
    [Constructible(AccessLevel.GameMaster)]
    public AuctionStone() : base(0xED4)
    {
        Movable = false;
        Hue = 0x59B;
    }

    public override string DefaultName => "an auction stone";

    public override void OnDoubleClick(Mobile from)
    {
        if (!from.InRange(GetWorldLocation(), 3))
        {
            from.SendLocalizedMessage(500446);
            return;
        }

        from.SendGump(new AuctionListGump(0));
    }
}

public class AuctionListGump : DynamicGump
{
    private const int PerPage = 10;
    private readonly int _page;

    public AuctionListGump(int page) : base(80, 80) => _page = page;

    protected override void BuildLayout(ref DynamicGumpBuilder builder)
    {
        var list = ShardAuctions.Auctions;
        var pages = Math.Max(1, (list.Count + PerPage - 1) / PerPage);

        builder.AddPage();
        builder.AddBackground(0, 0, 520, 380, 9270);
        builder.AddAlphaRegion(10, 10, 500, 360);
        builder.AddHtml(20, 18, 480, 20, "<BASEFONT COLOR=#FFD700><CENTER><BIG>Auction House</BIG></CENTER></BASEFONT>");

        var y = 48;
        if (list.Count == 0)
        {
            builder.AddHtml(20, y, 480, 20, "<BASEFONT COLOR=#AAAAAA>No items are up for auction.</BASEFONT>");
        }

        for (var i = _page * PerPage; i < list.Count && i < (_page + 1) * PerPage; i++)
        {
            var a = list[i];
            var name = a.Item?.Name ?? a.Item?.ItemData.Name ?? "item";
            if (a.Item?.Amount > 1)
            {
                name = $"{a.Item.Amount} x {name}";
            }

            var bid = a.HighBidder == null ? $"min {a.MinBid:N0}" : $"bid {a.CurrentBid:N0}";
            var left = Custom.Murder.MurderPenalty.FormatTime(a.Ends > Core.Now ? a.Ends - Core.Now : TimeSpan.Zero);

            builder.AddButton(20, y, 4005, 4007, 1000 + a.Id);
            builder.AddHtml(55, y + 2, 450, 20, $"<BASEFONT COLOR=#FFFFFF>{name}</BASEFONT><BASEFONT COLOR=#AAAAAA> - {bid} - {left} left</BASEFONT>");
            y += 26;
        }

        builder.AddButton(20, 335, 4011, 4013, 1);
        builder.AddHtml(55, 337, 150, 20, "<BASEFONT COLOR=#FFFFFF>Sell an item</BASEFONT>");

        if (_page > 0)
        {
            builder.AddButton(380, 335, 4014, 4016, 2);
        }

        builder.AddHtml(415, 337, 50, 20, $"<BASEFONT COLOR=#AAAAAA>{_page + 1}/{pages}</BASEFONT>");

        if (_page < pages - 1)
        {
            builder.AddButton(465, 335, 4005, 4007, 3);
        }
    }

    public override void OnResponse(NetState state, in RelayInfo info)
    {
        var from = state.Mobile;
        switch (info.ButtonID)
        {
            case 0: return;
            case 1:
                from.SendGump(new AuctionSellGump());
                return;
            case 2:
                from.SendGump(new AuctionListGump(Math.Max(0, _page - 1)));
                return;
            case 3:
                from.SendGump(new AuctionListGump(_page + 1));
                return;
        }

        if (ShardAuctions.Find(info.ButtonID - 1000) is { } a)
        {
            from.SendGump(new AuctionBidGump(a.Id));
        }
    }
}

public class AuctionSellGump : DynamicGump
{
    public AuctionSellGump() : base(120, 120)
    {
    }

    protected override void BuildLayout(ref DynamicGumpBuilder builder)
    {
        builder.AddPage();
        builder.AddBackground(0, 0, 320, 180, 9270);
        builder.AddAlphaRegion(10, 10, 300, 160);
        builder.AddHtml(20, 18, 280, 20, "<BASEFONT COLOR=#FFD700><CENTER>Sell an Item</CENTER></BASEFONT>");
        builder.AddHtml(20, 50, 140, 20, "<BASEFONT COLOR=#FFFFFF>Minimum bid:</BASEFONT>");
        builder.AddImageTiled(160, 50, 130, 20, 0xBBC);
        builder.AddTextEntry(162, 50, 126, 20, 0, 1, "1000");
        builder.AddHtml(20, 80, 140, 20, "<BASEFONT COLOR=#FFFFFF>Hours (1-72):</BASEFONT>");
        builder.AddImageTiled(160, 80, 130, 20, 0xBBC);
        builder.AddTextEntry(162, 80, 126, 20, 0, 2, "24");
        builder.AddButton(30, 130, 4005, 4007, 1);
        builder.AddHtml(65, 132, 200, 20, "<BASEFONT COLOR=#FFFFFF>Choose item to sell</BASEFONT>");
    }

    public override void OnResponse(NetState state, in RelayInfo info)
    {
        if (info.ButtonID != 1)
        {
            return;
        }

        var from = state.Mobile;
        if (!int.TryParse(info.GetTextEntry(1), out var minBid) || minBid < 1 ||
            !int.TryParse(info.GetTextEntry(2), out var hours) || hours is < 1 or > 72)
        {
            from.SendMessage("Enter a minimum bid of at least 1 and between 1 and 72 hours.");
            return;
        }

        from.SendMessage("Target the item in your backpack to sell.");
        from.Target = new SellTarget(minBid, hours);
    }

    private class SellTarget : Target
    {
        private readonly int _minBid;
        private readonly int _hours;

        public SellTarget(int minBid, int hours) : base(-1, false, TargetFlags.None)
        {
            _minBid = minBid;
            _hours = hours;
        }

        protected override void OnTarget(Mobile from, object targeted)
        {
            if (targeted is not Item item || !item.IsChildOf(from.Backpack) || !item.Movable ||
                item.LootType is LootType.Newbied or LootType.Blessed || item is Container { Items.Count: > 0 })
            {
                from.SendMessage("You can only sell a movable, non-blessed item (or empty container) from your backpack.");
                return;
            }

            ShardAuctions.Create(from, item, _minBid, TimeSpan.FromHours(_hours));
        }
    }
}

public class AuctionBidGump : DynamicGump
{
    private readonly int _id;

    public AuctionBidGump(int id) : base(120, 120) => _id = id;

    protected override void BuildLayout(ref DynamicGumpBuilder builder)
    {
        var a = ShardAuctions.Find(_id);
        builder.AddPage();
        builder.AddBackground(0, 0, 340, 180, 9270);
        builder.AddAlphaRegion(10, 10, 320, 160);

        if (a == null)
        {
            builder.AddHtml(20, 20, 300, 20, "<BASEFONT COLOR=#FFFFFF>That auction has ended.</BASEFONT>");
            return;
        }

        var name = a.Item?.Name ?? a.Item?.ItemData.Name ?? "item";
        builder.AddHtml(20, 18, 300, 40, $"<BASEFONT COLOR=#FFD700>{name}</BASEFONT>");
        builder.AddHtml(
            20,
            60,
            300,
            20,
            $"<BASEFONT COLOR=#FFFFFF>Minimum bid: {a.NextMinimumBid:N0} gold (from your bank)</BASEFONT>"
        );
        builder.AddImageTiled(20, 90, 200, 20, 0xBBC);
        builder.AddTextEntry(22, 90, 196, 20, 0, 1, a.NextMinimumBid.ToString());
        builder.AddButton(30, 130, 4005, 4007, 1);
        builder.AddHtml(65, 132, 100, 20, "<BASEFONT COLOR=#FFFFFF>Place bid</BASEFONT>");
        builder.AddButton(190, 130, 4014, 4016, 2);
        builder.AddHtml(225, 132, 100, 20, "<BASEFONT COLOR=#FFFFFF>Back</BASEFONT>");
    }

    public override void OnResponse(NetState state, in RelayInfo info)
    {
        var from = state.Mobile;
        if (info.ButtonID == 2)
        {
            from.SendGump(new AuctionListGump(0));
            return;
        }

        if (info.ButtonID != 1 || ShardAuctions.Find(_id) is not { } a)
        {
            return;
        }

        if (!int.TryParse(info.GetTextEntry(1), out var amount))
        {
            from.SendMessage("Enter a number.");
            return;
        }

        ShardAuctions.Bid(from, a, amount);
    }
}
