"""Look Revamp faces, second part (used by faces.py): what makes a head hold up at arm's length.

Nothing here runs alone. faces.Head takes these methods in:
  look    where the eyes rest, so nobody stares straight ahead
  sky     the soft shade under brow, nose, lip and chin, as an open sky above would leave it (vertex colour a, and the picture)
  flesh   blood in nose, cheeks and ears, darker lids with a dark upper edge, lips with a line between them, the lines of age
  brows   brows made of single hairs
  fuzz    a broken hair line, the lie of the hair on the scalp below the ribbons, a day's beard as dots
  iris    an eye with depth: a dark ring, fibres, and a white that is never white
  gloss   where skin shines a little (vertex colour b: 1 lips, about a third on brow, nose ridge and cheek bone)
  thin    keeps the hair of one head under its number of triangles
All of it is original work of this script on top of the free (CC0) MakeHuman base; no picture of a real person is used.
"""
import math
import os
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from wardrobe import unit, edges, smooth

LUM = np.array([.3, .59, .11])
ROOM = 5300      # triangles of hair ribbons on one head, near
WIDE = .022      # the widest ribbon in metres (HairWide of Core/Look/LookFaces.cs)
PX = int(os.environ.get('LOOK_FACE', '2048')) / 1024.   # hair strokes in the picture are measured in points of a 1024 picture
IRIS = 3.1       # the iris of the free eye picture is this many pupils wide
UNITS = 'targets/expression/units/caucasian'
# the colour of an iris (linear light): always clear and dark enough to be seen from across a street
IRISES = dict(brown=(.085, .040, .018), brownlight=(.15, .082, .030), blue=(.07, .13, .26), deepblue=(.05, .09, .22), lightblue=(.09, .16, .25), ice=(.11, .17, .23), bluegreen=(.07, .16, .15), green=(.09, .16, .06), grey=(.12, .14, .16))


def step(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)


# What makes each of them a person: where the eyes rest (degrees to the side and down), the muscles of the face at rest,
# how much the blood shows, how deep the lines of age are, a day's beard, freckles.
MORE = dict(
    smith=dict(gaze=(-7, 3), x={'eyebrows-left-down': .45, 'eyebrows-right-down': .45, 'eye-left-slit': .25, 'eye-right-slit': .25, 'mouth-compression': .3}, ruddy=1.25, lines=.45),
    scholar=dict(gaze=(5, 6), x={'eyebrows-left-inner-up': .4, 'eyebrows-right-inner-up': .4, 'eye-left-closure': .12, 'eye-right-closure': .12}, ruddy=.8, lines=1.),
    miner=dict(gaze=(9, 1), x={'eyebrows-left-down': .2, 'eyebrows-right-down': .3, 'mouth-corner-puller': .12}, ruddy=1., lines=.25),
    kofi=dict(gaze=(-4, 2), x={'mouth-corner-puller': .3, 'eye-left-slit': .15, 'eye-right-slit': .15}, ruddy=.5, lines=.4),
    jin=dict(gaze=(6, -2), x={'eyebrows-left-up': .25, 'eyebrows-right-extern-up': .3}, ruddy=.7, lines=.2, shadow=.35),
    seller=dict(gaze=(-6, 4), x={'mouth-corner-puller': .45, 'eye-left-slit': .3, 'eye-right-slit': .3}, ruddy=.5, lines=.5),
    docker=dict(gaze=(8, 0), x={'eyebrows-left-down': .3, 'eyebrows-right-down': .3, 'mouth-compression': .2}, ruddy=.9, lines=.1, freckles=.6),
    noble=dict(gaze=(-3, -3), x={'eyebrows-left-up': .35, 'eyebrows-right-up': .35, 'eye-left-closure': .18, 'eye-right-closure': .18, 'mouth-depression': .25}, ruddy=.7, lines=.85),
    amara=dict(gaze=(4, 3), x={'mouth-corner-puller': .15, 'eyebrows-left-extern-up': .2, 'eyebrows-right-extern-up': .2}, ruddy=.45, lines=0.),
    mei=dict(gaze=(-8, 5), x={'eyebrows-left-inner-up': .25, 'eyebrows-right-inner-up': .25, 'mouth-corner-puller': .2}, ruddy=.8, lines=.55),
    bruno=dict(gaze=(5, 2), x={'eyebrows-left-down': .6, 'eyebrows-right-down': .6, 'nose-compression': .3, 'mouth-depression': .3}, ruddy=1.3, lines=.5),
    osei=dict(gaze=(-6, 0), x={'eyebrows-left-down': .35, 'eyebrows-right-down': .35, 'eye-left-slit': .2, 'eye-right-slit': .2}, ruddy=.45, lines=.4),
    ada=dict(gaze=(3, 2), x={'mouth-corner-puller': .55, 'eye-left-slit': .12, 'eye-right-slit': .12, 'eye-left-closure': .22, 'eye-right-closure': .22, 'eyebrows-left-inner-up': .2, 'eyebrows-right-inner-up': .2}, ruddy=1., lines=1.55, old=1., sparse=.65),
    noriko=dict(gaze=(-5, 2), x={'mouth-compression': .28, 'eye-left-closure': .25, 'eye-right-closure': .25}, ruddy=.8, lines=1.5, old=1., sparse=.7),
    aldric=dict(gaze=(6, 2), x={'eyebrows-left-down': .1, 'eyebrows-right-down': .1, 'mouth-compression': .1}, ruddy=.8, lines=1.4, old=1., sparse=.95),
    baako=dict(gaze=(-5, 1), x={'mouth-corner-puller': .55, 'eye-left-slit': .08, 'eye-right-slit': .08}, ruddy=.22, lines=1.3, old=1., sparse=.6),
    edda=dict(gaze=(-4, 2), x={'eyebrows-left-inner-up': .3, 'eyebrows-right-inner-up': .3}, ruddy=.9, lines=1.4, old=1., sparse=.6),
    lien=dict(gaze=(5, 2), x={'eye-left-slit': .12, 'eye-right-slit': .12, 'mouth-corner-puller': .55}, ruddy=.8, lines=1.3, old=1., sparse=.65))


class More:
    # ------------------------------------------------------------ the eyes and the shade

    def look(s):
        """Where the eyes rest: each ball is turned on its own middle (front is -y, so a turn about x looks down)."""
        side, down = np.radians(s.spec.get('gaze', (0., 0.)))
        if not side and not down: return
        V = s.E[0].copy(); ca, sa, cb, sb = math.cos(side), math.sin(side), math.cos(down), math.sin(down)
        R = np.array([[ca, -sa, 0], [sa, ca, 0], [0, 0, 1.]]) @ np.array([[1., 0, 0], [0, cb, -sb], [0, sb, cb]])
        for g in (-1, 1):
            k = np.sign(V[:, 0]) == g
            if k.sum() < 8: continue
            c = (V[k].min(0) + V[k].max(0)) / 2; V[k] = (V[k] - c) @ R.T + c
        s.E = (V,) + tuple(s.E[1:])

    def front(s):
        """Where the front of each eye ball lies on the eye's own map (asked before the eyes are turned)."""
        V, F, U = s.E; out = []
        for g in (-1, 1):
            k = np.unique(F); k = k[np.sign(V[k, 0]) == g]
            if not len(k): continue
            i = k[V[k, 1].argmin()]; f, c = np.nonzero(F == i); out.append(U[f[0], c[0]].copy())
        return out

    def sky(s, world):
        """How much of a soft sky above and a little in front each point of the skin sees: 1 in the open, low under brow, nose,
        lip and chin and in the eye sockets. A plane that only stands upright is not shaded, one that looks down is."""
        D = unit(np.array([0, -.42, .91])); m = 30; i = np.arange(m) + .5; ph = np.arccos(1 - i / m * .62); th = np.pi * (1 + 5 ** .5) * i
        u = unit(np.cross(D, [1., 0, 0])); v = np.cross(D, u); S = (np.cos(th) * np.sin(ph))[:, None] * u + (np.sin(th) * np.sin(ph))[:, None] * v + np.cos(ph)[:, None] * D
        full = float((S @ D).sum()); form = np.ones(len(s.P))
        for j in range(len(s.P)):
            c = S @ s.N[j]; k = c > 0; could = float(c[k].sum())
            if could < 1e-6: form[j] = 0; continue
            p = Vector(s.P[j] + s.N[j] * .0012); got = sum(float(c[a]) for a in np.flatnonzero(k) if world.ray_cast(p, Vector(S[a]), .12)[0] is None)
            form[j] = got / could * (.35 + .65 * min(1., could / full / .22))
        return np.clip(smooth(form[:, None], edges(s.T), 1)[:, 0], 0, 1)

    def nose(s):
        """The tip of the nose and the middles of the two eyes: everything on a face is measured from them."""
        k = s.k; mid = s.P[(np.abs(s.P[:, 0]) < .008 * k) & (s.P[:, 2] > s.mouth + .012 * k) & (s.P[:, 2] < s.eyez - .008 * k)]
        s.tip = mid[mid[:, 1].argmin()] if len(mid) else np.array([0, s.c[1] - .1, s.mouth + .03])
        s.ec = [(e.min(0) + e.max(0)) / 2 for e in (s.E[0][np.sign(s.E[0][:, 0]) == g] for g in (-1, 1))]

    def gloss(s):
        """Per point of the skin: 1 on the lips, about a third where skin shines (brow, ridge of the nose, cheek bones)."""
        k = s.k; P = s.P; ball = lambda c, r: np.exp(-(((P - np.asarray(c, float)) / (np.asarray(r) * k)) ** 2).sum(1)); z = (P[:, 2] - s.eyez) / k
        oil = step(.022, .034, z) * step(.070, .052, z) * step(58, 38, s.az(P)) * (1 - s.scalp(P)) + ball(s.tip + [0, .006, .014], (.007, .014, .022))
        for g in (-1, 1): oil = oil + .8 * ball([g * .047 * k, s.tip[1] + .030 * k, s.eyez - .024 * k], (.013, .02, .011))
        return np.maximum(s.lips.astype(float), .35 * np.clip(oil, 0, 1) * (~s.lips) * (~s.earof))

    # ------------------------------------------------------------ the skin

    def flesh(s, P, ids, b, col):
        """Blood, shade and age, painted into the skin picture (col is linear light, one row per pixel)."""
        k = s.k; q = s.spec; mix = lambda a: (np.asarray(a, float)[ids] * b).sum(1); x, z = P[:, 0], P[:, 2]; tip = s.tip
        front = step(s.c[1] + .01, s.c[1] - .02, P[:, 1]); fair = float(np.clip(np.median(col @ LUM) / .22, .4, 1.)); red = q.get('ruddy', 1.) * fair; old = q.get('lines', 0.)
        ball = lambda c, r: np.exp(-(((P - np.asarray(c, float)) / (np.asarray(r) * k)) ** 2).sum(1))
        # blood: nose, cheeks, ears, a little on the chin, never even
        flush = .55 * ball(tip + [0, .004, .003], .016) + .20 * ball([0, tip[1] + .02, s.chin + .014 * k], .018) + .70 * np.clip(mix(s.earof), 0, 1)
        for g in (-1, 1): flush = flush + .45 * ball([g * .043 * k, tip[1] + .034 * k, s.eyez - .040 * k], (.022, .03, .020))
        col = col * (1 + (red * flush * (.75 + .5 * s.noise(P, 55.)))[:, None] * np.array([.13, -.15, -.12]))
        col = col * (1 + ((s.noise(P, 140.) - .5) * .10 + (s.noise(P, 420.) - .5) * .06)[:, None] * np.array([.6, 1., 1.1]))
        f = q.get('freckles', 0.)
        if f: dot = step(.70, .78, s.noise(P, 1500.)) * step(.45, .60, s.noise(P, 300.)) * np.clip(ball(tip + [0, .02, .008], (.05, .05, .024)) * 1.6, 0, 1) * f; col = col * (1 - (dot * .34)[:, None] * np.array([.7, 1., 1.25]))
        # lids: darker skin round the eye, a dark edge on the upper lid, a paler wet one on the lower
        tree = BVHTree.FromPolygons(s.E[0].tolist(), s.E[1].tolist())
        for c in s.ec:
            e = (P - c) / k; r = np.sqrt((e[:, 0] / .020) ** 2 + (e[:, 2] / .0135) ** 2 + (np.minimum(e[:, 1], 0) / .03) ** 2 + (np.maximum(e[:, 1], 0) / .012) ** 2)
            lid = step(1.35, .55, r); up = step(-.002, .005, e[:, 2]); col = col * (1 - (lid * (.07 + .11 * up))[:, None] * np.array([.9, 1.1, 1.]))
            bag = step(1.55, 1.05, r) * step(.75, 1.0, r) * step(.001, -.004, e[:, 2]); col = col * (1 - (bag * (.05 + .10 * min(old, 1.)))[:, None] * np.array([1., 1.1, .8]))
            near = np.flatnonzero(r < 1.5); d = np.array([tree.find_nearest(Vector(P[i]))[3] for i in near]); line = np.zeros(len(P)); line[near] = step(.0021 * k, .0007 * k, d)
            top = e[:, 2] > -.0015; col = col * (1 - (line * np.where(top, .72, .26))[:, None]) * (1 + (line * ~top * .14)[:, None] * np.array([1., -.6, -.6]))
        # lips: their own red, a dark line between them; every deep place a little darker and warmer
        lipm = np.clip(mix(s.lips), 0, 1); sees = mix(s.ao); form = mix(s.form)
        col = col * (1 + (lipm * fair)[:, None] * np.array([.05, -.10, -.06])) * (1 - (lipm * (.06 + (1 - fair) * .16))[:, None])
        col = col * (1 - (.66 * lipm * step(.62, .30, sees))[:, None]); cave = step(.55, .22, sees) * (1 - lipm); col = col * (1 - (cave * .30)[:, None] * np.array([.82, 1., 1.05]))
        col = col * (1 - (((1 - form) ** 1.6) * .12)[:, None] * np.array([.80, 1., 1.08]))
        # the fine grain of skin and the small furrows that run up and down the lips
        col = col * (1 + ((s.noise(P, 2600.) - .5) * .09 * (1 - lipm))[:, None]) * (1 - (lipm * .26 * step(.52, .74, s.noise(P * [1., .3, .06], 2600.)))[:, None])
        ancient = q.get('old', 0.)
        if old > .05:
            az = s.az(P); zz = (z - s.eyez) / k; wob = (s.noise(P * [1., 0, 0], 60.) - .5) * .005 + (s.noise(P, 200.) - .5) * .0016; mark = np.zeros(len(P))
            for h, w in ((.034, 1.), (.044, .8), (.054, .6), (.027, .5), (.039, .45), (.049, .4), (.060, .35)): mark += w * np.exp(-((zz - h - wob * (1 + 9 * (h % .01))) / .00038) ** 2) * step(58, 40, az) * (.5 + .9 * s.noise(P + h, 35.))
            mark += .8 * np.exp(-((np.abs(x) / k - .0045) / .0006) ** 2) * step(.010, .018, zz) * step(.034, .026, zz) * front
            for g, c in zip((-1, 1), s.ec):
                dx = (x - g * (abs(c[0]) + .0170 * k)) * g / k; dz = (z - c[2]) / k; rr = np.hypot(dx, dz); th = np.arctan2(dz, dx)
                mark += 1.1 * sum(np.exp(-((th - t) / .034) ** 2) for t in (-.95, -.62, -.28, .06, .38, .72)) * step(.002, .005, rr) * step(.026, .012, rr) * (dx > 0) * front
                t = np.linspace(0, 1, 90)[:, None]; a0, a1, a2 = np.array([g * .0170 * k, tip[2] - .003 * k]), np.array([g * (s.lipx + .020 * k), (tip[2] + s.mouth) / 2]), np.array([g * (s.lipx + .010 * k), s.mouth - .014 * k])
                path = a0 * (1 - t) ** 2 + a1 * 2 * t * (1 - t) + a2 * t * t; d = np.min(np.hypot(x[:, None] - path[:, 0], z[:, None] - path[:, 1]), 1); mark += (.85 * np.exp(-(d / (.00050 * k)) ** 2) * step(1., .55, t[np.argmin(np.hypot(x[:, None] - path[:, 0], z[:, None] - path[:, 1]), 1), 0]) + .20 * ancient * np.exp(-(d / (.0034 * k)) ** 2)) * front
                # the cords of an old neck
                if ancient: mark += .7 * ancient * np.exp(-((x - g * .017 * k) / (.0045 * k)) ** 2) * step(s.chin - .012 * k, s.chin - .030 * k, z) * front * (.6 + .8 * s.noise(P, 40.))
                d = np.hypot((x - c[0]) / (.017 * k), (z - c[2] + .001 * k) / (.012 * k)); mark += .7 * np.exp(-((d - 1.) / .07) ** 2) * (z < c[2] - .004 * k) * front
            # the fine upright lines above and below an old mouth
            if ancient: mark += .55 * ancient * np.clip(np.sin(x / (.0031 * k) * 3.1416 + 2 * s.noise(P, 150.)), 0, 1) ** 10 * (step(.004, .007, (z - s.mouth) / k) * step(.017, .011, (z - s.mouth) / k) + .7 * step(-.006, -.009, (z - s.mouth) / k) * step(-.016, -.012, (z - s.mouth) / k)) * step(s.lipx + .004 * k, s.lipx - .004 * k, np.abs(x)) * front * (1 - lipm)
            col = col * (1 - (np.clip(mark, 0, 1.5) * min(old, 1.2) * .36)[:, None] * np.array([.85, 1., 1.]))
            # age spots are skin: soft flat patches of a browner tone on brow, temple and cheek, never dots
            if old > .7: spot = step(.66, .80, s.noise(P, 95.)) * step(.50, .72, s.noise(P, 31.)) * (1 - lipm) * (.4 + .6 * ancient); col = col * (1 - (spot * .20 * fair)[:, None] * np.array([.62, 1., 1.35]))
        return col

    def hairs(s, ok, P, roots, way, long, wide=1.15, bend=.25, soft=.85):
        """Single hairs drawn into the picture. roots are rows of P, way their direction in space, long their length in metres.
        Returns for every pixel of the skin how much hair covers it, and a number per hair for its tone."""
        wide = wide * PX ** .7; Pm = np.zeros((ok.shape[0], ok.shape[1], 3)); Pm[ok] = P; yy, xx = np.nonzero(ok); n = ok.shape[0]; A = np.zeros(ok.shape); T = np.full(ok.shape, .5)
        for r, d, L in zip(roots, way, long):
            x, y = xx[r], yy[r]
            if x < 2 or y < 2 or x > n - 3 or y > n - 3 or not (ok[y, x - 1] and ok[y, x + 1] and ok[y - 1, x] and ok[y + 1, x]): continue
            J = np.stack([(Pm[y, x + 1] - Pm[y, x - 1]) / 2, (Pm[y + 1, x] - Pm[y - 1, x]) / 2], 1)
            if not np.isfinite(J).all() or min(np.linalg.norm(J[:, 0]), np.linalg.norm(J[:, 1])) < 1e-5: continue
            t = np.linalg.lstsq(J, d, rcond=None)[0] * L; m = float(np.linalg.norm(t))
            if not .8 < m < 90. * PX: continue
            u = np.linspace(0, 1, max(2, int(m / 2.5) + 2))[:, None]; pts = np.array([x + .5, y + .5]) + t * u + np.array([-t[1], t[0]]) * (bend * s.rng.uniform(-1, 1)) * u * u
            x0, y0 = np.maximum(np.floor(pts.min(0)).astype(int) - 2, 0); x1, y1 = np.minimum(np.ceil(pts.max(0)).astype(int) + 3, n); X, Y = np.meshgrid(np.arange(x0, x1) + .5, np.arange(y0, y1) + .5); best = np.full(X.shape, 9.); at = np.zeros(X.shape)
            for j in range(len(pts) - 1):
                a, e = pts[j], pts[j + 1] - pts[j]; h = np.clip(((X - a[0]) * e[0] + (Y - a[1]) * e[1]) / max(float(e @ e), 1e-9), 0, 1); dist = np.hypot(X - a[0] - e[0] * h, Y - a[1] - e[1] * h); k = dist < best; best[k] = dist[k]; at[k] = ((j + h) / (len(pts) - 1))[k]
            c = np.clip(wide * (1 - .5 * at) / 2 + .5 - best, 0, 1) * soft * (1 - .45 * at ** 2); v = A[y0:y1, x0:x1]; k = c > v; v[k] = c[k]; T[y0:y1, x0:x1][k] = s.rng.random()
        return A[ok], T[ok]

    def brows(s, ok, P, col, a):
        """Brows are hairs: about two hundred a side, each drawn alone, over a faint shade on the skin below them. a is where
        the free brow card lies (0 to 1); it only says where hairs may root."""
        q = s.spec; k = s.k; hair = np.array(q['hair']); tone = hair * (.80 if float(hair @ LUM) < .12 else .60 if q.get('old') else .46) * np.array([1.05, 1., .93]) + .003
        col = col * (1 - .30 * np.clip(a, 0, 1)[:, None]); n = int((520 if q['g'] > .5 else 340) * (1 - (.55 if q.get('old') else .25) * min(q.get('lines', 0.), 1.)))
        for g in (-1, 1):
            idx = np.flatnonzero((a > .12) & (np.sign(P[:, 0]) == g))
            if len(idx) < 40: continue
            ax = np.abs(P[idx, 0]); x0, x1 = np.quantile(ax, .02), np.quantile(ax, .98); fit = np.polyfit(ax, P[idx, 2], 2, w=a[idx]); w = a[idx] ** .8; r = s.rng.choice(idx, n, p=w / w.sum())
            u = np.clip((np.abs(P[r, 0]) - x0) / max(x1 - x0, 1e-6), 0, 1); off = (P[r, 2] - np.polyval(fit, np.abs(P[r, 0]))) / (.004 * k)
            th = np.radians(np.interp(u, [0, .22, .6, 1.], [72, 34, 8, -20]) - 13 * np.clip(off, -1.5, 1.5) + s.rng.normal(0, 9, n)); way = np.stack([g * np.cos(th), np.zeros(n), np.sin(th)], 1)
            long = np.interp(u, [0, .3, .7, 1.], [.0055, .0085, .0080, .0050]) * k * s.rng.uniform(.7, 1.2, n)
            A, T = s.hairs(ok, P, r, way, long, 1.5, .18, .9); col = col * (1 - A[:, None]) + tone * (.55 + .9 * T)[:, None] * A[:, None]
        return col

    def fuzz(s, ok, P, col, g, m, ear):
        """Single hairs break the hair line, the scalp shows the lie of the hair below the ribbons, a day's beard is dots and the
        rim of a grown beard is hairs. g is the scalp (0 to 1), m the beard, ear where the ears are."""
        q = s.spec; k = s.k; hair = np.array(q['hair']); st = q['style']; R = s.rng; curl = st in ('crop', 'curls', 'puff')
        def lie(Q):
            a = s.az(Q)[:, None]; f = np.array([0, .75, .45]) + np.sign(Q[:, :1]) * [.25, 0, 0]; t1 = step(50, 85, a); t2 = step(105, 150, a)
            d = unit(f * (1 - t1) + np.array([0, .95, -.30]) * t1 * (1 - t2) + np.array([0, .15, -1.]) * t2); return unit(R.normal(0, 1, d.shape)) if curl else unit(d + R.normal(0, .22, d.shape))
        def lay(w, n, lo, hi, way, tone, cover, wide=1.2):
            nonlocal col
            w = np.clip(w, 0, None)
            if w.sum() < 1e-6 or n < 1: return
            r = R.choice(len(P), n, p=w / w.sum()); A, T = s.hairs(ok, P, r, way(P[r]), R.uniform(lo, hi, n) * k, wide, .3); A = A * cover; col = col * (1 - A[:, None]) + tone * (.55 + .9 * T)[:, None] * A[:, None]
        lay(step(.55, .9, g), 2600 if curl else 1500, .0022 if curl else .007, .0046 if curl else .015, lie, hair * .72 + .002, .55, 1.4)
        lay(step(.04, .22, g) * step(.85, .5, g) * ~ear, 560, .0025 if curl else .005, .005 if curl else .013, lie, hair * .62 + .002, .9)
        kind = q['beard']; day = 1. if kind == 'stubble' else q.get('shadow', 0.)
        if day: lay(s.beard(P, 'stubble') * ~ear * step(s.chin - .020 * k, s.chin - .004 * k, P[:, 2]), int(5200 * day), .0012, .0026, lambda Q: unit(np.array([0, -.15, -1.]) + R.normal(0, .35, Q.shape)), hair * .50 + .004, .55, .9)
        elif kind: lay(4 * m * (1 - m) * ~ear, 460, .003, .007, lambda Q: unit(np.array([0, -.2, -1.]) + np.sign(Q[:, :1]) * [.35, 0, 0] + R.normal(0, .3, Q.shape)), hair * .55 + .003, .9)
        return col

    def iris(s, e, apex):
        """The eye picture (linear light), painted anew: a black pupil, an iris of a clear dark colour with fibres and a lighter
        ring round the pupil, a dark rim, and a white that is never white. apex is where the front of each ball lies."""
        n = len(e); Y, X = np.mgrid[0:n, 0:n] + .5; lum = e @ LUM; out = e.copy(); far = np.full((n, n), 9.); q = s.spec
        tone = np.array(q.get('iris', IRISES.get(q.get('eye', 'brown'), IRISES['brown'])), float)
        for ax, ay in apex:
            m = (lum < .03) & (np.hypot(X - ax, Y - ay) < n * .075)
            if m.sum() < 30: continue
            half = np.hypot(X - ax, Y - ay) < n * .36
            cx, cy = X[m].mean(), Y[m].mean(); r = np.hypot(X - cx, Y - cy) / (math.sqrt(m.sum() / math.pi) * IRIS); a = np.arctan2(Y - cy, X - cx); far = np.where(half, np.minimum(r, far), far)
            fib = .5 + .5 * np.sin(a * 61 + 4 * np.sin(a * 7)) * np.sin(a * 23 + 1.3)
            c = tone * ((.62 + .75 * fib * step(.34, .50, r) + .55 * np.exp(-((r - .50) / .13) ** 2)) * (1 - .80 * step(.70, 1.0, r)) * step(.31, .37, r))[..., None]
            w = (step(1.07, .97, r) * half)[..., None]; out = out * (1 - w) + c * w
        white = step(1.00, 1.10, far)[..., None]; t = (step(1.8, 3.2, far) * .34)[..., None]; pale = np.clip(.39 + (out - .5) * .22, .22, .46) * (np.array([.95, .88, .83]) * (1 - t) + np.array([.84, .52, .48]) * t)
        return out * (1 - white) + pale * white

    # ------------------------------------------------------------ the hair

    def thin(s, room=ROOM):
        """Keeps the ribbons of one head under their number of triangles. Straight runs lose their middle points; when that is
        not enough, some ribbons of the body of the hair go and the ones that stay grow wider, so the head stays as full. The
        fine ones (hair line, loose hairs, lashes) and the beard are left alone."""
        def keep(p, x, tol):
            k = np.zeros(len(p), bool); k[[0, -1]] = True; todo = [(0, len(p) - 1)]
            if len(p) > 4: k[int(np.abs(x - .2).argmin())] = True; k[int(np.abs(x - .6).argmin())] = True
            while todo:
                a, b = todo.pop()
                if b - a < 2: continue
                e = p[b] - p[a]; d = np.linalg.norm(np.cross(p[a + 1:b] - p[a], e / max(np.linalg.norm(e), 1e-9)), axis=1); j = int(d.argmax())
                if d[j] > tol: k[a + 1 + j] = True; todo += [(a, a + 1 + j), (a + 1 + j, b)]
            return k
        sparse = s.spec.get('sparse', 1.); room = int(room * (.55 + .45 * sparse)); was = sum(2 * (len(q[0]) - 1) for q in s.strands); out = []
        for (p, n, x, num, lay, w), kind in zip(s.strands, s.kind): k = keep(p, x, .0016 if kind == 0 else .0008); out.append((p[k], n[k], x[k], num, lay[k], w[k]))
        tri = lambda q: 2 * (len(q[0]) - 1); body = [i for i, k in enumerate(s.kind) if k == 0]; fine = sum(tri(out[i]) for i, k in enumerate(s.kind) if k and k != 5); have = sum(tri(out[i]) for i in body); share = min(1., max(room - fine, 1500) / max(have, 1))
        if share < 1:
            stay = set(int(body[j]) for j in s.rng.permutation(len(body))[:int(len(body) * share)]); wider = max(1., min(sparse ** 1.5 / share, 3.))
            out2 = []; kind2 = []
            for i, q in enumerate(out):
                if s.kind[i] == 0 and i not in stay: continue
                # only long hair becomes a wide ribbon: a short tuft that grows wider is a scale
                long = float(np.linalg.norm(np.diff(q[0], axis=0), axis=1).sum()); grow = 1 + (wider - 1) * float(step(.02, .07, long))
                # a wide ribbon is many hairs, so it is never as dark or as light as one hair may be
                out2.append(q if s.kind[i] else q[:4] + (q[4] + (.80 - q[4]) * min(1., (grow - 1) * .45), np.minimum(q[5] * grow, WIDE))); kind2.append(s.kind[i])
            out, s.kind = out2, kind2
        s.strands = out; body = sum(1 for k in s.kind if k == 0); edge = sum(1 for k in s.kind if k == 1)
        print('THIN %s: %d triangles of hair before, %d now (%d ribbons in the body, %d thin ones at the hair line = %d percent more, %d loose, lashes and the rest %d)' % (s.name, was, sum(tri(q) for q in out), body, edge, round(100 * edge / max(body, 1)), sum(1 for k in s.kind if k == 2), sum(1 for k in s.kind if k > 2)))
