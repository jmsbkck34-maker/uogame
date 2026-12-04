# Opens the ostard's scene (setup_from_glb.py), fixes the facing, makes attack1 / gethit / die1 from the idle pose
# and renders. Same approach as dragon_actions.py; the bones are the Idol Max Turbo raptor rig (desert ostard,
# 3 Dec 2026): bone_0-3 spine, 4-8 neck and head, 12-22 / 23-29 arms, 30-42 / 43-55 legs, 56-69 tail.
#     blender-launcher.exe -b <scene>.blend --python ostard_actions.py -- <log> <render dir> test|full
import bpy, sys, math, os
from mathutils import Vector, Quaternion
args = sys.argv[sys.argv.index('--')+1:]
log = open(args[0], 'w'); sys.stdout = log; sys.stderr = log
out, mode = args[1], args[2]
scene = bpy.context.scene
arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
arm.rotation_mode = 'XYZ'
arm.rotation_euler = (0, 0, math.radians(-45))
turntable = bpy.data.objects['Turntable']
pb = arm.pose.bones
FWD = Vector((1, -1, 0)).normalized()      # the head's direction in the armature's own space
SIDE = Vector((1, 1, 0)).normalized()      # pitch axis (nose up/down)
UP = Vector((0, 0, 1))

def assign(action):
    # back to the idle pose first: the Idol clips don't key every bone, so a made pose would otherwise stay on
    if 'base' in globals():
        for b in pb:
            loc, rot, sc = base[b.name]
            b.location, b.rotation_quaternion, b.scale = loc.copy(), rot.copy(), sc.copy()
    if arm.animation_data is None: arm.animation_data_create()
    arm.animation_data.action = action
    slots = getattr(action, 'slots', None)
    if slots: arm.animation_data.action_slot = slots[0]

stand = bpy.data.actions['stand']
assign(stand); scene.frame_set(0)
for b in pb: b.rotation_mode = 'QUATERNION'
base = {b.name: (b.location.copy(), b.rotation_quaternion.copy(), b.scale.copy()) for b in pb}

def local_q(bone, axis, deg):
    r = bone.bone.matrix_local.to_quaternion()
    return r.inverted() @ Quaternion(axis, math.radians(deg)) @ r

def local_v(bone, v):
    return bone.bone.matrix_local.to_quaternion().inverted() @ v

def pose(offsets):
    for b in pb:
        loc, rot, sc = base[b.name]
        b.location, b.rotation_quaternion, b.scale = loc.copy(), rot.copy(), sc.copy()
    for name, ops in offsets.items():
        b = pb[name]
        for op in ops:
            if op[0] == 'loc':
                b.location = b.location + local_v(b, op[1])
            else:
                b.rotation_quaternion = local_q(b, op[0], op[1]) @ b.rotation_quaternion

def ease(t): return 0.5 - 0.5 * math.cos(math.pi * t)

SPINE = ['bone_1', 'bone_2', 'bone_3']
NECK = ['bone_4', 'bone_5', 'bone_6', 'bone_7', 'bone_8']
ARMS = ['bone_12', 'bone_13', 'bone_23', 'bone_24']
TAIL = ['bone_56', 'bone_57', 'bone_58', 'bone_59', 'bone_60', 'bone_61', 'bone_62']

def attack(t):  # rear back, snap the head forward and down, claws rake forward, tail lifts for balance
    back = max(0, 1 - t * 2.2) * 0.7
    lunge = max(0.0, math.sin(math.pi * min(1, max(0, (t - 0.25) / 0.6))))
    o = {'bone_0': [(SIDE, -10 * back + 14 * lunge), ('loc', FWD * (0.06 * lunge - 0.03 * back))]}
    for n in SPINE: o[n] = [(SIDE, -3 * back + 4 * lunge)]
    for i, n in enumerate(NECK): o[n] = [(SIDE, (-20 * back + 26 * lunge) * (0.6 + 0.15 * i))]
    for n in ARMS: o[n] = [(SIDE, 50 * lunge - 15 * back)]
    for n in TAIL: o[n] = [(SIDE, -5 * lunge)]
    return o

def gethit(t):  # flinch back, head jerks up
    k = math.sin(math.pi * t) * (1 - 0.3 * t)
    o = {'bone_0': [(SIDE, -9 * k), ('loc', -FWD * 0.03 * k)]}
    for n in NECK: o[n] = [(SIDE, -8 * k)]
    for n in TAIL: o[n] = [(SIDE, 3 * k)]
    return o

def die(t):     # buckle, roll onto its side, neck and tail go limp
    e = ease(min(1, t * 1.15))
    o = {'bone_0': [(FWD, 80 * e), ('loc', UP * -0.06 * e)]}
    for n in NECK: o[n] = [(SIDE, 10 * e), (FWD, 8 * e)]
    for n in TAIL: o[n] = [(FWD, -4 * e)]
    for n in ARMS: o[n] = [(SIDE, 20 * e)]
    return o

SPECS = {'attack1': (attack, 7), 'gethit': (gethit, 6), 'die1': (die, 7)}

def make(name, fn, n):
    act = bpy.data.actions.get(name) or bpy.data.actions.new(name)
    act.use_fake_user = True
    assign(act)
    for i in range(n):
        pose(fn(i / (n - 1)))
        for b in pb:
            b.keyframe_insert('location', frame=i, group=b.name)
            b.keyframe_insert('rotation_quaternion', frame=i, group=b.name)
            b.keyframe_insert('scale', frame=i, group=b.name)
    return act

for name, (fn, n) in SPECS.items():
    make(name, fn, n)

DIRS = [('down', 0), ('downleft', -45), ('left', -90), ('upleft', -135), ('up', 180)]
if mode == 'test':
    for name in ('attack1', 'gethit', 'die1'):
        assign(bpy.data.actions[name]); n = SPECS[name][1]
        for d, ang in (('downleft', -45), ('left', -90)):
            turntable.rotation_euler.z = math.radians(ang)
            for i in (0, n // 2, n - 1):
                scene.frame_set(i)
                scene.render.filepath = os.path.join(out, f'{name}-{d}-{i}.png')
                bpy.ops.render.render(write_still=True)
    for act in ('stand', 'walk', 'run'):
        assign(bpy.data.actions[act]); scene.frame_set(int(bpy.data.actions[act].frame_range[0]))
        for d, ang in DIRS:
            turntable.rotation_euler.z = math.radians(ang)
            scene.render.filepath = os.path.join(out, f'zz-{act}-{d}.png')
            bpy.ops.render.render(write_still=True)
    print('ok test')

if mode == 'full':
    COUNTS = {'stand': 4, 'walk': 8, 'run': 8, 'attack1': 7, 'gethit': 6, 'die1': 7}
    LOOP = {'walk', 'stand', 'run'}
    total = 0
    for name, n in COUNTS.items():
        act = bpy.data.actions[name]; assign(act)
        a, b = act.frame_range
        frames = [a + (b - a) * i / n for i in range(n)] if name in LOOP else [a + (b - a) * i / (n - 1) for i in range(n)]
        for d, ang in DIRS:
            turntable.rotation_euler.z = math.radians(ang)
            dd = os.path.join(out, name, d); os.makedirs(dd, exist_ok=True)
            for i, f in enumerate(frames, 1):
                scene.frame_set(int(f), subframe=f - int(f))
                scene.render.filepath = os.path.join(dd, f'{i:02d}.png')
                bpy.ops.render.render(write_still=True); total += 1
    print('rendered', total)
log.close()
