"""The Underheart stone kit (runs inside Blender, numpy only): pillars and vault ribs in two families (g = cut Gothic
stone, b = raw basalt and root), door frame, cornice, plinth, niche, crystal vein, hanging lamp, floor border and inlay,
conduit, boss and sign tablet. Written as under_*.bytes with a near and a far level.
Axes while modelling: X along the wall, Y out of the wall into the room, Z up. Every wall part has its back at Y = 0 and
stays within Y <= 0.30 (door parts 0.12). Every face is turned outward by script (solid), never by eye.
Run: blender -b --factory-startup -t 4 -P kit_under.py -- <folder for the .bytes files>"""
import sys, os, math
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import kitlib

def solid(k, V, F, slot, cen=None, smooth=False, free=None):
    """one stone: faces (any polygon, fanned) are turned so that they look away from cen"""
    V = np.asarray(V, float); c = V.mean(0) if cen is None else np.asarray(cen, float); out = []
    for f in F:
        for i in range(1, len(f) - 1):
            t = (f[0], f[i], f[i + 1]); n = np.cross(V[t[1]] - V[t[0]], V[t[2]] - V[t[0]])
            if np.linalg.norm(n) < 1e-11: continue
            out.append(t if n @ (V[list(t)].mean(0) - c) > 0 else (t[0], t[2], t[1]))
    if out: k.add(V, np.array(out), None, smooth, slot, free=free)

def ring(sec, t, axis):
    sec = np.asarray(sec, float); n = len(sec); f = np.full(n, float(t))
    if axis == 'x': return np.stack([f, sec[:, 0], sec[:, 1]], 1)
    if axis == 'y': return np.stack([sec[:, 0], f, sec[:, 1]], 1)
    return np.stack([sec[:, 0], sec[:, 1], f], 1)

def loft(k, sa, a, sb, b, axis, slot, caps='', back=True, cen=None):
    """a stone between two sections with the same corner count; back=False leaves the last side (against the wall) out"""
    n = len(sa); V = np.concatenate([ring(sa, a, axis), ring(sb, b, axis)])
    F = [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n if back else n - 1)]
    if 'a' in caps: F.append(tuple(range(n)))
    if 'b' in caps: F.append(tuple(range(n, 2 * n)))
    solid(k, V, F, slot, cen)

def ext(k, sec, a, b, axis, slot, caps='', back=True, cen=None): loft(k, sec, a, sec, b, axis, slot, caps, back, cen)

def box(k, x0, x1, y0, y1, z0, z1, slot, caps='ab'): ext(k, [(x0, y0), (x0, y1), (x1, y1), (x1, y0)], z0, z1, 'z', slot, caps)

def ngon(cx, cy, r, n, rot=0., sq=1.): return [(cx + r * math.cos(rot + i * 2 * math.pi / n), cy + r * sq * math.sin(rot + i * 2 * math.pi / n)) for i in range(n)]

def shard(k, p, d, r, h, slot='crystal', sides=5):
    """a grown crystal: thin foot, widest at a third, a point. The fourth colour value runs 0.75 (foot) to 1 (tip)."""
    p = np.asarray(p, float); d = np.asarray(d, float); d = d / np.linalg.norm(d)
    u = np.cross(d, [0, 0, 1.] if abs(d[2]) < .9 else [1., 0, 0]); u /= np.linalg.norm(u); w = np.cross(d, u)
    if k.lod: sides = 4
    an = np.arange(sides) * 2 * math.pi / sides + k.rng.random() * 3
    def rg(t, rad): return p + d * h * t + rad * (np.cos(an)[:, None] * u + np.sin(an)[:, None] * w)
    V = np.concatenate([rg(0, r * .6), rg(.34, r), [p + d * h]]); n = sides
    F = [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)] + [(n + i, n + (i + 1) % n, 2 * n) for i in range(n)]
    fr = np.concatenate([np.full(n, .75), np.full(n, .86), [1.]])
    solid(k, V, F, slot, p + d * h * .4, free=fr)

def bar(k, a, b, w, y0, y1, slot):
    """a block from a to b in the wall plane (x, z), w wide, from depth y0 to y1"""
    a = np.asarray(a, float); b = np.asarray(b, float); t = b - a; n = np.array([-t[1], t[0]]); n = n / np.linalg.norm(n) * w * .5
    q = [a - n, a + n, b + n, b - n]; V = [(x, y0, z) for x, z in q] + [(x, y1, z) for x, z in q]
    solid(k, V, [(0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], slot)

# ---------------------------------------------------------------- the Gothic family
P = np.array([(-.5, 0), (-.5, .12), (-.3, .12), (-.22, .24), (-.08, .30), (.08, .30), (.22, .24), (.3, .12), (.5, .12), (.5, 0)])
S = P * .86
P1 = np.array([(-.5, 0), (-.5, .12), (-.2, .28), (.2, .28), (.5, .12), (.5, 0)]); S1 = P1 * .86
def psec(k, big): return (P if big else S) if k.lod == 0 else (P1 if big else S1)
PC = (0, .01)

def g_rib(k):
    sec = [(-.5, .5), (.5, .5), (.5, .2), (.3, .08), (.3, -.2), (.13, -.5), (-.13, -.5), (-.3, -.2), (-.3, .08), (-.5, .2)] if k.lod == 0 else [(-.5, .5), (.5, .5), (.3, -.2), (0, -.5), (-.3, -.2)]
    ext(k, sec, -.5, .5, 'y', 'stone', cen=(0, 0, 0))

def g_base(k):
    R = [(-.5, 0), (-.5, .3), (.5, .3), (.5, 0)]
    ext(k, R, 0, .22, 'z', 'stone', 'b', False, (0, .01, .1))
    loft(k, psec(k, 1), .22, psec(k, 0), .36, 'z', 'stone', '', False, (0, .01, .29))
    ext(k, psec(k, 0), .36, .6, 'z', 'stone', '', False, (0, .01, .48))
    if k.lod == 0: ext(k, P * .94, .42, .5, 'z', 'trim', 'ab', False, (0, .01, .46))

def g_shaft(k):
    for a, b in (((0, .52), (.52, 1)) if k.lod == 0 else ((0, 1),)): ext(k, psec(k, 0), a, b, 'z', 'stone', '', False, (0, .01, (a + b) / 2))

def g_cap(k):
    ext(k, psec(k, 0), 0, .12, 'z', 'stone', '', False, (0, .01, .06))
    if k.lod == 0: ext(k, P * .92, .06, .12, 'z', 'trim', 'ab', False, (0, .01, .09))
    loft(k, psec(k, 0), .12, psec(k, 1), .32, 'z', 'stone', 'a', False, (0, .01, .22))
    ext(k, [(-.56, 0), (-.56, .3), (.56, .3), (.56, 0)], .32, .5, 'z', 'stone', 'ab', False, (0, .01, .41))

# ---------------------------------------------------------------- the basalt and root family
def b_rib(k):
    g = np.random.default_rng(7)
    def hexs(j): return [(.5 * (1 - .14 * g.random()) * math.cos(a) + j * .03, .5 * (1 - .14 * g.random()) * math.sin(a)) for a in np.arange(6) * math.pi / 3]
    a, m, b = hexs(0), hexs(1), hexs(0)
    if k.lod == 0: loft(k, a, -.5, m, 0, 'y', 'stone', cen=(0, -.25, 0)); loft(k, m, 0, b, .5, 'y', 'stone', cen=(0, .25, 0))
    else: loft(k, a, -.5, b, .5, 'y', 'stone', cen=(0, 0, 0))
    for a, b, x0, x1, w in ((-.48, -.2, -.05, .04, .045), (-.2, .08, .04, -.03, .03), (.08, .3, -.03, .06, .05), (.3, .47, .06, .0, .025)): solid(k, [(x0 - w, a, -.44), (x0 + w, a, -.44), (x1 + w * .5, b, -.44), (x1 - w * .5, b, -.44)], [(0, 1, 2, 3)], 'seam', (0, 0, 0))

COLS = ((-.31, .07, .19), (0, .07, .23), (.31, .07, .19))
def b_cols(k, z0, tops, caps):
    g = np.random.default_rng(11)
    for (x, y, r), z1 in zip(COLS, tops):
        if k.lod == 0: ext(k, ngon(x + .02 * g.random(), y, r, 6, g.random()), z0, z1, 'z', 'stone', caps, True, (x, y, (z0 + z1) / 2))
    if k.lod: ext(k, [(-.5, 0), (-.45, .2), (0, .30), (.45, .2), (.5, 0)], z0, max(tops), 'z', 'stone', caps, False, (0, .01, (z0 + max(tops)) / 2))

def b_shaft(k): b_cols(k, 0, (1, 1, 1), '')
def b_base(k):
    b_cols(k, 0, (.6, .6, .6), '')
    if k.lod == 0:
        ext(k, ngon(-.43, .15, .11, 6, .4), 0, .3, 'z', 'stone', 'b'); ext(k, ngon(.42, .17, .12, 6, .9), 0, .44, 'z', 'stone', 'b'); ext(k, ngon(.02, .2, .1, 6, .2), 0, .2, 'z', 'trim', 'b')
def b_cap(k):
    b_cols(k, 0, (.34, .5, .43), 'b')
    if k.lod == 0: ext(k, ngon(-.2, .19, .1, 6, .5), .05, .47, 'z', 'trim', 'b'); ext(k, ngon(.2, .2, .09, 6, .1), .1, .5, 'z', 'stone', 'b')

# ---------------------------------------------------------------- shared wall parts
def plinth(k):
    sec = [(0, 0), (.10, 0), (.10, .30), (.06, .40), (0, .40)]
    for a, b in ((-1, -.12), (-.12, 1)): ext(k, sec, a, b, 'x', 'stone', '', False, ((a + b) / 2, .01, .2))

def cornice(k):
    sec = [(0, 0), (.06, 0), (.13, .10), (.22, .14), (.22, .25), (0, .25)]
    for a, b in ((-1, .2), (.2, 1)): ext(k, sec, a, b, 'x', 'stone', '', False, ((a + b) / 2, .01, .12))
    if k.lod == 0:
        for x in (-.75, -.25, .25, .75): box(k, x - .09, x + .09, 0, .08, -.05, 0, 'trim', 'a')

def jamb(k):
    sec = [(-.18, 0), (-.18, .08), (-.12, .12), (.12, .12), (.18, .08), (.18, 0)]
    for a, b in (((0, .55), (.55, 1)) if k.lod == 0 else ((0, 1),)): ext(k, sec, a, b, 'z', 'stone', '', False, (0, .01, (a + b) / 2))

def lintel(k):
    sec = [(0, 0), (.10, 0), (.10, .36), (.12, .40), (.12, .5), (0, .5)]
    for a, b in ((-.5, 0), (0, .5)): ext(k, sec, a, b, 'x', 'stone', '', False, ((a + b) / 2, .01, .25))

def key(k):
    ext(k, [(-.16, 0), (.16, 0), (.28, .72), (-.28, .72)], 0, .12, 'y', 'trim', 'b', True, (0, .02, .36))
    shard(k, (0, .07, .12), (0, 0, 1), .05, .5); shard(k, (-.07, .07, .16), (-.3, 0, 1), .035, .3); shard(k, (.07, .07, .16), (.3, 0, 1), .035, .3)

def niche(k):
    box(k, -.65, .65, 0, .18, 0, .12, 'stone', 'b')
    for x in (-.55, .55): ext(k, ngon(x, .09, .07, 6 if k.lod == 0 else 4), .12, 1.5, 'z', 'stone', '', True, (x, .09, .8))
    m = math.radians(62); pts = [(.55 - .55 * (1 - math.cos(a)) / (1 - math.cos(m)), 1.5 + .75 * math.sin(a) / math.sin(m)) for a in np.linspace(0, m, 5 if k.lod == 0 else 3)]
    for sgn in (-1, 1):
        for a, b in zip(pts[:-1], pts[1:]): bar(k, (a[0] * sgn, a[1]), (b[0] * sgn, b[1]), .15, 0, .16, 'stone')
    solid(k, [(x, .012, z) for x, z in ((-.5, .12), (.5, .12), (.5, 1.5), (.3, 1.95), (0, 2.2), (-.3, 1.95), (-.5, 1.5))], [(0, 1, 2, 3, 4, 5, 6)], 'back', (0, -1, 1))
    for x, dx, h, r in ((-.2, -.15, .55, .06), (0, .03, .82, .075), (.2, .18, .5, .055)): shard(k, (x, .09, .12), (dx, .03, 1), r, h, 'gem')
    for x, h in ((-.33, .22), (.04, .34), (.31, .18)):
        box(k, x - .028, x + .028, .08, .136, .12, .12 + h, 'wax', 'b')
        z = .12 + h; V = [(x, .108, z)] + [(x + .024 * math.cos(a), .108 + .024 * math.sin(a), z + .04) for a in np.arange(4) * math.pi / 2] + [(x + .008, .108, z + .13)]
        solid(k, V, [(0, 1, 2), (0, 2, 3), (0, 3, 4), (0, 4, 1), (5, 1, 2), (5, 2, 3), (5, 3, 4), (5, 4, 1)], 'flame', (x, .108, z + .05))
    for x in (-.36, -.18, 0, .18, .36): box(k, x - .015, x + .015, .13, .16, .12, 1.0, 'grate', 'b')
    for z in (.4, .92): box(k, -.46, .46, .125, .15, z - .015, z + .015, 'grate')
    for x, h, w in ((-.3, .55, .2), (-.08, .85, .24), (.14, .62, .2), (.33, .45, .16)):
        V = [(x - w / 2, .03, .12), (x + w / 2, .03, .12), (x, .09, .12), (x + w * .15, .05, .12 + h)]
        solid(k, V, [(0, 1, 3), (1, 2, 3), (2, 0, 3)], 'fire', (x, .05, .12 + h * .3))

def vein(k):
    pts = np.array([(0, 0), (.08, .35), (-.06, .75), (.12, 1.15), (.02, 1.6), (.2, 2.0), (.1, 2.45), (.28, 2.9)]); g = np.random.default_rng(5)
    for a, b in zip(pts[:-1], pts[1:]):
        t = b - a; n = np.array([-t[1], t[0]]) / np.linalg.norm(t)
        for w, y, slot, fr in ((.075, .006, 'back', None), (.022, .011, 'crystal', np.ones(4))):
            q = [a - n * w, a + n * w, b + n * w, b - n * w]; solid(k, [(x, y, z) for x, z in q], [(0, 1, 2, 3)], slot, (a[0], -1, a[1]), free=fr)
    for i, (x, z) in enumerate(pts[1:]):
        deep = z > 1.25
        for j in range(3 if k.lod == 0 else 2):
            # A knot of short crystals at every bend, each its own way (two in a row on alternate sides read as leaves).
            a = g.random() * 2 * math.pi; out = .75 + .5 * g.random(); d = (math.cos(a) * .6, out, math.sin(a) * .6 + .25)
            h = (.24 if deep else .125) * (.75 + .25 * g.random())
            shard(k, (x + .05 * math.cos(a), .015, z + .05 * math.sin(a)), d, .032 + .02 * g.random(), h)

def border(k):
    for a, b in ((-1, -.38), (-.36, .30), (.32, 1)): box(k, a, b, .10, .60, 0, .035, 'stone', 'b')
    for a, b in ((-.95, -.5), (-.42, .2), (.3, .52), (.62, .96)): box(k, a, b, .615, .65, 0, .018, 'edge', 'b')

def line(k):
    for y in (-.35, .27): box(k, -1, 1, y, y + .08, 0, .03, 'stone', 'b')
    for x in (-.5, .5): ext(k, [(x - .42, 0), (x, -.22), (x + .42, 0), (x, .22)], 0, .034, 'z', 'trim', 'b', True, (x, 0, 0))

def lamp(k):
    solid(k, [(-.17, -.17, .25), (.17, -.17, .25), (.17, .17, .25), (-.17, .17, .25), (0, 0, .42)], [(0, 1, 4), (1, 2, 4), (2, 3, 4), (3, 0, 4), (0, 1, 2, 3)], 'iron', (0, 0, .3))
    for sx in (-1, 1):
        for sy in (-1, 1):
            a = np.array((sx * .15, sy * .15, .25)); b = np.array((sx * .11, sy * .11, -.25)); w = .014
            V = [a + (i, j, 0) for i in (-w, w) for j in (-w, w)] + [b + (i, j, 0) for i in (-w, w) for j in (-w, w)]
            solid(k, V, [(0, 1, 3, 2), (4, 5, 7, 6), (0, 1, 5, 4), (1, 3, 7, 5), (3, 2, 6, 7), (2, 0, 4, 6)], 'iron')
    box(k, -.13, .13, -.13, .13, -.28, -.25, 'iron')
    solid(k, [(-.05, -.05, -.28), (.05, -.05, -.28), (.05, .05, -.28), (-.05, .05, -.28), (0, 0, -.45)], [(0, 1, 4), (1, 2, 4), (2, 3, 4), (3, 0, 4)], 'iron', (0, 0, -.3))
    shard(k, (0, 0, -.24), (0, 0, 1), .095, .47); shard(k, (.04, .02, -.24), (.35, .1, 1), .05, .3); shard(k, (-.04, -.03, -.24), (-.3, -.2, 1), .05, .26)
    loft(k, ngon(0, 0, .13, 4, math.pi / 4), -.24, ngon(0, 0, .17, 4, math.pi / 4), .24, 'z', 'lantern', 'ab', True, (0, 0, 0))

def chain(k):
    ext(k, ngon(0, 0, .012, 4), 0, 1, 'z', 'iron', '', True, (0, 0, .5))
    if k.lod == 0:
        for z in (.2, .5, .8): shard(k, (0, 0, z - .05), (0, 0, 1), .035, .1, 'iron', 4)

def conduit(k):
    ext(k, ngon(.13, 0, .045, 6), -1, 1, 'x', 'glow', '', True, (0, .13, 0))
    for x in (-.6, .6):
        box(k, x - .03, x + .03, 0, .13, -.07, .07, 'iron'); ext(k, ngon(.13, 0, .065, 6), x - .05, x + .05, 'x', 'iron', 'ab', True, (x, .13, 0))

def boss(k):
    n = 8 if k.lod == 0 else 5
    loft(k, ngon(0, 0, .42, n), 0, ngon(0, 0, .30, n), -.25, 'z', 'stone', '', True, (0, 0, -.12)); loft(k, ngon(0, 0, .30, n), -.25, ngon(0, 0, .12, n), -.5, 'z', 'trim', 'b', True, (0, 0, -.37))
    shard(k, (0, 0, -.45), (0, 0, -1), .1, .45)

def sign(k):
    solid(k, [(-.46, 0, -.42), (.46, 0, -.42), (.46, 0, .42), (-.46, 0, .42)], [(0, 1, 2, 3)], 'back', (0, -1, 0))
    for z0, z1 in ((-.5, -.42), (.42, .5)): box(k, -.5, .5, -.06, .07, z0, z1, 'stone')
    for x0, x1 in ((-.5, -.46), (.46, .5)): box(k, x0, x1, -.06, .07, -.42, .42, 'stone', '')

PARTS = {'under_g_rib': g_rib, 'under_g_base': g_base, 'under_g_shaft': g_shaft, 'under_g_cap': g_cap, 'under_b_rib': b_rib, 'under_b_base': b_base, 'under_b_shaft': b_shaft, 'under_b_cap': b_cap,
         'under_plinth': plinth, 'under_cornice': cornice, 'under_jamb': jamb, 'under_lintel': lintel, 'under_key': key, 'under_niche': niche, 'under_vein': vein, 'under_border': border, 'under_line': line,
         'under_lamp': lamp, 'under_chain': chain, 'under_conduit': conduit, 'under_boss': boss, 'under_sign': sign}
# How far a wall part may stand out below 2.6 m (the tallest scale the plan uses is counted in).
DEPTH = {'under_jamb': .12, 'under_lintel': .12, 'under_key': .12, 'under_plinth': .30, 'under_cornice': .30, 'under_g_base': .30, 'under_g_shaft': .30, 'under_g_cap': .30, 'under_b_base': .30, 'under_b_shaft': .30, 'under_b_cap': .30, 'under_conduit': .30}

if __name__ == '__main__':
    out = sys.argv[sys.argv.index('--') + 1]
    for i, (name, fn) in enumerate(PARTS.items()):
        res = kitlib.make(name, fn, out, seed=40 + i, lods=2, ground=name in ('under_g_base', 'under_b_base', 'under_plinth'))
        V = res[0][0]
        if name in DEPTH: assert V[:, 1].max() <= DEPTH[name] + 1e-6, (name, V[:, 1].max())
        if name == 'under_niche': assert V[:, 1].max() * 1.5 <= .30, V[:, 1].max()
        if name == 'under_vein': low = V[V[:, 2] < 2.6 / 2.2]; assert low[:, 1].max() * 2.2 <= .30, low[:, 1].max()
    print('DONE', len(PARTS), flush=True)
