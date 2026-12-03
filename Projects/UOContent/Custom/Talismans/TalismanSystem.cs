using System;
using System.Collections.Generic;
using Server.Gumps;
using Server.Items;
using Server.Mobiles;
using Server.Multis;
using Server.Spells;

namespace Server.Custom.Talismans;

/// <summary>
/// Shard custom: the rules of the Ascendant talismans. Called from small "Shard custom" hooks in
/// BaseWeapon.OnHit, SpellHelper.Damage, Spell.ScaleMana, PlayerMobile.Damage and the shard's
/// creature death handler.
///
/// Talismans only work against creatures: never against players or their pets and summons.
/// Fighting another player puts the talisman back to sleep for the attunement time.
/// Settings are shard.talismans.* keys.
/// </summary>
public static partial class TalismanSystem
{
    public static bool Enabled => ServerConfiguration.GetSetting("shard.talismans.enabled", true);

    public static TimeSpan AttuneTime =>
        TimeSpan.FromMinutes(ServerConfiguration.GetSetting("shard.talismans.attuneMinutes", 10));

    public static int TributeGold => ServerConfiguration.GetSetting("shard.talismans.tributeGold", 5000);

    private static double XpRate => ServerConfiguration.GetSetting("shard.talismans.experienceRatePercent", 100) / 100.0;

    private const int MaxXpPerHit = 150;

    private static readonly Dictionary<Mobile, Dictionary<SigilKind, DateTime>> _cooldowns = new();
    private static readonly Dictionary<Mobile, Dictionary<SigilKind, DateTime>> _buffs = new();
    private static readonly Dictionary<Mobile, (Mobile Hunter, DateTime Until)> _marked = new();
    private static readonly Dictionary<Mobile, PlayerMobile> _shotBy = new();
    private static readonly Dictionary<Mobile, DateTime> _riposte = new();

    private const int RipostePercentPerLevel = 1;

    // ------------------------------------------------------------------ hero abilities (one per class)

    /// <summary>Warlord: +1% weapon damage for every 1% of health missing (+99% at 1% health).</summary>
    private static int WarlordFury(PlayerMobile pm) =>
        pm.HitsMax > 0 ? Math.Clamp(100 - pm.Hits * 100 / pm.HitsMax, 0, 99) : 0;

    // Assassin: the first strike within 2 seconds of leaving hiding does 500% damage; killing can vanish you
    private static readonly Dictionary<Mobile, DateTime> _revealed = new();

    /// <summary>From PlayerMobile.OnHiddenChanged: an Assassin stepping out of hiding readies an ambush.</summary>
    public static void OnRevealed(PlayerMobile pm)
    {
        if (GetActive(pm) is { Kind: TalismanKind.Assassin })
        {
            _revealed[pm] = Core.Now + TimeSpan.FromSeconds(2);
        }
    }

    private static bool Ambush(PlayerMobile pm) => _revealed.Remove(pm, out var until) && Core.Now < until;

    /// <summary>Assassin: 5% a talisman level to slip into hiding on a kill.</summary>
    private static void KillVanish(PlayerMobile pm)
    {
        if (GetActive(pm) is not { Kind: TalismanKind.Assassin } t || !pm.Alive || Utility.Random(100) >= 5 * t.TalismanLevel)
        {
            return;
        }

        pm.FixedParticles(0x3728, 10, 15, 5042, EffectLayer.Head);
        pm.PlaySound(0x22F);
        pm.Combatant = null;
        pm.Warmode = false;
        pm.Hidden = true;
        pm.SendMessage(0x455, "You vanish into the shadows.");
    }

    /// <summary>Archmage: a resisted spell refunds half its mana. From MagerySpell.CheckResisted.</summary>
    public static void OnSpellResisted(Mobile caster, int mana)
    {
        if (caster is PlayerMobile pm && GetActive(pm) is { Kind: TalismanKind.Archmage } && mana > 1)
        {
            pm.Mana += mana / 2;
            pm.SendMessage(0x4F2, $"The resisted spell's energy returns to you (+{mana / 2} mana).");
        }
    }

    // Bulwark hero ability, Rally: at 5% health or less, each hit taken has a 5% chance to restore 50 hit points
    // (once every 5 minutes)
    private static readonly Dictionary<Mobile, DateTime> _rally = new();

    private static void Rally(PlayerMobile pm, AscendantTalisman t)
    {
        if (t is not { Kind: TalismanKind.Bulwark } || !pm.Alive || pm.Hits > pm.HitsMax * 5 / 100 ||
            _rally.TryGetValue(pm, out var next) && Core.Now < next || Utility.Random(100) >= 5)
        {
            return;
        }

        _rally[pm] = Core.Now + TimeSpan.FromMinutes(5);
        pm.Hits += 50;
        pm.FixedParticles(0x376A, 9, 32, 5030, 0x8A5, 0, EffectLayer.Waist);
        pm.PlaySound(0x1F2);
        pm.PublicOverheadMessage(MessageType.Regular, 0x8A5, false, "*rallies*");
    }

    // Bulwark: each missed shield parry adds 10% parry chance, up to 5 stacks; a parry clears them
    private const int MaxParryStacks = 5;
    private static readonly Dictionary<Mobile, int> _parryStacks = new();

    public static double ParryStackBonus(Mobile m) =>
        _parryStacks.TryGetValue(m, out var n) && GetActive(m) is { Kind: TalismanKind.Bulwark } ? 0.10 * n : 0;

    public static void OnParryResult(Mobile m, bool parried)
    {
        if (GetActive(m) is not { Kind: TalismanKind.Bulwark })
        {
            _parryStacks.Remove(m);
            return;
        }

        if (parried)
        {
            _parryStacks.Remove(m);
            return;
        }

        _parryStacks.TryGetValue(m, out var n);
        if (n < MaxParryStacks)
        {
            _parryStacks[m] = n + 1;
            m.SendMessage(0x3B2, $"You steady your shield (+{10 * (n + 1)}% parry).");
        }
    }
    private static readonly TimeSpan RiposteWindow = TimeSpan.FromSeconds(6);

    /// <summary>
    /// Called when a player parries a weapon blow (BaseShield.OnHit / BaseWeapon.AbsorbDamageAOS).
    /// A Bulwark wearer's next melee hit within a few seconds deals extra damage.
    /// </summary>
    public static void OnParry(Mobile defender, Mobile attacker)
    {
        var t = GetActive(defender);
        attacker ??= defender.Combatant as Mobile;
        if (t == null || t.Kind != TalismanKind.Bulwark || !IsHostileCreature(attacker))
        {
            return;
        }

        _riposte[defender] = Core.Now + RiposteWindow;
    }

    public static void Initialize()
    {
        InitializeClasses();

        CommandSystem.Register("Talisman", AccessLevel.Player, e =>
        {
            if (e.Mobile is PlayerMobile cpm && cpm.Talisman is TalismanCodex codex)
            {
                cpm.SendGump(new TalismanCodexGump(cpm, codex));
            }
            else if (e.Mobile is PlayerMobile pm && pm.Talisman is AscendantTalisman t)
            {
                pm.SendGump(new TalismanGump(pm, t));
            }
            else
            {
                e.Mobile.SendMessage("You aren't wearing an Ascendant talisman. Visit the Talisman Shrine at the West Britain Bank.");
            }
        });

        CommandSystem.Register("Sigil", AccessLevel.Player, e =>
        {
            if (e.Mobile is PlayerMobile pm)
            {
                UseSigilSlot(pm, e.Length > 0 ? e.GetInt32(0) : 1);
            }
        });

        CommandSystem.Register("FuseSigils", AccessLevel.Player, e => FuseSigils(e.Mobile));
    }

    // ------------------------------------------------------------------ helpers

    // Not while the world is loading: a pet can be read from the save before its owner's items exist.
    public static AscendantTalisman GetActive(Mobile m) =>
        Enabled && !World.Loading && m is PlayerMobile { Alive: true } pm && GetWorn(pm) is { IsAttuned: true } t ? t : null;

    /// <summary>The talisman a player is using: worn directly, or the active one in a worn codex.</summary>
    public static AscendantTalisman GetWorn(Mobile m)
    {
        var t = m?.Talisman switch
        {
            AscendantTalisman a => a,
            TalismanCodex c     => c.Active,
            _                   => null
        };

        // Classes: a talisman of another class does nothing for you.
        return t != null && Server.Custom.Classes.ShardClasses.CanUse(m, t, out _) ? t : null;
    }

    /// <summary>Players and everything they control (pets, summons).</summary>
    public static bool IsPlayerSide(Mobile m) =>
        m is PlayerMobile || m is BaseCreature bc && bc.GetMaster() is PlayerMobile;

    private static bool IsHostileCreature(Mobile m) =>
        m is BaseCreature { Deleted: false, Alive: true } bc && bc.GetMaster() is not PlayerMobile;

    private static bool IsBossLike(Mobile m) =>
        m is BaseCreature bc && (bc.Fame >= 20000 || bc.IsParagon || bc is BaseChampion);

    private static bool InHouse(Mobile m) => BaseHouse.FindHouseAt(m) != null;

    private static bool Ready(Mobile m, SigilKind k) =>
        !_cooldowns.TryGetValue(m, out var d) || !d.TryGetValue(k, out var until) || Core.Now >= until;

    private static void SetCooldown(Mobile m, SigilKind k, double seconds)
    {
        if (!_cooldowns.TryGetValue(m, out var d))
        {
            _cooldowns[m] = d = new Dictionary<SigilKind, DateTime>();
        }

        d[k] = Core.Now + TimeSpan.FromSeconds(seconds);
    }

    public static TimeSpan CooldownLeft(Mobile m, SigilKind k) =>
        _cooldowns.TryGetValue(m, out var d) && d.TryGetValue(k, out var until) && until > Core.Now
            ? until - Core.Now
            : TimeSpan.Zero;

    private static bool BuffActive(Mobile m, SigilKind k) =>
        _buffs.TryGetValue(m, out var d) && d.TryGetValue(k, out var until) && Core.Now < until;

    private static void SetBuff(Mobile m, SigilKind k, double seconds)
    {
        if (!_buffs.TryGetValue(m, out var d))
        {
            _buffs[m] = d = new Dictionary<SigilKind, DateTime>();
        }

        d[k] = Core.Now + TimeSpan.FromSeconds(seconds);
    }

    /// <summary>Rolls a passive sigil. On success it starts the cooldown and counts a use.</summary>
    private static bool Proc(PlayerMobile pm, AscendantTalisman t, SigilKind k, int chance, double cooldown, out int level)
    {
        level = 0;
        var s = t.ActiveSigil(k);
        if (s == null || !Ready(pm, k) || Utility.Random(100) >= chance)
        {
            return false;
        }

        SetCooldown(pm, k, cooldown);
        t.AddSigilUse(pm, s);
        level = s.Level;
        return true;
    }

    /// <summary>For always-on sigils: counts a use now and then so they still level.</summary>
    private static void CountPassiveUse(PlayerMobile pm, AscendantTalisman t, SigilState s)
    {
        if (Ready(pm, s.Kind))
        {
            SetCooldown(pm, s.Kind, 10);
            t.AddSigilUse(pm, s);
        }
    }

    // ------------------------------------------------------------------ Adventurer (the generic class)

    private static readonly TalismanKind[] _borrowable =
        { TalismanKind.Bulwark, TalismanKind.Warlord, TalismanKind.Hunter, TalismanKind.Assassin, TalismanKind.Archmage, TalismanKind.Cleric };

    /// <summary>Classes whose sigils an Adventurer's talisman can hold.</summary>
    public static bool AdventurerBorrows(TalismanKind kind) => Array.IndexOf(_borrowable, kind) >= 0;

    /// <summary>Whether this talisman's sigils of a class work: its own class, or an Adventurer borrowing them.</summary>
    private static bool Acts(AscendantTalisman t, TalismanKind kind) =>
        t != null && (t.Kind == kind || t.Kind == TalismanKind.Adventurer && AdventurerBorrows(kind));

    private static readonly TalismanKind[] _adventurerHits =
        { TalismanKind.Bulwark, TalismanKind.Warlord, TalismanKind.Hunter, TalismanKind.Assassin };

    private static bool IsOneHandedMelee(BaseWeapon w) => w is not BaseRanged and not Fists && w.Layer == Layer.OneHanded;

    private static bool MatchesStyle(TalismanKind kind, BaseWeapon w) => kind switch
    {
        TalismanKind.Warlord or TalismanKind.Bulwark => w is not BaseRanged,
        TalismanKind.Hunter                          => w is BaseRanged,
        TalismanKind.Assassin                        => IsOneHandedMelee(w),
        TalismanKind.Shapeshifter                    => w is not BaseRanged,
        TalismanKind.Adventurer                      => true,
        _                                            => false
    };

    private static void GiveExperience(PlayerMobile pm, AscendantTalisman t, double damage, double penalty = 1.0)
    {
        if (InHouse(pm))
        {
            return;
        }

        var xp = (int)(Math.Min(damage, MaxXpPerHit) * XpRate * penalty);
        t.AddExperience(pm, xp);
    }

    // ------------------------------------------------------------------ PvP

    /// <summary>Called whenever a player fights another player: the talisman goes back to sleep.</summary>
    public static void OnPvp(Mobile m)
    {
        if (m is not PlayerMobile pm || GetWorn(pm) is not { } t)
        {
            return;
        }

        if (t.IsAttuned)
        {
            pm.SendMessage(0x22, "Your talisman's power fades as you fight another player.");
        }

        t.StartAttunement(AttuneTime);
    }

    private static void CheckPvp(Mobile attacker, Mobile defender)
    {
        var a = attacker is BaseCreature abc ? abc.GetMaster() : attacker;
        var d = defender is BaseCreature dbc ? dbc.GetMaster() : defender;
        if (a is PlayerMobile pa && d is PlayerMobile pd && pa != pd)
        {
            OnPvp(pa);
            OnPvp(pd);
        }
    }

    // ------------------------------------------------------------------ poison (Assassin)

    /// <summary>
    /// Assassin: chance a poisoned one-handed weapon refills all its poison charges on a hit, 2% per level (20% at level 10).
    /// A full coat is what the Poisoning skill gives: 18 - 2 x poison level charges. Returning true also skips the use of a charge.
    /// Called from BaseSword, BaseKnife and BaseSpear before a charge is used.
    /// </summary>
    public static bool KeepPoisonCharge(Mobile attacker, Mobile defender, BaseWeapon weapon)
    {
        var t = GetActive(attacker);
        if (t == null || t.Kind != TalismanKind.Assassin || !IsHostileCreature(defender) || !MatchesStyle(t.Kind, weapon))
        {
            return false;
        }

        if (Utility.Random(100) >= 2 * t.TalismanLevel || weapon.Poison == null)
        {
            return false;
        }

        var full = 18 - weapon.Poison.Level * 2;
        if (weapon.PoisonCharges < full)
        {
            weapon.PoisonCharges = full;
            attacker.SendMessage(0x44, "Your talisman renews the poison on your blade.");
        }

        return true;
    }

    /// <summary>Assassin: poison ticks the wearer caused deal +2% damage per level (+20% at level 10). Called from Poison.cs.</summary>
    public static int ModifyPoisonDamage(Mobile from, Mobile target, int damage)
    {
        var t = GetActive(from);
        if (t == null || t.Kind != TalismanKind.Assassin || !IsHostileCreature(target) || damage <= 0)
        {
            return damage;
        }

        return (int)Math.Round(damage * (1 + 0.02 * t.TalismanLevel), MidpointRounding.AwayFromZero);
    }

    // ------------------------------------------------------------------ weapons

    /// <summary>Hunter: relative hit chance bonus with bows and crossbows, +2% per level (+20% at level 10).</summary>
    public static double HitChanceBonus(Mobile attacker, Mobile defender, BaseWeapon weapon)
    {
        var t = GetActive(attacker);
        if (t == null || t.Kind != TalismanKind.Hunter || !IsHostileCreature(defender) || !MatchesStyle(t.Kind, weapon))
        {
            return 0;
        }

        return 0.02 * t.TalismanLevel;
    }

    /// <summary>Extra damage percent for a weapon hit (BaseWeapon.OnHit).</summary>
    public static int WeaponDamageBonus(Mobile attacker, Mobile defender, BaseWeapon weapon)
    {
        CheckPvp(attacker, defender);
        if (!IsHostileCreature(defender))
        {
            return 0;
        }

        var shared = SharedDamageBonus(attacker, defender) + TrackedBonus(attacker, defender);
        var t = GetActive(attacker);
        if (t == null)
        {
            return shared;
        }

        var pm = (PlayerMobile)attacker;
        if (!MatchesStyle(t.Kind, weapon))
        {
            return shared + SmiteBonus(pm, t, defender);
        }

        var bonus = shared + t.Kind switch
        {
            TalismanKind.Warlord => 4 * t.TalismanLevel + WarlordFury(pm),
            TalismanKind.Hunter  => 2 * t.TalismanLevel,
            TalismanKind.Assassin => 2 * t.TalismanLevel,
            TalismanKind.Shapeshifter => InForm(pm) ? 3 * t.TalismanLevel + FormLoreBonus(pm, weapon) + DrakeBurn(pm) : 0,
            TalismanKind.Adventurer => 3 * t.TalismanLevel / 2,
            _                    => 0
        };

        // Bulwark riposte: the next melee hit after a parry deals +1% per talisman level (+10% at level 10).
        if (t.Kind == TalismanKind.Bulwark && _riposte.Remove(pm, out var until) && Core.Now < until)
        {
            bonus += RipostePercentPerLevel * t.TalismanLevel;
            defender.FixedEffect(0x37B9, 10, 8, 0x8A5, 0);
        }

        if (Acts(t, TalismanKind.Hunter) && t.ActiveSigil(SigilKind.MarkedPrey) is { } mark &&
            _marked.TryGetValue(defender, out var m) && m.Hunter == pm && Core.Now < m.Until)
        {
            bonus += 5 + 2 * mark.Level;
        }

        if (t.Kind == TalismanKind.Assassin && Ambush(pm))
        {
            bonus += 400; // the first strike from stealth: 500% damage
            defender.FixedParticles(0x37B9, 10, 20, 5012, 0x455, 0, EffectLayer.Waist);
            pm.SendMessage(0x455, "You strike from the shadows!");
        }

        if (Acts(t, TalismanKind.Assassin))
        {
            if (t.ActiveSigil(SigilKind.ExploitWeakness) is { } ew && defender.Hits < defender.HitsMax / 2)
            {
                bonus += 10 + 3 * ew.Level;
                CountPassiveUse(pm, t, ew);
            }

            if (t.ActiveSigil(SigilKind.VenomEdge) is { } ve && defender.Poisoned)
            {
                bonus += 5 + 3 * ve.Level;
                CountPassiveUse(pm, t, ve);
            }
        }

        return bonus;
    }

    /// <summary>After a weapon hit lands (BaseWeapon.OnHit): experience and on-hit sigils.</summary>
    public static void OnWeaponHit(Mobile attacker, Mobile defender, BaseWeapon weapon, int damage)
    {
        var t = GetActive(attacker);
        if (t == null || damage <= 0 || !IsHostileCreature(defender) || !MatchesStyle(t.Kind, weapon))
        {
            return;
        }

        var pm = (PlayerMobile)attacker;
        GiveExperience(pm, t, damage);
        DrakeBreath(pm, t, defender); // Drake Form: a cone of fire on the first hit after the cooldown

        int lvl;
        foreach (var kind in t.Kind == TalismanKind.Adventurer ? _adventurerHits : new[] { t.Kind })
        switch (kind)
        {
            case TalismanKind.Bulwark:
                if (pm.FindItemOnLayer(Layer.TwoHanded) is BaseShield && !IsBossLike(defender) &&
                    Proc(pm, t, SigilKind.ShieldSlam, 20, 30, out lvl))
                {
                    SetCooldown(pm, SigilKind.ShieldSlam, Math.Max(10, 30 - lvl));
                    defender.Paralyze(TimeSpan.FromSeconds(1 + 0.25 * lvl));
                    defender.FixedEffect(0x376A, 9, 16);
                    defender.PlaySound(0x204);
                    pm.SendMessage(0x8A5, "Shield Slam!");
                }

                break;

            case TalismanKind.Warlord:
                var flurry = t.ActiveSigil(SigilKind.Flurry);
                if (flurry != null && Proc(pm, t, SigilKind.Flurry, 15 + flurry.Level, Math.Max(6, 25 - flurry.Level), out lvl))
                {
                    var extra = Math.Max(1, damage * (50 + 3 * lvl) / 100);
                    Timer.StartTimer(TimeSpan.FromMilliseconds(300), () =>
                    {
                        if (IsHostileCreature(defender))
                        {
                            defender.Damage(extra, pm);
                            defender.PlaySound(0x23B);
                        }
                    });
                }

                if (Proc(pm, t, SigilKind.Rend, 25, 40, out lvl))
                {
                    SetCooldown(pm, SigilKind.Rend, Math.Max(10, 40 - 2 * lvl));
                    Bleed(pm, defender, 5, 2 + lvl);
                }

                if (Proc(pm, t, SigilKind.Cleave, 20, 20, out lvl))
                {
                    SetCooldown(pm, SigilKind.Cleave, Math.Max(5, 20 - lvl));
                    var splash = Math.Max(1, damage * (25 + 3 * lvl) / 100);
                    foreach (var m in pm.GetMobilesInRange(1))
                    {
                        if (m != defender && IsHostileCreature(m) && pm.CanBeHarmful(m, false))
                        {
                            pm.DoHarmful(m);
                            m.Damage(splash, pm);
                            m.FixedEffect(0x37B9, 10, 5);
                        }
                    }
                }

                var lust = t.ActiveSigil(SigilKind.Bloodlust);
                if (lust != null && Proc(pm, t, SigilKind.Bloodlust, 30, 4, out lvl))
                {
                    pm.Hits += Math.Max(1, damage * (5 + lvl) / 100);
                }

                break;

            case TalismanKind.Hunter:
                _shotBy[defender] = pm;
                // hero ability: 3% a talisman level to stun what you shoot for 3 seconds (not champions or bosses)
                if (t.Kind == TalismanKind.Hunter && !IsBossLike(defender) && Utility.Random(100) < 3 * t.TalismanLevel)
                {
                    defender.Paralyze(TimeSpan.FromSeconds(3));
                    defender.FixedEffect(0x376A, 9, 16, 0x59B, 0);
                }

                if (!IsBossLike(defender) && Proc(pm, t, SigilKind.Hamstring, 20, 35, out lvl))
                {
                    SetCooldown(pm, SigilKind.Hamstring, Math.Max(10, 35 - lvl));
                    defender.Paralyze(TimeSpan.FromSeconds(1 + 0.2 * lvl));
                    defender.FixedEffect(0x376A, 9, 16, 0x59B, 0);
                    pm.SendMessage(0x8A5, "Hamstring!");
                }

                if (t.ActiveSigil(SigilKind.MarkedPrey) != null &&
                    (!_marked.TryGetValue(defender, out var mark) || mark.Hunter != pm || Core.Now >= mark.Until) &&
                    Proc(pm, t, SigilKind.MarkedPrey, 100, 20, out _))
                {
                    _marked[defender] = (pm, Core.Now + TimeSpan.FromSeconds(10));
                    defender.FixedEffect(0x373A, 10, 15, 0x21, 0);
                }

                break;

            case TalismanKind.Assassin:
                if (Proc(pm, t, SigilKind.GuttingStrike, 20, 30, out lvl))
                {
                    SetCooldown(pm, SigilKind.GuttingStrike, Math.Max(8, 30 - lvl));
                    Bleed(pm, defender, 6, 3 + lvl);
                }

                break;
        }
    }

    private static void Bleed(Mobile from, Mobile target, int ticks, int damage)
    {
        target.SendMessage("You are bleeding!");
        target.PlaySound(0x133);
        Timer.StartTimer(TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(2), ticks, () =>
        {
            if (!IsHostileCreature(target))
            {
                return;
            }

            target.Damage(damage, from);
            new Blood().MoveToWorld(target.Location, target.Map);
        });
    }

    // ------------------------------------------------------------------ spells

    /// <summary>Spell damage modifier and spell sigils (SpellHelper.Damage).</summary>
    public static double ModifySpellDamage(Mobile caster, Mobile target, double damage)
    {
        if (caster == null || target == null)
        {
            return damage;
        }

        CheckPvp(caster, target);
        if (IsHostileCreature(target) && damage > 0)
        {
            damage *= 1 + SharedDamageBonus(caster, target) / 100.0;
        }

        var t = GetActive(caster);
        if (t is { Kind: TalismanKind.Shapeshifter } && InDrakeForm(caster) && IsHostileCreature(target) && damage > 0)
        {
            damage *= 1.25; // Drake Form: spells hit 25% harder
        }

        if (Acts(t, TalismanKind.Cleric) && IsHostileCreature(target) && damage > 0)
        {
            damage *= 1 + SmiteBonus((PlayerMobile)caster, t, target) / 100.0;
        }

        if (!Acts(t, TalismanKind.Archmage) || !IsHostileCreature(target) || damage <= 0)
        {
            return damage;
        }

        var pm = (PlayerMobile)caster;
        damage *= 1 + (t.Kind == TalismanKind.Adventurer ? 0.015 : 0.02) * t.TalismanLevel;

        var over = t.ActiveSigil(SigilKind.Overcharge);
        if (over != null && Proc(pm, t, SigilKind.Overcharge, 100, Math.Max(8, 35 - 1.5 * over.Level), out var lvl))
        {
            damage *= 1 + (5 + 3 * lvl) / 100.0;
            target.FixedParticles(0x3779, 10, 20, 5002, EffectLayer.Head);
        }

        var penalty = Math.Max(0.0, 1.0 - 0.02 * (pm.VirtualArmor + pm.VirtualArmorMod + pm.WornArmorRating)); // not Bear Form's 5x
        GiveExperience(pm, t, damage, penalty);

        if (Proc(pm, t, SigilKind.ArcLightning, 15, 40, out lvl))
        {
            SetCooldown(pm, SigilKind.ArcLightning, Math.Max(10, 40 - 2 * lvl));
            var arc = Math.Max(1, (int)(damage * (30 + 3 * lvl) / 100));
            var max = 1 + lvl / 3;
            var hit = 0;
            foreach (var m in target.GetMobilesInRange(3))
            {
                if (hit >= max)
                {
                    break;
                }

                if (m == target || !IsHostileCreature(m) || !pm.CanBeHarmful(m, false) || !target.InLOS(m))
                {
                    continue;
                }

                hit++;
                var victim = m;
                pm.DoHarmful(victim);
                Timer.StartTimer(TimeSpan.FromMilliseconds(400), () =>
                {
                    if (IsHostileCreature(victim))
                    {
                        Effects.SendBoltEffect(victim);
                        victim.Damage(arc, pm);
                    }
                });
            }
        }

        if (Proc(pm, t, SigilKind.Siphon, 25, 10, out lvl))
        {
            pm.Mana += Math.Max(1, (int)(damage * (10 + 2 * lvl) / 100));
            pm.FixedParticles(0x374A, 10, 15, 5013, 0x4F2, 0, EffectLayer.Waist);
        }

        return damage;
    }

    /// <summary>Fraction of mana cost saved (Spell.ScaleMana).</summary>
    public static double ManaCostReduction(Mobile caster)
    {
        var t = GetActive(caster);
        if (!Acts(t, TalismanKind.Archmage))
        {
            return 0;
        }

        var reduction = t.Kind == TalismanKind.Archmage ? 0.05 * t.TalismanLevel : 0; // -5% mana cost per level
        if (t.ActiveSigil(SigilKind.Clarity) is { } clarity && BuffActive(caster, SigilKind.Clarity))
        {
            reduction += (20 + 3 * clarity.Level) / 100.0;
        }

        return Math.Min(reduction, 0.6);
    }

    // ------------------------------------------------------------------ damage taken

    /// <summary>
    /// Bulwark: no single creature hit (weapon, breath, spell or special ability) can take more than a
    /// share of the wearer's max hits. The share falls 7% per talisman level: 93% at level 1, 30% at level 10.
    /// </summary>
    public static int CapIncomingHit(PlayerMobile pm, Mobile from, int damage)
    {
        if (damage <= 0 || from == null || from == pm)
        {
            return damage;
        }

        var t = GetActive(pm);
        if (t == null || t.Kind != TalismanKind.Bulwark || !IsHostileCreature(from))
        {
            return damage;
        }

        var cap = Math.Max(1, pm.HitsMax * (100 - 7 * t.TalismanLevel) / 100);
        if (damage > cap)
        {
            pm.FixedEffect(0x37C4, 10, 12, 0x8A5, 0);
            return cap;
        }

        return damage;
    }

    /// <summary>Fraction of incoming damage removed (PlayerMobile.Damage).</summary>
    public static double IncomingDamageReduction(PlayerMobile pm, Mobile from, int amount)
    {
        if (from == null || from == pm)
        {
            return 0;
        }

        CheckPvp(from, pm);
        var sanctuary = IsHostileCreature(from) && amount > 0 ? Timed(_sanctuary, pm) / 100.0 : 0;
        var t = GetActive(pm);
        if (t == null || !IsHostileCreature(from) || amount <= 0)
        {
            return Math.Min(sanctuary, 0.6);
        }

        var reduction = sanctuary + SpiritLink(pm, t, from, amount) + BearHide(pm, t);
        int lvl;

        if (t.Kind == TalismanKind.Bulwark)
        {
            reduction += 0.03 * t.TalismanLevel;
        }
        else if (t.Kind == TalismanKind.Warlord)
        {
            // Trade-off for its damage: +1% damage taken from creatures per level (+10% at level 10).
            reduction -= 0.01 * t.TalismanLevel;
        }
        else if (Acts(t, TalismanKind.Assassin) && Proc(pm, t, SigilKind.Evasion, 20, 8, out lvl))
        {
            reduction += (10 + 3 * lvl) / 100.0;
            pm.FixedEffect(0x37B9, 10, 5, 0x455, 0);
        }
        else if (Acts(t, TalismanKind.Archmage) && BuffActive(pm, SigilKind.ManaShield) && pm.Mana > 0)
        {
            var absorb = Math.Min(amount / 2, pm.Mana);
            if (absorb > 0)
            {
                pm.Mana -= absorb;
                reduction += (double)absorb / amount;
                pm.FixedParticles(0x375A, 1, 10, 0x480, 0, 0, EffectLayer.Waist);
            }
        }

        return Math.Min(reduction, 0.6);
    }

    /// <summary>After a player took damage (PlayerMobile.Damage): defensive sigils.</summary>
    public static void OnPlayerDamaged(PlayerMobile pm, Mobile from, int amount)
    {
        var t = GetActive(pm);
        Rally(pm, t);
        if (!Acts(t, TalismanKind.Bulwark) || !IsHostileCreature(from) || amount <= 0 || !pm.Alive)
        {
            return;
        }

        if (pm.InRange(from, 2) && Proc(pm, t, SigilKind.Thornhide, 25, 25, out var lvl))
        {
            SetCooldown(pm, SigilKind.Thornhide, Math.Max(5, 25 - lvl));
            from.Damage(Math.Max(1, amount * (10 + 4 * lvl) / 100), pm);
            from.FixedEffect(0x37B9, 10, 5, 0x3B2, 0);
        }

        if (pm.Hits < pm.HitsMax * 35 / 100 && t.ActiveSigil(SigilKind.SecondWind) is { } sw &&
            Proc(pm, t, SigilKind.SecondWind, 100, Math.Max(60, 180 - 8 * sw.Level), out lvl))
        {
            pm.Hits += pm.HitsMax * (5 + 2 * lvl) / 100;
            pm.FixedParticles(0x376A, 9, 32, 5005, EffectLayer.Waist);
            pm.PlaySound(0x1F2);
            pm.SendMessage(0x8A5, "Second Wind!");
        }

        if (pm.Poisoned && t.ActiveSigil(SigilKind.Antivenom) is { } av &&
            Proc(pm, t, SigilKind.Antivenom, 30, Math.Max(20, 90 - 4 * av.Level), out _))
        {
            pm.CurePoison(pm);
            pm.FixedParticles(0x373A, 10, 15, 5012, EffectLayer.Waist);
            pm.SendMessage(0x8A5, "Antivenom cleanses the poison.");
        }

        if (Proc(pm, t, SigilKind.Bloodleech, 20, 15, out lvl))
        {
            var healed = 0;
            foreach (var m in pm.GetMobilesInRange(2))
            {
                if (IsHostileCreature(m) && pm.CanBeHarmful(m, false))
                {
                    var drain = Utility.RandomMinMax(1, 2 * lvl);
                    pm.DoHarmful(m);
                    m.Damage(drain, pm);
                    healed += drain;
                }
            }

            if (healed > 0)
            {
                pm.Hits += healed;
                pm.FixedParticles(0x374A, 10, 15, 5013, 0x21, 0, EffectLayer.Waist);
            }
        }
    }

    // ------------------------------------------------------------------ active sigils

    private static readonly SigilKind[] _activeKinds =
    {
        SigilKind.Clarity, SigilKind.ManaShield, SigilKind.BattleCry, SigilKind.PiercingShot,
        SigilKind.ArrowStorm, SigilKind.SmokeVeil
    };

    /// <summary>The usable (active-type) sigils that are switched on, in talisman order.</summary>
    public static List<SigilState> UsableSigils(AscendantTalisman t)
    {
        var list = new List<SigilState>();
        foreach (var s in t.Sigils)
        {
            if (s.Active && s.Info.Active)
            {
                list.Add(s);
            }
        }

        return list;
    }

    /// <summary>[sigil N: uses the Nth switched-on usable sigil.</summary>
    public static void UseSigilSlot(PlayerMobile pm, int slot)
    {
        if (GetWorn(pm) is not { } t)
        {
            pm.SendMessage("You aren't wearing an Ascendant talisman.");
            return;
        }

        var usable = UsableSigils(t);
        if (slot < 1 || slot > usable.Count)
        {
            pm.SendMessage(usable.Count == 0
                ? "Your talisman has no usable sigils switched on."
                : $"Use [sigil 1 to [sigil {usable.Count}.");
            return;
        }

        UseSigil(pm, t, usable[slot - 1]);
    }

    public static void UseSigil(PlayerMobile pm, AscendantTalisman t, SigilState s)
    {
        if (Array.IndexOf(_activeKinds, s.Kind) < 0 && !IsClassActive(s.Kind) || !s.Active)
        {
            return;
        }

        if (!t.IsAttuned || !pm.Alive)
        {
            pm.SendMessage(0x22, "Your talisman isn't attuned yet.");
            return;
        }

        var left = CooldownLeft(pm, s.Kind);
        if (left > TimeSpan.Zero)
        {
            pm.SendMessage(0x22, $"{s.Info.Name} is ready in {left.TotalSeconds:0} seconds.");
            return;
        }

        var lvl = s.Level;
        double cooldown;
        switch (s.Kind)
        {
            case SigilKind.Clarity:
                SetBuff(pm, s.Kind, 15);
                cooldown = 120;
                pm.FixedParticles(0x375A, 10, 15, 5017, 0x4F2, 0, EffectLayer.Waist);
                pm.SendMessage(0x8A5, "Clarity: your spells cost less mana for 15 seconds.");
                break;
            case SigilKind.ManaShield:
                SetBuff(pm, s.Kind, 20);
                cooldown = 90;
                pm.FixedParticles(0x375A, 10, 15, 5017, 0x480, 0, EffectLayer.Waist);
                pm.SendMessage(0x8A5, "Mana Shield: your mana absorbs creature damage for 20 seconds.");
                break;
            case SigilKind.BattleCry:
                pm.Stam = pm.StamMax;
                pm.AddStatMod(new StatMod(StatType.Dex, "[ShardBattleCry]", 5 + 3 * lvl, TimeSpan.FromSeconds(20)));
                pm.PublicOverheadMessage(MessageType.Regular, 0x21, false, "*roars a battle cry*");
                pm.PlaySound(pm.Female ? 0x338 : 0x44A);
                cooldown = 90;
                break;
            case SigilKind.PiercingShot:
                if (!TryGetRangedTarget(pm, out var target))
                {
                    return;
                }

                PiercingShot(pm, target, 10 + 4 * lvl);
                cooldown = 20;
                break;
            case SigilKind.ArrowStorm:
                if (!TryGetRangedTarget(pm, out var center))
                {
                    return;
                }

                ArrowStorm(pm, center, 4 + 2 * lvl);
                cooldown = 60;
                break;
            case SigilKind.SmokeVeil:
                pm.FixedParticles(0x3728, 10, 15, 5042, EffectLayer.Head);
                pm.PlaySound(0x22F);
                pm.Hidden = true;
                pm.Combatant = null;
                pm.Warmode = false;
                cooldown = Math.Max(20, 60 - 2 * lvl);
                break;
            default:
                if (!UseClassSigil(pm, s, out cooldown))
                {
                    return;
                }

                break;
        }

        SetCooldown(pm, s.Kind, cooldown);
        t.AddSigilUse(pm, s);
    }

    private static bool TryGetRangedTarget(PlayerMobile pm, out Mobile target)
    {
        target = pm.Combatant as Mobile;
        if (pm.Weapon is not BaseRanged)
        {
            pm.SendMessage(0x22, "You need a bow or crossbow in hand.");
            return false;
        }

        if (target == null || !IsHostileCreature(target) || !pm.InRange(target, 12) || !pm.InLOS(target))
        {
            pm.SendMessage(0x22, "Attack a creature in sight first.");
            target = null;
            return false;
        }

        return true;
    }

    private static void PiercingShot(PlayerMobile pm, Mobile target, int damage)
    {
        pm.MovingEffect(target, 0xF42, 18, 1, false, false);
        pm.PlaySound(0x234);

        // Every creature within one tile of the line from the archer through the target, up to 10 tiles.
        var dx = target.X - pm.X;
        var dy = target.Y - pm.Y;
        var len = Math.Sqrt(dx * dx + dy * dy);
        if (len < 1)
        {
            return;
        }

        foreach (var m in pm.GetMobilesInRange(10))
        {
            if (!IsHostileCreature(m) || !pm.CanBeHarmful(m, false) || !pm.InLOS(m))
            {
                continue;
            }

            var px = m.X - pm.X;
            var py = m.Y - pm.Y;
            var along = (px * dx + py * dy) / len;
            var across = Math.Abs(px * dy - py * dx) / len;
            if (along > 0 && along <= 10 && across <= 1.0)
            {
                pm.DoHarmful(m);
                m.Damage(damage, pm);
                m.FixedEffect(0x37B9, 10, 5);
            }
        }
    }

    private static void ArrowStorm(PlayerMobile pm, Mobile center, int damage)
    {
        var map = center.Map;
        var loc = center.Location;
        pm.PlaySound(0x234);
        Timer.StartTimer(TimeSpan.Zero, TimeSpan.FromSeconds(1), 4, () =>
        {
            if (map == null || pm.Deleted)
            {
                return;
            }

            foreach (var m in map.GetMobilesInRange(loc, 2))
            {
                if (IsHostileCreature(m) && pm.CanBeHarmful(m, false))
                {
                    pm.DoHarmful(m);
                    m.Damage(damage, pm);
                    Effects.SendMovingEffect(
                        new Entity(Serial.Zero, new Point3D(m.X, m.Y, m.Z + 30), map), m, 0xF42, 18, 1, false, false
                    );
                }
            }
        });
    }

    // ------------------------------------------------------------------ deaths, drops and fusing

    private static int FaintChancePerThousand => ServerConfiguration.GetSetting("shard.talismans.faintSigilChancePerThousand", 15);
    private static int ParagonChancePerThousand => ServerConfiguration.GetSetting("shard.talismans.paragonSigilChancePerThousand", 60);
    private static int BrightChancePerThousand => ServerConfiguration.GetSetting("shard.talismans.bossBrightSigilChancePerThousand", 50);

    public static void OnCreatureDeath(BaseCreature bc, PlayerMobile top, List<DamageStore> rights)
    {
        if (!Enabled)
        {
            return;
        }

        TalismanShrine.CountTrialKill(bc, rights);

        if (top != null)
        {
            Salvage(top, bc); // Crafter
            KillVanish(top);  // Assassin
        }

        if (top != null && bc.Corpse is { Deleted: false } corpse)
        {
            var prefer = GetWorn(top)?.Kind;
            if (IsBossLike(bc) && bc.Fame >= 20000 && Utility.Random(1000) < BrightChancePerThousand)
            {
                corpse.DropItem(SigilStone.CreateRandom(SigilQuality.Bright, prefer));
            }
            else if (bc.IsParagon && Utility.Random(1000) < ParagonChancePerThousand ||
                     bc.Fame >= 10000 && Utility.Random(1000) < FaintChancePerThousand)
            {
                corpse.DropItem(SigilStone.CreateRandom(SigilQuality.Faint, prefer));
            }
        }

        if (_shotBy.Remove(bc, out var hunter))
        {
            Scavenge(hunter, bc);
        }

        _marked.Remove(bc);
    }

    private static void Scavenge(PlayerMobile pm, BaseCreature bc)
    {
        var t = GetActive(pm);
        var s = t?.ActiveSigil(SigilKind.Scavenger);
        if (s == null || pm.Map != bc.Map || !pm.InRange(bc, 15))
        {
            return;
        }

        var range = s.Level + 1;
        var found = 0;
        var items = new List<Item>();
        foreach (var item in bc.Map.GetItemsInRange(bc.Location, range))
        {
            if (item is Arrow or Bolt && item.Movable)
            {
                items.Add(item);
            }
        }

        if (bc.Corpse != null)
        {
            foreach (var item in bc.Corpse.Items)
            {
                if (item is Arrow or Bolt)
                {
                    items.Add(item);
                }
            }
        }

        foreach (var item in items)
        {
            found += item.Amount;
            pm.AddToBackpack(item);
        }

        if (found > 0)
        {
            pm.SendMessage(0x59B, $"Scavenger: {found} ammunition recovered.");
            t.AddSigilUse(pm, s);
        }
    }

    /// <summary>[fusesigils: six identical sigils of one quality become one of the next quality.</summary>
    public static void FuseSigils(Mobile from)
    {
        var groups = new Dictionary<(SigilKind, SigilQuality), List<SigilStone>>();
        var stones = new List<SigilStone>();
        if (from.Backpack != null)
        {
            foreach (var stone in from.Backpack.FindItemsByType<SigilStone>())
            {
                stones.Add(stone);
            }
        }

        foreach (var item in stones)
        {
            if (item.Quality == SigilQuality.Radiant)
            {
                continue;
            }

            var key = (item.Sigil, item.Quality);
            if (!groups.TryGetValue(key, out var list))
            {
                groups[key] = list = new List<SigilStone>();
            }

            list.Add(item);
        }

        var made = 0;
        foreach (var ((kind, quality), list) in groups)
        {
            while (list.Count >= 6)
            {
                for (var i = 0; i < 6; i++)
                {
                    list[0].Delete();
                    list.RemoveAt(0);
                }

                from.AddToBackpack(new SigilStone(kind, quality + 1));
                made++;
            }
        }

        if (made == 0)
        {
            from.SendMessage("You need six identical sigils of the same quality (faint or bright) in your backpack.");
        }
        else
        {
            from.SendMessage(0x8A5, $"You fuse your sigils into {made} stronger sigil{(made == 1 ? "" : "s")}.");
            from.PlaySound(0x1F5);
        }
    }
}
