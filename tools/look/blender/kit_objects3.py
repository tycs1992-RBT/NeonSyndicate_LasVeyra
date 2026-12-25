"""Nine kinds of world objects, made a third time (sprint F5, maker "objects2"): each must be known by its outline at 20 m
and look like a thing of a lost crystal age: the echo chest (a sleeping beast's skull under a lid of ribs), the light cage
(a lantern of bent bars), the urn (a cracked jar bound with bronze), the anchor ring (a claw that holds a carved ring),
the pull slab (a carved face), the wheel lock (a round door of rings), the dead beacon (a broken obelisk), the cracked wall
and the crystal node. kit_objects.py binds this file after kit_objects2.py and takes the nine functions back.
Names of groups, pivots, poses, key crystals and solid boxes are the old ones: the game and the tests look for them.
Space: x right, y to the front, z up, metres. Slots: stone, rock, gild, crystal, ice."""
import os, math
import numpy as np

KINDS3 = ('EchoChest', 'LightCage', 'Breakable', 'AnchorRing', 'PullSlab', 'WheelLock', 'DeadBeacon', 'CrackedWall', 'Node')
NEED = ('PI', 'rot', 'unit', 'EMB', 'ROD', 'BLK', 'PAN', 'E', 'S', 'V_', 'G_')
K = {}
OLD = {}

def bind(ns):
    """kit_objects.py gives its own names; the functions of before are kept for the before and after sheet"""
    global K
    K = ns; globals().update({k: ns[k] for k in NEED})
    for k in KINDS3: OLD[k] = ns[k]

RAY = ((0, .2), (.3, 1.), (1, 0))
GEM = ((0, 0), (.42, 1.), (1, 0))
BELL = ((0, .35), (.2, .6), (.8, 1.), (1, .55))
FANG = ((0, 1.), (1, 0))

# ------------------------------------------------------------------ the echo chest: a sleeping skull under a lid of ribs

def EchoChest(o):
    o.fam = -1; o.size = (1.6, 1.15, 1.0); o.g('Body')
    o.bx((-.74, -.48, 0), (.74, .48, .12), b=.03)
    o.bx((-.68, -.44, .1), (.68, .3, .66), b=.07); o.bx((-.5, .24, .1), (.5, .44, .66), b=.05)
    for sx in (-1, 1):
        o.bx((sx * .44, .12, .1), (sx * .7, .4, .52), b=.08, R=rot('z', -sx * 20))                       # cheek bones
        o.bx((sx * .16, .4, .55), (sx * .58, .5, .64), b=0, R=rot('y', sx * 10))                       # brows
        o.la((sx * .36, .43, .45), [(.13, 0), (.11, .05), (.001, .075)], 8, 'stone', R=rot('x', -90))    # shut eyes
        o.tu([(sx * .36 - .13, .49, .46), (sx * .36, .515, .42), (sx * .36 + .13, .49, .46)], .018, 4, 'gild')
        o.tu([(sx * .56, -.12, .5), (sx * .78, -.14, .58), (sx * .84, -.06, .8), (sx * .77, .1, 1.0)], (.11, .1, .065, .012), 5, 'stone')   # horns
        o.to((sx * .79, -.14, .6), .1, .022, 'gild', 'x', 8, 4)
        for sy in (-1, 1): o.la((sx * .62, sy * .36, 0), [(.12, 0), (.14, .05), (.09, .1), (.001, .1)], 5, 'gild')
    # the muzzle and its fangs
    o.bx((-.3, .4, .2), (.3, .62, .34), b=.04); o.bx((-.26, .4, .1), (.26, .58, .15), b=0)
    for i in range(7):
        x = -.27 + i * .09; big = i in (0, 6); o.pr((x, .59, .215), (x, .6, .06 if big else .13), .05 if big else .035, 4, FANG, 'stone')
    o.bx((-.72, .43, .6), (-.52, .465, .665), 'gild', b=0); o.bx((.52, .43, .6), (.72, .465, .665), 'gild', b=0); o.bx((-.72, -.465, .58), (.72, -.43, .665), 'gild', b=0)
    # the lock: an octagon of brass on the forehead that holds the crystal
    o.la((0, .44, .4), [(.17, 0), (.17, .045), (.13, .075), (.1, .075), (.1, .03), (.001, .03)], 8, 'gild', turn=PI / 8, R=rot('x', -90))
    o.key('one', (0, .46, .4), .34, ('x', -90))
    o.g('Lid', mover=True, pivot=(0, -.44, .66), open=dict(r=('x', 105)), ground=False)
    arc = [(-.7, .66)] + [(-.7 * math.cos(t), .66 + .36 * math.sin(t)) for t in np.linspace(0, PI, 9)[1:-1]] + [(.7, .66)]
    V, F = K['extrude']([(p[0] * .4 / .7, .66 + (p[1] - .66) * .86) for p in arc], -.66, .66); o.add(V[:, [1, 0, 2]], F[:, ::-1], 'stone')
    for x, w in ((-.6, .05), (-.4, .045), (-.2, .045), (0, .05), (.2, .045), (.4, .045), (.6, .05)):
        V, F = K['extrude']([(p[0] * .47 / .7, .655 + (p[1] - .66) * 1.08) for p in arc], x - w, x + w); o.add(V[:, [1, 0, 2]], F[:, ::-1], 'stone')
        o.pr((x, .47, .7), (x, .5, .54), .05, 4, FANG, 'stone')
    o.bx((-.7, -.05, 1.0), (.7, .05, 1.07), 'gild', b=.02)
    for i in range(5): x = -.6 + i * .3; o.pr((x, 0, 1.05), (x, -.02, 1.16), .05, 4, FANG, 'stone')
    # a ring of small crystal bells stands over the spine
    for sx in (-1, 1): o.tu([(sx * .28, 0, 1.05), (sx * .28, 0, 1.24)], .02, 4, 'gild')
    o.to((0, 0, 1.24), .28, .02, 'gild', 'z', 10, 3)
    for i in range(6):
        a = i * PI / 3 + PI / 6; c, q = math.cos(a) * .28, math.sin(a) * .28; o.pr((c, q, 1.22), (c, q, 1.06), .065, 4, BELL, cap=True)
    # open: a bed of small crystals in the chest and a fan of light over it
    o.g('Echo', 'open', pivot=(0, 0, .4), ground=False)
    for i in range(10):
        x = -.48 + (i % 5) * .24 + o.rng.uniform(-.05, .05); y = -.16 + (i // 5) * .3 + o.rng.uniform(-.04, .04); h = o.rng.uniform(.16, .34)
        o.pr((x, y, .38), (x + o.rng.uniform(-.07, .07), y + o.rng.uniform(-.05, .05), .4 + h), o.rng.uniform(.06, .09), 5, EMB, turn=o.rng.uniform(0, 6))
    for i, d in enumerate((-56, -30, -8, 14, 36, 60)):
        L = 1.02 + .16 * (i % 2) - .0025 * abs(d); s = math.sin(math.radians(d)); c = math.cos(math.radians(d))
        o.pr((s * .12, .02 * (i % 2), .46), (s * L, .02 * (i % 2), .46 + c * L), .1, 4, RAY, flat=.22, wide=(c, 0, -s))
    o.sol((-.7, -.44, 0), (.7, .44, 1.0)); o.far((-.7, -.44, .1), (.7, .44, .66), 'stone'); o.far((-.66, -.4, .66), (.66, .4, 1.05), 'stone', 'shut', .55); o.far((-.7, -.82, .5), (.7, -.44, 1.5), 'stone', 'open')
    o.far((-.3, .4, .1), (.3, .62, .34), 'stone'); o.far((-.75, -.06, .5), (.75, .06, 1.6), 'crystal', 'open'); o.far((-.3, -.3, 1.05), (.3, .3, 1.25), 'crystal', 'shut', .8)

# ------------------------------------------------------------------ the light cage: a lantern of bent bars

def _bar(a, prof):
    c, q = math.cos(a), math.sin(a); return [(c * r, q * r, z) for r, z in prof]

def LightCage(o):
    o.fam = G_; o.size = (2.8, 3.3, 2.8); o.g('Body')
    o.la((0, 0, 0), [(1.4, 0), (1.4, .16), (1.25, .22), (.001, .22)], 8, sq=.3, turn=PI / 8)
    for i in range(8): a = i * PI / 4 + PI / 8; o.la((math.cos(a) * 1.12, math.sin(a) * 1.12, .2), [(.17, 0), (.19, .06), (.11, .12), (.001, .12)], 5, 'stone')
    o.key('one', (0, 1.36, .12), .5, ('x', -38))
    # the prism arm at the side: a brass crook that holds a three sided glass in the way of the light
    o.bx((1.08, -.2, .2), (1.44, .2, .5), b=.05); o.tu([(1.26, 0, .45), (1.34, 0, 1.2), (1.5, 0, 1.85), (1.46, 0, 2.3), (1.22, 0, 2.52)], (.085, .07, .06, .05, .04), 5, 'gild')
    o.tu([(1.22, 0, 2.52), (1.22, 0, 2.3)], .02, 4, 'gild'); o.pr((1.22, -.26, 2.12), (1.22, .26, 2.12), .2, 3, ((0, 1.), (1, 1.)), 'ice', cap=True, turn=PI / 6)
    o.to((1.4, 0, 1.5), .11, .03, 'gild', 'z', 8, 4)
    # two rings of crystal teeth, one on the plinth and one at the shoulder; open they sink flat onto the plinth
    o.g('Combs', pivot=(0, 0, .22), open=dict(s=(1, 1, .09)), ground=False)
    o.to((0, 0, .32), 1.1, .07, 'crystal', 'z', 12, 4); o.to((0, 0, 2.18), .98, .06, 'crystal', 'z', 12, 4)
    for i in range(12):
        a = i * PI / 6; c, q = math.cos(a), math.sin(a)
        o.pr((c * 1.1, q * 1.1, .28), (c * 1.14, q * 1.14, .8), .15, 4, ((0, 1.), (.3, .85), (1, 0)), flat=.45, wide=(-q, c, 0))
        if i % 2 == 0: o.pr((c * .98, q * .98, 2.16), (c * 1.2, q * 1.2, 2.5), .12, 4, ((0, 1.), (.3, .85), (1, 0)), flat=.45, wide=(-q, c, 0))
    # the bars bend out like the ribs of a lantern and meet in a crown; the light crystal hangs from the crown
    o.g('Bars', 'shut', mover=True, pivot=(0, 0, .2))
    for i in range(8):
        a = i * PI / 4 + PI / 8; o.tu(_bar(a, ((1.06, .24), (1.2, .8), (1.24, 1.45), (1.02, 2.15), (.6, 2.7), (.3, 2.98))), (.05, .05, .05, .045, .04, .04), 4, 'crystal')
    o.la((0, 0, 2.94), [(.001, 0), (.36, 0), (.42, .07), (.3, .14), (.12, .2), (.001, .2)], 8, 'gild')
    o.pr((0, 0, 3.1), (0, 0, 3.4), .1, 6, PAN); o.tu([(0, 0, 2.96), (0, 0, 2.62)], .022, 4, 'gild')
    o.pr((0, 0, 2.66), (0, 0, 1.7), .27, 6, ((0, 0), (.3, 1.), (.55, .8), (1, 0)))
    for i in range(3): a = i * 2 * PI / 3 + .4; o.pr((math.cos(a) * .12, math.sin(a) * .12, 2.5), (math.cos(a) * .3, math.sin(a) * .3, 2.02), .1, 5, ((0, 0), (.35, 1.), (1, 0)))
    o.sf((-1.1, -1.1, 0), (1.1, 1.1, 2.5), 'crystal', 'shut'); o.sol((-1.3, -1.3, 0), (1.3, 1.3, .22)); o.far((-1.3, -1.3, 0), (1.3, 1.3, .22), 'stone')
    o.far((-.6, -.6, 2.5), (.6, .6, 3.38), 'crystal', 'shut', .1); o.far((-1.18, -1.18, .22), (1.18, 1.18, .5), 'crystal', 'open'); o.far((1.2, -.1, .22), (1.54, .1, 2.5), 'gild', taper=.5)
    o.fars[0] = o.fars[0][:4] + (.75,)

# ------------------------------------------------------------------ the urn: a cracked jar bound with bronze

def Breakable(o):
    """the jars of before keep their broken state; whole, each is cracked up the front and its crystal presses out"""
    OLD['Breakable'](o); k2 = K['kit_objects2']
    for g in o.groups:
        if g.name != 'Whole' or g.variant not in (0, 1, 3): continue
        v = g.variant; prof = k2.JARS[v]; top = max(z for r_, z in prof); o.cur = g
        del g.pieces[1]                                          # the painted band goes: the crack carries the colour now
        def at(z, da=0., dr=0.):
            a = PI / 2 + .34 * math.sin(z * 9. + v) + da; r = k2._rad(prof, z) + dr; return np.array([math.cos(a) * r, math.sin(a) * r, z])
        zs = np.linspace(.2, top - .28, 7)
        for i, z in enumerate(zs):
            p = at(z, 0, -.05); out = unit((p[0], p[1], 0)); L = (.1, .2, .3, .34, .26, .18, .1)[i] * (1.15 if v == 3 else 1.)
            tip = p + out * (L + .05) + np.array([0, 0, .1 + .04 * (i % 2)]) + np.array([out[1], -out[0], 0]) * (.05 * (i % 3 - 1))
            if v == 0: o.pr(p, tip, .085, 5, EMB, turn=i * 1.3, jag=.14, rng=o.rng)
            elif v == 1: o.pr(p, tip, .055, 6, ROD, turn=i * 1.1)
            else: o.pr(p, tip, .11, 6, PAN, flat=.35, wide=(0, 0, 1))
        # the lips of the crack stand out and two bronze straps try to hold them
        for i in range(len(zs) - 1):
            for sg in (-1, 1):
                a0 = at(zs[i], sg * .2, .0); a1 = at(zs[i + 1], sg * .2, .0); o.pr(a0, a1 + (a1 - a0) * .25, .07, 4, ((0, .6), (.5, 1.), (1, .5)), 'stone', flat=.5, wide=tuple(unit((a0[0], a0[1], 0))), cap=True)
        for z in (zs[1] + .03, zs[4] + .02):
            r = k2._rad(prof, z) + .03; P = [(math.cos(a) * r, math.sin(a) * r, z) for a in np.linspace(PI / 2 + .75, PI / 2 + 2 * PI - .75, 12)]
            o.tu(P, .028, 4, 'gild')
            for sg in (-1, 1): a = PI / 2 + sg * .75; o.bx((-.045, -.03, -.06), (.045, .03, .06), 'gild', b=.012, R=rot('z', math.degrees(a) - 90)); o.cur.pieces[-1] = (o.cur.pieces[-1][0] + (math.cos(a) * r, math.sin(a) * r, z),) + o.cur.pieces[-1][1:]

# ------------------------------------------------------------------ the anchor ring: a claw that holds a carved ring

def AnchorRing(o):
    o.fam = V_; o.size = (1.4, 2.9, 1.7); o.stage = 'wall'; o.g('Body')
    o.bx((-.62, 0, 0), (.62, .2, 2.0), b=.05); o.bx((-.72, 0, 1.92), (.72, .3, 2.12), b=.05); o.bx((-.72, 0, -.12), (.72, .28, .06), b=.05)
    # the leg of the claw comes out of the wall, bends at the knuckle and closes three talons and a thumb over the ring
    o.tu([(0, .1, 1.62), (0, .55, 1.72), (0, .95, 1.5), (0, 1.12, 1.24)], (.34, .3, .27, .25), 6, 'stone')
    o.tu([(0, .15, .5), (0, .5, .75), (0, .9, 1.1)], (.16, .14, .13), 5, 'stone')
    o.ro((0, 1.12, 1.2), (.47, .34, .25), 11, 'stone', 1, .12)
    for x in (-.32, 0, .32):
        o.tu([(x * .9, 1.22, 1.22), (x * 1.15, 1.46, 1.02), (x * 1.1, 1.42, .72), (x, 1.2, .5)], (.11, .1, .075, .012), 5, 'stone')
        o.bx((x * 1.12 - .09, 1.38, .98), (x * 1.12 + .09, 1.56, 1.1), 'gild', b=.02)
    o.tu([(0, .98, 1.1), (0, .84, .86), (0, .92, .62), (0, 1.06, .5)], (.11, .1, .07, .012), 5, 'stone')
    for sx in (-1, 1): o.bx((sx * .47, .2, 1.4), (sx * .2, .34, 1.86), b=.04, R=rot('y', sx * 14))
    o.to((0, .22, 1.64), .4, .05, 'gild', 'y', 10, 4)
    # the violet eye in the knuckle, between two lids of brass
    for sz in (-1, 1): o.tu([(-.36, 1.42, 1.19), (-.19, 1.47, 1.19 + sz * .12), (0, 1.49, 1.19 + sz * .15), (.19, 1.47, 1.19 + sz * .12), (.36, 1.42, 1.19)], .035, 4, 'gild')
    o.key('one', (0, 1.36, 1.19), .4, ('x', -90))
    o.g('Ring', mover=True, pivot=(0, 1.12, .66), open=dict(r=('x', -62)), ground=False)
    o.to((0, 1.12, .0), .62, .105, 'gild', 'y', 18, 6)
    for i in range(8):
        d = i * 45 + 22.5; big = i % 2 == 0
        o.bx((-.16 if big else -.1, 1.12 - .16, .62 - .14), (.16 if big else .1, 1.12 + .16, .62 + .14), 'stone' if big else 'gild', b=.04, R=rot('y', d), about=(0, 1.12, 0))
        a = math.radians(d + 22.5); c, q = math.sin(a), math.cos(a); o.pr((c * .56, 1.12, q * .56), (c * .3, 1.12, q * .3), .07, 4, FANG, 'gild', flat=.5, wide=(0, 1, 0))
    o.bx((-.22, 1.12 - .2, -.62 - .24), (.22, 1.12 + .2, -.62 + .2), b=.06)
    o.pr((0, 1.3, -.64), (0, 1.42, -.64), .15, 6, ((0, 1.), (.6, .8), (1, 0)), turn=PI / 6)
    o.sf((-.46, 0, 0), (.46, 1.4, 1.36)); o.far((-.62, 0, 0), (.62, .2, 2.0), 'stone'); o.far((-.72, 1.02, -.72), (.72, 1.22, .72), 'gild'); o.far((-.2, 1.3, 1.02), (.2, 1.5, 1.36), 'crystal')
    o.far((-.3, .2, 1.36), (.3, 1.2, 1.9), 'stone', taper=.8)

# ------------------------------------------------------------------ the pull slab: a carved face that rides in a groove

def PullSlab(o):
    o.fam = V_; o.size = (5.0, 2.3, 5.0); o.stage = 'pit'
    o.g('Body', ground=False)
    for sx in (-1, 1):
        o.bx((sx * 1.3 - .3, -2.7, -1.6), (sx * 1.3 + .3, 2.7, -1.15), 'rock', b=.07)
        for y in (-2.25, 0, 2.25): o.bx((sx * 1.3 - .44, y - .36, -2.2), (sx * 1.3 + .44, y + .36, -1.52), 'rock', b=.1)
        # the groove it is pulled along: two worn lips of stone with brass wear plates
        o.bx((sx * .62 - .14, -2.7, -1.72), (sx * .62 + .14, 2.7, -1.2), 'rock', b=0); o.bx((sx * .49, -2.7, -1.26), (sx * .44, 2.7, -1.19), 'gild', b=0)
    o.bx((-.5, -2.7, -1.75), (.5, 2.7, -1.55), 'rock', b=0)
    o.g('Slab', mover=True, shut=dict(p=(0, 0, -.3), r=('x', 5)), ground=False)
    o.bx((-2.5, -2.5, -.6), (2.5, 2.5, -.07), b=.08); o.bx((-2.3, -2.3, -.1), (2.3, 2.3, -.03), b=0, j=False)
    for a in range(4): o.bx((-2.48, 2.2, -.1), (2.48, 2.48, .03), b=0, j=False, R=rot('z', a * 90), about=(0, 0, 0))
    for sx in (-1, 1):
        for sy in (-1, 1): o.bx((sx * 2.1, sy * 2.1, -.64), (sx * 2.54, sy * 2.54, .06), 'gild', b=.03)
    # the face: brows, two lidded eyes of void crystal, a long nose and a mouth of teeth, the chin to the front
    for sx in (-1, 1):
        o.bx((sx * .3, -1.5, -.04), (sx * 1.85, -1.18, .1), b=.04, R=rot('z', -sx * 12))
        o.la((sx * 1.0, -.6, -.04), [(.56, 0), (.5, .08), (.3, .12), (.001, .13)], 8, 'stone', sq=.2)
        o.pr((sx * .55, -.6, .1), (sx * 1.45, -.6, .1), .17, 4, GEM, flat=.45, wide=(0, 1, 0))
        o.bx((sx * 1.25, .1, -.04), (sx * 1.95, .3, .07), b=0, R=rot('z', sx * 28))
    o.bx((-.2, -1.3, -.04), (.2, .2, .13), b=.05); o.bx((-.45, .05, -.04), (.45, .42, .1), b=.05)
    o.bx((-1.4, .85, -.04), (1.4, 1.02, .09), b=0); o.bx((-1.15, 1.5, -.04), (1.15, 1.66, .09), b=0)
    for i in range(7): x = -1.08 + i * .36; o.bx((x - .14, 1.02, -.04), (x + .14, 1.5 - .1 * (i % 2), .06), b=0)
    o.to((0, 0, -.03), 2.08, .05, 'gild', 'z', 16, 3)
    # violet light under it: blocks of void crystal fold in towards the middle
    for i in range(6):
        a = i * PI / 3 + .3; c, q = math.cos(a), math.sin(a); o.pr((c * 1.75, q * 1.75, -.5), (c * .55, q * .55, -1.05), .34, 4, BLK, turn=a, cap=True)
    for sx in (-1, 1):
        for y in (-1.5, 0, 1.5): o.pr((sx * 2.3, y, -.5), (sx * 2.02, y + .1, -1.14), .3, 4, BLK, turn=.4 + y, cap=True)
    # the chain ring on the front edge: an iron ring with a gem in it and three links of chain that hang from it
    o.bx((-.56, 2.46, -.62), (.56, 2.58, -.02), 'gild', b=.03); o.to((0, 2.68, -.2), .4, .09, 'gild', 'y', 14, 5)
    o.pr((0, 2.68, -.5), (0, 2.68, .1), .21, 4, GEM, turn=PI / 4)
    for i in range(3): o.to((0, 2.7, -.72 - i * .26), .15, .04, 'gild', 'y' if i % 2 else 'x', 6, 3)
    o.key('cluster', (0, 0, -.55), 1.3, ('x', 180))
    o.sf((-2.5, -2.5, -.6), (2.5, 2.5, 0)); o.far((-.45, -.45, -1.9), (.45, .45, -.6), 'crystal', taper=.45)
    for sx in (-1, 1): o.far((sx * 1.3 - .3, -2.7, -1.6), (sx * 1.3 + .3, 2.7, -1.15), 'stone')
    o.far((-.4, 2.56, -.6), (.4, 2.76, .26), 'crystal')

# ------------------------------------------------------------------ the wheel lock: a round door of four turning rings

WHEEL = ((0., .5), (0., -.5), (.5, 0.), (-.5, 0.))   # Ember above, Storm below, Void and Glass at the sides

def WheelLock(o):
    o.fam = -1; o.size = (2.2, 2.9, .9); o.g('Body')
    o.bx((-.7, -.45, 0), (.7, .45, .3), b=.05); o.bx((-.34, -.4, .3), (.34, -.12, 1.2), b=.05)
    # the frame of the door: a ring of stone on two splayed feet with a horned keystone
    o.to((0, -.05, 1.95), .97, .15, 'stone', 'y', 14, 5)
    for sx in (-1, 1):
        o.tu([(sx * .5, 0, .26), (sx * .74, 0, .72), (sx * .8, 0, 1.2)], (.17, .14, .13), 4, 'stone')
        o.tu([(sx * .2, -.05, 2.98), (sx * .46, -.05, 3.14), (sx * .6, -.05, 3.02)], (.09, .07, .012), 4, 'stone')
    o.bx((-.24, -.24, 2.84), (.24, .14, 3.12), b=.05)
    for i in range(8): a = i * PI / 4 + PI / 8; o.bx((-.07, .06, -.07), (.07, .13, .07), 'gild', b=0); o.cur.pieces[-1] = (o.cur.pieces[-1][0] + (math.cos(a) * .97, 0, 1.95 + math.sin(a) * .97),) + o.cur.pieces[-1][1:]
    o.g('Wheel', mover=True, pivot=(0, .1, 1.95), open=dict(r=('y', 45)), ground=False)
    # four rings step out of the door: the rim, the ring of the gems, the inner ring and the hub
    o.la((0, -.05, 1.95), [(.001, 0), (.82, 0), (.82, .22), (.7, .26), (.7, .15), (.65, .15), (.65, .3), (.36, .3), (.36, .15), (.3, .15), (.3, .27), (.001, .34)], 12, 'stone', R=rot('x', -90))
    o.to((0, .13, 1.95), .675, .025, 'gild', 'y', 14, 3)
    for k, (x, z) in enumerate(WHEEL):
        o.la((x, .17, 1.95 + z), [(.18, 0), (.18, .07), (.12, .09), (.001, .03)], 6, 'gild', R=rot('x', -90))
    for i in range(8):
        a = i * PI / 4 + PI / 8; o.bx((-.06, .2, .7), (.06, .25, .82), 'gild', b=0, R=rot('y', math.degrees(a)), about=(0, .1, 0)); o.cur.pieces[-1] = (o.cur.pieces[-1][0] + (0, 0, 1.95),) + o.cur.pieces[-1][1:]
    for i in range(3): a = i * 2 * PI / 3 + PI / 2; o.pr((math.cos(a) * .2, .2, 1.95 + math.sin(a) * .2), (math.cos(a) * .31, .2, 1.95 + math.sin(a) * .31), .05, 4, FANG, 'gild', flat=.4, wide=(-math.sin(a), 0, math.cos(a)))
    # the bolts lie across the rim; solved they are drawn back out of the wheel
    o.g('Bolts', pivot=(0, .1, 1.95), open=dict(s=(1.32, 1, 1)), ground=False)
    for sx in (-1, 1): o.bx((sx * .7, .17, 1.88), (sx * 1.0, .31, 2.02), 'gild', b=.025); o.bx((sx * .92, .12, 1.84), (sx * 1.04, .35, 2.06), 'gild', b=.03)
    for v in range(4):
        o.g('Gems', variant=v, pivot=(0, .1, 1.95), open=dict(r=('y', 45)), ground=False)
        for k, (x, z) in enumerate(WHEEL): o.key('cluster' if k == v else 'one', (x, .2, 1.95 + z), .46 if k == v else .3, ('x', -90), fam=-1 if k == v else k)
    o.sol((-.7, -.45, 0), (.7, .45, .3)); o.sol((-1.05, -.3, .9), (1.05, .36, 3.0)); o.far((-.7, -.45, 0), (.7, .45, .3), 'stone')
    o.far((-1.0, -.2, .95), (1.0, .2, 1.95), 'stone', taper=.55); o.far((-.25, .25, 1.7), (.25, .55, 2.2), 'crystal')
    o.fars[1] = (np.array([-.55, -.2, .95]), np.array([.55, .2, 1.95]), 'stone', 'both', 1.9); o.far((-1.05, -.2, 1.95), (1.05, .2, 3.0), 'stone', taper=.5)

# ------------------------------------------------------------------ the dead beacon: a broken obelisk

def DeadBeacon(o):
    o.fam = S; o.size = (1.9, 6.4, 1.9); o.g('Body')
    o.la((0, 0, 0), [(1.15, 0), (1.15, .2), (.9, .28), (.9, .7), (.62, .82), (.54, .9), (.44, 2.62), (.001, 2.7)], 4, turn=PI / 4)
    # the shaft broke once already: the upper half stands a hand out of true on the lower one
    Rk = rot('z', 9) @ rot('x', 2.5)
    o.la((.05, .03, 0), [(.001, 2.5), (.45, 2.56), (.34, 4.42), (.42, 4.52), (.42, 4.62), (.26, 4.7), (.001, 4.7)], 4, turn=PI / 4, R=Rk)
    for z in (1.05, 2.3): o.la((0, 0, 0), [(.56 - .058 * (z - .9), z - .01), (.6 - .058 * (z - .9), z), (.595 - .058 * (z - .9), z + .12), (.55 - .058 * (z - .9), z + .13)], 4, 'gild', turn=PI / 4)
    for i in range(4): o.bx((-.12, .5, .2), (.12, .95, .95), b=.04, R=rot('z', i * 90), about=(0, 0, .5))
    for i, (a, L, r_) in enumerate(((.6, .5, .16), (2.4, .36, .13), (4.3, .62, .15), (5.4, .3, .1))):
        c, q = math.cos(a), math.sin(a); o.pr((c * .36, q * .36, 2.5), (c * .5, q * .5, 2.5 + L), r_, 4, ((0, 1.), (.6, .7), (1, 0)), 'stone', turn=a)
    o.tu([(.3, .25, 2.75), (.2, .33, 3.3), (.27, .16, 3.8), (.14, .25, 4.3)], .035, 3, 'crystal')
    o.la((0, 0, 4.62), [(.44, 0), (.5, .06), (.44, .12), (.001, .12)], 6, 'gild')
    o.key('cluster', (0, 0, 4.7), 1.3)
    # the point of the obelisk split in four when it fell dark; the quarters hang crooked about the crystal and lift when it wakes
    o.g('Top', pivot=(0, 0, 4.7), shut=dict(p=(.07, .04, -.1), r=('y', 8)), open=dict(p=(0, 0, .5)), ground=False)
    for i, (sx, sy) in enumerate(((1, 1), (-1, 1), (-1, -1), (1, -1))):
        hi = (6.42, 6.36, 5.5, 6.3)[i]; tipr = .1 if i != 2 else .32
        o.pr((sx * .4, sy * .4, 4.86), (sx * tipr, sy * tipr, hi), .25, 4, ((0, .75), (.12, 1.), (.7, .7), (1, .12 if i != 2 else .5)), 'stone', turn=PI / 4 + i * PI / 2, cap=True)
        o.bx((sx * .4 - .17, sy * .4 - .17, 4.8), (sx * .4 + .17, sy * .4 + .17, 4.95), 'gild', b=.03)
    # awake: two long forks of light leave the crystal; the game turns this child slowly (WorldObjectTurn)
    o.g('Light', 'open', pivot=(0, 0, 5.45), ground=False)
    for sx in (-1, 1):
        o.pr((sx * .2, 0, 5.45), (sx * 3.3, 0, 5.52), .17, 4, RAY)
        o.pr((sx * .9, 0, 5.46), (sx * 2.0, sx * .5, 5.75), .06, 4, RAY); o.pr((sx * 1.5, 0, 5.47), (sx * 2.5, -sx * .45, 5.3), .05, 4, RAY)
    o.sol((-.62, -.62, 0), (.62, .62, .8)); o.sol((-.15, -.15, .8), (.15, .15, 5.7)); o.far((-.75, -.75, 0), (.75, .75, .85), 'stone')
    o.far((-.38, -.38, .85), (.38, .38, 4.7), 'stone', taper=.62); o.far((-.5, -.5, 4.8), (.5, .5, 6.4), 'stone', 'shut', .2); o.far((-.5, -.5, 5.3), (.5, .5, 6.9), 'stone', 'open', .2)
    o.far((-.22, -.22, 4.7), (.22, .22, 5.9), 'crystal', taper=.4); o.far((-3.2, -.07, 5.36), (3.2, .07, 5.56), 'crystal', 'open')

# ------------------------------------------------------------------ the cracked wall: a deep branching crack with light behind

def _crack(z): return .1 + .5 * math.sin((z - 1.55) * 1.6)
def _branch(z): return _crack(1.75) - (z - 1.75) * .95

def CrackedWall(o):
    o.fam = V_; o.size = (5.4, 3.8, 1.0); o.g('Body')
    for sx, top in ((-1, (0, 1.3, 2.7, 4.2)), (1, (0, 1.2, 2.1, 2.6))):
        for i in range(3): o.bx((sx * 2.0, -.48 + .02 * i, top[i]), (sx * 2.7, .48 - .02 * i, top[i + 1]), b=.06)
    o.key('one', (-2.35, 0, 4.15), .8); o.key('one', (2.35, .1, 2.55), .55, ('xz', 20, -60))
    o.g('Wall', 'shut', pivot=(0, 0, 1.6))
    o.bx((-1.95, -.07, .04), (1.95, .07, 3.12), 'crystal', b=0, j=False)             # the light behind the stones
    rows = ((0, .8), (.8, 1.6), (1.6, 2.4), (2.4, 3.2)); offs = (.0, .45, .15, .6)
    for ri, (z0, z1) in enumerate(rows):
        zm = (z0 + z1) / 2; xs = [-2.] + [float(x) for x in np.arange(-2 + .55 + offs[ri], 1.6, 1.0)] + [2.]; cuts = [_crack(zm)] + ([_branch(zm)] if zm > 1.75 else [])
        for a, b in zip(xs, xs[1:]):
            if ri == 3 and a > 1.0: continue                                       # the top of the wall has fallen at the right
            segs = [(a, b)]
            for c in cuts:
                new = []
                for p, q in segs:
                    if p + .14 < c < q - .14: new += [(p, c - .1), (c + .1, q)]
                    elif p - .1 <= c <= q + .1: new.append((p + (.2 if c - p <= .14 else 0), q - (.2 if q - c <= .14 else 0)))
                    else: new.append((p, q))
                segs = new
            for p, q in segs:
                if q - p < .12: continue
                loose = min(abs((p + q) / 2 - c) for c in cuts) < .8; dy = o.rng.uniform(.1, .22) if loose else 0.
                o.bx((p + .01, -.34 - dy * .3, z0 + .01), (q - .01, .34 + dy, z1 - .01), b=.05, R=rot('z', o.rng.uniform(-7, 7)) @ rot('y', o.rng.uniform(-3, 3)) if loose else None)
    for z in (.45, 1.25, 2.0, 2.75):
        x = _crack(z); o.pr((x, .1, z), (x + .12 * math.sin(z * 5), .68, z + .22), .17, 4, BLK, cap=True, turn=z)
    for z in (2.2, 2.9): x = _branch(z); o.pr((x, .1, z), (x - .1, .6, z + .15), .13, 4, BLK, cap=True, turn=z)
    o.key('spray', (.1, .36, 1.55), 1.0, ('xz', -62, 12))
    o.g('Rubble', 'open', pivot=(0, -1.2, 0))
    for i in range(7): a = i * 1.9; x = -1.6 + i * .52; y = -.9 - .75 * ((i * 5) % 3); o.bx((x - .4, y - .3, 0), (x + .4, y + .3, .3 + .1 * (i % 3)), b=.05, R=rot('z', a * 40) @ rot('x', 8 * (i % 3)))
    for sx, h in ((-1, 4.2), (1, 2.6)): o.sf((sx * 2.0, -.48, 0), (sx * 2.7, .48, h))
    o.sf((-2, -.34, 0), (2, .34, 3.2), 'stone', 'shut'); o.far((-.25, .3, .2), (.45, .6, 3.0), 'crystal', 'shut'); o.far((-1.8, -2.6, 0), (1.8, -.6, .3), 'stone', 'open'); o.far((-2.55, -.2, 4.2), (-2.15, .2, 4.95), 'crystal')

# ------------------------------------------------------------------ the crystal node: one strong crystal, two children, a stump

def Node(o):
    o.fam = -1; o.size = (1.2, 1.35, 1.2); o.g('Body')
    o.ro((0, 0, .1), (.56, .5, .3), 5, 'rock', 2, .26); o.ro((.34, -.22, .08), (.26, .22, .2), 6, 'rock', 1, .3); o.ro((-.36, .2, .07), (.22, .24, .16), 7, 'rock', 1, .3)
    o.g('Crystals', 'shut', pivot=(0, 0, .22))
    o.key('one', (-.04, 0, .2), 1.08, ('xz', 13, 35)); o.key('one', (.36, .14, .16), .62, ('xz', 36, -70)); o.key('one', (-.36, .24, .14), .5, ('xz', 40, 120))
    o.pr((.08, -.3, .2), (.14, -.42, .5), .13, 5, ((0, .9), (.75, 1.), (.8, .55), (1, .35)), cap=True, turn=.4, jag=.2, rng=o.rng)   # the broken stump
    o.g('Stubs', 'open', pivot=(0, 0, .26)); o.key('one', (.05, 0, .26), .3, ('xz', 8, 40), lit=False); o.key('one', (-.2, .12, .22), .22, ('xz', 30, 140), lit=False); o.key('one', (.18, -.14, .22), .2, ('xz', 34, -60), lit=False)
    o.sol((-.45, -.45, 0), (.45, .45, 1.0), 'shut'); o.sol((-.45, -.45, 0), (.45, .45, .35), 'open'); o.far((-.5, -.5, 0), (.5, .5, .32), 'rock'); o.far((-.26, -.26, .26), (.4, .26, 1.4), 'crystal', 'shut', .15)
    o.far((-.45, .05, .24), (-.18, .4, .62), 'crystal', 'shut', .15); o.far((.2, -.05, .24), (.5, .3, .72), 'crystal', 'shut', .15)

# ------------------------------------------------------------------ checks and the before and after sheet

def check(objs):
    """the game draws one side of a face: every closed piece must hold a positive volume seen from its own middle"""
    bad = 0
    for k in KINDS3:
        for g in objs[k].groups:
            for n, (V, F, slot, free) in enumerate(g.pieces):
                F = K['tris'](F) if len(F) and len(F[0]) == 4 else np.asarray(F, int); P = V - V.mean(0)
                vol = (P[F[:, 0]] * np.cross(P[F[:, 1]], P[F[:, 2]])).sum() / 6.
                if vol <= 0: bad += 1; print('INSIDE OUT', k, g.name, g.variant, n, slot, '%.5f' % vol, flush=True)
                if slot == 'crystal' and free is not None and (np.min(free) < .7499 or np.max(free) > 1.0001): print('ALPHA', k, g.name, n, float(np.min(free)), float(np.max(free)), flush=True)
    print('FACES3: %d pieces look inwards' % bad, flush=True)

def old_objects():
    """the nine kinds as they were, for the left half of the sheet"""
    out = {}
    for k in KINDS3: o = K['O'](k); OLD[k](o); out[k] = o
    return out

VIEW = {'PullSlab': ((3.4, 6.2, 1.6), (0, 0, -.5))}

def _cam(cam, pos, tgt):
    from mathutils import Vector
    cam.location = Vector(pos); cam.rotation_euler = Vector(unit(np.array(tgt, float) - np.array(pos, float))).to_track_quat('-Z', 'Y').to_euler()

def sheet3(objs, olds, xt, folder, name, T=240):
    """every kind in one row: before (shut, open near, shut, open at 20 m) and after (the same four); near is 6 m with a 1.8 m figure"""
    import bpy
    W = 8 * T; big = np.ones((len(KINDS3) * T, W, 4), np.float32); tmp = os.path.join(folder, '_tile3.png')
    for n, k in enumerate(KINDS3):
        for half, src in enumerate((olds, objs)):
            o = src[k]; fam = K['fam_of'](o); gz = -1.5 if k == 'AnchorRing' else 0.
            Bs = [K['assemble'](o, xt, fam, 0.), K['assemble'](o, xt, fam, 1.)]; lo, hi = K['bounds'](Bs[0]); c = (lo + hi) / 2
            d = unit((.5, 1., 0.)); perp = np.array([d[1], -d[0], 0.]); halfw = abs((hi - lo)[:2] @ np.abs(perp[:2])) / 2
            pos = c + d * 6.; pos[2] = gz + 1.6; tgt = np.array([c[0], c[1], min(max(c[2], gz + .7), gz + 2.5)])
            if k in VIEW: pos, tgt = VIEW[k]
            lens = min(62., max(24., 18. / ((np.linalg.norm(hi - lo) / 2 + 1.1) / 6.))) if k not in VIEW else 24.
            fig = (-1.5, -1.3, 0.) if k == 'PullSlab' else tuple((c + perp * (halfw + .55))[:2]) + (gz,)
            for far in (0, 1):
                for st in (0, 1):
                    sc, cam = K['scene_setup'](False, (T, T)); K['put_object'](sc, Bs[st], False); K['stage'](sc, o, False, lo, hi)
                    V, F = K['lathe'](fig, [(.001, 0), (.15, 0), (.2, .9), (.25, 1.42), (.09, 1.5), (.12, 1.6), (.12, 1.72), (.001, 1.8)], 10); K['mesh_obj'](sc, 'figure', V, F, None, K['material']('wall', False))
                    if far:
                        # 20 m away: the tile is 7 m of the world wide, so one pixel is close to what a 1080 line screen shows
                        sc.cycles.samples = 12; cam.data.lens = 36 * 20 / 7.; p2 = c + unit(np.array(pos) - c) * 20. if k in VIEW else c + d * 20.; p2[2] = max(p2[2], gz + 1.6) if k in VIEW else gz + 1.6
                        _cam(cam, p2, (c[0], c[1], (lo[2] + hi[2]) / 2 if hi[2] - lo[2] < 6.5 else lo[2] + 3.4))
                    else: cam.data.lens = lens; _cam(cam, pos, tgt)
                    x = (half * 4 + far * 2 + st) * T; big[n * T:(n + 1) * T, x:x + T] = K['shoot'](sc, tmp)
        K['stamp'](big, 6, n * T + 6, str(n + 1)); print('SHEET3', k, flush=True)
    big[:, 4 * T - 2:4 * T + 2, :3] = (1, 0, 0)
    h, w = big.shape[:2]; im = bpy.data.images.new('sheet3', w, h, alpha=False); im.pixels.foreach_set(np.clip(big[::-1], 0, 1).astype(np.float32).ravel())
    path = os.path.join(folder, name); im.filepath_raw = path; im.file_format = 'JPEG'; im.save(); bpy.data.images.remove(im); os.remove(tmp); print('PICTURE', path, flush=True)
