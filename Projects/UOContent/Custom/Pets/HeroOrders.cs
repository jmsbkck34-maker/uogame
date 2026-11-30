using System;
using System.Collections.Generic;
using Server.Items;
using Server.Mobiles;

namespace Server.Custom.Pets;

/// <summary>
/// Playing with others: while another player is in the world (they joined you, or you joined them), heroes say
/// their help isn't needed, wait in Kaelin's sanctum, and come back when you're on your own again.
/// (Spoken travel orders for healer and mage heroes are in HeroCompanionTravel.cs.)
/// </summary>
public partial class HeroCompanion
{
    private const string AwayFlag = "heroaway";

    // ------------------------------------------------------------------ stepping aside when others are here

    public static void Initialize()
    {
        Timer.DelayCall(TimeSpan.FromSeconds(15), TimeSpan.FromSeconds(10), () =>
        {
            try
            {
                CheckCompany();
            }
            catch (Exception e)
            {
                Console.WriteLine($"HeroCompanion: {e}");
            }
        });
    }

    private static void CheckCompany()
    {
        var players = 0;
        foreach (var ns in Network.NetState.Instances)
        {
            if (ns.Mobile is PlayerMobile { AccessLevel: AccessLevel.Player })
            {
                players++;
            }
        }

        foreach (var h in new List<HeroCompanion>(_byOwner.Values))
        {
            if (h.Deleted || h._owner == null || h._owner.Deleted)
            {
                continue;
            }

            var away = ShardData.HasFlag(h._owner, AwayFlag);
            if (players >= 2 && !away)
            {
                StepAside(h);
            }
            else if (players < 2 && away)
            {
                ComeBack(h);
            }
        }
    }

    public static bool IsAway(PlayerMobile pm) => ShardData.HasFlag(pm, AwayFlag);

    private static void StepAside(HeroCompanion h)
    {
        ShardData.SetFlag(h._owner, AwayFlag);
        h.Unsummon();
        h.Combatant = null;
        h.Warmode = false;
        h.ControlOrder = OrderType.Stay;
        if (h.Map != null && h.Map != Map.Internal)
        {
            h.Say("I see my help is not needed right now. I'll wait with Kaelin.");
            Effects.SendLocationParticles(EffectItem.Create(h.Location, h.Map, EffectItem.DefaultDuration), 0x3728, 10, 10, 2023);
        }

        var spot = Prologue.PrologueCamp.FindSpot(Map.Felucca, new Point3D(Prologue.KaelinSanctum.KaelinSpot.X + 2,
            Prologue.KaelinSanctum.KaelinSpot.Y + 1, Prologue.KaelinSanctum.KaelinSpot.Z), 3);
        h.Home = spot;
        h.MoveToWorld(spot, Map.Felucca);
        h._owner.SendMessage(0x3F, $"{h.Name} waits in Kaelin's sanctum while other adventurers are with you.");
    }

    private static void ComeBack(HeroCompanion h)
    {
        foreach (var _ in ShardData.TakeFlagsWithPrefix(h._owner, AwayFlag))
        {
        }

        h.ControlOrder = OrderType.Follow;
        h.ControlTarget = h._owner;
        if (h._owner.NetState != null)
        {
            Call(h._owner, false);
            h.Say("Kaelin says you could use a hand again. Here I am.");
        }
    }
}
