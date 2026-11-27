using System;
using ModernUO.CodeGeneratedEvents;
using Server.Custom.Boosts;
using Server.Items;
using Server.Mobiles;

namespace Server.Custom.Events;

/// <summary>
/// Shard custom: one-time gifts given at login.
/// - Starter kit for new (Young) characters: gold, reagents and a leather suit.
/// - Holiday gifts: once per character per holiday each year, during the holiday window.
/// </summary>
public static class PlayerGifts
{
    private record Holiday(string Key, string Name, int StartMonth, int StartDay, int EndMonth, int EndDay, int Hue);

    private static readonly Holiday[] _holidays =
    {
        new("valentine", "Valentine's Day", 2, 10, 2, 16, 0x26),
        new("easter", "Spring Festival", 4, 1, 4, 20, 0x48D),
        new("halloween", "Halloween", 10, 20, 11, 2, 0x2B),
        new("thanksgiving", "Harvest Festival", 11, 20, 11, 30, 0x2E),
        new("christmas", "Winter Festival", 12, 15, 12, 31, 0x21),
        new("newyear", "New Year", 1, 1, 1, 7, 0x35)
    };

    public static bool StarterKitEnabled { get; private set; }
    public static bool HolidaysEnabled { get; private set; }

    public static void Configure()
    {
        StarterKitEnabled = ServerConfiguration.GetOrUpdateSetting("shard.gifts.starterKit", true);
        HolidaysEnabled = ServerConfiguration.GetOrUpdateSetting("shard.gifts.holidays", true);
    }

    [OnEvent(nameof(PlayerMobile.PlayerLoginEvent))]
    public static void OnLogin(PlayerMobile pm)
    {
        if (StarterKitEnabled && pm.Young && ShardData.SetFlag(pm, "starterkit"))
        {
            GiveStarterKit(pm);
        }

        if (!HolidaysEnabled)
        {
            return;
        }

        var today = Core.Now;
        foreach (var h in _holidays)
        {
            var start = new DateTime(today.Year, h.StartMonth, h.StartDay);
            var end = new DateTime(today.Year, h.EndMonth, h.EndDay, 23, 59, 59);
            if (today >= start && today <= end && ShardData.SetFlag(pm, $"holiday:{h.Key}:{today.Year}"))
            {
                GiveHolidayGift(pm, h);
            }
        }
    }

    private static void GiveStarterKit(PlayerMobile pm)
    {
        var bag = new Bag { Name = "a starter kit", Hue = 0x48D };
        bag.DropItem(new Gold(500));

        foreach (var reagent in new Item[]
                 {
                     new BlackPearl(50), new Bloodmoss(50), new Garlic(50), new Ginseng(50),
                     new MandrakeRoot(50), new Nightshade(50), new SulfurousAsh(50), new SpidersSilk(50)
                 })
        {
            bag.DropItem(reagent);
        }

        foreach (var armor in new Item[]
                 {
                     new LeatherChest(), new LeatherLegs(), new LeatherArms(), new LeatherGloves(),
                     new LeatherGorget(), new LeatherCap()
                 })
        {
            armor.LootType = LootType.Newbied;
            bag.DropItem(armor);
        }

        pm.AddToBackpack(bag);
        pm.SendMessage(0x3F, "Welcome! A starter kit has been placed in your backpack. Type [cmdbar for commands.");
    }

    private static void GiveHolidayGift(PlayerMobile pm, Holiday h)
    {
        var box = new GiftBox { Name = $"a {h.Name} gift ({Core.Now.Year})", Hue = h.Hue };
        box.DropItem(BoostScroll.CreateRandom(60));
        box.DropItem(new Gold(1000));

        var cloak = new Cloak(h.Hue) { Name = $"a {h.Name} cloak ({Core.Now.Year})", LootType = LootType.Blessed };
        box.DropItem(cloak);

        pm.AddToBackpack(box);
        pm.SendMessage(0x35, $"Happy {h.Name}! A gift has been placed in your backpack.");
    }
}
