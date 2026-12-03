using System;

namespace Server.Custom.Talismans;

/// <summary>Shard custom: the five Ascendant talismans, one per playstyle.</summary>
public enum TalismanKind
{
    Archmage, // spell casters
    Bulwark,  // tanks (melee, takes less damage)
    Warlord,  // melee damage
    Hunter,   // archery
    Assassin, // one-handed weapons and poison (was "Shadow"; same saved value)
    Cleric,   // healers
    Bard,     // provocation, peacemaking and discordance
    Beastmaster, // tamers and their pets
    Summoner,    // summoned creatures
    Crafter,     // crafting and gathering
    Shapeshifter, // beast forms
    Adventurer    // the generic class: the pre-class look with real gear, a bit of everything
}

/// <summary>Shard custom: every sigil (ability) a talisman can hold. Values are saved: append only.</summary>
public enum SigilKind
{
    // Archmage
    ArcLightning,
    Overcharge,
    Siphon,
    Clarity,
    ManaShield,

    // Bulwark
    Thornhide,
    SecondWind,
    Antivenom,
    ShieldSlam,
    Bloodleech,

    // Warlord
    Flurry,
    Rend,
    Cleave,
    BattleCry,
    Bloodlust,

    // Hunter
    PiercingShot,
    Hamstring,
    ArrowStorm,
    Scavenger,
    MarkedPrey,

    // Assassin
    ExploitWeakness,
    VenomEdge,
    GuttingStrike,
    SmokeVeil,
    Evasion,

    // Cleric
    Sanctuary,
    MassMend,
    Purify,
    Grace,
    SmiteUndead,

    // Bard
    BattleHymn,
    RallyingSong,
    Lullaby,
    EchoingDiscord,
    Dirge,

    // Beastmaster
    PackLeader,
    MendBeast,
    FeralCommand,
    Kinship,
    CallOfTheWild,

    // Summoner
    SoulLantern,
    BoundSpirits,
    SpiritLink,
    SoulSiphon,
    GraveCall,

    // Crafter
    Masterwork,
    Salvage,
    BountifulHarvest,
    GemSense,
    TinkersInsight,

    // Shapeshifter
    WolfForm,
    BearForm,
    DrakeForm,
    FeralRegeneration,
    PackHowl,

    // Shapeshifter (added 2 Dec: Bear Form became the class's starting form, this took its place in the drops)
    SavageCharge
}

public enum SigilQuality
{
    Faint,  // raises the sigil's level cap by 1, up to 5
    Bright, // raises it by 2, up to 10
    Radiant // raises it by 1, from 10 up to 15
}

public record TalismanInfo(TalismanKind Kind, string Name, int ItemId, int Hue, string Style, string Bonus);

public record SigilInfo(SigilKind Kind, TalismanKind Talisman, string Name, bool Active, string Description);

public static class TalismanDefs
{
    public const int MaxLevel = 10;
    public const int MaxSigilLevel = 15;
    public const int MaxActiveSigils = 4;

    public static readonly TalismanInfo[] Talismans =
    {
        new(TalismanKind.Archmage, "Talisman of the Archmage", 0x2F58, 0x4F2, "Spell casters",
            "+2% spell damage and -5% mana cost per level. Your staff channels spells (it stays in hand). A resisted spell refunds half its mana. Experience from spell damage; armor slows it."),
        new(TalismanKind.Bulwark, "Bulwark Talisman", 0x2F59, 0x3B2, "Tanks",
            "-3% damage taken from creatures per level; caps one creature hit; parry empowers your next hit; each missed parry adds +10% parry chance (up to +50%) until you parry. Rally: at 5% health or less, a hit has a 5% chance to restore 50 hit points (once every 5 minutes). Experience from melee damage."),
        new(TalismanKind.Warlord, "Warlord's Talisman", 0x2F5A, 0x21, "Melee fighters",
            "+4% melee damage and +1% damage taken per level. Fury: +1% damage for every 1% of health missing (+99% at 1% health). Experience from melee damage."),
        new(TalismanKind.Hunter, "Hunter's Talisman", 0x2F5B, 0x59B, "Archers",
            "+2% bow and crossbow damage and +2% hit chance per level. Track a creature to mark its kind: +0.2% damage to them per Tracking point. Each archery hit has a 3% a level chance to stun for 3 seconds (not champions or bosses). Experience from archery damage."),
        new(TalismanKind.Assassin, "Assassin's Talisman", 0x2F58, 0x455, "One-handed weapons and poisoners",
            "+2% one-handed weapon damage, +2% poison damage and 2% chance per hit to refill all poison charges, per level. A kill has a 5% a level chance to vanish you into hiding; your first strike from stealth does 500% damage. Experience from one-handed weapon damage."),
        new(TalismanKind.Cleric, "Cleric's Talisman", 0x2F59, 0x47E, "Healers",
            "+3% healing from bandages and healing spells per level. Healing a player also gives them a shield of half the amount healed (up to their max hit points). Your staff channels spells. Experience from the hit points you heal."),
        new(TalismanKind.Bard, "Bard's Talisman", 0x2F5B, 0x2B, "Bards",
            "Provocation, peacemaking and discordance are easier (-2.5 difficulty per level). Experience from successful songs and from creatures you provoke."),
        new(TalismanKind.Beastmaster, "Beastmaster's Talisman", 0x2F5A, 0x1BB, "Tamers",
            "Your pets deal +2% damage and have +5% hit points per level. Unbreakable Bond: a pet that would die has a 5% a level chance to survive at 25% health (each pet once every 5 minutes). Experience from your pets' damage."),
        new(TalismanKind.Summoner, "Summoner's Talisman", 0x2F58, 0x497, "Summoners",
            "Your summoned creatures deal +3% damage and have +5% hit points per level; Spirit Speak makes them up to 50% stronger and last up to 50% longer. One more follower slot. Your staff channels spells. Experience from your summons' damage."),
        new(TalismanKind.Crafter, "Crafter's Talisman", 0x2F5B, 0x973, "Crafters and gatherers",
            "+2% chance to craft exceptional items per level. Experience from crafting and gathering."),
        new(TalismanKind.Shapeshifter, "Shapeshifter's Talisman", 0x2F5A, 0x48F, "Shapeshifters",
            "In a beast form, +3% melee damage per level and +0.5% per Animal Lore point (with a staff or bare hands; it trains as you fight), and you move at mounted speed. Starts with Bear Form. Track a creature to mark its kind for bonus damage. Experience from melee damage."),
        new(TalismanKind.Adventurer, "Adventurer's Talisman", 0x2F59, 0x0, "Adventurers (any gear, your own look)",
            "+1.5% weapon damage, spell damage and healing per level. Holds up to 2 sigils borrowed from the Bulwark, Warlord, Hunter, Assassin, Archmage and Cleric (up to level 8). No gear limits; you keep your own look with the gear you wear. Experience from weapon and spell damage and healing.")
    };

    public static readonly SigilInfo[] Sigils =
    {
        new(SigilKind.ArcLightning, TalismanKind.Archmage, "Arc Lightning", false,
            "Spell damage can arc to nearby creatures for part of the damage. More targets with levels."),
        new(SigilKind.Overcharge, TalismanKind.Archmage, "Overcharge", false,
            "Your next damaging spell after the cooldown hits harder."),
        new(SigilKind.Siphon, TalismanKind.Archmage, "Siphon", false,
            "Spell damage can return part of the damage as mana."),
        new(SigilKind.Clarity, TalismanKind.Archmage, "Clarity", true,
            "Use: spells cost much less mana for 15 seconds."),
        new(SigilKind.ManaShield, TalismanKind.Archmage, "Mana Shield", true,
            "Use: for 20 seconds, half of creature damage is paid with mana instead of hits."),

        new(SigilKind.Thornhide, TalismanKind.Bulwark, "Thornhide", false,
            "Creatures that strike you can take part of the damage back."),
        new(SigilKind.SecondWind, TalismanKind.Bulwark, "Second Wind", false,
            "Below 35% hits, you recover a burst of health."),
        new(SigilKind.Antivenom, TalismanKind.Bulwark, "Antivenom", false,
            "While poisoned, taking damage can cure the poison."),
        new(SigilKind.ShieldSlam, TalismanKind.Bulwark, "Shield Slam", false,
            "With a shield equipped, your melee hits can stun the creature."),
        new(SigilKind.Bloodleech, TalismanKind.Bulwark, "Bloodleech", false,
            "When hurt, you can drain health from creatures around you."),

        new(SigilKind.Flurry, TalismanKind.Warlord, "Flurry", false,
            "Melee hits can strike a second time at once."),
        new(SigilKind.Rend, TalismanKind.Warlord, "Rend", false,
            "Melee hits can open a bleeding wound."),
        new(SigilKind.Cleave, TalismanKind.Warlord, "Cleave", false,
            "Melee hits can also strike other creatures next to you."),
        new(SigilKind.BattleCry, TalismanKind.Warlord, "Battle Cry", true,
            "Use: restores your stamina and raises dexterity for 20 seconds."),
        new(SigilKind.Bloodlust, TalismanKind.Warlord, "Bloodlust", false,
            "Melee hits can heal you for part of the damage."),

        new(SigilKind.PiercingShot, TalismanKind.Hunter, "Piercing Shot", true,
            "Use: a shot that hits every creature in a line toward your target."),
        new(SigilKind.Hamstring, TalismanKind.Hunter, "Hamstring", false,
            "Archery hits can pin a creature in place (not champions or bosses)."),
        new(SigilKind.ArrowStorm, TalismanKind.Hunter, "Arrow Storm", true,
            "Use: four volleys rain down on creatures around your target."),
        new(SigilKind.Scavenger, TalismanKind.Hunter, "Scavenger", false,
            "When a creature you shot dies, nearby arrows and bolts return to your pack."),
        new(SigilKind.MarkedPrey, TalismanKind.Hunter, "Marked Prey", false,
            "Your first shot marks a creature: your shots deal more damage to it for 10 seconds."),

        new(SigilKind.ExploitWeakness, TalismanKind.Assassin, "Exploit Weakness", false,
            "More damage against creatures below half health."),
        new(SigilKind.VenomEdge, TalismanKind.Assassin, "Venom Edge", false,
            "More damage against poisoned creatures."),
        new(SigilKind.GuttingStrike, TalismanKind.Assassin, "Gutting Strike", false,
            "Hits can open a deep bleeding wound."),
        new(SigilKind.SmokeVeil, TalismanKind.Assassin, "Smoke Veil", true,
            "Use: vanish into hiding at once."),
        new(SigilKind.Evasion, TalismanKind.Assassin, "Evasion", false,
            "Creature hits can glance off you for less damage."),

        new(SigilKind.Sanctuary, TalismanKind.Cleric, "Sanctuary", true,
            "Use: you and nearby allies take less damage from creatures for a short time."),
        new(SigilKind.MassMend, TalismanKind.Cleric, "Mass Mend", true,
            "Use: heals you, nearby allies and their pets."),
        new(SigilKind.Purify, TalismanKind.Cleric, "Purify", true,
            "Use: cures poison, curses and paralysis on you and nearby allies."),
        new(SigilKind.Grace, TalismanKind.Cleric, "Grace", false,
            "Healing someone else also heals you for part of it."),
        new(SigilKind.SmiteUndead, TalismanKind.Cleric, "Smite Undead", false,
            "Your weapons and spells deal more damage to the undead."),

        new(SigilKind.BattleHymn, TalismanKind.Bard, "Battle Hymn", true,
            "Use: you and nearby allies deal more weapon and spell damage for 20 seconds."),
        new(SigilKind.RallyingSong, TalismanKind.Bard, "Rallying Song", true,
            "Use: you and nearby allies recover hit points over 10 seconds."),
        new(SigilKind.Lullaby, TalismanKind.Bard, "Lullaby", true,
            "Use: creatures around you stop fighting for a few seconds (not bosses)."),
        new(SigilKind.EchoingDiscord, TalismanKind.Bard, "Echoing Discord", true,
            "Use: creatures around your target take more damage from everyone for 15 seconds."),
        new(SigilKind.Dirge, TalismanKind.Bard, "Dirge", false,
            "Creatures you provoke deal more damage."),

        new(SigilKind.PackLeader, TalismanKind.Beastmaster, "Pack Leader", false,
            "One more follower slot (two at sigil level 10)."),
        new(SigilKind.MendBeast, TalismanKind.Beastmaster, "Mend Beast", true,
            "Use: heals and cures every pet of yours nearby."),
        new(SigilKind.FeralCommand, TalismanKind.Beastmaster, "Feral Command", true,
            "Use: your pets deal much more damage for 15 seconds."),
        new(SigilKind.Kinship, TalismanKind.Beastmaster, "Kinship", false,
            "Your pets take less damage from creatures' attacks."),
        new(SigilKind.CallOfTheWild, TalismanKind.Beastmaster, "Call of the Wild", true,
            "Use: a dire wolf answers your call and fights for you for a while."),

        new(SigilKind.SoulLantern, TalismanKind.Summoner, "Soul Lantern", true,
            "Use: a gloom wisp answers your lantern and fights for you."),
        new(SigilKind.BoundSpirits, TalismanKind.Summoner, "Bound Spirits", false,
            "One more follower slot (two at sigil level 10)."),
        new(SigilKind.SpiritLink, TalismanKind.Summoner, "Spirit Link", false,
            "A summon of yours nearby takes part of the creature damage meant for you."),
        new(SigilKind.SoulSiphon, TalismanKind.Summoner, "Soul Siphon", false,
            "Your summons' hits restore some of your mana."),
        new(SigilKind.GraveCall, TalismanKind.Summoner, "Grave Call", true,
            "Use: raise the dead to fight for you: a skeleton, then a bone knight, then a skeletal knight as the sigil grows."),

        new(SigilKind.Masterwork, TalismanKind.Crafter, "Masterwork", false,
            "Exceptional weapons and armor you craft can come out magic (Ruin to Power, Defense to Fortification)."),
        new(SigilKind.Salvage, TalismanKind.Crafter, "Salvage", false,
            "Creatures you kill can leave ingots or leather behind."),
        new(SigilKind.BountifulHarvest, TalismanKind.Crafter, "Bountiful Harvest", false,
            "Mining, lumberjacking and fishing can yield double."),
        new(SigilKind.GemSense, TalismanKind.Crafter, "Gem Sense", false,
            "Gathering can turn up a gem."),
        new(SigilKind.TinkersInsight, TalismanKind.Crafter, "Tinker's Insight", true,
            "Use: repairs everything you're wearing to full."),

        new(SigilKind.WolfForm, TalismanKind.Shapeshifter, "Wolf Form", true,
            "Use: become a wolf, quick and agile: more dexterity and 30% faster attacks. Use again to change back."),
        new(SigilKind.BearForm, TalismanKind.Shapeshifter, "Bear Form", true,
            "Use: become a bear, 10% bigger: +15 strength plus the sigil level, 5x armour, and 10% + 1% per sigil level less creature damage taken. Use again to change back. Every Shapeshifter starts with it."),
        new(SigilKind.DrakeForm, TalismanKind.Shapeshifter, "Drake Form", true,
            "Use: become a drake: more strength and intelligence, melee hits burn (+10% damage plus 1% per 10 Intelligence), spells hit 25% harder, and your first hit after a cooldown breathes a cone of fire at everything in front of you. Use again to change back."),
        new(SigilKind.FeralRegeneration, TalismanKind.Shapeshifter, "Feral Regeneration", false,
            "While in a beast form you slowly heal."),
        new(SigilKind.PackHowl, TalismanKind.Shapeshifter, "Pack Howl", true,
            "Use: two wolves answer your howl and fight for you."),
        new(SigilKind.SavageCharge, TalismanKind.Shapeshifter, "Savage Charge", true,
            "Use, in a beast form: leap at your target from up to 8 tiles away, strike it and stun it briefly (not bosses).")
    };

    public static TalismanInfo Get(TalismanKind kind) => Talismans[(int)kind];

    public static SigilInfo Get(SigilKind kind) => Sigils[(int)kind];

    /// <summary>Talisman experience needed to go from a level to the next (level 0 = not yet level 1).</summary>
    public static int ExperienceToNext(int level) =>
        level >= MaxLevel ? 0 : (int)(6000 * Math.Pow(level + 1, 1.35));

    /// <summary>Sigil uses needed to go from a level to the next.</summary>
    public static int SigilUsesToNext(int level) =>
        level >= MaxSigilLevel ? 0 : (int)Math.Round(6 * Math.Pow(level + 1, 1.45));

    /// <summary>Talisman levels at which the 1st, 2nd, 3rd and 4th active sigil slots open.</summary>
    public static readonly int[] SlotLevels = { 1, 3, 6, 9 };

    public static int OpenSlots(int talismanLevel)
    {
        var slots = 0;
        foreach (var l in SlotLevels)
        {
            if (talismanLevel >= l)
            {
                slots++;
            }
        }

        return slots;
    }

    public static string QualityName(SigilQuality q) => q switch
    {
        SigilQuality.Faint   => "faint",
        SigilQuality.Bright  => "bright",
        _                    => "radiant"
    };

    public static int QualityHue(SigilQuality q) => q switch
    {
        SigilQuality.Faint  => 0x3B2,
        SigilQuality.Bright => 0x501,
        _                   => 0x8A5
    };
}
