using System;
using System.Collections.Generic;
using ModernUO.Serialization;
using Server.Items;
using Server.Mobiles;

namespace Server.Custom.Pets;

/// <summary>
/// Mage and healer heroes summon help when you're swarmed: with more than 3 enemies on you (or your hero and pets),
/// they cast Blade Spirits, and Energy Vortex once their Magery reaches 80. No more than two of their summons at
/// once. The summons fight only hostile creatures: never players, pets, heroes, vendors or other friendly things.
/// They cost the hero mana (14 and 40, like the spells) and last 2 minutes (blade spirit) or 90 seconds (vortex).
/// </summary>
public partial class HeroCompanion
{
    public const double VortexMagery = 80.0;
    private const int MaxSummons = 2;
    private const int SwarmSize = 3; // more than this many enemies

    private readonly List<BaseCreature> _summons = new();
    private long _nextSummon;

    private void TrySummon(long now)
    {
        if (now < _nextSummon)
        {
            return;
        }

        _nextSummon = now + 2000;
        _summons.RemoveAll(s => s.Deleted || !s.Alive);

        if (_summons.Count >= MaxSummons || !_owner.Alive || Map != _owner.Map || !InRange(_owner, 12) || Spell != null ||
            Paralyzed || Frozen)
        {
            return;
        }

        var enemies = new List<Mobile>();
        foreach (var m in _owner.GetMobilesInRange(12))
        {
            if (m.Alive && HeroSummons.IsHostile(m) && m.Combatant is Mobile c && HeroSummons.IsFriendly(c))
            {
                enemies.Add(m);
            }
        }

        if (enemies.Count <= SwarmSize)
        {
            return;
        }

        var vortex = Skills.Magery.Value >= VortexMagery;
        var mana = vortex ? 40 : 14;
        if (Mana < mana)
        {
            return;
        }

        // Next to the enemy nearest you.
        Mobile near = null;
        foreach (var e in enemies)
        {
            if (near == null || _owner.GetDistanceToSqrt(e) < _owner.GetDistanceToSqrt(near))
            {
                near = e;
            }
        }

        Mana -= mana;
        _nextSummon = now + 6000; // the cast, then a breather
        Say(vortex ? "Vas Corp Por" : "In Jux Hur Ylem");
        Animate(16, 7, 1, true, false, 0);
        Timer.DelayCall(TimeSpan.FromSeconds(vortex ? 2.0 : 1.5), () => FinishSummon(vortex, near));
    }

    private void FinishSummon(bool vortex, Mobile near)
    {
        if (Deleted || !Alive || IsDeadPet || Map == null || Map == Map.Internal)
        {
            return;
        }

        var at = near is { Deleted: false } && near.Map == Map ? near.Location : _owner?.Location ?? Location;
        var spot = Prologue.PrologueCamp.FindSpot(Map, at, 2);
        BaseCreature s = vortex ? new HeroVortex() : new HeroBladeSpirit();
        s.Summoned = true;
        s.SummonMaster = this;
        s.MoveToWorld(spot, Map);
        s.PlaySound(vortex ? 0x216 : 0x212);
        _summons.Add(s);

        var seconds = vortex ? 90 : 120;
        Timer.DelayCall(TimeSpan.FromSeconds(seconds), () =>
        {
            if (!s.Deleted)
            {
                Effects.SendLocationParticles(EffectItem.Create(s.Location, s.Map, EffectItem.DefaultDuration), 0x3728, 8, 20, 5042);
                s.Delete();
            }
        });
    }
}

/// <summary>Who a hero's summons treat as friend or foe.</summary>
public static class HeroSummons
{
    public static bool IsFriendly(Mobile m) =>
        m is PlayerMobile ||
        m is BaseCreature bc && (bc.Controlled || bc.IsStabled || bc.Blessed || bc.IsInvulnerable || bc is BaseVendor or BaseEscortable ||
                                 bc is HeroBladeSpirit or HeroVortex ||
                                 bc.Summoned && (bc.SummonMaster is PlayerMobile || bc.SummonMaster is BaseCreature { Controlled: true }));

    /// <summary>A creature the summons may fight: not friendly, and evil or going after someone friendly.</summary>
    public static bool IsHostile(Mobile m) =>
        m is BaseCreature bc && !bc.Deleted && bc.Alive && !IsFriendly(bc) &&
        (bc.Karma < 0 || bc.AlwaysMurderer || bc.Combatant is Mobile c && IsFriendly(c));

    // The reskin matches exact types only, so the hero's own summons pick up the shard model here.
    internal static void UseModel(BaseCreature s, int body)
    {
        if (new Body(body).Type != BodyType.Empty)
        {
            s.Body = body;
            s.Hue = 0;
        }
    }

    // Shared by both summons: drop a friendly target, never hurt one.
    internal static void Think(BaseCreature s)
    {
        if (s.Combatant is Mobile c && !IsHostile(c))
        {
            s.Combatant = null;
        }
    }
}

/// <summary>A hero's blade spirit: fights only hostile creatures.</summary>
[SerializationGenerator(0, false)]
public partial class HeroBladeSpirit : BladeSpirits
{
    public HeroBladeSpirit()
    {
        HeroSummons.UseModel(this, 1009); // the helper's blade spirits (models/blade-spirits)
    }

    public override double GetFightModeRanking(Mobile m, FightMode acqType, bool bPlayerOnly) =>
        HeroSummons.IsHostile(m) ? base.GetFightModeRanking(m, acqType, bPlayerOnly) : double.MinValue;

    public override bool IsEnemy(Mobile m) => HeroSummons.IsHostile(m);

    public override void OnThink()
    {
        HeroSummons.Think(this);
        base.OnThink();
    }

    public override void AlterMeleeDamageTo(Mobile to, ref int damage)
    {
        base.AlterMeleeDamageTo(to, ref damage);
        if (HeroSummons.IsFriendly(to))
        {
            damage = 0;
        }
    }

    [AfterDeserialization]
    private void AfterDeserialization() => Timer.DelayCall(Delete); // summons don't outlast a restart
}

/// <summary>A hero's energy vortex: fights only hostile creatures.</summary>
[SerializationGenerator(0, false)]
public partial class HeroVortex : EnergyVortex
{
    public HeroVortex()
    {
        HeroSummons.UseModel(this, 1013); // the helper's energy vortex (models/energy-vortex)
    }

    public override double GetFightModeRanking(Mobile m, FightMode acqType, bool bPlayerOnly) =>
        HeroSummons.IsHostile(m) ? base.GetFightModeRanking(m, acqType, bPlayerOnly) : double.MinValue;

    public override bool IsEnemy(Mobile m) => HeroSummons.IsHostile(m);

    public override void OnThink()
    {
        HeroSummons.Think(this);
        base.OnThink();
    }

    public override void AlterMeleeDamageTo(Mobile to, ref int damage)
    {
        base.AlterMeleeDamageTo(to, ref damage);
        if (HeroSummons.IsFriendly(to))
        {
            damage = 0;
        }
    }

    [AfterDeserialization]
    private void AfterDeserialization() => Timer.DelayCall(Delete); // summons don't outlast a restart
}
