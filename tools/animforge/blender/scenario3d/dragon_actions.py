# Opens dragon-scene.blend, fixes the facing, makes attack1 / cast / gethit1 / die1 from the idle pose, renders.
import bpy, sys, math, os
from mathutils import Vector, Quaternion, Matrix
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
    if arm.animation_data is None: arm.animation_data_create()
    arm.animation_data.action = action
    slots = getattr(action, 'slots', None)
    if slots: arm.animation_data.action_slot = slots[0]

stand = bpy.data.actions['stand']
assign(stand); scene.frame_set(0)
base = {b.name: (b.location.copy(), b.rotation_quaternion.copy(), b.scale.copy()) for b in pb}
for b in pb: b.rotation_mode = 'QUATERNION'

def local_q(bone, axis, deg):
    """A rotation about an armature-space axis, expressed in the bone's local space."""
    r = bone.bone.matrix_local.to_quaternion()
    qa = Quaternion(axis, math.radians(deg))
    return r.inverted() @ qa @ r

def local_v(bone, v):
    return bone.bone.matrix_local.to_quaternion().inverted() @ v

def pose(offsets):
    """offsets: {bone: [(axis, deg), ...] or ('loc', Vector)}"""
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

NECK = ['bone_3', 'bone_4', 'bone_5', 'bone_6', 'bone_7']
WING_L = ['bone_19', 'bone_20', 'bone_21']   # +y side
WING_R = ['bone_26', 'bone_27', 'bone_28']   # -y side

def attack(t):  # rear back, then lunge the neck forward and down, recover
    k = math.sin(math.pi * t)
    back = max(0, 1 - t * 2.2) * 0.6
    lunge = max(0.0, math.sin(math.pi * min(1, max(0, (t - 0.25) / 0.6))))
    o = {'bone_0': [(SIDE, -8 * back + 6 * lunge), ('loc', FWD * (0.04 * lunge - 0.03 * back))]}
    for i, n in enumerate(NECK):
        o[n] = [(SIDE, (-10 * back + 14 * lunge) * (0.6 + 0.2 * i))]
    for n in WING_L: o[n] = [(FWD, -10 * k)]
    for n in WING_R: o[n] = [(FWD, 10 * k)]
    return o

def cast(t):    # rear up, wings wide, head raised
    k = math.sin(math.pi * t)
    o = {'bone_0': [(SIDE, -22 * k), ('loc', UP * 0.05 * k)]}
    for i, n in enumerate(NECK): o[n] = [(SIDE, -8 * k)]
    for i, n in enumerate(WING_L): o[n] = [(FWD, -(30 if i == 0 else 12) * k)]
    for i, n in enumerate(WING_R): o[n] = [(FWD, (30 if i == 0 else 12) * k)]
    return o

def gethit(t):  # flinch back, head jerks up
    k = math.sin(math.pi * t) * (1 - 0.3 * t)
    o = {'bone_0': [(SIDE, -10 * k), ('loc', -FWD * 0.05 * k)]}
    for n in NECK: o[n] = [(SIDE, -9 * k)]
    return o

def die(t):     # sag, roll onto its side, wings fold
    e = ease(min(1, t * 1.15))
    o = {'bone_0': [(FWD, 85 * e), ('loc', UP * -0.12 * e)]}
    for i, n in enumerate(NECK): o[n] = [(SIDE, 12 * e), (FWD, 10 * e)]
    for n in WING_L: o[n] = [(FWD, 25 * e)]
    for n in WING_R: o[n] = [(FWD, -25 * e)]
    return o

SPECS = {'attack1': (attack, 7), 'cast': (cast, 7), 'gethit1': (gethit, 6), 'die1': (die, 7)}

def make(name, fn, n):
    act = bpy.data.actions.get(name) or bpy.data.actions.new(name)
    act.use_fake_user = True
    assign(act)
    for i in range(n):
        t = i / (n - 1)
        pose(fn(t))
        for b in pb:
            b.keyframe_insert('location', frame=i, group=b.name)
            b.keyframe_insert('rotation_quaternion', frame=i, group=b.name)
            b.keyframe_insert('scale', frame=i, group=b.name)
    return act

for name, (fn, n) in SPECS.items():
    make(name, fn, n)

DIRS = [('down', 0), ('downleft', -45), ('left', -90), ('upleft', -135), ('up', 180)]
if mode == 'test':
    for name in ('attack1', 'cast', 'gethit1', 'die1'):
        assign(bpy.data.actions[name]); n = SPECS[name][1]
        for d, ang in (('downleft', -45), ('left', -90)):
            turntable.rotation_euler.z = math.radians(ang)
            for i in (0, n // 2, n - 1):
                scene.frame_set(i)
                scene.render.filepath = os.path.join(out, f'{name}-{d}-{i}.png')
                bpy.ops.render.render(write_still=True)
    assign(bpy.data.actions['stand']); scene.frame_set(0)
    for d, ang in DIRS:
        turntable.rotation_euler.z = math.radians(ang)
        scene.render.filepath = os.path.join(out, f'zz-stand-{d}.png')
        bpy.ops.render.render(write_still=True)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(os.path.dirname(out), 'dragon-actions.blend'))
print('ok')
log.close()

# ---- full render (mode 'full'): every action, 5 directions, into the model folder
if mode == 'full':
    COUNTS = {'walk': 8, 'stand': 4, 'attack1': 7, 'cast': 7, 'gethit1': 6, 'die1': 7}
    LOOP = {'walk', 'stand'}
    total = 0
    for name, n in COUNTS.items():
        act = bpy.data.actions[name]; assign(act)
        a, b = act.frame_range
        if name in LOOP:
            frames = [a + (b - a) * i / n for i in range(n)]
        else:
            frames = [a + (b - a) * i / (n - 1) for i in range(n)]
        for d, ang in DIRS:
            turntable.rotation_euler.z = math.radians(ang)
            dd = os.path.join(out, name, d); os.makedirs(dd, exist_ok=True)
            for i, f in enumerate(frames, 1):
                scene.frame_set(int(f), subframe=f - int(f))
                scene.render.filepath = os.path.join(dd, f'{i:02d}.png')
                bpy.ops.render.render(write_still=True); total += 1
    print('rendered', total)
