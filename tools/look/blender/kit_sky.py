"""Drifting crystal of the sky (F4): six shapes, four large shards and two broken arches, each about 80 m long. Run inside Blender:
  blender -b --factory-startup -t 4 -P kit_sky.py -- <Resources/Look/Kit> [+fast]
Writes sky_shard.bytes. Its "levels" are the six SHAPES, not levels of detail: Core/Look/LookSkyDrift.cs joins them into three
ring meshes at the places SkyDriftRules gives. Modelling axes: X is the long axis, Z up (the file is written in Unity axes).
Every shape stays inside |x| <= 40 and 28 m from the long axis (SkyDriftRules.ShapeLength and Girth): fit() sees to it.
The lower half of this file mirrors SkyDriftRules.cs for the offline preview pictures only: change both together."""
import bpy, sys, os, math, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import kitlib

LENGTH = 80.0; GIRTH = 0.70


def norm(v):
    v = np.array(v, float); return v / (np.linalg.norm(v) + 1e-12)
def frame(d, wide=None):
    """u (the wide way), w and d: a right handed set round the axis d"""
    d = norm(d); ref = np.array(wide, float) if wide is not None else np.array([0, 1., 0] if abs(d[1]) < .9 else [1., 0, 0])
    u = norm(ref - d * (ref @ d)); return u, np.cross(d, u), d


def gem(k, c, d, r, length, sides=6, tip=(.3, .3), flat=1., wide=None, rnd=None, lean=0., foot=.86):
    """a crystal with a point at both ends: flat sides, flat pointed tips, every face looks outwards. The spare channel is
    .78 in the body and 1 at the tips (the crystal shader makes tips clear and bright)."""
    u, w, d = frame(d, wide); rnd = k.rng.random() if rnd is None else rnd; a = np.arange(sides) * 2 * math.pi / sides + rnd * 6
    rr = r * (1 + .20 * np.sin(a * 2.3 + rnd * 9)); C = (np.cos(a) * rr)[:, None] * u + (np.sin(a) * rr * flat)[:, None] * w
    c = np.array(c, float); h = length / 2.; off = (u * math.cos(rnd * 20) + w * math.sin(rnd * 20) * flat) * r * lean
    A = c + C * foot - d * (h - tip[0] * length); B = c + C + d * (h - tip[1] * length); TA = c - d * h - off; TB = c + d * h + off
    V = []; F = []; W = []
    for i in range(sides):
        j = (i + 1) % sides; n = len(V)
        V += [A[i], A[j], B[j], B[i], B[i], B[j], TB, A[j], A[i], TA]
        F += [(n, n + 1, n + 2), (n, n + 2, n + 3), (n + 4, n + 5, n + 6), (n + 7, n + 8, n + 9)]; W += [.78, .78, .84, .84, .84, .84, 1., .78, .78, 1.]
    k.add(np.array(V), F, rnd, False, 'crystal', free=np.array(W))


def chips(k, pts, sizes):
    """small loose pieces that float beside the big one"""
    for p, s in zip(pts, sizes):
        d = norm(k.rng.normal(0, 1, 3) + [.8, 0, .2]); gem(k, p, d, s * .62, s * k.rng.uniform(1.8, 2.8), sides=4, tip=(.36, .42), flat=k.rng.uniform(.6, 1.))


def splinter(k):
    """one great point with smaller ones grown along it, all leaning the same way"""
    gem(k, (0, 0, 0), (1, .03, .05), 10.5, 80., 6, (.16, .46), flat=.72, wide=(0, .3, 1), lean=.25)
    for x, d, r, l in ((-20., (.84, .22, .50), 6.2, 40.), (-6., (.86, -.42, .28), 5.0, 36.), (6., (.88, .12, -.46), 5.6, 38.), (-27., (.80, -.20, -.56), 4.4, 30.), (16., (.90, .38, .22), 3.8, 26.)):
        d = norm(d); gem(k, np.array([x, 0, 0]) + d * (l * .5 - 5.), d, r, l, 5, (.14, .46), flat=.8)
    chips(k, [(-36, 3, -9), (-33, -6, -15), (-27, 5, -20), (-21, -3, -24), (-30, 9, -3), (30, -9, -14)], [4.5, 3.6, 3.0, 2.2, 2.4, 3.2])


def cluster(k):
    """a spray of points that open from one broken end like the fingers of a hand"""
    for d, r, l in (((1., .0, .06), 9.5, 78.), ((.92, .10, .38), 7.6, 64.), ((.90, -.34, -.26), 7.0, 60.), ((.86, .40, -.30), 6.0, 52.), ((.80, -.22, .56), 5.2, 46.), ((.74, .52, .42), 4.2, 36.)):
        d = norm(d); gem(k, np.array([-39., 0, 0]) + d * (l * .5 - 2.), d, r, l, 6, (.10, .44), flat=.82, lean=.2)
    gem(k, (-34, 0, -1), (.2, .3, 1.), 12., 20., 5, (.3, .3), flat=.9)      # the broken root they share
    chips(k, [(-38, 10, 10), (-36, -12, -9), (-30, 14, -12), (-39, -6, 14), (-32, -3, -18)], [3.6, 3.0, 3.4, 2.6, 2.2])


def island(k):
    """a torn slab lying flat, crystals standing on its back and hanging under it like roots"""
    gem(k, (0, 0, 0), (1, .04, 0), 24., 78., 7, (.24, .40), flat=.30, wide=(0, 1, 0), lean=.3, foot=.7)
    for p, d, r, l in (((-14., -4., 3.), (.10, -.10, 1.), 6.6, 30.), ((-4., 6., 3.), (-.22, .25, 1.), 5.0, 22.), ((8., -6., 3.), (.30, -.05, 1.), 5.8, 26.), ((17., 4., 3.), (.25, .30, 1.), 4.2, 17.), ((-22., 5., 3.), (-.35, .10, 1.), 4.0, 15.)):
        d = norm(d); gem(k, np.array(p) + d * (l * .5 - 3.), d, r, l, 6, (.10, .40), flat=.85)
    for p, d, r, l in (((-8., 3., -3.), (.15, .10, -1.), 6.0, 26.), ((6., -4., -3.), (-.10, -.20, -1.), 5.0, 21.), ((16., 2., -3.), (.30, .15, -1.), 4.0, 16.), ((-20., -3., -3.), (-.25, .05, -1.), 4.4, 18.)):
        d = norm(d); gem(k, np.array(p) + d * (l * .5 - 3.), d, r, l, 5, (.10, .55), flat=.8)
    chips(k, [(-30, -10, -10), (-20, 12, -14), (2, 9, -20), (24, -10, -13)], [3.2, 2.6, 2.4, 2.8])


def twin(k):
    gem(k, (4, 0, 3), (1, .05, .10), 10.5, 72., 6, (.24, .38), flat=.75, lean=.3)
    gem(k, (-9, 12, -7), (1, .14, -.03), 8.2, 52., 6, (.30, .34), flat=.8)
    gem(k, (15, -11, -9), (1, -.10, -.12), 5.6, 34., 5, (.30, .40))
    for x, d, r, l in ((-6., (.50, .10, .86), 5.4, 26.), (16., (.66, -.30, .69), 4.4, 21.)):
        d = norm(d); gem(k, np.array([x, 0, 3.]) + d * (l * .5 - 2.5), d, r, l, 5, (.15, .42), flat=.8)
    # a trail of pieces falling away behind it
    chips(k, [(-31, -2, -4), (-35, 4, -9), (-37, -5, -13), (-34, 1, -18), (-38, 6, -21), (-30, -8, -22), (-39, -1, -25)], [4.4, 3.8, 3.2, 2.8, 2.3, 2.0, 1.6])


def arc_pt(R, deg, cz):
    a = math.radians(deg); return np.array([R * math.cos(a), 0., cz + R * math.sin(a)])
def stones(k, R, cz, a0, a1, n, r, skip=(), drop=None):
    """wedge stones of crystal along an arch in the X Z plane; drop moves the named stones out of line (they are falling)"""
    for i in range(n):
        if i in skip: continue
        b0 = a0 + (a1 - a0) * i / n; b1 = a0 + (a1 - a0) * (i + 1) / n; p0 = arc_pt(R, b0 + .8, cz); p1 = arc_pt(R, b1 - .8, cz); c = (p0 + p1) / 2; d = p1 - p0; l = np.linalg.norm(d)
        if drop and i in drop: c = c + np.array(drop[i][0]); d = d + np.array(drop[i][1]) * l
        gem(k, c, d, r * k.rng.uniform(.88, 1.1), l * 1.06, 4, (.10, .10), flat=.82, wide=(0, 1, 0), rnd=.125 + k.rng.uniform(-.02, .02), foot=1.)


def arch_a(k):
    """most of a pointed arch, one stone gone, one end crumbling"""
    R, cz = 36., -24.
    stones(k, R, cz, 12., 168., 10, 7.2, skip=(6,), drop={8: ((-2., 1., -3.), (0., .25, -.2)), 9: ((-4., -3., -8.), (.2, -.4, -.5))})
    for deg, d, r, l in ((14., (.75, .10, -.65), 5.6, 24.), (20., (.95, -.20, .20), 4.4, 18.), (88., (.05, .0, 1.), 5.4, 22.), (96., (-.30, .20, .93), 3.8, 15.), (60., (.45, .35, .82), 3.6, 14.)):
        d = norm(d); gem(k, arc_pt(R, deg, cz) + d * (l * .5 - 2.), d, r, l, 5, (.12, .45), flat=.8)
    chips(k, [(-12, 2, 4), (-15, -3, -3), (-34, 4, -22), (-37, -2, -26), (-30, -5, -27), (-26, 5, -19)], [3.4, 2.4, 3.0, 2.4, 2.0, 1.8])


def arch_b(k):
    """two leaning piers of an arch, the crown gone, its pieces still hanging in the gap"""
    R, cz = 33., -22.
    stones(k, R, cz, 104., 172., 5, 7.4)
    stones(k, R, cz, 6., 52., 3, 7.2, drop={2: ((1., 0., 1.), (.0, .2, .1))})
    for deg, d, r, l in ((104., (.25, .10, .96), 5.6, 24.), (172., (-.80, .10, -.60), 5.2, 22.), (8., (.85, -.10, -.52), 5.0, 20.), (52., (.30, -.20, .93), 4.4, 18.), (140., (-.55, .30, .78), 3.8, 15.)):
        d = norm(d); gem(k, arc_pt(R, deg, cz) + d * (l * .5 - 2.), d, r, l, 5, (.12, .45), flat=.8)
    gem(k, (-2, 1, 3), (.9, .2, -.4), 7.2, 14., 4, (.12, .12), flat=.82, rnd=.125)      # the keystone, slipped and turned
    chips(k, [(9, -2, 9), (14, 3, 5), (4, 4, 12), (-9, -3, 10), (-14, 2, 6), (1, -5, -3), (-5, 3, -8)], [3.4, 2.8, 2.2, 3.0, 2.2, 2.4, 1.8])


SHAPES = (splinter, cluster, island, twin, arch_a, arch_b)


def fit(V):
    """keeps a shape inside the box the placing rules count on"""
    s = min(1., LENGTH * .5 / np.abs(V[:, 0]).max(), LENGTH * GIRTH * .5 / np.hypot(V[:, 1], V[:, 2]).max()); return V * s, s


def shape(i, seed=900):
    """vertices and triangles of shape i in modelling axes, with the kit that made them"""
    k = kitlib.Kit(seed + i, 0); k.slot = 'crystal'; SHAPES[i](k)
    V, T, rnd, sm, sl, uv, pc = k.arrays(); V, s = fit(V)
    e = np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]]); ok = np.linalg.norm(e, axis=1) > 1e-9
    return k, V, T[ok], rnd, sm[ok], sl[ok], uv, pc[ok], s


def make(out, samples):
    res = []
    for i in range(len(SHAPES)):
        k, V, T, rnd, sm, sl, uv, pc, s = shape(i); fr = np.concatenate(k.fr)
        N, fn = kitlib._corner(V, T, sm); AO, wear = kitlib.bake(V, T, N, 14., samples, False, pc)
        C = np.ones((len(T), 3, 4)); C[..., 0] = .35 + .65 * AO; C[..., 1] = wear; C[..., 2] = rnd[T]; C[..., 3] = fr[T]
        res.append((V, T, N, C, sl, k.slots, uv))
        print('SHAPE', i, SHAPES[i].__name__, 'tris', len(T), 'fit', round(s, 3), 'x', V[:, 0].min().round(1), V[:, 0].max().round(1), 'off axis', np.hypot(V[:, 1], V[:, 2]).max().round(1), flush=True)
    os.makedirs(out, exist_ok=True); p = os.path.join(out, 'sky_shard.bytes'); kitlib.write(p, res)
    print('KIT sky_shard tris', [len(r[1]) for r in res], 'kb', os.path.getsize(p) // 1024, flush=True)
    return res


# ---------------------------------------------------------------- mirror of SkyDriftRules.cs (preview pictures only)
COUNT, RINGS, PER_RING, FIRST_ARCH = 24, 3, 8, 4
LOWEST, HIGHEST = 250., 600.

def roll01(i, purpose):
    h = (i * 374761393 + purpose * 668265263 + 1274126177) & 0xffffffff
    h = ((h ^ (h >> 13)) * 1274126177) & 0xffffffff
    return ((h ^ (h >> 16)) & 0xffff) / 65535.
def lerp(a, b, t): return a + (b - a) * t
def piece(i, reach=1.):
    """ring, shape, angle, radius, height, length, yaw, pitch, roll of piece i"""
    ring = i // PER_RING; k = i % PER_RING
    shp = FIRST_ARCH if k == 2 else FIRST_ARCH + 1 if k == 6 else (i * 7 + ring) % FIRST_ARCH
    ang = (k + (roll01(i, 1) - .5) * .55) * (360. / PER_RING) + ring * 17.
    a, b, c = roll01(i, 2), roll01(i, 3), roll01(i, 4)
    if ring == 0: radius, height, length = lerp(835., 900., a), lerp(290., 370., b), lerp(100., 120., c)
    elif ring == 1: radius, height, length = lerp(665., 760., a), lerp(390., 470., b), lerp(75., 110., c)
    else: radius, height, length = lerp(585., 630., a), lerp(500., 560., b), lerp(55., 80., c)
    arch = shp >= FIRST_ARCH
    yaw = roll01(i, 5) * 360.; pitch = (roll01(i, 6) - .5) * (24. if arch else 76.); roll = (roll01(i, 7) - .5) * (20. if arch else 360.)
    half = .5 * length * (abs(math.sin(math.radians(pitch))) + GIRTH)
    return ring, shp, ang, radius * reach, min(max(height, LOWEST + half), HIGHEST - half), length, yaw, pitch, roll
def placed(i, turn=0., reach=1., cache={}):
    """triangles of piece i in Unity world axes (x east, y up, z north), with the number of its piece per triangle"""
    ring, shp, ang, radius, height, length, yaw, pitch, roll = piece(i, reach)
    if shp not in cache:
        k, V, T, rnd, sm, sl, uv, pc, s = shape(shp); cache[shp] = (V[:, [0, 2, 1]], T[:, [0, 2, 1]], rnd)
    V, T, rnd = cache[shp]
    cy, sy, cp, sp, cr, sr = [f(math.radians(v)) for v in (yaw, pitch, roll) for f in (math.cos, math.sin)]
    x = np.array([cy * cp, sp, -sy * cp]); up = np.array([-cy * sp, cp, sy * sp]); side = np.array([sy, 0., cy]); y = up * cr + side * sr; z = side * cr - up * sr
    a = math.radians(ang + turn); at = np.array([math.sin(a) * radius, height, math.cos(a) * radius]); P = V * (length / LENGTH)
    return at + P[:, :1] * x + P[:, 1:2] * y + P[:, 2:] * z, T, rnd, ring


if __name__ == '__main__':
    a = sys.argv[sys.argv.index('--') + 1:]
    res = make(a[0], 8 if '+fast' in a else 20)
    print('TOTAL in the sky', sum(len(res[piece(i)[1]][1]) for i in range(COUNT)), 'triangles in', RINGS, 'meshes', flush=True)
    print('DONE', flush=True)
