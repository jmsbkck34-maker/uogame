using System;
using System.Collections.Generic;
using Server.Gumps;
using Server.Mobiles;
using Server.Network;
using Server.Targeting;

namespace Server.Custom.Pets;

/// <summary>
/// Shard custom: the companion nameplate. Name, level and what it's doing, a hit point bar and an experience bar,
/// and buttons: Call, Follow, Guard, Stay, Attack (target), Info. Updates live; opens on login and when you tame
/// a companion; [companionbar toggles it. The client remembers where you drag it.
/// </summary>
public static class CompanionBar
{
    private static readonly HashSet<PlayerMobile> _open = new();
    private static readonly HashSet<PlayerMobile> _closedByPlayer = new();
    private static readonly Dictionary<PlayerMobile, int> _shown = new();

    public static void Configure()
    {
        CommandSystem.Register("CompanionBar", AccessLevel.Player, e =>
        {
            if (e.Mobile is not PlayerMobile pm)
            {
                return;
            }

            if (_open.Contains(pm))
            {
                Close(pm, true);
            }
            else
            {
                Open(pm, true);
            }
        });
    }

    public static void Initialize() => Timer.DelayCall(TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(1), Tick);

    [ModernUO.CodeGeneratedEvents.OnEvent(nameof(PlayerMobile.PlayerLoginEvent))]
    public static void OnLogin(PlayerMobile pm) => Timer.DelayCall(TimeSpan.FromSeconds(3), () =>
    {
        try
        {
            Open(pm, false);
        }
        catch (Exception e)
        {
            Server.Logging.LogFactory.GetLogger(typeof(CompanionBar)).Error(e, "Companion bar open failed");
        }
    });

    public static BaseCreature PetOf(PlayerMobile pm)
    {
        var list = Companions.OwnedBy(pm);
        return list.Count > 0 ? list[0] : null;
    }

    public static bool HasAny(PlayerMobile pm) => PetOf(pm) != null || HeroCompanion.Of(pm) != null;

    /// <summary>Show the bar. Automatic opens (login, tame) respect a player who closed it.</summary>
    public static void Open(PlayerMobile pm, bool byPlayer)
    {
        if (pm.NetState == null || !HasAny(pm))
        {
            if (byPlayer)
            {
                pm.SendMessage("You have no companion. Tame a cat or a dog (anyone can), or ask Kaelin for a hero.");
            }

            return;
        }

        if (!byPlayer && _closedByPlayer.Contains(pm))
        {
            return;
        }

        _closedByPlayer.Remove(pm);
        _open.Add(pm);
        Show(pm);
    }

    public static void Close(PlayerMobile pm, bool byPlayer)
    {
        _open.Remove(pm);
        _shown.Remove(pm);
        pm.CloseGump<CompanionBarGump>();
        if (byPlayer)
        {
            _closedByPlayer.Add(pm);
        }
    }

    private static void Show(PlayerMobile pm)
    {
        if (!HasAny(pm))
        {
            Close(pm, false);
            return;
        }

        _shown[pm] = Snapshot(pm);
        pm.SendGump(new CompanionBarGump(pm));
    }

    private static int One(BaseCreature c) => c == null ? 0 : HashCode.Combine(
        HashCode.Combine(c.Hits, c.HitsMax, c.Name, c.IsDeadPet, c.IsStabled),
        HashCode.Combine(LevelOf(c), XpOf(c), c.ControlOrder, c.Combatant != null, c.Poisoned, c.Mounted));

    private static int Snapshot(PlayerMobile pm) => HashCode.Combine(One(PetOf(pm)), One(HeroCompanion.Of(pm)));

    public static int LevelOf(BaseCreature c) => c is HeroCompanion h ? h.Level : Companions.LevelOf(c);

    public static int XpOf(BaseCreature c) => c is HeroCompanion h ? h.Experience : Companions.ExperienceOf(c);

    public static int XpToNext(BaseCreature c) =>
        c is HeroCompanion h ? HeroCompanion.ExperienceToNext(h.Level) : Companions.ExperienceToNext(Companions.LevelOf(c));

    public static int MaxLevelOf(BaseCreature c) => c is HeroCompanion ? HeroCompanion.MaxLevel : Companions.MaxLevel;

    private static void Tick()
    {
        try
        {
            TickInner();
        }
        catch (Exception e)
        {
            Server.Logging.LogFactory.GetLogger(typeof(CompanionBar)).Error(e, "Companion bar tick failed");
        }
    }

    private static void TickInner()
    {
        List<PlayerMobile> gone = null;
        foreach (var pm in _open)
        {
            if (pm.Deleted || pm.NetState == null)
            {
                (gone ??= new List<PlayerMobile>()).Add(pm);
                continue;
            }

            if (!HasAny(pm))
            {
                (gone ??= new List<PlayerMobile>()).Add(pm);
                continue;
            }

            var now = Snapshot(pm);
            if (!_shown.TryGetValue(pm, out var was) || was != now)
            {
                _shown[pm] = now;
                pm.SendGump(new CompanionBarGump(pm));
            }
        }

        if (gone != null)
        {
            foreach (var pm in gone)
            {
                Close(pm, false);
            }
        }
    }

    public static string Doing(BaseCreature pet) =>
        pet.IsDeadPet ? "Spirit" :
        pet.IsStabled ? "In the stable" :
        pet.Combatant != null ? "Fighting" :
        pet.ControlOrder switch
        {
            OrderType.Follow => "Following",
            OrderType.Guard  => "Guarding",
            OrderType.Stay   => "Staying",
            OrderType.Stop   => "Waiting",
            OrderType.Come   => "Coming",
            OrderType.Attack => "Attacking",
            _                => "Idle"
        };

    // ------------------------------------------------------------------ orders

    public static void Order(PlayerMobile pm, BaseCreature pet, OrderType order)
    {
        if (pet.IsStabled)
        {
            pm.SendMessage($"{pet.Name} is in the stable.");
            return;
        }

        if (pet.Map != pm.Map || !pet.InRange(pm, 14))
        {
            pm.SendMessage($"{pet.Name} is too far away to hear you: Summon it first.");
            return;
        }

        pet.IssueOrder(order, pm, order == OrderType.Follow ? pm : null);
        pm.SendMessage(0x59, $"{pet.Name}: {Doing(pet).ToLowerInvariant()}.");
    }

    private class AttackTarget : Target
    {
        private readonly BaseCreature _pet;

        public AttackTarget(BaseCreature pet) : base(14, false, TargetFlags.Harmful) => _pet = pet;

        protected override void OnTarget(Mobile from, object targeted)
        {
            if (targeted is not Mobile foe || foe == from || foe == _pet || !foe.Alive)
            {
                from.SendMessage("Your companion can't attack that.");
                return;
            }

            if (_pet.Deleted || _pet.IsDeadPet || _pet.Map != from.Map || !_pet.InRange(from, 14))
            {
                from.SendMessage("Your companion is too far away.");
                return;
            }

            if (!from.CanBeHarmful(foe, false))
            {
                from.SendMessage("You can't attack that.");
                return;
            }

            from.DoHarmful(foe);
            _pet.IssueOrder(OrderType.Attack, from, foe);
            from.SendMessage(0x59, $"{_pet.Name} goes for {foe.Name}!");
        }
    }

    public static void Attack(PlayerMobile pm, BaseCreature pet)
    {
        if (pet.IsDeadPet || pet.IsStabled)
        {
            pm.SendMessage($"{pet.Name} can't fight right now.");
            return;
        }

        pm.SendMessage("What should your companion attack?");
        pm.Target = new AttackTarget(pet);
    }
}

public class CompanionBarGump : DynamicGump
{
    private const int Width = 262;
    private const int PlateHeight = 106;
    private readonly PlayerMobile _pm;
    private readonly BaseCreature _pet;
    private readonly HeroCompanion _hero;

    public override bool Singleton => true;

    public CompanionBarGump(PlayerMobile pm) : base(20, 140)
    {
        _pm = pm;
        _pet = CompanionBar.PetOf(pm);
        _hero = HeroCompanion.Of(pm);
    }

    protected override void BuildLayout(ref DynamicGumpBuilder b)
    {
        var plates = (_pet != null ? 1 : 0) + (_hero != null ? 1 : 0);
        var height = 6 + plates * PlateHeight;

        b.AddPage();
        b.AddBackground(0, 0, Width, height, 9270);
        b.AddAlphaRegion(6, 6, Width - 12, height - 12);

        var y = 3;
        if (_pet != null)
        {
            Plate(ref b, _pet, y, 0);
            y += PlateHeight;
        }

        if (_hero != null)
        {
            if (_pet != null)
            {
                b.AddImageTiled(10, y, Width - 20, 1, 0x2488);
            }

            Plate(ref b, _hero, y, 10);
        }

        b.AddButton(Width - 22, height - 24, 0xFB1, 0xFB3, 99); // small close
    }

    private static void Plate(ref DynamicGumpBuilder b, BaseCreature c, int top, int idBase)
    {
        var level = CompanionBar.LevelOf(c);
        var nameColour = c.IsDeadPet ? "#999999" : c is HeroCompanion ? "#66CCFF" : "#FFD700";
        var label = c is HeroCompanion h ? $"{c.Name} the {HeroCompanion.RoleTitle(h.Role)}" : c.Name;
        b.AddHtml(12, top + 6, 160, 18, $"<BASEFONT COLOR={nameColour}><B>{label}</B></BASEFONT>");
        b.AddHtml(150, top + 6, 100, 18, $"<DIV ALIGN=RIGHT><BASEFONT COLOR=#BBBBBB>Lv {level} · {CompanionBar.Doing(c)}</BASEFONT></DIV>");

        const int barW = 180;
        var hpPct = c.HitsMax > 0 ? Math.Clamp(c.Hits * 100 / c.HitsMax, 0, 100) : 0;
        b.AddImageTiled(12, top + 30, barW, 9, 0x805);
        if (hpPct > 0 && !c.IsDeadPet)
        {
            b.AddImageTiled(12, top + 30, Math.Max(1, hpPct * barW / 100), 9, hpPct < 30 || c.Poisoned ? 0x808 : 0x806);
        }

        b.AddHtml(196, top + 25, 60, 18, c.IsDeadPet
            ? "<DIV ALIGN=RIGHT><BASEFONT COLOR=#999999>dead</BASEFONT></DIV>"
            : $"<DIV ALIGN=RIGHT><BASEFONT COLOR=#FFFFFF>{c.Hits}/{c.HitsMax}</BASEFONT></DIV>");

        var need = CompanionBar.XpToNext(c);
        var xpW = level >= CompanionBar.MaxLevelOf(c) ? barW : (int)(barW * Math.Clamp(CompanionBar.XpOf(c) / (double)Math.Max(1, need), 0, 1));
        b.AddImageTiled(12, top + 44, barW, 4, 0x805);
        if (xpW > 0)
        {
            b.AddImageTiled(12, top + 44, xpW, 4, 0x806);
        }

        b.AddHtml(196, top + 39, 60, 16, "<DIV ALIGN=RIGHT><BASEFONT COLOR=#888888>xp</BASEFONT></DIV>");

        Button(ref b, 0, top, 0, idBase + 1, "Summon");
        Button(ref b, 1, top, 0, idBase + 2, "Follow");
        Button(ref b, 2, top, 0, idBase + 3, "Guard");
        Button(ref b, 0, top, 1, idBase + 4, "Stay");
        Button(ref b, 1, top, 1, idBase + 5, "Attack");
        Button(ref b, 2, top, 1, idBase + 6, "Info");
    }

    private static void Button(ref DynamicGumpBuilder b, int col, int top, int row, int id, string label)
    {
        var x = 10 + col * 80;
        var y = top + 57 + row * 24;
        b.AddButton(x, y, 0xFA5, 0xFA7, id);
        b.AddHtml(x + 33, y + 2, 50, 18, $"<BASEFONT COLOR=#FFFFFF>{label}</BASEFONT>");
    }

    public override void OnResponse(NetState state, in RelayInfo info)
    {
        var id = info.ButtonID;
        if (id is 0 or 99)
        {
            CompanionBar.Close(_pm, true);
            return;
        }

        var c = id >= 10 ? (BaseCreature)_hero : _pet;
        var action = id >= 10 ? id - 10 : id;
        if (c == null || c.Deleted)
        {
            CompanionBar.Open(_pm, true);
            return;
        }

        switch (action)
        {
            case 1:
                if (c is HeroCompanion)
                {
                    HeroCompanion.Call(_pm, false);
                }
                else
                {
                    Companions.Call(_pm, false);
                }

                break;
            case 2:
                CompanionBar.Order(_pm, c, OrderType.Follow);
                break;
            case 3:
                CompanionBar.Order(_pm, c, OrderType.Guard);
                break;
            case 4:
                CompanionBar.Order(_pm, c, OrderType.Stay);
                break;
            case 5:
                CompanionBar.Attack(_pm, c);
                break;
            case 6:
                if (c is HeroCompanion h)
                {
                    _pm.SendGump(new HeroGump(_pm, h));
                }
                else
                {
                    Companions.Open(_pm, c);
                }

                break;
        }

        CompanionBar.Open(_pm, true); // keep the bar up (it closes when a button is pressed)
    }
}
