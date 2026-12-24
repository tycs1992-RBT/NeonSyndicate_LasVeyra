"""Quick pictures of the four swarm bodies from the baked files, moved by their channels alone the way the shader moves
them. These are Blender previews with flat stand-in colours, not pictures of the game: they show shape, size, which
faces are crystal and the staging of the throw and the chain, never the light of the game.
Panels: the four kinds in a row at 12 m and at 30 m by day and by night (the 30 m row through a long lens, 2.5 times
larger than the game shows it, so its shapes can be judged), a sweep that throws eight mites, a chain
through eight hounds.
Run: blender -b --factory-startup -P swarm_show.py -- <folder for the panels (png)> [folder of the .bytes]"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from swarm_common import *

args = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
OUT = args[0] if args else os.path.join(os.path.dirname(os.path.abspath(__file__)), 'out')
KIT = args[1] if len(args) > 1 else os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', '..', 'Assets', 'NeonSyndicate', 'Resources', 'Look', 'Kit')
DARK = [(.13, .11, .11), (.10, .12, .13), (.10, .09, .13), (.10, .14, .20)]
STONE = [(.78, .34, .16), (.26, .72, .70), (.50, .30, .72), (.20, .44, .74)]
LIT = [(1., .62, .20), (.62, 1., .95), (.82, .52, 1.), (.72, .95, 1.)]
GLOW = [(.75, .25, .05), (.15, .65, .60), (.42, .16, .75), (.06, .30, .70)]
GROUND = [(.42, .40, .36), (.05, .055, .07)]


def colours(D, night):
    k = D['kind']; g = D['col'][:, 0:1]; ao = D['col'][:, 1:2]; tone = D['col'][:, 2:3]; hot = (tone > .95) * g; part = np.round(D['uv2'][:, 1])
    if night: c = (np.array([.035, .035, .045]) * (1 - g) + np.array(GLOW[k]) * (.65 + .35 * ao) * g)
    else: c = np.array(DARK[k]) * (.7 + .5 * tone) * (.45 + .55 * ao) * (1 - g) + np.array(STONE[k]) * (.62 + .45 * tone) * (.6 + .4 * ao) * g
    c = c * (1 - hot) + np.array(LIT[k]) * hot
    c[part == SHADE] = np.array(GROUND[1 if night else 0]) * (1. if night else .45)
    return np.clip(c, 0, 1)


def posed(D, walked=0., jaw=0., look=0., orbit=0.):
    """the body in a moment of its walk; the floating kind is lifted, its shade stays on the ground"""
    p = bend(D, walked, jaw, look, orbit)
    if D['kind'] == 3: p[np.round(D['uv2'][:, 1]) != SHADE, 1] += FLOATS
    return p


def yawed(p, deg):
    a = math.radians(deg); c, s = math.cos(a), math.sin(a); q = p.copy(); q[:, 0] = p[:, 0] * c + p[:, 2] * s; q[:, 2] = -p[:, 0] * s + p[:, 2] * c; return q


def tumbled(p, mid, a):
    c, s = math.cos(a), math.sin(a); q = p - mid; r = q.copy(); r[:, 1] = q[:, 1] * c - q[:, 2] * s; r[:, 2] = q[:, 1] * s + q[:, 2] * c; return r + mid


def solid(points, colour):
    b = Body(0, 0); b.hull(points); p = np.array(b.P).reshape(-1, 3); return p, np.tile(np.array(colour, float), (len(p), 1))


def ribbon(path, eye, width, colour, shift=0.):
    """a flat band along a path that looks at the eye, both sides drawn"""
    tris = []
    for i in range(len(path) - 1):
        p, q = np.array(path[i], float), np.array(path[i + 1], float); to = unit(np.array(eye, float) - (p + q) / 2); s = unit(np.cross(q - p, to)) * width / 2; o = to * shift
        a, b, c, d = p - s + o, p + s + o, q + s + o, q - s + o; tris += [a, b, c, a, c, d, a, c, b, a, d, c]
    p = np.array(tris); return p, np.tile(np.array(colour, float), (len(p), 1))


def put(name, parts):
    pos = np.concatenate([p for p, c in parts]); col = np.concatenate([c for p, c in parts]); return to_object(name, pos, col)


def scene(night):
    sc, cam = stage()
    if night: sc.display.shading.light = 'FLAT'; sc.display.shading.show_shadows = False; sc.world.color = (.012, .015, .028)
    ground(80., GROUND[1 if night else 0]); return sc, cam


def row(bodies, far, night, path):
    sc, cam = scene(night); parts = []
    for k in range(4):
        D = bodies[k][1 if far >= 18 else 0]; p = yawed(posed(D, .3 * STRIDE[k] + .2 * k, .3, .1, .6), 18 * (k - 1.5)) + np.array([(k - 1.5) * 2.1, 0, 0]); parts.append((p, colours(D, night)))
    put('row', parts); shoot(sc, cam, path, (0, 0, .8), (0, 1, .16), fov=40. if far < 18 else 16., distance=far, res=(1600, 900))


def sweep(bodies, path):
    """the moment after a wide sweep: eight mites thrown away from the blow, each a little later in its flight"""
    sc, cam = scene(False); D = bodies[0][0]; rr = random.Random(5); parts = [solid([(x, y, z) for x in (-.22, .22) for z in (-.15, .15) for y in (0, 1.8)], (.25, .25, .28))]
    ring = [(2.3 * math.sin(math.radians(a)), .02, 2.3 * math.cos(math.radians(a))) for a in range(-80, 81, 10)]
    parts.append(ribbon(ring, (0, 50, 0), .10, (.95, .95, .9)))
    for i in range(8):
        deg = -70 + i * 20; a = math.radians(deg); r = rr.random(); t = .07 + .036 * i; v = 6. + 3. * r; way = np.array([math.sin(a), 0, math.cos(a)])
        mid = np.array([0, TALL[0] * .45, 0])
        p = explode(D, .55) if i == 7 else bend(D, .2 * i, .2)
        if i != 7: p = tumbled(p, mid, -(t / .35) * 5. * (.6 + .8 * r))
        lift = math.sin(math.pi * min(t / .35, 1.)) * .55 if i != 7 else .1
        p = yawed(p, deg + 180) + way * (2.3 + v * min(t, .35)) + np.array([0, lift, 0]); parts.append((p, colours(D, False)))
        parts.append(ribbon([way * 2.3 + np.array([0, .02, 0]), way * (2.3 + v * min(t, .35)) + np.array([0, .02, 0])], (0, 50, 0), .05, (.30, .28, .25)))
    put('sweep', parts); shoot(sc, cam, path, (0, 2.2, .6), (.25, 1, .62), fov=40., distance=11.5, res=(1600, 900))


def chain(bodies, path):
    """one chain through eight hounds: a thick teal bolt with a bright core and a burst on every body it reaches"""
    sc, cam = scene(False); D = bodies[1][0]; rr = random.Random(11); d = unit((0, .35, 1)); eye = np.array([0, .9, 0]) + d * 15.; parts = []; mids = []
    for i in range(8):
        at = np.array([(i - 3.5) * 1.9, 0, (.8 if i % 2 else -.8) + rr.uniform(-.3, .3)]); p = yawed(posed(D, .25 * i, .4), rr.uniform(-40, 40)) + at; parts.append((p, colours(D, False))); mids.append(at + np.array([0, .75, 0]))
    pts = [np.array([-10.5, 1.2, 1.5])] + mids
    for i in range(len(pts) - 1):
        a, b = pts[i], pts[i + 1]; side = unit(np.cross(b - a, (0, 1, 0))); hop = []
        for k in range(8):
            t = k / 7.; bow = math.sin(t * math.pi); hop.append(a + (b - a) * t + side * ((.22 if k % 2 == 0 else -.22) * bow) + np.array([0, rr.uniform(-.14, .14) * bow, 0]))
        parts.append(ribbon(hop, eye, .30, (.03, .22, .24), -.03)); parts.append(ribbon(hop, eye, .22, (.10, .80, .74))); parts.append(ribbon(hop, eye, .07, (.88, 1., .98), .03))
        to = unit(eye - b); u = unit(np.cross(to, (0, 1, 0))); w = np.cross(u, to)
        loop = [b + (u * math.cos(j * .6283) + w * math.sin(j * .6283)) * .34 for j in range(11)]; parts.append(ribbon(loop, eye, .07, (.62, 1., .95), .05))
        for j in range(5):
            ang = rr.uniform(0, 6.28); o = b + (u * math.cos(ang) + w * math.sin(ang)) * .5; parts.append(ribbon([o, o + (o - b) * .35], eye, .06, (.10, .80, .74), .05))
    put('chain', parts); shoot(sc, cam, path, (0, 0, .9), (0, 1, .35), fov=40., distance=15., res=(1600, 900))


if __name__ == '__main__':
    bodies = [read(os.path.join(KIT, 'swarm_%s.bytes' % NAMES[k])) for k in range(4)]; os.makedirs(OUT, exist_ok=True)
    for far in (12., 30.):
        for night in (False, True): row(bodies, far, night, os.path.join(OUT, 'row_%dm_%s.png' % (far, 'night' if night else 'day')))
    sweep(bodies, os.path.join(OUT, 'sweep.png')); chain(bodies, os.path.join(OUT, 'chain.png'))
