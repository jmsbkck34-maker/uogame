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
    private static readonly Dictionary<PlayerMobile, int> _shown = new();     // pet plate
    private static readonly Dictionary<PlayerMobile, int> _shownHero = new(); // hero plate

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
        _shownHero.Remove(pm);
        pm.CloseGump<CompanionBarGump>();
        pm.CloseGump<HeroBarGump>();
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

        Refresh(pm, true);
    }

    /// <summary>Each companion has its own small plate (its own window, so you can place them apart).</summary>
    private static void Refresh(PlayerMobile pm, bool force)
    {
        var pet = PetOf(pm);
        var petNow = One(pet);
        if (pet == null)
        {
            if (_shown.Remove(pm))
            {
                pm.CloseGump<CompanionBarGump>();
            }
        }
        else if (force || !_shown.TryGetValue(pm, out var was) || was != petNow)
        {
            _shown[pm] = petNow;
            pm.SendGump(new CompanionBarGump(pm, pet));
        }

        var hero = HeroCompanion.Of(pm);
        var heroNow = One(hero);
        if (hero == null)
        {
            if (_shownHero.Remove(pm))
            {
                pm.CloseGump<HeroBarGump>();
            }
        }
        else if (force || !_shownHero.TryGetValue(pm, out var was) || was != heroNow)
        {
            _shownHero[pm] = heroNow;
            pm.SendGump(new HeroBarGump(pm, hero));
        }
    }

    private static int One(BaseCreature c) => c == null ? 0 : HashCode.Combine(
        HashCode.Combine(c.Hits, c.HitsMax, c.Name, c.IsDeadPet, c.IsStabled),
        HashCode.Combine(LevelOf(c), XpOf(c), c.ControlOrder, c.Combatant != null, c.Poisoned, c.Mounted));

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

            Refresh(pm, false);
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
        CompanionMovement.IsFleeing(pet) ? "Fleeing!" :
        CompanionRide.IsRidden(pet) ? "Ridden" :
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

/// <summary>One companion's small nameplate: name, level, what it's doing, hits and xp, and its orders.</summary>
public abstract class CompanionPlateGump : DynamicGump
{
    private const int Width = 262;
    private const int Height = 112;
    protected readonly PlayerMobile _pm;
    protected readonly BaseCreature _c;

    public override bool Singleton => true;

    protected CompanionPlateGump(PlayerMobile pm, BaseCreature c, int y) : base(20, y)
    {
        _pm = pm;
        _c = c;
    }

    protected override void BuildLayout(ref DynamicGumpBuilder b)
    {
        var c = _c;
        var level = CompanionBar.LevelOf(c);
        b.AddPage();
        b.AddBackground(0, 0, Width, Height, 9270);
        b.AddAlphaRegion(6, 6, Width - 12, Height - 12);

        var nameColour = c.IsDeadPet ? "#999999" : c is HeroCompanion ? "#66CCFF" : "#FFD700";
        b.AddHtml(12, 9, 150, 18, $"<BASEFONT COLOR={nameColour}><B>{c.Name}</B></BASEFONT>");
        b.AddHtml(150, 9, 100, 18, $"<DIV ALIGN=RIGHT><BASEFONT COLOR=#BBBBBB>Lv {level} · {CompanionBar.Doing(c)}</BASEFONT></DIV>");

        const int barW = 180;
        var hpPct = c.HitsMax > 0 ? Math.Clamp(c.Hits * 100 / c.HitsMax, 0, 100) : 0;
        b.AddImageTiled(12, 33, barW, 9, 0x805);
        if (hpPct > 0 && !c.IsDeadPet)
        {
            b.AddImageTiled(12, 33, Math.Max(1, hpPct * barW / 100), 9, hpPct < 30 || c.Poisoned ? 0x808 : 0x806);
        }

        b.AddHtml(196, 28, 60, 18, c.IsDeadPet
            ? "<DIV ALIGN=RIGHT><BASEFONT COLOR=#999999>dead</BASEFONT></DIV>"
            : $"<DIV ALIGN=RIGHT><BASEFONT COLOR=#FFFFFF>{c.Hits}/{c.HitsMax}</BASEFONT></DIV>");

        var need = CompanionBar.XpToNext(c);
        var xpW = level >= CompanionBar.MaxLevelOf(c) ? barW : (int)(barW * Math.Clamp(CompanionBar.XpOf(c) / (double)Math.Max(1, need), 0, 1));
        b.AddImageTiled(12, 47, barW, 4, 0x805);
        if (xpW > 0)
        {
            b.AddImageTiled(12, 47, xpW, 4, 0x806);
        }

        b.AddHtml(196, 42, 60, 16, "<DIV ALIGN=RIGHT><BASEFONT COLOR=#888888>xp</BASEFONT></DIV>");

        Button(ref b, 0, 0, 1, "Summon");
        Button(ref b, 1, 0, 2, "Follow");
        Button(ref b, 2, 0, 3, "Guard");
        Button(ref b, 0, 1, 4, "Stay");
        Button(ref b, 1, 1, 5, "Attack");
        Button(ref b, 2, 1, 6, "Info");

        b.AddButton(Width - 22, 90, 0xFB1, 0xFB3, 9); // small close
    }

    private static void Button(ref DynamicGumpBuilder b, int col, int row, int id, string label)
    {
        var x = 10 + col * 80;
        var y = 60 + row * 24;
        b.AddButton(x, y, 0xFA5, 0xFA7, id);
        b.AddHtml(x + 33, y + 2, 50, 18, $"<BASEFONT COLOR=#FFFFFF>{label}</BASEFONT>");
    }

    protected abstract void Summon();

    protected abstract void Info();

    public override void OnResponse(NetState state, in RelayInfo info)
    {
        var id = info.ButtonID;
        if (id is 0 or 9)
        {
            CompanionBar.Close(_pm, true);
            return;
        }

        if (_c.Deleted)
        {
            CompanionBar.Open(_pm, true);
            return;
        }

        switch (id)
        {
            case 1:
                Summon();
                break;
            case 2:
                CompanionBar.Order(_pm, _c, OrderType.Follow);
                break;
            case 3:
                CompanionBar.Order(_pm, _c, OrderType.Guard);
                break;
            case 4:
                CompanionBar.Order(_pm, _c, OrderType.Stay);
                break;
            case 5:
                CompanionBar.Attack(_pm, _c);
                break;
            case 6:
                Info();
                break;
        }

        CompanionBar.Open(_pm, true); // keep the plates up (pressing a button closes a gump)
    }
}

/// <summary>The cat or dog's nameplate.</summary>
public class CompanionBarGump : CompanionPlateGump
{
    public CompanionBarGump(PlayerMobile pm, BaseCreature pet) : base(pm, pet, 140)
    {
    }

    protected override void Summon() => Companions.Call(_pm, false);

    protected override void Info() => Companions.Open(_pm, _c);
}

/// <summary>The hero's nameplate (its own window: place it apart from the pet's).</summary>
public class HeroBarGump : CompanionPlateGump
{
    public HeroBarGump(PlayerMobile pm, HeroCompanion hero) : base(pm, hero, 260)
    {
    }

    protected override void Summon() => HeroCompanion.Call(_pm, false);

    protected override void Info()
    {
        if (_c is HeroCompanion h)
        {
            _pm.SendGump(new HeroGump(_pm, h));
        }
    }
}
