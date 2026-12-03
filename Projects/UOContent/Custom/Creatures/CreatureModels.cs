using System;
using System.Collections.Generic;
using Server.Mobiles;

namespace Server.Custom.Creatures;

/// <summary>
/// Shard custom: creature reskins. Common creatures switch to the shard's own art (tools/animforge/models)
/// as soon as that model is built: the server's body table then lists the body, and every creature of
/// that type takes it when it spawns (and existing ones when the server starts). Creatures whose art isn't
/// built yet keep their normal look, so the table can list the whole batch in advance.
/// Turn off with shard.creatures.reskins = false (no further creatures are changed).
/// </summary>
public static class CreatureModels
{
    public static bool Enabled => ServerConfiguration.GetSetting("shard.creatures.reskins", true);

    // Hirelings look like out-of-work townsfolk who suit the job: a random pick from these vendor models
    // (every colour variant). Fighters look like smiths and warriors, mages like mages and scribes, and so on.
    private static readonly int[] _fighters = { 1184, 1185, 1186, 1103, 1104, 1105, 1106, 1107, 1108, 1076, 1077, 1078 }; // warrior GM, armorer, weaponsmith, blacksmith
    private static readonly int[] _mages = { 1079, 1080, 1081, 1085, 1086, 1087, 1172, 1173, 1174 };                     // mage, alchemist, scribe
    private static readonly int[] _rangers = { 1175, 1176, 1177, 1166, 1167, 1168, 1142, 1143, 1144 };                  // bowyer, tanner, animal trainer
    private static readonly int[] _thieves = { 1190, 1191, 1192, 1118, 1119, 1120, 1160, 1161, 1162 };                  // thief GM, cobbler, tinker
    private static readonly int[] _bards = { 1181, 1182, 1183, 1133, 1134, 1135 };                                       // bard, waiter
    private static readonly int[] _sailors = { 1121, 1122, 1123, 1145, 1146, 1147 };                                     // fisherman, shipwright
    private static readonly int[] _craftsmen =
    {
        1082, 1083, 1084, 1124, 1125, 1126, 1151, 1152, 1153, 1157, 1158, 1159, 1163, 1164, 1165, 1178, 1179, 1180,
        1187, 1188, 1189 // tailor, butcher, carpenter, mapmaker, jeweler, farmer, miner
    };

    // Other townsfolk the same way.
    private static readonly int[] _wealthy = { 1109, 1110, 1111, 1112, 1113, 1114, 1163, 1164, 1165, 1100, 1101, 1102, 1169, 1170, 1171 }; // banker, minter, jeweler, innkeeper, hairstylist
    private static readonly int[] _traders = { 1115, 1116, 1117, 1163, 1164, 1165 };                                                    // provisioner, jeweler
    private static readonly int[] _commoners = { 1178, 1179, 1180, 1124, 1125, 1126, 1139, 1140, 1141, 1136, 1137, 1138 };              // farmer, butcher, baker, cook
    private static readonly int[] _artists = { 1172, 1173, 1174, 1157, 1158, 1159, 1169, 1170, 1171 };                                  // scribe, mapmaker, hairstylist
    private static readonly int[] _elves = { 1148, 1149, 1150, 1181, 1182, 1183, 1085, 1086, 1087 };                                    // herbalist, bard, alchemist
    private static readonly int[] _outdoorsfolk = { 1166, 1167, 1168, 1142, 1143, 1144, 1148, 1149, 1150 };                             // tanner, animal trainer, herbalist
    private static readonly int[] _adventurers = { 1175, 1176, 1177, 1184, 1185, 1186, 1106, 1107, 1108 };                              // bowyer, warrior GM, weaponsmith

    // Reskin batch 1 (see "Monster Reskins.md"): monsters 1198-1214, wildlife 1215-1224.
    private static readonly Dictionary<Type, int[]> _bodies = new()
    {
        [typeof(HireFighter)] = new[] { 1960 }, // Mixamo prebuilt (3D)
        [typeof(HirePaladin)] = new[] { 1894 },   // Mixamo paladin (3D)
        [typeof(HireMage)] = _mages,
        [typeof(HireRanger)] = new[] { 1895 },    // Mixamo Erika (3D)
        [typeof(HireRangerArcher)] = new[] { 1895 },
        [typeof(HireThief)] = _thieves,
        [typeof(HireBard)] = _bards,
        [typeof(HireBardArcher)] = _bards,
        [typeof(HireSailor)] = _sailors,
        [typeof(HireBeggar)] = _craftsmen,

        // Townsfolk
        [typeof(OrderGuard)] = _fighters,
        [typeof(ChaosGuard)] = _fighters,
        [typeof(Protector)] = new[] { 1961 }, // Mixamo prebuilt (3D)
        [typeof(KhaldunZealot)] = _fighters,
        [typeof(GrimmochDrummel)] = _fighters,
        [typeof(MorgBergen)] = _fighters,
        [typeof(EscortableMage)] = _mages,
        [typeof(KhaldunSummoner)] = _mages,
        [typeof(GolemController)] = _mages,
        [typeof(LysanderGathenwale)] = _mages,
        [typeof(SeekerOfAdventure)] = _adventurers,
        [typeof(TavaraSewel)] = _adventurers,
        [typeof(Brigand)] = new[] { 1956 },      // Mixamo prebuilt brigand (3D)
        [typeof(Cursed)] = new[] { 1957 }, // Mixamo prebuilt (3D)
        [typeof(Noble)] = _wealthy,
        [typeof(BrideGroom)] = _wealthy,
        [typeof(Merchant)] = _traders,
        [typeof(Peasant)] = _commoners,
        [typeof(Artist)] = _artists,
        [typeof(HarborMaster)] = _sailors,
        [typeof(Server.Engines.MLQuests.Definitions.Alelle)] = _elves,
        [typeof(Server.Engines.MLQuests.Definitions.Daelas)] = _elves,
        [typeof(Server.Engines.MLQuests.Definitions.Olaeni)] = _elves,
        [typeof(Server.Engines.MLQuests.Definitions.Bolaevin)] = _elves,
        [typeof(Server.Engines.MLQuests.Definitions.Aluniol)] = _elves,
        [typeof(Server.Engines.MLQuests.Definitions.Rebinil)] = _elves,
        [typeof(Server.Engines.MLQuests.Definitions.Tyeelor)] = _elves,
        [typeof(Savage)] = new[] { 1958 }, // Mixamo prebuilt (3D)
        [typeof(SavageRider)] = new[] { 1958 }, // Mixamo prebuilt (3D)
        [typeof(SavageShaman)] = new[] { 1959 }, // Mixamo prebuilt (3D)

        [typeof(Orc)] = new[] { 1198 },          // drawn (the 3D Mixamo orc 1889 looked worse; owner, 2 Dec)
        [typeof(Ettin)] = new[] { 1199 },
        [typeof(Troll)] = new[] { 1200 },
        [typeof(Ogre)] = new[] { 1201 },         // drawn (3D 1890 retired)
        [typeof(Lizardman)] = new[] { 1202 },
        [typeof(Ratman)] = new[] { 1203 },
        [typeof(HeadlessOne)] = new[] { 1204 },
        [typeof(Skeleton)] = new[] { 1205 },
        [typeof(Zombie)] = new[] { 1206 },       // drawn (3D 1891 retired)
        [typeof(Ghoul)] = new[] { 1207 },
        [typeof(Harpy)] = new[] { 1208 },
        [typeof(GiantSpider)] = new[] { 1209 },
        [typeof(Gazer)] = new[] { 1210 },
        [typeof(Gargoyle)] = new[] { 1211 },
        [typeof(Corpser)] = new[] { 1212 },
        [typeof(Reaper)] = new[] { 1213 },
        [typeof(WaterElemental)] = new[] { 1214 },

        // Wolves: one design in brown and grey; the Dire Wolf is always the reddish one.
        [typeof(GreyWolf)] = new[] { 1215, 1216 },
        [typeof(TimberWolf)] = new[] { 1215, 1216 },
        [typeof(DireWolf)] = new[] { 1225 },
        // Bears: one design in light brown, dark brown and black.
        [typeof(BrownBear)] = new[] { 1217, 1218, 1219 },
        [typeof(BlackBear)] = new[] { 1217, 1218, 1219 },
        [typeof(GrizzlyBear)] = new[] { 1217, 1218, 1219 },
        [typeof(Cougar)] = new[] { 1220 },
        [typeof(Panther)] = new[] { 1221 },
        [typeof(Hind)] = new[] { 1222 },
        [typeof(GreatHart)] = new[] { 1223 },
        [typeof(Boar)] = new[] { 1224 },
        // Reskin round 2 (tools/animforge/RESKINS-FULL-LIST.md)
        [typeof(Kraken)] = new[] { 1226 },
        [typeof(SeaSerpent)] = new[] { 1227 },
        [typeof(DeepSeaSerpent)] = new[] { 1227 }, // merged into SeaSerpent
        [typeof(Sheep)] = new[] { 1228 },
        [typeof(Horse)] = new[] { 1229 },
        [typeof(Pig)] = new[] { 1230 },
        [typeof(Goat)] = new[] { 1231 },
        [typeof(Bird)] = new[] { 1232 },
        [typeof(Cow)] = new[] { 1233 },
        [typeof(Bull)] = new[] { 1234 },
        [typeof(Rat)] = new[] { 1235 },
        [typeof(Eagle)] = new[] { 1236 },
        [typeof(GiantSerpent)] = new[] { 1237 },
        [typeof(Dog)] = new[] { 1238 },
        [typeof(Alligator)] = new[] { 1310 },
        [typeof(Cat)] = new[] { 1311 },
        [typeof(Snake)] = new[] { 1312 },
        [typeof(Mongbat)] = new[] { 1313 },
        [typeof(AirElemental)] = new[] { 1314 },
        [typeof(Rabbit)] = new[] { 1315 },
        [typeof(JackRabbit)] = new[] { 1315 }, // merged into Rabbit
        [typeof(OrcishMage)] = new[] { 1316 },
        [typeof(Chicken)] = new[] { 1317 },
        [typeof(Wisp)] = new[] { 1318 },
        [typeof(PlagueSpawn)] = new[] { 1319 },
        [typeof(PlagueBeast)] = new[] { 1320 },
        [typeof(SilverSerpent)] = new[] { 1321 },
        [typeof(Slime)] = new[] { 1322 },
        [typeof(Bogling)] = new[] { 1323 },
        [typeof(Spectre)] = new[] { 1324 },
        [typeof(EarthElemental)] = new[] { 1326 },
        [typeof(Imp)] = new[] { 1327 },
        [typeof(Scorpion)] = new[] { 1328 },
        [typeof(AcidElemental)] = new[] { 1329 },
        [typeof(SewerRat)] = new[] { 1330 },
        [typeof(RidableLlama)] = new[] { 1331 },
        [typeof(Gorilla)] = new[] { 1332 },
        [typeof(WhiteWolf)] = new[] { 1333 },
        [typeof(PolarBear)] = new[] { 1334 },
        [typeof(Walrus)] = new[] { 1335 },
        [typeof(Titan)] = new[] { 1336 },
        [typeof(WhippingVine)] = new[] { 1337 },
        [typeof(BogThing)] = new[] { 1338 },
        [typeof(OrcishLord)] = new[] { 1339 },
        [typeof(RatmanArcher)] = new[] { 1340 },
        [typeof(SnowLeopard)] = new[] { 1341 },
        [typeof(StrongMongbat)] = new[] { 1342 },
        [typeof(Daemon)] = new[] { 1343 },
        [typeof(IceSnake)] = new[] { 1344 },
        [typeof(TropicalBird)] = new[] { 1345 },
        [typeof(CorrosiveSlime)] = new[] { 1346 },
        [typeof(FireElemental)] = new[] { 1347 },
        [typeof(Lich)] = new[] { 1348 },
        [typeof(ForestOstard)] = new[] { 1350 },
        [typeof(IceSerpent)] = new[] { 1351 },
        [typeof(Llama)] = new[] { 1331 }, // the ridable llama's model (1352 is the Warcat)
        [typeof(HellHound)] = new[] { 1353 },
        [typeof(PoisonElemental)] = new[] { 1354 },
        [typeof(GiantRat)] = new[] { 1355 },
        [typeof(Doppleganger)] = new[] { 1356 },
        [typeof(Changeling)] = new[] { 1357 },
        [typeof(Drake)] = new[] { 1360 },
        [typeof(SnowElemental)] = new[] { 1361 },
        [typeof(Wyvern)] = new[] { 1364 },
        [typeof(RatmanMage)] = new[] { 1365 },
        [typeof(BullFrog)] = new[] { 1366 },
        [typeof(Wraith)] = new[] { 1367 },
        [typeof(Cyclops)] = new[] { 1368 },
        [typeof(Balron)] = new[] { 1369 },
        [typeof(OphidianWarrior)] = new[] { 1370 },
        [typeof(FrostTroll)] = new[] { 1371 },
        [typeof(BlackSolenWorker)] = new[] { 1372 },
        [typeof(Succubus)] = new[] { 1373 },
        [typeof(GiantToad)] = new[] { 1374 },
        [typeof(Shade)] = new[] { 1375 },
        [typeof(LavaSnake)] = new[] { 1376 },
        [typeof(IceElemental)] = new[] { 1377 },
        [typeof(OphidianKnight)] = new[] { 1378 },
        [typeof(EvilMage)] = new[] { 1379 },
        [typeof(JukaWarrior)] = new[] { 1380 },
        [typeof(Dragon)] = new[] { 1381 },
        [typeof(PlagueBeastLord)] = new[] { 1382 },
        [typeof(Szavetra)] = new[] { 1383 },
        [typeof(OphidianMage)] = new[] { 1384 },
        [typeof(TerathanDrone)] = new[] { 1385 },
        [typeof(TerathanWarrior)] = new[] { 1386 },

        // Reskin round 3 (tools/animforge/RESKINS-FULL-LIST.md)
        [typeof(Chiikkaha)] = new[] { 1203 }, // shares ratman (bestiary)
        [typeof(Mummy)] = new[] { 1389 },
        [typeof(LavaLizard)] = new[] { 1390 },
        [typeof(OphidianMatriarch)] = new[] { 1391 },
        [typeof(OphidianArchmage)] = new[] { 1392 },
        [typeof(CrystalWisp)] = new[] { 1393 },
        [typeof(DreadSpider)] = new[] { 1394 },
        [typeof(BoneKnight)] = new[] { 1395 },
        [typeof(OgreLord)] = new[] { 1396 },
        [typeof(HellCat)] = new[] { 1397 },
        [typeof(EvilMageLord)] = new[] { 1892 }, // Mixamo Vampire (3D)
        [typeof(OrcCaptain)] = new[] { 1399 },
        [typeof(HordeMinion)] = new[] { 1327 }, // shares imp (bestiary)
        [typeof(BlackSolenWarrior)] = new[] { 1653 },
        [typeof(SkeletalKnight)] = new[] { 1654 },
        [typeof(DullCopperElemental)] = new[] { 1655 },
        [typeof(SwampTentacle)] = new[] { 1337 }, // shares whipping-vine (bestiary)
        [typeof(ShadowFiend)] = new[] { 1657 },
        [typeof(InterredGrizzle)] = new[] { 1206 }, // shares zombie (bestiary)
        [typeof(GazerLarva)] = new[] { 1659 },
        [typeof(BoneMagi)] = new[] { 1660 },
        [typeof(DesertOstard)] = new[] { 1661 },
        [typeof(TerathanAvenger)] = new[] { 1662 },
        [typeof(OrcBomber)] = new[] { 1663 },
        [typeof(StoneHarpy)] = new[] { 1664 },
        [typeof(SwampDragon)] = new[] { 1665 },
        [typeof(TerathanMatriarch)] = new[] { 1666 },
        [typeof(LavaSerpent)] = new[] { 1667 },
        [typeof(StoneGargoyle)] = new[] { 1668 },
        [typeof(MougGuur)] = new[] { 1199 }, // shares ettin (bestiary)
        [typeof(BloodElemental)] = new[] { 1671 },
        [typeof(Nightmare)] = new[] { 1744 },
        [typeof(Thrasher)] = new[] { 1310 }, // shares alligator (bestiary)
        [typeof(Coil)] = new[] { 1237 }, // shares giant-serpent (bestiary)
        [typeof(LichLord)] = new[] { 1747 },
        [typeof(GargoyleEnforcer)] = new[] { 1749 },
        [typeof(GargoyleDestroyer)] = new[] { 1750 },
        [typeof(Tangle)] = new[] { 1337 }, // shares whipping-vine (bestiary)
        [typeof(Efreet)] = new[] { 1752 },
        [typeof(FrenziedOstard)] = new[] { 1753 },
        [typeof(OrcBrute)] = new[] { 1754 },
        [typeof(CrystalLatticeSeeker)] = new[] { 1393 }, // shares crystal-wisp (bestiary)
        [typeof(Saliva)] = new[] { 1756 },
        [typeof(SkeletalMage)] = new[] { 1757 },
        [typeof(ChaosDaemon)] = new[] { 1763 },
        [typeof(Moloch)] = new[] { 1764 },
        [typeof(CrystalVortex)] = new[] { 1765 },
        [typeof(BladeSpirits)] = new[] { 1009 },
        [typeof(EnergyVortex)] = new[] { 1013 },
        [typeof(AntLion)] = new[] { 1766 },
        [typeof(JukaLord)] = new[] { 1767 },
        [typeof(JukaMage)] = new[] { 1768 },
        [typeof(ElderGazer)] = new[] { 1769 },
        [typeof(FrostOoze)] = new[] { 1771 },
        [typeof(FrostSpider)] = new[] { 1772 },
        [typeof(ShadowWisp)] = new[] { 1773 },
        [typeof(RedSolenInfiltratorWarrior)] = new[] { 1774 },
        [typeof(Golem)] = new[] { 1785 },
        [typeof(Abscess)] = new[] { 1320 }, // shares plague-beast (bestiary)
        [typeof(Hydra)] = new[] { 1787 },
        [typeof(FireGargoyle)] = new[] { 1788 },
        [typeof(Beetle)] = new[] { 1789 },
        [typeof(InsaneDryad)] = new[] { 1792 },
        [typeof(SpectralArmour)] = new[] { 1395 }, // shares bone-knight (bestiary)
        [typeof(Troglodyte)] = new[] { 1201 }, // shares ogre (bestiary)
        [typeof(Grobu)] = new[] { 1219 }, // shares bear-black (bestiary)
        [typeof(Lurg)] = new[] { 1200 }, // shares troll (bestiary)
        [typeof(Putrefier)] = new[] { 1320 }, // shares plague-beast (bestiary)
        [typeof(CrystalDaemon)] = new[] { 1800 },
        [typeof(RedSolenInfiltratorQueen)] = new[] { 1801 },
        [typeof(RottingCorpse)] = new[] { 1802 }, // drawn (3D 1893 retired)
        [typeof(ShadowWyrm)] = new[] { 1803 },
        [typeof(IceFiend)] = new[] { 1804 },
        [typeof(ArcticOgreLord)] = new[] { 1805 },
        [typeof(AncientLich)] = new[] { 1806 },
        [typeof(Jwilson)] = new[] { 1315 }, // shares rabbit (bestiary)
        [typeof(UnfrozenMummy)] = new[] { 1808 },
        [typeof(Ferret)] = new[] { 1315 }, // shares rabbit (bestiary)
        [typeof(CrystalSeaSerpent)] = new[] { 1810 },
        [typeof(BlackSolenQueen)] = new[] { 1811 },
        [typeof(AncientWyrm)] = new[] { 1813 },
        [typeof(WhiteWyrm)] = new[] { 1814 },
        [typeof(HarrowerTentacles)] = new[] { 1337 } // shares whipping-vine (bestiary)
    };

    // Stand-ins until these creatures' own models are redrawn: an existing model in a colour per creature (hue
    // numbers measured from hues.mul for an even dark-to-light ramp; several = a random one each spawn). Wins over
    // _bodies. The Doppleganger starts as a plain Archmage and then copies the player it sees (DoppelgangerMimic).
    public const int ArchmageBody = 1074, BulwarkBody = 1075, KaseyBody = 1008;
    public const int GreaterImpBody = 1840; // the imp at 200% (tools/animforge/scale_model.py)
    public const int TerathanSpiderBody = 1841, TerathanElderBody = 1842; // giant / dread spider at 150%
    public const int ScorpionBody = 1328, LlamaBody = 1331;
    public const int OphidianBody = 1843, OphidianMatriarchBody = 1844; // lizardman at 125% / 150%
    public const int SmallGiantToadBody = 1845, HydraBody = 1846;       // giant toad at 75% / swamp dragon at 150%
    public const int SolenWorkerBody = 1847, SolenWarriorBody = 1848, SolenQueenBody = 1849; // the Scenario ant
    public const int FrogBody = 1850, SmallFrogBody = 1851;                                   // the Scenario frog

    private static readonly int[] _purples = { 14, 15, 20, 114, 119, 214, 223, 413, 522, 2662 };

    private static readonly Dictionary<Type, (int Body, int[] Hues)> _standIns = new()
    {
        // Casters
        [typeof(AncientLich)] = (ArchmageBody, new[] { 14 }),    // purple
        [typeof(LichLord)] = (ArchmageBody, new[] { 33 }),       // red
        [typeof(Lich)] = (ArchmageBody, new[] { 2662 }),         // light purple
        [typeof(EvilMage)] = (ArchmageBody, new[] { 25 }),       // red-violet
        [typeof(BoneMagi)] = (ArchmageBody, new[] { 1153 }),     // white
        [typeof(SkeletalMage)] = (ArchmageBody, new[] { 1150 }), // darker white
        [typeof(JukaLord)] = (ArchmageBody, new[] { 1753 }),     // dark brown
        [typeof(JukaMage)] = (ArchmageBody, new[] { 1173 }),     // teal
        [typeof(JukaWarrior)] = (BulwarkBody, new[] { 1265 }),   // blue
        [typeof(Doppleganger)] = (ArchmageBody, new[] { 0 }),

        // Daemons and their kin: the Greater Imp, or Kasey's model for the two temptresses
        [typeof(Balron)] = (GreaterImpBody, new[] { 413 }),        // dark purple
        [typeof(Daemon)] = (GreaterImpBody, new[] { 1260 }),       // light orange
        [typeof(ChaosDaemon)] = (GreaterImpBody, new[] { 20 }),    // mid purple
        [typeof(CrystalDaemon)] = (GreaterImpBody, new[] { 1265 }),// blue
        [typeof(IceFiend)] = (GreaterImpBody, new[] { 2659 }),     // light blue
        [typeof(Moloch)] = (GreaterImpBody, new[] { 1259 }),       // orange
        [typeof(ShadowFiend)] = (GreaterImpBody, _purples),        // a random purple
        [typeof(Putrefier)] = (GreaterImpBody, new[] { 69 }),      // green
        [typeof(Changeling)] = (GreaterImpBody, new[] { 467 }),    // darker green
        [typeof(Succubus)] = (KaseyBody, new[] { 2662 }),          // light purple
        [typeof(Szavetra)] = (KaseyBody, _purples),                // a random purple

        // Insects and spider-folk (the solens and the beetle keep their own models: no other ant to borrow)
        [typeof(AntLion)] = (ScorpionBody, new[] { 1169 }),             // sand
        [typeof(TerathanDrone)] = (TerathanSpiderBody, new[] { 145 }),  // tan-brown
        [typeof(TerathanWarrior)] = (TerathanSpiderBody, new[] { 44 }), // rust
        [typeof(TerathanAvenger)] = (TerathanElderBody, new[] { 34 }),  // crimson
        [typeof(TerathanMatriarch)] = (TerathanElderBody, new[] { 15 }), // violet

        // Ostards: llamas until they are redrawn with Scenario (tools/animforge/REDO-LIST.md)
        [typeof(DesertOstard)] = (LlamaBody, new[] { 1169 }),  // sand
        [typeof(ForestOstard)] = (LlamaBody, new[] { 467 }),   // green
        [typeof(FrenziedOstard)] = (LlamaBody, new[] { 33 }),  // red

        // Ophidians on the Lizardman (bigger), the Giant Toad smaller, the Hydra on a big Swamp Dragon
        [typeof(OphidianWarrior)] = (OphidianBody, new[] { 70 }),             // green
        [typeof(OphidianKnight)] = (OphidianBody, new[] { 1154 }),            // steel grey
        [typeof(OphidianMage)] = (OphidianBody, new[] { 100 }),               // blue
        [typeof(OphidianArchmage)] = (OphidianBody, new[] { 15 }),            // violet
        [typeof(OphidianMatriarch)] = (OphidianMatriarchBody, new[] { 1360 }),// gold
        [typeof(GiantToad)] = (FrogBody, new[] { 0 }),      // the frog model as drawn (olive)
        [typeof(BullFrog)] = (SmallFrogBody, new[] { 70 }), // smaller, bright green
        [typeof(Hydra)] = (HydraBody, new[] { 387 }),                         // deep teal

        // Solens: one ant model in three sizes, every kind its own colour
        [typeof(RedSolenWorker)] = (SolenWorkerBody, new[] { 39 }),                // red-orange
        [typeof(RedSolenWarrior)] = (SolenWarriorBody, new[] { 33 }),              // red
        [typeof(RedSolenQueen)] = (SolenQueenBody, new[] { 34 }),                  // crimson
        [typeof(RedSolenInfiltratorWarrior)] = (SolenWarriorBody, new[] { 44 }),   // rust
        [typeof(RedSolenInfiltratorQueen)] = (SolenQueenBody, new[] { 1259 }),     // orange
        [typeof(BlackSolenWorker)] = (SolenWorkerBody, new[] { 1154 }),            // steel grey
        [typeof(BlackSolenWarrior)] = (SolenWarriorBody, new[] { 387 }),           // dark teal
        [typeof(BlackSolenQueen)] = (SolenQueenBody, new[] { 1175 }),              // black
        [typeof(BlackSolenInfiltratorWarrior)] = (SolenWarriorBody, new[] { 413 }),// dark purple
        [typeof(BlackSolenInfiltratorQueen)] = (SolenQueenBody, new[] { 100 })     // dark blue
    };

    public static void Initialize()
    {
        EventSink.ServerStarted += () =>
        {
            var changed = 0;
            foreach (var m in World.Mobiles.Values)
            {
                if (m is BaseCreature bc && Apply(bc))
                {
                    changed++;
                }
            }

            if (changed > 0)
            {
                Server.Logging.LogFactory.GetLogger(typeof(CreatureModels)).Information("Shard: reskinned {Count} creatures.", changed);
            }
        };
    }

    private static bool Built(int body) => new Body(body).Type != BodyType.Empty;

    /// <summary>Gives the creature its shard model if one is built. Returns true if it changed.</summary>
    public static bool Apply(BaseCreature bc)
    {
        if (!Enabled || bc.Deleted || bc.IsDeadPet || Pets.CompanionEvolution.ShowsForm(bc))
        {
            return false;
        }

        // People on the 3D bodies, dressed in real armour (Human3D)
        if (Human3D.Handles(bc))
        {
            return Human3D.Apply(bc);
        }

        if (_standIns.TryGetValue(bc.GetType(), out var standIn))
        {
            // A Doppleganger that has copied someone keeps that look.
            if (bc is Doppleganger && DoppelgangerMimic.IsCopying(bc) ||
                bc.Body == standIn.Body && (Array.IndexOf(standIn.Hues, bc.Hue) >= 0 || Bosses.BossLook.IsBoss(bc)) || !Built(standIn.Body))
            {
                return false;
            }

            if (bc is Doppleganger)
            {
                // Who it copied isn't kept across restarts: back to itself until it sees someone.
                DoppelgangerMimic.Strip(bc);
                bc.Name = null;
            }

            bc.Body = standIn.Body;
            bc.Hue = standIn.Hues[Utility.Random(standIn.Hues.Length)];
            return true;
        }

        if ((bc is EnergyVortex && bc.Body == 0xDC) ||
            !_bodies.TryGetValue(bc.GetType(), out var bodies) ||
            Array.IndexOf(bodies, (int)bc.Body) >= 0)
        {
            return false;
        }

        var built = Array.FindAll(bodies, Built);
        if (built.Length == 0)
        {
            return false;
        }

        if (Human3D.Is3D(bc.Body))
        {
            Human3D.Undress(bc); // off the pre-class body: the armour it was dressed in only showed there
        }

        bc.Body = built[Utility.Random(built.Length)];
        // A drawn model: a hue would tint all of it. Companions keep a coat colour on purpose (PetCoats).
        bc.Hue = bc switch
        {
            Mobiles.Cat => PetCoats.CatHue(),
            Mobiles.Dog => PetCoats.DogHue(),
            Mobiles.Chicken => PetCoats.ChickenHue(),
            _ => 0
        };
        return true;
    }
}
