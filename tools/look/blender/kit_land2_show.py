"""Contact sheet of the open land kit: the ten parts by day, then three groups on their ground at eye height.

Reads the LKM1 files as the game does (one sided: a face seen from behind is not drawn, so a hole shows a wrong face),
shades stone by the baked shade and edge wear of the file, and writes one sheet1.jpg.

Run: blender -b --factory-startup -t 4 -P kit_land2_show.py -- <kit folder> <out folder> [samples] [one tile: a part name or g0, g1, g2]
Rows of the sheet: geode, ribs, fins, tree, waystones / stair, basalt, spring, glasscrest, cairn / badlands group on
clay, dune group on glass splinters, steppe group on gravel.
"""
import sys, os, math, struct
import bpy, numpy as np
from mathutils import Vector

A = sys.argv[sys.argv.index('--') + 1:]; KIT, OUT = A[0], A[1]; SPP = int(A[2]) if len(A) > 2 else 20; ONLY = A[3] if len(A) > 3 else None
ROCK = {'ember': (.30, .27, .25), 'storm': (.31, .30, .29), 'glass': (.33, .36, .41), 'red': (.60, .37, .27), 'pale': (.55, .49, .41), 'peak': (.66, .68, .72)}
GEM = {'ember': ((1., .26, .03), (.25, .02, .01)), 'storm': ((.10, .80, .78), (.02, .22, .25)), 'glass': ((.30, .66, 1.), (.04, .16, .36))}
GROUND = {'ember': (.56, .36, .25), 'glass': (.74, .61, .42), 'storm': (.60, .55, .41)}
_parts = {}; _mats = {}


def load(name):
    if name in _parts: return _parts[name]
    d = open(os.path.join(KIT, name + '.bytes'), 'rb').read(); at = 8
    v, s = struct.unpack_from('<ii', d, at); at += 8; slots = []; total = 0
    for i in range(s):
        ln = struct.unpack_from('<i', d, at)[0]; nm = d[at + 4:at + 4 + ln].decode(); at += 4 + ln; f, c = struct.unpack_from('<ii', d, at); at += 8; slots.append((nm, f, c)); total += c
    a = np.frombuffer(d, np.dtype([('p', '<f4', 3), ('n', 'i1', 4), ('c', 'u1', 4), ('u', '<f2', 2)]), v, at); at += v * 24
    I = np.frombuffer(d, '<u4', total, at).reshape(-1, 3)
    _parts[name] = (a, I, slots); return _parts[name]


def mat(slot, style):
    key = slot + '/' + style
    if key in _mats: return _mats[key]
    m = bpy.data.materials.new(key); m.use_nodes = True; m.use_backface_culling = True; nt = m.node_tree; N = nt.nodes; L = nt.links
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

    def rgbmul(x, y, fac=1.):
        n = N.new('ShaderNodeMixRGB'); n.blend_type = 'MULTIPLY'; n.inputs[0].default_value = fac
        for i, q in enumerate((x, y)):
            if isinstance(q, tuple): n.inputs[i + 1].default_value = (*q, 1)
            else: L.new(q, n.inputs[i + 1])
        return n.outputs[0]
    if slot == 'crystal':
        tip, deep = GEM.get(style, GEM['storm']); ramp = N.new('ShaderNodeMixRGB'); t = math2('MULTIPLY', math2('SUBTRACT', col.outputs['Alpha'], .75), 4.)
        L.new(t, ramp.inputs[0]); ramp.inputs[1].default_value = (*deep, 1); ramp.inputs[2].default_value = (*tip, 1)
        L.new(ramp.outputs[0], b.inputs['Base Color']); b.inputs['Roughness'].default_value = .08; L.new(ramp.outputs[0], b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = .9
    else:
        base = {'stone': (.50, .48, .45), 'wood': (.30, .23, .16), 'leaf': (.62, .54, .27)}.get(slot) or ROCK.get(style, ROCK['pale'])
        tc = N.new('ShaderNodeTexCoord'); no = N.new('ShaderNodeTexNoise'); no.inputs['Scale'].default_value = 1.6; no.inputs['Detail'].default_value = 9.; L.new(tc.outputs['Object'], no.inputs['Vector'])
        wv = N.new('ShaderNodeTexWave'); wv.bands_direction = 'Z'; wv.inputs['Scale'].default_value = 1.3; wv.inputs['Distortion'].default_value = 5.; wv.inputs['Detail'].default_value = 3.; L.new(tc.outputs['Object'], wv.inputs['Vector'])
        shade = math2('POWER', sep.outputs[0], 1.25); wear = math2('ADD', math2('MULTIPLY', sep.outputs[1], .7), .65)
        lay = math2('ADD', math2('MULTIPLY', wv.outputs['Fac'], .34 if slot == 'rock' else .12), .78); grain = math2('ADD', math2('MULTIPLY', no.outputs['Fac'], .5), .72)
        k = math2('MULTIPLY', math2('MULTIPLY', shade, wear), math2('MULTIPLY', lay, grain)); cm = N.new('ShaderNodeCombineColor')
        for i in range(3): L.new(k, cm.inputs[i])
        L.new(rgbmul(base, cm.outputs[0]), b.inputs['Base Color']); b.inputs['Roughness'].default_value = .85
        bp = N.new('ShaderNodeBump'); bp.inputs['Strength'].default_value = .5; L.new(no.outputs['Fac'], bp.inputs['Height']); L.new(bp.outputs[0], b.inputs['Normal'])
    _mats[key] = m; return m


def put(name, style, loc=(0, 0, 0), yaw=0., scale=(1, 1, 1)):
    a, I, slots = load(name); me = bpy.data.meshes.new(name); mi = np.zeros(len(I), np.int32)
    for k, (nm, f, c) in enumerate(slots): mi[f // 3:(f + c) // 3] = k
    ok = (I[:, 0] != I[:, 1]) & (I[:, 1] != I[:, 2]) & (I[:, 0] != I[:, 2]); I = I[ok]; mi = mi[ok]   # a triangle with one corner twice crashes Blender
    me.from_pydata(a['p'][:, [0, 2, 1]].astype(float).tolist(), [], I[:, [0, 2, 1]].tolist()); me.update()
    ca = me.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT'); ca.data.foreach_set('color', (a['c'] / 255.).astype(np.float32).ravel())
    for k, (nm, f, c) in enumerate(slots): me.materials.append(mat(nm, style))
    me.polygons.foreach_set('material_index', mi)
    nn = (a['n'][:, [0, 2, 1]] / 127.).astype(float); ln = np.linalg.norm(nn, axis=1); nn[ln < .5] = (0, 0, 1.); nn /= np.maximum(np.linalg.norm(nn, axis=1, keepdims=True), 1e-6)
    try: me.normals_split_custom_set_from_vertices(nn.tolist())
    except Exception as e: print('normals', e)
    o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o)
    if isinstance(scale, (int, float)): scale = (scale,) * 3
    o.location = loc; o.rotation_euler = (0, 0, yaw); o.scale = (scale[0], scale[2], scale[1])   # game scale is (x, up, depth)
    lo = a['p'].min(0); hi = a['p'].max(0); return lo, hi


def ground(style):
    me = bpy.data.meshes.new('ground'); me.from_pydata([(-450, -450, 0), (450, -450, 0), (450, 450, 0), (-450, 450, 0)], [], [(0, 1, 2, 3)]); me.update(); o = bpy.data.objects.new('ground', me); bpy.context.scene.collection.objects.link(o); m = bpy.data.materials.new('ground'); m.use_nodes = True; b = m.node_tree.nodes['Principled BSDF']
    no = m.node_tree.nodes.new('ShaderNodeTexNoise'); no.inputs['Scale'].default_value = .5; no.inputs['Detail'].default_value = 8.; mx = m.node_tree.nodes.new('ShaderNodeMixRGB')
    c = [x * .8 for x in GROUND[style]]; mx.inputs[1].default_value = (*[x * .82 for x in c], 1); mx.inputs[2].default_value = (*[min(1, x * 1.12) for x in c], 1)
    m.node_tree.links.new(no.outputs['Fac'], mx.inputs[0]); m.node_tree.links.new(mx.outputs[0], b.inputs['Base Color']); b.inputs['Roughness'].default_value = .95; o.data.materials.append(m)


def shot(path, eye, look, w, h, lens=32.):
    sc = bpy.context.scene; cam = sc.camera; cam.location = eye; cam.rotation_euler = (Vector(look) - Vector(eye)).to_track_quat('-Z', 'Y').to_euler(); cam.data.lens = lens
    sc.render.resolution_x = w; sc.render.resolution_y = h; sc.render.filepath = path; bpy.ops.render.render(write_still=True)


def clear():
    for o in list(bpy.context.scene.objects):
        if o.type == 'MESH': o.hide_render = True   # removing them crashed Blender 5.2 in the next render


def setup():
    sc = bpy.context.scene
    for o in list(sc.objects): bpy.data.objects.remove(o)
    sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = SPP; sc.cycles.use_denoising = False; sc.cycles.max_bounces = 3
    sc.render.image_settings.file_format = 'PNG'
    try: sc.view_settings.view_transform = 'Standard'
    except Exception: pass
    w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; bg = w.node_tree.nodes['Background']; bg.inputs[0].default_value = (.50, .68, .98, 1); bg.inputs[1].default_value = .6
    sun = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN')); sun.data.energy = 3.0; sun.data.angle = .03; sun.rotation_euler = (math.radians(56), 0, math.radians(-38)); sc.collection.objects.link(sun)
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.clip_end = 2000


def group(big, style, rock, kind, seed):
    """About what LookLand2Rules.Pieces lays out: the big part, a small brother, rocks, stones, tufts and the ground."""
    g = np.random.default_rng(seed); put('land2_' + big, style, yaw=g.uniform(0, 6))
    others = [n for n in ('cairn', 'geode', 'waystones', 'basalt', 'tree') if n != big]; t0 = g.uniform(0, 6)
    for i in range(3):
        a = t0 + i * 2.1 + g.uniform(-.4, .4); d = g.uniform(6.2, 9.4); p = (math.cos(a) * d, math.sin(a) * d, 0)
        if i == 0: put('land2_' + others[seed % 4], style, p, g.uniform(0, 6), .47)
        elif i == 1 and rock == 'red': put('hoodoo_1', rock, p, 0, (2.1, 4.4, 2.1))
        else:
            w = g.uniform(1.6, 2.9); put('rock_%d' % g.integers(1, 9), rock, (p[0], p[1], -w * .1), g.uniform(0, 6), (w, w * g.uniform(.55, .9), w * g.uniform(.75, 1.15)))
    for i in range(7):
        a = g.uniform(0, 6.3); d = g.uniform(2.8, 11); w = g.uniform(.3, .85)
        if i < 2: put('pebbles_%d' % (i + 1), rock, (math.cos(a) * d, math.sin(a) * d, 0), a, (2.6, 1.6, 2.6))
        else: put('rock_%d' % g.integers(1, 9), rock, (math.cos(a) * d, math.sin(a) * d, -w * .1), a, (w, w * .7, w * .9))
    for i in range(8):
        a = g.uniform(0, 6.3); d = g.uniform(3.2, 11); s = g.uniform(.8, 1.4); put('tuft_%d' % (1 + i % 2), rock, (math.cos(a) * d, math.sin(a) * d, 0), a, s)
    for i in range(3):
        a = t0 + .7 + i * 2.1; d = .5 if i == 0 else g.uniform(5.2, 6.7); p = (math.cos(a) * d, math.sin(a) * d, .01)
        if kind == 'gravel': put('land2_gravel', rock, p, a, 1.7 if i == 0 else 1.)
        elif kind == 'glass': put('land2_splinter', style, p, a, 1.5 if i == 0 else 1.)
        else: s = 3.3 if i == 0 else 2.4; put('wild_clay_%d' % (1 + i % 2), 'peak' if kind == 'salt' else 'pale', p, a, (s, 1, s))


setup(); os.makedirs(OUT, exist_ok=True); tiles = []
PARTS = (('geode', 'ember'), ('ribs', 'glass'), ('fins', 'ember'), ('tree', 'storm'), ('waystones', 'storm'), ('stair', 'glass'), ('basalt', 'ember'), ('spring', 'storm'), ('glasscrest', 'glass'), ('cairn', 'storm'))
for n, st in PARTS:
    if not os.path.exists(os.path.join(KIT, 'land2_' + n + '.bytes')) or (ONLY and ONLY != n): continue
    clear(); ground(st); lo, hi = put('land2_' + n, st); c = Vector(((lo[0] + hi[0]) / 2, (lo[2] + hi[2]) / 2, (lo[1] + hi[1]) * .45)); s = max(hi - lo)
    p = os.path.join(OUT, '_t_' + n + '.png'); shot(p, c + Vector((-.62, -1., .0)).normalized() * s * 1.55 + Vector((0, 0, 1.75 - c.z + s * .12)), c, 640, 420); tiles.append(p)
for i, (big, st, rock, kind) in enumerate((('fins', 'ember', 'red', 'clay'), ('ribs', 'glass', 'pale', 'glass'), ('waystones', 'storm', 'pale', 'gravel'))):
    if not os.path.exists(os.path.join(KIT, 'land2_' + big + '.bytes')) or (ONLY and ONLY != 'g%d' % i): continue
    clear(); ground(st); group(big, st, rock, kind, 3 + i); p = os.path.join(OUT, '_g_%d.png' % i); shot(p, (-9, -24, 1.7), (0, 0, 2.2), 1066, 500, 32.); tiles.append(p)

if ONLY: sys.exit(0)   # one tile a process: Blender 5.2 crashed now and then in the second render of one process
# one sheet: five part tiles a row, then the groups
rows = [tiles[i:i + 5] for i in range(0, len([t for t in tiles if '_t_' in t]), 5)] + [[t for t in tiles if '_g_' in t]]; rows = [r for r in rows if r]
W = 3200; H = sum(420 if '_t_' in r[0] else 500 for r in rows); sheet = np.zeros((H, W, 4), np.float32); sheet[..., 3] = 1; y = H
for r in rows:
    x = 0
    for t in r:
        im = bpy.data.images.load(t); w, h = im.size; px = np.array(im.pixels[:], np.float32).reshape(h, w, 4); sheet[y - h:y, x:x + w] = px[:, :W - x]; x += w; bpy.data.images.remove(im)
    y -= 420 if '_t_' in r[0] else 500
res = bpy.data.images.new('sheet', W, H); res.pixels = sheet.ravel().tolist(); sc = bpy.context.scene; sc.render.image_settings.file_format = 'JPEG'; sc.render.image_settings.quality = 88
res.save_render(os.path.join(OUT, 'sheet1.jpg'), scene=sc)
for t in tiles: os.remove(t)
print('SHEET', os.path.join(OUT, 'sheet1.jpg'), len(tiles), 'tiles')
