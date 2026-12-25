"""Shared helpers of the four swarm bodies of sprint F2 (hordes).

Every body is written in the game's own axes (x right, y up, z forward, metres) as loose triangles, three corners each,
so every face is flat. A triangle looks outwards when cross(b - a, c - a) points away from the body: that is the side
the game draws. The channels of every corner are the ones of SwarmMesh in Gameplay/Horde/SwarmTypes.cs:
  colour  r share of grown crystal, g shade of the creases (1 open), b tone, a shard number / 255
  uv0     middle of the shard (x, y, z), a random number of the shard
  uv1     joint the corner swings about (x, y, z), the moment in the step
  uv2     limb weight, part, side, how far along the limb
A tone of 1 on crystal marks the hottest light (belly, iris rim, palm light, eyes); other faces stay at 0.9 or below.
Part 5 is the soft shade on the ground under a floating body: its "along" runs from 0 in the middle to 1 at the rim.
File (little endian): 'SWM2', kind, shards, levels, 0, then for each level the count of corners and so many records of
76 bytes: 3 floats place, 3 floats normal, 4 bytes colour, 4 + 4 + 4 floats uv0, uv1, uv2. Corner i belongs to
triangle i / 3. Smooth parts (dark flanks and shells) carry rounded normals, crystal keeps the normal of its face.

Run one body:  blender -b --factory-startup -P swarm_mite.py -- <folder for the .bytes>
"""
import bpy, bmesh, math, os, struct, sys, random
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

BODY, LIMB, JAW, HEAD, LOOSE, SHADE = 0, 1, 2, 3, 4, 5
NAMES = ['mite', 'hound', 'grasp', 'eye']
TALL = [.85, 1.15, 1.0, .9]
STRIDE = [.75, 1.8, 1.1, 2.]
LIMIT = [700, 160]
FLOATS = .95
TINT = [(1., .27, .05), (.20, .93, .86), (.56, .22, 1.), (.68, .90, 1.)]
HOT = [(1., .62, .18), (.75, 1., .95), (.80, .55, 1.), (.95, .98, 1.)]
REC = np.dtype([('p', '<f4', 3), ('n', '<f4', 3), ('c', 'u1', 4), ('a', '<f4', 4), ('b', '<f4', 4), ('d', '<f4', 4)])


def unit(v):
    v = np.asarray(v, float); n = np.linalg.norm(v)
    return v / n if n > 1e-12 else v


def hull(points):
    """the triangles of the convex hull of some points"""
    bm = bmesh.new(); vs = [bm.verts.new(tuple(p)) for p in points]
    bmesh.ops.convex_hull(bm, input=vs); bmesh.ops.triangulate(bm, faces=bm.faces[:])
    out = [[tuple(v.co) for v in f.verts] for f in bm.faces]; bm.free()
    return out


class Body:
    """one body at one level of detail, built from convex pieces"""

    def __init__(s, kind, level, seed=1):
        s.kind = kind; s.level = level; s.near = level == 0; s.r = random.Random(seed * 977 + kind * 31 + 5)
        s.P = []; s.G = []; s.Sh = []; s.Pc = []; s.Lb = []; s.Tone = []; s.closed = []; s.Nn = []
        s.limbs = []; s.shard = 0; s.glow = 0.; s.cur = -1; s.pieces = 0; s.stretch = (1., 1., 1.)

    def at(s, shard, glow=0.):
        """the shard number and the crystal share of what follows"""
        s.shard = shard; s.glow = glow; return s

    def limb(s, part, path, moment=0., side=0, blend=.25, gain=1.):
        """what follows hangs on a limb: its joint is the first point of the path, its tip the last"""
        s.limbs.append(dict(part=part, path=[np.array(p, float) for p in path], moment=moment % 1., side=side, blend=blend, gain=gain)); s.cur = len(s.limbs) - 1

    def body(s):
        s.cur = -1

    def _add(s, tris, closed, glow=None, smooth=None, hot=False, up=False):
        """smooth: a function from a point to its rounded normal (None keeps the face flat); hot marks the hottest light"""
        A = np.array(tris, float)
        if len(A) == 0: return
        c = A.reshape(-1, 3).mean(0)
        for t in A:
            n = np.cross(t[1] - t[0], t[2] - t[0])
            if np.linalg.norm(n) < 1e-10: continue
            if (n[1] < 0) if up else (np.dot(n, t.mean(0) - c) < 0): t = t[[0, 2, 1]]; n = -n
            fn = unit(n); nn = [fn, fn, fn]
            if smooth is not None:
                nn = []
                for p in t:
                    q = unit(smooth(p)); nn.append(unit(q * .85 + fn * .15) if np.dot(q, fn) > .1 else fn)
            s.P.append(t); s.Nn.append(nn); s.G.append(s.glow if glow is None else glow); s.Sh.append(s.shard); s.Pc.append(s.pieces); s.Lb.append(s.cur); s.Tone.append(1. if hot else s.r.random() * .9)
        s.closed.append(closed); s.pieces += 1

    def hull(s, points, glow=None, smooth=False, hot=False):
        c = np.array(points, float).mean(0)
        s._add(hull(points), True, glow, (lambda p: p - c) if smooth else None, hot)

    def shade(s, radius, sides=8, y=.03):
        """the soft shade on the ground under a floating body: a flat fan that looks up"""
        s.limb(SHADE, [(0, y, 0), (radius, y, 0)], 0., 0, 0.)
        ring = [(radius * math.cos(k * 6.2831853 / sides), y, radius * math.sin(k * 6.2831853 / sides)) for k in range(sides)]
        s._add([[(0, y, 0), ring[k], ring[(k + 1) % sides]] for k in range(sides)], False, 0., up=True); s.body()

    def rock(s, c, r, n=10, yaw=0., pitch=0., jit=.22, glow=None, smooth=False, hot=False):
        """a faceted lump: n points on a squashed ball, about 2 n - 4 triangles"""
        pts = []; cy, sy, cp, sp = math.cos(yaw), math.sin(yaw), math.cos(pitch), math.sin(pitch); off = s.r.random() * 6.28
        for i in range(n):
            y = 1 - 2 * (i + .5) / n; rad = math.sqrt(max(0., 1 - y * y)); a = i * 2.399963 + off; k = 1 + jit * (s.r.random() - .5)
            p = np.array([math.cos(a) * rad * r[0], y * r[1], math.sin(a) * rad * r[2]]) * k
            p = np.array([p[0], p[1] * cp - p[2] * sp, p[1] * sp + p[2] * cp]); p = np.array([p[0] * cy + p[2] * sy, p[1], -p[0] * sy + p[2] * cy])
            pts.append(p + np.array(c, float))
        cc = np.array(c, float); rr = np.array(r, float) ** 2
        s._add(hull(pts), True, glow, ((lambda p: (p - cc) / rr) if yaw == 0 and pitch == 0 else (lambda p: p - cc)) if smooth else None, hot)

    def tube(s, path, rad, sides=4, roll=0., cap0=True, cap1=True, squash=1., one=False, glow=None, smooth=False, shards=None, hot=False):
        """a tube with flat sides along a path; a radius of 0 closes it to a point; every stretch is a convex piece"""
        P = [np.array(p, float) for p in path]; n = len(P); T = []
        for i in range(n):
            t = unit(P[min(i + 1, n - 1)] - P[i]) + unit(P[i] - P[max(i - 1, 0)]); T.append(unit(t))
        ref = np.array([0., 1., 0.]) if abs(T[0][1]) < .9 else np.array([1., 0., 0.])
        N = unit(np.cross(T[0], ref)); rings = []
        for i in range(n):
            N = unit(N - T[i] * np.dot(N, T[i])); B = np.cross(T[i], N)
            if rad[i] <= 1e-6: rings.append([P[i]])
            else: rings.append([P[i] + rad[i] * (math.cos(roll + k * 6.2831853 / sides) * N + math.sin(roll + k * 6.2831853 / sides) * squash * B) for k in range(sides)])
        parts = []
        for i in range(n - 1):
            a, b = rings[i], rings[i + 1]; tr = []
            for k in range(sides):
                k2 = (k + 1) % sides
                if len(a) > 1 and len(b) > 1:
                    # a bent tube twists its sides: cut each along the fold that stands out, so the stretch stays convex
                    ax = unit(P[i + 1] - P[i]); m1 = (a[k] + b[k2]) / 2 - P[i]; m2 = (a[k2] + b[k]) / 2 - P[i]
                    if np.linalg.norm(m1 - ax * np.dot(m1, ax)) >= np.linalg.norm(m2 - ax * np.dot(m2, ax)): tr += [[a[k], a[k2], b[k2]], [a[k], b[k2], b[k]]]
                    else: tr += [[a[k], a[k2], b[k]], [a[k2], b[k2], b[k]]]
                elif len(a) > 1: tr.append([a[k], a[k2], b[0]])
                elif len(b) > 1: tr.append([a[0], b[k2], b[k]])
            shut0 = len(a) == 1; shut1 = len(b) == 1
            if i == 0 and cap0 and len(a) > 1: tr += [[a[0], a[k], a[k + 1]] for k in range(1, sides - 1)]; shut0 = True
            if i == n - 2 and cap1 and len(b) > 1: tr += [[b[0], b[k], b[k + 1]] for k in range(1, sides - 1)]; shut1 = True
            if shards is not None:
                # a tube cut into shards is closed at every cut, so a piece that flies away is not hollow
                if i > 0 and shards[i - 1] != shards[i] and len(a) > 1: tr += [[a[0], a[k], a[k + 1]] for k in range(1, sides - 1)]; shut0 = True
                if i < n - 2 and shards[i + 1] != shards[i] and len(b) > 1: tr += [[b[0], b[k], b[k + 1]] for k in range(1, sides - 1)]; shut1 = True
            parts.append((tr, shut0 and shut1))
        def near(p):
            best = None; bd = 1e9
            for i in range(n - 1):
                q0, q1 = P[i], P[i + 1]; u = float(np.clip(np.dot(p - q0, q1 - q0) / max(np.dot(q1 - q0, q1 - q0), 1e-12), 0, 1)); q = q0 + (q1 - q0) * u; dd = np.linalg.norm(p - q)
                if dd < bd: bd = dd; best = p - q
            return best
        fn = near if smooth else None
        if one: s._add([t for p in parts for t in p[0]], (cap0 or len(rings[0]) == 1) and (cap1 or len(rings[-1]) == 1), glow, fn, hot)
        else:
            for i, (tr, shut) in enumerate(parts):
                if shards is not None: s.shard = shards[i]
                s._add(tr, shut, glow, fn, hot)

    def crystal(s, base, to, length, r, sides=5, shoulder=.6, swell=1.1, tip=0., cap=True, roll=None, glow=1., hot=False):
        """one grown crystal: a shaft with flat sides and a pointed (or cut) top, one convex piece"""
        d = unit(to); b = np.array(base, float)
        s.tube([b, b + d * length * shoulder, b + d * length], [r, r * swell, r * tip], sides, s.r.random() * 6.28 if roll is None else roll, cap, tip > 0, 1., True, glow, hot=hot)

    def spike(s, base, to, length, r, sides=3, cap=True, glow=1.):
        """a plain pointed splinter"""
        d = unit(to); b = np.array(base, float)
        s.tube([b, b + d * length], [r, 0.], sides, s.r.random() * 6.28, cap, False, 1., True, glow)

    def done(s, shards):
        """all channels of every corner, with the feet on y = 0 and the height the contract says"""
        k = s.kind; P = np.array(s.P) * np.array(s.stretch); NN = np.array(s.Nn) / np.array(s.stretch); NN /= np.linalg.norm(NN, axis=2)[:, :, None]; lo = P[:, :, 1].min(); P[:, :, 1] -= lo; f = TALL[k] / P[:, :, 1].max(); P *= f
        fix = lambda p: (np.array(p, float) * np.array(s.stretch) - np.array([0, lo, 0])) * f
        m = len(P); G = np.array(s.G); Sh = np.array(s.Sh); Lb = np.array(s.Lb); Pc = np.array(s.Pc)
        Nf = np.cross(P[:, 1] - P[:, 0], P[:, 2] - P[:, 0]); area = np.linalg.norm(Nf, axis=1) / 2; Nf /= (area[:, None] * 2); C = P.mean(1)
        mid = np.zeros((shards, 3)); rnd = [((i * 7919 + k * 104729 + 13) * 2654435761 % 4294967296) / 4294967296. for i in range(shards)]
        for i in range(shards):
            w = area * (Sh == i)
            if w.sum() > 0: mid[i] = (C * w[:, None]).sum(0) / w.sum()
        isbody = Lb < 0; wb = area * isbody; centre = (C * wb[:, None]).sum(0) / wb.sum(); z0, z1 = P[:, :, 2].min(), P[:, :, 2].max()
        pos = P.reshape(-1, 3); n = m * 3; col = np.zeros((n, 4)); a = np.zeros((n, 4)); b = np.zeros((n, 4)); d = np.zeros((n, 4))
        limbs = [dict(l, path=[fix(p) for p in l['path']]) for l in s.limbs]
        for l in limbs:
            seg = [np.linalg.norm(l['path'][i + 1] - l['path'][i]) for i in range(len(l['path']) - 1)]; l['len'] = sum(seg); l['seg'] = seg
        for i in range(n):
            t = i // 3; p = pos[i]; col[i] = (G[t], 1., s.Tone[t], Sh[t] / 255.); a[i] = (*mid[Sh[t]], rnd[Sh[t]])
            if Lb[t] < 0: b[i] = (*centre, (p[2] - z0) / max(z1 - z0, 1e-6)); d[i] = (0., BODY, 0., 0.)
            else:
                l = limbs[Lb[t]]; best = 1e9; along = 0.; run = 0.
                for j, sl in enumerate(l['seg']):
                    q0, q1 = l['path'][j], l['path'][j + 1]; u = float(np.clip(np.dot(p - q0, q1 - q0) / max(sl * sl, 1e-12), 0, 1)); dist = np.linalg.norm(p - (q0 + (q1 - q0) * u))
                    if dist < best: best = dist; along = (run + u * sl) / max(l['len'], 1e-9)
                    run += sl
                w = (1. if l['blend'] <= 0 else float(np.clip(along / l['blend'], 0, 1))) * l.get('gain', 1.)
                b[i] = (*l['path'][0], l['moment']); d[i] = (w, l['part'], l['side'], along)
        # shade of the creases: rays over the outside of every corner
        bvh = BVHTree.FromPolygons([tuple(p) for p in pos], [(3 * i, 3 * i + 1, 3 * i + 2) for i in range(m)]); rr = random.Random(7); dirs = []
        for i in range(20):
            u, v = (i + .5) / 20, rr.random() * 6.2831853; r2 = math.sqrt(u); dirs.append((r2 * math.cos(v), r2 * math.sin(v), math.sqrt(1 - u)))
        for t in range(m):
            nn = Nf[t]; ta = unit(np.cross(nn, (0, 1, 0) if abs(nn[1]) < .9 else (1, 0, 0))); tb = np.cross(nn, ta)
            for c3 in range(3):
                o = pos[t * 3 + c3] * .8 + C[t] * .2 + nn * .004; hit = 0.
                for dx, dy, dz in dirs:
                    dd = ta * dx + tb * dy + nn * dz; h = bvh.ray_cast(Vector(o), Vector(dd), .25)
                    if h[0] is not None: hit += 1. - .5 * h[3] / .25
                col[t * 3 + c3, 1] = float(np.clip(1. - 1.15 * hit / len(dirs), 0., 1.))
        D = dict(pos=pos.astype(np.float32), nrm=NN.reshape(-1, 3), col=col, uv0=a, uv1=b, uv2=d, piece=Pc, closed=list(s.closed), kind=k, level=s.level, shards=shards)
        return D


def check(D, name=''):
    """
    Counts the faces that do not look outwards, and checks the limits. A face is right when a ray from just outside it
    meets nothing of its own piece, and a ray from just inside it meets the far wall of the piece (or, at the open end of
    a tube, the whole piece lies behind it). Closed pieces must also have a volume above zero.
    """
    pos = D['pos'].astype(float); m = len(pos) // 3; P = pos.reshape(m, 3, 3); k = D['kind']; wrong = 0; hollow = 0
    N = np.cross(P[:, 1] - P[:, 0], P[:, 2] - P[:, 0]); area = np.linalg.norm(N, axis=1) / 2; N /= (area[:, None] * 2); C = P.mean(1)
    for pc in range(int(D['piece'].max()) + 1):
        idx = np.where(D['piece'] == pc)[0]
        if len(idx) == 0: continue
        vs = [tuple(p) for t in idx for p in P[t]]; bvh = BVHTree.FromPolygons(vs, [(3 * i, 3 * i + 1, 3 * i + 2) for i in range(len(idx))])
        for t in idx:
            out = False; back = False
            for c3 in range(3):
                o = C[t] * .7 + P[t, c3] * .3; dd = N[t]
                if bvh.ray_cast(Vector(o + N[t] * 1e-4), Vector(dd), 10.)[0] is not None: out = True
                if bvh.ray_cast(Vector(o - N[t] * 1e-4), Vector(-dd), 10.)[0] is not None: back = True
            behind = max(float(np.dot(N[t], q - C[t])) for u in idx for q in P[u]) < .003
            if out or not (back or behind):
                wrong += 1
                if os.environ.get('SWARM_WHY'): print('  wrong: piece %d of %d faces, hits outside %s, hits inside %s, at %s' % (pc, len(idx), out, back, np.round(C[t], 3)))
        if D['closed'][pc]:
            vol = sum(np.dot(P[t, 0], np.cross(P[t, 1], P[t, 2])) for t in idx) / 6.
            if vol <= 0: hollow += 1
    h = pos[:, 1].max() - pos[:, 1].min(); sh = np.round(D['col'][:, 3] * 255).astype(int); glow = D['col'][::3, 0]
    part = np.round(D['uv2'][:, 1]).astype(int); body = pos[part == BODY]; lo, hi = body.min(0) - .02, body.max(0) + .02; j = D['uv1'][part != BODY][:, :3]
    inside = bool(len(j) == 0 or ((j >= lo) & (j <= hi)).all()); w = D['uv2'][:, 0]
    ok = m <= LIMIT[D['level']] and wrong == 0 and hollow == 0 and abs(h - TALL[k]) < .1 * TALL[k] and sh.max() < D['shards'] and inside and w.min() >= 0 and w.max() <= 1 and np.isfinite(pos).all() and abs(pos[:, 1].min()) < 1e-4
    print('%s level %d: %d triangles (limit %d), height %.3f (%.2f), wide x %.2f z %.2f, shards used %d of %d, crystal share of area %.0f%%, wrong faces %d, pieces with wrong volume %d, joints inside %s, weights %.2f to %.2f  %s'
          % (name or NAMES[k], D['level'], m, LIMIT[D['level']], h, TALL[k], pos[:, 0].max() - pos[:, 0].min(), pos[:, 2].max() - pos[:, 2].min(), len(set(sh.tolist())), D['shards'],
             100 * (area * glow).sum() / area.sum(), wrong, hollow, inside, w.min(), w.max(), 'OK' if ok else 'FAILS'))
    return ok


def write(path, kind, shards, levels):
    with open(path, 'wb') as f:
        f.write(b'SWM2'); f.write(struct.pack('<4i', kind, shards, len(levels), 0))
        for D in levels:
            n = len(D['pos']); rec = np.zeros(n, REC); rec['p'] = D['pos']; rec['n'] = D['nrm']; rec['c'] = np.clip(np.round(D['col'] * 255), 0, 255); rec['a'] = D['uv0']; rec['b'] = D['uv1']; rec['d'] = D['uv2']
            f.write(struct.pack('<i', n)); f.write(rec.tobytes())
    return os.path.getsize(path)


def read(path):
    """reads a baked body back: a list of levels with only what the game gets"""
    raw = open(path, 'rb').read(); assert raw[:4] == b'SWM2'; kind, shards, count, _ = struct.unpack_from('<4i', raw, 4); at = 20; out = []
    for l in range(count):
        n = struct.unpack_from('<i', raw, at)[0]; at += 4; rec = np.frombuffer(raw, REC, n, at); at += n * REC.itemsize
        out.append(dict(pos=rec['p'].astype(float), nrm=rec['n'].astype(float), col=rec['c'].astype(float) / 255., uv0=rec['a'].astype(float), uv1=rec['b'].astype(float), uv2=rec['d'].astype(float), kind=kind, level=l, shards=shards))
    return out


def swing_angle(kind, joint_y):
    """the swing in radians that lets a foot stand still on the ground (half a stride in half a step), at most 0.6"""
    return min(.6, math.asin(min(.95, STRIDE[kind] / (4. * max(joint_y, .05)))))


def bend(D, walked=0., jaw=0., look=0., orbit=0., lift=.35):
    """
    Moves a baked body with nothing but its channels, the way a shader can:
      t = walked / stride + moment;  limb: p' = joint + Rx(A sin(2 pi t) weight) (p - joint) + up * lift * joint.y * max(0, -cos(2 pi t)) * along * weight
      jaw: side 0 turns about x by jaw * 0.6 * weight (a jaw that points forward drops), else about y by side * jaw * 0.6 * weight
      head: turns about y by look; loose stones: turn about y by orbit and bob by their moment
    A = min(0.6, asin(stride / (4 joint.y))): up to 0.6 a foot on the ground does not slide.
    """
    pos = D['pos'].copy(); k = D['kind']
    for i in range(len(pos)):
        w, part, side, along = D['uv2'][i]; part = int(round(part))
        if part == BODY: continue
        j = D['uv1'][i, :3]; t = walked / STRIDE[k] + D['uv1'][i, 3]; p = pos[i] - j
        if part == LIMB:
            a = swing_angle(k, j[1]) * math.sin(6.2831853 * t) * w; c, s = math.cos(a), math.sin(a)
            p = np.array([p[0], p[1] * c - p[2] * s, p[1] * s + p[2] * c]); p[1] += lift * j[1] * max(0., -math.cos(6.2831853 * t)) * along * w
        elif part == JAW:
            a = jaw * .6 * w * (side if side != 0 else 1.); c, s = math.cos(a), math.sin(a)
            p = np.array([p[0], p[1] * c - p[2] * s, p[1] * s + p[2] * c]) if side == 0 else np.array([p[0] * c + p[2] * s, p[1], -p[0] * s + p[2] * c])
        elif part == HEAD:
            c, s = math.cos(look * w), math.sin(look * w); p = np.array([p[0] * c + p[2] * s, p[1], -p[0] * s + p[2] * c])
        else:
            c, s = math.cos(orbit), math.sin(orbit); p = np.array([p[0] * c + p[2] * s, p[1] + .05 * math.sin(6.2831853 * (D['uv1'][i, 3] + orbit)), -p[0] * s + p[2] * c])
        pos[i] = p + j
    return pos


def explode(D, far=.3):
    """every shard flies away from the middle of the body, turning a little, by the channels alone"""
    pos = D['pos'].copy(); mids = D['uv0'][:, :3]; c = np.array([0, D['pos'][:, 1].max() * .45, 0])
    for i in range(len(pos)):
        m = mids[i]; r = D['uv0'][i, 3]; out = unit(m - c); a = (r - .5) * 1.6; cs, sn = math.cos(a), math.sin(a); p = pos[i] - m
        p = np.array([p[0] * cs + p[2] * sn, p[1], -p[0] * sn + p[2] * cs]); pos[i] = m + p + out * far * (.7 + .6 * r)
    return pos


def shown(D, kind=None, grey=False):
    """the colours of a quick look as the screen shows them: dark matt body, crystal of the family, hot in its creases"""
    k = D['kind'] if kind is None else kind; g = D['col'][:, 0:1]; ao = D['col'][:, 1:2]; tone = D['col'][:, 2:3]
    if grey: return np.clip(np.ones((len(g), 3)) * .5 * (.45 + .55 * ao) * (.85 + .3 * tone), 0, 1)
    dark = np.array([.17, .16, .18]) * (.6 + .8 * tone) * (.35 + .65 * ao)
    hot = .8 * (1 - ao) ** 2; cry = (np.array(HOT[k]) * hot + np.array(TINT[k]) * (1 - hot)) * (.55 + .5 * tone)
    return np.clip(dark * (1 - g) + cry * 1.2 * g, 0, 1)


def to_object(name, pos, colours, at=(0, 0, 0)):
    """a Blender object of loose triangles; game x, y, z becomes Blender x, z, y, so the corners turn the other way"""
    n = len(pos) // 3; V = np.asarray(pos)[:, [0, 2, 1]] + np.array(at); me = bpy.data.meshes.new(name)
    me.from_pydata(V.tolist(), [], [(3 * i, 3 * i + 2, 3 * i + 1) for i in range(n)]); me.update()
    a = me.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT'); c = np.ones((len(V), 4)); c[:, :3] = np.asarray(colours) ** 2.2; a.data.foreach_set('color', c.astype(np.float32).ravel())
    o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); return o


def stage(world=(.50, .52, .55), black=False):
    """an empty scene for a quick picture: one sided faces, so a face that looks inwards shows as a hole"""
    sc = bpy.context.scene
    for o in list(sc.objects): bpy.data.objects.remove(o)
    sc.render.engine = 'BLENDER_WORKBENCH'; sh = sc.display.shading; sh.light = 'FLAT' if black else 'STUDIO'; sh.color_type = 'SINGLE' if black else 'VERTEX'; sh.single_color = (0, 0, 0)
    sh.show_cavity = False; sh.show_shadows = not black; sh.shadow_intensity = .45; sh.show_backface_culling = True; sh.show_specular_highlight = False; sh.show_object_outline = False
    sc.display.light_direction = (-.45, .35, .82); sc.display.render_aa = '8'
    if sc.world is None: sc.world = bpy.data.worlds.new('w')
    sc.world.color = (1, 1, 1) if black else world; sc.view_settings.view_transform = 'Standard'; sc.render.film_transparent = False; sc.render.image_settings.file_format = 'PNG'
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.clip_start = .05; cam.data.clip_end = 400
    return sc, cam


def ground(size=60., colour=(.42, .40, .36), z=0.):
    me = bpy.data.meshes.new('ground'); me.from_pydata([(-size, -size, z), (size, -size, z), (size, size, z), (-size, size, z)], [], [(0, 1, 2, 3)])
    a = me.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT'); a.data.foreach_set('color', np.array([(*colour, 1.)] * 4, np.float32).ravel())
    o = bpy.data.objects.new('ground', me); bpy.context.scene.collection.objects.link(o); return o


def shoot(sc, cam, path, target, direction, width=None, fov=None, distance=50., res=(1600, 900)):
    """target and direction in Blender axes; width in metres for a flat view, or fov (upright, degrees) and distance"""
    d = Vector(direction).normalized(); cam.location = Vector(target) + d * distance; cam.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler()
    sc.render.resolution_x, sc.render.resolution_y = res; sc.render.resolution_percentage = 100
    if fov is None: cam.data.type = 'ORTHO'; cam.data.ortho_scale = width
    else: cam.data.type = 'PERSP'; cam.data.sensor_fit = 'VERTICAL'; cam.data.angle_y = math.radians(fov)
    os.makedirs(os.path.dirname(path), exist_ok=True); sc.render.filepath = path; bpy.ops.render.render(write_still=True)


def load(path):
    im = bpy.data.images.load(path); w, h = im.size; a = np.array(im.pixels[:], np.float32).reshape(h, w, 4)[::-1].copy(); bpy.data.images.remove(im); return a


def save(a, path):
    h, w = a.shape[:2]; im = bpy.data.images.new('out', w, h, alpha=True); im.pixels.foreach_set(np.ascontiguousarray(a[::-1]).astype(np.float32).ravel())
    im.filepath_raw = path; im.file_format = 'PNG'; im.save(); bpy.data.images.remove(im)


def bake(kind, build, shards):
    """builds both levels, checks them and writes the .bytes; the folder comes after -- on the command line"""
    args = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    out = args[0] if args else os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', '..', 'Assets', 'NeonSyndicate', 'Resources', 'Look', 'Kit')
    levels = [build(l).done(shards) for l in (0, 1)]; ok = all([check(D) for D in levels]); os.makedirs(out, exist_ok=True)
    path = os.path.join(out, 'swarm_%s.bytes' % NAMES[kind]); size = write(path, kind, shards, levels); back = read(path)
    same = all(np.abs(back[l]['pos'] - levels[l]['pos']).max() < 1e-6 and np.abs(back[l]['uv2'] - levels[l]['uv2']).max() < 1e-6 for l in (0, 1))
    print('%s: %d bytes, %d shards, read back %s, %s' % (path, size, shards, 'the same' if same else 'DIFFERENT', 'all checks passed' if ok and size < 200000 else 'CHECK FAILED'))
    return levels
