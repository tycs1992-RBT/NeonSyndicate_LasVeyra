"""The three aeries of the first sires: islands of rock and crystal that hang in the sky, each with a nest where a pet is
given something that stays (Gameplay/Bonds/BondSystem.Aeries.cs).

Writes aerie_wings, aerie_claws, aerie_crown (three levels each), their coarse twins aerie_*_solid (one level, what feet stand
on) and aerie_heart (the crystal that floats over the nest). LKM1, see kitlib.write.
Modelled with x along, y depth, z up; the ground in the middle of the island is z = 0. The front (-y, -z in the game) is open:
there he lands, and there the nest has its way in. Real sizes in metres: 36 m across, 28 m of rock below, up to 17 m above.

Run: blender -b --factory-startup -t 4 -P kit_aerie.py -- <folder for .bytes> <folder for pictures or ->
"""
import sys, os, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np
from kitlib import make, fbm, ridge
from kit_wilds import out
from kit_land2 import stone, sweep, shard

R = 17.5            # the island, middle to rim
NEST = 4.3          # the ring of the nest
FRONT = -math.pi / 2
WELL = np.array([0., 1.2, 0.])


def rim(a, seed):
    """how far the rim lies from the middle at an angle"""
    p = np.stack([np.cos(a) * 1.3, np.sin(a) * 1.3, np.full_like(a, seed * 3.1)], -1).reshape(-1, 3)
    return (R * (1 + .16 * fbm(p, 1.2, 3, seed)).reshape(np.shape(a)))


def ground(x, y, seed):
    """the height of the top: a shallow bowl, soft waves, flat where the nest lies"""
    r = np.hypot(x, y); p = np.stack([x, y, np.full_like(x, seed * 7.)], -1).reshape(-1, 3)
    w = fbm(p, .16, 3, seed + 5).reshape(np.shape(x)); flat = np.clip((r - NEST - 1.) / 4., 0, 1)
    return flat * (.55 * w + .75 * np.clip((r - 8.) / 9., 0, 1) ** 2)


def island(k, seed):
    na, nt, nb = ((108, 12, 26), (52, 7, 13), (22, 4, 6))[k.lod]
    a = np.arange(na) * 2 * math.pi / na; rr = rim(a, seed); V = [[0, 0, 0.]]; F = []
    for i in range(1, nt + 1):
        t = i / nt; x, y = np.cos(a) * rr * t, np.sin(a) * rr * t; V += np.stack([x, y, ground(x, y, seed)], 1).tolist()
    ring = lambda i: 1 + (i - 1) * na
    for j in range(na): F.append((0, ring(1) + j, ring(1) + (j + 1) % na))
    for i in range(1, nt):
        for j in range(na): q = (j + 1) % na; F += [(ring(i) + j, ring(i + 1) + j, ring(i + 1) + q), (ring(i) + j, ring(i + 1) + q, ring(i) + q)]
    V = np.array(V); F = np.array(F); n = np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]]); F = np.where((n[:, 2] < 0)[:, None], F[:, ::-1], F)
    k.add(V, F, .4, True, 'rock')
    # the body under it: a broken cone in layers, leaning a little, with deep furrows
    prof = np.array([(1., 0), (1.05, -.6), (1.03, -1.7), (.95, -3.2), (.90, -5.2), (.76, -8.), (.66, -10.8), (.50, -14.), (.41, -17.5), (.27, -21.), (.15, -24.5), (.02, -28.)])
    s = np.linspace(0, len(prof) - 1, nb + 1); pr = np.interp(s, np.arange(len(prof)), prof[:, 0]); pz = np.interp(s, np.arange(len(prof)), prof[:, 1])
    top = ground(np.cos(a) * rr, np.sin(a) * rr, seed); B = []
    for i in range(nb + 1):
        deep = np.clip(-pz[i] / 3., 0, 1); X = np.stack([np.cos(a) * 2.6, np.sin(a) * 2.6, np.full(na, pz[i] * .16 + seed)], 1)
        w = 1 + deep * (.20 * fbm(X, 1.1, 3, seed + 2) + .16 * (ridge(X * [1, 1, .5], 1.3, 3, seed + 9) - .3) + .05 * math.sin(pz[i] * 1.9 + seed))
        lean = np.clip(-pz[i] / 28., 0, 1) ** 1.6 * 3.
        B.append(np.stack([np.cos(a) * rr * pr[i] * w + lean, np.sin(a) * rr * pr[i] * w - lean * .5, pz[i] + top * np.clip(1 + pz[i] / 2., 0, 1)], 1))
    B = np.array(B); G = [(i * na + j, i * na + (j + 1) % na, (i + 1) * na + (j + 1) % na, (i + 1) * na + j) for i in range(nb) for j in range(na)]
    mid = np.repeat(np.stack([np.linspace(0, 3, nb + 1) ** 1.6 / 3 ** .6, np.zeros(nb + 1), pz], 1), na, 0)
    out(k, B.reshape(-1, 3), G, mid, .4, True, 'rock')
    return a, rr


def under(k, seed):
    """crystals that hang from the rock like roots"""
    g = np.random.default_rng(seed + 40)
    for i in range((34, 16, 7)[k.lod]):
        big = i < 7; a = i * 2.39996 + g.uniform(-.3, .3); z = -g.uniform(3.5, 19.) if not big else -g.uniform(9., 21.); q = np.interp(-z, [0, 3.2, 8, 14, 21, 28], [1., .92, .72, .47, .25, .05]) * R
        d = np.array([math.cos(a) * .35, math.sin(a) * .35, -1.]); p = np.array([math.cos(a) * q, math.sin(a) * q, z]) - np.array([math.cos(a), math.sin(a), 0]) * 1.2
        gg = np.random.default_rng(seed * 100 + i); shard(k, p, d, g.uniform(1., 1.7) if big else g.uniform(.3, .75), g.uniform(8., 14.) if big else g.uniform(2.5, 6.), gg)


def nest(k, seed):
    """a ring of old roots and crystal splinters, open at the front, with three eggs at its back"""
    g = np.random.default_rng(seed + 70); n = (104, 34, 0)[k.lod]
    if k.lod == 2 or k.solid:
        t = np.linspace(FRONT + .55, FRONT + 2 * math.pi - .55, 9 if k.lod == 2 else 22); P = np.stack([np.cos(t) * NEST, np.sin(t) * NEST, np.full(len(t), .18)], 1) + WELL
        sweep(k, P, .95, 4 if k.lod == 2 else 6, 3, 'stone', rough=.06, ref=(0, 0, 1.), squash=.85, rnd=.5)
    if not k.solid:
        for i in range(n):
            a = FRONT + .55 + (i + g.uniform(-.4, .4)) / n * (2 * math.pi - 1.1); L = g.uniform(.45, .95); r0 = NEST + g.uniform(-.72, .72); z = g.uniform(.02, 1.25) * (1 - abs(r0 - NEST) / .95); t = np.linspace(-L, L, (6, 4)[min(k.lod, 1)])
            bow = g.uniform(.05, .35); rise = g.uniform(-.28, .28); th = a + t * .62
            P = np.stack([np.cos(th) * (r0 - bow * t * t), np.sin(th) * (r0 - bow * t * t), z + rise * t + .10 * np.sin(t * 3 + i)], 1) + WELL
            sweep(k, P, np.interp(np.abs(t), [0, L], [g.uniform(.13, .24) * (1.6 if k.lod else 1), .04]), (6, 4)[min(k.lod, 1)], i, 'stone', rough=.12, ref=(0, 0, 1.), rnd=g.uniform(.3, .8))
        for i in range((26, 10, 0)[k.lod]):
            a = FRONT + .6 + (i + g.uniform(-.3, .3)) / 26 * (2 * math.pi - 1.2) * (1 if k.lod == 0 else 2.6); o = np.array([math.cos(a), math.sin(a), 0]); gg = np.random.default_rng(seed * 300 + i)
            shard(k, WELL + o * (NEST + .35) + [0, 0, .3], o * .75 + [0, 0, 1.], g.uniform(.08, .17), g.uniform(.8, 1.9), gg)
    for i, (x, y, s, tilt) in enumerate(((-1.5, 2.2, 1., .16), (.2, 2.75, 1.18, -.05), (1.75, 2.0, .92, -.2))):
        stone(k, WELL + [x, y, .62 * s], (.52 * s, .52 * s, .80 * s), 60 + i + seed, 'crystal', res=((20, 12), (12, 7), (6, 4)), planes=26, rough=.01, roll=tilt, smooth=False, free=.80, rnd=.3 + .2 * i)


def litter(k, seed, keep):
    """stones and small crystals on the ground, none where he lands"""
    g = np.random.default_rng(seed + 90)
    for i in range((26, 14, 5)[k.lod]):
        a = g.uniform(0, 2 * math.pi); r = g.uniform(8.5, 15.2); s = g.uniform(.25, .95); kind = g.random(); sd = int(g.integers(1, 9999)); yaw = g.uniform(0, 6)
        if abs((a - FRONT + math.pi) % (2 * math.pi) - math.pi) < .55 or keep(a, r): continue
        x, y = math.cos(a) * r, math.sin(a) * r; z = float(ground(np.array([x]), np.array([y]), seed)[0])
        if kind < .55: stone(k, (x, y, z + s * .12), (s, s * .8, s * .55), sd, 'rock', res=((14, 6), (9, 4), (6, 2)), planes=12, yaw=yaw, smooth=False)
        elif not k.solid: shard(k, (x, y, z - .1), (g.uniform(-.3, .3), g.uniform(-.3, .3), 1.), s * .28, s * 2.1, np.random.default_rng(sd))


def horn(k, foot, way, r, seed, free=(.75, 1.), sides=(7, 5, 4)):
    """a great crystal that bends: points of its way from the ground up"""
    n = (12, 7, 4)[k.lod]; t = np.linspace(0, 1, n); q = np.linspace(0, 1, len(way)); W = np.array(way, float)
    c = np.polyfit(q, W, min(3, len(way) - 1)); P = np.stack([np.polyval(c[:, i], t) for i in range(3)], 1) + np.array(foot, float)
    sweep(k, P, r * (1 - t) ** .62 + .03, sides[k.lod], seed, 'crystal', rough=.03, ref=(.31, .95, .02), smooth=False, caps=(False, False), free=free, rnd=.2 + .6 * ((seed * .37) % 1))


def foot_rocks(k, p, seed, s=1.7):
    for i in range(3 if k.lod < 2 else 1):
        g = np.random.default_rng(seed * 11 + i); stone(k, np.array(p) + [g.uniform(-1.2, 1.2), g.uniform(-1.2, 1.2), .1], np.array([s, s * .8, s * .7]) * g.uniform(.6, 1.), seed * 5 + i, 'rock', res=((20, 9), (12, 5), (7, 3)), planes=16, yaw=g.uniform(0, 6), smooth=False)


def wings(k):
    """two folded wings of crystal ribs, left and right of the nest"""
    s = 3
    for side in (-1, 1):
        foot = np.array([side * 11.5, 4.5, 0.]); foot[2] = ground(foot[:1], foot[1:2], s)[0] - .5
        for i in range(6):
            u = i / 5.; top = np.array([side * (1.2 + 7.6 * u), 1. + 5.5 * u, 16.8 - 9.6 * u ** 1.5]); mid = np.array([side * (-1.6 + 5.5 * u), 1.2 + 2. * u, 8.6 - 3.2 * u])
            horn(k, foot + [side * (i - 2.5) * .45, i * .55 - 1.2, 0], [(0, 0, 0), mid, top], 1.05 - .10 * i, i + (10 if side > 0 else 30))
        foot_rocks(k, foot, 5 if side > 0 else 6, 2.4)


def claws(k):
    """five claws that rise out of the rim and close over the nest"""
    s = 11
    for i in range(5):
        a = FRONT + math.pi + (i - 2) * 1.02; r = 14.; f = np.array([math.cos(a) * r, math.sin(a) * r, 0.]); f[2] = ground(f[:1], f[1:2], s)[0] - .6; o = f / r * [1, 1, 0]; h = (11.5, 14.5, 17., 14.5, 11.5)[i]
        horn(k, f, [(0, 0, 0), o * 2.6 + [0, 0, h * .45], o * .6 + [0, 0, h * .85], -o * 5.2 + [0, 0, h]], 1.55, 50 + i)
        horn(k, f + [o[1] * 1.7, -o[0] * 1.7, 0], [(0, 0, 0), o * 1.5 + [0, 0, h * .22], o * 1.2 + [0, 0, h * .42]], .75, 70 + i); foot_rocks(k, f, 20 + i, 2.1)


def crown(k):
    """a broken crown of tall straight crystals"""
    s = 23; g = np.random.default_rng(s)
    for i in range(15):
        a = FRONT + .75 + i / 14. * (2 * math.pi - 1.5); r = 13.6 + g.uniform(-1.2, 1.2); f = np.array([math.cos(a) * r, math.sin(a) * r, 0.]); f[2] = ground(f[:1], f[1:2], s)[0] - .5; o = f / r * [1, 1, 0]
        h = (6.5 + 9.5 * math.sin(i / 14. * math.pi)) * g.uniform(.62, 1.12); gg = np.random.default_rng(s * 50 + i)
        shard(k, f, o * g.uniform(.12, .42) + [0, 0, 1.], .62 + h * .055, h, gg, 6)
        if i % 3 == 1: foot_rocks(k, f, 40 + i, 1.9)


KINDS = {'wings': (3, wings, lambda a, r: r > 10 and abs(math.sin(a)) < .75), 'claws': (11, claws, lambda a, r: r > 12.4), 'crown': (23, crown, lambda a, r: r > 12.2)}


def part(kind, solid):
    seed, top, keep = KINDS[kind]
    def fn(k):
        k.solid = solid
        if solid: k.lod = 1
        island(k, seed); nest(k, seed); litter(k, seed, keep)
        if solid: k.lod = 2
        else: under(k, seed)
        top(k)
    return fn


def heart(k):
    """the crystal that floats over the nest: one great cut stone and a ring of splinters that point at it"""
    k.solid = False; g = np.random.default_rng(5); shard(k, (0, 0, -.15), (0, 0, 1.), .36, 1.15, g); shard(k, (0, 0, .15), (0, 0, -1.), .36, .95, g)
    for i in range((9, 5, 0)[k.lod]): a = i * 2 * math.pi / (9, 5, 1)[k.lod]; o = np.array([math.cos(a), math.sin(a), 0]); shard(k, o * .95 + [0, 0, .12 * math.sin(i * 2.1)], -o + [0, 0, .5], .07, .5, g, 5)


def picture(res, path, eye, at, fov=42., family=(.30, .75, 1.)):
    """a look at one level with the light of a clear day, on the processor"""
    import bpy
    from mathutils import Vector
    bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene; sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = 20; sc.cycles.use_denoising = True; sc.render.resolution_x, sc.render.resolution_y = 960, 600
    V, T, N, C, sl, names, uv = res; me = bpy.data.meshes.new('m'); me.from_pydata(V.tolist(), [], T.tolist()); me.update()
    for i, n in enumerate(names):
        m = bpy.data.materials.new(n); m.use_nodes = True; b = m.node_tree.nodes['Principled BSDF']; col = {'rock': (.20, .21, .17), 'stone': (.48, .42, .34), 'crystal': family}[n]
        b.inputs['Base Color'].default_value = (*col, 1); b.inputs['Roughness'].default_value = .15 if n == 'crystal' else .85
        if n == 'crystal': b.inputs['Emission Color'].default_value = (*family, 1); b.inputs['Emission Strength'].default_value = .35; b.inputs['Transmission Weight'].default_value = .4
        me.materials.append(m)
    me.polygons.foreach_set('material_index', sl.astype(np.int32)); me.normals_split_custom_set(N.reshape(-1, 3).tolist()); sc.collection.objects.link(bpy.data.objects.new('o', me))
    w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs['Color'].default_value = (.35, .52, .80, 1); w.node_tree.nodes['Background'].inputs['Strength'].default_value = .8
    sun = bpy.data.objects.new('s', bpy.data.lights.new('s', 'SUN')); sun.data.energy = 4.; sun.data.angle = .02; sun.rotation_euler = (math.radians(48), 0, math.radians(35)); sc.collection.objects.link(sun)
    cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.angle = math.radians(fov); cam.data.clip_end = 900; cam.location = eye; cam.rotation_euler = (Vector(at) - Vector(eye)).to_track_quat('-Z', 'Y').to_euler()
    sc.render.image_settings.file_format = 'JPEG'; sc.render.filepath = path; bpy.ops.render.render(write_still=True); print('PICTURE', path, flush=True)


if __name__ == '__main__':
    a = sys.argv[sys.argv.index('--') + 1:]; folder, pv = a[0], a[1]; want = a[2:] or list(KINDS)
    hue = {'wings': (.35, .75, 1.), 'claws': (1., .38, .12), 'crown': (.62, .32, 1.)}
    for n in want:
        res = make('aerie_' + n, part(n, False), folder, seed=KINDS[n][0], ao=3., samples=12); make('aerie_' + n + '_solid', part(n, True), folder, seed=KINDS[n][0], lods=1, ao=1., samples=2)
        if pv != '-':
            os.makedirs(pv, exist_ok=True); picture(res[0], os.path.join(pv, n + '_far.jpg'), (-34, -62, -8), (0, 0, -5), 42, hue[n]); picture(res[0], os.path.join(pv, n + '_near.jpg'), (5, -19, 5.2), (0, 2, 2.6), 62, hue[n])
    make('aerie_heart', heart, folder, seed=5, ao=.6, samples=8)
    print('DONE', flush=True)
