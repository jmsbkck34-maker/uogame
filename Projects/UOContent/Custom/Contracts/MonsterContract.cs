using System;
using ModernUO.Serialization;
using Server.Items;
using Server.Mobiles;

namespace Server.Custom.Contracts;

/// <summary>
/// Shard custom: "slay N of a creature" contract. Kills count while the contract is in the
/// killer's backpack. Double-click a finished contract to collect the gold reward in the bank.
/// Contracts drop rarely from creatures (they ask for that kind of creature) and can be
/// created by staff: [add MonsterContract Orc 25 5000
/// </summary>
[SerializationGenerator(0)]
public partial class MonsterContract : Item
{
    [InvalidateProperties]
    [SerializableField(0)]
    [SerializedCommandProperty(AccessLevel.GameMaster)]
    private string _creatureType;

    [InvalidateProperties]
    [SerializableField(1)]
    [SerializedCommandProperty(AccessLevel.GameMaster)]
    private string _creatureName;

    [SerializableField(2)]
    [SerializedCommandProperty(AccessLevel.GameMaster)]
    private int _required;

    [SerializableField(3)]
    [SerializedCommandProperty(AccessLevel.GameMaster)]
    private int _killed;

    [SerializableField(4)]
    [SerializedCommandProperty(AccessLevel.GameMaster)]
    private int _reward;

    [Constructible]
    public MonsterContract() : this("Orc", 20, 2000)
    {
    }

    [Constructible]
    public MonsterContract(string creatureType, int required, int reward) : base(0x14EF)
    {
        _creatureType = creatureType;
        _creatureName = creatureType;
        _required = Math.Max(1, required);
        _reward = Math.Max(0, reward);
        Hue = 0x8AB;
        Weight = 1.0;
    }

    public static MonsterContract CreateFor(BaseCreature bc)
    {
        // Tougher creatures make smaller, better-paying contracts.
        var required = bc.Fame >= 10000 ? Utility.RandomMinMax(5, 10) :
            bc.Fame >= 3000 ? Utility.RandomMinMax(10, 25) : Utility.RandomMinMax(20, 50);
        var reward = Math.Max(500, required * Math.Max(50, bc.Fame / 10));

        var name = string.IsNullOrEmpty(bc.Name) ? bc.GetType().Name : bc.Name.TrimStart('a', 'n', ' ');
        var contract = new MonsterContract(bc.GetType().Name, required, reward);
        contract.CreatureName = name;
        return contract;
    }

    public bool IsComplete => _killed >= _required;

    public override string DefaultName =>
        $"a contract: slay {_required} {_creatureName} ({Math.Min(_killed, _required)}/{_required}, {_reward:N0} gold)";

    public void OnKill(BaseCreature bc, Mobile killer)
    {
        if (IsComplete || !bc.GetType().Name.Equals(_creatureType, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        Killed++;
        if (IsComplete)
        {
            killer.SendMessage(0x3F, $"Contract complete: {_required} {_creatureName} slain. Double-click it to collect {_reward:N0} gold.");
        }
    }

    public override void OnDoubleClick(Mobile from)
    {
        if (!IsChildOf(from.Backpack))
        {
            from.SendLocalizedMessage(1042001);
            return;
        }

        if (!IsComplete)
        {
            from.SendMessage($"Slay {_required - _killed} more {_creatureName} to complete this contract.");
            return;
        }

        Banker.Deposit(from, _reward);
        from.SendMessage(0x3F, $"{_reward:N0} gold has been deposited in your bank.");
        Achievements.ShardAchievements.Add(from, Achievements.AchievementCounter.MonsterContracts);
        Delete();
    }

    /// <summary>Called by ShardDeathEvents: counts the kill on every matching contract in the killer's pack.</summary>
    public static void OnCreatureDeath(BaseCreature bc, PlayerMobile killer)
    {
        var pack = killer.Backpack;
        if (pack == null)
        {
            return;
        }

        foreach (var contract in pack.FindItemsByType<MonsterContract>())
        {
            contract.OnKill(bc, killer);
        }
    }
}
