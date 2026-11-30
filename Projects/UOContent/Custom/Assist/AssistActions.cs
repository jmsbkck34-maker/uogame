using System;
using System.Collections.Generic;
using Server.Items;
using Server.Mobiles;
using Server.Spells;
using Server.Spells.First;
using Server.Spells.Second;
using Server.Spells.Third;
using Server.Spells.Fourth;
using Server.Spells.Fifth;
using Server.Spells.Sixth;
using Server.Targeting;

namespace Server.Custom.Assist;

/// <summary>
/// Shard custom: the assistant's one-click actions (what the Razor scripts used to do). Each has a short key,
/// usable as a hotkey: "[a attack", "[a heal", ... (bind it with a ClassicUO macro: Say "[a attack").
/// Actions that need a target answer the game's own target cursor for you.
/// </summary>
public static class AssistActions
{
    public record ActionDef(string Key, string Tab, string Label, Action<PlayerMobile> Run);

    public static readonly string[] Tabs = { "Auto", "Fight", "Heal", "Magic", "Gear", "Pets", "Boat", "Train", "Keys" };

    public static readonly List<ActionDef> All = new()
    {
        // Fight
        new("attack", "Fight", "Attack nearest enemy", AttackNearest),
        new("disarm", "Fight", "Disarm (wrestling move)", pm => Fists.DisarmRequest(pm)),
        new("stun", "Fight", "Stun punch (wrestling move)", pm => Fists.StunRequest(pm)),
        new("poison", "Fight", "Poison my weapon (best poison)", PoisonWeapon),
        new("explode", "Fight", "Throw explosion potion at target", ThrowExplosion),
        new("pouch", "Fight", "Pop a trapped pouch (break paralyze)", PopTrapPouch),
        new("warmode", "Fight", "War / peace toggle", pm => pm.Warmode = !pm.Warmode),

        // Heal
        new("bandage", "Heal", "Bandage (me, else hurt pet)", pm => AssistSystem.BandageNow(pm, false)),
        new("heal", "Heal", "Magic heal / cure myself", MageHealSelf),
        new("drinkheal", "Heal", "Drink heal potion", pm => Drink<BaseHealPotion>(pm, "heal")),
        new("drinkcure", "Heal", "Drink cure potion", pm => Drink<BaseCurePotion>(pm, "cure")),
        new("drinkrefresh", "Heal", "Drink refresh potion", pm => Drink<BaseRefreshPotion>(pm, "refresh")),
        new("buff", "Heal", "Drink agility + strength", pm =>
        {
            Drink<BaseAgilityPotion>(pm, "agility");
            Timer.StartTimer(TimeSpan.FromMilliseconds(600), () => Drink<BaseStrengthPotion>(pm, "strength"));
        }),
        new("nightsight", "Heal", "Drink night sight potion", pm => Drink<NightSightPotion>(pm, "night sight")),

        // Magic and travel
        new("recall", "Magic", "Recall home (runebook default)", pm => TravelHome(pm, false)),
        new("gate", "Magic", "Gate home (runebook default)", pm => TravelHome(pm, true)),
        new("wand", "Magic", "Use wand on my target", pm => UseWand(pm, false)),
        new("wandself", "Magic", "Use wand on myself", pm => UseWand(pm, true)),
        new("bless", "Magic", "Bless myself", pm => CastOn(pm, new BlessSpell(pm), pm)),
        new("protect", "Magic", "Protection on myself", pm => CastOn(pm, new ProtectionSpell(pm), null)),
        new("reflect", "Magic", "Magic reflect on myself", pm => CastOn(pm, new MagicReflectSpell(pm), null)),
        new("invis", "Magic", "Invisibility on myself", pm => CastOn(pm, new InvisibilitySpell(pm), pm)),

        // Gear
        new("arm", "Gear", "Arm / disarm (toggle)", ArmToggle),
        new("swap", "Gear", "Swap to my other weapon", SwapWeapon),
        new("mount", "Gear", "Mount / dismount", MountToggle),
        new("outfit1", "Gear", "Wear outfit 1", pm => AssistSystem.WearOutfit(pm, 0)),
        new("outfit2", "Gear", "Wear outfit 2", pm => AssistSystem.WearOutfit(pm, 1)),
        new("saveoutfit1", "Gear", "Save what I wear as outfit 1", pm => AssistSystem.SaveOutfit(pm, 0)),
        new("saveoutfit2", "Gear", "Save what I wear as outfit 2", pm => AssistSystem.SaveOutfit(pm, 1)),

        // Pets
        new("petsguard", "Pets", "All pets: guard me", pm => AssistSystem.PetOrder(pm, OrderType.Guard)),
        new("petsattack", "Pets", "All pets: attack my target", pm => AssistSystem.PetOrder(pm, OrderType.Attack)),
        new("petskill", "Pets", "All pets: attack nearest enemy", PetsKillNearest),
        new("petsfollow", "Pets", "All pets: follow me", pm => AssistSystem.PetOrder(pm, OrderType.Follow)),
        new("petsstop", "Pets", "All pets: stop", pm => AssistSystem.PetOrder(pm, OrderType.Stop)),
        new("bandagepet", "Pets", "Bandage my most hurt pet", BandagePet),

        // Boat (tillerman commands)
        new("forward", "Boat", "Forward", pm => Say(pm, "forward")),
        new("back", "Boat", "Back", pm => Say(pm, "back")),
        new("left", "Boat", "Left", pm => Say(pm, "left")),
        new("right", "Boat", "Right", pm => Say(pm, "right")),
        new("forwardleft", "Boat", "Forward left", pm => Say(pm, "forward left")),
        new("forwardright", "Boat", "Forward right", pm => Say(pm, "forward right")),
        new("backleft", "Boat", "Back left", pm => Say(pm, "back left")),
        new("backright", "Boat", "Back right", pm => Say(pm, "back right")),
        new("one", "Boat", "Forward one", pm => Say(pm, "forward one")),
        new("turnleft", "Boat", "Turn left", pm => Say(pm, "turn left")),
        new("turnright", "Boat", "Turn right", pm => Say(pm, "turn right")),
        new("turnaround", "Boat", "Turn around", pm => Say(pm, "come about")),
        new("stop", "Boat", "Stop", pm => Say(pm, "stop")),
        new("raise", "Boat", "Raise anchor", pm => Say(pm, "raise anchor")),
        new("drop", "Boat", "Drop anchor", pm => Say(pm, "drop anchor"))
    };

    private static readonly Dictionary<string, ActionDef> _byKey = new(StringComparer.OrdinalIgnoreCase);

    public static void Configure()
    {
        foreach (var a in All)
        {
            _byKey[a.Key] = a;
        }

        CommandSystem.Register("A", AccessLevel.Player, e =>
        {
            if (e.Mobile is not PlayerMobile pm || !AssistSystem.Enabled)
            {
                return;
            }

            var key = e.ArgString.Trim().Replace(" ", "").ToLowerInvariant();
            if (key.Length == 0)
            {
                AssistSystem.OpenBar(pm);
            }
            else if (_byKey.TryGetValue(key, out var a))
            {
                Run(pm, a);
            }
            else if (AssistSystem.ToggleByKey(pm, key))
            {
                // toggled
            }
            else
            {
                pm.SendMessage(0x22, $"No assist action '{key}'. Open [assist and the Keys tab for the list.");
            }
        });
    }

    public static void Run(PlayerMobile pm, ActionDef a)
    {
        if (!pm.Alive && a.Tab != "Boat")
        {
            pm.SendMessage("You can't do that while dead.");
            return;
        }

        a.Run(pm);
    }

    // ------------------------------------------------------------------ helpers

    /// <summary>Answers the next target cursor the player gets with <paramref name="targets"/>, one after another.</summary>
    public static void AutoTarget(PlayerMobile pm, params Func<object>[] targets) => AutoTarget(pm, 0, targets, 0);

    private static void AutoTarget(PlayerMobile pm, int index, Func<object>[] targets, int waited)
    {
        if (index >= targets.Length || pm.Deleted || waited > 6000)
        {
            return;
        }

        Timer.StartTimer(TimeSpan.FromMilliseconds(100), () =>
        {
            var t = pm.Target;
            if (t == null)
            {
                AutoTarget(pm, index, targets, waited + 100);
                return;
            }

            var what = targets[index]();
            if (what == null)
            {
                Target.Cancel(pm);
                return;
            }

            t.Invoke(pm, what);
            AutoTarget(pm, index + 1, targets, 0);
        });
    }

    /// <summary>Casts a spell; if it asks for a target, answers with <paramref name="target"/>.</summary>
    public static void CastOn(PlayerMobile pm, Spell spell, object target)
    {
        if (spell.Cast() && target != null)
        {
            AutoTarget(pm, () => target);
        }
    }

    private static void Say(PlayerMobile pm, string text) =>
        pm.DoSpeech(text, Array.Empty<int>(), MessageType.Regular, pm.SpeechHue);

    private static void Drink<T>(PlayerMobile pm, string what) where T : Item
    {
        var potion = pm.Backpack?.FindItemByType<T>();
        if (potion == null)
        {
            pm.SendMessage(0x22, $"You have no {what} potion.");
            return;
        }

        potion.OnDoubleClick(pm);
    }

    public static Mobile NearestEnemy(PlayerMobile pm, int range = 12, System.Func<Mobile, bool> skip = null)
    {
        Mobile best = null;
        var bestDist = int.MaxValue;
        foreach (var m in pm.GetMobilesInRange(range))
        {
            if (m == pm || !m.Alive || m.Blessed || m.Hidden || !pm.CanSee(m) || !pm.InLOS(m) || skip?.Invoke(m) == true ||
                !pm.CanBeHarmful(m, false) ||
                m is BaseCreature { Controlled: true } or BaseCreature { Summoned: true } || m is BaseVendor ||
                m.Player)
            {
                continue;
            }

            var noto = Notoriety.Compute(pm, m);
            if (noto is not (Notoriety.Enemy or Notoriety.Murderer or Notoriety.Criminal or Notoriety.CanBeAttacked))
            {
                continue;
            }

            var d = (int)pm.GetDistanceToSqrt(m);
            if (d < bestDist)
            {
                bestDist = d;
                best = m;
            }
        }

        return best;
    }

    // ------------------------------------------------------------------ fight

    /// <summary>
    /// [a attack: attack the nearest enemy, and keep going: after each kill, on to the next nearest, until nothing
    /// hostile is within reach or you leave war mode. Pressed while fighting, it switches to the next nearest enemy.
    /// </summary>
    private static void AttackNearest(PlayerMobile pm)
    {
        var current = pm.Combatant;
        var fighting = current is { Deleted: false, Alive: true } && current.Map == pm.Map && pm.InRange(current, 12);
        var enemy = fighting ? NearestEnemy(pm, 12, m => m == current) ?? current : NearestEnemy(pm);
        if (enemy == null)
        {
            pm.SendMessage("No enemy in sight.");
            return;
        }

        pm.Warmode = true;
        pm.Attack(enemy);
        AssistSystem.StartHunt(pm, enemy);
        pm.SendMessage(0x59, enemy == current ? $"Still on {enemy.Name}." : $"Attacking {enemy.Name}.");
    }

    public static void PoisonWeapon(PlayerMobile pm)
    {
        if (pm.Weapon is not BaseWeapon weapon || weapon is Fists ||
            weapon.Type is not (WeaponType.Slashing or WeaponType.Piercing))
        {
            pm.SendMessage(0x22, "Hold a sword, dagger or other bladed weapon first.");
            return;
        }

        var potion = (Item)pm.Backpack?.FindItemByType<DeadlyPoisonPotion>() ??
                     (Item)pm.Backpack?.FindItemByType<GreaterPoisonPotion>() ??
                     (Item)pm.Backpack?.FindItemByType<PoisonPotion>() ??
                     pm.Backpack?.FindItemByType<LesserPoisonPotion>();
        if (potion == null)
        {
            pm.SendMessage(0x22, "You have no poison potion.");
            return;
        }

        if (Server.Skills.UseSkill(pm, SkillName.Poisoning))
        {
            AutoTarget(pm, () => potion.Deleted ? null : potion, () => weapon.Deleted ? null : weapon);
        }
    }

    private static void ThrowExplosion(PlayerMobile pm)
    {
        var target = pm.Combatant ?? NearestEnemy(pm, 10);
        if (target == null)
        {
            pm.SendMessage("No target to throw at.");
            return;
        }

        var potion = pm.Backpack?.FindItemByType<BaseExplosionPotion>();
        if (potion == null)
        {
            pm.SendMessage(0x22, "You have no explosion potion.");
            return;
        }

        potion.OnDoubleClick(pm);
        AutoTarget(pm, () => target.Deleted || !target.Alive ? null : target);
    }

    private static void PopTrapPouch(PlayerMobile pm)
    {
        if (pm.Backpack != null)
        {
            foreach (var c in pm.Backpack.FindItemsByType<TrappableContainer>())
            {
                if (c.TrapType == TrapType.MagicTrap)
                {
                    c.OnDoubleClick(pm);
                    return;
                }
            }
        }

        pm.SendMessage(0x22, "You have no trapped pouch (magic trap a pouch first).");
    }

    // ------------------------------------------------------------------ heal and magic

    private static void MageHealSelf(PlayerMobile pm)
    {
        if (pm.Poisoned)
        {
            CastOn(pm, new CureSpell(pm), pm);
        }
        else if (pm.Hits >= pm.HitsMax)
        {
            pm.SendMessage("You're not hurt.");
        }
        else if (pm.Skills.Magery.Value >= 50 && pm.Mana >= 11)
        {
            CastOn(pm, new GreaterHealSpell(pm), pm);
        }
        else
        {
            CastOn(pm, new HealSpell(pm), pm);
        }
    }

    private static void TravelHome(PlayerMobile pm, bool gate)
    {
        Runebook book = null;
        if (pm.Backpack != null)
        {
            foreach (var b in pm.Backpack.FindItemsByType<Runebook>())
            {
                if (b.Default != null)
                {
                    book = b;
                    break;
                }
            }
        }

        if (book == null)
        {
            pm.SendMessage(0x22, "Mark a rune, put it in a runebook and set it as the book's default: that's home.");
            return;
        }

        Spell spell = gate ? new Spells.Seventh.GateTravelSpell(pm, book.Default) : new RecallSpell(pm, book.Default, book);
        spell.Cast();
    }

    private static void UseWand(PlayerMobile pm, bool self)
    {
        var wand = pm.FindItemOnLayer(Layer.OneHanded) as BaseWand ?? pm.Backpack?.FindItemByType<BaseWand>();
        if (wand == null)
        {
            pm.SendMessage(0x22, "You have no wand.");
            return;
        }

        if (wand.Parent != pm && !pm.EquipItem(wand))
        {
            pm.SendMessage(0x22, "Free your hands to use the wand.");
            return;
        }

        var target = self ? pm : pm.Combatant ?? NearestEnemy(pm, 10);
        if (target == null)
        {
            pm.SendMessage("No target for the wand.");
            return;
        }

        wand.OnDoubleClick(pm);
        AutoTarget(pm, () => target.Deleted ? null : target);
    }

    // ------------------------------------------------------------------ gear

    private static void ArmToggle(PlayerMobile pm)
    {
        var s = AssistSystem.Get(pm);
        var held = HeldItems(pm);
        if (held.Count > 0)
        {
            s.Disarmed.Clear();
            foreach (var item in held)
            {
                s.Disarmed.Add(item);
                pm.Backpack?.DropItem(item);
            }

            pm.SendMessage(0x59, "Hands free.");
            return;
        }

        var worn = 0;
        foreach (var item in s.Disarmed)
        {
            if (!item.Deleted && item.RootParent == pm && pm.EquipItem(item))
            {
                worn++;
            }
        }

        pm.SendMessage(worn > 0 ? 0x59 : 0x22, worn > 0 ? "Armed." : "Nothing remembered to arm: hold your weapon and press it once.");
    }

    private static void SwapWeapon(PlayerMobile pm)
    {
        var s = AssistSystem.Get(pm);
        var current = pm.FindItemOnLayer(Layer.TwoHanded) as BaseWeapon ?? pm.FindItemOnLayer(Layer.OneHanded) as BaseWeapon;
        var other = s.OtherWeapon;
        if (other == null || other.Deleted || other.RootParent != pm || other == current)
        {
            if (current != null)
            {
                s.OtherWeapon = current;
                pm.SendMessage("Now hold your second weapon and press swap again; it switches between the two.");
            }
            else
            {
                pm.SendMessage("Hold a weapon and press swap to remember it.");
            }

            return;
        }

        foreach (var item in HeldItems(pm))
        {
            pm.Backpack?.DropItem(item);
        }

        if (pm.EquipItem(other))
        {
            s.OtherWeapon = current;
            pm.SendMessage(0x59, $"Swapped to {other.Name ?? "your other weapon"}.");
        }
    }

    private static List<Item> HeldItems(PlayerMobile pm)
    {
        var list = new List<Item>();
        if (pm.FindItemOnLayer(Layer.OneHanded) is { } one)
        {
            list.Add(one);
        }

        if (pm.FindItemOnLayer(Layer.TwoHanded) is { } two)
        {
            list.Add(two);
        }

        return list;
    }

    private static void MountToggle(PlayerMobile pm)
    {
        var s = AssistSystem.Get(pm);
        if (pm.Mount is { } mount)
        {
            s.LastMount = mount;
            mount.Rider = null;
            return;
        }

        switch (s.LastMount)
        {
            case BaseMount bm when !bm.Deleted && bm.Map == pm.Map && pm.InRange(bm, 2):
                bm.OnDoubleClick(pm);
                break;
            case EtherealMount em when !em.Deleted && em.RootParent == pm:
                em.OnDoubleClick(pm);
                break;
            default:
                pm.SendMessage("Stand next to your horse (or carry your ethereal) to mount.");
                break;
        }
    }

    // ------------------------------------------------------------------ pets

    private static void PetsKillNearest(PlayerMobile pm)
    {
        var enemy = pm.Combatant ?? NearestEnemy(pm);
        if (enemy == null)
        {
            pm.SendMessage("No enemy in sight.");
            return;
        }

        var count = 0;
        foreach (var f in pm.AllFollowers ?? (IEnumerable<Mobile>)Array.Empty<Mobile>())
        {
            if (f is BaseCreature { Controlled: true, IsDeadPet: false } bc && bc.ControlMaster == pm && bc.Map == pm.Map &&
                pm.InRange(bc, 14))
            {
                bc.ControlTarget = enemy;
                bc.ControlOrder = OrderType.Attack;
                count++;
            }
        }

        pm.SendMessage(count == 0 ? "None of your pets are nearby." : $"Pets attack {enemy.Name}.");
    }

    private static void BandagePet(PlayerMobile pm)
    {
        AssistSystem.BandageNow(pm, false, true);
    }
}
