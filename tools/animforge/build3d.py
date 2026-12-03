"""Builds the 3D pre-class character into game art: the body, every armour piece as its own layer, and the hand grips.

    C:/Users/jmsbl/.cache/spritecast/venv/Scripts/python.exe tools/animforge/build3d.py [--char preclass-male] [--only base,leather]

From tools/animforge/3d/<char>/mixamo/ (Mixamo rigs and moves - kept out of git):
  base.fbx                    the plain body, rigged ("With Skin")
  leather.fbx, studded.fbx, chain.fbx, plate.fbx, bone.fbx   the same body in each armour set, rigged
  the moves ("Without Skin"), by Mixamo's name or the action's own name (see ACTIONS)
Writes:
  models/<body model>/<action>/<dir>/NN.png          the body (missing actions borrow at build time, as for any model)
  models/armor3d-<char>-<material>-<slot>/...       one people-kind model per material and slot: only that piece's pixels
  client-package/classicuo-patches/requests/player-armor/layers.json   body -> material -> slot -> armour layer body
  client-package/classicuo-patches/requests/player-armor/moving.json   per-frame weapon grips (from the 3D hands)
Then run animforge.py build as usual.
"""
import argparse, json, math, os, shutil, subprocess, sys, tempfile
from pathlib import Path

HERE = Path(__file__).resolve().parent
REPO = HERE.parents[1]
sys.path.insert(0, str(HERE))
import animforge  # noqa: E402
import animmul as am  # noqa: E402

CHARS = {
    # 3D character -> body model folder, body number, first armour layer body, rig file, moves folder, height (m)
    # base.fbx is the bare body (underclothes, barefoot; 3 Dec 2026); the old shirted one is base-shirted.fbx.bak.
    # "cloth": the first of three clothing layer bodies (shirt, pants, shoes), cut from shirt/pants/boots.fbx
    "preclass-male": {"model": "preclass-human", "body": 1072, "layers": 1860, "rig": "base.fbx", "cloth": 1962,
                      "moves": "preclass-male", "height": 1.75, "px": 71},
    # robed bodies: wearing a robe swaps the whole body for this model (the client draws it in place of the body,
    # dyed by the robe; only its grey cloth takes the dye). Replaces the old robe layer over the body for the male.
    "robed-male": {"model": "robe3d-preclass-male", "body": 1886, "layers": None, "rig": "robe-closed.fbx",
                   "rigs_from": "preclass-male", "moves": "preclass-male", "height": 1.75, "px": 71,
                   "name": "Robed pre-class man (whole body)", "grips": False, "whole_robe": 1072},
    "robed-female": {"model": "robe3d-preclass-female", "body": 1887, "layers": None, "rig": "robe-hooded-female.fbx",
                     "rig_dir": "preclass-female", "moves": "preclass-male", "height": 1.65, "px": 71,
                     "name": "Robed pre-class woman, hood up (whole body)", "grips": False, "whole_robe": 1007},
    # the female pre-class body: her own bare model (base_rig); the armour and clothing are the male rigs reshaped
    # (shoulders in, hips out: layer_morph) and sized by her bones (fit_ref)
    "preclass-female": {"model": "preclass-human-female", "body": 1007, "layers": 1930, "rig": "base.fbx", "cloth": 1965,
                        "base_rig": "preclass-female/base-woman.fbx", "fit_ref": "preclass-female/base-woman.fbx",
                        "rigs_from": "preclass-male", "moves": "preclass-male", "height": 1.65, "px": 71,
                        "layer_morph": {"shoulder": 0.86, "hip": 1.14}},
    # Mixamo's own prebuilt characters (already rigged; kept out of git in "3d/prebuilt models")
    "castle-guard": {"model": "guard-3d", "body": 1888, "layers": None, "rig": "castle_guard_01.fbx",
                     "rig_dir": "prebuilt models", "moves": "preclass-male", "height": 1.8, "px": 71,
                     "name": "Castle guard (Mixamo, town guards)", "grips": False},
    "brigand": {"model": "brigand-3d", "body": 1956, "layers": None, "rig": "brigand.fbx", "rig_dir": "prebuilt models",
                "moves": "preclass-male", "height": 1.8, "px": 71, "name": "Brigands (Mixamo prebuilt)", "grips": False},
    "cursed": {"model": "cursed-3d", "body": 1957, "layers": None, "rig": "cursed.fbx", "rig_dir": "prebuilt models",
                "moves": "preclass-male", "height": 1.75, "px": 71, "name": "the Cursed (Mixamo prebuilt)", "grips": False},
    "savage": {"model": "savage-3d", "body": 1958, "layers": None, "rig": "savage.fbx", "rig_dir": "prebuilt models",
                "moves": "preclass-male", "height": 1.8, "px": 71, "name": "Savages and savage riders (Mixamo prebuilt)", "grips": False},
    "savageshaman": {"model": "savage-shaman-3d", "body": 1959, "layers": None, "rig": "savageshaman.fbx", "rig_dir": "prebuilt models",
                "moves": "preclass-male", "height": 1.75, "px": 71, "name": "Savage shamans (Mixamo prebuilt)", "grips": False},
    "hiredfighter": {"model": "hired-fighter-3d", "body": 1960, "layers": None, "rig": "hiredfighter.fbx", "rig_dir": "prebuilt models",
                "moves": "preclass-male", "height": 1.8, "px": 71, "name": "Hired fighters (Mixamo prebuilt)", "grips": False},
    "protector": {"model": "protector-3d", "body": 1961, "layers": None, "rig": "protector.fbx", "rig_dir": "prebuilt models",
                "moves": "preclass-male", "height": 1.85, "px": 71, "name": "Protectors (Mixamo prebuilt)", "grips": False},
    "warrok": {"model": "orc-3d", "body": 1889, "layers": None, "rig": "Warrok W Kurniawan.fbx", "rig_dir": "prebuilt models",
                 "moves": "preclass-male", "height": 2.0, "px": 62, "name": "Orcs (Mixamo Warrok)", "grips": False},
    "mutant": {"model": "ogre-3d", "body": 1890, "layers": None, "rig": "Mutant.fbx", "rig_dir": "prebuilt models",
                 "moves": "preclass-male", "height": 2.2, "px": 62, "name": "Ogres (Mixamo Mutant)", "grips": False},
    "skeletonzombie": {"model": "zombie-3d", "body": 1891, "layers": None, "rig": "Skeletonzombie T Avelange.fbx", "rig_dir": "prebuilt models",
                 "moves": "preclass-male", "height": 1.75, "px": 62, "name": "Zombies and ghouls (Mixamo)", "grips": False},
    "vampire": {"model": "vampire-3d", "body": 1892, "layers": None, "rig": "Vampire A Lusth.fbx", "rig_dir": "prebuilt models",
                 "moves": "preclass-male", "height": 1.85, "px": 62, "name": "Evil mage lords (Mixamo Vampire)", "grips": False},
    "parasite": {"model": "parasite-3d", "body": 1893, "layers": None, "rig": "Parasite L Starkie.fbx", "rig_dir": "prebuilt models",
                 "moves": "preclass-male", "height": 1.9, "px": 62, "name": "Rotting corpses (Mixamo Parasite)", "grips": False},
    "paladin": {"model": "paladin-3d", "body": 1894, "layers": None, "rig": "Paladin WProp J Nordstrom.fbx", "rig_dir": "prebuilt models",
                 "moves": "preclass-male", "height": 1.8, "px": 71, "name": "Paladin hirelings (Mixamo, own sword and shield)", "grips": False},
    "erika": {"model": "erika-3d", "body": 1895, "layers": None, "rig": "Erika Archer With Bow Arrow.fbx", "rig_dir": "prebuilt models",
                 "moves": "preclass-male", "height": 1.7, "px": 71, "name": "Ranger hirelings (Mixamo Erika, own bow)", "grips": False},
    "pumpkinhulk": {"model": "pumpkinhulk-3d", "body": 1896, "layers": None, "rig": "Pumpkinhulk L Shaw.fbx", "rig_dir": "prebuilt models",
                 "moves": "preclass-male", "height": 2.2, "px": 62, "name": "Pumpkin hulk (Mixamo, a Halloween boss)", "grips": False},
    "boss1": {"model": "boss-winter-tyrant-3d", "body": 1897, "layers": None, "rig": "boss1.fbx", "rig_dir": "prebuilt models",
                 "moves": "preclass-male", "height": 2.4, "px": 62, "name": "the Winter Tyrant (Mixamo)", "grips": False},
    "boss2": {"model": "boss-crypt-queen-3d", "body": 1898, "layers": None, "rig": "boss2.fbx", "rig_dir": "prebuilt models",
                 "moves": "preclass-male", "height": 2.1, "px": 62, "name": "the Crypt Queen (Mixamo)", "grips": False},
    "boss3": {"model": "boss-bone-king-3d", "body": 1899, "layers": None, "rig": "boss3.fbx", "rig_dir": "prebuilt models",
                 "moves": "preclass-male", "height": 2.1, "px": 62, "name": "the Bone King (Mixamo)", "grips": False},
    "daemon": {"model": "boss-daemon-prince-3d", "body": 1955, "layers": None, "rig": "daemon.fbx", "rig_dir": "prebuilt models",
                 "moves": "preclass-male", "height": 2.3, "px": 62, "name": "the Daemon Prince (Mixamo)", "grips": False},
    "monster-biped": {"model": "brute-3d", "body": 1885, "layers": None, "rig": "brute.fbx",
                      "moves": "preclass-male", "height": 2.1, "name": "Brute (3D monster base)"},
}
MATERIALS = ["leather", "studded", "chain", "plate", "bone"]
MAT_NAME = {"chain": "chainmail"}  # the client's material names
SLOTS = ["legs", "chest", "arms", "hands", "head"]
CLOTH = [("shirt", "shirt.fbx"), ("pants", "pants.fbx"), ("shoes", "boots.fbx")]  # client name, rig file

# action -> (frames, candidate move files (first found wins), options)
ACTIONS = {
    "stand": (1, ["idle", "Idle", "Standing Idle"], {"t0": 0, "t1": 0.01}),
    "walk_unarmed": (8, ["walk", "Walking"], {}),
    "walk_armed": (8, ["walk_armed", "Sword And Shield Walk"], {}),
    "run_unarmed": (8, ["run", "Running"], {}),
    "run_armed": (8, ["run_armed", "Sword And Shield Run"], {}),
    "walk_warmode": (8, ["walk_warmode", "Sword And Shield Walk", "walk_armed"], {}),
    "stand_onehanded": (1, ["stand_onehanded", "Sword And Shield Idle", "Fight Idle"], {"t0": 0, "t1": 0.01}),
    "stand_twohanded": (1, ["stand_twohanded", "Great Sword Idle"], {"t0": 0, "t1": 0.01}),
    "attack_onehanded": (7, ["slash", "Sword And Shield Slash"], {}),
    # UO's actions 10 and 11 are the one-handed PIERCE (daggers, kryss) and BASH (maces) swings, not punches;
    # fists use 31 (attack_unarmed_walk in animmul's names)
    "attack_unarmed1": (7, ["attack_unarmed1", "Bayonet Stab"], {}),
    "attack_unarmed2": (7, ["attack_unarmed2", "Sword And Shield Slash upslash"], {}),
    "attack_unarmed_walk": (6, ["attack_unarmed_walk", "Punching"], {}),
    "attack_twohanded_down": (6, ["attack_twohanded_down", "Great Sword Slash", "Great Sword Attack"], {}),
    "attack_twohanded_wide": (6, ["attack_twohanded_wide", "Great Sword High Spin Attack", "Sword And Shield Slash upslash"], {}),
    "attack_twohanded_jab": (6, ["attack_twohanded_jab", "Bayonet Stab", "Standing Melee Attack Horizontal"], {}),
    "attack_bow": (6, ["attack_bow", "Standing Draw Arrow"], {}),
    "attack_crossbow": (6, ["attack_crossbow", "Shooting Arrow", "Firing Rifle"], {}),
    "cast_directed": (6, ["cast_directed", "Standing 1H Magic Attack 01", "standing 1H cast spell 01"], {}),
    "cast_area": (6, ["cast_area", "Standing 2H Magic Area Attack 01", "Standing 2H Cast Spell 01", "Standing 2H Magic Attack 01"], {}),
    "gethit": (6, ["gethit", "Hit Reaction", "Reaction"], {}),
    "die1": (6, ["die1", "Dying", "Sword And Shield Death"], {"end": True}),
    "die2": (6, ["die2", "Falling Back Death", "Dying Backwards"], {"end": True}),
    "fidget1": (6, ["fidget1", "Looking Around", "Happy Idle"], {}),
    "fidget2": (6, ["fidget2", "Bored", "Sad Idle"], {}),
    "fidget3": (6, ["fidget3", "Arm Stretching", "Fight Idle"], {}),
    "emote_bow": (6, ["emote_bow", "Quick Formal Bow"], {}),
    "emote_salute": (6, ["emote_salute", "Salute"], {}),
    # mounted: a sitting pose over the saddle (the client draws the horse under shard bodies)
    "onmount_stand": (1, ["ride", "Male Sitting Pose"], {"t0": 0, "t1": 0.01}),
    "onmount_ride_slow": (6, ["ride", "Male Sitting Pose"], {}),
    "onmount_ride_fast": (6, ["ride", "Male Sitting Pose"], {}),
}

PY = str(Path.home() / ".cache/spritecast/venv/Scripts/python.exe")


def find_moves(mixamo):
    files = {}
    for f in sorted(mixamo.rglob("*.fbx"), key=lambda f: len(f.parts)):  # top-level files win over packs
        if f.stem.lower() not in files and f.stem.lower() not in ("base", "leather", "studded", "chain", "plate", "bone",
                                                                          "shirt", "pants", "boots", "robe", "robe-closed"):
            files[f.stem.lower()] = f
    found = {}
    for action, (frames, names, opts) in ACTIONS.items():
        for n in names:
            if n.lower() in files:
                found[action] = files[n.lower()]
                break
    return found


def spec_for(character, moves, out, layer=None, height=1.75, morph=None, skin=None, px=62, fit_ref=None, cloth=False):
    actions = {}
    for action, path in moves.items():
        frames, _, opts = ACTIONS[action]
        cfg = {"clip": str(path).replace("\\", "/"), "frames": frames}
        if "t0" in opts:
            cfg["t0"], cfg["t1"] = opts["t0"], opts["t1"]
        if opts.get("end"):
            cfg["end"] = True
        actions[action] = cfg
    spec = {"character": str(character).replace("\\", "/"), "out": str(out).replace("\\", "/"), "actions": actions,
            "height_m": height, "height_px": px}
    if layer:
        spec["layer"] = str(layer).replace("\\", "/")
        spec["fit_ref"] = str(fit_ref or Path(character).parent / "base.fbx").replace("\\", "/")  # sized by the plain body's bones
        spec["inflate"] = 0.006 if cloth else 0.012  # metres: armour sits on top of the body, a little bigger than it
        spec["inflate_head"] = 0 if cloth else 0.03  # the helm over the hair (more bloated the face under caps)
        if cloth:
            spec["cloth"] = True  # only the grey cloth is kept (render3d.cloth_layer)
        if Path(character).stem in ("leather", "studded"):
            spec["tuck"] = True  # their own light undershirt: tucked (render3d.tuck_own_shirt)
    if morph:
        spec["morph"] = dict(morph)
        if layer:
            spec["morph"].pop("chest", None)  # armour keeps its own shape; the chest shape is for the plain body
    if skin:
        spec["texture"] = str(skin).replace("\\", "/")
    return spec


def render(spec):
    with tempfile.NamedTemporaryFile("w", suffix=".json", delete=False) as f:
        json.dump(spec, f)
        path = f.name
    subprocess.run([PY, str(HERE / "render3d.py"), path], check=True)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--char", default="preclass-male")
    ap.add_argument("--only", help="base and/or materials, e.g. base,leather")
    ap.add_argument("--actions", help="re-render only these actions, e.g. die1,die2 (the others are kept)")
    a = ap.parse_args()
    ch = CHARS[a.char]
    model_name, body, first_layer = ch["model"], ch["body"], ch["layers"]
    src = HERE / "3d" / ch["rig_dir"] if ch.get("rig_dir") else HERE / "3d" / ch.get("rigs_from", a.char) / "mixamo"
    moves = find_moves(HERE / "3d" / ch["moves"] / "mixamo")
    all_moves = dict(moves)
    if a.actions:
        moves = {k: v for k, v in moves.items() if k in a.actions.split(",")}
    print(f"{len(moves)} actions have a move: {', '.join(moves)}")
    only = set(a.only.split(",")) if a.only else None
    model_dir = HERE / "models" / model_name

    if not only or "base" in only:
        # the body: clear the old action folders (they're in git), render the new ones
        model_dir.mkdir(parents=True, exist_ok=True)
        for d in model_dir.iterdir():
            if d.is_dir() and (not a.actions or d.name in moves):
                shutil.rmtree(d)
        if not (model_dir / "model.json").exists():
            (model_dir / "model.json").write_text(json.dumps({"name": ch.get("name", a.char), "body": body, "kind": "people",
                                                              "anchor": [72, 82]}, indent=2))
        body_rig = HERE / "3d" / ch["base_rig"] if ch.get("base_rig") else src / ch["rig"]
        render(spec_for(body_rig, moves, model_dir, height=ch["height"], px=ch.get("px", 62), morph=ch.get("morph"),
                        skin=(HERE / "3d" / ch["skin"]) if ch.get("skin") else None))
        (HERE / "3d" / a.char).mkdir(parents=True, exist_ok=True)
        if ch.get("whole_robe"):
            import steel
            from PIL import Image
            for p in model_dir.rglob("*.png"):
                steel.cloth_grey(Image.open(p).convert("RGBA")).save(p)
            cfg = json.loads((model_dir / "model.json").read_text()); cfg["whole"] = True
            (model_dir / "model.json").write_text(json.dumps(cfg, indent=2))
            lj = REPO / "client-package" / "classicuo-patches" / "requests" / "player-armor" / "layers.json"
            allx = json.loads(lj.read_text())
            allx["bodies"].setdefault(str(ch["whole_robe"]), {})["robe"] = {"robe": body, "whole": 1}
            lj.write_text(json.dumps(allx, indent=1))
        hp = HERE / "3d" / a.char / "hands.json"
        new = json.loads((model_dir / "hands.json").read_text())
        if a.actions and hp.exists():
            old = json.loads(hp.read_text()); old.update(new); new = old
        hp.write_text(json.dumps(new)); (model_dir / "hands.json").unlink()

    layers = {}
    lmorph = ch.get("morph") or ch.get("layer_morph")
    fit = HERE / "3d" / ch["fit_ref"] if ch.get("fit_ref") else None
    for mi, mat in enumerate(MATERIALS if first_layer else []):
        rig = src / f"{mat}.fbx"
        if not rig.exists() or (only and mat not in only):
            if rig.exists():
                layers[MAT_NAME.get(mat, mat)] = {s: first_layer + mi * 5 + si for si, s in enumerate(SLOTS)}
            continue
        tmp = Path(tempfile.mkdtemp())
        render(spec_for(rig, moves, tmp, layer=model_dir, height=ch["height"], px=ch.get("px", 62), morph=lmorph, fit_ref=fit))
        for si, slot in enumerate(SLOTS):
            n = first_layer + mi * 5 + si
            md = HERE / "models" / f"armor3d-{a.char}-{mat}-{slot}"
            if md.exists() and not a.actions:
                shutil.rmtree(md)
            for action in moves:
                for d in am.DIRECTIONS:
                    o = md / action / d
                    if o.exists():
                        shutil.rmtree(o)
                    o.mkdir(parents=True, exist_ok=True)
                    for f in sorted((tmp / action / d).glob(f"*-{slot}.png")):
                        shutil.copy(f, o / (f.name.split("-")[0] + ".png"))
            (md / "model.json").write_text(json.dumps({
                "name": f"{a.char} {mat} {slot} (3D armour layer)", "body": n, "kind": "people", "anchor": [72, 82]}, indent=2))
        layers[MAT_NAME.get(mat, mat)] = {s: first_layer + mi * 5 + si for si, s in enumerate(SLOTS)}
        shutil.rmtree(tmp)

    # clothing: shirt, pants and shoes, each one whole layer (only its grey cloth), dyed in game as a partial hue
    for ci, (name, file) in enumerate(CLOTH if ch.get("cloth") else []):
        rig = src / file
        n = ch["cloth"] + ci
        if rig.exists() and (not only or name in only or "cloth" in only):
            import steel
            from PIL import Image
            md = HERE / "models" / f"cloth3d-{a.char}-{name}"
            if md.exists() and not a.actions:
                shutil.rmtree(md)
            render(spec_for(rig, moves, md, layer=model_dir, height=ch["height"], px=ch.get("px", 62), morph=lmorph,
                            fit_ref=fit, cloth=True))
            (md / "hands.json").unlink(missing_ok=True)
            for f in md.rglob("*.png"):
                steel.cloth_grey(Image.open(f).convert("RGBA")).save(f)
            (md / "model.json").write_text(json.dumps({
                "name": f"{a.char} {name} (3D clothing layer)", "body": n, "kind": "people", "anchor": [72, 82]}, indent=2))
        if rig.exists():
            layers.setdefault("cloth", {})[name] = n

    # the robe: one whole piece over everything (UO's outer torso layer), so one layer body, not five
    robe = src / "robe.fbx"
    if ch.get("robe") and robe.exists():
        if not only or "robe" in only:
            tmp = Path(tempfile.mkdtemp())
            render(spec_for(robe, moves, tmp, layer=model_dir, height=ch["height"], px=ch.get("px", 62), morph=ch.get("morph")))
            md = HERE / "models" / f"robe3d-{a.char}"
            if md.exists() and not a.actions:
                shutil.rmtree(md)
            from PIL import Image
            for action in moves:
                for d in am.DIRECTIONS:
                    o = md / action / d
                    if o.exists():
                        shutil.rmtree(o)
                    o.mkdir(parents=True, exist_ok=True)
                    for f in sorted((tmp / action / d).glob("[0-9][0-9].png")):
                        # everything but the head: the face and hair stay the body's, never dyed with the robe
                        im = None
                        for slot in SLOTS:
                            if slot == "head":
                                continue
                            part = Image.open(tmp / action / d / f"{f.stem}-{slot}.png").convert("RGBA")
                            im = part if im is None else Image.alpha_composite(im, part)
                        im.save(o / f.name)
            (md / "model.json").write_text(json.dumps({
                "name": f"{a.char} robe (3D clothing layer)", "body": ch["robe"], "kind": "people", "anchor": [72, 82]}, indent=2))
            shutil.rmtree(tmp)
        layers["robe"] = {"robe": ch["robe"]}

    req = REPO / "client-package" / "classicuo-patches" / "requests" / "player-armor"
    lj = req / "layers.json"
    allx = json.loads(lj.read_text()) if lj.exists() else {"note": "3D armour layer bodies per body, material and slot (build3d.py)", "bodies": {}}
    if layers:
        allx["bodies"].setdefault(str(body), {}).update(layers)
    lj.write_text(json.dumps(allx, indent=1))

    if ch.get("grips") is False:
        print("done (no weapon grips: this character carries its own): run animforge.py build next")
        return
    # weapon grips for every action the client can play: borrowed actions use the grips of the action they borrow
    hands = json.loads((HERE / "3d" / a.char / "hands.json").read_text())
    model = animforge.load_model(str(model_dir))
    resolved = animforge.resolve(model)
    grips = {}
    for action in am.PEOPLE_ACTIONS:
        use = resolved.get(action)
        if use not in hands:
            continue
        g = {}
        for d, frames in hands[use].items():
            row = []
            for h in frames:
                if not h.get("hand") or not h.get("fore"):
                    row.append(None)
                    continue
                hx, hy = h["hand"][0], h["hand"][1]
                ix, iy = (h["index"] or h["hand"])[0], (h["index"] or h["hand"])[1]
                tx, ty = hx - h["fore"][0], hy - h["fore"][1]
                ang = math.degrees(math.atan2(-tx, -ty)) if abs(tx) + abs(ty) > 0.01 else 0.0
                off = [round(h["lhand"][0], 1), round(h["lhand"][1], 1)] if h.get("lhand") else None
                row.append([round((hx + ix) / 2, 1), round((hy + iy) / 2, 1), round(ang, 1), off])
            g[d] = row
        grips[action] = g
    mj = req / "moving.json"
    mv = json.loads(mj.read_text()) if mj.exists() else {"bodies": {}}
    mv["note"] = ("Per-frame grips [x, y, weaponAngle, offHand [x, y]] on the 144x112 frame (anchor 72,82), by body, "
                  "action, facing; 3D bodies from build3d.py, painted ones from sword_grips.py")
    mv["bodies"][str(body)] = grips
    mj.write_text(json.dumps(mv, indent=1))
    print("done: run animforge.py build next")


if __name__ == "__main__":
    main()
