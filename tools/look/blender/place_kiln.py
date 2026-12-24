"""The Cinderthroat Kiln, first of the six hidden places: a split red chimney rock 70 m high with fire alive inside it, a
row of rooms in the rock ridge behind it and a slag stair out. Run inside Blender:
  blender -b --factory-startup -t 4 -P place_kiln.py -- <Resources/Look/Kit or -> <picture folder or -> <PlaceKiln.Data.cs or -> [+fast] [+view=a,b] [+tag=r1]
Everything is written in the frame of the design: origin = gate sill on the plinth, x across, y up, z goes in, metres.
This script is the one source of the numbers: it makes the meshes (place_kiln_*.bytes), the pictures, and the table of
solid boxes, doors, lights and objects the game reads (Gameplay/Places/PlaceKiln.Data.cs). Change it here, run it again."""
import bpy, sys, os, math, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import kitlib
from kitlib import fbm, ridge, _hash

# ---------------------------------------------------------------- the plan (metres)
HW = 1.7                                    # half the width of every door and passage
LEDGE = (9., 18., 30., 42.)                 # the four climb ledges of the left buttress
RLEDGE = (9., 18., 30., 41.)                # the right buttress ends one metre lower: the wall run lands there
TIERZ = (-7.2, -5.4, -3.6, -1.8)            # the face of each tier; every ledge is 1.8 m deep
BELLOWS_TILT = 20.                          # the nose of the bellows dips towards the hearth
CLEFT = 3.5                                 # half the width of the crack that runs down the front
COREX, COREZ, TOP = 13., 14., 46.           # the chimney itself; its mouth lies at 46 m
SHAFT = (-6., 6., 2., 13.)                  # x0 x1 z0 z1
THROAT = (-4., 4., 2., 12.); THROAT_H = 5.; THROAT_RC = 1.6
MOUTH = (-2., 2., 5., 11.)
GRATES = ((38., -3., 3., 4., 12.), (31., -6., -1., 2., 13.), (24., -2.5, 6., 2., 13.), (17., -6., -1.5, 2., 13.), (10., -3., 6., 2., 13.))
HALL = (-9., 9., 14., 44.); HALL_H = 9.; GATEZ = (21., 29., 37.)
BRC, BRR, BRH = (0., 60.), 13., 12.
GDC, GDR, GDH, GDBACK = (0., 92.), 15., 16., 107.
SHR = (-5., 5., 108., 116.); SHY, SHH = 3., 7.
SIDE = (111., 114.4)                        # the side door of the shrine, along z
STAIR = (101.5, 107.)                       # the stair up to the shrine door
OUTLINE = ((-24, -17), (24, -17), (24, 16), (22, 16), (22, 108), (26, 108), (26, 121), (-10, 121), (-10, 112), (-22, 112), (-22, 16), (-24, 16))
CONE_C, CONE_OUT, CONE_IN, CONE_A, CONE_LEAN, CONE_TAPER = (0., 8.), (12.4, 6.6), (6.6, 4.4), (-11., 191.), .2, .024   # the broken cone round the mouth
SKY = (3.6, 25.8)                          # the hole in the vault of the wheel hall: daylight falls on the wheel lock
FAST = False
FARMODE = False
GLOW = []                                   # light painted on stone and shafts of daylight: points, faces, strength per point, 0 fire or 1 daylight


def sm(a, b, x):
    t = np.clip((np.asarray(x, float) - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def B(V):
    V = np.asarray(V, float); return V[..., [0, 2, 1]]


# ---------------------------------------------------------------- solid boxes (what one stands on and bumps into)
SOL = []
def box(name, x0, x1, y0, y1, z0, z1): SOL.append((name, (x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2, x1 - x0, y1 - y0, z1 - z0, 0., 0.))
def rbox(name, cx, cy, cz, sx, sy, sz, yaw): SOL.append((name, cx, cy, cz, sx, sy, sz, yaw, 0.))
def ramp(name, half, a, b, thick, along='z', mid=0.):
    """a sloping slab whose top runs from a = (along, y) to b; half its width across, mid the middle across"""
    L = math.hypot(b[0] - a[0], b[1] - a[1]); sl = math.atan2(b[1] - a[1], abs(b[0] - a[0])); m = ((a[0] + b[0]) / 2, (a[1] + b[1]) / 2)
    cy = m[1] - math.cos(sl) * thick / 2; off = math.sin(sl) * thick / 2 * (1 if b[0] > a[0] else -1)
    if along == 'z': SOL.append((name, mid, cy, m[0] + off, half * 2, thick, L, 0. if b[0] > a[0] else 180., -math.degrees(sl)))
    else: SOL.append((name, m[0] + off, cy, mid, half * 2, thick, L, 90. if b[0] > a[0] else -90., -math.degrees(sl)))
def ring(name, c, r, thick, y0, y1, n=24, skip=()):
    for k in range(n):
        if k in skip: continue
        a = k * 2 * math.pi / n; mr = r + thick / 2
        rbox(name, c[0] + mr * math.cos(a), (y0 + y1) / 2, c[1] + mr * math.sin(a), 2 * (r + thick) * math.tan(math.pi / n) + .06, y1 - y0, thick, 90. - math.degrees(a))
def slab12(name, c, ap, y0, y1):
    for k in range(6): rbox(name, c[0], (y0 + y1) / 2, c[1], 2 * ap * math.tan(math.radians(15)) + .02, y1 - y0, 2 * ap, 90. - 30. * k)
def steps(name, x0, x1, za, zb, y0, rise, n, along='z', keep=None):
    """a stair of n nested boxes from za (low) to zb (high); every step is rise high"""
    for i in range(n):
        s = za + (zb - za) * i / n
        if along == 'z': box(name, x0, x1, y0, y0 + rise * (i + 1), min(s, zb), max(s, zb))
        else: box(name, min(s, zb), max(s, zb), y0, y0 + rise * (i + 1), x0, x1)


def solids():
    # the plinth: three great slabs, and a ramp down to the land in front of the gate and at the end of the short cut
    box('plinth', -24, 24, -10, 0, -17, 16); box('plinth', -22, 22, -10, 0, 16, 112); box('plinth', -10, 26, -10, 0, 108, 121)
    ramp('ramp', 6., (-17., 0.), (-37., -9.5), 4.); ramp('ramp', 3.4, (26., 0.), (44., -9.5), 4., along='x', mid=112.7)
    # the chimney: walls round the shaft, the narrower throat under it, the neck round the mouth
    for s in (-1, 1):
        x0, x1 = (-COREX, -HW) if s < 0 else (HW, COREX)
        box('core front', x0, x1, 0, TOP, 0, 2); box('core back', x0, x1, 0, TOP, 13, COREZ)
        a, b = (-COREX, -6.) if s < 0 else (6., COREX); box('core side', a, b, 0, TOP, 2, 13)
        a, b = (-6., -4.) if s < 0 else (4., 6.); box('shelf', a, b, 0, THROAT_H, 2, 13)
        a, b = (-4., -HW) if s < 0 else (HW, 4.); box('shelf', a, b, 0, THROAT_H, 12, 13)
        a, b = (-6., -2.) if s < 0 else (2., 6.); box('neck', a, b, 43, TOP, 2, 13)
    box('core front', -HW, HW, 4.5, TOP, 0, 2); box('core back', -HW, HW, 4.5, TOP, 13, COREZ); box('shelf', -HW, HW, 4.5, THROAT_H, 12, 13)
    box('neck', -2, 2, 43, TOP, 2, 5); box('neck', -2, 2, 43, TOP, 11, 13)
    for sx in (-1, 1):
        for sz in (-1, 1):   # the throat is round in its corners
            d = (THROAT_RC + .6) / math.sqrt(2.); rbox('throat corner', sx * (4. - THROAT_RC + d), THROAT_H / 2, 7. + sz * (5. - THROAT_RC + d), 2.8, THROAT_H, 1.2, math.degrees(math.atan2(sx, sz)))
    for y, x0, x1, z0, z1 in GRATES: box('grate', x0, x1, y - .3, y, z0, z1)
    # the buttresses with their ledges, the stones jammed in the crack, the horns, two low walls where a fall would be long
    for k in range(4):
        box('tier', -16 + .5 * k, -CLEFT, 0, LEDGE[k], TIERZ[k], 0); box('tier', CLEFT, 16 - .5 * k, 0, RLEDGE[k], TIERZ[k], 0)
    box('chock', -CLEFT, CLEFT, 27.5, 30, -3.7, -.3); box('chock', -CLEFT, CLEFT, 16, 18, -5.5, -2.6)
    # the broken cone round the mouth, in three tiers that lean with it, and a low wall on each shoulder where the fall is long
    for y0, y1 in ((46., 53.), (53., 60.), (60., 67.), (67., 74.)):
        ym = (y0 + y1) / 2; cx = CONE_LEAN * (ym - TOP); k = 1 - CONE_TAPER * (ym - TOP); ox, oz, ix, iz = CONE_OUT[0] * k, CONE_OUT[1] * k, CONE_IN[0] * k, CONE_IN[1] * k
        if y0 < 60.: box('cone', cx + ix, cx + ox, y0, y1, 5.8, 8 + oz)
        box('cone', cx - ox, cx - ix, y0, y1, 5.8, 8 + oz)
        if y0 < 67.: box('cone', cx - ix, cx + ix, y0, y1 if y0 < 53. else y1 - 2., 8 + iz, 8 + oz)
        for sg in (-1, 1):
            if y0 < 60. or sg < 0: rbox('cone', cx + sg * (ix - .75), ym, 8 + iz - .55, 3.2 * k, y1 - y0, 1.5, sg * 45.)
    box('parapet', 12.4, 13, 46, 47.1, 0, 5.8); box('parapet', -13, -12.4, 46, 47.1, 0, 5.8)
    # the wheel hall with its three gate walls
    box('hall side', -13, -9, 0, 13, 14, 47); box('hall side', 9, 13, 0, 13, 14, 47); box('hall roof', -9, 9, HALL_H, 13, 14, 47)
    for zg in GATEZ:
        box('gate wall', -9, -HW, 0, HALL_H, zg - .6, zg + .6); box('gate wall', HW, 9, 0, HALL_H, zg - .6, zg + .6); box('gate wall', -HW, HW, 5, HALL_H, zg - .6, zg + .6)
    box('hall back', -9, -HW, 0, HALL_H, 44, 47); box('hall back', HW, 9, 0, HALL_H, 44, 47); box('hall back', -HW, HW, 5, 16, 44, 47)
    # the breach room
    # the wall slabs beside the two ways are left out (turned, they would reach into the door): straight pieces stand there
    ring('breach wall', BRC, BRR, 4., 0, 12, skip=(5, 6, 7, 17, 18, 19)); ring('breach haunch', BRC, 9.5, 4., 9, 12, n=12)
    for sg in (-1, 1):
        for xa, xb, dz in ((HW, 3.2, 12.8), (3.2, 4.8, 12.5)):
            box('breach jamb', min(sg * xa, sg * xb), max(sg * xa, sg * xb), 0, 12, 46, BRC[1] - dz); box('breach jamb', min(sg * xa, sg * xb), max(sg * xa, sg * xb), 0, 12, BRC[1] + dz, 74)
    slab12('breach roof', BRC, 14.3, 12, 14.5); slab12('breach roof', BRC, 11., 14.5, 17)
    box('way', -6, -HW, 0, 16, 72.9, 77.1); box('way', HW, 6, 0, 16, 72.9, 77.1); box('way', -HW, HW, 5, 16, 72.9, 77.1)
    # the guardian's hall, flat at the back where the stair climbs to the shrine door
    ring('guard wall', GDC, GDR, 4.5, 0, 16, skip=(5, 6, 7, 17, 18, 19)); ring('guard haunch', GDC, 11., 4.5, 11.5, 16, n=12)
    for sg in (-1, 1):
        for xa, xb, dz in ((HW, 3.4, 14.75), (3.4, 5.4, 14.3)): box('guard jamb', min(sg * xa, sg * xb), max(sg * xa, sg * xb), 0, 16, 76, GDC[1] - dz)
    slab12('guard roof', GDC, 16.2, 16, 19); slab12('guard roof', GDC, 12., 19, 22)
    box('guard back', -7.6, -HW, 0, 21, GDBACK, 108); box('guard back', HW, 7.6, 0, 21, GDBACK, 108); box('guard back', -HW, HW, 7.5, 21, GDBACK, 108); box('guard back', -HW, HW, 0, SHY, GDBACK, 108)
    steps('stair', -3., 3., STAIR[0], STAIR[1], 0., .3, 10)
    # the shrine, its side door, the landing and the slag stair out
    box('shrine foot', -7, 10.5, 0, SHY, 108, 118.5); box('shrine wall', -7, -5, SHY, 13, 108, 118.5); box('shrine wall', -5, 5, SHY, 13, 116, 118.5)
    box('shrine wall', 5, 7, SHY, 13, 108, SIDE[0]); box('shrine wall', 5, 7, SHY, 13, SIDE[1], 118.5); box('shrine wall', 5, 7, 7, 13, SIDE[0], SIDE[1]); box('shrine roof', -5, 5, SHY + SHH, 13, 108, 116)
    box('pedestal', -.6, .6, SHY, SHY + 1.1, 112.9, 114.1)
    ring('crown', (0., 113.5), 1.8, .5, SHY, SHY + 1.6, n=11, skip=(7, 8, 9))   # the crown of crystal round the pedestal is solid, open to the door
    steps('slag stair', SIDE[0], SIDE[1], 16.5, 10.5, 0., .3, 10, along='x')
    for b in BOULDERS: rbox('boulder', b[0], b[1] + b[3] * .28, b[2], b[3] * 1.25, b[3] * .56, b[3] * 1.25, b[4])


# big stones round the foot (x, y, z, size, yaw): they are solid; smaller rubble is only for the eye
BOULDERS = ((-19.5, 0, -11.5, 2.2, 20), (18.5, 0, -12.5, 1.8, 50), (-20.5, 0, 6., 2.4, 10), (19.5, 0, 9., 2.0, 70), (9.5, 0, -11.8, 1.5, 35), (-12., 0, -13.5, 1.4, 80),
            (-18.5, 0, 30., 2.1, 15), (18.5, 0, 34., 1.7, 60), (-19., 0, 108., 2.2, 30), (20., 0, 103., 1.6, 5), (3., 0, 119.8, 1.4, 45))

# the five doors: middle x y z, size x y z (each sinks into the floor by its height and a little more)
DOORS = ((0., 2.25, .85, 2 * HW, 4.5, .9), (0., 2.5, 45.5, 2 * HW, 5., .9), (0., 2.5, 75., 2 * HW, 5., .9), (0., SHY + 2.25, 107.5, 2 * HW, 4.5, .9), (6., SHY + 2., 112.7, .9, 4., 3.4))
# lights: x y z, range, strength, shadows (six in all, one with shadows)
LIGHTS = ((0., 7., -2.6, 22., 10., 0), (0., 2.6, 7., 16., 16., 0), (0., 7.6, 25., 30., 40., 0), (0., 5.6, 60., 28., 70., 0), (0., 3.4, 92., 36., 120., 1), (0., SHY + 3.4, 113.5, 13., 14., 0))
# where the fire paints its light into the stone: x y z, reach, strength
FIRES = ((0., .4, 7., 5., 1.), (-6., 20., 2.5, 5., .5), (6., 30., 12.5, 5., .5), (5.5, 12., 2.5, 4., .45), (-5.5, 36., 12.5, 4., .45),
         (-8., .3, 17., 4., .7), (-8., 1.5, 25., 5.5, .9), (-8., .3, 33., 4., .7), (-8., .3, 41., 4., .7),
         (0., .3, 60., 6.5, 1.), (0., 8.5, 60., 5., .8), (0., -1., 92., 5., 1.2), (0., 14., 92., 8., .55), (0., 8.5, 101., 5., .5), (0., SHY + 1.6, 113.2, 4.5, 1.))
LAMPS = ((0., 0., -4.5), (0., 0., 41.5), (0., 0., 75.))
# objects: kind, family, x y z, yaw, id, link
OBJ = (('ColdBrazier', 'Ember', 3.2, 0., -9.4, 180., 1001, -1), ('Stele', 'Ember', -4.6, 0., -10.2, 180., 1002, -1),
       ('GlassDoor', 'Ember', 0., 0., GATEZ[0], 0., 1003, -1), ('GlassDoor', 'Ember', 0., 0., GATEZ[1], 0., 1004, -1), ('GlassDoor', 'Ember', 0., 0., GATEZ[2], 0., 1005, -1),
       ('WheelLock', 'Void', 3.6, 0., 26.9, 180., 1006, 1004),
       ('ColdBrazier', 'Ember', 8.1, 0., 100.1, 225., 1007, -1), ('ColdBrazier', 'Ember', -8.1, 0., 100.1, 135., 1008, -1), ('ColdBrazier', 'Ember', -8.1, 0., 83.9, 45., 1009, -1), ('ColdBrazier', 'Ember', 8.1, 0., 83.9, 315., 1010, -1),
       ('Node', 'Ember', 7.2, 0., 16.6, -40., 1011, -1), ('EchoChest', 'Ember', -5., 5., 9.6, 90., 1012, -1), ('WheelLock', 'Glass', -5., 5., 5.4, 90., 1013, 1012),
       ('Breakable', 'Ember', 3., 0., 10.6, 0., 1014, -1), ('Breakable', 'Ember', 6.8, 0., 23.6, 0., 1015, -1), ('Breakable', 'Ember', 7.2, 0., 34.6, 0., 1016, -1),
       ('Breakable', 'Ember', 9.4, 0., 52.6, 0., 1017, -1), ('Breakable', 'Ember', 3.9, SHY, 115., 0., 1018, -1), ('Breakable', 'Ember', -9.6, 0., 66.2, 0., 1019, -1))
POINTS = (('BreachCentre', 0., 0., 60.), ('GuardianCentre', 0., 0., 92.), ('GuardianSpawn', 0., 0., 99.5), ('ShrineSpot', 0., SHY + 1.15, 113.5), ('ShortCutEnd', 18., 0., 112.7),
          ('BellowsAt', 0., 10.2, 106.7), ('HearthAt', 0., .15, 92.), ('SparksAt', 0., 47., 8.), ('GateOutside', 0., 0., -5.), ('FireAt', 0., -.7, 92.), ('SheafAt', 0., SHY + 6.85, 113.5), ('SmokeAt', 1.5, 54., 8.))
# the way of the plan: x y z and how he gets THERE (0 walk, 1 climb, 2 wall run, 3 drop, 4 through a door)
ROUTE = ((0, 0, -16, 0), (-8, 0, -7.75, 0), (-8, 9, -6.3, 1), (-11, 9, -5.95, 0), (-11, 18, -4.5, 1), (-6, 18, -4.15, 0), (-6, 30, -2.7, 1), (-10, 30, -2.35, 0), (-10, 42, -.9, 1),
         (-4.2, 42, -.6, 0), (4.1, 41, -.6, 2), (8, 41, -.55, 0), (8, 46, .9, 1), (8, 46, 2.6, 0), (0, 46, 3.4, 0), (0, 46, 4.4, 0), (0, 38, 8, 3), (-2.8, 38, 8, 0), (-3.6, 31, 8, 3),
         (-1.2, 31, 8, 0), (-.4, 24, 8, 3), (-2.3, 24, 8, 0), (-3.1, 17, 8, 3), (-1.7, 17, 8, 0), (-.9, 10, 8, 3), (-2.8, 10, 8, 0), (-3.6, 0, 8, 3),
         (0, 0, 9, 0), (0, 0, 15.5, 4), (0, 0, 19, 0), (0, 0, 23, 4), (0, 0, 31, 4), (0, 0, 39.5, 4), (0, 0, 49, 4), (0, 0, 60, 0), (0, 0, 71, 0), (0, 0, 79, 4), (0, 0, 92, 0), (0, 0, 100.5, 0),
         (0, 3, 107.2, 0), (0, 3, 109.5, 4), (0, 3, 112.2, 0), (0, 3, 110.6, 0), (3.6, 3, 110.6, 0), (3.6, 3, 112.7, 0), (8.6, 3, 112.7, 4), (17.2, 0, 112.7, 0), (19, 0, 112.7, 0))


# ---------------------------------------------------------------- mesh tools (all in the frame of the design)
class Part:
    """one mesh being made; takes points as x, y up, z in"""
    def __init__(s, k): s.k = k; s.g = k.rng
    def add(s, V, F, slot, smooth=True, up=None, out=None, flip=False, rnd=None, free=None, inv=False, uv=None):
        V = np.asarray(V, float); T = []
        for f in F:
            f = tuple(int(i) for i in f); T += [(f[0], f[1], f[2]), (f[0], f[2], f[3])] if len(f) == 4 else [f]
        if not T: return
        T = np.array(T, int); Vb = B(V)
        if flip: T = T[:, ::-1]
        if up is not None or out is not None:
            n = np.cross(Vb[T[:, 1]] - Vb[T[:, 0]], Vb[T[:, 2]] - Vb[T[:, 0]])
            want = np.tile([0, 0, 1. if up else -1.], (len(T), 1)) if up is not None else Vb[T].mean(1) - B(np.asarray(out, float))
            bad = (n * want).sum(1) < 0; T[bad] = T[bad][:, ::-1]
        if inv: T = T[:, ::-1]
        s.k.add(Vb, T, rnd, smooth, slot, free=free, uv=uv)
    def cube(s, x0, x1, y0, y1, z0, z1, slot, faces='xXyYzZ'):
        V = np.array([(x, y, z) for x in (x0, x1) for y in (y0, y1) for z in (z0, z1)], float)
        q = {'x': (0, 1, 3, 2), 'X': (4, 6, 7, 5), 'y': (0, 4, 5, 1), 'Y': (2, 3, 7, 6), 'z': (0, 2, 6, 4), 'Z': (1, 5, 7, 3)}
        s.add(V, [q[f] for f in faces], slot, False, out=((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2))
    def block(s, x0, x1, y0, y1, z0, z1, slot='rock', cell=2.2, r=.07, faces='xXyYzZ', chip=.9, amt=.03):
        """a chipped stone; faces: x X across, y Y front and back, z Z bottom and top"""
        s.k.block((x0, z0, y0), (x1, z1, y1), cell=cell, r=r, faces=faces, chip=chip, amt=amt, slot=slot)
    def tube(s, path, rad, seg=6, slot='iron', cap=False, smooth=True, amt=0, twist=0.): s.k.tube(B(np.asarray(path, float)), rad, seg, slot=slot, cap=cap, smooth=smooth, amt=amt, twist=twist)
    def lathe(s, x, z, prof, seg=12, slot='rock', amt=.01, sq=0., smooth=True, rot=0.): s.k.lathe(x, z, prof, seg, slot=slot, amt=amt, sq=sq, smooth=smooth, rot=rot)
    def chain(s, a, b, sag=.0, r=.075, slot='iron'):
        a, b = np.array(a, float), np.array(b, float); L = np.linalg.norm(b - a); n = max(3, int(L / .95)); t = np.linspace(0, 1, n + 1)
        P = a + (b - a) * t[:, None]; P[:, 1] -= sag * 4 * t * (1 - t) * L; s.tube(P, np.where(np.arange(n + 1) % 2 == 0, r, r * .5), 4, slot, smooth=False, twist=.7)
    def rock(s, x, y, z, size, slot='rock', squash=.8, wide=1.):
        V, F = rock(s.g, size); a = s.g.uniform(0, 6.3); c, q = math.cos(a), math.sin(a); V = np.stack([(V[:, 0] * c - V[:, 1] * q) * wide, V[:, 0] * q + V[:, 1] * c, V[:, 2] * squash], 1)
        s.k.add(V + [x, z, y], F, s.g.random(), True, slot)
    def blob(s, c, half, slot='rock', top=None, seed=0.):
        na, nh = 12, 7; th = np.linspace(-math.pi / 2 + .25, math.pi / 2 - .25, nh); a = np.arange(na) * 2 * math.pi / na; A, H = np.meshgrid(a, th)
        D = np.stack([np.cos(A) * np.cos(H), np.sin(H), np.sin(A) * np.cos(H)], 2).reshape(-1, 3); r = 1 + .42 * fbm(D * 2.1 + seed, 1., 3)
        V = D * r[:, None] * np.array(half) + np.array(c)
        if top is not None: V[:, 1] = np.minimum(V[:, 1], top)
        F = [(i * na + (j + 1) % na, i * na + j, (i + 1) * na + j, (i + 1) * na + (j + 1) % na) for i in range(nh - 1) for j in range(na)]
        n = len(V); V = np.concatenate([V, [V[:na].mean(0), V[-na:].mean(0)]]); F += [((j + 1) % na, n, j) for j in range(na)] + [((nh - 1) * na + j, n + 1, (nh - 1) * na + (j + 1) % na) for j in range(na)]
        s.add(V, F, slot, False, out=c)
    def shard(s, p, d, r, h, slot='crystal', sides=5, tip=.45, foot=.8, lean=0.):
        k = s.k; u, w, d = axes(B(d)); rnd = k.rng.random(); a = np.arange(sides) * 2 * math.pi / sides + rnd * 6; p = B(p)
        rr = r * (1 + .18 * np.sin(a * 2.3 + rnd * 9)); C = (np.cos(a) * rr)[:, None] * u + (np.sin(a) * rr)[:, None] * w
        A = p + C * foot; Bq = p + C + d * h * (1 - tip); T = p + d * h + (u * math.cos(rnd * 20) + w * math.sin(rnd * 20)) * r * lean; V = []; F = []; W = []
        for i in range(sides):
            j = (i + 1) % sides; n = len(V); V += [A[i], A[j], Bq[j], Bq[i], Bq[i], Bq[j], T]; F += [(n, n + 1, n + 2), (n, n + 2, n + 3), (n + 4, n + 5, n + 6)]; m = .75 + .25 * (1 - tip); W += [.75, .75, m, m, m, m, 1.]
        V = np.array(V); F = np.array(F); c = (p + d * h * .4); nn = np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]]); bad = (nn * (V[F].mean(1) - c)).sum(1) < 0; F[bad] = F[bad][:, ::-1]
        k.add(V, F, rnd, False, slot, free=np.array(W))
    def strip(s, pts, nrm, width, slot='vein', lift=.05):
        """a ribbon through points, facing nrm (one normal or one for each point)"""
        P = np.array(pts, float); n = np.broadcast_to(np.array(nrm, float), P.shape).copy(); n /= np.linalg.norm(n, axis=1, keepdims=True) + 1e-9
        T = np.gradient(P, axis=0); S = np.cross(T, n); S /= np.linalg.norm(S, axis=1, keepdims=True) + 1e-9; m = len(P)
        w = width * .5 * np.minimum(1, .35 + 2.2 * np.minimum(np.arange(m), m - 1 - np.arange(m)) / max(1, m - 1)); Q = P + n * lift
        V = np.concatenate([Q - S * w[:, None], Q + S * w[:, None]]); s.add(V, [(i, i + 1, m + i + 1, m + i) for i in range(m - 1)], slot, False, out=Q.mean(0) - n.mean(0) * 9)


def axes(d):
    d = np.array(d, float); d /= np.linalg.norm(d); u = np.cross(d, [0, 1, 0] if abs(d[1]) < .9 else [1, 0, 0]); u /= np.linalg.norm(u); return u, np.cross(d, u), d
def rock(g, s):
    na, nh = 9, 5; off = g.random(3) * 50; th = np.linspace(-.3, math.pi / 2 - .08, nh); a = np.arange(na) * 2 * math.pi / na; A, H = np.meshgrid(a, th)
    D = np.stack([np.cos(A) * np.cos(H), np.sin(A) * np.cos(H), np.sin(H)], 2); r = 1 + .32 * fbm(D.reshape(-1, 3) + off, 1.4, 3).reshape(A.shape)
    V = (D * r[..., None] * s).reshape(-1, 3); F = [(i * na + j, i * na + (j + 1) % na, (i + 1) * na + (j + 1) % na, (i + 1) * na + j) for i in range(nh - 1) for j in range(na)]
    V = np.concatenate([V, [V[-na:].mean(0) + [0, 0, s * .04]]]); F = [t for q in F for t in ((q[0], q[1], q[2]), (q[0], q[2], q[3]))] + [((nh - 1) * na + j, (nh - 1) * na + (j + 1) % na, nh * na) for j in range(na)]; return V, F


def rect_loop(x0, x1, z0, z1, step=1., rc=0., extra=()):
    """points round a rectangle: front (z0), right (x1), back (z1), left (x0), with the way out of it at each"""
    P = []; N = []; S = []
    sides = (('f', x0 + rc, x1 - rc, lambda t: (t, z0), (0, -1)), ('r', z0 + rc, z1 - rc, lambda t: (x1, t), (1, 0)), ('b', x1 - rc, x0 + rc, lambda t: (t, z1), (0, 1)), ('l', z1 - rc, z0 + rc, lambda t: (x0, t), (-1, 0)))
    corners = ((x1 - rc, z0 + rc, -90), (x1 - rc, z1 - rc, 0), (x0 + rc, z1 - rc, 90), (x0 + rc, z0 + rc, 180))
    for i, (sd, a, b, fn, nr) in enumerate(sides):
        ts = list(np.linspace(a, b, max(1, int(round(abs(b - a) / step))) + 1)) + [c for (ss, c) in extra if ss == sd and min(a, b) < c < max(a, b)]
        ts = sorted(set(round(float(t), 4) for t in ts), reverse=a > b)
        if rc <= 0: ts = ts[:-1]
        for t in ts: P.append(fn(t)); N.append(nr); S.append(sd)
        if rc > 0:
            for q in (1, 2):
                an = math.radians(corners[i][2] + 30 * q); P.append((corners[i][0] + rc * math.cos(an), corners[i][1] + rc * math.sin(an))); N.append((math.cos(an), math.sin(an))); S.append(sd)
    return np.array(P, float), np.array(N, float), S
def fit(L, a, b):
    """the same loop moved from rectangle a to rectangle b (x0 x1 z0 z1): the top of a tapering mass"""
    P = L[0].copy(); P[:, 0] = b[0] + (P[:, 0] - a[0]) / (a[1] - a[0]) * (b[1] - b[0]); P[:, 1] = b[2] + (P[:, 1] - a[2]) / (a[3] - a[2]) * (b[3] - b[2]); return P, L[1], L[2]
def circ_loop(c, r, n=48, extra=(), zmax=None, zmin=None):
    """points round a circle; cut flat at zmin (marked n) and zmax (marked x) where two round rooms or a room and a wall meet"""
    A = sorted(set([round(float(a), 4) for a in list(np.arange(n) * 360. / n) + [e % 360. for e in extra]])); P = []; N = []; S = []
    for a in A:
        t = math.radians(a); x, z, nx, nz, m = c[0] + r * math.cos(t), c[1] + r * math.sin(t), math.cos(t), math.sin(t), 'c'
        if zmax is not None and z > zmax: z = zmax; nx, nz, m = 0., 1., 'x'
        if zmin is not None and z < zmin: z = zmin; nx, nz, m = 0., -1., 'n'
        P.append((x, z)); N.append((nx, nz)); S.append(m)
    return np.array(P), np.array(N), S
def box_hole(x0, x1, y0, y1, z0, z1):
    """no wall inside this box: another part of the place stands there"""
    return {'in': lambda q: x0 < q[0] < x1 and y0 < q[1] < y1 and z0 < q[2] < z1, 'w': lambda P: np.ones(len(P))}
def poly_loop(pts, step=2.5, grow=0.):
    pts = np.array(pts, float); n = len(pts); P = []; N = []
    if sum(pts[i][0] * pts[(i + 1) % n][1] - pts[(i + 1) % n][0] * pts[i][1] for i in range(n)) < 0: pts = pts[::-1]
    for i in range(n):
        a, b = pts[i], pts[(i + 1) % n]; d = b - a; L = np.linalg.norm(d); m = max(1, int(round(L / step))); nr = np.array([d[1], -d[0]]) / L
        for q in range(m): P.append(a + d * q / m + nr * grow); N.append(nr)
    return np.array(P), np.array(N), ['p'] * len(P)


def disp(P, amp, lip, bed, seed, flute=.45):
    """how far the rock stands out: broad swells, upright flutes and beds of harder and softer stone"""
    a = fbm(P * .21 + seed * 3.1, 1., 3, seed); b = ridge(P * [.45, .10, .45] + seed * 1.7, 1., 3, seed + 7)
    s = P[:, 1] / bed + .35 * fbm(P * .07 + 9., 1., 2, seed + 3); i = np.floor(s).astype(np.int64); f = s - i; z = np.zeros_like(i)
    h0 = _hash(i, z, z, seed + 11); h1 = _hash(i + 1, z, z, seed + 11)
    return amp * (.5 + .5 * np.clip((1 - flute) * a * 1.5 + flute * b, -1, 1)) + lip * (h0 + (h1 - h0) * sm(.78, 1., f))


def door_x(xc, zc, y0, y1, tol=1.3):
    """an opening in a wall that faces along z"""
    def inn(p): return (abs(p[0] - xc) < HW) and (y0 - .01 < p[1] < y1) and (abs(p[2] - zc) < tol)
    def w(P): d = np.maximum(np.maximum(np.abs(P[:, 0] - xc) - HW, P[:, 1] - y1), 0); d = np.where(np.abs(P[:, 2] - zc) < tol + 1.5, d, 9.); return sm(0., 1.1, d)
    return {'in': inn, 'w': w}
def door_z(xc, zc, half, y0, y1, tol=1.3):
    """an opening in a wall that faces along x"""
    def inn(p): return (abs(p[2] - zc) < half) and (y0 - .01 < p[1] < y1) and (abs(p[0] - xc) < tol)
    def w(P): d = np.maximum(np.maximum(np.abs(P[:, 2] - zc) - half, P[:, 1] - y1), 0); d = np.where(np.abs(P[:, 0] - xc) < tol + 1.5, d, 9.); return sm(0., 1.1, d)
    return {'in': inn, 'w': w}


class Wall:
    def __init__(s, amp, lip, bed, seed, flute, inset, holes, wy, sides=None): s.a = (amp, lip, bed, seed, flute); s.inset = inset; s.holes = holes; s.wy = wy; s.sides = sides or {}
    def at(s, P, N, side=None, f=None):
        """the point of the finished wall over a point of its plain face (N: the way out of the loop there). A side that
        nobody walks along may stand out further (its factor); then it is set back so its middle stays on the plain face."""
        P = np.atleast_2d(np.asarray(P, float)); N = np.broadcast_to(np.asarray(N, float), P.shape)
        if f is None: f = s.sides.get(side, 1.)
        f = np.asarray(f, float); d = f * disp(P, *s.a) - s.inset - np.maximum(f - 1, 0) * s.a[0] * .45
        for h in s.holes: d = d * h['w'](P)
        if s.wy is not None: d = d * s.wy(P)
        return P + N * d[:, None]


def shell(p, L, y0, y1, ny, slot='rock', inward=False, amp=.3, lip=.2, bed=1.6, L1=None, ys=(), holes=(), skip=None, seed=1, inset=.08, flute=.45, wy=None, closed=True, sides=None, grooves=()):
    """a wall that follows a loop from y0 up to y1. Outside it stands out from the loop, inside a room it gives way into the rock."""
    XZ0, N0, S = L; XZ1 = L1[0] if L1 is not None else XZ0; n = len(XZ0)
    Y = np.array(sorted(set([round(float(v), 4) for v in list(np.linspace(y0, y1, ny + 1)) + [v for v in ys if y0 < v < y1]]))); t = (Y - y0) / (y1 - y0); m = len(Y)
    X = XZ0[:, None, 0] * (1 - t) + XZ1[:, None, 0] * t; Z = XZ0[:, None, 1] * (1 - t) + XZ1[:, None, 1] * t
    base = np.stack([X, np.broadcast_to(Y, (n, m)), Z], 2).reshape(-1, 3); NN = np.repeat(np.stack([N0[:, 0], np.zeros(n), N0[:, 1]], 1), m, 0)
    wall = Wall(amp, lip, bed, seed, flute, inset, holes, wy, sides); fs = np.repeat(np.array([wall.sides.get(c, 1.) for c in S]), m); V = wall.at(base, NN, f=fs); F = []
    for (sd, c, deep, hw, ymin) in grooves:   # a split that runs up the face: the rock is made of columns
        co = np.repeat(np.array([(XZ0[i, 0] if S[i] in 'fb' else XZ0[i, 1]) if S[i] == sd else 1e9 for i in range(n)]), m)
        w = (1 - sm(hw * .25, hw, np.abs(co - c - .22 * np.sin(base[:, 1] * .31 + c)))) * sm(ymin, ymin + 1.2, base[:, 1]); V = V - NN * (deep * w)[:, None]
    for i in range(n if closed else n - 1):
        i2 = (i + 1) % n
        if skip is not None and (S[i] in skip) and (S[i] not in 'nx' or S[i2] in skip): continue
        for j in range(m - 1):
            c = (base[i * m + j] + base[i2 * m + j] + base[i2 * m + j + 1] + base[i * m + j + 1]) / 4
            if any(h['in'](c) for h in holes): continue
            F.append((i * m + j, i2 * m + j, i2 * m + j + 1, i * m + j + 1))
    p.add(V, F, slot, True, flip=inward); wall.top = V.reshape(n, m, 3)[:, -1]; wall.bottom = V.reshape(n, m, 3)[:, 0]; return wall
def lid(p, R, slot='rock', up=True, rise=0., scales=(.8, .5, .22), amp=.05, seed=3):
    """closes a loop of points towards its middle"""
    R = np.asarray(R, float); c = R.mean(0); n = len(R); rings = [R]
    if FARMODE: scales = (.4,)
    for s in scales:
        Q = c + (R - c) * s; Q[:, 1] = R[:, 1] + rise * (1 - s * s) + amp * fbm(Q * .6 + seed, 1., 2); rings.append(Q)
    V = np.concatenate(rings + [[c + [0, rise + amp, 0]]]); F = []
    for k in range(len(rings) - 1): F += [(k * n + i, k * n + (i + 1) % n, (k + 1) * n + (i + 1) % n, (k + 1) * n + i) for i in range(n)]
    k = len(rings) - 1; F += [(k * n + i, k * n + (i + 1) % n, len(V) - 1) for i in range(n)]; p.add(V, F, slot, True, up=up)
def sheet(p, xs, zs, yfn, slot='rock', up=True, hole=None, amp=0., seed=5, smooth=True):
    X, Z = np.meshgrid(np.asarray(xs, float), np.asarray(zs, float), indexing='ij'); Y = yfn(X, Z) + np.zeros_like(X); V = np.stack([X, Y, Z], 2).reshape(-1, 3)
    if amp: V[:, 1] += amp * fbm(V * .45 + seed, 1., 3, seed)
    nz = len(zs); F = [(i * nz + j, (i + 1) * nz + j, (i + 1) * nz + j + 1, i * nz + j + 1) for i in range(len(xs) - 1) for j in range(nz - 1)
                       if hole is None or not hole((xs[i] + xs[i + 1]) / 2, (zs[j] + zs[j + 1]) / 2)]
    p.add(V, F, slot, smooth, up=up)
def grid(a, b, step, extra=()):
    return np.array(sorted(set([round(float(v), 4) for v in list(np.linspace(a, b, max(1, int(round((b - a) / step))) + 1)) + [e for e in extra if a < e < b]])))
def dome(p, c, R, hw, ht, slot='rock', nr=7, na=32, amp=.7, seed=9, zmax=None):
    """the vault of a round room, seen from below"""
    V = [(c[0], ht, c[1])]; A = np.arange(na) * 2 * math.pi / na
    for r in np.linspace(0, 1, nr + 1)[1:] * (R + .9):
        for a in A: V.append((c[0] + r * math.cos(a), hw + (ht - hw) * math.cos(math.pi / 2 * min(r / R, 1.)) ** .8, min(c[1] + r * math.sin(a), 1e9 if zmax is None else zmax + .9)))
    V = np.array(V); V[1:, 1] -= amp * (.5 + .5 * fbm(V[1:] * .3 + seed, 1., 3, seed)) + .5 * np.abs(np.sin(np.arctan2(V[1:, 2] - c[1], V[1:, 0] - c[0]) * 6.)) ** 6 * sm(.0, R * .5, np.hypot(V[1:, 0] - c[0], V[1:, 2] - c[1]))
    F = [(0, 1 + j, 1 + (j + 1) % na) for j in range(na)] + [(1 + i * na + j, 1 + (i + 1) * na + j, 1 + (i + 1) * na + (j + 1) % na, 1 + i * na + (j + 1) % na) for i in range(nr - 1) for j in range(na)]
    p.add(V, F, slot, True, up=False)
def mass(p, r, y0, y1, slot='rock', step=1.5, row=1.8, rc=.6, amp=.3, lip=.2, top=True, to=None, skip=None, seed=1, rise=0., holes=(), extra=(), ys=(), bed=1.6, inset=.08, under=False, sides=None, grooves=()):
    """a block of rock seen from outside: r = x0 x1 z0 z1, to = the smaller rectangle at its top"""
    if FARMODE: grooves = ()
    extra = tuple(extra) + tuple((g[0], g[1] + d) for g in grooves for d in (-g[3], -g[3] * .4, g[3] * .4, g[3]))
    L = rect_loop(r[0], r[1], r[2], r[3], step, rc, extra); w = shell(p, L, y0, y1, max(1, int(round((y1 - y0) / row))), slot, False, amp, lip, bed, fit(L, r, to) if to is not None else None, ys, holes, skip, seed, inset, sides=sides, grooves=grooves)
    if top: lid(p, w.top, slot, True, rise, seed=seed)
    if under: lid(p, w.bottom, slot, False, 0., seed=seed)
    return w
def tunnel(p, x0, x1, y0, y1, z0, z1, slot='rock', along='z', amp=.10, seed=4):
    """the two walls and the roof of a passage; its ends meet the walls it runs through exactly"""
    prof = [(x0, y, -1., 0.) for y in np.linspace(y0, y1, 4)[:-1]] + [(x0, y1, -.7, .7)] + [(x, y1, 0., 1.) for x in np.linspace(x0, x1, 4)[1:-1]] + [(x1, y1, .7, .7)] + [(x1, y, 1., 0.) for y in np.linspace(y1, y0, 4)[1:]]
    zs = np.linspace(z0, z1, max(2, int(round((z1 - z0) / .9))) + 1); V = []
    for (a, y, na, nb) in prof:
        for z in zs: V.append((a, y, z, na, nb))
    V = np.array(V); P = V[:, :3].copy(); d = amp * (.5 + .5 * fbm(P * .8 + seed, 1., 2, seed)) * sm(0, .8, np.minimum(P[:, 2] - z0, z1 - P[:, 2])); P[:, 0] += V[:, 3] * d; P[:, 1] += V[:, 4] * d
    if along == 'x': P = np.stack([P[:, 2], P[:, 1], P[:, 0]], 1)
    nz = len(zs); F = [(i * nz + j, (i + 1) * nz + j, (i + 1) * nz + j + 1, i * nz + j + 1) for i in range(len(prof) - 1) for j in range(nz - 1)]
    c = ((x0 + x1) / 2, y0 + 1., (z0 + z1) / 2); c = (c[2], c[1], c[0]) if along == 'x' else c
    V2 = P; T = []
    for f in F: T += [(f[0], f[1], f[2]), (f[0], f[2], f[3])]
    T = np.array(T); n = np.cross(B(V2)[T[:, 1]] - B(V2)[T[:, 0]], B(V2)[T[:, 2]] - B(V2)[T[:, 0]]); cc = B(V2)[T].mean(1); ref = np.stack([np.full(len(T), c[0]), cc[:, 1], np.full(len(T), c[1])], 1) if along == 'z' else np.stack([cc[:, 0], np.full(len(T), c[2]), np.full(len(T), c[1])], 1)
    bad = (n * (ref - cc)).sum(1) < 0; T[bad] = T[bad][:, ::-1]; p.k.add(B(V2), T, None, True, slot)
def slabs(p, x0, x1, z0, z1, y, inside, slot='slag', depth=1.5, length=(1.6, 2.7), gap=.05, miss=.03, jit=.022):
    """a floor of broken slabs laid in rows; each lies a little out of true"""
    g = p.g; V = []; F = []; R = []; z = z0
    while z < z1 - .25:
        d = min(depth * g.uniform(.8, 1.25), z1 - z); x = x0 - g.uniform(0, length[1])
        while x < x1:
            l = g.uniform(*length); a, b = max(x, x0), min(x + l, x1); x += l
            if b - a < .5: continue
            c = [(a + gap, z + gap), (b - gap, z + gap), (b - gap, z + d - gap), (a + gap, z + d - gap)]
            if not all(inside(q[0], q[1]) for q in c) or g.random() < miss: continue
            _slab(V, F, R, c, y, g, jit)
        z += d
    if V: p.add(V, F, slot, False, rnd=np.array(R))
def _slab(V, F, R, c, y, g, jit):
    h = y + g.uniform(-jit, jit); n = len(V); r = g.random()
    V += [(c[i][0], h + g.uniform(-jit, jit) * .6, c[i][1]) for i in range(4)] + [(c[i][0], y - .10, c[i][1]) for i in range(4)]; R += [r] * 8
    F += [(n, n + 1, n + 2, n + 3)] + [(n + i, n + 4 + i, n + 4 + (i + 1) % 4, n + (i + 1) % 4) for i in range(4)]
def slabs_round(p, c, r0, r1, y, slot='slag', depth=1.6, gap=.05, jit=.022, miss=.03, zmax=None):
    """rings of wedge slabs round a middle"""
    g = p.g; V = []; F = []; R = []; r = r0
    while r < r1 - .3:
        d = min(depth * g.uniform(.85, 1.2), r1 - r); n = max(6, int(round(2 * math.pi * (r + d / 2) / g.uniform(1.9, 2.6)))); a0 = g.uniform(0, 6.3)
        for i in range(n):
            a, b = a0 + i * 2 * math.pi / n, a0 + (i + 1) * 2 * math.pi / n; ga, gb = gap / max(r, .5), gap / (r + d)
            q = [(r + gap, a + ga), (r + d - gap, a + gb), (r + d - gap, b - gb), (r + gap, b - ga)]; q = [(c[0] + rr * math.cos(aa), c[1] + rr * math.sin(aa)) for rr, aa in q]
            if g.random() < miss or (zmax is not None and max(v[1] for v in q) > zmax): continue
            _slab(V, F, R, q, y, g, jit)
        r += d
    if V: p.add(V, F, slot, False, rnd=np.array(R))
def cluster(p, at, d, size, n=6, seed=0, slot='crystal'):
    """crystals that grow out of one root: the tall one in the middle, smaller ones leaning out of its foot (size: how long the tall one is)"""
    g = np.random.default_rng(3000 + seed); at = np.array(at, float); d = np.array(d, float); d /= np.linalg.norm(d)
    u = np.cross(d, (0., 1., 0.) if abs(d[1]) < .9 else (1., 0., 0.)); u /= np.linalg.norm(u); w = np.cross(d, u)
    p.shard(at - d * size * .12, d + u * g.uniform(-.12, .12), size * g.uniform(.15, .19), size * 1.12, slot, sides=6, tip=g.uniform(.24, .36), lean=.6)
    for i in range(1, n):
        a = i * 2.4 + g.uniform(-.4, .4); o = u * math.cos(a) + w * math.sin(a); h = size * g.uniform(.28, .74) * (1. - .04 * i); small = h < size * .42
        p.shard(at + o * size * .11 * math.sqrt(i) - d * size * .1, d + o * g.uniform(.4, .95), h * g.uniform(.17, .25), h * 1.1, slot, sides=4 if small else 5, tip=g.uniform(.25, .5), lean=.5)
def crack(p, wall, a, b, N, n=14, wob=.5, width=.22, face=1., shards=.5, size=.3, slot='vein', seed=0, wside=None, sink=0., thin=.45, tufts=2):
    """a glowing crack on a wall from a to b (points of its plain face): a thin hot line, and crystal growing out of it in tufts"""
    a, b = np.array(a, float), np.array(b, float); N = np.array([N[0], 0., N[1]], float); t = np.linspace(0, 1, n + 1); d = b - a; side = np.cross(d / np.linalg.norm(d), N); g = np.random.default_rng(1000 + seed)
    P = a + d * t[:, None] + side * (wob * (g.uniform(-1, 1, n + 1) * np.minimum(1, 4 * t * (1 - t) + .15)))[:, None]; Q = (wall.at(P, N, wside) if wall is not None else P) - N * face * sink
    p.strip(Q, N * face, width * thin, slot, lift=.07)
    if shards <= 0: return
    for j, fr in enumerate(((.5,), (.3, .74), (.2, .52, .82))[tufts - 1]):
        i = int(round(fr * n)); cluster(p, Q[i] - N * face * .06, N * face + np.array([0, .6, 0]), size * (1.7 if j == 0 else 1.25), 5 + (seed + 2 * j) % 3, seed * 7 + j)


# ---------------------------------------------------------------- light painted on stone (its own part, drawn over the picture)
def glow(V, F, A, pal=0):
    GLOW.append((np.asarray(V, float), [tuple(int(i) for i in f) for f in F], np.asarray(A, float), pal))
def seam(p, wall, P, N, h=2.4, a0=.5, wside=None, line=.16, floor=1.6, y=.03):
    """a seam of lava along the foot of a wall inside a room and the light it throws: up the wall above it and out over the floor.
    P: points of the plain face along the foot, N: the way out of the room there (one for each point)"""
    P = np.asarray(P, float); N = np.asarray(N, float); m = len(P); N3 = np.stack([N[:, 0], np.zeros(m), N[:, 1]], 1); e = np.sin(np.linspace(0, math.pi, m)) ** .55
    foot = wall.at(np.stack([P[:, 0], np.full(m, y + .2), P[:, 1]], 1), N3, wside); foot[:, 1] = y
    if line > 0: p.strip(foot - N3 * (line * .5 + .03), (0, 1, 0), line, 'vein', lift=0.)
    V = []; A = []
    for (f, af) in ((.02, 1.), (.3, .55), (.62, .2), (1., 0.)):
        Q = wall.at(np.stack([P[:, 0], np.full(m, y + h * f), P[:, 1]], 1), N3, wside) - N3 * .09; V += list(Q); A += list(a0 * af * e)
    F = [(r * m + i, r * m + i + 1, (r + 1) * m + i + 1, (r + 1) * m + i) for r in range(3) for i in range(m - 1)]; glow(V, F, A)
    if floor <= 0: return
    V = list(foot - N3 * .05 + (0, .03, 0)) + list(foot - N3 * floor * .45 + (0, .03, 0)) + list(foot - N3 * floor + (0, .03, 0)); A = list(a0 * .8 * e) + list(a0 * .3 * e) + [0.] * m
    glow(V, [(r * m + i, r * m + i + 1, (r + 1) * m + i + 1, (r + 1) * m + i) for r in range(2) for i in range(m - 1)], A)
def arc(c, R, t0, t1, step=5.):
    """points and ways out along a round wall from angle t0 to t1 (degrees)"""
    t = np.radians(np.linspace(t0, t1, max(3, int(abs(t1 - t0) / step) + 1))); N = np.stack([np.cos(t), np.sin(t)], 1); return np.array(c) + R * N, N
def line(a, b, N, step=1.):
    a, b = np.array(a, float), np.array(b, float); m = max(3, int(np.linalg.norm(b - a) / step) + 1); return a + (b - a) * np.linspace(0, 1, m)[:, None], np.tile(np.array(N, float), (m, 1))
def beam(top, bot, r0, r1, a=.2, pal=1, n=3):
    """a shaft of light: crossed sheets that fade to nothing at their edges, narrow above, wider below"""
    top, bot = np.array(top, float), np.array(bot, float)
    for k in range(n):
        an = k * math.pi / n + .35; d = np.array([math.cos(an), 0, math.sin(an)]); V = []; A = []
        for (f, af) in ((0., .5), (.5, 1.), (1., .75)):
            c = top + (bot - top) * f; r = r0 + (r1 - r0) * f
            for (u, au) in ((-1., 0.), (-.42, 1.), (.42, 1.), (1., 0.)): V.append(c + d * r * u); A.append(a * af * au)
        glow(V, [(i * 4 + j, i * 4 + j + 1, (i + 1) * 4 + j + 1, (i + 1) * 4 + j) for i in range(2) for j in range(3)], A, pal)
def pool(c, r, a=.5, pal=0, n=11, seed=0):
    """a patch of light on a floor with a ragged edge"""
    g = np.random.default_rng(700 + seed); an = np.arange(n) * 2 * math.pi / n + g.uniform(0, 1); rr = r * g.uniform(.68, 1.18, n); c = np.array(c, float)
    V = [c] + [c + (rr[i] * .5 * math.cos(an[i]), 0, rr[i] * .5 * math.sin(an[i])) for i in range(n)] + [c + (rr[i] * math.cos(an[i]), 0, rr[i] * math.sin(an[i])) for i in range(n)]
    F = [(0, 1 + i, 1 + (i + 1) % n) for i in range(n)] + [(1 + i, 1 + n + i, 1 + n + (i + 1) % n, 1 + (i + 1) % n) for i in range(n)]; glow(V, F, [a] + [a * .62] * n + [0.] * n, pal)
def glow_part(p):
    for V, F, A, pal in GLOW: p.add(V, F, 'wash', False, free=A, uv=np.tile([(.25 + .5 * pal, .5)], (len(V), 1)))


# ---------------------------------------------------------------- the broken cone round the mouth
def cone_top(t):
    """how high the torn rim stands at an angle (degrees): highest at the back left, low at both ends"""
    t = np.asarray(t, float); e = sm(CONE_A[0], CONE_A[0] + 44, t) * (1 - sm(CONE_A[1] - 36, CONE_A[1], t))
    h = 58. + 21. * np.exp(-((t - 128.) / 32.) ** 2) + 5.5 * np.exp(-((t - 38.) / 22.) ** 2) - 5. * np.exp(-((t - 84.) / 9.) ** 2) + 1.6 * np.sin(t * .37) + 1.1 * np.sin(t * .91 + 1.)
    return 49.5 + (h - 49.5) * (.22 + .78 * e)
def cone_at(t, y, r, push=0.):
    """points of the leaning cone: t the angle, y the height, r its two half widths at the foot; push moves them out of the cone"""
    t = np.asarray(t, float); y = np.asarray(y, float) + 0 * t; a = np.radians(t) + 0 * y; k = 1 - CONE_TAPER * (y - TOP); n = np.stack([np.cos(a) / r[0], 0 * a, np.sin(a) / r[1]], -1); n /= np.linalg.norm(n, axis=-1, keepdims=True)
    return np.stack([CONE_C[0] + CONE_LEAN * (y - TOP) + r[0] * k * np.cos(a), y, CONE_C[1] + r[1] * k * np.sin(a)], -1) + n * np.asarray(push)[..., None], n
def cone_skin(t, y, inner, lift=0.):
    """the finished rock of the cone there: outside it stands out in ribs, inside it is nearly smooth"""
    P, n = cone_at(t, y, CONE_IN if inner else CONE_OUT); sh = P.shape; d = disp(P.reshape(-1, 3), .5 if inner else 1.2, .25 if inner else .6, 2.4, 5, .6).reshape(sh[:-1])
    return P + n * ((d * (.5 if inner else 1.) + (lift if not inner else -lift))[..., None]), n
def crown(p, far=False):
    """the leaning broken cone of dark stone round the mouth: its front is torn away, black glass stands on its rim, lava runs down it"""
    g = np.random.default_rng(77); na, nh = (13, 3) if far else (31, 8); t = np.linspace(CONE_A[0], CONE_A[1], na); H = cone_top(t); f = np.linspace(0, 1, nh + 1)
    Y = (TOP - .5) + (H[:, None] - (TOP - .5)) * f[None]; T = np.broadcast_to(t[:, None], Y.shape); m = nh + 1
    O, _ = cone_skin(T, Y, False); I, _ = cone_skin(T, Y, True); axis = np.array((CONE_C[0] + 2.5, 58., CONE_C[1]))
    F = [(i * m + j, (i + 1) * m + j, (i + 1) * m + j + 1, i * m + j + 1) for i in range(na - 1) for j in range(nh)]
    p.add(O.reshape(-1, 3), F, 'char', True, out=axis)
    p.add(I.reshape(-1, 3), F, 'char', True, out=axis, inv=True)
    if far: Q, n = cone_skin(t[2:-2], TOP + 1.2 + 0 * t[2:-2], True, .3); p.strip(Q, -n, 1.8, 'vein', lift=0.)
    R = np.concatenate([O[:, -1], I[:, -1]]); p.add(R, [(i, i + 1, na + i + 1, na + i) for i in range(na - 1)], 'char', False, up=True)
    for i, ref in ((0, 3), (na - 1, na - 4)):
        E = np.concatenate([O[i], I[i]]); p.add(E, [(j, j + 1, m + j + 1, m + j) for j in range(nh)], 'char', False, out=(O[ref].mean(0) + I[ref].mean(0)) / 2)
    # black glass on the rim: tall where the rim is tall
    for i in range(1, na - 1, 3 if far else 2):
        c = (O[i, -1] + I[i, -1]) / 2; a = math.radians(t[i]); h = (2.2 + .32 * (H[i] - 50.)) * g.uniform(.7, 1.25)
        p.shard(c - (0, .6, 0), (.28 * math.cos(a) + g.uniform(-.15, .15), 1, .28 * math.sin(a) + g.uniform(-.15, .15)), .34 + h * .09, h, 'slag', sides=4 if far else 5, tip=.6, foot=1.05, lean=.8)
        if not far and i % 4 == 1: c2 = O[i, -1] * .75 + I[i, -1] * .25; p.shard(c2 - (0, .5, 0), (.5 * math.cos(a), 1, .5 * math.sin(a)), .3, h * .5, 'slag', sides=4, tip=.6, foot=1.05)
    # lava that runs down the outside from the rim, and light up the inside of the throat
    for k, ts in enumerate((14., 52., 98., 138., 172.)):
        top = float(cone_top(ts)); ys = np.linspace(top - .3, max(TOP + .8, top - (16. + 5. * (k % 2))), 4 if far else 9); tt = ts + 2.2 * np.sin(ys * .5 + k)
        Q, n = cone_skin(tt, ys, False, .14); p.strip(Q, n, 1.5 if far else .75, 'vein', lift=0.)
    if far: return
    ys = np.array((TOP + .1, TOP + 3., TOP + 7., TOP + 11.)); V = []; A = []; e = np.sin(np.linspace(0, math.pi, na)) ** .4
    for y, af in zip(ys, (.62, .4, .16, 0.)):
        Q, _ = cone_skin(t, np.minimum(y, H - .2), True, .12); V += list(Q); A += list(af * e)
    glow(V, [(r * na + i, (r + 1) * na + i, (r + 1) * na + i + 1, r * na + i + 1) for r in range(3) for i in range(na - 1)], A)
    for k, ts in enumerate((30., 75., 118., 160.)):
        ys = np.linspace(TOP + .3, float(cone_top(ts)) - 2.5, 7); Q, n = cone_skin(ts + 1.6 * np.sin(ys * .6 + k), ys, True, .1); p.strip(Q, -n, .34, 'vein', lift=0.)


def lantern(p, x, y, z, iron='iron'):
    """a small standing light: he wakes at the last one he passed"""
    p.lathe(x, z, [(.26, y), (.26, y + .12), (.10, y + .2), (.07, y + 1.25), (.2, y + 1.32)], 6, iron, amt=0)
    for i in range(4):
        a = i * math.pi / 2 + .4; p.tube([(x + .17 * math.cos(a), y + 1.32, z + .17 * math.sin(a)), (x + .2 * math.cos(a), y + 1.62, z + .2 * math.sin(a)), (x, y + 1.95, z)], .022, 4, iron)
    p.shard((x, y + 1.3, z), (0, 1, 0), .1, .5, 'crystal', 5)


# ---------------------------------------------------------------- part 1: the rock from outside
def under_rooms(X, Z):
    """1 where the floor of a room lies: the top of the plinth is kept below it there"""
    return (((np.abs(X) < 9.75) & (Z > 13.55) & (Z < 47.45)) | (np.hypot(X - BRC[0], Z - BRC[1]) < BRR + .75) | (np.hypot(X - GDC[0], Z - GDC[1]) < GDR + .75) | ((np.abs(X) < 1.9) & (Z > -.04) & (Z < 108.))) * 1.


def rock_part(p, far=False):
    g = p.g; q = 3.6 if far else 1.
    # the plinth and the two ramps down to the land
    shell(p, poly_loop(OUTLINE, 3. * q * (2 if far else 1), 1.6), -10, .05, 2 if far else 4, 'rock', False, .7, .4, 2.2, poly_loop(OUTLINE, 3. * q * (2 if far else 1), 0.), seed=21, inset=0.)
    if not far:
        sheet(p, grid(-24.6, 26.6, 3.6, (-1.95, 1.95, -13., 13.)), grid(-17.6, 121.6, 3.6, (-.05, 14., 47.4)), lambda X, Z: .02 - 3.6 * under_rooms(X, Z), 'rock', True,
              hole=lambda x, z: (abs(x) < 13 and 0 < z < 14) or (x < -10.5 and z > 112.5) or (abs(x) > 24.8 and z < 107.5) or (abs(x) > 22.8 and 16.6 < z < 107.5), amp=.05, seed=22)
        sheet(p, grid(-9.5, 9.5, 1.9), grid(-37.5, -17., 2.05), lambda X, Z: (Z + 17.) * .475 - np.maximum(np.abs(X) - 6.2, 0) * 2.6, 'rock', True, amp=.22, seed=23)
        sheet(p, grid(26., 44.5, 2.05), grid(107., 118.4, 1.9), lambda X, Z: -(X - 26.) * .528 - np.maximum(np.abs(Z - 112.7) - 3.6, 0) * 2.6, 'rock', True, amp=.22, seed=24)
    # the chimney, its horns and the saddle between them with the mouth
    gate = door_x(0., 0., 0., 4.5)
    core = mass(p, (-COREX, COREX, 0., COREZ), 0., TOP, step=(1.95 if not far else 1.7 * q), row=(2.3 if not far else 2. * q), rc=1.5, amp=.4, lip=.28, top=False, seed=2, holes=() if far else (gate, box_hole(-14., 14., -1., 12.4, 13.5, 16.5)), extra=(('f', -HW), ('f', HW)), ys=(4.5, 12.4),
                sides={'l': 2.4, 'r': 2.4, 'b': 1.6}, grooves=(('f', 0., 1.1, .95, 5.4), ('l', 4.6, .9, .7, 0.), ('l', 9.8, .7, .6, 0.), ('r', 5.8, .9, .7, 0.), ('r', 10.4, .7, .6, 0.), ('b', -6., .8, .7, 13.), ('b', 5., .8, .7, 13.)))
    if not far:
        sheet(p, grid(-13.6, 13.6, 1.7, (-2., 2.)), grid(-.55, 14.6, 1.5, (5., 11.)), lambda X, Z: TOP + .03, 'rock', True, hole=lambda x, z: -2 < x < 2 and 5 < z < 11, amp=.05, seed=3)
    else: sheet(p, (-13.6, 13.6), (-.5, 14.6), lambda X, Z: TOP, 'rock', True)
    crown(p, far)
    tiers = {}
    for sgn in (-1, 1):
        for k in range(4):
            top = (LEDGE if sgn < 0 else RLEDGE)[k]; y0 = 0. if k == 0 else (LEDGE if sgn < 0 else RLEDGE)[k - 1] - .6; o = 16 - .5 * k
            r = (-o, -CLEFT, TIERZ[k], .4) if sgn < 0 else (CLEFT, o, TIERZ[k], .4)
            if far and k % 2 == 1: continue
            gx = ((-12.6, -5.3), (-7.6, -5.), (-10.6, -13.3), (-6.6, -13.2))[k] if sgn < 0 else ((6.4 + .5 * k, 11.3 - .8 * k), (9. - .6 * k,))[k % 2]
            to = (r[0] + .8, r[1], r[2], r[3]) if sgn < 0 else (r[0], r[1] - .8, r[2], r[3])
            tiers[(sgn, k)] = mass(p, r, y0, top + .02, step=(1.6 if not far else 1.35 * q), row=(1.75 if not far else 1.5 * q), rc=.5, amp=.24, lip=.16, skip=('b',), seed=30 + k + (10 if sgn > 0 else 0), inset=.05, bed=1.3, to=to,
                                   sides={'l' if sgn < 0 else 'r': 3.2}, grooves=tuple(('f', x, .75, .6, y0) for x in gx))
    # the long back of the kiln: the hall under its ridge, two great beehives and the shrine
    mass(p, (-13.2, 13.2, COREZ, 47.), 0., 13., step=(2.6 if not far else 2.2 * q), row=(2.6 if not far else 2.2 * q), rc=1.2, amp=.9, lip=.45, skip=('f',), seed=7, rise=1.4, inset=.45, to=(-12., 12., COREZ, 47.), holes=(box_hole(-11.3, 11.3, -1., 11.3, 46., 49.),), extra=(('b', -11.3), ('b', 11.3)), ys=(11.3,),
         grooves=tuple((sd, z, .9, .7, 0.) for sd in 'lr' for z in (20.5, 27., 35.5, 41.)))
    # the two beehives: cut flat where the hall, each other and the shrine stand against them, open where the ways run through
    for c, t, cut, hole, ex in ((BRC, ((17.3, 0., 12.), (14.4, 11.4, 14.5), (11.1, 13.9, 17.)), {'zmin': 47.2, 'zmax': 75.}, box_hole(-2.2, 2.2, -1., 5.5, 46., 48.5), (263.7, 276.3)),
                                (GDC, ((19.8, 0., 16.), (16.3, 15.4, 19.), (12.1, 18.4, 22.)), {'zmin': 75., 'zmax': 107.3}, box_hole(-2.2, 2.2, -1., 8.1, 106.5, 108.2), (84.5, 95.5))):
        for i, (r, a, b) in enumerate(t):
            if far and i == 1: continue
            nn = 10 if far else 32; e = () if far or i else ex
            w = shell(p, circ_loop(c, r, nn, e, **cut), a, b, max(1, int((b - a) / (2.4 * q))), 'rock', False, .9, .45, 2., L1=circ_loop(c, r - (1.5 if i < 2 else 2.2), nn, e, **cut), seed=40 + i + int(c[1]), inset=.45, flute=.7,
                      holes=(hole,), ys=(5.5, 8.1), skip=('x',) if c is BRC else ('n',)); lid(p, w.top, 'rock', True, 2.2 if i == 2 else .1, seed=50 + i)
    side = door_z(7., 112.7, 1.7, SHY, 7.)
    mass(p, (-7.2, 7., 107.6, 118.7), 0., 13., step=1.7 * q, row=2. * q, rc=.9, amp=.4, lip=.25, skip=('f',), seed=8, rise=1.3, sides={'l': 2., 'b': 2.}, grooves=(('l', 113., .7, .6, 0.), ('b', -2., .7, .6, 0.)), holes=() if far else (side,), extra=(('r', SIDE[0]), ('r', SIDE[1])), ys=(SHY, 7.))
    # the light in the crack: one long glowing split from the gate up to the saddle, and inside the horns
    crack(p, core, (0., 6., 0.), (0., 45.5, 0.), (0, -1), 26 if not far else 8, .5 if far else .2, 1.2 if far else .5, shards=0. if far else .6, size=1.1, seed=1, sink=0. if far else .85, thin=1. if far else .8, tufts=3)
    # lava down both flanks of the chimney
    for (x, z0, z1, sd, sg, k) in ((-13., 4.5, 6.5, 'l', -1, 6), (-13., 10.5, 9., 'l', -1, 7), (13., 3.5, 5., 'r', 1, 8), (13., 11., 9.5, 'r', 1, 9)):
        crack(p, core, (x, 45.2, z0), (x, 20. + 3. * (k % 3), z1), (sg, 0), 4 if far else 12, .8, 1.6 if far else .7, shards=0. if far else .5, size=1.3, seed=k, wside=sd, thin=1. if far else .7, tufts=1)
    if far:
        p.strip([(-.2, TOP + .3, 2.), (.1, TOP + .3, 12.)], (0, 1, 0), 2.2, 'vein'); return
    crack(p, core, (-1.4, 12., 0.), (-2.9, 30., 0.), (0, -1), 12, .5, .3, shards=.4, size=.9, seed=2); crack(p, core, (1.2, 20., 0.), (2.8, 40., 0.), (0, -1), 12, .5, .3, shards=.4, size=.9, seed=3)
    for i, a in enumerate((.5, 2.3, 3.9)): cluster(p, (3.1 * math.cos(a), TOP - .05, 8. + 3.7 * math.sin(a)), (.45 * math.cos(a), 1, .45 * math.sin(a)), 1.5 - .3 * i, 6 + i, 60 + i)
    # the light in the great crack, laid on the rock of the groove itself
    xs = np.array((-1.9, -1., 0., 1., 1.9)); V = []; A = []
    for y in np.linspace(5.6, 45., 12):
        Q = core.at(np.stack([xs, np.full(5, y), np.zeros(5)], 1), (0., 0., -1.)); w = (1 - sm(.95 * .25, .95, np.abs(xs - .22 * np.sin(y * .31)))) * sm(5.4, 6.6, y)
        Q[:, 2] += 1.1 * w - .1; V += list(Q); A += list(np.array((0., .5, .72, .5, 0.)) * (.55 + .45 * math.exp(-(y - 6.) / 14.)) * (1. if 6. < y < 44. else .4))
    glow(V, [(r * 5 + i, r * 5 + i + 1, (r + 1) * 5 + i + 1, (r + 1) * 5 + i) for r in range(11) for i in range(4)], A)
    # the way up: a glowing crack and black rungs on each pitch, so he sees where the rock can be climbed
    for (k, x, sgn, y0, y1) in ((0, -8., -1, .3, 9.), (1, -11., -1, 9.3, 18.), (2, -6., -1, 18.3, 30.), (3, -10., -1, 30.3, 42.)):
        w = tiers[(sgn, k)]; crack(p, w, (x + .55, y0, TIERZ[k]), (x + .75, y1 - .2, TIERZ[k]), (0, -1), int((y1 - y0) / .9), .22, .16, shards=.3, size=.45, seed=10 + k, thin=.8, tufts=1)
        for y in np.arange(y0 + .7, y1 - .3, .95):
            c = w.at([(x - .15, y, TIERZ[k])], (0, 0, -1))[0]; p.cube(c[0] - .3, c[0] + .3, c[1] - .05, c[1] + .05, c[2] - .3, c[2] + .12, 'slag')
    crack(p, core, (8.55, 41.2, 0.), (8.7, 45.8, 0.), (0, -1), 6, .2, .16, shards=.3, size=.45, seed=15, thin=.8, tufts=1)
    for y in np.arange(41.9, 45.8, .95):
        c = core.at([(7.85, y, 0.)], (0, 0, -1))[0]; p.cube(c[0] - .3, c[0] + .3, c[1] - .05, c[1] + .05, c[2] - .3, c[2] + .12, 'slag')
    # the wall run: a band of slag across the face over the crack, so the eye follows it
    for x in np.arange(-3.2, 3.3, .8):
        c = core.at([(x, 43.1 + .25 * math.sin(x * 2.), 0.)], (0, 0, -1))[0]; p.cube(c[0] - .32, c[0] + .32, c[1] - .09, c[1] + .09, c[2] - .22, c[2] + .1, 'slag')
    # two stones jammed in the crack: they catch a fall and join the ledges of both sides
    p.blob((0., 28.75, -2.0), (4.1, 1.7, 2.0), 'rock', top=30.02, seed=3.); p.blob((0., 17., -4.05), (4.1, 1.4, 1.75), 'rock', top=18.02, seed=7.)
    # the slagged gate: two piers, a heavy lintel, black slag run over it and out across the court and down the ramp
    for s in (-1, 1): p.block(min(s * HW, s * 3.0), max(s * HW, s * 3.0), 0., 4.5, -.95, .25, 'rock', faces='xXyZ' if s < 0 else 'xXyZ')
    p.block(-3.25, 3.25, 4.5, 5.8, -1.1, .25, 'rock', faces='xXyzZ')
    for i in range(7):
        x = -2.7 + i * .9 + g.uniform(-.2, .2); L = g.uniform(1.2, 3.6); p.tube([(x, 5.9, -.6), (x, 5.75, -1.12), (x + g.uniform(-.1, .1), 5.8 - L * .5, -1.2), (x, 5.8 - L, -1.14)], [.24, .22, .16, .05], 6, 'slag', cap=True, amt=.05)
    xs = grid(-2.4, 2.4, .8); zs = grid(-17., -.2, 1.4)
    sheet(p, xs, zs, lambda X, Z: .07 + .07 * (1 - (X / 2.4) ** 2), 'slag', True, amp=.05, seed=26)
    zs = grid(-37., -17., 2.); sheet(p, xs, zs, lambda X, Z: (Z + 17.) * .475 + .1 + .08 * (1 - (X / 2.4) ** 2), 'slag', True, amp=.06, seed=27)
    p.strip([(.3 * math.sin(z * .9), .2, z) for z in np.arange(-16., -.4, 1.1)], (0, 1, 0), .2, 'vein', lift=.0)
    for s in (-1, 1): p.strip([(s * 1.72, y, -1.02) for y in np.linspace(.2, 4.4, 6)], (0, 0, -1), .12, 'vein', lift=.0)
    # low walls on the saddle and the shoulder
    p.block(-13.05, -12.4, TOP, TOP + 1.1, 0., 5.8, 'rock', cell=1.6, faces='xXyYZ'); p.block(12.4, 13.05, TOP, TOP + 1.1, 0., 5.8, 'rock', cell=1.6, faces='xXyYZ')
    # the landing outside the shrine and the slag stair down
    mass(p, (7., 10.5, 110.6, 114.8), 0., SHY + .02, step=1.4, row=1.5, rc=.3, amp=.15, lip=.1, skip=('l',), seed=9, inset=.02)
    for i in range(10):
        a = 16.5 - .6 * i; p.block(10.5, a, .3 * i, .3 * (i + 1), SIDE[0], SIDE[1], 'slag', cell=2.4, r=.05, faces='XyYZ', chip=.5)
    for s in (-1, 1): p.block(6.9, 7.5, SHY, 7.2, 112.7 + s * 1.7 - (.6 if s < 0 else 0), 112.7 + s * 1.7 + (.6 if s > 0 else 0), 'rock', cell=2.4, faces='XyYZ')
    p.block(6.9, 7.6, 7., 7.9, 110.3, 115.1, 'rock', cell=2.4, faces='XyYzZ')
    # stones round the foot, a lantern by the gate, and small fires of crystal on the roofs of the ridge
    for b in BOULDERS: p.rock(b[0], b[1] - .1, b[2], b[3], squash=.62)
    for i in range(8):
        a = g.uniform(0, 1); x, z = ((-1) ** i * g.uniform(17., 23.), g.uniform(-15., 110.)) if a < .7 else (g.uniform(-22., 22.), g.uniform(-16.5, -9.))
        if abs(x) < 7 and z < -8: continue
        p.rock(x, 0., z, g.uniform(.25, .5), squash=.6)
    lantern(p, -2.7, 0., -8.6, 'slag')
    for i, (x, y, z) in enumerate(((0., 18., 60.), (2., 23., 93.), (-3., 13.6, 30.), (0., 13.9, 113.))): cluster(p, (x, y - .2, z), (.1, 1, .05), 1.6, 6, 70 + i)


# ---------------------------------------------------------------- part 2: the throat, the shaft and the wheel hall
def hall_part(p):
    g = p.g
    # the throat, the shelf round it and the shaft that narrows to the mouth
    d0, d1 = door_x(0., 2., 0., 4.5), door_x(0., 12., 0., 4.5)
    L = rect_loop(*[THROAT[i] for i in (0, 1, 2, 3)], step=1., rc=THROAT_RC, extra=(('f', -HW), ('f', HW), ('b', -HW), ('b', HW)))
    throat = shell(p, L, 0., THROAT_H, 5, 'rock', True, .4, .2, 1.3, ys=(4.5,), holes=(d0, d1), seed=61)
    sheet(p, grid(-6.7, 6.7, 1.34, (-4., 4.)), grid(1.3, 13.7, 1.24, (2., 12.)), lambda X, Z: THROAT_H + .02, 'rock', True, hole=lambda x, z: -4 < x < 4 and 2 < z < 12, amp=.05, seed=62)
    sheet(p, grid(-6.7, 6.7, 3.35, (-3.85, 3.85)), grid(1.3, 13.7, 3.1, (2.15, 11.85)), lambda X, Z: THROAT_H - .03, 'rock', False, hole=lambda x, z: -3.85 < x < 3.85 and 2.15 < z < 11.85)
    LS = rect_loop(*SHAFT, step=1.35, rc=1.5)
    shaft = shell(p, LS, THROAT_H, 40., 12, 'rock', True, .8, .4, 1.9, seed=63, flute=.75)
    shell(p, LS, 40., TOP, 4, 'rock', True, .3, .15, 1.6, L1=fit(LS, SHAFT, MOUTH), seed=64, wy=lambda P: 1 - sm(44., 46., P[:, 1]))
    tunnel(p, -HW, HW, 0., 4.5, 0., 2.); tunnel(p, -HW, HW, 0., 4.5, 12., 14.)
    def infloor(x, z): return (abs(x) < 4.5 and 1.6 < z < 12.4) or (abs(x) < HW and -.05 < z < 14.05)
    slabs(p, -4.5, 4.5, 0., 14., 0., infloor, 'slag', depth=1.25, length=(1.2, 2.2))
    sheet(p, (-4.8, 4.8), (-.1, 14.1), lambda X, Z: -.085, 'slag', True); sheet(p, grid(-2.6, 2.6, 1.3), grid(4.4, 9.6, 1.3), lambda X, Z: -.06, 'vein', True, hole=lambda x, z: math.hypot(x, z - 7.) > 2.8)
    # the hanging grates and their chains: what he lands on
    for i, (y, x0, x1, z0, z1) in enumerate(GRATES):
        p.cube(x0, x1, y - .3, y - .06, z0, z0 + .22, 'iron'); p.cube(x0, x1, y - .3, y - .06, z1 - .22, z1, 'iron'); p.cube(x0, x0 + .22, y - .3, y - .06, z0, z1, 'iron'); p.cube(x1 - .22, x1, y - .3, y - .06, z0, z1, 'iron')
        p.cube((x0 + x1) / 2 - .12, (x0 + x1) / 2 + .12, y - .32, y - .08, z0, z1, 'iron')
        for z in np.arange(z0 + .32, z1 - .2, .8): p.cube(x0 + .05, x1 - .05, y - .1, y, z, z + .2, 'iron', faces='yYzZ')
        up = min(TOP - 2.6, y + 7.5)
        for cx in (x0 + .3, x1 - .3):
            for cz in (z0 + .3, z1 - .3):
                wx = -6.2 if cx < 0 else 6.2
                if i == 0: p.chain((cx, y - .1, cz), (cx * .55, TOP - 2.2, 8. + (cz - 8.) * .6), 0.)
                elif abs(cx - wx) > 1.2: p.chain((cx, y - .1, cz), (cx * .4 + (2.5 if wx < 0 else -2.5), min(TOP - 3., y + 9.), cz), 0.)
    for (a, b, N, s) in (((-6., 6., 3.2), (-6., 39., 4.4), (-1, 0), 1), ((6., 8., 11.6), (6., 38., 10.4), (1, 0), 2), ((-2.4, 7., 13.), (-3.3, 36., 13.), (0, 1), 3), ((3., 9., 2.), (2.2, 39., 2.), (0, -1), 4)):
        crack(p, shaft, a, b, N, 22, .6, .34, face=-1., shards=.5, size=.8, seed=20 + s, tufts=2)
    # daylight falls down the chimney, and lava lies along the foot of both walls
    beam((0., 45., 8.), (.5, .05, 8.6), .9, 1.25, .1); pool((.5, .06, 8.6), 2.3, .42, 1, seed=1)
    for sg in (-1, 1): seam(p, throat, *line((sg * 4., 3.9), (sg * 4., 10.1), (sg, 0), .8), h=2.3, a0=.5)
    for i in range(7): p.rock(g.choice([-5., 5.]) + g.uniform(-.4, .4), THROAT_H, g.uniform(3., 12.), g.uniform(.2, .42), squash=.6)
    for (x, z) in ((-3.4, 2.7), (3.5, 11.3), (-3.5, 11.2), (3.3, 2.8)): p.rock(x, 0., z, g.uniform(.3, .5), 'slag', squash=.5)
    # the wheel hall: walls, a low barrel vault, three gate walls, a channel of fire along the right wall
    d2, d3 = door_x(0., HALL[2], 0., 4.5), door_x(0., HALL[3], 0., 5.)
    LH = rect_loop(*HALL, step=1.5, extra=(('f', -HW), ('f', HW), ('b', -HW), ('b', HW)))
    hall = shell(p, LH, 0., 9.4, 6, 'rock', True, .65, .35, 1.5, ys=(4.5, 5.), holes=(d2, d3), seed=65)
    vault = lambda X, Z: 7. + 2.1 * (1 - np.minimum(1, (X / 9.) ** 2))
    sheet(p, grid(-9.8, 9.8, 1.4, (SKY[0] - 1.1, SKY[0] + 1.1)), grid(13.3, 44.7, 1.7, (SKY[1] - 1.1, SKY[1] + 1.1)), vault, 'rock', False, hole=lambda x, z: abs(x - SKY[0]) < 1.1 and abs(z - SKY[1]) < 1.1, amp=.5, seed=66)
    # the hole in the vault: a collar of rock, a short flue, the sky, and the shaft of daylight that falls on the wheel lock
    A = np.arange(12) * 2 * math.pi / 12; ring = lambda r, dy, top=None: [(SKY[0] + r * math.cos(a), (top if top is not None else float(vault(SKY[0] + r * math.cos(a), 0.)) + dy), SKY[1] + r * math.sin(a)) for a in A]
    V = ring(1.95, .7) + ring(1.75, -.85) + ring(1.0, -.9) + ring(.95, 0., 11.4); ax = (SKY[0], 9., SKY[1])
    p.add(V, [(i * 12 + j, i * 12 + (j + 1) % 12, (i + 1) * 12 + (j + 1) % 12, (i + 1) * 12 + j) for i in range(2) for j in range(12)], 'rock', True, out=(SKY[0], 9.6, SKY[1]))
    p.add(V[24:], [(j, (j + 1) % 12, 12 + (j + 1) % 12, 12 + j) for j in range(12)], 'rock', True, out=ax, inv=True)
    glow([(SKY[0], 11.3, SKY[1])] + ring(.98, 0., 11.3), [(0, 1 + j, 1 + (j + 1) % 12) for j in range(12)], [1.] * 13, 1)
    beam((SKY[0], 10.8, SKY[1]), (3.6, .05, 26.9), .6, 1.05, .14); pool((3.6, .06, 26.9), 2.0, .5, 1, seed=2)
    tunnel(p, -HW, HW, 0., 5., 44., 47.)
    for i, zg in enumerate(GATEZ):
        for s in (-1, 1):
            r = (-9.7, -HW, zg - .6, zg + .6) if s < 0 else (HW, 9.7, zg - .6, zg + .6); mass(p, r, 0., 9.4, step=1.3, row=1.7, rc=0., amp=.14, lip=.1, top=False, seed=70 + i * 2 + (s > 0), inset=.03, skip=('l',) if s < 0 else ('r',))
            x = s * HW; p.cube(min(x, x + s * .22), max(x, x + s * .22), 0., 5.1, zg - .78, zg + .78, 'iron'); p.cube(min(x, x - s * .12), max(x, x - s * .12), 0., 5., zg - .3, zg + .3, 'iron')
        mass(p, (-HW, HW, zg - .6, zg + .6), 5., 9.4, step=1.2, row=1.6, rc=0., amp=.1, lip=.06, top=False, under=True, seed=80 + i, inset=.02, skip=('l', 'r'))
        p.cube(-HW - .3, HW + .3, 5., 5.42, zg - .8, zg + .8, 'iron')
        for s in (-1, 1):
            for z in (zg - .82, zg + .82): p.strip([(s * (HW + .34), y, z) for y in np.linspace(.3, 5.3, 6)], (0, 0, -1 if z < zg else 1), .1, 'vein', lift=0.)
        for j in range(4):
            x = g.uniform(-1.5, 1.5); L = g.uniform(.5, 1.6); p.tube([(x, 5.05, zg - .7), (x, 5.0 - L, zg - .72)], [.13, .03], 5, 'slag', cap=True)
    def inhall(x, z): return abs(x) < 9.3 and 13.9 < z < 47.05 and not (-8.75 < x < -7.45) and (z < 44.1 or abs(x) < HW)
    slabs(p, -9.3, 9.3, 14., 47., 0., inhall, 'slag', depth=1.9, length=(2.1, 3.3))
    sheet(p, (-9.9, 9.9), (13.9, 47.1), lambda X, Z: -.085, 'slag', True, hole=lambda x, z: False)
    p.strip([(-8.1 + .08 * math.sin(z), -.04, z) for z in np.arange(14.3, 43.9, 1.2)], (0, 1, 0), 1.25, 'lava', lift=0.)
    for (z0, z1) in ((14.5, 20.2), (21.9, 28.2), (29.9, 36.2), (37.9, 43.6)): seam(p, hall, *line((-9., z0), (-9., z1), (-1, 0), .9), h=3.6, a0=.55, line=0., floor=0.)
    for (z0, z1) in ((22.2, 27.8), (38.2, 43.4)): seam(p, hall, *line((9., z0), (9., z1), (1, 0), .9), h=2.6, a0=.5)
    for z in np.arange(14.4, 43.6, 2.3):
        if min(abs(z + 1.1 - zg) for zg in GATEZ) < 1.7: continue
        p.block(-7.5, -7.2, -.05, .2, z, z + 2.2, 'rock', cell=2.6, r=.04, faces='xXyYZ', chip=.5)
    # the great damper wheel hangs on the second gate wall, left of its door: one sees it from the first door, with its four signs,
    # and a line of fire runs from its hub down to the wheel lock that stands in the daylight, and on to the door it opens
    c = np.array((-5.5, 4.5, GATEZ[1] - .95)); R = 2.5; A = np.linspace(0, 2 * math.pi, 25)
    p.tube([c + (R * math.cos(a), R * math.sin(a), 0) for a in A], .17, 6, 'iron'); p.tube([c + (R * .42 * math.cos(a), R * .42 * math.sin(a), 0) for a in A], .09, 5, 'iron')
    for i in range(8): a = i * math.pi / 4 + .39; p.tube([c + (.3 * math.cos(a), .3 * math.sin(a), 0), c + (R * math.cos(a), R * math.sin(a), 0)], .075, 5, 'iron')
    p.tube([c + (0, 0, .34), c + (0, 0, -.3)], [.5, .38], 8, 'iron', cap=True)
    for i in range(4):   # four plates of black glass on the rim, each with its own sign cut in fire: one stroke, two, three, four
        a = i * math.pi / 2; q = c + (R * math.cos(a), R * math.sin(a), -.16); p.cube(q[0] - .5, q[0] + .5, q[1] - .5, q[1] + .5, q[2] - .08, q[2] + .1, 'slag')
        for j in range(i + 1): x = q[0] + (j - i / 2.) * .2; p.strip([(x, q[1] - .3, q[2] - .1), (x, q[1] + .3, q[2] - .1)], (0, 0, -1), .09, 'vein', lift=0.)
    p.strip([c + (0, -.5, -.32), c + (0, -R - .6, -.2), (c[0], .5, c[2] + .28), (c[0], .05, c[2] - .1)], (0, 0, -1), .16, 'vein', lift=0.)
    p.strip([(c[0], .045, c[2]), (-4.4, .045, 27.75), (-2.6, .045, 27.5), (-.8, .045, 27.7), (1., .045, 27.5), (2.3, .045, 27.3), (2.9, .045, 27.1)], (0, 1, 0), .2, 'vein', lift=0.)
    V = [c + (x, y, .3) for y in (-3.2, 3.2) for x in (-3.3, 0., 3.3)] + [c + (0, 0, .3)]; glow([V[k] for k in (0, 1, 4, 3, 2, 5, 6)], [(0, 1, 6), (1, 2, 6), (2, 3, 6), (3, 4, 6), (4, 0, 6)][:0] or [(0, 1, 6), (1, 4, 6), (4, 5, 6), (5, 2, 6), (2, 3, 6), (3, 0, 6)], [0, 0, 0, 0, 0, 0, .42])
    for (a, b, N, s) in (((9., .6, 17.5), (9., 6.4, 19.), (1, 0), 1), ((9., .5, 31.), (9., 6.8, 33.5), (1, 0), 2), ((9., .4, 40.), (9., 5., 41.5), (1, 0), 3), ((-9., 1., 39.), (-9., 6., 41.), (-1, 0), 4)):
        crack(p, hall, a, b, N, 9, .45, .26, face=-1., shards=.45, size=.95, seed=40 + s)
    for i in range(5):
        z = g.uniform(14.8, 43.4)
        if min(abs(z - zg) for zg in GATEZ) < 1.3: continue
        p.rock(8.7 - g.uniform(0, .5), 0., z, g.uniform(.22, .45), squash=.6)
    for z in (17., 33., 41.): p.rock(-8.9, 0., z + g.uniform(-1, 1), g.uniform(.3, .5), 'slag', squash=.45)
    lantern(p, -2.7, 0., 41.9)


# ---------------------------------------------------------------- part 3: the breach room
def breach_part(p):
    g = p.g; ex = math.degrees(math.asin(HW / BRR)); c = BRC
    wall = shell(p, circ_loop(c, BRR, 48, (270 - ex, 270 + ex, 90 - ex, 90 + ex)), 0., 7., 5, 'rock', True, .7, .4, 1.5, ys=(5.,), holes=(door_x(0., c[1] - BRR, 0., 5., 1.6), door_x(0., c[1] + BRR, 0., 5., 1.6)), seed=91)
    dome(p, c, BRR, 7., BRH, seed=92); tunnel(p, -HW, HW, 0., 5., 73., 77.)
    slabs_round(p, c, 1.25, BRR + .35, 0.); slabs(p, -HW, HW, 72.6, 77., 0., lambda x, z: z > 72.8 or math.hypot(x, z - c[1]) > BRR + .3, 'slag')
    sheet(p, grid(-14., 14., 4.), grid(c[1] - 14., c[1] + 17.1, 4.), lambda X, Z: -.085, 'slag', True); sheet(p, grid(-5.5, 5.5, 1.375), grid(c[1] - 5.5, c[1] + 5.5, 1.375), lambda X, Z: -.06, 'vein', True, hole=lambda x, z: math.hypot(x, z - c[1]) > 5.6)
    # the cracked crucible that hangs over the middle and drips
    p.lathe(c[0], c[1], [(.25, 7.4), (1.5, 7.7), (2.15, 8.6), (2.3, 9.9), (2.45, 10.05), (2.2, 10.1), (2.0, 9.), (1.3, 8.1), (.02, 7.95)], 14, 'iron', amt=.03)
    p.lathe(c[0], c[1], [(2.0, 9.55), (.02, 9.6)], 14, 'vein', amt=0); p.tube([(c[0], 7.45, c[1]), (c[0] + .03, 4., c[1]), (c[0], .0, c[1])], [.07, .04, .06], 5, 'vein')
    p.lathe(c[0], c[1], [(1.15, .015), (.02, .03)], 12, 'vein', amt=0)
    for i in range(3):
        a = i * 2.094 + .5; q = (c[0] + 2.3 * math.cos(a), 10., c[1] + 2.3 * math.sin(a)); p.chain(q, (c[0] + 4.6 * math.cos(a), 11.35, c[1] + 4.6 * math.sin(a)), 0., .09)
        p.strip([(c[0] + 2.22 * math.cos(a + 1.), 8.75 + t * 1.2, c[1] + 2.22 * math.sin(a + 1.) + .25 * math.sin(t * 9)) for t in np.linspace(0, 1, 5)], (math.cos(a + 1.), -.2, math.sin(a + 1.)), .14, 'vein', lift=.09)
    for i, a in enumerate((25., 150., 205., 330.)):
        t = math.radians(a); N = (math.cos(t), math.sin(t)); b = (c[0] + BRR * N[0], .4, c[1] + BRR * N[1]); crack(p, wall, b, (b[0] - N[1] * 1.6, 6.8, b[2] + N[0] * 1.6), N, 10, .45, .28, face=-1., shards=.5, size=1.15, seed=60 + i)
    for i in range(11):
        a = g.uniform(0, 6.3)
        if abs(math.cos(a)) < .22: continue
        p.rock(c[0] + (BRR - .25) * math.cos(a), 0., c[1] + (BRR - .25) * math.sin(a), g.uniform(.22, .46), 'rock' if i % 3 else 'slag', squash=.6)
    lantern(p, 1.25, 0., 75.)
    for (t0, t1) in ((35., 75.), (105., 140.), (215., 255.), (285., 320.)): seam(p, wall, *arc(c, BRR, t0, t1), h=3.2, a0=.55)
    pool((c[0], .06, c[1]), 4.4, .5, seed=3)


# ---------------------------------------------------------------- part 4: the guardian's hall and the shrine
def guard_part(p):
    g = p.g; c = GDC; ex = math.degrees(math.asin(HW / GDR))
    wall = shell(p, circ_loop(c, GDR, 56, (270 - ex, 270 + ex, 90 - ex, 90 + ex), zmax=GDBACK), 0., 10., 6, 'rock', True, .75, .4, 1.6, ys=(SHY, 5., 7.5), holes=(door_x(0., c[1] - GDR, 0., 5., 1.6), door_x(0., GDBACK, SHY, 7.5, 1.2)), seed=101)
    dome(p, c, GDR, 10., GDH, nr=8, na=36, seed=102, zmax=GDBACK)
    slabs_round(p, c, 3.25, GDR + .35, 0., zmax=GDBACK + .2)
    sheet(p, grid(-16., 16., 4.), grid(c[1] - 16., GDBACK + .6, 4.), lambda X, Z: -.085, 'slag', True, hole=lambda x, z: math.hypot(x, z - c[1]) < 3.4)
    sheet(p, grid(-7., 7., 1.75), grid(c[1] - 7., c[1] + 7., 1.75), lambda X, Z: -.06, 'vein', True, hole=lambda x, z: math.hypot(x, z - c[1]) > 7.1 or math.hypot(x, z - c[1]) < 3.5)
    # the hearth in the floor: a pit of fire under an iron grate one walks over
    p.lathe(c[0], c[1], [(3.2, .03), (3.05, .03), (3.0, -.3)], 20, 'iron', amt=0); p.lathe(c[0], c[1], [(2.9, -1.55), (2.2, -1.2), (1.2, -.95), (.02, -.85)], 20, 'lava', amt=.05)
    A = np.arange(20) * 2 * math.pi / 20; V = [(c[0] + r * math.cos(a), y, c[1] + r * math.sin(a)) for (r, y) in ((3., -.3), (3.05, -1.3), (2.85, -2.4)) for a in A]
    p.add(V, [(i * 20 + j, i * 20 + (j + 1) % 20, (i + 1) * 20 + (j + 1) % 20, (i + 1) * 20 + j) for i in range(2) for j in range(20)], 'rock', True, out=(c[0], -1.3, c[1]), inv=True)
    p.tube([(0., 7.17, 98.37), (0., 5.3, 97.), (0., 3.1, 95.9), (0., 2.25, 95.25)], [.42, .4, .36, .3], 8, 'iron')
    for x in np.arange(-2.75, 2.8, .5):
        h = math.sqrt(max(0., 9.3 - x * x)); h0 = math.sqrt(max(0., 2.4 - x * x))
        for (za, zb) in (((-h, h),) if h0 <= 0 else ((-h, -h0), (h0, h))): p.cube(c[0] + x - .07, c[0] + x + .07, -.08, .03, c[1] + za, c[1] + zb, 'iron', faces='xXZ')
    for z in (-2.1, 2.1): h = math.sqrt(9.3 - z * z); p.cube(c[0] - h, c[0] + h, -.1, .035, c[1] + z - .1, c[1] + z + .1, 'iron')
    p.lathe(c[0], c[1], [(1.72, -.12), (1.72, .05), (1.5, .05)], 16, 'iron', amt=0)
    # the stair up to the shrine door, with slag run down its sides, and the iron arms that carry the bellows
    for i in range(10):
        z = STAIR[0] + .55 * i; p.block(-3., 3., .3 * i, .3 * (i + 1), z, GDBACK + .05, 'slag', cell=2.6, r=.05, faces='xXyZ', chip=.5)
    for s in (-1, 1):
        p.block(s * 3. - .35, s * 3. + .35, 0., 3.9, GDBACK - 1.2, GDBACK + .1, 'rock', cell=2.4, faces='xXyZ')
        p.tube([(s * 4.7, 8.8, GDBACK + .1), (s * 4.5, 9.6, 104.6), (s * 3.9, 9.6, 103.8)], [.24, .22, .17], 6, 'iron'); p.chain((s * 2.3, 10., 101.2), (s * 2.1, 14.2, 99.6), 0., .1)
        p.strip([(s * (HW + .25), y, GDBACK - .1) for y in np.linspace(SHY + .1, 7.5, 6)], (0, 0, -1), .12, 'vein', lift=.0)
    p.block(-2.4, 2.4, 7.5, 8.5, GDBACK - .5, GDBACK + .1, 'rock', cell=2.4, faces='xXyzZ')
    for s in (-1, 1): p.block(min(s * HW, s * 2.5), max(s * HW, s * 2.5), SHY, 7.5, GDBACK - .4, GDBACK + .1, 'rock', cell=2.4, faces='xXyZ')
    for i, a in enumerate((20., 160., 215., 325., 55., 125.)):
        t = math.radians(a); N = (math.cos(t), math.sin(t)); b = (c[0] + GDR * N[0], .4, min(GDBACK, c[1] + GDR * N[1])); crack(p, wall, b, (b[0] - N[1] * 2., 8.6, b[2] + N[0] * 2.), N, 12, .5, .3, face=-1., shards=.5, size=1.35, seed=80 + i)
    for i in range(13):
        a = g.uniform(0, 6.3)
        if abs(math.cos(a)) < .2 or math.sin(a) > .93: continue
        p.rock(c[0] + (GDR - .25) * math.cos(a), 0., c[1] + (GDR - .25) * math.sin(a), g.uniform(.22, .48), 'rock' if i % 3 else 'slag', squash=.6)
    tunnel(p, -HW, HW, SHY, 7.5, GDBACK, 108.)
    for (t0, t1) in ((22., 56.), (124., 158.), (200., 248.), (292., 340.)): seam(p, wall, *arc(c, GDR, t0, t1), h=3.8, a0=.55)
    pool((c[0], .06, c[1]), 6.2, .5, seed=4)
    # the shrine: a small vaulted room, the pedestal in a crown of ember crystal under a crack of light
    L = rect_loop(*SHR, step=1.25, extra=(('f', -HW), ('f', HW), ('r', SIDE[0]), ('r', SIDE[1])))
    sw = shell(p, L, SHY, SHY + 7.3, 5, 'rock', True, .28, .16, 1.3, ys=(7., 7.5), holes=(door_x(0., SHR[2], SHY, 7.5), door_z(SHR[1], 112.7, 1.7, SHY, 7.)), seed=103)
    sheet(p, grid(-5.6, 5.6, 1.4), grid(107.4, 116.6, 1.5), lambda X, Z: SHY + 5. + 2. * (1 - np.minimum(1, (X / 5.) ** 2)), 'rock', False, amp=.15, seed=104)
    tunnel(p, SIDE[0], SIDE[1], SHY, 7., SHR[1], 7., along='x')
    slabs(p, -5.3, 7., 107., 116.3, SHY, lambda x, z: (abs(x) < 5.3 and z > 107.95) or (abs(x) < HW) or (x > 4.9 and SIDE[0] < z < SIDE[1]), 'slag', depth=1.2, length=(1.1, 2.))
    sheet(p, (-5.6, 7.1), (106.9, 116.6), lambda X, Z: SHY - .085, 'slag', True)
    px, pz = 0., 113.5
    p.lathe(px, pz, [(1.5, SHY), (1.5, SHY + .14), (1.3, SHY + .16)], 10, 'slag', amt=.01, sq=.0); p.lathe(px, pz, [(.62, SHY + .14), (.6, SHY + .3), (.42, SHY + .42), (.36, SHY + .85), (.5, SHY + 1.0), (.56, SHY + 1.1), (.02, SHY + 1.1)], 8, 'rock', amt=.012, sq=.4)
    for i in range(4): a = i * math.pi / 2 + .78; p.tube([(px + .5 * math.cos(a), SHY + 1.05, pz + .5 * math.sin(a)), (px + .62 * math.cos(a), SHY + 1.4, pz + .62 * math.sin(a)), (px + .34 * math.cos(a), SHY + 1.72, pz + .34 * math.sin(a))], [.06, .05, .02], 5, 'iron')
    for i, a in enumerate((-.42, .42, 1.2, 1.94, 2.72, 3.56)):   # six growths of ember crystal stand round the pedestal, open to the door
        cluster(p, (px + 2.05 * math.cos(a), SHY - .05, pz + 2.05 * math.sin(a)), (.3 * math.cos(a), 1, .3 * math.sin(a)), 1.45 + .55 * ((i * 3) % 4) / 3., 5 + i % 3, 90 + i)
    seam(p, sw, *line((-4.4, 116.), (4.4, 116.), (0, 1), .8), h=2.6, a0=.5); pool((px, SHY + .06, pz), 2.6, .45, seed=5)
    p.strip([(.3 * math.sin(z * 2.), SHY + 6.95, z) for z in np.linspace(110.4, 115.6, 9)], (0, -1, 0), .28, 'vein', lift=.12)
    crack(p, sw, (-5., SHY + .4, 110.), (-5., SHY + 4.6, 111.4), (-1, 0), 7, .3, .2, face=-1., shards=.4, size=.5, seed=95, tufts=1); crack(p, sw, (-2., SHY + .4, 116.), (-3., SHY + 4.6, 116.), (0, 1), 7, .3, .2, face=-1., shards=.4, size=.5, seed=96, tufts=1)
    for (x, z) in ((-4.5, 108.6), (4.4, 115.4), (-4.4, 115.3)): p.rock(x, SHY, z, g.uniform(.25, .4), squash=.6)


# ---------------------------------------------------------------- the bellows, the door and the far shape
def bellows_part(p):
    """the great bellows: made round its own middle, back plate on the wall (z 0), nose towards the hall (z -6.2)"""
    def turned(prof, seg, slot, wob=0.):
        A = np.arange(seg) * 2 * math.pi / seg; V = []
        for (z, r) in prof:
            for a in A: V.append((r * math.cos(a) * (1 + wob * math.sin(a * 3 + z)), r * math.sin(a) * .5, z))
        F = [(i * seg + j, i * seg + (j + 1) % seg, (i + 1) * seg + (j + 1) % seg, (i + 1) * seg + j) for i in range(len(prof) - 1) for j in range(seg)]
        p.add(V, F, slot, True, out=(0, 0, (prof[0][0] + prof[-1][0]) / 2))
    ribs = []
    for i in range(9): z = -.55 - i * .6; ribs += [(z, 3.7 - i * .14), (z - .3, 2.9 - i * .12)]
    turned(ribs + [(-5.95, 2.5)], 18, 'rock', .02)
    turned([(.0, 3.95), (-.14, 4.0), (-.5, 4.0), (-.56, 3.6)], 18, 'iron'); turned([(-5.9, 2.6), (-6.0, 2.75), (-6.3, 2.75), (-6.36, 1.9), (-7.3, .8), (-8.8, .55), (-8.86, .4)], 14, 'iron')
    V = [(0, 0, 0)] + [(3.95 * math.cos(a), 3.95 * math.sin(a) * .5, 0.) for a in np.arange(18) * 2 * math.pi / 18]; p.add(V, [(0, 1 + i, 1 + (i + 1) % 18) for i in range(18)], 'iron', False, out=(0, 0, -5))
    for i in range(1, 9, 2): z = -.55 - i * .6; turned([(z + .07, 3.76 - i * .14), (z, 3.84 - i * .14), (z - .07, 3.76 - i * .14)], 18, 'iron')


def door_part(p):
    """one plug of black slag, 3.4 wide, 4.5 high and 0.9 thick, standing on its own middle bottom"""
    X = grid(-HW, HW, .68); Y = grid(0., 4.5, .75)
    for s in (-1, 1):
        V = []
        for x in X:
            for y in Y: V.append((x, y, s * (.3 + .13 * math.sin(x * 2.3 + y * .7) + .1 * math.cos(y * 2.1 - x) + .12 * (1 - (x / HW) ** 2))))
        ny = len(Y); p.add(V, [(i * ny + j, (i + 1) * ny + j, (i + 1) * ny + j + 1, i * ny + j + 1) for i in range(len(X) - 1) for j in range(ny - 1)], 'slag', True, out=(0, 2.2, -s * 5))
    p.cube(-HW, HW, 4.38, 4.5, -.3, .3, 'slag', faces='Y')
    for i in range(4):
        x = -1.35 + i * .9 + p.g.uniform(-.1, .1); s = 1 if i % 2 else -1; L = p.g.uniform(1.4, 3.6); p.tube([(x, 4.45, s * .32), (x, 4.2, s * .5), (x + p.g.uniform(-.08, .08), 4.4 - L * .6, s * .52), (x, 4.4 - L, s * .44)], [.2, .19, .13, .04], 6, 'slag', cap=True)
    for i in range(2): p.rock(p.g.uniform(-1.5, 1.5), 0., (-1) ** i * .45, p.g.uniform(.2, .34), 'slag', squash=.5)


def fire_part(p):
    """a tuft of flame grown as crystal: blades with sharp edges that lean out and turn back. One metre round its foot, 2.7 m high,
    standing on its own middle; the game turns it slowly and lets it breathe"""
    g = np.random.default_rng(41); k = p.k
    def blade(x, z, h, w, lean, turn):
        n = 5; a = math.atan2(z, x) if (x or z) else turn; out = np.array([math.cos(a), 0, math.sin(a)]); sd = np.array([-out[2], 0, out[0]]); V = []; W = []; C = []
        for i in range(n + 1):
            t = i / n; c = np.array([x, 0., z]) + out * lean * h * (math.sin(t * math.pi) * .55 - t * .3) + sd * .15 * h * math.sin(t * 5. + turn) + np.array([0, h * t, 0]); C.append(c)
            if i == n: V.append(c); W.append(1.); break
            sc = min(.6 + 1.33 * t, 1.) * (1 - t) ** .6; an = turn + t * 1.4; u = math.cos(an) * out + math.sin(an) * sd; v = -math.sin(an) * out + math.cos(an) * sd
            V += [c + u * w * sc, c + v * w * .4 * sc, c - u * w * sc, c - v * w * .4 * sc]; W += [.75 + .25 * t] * 4
        F = []; R = []
        for i in range(n - 1):
            for j in range(4): F += [(i * 4 + j, i * 4 + (j + 1) % 4, (i + 1) * 4 + (j + 1) % 4), (i * 4 + j, (i + 1) * 4 + (j + 1) % 4, (i + 1) * 4 + j)]; R += [(C[i] + C[i + 1]) / 2] * 2
        for j in range(4): F.append(((n - 1) * 4 + j, (n - 1) * 4 + (j + 1) % 4, n * 4)); R.append((C[n - 1] + C[n]) / 2)
        V = B(np.array(V)); F = np.array(F); R = B(np.array(R)); nn = np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]]); bad = (nn * (V[F].mean(1) - R)).sum(1) < 0; F[bad] = F[bad][:, ::-1]
        k.add(V, F, g.random(), False, 'crystal', free=np.array(W))
    blade(0., 0., 2.7, .34, 0., .4)
    for i in range(5): a = i * 1.257 + .3; blade(.4 * math.cos(a), .4 * math.sin(a), g.uniform(1.45, 2.2), .29, .36, a * 2.)
    for i in range(6): a = i * 1.047 + .9; blade(.8 * math.cos(a), .8 * math.sin(a), g.uniform(.7, 1.25), .22, .5, a * 3.)


def inside_part(p):
    hall_part(p); breach_part(p); guard_part(p)


def far_part(p):
    global FARMODE
    FARMODE = True; rock_part(p, True); FARMODE = False


# ---------------------------------------------------------------- baking and writing
def light_field(P):
    L = np.full(len(P), .6)   # by day the rooms must be read without the hero's own light
    for (x, y, z, r, s) in FIRES: L += s / (1 + (((P - (x, y, z)) ** 2).sum(1)) / (r * r))
    return np.clip(L, 0, 1)


def make(name, fn, out, seed, ao=2.2, samples=8, light=None, bake=True, keep=True, soot=False):
    k = kitlib.Kit(seed, 0); fn(Part(k)); V, T, rnd, smo, sl, uv, pc = k.arrays(); fr = np.concatenate(k.fr)
    e = np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]]); ok = np.linalg.norm(e, axis=1) > 1e-9; T, smo, sl, pc = T[ok], smo[ok], sl[ok], pc[ok]
    N, _ = kitlib._corner(V, T, smo)
    if bake and not FAST: AO, wear = kitlib.bake(V, T, N, ao, samples, True, pc)
    else: AO = np.full((len(T), 3), .85); wear = np.full((len(T), 3), .5)
    if light is not None: AO = AO * light(V[T].reshape(-1, 3)[:, [0, 2, 1]]).reshape(-1, 3)
    C = np.ones((len(T), 3, 4)); C[..., 0] = AO; C[..., 1] = wear; C[..., 2] = rnd[T]; C[..., 3] = fr[T]
    if 'wash' in k.slots: C[sl == k.slots.index('wash'), :, :3] = 1.   # painted light: white, its strength in the fourth number
    if soot and 'rock' in k.slots:
        if 'char' not in k.slots: k.slots.append('char')
        c = B(V[T].mean(1)); n = fbm(c * .11 + 3.3, 1., 3, 5); burnt = np.where(c[:, 2] < 14.8, c[:, 1] + 7. * n > 33., (c[:, 1] + 2.4 * n > 11.4) & (c[:, 2] < 108.))
        sl = np.where(burnt & (sl == k.slots.index('rock')), k.slots.index('char'), sl)
    res = [(V, T, N, C, sl, k.slots, uv)]; kb = save(name, out, res) if keep else 0
    print('KIT', name, 'tris', len(T), 'kb', kb, 'slots', [(x, int((sl == i).sum())) for i, x in enumerate(k.slots)], 'lo', B(V.min(0)).round(1), 'hi', B(V.max(0)).round(1), flush=True); return res
def save(name, out, res):
    if out == '-': return 0
    os.makedirs(out, exist_ok=True); path = os.path.join(out, name + '.bytes'); kitlib.write(path, res); kb = os.path.getsize(path) // 1024
    assert kb < 1000, (name, kb); return kb
def pick(name, out, sources, slots):
    """one file out of the faces of several made parts that wear the named surfaces: so each surface of the place is drawn once"""
    Vs = []; Ts = []; Ns = []; Cs = []; Ss = []; Us = []; n = 0; names = [x for x in slots if any(x in r[0][5] and (r[0][4] == r[0][5].index(x)).any() for r in sources)]
    for r in sources:
        V, T, N, C, sl, nm, uv = r[0]; N = N.reshape(len(T), 3, 3)
        for i, x in enumerate(names):
            if x not in nm: continue
            m = sl == nm.index(x); Ts.append(T[m] + n); Ns.append(N[m]); Cs.append(C[m]); Ss.append(np.full(int(m.sum()), i))
        Vs.append(V); Us.append(uv); n += len(V)
    res = [(np.concatenate(Vs), np.concatenate(Ts), np.concatenate(Ns), np.concatenate(Cs), np.concatenate(Ss), names, np.concatenate(Us))]
    print('FILE', name, 'tris', len(res[0][1]), 'kb', save(name, out, res), 'slots', names, flush=True); return res


# ---------------------------------------------------------------- the table the game reads
def f(v): return ('%.4f' % v).rstrip('0').rstrip('.') + 'f'
def emit(path, tris):
    o = ['// Made by tools/look/blender/place_kiln.py. Do not change it by hand: change the script and run it again.', 'using UnityEngine;', '', 'namespace NeonSyndicate', '{',
         '    /// <summary>The numbers of the Cinderthroat Kiln in its own frame: origin at the gate sill, x across, y up, z goes in, metres.</summary>', '    public static partial class PlaceKilnPlan', '    {',
         '        /// <summary>Numbers kept for each solid box: middle (3), size (3), turn about the upright axis, tilt about its own x axis.</summary>', '        public const int SolidStride = 8;',
         '        public const float DoorHalf = %s, ThroatHigh = %s, HallHigh = %s, BreachRadius = %s, BreachHigh = %s, GuardianRadius = %s, GuardianHigh = %s, ShrineFloor = %s, MouthHigh = %s, RightLedge = %s;' % tuple(f(v) for v in (HW, THROAT_H, HALL_H, BRR, BRH, GDR, GDH, SHY, TOP, RLEDGE[3])),
         '        public const float BellowsTilt = %s;' % f(BELLOWS_TILT),
         '        public static readonly float[] Ledges = { %s };' % ', '.join(f(v) for v in LEDGE), '        public static readonly float[] TierFace = { %s };' % ', '.join(f(v) for v in TIERZ),
         '        public static readonly float[] GateWalls = { %s };' % ', '.join(f(v) for v in GATEZ),
         '        /// <summary>Triangles of the near parts as they were made, and of the far shape; what the near place draws (one for each surface of each mesh and each kind of particle).</summary>', '        public const int NearTriangles = %d, FarTriangles = %d, NearDraws = %d;' % tris]
    for n, x, y, z in POINTS: o.append('        public static readonly Vector3 %s = new Vector3(%s, %s, %s);' % (n, f(x), f(y), f(z)))
    o += ['        /// <summary>Every solid box of the place (%d).</summary>' % len(SOL), '        public static readonly float[] SolidData =', '        {']
    for s in SOL: o.append('            ' + ', '.join(f(v) for v in s[1:]) + ',   // ' + s[0])
    o += ['        };', '        /// <summary>The five doors (gate, wheel, breach, guardian, shrine): middle (3) and size (3) when shut.</summary>', '        public static readonly float[] DoorData =', '        {']
    for d in DOORS: o.append('            ' + ', '.join(f(v) for v in d) + ',')
    o += ['        };', '        /// <summary>Lights: place (3), range, strength, 1 when it throws shadows.</summary>', '        public static readonly float[] LightData =', '        {']
    for d in LIGHTS: o.append('            ' + ', '.join(f(v) for v in d) + ',')
    o += ['        };', '        /// <summary>Where he wakes: before the gate, at the end of the wheel hall, before the guardian door.</summary>', '        public static readonly float[] LampData = { %s };' % ', '.join(f(v) for l in LAMPS for v in l),
          '        /// <summary>The way of the plan: place (3) and how he gets there (0 walk, 1 climb, 2 wall run, 3 drop, 4 through a door).</summary>', '        public static readonly float[] RouteData =', '        {']
    for r in ROUTE: o.append('            ' + ', '.join(f(v) for v in r) + ',')
    o += ['        };', '        /// <summary>The objects of the place in its own frame; the ids never change.</summary>', '        public static ObjSpot[] Objects()', '        {', '            return new[]', '            {']
    for k, fam, x, y, z, yaw, i, link in OBJ: o.append('                new ObjSpot { Kind = ObjKind.%s, Family = WarFamily.%s, At = new Vector3(%s, %s, %s), Yaw = %s, Id = %d, Link = %d },' % (k, fam, f(x), f(y), f(z), f(yaw), i, link))
    o += ['            };', '        }', '    }', '}', '']
    open(path, 'w', encoding='ascii', newline='\n').write('\n'.join(o)); print('DATA', path, 'solids', len(SOL), flush=True)


# ---------------------------------------------------------------- one-sided faces, checked by numbers
VIEWS = {  # the eight views of the game's own capture: eye, target, field of view
    '0far': ((30, 26, -210), (0, 24, 40), 50), '1near': ((20, 6, -70), (0, 14, 20), 50), '2gate': ((0, 1.8, -17), (0, 4.5, 4), 68), '3throat': ((0, 1.8, 5), (0, 2.6, 20), 68),
    '4wheel': ((2, 1.8, 21), (-2, 3, 40), 68), '5breach': ((3, 1.8, 48), (-1, 4, 64), 68), '6guard': ((4, 1.8, 79), (-1, 6, 98), 68), '7shrine': ((2, 5.6, 107), (0, 4.9, 113.5), 68)}
INSIDE = ('3throat', '4wheel', '5breach', '6guard', '7shrine')


EYES = {}
static_names = ('rock', 'hall', 'breach', 'guard')


def faces_check(static):
    """The game draws one side of a face. From each view rays go out through the picture; a ray that meets the back of a face first
    (with no right side of the stone close behind it) would look through the stone in the game, and inside a room a ray that
    meets nothing is a hole. Both are counted."""
    from mathutils.bvhtree import BVHTree; from mathutils import Vector
    Vs = []; Ts = []; n = 0
    for r in static: V, T = r[0][0], r[0][1]; Vs.append(V); Ts.append(T + n); n += len(V)
    V = np.concatenate(Vs); T = np.concatenate(Ts); tree = BVHTree.FromPolygons(V.tolist(), T.tolist()); worst = 0.
    nrm = np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]]); what = np.concatenate([np.array(['%s %s' % (static_names[i], r[0][5][k]) for k in r[0][4]]) for i, r in enumerate(static)])
    BV = []; BF = []
    for b in SOL:
        ya, ti = math.radians(b[7]), math.radians(b[8]); n = len(BV)
        for sx in (-.5, .5):
            for sy in (-.5, .5):
                for sz in (-.5, .5):
                    x, y, z = sx * b[4], sy * b[5], sz * b[6]; y, z = y * math.cos(ti) - z * math.sin(ti), y * math.sin(ti) + z * math.cos(ti); BV.append(tuple(B((b[1] + x * math.cos(ya) + z * math.sin(ya), b[2] + y, b[3] - x * math.sin(ya) + z * math.cos(ya)))))
        BF += [(n, n + 1, n + 3, n + 2), (n + 4, n + 6, n + 7, n + 5), (n, n + 4, n + 5, n + 1), (n + 2, n + 3, n + 7, n + 6), (n, n + 2, n + 6, n + 4), (n + 1, n + 5, n + 7, n + 3)]
    boxes = BVHTree.FromPolygons(BV, BF)
    for name, (eye, look, fov) in VIEWS.items():
        if name in INSIDE:
            a = np.array(look, float); d = np.array(eye, float) - a; L = np.linalg.norm(d); h = boxes.ray_cast(Vector(B(a)), Vector(B(d / L)), L)
            if h[0] is not None: eye = tuple(a + d / L * max(h[3] - .3, .2)); print('FACES %s: the eye is pushed to %s' % (name, np.round(eye, 2)), flush=True)
            EYES[name] = eye
        seen = {}
        e = B(np.array(eye, float)); f = B(np.array(look, float)) - e; f /= np.linalg.norm(f); r = np.cross(f, (0, 0, 1.)); r /= np.linalg.norm(r); u = np.cross(r, f); t = math.tan(math.radians(fov) / 2); back = miss = tot = 0
        for iy in range(36):
            for ix in range(64):
                d = f + r * ((ix + .5) / 32 - 1) * t * 16 / 9 + u * ((iy + .5) / 18 - 1) * t; d /= np.linalg.norm(d); h = tree.ray_cast(Vector(e), Vector(d)); tot += 1
                if h[0] is None: miss += 1; continue
                if float(np.dot(nrm[h[2]], d)) <= 0: continue
                # the back of a face: the game does not draw it. That is no fault where the right side of the stone lies close behind it (two walls that run through each other)
                q = Vector(h[0]); gone = 0.; ok = False
                for _ in range(8):
                    h2 = tree.ray_cast(q + Vector(d) * 2e-3, Vector(d), 1.2 - gone)
                    if h2[0] is None: break
                    if float(np.dot(nrm[h2[2]], d)) <= 0: ok = True; break
                    gone += h2[3] + 2e-3; q = Vector(h2[0])
                if not ok: back += 1; kx = what[h[2]] + ' at ' + str(np.round(B(np.array(h[0])), 2)) + ' faces ' + str(np.round(B(nrm[h[2]] / (np.linalg.norm(nrm[h[2]]) + 1e-12)), 1)); seen[kx] = seen.get(kx, 0) + 1
        bad = back + (miss if name in INSIDE else 0); worst = max(worst, bad / tot)
        print('FACES %-8s back %5.2f%%  nothing %5.2f%%' % (name, 100 * back / tot, 100 * miss / tot), sorted(seen.items(), key=lambda x: -x[1])[:6], flush=True)
    print('FACES worst %.2f%%' % (100 * worst), flush=True); return worst


# ---------------------------------------------------------------- pictures
COL = {'rock': (.62, .21, .10), 'in': (.36, .27, .22), 'char': (.085, .06, .052), 'slag': (.05, .042, .038), 'iron': (.07, .06, .055)}
EMBER, GOLD, DAY, LAMP = (1., .30, .035), (1., .70, .22), (1., .92, .76), (1., .60, .32)
EYE = 3.5   # how far the eye opens at night in the game


def material(name, col, glow=None, power=0., rough=.7, metal=0., shade=True, alpha=1., bump=0., soft=False, cull=False):
    m = bpy.data.materials.new(name); m.use_nodes = True; nt = m.node_tree; b = nt.nodes['Principled BSDF']
    b.inputs['Base Color'].default_value = (*col, 1); b.inputs['Roughness'].default_value = rough; b.inputs['Metallic'].default_value = metal
    if shade:   # the baked shade, as the game's stone shader reads it
        a = nt.nodes.new('ShaderNodeAttribute'); a.attribute_name = 'Col'; a.attribute_type = 'GEOMETRY'; s = nt.nodes.new('ShaderNodeSeparateColor'); nt.links.new(a.outputs['Color'], s.inputs[0])
        r = nt.nodes.new('ShaderNodeMapRange'); r.inputs['From Min'].default_value = 0; r.inputs['From Max'].default_value = 1; r.inputs['To Min'].default_value = .36; r.inputs['To Max'].default_value = 1.; nt.links.new(s.outputs[0], r.inputs['Value'])
        mx = nt.nodes.new('ShaderNodeMixRGB'); mx.blend_type = 'MULTIPLY'; mx.inputs[0].default_value = 1.; mx.inputs[1].default_value = (*col, 1); nt.links.new(r.outputs[0], mx.inputs[2]); nt.links.new(mx.outputs[0], b.inputs['Base Color'])
        tc = nt.nodes.new('ShaderNodeTexCoord'); nz = nt.nodes.new('ShaderNodeTexNoise'); nz.inputs['Scale'].default_value = .55; nz.inputs['Detail'].default_value = 7.; nz.inputs['Roughness'].default_value = .62; nt.links.new(tc.outputs['Object'], nz.inputs['Vector'])
        if bump:
            bp = nt.nodes.new('ShaderNodeBump'); bp.inputs['Strength'].default_value = bump; bp.inputs['Distance'].default_value = .5; nt.links.new(nz.outputs[0], bp.inputs['Height']); nt.links.new(bp.outputs[0], b.inputs['Normal'])
            m2 = nt.nodes.new('ShaderNodeMapRange'); m2.inputs['From Min'].default_value = .3; m2.inputs['From Max'].default_value = .7; m2.inputs['To Min'].default_value = .62; m2.inputs['To Max'].default_value = 1.12; nt.links.new(nz.outputs[0], m2.inputs['Value'])
            m3 = nt.nodes.new('ShaderNodeMath'); m3.operation = 'MULTIPLY'; nt.links.new(r.outputs[0], m3.inputs[0]); nt.links.new(m2.outputs[0], m3.inputs[1]); nt.links.new(m3.outputs[0], mx.inputs[2])
    if glow is not None: b.inputs['Emission Color'].default_value = (*glow, 1); b.inputs['Emission Strength'].default_value = power
    if alpha < 1: b.inputs['Alpha'].default_value = alpha; m.surface_render_method = 'BLENDED'
    m.use_backface_culling = cull   # the game draws one side of a face only
    if soft:   # a soft card: only smoke may be one
        tc = nt.nodes.new('ShaderNodeTexCoord'); g = nt.nodes.new('ShaderNodeTexGradient'); g.gradient_type = 'SPHERICAL'; mp = nt.nodes.new('ShaderNodeMapping'); mp.inputs['Location'].default_value = (-1, -1, 0); mp.inputs['Scale'].default_value = (2, 2, 0)
        nt.links.new(tc.outputs['UV'], mp.inputs['Vector']); nt.links.new(mp.outputs[0], g.inputs['Vector']); pw = nt.nodes.new('ShaderNodeMath'); pw.operation = 'POWER'; pw.inputs[1].default_value = 1.6; nt.links.new(g.outputs['Fac'], pw.inputs[0])
        ml = nt.nodes.new('ShaderNodeMath'); ml.operation = 'MULTIPLY'; ml.inputs[1].default_value = alpha; nt.links.new(pw.outputs[0], ml.inputs[0]); nt.links.new(ml.outputs[0], b.inputs['Alpha'])
    return m


def cracked(name, col, fire, power, scale, width, rough, edge=0., base=0., heart=0.):
    """a dark body with light only in its cracks, on its edges and low in its heart: the coals and the ember crystal as the game's shaders draw them"""
    m = material(name, col, rough=rough, shade=False, cull=True); nt = m.node_tree; b = nt.nodes['Principled BSDF']; tc = nt.nodes.new('ShaderNodeTexCoord')
    v = nt.nodes.new('ShaderNodeTexVoronoi'); v.feature = 'DISTANCE_TO_EDGE'; v.inputs['Scale'].default_value = scale; nt.links.new(tc.outputs['Object'], v.inputs['Vector'])
    r = nt.nodes.new('ShaderNodeMapRange'); r.inputs['From Min'].default_value = 0.; r.inputs['From Max'].default_value = width; r.inputs['To Min'].default_value = 1.; r.inputs['To Max'].default_value = 0.; nt.links.new(v.outputs['Distance'], r.inputs['Value'])
    last = r.outputs[0]
    if edge or heart:
        a = nt.nodes.new('ShaderNodeAttribute'); a.attribute_name = 'Col'; a.attribute_type = 'GEOMETRY'; sp = nt.nodes.new('ShaderNodeSeparateColor'); nt.links.new(a.outputs['Color'], sp.inputs[0])
        pw = nt.nodes.new('ShaderNodeMath'); pw.operation = 'POWER'; pw.inputs[1].default_value = 3.; nt.links.new(sp.outputs[1], pw.inputs[0]); ad = nt.nodes.new('ShaderNodeMath'); ad.operation = 'MULTIPLY_ADD'; ad.inputs[1].default_value = edge
        nt.links.new(pw.outputs[0], ad.inputs[0]); nt.links.new(last, ad.inputs[2]); last = ad.outputs[0]
        h = nt.nodes.new('ShaderNodeMapRange'); h.inputs['From Min'].default_value = .75; h.inputs['From Max'].default_value = .95; h.inputs['To Min'].default_value = 1.; h.inputs['To Max'].default_value = 0.; nt.links.new(a.outputs['Alpha'], h.inputs['Value'])
        h2 = nt.nodes.new('ShaderNodeMath'); h2.operation = 'POWER'; h2.inputs[1].default_value = 2.; nt.links.new(h.outputs[0], h2.inputs[0]); a2 = nt.nodes.new('ShaderNodeMath'); a2.operation = 'MULTIPLY_ADD'; a2.inputs[1].default_value = heart
        nt.links.new(h2.outputs[0], a2.inputs[0]); nt.links.new(last, a2.inputs[2]); last = a2.outputs[0]
    ml = nt.nodes.new('ShaderNodeMath'); ml.operation = 'MULTIPLY_ADD'; ml.inputs[1].default_value = power; ml.inputs[2].default_value = base; nt.links.new(last, ml.inputs[0])
    b.inputs['Emission Color'].default_value = (*fire, 1); nt.links.new(ml.outputs[0], b.inputs['Emission Strength']); return m


def wash_mat(fire, k, day):
    """light painted on stone and the shafts of daylight: laid over the picture, as strong as the fourth number of the corner says"""
    m = bpy.data.materials.new('wash'); m.use_nodes = True; nt = m.node_tree; b = nt.nodes['Principled BSDF']; b.inputs['Base Color'].default_value = (0, 0, 0, 1); b.inputs['Roughness'].default_value = 1.; m.surface_render_method = 'BLENDED'
    a = nt.nodes.new('ShaderNodeAttribute'); a.attribute_name = 'Col'; a.attribute_type = 'GEOMETRY'; uv = nt.nodes.new('ShaderNodeUVMap'); sx = nt.nodes.new('ShaderNodeSeparateXYZ'); nt.links.new(uv.outputs[0], sx.inputs[0])
    gt = nt.nodes.new('ShaderNodeMath'); gt.operation = 'GREATER_THAN'; gt.inputs[1].default_value = .5; nt.links.new(sx.outputs[0], gt.inputs[0])
    mx = nt.nodes.new('ShaderNodeMixRGB'); mx.inputs[1].default_value = (*[c * 1.9 * k for c in fire], 1); mx.inputs[2].default_value = (*[c * 1.5 for c in DAY], 1); nt.links.new(gt.outputs[0], mx.inputs[0])
    nt.links.new(mx.outputs[0], b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = 1.
    am = nt.nodes.new('ShaderNodeMapRange'); am.inputs['To Min'].default_value = 1.; am.inputs['To Max'].default_value = day; nt.links.new(gt.outputs[0], am.inputs['Value'])
    ml = nt.nodes.new('ShaderNodeMath'); ml.operation = 'MULTIPLY'; nt.links.new(a.outputs['Alpha'], ml.inputs[0]); nt.links.new(am.outputs[0], ml.inputs[1]); nt.links.new(ml.outputs[0], b.inputs['Alpha']); return m


def put(name, res, mats, loc=(0, 0, 0), scale=(1, 1, 1)):
    V, T, N, C, sl, names, uv = res[0]; me = bpy.data.meshes.new(name); me.from_pydata(V.tolist(), [], T.tolist()); me.update()
    for n in names: me.materials.append(mats[n])
    me.polygons.foreach_set('material_index', sl.astype(np.int32)); a = me.color_attributes.new('Col', 'FLOAT_COLOR', 'CORNER'); a.data.foreach_set('color', C.reshape(-1, 4).astype(np.float32).ravel())
    me.uv_layers.new(name='UVMap').data.foreach_set('uv', uv[T.reshape(-1)].astype(np.float32).ravel())
    me.normals_split_custom_set(N.reshape(-1, 3).tolist()); o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); o.location = B(loc); o.scale = B(scale); return o


def simple(name, V, F, mat, uv=False):
    me = bpy.data.meshes.new(name); me.from_pydata([tuple(B(v)) for v in V], [], F); me.materials.append(mat)
    if uv: me.uv_layers.new(name='UVMap').data.foreach_set('uv', [0, 0, 1, 0, 1, 1, 0, 1] * len(F))
    o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); return o
def cuboid(name, lo, hi, mat):
    V = [(x, y, z) for x in (lo[0], hi[0]) for y in (lo[1], hi[1]) for z in (lo[2], hi[2])]; return simple(name, V, [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)], mat)


def stand_ins(done):
    """plain shapes where the objects of the game will stand, so the pictures show them"""
    glass = material('glassdoor', (.10, .03, .01), (1., .3, .04), .25, rough=.06, shade=False, alpha=.85); dark = material('dark', (.05, .05, .055), rough=.5, shade=False)
    for k, fam, x, y, z, yaw, i, link in OBJ:
        if k == 'GlassDoor' and not done: cuboid('glass', (x - HW, y, z - .2), (x + HW, y + 5., z + .2), glass)
        elif k == 'ColdBrazier': cuboid('b', (x - .12, y, z - .12), (x + .12, y + .9, z + .12), dark); cuboid('b', (x - .45, y + .9, z - .45), (x + .45, y + 1.15, z + .45), dark)
        elif k == 'WheelLock': cuboid('w', (x - .35, y, z - .35), (x + .35, y + 1.5, z + .35), material('lock', (.05, .03, .09), (.45, .12, 1.) if fam == 'Void' else (.6, .85, 1.), 1.5, shade=False))
        elif k == 'Stele': cuboid('s', (x - .5, y, z - .16), (x + .5, y + 2.1, z + .16), dark)
        elif k == 'EchoChest': cuboid('c', (x - .35, y, z - .55), (x + .35, y + .6, z + .55), material('chest', (.3, .2, .08), rough=.4, metal=.6, shade=False))
        elif k == 'Node': cuboid('n', (x - .3, y, z - .3), (x + .3, y + .9, z + .3), material('node', (.34, .03, .02), EMBER, 1.2, shade=False))


def pictures(parts, folder, tag, want, done=0):
    sc = bpy.context.scene; from mathutils import Vector
    try: sc.render.engine = 'BLENDER_EEVEE'
    except Exception: sc.render.engine = 'BLENDER_EEVEE_NEXT'
    sc.eevee.taa_render_samples = 20; sc.eevee.shadow_pool_size = '1024'; sc.view_settings.view_transform = 'AgX'; sc.view_settings.look = 'AgX - Medium High Contrast'
    try: sc.eevee.use_raytracing = False   # the game has no light that bounces: its sky light reaches every face alike
    except Exception: pass
    sc.render.resolution_x = 1440; sc.render.resolution_y = 810; P = dict(POINTS_D)
    for w in want:
        v, when = w.rsplit('_', 1); cam_at, target, fov = VIEWS[v]; cam_at = EYES.get(v, cam_at); night = when == 'night'; inside = v in INSIDE; far = v == '0far'
        for o in list(sc.objects): bpy.data.objects.remove(o)
        fire = GOLD if done else EMBER; eye = EYE if night else 1.; sc.view_settings.exposure = math.log2(eye)
        mats = {'rock': material('rock', COL['rock'], rough=.85, bump=.55, cull=True), 'char': material('char', COL['char'], rough=.7, bump=.55, cull=True), 'slag': material('slag', COL['slag'], rough=.22, cull=True),
                'iron': material('iron', COL['iron'], rough=.4, metal=.8, cull=True), 'vein': material('vein', (.25, .05, .01), fire, 1.5, rough=.3, shade=False, cull=True),
                'lava': cracked('lava', (.03, .02, .018), fire, 5., 2.3, .10, .6, base=.05), 'crystal': cracked('crystal', (.085, .01, .007), (1., .42, .08), 2.4 * eye ** -.45, 1.7, .018, .07, heart=.5, base=.015),
                'wash': wash_mat(fire, eye ** -.75, 0. if night else 1.)}
        mi = dict(mats); mi['rock'] = material('rock inside', COL['in'], rough=.85, bump=.55, cull=True)
        if far: put('far', parts['far'], mats)
        else:
            put('rock', parts['f_rock'], mats); put('glow', parts['glow'], mats).visible_shadow = False
            for n in ('f_hall', 'f_guard'): put(n, parts[n], mi)
            for n in ('f_dress', 'f_ember'): put(n, parts[n], mi).visible_shadow = False
            bell = dict(mi); bell['rock'] = material('hide', (.13, .07, .045), rough=.8, cull=True)
            o = put('bellows', parts['bellows'], bell, P['BellowsAt']); o.rotation_euler = (math.radians(BELLOWS_TILT), 0, 0); o.visible_shadow = False
            for i, d in enumerate(DOORS):
                sink = -(d[4] + .3) if (done and i in (0, 4)) or (i == 3 and v == '7shrine') else 0.; o = put('door', parts['door'], mi, (d[0], d[1] - d[4] / 2 + sink, d[2]), (1, d[4] / 4.5, 1))
                if i == 4: o.rotation_euler = (0, 0, math.radians(90))
            # the hearth fire: two tufts of flame crystal that turn against each other; the sheaf of the shrine hangs point down
            tuft = {'crystal': cracked('flame', (.2, .035, .008), (1., .40, .06), 1.5 * eye ** -.45, 2.6, .03, .06, edge=.55, heart=.6, base=.02)}
            o = put('fire', parts['fire'], tuft, P['FireAt'], (1.7, 1.75, 1.7)); o.visible_shadow = False; o = put('fire', parts['fire'], tuft, P['FireAt'], (1.15, 2.3, 1.15)); o.rotation_euler = (0, 0, 2.1); o.visible_shadow = False
            o = put('sheaf', parts['fire'], tuft, P['SheafAt'], (.5, 1.5, .5)); o.rotation_euler = (math.pi, 0, .7); o.visible_shadow = False
            stand_ins(done)
        # the land, the sky, the sun
        simple('land', [(-900, -4.5, -900), (900, -4.5, -900), (900, -4.5, 900), (-900, -4.5, 900)], [(0, 1, 2, 3)], material('land', (.42, .22, .13), rough=.95, shade=False))
        wd = bpy.data.worlds.new('w'); sc.world = wd; wd.use_nodes = True; bg = wd.node_tree.nodes['Background']
        bg.inputs['Color'].default_value = (.012, .016, .04, 1) if night else (.30, .46, .80, 1); bg.inputs['Strength'].default_value = (.5 if night else .9) * (.25 if inside else 1.)   # indoors a quarter of the sky light
        sun = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN')); sc.collection.objects.link(sun); sun.data.energy = .03 if night else 5.5; sun.data.color = (.6, .7, 1.) if night else (1., .93, .82)
        sun.rotation_euler = (math.radians(55), 0, math.radians(-150 if not night else 40)); sun.data.angle = .03
        for (x, y, z, rng, st, sh) in LIGHTS:
            if far and z > 20: continue
            l = bpy.data.objects.new('l', bpy.data.lights.new('l', 'POINT')); sc.collection.objects.link(l); l.location = B((x, y, z)); l.data.color = fire if (done or z < 0) else LAMP; l.data.energy = st * 124. * eye ** -.85; l.data.shadow_soft_size = .25; l.data.use_shadow = bool(sh)
            l.data.use_custom_distance = True; l.data.cutoff_distance = rng   # 124 W for each unit of the game's light; the game dims its lights as the eye opens
        if not done:   # sparks and smoke over the mouth: small sharp sparks, a few big soft cards of smoke
            g = np.random.default_rng(5); V = []; F = []; c0 = np.array(P['SmokeAt'])
            for i in range(70):
                h = 110 * g.random() ** 1.6; c = c0 + (g.normal(0, 1.2 + h * .05) + h * .12, h - 4., g.normal(0, 1.2 + h * .05)); s = (.3 if far else .12) + .12 * g.random(); n = len(V)
                V += [c + (0, s * 2.2, 0), c + (s * .3, 0, 0), c + (0, -s * 2.2, 0), c + (-s * .3, 0, 0), c + (0, 0, s * .3), c + (0, 0, -s * .3)]; F += [(n, n + 1, n + 2, n + 3), (n, n + 4, n + 2, n + 5)]
            simple('sparks', V, F, material('spark', (0, 0, 0), (1., .3, .03), 5. * eye ** -.5, shade=False))
            d = np.array(cam_at, float) - c0; d[1] = 0; d /= np.linalg.norm(d); r = np.array((-d[2], 0, d[0]))
            for i in range(7):
                h = 4. + i * 13.; s = 5. + i * 2.6; c = c0 + (h * .16 + 2. * math.sin(i * 2.), h, 1.5 * math.cos(i * 1.7)); t = max(0., 1 - i / 3.)
                simple('smoke', [c - r * s - (0, s, 0), c + r * s - (0, s, 0), c + r * s + (0, s, 0), c - r * s + (0, s, 0)], [(0, 1, 2, 3)], material('smoke', (.035, .028, .026), fire, .12 * t * eye ** -1., shade=False, alpha=.8 - .07 * i, soft=True), uv=True)
        cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.sensor_fit = 'VERTICAL'; cam.data.angle_y = math.radians(fov); cam.data.clip_start = .15; cam.data.clip_end = 2500
        cam.location = B(cam_at); cam.rotation_euler = (Vector(B(target)) - Vector(B(cam_at))).to_track_quat('-Z', 'Y').to_euler()
        sc.render.filepath = os.path.join(folder, '%s_%s_%s.png' % (tag, v, when)); bpy.ops.render.render(write_still=True); print('PICTURE', sc.render.filepath, flush=True)


POINTS_D = [(n, (x, y, z)) for n, x, y, z in POINTS]

if __name__ == '__main__':
    a = sys.argv[sys.argv.index('--') + 1:]; out, pv, data = a[0], a[1], a[2]; FAST = '+fast' in a
    solids(); m = {}
    m['rock'] = make('rock', rock_part, out, 11, ao=3., samples=8, keep=False, soot=True)
    m['hall'] = make('hall', hall_part, out, 12, ao=2.4, samples=8, light=light_field, keep=False)
    m['breach'] = make('breach', breach_part, out, 13, ao=2.4, samples=8, light=light_field, keep=False)
    m['guard'] = make('guard', guard_part, out, 14, ao=2.4, samples=8, light=light_field, keep=False)
    m['glow'] = make('place_kiln_glow', glow_part, out, 17, bake=False)
    m['fire'] = make('place_kiln_fire', fire_part, out, 18, ao=.6, samples=8)
    m['bellows'] = make('place_kiln_bellows', bellows_part, out, 15, ao=1.2, samples=8)
    m['door'] = make('place_kiln_door', door_part, out, 16, ao=1., samples=8)
    m['far'] = make('place_kiln_far', far_part, out, 11, bake=False, soot=True)
    # each surface of the place is one file and one draw: the rock outside, the rock of the rooms in two halves, and all that is dressed on it
    rooms = [m['rock'], m['hall'], m['breach'], m['guard']]
    files = [pick('place_kiln_rock', out, [m['rock']], ('rock', 'char')), pick('place_kiln_hall', out, [m['hall']], ('rock',)), pick('place_kiln_guard', out, [m['breach'], m['guard']], ('rock',)),
             pick('place_kiln_dress', out, rooms, ('slag', 'iron')), pick('place_kiln_ember', out, rooms, ('vein', 'lava', 'crystal'))]
    assert sum(len(x[0][1]) for x in files) == sum(len(x[0][1]) for x in rooms), 'a surface was left out'
    for x, n in zip(files, ('f_rock', 'f_hall', 'f_guard', 'f_dress', 'f_ember')): m[n] = x
    near = sum(len(m[n][0][1]) for n in m if n != 'far' and not n.startswith('f_')) + 4 * len(m['door'][0][1]) + 2 * len(m['fire'][0][1]); far = len(m['far'][0][1])
    draws = sum(len(x[0][5]) for x in files) + len(m['bellows'][0][5]) + 5 + 1 + 3 + 3   # the files, the bellows, five doors, the painted light, three flames, sparks twice and smoke
    print('TOTAL near', near, 'far', far, 'solids', len(SOL), 'draws', draws, flush=True)
    if '+faces' in a or pv != '-': faces_check(rooms)
    if data != '-': emit(data, (near, far, draws))
    if pv != '-':
        os.makedirs(pv, exist_ok=True); tag = next((x[5:] for x in a if x.startswith('+tag=')), 'r2'); want = next((x[6:].split(',') for x in a if x.startswith('+view=')), [v + '_' + t for v in VIEWS for t in ('day', 'night')])
        pictures(m, pv, tag, want, 1 if '+done' in a else 0)
    print('DONE', flush=True)
