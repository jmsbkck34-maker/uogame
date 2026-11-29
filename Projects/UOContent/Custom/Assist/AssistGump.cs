using System;
using Server.Gumps;
using Server.Mobiles;
using Server.Network;

namespace Server.Custom.Assist;

/// <summary>Shard custom: the assist bar ([assist). Green = on, grey = off; click to switch.</summary>
public class AssistBarGump : DynamicGump
{
    private static readonly AssistToggle[] _toggles =
    {
        AssistToggle.Bandage, AssistToggle.Potions, AssistToggle.Loot, AssistToggle.Gather, AssistToggle.Craft,
        AssistToggle.Train
    };

    private readonly PlayerMobile _pm;

    public override bool Singleton => true;

    public AssistBarGump(PlayerMobile pm) : base(20, 120) => _pm = pm;

    protected override void BuildLayout(ref DynamicGumpBuilder b)
    {
        var s = AssistSystem.Get(_pm);
        const int width = 250;
        var height = 74 + _toggles.Length * 24 + 7 * 22;

        b.AddPage();
        b.AddBackground(0, 0, width, height, 9270);
        b.AddAlphaRegion(8, 8, width - 16, height - 16);
        b.AddHtml(15, 12, width - 70, 20, "<BASEFONT COLOR=#FFD700><B>Assist</B></BASEFONT>");
        b.AddButton(width - 52, 12, 0xFAB, 0xFAD, 100); // settings

        var y = 38;
        for (var i = 0; i < _toggles.Length; i++)
        {
            var t = _toggles[i];
            var on = (s.On & t) != 0;
            b.AddButton(15, y, on ? 0x2C88 : 0x2C92, 0x2C89, 1 + i); // green / grey gem
            b.AddHtml(42, y + 1, width - 55, 20,
                $"<BASEFONT COLOR={(on ? "#66FF66" : "#BBBBBB")}>{AssistSystem.Label(t, s)}</BASEFONT>");
            y += 24;
        }

        y += 6;
        b.AddImageTiled(15, y, width - 30, 2, 0x2393);
        y += 8;

        Action(ref b, ref y, 20, "Bandage now");
        Action(ref b, ref y, 21, "Pets: guard me");
        Action(ref b, ref y, 22, "Pets: attack my target");
        Action(ref b, ref y, 23, "Pets: follow me");

        b.AddButton(15, y, 0xFA5, 0xFA7, 24);
        b.AddHtml(48, y + 1, 100, 20, "<BASEFONT COLOR=#FFFFFF>Wear outfit 1</BASEFONT>");
        b.AddButton(150, y, 0xFAB, 0xFAD, 25);
        b.AddHtml(183, y + 1, 60, 20, "<BASEFONT COLOR=#AAAAAA>Save</BASEFONT>");
        y += 22;
        b.AddButton(15, y, 0xFA5, 0xFA7, 26);
        b.AddHtml(48, y + 1, 100, 20, "<BASEFONT COLOR=#FFFFFF>Wear outfit 2</BASEFONT>");
        b.AddButton(150, y, 0xFAB, 0xFAD, 27);
        b.AddHtml(183, y + 1, 60, 20, "<BASEFONT COLOR=#AAAAAA>Save</BASEFONT>");
    }

    private static void Action(ref DynamicGumpBuilder b, ref int y, int id, string text)
    {
        b.AddButton(15, y, 0xFA5, 0xFA7, id);
        b.AddHtml(48, y + 1, 190, 20, $"<BASEFONT COLOR=#FFFFFF>{text}</BASEFONT>");
        y += 22;
    }

    public override void OnResponse(NetState state, in RelayInfo info)
    {
        var id = info.ButtonID;
        if (id == 0)
        {
            AssistSystem.Get(_pm).OpenAtLogin = false; // closed: don't reopen at login
            return;
        }

        if (id >= 1 && id <= _toggles.Length)
        {
            AssistSystem.Toggle(_pm, _toggles[id - 1]);
        }
        else if (id == 100)
        {
            _pm.SendGump(new AssistSettingsGump(_pm));
        }
        else
        {
            switch (id)
            {
                case 20: AssistSystem.BandageNow(_pm, false); break;
                case 21: AssistSystem.PetOrder(_pm, OrderType.Guard); break;
                case 22: AssistSystem.PetOrder(_pm, OrderType.Attack); break;
                case 23: AssistSystem.PetOrder(_pm, OrderType.Follow); break;
                case 24: AssistSystem.WearOutfit(_pm, 0); break;
                case 25: AssistSystem.SaveOutfit(_pm, 0); break;
                case 26: AssistSystem.WearOutfit(_pm, 1); break;
                case 27: AssistSystem.SaveOutfit(_pm, 1); break;
            }
        }

        _pm.SendGump(new AssistBarGump(_pm));
    }
}

/// <summary>Shard custom: assist settings (thresholds, what to loot, which skill to train).</summary>
public class AssistSettingsGump : DynamicGump
{
    private readonly PlayerMobile _pm;

    public override bool Singleton => true;

    public AssistSettingsGump(PlayerMobile pm) : base(280, 120) => _pm = pm;

    protected override void BuildLayout(ref DynamicGumpBuilder b)
    {
        var s = AssistSystem.Get(_pm);
        const int width = 320;
        const int height = 330;

        b.AddPage();
        b.AddBackground(0, 0, width, height, 9270);
        b.AddAlphaRegion(8, 8, width - 16, height - 16);
        b.AddHtml(15, 12, width - 30, 20, "<BASEFONT COLOR=#FFD700><B>Assist settings</B></BASEFONT>");

        var y = 42;
        Row(ref b, ref y, 1, $"Bandage below {s.BandageAt}% hit points");
        Row(ref b, ref y, 2, $"Bandage pets too: {(s.BandagePets ? "yes" : "no")}");
        Row(ref b, ref y, 3, $"Heal potion below {s.HealPotionAt}% (cure when poisoned, refresh when tired)");
        y += 6;
        b.AddHtml(15, y, width - 30, 20, "<BASEFONT COLOR=#FFD700>Auto-loot takes</BASEFONT>");
        y += 22;
        Check(ref b, ref y, 10, "Gold", (s.Loot & LootKind.Gold) != 0);
        Check(ref b, ref y, 11, "Gems", (s.Loot & LootKind.Gems) != 0);
        Check(ref b, ref y, 12, "Reagents", (s.Loot & LootKind.Reagents) != 0);
        Check(ref b, ref y, 13, "Magic items (weapons, armor, jewelry, wands, scrolls)", (s.Loot & LootKind.Magic) != 0);
        y += 6;
        Row(ref b, ref y, 4, $"Skill to train: {SkillInfo.Table[(int)s.TrainSkill].Name}");
        b.AddHtml(15, y, width - 30, 40,
            "<BASEFONT COLOR=#AAAAAA>Click a line to change it. Trainable here: skills you use without a target.</BASEFONT>");
    }

    private static void Row(ref DynamicGumpBuilder b, ref int y, int id, string text)
    {
        b.AddButton(15, y, 0xFA5, 0xFA7, id);
        b.AddHtml(48, y + 1, 255, 40, $"<BASEFONT COLOR=#FFFFFF>{text}</BASEFONT>");
        y += text.Length > 40 ? 38 : 24;
    }

    private static void Check(ref DynamicGumpBuilder b, ref int y, int id, string text, bool on)
    {
        b.AddButton(15, y, on ? 0x2C88 : 0x2C92, 0x2C89, id);
        b.AddHtml(42, y + 1, 265, 20, $"<BASEFONT COLOR={(on ? "#66FF66" : "#BBBBBB")}>{text}</BASEFONT>");
        y += 22;
    }

    public override void OnResponse(NetState state, in RelayInfo info)
    {
        var s = AssistSystem.Get(_pm);
        switch (info.ButtonID)
        {
            case 0: return;
            case 1: s.BandageAt = Next(AssistSystem.BandageSteps, s.BandageAt); break;
            case 2: s.BandagePets = !s.BandagePets; break;
            case 3: s.HealPotionAt = Next(AssistSystem.PotionSteps, s.HealPotionAt); break;
            case 4:
                {
                    var i = Array.IndexOf(AssistSystem.TrainableSkills, s.TrainSkill);
                    s.TrainSkill = AssistSystem.TrainableSkills[(i + 1) % AssistSystem.TrainableSkills.Length];
                    break;
                }
            case 10: s.Loot ^= LootKind.Gold; break;
            case 11: s.Loot ^= LootKind.Gems; break;
            case 12: s.Loot ^= LootKind.Reagents; break;
            case 13: s.Loot ^= LootKind.Magic; break;
        }

        _pm.SendGump(new AssistSettingsGump(_pm));
        if (_pm.HasGump<AssistBarGump>())
        {
            _pm.SendGump(new AssistBarGump(_pm)); // labels show the thresholds
        }
    }

    private static int Next(int[] steps, int current)
    {
        var i = Array.IndexOf(steps, current);
        return steps[(i + 1) % steps.Length];
    }
}
