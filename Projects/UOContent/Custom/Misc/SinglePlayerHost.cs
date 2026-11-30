using System;
using System.Collections.Generic;
using System.IO;
using Server.Accounting;
using Server.Logging;
using Server.Mobiles;
using Server.Network;

namespace Server.Custom.Misc;

/// <summary>
/// Shard custom: running the server for one player, started and stopped by the game's launcher.
///
/// - shard.singlePlayer.autoShutdownMinutes (0 = off): once nobody is connected for this long, the world is
///   saved and the server exits. Closing the game is enough to shut everything down cleanly.
/// - Template mode (a file named make-template-world next to the server, or the environment variable
///   SHARD_MAKE_TEMPLATE=1): at startup every account is deleted with its characters, houses and pets,
///   the world is saved and the server exits. Run it on a COPY of a world to make the starting world that
///   ships with the game (all spawns, decorations, dungeons and NPCs, no players).
/// </summary>
public static class SinglePlayerHost
{
    private static readonly ILogger logger = LogFactory.GetLogger(typeof(SinglePlayerHost));

    private static int _shutdownMinutes;
    private static DateTime _emptySince = DateTime.MaxValue;
    private static bool _stopping;

    public static void Configure()
    {
        _shutdownMinutes = ServerConfiguration.GetOrUpdateSetting("shard.singlePlayer.autoShutdownMinutes", 0);
    }

    public static void Initialize()
    {
        EventSink.ServerStarted += () =>
        {
            if (TemplateMode)
            {
                MakeTemplate();
                return;
            }

            if (_shutdownMinutes > 0)
            {
                logger.Information("Shard: single-player host, shuts down {Minutes} min after the last player leaves.", _shutdownMinutes);
                _emptySince = DateTime.UtcNow;
                Timer.DelayCall(TimeSpan.FromSeconds(15), TimeSpan.FromSeconds(15), CheckEmpty);
            }
        };
    }

    private static bool TemplateMode =>
        Environment.GetEnvironmentVariable("SHARD_MAKE_TEMPLATE") == "1" ||
        File.Exists(Path.Combine(Core.BaseDirectory, "make-template-world"));

    private static void CheckEmpty()
    {
        if (_stopping)
        {
            return;
        }

        var anyone = false;
        foreach (var ns in NetState.Instances)
        {
            if (ns.Mobile != null)
            {
                anyone = true;
                break;
            }
        }

        if (anyone)
        {
            _emptySince = DateTime.MaxValue;
            return;
        }

        if (_emptySince == DateTime.MaxValue)
        {
            _emptySince = DateTime.UtcNow;
            return;
        }

        if (DateTime.UtcNow - _emptySince >= TimeSpan.FromMinutes(_shutdownMinutes))
        {
            _stopping = true;
            logger.Information("Shard: nobody is playing; saving and shutting down.");
            World.Save();
            Timer.DelayCall(TimeSpan.FromSeconds(5), () => Core.Kill(false));
        }
    }

    private static void MakeTemplate()
    {
        var accounts = new List<IAccount>(Accounts.GetAccounts());
        var players = 0;
        foreach (var a in accounts)
        {
            for (var i = 0; i < a.Length; i++)
            {
                if (a[i] != null)
                {
                    players++;
                }
            }
        }

        // Pets and summons left behind by deleted players.
        var orphans = new List<Mobile>();
        foreach (var m in World.Mobiles.Values)
        {
            // Heroes wait at Kaelin's (not "controlled") while their player is away, and stabled pets sit in the
            // stables: both still belong to someone, so they go too.
            if (m is Pets.HeroCompanion ||
                m is BaseCreature bc && (bc.ControlMaster is PlayerMobile || bc.SummonMaster is PlayerMobile || bc.IsStabled ||
                                         bc.Controlled || bc.IsBonded))
            {
                orphans.Add(m);
            }
        }

        foreach (var a in accounts)
        {
            a.Delete();
        }

        foreach (var m in orphans)
        {
            if (!m.Deleted)
            {
                m.Delete();
            }
        }

        // Any player character not tied to an account.
        foreach (var m in new List<Mobile>(World.Mobiles.Values))
        {
            if (m is PlayerMobile && !m.Deleted)
            {
                m.Delete();
            }
        }

        logger.Information(
            "Shard: template world made: removed {Accounts} accounts, {Players} characters and {Pets} pets. Saving and exiting.",
            accounts.Count, players, orphans.Count);

        var marker = Path.Combine(Core.BaseDirectory, "make-template-world");
        if (File.Exists(marker))
        {
            File.Delete(marker);
        }

        World.Save();
        Timer.DelayCall(TimeSpan.FromSeconds(5), () => Core.Kill(false));
    }
}
