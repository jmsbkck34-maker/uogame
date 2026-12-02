using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Server.Mobiles;

namespace Server.Custom.Staff;

/// <summary>
/// Shard custom: gold for a character without a staff member logged in. List grants in
/// Configuration/shard-grants.json as [{ "character": "Leovarde", "gold": 100000, "note": "...", "done": false }];
/// when the server starts, each pending grant goes into that character's bank box (matched by name, ignoring case),
/// is marked done with the date, and is written to the log. A name that isn't found stays pending for next time.
/// </summary>
public static class PendingGrants
{
    private static string FilePath => Path.Combine(Core.BaseDirectory, "Configuration", "shard-grants.json");

    public class Grant
    {
        public string Character { get; set; }
        public int Gold { get; set; }
        public string Note { get; set; }
        public bool Done { get; set; }
        public string GivenAt { get; set; }
    }

    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        WriteIndented = true
    };

    public static void Initialize() => EventSink.ServerStarted += Apply;

    private static void Apply()
    {
        if (!File.Exists(FilePath))
        {
            return;
        }

        var log = Server.Logging.LogFactory.GetLogger(typeof(PendingGrants));
        List<Grant> grants;
        try
        {
            grants = JsonSerializer.Deserialize<List<Grant>>(File.ReadAllText(FilePath), Options) ?? new List<Grant>();
        }
        catch (Exception e)
        {
            log.Warning("Shard grants: {File} not read: {Error}", FilePath, e.Message);
            return;
        }

        var changed = false;
        foreach (var g in grants)
        {
            if (g.Done || g.Gold <= 0 || string.IsNullOrWhiteSpace(g.Character))
            {
                continue;
            }

            PlayerMobile who = null;
            foreach (var m in World.Mobiles.Values)
            {
                if (m is PlayerMobile pm && !pm.Deleted && string.Equals(pm.Name, g.Character.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    who = pm;
                    break;
                }
            }

            if (who == null)
            {
                log.Warning("Shard grants: no character named {Name}; {Gold} gold stays pending", g.Character, g.Gold);
                continue;
            }

            if (!Banker.Deposit(who, g.Gold, false)) // gold coins, not a bank check
            {
                log.Warning("Shard grants: {Gold} gold didn't fit in {Name}'s bank box; stays pending", g.Gold, who.Name);
                continue;
            }

            g.Done = true;
            g.GivenAt = Core.Now.ToString("yyyy-MM-dd HH:mm");
            changed = true;
            log.Information("Shard grants: {Gold} gold into {Name}'s bank box ({Note})", g.Gold, who.Name, g.Note ?? "");
        }

        if (changed)
        {
            File.WriteAllText(FilePath, JsonSerializer.Serialize(grants, Options));
        }
    }
}
