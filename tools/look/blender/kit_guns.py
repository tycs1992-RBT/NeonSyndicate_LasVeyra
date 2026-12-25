"""The guns of the six makers, sculpted: every kind of gun as one body with its mouth and handle, four stocks and one ammo
organ for each maker. The measures are those of LootGunModels.Frame (Unity: x, y up, z forward), so hands, sights and shots
fit as before; the game stretches the mouth for long and wide barrels and hangs stock and ammo on.
Run: blender -b --factory-startup -P kit_guns.py -- <out folder or -> [+sheet <picture.png>] [+fast] <part> [<part> ...]
A part: gun_<maker>_<kind>, gun_<maker>_stock<0..3>, gun_<maker>_mag; a name that ends in * means all that begin so.
Axes here as in kitlib: x across, y forward, z up; the hand holds the origin."""
import sys, os, math, time, struct, fnmatch, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy, kitlib
from gunfield import PI, Field, Thing, arr, unit, spline, frame, turn

MAKERS = ('saltglass', 'brassjaw', 'veyra', 'cinderline', 'dunehold', 'oddwire')
#            length height width  rear  barrel radius
KINDS = dict(pistol=(.19, .035, .03, -.025, .03, .008), cannon=(.11, .045, .034, -.02, .17, .011), smg=(.24, .06, .04, -.05, .08, .01), rifle=(.32, .07, .045, -.06, .26, .011),
             shotgun=(.22, .065, .046, -.05, .42, .015), sniper=(.34, .062, .045, -.05, .52, .012), launcher=(.2, .065, .05, -.04, .28, .032), caster=(.3, .075, .05, -.06, .16, .012), pod=None)
SHAPE = dict(saltglass=(1.12, .85, .9), brassjaw=(.98, 1.3, 1.35), veyra=(1, 1, 1), cinderline=(.88, 1.05, 1), dunehold=(1, 1.15, 1.15), oddwire=(1.05, .95, 1))


class Fr:
    """the measures of one gun, exactly as LootGunModels.MakeFrame gives them for the plain parts"""
    def __init__(s, maker, kind):
        s.maker, s.kind = maker, kind; s.pod = kind == 'pod'; s.small = kind in ('pistol', 'cannon'); s.two = kind not in ('pistol', 'cannon', 'smg')
        if s.pod:
            t = .055 * (1.2 if maker == 'brassjaw' else 1); s.len, s.h, s.w, s.y0, s.cz, s.bl, s.br, s.bz = 1.06, 2 * t, 2 * t, -.48, .12, .08, .05, .12; s.y1 = s.y0 + s.len; s.fg = arr(0, .3, .05); s.s = 1.1
        else:
            l, h, w, y0, bl, br = KINDS[kind]; a, b, c = SHAPE[maker]; l, h, w = l * a, h * b, w * c; s.cz = .035 + h / 2; s.fg = arr(0, y0 + l + min(.12, bl * .35), .035 - .015)
            if kind == 'cannon': l += .05
            s.len, s.h, s.w, s.y0, s.y1, s.br = l, h, w, y0, y0 + l, br; s.bz = s.cz + (.03 if kind == 'launcher' else h * .15); s.bl = bl + (.02 if kind == 'caster' else 0)
            if kind in ('rifle', 'sniper', 'shotgun'): s.fg = arr(0, s.y1 + (.07 if kind == 'shotgun' else .06) + .02, s.bz - br - .03)
            if kind == 'launcher': s.fg = arr(0, s.y1 + .08, s.cz - .04)
            s.s = dict(pistol=.6, cannon=.68, smg=.8, sniper=1.1).get(kind, 1.)
        s.ye = s.y1 + s.bl; s.top = s.cz + s.h / 2; s.ammo = .035 if s.small else s.y0 + s.len * .55
    def y(s, t): return s.y0 + s.len * t


GRIP = [(0, .006, .052), (0, .012, .022), (0, .000, -.014), (0, -.018, -.044), (0, -.031, -.064)]


def handle(F, rx=.0132, ry=.0205, heel=1.25, k=.004, waves=0, amt=.1):
    """the handle for the right hand, bent like a horn; waves = rolls for the fingers"""
    P = spline(GRIP, 8); n = len(P); r = np.interp(np.linspace(0, 1, n), [0, .25, .55, .8, 1], [.95, 1.06, 1.05, 1., heel])
    if waves: r = r * (1 + amt * np.cos(np.linspace(0, 1, n) * 2 * PI * waves))
    F.tube(P, r * ry, n=1, flat=((1, 0, 0), rx / ry), k=k)


# ================================================================== Saltglass: a rifle grown of glazed bone

def saltglass(g, f):
    s = f.s; bone, cord = g.f('bone'), g.f('cord'); h, w = f.h, f.w; cz = f.cz + .03 * h
    yf = f.ye - max(.075 * s, .45 * f.bl if not f.two else 0) if not f.two else min(f.y1 + .14, f.ye - .085 * s)
    if f.pod: yf = f.y1 - .02
    ya = f.y0 - .006; L = yf - ya; at = lambda t: ya + L * t; RX, RZ = .60 * w, .64 * h
    env = lambda t: np.interp(t, [0, .10, .26, .48, .74, 1], [.50, .84, 1.10, 1.0, .86, .80]); up = lambda t: cz + (f.bz - cz) * np.clip(np.asarray(t, float), 0, 1) ** 1.5
    cord.loft([at(t) for t in (-.01, .2, .5, .8, 1.0)], [RX * .80 * env(t) for t in (0, .2, .5, .8, 1)], [RZ * .80 * env(t) for t in (0, .2, .5, .8, 1)], cz=up((0, .2, .5, .8, 1)))
    # glazed plates, two or three long, an upper and a lower row; the front edge of each ends in points
    n = 2 if f.small else 3 if not (f.pod or f.kind == 'sniper') else 4; cuts = np.linspace(0, 1, n + 1); lip = .010 * s
    point = lambda th: lip * (np.exp(-((np.abs(th) - .30) / .22) ** 2) + .9 * np.exp(-((np.abs(np.abs(th) - PI / 2)) / .25) ** 2) + .8 * np.exp(-((np.abs(th) - PI + .30) / .22) ** 2)) - lip * .35
    for i in range(n):
        a, b = cuts[i] - (.02 if i else 0), cuts[i + 1] + (.045 if i < n - 1 else 0); t = np.linspace(a, b, 5); grow = np.array([.90, .985, 1.0, 1.03, 1.13])
        for row in (1, -1):
            T = Field(g.lo, g.hi, g.h); T.loft([at(q) for q in t], RX * env(t) * grow, RZ * env(t) * grow, cz=up(t), cap1=point, cap0=(lambda th: point(th) * .4) if i else None, wall=.0042 * max(.75, s))
            zc = cz - .06 * h; e = .0019 * max(.8, s)
            T.put(lambda X, Y, Z, row=row, zc=zc, e=e: (np.broadcast_to(row * ((zc + .0035 * s * np.sin(Y * 46 / s)) - Z) + e, np.broadcast_shapes(X.shape, Y.shape, Z.shape))), g.lo, g.hi, op='&')
            bone.merge((slice(None),) * 3, T.D, k=.0)
    bone.empty = False
    # cords of bone wound over the plates, with knuckles
    m = 2 if f.small else 3 if f.kind in ('smg', 'launcher') else 4 if not f.pod else 7
    for i in range(m):
        t = .16 + .74 * i / max(1, m - 1); e = float(env(t)); y = at(t); z0 = float(up(t)); lean = (.020 + .006 * (i % 2)) * s; r = .0046 * max(.72, s); rx, rz = RX * e + r * .55, RZ * e + r * .55; A = np.radians([97, 62, 24, -18, -58, -93])
        path = [(math.cos(a) * rx * (1.03 if j in (2, 3) else 1), y + lean * math.sin(a) * (1 if i % 3 else -1), z0 + math.sin(a) * rz) for j, a in enumerate(A)]; path[0] = (0, path[0][1], path[0][2]); path[-1] = (0, path[-1][1], path[-1][2])
        cord.tube(path, np.array([1.1, .9, 1., .85, .9, 1.]) * r, n=5, k=.003 * s, mir=True); P = spline(path, 5)
        for q, big in ((3, 1.5), (12, 1.75), (20, 1.45)): cord.ball(P[q], r * big, k=.004 * s, mir=True)
    # the fin on the back, and a smaller one on each flank that shows from behind
    def fin(o, ax, side, size, rays=5, lead=.0065):
        """o: where the front of its foot stands; ax: direction of its height; side: its thickness"""
        foot = size * 1.12; tall = size * .86; o = np.asarray(o, float); B = [o + arr(0, -foot * q, 0) for q in np.linspace(0, .92, rays)]; tip = o + arr(0, -foot * 1.42, 0) + ax * tall; low = o + arr(0, -foot * 1.00, 0) + ax * tall * .08
        E = [tip + (low - tip) * q + arr(0, foot * .16 * math.sin(PI * q), 0) for q in np.linspace(0, 1, rays)]; C = []
        for i in range(rays): mid = (B[i] + E[i]) / 2 + ax * tall * (.10 - .05 * i) + arr(0, foot * (.05 - .015 * i), 0); C.append([(1 - v) ** 2 * B[i] + 2 * v * (1 - v) * mid + v * v * E[i] for v in np.linspace(0, 1, 7)])
        for i in range(rays): cord.tube([C[i][j] for j in (0, 2, 4, 6)], np.array([1.0, .74, .48, .20]) * (lead if i == 0 else lead * .52) * s, n=4, k=.003 * s)
        nu = 4 if g.lod == 0 else 2; V, Q = [], []
        for i in range(rays - 1):
            for a in range(nu + 1):
                u = a / nu; sag = 1 - .20 * math.sin(PI * u)
                for v in range(7): p = v / 6 * sag * 6; j = min(5, int(p)); q = p - j; V.append((C[i][j] * (1 - q) + C[i][j + 1] * q) * (1 - u) + (C[i + 1][j] * (1 - q) + C[i + 1][j + 1] * q) * u + side * .0012 * math.sin(PI * u) * 2)
            b = i * (nu + 1) * 7; Q += [(b + a * 7 + v, b + a * 7 + v + 1, b + (a + 1) * 7 + v + 1, b + (a + 1) * 7 + v) for a in range(nu) for v in range(6)]
        g.sheet(V, Q, 'skin', .0022 * max(.8, s), rnd=.5)
    big = (.145 if not f.small else .125) * s; fin((0, at(.60), float(up(.6)) + RZ * float(env(.6)) - .003), unit((0, 0, 1)), arr(1, 0, 0), big)
    for sx in (1, -1): d = unit((sx * .92, 0, .40)); fin((sx * RX * .80, at(.40), cz + RZ * .30), d, np.cross(d, (0, 1, 0)), big * .56, rays=4, lead=.0046)
    # two long prongs with a spark between them; three short stubs in the mouth
    z = f.bz; sp = .030 * s if not f.pod else .045
    for sg in (1, -1): cord.tube([(0, yf - .05 * s, z + sg * sp * .62), (0, yf + .008 * s, z + sg * sp * .92), (0, (yf + f.ye) / 2, z + sg * sp * .90), (0, f.ye, z + sg * sp * .52)], np.array([.0085, .0090, .0062, .0014]) * s, n=8, flat=((1, 0, 0), .8), k=.004 * s); cord.ball((0, yf + .004 * s, z + sg * sp * .92), .0115 * s, k=.004)
    for a in (90, 210, 330): p = arr(math.cos(math.radians(a)), 0, math.sin(math.radians(a))) * .0085 * s; cord.tube([(p[0], yf - .02, z + p[2]), (p[0], yf + .014 * s, z + p[2])], [.0048 * s, .0036 * s], n=2, k=.002)
    ys = f.ye - .030 * s; Z = np.linspace(sp * .56, -sp * .56, 8); rn = g.rng
    for q in range(2): g.wire([(rn.normal(0, .0016 * s) * (0 < i < 7), ys + (q * .010 + (rn.normal(0, .0042) if 0 < i < 7 else 0)) * s, z + v) for i, v in enumerate(Z)], np.array([.5, 1, 1, 1, 1, 1, 1, .5]) * .0011 * max(.8, s), 'heart', 4, 1, rnd=.9)
    # a hip of glaze over the handle, handle with a bone on each flank, trigger claws, a spur behind
    if not f.pod: bone.ball((RX * .62, .012, cz - RZ * .52), (.0075 * s + .001, .052 * s + .01, .017 * s + .003), turn((1, 0, 0), 10) @ turn((0, 1, 0), 24), k=.004, mir=True)
    handle(cord, waves=2.6, amt=.035); cord.tube([(.0105, .010, .040), (.0128, .010, .006), (.0112, -.008, -.026), (.0095, -.026, -.058)], [.0062, .0050, .0052, .0085], n=5, k=.004, mir=True)
    cord.tube([(0, -.030, -.060), (0, -.020, -.074), (0, -.004, -.079)], [.0125, .008, .0015], n=5, k=.005)
    cord.tube([(0, .052, .040), (0, .062, .018), (0, .054, .000), (0, .040, -.006)], [.0058, .0042, .003, .001], n=5, k=.004); cord.tube([(0, .032, .036), (0, .036, .020), (0, .028, .008)], [.0045, .0032, .001], n=5, k=.003)
    cord.tube([(0, .004, .046), (0, .020, .052), (0, .05, .05)], [.017, .0145, .010], n=5, k=.008)
    if not f.pod: cord.tube([(0, ya + .03, cz - .1 * h), (0, ya - .004, cz - .10 * h), (0, ya - .030 * s, cz - .34 * h)], [.34 * h, .22 * h, .0025], n=6, flat=((1, 0, 0), .8), k=.006)
    g.rough['bone'] = lambda P: kitlib.fbm(P, 60, 2, 3) * .0005; g.rough['cord'] = lambda P: kitlib.fbm(P, 90, 2, 5) * .0006


def saltglass_stock(g, v):
    """bone struts between the body, the heel of the handle and a butt like a hip bone; 1 with a keel, 2 only two struts, 3 with a pad"""
    c = g.f('cord'); y0, yb, z = -.06, -.268, .065; r = .0072 * (1.12 if v == 1 else 1)
    c.tube([(0, y0 + .03, z + .012), (0, -.12, z + .020), (0, -.20, z + .026), (0, yb, z + .030)], [.0125, .0088, .0085, .0105], n=8, flat=((1, 0, 0), .85), k=.006)
    c.tube([(0, -.031, -.060), (0, -.085, -.034), (0, -.160, -.022), (0, -.225, -.036), (0, yb, -.046)] if v != 2 else [(0, y0 + .03, z - .016), (0, -.12, z - .040), (0, -.20, z - .064), (0, yb, z - .080)], [.0105, .0070, .0066, .0076, .0098] if v != 2 else [.0110, .0080, .0078, .0095], n=8, k=.006)
    if v != 2:
        c.tube([(0, y0 - .01, z + .010), (0, -.115, z - .030), (0, -.175, -.012), (0, -.235, -.034)], [.0085, .0068, .0062, .0075], n=8, k=.007)
        c.tube([(0, -.150, z + .020), (0, -.182, z - .022), (0, -.172, -.016)], [.0070, .0044, .0060], n=6, k=.007); c.tube([(0, -.205, z + .024), (0, -.218, z - .020), (0, -.214, -.030)], [.0065, .0040, .0058], n=6, k=.007)
    else: c.tube([(0, -.165, z + .024), (0, -.180, z - .020), (0, -.170, z - .052)], [.0066, .0046, .0064], n=6, k=.007)
    top, low = z + .040, (-.058 if v != 2 else z - .092); c.tube([(0, yb + .004, top + .006), (0, yb - .006, top - .010), (0, yb + .003, (top + low) / 2), (0, yb - .004, low + .012), (0, yb + .010, low - .006)], [.0070, .0125, .0088, .0130, .0072], n=8, flat=((1, 0, 0), 1.25), k=.006)
    for p in ((top - .008), (low + .012)): c.ball((0, yb - .004, p), (.0155, .0115, .0130), k=.006)
    if v == 1: c.tube([(0, -.12, -.026), (0, -.165, -.060), (0, -.215, -.078)], [.0085, .0060, .0012], n=6, flat=((1, 0, 0), .5), k=.006)
    if v == 3: b = g.f('bone'); b.loft([yb - .020, yb - .012, yb - .003], [.013, .0165, .015], [.052, .056, .053], cz=(top + low) / 2, p=2.6)
    g.rough['cord'] = lambda P: kitlib.fbm(P, 90, 2, 5) * .0007


def saltglass_mag(g):
    """a seed pod held by veins; origin: the underside of the body"""
    p, c = g.f('pod'), g.f('cord'); R = turn((1, 0, 0), -14); o = arr(0, .004, -.022); p.ball(o, (.0205, .0400, .0235), R); p.ball(o + arr(0, -.036, .004), (.007, .012, .0075), R, k=.008)
    for i in range(7):
        a = 2 * PI * i / 7 + .2; P = []
        for q in np.linspace(.06, .93, 9): w = a + .9 * (q - .5) * (1 if i % 2 else -.6); y = math.cos(PI * q); r = math.sin(PI * q) ** .8; P.append(o + R @ arr(math.cos(w) * r * .0212, y * .0405, math.sin(w) * r * .0243))
        c.tube(P, np.linspace(.0036, .0010, 9), n=3, k=.0015)
        q = 4; b = P[q]; d = P[q + 2] - P[q]; e = b + d * .7 + np.cross(d, unit(b - o)) * (.6 if i % 2 else -.6); e = o + (e - o) * 1.0; c.tube([b, (b + e) / 2 + unit(b - o) * .0012, e], [.0020, .0015, .0007], n=3, k=.001)
    c.tube([o + R @ arr(0, .036, .004), o + arr(0, .046, .016), arr(0, .050, .010)], [.0085, .0068, .0085], n=5, k=.004); c.tube([o + R @ arr(0, -.026, .016), arr(0, -.032, .008)], [.0060, .0070], n=3, k=.004)
    g.rough['pod'] = lambda P: kitlib.fbm(P, 70, 2, 9) * .0009


# ================================================================== Brassjaw: a brass beetle with a jaw round an ember

def plates(F, path, r0, r1, n, lip=.13, wide=1., wall=0., k=0., point=.0, top=(0, 0, 1), over=1.35, mir=False):
    """overlapping rings along a curved line, each opens towards the end of the line; point: how far the lip reaches on its back"""
    P = spline(path, 12); d = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))]); L = d[-1]; at = lambda q: np.array([np.interp(q, d, P[:, i]) for i in range(3)])
    for i in range(n):
        a, b = L * i / n, min(L * 1.0, L * (i + over) / n); p, q = at(a), at(b); m = np.linalg.norm(q - p); R = frame(q - p, top); ra, rb = np.interp([i / n, min(1, (i + 1) / n)], [0, 1], [r0, r1]); cap = (lambda th, v=point * ra: v * np.exp(-((th - PI / 2) / .42) ** 2) + v * .35 * np.exp(-((np.abs(np.abs(th) - .25)) / .25) ** 2)) if point else None
        F.loft([0, m * .35, m], np.array([.90, 1., 1. + lip]) * np.array([ra, (ra + rb) / 2, rb]) * wide, np.array([.90, 1., 1. + lip]) * np.array([ra, (ra + rb) / 2, rb]), at=(p, R), cap1=cap, wall=wall, k=k, mir=mir)


def leg(F, path, r, claw=.012, k=.002, mir=True, spines=0):
    """a jointed insect leg: thick bones, thin joints, a hooked foot"""
    path = np.asarray(path, float)
    for i in range(len(path) - 1):
        a, b = path[i], path[i + 1]; q = r * (1 - .20 * i); F.tube([a, a + (b - a) * .22, a + (b - a) * .7, b], [q * .72, q * 1.10, q * .84, q * .62], n=4, k=k, mir=mir); F.ball(b, q * .92, k=k, mir=mir)
        for j in range(spines): c = a + (b - a) * (.3 + .5 * j / max(1, spines - 1)); d = unit(np.cross(b - a, (1, 0, 0))); F.tube([c, c - d * q * 2.1 + (b - a) * .10], [q * .42, .0005], n=1, mir=mir)
    d = unit(path[-1] - path[-2]); e = path[-1]
    for a in (-.55, .55): F.tube([e, e + (d + arr(0, 0, a)) * claw * .6, e + (d * 1.25 + arr(0, 0, a * .4 - .35)) * claw], [r * .42, r * .30, .0005], n=4, k=.001, mir=mir)


def brassjaw(g, f):
    s = f.s; B, D, M = g.f('brass'), g.f('flesh'), g.f('amber'); h, w, cz = f.h, f.w, f.cz; yh = f.ye - .130 * s; yb = min(f.y1, yh - .012 * s); at = lambda t: f.y0 + (yb - f.y0) * t; L = yb - f.y0; u = L / .3136 if not f.pod else 2.6
    D.loft([f.y0 - .006, at(.15), at(.5), at(.8), yb + .012], np.array([.26, .43, .47, .43, .34]) * w, np.array([.24, .42, .46, .42, .34]) * h, cz=[cz + .02 * h, cz, cz - .03 * h, cz, f.bz], mod=lambda th, y: 1 + .035 * np.sin(y * 2 * PI / (.017 * max(.6, s))) * np.cos(th) ** 2)
    # wing cases: two hollow shells, hinged at the breast and lifted behind
    T = Field(g.lo, g.hi, g.h); a = arr(.16 * w, at(.80), cz + .30 * h); b = arr(.40 * w, at(.0) - .035 * s, cz + .74 * h); R = frame(b - a, unit((.42, 0, 1))); W = np.linalg.norm(b - a); q = np.array([0, .10, .30, .55, .78, .93, 1.]) * W
    ridge = lambda th, y: 1 + .018 * np.exp(-((th - PI / 2) / .10) ** 2) - .016 * np.exp(-((th - 1.05) / .06) ** 2) - .016 * np.exp(-((th - 2.1) / .06) ** 2) - .012 * np.exp(-((th - .55) / .05) ** 2)
    T.loft(q, np.array([.40, .74, .98, 1., .82, .46, .05]) * .47 * w, np.array([.40, .74, .98, 1., .82, .46, .05]) * .40 * h, at=(a, R), mod=ridge, wall=.0048 * max(.7, s), mir=True)
    for sx in (1, -1):
        S = np.diag([sx, 1, 1.]); o = S @ (a + (b - a) * .5 - R[:, 2] * (.40 * h + .10 * h)); T.slab(o, (w * .8, W * .62, .40 * h), S @ R, r=.002, op='-')
    B.merge((slice(None),) * 3, T.D); B.empty = False
    # the breast plate with its rim and rivets, a brow strap under it
    T = Field(g.lo, g.hi, g.h); t0, t1 = at(.70), yb + .012 * s; rim = lambda th: -.010 * s * np.cos(3 * th + PI / 2) * 1.; T.loft([t0, t0 + .2 * (t1 - t0), t0 + .65 * (t1 - t0), t1], np.array([.625, .67, .65, .51]) * w, np.array([.605, .665, .63, .49]) * h, cz=[cz + .05 * h, cz + .06 * h, cz + .05 * h, f.bz], cap0=lambda th: .008 * s * np.cos(2 * th), cap1=lambda th: .006 * s * np.cos(4 * th), wall=.0060 * max(.7, s))
    for y, r0, r1, c in ((t0 + .004 * s, .635 * w, .62 * h, cz + .05 * h), (t1 - .003 * s, .535 * w, .515 * h, f.bz)): T.tube([(math.cos(a) * r0, y + (.008 * s * math.cos(2 * a) if y < (t0 + t1) / 2 else .006 * s * math.cos(4 * a)), c + math.sin(a) * r1) for a in np.linspace(-.5, PI + .5, 15)], .0036 * max(.7, s), n=2, k=.0025)
    T.slab((0, (t0 + t1) / 2, cz - .66 * h), (w, (t1 - t0) * .9, .40 * h), op='-', k=.004); B.merge((slice(None),) * 3, T.D)
    for y in (t0 + .012 * s, t1 - .012 * s):
        for q in (18, 58, 90): c = math.radians(q); B.ball((math.cos(c) * .655 * w * (1 if y < (t0 + t1) / 2 else .88), y, cz + .055 * h + math.sin(c) * .645 * h * (1 if y < (t0 + t1) / 2 else .88)), .0036 * max(.75, s), k=.0008, mir=q != 90)
    B.tube([(.44 * w, at(.30), cz - .06 * h), (.475 * w, at(.42), cz - .10 * h), (.475 * w, at(.58), cz - .19 * h), (.46 * w, at(.74), cz - .26 * h)], np.array([.0105, .0095, .0125, .0190]) * s, n=6, flat=((1, 0, 0), .34), k=.002, mir=True)
    for t, r, zz in ((.31, .0064, -.065), (.60, .0086, -.20)): B.ball((.505 * w, at(t), cz + zz * h), (.0052 * s, r * s, r * s), k=.0008, mir=True); B.ring((.495 * w, at(t), cz + zz * h), (r + .0036) * s, .0018 * s, turn((0, 0, 1), 90), k=.0008, mir=True)
    # neck rings up to the head
    nk = max(1, int(round((yh - yb) / (.0205 * max(.75, s))))); plates(B, [(0, yb - .004, f.bz), (0, (yb + yh) / 2, f.bz), (0, yh + .012 * s, f.bz)], .43 * h, (.345 if nk > 4 else .38) * h, nk + 1, lip=.12, wide=.90, over=.86, wall=0)
    D.tube([(0, yb - .02, f.bz), (0, yh + .02 * s, f.bz)], [.355 * h, .295 * h], n=2, flat=((1, 0, 0), .9))
    # head: a brow plate, amber eyes, the jaw
    z = f.bz; B.loft([yh - .004 * s, yh + .012 * s, yh + .032 * s, yh + .050 * s], np.array([.0270, .0315, .0290, .0170]) * s, np.array([.0255, .0305, .0275, .0150]) * s, cz=z, cap1=lambda th: .012 * s * np.exp(-((th - PI / 2) / .5) ** 2) - .004 * s, mod=lambda th, y: 1 + .05 * np.cos(4 * th))
    M.ball((.0265 * s, yh + .024 * s, z + .010 * s), .0082 * s, mir=True); B.ring((.0262 * s, yh + .024 * s, z + .010 * s), .0084 * s, .0022 * s, turn((0, 0, 1), 90) , k=.001, mir=True)
    for sg in (1, -1):
        X = turn((0, 1, 0), 32); v = X @ arr(0, 0, sg); P = [arr(0, yh + .026 * s, z) + v * .015 * s, arr(0, yh + .050 * s, z) + v * .037 * s, arr(0, yh + .083 * s, z) + v * .047 * s, arr(0, yh + .113 * s, z) + v * .036 * s, arr(0, f.ye + .001, z) + v * .010 * s]
        side = np.cross(v, (0, 1, 0)); B.tube(P, np.array([.0100, .0105, .0088, .0062, .0010]) * s, n=8, flat=(side, .72), k=.003 * s); B.ball(P[1], .0125 * s, k=.002 * s); C = spline(P, 8)
        for j in (13, 17, 21, 25): B.tube([C[j], C[j] - v * (.0165 - .0016 * (j - 13) / 4) * s + arr(0, .005 * s, 0)], [.0050 * s, .0007], n=1, k=.001)
        for a in (-1, 1): D.tube([arr(0, yh + .042 * s, z) + v * .010 * s + side * a * .008 * s, arr(0, yh + .058 * s, z) + v * .017 * s + side * a * .013 * s, arr(0, yh + .076 * s, z) + v * .012 * s + side * a * .008 * s], np.array([.0042, .0034, .0012]) * s, n=5, k=.002 * s)
    e = g.f('ember'); e.ball((0, yh + .064 * s, z), (.0165 * s, .0235 * s, .0165 * s)); e.ball((0, yh + .084 * s, z), (.0095 * s, .0125 * s, .0095 * s), k=.006 * s)
    # one folded pair of legs, a stub of tail, the handle with straps
    if not f.pod: leg(B, [(.44 * w, at(.84), cz - .30 * h), (.72 * w, at(.90), cz - .66 * h), (.60 * w, at(.74), cz - 1.02 * h), (.50 * w, at(.60), cz - 1.06 * h)] if not f.small else [(.44 * w, at(.80), cz - .30 * h), (.70 * w, at(.92), cz - .75 * h), (.55 * w, at(.74), cz - 1.05 * h)], .0072 * s, claw=.016 * s)
    plates(B, [(0, at(.16), cz + .02 * h), (0, f.y0 - .004, cz + .05 * h), (0, f.y0 - .030 * s, cz + .02 * h)], .44 * h, .27 * h, 3, lip=.12, wide=.62, point=.35)
    handle(D, rx=.0140, ry=.0205, heel=1.1, waves=4, amt=.045); H = spline(GRIP, 8)
    for i in (9, 15, 21, 27): d = H[min(i + 1, len(H) - 1)] - H[i - 1]; B.tube([H[i] + frame(d, (0, 1, 0)) @ arr(math.cos(a) * .0152, 0, math.sin(a) * .0222) for a in np.linspace(.15 * PI, .85 * PI, 7) + PI], [.0008, .0026, .0030, .0032, .0030, .0026, .0008], n=3)
    B.tube([(0, -.026, -.056), (0, -.030, -.070), (0, -.010, -.076)], [.0195, .0165, .0010], n=6, flat=((1, 0, 0), .8), k=.004)
    B.tube([(0, .034, .036), (0, .058, .018), (0, .058, .000), (0, .036, -.008), (0, .012, -.004)], [.0044, .0040, .0034, .0032, .0040], n=6, k=.003); B.tube([(0, .030, .034), (0, .035, .020), (0, .028, .008)], [.0042, .0032, .0012], n=5, k=.002)
    D.tube([(0, .004, .046), (0, .020, .052), (0, .05, .05)], [.0175, .0150, .0110], n=5, k=.008)
    g.rough['brass'] = lambda P: kitlib.fbm(P, 55, 2, 4) * .0008; g.rough['flesh'] = lambda P: kitlib.fbm(P, 80, 2, 6) * .0012


def brassjaw_stock(g, v):
    """the tail: plates that overlap down to a sting. 1 with a keel of spines, 2 slim, 3 with a broad shoulder plate"""
    B, D = g.f('brass'), g.f('flesh'); z = .0805; P = [(0, -.040, z), (0, -.100, z + .014), (0, -.165, z + .006), (0, -.225, z - .026), (0, -.258, z - .072), (0, -.250, z - .112)]; k = .80 if v == 2 else 1.
    D.tube(P, np.array([.031, .028, .024, .020, .015, .010]) * k, n=8, flat=((1, 0, 0), .74)); plates(B, P, .0355 * k, .0135 * k, 9, lip=.15, wide=.76, point=.32)
    B.tube([(0, -.252, z - .106), (0, -.244, z - .132), (0, -.222, z - .146), (0, -.196, z - .140)], np.array([.0125, .0105, .0060, .0006]) * k, n=8, flat=((1, 0, 0), .8), k=.003)
    if v == 1:
        Q = spline(P, 8)
        for i in (6, 12, 18, 24, 30): d = unit(Q[i + 1] - Q[i - 1]); n = np.cross((1, 0, 0), d); n = n if n[2] > 0 or n[1] < 0 else -n; b = Q[i] + n * .030 * (1 - i / 60); B.tube([b, b + n * .012 + d * .010, b + n * .018 + d * .024], [.0060, .0040, .0005], n=4, k=.002)
    if v == 3: B.loft([-.286, -.276, -.262], [.0150, .0185, .0160], [.050, .054, .046], cz=z - .040, p=2.5, k=.004)
    g.rough['brass'] = lambda P: kitlib.fbm(P, 55, 2, 4) * .0008


def cells(n, seed):
    i = np.arange(n) + .5; a = np.arccos(1 - 2 * i / n); b = PI * (1 + 5 ** .5) * i; C = np.stack([np.sin(a) * np.cos(b), np.cos(a), np.sin(a) * np.sin(b)], 1) + np.random.default_rng(seed).normal(0, .10, (n, 3)); return C / np.linalg.norm(C, axis=1, keepdims=True)


def brassjaw_mag(g):
    """the amber sac: swollen cells in a web of sinew"""
    A, D = g.f('amber'), g.f('flesh'); r = arr(.0290, .0520, .0310); R = turn((1, 0, 0), 24); o = arr(0, -.012, -.034); C = cells(22, 5)
    def look(X, Y, Z):
        q = Field._own(X, Y, Z, o, R); q = [np.asarray(np.broadcast_to(q[i] / r[i], np.broadcast_shapes(*[v.shape for v in q])), np.float32) for i in range(3)]; l = np.sqrt(q[0] ** 2 + q[1] ** 2 + q[2] ** 2) + 1e-6; best = np.full(l.shape, 9., np.float32); two = best.copy()
        for c in C: d = 1 - (q[0] * c[0] + q[1] * c[1] + q[2] * c[2]) / l; two = np.where(d < best, best, np.minimum(two, d)); best = np.minimum(best, d)
        return l, np.sqrt(np.maximum(two, 0) * 2) - np.sqrt(np.maximum(best, 0) * 2)
    e = np.abs(R) @ (r * 1.15); m = r.min()
    A.put(lambda X, Y, Z: (lambda le: (le[0] - (.90 + .085 * np.clip(le[1] / .42, 0, 1) ** .6)) * m)(look(X, Y, Z)), o - e, o + e)
    D.put(lambda X, Y, Z: (lambda le: np.maximum((le[0] - 1.02 + .20 * np.clip(le[1] / .16, 0, 1.6) ** 2) * m, (.70 - le[0]) * m))(look(X, Y, Z)), o - e, o + e)
    for a, b in (((.010, .010, .012), (.014, .012, -.012)), ((-.010, .016, .012), (-.014, .018, -.010)), ((0, .034, .012), (.002, .040, -.012)), ((.008, -.016, .012), (.016, -.020, -.006)), ((-.008, -.020, .012), (-.015, -.026, -.004))): D.tube([a, (arr(*a) + arr(*b)) / 2 + arr(0, .004, 0), b, o + (arr(*b) - o) * 1.02], [.0080, .0046, .0038, .0024], n=5, k=.005)
    D.tube([o + R @ arr(0, -.050, 0), o + R @ arr(0, -.062, .002)], [.0060, .0012], n=4, k=.004); g.rough['amber'] = lambda P: kitlib.fbm(P, 60, 2, 3) * .0006


# ================================================================== Cinderline: a black shell with fire between its plates

def cinderline(g, f):
    s = f.s; S, H, X = g.f('shell'), g.f('horn'), g.f('hot'); h, w, cz = f.h, f.w, f.cz + .04 * f.h; q = max(.75, s)
    yf = min(f.y1 + (.105 if f.two else .030 * s), f.ye - .105 * s) if not f.pod else f.y1 - .10; ye = min(f.y1, yf - .012 * s); L = ye - f.y0; at = lambda t: f.y0 + L * t
    rx = lambda t: np.interp(t, [0, .2, .42, .7, 1.], [.40, .62, .72, .66, .54]) * w * 1.08; rz = lambda t: np.interp(t, [0, .2, .42, .7, 1.], [.40, .66, .80, .74, .58]) * h; mid = lambda t: cz + (f.bz - cz) * np.clip(np.asarray(t, float), 0, 1)
    tt = np.linspace(-.02, 1.02, 7); X.loft([at(t) for t in tt], rx(tt) * .83, rz(tt) * .85, cz=mid(tt))
    # plates in two rows, laid like roof tiles from the mouth back; every free edge ends in thorns
    n = max(3, int(round(L / (.046 * q)))) if not f.pod else 13
    for row in (1, -1):
        for i in range(n):
            a, b = i / n, min(1.03, (i + 1.42) / n); m = (a + b) / 2; big = 1 + .05 * (i % 2); T = Field(g.lo, g.hi, g.h)
            thorn = lambda th, big=big: -(.0165 * s * big * np.exp(-((th - row * PI / 2) / .24) ** 2) + .0070 * s * np.exp(-((np.abs(th - row * PI / 2) - .95) / .16) ** 2) + .0018 * s * np.cos(9 * th))
            T.loft([at(a), at(a) + .004 * s, at(m), at(b)], np.array([1.115 * rx(a), 1.09 * rx(a), 1.0 * rx(m), .90 * rx(min(1, b))]), np.array([1.115 * rz(a), 1.09 * rz(a), 1.0 * rz(m), .90 * rz(min(1, b))]), cz=[mid(a), mid(a), mid(m), mid(b)], cap0=thorn, wall=.0052 * q, mod=lambda th, y: 1 + .012 * np.cos(5 * th) + .035 * np.exp(-((np.abs(th) - PI / 2) / .16) ** 2))
            gap = .0030 * q; T.put(lambda X_, Y, Z: np.broadcast_to(row * ((mid(.5) - .13 * h + .0042 * s * np.sin(Y * 78 / s + 1)) - Z) + gap, np.broadcast_shapes(X_.shape, Y.shape, Z.shape)), g.lo, g.hi, op='&'); S.merge((slice(None),) * 3, T.D)
    S.empty = False
    # the window: a red oval in a swollen rim on each flank
    if not f.pod:
        o = arr(float(rx(.36)) * .90, at(.37), float(mid(.3)) + .20 * h); R = turn((1, 0, 0), 14) @ turn((0, 1, 0), 24); S.ball(o, (.0120 * s, .036 * s, .0200 * s), R, k=.004, mir=True); S.ball(o + R @ arr(.0100, 0, 0) * s, (.0110 * s, .0275 * s, .0130 * s), R, op='-', k=.002, mir=True); g.f('heart').ball(o + R @ arr(.0010, 0, 0) * s, (.0105 * s, .0265 * s, .0122 * s), R, mir=True)
    # ridged gills low on the flanks, a collar with slots, three prongs with burning tips
    o = arr(float(rx(.2)) * .72, at(.10), float(mid(.1)) - .30 * h); H.loft([-.020 * s, -.010 * s, .016 * s, .042 * s], np.array([.0085, .0120, .0120, .0050]) * s, np.array([.0085, .0120, .0120, .0050]) * s, at=(o, turn((1, 0, 0), -10) @ turn((0, 0, 1), 6)), mod=lambda th, y: 1 + .10 * np.cos(y * 2 * PI / (.0085 * s)), wall=.0030 * s, mir=True)
    z = f.bz; r = .031 * s if not f.pod else .062; S.loft([ye - .012 * s, ye + .004 * s, (ye + yf) / 2, yf - .006 * s, yf], np.array([.92, 1.06, .88, 1.0, 1.08]) * r * .88, np.array([.92, 1.06, .90, 1.0, 1.10]) * r, cz=z, p=2.7, cap1=lambda th: .0048 * s * np.cos(3 * (th - PI / 2)), mod=lambda th, y: 1 - .055 * np.exp(-((np.abs(np.sin(2 * th))) / .30) ** 2) * (np.abs(y - (ye + yf) / 2) < (yf - ye) * .33))
    for y in np.linspace(ye + .016 * s, yf - .016 * s, 3 if not f.small else 1) if not f.pod else (): S.slab((r * .88, y, z + .004 * s), (.0055 * s, .0030 * s, .0105 * s), turn((0, 0, 1), 0), r=.002 * s, op='-', mir=True); X.slab((r * .72, y, z + .004 * s), (.0045 * s, .0028 * s, .0100 * s), r=.001, mir=True)
    for a, far in ((90, 1.), (212, .93), (328, .93)):
        d = arr(math.cos(math.radians(a)), 0, math.sin(math.radians(a))) * .0185 * s * (1 if not f.pod else 1.9); l = f.ye - yf; P = [arr(0, yf - .012 * s, z) + d * .95, arr(0, yf + l * .30 * far, z) + d * 1.05, arr(0, yf + l * .62 * far, z) + d * .98, arr(0, yf + l * far, z) + d * .62]; Q = spline(P, 8); S.tube(Q[:18], np.interp(np.arange(18), [0, 7, 8, 9, 15, 16, 17], [.0072, .0052, .0068, .0050, .0044, .0060, .0040]) * s, n=1, k=.001); X.tube(Q[16:], np.linspace(.0042, .0004, len(Q) - 16) * s, n=1)
    # one thin folded pair of legs, handle with a claw, trigger claws, stub of the tail, hairs
    if not f.pod: leg(S, [(.42 * w, at(.80), cz - .42 * h), (.66 * w, at(.62), cz - .88 * h), (.52 * w, at(.90), cz - .98 * h), (.42 * w, at(.74), cz - 1.42 * h)] if f.two else [(.42 * w, at(.84), cz - .42 * h), (.62 * w, at(.70), cz - .84 * h), (.46 * w, at(.92), cz - 1.02 * h)], .0062 * s, claw=.018 * s, spines=3)
    handle(S, rx=.0138, ry=.0205, heel=1.1, waves=5, amt=.055); S.tube([(0, -.030, -.058), (0, -.038, -.070), (0, -.024, -.082), (0, -.004, -.080)], [.0170, .0135, .0085, .0008], n=6, flat=((1, 0, 0), .75), k=.004)
    S.tube([(0, .030, .038), (0, .054, .026), (0, .058, .008), (0, .046, -.006)], [.0062, .0050, .0036, .0006], n=6, k=.004); S.tube([(0, .028, .036), (0, .034, .020), (0, .026, .007)], [.0046, .0034, .0010], n=5, k=.003); S.tube([(0, .002, .046), (0, .020, .052), (0, .048, .050)], [.0180, .0155, .0110], n=5, k=.008)
    if not f.pod: S.tube([(0, at(.10), cz), (0, f.y0 - .010 * s, cz - .02 * h), (0, f.y0 - .034 * s, cz - .10 * h)], [.36 * h, .27 * h, .17 * h], n=6, flat=((1, 0, 0), .75), k=.005)
    if g.lod == 0:
        for i in range(12): t = .08 + .86 * g.rng.random(); a = g.rng.uniform(.35, PI - .35); b = arr(math.cos(a) * float(rx(t)) * 1.06, at(t), float(mid(t)) + math.sin(a) * float(rz(t)) * 1.06); d = unit(arr(math.cos(a), -.8, math.sin(a))); g.wire([b, b + d * .008 * s, b + d * .015 * s + arr(0, -.003, 0)], [.0007, .0005, .0001], 'horn', 3, 1, False)
    g.rough['shell'] = lambda P: kitlib.fbm(P, 48, 2, 7) * .0012; g.share['hot'] = .45


def cinderline_stock(g, v):
    """a black tail bone and a butt like a split hoof. 1 with thorns, 2 two thin bones, 3 a heavy hoof"""
    S, X = g.f('shell'), g.f('hot'); z = .0718
    if v == 2:
        for a in (1, -1): S.tube([(0, -.050, z + a * .010), (0, -.120, z + a * .024), (0, -.200, z + a * .020), (0, -.258, z + a * .030 - .012)], [.0125, .0078, .0072, .0098], n=8, k=.005)
    else: S.tube([(0, -.040, z), (0, -.100, z + .002), (0, -.165, z - .012), (0, -.225, z - .026), (0, -.262, z - .030)], np.array([.0250, .0165, .0128, .0150, .0190]), n=8, flat=((1, 0, 0), .80), k=.005); S.ball((0, -.205, z - .021), (.0150, .0120, .0170), k=.005)
    m = 1.18 if v == 3 else 1.
    S.tube([(0, -.236, z + .072 * m), (0, -.262, z + .040), (0, -.272, z - .004), (0, -.268, z - .030)], np.array([.0020, .0150, .0185, .0150]) * m, n=8, flat=((1, 0, 0), .85), k=.004); S.tube([(0, -.262, z - .026), (0, -.276, z - .058), (0, -.272, z - .094), (0, -.244, z - .126 * m)], np.array([.0165, .0175, .0140, .0008]) * m, n=8, flat=((1, 0, 0), .85), k=.004)
    S.tube([(0, -.2905, z + .034), (0, -.2915, z - .002), (0, -.2885, z - .022)], [.0030, .0042, .0030], n=5, op='-', k=.002)
    if v == 1:
        for y, q in ((-.085, 1.), (-.125, .85), (-.160, .7)): S.tube([(0, y, z + .010), (0, y - .012, z + .010 + .020 * q), (0, y - .034, z + .010 + .034 * q)], [.0085 * q, .0055 * q, .0005], n=5, k=.003)
    X.ball((0, -.206, z - .021), (.0154, .0040, .0174)); g.rough['shell'] = lambda P: kitlib.fbm(P, 48, 2, 7) * .0013; g.share['hot'] = .5


def cinderline_mag(g):
    """a hanging gland of coals between black ribs"""
    S, X = g.f('shell'), g.f('hot'); o = arr(0, .002, -.030); R = turn((1, 0, 0), -10); X.ball(o, (.0150, .0300, .0240), R)
    for i in range(6): t = -.86 + 1.72 * i / 5; r = math.sqrt(1 - t * t * .92); S.ring(o + R @ arr(0, t * .0300, 0), 1., .0036, op='+') if False else S.tube([o + R @ arr(math.cos(a) * .0175 * r, t * .0310 - .0035 * abs(math.sin(a)), math.sin(a) * .0268 * r) for a in np.linspace(0, 2 * PI, 17)], .0036 if i % 2 else .0044, n=2, k=.001)
    S.tube([o + R @ arr(0, .034, -.004), o + R @ arr(0, .012, -.0285), o + R @ arr(0, -.016, -.0275), o + R @ arr(0, -.040, -.006), o + R @ arr(0, -.056, .010)], [.0060, .0064, .0062, .0046, .0006], n=6, k=.003)
    for y in (.020, -.016): S.tube([(0, y, .012), (0, y, -.010)], [.0125, .0100], n=2, flat=((1, 0, 0), .8), k=.004)
    g.rough['shell'] = lambda P: kitlib.fbm(P, 60, 2, 7) * .0008


# ================================================================== Dunehold: carved from sandstone round an old shell

def coil(F, o, big, turns, fat, ribs, wide=1.2, amt=.2, grow=2.0, start=-PI * .5, k=0.):
    """an ammonite that lies in the plane of the gun: ribbed whorls that shrink inwards. fat: thickness of a whorl (share of
    its outer radius), wide: how much broader than thick"""
    n = int(ribs * turns * 6); th = np.linspace(0, turns * 2 * PI, n); r = big * grow ** (-th / (2 * PI)); rib = 1 - amt * np.abs(np.cos(th * ribs / 2)) ** 5; t = r * fat * .5; c = r - t; P = np.stack([np.zeros(n), o[1] + c * np.cos(start - th), o[2] + c * np.sin(start - th)], 1); F.tube(P, t * rib, n=1, flat=((1, 0, 0), wide), k=k); F.ball(P[-1], t[-1] * arr(wide, 1.3, 1.3))
    return P, t


def key(F, line, H, u, y0, y1, deep, half, xin):
    """a running key pattern cut into both flanks: line = centre points of the body, H height of the band, u length of one key"""
    P = spline(line, 8); order = np.argsort(P[:, 1]); n = max(1, int((y1 - y0) / u)); y0 = (y0 + y1 - n * u) / 2; G = []
    for i in range(n):
        Q = [(i + .08, -.5), (i + .08, .5), (i + .86, .5), (i + .86, -.16), (i + .36, -.16), (i + .36, .18), (i + .60, .18)]; G += list(zip(Q, Q[1:])) + [((i + .08, -.5), (i + 1.08, -.5))]
    G = [(arr(a[0] * u, a[1] * H), arr(b[0] * u, b[1] * H)) for a, b in G]
    def fn(X, Y, Z):
        a, b = np.broadcast_arrays(Y - y0, Z - np.interp(Y, P[order, 1], P[order, 2])); d = np.full(a.shape, 1.)
        for p, q in G: v = q - p; t = np.clip(((a - p[0]) * v[0] + (b - p[1]) * v[1]) / (v @ v), 0, 1); d = np.minimum(d, np.hypot(a - p[0] - t * v[0], b - p[1] - t * v[1]))
        return deep * np.clip((half * 1.6 - d) / (half * .9), 0, 1) * np.clip((X - xin) / (xin * .6), 0, 1)
    F.carve(fn, (xin, y0 - half, P[:, 2].min() - H), (F.hi[0] if hasattr(F, 'hi') else 9, y1 + half * 2, P[:, 2].max() + H), mir=True)


def dunehold(g, f):
    s = f.s; S, A, W, M = g.f('stone'), g.f('amber'), g.f('wrap'), g.f('pearl'); h, w, cz = f.h, f.w, f.cz; q = max(.7, s); by = f.bz
    big = (.070 if not f.small else .062) * s * (1.15 if f.pod else 1); o = arr(0, f.y0 + big * .52, cz + .34 * h) if not f.pod else arr(0, f.y0 + .10, cz + .02); yt = f.ye - max(.090 * s, min(.13, f.bl * .45)); at = lambda t: f.y0 + (f.y1 - f.y0) * t
    P, r = coil(S, o, big, 2.6, .52, 12, wide=1.30, amt=.24, start=-PI * .46)
    # the bed: it runs out of the shell's mouth, swings under the drum and climbs to the horn
    y0 = P[0][1]; tail = [P[0] + arr(0, -.004, 0), arr(0, y0 + (f.y1 - y0) * .30, cz - .10 * h), arr(0, y0 + (f.y1 - y0) * .62, cz - .12 * h), arr(0, f.y1 + .005, by - .02 * h), arr(0, yt, by)]
    S.tube(tail, np.array([r[0] * .95, .47 * h, .43 * h, .40 * h, .30 * h]), n=8, flat=((1, 0, 0), .74 * max(1, w / h * 1.25)), k=.004)
    fx = .74 * max(1, w / h * 1.25)
    for sg in (1, -1):   # carved rims along both flanks, a key pattern between them
        for dz, big_ in ((.27, .0052), (-.27, .0044)): S.tube([p + arr(sg * fx * q * h * math.sqrt(max(.1, 1 - (dz / q) ** 2)) * .97, 0, dz * h) for p, q in zip(tail[1:4], (.47, .43, .40))], np.array([.9, 1., .8]) * big_ * q, n=8, k=.0015)
    key(S, tail, .30 * h, .0335 * q, tail[1][1] - .055 * s * (0 if f.small else 1), f.y1 - .004, .0032 * q, .0017 * q, .0085)
    rn = np.random.default_rng(11)   # raw rock under it, a small shell at its front, a worn rest for the other hand
    for i in range(6 if not f.small else 3): t = (i + .4) / (6 if not f.small else 3); y = at(.32) + (at(.90) - at(.32)) * t; S.slab((rn.normal(0, .003) * s, y, cz - .43 * h - .004 * s * math.sin(PI * t)), arr(.38 * w, .021 * s, .0135 * s) * rn.uniform(.85, 1.2), turn((1, 0, 0), rn.uniform(-14, 14)) @ turn((0, 1, 0), rn.uniform(-16, 16)) @ turn((0, 0, 1), rn.uniform(-12, 12)), r=.0028, k=.002)
    coil(S, arr(0, f.y1 + .002 * s, cz - .44 * h), .0290 * s, 2.3, .52, 10, wide=1.15, amt=.22, start=PI * .55, k=.002)
    if f.two: S.ball((0, f.fg[1] + .010, f.fg[2] + .024), (.0190, .055, .0185), k=.012)
    # the drum of amber on its axle
    yd = at(.70) if not f.small else at(.74); R = (.0400 if not f.small else .036) * s; zd = max(float(cz + .42 * h + R * .72), cz + R); half = .0290 * s; n = 8
    for y in (yd - half, yd + half):
        S.loft([y - .0060 * s, y - .0045 * s, y + .0045 * s, y + .0060 * s], np.array([.94, 1, 1, .94]) * R, np.array([.94, 1, 1, .94]) * R, cz=zd)
    for i in range(n):
        a = 2 * PI * (i + .5) / n; c = arr(math.cos(a), 0, math.sin(a)); A.ball(arr(0, yd, zd) + c * R * .77, (.0118 * s, .0255 * s, .0118 * s)); b = 2 * PI * i / n; S.tube([arr(0, yd - half, zd) + arr(math.cos(b), 0, math.sin(b)) * R * .87, arr(0, yd, zd) + arr(math.cos(b), 0, math.sin(b)) * R * .80, arr(0, yd + half, zd) + arr(math.cos(b), 0, math.sin(b)) * R * .87], np.array([.0052, .0034, .0052]) * s, n=5, k=.003 * s)
        for y in (yd - half - .006 * s, yd + half + .006 * s): S.ball(arr(0, y, zd) + c * R * .66, (.0072 * s, .0062 * s, .0072 * s), op='-', k=.001)
    S.tube([(0, yd - half - .040 * s, zd), (0, yd + half + .040 * s, zd)], [.0088 * s, .0088 * s], n=3); S.loft([yd - half, yd + half], [.013 * s] * 2, [.013 * s] * 2, cz=zd)
    for y in (yd - half - .026 * s, yd + half + .026 * s): S.loft([y - .0075 * s, y + .0075 * s], [.0140 * s] * 2, [.0140 * s] * 2, cz=zd, p=3, k=.002); S.slab((0, y, (zd + cz) / 2 + .05 * h), (.0085 * s, .0070 * s, max(.004, (zd - cz) * .5)), r=.002, k=.005)
    # the horn: a fluted shell that opens like a trumpet, mother of pearl inside
    m = f.ye; mouth = (.054 if not f.small else .046) * s * (1.25 if f.kind in ('shotgun', 'launcher', 'pod') else 1); l = m - yt; ys = [yt - .030 * s, yt, yt + l * .35, yt + l * .70, yt + l * .90, m - .006 * s]; fat = 1.75 if f.kind in ('launcher', 'pod') else 1.2 if f.kind == 'shotgun' else 1.; rr = np.array([.0165 * s * fat, .0190 * s * fat, max(.0250 * s, .0200 * s * fat), mouth * .64, mouth * .86, mouth]); fl = lambda th, y: 1 + .050 * np.cos(9 * th) * np.clip((y - yt) / l, 0, 1) ** 1.1 + .030 * np.cos((y - yt) * 2 * PI / (.0135 * s)) * np.clip((m - y) / (.5 * l), 0, 1)
    S.loft(ys, rr, rr, cz=by, mod=fl, wall=.0042 * q, cap1=lambda th: .0032 * s * np.cos(9 * th), k=.003); M.loft(ys[1:], rr[1:] - .0030 * q, rr[1:] - .0030 * q, cz=by, mod=fl, wall=.0030 * q, cap1=lambda th: .0032 * s * np.cos(9 * th) - .0022)
    if yt - f.y1 > .03:   # a long gun: the horn grows a twisted neck
        k = int((yt - f.y1) / .02) + 2; Q = [(math.cos(a) * .0150 * s * fat, y, by + math.sin(a) * .0150 * s * fat) for y, a in ((f.y1 + (yt - f.y1 + .02) * i / (k * 4), i * PI / 4) for i in range(k * 4 + 1))]; S.tube([(0, f.y1 - .02, by), (0, yt + .01, by)], [.0205 * s * fat, .0165 * s * fat], n=2, k=.004); S.tube(Q, .0072 * s * fat, n=1, k=.0025)
    # handle in leather bands, trigger ring, a heel of raw stone
    handle(S, rx=.0125, ry=.0190, heel=1.35); S.tube([(0, .002, .046), (0, .020, .050), (0, .052, .048)], [.0190, .0165, .0120], n=5, k=.008); H = spline(GRIP, 8)
    for i, lean in ((7, .35), (11, -.45), (15, .40), (19, -.35), (23, .30)): d = unit(H[i + 1] - H[i - 1]); R0 = frame(d, (0, 1, 0)); W.tube([H[i] + R0 @ arr(math.cos(a) * .0148, math.sin(a) * lean * .012, math.sin(a) * .0216) for a in np.linspace(0, 2 * PI, 17)], [.0046] * 17, n=1, flat=(R0[:, 1], 1.35))
    S.tube([(0, .028, .036), (0, .036, .014), (0, .052, -.002), (0, .072, .006), (0, .080, .034)], [.0052, .0046, .0050, .0050, .0060], n=6, k=.004); S.tube([(0, .040, .036), (0, .044, .022), (0, .037, .010)], [.0040, .0032, .0012], n=5, k=.002)
    g.rough['stone'] = lambda P: kitlib.fbm(P, 42, 3, 8) * .0016 - np.maximum(0, kitlib.noise(P, 26, 4) - .45) * .004; g.share['amber'] = .8


def dunehold_stock(g, v):
    """a carved strut from the heel of the handle to a small shell. 1 with a bone keel, 2 open, 3 a slab for the shoulder"""
    S = g.f('stone'); z = .0753; o = arr(0, -.246, .012); coil(S, o, .040, 2.4, .52, 11, wide=1.25, amt=.22, start=PI * .35)
    S.tube([(0, -.031, -.062), (0, -.075, -.040), (0, -.130, -.030), (0, -.185, -.012), (0, -.225, .012)], [.0125, .0082, .0088, .0108, .0120], n=8, flat=((1, 0, 0), 1.15), k=.006)
    S.tube([(0, -.040, z - .012), (0, -.095, z - .020), (0, -.150, z - .030), (0, -.205, z - .036), (0, -.235, z - .040)], [.0230, .0150, .0125, .0125, .0110], n=8, flat=((1, 0, 0), .9), k=.006)
    if v != 2: S.tube([(0, -.085, -.034), (0, -.100, .012), (0, -.092, z - .024)], [.0085, .0060, .0100], n=6, k=.008)
    if v == 1: S.tube([(0, -.10, -.036), (0, -.145, -.060), (0, -.195, -.066)], [.0095, .0065, .0010], n=6, k=.005)
    if v == 3: S.loft([-.290, -.284, -.268], [.0150, .0180, .0160], [.050, .056, .050], cz=.016, p=3, k=.004)
    g.rough['stone'] = lambda P: kitlib.fbm(P, 42, 3, 8) * .0016 - np.maximum(0, kitlib.noise(P, 26, 4) - .45) * .004


def dunehold_mag(g):
    """a jar of raw stone with an amber window on each side"""
    S, A, W = g.f('stone'), g.f('amber'), g.f('wrap'); o = arr(0, .004, -.032); R = turn((1, 0, 0), -12); S.loft([-.040, -.026, -.004, .016, .026], [.0120, .0185, .0190, .0150, .0170], [.0150, .0245, .0255, .0195, .0215], at=(o, turn((1, 0, 0), 78)), mod=lambda th, y: 1 + .03 * np.cos(7 * th), k=.003)
    for y in (-.012, .012): S.ball((.0185, y + .002, -.036), (.0090, .0085, .0130), op='-', mir=True, k=.001); A.ball((.0135, y + .002, -.036), (.0080, .0082, .0126), mir=True)
    W.tube([(math.cos(a) * .0172, .006 + math.sin(a) * .0225, -.0135 + .003 * math.sin(a)) for a in np.linspace(0, 2 * PI, 17)], [.0044] * 17, n=1); g.rough['stone'] = lambda P: kitlib.fbm(P, 46, 3, 8) * .0016 - np.maximum(0, kitlib.noise(P, 30, 4) - .45) * .004


# ================================================================== Oddwire: a wound copper engine, all pipes and loose wires

def collar(g, p, d, r, wide, slot='brass', thick=.0022, seg=14):
    """a clamp round something thin or thick"""
    a, b = wide * .5, r + thick; g.lathe([(r * .9, -a), (b - thick * .35, -a), (b, -a + thick * .4), (b, a - thick * .4), (b - thick * .35, a), (r * .9, a)], slot, seg, (p, frame(d)), 50, wear=[.4, .8, .75, .75, .8, .4])


def winding(g, y0, y1, r, wire, cz, slot='copper', seg=22, cx=0.):
    """a coil of thick wire round a straight core"""
    n = max(2, int(round((y1 - y0) / wire))); d = (y1 - y0) / n
    if g.lod: g.lathe([(r, y0), (r, y1)], slot, seg, (arr(cx, 0, cz), np.eye(3))); return
    prof, wear = [], []
    for i in range(n): prof += [(r - .10 * wire, y0 + d * i), (r + .34 * wire, y0 + d * (i + .5))]; wear += [.06, .86]
    g.lathe(prof + [(r - .10 * wire, y1)], slot, seg, (arr(cx, 0, cz), np.eye(3)), 85, wear=wear + [.06])


def helix(g, a, b, r, turns, rad, slot, seg=5, up=(0, 0, 1)):
    a, b = np.asarray(a, float), np.asarray(b, float); R = frame(b - a, up); n = int(turns * (11 if g.lod == 0 else 6)); t = np.linspace(0, 1, n + 1); P = np.array([a + (b - a) * u + R @ arr(math.cos(2 * PI * turns * u) * r, 0, math.sin(2 * PI * turns * u) * r) for u in t]); g.rope(P, np.full(n + 1, rad), slot, seg if g.lod == 0 else 3)


def gauge(g, p, out, r):
    """a round dial with a brass rim, a pale face and a needle"""
    R = frame(out); g.lathe([(r * .7, -.006), (r * 1.08, -.004), (r * 1.18, .001), (r * 1.10, .0032), (r * .94, .0030), (r * .92, .0012)], 'brass', 14, (p, R), 40, wear=[.4, .5, .85, .9, .7, .2]); g.lathe([(r * .93, .0012), (1e-5, .0014)], 'pearl', 14, (p, R)); e = p + R @ arr(0, .0022, 0); g.wire([e - R @ arr(.25, 0, .1) * r, e + R @ arr(.70, 0, .45) * r], [.0007, .0003], 'horn', 3, 1)


def oddwire(g, f):
    s = f.s; I, B, W = g.f('iron'), g.f('brass'), g.f('wrap'); h, w, cz = f.h, f.w, f.cz; q = max(.72, s); L = f.y1 - f.y0; at = lambda t: f.y0 + L * t; z = f.bz; rn = g.rng; R = .44 * h if not f.pod else .46 * h; zc = cz + .05 * h; a, b = at(.40 if f.small else .36), at(.90)
    # the engine block, its keel under the coil, two end plates with bolts
    I.loft([f.y0, f.y0 + .010 * s, at(.20), a - .004 * s], np.array([.36, .44, .46, .42]) * w, np.array([.34, .46, .48, .45]) * h, cz=[cz, cz, cz + .02 * h, cz + .03 * h], p=3.4)
    I.slab((0, (at(.18) + f.y1) / 2, cz - .43 * h), (.27 * w, (f.y1 - at(.18)) / 2, .10 * h), r=.0030, k=.003)
    for y, r in ((a, R * 1.10), (b, R * 1.12), (f.y1 - .004 * s, R * .94)): B.loft([y - .0055 * q, y - .0040 * q, y + .0040 * q, y + .0055 * q], np.array([.93, 1, 1, .93]) * r, np.array([.93, 1, 1, .93]) * r, cz=zc if y < f.y1 - .006 * s else (zc + z) / 2, mod=lambda th, y_: 1 + .022 * np.cos(8 * th))
    I.loft([b, f.y1 + .012 * s], [R * .72, R * .52], [R * .72, R * .52], cz=[zc, z])
    for i in range(6): t = 2 * PI * (i + .5) / 6; B.ball((math.cos(t) * R * .78, f.y1 + .003 * s, (zc + z) / 2 + math.sin(t) * R * .78), .0036 * q, k=.0006)
    winding(g, a + .005 * q, b - .005 * q, R, .0058 * q * (1.8 if f.pod else 1), zc)
    # vents and rivets on the block, the bulb on its socket
    for t in (.06, .12, .18): I.slab((.45 * w, at(t) + .004, cz + .05 * h), (.0040, .0028 * s, .16 * h), turn((1, 0, 0), -18), r=.0015, op='-', mir=True)
    for t, zz in ((.03, -.28), (.24, -.28), (.24, .30)): B.ball((.455 * w, at(t), cz + zz * h), .0034 * q, k=.0006, mir=True)
    u = s if not f.pod else 1.9; o = arr(0, at(.20) if not f.pod else at(.12), cz + .44 * h); d = unit((0, .60, .80)); X = frame(d, (0, 1, 0)); hh = lambda v: (np.asarray(v, float) * u).tolist()
    g.lathe(hh([(.0165, -.010), (.0165, .004), (.0145, .006), (.0160, .009), (.0140, .012), (.0155, .015), (.0125, .018)]), 'brass', 16, (o, X), 30, wear=[.4, .8, .1, .85, .1, .85, .5]); g.lathe(hh([(.0112, .017), (.0150, .024), (.0182, .034), (.0186, .043), (.0160, .053), (.0100, .061), (.0042, .065), (.0001, .0665)]), 'bulb', 16, (o, X), 60)
    for i in range(3): t = 2 * PI * i / 3 + .5; e = lambda r, y: o + X @ (arr(math.cos(t) * r, y, math.sin(t) * r) * u); g.wire([e(.0158, .010), e(.0215, .030), e(.0205, .048), e(.0100, .066), e(.001, .0705)], .0011 * u, 'brass', 5, 4)
    # pipes along the flanks with clamps, loose wires
    for sx, zz, r, y1_ in ((1, -.20, .0050, f.y1 - .004), (-1, -.20, .0050, f.y1 - .004), (-1, .10, .0036, b + .006)):
        x = sx * (R + r * q * 1.25); P = [(sx * .40 * w, at(.10), cz + zz * h * .6), (x, at(.24), cz + zz * h), (x, at(.42), zc + zz * h), (x, at(.74), zc + zz * h), (x * .92, at(.88), zc + zz * h * 1.05), (sx * R * .70, y1_, zc + zz * h)]; g.wire(P, r * q, 'iron' if zz > 0 else 'copper', 8, 5)
        for t in (.44, .72): collar(g, arr(x, at(t), zc + zz * h), (0, 1, 0), r * q, .0070 * q, seg=9)
    for i in range(5 if g.lod == 0 else 0):
        sx = 1 if i % 2 else -1; t = rn.uniform(.35, .85); y = a + (b - a) * t; c = rn.uniform(.4, 1.2); p = arr(sx * math.cos(c) * R, y, zc + math.sin(c) * R); out = arr(sx * math.cos(c), 0, math.sin(c)); ln = rn.uniform(.030, .055) * s; g.wire([p, p + out * .010 * s + arr(0, -.3 * ln, 0), p + out * .016 * s + arr(0, -.8 * ln, -.002), p + out * .008 * s + arr(0, -1.2 * ln, -.010 * s), p + out * .004 + arr(0, -1.35 * ln, -.020 * s)] if i < 3 else [p, p + out * .012 * s + arr(0, .010 * s, .004), p + out * .021 * s + arr(0, .012 * s, .002), p + out * .025 * s + arr(0, .004 * s, -.002), p + out * .022 * s + arr(0, -.002, .001)], .0011 * q, 'copper', 4, 5)
    # the mouth: a rod with a ball of light in a cone of rings
    n = max(3, int(round(f.bl / .066))); r0 = max(.030 * s, f.br * 1.25) if not f.pod else .058; r1 = max(.0135 * s, f.br * .95); ball = min(.0095 * s, f.bl * .12); rod = max(.0042 * s, f.br * .42); g.lathe([(rod * 1.9, f.y1), (rod * 1.9, f.y1 + .012 * s), (rod, f.y1 + .016 * s), (rod * .8, f.ye - 2 * ball)], 'iron', 9, (arr(0, 0, z), np.eye(3)))
    c = f.ye - ball; g.lathe([(max(1e-5, math.sin(t) * ball), -math.cos(t) * ball) for t in np.linspace(0, PI, 8)], 'heart', 12, (arr(0, c, z), np.eye(3)), 60); T = [.22 + .70 * i / (n - 1) for i in range(n)]; rad = lambda t: r0 + (r1 - r0) * t
    for t in T:
        k = (.0030 - .0008 * t) * max(.8, s) * (1.7 if f.kind in ('launcher', 'pod') else 1); m = 7 if g.lod == 0 else 4; g.lathe([(rad(t) - math.cos(v) * k, math.sin(v) * k) for v in np.linspace(0, 2 * PI, m)], 'brass' if T.index(t) % 2 else 'copper', 20, (arr(0, f.y1 + f.bl * t, z), np.eye(3)), 75)
    for i in range(3): v = PI / 2 + 2 * PI * i / 3; g.wire([(math.cos(v) * rad(t) * 1.02, f.y1 + f.bl * t, z + math.sin(v) * rad(t) * 1.02) for t in (.0, .30, .62, .90)] + [(math.cos(v) * r1 * .55, f.y1 + f.bl * .97, z + math.sin(v) * r1 * .55)], np.array([.0026, .0022, .0020, .0018, .0010]) * max(.8, s), 'iron', 6, 2)
    if f.two and f.kind != 'launcher': W.loft([f.fg[1] - .046, f.fg[1] - .038, f.fg[1] + .038, f.fg[1] + .046], [.0125, .0155, .0155, .0125], [.0115, .0140, .0140, .0115], cz=f.fg[2] + .013, mod=lambda th, y: 1 + .05 * np.cos(y * 2 * PI / .0115 + th)); g.wire([(0, f.y1 - .006, cz - .36 * h), (0, f.fg[1] - .050, f.fg[2] + .013), (0, f.fg[1] + .052, f.fg[2] + .013), (0, f.fg[1] + .075, z - rad(.5))], .0052, 'iron', 8, 5)
    # a ring aerial behind, a wrapped handle, a wire guard
    o = arr(.20 * w, f.y0 + .018 * s, cz + .44 * h); g.wire([o, o + arr(0, -.004, .030) * u, o + arr(0, -.010, .052) * u], .0013 * u, 'brass', 5, 4); g.lathe([(.0105 * u - math.cos(v) * .0015 * u, math.sin(v) * .0015 * u) for v in np.linspace(0, 2 * PI, 6)], 'brass', 16, (o + arr(0, -.012, .063) * u, frame((1, .25, 0))), 75); e = .0034 * u; g.lathe([(max(1e-5, math.sin(t) * e), -math.cos(t) * e) for t in np.linspace(0, PI, 6)], 'heart', 8, (o + arr(0, -.012, .063) * u, np.eye(3)), 60)
    g.lathe([(.30 * h, 0), (.34 * h, -.004 * s), (.33 * h, -.010 * s), (.20 * h, -.013 * s), (.16 * h, -.022 * s), (.0001, -.024 * s)], 'brass', 14, (arr(0, f.y0, cz), np.eye(3)), 30, wear=[.4, .85, .8, .3, .85, .7]); handle(W, rx=.0138, ry=.0205, heel=1.08, waves=8.5, amt=.050); B.loft([-.006, .000, .006], [.0140, .0165, .0150], [.0215, .0240, .0225], at=(arr(0, -.0315, -.0655), frame(spline(GRIP, 8)[-1] - spline(GRIP, 8)[-3], (0, 1, 0))))
    I.tube([(0, .002, .046), (0, .022, .050), (0, .055, .046)], [.0170, .0150, .0120], n=5, k=.006); g.wire([(0, .040, .034), (0, .062, .020), (0, .060, .000), (0, .036, -.010), (0, .010, -.006)], .0030, 'brass', 7, 5); g.wire([(0, .028, .036), (0, .035, .020), (0, .028, .008)], [.0040, .0032, .0014], 'iron', 6, 4)
    if not f.small: gauge(g, arr(-.455 * w, at(.10), cz + .12 * h) + arr(-.002, 0, 0), (-1, 0, .25), .0115 * u)
    g.rough['iron'] = lambda P: kitlib.fbm(P, 70, 2, 4) * .0005; g.rough['wrap'] = lambda P: kitlib.fbm(P, 90, 2, 4) * .0006


def oddwire_stock(g, v):
    """a spring on a rod and a brass disc for the shoulder. 1 with two springs, 2 slim, 3 a wide disc with a leather ring"""
    I, B = g.f('iron'), g.f('brass'); z = .068; r = .046 if v == 3 else .034 if v == 2 else .040; c = z - .012; I.tube([(0, -.050, z), (0, -.245, c + .004)], [.0068, .0062], n=2); B.loft([-.076, -.070, -.054, -.046], [.0145, .0170, .0170, .0140], [.0145, .0170, .0170, .0140], cz=z, mod=lambda th, y: 1 + .03 * np.cos(6 * th))
    for dz in ((.0, ) if v != 1 else (.014, -.016)): helix(g, (0, -.078, z + dz), (0, -.226, c + .006 + dz), .0150 if v != 1 else .0105, 8 if v != 2 else 6, .0026, 'copper', 6)
    if v == 1: I.tube([(0, -.060, z - .016), (0, -.240, c - .010)], [.0050, .0050], n=2)
    g.lathe([(.0110, -.224), (.0150, -.228), (.0150, -.236), (r * .62, -.241), (r * .97, -.246), (r, -.250), (r, -.257), (r * .93, -.260), (r * .70, -.257), (r * .40, -.2545), (r * .22, -.259), (.0001, -.2605)], 'brass', 24, (arr(0, 0, c), np.eye(3)), 30, wear=[.3, .8, .6, .3, .7, .9, .9, .8, .3, .25, .8, .7])
    if v == 3: g.f('wrap').ring((0, -.258, c), r * .90, .0062)
    if v != 2:
        g.wire([(0, -.030, -.062), (0, -.080, -.052), (0, -.160, -.022), (0, -.222, .012), (0, -.244, c - r * .60)], .0056, 'copper', 9, 5); collar(g, arr(0, -.095, -.0475), (0, -1, .32), .0056, .009, seg=10); collar(g, arr(0, -.195, -.003), (0, -1, .55), .0056, .009, seg=10); g.wire([(0, -.120, -.038), (.004, -.118, .010), (0, -.126, z - .006)], .0022, 'iron', 6, 4)
    g.rough['iron'] = lambda P: kitlib.fbm(P, 70, 2, 4) * .0004


def oddwire_mag(g):
    """a pressure tank with bands, a dial and a wire"""
    o = arr(0, 0, 0); X = frame((0, .22, -1), (0, 1, 0)); r = .0185; g.lathe([(.0110, -.010), (.0110, .006), (.0150, .009), (r, .015), (r, .052), (r * .86, .061), (r * .5, .066), (.0060, .067), (.0060, .072), (.0001, .073)], 'copper', 18, (o, X), 40, wear=[.4, .5, .3, .7, .7, .6, .5, .3, .8, .7])
    for y in (.017, .034, .051): collar(g, o + X @ arr(0, y, 0), X[:, 1], r, .0052, thick=.0024, seg=18)
    gauge(g, o + X @ arr(-r - .0005, .0425, .002), (-1, .15, 0), .0082); g.wire([o + X @ arr(.004, .070, 0), o + X @ arr(.018, .074, -.012), o + X @ arr(.026, .050, -.016), o + X @ arr(.022, .020, -.010), o + X @ arr(.010, -.004, -.004)], .0017, 'copper', 5, 5); g.f('brass').loft([-.008, .007], [.0150, .0150], [.0150, .0150], at=(o, X), p=3)


# ================================================================== Veyra: cut shards that keep the shape of a gun by themselves

def shard(g, a, b, r, slot='shard', flat=((1, 0, 0), .62), sides=6, hover=True, **kw):
    """one floating shard: hovers on its own beat unless the hand holds it"""
    g.loose = (-(.02 + .96 * g.rng.random()) if hover else 0., 0.); g.gem(a, b, r, slot, sides=sides, flat=flat, spin=g.rng.random(), **kw); g.loose = (0., 0.)


def spark(g, a, b, n=5, r=.0009, amp=.006):
    """a thread of light that jumps between two shards"""
    a, b = np.asarray(a, float), np.asarray(b, float); P = [a + (b - a) * i / n + (g.rng.normal(0, amp, 3) if 0 < i < n else 0) for i in range(n + 1)]; g.wire(P, np.array([.4] + [1.] * (n - 1) + [.3]) * r, 'heart', 4, 1, False)


def veyra(g, f):
    s = f.s; h, w, cz, z = f.h, f.w, f.cz, f.bz; L = f.y1 - f.y0; at = lambda t: f.y0 + L * t; rn = g.rng; u = s if not f.pod else 1.8; n = max(3, int(round(L / (.056 * u)))); d = L / n
    # the outline: a row above, a row below, small ones on the flanks, a gap in the middle for the core
    for i in range(n):
        y = f.y0 + d * i; k = rn.uniform(.9, 1.15); arch = math.sin(PI * (i + .5) / n)
        shard(g, (rn.normal(0, .0020) * u, y - .010 * u, cz + (.20 + .10 * arch) * h), (rn.normal(0, .0020) * u, y + d * 1.12, cz + (.34 + .16 * arch) * h + .004 * u), .0148 * u * k, 'shard' if i % 3 else 'shardl')
        shard(g, (rn.normal(0, .0020) * u, y - .004 * u, cz - (.34 + .05 * arch) * h), (rn.normal(0, .0020) * u, y + d * 1.05, cz - (.30 + .02 * arch) * h + .003 * u), .0128 * u * k, 'shardl' if i % 3 == 1 else 'shard')
        for sx in (1, -1):
            if abs((i + .5) / n - .52) > .17 or f.small: shard(g, (sx * .36 * w, y + .004 * u, cz - .06 * h + rn.normal(0, .003) * u), (sx * .33 * w, y + d * .96, cz + .05 * h + rn.normal(0, .003) * u), .0085 * u * k, 'shard' if (i + (sx > 0)) % 2 else 'shardl', ((0, 0, 1), 1.3), 5)
            shard(g, (sx * .50 * w, y + d * .30, cz + rn.uniform(-.34, .34) * h), (sx * .54 * w, y + d * .30 + rn.uniform(.016, .026) * u, cz + rn.uniform(-.34, .34) * h), .0036 * u, 'shardl', ((0, 0, 1), 1.), 4)
    # crest: three tall ones that lean back, like a sail
    for i, (t, l, r) in enumerate(((.62, .078, .0125), (.44, .062, .0108), (.28, .046, .0090))): shard(g, (0, at(t), cz + .46 * h), (0, at(t) - l * .72 * u, cz + .46 * h + l * .62 * u), r * u, 'shard' if i != 1 else 'shardl', ((1, 0, 0), .42))
    # the core
    c = arr(0, at(.52), cz + .02 * h); ln = (.040 if not f.small else .030) * u; g.gem(c - arr(0, ln, 0), c + arr(0, ln, 0), .0190 * u, 'heart', sides=6, waist=.42, cut=.62, flat=((1, 0, 0), .95), rnd=.5)
    # the blade, its two companions, a ring of splinters that circles it
    y0 = f.y1 - .030 * u; wide = max(.0165 * u, f.br * 1.2); shard(g, (0, y0, z), (0, f.ye, z), wide, 'shardl', ((1, 0, 0), .40), 6, False, waist=.20, tip=.05, cut=.7)
    for sg in (1, -1): shard(g, (0, y0 + .012 * u, z + sg * wide * 1.45), (0, y0 + (f.ye - y0) * (.60 if sg > 0 else .46), z + sg * wide * 1.15), wide * .52, 'shard', ((1, 0, 0), .5), 5, waist=.25)
    m = 9 if g.lod == 0 else 6; rr = max(.031 * u, f.br * 2.1); yr = f.y1 + min(.30 * f.bl, .075)
    for i in range(m): t = 2 * PI * i / m; p = arr(math.cos(t) * rr, yr + rn.normal(0, .003), z + math.sin(t) * rr); g.loose = (.02 + .96 * i / m, float(z)); g.gem(p - arr(0, .0085, 0) * u, p + arr(0, .0135, 0) * u, .0042 * u * rn.uniform(.8, 1.2), 'shardl' if i % 2 else 'shard', sides=4, flat=((math.cos(t), 0, math.sin(t)), .6)); g.loose = (0., 0.)
    if f.two and f.kind != 'launcher': shard(g, (0, f.fg[1] - .050, f.fg[2] + .016), (0, f.fg[1] + .060, f.fg[2] + .020), .0140, 'shard', ((1, 0, 0), 1.), 7, False, waist=.3, tip=.10)
    # threads of light
    for a, b in (((0, c[1] + ln * .8, c[2]), (0, y0 + .01, z)), ((0, c[1] - ln * .8, c[2]), (0, at(.06), cz + .2 * h)), ((0, c[1], c[2] + .016 * u), (0, at(.6), cz + .46 * h)), ((0, c[1] - .01, c[2] - .016 * u), (0, at(.40), cz - .34 * h)), ((0, at(.14), cz - .2 * h), (0, .006, .050))): spark(g, a, b, amp=.0045 * u, r=.0010 * max(.8, u))
    # the handle: three stones that touch, so the hand holds something firm
    shard(g, (0, .016, .060), (0, -.036, -.070), .0185, 'shard', ((1, 0, 0), .78), 7, False, waist=.45, tip=.10, cut=.72, blunt=.42); shard(g, (0, .030, .046), (0, .002, -.022), .0092, 'shardl', ((1, 0, 0), .8), 5, False); shard(g, (0, -.018, -.044), (0, -.048, -.082), .0110, 'shardl', ((1, 0, 0), .8), 5, False); shard(g, (0, .036, .040), (0, .040, .008), .0042, 'shard', ((1, 0, 0), .8), 4, False); shard(g, (0, .064, .036), (0, .050, -.006), .0046, 'shardl', ((1, 0, 0), .8), 4, False)


def veyra_stock(g, v):
    """shards that run out to a tall one for the shoulder. 1 with a fin, 2 fewer, 3 a double butt"""
    z = .070; m = 3 if v == 2 else 4
    for i in range(m): t = i / m; y = -.052 - .185 * t; shard(g, (0, y + .008, z - .006 * i + .004), (0, y - .185 / m * 1.05, z - .006 * i), .0135 * (1 - .35 * t), 'shard' if i % 2 else 'shardl')
    if v != 2:
        for i in range(3): t = i / 3; a = arr(0, -.036, -.058) + arr(0, -.195, .040) * t; shard(g, a, a + arr(0, -.195, .040) / 3 * .98, .0098, 'shard' if i != 1 else 'shardl')
    shard(g, (0, -.262, z + .036), (0, -.256, z - .084), .0165, 'shardl', ((1, 0, 0), .85), 7, waist=.42); shard(g, (0, -.243, z + .010), (0, -.238, z - .058), .0095, 'shard', ((1, 0, 0), .8), 5)
    if v == 3: shard(g, (.017, -.254, z + .018), (.015, -.250, z - .062), .0092, 'shard', ((1, 0, 0), .8), 5); shard(g, (-.017, -.254, z + .022), (-.015, -.250, z - .058), .0092, 'shard', ((1, 0, 0), .8), 5)
    if v == 1:
        for i in range(3): shard(g, (0, -.085 - .045 * i, z + .012), (0, -.120 - .045 * i, z + .048 - .010 * i), .0075, 'shard' if i % 2 else 'shardl', ((1, 0, 0), .45), 5)
    for i in range(4): y = -.09 - .045 * i; g.loose = (-(.1 + .2 * i), 0.); p = arr((-1) ** i * .017, y, z - .030); g.gem(p, p + arr(0, -.014, .006), .0034, 'shardl', sides=4); g.loose = (0., 0.)
    spark(g, (0, -.10, z - .012), (0, -.12, -.036), amp=.004); spark(g, (0, -.20, z - .022), (0, -.205, -.022), amp=.004)


def veyra_mag(g):
    """a small cluster that hangs under the body by a thread of light"""
    rn = g.rng; o = arr(0, 0, -.026); shard(g, o + arr(0, -.004, .016), o + arr(0, .012, -.044), .0125, 'shard', ((1, 0, 0), .8), 6)
    for i in range(6): t = 2 * PI * i / 6 + .3; d = unit((math.cos(t) * .62, math.sin(t) * .62 + .25, -.8)); p = o + arr(math.cos(t) * .0125, math.sin(t) * .0150, .004); shard(g, p - d * .008, p + d * rn.uniform(.020, .034), rn.uniform(.0052, .0078), 'shardl' if i % 2 else 'shard', ((1, 0, 0), .85), 5)
    g.gem(o + arr(0, -.004, .020), o + arr(0, .004, -.012), .0072, 'heart', sides=6, rnd=.5); spark(g, (0, 0, .012), o + arr(0, 0, .012), amp=.003)


def focus(g, f):
    """the crystal a caster works with, held in the maker's mouth"""
    m = f.maker; y0, y1, r = {'saltglass': (f.ye - .115, f.ye - .030, .0125), 'brassjaw': (f.ye - .092, f.ye + .004, .0205), 'cinderline': (f.ye - .118, f.ye - .020, .0110), 'dunehold': (f.ye - .080, f.ye + .012, .0170), 'oddwire': (f.y1 + .020, f.ye - .030, .0130), 'veyra': (f.y1 - .030, f.ye - .020, .0190)}[m]
    g.gem((0, y0, f.bz), (0, y1, f.bz), r, 'heart', sides=6, waist=.36, tip=.16, cut=.6, rnd=.5)


# ================================================================== what all makers share: sights, a lamp, the crystal rarity grows

def sight1(g):
    """a seed with an eye on a short stalk; origin: its foot"""
    M, L = g.f('metal'), g.f('lens'); M.tube([(0, 0, -.006), (0, .001, .004), (0, .002, .010)], [.0062, .0042, .0060], n=5, k=.002); M.ball((0, 0, .0125), (.0088, .0150, .0088), k=.003); M.ring((0, .0125, .0125), .0062, .0024, k=.001); M.ball((0, .0170, .0125), (.0050, .0060, .0050), op='-', k=.001); L.ball((0, .0115, .0125), (.0054, .0040, .0054))
    M.tube([(0, -.012, .0135), (0, -.019, .0175), (0, -.022, .0235)], [.0040, .0024, .0005], n=4, k=.002)
    for sx in (1, -1): M.tube([(sx * .006, .004, .0165), (sx * .0095, .007, .0195), (sx * .0100, .013, .0205)], [.0022, .0016, .0004], n=4, k=.001)


def sight2(g):
    """two horns that close to a loop round a lens"""
    M, L = g.f('metal'), g.f('lens'); z = .0225; r = .0140
    for sx in (1, -1): M.tube([(0, -.004, -.005), (sx * .0065, -.001, .004)] + [(sx * math.sin(a) * r, 0, z - math.cos(a) * r) for a in np.linspace(.65, PI + .12, 9)] + [(sx * -.004, .001, z + r + .0065)], [.0062, .0046] + list(np.linspace(.0036, .0024, 9)) + [.0005], n=4, k=.0015)
    for a in (70, 125): v = math.radians(a); M.tube([(math.sin(v) * r, 0, z - math.cos(v) * r), (math.sin(v) * (r + .0062), -.003, z - math.cos(v) * (r + .0062))], [.0026, .0004], n=1, k=.001, mir=True)
    L.ball((0, 0, z), (.0128, .0022, .0128))


def sight3(g):
    """a long eye on a stalk: a ribbed tube that opens to the front, on two bent legs"""
    M, L = g.f('metal'), g.f('lens'); z = .0335; M.loft([-.082, -.074, -.052, -.020, .018, .050, .070, .082], [.0095, .0130, .0165, .0172, .0150, .0150, .0190, .0215], [.0095, .0130, .0165, .0172, .0150, .0150, .0190, .0215], cz=z, mod=lambda th, y: 1 + .045 * np.cos(y * 2 * PI / .0115) * (np.abs(y + .005) < .045) + .030 * np.cos(6 * th) * (y > .055), cap1=lambda th: .0030 * np.cos(6 * th), wall=.0032)
    for y in (-.060, .044): M.ring((0, y, z), .0172, .0030, k=.0015)
    for y, lean in ((-.034, -.012), (.030, .012)): M.tube([(0, y + lean, -.006), (0, y + lean * .4, .004), (0, y, z - .016)], [.0075, .0046, .0062], n=6, flat=((1, 0, 0), .75), k=.004)
    M.tube([(0, -.030, z + .015), (0, -.048, z + .026), (0, -.074, z + .031)], [.0055, .0034, .0005], n=5, flat=((1, 0, 0), .6), k=.003); L.ball((0, .076, z), (.0182, .0050, .0182)); L.ball((0, -.0785, z), (.0082, .0040, .0082)); M.loft([-.070, .064], [.0125, .0125], [.0125, .0125], cz=z)


def lamp(g):
    """a seed lantern that hangs from a hook; origin: the hook"""
    M, L = g.f('metal'), g.f('lens'); z = -.0165; M.tube([(0, .002, .006), (0, .000, -.004), (0, -.002, -.010)], [.0050, .0034, .0058], n=5, k=.002); M.loft([-.024, -.016, .000, .016, .024], [.0030, .0085, .0105, .0098, .0085], [.0030, .0085, .0105, .0098, .0085], cz=z, mod=lambda th, y: 1 + .05 * np.cos(5 * th), k=.002); M.ring((0, .0235, z), .0082, .0022, k=.001); L.ball((0, .0235, z), (.0078, .0070, .0078))
    for i in range(3): a = PI / 2 + 2 * PI * i / 3; M.tube([(math.cos(a) * .009, .018, z + math.sin(a) * .009), (math.cos(a) * .0112, .027, z + math.sin(a) * .0112), (math.cos(a) * .0060, .0345, z + math.sin(a) * .0060)], [.0024, .0017, .0004], n=5, k=.001)


def growth(g, which):
    """a bush of cut crystal, one unit high, that breaks out of the skin; origin: its root"""
    rn = np.random.default_rng(20 + which); n = 8 if which == 1 else 7
    for i in range(n):
        a = 2.4 * i + .4; lean = 0. if i == 0 else rn.uniform(.28, .95); l = 1. if i == 0 else rn.uniform(.38, .78) * (1.15 if which == 2 and i < 3 else 1); d = unit((math.cos(a) * lean, math.sin(a) * lean, 1.)); p = arr(math.cos(a), math.sin(a), 0) * (0 if i == 0 else rn.uniform(.10, .20)); g.gem(p - d * .16, p + d * l, (.150 if i == 0 else rn.uniform(.075, .125)) * (1 if which == 1 else .92), 'rare', sides=6 if i < 4 else 5, waist=rn.uniform(.25, .42), tip=.13, cut=.62, spin=rn.random())


SHARED = dict(sight1=(sight1, .0008, 700, (-.022, -.030, -.012), (.022, .028, .034)), sight2=(sight2, .0008, 800, (-.028, -.012, -.014), (.028, .012, .052)), sight3=(sight3, .0011, 1300, (-.032, -.094, -.016), (.032, .096, .074)), lamp=(lamp, .0008, 700, (-.018, -.032, -.034), (.018, .042, .014)), growth1=(lambda g: growth(g, 1), .05, 600, (-1, -1, -1), (1, 1, 1)), growth2=(lambda g: growth(g, 2), .05, 600, (-1, -1, -1), (1, 1, 1)))

BODY = dict(saltglass=saltglass, brassjaw=brassjaw, veyra=veyra, cinderline=cinderline, dunehold=dunehold, oddwire=oddwire)
STOCK = dict(saltglass=saltglass_stock, brassjaw=brassjaw_stock, veyra=veyra_stock, cinderline=cinderline_stock, dunehold=dunehold_stock, oddwire=oddwire_stock)
MAG = dict(saltglass=saltglass_mag, brassjaw=brassjaw_mag, veyra=veyra_mag, cinderline=cinderline_mag, dunehold=dunehold_mag, oddwire=oddwire_mag)
SPAN = dict(saltglass=(.115, .17), brassjaw=(.085, .085), veyra=(.08, .12), cinderline=(.075, .05), dunehold=(.085, .13), oddwire=(.075, .10))   # half width and height over the body that the grid must hold
WANT = dict(saltglass=6000, brassjaw=6800, veyra=4000, cinderline=6800, dunehold=8000, oddwire=9000)

# ================================================================== making and looking

def parts():
    out = []
    for m in BODY: out += ['gun_%s_%s' % (m, k) for k in KINDS] + ['gun_%s_stock%d' % (m, v) for v in range(4)] + ['gun_%s_mag' % m]
    return out + ['gun_' + q for q in SHARED]


def sculpt(name, lod, fast=False):
    seed = sum(map(ord, name)) % 997
    if name[4:] in SHARED: fn, h, want, lo, hi = SHARED[name[4:]]; g = Thing(seed, lod, lo, hi, h); fn(g); return g.finish(want if lod == 0 else want // 4, .02 if h < .01 else .6)
    _, m, k = name.split('_'); sx, sz = SPAN[m]
    if k == 'mag': g = Thing(seed, lod, (-.07, -.09, -.11), (.07, .09, .035), .00125 if not fast else .002); MAG[m](g); want = (1500, 420)
    elif k.startswith('stock'): g = Thing(seed, lod, (-.055, -.335, -.115), (.055, .02, .215), .0014 if not fast else .0022); STOCK[m](g, int(k[-1])); want = (1700, 480)
    else:
        f = Fr(m, k); u = max(.62, f.s); step = (.0011 if f.small else .0014 if f.kind != 'pod' else .0026) * (1.6 if fast else 1); g = Thing(seed, lod, (-sx * u, f.y0 - .10 * u - .02, -.092), (sx * u, f.ye + .02, f.top + sz * u), step); BODY[m](g, f); f.kind == 'caster' and focus(g, f); want = (int(WANT[m] * (.72 if f.small else 1)), 1500)
    return g.finish(want[lod])


def make(name, out, fast=False):
    t = time.time(); res = [sculpt(name, l, fast) for l in ((0,) if fast else (0, 1))]
    if out != '-':
        os.makedirs(out, exist_ok=True); p = os.path.join(out, name + '.bytes'); kitlib.write(p, [(V, T, N, C, sl, slots, uv) for V, T, N, C, sl, slots, uv in res]); kb = os.path.getsize(p) // 1024
    else: kb = 0
    print('GUN', name, 'tris', [len(r[1]) for r in res], 'kb', kb, 'lo', res[0][0].min(0).round(3), 'hi', res[0][0].max(0).round(3), res[0][5], round(time.time() - t, 1), 's', flush=True); return res[0]


LOOKS = dict(bone=((.80, .75, .62), .22, 0), cord=((.56, .47, .33), .5, 0), skin=((.74, .62, .45), .5, 0), pod=((.44, .38, .27), .35, 0), heart=((.35, .8, 1), .2, 6), brass=((.52, .37, .15), .33, 1), flesh=((.075, .032, .026), .2, 0), amber=((.75, .30, .03), .12, 1.2), ember=((1, .42, .06), .2, 3),
             horn=((.05, .04, .035), .35, 0), shell=((.022, .020, .022), .22, 0), hot=((1, .14, .03), .4, 5), stone=((.54, .43, .28), .85, 0), wrap=((.12, .07, .045), .7, 0), pearl=((.72, .62, .52), .25, 0), copper=((.62, .28, .15), .32, 1), metal=((.40, .33, .22), .35, 1), lens=((.35, .8, 1), .1, 3), rare=((.55, .12, .85), .1, .6), iron=((.17, .165, .17), .4, 1), bulb=((.10, .42, .46), .05, .8), shard=((.30, .16, .62), .1, .35), shardl=((.12, .52, .60), .1, .5))


def sheet(res, out, cols=1):
    """one picture for each gun: from the side, from behind at the height of the eye, and the other side from ahead"""
    sc = bpy.context.scene
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
    mats = {}
    def mat(slot):
        if slot in mats: return mats[slot]
        c, r, m = LOOKS.get(slot, ((.5, .5, .5), .5, 0)); q = bpy.data.materials.new(slot); q.use_nodes = True; n = q.node_tree; b = n.nodes['Principled BSDF']; a = n.nodes.new('ShaderNodeAttribute'); a.attribute_name = 'C'; x = n.nodes.new('ShaderNodeSeparateColor'); n.links.new(a.outputs['Color'], x.inputs[0])
        ramp = n.nodes.new('ShaderNodeMath'); ramp.operation = 'MULTIPLY_ADD'; ramp.inputs[1].default_value = 1.6; ramp.inputs[2].default_value = .2; n.links.new(x.outputs[1], ramp.inputs[0]); mul = n.nodes.new('ShaderNodeMath'); mul.operation = 'MULTIPLY'; n.links.new(ramp.outputs[0], mul.inputs[0]); n.links.new(x.outputs[0], mul.inputs[1])
        v = n.nodes.new('ShaderNodeVectorMath'); v.operation = 'SCALE'; v.inputs[0].default_value = c; n.links.new(mul.outputs[0], v.inputs[3]); n.links.new(v.outputs[0], b.inputs['Base Color']); b.inputs['Roughness'].default_value = r; b.inputs['Metallic'].default_value = 1. if m == 1 else 0.
        if m > 1 or slot in ('bulb', 'shard', 'shardl'): b.inputs['Emission Color'].default_value = (*c, 1); b.inputs['Emission Strength'].default_value = m
        mats[slot] = q; return q
    names = list(res); row = 0
    for name in names:
        V, T, N, C, sl, slots, uv = res[name]; me = bpy.data.meshes.new(name); me.vertices.add(len(V)); me.vertices.foreach_set('co', V.astype(np.float32).ravel()); me.loops.add(len(T) * 3); me.loops.foreach_set('vertex_index', T.astype(np.int32).ravel()); me.polygons.add(len(T)); me.polygons.foreach_set('loop_start', np.arange(len(T), dtype=np.int32) * 3); me.polygons.foreach_set('loop_total', np.full(len(T), 3, np.int32))
        for q in slots: me.materials.append(mat(q))
        me.polygons.foreach_set('material_index', np.asarray(sl, np.int32)); me.update(calc_edges=True); at = me.color_attributes.new('C', 'FLOAT_COLOR', 'CORNER'); at.data.foreach_set('color', C.reshape(-1, 4).astype(np.float32).ravel()); me.normals_split_custom_set(N.reshape(-1, 3).tolist()); ob = bpy.data.objects.new(name, me); sc.collection.objects.link(ob); ob.hide_render = True
    w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.16, .19, .24, 1); w.node_tree.nodes['Background'].inputs[1].default_value = 1.2
    for loc, e, sz, col in (((-1.6, .6, 1.8), 46, 1.2, (1, .95, .88)), ((1.7, -.9, 1.0), 26, 1.4, (.75, .85, 1)), ((.2, 1.9, .5), 14, .8, (1, .9, .8)), ((0, 0, -1.4), 5, 1.5, (.9, .8, .7))):
        l = bpy.data.lights.new('l', 'AREA'); l.energy = e; l.size = sz; l.color = col; o = bpy.data.objects.new('l', l); o.location = loc; o.rotation_euler = (__import__('mathutils').Vector((0, .15, .06)) - o.location).to_track_quat('-Z', 'Y').to_euler(); sc.collection.objects.link(o)
    from mathutils import Vector
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam; sc.render.engine = 'CYCLES'; sc.cycles.samples = 24; sc.cycles.use_denoising = True; sc.cycles.device = 'CPU'; sc.view_settings.view_transform = 'AgX'; sc.render.image_settings.file_format = 'PNG'; n = 0
    for name in names:
        ob = bpy.data.objects[name]; ob.hide_render = False; lo, hi = np.array(ob.bound_box).min(0), np.array(ob.bound_box).max(0); c = (lo + hi) / 2; L = hi[1] - lo[1]
        for kind, (rx, ry) in (('side', (1000, 460)), ('back', (560, 460)), ('front', (760, 460))):
            sc.render.resolution_x, sc.render.resolution_y = rx, ry
            if kind == 'side': cam.data.type = 'ORTHO'; cam.data.ortho_scale = max(L * 1.06, (hi[2] - lo[2]) * 1.1 * rx / ry); cam.location = (-2, c[1], c[2] + .25); to = Vector(c)
            elif kind == 'back': cam.data.type = 'PERSP'; cam.data.angle = math.radians(46); cam.location = (-.20, lo[1] - .16 - L * .10, hi[2] + .10); to = Vector((0, c[1] * .6, c[2]))
            else: cam.data.type = 'PERSP'; cam.data.angle = math.radians(38); cam.location = (.62 * L + .18, hi[1] + .30 * L, c[2] + .30 * L); to = Vector(c)
            cam.rotation_euler = (to - cam.location).to_track_quat('-Z', 'Y').to_euler(); sc.render.filepath = out[:-4] + '_%02d_%s.png' % (n, kind); bpy.ops.render.render(write_still=True)
        ob.hide_render = True; n += 1
    print('SHEET', n, flush=True)


if __name__ == '__main__':
    a = sys.argv[sys.argv.index('--') + 1:]; pic = None; fast = '+fast' in a
    if '+sheet' in a: i = a.index('+sheet'); pic = a[i + 1]; del a[i:i + 2]
    a = [q for q in a if not q.startswith('+')]; res = {}
    for q in parts():
        if any(fnmatch.fnmatch(q, w) for w in a[1:]): res[q] = make(q, a[0], fast)
    if pic: sheet(res, pic)
