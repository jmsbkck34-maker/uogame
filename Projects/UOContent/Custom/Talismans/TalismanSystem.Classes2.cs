using System;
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

        return 0.03 * t.TalismanLevel;
    }

    private static int SummonHitsBonus(BaseCreature bc, int baseHits) =>
        IsSummonerSummon(bc, out _, out var t) ? baseHits * 3 * t.TalismanLevel / 100 : 0;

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

    // ------------------------------------------------------------------ Crafter

    /// <summary>Extra exceptional chance (CraftItem).</summary>
    public static double CraftExceptionalBonus(Mobile from) =>
        GetActive(from) is { Kind: TalismanKind.Crafter } t ? 0.02 * t.TalismanLevel : 0;

    /// <summary>After an item is crafted (CraftItem.CompleteCraft): experience and Masterwork.</summary>
    public static void OnCrafted(Mobile from, Item item, int quality)
    {
        if (from is not PlayerMobile pm || GetActive(pm) is not { Kind: TalismanKind.Crafter } t || item == null)
        {
            return;
        }

        GiveExperience(pm, t, quality >= 2 ? 120 : 60);

        if (quality < 2 || t.ActiveSigil(SigilKind.Masterwork) is not { } mw || Utility.Random(100) >= 10 + 2 * mw.Level)
        {
            return;
        }

        var tier = 1 + mw.Level / 5; // 1 at levels 1-4, 4 at level 15
        switch (item)
        {
            case BaseWeapon w:
                w.DamageLevel = (WeaponDamageLevel)Math.Min(4, tier); // Ruin .. Power
                w.Identified = true;
                break;
            case BaseArmor a:
                a.ProtectionLevel = (ArmorProtectionLevel)Math.Min(4, tier); // Defense .. Fortification
                a.Identified = true;
                break;
            default:
                return;
        }

        t.AddSigilUse(pm, mw);
        pm.SendMessage(0x973, "Masterwork! Your craft comes out touched with magic.");
        pm.PlaySound(0x1F5);
    }

    /// <summary>Harvested resources (HarvestSystem): experience, Bountiful Harvest and Gem Sense.</summary>
    public static int ApplyHarvest(Mobile from, int amount)
    {
        if (from is not PlayerMobile pm || GetActive(pm) is not { Kind: TalismanKind.Crafter } t)
        {
            return amount;
        }

        GiveExperience(pm, t, 30);

        if (t.ActiveSigil(SigilKind.GemSense) is { } gs && Proc(pm, t, SigilKind.GemSense, 4 + gs.Level / 2, 2, out _))
        {
            pm.AddToBackpack(Loot.RandomGem());
            pm.SendMessage(0x973, "You spot a gem among the rubble.");
        }

        if (t.ActiveSigil(SigilKind.BountifulHarvest) is { } bh && Proc(pm, t, SigilKind.BountifulHarvest, 15 + bh.Level, 1, out _))
        {
            pm.SendMessage(0x973, "A bountiful harvest!");
            return amount * 2;
        }

        return amount;
    }

    /// <summary>Salvage: a Crafter's kills can leave ingots or leather (TalismanSystem.OnCreatureDeath).</summary>
    private static void Salvage(PlayerMobile top, BaseCreature bc)
    {
        if (GetActive(top) is not { Kind: TalismanKind.Crafter } t || bc.Corpse is not { Deleted: false } corpse ||
            t.ActiveSigil(SigilKind.Salvage) is not { } s || !Proc(top, t, SigilKind.Salvage, 15 + 2 * s.Level, 0, out var lvl))
        {
            return;
        }

        var amount = Utility.RandomMinMax(2, 4) + lvl / 3;
        corpse.DropItem(Utility.RandomBool() ? new IronIngot(amount) : new Leather(amount));
    }

    // ------------------------------------------------------------------ Shapeshifter

    private static readonly Dictionary<Mobile, SigilKind> _forms = new();

    public static bool InForm(Mobile m) => _forms.ContainsKey(m);

    /// <summary>The body for a form: the shard's own model once its art exists (1010-1012), else the classic creature.</summary>
    private static int FormBody(SigilKind form)
    {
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
        pm.BodyMod = FormBody(form);
        pm.HueMod = 0;

        var bonus = 10 + lvl;
        switch (form)
        {
            case SigilKind.WolfForm:
                pm.AddStatMod(new StatMod(StatType.Dex, "[ShardFormDex]", bonus, TimeSpan.Zero));
                break;
            case SigilKind.BearForm:
                pm.AddStatMod(new StatMod(StatType.Str, "[ShardFormStr]", bonus, TimeSpan.Zero));
                break;
            default:
                pm.AddStatMod(new StatMod(StatType.Str, "[ShardFormStr]", bonus / 2, TimeSpan.Zero));
                pm.AddStatMod(new StatMod(StatType.Int, "[ShardFormInt]", bonus / 2, TimeSpan.Zero));
                break;
        }

        pm.FixedParticles(0x3728, 10, 15, 5042, 0x48F, 0, EffectLayer.Waist);
        pm.PlaySound(form == SigilKind.BearForm ? 0x5D : form == SigilKind.WolfForm ? 0xE6 : 0x16A);
    }

    public static void LeaveForm(PlayerMobile pm, bool effects = true)
    {
        if (!_forms.Remove(pm))
        {
            return;
        }

        pm.BodyMod = 0;
        pm.HueMod = -1;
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
        SigilKind.WolfForm, SigilKind.BearForm, SigilKind.DrakeForm, SigilKind.PackHowl
    };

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
            case SigilKind.PackHowl:
            {
                var called = 0;
                for (var i = 0; i < 2; i++)
                {
                    var wolf = new GreyWolf { Name = "a howling wolf" };
                    wolf.SetHits(50 + 6 * lvl);
                    wolf.SetDamage(6 + lvl, 10 + lvl);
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
