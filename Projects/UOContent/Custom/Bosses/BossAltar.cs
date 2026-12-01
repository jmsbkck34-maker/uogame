using System;
using System.Collections.Generic;
using ModernUO.Serialization;
using Server.Custom.Boosts;
using Server.Mobiles;

namespace Server.Custom.Bosses;

/// <summary>
/// Shard custom: a staff-placed altar. Players offer summoning crystals; once enough are offered
/// (and the cooldown since the last kill has passed) a strengthened boss is summoned next to it.
/// Example: [add BossAltar Balron "the Arch Demon"
/// Settings per altar can be changed with [props.
/// </summary>
[SerializationGenerator(0)]
public partial class BossAltar : Item
{
    private static readonly Dictionary<BaseCreature, BossAltar> _bosses = new();

    // Contributors are kept in memory only: a restart mid-collection keeps the crystal count but
    // forgets who offered them.
    private readonly Dictionary<Mobile, int> _contributors = new();

    [SerializableField(0)]
    [SerializedCommandProperty(AccessLevel.GameMaster)]
    private string _bossType;

    [SerializableField(1)]
    [SerializedCommandProperty(AccessLevel.GameMaster)]
    private string _bossName;

    [SerializableField(2)]
    [SerializedCommandProperty(AccessLevel.GameMaster)]
    private int _crystalsRequired;

    [SerializableField(3)]
    [SerializedCommandProperty(AccessLevel.GameMaster)]
    private int _crystals;

    [SerializableField(4)]
    [SerializedCommandProperty(AccessLevel.GameMaster)]
    private int _cooldownMinutes;

    [SerializableField(5)]
    [SerializedCommandProperty(AccessLevel.GameMaster)]
    private int _hitsMultiplier;

    [SerializableField(6)]
    [SerializedCommandProperty(AccessLevel.GameMaster)]
    private DateTime _nextAvailable;

    [SerializableField(7)]
    [SerializedCommandProperty(AccessLevel.GameMaster)]
    private BaseCreature _boss;

    [Constructible(AccessLevel.GameMaster)]
    public BossAltar() : this("Balron", "the Arch Demon")
    {
    }

    [Constructible(AccessLevel.GameMaster)]
    public BossAltar(string bossType, string bossName) : base(0x2A93)
    {
        Movable = false;
        Hue = 0x47E;
        _bossType = bossType;
        _bossName = bossName;
        _crystalsRequired = ServerConfiguration.GetSetting("shard.bosses.defaultCrystalsRequired", 50);
        _cooldownMinutes = ServerConfiguration.GetSetting("shard.bosses.defaultCooldownMinutes", 240);
        _hitsMultiplier = ServerConfiguration.GetSetting("shard.bosses.defaultHitsMultiplier", 5);
    }

    public override string DefaultName => $"an altar of {_bossName}";

    public bool BossAlive => _boss is { Deleted: false, Alive: true };

    public override void OnSingleClick(Mobile from)
    {
        base.OnSingleClick(from);
        LabelTo(from, GetStatus());
    }

    public override void OnDoubleClick(Mobile from) => from.SendMessage(GetStatus());

    private string GetStatus()
    {
        if (BossAlive)
        {
            return $"{_bossName} walks the land!";
        }

        if (Core.Now < _nextAvailable)
        {
            return $"The altar is dormant for {Murder.MurderPenalty.FormatTime(_nextAvailable - Core.Now)}.";
        }

        return $"{_crystals}/{_crystalsRequired} summoning crystals offered.";
    }

    public override bool OnDragDrop(Mobile from, Item dropped)
    {
        if (dropped is not BossCrystal crystal)
        {
            from.SendMessage("The altar only accepts summoning crystals.");
            return false;
        }

        if (!from.InRange(GetWorldLocation(), 3))
        {
            from.SendLocalizedMessage(500446); // That is too far away.
            return false;
        }

        if (BossAlive)
        {
            from.SendMessage($"{_bossName} has already been summoned.");
            return false;
        }

        if (Core.Now < _nextAvailable)
        {
            from.SendMessage(GetStatus());
            return false;
        }

        if (crystal.IsExpired)
        {
            crystal.Delete();
            from.SendMessage("The crystal crumbles as it touches the altar.");
            return true;
        }

        var used = Math.Min(crystal.Amount, Math.Max(1, CrystalsRequired - Crystals));
        _contributors[from] = _contributors.GetValueOrDefault(from) + used;
        Crystals += used;

        if (used >= crystal.Amount)
        {
            crystal.Delete();
        }
        else
        {
            crystal.Amount -= used;
            from.AddToBackpack(crystal);
        }

        from.PlaySound(0x1F7);
        from.SendMessage($"You offer {used} crystal{(used == 1 ? "" : "s")}. {GetStatus()}");

        if (Crystals >= CrystalsRequired)
        {
            Summon();
        }

        return true;
    }

    public void Summon()
    {
        var type = AssemblyHandler.FindTypeByName(BossType);
        if (type == null || !typeof(BaseCreature).IsAssignableFrom(type))
        {
            PublicOverheadMessage(MessageType.Regular, 0x22, false, $"[Staff] Unknown boss type '{BossType}'.");
            return;
        }

        BaseCreature boss;
        try
        {
            boss = (BaseCreature)Activator.CreateInstance(type);
        }
        catch
        {
            PublicOverheadMessage(MessageType.Regular, 0x22, false, $"[Staff] Could not create '{BossType}'.");
            return;
        }

        boss.Name = BossName;
        boss.HitsMaxSeed = Math.Max(1, boss.HitsMax * Math.Max(1, HitsMultiplier));
        boss.Hits = boss.HitsMax;
        boss.SetDamage(boss.DamageMin * 2, boss.DamageMax * 2);
        boss.Fame *= 2;
        boss.Karma *= 2;
        boss.Tamable = false;

        var loc = GetWorldLocation();
        boss.MoveToWorld(new Point3D(loc.X + 2, loc.Y + 2, loc.Z), Map);
        BossLook.Apply(boss); // after the model swap on entering the world

        Crystals = 0;
        Boss = boss;
        _bosses[boss] = this;

        Effects.PlaySound(loc, Map, 0x29);
        Effects.SendLocationEffect(new Point3D(loc.X + 2, loc.Y + 2, loc.Z), Map, 0x3709, 30, 10, 0x47E, 0);
        World.Broadcast(0x22, false, $"{BossName} has been summoned!");
    }

    /// <summary>Called by <see cref="ShardDeathEvents"/> for every creature death.</summary>
    public static void OnCreatureDeath(BaseCreature bc, List<DamageStore> rights)
    {
        if (!_bosses.Remove(bc, out var altar))
        {
            return;
        }

        altar.Boss = null;
        altar.NextAvailable = Core.Now + TimeSpan.FromMinutes(altar.CooldownMinutes);
        altar.GiveRewards(rights);
        altar._contributors.Clear();

        World.Broadcast(0x3F, false, $"{altar.BossName} has been slain!");
    }

    private void GiveRewards(List<DamageStore> rights)
    {
        var scrollMinutes = ServerConfiguration.GetSetting("shard.bosses.rewardBoostMinutes", 60);
        var topGold = ServerConfiguration.GetSetting("shard.bosses.topDamagerGold", 10000);
        var relicChance = ServerConfiguration.GetSetting("shard.bosses.contributorRelicChancePercent", 10);

        Mobile top = null;
        foreach (var ds in rights)
        {
            if (!ds.m_HasRight || ds.m_Mobile is not PlayerMobile pm)
            {
                continue;
            }

            top ??= pm;
            Give(pm, BoostScroll.CreateRandom(scrollMinutes));
            Achievements.ShardAchievements.Add(pm, Achievements.AchievementCounter.BossKills);
        }

        if (top != null && topGold > 0)
        {
            Banker.Deposit(top, topGold);
            top.SendMessage(0x3F, $"For dealing the most damage, {topGold:N0} gold has been placed in your bank.");
        }

        // Crystal contributors get a chance at a longer boost, delivered to the bank.
        foreach (var (m, _) in _contributors)
        {
            if (m is PlayerMobile { Deleted: false } && Utility.Random(100) < relicChance)
            {
                m.BankBox?.DropItem(BoostScroll.CreateRandom(scrollMinutes * 2));
                m.SendMessage(0x3F, "A relic of the fallen boss has been placed in your bank for your offering.");
            }
        }
    }

    private static void Give(Mobile m, Item item)
    {
        if (!m.PlaceInBackpack(item))
        {
            m.BankBox?.DropItem(item);
            m.SendMessage("Your reward has been placed in your bank.");
        }
        else
        {
            m.SendMessage(0x3F, "You receive a reward for defeating the boss.");
        }
    }

    [AfterDeserialization]
    private void AfterDeserialization()
    {
        if (_boss is { Deleted: false })
        {
            _bosses[_boss] = this;
        }
        else
        {
            _boss = null;
        }
    }
}
