"""Cinder Mite (Ember): a low wide beetle with a smooth black shell, ember plates grown along its back and a belly that
glows. Six dark legs, two hot mandibles. Only the plates, the belly, the eyes and the mandibles are crystal.
14 shards: 0 the front of the shell, 1 the hind shell, 2 the head and mandibles, 3 the glowing belly, 4 and 5 the
plates of the middle row, 6 and 7 the side plates, 8 to 13 the six legs.
Run: blender -b --factory-startup -P swarm_mite.py -- <folder for swarm_mite.bytes>"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from swarm_common import *

SHARDS = 14


def plate(b, p, d, length, width, thick, fine=True):
    """a flat ember plate that grows out of the shell at p and leans along d"""
    d = unit(d); side = unit(np.cross(d, (0, 1, 0))); nrm = unit(np.cross(side, d)); p = np.array(p, float); pts = []
    outline = ((-.5, 0), (.5, 0), (-.62, .45), (.62, .45), (-.3, .85), (.3, .85), (0, 1.)) if fine else ((-.55, 0), (.55, 0), (0, 1.))
    for u, v in outline:
        for w in (-.5, .5): pts.append(p + side * u * width + d * v * length + nrm * w * thick * (1 - .6 * v))
    b.hull(pts, glow=1.)


def build(level):
    b = Body(0, level); near = level == 0
    # the black shell: two smooth domes
    b.at(0).rock((0, .27, .10), (.19, .12, .18), 16 if near else 7, smooth=True)
    b.at(1).rock((0, .29, -.14), (.23, .15, .23), 20 if near else 8, smooth=True)
    b.at(2).hull([(-.09, .29, .22), (.09, .29, .22), (-.10, .20, .24), (.10, .20, .24), (-.06, .30, .36), (.06, .30, .36), (-.07, .19, .37), (.07, .19, .37), (0, .33, .28)] if near else
                 [(-.09, .29, .22), (.09, .29, .22), (0, .19, .22), (-.07, .26, .37), (.07, .26, .37), (0, .19, .36)], smooth=True)
    # the belly glows under the shell and shows along both flanks
    b.at(3).rock((0, .165, -.05), (.17, .085, .29), 12 if near else 6, glow=1., hot=True)
    if near:
        for sx in (-1, 1): b.at(2).rock((sx * .075, .285, .33), (.022, .022, .022), 4, glow=1., hot=True)
    # ember plates along the back: a row of three that leans back, and one on each flank
    plates = [(4, (0, .34, .12), (0, 1, -.35), .19, .17, .05), (5, (0, .38, -.08), (0, 1, -.55), .29, .23, .06), (5, (0, .36, -.27), (0, .7, -.9), .24, .19, .05),
              (6, (-.14, .33, -.10), (-.6, 1, -.5), .19, .13, .04), (7, (.14, .33, -.10), (.6, 1, -.5), .19, .13, .04)]
    for sh, p, d, l, w, t in plates: b.at(sh); plate(b, p, d, l, w, t, near)
    # six legs: three walk together (left front, right middle, left hind), then the other three
    for i, (z, zk, zf, ph) in enumerate(((.16, .26, .34, 0.), (.02, .03, .04, .5), (-.14, -.24, -.33, 0.))):
        for sx in (-1, 1):
            hip = (sx * .12, .25, z); knee = (sx * .28, .35, zk); foot = (sx * .39, 0, zf)
            b.at(8 + i * 2 + (1 if sx > 0 else 0)); b.limb(LIMB, [hip, knee, foot], ph if sx < 0 else ph + .5, sx, .3)
            b.tube([hip, knee, foot], [.065, .055, 0.], 4 if near else 3, .7, near, False)
    b.body()
    # two mandibles of hot crystal that open sideways
    for sx in (-1, 1):
        b.at(2, 1.); b.limb(JAW, [(sx * .06, .23, .32), (sx * .165, .215, .46), (sx * .04, .195, .58)], 0., sx, .2)
        b.tube([(sx * .06, .23, .32), (sx * .165, .215, .46), (sx * .04, .195, .58)], [.042, .04, 0.], 4 if near else 3, 0., near, False, glow=1.)
    b.body()
    return b


if __name__ == '__main__': bake(0, build, SHARDS)
