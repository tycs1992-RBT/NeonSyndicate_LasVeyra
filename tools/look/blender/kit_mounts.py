"""Mountains for the rim of the world: whole massifs worn by water, in place of one boulder blown up to 300 m.

Writes mount_*.bytes (LKM1, see kitlib.write). A height field is lifted slowly while rivers cut into it (every cell passes
its water to its lowest neighbour, and the more water the deeper the cut), then loose slopes slide to their angle of rest.
Two kinds: "alp" (sharp ridges with side ribs and deep valleys) and "mesa" (flat hard beds over soft ones, cut by
canyons, with steps of cliff and scree). One unit is the half width and half depth of the mountain, z = 1 its height, so
the game stretches a copy to the size of the ridge it stands for. Colours: red shade of the open sky, green sharp edges
(pale), blue one number for the whole part, alpha 1.

Run: blender -b --factory-startup -t 2 -P kit_mounts.py -- <folder for .bytes> <picture folder or -> [names]
"""
import sys, os, math, time
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np
import bpy
from kitlib import write, fbm, show

N = 176            # cells along one side of the field that is worn
LEVELS = (15000, 4200, 1300)
HIGH = .80         # a mountain is about this high for a half width of 1: for its slopes and its light


def field(f, seed, o=4, n=N):
    """smooth noise over the field, -1 to 1"""
    g = np.linspace(-1, 1, n); X, Y = np.meshgrid(g, g, indexing='ij')
    return fbm(np.stack([X.ravel(), Y.ravel(), np.full(n * n, seed * 3.7 + .31)], 1), f, o, seed).reshape(n, n)


def step(z, F0, m, start, base):
    """one step of rivers: every cell gives its water to its lowest neighbour; the cut is solved from the mouth upwards"""
    n = len(z); best = np.zeros((n, n)); idx = np.arange(n * n).reshape(n, n); rec = idx.copy(); dist = np.ones((n, n))
    for dx in (-1, 0, 1):
        for dy in (-1, 0, 1):
            if dx == 0 and dy == 0: continue
            L = math.hypot(dx, dy); zz = np.roll(z, (-dx, -dy), (0, 1)); ii = np.roll(idx, (-dx, -dy), (0, 1)); s = (z - zz) / L
            w = s > best; best = np.where(w, s, best); rec = np.where(w, ii, rec); dist = np.where(w, L, dist)
    R = rec.ravel().tolist(); order = np.argsort(z, axis=None, kind='stable').tolist(); A = [1.] * (n * n)
    for i in reversed(order):
        r = R[i]
        if r != i: A[r] += A[i]
    A = np.asarray(A).reshape(n, n); F = (F0 * np.maximum(A - start, 0) ** m / dist).ravel().tolist(); Z = z.ravel().tolist(); B = base.ravel().tolist()
    for i in order:
        if B[i]: continue
        r = R[i]
        if r != i: Z[i] = (Z[i] + F[i] * Z[r]) / (1. + F[i])
    return np.asarray(Z).reshape(n, n)


def slide(z, most, n=6):
    """loose stone moves down until no slope is steeper than its angle of rest"""
    for _ in range(n):
        d = np.zeros_like(z)
        for dx, dy in ((1, 0), (0, 1), (1, 1), (1, -1)):
            L = math.hypot(dx, dy); e = z - np.roll(z, (-dx, -dy), (0, 1)); mv = np.sign(e) * np.maximum(0, np.abs(e) - most * L) * .2
            d -= mv; d += np.roll(mv, (dx, dy), (0, 1))
        z = z + d
    return z


def wear_down(z, U, F0, m, start, rest, steps, base, soft):
    """lifts and cuts in turn. rest is the steepest slope of the finished mountain, so it is measured against its present height"""
    cell = 2. / (len(z) - 1); lift = HIGH * .035 / U.max()
    for n in range(steps):
        z = np.where(base, 0, z + U * lift); z = step(z, F0, m, start, base); z = np.where(base, 0, z + soft * (blur(z, 1) - z))
        z = np.where(base, 0, slide(z, rest * cell * max(z.max(), .05) / HIGH, 3))
    return z


def finer(z, n):
    """the same field with more cells"""
    k = len(z); q = np.linspace(0, k - 1.0001, n); i = q.astype(int); t = q - i; t = t * t * (3 - 2 * t) * .35 + t * .65
    a = z[i] * (1 - t)[:, None] + z[i + 1] * t[:, None]; return a[:, i] * (1 - t)[None] + a[:, i + 1] * t[None]


def ground(n, seed):
    """where the land rises, and where the plain begins"""
    rng = np.random.default_rng(seed); g = np.linspace(-1, 1, n); X, Y = np.meshgrid(g, g, indexing='ij')
    r = np.sqrt(X ** 2 + Y ** 2) * (1 + .13 * field(1.1, seed + 5, 2, n)); edge = np.clip(np.minimum((.96 - r) / .96, (.972 - np.hypot(X, Y)) * 2), 0, 1); base = edge <= .004
    # one long crest and arms that leave it: the ground rises most along them
    ph = rng.uniform(0, 6.28); yaw = rng.uniform(-.6, .6); c, s = math.cos(yaw), math.sin(yaw); a, b = X * c - Y * s, X * s + Y * c
    U = np.exp(-((b - .18 * np.sin(2.4 * a + ph)) / .34) ** 2)
    for q in range(4):
        t = yaw + rng.uniform(.7, 2.4) + math.pi * (q % 2); px = rng.uniform(-.55, .55); py = -.1; d = np.abs((X - px) * math.sin(t) - (Y - py) * math.cos(t)); al = (X - px) * math.cos(t) + (Y - py) * math.sin(t)
        U += .6 * np.exp(-(d / .16) ** 2) * (al > 0) * np.exp(-(al / .7) ** 2)
    U = (.16 + U) * edge ** .7 * (1 + .55 * field(1.5, seed + 9, 3, n))
    return np.maximum(U, 0), base, edge


def runs(z, seed, length, grain=1.):
    """noise drawn out along the fall of the land: rills and ribs that run downhill, about -1 to 1"""
    rng = np.random.default_rng(seed); w = blur(rng.uniform(-1, 1, z.shape), int(grain)); gx, gy = np.gradient(blur(z, 3)); L = np.maximum(np.hypot(gx, gy), 1e-6); gx, gy = gx / L, gy / L
    g = np.arange(N) * 1.; X, Y = np.meshgrid(g, g, indexing='ij'); o = w.copy(); k = 1
    for way in (1, -1):
        x, y = X.copy(), Y.copy()
        for q in range(length):
            i = np.clip(np.round(x).astype(int), 0, N - 1); j = np.clip(np.round(y).astype(int), 0, N - 1); x += way * gx[i, j]; y += way * gy[i, j]
            i = np.clip(np.round(x).astype(int), 0, N - 1); j = np.clip(np.round(y).astype(int), 0, N - 1); o += w[i, j]; k += 1
    o /= k; o -= blur(o, 40); return np.clip(o / (2.2 * o.std()), -1, 1)


def alp(seed):
    """a mountain of ridges: lifted, cut by rivers in two sizes, scree at its foot, rills on every face"""
    n = 80; U, base, edge = ground(n, seed)
    z = np.where(base, 0, HIGH * .10 * (field(4., seed + 2, 4, n) + 1)); hard = np.exp(.8 * field(2.4, seed + 21, 3, n))
    z = wear_down(z, U, .20 * hard, .5, 2, 1.6, 80, base, .05)
    z = finer(z, N); U, base, edge = ground(N, seed); z = np.where(base, 0, z + z.max() * .03 * field(8., seed + 33, 4) * np.clip(z / z.max() * 4, 0, 1)); hard = np.exp(.7 * field(4.1, seed + 41, 3))
    z = wear_down(z, U, .09 * hard, .5, 4, 1.8, 10, base, .05); z = np.maximum(z, 0) / z.max(); cell = 2. / (N - 1)
    # rills and ribs on every face, broad ones first; the crest itself keeps its line
    for k, (size, length, grain) in enumerate(((.050, 34, 9), (.028, 24, 4), (.012, 14, 2))):
        steep = blur(np.clip((np.hypot(*np.gradient(blur(z, 2) * HIGH, cell)) - .45) / 1.0, 0, 1), 3); z = z + steep * size * runs(z, seed + 61 + k, length, grain)
    z = np.maximum(slide(z, 2.6 * cell / HIGH, 2), 0)
    # the foot runs out into the plain
    low = np.clip(z / .16, 0, 1); z = np.where(z < .16, .16 * (low * low * (2 - low) * .75 + low * .25), z)
    return z, base, edge


def mesa(seed):
    """a table of hard beds: capes and bays in its outline, walls above and scree below, a smaller table on top"""
    rng = np.random.default_rng(seed); g = np.linspace(-1, 1, N); X, Y = np.meshgrid(g, g, indexing='ij')
    wx = X + .16 * field(1.6, seed + 71, 3); wy = Y + .16 * field(1.6, seed + 72, 3); r = np.hypot(wx, wy); an = np.arctan2(wy, wx)
    bay = 1 - np.abs(field(2.1, seed + 73, 3)); bay = np.clip((bay - .72) / .28, 0, 1) ** 1.5
    out = .93 - r * (1.02 + .10 * field(.9, seed + 74, 2)) - .34 * bay * np.clip(r * 1.5 - .15, 0, 1) - .035 * field(5., seed + 75, 3)
    edge = np.clip(np.minimum(out, .972 - np.hypot(X, Y)), 0, 1); base = edge <= .002; torn = field(4.5, seed + 76, 3)
    # the section through the table: scree, wall, bench, scree, wall, top
    a, b = rng.uniform(.11, .15), rng.uniform(.20, .25); h1, h2 = rng.uniform(.40, .52), rng.uniform(.70, .80)
    k1 = a + .02 * torn; k2 = k1 + .014; k3 = b + .035 * field(2.6, seed + 77, 2) + .07; k4 = k3 + .013
    z = np.interp(edge / k1, (0, .35, 1), (0, .05, h1 * .42)); z = np.where(edge > k1, h1 * .42 + (h1 * .58) * np.clip((edge - k1) / .014, 0, 1), z)
    q = np.clip((edge - k2) / np.maximum(k3 - k2, .02), 0, 1); z = np.where(edge > k2, h1 + (h2 - h1) * .55 * q ** 1.5, z)
    z = np.where(edge > k3, h1 + (h2 - h1) * .55 + (h2 - h1) * .45 * np.clip((edge - k3) / .013, 0, 1), z); z = np.where(edge > k4, h2 + .03 * np.clip((edge - k4) / .2, 0, 1) + .015 * field(3., seed + 78, 3), z)
    k5 = k4 + rng.uniform(.09, .14) + .05 * field(1.7, seed + 79, 2); q = np.clip((edge - k5) / .06, 0, 1); z = z + (1 - h2) * (.45 * q ** 1.4 + .55 * np.clip((edge - k5 - .06) / .013, 0, 1))
    z = np.where(base, 0, z); s = np.hypot(*np.gradient(z * HIGH, 2. / (N - 1))); wall = blur(np.clip((s - 1.4) / 1.5, 0, 1), 1); scree = blur(np.clip((s - .15) / .5, 0, 1) * (1 - np.clip((s - 1.2) / .6, 0, 1)), 1)
    z = z + wall * .030 * runs(z, seed + 81, 5, 2) + scree * (.014 * runs(z, seed + 82, 18, 3))
    return np.where(base, 0, np.maximum(blur(z, 1) * .20 + z * .80, 0)), base, edge


def carve(kind, seed):
    z, base, edge = (alp if kind == 'alp' else mesa)(seed); z = np.maximum(z, 0) * np.clip(edge * 30, 0, 1); z = z / z.max()
    return np.where(base, -.07, z), None


def sky(z, dirs=16, reach=44):
    """how much of the open sky every cell sees"""
    cell = 2. / (N - 1) ; o = np.zeros((N, N)); g = np.arange(N); X, Y = np.meshgrid(g, g, indexing='ij')
    for d in range(dirs):
        a = d * 2 * math.pi / dirs; h = np.zeros((N, N))
        for s in (1, 2, 3, 5, 8, 12, 18, 27, reach):
            i = np.clip(np.round(X + math.cos(a) * s).astype(int), 0, N - 1); j = np.clip(np.round(Y + math.sin(a) * s).astype(int), 0, N - 1)
            h = np.maximum(h, (z[i, j] - z) * HIGH / (s * cell))
        o += 1 - np.sin(np.arctan(h))
    return o / dirs


def blur(a, n):
    for _ in range(n): a = (a + np.roll(a, 1, 0) + np.roll(a, -1, 0) + np.roll(a, 1, 1) + np.roll(a, -1, 1)) / 5
    return a


def bil(a, x, y):
    u = np.clip((x + 1) / 2 * (N - 1), 0, N - 1.001); v = np.clip((y + 1) / 2 * (N - 1), 0, N - 1.001); i, j = u.astype(int), v.astype(int); s, t = u - i, v - j
    if a.ndim == 3: s, t = s[:, None], t[:, None]
    return a[i, j] * (1 - s) * (1 - t) + a[i + 1, j] * s * (1 - t) + a[i, j + 1] * (1 - s) * t + a[i + 1, j + 1] * s * t


def build(name, kind, seed, folder, pics):
    t0 = time.time(); z, A = carve(kind, seed); t1 = time.time(); g = np.linspace(-1, 1, N); X, Y = np.meshgrid(g, g, indexing='ij'); cell = 2. / (N - 1)
    ao = blur(np.clip(sky(z), 0, 1), 1); ao = np.clip((ao - .30) / .62, 0, 1)
    wear = np.clip(.5 + (z - blur(z, 6)) * HIGH / cell * .55 + (z - blur(z, 24)) * HIGH / cell * .10, 0, 1)
    V = np.stack([X.ravel(), Y.ravel(), z.ravel()], 1); i, j = np.meshgrid(np.arange(N - 1), np.arange(N - 1), indexing='ij'); a = (i * N + j).ravel()
    F = np.stack([a, a + N, a + N + 1, a + 1], 1); low = z.ravel() < -.05; F = F[~low[F].all(1)]
    used = np.unique(F); mp = np.full(N * N, -1); mp[used] = np.arange(len(used)); V, F = V[used], mp[F]; res = []
    for lod, want in enumerate(LEVELS):
        me = bpy.data.meshes.new(name); me.from_pydata(V.tolist(), [], F.tolist()); me.update(); ob = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(ob)
        d = ob.modifiers.new('d', 'DECIMATE'); d.ratio = min(1., want / (2. * len(F))); d.use_collapse_triangulate = True
        ev = ob.evaluated_get(bpy.context.evaluated_depsgraph_get()); m2 = ev.to_mesh(); m2.calc_loop_triangles()
        P = np.empty(len(m2.vertices) * 3); m2.vertices.foreach_get('co', P); P = P.reshape(-1, 3); T = np.empty(len(m2.loop_triangles) * 3, int); m2.loop_triangles.foreach_get('vertices', T); T = T.reshape(-1, 3)
        e = np.cross(P[T[:, 1]] - P[T[:, 0]], P[T[:, 2]] - P[T[:, 0]]); T = np.where((e[:, 2] < 0)[:, None], T[:, ::-1], T)
        zs = blur(z, (0, 2, 5)[lod]); gx, gy = np.gradient(zs * 1., cell); Nf = np.stack([-gx, -gy, np.ones_like(z)], 2)
        n = bil(Nf, P[:, 0], P[:, 1]); n /= np.linalg.norm(n, axis=1, keepdims=True); sh = bil(blur(ao, (0, 1, 3)[lod]), P[:, 0], P[:, 1]); wr = bil(wear if lod == 0 else .5 + (blur(wear, 2) - .5) * .8, P[:, 0], P[:, 1])
        C = np.ones((len(P), 4)); C[:, 0] = sh; C[:, 1] = wr; C[:, 2] = .37
        res.append((P, T, n[T], C[T], np.zeros(len(T), int), ['rock'], P[:, :2])); bpy.data.objects.remove(ob)
    p = os.path.join(folder, name + '.bytes'); write(p, res)
    print('MOUNT', name, kind, 'worn %.1fs' % (t1 - t0), 'tris', [len(q[1]) for q in res], 'kb', os.path.getsize(p) // 1024, 'steep %.2f' % np.percentile(np.hypot(*np.gradient(z * HIGH, cell))[z > .02], 90), flush=True)
    if pics != '-': picture(name, res, pics); walker(name, res, pics)


def picture(name, res, folder):
    """the first level as the game stretches it, from the plain and from above, and the far level beside it"""
    sc = bpy.context.scene
    for o in list(sc.objects): bpy.data.objects.remove(o)
    sc.render.engine = 'BLENDER_WORKBENCH'; sh = sc.display.shading; sh.light = 'STUDIO'; sh.color_type = 'VERTEX'; sh.show_cavity = False; sh.show_shadows = True
    if sc.world is None: sc.world = bpy.data.worlds.new('w')
    sc.world.color = (.45, .52, .60); S = np.array([240., 210., 175.])
    for q, (P, T, nn, C, sl, names, uv) in enumerate((res[0], res[2])):
        me = bpy.data.meshes.new(name); me.from_pydata((P * S + [q * 560, 0, 0]).tolist(), [], T.tolist()); me.update(); a = me.color_attributes.new('Col', 'FLOAT_COLOR', 'CORNER')
        c = C.reshape(-1, 4); k = np.ones((len(c), 4)); k[:, :3] = np.array([.52, .44, .36]) * (.35 + .65 * c[:, :1]) * (.6 + .8 * c[:, 1:2]); a.data.foreach_set('color', k.astype(np.float32).ravel())
        n2 = nn.reshape(-1, 3) / S; n2 /= np.linalg.norm(n2, axis=1, keepdims=True); me.normals_split_custom_set(n2.tolist()); o = bpy.data.objects.new(name, me); sc.collection.objects.link(o)
    me = bpy.data.meshes.new('plain'); me.from_pydata([(-2500, -2500, 0), (2500, -2500, 0), (2500, 2500, 0), (-2500, 2500, 0)], [], [(0, 1, 2, 3)]); a = me.color_attributes.new('Col', 'FLOAT_COLOR', 'CORNER'); a.data.foreach_set('color', [.42, .33, .24, 1] * 4); sc.collection.objects.link(bpy.data.objects.new('plain', me))
    from mathutils import Vector
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.clip_end = 5000; cam.data.lens = 26; sc.render.resolution_x = 1100; sc.render.resolution_y = 480
    for tag, at, look in (('plain', (200, -720, 12), (260, 0, 70)), ('high', (120, -640, 420), (260, 0, 30))):
        cam.location = at; cam.rotation_euler = (Vector(look) - Vector(at)).to_track_quat('-Z', 'Y').to_euler(); sc.render.filepath = os.path.join(folder, name + '_' + tag + '.png'); bpy.ops.render.render(write_still=True)


def walker(name, res, folder):
    """the near level alone, as large as a player sees it from the plain"""
    sc = bpy.context.scene
    from mathutils import Vector
    cam = sc.camera; cam.data.angle = math.radians(74); sc.render.resolution_x = 1600; sc.render.resolution_y = 700
    for o in list(sc.objects):
        if o.name.startswith(name) and o.location.x > 0: bpy.data.objects.remove(o)
    cam.location = (-60, -430, 2); cam.rotation_euler = (Vector((0, 0, 95)) - Vector(cam.location)).to_track_quat('-Z', 'Y').to_euler(); sc.render.filepath = os.path.join(folder, name + '_walk.png'); bpy.ops.render.render(write_still=True)


PARTS = {'mount_alp_1': ('alp', 11), 'mount_alp_2': ('alp', 23), 'mount_alp_3': ('alp', 37), 'mount_alp_4': ('alp', 58), 'mount_mesa_1': ('mesa', 5), 'mount_mesa_2': ('mesa', 19), 'mount_mesa_3': ('mesa', 31)}

if __name__ == '__main__':
    a = sys.argv[sys.argv.index('--') + 1:]
    for n in (a[2:] or sorted(PARTS)): build(n, PARTS[n][0], PARTS[n][1], a[0], a[1])
