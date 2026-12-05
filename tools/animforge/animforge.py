"""AnimForge: turns drawn PNG frames into new creature/NPC models for the shard.

Commands
  export   Saves an existing body's frames as PNGs (templates and reference for artists).
           These come from your own UO install and are for local reference only: never
           ship or share them.
  build    Packs every model folder into anim7.idx / anim7.mul plus the files the client
           and server need. Nothing in the UO install is changed.
  check    Lists each model and which actions are drawn or borrowed, without writing.

Model folder (one per model, inside the models folder):
  model.json                {"name": "Bog Wight", "body": 1000, "kind": "monster"}
  walk/down/01.png          <action>/<direction>/<frame>.png
  walk/downleft/01.png      directions: down, downleft, left, upleft, up
  ...                       (the client mirrors them for the other three facings)

  kind: "monster" (22 actions), "animal" (13 actions) or "people" (35 actions).
  Frames are RGBA PNGs; pixels with alpha under 128 are transparent. All frames of a
  model should share one canvas size. The creature's feet (the tile it stands on) are
  at the bottom centre of the canvas, unless model.json sets "anchor": [x, y].
  Missing actions borrow a drawn one (see FALLBACKS), so a model can start with just
  walk, stand, attack1, gethit1 and die1.

Usage
  python animforge.py export --uo "<UO folder>" --body 1 --out templates/ogre
  python animforge.py build  --models models --out ../../Distribution/ClientArt
                             --bodytable ../../Distribution/Data/bodyTable.cfg
"""
import argparse
import json
import os
import sys

from PIL import Image

import animmul as am

FIRST_SHARD_BODY = 1000
LAST_SHARD_BODY = 1238  # 1100-1238 is the next free block in the client tables; the client caches bodies below 2048
# Bodies in this range that the official client already uses (mobtypes.txt / Bodyconv.def: gargoyle
# weapons, armor and wings). A shard model on one of these draws as the wrong art.
TAKEN_BODIES = {1026, 1027, 1028, 1029, 1030} | set(range(1032, 1052)) | set(range(1053, 1059)) | set(range(1062, 1072))
# Further blocks the official client doesn't use (checked against mobtypes.txt and Bodyconv.def).
EXTRA_BODY_BLOCKS = [(1310, 1324), (1326, 1348), (1350, 1399), (1652, 1671), (1744, 1758), (1763, 1899),
                     (1930, 1970), (1974, 2047)]

# action -> actions to borrow from, first drawn one wins.
FALLBACKS = {
    "monster": {
        "stand": ["walk"], "walk": ["stand"], "die2": ["die1"], "attack2": ["attack1"], "attack3": ["attack1"],
        "gethit1": ["stand"], "gethit2": ["gethit1", "stand"], "gethit3": ["gethit1", "stand"],
        "cast": ["attack1"], "misc1": ["stand"], "misc2": ["stand"], "misc3": ["stand"], "misc4": ["stand"],
        "stumble": ["gethit1", "stand"], "slapground": ["attack1"], "fidget1": ["stand"], "fidget2": ["fidget1", "stand"],
        "fly": ["walk"], "land": ["stand"], "dieinflight": ["die1"],
    },
    "animal": {
        "walk": ["run", "stand"], "run": ["walk"], "stand": ["walk"], "eat": ["stand"], "alert": ["stand"],
        "attack1": ["walk"], "attack2": ["attack1"], "gethit": ["stand"], "die1": ["liedown", "stand"],
        "die2": ["die1"], "fidget1": ["stand"], "fidget2": ["fidget1", "stand"], "liedown": ["die1", "stand"],
    },
    "people": {
        "walk_unarmed": ["walk_armed"], "walk_armed": ["walk_unarmed"], "run_unarmed": ["walk_unarmed"],
        "run_armed": ["run_unarmed", "walk_armed"], "stand": ["walk_unarmed"], "fidget1": ["stand"],
        "fidget2": ["fidget1", "stand"], "fidget3": ["fidget1", "stand"], "stand_onehanded": ["stand"],
        "stand_twohanded": ["stand_onehanded", "stand"], "attack_onehanded": ["attack_unarmed1"],
        "attack_unarmed1": ["attack_onehanded"], "attack_unarmed2": ["attack_unarmed1", "attack_onehanded"],
        "attack_twohanded_down": ["attack_onehanded"], "attack_twohanded_wide": ["attack_twohanded_down", "attack_onehanded"],
        "attack_twohanded_jab": ["attack_twohanded_down", "attack_onehanded"], "walk_warmode": ["walk_armed", "walk_unarmed"],
        "cast_directed": ["attack_unarmed1", "attack_onehanded"], "cast_area": ["cast_directed", "attack_unarmed1"],
        "attack_bow": ["attack_onehanded"], "attack_crossbow": ["attack_bow", "attack_onehanded"], "gethit": ["stand"],
        "die1": ["die2"], "die2": ["die1"], "onmount_ride_slow": ["stand"], "onmount_ride_fast": ["onmount_ride_slow"],
        "onmount_stand": ["stand"], "onmount_attack": ["attack_onehanded"], "onmount_attack_bow": ["attack_bow"],
        "onmount_attack_crossbow": ["attack_crossbow"], "onmount_slap_horse": ["onmount_stand"], "turn": ["stand"],
        "attack_unarmed_walk": ["walk_warmode", "walk_unarmed"], "emote_bow": ["stand"], "emote_salute": ["stand"],
    },
}
REQUIRED = {"monster": ["walk", "die1"], "animal": ["walk", "die1"], "people": ["walk_unarmed", "die1"]}
SLOT_START = {"monster": 0, "animal": 200, "people": 400}


# ---------------------------------------------------------------- export

def frame_to_image(frame, palette):
    img = Image.new("RGBA", (max(frame.width, 1), max(frame.height, 1)), (0, 0, 0, 0))
    px = img.load()
    for y, row in enumerate(frame.pixels):
        for x, v in enumerate(row):
            if v is not None:
                px[x, y] = palette[v] + (255,)
    return img


def export(uo, body, out, kind=None):
    anim = am.AnimFile.open(os.path.join(uo, "anim.idx"), os.path.join(uo, "anim.mul"))
    slot = body
    kind = kind or am.group_of(slot)
    actions = am.GROUPS[kind][0]
    base = am.GROUPS[kind][1](slot)

    # Put every frame on one shared canvas with the feet at the bottom centre, so the
    # templates line up exactly the way a model folder expects.
    found = []
    for a, action in enumerate(actions):
        for d, direction in enumerate(am.DIRECTIONS):
            data = anim.read_block(base + a * 5 + d)
            if data:
                palette, frames = am.decode_block(data)
                found.append((action, direction, palette, frames))
    if not found:
        sys.exit(f"Body {body} has no frames in anim.mul (it may live in the newer UOP files).")

    left = max(f.center_x for *_, fr in found for f in fr)
    right = max(f.width - f.center_x for *_, fr in found for f in fr)
    up = max(f.center_y + f.height for *_, fr in found for f in fr)
    down = max(-f.center_y for *_, fr in found for f in fr)
    half = max(left, right) + 2
    canvas_w, canvas_h = half * 2, up + max(down, 0) + 2
    foot = (half, up)

    for action, direction, palette, frames in found:
        folder = os.path.join(out, action, direction)
        os.makedirs(folder, exist_ok=True)
        for i, f in enumerate(frames, 1):
            canvas = Image.new("RGBA", (canvas_w, canvas_h), (0, 0, 0, 0))
            ax, ay = f.anchor
            canvas.paste(frame_to_image(f, palette), (foot[0] - ax, foot[1] - ay))
            canvas.save(os.path.join(folder, f"{i:02d}.png"))

    json.dump({"name": f"template from body {body}", "body": FIRST_SHARD_BODY, "kind": kind,
               "anchor": list(foot), "note": "Local reference only. Replace every frame with original art."},
              open(os.path.join(out, "model.json"), "w"), indent=2)
    print(f"Exported {sum(len(fr) for *_, fr in found)} frames of body {body} ({kind}) to {out}, "
          f"canvas {canvas_w}x{canvas_h}, feet at {foot}")


# ---------------------------------------------------------------- build

def load_model(folder):
    cfg_path = os.path.join(folder, "model.json")
    if not os.path.exists(cfg_path):
        return None
    cfg = json.load(open(cfg_path, encoding="utf-8"))
    kind = cfg.get("kind", "monster")
    if kind not in am.GROUPS:
        sys.exit(f"{folder}: kind must be monster, animal or people")
    body = int(cfg["body"])
    if not (FIRST_SHARD_BODY <= body <= LAST_SHARD_BODY or any(lo <= body <= hi for lo, hi in EXTRA_BODY_BLOCKS)):
        sys.exit(f"{folder}: body {body} isn't in a shard range ({FIRST_SHARD_BODY}-{LAST_SHARD_BODY} or "
                 f"{', '.join(f'{lo}-{hi}' for lo, hi in EXTRA_BODY_BLOCKS)})")
    if body in TAKEN_BODIES:
        sys.exit(f"{folder}: body {body} is already used by the official client; pick one from MODELS.md")

    drawn = {}
    for action in am.GROUPS[kind][0]:
        adir = os.path.join(folder, action)
        if not os.path.isdir(adir):
            continue
        dirs = {}
        for direction in am.DIRECTIONS:
            ddir = os.path.join(adir, direction)
            files = sorted(f for f in os.listdir(ddir) if f.lower().endswith(".png")) if os.path.isdir(ddir) else []
            if not files:
                sys.exit(f"{folder}: action '{action}' is missing direction '{direction}' (all 5 are needed)")
            dirs[direction] = [os.path.join(ddir, f) for f in files]
        drawn[action] = dirs

    unknown = [d for d in os.listdir(folder) if os.path.isdir(os.path.join(folder, d)) and d not in am.GROUPS[kind][0]]
    if unknown:
        sys.exit(f"{folder}: unknown action folder(s) {unknown}. Valid for {kind}: {', '.join(am.GROUPS[kind][0])}")
    missing = [a for a in REQUIRED[kind] if a not in drawn]
    # Armed NPCs can borrow their armed walk for the unarmed animation slot.
    if kind == "people" and "walk_armed" in drawn and "walk_unarmed" in missing:
        missing.remove("walk_unarmed")
    if missing:
        sys.exit(f"{folder}: draw at least {', '.join(REQUIRED[kind])} (missing {', '.join(missing)})")

    return {"folder": folder, "name": cfg.get("name", os.path.basename(folder)), "body": body, "kind": kind,
            "anchor": cfg.get("anchor"), "drawn": drawn}


def resolve(model):
    """action -> the drawn action it uses."""
    kind, drawn = model["kind"], model["drawn"]
    result = {}
    for action in am.GROUPS[kind][0]:
        if action in drawn:
            result[action] = action
            continue
        seen, queue = set(), list(FALLBACKS[kind].get(action, []))
        while queue:
            a = queue.pop(0)
            if a in seen:
                continue
            seen.add(a)
            if a in drawn:
                result[action] = a
                break
            queue += FALLBACKS[kind].get(a, [])
        else:
            result[action] = next(iter(drawn))
    return result


def pixels_of(img):
    """All pixel values, row by row (Pillow 14 renamed getdata)."""
    get = getattr(img, "get_flattened_data", None) or img.getdata
    return list(get())


def encode_direction(paths, anchor):
    images = [Image.open(p).convert("RGBA") for p in paths]

    # One palette per action+direction, shared by its frames (that's how the format works).
    opaque = [px[:3] for img in images for px in pixels_of(img) if px[3] >= 128]
    if not opaque:
        opaque = [(0, 0, 0)]
    strip = Image.new("RGB", (len(opaque), 1))
    strip.putdata(opaque)
    quant = strip.quantize(colors=256, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE)
    flat = quant.getpalette()[:768]
    palette = [tuple(flat[i:i + 3]) for i in range(0, len(flat), 3)]

    frames = []
    for img in images:
        w, h = img.size
        ax, ay = anchor or (w // 2, h - 1)
        bbox = img.getchannel("A").point(lambda a: 255 if a >= 128 else 0).getbbox()
        if not bbox:
            frames.append(am.Frame(0, 0, 0, 0, []))
            continue
        crop = img.crop(bbox)
        idx = crop.convert("RGB").quantize(palette=quant, dither=Image.Dither.NONE)
        cw, ch = crop.size
        alpha = pixels_of(crop.getchannel("A"))
        values = pixels_of(idx)
        pixels = [[values[y * cw + x] if alpha[y * cw + x] >= 128 else None for x in range(cw)] for y in range(ch)]
        # Frame anchor (feet) relative to the cropped picture: centerX = ax - left, centerY + height = ay - top.
        cx = ax - bbox[0]
        cy = (ay - bbox[1]) - ch
        frames.append(am.Frame(cx, cy, cw, ch, pixels))
    return am.encode_block(palette, frames)


def build(models_dir, out, bodytable, write=True):
    models = []
    for name in sorted(os.listdir(models_dir)):
        folder = os.path.join(models_dir, name)
        if os.path.isdir(folder):
            m = load_model(folder)
            if m:
                models.append(m)
    if not models:
        sys.exit(f"No model folders with a model.json in {models_dir}")

    bodies = [m["body"] for m in models]
    dupes = {b for b in bodies if bodies.count(b) > 1}
    if dupes:
        sys.exit(f"Two models use the same body number: {sorted(dupes)}")

    anim = am.AnimFile()
    next_slot = dict(SLOT_START)
    manifest = []
    for m in sorted(models, key=lambda m: m["body"]):
        kind = m["kind"]
        slot = next_slot[kind]
        next_slot[kind] += 1
        actions = am.GROUPS[kind][0]
        base = am.GROUPS[kind][1](slot)
        uses = resolve(m)
        frames_total = 0
        if write:
            for a, action in enumerate(actions):
                if uses[action] != action:
                    continue
                for d, direction in enumerate(am.DIRECTIONS):
                    paths = m["drawn"][action][direction]
                    frames_total += len(paths)
                    anim.append_block(base + a * 5 + d, encode_direction(paths, m["anchor"]))
            for a, action in enumerate(actions):
                src = uses[action]
                if src != action:
                    for d in range(5):
                        anim.alias_block(base + a * 5 + d, base + actions.index(src) * 5 + d)
        borrowed = {a: s for a, s in uses.items() if a != s}
        print(f"  {m['name']}: body {m['body']} ({kind}), {len(m['drawn'])} drawn actions, "
              f"{len(borrowed)} borrowed{f', {frames_total} frames' if write else ''}")
        manifest.append({"name": m["name"], "body": m["body"], "kind": kind, "slot": slot,
                         "drawn": sorted(m["drawn"]), "borrowed": borrowed})

    if not write:
        return

    os.makedirs(out, exist_ok=True)
    open(os.path.join(out, "anim7.idx"), "wb").write(anim.idx_bytes())
    open(os.path.join(out, "anim7.mul"), "wb").write(anim.mul)

    # Bodyconv lines: column 6 is anim7.mul. Play.cmd adds these to a copy of the
    # player's own Bodyconv.def at launch, so no game file is shipped or changed.
    with open(os.path.join(out, "bodyconv-shard.def"), "w", newline="\r\n") as f:
        f.write("\n# Shard custom models (generated by AnimForge): body, anim2..anim6 (-1 = unused), anim7 slot\n")
        for e in manifest:
            f.write(f"{e['body']}\t-1\t-1\t-1\t-1\t-1\t{e['slot']}\t# {e['name']}\n")

    json.dump({"generatedBy": "AnimForge", "models": manifest}, open(os.path.join(out, "models.json"), "w"), indent=2)
    if bodytable:
        update_bodytable(bodytable, manifest)
    print(f"Wrote {len(manifest)} model(s) to {out} ({len(anim.mul) // 1024} KB of art)")


BEGIN = "# BEGIN shard custom models (AnimForge)"
END = "# END shard custom models"
KIND_TO_TYPE = {"monster": "Monster", "animal": "Animal", "people": "Human"}


def update_bodytable(path, manifest):
    lines = open(path, encoding="utf-8").read().splitlines()
    if BEGIN in lines:
        lines = lines[:lines.index(BEGIN)] + lines[lines.index(END) + 1:]
    while lines and not lines[-1].strip():
        lines.pop()
    lines += ["", BEGIN] + [f"{e['body']}\t{KIND_TO_TYPE[e['kind']]}" for e in manifest] + [END]
    open(path, "w", encoding="utf-8", newline="\n").write("\n".join(lines) + "\n")


def main():
    ap = argparse.ArgumentParser()
    sub = ap.add_subparsers(dest="cmd", required=True)
    e = sub.add_parser("export")
    e.add_argument("--uo", required=True)
    e.add_argument("--body", type=int, required=True)
    e.add_argument("--kind", choices=list(am.GROUPS))
    e.add_argument("--out", required=True)
    b = sub.add_parser("build")
    b.add_argument("--models", required=True)
    b.add_argument("--out", required=True)
    b.add_argument("--bodytable")
    c = sub.add_parser("check")
    c.add_argument("--models", required=True)
    args = ap.parse_args()

    if args.cmd == "export":
        export(args.uo, args.body, args.out, args.kind)
    elif args.cmd == "build":
        build(args.models, args.out, args.bodytable)
    else:
        build(args.models, None, None, write=False)


if __name__ == "__main__":
    main()
