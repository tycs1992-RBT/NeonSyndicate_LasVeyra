"""The dressing of the halls of four hidden places (Kiln, Choir, Tidegrave, Rimehollow): ONE kit of pieces (ribs, arches,
trims, portal frames, windows with their pool of light, niches with things in them, lamps, hanging things, drawn floors)
and ONE way to place it (bays along a round or a straight wall). It lies over the halls that are there, in the same frame
(origin = gate sill, x across, y up, z in), and has no solid boxes: everything below 2.6 m stays within 0.4 m of a wall.
  blender -b --factory-startup -t 4 -P place_dress.py -- <Resources/Look/Kit> <picture folder or -> [+tag=r1] [+only=kiln,choir]
Writes place_<name>_halls.bytes (near and far level; place_kiln_dress.bytes was taken) and one contact sheet of eight views.
Surfaces: stone (ribs), dark (iron, crust), pale (salt, bone, bronze), crystal (the family's), light (painted, laid over)."""
import bpy, sys, os, math, struct, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import kitlib, place_base as PB, place_kiln as KI, place_choir as CH, place_tide as TI, place_rime as RI

UP = np.array((0., 1., 0.)); HW = 1.7
def nz(v): v = np.asarray(v, float); return v / max(1e-9, float(np.linalg.norm(v)))
def Bf(V): return np.asarray(V, float)[..., [0, 2, 1]]
def V3(x, y, z): return np.array((x, y, z), float)


class Dress:
    SLOTS = ('stone', 'dark', 'pale', 'crystal', 'light')
    def __init__(s, seed): s.P = []; s.C = []; s.S = []; s.K = []; s.Y = []; s.g = np.random.default_rng(seed); s.floor = 0.; s.keep = False
    def tris(s, V, F, slot, centre=None, face=None, col=None, alpha=None):
        V = np.asarray(V, float); T = []
        for f in F: T += [(f[0], f[1], f[2]), (f[0], f[2], f[3])] if len(f) == 4 else [tuple(f)]
        T = np.array(T, int); Vb = Bf(V); n = np.cross(Vb[T[:, 1]] - Vb[T[:, 0]], Vb[T[:, 2]] - Vb[T[:, 0]])
        want = Vb[T].mean(1) - Bf(centre) if centre is not None else np.tile(Bf(face), (len(T), 1))
        bad = (n * want).sum(1) < 0; T[bad] = T[bad][:, ::-1]; T = T[np.linalg.norm(n, axis=1) > 1e-10]
        if not len(T): return
        if slot == 'light': c = np.asarray(col, float); c = np.tile(c, (len(V), 1)) if c.ndim == 1 else c
        else:
            ao = np.clip(.5 + .5 * (V[:, 1] - s.floor) / 2.4, .5, 1.); a = np.zeros(len(V)) if slot != 'crystal' else .75 + .25 * np.clip(np.full(len(V), .6) if alpha is None else alpha, 0, 1)
            c = np.stack([ao, np.full(len(V), .5), np.full(len(V), s.g.random()), a], 1)
        s.P.append(Vb[T]); s.C.append(c[T]); s.S.append(np.full(len(T), s.SLOTS.index(slot))); s.K.append(np.full(len(T), s.keep)); s.Y.append(np.full(len(T), s.floor))
    def res(s, far=False):
        P = np.concatenate(s.P); C = np.concatenate(s.C); S = np.concatenate(s.S); k = np.concatenate(s.K)
        if far: P, C, S = P[k], C[k], S[k]
        V = P.reshape(-1, 3); T = np.arange(len(V)).reshape(-1, 3); n = np.cross(P[:, 1] - P[:, 0], P[:, 2] - P[:, 0]); n /= np.linalg.norm(n, axis=1)[:, None]
        used = [i for i in range(len(s.SLOTS)) if (S == i).any()]; S2 = np.array([used.index(i) for i in S])
        return (V, T, np.repeat(n[:, None, :], 3, 1), C, S2, [s.SLOTS[i] for i in used], np.zeros((len(V), 2)))


# ---------------------------------------------------------------- the pieces
def sweep(D, pts, nrm, w, d, slot, back=.3, closed=False):
    """a bar along a line: w wide across, d out along nrm (the side that looks into the room) and back into the wall"""
    pts = np.asarray(pts, float); m = len(pts); nrm = np.asarray(nrm, float); nrm = np.tile(nrm, (m, 1)) if nrm.ndim == 1 else nrm; R = []
    for i in range(m):
        a = pts[(i - 1) % m] if (closed or i > 0) else pts[i]; b = pts[(i + 1) % m] if (closed or i < m - 1) else pts[i]
        t = nz(b - a); n = nz(nrm[i] - t * np.dot(nrm[i], t)); sd = np.cross(t, n)
        R.append([pts[i] - sd * w / 2 - n * back, pts[i] + sd * w / 2 - n * back, pts[i] + sd * w / 2 + n * d, pts[i] - sd * w / 2 + n * d])
    R = np.array(R)
    for i in range(m if closed else m - 1):
        V = np.concatenate([R[i], R[(i + 1) % m]]); D.tris(V, [(q, (q + 1) % 4, 4 + (q + 1) % 4, 4 + q) for q in range(4)], slot, centre=V.mean(0))
    if not closed:
        D.tris(R[0], [(0, 1, 2, 3)], slot, face=nz(pts[0] - pts[1])); D.tris(R[-1], [(0, 1, 2, 3)], slot, face=nz(pts[-1] - pts[-2]))
def box(D, c, size, slot, X=(1, 0, 0), Z=(0, 0, 1)):
    c = np.asarray(c, float); X = nz(X); Z = nz(Z)
    V = [c + X * sx * size[0] / 2 + UP * sy * size[1] / 2 + Z * sz * size[2] / 2 for sx in (-1, 1) for sy in (-1, 1) for sz in (-1, 1)]
    D.tris(V, [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)], slot, centre=c)
def cone(D, base, axis, r0, r1, h, sides, slot, tip=0., rot=0.):
    """a round piece from base along axis; with a tip it ends in a point. Crystal pieces carry root 0 to tip 1."""
    base = np.asarray(base, float); ax = nz(axis); u = nz(np.cross(ax, (.31, .2, .93))); v = np.cross(ax, u); A = rot + np.arange(sides) * 2 * math.pi / sides
    ring = lambda r, hh: [base + ax * hh + (u * math.cos(a) + v * math.sin(a)) * r for a in A]
    V = ring(r0, 0) + ring(r1, h) + [base, base + ax * (h + tip)]; al = [0.] * sides + [h / (h + tip + 1e-9)] * sides + [0., 1.]
    F = [(i, (i + 1) % sides, sides + (i + 1) % sides, sides + i) for i in range(sides)] + [(2 * sides, (i + 1) % sides, i) for i in range(sides)] + [(2 * sides + 1, sides + i, sides + (i + 1) % sides) for i in range(sides)]
    D.tris(V, F, slot, centre=base + ax * h * .5, alpha=np.array(al))
def fan(D, pts, cols, face=UP, mid=None, midcol=None):
    pts = np.asarray(pts, float); cols = np.asarray(cols, float); cols = np.tile(cols, (len(pts), 1)) if cols.ndim == 1 else cols
    c = pts.mean(0) if mid is None else np.asarray(mid, float); cc = cols.mean(0) if midcol is None else np.asarray(midcol, float); n = len(pts)
    D.tris(np.concatenate([[c], pts]), [(0, 1 + i, 1 + (i + 1) % n) for i in range(n)], 'light', face=face, col=np.concatenate([[cc], cols]))
def band(D, A, Bp, ca, cb, face=UP, closed=False):
    A = np.asarray(A, float); Bp = np.asarray(Bp, float); n = len(A); V = np.concatenate([A, Bp]); C = np.concatenate([np.tile(ca, (n, 1)), np.tile(cb, (n, 1))])
    D.tris(V, [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n if closed else n - 1)], 'light', face=face, col=C)
def circle(c, y, r, n=32, a0=0., a1=360.):
    return [V3(c[0] + r * math.cos(math.radians(a)), y, c[1] + r * math.sin(math.radians(a))) for a in np.linspace(a0, a1, n, endpoint=(a1 - a0) < 359.9)]
def rings(D, c, y, radii, cols, n=36):
    """a drawn floor: rings of paint from the middle out; cols holds one colour for each radius"""
    for i in range(len(radii) - 1): band(D, circle(c, y, radii[i], n), circle(c, y, radii[i + 1], n), cols[i], cols[i + 1], closed=True)
def arch(o, right, span, ys, ya, y0=None, n=6, point=78.):
    """the line of an arch that stands on o, runs along right, springs at ys and peaks at ya; with y0 it has legs"""
    L = [(span / 2 * (1 - math.cos(u * math.pi / 2)) ** .85, ys + (ya - ys) * math.sin(u * math.radians(point)) / math.sin(math.radians(point))) for u in np.linspace(0, 1, n)]
    p2 = ([(0., y0)] if y0 is not None else []) + L + [(span - x, y) for x, y in L[-2::-1]] + ([(span, y0)] if y0 is not None else [])
    o = np.asarray(o, float) * (1, 0, 1); r = nz(right); p2 = np.array(p2); pts = [o + r * x + UP * y for x, y in p2]; N = []
    for i in range(len(p2)): t = nz(p2[min(len(p2) - 1, i + 1)] - p2[max(0, i - 1)]); N.append(r * t[1] - UP * t[0])
    return pts, N, p2
def rib(D, c, a, prof, w, d, slot, back=.3):
    """a rib of a round room: up the wall at angle a and inwards along prof (radius, height)"""
    rad = V3(math.cos(math.radians(a)), 0, math.sin(math.radians(a))); p2 = np.asarray(prof, float); N = []
    for i in range(len(p2)): t = nz(p2[min(len(p2) - 1, i + 1)] - p2[max(0, i - 1)]); N.append(-rad * t[1] + UP * t[0])
    sweep(D, [V3(c[0], 0, c[1]) + rad * r + UP * y for r, y in p2], N, w, d, slot, back)
def wallpt(c, r, a):
    """a spot on a round wall: its foot, the way along the wall, the way into the room"""
    ca, sa = math.cos(math.radians(a)), math.sin(math.radians(a)); return V3(c[0] + r * ca, 0, c[1] + r * sa), V3(-sa, 0, ca), V3(-ca, 0, -sa)
def lerp(a, b, t): return np.asarray(a, float) * (1 - t) + np.asarray(b, float) * t
def window(D, P, t, n, w, y0, ys, ya, top, bot, pool=None, reach=4., frame='stone', off=.3, bars=1):
    """a pointed window on a wall: frame, a lit pane, dark bars, and the pool of its light on the floor"""
    o = P - t * w / 2; pts, N, p2 = arch(o, t, w, ys, ya, y0); sweep(D, pts, n, .2, off + .1, frame, .3); sweep(D, [o + UP * y0, o + t * w + UP * y0], n, .2, off + .12, frame, .3)
    hv = lambda y: (y - y0) / (ya - y0)
    fan(D, [p + n * off for p in pts], [lerp(bot, top, hv(y)) for _, y in p2], n, mid=o + t * w / 2 + UP * (y0 + ys) / 2 + n * off, midcol=lerp(bot, top, .45))
    for k in range(bars):
        x = w * (k + 1) / (bars + 1); yt = ys + (ya - ys) * (1 - abs(2 * x / w - 1)) ** .7 - .05; sweep(D, [o + t * x + UP * y0, o + t * x + UP * yt], n, .09, off + .05, 'dark', 0.)
    sweep(D, [o + UP * ys, o + t * w + UP * ys], n, .08, off + .05, 'dark', 0.)
    if pool is not None:
        fl = D.floor + .05; q = [P + t * (x - w / 2) * (1 + .3 * hv(y)) + n * (.9 + hv(y) * reach) for x, y in p2]; q = [V3(p[0], fl, p[2]) for p in q]
        fan(D, q, [tuple(pool[:3]) + (pool[3] * (1 - .8 * hv(y)),) for _, y in p2], UP, midcol=tuple(pool[:3]) + (pool[3] * .8,))
def portal(D, P, t, n, h, slot='stone', w=2 * HW + .5):
    pts, N, _ = arch(P - t * w / 2, t, w, D.floor + h - .9, D.floor + h + .55, D.floor); sweep(D, pts, n, .34, .3, slot, .3)
    box(D, P + UP * (D.floor + h + .75) + n * .1, (.5, .6, .5), slot, t, n)
def kite(D, c, h, w, t, n, col, core=None):
    """a lit shape with corners (never a soft ball): two crossed diamonds"""
    c = np.asarray(c, float); core = col if core is None else core
    for a, b in ((t, n), (n, t)): fan(D, [c + UP * h / 2, c + a * w / 2, c - UP * h / 2, c - a * w / 2], col, b, mid=c, midcol=core)
def crystals(D, P, t, n, k, h, glow=None, wide=.9):
    for j in range(k):
        g = D.g.random(4); b = P + t * (g[0] - .5) * wide + n * .1 + UP * D.floor; hh = h * (.45 + .55 * g[1]); r = .09 + .05 * hh
        cone(D, b, UP + t * (g[2] - .5) * .5 + n * g[3] * .22, r, r * .7, hh * .75, 5, 'crystal', tip=hh * .25, rot=g[0] * 6)
    if glow is not None: kite(D, P + n * .2 + UP * (D.floor + h * .45), h * .7, .3, t, n, glow, (min(1, glow[0] + .3), min(1, glow[1] + .3), 1., glow[3]))
def chain(D, top, length, hook=True):
    top = np.asarray(top, float); sweep(D, [top, top - UP * length], (1, 0, 0), .06, .03, 'dark', .03)
    if hook: box(D, top - UP * (length + .1), (.2, .2, .2), 'dark')
def icicles(D, pts, lo=.5, hi=1.5):
    for p in pts: g = D.g.random(3); h = lo + (hi - lo) * g[0]; cone(D, np.asarray(p, float) + UP * .05, -UP + V3(g[1] - .5, 0, g[2] - .5) * .08, .07 + .05 * h, .02, h * .8, 5, 'crystal', tip=h * .2, rot=g[1] * 6)
def terraces(D, P, t, n, w, steps=3, slot='pale'):
    for k in range(steps): dp = .4 - .12 * k; box(D, P + n * (dp / 2 - .1) + UP * (D.floor + .055 + .11 * k), (w * (1 - .16 * k), .11, dp + .2), slot, t, n)
def tongs(D, P, t, n):
    for sgn in (-1, 1): sweep(D, [P + t * sgn * .16 + UP * (D.floor + 1.0) + n * .3, P - t * sgn * .1 + UP * (D.floor + 2.25) + n * .3], n, .06, .05, 'dark', 0.)
    box(D, P + UP * (D.floor + 2.3) + n * .2, (.36, .08, .4), 'dark', t, n)
def mould(D, P, t, n, glow):
    box(D, P + n * .1 + UP * (D.floor + .17), (.8, .34, .6), 'pale', t, n); c = P + n * .1 + UP * (D.floor + .36)
    fan(D, [c + t * .3 + n * .22, c + t * .3 - n * .12, c - t * .3 - n * .12, c - t * .3 + n * .22], glow, UP)
def slagcone(D, P, t, n): g = D.g.random(); cone(D, P + n * .05 + UP * (D.floor - .02), UP, .4, .07, .55 + .4 * g, 7, 'dark', tip=.06)
def pipes(D, P, t, n, k=5):
    for j in range(k): x = (j - (k - 1) / 2) * .3; h = 2.4 + 1.9 * (1 - abs(j - (k - 1) / 2) / k * 1.6); cone(D, P + t * x + n * .16 + UP * (D.floor + .1), UP, .11, .13, h, 6, 'pale', tip=.12)
def lamp(D, P, t, n, y, col, reach=2.4):
    """a lamp of painted light: bracket, chain, a crystal that points down, a lit shape in it and a star of light on the floor"""
    a = P + UP * (D.floor + y); sweep(D, [a, a + n * .9], UP, .08, .08, 'dark', .0); tip = a + n * .85; chain(D, tip, .45, False)
    cone(D, tip - UP * .45, -UP, .1, .2, .5, 5, 'crystal', tip=.55); kite(D, tip - UP * 1., .9, .34, t, n, col, (min(1, col[0] + .35), min(1, col[1] + .35), 1., col[3]))
    c = V3(tip[0], D.floor + .05, tip[2]); A = np.linspace(0, 2 * math.pi, 16, endpoint=False); q = [c + V3(math.cos(x), 0, math.sin(x)) * (reach if i % 2 == 0 else reach * .5) for i, x in enumerate(A)]
    fan(D, q, tuple(col[:3]) + (0.,), UP, mid=c, midcol=tuple(col[:3]) + (.55,))
def wash(D, P, t, n, w, y0, ys, ya, col, off=.06):
    """painted light on a wall in the shape of a pointed arch: full in the middle, nothing at the rim"""
    pts, N, p2 = arch(P - t * w / 2, t, w, D.floor + ys, D.floor + ya, D.floor + y0); fan(D, [p + n * off for p in pts], tuple(col[:3]) + (0.,), n, mid=P + UP * (D.floor + (y0 + ys) / 2) + n * off, midcol=col)
def seam(D, c, a, prof, d, col, w=.07):
    """a line of light along the inner face of a rib"""
    rad = V3(math.cos(math.radians(a)), 0, math.sin(math.radians(a))); t = V3(-rad[2], 0, rad[0]); p2 = np.asarray(prof, float); A = []; Bq = []
    for i in range(len(p2)):
        tt = nz(p2[min(len(p2) - 1, i + 1)] - p2[max(0, i - 1)]); N = -rad * tt[1] + UP * tt[0]; q = V3(c[0], 0, c[1]) + rad * p2[i][0] + UP * p2[i][1] + N * (d + .015); A.append(q - t * w); Bq.append(q + t * w)
    band(D, A, Bq, col, col, face=-rad - UP)
def canopy(D, x0, span, ys, ya, z0, z1, col, hole=None, step=1.5):
    """a dark painted ceiling that follows the line of the arches from z0 to z1; hole = (x, z, half width) stays open"""
    pts, N, p2 = arch((x0, 0, 0), (1, 0, 0), span, ys, ya, None, n=7); Z = np.linspace(z0, z1, max(2, int((z1 - z0) / step) + 1))
    for a, b in zip(Z[:-1], Z[1:]):
        for i in range(len(pts) - 1):
            q = [pts[i] + UP * .12 + V3(0, 0, a), pts[i + 1] + UP * .12 + V3(0, 0, a), pts[i + 1] + UP * .12 + V3(0, 0, b), pts[i] + UP * .12 + V3(0, 0, b)]; m = np.mean(q, 0)
            if hole is not None and abs(m[0] - hole[0]) < hole[2] and abs(m[2] - hole[1]) < hole[2]: continue
            D.tris(q, [(0, 1, 2, 3)], 'light', face=-UP, col=col)
def trim_line(D, a, b, n, y, slot='stone', w=.24, d=.16): sweep(D, [np.asarray(a, float) * (1, 0, 1) + UP * y, np.asarray(b, float) * (1, 0, 1) + UP * y], n, w, d, slot, .3)
def trim_round(D, c, r, y, doors, tol, slot='stone', w=.24, d=.16):
    ds = sorted(d0 % 360 for d0 in doors)
    for i, d0 in enumerate(ds):
        a0 = d0 + tol; a1 = ds[(i + 1) % len(ds)] - tol + (360 if i == len(ds) - 1 else 0); A = np.linspace(a0, a1, max(3, int((a1 - a0) / 9)))
        sweep(D, [wallpt(c, r, a)[0] + UP * y for a in A], [wallpt(c, r, a)[2] for a in A], w, d, slot, .3)
def near(a, b, tol): return abs((a - b + 180.) % 360. - 180.) < tol


# ---------------------------------------------------------------- the four places
EMB = (1., .30, .04, .92); CRUST = (.03, .02, .02, .9)
def kiln(D):
    D.floor = 0.
    # the throat: three brick arches, kerbs, a slag channel with a crust from the hearth to the hall door, tools on the walls
    for z in (3.2, 7., 10.8):
        D.keep = True; pts, N, _ = arch((-4, 0, z), (1, 0, 0), 8., 2.9, 4.75, 0.); sweep(D, pts, N, .5, .4, 'stone'); D.keep = False
        for x in (-1.3, 1.3): chain(D, (x, 4.45, z), .9 + .5 * D.g.random())
    SOOT = (.022, .016, .014, .93); D.keep = True; canopy(D, -4., 8., 2.9, 4.75, 2.1, 11.9, SOOT); canopy(D, -9., 18., 4.6, 8.3, 14.1, 43.9, SOOT, (KI.SKY[0], KI.SKY[1], 1.9)); D.keep = False
    for s in (-1, 1): trim_line(D, (s * 4, 0, 3.7), (s * 4, 0, 10.3), (-s, 0, 0), .12)
    band(D, [(-.45, .04, 8.3), (-.45, .04, 13.9)], [(.45, .04, 8.3), (.45, .04, 13.9)], EMB, EMB)
    z = 8.3
    while z < 13.7:
        L = .5 + .6 * D.g.random(); g = D.g.random(4) * .1; fan(D, [(-.5, .06, z), (.5 - g[0], .06, z + g[1]), (.5, .06, z + L), (-.5 + g[2], .06, z + L - g[3])], CRUST); z += L + .07
    for x, zz, f in ((4, 5., tongs), (4, 8.9, lambda *a: mould(*a, glow=(1., .42, .06, .85))), (-4, 5., slagcone), (-4, 8.9, tongs), (-4, 6.2, slagcone), (4, 6.6, slagcone)):
        s = 1 if x > 0 else -1; f(D, V3(x, 0, zz), V3(0, 0, 1), V3(-s, 0, 0))
    # the wheel hall: four great arches between the cross walls, niches with moulds, tongs, cones and ember crystal, a seam that leads on
    for z in (16.8, 24.6, 33., 41.2):
        D.keep = True; pts, N, _ = arch((-9, 0, z), (1, 0, 0), 18., 4.6, 8.3, 0.); sweep(D, pts, N, .6, .4, 'stone'); D.keep = False
        for x in (-3., 3.): chain(D, (x, 7.6 - abs(x) * .12, z), 1.6 + 1.2 * D.g.random())
    things = {18.9: 'mould', 26.8: 'tongs', 31.: 'cones', 35.: 'crystal', 39.1: 'mould', 42.9: 'cones'}
    for s in (-1, 1):
        for zz, what in things.items():
            if s < 0: what = {'mould': 'crystal', 'tongs': 'cones', 'cones': 'tongs', 'crystal': 'mould'}[what]
            P = V3(s * 9, 0, zz); t = V3(0, 0, 1); n = V3(-s, 0, 0); pts, N, _ = arch(P - t * .8, t, 1.6, 2.5, 3.3, .0); sweep(D, pts, n, .2, .4, 'stone'); wash(D, P, t, n, 1.4, .1, 2.3, 3.1, (1., .34, .05, .5 if what in ('mould', 'crystal') else .22))
            if what == 'mould': mould(D, P, t, n, (1., .42, .06, .85))
            elif what == 'tongs': tongs(D, P, t, n)
            elif what == 'cones': slagcone(D, P - t * .3, t, n); slagcone(D, P + t * .35, t, n)
            else: crystals(D, P, t, n, 4, 1.5, (1., .36, .05, .9))
        for z0, z1 in ((14.6, 20.3), (21.7, 28.3), (29.7, 36.3), (37.7, 43.4)): trim_line(D, (s * 9, 0, z0), (s * 9, 0, z1), (-s, 0, 0), .14)
    for z0, z1 in ((14.6, 20.2), (21.8, 28.2), (29.8, 36.2), (37.8, 43.6)):
        band(D, [(-.34, .04, z0), (-.34, .04, z1)], [(.34, .04, z0), (.34, .04, z1)], (.02, .012, .01, .7), (.02, .012, .01, .7))
        band(D, [(-.1, .05, z0 + .2), (-.1, .05, z1 - .2)], [(.1, .05, z0 + .2), (.1, .05, z1 - .2)], EMB, EMB)
    portal(D, V3(0, 0, 14.), V3(1, 0, 0), V3(0, 0, 1), 4.6); portal(D, V3(0, 0, 44.), V3(-1, 0, 0), V3(0, 0, -1), 5.1)

GT, GB, GP = (.30, .66, 1., .92), (.04, .20, .62, .92), (.10, .42, 1., .72)
def choir(D):
    D.floor = CH.HALLY; c = (0., CH.CZ); R = 13.95; f = D.floor
    # the guardian hall: twelve bell ribs that meet in a ring, eight tall windows of blue glass with their pools, portals
    for k in range(12): D.keep = True; rib(D, c, 15 + 30 * k, [(R, f), (R, f + 4.8), (R - .35, f + 6.4), (R - 1.5, f + 7.7), (R - 3.7, f + 8.6), (R - 6.5, f + 9.15), (4.4, f + 9.45)], .45, .35, 'stone')
    sweep(D, circle(c, f + 9.45, 4.4, 24), -UP, .45, .35, 'pale', .1, closed=True); D.keep = False
    for a in range(0, 360, 30):
        P, t, n = wallpt(c, R, a)
        if a in (0, 90): portal(D, P, t, n, 4.5 if a == 90 else 4.5); continue
        if a in (60, 120): pipes(D, P + t * 1.9, t, n, 4); pipes(D, P - t * 1.9, t, n, 4); continue
        window(D, P, t, n, 2.6, f + .8, f + 5.4, f + 7.6, GT, GB, GP, 5.2, bars=2)
    trim_round(D, c, R, f + .12, (0, 90), 9.); sweep(D, circle(c, f + 4.8, R, 48), [wallpt(c, R, a)[2] for a in np.linspace(0, 360, 48, endpoint=False)], .22, .2, 'stone', .3, closed=True)
    # the shrine: a small apse of glass with one white lamp crystal over the plinth
    x0, x1, z0, z1 = -4., 4., 45., 51.; m = V3(0, 0, 48.)
    for s in (-1, 1):
        for z in (46.3, 48., 49.7): window(D, V3(s * 4, 0, z), V3(0, 0, 1), V3(-s, 0, 0), 1.05, f + .7, f + 3.9, f + 5.2, GT, GB, GP, 1.7, bars=1)
        for z, nn in ((z0, 1), (z1, -1)): window(D, V3(s * 2.95, 0, z), V3(1, 0, 0), V3(0, 0, nn), .95, f + .7, f + 3.9, f + 5.2, GT, GB, None, bars=1)
        for z in (z0 + .12, z1 - .12):
            a = V3(s * 3.88, 0, z); d = nz(m - a); sweep(D, [a + UP * f, a + UP * (f + 4.3), a * .5 + m * .5 + UP * (f + 5.45), m + UP * (f + 5.6)], [d, d, nz(d * .4 - UP), -UP], .22, .2, 'stone', .1)
        trim_line(D, (s * 4, 0, z0 + .2), (s * 4, 0, z1 - .2), (-s, 0, 0), f + .12)
    portal(D, V3(0, 0, z0), V3(1, 0, 0), V3(0, 0, 1), 4.5); portal(D, V3(0, 0, z1), V3(-1, 0, 0), V3(0, 0, -1), 4.5)
    top = m + UP * (f + 5.5); cone(D, top, -UP, .2, .3, 1.2, 6, 'crystal', tip=1.1); W = (.85, .93, 1., .95); kite(D, top - UP * 1.3, 1.1, .36, V3(1, 0, 0), V3(0, 0, 1), W, (1., 1., 1., 1.))
    A = np.linspace(0, 2 * math.pi, 12, endpoint=False); mk = lambda r: [V3(r * math.cos(a), f + .05, 48. + r * math.sin(a) * .9) for a in A]
    band(D, mk(.95), mk(2.7), (.7, .85, 1., .55), (.5, .75, 1., 0.), closed=True)

VIO = (.56, .22, 1., .9)
def tide(D):
    D.floor = TI.WF; c = TI.WC; R = TI.WR - .15; f = D.floor; broken = {3: 3, 6: 4, 8: 3}
    # the wheel hall: the ribs of a wrecked ship, pale as bone, salt terraces, violet crystal lit from inside, two lamps of its own
    for k in range(10):
        prof = [(R, f), (R, f + 2.4), (R - .35, f + 4.6), (R - 1.25, f + 6.4), (R - 2.65, f + 7.7), (R - 4.45, f + 8.5)][:broken.get(k, 6)]
        D.keep = True; rib(D, c, 36 * k, prof, .42, .38, 'pale'); D.keep = False; seam(D, c, 36 * k, prof, .38, (.5, .2, 1., .8))
    sweep(D, circle(c, f + 8.5, R - 4.45, 22, 20., 250.), -UP, .4, .3, 'pale', .1)
    for a0, a1, y in ((16, 80, 2.4), (100, 172, 2.4), (188, 258, 2.4), (286, 344, 4.6), (110, 160, 4.6)):
        A = np.linspace(a0, a1, 8); rr = R if y < 3 else R - .33; sweep(D, [wallpt(c, rr, a)[0] + UP * (f + y) for a in A], [wallpt(c, rr, a)[2] for a in A], .26, .14, 'pale', .2)
    for a in range(18, 360, 36):
        P, t, n = wallpt(c, R, a); terraces(D, P, t, n, 3.6)
        if a in (18, 162): lamp(D, P, t, n, 4.1, VIO, 3.6); wash(D, P, t, n, 5.4, .2, 4.6, 7.4, (.46, .17, 1., .62))
        elif a in (54, 126, 198, 342): crystals(D, P + n * .05, t, n, 5, 2.1, VIO, 1.6); wash(D, P, t, n, 3.4, .1, 2.6, 4.2, (.46, .17, 1., .42))
        else: crystals(D, P + n * .05, t, n, 3, 1.2, None, 1.4)
    rings(D, c, f + .05, (9.9, 10.5, 10.62, 10.8, 11.9), ((.3, .1, .7, 0.), (.3, .1, .7, .3), (.6, .3, 1., .85), (.10, .04, .22, .5), (.03, .01, .08, .7)))
    for a in (90, 270): P, t, n = wallpt(c, R, a); portal(D, P, t, n, 4.6, 'pale')
    # the shrine: two rib arches, lit crystal along the walls, one lamp over the plinth
    x0, x1, z0, z1 = TI.SHR; D.floor = f = TI.GF
    for z in (z0 + 1.4, z1 - 1.2): D.keep = True; pts, N, _ = arch((x0, 0, z), (1, 0, 0), x1 - x0, f + 3.3, f + 6.3, f); sweep(D, pts, N, .4, .36, 'pale'); D.keep = False
    for x in (-2.7, 0., 2.7): P = V3(x, 0, z1); crystals(D, P, V3(1, 0, 0), V3(0, 0, -1), 5, 2.4 if x == 0 else 1.8, VIO, 1.5); wash(D, P, V3(1, 0, 0), V3(0, 0, -1), 2.4, .1, 2.6, 4.4, (.46, .17, 1., .5)); terraces(D, P, V3(1, 0, 0), V3(0, 0, -1), 2.4)
    for z in (z0 + 2.7, z1 - 2.6): P = V3(x0, 0, z); crystals(D, P, V3(0, 0, 1), V3(1, 0, 0), 4, 1.7, VIO, 1.3); terraces(D, P, V3(0, 0, 1), V3(1, 0, 0), 2.)
    m = V3(0, f + 6.6, 145.5); chain(D, m, 1.5, False); cone(D, m - UP * 1.5, -UP, .14, .26, .7, 5, 'crystal', tip=.9); kite(D, m - UP * 2.4, 1.3, .44, V3(1, 0, 0), V3(0, 0, 1), (.72, .5, 1., .95), (1., .9, 1., 1.))
    A = np.linspace(0, 2 * math.pi, 12, endpoint=False); mk = lambda r: [V3(r * math.cos(a), f + .05, 145.5 + r * math.sin(a)) for a in A]
    band(D, mk(.95), mk(3.1), (.5, .2, 1., .34), (.5, .2, 1., 0.), closed=True)

ICE, ICE2, GLAZE, GDARK, LINE = (.16, .46, 1., .42), (.34, .68, 1., .62), (.06, .085, .13, .66), (.02, .03, .06, .8), (.30, .62, 1., .85); RFY = .09
def rime(D):
    # the guardian hall: frozen pillars with icicles, ribs that meet round the oculus, ice panes in the arches, a grey blue floor
    D.floor = f = 0.; c = RI.GC; R = RI.GR - .04; wall = RI.GWALL; top = RI.GTOP
    for k in range(10):
        a = 36 * k; P, t, n = wallpt(c, R, a); cone(D, P + n * .02, UP, .38, .3, wall, 8, 'stone'); box(D, P + UP * (wall + .15) + n * .05, (1., .3, .9), 'stone', t, n)
        D.keep = True; rib(D, c, a, [(R, wall + .3), (R - 1.3, wall + 2.6), (R - 3.7, wall + 4.4), (R - 7.1, wall + 5.4), (3.4, wall + 5.75)], .4, .35, 'stone'); D.keep = False
        for j in range(3): g = D.g.random(3); cone(D, P + t * (g[0] - .5) * .8 + n * .12, UP + t * (g[1] - .5) * .4, .16, .1, .9 + 1.1 * g[2], 5, 'crystal', tip=.5)
        icicles(D, [P + UP * wall + n * .3 + t * x for x in (-.3, 0., .3)], .6, 1.6)
        b = a + 18
        if near(b, 90, 12) or near(b, 270, 12): continue
        P, t, n = wallpt(c, R * math.cos(math.radians(9)), b); w = 2 * R * math.sin(math.radians(9)); pts, N, p2 = arch(P - t * w / 2, t, w, 4.3, 6.4, .25)
        sweep(D, pts, n, .24, .2, 'stone'); fan(D, [p + n * .12 for p in pts], [lerp(ICE, ICE2, (y - .25) / 6.2) for _, y in p2], n)
        icicles(D, [p + n * .1 for p in pts[3:-3]], .4, 1.1)
    D.keep = True; sweep(D, circle(c, wall + 5.75, 3.4, 20), -UP, .4, .35, 'stone', .1, closed=True); D.keep = False; icicles(D, circle(c, wall + 5.6, 3.4, 14), 1., 2.6)
    rings(D, c, RFY, (0., 3.5, 3.62, 3.8, 12.5, 12.62, 12.8, 13.9), ((.04, .06, .1, .7), (.04, .06, .1, .7), LINE, GLAZE, GLAZE, LINE, GDARK, GDARK))
    # the hollow (breach room): only the floor and the ring of ice overhead, nothing along its walls
    c = RI.HC; rings(D, c, RFY, (0., 3.5, 3.62, 3.8, 12.5, 12.62, 12.8, 13.9), ((.04, .06, .1, .7), (.04, .06, .1, .7), LINE, GLAZE, GLAZE, LINE, GDARK, GDARK))
    D.keep = True; sweep(D, circle(c, RI.HTOP - .5, 3.2, 18), -UP, .36, .3, 'stone', .1, closed=True); D.keep = False; icicles(D, circle(c, RI.HTOP - .6, 3.2, 12), .8, 2.2)
    # the gallery of the five bowls: an arch with an ice pane on each terrace, a darker floor, and every bowl drawn out
    hw = RI.GHW
    for z, y in ((65.6, RI.GY[0]), (77.6, RI.GY[1]), (87.4, RI.GY[2])):
        D.floor = y; D.keep = True; pts, N, p2 = arch((-hw, 0, z), (1, 0, 0), 2 * hw, y + 4.3, y + 6.5, y); sweep(D, pts, N, .45, .35, 'stone'); D.keep = False
        head = [(p, q) for p, q in zip(pts, p2) if q[1] >= y + 4.29]; fan(D, [p for p, _ in head], [lerp(ICE, ICE2, (q[1] - y - 4.3) / 2.2) for _, q in head], V3(0, 0, -1)); fan(D, [p for p, _ in head], ICE, V3(0, 0, 1))
        icicles(D, [p - UP * .25 for p, _ in head[1:-1]], .5, 1.5)
    for (z0, z1), y in (((62.3, 69.9), RI.GY[0]), ((74.5, 80.3), RI.GY[1]), ((84.9, 89.8), RI.GY[2])):
        band(D, [(-hw + .1, y + .05, z0), (-hw + .1, y + .05, z1)], [(hw - .1, y + .05, z0), (hw - .1, y + .05, z1)], GLAZE, GLAZE)
        for s in (-1, 1): band(D, [(s * (hw - .1), y + .06, z0), (s * (hw - .1), y + .06, z1)], [(s * (hw - .9), y + .06, z0), (s * (hw - .9), y + .06, z1)], GDARK, (.01, .02, .05, 0.))
    for x, y, z in RI.BRAZ:
        cc = (x, z); rings(D, cc, y + .07, (.55, 1.25, 1.4), ((.01, .015, .04, .8), (.01, .015, .04, .8), LINE), 20)
        for a in range(0, 360, 45):
            d = V3(math.cos(math.radians(a)), 0, math.sin(math.radians(a))); s = V3(-d[2], 0, d[0]) * .06; o = V3(x, y + .07, z)
            fan(D, [o + d * 1.5 - s, o + d * 1.5 + s, o + d * 2.05], LINE)

PLACES = {'kiln': (kiln, KI, 41), 'choir': (choir, CH, 42), 'tide': (tide, TI, 43), 'rime': (rime, RI, 44)}


def check(name, D, mod):
    """every piece between 0.6 and 2.6 m over its floor must lie within 0.45 m of a solid box of the place (a wall), and every
    face looks out of its piece (tris() saw to that). Gives the count of corners that stand free and the worst of them."""
    mod.SOL.clear(); mod.solids(); print('   solid', mod.SOL[0], flush=True); P = np.concatenate(D.P)[..., [0, 2, 1]].reshape(-1, 3); S = np.repeat(np.concatenate(D.S), 3); Y = np.repeat(np.concatenate(D.Y), 3)
    w = (S != 4) & (P[:, 1] > Y + .6) & (P[:, 1] < Y + 2.6); Q = P[w]; best = np.full(len(Q), 9.)
    for b in mod.SOL:
        ya = math.radians(b[7]); ti = math.radians(b[8]) if len(b) > 8 else 0.
        if abs(ti) > 1e-3 or b[5] < .9: continue                       # ramps and floors are no walls
        d = Q - np.array(b[1:4]); x = d[:, 0] * math.cos(ya) - d[:, 2] * math.sin(ya); z = d[:, 0] * math.sin(ya) + d[:, 2] * math.cos(ya)
        e = np.maximum(np.abs(np.stack([x, d[:, 1], z], 1)) - np.array(b[4:7]) / 2, 0); best = np.minimum(best, np.linalg.norm(e, axis=1))
    bad = best > .45; i = int(np.argmax(best)) if len(Q) else 0
    print('CHECK', name, 'corners low', len(Q), 'free', int(bad.sum()), 'worst', round(float(best.max()), 2) if len(Q) else 0, 'at', Q[i].round(1) if len(Q) else '', flush=True)
    for q in Q[bad][:: max(1, int(bad.sum()) // 6)][:6]: print('   free at', q.round(1), flush=True)


# ---------------------------------------------------------------- pictures: the halls as they are (read from the part files) with the dressing over them
def read(path):
    b = open(path, 'rb').read(); assert b[:4] == b'LKM1'; o = 8; nv, ns = struct.unpack_from('<ii', b, o); o += 8; names = []; rg = []
    for k in range(ns): L = struct.unpack_from('<i', b, o)[0]; o += 4; names.append(b[o:o + L].decode()); o += L; rg.append(struct.unpack_from('<ii', b, o)); o += 8
    dt = np.dtype([('p', '<f4', 3), ('n', 'i1', 4), ('c', 'u1', 4), ('u', '<f2', 2)]); rec = np.frombuffer(b, dt, nv, o); o += nv * dt.itemsize
    I = np.frombuffer(b, '<u4', sum(c for _, c in rg), o).reshape(-1, 3); sl = np.zeros(len(I), int)
    for k, (f0, cn) in enumerate(rg): sl[f0 // 3:(f0 + cn) // 3] = k
    I = I[:, [0, 2, 1]].astype(int); return rec['p'][:, [0, 2, 1]].astype(float), I, (rec['c'].astype(float) / 255.)[I], sl, names
def show(name, V, T, C, sl, names, mats):
    me = bpy.data.meshes.new(name); me.from_pydata(V.tolist(), [], T.tolist()); me.update()
    for n in names: me.materials.append(mats(n))
    me.polygons.foreach_set('material_index', sl.astype(np.int32)); a = me.color_attributes.new('Col', 'FLOAT_COLOR', 'CORNER'); a.data.foreach_set('color', C.reshape(-1, 4).astype(np.float32).ravel())
    o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); return o
def light_mat():
    m = bpy.data.materials.new('light'); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear(); a = nt.nodes.new('ShaderNodeAttribute'); a.attribute_name = 'Col'; a.attribute_type = 'GEOMETRY'
    e = nt.nodes.new('ShaderNodeEmission'); e.inputs['Strength'].default_value = 1.05; tr = nt.nodes.new('ShaderNodeBsdfTransparent'); mx = nt.nodes.new('ShaderNodeMixShader'); o = nt.nodes.new('ShaderNodeOutputMaterial')
    nt.links.new(a.outputs['Color'], e.inputs['Color']); nt.links.new(a.outputs['Alpha'], mx.inputs[0]); nt.links.new(tr.outputs[0], mx.inputs[1]); nt.links.new(e.outputs[0], mx.inputs[2]); nt.links.new(mx.outputs[0], o.inputs['Surface'])
    m.surface_render_method = 'BLENDED'; m.use_backface_culling = False; return m
# what the game's materials come to, by surface name: colour, or colour with its own light and strength
OLD = {'kiln': {'rock': (.37, .13, .06), 'char': (.1, .08, .07), 'slag': (.03, .028, .03), 'iron': (.07, .06, .055), 'vein': ((.5, .1, .02), (1., .3, .035), 2.2), 'lava': ((.5, .1, .02), (1., .3, .035), 2.6), 'crystal': ((.5, .12, .03), (1., .3, .04), 1.4)},
       'choir': {'stone': (.42, .43, .46), 'gild': (.6, .42, .14), 'crystal': ((.06, .22, .4), (.1, .45, .9), .5), 'rock': (.16, .17, .21)},
       'tide': {'basalt': (.125, .12, .15), 'pale': (.6, .56, .52), 'gold': (.7, .5, .16), 'crystal': (.2, .2, .22), 'void': (.2, .2, .22)},
       'rime': {'basalt': (.135, .15, .185), 'stone': (.135, .15, .185), 'slate': (.135, .15, .185), 'pale': (.5, .54, .6), 'snow': (.80, .84, .9), 'ice': ((.2, .4, .7), (.2, .5, 1.), .3), 'crystal': ((.2, .4, .7), (.2, .5, 1.), .3)}}
NEW = {'kiln': {'stone': (.34, .12, .07), 'dark': (.05, .045, .04), 'pale': (.30, .22, .15), 'crystal': ((.5, .12, .03), (1., .3, .04), 2.)},
       'choir': {'stone': (.50, .52, .57), 'dark': (.07, .06, .06), 'pale': (.62, .46, .18), 'crystal': ((.5, .7, .9), (.75, .9, 1.), 2.2)},
       'tide': {'stone': (.2, .19, .22), 'dark': (.04, .04, .055), 'pale': (.62, .58, .52), 'crystal': ((.12, .05, .2), (.5, .2, 1.), 1.6)},
       'rime': {'stone': (.34, .38, .45), 'dark': (.05, .06, .08), 'pale': (.6, .66, .74), 'crystal': ((.5, .7, .9), (.6, .85, 1.), .9)}}
USE = {'kiln': ('hall', 'guard', 'dress', 'ember'), 'choir': ('hall',), 'tide': ('wheel', 'tides', 'breach', 'guard'), 'rime': ('gallery', 'breach', 'guard', 'stair')}
# eye, target, field of view, light of the world, a lamp (place, watts, colour), where the 1.8 m figure stands
VIEWS = (('kiln', 'Kiln throat', (.9, 1.7, 2.7), (-.3, 2.3, 12.), 76, .25, ((0, 1.2, 7.), 900, (1., .45, .12)), (-1.6, 0, 8.6)),
         ('kiln', 'Kiln wheel hall', (2.6, 1.7, 15.), (-2.2, 3.9, 30.), 80, .5, ((3.6, 7., 25.8), 5000, (1., .8, .6)), (-2.5, 0, 18.5)),
         ('choir', 'Choir guardian hall', (11., -10.3, 31.), (-5., -7.6, 29.), 82, .22, ((0, -3., 30.), 6000, (.75, .88, 1.)), (4., -12, 26.)),
         ('choir', 'Choir shrine', (-1.3, -10.3, 45.5), (.5, -9.2, 49.), 88, .22, ((0, -7.2, 48.), 250, (.85, .93, 1.)), (2.2, -12, 49.4)),
         ('tide', 'Tide wheel hall, night', (1.4, TI.WF + 1.7, 51.6), (-.6, TI.WF + 2.6, 64.), 84, .03, None, (3.2, TI.WF, 59.)),
         ('tide', 'Tide shrine', (-3.4, TI.GF + 1.7, 142.4), (1.2, TI.GF + 2., 146.6), 80, .16, ((0, TI.GF + 4., 145.5), 160, (.7, .5, 1.)), (2.6, TI.GF, 147.2)),
         ('rime', 'Rime hall', (-2.2, 1.9, RI.GC[1] - 11.5), (0., 4.4, RI.GC[1] + 6.), 84, .3, ((0, 10., RI.GC[1]), 5000, (.8, .9, 1.)), (3.5, 0, RI.GC[1] - 3.)),
         ('rime', 'Rime bowls', (-1.4, RI.GY[0] + 1.75, 62.5), (.4, RI.GY[1] + 1.6, 79.), 80, .3, ((0, RI.GY[1] + 6., 76.), 1500, (.8, .9, 1.)), (2.4, RI.GY[0], 66.4)))


def pictures(kit, made, folder, tag, only):
    sc = bpy.context.scene; from mathutils import Vector
    try: sc.render.engine = 'BLENDER_EEVEE'
    except Exception: sc.render.engine = 'BLENDER_EEVEE_NEXT'
    sc.eevee.taa_render_samples = 16; sc.view_settings.view_transform = 'AgX'; sc.view_settings.look = 'AgX - Medium High Contrast'; W, H = 960, 540; sc.render.resolution_x = W; sc.render.resolution_y = H
    sc.render.image_settings.file_format = 'PNG'; shots = []
    for i, (pl, title, eye, tgt, fov, amb, lmp, man) in enumerate(VIEWS):
        if pl not in only or pl not in made: continue
        for o in list(sc.objects): bpy.data.objects.remove(o)
        cache = {}
        def mats(table, pre):
            def get(n):
                if n == 'light': return cache.setdefault('light', light_mat())
                v = table.get(n, (.3, .3, .33)); key = pre + n
                if key not in cache: cache[key] = PB.material(key, v[0], v[1], v[2], rough=.3, shade=False, cull=True) if isinstance(v[0], tuple) else PB.material(key, v, rough=.8, bump=.4, cull=True)
                return cache[key]
            return get
        for part in USE[pl]:
            p = os.path.join(kit, 'place_%s_%s.bytes' % (pl, part))
            if os.path.exists(p): V, T, C, sl, names = read(p); show(part, V, T, C, sl, names, mats(OLD[pl], 'old ')); print('   part', part, names, flush=True)
        V, T, N, C, S, names, _ = made[pl]; show('dress', V, T, C.reshape(-1, 4), S, names, mats(NEW[pl], 'new '))
        PB.person(man); wd = bpy.data.worlds.new('w'); wd.use_nodes = True; bg = wd.node_tree.nodes['Background']; bg.inputs[0].default_value = (.55, .6, .7, 1); bg.inputs[1].default_value = amb; sc.world = wd
        if lmp is not None:
            ld = bpy.data.lights.new('l', 'POINT'); ld.energy = lmp[1]; ld.color = lmp[2]; ld.shadow_soft_size = .6; lo = bpy.data.objects.new('l', ld); sc.collection.objects.link(lo); lo.location = Bf(lmp[0])
        cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.sensor_fit = 'VERTICAL'; cam.data.angle_y = math.radians(fov * 9 / 16 * 1.08); cam.data.clip_start = .1; cam.data.clip_end = 400
        cam.location = Bf(eye); cam.rotation_euler = (Vector(Bf(tgt)) - Vector(Bf(eye))).to_track_quat('-Z', 'Y').to_euler()
        path = os.path.join(folder, '_%s_%d.png' % (tag, i)); sc.render.filepath = path; bpy.ops.render.render(write_still=True); shots.append((i, path)); print('VIEW', title, flush=True)
    if not shots: return
    sheet = np.zeros((2 * H, 4 * W, 4), np.float32); sheet[..., 3] = 1
    for i, path in shots:
        im = bpy.data.images.load(path); px = np.array(im.pixels[:], np.float32).reshape(H, W, 4); r, cidx = (1 - i // 4), i % 4; sheet[r * H:(r + 1) * H, cidx * W:(cidx + 1) * W] = px; bpy.data.images.remove(im); os.remove(path)
    out = bpy.data.images.new('sheet', 4 * W, 2 * H); out.pixels.foreach_set(sheet.ravel()); sc.render.image_settings.file_format = 'JPEG'; sc.render.image_settings.quality = 88; sc.view_settings.view_transform = 'Standard'; sc.view_settings.look = 'None'
    p = os.path.join(folder, 'halls2_%s.jpg' % tag); out.save_render(p); print('SHEET', p, flush=True)


if __name__ == '__main__':
    a = sys.argv[sys.argv.index('--') + 1:]; kit, pv = a[0], a[1]; tag = next((x[5:] for x in a if x.startswith('+tag=')), 'r1'); only = next((x[6:].split(',') for x in a if x.startswith('+only=')), list(PLACES)); made = {}
    for name in only:
        fn, mod, seed = PLACES[name]; D = Dress(seed); fn(D); near_, far_ = D.res(False), D.res(True); made[name] = near_
        path = os.path.join(kit, 'place_%s_halls.bytes' % name); kitlib.write(path, [near_, far_])
        print('KIT', name, 'tris', len(near_[1]), 'far', len(far_[1]), 'kb', os.path.getsize(path) // 1024, 'slots', near_[5], [int((near_[4] == k).sum()) for k in range(len(near_[5]))], flush=True)
        check(name, D, mod)
    if pv != '-': os.makedirs(pv, exist_ok=True); pictures(kit, made, pv, tag, only)
    print('DONE', flush=True)
