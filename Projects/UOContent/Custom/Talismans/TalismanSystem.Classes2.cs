using System;
using System.Buffers;
using System.Collections.Generic;
using ModernUO.CodeGeneratedEvents;
using Server.Custom.Creatures;
using Server.Items;
using Server.Mobiles;
using Server.Network;

namespace Server.Custom.Talismans;

/// <summary>
/// Shard custom: the Summoner, Crafter and Shapeshifter classes.
/// Hooks: CraftItem (CraftExceptionalBonus, OnCrafted), HarvestSystem (ApplyHarvest), the creature
/// melee and pet hit point hooks from the first class batch, IncomingDamageReduction (Spirit Link),
/// WeaponDamageBonus (beast forms) and OnCreatureDeath (Salvage).
/// </summary>
public static partial class TalismanSystem
{
    // ------------------------------------------------------------------ Summoner

    private static bool IsSummonerSummon(BaseCreature bc, out PlayerMobile master, out AscendantTalisman t)
    {
        master = bc.Summoned ? bc.SummonMaster as PlayerMobile : null;
        t = master != null ? GetActive(master) : null;
        return t is { Kind: TalismanKind.Summoner };
    }

    /// <summary>Damage bonus and experience for a Summoner's summons (called from ScaleCreatureMeleeDamage).</summary>
    private static double SummonDamageBonus(BaseCreature bc, int damage)
    {
        if (!IsSummonerSummon(bc, out var master, out var t))
        {
            return 0;
        }

        GiveExperience(master, t, damage);
        if (t.ActiveSigil(SigilKind.SoulSiphon) is { } siphon && Ready(master, SigilKind.SoulSiphon))
        {
            SetCooldown(master, SigilKind.SoulSiphon, 3);
            master.Mana += 2 + siphon.Level / 3;
            t.AddSigilUse(master, siphon);
        }

        return 0.03 * t.TalismanLevel + SpiritSpeakPower(master);
    }

    private static int SummonHitsBonus(BaseCreature bc, int baseHits) =>
        IsSummonerSummon(bc, out var master, out var t)
            ? baseHits * 5 * t.TalismanLevel / 100 + (int)(baseHits * SpiritSpeakPower(master))
            : 0;

    /// <summary>Summoner: Spirit Speak strengthens summons, 0.5% per point (+50% damage and hit points at GM).</summary>
    private static double SpiritSpeakPower(Mobile master) => master.Skills[SkillName.SpiritSpeak].Value / 200.0;

    /// <summary>Summoner: Spirit Speak keeps summons longer, 0.5% per point (+50% at GM). From BaseCreature.Summon.</summary>
    public static TimeSpan SummonDuration(Mobile caster, TimeSpan duration) =>
        caster is PlayerMobile pm && GetActive(pm) is { Kind: TalismanKind.Summoner }
            ? TimeSpan.FromSeconds(duration.TotalSeconds * (1 + SpiritSpeakPower(pm)))
            : duration;

    /// <summary>Spirit Link: a nearby summon takes part of the creature damage meant for the Summoner.</summary>
    private static double SpiritLink(PlayerMobile pm, AscendantTalisman t, Mobile from, int amount)
    {
        if (t.Kind != TalismanKind.Summoner || t.ActiveSigil(SigilKind.SpiritLink) is not { } link)
        {
            return 0;
        }

        foreach (var m in pm.GetMobilesInRange(8))
        {
            if (m is BaseCreature { Alive: true, Summoned: true } bc && bc.SummonMaster == pm)
            {
                var share = (10 + 2 * link.Level) / 100.0;
                bc.Damage(Math.Max(1, (int)(amount * share)), from);
                CountPassiveUse(pm, t, link);
                return share;
            }
        }

        return 0;
    }

    // ------------------------------------------------------------------ crafting (now a profession, not a class)

    /// <summary>Extra exceptional chance (CraftItem): the crafting profession.</summary>
    public static double CraftExceptionalBonus(Mobile from) => Classes.CraftingProfession.ExceptionalBonus(from);

    /// <summary>After an item is crafted (CraftItem.CompleteCraft): the crafting profession.</summary>
    public static void OnCrafted(Mobile from, Item item, int quality) => Classes.CraftingProfession.OnCrafted(from, item, quality);

    /// <summary>Harvested resources (HarvestSystem): the crafting profession.</summary>
    public static int ApplyHarvest(Mobile from, int amount) => Classes.CraftingProfession.ApplyHarvest(from, amount);

    /// <summary>Salvage (TalismanSystem.OnCreatureDeath): the crafting profession.</summary>
    private static void Salvage(PlayerMobile top, BaseCreature bc) => Classes.CraftingProfession.OnCreatureDeath(bc, top);

    // ------------------------------------------------------------------ Shapeshifter

    private static readonly Dictionary<Mobile, SigilKind> _forms = new();

    public static bool InForm(Mobile m) => _forms.ContainsKey(m);

    public static bool InBearForm(Mobile m) => _forms.TryGetValue(m, out var f) && f == SigilKind.BearForm;

    private static readonly Dictionary<Mobile, DateTime> _breath = new();

    public static bool InDrakeForm(Mobile m) => _forms.TryGetValue(m, out var f) && f == SigilKind.DrakeForm;

    /// <summary>Drake Form, burning strikes: +10% melee damage plus 1% per 10 Intelligence.</summary>
    private static int DrakeBurn(PlayerMobile pm) => InDrakeForm(pm) ? 10 + pm.Int / 10 : 0;

    /// <summary>
    /// Drake Form, fire breath: the first melee hit after the cooldown breathes a cone of fire at every hostile creature
    /// up to 4 tiles in front: 10 + 2 per sigil level + Intelligence / 10 damage. Cooldown 15 s minus half the sigil
    /// level (at least 8 s).
    /// </summary>
    private static void DrakeBreath(PlayerMobile pm, AscendantTalisman t, Mobile defender)
    {
        if (t.Kind != TalismanKind.Shapeshifter || !InDrakeForm(pm) || t.FindSigil(SigilKind.DrakeForm) is not { } drake ||
            _breath.TryGetValue(pm, out var next) && Core.Now < next)
        {
            return;
        }

        // its own timer: the sigil's cooldown is for changing shape
        _breath[pm] = Core.Now + TimeSpan.FromSeconds(Math.Max(8, 15 - drake.Level / 2.0));
        var facing = pm.GetDirectionTo(defender) & Direction.Mask;
        var dmg = 10 + 2 * drake.Level + pm.Int / 10;
        pm.PublicOverheadMessage(MessageType.Regular, 0x21, false, "*breathes fire*");
        pm.PlaySound(0x227);
        foreach (var m in pm.GetMobilesInRange(4))
        {
            if (m == pm || !IsHostileCreature(m) || !pm.CanBeHarmful(m, false) || !pm.InLOS(m))
            {
                continue;
            }

            var d = pm.GetDirectionTo(m) & Direction.Mask;
            var turn = Math.Abs((int)d - (int)facing);
            if (turn > 1 && turn < 7)
            {
                continue; // only the cone in front (facing and the two directions beside it)
            }

            pm.DoHarmful(m);
            Effects.SendMovingParticles(pm, m, 0x36D4, 7, 0, false, true, 0x21, 0, 9502, 4019, 0x160, EffectLayer.Waist, 0);
            m.Damage(dmg, pm);
        }

        t.AddSigilUse(pm, drake);
    }

    /// <summary>Bear Form: 5x armour (worn armour absorbs 400% more). From BaseWeapon.AbsorbDamage.</summary>
    public static double FormArmourMultiplier(Mobile m) => InBearForm(m) ? 5.0 : 1.0;

    /// <summary>Wolf Form: 30% faster weapon swings. From BaseWeapon.GetDelay.</summary>
    public static double FormSwingSpeed(Mobile m) =>
        _forms.TryGetValue(m, out var f) && f == SigilKind.WolfForm ? 1.3 : 1.0;

    /// <summary>Bear Form shrugs off creature damage: 10% + 1% per sigil level (25% at 15).</summary>
    private static double BearHide(PlayerMobile pm, AscendantTalisman t) =>
        InBearForm(pm) && t.FindSigil(SigilKind.BearForm) is { } bear ? (10 + bear.Level) / 100.0 : 0;

    /// <summary>The body for a form: the shard's own model once its art exists (1010-1012), else the classic creature.</summary>
    private static int FormBody(SigilKind form)
    {
        // The forms at 125% (1852-1854), then the shard's models at normal size (1010-1012).
        var big = form switch { SigilKind.WolfForm => 1852, SigilKind.BearForm => 1853, _ => 1854 };
        if (new Body(big).Type != BodyType.Empty)
        {
            return big;
        }

        var custom = form switch { SigilKind.WolfForm => 1010, SigilKind.BearForm => 1011, _ => 1012 };
        if (new Body(custom).Type != BodyType.Empty)
        {
            return custom;
        }

        return form switch { SigilKind.WolfForm => 25, SigilKind.BearForm => 212, _ => 60 }; // grey wolf, grizzly, drake
    }

    private static readonly SigilKind[] _formKinds = { SigilKind.WolfForm, SigilKind.BearForm, SigilKind.DrakeForm };

    private static bool IsFormBody(int body)
    {
        if (body is >= 1852 and <= 1854 or >= 1010 and <= 1012)
        {
            return true;
        }

        foreach (var k in _formKinds)
        {
            if (body == FormBody(k))
            {
                return true;
            }
        }

        return false;
    }

    private static void EnterForm(PlayerMobile pm, SigilKind form, int lvl)
    {
        LeaveForm(pm, false);
        _forms[pm] = form;
        pm.Delta(MobileDelta.Armor); // Bear Form's armour shows in the status window
        pm.BodyMod = FormBody(form);
        pm.HueMod = 0;

        var bonus = 10 + lvl;
        switch (form)
        {
            case SigilKind.WolfForm:
                pm.AddStatMod(new StatMod(StatType.Dex, "[ShardFormDex]", bonus, TimeSpan.Zero));
                break;
            case SigilKind.BearForm:
                pm.AddStatMod(new StatMod(StatType.Str, "[ShardFormStr]", bonus + 5, TimeSpan.Zero)); // the tank form
                break;
            default:
                pm.AddStatMod(new StatMod(StatType.Str, "[ShardFormStr]", bonus / 2, TimeSpan.Zero));
                pm.AddStatMod(new StatMod(StatType.Int, "[ShardFormInt]", bonus / 2, TimeSpan.Zero));
                break;
        }

        SendStepSpeed(pm, 75); // can't ride as a beast: forms move half way to mounted speed (steps take 75% as long)
        pm.FixedParticles(0x3728, 10, 15, 5042, 0x48F, 0, EffectLayer.Waist);
        pm.PlaySound(form == SigilKind.BearForm ? 0x5D : form == SigilKind.WolfForm ? 0xE6 : 0x16A);
    }

    public static void LeaveForm(PlayerMobile pm, bool effects = true)
    {
        if (!_forms.Remove(pm))
        {
            return;
        }

        pm.Delta(MobileDelta.Armor);
        pm.BodyMod = 0;
        pm.HueMod = -1;
        SendStepSpeed(pm, 100);
        pm.RemoveStatMod("[ShardFormDex]");
        pm.RemoveStatMod("[ShardFormStr]");
        pm.RemoveStatMod("[ShardFormInt]");
        if (effects)
        {
            pm.FixedParticles(0x3728, 10, 15, 5042, EffectLayer.Waist);
            pm.SendMessage(0x48F, "You return to your own shape.");
        }
    }

    /// <summary>On login: a form from before a restart isn't kept.</summary>
    [OnEvent(nameof(PlayerMobile.PlayerLoginEvent))]
    public static void ClearStaleForm(PlayerMobile pm)
    {
        if (!_forms.ContainsKey(pm) && pm.BodyMod != 0 && IsFormBody(pm.BodyMod))
        {
            pm.BodyMod = 0;
            pm.HueMod = -1;
        }

        pm.RemoveStatMod("[ShardFormDex]");
        pm.RemoveStatMod("[ShardFormStr]");
        pm.RemoveStatMod("[ShardFormInt]");
    }

    /// <summary>Every few seconds: forms end when the talisman stops working; Feral Regeneration heals.</summary>
    private static void FormTick(PlayerMobile pm)
    {
        if (!_forms.ContainsKey(pm))
        {
            return;
        }

        var t = GetActive(pm);
        if (!pm.Alive || t is not { Kind: TalismanKind.Shapeshifter })
        {
            LeaveForm(pm);
            return;
        }

        if (t.ActiveSigil(SigilKind.FeralRegeneration) is { } regen && pm.Hits < pm.HitsMax)
        {
            pm.Heal(2 + regen.Level / 3, pm, false);
            CountPassiveUse(pm, t, regen);
        }
    }

    // ------------------------------------------------------------------ usable sigils

    private static readonly SigilKind[] _classActiveKinds2 =
    {
        SigilKind.SoulLantern, SigilKind.GraveCall, SigilKind.TinkersInsight,
        SigilKind.WolfForm, SigilKind.BearForm, SigilKind.DrakeForm, SigilKind.PackHowl, SigilKind.SavageCharge
    };

    /// <summary>
    /// Tells our client how long this mobile's steps take, as a percent of normal on-foot steps (0xBF sub 0x5EB5:
    /// serial, percent as a ushort), so it walks and animates at the speed the server allows. Sent to everyone nearby.
    /// </summary>
    private static void SendStepSpeed(PlayerMobile pm, int percent)
    {
        if (pm.Map == null || pm.Map == Map.Internal)
        {
            return;
        }

        var w = new SpanWriter(stackalloc byte[11]);
        w.Write((byte)0xBF);
        w.Write((ushort)11);
        w.Write((ushort)0x5EB5);
        w.Write(pm.Serial);
        w.Write((ushort)percent);
        var packet = w.Span;

        foreach (var ns in pm.Map.GetClientsInRange(pm.Location))
        {
            if (!ns.CannotSendPackets())
            {
                ns.Send(packet);
            }
        }
    }

    /// <summary>Shapeshifters start with Bear Form: given with the talisman, and to any Shapeshifter talisman without it.</summary>
    public static void GiveBearForm(AscendantTalisman t)
    {
        if (t is { Kind: TalismanKind.Shapeshifter } && t.FindSigil(SigilKind.BearForm) == null)
        {
            t.ApplySigil(SigilKind.BearForm, SigilQuality.Faint);
        }
    }

    private static bool IsClassActive2(SigilKind k) => Array.IndexOf(_classActiveKinds2, k) >= 0;

    private static bool UseClassSigil2(PlayerMobile pm, SigilState s, out double cooldown)
    {
        var lvl = s.Level;
        cooldown = 0;
        switch (s.Kind)
        {
            case SigilKind.SoulLantern:
            {
                var wisp = new GloomWisp { Name = "a soul lantern wisp" };
                wisp.SetHits(80 + 10 * lvl);
                wisp.SetDamage(8 + lvl, 14 + lvl);
                if (!BaseCreature.Summon(wisp, true, pm, pm.Location, 0x217, TimeSpan.FromSeconds(90 + 6 * lvl)))
                {
                    return false;
                }

                cooldown = 120;
                return true;
            }
            case SigilKind.GraveCall:
            {
                BaseCreature dead = lvl < 5 ? new Skeleton() : lvl < 10 ? new BoneKnight() : new SkeletalKnight();
                if (!BaseCreature.Summon(dead, true, pm, pm.Location, 0x1FB, TimeSpan.FromSeconds(90)))
                {
                    return false;
                }

                pm.PublicOverheadMessage(MessageType.Regular, 0x497, false, "*calls the dead from the ground*");
                cooldown = 90;
                return true;
            }
            case SigilKind.TinkersInsight:
            {
                var repaired = 0;
                foreach (var item in pm.Items)
                {
                    if (item is IDurability d && d.HitPoints < d.MaxHitPoints)
                    {
                        d.HitPoints = d.MaxHitPoints;
                        repaired++;
                    }
                }

                pm.SendMessage(0x973, repaired > 0 ? $"You repair {repaired} item(s) to full." : "Everything you wear is in perfect shape.");
                pm.PlaySound(0x2A);
                cooldown = repaired > 0 ? Math.Max(120, 300 - 10 * lvl) : 0;
                return repaired > 0;
            }
            case SigilKind.WolfForm or SigilKind.BearForm or SigilKind.DrakeForm:
                if (_forms.TryGetValue(pm, out var current) && current == s.Kind)
                {
                    LeaveForm(pm);
                }
                else
                {
                    if (pm.Mounted)
                    {
                        pm.SendMessage(0x22, "Dismount first.");
                        return false;
                    }

                    EnterForm(pm, s.Kind, lvl);
                }

                cooldown = 5;
                return true;
            case SigilKind.SavageCharge:
            {
                if (!InForm(pm))
                {
                    pm.SendMessage(0x22, "Take a beast form first.");
                    return false;
                }

                if (pm.Combatant is not Mobile target || target.Deleted || !target.Alive || target.Map != pm.Map ||
                    !pm.InRange(target, 8) || !pm.InLOS(target) || !pm.CanBeHarmful(target))
                {
                    pm.SendMessage(0x22, "Pick a target within 8 tiles first.");
                    return false;
                }

                // land on the free tile next to the target that's closest to you
                Point3D landing = pm.Location;
                var best = int.MaxValue;
                for (var dx = -1; dx <= 1; dx++)
                {
                    for (var dy = -1; dy <= 1; dy++)
                    {
                        if (dx == 0 && dy == 0)
                        {
                            continue;
                        }

                        var p = new Point3D(target.X + dx, target.Y + dy, target.Z);
                        if (!pm.Map.CanSpawnMobile(p))
                        {
                            p.Z = pm.Map.GetAverageZ(p.X, p.Y);
                            if (!pm.Map.CanSpawnMobile(p))
                            {
                                continue;
                            }
                        }

                        var d = (int)pm.GetDistanceToSqrt(p);
                        if (d < best)
                        {
                            best = d;
                            landing = p;
                        }
                    }
                }

                if (best == int.MaxValue)
                {
                    pm.SendMessage(0x22, "There's no room to land next to it.");
                    return false;
                }

                Effects.SendMovingEffect(pm, target, 0x3728, 10, 0, false, false, 0x48F, 0);
                pm.MoveToWorld(landing, pm.Map);
                pm.Direction = pm.GetDirectionTo(target);
                pm.DoHarmful(target);
                target.Damage(10 + 3 * lvl, pm);
                if (!IsBossLike(target))
                {
                    target.Paralyze(TimeSpan.FromSeconds(1 + 0.2 * lvl));
                }

                target.FixedEffect(0x37B9, 10, 8, 0x48F, 0);
                pm.PlaySound(0x5D);
                pm.PublicOverheadMessage(MessageType.Regular, 0x48F, false, "*charges*");
                cooldown = Math.Max(12, 30 - lvl);
                return true;
            }
            case SigilKind.PackHowl:
            {
                var called = 0;
                for (var i = 0; i < 2; i++)
                {
                    var wolf = new GreyWolf { Name = "a howling wolf" };
                    wolf.SetHits(50 + 6 * lvl);
                    wolf.SetDamage(6 + lvl, 10 + lvl);
                    Pets.Companions.MatchCompanion(pm, wolf); // as strong as your companion, when one is out
                    if (BaseCreature.Summon(wolf, true, pm, pm.Location, 0xE6, TimeSpan.FromSeconds(60 + 5 * lvl)))
                    {
                        called++;
                    }
                }

                pm.PublicOverheadMessage(MessageType.Regular, 0x48F, false, "*howls*");
                cooldown = called > 0 ? 120 : 0;
                return called > 0;
            }
            default:
                return false;
        }
    }
}
