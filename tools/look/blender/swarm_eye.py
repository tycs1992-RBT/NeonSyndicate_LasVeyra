"""Glass Eye (Glass): a clear prism of deep ice blue, 0.9 m high, with one dark iris disc in a pale hot rim on its front,
a loose ring of thin blades that circle it, and a soft shade on the ground below. The prism stands on y = 0 here; the
game lifts it by SwarmMesh.EyeFloats and leaves the shade (part 5) on the ground.
12 shards: 0 the top of the prism, 1 the bottom, 2 and 3 the middle (left, right), 4 the shade on the ground, 5 the
iris, 6 to 11 the six loose blades.
Run: blender -b --factory-startup -P swarm_eye.py -- <folder for swarm_eye.bytes>"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from swarm_common import *

SHARDS = 12
R = .19; Y0, Y1 = .22, .68; C = (0, .45, 0)


def ring(y, r, n=6, z=None, turn=0.):
    if z is None: return [(r * math.cos(k * 6.2831853 / n + turn), y, r * math.sin(k * 6.2831853 / n + turn)) for k in range(n)]
    return [(r * math.cos(k * 6.2831853 / n + turn), y + r * math.sin(k * 6.2831853 / n + turn), z) for k in range(n)]


def build(level):
    b = Body(3, level); near = level == 0; f = R * math.cos(math.pi / 6)
    # the clear prism: six sides, a long point above and below; a flat side looks forward
    b.at(0).hull(ring(Y1, R) + (ring(.80, R * .55) if near else []) + [(0, .90, 0)], glow=1.)
    b.at(1).hull(ring(Y0, R) + (ring(.10, R * .55) if near else []) + [(0, 0, 0)], glow=1.)
    for sx in (-1, 1):
        half = [p for y in (Y0, Y1) for p in ring(y, R) if p[0] * sx > 1e-6] + [(0, y, z) for y in (Y0, Y1) for z in (-f, f)]
        b.at(2 if sx < 0 else 3).hull(half, glow=1.)
    # the iris: a dark disc in a pale hot rim on the front face; it turns about the axis of the prism
    n = 10 if near else 6
    b.at(5); b.limb(HEAD, [C, (0, .45, f + .05)], 0., 0, 0.)
    b.hull(ring(.45, .14, n, f - .02) + ring(.45, .14, n, f + .016), glow=1., hot=True)
    b.hull(ring(.45, .10, n, f + .006, .3) + ring(.45, .088, n, f + .04, .3), glow=0.)
    # a loose ring of thin clear blades that circle it
    blades = ((20, .50, .30), (80, .30, .22), (140, .62, .26), (205, .40, .34), (262, .68, .20), (318, .26, .28))
    for i, (deg, y, l) in enumerate(blades):
        if not near and i % 2 == 1: continue
        a = math.radians(deg); c = np.array([.43 * math.sin(a), y, .43 * math.cos(a)]); lean = np.array([math.cos(a), 0, -math.sin(a)]) * .25 * (1 if i % 2 else -1)
        b.at(6 + i); b.limb(LOOSE, [C, tuple(c)], deg / 360., 1 if c[0] > 0 else -1, 0.)
        path = [c + (np.array([0, 1., 0]) + lean) * l * t for t in (-.5, -.12, .2, .5)]
        b.tube(path, [0., .055, .045, 0.], 4 if near else 3, a, squash=.3, one=True, glow=1.)
    b.body()
    b.at(4); b.shade(.42, 8 if near else 6)
    return b


if __name__ == '__main__': bake(3, build, SHARDS)
