"""Spark Hound (Storm): a lean dark hound with teal crystal antler spikes, a crystal spine, four long legs and a jaw.
14 shards: 0 chest, 1 waist, 2 haunch, 3 neck and skull, 4 jaw, 5 and 6 antlers, 7 and 8 spine crystals, 9 to 12 legs
(front left, front right, hind left, hind right), 13 tail.
Run: blender -b --factory-startup -P swarm_hound.py -- <folder for swarm_hound.bytes>"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from swarm_common import *

SHARDS = 14


def big(points, k=1.25, about=(0, .70, .46)):
    """the skull and the jaw are drawn small and made larger about the end of the neck"""
    return [tuple(np.array(about) + (np.array(p, float) - np.array(about)) * k) for p in points]


def build(level):
    b = Body(1, level); near = level == 0; b.stretch = (1., 1., .84)
    b.at(0).rock((0, .57, .22), (.14, .18, .23), 18 if near else 6, smooth=True)
    b.at(1).rock((0, .61, -.06), (.095, .11, .20), 10 if near else 5, smooth=True)
    b.at(2).rock((0, .58, -.32), (.125, .15, .17), 14 if near else 6, smooth=True)
    # neck and a long skull, carried low and forward
    b.at(3).tube([(0, .62, .36), (0, .71, .50)], [.09, .07], 5 if near else 3, 0., False, False, smooth=True)
    b.hull(big([(-.07, .77, .46), (.07, .77, .46), (-.07, .66, .46), (.07, .66, .46), (-.065, .775, .57), (.065, .775, .57), (-.075, .665, .58), (.075, .665, .58),
            (-.03, .705, .82), (.03, .705, .82), (-.03, .66, .82), (.03, .66, .82)]) if near else
          
           big([(-.07, .77, .46), (.07, .77, .46), (0, .66, .46), (-.07, .70, .58), (.07, .70, .58), (0, .705, .82), (0, .66, .80)]), smooth=True)
    if near:
        for sx in (-1, 1): b.rock(big([(sx * .066, .735, .60)])[0], (.026, .026, .032), 4, glow=1., hot=True)
    # the jaw hangs under the skull and drops open about its hinge
    b.at(4); b.limb(JAW, big([(0, .65, .50), (0, .625, .80)]), 0., 0, .15)
    b.hull(big([(-.055, .655, .50), (.055, .655, .50), (-.05, .615, .53), (.05, .615, .53), (-.022, .65, .80), (.022, .65, .80), (0, .625, .79)]) if near else
           big([(-.055, .655, .50), (.055, .655, .50), (0, .61, .53), (0, .645, .80)]), smooth=True)
    if near:
        for sx in (-1, 1): b.spike(big([(sx * .03, .645, .72)])[0], (0, 1, .1), .06, .015, 3, False)
    b.body()
    # antlers: a swept beam with tines on each side
    for sx in (-1, 1):
        b.at(5 if sx < 0 else 6, 1.)
        b.tube([(sx * .05, .75, .50), (sx * .17, .88, .42), (sx * .25, 1.02, .20)], [.036, .03, 0.], 4 if near else 3, 0., near, False, glow=1.)
        b.spike((sx * .12, .82, .45), (sx * .45, 1, .55), .19, .026, 3, False)
        if near: b.spike((sx * .19, .91, .36), (sx * .9, .6, -.2), .15, .022, 3, False); b.spike((sx * .07, .78, .48), (sx * .2, .6, 1), .10, .018, 3, False)
    # the crystal spine: splinters that lean back, tallest over the shoulders
    spine = [(7, .30, .70, .20, .04), (7, .20, .715, .27, .045), (7, .09, .70, .22, .04), (8, -.03, .68, .17, .035), (8, -.15, .68, .16, .035), (8, -.27, .69, .20, .04), (8, -.39, .67, .15, .035)]
    for i, (sh, z, y, l, r) in enumerate(spine):
        if not near and i in (3, 6): continue
        if near: b.at(sh).crystal((0, y - .04, z), (0, 1, -.6), l + .04, r, 4, .5, 1.0)
        else: b.at(sh).spike((0, y - .04, z), (0, 1, -.6), l + .05, r * 1.5, 3, False)
        if near and i in (1, 2, 5):
            for sx in (-1, 1): b.spike((sx * .04, y - .04, z - .03), (sx * .7, 1, -.5), l * .6, r * .6, 3, False)
    for sx in (-1, 1):
        if near: b.at(0).crystal((sx * .10, .64, .22), (sx * .9, .8, -.3), .17, .035, 4, .5, 1.0, cap=False)
        else: b.at(0).spike((sx * .10, .64, .22), (sx * .9, .8, -.3), .18, .045, 3, False)
        if near: b.spike((sx * .11, .60, .14), (sx, .5, -.6), .12, .025, 3, False)
    # four long legs in a trot: front left with hind right, front right with hind left
    for sx in (-1, 1):
        hip = (sx * .10, .56, .26); elbow = (sx * .105, .30, .20); wrist = (sx * .105, .11, .27); toe = (sx * .105, 0, .34)
        b.at(9 if sx < 0 else 10); b.limb(LIMB, [hip, elbow, wrist, toe], 0. if sx < 0 else .5, sx, .3); n = 4 if near else 3
        b.tube([hip, elbow], [.075, .052], n, .7, near, False, smooth=True)
        if near: b.tube([elbow, wrist, toe], [.056, .042, .028], n, .7, False, True, smooth=True)
        else: b.tube([elbow, toe], [.056, .03], n, .7, False, False, smooth=True)
        if near: b.spike((sx * .12, .26, .17), (sx * .4, .6, -1), .12, .025, 3, False)
        hip = (sx * .10, .58, -.33); stifle = (sx * .115, .32, -.24); hock = (sx * .115, .16, -.45); toe = (sx * .115, 0, -.37)
        b.at(11 if sx < 0 else 12); b.limb(LIMB, [hip, stifle, hock, toe], .5 if sx < 0 else 0., sx, .3)
        if near: b.tube([hip, stifle, hock, toe], [.088, .055, .038, .026], n, .7, True, True, smooth=True); b.spike((sx * .118, .17, -.46), (0, .7, -1), .13, .024, 3, False)
        else: b.tube([hip, hock, toe], [.088, .042, .026], n, .7, False, False, smooth=True)
    # a thin tail with a crystal barb
    b.at(13); b.limb(LIMB, [(0, .60, -.44), (0, .57, -.66), (0, .68, -.84), (0, .74, -.98)], .25, 0, .3)
    if near: b.tube([(0, .60, -.44), (0, .57, -.66), (0, .68, -.84)], [.036, .024, .014], 3, 0., False, False); b.crystal((0, .67, -.82), (0, .45, -1), .17, .032, 4, .4, 1.0)
    else: b.tube([(0, .60, -.44), (0, .60, -.80)], [.036, .016], 3, 0., False, False); b.spike((0, .60, -.78), (0, .45, -1), .2, .04, 3, False)
    b.body()
    return b


if __name__ == '__main__': bake(1, build, SHARDS)
