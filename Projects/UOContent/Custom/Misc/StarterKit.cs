using System;
using ModernUO.Serialization;
using Server.Gumps;
using Server.Items;
using Server.Mobiles;
using Server.Network;

namespace Server.Custom.Misc;

/// <summary>
/// Shard custom: what a new character starts with (called from CharacterCreation after the profession is applied).
/// - Stats by the starting choice: mages 40/10/40, everyone else 40/40/10. (A custom skill set counts as a mage
///   when it includes Magery.)
/// - An empty backpack, then: an armour ticket (pick leather, studded, chainmail or plate), 30 of each reagent,
///   a spellbook with every first- to third-circle spell, 50 bandages, and one weapon for the weapon skill they picked
///   (Swordsmanship: broadsword, Mace Fighting: mace, Fencing: kryss, Archery: bow and arrows). No weapon skill, no
///   weapon. Clothes, hair and the bank stay as they are.
/// </summary>
public static class StarterKit
{
    public static void Apply(Mobile m, string profession, (SkillName, byte)[] skills)
    {
        if (m is not PlayerMobile pm || pm.AccessLevel > AccessLevel.Player)
        {
            return;
        }

        var mage = string.Equals(profession, "mage", StringComparison.OrdinalIgnoreCase) ||
                   profession == null && Has(skills, SkillName.Magery);
        if (mage)
        {
            pm.InitStats(40, 10, 40);
        }
        else
        {
            pm.InitStats(40, 40, 10);
        }

        // Five starting skills at 50 for the path (the creation screen can only send a few): fighters get their weapon
        // skill, Tactics, Anatomy, Healing and Magic Resist; mages Magery, Evaluating Intelligence, Meditation, Magic
        // Resist and Wrestling.
        var weaponSkill = WeaponSkillFor(skills) ?? SkillName.Wrestling;
        var start = mage
            ? new[] { SkillName.Magery, SkillName.EvalInt, SkillName.Meditation, SkillName.MagicResist, SkillName.Wrestling }
            : new[] { weaponSkill, SkillName.Tactics, SkillName.Anatomy, SkillName.Healing, SkillName.MagicResist };
        foreach (var s in start)
        {
            if (pm.Skills[s].Base < 50)
            {
                pm.Skills[s].Base = 50;
            }
        }

        // Out with the stock starting things and the profession's gear (clothes stay).
        if (pm.Backpack is { } pack)
        {
            foreach (var item in pack.Items.ToArray())
            {
                item.Delete();
            }
        }

        foreach (var item in pm.Items.ToArray())
        {
            if (item is BaseWeapon or BaseArmor or BaseShield or Spellbook or BaseInstrument)
            {
                item.Delete();
            }
        }

        pm.AddToBackpack(new ArmourChoiceTicket());

        var regs = new Bag { Name = "a bag of reagents" };
        foreach (var r in new Item[]
                 {
                     new BlackPearl(30), new Bloodmoss(30), new Garlic(30), new Ginseng(30),
                     new MandrakeRoot(30), new Nightshade(30), new SulfurousAsh(30), new SpidersSilk(30)
                 })
        {
            regs.DropItem(r);
        }

        pm.AddToBackpack(regs);
        pm.AddToBackpack(new Spellbook(0xFFFFFFul) { LootType = LootType.Blessed }); // circles 1 to 3
        pm.AddToBackpack(new Bandage(50)); // everyone can heal themselves from the start

        var weapon = WeaponFor(skills);
        if (weapon != null)
        {
            pm.AddToBackpack(weapon);
            if (weapon is Bow)
            {
                pm.AddToBackpack(new Arrow(100));
            }
        }
    }

    private static bool Has((SkillName, byte)[] skills, SkillName s)
    {
        if (skills == null)
        {
            return false;
        }

        foreach (var (name, value) in skills)
        {
            if (name == s && value > 0)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The weapon for the highest weapon skill they started with.</summary>
    private static SkillName? WeaponSkillFor((SkillName, byte)[] skills)
    {
        SkillName? best = null;
        var bestValue = 0;
        foreach (var (name, value) in skills ?? Array.Empty<(SkillName, byte)>())
        {
            if (name is SkillName.Swords or SkillName.Macing or SkillName.Fencing or SkillName.Archery && value > bestValue)
            {
                best = name;
                bestValue = value;
            }
        }

        return best;
    }

    private static BaseWeapon WeaponFor((SkillName, byte)[] skills)
    {
        if (skills == null)
        {
            return null;
        }

        var best = (SkillName)(-1);
        var bestValue = 0;
        foreach (var (name, value) in skills)
        {
            if (name is SkillName.Swords or SkillName.Macing or SkillName.Fencing or SkillName.Archery && value > bestValue)
            {
                best = name;
                bestValue = value;
            }
        }

        return best switch
        {
            SkillName.Swords  => new Broadsword(),
            SkillName.Macing  => new Mace(),
            SkillName.Fencing => new Kryss(),
            SkillName.Archery => new Bow(),
            _                 => null
        };
    }
}

/// <summary>A new character's ticket: double-click it to choose one set of armour (leather, studded, chainmail or plate).</summary>
[SerializationGenerator(0, false)]
public partial class ArmourChoiceTicket : Item
{
    [Constructible]
    public ArmourChoiceTicket() : base(0x14EF)
    {
        Name = "an armour ticket";
        Hue = 0x481;
        LootType = LootType.Blessed;
    }

    public override double DefaultWeight => 1.0;

    public override void GetProperties(IPropertyList list)
    {
        base.GetProperties(list);
        list.Add(1060847, $"{"Double-click to choose"}\t{"a set of armour"}"); // ~1_val~ ~2_val~
    }

    public override void OnDoubleClick(Mobile from)
    {
        if (!IsChildOf(from.Backpack))
        {
            from.SendLocalizedMessage(1042001); // That must be in your pack for you to use it.
            return;
        }

        from.SendGump(new ArmourChoiceGump(this));
    }

    /// <summary>The pieces of each set (the game's four armour types; the female chest for women).</summary>
    public static Item[] Set(int choice, bool female) => choice switch
    {
        1 => [new LeatherCap(), new LeatherGorget(), female ? new FemaleLeatherChest() : new LeatherChest(), new LeatherArms(), new LeatherGloves(), new LeatherLegs()],
        2 => [new LeatherCap(), new StuddedGorget(), female ? new FemaleStuddedChest() : new StuddedChest(), new StuddedArms(), new StuddedGloves(), new StuddedLegs()],
        3 => [new ChainCoif(), new ChainChest(), new RingmailArms(), new RingmailGloves(), new ChainLegs()],
        4 => [new PlateHelm(), new PlateGorget(), female ? new FemalePlateChest() : new PlateChest(), new PlateArms(), new PlateGloves(), new PlateLegs()],
        _ => null
    };

    public static string SetName(int choice) => choice switch
    {
        1 => "Leather", 2 => "Studded leather", 3 => "Chainmail", 4 => "Plate", _ => ""
    };
}

public class ArmourChoiceGump : DynamicGump
{
    private readonly ArmourChoiceTicket _ticket;

    public override bool Singleton => true;

    public ArmourChoiceGump(ArmourChoiceTicket ticket) : base(80, 60) => _ticket = ticket;

    protected override void BuildLayout(ref DynamicGumpBuilder b)
    {
        b.AddPage();
        b.AddBackground(0, 0, 420, 330, 9270);
        b.AddAlphaRegion(10, 10, 400, 310);
        b.AddHtml(20, 20, 380, 26, "<BASEFONT COLOR=#FFD700><CENTER><BIG><B>Choose Your Armour</B></BIG></CENTER></BASEFONT>");
        b.AddHtml(30, 52, 360, 46,
            "<BASEFONT COLOR=#FFFFFF>Pick one full set. Lighter armour is easy to move and cast in; heavier armour " +
            "protects more but needs more strength.</BASEFONT>");

        string[] notes =
        [
            "Light and quiet. Good for mages and archers.",
            "Leather with steel studs: a little tougher.",
            "Rings of steel: solid protection.",
            "Full steel plate: the most protection, the most weight."
        ];

        for (var i = 1; i <= 4; i++)
        {
            var y = 100 + (i - 1) * 46;
            b.AddButton(30, y + 4, 4005, 4007, i);
            b.AddHtml(65, y, 330, 22, $"<BASEFONT COLOR=#FFFFFF><B>{ArmourChoiceTicket.SetName(i)}</B></BASEFONT>");
            b.AddHtml(65, y + 20, 330, 22, $"<BASEFONT COLOR=#C0C0C0>{notes[i - 1]}</BASEFONT>");
        }

        b.AddButton(30, 290, 4017, 4019, 0);
        b.AddHtml(65, 292, 200, 22, "<BASEFONT COLOR=#FFFFFF>Not now</BASEFONT>");
    }

    public override void OnResponse(NetState state, in RelayInfo info)
    {
        var from = state.Mobile;
        var id = info.ButtonID;
        if (from == null || id is < 1 or > 4 || _ticket.Deleted || !_ticket.IsChildOf(from.Backpack))
        {
            return;
        }

        var set = ArmourChoiceTicket.Set(id, from.Female);
        var bag = new Bag { Name = $"{ArmourChoiceTicket.SetName(id).ToLowerInvariant()} armour" };
        foreach (var piece in set)
        {
            bag.DropItem(piece);
        }

        from.AddToBackpack(bag);
        _ticket.Delete();
        from.SendMessage(0x3F, $"Your {ArmourChoiceTicket.SetName(id).ToLowerInvariant()} armour is in your backpack.");
    }
}
