using System;
using System.Collections.Generic;
using ModernUO.Serialization;
using Server.Gumps;
using Server.Items;
using Server.Mobiles;
using Server.Network;
using Server.Spells;

namespace Server.Custom.Travel;

/// <summary>
/// Shard custom: the Gatekeeper, a mage who opens a moongate to a point of interest for 5,000 gold
/// (pack gold first, the bank pays the rest). The destinations are the staff [go list (Data/Locations/felucca.json):
/// towns, dungeons and shrines; staff-only places (jail, Green Acres) and the faction list are left out.
/// Double-click her or say "gate" / "travel". The gate opens beside her for 30 seconds; your pets can follow.
/// One stands by the West Britain Bank (placed at start); [add Gatekeeper puts more anywhere.
/// </summary>
[SerializationGenerator(0, false)]
public partial class Gatekeeper : BaseCreature
{
    public static int Price => ServerConfiguration.GetSetting("shard.gatekeeper.price", 5000);

    public static readonly Point3D BritainSpot = new(1441, 1703, 0); // West Britain Bank, beside the red gate

    // Shard mage models, if built (helper's mage-a/b/c).
    private static readonly int[] MageBodies = { 1079, 1080, 1081 };

    [Constructible]
    public Gatekeeper() : base(AIType.AI_Vendor, FightMode.None, 2)
    {
        Female = Utility.RandomBool();
        Name = NameList.RandomName(Female ? "female" : "male");
        Title = "the Gatekeeper";
        // Not Blessed: the client paints blessed mobiles gold. IsInvulnerable keeps her unhurt.
        CantWalk = true;
        SetStr(80);
        SetDex(60);
        SetInt(120);
        SpeechHue = 0x48D;

        var bodies = Array.FindAll(MageBodies, b => new Body(b).Type != BodyType.Empty);
        if (bodies.Length > 0)
        {
            Body = bodies[Utility.Random(bodies.Length)];
            Hue = 0;
        }
        else
        {
            Body = Female ? 0x191 : 0x190;
            Hue = Race.Human.RandomSkinHue();
            AddItem(new Robe(Utility.RandomBlueHue()) { Movable = false });
            AddItem(new WizardsHat(Utility.RandomBlueHue()) { Movable = false });
            AddItem(new Sandals { Movable = false });
        }
    }

    public override bool ClickTitle => true;
    public override bool CanTeach => false;
    public override bool IsInvulnerable => true;

    [AfterDeserialization]
    private void AfterDeserialization() => Blessed = false; // made blessed before (gold in the client)

    public override void OnDoubleClick(Mobile from)
    {
        if (from is PlayerMobile pm && Offer(pm))
        {
            return;
        }

        base.OnDoubleClick(from);
    }

    public override bool HandlesOnSpeech(Mobile from) => from is PlayerMobile && from.InRange(this, 4);

    public override void OnSpeech(SpeechEventArgs e)
    {
        var said = e.Speech.ToLowerInvariant();
        if (!e.Handled && e.Mobile is PlayerMobile pm &&
            (said.Contains("gate") || said.Contains("travel") || said.Contains("teleport")))
        {
            e.Handled = true;
            Offer(pm);
            return;
        }

        base.OnSpeech(e);
    }

    private bool Offer(PlayerMobile pm)
    {
        if (!pm.InRange(this, 4) || !pm.Alive)
        {
            return false;
        }

        Direction = GetDirectionTo(pm);
        SayTo(pm, $"For {Price:N0} gold I'll open a gate to wherever you need to be.");
        pm.CloseGump<GatekeeperGump>();
        pm.SendGump(new GatekeeperGump(pm, this, null, 0));
        return true;
    }

    /// <summary>Takes the fee (pack, then bank) and opens the gate. Called from the menu.</summary>
    public void OpenGate(PlayerMobile pm, GoLocation dest)
    {
        if (Deleted || !pm.Alive || !pm.InRange(this, 6) || pm.Map != Map)
        {
            pm.SendMessage(0x22, "You need to stand with the Gatekeeper.");
            return;
        }

        if (SpellHelper.CheckCombat(pm))
        {
            SayTo(pm, "Not while you're fighting. Catch your breath first.");
            return;
        }

        if (pm.Murderer || pm.Criminal)
        {
            SayTo(pm, "I don't open gates for those the guards are looking for.");
            return;
        }

        if (!Pay(pm, Price))
        {
            SayTo(pm, $"The gate costs {Price:N0} gold, in your pack or your bank.");
            return;
        }

        // The gate opens beside her, for this traveller (and anyone with them) for 30 seconds.
        var spot = Prologue.PrologueCamp.FindSpot(Map, new Point3D(X + 1, Y + 1, Z), 2);
        var gate = new Moongate(dest.Location, Map.Felucca, false) { Hue = 0x48D, Name = $"a gate to {Label(dest)}" };
        gate.MoveToWorld(spot, Map);
        Effects.PlaySound(spot, Map, 0x20E);
        Timer.DelayCall(TimeSpan.FromSeconds(30), () =>
        {
            if (!gate.Deleted)
            {
                Effects.PlaySound(gate.Location, gate.Map, 0x1FE);
                gate.Delete();
            }
        });

        Animate(17, 7, 1, true, false, 0); // casting
        Say(Utility.RandomList("Vas Rel Por!", $"There. {Label(dest)}, as you asked.", "Mind your step through."));
        pm.SendMessage(0x48D, $"A gate to {Label(dest)} opens beside the Gatekeeper ({Price:N0} gold). It closes in 30 seconds.");
    }

    public static string Label(GoLocation l)
    {
        var parent = l.Parent?.Name;
        return parent == null || parent is "Towns" or "Shrines" or "Dungeons" || l.Name == parent ? l.Name :
            l.Name is "Entrance" or "Center" ? parent : $"{parent} ({l.Name})";
    }

    private static bool Pay(PlayerMobile pm, int cost)
    {
        if (pm.AccessLevel >= AccessLevel.GameMaster)
        {
            return true;
        }

        var pack = pm.Backpack;
        if (pack?.ConsumeTotal(typeof(Gold), cost) == true)
        {
            return true;
        }

        var packGold = Math.Min(pack?.GetAmount(typeof(Gold)) ?? 0, cost);
        if (packGold + Banker.GetBalance(pm) < cost || !Banker.Withdraw(pm, cost - packGold))
        {
            return false;
        }

        if (packGold > 0)
        {
            pack.ConsumeTotal(typeof(Gold), packGold);
        }

        pm.SendMessage($"{cost - packGold:N0} gold was taken from your bank.");
        return true;
    }

    // ------------------------------------------------------------------ placement

    public static void Initialize()
    {
        EventSink.ServerStarted += () =>
        {
            foreach (var m in World.Mobiles.Values)
            {
                if (m is Gatekeeper)
                {
                    return; // one (or more, placed by staff) already stands somewhere
                }
            }

            var map = Map.Felucca;
            var g = new Gatekeeper();
            var spot = Prologue.PrologueCamp.FindSpot(map, BritainSpot, 4);
            g.Home = spot;
            g.RangeHome = 0;
            g.Direction = Direction.South;
            g.MoveToWorld(spot, map);
        };
    }
}

/// <summary>The Gatekeeper's destinations: categories (towns, dungeons, shrines) then places, a page at a time.</summary>
public class GatekeeperGump : DynamicGump
{
    private const int PerPage = 14;
    private static readonly HashSet<string> Hidden = new() { "Internal", "Factions" };

    private readonly PlayerMobile _pm;
    private readonly Gatekeeper _keeper;
    private readonly GoCategory _category;
    private readonly int _page;
    private readonly List<object> _entries = new();

    public GatekeeperGump(PlayerMobile pm, Gatekeeper keeper, GoCategory category, int page) : base(150, 80)
    {
        _pm = pm;
        _keeper = keeper;
        _category = category ?? GoLocations.GetLocations(Map.Felucca)?.Root;
        _page = page;

        if (_category == null)
        {
            return;
        }

        foreach (var c in _category.Categories ?? Array.Empty<GoCategory>())
        {
            if (!Hidden.Contains(c.Name))
            {
                _entries.Add(c);
            }
        }

        if (_category.Parent != null || _category.Locations != null) // the root's own places are staff-only
        {
            foreach (var l in _category.Locations ?? Array.Empty<GoLocation>())
            {
                _entries.Add(l);
            }
        }
    }

    protected override void BuildLayout(ref DynamicGumpBuilder b)
    {
        var shown = Math.Min(PerPage, Math.Max(0, _entries.Count - _page * PerPage));
        var height = 110 + Math.Max(shown, 1) * 24;
        b.AddPage();
        b.AddBackground(0, 0, 320, height, 9270);
        b.AddAlphaRegion(8, 8, 304, height - 16);

        var title = _category?.Parent == null ? "Where shall I send you?" : _category.Name;
        b.AddHtml(15, 12, 290, 20, $"<BASEFONT COLOR=#7FB2FF><B>{title}</B></BASEFONT>");
        b.AddHtml(15, 32, 290, 18, $"<BASEFONT COLOR=#AAAAAA>A gate costs {Gatekeeper.Price:N0} gold (pack or bank).</BASEFONT>");

        var y = 58;
        for (var i = 0; i < shown; i++)
        {
            var index = _page * PerPage + i;
            switch (_entries[index])
            {
                case GoCategory c:
                    b.AddButton(15, y, 0xFA5, 0xFA7, 100 + index);
                    b.AddHtml(50, y + 2, 250, 20, $"<BASEFONT COLOR=#FFFFFF>{c.Name} »</BASEFONT>");
                    break;
                case GoLocation l:
                    b.AddButton(15, y, 0xFB7, 0xFB9, 100 + index);
                    b.AddHtml(50, y + 2, 250, 20, $"<BASEFONT COLOR=#FFD700>{l.Name}</BASEFONT>");
                    break;
            }

            y += 24;
        }

        y += 8;
        if (_category?.Parent != null)
        {
            b.AddButton(15, y, 0xFAE, 0xFB0, 1);
            b.AddHtml(50, y + 2, 60, 20, "<BASEFONT COLOR=#FFFFFF>Back</BASEFONT>");
        }

        if (_page > 0)
        {
            b.AddButton(150, y, 0xFAE, 0xFB0, 2);
        }

        if ((_page + 1) * PerPage < _entries.Count)
        {
            b.AddButton(185, y, 0xFA5, 0xFA7, 3);
        }

        b.AddHtml(220, y + 2, 90, 20, $"<BASEFONT COLOR=#888888>page {_page + 1}/{Math.Max(1, (_entries.Count + PerPage - 1) / PerPage)}</BASEFONT>");
    }

    public override void OnResponse(NetState state, in RelayInfo info)
    {
        var id = info.ButtonID;
        if (id == 0 || _keeper.Deleted)
        {
            return;
        }

        switch (id)
        {
            case 1:
                _pm.SendGump(new GatekeeperGump(_pm, _keeper, _category.Parent, 0));
                return;
            case 2:
                _pm.SendGump(new GatekeeperGump(_pm, _keeper, _category, Math.Max(0, _page - 1)));
                return;
            case 3:
                _pm.SendGump(new GatekeeperGump(_pm, _keeper, _category, _page + 1));
                return;
        }

        var index = id - 100;
        if (index < 0 || index >= _entries.Count)
        {
            return;
        }

        switch (_entries[index])
        {
            case GoCategory c:
                _pm.SendGump(new GatekeeperGump(_pm, _keeper, c, 0));
                break;
            case GoLocation l:
                _keeper.OpenGate(_pm, l);
                break;
        }
    }
}
