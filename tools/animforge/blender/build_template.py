"""Builds the shard's Blender model template (run in background Blender).

    blender -b --python build_template.py -- <output .blend>

The template has the UO-style camera and lights, a turntable the render script spins for
the 5 directions, a placeholder figure with the five basic actions, a height guide, and the
render script and instructions as text blocks.
"""
import math
import os
import sys

import bpy

HERE = os.path.dirname(os.path.abspath(__file__))
out = sys.argv[sys.argv.index("--") + 1]

CANVAS = 256
PIXELS_PER_METER = 34       # a 1.8 m person comes out about 55-60 px tall, like UO's
ANCHOR = (128, 176)
ELEVATION = 30              # degrees the camera looks down

# ---------------------------------------------------------------- empty scene
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.name = "UO Model"


def material(name, rgb, rough=0.6):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    bsdf = m.node_tree.nodes.get("Principled BSDF")
    if bsdf:
        bsdf.inputs["Base Color"].default_value = (*rgb, 1)
        bsdf.inputs["Roughness"].default_value = rough
    return m


# ---------------------------------------------------------------- render settings
for engine in ("BLENDER_EEVEE", "BLENDER_EEVEE_NEXT"):
    try:
        scene.render.engine = engine
        break
    except TypeError:
        continue
scene.render.resolution_x = CANVAS
scene.render.resolution_y = CANVAS
scene.render.resolution_percentage = 100
scene.render.film_transparent = True
scene.render.filter_size = 0.75
scene.render.image_settings.file_format = "PNG"
scene.render.image_settings.color_mode = "RGBA"
scene.view_settings.view_transform = "Standard"
scene.render.fps = 12
scene.frame_start, scene.frame_end = 1, 16

world = bpy.data.worlds.new("UO Ambient")
world.use_nodes = True
bg = world.node_tree.nodes.get("Background")
if bg:
    bg.inputs["Color"].default_value = (0.55, 0.55, 0.6, 1)
    bg.inputs["Strength"].default_value = 0.6
scene.world = world

# ---------------------------------------------------------------- camera
cam_data = bpy.data.cameras.new("UO Camera")
cam_data.type = "ORTHO"
cam_data.ortho_scale = CANVAS / PIXELS_PER_METER
cam_data.shift_y = (ANCHOR[1] - CANVAS / 2) / CANVAS   # puts the origin (feet) at the anchor pixel
cam_data.shift_x = (CANVAS / 2 - ANCHOR[0]) / CANVAS
cam = bpy.data.objects.new("UO Camera", cam_data)
dist = 20
cam.location = (0, -dist * math.cos(math.radians(ELEVATION)), dist * math.sin(math.radians(ELEVATION)))
cam.rotation_euler = (math.radians(90 - ELEVATION), 0, 0)
scene.collection.objects.link(cam)
scene.camera = cam

# ---------------------------------------------------------------- lights (key from upper left, soft fill)
key = bpy.data.objects.new("Key Light", bpy.data.lights.new("Key Light", "SUN"))
key.data.energy = 3.5
key.rotation_euler = (math.radians(45), 0, math.radians(-35))
fill = bpy.data.objects.new("Fill Light", bpy.data.lights.new("Fill Light", "SUN"))
fill.data.energy = 0.8
fill.rotation_euler = (math.radians(60), 0, math.radians(140))
for o in (key, fill):
    scene.collection.objects.link(o)

# ---------------------------------------------------------------- turntable + model
turntable = bpy.data.objects.new("Turntable", None)
turntable.empty_display_type = "CIRCLE"
turntable.empty_display_size = 1.0
scene.collection.objects.link(turntable)

model = bpy.data.objects.new("Model", None)
model.empty_display_type = "ARROWS"
model.empty_display_size = 0.4
model.parent = turntable
scene.collection.objects.link(model)

skin = material("Placeholder Skin", (0.75, 0.55, 0.4))
cloth = material("Placeholder Cloth", (0.25, 0.3, 0.55))
eye = material("Placeholder Eyes", (0.05, 0.05, 0.05), 0.3)


def part(name, op, mat, parent=model, **kw):
    op(**kw)
    o = bpy.context.active_object
    o.name = name
    o.data.materials.append(mat)
    o.parent = parent
    bpy.ops.object.shade_smooth()
    return o


part("Placeholder Body", bpy.ops.mesh.primitive_cylinder_add, cloth, radius=0.3, depth=1.0, location=(0, 0, 0.95))
part("Placeholder Head", bpy.ops.mesh.primitive_uv_sphere_add, skin, radius=0.22, location=(0, 0, 1.65))
part("Placeholder Nose", bpy.ops.mesh.primitive_cone_add, skin, radius1=0.06, depth=0.15,
     location=(0, -0.24, 1.65), rotation=(math.radians(90), 0, 0))
for side in (-1, 1):
    part(f"Placeholder Leg {side}", bpy.ops.mesh.primitive_cylinder_add, cloth, radius=0.11, depth=0.5,
         location=(0.14 * side, 0, 0.25))
    part(f"Placeholder Arm {side}", bpy.ops.mesh.primitive_cylinder_add, skin, radius=0.08, depth=0.75,
         location=(0.4 * side, 0, 1.05))
    part(f"Placeholder Eye {side}", bpy.ops.mesh.primitive_uv_sphere_add, eye, radius=0.035,
         location=(0.08 * side, -0.19, 1.7))

# Height guide: a 1.8 m post (a UO person's height). Shown in the viewport, never rendered.
bpy.ops.mesh.primitive_cube_add(size=1, location=(1.2, 0, 0.9))
guide = bpy.context.active_object
guide.name = "Height Guide 1.8m (not rendered)"
guide.scale = (0.05, 0.05, 1.8)
guide.hide_render = True
guide.display_type = "WIRE"

# Ground tile guide: one UO tile is about 1.3 m across at this scale. Not rendered.
bpy.ops.mesh.primitive_plane_add(size=1.3, location=(0, 0, 0), rotation=(0, 0, math.radians(45)))
tile = bpy.context.active_object
tile.name = "Tile Guide (not rendered)"
tile.hide_render = True
tile.display_type = "WIRE"


# ---------------------------------------------------------------- placeholder actions
def make_action(name, keys, length):
    """keys: list of (frame, location tuple, rotation tuple in degrees)."""
    model.animation_data_clear()
    for frame, loc, rot in keys:
        model.location = loc
        model.rotation_euler = tuple(math.radians(r) for r in rot)
        model.keyframe_insert("location", frame=frame)
        model.keyframe_insert("rotation_euler", frame=frame)
    act = model.animation_data.action
    act.name = name
    act.use_fake_user = True
    act.frame_range = (1, length)
    return act


make_action("walk", [(1, (0, 0, 0), (0, 0, 0)), (5, (0, 0, 0.08), (0, 6, 0)), (9, (0, 0, 0), (0, 0, 0)),
                     (13, (0, 0, 0.08), (0, -6, 0)), (17, (0, 0, 0), (0, 0, 0))], 17)
make_action("stand", [(1, (0, 0, 0), (0, 0, 0)), (9, (0, 0, 0.02), (0, 0, 0)), (17, (0, 0, 0), (0, 0, 0))], 17)
make_action("attack1", [(1, (0, 0, 0), (0, 0, 0)), (4, (0, 0.05, 0), (-10, 0, 0)), (7, (0, -0.15, 0), (25, 0, 0)),
                        (12, (0, 0, 0), (0, 0, 0))], 12)
make_action("gethit1", [(1, (0, 0, 0), (0, 0, 0)), (3, (0, 0.1, 0), (-15, 0, 0)), (7, (0, 0, 0), (0, 0, 0))], 7)
make_action("die1", [(1, (0, 0, 0), (0, 0, 0)), (5, (0, 0.1, 0), (-30, 0, 0)), (10, (0, 0.6, 0.15), (-90, 0, 0)),
                     (12, (0, 0.65, 0.12), (-90, 0, 0))], 12)
model.animation_data.action = bpy.data.actions["walk"]
model.location = (0, 0, 0)
model.rotation_euler = (0, 0, 0)

# ---------------------------------------------------------------- text blocks
script = bpy.data.texts.new("uo_render.py")
script.write(open(os.path.join(HERE, "uo_render.py"), encoding="utf-8").read())
readme = bpy.data.texts.new("READ ME")
readme.write("""SHARD MODEL TEMPLATE

Build your creature under the object "Model" (it stands on the origin and faces the
camera, toward -Y). The placeholder figure is just an example: delete its parts and add
your own mesh/armature, parented to "Model" (or name your armature "Model" and parent it
to "Turntable").

Animations: one Action per animation, named walk, stand, attack1, gethit1, die1 (minimum),
optionally die2, attack2, attack3, cast, fidget1, fidget2 ... (see uo_render.py).
Tick the fake-user shield on each so Blender keeps them.

Guides: the wire post is 1.8 m (a UO person), the wire diamond is one UO tile.
They are never rendered. Press Numpad 0 to look through the UO camera.

Render for the shard: open uo_render.py in the Scripting tab, set MODEL_NAME and BODY,
press Run Script. Then ask Claude to build it into the shard.
""")

bpy.context.view_layer.update()
os.makedirs(os.path.dirname(out), exist_ok=True)
bpy.ops.wm.save_as_mainfile(filepath=out)
print("Saved template", out)
