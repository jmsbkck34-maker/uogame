using ModernUO.Serialization;
using Server.Items;
using Server.Mobiles;

namespace Server.Custom.Creatures;

/// <summary>
/// Shard custom: the Lantern Summoner, a bone-hung caster with a violet lantern (body 1001, art in
/// tools/animforge/models/lantern-summoner: stand, walk and death are drawn; the rest is borrowed).
/// For now a hostile mage that calls skeletons; later the look of the Summoner class mentor.
/// Only looks right in the shard's client (Play Shardwalker). Spawn it with [add LanternSummoner.
/// </summary>
[SerializationGenerator(0, false)]
public partial class LanternSummoner : BaseCreature
{
    public const int ModelBody = 1001;

    private long _nextSummon;

    [Constructible]
    public LanternSummoner() : base(AIType.AI_Mage)
    {
        Body = ModelBody;
        BaseSoundID = 0x48D; // lich

        SetStr(90, 110);
        SetDex(60, 75);
        SetInt(180, 210);

        SetHits(150, 180);
        SetDamage(6, 12);

        SetSkill(SkillName.EvalInt, 70.1, 80.0);
        SetSkill(SkillName.Magery, 75.1, 85.0);
        SetSkill(SkillName.Meditation, 60.0);
        SetSkill(SkillName.MagicResist, 60.1, 70.0);
        SetSkill(SkillName.Tactics, 50.1, 60.0);
        SetSkill(SkillName.Wrestling, 50.1, 60.0);

        Fame = 6000;
        Karma = -6000;
        VirtualArmor = 30;

        PackReg(10);
        PackItem(new Bone(Utility.RandomMinMax(3, 6)));
    }

    public override string CorpseName => "a lantern summoner's corpse";
    public override string DefaultName => "a lantern summoner";

    public override void GenerateLoot()
    {
        AddLoot(LootPack.Rich);
        AddLoot(LootPack.MedScrolls);
    }

    public override void OnThink()
    {
        base.OnThink();

        // Every 20 seconds or so in a fight, the lantern calls up a skeleton (two at most).
        if (Combatant is not Mobile target || Core.TickCount < _nextSummon || !InRange(target, 10))
        {
            return;
        }

        _nextSummon = Core.TickCount + Utility.RandomMinMax(15000, 25000);
        if (Followers >= 2)
        {
            return;
        }

        var skeleton = new Skeleton { Team = Team };
        skeleton.MoveToWorld(Location, Map);
        skeleton.Combatant = target;
        Followers++;
        skeleton.Delta(MobileDelta.Noto);
        Say("*the lantern flares violet*");
        PlaySound(0x216);
        Timer.DelayCall(System.TimeSpan.FromMinutes(2), () =>
        {
            if (!skeleton.Deleted)
            {
                skeleton.Delete();
            }

            if (!Deleted && Followers > 0)
            {
                Followers--;
            }
        });
    }
}
