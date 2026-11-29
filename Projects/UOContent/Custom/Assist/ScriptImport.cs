using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Server.Gumps;
using Server.Mobiles;
using Server.Network;

namespace Server.Custom.Assist;

/// <summary>
/// Shard custom: import scripts from the Scripts folder next to the game ([scripts > Import, or
/// [importscript file). .txt files are our own script language as is; .py files are Razor Enhanced Python,
/// translated line by line: pauses, casts, skills, targets, item use, speech, while / if / elif / else /
/// for range / break and the common conditions. Lines it can't translate stay as "// not converted:" notes.
/// The folder is read by the server, so this works when the game runs on your own PC (single player).
/// </summary>
public static class ScriptImport
{
    public static string Folder
    {
        get
        {
            var setting = ServerConfiguration.GetSetting("shard.scripts.importFolder", "");
            var path = string.IsNullOrWhiteSpace(setting)
                ? Path.GetFullPath(Path.Combine(Core.BaseDirectory, "..", "Scripts"))
                : setting;
            if (!Directory.Exists(path))
            {
                try
                {
                    Directory.CreateDirectory(path);
                    File.WriteAllText(Path.Combine(path, "README.txt"),
                        "Put Razor Enhanced .py scripts (or our own .txt scripts) here, then in the game: [scripts > Import.\r\n");
                }
                catch (IOException)
                {
                }
            }

            return path;
        }
    }

    public static void Configure()
    {
        CommandSystem.Register("ImportScript", AccessLevel.Player, e =>
        {
            if (e.Mobile is not PlayerMobile pm)
            {
                return;
            }

            if (e.ArgString.Trim().Length == 0)
            {
                pm.SendGump(new ScriptImportGump(pm));
            }
            else
            {
                Import(pm, e.ArgString.Trim());
            }
        });
    }

    public static List<string> Files()
    {
        var list = new List<string>();
        try
        {
            foreach (var f in Directory.GetFiles(Folder))
            {
                var ext = Path.GetExtension(f).ToLowerInvariant();
                if ((ext is ".py" or ".txt") && !Path.GetFileName(f).Equals("README.txt", StringComparison.OrdinalIgnoreCase))
                {
                    list.Add(Path.GetFileName(f));
                }
            }
        }
        catch (IOException)
        {
        }

        list.Sort(StringComparer.OrdinalIgnoreCase);
        return list;
    }

    public static void Import(PlayerMobile pm, string fileName)
    {
        // Only plain names inside the folder.
        if (fileName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || fileName.Contains(".."))
        {
            pm.SendMessage(0x22, "Pick a file from the Scripts folder.");
            return;
        }

        var path = Path.Combine(Folder, fileName);
        if (!File.Exists(path))
        {
            pm.SendMessage(0x22, $"No file '{fileName}' in {Folder}.");
            return;
        }

        var source = File.ReadAllLines(path);
        var isPython = path.EndsWith(".py", StringComparison.OrdinalIgnoreCase);
        var skipped = 0;
        var lines = isPython ? Convert(source, out skipped) : new List<string>(source);

        if (lines.Count > ShardScripts.MaxLines)
        {
            pm.SendMessage(0x22, $"The script is long: only the first {ShardScripts.MaxLines} lines were kept.");
            lines = lines.GetRange(0, ShardScripts.MaxLines);
        }

        var list = ShardScripts.Of(pm);
        var script = new ShardScript
        {
            Name = ScriptListGump.UniqueName(list, Path.GetFileNameWithoutExtension(fileName)),
            Lines = lines
        };
        list.Add(script);

        var problems = ShardScripts.Parse(script.Lines).Errors.Count;
        pm.SendMessage(0x3F, $"Imported '{script.Name}' ({lines.Count} lines)" +
                             (skipped > 0 ? $", {skipped} line(s) couldn't be converted (marked // not converted)" : "") +
                             (problems > 0 ? $", {problems} problem(s) to fix (Check shows them)" : "") + ".");
        pm.SendGump(new ScriptEditGump(pm, script, 0, problems > 0 ? "Press Check to see what needs fixing." : null));
    }

    // ------------------------------------------------------------------ Razor Enhanced Python -> our language

    private static readonly (Regex Pattern, Func<Match, string> Make)[] _statements =
    {
        (new Regex(@"^Misc\.Pause\(\s*(\d+)\s*\)$"), m => $"wait {m.Groups[1].Value}"),
        (new Regex(@"^Spells\.Cast\w*\(\s*[""']([^""']+)[""'].*\)$"), m => $"cast {m.Groups[1].Value}"),
        (new Regex(@"^Target\.WaitForTarget\(\s*(\d+).*\)$"), m => $"waitfortarget {m.Groups[1].Value}"),
        (new Regex(@"^Target\.Self\(\)$|^Target\.TargetExecute\(\s*Player\.Serial\s*\)$"), _ => "target self"),
        (new Regex(@"^Target\.Last\(\)$|^Target\.TargetExecute\(\s*Target\.GetLast\(\)\s*\)$"), _ => "target last"),
        (new Regex(@"^Player\.UseSkill\(\s*[""']([^""']+)[""'].*\)$"), m => $"skill {m.Groups[1].Value}"),
        (new Regex(@"^Player\.ChatSay\((?:\s*\d+\s*,)?\s*[""']([^""']*)[""']\s*\)$"), m => $"say {m.Groups[1].Value}"),
        (new Regex(@"^(?:Player\.HeadMessage\(\s*\d+\s*,|Misc\.SendMessage\()\s*[""']([^""']*)[""'].*\)$"), m => $"msg {m.Groups[1].Value}"),
        (new Regex(@"^Items\.UseItemByID\(\s*(0x[0-9A-Fa-f]+|\d+).*\)$"),
            m => "use " + (m.Groups[1].Value.StartsWith("0x") ? m.Groups[1].Value : $"0x{int.Parse(m.Groups[1].Value):X4}")),
        (new Regex(@"^Player\.SetWarMode\(\s*(True|False)\s*\)$"), m => m.Groups[1].Value == "True" ? "warmode on" : "warmode off"),
        (new Regex(@"^Player\.Attack\(.*\)$"), _ => "attack nearest"),
        (new Regex(@"^break$"), _ => "break"),
        (new Regex(@"^(?:Misc\.ScriptStopAll\(\)|sys\.exit\(.*\)|exit\(\))$"), _ => "stop")
    };

    private static readonly (Regex From, string To)[] _conditions =
    {
        (new Regex(@"Player\.HitsMax"), "maxhits"),
        (new Regex(@"Player\.Hits"), "hits"),
        (new Regex(@"Player\.ManaMax"), "maxmana"),
        (new Regex(@"Player\.Mana"), "mana"),
        (new Regex(@"Player\.StamMax"), "maxstam"),
        (new Regex(@"Player\.Stam"), "stam"),
        (new Regex(@"Player\.Weight"), "weight"),
        (new Regex(@"Player\.MaxWeight"), "maxweight"),
        (new Regex(@"Player\.Poisoned"), "poisoned"),
        (new Regex(@"Player\.IsGhost"), "dead"),
        (new Regex(@"Player\.WarMode"), "warmode"),
        (new Regex(@"Player\.Visible"), "not hidden"),
        (new Regex(@"Player\.Paralized|Player\.Paralyzed"), "paralyzed"),
        (new Regex(@"Player\.(?:GetRealSkillValue|GetSkillValue)\(\s*[""']([^""']+)[""']\s*\)"), "skill $1"),
        (new Regex(@"Target\.HasTarget\(\)"), "hastarget")
    };

    public static List<string> Convert(string[] source, out int skipped)
    {
        var output = new List<string>();
        var blocks = new Stack<(int Indent, string Kind)>(); // open if / while / for blocks
        var notConverted = 0;

        void CloseTo(int indent, bool keepIfAtSameIndent)
        {
            while (blocks.Count > 0 && (blocks.Peek().Indent > indent ||
                                        blocks.Peek().Indent == indent && !(keepIfAtSameIndent && blocks.Peek().Kind == "if")))
            {
                var (bi, kind) = blocks.Pop();
                output.Add(new string(' ', bi) + "end" + kind);
            }
        }

        foreach (var raw in source)
        {
            var line = raw.Replace("\t", "    ");
            var text = line.Trim();
            if (text.Length == 0)
            {
                continue;
            }

            var indent = line.Length - line.TrimStart().Length;
            var pad = new string(' ', indent);

            if (text.StartsWith('#'))
            {
                output.Add(pad + "//" + text[1..]);
                continue;
            }

            // Drop trailing comments, imports and Python-only scaffolding.
            var hash = text.IndexOf(" #", StringComparison.Ordinal);
            if (hash > 0)
            {
                text = text[..hash].TrimEnd();
            }

            if (text.StartsWith("import ") || text.StartsWith("from ") || text == "pass")
            {
                continue;
            }

            var isContinuation = text.StartsWith("elif ") || text.StartsWith("else:");
            CloseTo(indent, isContinuation);

            Match m;
            if ((m = Regex.Match(text, @"^while\s+(.+):$")).Success)
            {
                var cond = m.Groups[1].Value.Trim() is "True" or "1" ? "not dead" : Cond(m.Groups[1].Value);
                Emit(pad, "while", cond, text);
                blocks.Push((indent, "while"));
            }
            else if ((m = Regex.Match(text, @"^if\s+(.+):$")).Success)
            {
                Emit(pad, "if", Cond(m.Groups[1].Value), text);
                blocks.Push((indent, "if"));
            }
            else if ((m = Regex.Match(text, @"^elif\s+(.+):$")).Success)
            {
                Emit(pad, "elseif", Cond(m.Groups[1].Value), text);
            }
            else if (text == "else:")
            {
                output.Add(pad + "else");
            }
            else if ((m = Regex.Match(text, @"^for\s+\w+\s+in\s+range\(\s*(?:\d+\s*,\s*)?(\d+)\s*\):$")).Success)
            {
                output.Add(pad + "for " + m.Groups[1].Value);
                blocks.Push((indent, "for"));
            }
            else
            {
                var done = false;
                foreach (var (pattern, make) in _statements)
                {
                    if ((m = pattern.Match(text)).Success)
                    {
                        output.Add(pad + make(m));
                        done = true;
                        break;
                    }
                }

                if (!done)
                {
                    output.Add(pad + "// not converted: " + text);
                    notConverted++;
                }
            }
        }

        CloseTo(-1, false);
        skipped = notConverted;
        return output;

        void Emit(string pad, string keyword, string cond, string original)
        {
            if (cond == null)
            {
                // A condition we can't read: keep the block (so the structure survives) and leave a note.
                output.Add(pad + "// not converted condition: " + original);
                output.Add(pad + keyword + " alive");
                notConverted++;
            }
            else
            {
                output.Add(pad + keyword + " " + cond);
            }
        }
    }

    // Python condition -> ours, or null when it uses something we don't have.
    private static string Cond(string python)
    {
        var c = python.Trim().TrimEnd(':');
        foreach (var (from, to) in _conditions)
        {
            c = from.Replace(c, to);
        }

        c = Regex.Replace(c, @"\bnot\s+", "not ");
        c = Regex.Replace(c, @"\s+", " ").Trim();

        if (c.Contains('.') || c.Contains('(') || c.Contains("Player") || c.Contains("Items") || c.Contains("Mobiles"))
        {
            return null;
        }

        return Condition.Check(c) == null ? c : null;
    }
}

/// <summary>Shard custom: pick a script file from the Scripts folder to import.</summary>
public class ScriptImportGump : DynamicGump
{
    private readonly PlayerMobile _pm;
    private readonly List<string> _files;

    public override bool Singleton => true;

    public ScriptImportGump(PlayerMobile pm) : base(80, 80)
    {
        _pm = pm;
        _files = ScriptImport.Files();
    }

    protected override void BuildLayout(ref DynamicGumpBuilder b)
    {
        const int width = 460;
        var shown = Math.Min(_files.Count, 18);
        var height = 120 + Math.Max(1, shown) * 22;

        b.AddPage();
        b.AddBackground(0, 0, width, height, 9270);
        b.AddAlphaRegion(8, 8, width - 16, height - 16);
        b.AddHtml(15, 12, width - 30, 20, "<BASEFONT COLOR=#FFD700><B>Import a script</B></BASEFONT>");
        b.AddHtml(15, 34, width - 30, 54,
            $"<BASEFONT COLOR=#AAAAAA>Put Razor Enhanced <B>.py</B> files (or our own <B>.txt</B> scripts) in:<BR>{ScriptImport.Folder}<BR>then pick one below.</BASEFONT>");

        var y = 92;
        if (_files.Count == 0)
        {
            b.AddHtml(15, y, width - 30, 20, "<BASEFONT COLOR=#BBBBBB>No .py or .txt files there yet.</BASEFONT>");
        }

        for (var i = 0; i < shown; i++)
        {
            b.AddButton(15, y, 0xFA5, 0xFA7, 1 + i);
            b.AddHtml(48, y + 1, width - 70, 20, $"<BASEFONT COLOR=#FFFFFF>{_files[i]}</BASEFONT>");
            y += 22;
        }

        b.AddButton(15, height - 30, 0xFAB, 0xFAD, 100);
        b.AddHtml(48, height - 29, 120, 20, "<BASEFONT COLOR=#FFFFFF>Refresh list</BASEFONT>");
    }

    public override void OnResponse(NetState state, in RelayInfo info)
    {
        var id = info.ButtonID;
        if (id == 100)
        {
            _pm.SendGump(new ScriptImportGump(_pm));
        }
        else if (id >= 1 && id <= _files.Count)
        {
            ScriptImport.Import(_pm, _files[id - 1]);
        }
    }
}
