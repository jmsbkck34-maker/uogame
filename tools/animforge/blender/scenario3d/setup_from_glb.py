# Loads the render template, swaps the placeholder for the rigged dragon, sizes and turns it, renders a test.
import bpy, sys, math, os
from mathutils import Vector
args = sys.argv[sys.argv.index('--')+1:]
log = open(args[0], 'w'); sys.stdout = log; sys.stderr = log
glb, out, scale, turn = args[1], args[2], float(args[3]), float(args[4])
mode = args[5] if len(args) > 5 else 'test'

for o in list(bpy.data.objects):
    if o.name.startswith('Placeholder'):
        bpy.data.objects.remove(o, do_unlink=True)
for a in list(bpy.data.actions):
    bpy.data.actions.remove(a)
before = set(bpy.data.objects)
bpy.ops.import_scene.gltf(filepath=glb)
new = [o for o in bpy.data.objects if o not in before]
arm = next(o for o in new if o.type == 'ARMATURE')
mesh = next(o for o in new if o.type == 'MESH' and o.name.startswith('geometry'))
for o in new:
    if o.type == 'MESH' and o is not mesh or o.type == 'EMPTY':
        if o is not arm:
            bpy.data.objects.remove(o, do_unlink=True)
model = bpy.data.objects['Model']
# Put the dragon under the turntable's Model empty: turned to face -Y, scaled, feet on the floor.
zmin = min((mesh.matrix_world @ v.co).z for v in mesh.data.vertices)
arm.parent = model
arm.rotation_euler = (0, 0, math.radians(turn))
arm.scale = (scale, scale, scale)
arm.location = (0, 0, -zmin * scale)
for name in ('Height Guide 1.8m (not rendered)', 'Tile Guide (not rendered)'):
    if name in bpy.data.objects:
        bpy.data.objects[name].hide_render = True
# Actions: idle -> stand.
acts = {a.name: a for a in bpy.data.actions}
if 'idle' in acts: acts['idle'].name = 'stand'
for a in bpy.data.actions: a.use_fake_user = True
print('ACTIONS', [(a.name, tuple(a.frame_range)) for a in bpy.data.actions])
scene = bpy.context.scene
turntable = bpy.data.objects['Turntable']

def assign(action):
    if arm.animation_data is None: arm.animation_data_create()
    arm.animation_data.action = action
    slots = getattr(action, 'slots', None)
    if slots: arm.animation_data.action_slot = slots[0]

if mode == 'test':
    for act in ('stand', 'walk'):
        assign(bpy.data.actions[act])
        fr = bpy.data.actions[act].frame_range
        for d, ang in (('left', -90), ('downleft', -45), ('down', 0)):
            turntable.rotation_euler.z = math.radians(ang)
            for i, f in enumerate([int(fr[0]), int((fr[0]+fr[1])/2)]):
                scene.frame_set(f)
                scene.render.filepath = os.path.join(out, f'{act}-{d}-{i}.png')
                bpy.ops.render.render(write_still=True)
    print('rendered tests')
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(out, 'dragon-scene.blend'))
log.close()
