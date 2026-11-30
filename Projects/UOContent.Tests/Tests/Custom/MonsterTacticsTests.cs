using Server;
using Server.Custom.AI;
using Server.Mobiles;
using Server.Tests;
using Xunit;

namespace UOContent.Tests.Custom;

/// <summary>Group tactics: creature families, and a fallen leader's group breaking.</summary>
[Collection("Sequential UOContent Tests")]
public class MonsterTacticsTests : System.IDisposable
{
    private readonly MobileTestHarness _harness = new();

    public MonsterTacticsTests() => MonsterTactics.Configure();

    public void Dispose() => _harness.Dispose();

    [Fact]
    public void OrcsAreOneFamilyAndUndeadAnother()
    {
        var orc = new Orc();
        var mage = new OrcishMage();
        var lord = new OrcishLord();
        var skeleton = new Skeleton();

        Assert.Equal(MonsterTactics.FamilyOf(orc), MonsterTactics.FamilyOf(mage));
        Assert.Equal(MonsterTactics.FamilyOf(orc), MonsterTactics.FamilyOf(lord));
        Assert.NotEqual(MonsterTactics.FamilyOf(orc), MonsterTactics.FamilyOf(skeleton));
        Assert.True(MonsterTactics.IsLeader(lord));
        Assert.False(MonsterTactics.IsLeader(orc));

        orc.Delete();
        mage.Delete();
        lord.Delete();
        skeleton.Delete();
    }

    [Fact]
    public void WhenTheLeaderFallsItsGroupRuns()
    {
        var pm = _harness.NewPlayer();
        pm.MoveToWorld(new Point3D(1500, 1600, 0), Map.Felucca);
        var lord = new OrcishLord();
        lord.MoveToWorld(new Point3D(1502, 1600, 0), Map.Felucca);
        var orc = new Orc();
        orc.MoveToWorld(new Point3D(1503, 1601, 0), Map.Felucca);
        var skeleton = new Skeleton();
        skeleton.MoveToWorld(new Point3D(1503, 1599, 0), Map.Felucca);
        try
        {
            orc.Warmode = true; // in the fight
            skeleton.Warmode = true;

            MonsterTactics.OnDeath(lord);

            Assert.True(orc.EndFleeTime > Core.Now);                      // its own kind breaks
            Assert.Equal(System.DateTime.MinValue, skeleton.EndFleeTime); // other families don't care
        }
        finally
        {
            lord.Delete();
            orc.Delete();
            skeleton.Delete();
        }
    }
}
