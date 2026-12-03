using System;
using System.Collections.Generic;
using ModernUO.CodeGeneratedEvents;
using Server.Engines.Craft;
using Server.Engines.Harvest;
using Server.Gumps;
using Server.Items;
using Server.Mobiles;

namespace Server.Custom.Assist;

[Flags]
public enum AssistToggle
{
    None = 0,
    Bandage = 0x01,
    Potions = 0x02,
    Loot = 0x04,
    Gather = 0x08,
    Craft = 0x10,
    Train = 0x20,
    Attack = 0x40
}

[Flags]
public enum LootKind
{
    None = 0,
    Gold = 0x01,
    Gems = 0x02,
    Reagents = 0x04,
    Magic = 0x08
}

/// <summary>One player's assist settings (saved).</summary>
public class AssistSettings
{
    public AssistToggle On;
    public int BandageAt = 85;       // bandage when hit points fall below this percent
    public bool BandagePets = true;
    public int HealPotionAt = 50;    // drink a heal potion below this percent
    public LootKind Loot = LootKind.Gold | LootKind.Gems | LootKind.Reagents;
    public SkillName TrainSkill = SkillName.Hiding;
    public bool OpenAtLogin;
    public bool BandageTimer = true;
    public int LastTab;
    public readonly List<Item>[] Outfits = { new(), new() };

    // not saved
    public readonly List<Item> Disarmed = new();
    public BaseWeapon OtherWeapon;
    public IMount LastMount;
    public long NextBandageTry, NextPotion, NextLoot, NextNoBandageWarning, NextAttack;
    public readonly HashSet<Serial> Looted = new();
}

/// <summary>
/// Shard custom: the built-in assistant (replaces Razor Enhanced scripts). [assist opens a bar of on/off
/// buttons: auto-bandage, auto-potions, auto-loot, auto-gather, auto-craft and skill training, plus one-click
/// actions (bandage now, pet orders, two outfits). [bandage is the smart bandage: you first when hurt,
/// poisoned or bleeding, otherwise your most hurt pet in reach.
/// Everything runs on the server, so it works with any client and needs no scripts.
/// </summary>
public class AssistSystem : GenericPersistence
{
    public static readonly int[] BandageSteps = { 50, 70, 85, 95, 100 };
    public static readonly int[] PotionSteps = { 30, 50, 70 };

    // Skills you can train by just using them, no target needed.
    public static readonly SkillName[] TrainableSkills =
    {
        SkillName.Hiding, SkillName.Stealth, SkillName.Meditation, SkillName.SpiritSpeak, SkillName.Magery,
        SkillName.Anatomy, SkillName.EvalInt, SkillName.ArmsLore, SkillName.ItemID, SkillName.TasteID,
        SkillName.DetectHidden, SkillName.Peacemaking, SkillName.AnimalLore, SkillName.Poisoning
    };

    // Hotkey names for the on/off switches: "[a autobandage" and so on.
    public static readonly Dictionary<string, AssistToggle> ToggleKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        ["autobandage"] = AssistToggle.Bandage,
        ["autopotions"] = AssistToggle.Potions,
        ["autoloot"] = AssistToggle.Loot,
        ["autogather"] = AssistToggle.Gather,
        ["autocraft"] = AssistToggle.Craft,
        ["train"] = AssistToggle.Train,
        ["autoattack"] = AssistToggle.Attack
    };

    public static bool ToggleByKey(PlayerMobile pm, string key)
    {
        if (!ToggleKeys.TryGetValue(key, out var t))
        {
            return false;
        }

        Toggle(pm, t);
        return true;
    }

    private static readonly Type[] _gemTypes =
    {
        typeof(Amber), typeof(Amethyst), typeof(Citrine), typeof(Diamond), typeof(Emerald), typeof(Ruby),
        typeof(Sapphire), typeof(StarSapphire), typeof(Tourmaline)
    };

    private static readonly Dictionary<PlayerMobile, AssistSettings> _settings = new();
    private static AssistSystem _persistence;
    private static Timer _timer;

    public AssistSystem() : base("ShardAssist", 10)
    {
    }

    public static bool Enabled => ServerConfiguration.GetSetting("shard.assist.enabled", true);

    public static void Configure()
    {
        _persistence = new AssistSystem();

        CommandSystem.Register("Assist", AccessLevel.Player, e =>
        {
            if (e.Mobile is PlayerMobile pm)
            {
                OpenBar(pm);
            }
        });

        CommandSystem.Register("Bandage", AccessLevel.Player, e =>
        {
            if (e.Mobile is PlayerMobile pm)
            {
                BandageNow(pm, false);
            }
        });
    }

    public static void Initialize()
    {
        _timer = Timer.DelayCall(TimeSpan.FromSeconds(1), TimeSpan.FromMilliseconds(500), Tick);
    }

    public static AssistSettings Get(PlayerMobile pm)
    {
        if (!_settings.TryGetValue(pm, out var s))
        {
            _settings[pm] = s = new AssistSettings();
        }

        return s;
    }

    public static bool IsOn(PlayerMobile pm, AssistToggle t) =>
        Enabled && _settings.TryGetValue(pm, out var s) && (s.On & t) != 0;

    public static void OpenBar(PlayerMobile pm)
    {
        if (!Enabled)
        {
            pm.SendMessage("The assistant is turned off on this shard.");
            return;
        }

        Get(pm).OpenAtLogin = true;
        pm.SendGump(new AssistBarGump(pm));
    }

    [OnEvent(nameof(PlayerMobile.PlayerLoginEvent))]
    public static void OnLogin(PlayerMobile pm)
    {
        if (Enabled && _settings.TryGetValue(pm, out var s) && s.OpenAtLogin)
        {
            Timer.StartTimer(TimeSpan.FromSeconds(2), () =>
            {
                if (pm.NetState != null)
                {
                    pm.SendGump(new AssistBarGump(pm));
                }
            });
        }
    }

    public static void Toggle(PlayerMobile pm, AssistToggle t)
    {
        var s = Get(pm);
        s.On ^= t;
        var on = (s.On & t) != 0;
        pm.SendMessage(on ? 0x3F : 0x22, $"{Label(t, s)}: {(on ? "on" : "off")}.");

        if (on)
        {
            pm.SendMessage(0x3B2, t switch
            {
                AssistToggle.Gather => "Start mining, chopping or fishing as usual; it keeps going until the spot runs out or your pack is full.",
                AssistToggle.Craft  => "Craft something as usual; it keeps making it until you run out of materials.",
                AssistToggle.Loot   => "Walk up to corpses of what you kill; matching items go into your backpack.",
                _                   => ""
            });
        }
    }

    public static string Label(AssistToggle t, AssistSettings s) => t switch
    {
        AssistToggle.Bandage => $"Auto-bandage below {s.BandageAt}%{(s.BandagePets ? " (+ pets)" : "")}",
        AssistToggle.Potions => $"Auto-potions (heal below {s.HealPotionAt}%)",
        AssistToggle.Loot    => "Auto-loot",
        AssistToggle.Gather  => "Auto-gather",
        AssistToggle.Craft   => "Auto-craft",
        AssistToggle.Train   => $"Train {SkillInfo.Table[(int)s.TrainSkill].Name}",
        AssistToggle.Attack  => "Auto-attack nearest enemy",
        _                    => t.ToString()
    };

    // ------------------------------------------------------------------ the tick

    private static void Tick()
    {
        if (!Enabled || _settings.Count == 0)
        {
            return;
        }

        var now = Core.TickCount;

        foreach (var (pm, s) in _settings)
        {
            if (s.On == AssistToggle.None && !Hunting(pm) || pm.Deleted || pm.NetState == null || !pm.Alive || pm.Map == null ||
                pm.Map == Map.Internal)
            {
                continue;
            }

            if ((s.On & AssistToggle.Bandage) != 0 && now >= s.NextBandageTry)
            {
                s.NextBandageTry = now + 500;
                BandageNow(pm, true);
            }

            if ((s.On & AssistToggle.Potions) != 0 && now >= s.NextPotion)
            {
                DrinkIfNeeded(pm, s, now);
            }

            if ((s.On & AssistToggle.Loot) != 0 && now >= s.NextLoot)
            {
                s.NextLoot = now + 1000;
                LootNearby(pm, s);
            }

            if (((s.On & AssistToggle.Attack) != 0 || Hunting(pm)) && now >= s.NextAttack)
            {
                s.NextAttack = now + 1000;
                AutoAttack(pm);
            }

            if ((s.On & AssistToggle.Train) != 0 && now >= pm.NextSkillTime && pm.Combatant == null && pm.Spell == null &&
                pm.Target == null)
            {
                AssistTraining.Step(pm, s.TrainSkill);
            }
        }
    }

    // ------------------------------------------------------------------ auto-attack

    // Per player: the target we're on, when we last saw progress on it (it lost hits or stood next to us), and
    // targets we gave up on for a while (can't reach, can't hurt).
    private sealed class AttackState
    {
        public Mobile Target;
        public int TargetHits;
        public long Progress;
        public readonly Dictionary<Mobile, long> Skip = new();
        public bool Hunting;   // [a attack: keep going from one enemy to the next
        public long HuntStart;
    }

    /// <summary>[a attack: fight this one, then keep going to the next nearest enemy until none are left.</summary>
    public static void StartHunt(PlayerMobile pm, Mobile first)
    {
        if (!_attack.TryGetValue(pm, out var st))
        {
            _attack[pm] = st = new AttackState();
        }

        st.Target = first;
        st.TargetHits = first.Hits;
        st.Progress = Core.TickCount;
        st.Hunting = true;
        st.HuntStart = Core.TickCount;
        Get(pm).NextAttack = Core.TickCount + 1000;
    }

    private static bool Hunting(PlayerMobile pm) => _attack.TryGetValue(pm, out var st) && st.Hunting;

    /// <summary>
    /// While hunting (attack nearest), each swing goes to the nearest enemy in reach instead of staying locked on the
    /// first one. Called from BaseWeapon.OnSwing; returns who this swing hits.
    /// </summary>
    public static Mobile SwingRetarget(PlayerMobile pm, Mobile defender, BaseWeapon weapon)
    {
        if (!Hunting(pm) || defender == null)
        {
            return defender;
        }

        var nearest = AssistActions.NearestEnemy(pm, Math.Max(2, weapon.MaxRange));
        if (nearest == null || nearest == defender || !pm.InRange(nearest, weapon.MaxRange) ||
            pm.GetDistanceToSqrt(nearest) >= pm.GetDistanceToSqrt(defender) && pm.InRange(defender, weapon.MaxRange))
        {
            return defender;
        }

        pm.Combatant = nearest;
        if (_attack.TryGetValue(pm, out var st))
        {
            st.Target = nearest;
            st.TargetHits = nearest.Hits;
            st.Progress = Core.TickCount;
        }

        return nearest;
    }

    private static readonly Dictionary<PlayerMobile, AttackState> _attack = new();
    private const int StuckMs = 10000;
    private const int SkipMs = 20000;

    private static void AutoAttack(PlayerMobile pm)
    {
        var now = Core.TickCount;
        if (!_attack.TryGetValue(pm, out var st))
        {
            _attack[pm] = st = new AttackState();
        }

        var toggled = (Get(pm).On & AssistToggle.Attack) != 0;
        if (!pm.Alive)
        {
            st.Hunting = false;
            return;
        }

        // A hunt from [a attack ends when you leave war mode yourself (the auto-attack toggle keeps re-arming instead).
        if (st.Hunting && !toggled && !pm.Warmode && now - st.HuntStart > 1500)
        {
            st.Hunting = false;
            return;
        }

        if (pm.Paralyzed || pm.Frozen)
        {
            return;
        }

        foreach (var gone in new List<Mobile>(st.Skip.Keys))
        {
            if (st.Skip[gone] <= now || gone.Deleted)
            {
                st.Skip.Remove(gone);
            }
        }

        bool Good(Mobile m) =>
            m is { Deleted: false, Alive: true, Hidden: false, Blessed: false } && m.Map == pm.Map && pm.InRange(m, 12) &&
            pm.CanSee(m) && pm.InLOS(m) && pm.CanBeHarmful(m, false) && !st.Skip.ContainsKey(m);

        var current = st.Target != null && Good(st.Target) ? st.Target :
            pm.Combatant is { } c && Good(c) ? c : null;

        // Stuck on it? (no hits lost and not next to us for a while): give up on it for a bit.
        if (current != null)
        {
            if (current != st.Target)
            {
                st.Target = current;
                st.TargetHits = current.Hits;
                st.Progress = now;
            }
            else if (current.Hits < st.TargetHits || pm.InRange(current, 1))
            {
                st.TargetHits = current.Hits;
                st.Progress = now;
            }
            else if (now - st.Progress > StuckMs)
            {
                st.Skip[current] = now + SkipMs;
                pm.SendMessage(0x59, $"Can't get at {current.Name}; looking for another target.");
                current = null;
            }
        }

        if (current == null)
        {
            current = AssistActions.NearestEnemy(pm, 10, m => st.Skip.ContainsKey(m));
            if (current == null)
            {
                st.Target = null;
                if (st.Hunting && !toggled)
                {
                    st.Hunting = false;
                    pm.SendMessage(0x59, "No more enemies nearby.");
                }

                return;
            }

            st.Target = current;
            st.TargetHits = current.Hits;
            st.Progress = now;
            pm.SendMessage(0x59, $"Attacking {current.Name}.");
        }

        // Keep at it: war mode on, and the target set (it slips when you peace out or something else grabs it).
        if (!pm.Warmode)
        {
            pm.Warmode = true;
        }

        if (pm.Combatant != current)
        {
            pm.Attack(current);
        }
    }

    // ------------------------------------------------------------------ bandage timer

    /// <summary>Called when any bandage starts: counts down over the healer's head, then says when it's done.</summary>
    public static void OnBandageStarted(Mobile healer, BandageContext context, double seconds)
    {
        if (!Enabled || healer is not PlayerMobile pm || _settings.TryGetValue(pm, out var s) && !s.BandageTimer)
        {
            return;
        }

        var end = Core.TickCount + (long)(seconds * 1000);
        Timer countdown = null;
        countdown = Timer.DelayCall(TimeSpan.Zero, TimeSpan.FromSeconds(1), () =>
        {
            if (pm.Deleted || pm.NetState == null)
            {
                countdown?.Stop();
                return;
            }

            var now = Core.TickCount;
            if (BandageContext.GetContext(pm) != context)
            {
                if (now >= end - 300)
                {
                    pm.PrivateOverheadMessage(MessageType.Regular, 0x3F, false, "Bandage done!", pm.NetState);
                }

                countdown?.Stop();
                return;
            }

            var left = (int)Math.Ceiling((end - now) / 1000.0);
            if (left > 0)
            {
                pm.PrivateOverheadMessage(MessageType.Regular, 0x59, false, $"Bandage {left}", pm.NetState);
            }
        });
    }

    // ------------------------------------------------------------------ bandages

    /// <summary>Bandages you (hurt, poisoned or bleeding), otherwise your most hurt pet in reach.</summary>
    public static void BandageNow(PlayerMobile pm, bool auto, bool petsOnly = false)
    {
        if (!pm.Alive)
        {
            if (!auto)
            {
                pm.SendMessage("You can't do that while dead.");
            }

            return;
        }

        if (BandageContext.GetContext(pm) != null)
        {
            if (!auto)
            {
                pm.SendMessage("You're already applying bandages.");
            }

            return;
        }

        var s = Get(pm);
        var threshold = auto ? s.BandageAt : 100;
        Mobile patient = !petsOnly && NeedsBandage(pm, threshold) ? pm : null;

        if (patient == null && (s.BandagePets || !auto))
        {
            var worst = double.MaxValue;
            foreach (var f in pm.AllFollowers ?? (IEnumerable<Mobile>)Array.Empty<Mobile>())
            {
                if (f is not BaseCreature bc || bc.Deleted || bc.Map != pm.Map || !pm.InRange(bc, Bandage.Range) ||
                    !pm.InLOS(bc) || !(bc.IsDeadPet || NeedsBandage(bc, threshold)))
                {
                    continue;
                }

                var share = bc.IsDeadPet ? -1 : bc.Hits / (double)Math.Max(1, bc.HitsMax);
                if (share < worst)
                {
                    worst = share;
                    patient = bc;
                }
            }
        }

        if (patient == null)
        {
            if (!auto)
            {
                pm.SendMessage("Nobody in reach needs bandaging.");
            }

            return;
        }

        var bandage = pm.Backpack?.FindItemByType<Bandage>();
        if (bandage == null)
        {
            if (!auto || Core.TickCount >= s.NextNoBandageWarning)
            {
                s.NextNoBandageWarning = Core.TickCount + 30000;
                pm.SendMessage(0x22, "You have no bandages.");
            }

            return;
        }

        if (BandageContext.BeginHeal(pm, patient) != null)
        {
            bandage.Consume();
            pm.SendMessage(0x59, patient == pm ? "Bandaging yourself." : $"Bandaging {patient.Name}.");
        }
    }

    private static bool NeedsBandage(Mobile m, int threshold) =>
        m.Poisoned || BleedAttack.IsBleeding(m) || m.Hits < m.HitsMax * threshold / 100 ||
        threshold >= 100 && m.Hits < m.HitsMax;

    // ------------------------------------------------------------------ potions

    private static void DrinkIfNeeded(PlayerMobile pm, AssistSettings s, long now)
    {
        Type want = null;
        if (pm.Poisoned)
        {
            want = typeof(BaseCurePotion);
        }
        else if (pm.Hits < pm.HitsMax * s.HealPotionAt / 100)
        {
            want = typeof(BaseHealPotion);
        }
        else if (pm.Stam < pm.StamMax / 4)
        {
            want = typeof(BaseRefreshPotion);
        }

        if (want == null || pm.Backpack == null)
        {
            return;
        }

        var potion = pm.Backpack.FindItemByType(want);
        if (potion == null)
        {
            return;
        }

        s.NextPotion = now + 2000;
        potion.OnDoubleClick(pm);
    }

    // ------------------------------------------------------------------ loot

    private static void LootNearby(PlayerMobile pm, AssistSettings s)
    {
        if (s.Loot == LootKind.None || pm.Backpack == null)
        {
            return;
        }

        if (s.Looted.Count > 500)
        {
            s.Looted.Clear();
        }

        foreach (var corpse in pm.Map.GetItemsInRange<Corpse>(pm.Location, 2))
        {
            if (corpse.Deleted || s.Looted.Contains(corpse.Serial) || corpse.Owner is not BaseCreature ||
                !corpse.CanLoot(pm, null) || corpse.IsCriminalAction(pm))
            {
                continue;
            }

            s.Looted.Add(corpse.Serial);
            var moved = 0;

            foreach (var item in new List<Item>(corpse.Items))
            {
                if (Wanted(item, s.Loot) && pm.Backpack.TryDropItem(pm, item, false))
                {
                    moved++;
                }
            }

            if (moved > 0)
            {
                pm.SendMessage(0x59, $"Looted {moved} item{(moved == 1 ? "" : "s")} from {corpse.Owner.Name}.");
            }
        }
    }

    private static bool Wanted(Item item, LootKind loot) =>
        (loot & LootKind.Gold) != 0 && item is Gold ||
        (loot & LootKind.Gems) != 0 && Array.IndexOf(_gemTypes, item.GetType()) >= 0 ||
        (loot & LootKind.Reagents) != 0 && item is BaseReagent ||
        (loot & LootKind.Magic) != 0 && IsMagic(item);

    private static bool IsMagic(Item item) => item switch
    {
        BaseWand     => true,
        BaseWeapon w => w.DamageLevel != WeaponDamageLevel.Regular || w.AccuracyLevel != WeaponAccuracyLevel.Regular ||
                        w.DurabilityLevel != WeaponDurabilityLevel.Regular || w.Slayer != SlayerName.None,
        BaseArmor a => a.ProtectionLevel != ArmorProtectionLevel.Regular ||
                       a.Durability != ArmorDurabilityLevel.Regular,
        BaseJewel   => true,
        SpellScroll => true,
        _           => false
    };

    // ------------------------------------------------------------------ gather and craft (hooks)

    /// <summary>Called from HarvestSystem.FinishHarvesting: starts the next harvest on the same spot.</summary>
    public static void OnHarvestFinished(Mobile from, Item tool, HarvestSystem system, object toHarvest)
    {
        if (from is not PlayerMobile pm || !IsOn(pm, AssistToggle.Gather))
        {
            return;
        }

        Timer.StartTimer(TimeSpan.FromMilliseconds(400), () =>
        {
            if (!IsOn(pm, AssistToggle.Gather) || pm.Deleted || !pm.Alive || tool.Deleted || tool.RootParent != pm)
            {
                return;
            }

            if (pm.Combatant != null)
            {
                pm.SendMessage(0x22, "Auto-gather stopped: you're in a fight.");
                return;
            }

            if (pm.TotalWeight >= pm.MaxWeight - 5)
            {
                pm.SendMessage(0x22, "Auto-gather stopped: your pack is too heavy.");
                return;
            }

            system.StartHarvesting(pm, tool, toHarvest);
        });
    }

    /// <summary>Called when a craft completes: makes the same thing again until materials or the tool run out.</summary>
    public static void OnCraftFinished(Mobile from, CraftItem item, CraftSystem system, Type typeRes, BaseTool tool, int resHue)
    {
        if (from is not PlayerMobile pm || !IsOn(pm, AssistToggle.Craft))
        {
            return;
        }

        Timer.StartTimer(TimeSpan.FromMilliseconds(600), () =>
        {
            if (!IsOn(pm, AssistToggle.Craft) || pm.Deleted || !pm.Alive || tool == null || tool.Deleted ||
                tool.UsesRemaining <= 0)
            {
                return;
            }

            if (resHue >= 0)
            {
                item.Craft(pm, system, typeRes, tool, resHue);
            }
            else
            {
                item.Craft(pm, system, typeRes, tool);
            }
        });
    }

    // ------------------------------------------------------------------ pets and outfits

    public static void PetOrder(PlayerMobile pm, OrderType order)
    {
        var target = order == OrderType.Attack ? pm.Combatant : pm;
        if (order == OrderType.Attack && target == null)
        {
            pm.SendMessage("Fight something first: your pets attack what you're fighting.");
            return;
        }

        var count = 0;
        foreach (var f in pm.AllFollowers ?? (IEnumerable<Mobile>)Array.Empty<Mobile>())
        {
            if (f is BaseCreature { Controlled: true, IsDeadPet: false } bc && bc.ControlMaster == pm && bc.Map == pm.Map &&
                pm.InRange(bc, 14))
            {
                bc.ControlTarget = target;
                bc.ControlOrder = order;
                count++;
            }
        }

        pm.SendMessage(count == 0 ? "None of your pets are nearby." : $"{count} pet{(count == 1 ? "" : "s")}: {order.ToString().ToLower()}.");
    }

    public static void SaveOutfit(PlayerMobile pm, int slot)
    {
        var list = Get(pm).Outfits[slot];
        list.Clear();
        foreach (var item in pm.Items)
        {
            if (item.Layer is not (Layer.Backpack or Layer.Hair or Layer.FacialHair or Layer.Mount or Layer.Bank))
            {
                list.Add(item);
            }
        }

        pm.SendMessage(0x59, $"Outfit {slot + 1} saved ({list.Count} items).");
    }

    public static void WearOutfit(PlayerMobile pm, int slot)
    {
        var list = Get(pm).Outfits[slot];
        if (list.Count == 0)
        {
            pm.SendMessage($"Outfit {slot + 1} is empty: wear what you want and press Save.");
            return;
        }

        var worn = 0;
        foreach (var item in list)
        {
            if (item.Deleted || item.RootParent != pm || item.Parent == pm)
            {
                continue;
            }

            var current = pm.FindItemOnLayer(item.Layer);
            if (current != null)
            {
                pm.Backpack?.DropItem(current);
            }

            if (item.Layer == Layer.TwoHanded && pm.FindItemOnLayer(Layer.OneHanded) is { } one)
            {
                pm.Backpack?.DropItem(one);
            }

            if (pm.EquipItem(item))
            {
                worn++;
            }
        }

        pm.SendMessage(0x59, worn == 0 ? $"Outfit {slot + 1}: already wearing it (or the items are gone)." : $"Outfit {slot + 1}: put on {worn} item{(worn == 1 ? "" : "s")}.");
    }

    // ------------------------------------------------------------------ saving

    public override void Serialize(IGenericWriter writer)
    {
        writer.WriteEncodedInt(1);
        writer.WriteEncodedInt(_settings.Count);
        foreach (var (pm, s) in _settings)
        {
            writer.Write(pm);
            writer.WriteEncodedInt((int)s.On);
            writer.WriteEncodedInt(s.BandageAt);
            writer.Write(s.BandagePets);
            writer.WriteEncodedInt(s.HealPotionAt);
            writer.WriteEncodedInt((int)s.Loot);
            writer.WriteEncodedInt((int)s.TrainSkill);
            writer.Write(s.OpenAtLogin);
            writer.Write(s.BandageTimer);
            for (var i = 0; i < s.Outfits.Length; i++)
            {
                writer.WriteEncodedInt(s.Outfits[i].Count);
                foreach (var item in s.Outfits[i])
                {
                    writer.Write(item);
                }
            }
        }
    }

    public override void Deserialize(IGenericReader reader)
    {
        var version = reader.ReadEncodedInt();
        var count = reader.ReadEncodedInt();
        for (var i = 0; i < count; i++)
        {
            var pm = reader.ReadEntity<PlayerMobile>();
            var s = new AssistSettings
            {
                On = (AssistToggle)reader.ReadEncodedInt(),
                BandageAt = reader.ReadEncodedInt(),
                BandagePets = reader.ReadBool(),
                HealPotionAt = reader.ReadEncodedInt(),
                Loot = (LootKind)reader.ReadEncodedInt(),
                TrainSkill = (SkillName)reader.ReadEncodedInt(),
                OpenAtLogin = reader.ReadBool()
            };
            if (version >= 1)
            {
                s.BandageTimer = reader.ReadBool();
            }

            for (var o = 0; o < s.Outfits.Length; o++)
            {
                var n = reader.ReadEncodedInt();
                for (var k = 0; k < n; k++)
                {
                    if (reader.ReadEntity<Item>() is { } item)
                    {
                        s.Outfits[o].Add(item);
                    }
                }
            }

            if (pm != null)
            {
                // Gathering and crafting loops start fresh each session.
                s.On &= ~(AssistToggle.Gather | AssistToggle.Craft | AssistToggle.Attack);
                _settings[pm] = s;
            }
        }
    }
}
