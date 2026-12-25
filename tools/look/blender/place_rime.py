"""Rimehollow, fifth of the six hidden places: a horn of grey stone 50 m high with a frozen fall of blue ice down its
face and a fire alive inside the ice, a stone butte with four ice ledges before it, and a row of rooms inside the horn
and the ridge behind it. Run inside Blender:
  blender -b --factory-startup -t 4 -P place_rime.py -- <Resources/Look/Kit or -> <picture folder or -> <PlaceRime.Data.cs or -> [+fast] [+view=a,b] [+tag=r1]
Frame of the design: origin = where he arrives at the front edge of the plinth; x across, y up, z goes in.
This script is the one source of the numbers: it makes the meshes (place_rime_*.bytes), the pictures, the table of
solid boxes, doors, lights and objects the game reads (Gameplay/Places/PlaceRime.Data.cs), and it walks the way of the
plan over the solid boxes before it writes anything. The mesh tools are those of place_base.py and place_tide.py."""
import bpy, sys, os, math, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import kitlib, place_base as K, place_tide as T, place_columns as BC
from kitlib import fbm
from place_base import Part, shell, lid, sheet, grid, dome, tunnel, slabs, slabs_round, circ_loop, rect_loop, poly_loop, mass, door_x, box_hole, sm, B, material, put, cuboid, person, f

# ---------------------------------------------------------------- the plan (metres)
HW = 1.7                                      # half the width of every door
TIER = (3., 5.25, 7.5, 9.75); RISE = 8.5      # the face of each tier; every ledge is 2.25 m deep and 8.5 m above the last
BTOP = RISE * 4
# The stone outside stands in columns of basalt. Zones: x0, x1, z0, z1, foot, top; every zone is also a solid box.
# The butte: the four tiers he climbs, then groups that broke off at other heights, a crown, and stumps round the foot.
BZ = ((-25.2, -12.8, TIER[0], 24., 0., RISE), (-25.2, -12.8, TIER[1], 22.5, 0., RISE * 2), (-25.2, -12.8, TIER[2], 21.4, 0., RISE * 3), (-24.6, -13.2, TIER[3], 20.2, 0., BTOP),
      (-28.6, -25.2, 1.9, 7., 0., 13.4), (-28., -25.2, 7., 12., 0., 21.2), (-27.6, -25.2, 12., 19.4, 0., 29.6), (-31.4, -28.6, 4.4, 9.6, 0., 6.8), (-31., -28., 9.6, 15.8, 0., 15.6),
      (-30.2, -27.6, 15.8, 22., 0., 10.2), (-27.6, -25.2, 19.4, 24.6, 0., 18.), (-33.4, -31., 8.6, 14., 0., 4.), (-32., -30.2, 15.8, 20.4, 0., 5.2), (-30.4, -28.6, 1.2, 4.4, 0., 3.6),
      (-12.8, -9.8, 2.7, 5.4, 0., 5.6), (-12.8, -10.2, 5.4, 9.6, 0., 13.2), (-12.8, -10.6, 9.6, 15., 0., 22.4), (-12.8, -11., 15., 20.6, 0., 30.2), (-9.8, -7.6, 4., 8.6, 0., 3.2),
      (-10.2, -7.8, 8.6, 14., 0., 9.6), (-10.6, -8.4, 14., 19.4, 0., 16.4), (-12.8, -8.8, 20.6, 24.6, 0., 11.4), (-8.4, -6.6, 15., 20., 0., 5.),
      (-24., -18., 20.2, 23.4, 0., 28.4), (-18., -13., 20.2, 22.6, 0., 23.), (-22., -15., 23.4, 26., 0., 14.8), (-27.6, -22., 24., 26.8, 0., 7.6), (-15., -10., 24., 26.6, 0., 4.6), (-19.5, -15.5, 26., 28., 0., 5.8),
      (-24.6, -22.6, 10.8, 15.4, 0., 37.2), (-24.6, -23., 15.4, 20.2, 0., 40.), (-14.8, -13.2, 10.8, 14.6, 0., 36.6))
# The horn: the core over the rooms (31 m), pipes of other heights round it, the shoulders that hang over the fall, the crown.
HCORE = (-15.6, 15.6, 58.6, 90., 0., 31.)
HZ = ((15.6, 19.2, 58.6, 65.5, 0., 27.5), (15.6, 19.2, 65.5, 73., 0., 34.5), (15.6, 19.2, 73., 80., 0., 30.), (15.6, 19.2, 80., 86.5, 0., 25.), (15.6, 19.2, 86.5, 93.2, 0., 19.),
      (-19.2, -15.6, 58.6, 63.5, 0., 22.), (-19.2, -15.6, 63.5, 71., 0., 29.), (-19.2, -15.6, 71., 78., 0., 36.), (-19.2, -15.6, 78., 85.5, 0., 27.), (-19.2, -15.6, 85.5, 93.2, 0., 21.),
      (-15.6, -4.5, 90., 93.2, 0., 26.), (-4.5, 4.5, 90., 93.2, 0., 32.5), (4.5, 15.6, 90., 93.2, 0., 28.5),
      (-15.6, -11., 57.2, 65., 31., 41.5), (-15.6, -11., 65., 73.5, 31., 45.), (-15.6, -11., 73.5, 82., 31., 38.), (-15.6, -11., 82., 90., 31., 34.5),
      (11., 15.6, 57.2, 63.5, 31., 38.), (11., 15.6, 63.5, 72., 31., 43.5), (11., 15.6, 72., 80., 31., 40.), (11., 15.6, 80., 90., 31., 35.5),
      (-11., -3., 84., 90., 31., 38.), (-3., 4., 84., 90., 31., 41.), (4., 11., 84., 90., 31., 37.),
      (-11., -5.5, 57.2, 66., 31., 47.5), (5.5, 11., 57.2, 66., 31., 45.), (-5.5, 5.5, 57.2, 70., 31., 50.), (-11., -4., 66., 76., 31., 49.), (4., 11., 66., 76., 31., 47.), (-4., 4., 70., 78., 31., 47.5),
      (-11., 0., 76., 84., 31., 43.), (0., 11., 76., 84., 31., 44.5),
      (-5.6, -2., 53.4, 61., 46.2, 54.), (-2., 2., 53.4, 62., 46.2, 57.5), (2., 5.6, 53.4, 60., 46.2, 55.), (-3.5, 3.5, 62., 68., 48., 53.),
      (13.6, 17., 56., 58.6, 0., 9.), (17., 19.2, 57., 58.6, 0., 14.), (-17.6, -13.6, 56., 58.6, 0., 6.4), (-19.2, -17.6, 57., 58.6, 0., 12.),
      (19.2, 21.6, 61., 68., 0., 7.6), (19.2, 22., 68., 76., 0., 23.4), (19.2, 21., 76., 83., 0., 5.), (22., 23.8, 69., 75., 0., 3.6),
      (-21.8, -19.2, 60., 66., 0., 11.6), (-22.4, -19.2, 66., 73., 0., 5.8), (-21.6, -19.2, 73., 81., 0., 25.4), (-23.8, -21.8, 61., 66., 0., 3.), (15., 19.2, 93.2, 95.4, 0., 8.4), (-19.2, -12., 93.2, 95.6, 0., 6.2))
TAKE = (-19., BTOP, 18.4)                      # where he leaves the butte
FZ = 59.                                      # the front face of the horn at its foot
HC, HR = (0., 76.), 14.                       # the hollow (the breach room): middle, radius
HTOP, HWALL = 12., 7.                         # its vault and where the wall ends
GY = (19.5, 16.9, 14.3)                       # the three terraces of the gallery
GZ = (62., 90.); GHW = 4.5; GROOF = 27.3      # the gallery: along z, half width, its roof
HOLE = (3.75, 19.5, 27.)                      # the hole in the fall: half width, sill, top
PORCH = 55.5                                  # the lip of the porch
DA, DB = (70., 71.2), (80.4, 81.6)            # the walls of the two ice doors
SA, SB = (71.2, 74.4), (81.6, 84.8)           # the two flights of eight steps
STEP = .325
BRAZ = ((0., GY[0], 67.2), (0., GY[1], 76.3), (0., GY[1], 78.9), (0., GY[2], 86.3), (0., GY[2], 88.4))
SRC = (2.7, GY[0], 64.3)                      # the great fire that never goes out
STILL = (-3.2, GY[0], 63.6)                   # the cold stone that makes the line dark again
WIND = (-4.2, GY[1] + 1.6, 78.9)              # the mouth of the Void wind (strike it with Storm)
LAND = (93., 96.)                            # the landing behind the gallery
LANE = (5., 9.)                               # the lane of the long stair
STAIR = (96., 111.9, 44)                     # from (high), to (low), steps
JUN = (111.9, 116.4); JM = 114.15                          # the junction room at the foot of the stair
GC, GR, GTOP, GWALL = (0., 133.4), 14., 13., 7.; GD = 7.   # GD: how far behind the middle the guardian's dais lies
SHR = (-5., 5., 150.4, 156.9); SHH = 7.
PED = (0., 154.2)
# The ridge behind the horn: over the stair, the bastion round the guardian's hall (radius and top of its two steps), the shrine, and what stands higher.
RTAIL = ((-3.5, 10.5, 93.2, 117.4, 0., 21.),)
RROUND = ((17.2, 14.4), (14.2, 17.))
RSHRINE = ((-7., 7., 150., 158.4, 0., 8.5),)
RTOP = ((-3.5, 1.6, 93.2, 100., 21., 25.4), (1.6, 6.2, 93.2, 98.4, 21., 28.), (6.2, 10.5, 93.2, 101.4, 21., 23.6), (3.4, 8.6, 101.4, 108., 21., 24.2), (-3.5, 1., 104., 110., 21., 22.8),
        (-6., -1., 124., 130., 17., 19.6), (3., 8., 135., 141., 17., 19.), (-10., -5., 137., 143., 17., 18.4), (-7., -3.6, 154.6, 158.4, 8.5, 11.4), (4., 7., 152.6, 158.4, 8.5, 10.))
def disc(c, r, top, n=18):
    """zones that fill a circle"""
    out = []
    for i in range(n):
        za, zb = c[1] - r + 2 * r * i / n, c[1] - r + 2 * r * (i + 1) / n; w = math.sqrt(max(.01, r * r - ((za + zb) / 2 - c[1]) ** 2)); out.append((c[0] - w, c[0] + w, za, zb, 0., top))
    return tuple(out)
OUT = ((-35, -1), (35, -1), (35, 159), (-35, 159))
FAST = False


def zf(y):
    """the front face of the horn: it leans out over the fall"""
    return FZ - 2.2 * min(1., max(0., y) / 46.)
def half_fall(y):
    """half the width of the ice at a height"""
    return 6. + 6.5 * (1 - min(1., y / 48.)) ** 1.4
def z_ice(y):
    """the face of the ice: a mound at the foot, a thin sheet higher up"""
    return zf(y) - .8 - 4.2 * max(0., 1 - y / 11.) ** 2
def floor_gallery(z):
    if z < SA[0]: return GY[0]
    if z < SA[1]: return GY[0] - STEP * min(7, math.floor((z - SA[0]) / .4 + 1e-6))
    if z < SB[0]: return GY[1]
    if z < SB[1]: return GY[1] - STEP * min(7, math.floor((z - SB[0]) / .4 + 1e-6))
    return GY[2]
def floor_stair(z):
    run = (STAIR[1] - STAIR[0]) / STAIR[2]
    return GY[2] - STEP * min(STAIR[2] - 1, max(0, math.floor((z - STAIR[0]) / run + 1e-6))) if z < STAIR[1] else 0.
def simple(name, V, F, mat, uv=False):
    o = K.simple(name, V, F, mat, uv); o.visible_shadow = name not in ('mote', 'glow', 'ray', 'col'); return o


# ---------------------------------------------------------------- solid boxes
SOL = K.SOL
box, rbox, steps, slab12 = K.box, K.rbox, K.steps, K.slab12


def solids():
    box('plinth', -35, 35, -22, 0, -1, 159)
    # the butte: four tiers, each 8 m higher and 1.8 m further back
    for q in BZ: box('butte', q[0], q[1], q[4], q[5], q[2], q[3])
    # the foot of the fall: ice either side of the sealed door, and over it
    for s in (-1, 1): box('fall foot', min(s * HW, s * 11.), max(s * HW, s * 11.), 0, 6., 55., FZ)
    box('fall foot', -HW, HW, 5., 6., 55., FZ)
    # the hollow in its drum, the rock round it, the slab that carries the gallery
    T.round_room('hollow', HC, HR, 3., -2., HTOP + .2, ((-1, FZ, 0., 5.), (1, 93., 0., 5.)))
    for sx in (-1, 1):
        box('horn foot', min(sx * 16.5, sx * 19.), max(sx * 16.5, sx * 19.), 0, HTOP + .2, FZ, 93.)
        for (za, zb) in ((FZ, 65.), (87., 93.)): box('horn foot', min(sx * 9.5, sx * 19.), max(sx * 9.5, sx * 19.), 0, HTOP + .2, za, zb)
    box('cap', -19, 19, HTOP + .2, GY[2], FZ, 93.)
    # the gallery: three terraces, two flights, the walls of the two ice doors, the hole in front, the door at its end
    box('terrace', -GHW, GHW, GY[2], GY[0], FZ, SA[0]); steps('flight', -GHW, GHW, SA[1], SA[0], GY[1], STEP, 8)
    box('terrace', -GHW, GHW, GY[2], GY[1], SA[0], SB[0]); steps('flight', -GHW, GHW, SB[1], SB[0], GY[2], STEP, 8)
    for sx in (-1, 1):
        box('horn', min(sx * GHW, sx * 15.6), max(sx * GHW, sx * 15.6), GY[2], HCORE[5], FZ - .6, 90.)
        box('hole jamb', min(sx * HOLE[0], sx * GHW), max(sx * HOLE[0], sx * GHW), GY[0], GROOF, FZ - .6, FZ + 1.5)
        for (d, fl) in ((DA, GY[0]), (DB, GY[1])): box('ice door wall', min(sx * HW, sx * GHW), max(sx * HW, sx * GHW), fl, GROOF, d[0], d[1])
        box('end wall', min(sx * HW, sx * GHW), max(sx * HW, sx * GHW), GY[2], GROOF, GZ[1], 93.)
    box('hole lintel', -GHW, GHW, HOLE[2], GROOF, FZ - 1.4, FZ + 1.5)
    for (d, fl) in ((DA, GY[0]), (DB, GY[1])): box('ice door wall', -HW, HW, fl + 5., GROOF, d[0], d[1])
    box('end wall', -HW, HW, GY[2] + 5., GROOF, GZ[1], 93.)
    box('horn', -GHW, GHW, GROOF, HCORE[5], FZ - 1.4, 90.)
    for q in HZ:   # over the rooms a pipe begins at the slab that carries them, outside at the ground
        over = q[4] == 0. and q[3] > FZ and max(abs(q[0]), abs(q[1])) < 19.3 and q[2] < 93.; box('horn', q[0], q[1], (GROOF if q[1] == 4.5 else GY[2]) if over else q[4], q[5], q[2], q[3])
    box('porch', -GHW, GHW, GY[0] - 1.2, GY[0], PORCH, FZ)
    for b in BRAZ: box('brazier', b[0] - .45, b[0] + .45, b[1], b[1] + .9, b[2] - .45, b[2] + .45)
    box('great fire', SRC[0] - .8, SRC[0] + .8, SRC[1], SRC[1] + 1., SRC[2] - .8, SRC[2] + .8)
    box('cold stone', STILL[0] - .45, STILL[0] + .45, STILL[1], STILL[1] + 1., STILL[2] - .45, STILL[2] + .45)
    # behind the horn: the landing, the long stair in its lane, the passage under the landing, the junction
    box('passage wall', -3.5, -HW, 0, 5., 93., JUN[0]); box('passage wall', HW, LANE[0], 0, 5., 93., JUN[0])
    box('landing', -3.5, LANE[0], 5., GY[2], 93., LAND[1]); box('landing', LANE[0], LANE[1], 0, GY[2], 93., LAND[1])
    box('landing wall', -3.5, -2., GY[2], GY[2] + 5., 93., LAND[1]); box('landing roof', -3.5, 10.5, GY[2] + 5., 21., 93., LAND[1])
    box('tail', -3.5, LANE[0], 5., 21., LAND[1], JUN[0])
    steps('stair', LANE[0], LANE[1], STAIR[1], STAIR[0], 0., STEP, STAIR[2])
    box('lane wall', LANE[1], 10.5, 0, 21., 93., JUN[1])
    n = 4; seg = (STAIR[1] - STAIR[0]) / n
    for i in range(n): za = STAIR[0] + seg * i; box('stair roof', LANE[0], LANE[1], floor_stair(za + .01) + STEP + 4.6, 21., za, za + seg)
    box('junction roof', -3.5, 10.5, 5.5, 21., JUN[0], JUN[1]); box('junction wall', -3.5, -2., 0, 5.5, JUN[0], JUN[1]); box('junction wall', -2., -HW, 5., 5.5, 93., JUN[1])
    box('junction wall', HW, LANE[0], 5., 5.5, JUN[0], JUN[1])
    # the guardian's hall, the shrine
    T.round_room('guardian', GC, GR, 3., -2., GTOP + .2, ((-1, JUN[1], 0., 5.), (1, SHR[2], 0., 5.)))
    slab12('guardian cap', GC, RROUND[0][0], GTOP + .2, RROUND[0][1]); slab12('guardian cap', GC, RROUND[1][0], RROUND[0][1], RROUND[1][1])
    for q in RTOP: box('ridge', q[0], q[1], q[4], q[5], q[2], q[3])
    box('junction wall', 6.2, 10.5, 0, 5.5, JUN[1], JUN[1] + 2.)
    slab12('dais', (GC[0], GC[1] + GD), 3.5, 0., .3)
    for k in range(6): t = math.radians(k * 60.); rbox('pillar', GC[0] + (GR - 2.6) * math.cos(t), GTOP / 2, GC[1] + (GR - 2.6) * math.sin(t), 1.7, GTOP, 1.7, k * 60.)
    box('shrine wall', -7, -5, 0, SHH + 1.5, SHR[2], SHR[3] + 1.5); box('shrine wall', 5, 7, 0, SHH + 1.5, SHR[2], SHR[3] + 1.5); box('shrine wall', -7, 7, 0, SHH + 1.5, SHR[3], SHR[3] + 1.5)
    for sx in (-3.2, 3.2): box('shrine bowl', sx - .4, sx + .4, 0, .8, SHR[3] - 1.3, SHR[3] - .5)
    box('shrine roof', -5, 5, SHH, SHH + 1.5, SHR[2], SHR[3]); box('pedestal', PED[0] - .6, PED[0] + .6, 0, 1.1, PED[1] - .6, PED[1] + .6)


# the five doors: middle x y z, size x y z (the ice at the foot of the fall, the end of the gallery, the guardian's door, the shrine door, the inner ice of the fall)
DOORS = ((0., 2.5, FZ + .5, 2 * HW, 5., .8), (0., GY[2] + 2.5, GZ[1] + .45, 2 * HW, 5., .9), (0., 2.5, JUN[1] + .6, 2 * HW, 5., .9), (0., 2.5, GC[1] + GR + .6, 2 * HW, 5., .9), (0., 2.5, FZ + 2.4, 2 * HW, 5., .8))
# the two Glass ice doors of the gallery: middle x y z, size
ICE = ((0., GY[0] + 2.5, (DA[0] + DA[1]) / 2, 2 * HW, 5., .9), (0., GY[1] + 2.5, (DB[0] + DB[1]) / 2, 2 * HW, 5., .9))
# lights: x y z, range, strength, shadows (six, one with shadows)
LIGHTS = ((1.2, GY[0] + 3.2, 61.5, 12., 1.6, 0), (0., GY[1] + 5., 79., 14., 1.4, 0), (0., 6.5, HC[1], 20., 2.2, 0), (3.5, 3.8, JM, 12., 1.6, 0), (0., 8.5, GC[1], 20., 2.5, 1), (0., 4.2, PED[1], 10., 1.8, 0))
# light painted into the stone of the rooms: x y z, reach, strength
POOLS = ((0., GY[0] + 2., 61., 7., .9), (0., GY[0], 66., 6., .7), (0., GY[1], 77.5, 7., .7), (0., GY[2], 87.5, 6., .7), (0., GY[1] + 6., 76., 9., .5), (7., GY[2], 94.5, 5., .6), (7., 12., 99., 6., .7), (7., 7., 105., 6., .7), (7., 2., 110., 5., .6),
         (3., 0., JM, 6., .8), (0., 0., 100., 6., .5), (0., 0., HC[1], 11., 1.), (0., 7., HC[1], 9., .6), (0., 2., 64., 6., .8), (0., 2., 88., 5., .5), (0., 0., GC[1], 13., 1.), (0., 9., GC[1], 10., .7), (0., 1., JUN[1] + 2., 5., .5),
         (0., 1., SHR[2] - 1.5, 5., .6), (0., 1.5, PED[1], 5., 1.)) + tuple((c[0] + r * math.cos(math.radians(k * 45.)), 3., c[1] + r * math.sin(math.radians(k * 45.)), 5., .4) for (c, r) in ((HC, HR), (GC, GR)) for k in range(8))
# painted light laid over the picture: middle, half size right, half size up, strength, colour (0 fire, 1 ice blue, 2 daylight), where (0 outside, 1 gallery, 2 hollow and stair, 3 guardian and shrine)
CARDS = (((0., 8.6, GC[1]), (.55, 0, 0), (0, 4.4, 0), .4, 2, 3), ((0., 8.6, GC[1]), (0, 0, .55), (0, 4.4, 0), .4, 2, 3))
LAMPS = ((0., 0., 1.), (0., GY[0], 60.5), (0., 0., JUN[1] + 4.2))
# circles of the ground that stay free of grass and stones: x, z, radius
BARE = ((0., 20., 30.), (0., 76., 36.), (0., 122., 36.), (0., 144., 28.))
# objects the game's own object system keeps: kind, family, x y z, yaw, id, link (the braziers, the ice doors and the wind of the gallery are the place's own)
OBJ = (('ColdBrazier', 'Ember', 4.5, 0., 2.5, 180., 5001, -1), ('Stele', 'Glass', -1.6, 0., 4.2, 180., 5002, -1), ('IcePlug', 'Ember', 9.5, 0., 30., 200., 5003, -1), ('Node', 'Glass', 14., 0., 46., 30., 5004, -1),
       ('ColdBrazier', 'Ember', -8.2, 0., GC[1] + 4., 0., 5005, -1), ('ColdBrazier', 'Ember', 8.2, 0., GC[1] + 4., 0., 5006, -1),
       ('Breakable', 'Glass', 3.2, GY[2], 85.4, 0., 5007, -1), ('Breakable', 'Glass', -9.2, 0., 70., 0., 5008, -1), ('Breakable', 'Glass', 9.4, 0., 82.5, 0., 5009, -1),
       ('Node', 'Ember', -9.4, 0., 83., 120., 5010, -1), ('EchoChest', 'Glass', -3.6, 0., SHR[2] + 1.8, 90., 5011, -1), ('Breakable', 'Glass', 3.6, 0., SHR[3] - 1.5, 0., 5012, -1))
POINTS = (('BreachCentre', 0., 0., HC[1]), ('GuardianCentre', 0., 0., GC[1]), ('GuardianSpawn', 0., .3, GC[1] + GD), ('ShrineSpot', 0., 1.15, PED[1]), ('ShortCutEnd', 0., 0., 50.),
          ('GateOutside', 0., 0., 1.), ('TakeOff',) + TAKE, ('PorchSpot', 0., GY[0], 58.2), ('HoleMiddle', 0., 23., FZ), ('SourceAt', SRC[0], SRC[1] + 1., SRC[2]), ('StillAt', STILL[0], STILL[1] + 1., STILL[2]),
          ('WindAt',) + WIND, ('WindTo', 4.2, GY[1] + 1.6, 78.9), ('FallTop', 0., 49., 56.), ('RibbonAt', 0., 68., 68.), ('HollowCentre', 0., 0., HC[1]), ('GalleryEnd', 0., GY[2], 89.4), ('JunctionSpot', 3.5, 0., JM), ('OculusAt', 0., GTOP, GC[1]))
# the way of the plan: x y z and how he gets THERE (0 walk, 1 a climb straight up, 4 through a door, 7 the glide)
ROUTE = ((0, 0, 1, 0), (-22, 0, 2.5, 0), (-22, RISE, TIER[0] + .7, 1), (-16, RISE, TIER[1] - .5, 0), (-16, RISE * 2, TIER[1] + .7, 1), (-22, RISE * 2, TIER[2] - .5, 0), (-22, RISE * 3, TIER[2] + .7, 1), (-19, RISE * 3, TIER[3] - .5, 0), (-19, BTOP, TIER[3] + .7, 1), TAKE + (0,), (0, GY[0], 58.2, 7),
         (0, GY[0], 63., 0), (2., GY[0], 67.2, 0), (0, GY[0], 69.7, 0), (0, GY[0], 71.4, 4), (0, GY[1], 74.6, 0), (2., GY[1], 76.3, 0), (2., GY[1], 78.9, 0), (0, GY[1], 80.1, 0), (0, GY[1], 81.8, 4), (0, GY[2], 85., 0),
         (2., GY[2], 86.3, 0), (2., GY[2], 88.4, 0), (0, GY[2], 89.6, 0), (0, GY[2], 93.4, 4), (7., GY[2], 94.4, 0), (7., GY[2], 95.8, 0), (7., 0, STAIR[1] + .5, 0), (0, 0, JM, 0), (0, 0, 93.4, 4), (0, 0, 89.6, 4),
         (4., 0, HC[1], 0), (0, 0, 89.6, 0), (0, 0, 93.4, 4), (0, 0, JM, 4), (0, 0, JUN[1] - .4, 0), (0, 0, JUN[1] + 3.5, 4), (4.2, 0, GC[1], 0), (4.6, 0, GC[1] + GD, 0), (0, 0, GC[1] + GR - .4, 0), (0, 0, SHR[2] + .8, 4), (2.5, 0, PED[1], 0),
         (0, 0, SHR[2] + .8, 0), (0, 0, GC[1] + GR - .4, 4), (4.2, 0, GC[1], 0), (0, 0, JUN[1] + 3.5, 0), (0, 0, JUN[1] - .4, 4), (0, 0, JM, 0), (0, 0, 93.4, 4), (0, 0, 89.6, 4), (0, 0, 62.4, 0), (0, 0, 58.6, 4), (0, 0, 54., 4), (0, 0, 30., 0), (0, 0, 1, 0))


# ---------------------------------------------------------------- the walk over the solid boxes (the same maths as the game's test)
BODY_R, BODY_H, STEP_H = .32, 1.78, .4
def _sol(): return np.array([s[1:] for s in SOL], float)
def inside(S, p):
    q = np.array(p) - S[:, :3]; yaw = -np.radians(S[:, 6]); cy, sy = np.cos(yaw), np.sin(yaw); x = q[:, 0] * cy + q[:, 2] * sy; z = -q[:, 0] * sy + q[:, 2] * cy
    return bool(((np.abs(x) < S[:, 3] / 2) & (np.abs(q[:, 1]) < S[:, 4] / 2) & (np.abs(z) < S[:, 5] / 2)).any())
def ground(S, x, z, frm, reach=60.):
    q = np.array((x, 0., z)) - S[:, :3] * (1, 0, 1); yaw = -np.radians(S[:, 6]); cy, sy = np.cos(yaw), np.sin(yaw); lx = q[:, 0] * cy + q[:, 2] * sy; lz = -q[:, 0] * sy + q[:, 2] * cy
    ok = (np.abs(lx) <= S[:, 3] / 2) & (np.abs(lz) <= S[:, 5] / 2); top = S[:, 1] + S[:, 4] / 2; bot = S[:, 1] - S[:, 4] / 2; ok &= (bot <= frm) & (top >= frm - reach)
    return None if not ok.any() else float(np.minimum(top[ok], frm).max())
def blocked(S, feet):
    for y in (feet[1] + STEP_H + .12, feet[1] + 1.05, feet[1] + BODY_H - .05):
        if inside(S, (feet[0], y, feet[2])): return True
        for a in range(8):
            if inside(S, (feet[0] + math.cos(a * math.pi / 4) * BODY_R, y, feet[2] + math.sin(a * math.pi / 4) * BODY_R)): return True
    return False
def check_route():
    S = _sol(); bad = []; at = np.array(ROUTE[0][:3], float)
    def walk(a, b, half, what):
        flat = math.hypot(b[0] - a[0], b[2] - a[2]); n = max(1, math.ceil(flat / .2)); y = a[1]; side = np.array((-(b[2] - a[2]), 0, b[0] - a[0])) / flat if flat > .01 else np.zeros(3)
        for i in range(n + 1):
            t = i / n; x, z = a[0] + (b[0] - a[0]) * t, a[2] + (b[2] - a[2]) * t; h = ground(S, x, z, y + STEP_H + .05)
            if h is None or abs(h - y) > STEP_H: bad.append('%s: step %s at %.1f %.1f %.1f' % (what, h, x, y, z)); return
            y = h
            if blocked(S, (x, y, z)): bad.append('%s: stone at %.1f %.1f %.1f' % (what, x, y, z)); return
            if half > 0 and (blocked(S, np.array((x, y, z)) + side * (half - BODY_R)) or blocked(S, np.array((x, y, z)) - side * (half - BODY_R))): bad.append('%s: narrow at %.1f %.1f' % (what, x, z)); return
        if abs(y - b[1]) > .06: bad.append('%s: arrives at %.2f, not %.2f' % (what, y, b[1]))
    for i, r in enumerate(ROUTE[1:]):
        to = np.array(r[:3], float); mode = r[3]; what = 'leg %d' % (i + 1)
        if mode in (0, 4): walk(at, to, 1.5 if mode == 4 else 0., what)
        elif mode == 1:
            face = next((at[2] + d for d in np.arange(.3, 1.16, .05) if inside(S, (at[0], at[1] + 1., at[2] + d))), None)
            if face is None: bad.append(what + ': no wall')
            else:
                for y in np.arange(at[1] + .3, to[1] - .05, .25):
                    if not inside(S, (at[0], y, face + .15)) or inside(S, (at[0], y, face - .4)): bad.append(what + ': wall broken at %.1f' % y); break
                h = ground(S, to[0], to[2], to[1] + .45)
                if h is None or abs(h - to[1]) > .06 or blocked(S, to) or to[2] - face < .55: bad.append(what + ': no ledge on top')
        elif mode == 7:
            far = math.hypot(to[0] - at[0], to[2] - at[2]); drop = at[1] - to[1]; t = (6.6 + math.sqrt(6.6 ** 2 + 2 * 19.6 * drop)) / 19.6
            if drop * 4. < far + 8.: bad.append(what + ': the glide falls short (%.1f of %.1f)' % (drop * 4., far))
            if 9.8 * t > far - 3.: bad.append(what + ': a plain leap reaches it')
            for k in np.linspace(.04, 1., 40):
                q = at + (to - at) * k; q[1] = max(to[1], at[1] - far * k / 4.) + .1
                if blocked(S, q): bad.append(what + ': stone in the glide at %.1f %.1f %.1f' % tuple(q)); break
            h = ground(S, to[0], to[2], to[1] + .45)
            if h is None or abs(h - to[1]) > .06: bad.append(what + ': nothing to land on')
        at = to
    # every room: a whole floor and four metres over it
    for (c, r, fl, name) in ((HC, HR - 1., 0., 'hollow'), (GC, GR - 1., 0., 'guardian')):
        free = n = 0
        for x in np.arange(-r, r + .01, 1.):
            for z in np.arange(-r, r + .01, 1.):
                if x * x + z * z > r * r: continue
                n += 1; h = ground(S, c[0] + x, c[1] + z, fl + 4.)
                if h is None or h < fl - .01: bad.append(name + ': a hole at %.1f %.1f' % (c[0] + x, c[1] + z)); continue
                if h <= fl + .36 and not blocked(S, (c[0] + x, h, c[1] + z)) and not any(inside(S, (c[0] + x, h + y, c[1] + z)) for y in (2., 3., 4.)): free += 1
        if free < n * .85: bad.append(name + ': only %d of %d free' % (free, n))
    for z in np.arange(GZ[0] + .33, GZ[1] - .2, .5):
        for x in (-3.5, -2., 0., 2., 3.5):
            fl = floor_gallery(z)
            if inside(S, (x, fl + .6, z)): continue   # a wall, a bowl or the great fire stands here
            h = ground(S, x, z, fl + .45)
            if h is None or abs(h - fl) > .01: bad.append('gallery: floor %s, not %.2f at %.1f %.1f' % (h, fl, x, z))
            if any(inside(S, (x, fl + y, z)) for y in (2., 3., 4.)): bad.append('gallery: low roof at %.1f %.1f' % (x, z))
    for o in OBJ:
        h = ground(S, o[2], o[4], o[3] + .45)
        if h is None or abs(h - o[3]) > .06 or inside(S, (o[2], o[3] + .6, o[4])): bad.append('object %d stands badly (%s)' % (o[6], h))
    for l in LIGHTS:
        if inside(S, l[:3]): bad.append('light in stone at %s' % (l[:3],))
    for l in LAMPS:
        if blocked(S, l): bad.append('lamp in stone at %s' % (l,))
    print('ROUTE', 'ok' if not bad else 'BAD', len(ROUTE), 'legs', len(SOL), 'solids', flush=True)
    for b in bad: print('   ', b, flush=True)
    return not bad


# ---------------------------------------------------------------- small mesh tools of this place
def col(p, path, rad, slot='crystal', seg=6):
    """an ice column or icicle: a cut prism along a path (x, y, z points), its radius given at each point"""
    p.tube(path, np.asarray(rad, float), seg, slot, cap=True, smooth=False, twist=p.g.uniform(0, 1.))
def icicles(p, a, b, n, lo=.5, hi=1.6, r=.16, slot='crystal'):
    """icicles hanging in a row from a to b"""
    g = p.g; a, b = np.array(a, float), np.array(b, float)
    for i in range(n):
        q = a + (b - a) * ((i + g.uniform(.2, .8)) / n); h = g.uniform(lo, hi); p.shard(tuple(q), (g.uniform(-.06, .06), -1, g.uniform(-.06, .06)), r * g.uniform(.7, 1.3) * (.6 + .4 * h / hi), h, slot, 5, tip=.75, foot=1.)
def blades(p, at, slot, n=7, h=1.5, r=.2, spread=.45):
    """a fire of blades: narrow leaves that lean apart, the middle one tallest"""
    for k in range(n):
        b = k * 2.4; lean = 0. if k == 0 else spread * (.5 + .5 * ((k * 3) % 4) / 3.); hh = h * (1. if k == 0 else .45 + .4 * ((k * 5) % 7) / 7.)
        q = (at[0] + .5 * r * math.cos(b) * (k > 0), at[1], at[2] + .5 * r * math.sin(b) * (k > 0)); p.shard(q, (lean * math.cos(b), 1., lean * math.sin(b)), r * (1. if k == 0 else .7), hh, slot, 4, tip=.72, foot=.45)
def bowl(p, x, y, z, r=.55, slot='pale', high=.9):
    p.lathe(x, z, [(r * .75, y), (r * .75, y + .12), (r * .42, y + .22), (r * .36, y + high * .6), (r * 1.05, y + high), (r * .8, y + high), (r * .5, y + high - .18), (.02, y + high - .2)], 8, slot, amt=.01, smooth=False)
def fan(p, at, d, side, n, r0, r1, wide, slot='crystal'):
    """the habit of Glass: thin clear blades in a fan"""
    d = np.array(d, float); d /= np.linalg.norm(d); side = np.array(side, float); side /= np.linalg.norm(side)
    for i in range(n):
        t = (i - (n - 1) / 2) / max(1, n - 1); dr = d + side * t * 1.3; h = r0 + (r1 - r0) * (1 - abs(t) * 1.5) * p.g.uniform(.8, 1.1); p.shard(tuple(np.array(at) + side * t * wide), tuple(dr), wide * .22 * p.g.uniform(.8, 1.2), max(r0 * .6, h), slot, 4, tip=.6, foot=.7)
def seam(p, pts, nrm, width=.14, slot='vein'): p.strip(pts, nrm, width, slot, lift=.03)
def foot_seams(p, c, r, y, gaps, n=48, slot='vein'):
    """a line of light at the foot of a round wall"""
    run = []
    for a in np.arange(n + 1) * 360. / n:
        if any(abs((a - g + 180) % 360 - 180) < w for g, w in gaps):
            if len(run) > 2: p.strip(run, [(-(q[0] - c[0]), .0, -(q[2] - c[1])) for q in run], .13, slot, lift=.05)
            run = []; continue
        t = math.radians(a); run.append((c[0] + r * math.cos(t), y, c[1] + r * math.sin(t)))
    if len(run) > 2: p.strip(run, [(-(q[0] - c[0]), .0, -(q[2] - c[1])) for q in run], .13, slot, lift=.05)
def floor_cracks(p, c, r0, r1, y, n, slot='vein', seed=1, wide=.12):
    """cracks of light that run out from a middle (never a ring)"""
    g = np.random.default_rng(seed)
    for k in range(n):
        a = k * 2 * math.pi / n + g.uniform(-.2, .2); P = []
        for r in np.linspace(r0, r1 * g.uniform(.7, 1.), 8): a += g.uniform(-.12, .12); P.append((c[0] + r * math.cos(a), y, c[1] + r * math.sin(a)))
        p.strip(P, (0, 1, 0), wide, slot, lift=.0)
def frame(p, zc, fl, high, face, deep=.5): T.frame(p, zc, fl, high, face, 'pale', deep)


# ---------------------------------------------------------------- part 1: the frozen fall
def leaf(p, x0, y0, h, w, zfn, slot, sway=.5, n=7, free=None):
    """one tongue of the fire: a pointed leaf that sways, flat against the ice behind it"""
    V = []
    for t in np.linspace(0, 1, n):
        cx = x0 + sway * math.sin(t * 3. + x0 * 2.) * t; y = y0 + h * t; half = 0. if t >= 1 else w / 2 * math.sin(math.pi * min(1., t * 1.1 + .1)) ** .8 * (1 - .5 * t)
        V += [(cx - half, y, zfn(cx - half, y)), (cx + half, y, zfn(cx + half, y))]
    p.add(V, [(2 * i, 2 * i + 1, 2 * i + 3, 2 * i + 2) for i in range(n - 1)], slot, False, out=(0, 20, 220), free=None if free is None else np.full(len(V), free))
# the fire inside the ice: tongues (x, foot, height, width) under the hole and in the tall window over it
FLAMES = ((0., 29., 15.5, 3.4), (-1.5, 28.6, 9., 2.), (1.6, 28.8, 10.5, 2.2), (-2.6, 28.4, 5., 1.4), (2.7, 28.4, 5.6, 1.4), (.3, 6.6, 10.6, 3.2), (-1.8, 6.4, 6.4, 2.), (2., 6.4, 7., 2.), (-3.4, 6.2, 3.6, 1.4), (3.5, 6.2, 3.8, 1.4))
def z_back(x, y):
    """the sheet of deep ice behind the columns"""
    return z_ice(y) + .9 * (x / (half_fall(y) + .8)) ** 2 * (1 + y / 30.)
def flames(p, slot='fire', push=.3, n=7, free=None):
    for (x, y, h, w) in FLAMES: leaf(p, x, y, h, w, lambda a, b: z_back(a, b) - push, slot, .55, n, free)


def fall_part(p):
    g = p.g
    # the sheet of deep ice behind the columns, from the foot mound to the lip; open at the hole and at the sealed door
    ys = np.array(sorted(set(list(np.linspace(0, 49, 25)) + [5.2, HOLE[1] - 1.2, HOLE[2] + .6]))); us = np.linspace(-1, 1, 15); V = []; idx = {}
    for i, y in enumerate(ys):
        for j, u in enumerate(us):
            x = u * (half_fall(y) + .8); idx[(i, j)] = len(V); V.append((x, y, z_ice(y) + .9 * u * u * (1 + y / 30.) + .25 * fbm(np.array([[x * .4, y * .3, 3.]]), 1., 2)[0]))
    F = []
    for i in range(len(ys) - 1):
        for j in range(len(us) - 1):
            cx = (V[idx[(i, j)]][0] + V[idx[(i, j + 1)]][0]) / 2; cy = (ys[i] + ys[i + 1]) / 2
            if (abs(cx) < HOLE[0] - .1 and HOLE[1] - 1.2 < cy < HOLE[2] + .6) or (abs(cx) < HW + .1 and cy < 5.2): continue
            F.append((idx[(i, j)], idx[(i, j + 1)], idx[(i + 1, j + 1)], idx[(i + 1, j)]))
    p.add(V, F, 'ice', True, out=(0, 20, 120))
    # the fire inside: it shows in two tall windows of the fall, under the hole and over it
    flames(p)
    # the columns of the fall: they hang from the lip, spread to the foot, and break at the hole and over the door
    N = 21
    for i in range(N):
        u = (i + .5) / N * 2 - 1 + g.uniform(-.02, .02); top = 49.5 - 6. * u * u + g.uniform(-1.2, 1.2); r0 = g.uniform(.55, .95) * (1.25 if i % 3 == 0 else 1.)
        def pt(y, r, push=0.): x = u * (half_fall(y) - .2); return (x + .18 * math.sin(y * .5 + i), y, z_ice(y) + .9 * u * u * (1 + y / 30.) - r * .8 - .15 - push)
        spans = [(0., top)]; mid = abs(u) < .3
        if abs(u * half_fall(23.)) < HOLE[0] + r0: spans = [(0., HOLE[1] - .9 - g.uniform(0, 1.2)), (HOLE[2] + .5 + g.uniform(0, 2.2), top)]
        if abs(u * half_fall(2.)) < HW + r0 * 1.2: spans[0] = (5.6 + g.uniform(0, 1.), spans[0][1])
        if mid:   # the two windows the fire is seen through: stubs of ice above and below them, thin bars across
            spans = [(5.6, 7.6 + g.uniform(0, 1.2)), (15.6 + g.uniform(0, 1.), HOLE[1] - .9), (HOLE[2] + .5, 28.6 + g.uniform(0, 1.6)), (43.5 + g.uniform(0, 2.5), top)]
        for k, (ya, yb) in enumerate(spans):
            if yb - ya < 2.: continue
            Y = np.linspace(ya, yb, max(3, int((yb - ya) / 6.) + 2)); R = r0 * (1.5 - .75 * (Y / 50.)) * (1 + .12 * np.sin(Y * .7 + i * 2.))
            hang = ya > .5 and not (mid and k in (1,)); R[0] = .16 if hang else R[0] * 1.25; R[-1] *= .3 if mid else .55
            if k == 0 and len(spans) > 1: R[-1] = R[-1] * .5
            col(p, [pt(y, r) for y, r in zip(Y, R)], R)
        if mid and i % 2 == 0:   # thin bars of ice before the fire: it burns inside the fall, not on it
            for (ya, yb) in ((7., 16.5), (28., 45.)): Y = np.linspace(ya, yb, 4); R = np.array((.2, .26, .24, .16)); col(p, [pt(y, r, .35) for y, r in zip(Y, R)], R)
        elif i % 2 == 0 and abs(u) < .85:
            ya = 29. + g.uniform(0, 6.); yb = top - g.uniform(2., 7.)
            if yb - ya > 4.: Y = np.linspace(ya, yb, 4); R = np.array((.14, .42, .38, .2)) * g.uniform(.8, 1.2); col(p, [pt(y, r, .9 + .3 * math.sin(i)) for y, r in zip(Y, R)], R)
    # the crown: ice thrown up and out where the water left the lip, and the frozen spray at the foot
    for i in range(13):
        u = (i - 6) / 6.; h = (12. - 7.5 * abs(u)) * g.uniform(.85, 1.1); p.shard((u * 5., 53.2 - 5.5 * u * u, FZ - 6.2 + 2.6 * u * u), (u * .62, 1., -.5 - .15 * g.random()), .6 + .6 * (1 - abs(u)), h, 'crystal', 6, tip=.55, foot=.9)
    for i in range(16):
        u = (i + .5) / 16. * 2 - 1; x = u * 12.5
        if abs(x) < HW + 1.2: continue
        fan(p, (x, .0, z_ice(0.) - .6 - 1.2 * (1 - u * u)), (u * .7, 1., -.75), (1, 0, .2 * u), 3, 1.6, 4.4 - 2. * abs(u), .9)
    # the porch: a tongue of ice under the hole, the way through the ice, light on its lips
    p.block(-GHW, GHW, GY[0] - 1.2, GY[0], PORCH, FZ - .2, 'ice', cell=2.4, r=.12, faces='xXyzZ', chip=1.2, amt=.05)
    sheet(p, (-GHW, GHW), (FZ - .4, GZ[0] - .2), lambda X, Z: GY[0] - .004, 'ice', True)
    icicles(p, (-GHW + .2, GY[0] - 1.2, PORCH + .15), (GHW - .2, GY[0] - 1.2, PORCH + .15), 12, .8, 3.4, .28)
    for s in (-1, 1): icicles(p, (s * GHW, GY[0] - 1.2, PORCH + .4), (s * GHW, GY[0] - 1.2, FZ - .6), 4, .6, 2.2, .22)
    tunnel(p, -HOLE[0], HOLE[0], HOLE[1], HOLE[2], zf(23.) - 2.2, GZ[0] + .1, 'ice', amp=.25, seed=6)
    for s in (-1, 1): p.strip([(s * (HOLE[0] + .05), y, zf(23.) - 2.25) for y in np.linspace(HOLE[1] + .1, HOLE[2] - .2, 7)], (0, 0, -1), .34, 'fire', lift=.0)
    p.strip([(x, HOLE[2] + .02, zf(23.) - 2.25) for x in np.linspace(-HOLE[0], HOLE[0], 7)], (0, 0, -1), .34, 'fire', lift=.0)
    icicles(p, (-HOLE[0] + .3, HOLE[2] + .1, zf(23.) - 2.5), (HOLE[0] - .3, HOLE[2] + .1, zf(23.) - 2.5), 7, .5, 1.7, .2)
    # the sealed door at the foot: an arch through the ice mound
    tunnel(p, -HW, HW, 0., 5., z_ice(0.) + .3, FZ + .2, 'ice', amp=.2, seed=8)
    for s in (-1, 1): fan(p, (s * (HW + .9), 0., z_ice(0.) + .1), (s * .25, 1., -.3), (1, 0, 0), 3, 2.4, 5.2, .7)


# ---------------------------------------------------------------- part 2: the horn of stone the fall hangs from
def crag_part(p, far=False):
    """pipes of basalt round a frozen fall: the core over the rooms, groups that broke off at other heights, shoulders and a
    crown whose pipes hang over the ice"""
    def hide(x, y, z, nx, nz):
        if nz < -.2 and z < 61. and y < 46. and abs(x) < half_fall(y) - .7: return True   # the ice of the fall stands before it
        return nz > .2 and z > 92. and -3.3 < x < 10.3 and y < 20.6                        # the ridge stands against it
    def uneven(g, x, z, a, b, edge): return 0. if far or not edge else float(g.choice((0., 0., 0., -.5, -1., .55, .95)))
    def hang(g, x, z, a): return g.uniform(-1.4, .9) if a > 40. else g.uniform(-2.8, 1.)
    r = 3.4 if far else 1.1
    BC.grow(p, (HCORE,) + HZ, r, HCORE[2] + .75 * r, 6.4, far=far, uneven=uneven, hang=None if far else hang, hide=hide, lip=.1)
    if far: return
    for (x, z, r, L, yaw, tilt) in ((24.6, 63.4, .8, 2.9, 25., 88.), (25.6, 71.8, .75, 2.3, 105., 90.), (23.4, 79.4, .7, 1.9, 60., 82.), (-25., 69.6, .8, 2.6, 62., 90.), (-23.4, 85.6, .7, 2.3, 15., 86.), (-24.6, 57.6, .75, 2., 130., 90.),
                                    (16.2, 53.6, .7, 2.2, 78., 88.), (-17.4, 53.2, .75, 2.4, 112., 90.), (20.4, 56.6, .6, 1.5, 10., 74.)): BC.piece(p, x, r * .55, z, r, L, yaw, tilt)


# ---------------------------------------------------------------- part 3: the butte with its four ice ledges
def tier_of(b): k = int(round(b / RISE)) - 1; return k if 0 <= k < 4 and abs(b - RISE * (k + 1)) < .1 else -1
def on_way(x, z, b):
    """the heads he stands on: the front of every tier and the middle of the top"""
    k = tier_of(b); return k >= 0 and -25.2 < x < -12.8 and (TIER[k] <= z < TIER[k] + 2.25 or (k == 3 and -22.5 < x < -14.4))
def butte_part(p, far=False):
    g = p.g; r = 2.4 if far else .75
    def uneven(g, x, z, a, b, edge): return 0. if far else -.07 if on_way(x, z, b) else 0. if not edge else float(g.choice((0., 0., -.35, -.7, .35, .8)))
    def front(x, z, y): k = tier_of(y); return k >= 0 and on_way(x, z, y) and z < TIER[k] + 1.1
    def collar(x, z, y): return front(x, z, y) and (x * 7.31 + y * 3.7) % 1. < .8
    heads = BC.grow(p, BZ, r, TIER[0] + .75 * r, 4.2, far=far, uneven=uneven, soft=None if far else on_way, collar=None if far else collar, lip=.075)
    if far:   # the four ledges of ice, as he sees them from a long way off
        for k in range(4): p.cube(-25., -13., RISE * (k + 1) - .5, RISE * (k + 1) + .15, TIER[k] - .3, TIER[k] + 1.2, 'crystal', faces='xXzY')
        return
    # icicles under the ice of every ledge
    for (x, z, y, ring, free) in heads:
        if not front(x, z, y): continue
        for q, fr in zip(ring, free):
            if fr and q[1] < z and g.random() < .7: p.shard((q[0], y - .42, q[1] + .02), (g.uniform(-.05, .05), -1., g.uniform(-.04, .04)), g.uniform(.06, .13), g.uniform(.5, 2.5) ** 1.1, 'crystal', 5, tip=.75, foot=1.)
    # water that ran down the steps and froze there, left and right of the way he climbs
    for (x, w) in ((-13.9, .40), (-24.4, .32)):
        for k in range(3, -1, -1) if x > -20. else range(1, -1, -1):
            z0, y1 = TIER[k] - .12, RISE * (k + 1); y0 = y1 - RISE + (.1 if k == 0 else .06); s = g.uniform(-.25, .25)
            for j, (dx, f) in enumerate(((0., 1.), (.55, .62), (-.5, .7), (.95, .4))):
                top = y1 + .05 - .5 * (j > 1); foot = y0 + (0. if j < 2 else g.uniform(1.5, 4.)); P = [(x + s + dx, top, z0 + 1.1), (x + s + dx, top - .1, z0 + .1), (x + s + dx * 1.05, (top + foot) / 2 + 1.2, z0 - .1), (x + s + dx * 1.15, foot + .5, z0 - .16), (x + s + dx * 1.25, foot, z0 - .3)]
                col(p, P, np.array((.55, .9, .8, 1.05, 1.5 if j < 2 else .25)) * w * f)
    # drums that broke off lie in the snow
    for (x, z, r, L, yaw, tilt) in ((-33., 5.2, .7, 2.3, 70., 90.), (-34., 16.4, .6, 1.9, 20., 86.), (-5.6, 9.2, .7, 2.4, 108., 90.), (-5.4, 21.4, .6, 1.8, 60., 80.), (-13., 29., .7, 2.3, 82., 90.), (-24.8, 29.2, .65, 2., 140., 88.), (-7.2, 25.2, .6, 1.5, 30., 76.)):
        BC.piece(p, x, r * .55, z, r, L, yaw, tilt)
    # wind marks: long teeth of ice the wind has cut, all pointing at the hole, and vanes that lean the same way
    d = np.array((0. - TAKE[0], 0., 58. - TAKE[2])); d /= np.linalg.norm(d); sd = np.array((d[2], 0., -d[0]))
    for (t, s, L) in ((-8.6, -1.5, 2.6), (-7.4, 1.2, 3.), (-5.6, -2.2, 2.4), (-4.6, 1.9, 3.4), (-3., -1.3, 3.), (-1.9, 2.4, 2.6), (-.9, -2., 3.6), (-.4, 1.4, 4.2)):
        q = np.array(TAKE) + d * t + sd * s + np.array((0, .05, 0)); p.shard(tuple(q), tuple(d + np.array((0, .2, 0))), .26, L, 'crystal', 4, tip=.7, foot=.9)
    for (t, s, h) in ((-6.5, -3.2, 1.6), (-2.6, 3.4, 2.2), (-.2, -3., 2.8)):
        q = np.array(TAKE) + d * t + sd * s; fan(p, tuple(q), tuple(d * .9 + np.array((0, 1., 0))), tuple(sd), 3, h * .6, h, .5)


# ---------------------------------------------------------------- part 4: the land, the ridge behind the horn
def in_rock(x, z):
    return (abs(x) < 18.6 and FZ + .4 < z < 92.6) or (BZ[0][0] + .6 < x < BZ[0][1] - .6 and TIER[0] + .6 < z < BZ[0][3] - 1.) or (-3.1 < x < 10.1 and 92. < z < JUN[1] + 1.) or (abs(x) < GR + 3. and JUN[1] < z < SHR[2]) or (abs(x) < 6.6 and SHR[2] - 1. < z < SHR[3] + 1.1)
def land_part(p, far=False):
    g = p.g
    if not far:
        shell(p, poly_loop(OUT, 5., 2.4), -10, .05, 3, 'snow', False, .6, .2, 2.4, poly_loop(OUT, 5., 0.), seed=21, inset=0.)
        xs = grid(-35.6, 35.6, 5.93); zs = grid(-1.6, 159.6, 5.37)
        sheet(p, xs, zs, lambda X, Z: .03 + .0 * X, 'snow', True, hole=lambda x, z: in_rock(x, z) and in_rock(x - 3., z - 2.8) and in_rock(x + 3., z + 2.8) and in_rock(x - 3., z + 2.8) and in_rock(x + 3., z - 2.8))
        # the pool the fall fed, frozen: dark ice with cracks that run out from the foot of the fall
        A = np.arange(20) * 2 * math.pi / 20; V = [(0, .07, 47.)] + [(13. * math.cos(a) * (1 + .12 * math.sin(3 * a)), .07, 46. + 9. * math.sin(a) * (1 + .1 * math.cos(2 * a))) for a in A]
        p.add(V, [(0, 1 + (j + 1) % 20, 1 + j) for j in range(20)], 'crystal', False, up=True)
    def uneven(g, x, z, a, b, edge): return 0. if far or not edge else float(g.choice((0., 0., 0., -.5, -1., .6)))
    def hide(x, y, z, nx, nz): return nz < -.2 and z < 95.5 and y < 21.   # against the horn
    r = 3.8 if far else 1.5
    BC.grow(p, RTAIL + disc(GC, *RROUND[0]) + disc(GC, *RROUND[1]) + RSHRINE + RTOP, r, RTAIL[0][2] + .75 * r, 4.6, far=far, uneven=uneven, hide=hide, lip=.12)
    if not far:
        for (x, z, r, L, yaw, tilt) in ((-20.4, 119., .8, 2.4, 40., 90.), (20.6, 126.6, .8, 2.8, 150., 88.), (-14.4, 151.4, .7, 2., 75., 84.), (13.4, 155., .75, 2.4, 20., 90.), (14.4, 106.4, .7, 2.2, 100., 90.), (-8., 104.4, .7, 1.8, 10., 82.)): BC.piece(p, x, r * .55, z, r, L, yaw, tilt)


# ---------------------------------------------------------------- part 5: the gallery where the fire is carried
def gallery_part(p):
    g = p.g; z0, z1 = GZ
    L = rect_loop(-GHW, GHW, z0, z1, step=1.75, extra=(('f', -HOLE[0]), ('f', HOLE[0]), ('b', -HW), ('b', HW)))
    w = shell(p, L, GY[2], GROOF + .2, 5, 'basalt', True, .4, .25, 1.7, ys=(GY[0], GY[0] + 5., HOLE[2], GY[2] + 5.), holes=(box_hole(-HOLE[0], HOLE[0], HOLE[1], HOLE[2], z0 - 1., z0 + 1.), door_x(0., z1, GY[2], GY[2] + 5.)), seed=71, flute=.75)
    sheet(p, grid(-GHW - .5, GHW + .5, 1.6), grid(z0 - .5, z1 + .5, 2.), lambda X, Z: GROOF - .2 + .9 * (1 - np.minimum(1, (X / GHW) ** 2)), 'basalt', False, amp=.22, seed=72)
    # the three terraces and the two flights between them
    for (za, zb, y) in ((z0 - .4, DA[1], GY[0]), (SA[1], DB[1], GY[1]), (SB[1], z1 + .3, GY[2])):
        slabs(p, -GHW - .2, GHW + .2, za, zb, y, lambda x, z: True, 'basalt', depth=1.5, length=(1.2, 2.3)); sheet(p, (-GHW - .3, GHW + .3), (za, zb), lambda X, Z: y - .085, 'basalt', True)
    for (S, y) in ((SA, GY[0]), (SB, GY[1])):
        for i in range(8): z = S[0] + .4 * i; yy = y - STEP * (i + 1); p.cube(-GHW, GHW, yy, yy + STEP, z, z + .4, 'pale' if i == 0 else 'basalt', faces='YZ')
    # the walls of the two ice doors, the frame of the hole, the frame of the door at the end
    for (d, fl) in ((DA, GY[0]), (DB, GY[1])):
        for s in (-1, 1): p.block(min(s * HW, s * (GHW + .3)), max(s * HW, s * (GHW + .3)), fl - 3., GROOF + .6, d[0], d[1], 'basalt', cell=2.4, r=.08, faces='xXyY', chip=1., amt=.04)
        p.block(-HW, HW, fl + 5., GROOF + .6, d[0], d[1], 'basalt', cell=2.4, r=.08, faces='yYz', chip=1., amt=.04)
        for s in (-1, 1): p.block(min(s * HW, s * (HW + .5)), max(s * HW, s * (HW + .5)), fl, fl + 5., d[0] - .25, d[0], 'pale', cell=1.6, r=.05, faces='xXyZ', chip=.6)
        p.block(-HW - .8, HW + .8, fl + 5., fl + 5.7, d[0] - .25, d[0], 'pale', cell=1.6, r=.05, faces='xXyzZ', chip=.6)
        for s in (-1, 1): seam(p, [(s * (HW + .72), y, d[0] - .27) for y in np.linspace(fl + .2, fl + 5.5, 6)], (0, 0, -1), .16)
    frame(p, z1 - .35, GY[2], 5., -1)
    for s in (-1, 1): p.block(min(s * HOLE[0], s * (HOLE[0] + .6)), max(s * HOLE[0], s * (HOLE[0] + .6)), GY[0], HOLE[2], z0, z0 + .5, 'pale', cell=1.8, r=.05, faces='xXYZ', chip=.7)
    # light at the foot of every wall, the channel the fire runs in (dark stone; the fire itself is its own part)
    for s in (-1, 1):
        for (za, zb, y) in ((z0 + .2, DA[0] - .1, GY[0]), (SA[1] + .1, DB[0] - .1, GY[1]), (SB[1] + .1, z1 - .2, GY[2])): seam(p, [(s * (GHW - .12), y + .16, z) for z in np.linspace(za, zb, 6)], (-s, 0, 0), .2)
        for (S, y) in ((SA, GY[0]), (SB, GY[1])): seam(p, [(s * (GHW - .12), y + .16 - STEP * 8 * t, S[0] + 3.2 * t) for t in np.linspace(0, 1, 4)], (-s, 0, 0), .2)
    # the five cold bowls on the line, the bowl of the great fire, the cold stone
    for b in BRAZ: bowl(p, b[0], b[1], b[2]); p.lathe(b[0], b[2], [(.95, b[1]), (.95, b[1] + .08), (.75, b[1] + .1)], 8, 'pale', amt=.01)
    bowl(p, SRC[0], SRC[1], SRC[2], .95, 'pale', 1.); p.lathe(SRC[0], SRC[2], [(1.5, SRC[1]), (1.5, SRC[1] + .1), (1.2, SRC[1] + .13)], 10, 'pale', amt=.01)
    p.lathe(STILL[0], STILL[2], [(.5, STILL[1]), (.5, STILL[1] + .15), (.36, STILL[1] + .25), (.3, STILL[1] + .8), (.46, STILL[1] + .95), (.46, STILL[1] + 1.), (.02, STILL[1] + .9)], 6, 'crystal', amt=.01, smooth=False)
    fan(p, (STILL[0], STILL[1] + .95, STILL[2]), (0, 1, 0), (1, 0, .4), 3, .5, .9, .2)
    # the mouth of the Void wind in the left wall, where it leaves in the right: dark crystal that folds inward
    for s in (-1, 1):
        x = s * (GHW - .05)
        for k in range(4): T.void_crystal(p, (x, GY[1] + .6 + k * .75, WIND[2] + (.35 if k % 2 else -.35)), (-s, .25 * (k - 1.5), 0), .55 + .12 * (k % 2), 2, 'void', .35)
        seam(p, [(x - s * .1, y, WIND[2] + .12 * math.sin(y * 3.)) for y in np.linspace(GY[1] + .3, GY[1] + 3.6, 7)], (-s, 0, 0), .2, 'voidglow')
    # ice in the corners and under the roof, a crack of ice up each long wall
    for (x, z, y) in ((-3.9, 63.2, GY[0]), (3.9, 69., GY[0]), (-3.8, 75.4, GY[1]), (3.9, 79.8, GY[1]), (-3.9, 85.6, GY[2]), (3.8, 89., GY[2])): fan(p, (x, y, z), (-.3 * np.sign(x), 1, 0), (0, 0, 1), 4, 1.1, 2.6, .7)
    for (x, z, y) in ((-4.35, 65.4, GY[0]), (4.35, 67.6, GY[0]), (-4.35, 77.6, GY[1]), (4.35, 76., GY[1]), (4.35, 86.8, GY[2]), (-4.35, 87.6, GY[2])):
        r = g.uniform(.32, .46); col(p, [(x, y, z), (x - .04 * np.sign(x), y + 3., z + .1), (x, GROOF - .6, z)], (r * 1.2, r, r * .5))
    icicles(p, (-2.8, GROOF + .5, 66.), (2.8, GROOF + .5, 67.), 6, 1., 2.6, .26); icicles(p, (-2.6, GROOF + .5, 77.), (2.6, GROOF + .5, 78.), 6, 1.2, 3.2, .28); icicles(p, (-2.6, GROOF + .5, 86.5), (2.6, GROOF + .5, 87.5), 6, 1.2, 3.6, .28)
    K.lantern(p, 3.9, GY[0], z0 + .45, 'pale')


def fires_part(p):
    """the great fire (always lit), and for each of the five bowls its fire and the channel that brings it: one slot each, so the game lights them one by one"""
    blades(p, (SRC[0], SRC[1] + .8, SRC[2]), 'fire', 9, 2.6, .34, .5)
    last = (SRC[0], SRC[1], SRC[2])
    for i, b in enumerate(BRAZ):
        slot = 'b%d' % i; blades(p, (b[0], b[1] + .72, b[2]), slot, 7, 1.7, .22, .45)
        # the channel: from the last fire, along the floor, down the flights
        P = [(last[0], last[1], last[2] + (.9 if i else 0.))] if i else [(SRC[0] - .9, SRC[1], SRC[2] + .5), (.0, SRC[1], SRC[2] + 1.6)]
        for z in np.arange(math.ceil(P[-1][2] * 2.5 + .01) / 2.5, b[2] - .9, .4): P.append((0., floor_gallery(z + .02), z + .02)); P.append((0., floor_gallery(z + .38), z + .38))
        P.append((0., b[1], b[2] - .9)); Q = [(x, y + .035, z) for (x, y, z) in P]
        V = [(q[0] - .045, q[1], q[2]) for q in Q] + [(q[0] + .045, q[1], q[2]) for q in Q]; m = len(Q)
        p.add(V, [(j, j + 1, m + j + 1, m + j) for j in range(m - 1)], slot, False, up=True)
        for j in range(m - 1):   # teeth of flame along the line: lit they burn, cold they are dark ice
            a_, b_ = np.array(Q[j]), np.array(Q[j + 1]); L = np.linalg.norm(b_ - a_)
            if L < .3 or abs(b_[1] - a_[1]) > .1: continue
            for t in np.arange(.25, L - .1, .5): q = a_ + (b_ - a_) * (t / L); p.shard(tuple(q), (0, 1., .22), .06, .2 + .16 * ((j + int(t * 4)) % 3), slot, 4, tip=.7, foot=.5)
        last = b


# ---------------------------------------------------------------- part 6: the hollow behind the fall (the breach room)
def breach_part(p):
    g = p.g; c = HC
    w = T.room(p, c, HR, 0., HWALL, HTOP, 81, ((-1, 5.), (1, 5.)))
    slabs_round(p, c, 3.6, HR + .3, 0., 'basalt', depth=1.9); sheet(p, grid(-15., 15., 7.5), grid(c[1] - 15., c[1] + 15., 7.5), lambda X, Z: -.085, 'basalt', True)
    # the frozen well in the middle: dark ice, cracks of light that run out from it
    T.disc(p, (c[0], .03, c[1]), 3.6, 'ice', 14); floor_cracks(p, c, .4, 3.5, .05, 7, 'vein', 3, .06); floor_cracks(p, c, 3.9, 12.6, .045, 7, 'vein', 4, .08)
    # the back of the fall: the whole near wall is ice, the fire in it, daylight through it
    A = np.radians(np.linspace(218., 322., 14)); V = [(c[0] + (HR - .38) * math.cos(a), y, c[1] + (HR - .38) * math.sin(a) + .15 * math.sin(y + a * 9.)) for a in A for y in (0., 2.6, 5.2, 7.6)]
    p.add(V, [(i * 4 + j, (i + 1) * 4 + j, (i + 1) * 4 + j + 1, i * 4 + j + 1) for i in range(13) for j in range(3) if not (abs(c[0] + (HR - .38) * math.cos((A[i] + A[i + 1]) / 2)) < HW + .2 and j < 2)], 'ice', True, out=(0, 3, c[1] - 80.))
    for i in range(19):
        a = math.radians(221. + i * 5.4 + g.uniform(-1.2, 1.2)); rr = HR - g.uniform(.55, 1.5); x, z = c[0] + rr * math.cos(a), c[1] + rr * math.sin(a)
        if abs(x) < HW + .9: continue
        r = g.uniform(.3, .85); h = g.uniform(3.2, 8.6) if i % 3 else g.uniform(1.4, 2.6); Y = (0., h * .45, h); col(p, [(x + g.uniform(-.2, .2) * (y > 0), y, z + .12 * math.sin(y)) for y in Y], (r * 1.25, r, r * .3))
    for (xa, xb) in ((-9., -2.4), (2.4, 9.)):
        P = [(x, 1. + 3.2 * abs(math.sin(x * .9)), c[1] - math.sqrt((HR - .25) ** 2 - x * x) + .0) for x in np.linspace(xa, xb, 7)]; p.strip(P, (0, 0, 1), .5, 'fire', lift=.02)
        for k in (1, 3, 5): q = P[k]; p.strip([q, (q[0] + .3, q[1] + 1.6, q[2] + .05), (q[0] - .2, q[1] + 3.2, q[2] + .25)], (0, 0, 1), .34, 'fire', lift=.02)
    # eight ribs of pale stone with ice at their heads, bands, the frames of both doors, light at the foot of the wall
    for k in range(8):
        a = 22.5 + k * 45.; t = math.radians(a); x, z = c[0] + (HR - .25) * math.cos(t), c[1] + (HR - .25) * math.sin(t)
        if 200 < a < 340: continue
        p.lathe(x, z, [(.55, 0.), (.55, .3), (.36, .42), (.32, 5.9), (.5, 6.1), (.5, 6.35), (.02, 6.35)], 6, 'pale', amt=.01); fan(p, (x - .2 * math.cos(t), 6.3, z - .2 * math.sin(t)), (-.3 * math.cos(t), 1, -.3 * math.sin(t)), (-math.sin(t), 0, math.cos(t)), 3, .8, 1.5, .3)
    T.band(p, c, HR - .12, 6.2, .17, 'pale', 40, gaps=((90., 13.), (270., 48.)))
    frame(p, c[1] - HR + .35, 0., 5., 1); frame(p, c[1] + HR - .35, 0., 5., -1)
    foot_seams(p, c, HR - .2, .2, ((90., 9.), (270., 9.)))
    # great icicles under the vault, well clear of his head
    p.lathe(c[0], c[1], [(2.6, HTOP - .5), (2.2, HTOP - .75), (1.2, HTOP - .9), (.02, HTOP - .95)], 10, 'ice', amt=.02, smooth=False)
    for k in range(15): b = k * 2.4; r = .15 + .15 * k; h = 4.6 - .22 * k + .5 * (k % 3); p.shard((c[0] + r * math.cos(b), HTOP - .6, c[1] + r * math.sin(b)), (.04 * math.cos(b), -1, .04 * math.sin(b)), .34 - .01 * k, h, 'crystal', 6, tip=.8, foot=1.)
    K.lantern(p, 2.4, 0., c[1] - HR + 1.6, 'pale')


# ---------------------------------------------------------------- part 7: the landing, the long stair, the passage and the junction
def stair_part(p):
    g = p.g; run = (STAIR[1] - STAIR[0]) / STAIR[2]
    # the passage from the hollow under the landing
    tunnel(p, -HW, HW, 0., 5., HC[1] + HR - .3, JUN[0] + .05, 'basalt'); sheet(p, (-HW, HW), (HC[1] + HR - .4, JUN[0] + .1), lambda X, Z: 0., 'basalt', True)
    for s in (-1, 1): seam(p, [(s * (HW - .06), .18, z) for z in np.linspace(91., JUN[0] - .3, 7)], (-s, 0, 0), .2)
    # the landing behind the gallery door
    tunnel(p, -HW, HW, GY[2], GY[2] + 5., GZ[1] - .3, LAND[0] + .1, 'basalt')
    L = rect_loop(-2., LANE[1], LAND[0], LAND[1], step=1.5, extra=(('f', -HW), ('f', HW), ('b', LANE[0])))
    shell(p, L, GY[2], GY[2] + 5.1, 3, 'basalt', True, .22, .15, 1.5, holes=(door_x(0., LAND[0], GY[2], GY[2] + 5.), box_hole(LANE[0], LANE[1], GY[2] - 1., GY[2] + 5.2, LAND[1] - .8, LAND[1] + .8)), seed=91)
    sheet(p, grid(-2.3, LANE[1] + .3, 1.9), (LAND[0] - .3, LAND[1] + .3), lambda X, Z: GY[2] + 5., 'basalt', False); slabs(p, -2.2, LANE[1] + .2, GZ[1] - .3, LAND[1], GY[2], lambda x, z: z > LAND[0] - .1 or abs(x) < HW, 'basalt', depth=1.5, length=(1.2, 2.2))
    sheet(p, (-2.3, LANE[1] + .3), (GZ[1] - .4, LAND[1] + .1), lambda X, Z: GY[2] - .085, 'basalt', True)
    seam(p, [(x, GY[2] + .16, LAND[1] - .1) for x in np.linspace(-1.8, LANE[0] - .2, 5)], (0, 0, -1), .2); seam(p, [(-1.9, GY[2] + .16, z) for z in np.linspace(LAND[0] + .2, LAND[1] - .2, 4)], (1, 0, 0), .2)
    # the stair: forty four steps down its lane, pale noses, a line of light on both walls
    for i in range(STAIR[2]):
        z = STAIR[0] + run * i; y = GY[2] - STEP * i; p.cube(LANE[0], LANE[1], y - STEP, y, z, z + run, 'pale' if i % 6 == 0 else 'basalt', faces='YZ')
    zs = np.linspace(LAND[1], JUN[0], 17)
    def roof_at(z): return floor_stair(STAIR[0] + math.floor(max(0., z - STAIR[0] - 1e-3) / ((STAIR[1] - STAIR[0]) / 4)) * (STAIR[1] - STAIR[0]) / 4 + .01) + STEP + 4.6
    for s, x in ((-1, LANE[0]), (1, LANE[1])):
        V = []
        for z in zs:
            fl, top = floor_stair(z + .01) - .3, roof_at(z)
            for t in (0., .35, .7, 1.): V.append((x + s * .1 * fbm(np.array([[z * .7, t * 3., s]]), 1., 2)[0], fl + (top - fl) * t, z))
        p.add(V, [(i * 4 + j, (i + 1) * 4 + j, (i + 1) * 4 + j + 1, i * 4 + j + 1) for i in range(len(zs) - 1) for j in range(3)], 'basalt', True, out=(x + s * 9., 6., 104.))
        seam(p, [(x - s * .07, floor_stair(z) + 1.1, z) for z in np.linspace(STAIR[0] + .2, STAIR[1] - .2, 12)], (-s, 0, 0), .18)
    for i in range(4): za = STAIR[0] + (STAIR[1] - STAIR[0]) / 4 * i; zb = za + (STAIR[1] - STAIR[0]) / 4; y = roof_at(za + .1); p.cube(LANE[0], LANE[1], y, y + .1, za, zb, 'basalt', faces='y'); p.cube(LANE[0], LANE[1], y - 3.6, y, zb - .05, zb, 'basalt', faces='z')
    icicles(p, (LANE[0] + .4, roof_at(99.) - .02, 99.5), (LANE[1] - .4, roof_at(99.) - .02, 100.2), 5, .5, 1.3, .16); icicles(p, (LANE[0] + .4, roof_at(106.) - .02, 105.5), (LANE[1] - .4, roof_at(106.) - .02, 106.2), 5, .5, 1.3, .16)
    # the junction: the stair comes down on the right, the passage to the hollow goes back on the left, the guardian's door is ahead
    L = rect_loop(-2., LANE[1], JUN[0], JUN[1], step=1.6, extra=(('f', -HW), ('f', HW), ('f', LANE[0]), ('b', -HW), ('b', HW)))
    shell(p, L, 0., 5.6, 3, 'basalt', True, .22, .15, 1.5, holes=(door_x(0., JUN[0], 0., 5.), box_hole(LANE[0], LANE[1], -.1, 5.7, JUN[0] - .8, JUN[0] + .8), door_x(0., JUN[1], 0., 5.)), seed=92, ys=(5.,))
    sheet(p, grid(-2.3, LANE[1] + .3, 1.9), (JUN[0] - .3, JUN[1] + .3), lambda X, Z: 5.5, 'basalt', False); slabs(p, -2.2, LANE[1] + .2, JUN[0] - .2, JUN[1] + .2, 0., lambda x, z: True, 'basalt', depth=1.5, length=(1.2, 2.2))
    sheet(p, (-2.3, LANE[1] + .3), (JUN[0] - .4, JUN[1] + .4), lambda X, Z: -.085, 'basalt', True)
    frame(p, JUN[1] - .3, 0., 5., -1); seam(p, [(x, .18, JUN[1] - .12) for x in np.linspace(HW + .9, LANE[1] - .2, 5)], (0, 0, -1), .2); seam(p, [(-1.9, .18, z) for z in np.linspace(JUN[0] + .2, JUN[1] - .2, 4)], (1, 0, 0), .2)
    fan(p, (LANE[1] - .5, 0., JUN[1] - .6), (-.3, 1, -.2), (1, 0, 1), 4, 1., 2.4, .6); K.lantern(p, 2.6, 0., JUN[1] - 1., 'pale')


# ---------------------------------------------------------------- part 8: the guardian's hall and the shrine
def guard_part(p):
    g = p.g; c = GC
    w = T.room(p, c, GR, 0., GWALL, GTOP, 101, ((-1, 5.), (1, 5.)), n=56)
    tunnel(p, -HW, HW, 0., 5., JUN[1] - .1, c[1] - GR + .3, 'basalt'); sheet(p, (-HW, HW), (JUN[1] - .2, c[1] - GR + .4), lambda X, Z: 0., 'basalt', True)
    # the frozen floor: one sheet of dark ice, cracked from the middle; a kerb of stone round it
    rs = (0., 3.5, 7., 10.5, GR - .7); A = np.arange(36) * 2 * math.pi / 36; V = [(c[0] + r * math.cos(a), .02 + .015 * math.sin(a * 5 + r), c[1] + r * math.sin(a)) for r in rs for a in A]
    p.add(V, [(i * 36 + j, (i + 1) * 36 + j, (i + 1) * 36 + (j + 1) % 36, i * 36 + (j + 1) % 36) for i in range(len(rs) - 1) for j in range(36)], 'ice', True, up=True)
    slabs_round(p, c, GR - .8, GR + .3, .03, 'basalt', depth=1.2); sheet(p, grid(-GR - 1., GR + 1., 7.5), grid(c[1] - GR - 1., c[1] + GR + 1., 7.5), lambda X, Z: -.085, 'basalt', True)
    floor_cracks(p, c, .5, GR - 1.4, .05, 9, 'vein', 5, .08); floor_cracks(p, (c[0] + 5., c[1] - 4.), .3, 5., .05, 5, 'vein', 6, .05); floor_cracks(p, (c[0] - 6., c[1] + 3.), .3, 4.5, .05, 5, 'vein', 7, .05)
    p.lathe(c[0], c[1] + GD, [(3.5, 0.), (3.5, .22), (3.2, .3), (.02, .3)], 12, 'pale', amt=.01)
    # six pale pillars with fans of ice for heads, the half arch over the shrine door, the eye in the vault with its ring of icicles
    for k in range(6):
        t = math.radians(k * 60.); x, z = c[0] + (GR - 2.6) * math.cos(t), c[1] + (GR - 2.6) * math.sin(t)
        p.lathe(x, z, [(1.1, 0.), (1.1, .4), (.8, .6), (.72, 7.6), (.95, 7.9), (.95, 8.3), (.02, 8.3)], 8, 'pale', amt=.012)
        for q in range(3): b = t + q * 2.1; fan(p, (x + .3 * math.cos(b), 8.2, z + .3 * math.sin(b)), (.5 * math.cos(b), 1, .5 * math.sin(b)), (-math.sin(b), 0, math.cos(b)), 3, 1., 2.2, .35)
        seam(p, [(x - .75 * math.cos(t), y, z - .75 * math.sin(t)) for y in np.linspace(.7, 7.4, 6)], (-math.cos(t), 0, -math.sin(t)), .16)
    for k in range(11):
        a0, a1 = math.radians(k * 180. / 11. + .6), math.radians((k + 1) * 180. / 11. - .6); z = c[1] + GR - .55
        V = [(r * math.cos(a), 1.2 + r * math.sin(a), zz) for zz in (z, z + .6) for (r, a) in ((3.9, a0), (5.3, a0), (5.3, a1), (3.9, a1))]
        p.add(V, [(0, 1, 2, 3), (0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0)], 'pale', False, out=(0, 4., z + 3.))
    seam(p, [(3.75 * math.cos(a), 1.2 + 3.75 * math.sin(a), c[1] + GR - .6) for a in np.linspace(.1, math.pi - .1, 12)], (0, 0, -1), .2)
    p.lathe(c[0], c[1], [(2.3, GTOP - 1.1), (2.1, GTOP - .7), (1.9, GTOP + .4)], 12, 'pale', amt=.01)
    for k in range(10): b = k * math.pi / 5; p.shard((c[0] + 2.15 * math.cos(b), GTOP - .9, c[1] + 2.15 * math.sin(b)), (.15 * math.cos(b), -1, .15 * math.sin(b)), .24, 1.6 + .8 * (k % 3), 'crystal', 6, tip=.8, foot=1.)
    T.band(p, c, GR - .12, 7., .2, 'pale', 48, gaps=((90., 21.), (270., 12.))); frame(p, c[1] - GR + .35, 0., 5., 1); frame(p, c[1] + GR - .35, 0., 5., -1)
    foot_seams(p, c, GR - .2, .22, ((90., 8.), (270., 8.)), 56)
    for (a, n) in ((35., 4), (145., 4), (215., 3), (325., 3)): t = math.radians(a); fan(p, (c[0] + (GR - .6) * math.cos(t), 0., c[1] + (GR - .6) * math.sin(t)), (-.35 * math.cos(t), 1, -.35 * math.sin(t)), (-math.sin(t), 0, math.cos(t)), n, 1.4, 3.6, .8)
    K.lantern(p, 1.3, 0., c[1] - GR + 1.5, 'pale')
    # the shrine: the pedestal in a crown of ice, one small fire in a niche of ice behind it
    tunnel(p, -HW, HW, 0., 5., c[1] + GR - .3, SHR[2] + .1, 'basalt')
    L = rect_loop(*SHR, step=1.3, extra=(('f', -HW), ('f', HW)))
    shell(p, L, 0., SHH + .2, 4, 'basalt', True, .25, .15, 1.3, ys=(5.,), holes=(door_x(0., SHR[2], 0., 5.),), seed=111)
    sheet(p, grid(-5.6, 5.6, 1.4), grid(SHR[2] - .6, SHR[3] + .6, 1.5), lambda X, Z: SHH - 1.8 + 1.8 * (1 - np.minimum(1, (X / 5.) ** 2)), 'basalt', False, amp=.12, seed=112)
    slabs(p, -5.3, 5.3, SHR[2] - .4, SHR[3] + .3, 0., lambda x, z: True, 'basalt', depth=1.2, length=(1.1, 2.)); sheet(p, (-5.6, 5.6), (SHR[2] - .6, SHR[3] + .6), lambda X, Z: -.085, 'basalt', True)
    px, pz = PED
    p.lathe(px, pz, [(1.6, 0.), (1.6, .14), (1.4, .16)], 10, 'pale', amt=.01); p.lathe(px, pz, [(.62, .14), (.6, .3), (.42, .42), (.36, .85), (.5, 1.0), (.56, 1.1), (.02, 1.1)], 8, 'pale', amt=.012, sq=.4)
    for i in range(9):
        a = i * 2 * math.pi / 9 + .35
        if math.sin(a) < -.5: continue
        fan(p, (px + 2.2 * math.cos(a), 0., pz + 2.2 * math.sin(a)), (.3 * math.cos(a), 1, .3 * math.sin(a)), (-math.sin(a), 0, math.cos(a)), 3, .8, 1.5 + .9 * ((i * 7) % 5) / 4., .32)
    zz = SHR[3] - .28; A = np.arange(18) * 2 * math.pi / 18   # the niche of the Rime Mirror: a tall oval of dark ice in a wreath of blades, a fire either side
    V = [(0., 3.2, zz - .12)] + [(1.45 * math.cos(a), 3.2 + 2.3 * math.sin(a), zz) for a in A]; p.add(V, [(0, 1 + j, 1 + (j + 1) % 18) for j in range(18)], 'ice', False, out=(0, 3, zz + 60.))
    for j, a in enumerate(A):
        if math.sin(a) < -.92: continue
        h = (.7 + .5 * (j % 3)) * (1.5 if math.sin(a) > .5 else 1.); p.shard((1.55 * math.cos(a), 3.2 + 2.4 * math.sin(a), zz - .02), (math.cos(a), math.sin(a) * 1.2, -.3), .17, h, 'crystal', 4, tip=.6, foot=.8)
    for x in (-3.2, 3.2): bowl(p, x, .0, SHR[3] - .9, .4, 'pale', .8); blades(p, (x, .7, SHR[3] - .9), 'fire', 5, 1.3, .16, .3)
    for s in (-1, 1): seam(p, [(s * 4.85, .18, z) for z in np.linspace(SHR[2] + .3, SHR[3] - .3, 5)], (-s, 0, 0), .2)


# ---------------------------------------------------------------- the small parts that move
def door_part(p):
    """a door stone, 3.4 wide, 5 high and 0.9 thick, standing on its own middle bottom: a flame of ice is cut into both faces"""
    p.block(-HW, HW, 0., 5., -.4, .4, 'basalt', cell=1.5, r=.06, faces='xXyYZ', chip=.8, amt=.02)
    for s in (-1, 1):
        for (x0, w, h) in ((0., .5, 2.6), (-.62, .34, 1.7), (.62, .34, 1.9)): p.add([(x0 - w, 1.1, s * .43), (x0 + w, 1.1, s * .43), (x0 + w * .5, 1.1 + h * .6, s * .43), (x0, 1.1 + h, s * .43), (x0 - w * .5, 1.1 + h * .6, s * .43)], [(0, 1, 2), (0, 2, 4), (4, 2, 3)], 'vein', False, out=(0, 2., 0))
        for y in (.5, 4.4): p.cube(-HW + .2, HW - .2, y, y + .14, s * .4 - .05, s * .4 + .05, 'basalt', faces='yYzZ')
def melt_part(p):
    """a door of ice, 3.4 wide, 5 high, standing on its own middle bottom: cut columns side by side, frost at their feet"""
    g = p.g
    for i in range(5):
        x = -1.36 + .68 * i; h = 5. - .25 * ((i * 3) % 4) / 3.; r = .42 + .05 * (i % 2); col(p, [(x, 0., .06 * (i % 2)), (x + .03, h * .5, 0.), (x, h - .5, 0.), (x, h, 0.)], (r, r * .95, r * .85, r * .3))
    for s in (-1, 1): fan(p, (0., 0., s * .35), (0, 1, s * .5), (1, 0, 0), 5, .5, 1.1, 1.2)
def far_part(p):
    """the shape seen from far: the horn, the ice down its face with the fire in it, the crown, the butte, the ridge.
    Two surfaces only: the fire is ice whose vertex alpha is 0.3, which the crystal shader draws as plain light."""
    K.FARMODE = True; crag_part(p, True); land_part(p, True); K.FARMODE = False; butte_part(p, True)
    # the ice: a few fat columns and the crown; the fire between them
    for i in range(9):
        u = (i - 4) / 4.4; top = 49.5 - 6. * u * u
        def pt(y): return (u * (half_fall(y) - .2), y, z_ice(y) + .9 * u * u * (1 + y / 30.) - 1.2)
        if abs(u) < .3: col(p, [pt(44.), pt(top)], (1., .7), 'crystal', 4)
        else: col(p, [pt(0.), pt(20.), pt(top)], (2., 1.5, .7), 'crystal', 4)
    for i in range(7): u = (i - 3) / 3.; p.shard((u * 5., 53.2 - 5.5 * u * u, FZ - 6.2 + 2.6 * u * u), (u * .62, 1., -.5), 1.3, 12. - 7.5 * abs(u), 'crystal', 4, tip=.6, foot=.9)
    p.cube(-GHW, GHW, GY[0] - 1.4, GY[0], PORCH, FZ, 'crystal', faces='xXyzZ')
    for (ya, yb) in ((0., 24.), (24., 48.)): p.add([(-half_fall(ya), ya, z_back(0, ya)), (half_fall(ya), ya, z_back(0, ya)), (half_fall(yb), yb, z_back(0, yb)), (-half_fall(yb), yb, z_back(0, yb))], [(0, 1, 2, 3)], 'crystal', False, out=(0, 20, 220))
    flames(p, 'crystal', .5, 4, .3)
    p.add([(-3.2, HOLE[1] + .4, FZ - 3.3), (3.2, HOLE[1] + .4, FZ - 3.3), (3.2, HOLE[2] - .5, FZ - 3.3), (-3.2, HOLE[2] - .5, FZ - 3.3)], [(0, 1, 2, 3)], 'crystal', False, out=(0, 23, 120), free=np.full(4, .3))


# ---------------------------------------------------------------- the table the game reads
def pool_field(P):
    L = np.full(len(P), .55)
    for (x, y, z, r, s) in POOLS: L += s / (1 + (((P - (x, y, z)) ** 2).sum(1)) / (r * r))
    return np.clip(L, 0, 1)


def emit(path, tris):
    o = ['// Made by tools/look/blender/place_rime.py. Do not change it by hand: change the script and run it again.', 'using UnityEngine;', '', 'namespace NeonSyndicate', '{',
         '    /// <summary>The numbers of Rimehollow in its own frame: origin where he arrives at the front edge of the plinth, x across, y up, z goes in, metres.</summary>', '    public static partial class PlaceRimePlan', '    {',
         '        /// <summary>Numbers kept for each solid box: middle (3), size (3), turn about the upright axis, tilt about its own x axis.</summary>', '        public const int SolidStride = 8;',
         '        public const float DoorHalf = %s, ButteTop = %s, TierRise = %s, FallFront = %s, HollowRadius = %s, HollowZ = %s, HollowTop = %s, GuardianRadius = %s, GuardianZ = %s, GuardianTop = %s;' % tuple(f(v) for v in (HW, BTOP, RISE, FZ, HR, HC[1], HTOP, GR, GC[1], GTOP)),
         '        public const float GalleryFrom = %s, GalleryTo = %s, GalleryHalf = %s, GalleryRoof = %s, TerraceA = %s, TerraceB = %s, TerraceC = %s, HoleHalf = %s, HoleSill = %s, HoleTop = %s, PorchLip = %s;' % tuple(f(v) for v in (GZ[0], GZ[1], GHW, GROOF, GY[0], GY[1], GY[2], HOLE[0], HOLE[1], HOLE[2], PORCH)),
         '        public const float LandingTo = %s, LaneFrom = %s, LaneTo = %s, StairTo = %s, JunctionTo = %s, ShrineFrom = %s, ShrineTo = %s, StepRise = %s;' % tuple(f(v) for v in (LAND[1], LANE[0], LANE[1], STAIR[1], JUN[1], SHR[2], SHR[3], STEP)),
         '        public const float JunctionMid = %s, GuardianDais = %s, WindSeconds = 20f;' % (f(JM), f(GD)),
         '        /// <summary>Triangles of the near parts as they were made (doors counted as often as they stand), and of the far shape.</summary>', '        public const int NearTriangles = %d, FarTriangles = %d;' % tris]
    for q in POINTS: o.append('        public static readonly Vector3 %s = new Vector3(%s, %s, %s);' % (q[0], f(q[1]), f(q[2]), f(q[3])))
    def arr(doc, name, rows, note=None):
        o.extend(['        /// <summary>%s</summary>' % doc, '        public static readonly float[] %s =' % name, '        {'])
        for i, r in enumerate(rows): o.append('            ' + ', '.join(f(v) for v in r) + ',' + ('   // ' + note[i] if note else ''))
        o.append('        };')
    arr('Every solid box that never moves (%d).' % len(SOL), 'SolidData', [s[1:] for s in SOL], [s[0] for s in SOL])
    arr('Five stones that shut a way: 0 the outer ice at the foot of the fall, 1 the end of the gallery, 2 the guardian door, 3 the shrine door, 4 the inner ice of the fall; middle (3) and size (3) when shut. Rows 0 and 4 together are the short cut.', 'DoorData', DOORS)
    arr('The two Glass ice doors of the gallery: middle (3) and size (3).', 'IceData', ICE)
    arr('The five cold bowls in the order of the line: the foot of each (3).', 'BowlData', BRAZ)
    arr('Lights: place (3), range, strength, 1 when it throws shadows.', 'LightData', LIGHTS)
    arr('Painted light: middle (3), half size to the right (3), half size up (3), strength, colour (0 fire, 1 ice blue, 2 daylight), where (0 outside, 1 gallery, 2 hollow and stair, 3 guardian and shrine).', 'GlowData', [tuple(c) + tuple(r) + tuple(u) + (s, cl, zone) for c, r, u, s, cl, zone in CARDS])
    arr('Circles of ground that stay free of grass and stones: x, z, radius.', 'BareData', BARE)
    o += ['        /// <summary>Where he wakes: at the front of the plinth, on the porch inside the hole, inside the guardian door.</summary>', '        public static readonly float[] LampData = { %s };' % ', '.join(f(v) for l in LAMPS for v in l)]
    arr('The way of the plan: place (3) and how he gets there (0 walk, 1 a climb straight up, 4 through a door, 7 the glide).', 'RouteData', ROUTE)
    o += ['        /// <summary>The objects of the place the object system keeps, in the frame of the place; the ids never change.</summary>', '        public static ObjSpot[] Objects()', '        {', '            return new[]', '            {']
    for k, fam, x, y, z, yaw, i, link in OBJ: o.append('                new ObjSpot { Kind = ObjKind.%s, Family = WarFamily.%s, At = new Vector3(%s, %s, %s), Yaw = %s, Id = %d, Link = %d },' % (k, fam, f(x), f(y), f(z), f(yaw), i, link))
    o += ['            };', '        }', '    }', '}', '']
    with open(path, 'w', encoding='ascii', newline='\n') as fh: fh.write('\n'.join(o))
    print('DATA', path, 'solids', len(SOL), flush=True)


# ---------------------------------------------------------------- pictures
COL = {'stone': (.19, .20, .23), 'basalt': (.12, .14, .19), 'pale': (.40, .44, .50), 'snow': (.62, .70, .80), 'ice': (.02, .07, .19), 'crystal': (.02, .09, .24), 'void': (.03, .02, .06)}
FIRE, ICEGLOW, DAY, VOIDGLOW, AURORA = (1., .2, .01), (.12, .42, 1.), (.85, .92, 1.), (.56, .22, 1.), (.25, 1., .62)
VIEWS = {  # camera, target, field of view, time, done, the man, lit bowls (-1: all cold and both ice doors shut), what stands open
    'far_day': ((-60, 2, -330), (0, 30, 70), 40, 'day', 0, None, -1), 'far_night': ((-60, 2, -330), (0, 30, 70), 40, 'night', 0, None, -1), 'far_side': ((330, 2, 20), (0, 28, 80), 40, 'day', 0, None, -1),
    'left': ((-78, 9., 34.), (-14, 17, 34), 56, 'day', 0, None, -1), 'right': ((62, 7., 16.), (0, 22, 46), 62, 'day', 0, None, -1), 'crown': ((13., 46., 22.), (0, 51., 58), 40, 'day', 0, None, -1), 'crown2': ((26., 58., 50.), (0, 51., 60), 40, 'day', 0, None, -1), 'ledge': ((-30., 13., -7.), (-19, 14., 8), 60, 'day', 0, (-19., RISE * 2, 6.), -1), 'pool': ((9., 1.7, 40.), (-19., 17, 12), 74, 'day', 0, None, -1), 'mid_day': ((-14, 1.7, -64), (-5, 27, 50), 60, 'day', 0, (1., 0, 1.), -1), 'mid_night': ((-14, 1.7, -64), (-5, 27, 50), 60, 'night', 0, (1., 0, 1.), -1),
    'way_foot': ((-9., 1.7, -9.), (-18, 18, 12), 72, 'day', 0, (-22, 0, 2.4), -1), 'way_top': ((-22.6, BTOP + 1.9, 10.2), (0, 23., 59), 62, 'day', 0, (-19.5, BTOP, 16.4), -1), 'way_top_night': ((-22.6, BTOP + 1.9, 10.2), (0, 23., 59), 62, 'night', 0, (-19.5, BTOP, 16.4), -1),
    'door_foot': ((6., 1.7, 38.), (0, 9, 57), 66, 'day', 0, (1.5, 0, 50.), -1), 'door_done': ((6., 1.7, 38.), (0, 9, 57), 66, 'day', 1, (1.5, 0, 50.), 5),
    'wheel_dark': ((-1.4, GY[0] + 1.75, 62.5), (.4, GY[1] + .6, 79.), 80, 'in', 0, (2.4, GY[0], 66.4), -1), 'wheel_half': ((-2.8, GY[1] + 3.6, 73.), (.6, GY[2] + .8, 87.), 78, 'in', 0, (2.4, GY[1], 77.6), 2),
    'wheel_solved': ((-1.4, GY[0] + 1.75, 62.5), (.4, GY[1] + .6, 79.), 80, 'in', 0, (2.4, GY[0], 66.4), 5), 'wheel_back': ((2.6, GY[2] + 1.7, 89.2), (-.4, GY[0] + 1., 66.), 70, 'in', 0, (-2.2, GY[2], 85.), 5),
    'stair': ((7., GY[2] + 1.7, 94.6), (7., 2., 110.), 70, 'in', 0, (6.2, floor_stair(103.), 103.), 5),
    'breach': ((1.8, 1.7, 88.2), (-.6, 3.6, 72.), 82, 'in', 0, (-3.4, 0, 79.), 5), 'guardian': ((-2.2, 2.4, JUN[1] + 4.6), (0., 4.2, GC[1] + 4.), 82, 'in', 0, (3.5, 0, GC[1] - 3.), 5),
    'pedestal': ((-3.4, 1.7, SHR[2] + .9), (.5, 1.7, PED[1] + .8), 78, 'in', 0, (-2.6, 0, PED[1] + .6), 5),
    'plan': ((0, 400, 79), (0, 0, 79), 0, 'day', 0, None, 5), 'solids': ((-110, 80, -40), (0, 8, 80), 50, 'day', 0, None, 5)}


def pictures(parts, folder, tag, want):
    sc = bpy.context.scene; from mathutils import Vector
    try: sc.render.engine = 'BLENDER_EEVEE'
    except Exception: sc.render.engine = 'BLENDER_EEVEE_NEXT'
    sc.eevee.taa_render_samples = 20; sc.view_settings.view_transform = 'AgX'; sc.view_settings.look = 'AgX - Medium High Contrast'
    try: sc.eevee.use_raytracing = True
    except Exception: pass
    sc.render.resolution_x = 1440; sc.render.resolution_y = 810
    for v in want:
        cam_at, target, fov, when, done, man, lit = VIEWS[v]
        for o in list(sc.objects): bpy.data.objects.remove(o)
        night = when == 'night'; inside = when == 'in'; far = v.startswith('far'); k = 1.7 if night else 1.; flat = v in ('plan', 'solids')
        def mats(stone):
            m = {'stone': material('stone', COL[stone], rough=.8, bump=.5, cull=True), 'basalt': material('basalt', COL[stone], rough=.75, bump=.5, cull=True), 'pale': material('pale', COL['pale'], rough=.8, bump=.3, cull=True),
                 'snow': material('snow', COL['snow'], rough=.9, bump=.15, cull=True), 'ice': material('ice', COL['ice'], (.02, .08, .2), .3 * k, rough=.18, bump=.2, cull=True),
                 'crystal': material('crystal', COL['crystal'], (.01, .07, .24), .3 * k, rough=.06, shade=False, cull=True), 'fire': material('fire', (.4, .08, .01), FIRE, 1.25 * k, rough=.3, shade=False, cull=True),
                 'vein': material('vein', (.05, .15, .3), ICEGLOW, 1.1, rough=.2, shade=False, cull=True), 'void': material('void', COL['void'], VOIDGLOW, .25, rough=.2, shade=False, cull=True),
                 'voidglow': material('voidglow', (.1, .03, .2), VOIDGLOW, 2.2, rough=.2, shade=False, cull=True)}
            if flat: m = {n: material(n, (.5, .5, .5) if n in ('stone', 'basalt') else COL.get(n, (.8, .3, .1)), rough=.9, shade=True, cull=False) for n in m}
            return m
        mo = mats('stone'); mi = mats('basalt')
        if far and not flat:   # the far shape carries its fire as ice with a low vertex alpha, as the crystal shader of the game draws it
            nt = mo['crystal'].node_tree; out = next(n for n in nt.nodes if n.type == 'OUTPUT_MATERIAL'); old = out.inputs['Surface'].links[0].from_socket
            at = nt.nodes.new('ShaderNodeAttribute'); at.attribute_name = 'Col'; at.attribute_type = 'GEOMETRY'; lt = nt.nodes.new('ShaderNodeMath'); lt.operation = 'LESS_THAN'; lt.inputs[1].default_value = .7; nt.links.new(at.outputs['Alpha'], lt.inputs[0])
            em = nt.nodes.new('ShaderNodeEmission'); em.inputs['Color'].default_value = (*FIRE, 1); em.inputs['Strength'].default_value = 1.6 * k; mx = nt.nodes.new('ShaderNodeMixShader'); nt.links.new(lt.outputs[0], mx.inputs[0]); nt.links.new(old, mx.inputs[1]); nt.links.new(em.outputs[0], mx.inputs[2]); nt.links.new(mx.outputs[0], out.inputs['Surface'])
        if far: put('far', parts['place_rime_far'], mo)
        else:
            for n in ('fall', 'crag', 'butte', 'land'): put(n, parts['place_rime_' + n], mo)
            for n in ('gallery', 'breach', 'stair', 'guard'): put(n, parts['place_rime_' + n], mi)
            fm = {'fire': mi['fire']}
            for i in range(5): on = i < lit; fm['b%d' % i] = material('b%d' % i, (.4, .08, .01) if on else (.03, .08, .16), FIRE if on else (.02, .06, .14), 1.3 if on else .15, rough=.2, shade=False, cull=True)
            put('fires', parts['place_rime_fires'], fm)
            for i, d in enumerate(DOORS):
                op = done or (i == 1 and lit >= 5) or (i in (2, 3) and v in ('guardian', 'pedestal'))
                if not op: put('door', parts['place_rime_melt' if i in (0, 4) else 'place_rime_door'], mi if i else mo, (d[0], d[1] - d[4] / 2, d[2]))
            for i, d in enumerate(ICE):
                if lit < 0: put('icedoor', parts['place_rime_melt'], mi, (d[0], d[1] - d[4] / 2, d[2]))
        if flat:
            sm_ = material('solid', (.2, .5, .9), rough=.6, shade=False, alpha=.42 if v == 'solids' else .5)
            for s in SOL:
                if v == 'plan' and s[0] in ('cap', 'horn', 'plinth', 'guardian cap', 'shrine roof', 'hole lintel', 'landing roof', 'junction roof', 'stair roof', 'tail'): continue
                o = cuboid('s', (-s[4] / 2, -s[5] / 2, -s[6] / 2), (s[4] / 2, s[5] / 2, s[6] / 2), sm_); o.rotation_mode = 'ZXY'; o.location = B(s[1:4]); o.rotation_euler = (math.radians(-s[8]), 0, math.radians(-s[7]))
        # the land, the sky, the sun
        if v != 'plan' and not inside: simple('land', [(-1500, -5.5, -1500), (1500, -5.5, -1500), (1500, -5.5, 1500), (-1500, -5.5, 1500)], [(0, 1, 2, 3)], material('land', (.50, .56, .64), rough=.95, shade=False))
        w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; bg = w.node_tree.nodes['Background']
        bg.inputs['Color'].default_value = (.012, .016, .04, 1) if night else (.30, .46, .80, 1) if not inside else (.25, .33, .5, 1); bg.inputs['Strength'].default_value = .5 if night else .9 if not inside else .3
        if not inside:
            sun = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN')); sc.collection.objects.link(sun); sun.data.energy = .10 if night else 5.5; sun.data.color = (.6, .7, 1.) if night else (1., .93, .82)
            sun.rotation_euler = (math.radians(55), 0, math.radians(-150 if not night else 40)); sun.data.angle = .03
        for i, (x, y, z, rng, st, sh) in enumerate(LIGHTS):
            if far or flat: continue
            l = bpy.data.objects.new('l', bpy.data.lights.new('l', 'POINT')); sc.collection.objects.link(l); l.location = B((x, y, z)); l.data.color = (1., .6, .3) if i == 0 else (.62, .8, 1.)
            l.data.energy = st * 1.6 * rng * rng * (.45 if (i == 1 and lit <= 0) else 1.); l.data.shadow_soft_size = .3; l.data.use_shadow = bool(sh)
        if not flat:
            for (c, r, u, s, cl, zone) in CARDS:
                if far and zone: continue
                c, r, u = np.array(c), np.array(r), np.array(u); gm = material('glow', (0, 0, 0), (FIRE, ICEGLOW, DAY)[cl], 3. * s * k, shade=False, alpha=.7 * s, soft=True)
                simple('glow', [c - r - u, c + r - u, c + r + u, c - r + u], [(0, 1, 2, 3)], gm, uv=True)
            # the ribbon of light above the fall: upright rays along a slow wave
            g = np.random.default_rng(5); rm = [material('ray%d' % q, (0, 0, 0), tuple(np.array(AURORA) * (1 - q * .25) + np.array(ICEGLOW) * q * .25), (1.6 if night else 2.6), shade=False, alpha=(.5 if night else .34) * (1 - q * .2), soft=True) for q in range(3)]
            if not inside:
                for i in range(46):
                    t = i / 45.; x = -30. + 60. * t; z = 72. + 9. * math.sin(t * 7.) + 4. * math.sin(t * 17.); y = 66. + 4. * math.sin(t * 5. + 1.); h = g.uniform(5., 11.); wd = g.uniform(.9, 1.8)
                    simple('ray', [(x - wd, y - h * .3, z), (x + wd, y - h * .3, z), (x + wd, y + h, z), (x - wd, y + h, z)], [(0, 1, 2, 3)], rm[i % 3], uv=True)
                # the glints the wind carries from the butte to the hole
                if not far:
                    cm = material('mote', (0, 0, 0), (.8, .95, 1.), 3. * k, shade=False, alpha=.8, soft=True)
                    for t in np.linspace(.03, .97, 26):
                        c = np.array(TAKE) + (np.array((0., 22.5, 58.)) - np.array(TAKE)) * t + (g.uniform(-.5, .5), 1.2 + g.uniform(-.4, .4), g.uniform(-.5, .5)); s = .07
                        simple('mote', [c + (-s * 3, -s, 0), c + (s * 3, -s, 0), c + (s * 3, s, 0), c + (-s * 3, s, 0)], [(0, 1, 2, 3)], cm, uv=True)
            if inside and lit < 5 and v.startswith('wheel'):
                vm = material('windray', (0, 0, 0), VOIDGLOW, 2.2, shade=False, alpha=.5, soft=True)
                for i in range(14): y = GY[1] + .5 + g.uniform(0, 3.); z = WIND[2] + g.uniform(-.9, .9); x = g.uniform(-3.6, 2.); simple('mote', [(x, y - .05, z), (x + 1.8, y - .05, z), (x + 1.8, y + .05, z), (x, y + .05, z)], [(0, 1, 2, 3)], vm, uv=True)
        if inside:   # the light of the room itself, which the game gives every wall and which no wall here would let in
            l = bpy.data.objects.new('fill', bpy.data.lights.new('fill', 'POINT')); sc.collection.objects.link(l); l.location = B(cam_at); l.data.color = (.6, .75, 1.); l.data.energy = 70.; l.data.use_shadow = False; l.data.shadow_soft_size = 2.
        if man is not None: person(man)
        cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.clip_start = .15; cam.data.clip_end = 3000
        if v == 'plan': cam.data.type = 'ORTHO'; cam.data.ortho_scale = 190.; cam.location = B(cam_at); cam.rotation_euler = (0, 0, math.radians(-90))
        else: cam.data.sensor_fit = 'VERTICAL'; cam.data.angle_y = math.radians(fov); cam.location = B(cam_at); cam.rotation_euler = (Vector(B(target)) - Vector(B(cam_at))).to_track_quat('-Z', 'Y').to_euler()
        sc.render.filepath = os.path.join(folder, 'rime_%s_%s.png' % (tag, v)); bpy.ops.render.render(write_still=True); print('PICTURE', sc.render.filepath, flush=True)


if __name__ == '__main__':
    a = sys.argv[sys.argv.index('--') + 1:]; out, pv, data = a[0], a[1], a[2]; FAST = '+fast' in a; K.FAST = FAST
    solids(); good = check_route()
    if '+route' in a: sys.exit(0 if good else 1)
    parts = {}
    def mk(name, fn, seed, ao=2.4, light=None, bake=True): parts[name] = K.make(name, fn, out, seed, ao=ao, samples=8, light=light, bake=bake)
    mk('place_rime_fall', fall_part, 41, 3.); mk('place_rime_crag', crag_part, 42, 3.); mk('place_rime_butte', butte_part, 43, 2.4); mk('place_rime_land', land_part, 44, 3.)
    mk('place_rime_gallery', gallery_part, 45, light=pool_field); mk('place_rime_fires', fires_part, 46, 1.); mk('place_rime_breach', breach_part, 47, light=pool_field); mk('place_rime_stair', stair_part, 48, light=pool_field)
    mk('place_rime_guard', guard_part, 49, light=pool_field); mk('place_rime_door', door_part, 50, 1.); mk('place_rime_melt', melt_part, 51, 1.)
    mk('place_rime_far', far_part, 41, bake=False)
    n = {k: len(v[0][1]) for k, v in parts.items()}
    near = sum(v for k, v in n.items() if k != 'place_rime_far') + 2 * n['place_rime_door'] + 3 * n['place_rime_melt']; far = n['place_rime_far']
    print('TOTAL near', near, 'far', far, 'solids', len(SOL), flush=True)
    if data != '-' and good: emit(data, (near, far))
    if pv != '-':
        os.makedirs(pv, exist_ok=True); tag = next((x[5:] for x in a if x.startswith('+tag=')), 'r1'); want = next((x[6:].split(',') for x in a if x.startswith('+view=')), list(VIEWS))
        pictures(parts, pv, tag, want)
    print('DONE', flush=True)
