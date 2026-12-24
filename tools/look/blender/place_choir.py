"""The Hanging Choir, second of the six hidden places: a rock that floats 95 m over the canal, six glass bells of 14 m
hung from crystal arms round it, a stair of floating stones up from the north quay, a glass ribbon down to the south quay.
Run inside Blender:
  blender -b --factory-startup -t 4 -P place_choir.py -- <Resources/Look/Kit or -> <picture folder or -> <PlaceChoir.Data.cs or -> [+fast] [+view=a,b] [+tag=r1]
Everything is written in the frame of the design: origin = gate sill on the rock's rim, x across, y up, z goes in, metres.
The middle of the rock is C = (0, 0, 30). Angles turn from +x towards +z, so the gate lies at 270 degrees.
This script is the one source of the numbers: it makes the meshes (place_choir_*.bytes), the pictures, and the table of
solid boxes, doors, lights and objects the game reads (Gameplay/Places/PlaceChoir.Data.cs). The stones of the way up and the
ribbon down depend on how high the rock hangs: PlaceChoir.Rules.cs works them out in the game, stones() and ribbon() here
mirror it for the pictures and the far shape. Change it here, run it again."""
import bpy, sys, os, math, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import kitlib
from kitlib import fbm, ridge

# ---------------------------------------------------------------- the plan (metres)
CZ = 30.                                    # the middle of the rock lies at z 30
TOPR = 30.                                  # the top of the rock
WALK = (19.8, 24.3); RAILR = 24.5           # the bell walk and its rail
SCREEN = 19.5; SCREEN_H = 5.2               # the choir screen between walk and court
HW = 1.7                                    # half the width of every door
SLOT = (15., 18.); STAIR_A = (90., 10.); STAIR_N = 40; RISE = .3    # the round stair under its hood, 12 m down
HALLR, HALLY, HALLTOP = 14., -12., -2.      # the guardian's hall under the court
SHR = (-4., 4., 45., 51.); SHTOP = -6.      # the shrine
BELL_A = (0., 60., 120., 180., 240., 300.); BELL_R = 40.; BELL_LO, BELL_HI = -7., 7.; ARM_TIP = 17.6
BELL_FAM = ('Storm', 'Ember', 'Void', 'Glass', 'Storm', 'Void')      # what each bell shows; the family that beats it rings it
CHIME_R = 23.75; STALLS = (30., 90., 150., 210., 330.)
HALO_R, HALO_Y, HALO_TILT = 48., 12., 12.
LIP = -3.                                   # the porch reaches 3 m out over the rim
STONE_TOP, STONE_STEP, STONE_C, STONE_R, STONE_SHIFT, STONE_SIZE, STONE_DEEP = 11., 6., -42., 15., -4.5, 4., 8.
RIB_C, RIB_R, RIB_START, RIB_OUT, RIB_W = 73., 16., 57., 19.5, 3.2
NOMINAL = 95.                               # how high the rock hangs in the pictures and the far shape
FAST = False


def P(r, a, y=0.):
    t = math.radians(a); return (r * math.cos(t), y, CZ + r * math.sin(t))
def B(V):
    V = np.asarray(V, float); return V[..., [0, 2, 1]]
def tread(a):
    """the height of the stair where the angle is a"""
    return max(HALLY, min(0., -12. * (STAIR_A[0] - a) / (STAIR_A[0] - STAIR_A[1])))
def hood(a):
    """the top of the hood over the stair mouth"""
    return tread(min(a, 90.)) + 4.9


# ---------------------------------------------------------------- the way up and the way down (mirrors PlaceChoir.Rules.cs)
def stones(rise):
    """the floating stones from the top one down to the one that stands on the quay: x, top, z, yaw"""
    n = max(4, int(math.ceil((rise + STONE_TOP - 6.5) / STONE_STEP)) + 1)
    d = min(((270. + 360. * m) / (n - 1) for m in range(6)), key=lambda v: abs(v - 37.))
    r = STONE_R
    while True:     # a low rock has few stones and wide turns: the ring narrows until no leap is wider than 5.6 m
        out = []
        for k in range(n):
            j = n - 1 - k; t = j / (n - 1.); a = math.radians(180. + j * d)
            cx = (r + STONE_SHIFT - STONE_R) * (1. - t); cz = STONE_C + (STONE_R - r) * t
            out.append([cx + r * math.cos(a), STONE_TOP - STONE_STEP * k, cz + r * math.sin(a), 0.])
        if r <= 6. or max(math.hypot(out[k][0] - out[k + 1][0], out[k][2] - out[k + 1][2]) for k in range(n - 1)) - STONE_SIZE <= 5.6: break
        r -= .5
    for k in range(n):
        q = out[k + 1] if k + 1 < n else (out[k][0] - 1., 0, out[k][2])
        out[k][3] = math.degrees(math.atan2(out[k][0] - q[0], out[k][2] - q[2]))      # its back turns to the stone below, so its front (-z of its own) looks at it
    return out


def ribbon(rise):
    """the glass ribbon from the balcony down to the south quay: middle x y z, yaw, tilt, length of each piece"""
    drop = rise + HALLY; total = 2 * math.pi * RIB_R + RIB_OUT; out = []; n = 24; m = 5
    def at(s):
        if s <= 2 * math.pi * RIB_R:
            t = s / RIB_R; return (RIB_R * math.sin(t), RIB_C - RIB_R * math.cos(t)), (math.cos(t), math.sin(t))
        return (s - 2 * math.pi * RIB_R, RIB_START), (1., 0.)
    cuts = [2 * math.pi * RIB_R * i / n for i in range(n + 1)] + [2 * math.pi * RIB_R + RIB_OUT * (i + 1) / m for i in range(m)]
    for i in range(len(cuts) - 1):
        s0, s1 = cuts[i], cuts[i + 1]; (x0, z0), _ = at(s0); (x1, z1), _ = at(s1); y0, y1 = HALLY - drop * s0 / total, HALLY - drop * s1 / total
        run = math.hypot(x1 - x0, z1 - z0); out.append(((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2, math.degrees(math.atan2(x1 - x0, z1 - z0)), math.degrees(math.atan2(y0 - y1, run)), math.hypot(run, y0 - y1)))
    return out


# ---------------------------------------------------------------- solid boxes (what one stands on and bumps into)
SOL = []
def box(name, x0, x1, y0, y1, z0, z1): SOL.append((name, (x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2, x1 - x0, y1 - y0, z1 - z0, 0., 0.))
def rbox(name, cx, cy, cz, sx, sy, sz, yaw): SOL.append((name, cx, cy, cz, sx, sy, sz, yaw, 0.))
def seg(name, r0, r1, a, da, y0, y1, pad=.06):
    """one piece of a ring between two radii, da degrees wide round the angle a"""
    x, _, z = P((r0 + r1) / 2, a); rbox(name, x, (y0 + y1) / 2, z, 2 * r1 * math.tan(math.radians(da / 2)) + pad, y1 - y0, r1 - r0, 90. - a)
def ring(name, r0, r1, y0, y1, n, keep=None):
    for k in range(n):
        a = k * 360. / n
        if keep is None or keep(a): seg(name, r0, r1, a, 360. / n, y0, y1)
def slab12(name, ap, y0, y1):
    for k in range(6): rbox(name, 0, (y0 + y1) / 2, CZ, 2 * ap * math.tan(math.radians(15)) + .02, y1 - y0, 2 * ap, 90. - 30. * k)
def near(a, b, w): return abs((a - b + 180.) % 360. - 180.) < w

# crystals on the rim that stand in the way (angle, radius, height, thickness); smaller ones are for the eye
RIM = ((30., 27.6, 3.4, 1.3), (95., 27.2, 2.6, 1.1), (148., 27.8, 3.8, 1.4), (212., 27.4, 2.8, 1.2), (318., 27.6, 3.2, 1.2), (20., 28.4, 2.0, .9), (163., 28.2, 2.2, .9), (334., 28.3, 2.4, 1.))


def solids():
    # the top: the court, the ring over the stair (open where the hood stands), the walk and the rim, the porch
    slab12('top', 15.2, -2, 0); ring('top', 15, 18, -2, 0, 72, lambda a: not (50. < a <= 90.)); seg('top', 15, 18, 91.25, 2.5, -2, 0); ring('top', 18, 30.5, -2, 0, 24)
    box('porch', -2.5, 2.5, -1, 0, LIP, 1.)
    ring('rail', RAILR - .15, RAILR + .15, 0, 1.2, 48, lambda a: not near(a, 270., 7.6))
    for s in (-1, 1): box('rail', min(s * 4., s * 5.), max(s * 4., s * 5.), 0, 1.2, 5.2, 6.1)
    for s in (-1, 1): box('pylon', min(s * 2.55, s * 4.05), max(s * 2.55, s * 4.05), 0, 7.5, 3.75, 5.25)
    box('gate lintel', -2.55, 2.55, 4.7, 5.5, 4.1, 4.9)
    ring('screen', SCREEN - .3, SCREEN + .3, 0, SCREEN_H, 36, lambda a: not near(a, 270., 4.)); seg('screen', SCREEN - .3, SCREEN + .3, 270., 10., 4.5, SCREEN_H)
    # the hood over the stair mouth: two walls and a roof that go down with the stair, and the frame of its door
    for a in np.arange(52.5, 90., 5.):
        top = max(0., hood(a + 2.5)); seg('hood roof', SLOT[0] - .3, SLOT[1] + .3, a, 5., top - .3, top)
        if top > .05: seg('hood', SLOT[0] - .3, SLOT[0], a, 5., 0, top); seg('hood', SLOT[1], SLOT[1] + .3, a, 5., 0, top)
    for r0, r1 in ((SLOT[0] - .3, SLOT[0]), (SLOT[1], SLOT[1] + .3)): seg('hood', r0, r1, 91., 2., 0, 4.9)
    seg('hood roof', SLOT[0] - .3, SLOT[1] + .3, 91., 2., 4.5, 4.9)
    for a in BELL_A:
        x, _, z = P(CHIME_R, a); rbox('chime', x, .6, z, .7, 1.2, .7, 90. - a)
        x, _, z = P(28.4, a); rbox('arm', x, 2.5, z, 2.4, 5., 2.6, 90. - a)
        x, _, z = P(BELL_R, a); rbox('bell', x, (BELL_LO + BELL_HI) / 2, z, 8.2, BELL_HI - BELL_LO, 8.2, 90. - a); rbox('bell', x, (BELL_LO + BELL_HI) / 2, z, 8.2, BELL_HI - BELL_LO, 8.2, 45. - a)
    for a, r, h, w in RIM: x, _, z = P(r, a); rbox('rim crystal', x, h / 2, z, w, h, w, 90. - a)
    for a in STALLS:
        for d in (-6.67, 0., 6.67): seg('stall', 8.6, 9.6, a + d, 6.67, 0, 1.1)
    box('prism', -1.3, 1.3, 0, 1.2, CZ - 1.3, CZ + 1.3); box('prism', -.7, .7, 1.2, 7., CZ - .7, CZ + .7)
    # under the top: the floor, the hall, the stair with its outer wall, the landing
    slab12('floor', 19.3, -13.5, HALLY); box('floor', -5, 5, -13.5, HALLY, 44, 52.5)
    ring('hall wall', HALLR, HALLR + 1, HALLY, HALLTOP, 24, lambda a: not (near(a, 0., 1.) or near(a, 90., 1.)))
    for a in (0., 90.): seg('hall wall', HALLR, HALLR + 1, a, 15., -7.5, HALLTOP)
    for i in range(STAIR_N):
        a = STAIR_A[0] - 2. * (i + .5); y = -RISE * (i + 1); seg('stair', SLOT[0], SLOT[1], a, 2., y - 1.5, y, pad=.12)
    ring('stair wall', SLOT[1], SLOT[1] + 1, HALLY, 0, 72, lambda a: near(a, 39., 54.) and not 62. <= a <= 100.)
    ring('stair wall', SLOT[1], SLOT[1] + 1, -6., 0, 72, lambda a: 62. <= a < 93.)      # over the shrine it must not come down into the room
    x, _, z = P(16.5, -14.); rbox('stair wall', x, -7, z, .6, 10, 3.2, 104.)
    for a in (56.25, 63.75, 71.25, 78.75, 101.25, 108.75, 116.25, 123.75): seg('pipes', 12.3, HALLR, a, 7.5, HALLY, -5.)
    # the rock round the hall, the shrine cut into it, the balcony and the rock below
    ring('rock', 19, 27, -14, -2, 24, lambda a: not near(a, 90., 23.))
    for s in (-1, 1):
        box('shrine wall', min(s * 4, s * 9), max(s * 4, s * 9), -14, -6. if s > 0 else -2, 44.5, 54); box('shrine wall', min(s * HW, s * 4), max(s * HW, s * 4), HALLY, SHTOP, 51, 52)
    box('shrine wall', -HW, HW, -7.5, SHTOP, 51, 52); box('shrine roof', -5, 4, SHTOP, -2.5, 44.5, 52); box('shrine wall', 4, 9, -6., -2, 49.6, 54)     # the round stair comes down through the east side: nothing may stand in it
    box('shrine roof', -4, 4, -5.5, -2, 52, 55)
    box('pedestal', -.6, .6, HALLY, HALLY + 1.1, 47.4, 48.6)
    box('balcony', -2.7, 2.7, -12.8, HALLY, 52, 55.5); box('balcony', -2.7, .3, -12.8, HALLY, 55.5, 58.6)
    box('kerb', -2.95, -2.7, HALLY, -11, 52, 58.6); box('kerb', -2.7, .3, HALLY, -11, 58.6, 58.85); box('kerb', 2.7, 2.95, HALLY, -11, 52, 55.5); box('kerb', .5, 2.95, HALLY, -11, 55.25, 55.5)
    slab12('rock', 24, -22, -13.5); slab12('rock', 18.5, -31, -22); slab12('rock', 12.5, -40, -31); slab12('rock', 6.5, -49, -40)


# the five doors (gate, wheel, breach, guardian, shrine): foot x y z, yaw, width, height
DOORS = ((0., 0., 4.5, 0., 2 * HW, 4.5), (0., 0., CZ - SCREEN, 0., 2 * HW, 4.5), P(16.5, 91.) + (90., 3., 4.5), (0., HALLY, 44.5, 0., 2 * HW, 4.5), (0., HALLY, 51.5, 0., 2 * HW, 4.5))
# the two real lights: x y z, range, strength
LIGHTS = ((0., -4.2, CZ, 24., 2.4), (0., -8.2, 48., 10., 2.0))
LAMPS = ((0., 0., 1.5), (0., 0., CZ - SCREEN + 3.), P(16.5, 0., HALLY))
# objects: kind, family, x y z, yaw, id, link (the seed and the stele stand on the quay: the game moves them to the first stone)
OBJ = [('BridgeSeed', 'Glass', -19.5, -NOMINAL, STONE_C + 5., 90., 2001, -1), ('Stele', 'Glass', -19.5, -NOMINAL, STONE_C - 5., 90., 2002, -1)]
for i, a in enumerate(BELL_A): x, _, z = P(CHIME_R - .95, a); OBJ.append(('WheelLock', BELL_FAM[i], round(x, 3), 0., round(z, 3), (270. - a) % 360., 2003 + i, -1))
OBJ += [('Prism', 'Glass', 9., HALLY, 22., 315., 2009, -1), ('EchoChest', 'Glass') + tuple(round(v, 3) for v in P(27.3, 75.)) + (195., 2010, -1), ('LightCage', 'Glass') + tuple(round(v, 3) for v in P(27.3, 75.)) + (195., 2011, 2010),
        ('Node', 'Glass') + tuple(round(v, 3) for v in P(27.4, 195.)) + (0., 2012, -1), ('Breakable', 'Glass', -11.5, 0., 24., 0., 2013, -1), ('Breakable', 'Glass', -9.5, HALLY, 36.5, 0., 2014, -1), ('Breakable', 'Glass', 3.1, HALLY, 50.2, 0., 2015, -1)]
POINTS = (('Centre', 0., 0., CZ), ('BreachCentre', 0., 0., CZ), ('GuardianCentre', 0., HALLY, CZ), ('GuardianSpawn', 0., HALLY, 40.5), ('ShrineSpot', 0., HALLY + 1.45, 48.), ('PrismTip', 0., 7., CZ),
          ('GateOutside', 0., 0., -1.5), ('Balcony', -1., HALLY, 56.))
# the walking way on the rock, from the lip to the ribbon: x y z; -1 as x begins a new stretch (the round stair is added by the game)
ROUTE = [(0, 0, LIP + .3), (0, 0, 8), (0, 0, CZ - 22)] + [P(22., a) for a in range(270, 631, 6)] + [(0, 0, CZ - 22), (0, 0, CZ - 16), P(12., 270.), P(6., 200.), P(12.5, 120.), P(16.5, 102.), P(16.5, 91.)]
ROUTE2 = [P(16.5, 10., HALLY), P(16.5, 0., HALLY), (12., HALLY, CZ), (4., HALLY, CZ), (0, HALLY, 38), (0, HALLY, 46), (2.6, HALLY, 47), (2.6, HALLY, 49.5), (0, HALLY, 50.4), (0, HALLY, 53.5), (-1.2, HALLY, 57), (0., HALLY, 57)]


# ---------------------------------------------------------------- mesh tools (all in the frame of the design)
class Part:
    """one mesh being made; takes points as x, y up, z in"""
    def __init__(s, k): s.k = k; s.g = k.rng
    def add(s, V, F, slot, smooth=False, up=None, out=None, flip=False, rnd=None, free=None):
        V = np.asarray(V, float); T = []
        for f in F:
            f = tuple(int(i) for i in f); T += [(f[0], f[1], f[2]), (f[0], f[2], f[3])] if len(f) == 4 else [f]
        if not T: return
        T = np.array(T, int); Vb = B(V)
        if up is not None or out is not None:
            n = np.cross(Vb[T[:, 1]] - Vb[T[:, 0]], Vb[T[:, 2]] - Vb[T[:, 0]])
            want = np.tile([0, 0, 1. if up else -1.], (len(T), 1)) if up is not None else Vb[T].mean(1) - B(np.asarray(out, float))
            bad = (n * want).sum(1) < 0; T[bad] = T[bad][:, ::-1]
        if flip: T = T[:, ::-1]
        s.k.add(Vb, T, rnd, smooth, slot, free=free)
    def cube(s, c, size, slot, yaw=0., faces='xXyYzZ', inward=False, rnd=None):
        """a box round c, turned about the upright axis (yaw as in the game: degrees from +z towards +x)"""
        h = np.array(size, float) / 2; V = np.array([(x, y, z) for x in (-1, 1) for y in (-1, 1) for z in (-1, 1)], float) * h
        t = math.radians(yaw); co, si = math.cos(t), math.sin(t); V = np.stack([V[:, 0] * co + V[:, 2] * si, V[:, 1], -V[:, 0] * si + V[:, 2] * co], 1) + np.array(c, float)
        q = {'x': (0, 1, 3, 2), 'X': (4, 6, 7, 5), 'y': (0, 4, 5, 1), 'Y': (2, 3, 7, 6), 'z': (0, 2, 6, 4), 'Z': (1, 5, 7, 3)}
        s.add(V, [q[f] for f in faces], slot, False, out=c, flip=inward, rnd=rnd)
    def flat(s, r0, r1, y, a0, a1, n, slot, up=True, rnd=None, c=(0., CZ)):
        """a flat piece of a ring"""
        A = np.radians(np.linspace(a0, a1, n + 1)); V = np.concatenate([np.stack([c[0] + r * np.cos(A), np.full(n + 1, y), c[1] + r * np.sin(A)], 1) for r in (r0, r1)])
        s.add(V, [(i, i + 1, n + 2 + i, n + 1 + i) for i in range(n)], slot, False, up=up, rnd=rnd)
    def wall(s, r, y0, y1, a0, a1, n, slot, inward=False, rnd=None, c=(0., CZ)):
        """a piece of a round wall; y0 and y1 may be given for every post"""
        A = np.radians(np.linspace(a0, a1, n + 1)); y0 = np.broadcast_to(np.asarray(y0, float), (n + 1,)); y1 = np.broadcast_to(np.asarray(y1, float), (n + 1,))
        V = np.concatenate([np.stack([c[0] + r * np.cos(A), y, c[1] + r * np.sin(A)], 1) for y in (y0, y1)])
        mid = np.array([c[0], (y0.mean() + y1.mean()) / 2, c[1]]); s.add(V, [(i, i + 1, n + 2 + i, n + 1 + i) for i in range(n)], slot, False, out=mid, flip=inward, rnd=rnd)
    def lathe(s, c, prof, seg, slot, smooth=True, inward=False, rot=0., cap=False, free=None, rnd=None, warp=None):
        """a turned shape round the upright line through c = (x, z); prof is (radius, height) from the bottom up"""
        p = np.array(prof, float); a = np.arange(seg) * 2 * math.pi / seg + rot; m = len(p)
        V = np.stack([c[0] + p[:, :1] * np.cos(a)[None], np.repeat(p[:, 1:2], seg, 1), c[1] + p[:, :1] * np.sin(a)[None]], 2).reshape(-1, 3)
        if warp is not None: V = warp(V)
        F = [(i * seg + j, i * seg + (j + 1) % seg, (i + 1) * seg + (j + 1) % seg, (i + 1) * seg + j) for i in range(m - 1) for j in range(seg)]
        fr = None if free is None else np.repeat(np.asarray(free, float), seg)
        s.add(V, F, slot, smooth, out=(c[0], p[:, 1].mean(), c[1]), flip=inward, free=fr, rnd=rnd)
        if cap:
            top = np.concatenate([V[-seg:], [[c[0], p[-1, 1], c[1]]]]); s.add(top, [(j, (j + 1) % seg, seg) for j in range(seg)], slot, False, up=not inward, rnd=rnd)
    def tube(s, path, rad, sides, slot, smooth=False, cap=True, rnd=None, free=None):
        """a rod through points; rad one number or one for each point"""
        Q = np.asarray(path, float); n = len(Q); rad = np.broadcast_to(np.asarray(rad, float), (n,)); T = np.gradient(Q, axis=0); T /= np.linalg.norm(T, axis=1, keepdims=True) + 1e-9
        up = np.array([0, 1., 0]) if abs(T[0, 1]) < .9 else np.array([1., 0, 0]); A = []
        for t in T: up = up - t * (up @ t); up /= np.linalg.norm(up) + 1e-9; A.append(up.copy())
        A = np.array(A); Bn = np.cross(T, A); an = np.arange(sides) * 2 * math.pi / sides + .4
        V = (Q[:, None] + rad[:, None, None] * (np.cos(an)[None, :, None] * A[:, None] + np.sin(an)[None, :, None] * Bn[:, None])).reshape(-1, 3)
        F = [(i * sides + j, i * sides + (j + 1) % sides, (i + 1) * sides + (j + 1) % sides, (i + 1) * sides + j) for i in range(n - 1) for j in range(sides)]
        fr = None if free is None else np.repeat(np.broadcast_to(np.asarray(free, float), (n,)), sides)
        if rnd is None: rnd = s.g.random()
        if smooth: s.add(V, F, slot, True, out=Q.mean(0), rnd=rnd, free=fr)
        else:
            for f in F: s.add(V[list(f)], [(0, 1, 2, 3)], slot, False, out=(Q[f[0] // sides] + Q[f[2] // sides]) / 2, rnd=rnd, free=None if fr is None else fr[list(f)])
        if cap:
            for e in (0, n - 1):
                c = np.concatenate([V[e * sides:(e + 1) * sides], Q[e:e + 1]]); s.add(c, [(j, (j + 1) % sides, sides) for j in range(sides)], slot, False, out=Q.mean(0), rnd=rnd, free=None if fr is None else np.concatenate([fr[e * sides:(e + 1) * sides], fr[e * sides:e * sides + 1]]))
    def shard(s, p, d, r, h, slot='crystal', sides=6, tip=.3, foot=.75):
        """a grown crystal: a prism with a pointed end, its root at p, growing along d"""
        p = np.array(p, float); d = np.array(d, float); d /= np.linalg.norm(d); s.tube([p, p + d * h * .02, p + d * h * (1 - tip), p + d * h], [r * foot, r * foot, r, .02], sides, slot, False, cap=False, free=[0., 0., 1 - tip, 1.])
    def cluster(s, p, d, r, h, n=3, spread=.45, slot='crystal'):
        d = np.array(d, float); d /= np.linalg.norm(d); s.shard(p, d, r, h, slot)
        for i in range(n):
            o = s.g.normal(0, 1, 3); o -= d * (o @ d); o /= np.linalg.norm(o) + 1e-9; k = s.g.uniform(.35, .7); s.shard(np.array(p) + o * r * .7, d + o * spread * s.g.uniform(.6, 1.4), r * k, h * k, slot)


# ---------------------------------------------------------------- part 1: the rock
ROCK = ((30.2, -.02), (30.3, -3.3), (31.6, -3.9), (31., -7.5), (28.4, -12.5), (26.2, -17.), (22.4, -21.5), (20.6, -26.), (15.4, -30.5), (12.6, -35.), (7.4, -39.5), (4.6, -44.), (.4, -49.))
def rock_warp(V):
    a = np.arctan2(V[:, 2] - CZ, V[:, 0]); r = np.hypot(V[:, 0], V[:, 2] - CZ); y = V[:, 1]; deep = np.clip((-y - 3.3) / 9., 0, 1)
    D = np.stack([np.cos(a) * 3, y * .13, np.sin(a) * 3], 1)
    k = 1 + deep * (.15 * fbm(D, 1.1, 3, 3) + .10 * ridge(D * [1, 2.6, 1], 1.5, 3, 9) + .09 * np.abs(np.sin(2.5 * a + 1.1 + y * .05)) - .06)
    k -= .2 * np.exp(-((a - math.pi / 2) / .22) ** 2) * np.exp(-((y + 9.5) / 4.2) ** 2)          # the alcove of the balcony
    lean = np.clip((-y - 16) / 33., 0, 1) ** 1.5
    return np.stack([np.cos(a) * r * k + lean * 3.6, y, CZ + np.sin(a) * r * k - lean * 1.8], 1)
def rock_at(a, y):
    """a point on the face of the rock"""
    r = np.interp(-y, [-p[1] for p in ROCK], [p[0] for p in ROCK]); return rock_warp(np.array([P(r, a, y)]))[0]


def arm(p, a, far=False):
    """the crystal arm a bell hangs from: three long crystals out of the rim, the longest bending out over the drop"""
    root = np.array(P(28.2, a, -1.5)); elbow = np.array(P(32.2, a, 12.5)); tip = np.array(P(BELL_R, a, ARM_TIP)); out = np.array(P(1, a)) - np.array(P(0, a))
    p.tube([root, root + (elbow - root) * .04, elbow, tip - (tip - elbow) * .12, tip + (tip - elbow) * .1], [1.5, 1.8, 1.3, .7, .03], 5 if far else 6, 'crystal', False, cap=False, free=[0, 0, .5, .9, 1.])
    if far: return
    side = np.cross(out, [0, 1, 0])
    for s, h, r in ((1, 12., 1.), (-1, 8.5, .85), (.3, 5.5, .6)): p.shard(root + side * s * 1.3 + out * .4, np.array([0, 1, 0]) + out * .55 + side * s * .3, r, h)


def rock_part(p):
    rings = []
    for (r0, y0), (r1, y1) in zip(ROCK[:-1], ROCK[1:]): rings += [(r0, y0), ((r0 + r1) / 2, (y0 + y1) / 2)]
    p.lathe((0., CZ), (rings + [ROCK[-1]])[::-1], 44, 'rock', False, warp=rock_warp)
    # the rim round the walk: rough ground between the rail and the edge
    A = np.radians(np.arange(49) * 7.5); R = (24.4, 26.3, 28.3, 30.3); V = []
    for r in R: V += [(r * math.cos(t), 0. if r in (24.4, 30.3) else .0, CZ + r * math.sin(t)) for t in A]
    V = np.array(V); V[:, 1] += np.where((np.hypot(V[:, 0], V[:, 2] - CZ) > 25) & (np.hypot(V[:, 0], V[:, 2] - CZ) < 30), .05 * fbm(V, .6, 2, 4), 0) - .02
    p.add(V, [(i * 49 + j, i * 49 + j + 1, (i + 1) * 49 + j + 1, (i + 1) * 49 + j) for i in range(3) for j in range(48)], 'rock', True, up=True)
    for a in BELL_A: arm(p, a)
    for a, r, h, w in RIM: p.cluster(P(r, a, -.2), (p.g.normal(0, .12), 1, p.g.normal(0, .12)), w * .5, h + .2, 2)
    g = np.random.default_rng(7)
    for i in range(30):          # crystals that hang under the rock: a dozen great ones, the rest small
        a = g.uniform(0, 360); y = g.uniform(-42, -9); q = rock_at(a, y); out = q - np.array([0, y, CZ]); out /= np.linalg.norm(out); big = i < 12
        p.cluster(q - out * (1.2 if big else .6), np.array([0, -1., 0]) + out * g.uniform(.1, .45), g.uniform(1.3, 2.1) if big else g.uniform(.5, 1.), g.uniform(9., 16.) if big else g.uniform(3.5, 7.), 3 if big else 1)


# ---------------------------------------------------------------- part 2: a bell (its own middle at x 0, z 0; heights as on the rock)
BELLP = tuple((r * 1.28, BELL_LO + h) for r, h in ((4.9, 0.), (4.5, .7), (3.78, 2.4), (3.22, 5.), (2.84, 8.), (2.52, 10.5), (2.1, 12.55), (1.45, 13.6), (.85, 14.)))
def bell_part(p, far=False):
    b = BELL_LO; n = 10 if far else 16; pr = np.array(BELLP); fr = (pr[:, 1] - BELL_LO) / (BELL_HI - BELL_LO)
    p.lathe((0, 0), BELLP, n, 'crystal', True, cap=True, free=fr)
    if far:
        p.lathe((0, 0), [(5.4, b + .1), (1.5, b + 3.)], n, 'crystal', False, inward=True, cap=False); return
    inner = [(r - (.3 if y < b + 12 else .25), y - (0 if y < b + 13 else .3)) for r, y in BELLP]; p.lathe((0, 0), inner, n, 'crystal', True, inward=True, free=fr * .8)
    p.lathe((0, 0), [(5.97, b), (6.27, b)], n, 'crystal', False)
    for k in range(8):          # the gold ribs
        a = k * math.pi / 4 + math.pi / 8; p.tube([((r + .1) * math.cos(a), y, (r + .1) * math.sin(a)) for r, y in BELLP[:-1]], .17, 4, 'gild', True, cap=False)
    for r, y, t in ((6.15, b + .3, .34), (5.2, b + 1.9, .16), (2.8, b + 12.5, .22)):
        A = np.arange(17) * 2 * math.pi / 16; p.tube([(r * math.cos(a), y, r * math.sin(a)) for a in A], t, 4, 'gild', True, cap=False)
    p.lathe((0, 0), [(.95, b + 13.9), (1.1, b + 14.2), (.75, b + 14.6), (.35, b + 14.75)], 8, 'gild', True, cap=True)
    links = int((ARM_TIP - .3 - (b + 14.6)) / .8) | 1; p.tube([(0, b + 14.6 + i * (ARM_TIP - .3 - b - 14.6) / (links - 1), 0) for i in range(links)], ([.22, .1] * links)[:links], 4, 'gild', False, cap=False)
    p.tube([(0, b + 12.6, 0), (0, b + 11.9, 0), (0, b + 2.8, 0), (0, b + 1., 0)], [.08, .22, .66, .03], 6, 'crystal', False, cap=False, free=[0, .2, .9, 1.])          # the tongue


# ---------------------------------------------------------------- part 3: the worked stone on top
def chime(p, a):
    x, _, z = P(CHIME_R, a); out = np.array(P(1, a)) - np.array(P(0, a)); c = np.array((x, 0, z))
    p.lathe((x, z), [(.42, 0), (.42, .12), (.3, .2), (.26, .95), (.4, 1.05), (.4, 1.2)], 4, 'stone', False, rot=math.radians(a) + math.pi / 4, cap=True)
    top = c + out * .55 + (0, 2.75, 0); p.tube([c + (0, 1.2, 0), c + (0, 2.3, 0), c + out * .2 + (0, 2.7, 0), top], .06, 4, 'gild', True, cap=False)
    bx, bz = top[0], top[2]; p.lathe((bx, bz), [(.46, 1.45), (.4, 1.6), (.3, 2.), (.24, 2.3), (.08, 2.5)], 8, 'crystal', True, cap=True, free=[.2, .4, .6, .8, 1.])
    p.tube([top + (0, -.25, 0), top], .03, 3, 'gild', False, cap=False)
    crown = np.array(P(BELL_R - 2.9, a, BELL_HI - 1.5)); p.tube([top, (top + crown) / 2 - (0, .5, 0), crown], .035, 3, 'gild', False, cap=False)          # the wire to its bell


def works_part(p):
    g = p.g
    for k in range(72):          # the walk: two rows of slabs
        for r0, r1 in ((WALK[0], 22.), (22., WALK[1])): p.flat(r0 + .02, r1 - .02, .02 + g.uniform(0, .015), k * 5 + .06, k * 5 + 4.94, 1, 'stone', rnd=g.random())
    rr = (1.5, 5., 9., 12., 15., 18., SCREEN - .3)
    for i in range(6):          # the court, open where the stair goes down
        for k in range(48):
            a = k * 7.5
            if i == 4 and 48. < a + 3.75 < 92.: continue
            p.flat(rr[i] + .015, rr[i + 1] - .015, .02 + g.uniform(0, .012), a + .05, a + 7.45, 2 if i > 2 else 1, 'stone', rnd=g.random())
    for r in (5., 12.): p.flat(r - .14, r + .14, .045, 0, 360, 48, 'gild')
    for a in BELL_A:          # a gold line from the prism towards each bell
        d = np.array(P(1, a)) - np.array(P(0, a)); sd = np.cross(d, [0, 1, 0]) * .1; a0 = np.array(P(1.7, a, .047)); a1 = np.array(P(SCREEN - .5, a, .047))
        if a == 60.: a1 = np.array(P(14.5, a, .047))
        p.add([a0 - sd, a0 + sd, a1 + sd, a1 - sd], [(0, 1, 2, 3)], 'gild', up=True)
    # the kerb, the rail and its balusters
    p.flat(WALK[1], RAILR + .22, .16, 0, 360, 72, 'stone'); p.wall(WALK[1], 0, .16, 0, 360, 72, 'stone', inward=True); p.wall(RAILR + .22, -.05, .16, 0, 360, 72, 'stone')
    for k in range(48):
        a = k * 7.5 + 3.75
        if near(a, 270., 7.6): continue
        x, _, z = P(RAILR, a); p.cube((x, .66, z), (.16, 1., .16), 'stone', 90. - a, 'xXzZ')
    A = [a for a in np.arange(277.6, 277.6 + 344.9, 7.5)]; p.tube([P(RAILR, a, 1.2) for a in A], .09, 4, 'gild', True)
    # the choir screen: a low wall, piers, a lintel, and glass rods like the strings of a harp
    for k in range(36):
        a = k * 10.
        x, _, z = P(SCREEN, a + 5.); p.cube((x, 2.6, z), (.72, 5.2, .72), 'stone', 90. - a - 5., 'xXzZ', rnd=g.random())
        p.flat(SCREEN - .36, SCREEN + .36, SCREEN_H, a - 5, a + 5, 1, 'stone'); p.wall(SCREEN - .36, 4.6, SCREEN_H, a - 5, a + 5, 1, 'stone', inward=True); p.wall(SCREEN + .36, 4.6, SCREEN_H, a - 5, a + 5, 1, 'stone')
        p.flat(SCREEN - .36, SCREEN + .36, 4.6, a - 5, a + 5, 1, 'stone', up=False)
        if near(a, 270., 4.): continue
        p.flat(SCREEN - .26, SCREEN + .26, .9, a - 4.4, a + 4.4, 1, 'stone'); p.wall(SCREEN - .26, 0, .9, a - 4.4, a + 4.4, 1, 'stone', inward=True); p.wall(SCREEN + .26, 0, .9, a - 4.4, a + 4.4, 1, 'stone')
        for q in range(5):
            b = a - 3.3 + q * 1.65; h = 4.6
            p.tube([P(SCREEN, b, .9), P(SCREEN, b, h)], .07, 3, 'crystal', False, cap=False, free=[0, 1.])
    # the porch that reaches out over the drop, its two pylons and the lamps on them
    p.cube((0, -.49, (LIP + 5.5) / 2), (5., 1.02, 5.5 - LIP), 'stone', 0, 'xXyZY'); p.cube((0, .03, (LIP + 5.5) / 2), (3.2, .04, 5.5 - LIP - .3), 'gild', 0, 'Y')
    for s in (-1, 1):
        p.lathe((s * 3.3, 4.5), [(1.06, 0), (1.06, .5), (.92, .7), (.86, 6.4), (1.04, 6.6), (1.04, 6.9), (.5, 8.), (.02, 9.4)], 4, 'stone', False, rot=math.pi / 4)
        p.lathe((s * 3.3, 4.5), [(.3, 9.2), (.36, 9.6), (.2, 10.), (.02, 10.5)], 6, 'gild', True)
        p.cube((s * 2.35, 3.4, 4.2), (.34, .6, .34), 'gild', 0); p.shard((s * 2.35, 2.5, 4.2), (0, 1, 0), .2, .75)
        p.cluster((s * 5.4, -.1, 2.6), (s * .25, 1, -.1), .5, 3.2, 2)
    p.cube((0, 5.1, 4.5), (5.3, .8, .8), 'stone', 0); p.cube((0, 5.56, 4.5), (5.5, .12, .95), 'gild', 0)
    for a in BELL_A: chime(p, a)
    # a course of pale stone under the rim, so the top reads as built
    for k in range(48): p.wall(30.55, -3.25, .0, k * 7.5 + .04, k * 7.5 + 7.46, 1, 'stone', rnd=g.random())
    p.flat(30.2, 30.55, .0, 0, 360, 48, 'stone'); p.tube([P(30.62, a, -.55) for a in np.arange(0, 361, 7.5)], .13, 4, 'gild', True, cap=False); p.tube([P(30.62, a, -3.2) for a in np.arange(0, 361, 7.5)], .2, 4, 'stone', True, cap=False)
    # five low stalls of stone in the court: something to stand behind when the breach comes
    for a in STALLS:
        p.flat(8.6, 9.6, 1.1, a - 10, a + 10, 4, 'stone'); p.wall(8.6, 0, 1.1, a - 10, a + 10, 4, 'stone', inward=True); p.wall(9.6, 0, 1.1, a - 10, a + 10, 4, 'stone'); p.flat(8.95, 9.25, 1.13, a - 9.5, a + 9.5, 4, 'gild')
        for e in (a - 10, a + 10): q = [P(8.6, e, 0), P(9.6, e, 0), P(9.6, e, 1.1), P(8.6, e, 1.1)]; p.add(q, [(0, 1, 2, 3)], 'stone', out=P(9.1, a, .5))
    # the prism in the middle of the court
    p.lathe((0, CZ), [(1.5, 0), (1.5, .35), (1.25, .5), (1.15, 1.05), (1.3, 1.2)], 8, 'stone', False, cap=True); p.lathe((0, CZ), [(1.32, 1.2), (1.32, 1.32), (.9, 1.36)], 8, 'gild', False, cap=True)
    p.tube([(0, 1.3, CZ), (0, 1.7, CZ), (0, 5.9, CZ), (0, 7., CZ)], [.5, .82, .7, .03], 6, 'crystal', False, cap=False, free=[0, .1, .85, 1.])
    for k in range(4): a = k * 90 + 30; p.shard(P(.95, a, 1.3), np.array(P(.25, a, 1.)) - np.array(P(0, a, 0)), .26, 1.6 + .5 * (k % 2))
    # the hood over the stair mouth: stone cheeks, a roof of glass panes between gold ribs
    A = np.arange(50., 90.1, 5.); H = np.array([max(0.02, hood(a)) for a in A])
    for r, inw in ((SLOT[0] - .3, True), (SLOT[1] + .3, False)): p.wall(r, 0, H, 50, 90, 8, 'stone', inward=inw)
    for r, inw in ((SLOT[0], False), (SLOT[1], True)): p.wall(r, np.array([max(tread(a), -2.) for a in A]), H - .25, 50, 90, 8, 'stone', inward=inw)
    for i in range(8):
        a0, a1 = A[i], A[i + 1]; q = [P(SLOT[0] - .3, a0, H[i]), P(SLOT[1] + .3, a0, H[i]), P(SLOT[1] + .3, a1, H[i + 1]), P(SLOT[0] - .3, a1, H[i + 1])]
        p.add(q, [(0, 1, 2, 3)], 'crystal', up=True, free=np.full(4, .5)); p.add([(x, y - .25, z) for x, y, z in q], [(0, 1, 2, 3)], 'crystal', up=False, free=np.full(4, .5))
        p.tube([q[0], q[1]], .08, 4, 'gild', False, cap=False)
    for r in (SLOT[0] - .3, SLOT[1] + .3): p.tube([P(r, a, max(.02, hood(a))) for a in A], .09, 4, 'gild', True, cap=False)
    for r in (SLOT[0] - .15, SLOT[1] + .15): x, _, z = P(r, 91.5); p.cube((x, 2.45, z), (.5, 4.9, .4), 'stone', 90. - 91.5)
    x, _, z = P(16.5, 91.5); p.cube((x, 4.72, z), (.5, .46, 3.7), 'stone', 0); p.cube((x, 5., z), (.62, .1, 3.9), 'gild', 0)
    # the balcony under the shrine door
    p.cube((0, -12.42, 53.75), (5.4, .84, 3.5), 'stone', 0, 'xXyZY'); p.cube((-1.2, -12.42, 57.05), (3., .84, 3.1), 'stone', 0, 'xXyZY')
    for c, sz in (((-2.82, -11.5, 55.3), (.25, 1., 6.6)), ((-1.2, -11.5, 58.72), (3., 1., .25)), ((2.82, -11.5, 53.75), (.25, 1., 3.5)), ((1.72, -11.5, 55.38), (2.45, 1., .25))): p.cube(c, sz, 'stone', 0, 'xXyZY')


# ---------------------------------------------------------------- part 4: everything under the top (no shade is baked: its light is painted in)
def hall_part(p):
    g = p.g; c = (0., CZ)
    def doorway(a): return near(a, 0., 1.) or near(a, 90., 1.)
    for k in range(24):
        a = k * 15.
        if doorway(a):
            p.wall(HALLR, -7.5, HALLTOP, a - 7.5, a + 7.5, 2, 'stone', inward=True)
            for s in (-1, 1): q = [P(HALLR, a + s * 7.5, HALLY), P(HALLR + 1, a + s * 7.5, HALLY), P(HALLR + 1, a + s * 7.5, -7.5), P(HALLR, a + s * 7.5, -7.5)]; p.add(q, [(0, 1, 2, 3)], 'stone', out=P(HALLR + .5, a + s * 9., -10))
            q = [P(HALLR, a - 7.5, -7.5), P(HALLR, a + 7.5, -7.5), P(HALLR + 1, a + 7.5, -7.5), P(HALLR + 1, a - 7.5, -7.5)]; p.add(q, [(0, 1, 2, 3)], 'stone', up=False)
        else:
            for y0, y1 in ((HALLY, -9.), (-9., -5.5), (-5.5, HALLTOP)): p.wall(HALLR, y0, y1, a - 7.5, a + 7.5, 2, 'stone', inward=True, rnd=g.random())
        x, _, z = P(HALLR - .25, a + 7.5); p.lathe((x, z), [(.34, HALLY), (.34, -11.5), (.22, -11.3), (.2, -3.1), (.36, -2.8), (.36, HALLTOP)], 5, 'stone', True)
        p.lathe((x, z), [(.38, -3.1), (.4, -2.95), (.38, -2.8)], 5, 'gild', True)
        p.tube([P(HALLR - .3, a + 7.5, -2.06), P(2.4, a + 7.5, -2.06)], .1, 3, 'gild', False, cap=False)
    rr = (0., 3., 6.5, 10., HALLR)
    for i in range(4):
        for k in range(24): p.flat(rr[i] + .012, rr[i + 1] - .012, HALLY + .01 + g.uniform(0, .008), k * 15 + .1, k * 15 + 14.9, 2 if i else 1, 'stone', rnd=g.random())
    for r in (3., 10.): p.flat(r - .12, r + .12, HALLY + .03, 0, 360, 36, 'gild')
    p.flat(2.4, HALLR, HALLTOP, 0, 360, 24, 'stone', up=False); p.flat(0, 2.4, HALLTOP - .02, 0, 360, 12, 'crystal', up=False); p.flat(2.3, 2.55, HALLTOP - .05, 0, 360, 24, 'gild', up=False)
    # the guardian's stand and the ranks of glass pipes behind it
    p.lathe((0., 40.5), [(3.1, HALLY), (3.1, HALLY + .12)], 12, 'stone', False, cap=True); p.flat(2.55, 2.75, HALLY + .135, 0, 360, 24, 'gild', c=(0., 40.5))
    for s in (-1, 1):
        for i in range(8):
            a = 90. + s * (9.5 + i * 3.3); h = 9.2 - i * .55 - (i % 2) * .5; r = .36 - i * .012; x, _, z = P(12.95, a)
            p.lathe((x, z), [(r, HALLY + .5), (r, HALLY + h - .5), (r * .5, HALLY + h)], 6, 'crystal', False, free=[.1, .8, 1.]); p.lathe((x, z), [(r + .1, HALLY), (r + .1, HALLY + .5), (r + .03, HALLY + .62)], 6, 'gild', False, cap=True)
            p.lathe((x, z), [(r + .035, HALLY + 1.5), (r + .05, HALLY + 1.6), (r + .035, HALLY + 1.7)], 6, 'gild', False)
    # the round stair: treads, risers, the two walls beside it, the roof of its lower half, the landing
    for i in range(STAIR_N):
        a0 = STAIR_A[0] - 2. * i; a1 = a0 - 2.; y = -RISE * (i + 1); p.flat(SLOT[0], SLOT[1], y, a1, a0, 1, 'stone', rnd=g.random())
        q = [P(SLOT[0], a0, y), P(SLOT[1], a0, y), P(SLOT[1], a0, y + RISE), P(SLOT[0], a0, y + RISE)]; p.add(q, [(0, 1, 2, 3)], 'stone', out=P(16.5, a0 + 5., y))
    A = np.arange(-14., 50.1, 4.); T = np.array([tread(a) for a in A]); n = len(A) - 1
    p.wall(SLOT[0], T - .3, HALLTOP, -14, 50, n, 'stone'); p.wall(SLOT[1], T - .3, HALLTOP, -14, 50, n, 'stone', inward=True); p.flat(SLOT[0], SLOT[1], HALLTOP, -14, 50, n, 'stone', up=False)
    p.flat(SLOT[0], SLOT[1], HALLY + .01, -14, 10, 6, 'stone'); q = [P(SLOT[0], -14., HALLY), P(SLOT[1], -14., HALLY), P(SLOT[1], -14., HALLTOP), P(SLOT[0], -14., HALLTOP)]; p.add(q, [(0, 1, 2, 3)], 'stone', out=P(16.5, -30., -7))
    p.tube([P(SLOT[1] - .12, a, tread(a) + 1.05) for a in np.arange(90., 9., -4.)], .05, 3, 'gild', True, cap=False)
    # the shrine: a small room of pale stone, glass in its corners, the pedestal
    x0, x1, z0, z1 = SHR; p.cube((0, (HALLY + SHTOP) / 2, (z0 + z1) / 2), (x1 - x0, SHTOP - HALLY, z1 - z0), 'stone', 0, 'xXyY', inward=True)
    for z, w in ((z0, 15.), (z1, 1.)):
        zz = z0 - 1. if z == z0 else z1 + 1.
        for s in (-1, 1): p.cube((s * (HW + 4) / 2, (HALLY + SHTOP) / 2, z), (4 - HW, SHTOP - HALLY, .02), 'stone', 0, 'z' if z == z0 else 'Z', inward=True)
        p.cube((0, (-7.5 + SHTOP) / 2, z), (2 * HW, SHTOP + 7.5, .02), 'stone', 0, 'z' if z == z0 else 'Z', inward=True)
        p.cube((0, (HALLY - 7.5) / 2, (z + zz) / 2), (2 * HW, 4.5, abs(zz - z)), 'stone', 0, 'xXyY', inward=True)
    p.flat(1.6, 1.75, HALLY + .03, 0, 360, 16, 'gild', c=(0., 48.))
    p.lathe((0., 48.), [(.62, HALLY), (.62, HALLY + .16), (.46, HALLY + .26), (.4, HALLY + .9), (.56, HALLY + 1.), (.56, HALLY + 1.1)], 8, 'stone', False, cap=True); p.lathe((0., 48.), [(.58, HALLY + 1.1), (.58, HALLY + 1.16), (.3, HALLY + 1.18)], 8, 'gild', False, cap=True)
    for sx in (-1, 1):
        for sz, h in ((45.5, 3.6), (50.5, 4.4)): p.cluster((sx * 3.5, HALLY, sz), (-sx * .12, 1, 0), .3, h, 2)
    for k in range(3): a = k * 120 + 20; p.shard((.34 * math.cos(math.radians(a)), HALLY + 1.16, 48 + .34 * math.sin(math.radians(a))), (math.cos(math.radians(a)) * .5, 1, math.sin(math.radians(a)) * .5), .07, .42)


# ---------------------------------------------------------------- the small parts that are set many times
def stone_part(p, far=False):
    """a floating stone: its top at 0, its front (the face one climbs) upright at z -2; the other sides lean in towards a broken point"""
    h = STONE_SIZE / 2
    def lean(V):
        t = np.clip(-V[:, 2] / STONE_DEEP, 0, 1); k = 1 - .26 * t; return np.stack([V[:, 0] * k, -h + (V[:, 1] + h) * k, V[:, 2]], 1)
    if far:
        p.add([(-h, 0, -h), (h, 0, -h), (h, 0, h), (-h, 0, h), (-h * .74, -STONE_DEEP, -h), (h * .74, -STONE_DEEP, -h), (h * .74, -STONE_DEEP, h * .48), (-h * .74, -STONE_DEEP, h * .48), (0, -STONE_DEEP - 4.5, -h * .5)],
              [(0, 1, 2, 3), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7), (4, 5, 8), (5, 6, 8), (6, 7, 8), (7, 4, 8)], 'rock', out=(0, -4, 0)); return
    p.k.block((-h, -h, -STONE_DEEP), (h, h, 0), cell=2.1, r=.09, chip=1.6, amt=.04, slot='stone', warp=lean)
    p.add([(-h * .74, -STONE_DEEP, -h), (h * .74, -STONE_DEEP, -h), (h * .74, -STONE_DEEP, h * .48), (-h * .74, -STONE_DEEP, h * .48), (.2, -STONE_DEEP - 2.6, -h * .45)], [(0, 1, 4), (1, 2, 4), (2, 3, 4), (3, 0, 4)], 'stone', out=(0, -6, 0))
    p.tube([(-h - .03, -.3, -h - .03), (h + .03, -.3, -h - .03), (h + .03, -.3, h + .03), (-h - .03, -.3, h + .03), (-h - .03, -.3, -h - .03)], .08, 4, 'gild', False, cap=False)
    for i in range(7):          # gold rungs up the front
        y = -.95 - i * 1.02; p.tube([(-.5, y, -h + .02), (-.5, y, -h - .22), (.5, y, -h - .22), (.5, y, -h + .02)], .05, 4, 'gild', False, cap=False)
    p.shard((h - .45, -.05, -h + .45), (.1, 1, -.1), .17, .7)
    p.cluster((.2, -STONE_DEEP - .3, -.2), (.08, -1, .05), .5, 3.8, 2)


def slide_part(p):
    """one piece of the glass ribbon: 4.2 m long along z, its middle at 0, lips at both sides with a gold rail"""
    L = 2.32; w = RIB_W / 2; V = [(-w, 0, -L), (w, 0, -L), (w, 0, L), (-w, 0, L)]
    p.add(V, [(0, 1, 2, 3)], 'crystal', up=True, free=np.full(4, .6)); p.add([(x, y - .22, z) for x, y, z in V], [(0, 1, 2, 3)], 'crystal', up=False, free=np.full(4, .3))
    for s in (-1, 1):
        q = [(s * w, -.22, -L), (s * w, -.22, L), (s * (w + .12), .55, L), (s * (w + .12), .55, -L)]; p.add(q, [(0, 1, 2, 3)], 'crystal', out=(0, 0, 0), free=np.full(4, .8)); p.add([(x - s * .12, y, z) for x, y, z in q], [(0, 1, 2, 3)], 'crystal', out=(s * 9, 0, 0), free=np.full(4, .8))
        p.tube([(s * (w + .06), .58, -L), (s * (w + .06), .58, L)], .07, 4, 'gild', False, cap=False)
    p.shard((0, -.2, 0), (0, -1, 0), .32, 1.5)


def door_part(p):
    """a door: glass rods like organ pipes, 3.4 m wide and 4.5 m high, its foot at 0"""
    for i in range(9):
        x = -1.5 + i * .375; h = 4.5 - abs(i - 4) * .22; p.tube([(x, 0, 0), (x, h - .35, 0), (x, h, 0)], [.15, .15, .02], 4, 'crystal', False, cap=False, free=[0, .8, 1.])
    p.cube((0, .12, 0), (3.4, .24, .5), 'crystal', 0, 'xXzZY')


def far_part(p):
    """the whole place from far away, for the height it has in the pictures"""
    p.lathe((0., CZ), ROCK[::-2] + ((30.3, -.02),), 20, 'rock', True, warp=rock_warp, cap=True)
    for a in BELL_A:
        arm(p, a, True); x, _, z = P(BELL_R, a); q = Part(kitlib.Kit(1, 0)); bell_part(q, True)
        V = np.concatenate(q.k.V)[:, [0, 2, 1]] + (x, 0, z); T = np.concatenate(q.k.T); p.k.add(B(V), T, None, True, 'crystal')
        p.tube([P(BELL_R, a, BELL_HI), P(BELL_R, a, ARM_TIP - .3)], .22, 3, 'crystal', False, cap=False)
    p.wall(SCREEN, 0, SCREEN_H, 0, 360, 18, 'rock'); p.flat(0, SCREEN, SCREEN_H * .2, 0, 360, 18, 'rock')
    for s in (-1, 1): p.lathe((s * 3.3, 4.5), [(1.05, 0), (.9, 6.8), (.02, 9.6)], 4, 'rock', False, rot=math.pi / 4)
    p.tube([(0, 1., CZ), (0, 5.9, CZ), (0, 7., CZ)], [.8, .7, .03], 4, 'crystal', False, cap=False)
    g = np.random.default_rng(7)
    for i in range(14):
        a = g.uniform(0, 360); y = g.uniform(-48, -10); q = rock_at(a, y); out = q - np.array([0, y, CZ]); out /= np.linalg.norm(out); p.shard(q - out * .6, np.array([0, -1., 0]) + out * g.uniform(.1, .5), g.uniform(.7, 1.3), g.uniform(5, 10.), sides=4)
    for x, y, z, yaw in stones(NOMINAL):
        t = math.radians(yaw); co, si = math.cos(t), math.sin(t); q = Part(kitlib.Kit(1, 0)); stone_part(q, True); V = np.concatenate(q.k.V)[:, [0, 2, 1]]
        V = np.stack([V[:, 0] * co + V[:, 2] * si, V[:, 1], -V[:, 0] * si + V[:, 2] * co], 1) + (x, y, z); p.k.add(B(V), np.concatenate(q.k.T), None, False, 'rock')
    for x, y, z, yaw, tilt, L in ribbon(NOMINAL):
        t = math.radians(yaw); f = np.array((math.sin(t), -math.tan(math.radians(tilt)), math.cos(t))) * (L * math.cos(math.radians(tilt)) / 2 + .15); sd = np.array((math.cos(t), 0, -math.sin(t))) * RIB_W / 2; c = np.array((x, y, z))
        p.add([c - f - sd, c - f + sd, c + f + sd, c + f - sd], [(0, 1, 2, 3)], 'crystal', up=True); p.add([c - f - sd, c - f + sd, c + f + sd, c + f - sd], [(0, 1, 2, 3)], 'crystal', up=False)


# ---------------------------------------------------------------- baking and writing
def light_field(Q):
    L = np.full(len(Q), .34)
    for (x, y, z, r, s) in LIGHTS: L += .9 / (1 + (((Q - (x, y, z)) ** 2).sum(1)) / (r * r * .2))
    L += .5 * np.clip((Q[:, 1] + 6.) / 6., 0, 1)          # daylight falls into the stair mouth
    return np.clip(L, 0, 1)


def make(name, fn, out, seed, ao=2.2, samples=8, light=None, bake=True):
    k = kitlib.Kit(seed, 0); fn(Part(k)); V, T, rnd, smo, sl, uv, pc = k.arrays(); fr = np.concatenate(k.fr)
    e = np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]]); ok = np.linalg.norm(e, axis=1) > 1e-9; T, smo, sl, pc = T[ok], smo[ok], sl[ok], pc[ok]
    N, _ = kitlib._corner(V, T, smo)
    if bake and not FAST: AO, wear = kitlib.bake(V, T, N, ao, samples, False, pc)
    else: AO = np.full((len(T), 3), .85); wear = np.full((len(T), 3), .5)
    if light is not None: AO = np.clip(AO * light(V[T].reshape(-1, 3)[:, [0, 2, 1]]).reshape(-1, 3), 0, 1)
    C = np.ones((len(T), 3, 4)); C[..., 0] = AO; C[..., 1] = wear; C[..., 2] = rnd[T]; C[..., 3] = fr[T]; res = [(V, T, N, C, sl, k.slots, uv)]
    if out != '-':
        os.makedirs(out, exist_ok=True); path = os.path.join(out, name + '.bytes'); kitlib.write(path, res); kb = os.path.getsize(path) // 1024
    else: kb = 0
    print('KIT', name, 'tris', len(T), 'kb', kb, 'slots', k.slots, 'lo', B(V.min(0)).round(1), 'hi', B(V.max(0)).round(1), flush=True); return res


# ---------------------------------------------------------------- the table the game reads
def f(v): return ('%.4f' % v).rstrip('0').rstrip('.') + 'f'
def emit(path, tris):
    o = ['// Made by tools/look/blender/place_choir.py. Do not change it by hand: change the script and run it again.', 'using UnityEngine;', '', 'namespace NeonSyndicate', '{',
         '    /// <summary>The numbers of the Hanging Choir in its own frame: origin at the gate sill on the rim, x across, y up, z goes in, metres.</summary>', '    internal static partial class PlaceChoirPlan', '    {',
         '        /// <summary>Numbers kept for each solid box: middle (3), size (3), turn about the upright axis, tilt about its own x axis.</summary>', '        internal const int SolidStride = 8;',
         '        internal const float CentreZ = %s, TopRadius = %s, WalkRadius = 22f, ScreenRadius = %s, DoorHalf = %s, HallRadius = %s, HallFloor = %s, HallTop = %s, ShrineTop = %s;' % tuple(f(v) for v in (CZ, TOPR, SCREEN, HW, HALLR, HALLY, HALLTOP, SHTOP)),
         '        internal const float BellRadius = %s, BellLow = %s, BellHigh = %s, ChimeRadius = %s, HaloRadius = %s, HaloHeight = %s, HaloTilt = %s, Lip = %s;' % tuple(f(v) for v in (BELL_R, BELL_LO, BELL_HI, CHIME_R, HALO_R, HALO_Y, HALO_TILT, LIP)),
         '        internal const float StairRadius = 16.5f, StairFrom = %s, StairTo = %s, StairRise = %s; internal const int StairSteps = %d;' % (f(STAIR_A[0]), f(STAIR_A[1]), f(RISE), STAIR_N),
         '        internal const float StoneTop = %s, StoneStep = %s, StoneCentreZ = %s, StoneRadius = %s, StoneShift = %s, StoneSize = %s, StoneDeep = %s;' % tuple(f(v) for v in (STONE_TOP, STONE_STEP, STONE_C, STONE_R, STONE_SHIFT, STONE_SIZE, STONE_DEEP)),
         '        internal const float RibbonCentreZ = %s, RibbonRadius = %s, RibbonStartZ = %s, RibbonOut = %s, RibbonWide = %s, RibbonPiece = 4.2f, Nominal = %s;' % tuple(f(v) for v in (RIB_C, RIB_R, RIB_START, RIB_OUT, RIB_W, NOMINAL)),
         '        /// <summary>Where the six bells hang, in degrees from +x towards +z, and the family each one shows.</summary>', '        internal static readonly float[] BellAngle = { %s };' % ', '.join(f(v) for v in BELL_A),
         '        internal static readonly WarFamily[] BellShows = { %s };' % ', '.join('WarFamily.' + v for v in BELL_FAM), '        internal const int FirstBellId = 2003;',
         '        /// <summary>Triangles of each part as it was made: rock, works, hall, bell, stone, ribbon piece, door, far shape.</summary>', '        internal static readonly int[] Triangles = { %s };' % ', '.join(str(t) for t in tris)]
    for n, x, y, z in POINTS: o.append('        internal static readonly Vector3 %s = new Vector3(%s, %s, %s);' % (n, f(x), f(y), f(z)))
    o += ['        /// <summary>Every solid box of the rock (%d). The stones and the ribbon are worked out by Stones and Ribbon.</summary>' % len(SOL), '        internal static readonly float[] SolidData =', '        {']
    for s in SOL: o.append('            ' + ', '.join(f(v) for v in s[1:]) + ',   // ' + s[0])
    o += ['        };', '        /// <summary>The five doors (gate, wheel, breach, guardian, shrine): foot (3), turn, width, height.</summary>', '        internal static readonly float[] DoorData =', '        {']
    for d in DOORS: o.append('            ' + ', '.join(f(v) for v in d) + ',')
    o += ['        };', '        /// <summary>The two real lights: place (3), range, strength.</summary>', '        internal static readonly float[] LightData = { %s };' % ', '.join(f(v) for l in LIGHTS for v in l),
          '        /// <summary>Where he wakes: on the porch, inside the wheel door, at the foot of the stair.</summary>', '        internal static readonly float[] LampData = { %s };' % ', '.join(f(v) for l in LAMPS for v in l),
          '        /// <summary>The walking way on top, from the lip of the porch to the mouth of the stair: place (3).</summary>', '        internal static readonly float[] RouteTop = { %s };' % ', '.join(f(v) for r in ROUTE for v in r),
          '        /// <summary>The walking way below, from the foot of the stair to the start of the ribbon: place (3).</summary>', '        internal static readonly float[] RouteBelow = { %s };' % ', '.join(f(v) for r in ROUTE2 for v in r),
          '        /// <summary>The objects of the place in its own frame; the ids never change. The first two stand on the quay by the first stone.</summary>', '        internal static ObjSpot[] Objects()', '        {', '            return new[]', '            {']
    for k, fam, x, y, z, yaw, i, link in OBJ: o.append('                new ObjSpot { Kind = ObjKind.%s, Family = WarFamily.%s, At = new Vector3(%s, %s, %s), Yaw = %s, Id = %d, Link = %d },' % (k, fam, f(x), f(y), f(z), f(yaw), i, link))
    o += ['            };', '        }', '    }', '}', '']
    # the tests read these numbers too, so the table is public
    open(path, 'w', encoding='ascii', newline='\n').write('\n'.join(o).replace('internal ', 'public ')); print('DATA', path, 'solids', len(SOL), flush=True)


# ---------------------------------------------------------------- pictures
COL = {'rock': (.20, .215, .25), 'stone': (.74, .71, .66), 'gild': (.80, .52, .16), 'crystal': (.05, .20, .30)}
TINT = {'Ember': (1., .27, .05), 'Storm': (.20, .93, .86), 'Void': (.56, .22, 1.), 'Glass': (.68, .90, 1.)}
PALE, GOLD = (.16, .62, 1.), (1., .50, .08)
Q0 = -NOMINAL


def material(name, col, glow=None, power=0., rough=.7, metal=0., shade=True, alpha=1.):
    m = bpy.data.materials.new(name); m.use_nodes = True; nt = m.node_tree; b = nt.nodes['Principled BSDF']
    b.inputs['Base Color'].default_value = (*col, 1); b.inputs['Roughness'].default_value = rough; b.inputs['Metallic'].default_value = metal
    if shade:   # the baked shade, as the game's stone shader reads it
        a = nt.nodes.new('ShaderNodeAttribute'); a.attribute_name = 'Col'; a.attribute_type = 'GEOMETRY'; s = nt.nodes.new('ShaderNodeSeparateColor'); nt.links.new(a.outputs['Color'], s.inputs[0])
        r = nt.nodes.new('ShaderNodeMapRange'); r.inputs['From Min'].default_value = 0; r.inputs['From Max'].default_value = 1; r.inputs['To Min'].default_value = .22; r.inputs['To Max'].default_value = 1.; nt.links.new(s.outputs[0], r.inputs['Value'])
        mx = nt.nodes.new('ShaderNodeMixRGB'); mx.blend_type = 'MULTIPLY'; mx.inputs[0].default_value = 1.; mx.inputs[1].default_value = (*col, 1); nt.links.new(r.outputs[0], mx.inputs[2]); nt.links.new(mx.outputs[0], b.inputs['Base Color'])
    if glow is not None: b.inputs['Emission Color'].default_value = (*glow, 1); b.inputs['Emission Strength'].default_value = power
    if alpha < 1: b.inputs['Alpha'].default_value = alpha; m.surface_render_method = 'BLENDED'
    return m


def put(name, res, mats, loc=(0, 0, 0), yaw=0., tilt=0., scale=(1, 1, 1)):
    V, T, N, C, sl, names, uv = res[0]; me = bpy.data.meshes.new(name); me.from_pydata(V.tolist(), [], T.tolist()); me.update()
    for n in names: me.materials.append(mats[n])
    me.polygons.foreach_set('material_index', sl.astype(np.int32)); a = me.color_attributes.new('Col', 'FLOAT_COLOR', 'CORNER'); a.data.foreach_set('color', C.reshape(-1, 4).astype(np.float32).ravel())
    me.normals_split_custom_set(N.reshape(-1, 3).tolist()); o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); o.location = B(loc); o.scale = B(scale)
    o.rotation_mode = 'XYZ'; o.rotation_euler = (math.radians(-tilt), 0, math.radians(-yaw)); return o


def simple(name, V, F, mat):
    me = bpy.data.meshes.new(name); me.from_pydata([tuple(B(v)) for v in V], [], F); me.materials.append(mat); o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); return o
def cuboid(name, lo, hi, mat):
    V = [(x, y, z) for x in (lo[0], hi[0]) for y in (lo[1], hi[1]) for z in (lo[2], hi[2])]; return simple(name, V, [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)], mat)
def person(at, col=(.75, .12, .10), tall=1.8):
    import bmesh; from mathutils import Matrix
    me = bpy.data.meshes.new('p'); b = bmesh.new(); bmesh.ops.create_cone(b, cap_ends=True, segments=10, radius1=.24, radius2=.17, depth=tall - .25)
    for v in b.verts: v.co.z += (tall - .25) / 2
    bmesh.ops.create_uvsphere(b, u_segments=8, v_segments=6, radius=.13, matrix=Matrix.Translation((0, 0, tall - .12))); b.to_mesh(me); b.free()
    me.materials.append(material('person', col, rough=.8, shade=False)); o = bpy.data.objects.new('p', me); bpy.context.scene.collection.objects.link(o); o.location = B(at); return o


def band(name, pts, across, mat):
    """a ribbon of light through points, as wide as the vector across"""
    Q = np.array(pts, float); W = np.broadcast_to(np.array(across, float), Q.shape); n = len(Q); simple(name, list(Q - W) + list(Q + W), [(i, i + 1, n + i + 1, n + i) for i in range(n - 1)], mat)


def fan_points(a, k):
    """wave k (0 nearest the bell) of the sound that runs from a bell to the prism: its middle line, as the game draws it"""
    d = np.array(P(1, a)) - np.array(P(0, a)); side = np.cross(d, [0, 1, 0]); c = np.array(P(BELL_R - 5.8, a, 6.4)); R = 4.4 + k * 5.2; half = math.radians(30. - k * 5.)
    return [c - d * R * math.cos(t) + side * R * math.sin(t) + (0, .12 * k, 0) for t in np.linspace(-half, half, 7)]


def lights(solved, night, done, near_view):
    k = 1.7 if night else 1.
    halo = material('halo', (0, .02, .05), (.1, .5, 1.) if not done else (1., .55, .12), 1.5 * (1.25 if night else 1.), shade=False, alpha=.75); edge = material('halo edge', (.0, .08, .16), (.05, .3, .5), .6 * k, shade=False, alpha=.5)
    t = math.radians(HALO_TILT); ring = [(HALO_R * math.cos(a), HALO_Y + HALO_R * math.sin(a) * math.sin(t), CZ + HALO_R * math.sin(a) * math.cos(t)) for a in np.linspace(0, 2 * math.pi, 97)]
    out = [np.array((math.cos(a), math.sin(a) * math.sin(t), math.sin(a) * math.cos(t))) for a in np.linspace(0, 2 * math.pi, 97)]
    band('halo', ring, [o * .8 for o in out], halo); band('halo', ring, [(0, .8, 0)] * 97, halo); band('halo', [np.array(r) + o * 1.35 for r, o in zip(ring, out)], [o * .55 for o in out], edge); band('halo', [np.array(r) - o * 1.35 for r, o in zip(ring, out)], [o * .55 for o in out], edge)
    if night or solved >= 6:
        for i, (y0, y1, w0, w1, al) in enumerate(((7, 40, 1.6, 4., .5), (40, 110, 4., 9., .3), (110, 320, 9., 22., .12))):
            m = material('beam', (0, 0, 0), (.12, .55, 1.) if not done else (1., .62, .2), (2.2 if night else 1.6), shade=False, alpha=al * (1. if night else .7))
            for d in ((1, 0, 0), (0, 0, 1)):
                d = np.array(d, float); simple('beam', [np.array((0, y0, CZ)) - d * w0, np.array((0, y0, CZ)) + d * w0, np.array((0, y1, CZ)) + d * w1, np.array((0, y1, CZ)) - d * w1], [(0, 1, 2, 3)], m)
    for i, a in enumerate(BELL_A):
        col = TINT[BELL_FAM[i]]; x, _, z = P(CHIME_R + .55, a); lit = i < solved
        cuboid('gem', (x - .2, 1.55, z - .2), (x + .2, 2.35, z + .2), material('gem', (0, 0, 0), tuple(c * c for c in col) if not lit else GOLD, 1.1, shade=False, alpha=1.))
        bx, _, bz = P(BELL_R, a); b = BELL_LO; dark = material('edge', (.015, .015, .02), rough=.9, shade=False, alpha=.85)
        circ = [(bx + 3.75 * math.cos(t), b + 9.6, bz + 3.75 * math.sin(t)) for t in np.linspace(0, 2 * math.pi, 25)]
        band('sign', circ, [(0, .75, 0)] * 25, material('sign', (0, 0, 0), GOLD if lit else tuple(c * c for c in col), (1.25 if lit else .95), shade=False, alpha=1.))
        for dy in (-1., 1.): band('sign edge', [(x, y + dy, z) for x, y, z in circ], [(0, .22, 0)] * 25, dark)
        if lit:
            cuboid('tongue', (bx - .7, b + .8, bz - .7), (bx + .7, b + 11.6, bz + .7), material('tongue', (0, 0, 0), GOLD, 2. * k, shade=False, alpha=.6)); cuboid('mouth', (bx - 4.6, b - .1, bz - 4.6), (bx + 4.6, b + .1, bz + 4.6), material('mouth', (0, 0, 0), GOLD, 1.6 * k, shade=False, alpha=.45))
            for q in range(5):
                m = material('wave', (0, 0, 0), GOLD, 1.1, shade=False, alpha=.95 - q * .07); pts = fan_points(a, q); band('wave', pts, [(0, .3, 0)] * len(pts), m)
                d = np.array(P(1, a)) - np.array(P(0, a)); band('wave', pts, [d * .3] * len(pts), m); band('wave edge', [np.array(x) - (0, .42, 0) for x in pts], [(0, .12, 0)] * len(pts), dark)
        else:
            cuboid('tongue', (bx - .35, b + 1.2, bz - .35), (bx + .35, b + 4.4, bz + .35), material('tongue', (0, 0, 0), col, 1.6 * k, shade=False, alpha=.5))
    pm = material('prism light', (0, 0, 0), GOLD if solved >= 6 else PALE, (.4 + solved * .2) * k, shade=False, alpha=.25 + .07 * solved); cuboid('prism light', (-.95, 1.4, CZ - .95), (.95, 6.4, CZ + .95), pm)
    lamp = material('lamp', (0, 0, 0), GOLD, 3. * k, shade=False)
    for s in (-1, 1): cuboid('lamp', (s * 2.35 - .2, 3.2, 4.), (s * 2.35 + .2, 3.7, 4.4), lamp)
    for i, (x, y, z, yaw) in enumerate(stones(NOMINAL)):
        t = math.radians(yaw); fr = np.array((-math.sin(t), 0, -math.cos(t))); c = np.array((x, y, z)) + fr * 2.06; sd = np.array((math.cos(t), 0, -math.sin(t)))
        simple('lip', [c - sd * 1.6 + (0, -.05, 0), c + sd * 1.6 + (0, -.05, 0), c + sd * 1.6 + (0, -.55, 0), c - sd * 1.6 + (0, -.55, 0)], [(0, 1, 2, 3)], material('lip', (0, 0, 0), PALE, 1.5, shade=False, alpha=.9))
    if solved >= 6 and near_view:
        cuboid('lens', (-.16, HALLY + 1.5, 47.84), (.16, HALLY + 1.95, 48.16), material('lens', (0, 0, 0), GOLD, 4., shade=False, alpha=.9))
    if done:
        m = material('ribbon light', (0, 0, 0), GOLD, 3. * k, shade=False, alpha=.5)
        for x, y, z, yaw, tilt, L in ribbon(NOMINAL): cuboid('rl', (x - .3, y + .1, z - .3), (x + .3, y + .5, z + .3), m)


VIEWS = {  # camera, target, field of view, time, bells solved, done, the man, open doors, world light
    'far_day': ((-19, Q0 + 1.7, -270), (0, -34, 10), 50, 'day', 0, 0, None, (), 1.), 'far_night': ((-19, Q0 + 1.7, -270), (0, -34, 10), 50, 'night', 0, 0, None, (), 1.),
    'far_done_night': ((-19, Q0 + 1.7, -270), (0, -34, 10), 50, 'night', 6, 1, None, (), 1.), 'side_day': ((-330, Q0 + 31.7, 60), (0, -28, 20), 42, 'day', 0, 0, None, (), 1.),
    'near_day': ((-20, Q0 + 1.7, -112), (0, -30, 0), 68, 'day', 0, 0, (-19.5, Q0, -52), (), 1.), 'near_night': ((-20, Q0 + 1.7, -112), (0, -30, 0), 68, 'night', 0, 0, (-19.5, Q0, -52), (), 1.),
    'foot_day': ((-28.5, Q0 + 1.7, -49.5), (-12, Q0 + 22, -42), 80, 'day', 0, 0, (-23.6, Q0, -43.2), (), 1.), 'foot_night': ((-28.5, Q0 + 1.7, -49.5), (-12, Q0 + 22, -42), 80, 'night', 0, 0, (-23.6, Q0, -43.2), (), 1.),
    'climb': None, 'glide': ((2.6, 13.4, -31.5), (0, 1., 2.), 70, 'day', 0, 0, (0.6, 11., -25.7), (), 1.), 'glide_night': ((2.6, 13.4, -31.5), (0, 1., 2.), 70, 'night', 0, 0, (0.6, 11., -25.7), (), 1.),
    'gate': ((1.4, 1.7, -2.4), (0, 3.2, 12), 72, 'day', 0, 0, (-1.1, 0, 1.6), (), 1.),
    'chime': (P(21.2, 214., 1.7), P(BELL_R, 180., 1.), 70, 'day', 0, 0, P(22.4, 186.), (0,), 1.),
    'wheel_dark': (P(22.3, 97., 1.75), P(37., 141., 4.2), 84, 'day', 0, 0, P(22.9, 116.5), (0,), 1.), 'wheel_half': (P(22.3, 97., 1.75), P(37., 141., 4.2), 84, 'day', 3, 0, P(22.9, 116.5), (0,), 1.),
    'wheel_solved': (P(22.3, 97., 1.75), P(37., 141., 4.2), 84, 'day', 6, 0, P(22.9, 116.5), (0,), 1.), 'wheel_half_night': (P(22.3, 97., 1.75), P(37., 141., 4.2), 84, 'night', 3, 0, P(22.9, 116.5), (0,), 1.),
    'breach': ((1.2, 1.7, 12.4), (-2, 2.6, 36), 78, 'day', 6, 0, (3.4, 0, 21), (0,), 1.), 'court_half': ((1.2, 1.7, 12.4), (-2, 4.6, 36), 84, 'day', 3, 0, (3.4, 0, 21), (0,), 1.), 'hood': ((-6, 1.7, 40.5), P(16.5, 80., 2.), 70, 'day', 6, 0, (-1.4, 0, 45.2), (0, 1, 2), 1.),
    'guardian': (P(12.2, 2., -10.3), (-1, -8.4, 39), 76, 'in', 6, 0, (2.4, HALLY, 33.5), (0, 1, 2), .10), 'pedestal': ((-2.9, -10.3, 45.6), (.4, -10.7, 48.6), 72, 'in', 6, 0, (2.3, HALLY, 49.6), (0, 1, 2, 3), .10),
    'out': ((-13, -5.5, 68), (5, -17, 60), 72, 'day', 6, 1, (-1.2, HALLY, 56.6), (0, 1, 2, 3, 4), 1.),
    'solids': ((-95, 60, -95), (0, -8, 20), 50, 'day', 0, 0, None, (), 1.), 'plan': ((0, 400, 30.01), (0, 0, 30), 22, 'day', 0, 0, None, (), 1.)}
_s = stones(NOMINAL); VIEWS['climb'] = ((_s[9][0] - 3.2, _s[9][1] + 2.2, _s[9][2] - 4.5), (_s[8][0], _s[8][1] - 3., _s[8][2]), 78, 'day', 0, 0, (_s[9][0] + .9, _s[9][1], _s[9][2] + .6), (), 1.)


def pictures(parts, folder, tag, want):
    sc = bpy.context.scene; from mathutils import Vector
    try: sc.render.engine = 'BLENDER_EEVEE'
    except Exception: sc.render.engine = 'BLENDER_EEVEE_NEXT'
    sc.eevee.taa_render_samples = 20; sc.view_settings.view_transform = 'AgX'; sc.view_settings.look = 'AgX - Medium High Contrast'
    try: sc.eevee.use_raytracing = True
    except Exception: pass
    sc.render.resolution_x = 1440; sc.render.resolution_y = 810
    for v in want:
        cam_at, target, fov, when, solved, done, man, opened, amb = VIEWS[v]
        for o in list(sc.objects): bpy.data.objects.remove(o)
        night = when == 'night'; inside = when == 'in'; k = 1.6 if night else 1.
        mo = {'rock': material('rock', COL['rock'], rough=.85), 'stone': material('stone', COL['stone'], rough=.75), 'gild': material('gild', COL['gild'], rough=.3, metal=1.),
              'crystal': material('crystal', COL['crystal'], (.04, .30, .46), .35 * k if not inside else .9, rough=.12)}
        far = v.startswith('far') or v == 'plan0'
        if far: put('far', parts['place_choir_far'], mo)
        else:
            for n in ('rock', 'works', 'hall'): put(n, parts['place_choir_' + n], mo)
            for a in BELL_A: x, _, z = P(BELL_R, a); put('bell', parts['place_choir_bell'], mo, (x, 0, z), 90. - a)
            for x, y, z, yaw in stones(NOMINAL): put('stone', parts['place_choir_stone'], mo, (x, y, z), yaw)
            for x, y, z, yaw, tilt, L in ribbon(NOMINAL): put('slide', parts['place_choir_slide'], mo, (x, y, z), yaw, tilt, (1, 1, L / 4.2))
            for i, d in enumerate(DOORS):
                if i in opened or (done and i in (0, 4)): continue
                put('door', parts['place_choir_door'], mo, d[:3], d[3], 0., (d[4] / 3.4, d[5] / 4.5, 1))
        if v in ('solids', 'plan'):
            sm_ = material('solid', (.9, .25, .1), rough=.6, shade=False, alpha=.45); S = list(SOL)
            for x, y, z, yaw in stones(NOMINAL): S.append(('stone', x, max(y - STONE_DEEP / 2, (y + Q0) / 2), z, STONE_SIZE, min(STONE_DEEP, y - Q0), STONE_SIZE, yaw, 0.))
            for x, y, z, yaw, tilt, L in ribbon(NOMINAL): S.append(('ribbon', x, y - .25, z, RIB_W, .5, L + .5, yaw, tilt))
            for s in S:
                o = cuboid('s', (-s[4] / 2, -s[5] / 2, -s[6] / 2), (s[4] / 2, s[5] / 2, s[6] / 2), sm_); o.rotation_mode = 'XYZ'; o.location = B(s[1:4]); o.rotation_euler = (math.radians(-s[8]), 0, math.radians(-s[7]))
        # the city under it: the canal, the two quays, plain blocks for the houses, the sky, the sun
        gm = material('land', (.30, .29, .27), rough=.95, shade=False); wm = material('water', (.03, .09, .12), rough=.08, shade=False); hm = material('house', (.36, .33, .30), rough=.9, shade=False)
        for s in (-1, 1): cuboid('land', (min(s * 16, s * 900), Q0 - 6, -900), (max(s * 16, s * 900), Q0, 900), gm)
        cuboid('water', (-16, Q0 - 8, -900), (16, Q0 - 4.6, 900), wm); g = np.random.default_rng(3)
        for s in (-1, 1):
            z = -420.
            while z < 380.:
                w = g.uniform(12, 26); h = g.uniform(7, 17); d = g.uniform(14, 24); cuboid('house', (min(s * 31, s * (31 + d)), Q0, z), (max(s * 31, s * (31 + d)), Q0 + h, z + w), hm); z += w + g.uniform(2, 9)
        w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; bg = w.node_tree.nodes['Background']
        bg.inputs['Color'].default_value = (.014, .018, .045, 1) if night else (.33, .50, .82, 1) if not inside else (.30, .40, .60, 1); bg.inputs['Strength'].default_value = (.6 if night else .95) * amb
        if not inside:
            sun = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN')); sc.collection.objects.link(sun); sun.data.energy = .14 if night else 4.; sun.data.color = (.6, .7, 1.) if night else (1., .93, .82)
            sun.rotation_euler = (math.radians(52), 0, math.radians(-140 if not night else 40)); sun.data.angle = .03
        for (x, y, z, rng, st) in LIGHTS:
            l = bpy.data.objects.new('l', bpy.data.lights.new('l', 'POINT')); sc.collection.objects.link(l); l.location = B((x, y, z)); l.data.color = (.62, .88, 1.) if not done else GOLD; l.data.energy = st * rng * rng * 1.6; l.data.shadow_soft_size = .6
        if v not in ('solids', 'plan'): lights(solved, night, done, not far)
        if man is not None: person(man)
        cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.sensor_fit = 'VERTICAL'; cam.data.angle_y = math.radians(fov); cam.data.clip_start = .15; cam.data.clip_end = 2500
        cam.location = B(cam_at); cam.rotation_euler = (Vector(B(target)) - Vector(B(cam_at))).to_track_quat('-Z', 'Y').to_euler()
        if v == 'plan': cam.data.type = 'ORTHO'; cam.data.ortho_scale = 190; cam.location = B((0, 400, 4)); cam.rotation_euler = (0, 0, math.radians(90))
        sc.render.filepath = os.path.join(folder, 'choir_%s_%s.png' % (tag, v)); bpy.ops.render.render(write_still=True); print('PICTURE', sc.render.filepath, flush=True)


if __name__ == '__main__':
    a = sys.argv[sys.argv.index('--') + 1:]; out, pv, data = a[0], a[1], a[2]; FAST = '+fast' in a
    solids(); parts = {}
    parts['place_choir_rock'] = make('place_choir_rock', rock_part, out, 21, ao=5., samples=8)
    parts['place_choir_works'] = make('place_choir_works', works_part, out, 22, ao=2.4, samples=8)
    parts['place_choir_hall'] = make('place_choir_hall', hall_part, out, 23, light=light_field, bake=False)
    parts['place_choir_bell'] = make('place_choir_bell', bell_part, out, 24, ao=4., samples=8)
    parts['place_choir_stone'] = make('place_choir_stone', stone_part, out, 25, ao=1.6, samples=8)
    parts['place_choir_slide'] = make('place_choir_slide', slide_part, out, 26, bake=False)
    parts['place_choir_door'] = make('place_choir_door', door_part, out, 27, bake=False)
    parts['place_choir_far'] = make('place_choir_far', far_part, out, 21, bake=False, light=lambda Q: np.where(Q[:, 2] < -20., 1.17, .8))
    t = [len(parts['place_choir_' + n][0][1]) for n in ('rock', 'works', 'hall', 'bell', 'stone', 'slide', 'door', 'far')]
    near_t = t[0] + t[1] + t[2] + 6 * t[3] + len(stones(NOMINAL)) * t[4] + len(ribbon(NOMINAL)) * t[5] + 5 * t[6]
    print('TOTAL near', near_t, 'far', t[7], 'solids', len(SOL), 'stones', len(stones(NOMINAL)), flush=True)
    if data != '-': emit(data, t)
    if pv != '-':
        os.makedirs(pv, exist_ok=True); tag = next((x[5:] for x in a if x.startswith('+tag=')), 'r1'); want = next((x[6:].split(',') for x in a if x.startswith('+view=')), list(VIEWS))
        pictures(parts, pv, tag, want)
    print('DONE', flush=True)
