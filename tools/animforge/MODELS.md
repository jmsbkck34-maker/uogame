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
| 1010 | moss-wolf | animal | Moss Wolf shapeshift form |
| 1011 | bark-bear | animal | Bark Bear shapeshift form |
| 1012 | thorn-drake | animal | Thorn Drake shapeshift form |
| 1020–1024 | (planned) | monster | Mentors for Archmage, Bulwark, Warlord, Hunter, Assassin |
| 1026–1071 | **taken by the official client** (gargoyle weapons, armor, wings) | | **Never use**, except the free 1031, 1052, 1059–1061, which are kept spare |
| 1072 | preclass-human | people | Player body before choosing a class (live) |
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
| 1198 | (planned: orc) | monster | Reskin batch 1: Orc |
| 1199 | (planned: ettin) | monster | Reskin batch 1: Ettin |
| 1200 | (planned: troll) | monster | Reskin batch 1: Troll |
| 1201 | (planned: ogre) | monster | Reskin batch 1: Ogre |
| 1202 | (planned: lizardman) | monster | Reskin batch 1: Lizardman |
| 1203 | (planned: ratman) | monster | Reskin batch 1: Ratman |
| 1204 | (planned: headless-one) | monster | Reskin batch 1: Headless One |
| 1205 | (planned: skeleton) | monster | Reskin batch 1: Skeleton |
| 1206 | (planned: zombie) | monster | Reskin batch 1: Zombie |
| 1207 | (planned: ghoul) | monster | Reskin batch 1: Ghoul |
| 1208 | (planned: harpy) | monster | Reskin batch 1: Harpy |
| 1209 | (planned: giant-spider) | monster | Reskin batch 1: Giant Spider |
| 1210 | (planned: gazer) | monster | Reskin batch 1: Gazer (needs cast) |
| 1211 | (planned: gargoyle) | monster | Reskin batch 1: Gargoyle |
| 1212 | (planned: corpser) | monster | Reskin batch 1: Corpser |
| 1213 | (planned: reaper) | monster | Reskin batch 1: Reaper (needs cast) |
| 1214 | (planned: water-elemental) | monster | Reskin batch 1: Water Elemental (needs cast) |
| 1215 | (planned: wolf-grey) | animal | Reskin batch 1: wolf, grey (Timber and Grey Wolves) |
| 1216 | (planned: wolf-brown) | animal | Reskin batch 1: wolf, brown (Timber and Grey Wolves) |
| 1217 | (planned: bear-light) | animal | Reskin batch 1: bear, light brown |
| 1218 | (planned: bear-dark) | animal | Reskin batch 1: bear, dark brown |
| 1219 | (planned: bear-black) | animal | Reskin batch 1: bear, black |
| 1225 | (planned: wolf-reddish) | animal | Reskin batch 1: wolf, reddish (Dire Wolf) |
| 1220 | (planned: cougar) | animal | Reskin batch 1: Cougar |
| 1221 | (planned: panther) | animal | Reskin batch 1: Panther |
| 1222 | (planned: hind) | animal | Reskin batch 1: Hind |
| 1223 | (planned: great-hart) | animal | Reskin batch 1: Great Hart |
| 1224 | (planned: boar) | animal | Reskin batch 1: Boar |
| Free | 1007–1009, 1013–1025, 1031, 1052, 1059–1061, 1226–1238, and the blocks 1310–1324, 1326–1348, 1350–1399, 1652–1671, 1744–1758, 1763–1899, 1930–1970, 1974–2047 | | Use these for new models |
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
