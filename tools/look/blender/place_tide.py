"""The Tidegrave, third of the six hidden places: a black ring arch 45 m high that stands half sunk in a round pit of
whirling sand, five pull slabs across the pit, and a row of rooms under the dunes behind it. Run inside Blender:
  blender -b --factory-startup -t 4 -P place_tide.py -- <Resources/Look/Kit or -> <picture folder or -> <PlaceTide.Data.cs or -> [+fast] [+view=a,b] [+tag=r1]
Frame of the design: origin = the head of the jetty at the rim of the pit, on the plinth; x across, y up, z goes in.
This script is the one source of the numbers: it makes the meshes (place_tide_*.bytes), the pictures, and the table of
solid boxes, doors, lights and objects the game reads (Gameplay/Places/PlaceTide.Data.cs). Change it here, run it again.
The mesh tools (walls, floors, baking, pictures) are those of the first place, kept in place_base.py, which this script loads."""
import bpy, sys, os, math, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import kitlib, place_base as K
from kitlib import fbm
from place_base import Part, shell, lid, sheet, grid, dome, tunnel, slabs, slabs_round, circ_loop, rect_loop, poly_loop, mass, door_x, door_z, sm, B, material, put, cuboid, person, f

# ---------------------------------------------------------------- the plan (metres)
HW = 1.7                                     # half the width of every door
PITC, PITR, PITY = (0., 30.), 30., -14.      # the pit: middle, radius, the floor under the sand
SLABY = -2.                                  # the top of every slab, the jetty and the landing
DOCK = ((0., 3.5), (-2., 9.5), (1.5, 15.5), (-1.5, 21.5), (0., 27.5))            # where each slab ends up (x, z of its middle)
PARK = ((9., SLABY, 9.5), (-13., SLABY, 14.), (1.5, -13., 15.5), (14., SLABY, 21.5), (0., 12., 27.5))   # where it waits
KNOT = tuple((DOCK[i][0] + s * .9, SLABY + 2.3, DOCK[i][1] - 2.3) for i, s in enumerate((1, 1, -1, 1, -1)))   # the knot one strikes
WALL = (2.2, -2.7, 21.5, .7, 5.2, 5.8)       # the cracked wall: x, foot, z, thick, high, wide (along z)
RC, RA, RO, RI, RD = (0., 15., 30.), 25., 30., 22., 5.    # the ring: middle, turn about the upright, outer and inner radius, depth
BREAK = (38., 70.)                           # the piece that is missing, degrees from the right towards the top
NAVE = (33., 48.)                            # the grave nave that carries the stair, along z
STEPS = (34.5, 48., 30)                      # the stair: from, to, how many steps of 0.3
WC, WR, WF, WT = (0., 62.), 12., -11., -2.   # wheel room: middle, radius, floor, top
BC, BR, BF, BT = (0., 90.), 13., -12.2, -2.2
GC, GR, GF, GT = (0., 124.), 16., -16., -2.
SHR = (-5., 5., 141.5, 149.5); SHH = 7.
LIFT = (7.3, 145.5, 3.3)                     # the lift stone: x, z, its side
STONE_R = 8.5; STONE_A = (225., 315., 45., 135.)   # the four tide stones, in the order of the wheel: Ember, Glass, Storm, Void
STONE_F = ('ember', 'glass', 'storm', 'void')
STILL = (3.6, 52.8)                          # the still stone that makes the wheel dark again
OUT = ((-35, -12), (35, -12), (35, 153), (-35, 153))
FAST = False


def ring_axes():
    a = math.radians(RA); return np.array((math.cos(a), 0., -math.sin(a))), np.array((0., 1., 0.)), np.array((math.sin(a), 0., math.cos(a)))
def ring_at(th, r, d=0.):
    u, up, n = ring_axes(); t = math.radians(th); return np.array(RC) + u * r * math.cos(t) + up * r * math.sin(t) + n * d
def simple(name, V, F, mat, uv=False):
    """a plain shape for the pictures; what is see through (glows, the whirl) throws no shadow"""
    o = K.simple(name, V, F, mat, uv); o.visible_shadow = name not in ('mote', 'glow', 'whirl', 'col'); return o
def floor_at(z):
    """the floor of the stair"""
    return SLABY - .3 * min(STEPS[2], max(0, math.ceil((z - STEPS[0]) / ((STEPS[1] - STEPS[0]) / STEPS[2]) - 1e-6) - 1))


# ---------------------------------------------------------------- solid boxes
SOL = K.SOL
box, rbox, steps, slab12 = K.box, K.rbox, K.steps, K.slab12


def round_room(name, c, R, thick, y0, y1, doors):
    """a round wall of 24 boxes; at each door (1 back, -1 front: far end along z, floor, height) straight pieces"""
    skip = []
    for (sg, zfar, fl, high) in doors: k = 6 if sg > 0 else 18; skip += [k - 1, k, k + 1]
    K.ring(name, c, R, thick, y0, y1, n=24, skip=tuple(skip))
    for (sg, zfar, fl, high) in doors:
        e = [HW, HW + 1.5, HW + 3., .383 * (R + thick) + .25]
        for s in (-1, 1):
            for xa, xb in zip(e[:-1], e[1:]):
                zin = c[1] + sg * math.sqrt(R * R - xa * xa); box(name + ' jamb', min(s * xa, s * xb), max(s * xa, s * xb), y0, y1, min(zin, zfar), max(zin, zfar))
        zin = c[1] + sg * (R - .15); box(name + ' lintel', -HW, HW, fl + high, y1, min(zin, zfar), max(zin, zfar))


def chord(r, za, zb, c=PITC):
    """the widest half width of a circle between two lines across it"""
    d = 0. if za <= c[1] <= zb else min(abs(za - c[1]), abs(zb - c[1])); return math.sqrt(max(0., r * r - d * d))


def solids():
    # the land round the pit: an apron, the notch of the jetty stair, strips left and right of the pit, the pit wall, its floor
    box('apron', -35, 35, -22, 0, -12, -5); box('apron', -35, -2, -22, 0, -5, 0); box('apron', 2, 35, -22, 0, -5, 0); box('jetty', -2, 2, -22, SLABY, -5, 0)
    steps('jetty stair', -2, 2, -1., -5., SLABY, .25, 8)
    K.ramp('ramp', 6., (-12., 0.), (-32., -9.5), 4.)
    z = 0.
    while z < 59.9:
        xc = chord(PITR + .15, z, z + 4.)
        box('land', -35, -xc, -22, 0, z, z + 4.); box('land', xc, 35, -22, 0, z, z + 4.); z += 4.
    K.ring('pit wall', PITC, PITR, 5., -22, 0, n=32, skip=(6, 7, 8, 9, 10, 24))
    box('pit floor', -31, 31, -17, PITY, -1, 61)
    # the island with the landing, the gate, the nave with the stair
    box('island', -5, 5, -22, SLABY, 31, 33.2); box('nave foot', -4.5, 4.5, -22, SLABY, 33, 34.5); box('nave foot', -4.5, 4.5, -22, WF, 33, 48)
    box('gate wall', -4.5, -HW, SLABY, 3, 33, 34); box('gate wall', HW, 4.5, SLABY, 3, 33, 34); box('gate wall', -HW, HW, 2.5, 3, 33, 34)
    box('nave wall', -4.5, -2, -16, 3, 34, 48); box('nave wall', 2, 4.5, -16, 3, 34, 48)
    steps('stair', -2, 2, STEPS[1], STEPS[0], WF, .3, STEPS[2])
    for za, zb, yb in ((34., 37.2, 2.3), (37.2, 40.8, .3), (40.8, 44.4, -2.1), (44.4, 48., -4.5)): box('nave roof', -2, 2, yb, 3, za, zb)
    box('pier', 1.35, 3.05, -22, WALL[1], 18.3, 24.7)
    # the wheel room in its drum
    round_room('wheel', WC, WR, 3., -16, 0, ((-1, 48., WF, 5.), (1, 75.5, WF, 5.)))
    box('wheel floor', -15, 15, -16, WF, 47, 74.5); slab12('drum cap', WC, 15.2, WT, 0); slab12('basin', WC, 2.6, WF, WF + .35)
    for a in STONE_A: t = math.radians(a); rbox('tide stone', WC[0] + STONE_R * math.cos(t), WF + 1.5, WC[1] + STONE_R * math.sin(t), 1.3, 3., 1.3, 45.)
    box('still stone', STILL[0] - .45, STILL[0] + .45, WF, WF + 1., STILL[1] - .45, STILL[1] + .45)
    steps('steps', -HW, HW, 76.5, 74.5, BF, .3, 4)
    # the breach room and the stair down to the guardian
    round_room('breach', BC, BR, 3., BF - 2, BT + .2, ((-1, 75.5, WF, 5.), (1, 105.5, BF, 5.)))
    box('breach floor', -16.5, 16.5, -16, BF, 74.5, 104.2)
    steps('guardian stair', -HW, HW, 109.4, 104.2, GF, 3.8 / 13, 13)
    # the guardian's hall
    round_room('guardian', GC, GR, 3.5, GF, GT, ((-1, 105.5, BF, 5.), (1, 141.5, GF, 5.)))
    box('guardian floor', -19.5, 19.5, -18, GF, 104.2, 153); slab12('dais', (0., 133.), 3.5, GF, GF + .3)
    for k in range(6): t = math.radians(k * 60.); rbox('pillar', GC[0] + 13.2 * math.cos(t), (GF + GT) / 2, GC[1] + 13.2 * math.sin(t), 1.7, GT - GF, 1.7, k * 60.)
    # the shrine, the shaft of the lift stone
    box('shrine wall', -7, -5, GF, GT, 141.5, 151.5); box('shrine wall', 5, 7, GF, GT, 141.5, 143.8); box('shrine wall', 5, 7, GF, GT, 147.2, 151.5); box('shrine wall', 5, 5.6, GF + 4, GT, 143.8, 147.2)
    box('shrine wall', -7, 7, GF, GT, 149.5, 151.5); box('shrine roof', -5, 5, GF + SHH, GT, 141.5, 149.5); box('pedestal', -.6, .6, GF, GF + 1.1, 144.9, 146.1)
    box('shaft', 9, 11, GF, 0, 143, 148); box('shaft', 5.6, 9, GF, 0, 143, 143.8); box('shaft', 5.6, 9, GF, 0, 147.2, 148)
    # the land over the rooms, with the hole of the lift, and the sides of the plinth
    box('cap', -35, 35, -2, 0, 60, 143.8); box('cap', -35, 35, -2, 0, 147.2, 153); box('cap', -35, 5.6, -2, 0, 143.8, 147.2); box('cap', 9, 35, -2, 0, 143.8, 147.2)
    box('side', -35, -20, -22, -2, 60, 153); box('side', 20, 35, -22, -2, 60, 153); box('side', -20, 20, -22, -2, 151.5, 153)
    # the ring: boxes along its arc, each turned into the plane of the ring and tilted along it
    rm = (RO + RI) / 2
    for k in range(20):
        th = k * 18. + 9.
        if BREAK[0] - 4 < th < BREAK[1] + 4: continue
        c = ring_at(th, rm); t = math.radians(th)
        SOL.append(('ring', c[0], c[1], c[2], RD, RO - RI, 2 * rm * math.tan(math.radians(9.)) + .2, 90. + RA, math.degrees(math.atan2(-math.cos(t), -math.sin(t)))))


# the five doors: middle x y z, size x y z (gate, the sand before the wheel exit, breach exit, shrine door, the grille of the lift)
DOORS = ((0., SLABY + 2.25, 33.5, 2 * HW, 4.5, .9), (0., WF + 2.5, 73.4, 2 * HW + .6, 5., 1.6), (0., BF + 2.5, 103.6, 2 * HW, 5., .9), (0., GF + 2.5, 140.75, 2 * HW, 5., .9), (5.3, GF + 2., 145.5, .6, 4., 3.4))
# lights: x y z, range, strength, shadows (six in all, one with shadows; the numbers the lights of this game run at)
LIGHTS = ((0., 1.4, 31.6, 13., 1.8, 0), (0., -3.6, 42., 12., 1.6, 0), (0., -4.4, 62., 20., 2.3, 0), (0., -5.6, 90., 20., 2.2, 0), (0., -7., 124., 20., 2.5, 1), (0., GF + 4.6, 145.5, 10., 1.6, 0))
# light painted into the stone of the rooms: x y z, reach, strength
POOLS = ((0., -2., 35., 5., .8), (0., -6., 42., 6., .7), (0., -10., 48.5, 5., .6), (0., WF, 62., 9., 1.), (0., -4., 62., 7., .8), (0., WF, 51., 4., .5), (0., WF, 73., 4., .5),
         (0., BF, 90., 9., .9), (0., -5., 90., 7., .6), (0., BF, 78., 4., .5), (0., BF, 102., 4., .5), (0., GF, 124., 12., 1.), (0., -6., 124., 9., .6), (0., GF, 109.5, 5., .6), (0., GF, 139., 5., .7),
         (0., GF, 133., 5., .5), (0., GF + 1., 145.5, 5., 1.), (7.3, GF, 145.5, 3., .6)) + tuple((GC[0] + 13.2 * math.cos(math.radians(k * 60.)), GF + 3., GC[1] + 13.2 * math.sin(math.radians(k * 60.)), 4., .45) for k in range(6)) \
    + tuple((c[0] + r * math.cos(math.radians(k * 45.)), fl + 3., c[1] + r * math.sin(math.radians(k * 45.)), 5., .4) for (c, r, fl) in ((WC, WR, WF), (BC, BR, BF), (GC, GR, GF)) for k in range(8))
# soft glows laid over the picture: middle, half size right, half size up, strength, colour (0 violet, 1 pale, 2 sand), where (0 outside, 1 inside)
_u, _up, _n = ring_axes()
_bk = ring_at(54., 26.)
CARDS = (((_bk[0], _bk[1] + 24., _bk[2]), tuple(_u * 2.), (0., 30., 0.), .35, 0, 0), ((0., .3, 33.2), (1.2, 0, 0), (0, 2.4, 0), .5, 0, 0), ((0., .25, 62.), (2.3, 0, 0), (0, 0, 2.3), .7, 1, 0),
         ((0., -6.5, 62.), (2.1, 0, 0), (0, 4.5, 0), .5, 1, 1), ((0., -6.5, 62.), (0, 0, 2.1), (0, 4.5, 0), .5, 1, 1), ((0., WF + .42, 62.), (2.5, 0, 0), (0, 0, 2.5), .8, 1, 1), ((0., WT - .12, 62.), (2., 0, 0), (0, 0, 2.), 1., 1, 1),
         ((0., BF + .06, 90.), (3.2, 0, 0), (0, 0, 3.2), .7, 0, 1), ((0., -6.2, 90.), (1.5, 0, 0), (0, 1.5, 0), .7, 1, 1), ((0., -6.2, 90.), (0, 0, 1.5), (0, 1.5, 0), .7, 1, 1),
         ((0., GF + .06, 124.), (6., 0, 0), (0, 0, 6.), .5, 1, 1), ((0., -7., 124.), (1.8, 0, 0), (0, 1.8, 0), .8, 1, 1), ((0., -7., 124.), (0, 0, 1.8), (0, 1.8, 0), .8, 1, 1),
         ((0., GF + 2.6, 145.5), (1.3, 0, 0), (0, 2.6, 0), .6, 0, 1), ((0., GF + 2.6, 145.5), (0, 0, 1.3), (0, 2.6, 0), .6, 0, 1), ((7.3, -8., 145.5), (1.5, 0, 0), (0, 8., 0), .3, 1, 1))
LAMPS = ((0., SLABY, -.5), (0., WF, 51.5), (0., GF, 111.))
# objects the game's own object system keeps: kind, family, x y z, yaw, id, link (the slabs, the wall and the tide stones are the place's own)
OBJ = (('Stele', 'Void', -5.2, 0., -8.2, 180., 3001, -1), ('HollowBoulder', 'Void', 9.5, 0., -7.6, 200., 3002, -1), ('Node', 'Void', -14., 0., -6.5, 30., 3003, -1),
       ('PullSlab', 'Void', -7.8, GF + .6, 128.5, 0., 3004, -1), ('PullSlab', 'Void', 7.8, GF + .6, 128.5, 0., 3005, -1),
       ('Breakable', 'Void', 8.6, WF, 56., 0., 3006, -1), ('Breakable', 'Void', -9.4, BF, 84., 0., 3007, -1), ('Breakable', 'Void', 9.8, BF, 97., 0., 3008, -1),
       ('Breakable', 'Void', -3.9, GF, 148.6, 0., 3009, -1), ('Node', 'Void', -9.6, BF, 96.2, 120., 3010, -1), ('EchoChest', 'Void', -3.8, GF, 143., 90., 3011, -1))
POINTS = (('BreachCentre', 0., BF, 90.), ('GuardianCentre', 0., GF, 124.), ('GuardianSpawn', 0., GF + .3, 133.), ('ShrineSpot', 0., GF + 1.15, 145.5), ('ShortCutEnd', 12.5, 0., 145.5),
          ('JettySpot', 0., SLABY, -.5), ('GateOutside', 0., 0., -8.), ('WellAt', 0., WF + .4, 62.), ('OculusAt', 0., .3, 62.), ('BreakAt',) + tuple(ring_at(54., 27.)), ('RingMiddle',) + RC, ('StillAt', STILL[0], WF + 1., STILL[1]),
          ('StonesFoot', float(_bk[0]), 0., float(_bk[2])), ('LiftFoot', LIFT[0], GF + .3, LIFT[1]), ('LiftHead', LIFT[0], 0., LIFT[1]), ('LiftCall', 3.6, GF, 145.5), ('WallAt', WALL[0], WALL[1], WALL[2]), ('WheelCentre', 0., WF, 62.))
# the way of the plan: x y z and how he gets THERE (0 walk, 4 through a door, 5 a leap from slab to slab, 6 the lift stone)
ROUTE = ((0, 0, -11, 0), (0, 0, -5.3, 0), (0, -2, -.4, 0), (0, -2, 1.5, 5), (-.8, -2, 5.6, 0), (-1.2, -2, 7.5, 5), (0, -2, 11.6, 0), (.5, -2, 13.5, 5), (0, -2, 17.6, 0), (-.5, -2, 19.5, 5), (-.5, -2, 23.6, 0),
         (0, -2, 25.5, 5), (0, -2, 29.6, 0), (0, -2, 31.5, 5), (0, -2, 32.6, 0), (0, -2, 34.3, 4), (0, WF, 48.2, 0), (0, WF, 51., 4), (4., WF, 57., 0), (4., WF, 67., 0), (0, WF, 72.4, 0), (0, WF, 74.4, 4),
         (0, BF, 76.8, 0), (0, BF, 78.5, 4), (0, BF, 101.5, 0), (0, BF, 104., 4), (0, GF, 109.8, 0), (4.2, GF, 124., 0), (4.6, GF, 134., 0), (0, GF, 138.6, 0), (0, GF, 142.2, 4), (0, GF, 143.6, 0), (3.4, GF, 145.5, 0),
         (5.3, GF, 145.5, 4), (7.3, GF + .3, 145.5, 0), (7.3, 0, 145.5, 6), (12.5, 0, 145.5, 0), (32.5, 0, 140., 0), (32.5, 0, 0., 0), (20., 0, -8.5, 0), (0, 0, -11, 0))


# ---------------------------------------------------------------- small mesh tools of this place
def warp_ring(V):
    """a stone laid along the ring: x the way along the arc (m at the middle radius), y the depth, z the radius"""
    rm = (RO + RI) / 2; u, up, n = ring_axes(); t = V[:, 0] / rm; P = np.array(RC) + np.outer(V[:, 2] * np.cos(t), u) + np.outer(V[:, 2] * np.sin(t), up) + np.outer(V[:, 1], n); return B(P)
def void_crystal(p, at, d, size, n=4, slot='crystal', spread=.5):
    """the habit of Void: a few fat blocks with flat heads, leaning apart"""
    g = p.g; d = np.array(d, float); d /= np.linalg.norm(d)
    for i in range(n):
        a = g.uniform(0, 6.3); side = np.cross(d, (math.cos(a), .3, math.sin(a))); side /= np.linalg.norm(side) + 1e-9; k = 1. if i == 0 else g.uniform(.45, .8)
        p.shard(np.array(at) + side * size * (.0 if i == 0 else .45), d + side * (0. if i == 0 else spread), size * .32 * k, size * 1.7 * k, slot, 6, tip=.16, foot=.9)
def disc(p, c, r, slot, n=20, up=True, r0=0.):
    A = np.arange(n) * 2 * math.pi / n; V = [(c[0] + rr * math.cos(a), c[1], c[2] + rr * math.sin(a)) for rr in (r0, r) for a in A]
    p.add(V, [(j, (j + 1) % n, n + (j + 1) % n, n + j) for j in range(n)], slot, False, up=up)
def arc_band(p, c, r, w, a0, a1, y, slot, n=12):
    A = np.radians(np.linspace(a0, a1, n + 1)); V = [(c[0] + rr * math.cos(a), y, c[1] + rr * math.sin(a)) for rr in (r - w / 2, r + w / 2) for a in A]
    p.add(V, [(j, j + 1, n + 2 + j, n + 1 + j) for j in range(n)], slot, False, up=True)
def frame(p, zc, fl, high, face, slot='pale', deep=.5):
    """a pale door frame that stands out of a wall; face -1 looks towards the way he comes from"""
    z0, z1 = (zc - deep, zc) if face < 0 else (zc, zc + deep)
    for s in (-1, 1): p.block(min(s * HW, s * (HW + .55)), max(s * HW, s * (HW + .55)), fl, fl + high, z0, z1, slot, cell=1.6, r=.05, faces='xXyYZ', chip=.6)
    p.block(-HW - .8, HW + .8, fl + high, fl + high + .7, z0, z1, slot, cell=1.6, r=.05, faces='xXyYzZ', chip=.6)
    zf = z0 - .03 if face < 0 else z1 + .03
    for s in (-1, 1): p.strip([(s * (HW + .78), y, zf) for y in np.linspace(fl + .2, fl + high + .5, 6)], (0, 0, face), .16, 'vein', lift=0.)
    p.strip([(x, fl + high + .86, zf) for x in np.linspace(-HW - .7, HW + .7, 6)], (0, 0, face), .16, 'vein', lift=0.)
def drift(p, c, r, a0, a1, wide, high, y, seed=1):
    """sand blown against the foot of a round wall"""
    A = np.radians(np.linspace(a0, a1, 14)); V = []
    for i, a in enumerate(A):
        e = max(0., math.sin(math.pi * i / 13.)) ** .6
        for (rr, h) in ((r - wide * (.35 + .65 * e), 0.), (r - wide * .4 * e, high * .55 * e), (r + .5, high * e)): V.append((c[0] + rr * math.cos(a), y + h + .03, c[1] + rr * math.sin(a)))
    V = np.array(V); V[:, 1] += .05 * fbm(V * .8 + seed, 1., 2) * (V[:, 1] > y + .1); p.add(V, [(i * 3 + j, (i + 1) * 3 + j, (i + 1) * 3 + j + 1, i * 3 + j + 1) for i in range(13) for j in range(2)], 'sand', True, up=True)
def room(p, c, R, fl, wall_top, top, seed, doors, n=48):
    """the wall and the vault of a round room; gives the wall back"""
    ex = math.degrees(math.asin(HW / R)); e = []; holes = []
    for (sg, high) in doors: a = 90. if sg > 0 else 270.; e += [a - ex, a + ex]; holes.append(door_x(0., c[1] + sg * R, fl, fl + high, 1.6))
    w = shell(p, circ_loop(c, R, n, tuple(e)), fl, wall_top, 4, 'basalt', True, .55, .3, 1.5, ys=(fl + 5.,), holes=tuple(holes), seed=seed, flute=.7)
    dome(p, c, R, wall_top, top, 'basalt', nr=6, na=32, amp=.5, seed=seed + 1); return w
def band(p, c, r, y, rad=.16, slot='pale', n=40, gaps=()):
    """a pale moulding that runs round a room"""
    A = [a for a in np.arange(n + 1) * 360. / n]; run = []
    for a in A:
        if any(abs((a - g + 180) % 360 - 180) < w for g, w in gaps):
            if len(run) > 1: p.tube(run, rad, 5, slot, smooth=False)
            run = []; continue
        t = math.radians(a); run.append((c[0] + r * math.cos(t), y, c[1] + r * math.sin(t)))
    if len(run) > 1: p.tube(run, rad, 5, slot, smooth=False)


# ---------------------------------------------------------------- part 1: the ring
def rim_light(p, a0, a1, r, wide, d):
    """a line of light along the ring in pieces of thirty degrees, so each knows where the inside is; d 0: on the inner rim, else on the front or the back"""
    n = max(1, int(round((a1 - a0) / 30.)))
    for i in range(n):
        A = np.linspace(a0 + (a1 - a0) * i / n, a0 + (a1 - a0) * (i + 1) / n, 8)
        nrm = [-(ring_at(a, 1.) - np.array(RC)) for a in A] if d == 0. else [_n * (1. if d > 0 else -1.)] * len(A)
        p.strip([ring_at(a, r, d) for a in A], nrm, wide, 'vein', lift=.03)


def ring_part(p, far=False):
    g = p.g; rm = (RO + RI) / 2; N = 40; da = 360. / N
    if far:
        prof = ((RI, -RD / 2), (RI, RD / 2), (RO, RD / 2), (RO, -RD / 2)); A = [a for a in np.arange(0, 360.1, 7.5) if not BREAK[0] < a < BREAK[1]]; A = [a - 360 if a > BREAK[1] else a for a in A]; A = sorted(A); V = []
        for a in A:
            for (r, d) in prof: V.append(ring_at(a, r * (1 + .012 * math.sin(a * .9)), d))
        for i in range(len(A) - 1): p.add(V[i * 4:i * 4 + 8], [(j, 4 + j, 4 + (j + 1) % 4, (j + 1) % 4) for j in range(4)], 'basalt', False, out=ring_at((A[i] + A[i + 1]) / 2, rm))
        n = len(V) - 4; p.add([V[0], V[1], V[2], V[3]], [(0, 1, 2, 3)], 'basalt', False, out=ring_at(A[1], rm)); p.add(V[n:], [(0, 1, 2, 3)], 'basalt', False, out=ring_at(A[-2], rm))
        rim_light(p, A[0], A[-1], RI - .05, 2.6, 0.)
        for d in (-RD / 2 - .05, RD / 2 + .05): p.strip([ring_at(a, RI + .7, d) for a in A], [_n * (1 if d > 0 else -1)] * len(A), 1.0, 'vein', lift=.0)
        return
    for i in range(N):
        a0, a1 = i * da, (i + 1) * da; mid = (a0 + a1) / 2
        if BREAK[0] < mid < BREAK[1]: continue
        edge = mid < BREAK[0] and mid + da > BREAK[0] or (mid > BREAK[1] and mid - da < BREAK[1])
        ro = RO + g.uniform(-.55, .25) - (1.6 if edge else 0.); ri = RI + g.uniform(-.1, .35); d = RD / 2 + g.uniform(-.3, .12); gap = .05
        p.k.block((math.radians(a0) * rm + gap, -d, ri), (math.radians(a1) * rm - gap, d, ro), cell=3.2, r=.16, faces='xXyYzZ', amt=.07, chip=1.4, warp=warp_ring, slot='basalt')
    # the seam of light along the inner rim, and the crystal that has grown over both ends of the break
    for (a0, a1) in ((BREAK[1] + 3., 360. + BREAK[0] - 3.),):
        A = np.arange(a0, a1, 4.5); rim_light(p, a0, a1, RI - .14, 1.1, 0.)
        for d in (-RD / 2 - .2, RD / 2 + .2): rim_light(p, a0, a1, RI + .85, .42, d)
        for a in A[::3]: void_crystal(p, ring_at(a, RI + .1, g.uniform(-1.2, 1.2)), np.array(RC) - ring_at(a, RI), g.uniform(.5, 1.1), 2)
    for a, s in ((BREAK[0] - 1., 1.), (BREAK[1] + 1., -1.)):
        t = ring_at(a + s * 6., rm) - ring_at(a - s * 6., rm)
        for k in range(5): void_crystal(p, ring_at(a, RI + 1. + k * 1.2, g.uniform(-1.6, 1.6)), t + (0, g.uniform(.2, .8), 0), g.uniform(1.2, 2.6), 3, spread=.6)
    # the stones of the break hang in the air above it, each a little higher: they fell upward
    for (th, r, dy, size) in DRIFT[:6]: c = ring_at(th, r) + (0, dy, 0); p.blob(tuple(c), (size, size * .8, size * .7), 'basalt', seed=th); void_crystal(p, c - (0, size * .55, 0), (.2, -1, .1), size * .55, 3, spread=.5)


# stones adrift above the break: angle on the ring, radius, lift, size (the first six are part of the ring, all hang in the far shape)
DRIFT = ((46., 28., 3., 2.6), (58., 27., 7.5, 2.2), (66., 25., 13., 1.9), (52., 31., 15., 1.5), (61., 30., 21., 1.7), (70., 27., 26., 1.2),
         (56., 33., 31., 1.4), (64., 31., 37., 1.1), (60., 34., 44., 1.2), (68., 33., 50., .9), (63., 36., 57., 1.), (66., 37., 64., .8))


# ---------------------------------------------------------------- part 2: the pit and the land round it
def in_drum(x, z, r=15.2): return math.hypot(x - WC[0], z - WC[1]) < r
def pit_part(p):
    g = p.g
    # the skirt of sand round the plinth, the land on top, the ramp
    shell(p, poly_loop(OUT, 4., 2.4), -10, .05, 3, 'sand', False, .6, .2, 2.4, poly_loop(OUT, 4., 0.), seed=21, inset=0.)
    rs = (PITR + .1, 31.7, 34.5, 39., 46., 62.); A = np.arange(64) * 2 * math.pi / 64; V = []
    for r in rs:
        for a in A: V.append((float(np.clip(PITC[0] + r * math.cos(a), -35.6, 35.6)), .03, float(np.clip(PITC[1] + r * math.sin(a), -12.6, 66.))))
    F = [(i * 64 + j, (i + 1) * 64 + j, (i + 1) * 64 + (j + 1) % 64, i * 64 + (j + 1) % 64) for i in range(1, len(rs) - 1) for j in range(64)
         if not (abs((V[i * 64 + j][0] + V[i * 64 + (j + 1) % 64][0]) / 2) < 2.2 and V[i * 64 + j][2] < -.2 and V[(i + 1) * 64 + j][2] > -5.6)]
    p.add(V, F, 'sand', True, up=True)
    sheet(p, grid(-35.6, 35.6, 5.93), grid(66., 153.6, 4.38, (143.8, 147.2)), lambda X, Z: .03, 'sand', True, hole=lambda x, z: 5.6 < x < 9. and 143.8 < z < 147.2 or (abs(x) < 3 and abs(z - 62) < 3))
    sheet(p, grid(-9.5, 9.5, 1.9), grid(-32.5, -12., 2.05), lambda X, Z: (Z + 12.) * .475 - np.maximum(np.abs(X) - 6.2, 0) * 2.6, 'sand', True, amp=.2, seed=23)
    # a kerb of basalt round the lip, a paved way to the stair, the stair in its notch, the jetty
    for j in range(64):
        if 47 <= j <= 48 or in_drum(*[(PITC[k] + 31. * (math.cos, math.sin)[k](A[j] + .05)) for k in (0, 1)], r=15.): continue
        a0, a1 = A[j] + .004, A[j] + 2 * math.pi / 64 - .004; q = [(PITC[0] + r * math.cos(a), PITC[1] + r * math.sin(a)) for (r, a) in ((PITR - .12, a0), (PITR - .12, a1), (31.7, a1), (31.7, a0))]
        h = .09 + g.uniform(-.03, .03); p.add([(x, h, z) for x, z in q], [(0, 1, 2, 3)], 'basalt', False, up=True); p.add([(q[0][0], h, q[0][1]), (q[1][0], h, q[1][1]), (q[1][0], -.6, q[1][1]), (q[0][0], -.6, q[0][1])], [(0, 1, 2, 3)], 'basalt', False, out=(PITC[0], 0., PITC[1]), inv=True)
    slabs(p, -2.6, 2.6, -12., -5., .05, lambda x, z: True, 'basalt', depth=1.4, length=(1.3, 2.4))
    for i in range(8): z = -1. - .5 * i; p.block(-2., 2., SLABY + .25 * i - .3, SLABY + .25 * (i + 1), z - .5, z, 'basalt', cell=2.6, r=.04, faces='YZ', chip=.4)
    p.block(-2., 2., SLABY - 1.4, SLABY, -1., .0, 'basalt', cell=2.4, r=.05, faces='yYZ', chip=.5)
    # the margin beside the stair: the sand ends in whole facets there, so stone closes what is left between them
    for s in (-1, 1):
        x0, x1 = min(s * 2.44, s * 3.75), max(s * 2.44, s * 3.75)
        p.add([(x0, .02, -5.75), (x1, .02, -5.75), (x1, .02, .16), (x0, .02, .16)], [(0, 1, 2, 3)], 'basalt', False, up=True)
        slabs(p, x0, x1, -5.7, .12, .07, lambda x, z: True, 'basalt', depth=1.3, length=(1.2, 2.))
        p.add([(x0, .05, .14), (x1, .05, .14), (x1, -.9, .14), (x0, -.9, .14)], [(0, 1, 2, 3)], 'basalt', False, out=(0., 0., -9.))
    for s in (-1, 1): p.block(min(s * 2., s * 2.5), max(s * 2., s * 2.5), SLABY - .5, .12, -5.2, .05, 'basalt', cell=2.6, r=.05, faces='xXyYZ', chip=.6)
    # the pit wall is cut away in whole facets round the notch: a dark wall behind it closes what is left beside the jetty
    for s in (-1, 1): p.block(min(s * 2.35, s * 5.4), max(s * 2.35, s * 5.4), -9.5, -.02, -.75, -.22, 'basalt', cell=2.6, r=.05, faces='Y', chip=.4)
    K.lantern(p, -2.25, .1, -5.6, 'basalt')
    # the wall of the pit: fluted basalt, cut away where the drum of the wheel room stands in it
    cut = {'in': lambda q: in_drum(q[0], q[2], 14.6) or (abs(q[0]) < 2. and q[2] < 1. and q[1] > SLABY - 1.2), 'w': lambda P: np.ones(len(P))}
    shell(p, circ_loop(PITC, PITR, 64), PITY - .3, .1, 5, 'basalt', True, .55, .35, 2.2, holes=(cut,), seed=31, flute=.85, inset=0.)
    cut = {'in': lambda q: math.hypot(q[0] - PITC[0], q[2] - PITC[1]) > PITR + .2, 'w': lambda P: np.ones(len(P))}
    w = shell(p, circ_loop(WC, 15., 44), PITY - .3, .1, 5, 'basalt', False, .35, .3, 2.2, holes=(cut,), seed=32, flute=.6, inset=0.)
    disc(p, (WC[0], .06, WC[1]), 15.3, 'basalt', 44)
    # the sand: a slow whirl frozen in ridges, heaped where it meets stone
    rs = np.array((0., 3., 7., 11., 15., 19., 23., 26.5, 29., 30.6)); A2 = np.arange(48) * 2 * math.pi / 48; V = []
    for r in rs:
        for a in A2: V.append((PITC[0] + r * math.cos(a), PITY + .3 + .45 * math.sin(3 * a + r * .42) * sm(1., 9., r) + .9 * sm(26., 30.6, r) - .8 * (1 - sm(0., 8., r)), PITC[1] + r * math.sin(a)))
    p.add(V, [(i * 48 + j, (i + 1) * 48 + j, (i + 1) * 48 + (j + 1) % 48, i * 48 + (j + 1) % 48) for i in range(len(rs) - 1) for j in range(48)], 'sand', True, up=True)
    # the island with the landing, the gate and the nave of the grave
    mass(p, (-5., 5., 31., 33.4), PITY - .3, SLABY + .02, 'basalt', step=1.7, row=2.6, rc=.5, amp=.25, lip=.2, seed=33, inset=.02, skip=('b',))
    nave = mass(p, (-4.5, 4.5, NAVE[0], NAVE[1] + .4), PITY - .3, 3., 'basalt', step=1.9, row=2.4, rc=.4, amp=.3, lip=.25, seed=34, rise=1.3, inset=.03, to=(-3.9, 3.9, NAVE[0], NAVE[1] + .4), holes=(door_x(0., NAVE[0], SLABY, 2.5),), extra=(('f', -HW), ('f', HW)), ys=(SLABY, 2.5),
                grooves=tuple((sd, zz, .5, .5, PITY) for sd in 'lr' for zz in (37., 41., 45.)))
    for s in (-1, 1): p.block(min(s * HW, s * 2.5), max(s * HW, s * 2.5), SLABY, 2.5, 32.55, 33.05, 'basalt', cell=1.8, r=.05, faces='xXyZ', chip=.7)
    p.block(-2.9, 2.9, 2.5, 3.3, 32.5, 33.05, 'basalt', cell=1.8, r=.05, faces='xXyzZ', chip=.7)
    for s in (-1, 1):
        p.strip([(s * (HW + .1), y, 32.5) for y in np.linspace(SLABY + .2, 2.4, 6)], (0, 0, -1), .2, 'vein', lift=0.); void_crystal(p, (s * 3.6, SLABY, 32.3), (s * .25, 1, -.1), 1.5, 4)
    p.strip([(x, 2.92, 32.46) for x in np.linspace(-2.6, 2.6, 7)], (0, 0, -1), .2, 'vein', lift=0.)
    slabs(p, -5., 5., 31., 33., SLABY + .04, lambda x, z: True, 'basalt', depth=1., length=(1.2, 2.2))
    # the pier of the cracked wall, the knots one strikes, the grate of the oculus, the kerb of the lift
    mass(p, (1.35, 3.05, 18.3, 24.7), PITY - .3, WALL[1], 'basalt', step=1.6, row=2.8, rc=.3, amp=.2, lip=.15, seed=35, inset=.02)
    for k in KNOT: void_crystal(p, (k[0], k[1] - .5, k[2]), (0, 1, 0), .62, 3, spread=.35); void_crystal(p, (k[0], k[1] - .45, k[2]), (0, -1, 0), .4, 2, spread=.3)
    for i in range(12): a = i * math.pi / 6; p.block(WC[0] + 2.75 * math.cos(a) - .55, WC[0] + 2.75 * math.cos(a) + .55, .0, .32, WC[1] + 2.75 * math.sin(a) - .55, WC[1] + 2.75 * math.sin(a) + .55, 'basalt', cell=1.4, r=.05, faces='xXyYZ', chip=.5)
    for x in (-1.5, -.5, .5, 1.5): h = math.sqrt(5.3 - x * x); p.cube(x - .08, x + .08, .12, .24, WC[1] - h, WC[1] + h, 'vein', faces='xXY')
    for z in (-1., 0., 1.): h = math.sqrt(5.3 - z * z); p.cube(-h, h, .1, .22, WC[1] + z - .08, WC[1] + z + .08, 'vein', faces='zZY')
    x0, x1, z0, z1 = LIFT[0] - 1.7, LIFT[0] + 1.7, LIFT[1] - 1.7, LIFT[1] + 1.7
    for (a, b, c, d) in ((x0 - .5, x1 + .5, z0 - .5, z0), (x0 - .5, x1 + .5, z1, z1 + .5), (x0 - .5, x0, z0, z1), (x1, x1 + .5, z0, z1)): p.block(a, b, -.3, .16, c, d, 'basalt', cell=1.8, r=.04, faces='xXyYZ', chip=.5)
    for sx in (-1, 1):
        for sz in (-1, 1): void_crystal(p, (LIFT[0] + sx * 2.1, .1, LIFT[1] + sz * 2.1), (sx * .2, 1, sz * .2), .7, 3)
    for i in range(9):
        a = g.uniform(0, 6.3); r = g.uniform(31.5, 34.); x, z = PITC[0] + r * math.cos(a), PITC[1] + r * math.sin(a)
        if abs(x) < 34 and -11 < z < 58 and not (abs(x) < 4 and z < 2): p.rock(x, 0., z, g.uniform(.3, .7), 'basalt', squash=.6)


# ---------------------------------------------------------------- part 3: the stair and the wheel room
def wheel_part(p):
    g = p.g; run = (STEPS[1] - STEPS[0]) / STEPS[2]
    # the stair: thirty steps down the nave, pale noses, a seam of light on both walls
    for i in range(1, STEPS[2] + 1):
        z = STEPS[0] + run * i; y = SLABY - .3 * i; p.cube(-2., 2., y, y + .3, z - .06, z, 'pale' if i % 5 == 1 else 'basalt', faces='Z')
        if i < STEPS[2]: p.cube(-2., 2., y - .1, y, z, z + run, 'basalt', faces='Y')
    sheet(p, (-2., 2.), (NAVE[0] + .9, STEPS[0] + run), lambda X, Z: SLABY + .0, 'basalt', True); sheet(p, (-2., 2.), (STEPS[1], WC[1] - WR + .4), lambda X, Z: WF, 'basalt', True)
    zs = np.linspace(NAVE[0] + .9, STEPS[1], 15)
    def ceil_at(z): return float(np.interp(z, (34., 37.2, 37.21, 40.8, 40.81, 44.4, 44.41, 48.), (2.3, 2.3, .3, .3, -2.1, -2.1, -4.5, -4.5)))
    for s in (-1, 1):
        V = []
        for z in zs:
            fl, top = floor_at(z + .01) - .2, ceil_at(z)
            for t in (0., .35, .7, 1.): V.append((s * (2. + .12 * fbm(np.array([[z * .7, t * 3., s]]), 1., 2)[0]), fl + (top - fl) * t, z))
        p.add(V, [(i * 4 + j, (i + 1) * 4 + j, (i + 1) * 4 + j + 1, i * 4 + j + 1) for i in range(len(zs) - 1) for j in range(3)], 'basalt', True, out=(s * 9., -4., 41.))
        p.strip([(s * 1.93, floor_at(z) + 2.5, z) for z in np.linspace(STEPS[0] - .4, STEPS[1] - .2, 12)], (-s, 0, 0), .16, 'vein', lift=.0)
        p.tube([(s * 1.9, floor_at(z) + 1.05, z) for z in np.linspace(STEPS[0] - .4, STEPS[1] - .2, 10)], .07, 4, 'pale', smooth=False)
    for (za, zb, yb) in ((34., 37.2, 2.3), (37.2, 40.8, .3), (40.8, 44.4, -2.1), (44.4, 48., -4.5)):
        p.cube(-2., 2., yb, yb + .1, za, zb, 'basalt', faces='y'); p.cube(-2., 2., yb - .0, yb + 2.4, zb - .05, zb, 'basalt', faces='z'); p.block(-2., 2., yb - .35, yb, zb - .5, zb, 'pale', cell=1.6, r=.05, faces='yYz', chip=.5)
    tunnel(p, -HW, HW, WF, WF + 5., STEPS[1], WC[1] - WR + .3, 'basalt')
    # the round room, the light from above, the floor
    c = WC; w = room(p, c, WR, WF, -5.5, WT, 61, ((-1, 5.), (1, 5.)))
    slabs_round(p, c, 2.7, WR + .3, WF, 'basalt', depth=1.7); sheet(p, grid(-13., 13., 6.5), grid(c[1] - 13., c[1] + 13., 6.5), lambda X, Z: WF - .085, 'basalt', True)
    p.lathe(c[0], c[1], [(2.75, WF), (2.75, WF + .35), (2.25, WF + .37), (2.2, WF + .12)], 16, 'pale', amt=.01); p.lathe(c[0], c[1], [(2.22, WF + .2), (1.2, WF + .42), (.02, WF + .55)], 16, 'sand', amt=.03)
    p.lathe(c[0], c[1], [(2.75, WT - .55), (2.6, WT - .75), (2.05, WT - .7), (2.0, WT - .1)], 16, 'pale', amt=.01)
    arc_band(p, c, STONE_R, .9, 0., 360., WF + .02, 'pale', 40)
    for i, a in enumerate(STONE_A):
        t = math.radians(a); x, z = c[0] + STONE_R * math.cos(t), c[1] + STONE_R * math.sin(t)
        p.lathe(x, z, [(.95, WF), (.95, WF + .25), (.72, WF + .32), (.62, WF + 2.6), (.74, WF + 2.75), (.5, WF + 3.0), (.02, WF + 3.0)], 4, 'basalt', amt=.02, sq=.0, smooth=False, rot=math.radians(a))
        p.lathe(x, z, [(1.15, WF), (1.15, WF + .14), (.98, WF + .16)], 8, 'pale', amt=.01)
        for k in range(3):   # three arrow heads on the floor from each stone towards the next one of the wheel
            b = math.radians(a + 26. + k * 19.); q = np.array((c[0] + STONE_R * math.cos(b), WF + .05, c[1] + STONE_R * math.sin(b))); fw = np.array((-math.sin(b), 0, math.cos(b))); rd = np.array((math.cos(b), 0, math.sin(b)))
            p.add([q + fw * .4, q - fw * .2 + rd * .36, q - fw * .04, q - fw * .2 - rd * .36], [(0, 1, 2), (0, 2, 3)], 'vein', False, up=True)
    p.lathe(STILL[0], STILL[1], [(.5, WF), (.5, WF + .15), (.36, WF + .25), (.3, WF + .8), (.46, WF + .95), (.46, WF + 1.), (.02, WF + .9)], 8, 'pale', amt=.01)
    band(p, c, WR - .12, WF + 5.4, .17, 'pale', 40, gaps=((90., 14.), (270., 14.))); band(p, c, WR - .1, WF + .5, .2, 'pale', 40, gaps=((90., 14.), (270., 14.)))
    for k in range(8):
        t = math.radians(22.5 + k * 45.); x, z = c[0] + (WR - .2) * math.cos(t), c[1] + (WR - .2) * math.sin(t); p.lathe(x, z, [(.5, WF), (.5, WF + .3), (.32, WF + .42), (.28, WF + 5.2), (.45, WF + 5.4), (.45, WF + 5.6), (.02, WF + 5.6)], 6, 'pale', amt=.01)
    frame(p, c[1] - WR + .35, WF, 5., 1); frame(p, c[1] + WR - .35, WF, 5., -1)
    drift(p, c, WR, 20., 70., 2.6, .8, WF, 1); drift(p, c, WR, 110., 160., 2.2, .7, WF, 2); drift(p, c, WR, 195., 250., 2.4, .6, WF, 3); drift(p, c, WR, 290., 345., 2., .6, WF, 4); drift(p, c, WR, 76., 104., 1.6, .5, WF, 5)
    for i, a in enumerate((0., 180.)):
        t = math.radians(a); N = (math.cos(t), math.sin(t)); b = (c[0] + WR * N[0], WF + .5, c[1] + WR * N[1]); K.crack(p, w, b, (b[0] - N[1] * 1.2, WF + 5., b[2] + N[0] * 1.2), N, 9, .4, .26, face=-1., shards=.5, size=.7, seed=60 + i)
    K.lantern(p, -2.6, WF, c[1] - WR + 1.4, 'basalt')


def tides_part(p):
    """the crystal of the four tide stones, each in the habit of its family, and the lit way on the floor to the next stone"""
    g = p.g; c = WC
    for i, a in enumerate(STONE_A):
        t = math.radians(a); x, z = c[0] + STONE_R * math.cos(t), c[1] + STONE_R * math.sin(t); fam = STONE_F[i]; top = WF + 2.95
        if fam == 'ember':
            for k in range(7): b = k * .9; p.shard((x + .22 * math.cos(b), top - .2, z + .22 * math.sin(b)), (.5 * math.cos(b), 1.5, .5 * math.sin(b)), .16 + .1 * (k == 0), 1.2 + .9 * ((k * 3) % 4) / 3. + (.8 if k == 0 else 0), fam, 4, tip=.6)
        elif fam == 'storm':
            for k in range(9): b = k * 2.4; d = (math.cos(b) * (.25 + .12 * k), 1., math.sin(b) * (.25 + .12 * k)); p.shard((x, top - .25 + .05 * k, z), d, .075, 1.1 + .16 * ((k * 5) % 7), fam, 6, tip=.2)
        elif fam == 'void': void_crystal(p, (x, top - .25, z), (0, 1, 0), 1.25, 5, fam, .45)
        else:
            for k in range(5):
                b = k * 1.26 + .3; h = 1.1 + .5 * ((k * 2) % 3); w = .42; q = np.array((x + .22 * math.cos(b), top - .2, z + .22 * math.sin(b))); s = np.array((-math.sin(b), 0, math.cos(b))) * w; o = np.array((math.cos(b), 0, math.sin(b))) * .09
                V = [q - s - o, q + s - o, q + s + o, q - s + o]; V += [v + (o * 3 + (0, h, 0)) for v in V[:4]] + [q + o * 5 + (0, h + .45, 0)]
                p.add(V, [(0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7), (4, 5, 8), (5, 6, 8), (6, 7, 8), (7, 4, 8)], fam, False, out=tuple(q + (0, h / 2, 0)))
        arc_band(p, c, STONE_R, .34, a + 9., a + 81., WF + .045, fam, 10)
        p.lathe(x, z, [(.86, WF + .26), (.8, WF + .34), (.72, WF + .34)], 4, fam, amt=0, smooth=False, rot=math.radians(a))


# ---------------------------------------------------------------- part 4: the breach room
def breach_part(p):
    g = p.g; c = BC
    tunnel(p, -HW, HW, BF, WF + 5., WC[1] + WR - .3, c[1] - BR + .3, 'basalt')
    for i in range(4): z = 74.5 + .5 * i; y = WF - .3 * (i + 1); p.block(-HW, HW, y - .2, y + .3, z, z + .5, 'pale' if i == 0 else 'basalt', cell=2.6, r=.04, faces='YZ' if False else 'yZ', chip=.4)
    sheet(p, (-HW, HW), (76.4, c[1] - BR + .4), lambda X, Z: BF, 'basalt', True); sheet(p, (-HW, HW), (WC[1] + WR - .4, 74.5), lambda X, Z: WF, 'basalt', True)
    w = room(p, c, BR, BF, BF + 6., BT, 71, ((-1, 5.), (1, 5.)))
    slabs_round(p, c, 3.3, BR + .3, BF, 'basalt', depth=1.8); sheet(p, grid(-14., 14., 7.), grid(c[1] - 14., c[1] + 14., 7.), lambda X, Z: BF - .085, 'basalt', True)
    # the well of the pull in the floor: crystal in the middle, a pale ring, sand drawn towards it in a spiral
    disc(p, (c[0], BF + .02, c[1]), 1.7, 'vein', 16); p.lathe(c[0], c[1], [(3.3, BF - .05), (3.3, BF + .06), (1.7, BF + .04)], 20, 'pale', amt=0)
    for k in range(5):
        P = [(c[0] + r * math.cos(k * 1.257 + r * .34), BF + .05, c[1] + r * math.sin(k * 1.257 + r * .34)) for r in np.linspace(3.5, 11.6, 10)]; p.strip(P, (0, 1, 0), .9, 'sand', lift=.0)
    # the keystone that hangs over the well, point down, with the stones that left the floor round it
    p.lathe(c[0], c[1], [(.03, BF + 5.2), (.75, BF + 6.6), (1.25, BF + 8.6), (1.4, BT - .1)], 4, 'basalt', amt=.03, smooth=False, rot=.6)
    for k in range(4): b = k * math.pi / 2 + .6; p.strip([(c[0] + r * math.cos(b), y, c[1] + r * math.sin(b)) for (r, y) in ((.1, BF + 5.25), (.8, BF + 6.6), (1.3, BF + 8.6), (1.44, BT - .2))], (math.cos(b), -.3, math.sin(b)), .14, 'vein', lift=.03)
    void_crystal(p, (c[0], BF + 5.3, c[1]), (0, -1, 0), .7, 3, spread=.4)
    for k in range(9): b = k * 2.1; r = 2.2 + .45 * (k % 4); p.rock(c[0] + r * math.cos(b), BF + 1.6 + .8 * ((k * 5) % 7), c[1] + r * math.sin(b), .18 + .07 * (k % 3), 'basalt', squash=1.)
    # eight pale ribs on the wall with crystal heads, a pale band, the frames of both doors, sand at the foot
    for k in range(8):
        a = 22.5 + k * 45.; t = math.radians(a); x, z = c[0] + (BR - .25) * math.cos(t), c[1] + (BR - .25) * math.sin(t)
        p.lathe(x, z, [(.55, BF), (.55, BF + .3), (.36, BF + .42), (.32, BF + 5.3), (.5, BF + 5.5), (.5, BF + 5.75), (.02, BF + 5.75)], 6, 'pale', amt=.01); void_crystal(p, (x - .25 * math.cos(t), BF + 5.7, z - .25 * math.sin(t)), (-.35 * math.cos(t), 1, -.35 * math.sin(t)), .55, 3)
    band(p, c, BR - .12, BF + 5.6, .17, 'pale', 40, gaps=((90., 13.), (270., 13.))); band(p, c, BR - .1, BF + .5, .2, 'pale', 40, gaps=((90., 13.), (270., 13.)))
    frame(p, c[1] - BR + .35, BF, 5., 1); frame(p, c[1] + BR - .35, BF, 5., -1)
    drift(p, c, BR, 30., 80., 2.4, .7, BF, 6); drift(p, c, BR, 100., 150., 2.4, .7, BF, 7); drift(p, c, BR, 200., 255., 2.2, .6, BF, 8); drift(p, c, BR, 285., 340., 2.2, .6, BF, 9)
    # the stair down to the guardian
    tunnel(p, -HW, HW, GF, BF + 5., c[1] + BR - .3, GC[1] - GR + .3, 'basalt')
    sheet(p, (-HW, HW), (c[1] + BR - .4, 104.2), lambda X, Z: BF, 'basalt', True)
    for i in range(13): z = 104.2 + .4 * i; y = BF - (3.8 / 13) * (i + 1); p.block(-HW, HW, y - .25, y + 3.8 / 13, z, z + .4, 'pale' if i % 6 == 0 else 'basalt', cell=2.6, r=.04, faces='xXyZ', chip=.4)
    K.lantern(p, 1.2, BF, 103., 'basalt')


# ---------------------------------------------------------------- part 5: the guardian's hall, the shrine and the shaft of the lift
def guard_part(p):
    g = p.g; c = GC
    w = room(p, c, GR, GF, GF + 7.5, GT, 81, ((-1, 3.8 + 5.), (1, 5.)), n=56)
    slabs_round(p, c, .2, GR + .3, GF, 'basalt', depth=2.); sheet(p, grid(-17., 17., 8.5), grid(c[1] - 17., c[1] + 17., 8.5), lambda X, Z: GF - .085, 'basalt', True)
    # sand in rings on the floor, as the tide left it; the stand of the guardian
    for r in (5.2, 8.4, 11.2): arc_band(p, c, r, .7, 100., 440., GF + .05, 'sand', 36)
    p.lathe(0., 133., [(3.5, GF), (3.5, GF + .22), (3.2, GF + .3), (.02, GF + .3)], 12, 'pale', amt=.01); arc_band(p, (0., 133.), 2.4, .3, 0., 360., GF + .32, 'vein', 20)
    # six pale pillars with crystal heads, the half ring over the shrine door, the lamp of crystal under the vault
    for k in range(6):
        t = math.radians(k * 60.); x, z = c[0] + 13.2 * math.cos(t), c[1] + 13.2 * math.sin(t)
        p.lathe(x, z, [(1.1, GF), (1.1, GF + .4), (.8, GF + .6), (.72, GF + 8.2), (.95, GF + 8.5), (.95, GF + 8.9), (.02, GF + 8.9)], 8, 'pale', amt=.012); void_crystal(p, (x, GF + 8.8, z), (-.15 * math.cos(t), 1, -.15 * math.sin(t)), 1.1, 4)
    for k in range(11):
        a0, a1 = math.radians(k * 180. / 11. + .6), math.radians((k + 1) * 180. / 11. - .6); z = c[1] + GR - .55
        V = [(r * math.cos(a), GF + 1.2 + r * math.sin(a), zz) for zz in (z, z + .6) for (r, a) in ((3.9, a0), (5.3, a0), (5.3, a1), (3.9, a1))]
        p.add(V, [(0, 1, 2, 3), (0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0)], 'pale', False, out=(0, GF + 4., z + 3.))
    p.strip([(3.75 * math.cos(a), GF + 1.2 + 3.75 * math.sin(a), c[1] + GR - .6) for a in np.linspace(.1, math.pi - .1, 12)], (0, 0, -1), .2, 'vein', lift=.0)
    p.lathe(c[0], c[1], [(.03, GF + 8.2), (.5, GF + 9.), (.7, GF + 10.2), (.3, GF + 11.4), (.25, GT - .2)], 6, 'vein', amt=0, smooth=False)
    for k in range(6): b = k * math.pi / 3; p.shard((c[0] + .5 * math.cos(b), GF + 9.6, c[1] + .5 * math.sin(b)), (math.cos(b), -.5, math.sin(b)), .16, 1.3, 'vein', 6, tip=.2)
    band(p, c, GR - .12, GF + 7., .2, 'pale', 48, gaps=((90., 21.), (270., 12.))); band(p, c, GR - .1, GF + .55, .22, 'pale', 48, gaps=((90., 12.), (270., 12.)))
    frame(p, c[1] + GR - .35, GF, 5., -1)
    p.block(-HW - .55, -HW, GF, BF + 5., c[1] - GR + .3, c[1] - GR + .8, 'pale', cell=2.2, r=.05, faces='xXyYZ', chip=.6); p.block(HW, HW + .55, GF, BF + 5., c[1] - GR + .3, c[1] - GR + .8, 'pale', cell=2.2, r=.05, faces='xXyYZ', chip=.6)
    p.block(-HW - .8, HW + .8, BF + 5., BF + 5.7, c[1] - GR + .3, c[1] - GR + .8, 'pale', cell=2.2, r=.05, faces='xXyYzZ', chip=.6)
    for s in (-1, 1): p.block(min(s * HW, s * (HW + .4)), max(s * HW, s * (HW + .4)), GF, BF + .3, c[1] - GR + .6, 109.4, 'basalt', cell=2.2, r=.05, faces='xXYZ', chip=.5)
    drift(p, c, GR, 20., 75., 3., .9, GF, 11); drift(p, c, GR, 105., 160., 3., .9, GF, 12); drift(p, c, GR, 195., 255., 2.6, .7, GF, 13); drift(p, c, GR, 285., 345., 2.6, .7, GF, 14)
    K.lantern(p, 1.3, GF, 111., 'basalt')
    # the shrine: a small room, the pedestal in a crown of crystal, the way to the lift stone
    tunnel(p, -HW, HW, GF, GF + 5., c[1] + GR - .3, SHR[2] + .1, 'basalt')
    L = rect_loop(*SHR, step=1.3, extra=(('f', -HW), ('f', HW), ('r', 143.8), ('r', 147.2)))
    shell(p, L, GF, GF + SHH + .2, 4, 'basalt', True, .25, .15, 1.3, ys=(GF + 4., GF + 5.), holes=(door_x(0., SHR[2], GF, GF + 5.), door_z(SHR[1], 145.5, 1.7, GF, GF + 4.)), seed=91)
    sheet(p, grid(-5.6, 5.6, 1.4), grid(SHR[2] - .6, SHR[3] + .6, 1.5), lambda X, Z: GF + SHH - 1.8 + 1.8 * (1 - np.minimum(1, (X / 5.) ** 2)), 'basalt', False, amp=.12, seed=92)
    slabs(p, -5.3, 5.6, SHR[2] - .4, SHR[3] + .3, GF, lambda x, z: True, 'basalt', depth=1.2, length=(1.1, 2.)); sheet(p, (-5.6, 5.7), (SHR[2] - .6, SHR[3] + .6), lambda X, Z: GF - .085, 'basalt', True)
    px, pz = 0., 145.5
    p.lathe(px, pz, [(1.6, GF), (1.6, GF + .14), (1.4, GF + .16)], 10, 'pale', amt=.01); p.lathe(px, pz, [(.62, GF + .14), (.6, GF + .3), (.42, GF + .42), (.36, GF + .85), (.5, GF + 1.0), (.56, GF + 1.1), (.02, GF + 1.1)], 8, 'pale', amt=.012, sq=.4)
    for i in range(11):
        a = i * 2 * math.pi / 11 + .2; r = 2.1 + .25 * (i % 2)
        if math.sin(a) < -.55 or (math.cos(a) > .6 and abs(math.sin(a)) < .6): continue
        void_crystal(p, (px + r * math.cos(a), GF - .1, pz + r * math.sin(a)), (.3 * math.cos(a), 1, .3 * math.sin(a)), .7 + .5 * ((i * 7) % 5) / 4., 2, spread=.3)
    p.strip([(.3 * math.sin(z * 2.), GF + SHH - .1, z) for z in np.linspace(143., 148., 9)], (0, -1, 0), .3, 'vein', lift=.12)
    for s in (-1, 1): p.block(5., 5.6, GF, GF + 4., 145.5 + s * 1.7 - (.5 if s < 0 else 0), 145.5 + s * 1.7 + (.5 if s > 0 else 0), 'pale', cell=1.8, r=.05, faces='xyYZ', chip=.5)
    p.block(5., 5.6, GF + 4., GF + 4.6, 143.3, 147.7, 'pale', cell=1.8, r=.05, faces='xyYzZ', chip=.5)
    LS = rect_loop(5.6, 9., 143.8, 147.2, step=1.7)
    shell(p, LS, GF, .05, 7, 'basalt', True, .3, .2, 1.6, holes=(door_z(5.6, 145.5, 1.75, GF, GF + 4.),), seed=93, flute=.8)
    sheet(p, (5., 9.1), (143.7, 147.3), lambda X, Z: GF - .0, 'basalt', True)
    for s in (-1, 1): p.strip([(8.95, y, 145.5 + s * .9) for y in np.linspace(GF + .5, -.5, 10)], (-1, 0, 0), .16, 'vein', lift=.0)


# ---------------------------------------------------------------- the small moving parts
def slab_part(p):
    """one pull slab, 5 by 5 m, its top at 0: a paved top, a rough keel of stone under it"""
    g = p.g
    p.block(-2.5, 2.5, -.6, 0., -2.5, 2.5, 'basalt', cell=1.7, r=.06, faces='xXyYZ', chip=1.2, amt=.03)
    for (a, b, c, d) in ((-2.1, 2.1, -2.1, -1.75), (-2.1, 2.1, 1.75, 2.1), (-2.1, -1.75, -1.75, 1.75), (1.75, 2.1, -1.75, 1.75)): p.cube(a, b, 0., .06, c, d, 'basalt', faces='xXzZY')
    p.lathe(0., 0., [(.9, .0), (.9, .07), (.55, .07), (.5, .0)], 8, 'basalt', amt=0, smooth=False)
    A = np.arange(10) * 2 * math.pi / 10; V = [(2.4 * math.cos(a) * 1.05, -.6, 2.4 * math.sin(a) * 1.05) for a in A] + [(1.5 * math.cos(a + .3), -1.3 - .3 * math.sin(a * 2), 1.5 * math.sin(a + .3)) for a in A] + [(.3, -2.3, -.2)]
    p.add(V, [(j, (j + 1) % 10, 10 + (j + 1) % 10, 10 + j) for j in range(10)] + [(10 + j, 10 + (j + 1) % 10, 20) for j in range(10)], 'basalt', True, out=(0, .5, 0))
def wall_part(p):
    """the cracked wall: stones of a ruined curtain, 5.8 wide along z, 5.2 high, standing on its own middle bottom"""
    g = p.g; h = WALL[4]; w = WALL[5] / 2; rows = ((0., 1.4), (1.4, 2.7), (2.7, 3.9), (3.9, h))
    for i, (y0, y1) in enumerate(rows):
        z = -w
        while z < w - .1:
            L = min(g.uniform(1.2, 2.1), w - z); L = w - z if w - z - L < .5 else L
            if not (i == 3 and g.random() < .3): p.block(-.35 + g.uniform(-.04, .04), .35 + g.uniform(-.04, .04), y0 + .02, y1 - .02 - (g.uniform(0, .5) if i == 3 else 0), z + .03, z + L - .03, 'basalt', cell=1.2, r=.05, faces='xXyYzZ', chip=1.2, amt=.03)
            z += L
def door_part(p):
    """a door stone, 3.4 wide, 4.5 high and 0.9 thick, standing on its own middle bottom: the ring is cut into both faces"""
    p.block(-HW, HW, 0., 4.5, -.4, .4, 'basalt', cell=1.5, r=.06, faces='xXyYZ', chip=.8, amt=.02)
    for s in (-1, 1):
        A = [a for a in np.arange(0, 361, 20.) if not 20 < a < 70]; P = [(1.15 * math.cos(math.radians(a)) * s, 2.5 + 1.15 * math.sin(math.radians(a)), s * .42) for a in A if a > 60] + [(1.15 * math.cos(math.radians(a)) * s, 2.5 + 1.15 * math.sin(math.radians(a)), s * .42) for a in A if a < 30]
        p.tube(P, .13, 5, 'basalt', smooth=False)
        for y in (.5, 4.1): p.cube(-HW + .2, HW - .2, y, y + .14, s * .4 - .05, s * .4 + .05, 'basalt', faces='yYzZ')
def dune_part(p):
    """the sand that lies before the way out of the wheel room: standing on the floor, the wall behind it at +0.7"""
    A = np.linspace(math.pi, 2 * math.pi, 15); V = []
    for (r, y) in ((5.6, 0.), (4.4, 1.2), (3., 3.2), (1.6, 4.9), (.15, 5.7)):
        for a in A: V.append((r * math.cos(a), y, r * .62 * math.sin(a) + .7))
    V = np.array(V); V[:, 1] += .12 * fbm(V * .7, 1., 2) * (V[:, 1] > .1); p.add(V, [(i * 15 + j, (i + 1) * 15 + j, (i + 1) * 15 + j + 1, i * 15 + j + 1) for i in range(4) for j in range(14)], 'sand', True, out=(0, -4., 6.))
def lift_part(p):
    """the lift stone, its top at 0"""
    s = LIFT[2] / 2; p.block(-s, s, -.6, 0., -s, s, 'basalt', cell=1.4, r=.05, faces='xXyYZ', chip=.8, amt=.02); p.lathe(0., 0., [(1.2, 0.), (1.2, .05), (.95, .05), (.9, 0.)], 12, 'basalt', amt=0, smooth=False)
def stone_part(p):
    """one small stone of those that fall upward"""
    p.blob((0., 0., 0.), (.5, .42, .38), 'basalt', seed=3.)
def far_part(p):
    ring_part(p, True)
    for (th, r, dy, size) in DRIFT: c = ring_at(th, r) + (0, dy, 0); s = size * 1.25; p.cube(c[0] - s, c[0] + s, c[1] - s * .7, c[1] + s * .7, c[2] - s * .8, c[2] + s * .8, 'basalt'); p.cube(c[0] - s * .5, c[0] + s * .5, c[1] - s * 1.5, c[1] - s * .7, c[2] - s * .5, c[2] + s * .5, 'vein')
    p.cube(PARK[4][0] - 2.5, PARK[4][0] + 2.5, PARK[4][1] - 1.2, PARK[4][1], PARK[4][2] - 2.5, PARK[4][2] + 2.5, 'basalt')
    p.cube(-4.5, 4.5, -2., 3.4, NAVE[0], NAVE[1], 'basalt', faces='xXzZY'); disc(p, (0., 4., 30.), 2.6, 'vein', 8)
    for k in KNOT[::2]: p.cube(k[0] - .5, k[0] + .5, k[1] - .6, k[1] + .8, k[2] - .5, k[2] + .5, 'vein')


# ---------------------------------------------------------------- the table the game reads
def pool_field(P):
    L = np.full(len(P), .40)
    for (x, y, z, r, s) in POOLS: L += s / (1 + (((P - (x, y, z)) ** 2).sum(1)) / (r * r))
    return np.clip(L, 0, 1)


def emit(path, tris):
    o = ['// Made by tools/look/blender/place_tide.py. Do not change it by hand: change the script and run it again.', 'using UnityEngine;', '', 'namespace NeonSyndicate', '{',
         '    /// <summary>The numbers of the Tidegrave in its own frame: origin at the head of the jetty on the rim of the pit, x across, y up, z goes in, metres.</summary>', '    public static partial class PlaceTidePlan', '    {',
         '        /// <summary>Numbers kept for each solid box: middle (3), size (3), turn about the upright axis, tilt about its own x axis.</summary>', '        public const int SolidStride = 8;',
         '        public const float DoorHalf = %s, PitRadius = %s, PitFloor = %s, PitZ = %s, SlabTop = %s, SlabSide = 5f, SlabThick = 0.6f;' % tuple(f(v) for v in (HW, PITR, PITY, PITC[1], SLABY)),
         '        public const float WheelRadius = %s, WheelFloor = %s, WheelZ = %s, BreachRadius = %s, BreachFloor = %s, GuardianRadius = %s, GuardianFloor = %s, StoneRadius = %s, LiftSide = %s;' % tuple(f(v) for v in (WR, WF, WC[1], BR, BF, GR, GF, STONE_R, LIFT[2])),
         '        public const float RingTurn = %s, RingOuter = %s, RingInner = %s, RingDepth = %s, NaveFrom = %s, NaveTo = %s;' % tuple(f(v) for v in (RA, RO, RI, RD, NAVE[0], NAVE[1])),
         '        /// <summary>Triangles of the near parts as they were made (the slabs and doors counted as often as they stand), and of the far shape.</summary>', '        public const int NearTriangles = %d, FarTriangles = %d;' % tris]
    for q in POINTS: o.append('        public static readonly Vector3 %s = new Vector3(%s, %s, %s);' % (q[0], f(q[1]), f(q[2]), f(q[3])))
    def arr(doc, name, rows, note=None):
        o.extend(['        /// <summary>%s</summary>' % doc, '        public static readonly float[] %s =' % name, '        {'])
        for i, r in enumerate(rows): o.append('            ' + ', '.join(f(v) for v in r) + ',' + ('   // ' + note[i] if note else ''))
        o.append('        };')
    arr('Every solid box that never moves (%d).' % len(SOL), 'SolidData', [s[1:] for s in SOL], [s[0] for s in SOL])
    arr('The five doors (gate, wheel exit, breach exit, shrine door, lift grille): middle (3) and size (3) when shut.', 'DoorData', DOORS)
    arr('Lights: place (3), range, strength, 1 when it throws shadows.', 'LightData', LIGHTS)
    arr('Soft glows: middle (3), half size to the right (3), half size up (3), strength, colour (0 violet, 1 pale, 2 sand), 1 when it is inside.', 'GlowData', [tuple(c) + tuple(r) + tuple(u) + (s, col, zone) for c, r, u, s, col, zone in CARDS])
    arr('The five pull slabs: where the middle of the top ends up (3), where it waits (3).', 'SlabData', [(DOCK[i][0], SLABY, DOCK[i][1]) + PARK[i] for i in range(5)])
    arr('The knot of each slab: one strikes it and the slab comes.', 'KnotData', KNOT)
    arr('The cracked wall before the fourth slab: middle of its foot (3), size (3).', 'WallData', [(WALL[0], WALL[1], WALL[2], WALL[3], WALL[4], WALL[5])])
    arr('The four tide stones in the order of the wheel (Ember, Glass, Storm, Void): place of the foot (3).', 'StoneData', [(WC[0] + STONE_R * math.cos(math.radians(a)), WF, WC[1] + STONE_R * math.sin(math.radians(a))) for a in STONE_A])
    arr('Stones adrift over the break of the ring: place (3), size.', 'DriftData', [tuple(ring_at(th, r) + (0, dy, 0)) + (size,) for (th, r, dy, size) in DRIFT])
    o += ['        /// <summary>Where he wakes: on the jetty, at the foot of the stair, inside the guardian door.</summary>', '        public static readonly float[] LampData = { %s };' % ', '.join(f(v) for l in LAMPS for v in l)]
    arr('The way of the plan: place (3) and how he gets there (0 walk, 4 through a door, 5 a leap, 6 the lift stone).', 'RouteData', ROUTE)
    o += ['        /// <summary>The objects of the place the object system keeps, in the frame of the place; the ids never change.</summary>', '        public static ObjSpot[] Objects()', '        {', '            return new[]', '            {']
    for k, fam, x, y, z, yaw, i, link in OBJ: o.append('                new ObjSpot { Kind = ObjKind.%s, Family = WarFamily.%s, At = new Vector3(%s, %s, %s), Yaw = %s, Id = %d, Link = %d },' % (k, fam, f(x), f(y), f(z), f(yaw), i, link))
    o += ['            };', '        }', '    }', '}', '']
    with open(path, 'w', encoding='ascii', newline='\n') as fh: fh.write('\n'.join(o))
    print('DATA', path, 'solids', len(SOL), flush=True)


# ---------------------------------------------------------------- pictures
COL = {'basalt': (.030, .029, .037), 'sand': (.60, .47, .30), 'pale': (.60, .56, .50), 'vein': (.20, .06, .42), 'ember': (.4, .05, .02), 'storm': (.1, .42, .42), 'void': (.2, .06, .42), 'glass': (.5, .62, .7)}
GLOW = {'vein': (.56, .22, 1.), 'ember': (1., .27, .05), 'storm': (.2, .93, .86), 'void': (.56, .22, 1.), 'glass': (.68, .9, 1.)}
CARDCOL = ((.56, .22, 1.), (.80, .76, 1.), (.75, .6, .4)); CALM = (.86, .78, 1.)
VIEWS = {  # camera, target, field of view, time, done, the man, slabs in, tide stones lit, wall broken, world light
    'far_day': ((-150, 2, -470), (0, 34, 40), 60, 'day', 0, None, 0, 0, 0), 'far_night': ((-150, 2, -470), (0, 34, 40), 60, 'night', 0, None, 0, 0, 0), 'far_side': ((480, 2, 80), (0, 34, 40), 60, 'day', 0, None, 0, 0, 0),
    'far_done_night': ((-150, 2, -470), (0, 34, 40), 60, 'night', 1, None, 5, 4, 1),
    'mid_day': ((-90, 2, -255), (0, 26, 30), 60, 'day', 0, None, 0, 0, 0), 'mid_night': ((-90, 2, -255), (0, 26, 30), 60, 'night', 0, None, 0, 0, 0),
    'near_day': ((-22, 1.7, -52), (0, 16, 30), 62, 'day', 0, (1.5, 0, -7.), 0, 0, 0), 'near_night': ((-22, 1.7, -52), (0, 16, 30), 62, 'night', 0, (1.5, 0, -7.), 0, 0, 0),
    'way_start': ((-1.5, -.2, -1.6), (5.5, -2.6, 9.), 80, 'day', 0, (1., -2, -.3), 0, 0, 0), 'way_wall': ((-4.6, .1, 10.2), (3.5, -1.6, 21.5), 75, 'day', 0, (1.2, -2, 16.6), 3, 0, 0),
    'way_gate': ((3.8, .0, 19.6), (0, 1., 33.), 75, 'day', 0, (-.6, -2, 28.5), 5, 0, 1), 'way_night': ((-1.5, -.2, -1.6), (5.5, -2.6, 9.), 80, 'night', 0, (1., -2, -.3), 0, 0, 0),
    'stair': ((.6, -.3, 34.7), (0, -9.5, 49.), 72, 'in', 0, (-.8, floor_at(41.2), 41.), 5, 0, 1),
    'wheel_dark': ((1.4, WF + 1.7, 51.6), (-.6, WF + 2.2, 64.), 84, 'in', 0, (3.2, WF, 59.), 5, 0, 1), 'wheel_half': ((1.4, WF + 1.7, 51.6), (-.6, WF + 2.2, 64.), 84, 'in', 0, (3.2, WF, 59.), 5, 2, 1),
    'wheel_solved': ((1.4, WF + 1.7, 51.6), (-.6, WF + 2.2, 64.), 84, 'in', 0, (3.2, WF, 59.), 5, 4, 1),
    'breach': ((-2.4, BF + 1.7, 78.8), (1., BF + 3., 91.), 82, 'in', 0, (3.4, BF, 87.), 5, 4, 1), 'guardian': ((-2.2, GF + 2.6, 110.2), (0., GF + 4., 128.), 82, 'in', 0, (3.5, GF, 121.), 5, 4, 1),
    'pedestal': ((-3.4, GF + 1.7, 142.6), (1.2, GF + 1.6, 146.2), 78, 'in', 0, (-2.3, GF, 146.8), 5, 4, 1), 'lift': ((16., 1.7, 137.), (7.3, .3, 145.5), 62, 'day', 1, (7.9, 0, 145.9), 5, 4, 1),
    'plan': ((0, 400, 70), (0, 0, 70), 0, 'day', 0, None, 5, 0, 0), 'solids': ((-95, 70, -75), (0, -4, 60), 55, 'day', 0, None, 5, 0, 1)}


def pictures(parts, folder, tag, want):
    sc = bpy.context.scene; from mathutils import Vector
    try: sc.render.engine = 'BLENDER_EEVEE'
    except Exception: sc.render.engine = 'BLENDER_EEVEE_NEXT'
    sc.eevee.taa_render_samples = 20; sc.view_settings.view_transform = 'AgX'; sc.view_settings.look = 'AgX - Medium High Contrast'
    try: sc.eevee.use_raytracing = True
    except Exception: pass
    sc.render.resolution_x = 1440; sc.render.resolution_y = 810
    for v in want:
        cam_at, target, fov, when, done, man, way, lit, broken = VIEWS[v]
        for o in list(sc.objects): bpy.data.objects.remove(o)
        night = when == 'night'; inside = when == 'in'; far = v.startswith('far') or v.startswith('mid'); k = 1.7 if night else 1.; violet = CALM if done else GLOW['vein']
        mo = {'basalt': material('basalt', COL['basalt'], rough=.55, bump=.5, cull=True), 'sand': material('sand', COL['sand'], rough=.95, bump=.25, cull=True), 'pale': material('pale', COL['pale'], rough=.8, bump=.3, cull=True),
              'vein': material('vein', COL['vein'], violet, 1.1 * k, rough=.2, shade=False, cull=True)}
        mi = dict(mo); mi['basalt'] = material('basalt inside', (.11, .105, .13), rough=.6, bump=.5, cull=True); mi['vein'] = material('vein inside', COL['vein'], violet, 1.3, rough=.2, shade=False, cull=True)
        if v == 'plan' or v == 'solids': mo = mi = {n: material(n, (.5, .5, .5) if n == 'basalt' else COL[n], rough=.9, shade=True, cull=False) for n in mo}
        if far: put('far', parts['place_tide_far'], mo)
        else:
            put('ring', parts['place_tide_ring'], mo); put('pit', parts['place_tide_pit'], mo)
            for n in ('wheel', 'breach', 'guard'): put(n, parts['place_tide_' + n], mi)
            tm = {}
            for i, n in enumerate(STONE_F): on = i < lit; tm[n] = material(n, COL[n] if on else tuple(c * .22 for c in COL[n]), GLOW[n], 1.1 if on else .02, rough=.15, shade=False, cull=True)
            put('tides', parts['place_tide_tides'], tm)
            for i in range(5): put('slab', parts['place_tide_slab'], mo, (DOCK[i][0], SLABY, DOCK[i][1]) if i < way else PARK[i])
            if not broken: put('wall', parts['place_tide_wall'], mo, WALL[:3])
            for i, d in enumerate(DOORS):
                op = done or (i == 0 and way >= 5) or (i == 1 and lit >= 4) or (inside and i in (2, 3) and v in ('guardian', 'pedestal'))
                if i == 1:
                    if not op: put('dune', parts['place_tide_dune'], mi, (0., WF, WC[1] + WR - .7 - .7))
                elif i == 4:
                    if not op: put('door', parts['place_tide_door'], mi, (d[0], d[1] - d[4] / 2, d[2]), (1, d[4] / 4.5, 1)).rotation_euler = (0, 0, math.radians(90))
                elif not op: put('door', parts['place_tide_door'], mi, (d[0], d[1] - d[4] / 2, d[2]), (1, d[4] / 4.5, 1))
            put('lift', parts['place_tide_lift'], mo, dict(PTS)['LiftHead'] if not inside else dict(PTS)['LiftFoot'])
            # the chain of light from each knot to its waiting slab, the cracks of the wall
            cm = material('chain', (0, 0, 0), GLOW['vein'], 5. * k, shade=False, alpha=.8, soft=True)
            for i in range(way, 5):
                a = np.array(KNOT[i]); b = np.array(PARK[i]) + (0, .5, 0); n = int(np.linalg.norm(b - a) / .9)
                for t in np.linspace(0, 1, n):
                    c = a + (b - a) * t; s = .2 if i > way else .3; simple('mote', [c + (-s, -s, 0), c + (s, -s, 0), c + (s, s, 0), c + (-s, s, 0)], [(0, 1, 2, 3)], cm, uv=True); simple('mote', [c + (0, -s, -s), c + (0, -s, s), c + (0, s, s), c + (0, s, -s)], [(0, 1, 2, 3)], cm, uv=True)
            if way < 5:
                c = np.array(PARK[way]) + (0, .08, 0); hm = material('halo', (0, 0, 0), GLOW['vein'], 4. * k, shade=False, alpha=.7, soft=True); simple('glow', [c + (-1.6, 0, -1.6), c + (1.6, 0, -1.6), c + (1.6, 0, 1.6), c + (-1.6, 0, 1.6)], [(0, 3, 2, 1)], hm, uv=True)
            if not broken:
                g = np.random.default_rng(4); cr = material('wallcrack', (0, 0, 0), GLOW['vein'], 6. * k, shade=False)
                for z0 in (-1.6, .2, 1.5):
                    P = [(WALL[0] - .37, WALL[1] + y, WALL[2] + z0 + g.uniform(-.35, .35)) for y in np.linspace(.3, 4.6, 7)]
                    for a, b in zip(P[:-1], P[1:]): a, b = np.array(a), np.array(b); simple('crack', [a + (0, 0, -.06), a + (0, 0, .06), b + (0, 0, .06), b + (0, 0, -.06)], [(0, 3, 2, 1)], cr)
        if v == 'solids' or v == 'plan':
            sm_ = material('solid', (.2, .5, .9), rough=.6, shade=False, alpha=.42 if v == 'solids' else .5)
            for s in SOL:
                if v == 'plan' and s[0] in ('cap', 'drum cap', 'shrine roof', 'nave roof', 'ring', 'land', 'apron', 'side'): continue
                o = cuboid('s', (-s[4] / 2, -s[5] / 2, -s[6] / 2), (s[4] / 2, s[5] / 2, s[6] / 2), sm_); o.rotation_mode = 'ZXY'; o.location = B(s[1:4]); o.rotation_euler = (math.radians(-s[8]), 0, math.radians(-s[7]))
        # the land, the sky, the sun
        ly = -40. if inside else -5.5
        if v != 'plan': simple('land', [(-1500, ly, -1500), (1500, ly, -1500), (1500, ly, 1500), (-1500, ly, 1500)], [(0, 1, 2, 3)], material('land', (.58, .45, .29), rough=.95, shade=False))
        w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; bg = w.node_tree.nodes['Background']
        bg.inputs['Color'].default_value = (.012, .016, .04, 1) if night else (.30, .46, .80, 1) if not inside else (.5, .48, .62, 1); bg.inputs['Strength'].default_value = .5 if night else .9 if not inside else .16
        if not inside:
            sun = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN')); sc.collection.objects.link(sun); sun.data.energy = .10 if night else 5.5; sun.data.color = (.6, .7, 1.) if night else (1., .93, .82)
            sun.rotation_euler = (math.radians(55), 0, math.radians(-150 if not night else 40)); sun.data.angle = .03
        for (x, y, z, rng, st, sh) in LIGHTS:
            if far or v in ('plan', 'solids'): continue
            l = bpy.data.objects.new('l', bpy.data.lights.new('l', 'POINT')); sc.collection.objects.link(l); l.location = B((x, y, z)); l.data.color = CALM if z > 35 else violet; l.data.energy = st * 124. * 3.; l.data.shadow_soft_size = .3; l.data.use_shadow = bool(sh)   # 124 W for each unit of the game's light, the eye open three times as under ground
        for (c, r, u, s, col, zone) in CARDS:
            if (far and zone) or v in ('plan', 'solids'): continue
            if c[1] > WT - 1 and c[2] == 62. and zone and lit < 0: continue
            c, r, u = np.array(c), np.array(r), np.array(u); cc = CARDCOL[col] if not (done and col == 0) else CALM; gm = material('glow', (0, 0, 0), cc, 2.6 * s * k * (1.6 if (lit >= 4 and c[2] == 62.) else 1.), shade=False, alpha=.6 * s, soft=True)
            simple('glow', [c - r - u, c + r - u, c + r + u, c - r + u], [(0, 1, 2, 3)], gm, uv=True)
        if v not in ('plan', 'solids'):
            # the whirl of sand, the stones that fall upward, the sand that runs up out of the wheel room once it is solved: drawn as plain shapes
            g = np.random.default_rng(5)
            if not done and not inside:
                wm = material('whirl', COL['sand'], COL['sand'], .25 * (.4 if night else 1.), shade=False, alpha=.20, soft=True)
                for i in range(46):
                    a = g.uniform(0, 6.3); r = g.uniform(9, 33); h = g.uniform(-12, 9) - 6 * (r > 30); s = g.uniform(5, 10); c = np.array((PITC[0] + r * math.cos(a), h, PITC[1] + r * math.sin(a))); t = np.array((-math.sin(a), 0, math.cos(a)))
                    simple('whirl', [c - t * s - (0, s * .5, 0), c + t * s - (0, s * .5, 0), c + t * s + (0, s * .5, 0), c - t * s + (0, s * .5, 0)], [(0, 1, 2, 3)], wm, uv=True)
                rk = material('adrift', COL['basalt'], rough=.6, shade=False)
                for i in range(40):
                    a = g.uniform(0, 6.3); r = g.uniform(3, 26) * (1 if i % 3 else .5); c = np.array((PITC[0] + r * math.cos(a), g.uniform(-12, 70) ** 1., PITC[1] + r * math.sin(a))); s = g.uniform(.25, .7) * (2.2 if far else 1.)
                    cuboid('adrift', c - s, c + s * np.array((1, .7, .8)), rk).rotation_euler = tuple(g.uniform(0, 3, 3))
                if far:
                    for (th, r, dy, size) in DRIFT: pass
            if lit >= 4 or done:
                cm = material('column', COL['sand'], (.8, .7, .55), .5, shade=False, alpha=.35, soft=False)
                for a in (0., 1.57): d = np.array((math.cos(a), 0, math.sin(a))); c = np.array((0, WF + .5, 62.)); top = 26. if not inside else 9.2; simple('col', [c - d * 1.1, c + d * 1.1, c + d * 1.7 + (0, top, 0), c - d * 1.7 + (0, top, 0)], [(0, 1, 2, 3)], cm)
        if man is not None: person(man)
        cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.clip_start = .15; cam.data.clip_end = 3000
        if v == 'plan': cam.data.type = 'ORTHO'; cam.data.ortho_scale = 200.; cam.location = B(cam_at); cam.rotation_euler = (0, 0, math.radians(-90))
        else: cam.data.sensor_fit = 'VERTICAL'; cam.data.angle_y = math.radians(fov); cam.location = B(cam_at); cam.rotation_euler = (Vector(B(target)) - Vector(B(cam_at))).to_track_quat('-Z', 'Y').to_euler()
        sc.render.filepath = os.path.join(folder, 'tide_%s_%s.png' % (tag, v)); bpy.ops.render.render(write_still=True); print('PICTURE', sc.render.filepath, flush=True)


PTS = [(q[0], tuple(q[1:])) for q in POINTS]

if __name__ == '__main__':
    a = sys.argv[sys.argv.index('--') + 1:]; out, pv, data = a[0], a[1], a[2]; FAST = '+fast' in a; K.FAST = FAST
    if '+strict' in a:
        import warnings; warnings.simplefilter('error')
    solids(); parts = {}
    def mk(name, fn, seed, ao=2.4, light=None, bake=True): parts[name] = K.make(name, fn, out, seed, ao=ao, samples=8, light=light, bake=bake)
    mk('place_tide_ring', ring_part, 21, 3.); mk('place_tide_pit', pit_part, 22, 3.)
    mk('place_tide_wheel', wheel_part, 23, light=pool_field); mk('place_tide_tides', tides_part, 24, 1.); mk('place_tide_breach', breach_part, 25, light=pool_field); mk('place_tide_guard', guard_part, 26, light=pool_field)
    mk('place_tide_slab', slab_part, 27, 1.2); mk('place_tide_wall', wall_part, 28, 1.2); mk('place_tide_door', door_part, 29, 1.); mk('place_tide_dune', dune_part, 30, 1.5); mk('place_tide_lift', lift_part, 31, 1.); mk('place_tide_stone', stone_part, 32, 1.)
    K.FARMODE = True; mk('place_tide_far', far_part, 21, bake=False); K.FARMODE = False
    n = {k: len(v[0][1]) for k, v in parts.items()}
    near = sum(v for k, v in n.items() if k not in ('place_tide_far', 'place_tide_stone')) + 4 * n['place_tide_slab'] + 3 * n['place_tide_door'] + 40 * n['place_tide_stone']; far = n['place_tide_far']
    print('TOTAL near', near, 'far', far, 'solids', len(SOL), flush=True)
    if data != '-': emit(data, (near, far))
    if pv != '-':
        os.makedirs(pv, exist_ok=True); tag = next((x[5:] for x in a if x.startswith('+tag=')), 'r1'); want = next((x[6:].split(',') for x in a if x.startswith('+view=')), list(VIEWS))
        pictures(parts, pv, tag, want)
    print('DONE', flush=True)
