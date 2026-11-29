using System;
using System.Collections.Generic;
using Server.Gumps;
using Server.Mobiles;
using Server.Network;

namespace Server.Custom.Assist;

/// <summary>Shard custom: [scripts, your saved scripts with Run / Stop / Edit / Delete.</summary>
public class ScriptListGump : DynamicGump
{
    private readonly PlayerMobile _pm;

    public override bool Singleton => true;

    public ScriptListGump(PlayerMobile pm) : base(60, 60) => _pm = pm;

    protected override void BuildLayout(ref DynamicGumpBuilder b)
    {
        var list = ShardScripts.Of(_pm);
        var running = ShardScripts.RunningName(_pm);
        const int width = 420;
        var height = 156 + Math.Max(1, list.Count) * 24;

        b.AddPage();
        b.AddBackground(0, 0, width, height, 9270);
        b.AddAlphaRegion(8, 8, width - 16, height - 16);
        b.AddHtml(15, 12, 300, 20, "<BASEFONT COLOR=#FFD700><B>Scripts</B></BASEFONT>");
        b.AddHtml(15, 34, width - 30, 36,
            "<BASEFONT COLOR=#AAAAAA>Your own macros. Hotkey any of them with a ClassicUO macro: Say <B>[run name</B> (press again to stop).</BASEFONT>");

        var y = 74;
        if (list.Count == 0)
        {
            b.AddHtml(15, y, width - 30, 20, "<BASEFONT COLOR=#BBBBBB>No scripts yet: press New, or Add examples.</BASEFONT>");
        }

        for (var i = 0; i < list.Count; i++)
        {
            var s = list[i];
            var isRunning = s.Name == running;
            b.AddHtml(15, y, 170, 20, $"<BASEFONT COLOR={(isRunning ? "#66FF66" : "#FFFFFF")}>{s.Name}{(isRunning ? " (running)" : "")}</BASEFONT>");
            b.AddButton(190, y, isRunning ? 0xFB1 : 0xFA5, isRunning ? 0xFB3 : 0xFA7, (isRunning ? 2000 : 1000) + i);
            b.AddHtml(222, y, 40, 20, $"<BASEFONT COLOR=#FFFFFF>{(isRunning ? "Stop" : "Run")}</BASEFONT>");
            b.AddButton(265, y, 0xFAB, 0xFAD, 3000 + i);
            b.AddHtml(297, y, 30, 20, "<BASEFONT COLOR=#FFFFFF>Edit</BASEFONT>");
            b.AddButton(335, y, 0xFB1, 0xFB3, 4000 + i);
            b.AddHtml(367, y, 45, 20, "<BASEFONT COLOR=#AAAAAA>Delete</BASEFONT>");
            y += 24;
        }

        y = height - 40;
        b.AddButton(15, y, 0xFA8, 0xFAA, 1);
        b.AddHtml(48, y + 1, 60, 20, "<BASEFONT COLOR=#FFFFFF>New</BASEFONT>");
        b.AddButton(110, y, 0xFA8, 0xFAA, 2);
        b.AddHtml(143, y + 1, 100, 20, "<BASEFONT COLOR=#FFFFFF>Add examples</BASEFONT>");
        b.AddButton(250, y, 0xFB7, 0xFB9, 3);
        b.AddHtml(283, y + 1, 120, 20, "<BASEFONT COLOR=#FFFFFF>Help (commands)</BASEFONT>");
        b.AddButton(15, y - 26, ScriptRecorder.IsRecording(_pm) ? 0xFB1 : 0xFA8, 0xFAA, 4);
        b.AddHtml(48, y - 25, 200, 20, ScriptRecorder.IsRecording(_pm)
            ? "<BASEFONT COLOR=#FF4444>Stop recording</BASEFONT>"
            : "<BASEFONT COLOR=#FFFFFF>Record a new script</BASEFONT>");
        b.AddButton(250, y - 26, 0xFA8, 0xFAA, 5);
        b.AddHtml(283, y - 25, 130, 20, "<BASEFONT COLOR=#FFFFFF>Import a file</BASEFONT>");
    }

    public override void OnResponse(NetState state, in RelayInfo info)
    {
        var list = ShardScripts.Of(_pm);
        var id = info.ButtonID;
        switch (id)
        {
            case 0:
                return;
            case 1:
                {
                    var s = new ShardScript { Name = UniqueName(list, "New script") };
                    list.Add(s);
                    _pm.SendGump(new ScriptEditGump(_pm, s, 0));
                    return;
                }
            case 2:
                foreach (var ex in ScriptExamples.All)
                {
                    if (!list.Exists(x => x.Name == ex.Name))
                    {
                        list.Add(new ShardScript { Name = ex.Name, Lines = new List<string>(ex.Lines) });
                    }
                }

                _pm.SendMessage(0x59, "Example scripts added: open one with Edit to see how it works.");
                break;
            case 3:
                _pm.SendGump(new ScriptHelpGump());
                break;
            case 4:
                if (ScriptRecorder.IsRecording(_pm))
                {
                    ScriptRecorder.Stop(_pm);
                    return;
                }

                ScriptRecorder.Start(_pm);
                return;
            case 5:
                _pm.SendGump(new ScriptImportGump(_pm));
                return;
            default:
                {
                    var i = id % 1000;
                    if (i >= list.Count)
                    {
                        break;
                    }

                    switch (id / 1000)
                    {
                        case 1:
                            ShardScripts.Run(_pm, list[i]);
                            break;
                        case 2:
                            ShardScripts.Stop(_pm, "Script stopped.");
                            break;
                        case 3:
                            _pm.SendGump(new ScriptEditGump(_pm, list[i], 0));
                            return;
                        case 4:
                            if (ShardScripts.RunningName(_pm) == list[i].Name)
                            {
                                ShardScripts.Stop(_pm, null);
                            }

                            _pm.SendMessage($"Deleted '{list[i].Name}'.");
                            list.RemoveAt(i);
                            break;
                    }

                    break;
                }
        }

        _pm.SendGump(new ScriptListGump(_pm));
    }

    public static string UniqueName(List<ShardScript> list, string baseName)
    {
        var name = baseName;
        for (var n = 2; list.Exists(x => string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase)); n++)
        {
            name = $"{baseName} {n}";
        }

        return name;
    }
}

/// <summary>Shard custom: the script editor (30 lines a page, 3 pages).</summary>
public class ScriptEditGump : DynamicGump
{
    private const int PerPage = 30;
    private readonly PlayerMobile _pm;
    private readonly ShardScript _script;
    private readonly int _page;
    private readonly string _status;

    public override bool Singleton => true;

    public ScriptEditGump(PlayerMobile pm, ShardScript script, int page, string status = null) : base(40, 30)
    {
        _pm = pm;
        _script = script;
        _page = page;
        _status = status;
    }

    protected override void BuildLayout(ref DynamicGumpBuilder b)
    {
        const int width = 560;
        const int height = 52 + PerPage * 20 + 96;

        b.AddPage();
        b.AddBackground(0, 0, width, height, 9270);
        b.AddAlphaRegion(8, 8, width - 16, height - 16);
        b.AddHtml(15, 14, 50, 20, "<BASEFONT COLOR=#FFD700>Name</BASEFONT>");
        b.AddImageTiled(60, 12, 250, 22, 0xBBC);
        b.AddTextEntryLimited(64, 13, 242, 20, 0, 0, _script.Name, 30);
        b.AddHtml(330, 14, 215, 20,
            $"<BASEFONT COLOR=#AAAAAA>Page {_page + 1} of {ShardScripts.MaxLines / PerPage} (lines {_page * PerPage + 1}-{_page * PerPage + PerPage})</BASEFONT>");

        for (var i = 0; i < PerPage; i++)
        {
            var n = _page * PerPage + i;
            var y = 44 + i * 20;
            b.AddHtml(12, y, 30, 20, $"<BASEFONT COLOR=#777777>{n + 1}</BASEFONT>");
            b.AddImageTiled(42, y, width - 58, 19, 0xBBC);
            b.AddTextEntryLimited(46, y, width - 66, 19, 0, 1 + i, n < _script.Lines.Count ? _script.Lines[n] : "", 120);
        }

        var by = 52 + PerPage * 20;
        if (_status != null)
        {
            b.AddHtml(15, by - 4, width - 30, 40, $"<BASEFONT COLOR=#FF9966>{_status}</BASEFONT>");
        }

        by += 36;
        Btn(ref b, 15, by, 100, "Check");
        Btn(ref b, 90, by, 101, "Save");
        Btn(ref b, 160, by, 102, "Save + run");
        Btn(ref b, 270, by, 103, "Help");
        if (_page > 0)
        {
            Btn(ref b, 340, by, 104, "Prev page");
        }

        if (_page < ShardScripts.MaxLines / PerPage - 1)
        {
            Btn(ref b, 440, by, 105, "Next page");
        }
    }

    private static void Btn(ref DynamicGumpBuilder b, int x, int y, int id, string text)
    {
        b.AddButton(x, y, 0xFA5, 0xFA7, id);
        b.AddHtml(x + 33, y + 1, 80, 20, $"<BASEFONT COLOR=#FFFFFF>{text}</BASEFONT>");
    }

    public override void OnResponse(NetState state, in RelayInfo info)
    {
        if (info.ButtonID == 0)
        {
            return; // closed without saving the page
        }

        // Take this page's lines into the script.
        var name = info.GetTextEntry(0)?.Trim();
        var list = ShardScripts.Of(_pm);
        if (!string.IsNullOrEmpty(name) && name != _script.Name)
        {
            _script.Name = list.Exists(x => x != _script && string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase))
                ? ScriptListGump.UniqueName(list, name)
                : name;
        }

        while (_script.Lines.Count < (_page + 1) * PerPage)
        {
            _script.Lines.Add("");
        }

        for (var i = 0; i < PerPage; i++)
        {
            _script.Lines[_page * PerPage + i] = info.GetTextEntry(1 + i) ?? "";
        }

        while (_script.Lines.Count > 0 && string.IsNullOrWhiteSpace(_script.Lines[^1]))
        {
            _script.Lines.RemoveAt(_script.Lines.Count - 1);
        }

        var program = ShardScripts.Parse(_script.Lines);
        var problems = program.Errors.Count == 0 ? null : $"{program.Errors.Count} problem(s): {string.Join("; ", program.Errors.GetRange(0, Math.Min(3, program.Errors.Count)))}";

        switch (info.ButtonID)
        {
            case 100:
                _pm.SendGump(new ScriptEditGump(_pm, _script, _page, problems ?? "No problems found."));
                return;
            case 101:
                _pm.SendMessage(0x59, $"Saved '{_script.Name}'.");
                _pm.SendGump(new ScriptEditGump(_pm, _script, _page, problems ?? "Saved."));
                return;
            case 102:
                if (problems != null)
                {
                    _pm.SendGump(new ScriptEditGump(_pm, _script, _page, problems));
                    return;
                }

                ShardScripts.Run(_pm, _script);
                _pm.SendGump(new ScriptListGump(_pm));
                return;
            case 103:
                _pm.SendGump(new ScriptHelpGump());
                _pm.SendGump(new ScriptEditGump(_pm, _script, _page, problems));
                return;
            case 104:
                _pm.SendGump(new ScriptEditGump(_pm, _script, Math.Max(0, _page - 1), problems));
                return;
            case 105:
                _pm.SendGump(new ScriptEditGump(_pm, _script, _page + 1, problems));
                return;
        }
    }
}

/// <summary>Shard custom: the script language reference.</summary>
public class ScriptHelpGump : DynamicGump
{
    public override bool Singleton => true;

    public ScriptHelpGump() : base(620, 30)
    {
    }

    protected override void BuildLayout(ref DynamicGumpBuilder b)
    {
        b.AddPage();
        b.AddBackground(0, 0, 420, 640, 9270);
        b.AddAlphaRegion(8, 8, 404, 624);
        b.AddHtml(15, 14, 390, 610, ScriptHelp.Html, background: false, scrollbar: true);
    }
}

public static class ScriptHelp
{
    public const string Html =
        "<BASEFONT COLOR=#FFD700><B>Script commands</B></BASEFONT><BASEFONT COLOR=#FFFFFF><BR>" +
        "One command per line. Lines starting with // are notes. Targets at the end of a line: self, last, nearest, pet.<BR><BR>" +
        "<B>Actions</B><BR>" +
        "cast Greater Heal self<BR>skill hiding / skill anatomy nearest<BR>bandage / bandage pet<BR>" +
        "drink heal | cure | refresh | agility | strength | nightsight | explosion<BR>" +
        "attack nearest / attack last<BR>target self (answers an open target cursor)<BR>waitfortarget 3000<BR>" +
        "use bandage / use 0x0F0E / use dagger nearest<BR>equip katana<BR>dress outfit1<BR>" +
        "pets guard | attack | kill | follow | stop<BR>a autoloot (any assist button, see [assist Keys)<BR>" +
        "say hello / msg note to myself<BR>warmode on | off<BR><BR>" +
        "<B>Flow</B><BR>wait 1000 (milliseconds)<BR>if ... / elseif ... / else / endif<BR>while ... / endwhile<BR>" +
        "for 10 / endfor<BR>break (leave a loop)<BR>stop<BR><BR>" +
        "<B>Conditions</B> (join with and / or, start with not)<BR>" +
        "hits% &lt; 50, hits, maxhits, mana, mana%, stam, stam%, weight, maxweight, followers, gold<BR>" +
        "skill magery &gt;= 90<BR>count bandage &lt; 10 (items in your pack)<BR>enemies 8 &gt; 2 (within 8 tiles)<BR>" +
        "poisoned, hidden, dead, mounted, warmode, incombat, paralyzed, hastarget, enemynear 10<BR><BR>" +
        "<B>Example</B><BR>while not dead<BR>&nbsp;&nbsp;if poisoned<BR>&nbsp;&nbsp;&nbsp;&nbsp;cast cure self<BR>" +
        "&nbsp;&nbsp;elseif hits% &lt; 70<BR>&nbsp;&nbsp;&nbsp;&nbsp;bandage<BR>&nbsp;&nbsp;endif<BR>&nbsp;&nbsp;wait 1000<BR>endwhile<BR><BR>" +
        "Run with the Run button, [run name, or a hotkey (ClassicUO macro: Say [run name). Stop with [stopscript.</BASEFONT>";
}

/// <summary>Ready-made scripts to start from.</summary>
public static class ScriptExamples
{
    public record Example(string Name, string[] Lines);

    public static readonly Example[] All =
    {
        new("Stay alive", new[]
        {
            "// Keeps you healthy while you fight: cure, bandage, potions.",
            "while not dead",
            "  if poisoned",
            "    drink cure",
            "  elseif hits% < 40",
            "    drink heal",
            "  elseif hits% < 80",
            "    bandage",
            "  endif",
            "  wait 1000",
            "endwhile"
        }),
        new("Train magery", new[]
        {
            "// Casts on yourself and meditates when low on mana.",
            "while skill magery < 100",
            "  if mana < 20",
            "    skill meditation",
            "    wait 5000",
            "  elseif skill magery < 45",
            "    cast bless self",
            "  elseif skill magery < 65",
            "    cast greater heal self",
            "  else",
            "    cast invisibility self",
            "  endif",
            "  wait 2500",
            "endwhile"
        }),
        new("Hunt nearby", new[]
        {
            "// Attacks the nearest enemy, keeps pets on it, bandages between fights.",
            "while not dead",
            "  if enemynear 10",
            "    attack nearest",
            "    pets kill",
            "  elseif hits% < 90",
            "    bandage",
            "  endif",
            "  wait 1500",
            "endwhile"
        }),
        new("Hide and stealth", new[]
        {
            "for 50",
            "  if not hidden",
            "    skill hiding",
            "  else",
            "    skill stealth",
            "  endif",
            "  wait 10500",
            "endfor"
        })
    };
}
