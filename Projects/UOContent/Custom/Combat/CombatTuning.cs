using System;
using Server.Mobiles;

namespace Server.Custom.Combat;

/// <summary>
/// Shard custom: whole-game combat dials (modernuo.json), all 100 / no change by default. Try values first with
/// tools/design/combat_math.py, which shows how long fights take with them.
///   shard.combat.playerDamagePercent   weapon damage dealt by players and their pets, hero and summons
///   shard.combat.monsterDamagePercent  weapon damage dealt by everything else
///   shard.combat.swingSpeedPercent     swing speed for everyone (125 = 25% faster fights)
///   shard.combat.hitChanceMin / Max    limits on any swing's chance to hit, in percent
/// </summary>
public static class CombatTuning
{
    private static int _playerDamage = 100, _monsterDamage = 100, _speed = 100, _hitMin, _hitMax = 100;

    public static void Configure()
    {
        _playerDamage = ServerConfiguration.GetOrUpdateSetting("shard.combat.playerDamagePercent", 100);
        _monsterDamage = ServerConfiguration.GetOrUpdateSetting("shard.combat.monsterDamagePercent", 100);
        _speed = Math.Max(10, ServerConfiguration.GetOrUpdateSetting("shard.combat.swingSpeedPercent", 100));
        _hitMin = Math.Clamp(ServerConfiguration.GetOrUpdateSetting("shard.combat.hitChanceMin", 0), 0, 100);
        _hitMax = Math.Clamp(ServerConfiguration.GetOrUpdateSetting("shard.combat.hitChanceMax", 100), _hitMin, 100);
    }

    /// <summary>True for players and anything fighting for one (pets, the hero, summons).</summary>
    public static bool PlayerSide(Mobile m) =>
        m is PlayerMobile || m is BaseCreature bc && (bc.ControlMaster is PlayerMobile || bc.SummonMaster is PlayerMobile);

    public static int ScaleDamage(Mobile attacker, int damage)
    {
        var percent = PlayerSide(attacker) ? _playerDamage : _monsterDamage;
        return percent == 100 ? damage : Math.Max(damage > 0 ? 1 : 0, damage * percent / 100);
    }

    public static double ClampHitChance(double chance) =>
        _hitMin == 0 && _hitMax == 100 ? chance : Math.Clamp(chance, _hitMin / 100.0, _hitMax / 100.0);

    public static double SpeedFactor => _speed / 100.0;
}
