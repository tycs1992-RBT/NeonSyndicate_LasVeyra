"""Look Revamp armourer: the tools the nine gear sets of gear.py are made with.

A Suit is Malik's body (see wardrobe.Body) that first gets its cloth in the pose the model was made in and then stands up exactly
as the game places the bones at rest, arms down. All plates are laid on him in that stance, so they sit where the player sees them,
and go back through the same bones when they are saved. Every piece belongs to one of the four gear slots that show on the body:
helm (visor), shell, hands (gauntlets) and legs (striders); each slot becomes a file of its own, so mixed gear shows piece by piece.
"""
import bpy, math, os, struct, sys, time
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
sys.path.append(os.path.dirname(os.path.abspath(__file__)))
import wardrobe as wd
from wardrobe import unit, tris, edges, smooth, normals, tree, join, keep, rim, border, obj

rad = np.radians
Z = np.array([0, 0, 1.])
PARTS = ('helm', 'shell', 'hands', 'legs')
FINGERS = ('index', 'middle', 'ring', 'pinky', 'thumb')


def call(f): return f if callable(f) else (lambda *a: f)
def lerp(a, b, t): return a + (b - a) * t
def bell(x, w): return np.exp(-(np.asarray(x) / w) ** 2)
def side_of(sd): return -1. if sd == 'l' else 1.


def turn(axis, deg):
    a = unit(np.asarray(axis, float)); c, s = math.cos(math.radians(deg)), math.sin(math.radians(deg)); K = np.array([[0, -a[2], a[1]], [a[2], 0, -a[0]], [-a[1], a[0], 0]]); return np.eye(3) + s * K + (1 - c) * K @ K


def arc(a, b):
    """The shortest turn that brings direction a to direction b."""
    a, b = unit(np.asarray(a, float)), unit(np.asarray(b, float)); v = np.cross(a, b); c = a @ b; K = np.array([[0, -v[2], v[1]], [v[2], 0, -v[0]], [-v[1], v[0], 0]]); return np.eye(3) + K + K @ K / (1 + c)


def stance():
    """Where the game's own rig puts Malik's bones at rest (RigLayout.From with height 1.03 and bulk 1.1), in the axes of the model."""
    s = 1.03; W = {}; par = {}; sh = .2 * s * lerp(.95, 1.1, 1.1 - .75); put = lambda n, p, x, up, f: (W.__setitem__(n, (W[p] if p else np.zeros(3)) + np.array([x, -f, up]) * s), par.__setitem__(n, p))
    put('pelvis', None, 0, .95, 0); put('spine_01', 'pelvis', 0, .10, 0); put('spine_03', 'spine_01', 0, .24, 0); put('neck_01', 'spine_03', 0, .25, 0); put('Head', 'neck_01', 0, .09, 0)
    for sd in 'lr':
        x = side_of(sd); put('upperarm_' + sd, 'spine_03', x * sh / s, .19, 0); put('lowerarm_' + sd, 'upperarm_' + sd, 0, -.29, 0); put('hand_' + sd, 'lowerarm_' + sd, 0, -.26, 0)
        put('thigh_' + sd, 'pelvis', x * .1, -.05, 0); put('calf_' + sd, 'thigh_' + sd, 0, -.43, 0); put('foot_' + sd, 'calf_' + sd, 0, -.42, 0)
        for f, (z, ln) in enumerate(((.028, .072), (.009, .08), (-.01, .076), (-.027, .06), (0, 0))):
            n = [FINGERS[f] + '_0%d_%s' % (k, sd) for k in (1, 2, 3)]
            if f == 4: d = unit(np.array([-x * .55, -.62, .5])); put(n[0], 'hand_' + sd, -x * .008, -.032, .03); put(n[1], n[0], d[0] * .024, d[1] * .024, d[2] * .024); put(n[2], n[1], *(d * .024 * .72))
            else: put(n[0], 'hand_' + sd, -x * .004, -.096, z); put(n[1], n[0], 0, -ln * .44, 0); put(n[2], n[1], 0, -ln * .32, 0)
    return W, par


def crease(V, F, deg=38.):
    """Splits the points along sharp edges, so plates keep crisp borders. Returns points' origin, faces and smooth normals."""
    F = np.asarray(F); n = len(F); fn = np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]]); u = unit(fn); E = np.concatenate([F[:, [0, 1]], F[:, [1, 2]], F[:, [2, 0]]]); fi = np.tile(np.arange(n), 3); key = np.sort(E, 1) @ np.array([len(V), 1]); o = np.argsort(key, kind='stable'); k = key[o]
    s = np.nonzero((k[1:] == k[:-1]) & (np.r_[k[2:], -1] != k[1:]) & (np.r_[-1, k[:-2]] != k[:-1]))[0]; a, b = o[s], o[s + 1]; ok = (u[fi[a]] * u[fi[b]]).sum(1) > math.cos(math.radians(deg)); a, b = a[ok], b[ok]
    corner = {}; lab = np.arange(3 * n); C = F.ravel(); at = lambda f, v: f * 3 + np.argmax(F[f] == v[:, None], 1); L = []
    for end in (0, 1): v = E[a, end]; L.append(np.stack([at(fi[a], v), at(fi[b], v)], 1))
    L = np.concatenate(L)
    while len(L):
        m = np.minimum(lab[L[:, 0]], lab[L[:, 1]]); q = lab.copy(); np.minimum.at(q, L[:, 0], m); np.minimum.at(q, L[:, 1], m); q = q[q]
        if (q == lab).all(): break
        lab = q
    uq, inv = np.unique(lab, return_inverse=True); inv = inv.ravel(); N = np.zeros((len(uq), 3)); np.add.at(N, inv, np.repeat(fn, 3, 0)); return C[uq], inv.reshape(-1, 3), unit(N)


class Piece:
    def __init__(s, **k): s.__dict__.update(k)


class Suit(wd.Body):
    """The body with everything that is worn on it, piece by piece."""

    def __init__(s, path):
        super().__init__(path); s.P = []; s.part = 'shell'; s.stood = False; s.rng = np.random.default_rng(11); s.tops = {}; s.knees = {}; s.fem = False

    def wear(s, V, F, slot, gap=.004, layer=True, soft=6, own=None, hemmed=True, flat=False, hem=None, hard=False, W=None):
        V = np.asarray(V, float); F = np.asarray(F); n = len(V)
        if layer: s.layers = s.layers + [tree((V, F))]; s.worn = tuple(s.worn) + ((V, F),)
        if hem is None: hem = np.ones(n)
        if hemmed and hem.min() == 1:
            B = border(F)
            if len(B): t = BVHTree.FromPolygons(np.concatenate([V[B[:, 0]], V[B[:, 1]], V[B[:, 0]] + 1e-4]).tolist(), [(i, i + len(B), i + 2 * len(B)) for i in range(len(B))]); hem = np.array([min(1., (t.find_nearest(Vector(v), .06)[3] or .06) / .05) for v in V])
            V, F = rim(V, F); hem = np.concatenate([hem, np.zeros(len(V) - n)])
        else: F = tris(F)
        if W is None: W = s.weights(V, F, own, soft)
        p = Piece(part=s.part, slot=slot, V=V, F=F, hem=hem, W=W, layer=layer, hard=hard, own=own, num=len([q for q in s.P if q.slot == slot]) * .37 % 1); s.P.append(p); return p

    def weights(s, V, F, own, soft):
        if isinstance(own, str): own = {own: 1.}
        if isinstance(own, Piece):
            t = tree((own.V, own.F)); W = np.zeros((len(V), len(s.names)))
            for i, v in enumerate(V): f = own.F[t.find_nearest(Vector(v))[2]]; d = 1 / (np.linalg.norm(own.V[f] - v, axis=1) + 1e-4) ** 2; W[i] = (own.W[f] * d[:, None]).sum(0) / d.sum()
            return W
        if own is None: return super().weights(V, F, None, soft)
        W = np.zeros((len(V), len(s.names))); t = sum(own.values())
        for k, v in own.items(): W[:, s.names.index(k)] = v / t
        return W

    # ------------------------------------------------------------ standing up as in the game

    def stand(s, spread=8., flex=16., legs=0.):
        """Takes the bones from the pose of the model to the game's rest pose, arms a little off the body and elbows a little bent."""
        W, par = stance(); J = s.J; R = {}; P = {}; kids = {}
        for n, p in par.items(): kids.setdefault(p, []).append(n)
        for n in W:
            c = {'hand_l': 'middle_01_l', 'hand_r': 'middle_01_r', 'pelvis': 'spine_01', 'spine_03': 'neck_01'}.get(n) or (kids[n][0] if n in kids else None)
            R[n] = arc(J[c] - J[n], W[c] - W[n]) if c else arc(J[n] - J[par[n]], W[n] - W[par[n]]); P[n] = W[n]
        go = lambda n, v: R[n] @ (v - J[n]) + P[n]; P['neck_01'] = go('spine_03', J['neck_01']); P['Head'] = go('neck_01', J['Head'])

        def swing(root, M):
            todo = [root]; c = P[root].copy()
            while todo: n = todo.pop(); R[n] = M @ R[n]; P[n] = c + M @ (P[n] - c); todo += kids.get(n, [])
        for sd in 'lr': x = side_of(sd); swing('upperarm_' + sd, turn([0, 1, 0], -x * spread)); swing('lowerarm_' + sd, turn([1, 0, 0], -flex)); swing('thigh_' + sd, turn([0, 1, 0], -x * legs)); swing('foot_' + sd, turn([0, 1, 0], x * legs))
        up = dict(par); up.update({'spine_02': 'spine_01', 'root': 'pelvis'}); A = []
        for n in s.names:
            q = n
            if q not in R:
                sd = q[-2:]
                q = {'spine_02': 'spine_01', 'root': 'pelvis'}.get(q) or ('spine_03' if q.startswith('clavicle') else 'foot' + sd if q.startswith('ball') else 'Head' if 'head' in q.lower() else 'hand' + sd if 'hand' in q or 'fore' in q else 'spine_03')
            A.append(np.concatenate([R[q], (P[q] - R[q] @ J[q])[:, None]], 1))
        s.A = np.array(A); s.V0 = s.V; s.V = s.go(s.V, s.W); s.N = normals(s.V, s.F); s.pV = s.go(s.oV, s.oW); s.pN = normals(s.pV, s.oF); s.J = {n: s.A[i][:, :3] @ J[n] + s.A[i][:, 3] for i, n in enumerate(s.names)}
        s.sink = max(.0, -min([s.V[:, 2].min()] + [s.go(p.V, p.W)[:, 2].min() for p in s.P if p.part == 'legs'])); s.bvh = tree((s.V, s.F)); T = s.g['arm'] + s.g['hand'] < .35; s.trunk = tree(keep(s.V, s.F, T[s.F].all(1))); s.layers = []; s.worn = ()
        for p in s.P:
            p.V = s.go(p.V, p.W); z = p.V[:, 2]
            if p.part == 'legs': p.V[:, 2] = np.where(z < .07, .001 + (z + s.sink) * (.069 / (.07 + s.sink)), z)
            if p.layer: s.layers.append(tree((p.V, p.F))); s.worn += ((p.V, p.F),)
        s.stood = True; s.h = s.J['Head'][2]; s.cy = s.J['pelvis'][1]; s.sides = {}
        s.hits = {}
        for k, m in (('arm_l', s.V[:, 0] < -.12), ('arm_r', s.V[:, 0] > .12)): s.hits[k] = tree(keep(s.V, s.F, ((s.g['arm'] + s.g['hand'] > .4) & m)[s.F].all(1)))
        for k, m in (('leg_l', s.V[:, 0] < .0), ('leg_r', s.V[:, 0] > .0)): s.hits[k] = tree(keep(s.V, s.F, ((s.g['leg'] + s.g['foot'] > .3) & m)[s.F].all(1)))
        return s

    def go(s, V, W): return np.einsum('ni,ijk,nk->nj', W, s.A, np.concatenate([V, np.ones((len(V), 1))], 1))

    def back(s, V, N, W):
        M = np.einsum('ni,ijk->njk', W, s.A); Q = np.linalg.inv(M[:, :, :3]); return np.einsum('njk,nk->nj', Q, V - M[:, :, 3]), unit(np.einsum('nkj,nk->nj', M[:, :, :3], N))

    # ------------------------------------------------------------ the skins plates lie on

    def cloth(s, kind):
        """The worn layers of one limb (faces that belong to it), or of the trunk."""
        r = []
        for p in s.P:
            if not p.layer or (kind[:3] == 'leg' and p.part != 'legs'): continue
            w = p.W[:, [i for i, n in enumerate(s.names) if n.startswith({'arm': ('upperarm', 'lowerarm', 'hand'), 'leg': ('thigh', 'calf', 'foot', 'ball')}[kind[:3]]) and n.endswith(kind[-2:])]].sum(1) if kind != 'trunk' else 1 - p.W[:, [i for i, n in enumerate(s.names) if n.startswith(('upperarm', 'lowerarm', 'hand'))]].sum(1); m = (w > .5)[p.F].all(1)
            if m.sum() > 30: r.append(tree(keep(p.V, p.F, m)))
        return r

    def bone(s, a, b, kind, front, v0=-.03, v1=.03, n=28, **k):
        """A chart round a bone: u = 0 looks along front, u = 90 to the back (arms) or away from the other leg (legs); v runs from joint a to joint b in metres."""
        p, q = s.J[a], s.J[b]; L = np.linalg.norm(q - p); d = (q - p) / L; o = unit(front - d * (front @ d)); e = np.cross(d, o); x = side_of(a[-1]); want = np.array([0, 1., 0]) if kind.startswith('arm') else np.array([x, 0, 0]); e = e if e @ want > 0 else -e
        v = np.linspace(v0, L + v1, n); return Chart(p + v[:, None] * d, v, o, e, [s.hits[kind]] + s.cloth(kind), **k)

    def body(s, v0=.92, v1=1.66, **k):
        """The trunk: u = 0 is the breastbone, u = 90 his own right side (x is up to the right hand); v is the height."""
        v = np.linspace(v0, v1, 36); T = s.V[(s.g['arm'] + s.g['hand'] < .3)]; cy = np.array([(lambda q: (q.min() + q.max()) / 2 if len(q) else np.nan)(T[np.abs(T[:, 2] - z) < .03][:, 1]) for z in v]); cy = np.interp(v, v[~np.isnan(cy)], cy[~np.isnan(cy)])
        for _ in range(6): cy = np.convolve(np.pad(cy, 1, mode='edge'), [.25, .5, .25], 'valid')
        return Chart(np.stack([0 * v, cy, v], 1), v, np.array([0, -1., 0]), np.array([1., 0, 0]), [s.trunk] + s.cloth('trunk'), reach=.36, **k)

    # ------------------------------------------------------------ writing and looking

    def bake(s):
        """Shade and edge wear for every piece, then crisp points and normals."""
        every = tree((s.V, s.F), *[(p.V, p.F) for p in s.P]); k = np.arange(28) + .5; ph = np.arccos(1 - k / 28); th = np.pi * (1 + 5 ** .5) * k; H = np.stack([np.cos(th) * np.sin(ph), np.sin(th) * np.sin(ph), np.cos(ph)], 1)
        for p in s.P:
            V, F = p.V, p.F; N = normals(V, F); E = edges(F); ao = np.ones(len(V))
            if p.slot.startswith('fur'): ao = (.40 + .60 * np.clip(p.hem, 0, 1) ** .8) * getattr(p, 'tone', 1.)
            elif not p.slot.startswith('glow'):
                up = np.where(np.abs(N[:, 2:3]) < .9, [[0., 0., 1.]], [[1., 0., 0.]]); X = unit(np.cross(up, N)); Y = np.cross(N, X)
                for i in range(len(V)):
                    D = H[:, :1] * X[i] + H[:, 1:2] * Y[i] + H[:, 2:] * N[i]; o = Vector(V[i] + N[i] * .003); h = 0.
                    for d in D:
                        q = every.ray_cast(o, Vector(d), .22)[3]
                        if q is not None: h += 1 - q / .22 * .75
                    ao[i] = 1 - h / 28
                ao = smooth(ao[:, None], E, 1)[:, 0]
            cur = ((V - smooth(V, E, 2 if p.hard else 3)) * N).sum(1); q = np.clip(.5 + cur * (140 if p.hard else 90), 0, 1)
            if getattr(p, 'q', None) is not None: q = p.q
            if p.hard: at, F, N = crease(V, F, 38. if p.hard is True else p.hard); p.sV, p.sF, p.sN, p.sW, p.sC = V[at], F, N, p.W[at], np.stack([np.clip(ao * 1.12, 0, 1), q, p.hem], 1)[at]
            else: p.sV, p.sF, p.sN, p.sW, p.sC = V, F, getattr(p, 'fn', N), p.W, np.stack([np.clip(ao * 1.12, 0, 1), q, p.hem], 1)

    def save(s, folder, name):
        ws = lambda t: struct.pack('<i', len(t)) + t.encode(); said = []
        for part in PARTS:
            P = [p for p in s.P if p.part == part]
            if not P: continue
            slots = list(dict.fromkeys(p.slot for p in P)); assert len(slots) <= 10, (part, slots); hd = s.back(*[np.asarray(a)[None] for a in (wd.skull(s)[0], (0, 0, 1.))], np.eye(len(s.names))[[s.names.index('Head')]])[0][0]
            buf = bytearray(b'LKW3'); buf += struct.pack('<3f', *hd) + struct.pack('<i', len(s.names)) + b''.join(ws(b) for b in s.names) + struct.pack('<i', len(slots)) + b''.join(ws(b) for b in slots) + struct.pack('<i', 1)
            V = np.concatenate([p.sV for p in P]); N = np.concatenate([p.sN for p in P]); W = np.concatenate([p.sW for p in P]); C = np.concatenate([np.insert(p.sC, 2, (slots.index(p.slot) * 25 + round(p.num * 24)) / 255, 1) for p in P]); o = np.cumsum([0] + [len(p.sV) for p in P]); F = np.concatenate([p.sF + k for p, k in zip(P, o)])
            V, N = s.back(V, N, W); top = np.argsort(-W, 1)[:, :4]; w = np.take_along_axis(W, top, 1); w /= w.sum(1, keepdims=True); q = np.floor(w * 255 + .5).astype(int); q[:, 0] += 255 - q.sum(1); F = F[:, ::-1] if s.turn else F
            assert len(V) < 65536, (part, len(V)); a = np.zeros(len(V), dtype=[('p', '<f4', 3), ('n', 'i1', 4), ('c', 'u1', 4), ('i', 'u1', 4), ('w', 'u1', 4)]); a['p'] = V; a['n'][:, :3] = np.round(N * 127); a['c'] = np.round(np.clip(C, 0, 1) * 255); a['i'] = top; a['w'] = q; buf += struct.pack('<ii', len(V), len(F)) + a.tobytes() + F.astype('<u2').tobytes()
            garb = tree(*[(p.V, p.F) for p in P]); cov = np.array([garb.ray_cast(Vector(v - n * .012), Vector(n), .10)[0] is not None for v, n in zip(s.pV, s.pN)]); E = edges(s.oF)
            # A limb or trunk that is nearly all dressed is dressed: no slivers of skin between two layers.
            of = lambda *k: s.oW[:, [i for i, n in enumerate(s.names) if n.startswith(k)]].sum(1); z = s.pV[:, 2]
            for m in dict(shell=[(of('spine', 'pelvis') > .55) & (z > s.J['pelvis'][2] - .02) & (z < s.J['neck_01'][2] - .16), of('upperarm') > .6, of('lowerarm') > .6], hands=[of('hand', 'thumb', 'index', 'middle', 'ring', 'pinky') > .6]).get(part, []):
                if cov[m].mean() > .72: cov |= m
            if part == 'legs': cov |= ((of('thigh', 'calf', 'pelvis', 'foot', 'ball') > .6) & (z < s.J['pelvis'][2])) | (of('foot', 'ball') > .3)
            for _ in range(2): b = ~cov; m = b[E[:, 0]] | b[E[:, 1]]; cov[E[m].ravel()] = False
            f0 = 0; buf += struct.pack('<i', len(s.parts)); s.cov = cov | getattr(s, 'cov', np.zeros(len(cov), bool))
            for nm, _, _, nt in s.parts: k = np.nonzero(~cov[s.oF[f0:f0 + nt]].all(1))[0]; f0 += nt; buf += ws(nm) + struct.pack('<iii', 0, nt, len(k)) + k.astype('<u4').tobytes()
            open(os.path.join(folder, 'malik_%s_%s.bytes' % (name, part)), 'wb').write(buf); said.append('%s %d tris %d kb' % (part, len(F), len(buf) // 1024))
        print('SAVED', name, '; '.join(said))


class Chart:
    """A smooth skin over a limb or the trunk, measured on what is worn: u in degrees round the axis C, v in metres along it."""

    def __init__(s, C, v, o, e, trees, reach=.20, nu=72, hull=60, blur=3, least=.02):
        s.C, s.v, s.o, s.e = C, v, o, e; s.nu = nu; a = np.arange(nu) * 2 * np.pi / nu; D = np.cos(a)[:, None] * o + np.sin(a)[:, None] * e; R = np.zeros((len(v), nu))
        for i, c in enumerate(C):
            for j, d in enumerate(D):
                for t in trees:
                    q = t.ray_cast(Vector(c + d * reach), Vector(-d), reach)[3]
                    if q is not None: R[i, j] = max(R[i, j], reach - q)
        for i in range(len(v)): R[i] = np.maximum(R[i], np.median(R[i][R[i] > 0]) * .5 if (R[i] > 0).any() else least)
        if hull:
            P = np.stack([np.cos(a), np.sin(a)], 1); w = max(1, int(hull / 360 * nu))
            for i in range(len(v)): h = ((R[i][:, None] * P) @ P.T).max(0); R[i] = np.min([np.roll(h, -j) / math.cos(j * 2 * np.pi / nu) for j in range(-w, w + 1)], 0)
        for _ in range(blur): Q = np.pad(R, ((1, 1), (0, 0)), mode='edge'); R = (Q[:-2] + Q[2:] + np.roll(R, 1, 1) + np.roll(R, -1, 1) + 2 * R) / 6
        s.R = R

    def grow(s, f):
        """Makes the skin wider; f(u, v) in metres."""
        u = np.arange(s.nu) * 360. / s.nu; u = (u + 180) % 360 - 180; s.R = s.R + np.array([[call(f)(a, b) for a in u] for b in s.v]); return s

    def at(s, u, v):
        u, v = np.broadcast_arrays(np.asarray(u, float), np.asarray(v, float)); k = np.clip((v - s.v[0]) / (s.v[-1] - s.v[0]), -.3, 1.3) * (len(s.v) - 1); i = np.clip(np.floor(k).astype(int), 0, len(s.v) - 2); t = k - i; j = (u % 360) / 360 * s.nu; a = np.floor(j).astype(int) % s.nu; g = j - np.floor(j); c = np.clip(t, 0, 1)
        r = lerp(lerp(s.R[i, a], s.R[i, (a + 1) % s.nu], g), lerp(s.R[i + 1, a], s.R[i + 1, (a + 1) % s.nu], g), c); w = rad(u); return s.C[i] + (s.C[i + 1] - s.C[i]) * t[..., None] + (np.cos(w)[..., None] * s.o + np.sin(w)[..., None] * s.e) * r[..., None]

    def nrm(s, u, v, du=2., dv=.006):
        u = np.asarray(u, float); v = np.asarray(v, float); a = s.at(u + du, v) - s.at(u - du, v); b = s.at(u, v + dv) - s.at(u, v - dv); n = np.cross(a, b); return unit(n) * s.sign(u, v, n)

    def sign(s, u, v, n):
        u, v = np.broadcast_arrays(np.asarray(u, float), np.asarray(v, float)); w = rad(u); return np.where((n * (np.cos(w)[..., None] * s.o + np.sin(w)[..., None] * s.e)).sum(-1) < 0, -1., 1.)[..., None]

    def on(s, u, v, l=0.): l = np.asarray(l, float); return s.at(u, v) + s.nrm(u, v) * (l[..., None] if l.ndim else l)


class Shape(Chart):
    """A skin given by a formula f(u, v) -> point instead of a measured one; mid(u, v) is a point inside it."""

    def __init__(s, f, mid, du=1., dv=1.): s.f, s.mid, s.du, s.dv = f, mid, du, dv
    def at(s, u, v): u, v = np.broadcast_arrays(np.asarray(u, float), np.asarray(v, float)); return s.f(u, v)
    def nrm(s, u, v): u, v = np.broadcast_arrays(np.asarray(u, float), np.asarray(v, float)); a = s.f(u + s.du, v) - s.f(u - s.du, v); b = s.f(u, v + s.dv) - s.f(u, v - s.dv); n = np.cross(a, b); return unit(n) * np.where((n * (s.f(u, v) - s.mid(u, v))).sum(-1) < 0, -1., 1.)[..., None]


def cap(b, sd, A=.075, B=.075, D=.085, rise=0., drop=.0, back_=0.):
    """The skin of a shoulder piece. u runs from the front (-90) over the shoulder to the back (90); v: 0 = straight out from the
    shoulder, 1 = 90 degrees higher (over the top, towards the neck), below 0 = down the arm (-1 = 10 cm)."""
    x = side_of(sd); c = b.J['upperarm_' + sd] + np.array([-x * .004, .004, rise]); d = unit(b.J['lowerarm_' + sd] - b.J['upperarm_' + sd]); out = np.array([x, 0, 0.])

    def f(u, v):
        t = np.clip(v, 0, 1.5) * np.pi / 2; dn = np.clip(-v, 0, None) * .10; e1 = (np.cos(t) * A)[..., None] * out + (np.sin(t) * B)[..., None] * Z; w = rad(u); k = 1 - drop * np.clip(-v, 0, 2) * .5
        return c + dn[..., None] * d + e1 * (np.cos(w) * k)[..., None] + np.array([0, 1., 0]) * (np.sin(w) * D * k * (1 - .10 * np.clip(v, 0, 1)))[..., None]
    mid = lambda u, v: c + (np.clip(-v, 0, None) * .10)[..., None] * d - Z * .01
    return Shape(f, mid, 1., .02)


class Plate:
    """One finished plate: its skin, what it hangs on and a tree to lay things on it."""

    def __init__(s, b, ch, V, F, own, u, v): s.b, s.ch, s.own, s.u, s.v = b, ch, own, u, v; s.V, s.F = V, F; s.t = tree((V, F))
    def uv(s, a, t): x = np.asarray(a, float) * 2 - 1; v0, v1 = call(s.v[0])(x), call(s.v[1])(x); u0, u1 = call(s.u[0])(t), call(s.u[1])(t); return lerp(u0, u1, a), lerp(v0, v1, t)

    def hit(s, u, v):
        p = s.ch.on(u, v, .09); n = s.ch.nrm(u, v); h = s.t.ray_cast(Vector(p), Vector(-n), .15)
        if h[0] is None: return None
        q = np.array(h[1]); return np.array(h[0]), q if q @ n > 0 else -q


class Laid:
    """A worn cloth (p = the piece wear gave back) as a ground for lines, seams and rivets."""

    def __init__(s, b, ch, p): s.b, s.ch, s.own = b, ch, p; s.t = tree((p.V, p.F))

    def hit(s, u, v):
        o = s.ch.at(u, v); n = s.ch.nrm(u, v); h = s.t.ray_cast(Vector(o + n * .14), Vector(-n), .24)
        if h[0] is None: return None
        q = np.array(h[1]); return np.array(h[0]), q if q @ n > 0 else -q


def knots(n, L, e):
    """Where a plate has its points: evenly for a number, for a list only at those places (each with a narrow worn edge on both sides)."""
    e = np.array(e) / max(L, 1e-4); e = e * min(1, .42 / max(e[-1], 1e-6)); d = .0026 / max(L, .02)
    m = np.linspace(e[-1], 1 - e[-1], n + 1)[1:-1] if isinstance(n, int) else np.array([k + s for k in sorted(n) for s in (-d, 0, d) if e[-1] + d < k < 1 - e[-1] - d]); return np.concatenate([e, m, (1 - e)[::-1]])


def tuck(h, d=.006, up=True):
    """The lift of a lame that slips under its neighbour: it sinks towards its upper border (or the lower one with up=False)."""
    return lambda x, t: h - d * np.clip((t - .5 if up else .5 - t) / .5, 0, 1)


def gemcut(a, t, nu, nv, su=1, sv=1):
    """Pushes the facet lines of a cut plate out of their grid, so they cross like the edges of a cut stone (su, sv = -1 for a mirrored plate)."""
    x = a * 2 - 1; alt = lambda q, k: np.interp(q, [0, *k, 1], [0, *[(-1) ** i for i in range(len(k))], 0])
    return (x * (1 + .5 * sv * alt(t, nv) * (1 - np.abs(x))) + 1) / 2, t + .11 * su * alt(a, nu) * 4 * t * (1 - t)


def plate(b, ch, u, v, slot, own, lift=.008, nu=14, nv=6, thick=.004, rim_=(.006, .0016), bev=.0018, bulge=0., ridge=None, trim=None, dent=0., shape=None, layer=False, cut=None):
    """A forged plate: a patch of the skin between u[0]..u[1] and v[0]..v[1]. The sides may be functions of the way down (0..1), the lower
    and upper edge functions of the way across (-1..1). It has a rolled border (rim_ = width, height), bevelled edges and real thickness.
    ridge = (height, half width) raises a keel down the middle, bulge pushes the middle out, shape(x, t) adds anything else. cut = (places across, places up) makes flat facets between those places."""
    u0, u1, v0, v1 = call(u[0]), call(u[1]), call(v[0]), call(v[1]); m = np.linspace(0, 1, 9); path = lambda P: np.linalg.norm(np.diff(P, axis=0), axis=1).sum(); o = np.ones(9)
    W = path(ch.at(lerp(u0(o * .5), u1(o * .5), m), o * (v0(0 * o) + v1(0 * o)) / 2)); H = np.mean([path(ch.at(o * lerp(u0(.5), u1(.5), (x + 1) / 2), lerp(v0(x), v1(x), m))) for x in (-.5, 0., .5)]); e = [0, bev, bev + rim_[0], 2 * bev + rim_[0]] if rim_ else [0, bev]
    if cut: nu, nv, dent = list(cut[0]), list(cut[1]), 0.
    A, B = knots(nu, W, e), knots(nv, H, e); a0, t0 = np.meshgrid(A, B); a, t = gemcut(a0, t0, nu, nv, *cut[2:]) if cut and len(nu) > 1 else (a0, t0); x = a * 2 - 1; uu = lerp(u0(t), u1(t), a); vv = lerp(v0(x), v1(x), t); d = np.minimum(np.minimum(a0, 1 - a0) * W, np.minimum(t0, 1 - t0) * H)
    L = call(lift)(x, t) + (np.interp(d, e, [-bev, rim_[1], rim_[1], 0]) if rim_ else np.interp(d, e, [-bev, 0])) + bulge * np.sin(np.pi * a) ** .7 * np.sin(np.pi * t) ** .7
    if ridge: L = L + ridge[0] * np.clip(1 - np.abs(x) / ridge[1], 0, 1) * np.clip(np.minimum(t, 1 - t) * H / .012, .25, 1)
    if shape: L = L + shape(x, t)
    if dent: L = L + dent * wd.wave(ch.at(uu, vv).reshape(-1, 3), 34, int(b.rng.integers(1e6))).reshape(L.shape) * np.clip(d / .012, 0, 1)
    P = ch.on(uu, vv, L); n, k = P.shape[:2]; I = np.arange(n * k).reshape(n, k); Q = np.stack([I[:-1, :-1], I[:-1, 1:], I[1:, 1:], I[1:, :-1]], -1).reshape(-1, 4); V = P.reshape(-1, 3); N = ch.nrm(uu, vv).reshape(-1, 3)
    if (normals(V, Q) * N).sum() < 0: Q = Q[:, ::-1]
    ring_ = np.concatenate([I[0, :-1], I[:-1, -1], I[-1, :0:-1], I[:0:-1, 0]]); low = V[ring_] - N[ring_] * thick; r1 = np.roll(ring_, -1); j = np.arange(len(ring_)) + len(V); j1 = np.roll(j, -1); wall = np.stack([ring_, j, j1, r1], 1); C = V.mean(0)
    V2 = np.concatenate([V, low]); T = tris(wall); g = np.cross(V2[T[:, 1]] - V2[T[:, 0]], V2[T[:, 2]] - V2[T[:, 0]]); inner = V[np.clip(ring_, 0, len(V) - 1)].mean(0)
    if (g * (V2[T].mean(1) - inner)).sum() < 0: wall = wall[:, ::-1]
    top = tris(Q); W0 = tris(wall); sharp = 11. if cut else True; q = None
    if cut: q = np.full(a.shape, .50); q[np.isclose(a0[..., None], np.array(nu + [9.]), atol=1e-6).any(-1) | np.isclose(t0[..., None], np.array(nv + [9.]), atol=1e-6).any(-1)] = .62; q[d < bev * 1.2] = .72; q = np.concatenate([q.ravel(), np.full(len(low), .5)])
    def put(F, s):
        k = np.unique(F); at = np.zeros(len(V2), int); at[k] = np.arange(len(k)); p = b.wear(V2[k], at[F], s, layer=False, hemmed=False, own=own, hard=sharp); p.q = None if q is None else q[k]
    if trim and rim_: near = (d.ravel()[top] < bev + rim_[0] + bev * 1.01).all(1); put(top[~near], slot); put(np.concatenate([top[near], W0]), trim)
    else: put(np.concatenate([top, W0]), slot)
    if layer: b.layers = b.layers + [tree((V, top))]; b.worn = tuple(b.worn) + ((V, top),)
    pl = Plate(b, ch, V, top, own, (u0, u1), (v0, v1)); pl.W, pl.H = W, H; b.tops.setdefault(b.part, []).append(pl); return pl


def path_on(pl, pts, step=.007):
    """Points (u, v) laid on a plate, filled in along the way and cut where they leave it."""
    pts = [np.array(p, float) for p in pts]; out = [[]]
    for p, q in zip(pts[:-1], pts[1:]):
        n = max(1, int(np.linalg.norm(pl.ch.at(*p) - pl.ch.at(*q)) / step))
        for i in range(n + (q is pts[-1])):
            h = pl.hit(*(p + (q - p) * i / n))
            if h is None: out.append([])
            else: out[-1].append(h)
    return [r for r in out if len(r) > 1]


def strip(b, runs, w, slot, own, prof=((-.5, 0), (0, .0006), (.5, 0)), lift=.0008, taper=0., sink=0.):
    """A band along points with normals; prof gives its section (across, up)."""
    for r in runs:
        P = np.array([p for p, _ in r]); N = np.array([n for _, n in r]); T = unit(np.gradient(P, axis=0)); S = np.cross(N, T); k = len(P); q = np.linspace(0, 1, k); ww = np.asarray(call(w)(q)) * np.ones(k); ww = ww * (1 - taper * q); V = np.concatenate([P + S * (ww * a)[:, None] + N * (lift + h * np.minimum(1, ww / ww.max())[:, None] if h else lift) for a, h in prof]); m = len(prof)
        F = np.array([(j * k + i, j * k + i + 1, (j + 1) * k + i + 1, (j + 1) * k + i) for j in range(m - 1) for i in range(k - 1)]); F = F if (normals(V, F) * np.tile(N, (m, 1))).sum() > 0 else F[:, ::-1]; b.wear(V, F, slot, layer=False, hemmed=False, own=own, hem=np.repeat([1 - min(1., abs(a) * 2) for a, _ in prof], k) if slot.startswith('glow') else np.tile(q, m) * .5 + .25)


def line(b, pl, pts, w=.0042, slot='glow', dark=None, **k):
    """A glowing (or other) inlay along points of the plate; dark = a slot for the groove it lies in."""
    runs = path_on(pl, pts)
    if dark: strip(b, runs, lambda q: call(w)(q) * 2.1, dark, pl.own, lift=.0004)
    strip(b, runs, w, slot, pl.own, **k)


def bead(b, pl, pts, w=.005, h=.0022, slot='steel', **k):
    """A raised moulding along points of the plate."""
    strip(b, path_on(pl, pts), w, slot, pl.own, prof=((-.5, -.0006), (-.34, h * .7), (0, h), (.34, h * .7), (.5, -.0006)), lift=0., **k)


def gash(b, pl, a, t, ang, length=.07, w=.013, slot='glow', dark=None, seed=0, arms=2):
    """A broken place: a jagged lit wound, long thin cracks running out of both ends and the middle, lit where they begin."""
    r = np.random.default_rng(seed); c = np.array([a * pl.W, t * pl.H]); th = math.radians(ang); d = np.array([math.cos(th), math.sin(th)]); e = np.array([-d[1], d[0]]); L = length * 1.25; P = lambda Q: [pl.uv(np.clip(x / pl.W, .02, .98), np.clip(y / pl.H, .03, .97)) for x, y in Q]
    s = np.array([-.5, -.22, .06, .30, .5]); z = np.array([0, .16, -.12, .14, 0]) * r.uniform(.7, 1.3, 5) * r.choice([-1, 1]); q = [c + d * L * i + e * L * k for i, k in zip(s, z)]; bump = lambda z: w * .74 * np.interp(z, [0, .25, .5, .75, 1], [.12, .62, 1., .50, .10])
    if dark: strip(b, path_on(pl, P(q), .005), lambda z: bump(z) * 1.35 + .0050, dark, pl.own, lift=.0004)
    strip(b, path_on(pl, P(q), .005), bump, slot, pl.own)
    for i in range(arms + 1): k = [0, 4, 2, 1][i % 4]; go = ang + (180 if i % 4 == 0 else 0 if i % 4 == 1 else 80 if i % 4 == 2 else -95) + r.uniform(-25, 25); crack(b, pl, q[k][0] / pl.W, q[k][1] / pl.H, go, length * r.uniform(.6, 1.0), w * .30, slot, int(r.integers(1e6)), .30, 1, dark); crack(b, pl, q[k][0] / pl.W, q[k][1] / pl.H, go + r.uniform(-14, 14), length * r.uniform(1.0, 1.7), w * .20, dark or slot, int(r.integers(1e6)), .35)


def crack(b, pl, a, t, ang, length=.12, w=.005, slot='glow', seed=0, fork=.42, depth=0, dark=None):
    """A crack that wanders over the plate from (a, t), 0..1 across and down, breaking into thinner ones."""
    r = np.random.default_rng(seed); p = np.array([a * pl.W, t * pl.H]); q = [p]; go = math.radians(ang); left = length; kids = []
    while left > 0:
        s = r.uniform(.007, .017); go += r.normal(0, .42); go += (math.radians(ang) - go) * .25; p = p + s * np.array([math.cos(go), math.sin(go)]); left -= s; q.append(p)
        if depth < 2 and r.random() < fork and left > .02: kids.append((p.copy(), math.degrees(go) + r.choice([-1, 1]) * r.uniform(35, 75), left * r.uniform(.35, .75)))
        if not (.02 < p[0] / pl.W < .98 and .03 < p[1] / pl.H < .97): break
    if len(q) > 1: line(b, pl, [pl.uv(np.clip(x / pl.W, 0, 1), np.clip(y / pl.H, 0, 1)) for x, y in q], lambda z: w * (1 - .75 * z) * (1 + .35 * np.sin(z * 19 + seed)), slot, dark)
    for c, an, l in kids: crack(b, pl, c[0] / pl.W, c[1] / pl.H, an, l, w * .62, slot, int(r.integers(1e6)), fork, depth + 1, dark)


def rivets(b, pl, pts, r=.0045, slot='steel', h=.6):
    """Round heads at points (0..1 across, 0..1 down) of a plate."""
    V = []; F = []; n = 8
    for a, t in pts:
        q = pl.hit(*pl.uv(a, t))
        if q is None: continue
        p, no = q; x = unit(np.cross(no, [.3, .2, .9])); y = np.cross(no, x); o = len(V); an = np.arange(n) * 2 * np.pi / n; an2 = an
        for k, z in ((1., -.001), (.86, r * h * .55), (.48, r * h)): V += [p + (x * math.cos(i) + y * math.sin(i)) * r * k + no * z for i in an]
        V.append(p + no * r * h * 1.08); F += [(o + j * n + i, o + j * n + (i + 1) % n, o + (j + 1) * n + (i + 1) % n, o + (j + 1) * n + i) for j in range(2) for i in range(n)]; F += [(o + 2 * n + i, o + 2 * n + (i + 1) % n, o + 3 * n, o + 3 * n) for i in range(n)]
    if V: V = np.array(V); F = tris(np.array(F)); F = F[(F[:, 0] != F[:, 1]) & (F[:, 1] != F[:, 2]) & (F[:, 0] != F[:, 2])]; b.wear(V, F, slot, layer=False, hemmed=False, own=pl.own)


def round_(pl, n, inset=.09, down=.12, corners=True):
    """Rivet places round the border of a plate."""
    a = np.linspace(inset, 1 - inset, n); r = [(x, down) for x in a] + [(x, 1 - down) for x in a]; return r


def star(b, p, no, up, r, slot, own, points=8, inner=.45, h=.012, base=None):
    """A cut star boss, every ray two facets."""
    no = unit(no); up = unit(up - no * (up @ no)); x = np.cross(up, no); n = points * 2; q = [r if i % 2 == 0 else r * inner for i in range(n)]; a = np.arange(n) * 2 * np.pi / n; R = [p + (up * math.cos(i) + x * math.sin(i)) * k - no * .002 for i, k in zip(a, q)]; V = np.array(R + [p + no * h]); F = np.array([(i, (i + 1) % n, n) for i in range(n)])
    if (normals(V, F)[n] @ no) < 0: F = F[:, ::-1]
    b.wear(V, F, slot, layer=False, hemmed=False, own=own, hard=True)
    if base: disc(b, p - no * .001, no, r * base, .005, slot, own)


def lathe(b, p, d, prof, slot, own, n=18, hard=True, x=None, hem=None):
    """A turned part: prof = (radius, height) along the axis d from p; hem = how bright each ring is when the part is lit."""
    d = unit(np.asarray(d, float)); x = unit(np.cross(d, [.31, .22, .92]) if x is None else x); y = np.cross(d, x); a = np.arange(n) * 2 * np.pi / n; V = np.concatenate([p + d * z + (np.cos(a)[:, None] * x + np.sin(a)[:, None] * y) * r for r, z in prof]); k = len(prof)
    F = tris(np.array([(j * n + i, j * n + (i + 1) % n, (j + 1) * n + (i + 1) % n, (j + 1) * n + i) for j in range(k - 1) for i in range(n)])); ar = np.linalg.norm(np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]]), axis=1); F = F[ar > 1e-10]; c = np.repeat([p + d * z for _, z in prof], n, 0)
    T = V[F]; g = np.cross(T[:, 1] - T[:, 0], T[:, 2] - T[:, 0]); m = T.mean(1) - p; h = m @ d; rd = unit(m - h[:, None] * d); pr = np.array(prof, float); seg = np.minimum(F.min(1) // n, k - 2); dr, dz = np.diff(pr[:, 0])[seg], np.diff(pr[:, 1])[seg]
    if ((g * (rd * dz[:, None] - d * dr[:, None])).sum()) < 0: F = F[:, ::-1]
    return b.wear(V, F, slot, layer=False, hemmed=False, own=own, hard=hard, hem=None if hem is None else np.repeat(np.asarray(hem, float), n))


def disc(b, p, d, r, h, slot, own, n=20, bev=.25): return lathe(b, p, d, [(r, -.002), (r, h * (1 - bev)), (r * (1 - bev * h / r), h), (0, h)], slot, own, n)
def ball(b, p, r, slot, own, n=14): return lathe(b, np.asarray(p) - Z * r, Z, [(r * math.sin(i * math.pi / 8), r * (1 - math.cos(i * math.pi / 8))) for i in range(9)], slot, own, n, hard=False)


def hose(b, P, r, slot, own, n=10, ribs=0., turns=0, soft=3, W=None):
    """A round cord or a ribbed hose through the points P (smoothed)."""
    P = np.asarray(P, float); Q = np.concatenate([[2 * P[0] - P[1]], P, [2 * P[-1] - P[-2]]]); k = max(8, int(np.linalg.norm(np.diff(P, axis=0), axis=1).sum() / (.006 if ribs else .012))); R = []
    for t in np.linspace(0, len(P) - 1 - 1e-6, k): i = int(t); u = t - i; a, c, d, e = Q[i:i + 4]; R.append(.5 * (2 * c + (d - a) * u + (2 * a - 5 * c + 4 * d - e) * u * u + (3 * c - a - 3 * d + e) * u ** 3))
    rr = r * (1 + ribs * (np.arange(k) % 2)) if ribs else r; V, F = wd.tube(np.array(R), rr, n); return b.wear(V, F, slot, layer=False, hemmed=False, own=own, soft=soft)


def facets(b, V, P, slot, own, hem, w=.0026):
    """A cut stone: every flat face P (a list of corner numbers) is laid out on its own and gets a thin bright border, the way light sits
    on the edges of crystal. hem runs from 0 at the root to 1 at the tip."""
    V = np.asarray(V, float); hem = np.asarray(hem, float); mid = V.mean(0); A = []; F = []; H = []; Q = []
    for f in P:
        C = V[list(f)]; h = hem[list(f)]; k = len(C); n = sum(np.cross(C[j] - C[0], C[(j + 1) % k] - C[0]) for j in range(1, k - 1))
        if n @ (C.mean(0) - mid) < 0: C, h = C[::-1], h[::-1]
        o = len(A); a = np.roll(C, 1, 0) - C; z = np.roll(C, -1, 0) - C; la, lz = np.linalg.norm(a, axis=1), np.linalg.norm(z, axis=1); ea, ez = a / np.maximum(la, 1e-9)[:, None], z / np.maximum(lz, 1e-9)[:, None]; s = np.minimum(w / np.maximum(np.linalg.norm(np.cross(ea, ez), axis=1), .15), .40 * np.minimum(la, lz))
        A += list(C) + list(C + (ea + ez) * s[:, None]); H += list(h) * 2; Q += [.98] * k + [.50] * k; F += [(o + k, o + k + j, o + k + j + 1) for j in range(1, k - 1)]
        for j in range(k): j1 = (j + 1) % k; F += [(o + j, o + j1, o + k + j1), (o + j, o + k + j1, o + k + j)]
    p = b.wear(np.array(A), np.array(F), slot, layer=False, hemmed=False, own=own, hard=12., hem=np.array(H)); p.q = np.array(Q); return p


def shard(b, p, d, r, h, slot, own, seed=0, sides=6, sink=.16, flat=.8):
    """One cut crystal growing along d from p, slim and pointed, every face flat."""
    g = np.random.default_rng(seed); d = unit(np.asarray(d, float)); x = unit(np.cross(d, [.36, .48, .80])); a0 = g.uniform(0, 6.28); y = np.cross(d, x); n = sides; a = a0 + np.arange(n) * 2 * np.pi / n + g.uniform(-.22, .22, n); k = g.uniform(.78, 1.14, n); tilt = g.uniform(-.14, .12, n)
    ring = lambda z, q: [p + d * h * z[i] + (x * math.cos(a[i]) + y * math.sin(a[i]) * flat) * r * q * k[i] for i in range(n)]
    V = ring(np.full(n, -sink), .86) + ring(.60 + tilt, .92) + [p + d * h + (x * g.uniform(-.25, .25) + y * g.uniform(-.25, .25)) * r]; j = lambda i: (i + 1) % n
    facets(b, V, [(i, j(i), n + j(i), n + i) for i in range(n)] + [(n + i, n + j(i), 2 * n) for i in range(n)], slot, own, np.concatenate([np.zeros(n), np.full(n, .62), [1.]]), min(.0030, r * .20))


def cluster(b, p, d, size, slot, own, n=6, spread=.8, seed=0, slim=.17, fan=None):
    """A spray of crystals: the tallest in the middle; fan = a direction the spray is widest in."""
    g = np.random.default_rng(seed); d = unit(np.asarray(d, float)); x = unit(np.cross(d, [.36, .48, .80])) if fan is None else unit(np.asarray(fan, float) - d * (np.asarray(fan, float) @ d)); y = np.cross(d, x)
    for i in range(n):
        q = 0 if i == 0 else math.sqrt((i + .3) / n); a = i * 2.39996 + seed; o = x * math.cos(a) * q + y * math.sin(a) * q * (.45 if fan is not None else 1.); h = size * (1 - .55 * q) * g.uniform(.82, 1.15); shard(b, p + o * size * .26, unit(d + o * spread), h * slim * g.uniform(.85, 1.2) * (1 + .4 * q), h, slot, own, seed * 31 + i)


def fur(b, roots, length=.045, slot='fur', own=None, seed=1, width=.0065, droop=.5, wild=.45, per=1, soft=3, lock=.74, every=9):
    """Fur on (point, normal, down) triples: thin bent blades whose tips lean together in locks; every lock is round and has its own tone."""
    g = np.random.default_rng(seed); V = []; F = []; H = []; Ns = []; To = []; B = []
    for p, n, dn in roots:
        for _ in range(per): n1 = unit(n + g.normal(0, wild * .45, 3)); fl = unit(dn - n1 * (dn @ n1) + g.normal(0, wild * .6, 3) + 1e-6); B.append((p + g.normal(0, .004, 3), n, n1, fl, length * g.uniform(.6, 1.25), width * g.uniform(.7, 1.3)))
    P = np.array([k[0] for k in B]); lead = g.choice(len(P), max(1, len(P) // every), replace=False); near = lead[np.argmin(((P[:, None] - P[lead][None]) ** 2).sum(2), 1)]; shade = g.uniform(.74, 1.12, len(P)); at = lambda k, z: k[0] - k[1] * .003 + k[2] * k[4] * (z * (1 - droop * .55 * z)) + k[3] * k[4] * droop * z ** 1.5
    for i, k in enumerate(B):
        q, n, n1, fl, L, w = k; s = unit(np.cross(n1, fl)); o = len(V); c = B[near[i]]; To += [shade[near[i]] * g.uniform(.94, 1.06)] * 5; out = (q - c[0]) / .020; out = out / max(1., np.linalg.norm(out))
        for z, ww in ((0, .9), (.45, 1.), (1., 0)):
            m = lerp(at(k, z), at(c, z), lock * z ** 1.2)
            for sg in ((-1, 1) if ww else (0,)): V.append(m + s * w * ww * sg * .5); H.append(z); Ns.append(unit(n + n1 * .30 + out * .55))
        t = [(o, o + 1, o + 3), (o, o + 3, o + 2), (o + 2, o + 3, o + 4)]; up = np.cross(V[o + 3] - V[o + 2], V[o + 4] - V[o + 2]); F += t if up @ (n1 - fl) > 0 else [e[::-1] for e in t]
    V = np.array(V); F = np.array(F); W = b.weights(V[::1], F, own, soft) if own else None
    if W is None:
        W = np.zeros((len(V), len(b.names))); k = 5
        for i in range(0, len(V), k): f = b.F[b.bvh.find_nearest(Vector(V[i]))[2]]; W[i:i + k] = b.W[f].mean(0)
        W /= W.sum(1, keepdims=True)
    p = b.wear(V, F, slot, layer=False, hemmed=False, hem=np.array(H), W=W); p.fn = np.array(Ns); p.tone = np.array(To); return p


def furroll(b, P, r, slot='fur', own=None, seed=1, length=.055, dens=560, width=.0085, fall=(0, 0, -1.), out=None, soft=5, n=9, wild=.22, squash=1.):
    """A thick roll of fur along points: a lumpy body with tufts standing out of it that fall away from what lies behind (out = the free side)."""
    P = np.asarray(P, float); s = np.r_[0, np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))]; k = max(6, int(s[-1] / .022)); q = np.linspace(0, s[-1], k); C = np.stack([np.interp(q, s, P[:, c]) for c in range(3)], 1)
    for _ in range(2): C[1:-1] = (C[:-2] + 2 * C[1:-1] + C[2:]) / 4
    g = np.random.default_rng(seed); rr = r * (1 + .16 * np.sin(q * 90 + seed) + .10 * np.sin(q * 210 + 2 * seed)); V, F = wd.tube(C, rr, n); body = b.wear(V, F, slot, layer=False, hemmed=False, own=own, soft=soft, hem=np.full(len(V), .45)); body.tone = 1.
    T = unit(np.gradient(C, axis=0)); m = max(8, int(s[-1] * dens * 1.7)); width = width * .66; length = length * .92; roots = []; at = []
    while len(roots) < m:
        i = g.integers(k); c, t = C[i], T[i]; o = None if out is None else unit(np.asarray(out(c) if callable(out) else out, float)); d = g.normal(0, 1, 3); d = unit(d - t * (d @ t))
        if o is not None and d @ o < -.25: continue
        roots.append((c + t * g.uniform(-.011, .011) + d * rr[i] * .82, d, unit(np.asarray(fall, float) + d * .30))); at.append(i)
    t = fur(b, roots, length, slot, own, seed, width, .85, wild, soft=soft)
    if own is None: near = tree((V, F)); t.W = np.repeat(np.array([body.W[F[near.find_nearest(Vector(p))[2]]].mean(0) for p, _, _ in roots]), 5, 0)
    return t


def dart(b, p, d, r, h, slot, own, seed=0, sides=6, flat=.60, belly=.40):
    """A free crystal with a point at both ends, its belly nearer the lower one; every face flat."""
    g = np.random.default_rng(seed); d = unit(np.asarray(d, float)); x = unit(np.cross(d, [.36, .48, .80])); y = np.cross(d, x); a = g.uniform(0, 6.28) + np.arange(sides) * 2 * np.pi / sides + g.uniform(-.20, .20, sides); k = g.uniform(.80, 1.12, sides); z = belly + g.uniform(-.07, .07, sides); n = sides
    V = np.array([p + d * h * (z[i] - .5) + (x * math.cos(a[i]) + y * math.sin(a[i]) * flat) * r * k[i] for i in range(n)] + [p - d * h * .5, p + d * h * .5]); facets(b, V, [(i, (i + 1) % n, n + 1) for i in range(n)] + [((i + 1) % n, i, n) for i in range(n)], slot, own, np.concatenate([np.full(n, .35), [.75, 1.]]), min(.0028, r * .22))


def rupture(b, pl, pts, w=.016, slot='glow', dark=None, seed=0, zig=.42, taper=.75):
    """A broken seam: a jagged, uneven lit wound along points (u, v) of a plate, lying in a dark groove."""
    r = np.random.default_rng(seed); o = np.array(pts[len(pts) // 2], float); su = max(1e-4, np.linalg.norm(pl.ch.at(o[0] + 1, o[1]) - pl.ch.at(o[0] - 1, o[1])) / 2); M = np.array([su, 1.]); Q = np.asarray(pts, float) * M; s = np.r_[0, np.cumsum(np.linalg.norm(np.diff(Q, axis=0), axis=1))]; k = [0.]
    while k[-1] < s[-1] - .010: k.append(k[-1] + r.uniform(.009, .030))
    k = np.array(k[:-1] + [s[-1]]) if len(k) > 1 else np.array([0, s[-1]]); C = np.stack([np.interp(k, s, Q[:, c]) for c in (0, 1)], 1); t = unit(np.gradient(C, axis=0)); e = np.stack([-t[:, 1], t[:, 0]], 1); j = r.normal(0, .8, len(C)); j[[0, -1]] = 0; C = (C + e * (j * w * zig)[:, None]) / M; q = np.linspace(0, 1, len(C)); f = r.uniform(.40, 1.35, len(C)); f[0] = .8
    width = lambda z: w * np.interp(z, q, f) * (1 - taper * np.asarray(z)) + .0012; run = path_on(pl, C, .006)
    if dark: strip(b, run, lambda z: width(z) * 1.35 + .0050, dark, pl.own, lift=.0004)
    strip(b, run, width, slot, pl.own)


def roots_on(ch, u, v, n, l=.004, down=None, seed=3):
    """Random places on a skin between u[0]..u[1] and v[0]..v[1] (sides may be functions of the way along, 0..1)."""
    g = np.random.default_rng(seed); r = []
    for i in range(n): a = g.random(); t = g.random(); U = lerp(u[0], u[1], a); q = lerp(call(v[0])(a), call(v[1])(a), t); no = ch.nrm(U, q); r.append((ch.at(U, q) + no * l, no, -Z if down is None else np.asarray(down, float)))
    return r


def tear(V, nu, nv, seed=1, deep=.35, notch=5, low=0.):
    """Makes the lower edge of a hanging sheet (rows from top to hem) ragged: every column ends somewhere else, some much higher."""
    g = np.random.default_rng(seed); x = np.linspace(0, 1, nu); k = sum(np.interp(x, np.sort(np.r_[0, g.random(m), 1]), g.random(m + 2)) * a for m, a in ((notch, .55), (notch * 3, .3), (notch * 8, .15))); k = (k - k.min()) / np.ptp(k); L = 1 - deep * k ** 1.6; V = V.reshape(nv, nu, 3).copy(); t = np.linspace(0, 1, nv)[:, None]; s = t * lerp(1, L[None], np.clip((t - low) / (1 - low), 0, 1)); O = V.copy()
    for j in range(nu):
        for c in range(3): V[:, j, c] = np.interp(s[:, j], t[:, 0], O[:, j, c])
    return V.reshape(-1, 3)


def sheet(b, top, length, slot, width=1., nv=30, seed=1, deep=.35, notch=5, flare=.15, wave_=.008, folds=4., pin=2, frames=26, own=None, soft=8, out=None, gap=.008, stiff=12, bend=.4, lean=None):
    """A torn cloth that hangs from the points top (left to right along the edge it is sewn to) and falls over what is worn."""
    top = np.asarray(top, float); nu = len(top); mid = top.mean(0); out = np.array([0, -1., 0]) if out is None else np.asarray(out, float); out = out if out.ndim > 1 else np.tile(out, (nu, 1)); q = np.linspace(0, 1, nv)[:, None, None]; x = np.linspace(-1, 1, nu); L = np.asarray(length) * np.ones(nu)
    V = top[None] - Z * q * L[None, :, None] + (top - mid)[None] * [1, 1, 0] * q * flare + out[None] * (wave_ * np.sin(x * folds * 3.1 + seed)[None, :, None] * np.minimum(1, q * 3) + .012 * q); V = tear(V.reshape(-1, 3), nu, nv, seed, deep, notch); F = np.array([(i * nu + j, i * nu + j + 1, (i + 1) * nu + j + 1, (i + 1) * nu + j) for i in range(nv - 1) for j in range(nu - 1)])
    if (normals(V, F) * np.tile(out, (nv, 1))).sum() < 0: F = F[:, ::-1]
    V = b.clear(V, gap + .004)
    if frames: pn = (np.arange(len(V)) // nu < pin).astype(float); V = b.drape(V, F, pn, frames, stiff, bend, .3, gap); V = b.clear(V, gap * .8)
    return b.wear(V, F, slot, layer=False, soft=soft, own=own)


def strap(b, pts, trees, w=.03, slot='leather2', own=None, thick=.004, lift=.001, inward=None, step=.012, soft=2):
    """A leather strap through points, pressed onto what lies under it (rays go inwards along the given directions)."""
    P = np.asarray(pts, float); n = max(6, int(np.linalg.norm(np.diff(P, axis=0), axis=1).sum() / step)); s = np.r_[0, np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))]; q = np.linspace(0, s[-1], n); C = np.stack([np.interp(q, s, P[:, c]) for c in range(3)], 1); I = np.asarray(inward, float); I = np.tile(I, (len(P), 1)) if I.ndim == 1 else I; I = unit(np.stack([np.interp(q, s, I[:, c]) for c in range(3)], 1)); r = []
    H = np.zeros(n)
    for i in range(n):
        best = None
        for t in trees:
            h = t.ray_cast(Vector(C[i] - I[i] * .12), Vector(I[i]), .24)[3]
            if h is not None: best = h if best is None else min(best, h)
        H[i] = np.nan if best is None else best - .12
    ok = ~np.isnan(H)
    if ok.sum() < 3: return None
    H = np.interp(np.arange(n), np.nonzero(ok)[0], H[ok]); Q = np.pad(H, 2, mode='edge'); H = np.minimum(H, np.convolve(Q, [.15, .2, .3, .2, .15], 'valid')); D = C + I * H[:, None]; T = unit(np.gradient(D, axis=0)); N = unit(-I + T * (I * T).sum(1, keepdims=True)); S = np.cross(N, T); e = min(.004, w * .2); V = np.concatenate([D + S * a + N * (lift + z) for a, z in ((-w / 2, 0), (-w / 2, thick * .6), (-w / 2 + e, thick), (0, thick * 1.1), (w / 2 - e, thick), (w / 2, thick * .6), (w / 2, 0))]); m = 7
    F = np.array([(j * n + i, j * n + i + 1, (j + 1) * n + i + 1, (j + 1) * n + i) for j in range(m - 1) for i in range(n - 1)]); F = F if (normals(V, F)[3 * n:4 * n] * N).sum() > 0 else F[:, ::-1]; b.wear(V, F, slot, layer=False, hemmed=False, own=own, soft=soft); return D + N * (lift + thick), N, T


def buckle_on(b, s, k, slot='metal', own=None, w=.030, h=.034):
    """A buckle on a strap at the share k of its length."""
    P, N, T = s; i = int(k * (len(P) - 1)); b.wear(*wd.buckle(P[i], N[i], unit(np.cross(T[i], N[i])), w, h, .0045), slot, layer=False, hemmed=False, own=own)


def bag(b, p, out, size, slot='leather', metal='metal', own='pelvis'):
    out = unit(np.asarray(out, float) * [1, 1, 0]); ax = [np.cross(Z, out), Z, out]; w, h, d = size; c = p + out * (d / 2 - .004); r = min(w, h, d); b.wear(*wd.rbox(c, ax, (w, h, d), r * .30, 6), slot, layer=False, hemmed=False, own=own); b.wear(*wd.rbox(c + Z * h * .24 + out * .004, ax, (w * 1.05, h * .56, d * 1.05), r * .28, 6), slot, layer=False, hemmed=False, own=own); b.wear(*wd.stud(c + out * (d / 2 + .004) + Z * h * .05, out, .0065), metal, layer=False, hemmed=False, own=own)


# ---------------------------------------------------------------- a studio to look at the work

KIND = dict(ice=(.9, .5), rime=(.9, .5), steel=(.95, .36), trim=(1., .30), metal=(1., .30), leather=(0, .55), leather2=(0, .5), cloth=(0, .92), cloth2=(0, .92), denim=(0, .9), linen=(0, .9), coat=(0, .62), fur=(0, .95), mail=(.9, .45), stone=(.35, .62), dark=(.6, .45), rubber=(0, .5))


def colour(slot):
    h = slot.split('#')[1] if '#' in slot else '808080'; c = np.array([int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]); return tuple(np.where(c < .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4))


def paint(slot, glow=5.):
    k = slot.split('#')[0].rstrip('0123456789') if slot.split('#')[0] not in KIND else slot.split('#')[0]; m = bpy.data.materials.new(slot); m.use_nodes = True; t = m.node_tree; n = t.nodes; bs = n['Principled BSDF']; c = colour(slot); at = n.new('ShaderNodeVertexColor'); at.layer_name = 'c'; sp = n.new('ShaderNodeSeparateColor'); t.links.new(at.outputs[0], sp.inputs[0])
    if k == 'glow': bs.inputs['Base Color'].default_value = (*c, 1); bs.inputs['Emission Color'].default_value = (*c, 1); bs.inputs['Emission Strength'].default_value = glow; return m
    if k in ('crystal', 'float'):
        bs.inputs['Base Color'].default_value = (*c, 1); bs.inputs['Roughness'].default_value = .08; bs.inputs['Emission Color'].default_value = (*c, 1); mp = n.new('ShaderNodeMapRange'); mp.inputs[3].default_value = .85; mp.inputs[4].default_value = .10; t.links.new(sp.outputs[2], mp.inputs[0]); t.links.new(mp.outputs[0], bs.inputs['Emission Strength']); bs.inputs['Coat Weight'].default_value = 1; return m
    me, ro = KIND.get(k, (0, .7)); tc = n.new('ShaderNodeTexCoord'); no = n.new('ShaderNodeTexNoise'); no.inputs['Scale'].default_value = 22 if me else 60; no.inputs['Detail'].default_value = 8; t.links.new(tc.outputs['Object'], no.inputs['Vector']); mx = n.new('ShaderNodeMath'); mx.operation = 'MULTIPLY_ADD'; mx.inputs[1].default_value = 1.1; mx.inputs[2].default_value = .45; t.links.new(no.outputs[0], mx.inputs[0])
    ed = n.new('ShaderNodeMapRange'); ed.inputs[1].default_value = .52; ed.inputs[2].default_value = .85; ed.inputs[3].default_value = 1; ed.inputs[4].default_value = 2.6 if me else 1.5; t.links.new(sp.outputs[1], ed.inputs[0]); m2 = n.new('ShaderNodeMath'); m2.operation = 'MULTIPLY'; t.links.new(mx.outputs[0], m2.inputs[0]); t.links.new(ed.outputs[0], m2.inputs[1]); m3 = n.new('ShaderNodeMath'); m3.operation = 'MULTIPLY'; t.links.new(m2.outputs[0], m3.inputs[0]); t.links.new(sp.outputs[0], m3.inputs[1])
    v = n.new('ShaderNodeVectorMath'); v.operation = 'SCALE'; v.inputs[0].default_value = c; t.links.new(m3.outputs[0], v.inputs['Scale']); t.links.new(v.outputs[0], bs.inputs['Base Color']); bs.inputs['Metallic'].default_value = me; rr = n.new('ShaderNodeMath'); rr.operation = 'MULTIPLY_ADD'; rr.inputs[1].default_value = .35; rr.inputs[2].default_value = ro - .15; t.links.new(no.outputs[0], rr.inputs[0]); t.links.new(rr.outputs[0], bs.inputs['Roughness'])
    bu = n.new('ShaderNodeBump'); bu.inputs['Strength'].default_value = .12 if me else .25; bu.inputs['Distance'].default_value = .004; t.links.new(no.outputs[0], bu.inputs['Height']); t.links.new(bu.outputs[0], bs.inputs['Normal'])
    if k == 'fur': t.links.new(sp.outputs[2], m3.inputs[1]); m3.operation = 'MULTIPLY_ADD'; m3.inputs[2].default_value = .25
    return m


def studio(s, path, views=((0, 0), (150, 0)), size=(1500, 1350), zoom=2.12, look=.96, spp=40, threads=8, tint=(.20, .12, .08)):
    """Front and back side by side, mirrored so left and right are as in the game."""
    sc = bpy.context.scene
    for o in list(bpy.data.objects): bpy.data.objects.remove(o, do_unlink=True)
    mats = {}; ms = []

    def put(V, F, N, C, slot, col=None):
        V = V * [-1, 1, 1]; me = bpy.data.meshes.new('m'); me.from_pydata(V.tolist(), [], F[:, ::-1].tolist()); me.update(); me.polygons.foreach_set('use_smooth', [True] * len(F)); a = me.color_attributes.new('c', 'FLOAT_COLOR', 'POINT'); a.data.foreach_set('color', np.concatenate([C, np.ones((len(C), 1))], 1).ravel())
        if N is not None: me.normals_split_custom_set_from_vertices((N * [-1, 1, 1]).tolist())
        if slot not in mats: mats[slot] = paint(slot)
        me.materials.append(mats[slot]); ms.append(me)
    for p in s.P: put(p.sV, p.sF, p.sN, p.sC, p.slot)
    f = s.oF[~getattr(s, 'cov', np.zeros(len(s.oV), bool))[s.oF].all(1)]
    if len(f): u, i = np.unique(f, return_inverse=True); put(s.pV[u], i.reshape(-1, 3), None, np.tile([1., .5, 1.], (len(u), 1)), 'linen#8a5a40')
    n = len(views); gap = zoom * size[0] / size[1] / n
    for i, (a, z) in enumerate(views):
        for me in ms: o = bpy.data.objects.new('o', me); sc.collection.objects.link(o); o.rotation_euler = (0, 0, math.radians(a)); o.location = ((i - (n - 1) / 2) * gap, 0, z)
    fl = bpy.data.meshes.new('f'); fl.from_pydata([(-9, -9, -.015), (9, -9, -.015), (9, 9, -.015), (-9, 9, -.015)], [], [(0, 1, 2, 3)]); o = bpy.data.objects.new('f', fl); sc.collection.objects.link(o); m = bpy.data.materials.new('fl'); m.use_nodes = True; m.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (.12, .12, .125, 1); fl.materials.append(m)
    wo = bpy.data.worlds.new('w'); sc.world = wo; wo.use_nodes = True; wo.node_tree.nodes['Background'].inputs[0].default_value = (.17, .175, .185, 1); wo.node_tree.nodes['Background'].inputs[1].default_value = 1.
    for loc, e, sz in (((-2.6, -3.2, 3.6), 190, 1.6), ((3.4, -2.2, 2.2), 70, 2.2), ((-2.5, 3.2, 3.0), 170, 1.2), ((2.8, 3.0, 2.6), 130, 1.2)):
        l = bpy.data.lights.new('l', 'AREA'); l.energy = e; l.size = sz; q = bpy.data.objects.new('l', l); q.location = loc; q.rotation_euler = (Vector((0, 0, 1.1)) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler(); sc.collection.objects.link(q)
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.type = 'ORTHO'; cam.data.ortho_scale = zoom * max(1, size[0] / size[1]); cam.location = (0, -6, look + .35); cam.rotation_euler = (Vector((0, 0, look)) - cam.location).to_track_quat('-Z', 'Y').to_euler()
    sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = spp; sc.cycles.use_denoising = True; sc.render.threads_mode = 'FIXED'; sc.render.threads = threads; sc.cycles.max_bounces = 4; sc.render.resolution_x, sc.render.resolution_y = size; sc.view_settings.view_transform = 'Standard'; sc.render.image_settings.file_format = 'JPEG'; sc.render.image_settings.quality = 90; sc.render.filepath = path; bpy.ops.render.render(write_still=True)
