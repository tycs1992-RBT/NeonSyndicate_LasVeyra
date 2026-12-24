"""The twelve Artifacts and the Reliquary, the round hall at Hearthspire where they stand on show. Run inside Blender:
  blender -b --factory-startup -t 4 -P kit_relics.py -- <Resources/Look/Kit> <picture folder or -> [+fast] [+only=artifacts|hall] [+pics=row,dark,hall,court]
Files: relic_<n>.bytes (level 0 the body, level 1 the small charm with the moving part in place), relic_<n>_m.bytes (the
moving part, its pivot at the origin), relic_hall.bytes, relic_hall_inlay.bytes, relic_hall_lines.bytes (one slot for each
plinth), relic_hall_petal.bytes, relic_hall_ring.bytes.
Axes while modelling: x right (east), y depth (north, front = -y), z up. The numbers at the top mirror
Gameplay/Relics/Reliquary.Layout.cs and the table in ArtifactLook.Table.cs: change both together."""
import bpy, sys, os, math, struct, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import kitlib

NAMES = ("Kiln Heart", "Choir Lens", "Tide Knot", "Stormcage Key", "Rime Mirror", "Veil Compass", "Brannoch's Knuckle", "Horde Crown", "Reader's Eye", "Harvest Sickle", "Deepcoil Scale", "Keepbreaker Sigil")
FAMILY = (0, 3, 2, 1, 3, 2, 0, 2, 3, 0, 1, 1)   # ember, storm, void, glass as 0 to 3 (the same as the icons)
FAM = ('ember', 'storm', 'void', 'glass')
LIES = ("Said to burn in the\nCinderthroat Kiln, west\nin the Redspire.", "Said to hang in the\nHanging Choir, high\nover the canal.", "Said to lie in the\nTidegrave, south in\nthe Dune Sea.",
        "Said to wait on top of\nStormcage Spire, east\nin the Glasslight.", "Said to sleep in\nRimehollow, north in\nthe Rimewood.", "Said to turn in the\nVeilwell, on the\nSaltbrush Steppe.",
        "Said to go to the one\nwho wins six gold medals\nin the Proving Ring.", "Said to fall to the one\nwho breaks a great\nbreach.", "Said to open for the\none who has read all\nfourteen steles.",
        "Said to come to the\none who has cut forty\ncrystal nodes.", "Said to lie behind a\ncracked wall in the\nUnderheart.", "Said to be earned by\nthe one who holds\nfour keeps.")
# the moving part of each: pivot (x, y, z), axis, kind (spin: degrees a second, beat, sway: degrees to each side)
MOVE = ((( 0, 0, .150), (0, 0, 1), 'beat', 1.), ((0, 0, .235), (1, 0, 0), 'spin', 40.), ((0, 0, .150), (0, 0, 1), 'spin', 55.), ((0, 0, .262), (0, 0, 1), 'spin', 70.),
        ((0, 0, .215), (0, 0, 1), 'spin', 35.), ((0, .034, .176), (0, -.883, .469), 'spin', 50.), ((0, -.016, .092), (0, 1, 0), 'spin', 45.), ((0, 0, .215), (0, 0, 1), 'spin', 30.),
        ((0, 0, .190), (0, 0, 1), 'sway', 32.), ((.075, 0, .200), (0, 1, 0), 'spin', 38.), ((0, 0, 0), (0, 0, 1), 'spin', 24.), ((0, 0, .290), (0, 0, 1), 'spin', 28.))
UVM = .42   # one turn of the scratch picture in metres


# ---------------------------------------------------------------- small shapes: all give (points, faces)
def Mx(t=(0, 0, 0), r=(0, 0, 0), s=1.):
    a, b, c = [math.radians(v) for v in r]; ca, sa, cb, sb, cc, sc = math.cos(a), math.sin(a), math.cos(b), math.sin(b), math.cos(c), math.sin(c)
    X = np.array([[1, 0, 0], [0, ca, -sa], [0, sa, ca]]); Y = np.array([[cb, 0, sb], [0, 1, 0], [-sb, 0, cb]]); Z = np.array([[cc, -sc, 0], [sc, cc, 0], [0, 0, 1]])
    M = np.eye(4); M[:3, :3] = Z @ Y @ X @ np.diag(np.broadcast_to(np.asarray(s, float), (3,))); M[:3, 3] = t; return M
def xf(V, M): return np.asarray(V, float) @ M[:3, :3].T + M[:3, 3]
def tris(F):
    F = np.asarray(F, int); return np.concatenate([F[:, [0, 1, 2]], F[:, [0, 2, 3]]]) if F.shape[1] == 4 else F
def axes(d):
    d = np.array(d, float); d /= np.linalg.norm(d); u = np.cross(d, [0, 1, 0] if abs(d[1]) < .9 else [1, 0, 0]); u /= np.linalg.norm(u); return u, np.cross(d, u), d
def loft(R, closed=True, cap0=True, cap1=True, loop=False):
    """skin over rings of points (rings, points in a ring, 3)"""
    R = np.asarray(R, float); n, m = R.shape[:2]; V = list(R.reshape(-1, 3)); F = []
    for i in range(n if loop else n - 1):
        k = (i + 1) % n
        for j in range(m if closed else m - 1):
            l = (j + 1) % m; F += [(i * m + j, i * m + l, k * m + l), (i * m + j, k * m + l, k * m + j)]
    if closed and not loop:
        if cap0: V.append(R[0].mean(0)); F += [(len(V) - 1, (j + 1) % m, j) for j in range(m)]
        if cap1: V.append(R[-1].mean(0)); F += [(len(V) - 1, (n - 1) * m + j, (n - 1) * m + (j + 1) % m) for j in range(m)]
    return np.array(V), np.array(F)
def frames(P, loop=False):
    P = np.asarray(P, float); T = (np.roll(P, -1, 0) - np.roll(P, 1, 0)) if loop else np.gradient(P, axis=0); T /= np.linalg.norm(T, axis=1, keepdims=True) + 1e-12
    up = np.array([0, 0, 1.]) if abs(T[0, 2]) < .9 else np.array([1., 0, 0]); A = []
    for t in T: up = up - t * (up @ t); up /= np.linalg.norm(up) + 1e-12; A.append(up.copy())
    A = np.array(A); return T, A, np.cross(T, A)
def tube(P, rad, seg=6, loop=False, caps=True, twist=0., flat=1.):
    """a pipe along a path; flat squeezes its section along the second axis (a blade)"""
    P = np.asarray(P, float); n = len(P); rad = np.broadcast_to(np.asarray(rad, float), (n,)); T, A, B = frames(P, loop); a = np.arange(seg) * 2 * math.pi / seg + twist
    R = P[:, None] + rad[:, None, None] * (np.cos(a)[None, :, None] * A[:, None] + flat * np.sin(a)[None, :, None] * B[:, None]); return loft(R, True, caps, caps, loop)
def torus(R, r, nR=16, nr=5, sx=1., sy=1.):
    a = np.arange(nR) * 2 * math.pi / nR; return tube(np.stack([R * sx * np.cos(a), R * sy * np.sin(a), 0 * a], 1), r, nr, loop=True)
def lathe(prof, seg=12, caps=True, a0=0., a1=360.):
    p = np.asarray(prof, float); full = a1 - a0 >= 359.9; a = np.radians(a0 + np.arange(seg if full else seg + 1) * (a1 - a0) / seg)
    R = np.stack([p[:, :1] * np.cos(a)[None], p[:, :1] * np.sin(a)[None], np.repeat(p[:, 1:2], len(a), 1)], 2); return loft(R, full, caps and p[0, 0] > 1e-6, caps and p[-1, 0] > 1e-6)
def sphere(r, nu=10, nv=6, s=(1, 1, 1)):
    V, F = lathe([(r * math.sin(t), -r * math.cos(t)) for t in np.linspace(0, math.pi, nv + 1)], nu); return V * np.array(s, float), F
def gem(r, up, dn, sides=6): return lathe([(0, -dn), (r, 0), (0, up)], sides)
def shard(p, d, r, h, sides=5, tip=.3, foot=.7, rnd=0.):
    """a crystal point: flat sides and a pointed end"""
    u, w, d = axes(d); a = np.arange(sides) * 2 * math.pi / sides + rnd * 6; rr = r * (1 + .18 * np.sin(a * 2.3 + rnd * 9)); C = (np.cos(a) * rr)[:, None] * u + (np.sin(a) * rr)[:, None] * w; p = np.array(p, float)
    V, F = loft(np.array([p + C * foot, p + C + d * h * (1 - tip)]), True, True, False); V = np.concatenate([V, [p + d * h]]); c = len(V) - 1
    return V, np.concatenate([F, [(sides + j, sides + (j + 1) % sides, c) for j in range(sides)]])
def box(lo, hi):
    lo = np.array(lo, float); hi = np.array(hi, float); return loft(np.array([[(lo[0], lo[1], z), (hi[0], lo[1], z), (hi[0], hi[1], z), (lo[0], hi[1], z)] for z in (lo[2], hi[2])]))
def cbox(lo, hi, c):
    """a box with its top and bottom edges cut"""
    lo = np.array(lo, float); hi = np.array(hi, float); R = []
    for z, e in ((lo[2], c), (lo[2] + c, 0), (hi[2] - c, 0), (hi[2], c)): R.append([(lo[0] + e, lo[1] + e, z), (hi[0] - e, lo[1] + e, z), (hi[0] - e, hi[1] - e, z), (lo[0] + e, hi[1] - e, z)])
    return loft(np.array(R))
def plate(poly, y0, y1):
    """a flat outline in x and z, as thick as y0 to y1 (the outline must be seen whole from its middle)"""
    p = np.asarray(poly, float); return loft(np.array([[(x, y, z) for x, z in p] for y in (y0, y1)]))
def join(*parts):
    V = []; F = []; n = 0
    for v, f in parts: V.append(np.asarray(v, float)); F.append(tris(f) + n); n += len(v)
    return np.concatenate(V), np.concatenate(F)
def moved(VF, M): return xf(VF[0], M), VF[1]


def put(k, VF, slot, M=None, smooth=True, rnd=None, to=None):
    """adds one piece: turns its faces outwards (or towards `to`), gives every face its own corners with a picture
    position taken from its flattest side, and keeps round pieces smooth"""
    V, F = VF; V = np.asarray(V, float); F = tris(F)
    if M is not None: V = xf(V, M)
    e = np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]]); ok = np.linalg.norm(e, axis=1) > 1e-13; F = F[ok]; e = e[ok]
    if len(F) == 0: return
    if isinstance(to, str): wrong = ((V[F].mean(1) * [1, 1, 0] * e).sum() < 0) == (to == 'out')
    else: wrong = (e @ np.asarray(to, float)).sum() < 0 if to is not None else ((V[F[:, 0]] - V[np.unique(F)].mean(0)) * e).sum() < 0
    if wrong: F = F[:, ::-1]; e = -e
    fn = e / np.linalg.norm(e, axis=1, keepdims=True)
    if smooth:
        _, inv = np.unique(np.round(V * 20000).astype(np.int64), axis=0, return_inverse=True); inv = inv.ravel(); vn = np.zeros((inv.max() + 1, 3))
        for q in range(3): np.add.at(vn, inv[F[:, q]], e)
        vn /= np.maximum(np.linalg.norm(vn, axis=1, keepdims=True), 1e-12); N = vn[inv[F]]; N = np.where(((N * fn[:, None]).sum(2) < .4)[..., None], fn[:, None], N)
    else: N = np.repeat(fn[:, None], 3, 1)
    P = V[F]; o = np.array([[1, 2], [0, 2], [0, 1]])[np.abs(fn).argmax(1)]; i = np.arange(len(F))[:, None]
    uv = np.stack([P[i, np.arange(3)[None], o[:, :1]], P[i, np.arange(3)[None], o[:, 1:]]], 2).reshape(-1, 2) / UVM
    k.add(P.reshape(-1, 3), np.arange(len(F) * 3).reshape(-1, 3), k.rng.random() if rnd is None else rnd, smooth, slot, uv=uv, nrm=N.reshape(-1, 3))


class Ctx:
    """what an Artifact is drawn into: the body, the moving part, or the small charm that holds both"""
    def __init__(s, k, want, pivot): s.k = k; s.lo = k.lod > 0; s.want = want; s.pivot = Mx(pivot); s.g = k.rng
    def S(s, VF, slot, M=None, smooth=True, to=None):
        if s.want == 'body': put(s.k, VF, slot, M, smooth, to=to)
    def Mv(s, VF, slot, M=None, smooth=True, to=None):
        if s.want == 'move': put(s.k, VF, slot, M, smooth, to=to)
        elif s.lo: put(s.k, VF, slot, s.pivot if M is None else s.pivot @ M, smooth, to=to)
    def n(s, hi, lo): return lo if s.lo else hi


# ---------------------------------------------------------------- the twelve
def a0(c):
    """Kiln Heart: a heart of slag stone split by a glowing crack, held by three iron hoops, a kiln stack on top"""
    nu, nv = c.n(14, 8), c.n(9, 5); cz = .150
    def half(side):
        V, F = sphere(.1, nu, nv, (1., .74, 1.12)); z = V[:, 2] / .112; up = np.clip(z, 0, 1); dn = np.clip(-z, 0, 1)
        V[:, 0] += np.sign(V[:, 0]) * .022 * up; V[:, 2] -= .050 * np.exp(-(V[:, 0] / .034) ** 2) * up ** 1.5; V[:, :2] *= (1 - .62 * dn ** 1.4)[:, None]; V[:, 2] -= .030 * dn ** 2
        V += (kitlib.fbm(V * 9 + 3.1, 2.2, 2) * .006)[:, None] * V / .1
        cut = .014 * (2 * np.abs((V[:, 2] * 9.5 + .25) % 1 - .5) - .5) + .012 * V[:, 2] / .1
        V[:, 0] = np.maximum(V[:, 0], cut + .008) if side > 0 else np.minimum(V[:, 0], cut - .008); return V + [0, 0, cz], F
    for side in (1, -1): c.S(half(side), 'stone', smooth=False)
    for i, (z, r) in enumerate(((.105, .078), (.158, .104), (.208, .100))[:c.n(3, 2)]):
        c.S(torus(r, .0075, c.n(18, 8), c.n(5, 3), 1., .76), 'iron', Mx((0, 0, z), (0, (4, -3, 5)[i], 0)))
        if not c.lo:
            for a in (35, 145, 215, 325): c.S(gem(.008, .006, .002, 6), 'gild', Mx((r * 1.06 * math.cos(math.radians(a)), r * .80 * math.sin(math.radians(a)), z), (90 if math.sin(math.radians(a)) < 0 else -90, 0, 0)), False)
    # the stack and its three tongues of fire
    c.S(lathe([(.020, 0), (.026, .008), (.022, .016), (.019, .050), (.025, .056), (.025, .064), (.014, .066)], c.n(8, 5)), 'iron', Mx((.046, 0, .238), (0, 14, 0)))
    for i in range(c.n(3, 1)): c.S(shard((.060 + .010 * (i - 1), .008 * (i - 1), .296), (.25 + .25 * (i - 1), .2 * (i - 1), 1), .010 - .002 * abs(i - 1), .050 - .014 * abs(i - 1), 5, .6, .7, .3 * i), 'crystal', smooth=False)
    # three feet under the point
    if not c.lo:
        c.S(torus(.036, .006, 12, 4), 'iron', Mx((0, 0, .030)))
        for i in range(3): a = i * 2.094 + .5; c.S(tube([(.034 * math.cos(a), .034 * math.sin(a), .030), (.052 * math.cos(a), .052 * math.sin(a), .012), (.058 * math.cos(a), .058 * math.sin(a), 0)], [.006, .005, .007], 5), 'iron')
    # the heart inside the crack beats
    c.Mv(gem(.060, .100, .085, c.n(6, 4)), 'crystal', Mx(s=(.30, 1.30, 1.)), False)
    if not c.lo:
        for i in range(4): c.Mv(shard((0, (-.058, .058, -.03, .03)[i], (.02, -.01, .085, .08)[i]), ((.2, -.2, .1, -.1)[i], (-1, 1, -.3, .3)[i], (.2, .1, 1, 1)[i]), .012, .034, 4, .5, .8, .2 * i), 'crystal', smooth=False)


def a1(c):
    """Choir Lens: a cut lens that tumbles in a golden fork on the foot of a bell"""
    cz = .235; R = .100
    c.S(lathe([(.086, 0), (.090, .006), (.084, .012), (.066, .022), (.046, .046), (.032, .078), (.022, .104), (.028, .112), (.028, .120), (.014, .132)] if not c.lo else [(.088, 0), (.066, .022), (.032, .078), (.016, .132)], c.n(16, 7)), 'gild')
    if not c.lo:
        c.S(torus(.070, .004, 16, 4), 'bone', Mx((0, 0, .021))); c.S(torus(.036, .0035, 12, 4), 'bone', Mx((0, 0, .072)))
        for i in range(3):    # three small bells of the choir hang under the fork
            x = (-.058, 0, .058)[i]; z = cz - math.sqrt(max(0, .1 ** 2 - x ** 2)) - .012
            if i == 1: continue
            c.S(lathe([(.014, -.030), (.015, -.026), (.010, -.014), (.006, -.004), (.002, 0)], 7), 'bone', Mx((x, 0, z)))
    a = np.linspace(math.pi, 2 * math.pi, c.n(15, 6)); c.S(tube(np.stack([R * np.cos(a), 0 * a, cz + R * np.sin(a)], 1), .0085, c.n(6, 4)), 'gild')
    for s in (-1, 1): c.S(gem(.013, .012, .012, c.n(6, 4)), 'gild', Mx((s * R, 0, cz), (0, 90, 0)), False)
    # the lens and its ring turn on the two pins
    prof = [(0, -.024), (.036, -.020), (.066, -.010), (.080, 0), (.066, .010), (.036, .020), (0, .024)] if not c.lo else [(0, -.022), (.080, 0), (0, .022)]
    c.Mv(lathe(prof, c.n(12, 7)), 'crystal', Mx(r=(90, 0, 0)), False)
    c.Mv(torus(.084, .0075, c.n(20, 8), c.n(5, 3)), 'gild', Mx(r=(90, 0, 0)))
    if not c.lo:
        for i in range(8): a = i * math.pi / 4 + .39; c.Mv(gem(.006, .005, .002, 5), 'bone', Mx((.084 * math.cos(a), -.0075, .084 * math.sin(a)), (90, 0, 0)), False)


def a2(c):
    """Tide Knot: three rings of black stone tied into each other, shards falling in towards a dark heart"""
    T = Mx((0, 0, .150)) @ _diag()
    n = c.n(22, 9); a = np.arange(n) * 2 * math.pi / n; A, B = .132, .074
    for i in range(3):
        P = np.zeros((n, 3)); P[:, i] = A * np.cos(a); P[:, (i + 1) % 3] = B * np.sin(a)
        c.S(tube(P, .0125, c.n(6, 3), loop=True), 'stone', T)
        if not c.lo:
            for t in (.9, 2.25, 4.0, 5.4):    # gold wire wound round the stone
                q = np.zeros((3, 3)); tt = t + np.array([-.07, 0, .07]); q[:, i] = A * np.cos(tt); q[:, (i + 1) % 3] = B * np.sin(tt); c.S(tube(q, .0162, 6, caps=True), 'gild', T)
    c.S(gem(.024, .034, .034, c.n(6, 4)), 'crystal', Mx((0, 0, .150)), False)
    for i in range(c.n(7, 3)):
        t = i * 2.39 + .4; r = .058 - .0045 * i; z = .020 * math.sin(i * 1.7)
        c.Mv(shard((r * math.cos(t), r * math.sin(t), z), (-math.sin(t) - .5 * math.cos(t), math.cos(t) - .5 * math.sin(t), .3 * math.sin(i)), .0065 - .0004 * i, .026 - .0018 * i, 4, .5, .5, .13 * i), 'crystal', smooth=False)
def _diag():
    """turns the long diagonal of space upright, so the three rings stand like a knot and not like a cross"""
    z = np.array([1., 1., 1.]) / math.sqrt(3); x = np.array([1., -1., 0]) / math.sqrt(2); y = np.cross(z, x); M = np.eye(4); M[:3, :3] = np.stack([x, y, z]); return M


def a3(c):
    """Stormcage Key: a key whose bow is a cage with a storm in it and whose bit is three bolts"""
    cz, R = .262, .060
    for i in range(c.n(6, 4)):
        t = i * math.pi / c.n(6, 4); a = np.linspace(-math.pi / 2, math.pi / 2, c.n(9, 4)); P = np.stack([R * np.cos(a) * math.cos(t), R * np.cos(a) * math.sin(t), cz + R * np.sin(a)], 1)
        c.S(tube(np.concatenate([P, (P * [-1, -1, 1])[::-1][1:-1]]), .0042, c.n(4, 3), loop=True), 'iron')
    c.S(torus(R + .002, .0068, c.n(18, 8), c.n(5, 3)), 'gild', Mx((0, 0, cz)))
    if not c.lo:
        for z in (-.034, .034): c.S(torus(math.sqrt(R * R - z * z) + .001, .0042, 14, 4), 'iron', Mx((0, 0, cz + z)))
        c.S(lathe([(.010, 0), (.012, .004), (.005, .012), (.003, .040), (0, .058)], 6), 'gild', Mx((0, 0, cz + R)))
    c.S(lathe([(.012, .030), (.0105, .040), (.0105, .180), (.016, .186), (.016, .196), (.010, .202)] if not c.lo else [(.011, .030), (.011, .202)], c.n(8, 5)), 'iron', smooth=False)
    if not c.lo:
        for z in (.150, .118): c.S(lathe([(.011, 0), (.017, .003), (.017, .009), (.011, .012)], 8), 'gild', Mx((0, 0, z)))
    c.S(lathe([(0, .016), (.016, .022), (.018, .030), (.012, .034)], c.n(8, 5)), 'gild')
    for i, (z, l) in enumerate(((.040, .082), (.068, .062), (.096, .046))):    # the bit: three bolts, as the blow leaps to three
        poly = [(0, -.009), (l * .42, -.011), (l * .36, -.001), (l, -.004), (l * .52, .011), (l * .60, .002), (0, .009)]
        c.S(plate([(x + .008, zz + z) for x, zz in poly], -.006, .006), 'gild', smooth=False)
    for i in range(c.n(6, 3)):    # the storm in the cage turns
        t = i * 2.2; e = (-.6, .5, .1, .8, -.3, -.8)[i]; d = (math.cos(t) * math.sqrt(1 - e * e), math.sin(t) * math.sqrt(1 - e * e), e)
        c.Mv(shard((0, 0, 0), d, .0075, .046 - .004 * (i % 3), 5, .35, .55, .17 * i), 'crystal', smooth=False)
        if not c.lo: p = np.array(d) * .026; c.Mv(shard(p, (d[1] + .4 * d[0], -d[0] + .4 * d[1], d[2] + .5), .004, .020, 4, .4, .6, .1 * i), 'crystal', smooth=False)
    c.Mv(gem(.012, .016, .016, 5), 'crystal', None, False)


def a4(c):
    """Rime Mirror: a hand mirror of bone whose glass grows a crown of frost; motes of ice circle it"""
    cz = .215; rx, rz = .074, .094
    c.S(lathe([(0, -.007), (.90, -.007), (1., 0), (.90, .005), (0, .005)], c.n(16, 8)), 'crystal', Mx((0, 0, cz), (90, 0, 0)) @ Mx(s=(rx, rz, 1)), False)
    a = np.arange(c.n(22, 9)) * 2 * math.pi / c.n(22, 9); c.S(tube(np.stack([(rx + .008) * np.cos(a), 0 * a, cz + (rz + .008) * np.sin(a)], 1), .013, c.n(6, 4), loop=True), 'bone')
    if not c.lo: c.S(tube(np.stack([(rx - .002) * np.cos(a), 0 * a - .011, cz + (rz - .002) * np.sin(a)], 1), .0042, 4, loop=True), 'gild')
    c.S(lathe([(.010, 0), (.016, .004), (.016, .012), (.009, .020), (.012, .050), (.013, .074), (.009, .096), (.014, .102), (.014, .110), (.010, .118)] if not c.lo else [(.014, 0), (.010, .020), (.013, .074), (.010, .118)], c.n(8, 5)), 'bone')
    if not c.lo:
        c.S(lathe([(.0145, .098), (.018, .101), (.018, .110), (.0145, .113)], 8), 'gild'); c.S(lathe([(.012, -.010), (.017, -.004), (.017, .004), (.012, .009)], 8), 'gild'); c.S(gem(.010, .004, .012, 6), 'gild', Mx((0, 0, -.010)), False)
    for i in range(c.n(9, 4)):    # the frost crown
        t = math.radians(90 + (i - (c.n(9, 4) - 1) / 2) * c.n(21, 40)); h = (.034, .052, .040, .066, .086, .060, .044, .056, .030)[i * c.n(1, 2)]
        p = ((rx + .014) * math.cos(t), 0, cz + (rz + .014) * math.sin(t)); c.S(shard(p, (math.cos(t), .12 * ((i % 3) - 1), math.sin(t) * 1.25), .011, h, 6, .22, .8, .11 * i), 'crystal', smooth=False)
        if not c.lo and i % 2: c.S(shard(p, (math.cos(t) + .5, -.6, math.sin(t)), .006, h * .45, 5, .3, .8, .07 * i), 'crystal', smooth=False)
    for i in range(c.n(7, 3)):
        t = i * 2 * math.pi / c.n(7, 3); z = .030 * math.sin(i * 2.1); c.Mv(shard((.122 * math.cos(t), .122 * math.sin(t), z - .012), (.2 * math.cos(t), .2 * math.sin(t), 1), .0055, .030 - .004 * (i % 2), 6, .3, .3, .1 * i), 'crystal', smooth=False)


def a5(c):
    """Veil Compass: a tilted ring of gold over a ring of standing stones, its needle a star of the four families"""
    c.S(lathe([(.094, 0), (.098, .005), (.092, .014), (.084, .018), (0, .018)] if not c.lo else [(.096, 0), (.086, .018), (0, .018)], c.n(16, 8)), 'bone')
    for i in range(c.n(8, 4)):
        a = i * 2 * math.pi / c.n(8, 4) + .39; h = .046 + .012 * ((i * 5) % 3)
        c.S(cbox((-.010, -.007, 0), (.010, .007, h), .003), 'bone', Mx((.076 * math.cos(a), .076 * math.sin(a), .016), (0, 4, math.degrees(a) + 90)), False)
    tilt = Mx((0, .034, .176), (62, 0, 0))
    c.S(torus(.106, .0085, c.n(24, 10), c.n(5, 3)), 'gild', tilt)
    if not c.lo:
        c.S(torus(.092, .0030, 20, 3), 'gild', tilt)
        for i in range(8): a = i * math.pi / 4; c.S(gem(.0075 if i % 2 == 0 else .005, .008, .008, 4), 'gild', tilt @ Mx((.106 * math.cos(a), .106 * math.sin(a), 0), (0, 0, math.degrees(a))), False)
    c.S(tube([(0, 0, .016), (0, .020, .060), (0, .068, .088)], [.011, .008, .007], c.n(6, 4)), 'gild')
    for s in (-1, 1): c.S(tube([(0, .068, .088), (s * .060, .074, .096), (s * .096, .050, .146)], [.006, .006, .005], c.n(5, 3)), 'gild')
    for i in range(4):    # the needle: ember up, storm right... each arm a cut stone
        l = (.090, .064, .064, .064)[i]; V = np.array([(0, 0, .011), (l, 0, 0), (0, .017, 0), (0, -.017, 0), (0, 0, -.011), (.012, 0, 0)]); F = [(0, 2, 1), (0, 1, 3), (4, 1, 2), (4, 3, 1)]
        c.Mv((V, F), 'c_' + FAM[i], Mx(r=(62, 0, 0)) @ Mx(r=(0, 0, 90 - 90 * i)) @ Mx((.010, 0, 0)), False)
    c.Mv(lathe([(0, -.013), (.017, -.011), (.021, 0), (.017, .011), (0, .013)], c.n(8, 5)), 'gild', Mx(r=(62, 0, 0)))


def a6(c):
    """Brannoch's Knuckle: a champion's knuckle iron with six gold medals and a gem in a turning ring"""
    for i in range(4):
        x = -.090 + .060 * i; c.S(torus(.0275, .0095, c.n(14, 6), c.n(5, 3)), 'iron', Mx((x, 0, .152), (90, 0, 0)))
        c.S(lathe([(.016, 0), (.018, .004), (.010, .014), (0, .020)] if not c.lo else [(.017, 0), (0, .020)], 4), 'gild', Mx((x, 0, .186), (0, 0, 45)), False)
    c.S(box((-.118, -.010, .068), (.118, .010, .120)) if c.lo else cbox((-.118, -.010, .068), (.118, .010, .120), .004), 'iron', smooth=False)
    P = [(-.120, 0, .094), (-.136, 0, .070), (-.128, 0, .042), (-.090, 0, .036), (.090, 0, .036), (.128, 0, .042), (.136, 0, .070), (.120, 0, .094)]
    c.S(tube(P, .0105, c.n(6, 4)), 'iron')
    m = c.n(11, 5); g = [(-.086 + .172 / (m - 1) * i, 0, .036) for i in range(m)]; c.S(tube(g, [.018 + .0022 * (i % 2) for i in range(m)], c.n(8, 5), caps=False), 'bone')
    if not c.lo:
        for s in (-1, 1):
            for i in range(3):    # six medals
                for y in (-.010, .010): c.S(lathe([(.0095, 0), (.0095, .003), (.006, .005), (0, .005)], 8), 'gild', Mx((s * (.058 + .024 * i), y, .096), (90 if y < 0 else -90, 0, 0)))
    for y in (-1, 1): c.S(gem(.019, .016, .004, c.n(8, 5)), 'crystal', Mx((0, y * .010, .092), (90 * y, 0, 0)), False)
    c.Mv(torus(.027, .0045, c.n(16, 8), c.n(4, 3)), 'gild', Mx(r=(90, 0, 0)))
    for i in range(c.n(8, 0)): a = i * 2 * math.pi / 8; c.Mv(box((-.004, -.004, 0), (.004, .004, .009)), 'gild', Mx((.030 * math.cos(a), 0, .030 * math.sin(a)), (0, 90 - math.degrees(a), 0)), False)


def a7(c):
    """Horde Crown: an iron band with ten fangs of bone, each taller than the last; shards circle over it"""
    c.S(lathe([(.086, .040), (.097, .040), (.100, .046), (.096, .062), (.100, .078), (.097, .086), (.088, .086), (.086, .040)] if not c.lo else [(.086, .040), (.099, .040), (.099, .086), (.086, .086), (.086, .040)], c.n(18, 8)), 'iron')
    n = 10
    for i in range(c.n(n, 5)):
        j = i * c.n(1, 2); a = math.radians(-90 + 18 + 36 * j); h = .050 + .0125 * j; d = np.array([math.cos(a), math.sin(a), 0])
        P = [d * .092 + [0, 0, .080], d * .100 + [0, 0, .080 + h * .40], d * .096 + [0, 0, .080 + h * .78], d * .078 + [0, 0, .080 + h]]
        c.S(tube(P, [.0125, .0105, .0065, .0008], c.n(5, 3)), 'bone')
        if not c.lo: c.S(lathe([(.014, 0), (.016, .004), (.012, .009)], 6), 'iron', Mx(tuple(d * .092 + [0, 0, .078])))
    for i in range(c.n(5, 1)):
        a = math.radians(-90 + 72 * i); r = .019 if i == 0 else .0085
        c.S(gem(r, r * .8, .003, 6), 'crystal', Mx((.099 * math.cos(a), .099 * math.sin(a), .063), (0, 90, math.degrees(a))), False)
    for i in range(c.n(8, 3)):
        t = i * 2 * math.pi / c.n(8, 3); z = .012 * math.sin(i * 2.4); c.Mv(shard((.070 * math.cos(t), .070 * math.sin(t), z), (-math.sin(t), math.cos(t), .35), .0075, .034 - .005 * (i % 3), 4, .45, .45, .1 * i), 'crystal', smooth=False)


def a8(c):
    """Reader's Eye: a golden eye with a glass ball that looks about, over an open book of stone"""
    c.S(cbox((-.040, -.030, 0), (.040, .030, .050), .006), 'stone', smooth=False)
    for s in (-1, 1):
        M = Mx((0, 0, .050), (-16, -s * 11, 0)); c.S(cbox((0, -.074, 0) if s > 0 else (-.122, -.074, 0), (.122, .074, .020) if s > 0 else (0, .074, .020), .003), 'stone', M, False)
        if not c.lo:
            for i in range(5): c.S(box((s * .016, -.052 + .024 * i, .020), (s * (.104 - .012 * (i % 2)), -.046 + .024 * i, .0215)), 'gild', M, False)
    c.S(tube([(0, -.074, .030), (0, .074, .072)], .007, c.n(6, 4)), 'gild')
    cz = .190; x = np.linspace(-.092, .092, c.n(11, 5)); u = 1 - (x / .092) ** 2
    c.S(tube(np.stack([x, 0 * x, cz + .052 * u], 1), .0072, c.n(5, 3)), 'gild'); c.S(tube(np.stack([x, 0 * x, cz - .040 * u], 1), .0072, c.n(5, 3)), 'gild')
    c.S(tube([(0, .030, .084), (0, .008, .124), (0, 0, cz - .040)], [.008, .006, .006], c.n(5, 3)), 'gild')
    if not c.lo:
        for i in range(5): xx = -.060 + .030 * i; z = cz + .052 * (1 - (xx / .092) ** 2); c.S(shard((xx, 0, z), (xx * 4, 0, 1), .0045, .026 + .010 * (2 - abs(i - 2)), 4, .7, 1.), 'gild', smooth=False)
        for s in (-1, 1): c.S(gem(.009, .012, .012, 4), 'gild', Mx((s * .094, 0, cz), (0, 90, 0)), False)
    c.Mv(sphere(.036, c.n(10, 6), c.n(6, 4)), 'crystal', None, False)
    c.Mv(lathe([(.0155, 0), (.0185, .003), (.0155, .006)], c.n(10, 6)), 'gild', Mx((0, -.0335, 0), (90, 0, 0)))
    c.Mv(lathe([(0, 0), (.0150, .002), (0, .008)], c.n(8, 5)), 'iron', Mx((0, -.0340, 0), (90, 0, 0)), False)


def a9(c):
    """Harvest Sickle: a golden crescent with crystal growing along its edge, cut crystals circling in its hollow"""
    C = np.array([.075, 0, .200]); R = .108
    c.S(lathe([(.012, 0), (.017, .005), (.017, .014), (.010, .022), (.0135, .056), (.014, .084), (.010, .104), (.015, .110), (.015, .122), (.009, .128)] if not c.lo else [(.016, 0), (.010, .022), (.014, .084), (.010, .128)], c.n(8, 5)), 'bone')
    if not c.lo: c.S(lathe([(.0155, .106), (.019, .109), (.019, .120), (.0155, .123)], 8), 'gild'); c.S(lathe([(.0175, .003), (.020, .006), (.020, .013), (.0175, .016)], 8), 'iron')
    n = c.n(15, 7); t = np.linspace(0, 1, n); th = np.radians(202 - 250 * t); wid = .034 * np.sin(np.pi * np.clip(t * 1.04 + .09, 0, 1)) ** .7 * (1 - t ** 5); R0 = []
    for i in range(n):
        d = np.array([math.cos(th[i]), 0, math.sin(th[i])]); p = C + d * R; R0.append([p - d * wid[i], p - d * wid[i] * .35 + [0, .0055, 0], p, p - d * wid[i] * .35 - [0, .0055, 0]])
    c.S(loft(np.array(R0)), 'gild', smooth=False)
    c.S(tube([(0, 0, .124), (-.012, 0, .146), tuple(C + R * np.array([math.cos(math.radians(202)), 0, math.sin(math.radians(202))]) - [-.010, 0, 0])], [.010, .009, .007], c.n(6, 4)), 'gild')
    for i in range(c.n(10, 4)):    # the edge is grown crystal, like teeth
        tt = .12 + .78 * i / (c.n(10, 4) - 1); a = math.radians(202 - 250 * tt); d = np.array([math.cos(a), 0, math.sin(a)]); w = .034 * math.sin(math.pi * min(1, tt * 1.04 + .09)) ** .7 * (1 - tt ** 5)
        c.S(shard(C + d * (R - w + .004), -d + [.25 * math.sin(a), .15 * ((i % 3) - 1), -.25 * math.cos(a)], .0062, .018 + .008 * ((i * 3) % 4) / 3, 5, .45, .9, .09 * i), 'crystal', smooth=False)
    for i in range(c.n(6, 3)):
        t2 = i * 2 * math.pi / c.n(6, 3); r = .030 + .008 * (i % 2); c.Mv(shard((r * math.cos(t2), .010 * math.sin(i * 1.9), r * math.sin(t2)), (math.cos(t2 + 1.2), .4, math.sin(t2 + 1.2)), .0065, .024 + .006 * (i % 3), 5, .4, .4, .1 * i), 'crystal', smooth=False)


def a10(c):
    """Deepcoil Scale: one scale of a great beast with a storm set in it; a golden coil turns round its root"""
    nu, nv = c.n(8, 4), c.n(12, 5); z0, z1 = .040, .325; G = []
    for j in range(nv + 1):
        v = j / nv; w = .104 * min(1., (v / .5) ** .8) * math.sqrt(max(0., 1 - max(0., (v - .5) / .5) ** 2)); row = []
        for i in range(nu + 1):
            u = 2 * i / nu - 1; step = ((v * 6.0) % 1.) * .006; row.append((u * w, -.034 * (1 - u * u) * (.35 + .65 * math.sin(math.pi * min(1, v * 1.1))) - .010 * (1 - abs(u)) - step, z0 + (z1 - z0) * v))
        G.append(row)
    G = np.array(G); c.S(loft(G, False), 'iron', None, False, to=(0, -1, 0)); B = G.copy(); B[..., 1] = B[..., 1] * .55 + .012; c.S(loft(B, False), 'iron', None, False, to=(0, 1, 0))
    edge = np.concatenate([G[:, 0], G[-1, 1:-1], G[::-1, -1]]); c.S(tube(edge + [0, .004, 0], .0058, c.n(5, 3), caps=True), 'gild')
    for y in (-1, 1):
        M = Mx((0, -.046 if y < 0 else .0, .205), (90 * y, 0, 0)); c.S(gem(.022, .017, .004, c.n(8, 5)), 'crystal', M, False)
        if not c.lo: c.S(torus(.024, .0048, 14, 4), 'gild', M)
    n = c.n(34, 12); t = np.linspace(0, 1, n); a = t * 2 * math.pi * 1.6 + 1.0; r = .112 - .028 * t
    c.Mv(tube(np.stack([r * np.cos(a), r * np.sin(a), .010 + .108 * t ** 1.15], 1), .0125 * np.sin(np.pi * np.clip(.12 + .88 * (1 - t), 0, 1)) ** .6 + .002, c.n(6, 3)), 'gild')
    if not c.lo:
        for i in range(9): tt = .06 + .10 * i; aa = tt * 2 * math.pi * 1.6 + 1.0; rr = .112 - .028 * tt; c.Mv(shard((rr * math.cos(aa), rr * math.sin(aa), .014 + .108 * tt ** 1.15), (.5 * math.cos(aa), .5 * math.sin(aa), 1), .0048, .020, 4, .6, 1., .1 * i), 'crystal', smooth=False)


def a11(c):
    """Keepbreaker Sigil: a keep on an iron seal, split from top to bottom by a bolt; its broken stones drift above"""
    c.S(lathe([(.060, 0), (.092, .002), (.096, .010), (.090, .026), (.070, .034), (0, .034)] if not c.lo else [(.092, 0), (.090, .026), (0, .034)], c.n(16, 8)), 'iron')
    if not c.lo: c.S(torus(.090, .0052, 18, 4), 'gild', Mx((0, 0, .027)))
    lv = c.n(5, 3); zs = np.linspace(.034, .236, lv + 1); cx = [(.013, -.011, .015, -.008, .012)[i * c.n(1, 2) % 5] for i in range(lv)]
    for i in range(lv):
        for s in (1, -1):
            lo = (cx[i] + .0075, -.046, zs[i] + .001) if s > 0 else (-.050, -.046, zs[i] + .001); hi = (.050, .046, zs[i + 1] - .001) if s > 0 else (cx[i] - .0075, .046, zs[i + 1] - .001)
            c.S(box(lo, hi) if c.lo else cbox(lo, hi, .003), 'stone', Mx((s * .004 * i, 0, 0), (0, s * 1.5 * i, 0)), False)
    for sx in (-1, 1):
        for sy in (-1, 1): c.S((box((sx * .054 - .013, sy * .050 - .013, .236), (sx * .054 + .013, sy * .050 + .013, .270)) if c.lo else cbox((sx * .054 - .013, sy * .050 - .013, .236), (sx * .054 + .013, sy * .050 + .013, .270), .003)), 'stone', Mx((sx * .016, 0, 0), (0, sx * 6, 0)), False)
    P = [(cx[min(i, lv - 1)] * (1 if i < lv else (-1.2, .8)[i - lv]), 0, z) for i, z in enumerate(list((zs[:-1] + zs[1:]) / 2) + [.268, .338])]; P = [(cx[0], 0, .034)] + P
    c.S(tube(P, [.0058] * (len(P) - 1) + [.001], 4, twist=math.pi / 4, flat=6.5), 'crystal', smooth=False)
    for i in range(c.n(7, 3)):
        t = i * 2 * math.pi / c.n(7, 3) + .3; z = .012 * math.sin(i * 2.2)
        if i % 2 == 0: c.Mv(box((-.010, -.008, -.008), (.010, .008, .008)) if c.lo else cbox((-.010, -.008, -.008), (.010, .008, .008), .0025), 'stone', Mx((.074 * math.cos(t), .074 * math.sin(t), z), (25 * i, 40 * i, 60 * i)), False)
        else: c.Mv(shard((.066 * math.cos(t), .066 * math.sin(t), z - .012), (.3 * math.cos(t), .3 * math.sin(t), 1), .0055, .030, 4, .4, .4, .1 * i), 'crystal', smooth=False)


ART = (a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11)


def artifacts(out, fast):
    """bakes the twenty four Artifact files and prints the table for ArtifactLook.Table.cs"""
    res = {}; rows = []
    for i, fn in enumerate(ART):
        piv = MOVE[i][0]
        body = kitlib.make('relic_%d' % i, lambda k, fn=fn, piv=piv: fn(Ctx(k, 'body', piv)), out, seed=70 + i, lods=2, ao=.09, samples=8 if fast else 20, ground=False)
        move = kitlib.make('relic_%d_m' % i, lambda k, fn=fn, piv=piv: fn(Ctx(k, 'move', piv)), out, seed=90 + i, lods=1, ao=.06, samples=8 if fast else 16, ground=False)
        res[i] = (body, move); A = np.concatenate([body[0][0], move[0][0] + np.array(piv)]); lo, hi = A.min(0), A.max(0)
        if MOVE[i][2] == 'spin':   # a turning part sweeps a circle: the box has to hold all of it
            ax = np.array(MOVE[i][1], float); ax /= np.linalg.norm(ax); P = move[0][0]; rad = np.linalg.norm(P - np.outer(P @ ax, ax), axis=1).max(); al = P @ ax
            for k2 in range(3): e = rad * math.sqrt(max(0, 1 - ax[k2] ** 2)); lo[k2] = min(lo[k2], piv[k2] + al.min() * ax[k2] - e, piv[k2] + al.max() * ax[k2] - e); hi[k2] = max(hi[k2], piv[k2] + al.min() * ax[k2] + e, piv[k2] + al.max() * ax[k2] + e)
        res[i] += (lo, hi)
        rows.append('            new ArtifactRow(%d, new Vector3(%.4ff, %.4ff, %.4ff), %.4ff, new Vector3(%.4ff, %.4ff, %.4ff), new Vector3(%.4ff, %.4ff, %.4ff), ArtifactMove.%s, %.1ff),   // %s: %d and %d triangles, charm %d'
                    % ((FAMILY[i],) + tuple(((lo + hi) / 2)[[0, 2, 1]]) + ((hi - lo).max(),) + (piv[0], piv[2], piv[1]) + (MOVE[i][1][0], MOVE[i][1][2], MOVE[i][1][1]) + (MOVE[i][2].capitalize(), MOVE[i][3], NAMES[i], len(body[0][1]), len(move[0][1]), len(body[1][1]))))
    print('TABLE'); print('\n'.join(rows)); print('ARTIFACT TRIANGLES', sum(len(r[0][0][1]) + len(r[1][0][1]) for r in res.values()), flush=True)
    return res



# ---------------------------------------------------------------- the Reliquary (mirror of Reliquary.Layout.cs)
R_IN, WALL_T, WALL_H = 9.0, .8, 6.0          # the round hall: inner radius, wall, height of the wall
PL_R, ART_Z, COL_R = 7.75, 1.50, 8.70        # the ring of plinths, the height an Artifact floats at, the wall shafts
DOOR_Y, DOOR_S, GAP = -9.3, .85, 15.         # the door part: where its middle stands, its scale, half the gap in the wall
EYE_R, EYE_Z, HINGE_R, HINGE_Z = 1.7, 10.4, 1.55, 11.02
STAR = (45., 135., 225., 315.)               # ember north east, storm north west, void south west, glass south east
def pa(i): return 285. + 30. * i             # plinth i, degrees from east towards north; the door looks south (270)
def pol(r, a, z=0.): a = math.radians(a); return np.array([r * math.cos(a), r * math.sin(a), z])
def bend(V): a = np.radians(V[:, 0]); return np.stack([V[:, 1] * np.cos(a), V[:, 1] * np.sin(a), V[:, 2]], 1)
def at_plinth(i, lift=0.): p = pol(PL_R, pa(i), lift); return Mx(tuple(p), (0, 0, pa(i) - 90))
def vault(phi, r0=EYE_R, r1=R_IN, z0=WALL_H, z1=EYE_Z): return r0 + (r1 - r0) * math.cos(phi), z0 + (z1 - z0) * math.sin(phi)


def orient(k, first, mode):
    """turns the stones laid since `first` so that their faces look in, out or up (bent stones come out mirrored)"""
    off = sum(len(v) for v in k.V[:first])
    for i in range(first, len(k.V)):
        V = k.V[i]; F = k.T[i] - off; e = np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]]); c = V[F].mean(1)
        if mode == 'up': wrong = e[:, 2].sum() < 0
        elif mode == 'vol': wrong = ((V[F[:, 0]] - V.mean(0)) * e).sum() < 0
        else: wrong = ((c * [1, 1, 0] * e).sum() < 0) == (mode == 'out')
        if wrong: k.T[i] = k.T[i][:, ::-1]
        off += len(V)


def text_mesh(s, size, width=None):
    """letters as flat faces in x and y, their middle at 0"""
    cu = bpy.data.curves.new('t', 'FONT'); cu.body = s; cu.size = size; cu.align_x = 'CENTER'; cu.resolution_u = 1; cu.space_line = 1.12
    ob = bpy.data.objects.new('t', cu); bpy.context.scene.collection.objects.link(ob); me = bpy.data.meshes.new_from_object(ob.evaluated_get(bpy.context.evaluated_depsgraph_get()))
    me.calc_loop_triangles(); V = np.array([v.co[:] for v in me.vertices]); F = np.array([t.vertices[:] for t in me.loop_triangles]); bpy.data.objects.remove(ob); bpy.data.meshes.remove(me)
    lo, hi = V.min(0), V.max(0); V -= (lo + hi) / 2
    if width and hi[0] - lo[0] > width: V *= width / (hi[0] - lo[0])
    return V, F


def letters(k, s, size, M, slot, width=.56, occ=1.):
    """letters on an upright face: x of the text runs along the face, y up, and they look out of the face"""
    V, F = text_mesh(s, size, width); P = xf(np.stack([V[:, 0], 0 * V[:, 0], V[:, 1]], 1), M); n = xf(np.array([[0, -1., 0]]), M) - M[:3, 3]
    e = np.cross(P[F[:, 1]] - P[F[:, 0]], P[F[:, 2]] - P[F[:, 0]]); F = np.where((e @ n[0] < 0)[:, None], F[:, ::-1], F)
    k.add(P, F, .5, False, slot, nrm=np.tile(n, (len(P), 1)), occ=np.full(len(P), occ)); return len(F)


def hall(k):
    """the shell: floor, wall with ten niches, shafts, ribs, the vault with its eye, plinths with their names, the lamp"""
    g = k.rng
    # ---- floor: rings of slabs with open joints over a dark bed, worn hollow on the way in and before every plinth
    put(k, lathe([(0, -.045), (9.3, -.045)], 24, False), 'dark', to=(0, 0, 1)); first = len(k.V)
    for r0, r1, n in ((.70, 2.60, 8), (2.60, 4.60, 12), (4.74, 6.20, 18), (6.20, 7.60, 24), (7.60, 9.28, 24)):
        j = math.degrees(.011 / ((r0 + r1) / 2)); o = g.uniform(0, 360. / n)
        for i in range(n): k.block((o + i * 360. / n + j, r0 + .008, -.22), (o + (i + 1) * 360. / n - j, r1 - .008, 0), cell=7.5, r=.014, warp=bend, faces='Z', chip=.18, amt=.004, slot='floor')
    orient(k, first, 'up')
    for i in range(first, len(k.V)):
        V = k.V[i]; d = .022 * np.exp(-(V[:, 0] / 1.15) ** 2) * np.clip(-V[:, 1] / 2., 0, 1)
        for q in range(12): s = pol(PL_R - 1.25, pa(q)); d += .012 * np.exp(-((V[:, 0] - s[0]) ** 2 + (V[:, 1] - s[1]) ** 2) / .45 ** 2)
        V[:, 2] -= d
    put(k, cbox((-1.62, -10.62, -.30), (1.62, -9.05, -.004), .03), 'floor', None, False)
    put(k, (np.array([(-1.9, -10.6, -.01), (1.9, -10.6, -.01), (2.1, -12.0, -.20), (-2.1, -12.0, -.20), (-1.9, -10.6, -.5), (1.9, -10.6, -.5), (2.1, -12.0, -.5), (-2.1, -12.0, -.5)]), [(0, 1, 2, 3), (3, 2, 6, 7), (0, 3, 7, 4), (1, 5, 6, 2)]), 'stone', None, False)
    # gold of the star: the frames of the four long arms, four short arms of plain gold, two rings
    for q, c in enumerate(STAR):
        w = math.degrees(.44 / 1.95); P = [pol(1.02, c, .022), pol(1.95, c + w, .022), pol(4.46, c, .022), pol(1.95, c - w, .022)]; put(k, tube(P, .034, 4, loop=True, twist=math.pi / 4), 'gild')
        c2 = c + 45; w = math.degrees(.20 / 1.5); V = [pol(.98, c2, .012), pol(1.5, c2 + w, .012), pol(3.15, c2, .012), pol(1.5, c2 - w, .012), pol(1.6, c2, .045)]; put(k, (np.array(V), [(0, 1, 4), (1, 2, 4), (2, 3, 4), (3, 0, 4)]), 'gild', None, False, to=(0, 0, 1))
    for r0, r1 in ((4.62, 4.72), (.74, .82)): put(k, lathe([(r0 - .012, -.01), (r0, .026), (r1, .026), (r1 + .012, -.01)], 48, False), 'gild', to=(0, 0, 1))
    # ---- wall: a dark bed, the stones of the inner face with a niche behind ten of the plinths, the plain outer face
    put(k, lathe([(R_IN + .07, -.2), (R_IN + .07, WALL_H)], 24, False, 270 + GAP, 630 - GAP), 'dark', to='in')
    put(k, lathe([(R_IN + WALL_T + .12, -.6), (R_IN + WALL_T + .12, .5), (R_IN + WALL_T, .62), (R_IN + WALL_T, WALL_H + .1)], 22, False, 270 + GAP, 630 - GAP), 'stone', to='out')
    put(k, lathe([(R_IN + WALL_T, 5.72), (R_IN + WALL_T + .17, 5.88), (R_IN + WALL_T + .17, 6.06), (R_IN + WALL_T + .12, 6.10)], 22, False, 270 + GAP, 630 - GAP), 'stone', to='out')
    for s in (-1, 1): a = 270 + s * GAP; put(k, (np.array([pol(R_IN, a, -.2), pol(R_IN + WALL_T, a, -.2), pol(R_IN + WALL_T, a, WALL_H), pol(R_IN, a, WALL_H)]), [(0, 1, 2, 3)]), 'stone', None, False, to=(-s, 0, 0))
    first = len(k.V); st = dict(cell=9., r=.03, warp=bend, chip=.7, amt=.010, slot='stone'); D = .30
    for i in range(12):
        a = pa(i)
        if i in (0, 11):   # the two half bays beside the door carry no niche
            a0, a1 = (a + .1, a + 14.9) if i == 0 else (a - 14.9, a - .1)
            for z0, z1 in ((0, .85), (.85, 2.0), (2.0, 3.15), (3.15, 4.3), (4.3, 4.9), (4.9, 6.0)): k.block((a0, R_IN, z0 + .008), (a1, R_IN + D, z1 - .008), faces='y', **st)
            continue
        for a0, a1, f in ((a - 14.9, a - 5, 'y'), (a - 5, a + 5, 'yZ'), (a + 5, a + 14.9, 'y')): k.block((a0 + .06, R_IN - .05, -.1), (a1 - .06, R_IN + D, .85), faces=f, **st)
        for z0, z1 in ((.85, 2.0), (2.0, 3.15), (3.15, 4.3)):
            k.block((a - 14.9, R_IN, z0 + .008), (a - 7.5, R_IN + D, z1 - .008), faces='yX', **st); k.block((a + 7.5, R_IN, z0 + .008), (a + 14.9, R_IN + D, z1 - .008), faces='yx', **st)
        k.block((a - 14.9, R_IN, 4.308), (a - 7.6, R_IN + D, 4.9), faces='y', **st); k.block((a + 7.6, R_IN, 4.308), (a + 14.9, R_IN + D, 4.9), faces='y', **st); k.block((a - 7.5, R_IN - .04, 4.308), (a + 7.5, R_IN + D, 4.9), faces='yz', **st)
        k.block((a - 14.9, R_IN, 4.908), (a - .05, R_IN + D, 6.0), faces='y', **st); k.block((a + .05, R_IN, 4.908), (a + 14.9, R_IN + D, 6.0), faces='y', **st)
    orient(k, first, 'in')
    for i in range(1, 11):
        a = pa(i); put(k, lathe([(R_IN + D - .02, .84), (R_IN + D - .02, 4.32)], 2, False, a - 7.7, a + 7.7), 'dark', to='in')
        put(k, torus(.17, .028, 10, 4), 'gild', Mx(tuple(pol(R_IN - .02, a, 5.42)), (0, 90, a)))     # a gold ring that holds the jewel of the family
    # over the door the wall goes on above the arch, as an inner and an outer skin
    xs = np.linspace(-2.33, 2.33, 15); cut = lambda x: 2.72 + math.sqrt(max(0., 2.32 ** 2 - (abs(x) + .38) ** 2))
    for rr, to in ((R_IN - .02, (0, 1, 0)), (R_IN + .62, (0, -1, 0))):
        V = [(x, -math.sqrt(rr * rr - x * x), cut(x)) for x in xs] + [(x, -math.sqrt(rr * rr - x * x), WALL_H + (.1 if rr > R_IN else 0)) for x in xs]; put(k, (np.array(V), [(i, i + 1, 16 + i, 15 + i) for i in range(14)]), 'stone', None, False, to=to)
    V = [(x, -math.sqrt((R_IN - .02) ** 2 - x * x), cut(x)) for x in xs] + [(x, -math.sqrt((R_IN + .62) ** 2 - x * x), cut(x)) for x in xs]; put(k, (np.array(V), [(i, i + 1, 16 + i, 15 + i) for i in range(14)]), 'stone', None, False, to=(0, 0, -1))
    put(k, cbox((-.3, -.3, 0), (.3, .3, .42), .06), 'stone', Mx((0, -8.72, 5.56)), False)
    # ---- shafts, ribs, the vault from below and from above, the kerb of the eye
    prof = [(.42, -.1), (.42, .26), (.34, .33), (.30, .46), (.275, 5.30), (.33, 5.40), (.30, 5.50), (.44, 5.82), (.46, 5.97)]
    for j in range(1, 12): p = pol(COL_R, 270 + 30 * j); put(k, lathe(prof, 8), 'stone', Mx(tuple(p), (0, 0, 22.5)))
    for j in range(12):
        a = 270 + 30 * j; P = [pol(*vault(f, EYE_R - .08, COL_R, WALL_H - .05, EYE_Z - .02)[:1], a, vault(f, EYE_R - .08, COL_R, WALL_H - .05, EYE_Z - .02)[1]) for f in np.linspace(0, math.pi / 2, 9)]
        put(k, tube(P, .15, 4, caps=False, twist=math.pi / 4), 'stone', None, False)
    put(k, torus(EYE_R - .08, .19, 16, 5), 'stone', Mx((0, 0, EYE_Z - .02)))
    f = np.linspace(0, math.pi / 2, 8); put(k, lathe([vault(x) for x in f], 24, False), 'stone', to='in'); put(k, lathe([vault(x, 1.9, R_IN + WALL_T + .12, WALL_H + .05, 10.8) for x in f], 24, False), 'stone', to='out')
    put(k, lathe([(1.9, 10.8), (2.0, 10.86), (2.0, 11.02), (HINGE_R, 11.02), (HINGE_R, 10.5), (EYE_R, EYE_Z)], 16, False), 'stone')
    for j in range(1, 12): a = 270 + 30 * j; put(k, cbox((-.34, 0, -.6), (.34, .62, 4.4), .1), 'stone', Mx(tuple(pol(R_IN + WALL_T - .05, a)), (0, 0, a - 90)), False)
    # ---- plinths: foot, body, cap, two dark plates, a gold ring the Artifact floats over, and the name cut in and gilded
    n = 0
    for i in range(12):
        M = at_plinth(i)
        put(k, cbox((-.43, -.43, -.05), (.43, .43, .14), .025), 'stone', M, False); put(k, cbox((-.35, -.35, .14), (.35, .35, 1.0), .014), 'stone', M, False); put(k, cbox((-.41, -.41, 1.0), (.41, .41, 1.10), .028), 'stone', M, False)
        put(k, box((-.31, -.364, .78), (.31, -.345, .97)), 'dark', M, False); put(k, box((-.31, -.364, .40), (.31, -.345, .73)), 'dark', M, False)
        put(k, torus(.25, .013, 16, 4), 'gild', M @ Mx((0, 0, 1.10)))
        n += letters(k, NAMES[i], .068, M @ Mx((0, -.3665, .875)), 'gild', .54)
    print('NAME TRIANGLES', n)
    # ---- the lamp: a stone foot, a dark stem, a bowl with a gold rim (its four crystals are in the inlay part)
    put(k, lathe([(.72, -.05), (.72, .10), (.62, .16), (.50, .40), (.56, .46), (.56, .52), (.30, .56)], 8), 'stone', Mx(r=(0, 0, 22.5)), False)
    put(k, lathe([(.10, .52), (.13, .60), (.07, .70), (.06, 1.25), (.12, 1.33), (.12, 1.40), (.07, 1.46), (.07, 1.62)], 8), 'dark')
    put(k, lathe([(.07, 1.60), (.30, 1.66), (.46, 1.80), (.50, 1.92), (.46, 1.93), (.28, 1.80), (0, 1.76)], 12), 'dark'); put(k, torus(.49, .022, 16, 4), 'gild', Mx((0, 0, 1.93)))
    put(k, lathe([(.06, 1.76), (.08, 1.86), (.03, 1.96), (.045, 2.20), (0, 2.42)], 6), 'gild')


def inlay(k):
    """everything that carries the light of a family: the four long arms of the star, the lamp's crystals, the niche jewels"""
    for q, c in enumerate(STAR):
        s = 'in_' + FAM[q]; w = math.degrees(.42 / 1.95); V = [pol(1.05, c, .020), pol(1.95, c + w, .020), pol(4.42, c, .020), pol(1.95, c - w, .020), pol(2.1, c, .058)]
        k.add(np.array(V), [(0, 4, 1), (1, 4, 2), (2, 4, 3), (3, 4, 0)], .5, False, s, occ=np.ones(5)); orient(k, len(k.V) - 1, 'up')
        b = pol(.22, c, 1.80); o = pol(1, c)
        for j, (h, r, ln) in enumerate(((.78, .075, .30), (.52, .060, .55), (.40, .050, .15), (.30, .045, .80))):
            t = math.radians(c + (0, 70, -70, 170)[j]); p = b + (.0 if j == 0 else .11) * np.array([math.cos(t), math.sin(t), 0])
            V, F = shard(p, o * ln + [0, 0, 1], r, h, (5, 6, 4, 6)[q], (.5, .25, .2, .18)[q], .8, .2 * j + q); put(k, (V, F), s, None, False)
    for i in range(1, 11):
        a = pa(i); put(k, gem(.13, .08, .02, 6), 'in_' + FAM[FAMILY[i]], Mx(tuple(pol(R_IN - .02, a, 5.42)), (0, -90, a)), False)


def lines(k):
    """where each Artifact is said to lie, on the lower plate of its plinth: one slot for each plinth"""
    for i in range(12): print('LINE', i, letters(k, LIES[i], .040, at_plinth(i) @ Mx((0, -.3665, .565)), 'l%d' % i, .56))


def petal(k):
    """one of the eight leaves that close the eye: its hinge at the origin, its point towards +y"""
    put(k, loft(np.array([[(-.64, 0, z), (.64, 0, z), (0, 1.60, z)] for z in (0, .05)])), 'iron', None, False)
    put(k, tube([(0, .03, .055), (0, .8, .06), (0, 1.52, .052)], [.035, .026, .010], 4), 'gild')
    for s in (-1, 1): put(k, tube([(s * .60, .04, .05), (s * .02, 1.56, .05)], .018, 3), 'gild')
    put(k, tube([(-.64, 0, .025), (.64, 0, .025)], .04, 5), 'iron')


def ring(k):
    """the gold ring under the Artifact he wears"""
    put(k, torus(.30, .016, 28, 4), 'gild'); put(k, torus(.335, .006, 28, 3), 'gild')
    for i in range(8): a = i * math.pi / 4; put(k, gem(.022, .020, .010, 4), 'gild', Mx((.30 * math.cos(a), .30 * math.sin(a), 0), (0, 0, math.degrees(a))), False)


def build_hall(out, fast):
    s = 6 if fast else 14; H = {}
    H['hall'] = kitlib.make('relic_hall', hall, out, seed=131, lods=1, ao=1.3, samples=s)
    H['inlay'] = kitlib.make('relic_hall_inlay', inlay, out, seed=132, lods=1, ao=.5, samples=6, ground=False)
    H['lines'] = kitlib.make('relic_hall_lines', lines, out, seed=133, lods=1, ao=.2, samples=4, ground=False)
    H['petal'] = kitlib.make('relic_hall_petal', petal, out, seed=134, lods=1, ao=.4, samples=8, ground=False)
    H['ring'] = kitlib.make('relic_hall_ring', ring, out, seed=135, lods=1, ao=.1, samples=8, ground=False)
    print('HALL TRIANGLES', {n: len(r[0][1]) for n, r in H.items()}, flush=True); return H


# ---------------------------------------------------------------- pictures (the same parts, placed by the same numbers)
LIGHT = {'ember': (1., .30, .05), 'storm': (.05, .80, .85), 'void': (.55, .15, 1.), 'glass': (.25, .60, 1.)}     # the saturated light the code paints with
BODY = {'ember': (.34, .03, .02), 'storm': (.10, .42, .46), 'void': (.05, .03, .09), 'glass': (.10, .27, .38)}
COL = {'gild': ((.80, .58, .22), .32, 1.), 'iron': ((.13, .13, .14), .45, .8), 'bone': ((.78, .72, .60), .55, 0.), 'stone': ((.21, .20, .21), .8, 0.)}
HALLCOL = {'stone': ((.55, .52, .47), .85, 0.), 'floor': ((.20, .20, .22), .45, 0.), 'dark': ((.045, .045, .05), .7, 0.), 'gild': ((.80, .58, .22), .35, 1.), 'iron': ((.10, .10, .11), .5, .8)}


def material(name, col, rough=.6, metal=0., glow=None, power=0., alpha=1., shade=True):
    m = bpy.data.materials.new(name); m.use_nodes = True; nt = m.node_tree; b = nt.nodes['Principled BSDF']; m.use_backface_culling = True
    b.inputs['Base Color'].default_value = (*col, 1); b.inputs['Roughness'].default_value = rough; b.inputs['Metallic'].default_value = metal
    if shade:   # the baked shade and edge wear of the part, as the game's shader uses them
        v = nt.nodes.new('ShaderNodeVertexColor'); v.layer_name = 'Col'; sp = nt.nodes.new('ShaderNodeSeparateColor'); mx = nt.nodes.new('ShaderNodeMix'); mx.data_type = 'RGBA'; mx.blend_type = 'MULTIPLY'; mx.inputs[0].default_value = 1.
        nt.links.new(v.outputs['Color'], sp.inputs[0]); cr = nt.nodes.new('ShaderNodeCombineColor'); nt.links.new(sp.outputs[0], cr.inputs[0]); nt.links.new(sp.outputs[0], cr.inputs[1]); nt.links.new(sp.outputs[0], cr.inputs[2])
        mx.inputs[6].default_value = (*col, 1); nt.links.new(cr.outputs[0], mx.inputs[7]); nt.links.new(mx.outputs[2], b.inputs['Base Color'])
    if glow is not None: b.inputs['Emission Color'].default_value = (*glow, 1); b.inputs['Emission Strength'].default_value = power
    if alpha < 1: b.inputs['Alpha'].default_value = alpha; m.surface_render_method = 'BLENDED'; m.use_backface_culling = False
    return m


def obj(name, lod, mats, M=None):
    V, T, N, C, sl, names, uv = lod; me = bpy.data.meshes.new(name); me.from_pydata(V.tolist(), [], T.tolist()); me.update()
    for n in names: me.materials.append(mats(n) if callable(mats) else mats[n])
    me.polygons.foreach_set('material_index', sl.astype(np.int32)); me.normals_split_custom_set(N.reshape(-1, 3).tolist())
    a = me.color_attributes.new('Col', 'FLOAT_COLOR', 'CORNER'); c = np.ones((len(T) * 3, 4)); sh = .36 + .64 * C.reshape(-1, 4)[:, 0] ** 1.15; c[:, :3] = (sh * (1 + (C.reshape(-1, 4)[:, 1] - .5) * .75))[:, None]; a.data.foreach_set('color', c.astype(np.float32).ravel())
    o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o)
    if M is not None:
        from mathutils import Matrix
        o.matrix_world = Matrix(M.tolist())
    return o


def read_part(path, level):
    """reads one level of a kit file back, in the modelling axes"""
    d = open(path, 'rb').read(); at = 8
    for l in range(struct.unpack_from('<i', d, 4)[0]):
        v, s = struct.unpack_from('<ii', d, at); at += 8; names = []; tot = 0; sl = []
        for i in range(s):
            n = struct.unpack_from('<i', d, at)[0]; names.append(d[at + 4:at + 4 + n].decode()); at += 4 + n; f, c = struct.unpack_from('<ii', d, at); at += 8; tot += c; sl += [i] * (c // 3)
        rec = np.frombuffer(d, np.dtype([('p', '<f4', 3), ('n', 'i1', 4), ('c', 'u1', 4), ('u', '<f2', 2)]), v, at); at += v * 24; I = np.frombuffer(d, '<u4', tot, at).reshape(-1, 3)[:, [0, 2, 1]]; at += tot * 4
        if l == level:
            V = rec['p'][:, [0, 2, 1]].astype(float); N = (rec['n'][:, :3][:, [0, 2, 1]] / 127.)[I]; C = (rec['c'] / 255.)[I]; return V, I.astype(int), N, C, np.array(sl), names, np.zeros((v, 2))


def scene(night, sun=4.2, sky=None):
    sc = bpy.context.scene
    for o in list(sc.objects): bpy.data.objects.remove(o)
    w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; bg = w.node_tree.nodes['Background']; bg.inputs['Color'].default_value = sky or ((.012, .016, .04, 1) if night else (.30, .48, .85, 1)); bg.inputs['Strength'].default_value = .6 if night else .8
    if sun > 0: s = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN')); sc.collection.objects.link(s); s.data.energy = .10 if night else sun; s.data.color = (.6, .7, 1.) if night else (1., .95, .86); s.rotation_euler = (math.radians(52), 0, math.radians(35)); s.data.angle = .03
    try: sc.render.engine = 'BLENDER_EEVEE'
    except Exception: sc.render.engine = 'BLENDER_EEVEE_NEXT'
    sc.eevee.taa_render_samples = 24; sc.view_settings.view_transform = 'AgX'; sc.view_settings.look = 'AgX - Medium High Contrast'
    try: sc.eevee.use_raytracing = True
    except Exception: pass
    return sc


def lamp(at, col, watts, size=.1):
    l = bpy.data.objects.new('l', bpy.data.lights.new('l', 'POINT')); bpy.context.scene.collection.objects.link(l); l.location = at; l.data.color = col; l.data.energy = watts; l.data.shadow_soft_size = size; return l


def shot(path, p, t, fov=60., res=(1600, 900), ortho=0.):
    from mathutils import Vector
    sc = bpy.context.scene; cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.sensor_fit = 'VERTICAL'; cam.data.angle_y = math.radians(fov); cam.data.clip_start = .02; cam.data.clip_end = 400
    if ortho: cam.data.type = 'ORTHO'; cam.data.ortho_scale = ortho; cam.data.sensor_fit = 'HORIZONTAL'
    cam.location = p; cam.rotation_euler = (Vector(t) - Vector(p)).to_track_quat('-Z', 'Y').to_euler(); sc.render.resolution_x, sc.render.resolution_y = res
    sc.render.filepath = path; bpy.ops.render.render(write_still=True); print('PICTURE', path, flush=True); bpy.data.objects.remove(cam)


def art_mats(i, power, ghost=False, black=False):
    f = FAM[FAMILY[i]]; cache = {}
    def get(n):
        if n not in cache:
            if black: cache[n] = material('black', (0, 0, 0), 1., 0., shade=False)
            elif ghost: cache[n] = material('ghost', (.30, .32, .36), .15, 0., (.30, .33, .38), .12, .38, False)
            elif n == 'crystal' or n.startswith('c_'): g = f if n == 'crystal' else n[2:]; cache[n] = material('crystal ' + g, BODY[g], .12, 0., LIGHT[g], power)
            else: c = COL[n]; cache[n] = material(n, c[0], c[1], c[2])
        return cache[n]
    return get


def place_art(R, i, size, at, turn=0., power=2., ghost=False, black=False, phase=0.):
    """one Artifact as ArtifactLook.Model makes it: its largest side `size`, its middle at `at`"""
    body, move, lo, hi = R[i]; k = size / (hi - lo).max(); M = Mx(at, (0, 0, turn)) @ Mx(s=k) @ Mx(tuple(-(lo + hi) / 2)); m = art_mats(i, power, ghost, black)
    if ghost: obj('ghost', body[1], m, M); return
    obj('art', body[0], m, M); ax = np.array(MOVE[i][1], float); ax /= np.linalg.norm(ax); u, w, ax = axes(ax); ang = math.radians(phase * (MOVE[i][3] if MOVE[i][2] != 'beat' else 0)); c, s = math.cos(ang), math.sin(ang)
    Rm = np.eye(4); Rm[:3, :3] = c * np.eye(3) + s * np.array([[0, -ax[2], ax[1]], [ax[2], 0, -ax[0]], [-ax[1], ax[0], 0]]) + (1 - c) * np.outer(ax, ax); obj('move', move[0], m, M @ Mx(MOVE[i][0]) @ Rm)


def hand(at, s=1.):
    """a plain open hand, 19 cm long, for the size"""
    m = material('hand', (.36, .22, .15), .6, shade=False); k = kitlib.Kit(1, 0); put(k, cbox((-.042, -.012, 0), (.042, .012, .095), .01), 'stone')
    for j, (x, l) in enumerate(((-.032, .070), (-.011, .084), (.011, .090), (.032, .078))): put(k, tube([(x, 0, .092), (x, -.003, .092 + l * .55), (x, -.008, .092 + l)], [.0095, .0085, .007], 6), 'stone')
    put(k, tube([(.040, 0, .02), (.066, -.006, .055), (.076, -.012, .092)], [.012, .0105, .008], 6), 'stone')
    V, T, rnd, sm, sl, uv, pc = k.arrays(); N, fn = kitlib._corner(V, T, sm); obj('hand', (V, T, N, np.ones((len(T), 3, 4)), sl, k.slots, uv), {'stone': m}, Mx(at, s=s))


def pic_row(R, folder, mode):
    night = mode == 'lamp'; sc = scene(night, 4.2 if mode == 'day' else 0, (1, 1, 1, 1) if mode == 'black' else (.016, .018, .028, 1) if night else None)
    if mode == 'black': sc.world.node_tree.nodes['Background'].inputs['Strength'].default_value = 1.; sc.view_settings.view_transform = 'Standard'; sc.view_settings.look = 'None'
    else:
        me = bpy.data.meshes.new('g'); me.from_pydata([(-6, -3, 0), (6, -3, 0), (6, 3, 0), (-6, 3, 0)], [], [(0, 1, 2, 3)]); me.materials.append(material('table', (.20, .20, .21), .7, shade=False)); sc.collection.objects.link(bpy.data.objects.new('g', me))
    for i in range(12): place_art(R, i, .45, ((i - 5.5) * .56, 0, .30), (0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0)[i], 2.2 if night else 1.4, black=mode == 'black', phase=.6)
    if mode != 'black':
        hand((-3.48, -.02, .08))
        if night:
            for x in (-2.4, 0, 2.4): lamp((x, -1.6, 1.3), (1., .78, .50), 90, .2)
    shot(os.path.join(folder, 'row_%s.png' % mode), (0, -9, .42), (0, 0, .30), res=(2400, 400), ortho=7.2)
    for half in (0, 1): shot(os.path.join(folder, 'row_%s_%d.png' % (mode, half)), ((half - .5) * 3.36, -6, .9), ((half - .5) * 3.36, 0, .30), res=(2400, 520), ortho=3.6)


def pic_hall(R, H, door, folder, owned, worn, newest, tag, views):
    """the hall as Reliquary.Refresh shows it for these owned Artifacts"""
    full = owned == 0xFFF
    for view in views:
        outside = view != 'door'; sc = scene(True, 1., (.010, .014, .035, 1))
        me = bpy.data.meshes.new('g'); me.from_pydata([(-80, -80, -.07), (80, -80, -.07), (80, 80, -.07), (-80, 80, -.07)], [], [(0, 1, 2, 3)]); me.materials.append(material('ground', (.30, .29, .26), .9, shade=False)); sc.collection.objects.link(bpy.data.objects.new('g', me))
        hm = {n: material('hall ' + n, c[0], c[1], c[2]) for n, c in HALLCOL.items()}; obj('hall', H['hall'][0], hm)
        for n in FAM: hm['in_' + n] = material('in ' + n, BODY[n], .2, 0., LIGHT[n], 2.4)
        obj('inlay', H['inlay'][0], hm); obj('door', door, hm, Mx((0, DOOR_Y, 0), s=DOOR_S))
        V, T, N, C, sl, names, uv = H['lines'][0]; pale = material('chalk', (.75, .73, .68), .9, 0., (.75, .73, .68), .5, shade=False); none = material('none', (0, 0, 0), 1., alpha=0., shade=False)
        obj('lines', H['lines'][0], lambda n: none if owned >> int(n[1:]) & 1 else pale)
        for i in range(12):
            p = pol(PL_R, pa(i), ART_Z + (.09 if i == worn else 0)); f = FAM[FAMILY[i]]
            if not owned >> i & 1: place_art(R, i, .45, tuple(p), pa(i) + 90, ghost=True); continue
            place_art(R, i, .45, tuple(p), pa(i) + 90 + 40 * i, 2.6, phase=.3 * i)
            # its own light: painted on the niche behind it and on the cap under it (laid over the picture, never added)
            g = material('pool ' + f, LIGHT[f], 1., 0., LIGHT[f], 2.2, .5, False); k = kitlib.Kit(1, 0); put(k, lathe([(0, 0), (.40, 0)], 12, False), 'stone', at_plinth(i, 1.103), to=(0, 0, 1))
            if 0 < i < 11: put(k, lathe([(0, 0), (.9, 0)], 12, False), 'stone', Mx(tuple(pol(R_IN + .26, pa(i), ART_Z + .1)), (0, 90, pa(i))) @ Mx(s=(1.25, 1, 1)), to='in')
            Vk, Tk, rnd, sm, sl2, uv2, pc = k.arrays(); Nk, fn = kitlib._corner(Vk, Tk, sm); obj('pool', (Vk, Tk, Nk, np.ones((len(Tk), 3, 4)), sl2, k.slots, uv2), {'stone': g})
            if i == worn: obj('ring', H['ring'][0], hm, Mx(tuple(pol(PL_R, pa(i), 1.30))))
            if i == newest: lamp(tuple(p + [0, 0, .34]), (1., .85, .5), 60, .02)
        for j in range(8):   # the eye: shut it is a low cone of eight leaves, open they stand up like a crown
            a = 22.5 + 45 * j; obj('petal', H['petal'][0], hm, Mx(tuple(pol(HINGE_R, a, HINGE_Z)), (0, 0, a + 90)) @ Mx(r=((112 if full else 12.5), 0, 0)))
        lamp((0, 0, 2.75), (1., .86, .62), 5200, .25); lamp((0, 0, 7.5), (.55, .65, .9), 1500, 1.); lamp((0, -10.9, 3.2), (1., .80, .55), 1500, .3)
        if full:    # the beam: four colours round a dark core, fading upwards
            lamp((0, 0, 12.5), (.9, .8, 1.), 9000, 1.)
            for q in range(4):
                a0 = q * 90 + 20; V, F = lathe([(.10, 2.7), (.55, 6.5), (.70, 11), (.95, 30), (1.3, 70)], 3, False, a0, a0 + 90); me = bpy.data.meshes.new('beam'); me.from_pydata(V.tolist(), [], tris(F).tolist())
                me.materials.append(material('beam', LIGHT[FAM[q]], 1., 0., LIGHT[FAM[q]], 1.3, .62, False)); sc.collection.objects.link(bpy.data.objects.new('beam', me))
        if view == 'door': shot(os.path.join(folder, 'hall_%s_door.png' % tag), (0, -8.0, 1.7), (0, 2.5, 2.3), 78)
        elif view == 'in': shot(os.path.join(folder, 'hall_%s_in.png' % tag), (2.2, -3.2, 1.7), (4.6, 3.6, 1.5), 62)
        elif view == 'court': shot(os.path.join(folder, 'hall_%s_court.png' % tag), (-2.5, -27, 1.7), (0, 0, 8.5), 62)
        elif view == 'top': shot(os.path.join(folder, 'hall_%s_top.png' % tag), (0, -.5, 5.6), (0, 0, 0), 100)
        elif view == 'front': shot(os.path.join(folder, 'hall_%s_front.png' % tag), (-4, -19, 1.7), (0, -9, 3.6), 60)


if __name__ == '__main__':
    a = sys.argv[sys.argv.index('--') + 1:]; out, pv = a[0], a[1]; fast = '+fast' in a; only = next((x[6:] for x in a if x.startswith('+only=')), ''); pics = next((x[6:].split(',') for x in a if x.startswith('+pics=')), ['row', 'dark', 'hall', 'court'])
    R = artifacts(out, fast)
    H = build_hall(out, fast) if only != 'artifacts' else None
    if pv != '-':
        os.makedirs(pv, exist_ok=True)
        if 'row' in pics: pic_row(R, pv, 'day'); pic_row(R, pv, 'lamp')
        if 'dark' in pics: pic_row(R, pv, 'black')
        if H is not None:
            door = read_part(os.path.join(out, 'reliquary_door.bytes'), 1)
            if 'hall' in pics: pic_hall(R, H, door, pv, 0, -1, -1, 'empty', ['door', 'top']); pic_hall(R, H, door, pv, 0b000000010101, 2, 4, 'three', ['door', 'in']); pic_hall(R, H, door, pv, 0xFFF, 3, 11, 'full', ['door'])
            if 'court' in pics: pic_hall(R, H, door, pv, 0xFFF, 3, 11, 'full', ['court', 'front'])
    print('DONE', flush=True)
