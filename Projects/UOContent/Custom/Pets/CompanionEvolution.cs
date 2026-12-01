using System;
using Server.Gumps;
using Server.Mobiles;
using Server.Network;

namespace Server.Custom.Pets;

/// <summary>
/// After level 25 a companion evolves into a new form with its own model:
/// the cat into a Warcat (body 1352), the dog into a Warhound (body 1358), the chicken into a Warfowl (body 1363).
/// It keeps its name, coat colour, stats and trait. Until the helper's art is built the
/// companion keeps its old look; it takes the new form at the next restart once the model exists.
/// The growth from CompanionSize stops at the evolution: the new model is drawn bigger itself.
/// </summary>
public static class CompanionEvolution
{
    public const int EvolveAtLevel = 26; // "after level 25"
    public const int WarcatBody = 1352;
    public const int WarhoundBody = 1358;
    public const int WarfowlBody = 1363;

    // From level 50 it wears a saddle and can be ridden (CompanionRide).
    public const int RideLevel = 50;
    public const int WarcatSaddledBody = 1359;
    public const int WarhoundSaddledBody = 1362;
    public const int WarfowlSaddledBody = 1388;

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

    public static int PlainBody(BaseCreature c) => c switch { Cat => WarcatBody, Chicken => WarfowlBody, _ => WarhoundBody };

    public static int SaddledBody(BaseCreature c) =>
        c switch { Cat => WarcatSaddledBody, Chicken => WarfowlSaddledBody, _ => WarhoundSaddledBody };

    private static bool Built(int body) => new Body(body).Type != BodyType.Empty;

    /// <summary>The model it should show now: saddled from level 50 (once that art exists), else the plain form.</summary>
    public static int EvolvedBody(BaseCreature c) =>
        Companions.LevelOf(c) >= RideLevel && Built(SaddledBody(c)) ? SaddledBody(c) : PlainBody(c);

    public static string FormName(BaseCreature c) =>
        !Companions.IsCompanion(c) ? null :
        IsEvolved(c) ? c switch { Cat => "Warcat", Chicken => "Warfowl", _ => "Warhound" } :
        c switch { Cat => "Cat", Chicken => "Chicken", _ => "Dog" };

    /// <summary>One line of lore for the companion window.</summary>
    public static string Flavour(BaseCreature c, int level) => level switch
    {
        >= RideLevel => "A Warbeast of the old ranger orders, fit to carry a Shardwalker to war.",
        >= EvolveAtLevel => "Awakened by the Gem's power: a Warbeast, as the old orders knew them.",
        >= 15 => "The Gem's trace runs strong in it now. Something in it is waking.",
        _ => "Shard-touched: it grows with every battle you share."
    };

    /// <summary>The evolved model is built into the client art.</summary>
    public static bool HasForm(BaseCreature c) => Built(EvolvedBody(c));

    /// <summary>True while it shows its evolved model (the growth scaling then stops).</summary>
    public static bool ShowsForm(BaseCreature c) =>
        IsEvolved(c) && (c.Body == PlainBody(c) || c.Body == SaddledBody(c));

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
        if (before < RideLevel && now >= RideLevel && before >= EvolveAtLevel)
        {
            Sync(pet); // the saddled model, if it's in
            pet.PublicOverheadMessage(MessageType.Regular, 0x481, false, $"*{pet.Name} is ready to be ridden!*");
            pet.FixedParticles(0x376A, 9, 32, 5030, 0x481, 0, EffectLayer.Waist);
            pet.PlaySound(0x20F);
            owner.SendMessage(0x481, $"{pet.Name} can now carry you into battle: double-click it to ride (or [ride).");
            KaelinNote(owner,
                $"Shardwalker, I felt it from here. {pet.Name} has come fully into the old power. The ranger texts say a " +
                "Warbeast at its height would bear no saddle but its own rider's, and would carry them through fire if asked. " +
                "I had the armourers of the Lycaeum send a war saddle to fit it: you'll find it already wears it.<BR><BR>" +
                "Ride well. Few have seen such a sight since the Gem broke, and fewer lived to write it down.<BR><BR>- Kaelin");
            return;
        }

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
            KaelinNote(owner,
                $"Shardwalker, a moment of your time. What you carry of Mondain's Gem does not stay in you alone: the beasts " +
                $"that bond with a Shardwalker drink it in. I suspected as much when {pet.Name} kept growing.<BR><BR>" +
                $"What it has become has a name in the oldest ranger texts in our library: a <B>{form}</B>, one of the " +
                "Warbeasts the ranger orders of Sosaria rode to war. They were thought lost when the Gem shattered.<BR><BR>" +
                "The texts say they grow stronger still. Keep it close. I would very much like to know what it becomes.<BR><BR>- Kaelin");
        }
        else
        {
            owner.SendMessage(0x481,
                $"{pet.Name} is ready to evolve into a {form}. It takes its new form once that art is in the game.");
        }
    }

    private static void KaelinNote(Mobile owner, string html) =>
        Timer.DelayCall(TimeSpan.FromSeconds(3), () =>
        {
            if (!owner.Deleted && owner.NetState != null)
            {
                owner.SendGump(new KaelinNoteGump(html));
            }
        });
}

/// <summary>A short letter from Kaelin, delivered at a companion's milestones.</summary>
public class KaelinNoteGump : DynamicGump
{
    private readonly string _html;

    public KaelinNoteGump(string html) : base(120, 100) => _html = html;

    protected override void BuildLayout(ref DynamicGumpBuilder b)
    {
        b.AddPage();
        b.AddBackground(0, 0, 380, 300, 9380);
        b.AddHtml(36, 40, 310, 20, "<CENTER><B>A letter from Kaelin</B></CENTER>");
        b.AddHtml(36, 66, 310, 200, _html, scrollbar: true);
    }
}
