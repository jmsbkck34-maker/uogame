using System;
using System.Collections.Generic;
using ModernUO.Serialization;

namespace Server.Custom.Bosses;

/// <summary>
/// Shard custom: crystals drop from dungeon monsters and are offered at a <see cref="BossAltar"/>
/// to summon a boss. They crumble a fixed time after dropping. When stacks merge, the stack
/// keeps the expiry of the stack it was dropped onto.
/// </summary>
[SerializationGenerator(0)]
public partial class BossCrystal : Item
{
    private static readonly HashSet<BossCrystal> _all = new();

    public static TimeSpan Lifetime { get; private set; }
    public static int DropChancePercent { get; private set; }

    [SerializableField(0)]
    [SerializedCommandProperty(AccessLevel.GameMaster)]
    private DateTime _expires;

    public static void Configure()
    {
        Lifetime = ServerConfiguration.GetOrUpdateSetting("shard.bosses.crystalLifetime", TimeSpan.FromHours(24));
        DropChancePercent = ServerConfiguration.GetOrUpdateSetting("shard.bosses.crystalDropChancePercent", 5);
    }

    public static void Initialize()
    {
        Timer.StartTimer(TimeSpan.FromMinutes(5), TimeSpan.FromMinutes(5), Sweep);
    }

    [Constructible]
    public BossCrystal(int amount = 1) : base(0x1F1C)
    {
        Stackable = true;
        Amount = Math.Max(1, amount);
        Hue = 0x47E;
        Weight = 0.1;
        _expires = Core.Now + Lifetime;
        _all.Add(this);
    }

    public override string DefaultName => "a summoning crystal";

    public override void OnSingleClick(Mobile from)
    {
        base.OnSingleClick(from);

        var left = _expires - Core.Now;
        LabelTo(from, left > TimeSpan.Zero ? $"crumbles in {Murder.MurderPenalty.FormatTime(left)}" : "crumbling");
    }

    public bool IsExpired => Core.Now >= _expires;

    public override void OnDelete()
    {
        _all.Remove(this);
        base.OnDelete();
    }

    [AfterDeserialization]
    private void AfterDeserialization() => _all.Add(this);

    private static void Sweep()
    {
        List<BossCrystal> expired = null;
        foreach (var c in _all)
        {
            if (c.IsExpired)
            {
                (expired ??= new List<BossCrystal>()).Add(c);
            }
        }

        if (expired == null)
        {
            return;
        }

        foreach (var c in expired)
        {
            if (c.RootParent is Mobile m)
            {
                m.SendMessage("Your summoning crystals crumble to dust.");
            }

            c.Delete();
        }
    }
}
