"""Glass Eye (Glass): a floating eyeball of clear blue glass, 0.54 m across, with a dark pupil in a pale hot ring on its
front, two half shells of ice as lids with a crest of ice above and icicles below (they give the 0.9 m of height), and
six thin glass lashes that trail behind. The ball stands on y = 0 here by its icicle; the game lifts it by
SwarmMesh.EyeFloats and leaves the shade (part 5) on the ground.
The lids are jaws with side 2 (upper) and -2 (lower): the swarm shader turns such a part about x through the middle of
the ball, open wide as a shot is wound up and shut when the eye is hit. The lashes are limbs with a small weight.
8 shards: 0 the upper half of the ball, 1 the lower half, 2 ring and pupil, 3 the upper lid, 4 the lower lid, 5 the
left lashes, 6 the right lashes, 7 the shade on the ground.
Run: blender -b --factory-startup -P swarm_eye.py -- <folder for swarm_eye.bytes>"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from swarm_common import *

SHARDS = 8
R = .27; RO = .315; C = np.array([0, .45, 0]); LID0, LID1 = 36., 126.


def sph(theta, phi, r):
    """a point round the ball: theta across (degrees to the right), phi up from straight ahead about x"""
    t, p = math.radians(theta), math.radians(phi)
    return C + r * np.array([math.sin(t), math.cos(t) * math.sin(p), math.cos(t) * math.cos(p)])


def ring(r, z, n, turn=0.):
    return [(r * math.cos(k * 6.2831853 / n + turn), C[1] + r * math.sin(k * 6.2831853 / n + turn), z) for k in range(n)]


def build(level):
    b = Body(3, level); near = level == 0
    # the ball of clear glass: two halves with rounded normals
    n = 56 if near else 12; m = 12 if near else 5; pts = []
    for i in range(n):
        y = 1 - 2 * (i + .5) / n; rad = math.sqrt(max(0., 1 - y * y)); a = i * 2.399963
        pts.append(C + R * np.array([math.cos(a) * rad, y, math.sin(a) * rad]))
    eq = [C + R * np.array([math.cos(k * 6.2831853 / m), 0, math.sin(k * 6.2831853 / m)]) for k in range(m)]
    for sg, sh in ((1, 0), (-1, 1)):
        half = [p for p in pts if (p[1] - C[1]) * sg > .03] + eq
        b.at(sh); b._add(hull(half), True, 1., lambda p: p - C)
    b.at(1).spike((0, .215, 0), (0, -1, 0), .215, .05, 4, False)
    # the eye itself: a pale hot ring and a dark pupil, they turn about the middle of the ball
    k = 12 if near else 5
    b.at(2); b.limb(HEAD, [C, C + np.array([0, 0, R + .03])], 0., 0, 0.)
    b.hull(ring(.18, .19, k) + ring(.172, .228, k) + ring(.112, .264, k), glow=1., hot=True)
    b.hull(ring(.108, .25, k, .26) + ring(.09, .292, k, .26) + ([(0, C[1], .3)] if near else []), glow=0.)
    # two half shells of ice as lids, each a cap that turns about x through the middle
    for sg, sh in ((1, 3), (-1, 4)):
        b.at(sh); b.limb(JAW, [C, sph(0, sg * 80, RO)], 0., 2 * sg, 0.)
        ths = (-66, -33, 0, 33, 66) if near else (-66, 0, 66); phs = (LID0, 66, 96, LID1) if near else (LID0, 81, LID1)
        b.hull([sph(t, sg * p, RO) for t in ths for p in phs], glow=.12)
        for t, p, l, r in (((-24, 80, .07, .035), (0, 82, .185, .05), (24, 80, .07, .035)) if near else ((0, 82, .185, .06),)):
            base = sph(t, sg * p, RO - .03); to = unit(base - C) * .6 + np.array([0, sg * 1., -.12])
            want = (.9 - base[1]) if sg > 0 else (base[1] - .012); b.spike(base, to, min(l * 1.6, want / abs(unit(to)[1])) if t == 0 else l, r, 4 if near else 3, False)
    # six thin lashes of glass that trail behind
    for i in range(6):
        if not near and i % 2 == 1: continue
        a = math.radians(30 + i * 60); side = 1 if math.cos(a) > 0 else -1
        base = np.array([.15 * math.cos(a), C[1] + .15 * math.sin(a), -.205]); d = unit((math.cos(a) * .42, math.sin(a) * .42 - .12, -1.)); l = (.62, .5, .68, .55, .66, .48)[i]
        b.at(5 if side < 0 else 6); b.limb(LIMB, [base, base + d * l], i / 6., side, .3, gain=.18)
        if near: b.tube([base, base + d * l * .35, base + d * l * .7, base + d * l], [.024, .032, .022, 0.], 4, a, True, False, .4, True, 1.)
        else: b.tube([base, base + d * l * .45, base + d * l], [.035, .042, 0.], 3, a, True, False, .5, True, 1.)
    b.body()
    b.at(7); b.shade(.42, 8 if near else 6)
    return b


if __name__ == '__main__': bake(3, build, SHARDS)
