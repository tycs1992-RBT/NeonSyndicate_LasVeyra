"""Nine kinds of world objects, made again (sprint F4, maker "objects2"): the lift, the beacon, the ferry slab, the anchor
ring, the bridge seed, the light cage, the wheel lock, the painted jars and the echo chest. kit_objects.py imports this file,
hands over its helpers with bind() and takes the nine functions back, so the table, the parts and the pictures are still
written in one place. Space: x right, y to the front, z up, metres. Slots: stone, rock, gild, crystal, ice."""
import os, math
import numpy as np

KINDS2 = ('DeadLift', 'DeadBeacon', 'PullSlab', 'AnchorRing', 'BridgeSeed', 'LightCage', 'WheelLock', 'Breakable', 'EchoChest')
NEED = ('PI', 'rot', 'unit', 'EMB', 'ROD', 'BLK', 'PAN', 'E', 'S', 'V_', 'G_')
K = {}

def bind(ns):
    """kit_objects.py gives its own names, so both files share one set of helpers"""
    global K
    K = ns; globals().update({k: ns[k] for k in NEED})

RAY = ((0, .2), (.3, 1.), (1, 0))
GEM = ((0, 0), (.42, 1.), (1, 0))
BAR = ((0, .6), (.5, 1.), (1, .6))

# ------------------------------------------------------------------ Storm: the lift and the beacon

def DeadLift(o):
    o.fam = S; o.size = (4.4, 4.3, 4.4); o.g('Body')
    for sx in (-1, 1):
        for sy in (-1, 1): o.bx((sx * 1.75, sy * 1.75, 0), (sx * 2.25, sy * 2.25, .22), b=.05)
    o.la((0, 0, 0), [(.5, 0), (.5, .12), (.34, .16), (.34, .26), (.001, .26)], 8, 'stone')
    o.g('Lift', mover=True, pivot=(0, 0, .05), open=dict(p=(0, 0, .5)), ground=False)
    for sx in (-1, 1):
        for sy in (-1, 1):
            o.bx((sx * .01, sy * .01, .05), (sx * 2.0, sy * 2.0, .35), b=.04)
            o.bx((sx * 1.56, sy * 1.56, .35), (sx * 2.0, sy * 2.0, .8), b=.05)
            o.bx((sx * 1.62, sy * 1.62, .8), (sx * 1.98, sy * 1.98, .9), 'gild', b=.02)
            P = [(sx * 1.8, sy * 1.8, .85), (sx * 1.8, sy * 1.8, 2.0), (sx * 1.64, sy * 1.64, 2.75), (sx * 1.18, sy * 1.18, 3.35), (sx * .55, sy * .55, 3.72), (sx * .1, sy * .1, 3.82)]
            o.tu(P, (.2, .18, .16, .15, .14, .14), 4, 'stone'); o.bx((sx * 1.58, sy * 1.58, 1.9), (sx * 2.02, sy * 2.02, 2.04), 'gild', b=.02)
            # a vein of storm crystal runs down the inside of every rib: dark while dead, a teal arc when the lift wakes
            Q = []; inw = np.array([-sx, -sy, 0.]) / math.sqrt(2); side = np.array([sx, -sy, 0.]) / math.sqrt(2)
            for i in range(len(P) - 1):
                for t in (0., .5):
                    p = np.array(P[i]) * (1 - t) + np.array(P[i + 1]) * t; n = len(Q)
                    Q.append(p + inw * .17 + np.array([0, 0, -.08]) + side * (.09 if n % 2 else -.09))
            Q.append(np.array([sx * .16, sy * .16, 3.62]))
            o.tu(Q[1:], .034, 3, 'crystal')
    for a in range(4): o.bx((-2.04, 1.96, .1), (2.04, 2.06, .3), 'gild', b=.02, R=rot('z', a * 90), about=(0, 0, .2))
    o.to((0, 0, .345), 1.15, .035, 'gild', 'z', 16, 4); o.to((0, 0, .345), .45, .03, 'gild', 'z', 10, 4)
    o.la((0, 0, 3.6), [(.001, 0), (.22, 0), (.38, .12), (.38, .36), (.24, .5), (.001, .56)], 8, 'gild')
    o.la((0, 0, 3.5), [(.001, 0), (.3, 0), (.3, .1)], 8, 'stone')
    co = [(math.cos(t * 6 * PI) * (.46 - .22 * t), math.sin(t * 6 * PI) * (.46 - .22 * t), 3.5 - .85 * t) for t in np.linspace(0, 1, 31)]
    o.tu(co, .03, 3, 'crystal')
    o.key('spray', (0, 0, 3.52), 1.0, ('x', 180))
    o.sol((-2, -2, 0), (2, 2, .35), 'shut'); o.sol((-2, -2, .5), (2, 2, .85), 'open'); o.far((-2, -2, .05), (2, 2, .35), 'stone', 'shut'); o.far((-2, -2, .5), (2, 2, .85), 'stone', 'open')
    for sx, sy in ((1, 1), (-1, 1), (1, -1), (-1, -1)): o.far((sx * 1.8 - .16, sy * 1.8 - .16, .35), (sx * 1.8 + .16, sy * 1.8 + .16, 3.2), 'stone', taper=.7)

def DeadBeacon(o):
    o.fam = S; o.size = (1.9, 6.4, 1.9); o.g('Body')
    def r(z): return .5 + (.27 - .5) * (z - .9) / 3.4
    o.la((0, 0, 0), [(1.15, 0), (1.15, .2), (.9, .28), (.9, .7), (.62, .82), (.5, .9), (.27, 4.3), (.4, 4.42), (.4, 4.58), (.24, 4.7), (.001, 4.7)], 4, turn=PI / 4)
    for z in (1.05, 2.6, 3.9): o.la((0, 0, 0), [(r(z), z - .01), (r(z) + .04, z), (r(z + .12) + .04, z + .12), (r(z + .13), z + .13)], 4, 'gild', turn=PI / 4)
    for i in range(4):
        a = i * PI / 2; c, q = math.cos(a), math.sin(a); o.bx((-.12, .5, .2), (.12, .95, .95), b=.04, R=rot('z', i * 90), about=(0, 0, .5))
    for i in range(3):
        a = i * 2 * PI / 3 + PI / 2; c, q = math.cos(a), math.sin(a)
        o.tu([(c * .24, q * .24, 4.52), (c * .7, q * .7, 4.66), (c * .92, q * .92, 5.25), (c * .8, q * .8, 5.9), (c * .42, q * .42, 6.38), (c * .3, q * .3, 6.2)], (.12, .12, .11, .09, .05, .012), 5)
        o.bx((c * .78 - .13, q * .78 - .13, 4.56), (c * .78 + .13, q * .78 + .13, 4.82), 'gild', b=.04)
    o.la((0, 0, 4.62), [(.44, 0), (.5, .06), (.44, .12), (.001, .12)], 6, 'gild')
    o.key('cluster', (0, 0, 4.7), 1.3)
    # awake: two long forks of light leave the crystal; the game turns this child slowly (WorldObjectTurn)
    o.g('Light', 'open', pivot=(0, 0, 5.45), ground=False)
    for sx in (-1, 1):
        o.pr((sx * .2, 0, 5.45), (sx * 3.3, 0, 5.52), .17, 4, RAY)
        o.pr((sx * .9, 0, 5.46), (sx * 2.0, sx * .5, 5.75), .06, 4, RAY); o.pr((sx * 1.5, 0, 5.47), (sx * 2.5, -sx * .45, 5.3), .05, 4, RAY)
    o.sol((-.62, -.62, 0), (.62, .62, .8)); o.sol((-.15, -.15, .8), (.15, .15, 5.7)); o.far((-.75, -.75, 0), (.75, .75, .85), 'stone')
    o.far((-.34, -.34, .85), (.34, .34, 4.7), 'stone', taper=.55); o.far((-.5, -.5, 4.7), (.5, .5, 6.2), 'crystal', taper=.25)
    o.far((-3.2, -.07, 5.36), (3.2, .07, 5.56), 'crystal', 'open')

# ------------------------------------------------------------------ Void: the ferry slab and the anchor ring

def PullSlab(o):
    o.fam = V_; o.size = (5.0, 2.3, 5.0); o.stage = 'pit'
    o.g('Body', ground=False)
    for sx in (-1, 1):
        o.bx((sx * 1.3 - .3, -2.7, -1.6), (sx * 1.3 + .3, 2.7, -1.15), 'rock', b=.07)
        for y in (-2.25, 0, 2.25): o.bx((sx * 1.3 - .44, y - .36, -2.2), (sx * 1.3 + .44, y + .36, -1.52), 'rock', b=.1)
    o.g('Slab', mover=True, shut=dict(p=(0, 0, -.3), r=('x', 5)), ground=False)
    o.bx((-2.5, -2.5, -.6), (2.5, 2.5, -.07), b=.08)
    for i in range(3):
        for j in range(3): o.bx((-2.5 + i * 5 / 3 + .03, -2.5 + j * 5 / 3 + .03, -.12), (-2.5 + (i + 1) * 5 / 3 - .03, -2.5 + (j + 1) * 5 / 3 - .03, 0), b=.03)
    for sx in (-1, 1):
        for sy in (-1, 1): o.bx((sx * 2.1, sy * 2.1, -.64), (sx * 2.54, sy * 2.54, .03), 'gild', b=.03)
    # violet light under it: blocks of void crystal fold in towards the middle
    for i in range(6):
        a = i * PI / 3 + .3; c, q = math.cos(a), math.sin(a); o.pr((c * 1.75, q * 1.75, -.5), (c * .55, q * .55, -1.05), .34, 4, BLK, turn=a, cap=True)
    for sx in (-1, 1):
        for y in (-1.5, 0, 1.5): o.pr((sx * 2.3, y, -.5), (sx * 2.02, y + .1, -1.14), .3, 4, BLK, turn=.4 + y, cap=True)
    for y0 in (-1.0, .3, 1.6):
        for sg in (-1, 1): o.bx((-.09, y0 - 1.0, -.01), (.09, y0, .03), 'gild', b=.01, R=rot('z', sg * 42), about=(0, y0, 0))
    # the anchor eye on the front edge: an iron ring with a gem in it
    o.bx((-.56, 2.46, -.62), (.56, 2.58, -.02), 'gild', b=.03); o.to((0, 2.66, -.2), .4, .08, 'gild', 'y', 14, 5)
    o.pr((0, 2.66, -.5), (0, 2.66, .1), .21, 4, GEM, turn=PI / 4)
    o.key('cluster', (0, 0, -.55), 1.3, ('x', 180))
    o.sf((-2.5, -2.5, -.6), (2.5, 2.5, 0)); o.far((-.45, -.45, -1.9), (.45, .45, -.6), 'crystal', taper=.45)
    for sx in (-1, 1): o.far((sx * 1.3 - .3, -2.7, -1.6), (sx * 1.3 + .3, 2.7, -1.15), 'stone')
    o.far((-.4, 2.56, -.6), (.4, 2.76, .26), 'crystal')

def AnchorRing(o):
    o.fam = V_; o.size = (1.4, 2.9, 1.7); o.stage = 'wall'; o.g('Body')
    o.bx((-.62, 0, 0), (.62, .2, 2.0), b=.05); o.bx((-.72, 0, 1.92), (.72, .3, 2.12), b=.05); o.bx((-.72, 0, -.12), (.72, .28, .06), b=.05)
    o.bx((-.34, .2, .1), (.34, .6, .6)); o.bx((-.4, .2, .6), (.4, 1.0, 1.02)); o.bx((-.46, .2, 1.02), (.46, 1.4, 1.36), b=.05)
    for sx in (-1, 1): o.bx((sx * .47, .2, 1.4), (sx * .2, .34, 1.86), b=.04, R=rot('y', sx * 14)); o.bx((sx * .41, .3, 1.0), (sx * .49, 1.42, 1.38), 'gild', b=.02)
    o.bx((-.5, 1.3, .98), (.5, 1.43, 1.06), 'gild', b=.02); o.bx((-.5, 1.3, 1.32), (.5, 1.43, 1.4), 'gild', b=.02)
    o.to((0, 1.12, .82), .15, .05, 'gild', 'x', 8, 5)
    for sz in (-1, 1): o.tu([(-.36, 1.42, 1.19), (-.19, 1.45, 1.19 + sz * .11), (0, 1.46, 1.19 + sz * .14), (.19, 1.45, 1.19 + sz * .11), (.36, 1.42, 1.19)], .03, 4)
    o.key('one', (0, 1.36, 1.19), .4, ('x', -90))
    o.g('Ring', mover=True, pivot=(0, 1.12, .66), open=dict(r=('x', -62)), ground=False)
    o.to((0, 1.12, .0), .62, .1, 'gild', 'y', 16, 6)
    for d in (45, 135, 225, 315): o.bx((-.17, 1.12 - .17, .62 - .15), (.17, 1.12 + .17, .62 + .15), b=.04, R=rot('y', d - 90), about=(0, 1.12, 0))
    o.bx((-.2, 1.12 - .2, -.62 - .2), (.2, 1.12 + .2, -.62 + .18), b=.06)
    o.sf((-.46, 0, 0), (.46, 1.4, 1.36)); o.far((-.62, 0, 0), (.62, .2, 2.0), 'stone'); o.far((-.72, 1.02, -.72), (.72, 1.22, .72), 'gild'); o.far((-.2, 1.3, 1.02), (.2, 1.5, 1.36), 'crystal')

# ------------------------------------------------------------------ Glass: the bridge seed and the light cage

def BridgeSeed(o):
    o.fam = G_; o.size = (2.8, 1.8, 1.4); o.stage = 'edge'; o.g('Body')
    o.bx((-1.35, -1.3, -.6), (1.35, 0, 0), b=.06)
    for sx in (-1, 1):
        o.bx((sx * .95, -.75, 0), (sx * 1.35, -.2, .85), b=.05); o.la((sx * 1.15, -.47, .85), [(.2, 0), (.26, .05), (.26, .13), (.001, .26)], 6, 'gild')
        o.bx((sx * .98, -.72, .3), (sx * 1.38, -.23, .4), 'gild', b=.02)
    o.la((0, -.55, 0), [(.5, 0), (.5, .1), (.3, .17), (.2, .34), (.27, .45), (.5, .55), (.58, .72), (.5, .72), (.42, .6), (.001, .56)], 10)
    for i in range(3):
        a = i * 2 * PI / 3 + PI / 2; c, q = math.cos(a), math.sin(a)
        o.tu([(c * .52, -.55 + q * .52, 0), (c * .3, -.55 + q * .3, .3), (c * .52, -.55 + q * .52, .52), (c * .64, -.55 + q * .64, .78)], (.05, .045, .04, .02), 4)
    # shut: a bud of six glass petals closed over a heart
    o.g('Bud', 'shut', pivot=(0, -.55, .6))
    for i in range(6):
        a = i * PI / 3; c, q = math.cos(a), math.sin(a); o.pr((c * .34, -.55 + q * .34, .56), (c * .05, -.55 + q * .05, 1.64 + .1 * (i % 2)), .44, 6, PAN, flat=.3, wide=(-q, c, 0))
    o.pr((0, -.55, .58), (0, -.55, 1.8), .14, 6, PAN)
    # open: the petals lie back like a star and the bridge has grown out of the cup
    o.g('Bloom', 'open', pivot=(0, -.55, .6))
    for i in range(6):
        a = i * PI / 3 + PI / 6; c, q = math.cos(a), math.sin(a); o.pr((c * .3, -.55 + q * .3, .58), (c * 1.0, -.55 + q * 1.0, .95 + .12 * (i % 2)), .3, 6, PAN, flat=.3, wide=(-q, c, 0))
    o.pr((0, -.55, .58), (0, -.55, 1.25), .16, 6, PAN)
    o.g('Bridge', 'open', mover=True, shut=dict(s=(1, .02, 1)), ground=False)
    for i in range(12):
        y0 = i * 1.0; w = 1.2 - .08 * ((i * 5) % 3); sk = .12 * ((i % 2) * 2 - 1)
        o.ex([(-w, -.14), (w, -.14), (w + .05, 0), (-w - .05, 0)], y0 + .02, y0 + .98, 'crystal'); V = o.cur.pieces[-1][0]; V[:, 1] += V[:, 0] * sk; o.cur.pieces[-1] = (V,) + o.cur.pieces[-1][1:3] + (np.full(len(V), .86),)
    for sx in (-1, 0, 1): o.pr((sx * .7, .1, -.12), (sx * .7, 11.9, -.12), .13, 4, ((0, .3), (.5, 1.), (1, .3)), cap=True)
    # the rib vault: six pointed arches of glass blades, cross ribs between them and one ridge along the top
    for i in range(6):
        y = 1.0 + i * 2.0
        for sx in (-1, 1):
            o.pr((sx * 1.3, y, -.14), (sx * 1.46, y, 1.8), .3, 6, PAN, flat=.3, wide=(0, 1, 0)); o.pr((sx * 1.44, y, 1.45), (sx * .02, y, 3.1), .27, 6, PAN, flat=.3, wide=(0, 1, 0))
            if i < 5:
                o.pr((sx * 1.42, y, 1.6), (sx * .05, y + 1.0, 3.02), .12, 4, PAN, flat=.4, wide=(0, 1, 0)); o.pr((sx * 1.42, y + 2.0, 1.6), (sx * .05, y + 1.0, 3.02), .12, 4, PAN, flat=.4, wide=(0, 1, 0))
    o.pr((0, .4, 3.04), (0, 11.6, 3.04), .1, 4, ((0, .3), (.5, 1.), (1, .3)), cap=True)
    o.sf((-1.35, -1.3, -.6), (1.35, 0, 0)); o.sol((-1.2, 0, -.14), (1.2, 12, 0), 'open'); o.far((-1.2, 0, -.14), (1.2, 12, 0), 'crystal', 'open')
    for sx in (-1, 1): o.sol((sx * .95, -.75, 0), (sx * 1.35, -.2, .85))
    o.far((-.4, -.95, 0), (.4, -.15, 1.75), 'crystal', 'shut', .2); o.far((-.9, -1.3, .55), (.9, .2, 1.0), 'crystal', 'open', .6); o.far((.95, -.75, 0), (1.35, -.2, 1.1), 'stone'); o.far((-1.35, -.75, 0), (-.95, -.2, 1.1), 'stone')

def LightCage(o):
    o.fam = G_; o.size = (2.8, 3.3, 2.8); o.g('Body')
    o.la((0, 0, 0), [(1.4, 0), (1.4, .16), (1.25, .22), (.001, .22)], 8, sq=.3, turn=PI / 8)
    for i in range(12): a = i * PI / 6; o.la((math.cos(a) * 1.12, math.sin(a) * 1.12, .2), [(.15, 0), (.17, .05), (.1, .1), (.001, .1)], 5, 'stone')
    o.key('one', (0, 1.36, .12), .5, ('x', -38))
    # two combs of crystal, one on the plinth and one above; open they sink flat onto the plinth
    o.g('Combs', pivot=(0, 0, .22), open=dict(s=(1, 1, .09)), ground=False)
    o.to((0, 0, .32), 1.12, .07, 'crystal', 'z', 12, 4); o.to((0, 0, 2.5), 1.12, .08, 'crystal', 'z', 12, 4)
    for i in range(12):
        a = i * PI / 6; c, q = math.cos(a), math.sin(a)
        o.pr((c * 1.12, q * 1.12, .28), (c * 1.12, q * 1.12, .92), .15, 4, ((0, 1.), (.3, .85), (1, 0)), flat=.45, wide=(-q, c, 0))
        o.pr((c * 1.12, q * 1.12, 2.54), (c * 1.12, q * 1.12, 1.86), .15, 4, ((0, 1.), (.3, .85), (1, 0)), flat=.45, wide=(-q, c, 0))
        if i % 2 == 0: o.pr((c * 1.12, q * 1.12, 2.5), (c * .08, q * .08, 3.28), .17, 4, PAN, flat=.35, wide=(-q, c, 0))
    o.g('Bars', 'shut', mover=True, pivot=(0, 0, .2))
    for i in range(12):
        a = i * PI / 6; c, q = math.cos(a), math.sin(a); o.pr((c * 1.12, q * 1.12, .8), (c * 1.12, q * 1.12, 1.98), .075, 4, BAR, flat=.45, wide=(-q, c, 0), cap=True)
    o.sf((-1.1, -1.1, 0), (1.1, 1.1, 2.5), 'crystal', 'shut'); o.sol((-1.3, -1.3, 0), (1.3, 1.3, .22)); o.far((-1.3, -1.3, 0), (1.3, 1.3, .22), 'stone')
    o.far((-.7, -.7, 2.5), (.7, .7, 3.28), 'crystal', 'shut', .1); o.far((-1.18, -1.18, .22), (1.18, 1.18, .5), 'crystal', 'open')
    o.fars[0] = o.fars[0][:4] + (.9,)

# ------------------------------------------------------------------ the wheel lock, the jars, the chest

WHEEL = ((0., .5), (0., -.5), (.5, 0.), (-.5, 0.))   # Ember above, Storm below, Void and Glass at the sides: clockwise Ember, Glass, Storm, Void

def WheelLock(o):
    o.fam = -1; o.size = (2.2, 2.9, .9); o.g('Body')
    o.bx((-.7, -.45, 0), (.7, .45, .3), b=.05); o.bx((-.3, -.32, .3), (.3, -.08, 2.3), b=.05); o.tu([(0, -.3, 1.95), (0, -.02, 1.95)], .15, 6, 'stone')
    for sx in (-1, 1):
        o.tu([(sx * .48, 0, .26), (sx * .62, 0, .7), (sx * .98, 0, 1.2), (sx * .98, 0, 2.3)], .13, 4, 'stone'); o.bx((sx * .82, -.17, 2.26), (sx * 1.14, .17, 2.56), b=.05)
    o.g('Wheel', mover=True, pivot=(0, .1, 1.95), open=dict(r=('y', 45)), ground=False)
    o.la((0, -.05, 1.95), [(.001, 0), (.8, 0), (.8, .2), (.73, .27), (.66, .27), (.66, .22), (.22, .22), (.22, .3), (.001, .3)], 16, 'stone', R=rot('x', -90))
    o.la((0, .25, 1.95), [(.14, 0), (.14, .05), (.001, .08)], 8, 'gild', R=rot('x', -90))
    for k, (x, z) in enumerate(WHEEL):
        o.la((x, .17, 1.95 + z), [(.18, 0), (.18, .07), (.12, .09), (.12, .03), (.001, .03)], 8, 'gild', R=rot('x', -90))
        t0 = math.atan2(z, x)
        V, F = K['torus']((0, .19, 1.95), .5, .028, 'y', 6, 4, a0=t0 + .42, a1=t0 + PI / 2 - .5); o.add(V, F, 'gild')
        t1 = t0 + PI / 2 - .52; p0 = np.array([math.cos(t1) * .5, .19, 1.95 + math.sin(t1) * .5]); p1 = np.array([math.cos(t1 + .2) * .5, .19, 1.95 + math.sin(t1 + .2) * .5])
        o.pr(p0, p0 + (p1 - p0) * 1.5, .1, 4, ((0, 1.), (1, 0)), 'gild', flat=.3, wide=(math.cos(t1), 0, math.sin(t1)))
    for i in range(8):
        a = i * PI / 4 + PI / 8; o.bx((-.05, .2, .69), (.05, .26, .78), 'gild', b=.015, R=rot('y', math.degrees(a)), about=(0, .1, 0)); o.cur.pieces[-1] = (o.cur.pieces[-1][0] + (0, 0, 1.95),) + o.cur.pieces[-1][1:]
    # the bolts lie across the rim; solved they are drawn back out of the wheel
    o.g('Bolts', pivot=(0, .1, 1.95), open=dict(s=(1.32, 1, 1)), ground=False)
    for sx in (-1, 1): o.bx((sx * .7, .17, 1.88), (sx * 1.0, .31, 2.02), 'gild', b=.025); o.bx((sx * .92, .12, 1.84), (sx * 1.04, .35, 2.06), 'gild', b=.03)
    # four gems in the wheel of four; the family that is asked for is the large one
    for v in range(4):
        o.g('Gems', variant=v, pivot=(0, .1, 1.95), open=dict(r=('y', 45)), ground=False)
        for k, (x, z) in enumerate(WHEEL): o.key('cluster' if k == v else 'one', (x, .2, 1.95 + z), .46 if k == v else .3, ('x', -90), fam=-1 if k == v else k)
    o.sol((-.7, -.45, 0), (.7, .45, .3)); o.sol((-1.05, -.3, .9), (1.05, .36, 3.0)); o.far((-.7, -.45, 0), (.7, .45, .3), 'stone')
    o.far((-.8, -.05, 1.15), (.8, .25, 2.75), 'stone'); o.far((-.25, .25, 1.7), (.25, .55, 2.2), 'crystal')
    for sx in (-1, 1): o.far((sx * .98 - .13, -.13, .9), (sx * .98 + .13, .13, 2.56), 'stone')

JARS = {0: [(.22, 0), (.26, .05), (.4, .3), (.45, .55), (.4, .78), (.24, .95), (.2, 1.0), (.27, 1.08), (.27, 1.12), (.19, 1.12), (.15, 1.0), (.001, .96)],
        1: [(.3, 0), (.34, .04), (.42, .3), (.44, .55), (.4, .8), (.3, .96), (.3, 1.04), (.22, 1.04), (.2, .96), (.001, .94)],
        3: [(.16, 0), (.2, .05), (.3, .3), (.36, .62), (.3, .92), (.15, 1.12), (.13, 1.2), (.2, 1.28), (.2, 1.31), (.13, 1.31), (.1, 1.2), (.001, 1.16)]}
PAINT = {0: (.42, .6), 1: (.44, .64), 3: (.5, .74)}

def _rad(prof, z):
    P = np.array(prof, float); i = int(np.argmax(P[:, 1])); return float(np.interp(z, P[:i + 1, 1], P[:i + 1, 0]))

def _band(o, prof, z0, z1, slot, d=.014):
    """paint on a jar: a strip that follows the wall, a little proud of it"""
    o.la((0, 0, 0), [(_rad(prof, z0), z0 - .006)] + [(_rad(prof, z) + d, z) for z in np.linspace(z0, z1, 4)] + [(_rad(prof, z1), z1 + .006)], 12, slot)

def Breakable(o):
    o.fam = -1; o.size = (1.0, 1.3, 1.0)
    for v in (0, 1, 3):
        prof = JARS[v]; top = max(z for r_, z in prof); z0, z1 = PAINT[v]
        o.g('Whole', 'shut', variant=v, pivot=(0, 0, 0)); o.la((0, 0, 0), prof, 12)
        _band(o, prof, z0, z1, 'crystal'); _band(o, prof, z0 - .1, z0 - .05, 'gild'); _band(o, prof, z1 + .05, z1 + .09, 'gild'); _band(o, prof, .05, .1, 'gild')
        for i in range(12):
            a = i * PI / 6; c, q = math.cos(a), math.sin(a); r0 = _rad(prof, z1 + .11) + .012; r1 = _rad(prof, z1 + .25) + .012
            o.pr((c * r0, q * r0, z1 + .11), (c * r1, q * r1, z1 + .25), .055, 3, ((0, 1.), (1, 0)), 'gild', flat=.25, wide=(-q, c, 0))
        if v != 1:
            za, zb = (.98, .74) if v == 0 else (1.2, .9)
            for sx in (-1, 1): o.tu([(sx * (_rad(prof, za) - .02), 0, za), (sx * (_rad(prof, za) + .17), 0, za + .03), (sx * (_rad(prof, zb) + .13), 0, zb + .1), (sx * (_rad(prof, zb) - .02), 0, zb)], .032, 4, 'stone')
        o.pr((0, 0, top - .12), (0, 0, top + .34), .17, 6, ((0, .4), (.3, 1.), (1, 0)), turn=.3)
        # broken: the foot still stands, shards lie about, and what was inside has spilled to the front
        o.g('Pieces', 'open', variant=v, pivot=(0, 0, 0))
        o.la((0, 0, 0), prof[:3] + [(prof[2][0] - .02, prof[2][1] + .1), (prof[2][0] - .08, prof[2][1] - .02), (.001, .1)], 12)
        for i in range(5): a = i * 1.26 + v + 2.2; d = .55 + .12 * (i % 2); o.bx((-.16, -.03, 0), (.16, .03, .26), b=.012, R=rot('z', math.degrees(a)) @ rot('x', 70 + 6 * i)); o.cur.pieces[-1] = (o.cur.pieces[-1][0] + (math.cos(a) * d, math.sin(a) * d, .05),) + o.cur.pieces[-1][1:]
        for i in range(8):
            a = PI / 2 + (i - 3.5) * .34; d = .5 + .17 * (i % 3); c, q = math.cos(a), math.sin(a); t = a + (i % 2 - .5) * 1.6
            o.pr((c * d, q * d, .05), (c * d + math.cos(t) * .26, q * d + math.sin(t) * .26, .09 + .05 * (i % 2)), .065, 5, EMB)
        for i in range(3): a = i * 2.1 + v; o.pr((math.cos(a) * .1, math.sin(a) * .1, .1), (math.cos(a) * .24, math.sin(a) * .24, .5 - .06 * i), .075, 5, EMB)
        for i in range(7):
            a = PI / 2 + (i - 3) * .42 + .2; d = .42 + .2 * ((i * 2) % 3); o.la((math.cos(a) * d, math.sin(a) * d, .0), [(.075, 0), (.075, .022), (.001, .03)], 6, 'gild')
    o.g('Whole', 'shut', variant=2)
    for i in range(5): a = i * 1.26; d = .0 if i == 0 else .32; o.ro((math.cos(a) * d, math.sin(a) * d, .16 + (.2 if i == 0 else 0)), (.3, .26, .2), 40 + i, 'rock', 1, .25)
    for i in range(4): a = i * 1.6 + .5; o.key('one', (math.cos(a) * .22, math.sin(a) * .22, .3), .5 + .12 * (i % 2), ('xz', 30 + 12 * i, math.degrees(a) + 90))
    o.g('Pieces', 'open', variant=2)
    for i in range(5): a = i * 1.26 + .4; d = .5 + .1 * (i % 2); o.ro((math.cos(a) * d, math.sin(a) * d, .08), (.2, .17, .1), 50 + i, 'rock', 1, .25)
    o.sol((-.4, -.4, 0), (.4, .4, 1.1), 'shut'); o.far((-.36, -.36, 0), (.36, .36, .95), 'stone', 'shut', .6); o.far((-.1, -.1, .95), (.1, .1, 1.3), 'crystal', 'shut', .2); o.far((-.5, -.5, 0), (.5, .5, .15), 'stone', 'open')

def EchoChest(o):
    o.fam = -1; o.size = (1.6, 1.15, 1.0); o.g('Body')
    o.bx((-.74, -.48, 0), (.74, .48, .13), b=.03)
    o.bx((-.7, -.44, .1), (.7, -.34, .66), b=.02); o.bx((-.7, .34, .1), (.7, .44, .66), b=.02); o.bx((-.7, -.36, .1), (-.6, .36, .66), b=.02); o.bx((.6, -.36, .1), (.7, .36, .66), b=.02)
    o.bx((-.62, -.36, .1), (.62, .36, .4), b=0, j=False)
    for sx in (-1, 1):
        for sy in (-1, 1): o.bx((sx * .63, sy * .37, .09), (sx * .735, sy * .475, .69), 'gild', b=.015); o.la((sx * .62, sy * .36, 0), [(.12, 0), (.14, .05), (.09, .1), (.001, .1)], 5, 'gild')
        for sy in (-1, 1): o.bx((sx * .45 - .07, sy * .43, .1), (sx * .45 + .07, sy * .47, .68), 'gild', b=.012)
        o.to((sx * .735, 0, .4), .12, .025, 'gild', 'x', 8, 4); o.bx((sx * .7, -.06, .5), (sx * .75, .06, .56), 'gild', b=.01)
    o.bx((-.72, .43, .58), (.72, .465, .665), 'gild', b=.012); o.bx((-.72, -.465, .58), (.72, -.43, .665), 'gild', b=.012)
    # the lock: an octagon of brass that holds the crystal
    o.la((0, .44, .4), [(.22, 0), (.22, .045), (.17, .075), (.12, .075), (.12, .03), (.001, .03)], 8, 'gild', turn=PI / 8, R=rot('x', -90))
    o.key('one', (0, .46, .4), .34, ('x', -90))
    o.g('Lid', mover=True, pivot=(0, -.44, .66), open=dict(r=('x', 105)), ground=False)
    arc = [(-.7, .66)] + [(-.7 * math.cos(t), .66 + .36 * math.sin(t)) for t in np.linspace(0, PI, 9)[1:-1]] + [(.7, .66)]
    V, F = K['extrude']([(p[0] * .44 / .7, p[1]) for p in arc], -.7, .7); o.add(V[:, [1, 0, 2]], F[:, ::-1], 'stone')
    for x, w in ((-.45, .07), (.45, .07), (0, .05), (-.69, .035), (.69, .035)):
        V, F = K['extrude']([(p[0] * .465 / .7, .655 + (p[1] - .66) * 1.07) for p in arc], x - w, x + w); o.add(V[:, [1, 0, 2]], F[:, ::-1], 'gild')
    o.bx((-.1, .42, .62), (.1, .49, .76), 'gild', b=.015); o.bx((-.72, -.035, .99), (.72, .035, 1.05), 'gild', b=.015)
    for sx in (-1, 1): o.la((sx * .7, 0, 1.0), [(.07, 0), (.09, .04), (.05, .1), (.001, .13)], 5, 'gild')
    # open: a bed of small crystals in the chest and a fan of light over it
    o.g('Echo', 'open', pivot=(0, 0, .4), ground=False)
    for i in range(18):
        x = -.5 + (i % 6) * .2 + o.rng.uniform(-.05, .05); y = -.22 + (i // 6) * .22 + o.rng.uniform(-.04, .04); h = o.rng.uniform(.16, .34)
        o.pr((x, y, .38), (x + o.rng.uniform(-.07, .07), y + o.rng.uniform(-.05, .05), .4 + h), o.rng.uniform(.06, .09), 5, EMB, turn=o.rng.uniform(0, 6))
    for i, d in enumerate((-56, -30, -8, 14, 36, 60)):
        L = 1.02 + .16 * (i % 2) - .0025 * abs(d); s = math.sin(math.radians(d)); c = math.cos(math.radians(d))
        o.pr((s * .12, .02 * (i % 2), .46), (s * L, .02 * (i % 2), .46 + c * L), .1, 4, RAY, flat=.22, wide=(c, 0, -s))
    o.sol((-.7, -.44, 0), (.7, .44, 1.0)); o.far((-.7, -.44, .1), (.7, .44, .66), 'stone'); o.far((-.7, -.44, .66), (.7, .44, 1.0), 'stone', 'shut', .7); o.far((-.7, -.82, .5), (.7, -.44, 1.5), 'stone', 'open')
    o.far((-.52, -.46, .09), (-.38, .46, .67), 'gild'); o.far((-.75, -.06, .5), (.75, .06, 1.6), 'crystal', 'open')

# ------------------------------------------------------------------ checks

def check(objs):
    """the game draws one side of a face: every closed piece must hold a positive volume seen from its own middle"""
    bad = 0
    for k in KINDS2:
        for g in objs[k].groups:
            for n, (V, F, slot, free) in enumerate(g.pieces):
                F = K['tris'](F) if len(F) and len(F[0]) == 4 else np.asarray(F, int); P = V - V.mean(0)
                vol = (P[F[:, 0]] * np.cross(P[F[:, 1]], P[F[:, 2]])).sum() / 6.
                if vol <= 0: bad += 1; print('INSIDE OUT', k, g.name, g.variant, n, slot, '%.5f' % vol, flush=True)
    print('FACES: %d pieces look inwards' % bad, flush=True)

def surfaces(objs):
    """draws of every kind, shut and open (the family with the most): one for each slot of a shown part and one for each key"""
    total = 0
    for k in KINDS2:
        o = objs[k]; best = [0, 0]
        for fam in ([o.fam] if o.fam >= 0 else range(4)):
            for st in (0, 1):
                n = 0
                for gi, g in enumerate(o.groups):
                    if g.variant >= 0 and g.variant != fam: continue
                    if (g.show == 'shut' and st == 1) or (g.show == 'open' and st == 0): continue
                    n += (len(g.res[5]) if g.res else 0) + sum(1 for q in o.keys if q['group'] == gi)
                best[st] = max(best[st], n)
        total += max(best); print('SURFACES %-11s shut %d open %d' % (k, best[0], best[1]), flush=True)
    print('SURFACES total (the larger state of each kind): %d, before: 46' % total, flush=True)

# ------------------------------------------------------------------ the contact sheet

VIEW = {'BridgeSeed': ((-3.6, -5.0, 1.6), (.3, 2.6, 1.1)), 'PullSlab': ((3.4, 6.2, 1.6), (0, 0, -.5))}
FIG = {'BridgeSeed': (2.0, -.6, 0.), 'PullSlab': (-1.5, -1.3, 0.), 'DeadLift': (-2.9, .8, 0.)}

def _cam(cam, pos, tgt):
    from mathutils import Vector
    cam.location = Vector(pos); cam.rotation_euler = Vector(unit(np.array(tgt, float) - np.array(pos, float))).to_track_quat('-Z', 'Y').to_euler()

def _figure(sc, at):
    V, F = K['lathe'](at, [(.001, 0), (.15, 0), (.2, .9), (.25, 1.42), (.09, 1.5), (.12, 1.6), (.12, 1.72), (.001, 1.8)], 10)
    return K['mesh_obj'](sc, 'figure', V, F, None, K['material']('wall', False))

def sheet9(objs, xt, folder, name):
    """the nine kinds shut and open from a player's eye 6 m away with a 1.8 m figure, and their black shapes from 25 m"""
    import bpy
    T = 320; W = 6 * T; big = np.ones((3 * T + 276, W, 4), np.float32); TW = 210; tmp = os.path.join(folder, '_tile.png')
    for n, k in enumerate(KINDS2):
        o = objs[k]; fam = K['fam_of'](o); gz = -1.5 if k == 'AnchorRing' else 0.
        Bs = [K['assemble'](o, xt, fam, 0.), K['assemble'](o, xt, fam, 1.)]; lo, hi = K['bounds'](Bs[0]); c = (lo + hi) / 2
        d = unit((.5, 1., 0.)); perp = np.array([d[1], -d[0], 0.]); half = abs((hi - lo)[:2] @ np.abs(perp[:2])) / 2
        pos = c + d * 6.; pos[2] = gz + 1.6; tgt = np.array([c[0], c[1], min(max(c[2], gz + .7), gz + 2.5)])
        if k in VIEW: pos, tgt = VIEW[k]
        lens = min(62., max(24., 18. / ((np.linalg.norm(hi - lo) / 2 + 1.1) / 6.))) if k not in VIEW else 24.
        fig = FIG.get(k, tuple((c + perp * (half + .55))[:2]) + (gz,))
        for st in (0, 1):
            sc, cam = K['scene_setup'](False, (T, T)); cam.data.lens = lens; K['put_object'](sc, Bs[st], False); K['stage'](sc, o, False, lo, hi); _figure(sc, fig); _cam(cam, pos, tgt)
            x = (n % 3) * 2 * T + st * T; y = (n // 3) * T; big[y:y + T, x:x + T] = K['shoot'](sc, tmp)
        K['stamp'](big, (n % 3) * 2 * T + 6, (n // 3) * T + 6, str(n + 1))
        # the black shape at 25 m, one pixel is 3 cm (a 1080 line picture with a 66 degree eye)
        res = (TW, 270); sc, cam = K['scene_setup'](False, res); sc.cycles.samples = 4; sc.cycles.use_denoising = False; sc.view_settings.view_transform = 'Standard'
        bg = sc.world.node_tree.nodes['Background']; bg.inputs[0].default_value = (1, 1, 1, 1); bg.inputs[1].default_value = 1.
        K['put_object'](sc, Bs[0], False, True); cam.data.lens = 36 * 25 / (TW * .03); p2 = c + d * 25.; p2[2] = gz + 1.6; _cam(cam, p2, (c[0], c[1], (lo[2] + hi[2]) / 2 if hi[2] - lo[2] < 6.5 else lo[2] + 3.4))
        x = 15 + n * TW; big[3 * T + 6:3 * T + 276, x:x + TW] = K['shoot'](sc, tmp); K['stamp'](big, x + 4, 3 * T + 10, str(n + 1), 3, (.8, 0, 0))
        print('SHEET9', k, flush=True)
    for i in (1, 2): big[:3 * T, i * 2 * T - 1:i * 2 * T + 1, :3] = 1
    h, w = big.shape[:2]; im = bpy.data.images.new('sheet9', w, h, alpha=False); im.pixels.foreach_set(np.clip(big[::-1], 0, 1).astype(np.float32).ravel())
    path = os.path.join(folder, name); im.filepath_raw = path; im.file_format = 'JPEG'; im.save(); bpy.data.images.remove(im); os.remove(tmp); print('PICTURE', path, flush=True)
