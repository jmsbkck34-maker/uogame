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

    /// <summary>Show the bar. Automatic opens (login, tame) respect a player who closed it.</summary>
    public static void Open(PlayerMobile pm, bool byPlayer)
    {
        if (pm.NetState == null || PetOf(pm) == null)
        {
            if (byPlayer)
            {
                pm.SendMessage("You have no companion. Tame a cat or a dog: anyone can, no skill needed.");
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
        var pet = PetOf(pm);
        if (pet == null)
        {
            Close(pm, false);
            return;
        }

        _shown[pm] = Snapshot(pet);
        pm.SendGump(new CompanionBarGump(pm, pet));
    }

    private static int Snapshot(BaseCreature pet) => HashCode.Combine(
        HashCode.Combine(pet.Hits, pet.HitsMax, pet.Name, pet.IsDeadPet, pet.IsStabled),
        HashCode.Combine(Companions.LevelOf(pet), Companions.ExperienceOf(pet), pet.ControlOrder, pet.Combatant != null, pet.Poisoned));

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

            var pet = PetOf(pm);
            if (pet == null)
            {
                (gone ??= new List<PlayerMobile>()).Add(pm);
                continue;
            }

            var now = Snapshot(pet);
            if (!_shown.TryGetValue(pm, out var was) || was != now)
            {
                _shown[pm] = now;
                pm.SendGump(new CompanionBarGump(pm, pet));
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
            pm.SendMessage($"{pet.Name} is too far away to hear you: Call it first.");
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
    private readonly PlayerMobile _pm;
    private readonly BaseCreature _pet;

    public override bool Singleton => true;

    public CompanionBarGump(PlayerMobile pm, BaseCreature pet) : base(20, 140)
    {
        _pm = pm;
        _pet = pet;
    }

    protected override void BuildLayout(ref DynamicGumpBuilder b)
    {
        var level = Companions.LevelOf(_pet);
        var doing = CompanionBar.Doing(_pet);

        b.AddPage();
        b.AddBackground(0, 0, Width, 112, 9270);
        b.AddAlphaRegion(6, 6, Width - 12, 100);

        var nameColour = _pet.IsDeadPet ? "#999999" : "#FFD700";
        b.AddHtml(12, 9, 150, 18, $"<BASEFONT COLOR={nameColour}><B>{_pet.Name}</B></BASEFONT>");
        b.AddHtml(150, 9, 100, 18, $"<DIV ALIGN=RIGHT><BASEFONT COLOR=#BBBBBB>Lv {level} · {doing}</BASEFONT></DIV>");

        // Hit points.
        var hpPct = _pet.HitsMax > 0 ? Math.Clamp(_pet.Hits * 100 / _pet.HitsMax, 0, 100) : 0;
        const int barW = 180;
        b.AddImageTiled(12, 33, barW, 9, 0x805);
        if (hpPct > 0 && !_pet.IsDeadPet)
        {
            b.AddImageTiled(12, 33, Math.Max(1, hpPct * barW / 100), 9, hpPct < 30 || _pet.Poisoned ? 0x808 : 0x806);
        }

        b.AddHtml(196, 28, 60, 18, _pet.IsDeadPet
            ? "<DIV ALIGN=RIGHT><BASEFONT COLOR=#999999>dead</BASEFONT></DIV>"
            : $"<DIV ALIGN=RIGHT><BASEFONT COLOR=#FFFFFF>{_pet.Hits}/{_pet.HitsMax}</BASEFONT></DIV>");

        // Experience.
        var need = Companions.ExperienceToNext(level);
        var xpW = level >= Companions.MaxLevel ? barW : (int)(barW * Math.Clamp(Companions.ExperienceOf(_pet) / (double)need, 0, 1));
        b.AddImageTiled(12, 47, barW, 4, 0x805);
        if (xpW > 0)
        {
            b.AddImageTiled(12, 47, xpW, 4, 0x806);
        }

        b.AddHtml(196, 42, 60, 16, "<DIV ALIGN=RIGHT><BASEFONT COLOR=#888888>xp</BASEFONT></DIV>");

        // Buttons: two rows of three.
        Button(ref b, 0, 0, 1, "Call");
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
        b.AddHtml(x + 33, y + 2, 46, 18, $"<BASEFONT COLOR=#FFFFFF>{label}</BASEFONT>");
    }

    public override void OnResponse(NetState state, in RelayInfo info)
    {
        var id = info.ButtonID;
        if (id == 0)
        {
            // Right-click close.
            CompanionBar.Close(_pm, true);
            return;
        }

        if (_pet.Deleted || _pet.ControlMaster != _pm && _pm.Stabled?.Contains(_pet) != true)
        {
            CompanionBar.Close(_pm, false);
            return;
        }

        switch (id)
        {
            case 1:
                Companions.Call(_pm, false);
                break;
            case 2:
                CompanionBar.Order(_pm, _pet, OrderType.Follow);
                break;
            case 3:
                CompanionBar.Order(_pm, _pet, OrderType.Guard);
                break;
            case 4:
                CompanionBar.Order(_pm, _pet, OrderType.Stay);
                break;
            case 5:
                CompanionBar.Attack(_pm, _pet);
                break;
            case 6:
                Companions.Open(_pm, _pet);
                break;
            case 9:
                CompanionBar.Close(_pm, true);
                return;
        }

        CompanionBar.Open(_pm, true); // keep the bar up (it closes when a button is pressed)
    }
}
