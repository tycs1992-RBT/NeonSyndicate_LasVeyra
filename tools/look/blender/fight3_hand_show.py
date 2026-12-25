"""Proof pictures of the new Grasp: near from the front, three quarters and above, and the far body at 12 m.
Run: blender -b --factory-startup -P fight3_hand_show.py -- <swarm_grasp.bytes> <folder for the panels>"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from swarm_common import *
A = sys.argv[sys.argv.index('--') + 1:]; L = read(A[0]); OUT = A[1]
for name, lvl, walked, d, kw in (('front', 0, 0., (0, 1, .16), dict(width=1.5)), ('quarter', 0, .3, (.75, 1, .6), dict(width=1.5)), ('top', 0, 0., (0, .001, 1), dict(width=1.5)),
                                 ('side', 0, 0., (1, .05, .12), dict(width=1.5)), ('far12', 1, .3, (.55, 1, .5), dict(fov=24., distance=12.)), ('near12', 0, .3, (.55, 1, .5), dict(fov=24., distance=12.))):
    sc, cam = stage(); ground(); D = L[lvl]
    try: pos = bend(D, walked) if walked else D['pos']
    except Exception as ex: print('bend failed', ex); pos = D['pos']
    to_object('hand', pos, shown(D))
    shoot(sc, cam, os.path.join(OUT, 'hand_%s.png' % name), (0, .08, .42), d, res=(640, 480), **kw)
