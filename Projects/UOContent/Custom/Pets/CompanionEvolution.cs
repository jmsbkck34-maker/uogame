using System;
using Server.Mobiles;
using Server.Network;

namespace Server.Custom.Pets;

/// <summary>
/// After level 25 a cat or dog companion evolves into a new form with its own model:
/// the cat into a Sabrecat (body 1352), the dog into a Direhound (body 1358).
/// It keeps its name, coat colour, stats and trait. Until the helper's art is built the
/// companion keeps its old look; it takes the new form at the next restart once the model exists.
/// The growth from CompanionSize stops at the evolution: the new model is drawn bigger itself.
/// </summary>
public static class CompanionEvolution
{
    public const int EvolveAtLevel = 26; // "after level 25"
    public const int SabrecatBody = 1352;
    public const int DirehoundBody = 1358;

    public static void Initialize()
    {
        // Companions that evolved before (or whose art arrived since): give them their form.
        var n = 0;
        foreach (var m in World.Mobiles.Values)
        {
            if (m is BaseCreature bc && Sync(bc))
            {
                n++;
            }
        }

        if (n > 0)
        {
            Server.Logging.LogFactory.GetLogger(typeof(CompanionEvolution))
                .Information("Companions: {Count} evolved companions given their form", n);
        }
    }

    public static bool IsEvolved(BaseCreature c) =>
        c is { Controlled: true } && Companions.IsCompanion(c) && Companions.LevelOf(c) >= EvolveAtLevel;

    public static int EvolvedBody(BaseCreature c) => c is Cat ? SabrecatBody : DirehoundBody;

    public static string FormName(BaseCreature c) =>
        !Companions.IsCompanion(c) ? null :
        IsEvolved(c) ? c is Cat ? "Sabrecat" : "Direhound" :
        c is Cat ? "Cat" : "Dog";

    /// <summary>The evolved model is built into the client art.</summary>
    public static bool HasForm(BaseCreature c) => new Body(EvolvedBody(c)).Type != BodyType.Empty;

    /// <summary>True while it shows its evolved model (the growth scaling then stops).</summary>
    public static bool ShowsForm(BaseCreature c) => IsEvolved(c) && c.Body == EvolvedBody(c);

    /// <summary>Puts the evolved model on if it's due and built. Returns true if it changed.</summary>
    public static bool Sync(BaseCreature c)
    {
        if (!IsEvolved(c) || !HasForm(c) || c.Body == EvolvedBody(c))
        {
            return false;
        }

        c.Body = EvolvedBody(c); // coat colour (Hue) stays
        return true;
    }

    /// <summary>Called after a level up.</summary>
    public static void OnLevel(BaseCreature pet, Mobile owner, int before, int now)
    {
        if (before >= EvolveAtLevel || now < EvolveAtLevel)
        {
            return;
        }

        var form = FormName(pet);
        if (Sync(pet))
        {
            pet.PublicOverheadMessage(MessageType.Regular, 0x481, false, $"*{pet.Name} evolves into a {form}!*");
            pet.FixedParticles(0x373A, 10, 30, 5052, EffectLayer.Waist);
            pet.FixedParticles(0x376A, 9, 32, 5030, 0x481, 0, EffectLayer.Head);
            pet.PlaySound(0x20F);
            CompanionSize.Broadcast(pet); // back to drawn size: the new model is bigger on its own
            owner.SendMessage(0x481, $"{pet.Name} has evolved into a {form}!");
        }
        else
        {
            owner.SendMessage(0x481,
                $"{pet.Name} is ready to evolve into a {form}. It takes its new form once that art is in the game.");
        }
    }
}
