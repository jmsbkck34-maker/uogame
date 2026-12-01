# Generic: template + GLB (rigged or not) -> 6 actions x 5 directions. Rigged models use their own walk/idle;
# every other action (and everything for an unrigged model) is whole-body motion on a "Mover" empty.
import bpy, sys, math, os
from mathutils import Vector
args = sys.argv[sys.argv.index('--')+1:]
log = open(args[0], 'w'); sys.stdout = log; sys.stderr = log
glb, out, scale, turn, mode = args[1], args[2], float(args[3]), float(args[4]), args[5]
for o in list(bpy.data.objects):
    if o.name.startswith('Placeholder'): bpy.data.objects.remove(o, do_unlink=True)
for a in list(bpy.data.actions): bpy.data.actions.remove(a)
for n in ('Height Guide 1.8m (not rendered)', 'Tile Guide (not rendered)'):
    if n in bpy.data.objects: bpy.data.objects[n].hide_render = True
before = set(bpy.data.objects)
bpy.ops.import_scene.gltf(filepath=glb)
new = [o for o in bpy.data.objects if o not in before]
arm = next((o for o in new if o.type == 'ARMATURE'), None)
meshes = [o for o in new if o.type == 'MESH']
mesh = max(meshes, key=lambda o: len(o.data.vertices) if not o.name.startswith('Icosphere') else -1)
for o in new:
    if o is not arm and o is not mesh and (o.type in ('MESH', 'EMPTY')):
        bpy.data.objects.remove(o, do_unlink=True)
root = arm or mesh
if arm is None:
    mesh.parent = None
zs = [(mesh.matrix_world @ v.co).z for v in mesh.data.vertices]
zmin = min(zs); HEIGHT = (max(zs) - zmin) * scale
model = bpy.data.objects['Model']
mover = bpy.data.objects.new('Mover', None); bpy.context.scene.collection.objects.link(mover); mover.parent = model
root.parent = mover
root.rotation_mode = 'XYZ'; root.rotation_euler = (0, 0, math.radians(turn))
root.scale = (scale,) * 3; root.location = (0, 0, -zmin * scale)
S = scale  # body size in metres, roughly
scene = bpy.context.scene; turntable = bpy.data.objects['Turntable']
rig_acts = {a.name: a for a in bpy.data.actions}
if 'idle' in rig_acts: rig_acts['idle'].name = 'stand'; rig_acts = {a.name: a for a in bpy.data.actions}

def assign(obj, action):
    if obj.animation_data is None: obj.animation_data_create()
    obj.animation_data.action = action
    slots = getattr(action, 'slots', None) if action else None
    if slots: obj.animation_data.action_slot = slots[0]

def sn(t): return math.sin(math.pi * t)
def ease(t): return 0.5 - 0.5 * math.cos(math.pi * min(1, max(0, t)))
# Mover poses: (location, rotation xyz degrees, scale xyz). Forward is -Y, nose up is -X rotation.
def p_rest(t): return (0, 0, 0), (0, 0, 0), (1, 1, 1)
def p_hop(t):   # an unrigged creature's walk: a hop with squash and stretch
    h = sn(t); sq = 1 - 0.12 * (1 - h) ** 4
    return (0, -0.05 * S * h, 0.22 * S * h), (-8 * h + 4 * (1 - h) ** 2, 0, 0), (1 + 0.06 * (1 - sq) * 3, 1, sq + 0.06 * h)
def p_breathe(t): b = 0.025 * sn(2 * t) ; return (0, 0, 0), (0, 0, 0), (1 + b * 0.5, 1 + b * 0.5, 1 + b)
def p_attack(t):
    back = max(0, 1 - t * 2.5); lunge = sn(min(1, max(0, (t - 0.2) / 0.65)))
    return (0, (0.06 * back - 0.16 * lunge) * S, 0.02 * S * lunge), (6 * back * -1 + 10 * lunge, 0, 0), (1, 1 + 0.06 * lunge, 1)
def p_cast(t): k = sn(t); return (0, 0.04 * S * k, 0.08 * S * k), (-22 * k, 0, 0), (1, 1, 1 + 0.05 * k)
def p_gethit(t): k = sn(t) * (1 - 0.3 * t); return (0, 0.09 * S * k, 0), (-10 * k, 0, 6 * k), (1, 1, 1 - 0.05 * k)
def p_die(t):
    e = ease(t * 1.1); hop = sn(min(1, t * 1.6)) * 0.12 * S
    return (0, 0, hop + HEIGHT * e), (0, 180 * e, 0), (1, 1, 1)
rigged = arm is not None and 'walk' in rig_acts
SPEC = {'walk': (8, True, p_rest if rigged else p_hop), 'stand': (4, True, p_rest if rigged else p_breathe),
        'attack1': (7, False, p_attack), 'cast': (7, False, p_cast), 'gethit1': (6, False, p_gethit), 'die1': (7, False, p_die)}
mover_acts = {}
for name, (n, loop, fn) in SPEC.items():
    act = bpy.data.actions.new('mv_' + name); act.use_fake_user = True
    assign(mover, act)
    for i in range(n):
        t = i / n if loop else i / (n - 1)
        loc, rot, sc = fn(t)
        mover.location = loc; mover.rotation_euler = tuple(math.radians(v) for v in rot); mover.scale = sc
        for path in ('location', 'rotation_euler', 'scale'): mover.keyframe_insert(path, frame=i)
    mover_acts[name] = act
DIRS = [('down', 0), ('downleft', -45), ('left', -90), ('upleft', -135), ('up', 180)]

def frames_of(name, n, loop):
    if rigged and name in ('walk', 'stand'):
        a, b = rig_acts[name].frame_range
        return [a + (b - a) * i / n for i in range(n)]
    return [float(i) for i in range(n)]

def render(names, dirs, frame_pick):
    total = 0
    for name in names:
        n, loop, fn = SPEC[name]
        assign(mover, mover_acts[name])
        if arm is not None and rig_acts:
            assign(arm, rig_acts.get(name if name in ('walk', 'stand') else 'stand') or rig_acts.get('stand'))
        frames = frames_of(name, n, loop)
        for d, ang in dirs:
            turntable.rotation_euler.z = math.radians(ang)
            dd = os.path.join(out, name, d); os.makedirs(dd, exist_ok=True)
            for i in frame_pick(len(frames)):
                f = frames[i]
                # the mover's own frames run 0..n-1; the rig's clip runs over its own range
                scene.frame_set(int(f), subframe=f - int(f))
                if not (rigged and name in ('walk', 'stand')):
                    scene.frame_set(i)
                elif name in ('walk', 'stand'):
                    pass
                scene.render.filepath = os.path.join(dd, f'{i + 1:02d}.png')
                bpy.ops.render.render(write_still=True); total += 1
    print('rendered', total, 'rigged' if rigged else 'unrigged')

if mode == 'test':
    render(['stand'], DIRS, lambda n: [0])
    render(['walk', 'attack1', 'die1'], [('downleft', -45)], lambda n: list(range(n)))
else:
    render(list(SPEC), DIRS, lambda n: list(range(n)))
log.flush(); log.close()
