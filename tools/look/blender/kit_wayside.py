"""The small things of the pavement (Fable F4, maker wayside): toll stones, spring heads, crier's stands, letter pillars, iron
baskets, oak bins, warding posts, kegs, calling stones, banker's niches, apothecary cabinets, market barrows and the
signal lantern. Read in the game by Core/Look/LookWayside*.cs. Everything is laid out by the numbers below.
blender -b --factory-startup -t 4 -P kit_wayside.py -- <out folder> <picture folder or -> [part ...] [+fast] [=picture ...]
Space while modelling: x right, y to the road (the game's z), z up, metres; the origin is the foot of the old plain shape.
Slots: stone wood iron gild paper wax cloth, crystal (the land's family, alpha 0.75 root to 1 tip), lamp_blue lamp_amber
lamp_violet (lit crystal of a fixed colour), sig0 sig1 sig2 (the three facets of the signal lantern)."""
import sys, os, math
import numpy as np
sys.dont_write_bytecode = True
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import bpy
import kitlib

PI = math.pi
X, Y, Z = np.eye(3)


def rotz(deg):
    a = math.radians(deg); c, s = math.cos(a), math.sin(a); return np.array([[c, s, 0], [-s, c, 0], [0, 0, 1.]])


def rotx(deg):
    a = math.radians(deg); c, s = math.cos(a), math.sin(a); return np.array([[1., 0, 0], [0, c, s], [0, -s, c]])


def roty(deg):
    a = math.radians(deg); c, s = math.cos(a), math.sin(a); return np.array([[c, 0, -s], [0, 1., 0], [s, 0, c]])


def frame(d):
    """Two axes across a direction."""
    d = np.asarray(d, float); d = d / np.linalg.norm(d); a = np.cross(d, Z if abs(d[2]) < .9 else X); a /= np.linalg.norm(a); return a, np.cross(d, a), d


class P:
    """The pieces of one level of one thing. Every piece is a closed shape and is turned so that its faces look outward."""
    def __init__(s, k): s.k = k; s.lod = k.lod; s.near = k.lod == 0

    def n(s, seg): return seg if s.near else max(4, seg // 2)

    def put(s, V, F, slot, smooth=False, alpha=None, occ=None):
        V = np.asarray(V, float); F = np.asarray(F, int)
        if F.shape[1] == 4: F = np.concatenate([F[:, [0, 1, 2]], F[:, [0, 2, 3]]])
        T = V[F] - V.mean(0); e = np.cross(T[:, 1] - T[:, 0], T[:, 2] - T[:, 0]); F = F[np.linalg.norm(e, axis=1) > 1e-10]; T = V[F] - V.mean(0)
        if (np.cross(T[:, 0], T[:, 1]) * T[:, 2]).sum() < 0: F = F[:, ::-1]
        s.k.add(V, F, None, smooth, slot, free=alpha, occ=None if occ is None else np.full(len(V), occ))

    def box(s, c, size, slot, M=None, taper=1., keep=1, lean=(0, 0)):
        """taper: the top against the foot; lean: how far the top is pushed along x and y. A long box gets a cut near each
        end when it is seen close, so that the shade baked where it meets its neighbours stays at the ends. A thin bar is not
        baked at all: its eight corners mostly stick in other pieces and would come out black."""
        if s.lod > keep: return
        h = np.asarray(size, float) / 2; k = int(np.argmax(h)); u, v = [i for i in range(3) if i != k]; e = min(.05, h[k] * .4) / h[k]
        bar = np.sort(h)[1] < .045; st = [-1., -1 + e, 1 - e, 1.] if s.near and h[k] > .22 and not bar else [-1., 1.]; V = []
        for t in st:
            for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1)): q = [0., 0., 0.]; q[k] = t; q[u] = a; q[v] = b; V.append(q)
        V = np.array(V) * h; f = (V[:, 2:] / h[2] + 1) / 2; V[:, :2] *= 1 + (np.asarray(taper, float) - 1) * f; V[:, 0] += lean[0] * f[:, 0]; V[:, 1] += lean[1] * f[:, 0]
        if M is not None: V = V @ M
        n = len(st); F = [(i * 4 + j, i * 4 + (j + 1) % 4, (i + 1) * 4 + (j + 1) % 4, (i + 1) * 4 + j) for i in range(n - 1) for j in range(4)] + [(3, 2, 1, 0), tuple((n - 1) * 4 + j for j in range(4))]
        s.put(V + np.asarray(c, float), F, slot, occ=.8 if bar else None)

    def lathe(s, c, prof, seg, slot, d=Z, smooth=None, keep=1, rot=0., sq=(1., 1.), far=None, alpha=None):
        """A turned shape round the direction d from the point c: prof is (radius, height). sq flattens it across."""
        if s.lod > keep: return
        if not s.near and far is not None: prof = far
        seg = s.n(seg); p = np.asarray(prof, float); a, b, d = frame(d); an = np.arange(seg) * 2 * PI / seg + math.radians(rot)
        ring = np.cos(an)[:, None] * a * sq[0] + np.sin(an)[:, None] * b * sq[1]; c = np.asarray(c, float); m = len(p)
        V = (c + p[:, None, :1] * ring[None] + p[:, None, 1:] * d).reshape(-1, 3)
        F = [(i * seg + j, i * seg + (j + 1) % seg, (i + 1) * seg + (j + 1) % seg, (i + 1) * seg + j) for i in range(m - 1) for j in range(seg)]
        V = np.concatenate([V, [c + d * p[0, 1], c + d * p[-1, 1]]]); k = m * seg; F = np.array(F).reshape(-1, 4); F = np.concatenate([F[:, [0, 1, 2]], F[:, [0, 2, 3]]])
        caps = [(k, (j + 1) % seg, j) for j in range(seg)] + [(k + 1, (m - 1) * seg + j, (m - 1) * seg + (j + 1) % seg) for j in range(seg)]
        al = None if alpha is None else np.concatenate([np.repeat(np.linspace(alpha[0], alpha[1], m), seg), [alpha[0], alpha[1]]])
        s.put(V, np.concatenate([F, np.array(caps)]), slot, seg >= 8 if smooth is None else smooth, al)

    def tube(s, path, r, seg, slot, keep=1, up=None):
        if s.lod > keep: return
        Q = np.asarray(path, float)
        if not s.near and len(Q) > 3: Q = Q[np.unique(np.round(np.linspace(0, len(Q) - 1, (len(Q) + 1) // 2)).astype(int))]
        seg = s.n(seg) if seg > 4 else seg; m = len(Q); R = np.interp(np.linspace(0, 1, m), np.linspace(0, 1, np.size(r)), np.atleast_1d(r).astype(float)); T = np.gradient(Q, axis=0); T /= np.linalg.norm(T, axis=1, keepdims=True)
        u = np.cross(T[0], Z if abs(T[0][2]) < .9 else X) if up is None else np.asarray(up, float); V = []; an = np.arange(seg) * 2 * PI / seg + PI / seg
        for i in range(m):
            u = u - T[i] * (u @ T[i]); u /= np.linalg.norm(u); w = np.cross(T[i], u); V.append(Q[i] + (np.cos(an)[:, None] * u + np.sin(an)[:, None] * w) * R[i])
        V = np.concatenate(V + [Q[:1], Q[-1:]]); k = m * seg
        F = [(i * seg + j, i * seg + (j + 1) % seg, (i + 1) * seg + (j + 1) % seg) for i in range(m - 1) for j in range(seg)] + [(i * seg + j, (i + 1) * seg + (j + 1) % seg, (i + 1) * seg + j) for i in range(m - 1) for j in range(seg)]
        F += [(k, (j + 1) % seg, j) for j in range(seg)] + [(k + 1, (m - 1) * seg + j, (m - 1) * seg + (j + 1) % seg) for j in range(seg)]
        s.put(V, F, slot, seg >= 6)

    def hoop(s, c, rx, rz, r, seg, slot, a=X, b=Z, keep=1, tube=4):
        """A ring of bar in the plane of a and b."""
        if s.lod > keep: return
        seg = s.n(seg); an = np.arange(seg) * 2 * PI / seg; c = np.asarray(c, float); a = np.asarray(a, float); b = np.asarray(b, float); n = np.cross(a, b); V = []; t = np.arange(tube) * 2 * PI / tube + PI / tube
        for q in an:
            o = math.cos(q) * a + math.sin(q) * b; V.append(c + math.cos(q) * a * rx + math.sin(q) * b * rz + (np.cos(t)[:, None] * o + np.sin(t)[:, None] * n) * r)
        V = np.concatenate(V); F = [(i * tube + j, ((i + 1) % seg) * tube + j, ((i + 1) % seg) * tube + (j + 1) % tube, i * tube + (j + 1) % tube) for i in range(seg) for j in range(tube)]
        s.put(V, F, slot, tube >= 6)

    def prism(s, outline, c, t, slot, a=X, b=Z, keep=1):
        """A flat plate: a convex outline in the plane of a and b through c, t thick across it."""
        if s.lod > keep: return
        O = np.asarray(outline, float); a = np.asarray(a, float); b = np.asarray(b, float); n = np.cross(a, b); n /= np.linalg.norm(n); c = np.asarray(c, float); m = len(O)
        Q = c + O[:, :1] * a + O[:, 1:] * b; V = np.concatenate([Q - n * t / 2, Q + n * t / 2])
        F = [(0, i + 1, i) for i in range(1, m - 1)] + [(m, m + i, m + i + 1) for i in range(1, m - 1)]
        for i in range(m): j = (i + 1) % m; F += [(i, j, m + j), (i, m + j, m + i)]
        s.put(V, F, slot)

    def gem(s, c, d, r, h, slot='crystal', sides=6, seed=0, keep=1, belly=.55, foot=.7):
        """A grown crystal from the point c along d: its fourth colour value runs from 0.75 at the root to 1 at the tip."""
        if s.lod > keep: return
        g = np.random.default_rng(seed + 11); sides = sides if s.near else 4; a, b, d = frame(d); an = np.arange(sides) * 2 * PI / sides + g.uniform(0, 6); k = g.uniform(.86, 1.1, sides)[:, None]
        ring = (np.cos(an)[:, None] * a + np.sin(an)[:, None] * b) * k; c = np.asarray(c, float)
        V = np.concatenate([c + ring * r * foot, c + ring * r + d * h * belly, [c, c + d * h]]); n = sides
        F = [(i, (i + 1) % n, n + (i + 1) % n) for i in range(n)] + [(i, n + (i + 1) % n, n + i) for i in range(n)] + [(n + i, n + (i + 1) % n, 2 * n + 1) for i in range(n)] + [(2 * n, (i + 1) % n, i) for i in range(n)]
        s.put(V, F, slot, False, np.concatenate([np.full(n, .75), np.full(n, .75 + .25 * belly), [.75, 1.]]))

    def facet(s, c, w, h, slot, depth=.12):
        """A cut stone that looks along +y: a girdle of six corners, a table in front, a point behind."""
        an = np.arange(6) * PI / 3 + PI / 6; c = np.asarray(c, float); G = np.stack([np.cos(an) * w / 2, np.zeros(6), np.sin(an) * h / 2], 1); T = G * .52 + Y * depth
        V = np.concatenate([c + G, c + T, [c + Y * depth, c - Y * depth * .5]])
        F = [(i, (i + 1) % 6, 6 + (i + 1) % 6) for i in range(6)] + [(i, 6 + (i + 1) % 6, 6 + i) for i in range(6)] + [(6 + i, 6 + (i + 1) % 6, 12) for i in range(6)] + [(13, (i + 1) % 6, i) for i in range(6)]
        s.put(V, F, slot, False, np.concatenate([np.full(6, .8), np.full(6, .95), [1., .75]]))


def arc(c, r, a0, a1, n, a=X, b=Z):
    t = np.radians(np.linspace(a0, a1, n)); return np.asarray(c, float) + np.cos(t)[:, None] * np.asarray(a, float) * r + np.sin(t)[:, None] * np.asarray(b, float) * r


# ---------------------------------------------------------------- the eight breakable things (old sizes in the comments)

def meter_a(p):
    """Toll stone, 0.25 x 1.45 x 0.25: a slim square post with a gabled head, a brass coin mouth and one crystal eye."""
    p.box((0, 0, .04), (.26, .26, .08), 'stone'); p.box((0, 0, .59), (.16, .16, 1.02), 'stone', taper=.82)
    p.box((0, 0, 1.2), (.21, .19, .20), 'stone'); p.lathe((0, 0, 1.30), [(.16, 0), (.02, .12)], 4, 'stone', rot=45, sq=(1, .9), smooth=False)
    p.box((0, .098, 1.19), (.13, .02, .13), 'gild'); p.box((0, .110, 1.19), (.075, .012, .022), 'iron', keep=0)
    p.box((0, 0, 1.09), (.19, .21, .025), 'gild', keep=0); p.box((0, 0, .10), (.20, .20, .03), 'gild', keep=0)
    p.gem((0, .085, 1.31), (0, .55, .83), .034, .13, seed=1)


def meter_b(p):
    """Toll stone: a round column with a brass collar, a domed brass head with its slot and a crystal eye in front."""
    p.lathe((0, 0, 0), [(.13, 0), (.13, .07), (.085, .11), (.075, 1.08), (.095, 1.12)], 8, 'stone', far=[(.12, 0), (.075, .11), (.085, 1.12)])
    p.lathe((0, 0, 1.12), [(.10, 0), (.115, .05), (.115, .16), (.09, .25), (.03, .31)], 8, 'gild', far=[(.11, 0), (.11, .16), (.03, .31)])
    p.lathe((0, 0, .52), [(.088, 0), (.10, .015), (.10, .04), (.088, .055)], 8, 'gild', keep=0)
    p.box((0, .112, 1.25), (.07, .012, .02), 'iron', keep=0)
    p.gem((0, .10, 1.33), (0, .7, .7), .030, .11, seed=2); p.lathe((0, 0, 1.43), [(.03, 0), (.012, .03)], 4, 'gild', keep=0)


def hydrant_a(p):
    """Spring head, 0.4 x 0.85 x 0.4: a brass well head with a hand wheel on an eight sided stone foot, a fish spout with blue
    light deep in its mouth."""
    p.lathe((0, 0, 0), [(.22, 0), (.22, .08), (.17, .13), (.16, .26), (.19, .30)], 8, 'stone', rot=22.5, smooth=False, far=[(.22, 0), (.16, .13), (.19, .30)])
    p.lathe((0, 0, .30), [(.11, 0), (.125, .04), (.10, .10), (.10, .26), (.125, .30), (.07, .36), (.03, .38)], 10, 'gild', far=[(.12, 0), (.10, .26), (.03, .38)])
    p.lathe((0, 0, .66), [(.02, 0), (.02, .10)], 4, 'gild', keep=0); p.hoop((0, 0, .77), .12, .12, .018, 10, 'gild', a=X, b=Y)
    for q in (0, 90): p.box((0, 0, .77), (.23, .022, .022), 'gild', M=rotz(q + 45), keep=0)
    # The fish: it leaps out of the head, arches and opens its mouth downward to the road.
    path = [(0, .08, .50), (0, .17, .56), (0, .25, .55), (0, .30, .47)]
    p.tube(path, [.04, .05, .06, .07], 6, 'gild'); p.lathe((0, .30, .475), [(.07, 0), (.08, -.035), (.055, -.04)], 6, 'gild', d=(0, .3, -1), keep=0)
    p.gem((0, .297, .49), (0, .3, -1), .05, .08, 'lamp_blue', seed=3, foot=.9)
    p.prism([(0, 0), (.10, .02), (.08, .10), (0, .05)], (0, .13, .59), .012, 'gild', a=Y, b=Z, keep=0)
    for sx in (-1, 1): p.prism([(0, 0), (.07, -.03), (.06, .04)], (sx * .05, .20, .52), .01, 'gild', a=(sx * .8, .2, 0), b=Z, keep=0)


def hydrant_b(p):
    """Spring head: a short stone stele with a brass lion mask, water light in its jaws and a small basin under them."""
    p.box((0, -.04, .05), (.40, .30, .10), 'stone'); p.box((0, -.05, .42), (.30, .20, .66), 'stone', taper=.9)
    p.lathe((0, -.05, .75), [(.20, 0), (.03, .10)], 4, 'stone', rot=45, sq=(1, .7), smooth=False)
    p.lathe((0, .055, .50), [(.12, 0), (.12, .02), (.085, .05), (.05, .06)], 8, 'gild', d=Y, far=[(.12, 0), (.05, .06)])
    for sx in (-1, 1): p.prism([(0, 0), (.05, 0), (.045, .06)], (sx * .085, .075, .585), .02, 'gild', a=(sx, 0, 0), b=Z, keep=0)
    p.box((0, .115, .455), (.07, .05, .035), 'gild', keep=0); p.gem((0, .10, .49), (0, 1, -.25), .034, .075, 'lamp_blue', seed=4, foot=.9)
    p.lathe((0, .10, .10), [(.10, 0), (.15, .10), (.13, .10), (.09, .03)], 6, 'stone', sq=(1, .7), smooth=False, keep=0)


def crier_a(p):
    """Crier's stand, 0.5 x 1.1 x 0.45: an oak lectern with a slate that glimmers with glyphs and a rack of rolled broadsheets."""
    for sx in (-1, 1): p.box((sx * .21, -.02, .50), (.05, .34, 1.0), 'wood', taper=(1, .7)); p.box((sx * .21, -.02, .03), (.07, .42, .06), 'wood', keep=0)
    M = rotx(-32); p.box((0, .02, .86), (.48, .30, .035), 'wood', M=M); p.box((0, .034, .88), (.40, .23, .02), 'iron', M=M)
    for i in range(5):
        w = (.30, .22, .32, .18, .26)[i]; p.box(np.array([-.17 + w / 2, -.085 + i * .042, .013]) @ M + (0, .034, .88), (w, .012, .012), 'lamp_amber', M=M, keep=0)
    if not p.near: p.box(np.array([0, 0, .013]) @ M + (0, .034, .88), (.30, .05, .012), 'lamp_amber', M=M)
    p.box((0, -.02, .34), (.40, .26, .03), 'wood'); p.box((0, .11, .40), (.40, .02, .10), 'wood', keep=0)
    for i in range(4): p.lathe((-.15 + i * .10, -.10, .40), [(.033, 0), (.033, .24)], 6, 'paper', d=(0, .93, .36), keep=0)
    for sx in (-1, 1): p.box((sx * .23, .10, .76), (.03, .03, .03), 'gild', M=M, keep=0); p.box((sx * .23, -.12, 1.02), (.03, .03, .03), 'gild', M=M, keep=0)
    p.gem((0, -.14, 1.02), Z, .028, .10, seed=5, keep=0)


def crier_b(p):
    """Crier's stand: a carved post with a brass framed slate hung from an arm and a bin of broadsheets at its foot."""
    p.box((0, 0, .03), (.34, .34, .06), 'wood'); p.box((-.14, 0, .56), (.08, .08, 1.02), 'wood', taper=.85); p.box((.04, 0, 1.03), (.44, .05, .05), 'wood')
    p.box((.06, 0, .76), (.30, .03, .40), 'iron'); p.hoop((.06, 0, .76), .16, .21, .014, 4, 'gild', keep=0)
    for i in range(5):
        w = (.20, .14, .22, .12, .18)[i]
        for sy in (-1, 1): p.box((-.05 + w / 2, sy * .018, .90 - i * .065), (w, .008, .014), 'lamp_amber', keep=0)
    if not p.near: p.box((.06, 0, .80), (.20, .04, .07), 'lamp_amber')
    p.box((.08, 0, .22), (.24, .24, .32), 'wood', taper=1.15, keep=0)
    for i, (x, y) in enumerate(((.03, -.05), (.12, .05), (.13, -.06), (.04, .06))): p.lathe((x, y, .30), [(.03, 0), (.03, .26 + .03 * i)], 6, 'paper', d=(.1 * (i - 1.5), .05, 1), keep=0)
    p.lathe((-.14, 0, 1.07), [(.05, 0), (.03, .03)], 4, 'gild', rot=45, keep=0); p.gem((-.14, 0, 1.08), Z, .026, .09, seed=6, keep=0)


def letter_a(p):
    """Letter pillar, 0.55 x 1.2 x 0.5: a round stone pillar with a domed cap, a brass slot and a wax seal."""
    p.lathe((0, 0, 0), [(.26, 0), (.26, .08), (.215, .12), (.205, .86), (.245, .90), (.245, .95), (.20, 1.04), (.10, 1.13), (.03, 1.16)], 10, 'stone', far=[(.25, 0), (.21, .12), (.24, .92), (.03, 1.16)])
    p.box((0, .20, .72), (.24, .03, .10), 'gild'); p.box((0, .214, .72), (.17, .012, .025), 'iron', keep=0)
    p.lathe((0, .200, .52), [(.055, 0), (.06, .012), (.04, .02)], 8, 'wax', d=Y, keep=0)
    p.lathe((0, 0, 1.15), [(.04, 0), (.05, .025), (.015, .06)], 6, 'gild', keep=0); p.lathe((0, 0, .30), [(.212, 0), (.222, .012), (.222, .035), (.212, .047)], 10, 'gild', keep=0)


def letter_b(p):
    """Letter pillar: a square stone post under a brass roof, corner straps, the slot and a hanging seal."""
    p.box((0, 0, .05), (.50, .46, .10), 'stone'); p.box((0, 0, .52), (.40, .36, .86), 'stone'); p.box((0, 0, .975), (.46, .42, .05), 'stone', keep=0)
    p.lathe((0, 0, 1.0), [(.34, 0), (.06, .17), (.03, .20)], 4, 'gild', rot=45, sq=(1, .92), smooth=False)
    p.box((0, .182, .70), (.25, .02, .11), 'gild'); p.box((0, .194, .70), (.18, .012, .026), 'iron', keep=0)
    p.lathe((.0, .180, .47), [(.05, 0), (.055, .012), (.035, .02)], 8, 'wax', d=Y, keep=0); p.box((0, .184, .56), (.014, .008, .13), 'wax', keep=0)
    for sx in (-1, 1): p.box((sx * .195, .175, .52), (.025, .02, .86), 'gild', keep=0)


def basket_a(p):
    """Iron basket, 0.6 x 1 x 0.6: upright bars and hoops round a dark liner, a domed lid with a brass knob."""
    p.lathe((0, 0, .04), [(.22, 0), (.26, .78)], 10, 'wood', far=[(.25, 0), (.29, .80)])
    for i in range(10):
        a = i * PI / 5; d = np.array([math.cos(a), math.sin(a), 0]); p.box(d * .255 + (0, 0, .43), (.035, .02, .82), 'iron', M=rotz(math.degrees(a) + 90), lean=(0, 0), keep=0)
    for z, r in ((.06, .245), (.44, .265), (.82, .285)): p.lathe((0, 0, z), [(r - .01, 0), (r + .012, .008), (r + .012, .04), (r - .01, .048)], 10, 'iron', keep=0)
    p.lathe((0, 0, .84), [(.30, 0), (.30, .03), (.20, .10), (.07, .14)], 10, 'iron', far=[(.30, 0), (.20, .10), (.07, .14)])
    p.lathe((0, 0, .975), [(.03, 0), (.05, .02), (.02, .045)], 6, 'gild')
    for sx in (-1, 1): p.box((sx * .16, 0, .02), (.07, .07, .04), 'iron', keep=0)


def basket_b(p):
    """Iron basket: a square cage of flat strips on four feet under a pointed lid."""
    p.box((0, 0, .44), (.46, .46, .72), 'wood', taper=1.08)
    for q in range(4):
        M = rotz(q * 90)
        for x in (-.16, 0, .16): p.box(np.array([x, .245, .44]) @ M, (.04, .015, .76), 'iron', M=M, keep=0)
        for z in (.14, .44, .76): p.box(np.array([0, .25, z]) @ M, (.52, .015, .045), 'iron', M=M, keep=0)
        p.box(np.array([.23, .23, .04]) @ M, (.06, .06, .08), 'iron', keep=0)
    p.lathe((0, 0, .82), [(.37, 0), (.37, .03), (.10, .13)], 4, 'iron', rot=45, smooth=False); p.lathe((0, 0, .94), [(.03, 0), (.05, .02), (.02, .05)], 6, 'gild')


def bin_a(p):
    """Oak bin, 2 x 1.5 x 1.2: planks in iron ribs under a barrel lid, on four small wheels."""
    p.box((0, 0, .70), (1.90, 1.08, .92), 'wood'); p.box((0, 0, 1.17), (1.96, 1.14, .05), 'iron')
    for x in np.linspace(-.80, .80, 5):
        for sy in (-1, 1): p.box((x, sy * .55, .70), (.07, .03, .94), 'iron', keep=0 if abs(x) < .7 and abs(x) > .1 else 1)
    for sx in (-1, 1): p.box((sx * .96, 0, .70), (.03, .09, .94), 'iron', keep=0)
    n = 7 if p.near else 4; A = arc((0, 0, 1.19), .58, 0, 180, n, a=Y, b=Z * .50); V = np.concatenate([A - X * .98, A + X * .98]); F = [(i, i + 1, n + i + 1, n + i) for i in range(n - 1)] + [(0, n, 2 * n - 1, n - 1)]
    F = [(a, b, c) for q in F for a, b, c in ((q[0], q[1], q[2]), (q[0], q[2], q[3]))] + [(0, i, i + 1) for i in range(1, n - 1)] + [(n, n + i + 1, n + i) for i in range(1, n - 1)]; p.put(V, F, 'wood', True)
    for x in (-.80, 0, .80): p.tube(arc((x, 0, 1.19), .595, 0, 180, 7, a=Y, b=Z * .50), .028, 4, 'iron', keep=0, up=X)
    for sx in (-1, 1):
        for sy in (-1, 1): p.lathe((sx * .72, sy * .42 - .04, .13), [(.13, 0), (.13, .08)], 8, 'iron', d=Y, keep=0); p.lathe((sx * .72, sy * .42 + .04, .13), [(.05, 0), (.03, .02)], 6, 'gild', d=Y * sy, keep=0)
    if not p.near: p.box((0, 0, .12), (1.6, .9, .24), 'iron')
    p.box((0, .56, .98), (.30, .03, .10), 'gild', keep=0)


def bin_b(p):
    """Oak bin: a tub that widens upward, bound in iron, with two flat oak lids on long hinges."""
    p.box((0, 0, .72), (1.66, .96, .96), 'wood', taper=(1.16, 1.18)); p.box((0, 0, 1.215), (1.97, 1.17, .05), 'iron')
    for x in (-.62, 0, .62):
        for sy in (-1, 1): p.box((x, sy * .50, .72), (.07, .03, .96), 'iron', lean=(x * .16, sy * .086), keep=0 if x else 1)
    for sx in (-1, 1): p.box((sx * .85, 0, .72), (.03, .09, .96), 'iron', lean=(sx * .133, 0), keep=0)
    for sx in (-1, 1):
        p.box((sx * .49, 0, 1.275), (.96, 1.12, .07), 'wood', M=roty(sx * 4.))
        for y in (-.32, .32): p.box((sx * .60, y, 1.325), (.70, .06, .02), 'iron', M=roty(sx * 4.), keep=0)
        p.box((sx * .12, .40, 1.34), (.05, .16, .04), 'gild', keep=0)
    for sx in (-1, 1):
        for sy in (-1, 1): p.lathe((sx * .62, sy * .36 - .04, .13), [(.13, 0), (.13, .08)], 8, 'iron', d=Y, keep=0); p.lathe((sx * .62, sy * .36 + .04, .13), [(.05, 0), (.03, .02)], 6, 'gild', d=Y * sy, keep=0)
    if not p.near: p.box((0, 0, .12), (1.4, .8, .24), 'iron')


def ward_a(p):
    """Warding post, 0.35 x 0.7 x 0.35: a squat stone cone with a brass band and a crystal tip."""
    p.box((0, 0, .03), (.34, .34, .06), 'stone'); p.lathe((0, 0, .06), [(.15, 0), (.13, .05), (.075, .44), (.085, .47), (.05, .50)], 8, 'stone', far=[(.15, 0), (.075, .44), (.05, .50)])
    p.lathe((0, 0, .26), [(.109, 0), (.118, .01), (.110, .07), (.099, .08)], 8, 'gild', far=[(.118, 0), (.108, .08)])
    p.gem((0, 0, .53), Z, .052, .19, seed=7, foot=.6)


def ward_b(p):
    """Warding post: a four sided stone needle with two brass bands and a crystal tip."""
    p.box((0, 0, .04), (.34, .34, .08), 'stone'); p.box((0, 0, .30), (.22, .22, .44), 'stone', taper=.5, M=rotz(45))
    for z, w in ((.20, .205), (.38, .155)): p.box((0, 0, z), (w, w, .04), 'gild', M=rotz(45), keep=1 if z < .3 else 0)
    p.gem((0, 0, .50), Z, .055, .21, seed=8, sides=4, foot=.75)


def barrel_a(p):
    """Keg, 0.6 x 1 x 0.6: oak staves in three brass hoops."""
    p.lathe((0, 0, 0), [(.245, 0), (.275, .16), (.295, .38), (.300, .50), (.295, .62), (.275, .84), (.245, 1.0)], 12, 'wood', smooth=False, far=[(.25, 0), (.30, .50), (.25, 1.0)])
    for z, r in ((.12, .272), (.47, .302), (.82, .280)): p.lathe((0, 0, z), [(r - .012, 0), (r + .008, .008), (r + .008, .052), (r - .012, .06)], 12, 'gild', keep=0 if z == .47 else 1, far=[(r + .008, 0), (r + .008, .06)])
    p.lathe((0, 0, .965), [(.215, 0), (.215, .012)], 12, 'wood', keep=0); p.lathe((.10, 0, .975), [(.03, 0), (.022, .03)], 6, 'gild', keep=0)


def barrel_b(p):
    """Keg: a slimmer cask on a low oak cradle, four hoops and a brass tap."""
    p.lathe((0, 0, .06), [(.21, 0), (.25, .18), (.265, .46), (.25, .74), (.21, .92)], 10, 'wood', smooth=False, far=[(.22, 0), (.265, .46), (.22, .92)])
    for z, r in ((.14, .236), (.36, .262), (.68, .262), (.88, .236)): p.lathe((0, 0, z), [(r - .01, 0), (r + .008, .008), (r + .008, .042), (r - .01, .05)], 10, 'gild', keep=0 if z in (.36, .88) else 1, far=[(r + .008, 0), (r + .008, .05)])
    for sy in (-1, 1): p.box((0, sy * .17, .04), (.56, .09, .08), 'wood', keep=0)
    p.lathe((0, .25, .30), [(.022, 0), (.022, .05), (.012, .06)], 6, 'gild', d=Y, keep=0); p.box((0, .29, .335), (.05, .014, .014), 'gild', keep=0)
    p.lathe((0, 0, .96), [(.19, 0), (.19, .012)], 10, 'wood', keep=0)


# ---------------------------------------------------------------- the four places of the pavement

def calling_a(p):
    """Calling stone: a standing stone with a brass ear horn and a crystal on its crown that sings when it rings."""
    p.box((0, -.02, .05), (.62, .46, .10), 'stone'); p.box((0, -.03, .95), (.46, .30, 1.72), 'stone', taper=(.72, .8), lean=(.03, .02))
    p.box((0, -.03, 1.62), (.40, .29, .34), 'stone', taper=(.55, .7), lean=(.04, .02), keep=0)
    # The horn: a throat out of the stone that opens into an ear shaped bell, tilted to the listener.
    p.tube([(0, .08, 1.30), (0, .17, 1.31), (0, .24, 1.35), (0, .29, 1.41)], [.03, .034, .045, .06], 8, 'gild')
    p.lathe((0, .28, 1.40), [(.06, 0), (.11, .05), (.17, .09), (.19, .10), (.175, .105), (.10, .06)], 10, 'gild', d=(0, .80, .60), sq=(.72, 1.2), far=[(.06, 0), (.19, .10), (.10, .06)])
    p.lathe((0, .28, 1.40), [(.10, .055), (.02, .065)], 8, 'iron', d=(0, .80, .60), sq=(.72, 1.2), keep=0)
    p.lathe((0, .10, 1.30), [(.06, 0), (.06, .02), (.035, .03)], 8, 'gild', d=Y, keep=0)
    p.box((0, .118, 1.02), (.16, .02, .22), 'gild', keep=0)
    for i in range(3): p.box((0, .13, .95 + i * .07), (.10, .012, .02), 'iron', keep=0)
    p.gem((.03, -.02, 1.78), (.1, 0, 1), .07, .30, seed=9); p.gem((-.07, -.02, 1.76), (-.5, .1, 1), .045, .18, seed=10, keep=0); p.gem((.12, 0, 1.76), (.6, .2, 1), .04, .15, seed=11, keep=0)
    p.lathe((.02, -.02, 1.74), [(.12, 0), (.13, .02), (.10, .05)], 6, 'gild', keep=0)


def calling_b(p):
    """Calling stone: two leaning stones that hold a crystal between them, the brass horn on a hook at the side."""
    p.box((0, -.02, .05), (.70, .46, .10), 'stone')
    p.box((-.17, -.03, .92), (.24, .28, 1.66), 'stone', taper=.7, lean=(.07, 0)); p.box((.17, -.03, .82), (.24, .28, 1.46), 'stone', taper=.7, lean=(-.06, 0))
    p.box((0, -.03, 1.50), (.36, .22, .10), 'stone', keep=0)
    p.gem((0, -.02, 1.16), Z, .085, .32, seed=12); p.gem((0, -.02, 1.16), -Z, .06, .12, seed=13, keep=0)
    p.tube([(.20, .08, 1.22), (.24, .16, 1.23), (.27, .23, 1.27), (.29, .28, 1.33)], [.03, .034, .045, .06], 8, 'gild')
    p.lathe((.288, .272, 1.322), [(.06, 0), (.11, .05), (.17, .09), (.19, .10), (.175, .105), (.10, .06)], 10, 'gild', d=(.15, .78, .60), sq=(.72, 1.2), far=[(.06, 0), (.19, .10), (.10, .06)])
    p.lathe((.288, .272, 1.322), [(.10, .055), (.02, .065)], 8, 'iron', d=(.15, .78, .60), sq=(.72, 1.2), keep=0)
    p.box((-.17, .125, .95), (.14, .02, .20), 'gild', keep=0)
    for sx in (-1, 1): p.lathe((sx * .17, -.03, .10), [(.17, 0), (.18, .02), (.16, .05)], 4, 'gild', rot=45, keep=0)


def banker_a(p):
    """Banker's niche: a pointed stone niche, brass jaws round a dark mouth, a coin plate with a violet stone under them."""
    p.box((0, -.05, .06), (.90, .52, .12), 'stone'); p.prism([(-.40, 0), (.40, 0), (.40, 1.50), (0, 1.96), (-.40, 1.50)], (0, -.18, .12), .22, 'stone', a=X, b=Z)
    for sx in (-1, 1): p.box((sx * .34, 0, .87), (.12, .20, 1.50), 'stone'); p.prism([(sx * .28, 0), (sx * .40, 0), (0, .48), (0, .34)], (0, 0, 1.62), .20, 'stone', a=X, b=Z, keep=0)
    p.box((0, -.05, 1.20), (.50, .04, .36), 'iron')
    for up in (1, -1):
        z = 1.20 + up * .13; p.box((0, .0, z + up * .03), (.50, .10, .07), 'gild')
        for i in range(5): p.lathe((-.19 + i * .095, .02, z), [(.035, 0), (.004, -.07 * up)], 4, 'gild', d=Z, rot=45, keep=0)
    for sx in (-1, 1): p.lathe((sx * .27, .0, 1.20), [(.05, 0), (.06, .03), (.03, .06)], 6, 'gild', d=Y, keep=0)
    p.lathe((0, .14, .86), [(.03, 0), (.20, .03), (.22, .06), (.20, .065), (.04, .04)], 10, 'gild', far=[(.03, 0), (.22, .06), (.04, .04)]); p.box((0, .02, .84), (.10, .22, .05), 'gild', keep=0)
    p.gem((0, .14, .895), Z, .05, .07, 'lamp_violet', seed=14, foot=.9); p.gem((0, -.07, 1.93), Z, .05, .17, seed=15, keep=0)
    p.box((0, -.05, .50), (.44, .04, .42), 'iron', keep=0); p.box((0, -.03, .50), (.30, .02, .28), 'gild', keep=0)


def banker_b(p):
    """Banker's niche: a freestanding stone counter with a brass strongbox face, wide jaws and a coin plate on its sill."""
    p.box((0, -.05, .05), (.86, .50, .10), 'stone'); p.box((0, -.08, .58), (.70, .36, .96), 'stone'); p.box((0, -.05, 1.09), (.80, .46, .07), 'stone')
    p.box((0, -.10, 1.52), (.66, .28, .80), 'stone', taper=(.9, .9)); p.lathe((0, -.10, 1.92), [(.44, 0), (.06, .16)], 4, 'gild', rot=45, sq=(1, .5), smooth=False)
    p.box((0, .05, 1.50), (.46, .04, .50), 'gild'); p.box((0, .075, 1.50), (.36, .02, .14), 'iron')
    for up in (1, -1):
        for i in range(4): p.lathe((-.135 + i * .09, .08, 1.50 + up * .07), [(.034, 0), (.004, -.06 * up)], 4, 'gild', d=Z, rot=45, keep=0)
    for sx in (-1, 1):
        for sz in (-1, 1): p.lathe((sx * .19, .07, 1.50 + sz * .21), [(.022, 0), (.012, .015)], 6, 'gild', d=Y, keep=0)
    p.lathe((0, .08, 1.125), [(.03, 0), (.17, .02), (.19, .05), (.17, .055), (.04, .03)], 10, 'gild', far=[(.03, 0), (.19, .05), (.04, .03)])
    p.gem((0, .08, 1.15), Z, .045, .065, 'lamp_violet', seed=16, foot=.9); p.gem((0, -.10, 2.06), Z, .045, .15, seed=17, keep=0)
    p.box((0, .105, .60), (.40, .02, .50), 'iron', keep=0); p.hoop((0, .12, .60), .13, .13, .015, 8, 'gild', keep=0)


def apothecary_a(p):
    """Apothecary cabinet: an oak case on brass feet, three shelves of lit vials behind brass glazing bars, drawers below."""
    p.box((0, -.04, .40), (.90, .44, .66), 'wood'); p.box((0, -.22, 1.34), (.90, .06, 1.22), 'wood')
    for sx in (-1, 1): p.box((sx * .42, -.04, 1.34), (.06, .44, 1.22), 'wood')
    p.box((0, -.04, 1.99), (1.0, .52, .08), 'wood'); p.lathe((0, -.04, 2.03), [(.62, 0), (.50, .07)], 4, 'wood', rot=45, sq=(1, .55), smooth=False, keep=0)
    for z in (.75, 1.15, 1.55): p.box((0, -.04, z), (.80, .40, .03), 'wood', keep=0)
    for r, z in enumerate((.765, 1.165, 1.565)):
        for i in range(4):
            x = -.27 + i * .18; lit = 'crystal' if (i + r) % 2 == 0 else 'lamp_amber'; h = (.22, .16, .26, .19, .23)[(i + 2 * r) % 5]
            p.lathe((x, -.02, z), [(.05, 0), (.055, h * .5), (.02, h * .8), (.02, h)], 4, lit, keep=0, alpha=(.75, 1.), smooth=False)
    if not p.near:
        p.box((0, .0, 1.36), (.74, .30, 1.10), 'iron'); p.box((-.19, .15, 1.36), (.34, .02, 1.0), 'crystal'); p.box((.19, .15, 1.36), (.34, .02, 1.0), 'lamp_amber')
    for x in (-.39, 0, .39): p.box((x, .17, 1.34), (.03, .03, 1.22), 'gild', keep=0)
    for z in (.745, 1.14, 1.54, 1.935): p.box((0, .17, z), (.80, .03, .025), 'gild', keep=0)
    for sx in (-1, 1):
        p.box((sx * .21, .185, .42), (.36, .02, .22), 'wood', keep=0); p.lathe((sx * .21, .195, .42), [(.025, 0), (.03, .02), (.012, .035)], 6, 'gild', d=Y, keep=0)
        for sy in (-1, 1): p.box((sx * .38, -.04 + sy * .16, .035), (.09, .09, .07), 'gild', taper=.7, keep=0)
    p.gem((0, -.04, 2.09), Z, .05, .16, seed=18, keep=0)


def apothecary_b(p):
    """Apothecary cabinet: a narrow case with an arched head, two shelves of tall flasks and a brass tray."""
    p.box((0, -.04, .33), (.80, .44, .66), 'wood'); p.box((0, -.21, 1.22), (.80, .06, 1.12), 'wood')
    for sx in (-1, 1): p.box((sx * .37, -.04, 1.22), (.06, .44, 1.12), 'wood')
    n = 7 if p.near else 4; O = [(-.40, 0)] + [(.40 * math.cos(a), .32 * math.sin(a)) for a in np.linspace(PI, 0, n)][1:-1] + [(.40, 0)]; p.prism(O[::-1], (0, -.04, 1.78), .46, 'wood', a=X, b=Z)
    for z in (.67, 1.20): p.box((0, -.04, z), (.70, .40, .03), 'wood', keep=0)
    for r, z in enumerate((.685, 1.215)):
        for i in range(4):
            x = -.24 + i * .16; lit = 'lamp_amber' if (i + r) % 2 == 0 else 'crystal'; h = (.34, .26, .38, .30)[(i + r) % 4]
            p.lathe((x, -.02, z), [(.055, 0), (.06, h * .45), (.02, h * .7), (.02, h)], 6, lit, keep=0, alpha=(.75, 1.), smooth=False)
    if not p.near:
        p.box((0, .0, 1.24), (.66, .30, 1.0), 'iron'); p.box((-.17, .15, 1.24), (.30, .02, .92), 'lamp_amber'); p.box((.17, .15, 1.24), (.30, .02, .92), 'crystal')
    p.hoop((0, .17, 1.78), .36, .28, .016, 12, 'gild', keep=0); p.box((0, .17, 1.20), (.03, .03, 1.10), 'gild', keep=0); p.box((0, .17, 1.76), (.72, .03, .025), 'gild', keep=0); p.box((0, .17, .665), (.72, .03, .025), 'gild', keep=0)
    p.box((0, .24, .62), (.60, .12, .02), 'gild'); p.box((0, .185, .34), (.60, .02, .40), 'wood', keep=0); p.hoop((0, .20, .34), .08, .08, .012, 8, 'gild', keep=0)
    p.gem((0, -.04, 2.08), Z, .045, .15, seed=19, keep=0)


def wheel(p, c, r, slot_rim='wood', spokes=8):
    """A spoked cart wheel whose axle runs along x."""
    if not p.near: p.lathe(np.asarray(c, float) - X * .035, [(r + .03, 0), (r + .03, .07)], 12, slot_rim, d=X); return
    p.hoop(c, r, r, .035, 8, slot_rim, a=Y, b=Z, tube=4); p.lathe(np.asarray(c, float) - X * .05, [(.06, 0), (.075, .05), (.06, .10)], 6, 'gild', d=X)
    for i in range(spokes // 2): a = i * 360. / spokes; p.box(c, (.03, .035, 2 * r - .04), slot_rim, M=rotx(a), keep=0)


def barrow_a(p):
    """Market barrow: an oak bed on two spoked wheels, shafts and a prop leg, a cloth awning, a copper pan and a lantern."""
    for sx in (-1, 1): wheel(p, (sx * .62, 0, .42), .42)
    p.box((0, 0, .46), (1.30, .05, .05), 'iron', keep=0); p.box((0, 0, .78), (1.10, 1.50, .08), 'wood'); p.box((0, 0, .60), (.90, 1.2, .26), 'wood', keep=0)
    for sx in (-1, 1): p.box((sx * .52, 0, .88), (.05, 1.50, .14), 'wood', keep=0); p.box((sx * .46, -1.05, .76), (.06, .70, .06), 'wood', keep=0)
    p.box((0, .78, .88), (1.10, .05, .14), 'wood', keep=0); p.box((0, -.60, .37), (.08, .08, .74), 'wood', keep=0)
    for sx in (-1, 1):
        for y, top in ((-.68, 2.02), (.68, 1.80)): p.box((sx * .50, y, (top + .82) / 2), (.05, .05, top - .82), 'wood', keep=0 if y > 0 else 1)
    p.box((0, 0, 1.93), (1.30, 1.62, .03), 'cloth', M=rotx(-9.2))
    for i in range(5): p.prism([(-.12, 0), (.12, 0), (0, -.15)], (-.50 + i * .25, .80, 1.80), .02, 'cloth', a=X, b=Z, keep=0)
    p.lathe((.18, .30, .82), [(.05, 0), (.20, .04), (.24, .12), (.225, .12), (.19, .06), (.04, .03)], 10, 'gild', far=[(.05, 0), (.24, .12), (.04, .03)]); p.lathe((.18, .30, .87), [(.19, 0), (.03, .03)], 8, 'lamp_amber', keep=0, alpha=(.8, 1.))
    p.lathe((-.25, .20, .82), [(.13, 0), (.15, .14), (.11, .20), (.12, .22)], 6, 'stone', keep=0); p.box((-.25, -.35, .90), (.40, .30, .16), 'wood', keep=0)
    # The lantern on the front edge of the awning.
    p.box((.50, .74, 1.66), (.012, .012, .20), 'iron', keep=0); p.lathe((.50, .74, 1.40), [(.03, 0), (.06, .02), (.06, .16), (.03, .18)], 6, 'gild', keep=0); p.gem((.50, .74, 1.42), Z, .04, .14, 'lamp_amber', seed=20)


def barrow_b(p):
    """Market barrow: a one wheeled hand barrow under a ridged tilt, a brazier pan at the front and a lantern on a hooked pole."""
    wheel(p, (0, .70, .36), .36); p.box((0, .70, .40), (.30, .05, .05), 'iron', keep=0)
    for sx in (-1, 1): p.box((sx * .12, .70, .58), (.05, .05, .40), 'iron', keep=0); p.box((sx * .45, -1.0, .74), (.06, .60, .06), 'wood', keep=0); p.box((sx * .45, -.55, .37), (.07, .07, .74), 'wood', keep=1 if sx > 0 else 0)
    p.box((0, -.05, .78), (1.00, 1.50, .08), 'wood'); p.box((0, -.05, .93), (1.00, 1.50, .05), 'wood', keep=0)
    for sx in (-1, 1): p.box((sx * .48, -.05, .86), (.05, 1.50, .12), 'wood', keep=0)
    for sx in (-1, 1):
        for y in (-.70, .60): p.box((sx * .46, y, 1.36), (.05, .05, .92), 'wood', keep=1 if sx * y < 0 else 0)
    for sx in (-1, 1): p.box((sx * .30, -.05, 1.94), (.66, 1.60, .03), 'cloth', M=roty(sx * 24.))
    p.box((0, -.05, 2.075), (.05, 1.62, .04), 'wood', keep=0)
    for sx in (-1, 1):
        for i in range(4): p.prism([(-.15, 0), (.15, 0), (0, -.14)], (sx * .60, -.66 + i * .40, 1.81), .02, 'cloth', a=Y, b=Z, keep=0)
    p.lathe((0, .38, .955), [(.05, 0), (.19, .04), (.23, .12), (.215, .12), (.18, .06), (.04, .03)], 10, 'gild', far=[(.05, 0), (.23, .12), (.04, .03)]); p.lathe((0, .38, 1.005), [(.18, 0), (.03, .03)], 8, 'lamp_amber', keep=0, alpha=(.8, 1.))
    for i, (x, y) in enumerate(((-.28, -.30), (.25, -.35))): p.lathe((x, y, .955), [(.10, 0), (.12, .12), (.09, .18 + .03 * i)], 6, 'stone' if i != 1 else 'paper', keep=0)
    p.tube([(-.46, .60, 1.80), (-.46, .60, 2.25), (-.46, .72, 2.36), (-.46, .84, 2.30)], .022, 4, 'iron', keep=0)
    p.lathe((-.46, .84, 2.02), [(.03, 0), (.06, .02), (.06, .16), (.03, .18)], 6, 'gild', keep=0); p.box((-.46, .84, 2.25), (.012, .012, .10), 'iron', keep=0); p.gem((-.46, .84, 2.04), Z, .04, .14, 'lamp_amber', seed=21)


def signal(p):
    """Signal lantern, its middle at the origin, looking along +y: three cut stones one above the other on a dark spine,
    hung in a brass ring; the arm takes it at 0.70 above the middle."""
    p.box((0, -.035, 0), (.30, .05, 1.42), 'iron'); p.box((0, -.02, .735), (.40, .16, .06), 'iron'); p.box((0, -.02, -.735), (.34, .12, .05), 'iron')
    for k, z in enumerate((.46, 0., -.46)):
        p.facet((0, .0, z), .42, .42, 'sig%d' % k)
        p.hoop((0, .0, z), .215, .215, .022, 6, 'gild', a=np.array([math.cos(PI / 6), 0, math.sin(PI / 6)]), b=np.array([-math.sin(PI / 6), 0, math.cos(PI / 6)]), tube=4)
    p.hoop((0, -.03, 0), .40, .86, .028, 14, 'gild', tube=4)
    p.lathe((0, -.02, .76), [(.10, 0), (.12, .03), (.05, .09), (.03, .14)], 6, 'gild'); p.box((0, -.02, .97), (.03, .03, .16), 'iron')
    p.lathe((0, -.02, -.76), [(.07, 0), (.03, -.08), (.045, -.11), (.005, -.20)], 6, 'gild')


PARTS = {'meter': (meter_a, meter_b), 'hydrant': (hydrant_a, hydrant_b), 'crier': (crier_a, crier_b), 'letter': (letter_a, letter_b), 'basket': (basket_a, basket_b),
         'bin': (bin_a, bin_b), 'ward': (ward_a, ward_b), 'barrel': (barrel_a, barrel_b), 'calling': (calling_a, calling_b), 'banker': (banker_a, banker_b),
         'apothecary': (apothecary_a, apothecary_b), 'barrow': (barrow_a, barrow_b), 'signal': (signal,)}
NEAR, FAR = 900, 150
LIT = ('crystal', 'lamp_blue', 'lamp_amber', 'lamp_violet', 'sig0', 'sig1', 'sig2')


def build(name, fn, out, fast):
    """Bakes one part, then checks by numbers what the eye cannot: the budget, the outward faces and the crystal alpha."""
    lods = 1 if name == 'way_signal' else 2
    res = kitlib.make(name, lambda k: fn(P(k)), out, seed=sum(map(ord, name)), lods=lods, ao=.9, samples=10 if fast else 22)
    for l, (V, T, N, C, sl, slots, uv) in enumerate(res):
        cap = NEAR if l == 0 else FAR
        if len(T) > cap: print('OVER', name, 'level', l, len(T), 'of', cap, flush=True)
        fn_ = np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]]); fn_ /= np.maximum(np.linalg.norm(fn_, axis=1, keepdims=True), 1e-12)
        if ((N * fn_[:, None]).sum(2) < .0).any(): print('NORMAL AGAINST FACE', name, l, flush=True)
        for k, s in enumerate(slots):
            if s in LIT:
                a = C[sl == k][..., 3]
                if a.min() < .749 or a.max() > 1.001: print('ALPHA', name, s, a.min(), a.max(), flush=True)
    return res


if __name__ == '__main__':
    a = sys.argv[sys.argv.index('--') + 1:]; out = a[0]; pics = a[1] if len(a) > 1 else '-'; fast = '+fast' in a; todo = [x for x in a[2:] if not x.startswith('+') and not x.startswith('=')] or list(PARTS)
    done = {}
    for kind in todo:
        for i, fn in enumerate(PARTS[kind]):
            name = 'way_' + kind + ('' if len(PARTS[kind]) == 1 else '_' + 'ab'[i]); done[name] = build(name, fn, out, fast)
    if pics != '-':
        # The picture maker is no part of the game: it lies in the picture folder (Builds/Look/F4/wayside/wayside_pics.py).
        sys.path.insert(0, pics); import wayside_pics as wp; wp.run(sys.modules[__name__], done, pics, a)
