"""Cinder Mite (Ember): a knee high six legged shard bug with a cracked red crystal back, a glowing belly and two
mandibles. 14 shards: 0 chest, 1 hind body, 2 head with mandibles, 3 belly, 4 to 7 back crystals, 8 to 13 legs.
Run: blender -b --factory-startup -P swarm_mite.py -- <folder for swarm_mite.bytes>"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from swarm_common import *

SHARDS = 14


def build(level):
    b = Body(0, level); near = level == 0
    if near:
        b.at(0).rock((0, .27, .10), (.18, .12, .17), 12)
        b.at(1).rock((0, .29, -.14), (.22, .15, .22), 14)
    else:
        b.at(0).rock((0, .27, .08), (.18, .12, .18), 7)
        b.at(1).rock((0, .29, -.14), (.22, .15, .22), 8)
    b.at(2).hull([(-.09, .29, .22), (.09, .29, .22), (-.10, .20, .24), (.10, .20, .24), (-.06, .30, .36), (.06, .30, .36), (-.07, .19, .37), (.07, .19, .37), (0, .33, .28)] if near else
                 [(-.09, .29, .22), (.09, .29, .22), (0, .19, .22), (-.07, .26, .37), (.07, .26, .37), (0, .19, .36)])
    b.at(3).rock((0, .16, -.04), (.13, .075, .27), 10 if near else 6, glow=1.)
    if near:
        for sx in (-1, 1): b.at(2).rock((sx * .075, .285, .33), (.022, .022, .022), 4, glow=1.)
    # the cracked back: fat ember stones that lean back, the tallest gives the height
    back = [(4, (0, .33, .08), (0, 1, -.22), .25, .075), (4, (.085, .32, .15), (.4, 1, .15), .15, .05), (4, (-.085, .32, .15), (-.4, 1, .15), .15, .05),
            (5, (0, .36, -.12), (0, 1, -.45), .31, .09), (5, (0, .36, -.29), (0, .75, -.85), .22, .07),
            (6, (-.12, .33, -.07), (-.65, 1, -.3), .20, .062), (6, (-.13, .32, -.24), (-.7, .8, -.75), .18, .055),
            (7, (.12, .33, -.07), (.65, 1, -.3), .20, .062), (7, (.13, .32, -.24), (.7, .8, -.75), .18, .055)]
    if near:
        for sh, p, d, l, r in back: b.at(sh).crystal(p, d, l, r, 5, .55, 1.25)
        for sx in (-1, 1): b.at(1).spike((sx * .17, .30, -.30), (sx, .5, -.6), .10, .035, 3, False)
    else:
        for i in (0, 3, 4, 5, 7): sh, p, d, l, r = back[i]; b.at(sh).crystal(p, d, l * 1.05, r * 1.25, 3, .55, 1.2, cap=False)
    # six legs: three walk together (left front, right middle, left hind), then the other three
    for i, (z, zk, zf, ph) in enumerate(((.16, .26, .34, 0.), (.02, .03, .04, .5), (-.14, -.24, -.33, 0.))):
        for sx in (-1, 1):
            hip = (sx * .12, .25, z); knee = (sx * .28, .35, zk); foot = (sx * .39, 0, zf)
            b.at(8 + i * 2 + (1 if sx > 0 else 0)); b.limb(LIMB, [hip, knee, foot], ph if sx < 0 else ph + .5, sx, .3)
            b.tube([hip, knee, foot], [.065, .055, 0.], 4 if near else 3, .7, near, False)
            if near: b.spike(knee, (sx * .5, 1, 0), .085, .032, 3, False)
    b.body()
    # two mandibles of hot crystal that open sideways
    for sx in (-1, 1):
        b.at(2, 1.); b.limb(JAW, [(sx * .06, .23, .32), (sx * .165, .215, .46), (sx * .04, .195, .58)], 0., sx, .2)
        b.tube([(sx * .06, .23, .32), (sx * .165, .215, .46), (sx * .04, .195, .58)], [.042, .04, 0.], 4 if near else 3, 0., near, False, glow=1.)
    b.body()
    return b


if __name__ == '__main__': bake(0, build, SHARDS)
