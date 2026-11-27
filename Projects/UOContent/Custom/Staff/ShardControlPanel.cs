using System;
using Server.Accounting;
using Server.Custom.Boosts;
using Server.Custom.Bosses;
using Server.Custom.Housing;
using Server.Custom.Murder;
using Server.Custom.Pets;
using Server.Gumps;
using Server.Mobiles;
using Server.Network;
using Server.Targeting;

namespace Server.Custom.Staff;

/// <summary>
/// Shard custom: an owner's control panel for testing the custom systems in game.
/// Type [shard. Only works for characters on an Owner (or Administrator) account, and still
/// works while the character itself is switched to Player mode, so the owner can test
/// everything as a normal player and switch back.
/// </summary>
public static class ShardControlPanel
{
    public static void Initialize()
    {
        // Accounts listed here (comma separated) are promoted to Owner every time the server starts.
        var owners = ServerConfiguration.GetOrUpdateSetting("shard.ownerAccounts", "");
        EventSink.ServerStarted += () => PromoteOwners(owners);

        CommandSystem.Register("Shard", AccessLevel.Player, e =>
        {
            if (IsShardOwner(e.Mobile) && e.Mobile is PlayerMobile pm)
            {
                pm.SendGump(new ShardControlGump(pm));
            }
        });
    }

    private static void PromoteOwners(string list)
    {
        foreach (var name in list.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (Accounts.GetAccount(name) is Account acct && acct.AccessLevel < AccessLevel.Owner)
            {
                acct.AccessLevel = AccessLevel.Owner;

                // Existing characters keep their own access level, so raise them once here.
                for (var i = 0; i < acct.Length; i++)
                {
                    if (acct[i] is { } ch)
                    {
                        ch.AccessLevel = AccessLevel.Owner;
                    }
                }

                Console.WriteLine($"Shard: account '{name}' promoted to Owner (shard.ownerAccounts).");
            }
        }
    }

    public static bool IsShardOwner(Mobile m) =>
        m.Account is Account a && a.AccessLevel >= AccessLevel.Administrator;
}

public class ShardControlGump : DynamicGump
{
    private enum Btn
    {
        ToggleMode = 1,
        BoostSkill,
        BoostWealth,
        BoostHarvest,
        BoostPetXP,
        Crystals,
        PlaceAltar,
        InvasionStart,
        InvasionStop,
        MakeRed,
        ClearMurders,
        ApplyPenalty,
        SpawnPet,
        PetXP,
        Gold,
        MaxSkills,
        ResetSkills,
        Save,
        CreateWorld,
        WBB,
        Teleport,
        CommandBar,
        Items,
        Blessed
    }

    private readonly PlayerMobile _pm;

    public override bool Singleton => true;

    public ShardControlGump(PlayerMobile pm) : base(50, 50) => _pm = pm;

    protected override void BuildLayout(ref DynamicGumpBuilder builder)
    {
        var playerMode = _pm.AccessLevel == AccessLevel.Player;

        builder.AddPage();
        builder.AddBackground(0, 0, 520, 594, 9270);
        builder.AddAlphaRegion(10, 10, 500, 574);
        builder.AddHtml(20, 18, 480, 20, "<BASEFONT COLOR=#FFD700><CENTER><BIG>Shard Control Panel</BIG></CENTER></BASEFONT>");

        var mode = playerMode ? "<BASEFONT COLOR=#66FF66>PLAYER</BASEFONT>" : "<BASEFONT COLOR=#FF6666>OWNER</BASEFONT>";
        builder.AddHtml(20, 42, 480, 20, $"<BASEFONT COLOR=#FFFFFF>Mode: </BASEFONT>{mode}");

        var y = 70;
        Row(ref builder, ref y, Btn.ToggleMode, playerMode ? "Switch to OWNER mode (staff powers)" : "Switch to PLAYER mode (test as a normal player)");
        Row(ref builder, ref y, Btn.Blessed, _pm.Blessed
            ? "Invulnerable: ON (you cannot attack or be hurt) - turn off"
            : "Invulnerable: OFF (you can fight and die) - turn on");

        Header(ref builder, ref y, "Boosts (1 hour scroll to backpack)");
        Pair(ref builder, ref y, Btn.BoostSkill, "Skill Gain", Btn.BoostWealth, "Wealth");
        Pair(ref builder, ref y, Btn.BoostHarvest, "Harvest", Btn.BoostPetXP, "Pet XP");

        Header(ref builder, ref y, "Bosses and invasions");
        Pair(ref builder, ref y, Btn.Crystals, "Give 50 crystals", Btn.PlaceAltar, "Place boss altar here");
        Pair(ref builder, ref y, Btn.InvasionStart, "Start random invasion", Btn.InvasionStop, "Stop invasion");

        Header(ref builder, ref y, "Murder system");
        Pair(ref builder, ref y, Btn.MakeRed, "Set 5 murder counts", Btn.ClearMurders, "Clear counts + penalty");
        Row(ref builder, ref y, Btn.ApplyPenalty, "Apply murder penalty now");

        Header(ref builder, ref y, "Pets, gold and skills");
        Pair(ref builder, ref y, Btn.SpawnPet, "Spawn a tame drake", Btn.PetXP, "Give a pet 5,000 XP");
        Pair(ref builder, ref y, Btn.Gold, "100,000 gold to bank", Btn.MaxSkills, "All skills to 100");
        Row(ref builder, ref y, Btn.ResetSkills, "All skills to 0");

        Header(ref builder, ref y, "World");
        Pair(ref builder, ref y, Btn.Save, "Save world", Btn.CreateWorld, "Build world (doors, spawns...)");
        Pair(ref builder, ref y, Btn.Teleport, "Teleport to any location", Btn.WBB, "West Britain bank (no-gain)");
        Pair(ref builder, ref y, Btn.CommandBar, "Show the command bar", Btn.Items, "Items and events page");

        var skills = HouseRequirements.GetAccountSkillPoints(_pm);
        var played = HouseRequirements.GetAccountGameTime(_pm);
        builder.AddHtml(
            20,
            y + 6,
            480,
            40,
            $"<BASEFONT COLOR=#AAAAAA>Housing: {skills:N0}/{HouseRequirements.MinAccountSkillPoints:N0} account skill points, " +
            $"{(int)played.TotalHours}h/{(int)HouseRequirements.MinAccountGameTime.TotalHours}h played. " +
            $"Murder penalty: {(MurderPenalty.IsPenalized(_pm) ? MurderPenalty.FormatTime(MurderPenalty.GetRemaining(_pm)) : "none")}.</BASEFONT>"
        );
    }

    private static void Header(ref DynamicGumpBuilder b, ref int y, string text)
    {
        y += 4;
        b.AddHtml(20, y, 480, 18, $"<BASEFONT COLOR=#FFD700>{text}</BASEFONT>");
        y += 20;
    }

    private static void Row(ref DynamicGumpBuilder b, ref int y, Btn id, string text)
    {
        b.AddButton(25, y, 4005, 4007, (int)id);
        b.AddHtml(60, y + 2, 440, 20, $"<BASEFONT COLOR=#FFFFFF>{text}</BASEFONT>");
        y += 24;
    }

    private static void Pair(ref DynamicGumpBuilder b, ref int y, Btn a, string aText, Btn c, string cText)
    {
        b.AddButton(25, y, 4005, 4007, (int)a);
        b.AddHtml(60, y + 2, 200, 20, $"<BASEFONT COLOR=#FFFFFF>{aText}</BASEFONT>");
        b.AddButton(265, y, 4005, 4007, (int)c);
        b.AddHtml(300, y + 2, 200, 20, $"<BASEFONT COLOR=#FFFFFF>{cText}</BASEFONT>");
        y += 24;
    }

    public override void OnResponse(NetState state, in RelayInfo info)
    {
        if (info.ButtonID == 0 || !ShardControlPanel.IsShardOwner(_pm))
        {
            return;
        }

        var reopen = true;

        switch ((Btn)info.ButtonID)
        {
            case Btn.ToggleMode:
                {
                    _pm.AccessLevel = _pm.AccessLevel == AccessLevel.Player
                        ? ((Account)_pm.Account).AccessLevel
                        : AccessLevel.Player;
                    if (_pm.AccessLevel == AccessLevel.Player)
                    {
                        // Staff characters start blessed, which also stops them attacking.
                        _pm.Blessed = false;
                    }

                    _pm.SendMessage(0x35, $"You are now in {(_pm.AccessLevel == AccessLevel.Player ? "PLAYER" : "OWNER")} mode. [shard still works.");
                    break;
                }
            case Btn.Blessed:
                {
                    _pm.Blessed = !_pm.Blessed;
                    _pm.SendMessage(_pm.Blessed ? "You are now invulnerable (and cannot attack)." : "You are no longer invulnerable. You can fight, and you can die.");
                    break;
                }
            case Btn.BoostSkill:   GiveBoost(BoostType.SkillGain); break;
            case Btn.BoostWealth:  GiveBoost(BoostType.Wealth); break;
            case Btn.BoostHarvest: GiveBoost(BoostType.Harvest); break;
            case Btn.BoostPetXP:   GiveBoost(BoostType.PetXP); break;
            case Btn.Crystals:
                {
                    _pm.AddToBackpack(new BossCrystal(50));
                    _pm.SendMessage("50 summoning crystals added to your backpack.");
                    break;
                }
            case Btn.PlaceAltar:
                {
                    var altar = new BossAltar();
                    altar.MoveToWorld(new Point3D(_pm.X + 1, _pm.Y, _pm.Z), _pm.Map);
                    _pm.SendMessage("Boss altar placed (Balron, \"the Arch Demon\"). Use [props on it to change the boss.");
                    break;
                }
            case Btn.InvasionStart:
                {
                    _pm.SendMessage(Invasions.Invasions.Start(null, null) ? Invasions.Invasions.GetStatus() : "An invasion is already running.");
                    break;
                }
            case Btn.InvasionStop:
                {
                    Invasions.Invasions.Stop(false);
                    _pm.SendMessage("Invasion stopped.");
                    break;
                }
            case Btn.MakeRed:
                {
                    _pm.Kills = 5;
                    _pm.ShortTermMurders = 5;
                    _pm.SendMessage("You now have 5 murder counts (red).");
                    break;
                }
            case Btn.ClearMurders:
                {
                    _pm.Kills = 0;
                    _pm.ShortTermMurders = 0;
                    MurderPenalty.Clear(_pm);
                    _pm.SendMessage("Murder counts and penalty cleared.");
                    break;
                }
            case Btn.ApplyPenalty:
                {
                    MurderPenalty.Apply(_pm);
                    break;
                }
            case Btn.SpawnPet:
                {
                    var drake = new Drake();
                    drake.MoveToWorld(_pm.Location, _pm.Map);
                    drake.SetControlMaster(_pm);
                    drake.ControlOrder = OrderType.Follow;
                    drake.ControlTarget = _pm;
                    drake.IsBonded = true;
                    _pm.SendMessage("A bonded drake now follows you.");
                    break;
                }
            case Btn.PetXP:
                {
                    reopen = false;
                    _pm.SendMessage("Target a tamed pet to give it 5,000 experience.");
                    _pm.Target = new PetXPTarget();
                    break;
                }
            case Btn.Gold:
                {
                    Banker.Deposit(_pm, 100000);
                    _pm.SendMessage("100,000 gold deposited in your bank.");
                    break;
                }
            case Btn.MaxSkills:
            case Btn.ResetSkills:
                {
                    var value = (Btn)info.ButtonID == Btn.MaxSkills ? 100.0 : 0.0;
                    for (var i = 0; i < _pm.Skills.Length; i++)
                    {
                        _pm.Skills[i].Base = value;
                    }

                    _pm.SendMessage($"All skills set to {value}.");
                    break;
                }
            case Btn.Save:
                {
                    World.Save();
                    break;
                }
            case Btn.CreateWorld:
                {
                    reopen = false;
                    if (_pm.AccessLevel < AccessLevel.Developer)
                    {
                        _pm.SendMessage("Switch to OWNER mode first.");
                        break;
                    }

                    // ModernUO has no single CreateWorld command; run each generator in turn.
                    string[] steps =
                    {
                        "DoorGen", "SignGen", "TelGen", "MoonGen", "Decorate",
                        "ImportSpawners Data/Spawns/shared/felucca/*.json", "GenChamps", "GenerateFactions",
                        "BuildDungeons", "BuildHub"
                    };

                    foreach (var step in steps)
                    {
                        _pm.SendMessage($"Running [{step} ...");
                        CommandSystem.Handle(_pm, $"{CommandSystem.Prefix}{step}");
                    }

                    _pm.SendMessage(0x3F, "World build finished. Type [save to keep it.");
                    break;
                }
            case Btn.Teleport:
                {
                    reopen = false;
                    _pm.SendGump(new ShardTeleportGump(_pm));
                    break;
                }
            case Btn.Items:
                {
                    reopen = false;
                    _pm.SendGump(new ShardItemsGump(_pm));
                    break;
                }
            case Btn.CommandBar:
                {
                    _pm.SendGump(new ShardCommandBar(_pm));
                    break;
                }
            case Btn.WBB:
                {
                    _pm.MoveToWorld(new Point3D(1425, 1690, 10), Map.Felucca);
                    _pm.SendMessage("West Britain bank. Use a skill here to confirm you get no gains; type [where to see coordinates.");
                    break;
                }
        }

        if (reopen)
        {
            _pm.SendGump(new ShardControlGump(_pm));
        }
    }

    private void GiveBoost(BoostType type)
    {
        _pm.AddToBackpack(new BoostScroll(type));
        _pm.SendMessage($"{ShardBoosts.GetName(type)} boost scroll added to your backpack.");
    }

    private class PetXPTarget : Target
    {
        public PetXPTarget() : base(15, false, TargetFlags.None)
        {
        }

        protected override void OnTarget(Mobile from, object targeted)
        {
            if (targeted is BaseCreature { Controlled: true, ControlMaster: PlayerMobile owner } pet)
            {
                PetLeveling.AddExperience(pet, owner, 5000);
                from.SendMessage($"{pet.Name} is now level {PetLeveling.GetLevel(pet)}.");
            }
            else
            {
                from.SendMessage("That is not a tamed pet.");
            }

            if (from is PlayerMobile pm)
            {
                pm.SendGump(new ShardControlGump(pm));
            }
        }
    }
}
