using System;
using System.Collections.Generic;
using ModernUO.CodeGeneratedEvents;
using ModernUO.Serialization;
using Server.Collections;
using Server.Custom.Classes;
using Server.Custom.Prologue;
using Server.Gumps;
using Server.Items;
using Server.Mobiles;
using Server.Network;

namespace Server.Custom.Pets;

public enum HeroRole
{
    Fighter, // a tank: taunts what attacks you, takes the hits
    Healer,  // heals and cures you, your pet and itself
    Mage,    // attack spells
    Archer   // ranged damage
}

/// <summary>
/// Shard custom: the hero companion, a sworn warden of the Lycaeum that Kaelin sends with you once the prologue is
/// done. You pick its role (a healer suits a tank, a tank suits a mage). One per player, alongside a cat, dog or chicken companion.
/// It levels 1-100 like the pet companions, picks a talent every 10 levels, wears the gear you hand it (drop a
/// weapon, armor, shield or clothing on it), talks now and then, and follows you through gates and teleports.
/// [hero opens its window.
/// </summary>
[SerializationGenerator(0, false)]
public partial class HeroCompanion : BaseCreature
{
    public const int MaxLevel = 100;
    public const int TalentEvery = 10;
    public const int MaxRank = 5;

    [SerializableField(0)]
    private HeroRole _role;

    [SerializableField(1)]
    private int _level = 1;

    [SerializableField(2)]
    private int _experience;

    [SerializableField(3)]
    private int _talentA;

    [SerializableField(4)]
    private int _talentB;

    [SerializableField(5)]
    private int _talentC;

    [SerializableField(6)]
    private int _talentD;

    [SerializableField(7)]
    private bool _banter = true;

    [SerializableField(8)]
    private PlayerMobile _owner;

    private long _nextAction;
    private long _nextTaunt;
    private long _nextBanter = Core.TickCount + 120000;
    private long _nextLifeline;
    private long _nextMountCheck;
    private bool _warnedLow;
    private BaseMount _summonedMount; // only while you ride; never saved, never a follower

    private static readonly Dictionary<PlayerMobile, HeroCompanion> _byOwner = new();

    [Constructible(AccessLevel.GameMaster)]
    public HeroCompanion() : this(HeroRole.Fighter, null)
    {
    }

    public HeroCompanion(HeroRole role, PlayerMobile owner)
        : base(role switch { HeroRole.Archer => AIType.AI_Archer, HeroRole.Fighter => AIType.AI_Melee, _ => AIType.AI_Mage },
            FightMode.Aggressor)
    {
        _role = role;
        _owner = owner;
        Female = Utility.RandomBool();
        Body = Female ? 0x191 : 0x190;
        Hue = Race.Human.RandomSkinHue();
        Name = NameList.RandomName(Female ? "female" : "male");
        Title = $"the {RoleTitle(role)}";
        Utility.AssignRandomHair(this);
        if (!Female)
        {
            Utility.AssignRandomFacialHair(this, HairHue);
        }

        PickLook();
        SetDamageType(ResistanceType.Physical, 100);
        Tamable = false;
        ControlSlots = 1;
        Fame = 0;
        Karma = 2000;
        StarterGear();
        Apply();

        if (owner != null)
        {
            _byOwner[owner] = this;
        }
    }

    // The class player bodies that suit each role. These have every action (riding, fighting, casting);
    // the townsfolk models only stand, walk and die, so a hero on one couldn't ride or swing.
    private int[] LookPool(HeroRole r) => r switch
    {
        // fighters and archers: the 3D body, showing the armour and weapon they actually wear (Human3D)
        HeroRole.Fighter when Creatures.Human3D.Enabled && Creatures.Human3D.Available => new[] { Creatures.Human3D.BodyFor(Female) },
        HeroRole.Archer when Creatures.Human3D.Enabled && Creatures.Human3D.Available => new[] { Creatures.Human3D.BodyFor(Female) },
        HeroRole.Fighter => Female ? new[] { 1098, 1099 } : new[] { 1075, 1088 }, // bulwark, warlord
        HeroRole.Healer => Female ? new[] { 1091 } : new[] { 1096 },               // cleric
        HeroRole.Mage => Female ? new[] { 1095 } : new[] { 1074 },                 // archmage
        _ => Female ? new[] { 1089 } : new[] { 1193 }                              // hunter
    };

    // Townsfolk bodies the first heroes were given (no riding poses): swapped on load.
    private static bool IsOldLook(int body) => body is 0x190 or 0x191 or >= 1079 and <= 1081 or >= 1106 and <= 1108
        or >= 1127 and <= 1129 or >= 1175 and <= 1177 or >= 1184 and <= 1186;

    /// <summary>A drawn model for the role (gear still counts, but a drawn model doesn't show it).</summary>
    private void PickLook()
    {
        var built = Array.FindAll(LookPool(_role), b => new Body(b).Type != BodyType.Empty);
        if (built.Length == 0)
        {
            return; // models not installed: keep the plain human look
        }

        Body = built[Utility.Random(built.Length)];
        Hue = 0; // a hue would tint the whole drawn model
    }

    public static string RoleTitle(HeroRole r) => r switch
    {
        HeroRole.Fighter => "Warden",
        HeroRole.Healer => "Lifekeeper",
        HeroRole.Mage => "Spellwright",
        _ => "Ranger"
    };

    public static string RoleText(HeroRole r) => r switch
    {
        HeroRole.Fighter => "A tank. Wades in front of you, taunts whatever attacks you and takes the hits. Best with a mage or archer.",
        HeroRole.Healer => "Heals and cures you, your pet and itself, and stays behind you. Best with a tank or a fighter.",
        HeroRole.Mage => "Casts attack spells on whatever you fight. Adds damage to any class.",
        _ => "Shoots whatever you fight from range. Adds damage and stays out of trouble."
    };

    /// <summary>The role that covers this class's weak spot.</summary>
    public static HeroRole Recommended(PlayerMobile pm) => ShardClasses.GetClass(pm) switch
    {
        Talismans.TalismanKind.Bulwark or Talismans.TalismanKind.Warlord or Talismans.TalismanKind.Shapeshifter
            or Talismans.TalismanKind.Assassin or Talismans.TalismanKind.Crafter => HeroRole.Healer,
        Talismans.TalismanKind.Archmage or Talismans.TalismanKind.Summoner or Talismans.TalismanKind.Bard
            or Talismans.TalismanKind.Hunter or Talismans.TalismanKind.Cleric => HeroRole.Fighter,
        Talismans.TalismanKind.Beastmaster => HeroRole.Mage,
        _ => HeroRole.Healer
    };

    public PlayerMobile OwnerPlayer => _owner;

    public static HeroCompanion Of(PlayerMobile pm) =>
        pm != null && _byOwner.TryGetValue(pm, out var h) && !h.Deleted ? h : null;

    // ------------------------------------------------------------------ growth

    private record Growth(int Hits, int Str, int Dex, int Int, int Armor, (SkillName Skill, double Start, double End)[] Skills);

    private static Growth Start(HeroRole r) => r switch
    {
        HeroRole.Fighter => new(60, 50, 40, 20, 10, new[]
        {
            (SkillName.Swords, 40.0, 110.0), (SkillName.Macing, 40.0, 110.0), (SkillName.Fencing, 40.0, 110.0),
            (SkillName.Tactics, 40.0, 110.0), (SkillName.Parry, 30.0, 100.0), (SkillName.Anatomy, 30.0, 100.0),
            (SkillName.MagicResist, 30.0, 100.0), (SkillName.Wrestling, 40.0, 100.0)
        }),
        HeroRole.Healer => new(45, 30, 40, 60, 8, new[]
        {
            (SkillName.Magery, 40.0, 110.0), (SkillName.EvalInt, 30.0, 100.0), (SkillName.Meditation, 40.0, 110.0),
            (SkillName.Healing, 40.0, 110.0), (SkillName.Anatomy, 40.0, 110.0), (SkillName.MagicResist, 40.0, 110.0),
            (SkillName.Wrestling, 30.0, 90.0), (SkillName.Macing, 30.0, 90.0)
        }),
        HeroRole.Mage => new(40, 30, 40, 70, 8, new[]
        {
            (SkillName.Magery, 50.0, 120.0), (SkillName.EvalInt, 50.0, 120.0), (SkillName.Meditation, 50.0, 110.0),
            (SkillName.MagicResist, 40.0, 110.0), (SkillName.Wrestling, 30.0, 90.0)
        }),
        _ => new(50, 40, 50, 20, 10, new[]
        {
            (SkillName.Archery, 50.0, 120.0), (SkillName.Tactics, 40.0, 110.0), (SkillName.Anatomy, 40.0, 110.0),
            (SkillName.MagicResist, 30.0, 100.0), (SkillName.Wrestling, 40.0, 100.0)
        })
    };

    private static Growth End(HeroRole r) => r switch
    {
        HeroRole.Fighter => new(700, 300, 100, 40, 50, null),
        HeroRole.Healer => new(450, 150, 100, 250, 30, null),
        HeroRole.Mage => new(420, 140, 100, 300, 30, null),
        _ => new(550, 220, 200, 60, 35, null)
    };

    /// <summary>The role's skills and what each reaches at level 100 (for the hero window).</summary>
    public (SkillName Skill, double Max)[] SkillPlan => Array.ConvertAll(Start(_role).Skills, s => (s.Skill, s.End));

    public static int ExperienceToNext(int level) => (10 + 2 * level * level) * 6 / 5; // 20% slower than at first

    public const int MaxHits = 120;
    public const int MaxMana = 100;

    public void Apply()
    {
        var s = Start(_role);
        var e = End(_role);
        var t = (Math.Clamp(_level, 1, MaxLevel) - 1) / (double)(MaxLevel - 1);
        int I(int a, int b) => (int)Math.Round(a + (b - a) * t);

        var wasFull = Hits >= HitsMax;
        RawStr = I(s.Str, e.Str);
        RawDex = I(s.Dex, e.Dex) + (_role == HeroRole.Archer ? 8 * _talentD : 0); // Fleet Foot
        RawInt = I(s.Int, e.Int);
        var hits = I(s.Hits, e.Hits);
        if (_role == HeroRole.Fighter)
        {
            hits += hits * 6 * _talentD / 100; // Endurance
        }

        // Capped: a hero companion tops out at 120 hit points and 100 mana.
        HitsMaxSeed = Math.Min(hits, MaxHits);
        StamMaxSeed = RawDex;
        ManaMaxSeed = Math.Min(RawInt, MaxMana);
        SetDamage(I(4, 14), I(8, 20)); // unarmed; a weapon you give uses its own damage
        VirtualArmor = I(s.Armor, e.Armor);

        foreach (var (skill, a, b) in s.Skills)
        {
            Skills[skill].Cap = Math.Max(100.0, b);
            Skills[skill].Base = Math.Round(a + (b - a) * t, 1);
        }

        if (wasFull || Hits > HitsMax)
        {
            Hits = HitsMax;
        }

        Mana = Math.Min(Mana, ManaMax);
    }

    public void AddExperience(int xp)
    {
        if (_level >= MaxLevel || xp <= 0)
        {
            return;
        }

        if (_owner != null && Boosts.ShardBoosts.IsActive(_owner, Boosts.BoostType.PetXP))
        {
            xp += xp * Boosts.ShardBoosts.PetXPPercent / 100;
        }

        Experience += xp;
        var leveled = false;
        while (_level < MaxLevel && _experience >= ExperienceToNext(_level))
        {
            Experience -= ExperienceToNext(_level);
            Level++;
            leveled = true;
        }

        if (!leveled)
        {
            return;
        }

        if (_level >= MaxLevel)
        {
            Experience = 0;
        }

        Apply();
        PublicOverheadMessage(MessageType.Regular, 0x3F, false, $"*{Name} reached level {_level}!*");
        FixedParticles(0x376A, 9, 32, 5030, EffectLayer.Waist);
        PlaySound(0x1F2);
        _owner?.SendMessage(0x3F, $"{Name} is now level {_level}." +
                                  (TalentPoints > 0 ? " A talent is ready to pick: type [hero." : ""));
        Say(HeroBanter.LevelUp(this));
    }

    // ------------------------------------------------------------------ talents

    public static readonly (string Name, string Text)[][] Talents =
    {
        new[] // Fighter
        {
            ("Shield Wall", "Takes 4% less melee damage per rank."),
            ("Taunt", "Taunts more often: 1 second sooner per rank (from every 8)."),
            ("Riposte", "Deals 5% more melee damage per rank."),
            ("Endurance", "6% more hit points per rank.")
        },
        new[] // Healer
        {
            ("Mending", "Heals 10% more per rank."),
            ("Swift Hands", "Heals 0.3 seconds sooner per rank (from every 4)."),
            ("Group Heal", "Also heals your pets and friends close by: 15% of a heal per rank."),
            ("Lifeline", "When you drop under 30% hits: a big emergency heal, 20% stronger per rank (every 30 seconds).")
        },
        new[] // Mage
        {
            ("Arcane Power", "Spells deal 6% more damage per rank."),
            ("Focus", "Gets back 2 mana per rank every few seconds."),
            ("Chain Spark", "Spell damage has a 6% chance per rank to arc to another enemy for half."),
            ("Mana Shield", "Takes 4% less melee damage per rank while it has mana.")
        },
        new[] // Archer
        {
            ("Sharpshot", "Shots deal 6% more damage per rank."),
            ("Volley", "5% chance per rank to loose a second arrow (half damage)."),
            ("Evasion", "Dodges 5% of melee hits per rank."),
            ("Fleet Foot", "8 more dexterity per rank (faster shots).")
        }
    };

    public int Rank(int i) => i switch { 0 => _talentA, 1 => _talentB, 2 => _talentC, _ => _talentD };

    public int TalentsPicked => _talentA + _talentB + _talentC + _talentD;

    public int TalentPoints => _level / TalentEvery - TalentsPicked;

    public void PickTalent(int i)
    {
        if (TalentPoints <= 0 || i < 0 || i > 3 || Rank(i) >= MaxRank)
        {
            return;
        }

        switch (i)
        {
            case 0:
                TalentA++;
                break;
            case 1:
                TalentB++;
                break;
            case 2:
                TalentC++;
                break;
            default:
                TalentD++;
                break;
        }

        Apply();
        var (n, _) = Talents[(int)_role][i];
        _owner?.SendMessage(0x3F, $"{Name} learns {n} (rank {Rank(i)}).");
    }

    // ------------------------------------------------------------------ behaviour

    public override void OnThink()
    {
        base.OnThink();

        if (!Deleted && Alive && !IsDeadPet && Map != null && Map != Map.Internal)
        {
            Relink(false);
        }

        if (Deleted || IsDeadPet || !Alive || _owner == null || _owner.Deleted || Map == null || Map == Map.Internal ||
            ControlMaster != _owner)
        {
            return;
        }

        var now = Core.TickCount;

        if (now >= _nextMountCheck)
        {
            _nextMountCheck = now + 1000;
            CheckMount();
        }

        // Everyone but the healer joins your fight when idle.
        if (_role != HeroRole.Healer && Combatant == null && !CompanionMovement.IsFleeing(this) && ControlOrder is OrderType.Follow or OrderType.Guard &&
            _owner.Combatant is Mobile foe && foe.Alive && !foe.Deleted && foe.Map == Map && InRange(foe, 12) && foe != this)
        {
            IssueOrder(OrderType.Attack, null, foe);
        }

        switch (_role)
        {
            case HeroRole.Fighter when now >= _nextTaunt:
                Taunt(now);
                break;
            case HeroRole.Healer when now >= _nextAction:
                Heal(now);
                break;
            case HeroRole.Mage when _talentB > 0 && now >= _nextAction:
                _nextAction = now + 4000;
                Mana = Math.Min(ManaMax, Mana + 2 * _talentB);
                break;
        }

        // Swarmed: mage and healer heroes summon blade spirits or energy vortexes (HeroCompanionSummons.cs).
        if (_role is HeroRole.Mage or HeroRole.Healer)
        {
            TrySummon(now);
        }

        if (_owner.Alive && _owner.Hits < _owner.HitsMax * 3 / 10 && !_warnedLow && InRange(_owner, 12))
        {
            _warnedLow = true;
            if (_banter)
            {
                Say(HeroBanter.OwnerLow(this));
            }
        }
        else if (_owner.Hits > _owner.HitsMax / 2)
        {
            _warnedLow = false;
        }

        if (_banter && now >= _nextBanter && Combatant == null && InRange(_owner, 8))
        {
            _nextBanter = now + Utility.RandomMinMax(180000, 420000);
            if (HeroBanter.Idle(this) is { } line)
            {
                Say(line);
            }
        }
    }

    // ------------------------------------------------------------------ riding with you

    /// <summary>When you ride, the hero summons a horse and rides too; when you get off, the horse goes.</summary>
    private void CheckMount()
    {
        var wantMount = _owner.Mounted && !IsDeadPet && ControlOrder != OrderType.Stay;
        if (wantMount && Mount == null)
        {
            var horse = new Horse();
            Server.Custom.Creatures.CreatureModels.Apply(horse); // the shard's horse look
            horse.Hue = 0x4001; // ethereal: see-through, like an ethereal mount
            horse.MoveToWorld(Location, Map);
            horse.Rider = this;
            if (FindItemOnLayer(Layer.Mount) is { } ridden)
            {
                ridden.Hue = 0x4001;
            }

            _summonedMount = horse;
            PlaySound(0xA8);
            Effects.SendLocationParticles(EffectItem.Create(Location, Map, EffectItem.DefaultDuration), 0x3728, 10, 10, 2023);
            if (_banter && Utility.Random(3) == 0)
            {
                Say(Utility.RandomList("*whistles for a horse*", "Riding? Wait for me!", "Good idea. My feet thank you."));
            }
        }
        else if (!wantMount && _summonedMount != null)
        {
            Unsummon();
        }
    }

    private void Unsummon()
    {
        var horse = _summonedMount;
        _summonedMount = null;
        if (horse == null || horse.Deleted)
        {
            return;
        }

        if (horse.Rider != null)
        {
            horse.Rider = null;
        }

        Effects.SendLocationParticles(EffectItem.Create(horse.Location, horse.Map, EffectItem.DefaultDuration), 0x3728, 10, 10, 2023);
        horse.Delete();
    }

    private void Taunt(long now)
    {
        _nextTaunt = now + Math.Max(3000, 8000 - 1000 * _talentB);
        var taunted = 0;
        foreach (var m in _owner.GetMobilesInRange(10))
        {
            if (m != this && m.Alive && m.Combatant == _owner && m is BaseCreature { Controlled: false } && InRange(m, 10) && CanBeHarmful(m, false))
            {
                m.Combatant = this;
                DoHarmful(m);
                taunted++;
            }
        }

        if (taunted > 0)
        {
            PublicOverheadMessage(MessageType.Emote, 0x3B2, false, "*taunts*");
            PlaySound(Female ? 0x31B : 0x42A);
        }
    }

    private int HealAmount() => (int)((10 + Skills.Healing.Value / 5 + _level / 4) * (1 + 0.10 * _talentA));

    private void Heal(long now)
    {
        _nextAction = now + (int)(4000 - 300 * _talentB);
        if (!InRange(_owner, 10) || !InLOS(_owner))
        {
            return;
        }

        // Emergency heal (Lifeline).
        if (_talentD > 0 && _owner.Alive && _owner.Hits < _owner.HitsMax * 3 / 10 && now >= _nextLifeline)
        {
            _nextLifeline = now + 30000;
            DoHeal(_owner, (int)(HealAmount() * 2 * (1 + 0.2 * _talentD)), true);
            return;
        }

        if (_owner.Alive && _owner.Poisoned)
        {
            Animate(16, 7, 1, true, false, 0);
            _owner.CurePoison(this);
            _owner.FixedParticles(0x373A, 10, 15, 5012, EffectLayer.Waist);
            _owner.PlaySound(0x1E0);
            return;
        }

        if (_owner.Alive && _owner.Hits < _owner.HitsMax * 3 / 4)
        {
            DoHeal(_owner, HealAmount(), false);
        }
        else if (Hits < HitsMax * 3 / 5)
        {
            DoHeal(this, HealAmount(), false);
        }
        else if (Companions.OwnedBy(_owner) is { Count: > 0 } pets && pets[0] is { IsDeadPet: false } pet &&
                 pet.Hits < pet.HitsMax * 3 / 4 && InRange(pet, 10))
        {
            DoHeal(pet, HealAmount(), false);
        }

        // Group Heal: a share to pets and friends close by.
        if (_talentC > 0)
        {
            var share = HealAmount() * 15 * _talentC / 100;
            foreach (var m in GetMobilesInRange(6))
            {
                if (m != _owner && m != this && m.Alive && m.Hits < m.HitsMax &&
                    (m is BaseCreature { Controlled: true } bc && bc.ControlMaster == _owner || m is PlayerMobile p && p.Party == _owner.Party && p.Party != null))
                {
                    m.Heal(share, this, false);
                }
            }
        }
    }

    private void DoHeal(Mobile target, int amount, bool big)
    {
        Animate(16, 7, 1, true, false, 0);
        target.Heal(amount, this, false);
        target.FixedParticles(0x376A, 9, 32, big ? 5030 : 5005, EffectLayer.Waist);
        target.PlaySound(0x1F2);
        if (big)
        {
            PublicOverheadMessage(MessageType.Regular, 0x3F, false, "*a surge of healing light*");
        }
    }

    public override void AlterMeleeDamageTo(Mobile to, ref int damage)
    {
        base.AlterMeleeDamageTo(to, ref damage);
        var pct = _role switch
        {
            HeroRole.Fighter => 5 * _talentC,
            HeroRole.Archer => 6 * _talentA,
            _ => 0
        };
        damage += damage * pct / 100;
    }

    public override void AlterMeleeDamageFrom(Mobile from, ref int damage)
    {
        base.AlterMeleeDamageFrom(from, ref damage);
        switch (_role)
        {
            case HeroRole.Fighter when _talentA > 0:
                damage -= damage * 4 * _talentA / 100;
                break;
            case HeroRole.Mage when _talentD > 0 && Mana > 10:
                damage -= damage * 4 * _talentD / 100;
                break;
            case HeroRole.Archer when _talentC > 0 && Utility.Random(100) < 5 * _talentC:
                damage = 0;
                PublicOverheadMessage(MessageType.Regular, 0x3B2, false, "*dodges*");
                break;
        }
    }

    public override void AlterSpellDamageTo(Mobile to, ref int damage)
    {
        base.AlterSpellDamageTo(to, ref damage);
        if (_role != HeroRole.Mage)
        {
            return;
        }

        damage += damage * 6 * _talentA / 100;
        if (_talentC > 0 && Utility.Random(100) < 6 * _talentC)
        {
            foreach (var m in to.GetMobilesInRange(4))
            {
                if (m != to && m != this && m.Alive && m is BaseCreature { Controlled: false } && CanBeHarmful(m, false))
                {
                    DoHarmful(m);
                    m.Damage(Math.Max(1, damage / 2), this);
                    Effects.SendBoltEffect(m);
                    break;
                }
            }
        }
    }

    public override void OnGaveMeleeAttack(Mobile defender, int damage)
    {
        base.OnGaveMeleeAttack(defender, damage);
        if (_role == HeroRole.Archer && _talentB > 0 && defender.Alive && Utility.Random(100) < 5 * _talentB)
        {
            defender.Damage(Math.Max(1, damage / 2), this);
            defender.PlaySound(0x234);
        }
    }

    // ------------------------------------------------------------------ gear

    private void StarterGear()
    {
        switch (_role)
        {
            case HeroRole.Fighter:
                EquipItem(new Broadsword());
                EquipItem(new HeaterShield());
                EquipItem(new ChainChest());
                EquipItem(new ChainLegs());
                EquipItem(new RingmailArms());
                EquipItem(new Boots());
                break;
            case HeroRole.Healer:
                EquipItem(new Robe(Utility.RandomBlueHue()));
                EquipItem(new Sandals());
                EquipItem(new GnarledStaff());
                break;
            case HeroRole.Mage:
                EquipItem(new Robe(Utility.RandomNeutralHue()));
                EquipItem(new WizardsHat());
                EquipItem(new Shoes());
                EquipItem(new QuarterStaff());
                break;
            default:
                EquipItem(new Bow());
                EquipItem(new LeatherChest());
                EquipItem(new LeatherLegs());
                EquipItem(new LeatherCap());
                EquipItem(new Boots());
                break;
        }

        foreach (var item in Items)
        {
            item.LootType = LootType.Blessed;
        }
    }

    /// <summary>Give the hero a piece of gear: it wears it, and what it wore goes back to your pack.</summary>
    public override bool OnDragDrop(Mobile from, Item dropped)
    {

        if (from != _owner || dropped is not (BaseWeapon or BaseArmor or BaseClothing or BaseShield or BaseJewel))
        {
            return base.OnDragDrop(from, dropped);
        }

        if (IsDeadPet)
        {
            from.SendMessage($"{Name} can't take that right now.");
            return false;
        }

        var swap = new List<Item>();
        if (FindItemOnLayer(dropped.Layer) is { } same)
        {
            swap.Add(same);
        }

        // Two-handed weapons and shields share a hand.
        if (dropped is BaseWeapon && dropped.Layer == Layer.TwoHanded && FindItemOnLayer(Layer.OneHanded) is { } one)
        {
            swap.Add(one);
        }

        if (dropped is BaseWeapon { Layer: Layer.OneHanded } && FindItemOnLayer(Layer.TwoHanded) is BaseWeapon two)
        {
            swap.Add(two);
        }

        if (dropped is BaseShield && FindItemOnLayer(Layer.OneHanded) is BaseWeapon { Layer: Layer.TwoHanded } big)
        {
            swap.Add(big);
        }

        foreach (var old in swap)
        {
            from.AddToBackpack(old);
        }

        if (!EquipItem(dropped))
        {
            from.AddToBackpack(dropped);
            from.SendMessage($"{Name} can't wear that.");
            return false;
        }

        from.SendMessage(0x59, $"{Name} puts on {(dropped.Name ?? dropped.GetType().Name)}." +
                               (swap.Count > 0 ? " What it wore before is in your pack." : ""));
        Say(HeroBanter.NewGear(this));
        return true;
    }

    public void ReturnGear()
    {
        var list = new List<Item>(Items);
        foreach (var item in list)
        {
            if (item.Layer is Layer.Hair or Layer.FacialHair or Layer.Backpack || item == Backpack)
            {
                continue;
            }

            _owner?.AddToBackpack(item);
        }
    }

    // ------------------------------------------------------------------ calling

    private long _nextRelinkTry;

    /// <summary>
    /// Heals a hero that has lost its link to its owner (it then neither follows nor obeys): while the owner is
    /// online and the hero isn't waiting at Kaelin's or stabled, the owner becomes its master again and it follows.
    /// Returns true when the hero is (now) linked.
    /// </summary>
    public bool Relink(bool tell)
    {
        if (_owner == null || _owner.Deleted || _owner.NetState == null || IsStabled || IsAway(_owner))
        {
            return false;
        }

        var linked = Controlled && ControlMaster == _owner;
        if (linked && (ControlOrder != OrderType.Follow || ControlTarget == _owner || ControlTarget == null))
        {
            return true;
        }

        var now = Core.TickCount;
        if (!tell && now < _nextRelinkTry)
        {
            return linked;
        }

        _nextRelinkTry = now + 10000;
        if (!linked && !SetControlMaster(_owner))
        {
            if (tell)
            {
                _owner.SendMessage(0x22, $"{Name} can't join you: you have too many followers ({_owner.Followers}/{_owner.FollowersMax}).");
            }

            return false;
        }

        ControlTarget = _owner;
        ControlOrder = OrderType.Follow;
        Server.Logging.LogFactory.GetLogger(typeof(HeroCompanion)).Information(
            "Shard: hero {Hero} relinked to {Owner}", Name, _owner.Name);
        if (tell || !linked)
        {
            _owner.SendMessage(0x3F, $"{Name} is at your side again and follows your orders.");
        }

        return true;
    }

    public static void Call(PlayerMobile pm, bool auto)
    {
        try
        {
            var h = Of(pm);
            h?.Relink(!auto);
            if (h == null || pm.NetState == null || pm.Map == null || pm.Map == Map.Internal)
            {
                if (!auto && h == null)
                {
                    pm.SendMessage("You have no hero companion. Kaelin can send one with you.");
                }

                return;
            }

            if (h.IsStabled)
            {
                if (!auto)
                {
                    pm.SendMessage($"{h.Name} is at the stable: claim them from a stable master.");
                }

                return;
            }

            if (IsAway(pm))
            {
                if (!auto)
                {
                    pm.SendMessage($"{h.Name} is waiting with Kaelin while other adventurers are with you.");
                }

                return;
            }

            if (auto && (h.ControlOrder == OrderType.Stay || !pm.Alive || h.Map == pm.Map && h.InRange(pm, 12) && h.InLOS(pm)))
            {
                return;
            }

            h.Combatant = null;
            h.Warmode = false;
            h.MoveToWorld(pm.Location, pm.Map);
            if (h.ControlOrder is not (OrderType.Follow or OrderType.Guard))
            {
                h.ControlTarget = pm;
                h.ControlOrder = OrderType.Follow;
            }

            Effects.SendLocationParticles(EffectItem.Create(h.Location, h.Map, EffectItem.DefaultDuration), 0x3728, 10, 10, 2023);
            h.PublicOverheadMessage(MessageType.Regular, 0x3F, false, $"*{h.Name} suddenly appears*");
        }
        catch (Exception e)
        {
            Server.Logging.LogFactory.GetLogger(typeof(HeroCompanion)).Error(e, "Hero call failed");
        }
    }

    public static void Grant(PlayerMobile pm, HeroRole role)
    {
        if (Of(pm) != null)
        {
            pm.SendMessage("You already have a hero companion.");
            return;
        }

        var h = new HeroCompanion(role, pm);
        h.MoveToWorld(pm.Location, pm.Map);
        h.SetControlMaster(pm);
        h.IsBonded = true;
        h.ControlTarget = pm;
        h.ControlOrder = OrderType.Follow;
        h.Say(HeroBanter.Greeting(h));
        pm.SendMessage(0x3F, $"{h.Name} the {RoleTitle(role)} joins you. Type [hero for its window; hand it gear to wear.");
        pm.SendGump(new HeroGump(pm, h));
        CompanionBar.Open(pm, true);
    }

    // ------------------------------------------------------------------ character travel (Custom/Travel)

    public System.Text.Json.Nodes.JsonObject TravelOut()
    {
        var gear = new System.Text.Json.Nodes.JsonArray();
        foreach (var item in Items)
        {
            if (item.Layer is not (Layer.Backpack or Layer.Bank or Layer.Mount or Layer.Hair or Layer.FacialHair) && !item.Deleted)
            {
                gear.Add(Travel.CharacterTravel.ItemOut(item));
            }
        }

        return new System.Text.Json.Nodes.JsonObject
        {
            ["role"] = _role.ToString(),
            ["name"] = Name,
            ["female"] = Female,
            ["body"] = (int)Body,
            ["hue"] = Hue,
            ["level"] = _level,
            ["xp"] = _experience,
            ["talents"] = new System.Text.Json.Nodes.JsonArray(_talentA, _talentB, _talentC, _talentD),
            ["banter"] = _banter,
            ["gear"] = gear
        };
    }

    public static void TravelIn(PlayerMobile pm, System.Text.Json.Nodes.JsonObject o)
    {
        var role = Enum.TryParse<HeroRole>((string)o["role"], out var r) ? r : HeroRole.Fighter;
        var h = new HeroCompanion(role, pm);
        foreach (var item in new List<Item>(h.Items))
        {
            if (item.Layer is not (Layer.Backpack or Layer.Bank or Layer.Hair or Layer.FacialHair))
            {
                item.Delete(); // the starter gear: the hero's own comes with it
            }
        }

        h.Name = (string)o["name"] ?? h.Name;
        h.Female = (bool?)o["female"] ?? h.Female;
        h.Body = (int?)o["body"] ?? h.Body;
        h.Hue = (int?)o["hue"] ?? h.Hue;
        h._level = Math.Clamp((int?)o["level"] ?? 1, 1, MaxLevel);
        h._experience = (int?)o["xp"] ?? 0;
        if (o["talents"] is System.Text.Json.Nodes.JsonArray t)
        {
            h._talentA = (int)t[0];
            h._talentB = (int)t[1];
            h._talentC = (int)t[2];
            h._talentD = (int)t[3];
        }

        h._banter = (bool?)o["banter"] ?? true;
        if (o["gear"] is System.Text.Json.Nodes.JsonArray gear)
        {
            foreach (var n in gear)
            {
                if (n is System.Text.Json.Nodes.JsonObject io && Travel.CharacterTravel.ItemIn(io) is { } item)
                {
                    h.AddItem(item);
                }
            }
        }

        h.Apply();
        h.Hits = h.HitsMax;
        h.MoveToWorld(pm.Location, pm.Map);
        h.SetControlMaster(pm);
        h.IsBonded = true;
        h.ControlTarget = pm;
        h.ControlOrder = OrderType.Follow;
        h.MarkDirty();
    }

    // Veiled by its own invisibility while it runs off hurt: moving doesn't reveal it.
    protected override bool OnMove(Direction d) => CompanionMovement.IsVeiled(this) || base.OnMove(d);

    public void Dismiss()
    {
        Unsummon();
        ReturnGear();
        _owner?.SendMessage($"{Name} returns to the Lycaeum. Kaelin can send another.");
        Effects.SendLocationParticles(EffectItem.Create(Location, Map, EffectItem.DefaultDuration), 0x3728, 10, 10, 2023);
        Delete();
    }

    // ------------------------------------------------------------------ rules

    public override bool CanBeRenamedBy(Mobile from) => from == _owner || base.CanBeRenamedBy(from);

    public override double FollowMoveSpeed => Companions.FollowSpeed(this);

    public override bool KeepsItemsOnDeath => true;

    public override bool AlwaysAttackable => false;

    public override bool ClickTitle => true;

    public override bool OnBeforeDeath()
    {
        Unsummon(); // the summoned horse goes; it doesn't fall with them
        return base.OnBeforeDeath();
    }

    public override void OnDelete()
    {
        Unsummon();
        if (_owner != null && _byOwner.TryGetValue(_owner, out var h) && h == this)
        {
            _byOwner.Remove(_owner);
        }

        base.OnDelete();
    }

    [AfterDeserialization]
    private void AfterDeserialization()
    {
        Timer.DelayCall(Apply); // stats for its level, with the current caps

        // Heroes made before the new models: give them one.
        if (IsOldLook(Body) || _role is HeroRole.Fighter or HeroRole.Archer && Creatures.Human3D.Enabled &&
            Creatures.Human3D.Available && !Creatures.Human3D.Is3D(Body))
        {
            PickLook();
        }

        // A horse from before the restart: let it go (a new one comes when you ride).
        if (Mount is BaseMount old)
        {
            Timer.DelayCall(TimeSpan.Zero, () =>
            {
                old.Rider = null;
                old.Delete();
            });
        }

        if (_owner != null && !_owner.Deleted)
        {
            _byOwner[_owner] = this;
        }
    }

    /// <summary>ShardDeathEvents: experience for heroes that hurt it, and half for heroes whose owner did.</summary>
    public static void OnCreatureDeath(BaseCreature victim)
    {
        if (victim.Controlled || victim is HeroCompanion)
        {
            return;
        }

        var baseXp = Math.Max(1, victim.HitsMax / 10 + victim.Fame / 100);
        var given = new HashSet<HeroCompanion>();
        foreach (var de in victim.DamageEntries.ByDescending())
        {
            if (de.Damager is HeroCompanion { Deleted: false } h && de.DamageGiven > 0 && given.Add(h))
            {
                h.AddExperience(baseXp);
            }
        }

        foreach (var de in victim.DamageEntries.ByDescending())
        {
            if (de.Damager is PlayerMobile owner && de.DamageGiven > 0 && Of(owner) is { IsDeadPet: false } h &&
                h.Map == owner.Map && h.InRange(owner, 12) && given.Add(h))
            {
                h.AddExperience(Math.Max(1, baseXp / 2));
            }
        }
    }

    public static void Configure()
    {
        EventSink.Speech += OnTravelSpeech;
        CommandSystem.Register("Hero", AccessLevel.Player, e =>
        {
            if (e.Mobile is PlayerMobile pm)
            {
                if (Of(pm) is { } h)
                {
                    pm.SendGump(new HeroGump(pm, h));
                }
                else
                {
                    pm.SendMessage("You have no hero companion yet. Once the prologue is done, Kaelin will send one with you.");
                }
            }
        });
        CommandSystem.Register("CallHero", AccessLevel.Player, e =>
        {
            if (e.Mobile is PlayerMobile pm)
            {
                Call(pm, false);
            }
        });
    }

    /// <summary>Kaelin offers one once the prologue is done and you don't have one.</summary>
    public static bool CanOffer(PlayerMobile pm) => StarterQuest.StepOf(pm) == PrologueStep.Done && Of(pm) == null;

    public static string OfferText(PlayerMobile pm) =>
        "Before you go on: the road ahead is long, and no Shardwalker should walk it alone. The Lycaeum keeps sworn " +
        "wardens for this, and one has asked to go with you. They'll learn as you do, and they'll wear whatever gear " +
        "you give them.<BR><BR>" +
        $"<I>Pick the companion's role. For a {(ShardClasses.GetClass(pm) is { } c ? ShardClasses.ClassName(c) : "Shardwalker")}, " +
        $"Kaelin suggests a {RoleTitle(Recommended(pm))} ({Recommended(pm)}).</I>";
}

/// <summary>What heroes say: greetings, level ups, low hit points, places, gear and the story.</summary>
public static class HeroBanter
{
    private static string Pick(params string[] lines) => lines[Utility.Random(lines.Length)];

    public static string Greeting(HeroCompanion h) => h.Role switch
    {
        HeroRole.Fighter => Pick("Stay behind me. I mean it.", "Kaelin says you attract trouble. Good. I'm bored."),
        HeroRole.Healer => Pick("Try not to need me. You will anyway.", "I've patched up worse than you. Probably."),
        HeroRole.Mage => Pick("Point at something. I'll make it stop existing.", "The Lycaeum sends its regards. And me."),
        _ => Pick("I'll keep my distance. From them, not you.", "Show me the way. I'll show them my arrows.")
    };

    public static string LevelUp(HeroCompanion h) => Pick(
        "I'm getting the hang of this.", "That felt like a lesson.", "Stronger. I can feel it.", "Keep going. I'm keeping up.");

    public static string OwnerLow(HeroCompanion h) => h.Role switch
    {
        HeroRole.Healer => Pick("Hold on! I've got you!", "Stay with me!"),
        HeroRole.Fighter => Pick("Fall back! I'll hold them!", "Behind me, now!"),
        _ => Pick("You're hurt! Get out of there!", "Careful! Heal up!")
    };

    public static string NewGear(HeroCompanion h) => Pick("Fits well. Thank you.", "Better than what I had.", "I'll put it to use.", "Nice. Very nice.");

    public static string Idle(HeroCompanion h)
    {
        var owner = h.OwnerPlayer;
        var region = h.Region;
        if (region.IsPartOf<Regions.DungeonRegion>())
        {
            return Pick("I hate the dark. Not afraid of it. I just hate it.", "Something's watching us. Something always is, down here.",
                "Mind your step. Dungeons keep what they catch.", "Smells like old bones and older magic.");
        }

        if (region.IsPartOf<Regions.TownRegion>())
        {
            return Pick("Could use a hot meal while we're here.", "Busy town. Nobody's looked twice at us. Good.",
                "If you're shopping, I could use better boots.", "The guards here are half asleep.");
        }

        if (owner != null && StoryQuests.HasActive(owner))
        {
            return StoryQuests.CurrentActIndex(owner) switch
            {
                0 => Pick("The cult of the ruby... Mondain's leftovers. Let's sweep them up.", "Those slivers you carry hum at night. Did you know?"),
                1 => Pick("Time doors. Kaelin's gone pale since they started opening.", "Minax walked through time like a hallway. I'd rather not."),
                _ => Pick("Exodus. A machine with Mondain's mind. I keep thinking about it.", "Whatever happens on the Isle of Fire, I'm with you.")
            };
        }

        return Pick("Lovely day for it.", "Did you hear that? ...Never mind.", "Kaelin was right about you.",
            "I used to think the Virtues were just words. Watching you, I'm less sure.");
    }
}

/// <summary>Pick the hero's role (Kaelin's offer).</summary>
public class HeroRoleGump : DynamicGump
{
    private readonly PlayerMobile _pm;

    public override bool Singleton => true;

    public HeroRoleGump(PlayerMobile pm) : base(120, 80) => _pm = pm;

    protected override void BuildLayout(ref DynamicGumpBuilder b)
    {
        const int width = 440;
        var height = 70 + 4 * 62;
        var rec = HeroCompanion.Recommended(_pm);
        b.AddPage();
        b.AddBackground(0, 0, width, height, 9270);
        b.AddAlphaRegion(8, 8, width - 16, height - 16);
        b.AddHtml(15, 12, width - 30, 20, "<BASEFONT COLOR=#FFD700><B>Choose your companion</B></BASEFONT>");
        b.AddHtml(15, 32, width - 30, 20, "<BASEFONT COLOR=#AAAAAA>A sworn warden of the Lycaeum, for the whole road.</BASEFONT>");
        var y = 60;
        foreach (var role in Enum.GetValues<HeroRole>())
        {
            var isRec = role == rec;
            b.AddButton(15, y, 0xFA5, 0xFA7, 1 + (int)role);
            b.AddHtml(48, y, width - 60, 20,
                $"<BASEFONT COLOR={(isRec ? "#66FF66" : "#FFFFFF")}><B>{HeroCompanion.RoleTitle(role)}</B> ({role})" +
                $"{(isRec ? " · recommended for your class" : "")}</BASEFONT>");
            b.AddHtml(48, y + 20, width - 60, 38, $"<BASEFONT COLOR=#BBBBBB>{HeroCompanion.RoleText(role)}</BASEFONT>");
            y += 62;
        }
    }

    public override void OnResponse(NetState state, in RelayInfo info)
    {
        var i = info.ButtonID - 1;
        if (i >= 0 && i < 4 && HeroCompanion.CanOffer(_pm))
        {
            HeroCompanion.Grant(_pm, (HeroRole)i);
        }
    }
}

/// <summary>[hero: the hero's window.</summary>
public class HeroGump : DynamicGump
{
    private readonly PlayerMobile _pm;
    private readonly HeroCompanion _h;
    private readonly bool _confirmDismiss;

    public override bool Singleton => true;

    public HeroGump(PlayerMobile pm, HeroCompanion h, bool confirmDismiss = false) : base(110, 70)
    {
        _pm = pm;
        _h = h;
        _confirmDismiss = confirmDismiss;
    }

    protected override void BuildLayout(ref DynamicGumpBuilder b)
    {
        const int width = 440;
        var plan = _h.SkillPlan;
        var skillRows = (plan.Length + 1) / 2;
        var height = 470 + 24 + skillRows * 18;
        b.AddPage();
        b.AddBackground(0, 0, width, height, 9270);
        b.AddAlphaRegion(8, 8, width - 16, height - 16);

        b.AddTextEntryLimited(14, 12, 180, 20, 0x35, 0, _h.Name ?? "", 16);
        b.AddButton(198, 12, 0xFAB, 0xFAD, 2);
        b.AddHtml(230, 13, 60, 20, "<BASEFONT COLOR=#AAAAAA>Rename</BASEFONT>");
        b.AddHtml(14, 34, width - 28, 20,
            $"<BASEFONT COLOR=#FFD700><B>Level {_h.Level}</B></BASEFONT><BASEFONT COLOR=#AAAAAA> · the {HeroCompanion.RoleTitle(_h.Role)} ({_h.Role})" +
            $"{(_h.IsDeadPet ? " · <BASEFONT COLOR=#FF6666>spirit</BASEFONT>" : "")}</BASEFONT>");

        var need = HeroCompanion.ExperienceToNext(_h.Level);
        var fill = _h.Level >= HeroCompanion.MaxLevel ? 1.0 : Math.Clamp(_h.Experience / (double)need, 0, 1);
        b.AddImageTiled(14, 58, width - 28, 6, 0x805);
        if (fill > 0)
        {
            b.AddImageTiled(14, 58, Math.Max(1, (int)((width - 28) * fill)), 6, 0x806);
        }

        b.AddHtml(14, 66, width - 28, 18, _h.Level >= HeroCompanion.MaxLevel
            ? "<BASEFONT COLOR=#888888>Maximum level</BASEFONT>"
            : $"<BASEFONT COLOR=#888888>{_h.Experience:N0} / {need:N0} experience</BASEFONT>");

        var y = 88;
        b.AddHtml(14, y, 200, 18, $"<BASEFONT COLOR=#BBBBBB>Hits</BASEFONT> <BASEFONT COLOR=#FFFFFF>{_h.Hits}/{_h.HitsMax}</BASEFONT>");
        b.AddHtml(150, y, 140, 18, $"<BASEFONT COLOR=#BBBBBB>Mana</BASEFONT> <BASEFONT COLOR=#FFFFFF>{_h.Mana}/{_h.ManaMax}</BASEFONT>");
        b.AddHtml(290, y, 140, 18, $"<BASEFONT COLOR=#BBBBBB>Str/Dex/Int</BASEFONT> <BASEFONT COLOR=#FFFFFF>{_h.Str}/{_h.Dex}/{_h.Int}</BASEFONT>");
        y += 22;

        // Skills: now / at level 100, two columns.
        b.AddHtml(14, y, width - 28, 20,
            "<BASEFONT COLOR=#66CCFF><B>Skills</B></BASEFONT><BASEFONT COLOR=#AAAAAA> · now / at level 100</BASEFONT>");
        y += 22;
        for (var i = 0; i < plan.Length; i++)
        {
            var (skill, max) = plan[i];
            var x = i % 2 == 0 ? 14 : 14 + (width - 28) / 2;
            var row = y + i / 2 * 18;
            b.AddHtml(x, row, (width - 28) / 2, 18,
                $"<BASEFONT COLOR=#BBBBBB>{SkillLabel(skill)}</BASEFONT> <BASEFONT COLOR=#FFFFFF>{_h.Skills[skill].Base:0.0}</BASEFONT>" +
                $"<BASEFONT COLOR=#888888> / {max:0}</BASEFONT>");
        }

        y += skillRows * 18 + 6;

        // Talents.
        var points = _h.TalentPoints;
        b.AddHtml(14, y, width - 28, 20,
            $"<BASEFONT COLOR=#66CCFF><B>Talents</B></BASEFONT><BASEFONT COLOR=#AAAAAA> · one every {HeroCompanion.TalentEvery} levels, up to rank {HeroCompanion.MaxRank}" +
            $"{(points > 0 ? $" · <BASEFONT COLOR=#66FF66>{points} to pick</BASEFONT>" : "")}</BASEFONT>");
        y += 22;
        var talents = HeroCompanion.Talents[(int)_h.Role];
        for (var i = 0; i < 4; i++)
        {
            var (n, text) = talents[i];
            var rank = _h.Rank(i);
            if (points > 0 && rank < HeroCompanion.MaxRank)
            {
                b.AddButton(14, y, 0xFA8, 0xFAA, 10 + i);
            }

            b.AddHtml(46, y, width - 60, 20, $"<BASEFONT COLOR=#FFFFFF><B>{n}</B> {rank}/{HeroCompanion.MaxRank}</BASEFONT>");
            b.AddHtml(46, y + 18, width - 60, 20, $"<BASEFONT COLOR=#999999>{text}</BASEFONT>");
            y += 40;
        }

        // Gear.
        y += 4;
        var gear = new List<string>();
        foreach (var item in _h.Items)
        {
            if (item is BaseWeapon or BaseArmor or BaseClothing or BaseShield or BaseJewel)
            {
                gear.Add(item.Name ?? CliName(item));
            }
        }

        b.AddHtml(14, y, width - 28, 54,
            $"<BASEFONT COLOR=#66CCFF><B>Gear</B></BASEFONT><BASEFONT COLOR=#AAAAAA> (drop a weapon, armor, shield or clothing on {_h.Name} to give it): " +
            $"</BASEFONT><BASEFONT COLOR=#DDDDDD>{(gear.Count > 0 ? string.Join(", ", gear) : "nothing")}</BASEFONT>");
        y += 58;

        // Orders and options.
        string[] labels = { "Call", "Follow", "Guard", "Stay" };
        for (var i = 0; i < labels.Length; i++)
        {
            b.AddButton(14 + i * 100, y, 0xFA5, 0xFA7, 20 + i);
            b.AddHtml(47 + i * 100, y + 1, 60, 20, $"<BASEFONT COLOR=#FFFFFF>{labels[i]}</BASEFONT>");
        }

        y += 28;
        b.AddButton(14, y, _h.Banter ? 0xFA8 : 0xFA5, 0xFAA, 30);
        b.AddHtml(47, y + 1, 120, 20, $"<BASEFONT COLOR=#FFFFFF>Chatter: {(_h.Banter ? "on" : "off")}</BASEFONT>");
        b.AddButton(170, y, 0xFAB, 0xFAD, 31);
        b.AddHtml(203, y + 1, 100, 20, "<BASEFONT COLOR=#FFFFFF>Return gear</BASEFONT>");
        b.AddButton(320, y, 0xFB1, 0xFB3, 32);
        b.AddHtml(353, y + 1, 80, 20, _confirmDismiss
            ? "<BASEFONT COLOR=#FF4444>Sure? Again</BASEFONT>"
            : "<BASEFONT COLOR=#AAAAAA>Dismiss</BASEFONT>");
    }

    private static string SkillLabel(SkillName s) => s switch
    {
        SkillName.MagicResist => "Resisting Spells",
        SkillName.EvalInt => "Eval Int",
        _ => System.Text.RegularExpressions.Regex.Replace(s.ToString(), "(?<=[a-z])(?=[A-Z])", " ")
    };

    private static string CliName(Item item)
    {
        var n = item.GetType().Name;
        var sb = new System.Text.StringBuilder();
        foreach (var c in n)
        {
            if (char.IsUpper(c) && sb.Length > 0)
            {
                sb.Append(' ');
            }

            sb.Append(char.ToLowerInvariant(c));
        }

        return sb.ToString();
    }

    public override void OnResponse(NetState state, in RelayInfo info)
    {
        var id = info.ButtonID;
        if (id == 0 || _h.Deleted || _h.OwnerPlayer != _pm)
        {
            return;
        }

        var confirm = false;
        switch (id)
        {
            case 2:
                {
                    var name = info.GetTextEntry(0)?.Trim();
                    if (!string.IsNullOrEmpty(name) && System.Text.RegularExpressions.Regex.IsMatch(name, @"^[A-Za-z][A-Za-z \-']{0,15}$"))
                    {
                        _h.Name = name;
                    }
                    else
                    {
                        _pm.SendMessage(0x22, "That name won't do: letters and spaces, up to 16.");
                    }

                    break;
                }
            case >= 10 and <= 13:
                _h.PickTalent(id - 10);
                break;
            case 20:
                HeroCompanion.Call(_pm, false);
                break;
            case 21:
            case 22:
            case 23:
                {
                    if (_h.Map != _pm.Map || !_h.InRange(_pm, 14))
                    {
                        _pm.SendMessage($"{_h.Name} is too far away to hear you: Call first.");
                        break;
                    }

                    var order = id switch { 21 => OrderType.Follow, 22 => OrderType.Guard, _ => OrderType.Stay };
                    _h.IssueOrder(order, _pm, order == OrderType.Follow ? _pm : null);
                    break;
                }
            case 30:
                _h.Banter = !_h.Banter;
                break;
            case 31:
                _h.ReturnGear();
                _pm.SendMessage($"{_h.Name}'s gear is in your pack.");
                break;
            case 32:
                if (_confirmDismiss)
                {
                    _h.Dismiss();
                    return;
                }

                confirm = true;
                break;
        }

        _pm.SendGump(new HeroGump(_pm, _h, confirm));
    }
}
