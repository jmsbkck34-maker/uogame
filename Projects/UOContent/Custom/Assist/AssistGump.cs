using System;
using Server.Gumps;
using Server.Mobiles;
using Server.Network;

namespace Server.Custom.Assist;

/// <summary>
/// Shard custom: the assist bar ([assist). Tabs of one-click actions; the Auto tab has the on/off switches
/// (green = on). Every button shows its hotkey: "[a key" (bind it with a ClassicUO macro: Say).
/// </summary>
public class AssistBarGump : DynamicGump
{
    private static readonly AssistToggle[] _toggles =
    {
        AssistToggle.Bandage, AssistToggle.Potions, AssistToggle.Loot, AssistToggle.Gather, AssistToggle.Craft,
        AssistToggle.Train, AssistToggle.Attack
    };

    private static readonly string[] _toggleKeys =
        { "autobandage", "autopotions", "autoloot", "autogather", "autocraft", "train", "autoattack" };

    private readonly PlayerMobile _pm;
    private readonly int _tab;

    public override bool Singleton => true;

    public AssistBarGump(PlayerMobile pm, int tab = -1) : base(20, 120)
    {
        _pm = pm;
        var s = AssistSystem.Get(pm);
        _tab = tab >= 0 ? tab : s.LastTab;
        s.LastTab = _tab;
    }

    protected override void BuildLayout(ref DynamicGumpBuilder b)
    {
        var s = AssistSystem.Get(_pm);
        var tabName = AssistActions.Tabs[_tab];
        const int width = 280; // fits a column of the game frame

        // Rows for this tab, to size the window.
        var rows = tabName switch
        {
            "Auto"  => _toggles.Length,
            "Train" => AssistSystem.TrainableSkills.Length / 2 + 2,
            "Keys"  => (AssistActions.All.Count + _toggleKeys.Length) / 2 + 4,
            _       => AssistActions.All.FindAll(a => a.Tab == tabName).Count
        };
        var height = 88 + rows * 20;

        b.AddPage();
        b.AddBackground(0, 0, width, height, 9270);
        b.AddAlphaRegion(8, 8, width - 16, height - 16);
        b.AddHtml(15, 12, 200, 20, "<BASEFONT COLOR=#FFD700><B>Assist</B></BASEFONT>");
        b.AddButton(width - 40, 12, 0xFAB, 0xFAD, 100); // settings

        // Tabs: two rows.
        for (var i = 0; i < AssistActions.Tabs.Length; i++)
        {
            var x = 12 + i % 5 * 52;
            var y = 34 + i / 5 * 20;
            var on = i == _tab;
            b.AddButton(x, y + 2, on ? 0x939 : 0x938, 0x939, 200 + i);
            b.AddHtml(x + 13, y, 40, 18,
                $"<BASEFONT COLOR={(on ? "#FFD700" : "#BBBBBB")}>{AssistActions.Tabs[i]}</BASEFONT>");
        }

        var row = 80;
        switch (tabName)
        {
            case "Auto":
                {
                    for (var i = 0; i < _toggles.Length; i++)
                    {
                        var on = (s.On & _toggles[i]) != 0;
                        b.AddButton(12, row, on ? 0x2C88 : 0x2C92, 0x2C89, 1 + i);
                        b.AddHtml(38, row + 1, 150, 20,
                            $"<BASEFONT COLOR={(on ? "#66FF66" : "#BBBBBB")}>{AssistSystem.Label(_toggles[i], s)}</BASEFONT>");
                        b.AddHtml(188, row + 1, 85, 20, $"<BASEFONT COLOR=#777777>[a {_toggleKeys[i]}</BASEFONT>");
                        row += 20;
                    }

                    break;
                }
            case "Train":
                {
                    var on = (s.On & AssistToggle.Train) != 0;
                    b.AddButton(12, row, on ? 0x2C88 : 0x2C92, 0x2C89, 1 + Array.IndexOf(_toggles, AssistToggle.Train));
                    b.AddHtml(38, row + 1, 235, 20,
                        $"<BASEFONT COLOR={(on ? "#66FF66" : "#BBBBBB")}>Training {SkillInfo.Table[(int)s.TrainSkill].Name} " +
                        $"({_pm.Skills[s.TrainSkill].Base:0.0})  <BASEFONT COLOR=#777777>[a train</BASEFONT></BASEFONT>");
                    row += 24;
                    for (var i = 0; i < AssistSystem.TrainableSkills.Length; i++)
                    {
                        var sk = AssistSystem.TrainableSkills[i];
                        var x = 12 + i % 2 * 130;
                        var y = row + i / 2 * 20;
                        var picked = sk == s.TrainSkill;
                        b.AddButton(x, y + 2, picked ? 0x939 : 0x938, 0x939, 300 + i);
                        b.AddHtml(x + 16, y, 112, 20,
                            $"<BASEFONT COLOR={(picked ? "#FFD700" : "#FFFFFF")}>{SkillInfo.Table[(int)sk].Name} {_pm.Skills[sk].Base:0}</BASEFONT>");
                    }

                    break;
                }
            case "Keys":
                {
                    b.AddHtml(12, row, width - 24, 54,
                        "<BASEFONT COLOR=#AAAAAA>Hotkeys: ClassicUO Options > Macros > add a macro, press a key, action <B>Say</B>, " +
                        "text <B>[a attack</B> (or any key below).</BASEFONT>");
                    row += 56;
                    var keys = new System.Collections.Generic.List<string>(_toggleKeys);
                    foreach (var a in AssistActions.All)
                    {
                        keys.Add(a.Key);
                    }

                    for (var i = 0; i < keys.Count; i++)
                    {
                        b.AddHtml(12 + i % 2 * 130, row + i / 2 * 18, 128, 18, $"<BASEFONT COLOR=#FFFFFF>[a {keys[i]}</BASEFONT>");
                    }

                    break;
                }
            default:
                {
                    for (var i = 0; i < AssistActions.All.Count; i++)
                    {
                        var a = AssistActions.All[i];
                        if (a.Tab != tabName)
                        {
                            continue;
                        }

                        b.AddButton(12, row, 0xFA5, 0xFA7, 1000 + i);
                        b.AddHtml(45, row + 1, 145, 20, $"<BASEFONT COLOR=#FFFFFF>{a.Label}</BASEFONT>");
                        b.AddHtml(190, row + 1, 85, 20, $"<BASEFONT COLOR=#777777>[a {a.Key}</BASEFONT>");
                        row += 20;
                    }

                    break;
                }
        }
    }

    public override void OnResponse(NetState state, in RelayInfo info)
    {
        var id = info.ButtonID;
        var s = AssistSystem.Get(_pm);
        if (id == 0)
        {
            s.OpenAtLogin = false; // closed: don't reopen at login
            return;
        }

        var tab = _tab;
        if (id >= 1 && id <= _toggles.Length)
        {
            AssistSystem.Toggle(_pm, _toggles[id - 1]);
        }
        else if (id == 100)
        {
            _pm.SendGump(new AssistSettingsGump(_pm));
        }
        else if (id >= 200 && id < 200 + AssistActions.Tabs.Length)
        {
            tab = id - 200;
        }
        else if (id >= 300 && id < 300 + AssistSystem.TrainableSkills.Length)
        {
            s.TrainSkill = AssistSystem.TrainableSkills[id - 300];
        }
        else if (id >= 1000 && id < 1000 + AssistActions.All.Count)
        {
            AssistActions.Run(_pm, AssistActions.All[id - 1000]);
        }

        _pm.SendGump(new AssistBarGump(_pm, tab));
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
        const int height = 356;

        b.AddPage();
        b.AddBackground(0, 0, width, height, 9270);
        b.AddAlphaRegion(8, 8, width - 16, height - 16);
        b.AddHtml(15, 12, width - 30, 20, "<BASEFONT COLOR=#FFD700><B>Assist settings</B></BASEFONT>");

        var y = 42;
        Row(ref b, ref y, 1, $"Bandage below {s.BandageAt}% hit points");
        Row(ref b, ref y, 2, $"Bandage pets too: {(s.BandagePets ? "yes" : "no")}");
        Row(ref b, ref y, 5, $"Bandage countdown over my head: {(s.BandageTimer ? "on" : "off")}");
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
            case 5: s.BandageTimer = !s.BandageTimer; break;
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
