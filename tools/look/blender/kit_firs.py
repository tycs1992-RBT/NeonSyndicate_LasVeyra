# kit_firs.py: the firs of the snow land. Real hanging boughs with needle fringes, pillows of snow on them, a dark core behind them.
# The first pines (kit_nature.py) were level cards on a pole: from the side one saw only their thin edges, from far away only the pole.
# blender -b --factory-startup -t 4 -P kit_firs.py -- <out folder> <picture.jpg or -> [pine_1 pine_2 pine_3 pine_4]
import bpy, sys, os, math
import numpy as np
from mathutils import Vector
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
import kitlib as L
from kit_nature import k_tube, TILE

SHEET = os.path.join(HERE, '..', '..', '..', 'Assets', 'NeonSyndicate', 'Resources', 'Look', 'Plants', 'Sprays_A.png')
UP = np.array([0, 0, 1.0])
SOLID = [0.0444, 0.2861]    # a dark place in the leaf sheet that is all leaf: solid pieces (snow, core) take their colour here


def unit(v):
    return v / (np.linalg.norm(v, axis=-1, keepdims=True) + 1e-9)


def tile(name, e, r):
    """picture coordinates of a needle spray: e -0.5 to 0.5 across, r 0 foot to 1 tip"""
    c, w = TILE[name]
    return np.stack([(c + .01 + .98 * (e + .5)) / 4, 1 - (w + 1 - (.01 + .98 * r)) / 2], -1)


def grid(rows, cols):
    b = np.arange((rows - 1) * cols).reshape(rows - 1, cols)[:, :-1].ravel()
    return np.stack([b, b + 1, b + cols + 1, b + cols], 1)


class Bough:
    """a branch that leaves the trunk, sags under its snow and lifts its tip a little"""

    def __init__(s, foot, angle, long, rise, sag, lift):
        s.foot, s.long = np.asarray(foot, float), long
        s.d = np.array([math.cos(angle), math.sin(angle), 0.0]); s.side = np.array([-s.d[1], s.d[0], 0.0])
        s.rise, s.sag, s.lift = rise, sag, lift

    def at(s, t):
        t = np.asarray(t, float)
        return s.foot + s.long * (s.d * t[..., None] + UP * (s.rise * t - s.sag * t * t + s.lift * t ** 3)[..., None])

    def along(s, t):
        t = np.asarray(t, float)
        return unit(s.d + UP * (s.rise - 2 * s.sag * t + 3 * s.lift * t * t)[..., None])

    def up(s, t):
        return unit(np.cross(s.along(t), s.side))


def fan(k, b, picture, rows, half, fold, shade, low=0.0, a=0.0, z=1.0, rnd=.5, sink=0.0, wind=1.0, crown=None):
    """a needle spray folded over the bough like a roof: fold is how steeply both sides hang (degrees)"""
    t = np.linspace(a, z, rows); P, U = b.at(t), b.up(t); f = math.radians(fold); V = []; N = []; UV = []; O = []; W = []
    r = np.linspace(low, 1, rows)
    for e in (-1.0, 0.0, 1.0):
        p = P + b.side * (half * e * math.cos(f)) - U * (half * abs(e) * math.sin(f)) - U * sink
        n = U * math.cos(f) + b.side * (e * math.sin(f)) + b.d * .35
        V.append(p); N.append(unit(n)); UV.append(tile(picture, np.full(rows, e * .5), r))
        O.append(np.clip(shade * (.42 + .58 * t) + .10 * abs(e), 0, 1)); W.append(np.clip(wind * (.10 + .75 * t + .15 * abs(e)), 0, 1))
    V, N, UV, O, W = (np.stack(x, 1).reshape(rows * 3, -1) for x in (V, N, UV, O, W))
    k.add(V, grid(rows, 3), rnd, True, 'leaf', uv=UV, nrm=N, occ=O[:, 0], free=W[:, 0])


def pillow(k, b, g, half, thick, fold, rows, cols, rnd, wind, a=.14, z=.97):
    """snow that lies on the bough, thick in the middle, lumpy, gone at both ends"""
    t = np.linspace(a, z, rows); P, U, T = b.at(t), b.up(t), b.along(t); e = np.linspace(-1, 1, cols); f = math.tan(math.radians(fold)) * .8
    body = np.sin(math.pi * np.clip((t - a) / (z - a), .03, .97)) ** .42; lump = 1 + g.uniform(-.38, .38, rows); wide = half * body * (1 + g.uniform(-.30, .30, rows)); high = thick * body * lump
    top = np.cos(e * math.pi / 2) ** .7
    V = P[:, None] + b.side * (wide[:, None] * e)[..., None] + UP * ((high[:, None] * top) - (wide[:, None] * abs(e)) * f)[..., None]
    V[:, :, 2] += .012
    A = np.gradient(V, axis=0) if rows > 2 else np.repeat((V[1] - V[0])[None], rows, 0); B = np.gradient(V, axis=1); n = np.cross(A, B); n = np.where(n[..., 2:] < 0, -n, n); n = unit(unit(n) + UP * .55)
    n = unit(n * [1, 1, .45] + b.side * (e * .42)[None, :, None] + UP * .80); n[..., 2] = np.maximum(n[..., 2], .76); n = unit(n)
    o = np.clip(np.broadcast_to(.50 + .50 * top ** .8, (rows, cols)) * (.80 + .20 * body[:, None]) * g.uniform(.93, 1.0, (rows, cols)), 0, 1); w = np.broadcast_to(np.clip(wind * (.10 + .75 * t), 0, 1)[:, None], (rows, cols)); m = rows * cols
    k.add(V.reshape(-1, 3), grid(rows, cols), rnd, True, 'leaf', uv=np.tile(SOLID, (m, 1)), nrm=n.reshape(-1, 3), occ=o.reshape(-1), free=w.reshape(-1))


def skirt(k, axis, z1, z0, r1, r0, sides, jag, g, shade, rnd=.5, snow=0.0, wind=0.0, turn=0.0, dust=0.0):
    """a ragged cone: the solid shape behind the sprays, or a whole tier for trees far away. snow lifts the normals of its upper rim,
    dust lifts some corners at random: snow that fell through the boughs"""
    a = turn + np.arange(sides * 2) * math.pi / sides; low = np.where(np.arange(sides * 2) % 2 == 0, 1.0, jag) * (1 + g.uniform(-.10, .10, sides * 2)); c1, c0 = axis(z1), axis(z0)
    D = np.stack([np.cos(a), np.sin(a), 0 * a], 1)
    top = c1 + D * r1; bot = c0 + D * (r0 * low)[:, None] + UP * ((1 - low) * (z1 - z0) * .55)[:, None]
    V = np.concatenate([top, bot]); n = sides * 2; i = np.arange(n); j = (i + 1) % n; F = np.stack([i, j, j + n, i + n], 1)
    slope = unit(D * (z1 - z0) + UP * max(r0 - r1, .01)); N = np.concatenate([unit(slope * (1 - snow) + UP * snow * 1.3), unit(slope * .55 + D * .75 - UP * .05)]) if snow else unit(np.concatenate([D, D]) + UP * g.uniform(-.15, dust, (n * 2, 1)))
    O = np.concatenate([np.full(n, shade * .75), np.full(n, shade)]); W = np.concatenate([np.full(n, wind * .3), np.full(n, wind)])
    k.add(V, F, rnd, True, 'leaf', uv=np.tile(SOLID, (len(V), 1)), nrm=N, occ=O, free=W)


def fir(seed, H, R, tiers, bare, slim=.86, sag=1.0, load=1.0, gaps=0.0, bend=0.0, stubs=0, crown=1.0):
    """H height, R reach of the lowest boughs, bare share of naked trunk, load how much snow, gaps share of missing boughs, bend how far the wind pushed it"""
    def fn(k):
        g = np.random.default_rng(seed); lod = k.lod; side = g.uniform(0, 6.28); lean = np.array([math.cos(side), math.sin(side), 0.0]) * bend

        def axis(z):
            t = z / H
            return np.array([0, 0, z]) + lean * (t * t) * H

        reach = lambda t: R * (max(0.0, 1 - (t - bare) / (1 - bare)) ** slim) * crown + .16
        # ---- trunk with a flare at its foot
        n = [12, 8, 4, 3][lod]; t = np.linspace(0, 1, n) ** 1.15; P = np.array([axis(H * .965 * x) for x in t]); P[0, 2] = -.35; rad = .0165 * H * (1 - t) ** .9 + .012 + .012 * H * np.exp(-t * 26)
        q = k_tube(P, rad, [10, 7, 4, 3][lod]); k.add(q[0], q[1], .5, True, 'bark', occ=np.clip(1.05 - q[0][:, 2] / H * 1.4, .28, .95), free=np.clip((q[0][:, 2] / H) ** 2 * .10, 0, 1))
        if lod < 2:
            for i in range(5):
                a = i * 1.257 + g.uniform(-.3, .3); d = np.array([math.cos(a), math.sin(a), 0]); w = .0165 * H
                q = k_tube(np.array([d * w * .7 + UP * .34, d * w * 1.6 + UP * .10, d * w * 3.0 - UP * .10]), np.array([w * .42, w * .34, w * .12]), 5 if lod == 0 else 4); k.add(q[0], q[1], .5, True, 'bark', occ=np.full(len(q[0]), .8), free=np.zeros(len(q[0])))
            # the drift that gathers round the foot
            a = np.arange(12) * math.pi / 6; r = .10 * H * (1 + g.uniform(-.18, .18, 12)); D = np.stack([np.cos(a), np.sin(a), 0 * a], 1); V = np.concatenate([D * .02 * H + UP * .17, D * (r * .55)[:, None] + UP * .11, D * r[:, None] - UP * .14]); i = np.arange(12); j = (i + 1) % 12
            F = np.concatenate([np.stack([i, i + 12, j + 12, j], 1), np.stack([i + 12, i + 24, j + 24, j + 12], 1)]); k.add(V, F, .5, True, 'leaf', uv=np.tile(SOLID, (36, 1)), nrm=np.concatenate([np.tile(UP, (24, 1)), unit(D * .5 + UP)]), occ=np.concatenate([np.full(12, .6), np.full(24, .95)]), free=np.zeros(36))
            for i in range(stubs):   # dead twigs under the crown
                a = g.uniform(0, 6.28); z = H * bare * g.uniform(.45, 1.0); d = np.array([math.cos(a), math.sin(a), -.25]); l = g.uniform(.35, .9); q = k_tube(np.array([axis(z), axis(z) + d * l * .5, axis(z) + d * l - UP * .12]), np.array([.026, .016, .005]), 4); k.add(q[0], q[1], .5, True, 'bark', occ=np.full(len(q[0]), .6), free=np.full(len(q[0]), .15))
        # ---- the dark core, so that no sky and no pole shows through the crown
        m = [tiers // 2 + 2, tiers // 2, 6, 5][lod]
        for i in range(m):
            t0 = bare + (.955 - bare) * i / m; t1 = min(.985, t0 + (.955 - bare) / m * 1.7); r0 = reach(t0) * ((.54 if lod < 2 else .60) - .26 * t0)
            if lod < 3: skirt(k, axis, H * t1, H * t0 - .10, r0 * .16, r0, [8, 6, 5][lod], .52, g, .34 + .14 * t0, .35, 0.0, .15, g.uniform(0, 1), .95)
        # ---- boughs, tier by tier
        if lod < 3:
            n = [tiers, tiers, int(tiers * .56)][lod]; turn = g.uniform(0, 6.28)
            for i in range(n):
                t = bare + (.945 - bare) * (i + .3) / n; m = max(4, int(round((7.4 - 2.3 * t) * [1, .82, .82][lod]))); turn += 2.4
                for j in range(m):
                    if g.random() < gaps * (1.35 if math.cos(turn + j * 6.283 / m - side) < 0 else .4): continue
                    a = turn + j * 2 * math.pi / m + g.uniform(-.20, .20); l = reach(t) * g.uniform(.80, 1.14) * (1 + .16 * t); z = H * t + g.uniform(-.10, .10) * H / tiers
                    if l < .12: continue
                    rise = -.16 + .95 * t ** 1.6 + g.uniform(-.07, .07); drop = (.46 - .22 * t) * sag * g.uniform(.8, 1.2)
                    rise = max(rise, (.34 - z) / l + drop - .15)      # the lowest ones lie on the snow, they do not dig into it
                    b = Bough(axis(z), a, l, rise, drop, .15); w = .10 + .16 * l; r = g.random(); half = l * (.50 if lod < 2 else .62) * (1 if l > .9 else 1.15); sh = .62 + .34 * t
                    if lod == 0:
                        fan(k, b, 'pine_a', 4, half, 27, sh, 0, .0, 1.0, r, 0, w); fan(k, b, 'pine_b', 3, min(half * .85, .62), 63, sh * .62, 0, .04, .93, r * .9, .03, w)
                        if l > .85:
                            for e in (-1, 1):
                                s0 = g.uniform(.30, .46); c = Bough(b.at(np.array(s0)), a + e * g.uniform(.50, .75), l * g.uniform(.46, .60), b.rise - 2 * b.sag * s0 - .06, .50, .10); c.rise = max(c.rise, (.22 - c.foot[2]) / c.long + .40); fan(k, c, 'pine_b', 3, c.long * .50, 38, sh * .92, 0, 0, 1, g.random(), 0, w)
                                if g.random() < .55 * load: pillow(k, c, g, c.long * .15, .035 + .022 * l, 30, 4, 3, r, w, .20, .90)
                    elif lod == 1:
                        fan(k, b, 'pine_a', 3, half * 1.10, 32, sh, 0, .0, 1.0, r, 0, w); fan(k, b, 'pine_b', 2, min(half * .95, .75), 62, sh * .62, 0, .04, .93, r * .9, .03, w)
                    else:
                        fan(k, b, 'pine_a', 2, half * 1.05, 40, sh, 0, .02, 1.05, r, 0, w)
                    if g.random() < (.70 + .25 * t) * load:
                        heavy = g.uniform(.75, 1.25) * load; wide, high = half * [.33, .38, .46][lod] * heavy ** .5, (.050 + .038 * l) * heavy
                        if lod == 0 and l > 1.0:
                            cut = g.uniform(.40, .62); pillow(k, b, g, wide * g.uniform(.70, 1.0), high * g.uniform(.8, 1.2), 27, 5, 5, .5 + .4 * r, w, g.uniform(.08, .20), cut + .05)
                            if g.random() < .86: pillow(k, b, g, wide * g.uniform(.75, 1.15), high * g.uniform(.7, 1.1), 27, 5, 4, .5 + .4 * r, w, cut - .04, g.uniform(.84, .98))
                        else: pillow(k, b, g, wide, high, [27, 32, 38][lod], [5, 4, 3][lod], [5, 3, 3][lod], .5 + .4 * r, w, g.uniform(.10, .24), g.uniform(.86, .98))
        else:
            n = 6
            for i in range(n):
                t0 = bare + (.95 - bare) * i / n; t1 = min(1.0, t0 + (.95 - bare) / n * 1.55); r0 = reach(t0) * .93; skirt(k, axis, H * t1, H * t0 - .25, r0 * .10, r0, 6, .66, g, .55 + .3 * t0, .5, .62, .1, i * .55)
        # ---- the leading shoot
        if lod < 3:
            for i in range(3 if lod == 0 else 2):
                b = Bough(axis(H * .90), i * 2.1 + side, H * .012, 7.6, 0, 0); a = i * math.pi / 3 + side; d = np.array([math.cos(a), math.sin(a), 0]); z = np.linspace(0, 1, 2); P = axis(H * .895)[None] + UP * (z * H * .118)[:, None]; V = np.concatenate([P - d * H * .034, P + d * H * .034])
                nn = np.tile(unit(np.array([-d[1], d[0], .82])), (4, 1)); k.add(V, [(0, 2, 3, 1)], .5, True, 'leaf', uv=np.concatenate([tile('pine_a', np.full(2, -.5), z), tile('pine_a', np.full(2, .5), z)]), nrm=nn, occ=np.array([.7, 1, .7, 1]), free=np.full(4, .35))
        else:
            skirt(k, axis, H * 1.0, H * .86, .01, reach(.86) * .85, 4, .8, g, .8, .5, .5, .1)
    return fn


P = {'pine_1': fir(311, 11.0, 2.75, 17, .065), 'pine_2': fir(322, 14.0, 2.65, 23, .095, .80, 1.15), 'pine_3': fir(333, 7.6, 2.25, 13, .035, .92, .85, 1.25), 'pine_4': fir(344, 12.5, 2.45, 18, .20, .74, 1.1, .8, .24, .05, 9)}


# ---------------------------------------------------------------- pictures with the real needle sheet and the game's rule for snow
def material(name, leaf):
    m = bpy.data.materials.new(name); m.use_nodes = True; t = m.node_tree; t.nodes.clear(); new, link = t.nodes.new, t.links.new
    out = new('ShaderNodeOutputMaterial'); dif = new('ShaderNodeBsdfDiffuse'); shade = new('ShaderNodeVertexColor'); shade.layer_name = 'Shade'; sep = new('ShaderNodeSeparateColor'); link(shade.outputs['Color'], sep.inputs[0])
    mul = new('ShaderNodeMix'); mul.data_type = 'RGBA'; mul.blend_type = 'MULTIPLY'; mul.inputs[0].default_value = 1.0
    grey = new('ShaderNodeCombineColor'); [link(sep.outputs[0], grey.inputs[i]) for i in range(3)]
    nor = new('ShaderNodeAttribute'); nor.attribute_name = 'Nrm'     # the game uses the mesh's own normal on both sides of a leaf
    if not leaf:
        mul.inputs[6].default_value = (.085, .055, .038, 1); link(grey.outputs[0], mul.inputs[7]); link(mul.outputs[2], dif.inputs[0]); link(dif.outputs[0], out.inputs[0]); return m
    im = new('ShaderNodeTexImage'); im.image = bpy.data.images.load(os.path.abspath(SHEET), check_existing=True); link(im.outputs[0], mul.inputs[6]); link(grey.outputs[0], mul.inputs[7])
    snow = new('ShaderNodeMix'); snow.data_type = 'RGBA'; link(sep.outputs[1], snow.inputs[0]); link(mul.outputs[2], snow.inputs[6]); snow.inputs[7].default_value = (.80, .85, .92, 1); link(snow.outputs[2], dif.inputs[0]); link(nor.outputs['Vector'], dif.inputs['Normal'])
    thr = new('ShaderNodeBsdfTranslucent'); link(mul.outputs[2], thr.inputs[0]); both = new('ShaderNodeMixShader'); both.inputs[0].default_value = .18; link(dif.outputs[0], both.inputs[1]); link(thr.outputs[0], both.inputs[2])
    cut = new('ShaderNodeMath'); cut.operation = 'GREATER_THAN'; cut.inputs[1].default_value = .4; link(im.outputs[1], cut.inputs[0]); air = new('ShaderNodeBsdfTransparent'); mix = new('ShaderNodeMixShader'); link(cut.outputs[0], mix.inputs[0]); link(air.outputs[0], mix.inputs[1]); link(both.outputs[0], mix.inputs[2]); link(mix.outputs[0], out.inputs[0]); return m


def stand(res, lod, where, mats, size=1.0, turn=0.0):
    V, T, N, C, sl, names, uv = res[lod]; c, s = math.cos(turn), math.sin(turn); M = np.array([[c, -s, 0], [s, c, 0], [0, 0, 1]])
    me = bpy.data.meshes.new('t'); me.from_pydata((V @ M.T * size + where).tolist(), [], T.tolist()); me.update()
    for n in names: me.materials.append(mats[n])
    me.polygons.foreach_set('material_index', np.asarray(sl, np.int32)); me.uv_layers.new(name='UVMap').data.foreach_set('uv', uv[T].astype(np.float32).ravel())
    z = np.clip((N[..., 2] - .25) / .45, 0, 1); z = z * z * (3 - 2 * z) * .9; sh = .45 + .55 * C[..., 0]; col = np.stack([sh, z, 0 * z, 0 * z + 1], -1); me.color_attributes.new('Shade', 'FLOAT_COLOR', 'CORNER').data.foreach_set('color', col.astype(np.float32).ravel())
    me.attributes.new('Nrm', 'FLOAT_VECTOR', 'CORNER').data.foreach_set('vector', (N @ M.T).astype(np.float32).ravel()); me.normals_split_custom_set((N @ M.T).reshape(-1, 3).tolist()); o = bpy.data.objects.new('t', me); bpy.context.scene.collection.objects.link(o)


def picture(all_, path):
    sc = bpy.context.scene
    for o in list(sc.objects): bpy.data.objects.remove(o)
    mats = {'leaf': material('leaf', True), 'bark': material('bark', False)}; g = np.random.default_rng(5); names = list(all_); x = 0.0
    for i, n in enumerate(names):   # front row: every fir from close by
        stand(all_[n], 0, np.array([(i - (len(names) - 1) / 2) * 6.6, 0, 0]), mats)
    for lod, y, many in ((1, 24, 7), (2, 62, 13), (3, 150, 34)):   # behind: the plainer ones at the distances where the game shows them
        for i in range(many):
            n = names[int(g.integers(len(names)))]; stand(all_[n], lod, np.array([(i - (many - 1) / 2) * (y * .30 + 4) * .62 + g.uniform(-2, 2), y + g.uniform(-.1, .2) * y, 0]), mats, g.uniform(.75, 1.15), g.uniform(0, 6))
    me = bpy.data.meshes.new('ground'); me.from_pydata([(-600, -60, 0), (600, -60, 0), (600, 900, 0), (-600, 900, 0)], [], [(0, 1, 2, 3)]); m = bpy.data.materials.new('g'); m.use_nodes = True; m.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (.74, .79, .86, 1); m.node_tree.nodes['Principled BSDF'].inputs['Roughness'].default_value = .9; me.materials.append(m); sc.collection.objects.link(bpy.data.objects.new('ground', me))
    sun = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN')); sun.data.energy = 3.4; sun.data.color = (1, .95, .87); sun.data.angle = .02; sun.rotation_euler = (math.radians(52), 0, math.radians(-38)); sc.collection.objects.link(sun)
    w = bpy.data.worlds.new('w'); w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.36, .52, .74, 1); w.node_tree.nodes['Background'].inputs[1].default_value = .75; sc.world = w
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); cam.data.lens = 26; cam.data.clip_end = 2000; cam.location = (0, -20.5, 1.7); cam.rotation_euler = (math.radians(100.5), 0, 0); sc.collection.objects.link(cam); sc.camera = cam
    sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = 20; sc.cycles.use_denoising = False; sc.cycles.transparent_max_bounces = 40; sc.cycles.max_bounces = 3; sc.view_settings.view_transform = 'Standard'
    sc.render.resolution_x, sc.render.resolution_y = 1700, 1000; sc.render.image_settings.file_format = 'JPEG'; sc.render.filepath = path; bpy.ops.render.render(write_still=True)


if __name__ == '__main__':
    a = sys.argv[sys.argv.index('--') + 1:]; names = a[2:] or list(P); done = {}
    for n in names: done[n] = L.make(n, P[n], a[0], seed=sum(map(ord, n)), lods=4)
    if a[1] != '-': picture(done, a[1])
