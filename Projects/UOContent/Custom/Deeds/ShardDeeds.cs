using System;
using ModernUO.Serialization;
using Server.Custom.Bosses;
using Server.Items;
using Server.Mobiles;
using Server.Multis;
using Server.Targeting;

namespace Server.Custom.Deeds;

/// <summary>Shard custom: base class for single-use deeds that must be in the backpack.</summary>
[SerializationGenerator(0)]
public abstract partial class ShardDeed : Item
{
    public ShardDeed() : base(0x14F0)
    {
        Weight = 1.0;
        LootType = LootType.Blessed;
    }

    public override void OnDoubleClick(Mobile from)
    {
        if (!IsChildOf(from.Backpack))
        {
            from.SendLocalizedMessage(1042001); // That must be in your pack for you to use it.
            return;
        }

        Use(from);
    }

    protected abstract void Use(Mobile from);
}

/// <summary>+1.0 to one skill, up to that skill's cap and the total skill cap.</summary>
[SerializationGenerator(0)]
public partial class ShardSkillScroll : Item
{
    [InvalidateProperties]
    [SerializableField(0)]
    [SerializedCommandProperty(AccessLevel.GameMaster)]
    private SkillName _skill;

    [Constructible]
    public ShardSkillScroll() : this((SkillName)Utility.Random(SkillInfo.Table.Length))
    {
    }

    [Constructible]
    public ShardSkillScroll(SkillName skill) : base(0x1F4E)
    {
        _skill = skill;
        Hue = 0x481;
        Weight = 1.0;
    }

    public override string DefaultName => $"a scroll of {SkillInfo.Table[(int)_skill].Name} (+1.0)";

    public override void OnDoubleClick(Mobile from)
    {
        if (!IsChildOf(from.Backpack))
        {
            from.SendLocalizedMessage(1042001);
            return;
        }

        var skill = from.Skills[_skill];
        if (skill.Base >= skill.Cap)
        {
            from.SendMessage("Your skill is already at its maximum.");
            return;
        }

        if (Server.Custom.Classes.Trades.FreePoints(from, skill) < 10)
        {
            from.SendMessage("You have reached your total skill cap. Lower another skill first.");
            return;
        }

        skill.Base = Math.Min(skill.Cap, skill.Base + 1.0);
        from.SendMessage(0x3F, $"Your {skill.Name} skill increases to {skill.Base:F1}.");
        from.PlaySound(0x1F5);
        Delete();
    }
}

/// <summary>Bonds a tamed pet instantly.</summary>
[SerializationGenerator(0)]
public partial class PetBondingDeed : ShardDeed
{
    [Constructible]
    public PetBondingDeed() => Hue = 0x55D;

    public override string DefaultName => "a pet bonding deed";

    protected override void Use(Mobile from)
    {
        from.SendMessage("Which of your pets do you wish to bond with?");
        from.Target = new DeedTarget(this, (m, o) =>
        {
            if (o is not BaseCreature { Controlled: true } pet || pet.ControlMaster != m)
            {
                m.SendMessage("You can only bond with your own tamed pet.");
                return false;
            }

            if (pet.IsBonded)
            {
                m.SendMessage("That pet is already bonded to you.");
                return false;
            }

            pet.IsBonded = true;
            m.SendMessage(0x3F, $"{pet.Name} is now bonded to you.");
            return true;
        });
    }
}

/// <summary>Permanently adds one follower slot, up to a cap.</summary>
[SerializationGenerator(0)]
public partial class FollowerSlotDeed : ShardDeed
{
    [Constructible]
    public FollowerSlotDeed() => Hue = 0x501;

    public override string DefaultName => "a deed for an extra follower slot";

    protected override void Use(Mobile from)
    {
        var max = ServerConfiguration.GetSetting("shard.deeds.maxFollowers", 6);
        if (from.FollowersMax >= max)
        {
            from.SendMessage($"You already have the maximum of {max} follower slots.");
            return;
        }

        from.FollowersMax++;
        from.SendMessage(0x3F, $"You can now control {from.FollowersMax} followers.");
        Delete();
    }
}

/// <summary>Adds a slayer property to a weapon.</summary>
[SerializationGenerator(0)]
public partial class SlayerDeed : ShardDeed
{
    [InvalidateProperties]
    [SerializableField(0)]
    [SerializedCommandProperty(AccessLevel.GameMaster)]
    private SlayerName _slayer;

    [Constructible]
    public SlayerDeed() : this((SlayerName)Utility.RandomMinMax(1, (int)SlayerName.Fey))
    {
    }

    [Constructible]
    public SlayerDeed(SlayerName slayer)
    {
        _slayer = slayer;
        Hue = 0x485;
    }

    public override string DefaultName => $"a {_slayer} slayer deed";

    protected override void Use(Mobile from)
    {
        from.SendMessage("Target a weapon in your backpack.");
        from.Target = new DeedTarget(this, (m, o) =>
        {
            if (o is not BaseWeapon weapon || !weapon.IsChildOf(m.Backpack))
            {
                m.SendMessage("That must be a weapon in your backpack.");
                return false;
            }

            weapon.Slayer = _slayer;
            m.SendMessage(0x3F, $"Your weapon now has {_slayer} slaying.");
            return true;
        });
    }
}

/// <summary>Raises a house's lockdowns and secures by a percentage, up to a number of uses.</summary>
[SerializationGenerator(0)]
public partial class HouseStorageDeed : ShardDeed
{
    [Constructible]
    public HouseStorageDeed() => Hue = 0x8A5;

    public override string DefaultName => "a house storage upgrade deed";

    protected override void Use(Mobile from)
    {
        var house = BaseHouse.FindHouseAt(from);
        if (house?.IsOwner(from) != true)
        {
            from.SendMessage("You must be inside a house you own.");
            return;
        }

        var maxUses = ServerConfiguration.GetSetting("shard.deeds.maxStorageUpgrades", 10);
        var percent = ServerConfiguration.GetSetting("shard.deeds.storageUpgradePercent", 5);
        var used = ShardData.GetHouseUpgrades(house);
        if (used >= maxUses)
        {
            from.SendMessage($"This house already has the maximum of {maxUses} storage upgrades.");
            return;
        }

        house.MaxLockDowns += Math.Max(1, house.MaxLockDowns * percent / 100);
        house.MaxSecures += Math.Max(1, house.MaxSecures * percent / 100);
        ShardData.SetHouseUpgrades(house, used + 1);

        from.SendMessage(
            0x3F,
            $"Storage upgraded ({used + 1}/{maxUses}): {house.MaxLockDowns} lockdowns, {house.MaxSecures} secures. Upgrades are lost if the house is dropped."
        );
        Delete();
    }
}

/// <summary>Makes a house never decay.</summary>
[SerializationGenerator(0)]
public partial class AgelessHouseDeed : ShardDeed
{
    [Constructible]
    public AgelessHouseDeed() => Hue = 0x47E;

    public override string DefaultName => "an ageless house deed";

    protected override void Use(Mobile from)
    {
        var house = BaseHouse.FindHouseAt(from);
        if (house?.IsOwner(from) != true)
        {
            from.SendMessage("You must be inside a house you own.");
            return;
        }

        if (house.RestrictDecay)
        {
            from.SendMessage("This house is already ageless.");
            return;
        }

        house.RestrictDecay = true;
        from.SendMessage(0x3F, "Your house will never decay.");
        Delete();
    }
}

/// <summary>Resets a boss altar's cooldown so it can be summoned again.</summary>
[SerializationGenerator(0)]
public partial class ChampionPerkDeed : ShardDeed
{
    [Constructible]
    public ChampionPerkDeed() => Hue = 0x497;

    public override string DefaultName => "a champion's perk (resets a boss altar)";

    protected override void Use(Mobile from)
    {
        from.SendMessage("Target a dormant boss altar.");
        from.Target = new DeedTarget(this, (m, o) =>
        {
            if (o is not BossAltar altar)
            {
                m.SendMessage("That is not a boss altar.");
                return false;
            }

            if (altar.NextAvailable <= Core.Now)
            {
                m.SendMessage("That altar is not dormant.");
                return false;
            }

            altar.NextAvailable = Core.Now;
            m.SendMessage(0x3F, "The altar awakens.");
            return true;
        });
    }
}

/// <summary>Target helper: deletes the deed when the callback reports success.</summary>
public class DeedTarget : Target
{
    private readonly Item _deed;
    private readonly Func<Mobile, object, bool> _onTarget;

    public DeedTarget(Item deed, Func<Mobile, object, bool> onTarget) : base(12, false, TargetFlags.None)
    {
        _deed = deed;
        _onTarget = onTarget;
    }

    protected override void OnTarget(Mobile from, object targeted)
    {
        if (_deed.Deleted || !_deed.IsChildOf(from.Backpack))
        {
            return;
        }

        if (_onTarget(from, targeted))
        {
            _deed.Delete();
        }
    }
}
