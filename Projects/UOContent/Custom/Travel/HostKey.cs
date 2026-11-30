using System;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using Server.Logging;
using Server.Network;

namespace Server.Custom.Travel;

/// <summary>
/// Shard custom: a hosted world only lets in people who have the host's join code.
///
/// When you host a game for friends, the launcher gives the world a secret key (shard.host.joinKey, kept in
/// host-key.txt) and puts it in the join code (81.2.69.160:2595#K7M2QX4P). A friend's launcher logs in with
/// "key|their own secret" as the password. Here the key is checked and taken off before the normal account check,
/// so a friend's account keeps working if the host ever makes a new key. Logins from the host's own computer
/// never need it; without a key set (a world just for you), nothing changes.
/// </summary>
public static class HostKey
{
    private static readonly ILogger logger = LogFactory.GetLogger(typeof(HostKey));
    private static byte[] _key = [];

    public static void Configure()
    {
        var key = ServerConfiguration.GetOrUpdateSetting("shard.host.joinKey", "").Trim().ToUpperInvariant();
        _key = Encoding.ASCII.GetBytes(key);
    }

    public static void Initialize()
    {
        if (_key.Length > 0)
        {
            logger.Information("Shard: hosted world, friends need the join code to log in.");
        }
    }

    /// <summary>
    /// False when the connection must be turned away. On success the key part is removed from the password.
    /// </summary>
    public static bool Admit(NetState state, ref string password)
    {
        if (_key.Length == 0 || IsLocal(state.Address))
        {
            return true;
        }

        var bar = password.IndexOf('|');
        var given = Encoding.ASCII.GetBytes(bar < 0 ? "" : password[..bar].Trim().ToUpperInvariant());
        if (!CryptographicOperations.FixedTimeEquals(given, _key))
        {
            state.LogInfo("Login without the host's join key");
            return false;
        }

        password = password[(bar + 1)..];
        return true;
    }

    private static bool IsLocal(IPAddress address)
    {
        if (address == null)
        {
            return false;
        }

        if (address.IsIPv4MappedToIPv6)
        {
            address = address.MapToIPv4();
        }

        // Exactly the host's own computer (the game connects to 127.0.0.1). Other 127.x addresses count as outside,
        // which lets tools/traveltest try the key from 127.0.0.2.
        return address.Equals(IPAddress.Loopback) || address.Equals(IPAddress.IPv6Loopback);
    }
}
