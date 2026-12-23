"""Look Revamp: creatures sculpted over the game's own bodies.

blender --background --python beasts.py -- <folder with .raw bodies> <out folder> <preview folder> <key> [...]

A raw body is what CreatureBuilder or BodyBuilder makes: tubes, balls and cones hung on a skeleton. Here the flesh is fused
into one volume, the joints are filled, muscle, ribs, rock or plate forms are cut into it, fur is planted where the animal
has fur, and the result takes its bone weights and its colour cells from the old surface below. Horns, crystals, eyes,
teeth, feathers and wing skins stay on their own meshes. Written as LKB1 (see LookBeast.cs)."""
import os, struct, sys, zlib
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree
import wardrobe as W
import math
TINT = dict(granite=5, sand=4, dust=7)
from kitlib import noise, fbm, ridge, bake

HIDE, BELLY, CRYSTAL, GLOW, CLAW, ACCENT, MEMBRANE, MOUTH = range(8)
SCALES, FUR, CHITIN, STONE, IRON, SKIN, WING, HORN, GLASS, EYE = range(1, 11)

# cover, triangles, muscle, ribs, fur blades, fur length, voxels along the body, joint filling
KINDS = dict(
    neon_jackal=(FUR, 9000, 1.0, .8, 5200, .062), frost_stalker=(FUR, 9000, 1.0, .6, 5600, .070), rime_griffin=(FUR, 9000, 1.0, .5, 3600, .045),
    sun_griffin=(FUR, 9000, 1.0, .5, 3600, .045), crystal_basilisk=(SCALES, 11000, 1.0, .5, 0, 0), violet_wyvern=(SCALES, 11000, 1.1, .7, 0, 0),
    quartz_drake=(SCALES, 13000, 1.1, .6, 0, 0), ember_hatchling=(SCALES, 9000, .9, .5, 0, 0), dune_wyrm=(SCALES, 12000, .8, 0, 0, 0),
    ember_scavenger=(CHITIN, 9000, .5, 0, 0, 0), ash_burrower=(CHITIN, 9000, .6, 0, 0, 0), kiln_crab=(CHITIN, 10000, .5, 0, 0, 0), glass_mite=(CHITIN, 1500, .2, 0, 0, 0),
    glasswing_ambusher=(CHITIN, 9000, .5, 0, 0, 0), cinder_moth=(FUR, 8000, .4, 0, 3600, .04), furnace_caster=(IRON, 10000, .3, 0, 0, 0), repair_construct=(IRON, 10000, .3, 0, 0, 0),
    hollow_shade=(SKIN, 7000, .8, .8, 0, 0), Hollow=(SKIN, 10000, 1.2, 1.0, 0, 0), SnowHollow=(SKIN, 10000, 1.2, 1.0, 0, 0), MirrorWraith=(SKIN, 9000, .8, .5, 0, 0),
    MirageDjinn=(SKIN, 10000, 1.2, .2, 0, 0), WraithQueen=(SKIN, 10000, .6, .4, 0, 0), ShardGolem=(STONE, 15000, 0, 0, 0, 0), SandGolem=(STONE, 15000, 0, 0, 0, 0),
    GlacierTitan=(STONE, 20000, 0, 0, 0, 0), GolemForeman=(STONE, 18000, 0, 0, 0, 0))


def read(path):
    b = open(path, 'rb').read(); nv, nt, nb = struct.unpack_from('<3i', b, 0); o = 12

    def take(kind, *shape):
        nonlocal o
        n = int(np.prod(shape)); a = np.frombuffer(b, kind, n, o).reshape(shape).copy(); o += n * 4; return a
    r = dict(V=take('<f4', nv, 3).astype(float), N=take('<f4', nv, 3).astype(float), uv=take('<f4', nv, 2), slot=take('<i4', nv), col=take('<f4', nv, 8), bi=take('<i4', nv, 4), bw=take('<f4', nv, 4), T=take('<i4', nt, 3))
    names = []; par = []; at = []
    for _ in range(nb):
        p, x, y, z, n = struct.unpack_from('<ifffi', b, o); o += 20; names.append(b[o:o + n].decode()); o += n; par.append(p); at.append((x, z, y))
    r['V'] = r['V'][:, [0, 2, 1]]; r['N'] = r['N'][:, [0, 2, 1]]
    far = r['bi'] >= nb      # finger bones, which the creature rig leaves out: the hand carries them
    if far.any():
        hand = [next((i for i, n in enumerate(names) if n.lower().startswith('hand') and n.lower().endswith(s)), 0) for s in 'lr']; r['bi'] = np.where(far, np.where(r['V'][:, :1] < 0, hand[0], hand[1]), r['bi'])
    w = np.zeros((nv, nb)); np.add.at(w, (np.arange(nv)[:, None], r['bi']), r['bw']); r['W'] = w / np.maximum(w.sum(1, keepdims=True), 1e-6)
    r.update(names=names, par=np.array(par), at=np.array(at, float)); return r


def islands(V, T):
    q = np.round(V * 20000).astype(np.int64); _, weld = np.unique(q, axis=0, return_inverse=True); weld = weld.ravel(); F = weld[T]; lab = np.arange(weld.max() + 1)
    while True:
        m = lab[F].min(1); n = lab.copy()
        for i in range(3): np.minimum.at(n, F[:, i], m)
        n = n[n]
        if (n == lab).all(): break
        lab = n
    return np.unique(lab[F[:, 0]], return_inverse=True)[1].ravel()


def worley(p, f, s=0):
    """distance to the nearest and the second nearest point, and a random number for the cell"""
    q = p * f; b = np.floor(q).astype(int); d1 = np.full(len(p), 9.); d2 = d1.copy(); own = np.zeros(len(p)); cen = np.zeros_like(p)
    for i in (-1, 0, 1):
        for j in (-1, 0, 1):
            for k in (-1, 0, 1):
                c = b + (i, j, k); h = np.stack([np.modf(np.abs(np.sin(c @ np.array(a) + s * 3.7) * 43758.5453))[0] for a in ((12.9898, 78.233, 37.719), (39.346, 11.135, 83.155), (73.156, 52.235, 9.151))], 1)
                x = c + .5 + (h - .5) * .8; d = np.linalg.norm(x - q, axis=1); n = d < d1
                d2 = np.where(n, d1, np.minimum(d2, d)); cen[n] = x[n]; own = np.where(n, h[:, 0], own); d1 = np.where(n, d, d1)
    return d1, d2, own, cen / f


def taubin(V, E, n):
    for _ in range(n): V = W.smooth(V, E, 1, .5); V = W.smooth(V, E, 1, -.53)
    return V


def bones(r):
    """a direction along every bone: towards the mean of its children, or on from its parent"""
    at = r['at']; par = r['par']; d = np.zeros_like(at)
    for i in range(len(at)):
        ch = np.nonzero(par == i)[0]
        d[i] = at[ch].mean(0) - at[i] if len(ch) else (at[i] - at[par[i]] if par[i] >= 0 else (0, 1, 0))
    return W.unit(d)


def onto(src, P):
    """for points: the triangle of the old surface below them and where in it"""
    V, T = src; bv = BVHTree.FromPolygons(V.tolist(), T.tolist()); i = np.zeros(len(P), int); w = np.zeros((len(P), 3))
    for k, p in enumerate(P):
        co, no, f, d = bv.find_nearest(Vector(p)); a, b, c = V[T[f]]; e0 = b - a; e1 = c - a; e2 = np.array(co) - a
        d00 = e0 @ e0; d01 = e0 @ e1; d11 = e1 @ e1; d20 = e2 @ e0; d21 = e2 @ e1; q = d00 * d11 - d01 * d01
        if abs(q) < 1e-14: w[k] = (1, 0, 0)
        else: y = (d11 * d20 - d01 * d21) / q; z = (d00 * d21 - d01 * d20) / q; w[k] = np.clip((1 - y - z, y, z), 0, 1)
        i[k] = f
    return T[i], w / w.sum(1, keepdims=True)


def fuse(parts, v, fill, soft):
    """closed volumes to one skin: grown a little, joined, eased and drawn back, which fills the joints"""
    V, F = W.join(*parts); V, F = W.voxel(V, F, v); E = W.edges(F); V = taubin(V, E, 2)
    if fill > 0:
        V = V + W.normals(V, F) * fill; V, F = W.voxel(V, F, v); E = W.edges(F); V = taubin(V, E, 3); V = V - W.normals(V, F) * fill
        V, F = W.voxel(V, F, v); E = W.edges(F)
    return taubin(V, E, soft), F


def sculpt(r, V, F, cover, size, muscle, ribs, seed):
    """the forms under the skin; returns the moved points"""
    N = W.normals(V, F); tri, w = onto((r['V'], r['T'][r['flesh']]), V); wt = (r['W'][tri] * w[:, :, None]).sum(1); b = wt.argmax(1); d = bones(r)[b]; q = V - r['at'][b]
    along = (q * d).sum(1, keepdims=True); p = V - d * along * .72; u = 1 / size; E = W.edges(F)
    if cover == STONE or cover == IRON: return V
    if muscle:
        big = fbm(p, 5.5 * u, 2, seed); cord = np.clip(1 - np.abs(fbm(p, 9 * u, 2, seed + 5)) * 5.0, 0, 1) ** 2; fine = fbm(V, 26 * u, 2, seed + 9)
        V = V + N * ((big * .020 - cord * .0075 + fine * .0022) * size * muscle)[:, None]
    if ribs:
        core = np.zeros(len(V))
        for i, n in enumerate(r['names']):
            if any(k in n.lower() for k in ('chest', 'spine', 'ribs')): core += wt[:, i]
        axis = 1 if cover in (FUR, SCALES, CHITIN) else 2; s = V[:, axis] * u; side = np.clip(np.abs(N[:, 0]) * 1.5 - .45, 0, 1); V = V + N * (np.sin(s * 62 + np.abs(V[:, 2 if axis == 1 else 1]) * u * 9) * .0042 * size * ribs * core * side)[:, None]
    if cover == CHITIN:
        a, c, o, cen = worley(V, 6.5 * u, seed); g = np.clip(1 - (c - a) * 3.6, 0, 1); V = V + N * ((-g ** 2 * .013 + (o - .5) * .006) * size)[:, None]
    return V


def crag(V, F, size, seed):
    """a block to a broken boulder: flat broken faces, beds of rock, chipped edges"""
    N = W.normals(V, F); u = 1 / size
    for f, amp in ((1.5, .085), (3.6, .030)):
        a, c, o, cen = worley(V, f * u, seed); rng = np.stack([np.sin(o * 41.7), np.sin(o * 77.1 + 1), np.sin(o * 23.9 + 2)], 1); n = W.unit(N * .9 + rng * .75)
        away = ((V - cen) * n).sum(1) - (o - .5) * .20 / (f * u); V = V - n * (np.clip(away, -.02 * size, amp * size) * .82)[:, None]
    bed = V[:, 2] * u * 5 + fbm(V, 1.1 * u, 2, seed) * 1.2; V = V + N * ((np.abs(np.modf(np.abs(bed))[0] - .5) - .25) * .022 * size + fbm(V, 5 * u, 3, seed + 3) * .022 * size)[:, None]
    return V


def reduce(V, F, want):
    T = W.tris(F); r = want / len(T); return (V, T) if r >= 1 else W.dec(V, T, r)


def fur(r, V, T, N, col, count, length, size, rng, wide=1.):
    """tufts: three triangles each, lying with the coat"""
    a, b, c = V[T[:, 0]], V[T[:, 1]], V[T[:, 2]]; A = np.linalg.norm(np.cross(b - a, c - a), axis=1); f = rng.choice(len(T), count, p=A / A.sum()); w = rng.random((count, 3)); w = -np.log(w + 1e-9); w /= w.sum(1, keepdims=True)
    P = (V[T[f]] * w[:, :, None]).sum(1)
    if len(col['eyes']): far = np.sqrt(((P[:, None] - col['eyes'][None]) ** 2).sum(-1)).min(1) > .030 * size; f, w, P = f[far], w[far], P[far]; count = len(f)      # the face stays free
    n = W.unit((N[T[f]] * w[:, :, None]).sum(1)); wt = (col['W'][T[f]] * w[:, :, None]).sum(1); names = [x.lower() for x in r['names']]; top = [names[i] for i in wt.argmax(1)]
    leg = np.array([any(k in x for k in ('leg', 'thigh', 'shin', 'foot', 'paw', 'toe', 'arm', 'hock', 'hand', 'upper', 'lower', 'claw')) for x in top]); head = np.array([any(k in x for k in ('head', 'jaw', 'ear', 'snout')) for x in top])
    ruff = np.array([any(k in x for k in ('neck', 'chest')) for x in top]); tail = np.array(['tail' in x for x in top]); wing = np.array(['wing' in x for x in top])
    flow = np.where(leg[:, None], (0, -.30, -1.), (0, -1., -.32)); flow = flow + rng.normal(0, .22, flow.shape); flow = W.unit(flow - n * (flow * n).sum(1, keepdims=True)); side = np.cross(n, flow)
    L = length * size * np.where(head, .17, np.where(leg, .22, np.where(ruff, 1.35, np.where(tail, 1.5, 1.)))) * rng.uniform(.65, 1.3, count); L[wing] *= .3
    
    wd = (.0056 * size * wide * np.where(head, .6, 1.) * rng.uniform(.7, 1.3, count))[:, None]; L = L[:, None]; root = P - n * .004 * size
    pts = np.stack([root - side * wd, root + side * wd, P + (flow * .55 + n * .15) * L + side * wd * .7, P + (flow * .55 + n * .15) * L - side * wd * .7, P + (flow + n * .12) * L], 1).reshape(-1, 3)
    nn = np.stack([W.unit(n - side * .35), W.unit(n + side * .35), W.unit(n + side * .3), W.unit(n - side * .3), W.unit(n + flow * .2)], 1).reshape(-1, 3); o = np.arange(count)[:, None] * 5
    TT = np.concatenate([o + (0, 1, 2), o + (0, 2, 3), o + (3, 2, 4)]); sh = np.tile((.42, .42, .80, .80, 1.), count) * np.repeat(rng.uniform(.82, 1., count), 5); own = np.repeat(T[f][np.arange(count), w.argmax(1)], 5)
    out = (np.cross(pts[TT[:, 1]] - pts[TT[:, 0]], pts[TT[:, 2]] - pts[TT[:, 0]]) * nn[TT[:, 0]]).sum(1) > 0; TT[out] = TT[out][:, ::-1]      # the game draws the other winding
    return pts, nn, TT, sh, own


def pack(r, items, size, path, levels):
    unit = 1.4 / size; b = bytearray(b'LKB1'); b += struct.pack('<fi', unit, len(r['names']))
    for n, p in zip(r['names'], r['at']): e = n.encode(); b += struct.pack('<i', len(e)) + e + struct.pack('<3f', p[0], p[2], p[1])
    b += struct.pack('<i', len(levels))
    for L in levels:
        nv = len(L['V']); T = L['T']; b += struct.pack('<2i', nv, len(T)); top = np.argsort(-L['W'], axis=1)[:, :4]; w = np.take_along_axis(L['W'], top, 1); w = w / np.maximum(w.sum(1, keepdims=True), 1e-6); q = np.round(w * 255).astype(int); q[:, 0] += 255 - q.sum(1)
        d = np.zeros(nv, dtype=[('p', '<f4', 3), ('n', 'i1', 4), ('uv', '<u2', 2), ('s', 'u1', 4), ('b', 'u1', 4), ('w', 'u1', 4)])
        d['p'] = np.round(L['V'][:, [0, 2, 1]] * 4096 / size) * size / 4096; d['n'][:, :3] = np.round(np.clip(L['N'][:, [0, 2, 1]], -1, 1) * 127); d['n'][:, 3] = L.get('tint', 0); d['uv'] = np.round(L['uv'] * 65535); s = L['slot']; d['s'] = np.stack([np.where(s < 8, s, 255), L['kind'], np.clip(L['ao'] * 255, 0, 255), np.clip(L['edge'] * 255, 0, 255)], 1); d['b'] = top; d['w'] = np.clip(q, 0, 255)
        b += d.tobytes() + T.astype('<u4').tobytes()
    z = zlib.compressobj(9, zlib.DEFLATED, -15); b = z.compress(bytes(b)) + z.flush(); open(path, 'wb').write(b); return len(b)


TINTS = dict(GlacierTitan='granite', ShardGolem='granite', SandGolem='sand', GolemForeman='dust')


def recut(P, near, size, rng):
    """an old crystal's place, reach and thickness, as a freshly cut crystal with small ones at its foot"""
    from clay import gem, frame
    c = P.mean(0); u, s, d = np.linalg.svd(P - c); d = d[0]; t = (P - c) @ d; r = np.linalg.norm(P - c - t[:, None] * d, axis=1); lo, hi = t.min(), t.max(); a = r[t < lo + (hi - lo) * .35].max(); b = r[t > hi - (hi - lo) * .35].max()
    if b > a * 1.15 or (b > a * .87 and np.linalg.norm(c + d * hi - near) < np.linalg.norm(c + d * lo - near)): d = -d; lo, hi = -hi, -lo
    h = hi - lo; r = max(min(r.max() * .80, h * .34), h * .07); p = c + d * lo; out = [gem(p, d, r, h, rng, 6, (1.3, 2.2), .12, 1)]; x, y, _ = frame(d)
    if h > size * .045:
        for i in range(4 if h > size * .10 else 2): q = rng.uniform(0, 6.3) + i * 2.1; v = x * math.cos(q) + y * math.sin(q); out.append(gem(p + v * r * .8, d + v * rng.uniform(.35, .8), r * rng.uniform(.40, .62), h * rng.uniform(.30, .55), rng, 6, (1.3, 2.2), .12, 0))
    V = []; F = []; e = []; o = 0
    for a, f, g in out: V.append(a); F.append(f + o); e.append(g); o += len(a)
    return np.concatenate(V), np.concatenate(F), np.concatenate(e)


def make(key, raw, out):
    r = read(raw); name = key; seed = sum(map(ord, key)) % 97
    k = KINDS.get(key) or (SCALES, 9000, .9, .4, 0, 0); cover, want, muscle, ribs, blades, long = k
    V, T = r['V'], r['T']; people = len(r['names']) == 17; lab = islands(V, T); slot = r['slot']; ext = V.max(0) - V.min(0); thick_all = []
    isl = []
    for i in range(lab.max() + 1):
        t = T[lab == i]; vs, fs = W.keep(V, t, np.ones(len(t), bool)); c = np.cross(vs[fs[:, 1]] - vs[fs[:, 0]], vs[fs[:, 2]] - vs[fs[:, 0]]); area = .5 * np.linalg.norm(c, axis=1).sum(); o = vs.mean(0); vol = abs(((vs[fs[:, 0]] - o) * c).sum() / 6)
        s = np.bincount(np.where(slot[t[:, 0]] < 8, slot[t[:, 0]], 8), minlength=9).argmax(); u = np.unique(t); isl.append(dict(i=i, t=t, area=area, vol=vol, th=2 * vol / max(area, 1e-9), slot=s, code=np.bincount(slot[u]).argmax(), em=r['col'][u, 5:].max(1).mean(), metal=r['col'][u, 3].mean(), gloss=r['col'][u, 4].mean(), jaw=sum(r['W'][u][:, j].mean() for j, n in enumerate(r['names']) if 'jaw' in n.lower()), span=np.ptp(V[u], 0).max()))
    size = float(max(ext.max() * (.62 if people else .8), .1)); v = size / 135; flesh = []; hard = []
    for q in isl:
        if people: ok = q['th'] > v * .9 and q['em'] < .25 and q['area'] > (size * .05) ** 2
        else: ok = q['slot'] in (HIDE, BELLY, ACCENT) and q['th'] > v * .55 and q['area'] > (size * .05) ** 2
        if cover == STONE: ok = q['th'] > v * 1.1 and q['em'] < .25
        (flesh if ok else hard).append(q)
    r['flesh'] = np.isin(lab, [q['i'] for q in flesh]); src = (V, T[r['flesh']]); hi = []
    if cover == STONE:
        for q in flesh:
            q['steel'] = (lambda c: c[0] > .7 and c[1] > .5 and c[2] < .35)(r['col'][q['t'][0, 0]]); vs, fs = W.closed(*W.keep(V, q['t'], np.ones(len(q['t']), bool))); vx = max(q['span'] / 34, v * .55); a, f = W.voxel(vs, fs, vx); a = taubin(a, W.edges(f), 1 if not q['steel'] else 7); a = a if q['steel'] else crag(a, f, min(q['span'], size * .45), seed + q['i'] % 7); a = W.smooth(a, W.edges(f), 1, .25); hi.append((a, f, q['area'], q['steel']))
    else:
        groups = [[q for q in flesh if q['jaw'] <= .5], [q for q in flesh if q['jaw'] > .5]]
        for g in groups:
            if not g: continue
            parts = [W.closed(*W.keep(V, q['t'], np.ones(len(q['t']), bool))) for q in g]; jaw = g is groups[1]; a, f = fuse(parts, v * (.6 if jaw else 1), 0 if jaw else v * 1.7, 2 if jaw else 5); a, f = W.keep(a, f, np.ones(len(f), bool)); a = sculpt(r, a, f, cover, size, muscle * (.3 if jaw else 1), 0 if jaw else ribs, seed); hi.append((a, f, sum(q['area'] for q in g), False))
    total = sum(h[2] for h in hi) or 1; levels = []; rng = np.random.default_rng(seed)
    eyes = [V[np.unique(q['t'])] for q in hard if q['slot'] in (GLOW, MOUTH) or q['em'] > .25]; eyes = np.concatenate(eyes) if eyes else np.zeros((0, 3))
    for lv, share in ((0, 1.),):
        A = dict(V=[], N=[], T=[], uv=[], slot=[], kind=[], ao=[], edge=[], W=[], tint=[]); o = 0

        def add(P, N, T_, uv, sl, kd, ao, ed, wt, tn=0):
            nonlocal o
            for n, x in zip(('V', 'N', 'T', 'uv', 'slot', 'kind', 'ao', 'edge', 'W', 'tint'), (P, N, T_ + o, uv, sl, kd, ao, ed, wt, np.full(len(P), tn))): A[n].append(np.asarray(x))
            o += len(P)
        body = []
        for a, f, ar, steel in hi:
            HN = W.normals(a, f); P, D = reduce(a, f, max(60, int(want * share * ar / total))); bv = BVHTree.FromPolygons(a.tolist(), [tuple(int(i) for i in x) for x in f]); f = np.asarray(f); N = np.zeros_like(P)
            for i, p in enumerate(P): N[i] = HN[f[bv.find_nearest(Vector(p))[2]]].mean(0)
            geo = W.normals(P, D); N = W.unit(N); N = W.unit(np.where((N * geo).sum(1, keepdims=True) < .2, geo, N)); tri, w = onto(src, P); wt = (r['W'][tri] * w[:, :, None]).sum(1); E = W.edges(D); wt = W.smooth(wt, E, 0 if cover == STONE else 4, .5)
            if cover == STONE:       # a stone turns as one piece where the old block did
                pass
            near = tri[np.arange(len(P)), w.argmax(1)]; body.append((P, D, N, near, wt, steel))
        if os.environ.get('BEAST_STAT') and lv == 0:
            for q in sorted(hard, key=lambda q: -q['area'])[:26]: print('PART slot %d em %.2f span %.3f thick %.3f area %.4f' % (q['slot'], q['em'], q['span'] / size, q['th'] / size, q['area'] / size ** 2), flush=True)
        keepers = [q for q in hard if not (lv == 1 and q['area'] < (size * .018) ** 2)]
        for q in keepers:
            u, x = np.unique(q['t'], return_inverse=True); x = x.reshape(-1, 3); s = q['slot']; kd = 11 if cover == STONE and .25 < q['em'] < .55 and q['th'] > size * .035 else GLASS if s == CRYSTAL or (people and q['em'] > .25 and q['span'] > size * .05) else EYE if s == GLOW or q['em'] > .25 else HORN if s == CLAW else SKIN if s == MOUTH else WING if (s == MEMBRANE or q['th'] < v * .55) and cover in (SCALES, CHITIN, SKIN) else cover
            if kd == GLASS and q['span'] > size * .012 and q['th'] > size * .004:
                near = src[0][np.unique(src[1])]; c0 = V[u].mean(0); near = near[np.argsort(((near - c0) ** 2).sum(1))[:40]].mean(0); P2, F2, e2 = recut(V[u], near, size, rng); q['cut'] = e2; q['mesh'] = (P2, F2[:, ::-1], W.normals(P2, F2), np.full(len(P2), u[0]), np.repeat(r['W'][u].mean(0)[None], len(P2), 0), 12); continue
            q['mesh'] = (V[u], x, r['N'][u], u, r['W'][u], kd)
        allV, allT = W.join(*([(b[0], b[1]) for b in body] + [(q['mesh'][0], q['mesh'][1][:, ::-1]) for q in keepers]))
        nc = np.concatenate([b[2][b[1]] for b in body] + [q['mesh'][2][q['mesh'][1][:, ::-1]] for q in keepers]); ao, wear = bake(allV, allT, nc, size * .22, 14 if lv == 0 else 8, False); sh = np.zeros(len(allV)); ct = np.zeros(len(allV)); ed = np.zeros(len(allV))
        for i in range(3): np.add.at(sh, allT[:, i], ao[:, i]); np.add.at(ed, allT[:, i], wear[:, i]); np.add.at(ct, allT[:, i], 1)
        sh /= np.maximum(ct, 1); ed /= np.maximum(ct, 1); at = 0
        for P, D, N, near, wt, steel in body:
            n = len(P); add(P, N, D[:, ::-1], r['uv'][near], slot[near], np.full(n, IRON if steel else cover), sh[at:at + n], ed[at:at + n], wt, 9 if steel else TINT.get(TINTS.get(key), 0))
            if blades and n > 200:
                pts, nn, TT, s2, own = fur(r, P, D, N, dict(W=wt, slot=slot[near], eyes=eyes), int(blades * (1 if lv == 0 else .28)), long, size, rng, 1. if lv == 0 else 1.9); add(pts, nn, TT, r['uv'][near][own], slot[near][own], np.full(len(pts), cover), s2 * (.45 + .55 * sh[at:at + n][own]), np.full(len(pts), .5), wt[own])
            at += n
        for q in keepers:
            P, x, N, u, wt, kd = q['mesh']; n = len(P); add(P, N, x, r['uv'][u], slot[u], np.full(n, kd), sh[at:at + n], q['cut'] if 'cut' in q else ed[at:at + n], wt); at += n
        levels.append({n: np.concatenate(x) for n, x in A.items()})
    n = pack(r, None, size, os.path.join(out, key + '.bytes'), levels); print('BEAST', key, 'flesh', len(flesh), 'hard', len(hard), 'tris', [len(L['T']) for L in levels], n // 1024, 'KB', flush=True); return r, levels, size


def show(key, r, L, size, folder):
    bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene; me = bpy.data.meshes.new(key); me.from_pydata(L['V'].tolist(), [], L['T'].tolist()); me.normals_split_custom_set_from_vertices(L['N'].tolist()); ob = bpy.data.objects.new(key, me); sc.collection.objects.link(ob)
    rows = np.round(L['uv'] * 16 - .5).astype(int); look = {tuple(np.round(a * 16 - .5).astype(int)): c for a, c in zip(r['uv'], r['col'])}; c = np.array([look.get(tuple(q), np.zeros(8)) for q in rows]); lin = np.where(c[:, :3] <= .04045, c[:, :3] / 12.92, ((c[:, :3] + .055) / 1.055) ** 2.4) * (L['ao'][:, None] * .85 + .15) * (.8 + .5 * L['edge'][:, None]); at = me.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT'); at.data.foreach_set('color', np.concatenate([lin + c[:, 5:] * .6, np.ones((len(lin), 1))], 1).ravel())
    m = bpy.data.materials.new('m'); m.use_nodes = True; nt = m.node_tree; b = nt.nodes['Principled BSDF']; a = nt.nodes.new('ShaderNodeVertexColor'); a.layer_name = 'Col'; nt.links.new(a.outputs['Color'], b.inputs['Base Color']); b.inputs['Roughness'].default_value = .5; me.materials.append(m)
    lo = L['V'].min(0); hi = L['V'].max(0); mid = (lo + hi) / 2; R = np.linalg.norm(hi - lo) * .5
    for d, e, col in (((-.6, .9, 1.), 4., (1, .93, .82)), ((1, .3, .4), 1.1, (.6, .75, 1)), ((.2, -1, .6), 1.2, (1, 1, 1))):
        li = bpy.data.objects.new('l', bpy.data.lights.new('l', 'SUN')); li.data.energy = e; li.data.color = col; li.rotation_euler = (-Vector(d)).to_track_quat('-Z', 'Y').to_euler(); sc.collection.objects.link(li)
    w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.30, .33, .38, 1); cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera = cam; d = W.unit(np.array([[-.85, 1., .32]]))[0]; cam.location = mid + d * R * 3.1; cam.data.lens = 58; cam.rotation_euler = Vector(-d).to_track_quat('-Z', 'Y').to_euler()
    sc.render.engine = 'BLENDER_EEVEE' if 'BLENDER_EEVEE' in {x.identifier for x in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items} else 'BLENDER_EEVEE_NEXT'; sc.render.resolution_x = 640; sc.render.resolution_y = 520; sc.view_settings.view_transform = 'Standard'; sc.render.filepath = os.path.join(folder, key + '.png'); bpy.ops.render.render(write_still=True)


if __name__ == '__main__':
    A = sys.argv[sys.argv.index('--') + 1:]; raw, out, prev = A[:3]
    for key in A[3:]:
        try:
            bpy.ops.wm.read_factory_settings(use_empty=True); r, L, size = make(key, os.path.join(raw, key + '.raw'), out); show(key, r, L[0], size, prev)
        except Exception:
            import traceback; print('FAIL', key); traceback.print_exc()
