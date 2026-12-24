"""Quick pictures of the four swarm bodies, made from the baked .bytes files alone (what the game gets).
Run: blender -b --factory-startup -P swarm_show.py -- <folder of the .bytes> <folder for the pictures>
Pictures: row_day, row_30m, row_black, levels_<kind>, exploded, bent (legs at four moments of the step, then jaw
open), bent_jaws (closed above, open below)."""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from swarm_common import *

args = sys.argv[sys.argv.index('--') + 1:]
KIT, OUT = args[0], args[1]
BODIES = [read(os.path.join(KIT, 'swarm_%s.bytes' % n)) for n in NAMES]
LIFT = [0, 0, 0, FLOATS]
VIEW = (.62, .70, .24)


def figure(x):
    """a plain 1.8 m figure for size"""
    b = Body(0, 0)
    b.rock((0, 1.68, 0), (.10, .12, .11), 12); b.tube([(0, 1.5, 0), (0, 1.58, 0)], [.06, .055], 6)
    b.tube([(0, .92, 0), (0, 1.2, 0), (0, 1.48, 0)], [.15, .15, .2], 6, squash=.6, one=True)
    for sx in (-1, 1):
        b.tube([(sx * .09, .95, 0), (sx * .1, .5, .02), (sx * .1, .06, 0)], [.085, .06, .045], 5); b.rock((sx * .1, .04, .06), (.05, .04, .12), 8)
        b.tube([(sx * .23, 1.45, 0), (sx * .27, 1.15, -.02), (sx * .27, .85, .05)], [.055, .045, .035], 5); b.rock((sx * .27, .78, .06), (.04, .07, .04), 6)
    pos = np.array(b.P).reshape(-1, 3); tone = np.repeat(np.array(b.Tone), 3)[:, None]
    return to_object('figure', pos, np.ones((len(pos), 3)) * (.50 + .12 * tone) * np.array([.9, .86, .8]), (x, 0, 0))


def put(k, level=0, at=(0, 0, 0), pos=None, grey=False):
    D = BODIES[k][level]
    return to_object(NAMES[k], D['pos'] if pos is None else pos, shown(D, grey=grey), (at[0], at[1], at[2] + LIFT[k]))


def big(a, k):
    return np.repeat(np.repeat(a, k, 0), k, 1)


# 1. the row by day with a figure for size
sc, cam = stage(); ground(); figure(-3.0)
for k in range(4): put(k, 0, (-1.75 + k * 1.5, 0, 0))
shoot(sc, cam, os.path.join(OUT, 'row_day.png'), (-.2, 0, .9), VIEW, width=6.4, res=(1900, 760))

# 2. the same from 30 m through a 60 degree lens at 1920 x 1080: the middle cut out, and four times larger beside it
shoot(sc, cam, os.path.join(OUT, '_far.png'), (-.2, 0, .9), (.25, .93, .25), fov=60., distance=30., res=(1920, 1080))
a = load(os.path.join(OUT, '_far.png')); cut = a[540 - 90:540 + 90, 960 - 240:960 + 240]; sheet = np.ones((180 * 4 + 180 + 30, 480 * 4, 4), np.float32); sheet[:, :, :3] = .15
sheet[10:190, 720:1200] = cut; sheet[210:, :] = big(cut, 4); save(sheet, os.path.join(OUT, 'row_30m.png')); os.remove(os.path.join(OUT, '_far.png'))

# 3. black shapes 40 pixels high: from the side, from the front quarter, and from the player's eye (front, above)
cells = []
for d in ((1, 0, .02), VIEW, (.2, .9, .45)):
    row = []
    for k in range(4):
        sc, cam = stage(black=True); sc.display.render_aa = 'FXAA'; put(k, 0, (0, 0, -LIFT[k])); D = BODIES[k][0]; h = TALL[k]
        dv = Vector(d).normalized(); tall = h * math.sqrt(1 - dv.z * dv.z) + (D['pos'][:, 2].max() - D['pos'][:, 2].min()) * abs(dv.z) * (0 if d[2] < .1 else .6)
        shoot(sc, cam, os.path.join(OUT, '_b.png'), (0, (D['pos'][:, 2].max() + D['pos'][:, 2].min()) / 2, h / 2), d, width=96 * tall / 40., res=(96, 64)); row.append(load(os.path.join(OUT, '_b.png')))
    cells.append(np.concatenate(row, 1))
small = np.concatenate(cells, 0); sheet = np.ones((small.shape[0] * 5 + small.shape[0] + 20, small.shape[1] * 5, 4), np.float32)
sheet[10:10 + small.shape[0], :small.shape[1]] = small; sheet[small.shape[0] + 20:, :] = big(small, 5); save(sheet, os.path.join(OUT, 'row_black.png')); os.remove(os.path.join(OUT, '_b.png'))

# 4. each kind near (left) and far (right), from the front quarter and from behind
for k in range(4):
    sc, cam = stage(); D = BODIES[k][0]; w = max(D['pos'][:, 0].max() - D['pos'][:, 0].min(), D['pos'][:, 2].max() - D['pos'][:, 2].min())
    for l in (0, 1): put(k, l, ((l - .5) * w * 1.25, 0, -LIFT[k]))
    for i, d in enumerate((VIEW, (-.7, -.6, .4))): shoot(sc, cam, os.path.join(OUT, '_l%d.png' % i), (0, 0, TALL[k] * .45), d, width=w * 2.9, res=(1500, 700))
    save(np.concatenate([load(os.path.join(OUT, '_l%d.png' % i)) for i in (0, 1)], 0), os.path.join(OUT, 'levels_%s.png' % NAMES[k]))
    for i in (0, 1): os.remove(os.path.join(OUT, '_l%d.png' % i))

# 5. broken along the shards
sc, cam = stage()
for k in range(4): put(k, 0, (-2.55 + k * 1.7, 0, .3 - LIFT[k]), explode(BODIES[k][0], .28))
shoot(sc, cam, os.path.join(OUT, 'exploded.png'), (0, 0, .7), VIEW, width=7.6, res=(1900, 700))

# 6. bent by the channels alone: four moments of the step, then the jaw open (the eye: iris turned, stones a quarter round)
sc, cam = stage()
for k in range(4):
    for c in range(5):
        D = BODIES[k][0]; pos = bend(D, walked=c * .25 * STRIDE[k]) if c < 4 else bend(D, jaw=1., look=.6, orbit=1.57)
        put(k, 0, (0, (c - 2) * 1.75, (3 - k) * 1.25 - LIFT[k]), pos)
shoot(sc, cam, os.path.join(OUT, 'bent.png'), (0, 0, 2.3), (1, -.12, .12), width=9.4, res=(1900, 1060))
# 7. the jaws alone, closed and open: the mite from above, the hound from the side, the grasp from the front
sc, cam = stage()
for k, x in ((0, -1.5), (1, 0.), (2, 1.6)):
    for o in (0, 1): put(k, 0, (0, 0, 0), bend(BODIES[k][0], jaw=float(o))).location = (x, 0, 0) if k != 1 else (0, 0, 0)
    for o in list(sc.objects):
        if o.type == 'MESH': o.hide_render = True
shots = []
for k, d, w in ((0, (0, .25, 1), 1.9), (1, (1, .15, .1), 1.9), (2, (.35, 1, .25), 1.9)):
    objs = [o for o in sc.objects if o.type == 'MESH' and o.name.startswith(NAMES[k])]
    for j, o in enumerate(objs):
        for q in sc.objects:
            if q.type == 'MESH': q.hide_render = q is not o
        shoot(sc, cam, os.path.join(OUT, '_j.png'), (o.location.x, .1 if k != 1 else .0, TALL[k] * .5), d, width=w, res=(630, 420)); shots.append(load(os.path.join(OUT, '_j.png')))
save(np.concatenate([np.concatenate(shots[0::2], 1), np.concatenate(shots[1::2], 1)], 0), os.path.join(OUT, 'bent_jaws.png')); os.remove(os.path.join(OUT, '_j.png'))
print('pictures written to', OUT)
