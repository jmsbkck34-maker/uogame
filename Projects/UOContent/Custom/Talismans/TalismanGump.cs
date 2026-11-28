using System;
using Server.Gumps;
using Server.Mobiles;
using Server.Network;

namespace Server.Custom.Talismans;

/// <summary>Shard custom: a talisman's window: level, experience, attunement and its sigils.</summary>
public class TalismanGump : DynamicGump
{
    private readonly PlayerMobile _pm;
    private readonly AscendantTalisman _talisman;

    public override bool Singleton => true;

    public TalismanGump(PlayerMobile pm, AscendantTalisman talisman) : base(60, 40)
    {
        _pm = pm;
        _talisman = talisman;
    }

    protected override void BuildLayout(ref DynamicGumpBuilder builder)
    {
        var t = _talisman;
        var sigils = t.Sigils;
        var rows = Math.Max(1, sigils.Count);
        var height = 260 + rows * 56;

        builder.AddPage();
        builder.AddBackground(0, 0, 760, height, 9270);
        builder.AddAlphaRegion(10, 10, 740, height - 20);
        builder.AddItem(25, 25, t.ItemID, t.Hue);
        builder.AddHtml(75, 20, 660, 26, $"<BASEFONT COLOR=#FFD700><BIG><B>{t.Info.Name}</B></BIG></BASEFONT>");
        builder.AddHtml(75, 46, 660, 22, $"<BASEFONT COLOR=#FFFFFF>{t.Info.Bonus}</BASEFONT>");

        var levelText = t.TalismanLevel >= TalismanDefs.MaxLevel
            ? $"Level {t.TalismanLevel} (max)"
            : $"Level {t.TalismanLevel}: {t.Experience:N0} / {TalismanDefs.ExperienceToNext(t.TalismanLevel):N0} experience";
        builder.AddHtml(30, 85, 700, 22, $"<BASEFONT COLOR=#FFD700><BIG>{levelText}</BIG></BASEFONT>");

        string status;
        if (t.Wearer != _pm)
        {
            status = "<BASEFONT COLOR=#AAAAAA>Not in use. Wear it in your talisman slot, or make it the active talisman in your codex.</BASEFONT>";
        }
        else if (t.IsAttuned)
        {
            status = "<BASEFONT COLOR=#00FF00>Attuned: its power is active.</BASEFONT>";
        }
        else
        {
            status = $"<BASEFONT COLOR=#FF8800>Attuning: active in {t.AttuneRemaining.TotalMinutes:0.0} minutes.</BASEFONT>";
            builder.AddButton(470, 110, 4005, 4007, 2);
            builder.AddHtml(505, 112, 240, 22,
                $"<BASEFONT COLOR=#FFFFFF>Attune now ({TalismanSystem.TributeGold:N0} gold)</BASEFONT>");
        }

        builder.AddHtml(30, 112, 430, 22, status);

        var slots = TalismanDefs.OpenSlots(t.TalismanLevel);
        var next = Array.Find(TalismanDefs.SlotLevels, l => l > t.TalismanLevel);
        builder.AddHtml(30, 140, 700, 22,
            $"<BASEFONT COLOR=#FFFFFF>Sigil slots: {t.ActiveCount} of {slots} in use" +
            (next > 0 ? $" (next slot opens at level {next})" : "") + "</BASEFONT>");

        builder.AddHtml(30, 170, 700, 22,
            "<BASEFONT COLOR=#AAAAAA>Sigil / level / progress</BASEFONT>");

        var y = 195;
        if (sigils.Count == 0)
        {
            builder.AddHtml(30, y, 700, 40,
                "<BASEFONT COLOR=#FFFFFF>No sigils yet. Sigil stones drop from paragons, powerful creatures, bosses and " +
                "event dungeon masters. Double-click a stone and target this talisman.</BASEFONT>");
        }

        var usable = 0;
        for (var i = 0; i < sigils.Count; i++)
        {
            var s = sigils[i];
            var color = s.Active ? "#00FF00" : "#888888";
            var progress = s.Level >= s.Cap
                ? (s.Cap >= TalismanDefs.MaxSigilLevel ? "max" : "capped: apply another sigil to raise the cap")
                : $"{s.Uses}/{TalismanDefs.SigilUsesToNext(s.Level)} uses";

            builder.AddButton(25, y, s.Active ? 2154 : 2151, s.Active ? 2151 : 2154, 100 + i);
            builder.AddHtml(60, y, 420, 22,
                $"<BASEFONT COLOR={color}><BIG>{s.Info.Name}</BIG></BASEFONT>" +
                $"<BASEFONT COLOR=#FFFFFF>  level {s.Level} / cap {s.Cap}  ({progress})</BASEFONT>");
            builder.AddHtml(60, y + 24, 520, 22, $"<BASEFONT COLOR=#CCCCCC>{s.Info.Description}</BASEFONT>");

            if (s.Info.Active && s.Active)
            {
                usable++;
                builder.AddButton(600, y + 2, 4005, 4007, 200 + i);
                builder.AddHtml(635, y + 4, 110, 22, $"<BASEFONT COLOR=#FFD700>Use ([sigil {usable})</BASEFONT>");
            }

            y += 56;
        }

        builder.AddHtml(30, height - 55, 700, 40,
            "<BASEFONT COLOR=#AAAAAA>Click the round button to switch a sigil on or off. Six identical sigil stones fuse " +
            "into a stronger one: type [fusesigils. Talismans never work against players, and fighting a player " +
            "makes them attune again.</BASEFONT>");
    }

    public override void OnResponse(NetState state, in RelayInfo info)
    {
        var t = _talisman;
        if (t.Deleted || !t.IsOwnedBy(_pm))
        {
            return;
        }

        var id = info.ButtonID;
        if (id == 0)
        {
            return;
        }

        if (id == 2)
        {
            if (t.Wearer != _pm || t.IsAttuned)
            {
                // nothing to do
            }
            else if (Banker.Withdraw(_pm, TalismanSystem.TributeGold))
            {
                t.AttuneNow();
                _pm.SendMessage(0x8A5, "You pay the tribute. Your talisman awakens.");
                _pm.FixedParticles(0x376A, 9, 32, 5030, EffectLayer.Waist);
            }
            else
            {
                _pm.SendMessage(0x22, $"You need {TalismanSystem.TributeGold:N0} gold in your bank.");
            }
        }
        else if (id >= 100 && id < 100 + t.Sigils.Count)
        {
            var error = t.ToggleSigil(t.Sigils[id - 100].Kind);
            if (error != null)
            {
                _pm.SendMessage(0x22, error);
            }
        }
        else if (id >= 200 && id < 200 + t.Sigils.Count)
        {
            TalismanSystem.UseSigil(_pm, t, t.Sigils[id - 200]);
        }

        _pm.SendGump(new TalismanGump(_pm, t));
    }
}
