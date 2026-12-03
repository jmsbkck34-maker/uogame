using System;
using System.Collections.Generic;
using System.Text;
using ModernUO.Serialization;
using Server.Gumps;
using Server.Mobiles;

namespace Server.Custom.Talismans;

/// <summary>One sigil applied to a talisman: its level, progress toward the next level, cap and whether it is active.</summary>
public class SigilState
{
    public SigilKind Kind { get; init; }
    public int Level { get; set; }
    public int Uses { get; set; }
    public int Cap { get; set; }
    public bool Active { get; set; }

    public SigilInfo Info => TalismanDefs.Get(Kind);
}

/// <summary>
/// Shard custom: an Ascendant talisman. Worn in the talisman slot, it levels 1 to 10 from damage
/// its wearer deals to creatures, opens up to four sigil slots, and is bound to the first
/// character who wears it. Double-click it for its window.
/// </summary>
[SerializationGenerator(0, false)]
public partial class AscendantTalisman : Item
{
    [SerializableField(0)]
    [SerializedCommandProperty(AccessLevel.GameMaster)]
    private TalismanKind _kind;

    [SerializableField(1)]
    [SerializedCommandProperty(AccessLevel.GameMaster)]
    private int _talismanLevel;

    [SerializableField(2)]
    [SerializedCommandProperty(AccessLevel.GameMaster)]
    private int _experience;

    [SerializableField(3)]
    [SerializedCommandProperty(AccessLevel.GameMaster)]
    private Mobile _boundTo;

    [SerializableField(4)]
    private string _sigilData;

    [SerializableField(5)]
    [SerializedCommandProperty(AccessLevel.GameMaster)]
    private DateTime _attunedAt;

    private List<SigilState> _sigils;

    [Constructible(AccessLevel.GameMaster)]
    public AscendantTalisman(TalismanKind kind = TalismanKind.Warlord) : base(TalismanDefs.Get(kind).ItemId)
    {
        _kind = kind;
        _talismanLevel = 1;
        Hue = TalismanDefs.Get(kind).Hue;
        Layer = Layer.Talisman;
        LootType = LootType.Blessed;
        Weight = 1.0;
        _sigilData = "";
    }

    public TalismanInfo Info => TalismanDefs.Get(_kind);

    public override string DefaultName => Info.Name;

    public IReadOnlyList<SigilState> Sigils => GetSigils();

    /// <summary>True once the attunement wait after putting it on (or after PvP) has passed.</summary>
    public bool IsAttuned => Wearer != null && Core.Now >= _attunedAt;

    /// <summary>The codex holding this talisman (not saved: the codex sets it when loaded).</summary>
    public TalismanCodex HeldIn { get; internal set; }

    /// <summary>Who this talisman is working for: worn directly, or the active talisman of a worn codex.</summary>
    public Mobile Wearer =>
        Parent as Mobile ?? (HeldIn is { Deleted: false, Parent: Mobile m } c && c.Active == this ? m : null);

    /// <summary>Worn, in the backpack, or held in a codex the player has.</summary>
    public bool IsOwnedBy(Mobile m) =>
        IsChildOf(m.Backpack) || Parent == m || HeldIn is { Deleted: false } c && c.IsOwnedBy(m);

    public TimeSpan AttuneRemaining => _attunedAt > Core.Now ? _attunedAt - Core.Now : TimeSpan.Zero;

    public void StartAttunement(TimeSpan wait) => AttunedAt = Core.Now + wait;

    public void AttuneNow() => AttunedAt = Core.Now;

    // ------------------------------------------------------------------ sigils

    private List<SigilState> GetSigils()
    {
        if (_sigils != null)
        {
            return _sigils;
        }

        _sigils = new List<SigilState>();
        foreach (var entry in (_sigilData ?? "").Split('|', StringSplitOptions.RemoveEmptyEntries))
        {
            var p = entry.Split(',');
            if (p.Length == 5 && int.TryParse(p[0], out var kind) && Enum.IsDefined(typeof(SigilKind), kind))
            {
                _sigils.Add(new SigilState
                {
                    Kind = (SigilKind)kind,
                    Level = int.Parse(p[1]),
                    Uses = int.Parse(p[2]),
                    Cap = TalismanDefs.MaxSigilLevel, // caps were removed: every unlocked sigil can reach the top
                    Active = p[4] == "1"
                });
            }
        }

        return _sigils;
    }

    public void SaveSigils()
    {
        var sb = new StringBuilder();
        foreach (var s in GetSigils())
        {
            sb.Append((int)s.Kind).Append(',').Append(s.Level).Append(',').Append(s.Uses).Append(',')
                .Append(s.Cap).Append(',').Append(s.Active ? '1' : '0').Append('|');
        }

        SigilData = sb.ToString();
    }

    public SigilState FindSigil(SigilKind kind) => GetSigils().Find(s => s.Kind == kind);

    /// <summary>Adds a sigil directly (staff tools). Call <see cref="SaveSigils"/> afterwards.</summary>
    public void AddSigilState(SigilState s) => GetSigils().Add(s);

    /// <summary>The active sigil of a kind, or null.</summary>
    public SigilState ActiveSigil(SigilKind kind)
    {
        var s = FindSigil(kind);
        return s is { Active: true } ? s : null;
    }

    public int ActiveCount
    {
        get
        {
            var n = 0;
            foreach (var s in GetSigils())
            {
                if (s.Active)
                {
                    n++;
                }
            }

            return n;
        }
    }

    /// <summary>
    /// Applies a sigil stone. One stone of any quality unlocks a sigil, which then levels from use all the
    /// way to the top level. A stone for a sigil already unlocked adds levels at once: faint +1, bright +2,
    /// radiant +3. Returns an error message, or null on success.
    /// </summary>
    public string ApplySigil(SigilKind kind, SigilQuality quality)
    {
        if (this is Server.Custom.Prologue.TrialTalisman)
        {
            return "That sliver is only borrowed. Use sigil stones on your own class talisman.";
        }

        if (_kind == TalismanKind.Adventurer && !TalismanSystem.AdventurerBorrows(TalismanDefs.Get(kind).Talisman))
        {
            return "An Adventurer's talisman holds sigils of the Bulwark, Warlord, Hunter, Assassin, Archmage and Cleric only.";
        }

        if (_kind != TalismanKind.Adventurer && TalismanDefs.Get(kind).Talisman != _kind)
        {
            return $"That sigil belongs to the {TalismanDefs.Get(TalismanDefs.Get(kind).Talisman).Name}.";
        }

        var s = FindSigil(kind);
        if (s == null)
        {
            s = new SigilState { Kind = kind, Level = 1, Cap = MaxSigilLevel };
            s.Active = ActiveCount < Slots;
            GetSigils().Add(s);
            SaveSigils();
            return null;
        }

        if (s.Level >= MaxSigilLevel)
        {
            return "That sigil is already at its highest level.";
        }

        var levels = quality switch
        {
            SigilQuality.Faint  => 1,
            SigilQuality.Bright => 2,
            _                   => 3
        };

        s.Cap = MaxSigilLevel;
        s.Level = Math.Min(MaxSigilLevel, s.Level + levels);
        s.Uses = 0;
        SaveSigils();
        return null;
    }

    /// <summary>Active sigil slots open now: an Adventurer holds 2 at most (borrowed sigils).</summary>
    public int Slots => _kind == TalismanKind.Adventurer
        ? Math.Min(2, TalismanDefs.OpenSlots(_talismanLevel))
        : TalismanDefs.OpenSlots(_talismanLevel);

    /// <summary>Borrowed sigils on an Adventurer's talisman stop at level 8 (reduced strength).</summary>
    public int MaxSigilLevel => _kind == TalismanKind.Adventurer ? 8 : TalismanDefs.MaxSigilLevel;

    /// <summary>Turns a sigil on or off. Returns an error message, or null on success.</summary>
    public string ToggleSigil(SigilKind kind)
    {
        var s = FindSigil(kind);
        if (s == null)
        {
            return "That sigil isn't on this talisman.";
        }

        if (!s.Active && ActiveCount >= Slots)
        {
            return "All your open sigil slots are in use. Turn another sigil off first.";
        }

        s.Active = !s.Active;
        SaveSigils();
        return null;
    }

    /// <summary>Counts one use of a sigil toward its next level.</summary>
    public void AddSigilUse(Mobile m, SigilState s)
    {
        if (s.Level >= s.Cap)
        {
            return;
        }

        s.Uses++;
        if (TryLevelSigil(s))
        {
            m.SendMessage(0x8A5, $"Your {s.Info.Name} sigil has reached level {s.Level}!");
            m.PlaySound(0x1F7);
        }

        SaveSigils();
    }

    private static bool TryLevelSigil(SigilState s)
    {
        var leveled = false;
        while (s.Level < s.Cap && s.Uses >= TalismanDefs.SigilUsesToNext(s.Level))
        {
            s.Uses -= TalismanDefs.SigilUsesToNext(s.Level);
            s.Level++;
            leveled = true;
        }

        return leveled;
    }

    // ------------------------------------------------------------------ talisman experience

    public void AddExperience(Mobile m, int amount)
    {
        if (amount <= 0 || _talismanLevel >= TalismanDefs.MaxLevel)
        {
            return;
        }

        var xp = _experience + amount;
        var level = _talismanLevel;
        var leveled = false;
        while (level < TalismanDefs.MaxLevel && xp >= TalismanDefs.ExperienceToNext(level))
        {
            xp -= TalismanDefs.ExperienceToNext(level);
            level++;
            leveled = true;
        }

        if (level >= TalismanDefs.MaxLevel)
        {
            xp = 0;
        }

        Experience = xp;
        if (leveled)
        {
            var oldSlots = TalismanDefs.OpenSlots(_talismanLevel);
            TalismanLevel = level;
            m.SendMessage(0x8A5, $"Your {Info.Name} has reached level {level}!");
            m.FixedParticles(0x376A, 9, 32, 5030, EffectLayer.Waist);
            m.PlaySound(0x1F7);
            if (TalismanDefs.OpenSlots(level) > oldSlots)
            {
                m.SendMessage(0x8A5, "A new sigil slot has opened.");
            }
        }
    }

    // ------------------------------------------------------------------ item behaviour

    public override bool CanEquip(Mobile m)
    {
        if (_boundTo != null && _boundTo != m && m.AccessLevel < AccessLevel.GameMaster)
        {
            m.SendMessage(0x22, "This talisman is bound to someone else.");
            return false;
        }

        if (!Server.Custom.Classes.ShardClasses.CanUse(m, this, out var reason))
        {
            m.SendMessage(0x22, reason);
            return false;
        }

        return base.CanEquip(m);
    }

    public override void OnAdded(IEntity parent)
    {
        base.OnAdded(parent);

        if (parent is PlayerMobile pm && this is not Server.Custom.Prologue.TrialTalisman)
        {
            BoundTo ??= pm;
            StartAttunement(TalismanSystem.AttuneTime);
            pm.SendMessage(0x8A5,
                $"You begin attuning to the {Info.Name}. Its power awakens in {TalismanSystem.AttuneTime.TotalMinutes:0} minutes " +
                "(or pay a tribute in its window to attune now).");
        }
    }

    public override void OnDoubleClick(Mobile from)
    {
        if (from is PlayerMobile pm && (IsOwnedBy(pm) || pm.AccessLevel >= AccessLevel.GameMaster))
        {
            pm.SendGump(new TalismanGump(pm, this));
        }
        else
        {
            from.SendMessage("The talisman must be in your backpack or worn.");
        }
    }

    public override void OnSingleClick(Mobile from)
    {
        base.OnSingleClick(from);
        LabelTo(from, $"level {_talismanLevel}{(_boundTo != null ? $" - bound to {_boundTo.Name}" : "")}");
    }

    public override void GetProperties(IPropertyList list)
    {
        base.GetProperties(list);
        list.Add($"Level {_talismanLevel}");
        if (_boundTo != null)
        {
            list.Add($"Bound to {_boundTo.Name}");
        }
    }
}
