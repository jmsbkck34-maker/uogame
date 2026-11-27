using System;
using System.Collections.Generic;
using ModernUO.Serialization;
using Server.Items;
using Server.Multis;

namespace Server.Mobiles;

/// <summary>
/// Shard custom: an informant who, for a fee paid from the bank, reveals where a house is about
/// to collapse (IDOC). The tip he sells changes every couple of hours. Double-click him.
/// Staff place him with [add HouseInformant.
/// </summary>
[SerializationGenerator(0, false)]
public partial class HouseInformant : BaseCreature
{
    private static BaseHouse _tip;
    private static DateTime _tipExpires;

    [Constructible]
    public HouseInformant() : base(AIType.AI_Animal, FightMode.None)
    {
        InitStats(50, 50, 50);
        Body = 0x190;
        Name = "Norton";
        Title = "the informant";
        Hue = Race.Human.RandomSkinHue();
        Blessed = true;
        CantWalk = true;

        AddItem(new Cloak(0x455));
        AddItem(new LongPants(0x455));
        AddItem(new Shirt(0x1BB));
        AddItem(new Boots());
        Utility.AssignRandomHair(this);
    }

    public override bool ClickTitle => true;

    private static int Price => ServerConfiguration.GetSetting("shard.housing.informantPrice", 5000);

    private static TimeSpan TipDuration => ServerConfiguration.GetSetting("shard.housing.informantTipDuration", TimeSpan.FromHours(2));

    public override void OnDoubleClick(Mobile from)
    {
        if (!from.InRange(this, 4))
        {
            return;
        }

        var house = GetTip();
        if (house == null)
        {
            Say("No house in the land is falling down right now. Come back later, friend.");
            return;
        }

        if (!Banker.Withdraw(from, Price))
        {
            Say($"Information costs {Price:N0} gold. Come back when your bank can afford it.");
            return;
        }

        var loc = house.Sign?.Location ?? house.Location;
        var region = Region.Find(loc, house.Map);
        var where = region?.Name is { Length: > 0 } name ? $"near {name}" : "in the wilds";

        Say("*whispers* I know of a house about to fall...");
        from.SendMessage(0x35, $"Norton whispers: A house {where} at {loc.X}, {loc.Y} is about to collapse.");
    }

    private static BaseHouse GetTip()
    {
        if (_tip is { Deleted: false } && _tip.DecayLevel == DecayLevel.IDOC && Core.Now < _tipExpires)
        {
            return _tip;
        }

        var candidates = new List<BaseHouse>();
        foreach (var h in BaseHouse.AllHouses)
        {
            if (!h.Deleted && h.Map == Map.Felucca && h.DecayLevel == DecayLevel.IDOC)
            {
                candidates.Add(h);
            }
        }

        _tip = candidates.Count > 0 ? candidates.RandomElement() : null;
        _tipExpires = Core.Now + TipDuration;
        return _tip;
    }
}
