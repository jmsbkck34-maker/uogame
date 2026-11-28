using System;
using Server.Targeting;

namespace Server.Custom.Talismans;

/// <summary>
/// Shard custom, staff only: [maxtalisman, then target an Ascendant talisman or a Talisman Codex.
/// Sets the talisman (or every talisman in the codex) to level 10, unlocks every sigil of its kind at
/// level and cap 15, turns on as many as the open slots allow (sigils already on stay on first) and
/// skips the attunement wait.
/// </summary>
public static class MaxTalismanCommand
{
    public static void Configure()
    {
        CommandSystem.Register("MaxTalisman", AccessLevel.GameMaster, e =>
        {
            e.Mobile.SendMessage("Target a talisman or a Talisman Codex to max out.");
            e.Mobile.Target = new MaxTarget();
        });
    }

    public static void MaxOut(AscendantTalisman t)
    {
        t.TalismanLevel = TalismanDefs.MaxLevel;
        t.Experience = 0;

        var slots = TalismanDefs.OpenSlots(TalismanDefs.MaxLevel);
        foreach (SigilKind kind in Enum.GetValues(typeof(SigilKind)))
        {
            if (TalismanDefs.Get(kind).Talisman != t.Kind)
            {
                continue;
            }

            var s = t.FindSigil(kind);
            if (s == null)
            {
                s = new SigilState { Kind = kind, Active = false };
                t.AddSigilState(s);
            }

            s.Cap = TalismanDefs.MaxSigilLevel;
            s.Level = TalismanDefs.MaxSigilLevel;
            s.Uses = 0;
        }

        // Keep sigils that were already on, then fill the remaining slots in list order.
        var active = 0;
        foreach (var s in t.Sigils)
        {
            if (s.Active)
            {
                if (active < slots)
                {
                    active++;
                }
                else
                {
                    s.Active = false;
                }
            }
        }

        foreach (var s in t.Sigils)
        {
            if (!s.Active && active < slots)
            {
                s.Active = true;
                active++;
            }
        }

        t.SaveSigils();
        t.AttuneNow();
        t.InvalidateProperties();
    }

    private class MaxTarget : Target
    {
        public MaxTarget() : base(-1, false, TargetFlags.None)
        {
        }

        protected override void OnTarget(Mobile from, object targeted)
        {
            switch (targeted)
            {
                case AscendantTalisman t:
                    MaxOut(t);
                    from.SendMessage(0x3F, $"{t.Info.Name} maxed: level 10, all sigils at 15.");
                    break;
                case TalismanCodex c:
                    foreach (var t in c.Talismans)
                    {
                        MaxOut(t);
                    }

                    from.SendMessage(0x3F, $"Maxed {c.Talismans.Count} talisman(s) in the codex.");
                    break;
                default:
                    from.SendMessage("That is not an Ascendant talisman or a Talisman Codex.");
                    break;
            }
        }
    }
}
