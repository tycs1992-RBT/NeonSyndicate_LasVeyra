"""Grasp (Void): a dark crystal hand as big as a dog that runs on its fingertips. The wrist is a broken stump that stands
highest and leans back, the palm looks forward and up at its prey with a violet light set into it, four long fingers
spread wide from the knuckles, arch up and hook down into violet claws, and the thumb is a hooked claw at the side.
Only the palm light, the five nails and one sliver on the wrist are crystal: the rest is near black.
14 shards: 0 and 1 the back of the hand (left, right), 2 the palm light, 3 and 4 the wrist stones, 5 to 12 the four
fingers (bones and nail of each, from left to right), 13 the thumb.
Run: blender -b --factory-startup -P swarm_grasp.py -- <folder for swarm_grasp.bytes>"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from swarm_common import *

SHARDS = 14
O = np.array([0, .50, -.06]); U = np.array([1., 0, 0]); V = np.array([0, .82, -.572]); N = np.array([0, .572, .82])


def P(u, v, n):
    """a point of the hand: u across, v from the knuckles (-) up to the wrist (+), n out of the palm"""
    return O + U * u + V * v + N * n


def build(level):
    b = Body(2, level); near = level == 0; up = np.array([0, 1., 0])
    # the hand itself: two dark slabs that fold a little towards the palm
    for sx in (-1, 1):
        b.at(0 if sx < 0 else 1)
        pts = [P(0, -.13, -.02), P(0, -.13, -.09), P(sx * .185, -.12, .005), P(sx * .175, -.125, -.075), P(0, .12, -.01), P(0, .115, -.09), P(sx * .14, .12, .0), P(sx * .13, .11, -.085), P(sx * .195, 0, .01), P(sx * .185, 0, -.08)]
        if near: pts += [P(sx * .055, -.145, -.11), P(sx * .15, -.14, -.10), P(sx * .09, .02, -.12)]
        b.hull(pts)
    # the violet light in the palm: a cut stone with a raised heart
    ring = [P(.115 * math.cos(a), .115 * math.sin(a), -.005) for a in [i * 6.2831853 / 6 + .5 for i in range(6)]]
    b.at(2).hull(ring + ([P(.055 * math.cos(a), .055 * math.sin(a), .05) for a in [i * 6.2831853 / 6 for i in range(6)]] if near else [P(0, 0, .05)]) + [P(0, 0, -.04)], glow=1., hot=True)
    # the broken wrist: dark stones, the tallest gives the height; one violet sliver between them
    wrist = [(3, P(-.045, .08, -.045), V - U * .12, .20, .075), (3, P(-.115, .07, -.045), V - U * .6, .13, .05), (4, P(.06, .08, -.05), V + U * .22 - N * .2, .15, .062), (4, P(.115, .06, -.045), V + U * .8 + N * .1, .10, .044)]
    for i, (sh, p, d, l, r) in enumerate(wrist):
        if near: b.at(sh).crystal(p, d, l, r, 5, .6, 1.2, tip=.35, glow=0.)
        elif i != 3: b.at(sh).crystal(p, d, l, r * 1.2, 3, .6, 1.2, cap=False, glow=0.)
    if near: b.at(4).spike(P(.01, .10, -.02), V + N * .25, .15, .028, 3, False)
    # four fingers: wide apart, each arches up from its knuckle and hooks down into a violet claw it stands on
    for i, (u, d, reach, ph) in enumerate(((-.145, (-.78, 0, .62), .36, 0.), (-.05, (-.27, 0, 1), .43, .5), (.05, (.24, 0, 1), .45, .25), (.145, (.74, 0, .67), .37, .75))):
        d = unit(d); k0 = P(u, -.11, -.045); n = 4 if near else 3
        k1 = k0 + d * reach * .45 + up * .075; k2 = k0 + d * reach * .96 - up * (k0[1] * .44); tip = np.array([k0[0] + d[0] * reach * .84, 0, k0[2] + d[2] * reach * .84])
        b.limb(LIMB, [k0, k1, k2, tip], ph, -1 if u < 0 else 1, .25)
        b.at(5 + i * 2).tube([k0, k1, k2], [.062, .056, .044], n, .7, near, False)
        b.at(6 + i * 2).tube([k2, tip], [.047, 0.], n, .7, True, False, glow=1.)
        if near: b.at(5 + i * 2).rock(k1 + up * .01, (.05, .04, .05), 5)
    # the thumb: a hooked claw at the right side that opens sideways to grab
    s0 = P(.17, .02, -.04); s1 = s0 + np.array([.20, .03, .02]); s2 = s1 + np.array([.12, -.10, .12]); tip = s2 + np.array([-.06, -.15, .14])
    b.at(13); b.limb(JAW, [s0, s1, s2, tip], 0., 1, .2); n = 4 if near else 3
    b.tube([s0, s1, s2], [.072, .062, .048], n, .7, near, False)
    b.tube([s2, tip], [.05, 0.], n, .7, True, False, glow=1.)
    b.body()
    return b


if __name__ == '__main__': bake(2, build, SHARDS)
