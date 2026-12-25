"""Look Revamp children, part 3: hair (used by kids.py).

A crowd child may cost about nine thousand points in all, so its hair is a sculpted cap (a dark filling that gives the volume
and casts the shadow) with a small number of broad ribbons on top; the hair shader of the game draws every ribbon as many fine
hairs. Braids are three round cords, curls are ribbons that wind. Real metres, canonical space: front is -y, z up.
Vertex colour as LookHair.shader wants it: r along (0 root, 1 tip), g number of the strand (0 = filling), b shade, a across.
"""
import math
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from faces import step, unit
from wardrobe import edges, normals, smooth, tris

HAIR = .00095
U = lambda *a: np.array(a, float)


class Hair:
    def __init__(s, h, style):
        s.h, s.k, s.R, s.near, s.far = h, h.hk, np.random.default_rng(sum(map(ord, h.name)) + 5), [], []; s.balls = []; s.quiet = style == 'bun'; s.style = style; getattr(s, style)()
        n = [sum(len(p[0]) for p in x) for x in (s.near, s.far)]; print('HAIR %s %s near %d far %d points' % (h.name, style, *n))

    # ------------------------------------------------------------ building pieces

    def put(s, P, N, T, uv, C, F, soft=None, near=True, far=False):
        """soft: 0 = hangs on the head alone, up to 1 = follows the chest (ends of braids)."""
        P = np.asarray(P, float); F = tris(np.asarray(F)); w = np.zeros(len(P)) if soft is None else np.asarray(soft, float); N = unit(np.asarray(N, float)); g = np.cross(P[F[:, 1]] - P[F[:, 0]], P[F[:, 2]] - P[F[:, 0]]); back = (g * N[F].sum(1)).sum(1) < 0; F[back] = F[back][:, ::-1]
        piece = (P, N, unit(np.asarray(T, float)), np.asarray(uv, float), np.clip(np.asarray(C, float), 0, 1), F, w)
        if near: s.near.append(piece)
        if far: s.far.append(piece)

    def ribbon(s, p, n, width, lay=1., num=None, far=False, near=True, soft=None, taper=1., tilt=None, root=.35):
        p, n = np.asarray(p, float), unit(np.asarray(n, float)); m = len(p)
        if m < 2: return
        x = np.linspace(0, 1, m); w = width * np.minimum(1, root + x * 3) * (1 - np.clip((x - .5) / .5, 0, 1) ** 1.7 * .80 * taper); d = unit(np.gradient(p, axis=0)); side = unit(np.cross(d, n)); up = np.cross(side, d); a = (s.R.uniform(-.42, .42) if tilt is None else tilt); side = side * math.cos(a) + up * math.sin(a)
        num = s.R.uniform(.03, .98) if num is None else num
        while s.quiet and not .30 < num * 91.7 % 1 < .72: num = s.R.uniform(.03, .98)  # neighbours of nearly one shade: smooth, combed hair
        ln = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(p, axis=0), axis=1))]); lay = np.broadcast_to(lay, (m,)); P = np.concatenate([p - side * w[:, None] / 2, p + side * w[:, None] / 2]); cnt = max(2., round(width / HAIR))
        C = np.stack([np.tile(x, 2), np.full(2 * m, num), np.tile(lay, 2), np.repeat([0., 1.], m)], 1); j = np.arange(m - 1); F = np.stack([j, j + 1, j + m + 1, j + m], 1); s.put(P, np.tile(n, (2, 1)), np.tile(d, (2, 1)), np.stack([np.full(2 * m, cnt), np.tile(ln, 2)], 1), C, F, None if soft is None else np.tile(soft, 2), near, far)

    def cord(s, C, r, up, num, lay=1., n=6, soft=None, near=True, far=False, along=(0., 1.)):
        """A round lock along the points C."""
        C = np.asarray(C, float); m = len(C); r = np.broadcast_to(np.asarray(r, float), (m,)); d = unit(np.gradient(C, axis=0)); a = unit(np.cross(d, np.asarray(up, float))); b = np.cross(a, d); th = np.linspace(0, 2 * np.pi, n + 1); O = np.cos(th)[None, :, None] * a[:, None] + np.sin(th)[None, :, None] * b[:, None]; V = C[:, None] + O * r[:, None, None]
        ln = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(C, axis=0), axis=1))]); q = n + 1; lay = np.broadcast_to(lay, (m,)); x = np.linspace(*along, m); F = [(i * q + j, i * q + j + 1, (i + 1) * q + j + 1, (i + 1) * q + j) for i in range(m - 1) for j in range(n)]
        uv = np.stack([np.full(m * q, max(6., round(2 * np.pi * float(r.mean()) / HAIR))), np.repeat(ln, q)], 1); col = np.stack([np.repeat(x, q), np.full(m * q, num), np.repeat(lay, q) * np.tile(.62 + .38 * np.clip(np.sin(th) * .5 + .75, 0, 1), m), np.tile(np.arange(q) / n, m)], 1); s.put(V.reshape(-1, 3), O.reshape(-1, 3), np.repeat(d, q, 0), uv, col, F, None if soft is None else np.repeat(soft, q), near, far)

    def line(s, az):
        """For one direction round the head: how far down from the top the hair reaches (radians), measured on the skin."""
        h = s.h; best = .3
        for f in np.radians(np.arange(16, 158, 2.)):
            p = s.skin(az, f)
            if p is None: continue
            if h.scalp(p[None])[0] < .5: break
            best = f
        return best

    def way(s, az, f): return U(math.sin(f) * math.sin(az), -math.sin(f) * math.cos(az), math.cos(f))

    def skin(s, az, f):
        """The skin in one direction, seen from the middle of the head (az 0 = front, positive = the child's left)."""
        d = s.way(az, f); o = s.h.c + d * .03
        for _ in range(4):
            q = s.h.tree.ray_cast(Vector(o), Vector(d), .2)
            if q[0] is None: return None
            if (np.array(q[0]) - s.h.c) @ d > .058: return np.array(q[0])
            o = np.array(q[0]) + d * .002
        return None

    def cap(s, thick, n=30, m=12, back=0., top=0., side=0., edge=-.0014, keep=None):
        """The filling: a smooth shell over the scalp that dives into the skin at the hair line."""
        az = np.linspace(-np.pi, np.pi, n, endpoint=False); L = np.array([s.line(a) for a in az])
        for _ in range(2): L = np.minimum((np.roll(L, 1) + 2 * L + np.roll(L, -1)) / 4, L + .06)
        R = np.zeros((m, n)); f = np.zeros((m, n))
        for i in range(m):
            f[i] = L * (.06 + .94 * i / (m - 1))
            for j in range(n): p = s.skin(az[j], f[i, j]); R[i, j] = np.linalg.norm(p - s.h.c) if p is not None else np.nan
        R = np.where(np.isnan(R), np.nanmedian(R), R)
        for _ in range(3): Q = np.concatenate([R[:1], R, R[-1:]]); R = (Q[:-2] + Q[2:] + np.roll(R, 1, 1) + np.roll(R, -1, 1) + 2 * R) / 6
        k = 1 - np.linspace(0, 1, m)[:, None]; T = edge + thick * (1 - np.exp(-k * 6.5)) + back * np.clip(-np.cos(az), 0, 1) * np.sin(f) * np.clip(k * 4, 0, 1) + top * np.clip(np.cos(f), 0, 1) ** 2 + side * np.abs(np.sin(az)) * np.sin(f) * np.clip(k * 4, 0, 1); s.R0, s.L, s.az, s.T = R, L, az, T
        D = np.array([[s.way(az[j], f[i, j]) for j in range(n)] for i in range(m)]); V = s.h.c + D * (R + T)[:, :, None]; P = np.concatenate([V[:, :1] * 0 + V[:, j:j + 1] for j in range(n)] + [V[:, :1]], 1); q = n + 1; F = [(i * q + j, (i + 1) * q + j, (i + 1) * q + j + 1, i * q + j + 1) for i in range(m - 1) for j in range(n)]; F = np.array(F)
        crown = s.h.c + U(0, 0, 1) * (R[0].mean() + T[0].mean()); P = np.concatenate([P.reshape(-1, 3), crown[None]]); F = np.concatenate([tris(F), [(m * q, j, j + 1) for j in range(n)]]); N = normals(P, F)
        if (N * (P - s.h.c)).sum() < 0: F = F[:, ::-1]; N = -N
        g = np.concatenate([np.gradient(P[:-1].reshape(m, q, 3), axis=0).reshape(-1, 3), [[0, -1., 0]]]); a = np.concatenate([np.tile(np.arange(q) / n, m), [.5]]); x = np.concatenate([np.repeat(np.linspace(.05, .30, m), q), [.05]]); uv = np.stack([np.full(len(P), 420.), np.concatenate([np.repeat(np.linspace(0, .14, m), q), [0]])], 1); s.put(P, N, g, uv, np.stack([x, np.zeros(len(P)), np.full(len(P), .95), a], 1), F, far=True); s.tree = BVHTree.FromPolygons(P.tolist(), F.tolist()); s.capV, s.capF = P, F

    def lift(s, q, h):
        """A point over the cap: the nearest place on it, h above."""
        p, n, _, _ = s.tree.find_nearest(Vector(q)); return np.array(p) + np.array(n) * h, np.array(n)

    def lock(s, a, f0, to, ln, width, rise=(.001, .004), m=7, curl=0., far=False, lay=None, hang=None, taper=1., bend=0., root=.35, tilt=None):
        """A ribbon that starts at (azimuth, share of the way from the crown to the hair line) and walks over the cap towards a place."""
        d = s.way(a, f0 * np.interp(a, s.az, s.L, period=2 * np.pi)); p, n = s.lift(s.h.c + d * .11, rise[0]); P, N = [p], [n]; st = ln / (m - 1); ph = s.R.uniform(0, 6.28); w0 = None
        for i in range(1, m):
            v = to(P[-1]) if callable(to) else to - P[-1]; v = v - N[-1] * (v @ N[-1]); v = unit(v); w0 = v if w0 is None else unit(w0 * .45 + v * .55); q = P[-1] + w0 * st; x = i / (m - 1); below = hang is not None and q[2] < hang
            if below: q = P[-1] + unit(w0 * .55 + U(0, 0, -.6) + N[-1] * bend) * st; P.append(q); N.append(unit(N[-1] * .8 + unit((q - s.h.c) * [1, 1, .2]) * .2)); continue
            q, nn = s.lift(q, rise[0] + (rise[1] - rise[0]) * math.sin(min(1, x * 1.25) * 1.57)); side = np.cross(w0, nn); q = q + side * math.sin(ph + x * 7) * curl; P.append(q); N.append(nn)
        e = s.R.random() if lay is None else lay; s.ribbon(P, N, width * s.R.uniform(.85, 1.12), .55 + .45 * e, far=far, taper=taper, root=root, tilt=tilt)
        return np.array(P), np.array(N)

    def fringe(s, spread, ln, width, k, away=0., low=.92, rise=.006, sweep=0., far=3, edge=.90, taper=1., tilt=.25):
        """Hair that falls on the forehead."""
        h = s.h; A = np.radians(np.linspace(-spread, spread, k))
        for j, a in enumerate(A):
            a = a + s.R.normal(0, .025); f = np.interp(a, s.az, s.L, period=2 * np.pi); start = edge * s.R.uniform(.60, .97); p, n = s.lift(h.c + s.way(a, f * start) * .11, .0015); L = ln * s.R.uniform(.86, 1.10) * (1 - .18 * abs(a) / math.radians(spread)); m = 6; P, N = [p], [n]; v = unit(U(math.sin(a) * (.30 + away) + sweep, -.30, -1.)); ph = s.R.uniform(-1, 1)
            for i in range(1, m):
                x = i / (m - 1); q = P[-1] + unit(v + U(ph * .10 + sweep * .4 * x, 0, 0)) * L / (m - 1); on = s.h.tree.find_nearest(Vector(q)); o = np.array(on[0]); nn = np.array(on[1]); gap = max((q - o) @ nn, 0); lift = rise * math.sin(.35 + x * 2.2) * s.R.uniform(.8, 1.2) + .0012; c, cn, _, cd = s.tree.find_nearest(Vector(q)); over = np.linalg.norm(np.array(c) - s.h.c) + .0012 if cd < .012 else 0; q = o + nn * lift; r = np.linalg.norm(q - s.h.c); q = s.h.c + (q - s.h.c) * max(1., over / max(r, 1e-6)); P.append(q); N.append(nn)
            s.ribbon(P, N, width * s.R.uniform(.85, 1.15), .70 + .30 * s.R.random(), far=j % far == 0, tilt=s.R.uniform(-tilt, tilt), taper=taper)

    def braid(s, path, up, R, r, turns, num, m=34, soft=None, n=6):
        """Three cords wound into a plait."""
        path = np.asarray(path, float); t = np.linspace(0, 1, m); at = np.linspace(0, 1, len(path)); P = np.stack([np.interp(t, at, path[:, i]) for i in range(3)], 1); P = smooth(P, np.stack([np.arange(m - 1), np.arange(1, m)], 1), 5, .5, np.isin(np.arange(m), (0, m - 1)).astype(float)); d = unit(np.gradient(P, axis=0)); up = unit(np.broadcast_to(np.asarray(up, float), (m, 3)) - d * (np.broadcast_to(np.asarray(up, float), (m, 3)) * d).sum(1, keepdims=True)); side = np.cross(d, up); fade = 1 - .35 * step(.65, 1., t); w = None if soft is None else np.interp(t, (0, 1), soft)
        for k in range(3): ph = 6.283 * (turns * t + k / 3); C = P + side * (np.sin(ph) * R * fade)[:, None] + up * (np.sin(2 * ph) * R * .50 * fade)[:, None]; s.cord(C, r * fade, up, (num + k * .21) % .9 + .05, .62 + .38 * (.5 + .5 * np.sin(2 * ph)), n, w, along=(.10, .32))
        s.cord(P[::4], R * 1.30 * fade[::4], up[::4], (num + .1) % .9 + .05, .8, 5, None if w is None else w[::4], near=False, far=True, along=(.10, .32)); return P[-1], d[-1], None if w is None else w[-1]

    def tassel(s, p, d, ln, width, k, soft):
        """The loose end below the tie of a braid."""
        for _ in range(k): v = unit(d + s.R.normal(0, .16, 3)); u = unit(np.cross(v, s.R.normal(0, 1, 3))); t = np.linspace(0, 1, 4)[:, None]; s.ribbon(p + v * ln * t + u * .004 * np.sin(t * 3), np.tile(np.cross(u, v), (4, 1)), width, .85, soft=np.full(4, soft))

    def ball(s, c, r, squash=.92):
        """The dark filling of a puff of curls."""
        n, m = 12, 8; V = []; X = []
        for i in range(m):
            f = math.pi * (i + .5) / m
            for j in range(n + 1): a = 2 * math.pi * j / n; V.append(U(math.sin(f) * math.cos(a), math.sin(f) * math.sin(a), math.cos(f) * squash)); X.append(j / n)
        O = np.array(V); q = n + 1; F = np.array([(i * q + j, (i + 1) * q + j, (i + 1) * q + j + 1, i * q + j + 1) for i in range(m - 1) for j in range(n)]); P = c + O * r; N = unit(O); g = normals(P, F); F = F if (g * N).sum() > 0 else F[:, ::-1]; s.put(P, N, np.cross(N, U(.2, .3, 1)), np.stack([np.full(len(P), 60.), np.zeros(len(P))], 1), np.stack([np.full(len(P), .2), np.zeros(len(P)), np.full(len(P), .75), np.array(X)], 1), F, far=True); s.balls.append((c, r))

    # ------------------------------------------------------------ the five heads of hair

    def braids(s):
        """Parted in the middle, combed behind the ears into two plaits, a soft fringe on the forehead."""
        h, k, R = s.h, s.k, s.R; s.cap(.0062 * k, back=.003 * k, top=.002 * k); ties = {g: h.c + U(g * .066, .030, -.052) * k for g in (-1, 1)}
        for g in (-1, 1): p, n = s.lift(ties[g], .004); ties[g] = p + n * .004
        for i in range(100):
            g = 1 if i % 2 else -1; a = g * (R.uniform(.06, 3.08) if i % 5 < 3 else R.uniform(1.9, 3.12)); f = R.uniform(.06, .90) if abs(a) > .9 else R.uniform(.08, .60); d = ties[g]; st = s.lift(h.c + s.way(a, f * np.interp(a, s.az, s.L, period=2 * np.pi)) * .11, 0)[0]
            if abs(st[0]) < .004 and st[1] < h.c[1] + .02: a = g * (abs(a) + .12)
            s.lock(a, f, d, np.linalg.norm(d - st) * 1.18, .0145, (.0010, .0022 + .0020 * R.random()), 5, .0006, far=i % 6 == 0, taper=.6)
        for i in range(20):  # combed back over the ear from the temple
            g = 1 if i % 2 else -1; a = g * R.uniform(.95, 1.75); d = ties[g]; st = s.lift(h.c + s.way(a, .95 * np.interp(a, s.az, s.L, period=2 * np.pi)) * .11, 0)[0]; s.lock(a, R.uniform(.80, .97), d, np.linalg.norm(d - st) * 1.15, .0120, (.0008, .0030), 5, .0006, far=i % 8 == 0, taper=.6)
        for i in range(26):  # down from the parting at the back
            g = 1 if i % 2 else -1; a = g * R.uniform(2.45, 3.10); d = ties[g]; f = .12 + .82 * (i // 2 + R.random()) / 13; st = s.lift(h.c + s.way(a, f * np.interp(a, s.az, s.L, period=2 * np.pi)) * .11, 0)[0]; s.lock(a, f, d, np.linalg.norm(d - st) * 1.15, .0150, (.0010, .0030), 5, .0006, far=i % 6 == 0, taper=.6, root=.12)
        s.fringe(46, .054 * k, .0150, 26, .1, rise=.0030, taper=.35, tilt=.08)
        s.ends = []; s.paths = {}
        for g in (-1, 1):
            a = ties[g]; b = U(g * .073 * k, -.012, h.chin - .030); c = U(g * .070 * k, -.074 * h.rig / .68, h.chin - .105); e = U(g * .064 * k, -.092 * h.rig / .68, h.chin - .165); out = np.linspace(0, 1, 20)[:, None]; up = unit(U(g * 1., .1, .1) * (1 - out) + U(g * .35, -1., .15) * out); s.paths[g] = [a, (a + b) / 2 + U(g * .006, .002, 0), b, (b + c) / 2 + U(g * .004, -.004, .004), c, e]; p, d, w = s.braid(s.paths[g], up, .0088 * k, .0070 * k, 4.2, .30 + .3 * (g > 0), 20, (0., .75), 4); s.tassel(p + d * .002, d, .032 * k, .0100, 7, w); s.ends.append((p, d, g)); s.ends.append((a, unit(b - a), g))

    def cropped(s):
        """Short thick hair that shows below a cap and falls into the forehead."""
        h, k, R = s.h, s.k, s.R; s.cap(.0066 * k, back=.003 * k)
        for i in range(150):
            a = R.uniform(-np.pi, np.pi); f = R.uniform(.50, .95); nape = abs(a) > 1.7
            s.lock(a, f, (lambda p: U(0, .04, -1.)) if nape else (lambda p: U((p[0] - h.c[0]) * 3.2, (p[1] - h.c[1] - .02) * 3.0, -.10)), R.uniform(.028, .042) * k if nape else R.uniform(.036, .058) * k, .0105, (.0010, .0030) if nape else (.0012, .0045 + .0035 * R.random()), 5, .0006 if nape else .0010, far=i % 5 == 0, hang=h.c[2] - .040 * k if nape else None, bend=0.)
        for i in range(24): g = 1 if i % 2 else -1; s.lock(g * R.uniform(1.15, 1.60), R.uniform(.86, .98), lambda p: U(0, .25, -1.), R.uniform(.022, .034) * k, .0100, (.0008, .0030), 5, .0006, far=i % 8 == 0)
        s.fringe(62, .044 * k, .0100, 32, .25, rise=.0060, sweep=.10)

    def puffs(s):
        """Close to the head, pulled into two round puffs of curls."""
        h, k, R = s.h, s.k, s.R; s.cap(.0050 * k, back=.001 * k, n=36, m=13); C = {}
        for g in (-1, 1): p, n = s.lift(h.c + unit(U(g * .74, .40, .72)) * .11, 0.); C[g] = (p, n)
        for i in range(88):
            g = 1 if i % 2 else -1; a = g * R.uniform(.03, 3.11); f = R.uniform(.15, .97); st = s.lift(h.c + s.way(a, f * np.interp(a, s.az, s.L, period=2 * np.pi)) * .11, 0)[0]; ln = np.linalg.norm(C[g][0] - st)
            if ln < .030: continue
            s.lock(a, f * .97, C[g][0], ln * 1.06, .0125, (.0006, .0020), 5, .0007, far=i % 7 == 0, taper=.45, root=.04)
        s.ends = []
        for g in (-1, 1):
            p, n = C[g]; r = .046 * k; c = p + n * r * .86; s.ball(c, r * .80); s.ends.append((p + n * .004, n, g))
            for i in range(50):
                z = 1 - 2 * (i + .5) / 50; a = i * 2.39996 + g; d = U(math.sqrt(1 - z * z) * math.cos(a), math.sqrt(1 - z * z) * math.sin(a), z)
                if d @ n < -.72: continue
                u = unit(np.cross(d, R.normal(0, 1, 3))); v = np.cross(d, u); m = 5; t = np.linspace(0, 1, m); ph = R.uniform(0, 6.28); w = .0088 * k; P = c + d * (r * (.70 + .42 * t))[:, None] + (np.cos(ph + t * 6.6)[:, None] * u + np.sin(ph + t * 6.6)[:, None] * v) * (w * np.minimum(1, .35 + t * 1.4))[:, None]; s.ribbon(P, np.tile(d, (m, 1)), .0150 * R.uniform(.8, 1.2), .45 + .55 * t, far=i % 4 == 0, taper=.7)

    def bun(s):
        """Combed back from the forehead into a bun with a plait wound round it; one loose strand hangs down on each side of the face."""
        h, k, R = s.h, s.k, s.R; s.cap(.0082 * k, back=.0015 * k, n=36, m=12, edge=-.0040); c, n = s.lift(h.c + unit(U(0, .80, .60)) * .11, 0.); u = unit(np.cross(n, U(1., 0, 0))); v = np.cross(n, u)
        rim = [(g * 3.10 * (i + .5 + R.uniform(-.3, .3)) / 37, R.uniform(.985, 1.004)) for i in range(37) for g in (-1, 1)]; more = [((1 if i % 2 else -1) * R.uniform(.02, 2.6), R.uniform(.35, .80)) for i in range(20)]
        for i, (a, f) in enumerate(rim + more):
            st = s.lift(h.c + s.way(a, f * np.interp(a, s.az, s.L, period=2 * np.pi)) * .11, 0)[0]; ln = np.linalg.norm(c - st); edge = i < len(rim)
            if ln < .034: continue
            s.lock(a, f, c, ln * 1.10, .0128 if edge else .0115, (R.uniform(.0023, .0032), .0022) if edge else (.0016, .0032), 6, .0006, far=i % 5 == 0, taper=.45, root=.75 if edge else .06, lay=R.uniform(.72, 1.) if edge else R.uniform(.60, 1.), tilt=R.uniform(-.10, .10) if edge else R.uniform(-.25, .25))
        r = .037 * k; o = c + n * r * .74; s.ball(o, r * .86)
        for i in range(34):  # the coil of the bun
            lat = -.35 + 1.75 * (i + .5) / 34; ph = i * 2.39996; t = np.linspace(0, 1, 6); la = np.minimum(lat + .30 * np.sin(t * np.pi), 1.5); q = ph + 1.9 * t; d = (np.cos(la) * np.cos(q))[:, None] * u + (np.cos(la) * np.sin(q))[:, None] * v + np.sin(la)[:, None] * n; s.ribbon(o + d * (r * (.93 + .06 * np.sin(t * np.pi)))[:, None], d, .0145, .60 + .40 * R.random(), far=i % 4 == 0, taper=.8)
        q = np.linspace(0, 2 * np.pi, 36); ring = c + n * .0070 * k + ((np.cos(q))[:, None] * u + (np.sin(q))[:, None] * v) * r * 1.04; s.braid([s.lift(p, .0050 * k)[0] for p in ring], n, .0062 * k, .0054 * k, 6.0, .4, 38, None, 4)
        for g in (-1, 1):  # the two loose strands: they leave the hair at the temple, follow the cheek at a little distance and curl inwards
            for j in range(4):
                a = g * (.93 + .06 * j); f = np.interp(a, s.az, s.L, period=2 * np.pi); p, nn = s.lift(h.c + s.way(a, f * .95) * .11, .0016); P, N = [p], [nn]; m = 10; L = (.112, .098, .106, .084)[j] * k
                for i in range(1, m):
                    x = i / (m - 1); q2 = P[-1] + unit(U(g * (.10 - .16 * x), -.34 * math.sin(2.6 * x + .3 * j), -1.)) * L / (m - 1); on = h.tree.find_nearest(Vector(q2)); w = np.array(on[0]); wn = np.array(on[1]); want = .0026 + .0008 * j + .0062 * math.sin(x * 2.5); gap = (q2 - w) @ wn; q2 = q2 + wn * (want - gap) * (1. if gap < want else .75); P.append(q2); N.append(unit(wn + U(g * .3, -.5, 0)))
                s.ribbon(P, N, (.0105, .0088, .0080, .0062)[j], .72 + .28 * R.random(), far=j < 2, taper=.9, tilt=(.05, .75, -.60, .3)[j] * g)
        s.ends = []

    def tousled(s):
        """A thick mop of sandy hair, swept to one side."""
        h, k, R = s.h, s.k, s.R; s.cap(.0105 * k, back=.004 * k, top=.004 * k, side=.001 * k); W = s.lift(h.c + U(.018, .055, .085) * k, 0)[0]
        def flow(p): d = p - W; return unit(d) + U(.55 * step(.01, -.06, p[1] - h.c[1]) * step(.02, .07, p[2] - h.c[2]), -.25 * step(.0, .06, p[2] - h.c[2]), -.15)
        for i in range(136):
            a = R.uniform(-np.pi, np.pi) if i % 5 < 3 else np.pi + R.uniform(-1.1, 1.1); f = R.uniform(.02, .93) ** .8; s.lock(a, f, flow, R.uniform(.056, .086) * k, .0138, (.0015, .0050 + .0055 * R.random()), 5, .0016, far=i % 5 == 0, hang=h.c[2] - .046 * k if abs(a) > 1.6 else None, bend=.04)
        for i in range(24): g = 1 if i % 2 else -1; s.lock(g * R.uniform(1.05, 1.62), R.uniform(.84, .98), lambda p: U(0, .30, -1.), R.uniform(.028, .042) * k, .0105, (.0010, .0040), 5, .0008, far=i % 8 == 0)
        s.fringe(58, .052 * k, .0118, 27, .2, rise=.0080, sweep=.34)

    def lay(s, front, gap=.0165):
        """Braids lie on the clothes: they are moved forward until nothing of them is inside. front(x, z): how far forward the cloth comes."""
        for g, path in getattr(s, 'paths', {}).items():
            path = np.array(path); z = np.linspace(path[:, 2].max(), path[:, 2].min() - .03, 40); o = np.argsort(path[:, 2]); x, y = [np.interp(z, path[o, 2], path[o, i]) for i in (0, 1)]; at = [front(a, b) for a, b in zip(x, z)]; d = np.array([0. if q is None else min(0., q - gap - v) for q, v in zip(at, y)]); d = np.minimum.reduce([np.roll(np.pad(d, 3, mode='edge'), i)[3:-3] for i in (-2, -1, 0, 1, 2)])
            for _ in range(4): q = np.pad(d, 1, mode='edge'); d = (q[:-2] + 2 * q[1:-1] + q[2:]) / 4
            move = lambda P: P + np.stack([0 * P[:, 0], np.interp(P[:, 2], z[::-1], d[::-1]), 0 * P[:, 0]], 1)
            for pieces in (s.near, s.far):
                for i, q in enumerate(pieces):
                    if q[6].max() > 0 and np.sign(np.median(q[0][:, 0])) == g: pieces[i] = (move(q[0]),) + q[1:]
            s.ends = [(move(p[None])[0], v, h) if h == g else (p, v, h) for p, v, h in s.ends]; print('BRAID %+d moved forward up to %.3f' % (g, -d.min()))

    # ------------------------------------------------------------ hidden under a cap

    def under(s, V, F, gap=.0005):
        """Leaves out what a cap covers. V, F: the cap in the same space."""
        t = BVHTree.FromPolygons(np.asarray(V).tolist(), tris(F).tolist()); c = s.h.c; out = []
        for pieces in (s.near, s.far):
            kept = []
            for q in pieces:
                P, N, T, uv, C, F2, w = q; hid = np.zeros(len(P), bool)
                for i, p in enumerate(P): d = unit(p - c); hid[i] = t.ray_cast(Vector(p + d * gap), Vector(d), .07)[0] is not None
                f = ~hid[F2].all(1)
                if C[:, 1].max() > .01 and hid.mean() > .45: continue
                if not f.any(): continue
                u, i = np.unique(F2[f], return_inverse=True); kept.append((P[u], N[u], T[u], uv[u], C[u], i.reshape(-1, 3), w[u]))
            out.append(kept)
        s.near, s.far = out; print('UNDER THE CAP %s near %d far %d points left' % (s.h.name, *[sum(len(p[0]) for p in x) for x in out]))

    def mesh(s, far=False):
        x = s.far if far else s.near; o = 0; F = []
        for p in x: F.append(p[5] + o); o += len(p[0])
        return [np.concatenate([p[i] for p in x]) for i in (0, 1, 2, 3, 4)] + [np.concatenate(F), np.concatenate([p[6] for p in x])]
