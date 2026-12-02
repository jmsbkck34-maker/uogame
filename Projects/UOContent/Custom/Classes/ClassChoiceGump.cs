using System;
using System.Collections.Generic;
using Server.Custom.Talismans;
using Server.Gumps;
using Server.Mobiles;
using Server.Network;

namespace Server.Custom.Classes;

/// <summary>
/// Shard custom: choose your class. Page 1 lists the classes; page 2 shows one class with its
/// suggested skills (click a skill to swap it); page 3 picks a replacement skill; page 4 confirms,
/// because the choice is permanent.
/// </summary>
public class ClassChoiceGump : DynamicGump
{
    private enum Page { List, Detail, PickSkill, Confirm }

    private const int PerPickPage = 30;

    private readonly PlayerMobile _pm;
    private readonly IEntity _anchor;
    private readonly Page _page;
    private readonly TalismanKind _kind;
    private readonly SkillName[] _skills;
    private readonly int _slot;
    private readonly int _pickPage;

    public override bool Singleton => true;

    public ClassChoiceGump(PlayerMobile pm, IEntity anchor) : this(pm, anchor, Page.List, TalismanKind.Archmage, null, 0, 0)
    {
    }

    private ClassChoiceGump(PlayerMobile pm, IEntity anchor, Page page, TalismanKind kind, SkillName[] skills, int slot, int pickPage)
        : base(60, 40)
    {
        _pm = pm;
        _anchor = anchor;
        _page = page;
        _kind = kind;
        _skills = skills ?? ShardClasses.Suggested(kind);
        _slot = slot;
        _pickPage = pickPage;
    }

    private ClassChoiceGump With(Page page, TalismanKind? kind = null, SkillName[] skills = null, int? slot = null, int? pickPage = null) =>
        new(_pm, _anchor, page, kind ?? _kind, skills ?? _skills, slot ?? _slot, pickPage ?? _pickPage);

    protected override void BuildLayout(ref DynamicGumpBuilder builder)
    {
        switch (_page)
        {
            case Page.List:      BuildList(ref builder); break;
            case Page.Detail:    BuildDetail(ref builder); break;
            case Page.PickSkill: BuildPick(ref builder); break;
            default:             BuildConfirm(ref builder); break;
        }
    }

    private static void Frame(ref DynamicGumpBuilder b, int width, int height, string title)
    {
        b.AddPage();
        b.AddBackground(0, 0, width, height, 9270);
        b.AddAlphaRegion(10, 10, width - 20, height - 20);
        b.AddHtml(20, 20, width - 40, 30, $"<BASEFONT COLOR=#FFD700><CENTER><BIG><B>{title}</B></BIG></CENTER></BASEFONT>");
    }

    private void BuildList(ref DynamicGumpBuilder b)
    {
        var classes = Array.FindAll(TalismanDefs.Talismans, c => ShardClasses.IsSelectable(c.Kind));
        var rows = (classes.Length + 1) / 2;
        var height = 140 + rows * 62;
        Frame(ref b, 720, height, "Choose Your Class");
        b.AddHtml(30, 55, 660, 60,
            "<BASEFONT COLOR=#FFFFFF>Your class is a sliver of Mondain's shattered Gem, bound to you. It grows as you fight " +
            "and unlocks sigil abilities. <B>The choice is permanent.</B> Look at each class before you decide.</BASEFONT>");

        // Two columns: name and style here; the bonus and sigils are on each class's page.
        for (var i = 0; i < classes.Length; i++)
        {
            var t = classes[i];
            var x = 30 + i % 2 * 340;
            var y = 110 + i / 2 * 62;
            b.AddItem(x, y + 4, t.ItemId, t.Hue);
            b.AddHtml(x + 48, y, 220, 22,
                $"<BASEFONT COLOR=#FFD700><BIG>{ShardClasses.ClassName(t.Kind)}</BIG></BASEFONT>");
            b.AddHtml(x + 48, y + 22, 220, 20, $"<BASEFONT COLOR=#AAAAAA>{t.Style}</BASEFONT>");
            b.AddHtml(x + 48, y + 38, 220, 18, $"<BASEFONT COLOR=#88AAFF>{ShardClasses.LookLabel(t.Kind)}</BASEFONT>");
            b.AddButton(x + 260, y + 8, 4005, 4007, 100 + (int)t.Kind);
            b.AddHtml(x + 295, y + 10, 50, 20, "<BASEFONT COLOR=#FFFFFF>Look</BASEFONT>");
        }
    }

    private void BuildDetail(ref DynamicGumpBuilder b)
    {
        var info = TalismanDefs.Get(_kind);
        var sigils = new List<SigilInfo>();
        foreach (SigilKind s in Enum.GetValues(typeof(SigilKind)))
        {
            if (TalismanDefs.Get(s).Talisman == _kind)
            {
                sigils.Add(TalismanDefs.Get(s));
            }
        }

        var height = 240 + sigils.Count * 22 + ShardClasses.SkillSlots * 26 + 112;
        Frame(ref b, 720, height, $"The {ShardClasses.ClassName(_kind)}");
        b.AddItem(30, 55, info.ItemId, info.Hue);
        b.AddHtml(80, 55, 610, 44, $"<BASEFONT COLOR=#FFFFFF>{info.Style}. {info.Bonus}</BASEFONT>");
        b.AddHtml(80, 95, 610, 18,
            $"<BASEFONT COLOR=#88AAFF>{ShardClasses.LookLabel(_kind)}. [classlook switches to your normal body, which shows your gear.</BASEFONT>");

        b.AddHtml(80, 117, 610, 18,
            $"<BASEFONT COLOR=#FF9966>Uses only {ClassGear.WeaponsText(_kind)}; armour: {ClassGear.ArmourText(_kind)}.</BASEFONT>");

        var y = 142;
        b.AddHtml(30, y, 660, 22, "<BASEFONT COLOR=#FFD700>Sigil abilities you can unlock:</BASEFONT>");
        y += 24;
        foreach (var s in sigils)
        {
            b.AddHtml(45, y, 645, 22, $"<BASEFONT COLOR=#FFFFFF><B>{s.Name}</B>: {s.Description}</BASEFONT>");
            y += 22;
        }

        y += 12;
        b.AddHtml(30, y, 660, 22,
            $"<BASEFONT COLOR=#FFD700>Starting skills (each starts at {ShardClasses.StartSkill:0}). Click one to swap it:</BASEFONT>");
        y += 26;
        for (var i = 0; i < _skills.Length; i++)
        {
            b.AddButton(45, y, 4011, 4013, 200 + i);
            b.AddHtml(80, y + 2, 300, 22, $"<BASEFONT COLOR=#FFFFFF>{ShardClasses.SkillLabel(_skills[i])}</BASEFONT>");
            y += 26;
        }

        b.AddButton(400, y - 26 * _skills.Length, 4020, 4022, 3);
        b.AddHtml(435, y - 26 * _skills.Length + 2, 250, 22, "<BASEFONT COLOR=#AAAAAA>Reset to suggested</BASEFONT>");

        b.AddHtml(30, y + 4, 660, 22,
            "<BASEFONT COLOR=#AAAAAA>Trades (crafting) don't count toward your 700 skill cap. Learn them any time.</BASEFONT>");

        b.AddButton(30, height - 45, 4014, 4016, 1);
        b.AddHtml(65, height - 43, 150, 22, "<BASEFONT COLOR=#FFFFFF>Back</BASEFONT>");
        b.AddButton(470, height - 45, 4023, 4025, 2);
        b.AddHtml(505, height - 43, 200, 22, $"<BASEFONT COLOR=#00FF00>Become a {ShardClasses.ClassName(_kind)}</BASEFONT>");
    }

    private void BuildPick(ref DynamicGumpBuilder b)
    {
        var all = ShardClasses.Pickable();
        all.RemoveAll(s => Array.IndexOf(_skills, s) >= 0 && s != _skills[_slot]);
        var pages = Math.Max(1, (all.Count + PerPickPage - 1) / PerPickPage);
        var page = Math.Clamp(_pickPage, 0, pages - 1);

        Frame(ref b, 720, 470, $"Swap {ShardClasses.SkillLabel(_skills[_slot])} for...");
        var start = page * PerPickPage;
        for (var i = start; i < Math.Min(all.Count, start + PerPickPage); i++)
        {
            var n = i - start;
            var x = 30 + n / 10 * 225;
            var y = 65 + n % 10 * 32;
            b.AddButton(x, y, 4005, 4007, 1000 + (int)all[i]);
            b.AddHtml(x + 35, y + 2, 185, 22, $"<BASEFONT COLOR=#FFFFFF>{ShardClasses.SkillLabel(all[i])}</BASEFONT>");
        }

        if (page > 0)
        {
            b.AddButton(250, 420, 4014, 4016, 4);
            b.AddHtml(285, 422, 80, 22, "<BASEFONT COLOR=#FFFFFF>Prev</BASEFONT>");
        }

        if (page < pages - 1)
        {
            b.AddButton(380, 420, 4005, 4007, 5);
            b.AddHtml(415, 422, 80, 22, "<BASEFONT COLOR=#FFFFFF>Next</BASEFONT>");
        }

        b.AddButton(30, 420, 4017, 4019, 6);
        b.AddHtml(65, 422, 120, 22, "<BASEFONT COLOR=#FFFFFF>Cancel</BASEFONT>");
    }

    private void BuildConfirm(ref DynamicGumpBuilder b)
    {
        var names = new List<string>();
        foreach (var s in _skills)
        {
            names.Add(ShardClasses.SkillLabel(s));
        }

        Frame(ref b, 520, 260, "This Is Permanent");
        b.AddHtml(30, 60, 460, 120,
            $"<BASEFONT COLOR=#FFFFFF>You are about to become a <B>{ShardClasses.ClassName(_kind)}</B>. " +
            "Your class can never be changed, and only talismans of your class will work for you.<BR><BR>" +
            $"Starting skills: {string.Join(", ", names)}.</BASEFONT>");
        b.AddButton(30, 210, 4014, 4016, 1);
        b.AddHtml(65, 212, 150, 22, "<BASEFONT COLOR=#FFFFFF>Not yet</BASEFONT>");
        b.AddButton(300, 210, 4023, 4025, 7);
        b.AddHtml(335, 212, 170, 22, "<BASEFONT COLOR=#00FF00>I choose this path</BASEFONT>");
    }

    public override void OnResponse(NetState state, in RelayInfo info)
    {
        if (_anchor is { Deleted: true } || _anchor != null && !_pm.InRange(_anchor.Location, 5))
        {
            return;
        }

        if (ShardClasses.GetClass(_pm) != null)
        {
            _pm.SendMessage("You have already chosen your class.");
            return;
        }

        var id = info.ButtonID;
        if (id == 0)
        {
            return;
        }

        switch (_page)
        {
            case Page.List:
                if (id >= 100 && id < 100 + TalismanDefs.Talismans.Length && ShardClasses.IsSelectable((TalismanKind)(id - 100)))
                {
                    var kind = (TalismanKind)(id - 100);
                    _pm.SendGump(With(Page.Detail, kind, ShardClasses.Suggested(kind)));
                }
                break;

            case Page.Detail:
                if (id == 1)
                {
                    _pm.SendGump(new ClassChoiceGump(_pm, _anchor));
                }
                else if (id == 2)
                {
                    _pm.SendGump(With(Page.Confirm));
                }
                else if (id == 3)
                {
                    _pm.SendGump(With(Page.Detail, skills: ShardClasses.Suggested(_kind)));
                }
                else if (id >= 200 && id < 200 + _skills.Length)
                {
                    _pm.SendGump(With(Page.PickSkill, slot: id - 200, pickPage: 0));
                }
                break;

            case Page.PickSkill:
                if (id == 4 || id == 5)
                {
                    _pm.SendGump(With(Page.PickSkill, pickPage: _pickPage + (id == 5 ? 1 : -1)));
                }
                else if (id == 6)
                {
                    _pm.SendGump(With(Page.Detail));
                }
                else if (id >= 1000 && Enum.IsDefined(typeof(SkillName), id - 1000))
                {
                    var skills = (SkillName[])_skills.Clone();
                    skills[_slot] = (SkillName)(id - 1000);
                    _pm.SendGump(With(Page.Detail, skills: skills));
                }
                break;

            default:
                if (id == 1)
                {
                    _pm.SendGump(With(Page.Detail));
                }
                else if (id == 7)
                {
                    if (ShardClasses.MayChoose(_pm, out var reason))
                    {
                        ShardClasses.Choose(_pm, _kind, _skills);
                    }
                    else
                    {
                        _pm.SendMessage(0x22, reason);
                    }
                }
                break;
        }
    }
}
