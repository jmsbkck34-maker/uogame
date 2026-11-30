using System;
using System.Collections.Generic;
using Server.Custom.Boosts;
using Server.Gumps;
using Server.Mobiles;
using Server.Network;

namespace Server.Custom.Achievements;

public enum AchievementCounter
{
    MonsterKills,
    BossKills,
    InvasionVictories,
    BountyHeads,
    ResourcesHarvested,
    HighestPetLevel,
    LegendaryCrafts,
    MonsterContracts
}

/// <summary>
/// Shard custom: achievements. Counters are tracked per character; reaching a threshold
/// unlocks an achievement once and pays its reward to the bank. Players: [achievements.
/// Edit the list below to add or retune achievements (ids must stay unique and stable).
/// </summary>
public class ShardAchievements : GenericPersistence
{
    public record Achievement(int Id, string Name, string Description, AchievementCounter Counter, int Goal, int Gold, int BoostMinutes);

    public static readonly Achievement[] All =
    {
        new(1, "First Blood", "Slay 10 creatures", AchievementCounter.MonsterKills, 10, 500, 0),
        new(2, "Monster Hunter", "Slay 500 creatures", AchievementCounter.MonsterKills, 500, 5000, 60),
        new(3, "Slayer", "Slay 5,000 creatures", AchievementCounter.MonsterKills, 5000, 25000, 120),
        new(4, "Legend of the Wilds", "Slay 25,000 creatures", AchievementCounter.MonsterKills, 25000, 100000, 240),
        new(10, "Boss Breaker", "Help defeat a summoned boss", AchievementCounter.BossKills, 1, 5000, 60),
        new(11, "Altar Veteran", "Help defeat 25 summoned bosses", AchievementCounter.BossKills, 25, 50000, 240),
        new(20, "Town Defender", "Help repel an invasion", AchievementCounter.InvasionVictories, 1, 2500, 60),
        new(21, "Shield of Britannia", "Help repel 20 invasions", AchievementCounter.InvasionVictories, 20, 40000, 240),
        new(30, "Headhunter", "Turn in a murderer's head to the guards", AchievementCounter.BountyHeads, 1, 2500, 0),
        new(31, "Bane of Murderers", "Turn in 50 murderers' heads", AchievementCounter.BountyHeads, 50, 50000, 240),
        new(40, "Gatherer", "Harvest 1,000 resources", AchievementCounter.ResourcesHarvested, 1000, 2500, 60),
        new(41, "Master Gatherer", "Harvest 50,000 resources", AchievementCounter.ResourcesHarvested, 50000, 50000, 240),
        new(50, "Beast Friend", "Raise a pet to level 10", AchievementCounter.HighestPetLevel, 10, 5000, 60),
        new(51, "Beast Master", "Raise a pet to level 30", AchievementCounter.HighestPetLevel, 30, 50000, 240),
        new(60, "Legendary Smith", "Craft a legendary item", AchievementCounter.LegendaryCrafts, 1, 10000, 120),
        new(61, "Living Legend", "Craft 25 legendary items", AchievementCounter.LegendaryCrafts, 25, 100000, 240),
        new(70, "Contractor", "Complete a monster contract", AchievementCounter.MonsterContracts, 1, 1000, 0),
        new(71, "Professional Hunter", "Complete 50 monster contracts", AchievementCounter.MonsterContracts, 50, 50000, 240)
    };

    private class Progress
    {
        public readonly Dictionary<AchievementCounter, int> Counters = new();
        public readonly HashSet<int> Unlocked = new();
    }

    private static readonly Dictionary<PlayerMobile, Progress> _progress = new();

    // Character travel (Custom/Travel/CharacterTravel.cs).
    internal static void RegisterTravelAchievements() => Server.Custom.Travel.CharacterTravel.Register("achievements", pm =>
    {
        if (!_progress.TryGetValue(pm, out var p))
        {
            return null;
        }

        var counters = new System.Text.Json.Nodes.JsonObject();
        foreach (var (k, v) in p.Counters)
        {
            counters[k.ToString()] = v;
        }

        var unlocked = new System.Text.Json.Nodes.JsonArray();
        foreach (var v in p.Unlocked)
        {
            unlocked.Add(v);
        }

        return new System.Text.Json.Nodes.JsonObject { ["counters"] = counters, ["unlocked"] = unlocked };
    }, (pm, n) =>
    {
        _progress.Remove(pm);
        if (n is not System.Text.Json.Nodes.JsonObject o)
        {
            return;
        }

        var p = new Progress();
        if (o["counters"] is System.Text.Json.Nodes.JsonObject counters)
        {
            foreach (var (k, v) in counters)
            {
                if (Enum.TryParse<AchievementCounter>(k, out var key) && v != null)
                {
                    p.Counters[key] = (int)v;
                }
            }
        }

        if (o["unlocked"] is System.Text.Json.Nodes.JsonArray un)
        {
            foreach (var v in un)
            {
                p.Unlocked.Add((int)v);
            }
        }

        _progress[pm] = p;
    });
    private static ShardAchievements _persistence;

    public ShardAchievements() : base("ShardAchievements", 10)
    {
    }

    public static void Configure() => _persistence = new ShardAchievements();

    public static void Initialize()
    {
        CommandSystem.Register("Achievements", AccessLevel.Player, e =>
        {
            if (e.Mobile is PlayerMobile pm)
            {
                pm.SendGump(new AchievementsGump(pm));
            }
        });
    }

    private static Progress Get(PlayerMobile pm)
    {
        if (!_progress.TryGetValue(pm, out var p))
        {
            _progress[pm] = p = new Progress();
        }

        return p;
    }

    public static int GetCount(PlayerMobile pm, AchievementCounter counter) =>
        _progress.TryGetValue(pm, out var p) ? p.Counters.GetValueOrDefault(counter) : 0;

    public static bool IsUnlocked(PlayerMobile pm, int id) =>
        _progress.TryGetValue(pm, out var p) && p.Unlocked.Contains(id);

    public static void Add(Mobile m, AchievementCounter counter, int amount = 1)
    {
        if (m is not PlayerMobile pm || amount <= 0)
        {
            return;
        }

        var p = Get(pm);
        p.Counters[counter] = p.Counters.GetValueOrDefault(counter) + amount;
        Check(pm, p, counter);
    }

    /// <summary>For "highest value" counters such as pet level.</summary>
    public static void SetMax(Mobile m, AchievementCounter counter, int value)
    {
        if (m is not PlayerMobile pm)
        {
            return;
        }

        var p = Get(pm);
        if (value > p.Counters.GetValueOrDefault(counter))
        {
            p.Counters[counter] = value;
            Check(pm, p, counter);
        }
    }

    public static void OnPetLevel(PlayerMobile owner, int level) => SetMax(owner, AchievementCounter.HighestPetLevel, level);

    private static void Check(PlayerMobile pm, Progress p, AchievementCounter counter)
    {
        var value = p.Counters.GetValueOrDefault(counter);
        foreach (var a in All)
        {
            if (a.Counter != counter || value < a.Goal || !p.Unlocked.Add(a.Id))
            {
                continue;
            }

            if (a.Gold > 0)
            {
                Banker.Deposit(pm, a.Gold);
            }

            if (a.BoostMinutes > 0)
            {
                pm.BankBox?.DropItem(BoostScroll.CreateRandom(a.BoostMinutes));
            }

            pm.PlaySound(0x5B6);
            pm.FixedParticles(0x373A, 10, 15, 5018, EffectLayer.Waist);
            pm.SendMessage(0x35, $"Achievement unlocked: {a.Name}! ({a.Description})");
            if (a.Gold > 0 || a.BoostMinutes > 0)
            {
                pm.SendMessage(0x35, "Your reward has been placed in your bank.");
            }
        }
    }

    [ModernUO.CodeGeneratedEvents.OnEvent(nameof(PlayerMobile.PlayerDeletedEvent))]
    public static void OnPlayerDeleted(Mobile m)
    {
        if (m is PlayerMobile pm)
        {
            _progress.Remove(pm);
        }
    }

    public override void Serialize(IGenericWriter writer)
    {
        writer.WriteEncodedInt(0); // version
        writer.WriteEncodedInt(_progress.Count);
        foreach (var (pm, p) in _progress)
        {
            writer.Write(pm);

            writer.WriteEncodedInt(p.Counters.Count);
            foreach (var (counter, value) in p.Counters)
            {
                writer.WriteEncodedInt((int)counter);
                writer.WriteEncodedInt(value);
            }

            writer.WriteEncodedInt(p.Unlocked.Count);
            foreach (var id in p.Unlocked)
            {
                writer.WriteEncodedInt(id);
            }
        }
    }

    public override void Deserialize(IGenericReader reader)
    {
        reader.ReadEncodedInt(); // version
        var count = reader.ReadEncodedInt();
        for (var i = 0; i < count; i++)
        {
            var pm = reader.ReadEntity<PlayerMobile>();
            var p = new Progress();

            var counters = reader.ReadEncodedInt();
            for (var j = 0; j < counters; j++)
            {
                var counter = (AchievementCounter)reader.ReadEncodedInt();
                p.Counters[counter] = reader.ReadEncodedInt();
            }

            var unlocked = reader.ReadEncodedInt();
            for (var j = 0; j < unlocked; j++)
            {
                p.Unlocked.Add(reader.ReadEncodedInt());
            }

            if (pm != null)
            {
                _progress[pm] = p;
            }
        }
    }
}

public class AchievementsGump : DynamicGump
{
    private const int PerPage = 8;
    private readonly PlayerMobile _player;

    public override bool Singleton => true;

    public AchievementsGump(PlayerMobile player) : base(100, 100) => _player = player;

    protected override void BuildLayout(ref DynamicGumpBuilder builder)
    {
        var all = ShardAchievements.All;
        var pages = (all.Length + PerPage - 1) / PerPage;
        var unlockedCount = 0;
        foreach (var a in all)
        {
            if (ShardAchievements.IsUnlocked(_player, a.Id))
            {
                unlockedCount++;
            }
        }

        builder.AddPage();
        builder.AddBackground(0, 0, 460, 420, 9270);
        builder.AddAlphaRegion(10, 10, 440, 400);
        builder.AddHtml(
            20,
            18,
            420,
            20,
            $"<BASEFONT COLOR=#FFD700><CENTER><BIG>Achievements ({unlockedCount}/{all.Length})</BIG></CENTER></BASEFONT>"
        );

        for (var page = 0; page < pages; page++)
        {
            builder.AddPage(page + 1);

            for (var i = 0; i < PerPage && page * PerPage + i < all.Length; i++)
            {
                var a = all[page * PerPage + i];
                var done = ShardAchievements.IsUnlocked(_player, a.Id);
                var have = Math.Min(ShardAchievements.GetCount(_player, a.Counter), a.Goal);
                var y = 50 + i * 42;
                var color = done ? "#66FF66" : "#CCCCCC";

                builder.AddHtml(25, y, 410, 20, $"<BASEFONT COLOR={color}>{(done ? "[Done] " : "")}<B>{a.Name}</B></BASEFONT>");
                builder.AddHtml(
                    25,
                    y + 18,
                    410,
                    20,
                    $"<BASEFONT COLOR=#AAAAAA>{a.Description} - {have:N0}/{a.Goal:N0}" +
                    (a.Gold > 0 ? $" - reward {a.Gold:N0} gold" : "") + "</BASEFONT>"
                );
            }

            if (page > 0)
            {
                builder.AddButton(25, 385, 4014, 4016, 0, GumpButtonType.Page, page);
            }

            if (page < pages - 1)
            {
                builder.AddButton(405, 385, 4005, 4007, 0, GumpButtonType.Page, page + 2);
            }
        }
    }

    public override void OnResponse(NetState state, in RelayInfo info)
    {
    }
}
