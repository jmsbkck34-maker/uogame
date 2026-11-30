using System;
using System.Collections.Generic;
using ModernUO.CodeGeneratedEvents;
using Server.Gumps;
using Server.Mobiles;
using Server.Network;

namespace Server.Custom.Classes;

/// <summary>
/// Shard custom: skill tracking. Tick "track" next to skills in [myskills and they show in a small tracker
/// window ([skilltracker) that updates as you gain: value, cap, lock and what you've gained this session.
/// </summary>
public class SkillTracker : GenericPersistence
{
    private static readonly Dictionary<PlayerMobile, (HashSet<SkillName> Skills, bool Show)> _tracked = new();
    private static readonly Dictionary<PlayerMobile, Dictionary<SkillName, int>> _sessionStart = new();
    private static SkillTracker _persistence;

    public SkillTracker() : base("ShardSkillTracker", 10)
    {
    }

    public static void Configure()
    {
        _persistence = new SkillTracker();
        CommandSystem.Register("SkillTracker", AccessLevel.Player, e =>
        {
            if (e.Mobile is PlayerMobile pm)
            {
                Open(pm);
            }
        });
    }

    public static HashSet<SkillName> Tracked(PlayerMobile pm)
    {
        if (!_tracked.TryGetValue(pm, out var t))
        {
            _tracked[pm] = t = (new HashSet<SkillName>(), true);
        }

        return t.Skills;
    }

    public static bool IsTracked(PlayerMobile pm, SkillName s) => _tracked.TryGetValue(pm, out var t) && t.Skills.Contains(s);

    public static void ToggleTrack(PlayerMobile pm, SkillName s)
    {
        var set = Tracked(pm);
        if (!set.Remove(s))
        {
            set.Add(s);
        }

        if (set.Count > 0)
        {
            Open(pm);
        }
        else
        {
            pm.CloseGump<SkillTrackerGump>();
        }
    }

    public static void Open(PlayerMobile pm)
    {
        if (Tracked(pm).Count == 0)
        {
            pm.SendMessage("Tick 'track' next to skills in [myskills to follow them here.");
            pm.SendGump(new SkillBookGump(pm, false));
            return;
        }

        _tracked[pm] = (_tracked[pm].Skills, true);
        pm.SendGump(new SkillTrackerGump(pm));
    }

    public static void SetShown(PlayerMobile pm, bool show)
    {
        if (_tracked.TryGetValue(pm, out var t))
        {
            _tracked[pm] = (t.Skills, show);
        }
    }

    /// <summary>Session gain for a skill, in tenths.</summary>
    public static int SessionGain(PlayerMobile pm, SkillName s)
    {
        var start = SessionStart(pm);
        if (!start.TryGetValue(s, out var from))
        {
            start[s] = from = pm.Skills[s].BaseFixedPoint;
        }

        return pm.Skills[s].BaseFixedPoint - from;
    }

    private static Dictionary<SkillName, int> SessionStart(PlayerMobile pm)
    {
        if (!_sessionStart.TryGetValue(pm, out var d))
        {
            _sessionStart[pm] = d = new Dictionary<SkillName, int>();
        }

        return d;
    }

    [OnEvent(nameof(PlayerMobile.PlayerLoginEvent))]
    public static void OnLogin(PlayerMobile pm)
    {
        var start = SessionStart(pm);
        start.Clear();
        foreach (SkillName s in Enum.GetValues(typeof(SkillName)))
        {
            if ((int)s < pm.Skills.Length)
            {
                start[s] = pm.Skills[s].BaseFixedPoint;
            }
        }

        if (_tracked.TryGetValue(pm, out var t) && t.Show && t.Skills.Count > 0)
        {
            Timer.StartTimer(TimeSpan.FromSeconds(2), () =>
            {
                if (pm.NetState != null)
                {
                    pm.SendGump(new SkillTrackerGump(pm));
                }
            });
        }
    }

    /// <summary>Called from PlayerMobile.OnSkillChange: refreshes the tracker when a tracked skill moves.</summary>
    public static void OnSkillChange(PlayerMobile pm, SkillName s)
    {
        if (IsTracked(pm, s) && pm.HasGump<SkillTrackerGump>())
        {
            pm.SendGump(new SkillTrackerGump(pm));
        }
    }

    public override void Serialize(IGenericWriter writer)
    {
        writer.WriteEncodedInt(0);
        writer.WriteEncodedInt(_tracked.Count);
        foreach (var (pm, t) in _tracked)
        {
            writer.Write(pm);
            writer.Write(t.Show);
            writer.WriteEncodedInt(t.Skills.Count);
            foreach (var s in t.Skills)
            {
                writer.WriteEncodedInt((int)s);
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
            var show = reader.ReadBool();
            var n = reader.ReadEncodedInt();
            var set = new HashSet<SkillName>();
            for (var k = 0; k < n; k++)
            {
                set.Add((SkillName)reader.ReadEncodedInt());
            }

            if (pm != null)
            {
                _tracked[pm] = (set, show);
            }
        }
    }
}

/// <summary>Shard custom: the small skill tracker window ([skilltracker).</summary>
public class SkillTrackerGump : DynamicGump
{
    private readonly PlayerMobile _pm;

    public override bool Singleton => true;

    public SkillTrackerGump(PlayerMobile pm) : base(560, 60) => _pm = pm;

    protected override void BuildLayout(ref DynamicGumpBuilder b)
    {
        var skills = new List<SkillName>(SkillTracker.Tracked(_pm));
        skills.Sort((x, y) => string.CompareOrdinal(SkillInfo.Table[(int)x].Name, SkillInfo.Table[(int)y].Name));
        const int width = 284; // the game frame's right column
        var height = 40 + Math.Max(1, skills.Count) * 20;

        b.AddPage();
        b.AddBackground(0, 0, width, height, 9270);
        b.AddAlphaRegion(6, 6, width - 12, height - 12);
        b.AddHtml(12, 9, 150, 18, "<BASEFONT COLOR=#FFD700>Tracked skills</BASEFONT>");
        b.AddButton(width - 32, 10, 0x15E1, 0x15E5, 1); // open [myskills

        var y = 30;
        foreach (var s in skills)
        {
            var skill = _pm.Skills[s];
            var lockArt = skill.Lock switch
            {
                SkillLock.Up   => 0x983,
                SkillLock.Down => 0x985,
                _              => 0x82C
            };
            b.AddButton(12, y + 3, lockArt, lockArt, 1000 + (int)s);
            var color = skill.Base >= skill.Cap ? "#00FF00" : "#FFFFFF";
            var gain = SkillTracker.SessionGain(_pm, s);
            var gainText = gain > 0 ? $" <BASEFONT COLOR=#66FF66>+{gain / 10.0:0.0}</BASEFONT>" : "";
            b.AddHtml(30, y, 128, 18, $"<BASEFONT COLOR={color}>{skill.Name}</BASEFONT>");
            b.AddHtml(160, y, 118, 18, $"<BASEFONT COLOR={color}>{skill.Base:0.0}/{skill.Cap:0}</BASEFONT>{gainText}");
            y += 20;
        }
    }

    public override void OnResponse(NetState state, in RelayInfo info)
    {
        var id = info.ButtonID;
        if (id == 0)
        {
            SkillTracker.SetShown(_pm, false);
            return;
        }

        if (id == 1)
        {
            _pm.SendGump(new SkillBookGump(_pm, false));
        }
        else if (id >= 1000 && id < 1000 + _pm.Skills.Length)
        {
            var skill = _pm.Skills[id - 1000];
            skill.SetLockNoRelay(skill.Lock switch
            {
                SkillLock.Up   => SkillLock.Down,
                SkillLock.Down => SkillLock.Locked,
                _              => SkillLock.Up
            });
            skill.Update();
        }

        _pm.SendGump(new SkillTrackerGump(_pm));
    }
}
