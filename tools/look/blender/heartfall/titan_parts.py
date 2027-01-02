"""Heartfall, job A: the rigid pieces of Ombral the Heartbound, the Titan of dark heart crystal (18 m).

blender -b --factory-startup -t 4 -P titan_parts.py -- <out folder for the .bytes>

One file per bone (titan_<bone>.bytes), written around the place of that bone in the hunched stand, one file per armour part
(titan_plate_<part>.bytes, written around the bone that carries it) and four loose slabs (titan_slab_1..4.bytes).
Slots (TitanBody.cs gives each its material): crystal (dark heart crystal), rock (obsidian in the joints), raw (the bright
fresh crystal under an armour part), stone (bone stone), gild (old bronze), lamp (the heart).
Numbers are in the game's space (x right, y up, z forward, metres, feet at 0, the Titan looks along +z, its left is -x).
Every piece is a closed solid whose faces look outwards (the game draws one side of a face only).
"""
import sys, os, math
import numpy as np
sys.dont_write_bytecode = True
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE); sys.path.insert(0, os.path.dirname(HERE))
import kitlib
import horde_boss_parts as hb
import titan_pose as tp

PI = math.pi
A, U, Grow = hb.A, hb.U, hb.Grow
REST = tp.REST


def V3(p): return np.array(p, float)


class Body:
    """Pieces of one file. sx mirrors the right side (+1) to the left (-1); points are given for the right side."""

    def __init__(s, k, bone, sx=1):
        s.g = Grow(k, REST[bone]); s.sx = sx; s.rng = np.random.default_rng(k.rng.integers(1 << 30))

    def P(s, p): return A(s.sx * p[0], p[1], p[2])

    def shard(s, slot, p, q, r, n=6, tip=.3, foot=.75, flat=1., roll=0.):
        p, q = s.P(p), s.P(q); d = q - p; s.g.shard(slot, p, d, np.linalg.norm(d), r, n, tip, foot, flat, roll)

    def blob(s, slot, c, rad, sub=1, rough=.16, freq=1.3, smooth=False):
        s.g.blob(slot, s.P(c), rad, sub, rough, freq, smooth)

    def gem(s, slot, c, rad, n=8): s.g.gem(slot, s.P(c), rad, n)

    def slab(s, slot, pts, thick): s.g.slab(slot, [s.P(p) for p in pts], thick)

    def limb(s, slot, path, rad, seg=6): s.g.limb(slot, [s.P(p) for p in path], rad, seg)

    def around(s, slot, p0, p1, off0, off1, r, count, n=5, tip=.3, foot=.75, turn=0., flat=1., swell=0., shift=0.):
        """long crystals laid round the line p0 to p1, like the staves of a barrel; every second one is shorter"""
        p0, p1 = V3(p0), V3(p1); ax = p1 - p0; L = np.linalg.norm(ax); ax /= L
        ref = np.array([0, 0, 1.]) if abs(ax[2]) < .8 else np.array([1., 0, 0]); u = np.cross(ax, ref); u /= np.linalg.norm(u); w = np.cross(ax, u)
        for i in range(count):
            a = turn + i * 2 * PI / count; o = math.cos(a) * u + math.sin(a) * w; cut = (.12 if i % 2 else 0.) + shift * s.rng.random()
            a0 = p0 + ax * L * cut * .6 + o * off0; a1 = p1 - ax * L * cut + o * off1
            s.shard(slot, a0, a1, r * (1 + swell * s.rng.random()), n, tip, foot, flat, a)

    def wrap(s, slot, p0, p1, r0, r1, a0, a1, count, thick, t0=0., t1=1., ref=(0, 0, 1.)):
        """plates bent round the line p0 to p1 between two angles (degrees, measured from ref round the line)"""
        p0, p1 = V3(p0), V3(p1); ax = p1 - p0; L = np.linalg.norm(ax); ax /= L
        u = V3(ref) - ax * np.dot(V3(ref), ax); u /= np.linalg.norm(u); w = np.cross(ax, u)
        for i in range(count):
            b0 = math.radians(a0 + (a1 - a0) * i / count) + .015; b1 = math.radians(a0 + (a1 - a0) * (i + 1) / count) - .015
            d0 = math.cos(b0) * u + math.sin(b0) * w; d1 = math.cos(b1) * u + math.sin(b1) * w
            q0 = p0 + ax * L * t0; q1 = p0 + ax * L * t1; ra = r0 + (r1 - r0) * t0; rb = r0 + (r1 - r0) * t1
            s.slab(slot, [q0 + d0 * ra, q0 + d1 * ra, q1 + d1 * rb, q1 + d0 * rb], thick)

    def tuft(s, slot, c, out, spread, count, l, r):
        """a cluster of grown crystals at c, pointing along out and fanning by spread"""
        c, out = V3(c), U(V3(out))
        for i in range(count):
            d = U(out + s.rng.normal(0, spread, 3)); p = c + s.rng.normal(0, r * 1.2, 3)
            s.shard(slot, p - d * r, p + d * l * s.rng.uniform(.55, 1.15), r * s.rng.uniform(.7, 1.1), 5, .5, .85, 1., i)

    def rivets(s, slot, pts, r=.17):
        for p in pts: s.gem(slot, p, (r, r, r), 6)


# ====================================================================== the trunk

def pelvis(k):
    b = Body(k, 'pelvis')
    b.gem('crystal', (0, 6.45, 0), (2.5, 1.25, 1.55), 8)
    for x, l, z in ((-1.35, 1.9, 1.25), (0, 2.3, 1.45), (1.35, 1.9, 1.25)):          # the apron of long points in front
        b.shard('crystal', (x, 6.5, z - .3), (x * 1.1, 6.5 - l, z + .35), .62, 5, .5, .8, .55)
    for sx in (-1, 1):
        b.shard('crystal', (sx * 1.9, 7.3, -.2), (sx * 3.25, 5.2, .2), .8, 5, .4, .8, .6)
        b.shard('crystal', (sx * 1.2, 7.1, -1.0), (sx * 1.7, 4.6, -1.5), .7, 5, .45, .8, .6)
        b.shard('crystal', (sx * 2.1, 6.9, .9), (sx * 2.9, 7.9, 1.5), .45, 5, .5)
    b.shard('crystal', (0, 7.0, -1.1), (0, 4.9, -1.9), .75, 5, .45, .8, .6)
    b.blob('rock', (0, 7.45, 0), (1.75, 1.0, 1.35), 2, .14)


def spine(k):
    b = Body(k, 'spine')
    b.limb('rock', [(0, 7.2, -.2), (0, 8.5, 0), (0, 9.7, .4), (0, 10.8, .8)], (1.35, 1.05, 1.1, 1.3), 7)
    for i, (y, z) in enumerate(((7.9, -.9), (8.8, -.8), (9.7, -.5))):                # knuckles of the backbone
        b.shard('rock', (0, y, z), (0, y + .5, z - 1.5), .5, 5, .5, .8, .6, i)
    for sx in (-1, 1):
        for i, y in enumerate((8.1, 9.0)):
            b.shard('rock', (sx * .8, y, .2), (sx * 2.3, y - .5, .7), .42, 5, .5, .8, .7, i)


def chest(k):
    b = Body(k, 'chest')
    b.gem('crystal', (0, 11.9, -.55), (3.1, 2.5, 1.55), 8)                            # the wall behind the hollow
    for i, x in enumerate((-2.5, -1.25, 0, 1.25, 2.5)):                               # the hump: long crystals up and back
        b.shard('crystal', (x, 13.0, -.7), (x * 1.25, 16.5 - abs(x) * .55, -2.7 - .2 * (i % 2)), 1.0 - abs(x) * .08, 6, .45, .85, .75, i)
    for i, x in enumerate((-1.9, -.65, .65, 1.9)):
        b.shard('crystal', (x, 12.2, -1.3), (x * 1.3, 14.6 - abs(x) * .3, -3.3), .75, 5, .5, .85, .7, i)
        b.shard('crystal', (x, 10.6, -1.4), (x * 1.2, 9.0, -2.5), .7, 5, .5, .85, .7, i)
    for sx in (-1, 1):
        b.shard('crystal', (sx * 2.45, 9.6, 1.3), (sx * 2.75, 14.3, 1.5), 1.2, 5, .22, .7, .85, .3)      # the breast beside the hollow
        b.shard('crystal', (sx * 3.0, 9.9, .2), (sx * 3.3, 13.7, .1), 1.05, 5, .25, .7, .8, 1.)
        b.shard('crystal', (sx * 1.2, 13.9, .4), (sx * 3.9, 14.5, .7), 1.05, 6, .3, .8)                   # the yoke to the shoulder
        b.shard('crystal', (sx * 2.3, 10.2, 2.0), (sx * 2.0, 8.6, 2.5), .5, 5, .5)
    for x in (-2.9, -1.0, 1.0, 2.9): b.tuft('crystal', (x, 14.6, -1.2), (x * .25, 1., -.7), .28, 6, 2.3, .34)      # growth on the back
    for x in (-2.2, 0, 2.2): b.tuft('crystal', (x, 11.5, -2.1), (x * .2, .35, -1.), .3, 5, 1.8, .3)
    b.shard('crystal', (-2.6, 13.75, 1.75), (2.6, 13.75, 1.75), .78, 5, .18, 1., .9)                       # lintel and sill of the hollow
    b.shard('crystal', (-2.1, 9.55, 1.75), (2.1, 9.55, 1.75), .72, 5, .18, 1., .9)
    b.shard('crystal', (0, 9.6, 1.9), (0, 8.1, 2.5), .6, 5, .5, .8, .7)
    # Bone stone: three ribs a side that hold the heart, and a keel above and below it.
    for sx in (-1, 1):
        for i, y in enumerate((10.55, 11.5, 12.45)):
            lift = (i - 1) * .18
            b.limb('stone', [(sx * 1.55, y + lift, .5), (sx * 1.95, y + lift * .6, 1.6), (sx * 1.45, y, 2.55), (sx * .55, y - lift * .4, 2.9)], (.26, .24, .2, .11), 6)
    for sx in (-1, 1):
        b.shard('raw', (sx * 3.45, 9.9, 1.1), (sx * 3.75, 13.6, 1.0), .2, 4, .4, .9)
        b.shard('raw', (sx * 1.2, 14.45, 1.55), (sx * 3.7, 14.85, 1.5), .2, 4, .4, .9)
        b.shard('raw', (sx * .7, 13.0, -2.2), (sx * 1.0, 16.0, -3.3), .22, 4, .4, .9)
    b.limb('stone', [(0, 13.2, .7), (0, 13.0, 1.6), (0, 12.75, 2.2)], (.24, .2, .1), 5)
    b.limb('stone', [(0, 10.0, .7), (0, 10.1, 1.6), (0, 10.3, 2.2)], (.24, .2, .1), 5)
    # Raw crystal: the lining of the hollow and the torn rim the plate sat on.
    b.slab('raw', [(-1.75, 10.1, .78), (1.75, 10.1, .78), (2.0, 11.7, .78), (1.6, 13.2, .78), (-1.6, 13.2, .78), (-2.0, 11.7, .78)], .25)
    for i in range(12):
        a = i * 2 * PI / 12 + .2; ca, sa = math.cos(a), math.sin(a)
        b.shard('raw', (ca * 2.05, 11.65 + sa * 1.95, 2.25), (ca * 2.5, 11.65 + sa * 2.4, 2.95 + .12 * (i % 2)), .3, 5, .5, .8, 1, i)


def plate_chest(k):
    b = Body(k, 'chest')
    for sx in (-1, 1):
        # one leaf of the door: a flat face, a wing bent back to the flank, a shoulder piece above
        b.slab('gild', [(sx * .55, 9.75, 3.3), (sx * 1.75, 9.55, 3.25), (sx * 1.85, 13.45, 3.25), (sx * .55, 13.7, 3.3)], .4)
        b.slab('gild', [(sx * 1.8, 9.6, 3.2), (sx * 2.95, 10.2, 2.35), (sx * 3.05, 13.1, 2.35), (sx * 1.9, 13.5, 3.2)], .4)
        b.slab('gild', [(sx * 1.0, 13.8, 3.2), (sx * 1.9, 13.5, 3.15), (sx * 2.7, 14.3, 2.5), (sx * 1.7, 14.45, 2.7)], .36)
        b.slab('gild', [(sx * .55, 9.8, 3.2), (sx * 1.7, 9.6, 3.15), (sx * 1.2, 8.7, 3.05), (sx * .55, 8.45, 3.1)], .36)
        b.slab('stone', [(sx * .5, 9.45, 3.58), (sx * .85, 9.45, 3.58), (sx * .85, 13.85, 3.58), (sx * .5, 13.85, 3.58)], .3)       # the jamb of the slit
        b.slab('stone', [(sx * 1.55, 9.45, 3.5), (sx * 2.0, 9.5, 3.42), (sx * 2.1, 13.6, 3.42), (sx * 1.65, 13.7, 3.5)], .26)      # the hinge post
        b.rivets('gild', [(sx * x, y, 3.56) for x, y in ((1.1, 10.1), (1.5, 10.0), (1.1, 11.0), (1.5, 10.95), (1.1, 12.4), (1.55, 12.35), (1.1, 13.3), (1.55, 13.2))], .19)
        b.rivets('gild', [(sx * 2.45, y, 2.95) for y in (10.5, 11.6, 12.7)], .19)


def head(k):
    b = Body(k, 'head'); o = V3(REST['head']) - V3((0, 14.0, 2.5))
    def q(p): return V3(p) + o
    b.gem('crystal', q((0, 14.0, 2.5)), (.82, .86, .92), 6)
    b.shard('crystal', q((0, 14.75, 2.1)), q((0, 13.3, 3.8)), .62, 5, .45, .85, .75)       # the brow: a blade that hangs over the front
    for sx in (-1, 1):
        b.shard('crystal', q((sx * .55, 14.3, 2.4)), q((sx * .9, 12.8, 3.25)), .42, 5, .5, .8, .7)
        b.shard('crystal', q((sx * .5, 14.3, 2.2)), q((sx * 1.0, 13.6, 1.3)), .45, 5, .5)
        b.shard('raw', q((sx * .7, 14.45, 2.3)), q((sx * 1.15, 15.25, 2.15)), .3, 5, .5, .9)                   # the stump a horn leaves
    b.shard('crystal', q((0, 14.5, 2.0)), q((0, 15.3, 1.2)), .5, 5, .5, .8, .7)
    for sx in (-1, 1):
        b.slab('raw', [q((sx * .26, 13.86, 3.50)), q((sx * .80, 14.14, 3.24)), q((sx * .84, 14.36, 3.24)), q((sx * .30, 14.02, 3.50))], .2)
        b.gem('raw', q((sx * .78, 14.6, 2.28)), (.78, .13, .78), 7)
    b.slab('raw', [q((-.17, 13.3, 3.72)), q((.17, 13.3, 3.72)), q((.26, 14.45, 2.98)), q((-.26, 14.45, 2.98))], .24)  # one lit seam, no face


def horn(k, sx):
    b = Body(k, 'head', sx); o = V3(REST['head']) - V3((0, 14.0, 2.5))
    path = [V3(p) + o for p in ((.72, 14.55, 2.3), (1.45, 15.4, 2.05), (1.85, 16.4, 2.0), (1.78, 17.2, 2.28), (1.45, 17.65, 2.62))]
    b.limb('stone', path, (.55, .5, .4, .26, .1), 7)
    for (x, y, z), r in (((1.05, 14.93, 2.19), .64), ((1.66, 15.9, 2.03), .53), ((1.84, 16.82, 2.12), .4)):   # bands
        b.gem('stone', V3((x, y, z)) + o, (r, .2, r), 7)
    b.shard('stone', V3((1.3, 15.2, 1.95)) + o, V3((2.5, 15.9, 1.4)) + o, .26, 5, .5)
    b.shard('stone', V3((1.75, 16.1, 1.9)) + o, V3((2.7, 16.9, 1.45)) + o, .22, 5, .5)


# ====================================================================== arm

def upperarm(k, sx):
    b = Body(k, 'upperarm_r' if sx > 0 else 'upperarm_l', sx); sh, el = V3(tp.SHOULDER_R), V3(tp.ELBOW_R); ax = U(el - sh)
    b.blob('rock', sh, (1.5, 1.45, 1.5), 2, .13)
    b.blob('rock', el, (1.15, 1.15, 1.15), 2, .13)
    b.around('crystal', sh + ax * .7, el - ax * .35, .78, .6, .78, 6, 5, .28, .8, .3, 1., .15)
    b.around('raw', sh + ax * 1.5, el - ax * .7, 1.40, 1.24, .13, 6, 4, .45, .8, .3 + PI / 6)
    for i, (dx, dz) in enumerate(((.3, .0), (.95, .45), (.95, -.5), (.2, -.8), (.25, .8))):               # the raw cap under the shoulder plate
        b.shard('raw', sh + V3((dx * .6, .75, dz * .7)), sh + V3((dx * 1.35, 1.95 - .25 * i % 2, dz * 1.3)), .4, 5, .5, .85, 1, i)
    b.shard('crystal', el + V3((.3, .3, -.5)), el + V3((.75, .1, -2.5)), .5, 5, .5, .8, .7)               # the point of the elbow
    b.tuft('crystal', sh + ax * 2.2 + V3((.75, 0, -.5)), (1., .5, -.8), .3, 5, 1.5, .26)


def plate_shoulder(k, sx):
    b = Body(k, 'upperarm_r' if sx > 0 else 'upperarm_l', sx); c = V3(tp.SHOULDER_R) + V3((.25, 0, 0))
    top = c + V3((0, 2.45, 0)); low = c + V3((0, -.55, 0))
    # three lames, each lower one wider: a roof over the shoulder that is open towards the neck
    b.wrap('gild', top, low, .55, 2.25, -115, 115, 5, .4, 0., .45, ref=(1, 0, 0))
    b.wrap('gild', top, low, .75, 2.5, -110, 110, 5, .4, .38, .75, ref=(1, 0, 0))
    b.wrap('stone', top, low, 1.05, 2.72, -104, 104, 5, .34, .7, 1.0, ref=(1, 0, 0))
    b.gem('gild', top + V3((0, -.02, 0)), (.75, .3, .75), 7)
    b.shard('stone', top + V3((.1, -.5, 0)), top + V3((1.55, 1.25, -.25)), .42, 5, .5, .9, .6)            # the crest
    b.shard('stone', top + V3((.5, -1.0, .6)), top + V3((1.9, .0, .75)), .3, 5, .5, .9, .6)
    b.shard('stone', top + V3((.5, -1.0, -.7)), top + V3((1.9, .1, -1.15)), .3, 5, .5, .9, .6)
    for a in (-80, -40, 0, 40, 80):
        ca, sa = math.cos(math.radians(a)), math.sin(math.radians(a))
        b.rivets('gild', [c + V3((ca * 1.78, .85, sa * 1.78)), c + V3((ca * 2.25, -.2, sa * 2.25))], .2)


def forearm(k, sx):
    b = Body(k, 'forearm_r' if sx > 0 else 'forearm_l', sx); el, wr = V3(tp.ELBOW_R), V3(tp.WRIST_R); ax = U(wr - el)
    # grown from the wrist towards the elbow: broad at the fist, points past the elbow
    b.around('crystal', wr + ax * .15, el - ax * .5, 1.05, .6, .9, 7, 5, .34, 1.05, .2, 1., .15)
    b.around('raw', wr - ax * 1.3, el + ax * 1.6, 1.2, .95, .5, 5, 5, .4, 1., 1.2, .8)
    b.around('raw', wr - ax * .5, el + ax * .4, 1.80, 1.42, .14, 7, 4, .45, .9, .2 + PI / 7)
    b.blob('crystal', wr - ax * .1, (1.2, 1.0, 1.2), 1, .2)
    b.shard('crystal', el + V3((.2, -.4, -.5)), el + V3((.5, 1.1, -2.1)), .55, 5, .5, .85, .7)
    b.tuft('crystal', el + ax * 1.0 + V3((-.4, 0, -.9)), (-.3, .8, -1.), .3, 5, 1.6, .26)


def plate_forearm(k, sx):
    b = Body(k, 'forearm_r' if sx > 0 else 'forearm_l', sx); el, wr = V3(tp.ELBOW_R), V3(tp.WRIST_R); ax = U(wr - el)
    out = (1, 0, -.35)
    b.wrap('gild', el, wr, 1.6, 1.85, -88, 88, 4, .4, .24, .56, ref=out)
    b.wrap('gild', el, wr, 1.74, 1.95, -84, 84, 4, .4, .5, .82, ref=out)
    b.wrap('stone', el, wr, 1.84, 1.88, -92, 92, 4, .3, .17, .26, ref=out)
    b.wrap('stone', el, wr, 2.06, 2.08, -88, 88, 4, .3, .80, .89, ref=out)
    p0, p1 = el + ax * 2.1, el + ax * 5.3; o = U(V3(out) - ax * np.dot(V3(out), ax))
    b.shard('stone', p0 + o * 1.85, p0 + o * 2.5 - ax * 3.0, .45, 5, .5, .9, .55)                           # the fin of the bracer
    for t in (.3, .46, .62, .78):
        q = el + ax * np.linalg.norm(wr - el) * t; w = np.cross(ax, o)
        b.rivets('gild', [q + (o * .92 + w * .38) * 2.1, q + (o * .5 + w * .87) * 2.08, q + (o * .5 - w * .87) * 2.08, q + (o * .92 - w * .38) * 2.1], .19)


def hand(k, sx):
    b = Body(k, 'hand_r' if sx > 0 else 'hand_l', sx); wr = V3(tp.WRIST_R); h = U(V3(tp.WRIST_R) - V3(tp.ELBOW_R))
    pn = U(V3((0, 0, -1.)) - h * h[2] * -1.); w = np.array([1., 0, 0])        # palm looks back, w across the knuckles
    b.slab('crystal', [wr - w * .85 - h * .1, wr + w * .85 - h * .1, wr + w * 1.15 + h * 1.25, wr - w * 1.15 + h * 1.25], .85)
    for i, x in enumerate((-.86, -.29, .29, .86)):
        a = wr + w * x + h * 1.2; c = U(h * .92 + pn * .4); e = U(h * .5 + pn * .87); l1 = 1.0 - .08 * abs(i - 1.5); l2 = .8 - .06 * abs(i - 1.5)
        b.shard('crystal', a - c * .1, a + c * l1, .3, 5, .2, .9)
        b.shard('crystal', a + c * (l1 - .12), a + c * (l1 - .12) + e * l2, .26, 5, .45, .9)
        b.shard('crystal', a - pn * .3, a - pn * .75 - h * .35, .24, 5, .5)                               # knuckle spur on the back
    b.slab('raw', [wr - w * .6 + h * .15 + pn * .44, wr + w * .6 + h * .15 + pn * .44, wr + w * .85 + h * 1.1 + pn * .44, wr - w * .85 + h * 1.1 + pn * .44], .12)
    b.shard('raw', wr - w * 1.2 + h * 1.22 - pn * .3, wr + w * 1.2 + h * 1.22 - pn * .3, .09, 4, .2, 1.)
    t0 = wr - w * .95 + h * .45
    b.shard('crystal', t0, t0 - w * .55 + h * .6 + pn * .55, .3, 5, .2, .9)
    b.shard('crystal', t0 - w * .5 + h * .55 + pn * .5, t0 - w * .35 + h * 1.1 + pn * 1.15, .25, 5, .45, .9)


# ====================================================================== leg

def thigh(k, sx):
    b = Body(k, 'thigh_r' if sx > 0 else 'thigh_l', sx); hip, kn = V3(tp.HIP_R), V3(tp.KNEE_R); ax = U(kn - hip)
    b.blob('rock', hip, (1.4, 1.35, 1.4), 2, .13)
    b.blob('rock', kn, (1.12, 1.1, 1.12), 2, .13)
    b.around('crystal', hip + ax * .45, kn - ax * .3, .95, .72, .88, 6, 5, .28, .8, .5, 1., .15)
    b.around('raw', hip + ax * 1.0, kn - ax * .6, 1.66, 1.44, .13, 6, 4, .45, .8, .5 + PI / 6)
    b.shard('crystal', hip + V3((.9, .3, 0)), hip + V3((2.0, -1.9, .1)), .6, 5, .45, .85, .6)
    b.tuft('crystal', hip + ax * 1.4 + V3((.8, 0, -.5)), (1., .6, -.7), .3, 5, 1.3, .24)


def shin(k, sx):
    b = Body(k, 'shin_r' if sx > 0 else 'shin_l', sx); kn, an = V3(tp.KNEE_R), V3(tp.ANKLE_R); ax = U(an - kn)
    b.around('crystal', an - ax * .1, kn + ax * .2, 1.05, .6, .92, 6, 5, .32, 1.05, .1, 1., .15)
    b.around('raw', an - ax * .7, kn + ax * .7, 1.78, 1.45, .13, 6, 4, .45, .9, .1 + PI / 6)
    for i, (dx, dy) in enumerate(((0, .0), (-.5, .2), (.5, .2))):
        b.shard('raw', kn + V3((dx, dy - .2, .75)), kn + V3((dx * 1.5, dy + .55, 1.55)), .34, 5, .5, .85, 1, i)
    b.shard('crystal', kn + V3((0, .2, -.7)), kn + V3((.1, 1.3, -1.9)), .45, 5, .5)


def plate_knee(k, sx):
    b = Body(k, 'shin_r' if sx > 0 else 'shin_l', sx); c = V3(tp.KNEE_R) + V3((0, 0, 1.5))
    b.slab('gild', [c + V3((-1.1, .75, 0)), c + V3((1.1, .75, 0)), c + V3((1.3, -.45, -.1)), c + V3((0, -1.75, -.55)), c + V3((-1.3, -.45, -.1))], .4)
    b.slab('gild', [c + V3((-1.1, .75, 0)), c + V3((-1.3, -.45, -.1)), c + V3((-1.75, -.3, -1.1)), c + V3((-1.5, .7, -1.0))], .36)
    b.slab('gild', [c + V3((1.1, .75, 0)), c + V3((1.5, .7, -1.0)), c + V3((1.75, -.3, -1.1)), c + V3((1.3, -.45, -.1))], .36)
    b.shard('gild', c + V3((0, .35, .1)), c + V3((0, 2.35, .75)), .46, 5, .5, .9, .6)
    b.rivets('gild', [c + V3((x, y, .24)) for x, y in ((-.8, .4), (.8, .4), (-.85, -.3), (.85, -.3), (0, -1.1))], .19)


def foot(k, sx):
    b = Body(k, 'foot_r' if sx > 0 else 'foot_l', sx); an = V3(tp.ANKLE_R)
    b.gem('crystal', an + V3((0, -.02, 0)), (1.15, .86, 1.2), 7)
    for i, (x, l) in enumerate(((-.78, 2.1), (0, 2.45), (.78, 2.1))):
        b.shard('crystal', an + V3((x * .8, -.25, .2)), an + V3((x * 1.45, -.5, l)), .62, 5, .4, .95, .62)
        b.shard('crystal', an + V3((x * .7, .1, .3)), an + V3((x * 1.2, -.05, l * .66)), .4, 5, .5, .9, .7)
    b.shard('crystal', an + V3((0, -.25, -.4)), an + V3((0, -.5, -1.55)), .62, 5, .45, .95, .62)
    for sxx in (-1, 1): b.shard('crystal', an + V3((sxx * .7, -.3, -.2)), an + V3((sxx * 1.55, -.55, -.9)), .5, 5, .5, .9, .62)


def heart(k):
    b = Body(k, 'heart')
    b.gem('lamp', tp.REST['heart'], (1.1, 1.1, 1.1), 10)


def slab(k, i):
    rng = np.random.default_rng(40 + i); n = 5 + i % 2; g = Grow(k, (0, 0, 0)); size = (.95, 1.25, .8, 1.05)[i]
    an = np.sort(rng.random(n) * .5 + np.arange(n)) * 2 * PI / n
    pts = [A(math.cos(a) * size * rng.uniform(.75, 1.15), 0, math.sin(a) * size * rng.uniform(.75, 1.15)) for a in an]
    g.slab('gild' if i < 2 else 'stone', pts, .4)
    if i < 2:
        for p in pts[:2]: g.gem('gild', p * .6 + A(0, .22, 0), (.17, .17, .17), 6)


# ====================================================================== the second and third size of form

ENRICH = True


def _clip(poly, nx, ny, d):
    """the part of a convex polygon (2D) where nx * x + ny * y <= d"""
    out = []; n = len(poly)
    for i in range(n):
        a, b = poly[i], poly[(i + 1) % n]; fa = nx * a[0] + ny * a[1] - d; fb = nx * b[0] + ny * b[1] - d
        if fa <= 0: out.append(a)
        if (fa < 0 and fb > 0) or (fa > 0 and fb < 0):
            t = fa / (fa - fb); out.append((a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t))
    return out


def _inset(poly, m):
    out = poly; n = len(poly)
    for i in range(n):
        a, b = poly[i], poly[(i + 1) % n]; ex, ey = b[0] - a[0], b[1] - a[1]; l = math.hypot(ex, ey)
        if l < 1e-6: continue
        nx, ny = ey / l, -ex / l                      # outward for a counter clockwise ring
        out = _clip(out, nx, ny, nx * a[0] + ny * a[1] - m)
        if len(out) < 3: return []
    return out


def _hull(P):
    P = sorted(set((round(float(x), 4), round(float(y), 4)) for x, y in P))
    if len(P) < 3: return []
    def half(pts):
        h = []
        for q in pts:
            while len(h) >= 2 and (h[-1][0] - h[-2][0]) * (q[1] - h[-2][1]) - (h[-1][1] - h[-2][1]) * (q[0] - h[-2][0]) <= 1e-9: h.pop()
            h.append(q)
        return h
    lo, up = half(P), half(P[::-1]); return lo[:-1] + up[:-1]


def _area(poly):
    return .5 * sum(poly[i][0] * poly[(i + 1) % len(poly)][1] - poly[(i + 1) % len(poly)][0] * poly[i][1] for i in range(len(poly)))


def enrich(k, bone):
    """Every big plain face gets a layer of smaller plates with gaps (each thicker towards one end, like shingles), cut along
    the way to the heart; where the file has the light slot, a channel of light lies in one of the gaps; small crystals grow at
    the corners of crystal faces, bosses sit on bronze. Faces that lie against another piece are left alone."""
    from mathutils.bvhtree import BVHTree
    from mathutils import Vector
    o = A(*REST[bone]) if bone else np.zeros(3); heart = A(*REST['heart']) - o if bone else np.array([0., 0, 9.])
    rng = np.random.default_rng(len(k.V) * 7 + 3); pieces = []; off = 0
    for i in range(len(k.V)):
        pieces.append((k.V[i], k.T[i] - off, k.slots[int(k.sl[i][0])])); off += len(k.V[i])
    allV = np.concatenate(k.V); allT = np.concatenate(k.T)
    bv = BVHTree.FromPolygons([Vector(v) for v in allV], [tuple(int(a) for a in t) for t in allT])
    has_raw = 'raw' in k.slots; has_cry = 'crystal' in k.slots
    for V, F, slot in pieces:
        if slot in ('lamp', 'rock'): continue
        tri = V[F]; nn = np.cross(tri[:, 1] - tri[:, 0], tri[:, 2] - tri[:, 0]); ar = np.linalg.norm(nn, axis=1) / 2; n = nn / (2 * ar[:, None] + 1e-12)
        used = np.zeros(len(F), bool)
        for t in np.argsort(-ar):
            if used[t] or ar[t] < .1: continue
            nrm = n[t]; same = (~used) & ((n @ nrm) > .995) & (np.abs(tri[:, 0] @ nrm - tri[t, 0] @ nrm) < .03); used |= same
            pts = tri[same].reshape(-1, 3); c = pts.mean(0); h = heart - c; h = h - nrm * (h @ nrm)
            if np.linalg.norm(h) < 1e-3: h = np.cross(nrm, [0, 0, 1.]) if abs(nrm[2]) < .9 else np.cross(nrm, [1., 0, 0])
            u = h / np.linalg.norm(h); v = np.cross(nrm, u)
            hull = _hull([((q - c) @ u, (q - c) @ v) for q in pts])
            if len(hull) < 3: continue
            xs = [q[0] for q in hull]; ys = [q[1] for q in hull]; lu, lv = max(xs) - min(xs), max(ys) - min(ys)
            wound = slot == 'raw'
            if _area(hull) < (.3 if wound else .42) or min(lu, lv) < (.4 if wound else .46): continue
            if bv.ray_cast(Vector(c + nrm * .06), Vector(nrm), .7)[0] is not None: continue
            if wound and not has_cry: continue
            top = 'crystal' if wound else slot; gap = .10 if wound else .065
            base = _inset(hull, .10 if wound else .075)
            if len(base) < 3: continue
            cu = max(1, int(round(lu / 1.5))); cv = max(1, int(round(lv / 1.05)))
            if cu * cv == 1:
                if lv >= lu * .7: cv = 2
                else: cu = 2
            while cu * cv > (4 if bone == 'chest' else 6):
                if cu >= cv: cu -= 1
                else: cv -= 1
            eu = [min(xs) - 1] + [min(xs) + lu * (i + rng.uniform(-.16, .16)) / cu for i in range(1, cu)] + [max(xs) + 1]
            ev = [min(ys) - 1] + [min(ys) + lv * (j + rng.uniform(-.16, .16)) / cv for j in range(1, cv)] + [max(ys) + 1]
            lean = rng.uniform(-.09, .09)       # the cuts do not run dead straight to the heart
            for i in range(cu):
                for j in range(cv):
                    cell = _clip(_clip(base, 1, 0, eu[i + 1]), -1, 0, -eu[i])
                    cell = _clip(_clip(cell, lean, 1, ev[j + 1]), -lean, -1, -ev[j]) if len(cell) >= 3 else []
                    cell = _inset(cell, gap) if len(cell) >= 3 else []
                    if len(cell) < 3 or _area(cell) < .05: continue
                    m = len(cell); cx = sum(q[0] for q in cell) / m; cy = sum(q[1] for q in cell) / m
                    x0 = min(q[0] for q in cell); x1 = max(q[0] for q in cell)
                    th = rng.uniform(.06, .12) + .035 * ((i + j) % 2)
                    B = []; T2 = []
                    for (x, y) in cell:
                        B.append(c + u * x + v * y - nrm * .01)
                        dl = math.hypot(cx - x, cy - y); f = min(.3, .045 / max(dl, 1e-3)); xx, yy = x + (cx - x) * f, y + (cy - y) * f
                        T2.append(c + u * xx + v * yy + nrm * th * (.55 + .8 * (x1 - x) / max(x1 - x0, 1e-3)))
                    Fc = []
                    for q in range(m): Fc += [(q, (q + 1) % m, m + (q + 1) % m), (q, m + (q + 1) % m, m + q)]
                    Fc += [(m, m + q, m + q + 1) for q in range(1, m - 1)]
                    k.add(np.array(B + T2), Fc, None, False, top)
                    if slot == 'gild':          # bosses near two corners
                        for q in (0, m // 2):
                            x, y = cell[q]; x, y = x + (cx - x) * .22, y + (cy - y) * .22; pc = c + u * x + v * y + nrm * (th * .5)
                            ring = [pc + (u * math.cos(a) + v * math.sin(a)) * .075 for a in np.arange(5) * 2 * PI / 5]
                            k.add(np.array(ring + [pc + nrm * .11]), [(a, (a + 1) % 5, 5) for a in range(5)], None, False, top)
            if has_raw and slot == 'crystal' and cv > 1 and rng.random() < .33:     # a channel of light in a gap, towards the heart
                yv = ev[1 + int(rng.integers(cv - 1))]
                ch = _clip(_clip(base, lean, 1, yv + .028), -lean, -1, -(yv - .028))
                if len(ch) >= 3:
                    k.add(np.array([c + u * x + v * y + nrm * .022 for x, y in ch]), [(0, q, q + 1) for q in range(1, len(ch) - 1)], None, False, 'raw')
            if slot == 'crystal' and rng.random() < (.25 if bone == 'chest' else .6):     # small grown crystals at a corner (the chest file must stay under 400 KB)
                x, y = hull[int(rng.integers(len(hull)))]; pc = c + u * x * .86 + v * y * .86
                for q in range(int(rng.integers(2, 4))):
                    d = nrm * .75 + u * rng.normal(0, .5) + v * rng.normal(0, .5); d /= np.linalg.norm(d); e1 = np.cross(d, u); e1 /= np.linalg.norm(e1) + 1e-9; e2 = np.cross(d, e1)
                    pb = pc + u * rng.normal(0, .12) + v * rng.normal(0, .12); r = rng.uniform(.05, .09); L = rng.uniform(.16, .28)
                    ring = [pb - d * .03 + (e1 * math.cos(a) + e2 * math.sin(a)) * r for a in np.arange(4) * PI / 2]
                    Vs = np.array(ring + [pb + d * L]); Fs = np.array([(a, (a + 1) % 4, 4) for a in range(4)])
                    fn = np.cross(Vs[Fs[:, 1]] - Vs[Fs[:, 0]], Vs[Fs[:, 2]] - Vs[Fs[:, 0]]); bad = (fn * (Vs[Fs].mean(1) - pb)).sum(1) < 0; Fs[bad] = Fs[bad][:, ::-1]
                    k.add(Vs, Fs, None, False, 'crystal')


def _rich(fn, name):
    def run(k):
        fn(k)
        if ENRICH: enrich(k, BONE.get(name))
    return run


PARTS = {'titan_pelvis': pelvis, 'titan_spine': spine, 'titan_chest': chest, 'titan_head': head, 'titan_heart': heart, 'titan_plate_chest': plate_chest}
for _n, _s in (('l', -1), ('r', 1)):
    for _name, _fn in (('upperarm', upperarm), ('forearm', forearm), ('hand', hand), ('thigh', thigh), ('shin', shin), ('foot', foot)):
        PARTS['titan_%s_%s' % (_name, _n)] = (lambda k, f=_fn, s=_s: f(k, s))
    for _name, _fn in (('crown', horn), ('shoulder', plate_shoulder), ('forearm', plate_forearm), ('knee', plate_knee)):
        PARTS['titan_plate_%s_%s' % (_name, _n)] = (lambda k, f=_fn, s=_s: f(k, s))
for _i in range(4): PARTS['titan_slab_%d' % (_i + 1)] = (lambda k, i=_i: slab(k, i))

# The bone each file is written around (and hangs on in the game).
BONE = {'titan_plate_chest': 'chest', 'titan_plate_crown_l': 'head', 'titan_plate_crown_r': 'head'}
for _n in ('l', 'r'):
    BONE['titan_plate_shoulder_' + _n] = 'upperarm_' + _n; BONE['titan_plate_forearm_' + _n] = 'forearm_' + _n; BONE['titan_plate_knee_' + _n] = 'shin_' + _n
for _b in tp.BONES: BONE['titan_' + _b] = _b


for _n in list(PARTS): PARTS[_n] = _rich(PARTS[_n], _n)


def raw(name, seed=9):
    """the pieces of one file without the baked shade: points in the game's space around the bone, triangles, slot of each, slot names"""
    k = kitlib.Kit(seed, 0); PARTS[name](k); V, T, rnd, sm, sl, uv, pc = k.arrays(); return V[:, [0, 2, 1]], T, sl, k.slots


if __name__ == '__main__':
    args = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    out = args[0] if args else os.path.join(HERE, '..', '..', '..', '..', 'Assets', 'NeonSyndicate', 'Resources', 'Look', 'Kit')
    tris = 0; draws = 0
    for name, fn in PARTS.items():
        res = kitlib.make(name, fn, out, seed=9, lods=1, ao=1.8, samples=16, ground=False)
        if 'slab' not in name: tris += len(res[0][1]); draws += len(res[0][5])
        print('   slots', res[0][5], flush=True)
    print('TITAN triangles', tris, 'draw calls', draws, flush=True)
