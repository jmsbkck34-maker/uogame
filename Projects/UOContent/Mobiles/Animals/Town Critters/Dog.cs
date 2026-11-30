using ModernUO.Serialization;

namespace Server.Mobiles
{
    [SerializationGenerator(0, false)]
    public partial class Dog : BaseCreature
    {
        [Constructible]
        public Dog() : base(AIType.AI_Animal, FightMode.Aggressor)
        {
            Body = 0xD9;
            Hue = Server.Custom.Creatures.PetCoats.DogHue(); // shard: coat colours
            BaseSoundID = 0x85;

            SetStr(27, 37);
            SetDex(28, 43);
            SetInt(29, 37);

            SetHits(17, 22);
            SetMana(0);

            SetDamage(4, 7);

            SetDamageType(ResistanceType.Physical, 100);

            SetResistance(ResistanceType.Physical, 10, 15);

            SetSkill(SkillName.MagicResist, 22.1, 47.0);
            SetSkill(SkillName.Tactics, 19.2, 31.0);
            SetSkill(SkillName.Wrestling, 19.2, 31.0);

            Server.Custom.Pets.Companions.ApplyStartStats(this); // shard: companion

            Fame = 0;
            Karma = 300;

            VirtualArmor = 12;

            Tamable = true;
            ControlSlots = 1;
            MinTameSkill = 0.0; // shard: companion
        }

        public override string CorpseName => "a dog corpse";
        public override string DefaultName => "a dog";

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

        public override FoodType FavoriteFood => FoodType.Meat;
        public override PackInstinct PackInstinct => PackInstinct.Canine;
    }
}
