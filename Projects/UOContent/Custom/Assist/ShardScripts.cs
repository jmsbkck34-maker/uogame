using System;
using System.Collections.Generic;
using System.Globalization;
using Server.Gumps;
using Server.Items;
using Server.Mobiles;
using Server.Spells;

namespace Server.Custom.Assist;

/// <summary>
/// Shard custom: player scripts ([scripts), a small Razor-style macro language that runs on the server.
/// One command per line; blocks with if / elseif / else / endif, while / endwhile, for N / endfor.
/// See ScriptHelp for the full list. Scripts are saved per character; one runs at a time.
/// </summary>
public class ShardScript
{
    public string Name;
    public List<string> Lines = new();
}

public record ScriptLine(int Number, string Command, string[] Args, string Rest);

public class ScriptProgram
{
    public readonly List<ScriptLine> Lines = new();
    public readonly Dictionary<int, int> Next = new();      // if/elseif -> next branch (elseif, else or endif)
    public readonly Dictionary<int, int> End = new();       // elseif/else -> their endif
    public readonly Dictionary<int, int> LoopExit = new();  // while/for -> statement after the loop
    public readonly Dictionary<int, int> LoopHead = new();  // endwhile/endfor -> loop head
    public readonly Dictionary<int, int> BreakLoop = new(); // break -> innermost loop head
    public readonly List<string> Errors = new();
}

public static class ShardScripts
{
    public const int MaxLines = 90;
    private const int StepsPerTick = 25;

    private static readonly Dictionary<PlayerMobile, List<ShardScript>> _scripts = new();
    private static readonly Dictionary<PlayerMobile, ScriptRun> _running = new();
    private static ScriptStore _store;

    public static readonly string[] Commands =
    {
        "say", "msg", "cast", "skill", "bandage", "drink", "attack", "target", "waitfortarget", "use", "equip",
        "dress", "pets", "a", "warmode", "wait", "pause", "stop", "if", "elseif", "else", "endif", "while",
        "endwhile", "for", "endfor", "break"
    };

    public static void Configure()
    {
        _store = new ScriptStore();
        CommandSystem.Register("Scripts", AccessLevel.Player, e =>
        {
            if (e.Mobile is PlayerMobile pm)
            {
                pm.SendGump(new ScriptListGump(pm));
            }
        });
        CommandSystem.Register("Run", AccessLevel.Player, e =>
        {
            if (e.Mobile is PlayerMobile pm)
            {
                RunByName(pm, e.ArgString.Trim());
            }
        });
        CommandSystem.Register("StopScript", AccessLevel.Player, e =>
        {
            if (e.Mobile is PlayerMobile pm)
            {
                Stop(pm, "Script stopped.");
            }
        });
    }

    public static void Initialize() => Timer.DelayCall(TimeSpan.FromSeconds(1), TimeSpan.FromMilliseconds(100), Tick);

    public static List<ShardScript> Of(PlayerMobile pm)
    {
        if (!_scripts.TryGetValue(pm, out var list))
        {
            _scripts[pm] = list = new List<ShardScript>();
        }

        return list;
    }

    public static string RunningName(PlayerMobile pm) => _running.TryGetValue(pm, out var r) ? r.Name : null;

    public static void RunByName(PlayerMobile pm, string name)
    {
        var s = Of(pm).Find(x => string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase));
        if (s == null)
        {
            pm.SendMessage(0x22, name.Length == 0 ? "Usage: [run <script name>" : $"No script named '{name}'. Open [scripts.");
            return;
        }

        // Hotkeys say "[run name": pressing the same one again turns the script off.
        if (string.Equals(RunningName(pm), s.Name, StringComparison.OrdinalIgnoreCase))
        {
            Stop(pm, $"Script '{s.Name}': OFF");
            return;
        }

        Run(pm, s);
    }

    public static void Run(PlayerMobile pm, ShardScript s)
    {
        var program = Parse(s.Lines);
        if (program.Errors.Count > 0)
        {
            pm.SendMessage(0x22, $"'{s.Name}' has {program.Errors.Count} problem(s): {program.Errors[0]}");
            return;
        }

        var previous = RunningName(pm);
        _running[pm] = new ScriptRun(pm, s.Name, program);
        if (previous != null && previous != s.Name)
        {
            pm.SendMessage(0x22, $"Script '{previous}': OFF");
        }

        pm.SendMessage(0x3F, $"Script '{s.Name}': ON (same hotkey again, or [stopscript, turns it off)");
    }

    public static void Stop(PlayerMobile pm, string why)
    {
        if (_running.Remove(pm) && why != null)
        {
            pm.SendMessage(0x22, why);
        }
    }

    // ------------------------------------------------------------------ parsing

    public static ScriptProgram Parse(List<string> source)
    {
        var p = new ScriptProgram();
        var blocks = new Stack<(string Kind, int Index, List<int> Branches)>();
        for (var n = 0; n < source.Count; n++)
        {
            var raw = source[n]?.Trim() ?? "";
            if (raw.Length == 0 || raw.StartsWith("//") || raw.StartsWith("#"))
            {
                continue;
            }

            var space = raw.IndexOf(' ');
            var cmd = (space < 0 ? raw : raw[..space]).ToLowerInvariant();
            var rest = space < 0 ? "" : raw[(space + 1)..].Trim();
            var args = rest.Length == 0 ? Array.Empty<string>() : rest.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (Array.IndexOf(Commands, cmd) < 0)
            {
                p.Errors.Add($"line {n + 1}: unknown command '{cmd}'");
                continue;
            }

            var index = p.Lines.Count;
            p.Lines.Add(new ScriptLine(n + 1, cmd, args, rest));

            switch (cmd)
            {
                case "if":
                case "while":
                case "for":
                    if (rest.Length == 0)
                    {
                        p.Errors.Add($"line {n + 1}: '{cmd}' needs {(cmd == "for" ? "a number" : "a condition")}");
                    }
                    else if (cmd == "for" && !int.TryParse(args[0], out _))
                    {
                        p.Errors.Add($"line {n + 1}: 'for' needs a number, e.g. for 10");
                    }
                    else if (cmd != "for" && Condition.Check(rest) is { } err)
                    {
                        p.Errors.Add($"line {n + 1}: {err}");
                    }

                    blocks.Push((cmd, index, new List<int>()));
                    break;
                case "elseif":
                case "else":
                    if (blocks.Count == 0 || blocks.Peek().Kind != "if")
                    {
                        p.Errors.Add($"line {n + 1}: '{cmd}' without 'if'");
                    }
                    else
                    {
                        blocks.Peek().Branches.Add(index);
                        if (cmd == "elseif" && Condition.Check(rest) is { } err2)
                        {
                            p.Errors.Add($"line {n + 1}: {err2}");
                        }
                    }

                    break;
                case "break":
                    {
                        var loop = -1;
                        foreach (var b in blocks)
                        {
                            if (b.Kind is "while" or "for")
                            {
                                loop = b.Index;
                                break;
                            }
                        }

                        if (loop < 0)
                        {
                            p.Errors.Add($"line {n + 1}: 'break' outside a loop");
                        }
                        else
                        {
                            p.BreakLoop[index] = loop;
                        }

                        break;
                    }
                case "endif":
                case "endwhile":
                case "endfor":
                    {
                        var kind = cmd[3..];
                        if (blocks.Count == 0 || blocks.Peek().Kind != kind)
                        {
                            p.Errors.Add($"line {n + 1}: '{cmd}' without '{kind}'");
                            break;
                        }

                        var b = blocks.Pop();
                        if (kind == "if")
                        {
                            var chain = new List<int> { b.Index };
                            chain.AddRange(b.Branches);
                            for (var i = 0; i < chain.Count; i++)
                            {
                                if (p.Lines[chain[i]].Command != "else")
                                {
                                    p.Next[chain[i]] = i + 1 < chain.Count ? chain[i + 1] : index;
                                }
                            }

                            foreach (var br in b.Branches)
                            {
                                p.End[br] = index;
                            }
                        }
                        else
                        {
                            p.LoopExit[b.Index] = index + 1;
                            p.LoopHead[index] = b.Index;
                        }

                        break;
                    }
                case "wait":
                case "pause":
                    if (args.Length == 0 || !int.TryParse(args[0], out _))
                    {
                        p.Errors.Add($"line {n + 1}: '{cmd}' needs milliseconds, e.g. wait 1000");
                    }

                    break;
            }
        }

        foreach (var b in blocks)
        {
            p.Errors.Add($"line {p.Lines[b.Index].Number}: '{b.Kind}' is never closed (end{b.Kind})");
        }

        return p;
    }

    // ------------------------------------------------------------------ running

    private static void Tick()
    {
        if (_running.Count == 0)
        {
            return;
        }

        foreach (var run in new List<ScriptRun>(_running.Values))
        {
            var pm = run.Player;
            if (pm.Deleted || pm.NetState == null)
            {
                _running.Remove(pm);
                continue;
            }

            if (!pm.Alive)
            {
                Stop(pm, $"'{run.Name}' stopped: you died.");
                continue;
            }

            if (Core.TickCount < run.WaitUntil)
            {
                continue;
            }

            try
            {
                run.Step(StepsPerTick);
            }
            catch (Exception ex)
            {
                Stop(pm, $"'{run.Name}' stopped on line {run.CurrentLine}: {ex.Message}");
            }

            if (run.Finished)
            {
                _running.Remove(pm);
                pm.SendMessage(0x3B2, $"'{run.Name}' finished.");
            }
        }
    }

    // ------------------------------------------------------------------ saving

    private class ScriptStore : GenericPersistence
    {
        public ScriptStore() : base("ShardScripts", 10)
        {
        }

        public override void Serialize(IGenericWriter writer)
        {
            writer.WriteEncodedInt(0);
            writer.WriteEncodedInt(_scripts.Count);
            foreach (var (pm, list) in _scripts)
            {
                writer.Write(pm);
                writer.WriteEncodedInt(list.Count);
                foreach (var s in list)
                {
                    writer.Write(s.Name);
                    writer.WriteEncodedInt(s.Lines.Count);
                    foreach (var l in s.Lines)
                    {
                        writer.Write(l);
                    }
                }
            }
        }

        public override void Deserialize(IGenericReader reader)
        {
            reader.ReadEncodedInt();
            var count = reader.ReadEncodedInt();
            for (var i = 0; i < count; i++)
            {
                var pm = reader.ReadEntity<PlayerMobile>();
                var n = reader.ReadEncodedInt();
                var list = new List<ShardScript>();
                for (var k = 0; k < n; k++)
                {
                    var s = new ShardScript { Name = reader.ReadString() };
                    var lines = reader.ReadEncodedInt();
                    for (var l = 0; l < lines; l++)
                    {
                        s.Lines.Add(reader.ReadString() ?? "");
                    }

                    list.Add(s);
                }

                if (pm != null)
                {
                    _scripts[pm] = list;
                }
            }
        }
    }
}

/// <summary>One running script: program counter, loop counters and the wait clock.</summary>
public class ScriptRun
{
    private const int LoopBudget = 20;

    public readonly PlayerMobile Player;
    public readonly string Name;
    private readonly ScriptProgram _p;
    private readonly Dictionary<int, int> _forCount = new();
    private int _pc;
    public long WaitUntil;
    public bool Finished;
    public bool WaitingForTarget;
    public long TargetDeadline;

    public ScriptRun(PlayerMobile pm, string name, ScriptProgram program)
    {
        Player = pm;
        Name = name;
        _p = program;
    }

    public int CurrentLine => _pc < _p.Lines.Count ? _p.Lines[_pc].Number : 0;

    /// <summary>Run the current line again on the next tick (used by waitfortarget).</summary>
    public void Repeat() => _pc--;

    public void Step(int budget)
    {
        while (budget-- > 0)
        {
            if (_pc >= _p.Lines.Count)
            {
                Finished = true;
                return;
            }

            var line = _p.Lines[_pc];
            var index = _pc++;

            switch (line.Command)
            {
                case "if":
                    Branch(index);
                    break;
                case "elseif":
                case "else":
                    _pc = _p.End[index] + 1; // the branch above ran: leave the if block
                    break;
                case "endif":
                    break;
                case "while":
                    if (!Condition.Eval(Player, line.Rest))
                    {
                        _pc = _p.LoopExit[index];
                    }

                    break;
                case "for":
                    {
                        _forCount.TryGetValue(index, out var c);
                        if (c >= int.Parse(line.Args[0]))
                        {
                            _forCount.Remove(index);
                            _pc = _p.LoopExit[index];
                        }
                        else
                        {
                            _forCount[index] = c + 1;
                        }

                        break;
                    }
                case "endwhile":
                case "endfor":
                    _pc = _p.LoopHead[index];
                    if (budget < LoopBudget)
                    {
                        WaitUntil = Core.TickCount + 100; // a loop without waits can't hog the server
                        return;
                    }

                    break;
                case "break":
                    {
                        var head = _p.BreakLoop[index];
                        _forCount.Remove(head);
                        _pc = _p.LoopExit[head];
                        break;
                    }
                case "stop":
                    Finished = true;
                    return;
                case "wait":
                case "pause":
                    WaitUntil = Core.TickCount + Math.Clamp(int.Parse(line.Args[0]), 50, 600000);
                    return;
                default:
                    if (ScriptActions.Do(Player, line, this))
                    {
                        WaitUntil = Math.Max(WaitUntil, Core.TickCount + 100);
                        return; // actions give the game a moment
                    }

                    break;
            }
        }

        WaitUntil = Core.TickCount + 100;
    }

    // if / elseif chain: run the first branch whose condition holds, else the else branch, else skip.
    private void Branch(int index)
    {
        while (true)
        {
            if (Condition.Eval(Player, _p.Lines[index].Rest))
            {
                _pc = index + 1;
                return;
            }

            var next = _p.Next[index];
            if (_p.Lines[next].Command == "elseif")
            {
                index = next;
                continue;
            }

            _pc = next + 1; // else: run its body; endif: carry on after it
            return;
        }
    }
}

/// <summary>Conditions: [not] value [op number], joined with and / or (left to right).</summary>
public static class Condition
{
    private static readonly string[] _flags =
        { "poisoned", "hidden", "dead", "alive", "mounted", "warmode", "incombat", "paralyzed", "hastarget", "enemynear" };

    private static readonly string[] _values =
        { "hits", "maxhits", "hits%", "mana", "maxmana", "mana%", "stam", "maxstam", "stam%", "weight", "maxweight",
          "followers", "gold", "skill", "count", "enemies" };

    public static string Check(string text)
    {
        foreach (var part in Split(text))
        {
            var t = part.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var i = t.Length > 0 && t[0] == "not" ? 1 : 0;
            if (i >= t.Length)
            {
                return "empty condition";
            }

            var name = t[i].ToLowerInvariant();
            if (Array.IndexOf(_flags, name) < 0 && Array.IndexOf(_values, name) < 0)
            {
                return $"unknown condition '{name}'";
            }
        }

        return null;
    }

    public static bool Eval(PlayerMobile pm, string text)
    {
        bool? result = null;
        string joiner = null;
        foreach (var token in SplitKeep(text))
        {
            if (token is "and" or "or")
            {
                joiner = token;
                continue;
            }

            var v = One(pm, token);
            result = result == null ? v : joiner == "or" ? result.Value || v : result.Value && v;
        }

        return result ?? false;
    }

    private static IEnumerable<string> Split(string text)
    {
        foreach (var t in SplitKeep(text))
        {
            if (t is not ("and" or "or"))
            {
                yield return t;
            }
        }
    }

    private static List<string> SplitKeep(string text)
    {
        var parts = new List<string>();
        var cur = new List<string>();
        foreach (var w in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var lw = w.ToLowerInvariant();
            if (lw is "and" or "or")
            {
                parts.Add(string.Join(' ', cur));
                parts.Add(lw);
                cur.Clear();
            }
            else
            {
                cur.Add(w);
            }
        }

        parts.Add(string.Join(' ', cur));
        return parts;
    }

    private static bool One(PlayerMobile pm, string expr)
    {
        var t = expr.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var i = 0;
        var negate = false;
        if (t.Length > 0 && t[0].Equals("not", StringComparison.OrdinalIgnoreCase))
        {
            negate = true;
            i = 1;
        }

        var name = t[i].ToLowerInvariant();
        bool value;
        if (Array.IndexOf(_flags, name) >= 0)
        {
            value = name switch
            {
                "poisoned"  => pm.Poisoned,
                "hidden"    => pm.Hidden,
                "dead"      => !pm.Alive,
                "alive"     => pm.Alive,
                "mounted"   => pm.Mounted,
                "warmode"   => pm.Warmode,
                "incombat"  => pm.Combatant != null,
                "paralyzed" => pm.Paralyzed || pm.Frozen,
                "hastarget" => pm.Target != null,
                "enemynear" => AssistActions.NearestEnemy(pm, t.Length > i + 1 && int.TryParse(t[i + 1], out var r) ? r : 10) != null,
                _           => false
            };
        }
        else
        {
            // value [argument] op number, e.g. "hits% < 50", "skill magery >= 90", "count bandage < 10"
            string arg = null;
            var opAt = i + 1;
            if (name is "skill" or "count" or "enemies" && t.Length > i + 1 && !IsOp(t[i + 1]))
            {
                arg = t[i + 1];
                opAt = i + 2;
            }

            var left = Value(pm, name, arg);
            if (opAt + 1 >= t.Length)
            {
                value = left > 0;
            }
            else
            {
                var right = double.Parse(t[opAt + 1], CultureInfo.InvariantCulture);
                value = t[opAt] switch
                {
                    "<"  => left < right,
                    "<=" => left <= right,
                    ">"  => left > right,
                    ">=" => left >= right,
                    "==" or "=" => Math.Abs(left - right) < 0.0001,
                    "!=" => Math.Abs(left - right) >= 0.0001,
                    _    => false
                };
            }
        }

        return negate ? !value : value;
    }

    private static bool IsOp(string s) => s is "<" or "<=" or ">" or ">=" or "==" or "=" or "!=";

    private static double Value(PlayerMobile pm, string name, string arg) => name switch
    {
        "hits"      => pm.Hits,
        "maxhits"   => pm.HitsMax,
        "hits%"     => pm.Hits * 100.0 / Math.Max(1, pm.HitsMax),
        "mana"      => pm.Mana,
        "maxmana"   => pm.ManaMax,
        "mana%"     => pm.Mana * 100.0 / Math.Max(1, pm.ManaMax),
        "stam"      => pm.Stam,
        "maxstam"   => pm.StamMax,
        "stam%"     => pm.Stam * 100.0 / Math.Max(1, pm.StamMax),
        "weight"    => pm.TotalWeight,
        "maxweight" => pm.MaxWeight,
        "followers" => pm.Followers,
        "gold"      => pm.Backpack?.GetAmount(typeof(Gold)) ?? 0,
        "skill"     => ScriptActions.FindSkill(arg) is { } sk ? pm.Skills[sk].Base : 0,
        "count"     => ScriptActions.CountItems(pm, arg),
        "enemies"   => ScriptActions.CountEnemies(pm, arg != null && int.TryParse(arg, out var r) ? r : 10),
        _           => 0
    };
}

/// <summary>The commands that do things.</summary>
public static class ScriptActions
{
    /// <summary>Runs an action; true when it did something that should give the game a moment.</summary>
    public static bool Do(PlayerMobile pm, ScriptLine l, ScriptRun run)
    {
        var a = l.Args;
        switch (l.Command)
        {
            case "say":
                pm.DoSpeech(l.Rest, Array.Empty<int>(), MessageType.Regular, pm.SpeechHue);
                return true;
            case "msg":
                pm.PrivateOverheadMessage(MessageType.Regular, 0x3B2, false, l.Rest, pm.NetState);
                return false;
            case "cast":
                {
                    var (name, target) = SplitTarget(l.Rest);
                    var spell = SpellRegistry.NewSpell(TitleCase(name), pm, null);
                    if (spell == null)
                    {
                        pm.SendMessage(0x22, $"Script: no spell '{name}' (line {l.Number}).");
                        return false;
                    }

                    AssistActions.CastOn(pm, spell, Resolve(pm, target));
                    return true;
                }
            case "skill":
                {
                    var (name, target) = SplitTarget(l.Rest);
                    if (FindSkill(name) is not { } sk)
                    {
                        pm.SendMessage(0x22, $"Script: no skill '{name}' (line {l.Number}).");
                        return false;
                    }

                    var t = Resolve(pm, target);
                    if (Server.Skills.UseSkill(pm, sk) && t != null)
                    {
                        AssistActions.AutoTarget(pm, () => t);
                    }

                    return true;
                }
            case "bandage":
                AssistSystem.BandageNow(pm, false, a.Length > 0 && a[0].Equals("pet", StringComparison.OrdinalIgnoreCase));
                return true;
            case "drink":
                return RunAssist(pm, a.Length > 0 ? "drink" + a[0].ToLowerInvariant() : "drinkheal") ||
                       a.Length > 0 && a[0].Equals("explosion", StringComparison.OrdinalIgnoreCase) && RunAssist(pm, "explode");
            case "attack":
                {
                    var t = a.Length > 0 && a[0].Equals("last", StringComparison.OrdinalIgnoreCase)
                        ? pm.Combatant
                        : AssistActions.NearestEnemy(pm);
                    if (t != null)
                    {
                        pm.Warmode = true;
                        pm.Attack(t);
                    }

                    return true;
                }
            case "target":
                if (pm.Target != null && Resolve(pm, a.Length > 0 ? a[0] : "self") is { } tt)
                {
                    pm.Target.Invoke(pm, tt);
                }

                return true;
            case "waitfortarget":
                if (pm.Target == null)
                {
                    // wait up to the given time for a target cursor, checking every tick
                    var limit = a.Length > 0 && int.TryParse(a[0], out var ms) ? ms : 3000;
                    if (!run.WaitingForTarget)
                    {
                        run.WaitingForTarget = true;
                        run.TargetDeadline = Core.TickCount + limit;
                    }

                    if (Core.TickCount < run.TargetDeadline)
                    {
                        run.Repeat();
                        return true;
                    }
                }

                run.WaitingForTarget = false;
                return false;
            case "use":
                {
                    var (name, target) = SplitTarget(l.Rest);
                    var item = FindItem(pm, name);
                    if (item == null)
                    {
                        pm.SendMessage(0x22, $"Script: no '{name}' in your pack (line {l.Number}).");
                        return false;
                    }

                    item.OnDoubleClick(pm);
                    if (Resolve(pm, target) is { } ut)
                    {
                        AssistActions.AutoTarget(pm, () => ut);
                    }

                    return true;
                }
            case "equip":
                if (FindItem(pm, l.Rest) is { } eq)
                {
                    pm.EquipItem(eq);
                }

                return true;
            case "dress":
                AssistSystem.WearOutfit(pm, a.Length > 0 && a[0].EndsWith('2') ? 1 : 0);
                return true;
            case "pets":
                return RunAssist(pm, a.Length == 0 ? "petsguard" : "pets" + a[0].ToLowerInvariant());
            case "a":
                return RunAssist(pm, l.Rest.Replace(" ", "").ToLowerInvariant());
            case "warmode":
                pm.Warmode = a.Length == 0 || !a[0].Equals("off", StringComparison.OrdinalIgnoreCase);
                return false;
        }

        return false;
    }

    private static bool RunAssist(PlayerMobile pm, string key)
    {
        var action = AssistActions.All.Find(x => x.Key == key);
        if (action != null)
        {
            AssistActions.Run(pm, action);
            return true;
        }

        return AssistSystem.ToggleByKey(pm, key);
    }

    private static readonly string[] _targetWords = { "self", "me", "last", "nearest", "enemy", "pet" };

    // "target" accepts the words above or an item in your pack (recorded scripts write the item's type).

    private static (string Name, string Target) SplitTarget(string rest)
    {
        var words = rest.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (words.Length > 1 && Array.IndexOf(_targetWords, words[^1].ToLowerInvariant()) >= 0)
        {
            return (string.Join(' ', words[..^1]), words[^1].ToLowerInvariant());
        }

        return (rest, null);
    }

    private static object Resolve(PlayerMobile pm, string target) => target switch
    {
        "self" or "me"       => pm,
        "last"               => pm.Combatant,
        "nearest" or "enemy" => AssistActions.NearestEnemy(pm),
        "pet"                => FirstPet(pm),
        null                 => null,
        _                    => FindItem(pm, target) // an item in your pack, by type name or 0x graphic
    };

    private static Mobile FirstPet(PlayerMobile pm)
    {
        foreach (var f in pm.AllFollowers ?? (IEnumerable<Mobile>)Array.Empty<Mobile>())
        {
            if (f is BaseCreature { Controlled: true } bc && bc.Map == pm.Map && pm.InRange(bc, 12))
            {
                return bc;
            }
        }

        return null;
    }

    private static string TitleCase(string s) => CultureInfo.InvariantCulture.TextInfo.ToTitleCase(s.ToLowerInvariant());

    public static SkillName? FindSkill(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        var key = name.Replace(" ", "").ToLowerInvariant();
        foreach (SkillName s in Enum.GetValues(typeof(SkillName)))
        {
            if (s.ToString().ToLowerInvariant() == key ||
                SkillInfo.Table[(int)s].Name.Replace(" ", "").ToLowerInvariant() == key)
            {
                return s;
            }
        }

        return null;
    }

    /// <summary>An item in the backpack by graphic (0x0F0E) or type name (bandage, greaterhealpotion, dagger).</summary>
    public static Item FindItem(PlayerMobile pm, string what)
    {
        if (pm.Backpack == null || string.IsNullOrWhiteSpace(what))
        {
            return null;
        }

        var key = what.Replace(" ", "").ToLowerInvariant();
        int.TryParse(key.StartsWith("0x") ? key[2..] : "x", NumberStyles.HexNumber, null, out var graphic);
        foreach (var item in pm.Backpack.FindItemsByType<Item>())
        {
            if (graphic > 0 ? item.ItemID == graphic : item.GetType().Name.ToLowerInvariant() == key)
            {
                return item;
            }
        }

        return null;
    }

    public static int CountItems(PlayerMobile pm, string what)
    {
        if (pm.Backpack == null || string.IsNullOrWhiteSpace(what))
        {
            return 0;
        }

        var key = what.Replace(" ", "").ToLowerInvariant();
        int.TryParse(key.StartsWith("0x") ? key[2..] : "x", NumberStyles.HexNumber, null, out var graphic);
        var total = 0;
        foreach (var item in pm.Backpack.FindItemsByType<Item>())
        {
            if (graphic > 0 ? item.ItemID == graphic : item.GetType().Name.ToLowerInvariant() == key)
            {
                total += item.Amount;
            }
        }

        return total;
    }

    public static int CountEnemies(PlayerMobile pm, int range)
    {
        var n = 0;
        foreach (var m in pm.GetMobilesInRange(range))
        {
            if (m != pm && m.Alive && m is BaseCreature { Controlled: false, Summoned: false } && m is not BaseVendor &&
                Notoriety.Compute(pm, m) is Notoriety.Enemy or Notoriety.Murderer or Notoriety.Criminal or Notoriety.CanBeAttacked)
            {
                n++;
            }
        }

        return n;
    }
}
