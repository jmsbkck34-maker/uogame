using ModernUO.Serialization;

namespace Server.Mobiles
{
    [TypeAlias("Server.Mobiles.Housecat")]
    [SerializationGenerator(0, false)]
    public partial class Cat : BaseCreature
    {
        [Constructible]
        public Cat() : base(AIType.AI_Animal, FightMode.Aggressor)
        {
            Body = 0xC9;
            Hue = Server.Custom.Creatures.PetCoats.CatHue(); // shard: coat colours
            BaseSoundID = 0x69;

            SetStr(9);
            SetDex(35);
            SetInt(5);

            SetHits(6);
            SetMana(0);

            SetDamage(1);

            SetDamageType(ResistanceType.Physical, 100);

            SetResistance(ResistanceType.Physical, 5, 10);

            SetSkill(SkillName.MagicResist, 5.0);
            SetSkill(SkillName.Tactics, 4.0);
            SetSkill(SkillName.Wrestling, 5.0);

            Server.Custom.Pets.Companions.ApplyStartStats(this); // shard: companion

            Fame = 0;
            Karma = 150;

            VirtualArmor = 8;

            Tamable = true;
            ControlSlots = 1;
            MinTameSkill = 0.0; // shard: companion
        }

        public override string CorpseName => "a cat corpse";
        public override string DefaultName => "a cat";

        public override int Meat => 1;
        // Shard: companions keep up with you: running pace, or a horse's pace while you ride.
        public override double FollowMoveSpeed => Server.Custom.Pets.Companions.FollowSpeed(this);

        // Shard: veiled by a hero's invisibility while it runs off hurt: moving doesn't reveal it.
        protected override bool OnMove(Direction d) => Server.Custom.Pets.CompanionMovement.IsVeiled(this) || base.OnMove(d);

        // Shard: from level 50 an evolved companion can be ridden by its owner.
        public override void OnDoubleClick(Mobile from)
        {
            if (!Server.Custom.Pets.CompanionRide.TryRide(from, this))
            {
                base.OnDoubleClick(from);
            }
        }

        // Shard: companion traits (Hunter, Guardian, Nimble).
        public override void AlterMeleeDamageTo(Mobile to, ref int damage)
        {
            base.AlterMeleeDamageTo(to, ref damage);
            Server.Custom.Pets.Companions.AlterDamageTo(this, ref damage);
        }

        public override void AlterMeleeDamageFrom(Mobile from, ref int damage)
        {
            base.AlterMeleeDamageFrom(from, ref damage);
            Server.Custom.Pets.Companions.AlterDamageFrom(this, ref damage);
        }

        public override FoodType FavoriteFood => FoodType.Meat | FoodType.Fish;
        public override PackInstinct PackInstinct => PackInstinct.Feline;
    }
}
