"""Look Revamp tailor: cuts, drapes and saves clothes for the game's own bodies.

blender --background --python wardrobe.py -- <file.body> <out folder> <preview folder> <key> <outfit> [<outfit> ...]

A .body file is one live character as the running game holds it (positions, normals, skin weights, bones). Every garment
starts as the body's own surface pushed outwards, is cut by planes like cloth, hangs through a short cloth simulation over
the layers below it, and takes its skin weights from the skin under it. So it fits, moves and dies with the old skeleton.

The result, <key>_<outfit>.bytes (LKW3): the middle of the skull, bone names, slot names (at most ten kinds of cloth), one mesh per level of detail
(position, normal, colour, four weights) and for every body mesh the triangles that still show (or the whole visible skin for
bodies whose skin the game cuts itself). Colour: r shade, g edge wear,
b slot number and a number per piece (slot * 25 + number * 24), a distance to the hem (1 = 5 cm and more).
All shapes here are original work made by this script; no outside model is used.
"""
import bpy, bmesh, math, os, struct, sys, time
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from mathutils.kdtree import KDTree

ARGS = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
rng = np.random.default_rng(7)

# ---------------------------------------------------------------- reading a body

sys.path.append(os.path.dirname(os.path.abspath(__file__)))
import undercloth


def rstr(f):
    n = s = 0
    while True:
        b = f.read(1)[0]; n |= (b & 127) << s; s += 7
        if b < 128: break
    return f.read(n).decode()


def read(path):
    f = open(path, 'rb'); I = lambda: struct.unpack('<i', f.read(4))[0]; out = []
    arr = lambda n, w: np.frombuffer(f.read(n * w * 4), '<f4').reshape(n, w).astype(np.float64)
    for _ in range(I()):
        n = I()
        if n == 0: continue
        p = dict(name=rstr(f), mat=rstr(f), V=arr(n, 3), N=arr(n, 3), UV=arr(n, 2))
        raw = np.frombuffer(f.read(n * 32), dtype=[('i', '<i4', 4), ('w', '<f4', 4)]); T = []
        for s in range(I()): k = I(); T.append(np.frombuffer(f.read(k * 4), '<i4').reshape(-1, 3))
        nb = I(); p['bones'] = []; B = []
        for b in range(nb): p['bones'].append(rstr(f)); rstr(f); B.append(np.frombuffer(f.read(64), '<f4').reshape(4, 4).T.astype(np.float64))
        W = np.zeros((n, nb)); np.add.at(W, (np.arange(n)[:, None], raw['i']), raw['w']); W /= np.maximum(W.sum(1, keepdims=True), 1e-6)
        p.update(W=W, T=T, B=B); out.append(p)
    return out

# ---------------------------------------------------------------- mesh helpers


def tris(F):
    F = np.asarray(F)
    return F if F.shape[1] == 3 else np.concatenate([F[:, [0, 1, 2]], F[:, [0, 2, 3]]])


def edges(F):
    F = np.asarray(F); k = F.shape[1]
    E = np.concatenate([F[:, [i, (i + 1) % k]] for i in range(k)]); E.sort(1); return np.unique(E, axis=0)


def smooth(V, E, it, lam=.5, hold=None):
    V = np.array(V, float); n = len(V); d = np.maximum(np.bincount(E.ravel(), minlength=n), 1)[:, None]
    for _ in range(it):
        S = np.stack([np.bincount(E[:, 0], V[E[:, 1], c], n) + np.bincount(E[:, 1], V[E[:, 0], c], n) for c in range(V.shape[1])], 1) / d
        V += (S - V) * (lam if hold is None else lam * (1 - hold[:, None]))
    return V


def unit(a): return a / np.maximum(np.linalg.norm(a, axis=-1, keepdims=True), 1e-9)


def normals(V, F):
    T = tris(F); c = np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]]); N = np.zeros_like(V)
    for i in range(3): np.add.at(N, T[:, i], c)
    return unit(N)


def obj(V, F, name='m'):
    me = bpy.data.meshes.new(name); me.from_pydata(np.asarray(V).tolist(), [], [tuple(int(i) for i in f) for f in F]); me.update()
    ob = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(ob); return ob


def drop(ob): me = ob.data; bpy.data.objects.remove(ob, do_unlink=True); bpy.data.meshes.remove(me)


def arrays(me):
    V = np.empty(len(me.vertices) * 3); me.vertices.foreach_get('co', V); V = V.reshape(-1, 3)
    L = np.empty(len(me.loops), int); me.loops.foreach_get('vertex_index', L); s = np.empty(len(me.polygons), int); me.polygons.foreach_get('loop_total', s)
    if len(s) and (s == 4).all(): return V, L.reshape(-1, 4)
    if len(s) and (s == 3).all(): return V, L.reshape(-1, 3)
    out = []; o = 0
    for k in s:
        for i in range(1, k - 1): out.append((L[o], L[o + i], L[o + i + 1]))
        o += k
    return V, np.array(out, int).reshape(-1, 3)


def voxel(V, F, size):
    ob = obj(V, F, 'vox'); ob.data.remesh_voxel_size = size; bpy.context.view_layer.objects.active = ob; ob.select_set(True)
    bpy.ops.object.voxel_remesh(); r = arrays(ob.data); drop(ob); return r


def dec(V, F, ratio):
    ob = obj(V, F, 'd'); m = ob.modifiers.new('d', 'DECIMATE'); m.ratio = ratio; m.use_collapse_triangulate = True
    ev = ob.evaluated_get(bpy.context.evaluated_depsgraph_get()); me = ev.to_mesh(); r = arrays(me); r = (r[0].copy(), r[1].copy()); ev.to_mesh_clear(); drop(ob); return r


def closed(V, F):
    bm = bmesh.new(); vs = [bm.verts.new(v) for v in V]
    for f in F:
        try: bm.faces.new([vs[i] for i in f])
        except ValueError: pass
    bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=2e-4); bmesh.ops.holes_fill(bm, edges=[e for e in bm.edges if e.is_boundary], sides=0)
    bmesh.ops.triangulate(bm, faces=bm.faces[:]); me = bpy.data.meshes.new('c'); bm.to_mesh(me); bm.free(); r = arrays(me); bpy.data.meshes.remove(me); return seal(*r)


def seal(V, F):
    """Fans every edge that is still open to the middle of its own loop; an open volume would turn into a thin net when it is remeshed."""
    F = tris(F); D = np.concatenate([F[:, [0, 1]], F[:, [1, 2]], F[:, [2, 0]]]); key = np.sort(D, 1) @ np.array([len(V), 1]); u, i, c = np.unique(key, return_inverse=True, return_counts=True); B = D[c[i] == 1]
    if not len(B): return V, F
    lab = np.arange(len(V))
    while True:
        n = lab.copy(); m = np.minimum(lab[B[:, 0]], lab[B[:, 1]]); np.minimum.at(n, B[:, 0], m); np.minimum.at(n, B[:, 1], m)
        if (n == lab).all(): break
        lab = n
    u, i = np.unique(lab[B[:, 0]], return_inverse=True); C = np.zeros((len(u), 3)); np.add.at(C, i, V[B[:, 0]]); C /= np.bincount(i)[:, None]
    return np.concatenate([V, C]), np.concatenate([F, np.stack([B[:, 1], B[:, 0], len(V) + i], 1)])


def tree(*meshes):
    V = []; F = []; o = 0
    for v, f in meshes: V += np.asarray(v).tolist(); F += (tris(f) + o).tolist(); o += len(v)
    return BVHTree.FromPolygons(V, F, epsilon=0.0)


def join(*meshes):
    V = []; F = []; o = 0
    for v, f in meshes: V.append(v); F.append(tris(f) + o); o += len(v)
    return np.concatenate(V), np.concatenate(F)


def keep(V, F, mask):
    F = np.asarray(F)[mask]; u, i = np.unique(F, return_inverse=True); return V[u], i.reshape(F.shape)


def cut(V, F, planes):
    """Planes are (point, normal, where): what lies on the normal's side is removed, only where the test on face centres holds."""
    bm = bmesh.new(); vs = [bm.verts.new(v) for v in V]
    for f in F: bm.faces.new([vs[i] for i in f])
    for co, no, where in planes:
        fs = bm.faces[:]; C = np.array([f.calc_center_median() for f in fs]); m = where(C) if where else np.ones(len(fs), bool)
        g = [f for f, k in zip(fs, m) if k]
        bmesh.ops.bisect_plane(bm, geom=list({v for f in g for v in f.verts}) + list({e for f in g for e in f.edges}) + g, dist=1e-6, plane_co=Vector(co), plane_no=Vector(no))
        fs = bm.faces[:]
        if not fs: break
        C = np.array([f.calc_center_median() for f in fs]); m = where(C) if where else np.ones(len(fs), bool); m &= ((C - np.asarray(co)) @ np.asarray(no)) > 1e-6
        bmesh.ops.delete(bm, geom=[f for f, k in zip(fs, m) if k], context='FACES')
    bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=5e-4); bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 4])
    me = bpy.data.meshes.new('c'); bm.to_mesh(me); bm.free(); V, F = arrays(me); bpy.data.meshes.remove(me); return largest(V, F)


def largest(V, F, share=.08):
    if not len(F): return V, F
    lab = np.arange(len(V)); E = edges(F)
    while True:
        m = np.minimum(lab[E[:, 0]], lab[E[:, 1]]); n = lab.copy(); np.minimum.at(n, E[:, 0], m); np.minimum.at(n, E[:, 1], m); n = n[n]
        if (n == lab).all(): break
        lab = n
    c = np.bincount(lab[F[:, 0]], minlength=len(V)); return keep(V, F, c[lab[F[:, 0]]] > share * c.max())


def border(F):
    F = np.asarray(F); k = F.shape[1]; E = np.concatenate([F[:, [i, (i + 1) % k]] for i in range(k)]); key = np.sort(E, 1)
    _, inv, cnt = np.unique(key, axis=0, return_inverse=True, return_counts=True); return E[cnt[inv.ravel()] == 1]


def rim(V, F, thick=.004, fold=.016):
    """Turns every open edge inwards, so hems show the thickness of the cloth."""
    B = border(F); T = tris(F)
    if not len(B): return V, T
    N = normals(V, F); C = V[T].mean(1); inw = np.zeros_like(V); cnt = np.zeros(len(V))
    for i in range(3): np.add.at(inw, T[:, i], C); np.add.at(cnt, T[:, i], 1)
    inw = inw / np.maximum(cnt, 1)[:, None] - V; inw -= N * (inw * N).sum(1, keepdims=True); inw = unit(inw)
    u = np.unique(B); at = np.full(len(V), -1); at[u] = np.arange(len(u)); n = len(V)
    V1 = V[u] - N[u] * thick; V2 = V1 + inw[u] * fold - N[u] * .001; a, b = B[:, 0], B[:, 1]; A1, B1 = n + at[a], n + at[b]; A2, B2 = A1 + len(u), B1 + len(u)
    return np.concatenate([V, V1, V2]), np.concatenate([T, np.stack([b, a, A1], 1), np.stack([b, A1, B1], 1), np.stack([B1, A1, A2], 1), np.stack([B1, A2, B2], 1)])


def wave(P, k, seed):
    """Smooth cheap noise, about -1 to 1."""
    r = np.random.default_rng(seed); s = 0
    for i in range(5): d = r.normal(size=3); d /= np.linalg.norm(d); s = s + np.sin(P @ d * k * (1 + .5 * i) + r.uniform(0, 6.28)) * (1 / (1 + .5 * i))
    return s / 2.4

# ---------------------------------------------------------------- the body


class Body:
    def __init__(s, path):
        P = read(path); s.ref = ([p for p in P if 'Suit' in p['name']] or [p for p in P if 'Skin' in p['name'] or p['name'].endswith('Body')])[0]
        s.names = s.ref['bones']; s.mir = np.ptp(s.ref['V'][:, 1]) > 1.3; under = [p for p in P if p['name'] in ('Jacket', 'Trousers', 'Boots', 'Shoes', 'Hoodie Dress')]; use = [s.ref] + under + [p for p in P if 'Skin' in p['name'] and p is not s.ref]
        V = []; N = []; W = []; F = []; o = 0; s.parts = []
        for p in use:
            v = s.can(p['V']); t = p['T'][0][:, ::-1] if s.mir else p['T'][0]; low = p['name'] == 'Hoodie Dress'; t = np.where((v[t][:, :, 2].min(1) < .56)[:, None], t[:, :1], t) if low else t; w = np.zeros((len(v), len(s.names))); w[:, [s.names.index(b) for b in p['bones']]] = p['W']
            V.append(v); N.append(s.can(p['N'])); W.append(w); F.append(t + o); s.parts.append((p['name'], o, len(v), len(t))); o += len(v)
        s.V = np.concatenate(V); s.N = np.concatenate(N); s.W = np.concatenate(W); s.F = np.concatenate(F)
        c = np.cross(s.V[s.F[:, 1]] - s.V[s.F[:, 0]], s.V[s.F[:, 2]] - s.V[s.F[:, 0]]); s.turn = (c * s.N[s.F[:, 0]]).sum() < 0
        if s.turn: s.F = s.F[:, ::-1]
        s.J = {b: s.can(np.linalg.inv(m)[:3, 3][None])[0] for b, m in zip(s.names, s.ref['B'])}
        zs = s.J['upperarm_l'][2]; s.J['spine_03'] = np.array([0, s.J['spine_03'][1], min(s.J['spine_03'][2], zs - .13)]); s.UV = np.concatenate([p['UV'] for p in use]); s.whole = s.ref['name'].startswith('Merged')
        s.g = {}
        for k, pre in dict(arm=('upperarm', 'lowerarm'), hand=('hand', 'index', 'middle', 'ring', 'pinky', 'thumb', 'socket_hand', 'socket_fore'), leg=('thigh', 'calf'), foot=('foot', 'ball'), head=('Head',), neck=('neck',), torso=('pelvis', 'spine', 'clavicle', 'root')).items():
            s.g[k] = s.W[:, [i for i, b in enumerate(s.names) if b.startswith(pre)]].sum(1)
        k = 1 + len(under); solid = [closed(s.V[o:o + n], s.F[f:f + nt] - o) for (_, o, n, nt), f in zip(s.parts[:k], np.cumsum([0] + [q[3] for q in s.parts])[:k])]; s.cV, s.cF = join(*solid); s.bvh = tree((s.V, s.F))
        s.oV, s.oN, s.oF, s.oW = s.V, s.N, s.F, s.W
        s.bareable = not under
        if under:
            V, Q = voxel(s.cV, s.cF, .012); V = smooth(V, edges(Q), 6); F = tris(Q); o = tree((s.oV, s.oF)); near = [o.find_nearest(Vector(v))[2] for v in V]; W = s.oW[s.oF[near]].mean(1); W = smooth(W, edges(F), 3)
            s.V, s.F, s.N, s.W = V, F, normals(V, F), W / W.sum(1, keepdims=True); s.cV, s.cF = s.V, s.F; s.bvh = tree((s.V, s.F))
            for k, pre in dict(arm=('upperarm', 'lowerarm'), hand=('hand', 'index', 'middle', 'ring', 'pinky', 'thumb', 'socket_hand', 'socket_fore'), leg=('thigh', 'calf'), foot=('foot', 'ball'), head=('Head',), neck=('neck',), torso=('pelvis', 'spine', 'clavicle', 'root')).items(): s.g[k] = s.W[:, [i for i, b in enumerate(s.names) if b.startswith(pre)]].sum(1)
        T = s.g['arm'] + s.g['hand'] < .35; s.trunk = tree(keep(s.V, s.F, T[s.F].all(1)))
        s.cy = s.J['pelvis'][1]; s.h = s.J['Head'][2]; s.layers = []; s.out = {}

    def can(s, a): return np.asarray(a)[:, [0, 2, 1]] if s.mir else np.asarray(a)

    def limb(s, P, names):
        """Position along a chain of joints (0 at the first, 1 at the second, 2 at the third) and the distance to it."""
        a, b, c = (s.J[n] for n in names); t = np.zeros(len(P)); d = np.full(len(P), 9.)
        for i, (u, v) in enumerate(((a, b), (b, c))):
            e = v - u; k = ((P - u) @ e) / (e @ e); k = np.clip(k, 0 if i else -.5, 1 if i == 0 else 1.7); q = np.linalg.norm(P - u - k[:, None] * e, axis=1); m = q < d; t[m] = k[m] + i; d[m] = q[m]
        return t, d

    def arm(s, P, side): return s.limb(P, ('upperarm_' + side, 'lowerarm_' + side, 'hand_' + side))
    def leg(s, P, side): return s.limb(P, ('thigh_' + side, 'calf_' + side, 'foot_' + side))

    def along(s, names, t):
        a, b, c = (s.J[n] for n in names); u, v, k = (a, b, t) if t < 1 else (b, c, t - 1); return u + (v - u) * k, unit(v - u)

    def sleeve(s, t):
        """Two cuts that end both sleeves at t (0 shoulder, 1 elbow, 2 wrist)."""
        r = []
        for sd in 'lr':
            p, d = s.along(('upperarm_' + sd, 'lowerarm_' + sd, 'hand_' + sd), max(t, .001)); sx = np.sign(s.J['lowerarm_' + sd][0])
            if t < .3: d = unit(d * .55 + np.array([sx, 0, .1]) * .6)
            r.append((p, d, lambda C, sd=sd, sx=sx, t=t: (C[:, 0] * sx > abs(s.J['upperarm_' + sd][0]) * .55) & (s.arm(C, sd)[1] < .24) & (s.arm(C, sd)[0] > t - .6)))
        return r

    def inflate(s, ease, vox, pre=5, post=4, extra=(), only=None):
        V, F = s.cV, s.cF
        if only is not None: V, F = closed(*keep(V, F, only(V[F].mean(1))))
        E = edges(F); P = smooth(V, E, pre); N = unit(smooth(normals(P, F), E, 5)); e = ease(P) if callable(ease) else np.full(len(P), ease); P = P + N * e[:, None]
        V2, Q = voxel(*join((P, F), *extra), vox); return smooth(V2, edges(Q), post), Q

    def skirt(s, top, hem, ease, flare, folds=0, depth=.0, seed=1, n=112):
        """A closed bell from the hips to the hem that wraps both legs, with soft folds that open downwards."""
        m = s.g['arm'] + s.g['hand'] < .3; A = s.V[s.F[m[s.F].all(1)]]; V = np.concatenate([A[:, 0] * (1 - (i + j) / 5) + A[:, 1] * (i / 5) + A[:, 2] * (j / 5) for i in range(6) for j in range(6 - i)]); th = np.linspace(0, 2 * np.pi, n, endpoint=False); D = np.stack([np.cos(th), np.sin(th)], 1); c = np.array([0, s.cy]); Z = np.linspace(top, hem, 15); R = []; last = None
        r0 = np.random.default_rng(seed); ph = r0.uniform(0, 6.28, 4)
        for i, z in enumerate(Z):
            Q = V[np.abs(V[:, 2] - z) < .035][:, :2] - c; h = (Q @ D.T).max(0); r = np.array([np.min([h[j % n] / math.cos((j - k) * 2 * np.pi / n) for j in range(k - n // 5, k + n // 5 + 1)]) for k in range(n)])
            if last is not None: r = np.maximum(r, last * .992)
            last = r; k = i / (len(Z) - 1); w = np.sin(folds * th + ph[0] + .8 * np.sin(2 * th + ph[1])) * .6 + np.sin((folds * 1.7) * th + ph[2]) * .4 if folds else 0
            R.append(r + ease + flare * k + depth * w * k ** .8)
        P = np.concatenate([np.concatenate([c + R[i][:, None] * D, np.full((n, 1), z)], 1) for i, z in enumerate(Z)] + [[[0, s.cy, top + .001]], [[0, s.cy, hem - .001]]]); F = []; q = len(Z) * n
        for i in range(len(Z) - 1):
            for j in range(n): a, b = i * n + j, i * n + (j + 1) % n; F += [(a + n, b + n, b), (a + n, b, a)]
        for j in range(n): F += [(q, j, (j + 1) % n), (q + 1, (len(Z) - 1) * n + (j + 1) % n, (len(Z) - 1) * n + j)]
        s.skz = top; return P, np.array(F)

    def on(s, x, z, side=-1):
        """The outermost worn surface seen from the front (or the back): point and normal."""
        best = None
        for t in [s.bvh] + s.layers:
            h = t.ray_cast(Vector((x, side * .8, z)), Vector((0, -side, 0)), 1.2)
            if h[0] is not None and (best is None or h[0][1] * side > best[0][1] * side): best = (np.array(h[0]), np.array(h[1]))
        return best

    def clear(s, V, gap, passes=1, E=None):
        """Keeps cloth a finger's breadth outside everything already worn."""
        for k in range(passes):
            for t in [s.bvh] + s.layers:
                for i, v in enumerate(V):
                    lo, no, _, d = t.find_nearest(Vector(v), .12)
                    if lo is None: continue
                    a = (Vector(v) - lo).dot(no)
                    if a < gap: V[i] = v + np.array(no) * (gap - a)
            if E is not None and k < passes - 1: V = smooth(V, E, 1, .4)
        return V

    def drape(s, V, F, pin, frames=36, stiff=18., bend=1.2, mass=.35, gap=.005, pull=0.):
        """A short cloth simulation over the body and the layers already worn. Falls back to the cut shape if it misbehaves."""
        sc = bpy.context.scene; sc.frame_start = 1; sc.frame_end = frames; sc.frame_set(1); body = [obj(s.V, s.F, 'body')] + [obj(v, f, 'under') for v, f in s.worn]
        for o in body: o.modifiers.new('c', 'COLLISION'); o.collision.thickness_outer = .004; o.collision.thickness_inner = .02; o.collision.cloth_friction = 6; o.collision.damping = .4
        ob = obj(V, F, 'cloth'); g = ob.vertex_groups.new(name='pin')
        for i, w in enumerate(pin):
            if w > .001: g.add([i], float(min(1, w)), 'REPLACE')
        m = ob.modifiers.new('cloth', 'CLOTH'); c = m.settings; c.quality = 6; c.mass = mass; c.vertex_group_mass = 'pin'; c.pin_stiffness = 1; c.air_damping = 2
        c.tension_stiffness = stiff; c.compression_stiffness = stiff; c.shear_stiffness = stiff * .4; c.bending_stiffness = bend; c.tension_damping = 8; c.compression_damping = 8; c.bending_damping = .6; c.shrink_min = pull
        k = m.collision_settings; k.use_collision = True; k.distance_min = gap; k.collision_quality = 3; k.use_self_collision = False; m.point_cache.frame_start = 1; m.point_cache.frame_end = frames
        for f in range(1, frames + 1): sc.frame_set(f)
        ev = ob.evaluated_get(bpy.context.evaluated_depsgraph_get()); me = ev.to_mesh(); R = np.empty(len(me.vertices) * 3); me.vertices.foreach_get('co', R); R = R.reshape(-1, 3).copy(); ev.to_mesh_clear(); sc.frame_set(1)
        for o in body + [ob]: drop(o)
        far = np.linalg.norm(R - V, axis=1); bad = not np.isfinite(R).all() or np.percentile(far, 98) > .30
        print('   drape moved mean %.3f p98 %.3f%s' % (np.nanmean(far), np.nanpercentile(far, 98), ' REFUSED' if bad else '')); return V if bad else R

    # ------------------------------------------------------------ dressing

    worn = ()

    def wear(s, V, F, slot, gap=.004, layer=True, soft=6, own=None, hemmed=True, flat=False):
        """Adds a finished garment to a slot; own = one bone name for rigid pieces."""
        V = np.asarray(V, float); F = np.asarray(F)
        if layer: s.layers = s.layers + [tree((V, F))]; s.worn = tuple(s.worn) + ((V, F),)
        hem = np.ones(len(V))
        if hemmed:
            B = border(F)
            if len(B): t = BVHTree.FromPolygons(np.concatenate([V[B[:, 0]], V[B[:, 1]], V[B[:, 0]] + 1e-4]).tolist(), [(i, i + len(B), i + 2 * len(B)) for i in range(len(B))]); hem = np.array([min(1., (t.find_nearest(Vector(v), .06)[3] or .06) / .05) for v in V])
            n = len(V); V, F = rim(V, F); hem = np.concatenate([hem, np.zeros(len(V) - n)])
        else: F = tris(F)
        s.out.setdefault(slot, []).append((V, F, hem, own, soft, len(s.out.get(slot, [])) * .37 % 1))

    def weights(s, V, F, own, soft):
        W = np.zeros((len(V), len(s.names)))
        if own: W[:, s.names.index(own)] = 1; return W
        for i, v in enumerate(V):
            lo, no, k, d = s.bvh.find_nearest(Vector(v)); a, b, c = s.F[k]; A, B, C = s.V[a], s.V[b], s.V[c]; p = np.array(lo); u = B - A; w = C - A; q = p - A; d00, d01, d11, d20, d21 = u @ u, u @ w, w @ w, q @ u, q @ w; de = d00 * d11 - d01 * d01
            y = (d11 * d20 - d01 * d21) / de if abs(de) > 1e-14 else 0; z = (d00 * d21 - d01 * d20) / de if abs(de) > 1e-14 else 0; y, z = min(1, max(0, y)), min(1, max(0, z)); W[i] = s.W[a] * max(0, 1 - y - z) + s.W[b] * y + s.W[c] * z
        for j, b in enumerate(s.names):
            if b.startswith(('socket', 'index', 'middle', 'ring', 'pinky', 'thumb')) and soft > 2: W[:, [k for k, n in enumerate(s.names) if n == 'hand_' + ('l' if '_l' in b else 'r')][0]] += W[:, j]; W[:, j] = 0
        hang = np.clip((s.J['pelvis'][2] - .04 - V[:, 2]) / .14, 0, 1)
        E = edges(F); A = smooth(W, E, soft); B = smooth(A, E, 26); r = np.linalg.norm(s.bvh_gap(V), axis=1); k = (hang * np.clip((r - .02) / .05, 0, 1))[:, None]; W = A * (1 - k) + B * k
        return W / np.maximum(W.sum(1, keepdims=True), 1e-6)

    def bvh_gap(s, V): return np.array([v - np.array(s.bvh.find_nearest(Vector(v))[0]) for v in V])

    def save(s, path, levels):
        """Bakes shade and edges on the full cloth, thins it for each level of detail, hides covered skin and writes the file."""
        t0 = time.time(); every = [(v, f) for l in s.out.values() for v, f, *_ in l]; allb = tree((s.V, s.F), *every); garb = tree(*every); slots = list(s.out); assert len(slots) <= 10, slots
        k = np.arange(28) + .5; ph = np.arccos(1 - k / 28); th = np.pi * (1 + 5 ** .5) * k; H = np.stack([np.cos(th) * np.sin(ph), np.sin(th) * np.sin(ph), np.cos(ph)], 1); pieces = []
        ws = lambda t: struct.pack('<i', len(t)) + t.encode(); buf = bytearray(b'LKW3'); buf += struct.pack('<3f', *s.can(skull(s)[0][None])[0]) + struct.pack('<i', len(s.names)) + b''.join(ws(b) for b in s.names) + struct.pack('<i', len(slots)) + b''.join(ws(b) for b in slots) + struct.pack('<i', len(levels))
        for si, slot in enumerate(slots):
            for V, F, hem, own, soft, num in s.out[slot]:
                N = normals(V, F); E = edges(F); ao = np.empty(len(V)); up = np.where(np.abs(N[:, 2:3]) < .9, [[0., 0., 1.]], [[1., 0., 0.]]); X = unit(np.cross(up, N)); Y = np.cross(N, X)
                for i in range(len(V)):
                    D = H[:, :1] * X[i] + H[:, 1:2] * Y[i] + H[:, 2:] * N[i]; p = Vector(V[i] + N[i] * .003); h = 0.
                    for d in D:
                        q = allb.ray_cast(p, Vector(d), .28)[3]
                        if q is not None: h += 1 - q / .28 * .75
                    ao[i] = 1 - h / 28
                ao = smooth(ao[:, None], E, 2)[:, 0]; cur = ((V - smooth(V, E, 3)) * N).sum(1); W = s.weights(V, F, own, soft)
                pieces.append((V, N, np.stack([np.clip(ao * 1.12, 0, 1), np.clip(.5 + cur * 90, 0, 1), np.full(len(V), (si * 25 + round(num * 24)) / 255), hem], 1), W, F, si))
        total = sum(len(p[4]) for p in pieces); s.show = []; s.stats = dict(full=total)
        for li, target in enumerate(levels):
            r = min(1., target / total); PV = []; PN = []; PC = []; PW = []; PF = []; o = 0
            for V, N, C, W, F, si in pieces:
                if li and np.ptp(V, 0).max() < .05: continue
                v, f, n, c, w = V, F, N, C, W
                if r < .97 and len(F) > 40:
                    v, f = dec(V, F, max(r, 12 / len(F))); kd = KDTree(len(V)); [kd.insert(q, i) for i, q in enumerate(V.tolist())]; kd.balance(); fn = normals(v, f); at = np.empty(len(v), int)
                    for i, q in enumerate(v.tolist()):
                        near = kd.find_n(q, 4); at[i] = max(near, key=lambda z: N[z[1]] @ fn[i] - z[2] * 40)[1]
                    n, c, w = N[at], C[at], W[at]
                PV.append(v); PN.append(n); PC.append(c); PW.append(w); PF.append(f + o); o += len(v)
                if not li: s.show.append((slots[si], v, f))
            V, N, C, W, F = (np.concatenate(a) for a in (PV, PN, PC, PW, PF)); top = np.argsort(-W, 1)[:, :4]; w = np.take_along_axis(W, top, 1); w /= w.sum(1, keepdims=True); q = np.floor(w * 255 + .5).astype(int); q[:, 0] += 255 - q.sum(1)
            if s.mir != s.turn: F = F[:, ::-1]
            assert len(V) < 65536, len(V); a = np.zeros(len(V), dtype=[('p', '<f4', 3), ('n', 'i1', 4), ('c', 'u1', 4), ('i', 'u1', 4), ('w', 'u1', 4)]); a['p'] = s.can(V); a['n'][:, :3] = np.round(s.can(N) * 127); a['c'] = np.round(C * 255); a['i'] = top; a['w'] = q
            buf += struct.pack('<ii', len(V), len(F)) + a.tobytes() + F.astype('<u2').tobytes(); s.stats['level %d' % li] = len(F)
        cov = np.zeros(len(s.oV), bool)
        for i in range(len(s.oV)):
            p, n = Vector(s.oV[i] - s.oN[i] * .012), Vector(s.oN[i]); cov[i] = garb.ray_cast(p, n, .11)[0] is not None
        E = edges(s.oF)
        for _ in range(2): b = ~cov; m = b[E[:, 0]] | b[E[:, 1]]; cov[E[m].ravel()] = False
        s.cov = cov; f0 = 0; buf += struct.pack('<i', len(s.parts))
        for name, o, n, nt in s.parts:
            k = np.nonzero(~cov[s.oF[f0:f0 + nt]].all(1))[0]; f = s.oF[f0:f0 + nt][k]; f0 += nt; s.stats['shown ' + name] = '%d of %d' % (len(k), nt)
            if not s.whole: buf += ws(name) + struct.pack('<iii', 0, nt, len(k)) + k.astype('<u4').tobytes(); continue
            u, f = np.unique(f, return_inverse=True); f = f.reshape(-1, 3); f = f[:, ::-1] if s.mir != s.turn else f; W = s.oW[u]; top = np.argsort(-W, 1)[:, :4]; w = np.take_along_axis(W, top, 1); w /= w.sum(1, keepdims=True); q = np.floor(w * 255 + .5).astype(int); q[:, 0] += 255 - q.sum(1)
            a = np.zeros(len(u), dtype=[('p', '<f4', 3), ('n', '<f4', 3), ('t', '<f4', 2), ('i', 'u1', 4), ('w', 'u1', 4)]); a['p'] = s.can(s.oV[u]); a['n'] = s.can(s.oN[u]); a['t'] = s.UV[u]; a['i'] = top; a['w'] = q; buf += ws(name) + struct.pack('<iii', 1, len(u), len(f)) + a.tobytes() + f.astype('<u2').tobytes()
        open(path, 'wb').write(buf); print('SAVED', os.path.basename(path), slots, s.stats, 'kb', len(buf) // 1024, 'bake %.0f s' % (time.time() - t0))

    def picture(s, path, tint):
        sc = bpy.context.scene; obs = []
        def put(V, F, c, n):
            ob = obj(V, F, n); m = bpy.data.materials.new(n); m.diffuse_color = (*c, 1); m.roughness = .7; ob.data.materials.append(m); ob.data.polygons.foreach_set('use_smooth', [True] * len(ob.data.polygons)); obs.append(ob)
        old = np.concatenate([np.full(q[3], q[0] in ('Jacket', 'Trousers', 'Boots', 'Shoes', 'Hoodie Dress')) for q in s.parts]); sf = s.oF[~s.cov[s.oF].all(1) & ~old]; put(s.oV, sf, (.55, .36, .26), 'skin')
        for slot in s.out: put(*join(*[(v, f) for k, v, f in s.show if k == slot]), tint.get(slot, (.4, .4, .42)), slot)
        sc.render.engine = 'BLENDER_WORKBENCH'; sh = sc.display.shading; sh.light = 'STUDIO'; sh.color_type = 'MATERIAL'; sh.show_cavity = True; sh.cavity_type = 'BOTH'; sh.show_shadows = True; sh.shadow_intensity = .35; sc.render.film_transparent = False; sh.background_type = 'VIEWPORT'; sh.background_color = (.62, .64, .66)
        sc.render.resolution_x = 760; sc.render.resolution_y = 1250; cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.type = 'ORTHO'; cam.data.ortho_scale = 2.02
        for i, a in enumerate((-28, 158)):
            r = math.radians(a); d = Vector((math.sin(r), -math.cos(r), .12)).normalized(); cam.location = Vector((0, 0, .93)) + d * 5; cam.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler(); sc.render.filepath = path + '_%d.png' % i; bpy.ops.render.render(write_still=True)
        for o in obs: drop(o)

# ---------------------------------------------------------------- small hard pieces


def rbox(c, ax, size, r, n=5):
    """A box with round edges; ax = three unit axes as rows."""
    g = np.linspace(-1, 1, n); P = []; F = []; size = np.array(size) / 2
    for a in range(3):
        for sg in (-1, 1):
            o = len(P); b, d = (a + 1) % 3, (a + 2) % 3
            for u in g:
                for v in g: q = np.zeros(3); q[a] = sg; q[b] = u; q[d] = v; P.append(q)
            for i in range(n - 1):
                for j in range(n - 1): k = o + i * n + j; q = (k, k + n, k + n + 1, k + 1); F.append(q if sg > 0 else q[::-1])
    P = np.array(P); q = P * size; inner = np.clip(q, -(size - r), size - r); P = inner + unit(q - inner + 1e-12) * r; return np.asarray(c) + P @ np.asarray(ax), np.array(F)


def ring(s, bvhs, co, no, width, thick, lift=.002, n=120, rows=2, smoothing=3, reach=.7, arc=None, wob=0.):
    """A strap that follows the outer contour of what is worn, in the plane through co with normal no."""
    no = unit(np.asarray(no, float)); u = unit(np.cross([0, 1, 0], no)) if abs(no[1]) < .9 else np.array([1., 0, 0]); v = np.cross(no, u); th = np.linspace(0, 2 * np.pi, n, endpoint=False); r = np.zeros(n)
    for i, a in enumerate(th):
        d = u * math.cos(a) + v * math.sin(a)
        for off in (-width * .4, 0, width * .4):
            for t in bvhs:
                q = t.ray_cast(Vector(co + d * reach + no * off), Vector(-d), reach)[3]
                if q is not None: r[i] = max(r[i], reach - q)
    P = np.stack([np.cos(th), np.sin(th)], 1); h = ((r[:, None] * P) @ P.T).max(0); idx = np.arange(n); span = n // 5
    r = np.array([min(h[(k + j) % n] / math.cos(j * 2 * np.pi / n) for j in range(-span, span + 1)) for k in idx])
    for _ in range(smoothing): r = (np.roll(r, 1) + 2 * r + np.roll(r, -1)) / 4
    D = np.cos(th)[:, None] * u + np.sin(th)[:, None] * v; w = width / 2; e = min(.004, thick * .6); prof = [(-w, 0), (-w, thick * .6), (-w + e, thick), (0, thick * 1.12), (w - e, thick), (w, thick * .6), (w, 0)]; V = []
    for a, b in prof: V.append(co + D * (r + lift + b)[:, None] + no * (a + wob * np.sin(3 * th)[:, None]))
    m = len(prof); V = np.concatenate(V); F = [((k) * n + i, (k) * n + (i + 1) % n, (k + 1) * n + (i + 1) % n, (k + 1) * n + i) for k in range(m - 1) for i in range(n)]; F = np.array(F); N = normals(V, F)
    if (N[3 * n:4 * n] * D).sum() < 0: F = F[:, ::-1]
    return V, F, co + D * (r + lift + thick)[:, None], D


def buckle(c, out, up, w, h, t=.006):
    side = np.cross(up, out); ax = [side, up, out]; return join(*[rbox(np.asarray(c) + side * x + up * y, ax, z, .0022, 3) for x, y, z in ((-w / 2, 0, (t, h, t)), (w / 2, 0, (t, h, t)), (0, h / 2, (w, t, t)), (0, -h / 2, (w, t, t)), (0, 0, (t * .7, h * .9, t)))])


def stud(c, out, r): return rbox(c, [unit(np.cross([0, .1, 1], out)), unit(np.cross(out, np.cross([0, .1, 1], out))), out], (2 * r, 2 * r, r), r * .49, 4)


def pouch(P, D, i, z, no, size):
    out = unit(D[i] * [1, 1, 0]); up = np.array([0, 0, 1.]); ax = [np.cross(up, out), up, out]; w, h, d = size; c = P[i] + out * (d / 2 - .004) + up * z
    body = rbox(c, ax, (w, h, d), min(w, h, d) * .32, 7); flap = rbox(c + up * h * .24 + out * .004, ax, (w * 1.05, h * .56, d * 1.05), min(w, h, d) * .30, 7); return join(body, flap), stud(c + out * (d / 2 + .004) + up * h * .05, out, .0075)

# ---------------------------------------------------------------- garments


def fold(b, V, F, amp=.004, seed=3, where=('arm', 'leg')):
    """Compression folds across elbows and knees, where cloth gathers."""
    N = normals(V, F); d = np.zeros(len(V))
    for sd in 'lr':
        for kind, lim in (('arm', .15), ('leg', .19)):
            if kind not in where: continue
            t, r = (b.arm if kind == 'arm' else b.leg)(V, sd); m = np.exp(-((t - 1.0) / .34) ** 2) + .7 * np.exp(-((t - 1.72) / .22) ** 2) + .35 * np.exp(-((t - .25) / .2) ** 2); w = wave(V, 26, seed); d += (r < lim) * m * (np.abs(np.sin(t * 17 + w * 2.6)) ** 1.6 - .45)
    return V + N * (d * amp)[:, None]


def trousers(b, slot, ease=.013, low=1.55, vox=.014, waist=.06, loose=.012, frames=30, layer=True):
    z = b.J['pelvis'][2] + waist; e = lambda P: ease + loose * np.clip((b.J['thigh_l'][2] - P[:, 2]) / .5, 0, 1); V, F = b.inflate(e, vox)
    pl = [((0, 0, z), (0, 0, 1), None)]
    for sd in 'lr': p, d = b.along(('thigh_' + sd, 'calf_' + sd, 'foot_' + sd), low); sx = np.sign(b.J['calf_' + sd][0]); pl.append((p, d, lambda C, sx=sx, sd=sd: (C[:, 0] * sx > 0) & (b.leg(C, sd)[0] > 1.05)))
    pl += b.hands_off(z); V, F = cut(V, F, pl); t = np.minimum(b.leg(V, 'l')[1], b.leg(V, 'r')[1]); T = np.where(V[:, 0] * np.sign(b.J['calf_l'][0]) > 0, b.leg(V, 'l')[0], b.leg(V, 'r')[0])
    pin = np.clip((V[:, 2] - z + .07) / .05, 0, 1) + np.clip((T - low + .10) / .08, 0, 1); V = b.drape(V, F, pin, frames, 14, .8); V = fold(b, V, F, .005, 5, ('leg',)); V = b.clear(V, .004); b.wear(V, F, slot, layer=layer); return V, F


def hands_off(b, z):
    """Arms cut away for garments of the lower body (their volume starts from the whole body)."""
    r = []
    for sd in 'lr':
        a = b.J['upperarm_' + sd]; sx = np.sign(a[0]); r.append((a + np.array([-sx * .02, 0, 0]), np.array([sx, 0, 0.]), lambda C, sd=sd: b.arm(C, sd)[1] < .13))
    return r


Body.hands_off = hands_off


def top(b, slot, ease=.016, sleeve=1.93, hem=None, vox=.014, skirt=None, neck=.012, front=None, vent=None, vneck=None, pins='shoulder', frames=36, stiff=18, bend=1.2, gap=.006, wide=0., layer=True, waistpin=None, arm_ease=None, foldamp=.004):
    """Shirt, tunic, coat, robe, vest: everything that hangs from the shoulders. front = (half gap at the collar, half gap at the hem)."""
    Jn = b.J['neck_01']; hip = b.J['pelvis'][2]; hem = hip - .05 if hem is None else hem
    def e(P):
        r = np.full(len(P), ease)
        for sd in 'lr': t, d = b.arm(P, sd); m = (d < .13) & (t > .25); r = np.where(m, (arm_ease or ease) + wide * np.clip((t - .5) / 1.4, 0, 1), r)
        return r
    ex = [skirt] if skirt is not None else []; V, F = b.inflate(e, vox, extra=ex)
    if skirt is not None: V = smooth(V, edges(F), 45, .5, 1 - np.exp(-((V[:, 2] - b.skz + .04) / .09) ** 2))
    pl = [((0, 0, hem), (0, 0, -1), None), (Jn + [0, 0, neck], unit(np.array([0, -.42, .9])), lambda C: np.abs(C[:, 0]) < .19)] + b.sleeve(sleeve)
    if hem < hip - .1 and skirt is None: pass
    if vneck:
        zv, half = vneck; zt = Jn[2] + .06
        for sx in (1, -1): n = unit(np.array([-sx * (zt - zv), 0, half])); pl.append(((0, 0, zv), n, lambda C, sx=sx: (C[:, 1] < b.cy - .01) & (C[:, 0] * sx > -1e-4) & (C[:, 2] > zv - .001)))
    if front:
        w0, w1 = front
        for sx in (1, -1): a = np.array([sx * w0, 0, Jn[2]]); c = np.array([sx * w1, 0, hem]); d = unit(c - a); n = np.array([-sx * abs(d[2]), 0, 0]) + np.array([0, 0, -d[0] * 1. if d[2] < 0 else d[0]]) * 1.; n = unit(np.cross(d, [0, 1, 0])); n = n if n[0] * sx < 0 else -n; pl.append((a, n, lambda C, sx=sx: (C[:, 1] < b.cy + .0) & (C[:, 0] * sx > -1e-4)))
    if vent:
        for sx in (1, -1): a = np.array([0, 0, vent]); c = np.array([sx * .075, 0, hem]); d = unit(c - a); n = unit(np.cross(d, [0, 1, 0])); n = n if n[0] * sx < 0 else -n; pl.append((a, n, lambda C, sx=sx: (C[:, 1] > b.cy) & (C[:, 0] * sx > -1e-4) & (C[:, 2] < vent)))
    V, F = cut(V, F, pl); zs = b.J['upperarm_l'][2]; chest = b.J['spine_03'][2]
    if pins == 'shoulder': pin = np.clip((V[:, 2] - chest - .02) / .10, 0, 1) * (np.abs(V[:, 0]) < abs(b.J['upperarm_l'][0]) * 1.12)
    else: pin = np.clip((V[:, 2] - pins) / .08, 0, 1)
    if waistpin: pin = np.maximum(pin, np.clip(1 - np.abs(V[:, 2] - waistpin) / .05, 0, 1) * (np.minimum(b.arm(V, 'l')[1], b.arm(V, 'r')[1]) > .12))
    for sd in 'lr': t, d = b.arm(V, sd); pin = np.maximum(pin, (d < .16) * np.clip((t - sleeve + .10) / .08, 0, .9) if sleeve > 1 else 0)
    if frames: V = smooth(b.drape(V, F, pin, frames, stiff, bend, gap=gap), edges(F), 3, .4)
    V = fold(b, V, F, foldamp, 11, ('arm',)); V = b.clear(V, gap, 2, edges(F)); b.wear(V, F, slot, layer=layer); return V, F


def patch(b, V, F, planes, slot, lift=.004, only=None, **k):
    """A second layer of another material cut out of a garment: yokes, cuffs, hems."""
    if only is not None: V, F = keep(V, F, only(V[F].mean(1)))
    V, F = cut(V, F, planes)
    if len(F) < 20: return
    E = edges(F); N = unit(smooth(normals(V, F), E, 2)); b.wear(V + N * lift, F, slot, layer=False, **k)


def boots(b, slot, sole, high=1.18, ease=.008, cuff=True, straps=(1.45, 1.93), metal='metal', vox=.010):
    for sd in 'lr':
        nm = ('thigh_' + sd, 'calf_' + sd, 'foot_' + sd); p, d = b.along(nm, high); sx = np.sign(b.J['calf_' + sd][0]); far = b.along(nm, high - .1)[0][2]
        V, F = b.inflate(lambda P: ease + .010 * np.clip((P[:, 2] - .12) / .3, 0, 1), vox, pre=4, post=5, only=lambda C: (C[:, 0] * sx > .004) & (C[:, 2] < far)); V, F = cut(V, F, [(p, -d, None)]); t, _ = b.leg(V, sd); N = normals(V, F)
        w = np.exp(-((V[:, 2] - .13) / .05) ** 2) + .35 * np.exp(-((V[:, 2] - .30) / .1) ** 2); V = V + N * ((np.abs(np.sin(V[:, 2] * 95 + wave(V, 22, 4) * 2.2)) ** 1.5 - .4) * w * .0045)[:, None]; V[:, 2] = np.maximum(V[:, 2], .006); V = b.clear(V, .003); b.wear(V, F, slot, soft=2)
        ft = V[V[:, 2] < .045][:, :2]; c = ft.mean(0); th = np.linspace(0, 2 * np.pi, 56, endpoint=False); D = np.stack([np.cos(th), np.sin(th)], 1); h = ((ft - c) @ D.T).max(0); r = np.array([min(h[(k + j) % 56] / math.cos(j * 2 * np.pi / 56) for j in range(-11, 12)) for k in range(56)])
        P = []; prof = [(.90, -.014), (1.0, -.012), (1.012, .002), (1.012, .012), (.99, .017), (.90, .018)]
        for a, z in prof: P.append(np.concatenate([c + D * (r * a + (.004 if a > .95 else 0))[:, None], np.full((56, 1), z)], 1))
        n = 56; P = np.concatenate(P + [[[*c, -.014]]]); Q = [(k * n + i, k * n + (i + 1) % n, (k + 1) * n + (i + 1) % n, (k + 1) * n + i) for k in range(5) for i in range(n)]; Q = np.concatenate([tris(np.array(Q)), [(5 * n + n, (i + 1) % n, i) for i in range(n)]]); b.wear(P, Q, sole, layer=False, hemmed=False, soft=2)
        only = [tree((V, F))]
        for t in straps:
            q, d2 = b.along(nm, min(t, 1.97)); q = q + [0, 0, .0]; d2 = d2 if t < 1.8 else unit(d2 + np.array([0, -.9, 0.])); SV, SF, PP, DD = ring(b, only, q, -d2, .026, .0035, n=64, reach=.25); b.wear(SV, SF, sole, layer=False, hemmed=False, soft=2); i = int(np.argmax(DD[:, 0] * sx + -.5 * DD[:, 1])); b.wear(*buckle(PP[i], DD[i], unit(d2), .022, .030, .0045), metal, layer=False, hemmed=False, own='calf_' + sd if t < 1.9 else 'foot_' + sd)
        if cuff: SV, SF, _, _ = ring(b, only, p + d * .035, -d, .075, .006, n=72, reach=.3); b.wear(SV, SF, sole, layer=False, hemmed=False, soft=2)


def gloves(b, slot, ease=.0028, t0=1.66):
    for sd in 'lr':
        t, d = b.arm(b.V, sd); m = (d < .22) & (b.g['hand'] + b.g['arm'] > .5) & (t > t0 - .16) & (b.V[:, 0] * np.sign(b.J['hand_' + sd][0]) > 0); V, F = closed_weld(*keep(b.V, b.F, m[b.F].all(1))); p, d = b.along(('upperarm_' + sd, 'lowerarm_' + sd, 'hand_' + sd), t0)
        V, F = cut(V, F, [(p, -d, None)]); F = tris(F); N = unit(smooth(normals(V, F), edges(F), 1)); b.wear(V + N * ease, F, slot, layer=False, soft=1)


def cuffs(b, V, F, slot, t0=1.58, lift=.004):
    for sd in 'lr': p, d = b.along(('upperarm_' + sd, 'lowerarm_' + sd, 'hand_' + sd), t0); patch(b, V, F, [(p, -d, None)], slot, lift, only=lambda C, sd=sd: (b.arm(C, sd)[1] < .17) & (b.arm(C, sd)[0] > t0 - .2) & (C[:, 0] * np.sign(b.J['hand_' + sd][0]) > 0))


def closed_weld(V, F):
    bm = bmesh.new(); vs = [bm.verts.new(v) for v in V]
    for f in F:
        try: bm.faces.new([vs[i] for i in f])
        except ValueError: pass
    bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=2e-4); me = bpy.data.meshes.new('c'); bm.to_mesh(me); bm.free(); r = arrays(me); bpy.data.meshes.remove(me); return r[0], tris(r[1])


def bracers(b, slot, metal, t0=1.35, t1=1.9, ease=.010):
    for sd in 'lr':
        nm = ('upperarm_' + sd, 'lowerarm_' + sd, 'hand_' + sd); a, d = b.along(nm, t0); c, _ = b.along(nm, t1); tr = [tree(keep(b.V, b.F, (b.arm(b.V, sd)[1] < .12)[b.F].all(1)))] + b.layers; V = []; n = 40; rows = 9; L = np.linalg.norm(c - a); u = unit(np.cross(d, [0, 0, 1.])); v = np.cross(d, u); th = np.linspace(0, 2 * np.pi, n, endpoint=False); R = np.zeros((rows, n))
        for k in range(rows):
            q = a + (c - a) * k / (rows - 1)
            for i, x in enumerate(th):
                w = u * math.cos(x) + v * math.sin(x)
                for t in tr:
                    h = t.ray_cast(Vector(q + w * .13), Vector(-w), .13)[3]
                    if h is not None: R[k, i] = max(R[k, i], .13 - h)
        for _ in range(3): R = (np.roll(R, 1, 1) + 2 * R + np.roll(R, -1, 1)) / 4
        for k in range(rows): q = a + (c - a) * k / (rows - 1); g = ease + (.006 if k in (0, rows - 1) else 0) + (.0035 if k in (1, rows - 2) else 0); V.append(q + (np.cos(th)[:, None] * u + np.sin(th)[:, None] * v) * (np.maximum(R[k], .02) + g)[:, None])
        V = np.concatenate(V); F = np.array([(k * n + i, k * n + (i + 1) % n, (k + 1) * n + (i + 1) % n, (k + 1) * n + i) for k in range(rows - 1) for i in range(n)]); N = normals(V, F)
        if (N * (V - np.repeat([a + (c - a) * k / (rows - 1) for k in range(rows)], n, 0))).sum() < 0: F = F[:, ::-1]
        b.wear(V, F, slot, layer=False, soft=1)
        if metal:
            for k in (2, 6):
                q = a + (c - a) * k / (rows - 1); SV, SF, PP, DD = ring(b, [tree((V, F))], q, d, .016, .003, n=44, reach=.16); b.wear(SV, SF, 'leather2', layer=False, hemmed=False, soft=1); i = int(np.argmax(DD[:, 2])); b.wear(*buckle(PP[i], DD[i], unit(d), .016, .020, .0035), metal, layer=False, hemmed=False, own='lowerarm_' + sd)


def belt(b, slot, metal, z, width=.045, tilt=0., bags=((-.9, (.085, .10, .042)), (2.3, (.11, .085, .05)), (3.6, (.07, .12, .04))), n=132):
    co = np.array([0, b.cy, z]); no = unit(np.array([tilt, 0, 1.])); trunk = [tree(keep(v, f, (np.minimum(b.arm(v, 'l')[1], b.arm(v, 'r')[1]) > .105)[np.asarray(f)].all(1))) for v, f in b.worn] + [b.trunk]; V, F, P, D = ring(b, trunk, co, no, width, .0055, n=n); b.wear(V, F, slot, layer=False, hemmed=False, soft=3)
    i = int(np.argmin(D[:, 1])); b.wear(*buckle(P[i], unit(D[i]), no, width * 1.05, width * 1.25, .0065), metal, layer=False, hemmed=False, own='pelvis'); ang = np.arctan2(D[:, 0], -D[:, 1])
    for a, size in bags: j = int(np.argmin(np.abs(np.angle(np.exp(1j * (ang - a)))))); m, st = pouch(P, D, j, -.030, no, size); b.wear(*m, slot, layer=False, hemmed=False, own='pelvis'); b.wear(*st, metal, layer=False, hemmed=False, own='pelvis')
    return P, D


def baldric(b, slot, metal, side=1, width=.042):
    """A strap from one shoulder to the other hip."""
    s0 = b.J['neck_01'] + np.array([side * .085, .0, -.02]); s1 = b.J['pelvis'] + np.array([-side * .13, 0, .13]); ax = unit(s1 - s0); no = unit(np.cross(ax, [0, 1, 0])); co = (s0 + s1) / 2; co[1] = b.cy; trunk = [tree(keep(v, f, (np.minimum(b.arm(v, 'l')[1], b.arm(v, 'r')[1]) > .105)[np.asarray(f)].all(1))) for v, f in b.worn] + [b.trunk]
    V, F, P, D = ring(b, trunk, co, no, width, .0045, n=150, reach=.6); b.wear(V, F, slot, layer=False, hemmed=False, soft=3); b.layers = b.layers + [tree((V, F))]; f = np.nonzero(D[:, 1] < -.6)[0]
    if len(f): i = f[len(f) // 2]; up = unit(np.cross(no, D[i])); b.wear(*buckle(P[i], unit(D[i]), up, width * 1.15, width * .95, .0055), metal, layer=False, hemmed=False, own='spine_02')


def collar(b, slot, high=.055, lean=.012, gap=.32, z=.0, n=64, ease=.012):
    """A stand collar, open at the front."""
    c = b.J['neck_01'] + np.array([0, -.004, z]); no = unit(np.array([0, -.42, .9])); tr = [b.trunk] + b.layers; u = np.array([1., 0, 0]); v = np.cross(no, u); th = np.linspace(-np.pi / 2 + gap, 1.5 * np.pi - gap, n); rows = 6; V = []; r = np.zeros(n)
    for i, a in enumerate(th):
        w = u * math.cos(a) + v * math.sin(a)
        for t in tr:
            h = t.ray_cast(Vector(c + w * .2), Vector(-w), .2)[3]
            if h is not None: r[i] = max(r[i], .2 - h)
    r = np.where(r < .03, np.median(r), np.minimum(r, .125))
    for _ in range(10): r[1:-1] = (r[:-2] + 2 * r[1:-1] + r[2:]) / 4
    for k in range(rows): q = k / (rows - 1); drop_ = .35 * np.clip((np.abs(np.arange(n) - (n - 1) / 2) / ((n - 1) / 2) - .72) / .28, 0, 1); V.append(c + (np.cos(th)[:, None] * u + np.sin(th)[:, None] * v) * (r + ease + lean * q ** 2)[:, None] + no * (q * high * (1 - drop_) - .012)[:, None])
    V = np.concatenate(V); F = np.array([(k * n + i, k * n + i + 1, (k + 1) * n + i + 1, (k + 1) * n + i) for k in range(rows - 1) for i in range(n - 1)]); N = normals(V, F)
    if (N * (V - c)).sum() < 0: F = F[:, ::-1]
    b.wear(V, F, slot, layer=False, soft=2)


def scarf(b, slot, turns=2, thick=.030, tail=.42, seed=2, wide=1.):
    """Loose loops of cloth round the neck and one tail down the chest."""
    c = b.J['neck_01'] + np.array([0, -.012, .012]); tr = [b.trunk] + b.layers; n = 84; m = 18
    for k in range(turns):
        no = unit(np.array([.10 * (-1) ** k, -.50 + .16 * k, .86])); u = unit(np.cross([0, 1, 0], no)); v = np.cross(no, u); th = np.linspace(0, 2 * np.pi, n, endpoint=False); co = c + no * (k * thick * 1.05 - .008); r = np.zeros(n)
        for i, a in enumerate(th):
            w = u * math.cos(a) + v * math.sin(a)
            for t in tr:
                h = t.ray_cast(Vector(co + w * .19), Vector(-w), .19)[3]
                if h is not None: r[i] = max(r[i], .19 - h)
        r = np.clip(r, .055, .115);
        for _ in range(8): r = (np.roll(r, 1) + 2 * r + np.roll(r, -1)) / 4
        D = np.cos(th)[:, None] * u + np.sin(th)[:, None] * v; V = []
        for j in range(m): a = 2 * np.pi * j / m; q = 1 + .22 * np.sin(5 * a + 3 * th + seed + k) + .10 * np.sin(9 * a - 5 * th + k * 2); V.append(co + D * (r + thick * (.62 + .72 * math.cos(a) * q * wide))[:, None] + no * (thick * 1.0 * math.sin(a) * q)[:, None])
        V = np.concatenate(V); F = np.array([(j * n + i, j * n + (i + 1) % n, ((j + 1) % m) * n + (i + 1) % n, ((j + 1) % m) * n + i) for j in range(m) for i in range(n)]); N = normals(V, F)
        if (N * (V - np.tile(co + D * (r + thick * .62)[:, None], (m, 1)))).sum() < 0: F = F[:, ::-1]
        b.wear(V, F, slot, layer=False, hemmed=False, soft=3)
    if tail: panel(b, slot, .010, .085, c[2] - .02, c[2] - .02 - tail, .014, ripple=.008)


def panel(b, slot, x0, x1, zt, zb, off=.012, side=-1, flare=.2, ripple=.006, nx=9, soft=4, lean=.7):
    """A hanging piece of cloth in front or at the back: scarf ends, aprons, tabards."""
    nz = max(6, int((zt - zb) / .014)); xs = np.linspace(-.5, .5, nx); V = np.array([((x0 + x1) / 2 + q * (x1 - x0) * (1 + flare * i / nz), 0, zt - (zt - zb) * i / nz) for i in range(nz + 1) for q in xs]); y = np.full(len(V), np.nan)
    for t in [b.bvh] + b.layers:
        for i, p in enumerate(V):
            h = t.ray_cast(Vector((p[0], side * .8, p[2])), Vector((0, -side, 0)), 1.2)[0]
            if h is not None: y[i] = h[1] * side if np.isnan(y[i]) else max(y[i], h[1] * side)
    Y0 = y.reshape(nz + 1, nx); Y0 = np.where(np.isnan(Y0), np.nanmin(Y0), Y0); Y = np.maximum.accumulate(Y0, 0) * lean + Y0 * (1 - lean); Y = np.maximum(Y, Y0)
    for _ in range(5): Q = np.pad(Y, 1, mode='edge'); Y = np.maximum((Q[:-2, 1:-1] + Q[2:, 1:-1] + Q[1:-1, :-2] + Q[1:-1, 2:] + 2 * Y) / 6, Y0)
    J = np.arange(nx); I = np.arange(nz + 1)[:, None]; Y = Y + off + ripple * (1 + np.sin(J * 1.9 + I * .07 + x0 * 40)) * np.clip(I / 8, 0, 1); V[:, 1] = Y.ravel() * side; F = np.array([(i * nx + j, i * nx + j + 1, (i + 1) * nx + j + 1, (i + 1) * nx + j) for i in range(nz) for j in range(nx - 1)]); N = normals(V, F)
    if N[:, 1].sum() * side < 0: F = F[:, ::-1]
    b.wear(V, F, slot, layer=False, soft=soft)


def crystal(b, slot, c, out, up, size, bone, metal='metal'):
    side = np.cross(up, out); P = [c + up * size * 1.5, c - up * size * 1.3]; n = 6
    for z, r in ((.55, .52), (-.5, .46)): P += [c + up * size * z + (side * math.cos(i * 2 * math.pi / n) + out * math.sin(i * 2 * math.pi / n) * .7) * size * r for i in range(n)]
    P = np.array(P); T = []
    for i in range(n): j = (i + 1) % n; T += [(0, 2 + i, 2 + j), (1, 8 + j, 8 + i), (2 + i, 8 + i, 8 + j), (2 + i, 8 + j, 2 + j)]
    T = np.array(T); V = P[T].reshape(-1, 3); F = np.arange(len(V)).reshape(-1, 3); g = np.cross(V[1::3] - V[0::3], V[2::3] - V[0::3]); m = (g * (V.reshape(-1, 3, 3).mean(1) - c)).sum(1) < 0; F[m] = F[m][:, ::-1]; b.wear(V, F, slot, layer=False, hemmed=False, own=bone); V, F, _, _ = ring(b, [tree((V, F))], c, up, size * .42, size * .13, n=20, reach=size * 2, smoothing=0); b.wear(V, F, metal, layer=False, hemmed=False, own=bone)


def pads(b, slot, metal, seed=1, plates=3, size=1.):
    """Layered shoulder plates: clean arches just outside everything worn on the upper arm."""
    ts = np.linspace(-1.28, 1.28, 21)
    for sd in 'lr':
        a = b.J['upperarm_' + sd]; d = unit(b.J['lowerarm_' + sd] - a); sx = np.sign(a[0]); up = np.array([sx * .3, 0, 1.]); up = unit(up - d * (up @ d)); sv = np.cross(d, up); last = 0
        for k in range(plates - 1, -1, -1):
            l0 = (-.020 + .046 * k) * size; m = 7; rr = np.zeros(21)
            for i, t in enumerate(ts):
                w = up * math.cos(t) + sv * math.sin(t)
                for q in (0, .35, .7, 1):
                    o = a + d * (l0 + q * .064 * size)
                    for tt in b.layers + [b.bvh]:
                        h = tt.ray_cast(Vector(o + w * .15), Vector(-w), .15)[3]
                        if h is not None: rr[i] = max(rr[i], .15 - h)
            R = np.maximum(rr, np.percentile(rr, 60))
            for _ in range(6): Q = np.pad(R, 1, mode='edge'); R = np.maximum((Q[:-2] + 2 * R + Q[2:]) / 4, rr)
            R = np.maximum(R + .006, last + .004); last = R; V = []
            for i in range(m): q = i / (m - 1); V.append(a + d * (l0 + q * .064 * size) + (np.cos(ts)[:, None] * up + np.sin(ts)[:, None] * sv) * (R + .010 * math.sin(q * 2.4) - .004 * (1 - q))[:, None])
            V = np.concatenate(V); n = 21; F = np.array([(i * n + j, i * n + j + 1, (i + 1) * n + j + 1, (i + 1) * n + j) for i in range(m - 1) for j in range(n - 1)]); N = normals(V, F)
            if (N * (V - a)).sum() < 0: F = F[:, ::-1]
            b.wear(V, F, slot, layer=False, own='upperarm_' + sd)


def mantle(b, slot, reach=.20, drop_=.30, seed=4, frames=34, front=.05):
    """A short shoulder cape: a flat ring of cloth that falls over the shoulders."""
    c = b.J['neck_01'] + np.array([0, .0, .035]); n = 120; m = 26; V = []; tr = [b.trunk] + b.layers; L = reach + drop_
    th = np.linspace(-np.pi / 2 + front * 2.2, 1.5 * np.pi - front * 2.2, n); r0 = .078
    for i in range(m): q = i / (m - 1); rr = r0 + L * q; V.append(np.stack([c[0] + np.cos(th) * rr * 1.06, c[1] + np.sin(th) * rr * .98 + .004, np.full(n, c[2] + .055 - .14 * q ** 1.0 + .004 * np.sin(9 * th + seed))], 1))
    V = np.concatenate(V); F = np.array([(i * n + j, (i + 1) * n + j, (i + 1) * n + j + 1, i * n + j + 1) for i in range(m - 1) for j in range(n - 1)]); N = normals(V, F)
    if N[:, 2].sum() < 0: F = F[:, ::-1]
    pin = (np.arange(len(V)) // n <= 1).astype(float); V = b.drape(V, F, pin, frames, 12, .35, .3, .007); V = b.clear(V, .006); b.wear(V, F, slot, layer=False, soft=8); return V, F


def cape(b, slot, length=1.05, width=.40, seed=5, frames=48):
    """A cloak on the back, gathered at the shoulders."""
    zt = b.J['upperarm_l'][2] + .035; n = 64; m = 58; V = []; back = b.cy
    for i in range(m):
        q = i / (m - 1)
        for j in range(n): x = (j / (n - 1) - .5) * 2; w = (width * .5) * (1 + .55 * q); V.append((x * w, back + .15 + .05 * q + .018 * math.sin(x * 14 + seed) * (.3 + q) - .06 * x * x * (1 - q), zt - length * q + .01 * math.cos(x * 5)))
    V = np.array(V); F = np.array([(i * n + j, i * n + j + 1, (i + 1) * n + j + 1, (i + 1) * n + j) for i in range(m - 1) for j in range(n - 1)]); N = normals(V, F)
    if N[:, 1].sum() < 0: F = F[:, ::-1]
    V = b.clear(V, .022); pin = (np.arange(len(V)) // n <= 1).astype(float); V = b.drape(V, F, pin, frames, 12, .4, .3, .008); V = b.clear(V, .008); b.wear(V, F, slot, layer=False, soft=14)


def buttons(b, V, F, slot, x, z0, z1, k, r=.009, bone=None):
    t = tree((V, F))
    for z in np.linspace(z0, z1, k):
        h = t.ray_cast(Vector((x, -.7, z)), Vector((0, 1, 0)), 1.2)
        if h[0] is not None: b.wear(*stud(np.array(h[0]) + np.array(h[1]) * r * .3, np.array(h[1]), r), slot, layer=False, hemmed=False, own=bone or ('spine_03' if z > b.J['spine_03'][2] else 'spine_02' if z > b.J['spine_02'][2] else 'pelvis' if z < b.J['spine_01'][2] else 'spine_01'))

# ---------------------------------------------------------------- working details

UP = np.array([0, 0, 1.])


def tube(C, r, n=6, close=False):
    """A round cord along the points C; r is one radius or one for every point."""
    C = np.asarray(C, float); k = len(C); r = np.broadcast_to(np.asarray(r, float), k); T = unit(np.roll(C, -1, 0) - np.roll(C, 1, 0)) if close else unit(np.gradient(C, axis=0)); u = unit(np.cross(T, [.31, .22, .92])); w = np.cross(T, u); th = np.linspace(0, 2 * np.pi, n, endpoint=False)
    V = (C[:, None] + (np.cos(th)[None, :, None] * u[:, None] + np.sin(th)[None, :, None] * w[:, None]) * r[:, None, None]).reshape(-1, 3); m = k if close else k - 1
    F = tris(np.array([(i * n + j, i * n + (j + 1) % n, ((i + 1) % k) * n + (j + 1) % n, ((i + 1) % k) * n + j) for i in range(m) for j in range(n)]))
    if not close: F = np.concatenate([F, [(0, j + 1, j) for j in range(1, n - 1)], [((k - 1) * n, (k - 1) * n + j, (k - 1) * n + j + 1) for j in range(1, n - 1)]])
    if ((V - np.repeat(C, n, 0)) * normals(V, F)).sum() < 0: F = F[:, ::-1]
    return V, F


def pack(*parts): return join(*[(np.asarray(v, float), tris(np.asarray(f))) for v, f in parts])


def fix(b, m, slot, bone='pelvis'): b.wear(*m, slot, layer=False, hemmed=False, own=bone)


def at_belt(P, D, a): ang = np.arctan2(D[:, 0], -D[:, 1]); i = int(np.argmin(np.abs(np.angle(np.exp(1j * (ang - a)))))); out = unit(D[i] * [1, 1, 0]); return i, P[i], out, np.cross(UP, out)


def hammer(b, B, a, wood='leather', metal='metal'):
    i, p, out, side = at_belt(*B, a); dn = unit(-UP + out * .10); h = p + out * .022 + UP * .030; fix(b, tube([h, h + dn * .13, h + dn * .28], [.0090, .0085, .0110], 8), wood); fix(b, pack(rbox(h + UP * .004, [side, out, UP], (.075, .036, .036), .005, 4), rbox(h + UP * .004 + side * .052, [side, out, UP], (.040, .026, .022), .006, 4)), metal)


def tongs(b, B, a, metal='metal'):
    i, p, out, side = at_belt(*B, a); dn = unit(-UP + out * .10); h = p + out * .020 + UP * .02
    fix(b, pack(*[tube([h + side * s * .020, h + dn * .09 + side * s * .006, h + dn * .13 - side * s * .003, h + dn * .24 - side * s * .024, h + dn * .36 - side * s * .017], .0046, 6) for s in (-1, 1)], stud(h + dn * .12 + out * .006, out, .008)), metal)


def rope(b, B, a, slot='linen'):
    i, p, out, side = at_belt(*B, a); c = p + out * .018 - UP * .080; th = np.linspace(0, 2 * np.pi, 26, endpoint=False); A = []
    for k in range(5): A.append(tube(c + np.outer(np.cos(th) * (.060 + .006 * (k % 2)), side) + np.outer(np.sin(th) * (.086 + .004 * k), UP) + np.outer(.0062 * k + .005 * np.sin(2 * th + k), out), .0060, 6, True))
    for k in range(4): A.append(tube(c + UP * (.060 - .010 * k) + np.outer(np.cos(th[::2]) * .020, side) + np.outer(np.sin(th[::2]) * .026 + .014, out), .0058, 6, True))
    A.append(tube([c + UP * .03 + out * .04, c - UP * .05 + out * .045 + side * .012, c - UP * .15 + out * .035 + side * .006], .0056, 6)); fix(b, pack(*A), slot)


def lantern(b, B, a, metal='metal', glow='crystal'):
    i, p, out, side = at_belt(*B, a); c = p + out * .050 - UP * .118; ax = [side, out, UP]; th = np.linspace(0, 2 * np.pi, 14, endpoint=False); A = [rbox(c + UP * z, ax, q, .003, 3) for z, q in ((-.047, (.068, .068, .011)), (.040, (.062, .062, .010)), (.052, (.036, .036, .018)))]
    A += [tube([c + side * x + out * y - UP * .044, c + side * x + out * y + UP * .038], .0029, 5) for x in (-.027, .027) for y in (-.027, .027)]; A.append(tube(c + UP * .078 + np.outer(np.cos(th) * .018, side) + np.outer(np.sin(th) * .020, UP), .0023, 5, True)); fix(b, pack(*A), metal); fix(b, tube([c - UP * .041, c - UP * .02, c + UP * .015, c + UP * .036], [.016, .021, .020, .011], 10), glow)


def satchel(b, B, a, slot, strap, metal, size=(.22, .175, .065), z=-.085):
    i, p, out, side = at_belt(*B, a); m, st = pouch(*B, i, z, None, size); fix(b, m, slot); c = p + out * (size[2] + .001) + UP * z
    for s in (-1, 1): fix(b, rbox(c + side * s * size[0] * .27 + UP * .012, [side, UP, out], (.017, size[1] * .78, .007), .002, 3), strap); fix(b, stud(c + side * s * size[0] * .27 - UP * size[1] * .20 + out * .004, out, .0075), metal)


def book(b, B, a, cover='leather', pages='linen'):
    i, p, out, side = at_belt(*B, a); c = p + out * .026 - UP * .100; ax = [side, UP, out]; fix(b, pack(rbox(c + out * .017, ax, (.128, .178, .006), .002, 3), rbox(c - out * .017, ax, (.128, .178, .006), .002, 3), rbox(c - side * .062, ax, (.007, .178, .038), .003, 3), rbox(c + UP * .09, ax, (.022, .10, .010), .003, 3)), cover); fix(b, rbox(c + side * .002, ax, (.118, .168, .030), .002, 3), pages)


def laces(b, slot='linen', z0=.115, z1=.36, k=7, w=.017):
    """Crossed laces up the front of both boots."""
    for sd in 'lr':
        a, c = b.J['foot_' + sd], b.J['calf_' + sd]; pts = {}; A = []
        for i in range(k + 1):
            z = z0 + (z1 - z0) * i / k; x = a[0] + (c[0] - a[0]) * np.clip((z - a[2]) / (c[2] - a[2]), 0, 1)
            for s in (-1, 1):
                hits = [h for h in (t.ray_cast(Vector((x + s * w, -.8, z)), Vector((0, 1, 0)), 1.2)[0] for t in b.layers + [b.bvh]) if h is not None]
                if hits: pts[i, s] = np.array(min(hits, key=lambda h: h[1])) + [0, -.0025, 0]
        for i in range(k):
            for s in (-1, 1):
                if (i, s) in pts and (i + 1, -s) in pts: p, q = pts[i, s], pts[i + 1, -s]; A.append(tube([p, (p + q) / 2 + [0, -.0035, 0], q], .0027, 5))
        if A: fix(b, pack(*A), slot, 'calf_' + sd)


def kneewraps(b, slot='linen', strap='leather'):
    v, f = b.worn[0]
    for sd in 'lr':
        nm = ('thigh_' + sd, 'calf_' + sd, 'foot_' + sd); sx = np.sign(b.J['calf_' + sd][0]); only = [tree(keep(v, f, (v[:, 0] * sx > .004)[np.asarray(f)].all(1)))]
        for i, t in enumerate((.86, .93, 1.0, 1.07, 1.14)): p, d = b.along(nm, t); V, F, _, _ = ring(b, only, p, unit(-d + np.array([.10 * (-1) ** i, .05, 0])), .046, .0042 + .0012 * (i % 2), n=56, reach=.22, wob=.004); b.wear(V, F, slot, layer=False, hemmed=False, soft=3)
        for t in (.90, 1.10): p, d = b.along(nm, t); V, F, _, _ = ring(b, only, p, -d, .015, .0105, n=56, reach=.22); b.wear(V, F, strap, layer=False, hemmed=False, soft=3)


def fringe(b, V, F, slot, n=120, length=.058, seed=3):
    """Loose threads along the lower edge of a shawl made by mantle()."""
    rng = np.random.default_rng(seed); N = normals(V, F); R, Q, M = V[-n:], V[-2 * n:-n], N[-n:]; A = []
    for i in range(n - 1):
        for u in (0., .5):
            p = R[i] * (1 - u) + R[i + 1] * u; d = unit((R[i] - Q[i]) * (1 - u) + (R[i + 1] - Q[i + 1]) * u); no = M[i]; t = np.cross(d, no); L = length * rng.uniform(.75, 1.1); A.append(tube([p - d * .004 + no * .002, p + d * L * .5 + no * .005 + t * rng.normal(0, .003), p + d * L + no * .003 + t * rng.normal(0, .007)], [.0025, .0023, .0015], 3))
    b.wear(*pack(*A), slot, layer=False, hemmed=False, soft=2)


def band(b, V, F, z, h, slot, lift=.0045): patch(b, V, F, [((0, 0, z + h), (0, 0, 1), None), ((0, 0, z), (0, 0, -1), None)], slot, lift)

# ---------------------------------------------------------------- outfits


LINES = dict(hair=(57, 61, 80, 100, 124, 131), long=(57, 61, 84, 92, 95, 96), hood=(50, 58, 88, 118, 146, 156), helm=(64, 66, 102, 120, 126, 132), wrap=(54, 60, 86, 114, 142, 152))


def skull(b):
    H = b.V[b.g['head'] > .6]; zt = H[:, 2].max(); sl = H[np.abs(H[:, 2] - zt + .095) < .02]; return np.array([0, (sl[:, 1].min() + sl[:, 1].max()) / 2, zt - .105]), zt


def shell(b, slot, line, thick=.016, taper=True, groove=0., n=88, m=22, back=0., high=0., fall=0., gap=.95, seed=1, layer=True, hemmed=False, only=None):
    """A skin over the skull down to a line round the head: hair, hoods, helmets, head scarves."""
    c, zt = skull(b); az = np.linspace(0, 2 * np.pi, n, endpoint=False); a = np.abs(np.angle(np.exp(1j * (az + np.pi / 2)))); fm = np.radians(np.interp(a, (0, .5, .95, 1.35, 1.9, np.pi), LINES[line])); R = np.full((m, n), np.nan); D = np.zeros((m, n, 3)); fs = np.zeros((m, n)); tr = [b.bvh] + (b.headlayers if hasattr(b, 'headlayers') else [])
    for i in range(m):
        f = fm * (.04 + .96 * i / (m - 1)); fs[i] = f; D[i] = np.stack([np.sin(f) * np.cos(az), np.sin(f) * np.sin(az), np.cos(f)], 1)
        for j in range(n):
            for t in tr:
                q = t.ray_cast(Vector(c + D[i, j] * .3), Vector(-D[i, j]), .3)[3]
                if q is not None: R[i, j] = .3 - q if np.isnan(R[i, j]) else max(R[i, j], .3 - q)
    R = np.where(np.isnan(R), np.nanmedian(R), R)
    def sm(X, k):
        for _ in range(k): Q = np.concatenate([X[:1], X, X[-1:]]); X = (Q[:-2] + Q[2:] + np.roll(X, 1, 1) + np.roll(X, -1, 1) + 2 * X) / 6
        return X
    R = sm(np.minimum(R, sm(R, 14) + .004), 2); k = 1 - np.linspace(0, 1, m)[:, None]; T = thick * (1 - np.exp(-k * 7)) + .0025 if taper else np.full((m, n), thick); T = T + back * np.clip(-np.cos(a), 0, 1) * np.sin(fs) * np.clip(k * 5, 0, 1) + high * np.cos(fs) ** 2
    r0 = np.random.default_rng(seed).uniform(0, 6.28, 5)
    if groove: T = T * (1 + groove * (np.sin(az * 13 + r0[0] + 1.6 * np.sin(fs * 3 + r0[1])) + .8 * np.sin(az * 23 + r0[2] + 2.2 * np.sin(fs * 2.3 + r0[3])) + .5 * np.sin(az * 37 + fs * 4 + r0[4])) * np.clip(k * 6, .15, 1))
    V = [c + D[i] * (R[i] + T[i])[:, None] for i in range(m)]; rows = m
    if fall:
        L = fall * np.clip((a - gap) / .4, 0, 1) ** .7 * (1 + .10 * np.sin(az * 9 + r0[1])); e = V[-1]; out = unit((e - c) * [1, 1, 0]); K = 14
        for q in range(1, K + 1): z = q / K; V.append(e + np.array([0, 0, -1.]) * (L * z)[:, None] + out * ((.012 * np.sin(z * 2.6) - .020 * z ** 2 + .004 * np.sin(az * 19 + z * 3)) * (L > 0))[:, None])
        rows += K
    V = np.concatenate(V + [(c + np.array([0, 0, 1.]) * (R[0].mean() + T[0].mean()))[None]])
    if fall: V[m * n:-1] = b.clear(V[m * n:-1], .007)
    F = np.array([(i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n, (i + 1) * n + j) for i in range(rows - 1) for j in range(n)]); F = np.concatenate([tris(F), [(rows * n, (j + 1) % n, j) for j in range(n)]]); ar = np.linalg.norm(np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]]), axis=1); F = F[ar > 1e-8]; N = normals(V, F)
    if (N * (V - c)).sum() < 0: F = F[:, ::-1]
    V, F = keep(V, F, np.ones(len(F), bool)); b.headlayers = (b.headlayers if hasattr(b, 'headlayers') else []) + [tree((V, F))]; b.wear(V, F, slot, layer=layer, hemmed=hemmed, own='Head'); return V, F


def hair(b, style, seed=1):
    if style == 'short': shell(b, 'hair', 'hair', .013, groove=.16, high=.006, seed=seed)
    elif style == 'swept': shell(b, 'hair', 'hair', .020, groove=.18, back=.012, high=.012, seed=seed)
    elif style == 'long': shell(b, 'hair', 'long', .019, groove=.15, high=.006, fall=.27, seed=seed)
    elif style == 'bun':
        shell(b, 'hair', 'hair', .011, groove=.14, high=.004, seed=seed); c, zt = skull(b); o = c + np.array([0, .118, .035]); n, m = 26, 14; th = np.linspace(0, 2 * np.pi, n, endpoint=False); V = []
        for i in range(m): f = math.pi * (i + .5) / m; q = 1 + .09 * np.sin(5 * th + f * 5); V.append(o + np.stack([np.sin(f) * np.cos(th) * q, np.full(n, math.cos(f) * .82), np.sin(f) * np.sin(th) * q], 1) * .043)
        V = np.concatenate(V); F = np.array([(i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n, (i + 1) * n + j) for i in range(m - 1) for j in range(n)]); N = normals(V, F)
        if (N * (V - o)).sum() < 0: F = F[:, ::-1]
        b.wear(V, F, 'hair', layer=False, hemmed=False, own='Head')


def facecloth(b, slot):
    """A cloth over nose and mouth."""
    c, zt = skull(b); n, m = 25, 13; az = np.radians(np.linspace(-84, 84, n)) - np.pi / 2; V = np.zeros((m, n, 3)); R = np.zeros((m, n))
    for i in range(m):
        f = math.radians(92 + 42 * i / (m - 1))
        for j in range(n): d = np.array([math.sin(f) * math.cos(az[j]), math.sin(f) * math.sin(az[j]), math.cos(f)]); V[i, j] = d; q = b.bvh.ray_cast(Vector(c + d * .3), Vector(-d), .3)[3]; R[i, j] = .3 - q if q is not None else .09
    R0 = R.copy()
    for _ in range(6): Q = np.pad(R, 1, mode='edge'); R = np.maximum((Q[:-2, 1:-1] + Q[2:, 1:-1] + Q[1:-1, :-2] + Q[1:-1, 2:]) / 4, R0)
    V = (c + V * (R + .006 + .0025 * np.sin(np.arange(m)[:, None] * 1.7 + np.cos(az * 3)))[:, :, None]).reshape(-1, 3); F = np.array([(i * n + j, i * n + j + 1, (i + 1) * n + j + 1, (i + 1) * n + j) for i in range(m - 1) for j in range(n - 1)]); N = normals(V, F)
    if (N * (V - c)).sum() < 0: F = F[:, ::-1]
    b.wear(V, F, slot, layer=False, own='Head')


def hat(b, slot, band, brim=.088, high=.112):
    c, zt = skull(b); n = 72; zl = zt - .066; th = np.linspace(0, 2 * np.pi, n, endpoint=False); D = np.stack([np.cos(th), np.sin(th), 0 * th], 1); o = np.array([0, c[1], zl]); r = np.zeros(n)
    for t in [b.bvh] + getattr(b, 'headlayers', []):
        for j in range(n):
            for dz in (0, .02):
                q = t.ray_cast(Vector(o + [0, 0, dz] + D[j] * .3), Vector(-D[j]), .3)[3]
                if q is not None: r[j] = max(r[j], .3 - q)
    for _ in range(10): r = np.maximum((np.roll(r, 1) + 2 * r + np.roll(r, -1)) / 4, r * .985)
    r += .004; V = []; prof = [(1., .0), (1.0, .018), (.985, .045), (.95, .078), (.86, high), (.62, high + .006), (.32, high - .010), (.05, high - .014)]
    for a, z in prof: V.append(o + D * (r * a)[:, None] + np.array([0, 0, 1.]) * (z + (.010 * np.cos(2 * th) if z > .07 else 0 * th))[:, None])
    V = np.concatenate(V); k = len(prof); F = np.array([(i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n, (i + 1) * n + j) for i in range(k - 1) for j in range(n)]); N = normals(V, F); F = F if (N * (V - o)).sum() > 0 else F[:, ::-1]; b.wear(V, F, slot, layer=False, hemmed=False, own='Head')
    V = np.concatenate([o + D * (r + .001 + brim * q)[:, None] + np.array([0, 0, 1.]) * (.002 - .006 * math.sin(3.1 * q) + q ** 2 * (.030 * np.cos(th) ** 2 - .016 * np.sin(th) ** 2 + .004 * np.sin(5 * th)))[:, None] for q in np.linspace(0, 1, 8)]); F = np.array([(i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n, (i + 1) * n + j) for i in range(7) for j in range(n)]); N = normals(V, F); F = F if N[:, 2].sum() > 0 else F[:, ::-1]; b.wear(V, F, slot, layer=False, own='Head')
    V = np.concatenate([o + D * (r + g)[:, None] + [0, 0, z] for g, z in ((.0015, .003), (.0045, .005), (.0045, .026), (.0015, .028))]); F = np.array([(i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n, (i + 1) * n + j) for i in range(3) for j in range(n)]); N = normals(V, F); F = F if (N * (V - o)).sum() > 0 else F[:, ::-1]; b.wear(V, F, band, layer=False, hemmed=False, own='Head')


def plate(b, slot, trim, low=.085, ease=.024):
    """A breast and back plate with a ridge and a raised edge."""
    hip = b.J['pelvis'][2]; zb = hip + low; V, F = b.inflate(ease, .013, pre=26, post=8); V, F = cut(V, F, [((0, 0, zb), (0, 0, -1), None), (b.J['neck_01'] + [0, 0, -.012], unit(np.array([0, -.42, .9])), lambda C: np.abs(C[:, 0]) < .19)] + b.sleeve(.05)); z = b.J['spine_03'][2]
    V[:, 1] -= .016 * np.exp(-(V[:, 0] / .030) ** 2) * (V[:, 1] < b.cy) * np.exp(-((V[:, 2] - z) / .16) ** 2); V = b.clear(V, .007, 2, edges(F)); b.wear(V, F, slot); t = [tree((V, F))]
    R, G, _, _ = ring(b, t, np.array([0, b.cy, zb + .013]), [0, 0, 1], .024, .0045, n=120); b.wear(R, G, trim, layer=False, hemmed=False, soft=3); return V, F


def sash(b, slot, z, width=.10, tail=.34, x=.05):
    trunk = [tree(keep(v, f, (np.minimum(b.arm(v, 'l')[1], b.arm(v, 'r')[1]) > .105)[np.asarray(f)].all(1))) for v, f in b.worn] + [b.trunk]
    for k in range(3): V, F, P, D = ring(b, trunk, np.array([0, b.cy, z + (k - 1) * width * .3]), [.05 * (k - 1), 0, 1.], width * .42, .008, n=120, wob=.004); b.wear(V, F, slot, layer=False, hemmed=False, soft=3); b.layers = b.layers + [tree((V, F))]
    if tail: panel(b, slot, x - .035, x + .035, z, z - tail, .010, ripple=.007)


def malik(b):
    """The player: a dark waxed field coat over a buttoned vest, blue neck cloth, belt and strap, tall boots, crystal clasp."""
    J = b.J; hip = J['pelvis'][2]; knee = J['calf_l'][2]; chest = J['spine_03'][2]; trousers(b, 'denim', .010, 1.27, .012, loose=.006); boots(b, 'leather', 'leather2', 1.16)
    top(b, 'linen', .007, .30, hip + .02, .013, frames=0, neck=.03, foldamp=.002); V, F = top(b, 'vest', .013, .04, hip - .045, .012, vneck=(chest + .015, .115), frames=0, gap=.005, foldamp=0); buttons(b, V, F, 'metal', .022, hip + .06, chest - .01, 6)
    sk = b.skirt(hip + .17, knee - .03, .028, .085, 9, .018); V, F = top(b, 'coat', .019, 1.88, knee - .02, .0125, sk, .02, front=(.062, .125), vent=hip - .06, frames=44, stiff=20, bend=1.6, gap=.008, wide=.008, arm_ease=.016, waistpin=hip + .05)
    patch(b, V, F, [((0, 0, J['upperarm_l'][2] - .075), (0, 0, -1), None)] + b.sleeve(.40), 'leather', .0035); cuffs(b, V, F, 'leather', 1.60)
    belt(b, 'leather2', 'metal', hip + .05, .048, bags=((-1.0, (.085, .10, .042)), (2.45, (.11, .085, .05)), (3.75, (.07, .12, .04)), (1.25, (.06, .09, .036)))); baldric(b, 'leather2', 'metal', 1); scarf(b, 'scarf', 2, .027, .27); gloves(b, 'leather2')
    p, n = b.on(-.088, chest + .055); crystal(b, 'crystal', p + n * .009, n, unit(np.array([0, .1, 1.]) - n * n[2]), .017, 'spine_03')


def _j(b): return b.J['pelvis'][2], b.J['calf_l'][2], b.J['spine_03'][2]


def worker(b):
    hip, knee, chest = _j(b); trousers(b, 'denim', .012, 1.28, .015, loose=.014, frames=24); boots(b, 'leather', 'leather2', 1.22, straps=(1.93,), vox=.013); top(b, 'linen', .014, 1.40, hip - .04, .015, frames=26, neck=.022, foldamp=.006)
    V, F = top(b, 'leather', .021, .03, hip - .09, .014, vneck=(chest - .01, .10), frames=22, gap=.008, foldamp=0); buttons(b, V, F, 'metal', .02, hip + .02, chest - .04, 4); B = belt(b, 'leather2', 'metal', hip + .045, .046, bags=((1.2, (.09, .11, .045)), (2.6, (.12, .09, .05)))); rope(b, B, -1.5); hammer(b, B, 1.9); laces(b); scarf(b, 'scarf', 1, .020, .10); hair(b, 'bun' if b.fem else 'short', 3)


def trader(b):
    hip, knee, chest = _j(b); trousers(b, 'denim', .010, 1.5, .015, frames=20); boots(b, 'leather', 'leather2', 1.42, straps=(1.93,), vox=.013); top(b, 'linen', .008, .3, hip + .05, .015, frames=0, neck=.03)
    sk = b.skirt(hip + .17, knee + .04, .026, .075, 8, .016, 2); V, F = top(b, 'coat', .020, 1.90, knee + .05, .014, sk, .02, front=(.030, .070), frames=36, stiff=22, bend=2, gap=.007, arm_ease=.017, waistpin=hip + .05); cuffs(b, V, F, 'cloth2', 1.68); collar(b, 'cloth2', .06, .016, .40); buttons(b, V, F, 'metal', -.055, hip + .10, chest, 4)
    B = belt(b, 'leather', 'metal', hip + .05, .044, bags=((1.0, (.09, .10, .05)),)); satchel(b, B, -1.75, 'leather', 'leather2', 'metal'); baldric(b, 'leather2', 'metal', 1, .034); scarf(b, 'scarf', 1, .024, .24); hair(b, 'short', 5); hat(b, 'coat', 'leather2')


def robe(b):
    hip, knee, chest = _j(b); boots(b, 'leather', 'leather', 1.6, straps=(), cuff=False, vox=.014); sk = b.skirt(hip + .17, .10, .030, .13, 13, .022, 4); V, F = top(b, 'cloth', .020, 1.88, .11, .0155, sk, .02, frames=36, stiff=14, bend=.8, gap=.008, wide=.050, waistpin=hip + .07); cuffs(b, V, F, 'cloth2', 1.72); patch(b, V, F, [((0, 0, .20), (0, 0, 1), None)], 'cloth2', .003)
    sash(b, 'scarf', hip + .07); B = belt(b, 'leather', 'metal', hip + .015, .030, bags=()); satchel(b, B, 1.5, 'leather', 'leather', 'metal'); book(b, B, -1.4); mantle(b, 'cloth2', .19, .13); baldric(b, 'leather', 'metal', -1, .034); scarf(b, 'cloth2', 1, .026, 0); shell(b, 'cloth2', 'hood', .018, taper=False, hemmed=True, back=.020, high=.006)


def guard(b):
    hip, knee, chest = _j(b); trousers(b, 'denim', .010, 1.3, .015, frames=20); boots(b, 'leather', 'leather2', 1.14, vox=.013); sk = b.skirt(hip + .15, knee + .16, .026, .070, 10, .016, 6); V, F = top(b, 'cloth', .017, 1.88, knee + .17, .0145, sk, .02, frames=32, gap=.007, waistpin=hip + .05); patch(b, V, F, [((0, 0, knee + .235), (0, 0, 1), None)], 'cloth2', .003)
    plate(b, 'steel', 'metal'); collar(b, 'steel', .05, .010, .30); belt(b, 'leather', 'metal', hip + .045, .052, bags=((-1.3, (.09, .10, .045)),)); bracers(b, 'steel', 'metal'); gloves(b, 'leather'); cape(b, 'cloth2', 1.02, .38); pads(b, 'steel', 'metal'); hair(b, 'short', 7); V, F = shell(b, 'steel', 'helm', .012, taper=False, hemmed=True, high=.008)
    c, zt = skull(b); R, G, _, _ = ring(b, [tree((V, F))], np.array([0, c[1], zt - .072]), [0, -.10, 1.], .020, .004, n=72, reach=.3); b.wear(R, G, 'metal', layer=False, hemmed=False, own='Head')


def raider(b):
    hip, knee, chest = _j(b); trousers(b, 'denim', .013, 1.3, .015, loose=.016, frames=24); boots(b, 'leather', 'leather2', 1.18, vox=.013); top(b, 'linen', .012, .62 if b.whole or b.bareable else 1.7, hip, .015, frames=20, neck=.02); sk = b.skirt(hip + .15, knee + .20, .024, .060, 7, .016, 8); V, F = top(b, 'vest', .020, .05, knee + .21, .014, sk, .02, front=(.012, .070), vent=hip - .02, frames=32, gap=.008, waistpin=hip + .05)
    belt(b, 'leather2', 'metal', hip + .05, .056, bags=((-1.1, (.08, .10, .045)), (1.2, (.07, .09, .04)), (2.6, (.12, .10, .05)))); baldric(b, 'leather2', 'metal', 1, .05); baldric(b, 'leather2', 'metal', -1, .034); bracers(b, 'leather', 'metal'); gloves(b, 'leather2'); pads(b, 'steel', 'metal', plates=2); shell(b, 'cloth', 'hood', .017, taper=False, hemmed=True, back=.022, high=.006); scarf(b, 'cloth', 2, .028, .22); facecloth(b, 'scarf')


def dress(b):
    hip, knee, chest = _j(b); boots(b, 'leather', 'leather', 1.6, straps=(), cuff=False, vox=.014); top(b, 'linen', .010, 1.84, hip + .05, .014, frames=24, neck=.022, wide=.014, foldamp=.006); sk = b.skirt(hip + .15, .09, .022, .17, 15, .026, 3); V, F = top(b, 'cloth', .015, .46, .10, .0155, sk, .0, vneck=(chest + .04, .085), frames=36, stiff=12, bend=.7, gap=.007, waistpin=hip + .08); patch(b, V, F, [((0, 0, .17), (0, 0, 1), None)], 'cloth2', .003)
    top(b, 'leather', .021, .0, hip + .045, .013, vneck=(chest - .075, .16), frames=0, gap=.006, foldamp=0); panel(b, 'linen', -.15, .15, hip + .075, knee - .10, .008, nx=17, flare=.30, ripple=.007); belt(b, 'leather2', 'metal', hip + .06, .030, bags=((1.2, (.085, .10, .045)), (-1.1, (.10, .12, .05)), (-1.9, (.07, .09, .04)))); V, F = mantle(b, 'scarf', .13, .13); fringe(b, V, F, 'scarf'); shell(b, 'scarf', 'wrap', .012, taper=False, hemmed=True, back=.010); hair(b, 'bun', 2)


def artisan(b):
    hip, knee, chest = _j(b); trousers(b, 'denim', .010, 1.27, .014, frames=22); boots(b, 'leather', 'leather2', 1.14, vox=.013); top(b, 'linen', .013, 1.42, hip - .05, .0145, frames=26, neck=.020, foldamp=.006); top(b, 'cloth', .018, .03, hip + .02, .013, vneck=(chest - .01, .11), frames=0, gap=.007, foldamp=0)
    panel(b, 'leather2', -.13, .13, chest - .02, knee + .06, .008, nx=17, flare=.25, ripple=.005); B = belt(b, 'leather', 'metal', hip + .06, .046, bags=((1.45, (.08, .09, .04)), (2.5, (.11, .09, .05)))); hammer(b, B, -1.25); tongs(b, B, -1.75); bracers(b, 'leather', 'metal'); hair(b, 'long' if b.fem else 'short', 4); c, zt = skull(b); R, G, _, _ = ring(b, b.headlayers, np.array([0, c[1], zt - .050]), [0, .34, 1.], .032, .003, n=72, reach=.3); b.wear(R, G, 'scarf', layer=False, hemmed=False, own='Head')


def traveler(b):
    hip, knee, chest = _j(b); trousers(b, 'denim', .009, 1.24, .014, frames=20); boots(b, 'leather', 'leather2', 1.10, vox=.013); top(b, 'linen', .010, .62, hip + .045, .0145, frames=18, neck=.020, foldamp=.005); sk = b.skirt(hip + .16, knee + .13, .024, .085, 9, .018, 9); V, F = top(b, 'coat', .017, 1.88, knee + .14, .014, sk, .02, front=(.018, .070), vent=hip - .04, frames=34, stiff=18, bend=1.4, gap=.007, waistpin=hip + .07); cuffs(b, V, F, 'cloth2', 1.66); patch(b, V, F, [((0, 0, b.J['upperarm_l'][2] - .06), (0, 0, -1), None)] + b.sleeve(.34), 'cloth2', .0035)
    B = belt(b, 'leather2', 'metal', hip + .07, .046, bags=((-1.2, (.085, .10, .045)), (2.4, (.11, .09, .05)))); lantern(b, B, 1.45); kneewraps(b); laces(b); baldric(b, 'leather2', 'metal', 1, .036); scarf(b, 'scarf', 2, .025, .26); gloves(b, 'leather2'); hair(b, 'swept', 6)


def gown(b):
    hip, knee, chest = _j(b); boots(b, 'leather', 'leather', 1.6, straps=(), cuff=False, vox=.014); sk = b.skirt(hip + .17, .08, .024, .15, 14, .024, 11); V, F = top(b, 'cloth', .016, 1.80, .09, .0155, sk, .015, frames=36, stiff=12, bend=.7, gap=.007, wide=.060, waistpin=hip + .09); cuffs(b, V, F, 'cloth2', 1.62); patch(b, V, F, [((0, 0, .18), (0, 0, 1), None)], 'cloth2', .003); band(b, V, F, .195, .014, 'metal'); band(b, V, F, .225, .005, 'metal'); sash(b, 'scarf', hip + .09, .085); gloves(b, 'leather')
    shell(b, 'cloth2', 'wrap', .012, taper=False, hemmed=True, back=.010); scarf(b, 'cloth2', 2, .024, .24)


TINT = dict(denim=(.10, .12, .16), leather=(.13, .085, .06), leather2=(.075, .055, .045), linen=(.55, .52, .46), vest=(.16, .17, .20), coat=(.085, .10, .115), scarf=(.06, .20, .42), metal=(.45, .42, .36), crystal=(.25, .75, .85), cloth=(.20, .27, .22), cloth2=(.42, .36, .26), steel=(.35, .37, .40), hair=(.10, .06, .04))
OUTFITS = dict(malik=malik, worker=worker, trader=trader, robe=robe, guard=guard, raider=raider, dress=dress, artisan=artisan, traveler=traveler, gown=gown)

if __name__ == '__main__' and ARGS:
    path, out, prev, key = ARGS[:4]; bpy.ops.wm.read_factory_settings(use_empty=True)
    for name in ARGS[4:]:
        t0 = time.time(); b = Body(path); b.fem = key in ('women', 'elder'); print('BODY', key, 'height %.2f' % b.h, 'turn', b.turn, 'mir', b.mir, 'closed', len(b.cV))
        try: OUTFITS[name](b)
        except Exception as e:
            import traceback; traceback.print_exc(); print('FAILED', key, name, e); continue
        print('CUT %s %.0f s' % (name, time.time() - t0)); b.save(os.path.join(out, '%s_%s.bytes' % (key, name)), (80000,) if key == 'malik' else (27000, 6500)); key != 'malik' and undercloth.strip(os.path.join(out, '%s_%s.bytes' % (key, name))); b.picture(os.path.join(prev, '%s_%s' % (key, name)), TINT); print('DONE', name, '%.0f s' % (time.time() - t0))
