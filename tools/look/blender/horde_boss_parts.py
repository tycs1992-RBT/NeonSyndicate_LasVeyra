"""Look Revamp, sprint F2: what the breach has grown on the five horde bosses (read in the game by HordeBossLook.cs).

blender -b --factory-startup -t 4 -P horde_boss_parts.py -- <out folder for the .bytes>

Every boss wears an existing creature body (HordeBossRules.Look) and three rigid parts on its bones:
  horde_<boss>_back   the big shape that makes the outline (kiln, masts, hump, fan, split shell)
  horde_<boss>_crown  what it wears on its head (the Tear: a ring of shards around it)
  horde_<boss>_core   the glowing breach core in its setting
Slots: rock (dark breach rock), crystal (the crystal of the family), lamp (the lit core). Two slots a part at most, so a boss
costs six draw calls more than its body. One level of detail only: there is one boss at a time and it is never far away.

Numbers below are in the game's space (x right, y up, z forward, metres) on the body as HordeBossRules.Look builds it with the
seed 61724 + tier * 97; BONES holds where the bones stand at rest, and every part is written around its own bone.
Every piece is a closed solid whose faces look outwards (the game draws one side of a face only).
"""
import sys, os, math
import numpy as np
sys.dont_write_bytecode = True
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import kitlib

PI = math.pi
NAMES = {1: 'gleaner', 2: 'brood', 3: 'maw', 4: 'matron', 5: 'tear'}
BONES = {
    1: {'Spine': (0, 1.43, 0.66), 'Head': (0, 2.05, 2.05), 'Chest': (0, 1.46, 1.22), 'Pelvis': (0, 1.54, -1.07)},
    2: {'Spine': (0, 2.09, 0.91), 'Head': (0, 4.07, 3.22), 'Chest': (0, 2.09, 1.65), 'Pelvis': (0, 2.20, -1.38)},
    3: {'Spine': (0, 1.98, 0.83), 'Head': (0, 2.62, 2.17), 'Chest': (0, 1.98, 1.49), 'Pelvis': (0, 2.08, -1.17)},
    4: {'Spine': (0, 1.34, 0.89), 'Head': (0, 1.72, 4.06), 'Chest': (0, 1.19, 1.61), 'Pelvis': (0, 1.09, -1.30)},
    5: {'Core': (0, 3.75, 0.0)},
}


def A(x, y, z):
    """a point or a direction of the game's space, in the builder's (z up, y forward)"""
    return np.array([x, z, y], float)


def U(v):
    v = np.asarray(v, float); return v / (np.linalg.norm(v) + 1e-12)


def frame(d):
    d = U(d); up = np.array([0, 0, 1.]) if abs(d[2]) < .9 else np.array([1., 0, 0]); a = U(np.cross(up, d)); return d, a, np.cross(d, a)


def outward(V, F):
    """turns every face of a convex (or star shaped) solid so that it looks away from the middle"""
    V = np.asarray(V, float); F = np.asarray(F, int); c = V.mean(0)
    n = np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]]); m = V[F].mean(1) - c
    bad = (n * m).sum(1) < 0; F[bad] = F[bad][:, ::-1]; return V, F


class Grow:
    """Pieces of one part, placed in the game's space and written around the part's bone."""

    def __init__(s, kit, bone):
        s.k = kit; s.o = A(*bone); s.rng = np.random.default_rng(kit.rng.integers(1 << 30))

    def put(s, slot, V, F, smooth=False, rnd=None):
        V, F = outward(V, F); s.k.add(V - s.o, F, rnd, smooth, slot)

    def shard(s, slot, p, d, L, r, n=6, tip=.3, foot=.75, flat=1., roll=0.):
        """a grown crystal: a prism from p along d, L long, r thick, with a pointed end; flat < 1 makes a blade"""
        d, a, b = frame(d); an = roll + np.arange(n) * 2 * PI / n
        ring = np.cos(an)[:, None] * a * flat + np.sin(an)[:, None] * b
        V = np.concatenate([p + ring * r * foot, p + d * L * (1 - tip) + ring * r, [p + d * L], [p - d * r * .2]])
        F = [(i, (i + 1) % n, n + (i + 1) % n) for i in range(n)] + [(i, n + (i + 1) % n, n + i) for i in range(n)]
        F += [(n + i, n + (i + 1) % n, 2 * n) for i in range(n)] + [((i + 1) % n, i, 2 * n + 1) for i in range(n)]
        s.put(slot, V, F)

    def blob(s, slot, c, rad, sub=2, rough=.22, freq=1.6, smooth=True):
        """a lump of rock"""
        V, F = _ico(sub); rad = np.broadcast_to(np.asarray(rad, float), (3,))
        V = V * (1 + rough * kitlib.fbm(V * freq + s.rng.random(3) * 40, 1., 3))[:, None]
        s.put(slot, c + V * A(*rad), F, smooth)

    def slab(s, slot, pts, thick):
        """a flat plate: the outline pts (a convex ring of points) pushed out to both sides"""
        P = np.asarray(pts, float); n = len(P); c = P.mean(0)
        nrm = U(np.cross(P[1] - P[0], P[2] - P[0])); V = np.concatenate([P + nrm * thick / 2, P - nrm * thick / 2, [c + nrm * thick * .9], [c - nrm * thick * .9]])
        F = [(i, (i + 1) % n, 2 * n) for i in range(n)] + [(n + (i + 1) % n, n + i, 2 * n + 1) for i in range(n)]
        F += [(i, n + i, n + (i + 1) % n) for i in range(n)] + [(i, n + (i + 1) % n, (i + 1) % n) for i in range(n)]
        s.put(slot, V, F)

    def pane(s, slot, p, d, w, L, wide, thick, point=.22, lean=0.):
        """a tall cut pane of glass standing at p along d, wide across w"""
        d = U(d); w = U(np.asarray(w, float) - d * np.dot(w, d)); h = wide / 2
        pts = [p - w * h * .55, p + w * h * .55, p + d * L * .45 + w * h, p + d * L * (1 - point) + w * h * (.8 + lean), p + d * L + w * h * lean * 2, p + d * L * (1 - point * 1.3) - w * h * (.8 - lean), p + d * L * .4 - w * h]
        s.slab(slot, pts, thick)

    def limb(s, slot, path, rad, seg=6):
        """a bent rib or branch of rock along a path of points"""
        P = np.asarray(path, float); n = len(P); rad = np.broadcast_to(np.asarray(rad, float), (n,))
        T = np.gradient(P, axis=0); T /= np.linalg.norm(T, axis=1, keepdims=True) + 1e-9
        up = np.array([0, 0, 1.]) if abs(T[0, 2]) < .9 else np.array([1., 0, 0]); R = []
        for t in T: up = U(up - t * (up @ t)); R.append(up.copy())
        R = np.array(R); S = np.cross(T, R); an = np.arange(seg) * 2 * PI / seg
        V = (P[:, None] + rad[:, None, None] * (np.cos(an)[None, :, None] * R[:, None] + np.sin(an)[None, :, None] * S[:, None])).reshape(-1, 3)
        V = np.concatenate([V, [P[0] - T[0] * rad[0] * .5], [P[-1] + T[-1] * rad[-1] * .8]])
        F = []
        for i in range(n - 1):
            for j in range(seg):
                a, b, c, e = i * seg + j, i * seg + (j + 1) % seg, (i + 1) * seg + (j + 1) % seg, (i + 1) * seg + j
                F += [(a, b, c), (a, c, e)]
        F += [((j + 1) % seg, j, n * seg) for j in range(seg)] + [((n - 1) * seg + j, (n - 1) * seg + (j + 1) % seg, n * seg + 1) for j in range(seg)]
        # A bent tube is no convex solid: its faces are turned one by one, away from the path.
        V = np.asarray(V, float); F = np.asarray(F, int); mid = V[F].mean(1); near = P[np.argmin(((mid[:, None] - P[None]) ** 2).sum(2), axis=1)]
        nrm = np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]]); side = (nrm * (mid - near)).sum(1)
        ends = np.arange(len(F)) >= (n - 1) * seg * 2; cap = np.where((np.arange(len(F)) < (n - 1) * seg * 2 + seg)[:, None], -T[0][None], T[-1][None])
        side = np.where(ends, (nrm * cap).sum(1), side); F[side < 0] = F[side < 0][:, ::-1]
        s.k.add(V - s.o, F, None, True, slot)

    def gem(s, slot, c, rad, n=8):
        """the lit core: a cut stone with a belt of n faces"""
        rad = np.broadcast_to(np.asarray(rad, float), (3,)); an = np.arange(n) * 2 * PI / n; V = []
        for h, r in ((.55, .62), (0., 1.), (-.55, .62)): V += [(math.cos(a + (.5 * PI / n if h else 0)) * r, h, math.sin(a + (.5 * PI / n if h else 0)) * r) for a in an]
        V += [(0, 1., 0), (0, -1., 0)]; V = np.array(V); F = []
        for k in (0, 1):
            for i in range(n): a, b, c2, e = k * n + i, k * n + (i + 1) % n, (k + 1) * n + (i + 1) % n, (k + 1) * n + i; F += [(a, b, c2), (a, c2, e)]
        F += [(i, (i + 1) % n, 3 * n) for i in range(n)] + [(2 * n + i, 2 * n + (i + 1) % n, 3 * n + 1) for i in range(n)]
        s.put(slot, c + np.array([A(*(v * rad)) for v in V]), F)


def _ico(sub):
    t = (1 + 5 ** .5) / 2
    V = [(-1, t, 0), (1, t, 0), (-1, -t, 0), (1, -t, 0), (0, -1, t), (0, 1, t), (0, -1, -t), (0, 1, -t), (t, 0, -1), (t, 0, 1), (-t, 0, -1), (-t, 0, 1)]
    F = [(0, 11, 5), (0, 5, 1), (0, 1, 7), (0, 7, 10), (0, 10, 11), (1, 5, 9), (5, 11, 4), (11, 10, 2), (10, 7, 6), (7, 1, 8), (3, 9, 4), (3, 4, 2), (3, 2, 6), (3, 6, 8), (3, 8, 9), (4, 9, 5), (2, 4, 11), (6, 2, 10), (8, 6, 7), (9, 8, 1)]
    V = [U(v) for v in V]
    for _ in range(sub):
        mid = {}; G = []

        def m(a, b):
            key = (min(a, b), max(a, b))
            if key not in mid: V.append(U(V[a] + V[b])); mid[key] = len(V) - 1
            return mid[key]
        for a, b, c in F: ab, bc, ca = m(a, b), m(b, c), m(c, a); G += [(a, ab, ca), (b, bc, ab), (c, ca, bc), (ab, bc, ca)]
        F = G
    return np.array(V), np.array(F)


# ====================================================================== 1. the Gleaner: a kiln on its back

def gleaner_back(k):
    """a low broad shell of basalt plates with an open kiln mouth in it, and a fan of ember crystal behind the fire"""
    g = Grow(k, BONES[1]['Spine']); c = A(0, 1.86, -0.15)
    g.blob('rock', c + A(0, -.10, -.25), (1.30, .72, 2.05), 3, .14)
    # The plates: three rows down each side, each lying over the next like the stones of a roof, wider towards the ground.
    for side in (-1, 1):
        for row, (x, y, lean) in enumerate(((.66, .60, .45), (1.16, .26, .85), (1.52, -.26, 1.22))):
            for i in range(5):
                z = 1.22 - .80 * i + .14 * row; big = (1 - .06 * abs(i - 1.5)) * (1 + .08 * row)
                out = A(side * math.sin(lean), math.cos(lean), 0); down = U(A(side * math.cos(lean), -math.sin(lean), -.22)); along = A(0, 0, 1)
                q = c + A(side * x, y, z) + out * (.09 + .03 * (i % 2))
                pts = [q - along * .47 * big - down * .40, q + along * .47 * big - down * .40, q + along * .52 * big + down * .26, q + along * .10 + down * .74 * big, q - along * .46 * big + down * .36]
                g.slab('rock', pts, .17)
                if (i + row) % 2 == 0:      # ember that grows out from under a plate
                    g.shard('crystal', q + down * .50 + out * .02, U(down * .9 + out * .55 - along * .35), .46 + .16 * row, .115, 5, .5, .75, .6, i)
    # The mouth of the kiln: a crater of leaning stones round the fire, higher behind it.
    n = 10
    for i in range(n):
        a = i * 2 * PI / n + .16; ca, sa = math.cos(a), math.sin(a); rear = -sa * .5 + .5
        g.shard('rock', c + A(ca * .84, .34, sa * 1.00 - .03), A(ca * .62, 1., sa * .55 - .10 * rear), 1.10 + .42 * rear + .12 * (i % 2), .30, 6, .34, .95, .72, a)
    # The fan behind the fire: nine long leaves, seen over the back from in front.
    for i in range(9):
        u = (i - 4) / 4.; l = 2.75 - .95 * abs(u) ** 1.4 + .16 * (i % 2)
        g.shard('crystal', c + A(u * 1.02, .42 - .16 * abs(u), -1.18 + .34 * u * u), A(u * .92, 1., -.58), l, .27 - .05 * abs(u), 6, .42, .62, .58, .3 * i)
    for i in range(5):      # and down along the tail
        g.shard('crystal', c + A(.10 * (-1) ** i, .40 - .17 * i, -1.75 - .40 * i), A(.22 * (-1) ** i, .78, -.85), 1.25 - .19 * i, .20 - .022 * i, 5, .45, .65, .62, i)
    # The shoulders: blades that point ahead and out, so the front reads broad.
    for side in (-1, 1):
        for i, (l, r) in enumerate(((1.45, .21), (1.15, .18), (.85, .15))):
            g.shard('crystal', c + A(side * (1.12 + .10 * i), .42 - .26 * i, 1.05 - .42 * i), A(side * 1.05, .72 - .16 * i, .48 - .2 * i), l, r, 6, .45, .66, .60, i)


def gleaner_core(k):
    g = Grow(k, BONES[1]['Spine']); c = A(0, 1.86, -0.15)
    g.gem('lamp', c + A(0, 1.05, -.03), (.60, .74, .66), 8)
    for i in range(6):
        a = i * 2 * PI / 6 + .3; g.blob('rock', c + A(math.cos(a) * .50, .34, math.sin(a) * .66), (.30, .22, .32), 1, .3)


def gleaner_crown(k):
    """two raking jaws of stone with ember teeth, a brow plate and a short crest"""
    g = Grow(k, BONES[1]['Head']); h = A(0, 2.05, 2.05)
    g.blob('rock', h + A(0, .30, .06), (.56, .24, .62), 2, .22)
    for side in (-1, 1):
        path = [h + A(side * x, y, z) for x, y, z in ((.38, -.12, .20), (.98, -.10, .62), (1.34, -.32, 1.20), (1.22, -.62, 1.82), (.70, -.86, 2.28))]
        g.limb('rock', path, (.30, .31, .27, .20, .11), 7)
        g.shard('crystal', path[-1] + (path[-1] - path[-2]) * -.25, A(-side * .75, -.18, .62), .86, .17, 6, .5, .8, .7, .2)
        for i, (t, l) in enumerate(((1.35, .42), (2.1, .52), (2.85, .58), (3.45, .50))):
            e = int(t); q = path[e] * (1 - (t - e)) + path[min(e + 1, 4)] * (t - e)
            g.shard('crystal', q, A(-side * .95, -.30, .25 + .1 * i), l, .115, 5, .55, .8, .7, i)
        g.shard('crystal', h + A(side * .42, .38, -.05), A(side * .85, .85, -.62), 1.18, .17, 6, .45, .65, .6, .4)
        g.shard('crystal', h + A(side * .24, .46, .02), A(side * .38, 1., -.72), .92, .14, 5, .45, .65, .6, .9)
    g.shard('crystal', h + A(0, .48, .10), A(0, 1., -.60), 1.05, .15, 6, .45, .65, .6, .1)


# ====================================================================== 2. the Static Brood: antlers and masts

def antler(g, p, side):
    """a heavy horn that jumps like lightning, with long tines that reach ahead and up"""
    beam = [p + A(side * x, y, z) for x, y, z in ((0, 0, 0), (.52, .34, .12), (.62, .92, -.10), (1.22, 1.18, .06), (1.26, 1.86, -.14), (1.78, 2.42, .02))]
    g.limb('rock', beam[:3], (.17, .16, .12), 6)
    for i in range(1, len(beam) - 1): d = beam[i + 1] - beam[i]; g.shard('crystal', beam[i] - d * .10, d, np.linalg.norm(d) * (1.24 if i < len(beam) - 2 else 1.45), .185 - .022 * i, 6, .30, .85, .72)
    for i, (at, d, l) in enumerate(((1, A(side * .25, .35, 1.), .85), (2, A(side * -.25, 1., .45), .95), (3, A(side * .70, .30, .85), 1.0), (3, A(side * 1., .35, -.30), .80), (4, A(side * -.35, 1., .25), .92), (4, A(side * .9, .45, .5), .80))):
        g.shard('crystal', beam[at], d, l, .115, 5, .45, .75, .7, i)


def bolt(g, p, d, side, L, w, th):
    """a flat blade in the shape of a bolt of lightning: three stretches, each jumps back before it goes on"""
    d = U(d); side = np.asarray(side, float); e = U(side - d * np.dot(side, d))
    a = p; b = a + d * .44 * L + e * .20 * L; h = e * w / 2
    g.slab('crystal', [a - h * .8, a + h * .8, b + h, b - h], th)
    a = b - e * .23 * L - d * .07 * L; b = a + d * .40 * L + e * .19 * L; h = e * w * .42
    g.slab('crystal', [a - h, a + h, b + h, b - h], th * .85)
    a = b - e * .19 * L - d * .06 * L; h = e * w * .36
    g.slab('crystal', [a - h, a + h, a + d * .42 * L + e * .17 * L], th * .7)


def brood_crown(k):
    g = Grow(k, BONES[2]['Head']); h = A(0, 4.18, 3.26)
    g.blob('rock', h + A(0, .10, -.02), (.30, .16, .36), 1, .25)
    antler(g, h + A(-.16, .16, -.04), -1); antler(g, h + A(.16, .16, -.04), 1)


def brood_back(k):
    """a ridge of bolts from the neck to the hips, two great ones over the shoulders"""
    g = Grow(k, BONES[2]['Spine'])
    for i in range(8):
        t = i / 7.; z = 1.30 - 3.05 * t; odd = (-1) ** i; p = A(.10 * odd, 2.62 - .14 * t, z)
        g.blob('rock', p, (.34, .20, .30), 1, .3)
        turn = .75 * odd; bolt(g, p, A(.36 * odd, 1., -.30 - .30 * t), A(math.sin(turn), 0, -math.cos(turn)), 1.75 + 1.25 * math.sin(PI * (.15 + .7 * t)), .46, .13)
    for side in (-1, 1):
        p = A(side * .52, 2.62, 1.00); g.blob('rock', p, (.36, .30, .42), 1, .28)
        bolt(g, p, A(side * .95, 1., -.12), A(side * .8, -.6, -.4), 2.7, .56, .16)
        for i, (l, z) in enumerate(((1.15, .55), (.95, .15), (.8, -.3))): g.shard('crystal', A(side * (.58 + .06 * i), 2.42, z), A(side * 1., .42, -.40), l, .13, 5, .45, .7, .65, i)


def brood_core(k):
    g = Grow(k, BONES[2]['Chest']); c = A(0, 2.12, 2.26)
    g.gem('lamp', c, (.36, .40, .36), 8)
    for i in range(5):
        a = i * 2 * PI / 5; d = A(math.cos(a), math.sin(a), 0); g.limb('rock', [c + d * .46 + A(0, 0, -.42), c + d * .52 + A(0, 0, -.05), c + d * .36 + A(0, 0, .30)], (.085, .07, .04), 5)
    g.blob('rock', c + A(0, .02, -.42), (.42, .40, .22), 1, .25)


# ====================================================================== 3. the Hollow Maw: a hood of heavy blocks

def tusk(g, path, r0, r1):
    """a bent fang: a chain of cut crystals along a path, thick at the root and thin at the point"""
    n = len(path) - 1
    for i in range(n):
        d = path[i + 1] - path[i]; r = r0 + (r1 - r0) * i / max(1, n - 1)
        g.shard('crystal', path[i] - U(d) * r * .3, d, np.linalg.norm(d) * (1.18 if i < n - 1 else 1.0), r, 5, .22 if i < n - 1 else .7, .85, 1, i * .9)


def maw_crown(k):
    g = Grow(k, BONES[3]['Head']); h = A(0, 2.62, 2.17)
    # A second jaw around the head: six bent fangs from a collar of rock, closing in front of the snout.
    for s in (-1, 1):
        for row, (y0, y1, y2, out, l) in enumerate(((.62, 1.05, .55, 1.05, 1.0), (-.05, -.05, -.10, 1.45, 1.12), (-.75, -1.20, -.75, 1.10, .96))):
            p0 = h + A(s * .62, y0, -.10)
            path = [p0, h + A(s * out * .82, (y0 + y1) / 2, .55 * l), h + A(s * out, y1, 1.30 * l), h + A(s * out * .80, (y1 + y2) / 2 + (y1 - y2) * .15, 2.00 * l), h + A(s * out * .42, y2, 2.55 * l)]
            tusk(g, path, .25 - .03 * (row == 2), .10)
            g.blob('rock', p0, (.36, .36, .32), 1, .3)
    for i in range(7):
        a = PI * (-.25 + 1.5 * i / 6); g.blob('rock', h + A(math.cos(a) * .74, .05 + math.sin(a) * .62, -.22), (.30, .30, .26), 1, .3)
    for i in range(6):
        a = PI * (-.12 + 1.24 * i / 5); ca, sa = math.cos(a), math.sin(a)
        g.shard('crystal', h + A(ca * .78, .05 + sa * .66, -.25), A(ca, sa + .2, -.75), .62 + .22 * (i % 2), .20, 5, .3, .7, .9, i)


def maw_back(k):
    g = Grow(k, BONES[3]['Chest'])
    g.blob('rock', A(0, 2.72, .40), (.95, .50, 1.25), 2, .28)
    for i, (x, z, l, r) in enumerate(((0, .95, 1.7, .46), (-.5, .55, 1.5, .40), (.5, .50, 1.55, .40), (0, .05, 2.5, .58), (-.6, -.3, 1.6, .40), (.6, -.35, 1.7, .40), (0, -.75, 1.9, .46), (-.3, -1.2, 1.1, .32), (.3, -1.25, 1.15, .32))):
        g.shard('crystal', A(x, 2.80, z), A(x * .7, 1., -.45 - .1 * i * .3), l, r, 5, .25, .72, .85, i * 1.3)
    for i in range(7):
        a = i * 2 * PI / 7; g.shard('crystal', A(math.cos(a) * .85, 2.75, .35 + math.sin(a) * 1.15), A(math.cos(a), .45, math.sin(a)), .6, .17, 5, .4, .7, 1, i)


def maw_core(k):
    g = Grow(k, BONES[3]['Chest']); c = A(0, 1.55, 2.12)
    g.gem('lamp', c, (.42, .46, .40), 8)
    for i in range(6):
        a = i * 2 * PI / 6 + .5; d = A(math.cos(a), math.sin(a), 0); g.shard('rock', c + d * .44 + A(0, 0, -.25), d * .35 + A(0, 0, 1.), .78, .15, 4, .5, .8)
    g.blob('rock', c + A(0, .05, -.40), (.55, .52, .26), 1, .25)


# ====================================================================== 4. the Mirror Matron: a fan of panes

def matron_back(k):
    g = Grow(k, BONES[4]['Spine']); c = A(0, 1.72, .30)
    g.blob('rock', c + A(0, .0, -.05), (.85, .34, 1.0), 2, .25)
    n = 11
    for i in range(n):          # the great fan, seen whole from the front and from behind
        a = PI * (.5 + .42 * (i - (n - 1) / 2) / ((n - 1) / 2)); ca, sa = math.cos(a), math.sin(a); mid = 1 - abs(i - (n - 1) / 2) / ((n - 1) / 2)
        d = A(ca, sa, -.16 - .10 * mid); g.pane('crystal', c + A(ca * .30, .12, 0), d, A(-sa, ca, 0), 2.7 + 1.1 * mid + .25 * (i % 2), .62 + .12 * mid, .075, .2, .12 * (1 if i % 2 else -1))
    for i in range(8):          # a second, lower row that leans back: the fan has depth from the side
        a = PI * (.5 + .36 * (i - 3.5) / 3.5); ca, sa = math.cos(a), math.sin(a)
        d = A(ca * .8, sa * .8, -.75); g.pane('crystal', c + A(ca * .30, .10, -.42), d, A(-sa, ca, 0), 1.9 + .35 * (i % 3), .50, .065, .25, .1)
    for i in range(6):          # and short blades down the spine behind it
        z = -.95 - .45 * i; g.pane('crystal', A(0, 1.60 - .05 * i, z), A(0, 1., -.45), A(0, 0, 1.), 1.05 - .11 * i, .42, .07, .3)
        g.blob('rock', A(0, 1.55 - .05 * i, z), (.22, .14, .24), 1, .3)
    for s in (-1, 1): g.limb('rock', [c + A(s * .25, .05, .12), c + A(s * .55, .30, .05), c + A(s * .92, .50, -.05)], (.13, .11, .07), 5)


def matron_crown(k):
    g = Grow(k, BONES[4]['Head']); h = A(0, 1.72, 4.06)
    g.limb('rock', [h + A(-.36, .16, .05), h + A(-.2, .34, .12), h + A(0, .40, .15), h + A(.2, .34, .12), h + A(.36, .16, .05)], .07, 5)
    for i, x in enumerate((-.34, -.18, 0, .18, .34)):
        g.pane('crystal', h + A(x, .32 - abs(x) * .4, .10), A(x * 1.1, 1., -.55), A(1, 0, 0), 1.25 - abs(x) * 1.3, .20, .05, .35)


def matron_core(k):
    g = Grow(k, BONES[4]['Spine']); c = A(0, 2.42, .72)
    g.gem('lamp', c, (.56, .62, .24), 6)
    for i in range(6):
        a = i * 2 * PI / 6 + PI / 6; d = A(math.cos(a), math.sin(a), 0); g.shard('rock', c + d * .58 + A(0, 0, -.14), d * .55 + A(0, 0, .8), .56, .15, 4, .5, .8)
    g.limb('rock', [A(0, 1.75, .55), A(0, 2.0, .58), c + A(0, -.1, -.24)], (.24, .20, .17), 5)


# ====================================================================== 5. the Tear Itself: a split shell and a ring

def tear_back(k):
    g = Grow(k, BONES[5]['Core']); c = A(0, 4.05, 0)
    for s in (-1, 1):
        # One half of the shell: stacked bent plates of rock, far from the core in the middle, meeting above and below.
        hs = np.linspace(-2.35, 2.85, 9)
        for i in range(len(hs) - 1):
            t0, t1 = hs[i] / 2.6, hs[i + 1] / 2.6; x0 = .30 + 1.25 * max(0, 1 - t0 * t0) ** .7; x1 = .30 + 1.25 * max(0, 1 - t1 * t1) ** .7; w0 = .25 + .62 * max(0, 1 - t0 * t0) ** .5; w1 = .25 + .62 * max(0, 1 - t1 * t1) ** .5
            V = [c + A(s * (x0 + dx), hs[i] - .02, dz * w0) for dx, dz in ((0, -1), (.34, -.7), (.42, 0), (.34, .7), (0, 1), (-.10, 0))] + [c + A(s * (x1 + dx), hs[i + 1] + .02, dz * w1) for dx, dz in ((0, -1), (.34, -.7), (.42, 0), (.34, .7), (0, 1), (-.10, 0))]
            F = [(j, (j + 1) % 6, 6 + (j + 1) % 6) for j in range(6)] + [(j, 6 + (j + 1) % 6, 6 + j) for j in range(6)] + [(0, 2, 1), (0, 3, 2), (0, 4, 3), (0, 5, 4), (6, 7, 8), (6, 8, 9), (6, 9, 10), (6, 10, 11)]
            V = np.array(V); V += A(s * .05 * math.sin(i * 2.1), 0, .06 * math.cos(i * 1.7)); g.put('rock', V, F)
        # Crystal grown out of the torn edge of each half, pointing at the other half, and long spikes above.
        for i in range(9):
            y = -1.9 + .52 * i; t = y / 2.6; x = .30 + 1.25 * max(0, 1 - t * t) ** .7
            g.shard('crystal', c + A(s * (x - .02), y, .12 * (1 if i % 2 else -1)), A(-s, .15 * (1 if i % 2 else -1), 0), .34 + .22 * (i % 3), .15, 5, .5, .8, 1, i)
        for i, (y, l) in enumerate(((2.2, 1.55), (1.5, 1.05), (.6, .8), (-.5, .75), (-1.5, 1.1))):
            t = y / 2.6; x = .62 + 1.25 * max(0, 1 - t * t) ** .7
            g.shard('crystal', c + A(s * x, y, 0), A(s * (.9 if y < 2 else .35), .9 if y > 0 else -.6, 0), l, .19, 5, .4, .7, .8, i)


def tear_crown(k):
    g = Grow(k, BONES[5]['Core']); c = A(0, 4.05, 0); n = 12
    for i in range(n):          # a ring of loose shards around it, turned by the game
        a = i * 2 * PI / n; ca, sa = math.cos(a), math.sin(a); big = i % 3 == 0
        p = c + A(ca * 2.55, .25 * math.sin(a * 2), sa * 2.55)
        g.shard('crystal', p - A(0, .6 if big else .32, 0), A(ca * .12, 1., sa * .12), 1.25 if big else .66, .20 if big else .12, 5, .42, .25, 1, i)
        if big: g.blob('rock', p + A(ca * .30, -.2, sa * .30), (.20, .26, .20), 1, .35)


def tear_core(k):
    g = Grow(k, BONES[5]['Core']); c = A(0, 4.05, 0)
    g.gem('lamp', c + A(0, -.1, 1.02), (.30, 1.55, .24), 6)
    for y in (-1.9, 2.25):
        g.blob('rock', c + A(0, y, 0), (.34, .30, .34), 1, .3)


PARTS = {
    'horde_gleaner_back': (1, 'Spine', gleaner_back), 'horde_gleaner_crown': (1, 'Head', gleaner_crown), 'horde_gleaner_core': (1, 'Spine', gleaner_core),
    'horde_brood_back': (2, 'Spine', brood_back), 'horde_brood_crown': (2, 'Head', brood_crown), 'horde_brood_core': (2, 'Chest', brood_core),
    'horde_maw_back': (3, 'Chest', maw_back), 'horde_maw_crown': (3, 'Head', maw_crown), 'horde_maw_core': (3, 'Chest', maw_core),
    'horde_matron_back': (4, 'Spine', matron_back), 'horde_matron_crown': (4, 'Head', matron_crown), 'horde_matron_core': (4, 'Spine', matron_core),
    'horde_tear_back': (5, 'Core', tear_back), 'horde_tear_crown': (5, 'Core', tear_crown), 'horde_tear_core': (5, 'Core', tear_core),
}


def raw(name, seed=7):
    """the pieces of one part without the baked shade: points (builder space, around the bone), triangles and the slot of each"""
    k = kitlib.Kit(seed, 0); PARTS[name][2](k); V, T, rnd, sm, sl, uv, pc = k.arrays(); return V, T, sl, k.slots


if __name__ == '__main__':
    args = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    out = args[0] if args else os.path.join(HERE, '..', '..', '..', 'Assets', 'NeonSyndicate', 'Resources', 'Look', 'Kit')
    total = {}
    for name, (tier, bone, fn) in PARTS.items():
        res = kitlib.make(name, fn, out, seed=7, lods=1, ao=1.2, samples=16, ground=False)
        total[tier] = total.get(tier, 0) + len(res[0][1])
    for tier in sorted(total): print('BOSS', tier, NAMES[tier], 'triangles added', total[tier], flush=True)
