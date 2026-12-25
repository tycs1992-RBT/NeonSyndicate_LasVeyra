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
LEVELS = (15000, 3800, 850)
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


def ground(kind, n, seed):
    """where the land rises, and where the plain begins"""
    rng = np.random.default_rng(seed); g = np.linspace(-1, 1, n); X, Y = np.meshgrid(g, g, indexing='ij')
    r = np.sqrt(X ** 2 + Y ** 2) * (1 + .13 * field(1.1, seed + 5, 2, n)); edge = np.clip((.96 - r) / .96, 0, 1); base = edge <= .004
    if kind == 'alp':
        # one long crest and arms that leave it: the ground rises most along them
        ph = rng.uniform(0, 6.28); yaw = rng.uniform(-.6, .6); c, s = math.cos(yaw), math.sin(yaw); a, b = X * c - Y * s, X * s + Y * c
        U = np.exp(-((b - .18 * np.sin(2.4 * a + ph)) / .34) ** 2)
        for q in range(4):
            t = yaw + rng.uniform(.7, 2.4) + math.pi * (q % 2); px = rng.uniform(-.55, .55); py = -.1; d = np.abs((X - px) * math.sin(t) - (Y - py) * math.cos(t)); al = (X - px) * math.cos(t) + (Y - py) * math.sin(t)
            U += .6 * np.exp(-(d / .16) ** 2) * (al > 0) * np.exp(-(al / .7) ** 2)
        U = (.16 + U) * edge ** .7 * (1 + .55 * field(1.5, seed + 9, 3, n))
    else:
        U = np.clip(edge * 3.2, 0, 1) ** .8 * (1 + .30 * field(1.4, seed + 9, 3, n))
    return np.maximum(U, 0), base, edge


def carve(kind, seed):
    alp = kind == 'alp'; n = 80; U, base, edge = ground(kind, n, seed)
    z = np.where(base, 0, HIGH * .10 * (field(4., seed + 2, 4, n) + 1)); hard = np.exp(.8 * field(2.4, seed + 21, 3, n))
    z = wear_down(z, U, (.26 if alp else .16) * hard, .5, 1, 1.7 if alp else 2.2, 80, base, .05)
    z = finer(z, N); U, base, edge = ground(kind, N, seed); z = np.where(base, 0, z + z.max() * .045 * field(9., seed + 33, 4) * np.clip(z / z.max() * 5, 0, 1)); hard = np.exp(.7 * field(4.1, seed + 41, 3))
    z = wear_down(z, U, (.12 if alp else .08) * hard, .5, 2, 1.9 if alp else 2.6, 12, base, .04)
    cell = 2. / (N - 1); z = np.maximum(z, 0) / z.max()
    if not alp:
        # hard beds: the height is laid in steps, scree below and a wall above; every bed wavers, and the top is nearly flat
        top = .66 + .09 * field(1.2, seed + 3, 2); z = np.where(z > top, top + (z - top) * .22, z); z /= z.max(); rng = np.random.default_rng(seed + 1)
        beds = np.cumsum(np.concatenate([[0], rng.uniform(.10, .42, 9)])); q = z + .035 * field(1.3, seed + 13, 2) * (z > .02); o = np.zeros_like(z); torn = field(5.5, seed + 51, 3)
        for i in range(9):
            h = beds[i + 1] - beds[i]; t = np.clip((q - beds[i]) / h, 0, 1); wall = np.clip(rng.uniform(.40, .80) + .30 * torn, .1, .9); w = np.clip(rng.uniform(.12, .22) + .10 * torn, .07, .4)
            o += h * np.where(t < 1 - w, (1 - wall) * t / (1 - w), 1 - wall + wall * (t - 1 + w) / w)
        z = np.where(base, 0, np.maximum(o, 0)); z = slide(z, 4.2 * cell / HIGH, 2)
    z = np.maximum(z, 0) * np.clip(edge * 9, 0, 1); z = z / z.max()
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
    if pics != '-': picture(name, res, pics)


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
    from mathutils import Vector
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.clip_end = 5000; cam.data.lens = 30; sc.render.resolution_x = 1100; sc.render.resolution_y = 480
    for tag, at, look in (('plain', (200, -720, 12), (260, 0, 70)), ('high', (120, -640, 420), (260, 0, 30))):
        cam.location = at; cam.rotation_euler = (Vector(look) - Vector(at)).to_track_quat('-Z', 'Y').to_euler(); sc.render.filepath = os.path.join(folder, name + '_' + tag + '.png'); bpy.ops.render.render(write_still=True)


PARTS = {'mount_alp_1': ('alp', 11), 'mount_alp_2': ('alp', 23), 'mount_alp_3': ('alp', 37), 'mount_mesa_1': ('mesa', 5), 'mount_mesa_2': ('mesa', 19)}

if __name__ == '__main__':
    a = sys.argv[sys.argv.index('--') + 1:]
    for n in (a[2:] or sorted(PARTS)): build(n, PARTS[n][0], PARTS[n][1], a[0], a[1])
