using System.Collections.Generic;
using ModernUO.Serialization;
using Server.Mobiles;

namespace Server.Custom.Bosses;

/// <summary>
/// Shard custom: a boss altar that is fed by kills instead of crystals. Every creature killed
/// within its radius counts; when enough have died the boss is summoned. Uses the same boss,
/// reward and cooldown rules as <see cref="BossAltar"/>.
/// Example: [add KillTotem Dragon "the Dread Pirate Wyrm"
/// </summary>
[SerializationGenerator(0)]
public partial class KillTotem : BossAltar
{
    private static readonly HashSet<KillTotem> _totems = new();

    [SerializableField(0)]
    [SerializedCommandProperty(AccessLevel.GameMaster)]
    private int _killsRequired = 1000;

    [SerializableField(1)]
    [SerializedCommandProperty(AccessLevel.GameMaster)]
    private int _radius = 40;

    [SerializableField(2)]
    [SerializedCommandProperty(AccessLevel.GameMaster)]
    private int _kills;

    // Set when placed by [BuildDungeons, so a rebuild can replace it.
    [SerializableField(3)]
    [SerializedCommandProperty(AccessLevel.GameMaster)]
    private string _dungeonTag;

    [Constructible(AccessLevel.GameMaster)]
    public KillTotem() : this("Dragon", "the Dread Wyrm")
    {
    }

    [Constructible(AccessLevel.GameMaster)]
    public KillTotem(string bossType, string bossName) : base(bossType, bossName)
    {
        ItemID = 0x2A94;
        Hue = 0x497;
        _totems.Add(this);
    }

    public override string DefaultName => $"a totem of {BossName}";

    private string Status =>
        BossAlive ? $"{BossName} walks the land!" :
        Core.Now < NextAvailable ? $"The totem is dormant for {Murder.MurderPenalty.FormatTime(NextAvailable - Core.Now)}." :
        $"{_kills:N0}/{_killsRequired:N0} creatures slain nearby.";

    public override void OnSingleClick(Mobile from) => LabelTo(from, $"{Name ?? DefaultName}: {Status}");

    public override void OnDoubleClick(Mobile from) => from.SendMessage(Status);

    public override bool OnDragDrop(Mobile from, Item dropped)
    {
        from.SendMessage("This totem hungers for slain creatures, not offerings.");
        return false;
    }

    public override void OnDelete()
    {
        _totems.Remove(this);
        base.OnDelete();
    }

    [AfterDeserialization]
    private void AfterDeserialization() => _totems.Add(this);

    /// <summary>Called by ShardDeathEvents for every creature death.</summary>
    public static void OnCreatureDeath(BaseCreature bc)
    {
        if (_totems.Count == 0 || bc.Controlled || bc.Summoned)
        {
            return;
        }

        foreach (var totem in _totems)
        {
            if (totem.Deleted || totem.Map != bc.Map || totem.BossAlive || Core.Now < totem.NextAvailable ||
                bc == totem.Boss || !Utility.InRange(totem.GetWorldLocation(), bc.Location, totem._radius))
            {
                continue;
            }

            totem.Kills++;
            if (totem._kills >= totem._killsRequired)
            {
                totem.Kills = 0;
                totem.Summon();
            }
        }
    }
}
