"""The Stormcage Spire, fourth of the six hidden places: a dead iron tower with four ring cages hung on it, a crown of
claws that takes the lightning, a lift, two anchor rings, a hoist and a zip rail back to the ground. Run inside Blender:
  blender -b --factory-startup -t 4 -P place_cage.py -- <Resources/Look/Kit or -> <picture folder or -> <PlaceCage.Data.cs or -> [+fast] [+view=a,b] [+tag=r1]
The frame of the design: origin on the glass sand in front of the lift gate, x across, y up, z goes in, metres.
This script is the one source of the numbers: it makes the meshes (place_cage_*.bytes), the pictures, and the table of
solid boxes, pieces, doors, lights and objects the game reads (Gameplay/Places/PlaceCage.Data.cs)."""
import bpy, sys, os, math, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import kitlib
import place_base as K
from place_base import B, f

# ---------------------------------------------------------------- the plan (metres)
T = (0., 22.)                               # the axis of the tower
CORE = 4.                                   # half the side of the shaft
FLOOR = (20., 40., 60., 78.)                # the floors of the four cages
RAD = (12., 12., 13., 14.)                  # their radii (inner face of the bars)
HIGH = (8.4, 8.4, 8.4, 3.4)                 # floor to the top of the roof (the fourth is open to the sky)
WALL = .5                                   # how thick a cage wall is
COLLAR = ((28.4, 33., 6.), (33., 37., 5.), (48.4, 53., 6.), (53., 57., 5.))   # y0, y1, half side: the ledges on the shaft
LIFT = (0., 5.6); LIFT_Y = (.3, 20.); LIFT_HALF = 1.6
HOIST = (15.8, 22.); HOIST_Y = (40., 60., 78.)
SLED_HEAD = (0., 78., 47.3); SLED_FOOT = (0., .3, 134.)
PORCH_A = (315., 225.)                      # where the two outer porches hang (cage 2, cage 3), degrees from +x towards +z
PORCH_LONG, PORCH_WIDE = 4., 4.4
CABLE_A = (30., 150., 210., 330.)
HOOP_Y, HOOP_R, HOOP_TILT = 89., 20.5, 18.
PLINTH = 25.5                               # the apothem of the twelve sided ground
FAST = False


def polar(r, a, y=0.):
    t = math.radians(a); return (T[0] + r * math.cos(t), y, T[1] + r * math.sin(t))
def yaw_of(a): return 90. - a


# ---------------------------------------------------------------- solid boxes
def solids():
    K.SOL.clear()
    K.slab12('plinth', T, PLINTH, -8., 0.); K.box('pad', -4, 4, -8, 0, 130, 142)
    K.box('base', -6, 6, 0, 3, 16, 28); K.box('base', -5, 5, 3, 6, 17, 27)
    K.box('core', -CORE, CORE, 6, 40, 18, 26); K.box('core', -CORE, CORE, 48, 77.5, 18, 26)
    for sx in (-1, 1):
        for sz in (-1, 1): K.box('post', sx * 3.4 - .6, sx * 3.4 + .6, 40, 48, 22 + sz * 3.4 - .6, 22 + sz * 3.4 + .6)
    skips = ((), (0,), (0, 15), (0, 6))
    for i in range(4):
        K.slab12('deck', T, RAD[i] + .45, FLOOR[i] - .5, FLOOR[i])
        if i < 3: K.slab12('roof', T, RAD[i] + .45, FLOOR[i] + 8., FLOOR[i] + 8.4)
        K.ring('cage wall', T, RAD[i], WALL, FLOOR[i], FLOOR[i] + HIGH[i], n=24, skip=skips[i])
    for (y0, y1, h) in COLLAR: K.box('collar', -h, h, y0, y1, 22 - h, 22 + h)
    K.box('porch', -6, 6, 19.5, 20, 7.2, 11.)
    for (a, R, y) in ((255., RAD[0], 20.), (315., RAD[1], 40.)):     # the ladders stand proud of the wall and of the lip of the roof: one unbroken face to climb
        c = polar(R + WALL + .25, a, y + 4.2); K.rbox('ladder', c[0], c[1], c[2], 1.5, 8.4, .5, yaw_of(a))
    for i, a in enumerate(PORCH_A):
        c = polar(RAD[i + 1] + WALL + PORCH_LONG / 2, a, FLOOR[i + 1] - .25); K.rbox('porch', c[0], c[1], c[2], PORCH_WIDE, .5, PORCH_LONG, yaw_of(a))
    # the lift house, the hoist and its three bridges, the lintel over the wheel door
    for s in (-1, 1): K.box('lift mast', s * 2.1 - .2, s * 2.1 + .2, 0, 21.5, 7.3, 7.7); K.box('gate post', s * 2. - .15, s * 2. + .15, 0, 3.6, 3.55, 3.85)
    K.box('gate head', -2.15, 2.15, 3.4, 3.8, 3.55, 3.85)
    K.box('bridge', 12., 14.2, 39.5, 40, 20.2, 23.8); K.box('bridge', 13., 14.2, 59.5, 60, 20.2, 23.8); K.box('bridge', 13.6, 14.2, 77.5, 78, 20.2, 23.8)
    K.box('hoist guard', 17.4, 17.7, 38, 81.5, 20.4, 23.6); K.box('hoist mast', 15.6, 16., 38, 81.5, 20., 20.4); K.box('hoist mast', 15.6, 16., 38, 81.5, 23.6, 24.)
    K.box('lintel', 13., 13.5, 64.5, 68.4, 20.2, 23.8)
    # the wheel room: three engines on the shaft and the breaker by the way in
    for (x, z, yw) in ENGINES: K.rbox('engine', x + .8 * math.sin(math.radians(yw)), 61.6, z + .8 * math.cos(math.radians(yw)), 3., 3.2, 1.6, yw)
    K.box('breaker', BREAKER[0] - .35, BREAKER[0] + .35, 60, 61.5, BREAKER[2] - .35, BREAKER[2] + .35)
    K.box('socket', SOCKET[0] - .35, SOCKET[0] + .35, 0, 1.5, SOCKET[2] - .35, SOCKET[2] + .35)
    # the top ring: the feet of the claws, two dead coils, the shrine bay and its pedestal
    for c in COILS: K.box('coil', c[0] - .5, c[0] + .5, 78, 80.2, c[2] - .5, c[2] + .5)
    K.box('bay', -5, 5, 77.5, 78, 35.5, 45.72); K.box('bay wall', -5, -4.6, 78, 81.4, 36.2, 45.5); K.box('bay wall', 4.6, 5, 78, 81.4, 36.2, 45.5)
    K.box('bay wall', -5, -1.8, 78, 81.4, 45.1, 45.5); K.box('bay wall', 1.8, 5, 78, 81.4, 45.1, 45.5); K.box('bay head', -1.8, 1.8, 81.2, 81.6, 45.1, 45.5)
    K.box('pedestal', -.6, .6, 78, 79.1, 39.9, 41.1)
    for (z, h) in PYLONS: K.box('pylon', -.7, .7, 0, h, z - .7, z + .7)
    for a in CABLE_A: c = polar(24., a, .8); K.rbox('anchor', c[0], c[1], c[2], 1.6, 1.6, 1.6, yaw_of(a))


ENGINES = ((0., 18., 180.), (-4., 22., 270.), (0., 26., 0.))      # x, z of the foot on the shaft face, yaw (it looks away from the shaft)
ENGINE_SHOWS = ('Void', 'Glass', 'Void'); ENGINE_WANTS = ('Storm', 'Ember', 'Storm')
BREAKER = polar(11.7, 240., 60.); SOCKET = (2.9, 0., 2.6)
COILS = (polar(10.5, 150., 78.), polar(10.5, 210., 78.))
def rail_y(z): return SLED_HEAD[1] + (SLED_FOOT[1] - SLED_HEAD[1]) * (z - SLED_HEAD[2]) / (SLED_FOOT[2] - SLED_HEAD[2])
PYLONS = ((76., rail_y(76.) - 1.2), (105., rail_y(105.) - 1.2))

# the five doors: middle x y z, size x y z when shut (gate of the lift, wheel door at the hoist, top dock, shrine door, sled gate)
DOORS = ((0., 1.7, 3.7, 3.7, 3.4, .4), (13.25, 62.25, 22., .5, 4.5, 3.5), (14.2, 79.6, 22., .5, 3.2, 3.7), (0., 79.6, 36.2, 3.7, 3.2, .5), (0., 79.6, 45.3, 3.6, 3.2, .5))
# lights: x y z, range, strength, shadows (six, one with shadows)
LIGHTS = ((1.6, 2.6, 2.), 12., 2., 0), ((-2., 22.6, 8.4), 12., 1.8, 0), ((-7.5, 65.2, 15.), 20., 2.5, 1), ((0., 43.2, 22.), 20., 2.2, 0), ((0., 83.5, 22.), 20., 2.2, 0), ((0., 80.7, 40.5), 9., 2., 0)
LAMPS = ((0., 0., -1.5), (2.5, 20., 8.6), polar(9.5, 225., 60.), (10.5, 78., 22.))
POINTS = (('BreachCentre', 0., 40., 22.), ('GuardianCentre', 0., 78., 22.), ('GuardianSpawn', 0., 78., 31.), ('ShrineSpot', 0., 79.15, 40.5), ('ShortCutEnd', 0., 0., 139.5),
          ('Axis', 0., 0., 22.), ('CrownTip', 0., 105.4, 22.), ('SocketAt', SOCKET[0], 1.45, SOCKET[2]), ('BreakerAt', BREAKER[0], 61.4, BREAKER[2]),
          ('LiftFoot', LIFT[0], LIFT_Y[0], LIFT[1]), ('LiftHead', LIFT[0], LIFT_Y[1], LIFT[1]), ('SledHead',) + SLED_HEAD, ('SledFoot',) + SLED_FOOT,
          ('HoopAt', 0., HOOP_Y, 22.), ('CoilA',) + COILS[0], ('CoilB',) + COILS[1])
# the two anchor rings: where he stands, the three points of the pull (out under the porch, up past its lip, down on it), the ring itself
def ring_row(i):
    a = PORCH_A[i]; R = RAD[i + 1] + WALL; y = FLOOR[i + 1]; s = COLLAR[i * 2 + 1]; d = (math.cos(math.radians(a)), math.sin(math.radians(a)))
    stand = (T[0] + (s[2] - .5) * (1 if d[0] > 0 else -1), s[1], T[1] - (s[2] - .5)); out = R + PORCH_LONG + .9
    return stand + polar(out, a, s[1]) + polar(out, a, y + .4) + polar(R + PORCH_LONG - 1.3, a, y + .05) + polar(R + PORCH_LONG + .9, a, y - 1.5)
RINGS = (ring_row(0), ring_row(1))
OBJ = (('DeadLift', 'Storm', SOCKET[0], 0., SOCKET[2], 180., 4001, -1), ('AnchorRing', 'Void') + RINGS[0][12:15] + (yaw_of(PORCH_A[0]), 4002, -1), ('AnchorRing', 'Void') + RINGS[1][12:15] + (yaw_of(PORCH_A[1]), 4003, -1),
       ('WheelLock', 'Void', 0., 60., 16.4, 180., 4004, -1), ('WheelLock', 'Glass', -5.6, 60., 22., 270., 4005, -1), ('WheelLock', 'Void', 0., 60., 27.6, 0., 4006, -1),
       ('Node', 'Storm', BREAKER[0], 60., BREAKER[2], 0., 4007, -1), ('DeadBeacon', 'Storm') + COILS[0] + (0., 4008, -1), ('DeadBeacon', 'Storm') + COILS[1] + (0., 4009, -1),
       ('Stele', 'Storm', -3.2, 0., 1.2, 180., 4010, -1), ('EchoChest', 'Storm') + polar(9.5, 100., 60.) + (190., 4011, -1), ('Breakable', 'Storm', -4.2, 20., 8.4, 0., 4012, -1),
       ('Breakable', 'Storm') + polar(9., 60., 40.) + (0., 4013, -1), ('Breakable', 'Storm', 3.6, 78., 43.6, 0., 4014, -1))


def route():
    """the way of the plan: x y z and how he gets THERE (0 walk, 1 climb, 2 ride, 3 the pull of a ring, 4 through a door)"""
    lad1 = polar(RAD[0] + WALL + 1., 255., 20.); top1 = polar(RAD[0] - .1, 255., 28.4); lad2 = polar(RAD[1] + WALL + 1., 315., 40.); top2 = polar(RAD[1] - .1, 315., 48.4)
    r = [(0, 0, -2, 0), (0, 0, 3.0, 0), (0, LIFT_Y[0], 5.6, 4), (0, LIFT_Y[1], 5.6, 2), (0, 20, 8.4, 0), lad1 + (0,), top1 + (1,), (-3, 28.4, 15.5, 0), (-3, 33, 16.5, 1), (-3, 37, 17.5, 1), RINGS[0][0:3] + (0,),
         RINGS[0][9:12] + (3,), lad2 + (0,), top2 + (1,), (3, 48.4, 15.5, 0), (3, 53, 16.5, 1), (3, 57, 17.5, 1), RINGS[1][0:3] + (0,), RINGS[1][9:12] + (3,),
         polar(10.4, 225., 60.) + (0,), polar(9.6, 262., 60.) + (0,), polar(9.6, 315., 60.) + (0,), (11.5, 60, 22, 0), (HOIST[0], 60, 22, 4), (HOIST[0], 40, 22, 2), (10.5, 40, 22, 0), (0, 40, 22, 0),
         (10.5, 40, 22, 0), (HOIST[0], 40, 22, 0), (HOIST[0], 78, 22, 2), (11.5, 78, 22, 4), (0, 78, 22, 0), (0, 78, 34.6, 0), (0, 78, 37.6, 4), (0, 78, 39.2, 0), (2.4, 78, 39.2, 0), (2.4, 78, 43.4, 0), (0, 78, 44.2, 0),
         (0, 78, 47.3, 4), SLED_FOOT + (2,), (0, 0, 139.5, 0)]
    return r


# ---------------------------------------------------------------- the pieces and where each stands (the game joins them by surface)
PIECES = []    # part, x y z, yaw, pitch, scale x y z, family (-1 the place's own)
def piece(part, at, yaw=0., pitch=0., scale=(1., 1., 1.), fam=-1): PIECES.append((part, at[0], at[1], at[2], yaw, pitch, scale[0], scale[1], scale[2], fam))
FAM = {'Ember': 0, 'Storm': 1, 'Void': 2, 'Glass': 3}     # the numbers of WarFamily in the game


def layout():
    PIECES.clear(); ax = lambda y: (T[0], y, T[1])
    piece('place_cage_foot', (0, 0, 0)); piece('place_cage_works', (0, 0, 0)); piece('place_cage_crown', (0, 0, 0))
    for (y0, y1) in ((6., 20.), (20., 28.), (28.4, 40.), (48.4, 60.), (60., 68.), (68.4, 77.5)): piece('place_cage_shaft', ax(y0), scale=(1, (y1 - y0) / 12., 1))
    for y in (28.4, 48.4): piece('place_cage_collar', ax(y))
    for (y, h) in ((6.6, 12.8), (20.3, 7.4), (68.8, 8.4)): piece('place_cage_coil', ax(y), scale=(1, h / 9., 1))
    skips = ((), (0,), (0, 15), (0, 6))
    for i in range(4):
        s = RAD[i] / 12.; piece('place_cage_deck', ax(FLOOR[i]), yaw=i * 37., scale=(s, 1, s))
        if i < 3: piece('place_cage_deck', ax(FLOOR[i] + 8.4), yaw=i * 37. + 19., scale=(s, .8, s))
        for k in range(24):
            if k not in skips[i]: piece('place_cage_panel', ax(FLOOR[i]), yaw=yaw_of(k * 15.), scale=(s, HIGH[i] / 8.4, s))
    for i in range(3): s = RAD[i] / 12.; piece('place_cage_hang', ax(FLOOR[i] + 8.4), scale=(s, (11. if i < 2 else 9.) / 11., s))
    piece('place_cage_ladder', ax(20.), yaw=yaw_of(255.)); piece('place_cage_ladder', ax(40.), yaw=yaw_of(315.))
    for i, a in enumerate(PORCH_A): piece('place_cage_porch', polar(RAD[i + 1] + WALL, a, FLOOR[i + 1]), yaw=yaw_of(a))
    for i, (x, z, yw) in enumerate(ENGINES):
        piece('place_cage_engine', (x, 60., z), yaw=yw); s, c = math.sin(math.radians(yw)), math.cos(math.radians(yw))
        piece('place_cage_gem', (x + .65 * s, 62.25, z + .65 * c), yaw=yw + 40. * i, scale=(1.5, 1.5, 1.5), fam=FAM[ENGINE_SHOWS[i]])
        piece('place_cage_gem', (x + 1.52 * s, 61.2, z + 1.52 * c), yaw=yw, pitch=90., scale=(.55, .55, .55), fam=FAM[ENGINE_WANTS[i]])
    piece('place_cage_breaker', (BREAKER[0], 60., BREAKER[2]), yaw=40.); piece('place_cage_breaker', (SOCKET[0], 0., SOCKET[2]), yaw=200.)
    for c in COILS: piece('place_cage_breaker', c, yaw=90., scale=(1.45, 1.45, 1.45))
    for a in CABLE_A:
        p0, p1 = np.array(polar(14.3, a, 77.6)), np.array(polar(24., a, 1.5))
        for t in (.3, .62): q = p0 + (p1 - p0) * t; piece('place_cage_insul', (q[0], q[1] - 1.25 - 1.2 * 4 * t * (1 - t), q[2]), yaw=a)
    for i in range(3):
        for k in range(3): piece('place_cage_insul', polar(RAD[i] - 1.2, 20. + 120. * k + 50. * i, FLOOR[i] - 2.3), yaw=k * 70.)


# ---------------------------------------------------------------- mesh tools
def beam(p, a, b, w, slot='iron'): p.tube([a, b], w * .7071, 4, slot, cap=True, smooth=False, twist=math.pi / 4)
def pipe(p, pts, r, seg=6, slot='iron'): p.tube(pts, r, seg, slot, cap=True, smooth=True)
def drum(p, c, r, y0, y1, n=12, slot='iron', rot=0., r1=None, bottom=True):
    """an upright prism of n sides round c = (x, z); r1 is its radius at the top"""
    r1 = r if r1 is None else r1; a = np.arange(n) * 2 * math.pi / n + rot; V = [(c[0] + r * math.cos(t), y0, c[1] + r * math.sin(t)) for t in a] + [(c[0] + r1 * math.cos(t), y1, c[1] + r1 * math.sin(t)) for t in a]
    mid = (c[0], (y0 + y1) / 2, c[1]); p.add(V, [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)], slot, False, out=mid)
    p.add(V[n:] + [(c[0], y1, c[1])], [(i, (i + 1) % n, n) for i in range(n)], slot, False, up=True)
    if bottom: p.add(V[:n] + [(c[0], y0, c[1])], [(i, (i + 1) % n, n) for i in range(n)], slot, False, up=False)
def wheel(p, c, r, z0, z1, n=12, slot='iron', hole=0.):
    """a disc whose axle lies along z (a flywheel on the face of an engine)"""
    a = np.arange(n) * 2 * math.pi / n; V = [(c[0] + r * math.cos(t), c[1] + r * math.sin(t), z0) for t in a] + [(c[0] + r * math.cos(t), c[1] + r * math.sin(t), z1) for t in a]
    mid = (c[0], c[1], (z0 + z1) / 2); p.add(V, [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)], slot, False, out=mid)
    for (off, z, s) in ((n, z1, 1), (0, z0, -1)): p.add(V[off:off + n] + [(c[0], c[1], z)], [(i, (i + 1) % n, n) for i in range(n)], slot, False, out=(c[0], c[1], z - s * 9))
def gem(p, at, size, slot='crystal', n=5, seed=0):
    g = np.random.default_rng(40 + seed); p.shard(at, (g.uniform(-.08, .08), 1, g.uniform(-.08, .08)), .27 * size, 1.35 * size, slot, 6, tip=.4)
    for i in range(n):
        a = i * 2 * math.pi / n + g.uniform(0, 1); d = (math.cos(a) * g.uniform(.35, .7), 1., math.sin(a) * g.uniform(.35, .7)); s = size * g.uniform(.4, .7)
        p.shard((at[0] + .16 * size * math.cos(a), at[1], at[2] + .16 * size * math.sin(a)), d, .2 * s, 1.1 * s, slot, 5, tip=.45)
def plate(p, a0, a1, r0, r1, y0, y1, slot):
    """a piece of wall between two angles (degrees, about the axis of the piece) and two radii"""
    V = [(r * math.cos(math.radians(a)), y, r * math.sin(math.radians(a))) for a in (a0, a1) for y in (y0, y1) for r in (r0, r1)]
    p.add(V, [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)], slot, False, out=np.mean(V, 0))


# ---------------------------------------------------------------- the parts
def foot_part(p):
    g = p.g; n = 24; R = PLINTH / math.cos(math.radians(15.))
    # glass sand on a ground of twelve sides, held by a ring of rusted plates
    rings = [R, R * .82, R * .62, R * .42, R * .24]; V = []
    for r in rings:
        for i in range(n):
            a = i * 2 * math.pi / n + math.radians(15.); rr = (R if i % 2 == 0 else PLINTH) if r == R else r
            V.append((T[0] + rr * math.cos(a), 0., T[1] + rr * math.sin(a)))
    V = np.array(V); V[n:, 1] = .01 + .05 * kitlib.fbm(V[n:] * .3 + 4., 1., 2, 3)
    F = [(k * n + i, k * n + (i + 1) % n, (k + 1) * n + (i + 1) % n, (k + 1) * n + i) for k in range(len(rings) - 1) for i in range(n)]
    V = np.concatenate([V, [[T[0], .03, T[1]]]]); F += [((len(rings) - 1) * n + i, (len(rings) - 1) * n + (i + 1) % n, len(V) - 1) for i in range(n)]; p.add(V, F, 'sand', True, up=True)
    rim = V[:n]; W = np.concatenate([rim, rim + [0, -8., 0]]); p.add(W, [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)], 'rust', False, out=(T[0], -4., T[1]))
    for i in range(0, n, 2): a = rim[i]; d = (a - [T[0], 0, T[1]]) / R; beam(p, a + d * .15 + [0, .25, 0], a + d * .15 + [0, -8, 0], .5, 'iron')
    # the foundation of the shaft: two steps of riveted plate with ribs
    p.cube(-6, 6, 0, 3, 16, 28, 'iron'); p.cube(-5, 5, 3, 6, 17, 27, 'iron')
    for s in (-1, 1):
        for q in (-4.5, -1.5, 1.5, 4.5):
            beam(p, (q, 0, 22 + s * 6.12), (q, 3.1, 22 + s * 6.12), .34, 'rust'); beam(p, (s * 6.12, 0, 22 + q), (s * 6.12, 3.1, 22 + q), .34, 'rust')
            beam(p, (q * .8, 3, 22 + s * 5.1), (q * .8, 6.1, 22 + s * 5.1), .3, 'rust'); beam(p, (s * 5.1, 3, 22 + q * .8), (s * 5.1, 6.1, 22 + q * .8), .3, 'rust')
    # the gate of the lift, the bed it rests on
    for s in (-1, 1): beam(p, (s * 2., 0, 3.7), (s * 2., 3.6, 3.7), .3)
    beam(p, (-2.15, 3.6, 3.7), (2.15, 3.6, 3.7), .4); p.cube(-1.9, 1.9, 0, .06, 3.9, 7.4, 'rust', faces='xXzZY')
    # the anchors of the four guy cables, and glass that the lightning made of the sand
    for a in CABLE_A:
        c = polar(24., a, 0.); drum(p, (c[0], c[2]), 1.1, 0., 1.6, 6, 'iron', rot=math.radians(a), r1=.8); pipe(p, [(c[0], 1.6, c[2]), (c[0], 2., c[2])], .16, 5, 'rust')
    for i in range(16):
        a = g.uniform(0, 360); c = polar(g.uniform(9., 23.), a, .0)
        if abs(c[0]) < 4.5 and c[2] < 16: continue
        for j in range(int(g.integers(2, 5))):
            d = (g.uniform(-.5, .5), 1., g.uniform(-.5, .5)); p.shard((c[0] + g.uniform(-.4, .4), -.05, c[2] + g.uniform(-.4, .4)), d, g.uniform(.05, .11), g.uniform(.25, .6), 'crystal', 5)
    # the pad where the zip rail ends
    p.cube(-4, 4, -8, 0, 130, 142, 'rust'); p.cube(-1.9, 1.9, 0, .05, 131.8, 136.2, 'iron', faces='xXzZY')


def shaft_part(p):
    """twelve metres of the shaft round its own axis: four corner posts, dark plates set back, cross braces, conduits"""
    c = CORE
    for sx in (-1, 1):
        for sz in (-1, 1): p.cube(min(sx * c, sx * (c - .45)), max(sx * c, sx * (c - .45)), 0, 12, min(sz * c, sz * (c - .45)), max(sz * c, sz * (c - .45)), 'iron', faces='xXzZ')
    p.cube(-c + .25, c - .25, 0, 12, -c + .25, c - .25, 'rust', faces='xXzZ')
    for y in (0., 6., 12.):
        for s in (-1, 1):
            if y < 12: beam(p, (-c + .4, y + .3, s * (c - .08)), (c - .4, y + 5.7, s * (c - .08)), .26); beam(p, (c - .4, y + .3, s * (c - .08)), (-c + .4, y + 5.7, s * (c - .08)), .26)
            if y < 12: beam(p, (s * (c - .08), y + .3, -c + .4), (s * (c - .08), y + 5.7, c - .4), .26); beam(p, (s * (c - .08), y + .3, c - .4), (s * (c - .08), y + 5.7, -c + .4), .26)
            yy = min(max(y, .2), 11.8); beam(p, (-c, yy, s * (c + .02)), (c, yy, s * (c + .02)), .4); beam(p, (s * (c + .02), yy, -c), (s * (c + .02), yy, c), .4)
    for s in (-1, 1): pipe(p, [(s * 1.2, 0, c + .16), (s * 1.2, 12, c + .16)], .14, 6, 'rust'); pipe(p, [(c + .16, 0, s * 2.2), (c + .16, 12, s * 2.2)], .12, 6, 'rust')


def collar_part(p):
    """the two ledges of one climb: a wide box and a narrower one on it, with ribs that carry the lip"""
    (y0, y1, h0), (_, y2, h1) = COLLAR[0], COLLAR[1]; a, b = y1 - y0, y2 - y0
    p.cube(-h0, h0, 0, a, -h0, h0, 'iron'); p.cube(-h1, h1, a, b, -h1, h1, 'iron')
    for (h, ya, yb) in ((h0, 0., a), (h1, a, b)):
        for s in (-1, 1):
            for q in np.linspace(-h + .5, h - .5, 5): beam(p, (q, ya, s * (h + .06)), (q, yb - .25, s * (h + .06)), .22, 'rust'); beam(p, (s * (h + .06), ya, q), (s * (h + .06), yb - .25, q), .22, 'rust')
            beam(p, (-h - .1, yb - .12, s * (h + .04)), (h + .1, yb - .12, s * (h + .04)), .24, 'rust'); beam(p, (s * (h + .04), yb - .12, -h - .1), (s * (h + .04), yb - .12, h + .1), .24, 'rust')


def coil_part(p):
    """nine metres of crystal coil wound round the shaft, held off it by iron arms"""
    n = 54; t = np.linspace(0, 1, n + 1); a = t * 2 * math.pi * 2.25; r = 5.95
    p.tube(np.stack([r * np.cos(a), t * 9., r * np.sin(a)], 1), .27, 5, 'crystal', cap=True, smooth=False)
    for i in range(0, n + 1, 6): c, s = math.cos(a[i]), math.sin(a[i]); k = 4.2 / max(abs(c), abs(s)); beam(p, (k * c, t[i] * 9., k * s), (r * c, t[i] * 9., r * s), .16, 'rust')


def deck_part(p):
    """a round floor of plates, 12 m in radius, top at 0: ring girder, ribs under it, chains that hang"""
    K.slabs_round(p, (0., 0.), 0., 12.45, 0., slot='iron', depth=2.05, gap=.06, jit=.02, miss=0.)
    n = 24; a = np.arange(n) * 2 * math.pi / n; R0 = 12.5
    V = [(R0 * math.cos(t), -.08, R0 * math.sin(t)) for t in a] + [(R0 * math.cos(t), -.5, R0 * math.sin(t)) for t in a] + [(0, -.5, 0)] + [(R0 * math.cos(t), .06, R0 * math.sin(t)) for t in a] + [((R0 - .3) * math.cos(t), .06, (R0 - .3) * math.sin(t)) for t in a] + [((R0 - .3) * math.cos(t), -.1, (R0 - .3) * math.sin(t)) for t in a]
    V = np.array(V); p.add(V, [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)], 'rust', False, out=(0, -.3, 0)); p.add(V, [(n + i, n + (i + 1) % n, 2 * n) for i in range(n)], 'iron', False, up=False)
    W = [(R0 * math.cos(t), -.09, R0 * math.sin(t)) for t in a] + [(0, -.09, 0)]; p.add(W, [(i, (i + 1) % n, n) for i in range(n)], 'iron', False, up=True)
    o = 2 * n + 1; p.add(V, [(i, (i + 1) % n, o + (i + 1) % n, o + i) for i in range(n)], 'rust', False, out=(0, -.3, 0)); p.add(V, [(o + i, o + (i + 1) % n, o + n + (i + 1) % n, o + n + i) for i in range(n)], 'rust', False, up=True)
    p.add(V, [(o + n + i, o + n + (i + 1) % n, o + 2 * n + (i + 1) % n, o + 2 * n + i) for i in range(n)], 'rust', False, out=(0, 9, 0), inv=True)
    for i in range(8): t = i * math.pi / 4 + .2; beam(p, (4.4 * math.cos(t), -.68, 4.4 * math.sin(t)), (12.3 * math.cos(t), -.68, 12.3 * math.sin(t)), .34, 'iron')
    for i in range(5): t = i * 2 * math.pi / 5 + .9; q = (11.6 * math.cos(t), -.6, 11.6 * math.sin(t)); p.chain(q, (q[0], -.6 - 2.2 - 1.4 * (i % 3), q[2]), 0., .09, 'rust')


def panel_part(p):
    """fifteen degrees of cage wall at radius 12, 8.4 m high, round the axis of the cage (its middle looks along +z)"""
    r = 12.25; pt = lambda a, y, rr=r: (rr * math.cos(math.radians(a)), y, rr * math.sin(math.radians(a)))
    beam(p, pt(82.5, 0), pt(82.5, 8.4), .36); plate(p, 82.5, 97.5, 12.14, 12.36, 0., 1.05, 'rust')
    for a in (86.25, 90., 93.75): beam(p, pt(a, 1.05), pt(a, 8.2), .17)
    for y in (1.15, 4.3, 8.15): beam(p, pt(82.5, y), pt(97.5, y), .26 if y > 5 else .2, 'rust' if y < 5 else 'iron')


def ladder_part(p):
    """the rungs up the outside of a cage wall (same frame as the panel)"""
    z = 13.08; p.cube(-.75, .75, 0., 8.4, 12.52, 13., 'iron')
    for s in (-1, 1): beam(p, (s * .62, .0, z), (s * .62, 8.38, z), .14, 'rust')
    for i in range(20): y = .35 + i * .41; beam(p, (-.62, y, z), (.62, y, z), .08, 'rust')
    for y in (.3, 4.2, 8.1):
        for s in (-1, 1): beam(p, (s * .62, y, z), (s * .62, y, z - .3), .1)


def porch_part(p):
    """a plate that hangs outside a cage (origin on the wall, +z outward), and the arm that holds its anchor ring"""
    w, L = PORCH_WIDE / 2, PORCH_LONG
    p.cube(-w, w, -.5, 0, 0, L, 'iron'); beam(p, (-w, -.02, L - .1), (w, -.02, L - .1), .22, 'rust')
    for s in (-1, 1): beam(p, (s * (w - .3), -.5, L - .6), (s * (w - .3), -3.2, -.1), .24, 'rust'); beam(p, (s * (w - .12), .0, .1), (s * (w - .12), .0, L - .1), .2, 'rust')
    beam(p, (0, -.25, L - .3), (0, -.25, L + .95), .2); p.chain((0, -.3, L + .9), (0, -.92, L + .9), 0., .06, 'rust')
    a = np.linspace(0, 2 * math.pi, 15); p.tube(np.stack([.6 * np.cos(a), -1.5 + .6 * np.sin(a), np.full(15, L + .9)], 1), .085, 5, 'iron', cap=False, smooth=True)
    p.shard((0, -1.9, L + .9), (0, 1, 0), .14, .8, 'crystal', 6, tip=.45)


def engine_part(p):
    """a dead engine against the shaft (back at z 0, it looks along +z): housing, flywheel, two drums, a cradle for its crystal"""
    p.cube(-1.5, 1.5, 0, 2.1, 0, 1.3, 'iron'); p.cube(-1.62, 1.62, 0, .3, 0, 1.45, 'rust'); p.cube(-1.3, 1.3, 2.1, 2.26, .2, 1.1, 'rust')
    wheel(p, (0., 1.2), 1.02, 1.3, 1.5, 14, 'rust'); wheel(p, (0., 1.2), .8, 1.5, 1.54, 14, 'iron'); wheel(p, (0., 1.2), .26, 1.5, 1.62, 8, 'rust')
    for s in (-1, 1):
        drum(p, (s * 1.02, .65), .3, 2.26, 3.1, 8, 'rust', bottom=False); drum(p, (s * 1.02, .65), .36, 3.1, 3.2, 8, 'iron', bottom=False)
        pipe(p, [(s * 1.02, 3.15, .65), (s * 1.02, 3.5, .4), (s * 1.02, 3.6, 0.)], .09, 5, 'iron')
        p.tube([(s * .5, 2.26, .65), (s * .42, 2.62, .65), (s * .2, 2.75, .65)], [.09, .08, .05], 4, 'iron', cap=True, smooth=False)
    for y in (.6, 1.2, 1.8): beam(p, (-1.52, y, 1.32), (-.98, y, 1.32), .1, 'rust'); beam(p, (.98, y, 1.32), (1.52, y, 1.32), .1, 'rust')


def hang_part(p, far=False):
    """six rods from the rim of a cage roof (radius 12, y 0) up to the shaft: the cage hangs on them"""
    for i in range(6):
        t = math.radians(30. + 60. * i); c, s = math.cos(t), math.sin(t); a, b = (12.2 * c, .1, 12.2 * s), (4.25 * c, 11., 4.25 * s)
        if far: p.tube([a, b], .32, 3, 'iron', cap=False, smooth=True); continue
        beam(p, a, b, .17); m = tuple((a[k] + b[k]) / 2 for k in range(3)); d = tuple(b[k] - a[k] for k in range(3))
        p.shard(m, d, .16, .9, 'crystal', 5); p.shard(m, tuple(-v for v in d), .16, .9, 'crystal', 5); drum(p, (a[0], a[2]), .3, .0, .3, 6, 'rust')


def gem_part(p): gem(p, (0., 0., 0.), 1., 'crystal', 5, 1)


def breaker_part(p):
    """a short pylon with a claw that holds a crystal: the socket of the lift, the breaker of the wheel, the dead coils"""
    drum(p, (0., 0.), .36, 0., .18, 6, 'rust'); drum(p, (0., 0.), .2, .18, 1.05, 6, 'iron', r1=.15, bottom=False); drum(p, (0., 0.), .3, 1.05, 1.16, 6, 'rust')
    for i in range(3):
        a = i * 2 * math.pi / 3 + .5; c, s = math.cos(a), math.sin(a); p.tube([(c * .24, 1.16, s * .24), (c * .32, 1.45, s * .32), (c * .13, 1.72, s * .13)], [.06, .05, .025], 4, 'iron', cap=True, smooth=False)
    p.shard((0, 1.14, 0), (0, 1, 0), .15, .62, 'crystal', 6, tip=.45); beam(p, (.2, .7, 0), (.5, .95, 0), .08, 'rust')


def insul_part(p):
    """an insulator as tall as a man: a crystal spindle between iron caps, hung by its head (origin at its middle)"""
    p.shard((0, -.05, 0), (0, 1, 0), .33, 1.0, 'crystal', 6, tip=.55, foot=1.); p.shard((0, .05, 0), (0, -1, 0), .33, 1.0, 'crystal', 6, tip=.55, foot=1.)
    for i in range(5): a = i * 2 * math.pi / 5; p.shard((.22 * math.cos(a), 0., .22 * math.sin(a)), (math.cos(a), .35, math.sin(a)), .09, .42, 'crystal', 5)
    for s in (-1, 1): drum(p, (0., 0.), .15, s * .98 - .07, s * .98 + .07, 6, 'iron')
    pipe(p, [(0, 1.0, 0), (0, 1.3, 0)], .04, 4, 'rust')


def lift_part(p):
    """the floor of a lift, 3.2 m square, top at 0: side rails along x, a yoke overhead"""
    h = LIFT_HALF; p.cube(-h, h, -.3, 0, -h, h, 'iron'); p.cube(-h - .08, h + .08, -.36, -.2, -h - .08, h + .08, 'rust')
    for s in (-1, 1):
        for z in (-h + .12, 0., h - .12): beam(p, (s * (h - .1), 0, z), (s * (h - .1), 1.12, z), .12)
        beam(p, (s * (h - .1), 1.12, -h + .06), (s * (h - .1), 1.12, h - .06), .14, 'rust'); beam(p, (s * (h - .1), .58, -h + .1), (s * (h - .1), .58, h - .1), .08, 'rust')
        beam(p, (s * (h - .1), 1.12, 0.), (s * (h - .1), 3., 0.), .14); p.shard((s * (h - .1), 1.15, h - .2), (0, 1, 0), .07, .42, 'crystal', 5)
    beam(p, (-h + .1, 3., 0.), (h - .1, 3., 0.), .2); wheel(p, (0., 3.2), .34, -.08, .08, 10, 'rust')


def door_part(p):
    """an iron shutter 3.6 m wide, 4.5 m high, standing on its own middle bottom"""
    for s in (-1, 1): beam(p, (s * 1.7, 0, 0), (s * 1.7, 4.5, 0), .28)
    for i in range(9): y = .06 + i * .495; p.cube(-1.58, 1.58, y, y + .43, -.09 + .05 * (i % 2), .05 + .05 * (i % 2), 'rust' if i % 3 else 'iron')
    beam(p, (-1.6, .25, -.16), (1.6, 4.25, -.16), .14); beam(p, (1.6, .25, -.16), (-1.6, 4.25, -.16), .14); wheel(p, (0., 2.25), .42, -.26, -.14, 8, 'rust')


def hoop_part(p):
    """the ring of storm crystal that turns slowly round the crown"""
    n = 40; a = np.linspace(0, 2 * math.pi, n + 1); p.tube(np.stack([HOOP_R * np.cos(a), np.zeros(n + 1), HOOP_R * np.sin(a)], 1), .5, 5, 'crystal', cap=False, smooth=False)
    for i in range(10): t = i * 2 * math.pi / 10 + .2; p.shard((HOOP_R * math.cos(t), 0, HOOP_R * math.sin(t)), (math.cos(t), .3 * (-1) ** i, math.sin(t)), .3, 2.4, 'crystal', 5)


def cable(a, n=6):
    p0, p1 = np.array(polar(14.3, a, 77.6)), np.array(polar(24., a, 1.9)); t = np.linspace(0, 1, n + 1); P = p0 + (p1 - p0) * t[:, None]; P[:, 1] -= 1.2 * 4 * t * (1 - t); return P


def works_part(p, far=False):
    """everything that is there once: porch of the lift, masts, bridges, the hoist frame, guy cables, the zip rail and its pylons"""
    p.cube(-6, 6, 19.5, 20, 7.2, 11., 'iron')
    if not far:
        beam(p, (-6, 19.98, 7.3), (6, 19.98, 7.3), .22, 'rust')
        for x in (-5.5, -2.8, 2.8, 5.5): beam(p, (x, 19.5, 7.5), (x, 16.6, 10.6), .26, 'rust')
    for s in (-1, 1):
        beam(p, (s * 2.1, 0, 7.5), (s * 2.1, 21.5, 7.5), .4)
        if not far: pipe(p, [(s * 2.1, 21.4, 7.22), (s * 2.1, .4, 7.22)], .04, 4, 'rust')
    beam(p, (-2.3, 21.5, 7.5), (2.3, 21.5, 7.5), .42); beam(p, (0, 21.5, 7.5), (0, 21.5, 5.4), .3); beam(p, (-1.1, 21.45, 6.2), (1.1, 21.45, 6.2), .2, 'rust')
    # the hoist: two masts, a guard of rungs on the far side, arms back to the cages, three bridges, the lintel of the wheel door
    for z in (20.2, 23.8): beam(p, (15.8, 38, z), (15.8, 81.5, z), .4)
    for z in (20.6, 23.4): beam(p, (17.55, 38, z), (17.55, 81.5, z), .24, 'rust')
    for y in ([] if far else np.arange(38.6, 81.5, 1.45)): beam(p, (17.55, y, 20.6), (17.55, y, 23.4), .12, 'rust')
    beam(p, (15.8, 81.5, 20.0), (15.8, 81.5, 24.0), .44); beam(p, (15.8, 81.5, 22.), (17.6, 81.5, 22.), .3)
    for y in (38.6, 49., 58.6, 69., 76.8):
        for z in (20.2, 23.8): beam(p, (12.4 if y < 50 else 13.4 if y < 70 else 14.2, y, z), (15.8, y, z), .22, 'rust')
    p.cube(12., 14.2, 39.5, 40, 20.2, 23.8, 'iron'); p.cube(13., 14.2, 59.5, 60, 20.2, 23.8, 'iron'); p.cube(13.6, 14.2, 77.5, 78, 20.2, 23.8, 'iron'); p.cube(13., 13.5, 64.5, 68.4, 20.2, 23.8, 'rust')
    # four guy cables from the top ring to their anchors
    for a in CABLE_A: P = cable(a, 3 if far else 6); p.tube(P, .22 if far else .075, 3 if far else 5, 'iron', cap=False, smooth=True)
    # the zip rail from behind the shrine to the pad, on two lattice pylons
    for s in (-1, 1): p.tube([(s * 1.05, SLED_HEAD[1] - .42, SLED_HEAD[2] - 1.8), (s * 1.05, SLED_FOOT[1] - .42, SLED_FOOT[2] + 1.6)], .3 if far else .11, 3 if far else 5, 'iron', cap=True, smooth=True)
    for (z, h) in PYLONS:
        if far: p.cube(-.7, .7, 0, h, z - .7, z + .7, 'iron'); continue
        for sx in (-1, 1):
            for sz in (-1, 1): beam(p, (sx * .6, 0, z + sz * .6), (sx * .6, h, z + sz * .6), .2)
        for y in np.arange(0., h - 3., 4.):
            y1 = min(y + 4., h)
            for s in (-1, 1): beam(p, (-.6, y, z + s * .6), (.6, y1, z + s * .6), .11, 'rust'); beam(p, (s * .6, y, z + .6), (s * .6, y1, z - .6), .11, 'rust')
        beam(p, (-1.3, h, z), (1.3, h, z), .3)
    if not far:
        for s in (-1, 1): beam(p, (s * 1.05, 76.6, 45.6), (s * 1.05, 77.5, 45.6), .2); beam(p, (s * 1.7, 0, 131.6), (s * 1.7, 1.2, 131.6), .2, 'rust')


def crown_part(p, far=False):
    """the top of the spire: four claws that meet over the ring, the spike that takes the lightning, the shrine bay and its pedestal"""
    for a in (45., 135., 225., 315.):
        pts = [polar(14.8, a, 76.6), polar(15.6, a, 80.5), polar(17., a, 85.), polar(16.6, a, 89.5), polar(12.6, a, 93.8), polar(6., a, 96.8), polar(1.2, a, 98.)]
        p.tube(pts, [.8, .78, .7, .6, .5, .4, .32] if not far else [1., .95, .9, .8, .7, .55, .45], 4, 'iron', cap=True, smooth=False, twist=.78)
        beam(p, polar(13.9, a, 77.2), polar(15.2, a, 77.2), .7 if not far else .9)
        if far: continue
        for (q, d, s) in ((polar(17., a, 85.), polar(1., a, .25), 1.5), (polar(16.6, a, 89.5), polar(1., a, .8), 1.9), (polar(12.6, a, 93.8), polar(.7, a, 1.), 1.5), (polar(6., a, 96.8), polar(.2, a, 1.), 1.1)):
            dd = (d[0] - T[0], d[1], d[2] - T[1]); p.shard(q, dd, .2 * s, 1.5 * s, 'crystal', 5)
        beam(p, polar(15.6, a, 80.5), polar(14.3, a, 81.3), .3, 'rust')
    drum(p, (T[0], T[1]), 1.6, 97.5, 98.5, 8, 'iron', r1=1.2); drum(p, (T[0], T[1]), 1.2, 98.5, 98.9, 8, 'rust', r1=.8, bottom=False)
    p.shard((T[0], 98.7, T[1]), (0, 1, 0), .7 if not far else 1., 6.8, 'crystal' if not far else 'iron', 6, tip=.6)
    if far:
        p.cube(-5, 5, 77.5, 78, 35.5, 45.5, 'iron'); p.cube(-5, 5, 78, 81.4, 45.1, 45.5, 'iron'); return
    for i in range(4): a = i * math.pi / 2 + .6; p.shard((T[0] + .7 * math.cos(a), 98.7, T[1] + .7 * math.sin(a)), (math.cos(a) * .5, 1, math.sin(a) * .5), .34, 2.8, 'crystal', 5)
    p.shard((T[0], 97.6, T[1]), (0, -1, 0), .45, 3.2, 'crystal', 6, tip=.7)
    # inlaid lanes in the floor of the top ring: the lightning runs along them
    for i in range(8): a = i * 45. + 22.5; beam(p, polar(2.2, a, 78.03), polar(11.6, a, 78.03), .16, 'rust')
    # the shrine bay behind the shrine door: plate, two walls of slats, the back with the sled gate, the pedestal under an arch
    p.cube(-5, 5, 77.5, 78.02, 35.6, 45.5, 'iron')
    for s in (-1, 1):
        for z in np.arange(36.6, 45.4, 1.1): beam(p, (s * 4.8, 78, z), (s * 4.8, 81.4, z), .22)
        for y in (78.5, 80., 81.3): beam(p, (s * 4.8, y, 36.3), (s * 4.8, y, 45.4), .2, 'rust')
        p.cube(min(s * 1.8, s * 5.), max(s * 1.8, s * 5.), 78, 81.4, 45.1, 45.5, 'rust'); beam(p, (s * 1.95, 78, 36.2), (s * 1.95, 81.5, 36.2), .3); beam(p, (s * 1.9, 78, 45.3), (s * 1.9, 81.6, 45.3), .3)
        pts = [(s * 2.2, 78, 40.5), (s * 2.3, 80.6, 40.5), (s * 1.5, 82.2, 40.5), (s * .25, 82.7, 40.5)]; p.tube(pts, [.26, .22, .18, .14], 4, 'iron', cap=True, smooth=False, twist=.78)
        p.shard((s * 2.3, 80.6, 40.5), (s * .8, .6, 0), .12, .9, 'crystal', 5); p.shard((s * 1.5, 82.2, 40.5), (s * .4, 1, 0), .14, 1.1, 'crystal', 5)
    beam(p, (-2.1, 81.5, 36.2), (2.1, 81.5, 36.2), .34); p.cube(-1.8, 1.8, 81.2, 81.6, 45.1, 45.5, 'iron')
    drum(p, (0., 40.5), .95, 78., 78.22, 8, 'rust'); drum(p, (0., 40.5), .62, 78.22, 78.95, 6, 'iron', r1=.52, bottom=False); drum(p, (0., 40.5), .74, 78.95, 79.1, 6, 'rust')
    for i in range(3): a = i * 2 * math.pi / 3 + .5; c, s = math.cos(a), math.sin(a); p.tube([(c * .6, 79.1, 40.5 + s * .6), (c * .78, 79.55, 40.5 + s * .78), (c * .4, 79.95, 40.5 + s * .4)], [.08, .06, .03], 4, 'iron', cap=True, smooth=False)


def far_part(p):
    """the whole outline in few triangles, all dark iron"""
    p.cube(-6, 6, 0, 4.5, 16, 28, 'iron', faces='xXzZY'); p.cube(-CORE, CORE, 4.5, 77.5, 18, 26, 'iron', faces='xXzZ')
    for (y0, y1, h) in COLLAR[::2]: p.cube(-h + .4, h - .4, y0, y1 + 4., 22 - h + .4, 22 + h - .4, 'iron')
    for i in range(4):
        R = RAD[i] + .4; drum(p, T, R, FLOOR[i] - .9, FLOOR[i] + .25, 12, 'iron')
        if i < 3:
            drum(p, T, R, FLOOR[i] + 7.8, FLOOR[i] + 8.5, 12, 'iron'); k0 = len(p.k.V); hang_part(p, True); s = RAD[i] / 12.
            for q in p.k.V[k0:]: q[:, 0] = q[:, 0] * s + T[0]; q[:, 1] = q[:, 1] * s + T[1]; q[:, 2] = q[:, 2] * ((11. if i < 2 else 9.) / 11.) + FLOOR[i] + 8.4
        for k in range(6):
            a = k * 60. + 15.; q = polar(R - .2, a, FLOOR[i]); beam(p, q, (q[0], FLOOR[i] + HIGH[i], q[2]), .5 if i < 3 else .4)
        if i == 3: drum(p, T, R, FLOOR[i] + HIGH[i] - .3, FLOOR[i] + HIGH[i], 12, 'iron')
    for i, a in enumerate(PORCH_A):
        c = polar(RAD[i + 1] + WALL + 2., a, FLOOR[i + 1]); drum(p, (c[0], c[2]), 2.6, c[1] - .5, c[1], 4, 'iron', rot=math.radians(a + 45.), bottom=True)
    works_part(p, True); crown_part(p, True)
    for a in CABLE_A:
        P = cable(a, 3)
        for t in (.3, .62): q = P[0] + (P[-1] - P[0]) * t; drum(p, (q[0], q[2]), .5, q[1] - 2.6, q[1] - .6, 4, 'iron', r1=.15, bottom=True)


# ---------------------------------------------------------------- baking and writing
def make(name, fn, out, seed, ao=1.6, samples=8, bake=True, one=None):
    k = kitlib.Kit(seed, 0); fn(K.Part(k)); V, Tr, rnd, smo, sl, uv, pc = k.arrays(); fr = np.concatenate(k.fr)
    e = np.cross(V[Tr[:, 1]] - V[Tr[:, 0]], V[Tr[:, 2]] - V[Tr[:, 0]]); ok = np.linalg.norm(e, axis=1) > 1e-9; Tr, smo, sl, pc, e = Tr[ok], smo[ok], sl[ok], pc[ok], e[ok]
    # every piece of a part is a closed body or a face with a known side: count the bodies that look inward
    wrong = 0; cen = V[Tr].mean(1)
    for q in np.unique(pc):
        m = pc == q
        if m.sum() < 8: continue
        mid = (V[np.unique(Tr[m])].min(0) + V[np.unique(Tr[m])].max(0)) / 2; d = ((cen[m] - mid) * e[m]).sum(1)
        if (d < 0).sum() > .7 * m.sum(): wrong += 1
    N, _ = kitlib._corner(V, Tr, smo)
    if one: sl = np.zeros_like(sl); k.slots = [one]
    if bake and not FAST: AO, wear = kitlib.bake(V, Tr, N, ao, samples, True, pc)
    else: AO = np.full((len(Tr), 3), .85); wear = np.full((len(Tr), 3), .5)
    C = np.ones((len(Tr), 3, 4)); C[..., 0] = AO; C[..., 1] = wear; C[..., 2] = rnd[Tr]; C[..., 3] = fr[Tr]; res = [(V, Tr, N, C, sl, k.slots, uv)]; kb = 0
    if out != '-':
        os.makedirs(out, exist_ok=True); path = os.path.join(out, name + '.bytes'); kitlib.write(path, res); kb = os.path.getsize(path) // 1024
    print('KIT', name, 'tris', len(Tr), 'kb', kb, 'TOO BIG' if kb > 400 else '', 'slots', k.slots, 'bodies inside out', wrong, 'lo', B(V.min(0)).round(1), 'hi', B(V.max(0)).round(1), flush=True); return res


# painted light that stands: middle, half across, half along, strength, colour (0 storm, 1 pale), kind (1 a line, 0 a round light)
GLOW = []
def line(a, b, wide=.09, strength=.8, col=0, nrm=(0, 1, 0)):
    a, b = np.array(a, float), np.array(b, float); d = (b - a) / 2; s = np.cross(d, nrm); s = s / (np.linalg.norm(s) + 1e-9) * wide; GLOW.append((tuple((a + b) / 2), tuple(s), tuple(d), strength, col, 1))
def glows():
    GLOW.clear()
    for (y0, y1, h) in COLLAR:      # the lips of the ledges, on the three faces he sees from the approach
        line((-h, y1 - .12, 22 - h - .2), (h, y1 - .12, 22 - h - .2), .09, .9, 0, (0, 0, 1))
        for s in (-1, 1): line((s * (h + .2), y1 - .12, 22 - h), (s * (h + .2), y1 - .12, 22 + h * .4), .09, .7, 0, (1, 0, 0))
    for (a, R, y) in ((255., RAD[0], 20.), (315., RAD[1], 40.)):     # the two ladders
        for da in (-3.7, 3.7): q = polar(R + WALL + .64, a + da, y + .2); line(q, (q[0], y + 8.3, q[2]), .07, .85, 0, (math.cos(math.radians(a)), 0, math.sin(math.radians(a))))
    line((-6, 20.03, 7.32), (6, 20.03, 7.32), .08, .8, 0); line((-6, 19.75, 7.17), (6, 19.75, 7.17), .1, .8, 0, (0, 0, 1))
    for i, a in enumerate(PORCH_A):
        R = RAD[i + 1] + WALL + PORCH_LONG; t = math.radians(a); c = np.array(polar(R + .06, a, FLOOR[i + 1] - .25)); s = np.array((-math.sin(t), 0, math.cos(t))) * (PORCH_WIDE / 2)
        line(c - s, c + s, .1, .9, 0, (math.cos(t), 0, math.sin(t))); line(c - s + (0, .28, 0), c + s + (0, .28, 0), .07, .7, 0)
    for s in (-1, 1): line((s * 2.1, .6, 7.26), (s * 2.1, 21.3, 7.26), .06, .55, 0, (0, 0, 1))
    for z in (20.2, 23.8): line((15.56, 40.5, z), (15.56, 81., z), .06, .5, 0, (1, 0, 0))
    for sx in (-1, 1):
        for sz in (-1, 1): line((sx * 4.07, 40.3, 22 + sz * 3.4), (sx * 4.07, 47.6, 22 + sz * 3.4), .07, .7, 0, (1, 0, 0)); line((sx * 3.4, 40.3, 22 + sz * 4.07), (sx * 3.4, 47.6, 22 + sz * 4.07), .07, .7, 0, (0, 0, 1))
    for i in range(8): a = i * 45. + 22.5; line(polar(2.4, a, 78.14), polar(11.4, a, 78.14), .07, .5, 0)
    for s in (-1, 1): line((s * 1.05, SLED_HEAD[1] - .2, SLED_HEAD[2] + 2.2), (s * 1.05, rail_y(62.) - .2, 62.), .06, .5, 0)
    for a in np.arange(0., 360., 60.): c = (.98 * math.cos(math.radians(a)), 78.26, 40.5 + .98 * math.sin(math.radians(a))); d = (.98 * math.cos(math.radians(a + 60.)), 78.26, 40.5 + .98 * math.sin(math.radians(a + 60.))); line(c, d, .05, .9, 1)


# ---------------------------------------------------------------- the table the game reads
def emit(path, tris):
    names = sorted(set(q[0] for q in PIECES)); R = route()
    o = ['// Made by tools/look/blender/place_cage.py. Do not change it by hand: change the script and run it again.', 'using UnityEngine;', '', 'namespace NeonSyndicate', '{',
         '    /// <summary>The numbers of the Stormcage Spire in its own frame: origin on the sand before the lift gate, x across, y up, z goes in, metres.</summary>', '    public static partial class PlaceCagePlan', '    {',
         '        /// <summary>Numbers kept for each solid box: middle (3), size (3), turn about the upright axis, tilt about its own x axis.</summary>', '        public const int SolidStride = 8;',
         '        /// <summary>Numbers kept for each piece: part, place (3), yaw, pitch, scale (3), family (-1 the surface of the part itself).</summary>', '        public const int PieceStride = 10;',
         '        public const float CoreHalf = %s, LiftHalf = %s, HoistX = %s, HoistZ = %s, HoopRadius = %s, HoopTilt = %s, PlinthRadius = %s;' % tuple(f(v) for v in (CORE, LIFT_HALF, HOIST[0], HOIST[1], HOOP_R, HOOP_TILT, PLINTH / math.cos(math.radians(15.)))),
         '        public static readonly float[] Floors = { %s };' % ', '.join(f(v) for v in FLOOR), '        public static readonly float[] Radii = { %s };' % ', '.join(f(v) for v in RAD),
         '        public static readonly float[] HoistStops = { %s };' % ', '.join(f(v) for v in HOIST_Y),
         '        /// <summary>Triangles of everything near as it stands (pieces, movers, doors, the hoop), and of the far shape.</summary>', '        public const int NearTriangles = %d, FarTriangles = %d;' % tris]
    for row in POINTS: o.append('        public static readonly Vector3 %s = new Vector3(%s, %s, %s);' % (row[0], f(row[1]), f(row[2]), f(row[3])))
    o += ['        /// <summary>Every solid box of the place (%d).</summary>' % len(K.SOL), '        public static readonly float[] SolidData =', '        {']
    for s in K.SOL: o.append('            ' + ', '.join(f(v) for v in s[1:]) + ',   // ' + s[0])
    o += ['        };', '        /// <summary>The parts of the kit the pieces are made of.</summary>', '        public static readonly string[] PieceNames = { %s };' % ', '.join('"%s"' % n for n in names),
          '        /// <summary>Every piece that never moves (%d).</summary>' % len(PIECES), '        public static readonly float[] PieceData =', '        {']
    rows = ['%d, ' % names.index(q[0]) + ', '.join(f(v) for v in q[1:9]) + ', %d,' % q[9] for q in PIECES]
    for i in range(0, len(rows), 3): o.append('            ' + '   '.join(rows[i:i + 3]))
    o += ['        };', '        /// <summary>The five doors (lift gate, wheel door, top dock, shrine door, sled gate): middle (3) and size (3) when shut.</summary>', '        public static readonly float[] DoorData =', '        {']
    for d in DOORS: o.append('            ' + ', '.join(f(v) for v in d) + ',')
    o += ['        };', '        /// <summary>Lights: place (3), range, strength, 1 when it throws shadows.</summary>', '        public static readonly float[] LightData =', '        {']
    for (c, r, s, sh) in LIGHTS: o.append('            ' + ', '.join(f(v) for v in tuple(c) + (r, s, sh)) + ',')
    o += ['        };', '        /// <summary>Painted light: middle (3), half across (3), half along (3), strength, colour (0 storm, 1 pale), kind (1 a line, 0 a round light).</summary>', '        public static readonly float[] GlowData =', '        {']
    for c, r, u, s, col, kind in GLOW: o.append('            ' + ', '.join(f(v) for v in tuple(c) + tuple(r) + tuple(u) + (s, col, kind)) + ',')
    o += ['        };', '        /// <summary>Where he wakes: before the gate, on the porch of the lift, in the wheel room, on the top ring.</summary>', '        public static readonly float[] LampData = { %s };' % ', '.join(f(v) for l in LAMPS for v in l),
          '        /// <summary>The two anchor rings: where he stands (3), out under the porch (3), up past its lip (3), down on it (3), the ring (3).</summary>', '        public static readonly float[] RingData =', '        {']
    for r in RINGS: o.append('            ' + ', '.join(f(v) for v in r) + ',')
    o += ['        };', '        /// <summary>The three engines of the wheel: foot on the shaft (x, z), yaw, the family it shows, the family it wants (Ember 0, Storm 1, Void 2, Glass 3).</summary>', '        public static readonly float[] EngineData =', '        {']
    for i, e in enumerate(ENGINES): o.append('            ' + ', '.join(f(v) for v in e) + ', %d, %d,' % (FAM[ENGINE_SHOWS[i]], FAM[ENGINE_WANTS[i]]))
    o += ['        };', '        /// <summary>The way of the plan: place (3) and how he gets there (0 walk, 1 climb, 2 ride, 3 the pull of a ring, 4 through a door).</summary>', '        public static readonly float[] RouteData =', '        {']
    for r in R: o.append('            ' + ', '.join(f(v) for v in r) + ',')
    o += ['        };', '        /// <summary>The objects of the place in its own frame; the ids never change.</summary>', '        public static ObjSpot[] Objects()', '        {', '            return new[]', '            {']
    for k, fam, x, y, z, yaw, i, link in OBJ: o.append('                new ObjSpot { Kind = ObjKind.%s, Family = WarFamily.%s, At = new Vector3(%s, %s, %s), Yaw = %s, Id = %d, Link = %d },' % (k, fam, f(x), f(y), f(z), f(yaw), i, link))
    o += ['            };', '        }', '    }', '}', '']
    open(path, 'w', encoding='ascii', newline='\n').write('\n'.join(o)); print('DATA', path, 'solids', len(K.SOL), 'pieces', len(PIECES), flush=True)


# ---------------------------------------------------------------- pictures
STORM, PALE = (.10, .85, 1.), (.75, .92, 1.)
FAMCOL = {0: ((.30, .05, .01), (1., .30, .04)), 3: ((.55, .68, .75), (.65, .88, 1.)), 1: ((.03, .30, .34), STORM), 2: ((.10, .03, .22), (.5, .14, 1.))}
VIEWS = {  # camera, target, field of view, time, done, the man, wheel bits, strike, open doors
    'far_day': ((-180, 2, -235), (0, 47, 22), 50, 'day', 0, None, 0, 0, ()), 'far_night': ((-180, 2, -235), (0, 47, 22), 50, 'night', 0, None, 0, 0, ()),
    'far_strike': ((-180, 2, -235), (0, 47, 22), 50, 'night', 0, None, 0, 1, ()), 'far_strike_day': ((150, 2, -260), (0, 47, 22), 50, 'day', 0, None, 0, 1, ()),
    'mid_day': ((-28, 1.7, -66), (0, 44, 22), 78, 'day', 0, (-2, 0, -4), 0, 0, ()), 'mid_night': ((-28, 1.7, -66), (0, 44, 22), 78, 'night', 0, (-2, 0, -4), 0, 1, ()),
    'way_gate': ((-4.2, 1.7, -6.5), (.8, 7.5, 7), 72, 'day', 0, (.2, 0, 1.6), 0, 0, ()), 'way_gate_night': ((-4.2, 1.7, -6.5), (.8, 7.5, 7), 72, 'night', 0, (.2, 0, 1.6), 0, 0, ()),
    'way_porch': ((5.2, 21.7, 7.7), (-3.4, 26.5, 11.5), 75, 'day', 0, (-3.4, 20, 9.2), 0, 0, (0,)), 'way_ledges': ((-9.5, 30.1, 9.), (4, 37.5, 16), 75, 'day', 0, (4.5, 37, 17.5), 0, 0, (0,)),
    'way_ring': ((2.6, 38.7, 18.3), (12.3, 39., 9.7), 75, 'day', 0, (10.2, 40, 11.8), 0, 0, (0,)), 'way_ring2': ((-2.6, 58.7, 18.3), (-12.3, 59., 9.7), 75, 'night', 0, (-10.9, 60, 11.1), 0, 0, (0,)),
    'wheel_dark': ((-9.4, 61.7, 12.6), (-.5, 61.6, 19.5), 82, 'day', 0, (-5.4, 60, 15.2), 0, 0, (0,)), 'wheel_half': ((-9.4, 61.7, 12.6), (-.5, 61.6, 19.5), 82, 'day', 0, (-5.4, 60, 15.2), 1, 0, (0,)),
    'wheel_solved': ((-9.4, 61.7, 12.6), (-.5, 61.6, 19.5), 82, 'day', 0, (-5.4, 60, 15.2), 7, 0, (0, 1)), 'wheel_night': ((-9.4, 61.7, 12.6), (-.5, 61.6, 19.5), 82, 'night', 0, (-5.4, 60, 15.2), 1, 0, (0,)),
    'breach': ((10.8, 41.7, 22.), (0, 42.6, 22), 82, 'day', 0, (2.5, 40, 25.5), 7, 0, (0, 1)), 'breach_night': ((10.8, 41.7, 22.), (0, 42.6, 22), 82, 'night', 0, (2.5, 40, 25.5), 7, 0, (0, 1)),
    'guardian': ((11.2, 79.7, 19.), (-2, 83., 24.5), 85, 'day', 0, (0, 78, 29), 7, 0, (0, 1, 2)), 'pedestal': ((-2.9, 79.7, 37.2), (.4, 79.5, 41.2), 72, 'day', 0, (2.3, 78, 41.3), 7, 0, (0, 1, 2, 3)),
    'pedestal_night': ((-2.9, 79.7, 37.2), (.4, 79.5, 41.2), 72, 'night', 0, (2.3, 78, 41.3), 7, 0, (0, 1, 2, 3)), 'zip': ((9, 1.7, 147), (0, 30, 100), 75, 'day', 1, (0, 0, 138.5), 7, 0, (0, 1, 2, 3, 4)),
    'solids': ((-75, 70, -70), (0, 40, 40), 60, 'day', 0, None, 0, 0, ()), 'plan': ((0, 300, 62), (0, 0, 62), 0, 'day', 0, None, 0, 0, ())}


MATS = {}
def emit_quad(name, c, r, u, col, power, alpha=1.):
    c, r, u = np.array(c, float), np.array(r, float), np.array(u, float); key = (tuple(col), round(power, 2), alpha)
    if key not in MATS: MATS[key] = K.material(name, (0, 0, 0), col, power, shade=False, alpha=alpha)
    K.simple(name, [c - r - u, c + r - u, c + r + u, c - r + u], [(0, 1, 2, 3)], MATS[key])


def pictures(parts, folder, tag, want):
    sc = bpy.context.scene; from mathutils import Vector
    try: sc.render.engine = 'BLENDER_EEVEE'
    except Exception: sc.render.engine = 'BLENDER_EEVEE_NEXT'
    sc.eevee.taa_render_samples = 16; sc.view_settings.view_transform = 'AgX'; sc.view_settings.look = 'AgX - Medium High Contrast'
    try: sc.eevee.use_raytracing = True
    except Exception: pass
    sc.render.resolution_x = 1440; sc.render.resolution_y = 810
    for v in want:
        cam_at, target, fov, when, done, man, bits, strike, opened = VIEWS[v]
        for o in list(sc.objects): bpy.data.objects.remove(o)
        MATS.clear()
        night = when == 'night'; k = 2.2 if night else 1.; far = v.startswith('far')
        def mats(fam):
            body, glow = FAMCOL[fam]
            return {'iron': K.material('iron', (.105, .11, .125), rough=.5, metal=.75, bump=.35, cull=True), 'rust': K.material('rust', (.20, .105, .06), rough=.8, metal=.3, bump=.5, cull=True),
                    'sand': K.material('sand', (.58, .60, .56), rough=.35, bump=.3, cull=True), 'crystal': K.material('crystal', body, glow, (1.3 if fam != 3 else .5) * k * (.8 if done else 1.), rough=.15, shade=False, cull=True)}
        own = mats(1); fams = {i: mats(i) for i in range(4)}
        def stand(name, res, at=(0, 0, 0), yaw=0., pitch=0., scale=(1, 1, 1), fam=-1):
            o = K.put(name, res, own if fam < 0 else fams[fam], at, scale); o.rotation_mode = 'ZXY'; o.rotation_euler = (math.radians(-pitch), 0, math.radians(-yaw)); return o
        if far:
            stand('far', parts['place_cage_far'])
        else:
            for q in PIECES: stand(q[0], parts[q[0]], q[1:4], q[4], q[5], q[6:9], q[9])
            lift_y = LIFT_Y[1] if v in ('way_porch',) else LIFT_Y[0]; stand('lift', parts['place_cage_lift'], (LIFT[0], lift_y, LIFT[1]))
            hy = HOIST_Y[0] if v.startswith('breach') else HOIST_Y[2] if v in ('guardian', 'pedestal', 'pedestal_night', 'zip') else HOIST_Y[1]; stand('hoist', parts['place_cage_lift'], (HOIST[0], hy, HOIST[1]), 90.)
            stand('sled', parts['place_cage_lift'], SLED_FOOT if v == 'zip' else SLED_HEAD)
            for i, d in enumerate(DOORS):
                sink = -(d[4] + .3) if (i in opened or (done and i in (0, 4))) else 0.; along_x = d[3] > d[5]
                stand('door', parts['place_cage_door'], (d[0], d[1] - d[4] / 2 + sink, d[2]), 0. if along_x else 90., 0., ((d[3] if along_x else d[5]) / 3.6, d[4] / 4.5, 1.))
        hoop = stand('hoop', parts['place_cage_hoop'], (T[0], HOOP_Y, T[1]), 35., HOOP_TILT)
        if v == 'solids' or v == 'plan':
            sm_ = K.material('solid', (.2, .5, .9), rough=.6, shade=False, alpha=.5)
            for s in K.SOL:
                o = K.cuboid('s', (-s[4] / 2, -s[5] / 2, -s[6] / 2), (s[4] / 2, s[5] / 2, s[6] / 2), sm_); o.rotation_mode = 'ZXY'; o.location = B(s[1:4]); o.rotation_euler = (math.radians(-s[8]), 0, math.radians(-s[7]))
            rm = K.material('route', (0, 0, 0), (1., .8, .1), 4., shade=False); R = route()
            for i in range(1, len(R)): a, b = np.array(R[i - 1][:3]) + (0, 1., 0), np.array(R[i][:3]) + (0, 1., 0); K.simple('r', [a - (.12, 0, 0), a + (.12, 0, .12), b + (.12, 0, .12), b - (.12, 0, 0)], [(0, 1, 2, 3)], rm)
        # the land, the sky, the sun
        gm = K.material('land', (.50, .50, .46), rough=.9, shade=False); K.simple('land', [(-1500, -1.5, -1500), (1500, -1.5, -1500), (1500, -1.5, 1500), (-1500, -1.5, 1500)], [(0, 1, 2, 3)], gm)
        w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; bg = w.node_tree.nodes['Background']
        bg.inputs['Color'].default_value = (.012, .016, .04, 1) if night else (.36, .52, .82, 1); bg.inputs['Strength'].default_value = .5 if night else 1.
        sun = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN')); sc.collection.objects.link(sun); sun.data.energy = .12 if night else 5.; sun.data.color = (.6, .7, 1.) if night else (1., .94, .84)
        sun.rotation_euler = (math.radians(52), 0, math.radians(-140 if not night else 40)); sun.data.angle = .03
        if not far:
            for (c, rng, st, sh) in LIGHTS:
                l = bpy.data.objects.new('l', bpy.data.lights.new('l', 'POINT')); sc.collection.objects.link(l); l.location = B(c); l.data.color = PALE if done else STORM; l.data.energy = st * 124. * (2.4 if not night else 1.); l.data.shadow_soft_size = .25; l.data.use_shadow = bool(sh)
            for (c, r, u, s, col, kind) in GLOW: emit_quad('glow', c, r, u, PALE if col else STORM, 5. * s * k)
            # the wheel as it stands: flywheel rim and the bus to the next engine in the light of the family that was asked
            for i, (x, z, yw) in enumerate(ENGINES):
                sn, cs = math.sin(math.radians(yw)), math.cos(math.radians(yw)); c = np.array((x + 1.66 * sn, 61.2, z + 1.66 * cs)); side = np.array((cs, 0, -sn)); lit = bits >> i & 1
                col = FAMCOL[FAM[ENGINE_WANTS[i]]][1]
                for j in range(12):
                    a0, a1 = j * math.pi / 6, (j + 1) * math.pi / 6; p0 = c + side * 1.08 * math.cos(a0) + np.array((0, 1.08 * math.sin(a0), 0)); p1 = c + side * 1.08 * math.cos(a1) + np.array((0, 1.08 * math.sin(a1), 0))
                    if lit: emit_quad('rim', (p0 + p1) / 2, (p1 - p0) / 2, (c - (p0 + p1) / 2) * .06, col, 9. * k)
                if lit: emit_quad('bus', c + (0, -1.16, 0) + np.array((sn, 0, cs)) * 2.6, side * .08, np.array((sn, 0, cs)) * 2.6, col, 8. * k)
        if strike:
            g = np.random.default_rng(3); top = np.array((T[0], 105.4, T[1])); P = [top]
            for i in range(9): P.append(P[-1] + (g.uniform(-9, 9), 22., g.uniform(-9, 9)))
            for i in range(len(P) - 1):
                for sd in ((1.1, 0, 0), (0, 0, 1.1)): emit_quad('bolt', (P[i] + P[i + 1]) / 2, np.array(sd) * (1.6 if far else .5), (P[i + 1] - P[i]) / 2, (.8, .95, 1.), 40.)
            for (y, R) in ((66., 15.5),):   # the ring of light on its way down
                n = 24; V = [(T[0] + R * math.cos(i * 2 * math.pi / n), y + h, T[1] + R * math.sin(i * 2 * math.pi / n)) for h in (-1.1, 1.1) for i in range(n)]
                K.simple('band', V, [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)], K.material('band', (0, 0, 0), STORM, 14., shade=False, alpha=.8))
        if man is not None: K.person(man)
        cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.sensor_fit = 'VERTICAL'; cam.data.clip_start = .15; cam.data.clip_end = 3000
        if v == 'plan': cam.data.type = 'ORTHO'; cam.data.ortho_scale = 178.; cam.location = B(cam_at); cam.rotation_euler = (0, 0, math.radians(-90))
        else: cam.data.angle_y = math.radians(fov); cam.location = B(cam_at); cam.rotation_euler = (Vector(B(target)) - Vector(B(cam_at))).to_track_quat('-Z', 'Y').to_euler()
        sc.render.filepath = os.path.join(folder, 'cage_%s_%s.png' % (tag, v)); bpy.ops.render.render(write_still=True); print('PICTURE', sc.render.filepath, flush=True)


if __name__ == '__main__':
    a = sys.argv[sys.argv.index('--') + 1:]; out, pv, data = a[0], a[1], a[2]; FAST = '+fast' in a
    solids(); layout(); glows(); parts = {}
    for name, fn, seed, ao in (('foot', foot_part, 41, 2.4), ('works', works_part, 42, 1.6), ('crown', crown_part, 43, 1.8), ('shaft', shaft_part, 44, 1.6), ('collar', collar_part, 45, 1.6), ('coil', coil_part, 46, 1.),
                               ('deck', deck_part, 47, 1.6), ('panel', panel_part, 48, 1.), ('ladder', ladder_part, 49, .8), ('porch', porch_part, 50, 1.4), ('engine', engine_part, 51, 1.2), ('gem', gem_part, 52, .8), ('hang', hang_part, 59, .8),
                               ('breaker', breaker_part, 53, .8), ('insul', insul_part, 54, .8), ('lift', lift_part, 55, 1.2), ('door', door_part, 56, 1.), ('hoop', hoop_part, 57, 1.)):
        parts['place_cage_' + name] = make('place_cage_' + name, fn, out, seed, ao=ao)
    parts['place_cage_far'] = make('place_cage_far', far_part, out, 58, bake=False, one='iron')
    tri = lambda n: len(parts[n][0][1])
    near = sum(tri(q[0]) for q in PIECES) + 3 * tri('place_cage_lift') + 5 * tri('place_cage_door') + tri('place_cage_hoop'); far = tri('place_cage_far')
    print('TOTAL near', near, 'far', far, 'solids', len(K.SOL), 'pieces', len(PIECES), flush=True)
    if data != '-': emit(data, (near, far))
    if pv != '-':
        os.makedirs(pv, exist_ok=True); tag = next((x[5:] for x in a if x.startswith('+tag=')), 'r1'); want = next((x[6:].split(',') for x in a if x.startswith('+view=')), list(VIEWS))
        pictures(parts, pv, tag, want)
    print('DONE', flush=True)
