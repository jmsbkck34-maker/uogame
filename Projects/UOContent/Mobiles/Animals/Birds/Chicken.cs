using ModernUO.Serialization;

namespace Server.Mobiles
{
    [SerializationGenerator(0, false)]
    public partial class Chicken : BaseCreature
    {
        [Constructible]
        public Chicken() : base(AIType.AI_Animal, FightMode.Aggressor)
        {
            Body = 0xD0;
            Hue = Server.Custom.Creatures.PetCoats.ChickenHue(); // shard: feather colours
            BaseSoundID = 0x6E;

            SetStr(5);
            SetDex(15);
            SetInt(5);

            SetHits(3);
            SetMana(0);

            SetDamage(1);

            SetDamageType(ResistanceType.Physical, 100);

            SetResistance(ResistanceType.Physical, 1, 5);

            SetSkill(SkillName.MagicResist, 4.0);
            SetSkill(SkillName.Tactics, 5.0);
            SetSkill(SkillName.Wrestling, 5.0);

            Server.Custom.Pets.Companions.ApplyStartStats(this); // shard: companion

            Fame = 150;
            Karma = 0;

            VirtualArmor = 2;

            Tamable = true;
            ControlSlots = 1;
            MinTameSkill = 0.0; // shard: companion
        }

        public override string CorpseName => "a chicken corpse";
        public override string DefaultName => "a chicken";

        public override int Meat => 1;
        public override MeatType MeatType => MeatType.Bird;

        // Shard: grain, hay, fruit and vegetables (a companion's favourite food heals it).
        public override FoodType FavoriteFood => FoodType.GrainsAndHay | FoodType.FruitsAndVeggies;
        public override bool CanFly => true;

        public override int Feathers => 25;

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
    }
}
