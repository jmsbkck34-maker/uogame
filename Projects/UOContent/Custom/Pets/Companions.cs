using System;
using System.Collections.Generic;
using Server.Collections;
using Server.Gumps;
using Server.Mobiles;
using Server.Network;

namespace Server.Custom.Pets;

public enum CompanionTrait
{
    None,
    Guardian, // goes after anything that attacks you; takes 10% less melee damage
    Hunter,   // 15% more melee damage
    Nimble,   // 15% chance to dodge a melee hit
    Mender,   // licks wounds: heals itself and you (when close) out of combat
    Tracker   // sniffs out hidden things near you
}

/// <summary>
/// Shard custom: companions (cats, dogs and chickens). Anyone can tame one, every time, with no Animal Taming or Animal
/// Lore needed. They start at level 1 (25 hits, 25 str, 25 dex, 15 int) and level to 100, ending near a tamed dragon:
/// dogs tanky, cats quick, chickens plucky (in between, best at resisting magic, and they lay eggs). Experience comes from kills they help with, plus half of what you kill near them.
/// They bond on reaching level 2, pick one trait when tamed, and have a [companion window.
/// Companions use this system instead of the general PetLeveling one.
/// </summary>
public class Companions : GenericPersistence
{
    public const int MaxLevel = 100;
    private const int OwnerShareRange = 12;

    private class Data
    {
        public int Level = 1;
        public int Experience;
        public CompanionTrait Trait;
    }

    // Level 1 and level 100 values; everything in between is a straight line.
    private record Growth(
        int Hits, int Str, int Dex, int Int, int DamageMin, int DamageMax, int Armor,
        double Wrestling, double Tactics, double Resist, double Anatomy);

    private static readonly Growth _start = new(25, 25, 25, 15, 3, 6, 8, 25, 25, 20, 0);
    private static readonly Growth _dogEnd = new(550, 550, 110, 60, 16, 22, 60, 100, 100, 95, 80);
    private static readonly Growth _catEnd = new(400, 350, 250, 80, 14, 20, 45, 115, 100, 90, 90);
    private static readonly Growth _chickenEnd = new(475, 420, 180, 70, 15, 21, 52, 110, 100, 105, 85);

    private static readonly Dictionary<BaseCreature, Data> _data = new();
    private static Companions _persistence;

    public Companions() : base("ShardCompanions", 10)
    {
    }

    public static void Configure()
    {
        _persistence = new Companions();
        CommandSystem.Register("Companion", AccessLevel.Player, e =>
        {
            if (e.Mobile is PlayerMobile pm)
            {
                Open(pm, null);
            }
        });
    }

    public static void Initialize()
    {
        CommandSystem.Register("CallCompanion", AccessLevel.Player, e =>
        {
            if (e.Mobile is PlayerMobile pm)
            {
                Call(pm, false);
            }
        });

        // Staff testing: [setcomplevel 26 sets your companion's level (size, stats and evolution follow).
        CommandSystem.Register("SetCompLevel", AccessLevel.GameMaster, e =>
        {
            if (e.Mobile is not PlayerMobile pm || OwnedBy(pm) is not { Count: > 0 } list)
            {
                e.Mobile.SendMessage("You have no companion.");
                return;
            }

            if (e.Length < 1 || !int.TryParse(e.GetString(0), out var level) || level < 1 || level > MaxLevel)
            {
                e.Mobile.SendMessage($"Usage: [setcomplevel 1-{MaxLevel}");
                return;
            }

            var pet = list[0];
            var d = DataOf(pet);
            var before = d.Level;
            d.Level = level;
            d.Experience = 0;
            Apply(pet, level);
            if (level < CompanionEvolution.EvolveAtLevel &&
                (pet.Body == CompanionEvolution.PlainBody(pet) || pet.Body == CompanionEvolution.SaddledBody(pet)))
            {
                var coat = pet.Hue;
                pet.Body = PlainAnimalBody(pet); // back to the plain animal; the reskin picks its model
                Creatures.CreatureModels.Apply(pet);
                pet.Hue = coat;
            }

            CompanionEvolution.Sync(pet);
            CompanionEvolution.OnLevel(pet, pm, before, level);
            CompanionSize.Broadcast(pet);
            pm.SendMessage($"{pet.Name} is now level {level}.");
        });

        // Wild ones already in the world get level 1 companion stats.
        var n = 0;
        foreach (var m in World.Mobiles.Values)
        {
            if (m is BaseCreature { Controlled: false, IsDeadPet: false } bc && IsCompanion(bc) && !_data.ContainsKey(bc) &&
                (bc.RawStr != _start.Str || bc.HitsMaxSeed != _start.Hits || bc.MinTameSkill != 0.0))
            {
                ApplyStartStats(bc);
                n++;
            }
            else if (m is BaseCreature { Controlled: true } owned && IsCompanion(owned) && !_data.ContainsKey(owned))
            {
                // Ones tamed before companions existed join at level 1.
                Apply(owned, DataOf(owned).Level);
                n++;
            }

            // Companions are bonded from taming now; older unbonded ones bond here.
            if (m is BaseCreature { Controlled: true, IsBonded: false } tame && IsCompanion(tame))
            {
                tame.IsBonded = true;
            }
        }

        if (n > 0)
        {
            Server.Logging.LogFactory.GetLogger(typeof(Companions))
                .Information("Companions: {Count} cats, dogs and chickens set to companion stats", n);
        }

        Timer.DelayCall(TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(4), Tick);
    }

    public static bool IsCompanion(BaseCreature c) => c is Cat or Dog or Chicken;

    /// <summary>Companions and heroes never lose loyalty (BaseCreature.LoyaltyTimer): they stay until dismissed.</summary>
    public static bool NeverLeaves(BaseCreature c) => IsCompanion(c) || c is HeroCompanion;

    /// <summary>"cat", "dog" or "chicken" (also the key used by character travel).</summary>
    public static string KindKey(BaseCreature c) => c switch { Cat => "cat", Chicken => "chicken", _ => "dog" };

    public static BaseCreature NewOfKind(string key) => key switch
    {
        "cat" => new Cat(),
        "chicken" => new Chicken(),
        _ => new Dog()
    };

    /// <summary>The stock body of the plain animal (the reskin then picks its model).</summary>
    public static int PlainAnimalBody(BaseCreature c) => c switch { Cat => 0xC9, Chicken => 0xD0, _ => 0xD9 };

    /// <summary>Its call: a meow, a bark or a cluck.</summary>
    public static int CallSound(BaseCreature c) => c switch { Cat => 0x69, Chicken => 0x6E, _ => 0x85 };

    public const string TameHint = "Tame a cat, a dog or a chicken: anyone can, no skill needed.";

    // Character travel (Custom/Travel/CharacterTravel.cs): the companion comes along with its owner.
    public static System.Text.Json.Nodes.JsonObject TravelOut(BaseCreature pet)
    {
        var d = DataOf(pet);
        return new System.Text.Json.Nodes.JsonObject
        {
            ["t"] = KindKey(pet),
            ["name"] = pet.Name,
            ["hue"] = pet.Hue,
            ["level"] = d.Level,
            ["xp"] = d.Experience,
            ["trait"] = d.Trait.ToString(),
            ["bonded"] = pet.IsBonded,
            ["dead"] = pet.IsDeadPet
        };
    }

    public static void TravelIn(PlayerMobile owner, System.Text.Json.Nodes.JsonObject o)
    {
        var pet = NewOfKind((string)o["t"]);
        var d = DataOf(pet);
        d.Level = Math.Clamp((int?)o["level"] ?? 1, 1, MaxLevel);
        d.Experience = (int?)o["xp"] ?? 0;
        d.Trait = Enum.TryParse<CompanionTrait>((string)o["trait"], out var trait) ? trait : d.Trait;
        pet.Name = (string)o["name"] ?? pet.Name;
        pet.Hue = (int?)o["hue"] ?? pet.Hue;
        pet.SetControlMaster(owner);
        pet.IsBonded = (bool?)o["bonded"] ?? false;
        pet.ControlTarget = owner;
        pet.ControlOrder = OrderType.Follow;
        Apply(pet, d.Level);
        pet.Hits = pet.HitsMax;
        CompanionEvolution.Sync(pet);
        pet.MoveToWorld(owner.Location, owner.Map);
        CompanionSize.Broadcast(pet);
    }

    /// <summary>Seconds per step while following you: running pace, a horse's pace when you ride.</summary>
    public static double FollowSpeed(BaseCreature c) => (c.ControlMaster ?? c.SummonMaster) is { Mounted: true } ? 0.05 : 0.1;

    public static void ApplyStartStats(BaseCreature c)
    {
        Apply(c, 1);
        c.MinTameSkill = 0.0;
    }

    public static int LevelOf(BaseCreature c) => _data.TryGetValue(c, out var d) ? d.Level : 1;

    /// <summary>The owner's companion that's out and alive (the first found), or null.</summary>
    public static BaseCreature ActiveCompanionOf(Mobile owner)
    {
        if (owner is not PlayerMobile pm || pm.AllFollowers == null)
        {
            return null;
        }

        foreach (var f in pm.AllFollowers)
        {
            if (f is BaseCreature { Deleted: false, Alive: true, IsDeadPet: false, Controlled: true } bc && IsCompanion(bc))
            {
                return bc;
            }
        }

        return null;
    }

    /// <summary>
    /// A summoned wolf matches the owner's current companion: the same level's strength, dexterity, intelligence, hit
    /// points, damage, armour and fighting skills. False (stats untouched) when no companion is out.
    /// </summary>
    public static bool MatchCompanion(Mobile owner, BaseCreature summon)
    {
        var pet = ActiveCompanionOf(owner);
        if (pet == null)
        {
            return false;
        }

        summon.RawStr = pet.RawStr;
        summon.RawDex = pet.RawDex;
        summon.RawInt = pet.RawInt;
        summon.HitsMaxSeed = pet.HitsMaxSeed;
        summon.StamMaxSeed = pet.StamMaxSeed;
        summon.SetDamage(pet.DamageMin, pet.DamageMax);
        summon.VirtualArmor = pet.VirtualArmor;
        foreach (var s in new[] { SkillName.Wrestling, SkillName.Tactics, SkillName.MagicResist, SkillName.Anatomy })
        {
            summon.Skills[s].Cap = Math.Max(summon.Skills[s].Cap, pet.Skills[s].Cap);
            summon.Skills[s].Base = pet.Skills[s].Base;
        }

        summon.Hits = summon.HitsMax;
        summon.Stam = summon.StamMax;
        summon.Name = $"{summon.Name} (level {LevelOf(pet)})";
        return true;
    }

    public static int ExperienceOf(BaseCreature c) => _data.TryGetValue(c, out var d) ? d.Experience : 0;

    /// <summary>One companion per player (stabled ones count).</summary>
    public static bool CanTame(Mobile tamer, BaseCreature c)
    {
        if (!IsCompanion(c) || tamer is not PlayerMobile pm || pm.AccessLevel > AccessLevel.Player)
        {
            return true;
        }

        foreach (var other in OwnedBy(pm))
        {
            if (other != c)
            {
                pm.SendMessage(0x22, $"You already have a companion ({other.Name}). Only one at a time: release it first.");
                return false;
            }
        }

        return true;
    }

    public static CompanionTrait TraitOf(BaseCreature c) => _data.TryGetValue(c, out var d) ? d.Trait : CompanionTrait.None;

    /// <summary>Experience from level to level + 1. Slow but steady: about 670k in all to reach 100.</summary>
    public static int ExperienceToNext(int level) => (10 + 2 * level * level) * 6 / 5; // 20% slower than at first

    private static Data DataOf(BaseCreature c)
    {
        if (!_data.TryGetValue(c, out var d))
        {
            _data[c] = d = new Data();
        }

        return d;
    }

    // ------------------------------------------------------------------ stats per level

    private static void Apply(BaseCreature c, int level)
    {
        var end = c switch { Cat => _catEnd, Chicken => _chickenEnd, _ => _dogEnd };
        var t = (Math.Clamp(level, 1, MaxLevel) - 1) / (double)(MaxLevel - 1);

        int I(int a, int b) => (int)Math.Round(a + (b - a) * t);
        double D(double a, double b) => Math.Round(a + (b - a) * t, 1);

        var wasFull = c.Hits >= c.HitsMax;
        c.RawStr = I(_start.Str, end.Str);
        c.RawDex = I(_start.Dex, end.Dex);
        c.RawInt = I(_start.Int, end.Int);
        c.HitsMaxSeed = I(_start.Hits, end.Hits);
        c.StamMaxSeed = c.RawDex;
        c.ManaMaxSeed = 0;
        c.SetDamage(I(_start.DamageMin, end.DamageMin), I(_start.DamageMax, end.DamageMax));
        c.VirtualArmor = I(_start.Armor, end.Armor);

        void Skill(SkillName s, double a, double b)
        {
            var v = D(a, b);
            c.Skills[s].Cap = Math.Max(100.0, b);
            c.Skills[s].Base = v;
        }

        Skill(SkillName.Wrestling, _start.Wrestling, end.Wrestling);
        Skill(SkillName.Tactics, _start.Tactics, end.Tactics);
        Skill(SkillName.MagicResist, _start.Resist, end.Resist);
        Skill(SkillName.Anatomy, _start.Anatomy, end.Anatomy);

        if (wasFull || c.Hits > c.HitsMax)
        {
            c.Hits = c.HitsMax;
        }

        c.Stam = Math.Min(c.StamMax, Math.Max(c.Stam, c.StamMax / 2));
    }

    // ------------------------------------------------------------------ taming and experience

    /// <summary>Called by AnimalTaming once a companion accepts its master.</summary>
    public static void OnTamed(Mobile tamer, BaseCreature c)
    {
        if (!IsCompanion(c) || tamer is not PlayerMobile pm)
        {
            return;
        }

        var d = DataOf(c);
        Apply(c, d.Level); // undo the taming skill scaling
        // Bonded from the start: an early death leaves its spirit to bring back instead of deleting it.
        c.IsBonded = true;
        pm.SendMessage(0x3F, $"{c.Name} is your companion now and has bonded with you.");
        Open(pm, c);
        CompanionBar.Open(pm, true);
    }

    /// <summary>Called by ShardDeathEvents for every creature that dies.</summary>
    public static void OnCreatureDeath(BaseCreature victim)
    {
        if (victim.Controlled)
        {
            return;
        }

        var baseXp = Math.Max(1, victim.HitsMax / 10 + victim.Fame / 100);
        var given = new HashSet<BaseCreature>();

        // Companions that hurt it get the full amount.
        foreach (var de in victim.DamageEntries.ByDescending())
        {
            if (de.Damager is BaseCreature { Controlled: true, Deleted: false, ControlMaster: PlayerMobile owner } pet &&
                IsCompanion(pet) && de.DamageGiven > 0 && given.Add(pet))
            {
                AddExperience(pet, owner, baseXp);
            }
        }

        // Owners who hurt it share half with their companions close by.
        foreach (var de in victim.DamageEntries.ByDescending())
        {
            if (de.Damager is not PlayerMobile owner || de.DamageGiven <= 0)
            {
                continue;
            }

            foreach (var pet in OwnedBy(owner))
            {
                if (!pet.IsDeadPet && pet.Map == owner.Map && pet.InRange(owner, OwnerShareRange) && given.Add(pet))
                {
                    AddExperience(pet, owner, Math.Max(1, baseXp / 2));
                }
            }
        }
    }

    public static void AddExperience(BaseCreature pet, PlayerMobile owner, int xp)
    {
        var d = DataOf(pet);
        if (d.Level >= MaxLevel)
        {
            return;
        }

        if (Boosts.ShardBoosts.IsActive(owner, Boosts.BoostType.PetXP))
        {
            xp += xp * Boosts.ShardBoosts.PetXPPercent / 100;
        }

        d.Experience += xp;
        var leveled = false;
        var levelBefore = d.Level;
        while (d.Level < MaxLevel && d.Experience >= ExperienceToNext(d.Level))
        {
            d.Experience -= ExperienceToNext(d.Level);
            d.Level++;
            leveled = true;
            Achievements.ShardAchievements.OnPetLevel(owner, d.Level);
        }

        if (!leveled)
        {
            return;
        }

        if (d.Level >= MaxLevel)
        {
            d.Experience = 0;
        }

        Apply(pet, d.Level);
        CompanionSize.Broadcast(pet); // grows 1% a level, to level 25
        CompanionEvolution.OnLevel(pet, owner, levelBefore, d.Level); // after 25: a new form
        pet.PublicOverheadMessage(MessageType.Regular, 0x3F, false, $"*{pet.Name} reached level {d.Level}!*");
        pet.FixedParticles(0x376A, 9, 32, 5030, EffectLayer.Waist);
        pet.PlaySound(0x1F2);
        owner.SendMessage(0x3F, $"{pet.Name} is now level {d.Level}.");

        if (!pet.IsBonded && d.Level >= 2)
        {
            pet.IsBonded = true;
            owner.SendMessage(0x3F, $"{pet.Name} has bonded with you: if it dies, its spirit stays and it can be brought back.");
        }

        if (owner.HasGump<CompanionGump>())
        {
            Open(owner, pet);
        }
    }

    public static List<BaseCreature> OwnedBy(PlayerMobile pm)
    {
        var list = new List<BaseCreature>();
        if (pm.Deleted)
        {
            return list;
        }

        // AllFollowers can be null (no followers yet), e.g. right after login or a map change.
        foreach (var m in pm.AllFollowers ?? (IEnumerable<Mobile>)Array.Empty<Mobile>())
        {
            if (m is BaseCreature bc && IsCompanion(bc) && !bc.Deleted)
            {
                list.Add(bc);
            }
        }

        if (pm.Stabled != null)
        {
            foreach (var m in pm.Stabled)
            {
                if (m is BaseCreature bc && IsCompanion(bc) && !bc.Deleted && !list.Contains(bc))
                {
                    list.Add(bc);
                }
            }
        }

        return list;
    }

    // ------------------------------------------------------------------ traits

    public static string TraitText(CompanionTrait t) => t switch
    {
        CompanionTrait.Guardian => "Goes after anything that attacks you, and takes 10% less melee damage.",
        CompanionTrait.Hunter   => "Bites harder: 15% more melee damage.",
        CompanionTrait.Nimble   => "Hard to hit: dodges 15% of melee blows.",
        CompanionTrait.Mender   => "Licks wounds: heals itself, and you when close, while out of combat.",
        CompanionTrait.Tracker  => "Sniffs out hidden people and creatures near you.",
        _                       => "No trait picked yet."
    };

    public static void SetTrait(PlayerMobile pm, BaseCreature pet, CompanionTrait trait)
    {
        var d = DataOf(pet);
        if (d.Trait != CompanionTrait.None)
        {
            pm.SendMessage(0x22, $"{pet.Name} already has its trait.");
            return;
        }

        d.Trait = trait;
        pm.SendMessage(0x3F, $"{pet.Name} is a {trait}: {TraitText(trait)}");
    }

    /// <summary>Melee damage the companion deals (Hunter).</summary>
    public static void AlterDamageTo(BaseCreature pet, ref int damage)
    {
        if (pet.Controlled && TraitOf(pet) == CompanionTrait.Hunter)
        {
            damage += Math.Max(1, damage * 15 / 100);
        }
    }

    /// <summary>Melee damage the companion takes (Guardian, Nimble).</summary>
    public static void AlterDamageFrom(BaseCreature pet, ref int damage)
    {
        if (!pet.Controlled)
        {
            return;
        }

        switch (TraitOf(pet))
        {
            case CompanionTrait.Guardian:
                damage -= damage / 10;
                break;
            case CompanionTrait.Nimble when Utility.Random(100) < 15:
                damage = 0;
                pet.PublicOverheadMessage(MessageType.Regular, 0x3B2, false, "*dodges*");
                break;
        }
    }

    private static void Tick()
    {
        try
        {
            TickInner();
        }
        catch (Exception e)
        {
            Server.Logging.LogFactory.GetLogger(typeof(Companions)).Error(e, "Companion tick failed");
        }
    }

    private static void TickInner()
    {
        foreach (var (pet, d) in _data)
        {
            if (pet.Deleted || !pet.Controlled || pet.IsDeadPet || pet.IsStabled || pet.Map == null || pet.Map == Map.Internal ||
                pet.ControlMaster is not PlayerMobile owner || owner.Map != pet.Map)
            {
                continue;
            }

            Rest(pet);

            if (pet is Chicken)
            {
                LayEgg(pet, owner, d.Level);
            }

            switch (d.Trait)
            {
                case CompanionTrait.Guardian:
                    Guard(pet, owner);
                    break;
                case CompanionTrait.Mender:
                    Mend(pet, owner, d.Level);
                    break;
                case CompanionTrait.Tracker:
                    Track(pet, owner);
                    break;
            }
        }
    }

    private static void Guard(BaseCreature pet, PlayerMobile owner)
    {
        if (pet.Combatant != null || CompanionMovement.IsFleeing(pet) || !pet.InRange(owner, 10) || owner.Combatant is not Mobile foe || foe.Deleted || !foe.Alive ||
            foe == pet || !foe.InRange(owner, 10) || foe.Combatant != owner)
        {
            return;
        }

        // Only on Follow or Guard (never pulls a pet off Stay); after the fight it goes back to that order.
        if (pet.ControlOrder is not (OrderType.Follow or OrderType.Guard))
        {
            return;
        }

        pet.IssueOrder(OrderType.Attack, null, foe);
        pet.PublicOverheadMessage(MessageType.Regular, 0x3B2, false, pet switch { Dog => "*growls*", Chicken => "*squawks and puffs up*", _ => "*hisses*" });
    }

    private static void Mend(BaseCreature pet, PlayerMobile owner, int level)
    {
        if (pet.Combatant != null || owner.Combatant != null)
        {
            return;
        }

        var amount = 2 + level / 5;
        if (pet.Hits < pet.HitsMax)
        {
            pet.Hits = Math.Min(pet.HitsMax, pet.Hits + amount);
        }

        if (owner.Alive && owner.Hits < owner.HitsMax && pet.InRange(owner, 2))
        {
            owner.Heal(amount, pet, false);
            if (Utility.Random(4) == 0)
            {
                pet.PublicOverheadMessage(MessageType.Regular, 0x3B2, false, "*licks your wounds*");
            }
        }
    }

    private static void Track(BaseCreature pet, PlayerMobile owner)
    {
        if (!pet.InRange(owner, 10))
        {
            return;
        }

        var found = 0;
        foreach (var m in owner.GetMobilesInRange(8))
        {
            if (m.Hidden && m != owner && m.AccessLevel == AccessLevel.Player && m.ControlMasterOf() != owner)
            {
                m.RevealingAction();
                m.SendMessage(0x22, $"{pet.Name} sniffs you out!");
                found++;
            }
        }

        if (found > 0)
        {
            pet.PublicOverheadMessage(MessageType.Regular, 0x3B2, false,
                pet switch { Dog => "*barks at something*", Chicken => "*clucks loudly at something*", _ => "*hisses at something*" });
        }
    }

    // ------------------------------------------------------------------ healing

    private static readonly Dictionary<BaseCreature, long> _lastTreat = new();
    private const int TreatCooldownMs = 30000;

    /// <summary>Favourite food (meat for dogs, fish for cats, grain for chickens) heals a quarter of its hits, once every 30 seconds.</summary>
    public static void OnFed(BaseCreature pet, Mobile from)
    {
        if (!IsCompanion(pet) || pet.IsDeadPet)
        {
            return;
        }

        var now = Core.TickCount;
        if (_lastTreat.TryGetValue(pet, out var last) && now - last < TreatCooldownMs)
        {
            from.SendMessage($"{pet.Name} happily eats, but isn't ready for another healing treat yet.");
            return;
        }

        _lastTreat[pet] = now;
        if (pet.Hits < pet.HitsMax)
        {
            pet.Hits = Math.Min(pet.HitsMax, pet.Hits + Math.Max(1, pet.HitsMax / 4));
            pet.FixedParticles(0x376A, 9, 32, 5005, EffectLayer.Waist);
            pet.PublicOverheadMessage(MessageType.Regular, 0x3F, false, "*looks much better*");
        }
    }

    // Out of combat, every companion slowly heals itself (2% of its hits each tick of 4 seconds).
    private static void Rest(BaseCreature pet)
    {
        if (pet.Hits < pet.HitsMax && pet.Combatant == null && !pet.Warmode && !pet.Poisoned)
        {
            pet.Hits = Math.Min(pet.HitsMax, pet.Hits + Math.Max(1, pet.HitsMax / 50));
        }
    }

    // A chicken companion lays an egg in your backpack now and then (about every 10 minutes while it's calm near you;
    // from level 26 sometimes two).
    private static readonly Dictionary<BaseCreature, long> _nextEgg = new();
    private const int EggEveryMs = 10 * 60 * 1000;

    private static void LayEgg(BaseCreature pet, PlayerMobile owner, int level)
    {
        var now = Core.TickCount;
        if (!_nextEgg.TryGetValue(pet, out var next))
        {
            _nextEgg[pet] = now + EggEveryMs / 2 + Utility.Random(EggEveryMs);
            return;
        }

        if (now < next || pet.Combatant != null || owner.Combatant != null || !owner.Alive || !pet.InRange(owner, 6) ||
            CompanionRide.IsRidden(pet) || owner.Backpack == null)
        {
            return;
        }

        _nextEgg[pet] = now + EggEveryMs / 2 + Utility.Random(EggEveryMs);
        var amount = level >= CompanionEvolution.EvolveAtLevel && Utility.RandomBool() ? 2 : 1;
        var eggs = new Server.Items.Eggs(amount);
        var inPack = owner.AddToBackpack(eggs); // a full pack: at your feet
        pet.PlaySound(0x6E);
        pet.PublicOverheadMessage(MessageType.Emote, 0x3B2, false,
            amount > 1 ? $"*{pet.Name} proudly lays two eggs*" : $"*{pet.Name} lays an egg and looks very pleased*");
        owner.SendMessage(0x3F, (amount > 1 ? "Two eggs go" : "An egg goes") + (inPack ? " into your backpack." : " on the ground: your pack is full."));
    }

    // ------------------------------------------------------------------ calling a lost companion

    private static readonly HashSet<PlayerMobile> _pendingCall = new();

    /// <summary>
    /// PlayerMobile calls this when it moves: a jump (recall, gate, moongate, dungeon teleporter, stairs) or a map
    /// change brings the companion along a moment later. Plain walking doesn't.
    /// </summary>
    public static void OnOwnerMoved(PlayerMobile pm, Point3D oldLocation, bool mapChanged)
    {
        if (!mapChanged && Utility.InRange(oldLocation, pm.Location, 5) || pm.Map == null || pm.Map == Map.Internal ||
            !_pendingCall.Add(pm))
        {
            return;
        }

        Timer.DelayCall(TimeSpan.FromSeconds(1), () =>
        {
            _pendingCall.Remove(pm);
            Call(pm, true);
            HeroCompanion.Call(pm, true);
        });
    }

    [ModernUO.CodeGeneratedEvents.OnEvent(nameof(PlayerMobile.PlayerLoginEvent))]
    public static void OnLogin(PlayerMobile pm) => Timer.DelayCall(TimeSpan.FromSeconds(2), () =>
    {
        Call(pm, true);
        HeroCompanion.Call(pm, true);
    });

    /// <summary>Bring the companion to its owner. Auto calls skip one told to Stay, or one already close by.</summary>
    public static void Call(PlayerMobile pm, bool auto)
    {
        // Runs from timers: an error here must never take the server down.
        try
        {
            CallInner(pm, auto);
        }
        catch (Exception e)
        {
            Server.Logging.LogFactory.GetLogger(typeof(Companions)).Error(e, "Companion call failed for {Player}", pm?.Name);
        }
    }

    private static void CallInner(PlayerMobile pm, bool auto)
    {
        if (pm.Deleted || pm.NetState == null || pm.Map == null || pm.Map == Map.Internal)
        {
            return;
        }

        BaseCreature pet = null;
        foreach (var c in OwnedBy(pm))
        {
            if (!c.IsStabled)
            {
                pet = c;
                break;
            }
        }

        if (pet != null && CompanionRide.IsRidden(pet))
        {
            if (!auto)
            {
                pm.SendMessage($"You're riding {pet.Name}.");
            }

            return;
        }

        if (pet == null)
        {
            if (!auto)
            {
                var stabled = OwnedBy(pm);
                pm.SendMessage(0x22, stabled.Count > 0
                    ? $"{stabled[0].Name} is in the stable: claim it from a stable master."
                    : "You have no companion. " + TameHint);
            }

            return;
        }

        if (auto && (pet.ControlOrder == OrderType.Stay || !pm.Alive ||
                     pet.Map == pm.Map && pet.InRange(pm, 12) && pet.InLOS(pm)))
        {
            return;
        }

        if (!auto && pet.Map == pm.Map && pet.InRange(pm, 2))
        {
            pm.SendMessage($"{pet.Name} is right here.");
            return;
        }

        pet.Combatant = null;
        pet.Warmode = false;
        pet.MoveToWorld(pm.Location, pm.Map);
        // Keep your order (guard, follow); a called pet that was told to Stay or was mid-attack follows you.
        if (pet.ControlOrder is not (OrderType.Follow or OrderType.Guard))
        {
            pet.ControlTarget = pm;
            pet.ControlOrder = OrderType.Follow;
        }
        Effects.SendLocationParticles(Server.Items.EffectItem.Create(pet.Location, pet.Map, Server.Items.EffectItem.DefaultDuration), 0x3728, 10, 10, 2023);
        pet.PlaySound(CallSound(pet));
        pet.PublicOverheadMessage(MessageType.Regular, 0x3F, false, $"*{pet.Name} suddenly appears*");
    }

    // ------------------------------------------------------------------ window

    public static void Open(PlayerMobile pm, BaseCreature selected)
    {
        var list = OwnedBy(pm);
        if (list.Count == 0)
        {
            pm.SendMessage("You have no companion. " + TameHint);
            return;
        }

        if (selected == null || !list.Contains(selected))
        {
            selected = list[0];
        }

        pm.SendGump(new CompanionGump(pm, list, selected));
    }

    // ------------------------------------------------------------------ saving

    public override void Serialize(IGenericWriter writer)
    {
        writer.WriteEncodedInt(0);
        var live = new List<(BaseCreature, Data)>();
        foreach (var (pet, d) in _data)
        {
            if (!pet.Deleted)
            {
                live.Add((pet, d));
            }
        }

        writer.WriteEncodedInt(live.Count);
        foreach (var (pet, d) in live)
        {
            writer.Write(pet);
            writer.WriteEncodedInt(d.Level);
            writer.WriteEncodedInt(d.Experience);
            writer.WriteEncodedInt((int)d.Trait);
        }
    }

    public override void Deserialize(IGenericReader reader)
    {
        reader.ReadEncodedInt();
        var count = reader.ReadEncodedInt();
        for (var i = 0; i < count; i++)
        {
            var pet = reader.ReadEntity<BaseCreature>();
            var d = new Data
            {
                Level = reader.ReadEncodedInt(),
                Experience = reader.ReadEncodedInt(),
                Trait = (CompanionTrait)reader.ReadEncodedInt()
            };
            if (pet != null)
            {
                _data[pet] = d;
            }
        }
    }
}

internal static class CompanionMobileExtensions
{
    public static Mobile ControlMasterOf(this Mobile m) => m is BaseCreature { Controlled: true } bc ? bc.ControlMaster : null;
}

/// <summary>[companion: level, experience, stats, trait (pick one), bonded, rename; a tab per companion.</summary>
public class CompanionGump : DynamicGump
{
    private readonly PlayerMobile _pm;
    private readonly List<BaseCreature> _list;
    private readonly BaseCreature _pet;

    public override bool Singleton => true;

    public CompanionGump(PlayerMobile pm, List<BaseCreature> list, BaseCreature pet) : base(120, 80)
    {
        _pm = pm;
        _list = list;
        _pet = pet;
    }

    protected override void BuildLayout(ref DynamicGumpBuilder b)
    {
        const int width = 300;
        var level = Companions.LevelOf(_pet);
        var trait = Companions.TraitOf(_pet);
        var picking = trait == CompanionTrait.None;
        var tabs = Math.Min(_list.Count, 6);
        var height = 252 + (tabs > 1 ? 24 : 0) + (picking ? 5 * 38 + 22 : 40);

        b.AddPage();
        b.AddBackground(0, 0, width, height, 9270);
        b.AddAlphaRegion(8, 8, width - 16, height - 16);

        var y = 12;
        if (tabs > 1)
        {
            for (var i = 0; i < tabs; i++)
            {
                var on = _list[i] == _pet;
                b.AddButton(14 + i * 46, y, on ? 0xFA7 : 0xFA5, 0xFA7, 10 + i);
            }

            y += 24;
        }

        b.AddTextEntryLimited(14, y, 190, 20, 0x35, 0, _pet.Name ?? "", 16);
        b.AddButton(width - 80, 12, 0xFA8, 0xFAA, 3);
        b.AddHtml(width - 48, 13, 40, 20, "<BASEFONT COLOR=#FFFFFF>Call</BASEFONT>");
        b.AddButton(width - 150, 12, 0xFA8, 0xFAA, 4);
        b.AddHtml(width - 118, 13, 40, 20, "<BASEFONT COLOR=#FFFFFF>Bar</BASEFONT>");
        b.AddButton(208, y, 0xFAB, 0xFAD, 2);
        b.AddHtml(240, y + 1, 50, 20, "<BASEFONT COLOR=#AAAAAA>Rename</BASEFONT>");
        y += 24;

        var kind = $"{CompanionEvolution.FormName(_pet)} ({_pet switch { Cat => "quick", Chicken => "plucky", _ => "tough" }})";
        var state = _pet.IsDeadPet ? " · <BASEFONT COLOR=#FF6666>spirit</BASEFONT>" : _pet.IsStabled ? " · stabled" : "";
        b.AddHtml(14, y, width - 28, 20,
            $"<BASEFONT COLOR=#FFD700><B>Level {level}</B></BASEFONT><BASEFONT COLOR=#AAAAAA> · {kind}{state}</BASEFONT>");
        y += 20;
        b.AddHtml(14, y, width - 28, 18, $"<BASEFONT COLOR=#9F8FCF><I>{CompanionEvolution.Flavour(_pet, level)}</I></BASEFONT>");
        y += 22;

        // Experience bar.
        var need = Companions.ExperienceToNext(level);
        var xp = Companions.ExperienceOf(_pet);
        var fill = level >= Companions.MaxLevel ? 1.0 : Math.Clamp(xp / (double)need, 0, 1);
        b.AddImageTiled(14, y + 4, width - 28, 8, 0x805);
        if (fill > 0)
        {
            b.AddImageTiled(14, y + 4, Math.Max(1, (int)((width - 28) * fill)), 8, 0x806);
        }

        y += 14;
        b.AddHtml(14, y, width - 28, 18, level >= Companions.MaxLevel
            ? "<BASEFONT COLOR=#AAAAAA>Maximum level</BASEFONT>"
            : $"<BASEFONT COLOR=#AAAAAA>{xp:N0} / {need:N0} experience</BASEFONT>");
        y += 24;

        Row(ref b, ref y, "Hits", $"{_pet.Hits}/{_pet.HitsMax}", "Damage", $"{_pet.DamageMin}-{_pet.DamageMax}");
        Row(ref b, ref y, "Str", $"{_pet.Str}", "Armor", $"{_pet.VirtualArmor}");
        Row(ref b, ref y, "Dex", $"{_pet.Dex}", "Wrestling", $"{_pet.Skills.Wrestling.Value:F1}");
        Row(ref b, ref y, "Int", $"{_pet.Int}", "Tactics", $"{_pet.Skills.Tactics.Value:F1}");
        Row(ref b, ref y, "Bonded", _pet.IsBonded ? "yes" : "at level 2", "Resist", $"{_pet.Skills.MagicResist.Value:F1}");
        y += 6;

        if (!picking)
        {
            b.AddHtml(14, y, width - 28, 38,
                $"<BASEFONT COLOR=#66CCFF><B>{trait}</B></BASEFONT><BASEFONT COLOR=#BBBBBB>: {Companions.TraitText(trait)}</BASEFONT>");
            return;
        }

        b.AddHtml(14, y, width - 28, 20, "<BASEFONT COLOR=#66CCFF><B>Pick a trait</B> (once, for life):</BASEFONT>");
        y += 22;
        for (var t = CompanionTrait.Guardian; t <= CompanionTrait.Tracker; t++)
        {
            b.AddButton(14, y, 0xFA5, 0xFA7, 100 + (int)t);
            b.AddHtml(46, y, width - 60, 36,
                $"<BASEFONT COLOR=#FFFFFF><B>{t}</B></BASEFONT><BASEFONT COLOR=#AAAAAA>: {Companions.TraitText(t)}</BASEFONT>");
            y += 38;
        }
    }

    private static void Row(ref DynamicGumpBuilder b, ref int y, string l1, string v1, string l2, string v2)
    {
        b.AddHtml(14, y, 130, 18, $"<BASEFONT COLOR=#BBBBBB>{l1}</BASEFONT> <BASEFONT COLOR=#FFFFFF>{v1}</BASEFONT>");
        b.AddHtml(150, y, 140, 18, $"<BASEFONT COLOR=#BBBBBB>{l2}</BASEFONT> <BASEFONT COLOR=#FFFFFF>{v2}</BASEFONT>");
        y += 19;
    }

    public override void OnResponse(NetState state, in RelayInfo info)
    {
        var id = info.ButtonID;
        if (id == 0 || _pet.Deleted || _pet.ControlMaster != _pm && _pm.Stabled?.Contains(_pet) != true)
        {
            return;
        }

        if (id == 2)
        {
            var name = info.GetTextEntry(0)?.Trim();
            if (!string.IsNullOrEmpty(name) && System.Text.RegularExpressions.Regex.IsMatch(name, @"^[A-Za-z][A-Za-z \-']{0,15}$"))
            {
                _pet.Name = name;
                _pm.SendMessage(0x3F, $"Your companion is now called {name}.");
            }
            else
            {
                _pm.SendMessage(0x22, "That name won't do: letters and spaces, up to 16.");
            }
        }
        else if (id == 3)
        {
            Companions.Call(_pm, false);
        }
        else if (id == 4)
        {
            CompanionBar.Open(_pm, true);
        }
        else if (id >= 10 && id < 10 + _list.Count)
        {
            Companions.Open(_pm, _list[id - 10]);
            return;
        }
        else if (id > 100 && id <= 100 + (int)CompanionTrait.Tracker)
        {
            Companions.SetTrait(_pm, _pet, (CompanionTrait)(id - 100));
        }

        Companions.Open(_pm, _pet);
    }
}
