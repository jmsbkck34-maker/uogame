using System;
using Server.Custom.Dungeons;
using Server.Items;
using Server.Mobiles;
using Server.Regions;

namespace Server.Custom.Prologue;

/// <summary>
/// Shard custom: Kaelin's Sanctum, a cave study carved by MapForge into the void east of the custom
/// dungeons (tools/mapforge/dungeons.json, "sanctums"). Kaelin and the Talisman Shrine live here and
/// new characters arrive here. No fighting inside. A gate beside the West Britain Bank leads in and a
/// gate inside leads back; every character also gets a Shardwalker's Runebook marked for both.
/// </summary>
public static class KaelinSanctum
{
    public static readonly Point3D Center = new(7022, 3772, 0);
    public static readonly Rectangle2D Area = new(new Point2D(7002, 3752), new Point2D(7043, 3793));

    public static Point3D KaelinSpot => new(Center.X - 1, Center.Y - 1, 0);
    public static Point3D ShrineSpot => new(Center.X + 1, Center.Y - 1, 0);
    public static Point3D ArrivalSpot => new(Center.X, Center.Y + 2, 0);
    public static Point3D ExitGateSpot => new(Center.X, Center.Y + 6, 0);

    // Beside the West Britain Bank, where Kaelin used to stand.
    public static readonly Point3D BankGateSpot = new(1438, 1703, 0);
    public static readonly Point3D BankArrival = new(1438, 1705, 0);

    public const string GateLabel = "Kaelin's Sanctum";
    public const string ExitLabel = "the West Britain Bank";

    public static void Initialize()
    {
        new SanctumRegion().Register();
        EventSink.ServerStarted += PlaceGates;
    }

    public static bool IsInside(Mobile m) => m.Map == Map.Felucca && Area.Contains(m.Location);

    private static void PlaceGates()
    {
        ShardPortal bankGate = null, exitGate = null;
        foreach (var item in World.Items.Values)
        {
            if (item is ShardPortal p && p.Map == Map.Felucca)
            {
                if (p.Label == GateLabel)
                {
                    bankGate = p;
                }
                else if (p.Label == ExitLabel && Area.Contains(p.Location))
                {
                    exitGate = p;
                }
            }
        }

        (bankGate ?? new ShardPortal(ArrivalSpot, Map.Felucca, GateLabel, false)).MoveToWorld(BankGateSpot, Map.Felucca);
        (exitGate ?? new ShardPortal(BankArrival, Map.Felucca, ExitLabel, false)).MoveToWorld(ExitGateSpot, Map.Felucca);
    }

    /// <summary>A runebook marked for the sanctum and the bank, given once per character.</summary>
    public static void GiveRunebook(PlayerMobile pm)
    {
        if (!ShardData.SetFlag(pm, "prologue:runebook"))
        {
            return;
        }

        var book = new Runebook { Name = "a Shardwalker's runebook", LootType = LootType.Blessed, Hue = 0x21 };
        book.Entries.Add(new RunebookEntry(book, ArrivalSpot, Map.Felucca, GateLabel));
        book.Entries.Add(new RunebookEntry(book, BankArrival, Map.Felucca, "West Britain Bank"));
        book.CurCharges = book.MaxCharges;
        pm.AddToBackpack(book);
        pm.SendMessage(0x8A5, "A Shardwalker's runebook is in your backpack, marked for Kaelin's Sanctum and the West Britain Bank.");
    }

    private class SanctumRegion : BaseRegion
    {
        public SanctumRegion() : base("Kaelin's Sanctum", Map.Felucca, DefaultPriority + 10,
            new Rectangle3D(new Point3D(KaelinSanctum.Area.X, KaelinSanctum.Area.Y, -128), new Point3D(KaelinSanctum.Area.X + KaelinSanctum.Area.Width, KaelinSanctum.Area.Y + KaelinSanctum.Area.Height, 128)))
        {
        }

        public override bool AllowHarmful(Mobile from, Mobile target) => false;

        public override bool AllowHousing(Mobile from, Point3D p) => false;

        public override void AlterLightLevel(Mobile m, ref int global, ref int personal)
        {
            global = 6; // a warm, lit study
        }
    }
}
