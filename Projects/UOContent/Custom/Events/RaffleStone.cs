using System;
using System.Collections.Generic;
using ModernUO.Serialization;
using Server.Mobiles;

namespace Server.Custom.Events;

/// <summary>
/// Shard custom: a raffle stone. Double-click to buy a ticket (paid from the bank). When the
/// round ends, one ticket wins a share of the pot, paid to their bank, and a new round starts.
/// Staff place it with [add RaffleStone and tune it with [props.
/// </summary>
[SerializationGenerator(0)]
public partial class RaffleStone : Item
{
    [SerializableField(0)]
    [SerializedCommandProperty(AccessLevel.GameMaster)]
    private int _ticketPrice = 1000;

    [SerializableField(1)]
    [SerializedCommandProperty(AccessLevel.GameMaster)]
    private int _potPercent = 90;

    [SerializableField(2)]
    [SerializedCommandProperty(AccessLevel.GameMaster)]
    private int _roundHours = 24;

    [SerializableField(3)]
    [SerializedCommandProperty(AccessLevel.GameMaster)]
    private int _maxTicketsPerPlayer = 10;

    [SerializableField(4)]
    [SerializedCommandProperty(AccessLevel.GameMaster)]
    private DateTime _roundEnds;

    [SerializableField(5)]
    private List<Mobile> _tickets = new();

    private TimerExecutionToken _timerToken;

    [Constructible(AccessLevel.GameMaster)]
    public RaffleStone() : base(0xED4)
    {
        Movable = false;
        Hue = 0x8A5;
        _roundEnds = Core.Now + TimeSpan.FromHours(_roundHours);
        StartTimer();
    }

    public override string DefaultName => "a raffle stone";

    private int Pot => _tickets.Count * _ticketPrice * _potPercent / 100;

    private void StartTimer()
    {
        _timerToken.Cancel();
        Timer.StartTimer(TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(1), CheckRound, out _timerToken);
    }

    public override void OnSingleClick(Mobile from)
    {
        base.OnSingleClick(from);
        LabelTo(from, $"Pot: {Pot:N0} gold, {_tickets.Count} tickets, draws in {Murder.MurderPenalty.FormatTime(_roundEnds - Core.Now)}");
    }

    public override void OnDoubleClick(Mobile from)
    {
        if (from is not PlayerMobile || !from.InRange(GetWorldLocation(), 3))
        {
            from.SendLocalizedMessage(500446); // That is too far away.
            return;
        }

        var mine = 0;
        foreach (var m in _tickets)
        {
            if (m == from)
            {
                mine++;
            }
        }

        if (mine >= _maxTicketsPerPlayer)
        {
            from.SendMessage($"You already hold the maximum of {_maxTicketsPerPlayer} tickets this round.");
            return;
        }

        if (!Banker.Withdraw(from, _ticketPrice))
        {
            from.SendMessage($"A ticket costs {_ticketPrice:N0} gold from your bank.");
            return;
        }

        _tickets.Add(from);
        this.MarkDirty();
        from.SendMessage(0x3F, $"You buy a raffle ticket ({mine + 1} this round). The pot is now {Pot:N0} gold.");
    }

    private void CheckRound()
    {
        if (Deleted || Core.Now < _roundEnds)
        {
            return;
        }

        if (_tickets.Count > 0)
        {
            var winner = _tickets.RandomElement();
            var pot = Pot;
            if (winner is { Deleted: false })
            {
                Banker.Deposit(winner, pot);
                winner.SendMessage(0x35, $"You won the raffle! {pot:N0} gold has been placed in your bank.");
                World.Broadcast(0x35, false, $"{winner.Name} has won the raffle and {pot:N0} gold!");
            }
        }

        _tickets.Clear();
        RoundEnds = Core.Now + TimeSpan.FromHours(Math.Max(1, _roundHours));
        this.MarkDirty();
    }

    public override void OnDelete()
    {
        _timerToken.Cancel();

        // Refund outstanding tickets.
        foreach (var m in _tickets)
        {
            if (m is { Deleted: false })
            {
                Banker.Deposit(m, _ticketPrice);
            }
        }

        base.OnDelete();
    }

    [AfterDeserialization]
    private void AfterDeserialization() => StartTimer();
}

/// <summary>
/// Shard custom: a slot machine. Double-click to spin for a fixed bet paid from the bank.
/// Staff place it with [add SlotMachine. Players gamble at their own risk.
/// </summary>
[SerializationGenerator(0)]
public partial class SlotMachine : Item
{
    private static readonly string[] _symbols = { "Cherry", "Bell", "Bar", "Ankh", "Dragon", "Seven" };

    // Payout multiplier for three of a kind, by symbol index. Two cherries pay 2x.
    private static readonly int[] _payouts = { 5, 10, 15, 25, 50, 100 };

    [SerializableField(0)]
    [SerializedCommandProperty(AccessLevel.GameMaster)]
    private int _bet = 100;

    [Constructible(AccessLevel.GameMaster)]
    public SlotMachine() : base(0x1F0D)
    {
        Movable = false;
        Hue = 0x47E;
    }

    public override string DefaultName => "a slot machine";

    public override void OnSingleClick(Mobile from)
    {
        base.OnSingleClick(from);
        LabelTo(from, $"{_bet:N0} gold per spin");
    }

    public override void OnDoubleClick(Mobile from)
    {
        if (!from.InRange(GetWorldLocation(), 2))
        {
            from.SendLocalizedMessage(500446);
            return;
        }

        if (!Banker.Withdraw(from, _bet))
        {
            from.SendMessage($"A spin costs {_bet:N0} gold from your bank.");
            return;
        }

        // Weighted reels: low symbols are common, high symbols are rare.
        var a = Spin();
        var b = Spin();
        var c = Spin();
        from.PlaySound(0x2E6);
        from.SendMessage($"[ {_symbols[a]} | {_symbols[b]} | {_symbols[c]} ]");

        var win = 0;
        if (a == b && b == c)
        {
            win = _bet * _payouts[a];
        }
        else if (a == 0 && b == 0 || b == 0 && c == 0)
        {
            win = _bet * 2;
        }

        if (win > 0)
        {
            Banker.Deposit(from, win);
            from.PlaySound(0x2E5);
            from.SendMessage(0x3F, $"You win {win:N0} gold! It has been placed in your bank.");
            if (win >= _bet * 50)
            {
                World.Broadcast(0x35, false, $"JACKPOT! {from.Name} just won {win:N0} gold on a slot machine!");
            }
        }
    }

    private static int Spin()
    {
        var roll = Utility.Random(100);
        return roll switch
        {
            < 30 => 0,
            < 55 => 1,
            < 73 => 2,
            < 86 => 3,
            < 95 => 4,
            _    => 5
        };
    }
}
