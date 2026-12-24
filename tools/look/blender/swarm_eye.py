"""Glass Eye (Glass): a floating pale prism with one iris and loose stones around it. The body stands on y = 0 here;
the game lifts it by SwarmMesh.EyeFloats.
13 shards: 0 top of the prism, 1 bottom, 2 and 3 the middle (left, right), 4 brow, 5 lower lid, 6 back plate,
7 the iris, 8 to 12 the loose stones. (The lower lid became a dark chin stone behind the lower point.)
Run: blender -b --factory-startup -P swarm_eye.py -- <folder for swarm_eye.bytes>"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from swarm_common import *

SHARDS = 13
R = .125; Y0, Y1 = .17, .63; C = (0, .40, 0)


def ring(y, r, n=6):
    return [(r * math.cos(k * 6.2831853 / n), y, r * math.sin(k * 6.2831853 / n)) for k in range(n)]


def build(level):
    b = Body(3, level); near = level == 0; f = R * math.cos(math.pi / 6)
    # the pale prism: six sides, a point above and below; a flat side looks forward
    b.at(0).hull(ring(Y1, R) + (ring(.73, R * .55) if near else []) + [(0, .80, 0)], glow=1.)
    b.at(1).hull(ring(Y0, R) + (ring(.08, R * .5) if near else []) + [(0, 0, 0)], glow=1.)
    for sx in (-1, 1):
        half = [p for y in (Y0, Y1) for p in ring(y, R) if p[0] * sx > 1e-6] + [(0, y, z) for y in (Y0, Y1) for z in (-f, f)]
        b.at(2 if sx < 0 else 3).hull(half, glow=1.)
    # dark stone grown around the middle: a brow, a lower lid and a plate behind
    b.at(4).rock((0, .565, .04), (.155, .05, .125), 10 if near else 5)
    b.at(5).rock((0, .20, -.05), (.125, .07, .10), 9 if near else 5)
    b.at(6).rock((0, .42, -.10), (.14, .22, .065), 10 if near else 5)
    glass = [(6, (0, .50, -.12), (0, .9, -1), .22, .032), (4, (-.10, .57, 0), (-.8, 1, -.3), .15, .026), (4, (.10, .57, 0), (.8, 1, -.3), .15, .026)]
    for i, (sh, p, d, l, r) in enumerate(glass):
        if near: b.at(sh).crystal(p, d, l, r, 5, .72, 1.0)
        elif i == 0: b.at(sh).crystal(p, d, l, r * 1.3, 3, .72, 1.0, cap=False)
    # the iris: a dark disc on the front with a bright pupil, it turns about the middle of the prism
    b.at(7); b.limb(HEAD, [C, (0, .40, f + .05)], 0., 0, 0.)
    disc = [(.078 * math.cos(a), .40 + .088 * math.sin(a), f - .012) for a in [k * 6.2831853 / 6 for k in range(6)]]
    b.hull(disc + ([(.05 * math.cos(a), .40 + .056 * math.sin(a), f + .03) for a in [k * 6.2831853 / 6 + .5 for k in range(6)]] if near else [(0, .40, f + .03)]), glow=0.)
    b.rock((0, .40, f + .03), (.03, .036, .022), 6 if near else 4, glow=1.)
    # loose stones that drift around it
    for i, (deg, y, r, g) in enumerate(((30, .16, .062, 0.), (100, .58, .048, 1.), (172, .27, .072, 0.), (236, .66, .055, 0.), (305, .40, .05, 1.))):
        a = math.radians(deg); c = (.35 * math.sin(a), y, .35 * math.cos(a))
        b.at(8 + i); b.limb(LOOSE, [C, c], deg / 360., 1 if c[0] > 0 else -1, 0.)
        if g > 0: b.tube([(c[0], c[1] - r * 1.6, c[2]), (c[0], c[1] - r * .5, c[2]), (c[0], c[1] + r * .6, c[2]), (c[0], c[1] + r * 1.7, c[2])], [0., r * .6, r * .6, 0.], 4 if near else 3, deg, one=True, glow=1.)
        else: b.rock(c, (r, r * .8, r * 1.1), 7 if near else 4, yaw=deg)
    b.body()
    return b


if __name__ == '__main__': bake(3, build, SHARDS)
