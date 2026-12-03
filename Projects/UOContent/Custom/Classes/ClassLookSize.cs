using System.Collections.Generic;
using Server.Custom.Pets;
using Server.Mobiles;
using Server.Network;

namespace Server.Custom.Classes;

/// <summary>
/// Class looks drawn bigger than their art (our client scales the body and everything it holds or wears, from the feet).
/// Sent with every full mobile packet, which a body change also sends, so switching look back resets it to 100%.
/// </summary>
public static class ClassLookSize
{
    private static readonly Dictionary<int, int> Sizes = new()
    {
        [1075] = 110, // Bulwark (male)
        [1098] = 110  // Bulwark (female)
    };

    public static void Configure()
    {
        OutgoingMobilePackets.MobileIncomingHook += (ns, beheld) =>
        {
            if (beheld is PlayerMobile pm)
            {
                // a Shapeshifter's bear is drawn 10% bigger (a body change re-sends this packet, so it resets)
                var pct = Talismans.TalismanSystem.InBearForm(pm) ? 110 : Sizes.TryGetValue(pm.Body.BodyID, out var p) ? p : 100;
                CompanionSize.Send(ns, pm, pct);
            }
        };
    }
}
