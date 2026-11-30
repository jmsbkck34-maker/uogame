using System.Collections.Generic;
using Server.Items;
using Server.Mobiles;

namespace Server.Custom.Misc;

/// <summary>
/// Shard custom: double-click a weapon, armour, shield, clothing or jewellery in your backpack (or a bag in it) to put
/// it on. What you wore in that slot goes to your pack; a two-handed weapon also frees the other hand. Items you
/// already wear keep their usual double-click (an axe chops, a pickaxe mines).
/// </summary>
public static class QuickEquip
{
    public static bool TryEquip(PlayerMobile pm, Item item)
    {
        if (item == null || item.Deleted || !pm.Alive || pm.Backpack == null || !item.IsChildOf(pm.Backpack) ||
            !item.Movable || item is not (BaseWeapon or BaseArmor or BaseClothing or BaseJewel) ||
            item.Layer is Layer.Invalid or Layer.Backpack or Layer.Bank or Layer.Mount or Layer.Hair or Layer.FacialHair)
        {
            return false;
        }

        if (!item.CanEquip(pm))
        {
            return true; // it said why
        }

        // Clear the slot (and the other hand for two-handed weapons).
        var off = new List<Item>();
        void Free(Layer layer)
        {
            if (pm.FindItemOnLayer(layer) is { } worn && !off.Contains(worn))
            {
                off.Add(worn);
            }
        }

        Free(item.Layer);
        if (item is BaseWeapon { Layer: Layer.TwoHanded })
        {
            Free(Layer.OneHanded);
        }

        if (item.Layer == Layer.OneHanded && pm.FindItemOnLayer(Layer.TwoHanded) is BaseWeapon)
        {
            Free(Layer.TwoHanded);
        }

        foreach (var worn in off)
        {
            if (!worn.Movable || worn is DeathRobe)
            {
                if (worn is DeathRobe)
                {
                    worn.Delete();
                    continue;
                }

                pm.SendMessage("You can't take that off.");
                return true;
            }
        }

        foreach (var worn in off)
        {
            if (!worn.Deleted)
            {
                pm.AddToBackpack(worn);
            }
        }

        if (!pm.EquipItem(item))
        {
            foreach (var worn in off)
            {
                if (!worn.Deleted)
                {
                    pm.EquipItem(worn); // put back what came off
                }
            }

            pm.SendMessage("You can't wear that right now.");
            return true;
        }

        pm.PlaySound(0x57);
        return true;
    }
}
