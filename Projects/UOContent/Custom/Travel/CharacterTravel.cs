using System;
using System.Buffers;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using ModernUO.CodeGeneratedEvents;
using Server.Items;
using Server.Mobiles;
using Server.Network;

namespace Server.Custom.Travel;

/// <summary>
/// Shard custom: characters travel between worlds (your own single-player world and friends' worlds), both ways.
///
/// A character has a travel id. Every world keeps sending the player's client an up-to-date copy of the character
/// (a "travel file": stats, skills, look, story/virtue/class progress, everything worn and carried, the cat/dog and
/// the hero). The client keeps the newest copy per character. When the player logs in anywhere, the world says which
/// travel id and date it has for that character (none for a new one); if the client holds a newer copy, or the
/// player chose a character to bring to a friend's world and is on a fresh character there, the client sends the
/// file and the world rebuilds the character from it. The bank box stays in each world.
///
/// Wire: server to client 0xBF sub 0x5EB4 (0 = hello: id, stamp, fresh; 1 = file chunk); client to server
/// 0xBF sub 0xEE (file chunk). Files are gzipped JSON, sent in chunks.
/// </summary>
public static class CharacterTravel
{
    public const ushort ToClient = 0x5EB4;
    public const int FromClient = 0xEE;
    private const int ChunkSize = 3500;
    private const int MaxFileBytes = 4 * 1024 * 1024;
    private const int FormatVersion = 1;
    private static readonly TimeSpan SendEvery = TimeSpan.FromMinutes(2);
    private static readonly TimeSpan FreshFor = TimeSpan.FromMinutes(30);

    public static readonly JsonSerializerOptions Json = new() { IncludeFields = true };

    // ------------------------------------------------------------------ per-system parts (story, virtues, ...)

    public record Part(string Key, Func<PlayerMobile, JsonNode> Export, Action<PlayerMobile, JsonNode> Import);

    private static readonly List<Part> _parts = new();

    public static void Register(string key, Func<PlayerMobile, JsonNode> export, Action<PlayerMobile, JsonNode> import) =>
        _parts.Add(new Part(key, export, import));

    /// <summary>Helpers for systems that keep a dictionary of plain state objects per player.</summary>
    public static JsonNode Out<TK, T>(Dictionary<TK, T> d, TK key) =>
        key != null && d.TryGetValue(key, out var v) ? JsonSerializer.SerializeToNode(v, Json) : null;

    public static void In<TK, T>(Dictionary<TK, T> d, TK key, JsonNode n)
    {
        if (n == null)
        {
            d.Remove(key);
        }
        else
        {
            d[key] = n.Deserialize<T>(Json);
        }
    }

    // ------------------------------------------------------------------ travel ids

    private sealed class Tag
    {
        public Guid Id;
        public long Stamp;
    }

    private static readonly Dictionary<PlayerMobile, Tag> _tags = new();
    private static readonly Dictionary<NetState, (int Count, MemoryStream Data)> _incoming = new();

    private class TravelPersistence : GenericPersistence
    {
        public TravelPersistence() : base("ShardCharacterTravel", 10)
        {
        }

        public override void Serialize(IGenericWriter writer)
        {
            writer.WriteEncodedInt(0);
            var live = new List<(PlayerMobile, Tag)>();
            foreach (var (pm, t) in _tags)
            {
                if (!pm.Deleted)
                {
                    live.Add((pm, t));
                }
            }

            writer.WriteEncodedInt(live.Count);
            foreach (var (pm, t) in live)
            {
                writer.Write(pm);
                writer.Write(t.Id.ToString("N"));
                writer.Write(t.Stamp);
            }
        }

        public override void Deserialize(IGenericReader reader)
        {
            reader.ReadEncodedInt();
            var count = reader.ReadEncodedInt();
            for (var i = 0; i < count; i++)
            {
                var pm = reader.ReadEntity<PlayerMobile>();
                var id = Guid.TryParse(reader.ReadString(), out var g) ? g : Guid.Empty;
                var stamp = reader.ReadLong();
                if (pm != null && id != Guid.Empty)
                {
                    _tags[pm] = new Tag { Id = id, Stamp = stamp };
                }
            }
        }
    }

    public static unsafe void Configure()
    {
        new TravelPersistence();
        RegisterParts();
        IncomingExtendedCommandPackets.RegisterExtended(FromClient, true, &OnChunk);
    }

    /// <summary>The systems whose progress travels with a character (also called by the tests).</summary>
    internal static void RegisterParts()
    {
        if (_parts.Count > 0)
        {
            return;
        }

        Prologue.StoryQuests.RegisterTravelStory();
        Prologue.StarterQuest.RegisterTravelPrologue();
        Talismans.ClassTrials.RegisterTravelTrials();
        ShardData.RegisterTravelFlags();
        Talismans.TalismanTrials.RegisterTravelTalismanKills();
        Misc.BodyBuild.RegisterTravelBuild();
        Prologue.VirtueErrands.RegisterTravelVirtues();
        Achievements.ShardAchievements.RegisterTravelAchievements();
    }

    public static void Initialize()
    {
        // Every couple of minutes, every player's client gets a fresh copy of their character.
        Timer.DelayCall(SendEvery, SendEvery, () =>
        {
            foreach (var ns in NetState.Instances)
            {
                if (ns.Mobile is PlayerMobile pm && pm.Map != null && pm.Map != Map.Internal)
                {
                    SafeSend(pm);
                }
            }
        });

        CommandSystem.Register("TravelSave", AccessLevel.Player, e =>
        {
            if (e.Mobile is PlayerMobile pm)
            {
                SafeSend(pm);
                pm.SendMessage(0x3F, "Your character's travel copy is up to date.");
            }
        });

        // Staff testing: [travelkit gives you a level 30 cat companion, a Mage hero and a few marked items, so a
        // trip between worlds has something of everything to carry.
        CommandSystem.Register("TravelKit", AccessLevel.GameMaster, e =>
        {
            if (e.Mobile is not PlayerMobile pm || pm.Backpack is not { } pack)
            {
                return;
            }

            if (Pets.Companions.OwnedBy(pm).Count == 0)
            {
                var cat = new Cat { Name = "Whiskers" };
                cat.MoveToWorld(pm.Location, pm.Map);
                cat.SetControlMaster(pm);
                cat.IsBonded = true;
                cat.ControlTarget = pm;
                cat.ControlOrder = OrderType.Follow;
                CommandSystem.Handle(pm, $"{CommandSystem.Prefix}SetCompLevel 30");
            }

            if (Pets.HeroCompanion.Of(pm) == null)
            {
                Pets.HeroCompanion.Grant(pm, Pets.HeroRole.Mage);
            }

            pack.DropItem(new Katana { Name = "Traveller's Blade", Hue = 0x48D, DamageLevel = WeaponDamageLevel.Vanq });
            var bag = new Bag { Name = "Travel Bag", Hue = 0x21 };
            bag.DropItem(new Gold(1234));
            bag.DropItem(new Bandage(17));
            pack.DropItem(bag);
            pm.SendMessage(0x3F, "Travel kit: a level 30 cat, a Mage hero, a blade and a bag.");
        });
    }

    [OnEvent(nameof(PlayerMobile.PlayerLoginEvent))]
    public static void OnLogin(PlayerMobile pm) =>
        Timer.DelayCall(TimeSpan.FromSeconds(3), () =>
        {
            if (pm.NetState == null)
            {
                return;
            }

            // Tell the client what this world has; it answers with a newer copy, if it holds one.
            var tag = _tags.GetValueOrDefault(pm);
            var fresh = tag == null && Core.Now - pm.Created < FreshFor;
            var w = new SpanWriter(stackalloc byte[1 + 2 + 2 + 1 + 16 + 8 + 1]);
            w.Write((byte)0xBF);
            w.Write((ushort)31);
            w.Write(ToClient);
            w.Write((byte)0); // hello
            w.Write((tag?.Id ?? Guid.Empty).ToByteArray());
            w.Write(tag?.Stamp ?? 0L);
            w.Write(fresh);
            pm.NetState.Send(w.Span);

            // ...and, unless it's a fresh character waiting for one, a copy of the character right away.
            if (!fresh)
            {
                Timer.DelayCall(TimeSpan.FromSeconds(20), () => SafeSend(pm));
            }
        });

    // ------------------------------------------------------------------ world -> client

    private static void SafeSend(PlayerMobile pm)
    {
        try
        {
            Send(pm);
        }
        catch (Exception e)
        {
            Console.WriteLine($"CharacterTravel: export of {pm?.Name} failed: {e}");
        }
    }

    public static void Send(PlayerMobile pm)
    {
        var ns = pm.NetState;
        if (ns == null || pm.Deleted || !pm.Alive)
        {
            return; // a ghost's copy would lose its gear
        }

        if (!_tags.TryGetValue(pm, out var tag))
        {
            _tags[pm] = tag = new Tag { Id = Guid.NewGuid() };
        }

        tag.Stamp = DateTime.UtcNow.Ticks;
        var bytes = Gzip(Encoding.UTF8.GetBytes(Export(pm, tag).ToJsonString()));
        var count = (bytes.Length + ChunkSize - 1) / ChunkSize;
        for (var i = 0; i < count; i++)
        {
            var len = Math.Min(ChunkSize, bytes.Length - i * ChunkSize);
            var size = 1 + 2 + 2 + 1 + 2 + 2 + len;
            var w = new SpanWriter(size);
            w.Write((byte)0xBF);
            w.Write((ushort)size);
            w.Write(ToClient);
            w.Write((byte)1); // file chunk
            w.Write((ushort)i);
            w.Write((ushort)count);
            w.Write(bytes.AsSpan(i * ChunkSize, len));
            ns.Send(w.Span);
            w.Dispose();
        }
    }

    // ------------------------------------------------------------------ client -> world

    private static void OnChunk(NetState state, SpanReader reader)
    {
        if (state.Mobile is not PlayerMobile pm)
        {
            return;
        }

        int index = reader.ReadUInt16();
        int count = reader.ReadUInt16();
        var data = reader.Buffer[reader.Position..];
        if (count == 0 || index >= count)
        {
            return;
        }

        if (index == 0 || !_incoming.TryGetValue(state, out var inc) || inc.Count != count)
        {
            inc = (count, new MemoryStream());
            _incoming[state] = inc;
        }

        inc.Data.Write(data);
        if (inc.Data.Length > MaxFileBytes)
        {
            _incoming.Remove(state);
            return;
        }

        if (index != count - 1)
        {
            return;
        }

        _incoming.Remove(state);
        try
        {
            var json = JsonNode.Parse(Encoding.UTF8.GetString(Gunzip(inc.Data.ToArray())))?.AsObject();
            if (json != null)
            {
                Arrive(pm, json);
            }
        }
        catch (Exception e)
        {
            Console.WriteLine($"CharacterTravel: import for {pm.Name} failed: {e}");
            pm.SendMessage(0x22, "Your character couldn't be brought over (the travel copy didn't load).");
        }
    }

    private static void Arrive(PlayerMobile pm, JsonObject json)
    {
        if (!Guid.TryParse((string)json["id"], out var id) || id == Guid.Empty)
        {
            return;
        }

        var stamp = (long?)json["stamp"] ?? 0;
        if (_tags.TryGetValue(pm, out var tag))
        {
            // The same character, newer than what this world has: bring its progress home.
            if (tag.Id != id || stamp <= tag.Stamp)
            {
                return;
            }
        }
        else if (Core.Now - pm.Created >= FreshFor)
        {
            return; // only a brand-new character can become a traveller
        }

        foreach (var (other, t) in _tags)
        {
            if (t.Id == id && other != pm && !other.Deleted && other.NetState != null)
            {
                pm.SendMessage(0x22, "That character is already playing here.");
                return;
            }
        }

        Import(pm, json);
        _tags[pm] = new Tag { Id = id, Stamp = stamp };
        pm.SendMessage(0x3F, tag == null
            ? $"{pm.Name} arrives from another world, with their skills, gear, story and companions."
            : $"{pm.Name}'s adventures in another world come home with them.");
        pm.FixedParticles(0x376A, 9, 32, 5030, EffectLayer.Waist);
        pm.PlaySound(0x1F2);
        Timer.DelayCall(TimeSpan.FromSeconds(5), () => SafeSend(pm));
    }

    // For tests: a travel copy of the character, and rebuilding a character from one.
    internal static JsonObject ExportForTest(PlayerMobile pm) => Export(pm, new Tag { Id = Guid.NewGuid(), Stamp = 1 });

    internal static void ImportForTest(PlayerMobile pm, JsonObject o) => Import(pm, o);

    // ------------------------------------------------------------------ export

    private static JsonObject Export(PlayerMobile pm, Tag tag)
    {
        var o = new JsonObject
        {
            ["format"] = FormatVersion,
            ["id"] = tag.Id.ToString("N"),
            ["stamp"] = tag.Stamp,
            ["name"] = pm.Name,
            ["female"] = pm.Female,
            ["body"] = (int)pm.Body,
            ["hue"] = pm.Hue,
            ["hair"] = new JsonArray(pm.HairItemID, pm.HairHue),
            ["beard"] = new JsonArray(pm.FacialHairItemID, pm.FacialHairHue),
            ["title"] = pm.Title,
            ["fame"] = pm.Fame,
            ["karma"] = pm.Karma,
            ["stats"] = new JsonArray(pm.RawStr, pm.RawDex, pm.RawInt),
            ["statLocks"] = new JsonArray((int)pm.StrLock, (int)pm.DexLock, (int)pm.IntLock),
            ["hits"] = pm.Hits
        };

        var skills = new JsonArray();
        foreach (var s in pm.Skills)
        {
            if (s.BaseFixedPoint != 0 || s.CapFixedPoint != 1000 || s.Lock != SkillLock.Up)
            {
                skills.Add(new JsonArray(s.SkillName.ToString(), s.BaseFixedPoint, s.CapFixedPoint, (int)s.Lock));
            }
        }

        o["skills"] = skills;

        var parts = new JsonObject();
        foreach (var part in _parts)
        {
            try
            {
                parts[part.Key] = part.Export(pm);
            }
            catch (Exception e)
            {
                Console.WriteLine($"CharacterTravel: part {part.Key}: {e.Message}");
            }
        }

        o["parts"] = parts;

        var worn = new JsonArray();
        foreach (var item in pm.Items)
        {
            if (item.Layer is not (Layer.Bank or Layer.Mount or Layer.Hair or Layer.FacialHair) && !item.Deleted)
            {
                worn.Add(ItemOut(item));
            }
        }

        o["items"] = worn;

        var pets = new JsonArray();
        foreach (var pet in Pets.Companions.OwnedBy(pm))
        {
            if (!pet.IsStabled)
            {
                pets.Add(Pets.Companions.TravelOut(pet));
            }
        }

        o["pets"] = pets;
        o["hero"] = Pets.HeroCompanion.Of(pm)?.TravelOut();
        return o;
    }

    private static readonly HashSet<string> SkipProps = new()
    {
        "Name", "Hue", "ItemID", "Amount", "Layer", "Location", "X", "Y", "Z", "Map", "Parent", "Serial", "LootType",
        "RootParent", "Visible", "Movable", "Weight", "TotalItems", "TotalWeight", "TotalGold", "Direction",
        "IsLockedDown", "IsSecure", "Light", "Stackable"
    };

    private static readonly Dictionary<Type, List<PropertyInfo>> _propCache = new();

    private static List<PropertyInfo> Props(Type t)
    {
        if (_propCache.TryGetValue(t, out var list))
        {
            return list;
        }

        list = new List<PropertyInfo>();
        foreach (var p in t.GetProperties(BindingFlags.Instance | BindingFlags.Public))
        {
            if (!p.CanRead || !p.CanWrite || SkipProps.Contains(p.Name) || p.GetIndexParameters().Length > 0 ||
                p.GetCustomAttribute<CommandPropertyAttribute>() is not { } attr || attr.WriteLevel > AccessLevel.Administrator)
            {
                continue;
            }

            var pt = p.PropertyType;
            if (pt.IsEnum || pt == typeof(int) || pt == typeof(bool) || pt == typeof(string) || pt == typeof(double) ||
                pt == typeof(short) || pt == typeof(byte) || pt == typeof(long) || pt == typeof(uint) || pt == typeof(ushort) ||
                pt == typeof(TimeSpan))
            {
                list.Add(p);
            }
        }

        _propCache[t] = list;
        return list;
    }

    public static JsonObject ItemOut(Item item)
    {
        var o = new JsonObject
        {
            ["t"] = item.GetType().FullName,
            ["id"] = item.ItemID,
            ["hue"] = item.Hue,
            ["amt"] = item.Amount,
            ["name"] = item.Name,
            ["layer"] = (int)item.Layer,
            ["x"] = item.X,
            ["y"] = item.Y,
            ["loot"] = (int)item.LootType
        };

        var props = new JsonObject();
        foreach (var p in Props(item.GetType()))
        {
            try
            {
                var v = p.GetValue(item);
                props[p.Name] = v switch
                {
                    null => null,
                    Enum e => e.ToString(),
                    TimeSpan ts => ts.Ticks,
                    _ => JsonValue.Create(v)
                };
            }
            catch
            {
                // a property that can't be read on this item: skip it
            }
        }

        o["props"] = props;

        if (item is Container c && item is not BankBox)
        {
            var inner = new JsonArray();
            foreach (var child in c.Items)
            {
                if (!child.Deleted)
                {
                    inner.Add(ItemOut(child));
                }
            }

            o["items"] = inner;
        }

        return o;
    }

    // ------------------------------------------------------------------ import

    private static void Import(PlayerMobile pm, JsonObject o)
    {
        // Out with what this world had (the bank stays).
        var old = new List<Item>();
        foreach (var item in pm.Items)
        {
            if (item.Layer is not (Layer.Bank or Layer.Mount or Layer.Hair or Layer.FacialHair))
            {
                old.Add(item);
            }
        }

        foreach (var item in old)
        {
            item.Delete();
        }

        foreach (var pet in Pets.Companions.OwnedBy(pm))
        {
            if (!pet.IsStabled)
            {
                pet.Delete();
            }
        }

        Pets.HeroCompanion.Of(pm)?.Delete();

        // Look, stats, skills.
        // A travel copy comes from the player's computer, so everything in it is held to what a player could have.
        pm.Name = (string)o["name"] ?? pm.Name;
        pm.Female = (bool?)o["female"] ?? pm.Female;
        if ((int?)o["body"] is { } body && IsPlayerBody(body))
        {
            pm.Body = body;
        }

        pm.Hue = (int?)o["hue"] ?? pm.Hue;
        if (o["hair"] is JsonArray hair)
        {
            pm.HairItemID = (int)hair[0];
            pm.HairHue = (int)hair[1];
        }

        if (o["beard"] is JsonArray beard)
        {
            pm.FacialHairItemID = (int)beard[0];
            pm.FacialHairHue = (int)beard[1];
        }

        pm.Title = (string)o["title"];
        pm.Fame = Math.Clamp((int?)o["fame"] ?? pm.Fame, 0, 32000);
        pm.Karma = Math.Clamp((int?)o["karma"] ?? pm.Karma, -32000, 32000);
        if (o["stats"] is JsonArray st)
        {
            pm.RawStr = Math.Clamp((int)st[0], 1, MaxStat);
            pm.RawDex = Math.Clamp((int)st[1], 1, MaxStat);
            pm.RawInt = Math.Clamp((int)st[2], 1, MaxStat);
        }

        if (o["statLocks"] is JsonArray sl)
        {
            pm.StrLock = (StatLockType)(int)sl[0];
            pm.DexLock = (StatLockType)(int)sl[1];
            pm.IntLock = (StatLockType)(int)sl[2];
        }

        foreach (var s in pm.Skills)
        {
            s.BaseFixedPoint = 0;
            s.SetLockNoRelay(SkillLock.Up);
        }

        if (o["skills"] is JsonArray skills)
        {
            foreach (var n in skills)
            {
                if (n is JsonArray a && Enum.TryParse<SkillName>((string)a[0], out var name))
                {
                    var s = pm.Skills[name];
                    s.CapFixedPoint = Math.Clamp((int)a[2], 0, MaxSkillCap);
                    s.BaseFixedPoint = Math.Clamp((int)a[1], 0, s.CapFixedPoint);
                    s.SetLockNoRelay((SkillLock)Math.Clamp((int)a[3], 0, 2));
                }
            }
        }

        // Story, virtues, class, achievements...
        if (o["parts"] is JsonObject parts)
        {
            foreach (var part in _parts)
            {
                try
                {
                    part.Import(pm, parts[part.Key]);
                }
                catch (Exception e)
                {
                    Console.WriteLine($"CharacterTravel: part {part.Key}: {e.Message}");
                }
            }
        }

        // Gear and backpack (and the hero's gear, below): at most MaxItems items in all.
        _itemBudget = MaxItems;
        if (o["items"] is JsonArray items)
        {
            foreach (var n in items)
            {
                if (n is JsonObject io && ItemIn(io) is { } item)
                {
                    if (item.Layer == Layer.Backpack && pm.Backpack is { } existing && existing != item)
                    {
                        existing.Delete();
                    }

                    pm.AddItem(item);
                }
            }
        }

        if (pm.Backpack == null)
        {
            pm.AddItem(new Backpack { Movable = false });
        }

        pm.Hits = Math.Clamp((int?)o["hits"] ?? pm.HitsMax, 1, pm.HitsMax);
        pm.Stam = pm.StamMax;
        pm.Mana = pm.ManaMax;

        // Companions, beside you (a cat and a dog at most).
        if (o["pets"] is JsonArray pets)
        {
            var brought = 0;
            foreach (var n in pets)
            {
                if (n is JsonObject po && brought++ < MaxCompanions)
                {
                    Pets.Companions.TravelIn(pm, po);
                }
            }
        }

        if (o["hero"] is JsonObject ho)
        {
            Pets.HeroCompanion.TravelIn(pm, ho);
        }

        _itemBudget = int.MaxValue;
        pm.SendEverything();
    }

    // What a travel copy may bring (it comes from the player's computer).
    private const int MaxStat = 150;
    private const int MaxSkillCap = 1250; // 125.0: the highest power scroll
    private const int MaxItems = 1500;
    private const int MaxCompanions = 2;
    private static int _itemBudget = int.MaxValue;

    private static bool IsPlayerBody(int body) =>
        body is 400 or 401 or 605 or 606 or 666 or 667 || body is >= 1000 and < 1300; // humans, elves, gargoyles, shard bodies

    /// <summary>Things no player carries: houses and boats, spawners, teleporters, gates, doors, staff gear.</summary>
    private static bool MayCarry(Type type) =>
        !typeof(BaseMulti).IsAssignableFrom(type) && !typeof(BaseDoor).IsAssignableFrom(type) &&
        !typeof(Teleporter).IsAssignableFrom(type) && !typeof(Moongate).IsAssignableFrom(type) &&
        !typeof(ISpawner).IsAssignableFrom(type) && type != typeof(StaffRobe) &&
        type.Namespace?.Contains(".Staff", StringComparison.Ordinal) != true; // (quarter staves and such are fine)

    public static Item ItemIn(JsonObject o)
    {
        var type = AssemblyHandler.FindTypeByFullName((string)o["t"]);
        if (type == null || !typeof(Item).IsAssignableFrom(type) || !MayCarry(type) || _itemBudget <= 0 ||
            Create(type) is not Item item)
        {
            return null;
        }

        _itemBudget--;

        try
        {
            item.ItemID = (int)o["id"];
            item.Hue = (int)o["hue"];
            var amount = (int?)o["amt"] ?? 1;
            if (amount > 1 || item.Stackable)
            {
                item.Amount = Math.Max(1, amount);
            }

            if (o["props"] is JsonObject props)
            {
                foreach (var p in Props(type))
                {
                    if (!props.TryGetPropertyValue(p.Name, out var v) || v == null)
                    {
                        continue;
                    }

                    try
                    {
                        var pt = p.PropertyType;
                        object value = pt.IsEnum ? Enum.Parse(pt, (string)v) :
                            pt == typeof(TimeSpan) ? TimeSpan.FromTicks((long)v) :
                            v.Deserialize(pt);
                        p.SetValue(item, value);
                    }
                    catch
                    {
                        // a property this version doesn't take: skip it
                    }
                }
            }

            // After the properties: setting a material (Resource) recolours the item, so the colour and name the
            // item actually had go on last.
            item.Hue = (int)o["hue"];
            item.Name = (string)o["name"];
            item.LootType = (LootType)((int?)o["loot"] ?? 0);

            if (o["items"] is JsonArray inner && item is Container c)
            {
                foreach (var old in new List<Item>(c.Items))
                {
                    old.Delete(); // whatever the constructor put in (e.g. a bag's starting contents)
                }

                foreach (var n in inner)
                {
                    if (n is JsonObject co && ItemIn(co) is { } child)
                    {
                        c.AddItem(child);
                        child.Location = new Point3D((int?)co["x"] ?? 0, (int?)co["y"] ?? 0, 0);
                    }
                }
            }

            item.Layer = (Layer)((int?)o["layer"] ?? (int)item.Layer);
            return item;
        }
        catch (Exception e)
        {
            Console.WriteLine($"CharacterTravel: item {type.Name}: {e.Message}");
            item.Delete();
            return null;
        }
    }

    /// <summary>A new item or creature of the type: a constructor with no arguments, or only optional ones.</summary>
    public static object Create(Type type)
    {
        foreach (var ctor in type.GetConstructors())
        {
            var ps = ctor.GetParameters();
            if (ps.Length == 1 && ps[0].ParameterType == typeof(Serial))
            {
                continue;
            }

            if (Array.TrueForAll(ps, p => p.IsOptional))
            {
                var args = new object[ps.Length];
                for (var i = 0; i < ps.Length; i++)
                {
                    args[i] = ps[i].DefaultValue is DBNull ? null : ps[i].DefaultValue;
                }

                try
                {
                    return ctor.Invoke(args);
                }
                catch
                {
                    // try the next one
                }
            }
        }

        return null;
    }

    // ------------------------------------------------------------------ gzip

    private static byte[] Gzip(byte[] data)
    {
        using var ms = new MemoryStream();
        using (var gz = new GZipStream(ms, CompressionLevel.Optimal))
        {
            gz.Write(data);
        }

        return ms.ToArray();
    }

    private static byte[] Gunzip(byte[] data)
    {
        using var gz = new GZipStream(new MemoryStream(data), CompressionMode.Decompress);
        using var ms = new MemoryStream();
        gz.CopyTo(ms);
        if (ms.Length > MaxFileBytes * 8L)
        {
            throw new InvalidDataException("too big");
        }

        return ms.ToArray();
    }
}
