using System;
using System.Collections.Generic;
using Server.Gumps;
using Server.Mobiles;
using Server.Network;

namespace Server.Custom.Classes;

/// <summary>
/// Shard custom: [myskills, the shard's skill window. Two pages: <b>Combat</b> (every skill that counts
/// toward the 700 cap) and <b>Profession</b> (crafting and gathering, their own 300 cap). Shows each skill's
/// value and cap, lets you set its lock (up / down / locked) and use skills that can be used.
/// </summary>
public static class SkillBook
{
    public static void Configure()
    {
        CommandSystem.Register("MySkills", AccessLevel.Player, e =>
        {
            if (e.Mobile is PlayerMobile pm)
            {
                pm.SendGump(new SkillBookGump(pm, false));
            }
        });
    }

    /// <summary>Skills of this era in one pool, sorted by name.</summary>
    public static List<SkillName> SkillsIn(bool profession)
    {
        var list = new List<SkillName>();
        foreach (SkillName s in Enum.GetValues(typeof(SkillName)))
        {
            if (Trades.IsTrade(s) == profession && InEra(s))
            {
                list.Add(s);
            }
        }

        list.Sort((a, b) => string.CompareOrdinal(SkillInfo.Table[(int)a].Name, SkillInfo.Table[(int)b].Name));
        return list;
    }

    private static bool InEra(SkillName s) => s switch
    {
        SkillName.Necromancy or SkillName.Focus or SkillName.Chivalry => Core.AOS,
        SkillName.Bushido or SkillName.Ninjitsu                         => Core.SE,
        SkillName.Spellweaving                                          => Core.ML,
        SkillName.Mysticism or SkillName.Imbuing or SkillName.Throwing  => Core.SA,
        _                                                               => true
    };
}

public class SkillBookGump : DynamicGump
{
    private const int RowHeight = 22;
    private const int PerColumn = 18;

    private readonly PlayerMobile _pm;
    private readonly bool _profession;

    public override bool Singleton => true;

    public SkillBookGump(PlayerMobile pm, bool profession) : base(60, 40)
    {
        _pm = pm;
        _profession = profession;
    }

    protected override void BuildLayout(ref DynamicGumpBuilder b)
    {
        var skills = SkillBook.SkillsIn(_profession);
        var columns = (skills.Count + PerColumn - 1) / PerColumn;
        var rows = Math.Min(PerColumn, skills.Count);
        var width = Math.Max(460, 40 + columns * 330);
        var height = 150 + rows * RowHeight;

        var combatTotal = Trades.CountedTotal(_pm.Skills) / 10.0;
        var combatCap = _pm.Skills.Cap / 10.0;
        var profTotal = Trades.TradeTotal(_pm.Skills) / 10.0;
        var profCap = Trades.ProfessionCap / 10.0;

        b.AddPage();
        b.AddBackground(0, 0, width, height, 9270);
        b.AddAlphaRegion(10, 10, width - 20, height - 20);

        // Tabs
        b.AddButton(20, 18, _profession ? 4005 : 4006, 4007, 1);
        b.AddHtml(55, 18, 200, 22,
            $"<BASEFONT COLOR={(_profession ? "#AAAAAA" : "#FFD700")}><BIG><B>Combat</B></BIG>  {combatTotal:0.0} / {combatCap:0}</BASEFONT>");
        b.AddButton(260, 18, _profession ? 4006 : 4005, 4007, 2);
        b.AddHtml(295, 18, 220, 22,
            $"<BASEFONT COLOR={(_profession ? "#FFD700" : "#AAAAAA")}><BIG><B>Profession</B></BIG>  {profTotal:0.0} / {profCap:0}</BASEFONT>");

        b.AddHtml(20, 48, width - 40, 36, _profession
            ? "<BASEFONT COLOR=#AAAAAA>Crafting and gathering. These share their own cap and never lower your combat skills. " +
              "[profession shows your crafting profession perks.</BASEFONT>"
            : "<BASEFONT COLOR=#AAAAAA>Everything else counts toward your combat cap. Arrows set a skill to rise, fall or stay " +
              "locked; a skill set to fall makes room for others in the same group.</BASEFONT>");

        // Column headers
        for (var c = 0; c < columns; c++)
        {
            var x = 20 + c * 330;
            b.AddHtml(x + 48, 88, 150, 20, "<BASEFONT COLOR=#FFD700>Skill</BASEFONT>");
            b.AddHtml(x + 200, 88, 110, 20, "<BASEFONT COLOR=#FFD700>Value / cap</BASEFONT>");
        }

        for (var i = 0; i < skills.Count; i++)
        {
            var name = skills[i];
            var skill = _pm.Skills[name];
            var x = 20 + i / PerColumn * 330;
            var y = 110 + i % PerColumn * RowHeight;

            // Lock: up arrow, down arrow, padlock. Click to cycle.
            var lockArt = skill.Lock switch
            {
                SkillLock.Up   => 0x983,
                SkillLock.Down => 0x985,
                _              => 0x82C
            };
            b.AddButton(x, y + 3, lockArt, lockArt, 1000 + (int)name);

            // Skills you can use get a button.
            if (SkillInfo.Table[(int)name].Callback != null)
            {
                b.AddButton(x + 20, y + 3, 0x837, 0x838, 2000 + (int)name);
            }

            var color = skill.Base >= skill.Cap ? "#00FF00" : skill.Base > 0 ? "#FFFFFF" : "#888888";
            b.AddHtml(x + 48, y, 150, 20, $"<BASEFONT COLOR={color}>{skill.Name}</BASEFONT>");
            var shown = Math.Abs(skill.Value - skill.Base) > 0.05 ? $"{skill.Value:0.0} ({skill.Base:0.0})" : $"{skill.Base:0.0}";
            b.AddHtml(x + 200, y, 120, 20, $"<BASEFONT COLOR={color}>{shown} / {skill.Cap:0}</BASEFONT>");
        }
    }

    public override void OnResponse(NetState state, in RelayInfo info)
    {
        var id = info.ButtonID;
        if (id == 0)
        {
            return;
        }

        var profession = _profession;
        if (id == 1)
        {
            profession = false;
        }
        else if (id == 2)
        {
            profession = true;
        }
        else if (id >= 1000 && id < 1000 + _pm.Skills.Length)
        {
            var skill = _pm.Skills[id - 1000];
            var next = skill.Lock switch
            {
                SkillLock.Up   => SkillLock.Down,
                SkillLock.Down => SkillLock.Locked,
                _              => SkillLock.Up
            };
            skill.SetLockNoRelay(next);
            skill.Update(); // tells the client's own skill window too
        }
        else if (id >= 2000 && id < 2000 + _pm.Skills.Length)
        {
            Server.Skills.UseSkill(_pm, id - 2000);
        }

        _pm.SendGump(new SkillBookGump(_pm, profession));
    }
}
