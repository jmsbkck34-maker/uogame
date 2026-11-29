using System;
using System.Collections.Generic;
using Server.Collections;
using Server.Custom.Boosts;
using Server.Mobiles;
using Server.Targeting;

namespace Server.Custom.Pets;

/// <summary>
/// Shard custom: tamed pets earn experience from kills they helped with and level up.
/// Each level permanently adds a little strength, hit points and damage to the pet.
/// Level and experience are stored here; the stat gains are stored on the pet itself.
/// Players: [petlevel, then target a pet.
/// </summary>
public class PetLeveling : GenericPersistence
{
    private class PetData
    {
        public int Level = 1;
        public int Experience;

        // What leveling has added to the pet so far (taken back off while it fights players).
        public int StrBonus;
        public int HitsBonus;
        public int DamageBonus;
    }

    private static readonly Dictionary<BaseCreature, PetData> _pets = new();
    private static PetLeveling _persistence;

    public static bool Enabled { get; private set; }
    public static int MaxLevel { get; private set; }
    public static int StrPerLevel { get; private set; }
    public static int HitsPerLevel { get; private set; }
    public static int LevelsPerDamage { get; private set; }

    public PetLeveling() : base("ShardPetLeveling", 10)
    {
    }

    public static void Configure()
    {
        Enabled = ServerConfiguration.GetOrUpdateSetting("shard.pets.levelingEnabled", true);
        MaxLevel = ServerConfiguration.GetOrUpdateSetting("shard.pets.maxLevel", 30);
        StrPerLevel = ServerConfiguration.GetOrUpdateSetting("shard.pets.strPerLevel", 2);
        HitsPerLevel = ServerConfiguration.GetOrUpdateSetting("shard.pets.hitsPerLevel", 3);
        LevelsPerDamage = Math.Max(1, ServerConfiguration.GetOrUpdateSetting("shard.pets.levelsPerExtraDamage", 5));

        _persistence = new PetLeveling();
    }

    public static void Initialize()
    {
        CommandSystem.Register("PetLevel", AccessLevel.Player, e =>
        {
            e.Mobile.SendMessage("Which pet do you want to inspect?");
            e.Mobile.Target = new PetLevelTarget();
        });
    }

    /// <summary>Experience needed to go from <paramref name="level"/> to the next level.</summary>
    public static int ExperienceToNext(int level) => 100 * level * level;

    public static int GetLevel(BaseCreature pet) => _pets.TryGetValue(pet, out var d) ? d.Level : 1;

    /// <summary>Called by ShardDeathEvents: award experience to every tamed pet that damaged the victim.</summary>
    public static void OnCreatureDeath(BaseCreature victim)
    {
        if (!Enabled || victim.Controlled)
        {
            return;
        }

        // Experience scales with how tough the victim was.
        var baseXp = Math.Max(1, victim.HitsMax / 10 + victim.Fame / 100);

        foreach (var de in victim.DamageEntries.ByDescending())
        {
            if (de.Damager is BaseCreature { Controlled: true, Deleted: false, ControlMaster: PlayerMobile owner } pet &&
                de.DamageGiven > 0 && !Companions.IsCompanion(pet) && pet is not HeroCompanion) // companions level with their own system
            {
                var xp = baseXp;
                if (ShardBoosts.IsActive(owner, BoostType.PetXP))
                {
                    xp += xp * ShardBoosts.PetXPPercent / 100;
                }

                AddExperience(pet, owner, xp);
            }
        }
    }

    public static void AddExperience(BaseCreature pet, PlayerMobile owner, int xp)
    {
        if (!_pets.TryGetValue(pet, out var data))
        {
            _pets[pet] = data = new PetData();
        }

        if (data.Level >= MaxLevel)
        {
            return;
        }

        data.Experience += xp;

        while (data.Level < MaxLevel && data.Experience >= ExperienceToNext(data.Level))
        {
            data.Experience -= ExperienceToNext(data.Level);
            data.Level++;
            ApplyLevelUp(pet, data.Level);

            pet.PublicOverheadMessage(MessageType.Regular, 0x3F, false, $"*{pet.Name} reached level {data.Level}!*");
            pet.FixedParticles(0x376A, 9, 32, 5030, EffectLayer.Waist);
            pet.PlaySound(0x1F2);
            owner.SendMessage(0x3F, $"{pet.Name} is now level {data.Level}.");

            Achievements.ShardAchievements.OnPetLevel(owner, data.Level);
        }

        if (data.Level >= MaxLevel)
        {
            data.Experience = 0;
        }
    }

    private static void ApplyLevelUp(BaseCreature pet, int newLevel)
    {
        var data = _pets[pet];

        pet.RawStr += StrPerLevel;
        data.StrBonus += StrPerLevel;

        var seed = pet.HitsMaxSeed > 0 ? pet.HitsMaxSeed : pet.HitsMax;
        pet.HitsMaxSeed = seed + HitsPerLevel;
        data.HitsBonus += HitsPerLevel;

        if (newLevel % LevelsPerDamage == 0)
        {
            pet.SetDamage(pet.DamageMin + 1, pet.DamageMax + 1);
            data.DamageBonus++;
        }
    }

    // ------------------------------------------------------------------ UOR PvP: pets fight at their base strength

    private static PetData GetPvpData(BaseCreature pet)
    {
        if (!Misc.ShardRules.PvpBasePets || !pet.Controlled || !_pets.TryGetValue(pet, out var data) || data.Level <= 1)
        {
            return null;
        }

        if (!Misc.ShardRules.InPvpCombat(pet))
        {
            return null;
        }

        Misc.ShardRules.MarkLowered(pet);
        return data;
    }

    /// <summary>Strength leveling added, taken off while the pet fights a player or a player's pet.</summary>
    public static int GetPvpStrReduction(BaseCreature pet) => GetPvpData(pet)?.StrBonus ?? 0;

    /// <summary>Hit points leveling added, taken off while the pet fights a player or a player's pet.</summary>
    public static int GetPvpHitsReduction(BaseCreature pet) => GetPvpData(pet)?.HitsBonus ?? 0;

    /// <summary>Scales a leveled pet's melee hit on a player or a player's pet back to its unleveled damage.</summary>
    public static int ScalePvpMeleeDamage(Mobile attacker, Mobile defender, int damage)
    {
        if (attacker is not BaseCreature pet || damage <= 0 || Misc.ShardRules.GetPlayerOwner(defender) == null)
        {
            return damage;
        }

        var bonus = GetPvpData(pet)?.DamageBonus ?? 0;
        if (bonus <= 0)
        {
            return damage;
        }

        var avg = (pet.DamageMin + pet.DamageMax) / 2.0;
        if (avg <= bonus)
        {
            return damage;
        }

        return Math.Max(1, (int)Math.Round(damage * (avg - bonus) / avg));
    }

    /// <summary>For pets saved before bonuses were recorded: rebuild them from the level and current settings.</summary>
    private static void EstimateBonuses(PetData data)
    {
        data.StrBonus = (data.Level - 1) * StrPerLevel;
        data.HitsBonus = (data.Level - 1) * HitsPerLevel;
        data.DamageBonus = 0;
        for (var l = 2; l <= data.Level; l++)
        {
            if (l % LevelsPerDamage == 0)
            {
                data.DamageBonus++;
            }
        }
    }

    private class PetLevelTarget : Target
    {
        public PetLevelTarget() : base(12, false, TargetFlags.None)
        {
        }

        protected override void OnTarget(Mobile from, object targeted)
        {
            if (targeted is not BaseCreature { Controlled: true } pet)
            {
                from.SendMessage("That is not a tamed pet.");
                return;
            }

            var data = _pets.GetValueOrDefault(pet);
            var level = data?.Level ?? 1;
            var xp = data?.Experience ?? 0;

            from.SendMessage(
                level >= MaxLevel
                    ? $"{pet.Name} is level {level} (maximum)."
                    : $"{pet.Name} is level {level}: {xp:N0}/{ExperienceToNext(level):N0} experience to the next level."
            );
        }
    }

    public override void Serialize(IGenericWriter writer)
    {
        writer.WriteEncodedInt(1); // version

        var live = new List<(BaseCreature, PetData)>();
        foreach (var (pet, data) in _pets)
        {
            if (!pet.Deleted)
            {
                live.Add((pet, data));
            }
        }

        writer.WriteEncodedInt(live.Count);
        foreach (var (pet, data) in live)
        {
            writer.Write(pet);
            writer.WriteEncodedInt(data.Level);
            writer.WriteEncodedInt(data.Experience);
            writer.WriteEncodedInt(data.StrBonus);
            writer.WriteEncodedInt(data.HitsBonus);
            writer.WriteEncodedInt(data.DamageBonus);
        }
    }

    public override void Deserialize(IGenericReader reader)
    {
        var version = reader.ReadEncodedInt();
        var count = reader.ReadEncodedInt();
        for (var i = 0; i < count; i++)
        {
            var pet = reader.ReadEntity<BaseCreature>();
            var data = new PetData { Level = reader.ReadEncodedInt(), Experience = reader.ReadEncodedInt() };
            if (version >= 1)
            {
                data.StrBonus = reader.ReadEncodedInt();
                data.HitsBonus = reader.ReadEncodedInt();
                data.DamageBonus = reader.ReadEncodedInt();
            }
            else
            {
                EstimateBonuses(data);
            }

            if (pet != null)
            {
                _pets[pet] = data;
            }
        }
    }
}
