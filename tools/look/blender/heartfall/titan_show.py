"""Heartfall, job A: one sheet of the POSED Titan with a 1.85 m grey man beside it (Cycles on the processor).

blender -b --factory-startup -t 4 -P titan_show.py -- <out png> [samples] [broken]

Six pictures: Stand, BackhandL at 0.62, Footfall at 0.4, OnHands, Kneel, and the stand seen from 1.7 m height at 14 m.
With "broken" the armour is left off, so the raw crystal under it shows.
"""
import sys, os, math
import numpy as np
import bpy
sys.dont_write_bytecode = True
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import titan_parts as parts
import titan_pose as tp

args = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
OUT = args[0]; SAMPLES = int(args[1]) if len(args) > 1 else 14; BROKEN = 'broken' in args
VIEWS = args[3].split(',') if len(args) > 3 else None
W, H = 500, 560

COL = {'crystal': ((.06, .035, .10), .15, 0, None), 'rock': ((.008, .007, .012), .08, 0, None), 'raw': ((.03, .08, .09), .3, 0, ((.35, .86, .9), 5.)),
       'stone': ((.66, .60, .50), .7, 0, None), 'gild': ((.30, .18, .07), .5, .3, None), 'lamp': ((.1, .5, .6), .3, 0, ((.35, .86, .9), 9.)),
       'man': ((.5, .5, .5), .8, 0, None), 'ground': ((.11, .10, .10), .9, 0, None)}


def material(name):
    (c, rough, metal, glow) = COL[name]; m = bpy.data.materials.new(name); m.use_nodes = True; b = m.node_tree.nodes['Principled BSDF']
    b.inputs['Base Color'].default_value = (*c, 1); b.inputs['Roughness'].default_value = rough; b.inputs['Metallic'].default_value = metal
    if glow: b.inputs['Emission Color'].default_value = (*glow[0], 1); b.inputs['Emission Strength'].default_value = glow[1]
    return m


def mesh(name, V, T, mats, slot):
    """V in the game's space; Blender gets (x, z, y)"""
    me = bpy.data.meshes.new(name); me.from_pydata(V[:, [0, 2, 1]].tolist(), [], T[:, ::-1].tolist())
    for m in mats: me.materials.append(m)
    me.polygons.foreach_set('material_index', np.asarray(slot, np.int32)); me.update()
    o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); return o


def man(at):
    V = []; T = []
    def box(lo, hi):
        n = len(V); c = [(lo[0] if a == 0 else hi[0], lo[1] if b == 0 else hi[1], lo[2] if d == 0 else hi[2]) for a in (0, 1) for b in (0, 1) for d in (0, 1)]
        V.extend(c); T.extend([(n + a, n + b, n + c2) for a, b, c2 in ((0, 1, 3), (0, 3, 2), (4, 6, 7), (4, 7, 5), (0, 4, 5), (0, 5, 1), (2, 3, 7), (2, 7, 6), (0, 2, 6), (0, 6, 4), (1, 5, 7), (1, 7, 3))])
    box((-.22, 0, -.12), (-.04, .9, .12)); box((.04, 0, -.12), (.22, .9, .12)); box((-.27, .9, -.14), (.27, 1.55, .14)); box((-.12, 1.58, -.12), (.12, 1.85, .12))
    box((-.42, .85, -.09), (-.29, 1.5, .09)); box((.29, .85, -.09), (.42, 1.5, .09))
    return np.array(V, float) + np.array(at, float), np.array(T, int)


sc = bpy.context.scene
for o in list(sc.objects): bpy.data.objects.remove(o)
sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = SAMPLES; sc.cycles.use_denoising = False
sc.render.resolution_x = W; sc.render.resolution_y = H; sc.render.resolution_percentage = 100; sc.view_settings.view_transform = 'Standard'
world = bpy.data.worlds.new('w'); sc.world = world; world.use_nodes = True
NIGHT = 'night' in args
world.node_tree.nodes['Background'].inputs['Color'].default_value = (.03, .05, .09, 1) if NIGHT else (.20, .18, .24, 1); world.node_tree.nodes['Background'].inputs['Strength'].default_value = .9
sun = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN')); sun.data.energy = .5 if NIGHT else 3.2; sun.data.color = (.58, .76, .88) if NIGHT else (1, 1, 1); sun.data.angle = .05; sun.rotation_euler = (math.radians(52), 0, math.radians(-38)); sc.collection.objects.link(sun)
MATS = {n: material(n) for n in COL}
cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.clip_end = 400

RAW = {}
def load(rich):
    parts.ENRICH = rich; RAW.clear(); RAW.update({name: parts.raw(name) for name in parts.PARTS if 'slab' not in name})
    print('SHOW rich', rich, 'triangles', sum(len(r[1]) for r in RAW.values()), flush=True)
MODES = [False, True] if 'both' in args else [False] if 'plain' in args else [True]


def build(move, t):
    P, R = tp.pose(move, t); made = []
    for name, (V, T, sl, slots) in RAW.items():
        if BROKEN and 'plate' in name: continue
        b = parts.BONE[name]; Rm = np.array(R[b]); Vp = (V * (1.3 if b == 'head' else 1.)) @ Rm.T + np.array(P[b])
        made.append(mesh(name, Vp, T, [MATS[s] for s in slots], sl))
    low = sorted((min(v.co.z for v in o.data.vertices), o.name) for o in made)[:3]; print('LOW', ' '.join('%s %.2f' % (n, z) for z, n in low), flush=True)
    V, T = man((7.5, 0, 6.5)); made.append(mesh('man', V, T, [MATS['man']], np.zeros(len(T))))
    g = np.array([(-90, 0, -90), (90, 0, -90), (90, 0, 90), (-90, 0, 90)], float); made.append(mesh('ground', g, np.array([(0, 1, 2), (0, 2, 3)]), [MATS['ground']], np.zeros(2)))
    allv = np.concatenate([np.array([v.co for v in o.data.vertices]) for o in made[:-2]])
    print('POSE %-10s %.2f  lowest %.2f  highest %.2f  widest %.2f' % (move, t, allv[:, 2].min(), allv[:, 2].max(), allv[:, 0].max() - allv[:, 0].min()), flush=True)
    return made


def look(eye, at, lens):
    """eye and at in the game's space"""
    e = np.array([eye[0], eye[2], eye[1]], float); a = np.array([at[0], at[2], at[1]], float); d = a - e
    from mathutils import Vector
    cam.location = e; cam.rotation_euler = Vector(d).to_track_quat('-Z', 'Y').to_euler(); cam.data.lens = lens


SHOTS = [('Stand', 0., (17, 9, 30), (0, 8.6, 0), 30), ('BackhandL', .62, (14, 10, 34), (-1, 8.6, 3), 30), ('Footfall', .4, (20, 7, 28), (0, 8.4, 0), 30),
         ('OnHands', 1., (24, 7, 26), (0, 4.5, 5), 30), ('Kneel', 1., (17, 8, 30), (0, 7.6, 0), 30), ('Stand', 0., (3, 1.7, 14), (0, 10.5, 0), 17)]
if VIEWS:
    SHOTS = []
    for v in VIEWS:
        m, t, side = v.split(':'); e = {'f': (0, 8, 36), 's': (36, 8, 2), 'b': (-14, 10, -32), 'q': (17, 9, 30), 'u': (3, 1.7, 14), 'c': (6, 12, 13), '4': (2.5, 1.7, 6.5), '8': (3, 1.7, 10.5), '20': (5, 1.7, 22.5), 'k': (-5.5, 1.7, 8.0)}[side]
        at = {'c': (0, 11.5, 1), '4': (1.5, 5.5, 1), '8': (0, 8, 1), 'k': (-3, 4.5, 2)}.get(side, (0, 8.0, 0))
        SHOTS.append((m, float(t), e, at, {'u': 17, '4': 16, '8': 18, 'k': 16, '20': 26}.get(side, 30)))
tiles = []
for i, (rich, (move, t, eye, at, lens)) in enumerate([(r, sh) for r in MODES for sh in SHOTS]):
    if i % len(SHOTS) == 0: load(rich)
    made = build(move, t); look(eye, at, lens); p = OUT + '_%d.png' % i; sc.render.filepath = p; bpy.ops.render.render(write_still=True)
    img = bpy.data.images.load(p); px = np.array(img.pixels[:], np.float32).reshape(H, W, 4); tiles.append(px); bpy.data.images.remove(img); os.remove(p)
    for o in made:
        me = o.data; bpy.data.objects.remove(o); bpy.data.meshes.remove(me)
cols = 3; rows = (len(tiles) + cols - 1) // cols; sheet = np.zeros((rows * H, cols * W, 4), np.float32); sheet[..., 3] = 1
for i, px in enumerate(tiles):
    r, c = divmod(i, cols); sheet[(rows - 1 - r) * H:(rows - r) * H, c * W:(c + 1) * W] = px
out = bpy.data.images.new('sheet', cols * W, rows * H); out.pixels = sheet.ravel().tolist(); out.filepath_raw = OUT; out.file_format = 'JPEG' if OUT.lower().endswith('.jpg') else 'PNG'; out.save()
print('SHEET', OUT, flush=True)
