# Shardwalker hand-off (5 Dec 2026)

Everything a new helper needs to pick this project up. Read this first, then `AGENTS.md`/`CLAUDE.md` if present.

## 1. What the project is

**Shardwalker** is a single-player Ultima Online-style game (which friends can join) built on:

- **Server:** ModernUO, this repo, branch **`shard/custom-features`** (GitHub `jmsbkck34-maker/uogame`, public).
  Shard code lives in `Projects/UOContent/Custom/` (classes, talismans, story, companions, bosses, creatures...).
- **Client:** a ClassicUO fork, source in `uo-shard-client/classicuo-src` (sibling folder on the owner's PC, not in
  this repo). Our changes are kept as one patch: `client-package/classicuo-patches/classicuo-shard.patch`.
- **Art:** `tools/animforge/` turns PNG frames (`tools/animforge/models/<name>/<action>/<facing>/NN.png`) into the
  client's animation files; `tools/shardpack/` builds the interface/art pack.
- **Installer:** `client-package/build-game.ps1` -> `client-package/dist/Shardwalker-Setup.exe`, published as GitHub
  releases. **Latest: v0.4 (5 Dec 2026).**

Owner's docs (outside the repo): `OneDrive\Documents\UO Shard Docs\` (session notes, panels/ review sheets).
3D sources are archived (not used) in `OneDrive\Documents\UO Shard Art\3D Models Archive 2026-12-04`.

## 2. Current state (what is live)

- **Hand-drawn starting figure** (man body 2012, woman 2013) replaces the old 3D figure for classless players,
  Adventurers and the "starting look". Whole drawn outfit bodies, swapped in by the client:
  - armour sets (chosen by the worn **chest piece's material**): Leather 2014/2015, Studded 2016/2017, Chainmail
    2018/2019, Plate 2020/2021;
  - robes: Robe 2022/2023, Mage Robe 1014/1015, Archmage Regalia 1016/1017 (tiers need items, see 5.3).
  - Held-item layers on the drawn bodies: sword 2024/2025, kite shield 2026/2027, staff 2028/2029, bow 2030/2031,
    axe 2032/2033, small blade 2034/2035, mace 2036/2037, crossbow 2038/2039, spear 2040/2041, buckler 2042/2043,
    spellbook 1018/1019, holy symbol 1020/1021, lantern 1022/1023, bone totem 1024/1025.
  - Dye: outfit bodies are drawn with cloth in pure greys and always drawn with partial hue (only greys take dye).
  - Wiring: server `Custom/Classes/ShardClasses.cs` (`StartingBody`, setting `shard.classes.drawnFigure`),
    `Custom/Creatures/Human3D.cs` (`BodyFor` -> drawn); client `ShardHeldEquipment.cs` (`TryDrawnOutfit`,
    `IsDrawnFigure`, `IsDrawnOutfit`), data `client-package/classicuo-patches/requests/player-armor/layers.json`
    (`"drawn"`, `"drawnRobes"`) and `weapons3d.json` (bodies 2012/2013 -> item layers).
- **All 15 former Mixamo 3D NPCs/bosses are redrawn by hand** (guard, brigand, hired fighter, paladin, ranger,
  protector, cursed, savage, shaman, evil mage lord, brute, Winter Tyrant, Crypt Queen, Bone King, Daemon Prince),
  plus Hydra, Giant Toad, Bull Frog, Red Solen Worker (new body 1815). **No creature uses a stand-in any more**
  (`Custom/Creatures/CreatureModels.cs` `_standIns` is empty).
- **Britain training yard** (`Custom/Town/TrainingYard.cs`): 2 dummies + archery butte at (1412,1541), train weapon
  skills to 50; all dummies also train Tactics and Anatomy (`Items/Addons/TrainingDummies.cs`).
- Stat gain x1.2 (`stats.gainChanceMultiplier` in `Distribution/Configuration/modernuo.json`, not in git).
- Champion spawns scale with players; bear form armour shows in status; class mentors on class models.

## 3. How to build, deploy and release

**Rules from the owner (always):** restart the live server only when the owner says **"deploy"**; wait for a world
save line ("Writing world save snapshot done", every 10 min) before stopping; back up `Distribution/Saves` first;
install client files only while the play-test client is **closed**; never commit Mixamo files or carved real-map data
(public repo); ask before spending Scenario credits and report the running total.

1. Art: `cd tools/animforge && ../.venv/Scripts/python.exe animforge.py build --models models --out ../../Distribution/ClientArt --bodytable ../../Distribution/Data/bodyTable.cfg`
   then `tools/.venv/Scripts/python.exe tools/shardpack/shardpack.py build --uo "C:/Program Files (x86)/Electronic Arts/Ultima Online Classic"` (~10 min).
2. Client (when client code changed): in `classicuo-src`,
   `dotnet publish src/ClassicUO.Client -c Release -p:NativeLib=Shared -p:OutputType=Library -r win-x64 -o ../classicuo-build`
   (needs `Microsoft Visual Studio/Installer` on PATH), then `git diff > <repo>/client-package/classicuo-patches/classicuo-shard.patch`.
3. Server: wait for a save, stop the `dotnet ModernUO.dll` process, `cp -r Distribution/Saves ../save-backups/before-deploy-<date>`,
   `dotnet run --project Projects/BuildTool/BuildTool.csproj -- release win x64`, start
   `cmd /c "cd /d <repo>\Distribution && dotnet ModernUO.dll >> server-console.log 2>&1"`; check the log for
   "reskinned N creatures" and no errors.
4. Install into the play-test client (`uo-shard-client/My Shard Local Test`): copy `Distribution/ClientArt/{anim7.idx,anim7.mul,bodyconv-shard.def,models.json}`
   and `ShardPack/*` to its `ClientArt`, `classicuo-build/cuo.dll` to `ClassicUO/`, and `requests/player-armor/*` to
   `ClassicUO/Data/Client/player-armor/`.
5. Release: `client-package/build-game.ps1`, then `tools/traveltest/run.ps1` (headless end-to-end, must be 28/28),
   update `client-package/dist/RELEASE-NOTES.md` (new "New in this build" section on top), show the owner, then
   `gh release create vX.Y Shardwalker-Setup.exe --target shard/custom-features --notes-file RELEASE-NOTES.md --latest`.

Compile checks: server `dotnet build Projects/UOContent/UOContent.csproj -c Release -p:BuildProjectReferences=false`
(a "file locked" copy error is normal while the server runs; only `error CS` matters).

## 4. The art helper

A separate drawing helper works from **`tools/animforge/ORDERS.md`** (standing queue, self-check, push rules) and
`tools/animforge/REDO-LIST.md`. He pushes one branch per finished item (`art/redraw-<folder>`, `art/drawn-*`).
To process his work: fetch, build one review sheet per batch (stand/walk/run/attack/die at 2x), check frame counts,
merge into `shard/custom-features` (ORDERS.md/REDO-LIST.md conflicts: keep both log lines, one row per character,
"done" wins), push. Corrections go as **`FIX:` lines at the top of ORDERS.md**, not in chat; he does them first.

**Scope rule (important, learned the hard way):** NPCs/bosses get only their own actions (~200-345 frames: stand,
walk_armed, run_armed, walk_warmode, gethit, die1, fidget1 + their attacks; AnimForge borrows the rest). Players and
the drawn figure need all 35 actions (1,020 frames). Monsters ~150-225. Check counts before every brief.

Open art item: **FIX** in ORDERS.md for the red solen worker's die1 frames (abdomen cut off). Optional, undecided by
the owner: mounted ostards, hand-drawn large paperdoll pictures, plain-figure clothes in greys (dyeable).

## 5. Next work (in the owner's order)

### 5.1 Armour as whole sets (next task)
Owner's design: armour is **one item per set**, four sets only: **Leather, Studded, Chainmail, Plate** (no bone;
bone keeps converting to studded). Bought and crafted a whole set at a time; the set is the look (already wired: the
client picks the drawn set from the chest item's material).
- New items (e.g. `LeatherArmourSet`... in `Custom/Items/`): one `BaseArmor` each on the chest layer, armour value
  of a full old set; resource/quality/magic like other armour.
- Combat: one item must protect every hit location (`BaseWeapon.AbsorbDamage` picks a random location piece) and the
  status armour (`PlayerMobile.ArmorRating`/`WornArmorRating`) must count the full set.
- Old pieces convert at startup (`Custom/Combat/GearSet.cs` already converts old kinds): each character's worn
  pieces -> one set of the material most worn (best quality/magic kept); loose pieces in packs/banks -> sets.
- Everything that hands out armour: `Custom/Misc/StarterKit.cs` (`ArmourChoiceTicket`), vendors (SBInfo files),
  crafting (DefBlacksmithy/DefTailoring), `Custom/Classes/ClassGear.cs` limits, `Custom/Creatures/Human3D.cs`
  outfits, `Custom/Pets/HeroCompanion.cs`, story foes (`Custom/Prologue/StoryQuests.cs`).
- Client: no change needed for the look as long as the set item's tiledata name contains its material (MaterialOf
  in `ShardHeldEquipment.cs` reads the name) and it sits on the Torso layer.

### 5.2 Crafter tokens instead of gear drops
Remove armour (and probably weapon) drops from loot (`Misc/LootPack.cs`, creature `GenerateLoot`), and drop a
**crafter token** currency instead, collected like gold and spent at the crafter vendor for sets and weapons.
Ask the owner for drop rates and prices before coding.

### 5.3 Items for the drawn extras
Art is done and wired, items are missing: **Mage Robe** and **Archmage Regalia** (robe items; add their item
graphics to `layers.json` `"drawnRobes"` -> `"magerobe"`/`"regalia"`), **holy symbol** and **bone totem**
(off-hand items; add their names to `weapons3d.json` `"graphics"`). Caster tiers: small armour + growing caster
bonus, tailor-made, token-bought.

### 5.4 Smaller loose ends
- Map helper's stitched test region (branch `task-carving`, `tools/worldgen/CARVING.md`): owner hasn't walked it.
- `UO Shard Docs\Class Guide 2026-12-02` is out of date (hero abilities, Adventurer, forms, new Bulwark/Cleric).

## 6. Owner preferences

Short, plain answers; one recommendation, not a survey. Focus is 2D art and bug fixes; no new 3D or Scenario spend
unless asked (Scenario at 2,468 credits this month, 1,500/month plan). The owner is cost-conscious: show a small
sample before any big build-out, and scope every brief. Never deploy or publish without the owner's word.

## 7. Key files

| Area | File |
|---|---|
| Classes, looks, starting body | `Projects/UOContent/Custom/Classes/ShardClasses.cs`, `ClassGear.cs` |
| Creature models / stand-ins | `Projects/UOContent/Custom/Creatures/CreatureModels.cs`, `Human3D.cs` |
| Gear conversion | `Projects/UOContent/Custom/Combat/GearSet.cs`, `ArmorSet.Map.cs`, `WeaponSet.Map.cs` |
| Starter kit | `Projects/UOContent/Custom/Misc/StarterKit.cs` |
| Training yard | `Projects/UOContent/Custom/Town/TrainingYard.cs` |
| Client outfit/held drawing | `classicuo-src/src/ClassicUO.Client/Game/GameObjects/Views/ShardHeldEquipment.cs`, `MobileView.cs`, `UI/Controls/PaperDollInteractable.cs` |
| Client data | `client-package/classicuo-patches/requests/player-armor/` |
| Art queue | `tools/animforge/ORDERS.md`, `REDO-LIST.md`, `MODELS.md` (body numbers), `guides/preclass-2d-drawn/README.md` |
| Release | `client-package/build-game.ps1`, `client-package/dist/RELEASE-NOTES.md` (git-ignored), `tools/traveltest/run.ps1` |
