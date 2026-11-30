using System;
using System.Buffers;
using System.Collections.Generic;
using Server.Mobiles;
using Server.Network;

namespace Server.Custom.Misc;

/// <summary>
/// Shard custom: your body follows how you eat. Build runs 0 (thin) to 100 (heavy), 50 is average.
/// Every hunger tick (5 minutes online): stuffed (hunger 18+) adds 1; normally fed drifts back toward
/// average; hungry (7 or less) takes 1 off, starving (0) takes 2. Eating when already full adds a bit more.
/// Our client draws the body narrower or wider from it (0xBF sub 0x5EB0: serial, build byte).
/// [build shows yours; staff [setbuild 0-100.
/// </summary>
public class BodyBuild : GenericPersistence
{
    public const ushort PacketSub = 0x5EB0;
    public const double Average = 50.0;

    private static readonly Dictionary<Mobile, double> _builds = new();

    // Character travel (Custom/Travel/CharacterTravel.cs).
    internal static void RegisterTravelBuild() => Server.Custom.Travel.CharacterTravel.Register("build",
        pm => Server.Custom.Travel.CharacterTravel.Out(_builds, (Mobile)pm), (pm, n) => Server.Custom.Travel.CharacterTravel.In(_builds, (Mobile)pm, n));
    private static BodyBuild _persistence;

    public BodyBuild() : base("ShardBodyBuild", 10)
    {
    }

    public static void Configure()
    {
        _persistence = new BodyBuild();
        CommandSystem.Register("Build", AccessLevel.Player, e =>
        {
            var b = Get(e.Mobile);
            e.Mobile.SendMessage(0x59, $"You look {Describe(b)} ({b:F0}/100). " +
                                       "Eating when full fills you out; going hungry slims you down.");
        });
        CommandSystem.Register("SetBuild", AccessLevel.GameMaster, e =>
        {
            if (e.Length == 1 && double.TryParse(e.GetString(0), out var v))
            {
                Set(e.Mobile, v);
                e.Mobile.SendMessage($"Build set to {Get(e.Mobile):F0}.");
            }
            else
            {
                e.Mobile.SendMessage("Usage: [setbuild 0-100 (0 thin, 50 average, 100 heavy)");
            }
        });

        OutgoingMobilePackets.MobileIncomingHook += (ns, beheld) =>
        {
            if (beheld is PlayerMobile && _builds.TryGetValue(beheld, out var b) && (int)Math.Round(b) != (int)Average)
            {
                Send(ns, beheld, b);
            }
        };
    }

    public static double Get(Mobile m) => _builds.TryGetValue(m, out var b) ? b : Average;

    public static string Describe(double b) => b switch
    {
        < 20 => "very thin",
        < 38 => "slim",
        <= 62 => "average",
        <= 80 => "well-fed",
        _ => "heavy"
    };

    public static void Set(Mobile m, double value)
    {
        if (m is not PlayerMobile)
        {
            return;
        }

        value = Math.Clamp(value, 0, 100);
        var old = Get(m);
        _builds[m] = value;

        if ((int)Math.Round(old) != (int)Math.Round(value))
        {
            Broadcast(m, value);
        }

        if (Describe(old) != Describe(value))
        {
            m.SendMessage(0x59, value > old ? $"Your clothes feel tighter: you look {Describe(value)}." : $"Your belt needs a new notch: you look {Describe(value)}.");
        }
    }

    /// <summary>Food.Eat calls this after a meal (hunger is the value before eating).</summary>
    public static void OnAte(Mobile m, int fillFactor, int hungerBefore)
    {
        if (hungerBefore >= 15)
        {
            Set(m, Get(m) + 0.5 * Math.Max(1, fillFactor));
        }
    }

    /// <summary>FoodDecay calls this every hunger tick.</summary>
    public static void OnHungerTick(Mobile m)
    {
        if (m is not PlayerMobile || !m.Alive)
        {
            return;
        }

        var b = Get(m);
        var h = m.Hunger;
        if (h >= 18)
        {
            b += 1;
        }
        else if (h <= 0)
        {
            b -= 2;
        }
        else if (h <= 7)
        {
            b -= 1;
        }
        else
        {
            b += Math.Clamp(Average - b, -0.5, 0.5); // a normal diet drifts you back to average
        }

        Set(m, b);
    }

    private static void Broadcast(Mobile m, double value)
    {
        if (m.Map == null || m.Map == Map.Internal)
        {
            return;
        }

        foreach (var ns in m.Map.GetClientsInRange(m.Location))
        {
            if (ns.Mobile != null && ns.Mobile.CanSee(m))
            {
                Send(ns, m, value);
            }
        }
    }

    private static void Send(NetState ns, Mobile m, double value)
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
        w.Write((byte)Math.Round(value));
        ns.Send(w.Span);
    }

    public override void Serialize(IGenericWriter writer)
    {
        writer.WriteEncodedInt(0);
        var live = new List<(Mobile, double)>();
        foreach (var (m, b) in _builds)
        {
            if (!m.Deleted)
            {
                live.Add((m, b));
            }
        }

        writer.WriteEncodedInt(live.Count);
        foreach (var (m, b) in live)
        {
            writer.Write(m);
            writer.Write(b);
        }
    }

    public override void Deserialize(IGenericReader reader)
    {
        reader.ReadEncodedInt();
        var count = reader.ReadEncodedInt();
        for (var i = 0; i < count; i++)
        {
            var m = reader.ReadEntity<Mobile>();
            var b = reader.ReadDouble();
            if (m != null)
            {
                _builds[m] = b;
            }
        }
    }
}
