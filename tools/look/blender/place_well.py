"""The Veilwell, sixth of the six hidden places: a ring of twelve standing stones 40 m wide on a chalk plinth, a stone
disc that hangs 27 m over its middle with motes raining upward, and on the ground the shadow of a tower that is not
there. In the Veil the tower stands, 60 m high: three floors of 9 m, joined by mirror stairs that Glass grows. Behind
the ring lie the breach hall, the hall of the Well Warden and the shrine. Run inside Blender:
  blender -b --factory-startup -t 4 -P place_well.py -- <Resources/Look/Kit or -> <picture folder or -> <PlaceWell.Data.cs or -> [+fast] [+view=a,b] [+tag=r1]
Frame of the design: origin = the sill of the gate stones on the plinth; x across, y up, z goes in.
This script is the one source of the numbers: it makes the meshes (place_well_*.bytes), the pictures, the table of
solid boxes, doors, lights and objects the game reads (Gameplay/Places/PlaceWell.Data.cs), and it walks the way of the
plan over the solid boxes before it writes anything. The mesh tools are those of place_base.py and place_tide.py."""
import bpy, sys, os, math, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import kitlib, place_kiln as K, place_tide as T
from kitlib import fbm
from place_base import Part, shell, lid, sheet, grid, tunnel, slabs, circ_loop, rect_loop, door_x, door_z, sm, B, material, put, cuboid, person, f
from place_tide import band, round_room

# ---------------------------------------------------------------- the plan (metres)
HW = 1.7                                     # half the width of every door
RC, RR = (0., 22.), 20.                      # the ring of standing stones: middle, radius
STONE_H = (15.5, 14., 12., 12., 14.5, 16.5, 13.5, 15.5, 12., 12., 16., 14.)   # stone k stands at 15 + 30 k degrees; 2, 3 and 8, 9 carry the lintels
LEAN = .035                                  # every stone leans outward this much for each metre of height
TI, TO, TH = 7.5, 8.8, 60.                   # the tower of the Veil: inner and outer radius, height
SHAFT = 3.                                   # the well runs up through every floor; outside, the hub of the wheel closes it at the top
FLOORS = (9., 18., 27.)
SDEG, SN, RISE = 4.75, 30, .3                # a mirror stair: degrees for each step, steps, rise
SR0, SR1 = 5.9, 7.5                          # a stair lies between these radii
STAIRS = ((0., 0.), (180., 9.), (0., 18.))   # where each stair begins (degrees) and at which height
HOLE = ((6, 7, 8, 9), (18, 19, 20, 21), (6, 7, 8, 9))   # the pieces of the outer floor ring (15 degrees each) that are open over each stair
SOCK_A = (67.5, 157.5, 247.5, 337.5); SOCK_R = 6.4
SOCK_F = ('ember', 'storm', 'glass', 'void'); SOCK_W = (0, 1, 0, 1)      # the family each socket shows; 1 = seen only in the Veil
STILL = (22.5, 3.75)                         # the still stone: degrees, radius
BC, BR, BW, BT = (0., 60.), 13., 7., 10.5    # breach hall: middle, radius, wall height, crown of the vault
GC, GR, GW, GT = (0., 92.), 15., 8.5, 13.
SHR = (-5., 5., 110., 118.); SHH = 7.
SIDE = 114.                                  # the side door of the shrine, along z
SHADE = .395                                 # metres of shadow for each metre of tower
CROWN = (4.5, 2., 6.5, 0., 3., 7., 1.5, 5., 0., 2.5, 6., 3.5, 0., 5.5, 2., 4.)   # the broken crown of the tower, 16 teeth
FAST = False


def pol(a, r, y=0., c=None):
    c = RC if c is None else c; t = math.radians(a); return (c[0] + r * math.cos(t), y, c[1] + r * math.sin(t))
def trad(y): return TO - .9 * min(y, 55.) / 55.     # the outer radius of the tower at a height


# ---------------------------------------------------------------- solid boxes; each belongs to a world
SOL = K.SOL; WORLD = []                      # 0 always, 1 only in the Veil, 2 only outside, 11 to 13 a grown mirror stair
box, rbox, slab12 = K.box, K.rbox, K.slab12
def world(w): WORLD.extend([w] * (len(SOL) - len(WORLD)))


def solids():
    box('plinth', -25, 25, -10, 0, -12, 121); K.ramp('ramp', 7., (-12., 0.), (-34., -9.5), 4.)
    for k, h in enumerate(STONE_H):
        a = 15. + 30. * k; c = pol(a, RR + LEAN * h / 2); rbox('stone', c[0], h / 2, c[2], 3.0, h, 1.7 + LEAN * h, 90. - a)
    for zc in (RC[1] - RR * math.sin(math.radians(75.)) - LEAN * 12., RC[1] + RR * math.sin(math.radians(75.)) + LEAN * 12.): box('lintel', -7.1, 7.1, 12., 13.6, zc - 1.1, zc + 1.1)
    K.ring('rim', RC, SHAFT, .45, 0, .35, n=16)
    for a in SOCK_A: c = pol(a, SOCK_R); rbox('socket', c[0], 27.55, c[2], 1.1, 1.1, 1.1, 90. - a)
    c = pol(STILL[0], STILL[1]); rbox('still stone', c[0], 27.5, c[2], .7, 1., .7, 90. - STILL[0])
    # the halls behind the ring
    round_room('breach', BC, BR, 2.5, 0, 11., ((-1, 43., 0., 5.), (1, 75., 0., 5.))); slab12('breach roof', BC, 15.5, 11., 12.)
    round_room('guardian', GC, GR, 2.5, 0, 13.5, ((-1, 75., 0., 5.), (1, 110., 0., 5.))); slab12('guardian roof', GC, 17.5, 13.5, 14.5); slab12('dais', (0., 101.), 3., 0., .3)
    for k in range(6): c = pol(60. * k, 12.3, c=GC); rbox('pillar', c[0], 3.75, c[2], 1.6, 7.5, 1.0, 90. - 60. * k)
    box('shrine wall', -6.2, -5, 0, 8, 110, 119.2); box('shrine wall', -6.2, 6.2, 0, 8, 118, 119.2); box('shrine wall', 5, 6.2, 0, 8, 110, SIDE - HW); box('shrine wall', 5, 6.2, 0, 8, SIDE + HW, 119.2)
    box('shrine wall', 5, 6.2, 4.2, 8, SIDE - HW, SIDE + HW); box('shrine roof', -6.2, 6.2, SHH, 8, 110, 119.2); box('pedestal', -.6, .6, 0, 1.1, 113.4, 114.6)
    world(0)
    # the tower, real in the Veil only: its wall with the door, three ring floors, the rail round the well
    K.ring('tower', RC, TI, TO - TI, 0, 34., n=24, skip=(17, 18, 19))
    for s in (-1, 1): box('tower jamb', min(s * HW, s * 3.3), max(s * HW, s * 3.3), 0, 34., RC[1] - TO, RC[1] - TI + .45)
    box('tower lintel', -HW, HW, 5., 34., RC[1] - TO, RC[1] - TI + .45)
    for i, y in enumerate(FLOORS):
        K.ring('floor', RC, SHAFT, 5.5 - SHAFT, y - .5, y, n=24); K.ring('floor', RC, 5.5, TI - 5.5, y - .5, y, n=24, skip=HOLE[i]); K.ring('rail', RC, SHAFT, .3, y, y + 1.1, n=24)
    world(1)
    for k, (a0, y0) in enumerate(STAIRS):
        for i in range(SN): c = pol(a0 + (i + .5) * SDEG, (SR0 + SR1) / 2); rbox('stair', c[0], y0 + RISE * (i + .5), c[2], .8, RISE, SR1 - SR0, 90. - (a0 + (i + .5) * SDEG))
        world(11 + k)
    # the disc, real outside only
    K.ring('disc', RC, SHAFT, TO - SHAFT, 26.4, 27., n=24); K.ring('kerb', RC, TO - .5, .5, 27., 27.5, n=24)
    world(2)


def hub_boxes(top): return [('hub', RC[0], top - .3, RC[1], 2 * SHAFT * math.tan(math.radians(15.)) + .02, .6, 2 * SHAFT, 90. - 30. * k, 0.) for k in range(6)]


# the five doors: middle x y z, size x y z (the gate is the shadow and has no stone; hall door, breach exit, shrine door, side door)
DOORS = ((0., 2.3, 2.3, 0., 0., 0.), (0., 2.5, 45.75, 2 * HW, 5., .9), (0., 2.5, 75., 2 * HW, 5., .9), (0., 2.5, 108.5, 2 * HW, 5., .9), (5.6, 2.1, SIDE, .9, 4.2, 2 * HW))
# lights: x y z, range, strength, shadows (six in all, one with shadows)
LIGHTS = ((RC[0], 2.4, RC[1], 16., 1.8, 0), (RC[0], 22.5, RC[1], 20., 2.0, 0), (RC[0], 30.5, RC[1], 14., 1.6, 0), (0., 6.5, 60., 20., 2.2, 0), (0., 8., 92., 20., 2.5, 1), (0., 4.6, SIDE, 10., 1.6, 0))
# light painted into the stone of the rooms: x y z, reach, strength
POOLS = ((0., 0., 60., 11., .9), (0., 6., 60., 8., .5), (0., 0., 45.5, 4., .5), (0., 0., 75., 4., .5), (0., 0., 92., 13., .9), (0., 7., 92., 9., .5), (0., 0., 101., 5., .5), (0., 0., 108.5, 4., .5), (0., 1., SIDE, 5., 1.), (0., 5., SIDE, 5., .5),
         (RC[0], 0., RC[1], 9., .9), (RC[0], 9., RC[1], 8., .8), (RC[0], 18., RC[1], 8., .8), (RC[0], 27., RC[1], 9., .9), (RC[0], 40., RC[1], 12., .7)) \
    + tuple(pol(k * 45., r, 2., c=c) + (5., .45) for (c, r) in ((BC, BR), (GC, GR)) for k in range(8))
# light laid over the picture: middle, half size right, half size up, strength, colour (0 the well's own, 1 daylight), where (0 outside, 1 breach hall, 2 guardian's hall and shrine).
# A card twice as tall as wide is a blade of light, every other one a ring with a dark heart.
CARDS = (((RC[0], .12, RC[1]), (2.7, 0, 0), (0, 0, 2.7), .9, 0, 0), ((RC[0], 24.3, RC[1]), (5.6, 0, 0), (0, 0, 5.6), .8, 0, 0),
         ((0., 5.3, 60.), (.9, 0, 0), (0, 5.3, 0), .55, 1, 1), ((0., 5.3, 60.), (0, 0, .9), (0, 5.3, 0), .55, 1, 1), ((0., .07, 60.), (3.3, 0, 0), (0, 0, 3.3), .8, 0, 1),
         ((0., 6.5, 92.), (1.1, 0, 0), (0, 6.5, 0), .55, 1, 2), ((0., 6.5, 92.), (0, 0, 1.1), (0, 6.5, 0), .55, 1, 2), ((0., .07, 92.), (4., 0, 0), (0, 0, 4.), .8, 0, 2),
         ((0., .07, SIDE), (1.5, 0, 0), (0, 0, 1.5), .9, 0, 2), ((0., 3.3, SIDE), (.3, 0, 0), (0, 2.2, 0), .7, 0, 2), ((0., 3.3, SIDE), (0, 0, .3), (0, 2.2, 0), .7, 0, 2))
LAMPS = ((0., 0., -6.), (0., 0., 41.), (0., 0., 78.5))
# objects the game's own object system keeps: kind, family, x y z, yaw, id, link (the stairs, the sockets and the still stone are the place's own)
OBJ = (('Stele', 'Glass', -5.5, 0., -8.5, 180., 6001, -1), ('Node', 'Glass', 14., 0., -7., 30., 6002, -1), ('Node', 'Ember', -15., 0., -6.5, 200., 6003, -1), ('Node', 'Storm', -21.5, 0., 52., 90., 6004, -1),
       ('Node', 'Void', 21.5, 0., 70., 270., 6005, -1), ('LightCage', 'Glass', -13., 0., 30., 120., 6006, -1), ('HollowBoulder', 'Void', 13.5, 0., 31., 40., 6007, -1), ('Breakable', 'Glass', 9.5, 0., 54., 0., 6008, -1),
       ('Breakable', 'Glass', -9.8, 0., 66., 0., 6009, -1), ('Breakable', 'Glass', 11., 0., 99., 0., 6010, -1), ('EchoChest', 'Glass', -3.8, 0., 116.6, 90., 6011, -1), ('Breakable', 'Glass', 3.9, 0., 116.9, 0., 6012, -1))
POINTS = (('BreachCentre', 0., 0., 60.), ('GuardianCentre', 0., 0., 92.), ('GuardianSpawn', 0., .3, 101.), ('ShrineSpot', 0., 1.15, SIDE), ('ShortCutEnd', 12., 0., SIDE), ('GateOutside', 0., 0., -8.),
          ('FootSpot', 0., 0., 10.), ('TowerCentre', RC[0], 0., RC[1]), ('WheelCentre', RC[0], 27., RC[1]), ('LiftHead', RC[0], 27., RC[1]), ('LiftFoot', RC[0], .3, RC[1]), ('StillAt',) + pol(STILL[0], STILL[1], 28.))


def spiral(k):
    a0, y0 = STAIRS[k]; return [pol(a0 - 6., 6.7, y0) + (9 + k,)] + [pol(a0 + (i + .5) * SDEG, 6.7, y0 + RISE * (i + 1)) + (0,) for i in range(0, SN, 3)] + [pol(a0 + (SN - .5) * SDEG, 6.7, y0 + 9.) + (0,), pol(a0 + SN * SDEG + 4., 6.7, y0 + 9.) + (0,)]
def round27(angles, r=5.1): return [pol(a, r, 27.) + (0,) for a in angles]
# the way of the plan: x y z and how he gets THERE (0 walk, 4 through a door, 6 the hub of the wheel as a lift, 7 he shifts into the Veil where he stands,
# 8 he shifts back, 9 to 11 he walks there and Glass grows mirror stair 1 to 3)
ROUTE = [(0, -9.3, -33.5, 0), (0, 0, -11.5, 0), (0, 0, -1., 0), (0, 0, 5., 4), (0, 0, 10., 0), (0, 0, 10., 7), (0, 0, 12.2, 0), (0, 0, 16., 4)] + spiral(0) + spiral(1) + spiral(2) \
    + round27((150., 157.5, 202.5, 247.5, 292.5, 337.5)) + [pol(337.5, 5.1, 27.) + (8,)] + round27((22.5,), 5.3) + round27((67.5, 112.5, 157.5, 202.5, 247.5)) + [(RC[0], 27., RC[1], 0), (RC[0], .3, RC[1], 6)] \
    + [(0, 0, 27., 0), (0, 0, 39.5, 0), (0, 0, 48.5, 4), (0, 0, 60., 0), (0, 0, 71.5, 0), (0, 0, 78.5, 4), (4.2, 0, 92., 0), (4.2, 0, 104., 0), (0, 0, 105.5, 0), (0, 0, 111., 4), (0, 0, 112.4, 0), (3.2, 0, SIDE, 0), (7.6, 0, SIDE, 4),
       (12., 0, SIDE, 0), (23., 0, 112., 0), (23., 0, -9., 0), (0, 0, -11.5, 0)]


# ---------------------------------------------------------------- the same plain maths as PlaceWellPlan (C#), to walk the way before anything is written
def _tobox(s, v):
    if s[7] == 0. and s[8] == 0.: return v
    y, p = -math.radians(s[7]), -math.radians(s[8]); cy, sy, cp, sp = math.cos(y), math.sin(y), math.cos(p), math.sin(p); x = v[0] * cy + v[2] * sy; z = -v[0] * sy + v[2] * cy; return (x, v[1] * cp - z * sp, v[1] * sp + z * cp)
def _in(s, q): d = _tobox(s, (q[0] - s[1], q[1] - s[2], q[2] - s[3])); return abs(d[0]) < s[4] / 2 and abs(d[1]) < s[5] / 2 and abs(d[2]) < s[6] / 2
def _down(s, eye, best):
    o = _tobox(s, (eye[0] - s[1], eye[1] - s[2], eye[2] - s[3])); d = _tobox(s, (0., -1., 0.)); t0, t1 = 0., best
    for k in range(3):
        h = s[4 + k] / 2
        if abs(d[k]) < 1e-6:
            if abs(o[k]) > h: return None
            continue
        a, b = (-h - o[k]) / d[k], (h - o[k]) / d[k]; a, b = min(a, b), max(a, b); t0 = max(t0, a); t1 = min(t1, b)
        if t0 > t1: return None
    return max(t0, 0.)
def live(inner, grown, lift):
    """the solid boxes of one state of the place"""
    L = [s for s, w in zip(SOL, WORLD) if w == 0 or (w == 1 and inner) or (w == 2 and not inner) or (w >= 11 and inner and grown & (1 << (w - 11)))]
    return L + (hub_boxes(lift) if not inner else [])
def ground(L, x, z, frm, reach=60.):
    best = reach; hit = False
    for s in L:
        if abs(x - s[1]) > 40 or abs(z - s[3]) > 80: continue
        t = _down(s, (x, frm, z), best)
        if t is not None: best = t; hit = True
    return frm - best if hit else None
def blocked(L, q):
    near = [s for s in L if abs(q[0] - s[1]) < max(s[4], s[6]) + 1 and abs(q[2] - s[3]) < max(s[4], s[6]) + 1]
    for dy in (.52, 1.05, 1.73):
        for (dx, dz) in [(0, 0)] + [(.32 * math.cos(a * math.pi / 4), .32 * math.sin(a * math.pi / 4)) for a in range(8)]:
            if any(_in(s, (q[0] + dx, q[1] + dy, q[2] + dz)) for s in near): return True
    return False
def check_route():
    inner, grown, lift = False, 0, 27.; L = live(inner, grown, lift); at = ROUTE[0]; y = ground(L, at[0], at[2], at[1] + .45); assert y is not None and abs(y - at[1]) < .12, ('start', y); bad = 0
    for i in range(1, len(ROUTE)):
        to = ROUTE[i]; mode = to[3]
        if mode in (7, 8):
            inner = mode == 7; L = live(inner, grown, lift); y = ground(L, to[0], to[2], to[1] + .45, 2.05)
            if y is None or abs(y - to[1]) > .06 or blocked(L, to[:3]): print('ROUTE leg', i, 'the shift leaves him without a floor or in stone', to, y, flush=True); bad += 1
            at = to; continue
        if mode == 6:
            if inner or abs(at[1] - lift) > .01: print('ROUTE leg', i, 'no lift under him', flush=True); bad += 1
            lift = to[1]; L = live(inner, grown, lift); at = to; continue
        flat = math.hypot(to[0] - at[0], to[2] - at[2]); n = max(1, math.ceil(flat / .2)); y = at[1]
        for j in range(n + 1):
            t = j / n; x, z = at[0] + (to[0] - at[0]) * t, at[2] + (to[2] - at[2]) * t; h = ground(L, x, z, y + .45)
            if h is None or abs(h - y) > .4: print('ROUTE leg', i, 'no floor or a step of', None if h is None else round(h - y, 3), 'at', round(x, 2), round(y, 2), round(z, 2), flush=True); bad += 1; break
            y = h
            if blocked(L, (x, y, z)): print('ROUTE leg', i, 'stone in the way at', round(x, 2), round(y, 2), round(z, 2), flush=True); bad += 1; break
            if mode == 4:
                sx, sz = -(to[2] - at[2]) / flat, (to[0] - at[0]) / flat
                if blocked(L, (x + sx * 1.18, y, z + sz * 1.18)) or blocked(L, (x - sx * 1.18, y, z - sz * 1.18)): print('ROUTE leg', i, 'narrower than 3 m at', round(x, 2), round(z, 2), flush=True); bad += 1; break
        else:
            if abs(y - to[1]) > .06: print('ROUTE leg', i, 'arrives at', round(y, 3), 'not', to[1], flush=True); bad += 1
        if mode >= 9: grown |= 1 << (mode - 9); L = live(inner, grown, lift)
        at = to
    print('ROUTE', len(ROUTE), 'legs,', bad, 'wrong', flush=True); return bad


# ---------------------------------------------------------------- small mesh tools of this place
def rev(p, prof, seg=24, slot='bone', smooth=True, c=None, flip=False, a0=0.):
    """a turned shape without a lid: prof is (radius, height); going up it faces outward, going outward at one height it faces down"""
    c = RC if c is None else c; pr = np.array(prof, float); a = np.arange(seg) * 2 * math.pi / seg + a0
    V = np.stack([c[0] + pr[:, :1] * np.cos(a)[None], c[1] + pr[:, :1] * np.sin(a)[None], np.repeat(pr[:, 1:2], seg, 1)], 2).reshape(-1, 3)
    p.k.add(V, [(i * seg + j, i * seg + (j + 1) % seg, (i + 1) * seg + (j + 1) % seg, (i + 1) * seg + j) for i in range(len(pr) - 1) for j in range(seg)], None, smooth, slot, flip=flip)
def annulus(p, c, r0, r1, y, slot, a0=0., a1=360., up=True, n=24):
    A = np.radians(np.linspace(a0, a1, n + 1)); V = [(c[0] + rr * math.cos(a), y, c[1] + rr * math.sin(a)) for rr in (r0, r1) for a in A]
    p.add(V, [(j, j + 1, n + 2 + j, n + 1 + j) for j in range(n)], slot, False, up=up)
def arc_block(p, c, a0, a1, r0, r1, y0, y1, slot='bone', cell=2.2, r=.08, chip=1., amt=.04, faces='xXyYzZ'):
    """a stone bent along an arc; x of the stone is the radius, y the way along the arc"""
    rm = (r0 + r1) / 2
    def warp(V): t = V[:, 1] / rm; return np.stack([c[0] + V[:, 0] * np.cos(t), c[1] + V[:, 0] * np.sin(t), V[:, 2]], 1)
    p.k.block((r0, math.radians(a0) * rm, y0), (r1, math.radians(a1) * rm, y1), cell=cell, r=r, faces=faces, amt=amt, chip=chip, warp=warp, slot=slot)
def wedges(p, c, r0, r1, y, a0=0., a1=360., slot='bone', depth=1.6, gap=.06, jit=.02, miss=.02):
    """rings of wedge slabs between two angles"""
    g = p.g; V = []; F = []; R = []; r = r0; span = math.radians(a1 - a0)
    while r < r1 - .3:
        d = min(depth * g.uniform(.85, 1.2), r1 - r); n = max(2, int(round(span * (r + d / 2) / g.uniform(1.7, 2.4)))); s0 = math.radians(a0) + (g.uniform(0, 6.3) if a1 - a0 >= 359.9 else 0.)
        for i in range(n):
            a, b = s0 + i * span / n, s0 + (i + 1) * span / n; ga, gb = gap / max(r, .5), gap / (r + d)
            q = [(r + gap, a + ga), (r + d - gap, a + gb), (r + d - gap, b - gb), (r + gap, b - ga)]; q = [(c[0] + rr * math.cos(aa), c[1] + rr * math.sin(aa)) for rr, aa in q]
            if g.random() < miss: continue
            K._slab(V, F, R, q, y, g, jit)
        r += d
    if V: p.add(V, F, slot, False, rnd=np.array(R))
def wallline(p, c, r, y0, y1, slot='glow', gaps=(), n=36):
    """a line of light round the inside of a round wall, with gaps where the doors are"""
    run = []
    def out():
        if len(run) > 1: p.add([pol(a, r, y, c) for y in (y0, y1) for a in run], [(j, len(run) + j, len(run) + j + 1, j + 1) for j in range(len(run) - 1)], slot, False, out=(c[0], (y0 + y1) / 2, c[1]), inv=True)
    for a in np.arange(n + 1) * 360. / n:
        if any(abs((a - g + 180) % 360 - 180) < w for g, w in gaps): out(); run = []; continue
        run.append(a)
    out()
def megalith(p, c, a, h, wide=3.2, deep=1.8, lean=LEAN, taper=.22, slot='bone', courses=None, cell=2.4, core=True):
    """a standing stone of three or four great blocks with dark joints; a = the way out of the ring it stands in (degrees)"""
    g = p.g; t = math.radians(a); rad = np.array((math.cos(t), 0., math.sin(t))); tan = np.array((-math.sin(t), 0., math.cos(t))); c = np.array(c, float)
    def warp(V): k = 1 - taper * V[:, 2] / h; return B(c + np.outer(V[:, 0] * k + lean * V[:, 2], rad) + np.outer(V[:, 1] * k, tan) + np.outer(V[:, 2], (0., 1., 0.)))
    n = courses or (4 if h > 14.2 else 3); wts = g.uniform(.8, 1.25, n); cut = [0.] + [float(x) for x in np.cumsum(wts) / wts.sum() * h]
    for i in range(n):
        j = g.uniform(0., .1); p.k.block((-deep / 2 + j, -wide / 2 + j, cut[i] + (.07 if i else 0.)), (deep / 2 - j * .5, wide / 2 - j, cut[i + 1] - (.07 if i < n - 1 else 0.)), cell=cell, r=.16, faces='xXyYzZ', amt=.07, chip=1.6, warp=warp, slot=slot)
    if core: p.k.block((-deep / 2 + .28, -wide / 2 + .28, .1), (deep / 2 - .28, wide / 2 - .28, h - .4), cell=30., r=.01, faces='xXyY', amt=0., chip=0., jit=0., rot=0., warp=warp, slot='dark')
    return rad, tan
def crystal(p, at, d, r, h, slot, sides=6, tip=.3, flat=1., foot=.8, lean=0.):
    """one cut crystal; flat under 1 makes a blade. The fourth colour value runs from 0.75 at the root to 1 at the tip."""
    k = p.k; u, w, d = K.axes(B(d)); rnd = k.rng.random(); a = np.arange(sides) * 2 * math.pi / sides + rnd * 6; q = B(at)
    rr = r * (1 + .15 * np.sin(a * 2.3 + rnd * 9)); C = (np.cos(a) * rr)[:, None] * u + (np.sin(a) * rr * flat)[:, None] * w
    A = q + C * foot; Bq = q + C + d * h * (1 - tip); Tp = q + d * h + (u * math.cos(rnd * 20) + w * math.sin(rnd * 20)) * r * lean; V = []; F = []; W = []
    for i in range(sides):
        j = (i + 1) % sides; n = len(V); V += [A[i], A[j], Bq[j], Bq[i], Bq[i], Bq[j], Tp]; F += [(n, n + 1, n + 2), (n, n + 2, n + 3), (n + 4, n + 5, n + 6)]; m = .75 + .25 * (1 - tip); W += [.75, .75, m, m, m, m, 1.]
    V = np.array(V); F = np.array(F); c = q + d * h * .4; nn = np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]]); bad = (nn * (V[F].mean(1) - c)).sum(1) < 0; F[bad] = F[bad][:, ::-1]
    k.add(V, F, rnd, False, slot, free=np.array(W))
def habit(p, fam, at, d, size):
    """a cluster in the habit of its family: Ember fat points packed close, Storm a thin spine with forks, Void slabs with flat heads, Glass thin blades in a fan"""
    g = p.g; at = np.array(at, float); d = np.array(d, float); d /= np.linalg.norm(d); s = np.cross(d, (.31, .22, .93)); s /= np.linalg.norm(s); t = np.cross(d, s)
    if fam == 'ember':
        crystal(p, at, d, size * .30, size * 1.5, fam, 6, tip=.28)
        for i in range(4): a = i * 1.571 + g.uniform(0, .5); o = s * math.cos(a) + t * math.sin(a); crystal(p, at + o * size * .32, d + o * g.uniform(.35, .7), size * g.uniform(.17, .24), size * g.uniform(.6, 1.05), fam, 6, tip=.3)
    elif fam == 'storm':
        crystal(p, at, d, size * .10, size * 1.8, fam, 5, tip=.5)
        for i in range(6):
            a = i * 2.4; o = s * math.cos(a) + t * math.sin(a); hg = g.uniform(.15, 1.25); crystal(p, at + d * size * hg, d * .55 + o, size * .055, size * g.uniform(.45, .8) * (1.2 - .5 * hg), fam, 4, tip=.6)
    elif fam == 'void':
        for i in range(4): a = i * 1.571 + .4; o = s * math.cos(a) + t * math.sin(a); k = 1. if i == 0 else g.uniform(.55, .85); crystal(p, at + o * size * .34, d - o * .22, size * .26 * k, size * 1.5 * k, fam, 4, tip=.1, flat=.6, foot=.95)
    else:
        for i in range(6): a = (i - 2.5) * .3; o = s * math.sin(a); crystal(p, at + o * size * .5 + t * g.uniform(-.1, .1) * size, d * math.cos(a) + o * .9, size * .2, size * g.uniform(1.1, 1.9) * (1 - .12 * abs(i - 2.5)), fam, 4, tip=.35, flat=.22)
def vault(p, c, R, hw, ht, r0, slot='bone', nr=6, na=32, amp=.3, seed=9):
    """the vault of a round room with an eye in its crown, seen from below; gives the height of the rim of the eye"""
    A = np.arange(na) * 2 * math.pi / na; V = []
    for r in np.linspace(r0, R + .9, nr + 1):
        for a in A: V.append((c[0] + r * math.cos(a), hw + (ht - hw) * math.cos(math.pi / 2 * min(r / R, 1.)) ** .8, c[1] + r * math.sin(a)))
    V = np.array(V); V[:, 1] -= amp * (.5 + .5 * fbm(V * .3 + seed, 1., 3, seed)) * sm(r0, r0 + 2., np.hypot(V[:, 0] - c[0], V[:, 2] - c[1]))
    p.add(V, [(i * na + j, (i + 1) * na + j, (i + 1) * na + (j + 1) % na, i * na + (j + 1) % na) for i in range(nr) for j in range(na)], slot, True, up=False); return float(V[:na, 1].mean())
def room(p, c, R, fl, wall_top, seed, doors, n=48):
    ex = math.degrees(math.asin(HW / R)); e = []; holes = []
    for (sg, high) in doors: a = 90. if sg > 0 else 270.; e += [a - ex, a + ex]; holes.append(door_x(0., c[1] + sg * R, fl, fl + high, 1.6))
    return shell(p, circ_loop(c, R, n, tuple(e)), fl, wall_top, 4, 'bone', True, .30, .18, 1.75, ys=(fl + 5.,), holes=tuple(holes), seed=seed, flute=.2)
def frame(p, zc, high, face, deep=.55):
    """a door frame of three great stones; face -1 looks towards the way he comes from"""
    z0, z1 = (zc - deep, zc) if face < 0 else (zc, zc + deep)
    for s in (-1, 1): p.block(min(s * HW, s * (HW + .7)), max(s * HW, s * (HW + .7)), 0., high, z0, z1, 'bone', cell=1.8, r=.07, faces='xXyYZ', chip=.8, amt=.03)
    p.block(-HW - 1., HW + 1., high, high + .9, z0, z1, 'bone', cell=1.8, r=.07, faces='xXyYzZ', chip=.8, amt=.03)
    zf = z0 - .03 if face < 0 else z1 + .03; p.strip([(x, high + .45, zf) for x in np.linspace(-HW - .8, HW + .8, 6)], (0, 0, face), .14, 'glow', lift=0.)
def lamp(p, x, y, z):
    """a small standing light: he wakes at the last one he passed"""
    p.lathe(x, z, [(.3, y), (.3, y + .14), (.12, y + .22), (.09, y + 1.2), (.24, y + 1.3), (.24, y + 1.36), (.02, y + 1.36)], 6, 'dark', amt=0); crystal(p, (x, y + 1.34, z), (0, 1, 0), .1, .55, 'glow', 5)
def seam(p, wall, fam, ang, y0, y1, rfn, out, size, every=2):
    """a dark crack up a wall of the tower with the crystal of one family grown out of it"""
    g = np.random.default_rng(int(ang * 10 + out * 3 + y0)); n = max(2, int((y1 - y0) / 1.5)); P = []; N = []
    for i in range(n + 1):
        y = y0 + (y1 - y0) * i / n; t = math.radians(ang + 2.6 * math.sin(i * 1.3) + g.uniform(-1.2, 1.2)); r = rfn(y); P.append((RC[0] + r * math.cos(t), y, RC[1] + r * math.sin(t))); N.append((math.cos(t), 0., math.sin(t)))
    P = np.array(P); N = np.array(N); Q = wall.at(P, N); fd = N * out; p.strip(Q, fd, .55 if size > .5 else .3, 'dark', lift=.05)
    for i in range(0, n + 1, every):
        j = min(n, i + int(g.integers(0, max(1, every - 1)))); habit(p, fam, Q[j] - fd[j] * .08, fd[j] + np.array((g.uniform(-.5, .5), g.uniform(.2, 1.2), g.uniform(-.5, .5))), size * (g.uniform(.55, .8) if g.random() < .4 else g.uniform(1., 1.6)))


# ---------------------------------------------------------------- part 1: the plinth, the court, the well mouth
def ground_part(p):
    K.mass(p, (-27.5, 27.5, -14.5, 123.5), -10., 0., 'bone', step=3.2, row=2.5, rc=1.2, amp=.5, lip=.3, top=False, to=(-25., 25., -12., 121.), seed=3)
    sheet(p, grid(-25.3, 25.3, 8.5), grid(-12.3, 121.3, 9.5), lambda X, Z: -.03, 'bone', True)
    # the ramp, with its two cheeks
    sheet(p, grid(-7., 7., 3.5), grid(-34., -12., 5.5), lambda X, Z: (Z + 12.) / 22. * 9.5, 'bone', True)
    for s in (-1, 1): p.add([(s * 7., -9.5, -34.), (s * 7., 0., -12.), (s * 7., -10., -12.), (s * 7., -10., -34.)], [(0, 1, 2, 3)], 'bone', False, out=(0., -5., -23.))
    p.add([(-7., -9.5, -34.), (7., -9.5, -34.), (7., -10., -34.), (-7., -10., -34.)], [(0, 1, 2, 3)], 'bone', False, out=(0., -5., -23.))
    # the paved court inside the ring, the way to the gate and the way to the hall
    annulus(p, RC, 0., 18.9, -.012, 'dark', n=40); wedges(p, RC, 3.6, 18.7, .06, slot='bone', depth=2.1)
    slabs(p, -3.4, 3.4, -11.8, 3.3, .06, lambda x, z: True, 'bone', depth=1.9); p.cube(-3.5, 3.5, -.03, -.012, -11.9, 3.4, 'dark', faces='Z')
    slabs(p, -2.6, 2.6, 40.8, 44.6, .06, lambda x, z: True, 'bone', depth=1.7); p.cube(-2.7, 2.7, -.03, -.012, 40.7, 44.7, 'dark', faces='Z')
    # the mouth of the well: a low rim, a dark eye with a ring of light in it
    p.lathe(RC[0], RC[1], [(3.6, 0.), (3.5, .35), (3.0, .35), (3.0, .05)], 28, 'bone', amt=.012); annulus(p, RC, 0., 3.02, .07, 'dark', n=28); annulus(p, RC, 1.7, 2.6, .09, 'glow', n=28)
    for k in range(16): arc_block(p, RC, k * 22.5 + 1.2, k * 22.5 + 21.3, 3.02, 3.58, .3, .52, 'bone', cell=1.6, r=.05, chip=.5, amt=.02)
    for (x, y, z) in LAMPS[:2]: lamp(p, x + 2.9, y, z)


# ---------------------------------------------------------------- part 2: the ring of standing stones
def stones_part(p):
    g = p.g
    for k, h in enumerate(STONE_H):
        a = 15. + 30. * k; rad, tan = megalith(p, pol(a, RR), a, h)
        # the seam of the well's own light up the face that looks at the middle
        P = [np.array(pol(a, RR)) + rad * (-.9 * (1 - .22 * y / h) + LEAN * y - .04) + np.array((0., y, 0.)) for y in np.linspace(1.2, h - 1.2, 8)]; p.strip(P, -rad, .2, 'glow', lift=.0)
        P = [np.array(pol(a, RR)) + rad * (.9 * (1 - .22 * y / h) + LEAN * y + .04) + np.array((0., y, 0.)) for y in np.linspace(h * .45, h - 1., 6)]; p.strip(P, rad, .26, 'glow', lift=.0)
    for sg in (-1, 1):
        zc = RC[1] + sg * (RR * math.sin(math.radians(75.)) + LEAN * 12.); p.block(-7.3, 7.3, 12.02, 13.6, zc - 1.15, zc + 1.15, 'bone', cell=3., r=.16, chip=1.8, amt=.07); p.cube(-6.4, 6.4, 11.95, 12.04, zc - .8, zc + .8, 'dark', faces='xXyY')
    # pieces of the tower that is not there hang in the air round the disc
    for i in range(9): a = 40. * i + 11.; r = 10.5 + 1.6 * (i % 3); y = 21. + 2.1 * ((i * 5) % 7); s = .5 + .16 * (i % 4); p.blob(pol(a, r, y), (s, s * .8, s * .7), 'bone', seed=a)


# ---------------------------------------------------------------- part 3: the disc that hangs over the ring (outside only), its hub, the sockets
def disc_part(p):
    rev(p, [(SHAFT, 24.6), (5.2, 24.85), (7.6, 25.7), (TO, 26.55), (TO, 27.5), (TO - .55, 27.5), (TO - .55, 27.02)], 32, 'bone'); rev(p, [(SHAFT, 24.6), (SHAFT, 27.02)], 32, 'bone', flip=True)
    rev(p, [(4.3, 24.71), (5.5, 24.84)], 32, 'glow'); rev(p, [(6.9, 25.4), (7.15, 25.5)], 32, 'dark')
    annulus(p, RC, SHAFT, TO - .5, 26.93, 'dark', n=32); wedges(p, RC, 3.95, TO - .6, 27., depth=1.5, miss=0.)
    annulus(p, RC, SHAFT, 3.9, 27.01, 'bone', n=32); annulus(p, RC, 3.32, 3.62, 27.03, 'dark', n=32)
    for a in SOCK_A: p.strip([pol(a, r, 27.035) for r in np.linspace(3.5, SOCK_R - .5, 5)], (0, 1, 0), .8, 'dark', lift=0.); annulus(p, RC, TO - 1.25, TO - .6, 27.035, 'dark', a - 24., a + 24., n=8)
def hub_part(p):
    """the hub of the wheel, its top at 0: outside it closes the well, and once the wheel is solved it carries him down"""
    c = (0., 0.); rev(p, [(1.9, -1.3), (SHAFT - .04, -.55), (SHAFT - .04, 0.)], 24, 'bone', c=c); annulus(p, c, 0., SHAFT - .04, 0., 'bone', n=24); annulus(p, c, 0., 1.9, -1.3, 'bone', up=False, n=24)
    annulus(p, c, 0., 1.05, .02, 'bone', n=24); annulus(p, c, 1.05, 1.4, .03, 'glow', n=24); annulus(p, c, 2.3, 2.5, .02, 'bone', n=24); rev(p, [(1.1, -1.32), (1.7, -1.32)], 24, 'glow', c=c)
    for k in range(4): a = math.radians(SOCK_A[k]); p.strip([(r * math.cos(a), .025, r * math.sin(a)) for r in np.linspace(1.4, 2.9, 4)], (0, 1, 0), .5, 'bone', lift=0.)
def sockets_part(p):
    for a in SOCK_A:
        c = pol(a, SOCK_R); p.lathe(c[0], c[2], [(.8, 27.), (.8, 27.22), (.62, 27.34), (.58, 27.86), (.74, 27.98), (.74, 28.1), (.34, 28.1), (.3, 28.), (.02, 28.)], 6, 'bone', amt=.012, smooth=False, rot=math.radians(a))
        p.lathe(c[0], c[2], [(.98, 27.), (.98, 27.08), (.82, 27.1)], 12, 'bone', amt=0); annulus(p, (c[0], c[2]), .4, .7, 28.105, 'glow', n=12)
    c = pol(STILL[0], STILL[1]); p.lathe(c[0], c[2], [(.42, 27.), (.42, 27.14), (.3, 27.2), (.28, 27.86), (.4, 27.96), (.4, 28.), (.02, 28.)], 8, 'bone', amt=.01); annulus(p, (c[0], c[2]), .12, .3, 28.005, 'glow', n=8)
def keys_part(p, veil):
    for a, fam, w in zip(SOCK_A, SOCK_F, SOCK_W):
        if w == veil: habit(p, fam, pol(a, SOCK_R, 28.), (0, 1, 0), 1.05 if fam != 'storm' else .95)


# ---------------------------------------------------------------- part 4: the tower (Veil only) and one mirror stair
_MARK = [0]
def mark(p, label):
    """how many triangles the last stretch of a part cost (only said when one asks with +count)"""
    n = sum(len(t) for t in p.k.T)
    if '+count' in sys.argv: print('   COUNT', label, n - _MARK[0], flush=True)
    _MARK[0] = n
def tower_part(p):
    """the tower as one sees it from outside: its wall with the door, the broken crown, the four great seams"""
    _MARK[0] = 0; ex = math.degrees(math.asin(HW / TO))
    wo = shell(p, circ_loop(RC, TO, 40, (270. - ex, 270. + ex)), 0., 55., 11, 'bone', False, .35, .22, 2.6, L1=circ_loop(RC, TO - .9, 40, (270. - ex, 270. + ex)), holes=(door_x(RC[0], RC[1] - TO, 0., 5., 2.),), seed=41, flute=.25)
    annulus(p, RC, TI - .3, TO - .6, 55., 'bone', n=32); mark(p, 'tower wall')
    for s in (-1, 1): p.block(min(s * HW, s * (HW + .8)), max(s * HW, s * (HW + .8)), 0., 5.2, RC[1] - TO - .55, RC[1] - TO + .1, 'bone', cell=1.8, r=.07, faces='xXyZ', chip=.8, amt=.03)
    p.block(-HW - 1.1, HW + 1.1, 5.2, 6.2, RC[1] - TO - .55, RC[1] - TO + .1, 'bone', cell=1.8, r=.07, faces='xXyzZ', chip=.8, amt=.03); p.strip([(x, 5.7, RC[1] - TO - .58) for x in np.linspace(-HW - .8, HW + .8, 6)], (0, 0, -1), .16, 'glow', lift=0.)
    for k, h in enumerate(CROWN):
        if h > 0.: arc_block(p, RC, k * 22.5 + .6, k * 22.5 + 21.9, TI - .25, TO - .75, 54.9, 55. + h, 'bone', cell=4., r=.12, chip=1.2, amt=.06)
    mark(p, 'door and crown')
    # bands of dark joints round the tower at every floor, so that one reads its three storeys and its height
    for y in (9., 18., 27., 36., 45.): rev(p, [(trad(y) + .33, y - .25), (trad(y) + .5, y - .12), (trad(y) + .5, y + .12), (trad(y) + .33, y + .25)], 40, 'dark', smooth=False)
    for a, fam in zip(SOCK_A, SOCK_F): seam(p, wo, fam, a + 10., 2.5, 52., trad, 1., 1.4, every=4)
    mark(p, 'outer seams')
def tower_in_part(p):
    """the tower from inside: its wall, three ring floors round the well, the rails, the mirrors, a fine seam of each family"""
    _MARK[0] = 0; ei = math.degrees(math.asin(HW / TI))
    wi = shell(p, circ_loop(RC, TI, 32, (270. - ei, 270. + ei)), 0., 55., 8, 'bone', True, .22, .14, 2.6, ys=(5.,), holes=(door_x(RC[0], RC[1] - TI, 0., 5., 2.),), seed=42, flute=.2)
    tunnel(p, -HW, HW, 0., 5., RC[1] - TO - .15, RC[1] - TI + .3, 'bone'); mark(p, 'inner wall')
    for i, y in enumerate(FLOORS):
        h0, h1 = HOLE[i][0] * 15. - 7.5, HOLE[i][-1] * 15. + 7.5
        annulus(p, RC, SHAFT, TI + .2, y - .085, 'dark', n=32); wedges(p, RC, SHAFT + .32, 5.5, y, depth=2.3, miss=0.); wedges(p, RC, 5.5, TI + .15, y, h1, h0 + 360., depth=2.3, miss=0.)
        annulus(p, RC, SHAFT, 5.5, y - .5, 'bone', up=False, n=32); annulus(p, RC, 5.5, TI + .2, y - .5, 'bone', h1, h0 + 360., up=False, n=26); rev(p, [(SHAFT, y - .5), (SHAFT, y + .02)], 24, 'bone', flip=True)
        for a, b in ((h0, h0 - 5.), (h1, h1 + 5.)): p.add([pol(a, 5.5, y - .5), pol(a, TI + .2, y - .5), pol(a, TI + .2, y), pol(a, 5.5, y)], [(0, 1, 2, 3)], 'bone', False, out=pol(b, 6.5, y - .25))
        A = np.linspace(h0, h1, 9); p.add([pol(a, 5.5, yy) for yy in (y - .5, y) for a in A], [(j, j + 1, 10 + j, 9 + j) for j in range(8)], 'bone', False, out=pol((h0 + h1) / 2, 2., y - .25))
        rev(p, [(SHAFT + .3, y - .02), (SHAFT + .3, y + .95), (SHAFT + .36, y + 1.), (SHAFT + .36, y + 1.1), (SHAFT - .06, y + 1.1), (SHAFT - .06, y + 1.), (SHAFT, y + .95)], 24, 'bone', smooth=False); rev(p, [(SHAFT + .31, y + .5), (SHAFT + .31, y + .56)], 24, 'dark')
        rev(p, [(SHAFT + .33, y + .1), (SHAFT + .33, y + .22)], 28, 'glow'); wallline(p, RC, TI - .1, y + .08, y + .24)
    wallline(p, RC, TI - .1, .08, .24, gaps=((270., 16.),)); annulus(p, RC, SHAFT + .45, TI + .2, .04, 'dark', n=32); wedges(p, RC, SHAFT + .7, TI + .1, .1, depth=2.2, miss=0.); mark(p, 'floors')
    # a mirror at the foot of every stair: a dull plate in a dark frame until Glass makes it grow
    for (a0, y0) in STAIRS:
        t = math.radians(a0 - 5.); n = np.array((math.cos(t), 0., math.sin(t))); q = np.array(pol(a0 - 5., TI - .28, y0 + 1.75)); u = np.array((-math.sin(t), 0., math.cos(t)))
        p.add([q - u * .75 - (0, 1.35, 0), q + u * .75 - (0, 1.35, 0), q + u * .75 + (0, 1.1, 0), q + (0, 1.6, 0), q - u * .75 + (0, 1.1, 0)], [(0, 1, 2), (0, 2, 4), (4, 2, 3)], 'glass', False, out=q + n * 3.)
        for sg in (-1, 1): e = q + u * sg * .84 - n * .02; p.tube([e - (0, 1.45, 0), e + (0, 1.2, 0), q + (0, 1.75, 0) - n * .02], .07, 4, 'dark', smooth=False)
    for a, fam in zip(SOCK_A, SOCK_F):
        for y0 in (1.2, 10.2, 19.2, 28.4, 38.): seam(p, wi, fam, a + 10., y0, y0 + (2.4 if y0 < 28. else 7.), lambda y: TI, -1., .5 if y0 < 28. else .8, every=3 if y0 < 28. else 4)
    mark(p, 'mirrors and inner seams')
def stair_part(p):
    """one mirror stair of thirty glass treads, round the middle of the tower, from 0 up to 9; the fourth colour value 0.75 at the wall, 1 at the tip"""
    c = (0., 0.)
    for i in range(SN):
        a0, a1 = i * SDEG, (i + 1) * SDEG + .5; am = (a0 + a1) / 2; y = RISE * (i + 1); P = [pol(a0, SR1 - .03, 0, c), pol(a1, SR1 - .03, 0, c), pol(a1, 6.15, 0, c), pol(am, 5.82, 0, c), pol(a0, 6.15, 0, c)]; W = [.75, .75, .95, 1., .95]
        V = [(q[0], y, q[2]) for q in P] + [(q[0], y - .13 - (.25 if j < 2 else 0.), q[2]) for j, q in enumerate(P)]; F = [(0, 1, 2), (0, 2, 4), (4, 2, 3)]
        p.add(V, F, 'glass', False, up=True, free=np.array(W + W)); p.add(V, [(5 + a, 5 + b, 5 + cc) for a, b, cc in F], 'glass', False, up=False, free=np.array(W + W))
        p.add(V, [(j, (j + 1) % 5, 5 + (j + 1) % 5, 5 + j) for j in (1, 2, 3, 4)], 'glass', False, out=pol(am, 6.9, y - .1, c), free=np.array(W + W))
        # the blade it grew on: a thin fin from the wall under the tread
        q0, q1, q2 = np.array(pol(am, SR1 - .03, y - .2, c)), np.array(pol(am, SR1 - .03, y - 1.5, c)), np.array(pol(am, 6.2, y - .2, c)); s = np.array(pol(am + 90., .035, 0., c))
        for sg in (-1, 1): p.add([q0 + s * sg, q1 + s * sg * .3, q2 + s * sg * .3], [(0, 1, 2)], 'glass', False, out=(q0 + q1 + q2) / 3 - s * sg * 3., free=np.array((.75, .75, 1.)))


# ---------------------------------------------------------------- part 5: the halls behind the ring, seen from outside
def kerbs(p, c, r, n, h, skip=()):
    for k in range(n):
        a = (k + .5) * 360. / n
        if any(abs((a - s + 180.) % 360. - 180.) < w for s, w in skip): continue
        megalith(p, pol(a, r, 0., c), a, h * (.85 + .3 * ((k * 7) % 5) / 4.), wide=2.3, deep=1.2, lean=-.05, taper=.25, courses=1, cell=9., core=False)
def hall_part(p):
    eb = math.degrees(math.asin(HW / 15.5))
    w = shell(p, circ_loop(BC, 15.5, 40, (270. - eb, 270. + eb)), 0., 7.6, 4, 'bone', False, .3, .2, 1.9, L1=circ_loop(BC, 14.9, 40, (270. - eb, 270. + eb)), holes=(door_x(0., BC[1] - 15.5, 0., 5., 2.),), seed=51, flute=.2)
    annulus(p, BC, 12.2, 15.1, 7.6, 'bone', n=40); rev(p, [(12.4, 7.6), (12.1, 12.), (11.6, 12.)], 32, 'bone', c=BC); annulus(p, BC, 1.8, 11.7, 12., 'bone', n=32)
    w = shell(p, circ_loop(GC, 17.5, 44), 0., 9.6, 5, 'bone', False, .3, .2, 1.9, L1=circ_loop(GC, 16.9, 44), seed=52, flute=.2)
    annulus(p, GC, 14.2, 17.1, 9.6, 'bone', n=44); rev(p, [(14.4, 9.6), (14.1, 14.5), (13.6, 14.5)], 36, 'bone', c=GC); annulus(p, GC, 2.2, 13.7, 14.5, 'bone', n=36)
    for (c, r0, y) in ((BC, 1.8, 12.), (GC, 2.2, 14.5)):
        for k in range(12): arc_block(p, c, k * 30. + 1., k * 30. + 29., r0, r0 + .55, y, y + .45, 'bone', cell=1.6, r=.05, chip=.5, amt=.02)
        for a in (0., 90.): t = math.radians(a); d = np.array((math.cos(t), 0., math.sin(t))); p.tube([np.array((c[0], y + .25, c[1])) - d * (r0 + .2), np.array((c[0], y + .25, c[1])) + d * (r0 + .2)], .1, 5, 'dark', smooth=False)
        rev(p, [(r0 - .02, y - 1.6), (r0 - .02, y + .02)], 20, 'bone', c=c, flip=True); rev(p, [(r0 + .6, y + .46), (r0 + .75, y + .5)], 24, 'glow', c=c, flip=True)
    for (c, r, ys) in ((BC, 15.5, (2.5, 5.)), (GC, 17.5, (3.2, 6.4))):
        for y in ys: rr = r - .6 * y / 8.6 + .32; rev(p, [(rr, y - .2), (rr + .14, y - .08), (rr + .14, y + .08), (rr, y + .2)], 40, 'dark', c=c, smooth=False)
    for y in (2.6, 5.3): p.cube(-6.5, 6.5, y - .12, y + .12, 109.6, 119.5, 'dark', faces='xXY')
    kerbs(p, BC, 16.2, 12, 6.2, skip=((270., 24.), (90., 30.))); kerbs(p, GC, 18.2, 14, 7.4, skip=((270., 30.), (90., 26.)))
    # the porch of the hall door, and the shrine with its side door
    for s in (-1, 1): p.block(min(s * HW, s * 3.4), max(s * HW, s * 3.4), 0., 5.4, 42.9, 45.2, 'bone', cell=2.2, r=.12, faces='xXyZ', chip=1.4, amt=.05)
    p.block(-4.2, 4.2, 5.45, 6.9, 42.7, 45.4, 'bone', cell=2.6, r=.14, chip=1.6, amt=.06); p.cube(-3.3, 3.3, 5.38, 5.47, 43., 45.1, 'dark', faces='xXyY'); p.strip([(x, 6.2, 42.66) for x in np.linspace(-3.6, 3.6, 6)], (0, 0, -1), .16, 'glow', lift=0.)
    K.mass(p, (-6.2, 6.2, 109.3, 119.2), 0., 8., 'bone', step=2.6, row=2., rc=.3, amp=.25, lip=.18, top=True, seed=53, holes=(door_z(6.2, SIDE, HW, 0., 4.2, 1.6),), skip='f')
    for s in (-1, 1): p.block(6.15, 6.75, 0., 4.4, SIDE + s * HW - (.6 if s < 0 else 0.), SIDE + s * HW + (.6 if s > 0 else 0.), 'bone', cell=1.8, r=.07, faces='XyYZ', chip=.8, amt=.03)
    p.block(6.15, 6.8, 4.4, 5.3, SIDE - HW - .9, SIDE + HW + .9, 'bone', cell=1.8, r=.07, faces='XyYzZ', chip=.8, amt=.03); slabs(p, 6.3, 12.5, SIDE - 2.2, SIDE + 2.2, .06, lambda x, z: True, 'bone', depth=1.6)


# ---------------------------------------------------------------- parts 6 and 7: the breach hall; the guardian's hall and the shrine
def hall_inside(p, c, R, wt, top, r0, seed, stones, roof):
    w = room(p, c, R, 0., wt, seed, ((-1, 5.), (1, 5.))); eye = vault(p, c, R, wt, top, r0, seed=seed + 1); rev(p, [(r0, eye - .05), (r0, roof + .02)], 20, 'bone', c=c, flip=True)
    annulus(p, c, 0., R + .5, -.02, 'dark', n=40); wedges(p, c, r0 + 1.5, R + .3, .06, depth=2.)
    # the eye of the floor under the eye of the roof: a ring of light with a dark heart, and a line of light at the foot of the wall
    annulus(p, c, 0., r0 + 1.45, .05, 'bone', n=28); annulus(p, c, 0., r0 - .3, .07, 'dark', n=28); annulus(p, c, r0 - .3, r0 + .1, .08, 'glow', n=28); annulus(p, c, r0 + 1.2, r0 + 1.4, .07, 'dark', n=28)
    wallline(p, c, R - .16, .08, .26, gaps=((90., 11.), (270., 11.)), n=48); wallline(p, c, R - .34, wt - .52, wt - .4, n=48); band(p, c, R - .12, wt - .2, .2, 'bone', 32, gaps=())
    for k in range(stones):
        a = (k + .5) * 360. / stones; megalith(p, pol(a, R - .55, 0., c), a, wt - .5, wide=1.7, deep=.8, lean=0., taper=.12, courses=1, cell=9., core=False)
        t = math.radians(a); rad = np.array((math.cos(t), 0., math.sin(t))); P = [np.array(pol(a, R - 1.0, y, c)) for y in np.linspace(.8, wt - 1.6, 6)]; p.strip(P, -rad, .14, 'glow', lift=.0)
    frame(p, c[1] - R + .4, 5., 1); frame(p, c[1] + R - .4, 5., -1); return w
def breach_part(p):
    tunnel(p, -HW, HW, 0., 5., 42.9, BC[1] - BR + .3, 'bone'); sheet(p, (-HW, HW), (42.9, BC[1] - BR + .4), lambda X, Z: .05, 'bone', True)
    hall_inside(p, BC, BR, BW, BT, 1.8, 61, 8, 12.)
    tunnel(p, -HW, HW, 0., 5., BC[1] + BR - .3, GC[1] - GR + .3, 'bone'); sheet(p, (-HW, HW), (BC[1] + BR - .4, GC[1] - GR + .4), lambda X, Z: .05, 'bone', True)
    lamp(p, 2.9, 0., LAMPS[2][2])
def guard_part(p):
    _MARK[0] = 0; c = GC; hall_inside(p, c, GR, GW, GT, 2.2, 71, 10, 14.5); mark(p, 'guard hall')
    for k in range(6):
        a = 60. * k; megalith(p, pol(a, 12.3, 0., c), a, 7.5, wide=1.7, deep=1.1, lean=0., taper=.14, courses=3, cell=4.)
    for k in range(3): a = 30. + 120. * k; arc_block(p, c, a - 37., a + 37., 11.7, 12.9, 7.5, 8.5, 'bone', cell=3., r=.12, chip=1.4, amt=.05)
    p.lathe(0., 101., [(3.1, 0.), (3.0, .3), (2.5, .3)], 12, 'bone', amt=.01, rot=math.radians(15.)); annulus(p, (0., 101.), 0., 2.52, .31, 'dark', n=12); annulus(p, (0., 101.), 1.9, 2.2, .32, 'glow', n=24)
    mark(p, 'guard pillars')
def shrine_part(p):
    """the shrine: a square room, the pedestal with a ring of light at its foot, the side door"""
    c = GC
    tunnel(p, -HW, HW, 0., 5., c[1] + GR - .3, SHR[2] + .25, 'bone'); sheet(p, (-HW, HW), (c[1] + GR - .4, SHR[2] + .1), lambda X, Z: .05, 'bone', True)
    w = shell(p, rect_loop(SHR[0], SHR[1], SHR[2], SHR[3], 1.25, extra=(('f', -HW), ('f', HW), ('r', SIDE - HW), ('r', SIDE + HW))), 0., SHH, 4, 'bone', True, .22, .14, 1.75, ys=(4.2, 5.),
              holes=(door_x(0., SHR[2], 0., 5., 1.6), door_z(SHR[1], SIDE, HW, 0., 4.2, 1.6)), seed=75, flute=.2)
    sheet(p, grid(SHR[0] - .3, SHR[1] + .3, 2.6), grid(SHR[2] - .3, SHR[3] + .3, 2.8), lambda X, Z: SHH, 'bone', False); p.cube(SHR[0] - .2, SHR[1] + .2, -.03, -.015, SHR[2] - .2, SHR[3] + .2, 'dark', faces='Z')
    slabs(p, SHR[0], SHR[1], SHR[2], SHR[3], .06, lambda x, z: math.hypot(x, z - SIDE) > 1.6, 'bone', depth=1.6)
    annulus(p, (0., SIDE), 0., 1.75, .05, 'bone', n=20); annulus(p, (0., SIDE), 1.15, 1.45, .07, 'glow', n=24); annulus(p, (0., SIDE), 0., 1.15, .06, 'dark', n=20)
    p.lathe(0., SIDE, [(.78, 0.), (.78, .16), (.56, .26), (.5, .92), (.68, 1.02), (.68, 1.12), (.02, 1.12)], 6, 'bone', amt=.01, smooth=False, rot=.52)
    tunnel(p, SIDE - HW, SIDE + HW, 0., 4.2, SHR[1] - .25, 6.3, 'bone', along='x'); p.cube(SHR[1] - .3, 6.4, .04, .05, SIDE - HW, SIDE + HW, 'bone', faces='Z')
    for (x, z) in ((-4.3, 110.9), (4.3, 110.9), (-4.3, 117.1), (4.3, 117.1)): megalith(p, (x, 0., z), 0., 6.4, wide=.9, deep=.9, lean=0., taper=.15, courses=1, cell=9., core=False)
    for (a, b) in (((-4.9, .17, 111.4), (-4.9, .17, 117.9)), ((-4.9, .17, 117.9), (4.9, .17, 117.9)), ((4.9, .17, 117.9), (4.9, .17, 116.2))): p.tube([a, b], .06, 5, 'glow', smooth=False)


def door_part(p):
    """a door stone of two leaves, 3.4 wide, 5 high and 0.9 thick, standing on its own middle bottom; one material, the seam between the leaves is a deep cut"""
    for s in (-1, 1):
        p.block(min(s * .07, s * HW), max(s * .07, s * HW), 0., 5., -.4, .4, 'bone', cell=1.7, r=.09, faces='xXyYzZ', chip=.9, amt=.03)
        for y in (1.1, 3.9): p.block(min(s * .3, s * (HW - .25)), max(s * .3, s * (HW - .25)), y, y + .3, -.47, .47, 'bone', cell=3., r=.04, faces='xXyYzZ', chip=.2, amt=.01)
def far_part(p):
    """what one sees from far: plinth, twelve stones with their lintels, the disc with its ring of light, the halls as two lower rings"""
    p.cube(-25., 25., -10., 0., -12., 121., 'bone', faces='xXyYZ')
    for k, h in enumerate(STONE_H):
        a = 15. + 30. * k; t = math.radians(a); rad = np.array((math.cos(t), 0., math.sin(t))); tan = np.array((-math.sin(t), 0., math.cos(t))); c = np.array(pol(a, RR)); V = []
        for (y, s) in ((0., 1.), (h, .78)): V += [c + rad * (sx * .9 * s + LEAN * y) + tan * sy * 1.6 * s + (0, y, 0) for (sx, sy) in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
        p.add(V, [(j, (j + 1) % 4, 4 + (j + 1) % 4, 4 + j) for j in range(4)] + [(4, 5, 6, 7)], 'bone', False, out=c + (0, h / 2, 0))
        for sg in (-1, 1): q = c + rad * sg * 1.02 + rad * LEAN * h * .7; p.add([q + tan * .3 + (0, h * .4, 0), q - tan * .3 + (0, h * .4, 0), q - tan * .3 + (0, h * .95, 0), q + tan * .3 + (0, h * .95, 0)], [(0, 1, 2, 3)], 'glow', False, out=c + (0, h * .6, 0))
    for sg in (-1, 1): zc = RC[1] + sg * (RR * math.sin(math.radians(75.)) + LEAN * 12.); p.cube(-7.3, 7.3, 12., 13.6, zc - 1.15, zc + 1.15, 'bone')
    rev(p, [(SHAFT, 24.6), (7.6, 25.7), (TO, 26.55), (TO, 27.5)], 14, 'bone', smooth=False); annulus(p, RC, 0., TO, 27.5, 'bone', n=14); annulus(p, RC, 0., SHAFT, 24.6, 'dark', up=False, n=14); rev(p, [(3.6, 24.5), (5.9, 24.72)], 14, 'glow', smooth=False)
    annulus(p, RC, 1.5, 2.9, .2, 'glow', n=12)
    for (c, r, y0, y1) in ((BC, 15.3, 7.6, 12.), (GC, 17.3, 9.6, 14.5)):
        rev(p, [(r, 0.), (r - .5, y0), (r - 3., y0), (r - 3.3, y1)], 14, 'bone', c=c, smooth=False); annulus(p, c, 0., r - 3.3, y1, 'bone', n=14)
        for k in range(10): a = k * 36. + 18.; q = pol(a, r + .9, 0., c); p.cube(q[0] - .9, q[0] + .9, 0., y0 - 1.6 + (k % 3) * .8, q[2] - .9, q[2] + .9, 'bone', faces='xXyYZ')
    p.cube(-6.2, 6.2, 0., 8., 109.3, 119.2, 'bone', faces='xXYZ')
    p.add([(-7., -9.5, -34.), (7., -9.5, -34.), (7., 0., -12.), (-7., 0., -12.)], [(0, 1, 2, 3)], 'bone', False, up=True)


def pool_field(P):
    L = np.full(len(P), .55)
    for (x, y, z, r, s) in POOLS: L += s / (1 + (((P - (x, y, z)) ** 2).sum(1)) / (r * r))
    return np.clip(L, 0, 1)


def shadow_quads():
    """the shadow of the tower on the ground: columns from the round foot of the tower to where its wall and its crown end; the door stays light"""
    Q = []; xs = np.linspace(-TO, TO, 33)
    def far(x):
        ax = abs(x)
        if ax > TO - .9: return (TO - ax) / .9 * 55.
        a = math.degrees(math.atan2(-math.sqrt(max(0., (TO - .9) ** 2 - x * x)), x)) % 360.; return 55. + CROWN[int(a / 22.5) % 16]
    for a, b in zip(xs[:-1], xs[1:]):
        m = (a + b) / 2; za, zb = RC[1] - math.sqrt(max(0., TO * TO - a * a)), RC[1] - math.sqrt(max(0., TO * TO - b * b)); h = far(m); cut = SHADE * 5. if abs(m) < HW else 0.
        Q.append((a, za - cut, b, zb - cut, b, zb - SHADE * h, a, za - SHADE * h))
    return Q


# ---------------------------------------------------------------- the table the game reads
def emit(path, tris):
    o = ['// Made by tools/look/blender/place_well.py. Do not change it by hand: change the script and run it again.', 'using UnityEngine;', '', 'namespace NeonSyndicate', '{',
         '    /// <summary>The numbers of the Veilwell in its own frame: origin at the sill of the gate stones on the plinth, x across, y up, z goes in, metres.</summary>', '    public static partial class PlaceWellPlan', '    {',
         '        /// <summary>Numbers kept for each solid box: middle (3), size (3), turn about the upright axis, tilt about its own x axis, world (0 always, 1 only in the Veil, 2 only outside, 11 to 13 a grown mirror stair).</summary>', '        public const int SolidStride = 9;',
         '        public const float DoorHalf = %s, RingRadius = %s, TowerInner = %s, TowerOuter = %s, TowerHeight = %s, ShaftRadius = %s, WheelFloor = %s;' % tuple(f(v) for v in (HW, RR, TI, TO, TH, SHAFT, FLOORS[2])),
         '        public const float StairDegrees = %s, StairRise = %s, StairInner = %s, StairOuter = %s, SocketRadius = %s, BreachRadius = %s, GuardianRadius = %s, ShadowLength = %s;' % tuple(f(v) for v in (SDEG, RISE, SR0, SR1, SOCK_R, BR, GR, SHADE * 62.)),
         '        public const int StairSteps = %d, Stairs = %d;' % (SN, len(STAIRS)),
         '        /// <summary>Triangles of the most that is ever drawn near (the Veil with the tower and all three stairs; outside the disc stands for them and it is less), and of the far shape.</summary>', '        public const int NearTriangles = %d, OutsideTriangles = %d, FarTriangles = %d;' % tris]
    for q in POINTS: o.append('        public static readonly Vector3 %s = new Vector3(%s, %s, %s);' % (q[0], f(q[1]), f(q[2]), f(q[3])))
    def arr(doc, name, rows, note=None):
        o.extend(['        /// <summary>%s</summary>' % doc, '        public static readonly float[] %s =' % name, '        {'])
        for i, r in enumerate(rows): o.append('            ' + ', '.join(f(v) for v in r) + ',' + ('   // ' + note[i] if note else ''))
        o.append('        };')
    head = len(o); rows = [', '.join(f(v) for v in s[1:] + (w,)) + ',' for s, w in zip(SOL, WORLD)]
    so = o[:7] + ['    public static partial class PlaceWellPlan', '    {', '        /// <summary>Every solid box that never moves (%d), two in a row.</summary>' % len(SOL), '        public static readonly float[] SolidData =', '        {']
    so += ['            ' + '   '.join(rows[i:i + 2]) for i in range(0, len(rows), 2)] + ['        };', '    }', '}', '']
    so = [l for l in so if 'The numbers of the Veilwell' not in l and 'public static partial class PlaceWellPlan' not in l or l is so[7]]
    with open(path.replace('Data.cs', 'Solids.cs'), 'w', encoding='ascii', newline='\n') as fh: fh.write('\n'.join(o[:5] + ['    /// <summary>The solid boxes of the Veilwell (see PlaceWell.Data.cs for what the numbers mean).</summary>'] + so[6:]))
    arr('The five doors (the gate, which is the shadow and has no stone; hall door, breach exit, shrine door, side door): middle (3) and size (3) when shut.', 'DoorData', DOORS)
    arr('Lights: place (3), range, strength, 1 when it throws shadows.', 'LightData', LIGHTS)
    arr('Light laid over the picture: middle (3), half size to the right (3), half size up (3), strength, colour (0 the own light of the well, 1 daylight), zone (0 outside, 1 breach hall, 2 guardian and shrine).', 'GlowData', [tuple(c) + tuple(r) + tuple(u) + (s, col, zone) for c, r, u, s, col, zone in CARDS])
    arr('The three mirror stairs: where each begins (degrees round the middle of the tower) and the height of its foot.', 'StairData', STAIRS)
    arr('The mirror at the foot of each stair: one strikes it with Glass and the stair grows.', 'MirrorData', [pol(a0 - 5., TI - .4, y0 + 1.6) for (a0, y0) in STAIRS])
    arr('The four sockets of the wheel: place of the foot (3), degrees round the hub.', 'SocketData', [pol(a, SOCK_R, 27.) + (a,) for a in SOCK_A])
    arr('The shadow of the tower: four corners (x, z) for each strip.', 'ShadowData', shadow_quads())
    arr('The standing stones: foot (3), height, degrees.', 'StoneData', [pol(15. + 30. * k, RR) + (h, 15. + 30. * k) for k, h in enumerate(STONE_H)])
    o += ['        /// <summary>Where he wakes: before the gate, at the hall door, inside the guardian door.</summary>', '        public static readonly float[] LampData = { %s };' % ', '.join(f(v) for l in LAMPS for v in l)]
    arr('The way of the plan: place (3) and how he gets there (0 walk, 4 through a door, 6 the hub as a lift, 7 a shift into the Veil, 8 a shift back, 9 to 11 he walks there and Glass grows stair 1 to 3).', 'RouteData', ROUTE)
    o += ['        /// <summary>The objects of the place the object system keeps, in the frame of the place; the ids never change.</summary>', '        public static ObjSpot[] Objects()', '        {', '            return new[]', '            {']
    for k, fam, x, y, z, yaw, i, link in OBJ: o.append('                new ObjSpot { Kind = ObjKind.%s, Family = WarFamily.%s, At = new Vector3(%s, %s, %s), Yaw = %s, Id = %d, Link = %d },' % (k, fam, f(x), f(y), f(z), f(yaw), i, link))
    o += ['            };', '        }', '    }', '}', '']
    with open(path, 'w', encoding='ascii', newline='\n') as fh: fh.write('\n'.join(o))
    print('DATA', path, 'solids', len(SOL), flush=True)


# ---------------------------------------------------------------- the pictures (a stand-in for the game's light, to judge shape and reading)
VEIL = (1., .18, .85)
COL = {'chalk': (.47, .44, .39), 'bone': (.66, .64, .58), 'dark': (.03, .028, .035), 'glow': (.3, .05, .25), 'glass': (.55, .8, 1.), 'ember': (.4, .05, .02), 'storm': (.05, .42, .4), 'void': (.16, .05, .38)}
GLOW = {'ember': (1., .27, .05), 'storm': (.2, .93, .86), 'void': (.56, .22, 1.), 'glass': (.68, .9, 1.)}
def _w(a, r, y): return pol(a, r, y)
VIEWS = {  # camera, target, field of view, time (day, night, in), Veil, the man, stairs grown, sockets lit (bits), top of the hub
    'far_day': ((-130, -3., -360), (0, 24, 30), 60, 'day', 0, None, 0, 0, 27.), 'far_night': ((-130, -3., -360), (0, 24, 30), 60, 'night', 0, None, 0, 0, 27.),
    'far_side': ((390, -3., 60), (0, 24, 40), 60, 'day', 0, None, 0, 0, 27.), 'far_veil': ((-130, -3., -360), (0, 28, 30), 60, 'night', 1, None, 0, 0, 27.),
    'mid_day': ((-34, -2.5, -78), (0, 17, 24), 62, 'day', 0, (2., 0, -10.), 0, 0, 27.), 'mid_night': ((-34, -2.5, -78), (0, 17, 24), 62, 'night', 0, (2., 0, -10.), 0, 0, 27.),
    'mid_veil': ((-34, -2.5, -78), (0, 26, 24), 70, 'day', 1, (2., 0, -10.), 0, 0, 27.),
    'way_in': ((2.6, 1.7, -11.5), (-.5, 5.5, 22.), 78, 'day', 0, (-1.2, 0, -4.), 0, 0, 27.), 'way_night': ((2.6, 1.7, -11.5), (-.5, 5.5, 22.), 78, 'night', 0, (-1.2, 0, -4.), 0, 0, 27.),
    'way_veil': ((2.6, 1.7, -3.5), (-.5, 9., 22.), 84, 'day', 1, (-1.2, 0, 6.), 0, 0, 27.),
    'stair': (_w(232., 5.6, 1.7), _w(40., 6.2, 5.), 88, 'in', 1, _w(338., 6.3, 0.), 1, 0, 27.), 'floor2': (_w(60., 6.3, 10.7), _w(215., 6.5, 12.5), 88, 'in', 1, _w(165., 6.5, 9.), 2, 0, 27.),
    'wheel_dark': (_w(292.5, 8.4, 31.2), _w(112.5, 1., 27.), 80, 'day', 0, _w(200., 4.8, 27.), 3, 0, 27.), 'wheel_half': (_w(292.5, 8.4, 31.2), _w(112.5, 1., 27.), 80, 'day', 0, _w(200., 4.8, 27.), 3, 5, 27.),
    'wheel_veil': (_w(292.5, 6.8, 30.6), _w(112.5, 1., 27.), 86, 'in', 1, _w(200., 4.8, 27.), 3, 5, 27.), 'wheel_solved': (_w(292.5, 8.4, 31.2), _w(112.5, 1., 27.), 80, 'day', 0, _w(200., 4.8, 27.), 3, 15, 27.),
    'wheel_night': (_w(292.5, 8.4, 31.2), _w(112.5, 1., 27.), 80, 'night', 0, _w(200., 4.8, 27.), 3, 5, 27.),
    'breach': ((-2.6, 1.7, 49.2), (1., 3.2, 62.), 84, 'in', 0, (3.6, 0, 58.), 3, 15, .3), 'guardian': ((-2.4, 1.7, 79.6), (0., 4., 96.), 84, 'in', 0, (3.6, 0, 90.), 3, 15, .3),
    'pedestal': ((-3.6, 1.7, 111.), (1.2, 1.6, 114.6), 80, 'in', 0, (-2.4, 0, 115.6), 3, 15, .3), 'out': ((17., 1.7, 108.5), (5., 2.5, 114.6), 66, 'day', 0, (9.5, 0, 115.2), 3, 15, .3),
    'plan': ((0, 400, 43.5), (0, 0, 43.5), 0, 'day', 0, None, 3, 0, 27.), 'plan_veil': ((0, 400, 22.), (0, 0, 22.), 0, 'day', 1, None, 3, 0, 27.), 'solids': ((-95, 75, -80), (0, 8, 50), 55, 'day', 0, None, 0, 0, 27.),
    'solids_veil': ((-60, 60, -50), (0, 24, 24), 55, 'day', 1, None, 3, 0, 27.)}


def pictures(parts, folder, tag, want):
    sc = bpy.context.scene; from mathutils import Vector; simple = K.simple
    try: sc.render.engine = 'BLENDER_EEVEE'
    except Exception: sc.render.engine = 'BLENDER_EEVEE_NEXT'
    sc.eevee.taa_render_samples = 20; sc.view_settings.view_transform = 'AgX'; sc.view_settings.look = 'AgX - Medium High Contrast'
    try: sc.eevee.use_raytracing = True
    except Exception: pass
    sc.render.resolution_x = 1440; sc.render.resolution_y = 810
    for v in want:
        cam_at, target, fov, when, veil, man, grown, lit, lift = VIEWS[v]
        for o in list(sc.objects): bpy.data.objects.remove(o)
        night = when == 'night'; inside = when == 'in'; far = v.startswith('far'); flat = v.startswith('plan') or v.startswith('solids'); k = 1.7 if night else 1.
        mo = {'chalk': material('chalk', COL['chalk'], rough=.95, bump=.3, cull=True), 'bone': material('bone', COL['bone'], rough=.8, bump=.35, cull=True), 'dark': material('dark', COL['dark'], rough=.6, cull=True),
              'glow': material('glow', COL['glow'], VEIL, 2.4 * k, rough=.2, shade=False, cull=True), 'glass': material('glass', COL['glass'], GLOW['glass'], .3 * k, rough=.08, shade=False, alpha=.8, cull=True)}
        for n in SOCK_F: mo[n] = material(n, COL[n], GLOW[n], .45 * k, rough=.15, shade=False, cull=True)
        mi = dict(mo); mi['bone'] = material('bone inside', tuple(c * .8 for c in COL['bone']), rough=.8, bump=.35, cull=True); mi['glow'] = material('glow inside', COL['glow'], VEIL, 3.2, rough=.2, shade=False, cull=True)
        if flat: mo = mi = {n: material(n, COL[n], rough=.9, shade=True, cull=False) for n in mo}
        P = lambda n: parts['place_well_' + n]
        if far and not veil: put('far', P('far'), mo)
        else:
            put('ground', P('ground'), mo); put('stones', P('stones'), mo); put('hall', P('hall'), mo); put('sockets', P('sockets'), mo); put('breach', P('breach'), mi); put('guard', P('guard'), mi); put('shrine', P('shrine'), mi)
            if veil:
                put('tower', P('tower'), mo); put('tower in', P('tower_in'), mi if not flat else mo)
                for i in range(grown): put('stair', P('stair'), mo, (RC[0], STAIRS[i][1], RC[1])).rotation_euler = (0, 0, math.radians(STAIRS[i][0]))
            else: put('disc', P('disc'), mo); put('hub', P('hub'), mo, (RC[0], lift, RC[1]))
            # the sockets: a crystal that is asked for is dim, a solved one burns and its spoke is lit; the crystals of the other world are not there
            for i, (a, fam, w) in enumerate(zip(SOCK_A, SOCK_F, SOCK_W)):
                on = bool(lit & (1 << i)); c = np.array(pol(a, SOCK_R, 27.)); t = math.radians(a); rd = np.array((math.cos(t), 0., math.sin(t))); tn = np.array((-math.sin(t), 0., math.cos(t)))
                if w == veil:
                    km = {n: material(n, COL[n] if on else tuple(x * .3 for x in COL[n]), GLOW[n], 1.6 * k if (on and n == fam) else .05, rough=.15, shade=False, cull=True) for n in SOCK_F}
                    put('keys', P('keys_veil' if w else 'keys_out'), km) if i < 2 else None
                if on:
                    sp = material('spoke', (0, 0, 0), GLOW[fam], 4. * k, shade=False); a0, a1 = c - rd * (SOCK_R - 3.4) + (0, .06, 0), c - rd * .95 + (0, .06, 0); simple('spoke', [a0 - tn * .3, a1 - tn * .3, a1 + tn * .3, a0 + tn * .3], [(0, 3, 2, 1)], sp); A = [a + d for d in np.linspace(-22., 22., 7)]; simple('rim', [pol(x, rr, 27.07) for rr in (TO - 1.15, TO - .7) for x in A], [(j, 7 + j, 8 + j, j + 1) for j in range(6)], sp)
            for i, d in enumerate(DOORS):
                op = i == 0 or (i == 1 and lit == 15) or (inside and i in (2, 3) and v in ('guardian', 'pedestal')) or v == 'out'
                if i == 4 and not op: put('door', P('door'), mi, (d[0], d[1] - d[4] / 2, d[2]), (1, d[4] / 5., 1)).rotation_euler = (0, 0, math.radians(90))
                elif not op: put('door', P('door'), mi, (d[0], d[1] - d[4] / 2, d[2]))
        if not veil and not flat:
            # the shadow of the tower that is not there, the motes that rain upward
            sh = material('shadow', (.01, .005, .02), rough=1., shade=False, alpha=.62); Q = shadow_quads()
            simple('shadow', [q for s in Q for q in ((s[0], .1, s[1]), (s[2], .1, s[3]), (s[4], .1, s[5]), (s[6], .1, s[7]))], [(4 * i, 4 * i + 3, 4 * i + 2, 4 * i + 1) for i in range(len(Q))], sh)
        if not flat:
            g = np.random.default_rng(5); mm = material('mote', (0, 0, 0), VEIL, 9. * k, shade=False); V = []; F = []
            for i in range(260):
                h = 1. + 74. * g.random() ** 1.3; r = 2.2 * math.sqrt(g.random()) + h * .012; a = g.uniform(0, 6.28); c = np.array((RC[0] + r * math.cos(a), h, RC[1] + r * math.sin(a))); s = (.3 + .45 * g.random()) * (1.6 if far else 1.); n = len(V)
                V += [c + (0, s, 0), c + (s * .16, 0, 0), c + (0, -s * .5, 0), c + (-s * .16, 0, 0), c + (0, 0, s * .16), c + (0, 0, -s * .16)]; F += [(n, n + 1, n + 2, n + 3), (n, n + 4, n + 2, n + 5)]
            simple('motes', V, F, mm)
        if flat:
            sm_ = material('solid', (.2, .5, .9), rough=.6, shade=False, alpha=.42 if v.startswith('solids') else .5)
            for s in live(bool(veil), 7 if grown >= 3 else 0, lift):
                if v.startswith('plan') and (s[0] in ('breach roof', 'guardian roof', 'shrine roof', 'plinth', 'lintel', 'disc', 'kerb', 'hub') or (s[0] in ('floor', 'rail', 'stair') and s[2] > 9.)): continue
                o = cuboid('s', (-s[4] / 2, -s[5] / 2, -s[6] / 2), (s[4] / 2, s[5] / 2, s[6] / 2), sm_); o.rotation_mode = 'ZXY'; o.location = B(s[1:4]); o.rotation_euler = (math.radians(-s[8]), 0, math.radians(-s[7]))
        # the land, the sky, the sun
        if not v.startswith('plan'): simple('land', [(-1500, -5., -1500), (1500, -5., -1500), (1500, -5., 1500), (-1500, -5., 1500)], [(0, 1, 2, 3)], material('land', (.40, .36, .26) if not veil else (.16, .09, .2), rough=.95, shade=False))
        w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; bg = w.node_tree.nodes['Background']
        bg.inputs['Color'].default_value = (.012, .016, .04, 1) if night else (.16, .07, .26, 1) if veil else (.30, .46, .80, 1); bg.inputs['Strength'].default_value = .5 if night else .12 if inside else .9
        if not inside or veil:
            sun = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN')); sc.collection.objects.link(sun); sun.data.energy = .10 if night else 2.2 if inside else 3.6 if veil else 5.5; sun.data.color = (.6, .7, 1.) if night else (1., .8, .95) if veil else (1., .93, .82)
            sun.rotation_euler = (math.radians(55), 0, math.radians(-150 if not night else 40)); sun.data.angle = .03
        for i, (x, y, z, rng, st, sh) in enumerate(LIGHTS):
            if far or (i == 2 and veil): continue
            l = bpy.data.objects.new('l', bpy.data.lights.new('l', 'POINT')); sc.collection.objects.link(l); l.location = B((x, y, z)); l.data.color = VEIL if i < 3 or i == 5 else (1., .86, .9); l.data.energy = st * 124. * (1.6 if z > 40 else k); l.data.shadow_soft_size = .25; l.data.use_shadow = bool(sh)
        if not flat:
            for (c, r, u, s, col, zone) in CARDS:
                if (far and zone) or (veil and c[1] > 20. and zone == 0): continue
                c, r, u = np.array(c), np.array(r), np.array(u); blade = abs(u[1]) > 0.; gm = material('card', (0, 0, 0), VEIL if col == 0 else (1., .9, .8), (2.2 if blade else 3.) * s * k, shade=False, alpha=.3 * s if blade else .55 * s)
                if blade: simple('card', [c - r - u, c + r - u, c + r * .25 + u, c - r * .25 + u], [(0, 1, 2, 3)], gm)
                else:
                    n = 24; A = np.arange(n + 1) * 2 * math.pi / n; rr = np.linalg.norm(r); V = [c + np.array((math.cos(a), 0, math.sin(a))) * rr * q for q in (.55, 1.) for a in A]; simple('card', V, [(j, j + 1, n + 2 + j, n + 1 + j) for j in range(n)], gm); simple('card', V, [(j, n + 1 + j, n + 2 + j, j + 1) for j in range(n)], gm)
        if man is not None: person(man)
        cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.clip_start = .15; cam.data.clip_end = 2500
        if v.startswith('plan'): cam.data.type = 'ORTHO'; cam.data.ortho_scale = 165. if v == 'plan' else 46.; cam.location = B(cam_at); cam.rotation_euler = (0, 0, math.radians(-90)) if v == 'plan' else (0, 0, 0)
        else: cam.data.sensor_fit = 'VERTICAL'; cam.data.angle_y = math.radians(fov); cam.location = B(cam_at); cam.rotation_euler = (Vector(B(target)) - Vector(B(cam_at))).to_track_quat('-Z', 'Y').to_euler()
        sc.render.filepath = os.path.join(folder, 'well_%s_%s.png' % (tag, v)); bpy.ops.render.render(write_still=True); print('PICTURE', sc.render.filepath, flush=True)


if __name__ == '__main__':
    a = sys.argv[sys.argv.index('--') + 1:]; out, pv, data = a[0], a[1], a[2]; FAST = '+fast' in a; K.FAST = FAST
    del SOL[:]; solids(); assert len(SOL) == len(WORLD)
    if check_route(): raise SystemExit('the way of the plan cannot be gone')
    parts = {}
    def mk(name, fn, seed, ao=2.4, light=None, bake=True): parts[name] = K.make(name, fn, out, seed, ao=ao, samples=8, light=light, bake=bake)
    if '+nomesh' not in a:
        mk('place_well_ground', ground_part, 81, 3.); mk('place_well_stones', stones_part, 82, 3.); mk('place_well_disc', disc_part, 83, 2.); mk('place_well_hub', hub_part, 84, 1.); mk('place_well_sockets', sockets_part, 85, 1.)
        mk('place_well_keys_out', lambda p: keys_part(p, 0), 86, 1.); mk('place_well_keys_veil', lambda p: keys_part(p, 1), 87, 1.)
        mk('place_well_tower', tower_part, 88, 3.); mk('place_well_tower_in', tower_in_part, 95, 2.4, light=pool_field); mk('place_well_stair', stair_part, 89, 1.); mk('place_well_hall', hall_part, 90, 3.)
        mk('place_well_breach', breach_part, 91, light=pool_field); mk('place_well_guard', guard_part, 92, light=pool_field); mk('place_well_shrine', shrine_part, 96, light=pool_field); mk('place_well_door', door_part, 93, 1.)
        K.FARMODE = True; mk('place_well_far', far_part, 94, bake=False); K.FARMODE = False
        n = {k: len(v[0][1]) for k, v in parts.items()}; g = lambda *names: sum(n['place_well_' + x] for x in names)
        always = g('ground', 'stones', 'sockets', 'hall', 'breach', 'guard', 'shrine') + 4 * n['place_well_door']
        veil = always + g('tower', 'tower_in', 'keys_veil') + 3 * n['place_well_stair']; outside = always + g('disc', 'hub', 'keys_out'); far = n['place_well_far']
        for k, res in parts.items():      # every crystal corner keeps the fourth colour value the crystal shader asks for
            V, Tt, N, C, sl, names, uv = res[0]
            for i, nm in enumerate(names):
                if nm in SOCK_F: lo = C[sl == i][..., 3].min(); assert lo >= .745, (k, nm, lo)
        print('TOTAL veil', veil, 'outside', outside, 'far', far, 'solids', len(SOL), flush=True)
        if data != '-': emit(data, (veil, outside, far))
    if pv != '-' and '+nomesh' not in a:
        os.makedirs(pv, exist_ok=True); tag = next((x[5:] for x in a if x.startswith('+tag=')), 'r1'); want = next((x[6:].split(',') for x in a if x.startswith('+view=')), list(VIEWS))
        pictures(parts, pv, tag, want)
    print('DONE', flush=True)
