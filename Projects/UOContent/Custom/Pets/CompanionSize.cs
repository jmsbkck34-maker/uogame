using System;
using System.Buffers;
using Server.Mobiles;
using Server.Network;

namespace Server.Custom.Pets;

/// <summary>
/// A cat or dog companion grows 1% bigger per level, up to level 25 (25% bigger).
/// Our client draws it scaled (0xBF sub 0x5EB1: serial, size percent).
/// </summary>
public static class CompanionSize
{
    public const ushort PacketSub = 0x5EB1;
    public const int GrowUntilLevel = 25;

    public static void Configure()
    {
        OutgoingMobilePackets.MobileIncomingHook += (ns, beheld) =>
        {
            if (beheld is BaseCreature bc && PercentOf(bc) is var pct and > 100)
            {
                Send(ns, bc, pct);
            }
        };
    }

    public static int PercentOf(BaseCreature c) =>
        c is { Controlled: true } && Companions.IsCompanion(c) && !CompanionEvolution.ShowsForm(c)
            ? 100 + Math.Clamp(Companions.LevelOf(c), 0, GrowUntilLevel)
            : 100; // the evolved model is drawn bigger itself

    /// <summary>Tell everyone nearby its new size (after a level up).</summary>
    public static void Broadcast(BaseCreature c)
    {
        if (c.Map == null || c.Map == Map.Internal)
        {
            return;
        }

        var pct = PercentOf(c);
        foreach (var ns in c.Map.GetClientsInRange(c.Location))
        {
            if (ns.Mobile?.CanSee(c) == true)
            {
                Send(ns, c, pct);
            }
        }
    }

    private static void Send(NetState ns, Mobile m, int pct)
    {
        if (ns.CannotSendPackets())
        {
            return;
        }

        var w = new SpanWriter(stackalloc byte[10]);
        w.Write((byte)0xBF);
        w.Write((ushort)10);
        w.Write(PacketSub);
        w.Write(m.Serial);
        w.Write((byte)Math.Clamp(pct, 50, 200));
        ns.Send(w.Span);
    }
}
