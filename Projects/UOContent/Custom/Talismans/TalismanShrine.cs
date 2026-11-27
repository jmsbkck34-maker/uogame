using System.Collections.Generic;
using ModernUO.CodeGeneratedEvents;
using ModernUO.Serialization;
using Server.Gumps;
using Server.Mobiles;
using Server.Network;

namespace Server.Custom.Talismans;

/// <summary>
/// Shard custom: the Talisman Shrine at the West Britain Bank. Players earn a talisman by
/// completing the Trial of Might (slaying 150 creatures with 400+ hit points, looting rights
/// needed) or buy one outright. One free talisman per completed trial; the trial can be repeated.
/// </summary>
[SerializationGenerator(0, false)]
public partial class TalismanShrine : Item
{
    public static int TrialKills => ServerConfiguration.GetSetting("shard.talismans.trialKills", 150);
    public static int TrialMinHits => ServerConfiguration.GetSetting("shard.talismans.trialMinHits", 400);
    public static int BuyPrice => ServerConfiguration.GetSetting("shard.talismans.buyPrice", 500000);

    private static readonly Point3D _spot = new(1440, 1695, 0);

    [Constructible(AccessLevel.GameMaster)]
    public TalismanShrine() : base(0x1224)
    {
        Movable = false;
        Hue = 0x8A5;
    }

    public override string DefaultName => "the Talisman Shrine";

    public static void Initialize()
    {
        EventSink.ServerStarted += PlaceIfMissing;
    }

    /// <summary>Puts a shrine next to the West Britain Bank supply shelf the first time the server starts.</summary>
    private static void PlaceIfMissing()
    {
        foreach (var item in World.Items.Values)
        {
            if (item is TalismanShrine)
            {
                return;
            }
        }

        var map = Map.Felucca;
        var spot = _spot;
        for (var r = 0; r <= 3; r++)
        {
            var found = false;
            for (var dx = -r; dx <= r && !found; dx++)
            {
                for (var dy = -r; dy <= r && !found; dy++)
                {
                    var x = _spot.X + dx;
                    var y = _spot.Y + dy;
                    var z = map.GetAverageZ(x, y);
                    if (map.CanFit(x, y, z, 16, false, false))
                    {
                        spot = new Point3D(x, y, z);
                        found = true;
                    }
                }
            }

            if (found)
            {
                break;
            }
        }

        new TalismanShrine().MoveToWorld(spot, map);
        Server.Logging.LogFactory.GetLogger(typeof(TalismanShrine)).Information("Shard: placed the Talisman Shrine at {Spot}.", spot);
    }

    public override void OnDoubleClick(Mobile from)
    {
        if (from is not PlayerMobile pm)
        {
            return;
        }

        if (!pm.InRange(GetWorldLocation(), 3))
        {
            pm.SendLocalizedMessage(500446); // That is too far away.
            return;
        }

        pm.SendGump(new TalismanShrineGump(pm, this));
    }

    // ------------------------------------------------------------------ trial

    public static void CountTrialKill(BaseCreature bc, List<DamageStore> rights)
    {
        if (bc.HitsMax < TrialMinHits)
        {
            return;
        }

        foreach (var ds in rights)
        {
            if (ds.m_HasRight && ds.m_Mobile is PlayerMobile pm)
            {
                var kills = TalismanTrials.Add(pm);
                if (kills == TrialKills)
                {
                    pm.SendMessage(0x8A5, "You have completed the Trial of Might! Visit the Talisman Shrine at the West Britain Bank.");
                }
                else if (kills < TrialKills && kills % 25 == 0)
                {
                    pm.SendMessage(0x8A5, $"Trial of Might: {kills}/{TrialKills} mighty creatures slain.");
                }
            }
        }
    }

    public static void Give(PlayerMobile pm, TalismanKind kind, bool paid)
    {
        if (paid)
        {
            if (!Banker.Withdraw(pm, BuyPrice))
            {
                pm.SendMessage(0x22, $"You need {BuyPrice:N0} gold in your bank.");
                return;
            }
        }
        else
        {
            if (TalismanTrials.Get(pm) < TrialKills)
            {
                pm.SendMessage(0x22, "You haven't completed the Trial of Might yet.");
                return;
            }

            TalismanTrials.Reset(pm);
        }

        var talisman = new AscendantTalisman(kind);
        pm.AddToBackpack(talisman);
        pm.SendMessage(0x8A5,
            $"The shrine grants you the {talisman.Info.Name}. Wear it, then double-click it to see its sigils. " +
            "It binds to you when you first put it on.");
        pm.FixedParticles(0x376A, 9, 32, 5030, EffectLayer.Waist);
        pm.PlaySound(0x1F7);
    }
}

public class TalismanShrineGump : DynamicGump
{
    private readonly PlayerMobile _pm;
    private readonly TalismanShrine _shrine;

    public override bool Singleton => true;

    public TalismanShrineGump(PlayerMobile pm, TalismanShrine shrine) : base(60, 40)
    {
        _pm = pm;
        _shrine = shrine;
    }

    protected override void BuildLayout(ref DynamicGumpBuilder builder)
    {
        var kills = TalismanTrials.Get(_pm);
        var need = TalismanShrine.TrialKills;
        var done = kills >= need;
        var talismans = TalismanDefs.Talismans;
        var height = 190 + talismans.Length * 70;

        builder.AddPage();
        builder.AddBackground(0, 0, 720, height, 9270);
        builder.AddAlphaRegion(10, 10, 700, height - 20);
        builder.AddHtml(20, 20, 680, 30,
            "<BASEFONT COLOR=#FFD700><CENTER><BIG><B>The Talisman Shrine</B></BIG></CENTER></BASEFONT>");
        builder.AddHtml(30, 55, 660, 60,
            "<BASEFONT COLOR=#FFFFFF>Ascendant talismans grow stronger as you fight creatures and hold up to four " +
            "sigils (abilities) that drop from paragons, bosses and event dungeon masters. They never work against " +
            "players. Choose the talisman that suits your fighting style.</BASEFONT>");

        var trial = done
            ? "<BASEFONT COLOR=#00FF00>Trial of Might complete: choose a talisman for free.</BASEFONT>"
            : $"<BASEFONT COLOR=#FFD700>Trial of Might: {kills}/{need} creatures with {TalismanShrine.TrialMinHits}+ hit points slain.</BASEFONT>";
        builder.AddHtml(30, 120, 660, 22, trial);
        builder.AddHtml(30, 142, 660, 22,
            $"<BASEFONT COLOR=#AAAAAA>Or buy one now for {TalismanShrine.BuyPrice:N0} gold from your bank.</BASEFONT>");

        var y = 175;
        for (var i = 0; i < talismans.Length; i++)
        {
            var t = talismans[i];
            builder.AddItem(30, y + 5, t.ItemId, t.Hue);
            builder.AddHtml(80, y, 430, 22, $"<BASEFONT COLOR=#FFD700><BIG>{t.Name}</BIG></BASEFONT> <BASEFONT COLOR=#AAAAAA>({t.Style})</BASEFONT>");
            builder.AddHtml(80, y + 24, 430, 40, $"<BASEFONT COLOR=#FFFFFF>{t.Bonus}</BASEFONT>");

            if (done)
            {
                builder.AddButton(530, y + 10, 4005, 4007, 1 + i);
                builder.AddHtml(565, y + 12, 130, 20, "<BASEFONT COLOR=#00FF00>Claim</BASEFONT>");
            }
            else
            {
                builder.AddButton(530, y + 10, 4005, 4007, 100 + i);
                builder.AddHtml(565, y + 12, 130, 20, "<BASEFONT COLOR=#FFFFFF>Buy</BASEFONT>");
            }

            y += 70;
        }
    }

    public override void OnResponse(NetState state, in RelayInfo info)
    {
        if (_shrine.Deleted || !_pm.InRange(_shrine.GetWorldLocation(), 3))
        {
            return;
        }

        var id = info.ButtonID;
        if (id >= 1 && id <= TalismanDefs.Talismans.Length)
        {
            TalismanShrine.Give(_pm, (TalismanKind)(id - 1), false);
        }
        else if (id >= 100 && id < 100 + TalismanDefs.Talismans.Length)
        {
            TalismanShrine.Give(_pm, (TalismanKind)(id - 100), true);
        }
    }
}

/// <summary>Shard custom: saved Trial of Might progress per character.</summary>
public class TalismanTrials : GenericPersistence
{
    private static readonly Dictionary<PlayerMobile, int> _kills = new();
    private static TalismanTrials _persistence;

    public TalismanTrials() : base("TalismanTrials", 10)
    {
    }

    public static void Configure() => _persistence = new TalismanTrials();

    public static int Get(PlayerMobile pm) => _kills.GetValueOrDefault(pm);

    public static int Add(PlayerMobile pm) => _kills[pm] = Get(pm) + 1;

    public static void Reset(PlayerMobile pm) => _kills.Remove(pm);

    [OnEvent(nameof(PlayerMobile.PlayerDeletedEvent))]
    public static void OnPlayerDeleted(Mobile m)
    {
        if (m is PlayerMobile pm)
        {
            _kills.Remove(pm);
        }
    }

    public override void Serialize(IGenericWriter writer)
    {
        writer.WriteEncodedInt(0);
        writer.WriteEncodedInt(_kills.Count);
        foreach (var (pm, kills) in _kills)
        {
            writer.Write(pm);
            writer.WriteEncodedInt(kills);
        }
    }

    public override void Deserialize(IGenericReader reader)
    {
        reader.ReadEncodedInt();
        var count = reader.ReadEncodedInt();
        for (var i = 0; i < count; i++)
        {
            var pm = reader.ReadEntity<PlayerMobile>();
            var kills = reader.ReadEncodedInt();
            if (pm != null)
            {
                _kills[pm] = kills;
            }
        }
    }
}
