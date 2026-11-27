using System;
using System.Collections.Generic;
using System.Text;
using ModernUO.CodeGeneratedEvents;
using Server.Mobiles;

namespace Server.Custom.Boosts;

public enum BoostType
{
    SkillGain,
    Wealth,
    Harvest,
    PetXP,
    AnimalAffinity,
    Craftsmanship,
    PlentifulBounty
}

/// <summary>
/// Shard custom: consumable boosts. A boost scroll starts a timer on the player; the timer keeps
/// running while logged out. Using another scroll of the same type adds time, up to a cap.
/// </summary>
public class ShardBoosts : GenericPersistence
{
    private static readonly Dictionary<PlayerMobile, Dictionary<BoostType, DateTime>> _active = new();
    private static ShardBoosts _persistence;

    public static int SkillGainPercent { get; private set; }
    public static int WealthPercent { get; private set; }
    public static int HarvestDoubleChance { get; private set; }
    public static TimeSpan MaxStack { get; private set; }
    public static int PetXPPercent { get; private set; }
    public static int CraftsmanshipPercent { get; private set; }
    public static int PlentifulBountyPercent { get; private set; }

    public ShardBoosts() : base("ShardBoosts", 10)
    {
    }

    public static void Configure()
    {
        SkillGainPercent = ServerConfiguration.GetOrUpdateSetting("shard.boosts.skillGainBonusPercent", 50);
        WealthPercent = ServerConfiguration.GetOrUpdateSetting("shard.boosts.wealthBonusPercent", 50);
        HarvestDoubleChance = ServerConfiguration.GetOrUpdateSetting("shard.boosts.harvestDoubleChancePercent", 25);
        MaxStack = ServerConfiguration.GetOrUpdateSetting("shard.boosts.maxStack", TimeSpan.FromHours(4));
        PetXPPercent = ServerConfiguration.GetOrUpdateSetting("shard.boosts.petXPBonusPercent", 50);
        CraftsmanshipPercent = ServerConfiguration.GetOrUpdateSetting("shard.boosts.craftsmanshipExceptionalPercent", 10);
        PlentifulBountyPercent = ServerConfiguration.GetOrUpdateSetting("shard.boosts.plentifulBountyChancePercent", 20);

        _persistence = new ShardBoosts();
    }

    public static void Initialize()
    {
        CommandSystem.Register("Boosts", AccessLevel.Player, e => SendStatus(e.Mobile));
    }

    public static string GetName(BoostType type) => type switch
    {
        BoostType.SkillGain => "Skill Gain",
        BoostType.Wealth    => "Wealth",
        BoostType.Harvest   => "Bountiful Harvest",
        BoostType.PetXP     => "Pet Experience",
        BoostType.AnimalAffinity => "Animal Affinity",
        BoostType.Craftsmanship  => "Craftsmanship",
        BoostType.PlentifulBounty => "Plentiful Bounty",
        _                   => type.ToString()
    };

    public static string GetDescription(BoostType type) => type switch
    {
        BoostType.SkillGain => $"+{SkillGainPercent}% skill gain chance",
        BoostType.Wealth    => $"+{WealthPercent}% gold from creatures you kill",
        BoostType.Harvest   => $"{HarvestDoubleChance}% chance to double mining, lumberjacking and fishing yields",
        BoostType.PetXP     => $"+{PetXPPercent}% experience for your pets",
        BoostType.AnimalAffinity => "your pets always obey you",
        BoostType.Craftsmanship  => $"+{CraftsmanshipPercent}% chance to craft exceptional items",
        BoostType.PlentifulBounty => $"{PlentifulBountyPercent}% chance of a bonus gem from kills, and double summoning crystal chance",
        _                   => ""
    };

    public static bool IsActive(Mobile m, BoostType type) =>
        m is PlayerMobile pm && _active.TryGetValue(pm, out var boosts) &&
        boosts.TryGetValue(type, out var expiry) && expiry > Core.Now;

    /// <summary>Adds time to a boost. Returns false if the boost is already at the stacking cap.</summary>
    public static bool Activate(PlayerMobile pm, BoostType type, TimeSpan duration)
    {
        if (!_active.TryGetValue(pm, out var boosts))
        {
            _active[pm] = boosts = new Dictionary<BoostType, DateTime>();
        }

        var start = boosts.TryGetValue(type, out var current) && current > Core.Now ? current : Core.Now;
        if (start - Core.Now >= MaxStack)
        {
            return false;
        }

        var expiry = start + duration;
        if (expiry - Core.Now > MaxStack)
        {
            expiry = Core.Now + MaxStack;
        }

        boosts[type] = expiry;
        return true;
    }

    public static TimeSpan GetRemaining(PlayerMobile pm, BoostType type) =>
        _active.TryGetValue(pm, out var boosts) && boosts.TryGetValue(type, out var expiry) && expiry > Core.Now
            ? expiry - Core.Now
            : TimeSpan.Zero;

    // ----- Effects used by hooks -----

    public static double GetSkillGainMultiplier(Mobile m) =>
        IsActive(m, BoostType.SkillGain) ? 1.0 + SkillGainPercent / 100.0 : 1.0;

    public static int ApplyWealth(Mobile m, int gold) =>
        IsActive(m, BoostType.Wealth) ? gold + gold * WealthPercent / 100 : gold;

    public static bool HasAnimalAffinity(Mobile m) => IsActive(m, BoostType.AnimalAffinity);

    public static double GetCraftExceptionalBonus(Mobile m) =>
        IsActive(m, BoostType.Craftsmanship) ? CraftsmanshipPercent / 100.0 : 0.0;

    public static int ApplyHarvest(Mobile m, int amount) =>
        IsActive(m, BoostType.Harvest) && Utility.Random(100) < HarvestDoubleChance ? amount * 2 : amount;

    public static void SendStatus(Mobile m)
    {
        if (m is not PlayerMobile pm)
        {
            return;
        }

        var sb = new StringBuilder();
        foreach (var type in Enum.GetValues<BoostType>())
        {
            var left = GetRemaining(pm, type);
            if (left > TimeSpan.Zero)
            {
                sb.Append($"{GetName(type)}: {Murder.MurderPenalty.FormatTime(left)} left. ");
            }
        }

        pm.SendMessage(sb.Length > 0 ? sb.ToString() : "You have no active boosts.");
    }

    [OnEvent(nameof(PlayerMobile.PlayerDeletedEvent))]
    public static void OnPlayerDeleted(Mobile m)
    {
        if (m is PlayerMobile pm)
        {
            _active.Remove(pm);
        }
    }

    public override void Serialize(IGenericWriter writer)
    {
        writer.WriteEncodedInt(0); // version

        // Drop expired entries while saving.
        var count = 0;
        foreach (var (_, boosts) in _active)
        {
            foreach (var (_, expiry) in boosts)
            {
                if (expiry > Core.Now)
                {
                    count++;
                }
            }
        }

        writer.WriteEncodedInt(count);
        foreach (var (pm, boosts) in _active)
        {
            foreach (var (type, expiry) in boosts)
            {
                if (expiry > Core.Now)
                {
                    writer.Write(pm);
                    writer.WriteEncodedInt((int)type);
                    writer.Write(expiry);
                }
            }
        }
    }

    public override void Deserialize(IGenericReader reader)
    {
        reader.ReadEncodedInt(); // version
        var count = reader.ReadEncodedInt();
        for (var i = 0; i < count; i++)
        {
            var pm = reader.ReadEntity<PlayerMobile>();
            var type = (BoostType)reader.ReadEncodedInt();
            var expiry = reader.ReadDateTime();

            if (pm == null)
            {
                continue;
            }

            if (!_active.TryGetValue(pm, out var boosts))
            {
                _active[pm] = boosts = new Dictionary<BoostType, DateTime>();
            }

            boosts[type] = expiry;
        }
    }
}
