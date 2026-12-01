using System;
using ModernUO.Serialization;
using Server.Mobiles;

namespace Server.Custom.Pets;

/// <summary>
/// From level 50 an evolved companion (Warcat, Warhound, Warfowl) can be ridden: double-click it, or [ride.
/// While you ride, the companion is carried as a mount item on you (like a horse's); getting off
/// (double-click yourself) puts it back beside you, following.
/// Our client draws the mount items 0x3EF0 (Warcat), 0x3EF1 (Warhound) and 0x3EF2 (Warfowl) with the saddled models.
/// </summary>
public static class CompanionRide
{
    public const int WarcatMountItem = 0x3EF0;
    public const int WarhoundMountItem = 0x3EF1;
    public const int WarfowlMountItem = 0x3EF2;

    public static int MountItemFor(BaseCreature pet) =>
        pet switch { Cat => WarcatMountItem, Chicken => WarfowlMountItem, _ => WarhoundMountItem };

    public static void Configure()
    {
        CommandSystem.Register("Ride", AccessLevel.Player, e =>
        {
            if (e.Mobile is not PlayerMobile pm)
            {
                return;
            }

            if (pm.Mount is CompanionMountItem)
            {
                pm.Mount.Rider = null;
                return;
            }

            var list = Companions.OwnedBy(pm);
            if (list.Count == 0)
            {
                pm.SendMessage("You have no companion.");
                return;
            }

            TryRide(pm, list[0], true);
        });
    }

    public static bool CanRide(BaseCreature c) =>
        CompanionEvolution.IsEvolved(c) && Companions.LevelOf(c) >= CompanionEvolution.RideLevel &&
        CompanionEvolution.ShowsForm(c);

    public static bool IsRidden(BaseCreature c) => c?.ControlMaster?.Mount is CompanionMountItem m && m.Pet == c;

    /// <summary>The owner double-clicked the companion (or used [ride). True if that was a ride attempt.</summary>
    public static bool TryRide(Mobile from, BaseCreature pet, bool byCommand = false)
    {
        if (from is not PlayerMobile pm || pet.ControlMaster != pm || !Companions.IsCompanion(pet))
        {
            return false;
        }

        if (!CompanionEvolution.IsEvolved(pet) || Companions.LevelOf(pet) < CompanionEvolution.RideLevel)
        {
            if (byCommand)
            {
                pm.SendMessage($"{pet.Name} can be ridden once it has evolved and reached level {CompanionEvolution.RideLevel}.");
            }

            return false; // a normal double-click (paperdoll etc.)
        }

        if (!CanRide(pet))
        {
            pm.SendMessage($"{pet.Name}'s riding form isn't in the game yet.");
            return true;
        }

        if (pet.IsDeadPet || !pm.Alive)
        {
            pm.SendMessage("Not now.");
            return true;
        }

        if (pet.Map != pm.Map || !pm.InRange(pet, 2))
        {
            pm.SendLocalizedMessage(500206); // That is too far away to ride.
            return true;
        }

        if (pm.Mounted)
        {
            pm.SendLocalizedMessage(1005583); // Please dismount first.
            return true;
        }

        if (pet.Combatant != null || pm.Combatant != null && pm.Warmode)
        {
            pm.SendMessage($"{pet.Name} is too worked up to ride: finish the fight first.");
            return true;
        }

        var item = new CompanionMountItem(pet);
        pm.AddItem(item);
        pet.Combatant = null;
        pet.Warmode = false;
        pet.Internalize();
        pm.PlaySound(0x0A8);
        pm.SendMessage(0x3F, $"You ride {pet.Name}. Double-click yourself to get off.");
        return true;
    }
}

/// <summary>The ridden companion, worn on the mount layer. Getting off puts the companion back in the world.</summary>
[SerializationGenerator(0, false)]
public partial class CompanionMountItem : Item, IMount, IMountItem
{
    [SerializableField(0)]
    private BaseCreature _pet;

    public CompanionMountItem(BaseCreature pet) : base(CompanionRide.MountItemFor(pet))
    {
        _pet = pet;
        Layer = Layer.Mount;
        Movable = false;
        Hue = pet.Hue; // its coat colour
    }

    public IMount Mount => this;

    public Mobile Rider
    {
        get => Parent as Mobile;
        set
        {
            if (value == null)
            {
                Release();
            }
        }
    }

    public int StepsMax => 3840;
    public int StepsGainedPerIdleTime => 1;
    public TimeSpan IdleTimePerStepsGain => TimeSpan.FromSeconds(1);

    public void OnRiderDamaged(int amount, Mobile from, bool willKill)
    {
    }

    public override DeathMoveResult OnParentDeath(Mobile parent)
    {
        Release(parent);
        return DeathMoveResult.RemainEquipped;
    }

    /// <summary>Puts the companion back beside the rider and removes this item.</summary>
    private void Release(Mobile rider = null, bool deleting = false)
    {
        rider ??= Parent as Mobile;
        var pet = _pet;
        _pet = null;

        if (pet is { Deleted: false } && rider != null)
        {
            var map = rider.Map == null || rider.Map == Map.Internal ? rider.LogoutMap : rider.Map;
            var loc = rider.Map == null || rider.Map == Map.Internal ? rider.LogoutLocation : rider.Location;
            pet.Direction = rider.Direction;
            pet.MoveToWorld(loc, map);
            if (pet.ControlOrder != OrderType.Stay)
            {
                pet.ControlTarget = rider;
                pet.ControlOrder = OrderType.Follow;
            }
        }

        if (!deleting && !Deleted)
        {
            Delete();
        }
    }

    public override void OnDelete()
    {
        if (_pet != null)
        {
            Release(null, true);
        }

        base.OnDelete();
    }

    [AfterDeserialization]
    private void AfterDeserialization()
    {
        if (_pet == null || _pet.Deleted)
        {
            Timer.DelayCall(Delete);
        }
    }
}
