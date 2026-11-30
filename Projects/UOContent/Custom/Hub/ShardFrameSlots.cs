using System;
using System.Buffers;
using ModernUO.CodeGeneratedEvents;
using Server.Gumps;
using Server.Mobiles;
using Server.Network;

namespace Server.Custom.Hub;

/// <summary>
/// The one-UI game frame (our client's ShardFrameGump) docks server windows into fixed slots.
/// At login the server tells the client which slot each of its HUD windows goes in, by gump type id
/// (0xBF sub 0x5EB2: count, then type id, panel, order). Add a row here to dock a new server window.
/// Panels: 1 left column, 2 right column, 3 bottom bar. Order sorts within the panel (client pieces use
/// left 0 status / 1 your health / 40 buffs / 60 targets; right 0 minimap / 200 backpack; bottom 0 journal /
/// 5 hotbar / 90 menu bar).
/// </summary>
public static class ShardFrameSlots
{
    public const ushort PacketSub = 0x5EB2;

    private const byte Left = 1, Right = 2, Bottom = 3;

    private static readonly (Type Gump, byte Panel, byte Order)[] Slots =
    {
        (typeof(Pets.CompanionBarGump), Left, 10),     // pet plate, under your status
        (typeof(Pets.HeroBarGump), Left, 11),          // hero plate
        (typeof(Assist.AssistBarGump), Left, 30),      // assistant bar
        (typeof(Prologue.QuestTrackerGump), Right, 10), // quest tracker, under the minimap
        (typeof(Classes.SkillTrackerGump), Right, 20), // skill tracker
        (typeof(ShardHubGump), Bottom, 10),            // hub buttons
        (typeof(Staff.ShardCommandBar), Bottom, 20)    // staff command bar
    };

    [OnEvent(nameof(PlayerMobile.PlayerLoginEvent))]
    public static void OnLogin(PlayerMobile pm) => Send(pm.NetState);

    public static void Send(NetState ns)
    {
        if (ns == null || ns.CannotSendPackets())
        {
            return;
        }

        var length = 1 + 2 + 2 + 2 + Slots.Length * 6;
        var w = new SpanWriter(stackalloc byte[length]);
        w.Write((byte)0xBF);
        w.Write((ushort)length);
        w.Write(PacketSub);
        w.Write((ushort)Slots.Length);
        foreach (var (gump, panel, order) in Slots)
        {
            w.Write((uint)BaseGump.GetTypeId(gump));
            w.Write(panel);
            w.Write(order);
        }

        ns.Send(w.Span);
    }
}
