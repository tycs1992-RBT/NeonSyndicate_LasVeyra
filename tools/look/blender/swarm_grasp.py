"""Grasp (Void): a hand as big as a dog that walks on its fingertips. The palm is as thick as a fist and as wide as its
four fingers: four plates of black stone over a slab of violet light that shows only in the gaps between them. At the
back a stump of a wrist stands up, broken off, with violet crystal in the break. Four thick fingers lie side by side,
point forward and come down to the ground on violet crystal nails; dark stone plates lie on the backs of their joints
and the violet shows between the plates. The thumb sits at the side, held off the ground.
The thumb is a jaw with side 2: the swarm shader turns such a part about x (up and back as the bite is wound up).
8 shards: 0 the left plates, 1 the right plates, 2 the light and the wrist, 3 to 6 the fingers from left to right,
7 the thumb.
Run: blender -b --factory-startup -P swarm_grasp.py -- <folder for swarm_grasp.bytes>"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from swarm_common import *

SHARDS = 8
O = np.array([0, .56, -.06]); F = unit((0, -.22, 1.)); N = unit((0, 1., .22)); UP = np.array([0, 1., 0])
PLATES = (((-.27, -.22), (-.022, -.225), (-.018, -.03), (-.275, -.02)), ((.022, -.225), (.27, -.22), (.275, -.025), (.018, -.02)),
          ((-.275, .01), (-.02, .0), (-.02, .21), (-.265, .20)), ((.02, .01), (.275, .005), (.265, .20), (.02, .21)))
FINGERS = ((-.195, -7., .88, 0.), (-.065, -2., 1., .25), (.065, 2., .97, .5), (.195, 7., .80, .75))


def P(u, w, h):
    """a point of the hand: u across, w from the wrist (-) to the knuckles (+), h out of the back of the hand"""
    return O + np.array([u, 0, 0]) + F * w + N * h


def slab(b, a, c, r, s0=.12, s1=.88):
    """a plate of dark stone on the back of one joint of a finger"""
    t = unit(c - a); side = unit(np.cross(UP, t)); nr = unit(np.cross(t, side)); pts = []
    for s in (s0, s1):
        q = a + (c - a) * s
        for sx in (-1, 1): pts += [q + side * sx * r * 1.14 - nr * r * .3, q + side * sx * r * .8 + nr * r * 1.32]
    b.hull(pts, glow=0.)


def build(level):
    b = Body(2, level); near = level == 0
    # the back of the hand: plates of black stone as thick as the palm, with gaps between them
    if near:
        for i, poly in enumerate(PLATES):
            cu = sum(p[0] for p in poly) / 4; cw = sum(p[1] for p in poly) / 4
            pts = [P(u, w, -.09) for u, w in poly] + [P(u, w, .06) for u, w in poly] + [P(cu + (u - cu) * .8, cw + (w - cw) * .8, .088) for u, w in poly]
            b.at(i % 2).hull(pts, glow=0.)
    else:
        for sx in (0, 1):
            pts = [P(u, w, h) for poly in (PLATES[sx], PLATES[sx + 2]) for u, w in poly for h in (-.09, .075)]
            b.at(sx).hull(pts, glow=0.)
    # the violet light inside: it shows in the cross of the gaps
    b.at(2).hull([P(u, w, h) for u in (-.245, .245) for w in (-.20, .19) for h in (-.075, .045 if near else .05)], glow=1., hot=True)
    # the stump of the wrist: raised at the back, broken off, crystal in the break
    w0 = P(0, -.17, -.01); wd = unit((0, .64, -.5)); w1 = w0 + wd * .34
    b.at(2).tube([w0, w1], [.15, .125], 6 if near else 4, .5, False, True, glow=0.)
    if near:
        b.spike(w1 - wd * .03 + np.array([-.045, 0, .0]), wd + np.array([-.25, 0, .1]), .15, .045, 4, False)
        b.spike(w1 - wd * .03 + np.array([.05, 0, -.02]), wd + np.array([.3, 0, -.1]), .11, .04, 3, False)
        b.spike(w1 - wd * .03 + np.array([.0, 0, .05]), wd + np.array([.0, 0, .35]), .08, .035, 3, False)
    else: b.spike(w1 - wd * .03, wd, .13, .06, 3, False)
    # four thick fingers side by side: forward, then down to the ground on a crystal nail
    n = 6 if near else 3
    for i, (u, yaw, reach, moment) in enumerate(FINGERS):
        a = math.radians(yaw); d = np.array([math.sin(a), 0, math.cos(a)]); k0 = P(u, .17, -.012)
        k1 = k0 + d * .21 * reach - UP * .035; k2 = k1 + d * .15 * reach - UP * .21; tip = k2 + d * .05 * reach; tip[1] = 0.
        b.at(3 + i); b.limb(LIMB, [k0, k1, k2, tip], moment, -1 if u < 0 else 1, .25)
        b.tube([k0, k1, k2], [.060, .057, .052], n, .5, near, False, glow=.85 if near else .12)
        b.tube([k2, tip], [.052, 0.], n, .5, True, False, glow=1., hot=True)
        if near:
            slab(b, k0, k1, .060, .30, .90); slab(b, k1, k2, .056); slab(b, k2, tip, .050, .0, .50)
            b.rock(P(u, .185, .055), (.066, .04, .07), 6, glow=0.)
    # the thumb at the side: out, forward and down, its nail off the ground
    s0 = P(.25, -.07, -.03); s1 = s0 + np.array([.14, -.05, .12]); s2 = s1 + np.array([.05, -.15, .13]); tip = s2 + np.array([-.01, -.16, .07])
    b.at(7); b.limb(JAW, [s0, s1, s2, tip], 0., 2, .2)
    b.tube([s0, s1, s2], [.068, .062, .054], n, .5, near, False, glow=.85 if near else .12)
    b.tube([s2, tip], [.054, 0.], n, .5, True, False, glow=1., hot=True)
    if near:
        slab(b, s0, s1, .066, .35, .92); slab(b, s1, s2, .060); slab(b, s2, tip, .052, .0, .45)
    b.body()
    return b


if __name__ == '__main__': bake(2, build, SHARDS)
