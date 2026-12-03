using System;
using System.Collections.Generic;
using Server.Engines.PartySystem;
using Server.Items;
using Server.Mobiles;
using Server.Network;

namespace Server.Custom.Talismans;

/// <summary>
/// Shard custom: the Cleric, Bard and Beastmaster classes (talisman bonuses and sigils).
/// Hooks: Bandage and SpellHelper.Heal (ModifyHealing), the bard skills (BardDifficultyBonus,
/// OnBardSuccess), BaseWeapon (ScaleCreatureMeleeDamage), BaseCreature.HitsMax (PetHitsBonus), and the
/// shared buffs read by WeaponDamageBonus, ModifySpellDamage and IncomingDamageReduction.
/// </summary>
public static partial class TalismanSystem
{
    // Timed effects that also work on players and pets without a talisman: (strength, until).
    private static readonly Dictionary<Mobile, (int Percent, DateTime Until)> _hymn = new();
    private static readonly Dictionary<Mobile, (int Percent, DateTime Until)> _discord = new();
    private static readonly Dictionary<Mobile, (int Percent, DateTime Until)> _sanctuary = new();
    private static readonly Dictionary<Mobile, (int Percent, DateTime Until)> _feral = new();

    private static int Timed(Dictionary<Mobile, (int Percent, DateTime Until)> d, Mobile m)
    {
        if (m == null || !d.TryGetValue(m, out var e))
        {
            return 0;
        }

        if (Core.Now < e.Until)
        {
            return e.Percent;
        }

        d.Remove(m);
        return 0;
    }

    private static void InitializeClasses()
    {
        Timer.StartTimer(TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(5), SyncPackLeader);
    }

    /// <summary>Extra damage percent anyone deals: Battle Hymn on the attacker, Echoing Discord on the target.</summary>
    private static int SharedDamageBonus(Mobile attacker, Mobile defender) =>
        Timed(_hymn, attacker) + Timed(_discord, defender);

    private static bool IsUndead(Mobile m) =>
        m is BaseCreature && SlayerGroup.GetEntryByName(SlayerName.Silver)?.Slays(m) == true;

    /// <summary>Cleric Smite Undead: extra damage percent against undead.</summary>
    private static int SmiteBonus(PlayerMobile pm, AscendantTalisman t, Mobile target)
    {
        if (!Acts(t, TalismanKind.Cleric) || !IsUndead(target) || t.ActiveSigil(SigilKind.SmiteUndead) is not { } s)
        {
            return 0;
        }

        CountPassiveUse(pm, t, s);
        return 10 + 3 * s.Level;
    }

    /// <summary>You, your party in range, and every pet of theirs in range.</summary>
    private static List<Mobile> Allies(PlayerMobile pm, int range)
    {
        var owners = new HashSet<Mobile> { pm };
        if (Party.Get(pm) is { } party)
        {
            foreach (var info in party.Members)
            {
                if (info.Mobile is { Deleted: false, Alive: true } m && m.Map == pm.Map && m.InRange(pm, range))
                {
                    owners.Add(m);
                }
            }
        }

        var list = new List<Mobile>(owners);
        foreach (var m in pm.GetMobilesInRange(range))
        {
            if (m is BaseCreature { Alive: true } bc && (bc.Controlled || bc.Summoned) &&
                bc.GetMaster() is { } master && owners.Contains(master))
            {
                list.Add(bc);
            }
        }

        return list;
    }

    // ------------------------------------------------------------------ Cleric

    /// <summary>Bandages and healing spells (Bandage, SpellHelper.Heal). Returns the amount to heal.</summary>
    public static int ModifyHealing(Mobile healer, Mobile patient, int amount)
    {
        if (amount <= 0 || healer is not PlayerMobile pm || GetActive(pm) is not { } t || !Acts(t, TalismanKind.Cleric))
        {
            return amount;
        }

        var healed = (int)(amount * (1 + (t.Kind == TalismanKind.Adventurer ? 0.015 : 0.03) * t.TalismanLevel));
        GiveExperience(pm, t, healed * 2);

        if (patient != pm && t.ActiveSigil(SigilKind.Grace) is { } grace && pm.Hits < pm.HitsMax)
        {
            pm.Heal(Math.Max(1, healed * (10 + 2 * grace.Level) / 100), pm, false);
            CountPassiveUse(pm, t, grace);
        }

        // Any healing on a player: half of it also becomes a damage shield, up to their max hit points (owner, 2 Dec)
        if (t.Kind == TalismanKind.Cleric)
        {
            AddHealShield(patient, healed);
        }

        return healed;
    }

    /// <summary>
    /// The heal shield (Cleric players and Lifekeeper companions): half of a heal on a player becomes a damage shield,
    /// up to their max hit points, for 60 seconds.
    /// </summary>
    public static void AddHealShield(Mobile patient, int healed)
    {
        if (healed <= 1 || patient is not PlayerMobile target || !target.Alive)
        {
            return;
        }

        var now = Shield(target) + healed / 2;
        _shields[target] = (Math.Min(now, target.HitsMax), Core.Now + ShieldTime);
        target.FixedParticles(0x375A, 1, 10, 5018, 0x47E, 0, EffectLayer.Waist);
        target.SendMessage(0x47E, $"A holy shield holds {Shield(target)} damage.");
    }

    private static readonly TimeSpan ShieldTime = TimeSpan.FromSeconds(60);
    private static readonly Dictionary<Mobile, (int Amount, DateTime Until)> _shields = new();

    private static int Shield(Mobile m) =>
        _shields.TryGetValue(m, out var s) && Core.Now < s.Until ? s.Amount : 0;

    /// <summary>Cleric overheal shield soaks damage first (PlayerMobile.Damage). Returns what gets through.</summary>
    public static int AbsorbShield(Mobile m, int damage)
    {
        var shield = Shield(m);
        if (shield <= 0 || damage <= 0)
        {
            _shields.Remove(m);
            return damage;
        }

        var soaked = Math.Min(shield, damage);
        if (shield - soaked > 0)
        {
            _shields[m] = (shield - soaked, _shields[m].Until);
        }
        else
        {
            _shields.Remove(m);
            m.SendMessage(0x47E, "Your holy shield fades.");
        }

        return damage - soaked;
    }

    // ------------------------------------------------------------------ Bard

    /// <summary>Skill points taken off provocation, peacemaking and discordance difficulty.</summary>
    public static double BardDifficultyBonus(Mobile bard) =>
        GetActive(bard) is { Kind: TalismanKind.Bard } t ? 2.5 * t.TalismanLevel : 0;

    public static void OnBardSuccess(Mobile bard)
    {
        if (bard is PlayerMobile pm && GetActive(pm) is { Kind: TalismanKind.Bard } t)
        {
            GiveExperience(pm, t, 120);
        }
    }

    // ------------------------------------------------------------------ creatures fighting (pets, provoked)

    /// <summary>Creature melee damage (BaseWeapon): Beastmaster pets, provoked creatures, Kinship and Sanctuary on pets.</summary>
    public static int ScaleCreatureMeleeDamage(Mobile attacker, Mobile defender, int damage)
    {
        if (damage <= 0 || !Enabled)
        {
            return damage;
        }

        var mult = 1.0;

        if (attacker is BaseCreature bc && IsHostileCreature(defender))
        {
            if (bc.Controlled && bc.ControlMaster is PlayerMobile owner && GetActive(owner) is { Kind: TalismanKind.Beastmaster } bt)
            {
                mult += 0.02 * bt.TalismanLevel + Timed(_feral, owner) / 100.0;
                GiveExperience(owner, bt, damage);
            }

            if (bc.BardProvoked && bc.BardMaster is PlayerMobile bard && GetActive(bard) is { Kind: TalismanKind.Bard } dt)
            {
                GiveExperience(bard, dt, damage * 0.5);
                if (dt.ActiveSigil(SigilKind.Dirge) is { } dirge)
                {
                    mult += (10 + 3 * dirge.Level) / 100.0;
                    CountPassiveUse(bard, dt, dirge);
                }
            }

            mult += SummonDamageBonus(bc, damage); // Summoner
            mult += SharedDamageBonus(attacker, defender) / 100.0;
        }

        if (defender is BaseCreature pet && pet.Controlled && IsHostileCreature(attacker))
        {
            mult -= Timed(_sanctuary, pet) / 100.0;
            if (pet.ControlMaster is PlayerMobile master && GetActive(master) is { Kind: TalismanKind.Beastmaster } kt &&
                kt.ActiveSigil(SigilKind.Kinship) is { } kin)
            {
                mult -= (10 + 2 * kin.Level) / 100.0;
                CountPassiveUse(master, kt, kin);
            }
        }

        return Math.Max(1, (int)(damage * Math.Max(0.4, mult)));
    }

    // Beastmaster hero ability, Unbreakable Bond: a pet that would die has 5% a talisman level to survive at 25% health
    // (each pet once every 5 minutes). From BaseCreature.OnBeforeDeath; true cancels the death.
    private static readonly Dictionary<Mobile, DateTime> _bond = new();

    public static bool UnbreakableBond(BaseCreature pet)
    {
        if (!pet.Controlled || pet.Summoned || pet.ControlMaster is not PlayerMobile owner ||
            GetActive(owner) is not { Kind: TalismanKind.Beastmaster } t ||
            _bond.TryGetValue(pet, out var next) && Core.Now < next || Utility.Random(100) >= 5 * t.TalismanLevel)
        {
            return false;
        }

        _bond[pet] = Core.Now + TimeSpan.FromMinutes(5);
        pet.Hits = Math.Max(1, pet.HitsMax / 4);
        pet.FixedParticles(0x376A, 9, 32, 5030, 0x1BB, 0, EffectLayer.Waist);
        pet.PlaySound(0x1F2);
        pet.PublicOverheadMessage(MessageType.Regular, 0x1BB, false, "*refuses to fall*");
        owner.SendMessage(0x1BB, $"Your bond keeps {pet.Name} alive!");
        return true;
    }

    /// <summary>Beastmaster: extra hit points for the wearer's pets (BaseCreature.HitsMax).</summary>
    public static int PetHitsBonus(BaseCreature bc, int baseHits) =>
        (bc.Controlled && bc.ControlMaster is PlayerMobile m && GetActive(m) is { Kind: TalismanKind.Beastmaster } t
            ? baseHits * 5 * t.TalismanLevel / 100
            : 0) + SummonHitsBonus(bc, baseHits);

    /// <summary>Beastmaster Pack Leader: +1 follower slot (+2 at sigil level 10). The bonus is remembered across restarts.</summary>
    private static void SyncPackLeader()
    {
        foreach (var ns in NetState.Instances)
        {
            if (ns.Mobile is not PlayerMobile pm)
            {
                continue;
            }

            FormTick(pm);

            var want = 0;
            var t = GetActive(pm);
            var s = t?.Kind switch
            {
                TalismanKind.Beastmaster => t.ActiveSigil(SigilKind.PackLeader),
                TalismanKind.Summoner    => t.ActiveSigil(SigilKind.BoundSpirits),
                _                        => null
            };

            if (s != null)
            {
                want = s.Level >= 10 ? 2 : 1;
                CountPassiveUse(pm, t, s);
            }

            if (t?.Kind == TalismanKind.Summoner)
            {
                want += 1; // hero ability: one more follower slot (6 in all, before Bound Spirits)
            }

            var have = 0;
            foreach (var flag in ShardData.TakeFlagsWithPrefix(pm, "packleader:"))
            {
                int.TryParse(flag["packleader:".Length..], out have);
            }

            if (want != have)
            {
                pm.FollowersMax += want - have;
            }

            if (want > 0)
            {
                ShardData.SetFlag(pm, $"packleader:{want}");
            }
        }
    }

    // ------------------------------------------------------------------ usable sigils

    private static readonly SigilKind[] _classActiveKinds =
    {
        SigilKind.Sanctuary, SigilKind.MassMend, SigilKind.Purify,
        SigilKind.BattleHymn, SigilKind.RallyingSong, SigilKind.Lullaby, SigilKind.EchoingDiscord,
        SigilKind.MendBeast, SigilKind.FeralCommand, SigilKind.CallOfTheWild
    };

    private static bool IsClassActive(SigilKind k) => Array.IndexOf(_classActiveKinds, k) >= 0 || IsClassActive2(k);

    /// <summary>Uses a Cleric, Bard or Beastmaster sigil. Returns false if it did nothing (no cooldown then).</summary>
    private static bool UseClassSigil(PlayerMobile pm, SigilState s, out double cooldown)
    {
        var lvl = s.Level;
        cooldown = 0;
        switch (s.Kind)
        {
            case SigilKind.Sanctuary:
            {
                var until = Core.Now + TimeSpan.FromSeconds(10 + lvl / 2.0);
                foreach (var m in Allies(pm, 6))
                {
                    _sanctuary[m] = (15 + 2 * lvl, until);
                    m.FixedParticles(0x376A, 9, 32, 5030, 0x47E, 0, EffectLayer.Waist);
                }

                pm.PlaySound(0x1E9);
                cooldown = 60;
                return true;
            }
            case SigilKind.MassMend:
                foreach (var m in Allies(pm, 8))
                {
                    if (m.Hits < m.HitsMax)
                    {
                        m.Heal(Math.Max(5, m.HitsMax * (10 + 2 * lvl) / 100), pm);
                        m.FixedParticles(0x376A, 9, 32, 5005, EffectLayer.Waist);
                    }
                }

                pm.PlaySound(0x202);
                cooldown = 45;
                return true;
            case SigilKind.Purify:
                foreach (var m in Allies(pm, 6))
                {
                    m.CurePoison(pm);
                    m.Paralyzed = false;
                    foreach (var mod in new List<StatMod>(m.StatMods))
                    {
                        if (mod.Offset < 0)
                        {
                            m.RemoveStatMod(mod.Name);
                        }
                    }

                    m.FixedParticles(0x373A, 10, 15, 5012, EffectLayer.Waist);
                }

                pm.PlaySound(0x1E0);
                cooldown = 30;
                return true;
            case SigilKind.BattleHymn:
            {
                var until = Core.Now + TimeSpan.FromSeconds(20);
                foreach (var m in Allies(pm, 8))
                {
                    _hymn[m] = (10 + lvl, until);
                    m.FixedParticles(0x375A, 10, 15, 5018, 0x2B, 0, EffectLayer.Waist);
                }

                pm.PublicOverheadMessage(MessageType.Regular, 0x2B, false, "*plays a stirring battle hymn*");
                pm.PlaySound(0x52);
                cooldown = 1; // Bards: no cooldown on their songs (1 s against double clicks)
                return true;
            }
            case SigilKind.RallyingSong:
            {
                var allies = Allies(pm, 8);
                var amount = 2 + lvl;
                pm.PublicOverheadMessage(MessageType.Regular, 0x2B, false, "*plays a rallying song*");
                pm.PlaySound(0x4C);
                for (var i = 1; i <= 5; i++)
                {
                    Timer.StartTimer(TimeSpan.FromSeconds(2 * i), () =>
                    {
                        foreach (var m in allies)
                        {
                            if (!m.Deleted && m.Alive && m.Hits < m.HitsMax)
                            {
                                m.Heal(amount, pm, false);
                            }
                        }
                    });
                }

                cooldown = 1; // Bards: no cooldown on their songs (1 s against double clicks)
                return true;
            }
            case SigilKind.Lullaby:
            {
                var until = Core.Now + TimeSpan.FromSeconds(4 + lvl / 2.0);
                var calmed = 0;
                foreach (var m in pm.GetMobilesInRange(8))
                {
                    if (m is BaseCreature bc && IsHostileCreature(bc) && !IsBossLike(bc))
                    {
                        bc.Pacify(pm, until);
                        bc.FixedParticles(0x376A, 1, 32, 0x15BD, EffectLayer.Waist);
                        calmed++;
                    }
                }

                pm.PlaySound(0x418);
                pm.SendMessage(0x2B, calmed > 0 ? $"Your lullaby calms {calmed} creature(s)." : "There is nothing here to calm.");
                cooldown = 1; // Bards: no cooldown on their songs (1 s against double clicks)
                return calmed > 0;
            }
            case SigilKind.EchoingDiscord:
            {
                var center = pm.Combatant as Mobile ?? pm;
                var until = Core.Now + TimeSpan.FromSeconds(15);
                var hit = 0;
                foreach (var m in center.GetMobilesInRange(5))
                {
                    if (IsHostileCreature(m) && pm.CanBeHarmful(m, false))
                    {
                        _discord[m] = (10 + 2 * lvl, until);
                        m.FixedParticles(0x374A, 10, 15, 5028, 0x2B, 0, EffectLayer.Head);
                        hit++;
                    }
                }

                pm.PlaySound(0x58);
                pm.SendMessage(0x2B, hit > 0 ? $"Your discord echoes through {hit} creature(s)." : "There is nothing here to discord.");
                cooldown = 1; // Bards: no cooldown on their songs (1 s against double clicks)
                return hit > 0;
            }
            case SigilKind.MendBeast:
            {
                var mended = 0;
                foreach (var m in pm.GetMobilesInRange(12))
                {
                    if (m is BaseCreature { Alive: true } bc && bc.Controlled && bc.ControlMaster == pm)
                    {
                        bc.CurePoison(pm);
                        bc.Heal(Math.Max(5, bc.HitsMax * (20 + 3 * lvl) / 100), pm);
                        bc.FixedParticles(0x376A, 9, 32, 5005, EffectLayer.Waist);
                        mended++;
                    }
                }

                pm.SendMessage(0x1BB, mended > 0 ? $"You mend {mended} of your pets." : "You have no pets nearby.");
                cooldown = 30;
                return mended > 0;
            }
            case SigilKind.FeralCommand:
                _feral[pm] = (25 + 3 * lvl, Core.Now + TimeSpan.FromSeconds(15));
                pm.PublicOverheadMessage(MessageType.Regular, 0x1BB, false, "*lets out a feral command*");
                pm.PlaySound(0x0E6);
                cooldown = 60;
                return true;
            case SigilKind.CallOfTheWild:
            {
                var wolf = new DireWolf { Name = "a wild companion" };
                wolf.SetDamage(8 + lvl, 14 + lvl);
                wolf.SetHits(60 + 8 * lvl);
                Pets.Companions.MatchCompanion(pm, wolf); // as strong as your companion, when one is out
                if (!BaseCreature.Summon(wolf, true, pm, pm.Location, 0x0E6, TimeSpan.FromSeconds(60 + 6 * lvl)))
                {
                    return false;
                }

                cooldown = 120;
                return true;
            }
            default:
                return UseClassSigil2(pm, s, out cooldown);
        }
    }
}
