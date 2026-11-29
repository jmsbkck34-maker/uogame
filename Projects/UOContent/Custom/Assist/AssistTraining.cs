using Server.Items;
using Server.Mobiles;
using Server.Spells;
using Server.Spells.Fifth;
using Server.Spells.Fourth;
using Server.Spells.Seventh;
using Server.Spells.Sixth;
using Server.Spells.Third;

namespace Server.Custom.Assist;

/// <summary>
/// Shard custom: one step of the assistant's skill trainer ([assist, Train). Uses the skill and answers its
/// target for you: yourself, your weapon, an item in your pack or the nearest creature, whatever the skill
/// needs. Magery casts a spell that suits your skill level and meditates when you're low on mana.
/// </summary>
public static class AssistTraining
{
    public static void Step(PlayerMobile pm, SkillName skill)
    {
        switch (skill)
        {
            case SkillName.Magery:
                Magery(pm);
                return;
            case SkillName.Poisoning:
                AssistActions.PoisonWeapon(pm);
                return;
            case SkillName.Stealth when !pm.Hidden:
                Server.Skills.UseSkill(pm, SkillName.Hiding);
                return;
        }

        var target = TargetFor(pm, skill);
        if (NeedsTarget(skill) && target == null)
        {
            pm.SendMessage(0x22, $"Train {SkillInfo.Table[(int)skill].Name}: nothing to use it on here.");
            AssistSystem.Get(pm).On &= ~AssistToggle.Train;
            return;
        }

        if (Server.Skills.UseSkill(pm, skill) && target != null)
        {
            AssistActions.AutoTarget(pm, () => target);
        }
    }

    private static bool NeedsTarget(SkillName s) => s is SkillName.Anatomy or SkillName.EvalInt or SkillName.ArmsLore
        or SkillName.ItemID or SkillName.TasteID or SkillName.DetectHidden or SkillName.Peacemaking or SkillName.AnimalLore;

    private static object TargetFor(PlayerMobile pm, SkillName skill)
    {
        switch (skill)
        {
            case SkillName.DetectHidden:
            case SkillName.Peacemaking:
                return pm;
            case SkillName.Anatomy:
            case SkillName.EvalInt:
                return NearestLiving(pm, false);
            case SkillName.AnimalLore:
                return NearestLiving(pm, true);
            case SkillName.ArmsLore:
                return (object)(pm.Weapon as BaseWeapon is { } w and not Fists ? w : null) ??
                       pm.Backpack?.FindItemByType<BaseWeapon>() ?? (object)pm.Backpack?.FindItemByType<BaseArmor>();
            case SkillName.ItemID:
                foreach (var item in pm.Backpack?.Items ?? new System.Collections.Generic.List<Item>())
                {
                    if (item is not Container)
                    {
                        return item;
                    }
                }

                return null;
            case SkillName.TasteID:
                return (object)pm.Backpack?.FindItemByType<BasePotion>() ?? pm.Backpack?.FindItemByType<Food>();
            default:
                return null;
        }
    }

    private static Mobile NearestLiving(PlayerMobile pm, bool animals)
    {
        Mobile best = null;
        var bestDist = double.MaxValue;
        foreach (var m in pm.GetMobilesInRange(8))
        {
            if (m == pm || !m.Alive || m.Hidden || !pm.InLOS(m) || animals && m is not BaseCreature)
            {
                continue;
            }

            var d = pm.GetDistanceToSqrt(m);
            if (d < bestDist)
            {
                bestDist = d;
                best = m;
            }
        }

        return best;
    }

    // Spells that train Magery on yourself, by skill band (circle 3 to 7), and the mana each needs.
    private static void Magery(PlayerMobile pm)
    {
        var skill = pm.Skills.Magery.Base;
        (Spell spell, int mana, object target) pick = skill switch
        {
            < 45 => (new BlessSpell(pm), 9, pm),
            < 55 => (new GreaterHealSpell(pm), 11, pm),
            < 65 => (new MagicReflectSpell(pm), 14, null),
            < 75 => (new InvisibilitySpell(pm), 20, pm),
            _    => (new EnergyFieldSpell(pm), 40, InFront(pm, 3))
        };

        if (pm.Mana < pick.mana)
        {
            if (!pm.Meditating)
            {
                Server.Skills.UseSkill(pm, SkillName.Meditation);
            }

            return;
        }

        AssistActions.CastOn(pm, pick.spell, pick.target);
    }

    private static Point3D InFront(Mobile m, int dist)
    {
        int x = m.X, y = m.Y;
        Movement.Movement.Offset(m.Direction & Direction.Mask, ref x, ref y);
        int dx = x - m.X, dy = y - m.Y;
        x = m.X + dx * dist;
        y = m.Y + dy * dist;
        return new Point3D(x, y, m.Map.GetAverageZ(x, y));
    }
}
