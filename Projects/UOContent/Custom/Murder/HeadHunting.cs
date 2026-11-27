using System;
using System.Collections.Generic;
using Server.Gumps;
using Server.Items;
using Server.Mobiles;
using Server.Network;

namespace Server.Custom.Murder;

/// <summary>
/// Shard custom: when a murderer's head is carved, the murderer is offered a short window to
/// buy the head back from the guards. Paying destroys the head and avoids the murder penalty.
/// Declining, or letting the window run out, starts the timed <see cref="MurderPenalty"/>.
/// Heads stay redeemable at guards for player bounties until <see cref="HeadExpiry"/> passes.
/// </summary>
public static class HeadHunting
{
    private static readonly Dictionary<PlayerMobile, PendingBuyBack> _pending = new();

    public static bool Enabled { get; private set; }
    public static int BuyBackCost { get; private set; }
    public static TimeSpan BuyBackWindow { get; private set; }
    public static TimeSpan HeadExpiry { get; private set; }
    public static int MaxBountyPerReport { get; private set; }

    public static void Configure()
    {
        Enabled = ServerConfiguration.GetOrUpdateSetting("shard.headHunting.enabled", true);
        BuyBackCost = ServerConfiguration.GetOrUpdateSetting("shard.headHunting.buyBackCost", 35000);
        BuyBackWindow = ServerConfiguration.GetOrUpdateSetting("shard.headHunting.buyBackWindow", TimeSpan.FromMinutes(4));
        HeadExpiry = ServerConfiguration.GetOrUpdateSetting("shard.headHunting.headExpiry", TimeSpan.FromHours(10));
        MaxBountyPerReport = ServerConfiguration.GetOrUpdateSetting("shard.bounty.maxPerReport", 25000);
        _noCarveRegions = ServerConfiguration.GetOrUpdateSetting("shard.headHunting.noCarveRegions", "Orc Cave,Orc Fortress")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }

    private static string[] _noCarveRegions = Array.Empty<string>();

    /// <summary>Player corpses cannot be carved in these regions (comma separated region names).</summary>
    public static bool IsNoCarveZone(Item corpse)
    {
        var region = Region.Find(corpse.GetWorldLocation(), corpse.Map);
        foreach (var name in _noCarveRegions)
        {
            if (region.IsPartOf(name))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Called from Corpse carving after a player's head has been created.</summary>
    public static void OnHeadCarved(Mobile carver, Head head, PlayerMobile victim)
    {
        if (!Enabled || victim == null || !victim.Murderer || carver == victim)
        {
            return;
        }

        head.BountyTarget = victim;

        if (_pending.Remove(victim, out var old))
        {
            old.Timer.Stop();
        }

        var pending = new PendingBuyBack(victim, head);
        _pending[victim] = pending;

        victim.SendMessage(0x22, $"{carver.Name} has taken your head! The guards will sell it back to you for {BuyBackCost:N0} gold.");
        victim.SendGump(new HeadBuyBackGump(victim));
    }

    /// <summary>Called when a head is turned in to a guard. Any open buy-back offer ends in a penalty.</summary>
    public static void OnHeadTurnedIn(Head head)
    {
        if (head.BountyTarget is { } victim && _pending.TryGetValue(victim, out var pending) && pending.Head == head)
        {
            Resolve(victim, paid: false);
        }
    }

    public static bool HasPending(PlayerMobile pm) => _pending.ContainsKey(pm);

    public static void TryBuyBack(PlayerMobile pm)
    {
        if (!_pending.ContainsKey(pm))
        {
            pm.SendMessage("There is no offer to buy back your head.");
            return;
        }

        if (Banker.GetBalance(pm) < BuyBackCost || !Banker.Withdraw(pm, BuyBackCost))
        {
            pm.SendMessage(0x22, $"You do not have {BuyBackCost:N0} gold in your bank.");
            pm.SendGump(new HeadBuyBackGump(pm));
            return;
        }

        Resolve(pm, paid: true);
    }

    public static void Decline(PlayerMobile pm) => Resolve(pm, paid: false);

    private static void Resolve(PlayerMobile pm, bool paid)
    {
        if (!_pending.Remove(pm, out var pending))
        {
            return;
        }

        pending.Timer.Stop();
        pm.CloseGump<HeadBuyBackGump>();

        if (paid)
        {
            var head = pending.Head;
            if (head is { Deleted: false })
            {
                if (head.RootParent is Mobile holder && holder != pm)
                {
                    holder.SendMessage("The guards have confiscated the head you were carrying.");
                }

                head.Delete();
            }

            pm.SendMessage(0x3F, $"You pay {BuyBackCost:N0} gold and the guards return your head. You escape punishment this time.");
        }
        else
        {
            MurderPenalty.Apply(pm);
        }
    }

    private class PendingBuyBack
    {
        public PlayerMobile Victim { get; }
        public Head Head { get; }
        public Timer Timer { get; }

        public PendingBuyBack(PlayerMobile victim, Head head)
        {
            Victim = victim;
            Head = head;
            Timer = Timer.DelayCall(BuyBackWindow, () => Resolve(victim, paid: false));
        }
    }
}

public class HeadBuyBackGump : DynamicGump
{
    private readonly PlayerMobile _player;

    public override bool Singleton => true;

    public HeadBuyBackGump(PlayerMobile player) : base(150, 150) => _player = player;

    protected override void BuildLayout(ref DynamicGumpBuilder builder)
    {
        builder.SetNoClose();
        builder.SetNoResize();

        builder.AddPage();
        builder.AddBackground(0, 0, 360, 220, 9270);
        builder.AddAlphaRegion(10, 10, 340, 200);

        builder.AddHtml(20, 20, 320, 25, "<BASEFONT COLOR=#FF4444><CENTER><BIG>Your Head Has Been Taken</BIG></CENTER></BASEFONT>");
        builder.AddHtml(
            20,
            55,
            320,
            90,
            $"<BASEFONT COLOR=#FFFFFF>The guards will sell your head back for <B>{HeadHunting.BuyBackCost:N0}</B> gold from your bank. " +
            $"Pay within {MurderPenalty.FormatTime(HeadHunting.BuyBackWindow)} to escape punishment, or suffer " +
            $"{MurderPenalty.LossPercent}% stat and skill loss for {MurderPenalty.FormatTime(MurderPenalty.PerMurder)} per murder " +
            $"(up to {MurderPenalty.FormatTime(MurderPenalty.MaxDuration)}).</BASEFONT>"
        );

        builder.AddButton(30, 165, 4005, 4007, 1);
        builder.AddHtml(65, 167, 120, 20, "<BASEFONT COLOR=#FFFFFF>Pay the guards</BASEFONT>");

        builder.AddButton(200, 165, 4017, 4019, 2);
        builder.AddHtml(235, 167, 120, 20, "<BASEFONT COLOR=#FFFFFF>Refuse</BASEFONT>");
    }

    public override void OnResponse(NetState state, in RelayInfo info)
    {
        switch (info.ButtonID)
        {
            case 1:
                {
                    HeadHunting.TryBuyBack(_player);
                    break;
                }
            case 2:
                {
                    HeadHunting.Decline(_player);
                    break;
                }
        }
    }
}
