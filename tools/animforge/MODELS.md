# Shard models: how to add art

This folder (`tools/animforge/models/`) holds every custom model as PNG frames. Push new or updated models here. The shard owner's Claude session pulls them, builds them with AnimForge and deploys them.

## Adding a model

1. Make one folder per model: `tools/animforge/models/<model-name>/`.
2. Put a `model.json` in it, with a **body number from the table below that isn't taken**:
   ```json
   { "name": "Bard", "body": 1003, "kind": "monster", "anchor": [72, 82] }
   ```
3. Put the frames in `<action>/<direction>/01.png, 02.png ...`. The directions are `down`, `downleft`, `left`, `upleft` and `up`.
4. Check the model before pushing (from `tools/animforge`):
   `..\.venv\Scripts\python.exe animforge.py check --models models`
5. Commit only the model folder, then push. Don't commit the built files (`Distribution/ClientArt`); those are made at deploy.
6. To change a model, edit its frames in place and keep its body number.

The art rules (view, sizes, colours, transparency, actions for each kind) are in `README.md` here and in the owner's *Custom Models* guide.

## Rules

- **Original or licensed art only.** Never commit frames exported from Ultima Online (`animforge.py export` writes to `templates/`, which git ignores). Never commit art from another shard.
- **One body number per model.** Add every new model to the table below in the same commit.
- **Kinds:**
  - **`monster`:** creatures and NPCs.
  - **`animal`:** creatures with run, eat and similar actions.
  - **`people`:** a full player body, 35 actions including mounted ones. Worn equipment doesn't show on custom bodies.
  - **NPCs (vendors, artisans, mentors) are `people` too**, even with only `walk_unarmed`, `stand`, `fidget1` and `die1` drawn: AnimForge borrows the rest. This keeps the small monster section (200 models) free for creatures. Monster kind is for creatures that fight.

## Body numbers

Only use numbers this table lists as free or reserved for your model. `animforge.py check` refuses the numbers the official client already uses.

| Body | Model folder | Kind | Used for |
|---|---|---|---|
| 1000 | gloom-wisp | monster | Test creature (`[add GloomWisp`) |
| 1001 | lantern-summoner | monster | Lantern Summoner creature; future Summoner mentor |
| 1002 | shapeshifter | people | Future Shapeshifter mentor |
| 1003 | bard | people | Future Bard mentor |
| 1004 | crafter | people | Tobias, the Guild Artisan |
| 1005 | beastmaster | people | Future Beastmaster mentor |
| 1006 | cleric | people | Future Cleric mentor |
| 1009 | blade-spirits | monster | Blade Spirits spell summon |
| 1013 | energy-vortex | monster | Energy Vortex spell summon |
| 1010 | moss-wolf | animal | Moss Wolf shapeshift form |
| 1011 | bark-bear | animal | Bark Bear shapeshift form |
| 1012 | thorn-drake | animal | Thorn Drake shapeshift form |
| 1020–1024 | (planned) | monster | Mentors for Archmage, Bulwark, Warlord, Hunter, Assassin |
| 1026–1071 | **taken by the official client** (gargoyle weapons, armor, wings) | | **Never use**, except the free 1031, 1052, 1059–1061, which are kept spare |
| 1072 | preclass-human | people | Player body before choosing a class (live) |
| 1007 | preclass-human-female | people | Female player body before choosing a class |
| 1008 | kasey | people | Kasey, the crazy cat lady of Britain: the female archmage recoloured white (`recolour_kasey.py`) |
| 1073 | lantern-summoner-people | people | Summoner player body (class look, female) |
| 1074 | archmage-player | people | Archmage player body (class look, male) |
| 1075 | bulwark-player | people | Bulwark player body (class look, male) |
| 1088 | warlord-player | people | Warlord player body (class look, male) |
| 1089 | hunter-player | people | Hunter player body (class look, female) |
| 1090 | assassin-player | people | Assassin player body (class look, male) |
| 1076–1078 | blacksmith-a, -b, -c | people | Blacksmith vendors and guildmasters, 3 colour variants (live) |
| 1079–1081 | mage-a, -b, -c | people | Mage vendors and guildmasters, 3 colour variants (live) |
| 1082–1084 | tailor-a, -b, -c | people | Tailor vendors and guildmasters, shared by Weaver, 3 colour variants (live) |
| 1085–1087 | alchemist-a, -b, -c | people | Alchemist vendors, 3 colour variants (live) |
| 1091 | cleric-player | people | Cleric player body (class look, female) |
| 1092 | bard-player | people | Bard player body (class look, male) |
| 1093 | beastmaster-player | people | Beastmaster player body (class look, male) |
| 1094 | shapeshifter-player | people | Shapeshifter player body (class look, female) |
| 1095 | archmage-player-female | people | Female Archmage player body |
| 1096 | cleric-player-male | people | Male Cleric player body |
| 1097 | summoner-player-male | people | Male Summoner player body |
| 1098 | bulwark-player-female | people | Female Bulwark player body |
| 1099 | warlord-player-female | people | Female Warlord player body |
| 1193 | hunter-player-male | people | Male Hunter player body |
| 1194 | assassin-player-female | people | Female Assassin player body |
| 1195 | bard-player-female | people | Female Bard player body |
| 1196 | beastmaster-player-female | people | Female Beastmaster player body |
| 1197 | shapeshifter-player-male | people | Male Shapeshifter player body |
| 1198 | orc | monster | Reskin batch 1: Orc |
| 1199 | ettin | monster | Reskin batch 1: Ettin |
| 1200 | troll | monster | Reskin batch 1: Troll |
| 1201 | ogre | monster | Reskin batch 1: Ogre |
| 1202 | lizardman | monster | Reskin batch 1: Lizardman |
| 1203 | ratman | monster | Reskin batch 1: Ratman |
| 1204 | headless-one | monster | Reskin batch 1: Headless One |
| 1205 | skeleton | monster | Reskin batch 1: Skeleton |
| 1206 | zombie | monster | Reskin batch 1: Zombie |
| 1207 | ghoul | monster | Reskin batch 1: Ghoul |
| 1208 | harpy | monster | Reskin batch 1: Harpy |
| 1209 | giant-spider | monster | Reskin batch 1: Giant Spider |
| 1210 | gazer | monster | Reskin batch 1: Gazer (needs cast) |
| 1211 | gargoyle | monster | Reskin batch 1: Gargoyle |
| 1212 | corpser | monster | Reskin batch 1: Corpser |
| 1213 | reaper | monster | Reskin batch 1: Reaper (needs cast) |
| 1214 | water-elemental | monster | Reskin batch 1: Water Elemental (needs cast) |
| 1215 | wolf-grey | animal | Reskin batch 1: wolf, grey (Timber and Grey Wolves) |
| 1216 | wolf-brown | animal | Reskin batch 1: wolf, brown (Timber and Grey Wolves) |
| 1217 | bear-light | animal | Reskin batch 1: bear, light brown |
| 1218 | bear-dark | animal | Reskin batch 1: bear, dark brown |
| 1219 | bear-black | animal | Reskin batch 1: bear, black |
| 1225 | wolf-reddish | animal | Reskin batch 1: wolf, reddish (Dire Wolf) |
| 1220 | cougar | animal | Reskin batch 1: Cougar |
| 1221 | panther | animal | Reskin batch 1: Panther |
| 1222 | hind | animal | Reskin batch 1: Hind |
| 1223 | great-hart | animal | Reskin batch 1: Great Hart |
| 1224 | boar | animal | Reskin batch 1: Boar |
| 1226 | kraken | monster | Reskin round 2: Kraken |
| 1227 | sea-serpent | monster | Reskin round 2: Sea Serpent |
| 1228 | sheep | animal | Reskin round 2: Sheep |
| 1229 | horse | animal | Reskin round 2: Horse |
| 1230 | pig | animal | Reskin round 2: Pig |
| 1231 | goat | animal | Reskin round 2: Goat |
| 1232 | bird | monster | Reskin round 2: Bird |
| 1233 | cow | animal | Reskin round 2: Cow |
| 1234 | bull | animal | Reskin round 2: Bull |
| 1235 | rat | animal | Reskin round 2: Rat |
| 1236 | eagle | monster | Reskin round 2: Eagle |
| 1237 | giant-serpent | monster | Reskin round 2: Giant Serpent |
| 1238 | dog | animal | Reskin round 2: Dog |
| 1310 | alligator | animal | Reskin round 2: Alligator |
| 1311 | cat | animal | Reskin round 2: Cat |
| 1312 | snake | monster | Reskin round 2: Snake |
| 1313 | mongbat | monster | Reskin round 2: Mongbat |
| 1314 | air-elemental | monster | Reskin round 2: Air Elemental |
| 1315 | rabbit | animal | Reskin round 2: Rabbit |
| 1316 | orcish-mage | monster | Reskin round 2: Orcish Mage |
| 1317 | chicken | animal | Reskin round 2: Chicken |
| 1318 | wisp | monster | Reskin round 2: Wisp |
| 1319 | plague-spawn | monster | Reskin round 2: Plague Spawn |
| 1320 | plague-beast | monster | Reskin round 2: Plague Beast |
| 1321 | silver-serpent | monster | Reskin round 2: Silver Serpent |
| 1322 | slime | monster | Reskin round 2: Slime |
| 1323 | bogling | monster | Reskin round 2: Bogling |
| 1324 | spectre | monster | Reskin round 2: Spectre |
| 1326 | earth-elemental | monster | Reskin round 2: Earth Elemental |
| 1327 | imp | monster | Reskin round 2: Imp |
| 1328 | scorpion | monster | Reskin round 2: Scorpion |
| 1329 | acid-elemental | monster | Reskin round 2: Acid Elemental |
| 1330 | sewer-rat | animal | Reskin round 2: Sewer Rat |
| 1331 | ridable-llama | animal | Reskin round 2: Ridable Llama |
| 1332 | gorilla | monster | Reskin round 2: Gorilla |
| 1333 | white-wolf | monster | Reskin round 2: White Wolf |
| 1334 | polar-bear | animal | Reskin round 2: Polar Bear |
| 1335 | walrus | animal | Reskin round 2: Walrus |
| 1352 | warcat | animal | Evolved cat companion (after level 25): armoured war tiger; reserved, art in progress |
| 1358 | warhound | animal | Evolved dog companion (after level 25): armoured war dog; reserved, art in progress |
| 1359 | warcat-saddled | animal | Warcat from level 50: saddled, rideable; reserved, art in progress |
| 1362 | warhound-saddled | animal | Warhound from level 50: saddled, rideable; reserved, art in progress |
| 1363 | warfowl | animal | Evolved chicken companion (after level 25): armoured war rooster |
| 1388 | warfowl-saddled | animal | Warfowl from level 50: saddled, rideable |
| 1962–1964 | cloth3d-preclass-male-shirt, -pants, -shoes | people | 3D clothing layers on the bare pre-class man (build3d.py); do not reuse |
| 1965–1967 | cloth3d-preclass-female-shirt, -pants, -shoes | people | 3D clothing layers on the bare pre-class woman (build3d.py); do not reuse |
| Free | 1009, 1031, 1052, 1059–1061, and the blocks 1336–1348, 1350–1399 (but not 1363 or 1388), 1652–1671, 1744–1758, 1763–1859 (1860–1961 are the 3D pre-class bodies, layers and Mixamo NPCs), 1968–1970, 2044–2047 (1014–1025: reserved for the drawn caster robes and off-hand items; 1998–2011: 2D equipment pilot; 2012–2043: reserved for the drawn starting figure, its sets, robe and weapons, see guides/preclass-2d-drawn) | | Use these for new models |
| 1100–1102 | innkeeper-a, innkeeper-b, innkeeper-c | people | Innkeeper, 3 colour variants |
| 1103–1105 | armorer-a, armorer-b, armorer-c | people | Armorer, 3 colour variants |
| 1106–1108 | weaponsmith-a, weaponsmith-b, weaponsmith-c | people | Weaponsmith, 3 colour variants |
| 1109–1111 | banker-a, banker-b, banker-c | people | Banker, 3 colour variants |
| 1112–1114 | minter-a, minter-b, minter-c | people | Minter, 3 colour variants |
| 1115–1117 | provisioner-a, provisioner-b, provisioner-c | people | Provisioner and Merchant Guildmaster, 3 colour variants |
| 1118–1120 | cobbler-a, cobbler-b, cobbler-c | people | Cobbler, 3 colour variants |
| 1121–1123 | fisherman-a, fisherman-b, fisherman-c | people | Fisherman and Fisher Guildmaster, 3 colour variants |
| 1124–1126 | butcher-a, butcher-b, butcher-c | people | Butcher, 3 colour variants |
| 1127–1129 | healer-a, healer-b, healer-c | people | Healer, Healer Guildmaster, and Wandering Healer, 3 colour variants |
| 1130–1132 | tavernkeeper-a, tavernkeeper-b, tavernkeeper-c | people | Tavern Keeper and Barkeeper, 3 colour variants |
| 1133–1135 | waiter-a, waiter-b, waiter-c | people | Waiter, 3 colour variants |
| 1136–1138 | cook-a, cook-b, cook-c | people | Cook, 3 colour variants |
| 1139–1141 | baker-a, baker-b, baker-c | people | Baker, 3 colour variants |
| 1142–1144 | animaltrainer-a, animaltrainer-b, animaltrainer-c | people | Animal Trainer, 3 colour variants |
| 1145–1147 | shipwright-a, shipwright-b, shipwright-c | people | Shipwright, 3 colour variants |
| 1148–1150 | herbalist-a, herbalist-b, herbalist-c | people | Herbalist, 3 colour variants |
| 1151–1153 | carpenter-a, carpenter-b, carpenter-c | people | Carpenter, 3 colour variants |
| 1154–1156 | architect-a, architect-b, architect-c | people | Architect and Real Estate Broker, 3 colour variants |
| 1157–1159 | mapmaker-a, mapmaker-b, mapmaker-c | people | Mapmaker, 3 colour variants |
| 1160–1162 | tinker-a, tinker-b, tinker-c | people | Tinker and Tinker Guildmaster, 3 colour variants |
| 1163–1165 | jeweler-a, jeweler-b, jeweler-c | people | Jeweler, 3 colour variants |
| 1166–1168 | tanner-a, tanner-b, tanner-c | people | Tanner and Furtrader, 3 colour variants |
| 1169–1171 | hairstylist-a, hairstylist-b, hairstylist-c | people | Custom Hairstylist, 3 colour variants |
| 1172–1174 | scribe-a, scribe-b, scribe-c | people | Scribe, 3 colour variants |
| 1175–1177 | bowyer-a, bowyer-b, bowyer-c | people | Bowyer and Ranger Guildmaster, 3 colour variants |
| 1178–1180 | farmer-a, farmer-b, farmer-c | people | Farmer, Rancher, and Beekeeper, 3 colour variants |
| 1181–1183 | bard-vendor-a, bard-vendor-b, bard-vendor-c | people | Bard and Bard Guildmaster, 3 colour variants |
| 1184–1186 | warriorguildmaster-a, warriorguildmaster-b, warriorguildmaster-c | people | Warrior Guildmaster, 3 colour variants |
| 1187–1189 | minerguildmaster-a, minerguildmaster-b, minerguildmaster-c | people | Miner Guildmaster, 3 colour variants |
| 1190–1192 | thiefguildmaster-a, thiefguildmaster-b, thiefguildmaster-c | people | Thief Guildmaster, 3 colour variants |
| up to 1238 | | | Highest allowed body number (above it, the client's own tables start again) |

## Pending reskin rollout

| Body | Folder | Kind | Variant source |
|---|---|---|---|
| 1339 | orcish-lord | monster | orc |
| 1399 | orc-captain | monster | orc |
| 1663 | orc-bomber | monster | orc |
| 1754 | orc-brute | monster | orc |
| 1342 | strong-mongbat | monster | mongbat |
| 1346 | corrosive-slime | monster | slime |
| 1344 | ice-snake | monster | snake |
| 1376 | lava-snake | monster | snake |
| 1351 | ice-serpent | monster | giant-serpent |
| 1667 | lava-serpent | monster | giant-serpent |
| 1810 | crystal-sea-serpent | monster | sea-serpent |
| 1397 | hell-cat | animal | cougar |
| 1355 | giant-rat | animal | rat |
| 1371 | frost-troll | monster | troll |
| 1772 | frost-spider | monster | giant-spider |
| 1394 | dread-spider | monster | giant-spider |
| 1668 | stone-gargoyle | monster | gargoyle |
| 1788 | fire-gargoyle | monster | gargoyle |
| 1749 | gargoyle-enforcer | monster | gargoyle |
| 1750 | gargoyle-destroyer | monster | gargoyle |
| 1664 | stone-harpy | monster | harpy |
| 1396 | ogre-lord | monster | ogre |
| 1805 | arctic-ogre-lord | monster | ogre |
| 1769 | elder-gazer | monster | gazer |
| 1659 | gazer-larva | monster | gazer |
| 1773 | shadow-wisp | monster | wisp |
| 1393 | crystal-wisp | monster | wisp |
| 1375 | shade | monster | spectre |
| 1367 | wraith | monster | spectre |
| 1771 | frost-ooze | monster | slime |
| 1382 | plague-beast-lord | monster | plague-beast |
| 1802 | rotting-corpse | monster | zombie |
| 1390 | lava-lizard | animal | alligator |
| 1655 | dull-copper-elemental | monster | earth-elemental |
| 1377 | ice-elemental | monster | water-elemental |
| 1361 | snow-elemental | monster | water-elemental |
| 1671 | blood-elemental | monster | water-elemental |
| 1354 | poison-elemental | monster | acid-elemental |
| 1345 | tropical-bird | monster | bird |
| 1341 | snow-leopard | monster | cougar |
| 1744 | nightmare | monster | horse |
| 1347 | fire-elemental | monster | air-elemental |
| 1765 | crystal-vortex | monster | air-elemental |
| 1389 | mummy | monster | zombie |
| 1808 | unfrozen-mummy | monster | zombie |
| 1395 | bone-knight | monster | skeleton |
| 1654 | skeletal-knight | monster | skeleton |
| 1360 | drake | monster | Compact green drake with swept wings |
| 1381 | dragon | monster | Broad-winged copper dragon drawn at native scale |
| 1814 | white-wyrm | monster | thorn-drake |
| 1803 | shadow-wyrm | monster | thorn-drake |
| 1813 | ancient-wyrm | monster | thorn-drake |
| 1370 | ophidian-warrior | monster | Original Ophidian rig |
| 1378 | ophidian-knight | monster | Original Ophidian rig |
| 1384 | ophidian-mage | monster | Original Ophidian rig |
| 1391 | ophidian-matriarch | monster | Original Ophidian rig |
| 1392 | ophidian-archmage | monster | Original Ophidian rig |
| 1336 | titan | monster | Scaled ogre rig with Titan palette |
| 1337 | whipping-vine | monster | Original vine rig |
| 1338 | bog-thing | monster | Original bog rig |
| 1340 | ratman-archer | monster | ratman rig with new sprite details |
| 1365 | ratman-mage | monster | ratman rig with new sprite details |
| 1353 | hell-hound | monster | wolf-grey rig with new sprite details |
| 1348 | lich | monster | Hooded grave-robes and violet staff |
| 1660 | bone-magi | monster | Rib armor and a bony totem |
| 1747 | lich-lord | monster | Crimson cape, crown, and sceptre |
| 1757 | skeletal-mage | monster | Exposed skeleton with a blue mantle and spellbook |
| 1806 | ancient-lich | monster | Floating court robes, golden halo, and hand-cast sparks |
| 1343 | daemon | monster | Winged daemon rig |
| 1369 | balron | monster | Winged daemon rig |
| 1373 | succubus | monster | Winged daemon rig |
| 1763 | chaos-daemon | monster | Winged daemon rig |
| 1764 | moloch | monster | Winged daemon rig |
| 1800 | crystal-daemon | monster | Winged daemon rig |
| 1804 | ice-fiend | monster | Winged daemon rig |
| 1385 | terathan-drone | monster | Articulated spider rig |
| 1386 | terathan-warrior | monster | Articulated spider rig |
| 1662 | terathan-avenger | monster | Articulated spider rig |
| 1666 | terathan-matriarch | monster | Articulated spider rig |
| 1372 | black-solen-worker | monster | Articulated ant rig |
| 1653 | black-solen-warrior | monster | Articulated ant rig |
| 1774 | red-solen-infiltrator-warrior | monster | Articulated ant rig |
| 1801 | red-solen-infiltrator-queen | monster | Articulated ant rig |
| 1811 | black-solen-queen | monster | Articulated ant rig |
| 1379 | evil-mage | monster | Robed caster rig |
| 1380 | juka-warrior | monster | Armored polearm rig |
| 1356 | doppleganger | monster | Mimic silhouette rig |
| 1383 | szavetra | monster | Winged caster rig |
| 1357 | changeling | animal | Winged fey base form |
| 1364 | wyvern | monster | Adapted reptile rig |
| 1368 | cyclops | monster | Adapted giant rig with single eye |
| 1350 | forest-ostard | animal | Articulated bipedal mount silhouette |
| 1366 | bull-frog | monster | Articulated amphibian |
| 1374 | giant-toad | monster | Articulated amphibian |
| 1398 | evil-mage-lord | monster | evil-mage |
| 1657 | shadow-fiend | monster | daemon |
| 1661 | desert-ostard | animal | forest-ostard |
| 1665 | swamp-dragon | monster | dragon |
| 1752 | efreet | monster | fire-elemental |
| 1753 | frenzied-ostard | animal | forest-ostard |
| 1767 | juka-lord | monster | juka-warrior |
| 1768 | juka-mage | monster | evil-mage |
| 1387 | chiikkaha | monster | ratman-mage |
| 1670 | moug-guur | monster | ettin |
| 1799 | putrefier | monster | balron |
| 1797 | grobu | animal | bear-black |
| 1745 | thrasher | animal | alligator |
| 1756 | saliva | monster | harpy |
| 1746 | coil | monster | silver-serpent |
| 1807 | jwilson | monster | slime |
| 1766 | ant-lion | monster | Original articulated rig |
| 1785 | golem | monster | Original articulated rig |
| 1787 | hydra | animal | Original articulated rig |
| 1789 | beetle | monster | Original articulated rig |
| 1792 | insane-dryad | animal | Original articulated rig |
| 1855 | greater-mongbat | monster | Greater Mongbat with a dedicated flight loop and claw lunge |
