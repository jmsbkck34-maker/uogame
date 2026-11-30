using System;
using System.Linq;
using System.Text.Json.Nodes;
using Server;
using Server.Custom;
using Server.Custom.Travel;
using Server.Items;
using Server.Mobiles;
using Server.Tests;
using Xunit;

namespace UOContent.Tests.Custom;

/// <summary>A character exported to a travel copy and rebuilt from it comes back the same.</summary>
[Collection("Sequential UOContent Tests")]
public class CharacterTravelTests : IDisposable
{
    private readonly MobileTestHarness _harness = new();

    public void Dispose() => _harness.Dispose();

    private PlayerMobile NewPlayer()
    {
        var pm = _harness.NewPlayer();
        if (pm.Backpack == null)
        {
            pm.AddItem(new Backpack());
        }

        pm.MoveToWorld(new Point3D(1500, 1600, 0), Map.Felucca);
        return pm;
    }

    private static JsonObject Wire(JsonObject o) => JsonNode.Parse(o.ToJsonString())!.AsObject();

    [Fact]
    public void RoundTripKeepsStatsSkillsGearAndPack()
    {
        var home = NewPlayer();
        home.Name = "Traveller";
        home.RawStr = 90;
        home.RawDex = 45;
        home.RawInt = 30;
        home.Skills[SkillName.Swords].BaseFixedPoint = 955;
        home.Skills[SkillName.Magery].BaseFixedPoint = 454;
        home.Skills[SkillName.Magery].SetLockNoRelay(SkillLock.Down);

        var sword = new Longsword { Hue = 0x481, Quality = WeaponQuality.Exceptional };
        home.EquipItem(sword);

        var bag = new Bag();
        home.Backpack.DropItem(bag);
        bag.DropItem(new Gold(500));
        bag.DropItem(new BlackPearl(20));
        home.Backpack.DropItem(new Bandage(37));

        ShardData.SetFlag(home, "class:Bulwark");

        var copy = Wire(CharacterTravel.ExportForTest(home));

        var away = NewPlayer();
        CharacterTravel.ImportForTest(away, copy);

        Assert.Equal("Traveller", away.Name);
        Assert.Equal(90, away.RawStr);
        Assert.Equal(45, away.RawDex);
        Assert.Equal(30, away.RawInt);
        Assert.Equal(955, away.Skills[SkillName.Swords].BaseFixedPoint);
        Assert.Equal(454, away.Skills[SkillName.Magery].BaseFixedPoint);
        Assert.Equal(SkillLock.Down, away.Skills[SkillName.Magery].Lock);

        var weapon = away.FindItemOnLayer(Layer.OneHanded) as Longsword;
        Assert.NotNull(weapon);
        Assert.Equal(0x481, weapon.Hue);
        Assert.Equal(WeaponQuality.Exceptional, weapon.Quality);

        var pack = away.Backpack;
        Assert.NotNull(pack);
        var newBag = pack.Items.OfType<Bag>().Single();
        Assert.Equal(500, newBag.Items.OfType<Gold>().Sum(g => g.Amount));
        Assert.Equal(20, newBag.Items.OfType<BlackPearl>().Sum(r => r.Amount));
        Assert.Equal(37, pack.Items.OfType<Bandage>().Sum(b => b.Amount));

        Assert.True(ShardData.HasFlag(away, "class:Bulwark"));
    }

    [Fact]
    public void ImportReplacesWhatTheWorldHad()
    {
        var home = NewPlayer();
        home.Skills[SkillName.Tactics].BaseFixedPoint = 800;
        var copy = Wire(CharacterTravel.ExportForTest(home));

        var away = NewPlayer();
        away.Skills[SkillName.Fencing].BaseFixedPoint = 500;
        away.Backpack.DropItem(new Gold(1000));
        away.EquipItem(new Kryss());

        CharacterTravel.ImportForTest(away, copy);

        Assert.Equal(800, away.Skills[SkillName.Tactics].BaseFixedPoint);
        Assert.Equal(0, away.Skills[SkillName.Fencing].BaseFixedPoint);
        Assert.Null(away.FindItemOnLayer(Layer.OneHanded));
        Assert.Empty(away.Backpack.Items.OfType<Gold>());
    }
}
