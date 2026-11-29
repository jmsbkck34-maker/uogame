using System;
using System.Collections.Generic;
using Server.Gumps;
using Server.Mobiles;
using Server.Network;
using Server.Spells;
using Server.Targeting;

namespace Server.Custom.Assist;

/// <summary>
/// Shard custom: records a script while you play ([record / [stoprecord, or Record in [scripts).
/// Writes a line for each spell cast, skill used, item double-clicked in your pack, target picked and thing
/// said, with the pauses between them. Targets get a waitfortarget first so replays wait for the cursor.
/// </summary>
public static class ScriptRecorder
{
    private class Recording
    {
        public readonly List<string> Lines = new();
        public long Last = Core.TickCount;
    }

    private static readonly Dictionary<PlayerMobile, Recording> _recording = new();

    public static void Configure()
    {
        CommandSystem.Register("Record", AccessLevel.Player, e =>
        {
            if (e.Mobile is PlayerMobile pm)
            {
                Start(pm);
            }
        });
        CommandSystem.Register("StopRecord", AccessLevel.Player, e =>
        {
            if (e.Mobile is PlayerMobile pm)
            {
                Stop(pm);
            }
        });
    }

    public static void Initialize()
    {
        Server.Skills.SkillUseHook = (m, id) =>
        {
            if (m is PlayerMobile pm && (uint)id < (uint)SkillInfo.Table.Length)
            {
                Add(pm, $"skill {SkillInfo.Table[id].Name}");
            }
        };
        Target.InvokeHook = OnTarget;
    }

    public static bool IsRecording(PlayerMobile pm) => _recording.ContainsKey(pm);

    public static void Start(PlayerMobile pm)
    {
        if (ShardScripts.RunningName(pm) != null)
        {
            pm.SendMessage(0x22, "Stop the running script first ([stopscript).");
            return;
        }

        _recording[pm] = new Recording();
        pm.SendMessage(0x3F, "Recording. Play as normal; [stoprecord (or Stop) when done.");
        pm.SendGump(new RecordingGump());
    }

    public static void Stop(PlayerMobile pm)
    {
        if (!_recording.Remove(pm, out var rec))
        {
            pm.SendMessage("You're not recording.");
            return;
        }

        pm.CloseGump<RecordingGump>();
        if (rec.Lines.Count == 0)
        {
            pm.SendMessage("Nothing was recorded.");
            return;
        }

        var list = ShardScripts.Of(pm);
        var script = new ShardScript { Name = ScriptListGump.UniqueName(list, "Recorded") };
        script.Lines.Add("// Recorded " + DateTime.Now.ToString("g"));
        script.Lines.AddRange(rec.Lines.GetRange(0, Math.Min(rec.Lines.Count, ShardScripts.MaxLines - 1)));
        list.Add(script);
        pm.SendMessage(0x3F, $"Saved as '{script.Name}' ({rec.Lines.Count} lines). Rename or tweak it here, then Save.");
        pm.SendGump(new ScriptEditGump(pm, script, 0));
    }

    // ------------------------------------------------------------------ what gets recorded

    public static void OnCast(Mobile caster, Spell spell)
    {
        if (caster is PlayerMobile pm && spell?.Name != null)
        {
            Add(pm, $"cast {spell.Name}");
        }
    }

    public static void OnUse(PlayerMobile pm, Item item)
    {
        // Only things you carry: doors, corpses and world items can't be found again on a replay.
        if (item == null || item.RootParent != pm || item is Server.Items.Container { Parent: Mobile })
        {
            return;
        }

        Add(pm, $"use {item.GetType().Name.ToLowerInvariant()}");
    }

    public static void OnSpeech(PlayerMobile pm, string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        var lower = text.Trim().ToLowerInvariant();
        if (lower.StartsWith("[record") || lower.StartsWith("[stoprecord") || lower.StartsWith("[run") ||
            lower.StartsWith("[scripts") || lower.StartsWith("[stopscript"))
        {
            return;
        }

        Add(pm, $"say {text.Trim()}");
    }

    private static void OnTarget(Mobile from, Target target, object targeted)
    {
        if (from is not PlayerMobile pm || !_recording.ContainsKey(pm))
        {
            return;
        }

        var what = targeted switch
        {
            _ when targeted == pm                                                    => "self",
            Mobile m when m == pm.Combatant                                          => "last",
            BaseCreature { Controlled: true } bc when bc.ControlMaster == pm         => "pet",
            Mobile                                                                   => "nearest",
            Item i when i.RootParent == pm                                           => i.GetType().Name.ToLowerInvariant(),
            _                                                                        => null
        };

        if (what == null)
        {
            Add(pm, "// (picked a spot on the ground: not recorded)", false);
            return;
        }

        Add(pm, "waitfortarget 5000", false);
        Add(pm, $"target {what}");
    }

    private static void Add(PlayerMobile pm, string line, bool pause = true)
    {
        if (!_recording.TryGetValue(pm, out var rec))
        {
            return;
        }

        var now = Core.TickCount;
        var gap = (int)(now - rec.Last);
        if (pause && rec.Lines.Count > 0 && gap >= 300)
        {
            // Round to a tenth of a second; long idle gaps are capped.
            rec.Lines.Add($"wait {Math.Min(10000, gap / 100 * 100)}");
        }

        rec.Lines.Add(line);
        rec.Last = now;

        if (rec.Lines.Count >= ShardScripts.MaxLines - 1)
        {
            pm.SendMessage(0x22, "The recording is full.");
            Stop(pm);
        }
    }

    [ModernUO.CodeGeneratedEvents.OnEvent(nameof(PlayerMobile.PlayerLoginEvent))]
    public static void OnLogin(PlayerMobile pm) => _recording.Remove(pm);
}

/// <summary>Small "recording" badge with a Stop button.</summary>
public class RecordingGump : DynamicGump
{
    public override bool Singleton => true;

    public RecordingGump() : base(300, 20)
    {
    }

    protected override void BuildLayout(ref DynamicGumpBuilder b)
    {
        b.AddPage();
        b.AddBackground(0, 0, 170, 40, 9270);
        b.AddHtml(14, 11, 100, 18, "<BASEFONT COLOR=#FF4444>● Recording</BASEFONT>");
        b.AddButton(112, 10, 0xFB1, 0xFB3, 1);
        b.AddHtml(142, 11, 30, 18, "<BASEFONT COLOR=#FFFFFF>Stop</BASEFONT>");
    }

    public override void OnResponse(NetState state, in RelayInfo info)
    {
        if (state.Mobile is not PlayerMobile pm)
        {
            return;
        }

        if (info.ButtonID == 1)
        {
            ScriptRecorder.Stop(pm);
        }
        else if (ScriptRecorder.IsRecording(pm))
        {
            pm.SendGump(new RecordingGump()); // keep the badge while recording
        }
    }
}
