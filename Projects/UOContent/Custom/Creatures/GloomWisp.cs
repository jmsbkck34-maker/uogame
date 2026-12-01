using ModernUO.Serialization;
using Server.Mobiles;

namespace Server.Custom.Creatures;

/// <summary>
/// Shard custom: the first creature with its own art (body 1000, drawn by
/// tools/animforge/placeholder_wisp.py). It's a placeholder that proves custom models load;
/// it only looks right in the shard's client (Play Shardwalker), which ships anim7.mul.
/// Spawn it with [add GloomWisp.
/// </summary>
[SerializationGenerator(0, false)]
public partial class GloomWisp : BaseCreature
{
    public const int ModelBody = 1000;

    [Constructible]
    public GloomWisp() : base(AIType.AI_Melee)
    {
        Body = ModelBody;
        BaseSoundID = 456; // slime sounds

        SetStr(60, 80);
        SetDex(40, 55);
        SetInt(30, 45);

        SetHits(45, 60);
        SetDamage(4, 9);

        SetDamageType(ResistanceType.Physical, 50);
        SetDamageType(ResistanceType.Cold, 50);

        SetResistance(ResistanceType.Physical, 15, 25);
        SetResistance(ResistanceType.Cold, 40, 50);

        SetSkill(SkillName.MagicResist, 30.1, 45.0);
        SetSkill(SkillName.Tactics, 40.1, 55.0);
        SetSkill(SkillName.Wrestling, 40.1, 55.0);

        Fame = 800;
        Karma = -800;
        VirtualArmor = 16;
    }

    public override string CorpseName => "a puddle of gloom";
    public override string DefaultName => "a gloom wisp";

    public override void GenerateLoot()
    {
        AddLoot(LootPack.Meager);
    }
}
