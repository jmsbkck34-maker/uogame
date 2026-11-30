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
/// Panels: 1 left column, 2 right column, 3 bottom bar, 5 over the world top right, 6 over the world bottom centre.
/// Order sorts within the panel (client pieces: left 0 portrait / 1 nameplate / 12 party; right 0 minimap /
/// 60 targets; bottom 0 backpack / 10 buffs / 30 journal / 100 hotbar).
/// </summary>
public static class ShardFrameSlots
{
    public const ushort PacketSub = 0x5EB2;

    private const byte Left = 1, Right = 2, Bottom = 3, WorldTop = 5, WorldBottom = 6;

    private static readonly (Type Gump, byte Panel, byte Order)[] Slots =
    {
        (typeof(Pets.CompanionBarGump), Left, 10),      // pet plate, under your portrait and nameplate
        (typeof(Pets.HeroBarGump), Left, 11),           // hero plate (party members follow, 12)
        (typeof(Prologue.QuestTrackerGump), Right, 10), // quest tracker
        (typeof(Classes.SkillTrackerGump), Right, 20),  // skill tracker
        (typeof(Assist.AssistBarGump), Right, 30),      // assistant
        (typeof(Misc.GearStatusGump), Bottom, 20),      // gear panel, the centre of the bottom bar
        (typeof(Staff.ShardCommandBar), WorldTop, 10),  // command bar, top right over the world
        (typeof(ShardHubGump), WorldBottom, 10)         // hub buttons, bottom centre over the world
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
