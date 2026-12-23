"""The six gadgets (owner picture 25) in worn brass and dark steel: chime scanner, spindle turret with a needle and a kiln head, skitter
mine, lattice shield, vapor drum and moth drone. Read in the game by LookGadgets.cs.
blender -b --factory-startup -P gadgets.py -- <out folder> <picture folder or -> <part>... [+t6]
Space: x right, y forward, z up, metres; every pivot is the one GadgetModels.cs turns the part round.
Slots: steel brass dark rubber, and lit or clear ones: glow (crystal), core (light held inside), lens (eyes), glass (panes)."""
import sys, os, math
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy
from mathutils import Vector
import kitlib, gearlib as gl, armory as ar, wardrobe as wd
from gearlib import unit, crease, lerp, bell, Shape, Z

X, Y = np.array([1., 0, 0]), np.array([0, 1., 0])
A = lambda *v: np.array(v, float)
rad = math.radians
FLAT = ('glow',)
SCALE = 10.   # small parts are baked ten times as big, so the shade reaches into gaps of a millimetre


class G:
    """Takes the parts of gearlib and armory (made for Malik's gear) and lays them into a rigid kit part."""

    def __init__(s, kit): s.k = kit; s.lod = kit.lod; s.small = kit.lod == 0; s.rng = np.random.default_rng(5); s.layers = []; s.worn = (); s.tops = {}; s.part = 'x'; s.R, s.o = np.eye(3), np.zeros(3)

    def wear(s, V, F, slot, hard=False, **k):
        V = np.asarray(V, float) @ s.R.T + s.o; F = gl.tris(np.asarray(F))
        if slot in FLAT: s.k.add(V[F].reshape(-1, 3), np.arange(len(F) * 3).reshape(-1, 3), .5, False, slot); return
        i, F, N = crease(V, F, 40); s.k.add(V[i], F, s.k.rng.random(), True, slot, nrm=N)

    def at(s, o, R=None): s.o = np.asarray(o, float); s.R = np.eye(3) if R is None else np.asarray(R, float).T; return s   # R: three axes as rows
    def n(s, n): return max(5, int(n * (1, .5)[s.lod]))


def lathe(b, p, d, prof, slot, n=18, hard=True): gl.lathe(b, np.asarray(p, float), d, prof, slot, None, b.n(n), hard)
def rod(b, p, q, r, slot, n=12, bev=.12): d = np.asarray(q, float) - p; L = np.linalg.norm(d); e = min(r * bev * 2, L * .3); lathe(b, p, d, [(0, 0), (r - e * .6, 0), (r, e * .6), (r, L - e * .6), (r - e * .6, L), (0, L)], slot, n)
def box(b, p, size, slot, ax=None, r=.003): b.wear(*wd.rbox(p, np.eye(3) if ax is None else ax, size, min(r, min(size) * .45), 4 if b.small else 3), slot)
def ball(b, p, r, slot, n=14, sq=(1, 1, 1)):
    a = np.linspace(0, math.pi, b.n(n) // 2 + 2); m = b.n(n); t = np.arange(m) * 2 * math.pi / m; V = np.array([[math.sin(i) * math.cos(j), math.sin(i) * math.sin(j), -math.cos(i)] for i in a for j in t]) * r * np.array(sq) + p; F = [(i * m + j, i * m + (j + 1) % m, (i + 1) * m + (j + 1) % m, (i + 1) * m + j) for i in range(len(a) - 1) for j in range(m)]; b.wear(V, F, slot)
def bolt(b, p, n, r=.005, slot='steel', sides=6, h=.7):
    if b.small: gl.lathe(b, np.asarray(p, float), n, [(r * 1.35, -.001), (r * 1.35, r * .16), (r, r * .18), (r, r * h), (r * .8, r * h * 1.15), (0, r * h * 1.15)], slot, None, sides)
def rivet(b, p, n, r=.004, slot='brass'):
    if b.small: gl.lathe(b, np.asarray(p, float), n, [(r, -.001), (r * .92, r * .35), (r * .55, r * .68), (0, r * .78)], slot, None, 7, hard=False)
def hose(b, P, r, slot, n=9, ribs=0.): gl.hose(b, np.asarray(P, float), r, slot, None, b.n(n), ribs if b.small else 0.)
def torus(b, p, n, R, r, slot, k=28, m=8): ar.torus(b, np.asarray(p, float), n, R, r, slot, None, b.n(k), max(4, b.n(m)))
def gear(b, p, n, r, h, slot, teeth=16): ar.gear(b, np.asarray(p, float), n, r, h, slot, None, teeth if b.small else 8)
def crystal(b, p, d, r, h, seed=0, sides=6, belly=.40, flat=.86): gl.dart(b, np.asarray(p, float), d, r, h, 'glow', None, seed, sides, flat, belly)
def shard(b, p, d, r, h, seed=0): gl.shard(b, np.asarray(p, float), d, r, h, 'glow', None, seed)
def plate(b, ch, u, v, slot, **k): k.setdefault('nu', 14); k.setdefault('nv', 6); k['nu'], k['nv'] = (k['nu'], k['nv']) if b.small else (max(3, k['nu'] // 3), max(2, k['nv'] // 2)); return gl.plate(b, ch, u, v, slot, None, **k)
def ring(n, r, p, x, y, t0=0.): return [(np.asarray(p) + x * math.cos(t0 + i * 2 * math.pi / n) * r + y * math.sin(t0 + i * 2 * math.pi / n) * r) for i in range(n)]


def limb(b, p, q, side, w0, w1, t, slot):
    """A flat machined bar from joint p to joint q, broad in the plane across `side`, with round ends."""
    d = unit(q - p); side = unit(side - d * (side @ d)); u = np.cross(side, d); k = 6 if b.small else 3; O = [(p + u * w0 * math.cos(a) - d * w0 * math.sin(a)) for a in np.linspace(0, math.pi, k)] + [(q - u * w1 * math.cos(a) + d * w1 * math.sin(a)) for a in np.linspace(0, math.pi, k)]
    O = np.array(O); c = (p + q) / 2; ar.loops(b, [O - side * t / 2, O * .0 + c + (O - c) * [1, 1, 1] - side * t * .5 + 0 * side, O + side * t / 2], slot, None)


def joint(b, p, side, r, w, slot='brass', cap='steel'):
    """A pin through two bars: a drum with a bolt head on each side."""
    side = unit(side); lathe(b, p - side * w / 2, side, [(0, 0), (r * .86, 0), (r, r * .14), (r, w - r * .14), (r * .86, w), (0, w)], slot, 16)
    for s in (1, -1): bolt(b, p + side * s * w / 2, side * s, r * .42, cap)


def ell(c, R, tilt=0.):
    """A skin over an egg: u = degrees round the y axis (0 up, 90 right), v = -1 tail .. 1 head."""
    c, R = np.asarray(c, float), np.asarray(R, float)
    def f(u, v): h = np.sqrt(np.clip(1 - v * v, 0, 1)); return c + np.stack([np.sin(np.radians(u)) * h * R[0], v * R[1], np.cos(np.radians(u)) * h * R[2]], -1)
    return Shape(f, lambda u, v: np.broadcast_to(c, np.shape(u) + (3,)), 2., .02)


# ---------------------------------------------------------------- the chime scanner: held in the left hand, prongs up

def scanner(b):
    """A tuning fork: brass grip with steel rings, an open gear box, two square prongs and a crystal singing between them."""
    lathe(b, (0, 0, -.075), Z, [(.0125, -.046), (.019, -.046), (.0215, -.043), (.0215, -.024), (.019, -.021), (.0165, -.021)], 'steel', 6); lathe(b, (0, 0, -.122), Z, [(0, -.010), (.010, -.010), (.0135, -.006), (.0135, .002)], 'brass', 16)
    lathe(b, (0, 0, 0), Z, [(.0165, -.098), (.0195, -.096), (.0195, -.086), (.0165, -.084), (.0162, -.070), (.0168, 0), (.0162, .044), (.0170, .046), (.0170, .049), (.0160, .050)], 'brass', 26); lathe(b, (0, 0, .050), Z, [(.0205, -.004), (.0225, -.002), (.0225, .010), (.0200, .012), (.0200, .016), (.0225, .018), (.0225, .024), (.018, .027)], 'steel', 24)
    for z in (-.055, -.02, .015, .038): torus(b, (0, 0, z), Z, .0166, .0011, 'brass', 26, 6)
    # gear box: an eight sided brass frame with a window, wheels inside and a steel cross arm on top of them
    c = A(0, 0, .118); O = np.array([(-.022, -.042), (.022, -.042), (.044, -.020), (.044, .016), (.026, .040), (-.026, .040), (-.044, .016), (-.044, -.020)])
    for y, h in ((-.008, .006), (.008, .006)):
        for r0, r1, z0, slot in ((1., .80, 0, 'brass'),): L = [np.stack([c[0] + O[:, 0] * q, np.full(8, y + s * h / 2), c[2] + O[:, 1] * q], 1) for q, s in ((r0, -1), (r0, 1), (r1, 1), (r1, -1), (r0, -1))]; n = 8; V = np.concatenate(L); F = np.array([(j * n + i, j * n + (i + 1) % n, (j + 1) * n + (i + 1) % n, (j + 1) * n + i) for j in range(4) for i in range(n)]); F = F if ((V[F].mean(1) - np.repeat([[c[0], y, c[2]]], len(F), 0)) * gl.normals(V, F)[F[:, 0]]).sum() > 0 else F[:, ::-1]; b.wear(V, F, slot)
        for q in O[[0, 1, 3, 4, 5, 6]]: rivet(b, c + A(q[0] * .90, y + math.copysign(h / 2, y), q[1] * .90), A(0, math.copysign(1, y), 0), .0024, 'steel')
    box(b, c, (.066, .0095, .062), 'dark', r=.004); s_ = [(-1, 'brass'), (1, 'brass')]
    for s, _ in s_:
        n = A(0, s, 0); gear(b, c + n * .005, n, .0255, .0050, 'steel', 22); gear(b, c + n * .0055 + A(.021, 0, -.020), n, .0120, .0050, 'brass', 12); gear(b, c + n * .0055 + A(-.022, 0, -.016), n, .0105, .0050, 'brass', 11)
        for a in (28, 148, 268): d = A(math.sin(rad(a)), 0, math.cos(rad(a))); limb(b, c + n * .0125, c + n * .0125 + d * .027, n, .0042, .0034, .0030, 'steel'); bolt(b, c + n * .014 + d * .027, n, .0026, 'brass')
        lathe(b, c + n * .010, n, [(.0075, 0), (.0075, .006), (.005, .0075), (.005, .0095), (0, .0100)], 'brass', 16)
    # side pins with butterfly nuts, and the sliding rods with their screws
    for s in (1, -1):
        d = A(s * .9, 0, -.45); p = c + A(s * .040, 0, -.022); rod(b, p, p + d * .024, .0042, 'steel'); q = p + d * .022; [ball(b, q + v, .0062, 'brass', 10, (.9, .5, 1.1)) for v in (A(0, .0075, .003), A(0, -.0075, .003))]; rod(b, q - d * .005, q + d * .005, .0055, 'brass')
        p = c + A(s * .047, 0, .020); rod(b, c + A(s * .038, 0, .020), p + A(s * .010, 0, 0), .0046, 'steel'); rod(b, p + A(s * .008, 0, -.016), p + A(s * .008, 0, .044), .0036, 'steel'); rod(b, p + A(s * .008, 0, .044), p + A(s * .008, 0, .050), .0056, 'brass', 8); rod(b, p + A(s * .008, 0, -.020), p + A(s * .008, 0, -.014), .0056, 'brass', 8); torus(b, p + A(s * .008, 0, .014), Z, .0045, .0013, 'brass', 12, 5)
        # prong: a shoulder out of the box, then a long square bar with a slanted end
        w = .0074; path = [A(s * .020, 0, .152), A(s * .036, 0, .176), A(s * .036, 0, .342)]; L = []
        for i, p in enumerate(path): t = (unit(A(s * .016, 0, .024)), unit(unit(A(s * .016, 0, .024)) + Z), Z)[i]; u = unit(np.cross(Y, t)); k = (1.25, 1.10, .92)[i]; L.append(np.array([p + u * w * k + Y * w * k, p - u * w * k + Y * w * k, p - u * w * k - Y * w * k, p + u * w * k - Y * w * k]) + (np.array([[0, 0, z] for z in (.010, 0, 0, .010)]) * (s if False else 1) if i == 2 else 0))
        ar.loops(b, L, 'brass', None); box(b, A(s * .036, 0, .196), (.0165, .0165, .010), 'steel', r=.0015); bolt(b, A(s * .0445, 0, .196), A(s, 0, 0), .0028, 'brass')
    lathe(b, (0, 0, .150), Z, [(.012, 0), (.0165, .003), (.0165, .010), (.012, .013), (.012, .018), (.0150, .020), (.0150, .032), (.0115, .035)], 'brass', 20); torus(b, (0, 0, .176), Z, .0142, .0018, 'steel', 20, 6)
    for a in range(4): d = A(math.cos(a * math.pi / 2 + .78), math.sin(a * math.pi / 2 + .78), 0); hose(b, [d * .0125 + A(0, 0, .180), d * .0160 + A(0, 0, .194), d * .0110 + A(0, 0, .207)], .0018, 'brass', 6)
    crystal(b, (0, 0, .222), Z, .0165, .088, 3, belly=.46); [crystal(b, A(math.cos(a) * .012, math.sin(a) * .012, .196), unit(A(math.cos(a) * .5, math.sin(a) * .5, 1)), .0055, .034, i + 5) for i, a in enumerate((.4, 2.4, 4.4))]


# ---------------------------------------------------------------- the spindle turret

def turret_base(b):
    """Four jointed legs, a bolted hub and the neck the head turns on (its pivot stands at .78)."""
    for i in range(4):
        a = rad(45 + 90 * i); d = A(math.cos(a), math.sin(a), 0); s = A(-math.sin(a), math.cos(a), 0); J = [d * .115 + Z * .455, d * .285 + Z * .395, d * .385 + Z * .245, d * .455 + Z * .050]
        for q in (1, -1): limb(b, J[0] + s * q * .019, J[1] + s * q * .019, s, .023, .019, .008, 'steel')
        box(b, (J[0] + J[1]) / 2, (np.linalg.norm(J[1] - J[0]) * .72, .026, .020), 'dark', [unit(J[1] - J[0]), s, np.cross(unit(J[1] - J[0]), s)]); limb(b, J[1], J[2], s, .021, .018, .024, 'steel')
        for q in (1, -1): limb(b, J[2] + s * q * .016, J[3] + s * q * .016, s, .019, .013, .008, 'steel')
        rod(b, lerp(J[2], J[3], .16), lerp(J[2], J[3], .62), .0100, 'brass'); rod(b, lerp(J[2], J[3], .50), J[3], .0065, 'steel'); joint(b, J[0], s, .029, .058); joint(b, J[1], s, .025, .056); joint(b, J[2], s, .022, .050); joint(b, J[3], s, .015, .044)
        rod(b, J[0] + Z * .030 + d * .02, J[1] + Z * .024 - d * .01, .0060, 'brass'); limb(b, J[1] + s * .017, J[2] + s * .017, s, .010, .009, .006, 'brass')
        box(b, J[3] - Z * .026, (.034, .030, .030), 'steel', [d, s, Z], .005); box(b, J[3] - Z * .041 + d * .012, (.105, .058, .014), 'steel', [d, s, Z], .005); [box(b, J[3] - Z * .044 + d * .070 + s * q * .017, (.040, .018, .010), 'dark', [unit(d + s * q * .18), unit(s - d * q * .18), Z], .004) for q in (1, -1)]; [bolt(b, J[3] - Z * .034 + d * x + s * q * .020, Z, .0042, 'brass') for x in (-.030, .042) for q in (1, -1)]
    lathe(b, (0, 0, .405), Z, [(.03, 0), (.075, 0), (.105, .020), (.118, .024), (.118, .040), (.100, .046), (.100, .062), (.122, .066), (.122, .084), (.112, .090), (.070, .094), (.062, .104), (.058, .110)], 'steel', 32); torus(b, (0, 0, .480), Z, .122, .0055, 'brass', 36, 8); torus(b, (0, 0, .437), Z, .118, .0045, 'brass', 36, 8)
    for i in range(12): a = i * math.pi / 6 + .26; bolt(b, A(math.cos(a) * .094, math.sin(a) * .094, .493), Z, .0055, 'brass')
    lathe(b, (0, 0, .500), Z, [(.050, 0), (.050, .036), (.060, .040), (.060, .064), (.050, .068), (.046, .072), (.046, .118), (.056, .122), (.056, .134), (.040, .138)], 'dark', 26); torus(b, (0, 0, .552), Z, .060, .0060, 'brass', 28, 8); lathe(b, (0, 0, .618), Z, [(.052, 0), (.062, .003), (.062, .017), (.052, .020)], 'brass', 26); hose(b, [A(-.05, -.075, .49), A(-.07, -.095, .55), A(-.045, -.07, .62), A(-.02, -.045, .645)], .0075, 'rubber', 9, .10)


def turret_head(b, kiln=False):
    """The gear box with its yoke. Needle: a brass cage that holds one long crystal spindle. Kiln: a flared brass nozzle full of coals."""
    lathe(b, (0, 0, -.125), Z, [(.040, 0), (.058, .004), (.058, .020), (.044, .026), (.036, .030)], 'brass', 24)
    for s in (1, -1): limb(b, A(s * .062, 0, -.100), A(s * .112, -.012, .020), X, .024, .034, .012, 'steel'); joint(b, A(s * .112, -.012, .020), X, .044, .026); [bolt(b, A(s * .125, -.012 + math.cos(k) * .031, .020 + math.sin(k) * .031), X * s, .0042, 'steel') for k in np.arange(6) * 1.047]
    box(b, (0, 0, -.100), (.130, .046, .020), 'steel', r=.006); box(b, (0, -.030, .020), (.182, .250, .150), 'dark', r=.012); box(b, (0, -.030, .098), (.150, .220, .014), 'steel', r=.005); box(b, (0, -.030, -.058), (.150, .200, .012), 'steel', r=.004)
    for y in (-.150, .090):   # brass bands round the box, with bolts
        for s in (1, -1): box(b, (s * .0925, y, .020), (.008, .022, .150), 'brass', r=.002); [bolt(b, A(s * .0965, y, z), X * s, .0048, 'steel') for z in (-.040, .020, .080)]
        box(b, (0, y, .096), (.188, .022, .008), 'brass', r=.002); box(b, (0, y, -.056), (.188, .022, .008), 'brass', r=.002); [bolt(b, A(x, y, .100), Z, .0048, 'steel') for x in (-.07, 0, .07)]
    for i in range(5): box(b, (0, -.110 + .035 * i, .107), (.090, .012, .006), 'dark', r=.002)
    # wheels on the right, a steel lid with a brass wheel on the left
    gear(b, A(.095, -.105, .052), X, .060, .014, 'brass', 26); gear(b, A(.096, -.040, .010), X, .030, .012, 'steel', 14); gear(b, A(.110, -.105, .052), X, .030, .010, 'steel', 14); lathe(b, A(-.092, -.080, .035), -X, [(.052, 0), (.052, .008), (.044, .014), (.020, .016), (.020, .024), (0, .025)], 'steel', 26); [bolt(b, A(-.100, -.080 + math.cos(k) * .044, .035 + math.sin(k) * .044), -X, .0042, 'brass') for k in np.arange(8) * .785]; gear(b, A(-.110, -.080, .035), -X, .026, .010, 'brass', 14)
    lathe(b, (0, -.155, .020), -Y, [(.055, 0), (.055, .014), (.046, .024), (.026, .030), (.026, .042), (.018, .048), (0, .049)], 'brass', 26); torus(b, (0, -.168, .020), Y, .050, .0045, 'steel', 28, 8)
    hose(b, [A(.05, -.16, .06), A(.085, -.215, .03), A(.075, -.20, -.05), A(.03, -.12, -.09)], .0085, 'rubber', 9, .12); hose(b, [A(-.05, -.16, .06), A(-.09, -.21, .035), A(-.085, -.19, -.045), A(-.035, -.11, -.09)], .0070, 'rubber', 9, .12); hose(b, [A(-.045, -.10, .11), A(-.050, -.06, .165), A(-.050, -.015, .170)], .0060, 'brass', 8)
    # the little sight tube and the lamp crystal on top
    lathe(b, (-.050, -.015, .152), Y, [(0, -.012), (.018, -.010), (.022, -.004), (.022, .052), (.026, .054), (.026, .066), (.021, .068), (.021, .078), (.016, .080)], 'steel', 20); torus(b, (-.050, .020, .152), Y, .0225, .0030, 'brass', 20, 6); box(b, (-.050, .010, .120), (.016, .040, .040), 'brass', r=.003); crystal(b, (-.050, .083, .152), Y, .0165, .070, 4)
    lathe(b, (.045, -.090, .104), Z, [(.022, 0), (.022, .008), (.016, .012), (.016, .024), (.020, .026), (.020, .036), (.015, .038)], 'brass', 18); shard(b, A(.045, -.090, .140), Z, .0125, .062, 6); [shard(b, A(.045 + x, -.090 + y, .138), unit(A(x * 30, y * 30, 1)), .006, .032, 7 + i) for i, (x, y) in enumerate(((.008, .006), (-.008, .005), (0, -.009)))]
    o = A(0, 0, -.040); at = lambda y, r=0., t=0.: o + A(math.cos(t) * r, y, math.sin(t) * r)
    if kiln:
        lathe(b, at(.085), Y, [(.060, 0), (.074, .004), (.074, .018), (.056, .024), (.050, .050), (.062, .056), (.062, .068), (.050, .074), (.048, .110), (.060, .160), (.082, .225), (.092, .262), (.098, .268), (.098, .282), (.088, .284), (.074, .250), (.050, .190), (.040, .150)], 'brass', 32); lathe(b, at(.225), Y, [(.045, 0), (.030, .010), (0, .012)], 'core', 20); torus(b, at(.345), Y, .080, .0050, 'steel', 30, 8)
        for i in range(8): t = i * math.pi / 4 + .39; bolt(b, at(.103, .064, t), Y, .0052, 'steel'); box(b, at(.262, .078, t), (.006, .090, .016), 'steel', [A(math.cos(t + 1.57), 0, math.sin(t + 1.57)), unit(A(math.cos(t) * .40, 1, math.sin(t) * .40)), unit(A(math.cos(t), -.40, math.sin(t)))], .002)
        for s in (1, -1): ar.tank(b, A(s * .125, .100, -.030), Y, .030, .120, 'steel', 'brass', None); hose(b, [A(s * .125, .185, -.030), A(s * .120, .225, -.035), A(s * .070, .235, -.040), A(s * .046, .215, -.040)], .0070, 'brass', 8)
        for i in range(4): t = i * math.pi / 2 + .78; shard(b, at(.225, .018, t), unit(A(math.cos(t) * .35, 1, math.sin(t) * .35)), .010, .070, 20 + i)
        return
    lathe(b, at(.085), Y, [(.060, 0), (.074, .004), (.074, .018), (.058, .024), (.046, .030), (.040, .036), (.040, .050), (.030, .054), (0, .054)], 'brass', 30); [bolt(b, at(.103, .065, i * math.pi / 4), Y, .0052, 'steel') for i in range(8)]
    for i in range(6): t = i * math.pi / 3 + .52; rod(b, at(.100, .053, t), at(.315, .053, t), .0085, 'brass', 12); torus(b, at(.160, .053, t), Y, .0088, .0022, 'steel', 12, 5); torus(b, at(.262, .053, t), Y, .0088, .0022, 'steel', 12, 5)
    for y, m in ((.196, 'steel'), (.300, 'brass')): lathe(b, at(y), Y, [(.042, 0), (.064, 0), (.067, .003), (.067, .012), (.064, .015), (.042, .015), (.042, 0)], m, 30)
    for i in range(3): t = i * 2.094 + .1; hose(b, [at(.312, .046, t), at(.340, .047, t), at(.366, .037, t), at(.384, .028, t)], .0046, 'brass', 8)
    crystal(b, at(.300), Y, .034, .330, 11, 7, .52); needle = [(.0120, 0), (.0135, .030), (.0085, .062), (.0100, .078), (.0058, .110), (.0046, .190), (0, .236)]; b.wear(*spun(at(.420), Y, needle, 6), 'glow'); [crystal(b, at(.372, .024, t), unit(A(math.cos(t) * .55, 1, math.sin(t) * .55)), .0085, .074, 12 + i) for i, t in enumerate((.6, 2.7, 4.8))]


# ---------------------------------------------------------------- the skitter mine

def mine_body(b):
    """A brass beetle: wing cases half open over a caged crystal, a riveted collar, lens eyes and feelers. Its middle lies at z .16."""
    b.wear(*egg((0, -.030, .118), (.128, .205, .052), 30, 16), 'dark')
    for i in range(6): y = -.17 + .055 * i; h = math.sqrt(max(0, 1 - ((y + .03) / .205) ** 2)); hose(b, [A(-.128 * h, y, .118), A(-.075 * h, y, .080), A(0, y, .066), A(.075 * h, y, .080), A(.128 * h, y, .118)], .0045, 'steel', 7)
    # wing cases: each swings out and up from the front
    for m in (1, -1):
        E = ell((0, 0, 0), (.150, .185, .128)); R = gl.turn(Z, -m * 9) @ gl.turn(Y, m * 13); o = A(m * .010, -.055, .120); b.at(o, R.T); lo, hi = (3, 97) if m > 0 else (-97, -3); f = lambda t, a=lo, c=hi, m=m: a if m < 0 else a; plate(b, E, (lo, hi), (-.965, lambda x, m=m: .60 - .44 * np.clip((1 - x * m) / 2, 0, 1) ** 1.6), 'brass', lift=.004, nu=20, nv=20, thick=.006, rim_=(.008, .0028), bulge=.004, dent=.0008, shape=lambda x, t, m=m: -.0032 * (bell((x * m + .62), .035) + bell((x * m - .02), .03)) * np.clip(np.minimum(t, 1 - t) * 9, 0, 1))
        for v in (-.55, -.15, .28, .46): rivet(b, E.on(m * 91, v, .006), E.nrm(m * 91, v), .0042, 'steel')
        q = E.on(m * 34, -.12, .0085); n = E.nrm(m * 34, -.12); torus(b, q, n, .012, .0016, 'steel', 16, 5); [hose(b, [q + y * .012 * s, q + y * .026 * s + x * .010, q + y * .040 * s - x * .004], .0014, 'steel', 5) for x, y in [ar.frame(n)[:2]] for s in (1, -1)]; b.at((0, 0, 0))
    # what lies under them: ribs, a brass cradle and the charge
    for i in range(5): y = -.120 + .046 * i; r = .070 - .006 * abs(i - 2); hose(b, [A(-r, y, .128), A(-r * .82, y, .168), A(-r * .35, y, .192), A(r * .35, y, .192), A(r * .82, y, .168), A(r, y, .128)], .0042, 'brass', 7)
    hose(b, [A(0, .07, .19), A(0, -.03, .198), A(0, -.14, .186)], .0050, 'brass', 7); ball(b, (0, .000, .150), .056, 'core', 16, (.95, 1.30, .74)); crystal(b, (0, .012, .200), unit(A(.12, 1, .10)), .036, .150, 21, 7, .5); [shard(b, A(x, y, .150), unit(A(x * 9, .1, 1)), .013, .056, 30 + i) for i, (x, y) in enumerate(((.036, -.035), (-.038, -.04), (.034, .042), (-.034, .040), (.006, -.085)))]
    # collar plate over the shoulders, then the head
    C = ell((0, .110, .118), (.134, .092, .092)); plate(b, C, (-94, 94), (-.45, .70), 'steel', lift=.004, nu=28, nv=10, thick=.006, rim_=(.010, .0032), trim='brass', dent=.0008, ridge=(.004, .05)); [rivet(b, C.on(u, v, .0085), C.nrm(u, v), .0045, 'brass') for u in (-78, -48, -18, 18, 48, 78) for v in (-.26, .52)]
    for m in (1, -1): pl = [C.on(m * a, v, .0062) for a, v in ((22, .02), (40, .20), (62, .06), (50, -.10))]; hose(b, pl, .0016, 'brass', 5)
    H = ell((0, .205, .112), (.070, .062, .054)); plate(b, H, (-120, 120), (-.70, .86), 'steel', lift=.0, nu=24, nv=9, thick=.004, rim_=(.006, .002), dent=.0006); b.wear(*egg((0, .205, .110), (.066, .058, .050), 20, 12), 'dark'); plate(b, H, (-30, 30), (-.10, .80), 'brass', lift=.004, nu=10, nv=6, rim_=(.005, .002)); torus(b, (0, .172, .112), Y, .066, .0060, 'brass', 26, 7)
    for m in (1, -1):
        p, n = A(m * .050, .232, .128), unit(A(m * .72, .62, .22)); lathe(b, p, n, [(.024, -.014), (.027, -.004), (.027, .006), (.022, .009), (.0205, .004)], 'brass', 22); lathe(b, p, n, [(.0210, .003), (.0185, .009), (.0120, .0135), (0, .0155)], 'lens', 20, hard=False)
        hose(b, [A(m * .026, .258, .100), A(m * .046, .292, .082), A(m * .036, .322, .066), A(m * .016, .330, .058)], .0055, 'steel', 7); joint(b, A(m * .046, .292, .082), Z, .0085, .014); shard_(b, A(m * .016, .330, .058), unit(A(-m * .5, .5, -.35)), .0042, .022)
        hose(b, [A(m * .030, .245, .150), A(m * .052, .290, .176), A(m * .078, .318, .170)], .0032, 'brass', 6); hose(b, [A(m * .078, .318, .170), A(m * .098, .345, .138)], .0026, 'steel', 6); ball(b, (m * .078, .318, .170), .0055, 'brass', 8)
    hose(b, [A(-.03, .262, .092), A(0, .275, .086), A(.03, .262, .092)], .0060, 'steel', 7)


def spun(p, d, prof, n):
    """A turned shape as plain points and faces, for clear parts that keep their flat faces."""
    x, y, d = ar.frame(d); a = np.arange(n) * 2 * math.pi / n; V = np.concatenate([p + d * z + (np.cos(a)[:, None] * x + np.sin(a)[:, None] * y) * r for r, z in prof]); F = gl.tris(np.array([(j * n + i, j * n + (i + 1) % n, (j + 1) * n + (i + 1) % n, (j + 1) * n + i) for j in range(len(prof) - 1) for i in range(n)])); g = np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]]); F, g = F[np.linalg.norm(g, axis=1) > 1e-11], g[np.linalg.norm(g, axis=1) > 1e-11]; c = V[F].mean(1) - p; return V, F if (g * (c - (c @ d)[:, None] * d)).sum() > 0 else F[:, ::-1]


def shard_(b, p, d, r, h): lathe(b, p, d, [(r, -.002), (r * .8, h * .4), (0, h)], 'steel', 7)
def egg(c, R, n, m):
    a = np.linspace(0, math.pi, m); t = np.arange(n) * 2 * math.pi / n; V = np.array([[math.sin(i) * math.cos(j), -math.cos(i), math.sin(i) * math.sin(j)] for i in a for j in t]) * np.array(R) + c; F = np.array([(i * n + j, (i + 1) * n + j, (i + 1) * n + (j + 1) % n, i * n + (j + 1) % n) for i in range(m - 1) for j in range(n)]); return V, F


def mine_legs(b, which):
    """Three of the six legs (one front, one middle, one back, sides changing), so two groups can step in turn."""
    for i, (y, a) in enumerate(((.105, 38), (.010, -2), (-.090, -36))):
        m = (1 if (i % 2 == 0) == (which == 0) else -1); d = A(m * math.cos(rad(a)), math.sin(rad(a)), 0); s = np.cross(Z, d); J = [A(m * .095, y, .100), A(m * .105, y, .100) + d * .070 + Z * .052, A(m * .105, y, .100) + d * .168 + Z * .022, A(m * .105, y, .100) + d * .218 - Z * .100]
        limb(b, J[0], J[1], s, .017, .015, .022, 'steel'); joint(b, J[0], s, .020, .032); [limb(b, J[1] + s * q * .013, J[2] + s * q * .013, s, .019, .014, .007, 'brass') for q in (1, -1)]; limb(b, J[1], J[2], s, .012, .010, .018, 'dark'); joint(b, J[1], s, .018, .038); joint(b, J[2], s, .0145, .034)
        L = [lerp(J[2], J[3], t) - d * .020 * math.sin(math.pi * t) for t in np.linspace(0, 1, 7)]; hose(b, L[:5], .0125, 'steel', 8); hose(b, L[1:4], .0142, 'brass', 8); lathe(b, L[4], L[6] - L[4], [(.0128, -.004), (.0135, .002), (.0095, .018), (0, np.linalg.norm(L[6] - L[4]) * 1.10)], 'dark', 10)


# ---------------------------------------------------------------- the lattice shield: a folded lazy arm that opens to 3.2 m

def shield(b):
    """A low folding rail: a lens block in the middle, two arms on each side with brass hinges, and the slit the light comes from."""
    for m in (1, -1):
        for i, (x0, x1, y) in enumerate(((.13, .86, -.028), (.84, 1.56, .028))):
            p, q = A(m * x0, y, .070), A(m * x1, y, .070); box(b, (p + q) / 2, (abs(x1 - x0), .044, .074), 'steel', r=.010); box(b, (p + q) / 2 + A(0, 0, .040), (abs(x1 - x0) - .10, .024, .010), 'dark', r=.003); box(b, (p + q) / 2 + A(0, 0, .0425), (abs(x1 - x0) - .14, .0085, .010), 'core', r=.002)
            for t in (.18, .50, .82): c = lerp(p, q, t); box(b, c, (.036, .052, .082), 'brass', r=.006); [bolt(b, c + A(0, s * .027, z), A(0, s, 0), .0050, 'steel') for s in (1, -1) for z in (-.022, .022)]
            for s in (1, -1): box(b, (p + q) / 2 + A(0, s * .0235, -.012), (abs(x1 - x0) * .86, .004, .016), 'dark', r=.0015); hose(b, [lerp(p, q, .2) + A(0, s * .026, .020), lerp(p, q, .5) + A(0, s * .030, .022), lerp(p, q, .8) + A(0, s * .026, .020)], .0040, 'brass', 7)
        for x, r in ((.13, .050), (.85, .056), (1.56, .050)): c = A(m * x, 0, .070); joint(b, c, Y, r, .118, 'steel', 'brass'); [lathe(b, c + A(0, s * .059, 0), A(0, s, 0), [(r * .72, -.002), (r * .72, .006), (r * .50, .010), (r * .34, .010), (r * .34, .016), (0, .017)], 'brass', 22) for s in (1, -1)]; torus(b, c, Y, r * 1.01, .0045, 'brass', 26, 7)
        c = A(m * 1.585, 0, .035); box(b, c + A(0, -.05, -.020), (.090, .300, .026), 'steel', r=.007); box(b, c + A(0, -.05, .000), (.052, .250, .016), 'brass', r=.004); [bolt(b, c + A(0, y, .008), Z, .0065, 'steel') for y in (-.16, -.10, .04)]; [box(b, c + A(0, y, -.030), (.10, .040, .012), 'rubber', r=.004) for y in (-.17, .07)]
        for x in (.45, 1.22): box(b, (m * x, 0, .020), (.060, .140, .024), 'dark', r=.006)
    lens_block(b)


def lens_block(b):
    """The block in the middle: a hooded lens in front, a glass prism on top, latches."""
    box(b, (0, 0, .082), (.250, .150, .125), 'steel', r=.014); box(b, (0, 0, .150), (.200, .120, .016), 'brass', r=.005); box(b, (0, 0, .158), (.165, .088, .012), 'dark', r=.003)
    V = np.array([(-.072, -.034, .160), (.072, -.034, .160), (.072, .034, .160), (-.072, .034, .160), (-.050, -.016, .190), (.050, -.016, .190), (.050, .016, .190), (-.050, .016, .190)]); b.wear(V, np.array([(0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7), (4, 5, 6, 7)]), 'glow')
    lathe(b, (0, .072, .082), Y, [(.052, 0), (.056, .004), (.056, .020), (.048, .026), (.048, .034), (.040, .036), (.036, .026)], 'brass', 30); lathe(b, (0, .072, .082), Y, [(.038, .022), (.030, .030), (.016, .035), (0, .0365)], 'lens', 24, hard=False); [bolt(b, A(math.cos(k) * .052, .091, .082 + math.sin(k) * .052), Y, .0040, 'steel') for k in np.arange(8) * .785]
    for x in (1, -1): [bolt(b, A(x * .108, .076, z), Y, .0065, 'brass') for z in (.040, .124)]; box(b, (x * .090, -.078, .085), (.036, .012, .070), 'brass', r=.003); box(b, (x * .090, -.086, .100), (.022, .008, .030), 'steel', r=.002); rod(b, A(x * .072, -.088, .066), A(x * .108, -.088, .066), .0055, 'steel'); box(b, (x * .127, 0, .082), (.008, .120, .090), 'brass', r=.003)


# ---------------------------------------------------------------- the vapor drum

def drum(b):
    """A pressure drum: brass domes, steel hoops and staves, glass between them and a barred window over the green light."""
    r = .125
    lathe(b, (0, 0, -.155), Z, [(0, -.034), (.050, -.034), (.056, -.030), (.080, -.022), (.108, -.004), (.122, .020), (.126, .034), (.126, .040)], 'brass', 40); lathe(b, (0, 0, .115), Z, [(.126, 0), (.126, .006), (.122, .020), (.108, .044), (.084, .060), (.074, .064), (.074, .070), (.060, .073), (.060, .066), (0, .064)], 'brass', 40)
    for z in (-.112, .108): lathe(b, (0, 0, z), Z, [(r * .98, -.017), (r * 1.055, -.017), (r * 1.085, -.013), (r * 1.085, .013), (r * 1.055, .017), (r * .98, .017)], 'steel', 40); [rivet(b, A(math.cos(k) * r * 1.083, math.sin(k) * r * 1.083, z), A(math.cos(k), math.sin(k), 0), .0060, 'steel') for k in np.arange(16) * math.pi / 8 + .196]
    lathe(b, (0, 0, 0), Z, [(0, -.098), (.016, -.098), (.022, -.080), (.018, -.045), (.024, .010), (.017, .060), (.021, .084), (.014, .098), (0, .098)], 'core', 12); lathe(b, (0, 0, 0), Z, [(r * .955, -.100), (r * .955, .100)], 'glass', 40)
    S = Shape(lambda u, v: np.stack([np.sin(np.radians(u)) * r, np.cos(np.radians(u)) * r, v], -1), lambda u, v: np.stack([0 * u, 0 * u, v], -1), 2., .01)
    for i in range(8):
        a = 22.5 + 45 * i; plate(b, S, (a - 7.5, a + 7.5), (-.098, .096), 'steel', lift=.003, nu=5, nv=4, thick=.010, rim_=(.004, .0014)); [rivet(b, S.on(a, z, .0045), S.nrm(a, z), .0048, 'brass') for z in (-.080, -.027, .027, .080)]
        if i not in (3, 7): q = [S.on(a + 7.5 + t * 30, 0, -.002) for t in np.linspace(0, 1, 6)]; hose(b, q, .0052, 'steel', 7)
    for i in range(8):
        a = rad(22.5 + 45 * i); d = A(math.sin(a), math.cos(a), 0); s = A(math.cos(a), -math.sin(a), 0)
        for P in ([(.128, .118), (.1265, .132), (.112, .1575), (.088, .1745), (.076, .181)], [(.128, -.126), (.1245, -.139), (.110, -.160), (.082, -.179), (.058, -.1885)]):
            w = .0085; L = [d * (q + e * .0022) + Z * (z + e * .0022 * (1 if P[0][1] > 0 else -1)) for q, z in P for e in (1,)]; V = np.concatenate([[c + s * w, c + s * w * .7 + unit(d + Z * (1 if P[0][1] > 0 else -1)) * .0045, c - s * w * .7 + unit(d + Z * (1 if P[0][1] > 0 else -1)) * .0045, c - s * w] for c in L]); F = np.array([(j * 4 + k, j * 4 + k + 1, j * 4 + k + 5, j * 4 + k + 4) for j in range(len(L) - 1) for k in range(3)]); T = gl.tris(F); g = np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]]); T = T if (g * (V[T].mean(1))).sum() > 0 else T[:, ::-1]; b.wear(V, T, 'steel'); rivet(b, L[2] + unit(d + Z * (1.3 if P[0][1] > 0 else -1.3)) * .0040, unit(d * .75 + Z * (1 if P[0][1] > 0 else -1)), .0048, 'brass')
    # front and back window: a brass frame, a net of wire and the light behind it
    for a in (0, 180):
        for u0, u1, v0, v1 in ((a - 21, a - 14.5, -.074, .074), (a + 14.5, a + 21, -.074, .074), (a - 21, a + 21, .062, .078), (a - 21, a + 21, -.078, -.062)): plate(b, S, (u0, u1), (v0, v1), 'brass', lift=.010, nu=8, nv=6, thick=.014, rim_=(.003, .0014))
        plate(b, S, (a - 15.5, a + 15.5), (-.066, .066), 'core', lift=-.004, nu=8, nv=3, thick=.002, rim_=None); [rivet(b, S.on(a + u, v, .012), S.nrm(a + u, v), .0048, 'steel') for u in (-17.7, 17.7) for v in (-.070, 0, .070)]
        if b.small:
            for k in range(-9, 10): L = [(u, (u * .0022 * 2.2) + k * .0155) for u in np.linspace(-15.5, 15.5, 7)]; [hose(b, W, .0011, 'dark', 4) for sg in (1, -1) for W in [[S.on(a + u * sg, v, .0045) for u, v in L if abs(v) < .066]] if len(W) > 1]
    # lid: a valve wheel, a bent pipe and two chimneys that let the vapour out
    lathe(b, (0, 0, .180), Z, [(.060, 0), (.060, .010), (.052, .014), (.050, .008), (.030, .008)], 'steel', 32); torus(b, (0, 0, .200), Z, .046, .0068, 'brass', 32, 8); [box(b, A(math.cos(k) * .023, math.sin(k) * .023, .198), (.046, .010, .008), 'brass', [A(math.cos(k), math.sin(k), 0), A(-math.sin(k), math.cos(k), 0), Z], .003) for k in np.arange(5) * 1.2566]; lathe(b, (0, 0, .186), Z, [(.013, 0), (.013, .018), (.008, .022), (0, .023)], 'steel', 12)
    lathe(b, (0, 0, .182), Z, [(.045, 0), (.045, .003), (0, .0035)], 'core', 20); hose(b, [A(.045, -.060, .165), A(.050, -.066, .205), A(.030, -.058, .226), A(.002, -.040, .222)], .0095, 'brass', 10); lathe(b, A(.002, -.040, .222), unit(A(-.8, .5, -.1)), [(.0095, -.004), (.0130, 0), (.0130, .008), (.0090, .010)], 'steel', 12)
    for m in (1, -1): d = unit(A(m * .62, 0, .78)); p = A(m * .092, 0, .148); lathe(b, p, d, [(.026, -.010), (.026, .006), (.021, .010), (.019, .026), (.024, .029), (.024, .040), (.018, .042), (.016, .030)], 'brass', 22); lathe(b, p, d, [(.017, .036), (.010, .041), (0, .042)], 'core', 16); [bolt(b, p + d * .006 + (ar.frame(d)[0] * math.cos(k) + ar.frame(d)[1] * math.sin(k)) * .0225, d, .0030, 'steel') for k in np.arange(6) * 1.047]


# ---------------------------------------------------------------- the moth drone

def drone_body(b):
    """Steel rings for a tail, a brass chest, lens eyes, feelers, four arms with ring guards and small folded legs."""
    R = [(.044, .014), (.049, -.024), (.050, -.064), (.047, -.104), (.041, -.142), (.032, -.178), (.021, -.210)]
    for i, (r, y) in enumerate(R): lathe(b, (0, y - .010, -.004 - .0016 * i * i * .5), unit(A(0, -1, -.035 * i)), [(r * .84, -.022), (r * .98, -.018), (r, -.010), (r * .985, .010), (r * .90, .016), (r * .80, .018)], 'steel', 26); torus(b, (0, y - .020, -.004 - .0008 * i * i), Y, r * .955, .0024, 'brass', 26, 6)
    lathe(b, (0, -.228, -.034), unit(A(0, -1, -.25)), [(.016, -.006), (.018, 0), (.014, .012), (.006, .024), (0, .026)], 'brass', 14); [rivet(b, A(math.sin(k) * r, y - .012, math.cos(k) * r - .004), A(math.sin(k), 0, math.cos(k)), .0028, 'brass') for r, y in R[:4] for k in (-1.2, -.5, .5, 1.2)]
    C = ell((0, .062, .004), (.066, .066, .062)); b.wear(*egg((0, .062, .002), (.062, .062, .058), 24, 14), 'dark')
    for m in (1, -1): plate(b, C, tuple(sorted((m * 4, m * 88))), (-.86, .80), 'brass', lift=.003, nu=14, nv=12, thick=.005, rim_=(.006, .0022), dent=.0006); plate(b, C, tuple(sorted((m * 92, m * 150))), (-.70, .60), 'steel', lift=.002, nu=8, nv=8, rim_=(.005, .002)); [rivet(b, C.on(m * u, v, .0055), C.nrm(m * u, v), .0032, 'steel') for u, v in ((14, -.62), (14, .55), (78, -.55), (78, .5), (46, .68))]
    lathe(b, C.on(0, -.05, .001), Z, [(.020, 0), (.020, .006), (.014, .009), (.012, .006)], 'steel', 20); lathe(b, C.on(0, -.05, .001), Z, [(.0135, .005), (.007, .0095), (0, .0105)], 'core', 14, hard=False)
    lathe(b, (0, .050, -.054), -Z, [(.026, -.006), (.028, .002), (.028, .008), (.022, .011), (.020, .006)], 'brass', 22); lathe(b, (0, .050, -.054), -Z, [(.0205, .005), (.014, .012), (0, .015)], 'core', 16, hard=False)
    lathe(b, (0, .118, .000), Y, [(.044, -.012), (.048, -.006), (.048, .004), (.040, .008)], 'steel', 24); b.wear(*egg((0, .150, -.004), (.045, .038, .038), 22, 12), 'steel'); H = ell((0, .150, -.004), (.045, .038, .038)); plate(b, H, (-34, 34), (-.40, .72), 'brass', lift=.002, nu=8, nv=7, rim_=(.004, .0016))
    for m in (1, -1):
        p, n = A(m * .034, .166, .008), unit(A(m * .70, .66, .20)); lathe(b, p, n, [(.024, -.014), (.027, -.004), (.027, .006), (.0225, .009), (.021, .003)], 'brass', 24); lathe(b, p, n, [(.0215, .002), (.0190, .010), (.0120, .0155), (0, .0178)], 'lens', 22, hard=False)
        hose(b, [A(m * .012, .182, .012), A(m * .024, .214, .038), A(m * .048, .236, .052)], .0022, 'brass', 6); [hose(b, [lerp(A(m * .024, .214, .038), A(m * .048, .236, .052), t), lerp(A(m * .024, .214, .038), A(m * .048, .236, .052), t) + A(m * .012, -.004, .014) * (1.2 - t * .5)], .0010, 'brass', 4) for t in ((.2, .4, .6, .8, 1.) if b.small else ())]
        hose(b, [A(m * .010, .184, -.022), A(m * .018, .200, -.036), A(m * .008, .206, -.046)], .0034, 'steel', 6)
        for i, (y, a) in enumerate(((.105, 34), (.055, 2), (.005, -30))): d = A(m * math.cos(rad(a)), math.sin(rad(a)), 0); s = np.cross(Z, d); J = [A(m * .036, y, -.040), A(m * .036, y, -.040) + d * .050 - Z * .004, A(m * .036, y, -.040) + d * .072 - Z * .070, A(m * .036, y, -.040) + d * .098 - Z * .080]; hose(b, J[:2], .0080, 'steel', 7); hose(b, J[1:3], .0066, 'brass', 7); hose(b, J[2:], .0044, 'steel', 6); joint(b, J[1], s, .0110, .018); joint(b, J[2], s, .0085, .014)
        ball(b, C.on(m * 40, -.10, .004), .0125, 'steel', 12); ball(b, C.on(m * 46, -.52, .004), .0110, 'steel', 12)
    for i in range(4):   # arm, motor and ring guard (the blades are a part of their own that spins)
        a = rad(45 + 90 * i); d = A(math.sin(a), math.cos(a), 0); s = np.cross(Z, d); p = d * .052 + A(0, .030, .004); q = d * .300 + Z * .022; e = q - d * .088; g = unit(e - p); rod(b, p, e, .0095, 'steel', 12); [lathe(b, lerp(p, e, t), g, [(.0095, -.009), (.0145, -.007), (.0145, .007), (.0095, .009)], 'brass', 14) for t in (.10, .52, .94)]; hose(b, [p + Z * .014, lerp(p, e, .5) + Z * .017, e + Z * .012], .0026, 'brass', 6)
        lathe(b, q, Z, [(.081, -.024), (.088, -.024), (.0915, -.020), (.0915, .022), (.088, .026), (.081, .026), (.078, .021), (.078, -.019), (.081, -.024)], 'brass', 36); lathe(b, q, Z, [(.0918, -.012), (.0950, -.009), (.0950, .011), (.0918, .014)], 'steel', 36); [box(b, q + (d * math.cos(k) + s * math.sin(k)) * .048 - Z * .011, (.072, .0085, .005), 'steel', [d * math.cos(k) + s * math.sin(k), s * math.cos(k) - d * math.sin(k), Z], .002) for k in (0, 1.5708, 3.1416, 4.7124)]
        lathe(b, q, Z, [(.016, -.024), (.019, -.020), (.019, -.004), (.014, .002), (.006, .004), (.006, .014)], 'steel', 16); [rivet(b, q + (d * math.cos(k) + s * math.sin(k)) * .0948 + Z * .001, d * math.cos(k) + s * math.sin(k), .0032, 'brass') for k in np.arange(12) * .5236]


def drone_rotor(b):
    """Four twisted blades on a nose cone; turns round z."""
    lathe(b, (0, 0, -.004), Z, [(.010, 0), (.0135, .003), (.0135, .009), (.008, .016), (0, .019)], 'brass', 14)
    for i in range(4):
        a = i * math.pi / 2; d = A(math.cos(a), math.sin(a), 0); s = A(-math.sin(a), math.cos(a), 0); V = []; F = []
        for j, t in enumerate(np.linspace(0, 1, 5)): c = d * lerp(.010, .076, t); w = lerp(.008, .0135, math.sin(math.pi * min(1, t * .75 + .15))); h = lerp(.007, .0025, t); V += [c + s * w + Z * h, c - s * w - Z * h, c + s * w + Z * (h - .0016), c - s * w - Z * (h + .0016)]
        for j in range(4): o = j * 4; F += [(o, o + 1, o + 5, o + 4), (o + 3, o + 2, o + 6, o + 7), (o + 1, o + 3, o + 7, o + 5), (o + 2, o, o + 4, o + 6)]
        F += [(16, 17, 19, 18)]; V, F = np.array(V), np.array(F); b.wear(V, F if (np.cross(V[F[0][1]] - V[F[0][0]], V[F[0][2]] - V[F[0][0]]))[2] > 0 else F[:, ::-1], 'steel')


def drone_wing(b, back=False):
    """One right wing on its hinge (0,0,0): brass veins with thin panes between them. The left one is its mirror image."""
    L, W = (.330, .115) if not back else (.240, .085); lean = rad(24 if not back else 52); rise = rad(17 if not back else 12)
    f = lambda t, u: (lambda x, y: A(x * math.cos(lean) * math.cos(rise) + y * math.sin(lean), -x * math.sin(lean) + y * math.cos(lean), x * math.sin(rise) + .006 * math.sin(6 * t + 3 * u) - .02 * t * t))(L * t, W * ((.50 * math.sin(math.pi * min(1., t * .93 + .06)) ** .75) * (u * 2 - 1) + .16 * t - .04))
    P = lambda t, u: f(t, u); N = 15 if b.small else 7; T = np.linspace(0, 1, N)
    V = np.array([P(t, u) for t in T for u in (0, .33, .66, 1)]); F = np.array([(i * 4 + j, i * 4 + j + 1, i * 4 + j + 5, i * 4 + j + 4) for i in range(N - 1) for j in range(3)]); b.k.add(V @ b.R.T + b.o, F, .5, True, 'glass')
    hose(b, [P(t, 1) for t in T], .0034, 'brass', 7); hose(b, [P(t, 0) for t in T], .0026, 'brass', 6)
    for u, t1 in ((.36, .93), (.64, .97)): hose(b, [P(t, u + .05 * math.sin(4 * t)) for t in np.linspace(.03, t1, 9)], .0020, 'brass', 5)
    if b.small:
        for i, (t, u0, u1, k) in enumerate(((.18, 0, .36, .03), (.26, .64, 1, .05), (.36, .0, .36, .05), (.42, .36, .64, -.04), (.50, .64, 1, .05), (.58, 0, .38, .05), (.62, .38, .66, .04), (.72, .66, 1, .05), (.78, .0, .4, .05), (.84, .38, .66, -.03), (.90, .6, 1, .03))): hose(b, [P(t, u0), P(t + k * .6, (u0 + u1) / 2), P(t + k, u1)], .0014, 'brass', 5)
    ball(b, (0, 0, 0), .0105, 'steel', 12); hose(b, [A(0, 0, 0), P(.04, .5), P(.12, .5)], .0056, 'steel', 7)


PARTS = {'gadget_scanner': scanner, 'gadget_turret_base': turret_base, 'gadget_turret_needle': turret_head, 'gadget_turret_kiln': lambda b: turret_head(b, True), 'gadget_mine_body': mine_body, 'gadget_mine_legs_a': lambda b: mine_legs(b, 0), 'gadget_mine_legs_b': lambda b: mine_legs(b, 1),
         'gadget_shield': shield, 'gadget_shield_lens': lens_block, 'gadget_drum': drum, 'gadget_drone_body': drone_body, 'gadget_drone_rotor': drone_rotor, 'gadget_drone_wing': drone_wing, 'gadget_drone_wing_back': lambda b: drone_wing(b, True)}


def make(name, fn, folder, lods=2, reach=.10, samples=20):
    """Lays out every level, bakes shade and edge wear at ten times the size and writes the LKM1 file."""
    res = []
    for lod in range(lods):
        k = kitlib.Kit(3, lod); fn(G(k)); V, T, rnd, sm, sl, uv, pc = k.arrays(); nm = np.concatenate(k.nm); e = np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]]); ok = np.linalg.norm(e, axis=1) > 1e-12; T, sm, sl, pc = T[ok], sm[ok], sl[ok], pc[ok]
        N, _ = kitlib._corner(V * SCALE, T, sm); own = np.isfinite(nm[T[:, 0], 0]); N[own] = nm[T[own]]; a, w = kitlib.bake(V * SCALE, T, N, reach * SCALE, samples if lod == 0 else 10, False, pc); C = np.ones((len(T), 3, 4)); C[..., 0] = a ** 1.25 if lod == 0 else .3 + .7 * a; C[..., 1] = w if lod == 0 else .5 + (w - .5) * .4; C[..., 2] = rnd[T]; res.append((V, T, N, C, sl, k.slots, uv))
    os.makedirs(folder, exist_ok=True); p = os.path.join(folder, name + '.bytes'); kitlib.write(p, res); print('KIT', name, 'tris', [len(r[1]) for r in res], 'kb', os.path.getsize(p) // 1024, 'lo', res[0][0].min(0).round(3), 'hi', res[0][0].max(0).round(3), flush=True); return res[0]


# ---------------------------------------------------------------- pictures: every gadget put together, seen as in the owner's picture

def turned(r, R=np.eye(3), o=(0, 0, 0), flip=False):
    V, T, N, C, sl, names, uv = r; M = np.asarray(R) @ np.diag([-1., 1, 1]) if flip else np.asarray(R); V, N = V @ M.T + np.asarray(o), N @ M.T; return (V, T[:, ::-1], N[:, ::-1], C[:, ::-1], sl, names, uv) if flip else (V, T, N, C, sl, names, uv)


def whole(name, r):
    t = lambda n, **k: turned(r[n], **k)
    if name == 'scanner': return [t('gadget_scanner', R=gl.turn(Y, 57) @ gl.turn(Z, 14))], (0, 0, .0), .46
    if name in ('turret', 'kiln'): return [t('gadget_turret_base'), t('gadget_turret_needle' if name == 'turret' else 'gadget_turret_kiln', o=(0, 0, .78))], (0, .06, .47), 1.36
    if name == 'mine': return [t('gadget_mine_body'), t('gadget_mine_legs_a'), t('gadget_mine_legs_b')], (0, 0, .11), .80
    if name == 'shield': return [t('gadget_shield')], (.42, 0, .1), 1.25
    if name == 'drum': return [t('gadget_drum')], (0, 0, .02), .52
    w = []
    for m in (0, 1): s = -1 if m else 1; w += [t('gadget_drone_wing', o=(s * .040, .055, .052), flip=bool(m)), t('gadget_drone_wing_back', o=(s * .042, .028, .046), flip=bool(m))]
    return [t('gadget_drone_body')] + [t('gadget_drone_rotor', o=(math.sin(rad(45 + 90 * i)) * .3, math.cos(rad(45 + 90 * i)) * .3, .040), R=gl.turn(Z, 20 * i)) for i in range(4)] + w, (0, .02, .0), .80


TINT = {'scanner': '#7fc4ff', 'turret': '#bfe6ff', 'kiln': '#ff7a2a', 'mine': '#bfe0ff', 'shield': '#8fe0ff', 'drum': '#5dff8a', 'drone': '#9fdcff'}
CORE = {'mine': '#ff9a40', 'kiln': '#ff7a2a'}


def picture(name, r, folder, threads=6, spp=48, view=None):
    parts, look, size = whole(name, r); sc = bpy.context.scene
    for o in list(bpy.data.objects): bpy.data.objects.remove(o, do_unlink=True)
    base = {'steel': 'steel#33363b', 'brass': 'trim#7d5a2a', 'dark': 'dark#1d1e21', 'rubber': 'rubber#141416', 'glow': 'crystal' + TINT[name], 'core': 'glow' + CORE.get(name, TINT[name]), 'lens': 'crystal' + ('#7cc8ff' if name != 'drum' else TINT[name]), 'glass': 'glass'}; mats = {}
    for V, T, N, C, sl, names, uv in parts:
        me = bpy.data.meshes.new('m'); me.from_pydata(V.tolist(), [], T.tolist()); me.update(); me.polygons.foreach_set('use_smooth', [True] * len(T)); a = me.color_attributes.new('c', 'FLOAT_COLOR', 'CORNER'); col = C.reshape(-1, 4).copy(); col[:, 2] = .35; a.data.foreach_set('color', col.astype(np.float32).ravel())
        for n in names:
            if n not in mats: mats[n] = gl.paint(base[n], 2.2 if n == 'core' else 5.) if n != 'glass' else clear(TINT[name] if name == 'drum' else '#dfeef5')
            me.materials.append(mats[n])
        me.polygons.foreach_set('material_index', sl.astype(np.int32)); me.normals_split_custom_set(N.reshape(-1, 3).tolist()); o = bpy.data.objects.new('o', me); sc.collection.objects.link(o)
    lo = min(p[0][:, 2].min() for p in parts); fl = bpy.data.meshes.new('f'); fl.from_pydata([(-9, -9, lo - .002), (9, -9, lo - .002), (9, 9, lo - .002), (-9, 9, lo - .002)], [], [(0, 1, 2, 3)]); o = bpy.data.objects.new('f', fl); sc.collection.objects.link(o); m = bpy.data.materials.new('fl'); m.use_nodes = True; m.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (.17, .17, .175, 1); fl.materials.append(m)
    wo = bpy.data.worlds.new('w'); sc.world = wo; wo.use_nodes = True; wo.node_tree.nodes['Background'].inputs[0].default_value = (.20, .205, .215, 1); k = size
    for loc, e, sz in (((-1.6, 2.2, 2.6), 42, .9), ((2.4, 1.6, 1.6), 22, 1.4), ((.4, -2.4, 2.2), 40, 1.)): l = bpy.data.lights.new('l', 'AREA'); l.energy = e * k * k; l.size = sz * k; q = bpy.data.objects.new('l', l); q.location = Vector(loc) * k + Vector(look); q.rotation_euler = (Vector(look) - q.location).to_track_quat('-Z', 'Y').to_euler(); sc.collection.objects.link(q)
    for i, d in enumerate(view or ((-.95, 1.35, .80), (.9, -1.45, .75))):
        cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.lens = 70; cam.location = Vector(look) + Vector(d).normalized() * size * 2.35; cam.rotation_euler = (Vector(look) - cam.location).to_track_quat('-Z', 'Y').to_euler()
        sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = spp; sc.cycles.use_denoising = True; sc.render.threads_mode = 'FIXED'; sc.render.threads = threads; sc.cycles.max_bounces = 6; sc.render.resolution_x, sc.render.resolution_y = 760, 620; sc.view_settings.view_transform = 'Standard'; sc.render.image_settings.file_format = 'JPEG'; sc.render.image_settings.quality = 92; sc.render.filepath = os.path.join(folder, '%s_%d.jpg' % (name, i)); bpy.ops.render.render(write_still=True)


def clear(c):
    m = bpy.data.materials.new('glass'); m.use_nodes = True; t = m.node_tree; n = t.nodes; bs = n['Principled BSDF']; col = gl.colour('x' + c); bs.inputs['Base Color'].default_value = (*col, 1); bs.inputs['Roughness'].default_value = .08; bs.inputs['Alpha'].default_value = .22; return m


NEED = {'scanner': ['gadget_scanner'], 'turret': ['gadget_turret_base', 'gadget_turret_needle'], 'kiln': ['gadget_turret_base', 'gadget_turret_kiln'], 'mine': ['gadget_mine_body', 'gadget_mine_legs_a', 'gadget_mine_legs_b'], 'shield': ['gadget_shield', 'gadget_shield_lens'], 'drum': ['gadget_drum'], 'drone': ['gadget_drone_body', 'gadget_drone_rotor', 'gadget_drone_wing', 'gadget_drone_wing_back']}

if __name__ == '__main__':
    a = sys.argv[sys.argv.index('--') + 1:]; th = [int(x[2:]) for x in a if x.startswith('+t')]; names = [x for x in a[2:] if not x.startswith('+')] or list(NEED)
    for n in names:
        r = {p: make(p, PARTS[p], a[0]) for p in NEED[n]}
        if a[1] != '-': os.makedirs(a[1], exist_ok=True); picture(n, r, a[1], th[0] if th else 6)
        print('DONE', n, flush=True)
