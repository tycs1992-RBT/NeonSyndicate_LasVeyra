"""Grasp (Void): a dark crystal hand as big as a dog that walks on its fingers, with a violet palm and a thumb.
The hand hangs upside down: the broken wrist stands highest, the violet palm looks forward at its prey, the fingers
reach down to the ground (the two middle ones forward, the outer ones to the sides) and the thumb is a hooked claw.
14 shards: 0 and 1 the back of the hand (left, right), 2 the violet palm, 3 and 4 the wrist crystals, 5 to 12 the four
fingers (root and claw of each, from left to right), 13 the thumb.
Run: blender -b --factory-startup -P swarm_grasp.py -- <folder for swarm_grasp.bytes>"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from swarm_common import *

SHARDS = 14
O = np.array([0, .56, -.03]); U = np.array([1., 0, 0]); V = np.array([0, .966, -.259]); N = np.array([0, .259, .966])


def P(u, v, n):
    """a point of the hand: u across, v from the knuckles (-) up to the wrist (+), n out of the palm"""
    return O + U * u + V * v + N * n


def build(level):
    b = Body(2, level); near = level == 0; up = np.array([0, 1., 0])
    # the back of the hand: two dark slabs with knuckle bumps
    for sx in (-1, 1):
        b.at(0 if sx < 0 else 1)
        pts = [P(0, -.12, -.015), P(0, -.12, -.085), P(sx * .175, -.115, -.01), P(sx * .165, -.12, -.075), P(0, .115, 0), P(0, .11, -.09), P(sx * .135, .115, 0), P(sx * .125, .105, -.085), P(sx * .185, 0, -.01), P(sx * .175, 0, -.08)]
        if near: pts += [P(sx * .055, -.135, -.105), P(sx * .145, -.135, -.095), P(sx * .09, .02, -.115)]
        b.hull(pts)
    # the violet palm: a low faceted plate that glows
    ring = [P(.11 * math.cos(a), .085 * math.sin(a), .0) for a in [i * 6.2831853 / 6 + .5 for i in range(6)]]
    b.at(2).hull(ring + ([P(.05 * math.cos(a), .04 * math.sin(a), .055) for a in [i * 6.2831853 / 3 for i in range(3)]] if near else [P(0, 0, .055)]) + [P(0, 0, -.03)], glow=1.)
    # the broken wrist: dark violet stones, the tallest gives the height
    wrist = [(3, P(-.045, .08, -.04), V - U * .12, .19, .07), (3, P(-.115, .07, -.04), V - U * .6, .13, .048), (4, P(.06, .08, -.05), V + U * .22 - N * .2, .15, .06), (4, P(.115, .06, -.04), V + U * .8 + N * .2, .10, .042)]
    for i, (sh, p, d, l, r) in enumerate(wrist):
        if near: b.at(sh).crystal(p, d, l, r, 5, .6, 1.2, tip=.35)
        elif i != 3: b.at(sh).crystal(p, d, l, r * 1.2, 3, .6, 1.2, cap=False)
    # four fingers hang from the knuckles and stand on violet claws
    for i, (u, d, reach, ph) in enumerate(((-.135, (-1, 0, .55), .23, 0.), (-.047, (-.2, 0, 1), .24, .5), (.047, (.2, 0, 1), .26, .25), (.135, (1, 0, .55), .21, .75))):
        d = unit(d); k0 = P(u, -.105, -.045); n = 4 if near else 3
        k1 = k0 + d * reach * .8 - up * .13; k2 = k0 + d * reach * 1.15 - up * .30; tip = np.array([k0[0] + d[0] * reach * .95, 0, k0[2] + d[2] * reach * .95])
        b.limb(LIMB, [k0, k1, k2, tip], ph, -1 if u < 0 else 1, .25)
        b.at(5 + i * 2).tube([k0, k1, k2], [.058, .054, .044], n, .7, near, False)
        b.at(6 + i * 2).tube([k2, tip], [.046, 0.], n, .7, True, False, glow=1.)
        if near: b.at(5 + i * 2).crystal(k1 + d * .02, d + up * .5, .09, .035, 4, .5, 1.15, cap=False)
    # the thumb: a hooked claw on the right that opens sideways to grab
    path = [P(.165, -.05, -.04), np.array([.32, .58, .04]), np.array([.36, .47, .22]), np.array([.25, .36, .35])]
    b.at(13); b.limb(JAW, path, 0., 1, .2); n = 4 if near else 3
    b.tube(path[:3], [.06, .054, .042], n, .7, near, False)
    b.tube(path[2:], [.044, 0.], n, .7, True, False, glow=1.)
    b.body()
    return b


if __name__ == '__main__': bake(2, build, SHARDS)
