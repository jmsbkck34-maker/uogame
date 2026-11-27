"""Renders the model in this Blender file into a shard model folder (for AnimForge).

HOW TO USE (inside Blender)
  1. Your creature goes under the object "Model" (parent your mesh or armature to it, or
     replace it with your armature and name that "Model"). Keep it standing on the
     origin, facing the camera (-Y). Don't move or rotate "Turntable" or "UO Camera".
  2. Make one Action per animation, named exactly like the shard's action names:
     walk, stand, attack1, gethit1, die1 (the minimum set), plus any of: die2, attack2,
     attack3, cast, fidget1, fidget2, misc1-4, stumble, slapground, gethit2, gethit3,
     fly, land, dieinflight. Tick the shield (fake user) on each action so it's kept.
  3. Edit the SETTINGS below, then press Run Script (Scripting tab).
     Every action is rendered in the 5 directions into
     <models folder>/<model folder>/<action>/<direction>/01.png ...
  4. Tell Claude (or run animforge.py build) to pack it into the shard.

Command line: blender -b file.blend --python uo_render.py -- --out <models folder>
"""
import json
import math
import os
import re
import sys

import bpy

# ---------------------------------------------------------------- SETTINGS
MODEL_NAME = "My Creature"
BODY = 1001                 # 1000-1099, a different number for each model (1000 is the Gloom Wisp)
KIND = "monster"            # monster, animal or people
MODELS_FOLDER = r"C:\Users\jmsbl\uo-shard\tools\animforge\models"
MAX_FRAMES = 10             # frames per action (UO uses 5 to 10)
# ---------------------------------------------------------------- (no need to edit below)

ANIMATED = "Model"
TURNTABLE = "Turntable"
CANVAS = 256                # picture size in pixels; must match the template camera
ANCHOR = (128, 176)          # where the origin (the feet) lands in the picture

# Stored facings and the turntable angle that makes the model face that way on screen.
DIRECTIONS = [("down", 0), ("downleft", -45), ("left", -90), ("upleft", -135), ("up", 180)]

ACTIONS = {
    "monster": ["walk", "stand", "die1", "die2", "attack1", "attack2", "attack3", "misc1", "misc2", "misc3",
                "stumble", "slapground", "cast", "gethit1", "misc4", "gethit2", "gethit3", "fidget1", "fidget2",
                "fly", "land", "dieinflight"],
    "animal": ["walk", "run", "stand", "eat", "alert", "attack1", "attack2", "gethit", "die1", "fidget1",
               "fidget2", "liedown", "die2"],
}
LOOPING = {"walk", "run", "stand", "fidget1", "fidget2", "fly", "eat", "walk_unarmed", "walk_armed",
           "run_unarmed", "run_armed", "walk_warmode"}


def slug(name):
    return re.sub(r"[^a-z0-9]+", "-", name.lower()).strip("-") or "model"


def assign(obj, action):
    if obj.animation_data is None:
        obj.animation_data_create()
    obj.animation_data.action = action
    # Blender 4.4+ "slotted" actions: make sure the action's slot is the one in use.
    slots = getattr(action, "slots", None)
    if slots and getattr(obj.animation_data, "action_slot", None) is None:
        obj.animation_data.action_slot = slots[0]


def frames_for(action, name):
    start, end = (int(round(v)) for v in action.frame_range)
    if name in LOOPING and end > start:
        end -= 1  # a loop's last frame repeats its first
    count = max(1, min(MAX_FRAMES, end - start + 1))
    if count == 1:
        return [start]
    return sorted({int(round(start + i * (end - start) / (count - 1))) for i in range(count)})


def main():
    out_root = MODELS_FOLDER
    if "--" in sys.argv:
        args = sys.argv[sys.argv.index("--") + 1:]
        if "--out" in args:
            out_root = args[args.index("--out") + 1]

    if not 1000 <= BODY <= 1099:
        raise SystemExit("BODY must be between 1000 and 1099")
    valid = ACTIONS.get(KIND)
    if valid is None:
        raise SystemExit("KIND must be monster or animal (people bodies are not supported by this script yet)")

    scene = bpy.context.scene
    model = bpy.data.objects.get(ANIMATED)
    turntable = bpy.data.objects.get(TURNTABLE)
    if model is None or turntable is None:
        raise SystemExit(f'This file needs objects named "{ANIMATED}" and "{TURNTABLE}" (use the template)')

    actions = [a for a in bpy.data.actions if a.name in valid]
    names = {a.name for a in actions}
    if "walk" not in names or "die1" not in names:
        raise SystemExit("Make at least the actions 'walk' and 'die1' (named exactly like that)")
    ignored = sorted(a.name for a in bpy.data.actions if a.name not in valid)

    folder = os.path.join(out_root, slug(MODEL_NAME))
    os.makedirs(folder, exist_ok=True)

    old_action = model.animation_data.action if model.animation_data else None
    old_frame = scene.frame_current
    old_rot = turntable.rotation_euler.z
    old_path = scene.render.filepath
    total = 0
    try:
        for action in actions:
            assign(model, action)
            frames = frames_for(action, action.name)
            for direction, angle in DIRECTIONS:
                turntable.rotation_euler.z = math.radians(angle)
                ddir = os.path.join(folder, action.name, direction)
                os.makedirs(ddir, exist_ok=True)
                for f in os.listdir(ddir):
                    if f.lower().endswith(".png"):
                        os.remove(os.path.join(ddir, f))
                for i, frame in enumerate(frames, 1):
                    scene.frame_set(frame)
                    scene.render.filepath = os.path.join(ddir, f"{i:02d}.png")
                    bpy.ops.render.render(write_still=True)
                    total += 1
            print(f"Rendered {action.name}: {len(frames)} frames x 5 directions")
    finally:
        turntable.rotation_euler.z = old_rot
        if old_action:
            assign(model, old_action)
        scene.frame_set(old_frame)
        scene.render.filepath = old_path

    with open(os.path.join(folder, "model.json"), "w") as f:
        json.dump({"name": MODEL_NAME, "body": BODY, "kind": KIND, "anchor": list(ANCHOR),
                   "note": f"Rendered from {bpy.data.filepath or 'an unsaved Blender file'}"}, f, indent=2)

    msg = f"Done: {total} frames of {MODEL_NAME} in {folder}"
    if ignored:
        msg += f". Skipped actions with other names: {', '.join(ignored)}"
    print(msg)
    try:
        bpy.context.window_manager.popup_menu(lambda self, ctx: self.layout.label(text=msg), title="UO render")
    except Exception:
        pass


main()
