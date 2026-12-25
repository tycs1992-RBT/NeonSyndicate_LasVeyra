"""Grasp (Void): a hand as big as a dog that runs on its fingertips. The palm is cracked black stone: four plates over a
slab of violet light that shows in the gaps between them. Four long fingers of void crystal leave the front edge, each
with three dark knuckles, arch up and come down on a pointed tip; they step in turn from left to right. The thumb is
held high over the back like the tail of a scorpion and gives the height. A broken wrist closes the back.
The thumb is a jaw with side 2: the swarm shader turns such a part about x (up and back as the bite is wound up).
8 shards: 0 the left plates, 1 the right plates, 2 the light and the wrist, 3 to 6 the fingers from left to right,
7 the thumb.
Run: blender -b --factory-startup -P swarm_grasp.py -- <folder for swarm_grasp.bytes>"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from swarm_common import *

SHARDS = 8
O = np.array([0, .47, -.06]); F = unit((0, .55, 1.)); N = unit((0, 1., -.55))
PLATES = (((-.19, -.19), (-.025, -.20), (-.03, -.035), (-.20, -.03)), ((.015, -.20), (.19, -.18), (.20, -.02), (.02, -.045)),
          ((-.20, .0), (-.035, -.005), (-.02, .15), (-.19, .16)), ((.02, -.015), (.20, .01), (.19, .16), (.015, .15)))
FINGERS = ((-.21, -24., .40, 0.), (-.07, -8., .46, .25), (.07, 8., .46, .5), (.21, 24., .40, .75))


def P(u, w, h):
    """a point of the hand: u across, w from the wrist (-) to the knuckles (+), h out of the back of the hand"""
    return O + np.array([u * 1.35, 0, 0]) + F * w * 1.15 + N * h * 1.5


def build(level):
    b = Body(2, level); near = level == 0; up = np.array([0, 1., 0])
    # the back of the hand: plates of black stone with gaps between them
    if near:
        for i, poly in enumerate(PLATES):
            cu = sum(p[0] for p in poly) / 4; cw = sum(p[1] for p in poly) / 4
            pts = [P(u, w, -.03) for u, w in poly] + [P(u, w, .012) for u, w in poly] + [P(cu + (u - cu) * .8, cw + (w - cw) * .8, .04) for u, w in poly]
            b.at(i % 2).hull(pts, glow=0.)
    else:
        for sx in (0, 1):
            pts = [P(u, w, h) for poly in (PLATES[sx], PLATES[sx + 2]) for u, w in poly for h in (-.03, .035)]
            b.at(sx).hull(pts, glow=0.)
    # the violet light under the plates: it shows in the gaps and round the rim
    b.at(2).hull([P(u, w, h) for u in (-.175, .175) for w in (-.175, .14) for h in (-.055, .0 if near else -.01)], glow=1., hot=True)
    if near: b.at(2).crystal(P(-.004, -.02, -.01), N, .10, .022, 4, .6, 1.2, glow=1., hot=True)
    # the broken wrist
    b.at(2).rock(P(0, -.25, -.012), (.11, .07, .09), 8 if near else 6, glow=0.)
    if near:
        b.spike(P(-.045, -.29, .0), -F + N * .5 - np.array([.3, 0, 0]), .15, .03, 3, False)
        b.spike(P(.05, -.28, .01), -F + N * .2 + np.array([.4, 0, 0]), .11, .026, 3, False)
    # four fingers of void crystal: three dark knuckles each, the tip on the ground
    n = 5 if near else 3
    for i, (u, yaw, reach, moment) in enumerate(FINGERS):
        a = math.radians(yaw); d = np.array([math.sin(a), 0, math.cos(a)]); k0 = O + np.array([u, 0, 0]) + F * .15
        k1 = k0 + d * reach * .45 + up * .07; k2 = k0 + d * reach * .85 - up * .24; tip = k0 + d * reach; tip[1] = 0.
        b.at(3 + i); b.limb(LIMB, [k0, k1, k2, tip], moment, -1 if u < 0 else 1, .25)
        b.tube([k0, k1, k2], [.072, .064, .05], n, .7, near, False, glow=.9)
        b.tube([k2, tip], [.054, 0.], n, .7, True, False, glow=1.)
        if near:
            b.rock(k1 + up * .012, (.085, .07, .085), 6, glow=0.); b.rock(k2, (.066, .058, .066), 6, glow=0.); b.rock(k0 + up * .01, (.08, .06, .08), 6, glow=0.)
    # the thumb: over the back like the tail of a scorpion, its point looks forward and down
    s0 = P(.16, -.10, .0); s1 = s0 + np.array([.13, .20, -.08]); s2 = s1 + np.array([-.02, .24, .02]); s3 = s2 + np.array([-.10, .12, .17]); tip = s3 + np.array([-.06, -.17, .18])
    b.at(7); b.limb(JAW, [s0, s1, s2, s3, tip], 0., 2, .2)
    b.tube([s0, s1, s2, s3], [.085, .075, .062, .05], n, .7, near, False, glow=.9)
    b.tube([s3, tip], [.055, 0.], n, .7, True, False, glow=1.)
    b.rock(s3 + up * .008, (.055, .048, .055), 6 if near else 5, glow=0.)
    if near:
        b.rock(s1, (.066, .058, .066), 6, glow=0.); b.rock(s2, (.058, .05, .058), 6, glow=0.)
    b.body()
    return b


if __name__ == '__main__': bake(2, build, SHARDS)
