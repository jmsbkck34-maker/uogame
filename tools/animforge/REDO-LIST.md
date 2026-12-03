# Creature redo list

The owner reviewed the creature sheet (all 192 models, 30 Nov 2026) and marked these **46 models to redraw**. They
read as placeholders next to the good ones (the wolves, bears, Corpser, Kraken, Scorpion, Thrasher, Walrus, slimes,
elementals and spiders are the standard to match).

**Rules for every redo**

- Same folder, same body number, same `model.json` (only bump nothing; the game picks the new frames up on the
  next deploy). Draw at least the actions the folder has now; `walk`, `stand`, `attack1`, `gethit`, `die1` as always,
  five directions, anchor `[72, 82]`, feet on the anchor.
- **Each one its own creature.** No shared body recoloured: a Balron and a Succubus must not share a silhouette.
  Variants of one family (the three liches, the solens) may share a build but need their own details, not just a hue.
- **Size matches the creature's place in the world.** Use these as rulers: the Ettin (1199) and Troll (1200) for big
  humanoids, the Dragon (1381) for the largest monsters. Bosses and big monsters must look big on screen.
- **Shading and detail like the good models:** a clear light side and shadow side, a dark outline, no flat two-tone
  fills.
- Original art only, our own designs (never copy the official sprites or any other game's).

Work top to bottom. Tick each row off (change "to do" to "done") in this file when it's pushed.

## 1. Undead and dark casters (top priority)

Today they are all the same tiny hooded figure with a staff in a different colour. Each needs its own body.

| Body | Folder | Status | What it should be |
|---|---|---|---|
| 1806 | ancient-lich | to do | The oldest undead sorcerer: **tall (Troll height)**, skeletal, a tattered royal robe, a crown fused to the skull, green soul-fire in the eye sockets and hands, floating a little off the ground. A boss: it must look like one. |
| 1747 | lich-lord | to do | Between the two liches in size (taller than a man): skeletal, heavy dark robes with bone ornaments, a horned iron circlet, a staff topped with a skull, purple fire. |
| 1348 | lich | to do | Man-sized skeletal mage: a hooded robe hanging off a ribcage, bony hands, a bone staff, faint blue glow in the eyes. |
| 1379 | evil-mage | to do | A living human dark mage, not undead: a hooded red-and-black robe, pale face, a glowing tome in one hand. Man-sized. |
| 1398 | evil-mage-lord | skip (now a 3D model, kept by the owner) | The evil mage's master: taller, ornate black robe with gold trim and a high collar, a jewelled staff, crackling red magic. |
| 1660 | bone-magi | to do | A skeleton caster: bare bones with a ragged shawl and a crude bone wand, hunched. Smaller and cheaper-looking than the lich. |
| 1757 | skeletal-mage | to do | A skeleton in a torn blue mage robe and pointed hat, glowing blue eyes, an icy staff. |
| 1356 | doppleganger | to do | A grey, faceless shapeshifter half-way through copying someone: a featureless smooth head, a body that drips and shifts. |
| 1767 | juka-lord | to do | The Juka are tall, grey-green, muscular tusked humanoids. The lord: big (Ettin-ish), ornate bronze armour, a crested helm, a great axe. |
| 1768 | juka-mage | to do | A Juka in shamanic robes with bone fetishes and a carved staff; lean but tall, tusks showing. |
| 1380 | juka-warrior | to do | A Juka in heavy leather and bronze plates with a big curved blade; broad and tall. |

## 2. Daemons (one shape recoloured eleven times)

Today: one small winged daemon in different colours. Each should be recognisable at a glance.

| Body | Folder | Status | What it should be |
|---|---|---|---|
| 1369 | balron | to do | The greatest daemon: **huge (Dragon-sized)**, black-red skin, vast bat wings, curled horns, a flaming whip and a sword, fire licking off the shoulders. |
| 1343 | daemon | to do | Big (Troll-sized) red-skinned daemon, ram horns, leathery wings, clawed hands, a heavy tail. The "standard" daemon the others vary from. |
| 1763 | chaos-daemon | to do | Wingless, lean and twisted, too many joints, purple-black skin with shifting runes, long blades for forearms. |
| 1800 | crystal-daemon | to do | A daemon made of pale blue crystal: faceted body and wings, light shining through it. |
| 1804 | ice-fiend | to do | Frost-blue daemon with icicle horns, frost breath, ice crusted on the wings; big and hunched. |
| 1764 | moloch | to do | A huge, fat, bull-headed fire daemon, no wings, a brazier glowing in its belly, smoke from the nostrils. |
| 1657 | shadow-fiend | to do | Barely there: a smoky black silhouette with glowing eyes and wispy claws, edges that fade into nothing. |
| 1373 | succubus | to do | A slender winged temptress daemon, dark purple skin, small horns, long hair, a barbed tail; human-sized. |
| 1383 | szavetra | to do | The succubus queen: taller than the succubus, crowned, bigger wings, a jewelled whip. |
| 1799 | putrefier | to do | A bloated rotting daemon, green-grey flesh, flies around it, stubby wings that can't lift it. |
| 1357 | changeling | to do | A small, sly, ever-shifting fey creature: big eyes, grey-green skin, half its body mid-change into something else. |

## 3. Insects and spider-folk (flat two-tone)

Today: flat blocky shapes with almost no shading. Redraw with proper shading, joints and a shiny shell.

| Body | Folder | Status | What it should be |
|---|---|---|---|
| 1811 | black-solen-queen | to do | A huge black ant queen: swollen glossy abdomen, small wings, mandibles, a crest. |
| 1653 | black-solen-warrior | to do | A big black soldier ant, heavy mandibles and a plated head, standing tall on its legs. |
| 1372 | black-solen-worker | to do | A smaller black worker ant carrying a chunk of dirt or a crystal. |
| 1801 | red-solen-infiltrator-queen | to do | The red queen: as the black queen, rust-red, with a crown-like crest. |
| 1774 | red-solen-infiltrator-warrior | to do | The red soldier ant, rust-red, scarred shell. |
| 1766 | ant-lion | to do | A huge sand-coloured pit predator: round armoured body, a big pincer jaw, digging legs. |
| 1789 | beetle | to do | A giant beetle with an iridescent blue-green shell, horn, segmented legs. |
| 1666 | terathan-matriarch | to do | Terathans are spider-centaurs: a spider body with a humanoid torso. The matriarch: big, robed torso, a spider body with a crown of eyes, magic in her hands. |
| 1662 | terathan-avenger | to do | A terathan warrior-priest: armoured humanoid torso with a halberd, a big dark spider body. |
| 1386 | terathan-warrior | to do | Armoured humanoid torso with a spear and shield on a spider body; brown and black. |
| 1385 | terathan-drone | to do | The smallest terathan: a thin unarmed torso on a small spider body. |

## 4. Big monsters drawn too small or too plain

| Body | Folder | Status | What it should be |
|---|---|---|---|
| 1813 | ancient-wyrm | to do | The biggest dragon in the game: **larger than the Dragon (1381)**, ancient gold-bronze scales, a horn crown, tattered wings, battle scars. A boss. |
| 1814 | white-wyrm | to do | A dragon-sized white/ice-blue wyrm, frost on the scales, icy breath; as big as the Dragon. |
| 1803 | shadow-wyrm | to do | A dragon-sized black wyrm wreathed in shadow smoke, purple glow in the throat and eyes. |
| 1661 | desert-ostard | to do (Scenario; llama stand-in meanwhile) | Ostards are riding lizards (bipedal, like a big raptor), not birds. Sand-coloured, a saddle-ready back, long tail, horse-sized. |
| 1350 | forest-ostard | to do (Scenario; llama stand-in meanwhile) | The same build, green and mottled, a small crest. |
| 1753 | frenzied-ostard | to do (Scenario; llama stand-in meanwhile) | The same build, red, wild-eyed, spines along the back, foam at the mouth. |
| 1392 | ophidian-archmage | to do | Ophidians are snake-people: a cobra hood, a scaled humanoid torso on a snake tail. The archmage: violet robes, a glowing orb. |
| 1378 | ophidian-knight | to do | A snake-man in scale armour with a curved blade and shield, a big tail coiled behind. |
| 1384 | ophidian-mage | to do | A snake-man in blue robes with a short staff, a smaller hood than the archmage. |
| 1391 | ophidian-matriarch | to do | The largest ophidian: a wide royal hood, gold ornaments, a long thick tail, regal. |
| 1370 | ophidian-warrior | to do | A snake-man with a spear and leather harness, green scales. |
| 1204 | headless-one | to do | A hulking man-shaped thing with no head: a mouth in its chest, long arms, grey flesh; taller than a man. |
| 1207 | ghoul | to do | A gaunt grey-green flesh-eater, long claws, hunched and fast-looking, torn clothes. |
