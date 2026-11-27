using System;
using System.Collections.Generic;
using ModernUO.CodeGeneratedEvents;
using Server.Mobiles;

namespace Server.Custom.Murder;

/// <summary>
/// Shard custom: timed stat and skill loss for murderers.
/// Each long-term murder count adds a fixed amount of penalty time, up to a cap.
/// While penalised, stats and skills are reduced by a percentage. The loss is
/// temporary (removed when the timer runs out), unlike the classic permanent
/// resurrection stat loss, which this system replaces when enabled.
/// </summary>
public class MurderPenalty : GenericPersistence
{
    private const string ModName = "ShardMurderPenalty";

    private static readonly Dictionary<PlayerMobile, DateTime> _penalties = new();

    public static bool Enabled { get; private set; }
    public static TimeSpan PerMurder { get; private set; }
    public static TimeSpan MaxDuration { get; private set; }
    public static int LossPercent { get; private set; }

    private static MurderPenalty _persistence;

    public MurderPenalty() : base("ShardMurderPenalty", 10)
    {
    }

    public static void Configure()
    {
        Enabled = ServerConfiguration.GetOrUpdateSetting("shard.murderPenalty.enabled", true);
        PerMurder = ServerConfiguration.GetOrUpdateSetting("shard.murderPenalty.perMurder", TimeSpan.FromMinutes(30));
        MaxDuration = ServerConfiguration.GetOrUpdateSetting("shard.murderPenalty.maxDuration", TimeSpan.FromHours(48));
        LossPercent = Math.Clamp(ServerConfiguration.GetOrUpdateSetting("shard.murderPenalty.lossPercent", 20), 0, 90);

        _persistence = new MurderPenalty();
    }

    public static void Initialize()
    {
        CommandSystem.Register("StatLoss", AccessLevel.Player, OnStatLossCommand);

        // Expire penalties for online players once a minute.
        Timer.StartTimer(TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(1), CheckExpired);
    }

    public static bool IsPenalized(PlayerMobile pm) =>
        pm != null && _penalties.TryGetValue(pm, out var expiry) && expiry > Core.Now;

    public static TimeSpan GetRemaining(PlayerMobile pm) =>
        pm != null && _penalties.TryGetValue(pm, out var expiry) && expiry > Core.Now ? expiry - Core.Now : TimeSpan.Zero;

    /// <summary>Starts (or extends) the penalty based on the player's current murder count.</summary>
    public static void Apply(PlayerMobile pm)
    {
        if (!Enabled || pm == null || pm.Deleted)
        {
            return;
        }

        var duration = TimeSpan.FromTicks(Math.Min(PerMurder.Ticks * Math.Max(pm.Kills, 1), MaxDuration.Ticks));
        var expiry = Core.Now + duration;

        if (_penalties.TryGetValue(pm, out var existing) && existing > expiry)
        {
            expiry = existing;
        }

        _penalties[pm] = expiry;
        ApplyMods(pm);

        pm.SendMessage(
            0x22,
            $"You suffer the penalty for your crimes: your skills and stats are reduced by {LossPercent}% for {FormatTime(expiry - Core.Now)}."
        );
    }

    public static void Clear(PlayerMobile pm)
    {
        if (pm == null)
        {
            return;
        }

        _penalties.Remove(pm);
        RemoveMods(pm);
    }

    private static void ApplyMods(PlayerMobile pm)
    {
        RemoveMods(pm);

        if (LossPercent <= 0)
        {
            return;
        }

        var factor = LossPercent / 100.0;

        pm.AddStatMod(new StatMod(StatType.Str, $"{ModName}Str", -(int)(pm.RawStr * factor), TimeSpan.Zero));
        pm.AddStatMod(new StatMod(StatType.Dex, $"{ModName}Dex", -(int)(pm.RawDex * factor), TimeSpan.Zero));
        pm.AddStatMod(new StatMod(StatType.Int, $"{ModName}Int", -(int)(pm.RawInt * factor), TimeSpan.Zero));

        for (var i = 0; i < pm.Skills.Length; i++)
        {
            var skill = pm.Skills[i];
            if (skill.Base > 0)
            {
                pm.AddSkillMod(new DefaultSkillMod(skill.SkillName, ModName, true, -Math.Round(skill.Base * factor, 1)));
            }
        }
    }

    private static void RemoveMods(PlayerMobile pm)
    {
        pm.RemoveStatMod($"{ModName}Str");
        pm.RemoveStatMod($"{ModName}Dex");
        pm.RemoveStatMod($"{ModName}Int");
        pm.RemoveSkillMod(ModName);
    }

    [OnEvent(nameof(PlayerMobile.PlayerLoginEvent))]
    public static void OnLogin(PlayerMobile pm)
    {
        if (!_penalties.TryGetValue(pm, out var expiry))
        {
            return;
        }

        if (expiry <= Core.Now || !Enabled)
        {
            Clear(pm);
            return;
        }

        ApplyMods(pm);
        pm.SendMessage(0x22, $"Your murder penalty has {FormatTime(expiry - Core.Now)} remaining.");
    }

    [OnEvent(nameof(PlayerMobile.PlayerDeletedEvent))]
    public static void OnPlayerDeleted(Mobile m)
    {
        if (m is PlayerMobile pm)
        {
            _penalties.Remove(pm);
        }
    }

    private static void CheckExpired()
    {
        if (_penalties.Count == 0)
        {
            return;
        }

        List<PlayerMobile> expired = null;
        foreach (var (pm, expiry) in _penalties)
        {
            if (expiry <= Core.Now)
            {
                (expired ??= new List<PlayerMobile>()).Add(pm);
            }
        }

        if (expired == null)
        {
            return;
        }

        foreach (var pm in expired)
        {
            Clear(pm);
            if (pm.NetState != null)
            {
                pm.SendMessage(0x3F, "Your murder penalty has ended. Your skills and stats are restored.");
            }
        }
    }

    private static void OnStatLossCommand(CommandEventArgs e)
    {
        if (e.Mobile is not PlayerMobile pm)
        {
            return;
        }

        var remaining = GetRemaining(pm);
        pm.SendMessage(
            remaining > TimeSpan.Zero
                ? $"Your murder penalty has {FormatTime(remaining)} remaining."
                : "You are not suffering a murder penalty."
        );
    }

    public static string FormatTime(TimeSpan t) =>
        t.TotalHours >= 1 ? $"{(int)t.TotalHours}h {t.Minutes}m" : $"{Math.Max(1, (int)Math.Ceiling(t.TotalMinutes))}m";

    public override void Serialize(IGenericWriter writer)
    {
        writer.WriteEncodedInt(0); // version
        writer.WriteEncodedInt(_penalties.Count);
        foreach (var (pm, expiry) in _penalties)
        {
            writer.Write(pm);
            writer.Write(expiry);
        }
    }

    public override void Deserialize(IGenericReader reader)
    {
        reader.ReadEncodedInt(); // version
        var count = reader.ReadEncodedInt();
        for (var i = 0; i < count; i++)
        {
            var pm = reader.ReadEntity<PlayerMobile>();
            var expiry = reader.ReadDateTime();
            if (pm != null)
            {
                _penalties[pm] = expiry;
            }
        }
    }
}
