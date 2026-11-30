# Sound list

Every sound the game plays, most heard first. Made by `soundlist.py` (run it again after big changes).
Make each one as `tools/audio/sounds/0xNNNN.wav` (22,050 Hz, mono, 16-bit) or as a recipe in
`tools/audio/recipes/0xNNNN.json` (see `soundforge.py`). *EA name* and *length* describe the sound being
replaced, so the new one fits the same moment; nothing else of it is used.

## Round A: 85 sounds (everyday: footsteps, combat, clicks, doors, drops, potions)

| Sound | Uses | Where / what | EA name | Length |
|---|---|---|---|---|
| 0x0055 | 101 | book page turn | turnpage.wav | 0.47 s |
| 0x0051 | 100 | click / pick up / drop | switch01.wav | 0.06 s |
| 0x0129 | 100 | hoofstep (riding) | feet10a.wav | 0.46 s |
| 0x012A | 100 | hoofstep (riding, other foot) | feet10b.wav | 0.52 s |
| 0x012B | 100 | footstep (walking) | feet12a.wav | 0.41 s |
| 0x012C | 100 | footstep (walking, other foot) | feet12b.wav | 0.34 s |
| 0x01FE | 29 | ArenaGump, BakeKitsune, BaseGuard | teleport.wav | 1.01 s |
| 0x023A | 17 | BaseAxe, Bokuto, BoneHarvester | swish03.wav | 0.7 s |
| 0x0307 | 16 | BaseChampion, BaseExplosionPotion, DeathExplosion | exp03.wav | 3.67 s |
| 0x0238 | 15 | BaseKnife, BasePoleArm, BaseRanged | swish01.wav | 0.72 s |
| 0x023B | 15 | BaseKnife, BoneHarvester, CrescentBlade | sword1.wav | 0.65 s |
| 0x0214 | 14 | Bandage, ClientGump, Commands | resurect.wav | 1.97 s |
| 0x020E | 13 | ArenaGump, DuelContext, EventDungeons | gatetrvl.wav | 2.09 s |
| 0x01F2 | 12 | BaseHealer, CharacterTravel, Companions | heal.wav | 3.91 s |
| 0x0239 | 12 | AssassinSpike, BaseBashing, BaseStaff | swish02.wav | 0.31 s |
| 0x01F5 | 11 | BaseDoor, CraftingProfession, Dices | teleknes.wav | 1.29 s |
| 0x0201 | 10 | BaseCreature, BaseFamiliar, BaseTalisman | dispfild.wav | 1.49 s |
| 0x0208 | 10 | BaseChampion, BaseConflagrationPotion, CleanseByFire | flamstrk.wav | 0.65 s |
| 0x004E | 9 | Aquarium, Beverage, EndlessDecanter | pouring.wav | 2.27 s |
| 0x01E9 | 9 | BoostScroll, MagicReflect, MeerCaptain | birdseye.wav | 2.73 s |
| 0x0204 | 9 | ForceOfNature, InfusedThrow, JailSystem | paralyze.wav | 1.24 s |
| 0x0240 | 9 | DefAlchemy, MelisandesHairDye, PlantItem | liquid.wav | 1.4 s |
| 0x01E0 | 8 | ArchCure, BaseCurePotion, CleanseByFire | cure.wav | 1.26 s |
| 0x002A | 7 | CraftingProfession, DefBlacksmithy, GuildArtisan | anvil.wav | 0.88 s |
| 0x01F8 | 7 | AttuneWeapon, CrystalLatticeSeeker, EnemyOfOne | manadran.wav | 2.91 s |
| 0x0237 | 7 | BasePoleArm, Broadsword, DreadSword | hvyswrd4.wav | 0.69 s |
| 0x01ED | 6 | EnemyOfOne, MagicReflect, Protection | protect.wav | 2.34 s |
| 0x022F | 6 | EggBomb, ForceOfNature, PlagueBeastOrgans | vapor01.wav | 3.27 s |
| 0x0232 | 6 | BaseAxe, Kama, Lajatang | axe01.wav | 0.47 s |
| 0x023E | 6 | BasePigmentsOfTokuno, DyeTub | dye.wav | 2.86 s |
| 0x0057 | 5 | Bandage, CraftItem, Ore | usecloth.wav | 0.61 s |
| 0x01EE | 5 | BloodRose, ClarityPotion, JukaMage | strength.wav | 3.78 s |
| 0x023C | 5 | BaseSpear, BloodBlade, Kryss | sword7.wav | 0.89 s |
| 0x0241 | 5 | ClockworkAssembly, DefTinkering, LockPick | lockpick.wav | 2.66 s |
| 0x01E1 | 4 | CrushingBlow, Curse, DeathWatchBeetle | curse.wav | 2.96 s |
| 0x01E7 | 4 | Agility, BaseAgilityPotion, BaseStrengthPotion | agility.wav | 2.86 s |
| 0x01F1 | 4 | Harm, HarrowerTentacles, ReactiveArmor | harm.wav | 2.55 s |
| 0x020C | 4 | BaseConflagrationPotion, ConsecrateWeapon, FireField | posnfild.wav | 2.35 s |
| 0x0213 | 4 | ConcussionBlow, CorporealBrume, MindBlast | mindblst.wav | 2.01 s |
| 0x0231 | 4 | DrainLifeAreaAttack, GasTrap, PuzzleChest | vapor03.wav | 3.02 s |
| 0x0233 | 4 | BaseBashing, BaseStaff, Tetsubo | blunt01.wav | 0.37 s |
| 0x0234 | 4 | BaseRanged, HeroCompanion, TalismanSystem | crossbow.wav | 0.83 s |
| 0x0364 | 4 | Fishing, SpecialFishingNet | fshplsh.wav | 1.2 s |
| 0x0474 | 4 | PoisonField, SavageShaman, SerpentArrow | poison.wav | 5.23 s |
| 0x00FC | 3 | BaseWeapon, EvilOmen, Harm | sfx11.wav | 2.24 s |
| 0x011C | 3 | BaseBashing, BasePoleArm, BaseSpear | exp04.wav | 1.53 s |
| 0x0133 | 3 | BleedAttack, TalismanSystem | feet15c.wav | 0.45 s |
| 0x0223 | 3 | Fukiya, PuzzleChest, TrappableContainer.ExecuteTrap | dart01.wav | 0.29 s |
| 0x0225 | 3 | DeceitBrazier, FireColumnTrap, T2ACooking | flame01.wav | 3.95 s |
| 0x0248 | 3 | DefTailoring, Scissors | scissors.wav | 3.92 s |
| 0x028E | 3 | BaseWeapon, ManaDrain | agility.wav | 2.37 s |
| 0x02A1 | 3 | FrenziedWhirlwind, WhirlwindAttack | bladesprt.wav | 1.81 s |
| 0x02D6 | 3 | BasePotion, ClarityPotion, HangoverCure | drink5.wav | 2.18 s |
| 0x03C4 | 3 | CompanionMovement, Invisibility, InvisibilityPotion | invisibl.wav | 1.88 s |
| 0x044D | 3 | BaseWeapon, SpellHelper, WraithForm | mimic2.wav | 1.48 s |
| 0x0040 | 2 | EndlessDecanter, UrnOfAscension | glasbrk3.wav | 1.12 s |
| 0x0140 | 2 | Dismount, InfusedThrow | hit12.wav | 0.34 s |
| 0x01E3 | 2 | NightSight | c_light.wav | 2.05 s |
| 0x01E5 | 2 | BaseWeapon, MagicArrow | m_arrow.wav | 0.86 s |
| 0x01EB | 2 | ClarityPotion, Cunning | cunning.wav | 3.76 s |
| 0x0211 | 2 | PowerGenerator, WordOfDeath | nrgywind.wav | 1.92 s |
| 0x03B3 | 2 | Strongbox, TrashBarrel | hit5.wav | 0.35 s |
| 0x03E3 | 2 | Corpse, DuelContext | leathr1.wav | 3.01 s |
| 0x0028 | 1 | PowerGenerator | thundr01.wav | 2.69 s |
| 0x004A | 1 | LockPick | lever02.wav | 0.44 s |
| 0x0056 | 1 | ArmorIgnore | unsheth1.wav | 0.56 s |
| 0x00DD | 1 | InfectiousStrike | snake3.wav | 0.44 s |
| 0x015E | 1 | BaseWeapon | fyrbal01.wav | 1.69 s |
| 0x015F | 1 | FireHorn | fyrbal02.wav | 3.18 s |
| 0x018A | 1 | FireHorn | grat3.wav | 0.8 s |
| 0x01BB | 1 | CorpseSkin | reaper2.wav | 2.04 s |
| 0x01F3 | 1 | PowerGenerator | magic_fyrbal01.wav | 6.71 s |
| 0x01F4 | 1 | PowerGenerator | m_lock.wav | 0.97 s |
| 0x0207 | 1 | BaseConfusionBlastPotion | explode.wav | 3.69 s |
| 0x0236 | 1 | WarFork | hvyswrd1.wav | 0.57 s |
| 0x0308 | 1 | BaseAxe | exp04.wav | 2.75 s |
| 0x03A4 | 1 | LockPick | hit11.wav | 0.43 s |
| 0x03B9 | 1 | Disarm | hvyswrd2.wav | 0.48 s |
| 0x03BB | 1 | DoubleStrike | hvyswrd4.wav | 0.77 s |
| 0x0482 | 1 | ShadowStrike | shadows1.wav | 1.07 s |
| 0x0535 | 1 | Nunchaku | weaponhit_03.wav | 0.4 s |
| 0x0536 | 1 | Bokuto | weaponhit_04.wav | 0.26 s |
| 0x05D3 | 1 | BaseThrown | throwM.wav | 0.78 s |
| 0x05D4 | 1 | BaseThrown | abysmalInfernal_A.wav | 0.86 s |
| 0x064A | 1 | AnimatedWeaponSpell | animatedWeapon.wav | 1.72 s |

## Round B: 95 sounds (magic and skills: spells, crafting, gathering)

| Sound | Uses | Where / what | EA name | Length |
|---|---|---|---|---|
| 0x01F7 | 14 | ArchProtection, AscendantTalisman, BaseTalisman | aprotect.wav | 3.07 s |
| 0x01FB | 7 | AnimateDeadSpell, Blight, MassCurse | masscurs.wav | 2.74 s |
| 0x0029 | 6 | BossAltar, ChainLightning, ChampionSpawn | thundr02.wav | 3.79 s |
| 0x01D6 | 6 | ArcanistSpell, PaladinSpell | wisp5.wav | 1.3 s |
| 0x01FC | 6 | BraceletOfBinding, Recall, SacredJourney | recall.wav | 1.9 s |
| 0x0206 | 6 | Grizelda, HolyLight | thundr01.wav | 5.67 s |
| 0x05B5 | 6 | ClassTrials, MLQuestEntry, StarterQuest | quest_complete.wav | 2.0 s |
| 0x005C | 5 | AnimalForm, Bless, Blight | aligatr3.wav | 2.93 s |
| 0x0202 | 5 | CloseWounds, GreaterHeal, MeerCaptain | gratheal.wav | 3.91 s |
| 0x0249 | 4 | DefCartography, DefInscription, Inscribe | scribe.wav | 6.71 s |
| 0x00FA | 3 | CurseWeapon, SpellHelper, StoneFormSpell | sfx08.wav | 1.01 s |
| 0x01DF | 3 | Clumsy, CrystalLatticeSeeker, RemoveCurse | clumsy.wav | 1.74 s |
| 0x01EA | 3 | Bless, SirPatrick | bless.wav | 2.05 s |
| 0x01FA | 3 | BraceletOfBinding, MagicLock, Mark | mark.wav | 1.73 s |
| 0x020B | 3 | EnergyField, ParalyzeField, PoisonField | parafild.wav | 2.09 s |
| 0x020F | 3 | CompanionEvolution, DivineFury | morph.wav | 4.03 s |
| 0x0217 | 3 | PrologueContent, StoryQuests, SummonFey | sumnelem.wav | 2.68 s |
| 0x0247 | 3 | PowderOfTemperament, TalismanSummons, VorpalBunny | powder.wav | 1.46 s |
| 0x0299 | 3 | ArchCure, ArchProtection, DispelEvil | archcure.wav | 3.04 s |
| 0x0510 | 3 | FocusAttack, KiAttack, MomentumStrike | kiattack.wav | 1.04 s |
| 0x0511 | 3 | Changeling, MirrorImage | mirrorimage.wav | 6.16 s |
| 0x000E | 2 | MeerMage, NatureFury | n_swmp01.wav | 5.99 s |
| 0x003D | 2 | Barracoon, MagicFlute | flute01.wav | 1.16 s |
| 0x00F5 | 2 | DispelEvil, EnemyOfOne | sfx01.wav | 2.3 s |
| 0x00F6 | 2 | BaseTalisman, RemoveCurse | sfx02.wav | 9.82 s |
| 0x00F9 | 2 | BraceletOfBinding, Meditation | sfx06.wav | 5.16 s |
| 0x010B | 2 | Revenant, Wither | airelem5.wav | 2.74 s |
| 0x01BA | 2 | PlagueBeastOrgans, ReaperForm | reaper1.wav | 2.03 s |
| 0x01BC | 2 | MeerMage, NatureFury | reaper3.wav | 0.93 s |
| 0x01D3 | 2 | MLDryad, ShadowWisp | wisp2.wav | 1.73 s |
| 0x01E6 | 2 | CrystalLatticeSeeker, Weaken | weaken.wav | 1.89 s |
| 0x01F6 | 2 | DuelContext, WallOfStone | walstone.wav | 2.57 s |
| 0x01F9 | 2 | ManaVampire | manavamp.wav | 2.91 s |
| 0x01FF | 2 | JailSystem, Unlock | unlock.wav | 0.89 s |
| 0x0212 | 2 | HolyLight, StormsEye | dethvrtx.wav | 2.64 s |
| 0x0216 | 2 | LanternSummoner, SummonFiend | sumndemn.wav | 2.76 s |
| 0x0229 | 2 | EnergyBoltCounter, PoisonStrike | mushrm02.wav | 0.59 s |
| 0x0244 | 2 | GiftOfLife, NobleSacrifice | mystery2.wav | 4.82 s |
| 0x024A | 2 | SpiritSpeak | spirtspk.wav | 2.6 s |
| 0x0258 | 2 | Grizelda, MindRot | spider_queen_2.wav | 3.02 s |
| 0x02EE | 2 | EagleStrikeSpell | eagle1.wav | 0.4 s |
| 0x05C9 | 2 | GiftOfRenewal, UrnOfAscension | giftofrenewal.wav | 2.02 s |
| 0x064B | 2 | BombardSpell | bombard.wav | 1.44 s |
| 0x064F | 2 | HailStormSpell, NetherCycloneSpell | hailStorm.wav | 3.55 s |
| 0x0027 | 1 | ImmolatingWeapon | splash03.wav | 1.32 s |
| 0x002B | 1 | DefGlassblowing | bellows.wav | 0.6 s |
| 0x0041 | 1 | DefGlassblowing | glasbrk4.wav | 0.73 s |
| 0x004C | 1 | TalismanSystem.Classes | lute01.wav | 6.29 s |
| 0x004F | 1 | Poisoning | rustle.wav | 1.39 s |
| 0x0052 | 1 | TalismanSystem.Classes | tamborin.wav | 5.67 s |
| 0x0058 | 1 | TalismanSystem.Classes | uselethr.wav | 1.09 s |
| 0x00E6 | 1 | TalismanSystem.Classes | wolf2.wav | 3.89 s |
| 0x00F8 | 1 | DivineFury | sfx05.wav | 11.11 s |
| 0x013E | 1 | HarvestTarget | hit10.wav | 0.53 s |
| 0x0160 | 1 | MeteorSwarm | fyrbal03.wav | 2.46 s |
| 0x0165 | 1 | HorrificBeast | daemon1.wav | 2.08 s |
| 0x016A | 1 | AnimalForm | dragon1.wav | 2.9 s |
| 0x0175 | 1 | BloodOathSpell | gargyl2.wav | 2.72 s |
| 0x017F | 1 | WraithForm | ghost2.wav | 4.07 s |
| 0x019C | 1 | LichForm | liche1.wav | 2.76 s |
| 0x01E2 | 1 | CreateFood | c_food.wav | 1.88 s |
| 0x01E4 | 1 | Feeblemind | feblmind.wav | 1.57 s |
| 0x01EF | 1 | MagicTrap | trap.wav | 1.73 s |
| 0x01F0 | 1 | RemoveTrap | untrap.wav | 1.73 s |
| 0x01FD | 1 | Reveal | reveal.wav | 2.23 s |
| 0x0205 | 1 | Poison | poison.wav | 1.52 s |
| 0x020A | 1 | EnergyBolt | nrgybolt.wav | 1.59 s |
| 0x0210 | 1 | PainSpike | nergyfld.wav | 1.66 s |
| 0x0220 | 1 | Earthquake | crumble2.wav | 4.93 s |
| 0x0227 | 1 | AnimalForm | flame05.wav | 1.54 s |
| 0x023D | 1 | DefCarpentry | carpntry.wav | 2.47 s |
| 0x0242 | 1 | DefAlchemy | mortar.wav | 2.45 s |
| 0x02F4 | 1 | MagicalBarrier | elec_1.wav | 3.41 s |
| 0x0387 | 1 | CurseWeapon | gilotin1.wav | 1.06 s |
| 0x03BD | 1 | Incognito | identify.wav | 2.7 s |
| 0x0418 | 1 | TalismanSystem.Classes | lute_peace.wav | 3.97 s |
| 0x0455 | 1 | GiftOfRenewal | mushroom_men5.wav | 1.12 s |
| 0x04B1 | 1 | VampiricEmbrace | succubus2.wav | 1.8 s |
| 0x0512 | 1 | ShadowJump | shadowjump.wav | 2.17 s |
| 0x051A | 1 | Confidence | confidence.wav | 2.77 s |
| 0x051B | 1 | Evasion | evasion.wav | 0.74 s |
| 0x051D | 1 | LightningStrike | lightningstrike.wav | 1.13 s |
| 0x058A | 1 | Satyr | satyr_special1.wav | 2.27 s |
| 0x058C | 1 | Satyr | satyr_special3.wav | 5.57 s |
| 0x058D | 1 | Satyr | shimmeringeffusion_sfxdie.wav | 2.0 s |
| 0x05C0 | 1 | ArcaneCircle | arcanecircle.wav | 2.0 s |
| 0x05C3 | 1 | AttuneWeapon | attuneweapon.wav | 3.02 s |
| 0x05C6 | 1 | EssenceOfWind | essenceofwind.wav | 2.76 s |
| 0x05C8 | 1 | EtherealVoyage | etherealvoyage.wav | 2.91 s |
| 0x05CA | 1 | ImmolatingWeapon | immolatingweapon.wav | 2.31 s |
| 0x05CE | 1 | Thunderstorm | thunderstorm.wav | 3.06 s |
| 0x064C | 1 | CleansingWindsSpell | cleansingWinds.wav | 4.44 s |
| 0x064D | 1 | EagleStrikeSpell | eagleStrike.wav | 4.02 s |
| 0x0658 | 1 | SpellPlagueSpell | spellPlague.wav | 2.35 s |
| 0x065A | 1 | StoneFormSpell | stoneForm.wav | 2.43 s |

## Round C: 448 sounds (creature voices (5 per family: idle, notice, attack, hurt, death))

| Sound | Uses | Where / what | EA name | Length |
|---|---|---|---|---|
| 0x010C | 13 | idle: AgapiteElemental, BronzeElemental, CopperElemental | erthel1.wav | 1.5 s |
| 0x010D | 13 | notice: AgapiteElemental, BronzeElemental, CopperElemental | erthel2.wav | 2.87 s |
| 0x010E | 13 | attack: AgapiteElemental, BronzeElemental, CopperElemental | erthel3.wav | 0.89 s |
| 0x010F | 13 | hurt: AgapiteElemental, BronzeElemental, CopperElemental | erthel4.wav | 0.54 s |
| 0x0110 | 13 | death: AgapiteElemental, BronzeElemental, CopperElemental | erthel5.wav | 1.38 s |
| 0x016B | 12 | notice: AncientWyrm, Dragon, Drake | dragon2.wav | 3.83 s |
| 0x016C | 12 | attack: AncientWyrm, Dragon, Drake | dragon3.wav | 1.14 s |
| 0x016D | 12 | hurt: AncientWyrm, Dragon, Drake | dragon4.wav | 1.28 s |
| 0x016E | 12 | death: AncientWyrm, Dragon, Drake | dragon5.wav | 3.32 s |
| 0x03BF | 11 | idle: BlackSolenInfiltratorQueen, BlackSolenInfiltratorWarrior, BlackSolenQueen | insect_race1.wav | 1.78 s |
| 0x03C0 | 11 | notice: BlackSolenInfiltratorQueen, BlackSolenInfiltratorWarrior, BlackSolenQueen | insect_race2.wav | 2.27 s |
| 0x03C1 | 11 | attack: BlackSolenInfiltratorQueen, BlackSolenInfiltratorWarrior, BlackSolenQueen | insect_race3.wav | 1.78 s |
| 0x03C2 | 11 | hurt: BlackSolenInfiltratorQueen, BlackSolenInfiltratorWarrior, BlackSolenQueen | insect_race4.wav | 0.36 s |
| 0x03C3 | 11 | death: BlackSolenInfiltratorQueen, BlackSolenInfiltratorWarrior, BlackSolenQueen | insect_race5.wav | 4.7 s |
| 0x00DB | 10 | idle: BaseTalismanSummon, DeathAdder, GiantSerpent | snake1.wav | 1.99 s |
| 0x00DC | 10 | notice: BaseTalismanSummon, DeathAdder, GiantSerpent | snake2.wav | 1.83 s |
| 0x00DE | 10 | hurt: BaseTalismanSummon, DeathAdder, GiantSerpent | snake4.wav | 0.64 s |
| 0x00DF | 10 | death: BaseTalismanSummon, DeathAdder, GiantSerpent | snake5.wav | 4.14 s |
| 0x00E5 | 9 | idle: DarkWolfFamiliar, DireWolf, GreyWolf | wolf1.wav | 2.07 s |
| 0x00E7 | 9 | attack: DarkWolfFamiliar, DireWolf, GreyWolf | wolf3.wav | 1.89 s |
| 0x00E8 | 9 | hurt: DarkWolfFamiliar, DireWolf, GreyWolf | wolf4.wav | 0.61 s |
| 0x00E9 | 9 | death: DarkWolfFamiliar, DireWolf, GreyWolf | wolf5.wav | 1.56 s |
| 0x01A6 | 9 | idle: ArcaneFiend, BaseTalismanSummon, Bogling | mngbat1.wav | 1.41 s |
| 0x01A7 | 9 | notice: ArcaneFiend, BaseTalismanSummon, Bogling | mngbat2.wav | 1.58 s |
| 0x01A8 | 9 | attack: ArcaneFiend, BaseTalismanSummon, Bogling | mngbat3.wav | 0.62 s |
| 0x01A9 | 9 | hurt: ArcaneFiend, BaseTalismanSummon, Bogling | mngbat4.wav | 0.58 s |
| 0x01AA | 9 | death: ArcaneFiend, BaseTalismanSummon, Bogling | mngbat5.wav | 1.31 s |
| 0x0483 | 9 | notice: BaseTalismanSummon, Bogle, Ghoul | shadows2.wav | 1.26 s |
| 0x0484 | 9 | attack: BaseTalismanSummon, Bogle, Ghoul | shadows3.wav | 2.02 s |
| 0x0485 | 9 | hurt: BaseTalismanSummon, Bogle, Ghoul | shadows4.wav | 2.46 s |
| 0x0486 | 9 | death: BaseTalismanSummon, Bogle, Ghoul | shadows5.wav | 1.91 s |
| 0x0166 | 8 | notice: Balron, Daemon, DemonKnight | daemon2.wav | 3.86 s |
| 0x0167 | 8 | attack: Balron, Daemon, DemonKnight | daemon3.wav | 0.74 s |
| 0x0168 | 8 | hurt: Balron, Daemon, DemonKnight | daemon4.wav | 0.69 s |
| 0x0169 | 8 | death: Balron, Daemon, DemonKnight | daemon5.wav | 2.8 s |
| 0x01C3 | 7 | idle: BaseTalismanSummon, BoneKnight, BoneMagi | skletn1.wav | 2.05 s |
| 0x01C4 | 7 | notice: BaseTalismanSummon, BoneKnight, BoneMagi | skletn2.wav | 1.75 s |
| 0x01C5 | 7 | attack: BaseTalismanSummon, BoneKnight, BoneMagi | skletn3.wav | 1.16 s |
| 0x01C6 | 7 | hurt: BaseTalismanSummon, BoneKnight, BoneMagi | skletn4.wav | 0.72 s |
| 0x01C7 | 7 | death: BaseTalismanSummon, BoneKnight, BoneMagi | skletn5.wav | 1.74 s |
| 0x01D7 | 7 | idle: Cursed, CursedSoul, Mummy | zombie1.wav | 1.62 s |
| 0x01D8 | 7 | notice: Cursed, CursedSoul, Mummy | zombie2.wav | 3.02 s |
| 0x01D9 | 7 | attack: Cursed, CursedSoul, Mummy | zombie3.wav | 0.79 s |
| 0x01DA | 7 | hurt: Cursed, CursedSoul, Mummy | zombie4.wav | 0.6 s |
| 0x01DB | 7 | death: Cursed, CursedSoul, Mummy | zombie5.wav | 1.57 s |
| 0x045A | 7 | idle: BaseTalismanSummon, Orc, OrcBomber | orc2_1.wav | 1.78 s |
| 0x045B | 7 | notice: BaseTalismanSummon, Orc, OrcBomber | orc2_2.wav | 2.2 s |
| 0x045C | 7 | attack: BaseTalismanSummon, Orc, OrcBomber | orc2_3.wav | 1.17 s |
| 0x045D | 7 | hurt: BaseTalismanSummon, Orc, OrcBomber | orc2_4.wav | 0.39 s |
| 0x045E | 7 | death: BaseTalismanSummon, Orc, OrcBomber | orc2_5.wav | 2.51 s |
| 0x00A3 | 6 | idle: BlackBear, BrownBear, EnragedRabbit | grizzly1.wav | 2.4 s |
| 0x00A4 | 6 | notice: BlackBear, BrownBear, EnragedRabbit | grizzly2.wav | 2.38 s |
| 0x00A5 | 6 | attack: BlackBear, BrownBear, EnragedRabbit | grizzly3.wav | 1.01 s |
| 0x00A6 | 6 | hurt: BlackBear, BrownBear, EnragedRabbit | grizzly4.wav | 0.68 s |
| 0x00A7 | 6 | death: BlackBear, BrownBear, EnragedRabbit | grizzly5.wav | 3.78 s |
| 0x0174 | 6 | idle: EnslavedGargoyle, FireGargoyle, Gargoyle | gargyl1.wav | 3.48 s |
| 0x0176 | 6 | attack: EnslavedGargoyle, FireGargoyle, Gargoyle | gargyl3.wav | 0.69 s |
| 0x0177 | 6 | hurt: EnslavedGargoyle, FireGargoyle, Gargoyle | gargyl4.wav | 0.84 s |
| 0x0178 | 6 | death: EnslavedGargoyle, FireGargoyle, Gargoyle | gargyl5.wav | 2.04 s |
| 0x00A8 | 5 | idle: BaseWarHorse, FactionWarHorse, FireSteed | horse1.wav | 2.45 s |
| 0x00A9 | 5 | notice: BaseWarHorse, FactionWarHorse, FireSteed | horse2.wav | 2.47 s |
| 0x00AA | 5 | attack: BaseWarHorse, FactionWarHorse, FireSteed | horse3.wav | 2.0 s |
| 0x00AB | 5 | hurt: BaseWarHorse, FactionWarHorse, FireSteed | horse4.wav | 1.29 s |
| 0x00AC | 5 | death: BaseWarHorse, FactionWarHorse, FireSteed | horse5.wav | 2.14 s |
| 0x0116 | 5 | idle: AcidElemental, BloodElemental, CrystalElemental | watrel1.wav | 2.28 s |
| 0x0117 | 5 | notice: AcidElemental, BloodElemental, CrystalElemental | watrel2.wav | 2.33 s |
| 0x0118 | 5 | attack: AcidElemental, BloodElemental, CrystalElemental | watrel3.wav | 0.9 s |
| 0x0119 | 5 | hurt: AcidElemental, BloodElemental, CrystalElemental | watrel4.wav | 0.91 s |
| 0x011A | 5 | death: AcidElemental, BloodElemental, CrystalElemental | watrel5.wav | 2.34 s |
| 0x01C8 | 5 | idle: CorrosiveSlime, FrostOoze, GloomWisp | slime1.wav | 1.98 s |
| 0x01C9 | 5 | notice: CorrosiveSlime, FrostOoze, GloomWisp | slime2.wav | 1.87 s |
| 0x01CA | 5 | attack: CorrosiveSlime, FrostOoze, GloomWisp | slime3.wav | 0.65 s |
| 0x01CB | 5 | hurt: CorrosiveSlime, FrostOoze, GloomWisp | slime4.wav | 1.2 s |
| 0x01CC | 5 | death: CorrosiveSlime, FrostOoze, GloomWisp | slime5.wav | 1.34 s |
| 0x03F3 | 5 | idle: Llama, PackLlama, RidableLlama | llama1.wav | 1.14 s |
| 0x03F4 | 5 | notice: Llama, PackLlama, RidableLlama | llama2.wav | 0.89 s |
| 0x03F5 | 5 | attack: Llama, PackLlama, RidableLlama | llama3.wav | 1.13 s |
| 0x03F6 | 5 | hurt: Llama, PackLlama, RidableLlama | llama4.wav | 0.95 s |
| 0x03F7 | 5 | death: Llama, PackLlama, RidableLlama | llama5.wav | 1.09 s |
| 0x0107 | 4 | idle: CrystalVortex, PoisonElemental, SandVortex | airelem1.wav | 4.86 s |
| 0x0108 | 4 | notice: CrystalVortex, PoisonElemental, SandVortex | airelem2.wav | 4.21 s |
| 0x0109 | 4 | attack: CrystalVortex, PoisonElemental, SandVortex | airelem3.wav | 4.23 s |
| 0x010A | 4 | hurt: CrystalVortex, PoisonElemental, SandVortex | airelem4.wav | 1.15 s |
| 0x0179 | 4 | idle: ElderGazer, Gazer, GazerLarva | gazer1.wav | 1.61 s |
| 0x017A | 4 | notice: ElderGazer, Gazer, GazerLarva | gazer2.wav | 2.67 s |
| 0x017B | 4 | attack: ElderGazer, Gazer, GazerLarva | gazer3.wav | 0.97 s |
| 0x017C | 4 | hurt: ElderGazer, Gazer, GazerLarva | gazer4.wav | 0.87 s |
| 0x017D | 4 | death: ElderGazer, Gazer, GazerLarva | gazer5.wav | 1.94 s |
| 0x01AB | 4 | idle: ArcticOgreLord, BaseTalismanSummon, Ogre | ogre1.wav | 1.5 s |
| 0x01AC | 4 | notice: ArcticOgreLord, BaseTalismanSummon, Ogre | ogre2.wav | 3.38 s |
| 0x01AD | 4 | attack: ArcticOgreLord, BaseTalismanSummon, Ogre | ogre3.wav | 0.57 s |
| 0x01AE | 4 | hurt: ArcticOgreLord, BaseTalismanSummon, Ogre | ogre4.wav | 0.52 s |
| 0x01AF | 4 | death: ArcticOgreLord, BaseTalismanSummon, Ogre | ogre5.wav | 1.34 s |
| 0x01D2 | 4 | idle: DarkWisp, ShadowWisp, ShadowWispFamiliar | wisp1.wav | 2.0 s |
| 0x01D4 | 4 | attack: DarkWisp, ShadowWisp, ShadowWispFamiliar | wisp3.wav | 1.01 s |
| 0x01D5 | 4 | hurt: DarkWisp, ShadowWisp, ShadowWispFamiliar | wisp4.wav | 0.7 s |
| 0x0270 | 4 | idle: DesertOstard, ForestOstard, VampireBat | desertbird1_1.wav | 0.75 s |
| 0x0271 | 4 | notice: DesertOstard, ForestOstard, VampireBat | desertbird1_2.wav | 0.93 s |
| 0x0272 | 4 | attack: DesertOstard, ForestOstard, VampireBat | desertbird1_3.wav | 0.89 s |
| 0x0273 | 4 | hurt: DesertOstard, ForestOstard, VampireBat | desertbird1_4.wav | 1.32 s |
| 0x0274 | 4 | death: DesertOstard, ForestOstard, VampireBat | desertbird1_5.wav | 1.4 s |
| 0x02A7 | 4 | idle: Centaur, Impaler, PlagueBeastLord | centaur1.wav | 0.87 s |
| 0x02A8 | 4 | notice: Centaur, Impaler, PlagueBeastLord | centaur2.wav | 1.0 s |
| 0x02A9 | 4 | attack: Centaur, Impaler, PlagueBeastLord | centaur3.wav | 0.6 s |
| 0x02AA | 4 | hurt: Centaur, Impaler, PlagueBeastLord | centaur4.wav | 0.4 s |
| 0x02AB | 4 | death: Centaur, Impaler, PlagueBeastLord | centaur5.wav | 2.0 s |
| 0x0388 | 4 | idle: BaseTalismanSummon, FrostSpider, GiantBlackWidow | gispidr1.wav | 1.09 s |
| 0x0389 | 4 | notice: BaseTalismanSummon, FrostSpider, GiantBlackWidow | gispidr2.wav | 1.08 s |
| 0x038A | 4 | attack: BaseTalismanSummon, FrostSpider, GiantBlackWidow | gispidr3.wav | 1.0 s |
| 0x038B | 4 | hurt: BaseTalismanSummon, FrostSpider, GiantBlackWidow | gispidr4.wav | 0.42 s |
| 0x038C | 4 | death: BaseTalismanSummon, FrostSpider, GiantBlackWidow | gispidr5.wav | 1.72 s |
| 0x048D | 4 | idle: BoneDemon, PatchworkSkeleton, Skeleton | skletn1.wav | 0.91 s |
| 0x048E | 4 | notice: BoneDemon, PatchworkSkeleton, Skeleton | skletn2.wav | 0.43 s |
| 0x048F | 4 | attack: BoneDemon, PatchworkSkeleton, Skeleton | skletn3.wav | 0.7 s |
| 0x0490 | 4 | hurt: BoneDemon, PatchworkSkeleton, Skeleton | skletn4.wav | 0.68 s |
| 0x0491 | 4 | death: BoneDemon, PatchworkSkeleton, Skeleton | skletn5.wav | 1.22 s |
| 0x0069 | 3 | idle: Cat, DiseasedCat, HellCat | cat1.wav | 0.91 s |
| 0x006A | 3 | notice: Cat, DiseasedCat, HellCat | cat2.wav | 1.06 s |
| 0x006B | 3 | attack: Cat, DiseasedCat, HellCat | cat3.wav | 1.35 s |
| 0x006C | 3 | hurt: Cat, DiseasedCat, HellCat | cat4.wav | 1.04 s |
| 0x006D | 3 | death: Cat, DiseasedCat, HellCat | cat5.wav | 0.77 s |
| 0x00E0 | 3 | idle: DarknightCreeper, GoreFiend, Walrus | walrus1.wav | 1.11 s |
| 0x00E1 | 3 | notice: DarknightCreeper, GoreFiend, Walrus | walrus2.wav | 3.02 s |
| 0x00E2 | 3 | attack: DarknightCreeper, GoreFiend, Walrus | walrus3.wav | 0.9 s |
| 0x00E3 | 3 | hurt: DarknightCreeper, GoreFiend, Walrus | walrus4.wav | 1.2 s |
| 0x00E4 | 3 | death: DarknightCreeper, GoreFiend, Walrus | walrus5.wav | 2.36 s |
| 0x0161 | 3 | notice: Quagmire, SwampTentacle, WhippingVine | corpsr1.wav | 2.1 s |
| 0x0162 | 3 | attack: Quagmire, SwampTentacle, WhippingVine | corpsr3.wav | 1.21 s |
| 0x0163 | 3 | hurt: Quagmire, SwampTentacle, WhippingVine | corpsr4.wav | 0.7 s |
| 0x0164 | 3 | death: Quagmire, SwampTentacle, WhippingVine | corpsr5.wav | 1.52 s |
| 0x01B5 | 3 | idle: Ratman, RatmanArcher, RatmanMage | ratman1.wav | 1.52 s |
| 0x01B6 | 3 | notice: Ratman, RatmanArcher, RatmanMage | ratman2.wav | 1.86 s |
| 0x01B7 | 3 | attack: Ratman, RatmanArcher, RatmanMage | ratman3.wav | 0.77 s |
| 0x01B8 | 3 | hurt: Ratman, RatmanArcher, RatmanMage | ratman4.wav | 0.68 s |
| 0x01B9 | 3 | death: Ratman, RatmanArcher, RatmanMage | ratman5.wav | 1.67 s |
| 0x024D | 3 | idle: Ilhenir, TerathanAvenger, TerathanWarrior | spider_warrior_1.wav | 3.69 s |
| 0x024E | 3 | notice: Ilhenir, TerathanAvenger, TerathanWarrior | spider_warrior_2.wav | 4.67 s |
| 0x024F | 3 | attack: Ilhenir, TerathanAvenger, TerathanWarrior | spider_warrior_3.wav | 1.38 s |
| 0x0250 | 3 | hurt: Ilhenir, TerathanAvenger, TerathanWarrior | spider_warrior_4.wav | 1.63 s |
| 0x0251 | 3 | death: Ilhenir, TerathanAvenger, TerathanWarrior | spider_warrior_5.wav | 3.56 s |
| 0x028F | 3 | idle: AirElemental, KazeKemono, SummonedAirElemental | air01.wav | 5.69 s |
| 0x0290 | 3 | notice: AirElemental, KazeKemono, SummonedAirElemental | air02.wav | 4.44 s |
| 0x0291 | 3 | attack: AirElemental, KazeKemono, SummonedAirElemental | air03.wav | 4.66 s |
| 0x0292 | 3 | hurt: AirElemental, KazeKemono, SummonedAirElemental | air04.wav | 4.55 s |
| 0x0293 | 3 | death: AirElemental, KazeKemono, SummonedAirElemental | air05.wav | 3.62 s |
| 0x0346 | 3 | idle: FireElemental, RaiJu, SummonedFireElemental | fire01.wav | 5.6 s |
| 0x0347 | 3 | notice: FireElemental, RaiJu, SummonedFireElemental | fire02.wav | 3.12 s |
| 0x0348 | 3 | attack: FireElemental, RaiJu, SummonedFireElemental | fire03.wav | 3.48 s |
| 0x0349 | 3 | hurt: FireElemental, RaiJu, SummonedFireElemental | fire04.wav | 2.42 s |
| 0x034A | 3 | death: FireElemental, RaiJu, SummonedFireElemental | fire05.wav | 3.12 s |
| 0x039D | 3 | idle: HeadlessOne, HordeMinionFamiliar, PlagueSpawn | headls1.wav | 0.68 s |
| 0x039E | 3 | notice: HeadlessOne, HordeMinionFamiliar, PlagueSpawn | headls2.wav | 1.05 s |
| 0x039F | 3 | attack: HeadlessOne, HordeMinionFamiliar, PlagueSpawn | headls3.wav | 0.91 s |
| 0x03A0 | 3 | hurt: HeadlessOne, HordeMinionFamiliar, PlagueSpawn | headls4.wav | 0.44 s |
| 0x03A1 | 3 | death: HeadlessOne, HordeMinionFamiliar, PlagueSpawn | headls5.wav | 1.25 s |
| 0x03E9 | 3 | idle: ChaosDaemon, DarkGuardian, Lich | liche1.wav | 1.03 s |
| 0x03EA | 3 | notice: ChaosDaemon, DarkGuardian, Lich | liche2.wav | 1.89 s |
| 0x03EB | 3 | attack: ChaosDaemon, DarkGuardian, Lich | liche3.wav | 1.09 s |
| 0x03EC | 3 | hurt: ChaosDaemon, DarkGuardian, Lich | liche4.wav | 0.39 s |
| 0x03ED | 3 | death: ChaosDaemon, DarkGuardian, Lich | liche5.wav | 1.37 s |
| 0x03EE | 3 | idle: AntLion, BaseTalismanSummon, Seasons | lion1.wav | 1.68 s |
| 0x03EF | 3 | notice: AntLion, BaseTalismanSummon, Seasons | lion2.wav | 2.51 s |
| 0x03F0 | 3 | attack: AntLion, BaseTalismanSummon, Seasons | lion3.wav | 1.51 s |
| 0x03F1 | 3 | hurt: AntLion, BaseTalismanSummon, Seasons | lion4.wav | 0.91 s |
| 0x03F2 | 3 | death: AntLion, BaseTalismanSummon, Seasons | lion5.wav | 1.3 s |
| 0x0451 | 3 | idle: AbysmalHorror, BaseTalismanSummon, Doppleganger | mushroom_men1.wav | 1.18 s |
| 0x0452 | 3 | notice: AbysmalHorror, BaseTalismanSummon, Doppleganger | mushroom_men2.wav | 1.6 s |
| 0x0453 | 3 | attack: AbysmalHorror, BaseTalismanSummon, Doppleganger | mushroom_men3.wav | 0.63 s |
| 0x0454 | 3 | hurt: AbysmalHorror, BaseTalismanSummon, Doppleganger | mushroom_men4.wav | 0.32 s |
| 0x0456 | 3 | death: YomotsuElder, YomotsuPriest, YomotsuWarrior | nergyfld.wav | 1.68 s |
| 0x0467 | 3 | idle: ArcaneFey, Pixie, Silvani | pixie_atk1.wav | 0.56 s |
| 0x0468 | 3 | notice: ArcaneFey, Pixie, Silvani | pixie_cast.wav | 1.13 s |
| 0x0469 | 3 | attack: ArcaneFey, Pixie, Silvani | pixie_die.wav | 1.3 s |
| 0x046A | 3 | hurt: ArcaneFey, Pixie, Silvani | pixie_figt.wav | 1.2 s |
| 0x046B | 3 | death: ArcaneFey, Pixie, Silvani | pixie_gethit.wav | 0.56 s |
| 0x006E | 2 | idle: BaseTalismanSummon, Chicken | chicken1.wav | 0.95 s |
| 0x006F | 2 | notice: BaseTalismanSummon, Chicken | chicken2.wav | 3.52 s |
| 0x0070 | 2 | attack: BaseTalismanSummon, Chicken | chicken3.wav | 0.58 s |
| 0x0071 | 2 | hurt: BaseTalismanSummon, Chicken | chicken4.wav | 0.58 s |
| 0x0072 | 2 | death: BaseTalismanSummon, Chicken | chicken5.wav | 0.64 s |
| 0x0073 | 2 | idle: Cougar, SnowLeopard | cougar1.wav | 1.93 s |
| 0x0074 | 2 | notice: Cougar, SnowLeopard | cougar2.wav | 1.6 s |
| 0x0075 | 2 | attack: Cougar, SnowLeopard | cougar3.wav | 1.37 s |
| 0x0076 | 2 | hurt: Cougar, SnowLeopard | cougar4.wav | 1.22 s |
| 0x0077 | 2 | death: Cougar, SnowLeopard | cougar5.wav | 1.93 s |
| 0x0078 | 2 | idle: BaseTalismanSummon, Cow | cow1.wav | 1.73 s |
| 0x0079 | 2 | notice: BaseTalismanSummon, Cow | cow2.wav | 1.51 s |
| 0x007A | 2 | attack: BaseTalismanSummon, Cow | cow3.wav | 1.53 s |
| 0x007B | 2 | hurt: BaseTalismanSummon, Cow | cow4.wav | 0.9 s |
| 0x007C | 2 | death: BaseTalismanSummon, Cow | cow5.wav | 1.51 s |
| 0x0099 | 2 | idle: Goat, MountainGoat | goat1.wav | 1.38 s |
| 0x009A | 2 | notice: Goat, MountainGoat | goat2.wav | 0.8 s |
| 0x009B | 2 | attack: Goat, MountainGoat | goat3.wav | 1.03 s |
| 0x009C | 2 | hurt: Goat, MountainGoat | goat4.wav | 1.78 s |
| 0x009D | 2 | death: Goat, MountainGoat | goat5.wav | 1.19 s |
| 0x009E | 2 | idle: Gorilla, PlagueSpawn | gorilla1.wav | 1.68 s |
| 0x009F | 2 | notice: Gorilla, PlagueSpawn | gorilla2.wav | 1.22 s |
| 0x00A0 | 2 | attack: Gorilla, PlagueSpawn | gorilla3.wav | 2.06 s |
| 0x00A1 | 2 | hurt: Gorilla, PlagueSpawn | gorilla4.wav | 1.03 s |
| 0x00A2 | 2 | death: Gorilla, PlagueSpawn | gorilla5.wav | 1.64 s |
| 0x00C4 | 2 | idle: Boar, Pig | pig1.wav | 1.27 s |
| 0x00C5 | 2 | notice: Boar, Pig | pig2.wav | 1.21 s |
| 0x00C6 | 2 | attack: Boar, Pig | pig3.wav | 2.36 s |
| 0x00C7 | 2 | hurt: Boar, Pig | pig4.wav | 2.84 s |
| 0x00C8 | 2 | death: Boar, Pig | pig5.wav | 3.14 s |
| 0x00CC | 2 | idle: Rat, SewerRat | rat1.wav | 0.71 s |
| 0x00CD | 2 | notice: Rat, SewerRat | rat2.wav | 1.05 s |
| 0x00CE | 2 | attack: Rat, SewerRat | rat3.wav | 1.61 s |
| 0x00CF | 2 | hurt: Rat, SewerRat | rat4.wav | 0.79 s |
| 0x00D0 | 2 | death: Rat, SewerRat | rat5.wav | 1.6 s |
| 0x00D6 | 2 | idle: BaseTalismanSummon, Sheep | sheep1.wav | 1.03 s |
| 0x00D7 | 2 | notice: BaseTalismanSummon, Sheep | sheep2.wav | 1.13 s |
| 0x00D8 | 2 | attack: BaseTalismanSummon, Sheep | sheep3.wav | 1.47 s |
| 0x00D9 | 2 | hurt: BaseTalismanSummon, Sheep | sheep4.wav | 0.75 s |
| 0x00DA | 2 | death: BaseTalismanSummon, Sheep | sheep5.wav | 1.38 s |
| 0x0192 | 2 | idle: Harpy, StoneHarpy | harpy1.wav | 1.85 s |
| 0x0193 | 2 | notice: Harpy, StoneHarpy | harpy2.wav | 1.67 s |
| 0x0194 | 2 | attack: Harpy, StoneHarpy | harpy3.wav | 1.28 s |
| 0x0195 | 2 | hurt: Harpy, StoneHarpy | harpy4.wav | 1.15 s |
| 0x0196 | 2 | death: Harpy, StoneHarpy | harpy5.wav | 1.09 s |
| 0x019D | 2 | notice: AncientLich, LichLord | liche2.wav | 3.83 s |
| 0x019E | 2 | attack: AncientLich, LichLord | liche3.wav | 0.78 s |
| 0x019F | 2 | hurt: AncientLich, LichLord | liche4.wav | 0.71 s |
| 0x01A0 | 2 | death: AncientLich, LichLord | liche5.wav | 2.43 s |
| 0x01A1 | 2 | idle: Lizardman, mentor | lzrdmn1.wav | 1.52 s |
| 0x01A2 | 2 | notice: Lizardman, mentor | lzrdmn2.wav | 2.08 s |
| 0x01A3 | 2 | attack: Lizardman, mentor | lzrdmn3.wav | 0.64 s |
| 0x01A4 | 2 | hurt: Lizardman, mentor | lzrdmn4.wav | 0.7 s |
| 0x01A5 | 2 | death: Lizardman, mentor | lzrdmn5.wav | 1.81 s |
| 0x01BF | 2 | idle: DeepSeaSerpent, SeaSerpent | seaserp1.wav | 3.94 s |
| 0x01C0 | 2 | notice: DeepSeaSerpent, SeaSerpent | seaserp3.wav | 1.48 s |
| 0x01C1 | 2 | attack: DeepSeaSerpent, SeaSerpent | seaserp4.wav | 1.37 s |
| 0x01C2 | 2 | hurt: DeepSeaSerpent, SeaSerpent | seaserp5.wav | 4.62 s |
| 0x01CD | 2 | idle: FrostTroll, Troll | troll1.wav | 2.0 s |
| 0x01CE | 2 | notice: FrostTroll, Troll | troll2.wav | 2.39 s |
| 0x01CF | 2 | attack: FrostTroll, Troll | troll3.wav | 0.87 s |
| 0x01D0 | 2 | hurt: FrostTroll, Troll | troll4.wav | 0.5 s |
| 0x01D1 | 2 | death: FrostTroll, Troll | troll5.wav | 1.5 s |
| 0x0266 | 2 | idle: BaseTalismanSummon, BullFrog | frog_big_1.wav | 0.78 s |
| 0x0267 | 2 | notice: BaseTalismanSummon, BullFrog | frog_big_2.wav | 1.29 s |
| 0x0268 | 2 | attack: BaseTalismanSummon, BullFrog | frog_big_3.wav | 1.32 s |
| 0x0269 | 2 | hurt: BaseTalismanSummon, BullFrog | frog_big_4.wav | 1.42 s |
| 0x026A | 2 | death: BaseTalismanSummon, BullFrog | frog_big_5.wav | 1.3 s |
| 0x027A | 2 | idle: OphidianKnight, OphidianWarrior | snake_warrior_1.wav | 1.97 s |
| 0x027B | 2 | notice: OphidianKnight, OphidianWarrior | snake_warrior_2.wav | 3.42 s |
| 0x027C | 2 | attack: OphidianKnight, OphidianWarrior | snake_warrior_3.wav | 2.25 s |
| 0x027D | 2 | hurt: OphidianKnight, OphidianWarrior | snake_warrior_4.wav | 2.32 s |
| 0x027E | 2 | death: OphidianKnight, OphidianWarrior | snake_warrior_5.wav | 3.95 s |
| 0x027F | 2 | idle: OphidianArchmage, OphidianMage | snake_mage_1.wav | 2.88 s |
| 0x0280 | 2 | notice: OphidianArchmage, OphidianMage | snake_mage_2.wav | 5.22 s |
| 0x0281 | 2 | attack: OphidianArchmage, OphidianMage | snake_mage_3.wav | 1.35 s |
| 0x0282 | 2 | hurt: OphidianArchmage, OphidianMage | snake_mage_4.wav | 2.26 s |
| 0x0283 | 2 | death: OphidianArchmage, OphidianMage | snake_mage_5.wav | 3.62 s |
| 0x02AC | 2 | idle: Corpser, FleshGolem | corpsr1.wav | 1.02 s |
| 0x02AD | 2 | notice: Corpser, FleshGolem | corpsr2.wav | 1.12 s |
| 0x02AE | 2 | attack: Corpser, FleshGolem | corpsr3.wav | 0.59 s |
| 0x02AF | 2 | hurt: Corpser, FleshGolem | corpsr4.wav | 0.57 s |
| 0x02B0 | 2 | death: Corpser, FleshGolem | corpsr5.wav | 1.39 s |
| 0x02EF | 2 | notice: Eagle, EnragedRabbit | eagle2.wav | 1.18 s |
| 0x02F0 | 2 | attack: Eagle, EnragedRabbit | eagle3.wav | 0.5 s |
| 0x02F1 | 2 | hurt: Eagle, EnragedRabbit | eagle4.wav | 0.27 s |
| 0x02F2 | 2 | death: Eagle, EnragedRabbit | eagle5.wav | 0.5 s |
| 0x0300 | 2 | idle: Efreet, Moloch | exodus1.wav | 1.89 s |
| 0x0301 | 2 | notice: Efreet, Moloch | exodus2.wav | 2.69 s |
| 0x0302 | 2 | attack: Efreet, Moloch | exodus3.wav | 1.17 s |
| 0x0303 | 2 | hurt: Efreet, Moloch | exodus4.wav | 0.92 s |
| 0x0304 | 2 | death: Efreet, Moloch | exodus5.wav | 1.12 s |
| 0x0462 | 2 | idle: BaseTalismanSummon, Panther | panther1.wav | 1.55 s |
| 0x0463 | 2 | notice: BaseTalismanSummon, Panther | panther2.wav | 2.48 s |
| 0x0464 | 2 | attack: BaseTalismanSummon, Panther | panther3.wav | 0.85 s |
| 0x0465 | 2 | hurt: BaseTalismanSummon, Panther | panther4.wav | 0.98 s |
| 0x0466 | 2 | death: BaseTalismanSummon, Panther | panther5.wav | 2.17 s |
| 0x047D | 2 | idle: ArcaneDaemon, CrystalDaemon | shadowlord1.wav | 1.55 s |
| 0x047E | 2 | notice: ArcaneDaemon, CrystalDaemon | shadowlord2.wav | 1.29 s |
| 0x047F | 2 | attack: ArcaneDaemon, CrystalDaemon | shadowlord3.wav | 0.97 s |
| 0x0480 | 2 | hurt: ArcaneDaemon, CrystalDaemon | shadowlord4.wav | 0.64 s |
| 0x0481 | 2 | death: ArcaneDaemon, CrystalDaemon | shadowlord5.wav | 2.03 s |
| 0x04B0 | 2 | idle: Semidar, Succubus | succubus1.wav | 2.2 s |
| 0x04B2 | 2 | attack: Semidar, Succubus | succubus3.wav | 2.6 s |
| 0x04B3 | 2 | hurt: Semidar, Succubus | succubus4.wav | 1.57 s |
| 0x04B4 | 2 | death: Semidar, Succubus | succubus5.wav | 2.83 s |
| 0x001B | 1 | idle: Bird | bird05.wav | 0.59 s |
| 0x001C | 1 | notice: Bird | bird06.wav | 1.14 s |
| 0x001D | 1 | attack: Bird | bird07.wav | 0.29 s |
| 0x001E | 1 | hurt: Bird | bird08.wav | 0.48 s |
| 0x001F | 1 | death: Bird | bird09.wav | 0.86 s |
| 0x005A | 1 | idle: LavaLizard | aligatr1.wav | 3.43 s |
| 0x005B | 1 | notice: LavaLizard | aligatr2.wav | 3.41 s |
| 0x005D | 1 | hurt: LavaLizard | aligatr4.wav | 2.18 s |
| 0x005E | 1 | death: LavaLizard | aligatr5.wav | 3.34 s |
| 0x0064 | 1 | idle: Bull | bull1.wav | 1.53 s |
| 0x0065 | 1 | notice: Bull | bull2.wav | 1.66 s |
| 0x0066 | 1 | attack: Bull | bull3.wav | 0.94 s |
| 0x0067 | 1 | hurt: Bull | bull4.wav | 0.84 s |
| 0x0068 | 1 | death: Bull | bull5.wav | 1.88 s |
| 0x0082 | 1 | idle: BaseTalismanSummon | deer3.wav | 3.04 s |
| 0x0083 | 1 | notice: BaseTalismanSummon | deer4.wav | 0.9 s |
| 0x0084 | 1 | attack: BaseTalismanSummon | deer5.wav | 1.34 s |
| 0x0085 | 1 | hurt: BaseTalismanSummon | dog1.wav | 0.58 s |
| 0x0086 | 1 | death: BaseTalismanSummon | dog2.wav | 0.91 s |
| 0x0087 | 1 | attack: Dog | dog3.wav | 1.46 s |
| 0x0088 | 1 | hurt: Dog | dog4.wav | 0.58 s |
| 0x0089 | 1 | death: Dog | dog5.wav | 1.36 s |
| 0x008A | 1 | idle: Dolphin | dolphin1.wav | 0.94 s |
| 0x008B | 1 | notice: Dolphin | dolphin2.wav | 1.52 s |
| 0x008C | 1 | attack: Dolphin | dolphin3.wav | 1.49 s |
| 0x008D | 1 | hurt: Dolphin | dolphin4.wav | 0.86 s |
| 0x008E | 1 | death: Dolphin | dolphin5.wav | 1.81 s |
| 0x008F | 1 | idle: Phoenix | eagle1.wav | 1.63 s |
| 0x0090 | 1 | notice: Phoenix | eagle2.wav | 1.4 s |
| 0x0091 | 1 | attack: Phoenix | eagle3.wav | 0.85 s |
| 0x0092 | 1 | hurt: Phoenix | eagle4.wav | 1.33 s |
| 0x0093 | 1 | death: Phoenix | eagle5.wav | 2.41 s |
| 0x00BA | 1 | idle: PredatorHellCat | panther1.wav | 2.07 s |
| 0x00BB | 1 | notice: PredatorHellCat | panther2.wav | 2.48 s |
| 0x00BC | 1 | attack: PredatorHellCat | panther3.wav | 1.03 s |
| 0x00BD | 1 | hurt: PredatorHellCat | panther4.wav | 1.74 s |
| 0x00BE | 1 | death: PredatorHellCat | panther5.wav | 2.66 s |
| 0x00BF | 1 | idle: Bird | parrot1.wav | 1.61 s |
| 0x00C0 | 1 | notice: Bird | parrot2.wav | 1.3 s |
| 0x00C1 | 1 | attack: Bird | parrot3.wav | 2.18 s |
| 0x00C2 | 1 | hurt: Bird | parrot4.wav | 0.52 s |
| 0x00C3 | 1 | death: Bird | parrot5.wav | 0.81 s |
| 0x00C9 | 1 | idle: BaseTalismanSummon | rabbit3.wav | 1.14 s |
| 0x00CA | 1 | notice: BaseTalismanSummon | rabbit4.wav | 1.7 s |
| 0x00CB | 1 | attack: BaseTalismanSummon | rabbit5.wav | 0.89 s |
| 0x016F | 1 | idle: Ettin | ettin1.wav | 1.02 s |
| 0x0170 | 1 | notice: Ettin | ettin2.wav | 2.04 s |
| 0x0171 | 1 | attack: Ettin | ettin3.wav | 0.67 s |
| 0x0172 | 1 | hurt: Ettin | ettin4.wav | 0.53 s |
| 0x0173 | 1 | death: Ettin | ettin5.wav | 1.36 s |
| 0x0183 | 1 | idle: Mephitis | gispidr1.wav | 4.27 s |
| 0x0184 | 1 | notice: Mephitis | gispidr2.wav | 2.2 s |
| 0x0185 | 1 | attack: Mephitis | gispidr3.wav | 0.96 s |
| 0x0186 | 1 | hurt: Mephitis | gispidr4.wav | 1.09 s |
| 0x0187 | 1 | death: Mephitis | gispidr5.wav | 2.99 s |
| 0x0188 | 1 | idle: GiantRat | grat1.wav | 1.35 s |
| 0x0189 | 1 | notice: GiantRat | grat2.wav | 1.52 s |
| 0x018B | 1 | hurt: GiantRat | grat4.wav | 0.67 s |
| 0x018C | 1 | death: GiantRat | grat5.wav | 0.95 s |
| 0x018D | 1 | idle: Scorpion | gscorp1.wav | 1.96 s |
| 0x018E | 1 | notice: Scorpion | gscorp2.wav | 1.55 s |
| 0x018F | 1 | attack: Scorpion | gscorp3.wav | 0.93 s |
| 0x0190 | 1 | hurt: Scorpion | gscorp4.wav | 0.71 s |
| 0x0191 | 1 | death: Scorpion | gscorp5.wav | 2.18 s |
| 0x01BD | 1 | hurt: Reaper | reaper4.wav | 0.84 s |
| 0x01BE | 1 | death: Reaper | reaper5.wav | 1.86 s |
| 0x0252 | 1 | idle: TerathanDrone | spider_drone_1.wav | 0.9 s |
| 0x0253 | 1 | notice: TerathanDrone | spider_drone_2.wav | 3.78 s |
| 0x0254 | 1 | attack: TerathanDrone | spider_drone_3.wav | 0.6 s |
| 0x0255 | 1 | hurt: TerathanDrone | spider_drone_4.wav | 1.41 s |
| 0x0256 | 1 | death: TerathanDrone | spider_drone_5.wav | 4.46 s |
| 0x0257 | 1 | idle: TerathanMatriarch | spider_queen_1.wav | 1.01 s |
| 0x0259 | 1 | attack: TerathanMatriarch | spider_queen_3.wav | 1.47 s |
| 0x025A | 1 | hurt: TerathanMatriarch | spider_queen_4.wav | 1.07 s |
| 0x025B | 1 | death: TerathanMatriarch | spider_queen_5.wav | 4.32 s |
| 0x025C | 1 | idle: Cyclops | cyclops_1.wav | 1.7 s |
| 0x025D | 1 | notice: Cyclops | cyclops_2.wav | 2.36 s |
| 0x025E | 1 | attack: Cyclops | cyclops_3.wav | 0.96 s |
| 0x025F | 1 | hurt: Cyclops | cyclops_4.wav | 1.72 s |
| 0x0260 | 1 | death: Cyclops | cyclops_5.wav | 3.16 s |
| 0x0261 | 1 | idle: Titan | cyclops_boss_1.wav | 1.72 s |
| 0x0262 | 1 | notice: Titan | cyclops_boss_2.wav | 2.35 s |
| 0x0263 | 1 | attack: Titan | cyclops_boss_3.wav | 3.19 s |
| 0x0264 | 1 | hurt: Titan | cyclops_boss_4.wav | 2.53 s |
| 0x0265 | 1 | death: Titan | cyclops_boss_5.wav | 3.77 s |
| 0x026B | 1 | idle: GiantToad | frog_small_1.wav | 0.91 s |
| 0x026C | 1 | notice: GiantToad | frog_small_2.wav | 1.34 s |
| 0x026D | 1 | attack: GiantToad | frog_small_3.wav | 1.02 s |
| 0x026E | 1 | hurt: GiantToad | frog_small_4.wav | 1.45 s |
| 0x026F | 1 | death: GiantToad | frog_small_5.wav | 1.29 s |
| 0x0275 | 1 | idle: FrenziedOstard | desertbird2_1.wav | 1.84 s |
| 0x0276 | 1 | notice: FrenziedOstard | desertbird2_2.wav | 1.83 s |
| 0x0277 | 1 | attack: FrenziedOstard | desertbird2_3.wav | 1.31 s |
| 0x0278 | 1 | hurt: FrenziedOstard | desertbird2_4.wav | 1.23 s |
| 0x0279 | 1 | death: FrenziedOstard | desertbird2_5.wav | 2.0 s |
| 0x0284 | 1 | idle: OphidianMatriarch | snake_queen_1.wav | 3.16 s |
| 0x0285 | 1 | notice: OphidianMatriarch | snake_queen_2.wav | 3.25 s |
| 0x0286 | 1 | attack: OphidianMatriarch | snake_queen_3.wav | 1.94 s |
| 0x0287 | 1 | hurt: OphidianMatriarch | snake_queen_4.wav | 2.69 s |
| 0x0288 | 1 | death: OphidianMatriarch | snake_queen_5.wav | 3.12 s |
| 0x0294 | 1 | idle: Alligator | aligatr1.wav | 3.15 s |
| 0x0295 | 1 | notice: Alligator | aligatr2.wav | 2.47 s |
| 0x0296 | 1 | attack: Alligator | aligatr3.wav | 0.88 s |
| 0x0297 | 1 | hurt: Alligator | aligatr4.wav | 0.86 s |
| 0x0298 | 1 | death: Alligator | aligatr5.wav | 2.2 s |
| 0x0372 | 1 | idle: FanDancer | genie1_b.wav | 1.47 s |
| 0x0373 | 1 | notice: FanDancer | genie2.wav | 1.52 s |
| 0x0374 | 1 | attack: FanDancer | genie3.wav | 0.75 s |
| 0x0375 | 1 | hurt: FanDancer | genie4.wav | 0.87 s |
| 0x0376 | 1 | death: FanDancer | genie5.wav | 1.58 s |
| 0x0382 | 1 | idle: MoundOfMaggots | giant_snail1.wav | 1.05 s |
| 0x0383 | 1 | notice: MoundOfMaggots | giant_snail2.wav | 1.36 s |
| 0x0384 | 1 | attack: MoundOfMaggots | giant_snail3.wav | 0.9 s |
| 0x0385 | 1 | hurt: MoundOfMaggots | giant_snail4.wav | 0.64 s |
| 0x0386 | 1 | death: MoundOfMaggots | giant_snail5.wav | 0.68 s |
| 0x03C5 | 1 | idle: Kirin | kirin1.wav | 2.45 s |
| 0x03C6 | 1 | notice: Kirin | kirin2.wav | 2.47 s |
| 0x03C7 | 1 | attack: Kirin | kirin3.wav | 2.0 s |
| 0x03C8 | 1 | hurt: Kirin | kirin4.wav | 1.29 s |
| 0x03C9 | 1 | death: Kirin | kirin5.wav | 2.14 s |
| 0x0488 | 1 | idle: SkeletalDragon | skeletaldragon1.wav | 1.7 s |
| 0x0489 | 1 | notice: SkeletalDragon | skeletaldragon2.wav | 2.18 s |
| 0x048A | 1 | attack: SkeletalDragon | skeletaldragon3.wav | 1.78 s |
| 0x048B | 1 | hurt: SkeletalDragon | skeletaldragon4.wav | 1.52 s |
| 0x048C | 1 | death: SkeletalDragon | skeletaldragon5.wav | 1.19 s |
| 0x0492 | 1 | idle: DreadSpider | spidrd1.wav | 2.05 s |
| 0x0493 | 1 | notice: DreadSpider | spidrd2.wav | 0.6 s |
| 0x0494 | 1 | attack: DreadSpider | spidrd3.wav | 0.89 s |
| 0x0495 | 1 | hurt: DreadSpider | spidrd4.wav | 0.28 s |
| 0x0496 | 1 | death: DreadSpider | spidrd5.wav | 1.31 s |
| 0x04BC | 1 | idle: Unicorn | unicorn1.wav | 1.22 s |
| 0x04BD | 1 | notice: Unicorn | unicorn2.wav | 1.57 s |
| 0x04BE | 1 | attack: Unicorn | unicorn3.wav | 2.43 s |
| 0x04BF | 1 | hurt: Unicorn | unicorn4.wav | 1.32 s |
| 0x04C0 | 1 | death: Unicorn | unicorn5.wav | 2.07 s |
| 0x04D7 | 1 | idle: Crane | crane_sfxhit.wav | 0.38 s |
| 0x04D8 | 1 | notice: Crane | crane_sfxidle.wav | 0.82 s |
| 0x04D9 | 1 | attack: Crane | crane_sfxnotice.wav | 0.35 s |
| 0x04DA | 1 | hurt: Crane | crane_sfxwashit.wav | 0.41 s |
| 0x04DB | 1 | death: Crane | kitsune_tsuki_sfxdie.wav | 0.99 s |
| 0x04DD | 1 | idle: BaseTalismanSummon | kitsune_tsuki_sfxidle.wav | 2.38 s |
| 0x04DE | 1 | notice: BaseTalismanSummon | kitsune_tsuki_sfxnotice.wav | 1.5 s |
| 0x04DF | 1 | attack: BaseTalismanSummon | kitsune_tsuki_sfxwashit.wav | 0.8 s |
| 0x04E0 | 1 | hurt: BaseTalismanSummon | oni_sfxdie.wav | 2.61 s |
| 0x04E1 | 1 | death: BaseTalismanSummon | oni_sfxhit.wav | 1.29 s |
| 0x056B | 1 | idle: CorporealBrume | corporealbrume_sfxwashit.wav | 1.48 s |
| 0x056C | 1 | notice: CorporealBrume | fetidessence_sfxwashit.wav | 1.66 s |
| 0x056D | 1 | attack: CorporealBrume | hydra_special1.wav | 2.0 s |
| 0x056E | 1 | hurt: CorporealBrume | mantraeffervescence_sfxwashit.wav | 1.51 s |
| 0x056F | 1 | death: CorporealBrume | paroxysmus_sfxdie.wav | 2.58 s |
| 0x0570 | 1 | attack: MantraEffervescence | paroxysmus_sfxhit.wav | 0.53 s |
| 0x0571 | 1 | hurt: MantraEffervescence | paroxysmus_sfxidle.wav | 2.41 s |
| 0x0572 | 1 | death: MantraEffervescence | paroxysmus_sfxnotice.wav | 1.29 s |
| 0x057B | 1 | idle: MLDryad | dryad_sfxhit.wav | 0.51 s |
| 0x057C | 1 | notice: MLDryad | dryad_sfxidle.wav | 0.69 s |
| 0x057D | 1 | attack: MLDryad | dryad_sfxnotice.wav | 0.39 s |
| 0x057E | 1 | hurt: MLDryad | dryad_sfxwashit.wav | 0.5 s |
| 0x057F | 1 | death: MLDryad | interredgrizzle_sfxdie.wav | 1.05 s |
| 0x0586 | 1 | idle: Satyr | satyr_sfxhit.wav | 0.27 s |
| 0x0587 | 1 | notice: Satyr | satyr_sfxidle.wav | 1.63 s |
| 0x0588 | 1 | attack: Satyr | satyr_sfxnotice.wav | 0.31 s |
| 0x0589 | 1 | hurt: Satyr | satyr_sfxwashit.wav | 0.28 s |
| 0x059F | 1 | idle: Troglodyte | troglodyte_sfxidle.wav | 2.08 s |
| 0x05A0 | 1 | notice: Troglodyte | troglodyte_sfxnotice.wav | 0.34 s |
| 0x05A1 | 1 | attack: Troglodyte | troglodyte_sfxwashit.wav | 0.49 s |
| 0x05A2 | 1 | hurt: Troglodyte | aquarium_deadfish.wav | 0.53 s |
| 0x05A3 | 1 | death: Troglodyte | aquarium_rewards.wav | 2.18 s |

## Round E: 60 sounds (everything else the code plays)

| Sound | Uses | Where / what | EA name | Length |
|---|---|---|---|---|
| 0x0243 | 7 | KronusScroll, PowerScroll, SoulStone | mystery1.wav | 6.48 s |
| 0x0209 | 6 | Ethic, Faction, GemOfEmpowerment | massdisp.wav | 2.94 s |
| 0x0106 | 5 | GreenThorns | sfx22_l.wav | 10.2 s |
| 0x021F | 5 | GreenThorns | crumble1.wav | 5.38 s |
| 0x0222 | 5 | GreenThorns | crumble4.wav | 6.49 s |
| 0x0020 | 4 | Grizelda, PlagueBeastOrgans | bubl01_l.wav | 4.92 s |
| 0x012D | 4 | GreenThorns | feet13a.wav | 0.59 s |
| 0x05B6 | 4 | BaseObjective, ShardAchievements, StarterQuest | quest_update.wav | 1.97 s |
| 0x011D | 3 | Cannon, OrcBomber | exp05.wav | 2.3 s |
| 0x03E8 | 3 | LeverPuzzleController, LeverPuzzleItems, RaiseSwitch | lever05.wav | 0.51 s |
| 0x0021 | 2 | PlagueBeastLord, PlagueBeastOrgans | bubl02_l.wav | 4.46 s |
| 0x0032 | 2 | BaseVendor | dropgem1.wav | 0.72 s |
| 0x02E6 | 2 | RaffleStone, TithingGump | dropmny3.wav | 0.6 s |
| 0x03BE | 2 | SEDecorationArtifacts, WallTorch | igntorch.wav | 1.82 s |
| 0x041B | 2 | Grizelda, Naturalist | m_applaud.wav | 1.46 s |
| 0x0025 | 1 | PlagueBeastBlood | splash01.wav | 1.31 s |
| 0x0037 | 1 | BaseVendor | dropmny3.wav | 1.81 s |
| 0x003B | 1 | OrangePetals | eat03.wav | 2.46 s |
| 0x0042 | 1 | Aquarium | hamer01.wav | 0.28 s |
| 0x0047 | 1 | SEDecorationArtifacts | igntorch.wav | 0.58 s |
| 0x0048 | 1 | OrganizeMe | leather1.wav | 1.51 s |
| 0x0050 | 1 | PlagueBeastOrgans | swallow2.wav | 0.6 s |
| 0x0054 | 1 | PuzzleChest | torch01.wav | 3.73 s |
| 0x00EE | 1 | ColossalBlow | portclos.wav | 0.89 s |
| 0x00FF | 1 | HornOfRetreat | sfx14_l.wav | 5.17 s |
| 0x0100 | 1 | GainSkillObjective | sfx15.wav | 3.46 s |
| 0x0103 | 1 | PlagueBeastLord | sfx18_l.wav | 6.18 s |
| 0x011F | 1 | PlagueBeastHeart | bigfoot1.wav | 1.21 s |
| 0x0120 | 1 | PlagueBeastHeart | bigfoot2.wav | 1.31 s |
| 0x0145 | 1 | SnowTarget | hit17.wav | 0.34 s |
| 0x0199 | 1 | PlagueBeastVein | headls3.wav | 0.86 s |
| 0x01B0 | 1 | InhumanSpeech | orc1.wav | 0.99 s |
| 0x01DE | 1 | PoisonGasAreaAttack | hiss_l.wav | 3.69 s |
| 0x021C | 1 | SawTrap | blade05.wav | 2.41 s |
| 0x0228 | 1 | Commands | mushrm01.wav | 1.64 s |
| 0x022C | 1 | SpikeTrap | spike02.wav | 1.06 s |
| 0x02B1 | 1 | ArcheryButteAddon | crossbow.wav | 0.49 s |
| 0x02C8 | 1 | ShadowKnight | dragon_red_atk2.wav | 1.03 s |
| 0x02E5 | 1 | RaffleStone | dropmny2.wav | 0.6 s |
| 0x02F3 | 1 | Rikktor | earthquake.wav | 1.12 s |
| 0x0306 | 1 | MushroomTrap | exp02.wav | 1.89 s |
| 0x030B | 1 | Objectives | f_ahha.wav | 0.57 s |
| 0x032E | 1 | SacrificialAltar | f_scream.wav | 0.77 s |
| 0x033B | 1 | TreasureMap | feet_grvl_a.wav | 0.39 s |
| 0x0359 | 1 | StoneFaceTrap | flame05.wav | 1.06 s |
| 0x037D | 1 | Revenant | ghost2_3.wav | 2.37 s |
| 0x038D | 1 | GemOfEmpowerment | glasbrk1.wav | 1.62 s |
| 0x0419 | 1 | Objectives | m_ah.wav | 0.71 s |
| 0x041F | 1 | Naturalist | m_clear_throat.wav | 0.61 s |
| 0x0420 | 1 | Grizelda | m_cough.wav | 1.48 s |
| 0x042C | 1 | Blackheart | m_growl.wav | 1.23 s |
| 0x042F | 1 | Naturalist | m_huh.wav | 0.45 s |
| 0x0431 | 1 | StudyOfSolenQuest | m_laugh.wav | 1.51 s |
| 0x0448 | 1 | Naturalist | m_yawn.wav | 1.35 s |
| 0x0449 | 1 | Naturalist | m_yea.wav | 0.7 s |
| 0x04CF | 1 | SandVortex | exp05b.wav | 2.4 s |
| 0x0569 | 1 | AwesomeDisturbingPortrait | howl.wav | 7.0 s |
| 0x0584 | 1 | Ilhenir | interredgrizzle_special1.wav | 2.0 s |
| 0x05A4 | 1 | Aquarium | aquarium_use.wav | 1.33 s |
| 0x05B4 | 1 | StoryQuests | quest_accept.wav | 1.91 s |
