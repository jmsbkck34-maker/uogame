using System;
using System.Collections.Generic;
using ModernUO.CodeGeneratedEvents;
using ModernUO.Serialization;
using Server.Gumps;
using Server.Mobiles;
using Server.Network;
using Server.Targeting;

namespace Server.Custom.Talismans;

/// <summary>
/// Shard custom: the Talisman Codex. Worn in the talisman slot on the paperdoll, it holds up to five
/// Ascendant talismans and runs one of them at a time. Switching starts the normal attunement.
/// Every character is given one once. Double-click it (or type [talisman) to manage your talismans.
/// </summary>
[SerializationGenerator(0, false)]
public partial class TalismanCodex : Item
{
    public const int MaxTalismans = 5;

    [SerializableField(0, setter: "private")]  // generates Talismans
    private List<AscendantTalisman> _talismans;

    [SerializableField(1)]
    [SerializedCommandProperty(AccessLevel.GameMaster)]
    private int _activeIndex;

    [Constructible]
    public TalismanCodex() : base(0x2F59)
    {
        Hue = 0x8A5;
        Layer = Layer.Talisman;
        LootType = LootType.Blessed;
        _talismans = new List<AscendantTalisman>();
        _activeIndex = -1;
    }

    public override string DefaultName => "a Talisman Codex";

    public override double DefaultWeight => 0.0;


    /// <summary>The talisman whose power the codex is running, or null.</summary>
    public AscendantTalisman Active =>
        _activeIndex >= 0 && _activeIndex < _talismans.Count ? _talismans[_activeIndex] : null;

    [AfterDeserialization]
    private void AfterDeserialization()
    {
        _talismans ??= new List<AscendantTalisman>();
        var active = Active;
        _talismans.RemoveAll(t => t == null || t.Deleted);
        _activeIndex = active == null ? -1 : _talismans.IndexOf(active);

        foreach (var t in _talismans)
        {
            t.HeldIn = this;
        }
    }

    public bool IsOwnedBy(Mobile m) => Parent == m || IsChildOf(m.Backpack);

    public AscendantTalisman FindKind(TalismanKind kind) => _talismans.Find(t => t.Kind == kind);

    /// <summary>Puts a talisman from the backpack into the codex. Returns an error message, or null.</summary>
    public string Deposit(PlayerMobile pm, AscendantTalisman t)
    {
        if (t == null || t.Deleted || t.HeldIn != null)
        {
            return "That talisman can't be added.";
        }

        if (!t.IsChildOf(pm.Backpack))
        {
            return "The talisman must be in your backpack. Take it off first if you are wearing it.";
        }

        if (t.BoundTo != null && t.BoundTo != pm && pm.AccessLevel < AccessLevel.GameMaster)
        {
            return "That talisman is bound to someone else.";
        }

        if (_talismans.Count >= MaxTalismans)
        {
            return $"The codex holds at most {MaxTalismans} talismans.";
        }

        if (!Server.Custom.Classes.ShardClasses.CanUse(pm, t, out var classReason))
        {
            return classReason;
        }

        t.Internalize();
        t.HeldIn = this;
        _talismans.Add(t);
        this.MarkDirty();
        pm.SendMessage(0x8A5, $"You place the {t.Info.Name} in your codex.");

        if (Active == null && Parent == pm)
        {
            Activate(pm, _talismans.Count - 1);
        }

        return null;
    }

    /// <summary>Takes a talisman out into the backpack.</summary>
    public void Withdraw(PlayerMobile pm, int index)
    {
        if (index < 0 || index >= _talismans.Count)
        {
            return;
        }

        var t = _talismans[index];
        var wasActive = index == _activeIndex;

        _talismans.RemoveAt(index);
        this.MarkDirty();
        t.HeldIn = null;
        ActiveIndex = wasActive ? -1 : _activeIndex > index ? _activeIndex - 1 : _activeIndex;

        pm.AddToBackpack(t);
        pm.SendMessage(0x8A5, $"You take the {t.Info.Name} out of your codex.");
    }

    /// <summary>Makes a held talisman the active one. It must attune again, as if newly worn.</summary>
    public void Activate(PlayerMobile pm, int index)
    {
        if (index < 0 || index >= _talismans.Count)
        {
            return;
        }

        if (Parent != pm)
        {
            pm.SendMessage(0x22, "Wear the codex in your talisman slot first.");
            return;
        }

        if (index == _activeIndex)
        {
            return;
        }

        var t = _talismans[index];
        if (!Server.Custom.Classes.ShardClasses.CanUse(pm, t, out var reason))
        {
            pm.SendMessage(0x22, reason);
            return;
        }

        ActiveIndex = index;
        t.BoundTo ??= pm;
        t.StartAttunement(TalismanSystem.AttuneTime);
        pm.SendMessage(0x8A5,
            $"Your codex turns to the {t.Info.Name}. Its power awakens in {TalismanSystem.AttuneTime.TotalMinutes:0} minutes " +
            "(or pay a tribute in its window).");
        pm.PlaySound(0x1F5);
    }

    public override void OnAdded(IEntity parent)
    {
        base.OnAdded(parent);

        if (parent is PlayerMobile pm && Active is { } t)
        {
            t.BoundTo ??= pm;
            t.StartAttunement(TalismanSystem.AttuneTime);
            pm.SendMessage(0x8A5,
                $"Your codex begins attuning to the {t.Info.Name}. Its power awakens in {TalismanSystem.AttuneTime.TotalMinutes:0} minutes.");
        }
    }

    public override bool OnDragDrop(Mobile from, Item dropped)
    {
        if (dropped is AscendantTalisman t && from is PlayerMobile pm && IsOwnedBy(pm))
        {
            var error = Deposit(pm, t);
            if (error != null)
            {
                pm.SendMessage(0x22, error);
                return false;
            }

            return true;
        }

        return base.OnDragDrop(from, dropped);
    }

    public override void OnDoubleClick(Mobile from)
    {
        if (from is PlayerMobile pm && (IsOwnedBy(pm) || pm.AccessLevel >= AccessLevel.GameMaster))
        {
            pm.SendGump(new TalismanCodexGump(pm, this));
        }
        else
        {
            from.SendMessage("The codex must be in your backpack or worn.");
        }
    }

    public override void OnDelete()
    {
        // Never lose the talismans with the codex: hand them back, or drop them where it was.
        var owner = RootParent as Mobile;
        foreach (var t in _talismans)
        {
            if (t == null || t.Deleted)
            {
                continue;
            }

            t.HeldIn = null;
            if (owner != null)
            {
                owner.AddToBackpack(t);
            }
            else if (Map != null && Map != Map.Internal)
            {
                t.MoveToWorld(GetWorldLocation(), Map);
            }
            else
            {
                t.Delete();
            }
        }

        _talismans.Clear();
        base.OnDelete();
    }

    public override void GetProperties(IPropertyList list)
    {
        base.GetProperties(list);
        list.Add($"{_talismans.Count} / {MaxTalismans} talismans");
        if (Active is { } t)
        {
            list.Add($"Active: {t.Info.Name} (level {t.TalismanLevel})");
        }
    }

    public override void OnSingleClick(Mobile from)
    {
        base.OnSingleClick(from);
        LabelTo(from, Active is { } t ? $"active: {t.Info.Name}" : $"{_talismans.Count} talismans");
    }

    /// <summary>Every character gets one codex, once.</summary>
    [OnEvent(nameof(PlayerMobile.PlayerLoginEvent))]
    public static void OnLogin(PlayerMobile pm)
    {
        // With classes on, a character only ever uses one talisman, so the codex isn't handed out.
        if (TalismanSystem.Enabled && !Server.Custom.Classes.ShardClasses.Enabled && ShardData.SetFlag(pm, "talismancodex"))
        {
            pm.AddToBackpack(new TalismanCodex());
            pm.SendMessage(0x8A5,
                "A Talisman Codex has been placed in your backpack. Wear it in your talisman slot to hold and switch your talismans.");
        }
    }
}

public class TalismanCodexGump : DynamicGump
{
    private readonly PlayerMobile _pm;
    private readonly TalismanCodex _codex;

    public override bool Singleton => true;

    public TalismanCodexGump(PlayerMobile pm, TalismanCodex codex) : base(60, 40)
    {
        _pm = pm;
        _codex = codex;
    }

    protected override void BuildLayout(ref DynamicGumpBuilder builder)
    {
        var c = _codex;
        var list = c.Talismans;
        var rows = Math.Max(1, list.Count);
        var height = 200 + rows * 60;

        builder.AddPage();
        builder.AddBackground(0, 0, 760, height, 9270);
        builder.AddAlphaRegion(10, 10, 740, height - 20);
        builder.AddItem(25, 25, c.ItemID, c.Hue);
        builder.AddHtml(75, 20, 660, 26, "<BASEFONT COLOR=#FFD700><BIG><B>Talisman Codex</B></BIG></BASEFONT>");
        builder.AddHtml(75, 46, 660, 22,
            $"<BASEFONT COLOR=#FFFFFF>Holds up to {TalismanCodex.MaxTalismans} talismans and runs one at a time.</BASEFONT>");

        var worn = c.Parent == _pm
            ? "<BASEFONT COLOR=#00FF00>Worn in your talisman slot.</BASEFONT>"
            : "<BASEFONT COLOR=#FF8800>Not worn: put it on in your talisman slot to use the active talisman.</BASEFONT>";
        builder.AddHtml(30, 80, 700, 22, worn);

        var y = 115;
        if (list.Count == 0)
        {
            builder.AddHtml(30, y + 10, 700, 40,
                "<BASEFONT COLOR=#AAAAAA><BIG>The codex is empty. Add a talisman from your backpack.</BIG></BASEFONT>");
        }

        for (var i = 0; i < list.Count; i++)
        {
            var t = list[i];
            var active = t == c.Active;
            builder.AddItem(30, y + 5, t.ItemID, t.Hue);

            var state = !active ? "<BASEFONT COLOR=#AAAAAA>resting</BASEFONT>"
                : t.IsAttuned ? "<BASEFONT COLOR=#00FF00>active</BASEFONT>"
                : c.Parent == _pm ? $"<BASEFONT COLOR=#FF8800>attuning, {t.AttuneRemaining.TotalMinutes:0.0} min</BASEFONT>"
                : "<BASEFONT COLOR=#FF8800>active (codex not worn)</BASEFONT>";

            builder.AddHtml(80, y + 4, 330, 22,
                $"<BASEFONT COLOR={(active ? "#FFD700" : "#FFFFFF")}><BIG>{t.Info.Name}</BIG></BASEFONT>");
            builder.AddHtml(80, y + 28, 330, 22,
                $"<BASEFONT COLOR=#FFFFFF>Level {t.TalismanLevel}, {t.Sigils.Count} sigils - </BASEFONT>{state}");

            if (!active)
            {
                builder.AddButton(420, y + 10, 4005, 4007, 100 + i);
                builder.AddHtml(455, y + 12, 90, 22, "<BASEFONT COLOR=#FFFFFF>Use</BASEFONT>");
            }

            builder.AddButton(520, y + 10, 4011, 4013, 200 + i);
            builder.AddHtml(555, y + 12, 80, 22, "<BASEFONT COLOR=#FFFFFF>Open</BASEFONT>");
            builder.AddButton(630, y + 10, 4017, 4019, 300 + i);
            builder.AddHtml(665, y + 12, 80, 22, "<BASEFONT COLOR=#FFFFFF>Take out</BASEFONT>");
            y += 60;
        }

        if (list.Count < TalismanCodex.MaxTalismans)
        {
            builder.AddButton(30, height - 75, 4005, 4007, 1);
            builder.AddHtml(65, height - 73, 500, 22, "<BASEFONT COLOR=#FFFFFF><BIG>Add a talisman from your backpack</BIG></BASEFONT>");
        }

        builder.AddHtml(30, height - 45, 700, 30,
            "<BASEFONT COLOR=#AAAAAA>Switching talismans starts a new attunement. You can also drop a talisman on the codex, " +
            "or target the codex with a sigil stone.</BASEFONT>");
    }

    public override void OnResponse(NetState state, in RelayInfo info)
    {
        var c = _codex;
        if (c.Deleted || !c.IsOwnedBy(_pm))
        {
            return;
        }

        var id = info.ButtonID;
        var n = c.Talismans.Count;

        if (id == 0)
        {
            return;
        }

        if (id == 1)
        {
            _pm.SendMessage("Target a talisman in your backpack.");
            _pm.Target = new DepositTarget(c);
            return;
        }

        if (id >= 100 && id < 100 + n)
        {
            c.Activate(_pm, id - 100);
        }
        else if (id >= 200 && id < 200 + n)
        {
            _pm.SendGump(new TalismanGump(_pm, c.Talismans[id - 200]));
        }
        else if (id >= 300 && id < 300 + n)
        {
            c.Withdraw(_pm, id - 300);
        }

        _pm.SendGump(new TalismanCodexGump(_pm, c));
    }

    private class DepositTarget : Target
    {
        private readonly TalismanCodex _codex;

        public DepositTarget(TalismanCodex codex) : base(2, false, TargetFlags.None) => _codex = codex;

        protected override void OnTarget(Mobile from, object targeted)
        {
            if (from is not PlayerMobile pm || _codex.Deleted || !_codex.IsOwnedBy(pm))
            {
                return;
            }

            var error = targeted is AscendantTalisman t ? _codex.Deposit(pm, t) : "That isn't an Ascendant talisman.";
            if (error != null)
            {
                pm.SendMessage(0x22, error);
            }

            pm.SendGump(new TalismanCodexGump(pm, _codex));
        }
    }
}
