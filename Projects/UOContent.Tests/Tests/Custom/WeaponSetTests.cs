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
public class WeaponSetTests : System.IDisposable
{
    private readonly MobileTestHarness _harness = new();

    public WeaponSetTests() => WeaponSet.Configure();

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

        var axe = WeaponSet.Convert(halberd) as DoubleAxe;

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
    public void KeptWeaponsStayAsTheyAre()
    {
        var katana = new Katana();
        Assert.Null(WeaponSet.ReplacementFor(typeof(Katana)));
        Assert.Null(WeaponSet.Convert(katana));
        Assert.Null(WeaponSet.ReplacementFor(typeof(Hatchet))); // tools too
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
            .Where(c => WeaponSet.ReplacementFor(c.ItemType) != null).Select(c => c.ItemType.Name).ToList();
        Assert.Empty(old);
    }
}
