using System.Linq;
using Server;
using Server.Custom.Combat;
using Server.Engines.Craft;
using Server.Items;
using Server.Mobiles;
using Server.Tests;
using Xunit;

namespace UOContent.Tests.Custom;

/// <summary>The game's 12 weapons: other kinds turn into their replacement and keep what made them that weapon.</summary>
[Collection("Sequential UOContent Tests")]
public class GearSetTests : System.IDisposable
{
    private readonly MobileTestHarness _harness = new();

    public GearSetTests() => GearSet.Configure();

    public void Dispose() => _harness.Dispose();

    [Fact]
    public void OldWeaponBecomesItsReplacementWithItsMagicAndLook()
    {
        var pm = _harness.NewPlayer();
        if (pm.Backpack == null)
        {
            pm.AddItem(new Backpack());
        }

        pm.MoveToWorld(new Point3D(1500, 1600, 0), Map.Felucca);

        var halberd = new Halberd
        {
            Quality = WeaponQuality.Exceptional, Resource = CraftResource.Valorite,
            DamageLevel = WeaponDamageLevel.Vanq, Slayer = SlayerName.Silver, Identified = true
        };
        halberd.Hue = 0x481;
        pm.Backpack.DropItem(halberd);

        var axe = GearSet.Convert(halberd) as DoubleAxe;

        Assert.NotNull(axe);
        Assert.True(halberd.Deleted);
        Assert.Same(pm.Backpack, axe.Parent);
        Assert.Equal(WeaponQuality.Exceptional, axe.Quality);
        Assert.Equal(CraftResource.Valorite, axe.Resource);
        Assert.Equal(WeaponDamageLevel.Vanq, axe.DamageLevel);
        Assert.Equal(SlayerName.Silver, axe.Slayer);
        Assert.True(axe.Identified);
        Assert.Equal(0x481, axe.Hue);
        // its own numbers, not the halberd's
        Assert.Equal(new DoubleAxe().OldMaxDamage, axe.OldMaxDamage);
    }

    [Fact]
    public void BoneBecomesStuddedLeatherAndDragonBecomesPlate()
    {
        var pm = _harness.NewPlayer();
        if (pm.Backpack == null)
        {
            pm.AddItem(new Backpack());
        }

        pm.MoveToWorld(new Point3D(1500, 1600, 0), Map.Felucca);

        var bone = new BoneChest { Quality = ArmorQuality.Exceptional, ProtectionLevel = ArmorProtectionLevel.Fortification };
        pm.Backpack.DropItem(bone);
        var studded = GearSet.Convert(bone) as StuddedChest;
        Assert.NotNull(studded);
        Assert.Equal(ArmorQuality.Exceptional, studded.Quality);
        Assert.Equal(ArmorProtectionLevel.Fortification, studded.ProtectionLevel);
        Assert.Equal(CraftResourceType.Leather, CraftResources.GetType(studded.Resource)); // not "iron" leather

        var dragon = new DragonLegs();
        pm.Backpack.DropItem(dragon);
        Assert.IsType<PlateLegs>(GearSet.Convert(dragon));

        var shield = new WoodenShield();
        pm.Backpack.DropItem(shield);
        Assert.IsType<Buckler>(GearSet.Convert(shield));

        // the protection order: leather < studded < chain < plate
        Assert.True(new LeatherChest().ArmorBase < new StuddedChest().ArmorBase);
        Assert.True(new StuddedChest().ArmorBase < new ChainChest().ArmorBase);
        Assert.True(new ChainChest().ArmorBase < new PlateChest().ArmorBase);
        Assert.Equal(new ChainChest().ArmorBase, new RingmailArms().ArmorBase);
        Assert.Equal("chainmail gloves", new RingmailGloves().Name);
    }

    [Fact]
    public void StatJewelryRaisesItsStatWhileWorn()
    {
        var pm = _harness.NewPlayer();
        pm.MoveToWorld(new Point3D(1500, 1600, 0), Map.Felucca);
        pm.RawStr = 50; // (a new test character has 0, shown as 1)
        var before = pm.Str;

        var ring = new Server.Custom.Items.StatRing(StatType.Str, 3);
        pm.AddItem(ring);
        Assert.Equal(before + 3, pm.Str);
        Assert.Equal("ring of strength +3", ring.Name);

        var necklace = new Server.Custom.Items.StatNecklace(StatType.Str, 9); // capped at +5
        pm.AddItem(necklace);
        Assert.Equal(before + 8, pm.Str);

        pm.RemoveItem(ring);
        pm.RemoveItem(necklace);
        Assert.Equal(before, pm.Str);
        ring.Delete();
        necklace.Delete();
    }

    [Fact]
    public void KeptWeaponsStayAsTheyAre()
    {
        var katana = new Katana();
        Assert.Null(GearSet.ReplacementFor(typeof(Katana)));
        Assert.Null(GearSet.Convert(katana));
        Assert.Null(GearSet.ReplacementFor(typeof(Hatchet))); // tools too
        katana.Delete();
    }

    [Fact]
    public void BlacksmithMenuHasOnlyTheTwelve()
    {
        if (DefBlacksmithy.CraftSystem == null)
        {
            DefBlacksmithy.Initialize(); // the test host runs only some startup steps
        }

        Assert.Contains(DefBlacksmithy.CraftSystem.CraftItems, c => c.ItemType == typeof(Katana));
        var old = DefBlacksmithy.CraftSystem.CraftItems.Where(c => typeof(BaseWeapon).IsAssignableFrom(c.ItemType))
            .Where(c => GearSet.ReplacementFor(c.ItemType) != null).Select(c => c.ItemType.Name).ToList();
        Assert.Empty(old);
    }
}
