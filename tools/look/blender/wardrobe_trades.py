"""Look Revamp tailor, second pass: clothes that show a trade, real folds, and three levels of detail that keep the outline.

blender --background --factory-startup --python wardrobe_trades.py -- <file.body> <out folder> <preview folder or -> <key> <outfit> [<outfit> ...]

It builds on wardrobe.py (same bodies, same cutting and draping, same LKW3 file) and changes three things:
1. Folds: deeper gathers at elbow, knee, armpit, crotch and above the belt, so a sleeve is no longer a tube.
2. Trades: a smith's bib apron with straps, a courier's big bag, a gardener (new outfit: sun hat on the back, trowel, shears),
   a scholar's mantle with crystal pins and a chain, a guard's sash, and one small crystal pin on everybody else.
3. Levels: near (at most 9,000 triangles), thin (at most 1,600) and far (at most 700). The thin levels keep every piece that
   tells the trade from far away (hat, hair, hood, bag, apron, tool, mantle, sash) and drop buckles, studs and laces.
   A block TELL at the end of the file says how many triangles each of those pieces has in every level, and the size of
   every level, so a test can prove that nothing of the outline was lost.
All shapes here are original work made by this script; no outside model is used.
"""
import bpy, bmesh, math, os, struct, sys, time
import numpy as np
from mathutils import Vector
from mathutils.kdtree import KDTree

sys.path.append(os.path.dirname(os.path.abspath(__file__)))
import wardrobe as wd
import undercloth
from wardrobe import unit, tris, edges, smooth, normals, tree, keep, tube, pack, rbox, UP

ARGS = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
LEVELS = (9000, 1600, 700)

# ---------------------------------------------------------------- which pieces tell the trade


def _label(name, label):
    f = getattr(wd, name)

    def g(b, *a, **k):
        old = getattr(b, 'tell_now', None)
        if old is None: b.tell_now = label
        try: return f(b, *a, **k)
        finally: b.tell_now = old
    g.__name__ = name; setattr(wd, name, g); return g


for _n, _l in (('hat', 'hat'), ('hair', 'hair'), ('shell', 'hood'), ('satchel', 'bag'), ('hammer', 'tool'), ('tongs', 'tool'), ('rope', 'tool'), ('lantern', 'tool'), ('book', 'tool'),
               ('scarf', 'scarf'), ('sash', 'sash'), ('panel', 'apron'), ('mantle', 'mantle'), ('fringe', 'mantle'), ('cape', 'cape'), ('pads', 'pads'), ('facecloth', 'hood')):
    _label(_n, _l)


def told(label):
    """Marks everything a function wears as one telling piece."""
    def deco(f):
        def g(b, *a, **k):
            old = getattr(b, 'tell_now', None); b.tell_now = label
            try: return f(b, *a, **k)
            finally: b.tell_now = old
        return g
    return deco

# ---------------------------------------------------------------- folds


def fold(b, V, F, amp=.004, seed=3, where=('arm', 'leg')):
    """Gathers where cloth is pressed together: across elbow and knee, at wrist and boot, out of the armpit and the crotch, above the belt."""
    if not amp: return V
    N = normals(V, F); d = np.zeros(len(V)); hip = b.J['pelvis'][2]; w = wd.wave(V, 26, seed); w2 = wd.wave(V, 9, seed + 3)
    for sd in 'lr':
        for kind, lim in (('arm', .15), ('leg', .19)):
            if kind not in where: continue
            t, r = (b.arm if kind == 'arm' else b.leg)(V, sd); near = r < lim
            m = np.exp(-((t - 1.0) / .30) ** 2) + .85 * np.exp(-((t - 1.74) / .20) ** 2) + .40 * np.exp(-((t - .25) / .2) ** 2)
            d += near * m * 1.7 * (np.abs(np.sin(t * 15 + w * 2.2 + w2 * 1.4)) ** 1.3 - .5)
            # long drag lines between the joints, turning round the limb
            d += near * .55 * np.exp(-((t - .58) / .26) ** 2) * np.sin(t * 7 + w2 * 3.0 + w)
        if 'arm' in where:
            a = b.J['upperarm_' + sd] + np.array([0, 0, -.075]); q = V - a; dist = np.linalg.norm(q, axis=1); ang = np.arctan2(q[:, 2], q[:, 0] * np.sign(a[0]) + 1e-6)
            d += 1.25 * np.exp(-(dist / .12) ** 2) * (np.abs(np.sin(ang * 4.5 + w * 1.4)) ** 1.4 - .45)
        if 'leg' in where:
            a = b.J['thigh_' + sd]; q = V - a; dist = np.linalg.norm(q, axis=1); ang = np.arctan2(q[:, 2], q[:, 0] * np.sign(a[0]) + 1e-6)
            d += .9 * (V[:, 0] * np.sign(a[0]) > 0) * np.exp(-(dist / .15) ** 2) * (np.abs(np.sin(ang * 5 + w * 1.5)) ** 1.4 - .45)
    if 'arm' in where:
        trunk = np.minimum(b.arm(V, 'l')[1], b.arm(V, 'r')[1]) > .10; z = V[:, 2]
        d += trunk * 1.15 * np.exp(-((z - hip - .105) / .065) ** 2) * (np.abs(np.sin(z * 62 + w * 2.4 + w2)) ** 1.4 - .45)
    return V + N * (d * amp)[:, None]


wd.fold = fold

# ---------------------------------------------------------------- the body with tells and three levels


class Town(wd.Body):
    tell_now = None

    def __init__(s, path): super().__init__(path); s.meta = {}; s.by = {}; s.told = []

    def wear(s, V, F, slot, **k):
        n = len(s.out.get(slot, [])); base = len(tris(np.asarray(F))); super().wear(V, F, slot, **k)
        s.meta[slot, n] = dict(tell=s.tell_now, base=base)
        if s.tell_now: s.by.setdefault(s.tell_now, []).append((np.asarray(V, float), tris(np.asarray(F)))); s.told.append((s.tell_now, slot, s.can(np.asarray(V, float))))

    def save(s, path, levels=LEVELS):
        """Bakes shade and edges on the full cloth, thins it for each level, hides covered skin and writes the file."""
        t0 = time.time(); every = [(v, f) for l in s.out.values() for v, f, *_ in l]; allb = tree((s.V, s.F), *every); garb = tree(*every); slots = list(s.out); assert len(slots) <= 10, slots
        k = np.arange(28) + .5; ph = np.arccos(1 - k / 28); th = np.pi * (1 + 5 ** .5) * k; H = np.stack([np.cos(th) * np.sin(ph), np.sin(th) * np.sin(ph), np.cos(ph)], 1); pieces = []
        ws = lambda t: struct.pack('<i', len(t)) + t.encode(); buf = bytearray(b'LKW3'); buf += struct.pack('<3f', *s.can(wd.skull(s)[0][None])[0]) + struct.pack('<i', len(s.names)) + b''.join(ws(b) for b in s.names) + struct.pack('<i', len(slots)) + b''.join(ws(b) for b in slots) + struct.pack('<i', len(levels))
        for si, slot in enumerate(slots):
            for pi, (V, F, hem, own, soft, num) in enumerate(s.out[slot]):
                N = normals(V, F); E = edges(F); ao = np.empty(len(V)); up = np.where(np.abs(N[:, 2:3]) < .9, [[0., 0., 1.]], [[1., 0., 0.]]); X = unit(np.cross(up, N)); Y = np.cross(N, X)
                for i in range(len(V)):
                    D = H[:, :1] * X[i] + H[:, 1:2] * Y[i] + H[:, 2:] * N[i]; p = Vector(V[i] + N[i] * .003); h = 0.
                    for d in D:
                        q = allb.ray_cast(p, Vector(d), .28)[3]
                        if q is not None: h += 1 - q / .28 * .75
                    ao[i] = 1 - h / 28
                ao = smooth(ao[:, None], E, 2)[:, 0]; cur = ((V - smooth(V, E, 3)) * N).sum(1); W = s.weights(V, F, own, soft); m = s.meta.get((slot, pi), {}); base = min(m.get('base', len(F)), len(F))
                C = np.stack([np.clip(ao * 1.12, 0, 1), np.clip(.5 + cur * 90, 0, 1), np.full(len(V), (si * 25 + round(num * 24)) / 255), hem], 1); T0 = F[:base]; ar = .5 * np.linalg.norm(np.cross(V[T0[:, 1]] - V[T0[:, 0]], V[T0[:, 2]] - V[T0[:, 0]]), axis=1).sum()
                pieces.append(dict(V=V, N=N, C=C, W=W, F=F, si=si, tell=m.get('tell'), base=base, hard=own is not None, size=float(np.ptp(V, 0).max()), area=float(ar)))
        total = sum(len(p['F']) for p in pieces); s.show = []; s.stats = dict(full=total)

        def solve(f, target):
            lo, hi = 0., 1e9
            for _ in range(60):
                mid = (lo + hi) / 2
                if f(mid).sum() > target: hi = mid
                else: lo = mid
            return f(lo)

        def thinned(p, V, F, want, hull=False):
            """One piece with about so many triangles, and for each new point the old point whose shade and weights it takes."""
            N = p['N']
            if hull:
                bm = bmesh.new(); vs = [bm.verts.new(v) for v in V]; r = bmesh.ops.convex_hull(bm, input=vs); bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS'); bmesh.ops.triangulate(bm, faces=bm.faces[:]); bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
                me = bpy.data.meshes.new('h'); bm.to_mesh(me); bm.free(); V2, F2 = wd.arrays(me); bpy.data.meshes.remove(me); F2 = tris(F2); c = V2.mean(0); fn = np.cross(V2[F2[:, 1]] - V2[F2[:, 0]], V2[F2[:, 2]] - V2[F2[:, 0]])
                if (fn * (V2[F2].mean(1) - c)).sum() < 0: F2 = F2[:, ::-1]
                if len(F2) > want * 1.3: V2, F2 = wd.dec(V2, F2, max(want / len(F2), 8 / len(F2)))
                kd = KDTree(len(p['V'])); [kd.insert(q, i) for i, q in enumerate(p['V'].tolist())]; kd.balance(); at = np.array([kd.find(q)[1] for q in V2.tolist()], int); return V2, F2, unit(V2 - c) * .6 + normals(V2, F2) * .4, at
            if want >= len(F) * .97 or len(F) <= 40: u = np.unique(F); new = np.zeros(len(V), int); new[u] = np.arange(len(u)); return V[u], new[F], N[u], u
            u = np.unique(F); new = np.zeros(len(V), int); new[u] = np.arange(len(u)); Vs, Fs = V[u], new[F]; v, f = wd.dec(Vs, Fs, max(want / len(Fs), 12 / len(Fs)))
            if not len(f): return Vs, Fs, N[u], u
            kd = KDTree(len(Vs)); [kd.insert(q, i) for i, q in enumerate(Vs.tolist())]; kd.balance(); fn = normals(v, f); at = np.empty(len(v), int); Ns = N[u]
            for i, q in enumerate(v.tolist()):
                near = kd.find_n(q, 4); at[i] = max(near, key=lambda z: Ns[z[1]] @ fn[i] - z[2] * 40)[1]
            return v, f, Ns[at], u[at]

        s.kept = []; heavy = dict(hat=4.5, bag=2.6, tool=2.6, pads=2., hair=.4)
        for li, target in enumerate(levels):
            goal = float(target)
            for attempt in range(6):
                if li == 0:
                    n = np.array([len(p['F']) for p in pieces], float); kk = np.array([heavy.get(p['tell'], 2.6 if p['hard'] and p['size'] < .32 else 1.) for p in pieces]); want = solve(lambda l: np.maximum(np.minimum(n, n * l * kk), np.minimum(n, 12)), goal); use = list(range(len(pieces))); faces = [p['F'] for p in pieces]
                else:
                    # Far away only what shapes the outline stays: big pieces and the pieces that tell the trade. Hems lose their turned edge.
                    use = [i for i, p in enumerate(pieces) if p['tell'] or p['size'] >= .12]; faces = [pieces[i]['F'][:pieces[i]['base']] for i in use]
                    n = np.array([len(f) for f in faces], float); a = np.array([pieces[i]['area'] * (3. if pieces[i]['tell'] in ('hat', 'bag') else 1.) for i in use]); fl = np.array([(22 if li == 1 else 12) if pieces[i]['tell'] else (36 if li == 1 else 20) for i in use], float)
                    want = solve(lambda l: np.minimum(n, np.maximum(l * a, fl)), goal * .97)
                PV = []; PN = []; PC = []; PW = []; PF = []; o = 0; row = {}; show = []
                for j, i in enumerate(use):
                    p = pieces[i]; F = faces[j] if li else p['F']; v, f, nn, at = thinned(p, p['V'], F, int(want[j]), hull=li > 0 and p['tell'] == 'tool')
                    PV.append(v); PN.append(nn); PC.append(p['C'][at]); PW.append(p['W'][at]); PF.append(f + o); o += len(v)
                    if p['tell']: row[p['tell']] = row.get(p['tell'], 0) + len(f)
                    if not li: show.append((slots[p['si']], v, f))
                got = sum(len(f) for f in PF)
                if got <= target: break
                goal *= target / got * .96
            if not li: s.show = show
            V, N, C, W, F = (np.concatenate(a) for a in (PV, PN, PC, PW, PF)); top = np.argsort(-W, 1)[:, :4]; w = np.take_along_axis(W, top, 1); w /= w.sum(1, keepdims=True); q = np.floor(w * 255 + .5).astype(int); q[:, 0] += 255 - q.sum(1)
            if s.mir != s.turn: F = F[:, ::-1]
            assert len(V) < 65536, len(V); a = np.zeros(len(V), dtype=[('p', '<f4', 3), ('n', 'i1', 4), ('c', 'u1', 4), ('i', 'u1', 4), ('w', 'u1', 4)]); a['p'] = s.can(V); a['n'][:, :3] = np.round(s.can(N) * 127); a['c'] = np.round(C * 255); a['i'] = top; a['w'] = q
            buf += struct.pack('<ii', len(V), len(F)) + a.tobytes() + F.astype('<u2').tobytes(); s.stats['level %d' % li] = len(F); s.kept.append(row)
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
        open(path, 'wb').write(buf); print('SAVED', os.path.basename(path), slots, s.stats, 'tells', s.kept, 'kb', len(buf) // 1024, 'bake %.0f s' % (time.time() - t0))


def stamp(path, told):
    """Adds the block TELL to a finished file: for every level its triangles and its box, and the triangles of every telling piece
    as they are in the file after hidden cloth was cut away. told = (label, slot name, points in the file's own space) per piece."""
    b = open(path, 'rb').read(); o = 16; slots = []
    for k in range(2):
        n = struct.unpack_from('<i', b, o)[0]; o += 4
        for _ in range(n): l = struct.unpack_from('<i', b, o)[0]; k and slots.append(b[o + 4:o + 4 + l].decode()); o += 4 + l
    levels = struct.unpack_from('<i', b, o)[0]; o += 4; rows = []; names = sorted({t[0] for t in told}); trees = []
    for label, slot, P in told:
        kd = KDTree(len(P)); [kd.insert(q, i) for i, q in enumerate(P.tolist())]; kd.balance(); trees.append((names.index(label), slots.index(slot), kd))
    for _ in range(levels):
        nv, nf = struct.unpack_from('<2i', b, o); o += 8; raw = np.frombuffer(b, np.uint8, nv * 28, o).reshape(nv, 28); P = raw[:, :12].copy().view('<f4').reshape(nv, 3).astype(float); o += nv * 28; T = np.frombuffer(b, '<u2', nf * 3, o).reshape(nf, 3).astype(int); o += nf * 6
        slot = ((raw[:, 18].astype(int) + .5) / 25).astype(int)[T[:, 0]]; C = P[T].mean(1); count = np.zeros(len(names), int)
        for i in range(nf):
            best = None
            for label, sl, kd in trees:
                if sl != slot[i]: continue
                d = kd.find(C[i].tolist())[2]
                if d < .035 and (best is None or d < best[0]): best = (d, label)
            if best: count[best[1]] += 1
        rows.append((nf, P.min(0), P.max(0), count))
    ws = lambda t: struct.pack('<i', len(t)) + t.encode(); out = b'TELL' + struct.pack('<i', levels)
    for nf, lo, hi, _ in rows: out += struct.pack('<i6f', nf, *lo, *hi)
    out += struct.pack('<i', len(names))
    for j, n in enumerate(names): out += ws(n) + b''.join(struct.pack('<i', int(r[3][j])) for r in rows)
    open(path, 'wb').write(b + out); print('STAMPED', os.path.basename(path), [r[0] for r in rows], {n: [int(r[3][j]) for r in rows] for j, n in enumerate(names)}, 'kb', (len(b) + len(out)) // 1024)

# ---------------------------------------------------------------- small pieces of the trades


def front(b, x, z, extra=(), side=-1):
    """The outermost worn surface at x, z seen from the front, also over pieces that are not a layer."""
    old = b.layers; b.layers = old + [tree(m) for m in extra]
    try: return b.on(x, z, side)
    finally: b.layers = old


def over(b, x, y, extra=()):
    """The highest worn point under a spot above the shoulders."""
    best = None
    for t in [b.bvh] + b.layers + [tree(m) for m in extra]:
        h = t.ray_cast(Vector((x, y, b.J['neck_01'][2] + .045)), Vector((0, 0, -1)), .5)[0]
        if h is not None and (best is None or h[2] > best[2]): best = np.array(h)
    return best


def pin(b, x, z, size=.012, bone='spine_03', extra=(), side=-1):
    """A small cut crystal in a brass ring, pinned to whatever is worn there."""
    h = front(b, x, z, extra, side)
    if h is None: return None
    p, n = h; old = b.tell_now; b.tell_now = None; up = unit(UP - n * n[2]); wd.crystal(b, 'crystal', p + n * size * .55, n, up, size, bone); b.tell_now = old; return p + n * size * .5


def straps(b, slot, x, z0, extra=(), r=.0075):
    """Two straps from the corners of a bib over the shoulders to the back."""
    for sx in (-1, 1):
        P = []
        xt = max(.092, x - .03)
        for z in np.linspace(z0, z0 + .13, 4):
            h = front(b, sx * (x + (xt - x) * (z - z0) / .13), z, extra)
            if h is not None: P.append(h[0] + h[1] * (r + .002))
        t = over(b, sx * xt, b.cy)
        if t is not None: P.append(t + UP * (r + .002))
        for z in (z0 + .12, z0 + .02):
            h = front(b, sx * (xt - .012), z, extra, 1)
            if h is not None: P.append(h[0] + h[1] * (r + .002))
        if len(P) >= 4: P = np.array(P); P = np.array([P[0]] + [(P[i - 1] + 2 * P[i] + P[i + 1]) / 4 for i in range(1, len(P) - 1)] + [P[-1]]); b.wear(*tube(P, r, 6), slot, layer=False, hemmed=False, soft=3)


def pocket(b, slot, x, z, w, h, extra=(), bone='spine_01'):
    q = front(b, x, z, extra)
    if q is None: return
    p, n = q; n = unit(n * [1, 1, 0]); side = np.cross(UP, n); b.wear(*rbox(p + n * .004, [side, UP, n], (w, h, .012), .004, 4), slot, layer=False, hemmed=False, own=bone); b.wear(*wd.stud(p + n * .012 + UP * h * .30, n, .006), 'metal', layer=False, hemmed=False, own=bone)


def rolls(b, slot, t=1.10):
    """Sleeves rolled up: a thick ring of cloth just under the elbow."""
    for sd in 'lr':
        p, d = b.along(('upperarm_' + sd, 'lowerarm_' + sd, 'hand_' + sd), t)
        for k, (w, th) in enumerate(((.050, .008), (.034, .012))): V, F, _, _ = wd.ring(b, [b.bvh] + b.layers, p - d * .008 * k, d, w, th, n=44, reach=.16, wob=.003); b.wear(V, F, slot, layer=False, hemmed=False, soft=2)


@told('tool')
def trowel(b, B, a, wood='leather', metal='metal'):
    i, p, out, side = wd.at_belt(*B, a); dn = unit(-UP + out * .12); h = p + out * .022
    wd.fix(b, tube([h + UP * .115, h + UP * .06, h + UP * .012], [.012, .0105, .009], 8), wood); bl = np.cross(side, dn)
    wd.fix(b, pack(rbox(h + dn * .06, [side, dn, bl], (.058, .11, .006), .0028, 4), rbox(h + dn * .135, [side, dn, bl], (.036, .06, .005), .0024, 4), tube([h + UP * .012, h + dn * .02], .0055, 6)), metal)


@told('tool')
def shears(b, B, a, metal='metal'):
    i, p, out, side = wd.at_belt(*B, a); dn = unit(-UP + out * .10); h = p + out * .020 + UP * .01; th = np.linspace(0, 2 * np.pi, 14, endpoint=False); A = []
    for s in (-1, 1):
        d2 = unit(dn + side * s * .09); A.append(rbox(h + d2 * .10, [np.cross(d2, out), d2, out], (.020, .19, .005), .002, 3)); c = h - dn * .028 + side * s * .030
        A.append(tube(c + np.outer(np.cos(th) * .024, side) + np.outer(np.sin(th) * .030, UP), .0042, 5, True))
    A.append(wd.stud(h + dn * .035 + out * .005, out, .007)); wd.fix(b, pack(*A), metal)


@told('hat')
def backhat(b, slot, cord):
    """A wide sun hat pushed back: it hangs between the shoulder blades on its cord."""
    zn = b.J['neck_01'][2]; h = b.on(0, zn - .215, 1)
    if h is None: return
    p, n = h; n = unit(n * [1, 1, 0]); ax = unit(n + np.array([0, 0, -.12])); c = p + n * .045; u = np.array([1., 0, 0]); v = np.cross(ax, u); n_ = 44; th = np.linspace(0, 2 * np.pi, n_, endpoint=False)
    prof = [(.215, .012), (.210, .005), (.160, -.002), (.104, .000), (.100, .030), (.090, .074), (.060, .094), (.0, .098)]; V = []
    for r, z in prof: V.append(c + (np.cos(th)[:, None] * u + np.sin(th)[:, None] * v) * (r * (1 + (.035 * np.sin(3 * th + 1) if r > .12 else 0 * th)))[:, None] + ax * (z + (.012 * np.cos(2 * th) * (r / .2) ** 2 if r > .12 else 0 * th))[:, None])
    V = np.concatenate(V); k = len(prof); F = np.array([(i * n_ + j, i * n_ + (j + 1) % n_, (i + 1) * n_ + (j + 1) % n_, (i + 1) * n_ + j) for i in range(k - 1) for j in range(n_)]); N = normals(V, F)
    if (N * ax).sum() < 0: F = F[:, ::-1]
    b.wear(V, F, slot, layer=False, hemmed=False, own='spine_03')
    R, G, _, _ = wd.ring(b, [tree((V, tris(F)))], c + ax * .034, ax, .018, .004, n=40, reach=.3); b.wear(R, G, cord, layer=False, hemmed=False, own='spine_03')
    P = []
    for sx in (-1, 1):
        e = c + u * sx * .10 - v * .07; t = over(b, sx * .095, b.cy + .01); f = b.on(sx * .045, zn - .035); row = [e + ax * .01]
        if t is not None: row.append(t + UP * .005)
        if f is not None: row.append(f[0] + f[1] * .005)
        P.append(row)
    f = b.on(0, zn - .055)
    if f is not None and all(len(r) == 3 for r in P): b.wear(*tube(np.array(P[0] + [f[0] + f[1] * .005] + P[1][::-1]), .0034, 5), cord, layer=False, hemmed=False, soft=3)

# ---------------------------------------------------------------- outfits


def worker(b):
    """A rigger: shirt, leather vest, rope and hammer. The crystal pin holds the neck cloth."""
    hip, knee, chest = wd._j(b); wd.worker(b); pin(b, -.035, chest + .075, .011)


def trader(b):
    """A carrier of goods: long coat, hat and the big bag."""
    hip, knee, chest = wd._j(b); wd.trader(b); pin(b, .060, chest + .055, .011)


def smith(b):
    """The outfit 'artisan': a smith in a long leather bib apron on two straps, hammer and tongs on the belt."""
    hip, knee, chest = wd._j(b); wd.artisan(b); ap = b.by.get('apron', [])[-1:]; straps(b, 'leather2', .118, chest - .03, ap, .0105); pocket(b, 'leather2', 0., hip - .10, .15, .11, ap, 'pelvis')
    for sx in (-1, 1):
        h = front(b, sx * .105, chest - .045, ap)
        if h is not None: b.wear(*wd.stud(h[0] + h[1] * .003, h[1], .0085), 'metal', layer=False, hemmed=False, own='spine_03')
    pin(b, 0., chest - .075, .012, extra=ap)


def courier(b):
    """The outfit 'traveler': road coat, lantern, knee wraps, and a courier's bag with a letter roll on the hip."""
    hip, knee, chest = wd._j(b); wd.trousers(b, 'denim', .009, 1.24, .014, frames=20); wd.boots(b, 'leather', 'leather2', 1.10, vox=.013); wd.top(b, 'linen', .010, .62, hip + .045, .0145, frames=18, neck=.020, foldamp=.005); sk = b.skirt(hip + .16, knee + .13, .024, .085, 9, .018, 9)
    V, F = wd.top(b, 'coat', .017, 1.88, knee + .14, .014, sk, .02, front=(.018, .070), vent=hip - .04, frames=34, stiff=18, bend=1.4, gap=.007, waistpin=hip + .07); wd.cuffs(b, V, F, 'cloth2', 1.66); wd.patch(b, V, F, [((0, 0, b.J['upperarm_l'][2] - .06), (0, 0, -1), None)] + b.sleeve(.34), 'cloth2', .0035)
    B = wd.belt(b, 'leather2', 'metal', hip + .07, .046, bags=((2.4, (.11, .09, .05)),)); wd.lantern(b, B, 1.45); wd.satchel(b, B, -1.55, 'leather', 'leather2', 'metal', size=(.27, .21, .085), z=-.105)
    i, p, out, side = wd.at_belt(*B, -1.55); c = p + out * .05 + UP * .012; old = b.tell_now; b.tell_now = 'bag'; wd.fix(b, tube([c - side * .15, c - side * .05, c + side * .05, c + side * .15], [.015, .019, .019, .015], 8), 'linen'); wd.fix(b, pack(*[tube([c + side * s * .09 + UP * .02 + out * .012, c + side * s * .09 - UP * .03 + out * .02], .005, 5) for s in (-1, 1)]), 'leather2'); b.tell_now = old
    wd.kneewraps(b); wd.laces(b); wd.baldric(b, 'leather2', 'metal', 1, .040); wd.scarf(b, 'scarf', 2, .025, .26); wd.gloves(b, 'leather2'); wd.hair(b, 'swept', 6)


def scholar(b):
    """The outfit 'robe': a long robe, hood and a short mantle held by two crystal pins and a brass chain."""
    hip, knee, chest = wd._j(b); wd.boots(b, 'leather', 'leather', 1.6, straps=(), cuff=False, vox=.014); sk = b.skirt(hip + .17, .10, .030, .13, 13, .022, 4); V, F = wd.top(b, 'cloth', .020, 1.88, .11, .0155, sk, .02, frames=36, stiff=14, bend=.8, gap=.008, wide=.050, waistpin=hip + .07); wd.cuffs(b, V, F, 'cloth2', 1.72); wd.patch(b, V, F, [((0, 0, .20), (0, 0, 1), None)], 'cloth2', .003)
    wd.sash(b, 'scarf', hip + .07); B = wd.belt(b, 'leather', 'metal', hip + .015, .030, bags=()); wd.satchel(b, B, 1.5, 'leather', 'leather', 'metal'); wd.book(b, B, -1.4); M = wd.mantle(b, 'cloth2', .19, .13); wd.baldric(b, 'leather', 'metal', -1, .034); wd.scarf(b, 'cloth2', 1, .026, 0); wd.shell(b, 'cloth2', 'hood', .018, taper=False, hemmed=True, back=.020, high=.006)
    zn = b.J['neck_01'][2]; P = [pin(b, sx * .082, zn - .105, .0135, extra=[M]) for sx in (-1, 1)]
    if P[0] is not None and P[1] is not None:
        mid = (P[0] + P[1]) / 2; h = front(b, 0., mid[2] - .045, [M]); m = (h[0] + h[1] * .006) if h is not None else mid + [0, -.01, -.04]
        Q = np.array([P[0] + [0, -.004, -.004], (P[0] + m) / 2 + [0, -.006, -.012], m, (P[1] + m) / 2 + [0, -.006, -.012], P[1] + [0, -.004, -.004]]); b.wear(*tube(Q, .0026, 5), 'metal', layer=False, hemmed=False, own='spine_03')
    pin(b, 0., hip + .07, .010, 'pelvis')


def guard(b):
    """A warden of the court: plate, cape, and the sash of the watch from the shoulder to the hip with a crystal on it."""
    hip, knee, chest = wd._j(b); wd.guard(b)
    old = b.tell_now; b.tell_now = 'sash'; wd.baldric(b, 'scarf', 'metal', -1, .092); b.tell_now = old
    h = front(b, .135, hip + .075); old = b.tell_now; b.tell_now = 'sash'
    if h is not None: n = unit(h[1] * [1, 1, 0]); b.wear(*rbox(h[0] + n * .014, [np.cross(UP, n), UP, n], (.075, .062, .036), .016, 5), 'scarf', layer=False, hemmed=False, own='pelvis')
    for k, x in enumerate((.105, .160)): wd.panel(b, 'scarf', x - .034, x + .034, hip + .07, hip - .20 - .07 * k, .016 + .006 * k, flare=.25, ripple=.008, nx=7)
    b.tell_now = old
    pin(b, -.035, chest + .035, .013)


def dress(b):
    """A herb seller: apron dress, shawl with a fringe, head cloth. A crystal brooch closes the shawl."""
    hip, knee, chest = wd._j(b); wd.dress(b); zn = b.J['neck_01'][2]; pin(b, 0., zn - .115, .013, extra=b.by.get('mantle', [])[:1])


def gown(b):
    """A lady of the old houses: long gown with brass bands, sash, gloves and a crystal at the throat."""
    hip, knee, chest = wd._j(b); wd.gown(b); zn = b.J['neck_01'][2]; pin(b, 0., zn - .120, .013); pin(b, .05, hip + .09, .010, 'pelvis')


def gardener(b):
    """New: rolled sleeves, a canvas bib apron with a pocket, knee wraps, trowel and shears on the belt, the sun hat on the back."""
    hip, knee, chest = wd._j(b); wd.trousers(b, 'denim', .012, 1.30, .015, loose=.015, frames=24); wd.boots(b, 'leather', 'leather2', 1.26, straps=(1.93,), vox=.013); wd.top(b, 'linen', .014, 1.10, hip - .05, .015, frames=26, neck=.024, foldamp=.006); rolls(b, 'linen')
    wd.panel(b, 'cloth', -.092, .092, chest + .035, knee + .11, .009, nx=17, flare=.62, ripple=.006); ap = b.by.get('apron', [])[-1:]
    B = wd.belt(b, 'leather', 'metal', hip + .055, .044, bags=((2.5, (.10, .10, .05)),)); trowel(b, B, 1.35); shears(b, B, -1.30); wd.kneewraps(b); wd.laces(b); straps(b, 'leather', .086, chest + .025, ap, .0095); pocket(b, 'cloth', 0., hip - .09, .17, .115, ap, 'pelvis')
    wd.scarf(b, 'scarf', 1, .020, .0); wd.gloves(b, 'leather2'); wd.hair(b, 'bun' if b.fem else 'short', 8); backhat(b, 'straw', 'leather'); pin(b, .0, chest - .010, .011, extra=ap)


OUTFITS = dict(worker=worker, trader=trader, artisan=smith, traveler=courier, robe=scholar, guard=guard, raider=wd.raider, dress=dress, gown=gown, gardener=gardener)

if __name__ == '__main__' and ARGS:
    path, out, prev, key = ARGS[:4]; bpy.ops.wm.read_factory_settings(use_empty=True)
    for name in ARGS[4:]:
        t0 = time.time(); b = Town(path); b.fem = key in ('women', 'elder'); print('BODY', key, 'height %.2f' % b.h, 'turn', b.turn, 'mir', b.mir, 'closed', len(b.cV))
        try: OUTFITS[name](b)
        except Exception as e:
            import traceback; traceback.print_exc(); print('FAILED', key, name, e); continue
        print('CUT %s %.0f s' % (name, time.time() - t0)); file = os.path.join(out, '%s_%s.bytes' % (key, name)); b.save(file); undercloth.strip(file); stamp(file, b.told)
        if prev != '-': b.picture(os.path.join(prev, '%s_%s' % (key, name)), dict(wd.TINT, straw=(.62, .52, .30)))
        print('DONE', name, '%.0f s' % (time.time() - t0), flush=True)
