using System;
using Server.Commands;
using Server.Custom.Talismans;
using Server.Gumps;
using Server.Items;
using Server.Mobiles;
using Server.Network;

namespace Server.Custom.Classes;

/// <summary>
/// Shard custom: a class can only use the weapons and armour its look is drawn with (the class models have their
/// weapon painted in and show their own costume, so anything else would never be seen). Characters without a class
/// (the pre-class look) and Crafters can use anything. Clothing, jewellery, lanterns, instruments and gathering
/// tools are open to everyone. [class shows your class's limits and looks.
/// </summary>
public static class ClassGear
{
    public static bool Enabled => ServerConfiguration.GetSetting("shard.classes.gearLimits", true);

    private enum Armour { Cloth, Leather, Studded, Bone, Ring, Chain, Plate }

    private static TalismanKind? LimitedClass(Mobile m) =>
        Enabled && ShardClasses.Enabled && m is PlayerMobile { AccessLevel: < AccessLevel.GameMaster } pm &&
        ShardClasses.GetClass(pm) is { } k && k is not (TalismanKind.Crafter or TalismanKind.Adventurer)
            ? k
            : null;

    // ------------------------------------------------------------------ the rules

    private static bool WeaponAllowed(TalismanKind k, BaseWeapon w)
    {
        if (w is Pickaxe or Hatchet or SkinningKnife or ButcherKnife or Cleaver)
        {
            return true; // gathering and cooking tools
        }

        return k switch
        {
            TalismanKind.Bulwark => w is BaseSword,
            TalismanKind.Warlord => w is BaseAxe,
            TalismanKind.Hunter => w is BaseRanged,
            TalismanKind.Assassin => w is BaseKnife or Kryss,
            TalismanKind.Bard => w is BaseSword, // the class art carries a sword (and a lute)
            TalismanKind.Archmage or TalismanKind.Cleric or TalismanKind.Summoner => w is BaseStaff,
            TalismanKind.Shapeshifter or TalismanKind.Beastmaster => w is BaseStaff, // both carry a staff in their art (a crook, a lantern staff)
            _ => true
        };
    }

    private static Armour Family(BaseArmor a) => a.MaterialType switch
    {
        ArmorMaterialType.Cloth => Armour.Cloth,
        ArmorMaterialType.Leather or ArmorMaterialType.Spined or ArmorMaterialType.Horned or ArmorMaterialType.Barbed
            => Armour.Leather,
        ArmorMaterialType.Studded => Armour.Studded,
        ArmorMaterialType.Bone => Armour.Bone,
        ArmorMaterialType.Ringmail => Armour.Ring,
        ArmorMaterialType.Chainmail => Armour.Chain,
        _ => Armour.Plate // plate, dragon, wood, stone
    };

    private static bool ArmourAllowed(TalismanKind k, BaseArmor a)
    {
        if (a is BaseShield)
        {
            return k == TalismanKind.Bulwark;
        }

        var f = Family(a);
        return f == Armour.Cloth || k switch
        {
            TalismanKind.Bulwark => f is Armour.Plate,
            TalismanKind.Warlord => f is Armour.Ring or Armour.Chain,
            TalismanKind.Hunter or TalismanKind.Assassin or TalismanKind.Cleric => f is Armour.Leather,
            TalismanKind.Bard or TalismanKind.Beastmaster or TalismanKind.Shapeshifter => f is Armour.Leather,
            TalismanKind.Archmage or TalismanKind.Summoner => false,
            _ => true
        };
    }

    public static string WeaponsText(TalismanKind k) => k switch
    {
        TalismanKind.Bulwark => "swords and shields",
        TalismanKind.Warlord => "axes",
        TalismanKind.Hunter => "bows and crossbows",
        TalismanKind.Assassin => "daggers, knives and kryss",
        TalismanKind.Bard => "swords",
        TalismanKind.Archmage or TalismanKind.Cleric or TalismanKind.Summoner => "staves (you can cast with a staff in hand)",
        TalismanKind.Shapeshifter => "staves (you keep fighting with your staff in beast form)",
        TalismanKind.Beastmaster => "staves and crooks (your pets do the fighting)",
        _ => "any weapon"
    };

    public static string ArmourText(TalismanKind k) => k switch
    {
        TalismanKind.Bulwark => "plate",
        TalismanKind.Warlord => "ringmail and chainmail",
        TalismanKind.Hunter or TalismanKind.Assassin or TalismanKind.Cleric => "leather",
        TalismanKind.Bard or TalismanKind.Beastmaster or TalismanKind.Shapeshifter => "leather",
        TalismanKind.Archmage or TalismanKind.Summoner => "no armour (robes and cloth only)",
        _ => "any armour"
    };

    /// <summary>Archmage, Cleric and Summoner staves channel spells: casting leaves the staff in hand.</summary>
    public static bool ChannelsSpells(Mobile m) =>
        m is PlayerMobile pm && pm.Weapon is BaseStaff &&
        ShardClasses.GetClass(pm) is TalismanKind.Archmage or TalismanKind.Cleric or TalismanKind.Summoner;

    public static bool Allows(TalismanKind k, Item item) => item switch
    {
        BaseWeapon w => WeaponAllowed(k, w),
        BaseArmor a => ArmourAllowed(k, a),
        _ => true
    };

    /// <summary>From BaseWeapon / BaseArmor.CanEquip: false (with a message) when the class can't use it.</summary>
    public static bool CheckEquip(Mobile from, Item item)
    {
        if (LimitedClass(from) is not { } k || Allows(k, item))
        {
            return true;
        }

        bool weapon = item is BaseWeapon || item is BaseShield;
        from.SendMessage(0x22, $"A {k} can't use that. {k}s use {(weapon ? WeaponsText(k) : ArmourText(k))}. Type [class for more.");
        return false;
    }

    /// <summary>Anything equipped that the class can't use goes to the backpack (login, choosing a class).</summary>
    public static void Enforce(PlayerMobile pm)
    {
        if (LimitedClass(pm) is not { } k)
        {
            return;
        }

        var moved = 0;
        foreach (var item in pm.Items.ToArray())
        {
            if (item is BaseWeapon or BaseArmor && item.Parent == pm && !Allows(k, item))
            {
                pm.AddToBackpack(item);
                moved++;
            }
        }

        if (moved > 0)
        {
            pm.SendMessage(0x22, $"{moved} item{(moved == 1 ? "" : "s")} your class can't use went to your backpack. Type [class to see what a {k} can use.");
        }
    }

    public static void Configure()
    {
        CommandSystem.Register("Class", AccessLevel.Player, e =>
        {
            if (e.Mobile is PlayerMobile pm)
            {
                pm.SendGump(new ClassInfoGump(pm));
            }
        });
    }
}

/// <summary>[class: your class, what it can use and why, and the three looks.</summary>
public class ClassInfoGump : DynamicGump
{
    private readonly PlayerMobile _pm;

    public override bool Singleton => true;

    public ClassInfoGump(PlayerMobile pm) : base(80, 60) => _pm = pm;

    protected override void BuildLayout(ref DynamicGumpBuilder b)
    {
        const int w = 520;
        var cls = ShardClasses.GetClass(_pm);
        var h = cls == null ? 260 : 430;
        b.AddPage();
        b.AddBackground(0, 0, w, h, 9270);
        b.AddAlphaRegion(10, 10, w - 20, h - 20);
        b.AddHtml(20, 20, w - 40, 30,
            $"<BASEFONT COLOR=#FFD700><CENTER><BIG><B>{(cls == null ? "No Class Yet" : $"Your Class: {cls}")}</B></BIG></CENTER></BASEFONT>");

        if (cls == null)
        {
            b.AddHtml(30, 60, w - 60, 180,
                "<BASEFONT COLOR=#FFFFFF>You haven't chosen a class. Until you do, you can use <B>any weapon and any armour</B>, " +
                "and your character shows what you hold.<BR><BR>Choose a class at the Talisman Shrine. Each class has its own " +
                "look, and can only use the weapons and armour that look is drawn with.</BASEFONT>");
            return;
        }

        var k = cls.Value;
        b.AddHtml(30, 60, w - 60, 150,
            $"<BASEFONT COLOR=#FFFFFF>Your class has its own look, drawn with its own gear. To keep the look true, a {k} can only use:" +
            $"<BR><BR><BASEFONT COLOR=#FFD700>Weapons:</BASEFONT> {ClassGear.WeaponsText(k)}" +
            $"<BR><BASEFONT COLOR=#FFD700>Armour:</BASEFONT> {ClassGear.ArmourText(k)}" +
            "<BR><BR>Clothing, hats, jewellery, lanterns, instruments and gathering tools are fine for everyone. " +
            "These limits apply whichever look you choose.</BASEFONT>");

        b.AddHtml(30, 225, w - 60, 25, "<BASEFONT COLOR=#FFD700><B>Your look</B></BASEFONT>");
        var look = ShardClasses.CurrentLook(_pm);
        Row(ref b, 255, 1, look == ShardClasses.Look.Class, $"Class look", $"the {k} model");
        Row(ref b, 290, 2, look == ShardClasses.Look.Preclass, "Pre-class look", "the starting model, showing the weapon you hold");
        Row(ref b, 325, 3, look == ShardClasses.Look.Gear, "Gear look", "the classic body, showing all your worn gear");
        b.AddHtml(30, 370, w - 60, 40,
            "<BASEFONT COLOR=#AAAAAA>Also: type [classlook or [preclass.</BASEFONT>");
    }

    private static void Row(ref DynamicGumpBuilder b, int y, int id, bool on, string name, string what)
    {
        b.AddButton(30, y, on ? 4006 : 4005, 4007, id);
        b.AddHtml(65, y + 2, 420, 25,
            $"<BASEFONT COLOR={(on ? "#7CFC00" : "#FFFFFF")}><B>{name}</B>{(on ? " (current)" : "")}: {what}</BASEFONT>");
    }

    public override void OnResponse(NetState state, in RelayInfo info)
    {
        var look = info.ButtonID switch
        {
            1 => ShardClasses.Look.Class,
            2 => ShardClasses.Look.Preclass,
            3 => ShardClasses.Look.Gear,
            _ => (ShardClasses.Look?)null
        };

        if (look != null)
        {
            ShardClasses.SetLook(_pm, look.Value);
            _pm.SendGump(new ClassInfoGump(_pm));
        }
    }
}
