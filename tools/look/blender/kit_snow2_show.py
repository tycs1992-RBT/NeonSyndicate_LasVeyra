"""Tiles for the contact sheet of the snow land kit: every part, three groups at eye height, the land before and after.

Reads the LKM1 files as the game does (one sided), shades stone by the baked shade of the file and lays snow on every
face whose normal looks up, as the game's snow rule does in the snow land. One tile a run (Blender 5.2 crashed now and then
in the second render of one process); kit_snow2_sheet.py joins them.

Run: blender -b --factory-startup -t 4 -P kit_snow2_show.py -- <kit folder> <out folder> <samples> <tile>
Tiles: wave hand fins tree belfry lanterns cairn sledge pool drifts g0 g1 g2 far0 (before) far1 (after).
"""
import sys, os, math, struct
import bpy, numpy as np
from mathutils import Vector

A = sys.argv[sys.argv.index('--') + 1:]; KIT, OUT, SPP, TILE = A[0], A[1], int(A[2]), A[3]
BASE = {'stone': (.40, .40, .43), 'wood': (.27, .21, .16), 'bark': (.22, .18, .15), 'slate': (.10, .12, .16), 'gild': (.55, .38, .16), 'iron': (.13, .13, .15), 'rock': (.25, .27, .32), 'leaf': (.06, .12, .08)}
SNOW = (.60, .64, .72); TIP, DEEP = (.42, .78, 1.), (.03, .15, .40)
BIG = ('wave', 'hand', 'fins', 'tree', 'belfry', 'lanterns', 'cairn', 'sledge', 'pool')
_parts = {}; _mats = {}


def load(name):
    if name in _parts: return _parts[name]
    d = open(os.path.join(KIT, name + '.bytes'), 'rb').read(); at = 8
    v, s = struct.unpack_from('<ii', d, at); at += 8; slots = []; total = 0
    for i in range(s):
        ln = struct.unpack_from('<i', d, at)[0]; nm = d[at + 4:at + 4 + ln].decode(); at += 4 + ln; f, c = struct.unpack_from('<ii', d, at); at += 8; slots.append((nm, f, c)); total += c
    a = np.frombuffer(d, np.dtype([('p', '<f4', 3), ('n', 'i1', 4), ('c', 'u1', 4), ('u', '<f2', 2)]), v, at); at += v * 24
    _parts[name] = (a, np.frombuffer(d, '<u4', total, at).reshape(-1, 3), slots); return _parts[name]


def mat(slot):
    if slot in _mats: return _mats[slot]
    m = bpy.data.materials.new(slot); m.use_nodes = True; m.use_backface_culling = True; nt = m.node_tree; N = nt.nodes; L = nt.links
    for n in list(N): N.remove(n)
    o = N.new('ShaderNodeOutputMaterial'); mix = N.new('ShaderNodeMixShader'); tr = N.new('ShaderNodeBsdfTransparent'); geo = N.new('ShaderNodeNewGeometry'); b = N.new('ShaderNodeBsdfPrincipled')
    L.new(geo.outputs['Backfacing'], mix.inputs[0]); L.new(b.outputs[0], mix.inputs[1]); L.new(tr.outputs[0], mix.inputs[2]); L.new(mix.outputs[0], o.inputs[0])
    col = N.new('ShaderNodeVertexColor'); col.layer_name = 'Col'; sep = N.new('ShaderNodeSeparateColor'); L.new(col.outputs['Color'], sep.inputs[0])

    def math2(op, x, y):
        n = N.new('ShaderNodeMath'); n.operation = op
        for i, q in enumerate((x, y)):
            if isinstance(q, (int, float)): n.inputs[i].default_value = q
            else: L.new(q, n.inputs[i])
        return n.outputs[0]
    if slot == 'crystal':
        ramp = N.new('ShaderNodeMixRGB'); L.new(math2('MULTIPLY', math2('SUBTRACT', col.outputs['Alpha'], .75), 4.), ramp.inputs[0]); ramp.inputs[1].default_value = (*DEEP, 1); ramp.inputs[2].default_value = (*TIP, 1)
        L.new(ramp.outputs[0], b.inputs['Base Color']); b.inputs['Roughness'].default_value = .08; L.new(ramp.outputs[0], b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = .55
    else:
        tc = N.new('ShaderNodeTexCoord'); no = N.new('ShaderNodeTexNoise'); no.inputs['Scale'].default_value = 1.6; no.inputs['Detail'].default_value = 9.; L.new(tc.outputs['Object'], no.inputs['Vector'])
        k = math2('MULTIPLY', math2('POWER', sep.outputs[0], 1.2), math2('ADD', math2('MULTIPLY', no.outputs['Fac'], .5), .72)); cm = N.new('ShaderNodeCombineColor')
        for i in range(3): L.new(k, cm.inputs[i])
        mul = N.new('ShaderNodeMixRGB'); mul.blend_type = 'MULTIPLY'; mul.inputs[0].default_value = 1.; mul.inputs[1].default_value = (*BASE.get(slot, BASE['rock']), 1); L.new(cm.outputs[0], mul.inputs[2])
        nz = N.new('ShaderNodeSeparateXYZ'); L.new(geo.outputs['Normal'], nz.inputs[0]); lo = .3 if slot == 'leaf' else .58
        lie = N.new('ShaderNodeMapRange'); lie.inputs[1].default_value = lo; lie.inputs[2].default_value = lo + .2; L.new(nz.outputs['Z'], lie.inputs[0])
        sn = N.new('ShaderNodeMixRGB'); L.new(lie.outputs[0], sn.inputs[0]); L.new(mul.outputs[0], sn.inputs[1]); sn.inputs[2].default_value = (*SNOW, 1)
        L.new(sn.outputs[0], b.inputs['Base Color']); b.inputs['Roughness'].default_value = .3 if slot in ('slate', 'gild') else .8
        if slot == 'gild': b.inputs['Metallic'].default_value = .8
    _mats[slot] = m; return m


def mesh(name, V, F, mats, mi=None, col=None, nrm=None, loc=(0, 0, 0), yaw=0., scale=(1, 1, 1)):
    me = bpy.data.meshes.new(name); me.from_pydata(np.asarray(V, float).tolist(), [], np.asarray(F).tolist()); me.update()
    ca = me.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT'); ca.data.foreach_set('color', (np.ones((len(V), 4), np.float32) if col is None else col.astype(np.float32)).ravel())
    for s in mats: me.materials.append(mat(s))
    if mi is not None: me.polygons.foreach_set('material_index', mi)
    if nrm is not None:
        try: me.normals_split_custom_set_from_vertices(nrm.tolist())
        except Exception as e: print('normals', e)
    o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); o.location = loc; o.rotation_euler = (0, 0, yaw); o.scale = scale; return o


def put(name, loc=(0, 0, 0), yaw=0., scale=(1, 1, 1)):
    if not os.path.exists(os.path.join(KIT, name + '.bytes')): print('MISSING', name); return None, None
    a, I, slots = load(name); mi = np.zeros(len(I), np.int32)
    for k, (nm, f, c) in enumerate(slots): mi[f // 3:(f + c) // 3] = k
    ok = (I[:, 0] != I[:, 1]) & (I[:, 1] != I[:, 2]) & (I[:, 0] != I[:, 2]); I = I[ok]; mi = mi[ok]
    nn = (a['n'][:, [0, 2, 1]] / 127.).astype(float); ln = np.linalg.norm(nn, axis=1); nn[ln < .5] = (0, 0, 1.); nn /= np.maximum(np.linalg.norm(nn, axis=1, keepdims=True), 1e-6)
    if isinstance(scale, (int, float)): scale = (scale,) * 3
    mesh(name, a['p'][:, [0, 2, 1]], I[:, [0, 2, 1]], [s[0] for s in slots], mi, a['c'] / 255., nn, loc, yaw, (scale[0], scale[2], scale[1]))   # game scale is (x, up, depth)
    return a['p'].min(0), a['p'].max(0)


def ground():
    o = mesh('ground', [(-900, -900, 0), (900, -900, 0), (900, 900, 0), (-900, 900, 0)], [(0, 1, 2, 3)], []); m = bpy.data.materials.new('ground'); m.use_nodes = True; b = m.node_tree.nodes['Principled BSDF']
    no = m.node_tree.nodes.new('ShaderNodeTexNoise'); no.inputs['Scale'].default_value = .35; no.inputs['Detail'].default_value = 8.; mx = m.node_tree.nodes.new('ShaderNodeMixRGB')
    mx.inputs[1].default_value = (*[x * .86 for x in SNOW], 1); mx.inputs[2].default_value = (*[min(1, x * 1.08) for x in SNOW], 1)
    m.node_tree.links.new(no.outputs['Fac'], mx.inputs[0]); m.node_tree.links.new(mx.outputs[0], b.inputs['Base Color']); b.inputs['Roughness'].default_value = .9; o.data.materials.append(m)


def pines(spots):
    """Stand-ins for the pines that are there today: a trunk and three snowy tiers each."""
    V = []; F = []
    for (x, y, h) in spots:
        for t, (z0, z1, r) in enumerate(((0, .25, .07), (.2, .62, .3), (.42, .82, .22), (.64, 1., .13))):
            n = len(V); a = np.arange(7) * 2 * math.pi / 7 + t; V += [(x + math.cos(q) * r * h, y + math.sin(q) * r * h, z0 * h) for q in a] + [(x, y, z1 * h)]; F += [(n + i, n + (i + 1) % 7, n + 7) for i in range(7)]
    if V: mesh('pines', V, F, ['leaf'])


def shot(path, eye, look, w, h, lens=32.):
    sc = bpy.context.scene; cam = sc.camera; cam.location = eye; cam.rotation_euler = (Vector(look) - Vector(eye)).to_track_quat('-Z', 'Y').to_euler(); cam.data.lens = lens
    sc.render.resolution_x = w; sc.render.resolution_y = h; sc.render.filepath = path; bpy.ops.render.render(write_still=True)


def setup():
    sc = bpy.context.scene
    for o in list(sc.objects): bpy.data.objects.remove(o)
    sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = SPP; sc.cycles.use_denoising = False; sc.cycles.max_bounces = 3; sc.render.image_settings.file_format = 'PNG'
    try: sc.view_settings.view_transform = 'Standard'
    except Exception: pass
    w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; bg = w.node_tree.nodes['Background']; bg.inputs[0].default_value = (.46, .62, .95, 1); bg.inputs[1].default_value = .75
    sun = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN')); sun.data.energy = 2.6; sun.data.angle = .03; sun.data.color = (1., .93, .82); sun.rotation_euler = (math.radians(62), 0, math.radians(-42)); sc.collection.objects.link(sun)
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.clip_end = 3000


def group(big, seed, at=(0., 0.), yaw=None, wind=.5):
    """About what LookSnow2Rules.Pieces lays out: the big part, a small brother, a snowy rock, ice, drifts along the wind, stones."""
    g = np.random.default_rng(seed); x0, y0 = at; put('snow2_' + BIG[big], (x0, y0, -.05), g.uniform(0, 6) if yaw is None else yaw, g.uniform(.95, 1.2)); t0 = g.uniform(0, 6)
    for i in range(3):
        a = t0 + i * 2.1 + g.uniform(-.4, .4); d = g.uniform(7., 10.); p = (x0 + math.cos(a) * d, y0 + math.sin(a) * d, 0)
        if i == 0: put('snow2_' + BIG[(big + 2 + int(g.integers(0, 6))) % 9], p, g.uniform(0, 6), g.uniform(.42, .55))
        elif i == 1: w = g.uniform(1.8, 3.); put('rock_%d' % g.integers(1, 9), (p[0], p[1], -w * .1), g.uniform(0, 6), (w, w * g.uniform(.55, .9), w * g.uniform(.75, 1.15)))
        else: h = g.uniform(1.8, 2.8); put('cluster_%d' % g.integers(1, 5), (p[0], p[1], -h * .05), g.uniform(0, 6), (h * .85, h, h * .85))
    for i in range(4):
        a = t0 + 1. + i * 1.57 + g.uniform(-.4, .4); d = g.uniform(5.5, 11.) if i else 6.5
        put('snow2_drift_%d' % ((3, 2, 2, 1)[i]), (x0 + math.cos(a) * d, y0 + math.sin(a) * d, 0), wind + g.uniform(-.26, .26), g.uniform(.85, 1.2))
    for i in range(4):
        a = g.uniform(0, 6.3); d = g.uniform(3., 10.5); w = g.uniform(.4, .9); put('rock_%d' % g.integers(1, 9), (x0 + math.cos(a) * d, y0 + math.sin(a) * d, -w * .1), a, (w, w * .7, w * .9))


setup(); os.makedirs(OUT, exist_ok=True); ground(); path = os.path.join(OUT, '_t_' + TILE + '.png')
if TILE in BIG or TILE == 'drifts':
    if TILE == 'drifts':
        put('snow2_drift_1', (-7.5, -1, 0), .3); put('snow2_drift_2', (-1, 0, 0), .2); put('snow2_drift_3', (9, 2.5, 0), .1); lo = np.array([-10, 0, -4.]); hi = np.array([15.5, 1.9, 6.])
    else: lo, hi = put('snow2_' + TILE)
    c = Vector(((lo[0] + hi[0]) / 2, (lo[2] + hi[2]) / 2, (lo[1] + hi[1]) * .45)); s = max(hi - lo)
    shot(path, c + Vector((-.62, -1., .0)).normalized() * s * 1.5 + Vector((0, 0, 1.75 - c.z + s * .14)), c, 640, 420)
elif TILE[0] == 'g':
    i = int(TILE[1]); group((0, 4, 1)[i], 3 + i, yaw=(.3, -.5, .4)[i]); r = np.random.default_rng(50 + i)
    pines([(r.uniform(-60, 60), r.uniform(14, 110), r.uniform(6, 10)) for q in range(16)]); shot(path, (-9, -24, 1.7), (0, 0, 2.4), 1066, 500, 32.)
else:
    r = np.random.default_rng(7); pines([(r.uniform(-170, 170), r.uniform(-90, 330), r.uniform(6, 10)) for q in range(170)])
    for q in range(85): put('snow2_drift_1', (r.uniform(-170, 170), r.uniform(-90, 330), 0), r.uniform(0, 6), (1.5, .55, 1.5))
    if TILE == 'far1':
        n = 0
        for row in range(5):
            for col in range(-2, 3):
                x = col * 90. + (45. if row % 2 else 0.) + r.uniform(-9, 9); y = -65. + row * 78. + r.uniform(-9, 9); group((n * 4 + row) % 9, 100 + n, (x, y)); n += 1
    shot(path, (0, -125, 1.75), (0, 80, 5.), 1600, 500, 30.)
print('TILE', path)
