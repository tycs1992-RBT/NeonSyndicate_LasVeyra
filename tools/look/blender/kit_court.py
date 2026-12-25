"""What stands in the squares, gardens and streets of the city, and the cacti of the desert. Run inside Blender:
  blender -b --factory-startup -t 4 -P kit_court.py -- <Resources/Look/Kit or -> [+sheet <picture.png>] [names...]
Axes while modelling: X across, Y depth (the front is -Y), Z up; metres.
  court_bench    a stone garden bench with carved cheeks and a pierced back, 1.86 m wide
  court_bench_old the same, its back broken, crystals grow through the seat
  court_table    a timber table on stone trestles with two benches, a board game of crystal pieces on it
  court_planter  a square stone tub with blind quatrefoils, 1.2 m wide, the earth in it at 0.70 m
  court_font     the great fountain, 9 m wide: an eight sided basin, two bowls one over the other, a crystal on top
  court_ring     the ring of the ball game: a carved post with a standing stone ring, its middle 3.3 m up
  cactus_1 to 4  ribbed cacti with arms (two arms, a candelabra, a young one, a group of pipes)
  cactus_5       a dead one: the wooden ribs still stand and its heart has turned to crystal
The places where water falls from the fountain are mirrored in CourtRules.cs: change both together."""
import bpy, sys, os, math, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from mathutils import Vector
from mathutils.geometry import tessellate_polygon
import kitlib
from kitlib import fbm
from kit_viaduct import solid, gem

sin, cos, pi = math.sin, math.cos, math.pi
T8 = math.tan(pi / 8)

# ------------------------------------------------------------------ tools

def turned(k, first, a, at=(0, 0, 0)):
    """everything added since the piece `first` is turned about the up axis and moved"""
    c, s = cos(a), sin(a)
    for i in range(first, len(k.V)): V = k.V[i]; k.V[i] = np.stack([V[:, 0] * c - V[:, 1] * s + at[0], V[:, 0] * s + V[:, 1] * c + at[1], V[:, 2] + at[2]], 1)

def bend(k, first, f):
    for i in range(first, len(k.V)): k.V[i] = f(k.V[i])

def area(P): x, z = P[:, 0], P[:, 1]; return .5 * float(np.sum(x * np.roll(z, -1) - np.roll(x, -1) * z))

def shrunk(P, r):
    """a loop drawn in by r (out for a negative r); the loop runs against the clock"""
    a = P - np.roll(P, 1, 0); b = np.roll(P, -1, 0) - P; a /= np.linalg.norm(a, axis=1, keepdims=True) + 1e-9; b /= np.linalg.norm(b, axis=1, keepdims=True) + 1e-9
    n = np.stack([-a[:, 1], a[:, 0]], 1) + np.stack([-b[:, 1], b[:, 0]], 1); l = (n * n).sum(1, keepdims=True); return P + n * 2 * r / np.maximum(l, .9)

def panel(k, outer, holes, y0, y1, r=.012, slot=None, faces='yY', keep=2, rnd=None):
    """a pierced plate standing in the x z plane between two depths: outline, openings, a small broken edge round all of them"""
    if k.lod > keep: return
    loops = [np.asarray(outer, float)] + [np.asarray(h, float) for h in holes]; loops = [p if area(p) > 0 else p[::-1] for p in loops]; r = r if k.lod == 0 else 0.; rn = k.rng.random() if rnd is None else rnd
    ins = [shrunk(p, r if i == 0 else -r) for i, p in enumerate(loops)] if r > 0 else loops
    pts = np.concatenate(ins); tri = np.array(tessellate_polygon([[Vector((x, z, 0)) for x, z in p] for p in ins])); q = pts[tri]
    cr = (q[:, 1, 0] - q[:, 0, 0]) * (q[:, 2, 1] - q[:, 0, 1]) - (q[:, 1, 1] - q[:, 0, 1]) * (q[:, 2, 0] - q[:, 0, 0]); tri = np.where((cr > 0)[:, None], tri, tri[:, ::-1])
    if 'y' in faces: k.add(np.stack([pts[:, 0], np.full(len(pts), y0), pts[:, 1]], 1), tri, rn, False, slot)
    if 'Y' in faces: k.add(np.stack([pts[:, 0], np.full(len(pts), y1), pts[:, 1]], 1), tri[:, ::-1], rn, False, slot)
    for i, (p, q) in enumerate(zip(loops, ins)):
        n = len(p); rows = [(q, y0), (p, y0 + r), (p, y1 - r), (q, y1)] if r > 0 else [(p, y0), (p, y1)]; V = np.concatenate([np.stack([a[:, 0], np.full(n, y), a[:, 1]], 1) for a, y in rows]); F = []
        for m in range(len(rows) - 1):
            for j in range(n): t = (j + 1) % n; f = (m * n + j, m * n + t, (m + 1) * n + t, (m + 1) * n + j); F.append(f if i == 0 else f[::-1])
        k.add(V, np.array(F)[:, ::-1], rn, False, slot)

def lancet(cx, z0, s, spring, h, n=5):
    """the outline of a pointed opening"""
    c = max(0., (h * h - s * s) / (2 * s)); R = s + c; a1 = math.asin(min(1., h / R)); a = np.linspace(0, a1, n + 1); x = -c + R * np.cos(a); x[-1] = 0; z = spring + R * np.sin(a)
    return [(cx - s, z0), (cx + s, z0)] + [(cx + p, q) for p, q in zip(x, z)] + [(cx - p, q) for p, q in zip(x[::-1][1:], z[::-1][1:])]

def quatre(cx, cz, r, n=5, turn=0.):
    """the outline of a quatrefoil"""
    P = []
    for i in range(4):
        b = i * pi / 2 + turn
        for t in np.linspace(-pi / 2, pi / 2, n + 1)[:-1]: P.append((cx + r * .5 * (cos(b) + cos(b + t)), cz + r * .5 * (sin(b) + sin(b + t))))
    return P

def roll(k, pts, y, rad, seg=5, keep=0, closed=False, slot=None):
    """a thin round moulding along a line of the x z plane"""
    P = [(x, y, z) for x, z in pts]; P = P + [P[0]] if closed else P; k.tube(P, rad, seg, slot, cap=not closed, keep=keep)

def detail(k, a, b, c): return (a, b, c)[k.lod]

def sprout(k, x, y, z, n, h, lean=.5, r=.13, a0=0., arc=2 * pi, keep=1):
    """a small clump of young crystals"""
    for i in range(n):
        a = a0 + arc * i / max(1, n) + k.rng.uniform(-.2, .2); q = h * (1., .62, .8, .48, .7, .55)[i % 6]; d = (cos(a) * lean * (.3 if i == 0 else 1), sin(a) * lean * (.3 if i == 0 else 1), 1.)
        gem(k, (x + cos(a) * h * .16 * (i > 0), y + sin(a) * h * .16 * (i > 0), z - h * .08), d, q, q * r, 6, keep=keep if i < 3 else 0)

# ------------------------------------------------------------------ the bench

def bench_side(k, x, sg, old):
    """one cheek: an s curved side with an arm that ends in a scroll and a post that carries the back"""
    n = detail(k, 1, 1, 0)
    if k.lod == 2: k.block((min(x, x + sg * .14), -.32, 0), (max(x, x + sg * .14), .30, .62), faces='xXyYZ'); k.block((min(x, x + sg * .14), .16, .62), (max(x, x + sg * .14), .30, 1.0), faces='xXyYZ'); return
    P = [(-.345, 0), (.345, 0), (.345, .10), (.305, .15), (.285, .32), (.30, .62), (.315, .92), (.285, 1.02), (.215, 1.035), (.165, .97), (.155, .78), (.115, .60), (.02, .535), (-.10, .555), (-.135, .615), (-.165, .68), (-.235, .70), (-.305, .655), (-.325, .565), (-.29, .46), (-.262, .32), (-.30, .15), (-.345, .10)]
    first = len(k.V); panel(k, P, [quatre(0., .27, .135, detail(k, 5, 2, 1))] if n else [], -.07, .07, .014)
    if k.lod == 0:
        for y in (-.075, .075): roll(k, [(-.215 + .055 * cos(t), .60 + .055 * sin(t)) for t in np.linspace(0, 2 * pi, 9)[:-1]], y, .014, 5, closed=True); roll(k, quatre(0., .27, .155, 4), y, .012, 4, closed=True)
    turned(k, first, pi / 2, (x + sg * .07, 0, 0))
    k.lathe(x + sg * .07, .245, [(.035, 1.02), (.05, 1.05), (.028, 1.08), (.055, 1.13), (.045, 1.17), (.0, 1.20)], 8, keep=1)

def bench(k, old=False):
    L = k.lod
    for sg in (-1, 1): bench_side(k, sg * .79, sg, old)
    if L == 2: k.block((-.80, -.30, .43), (.80, .17, .50)); k.block((-.80, .17, .50), (.80, .25, .92 if not old else .72), faces='xXyYZ'); return
    # the seat: worn slabs with a round nose, a scalloped apron under it
    cuts = (-.80, -.27, .29, .80) if L == 0 else (-.80, .80)
    for a, b in zip(cuts[:-1], cuts[1:]): k.block((a + .002, -.31, .435), (b - .002, .175, .505), r=.02, cell=.15, jit=.003, chip=.9)
    a = np.linspace(pi, 0, detail(k, 7, 3, 2)); ap = [(-.79, .435), (-.79, .30)]
    for c in (-.52, 0., .52): ap += [(c + .20 * cos(t), .30 + .085 * sin(t)) for t in a]
    ap += [(.79, .30), (.79, .435)]; panel(k, ap, [], -.265, -.215, .008, faces='yY')
    # the back: a pierced plate under a small gable, it leans a little
    first = len(k.V); n = detail(k, 4, 2, 1); top = [(.80, .885), (.36, .905), (.21, 1.0), (0., 1.13), (-.21, 1.0), (-.36, .905), (-.80, .885)]
    holes = [lancet(x, .575, .078, .70, .115, n) for x in (-.69, -.485, .485, .69)] + [quatre(0., .845, .165, detail(k, 5, 3, 1), pi / 4)] + [lancet(x, .575, .055, .64, .08, n) for x in (-.29, .29)]
    if old:      # one end is broken off
        top = [(.12, .60), (.02, .72), (-.06, .70), (-.19, .93), (-.36, .905), (-.80, .885)]; holes = [lancet(x, .575, .078, .70, .115, n) for x in (-.69, -.485)] + [lancet(-.29, .575, .055, .64, .08, n)]
    panel(k, [(-.80, .505), (.80 if not old else .22, .505)] + top, holes, .17, .245, .011)
    if L == 0:
        for h in holes: roll(k, h, .168, .010, 4, closed=True)
        roll(k, top if not old else top[3:], .207, .036, 6); roll(k, [(-.80, .53), (.80 if not old else .2, .53)], .172, .014, 5)
        if not old: k.finial(0, .207, 1.12, .17, .034)
    bend(k, first, lambda V: V + np.stack([V[:, 0] * 0, (V[:, 2] - .5) * .13, V[:, 0] * 0], 1))
    if not old: gem(k, (0, .285, .845), (0, 1e-3, 1.), .20, .075, 6, both=True, keep=1); bend(k, len(k.V) - 1, lambda V: V - np.array([0, .035, .10]))
    else:
        sprout(k, .42, .02, .44, 6, .42, .55, .14, .4); sprout(k, .62, -.40, 0, 5, .30, .6, .15, 1.)
        if L == 0:
            for x, y, h, t in ((.10, .44, .08, .4), (.36, .50, .10, 1.7), (.55, .42, .06, 2.4)): stone(k, x, y, h, t)

def stone(k, x, y, h, a):
    """a broken stone lying on the ground"""
    first = len(k.V); k.block((-h * 1.3, -h * .9, -h * .5), (h * 1.3, h * .9, h * .9), cell=.14, faces='xXyYZ', chip=1.6, r=.02); t = .25 * sin(a * 7)
    bend(k, first, lambda V: np.stack([V[:, 0], V[:, 1] * cos(t) - V[:, 2] * sin(t), V[:, 1] * sin(t) + V[:, 2] * cos(t)], 1)); turned(k, first, a, (x, y, 0))

# ------------------------------------------------------------------ the table

def table(k):
    L = k.lod
    if L == 2:
        k.block((-.9, -.41, .69), (.9, .41, .77), slot='wood')
        for s in (-1, 1): k.block((s * .58 - .06, -.30, 0), (s * .58 + .06, .30, .69), faces='xXyY'); k.block((-.9, s * .67 - .15, .41), (.9, s * .67 + .15, .47), slot='wood'); k.block((-.62, s * .67 - .05, 0), (-.50, s * .67 + .05, .41), faces='xXyY'); k.block((.50, s * .67 - .05, 0), (.62, s * .67 + .05, .41), faces='xXyY')
        return
    # stone trestles with a quatrefoil, a beam through both
    leg = [(-.36, 0), (.36, 0), (.36, .09), (.27, .14), (.20, .30), (.215, .48), (.33, .60), (.37, .69), (-.37, .69), (-.33, .60), (-.215, .48), (-.20, .30), (-.27, .14), (-.36, .09)]
    for s in (-1, 1):
        first = len(k.V); panel(k, leg, [quatre(0, .335, .125, detail(k, 5, 2, 1))], -.055, .055, .014)
        if L == 0: roll(k, quatre(0, .335, .145, 4), -.06, .011, 4, closed=True); roll(k, quatre(0, .335, .145, 4), .06, .011, 4, closed=True)
        turned(k, first, pi / 2, (s * .58, 0, 0))
    k.block((-.76, -.045, .53), (.76, .045, .64), r=.012, cell=.25, slot='wood');
    if L == 0:
        for s in (-1, 1): k.block((s * .69 - .02, -.075, .56), (s * .69 + .02, .075, .60), r=.006, slot='wood', keep=0)
    # the boards: hand sawn, none as long as the other
    w = (-.41, -.205, .01, .20, .41) if L == 0 else (-.41, .41)
    for i, (a, b) in enumerate(zip(w[:-1], w[1:])): q = (.012, -.01, .02, 0)[i] if L == 0 else 0; k.block((-.90 - q, a + .004, .70), (.90 + q * .7, b - .004, .768), r=.012, cell=.22, chip=.8, jit=.003, slot='wood')
    for s in (-1, 1):
        k.block((s * .58 - .035, -.418, .764), (s * .58 + .035, .418, .782), r=.004, cell=.2, chip=0, slot='iron', keep=0)
        y = s * .67; v = (y - .15, y, y + .15) if L == 0 else (y - .15, y + .15)
        for a, b in zip(v[:-1], v[1:]): k.block((-.90, a + .003, .41), (.90, b - .003, .47), r=.012, cell=.24, chip=.8, slot='wood')
        for t in (-1, 1):
            first = len(k.V); panel(k, [(-.15, 0), (.15, 0), (.15, .06), (.085, .12), (.075, .28), (.14, .41), (-.14, .41), (-.075, .28), (-.085, .12), (-.15, .06)], [], -.045, .045, .010); turned(k, first, pi / 2, (t * .60, y, 0))
    if L > 0: return
    # somebody left a game: a stone board and its pieces, a cup beside it, a crystal lamp
    k.block((-.24, -.21, .768), (.18, .21, .795), r=.006, cell=.2, chip=0)
    for i, (x, y, h) in enumerate(((-.18, -.15, .09), (-.075, -.15, .06), (.03, -.10, .06), (.13, -.15, .08), (-.13, .05, .055), (-.02, .10, .10), (.08, .15, .06), (.13, .04, .055), (-.18, .16, .07))):
        if i % 2: gem(k, (x, y, .795), (0, 0, 1.), h, h * .24, 6, keep=0)
        else: k.lathe(x, y, [(.018, .795), (.020, .803), (.009, .815), (.008, .795 + h * .7), (.014, .795 + h * .82), (.0, .795 + h)], 6, keep=0, slot='gild')
    k.lathe(.44, -.17, [(.034, .768), (.040, .80), (.042, .86), (.036, .862), (.033, .80), (.0, .785)], 9, keep=0, slot='wood')
    k.lathe(-.52, .14, [(.075, .768), (.080, .782), (.05, .80), (.045, .815)], 8, keep=0, slot='iron'); sprout(k, -.52, .14, .81, 5, .17, .32, .17, keep=0)

# ------------------------------------------------------------------ the planter

def planter(k):
    L = k.lod
    if L == 2: k.block((-.58, -.58, 0), (.58, .58, .76), faces='xXyY'); k.add(np.array([(-.6, -.6, .76), (.6, -.6, .76), (.6, .6, .76), (-.6, .6, .76)]), np.array([(0, 1, 2, 3)]), .4, False, 'soil'); return
    for i in range(4):
        first = len(k.V)
        k.block((-.60, -.61, 0), (.52, -.44, .12), r=.03, cell=.2); k.block((-.55, -.565, .12), (.50, -.46, .175), r=.018, cell=.25, keep=0)
        n = detail(k, 5, 2, 1); holes = [quatre(x, .385, .165, n) for x in (-.235, .235)] + ([quatre(0, z, .045, 2) for z in (.24, .53)] if L == 0 else [])
        panel(k, [(-.50, .17), (.50, .17), (.50, .66), (-.50, .66)], holes, -.55, -.50, .010, faces='y'); k.block((-.50, -.50, .12), (.50, -.47, .66), faces='y', amt=0, chip=0)
        if L == 0:
            for x in (-.235, .235): roll(k, quatre(x, .385, .185, 5), -.552, .013, 5, closed=True); k.lathe(x, 0, [(.045, 0), (.035, .02), (.0, .035)], 7, keep=0); bend(k, len(k.V) - 2, lambda V, x=x: np.stack([V[:, 0], -.50 - V[:, 2], .385 + V[:, 1]], 1) if V[:, 2].max() < .1 else V); bend(k, len(k.V) - 1, lambda V: V)
        k.block((-.565, -.57, .10), (-.455, -.46, .70), r=.014, cell=.2, faces='xXyY')
        k.block((-.64, -.64, .66), (.44, -.43, .775), r=.03, cell=.2, chip=.9)
        k.lathe(-.535, -.535, [(.075, .77), (.082, .79), (.045, .815), (.072, .86), (.06, .905), (.0, .935)], 8, keep=1)
        turned(k, first, i * pi / 2)
    m = detail(k, 9, 3, 1); g = np.linspace(-.46, .46, m); X, Y = np.meshgrid(g, g); P = np.stack([X.ravel(), Y.ravel(), np.zeros(m * m)], 1); P[:, 2] = .70 + (fbm(P, 5., 2, 3) * .035 if L == 0 else 0)
    k.add(P, np.array([(i * m + j, i * m + j + 1, (i + 1) * m + j + 1, (i + 1) * m + j) for i in range(m - 1) for j in range(m - 1)]), .4, True, 'soil')
    sprout(k, .33, -.33, .68, 4, .24, .5, .15, keep=0)

# ------------------------------------------------------------------ the great fountain

def side8(k, i, f):
    """one of eight sides; f models it with its middle at x = 0 and y counted from the middle of the basin, mitred at both ends"""
    first = len(k.V); f(); turned(k, first, i * pi / 4)

def mitre(s): return lambda V: np.stack([V[:, 0] / s * np.abs(V[:, 1]) * T8, V[:, 1], V[:, 2]], 1)

def font(k):
    L = k.lod; S = 1.7; cut = {0: (-S, -.62, .55, S), 1: (-S, S), 2: (-S, S)}[L]; seg = detail(k, 16, 8, 8)
    for i in range(8):
        def one():
            M = mitre(S)
            for a, b in zip(cut[:-1], cut[1:]):
                k.block((a, -4.95, -.25), (b, -4.0, .16), r=.03, cell=.75, faces='yZ', warp=M, jit=.004)                      # the step
                k.block((a, -4.36, .64), (b, -3.72, .79), r=.045, cell=.62, faces='yYzZ', warp=M, jit=.004, chip=.8)            # the rim one sits on
            k.block((-S, -4.13, .0), (S, -4.0, .66), cell=1.7, faces='y', warp=M, amt=.004, chip=0); k.block((-S, -4.0, .02), (S, -3.80, .66), cell=1.7, faces='Y', warp=M, amt=.004, chip=0)
            if L < 2:
                w = 4.18 * T8 - .24; n = detail(k, 5, 2, 1); xs = np.linspace(-w, w, 6); holes = [lancet((a + b) / 2, .25, (b - a) * .36, .41, .14, detail(k, 3, 2, 1)) for a, b in zip(xs[:-1], xs[1:])]
                panel(k, [(-w, .16), (w, .16), (w, .64), (-w, .64)], holes, -4.20, -4.125, .010, faces='y')
                k.block((-w, -4.25, .15), (w, -4.12, .215), r=.02, cell=.5, faces='xXyZ', keep=0)
            # a post at every corner, four of them carry a crystal
            c = len(k.V); hw = .24; k.block((-hw, -hw, -.1), (hw, hw, 1.02), r=.03, cell=.55, faces='xXyY'); k.block((-hw - .06, -hw - .06, .98), (hw + .06, hw + .06, 1.10), r=.03, cell=.6, keep=1)
            if i % 2: k.lathe(0, 0, [(.30, 1.10), (.22, 1.20), (.10, 1.42), (.13, 1.47), (.08, 1.54), (.0, 1.62)], detail(k, 8, 6, 4), smooth=False, sq=.6, rot=pi / 4)
            else: k.lathe(0, 0, [(.24, 1.10), (.27, 1.17), (.18, 1.22)], 8, keep=1); sprout(k, 0, 0, 1.18, 6, .62, .42, .16)
            turned(k, c, 0, (4.44 * cos(-pi / 2 + pi / 8) , 4.44 * sin(-pi / 2 + pi / 8), 0)); bend(k, c, lambda V: V)
        side8(k, i, one)
    # the floor of the basin
    a = np.arange(8) * pi / 4 + pi / 8; V = np.concatenate([np.stack([4.15 * np.cos(a), 4.15 * np.sin(a), np.full(8, .06)], 1), [[0, 0, .06]]]); k.add(V, np.array([(j, (j + 1) % 8, 8) for j in range(8)]), .5, False)
    # the middle: a stepped foot, four columns round a core, two bowls, a tabernacle with the crystal
    k.lathe(0, 0, [(1.30, 0.0), (1.30, .42), (1.18, .52), (1.02, .56), (1.0, .92), (1.12, 1.0), (1.12, 1.12), (.7, 1.16)], 8, smooth=False, rot=pi / 8, amt=.01)
    if L < 2:
        for i in range(8):
            first = len(k.V); panel(k, lancet(0, .60, .27, .74, .14, 3), [], -.985, -.915, .012, faces='y', keep=0); turned(k, first, i * pi / 4)
        for i in range(4): q = i * pi / 2 + pi / 4; k.shaft(.50 * cos(q), .50 * sin(q), 1.14, 2.06, .125, detail(k, 9, 6, 4), ring=False)
    k.lathe(0, 0, [(.40, 1.12), (.36, 1.6), (.42, 2.1)], detail(k, 10, 6, 4))
    bowl(k, 1.90, 2.0, 2.72, seg); k.lathe(0, 0, [(.52, 2.50), (.34, 2.72), (.26, 2.9), (.24, 3.3), (.30, 3.42), (.24, 3.5), (.30, 3.72)], detail(k, 10, 6, 4)); bowl(k, 1.02, 3.62, 4.10, detail(k, 14, 8, 6))
    for n, R, z, turn in ((8, 1.90, 2.62, pi / 8), (4, 1.02, 4.02, pi / 4)):      # the spouts the water runs from
        for i in range(n if L < 2 else 0):
            q = turn + i * 2 * pi / n; d = np.array([cos(q), sin(q), 0]); p = d * (R - .10) + [0, 0, z]; s = R / 1.9 * .5 + .5
            k.tube([p, p + d * .16 * s + [0, 0, .02], p + d * .30 * s + [0, 0, -.035], p + d * .36 * s + [0, 0, -.09]], [.095 * s, .10 * s, .075 * s, .05 * s], 7, keep=1)
            for t in (-1, 1): k.crocket(p + d * .08 * s + np.array([-d[1], d[0], 0]) * t * .07 * s + [0, 0, .06 * s], d * .3 + np.array([-d[1], d[0], 0]) * t, (0, 0, 1), .12 * s)
    if L < 2:      # the tabernacle
        k.lathe(0, 0, [(.52, 4.0), (.52, 4.16), (.44, 4.22)], 8, smooth=False, rot=pi / 8)
        for i in range(4): q = i * pi / 2 + pi / 4; k.shaft(.36 * cos(q), .36 * sin(q), 4.2, 4.92, .05, 6, ring=False, cap=L > 0); k.pinnacle(.40 * cos(q), .40 * sin(q), 4.92, .62, .13) if L == 0 else k.lathe(.4 * cos(q), .4 * sin(q), [(.07, 4.92), (.05, 5.2), (.0, 5.5)], 4)
        for i in range(4):
            first = len(k.V); panel(k, [(-.30, 4.84), (-.24, 4.84)] + [(-.24 * cos(t), 4.84 + .22 * sin(t)) for t in np.linspace(0, pi, detail(k, 8, 4, 2))][1:-1] + [(.24, 4.84), (.30, 4.84), (.30, 5.02), (0, 5.34), (-.30, 5.02)], [], -.33, -.26, .010); turned(k, first, i * pi / 2)
    gem(k, (0, 0, 4.15), (.02, .01, 1.), 2.15, .20, 6)
    for i in range(6): q = i * pi / 3 + .3; gem(k, (.10 * cos(q), .10 * sin(q), 4.2 + .55 * (i % 2)), (cos(q) * .55, sin(q) * .55, 1.), (.95, .60, .80, .55, .90, .62)[i], (.095, .07, .085, .06, .09, .07)[i], 6, keep=1 if i % 2 == 0 else 0)

def bowl(k, R, z0, z1, seg):
    """a shallow stone bowl with a rolled lip and lobes under it; its inside stays open for the water"""
    h = z1 - z0; k.lathe(0, 0, [(R * .20, z0), (R * .42, z0 + h * .10), (R * .78, z0 + h * .42), (R * .95, z0 + h * .78), (R * 1.0, z0 + h * .90), (R * .985, z1), (R * .92, z1), (R * .88, z0 + h * .80), (R * .5, z0 + h * .62), (.02, z0 + h * .58)], seg * 2 if k.lod == 0 else seg, amt=.008)
    if k.lod == 0:
        for i in range(seg):
            q = i * 2 * pi / seg; d = np.array([cos(q), sin(q), 0]); k.tube([d * R * r + [0, 0, z0 + h * t] for r, t in ((.40, .04), (.62, .20), (.80, .40), (.91, .62))], [R * .035, R * .055, R * .065, R * .03], 5, keep=0)

# ------------------------------------------------------------------ the ring of the ball game

def ring(k):
    L = k.lod; oct_ = detail(k, 8, 8, 4)
    k.lathe(0, 0, [(.36, -.1), (.36, .20), (.30, .27), (.23, .30), (.21, .44), (.16, .52)], oct_, smooth=False, rot=pi / 8)
    k.lathe(0, 0, [(.145, .50), (.125, 1.5), (.115, 2.42)], oct_, smooth=False, rot=pi / 8, amt=.006)
    if L < 2:
        for z in (1.05, 1.95): k.lathe(0, 0, [(.125, z), (.165, z + .03), (.165, z + .07), (.125, z + .10)], 8, smooth=False, rot=pi / 8, keep=1)
        k.lathe(0, 0, [(.125, 2.36), (.17, 2.42), (.13, 2.46), (.24, 2.62), (.26, 2.70)], 8, smooth=False, rot=pi / 8, keep=1)
        if L == 0:
            for i in range(8): q = i * pi / 4; d = np.array([cos(q), sin(q), 0]); k.leaf(d * .13 + [0, 0, 2.42], d, .22, .11)
            for i in range(24): q = i * .55; z = .62 + i * .075; k.lathe(0, 0, [(.03, 0), (.022, .012), (.0, .02)], 6, keep=0); f = len(k.V) - 2; bend(k, f, lambda V, q=q, z=z: np.stack([(.118 + V[:, 2]) * cos(q) - V[:, 0] * sin(q), (.118 + V[:, 2]) * sin(q) + V[:, 0] * cos(q), z + V[:, 1]], 1))
    k.ring(0, 3.32, .44, .68, -.115, .115, detail(k, 9, 9, 9), a0=-pi / 2, a1=pi / 2, faces='yYzZ', cell=.2, r=.02)
    a = np.linspace(0, 2 * pi, detail(k, 33, 17, 9))
    for r0, r1, y0, y1, sg in ((.47, .655, -.095, -.095, 1), (.47, .655, .095, .095, -1), (.47, .47, -.095, .095, 1), (.655, .655, -.095, .095, -1)):
        V = np.concatenate([np.stack([r * np.cos(a), np.full(len(a), y), 3.32 + r * np.sin(a)], 1) for r, y in ((r0, y0), (r1, y1))]); m = len(a); F = np.array([(i, i + 1, m + i + 1, m + i) for i in range(m - 1)]); k.add(V, F if sg < 0 else F[:, ::-1], .4, False)
    if L < 2:
        a = np.linspace(0, 2 * pi, 25 if L == 0 else 13)
        for y in (-.12, .12): k.tube(np.stack([.56 * np.cos(a), np.full(len(a), y), 3.32 + .56 * np.sin(a)], 1), .022, 5, keep=0, cap=False)
        k.tube(np.stack([.435 * np.cos(a), a * 0, 3.32 + .435 * np.sin(a)], 1), .034, 6, 'gild', keep=1, cap=False)
    for i in range(9):
        q = pi / 2 + (i - 4) * .37; h = (.24, .34, .28, .42, .60, .42, .28, .34, .24)[i]; gem(k, (.64 * cos(q), 0, 3.32 + .64 * sin(q)), (cos(q), .04 * (-1) ** i, sin(q)), h, h * .17, 6, keep=2 if i % 2 == 0 else 1)

# ------------------------------------------------------------------ cacti

def pipe(k, path, rad, ribs, seed, spines=True, round_=.8, deep=.27):
    """a ribbed limb along a line; its end closes like a finger. Ribs stand out, spines sit on their edges."""
    P = np.asarray(path, float); n0 = len(P); d = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))]); total = d[-1]; rg = np.random.default_rng(seed)
    step = detail(k, .16, .55, 1.4); m = max(3, int(total / step)); t = np.linspace(0, total, m + 1); end = max(rad) * round_
    if k.lod == 0: t = np.unique(np.concatenate([t[t < total - end], total - end * (1 - np.sin(np.linspace(0, pi / 2, 6)))]))
    elif k.lod == 1: t = np.unique(np.concatenate([t[t < total - end], [total - end, total - end * .4, total]]))
    C = np.stack([np.interp(t, d, P[:, i]) for i in range(3)], 1); r = np.interp(t, d, np.broadcast_to(rad, (n0,))); q = np.clip((t - (total - end)) / end, 0, 1); r = r * np.sqrt(np.maximum(0, 1 - q * q)) + .004
    r = r * (1 + (.05 * np.sin(t * 3.1 + seed) + .035 * np.sin(t * 7.3 + seed * 2)) * (k.lod == 0))
    T = np.gradient(C, axis=0); T /= np.linalg.norm(T, axis=1, keepdims=True) + 1e-9; A = []; up = np.array([1., .13, 0])
    for v in T: up = up - v * (up @ v); up /= np.linalg.norm(up) + 1e-9; A.append(up.copy())
    A = np.array(A); Bn = np.cross(T, A); seg = detail(k, ribs * 2, ribs, 5); an = np.arange(seg) * 2 * pi / seg; dip = np.where(np.arange(seg) % 2 == 0, 1., 1. - deep) if k.lod == 0 else np.ones(seg) * (.94 if k.lod == 1 else .92)
    if k.lod == 1: dip = np.where(np.arange(seg) % 2 == 0, 1., 1. - deep)
    V = C[:, None] + (r[:, None] * dip[None])[..., None] * (np.cos(an)[None, :, None] * A[:, None] + np.sin(an)[None, :, None] * Bn[:, None]); m = len(C)
    F = [(i * seg + j, i * seg + (j + 1) % seg, (i + 1) * seg + (j + 1) % seg, (i + 1) * seg + j) for i in range(m - 1) for j in range(seg)]; k.add(V.reshape(-1, 3), F, rg.random(), k.lod == 0, 'skin')
    if k.lod == 0 and spines:
        W, G = [], []; z = .10
        while z < total - .02:
            c = np.array([np.interp(z, t, C[:, i]) for i in range(3)]); i = min(m - 1, int(np.searchsorted(t, z))); rr = np.interp(z, t, r)
            for j in range(0, seg, 2):
                e = cos(an[j]) * A[i] + sin(an[j]) * Bn[i]; o = c + e * rr * .985 + T[i] * rg.uniform(-.03, .03); f = e + T[i] * rg.uniform(-.25, .7) + np.cross(T[i], e) * rg.uniform(-.5, .5); f /= np.linalg.norm(f); s = np.cross(f, T[i]); s /= np.linalg.norm(s) + 1e-9; w = np.cross(f, s); h = rg.uniform(.045, .085); b = len(W)
                W += [o + s * .007, o - s * .005 + w * .006, o - s * .005 - w * .006, o + f * h]; G += [(b, b + 1, b + 3), (b + 1, b + 2, b + 3), (b + 2, b, b + 3)]
            z += .15
        W = np.array(W); G = np.array(G); mid = (W[G[:, 0]] + W[G[:, 1]] + W[G[:, 2]]) / 3; base = np.repeat(W.reshape(-1, 4, 3).mean(1), 3, 0); nn = np.cross(W[G[:, 1]] - W[G[:, 0]], W[G[:, 2]] - W[G[:, 0]]); G = np.where(((nn * (mid - base)).sum(1) > 0)[:, None], G, G[:, ::-1]); k.add(W, G, rg.random(), False, 'spine', occ=np.tile([.70, .70, .70, 1.], len(W) // 4))
    return C[-1], T[-1]

def bloom(k, at, d, n, h, seed, keep=1):
    """blossoms of crystal on the end of a limb"""
    rg = np.random.default_rng(seed); d = np.asarray(d, float); u = np.cross(d, [.3, 1, .1]); u /= np.linalg.norm(u); w = np.cross(d, u)
    for i in range(n):
        a = i * 2 * pi / n + rg.uniform(-.2, .2); e = d * (1.6 if i == 0 else .75) + (cos(a) * u + sin(a) * w) * (.15 if i == 0 else 1.); q = h * rg.uniform(.7, 1.1) * (1.25 if i == 0 else 1.)
        gem(k, np.asarray(at) + (cos(a) * u + sin(a) * w) * h * .22 * (i > 0) - d * h * .12, e, q, q * .17, 5, keep=keep if i < 3 else 0)

def arm(k, z, a, out, up, r, trunk, ribs, seed, blossoms=4):
    """an arm: out of the trunk, a bend, then up"""
    d = np.array([cos(a), sin(a), 0]); s = np.linspace(0, pi / 2, 6); b = out * .55; P = [d * trunk * .4 + [0, 0, z - .05]] + [d * (trunk + out - b + b * sin(t)) + np.array([0, 0, z + b * (1 - cos(t))]) for t in s] + [d * (trunk + out) * 1.02 + [0, 0, z + b + (up - b) * .5], d * (trunk + out) * 1.0 + [0, 0, z + up]]
    e, t = pipe(k, P, [r * .72, r * .86] + [r] * 5 + [r * 1.05, r * .9], ribs, seed); bloom(k, e, t, blossoms, .19, seed)

def foot(k, r):
    """the corky, grey lower end and the stones the wind has left round it"""
    if k.lod < 2: k.lathe(0, 0, [(r * 1.32, -.2), (r * 1.18, .03), (r * 1.07, .16), (r * 1.03, .34), (r * .8, .40)], detail(k, 14, 7, 4), 'bark', amt=.02)
    if k.lod == 0:
        for i in range(5): a = i * 1.4 + r * 9; stone(k, cos(a) * (.55 + .12 * (i % 3)), sin(a) * (.55 + .12 * (i % 3)), (.09, .05, .07, .04, .06)[i], a * 2)

def cactus_1(k):
    e, t = pipe(k, [(0, 0, -.1), (.02, 0, 1.4), (-.03, .03, 3.2), (.03, .02, 5.0)], [.33, .37, .36, .30], 15, 11); bloom(k, e, t, 7, .24, 1); foot(k, .33)
    arm(k, 1.75, .35, .42, 1.75, .21, .34, 11, 21); arm(k, 2.25, 3.35, .38, 1.35, .20, .34, 11, 22)

def cactus_2(k):
    e, t = pipe(k, [(0, 0, -.1), (-.02, .02, 1.6), (.04, 0, 3.6), (.0, .03, 5.5)], [.36, .40, .38, .30], 17, 12); bloom(k, e, t, 7, .26, 2); foot(k, .36)
    for z, a, o, u, r, s in ((1.55, .2, .55, 2.55, .23, 31), (1.95, 2.35, .48, 2.2, .22, 32), (2.4, 4.1, .44, 1.75, .21, 33), (2.95, 5.3, .36, 1.2, .18, 34), (3.2, 1.35, .34, .95, .17, 35)): arm(k, z, a, o, u, r, .37, 11, s)

def cactus_3(k):
    e, t = pipe(k, [(0, 0, -.1), (.05, .0, 1.0), (.14, .03, 2.3), (.20, .04, 3.4)], [.30, .37, .38, .32], 15, 13); bloom(k, e, t, 9, .27, 3); foot(k, .30)
    arm(k, 1.7, 2.7, .20, .50, .16, .34, 9, 41, 3)

def cactus_4(k):
    e, t = pipe(k, [(0, 0, -.1), (.0, .02, 1.4), (-.03, .02, 2.8), (.0, 0, 4.0)], [.24, .27, .26, .22], 12, 14); bloom(k, e, t, 5, .21, 4); foot(k, .30)
    for i in range(6):
        a = i * 1.047 + .3; h = (3.3, 2.5, 3.7, 2.1, 2.9, 1.6)[i]; d = np.array([cos(a), sin(a), 0]); P = [d * .22 + [0, 0, -.1], d * .42 + [0, 0, .5], d * .54 + [0, 0, h * .6], d * .60 + [0, 0, h]]
        e, t = pipe(k, P, [.13, .185, .19, .16], 10, 50 + i); bloom(k, e, t, 4, .17, 60 + i)

def cactus_5(k):
    """the wooden skeleton of a dead one, with a crystal where the flesh was"""
    n = detail(k, 11, 8, 5); rg = np.random.default_rng(77)
    for i in range(n):
        a = i * 2 * pi / n; h = rg.uniform(1.5, 3.7); r = .30; q = np.linspace(0, 1, detail(k, 9, 4, 3)); lean = rg.uniform(-.05, .30) * (h > 2.2); w = a + .10 * np.sin(q * 5 + i)
        P = np.stack([(r + .05 * np.sin(q * 6 + i) + lean * q ** 3) * np.cos(w), (r + .05 * np.sin(q * 6 + i) + lean * q ** 3) * np.sin(w), q * h - .1], 1); k.tube(P, np.linspace(.048, .018, len(P)), 6, 'bark', amt=.006 if k.lod == 0 else 0)
    if k.lod == 0:
        for z in (.45, .9, 1.3):      # the web that still holds the ribs together
            b = np.linspace(0, 2 * pi * .8, 15) + z * 3; k.tube(np.stack([.305 * np.cos(b), .305 * np.sin(b), z + .10 * np.sin(b * 4)], 1), .017, 5, 'bark', keep=0)
    foot(k, .30); gem(k, (0, 0, -.1), (.04, .02, 1.), 2.6, .20, 6)
    for i in range(6): a = i * 1.047; gem(k, (.12 * cos(a), .12 * sin(a), .1 + .28 * (i % 3)), (cos(a) * .30, sin(a) * .30, 1.), (1.5, .9, 1.2, 1.7, .8, 1.1)[i], (.11, .08, .10, .12, .07, .09)[i], 6, keep=1 if i % 2 == 0 else 0)

PARTS = (('court_bench', bench), ('court_bench_old', lambda k: bench(k, True)), ('court_table', table), ('court_planter', planter), ('court_font', font), ('court_ring', ring),
         ('cactus_1', cactus_1), ('cactus_2', cactus_2), ('cactus_3', cactus_3), ('cactus_4', cactus_4), ('cactus_5', cactus_5))

# ------------------------------------------------------------------ proof picture

def sheet(res, out):
    """the pieces as they will stand, drawn one-sided like the game does"""
    sc = bpy.context.scene
    for o in list(sc.objects): bpy.data.objects.remove(o)
    sc.render.engine = 'BLENDER_WORKBENCH'; sh = sc.display.shading; sh.light = 'STUDIO'; sh.color_type = 'VERTEX'; sh.show_cavity = True; sh.cavity_type = 'WORLD'; sh.show_shadows = True; sh.show_backface_culling = True
    if sc.world is None: sc.world = bpy.data.worlds.new('w')
    sc.world.color = (.20, .26, .36); ME = {}; col = dict(kitlib._COL, crystal=(.10, .62, .60), gild=(.70, .48, .18), skin=(.17, .24, .10), spine=(.70, .62, .45), wood=(.30, .20, .12), bark=(.24, .18, .13), soil=(.16, .11, .07))
    for n, r in res.items():
        for lod, (V, T, N, C, sl, names, uv) in enumerate(r):
            me = bpy.data.meshes.new(n); me.from_pydata(V.tolist(), [], T.tolist()); me.update(); a = me.color_attributes.new('Col', 'FLOAT_COLOR', 'CORNER'); base = np.array([col.get(x, (.6, .6, .6)) for x in names])[sl]
            c = np.ones((len(T) * 3, 4)); q = C.reshape(-1, 4); c[:, :3] = np.repeat(base, 3, 0) * (q[:, :1] ** 1.3) * (.8 + .4 * q[:, 2:3]) * (.75 + .5 * q[:, 1:2]); a.data.foreach_set('color', c.astype(np.float32).ravel()); me.normals_split_custom_set(N.reshape(-1, 3).tolist()); ME[n, lod] = me
    def put(n, x, y=0., turn=0., lod=0):
        if (n, lod) in ME: o = bpy.data.objects.new(n, ME[n, lod]); o.location = (x, y, 0); o.rotation_euler = (0, 0, turn); sc.collection.objects.link(o)
    put('court_bench', 0); put('court_bench_old', 2.6); put('court_table', 5.6, 0, .4); put('court_planter', 8.4, 0, .3); put('court_ring', 10.6); put('court_font', 0, 30.)
    for i in range(5): put('cactus_%d' % (i + 1), 22 + i * 3.6, 0, .4 * i)
    for i, (n, w) in enumerate((('court_bench', 2.4), ('court_bench_old', 2.4), ('court_table', 2.6), ('court_planter', 2.), ('court_ring', 2.), ('cactus_1', 2.4), ('cactus_2', 2.6), ('cactus_4', 2.4))):
        for l in (1, 2): put(n, 60 + i * 2.8, l * 3., 0, l)
    put('court_font', 100, 30., 0, 1); put('court_font', 114, 30., 0, 2)
    g = bpy.data.meshes.new('g'); g.from_pydata([(-400, -200, 0), (400, -200, 0), (400, 300, 0), (-400, 300, 0)], [], [(0, 1, 2, 3)]); a = g.color_attributes.new('Col', 'FLOAT_COLOR', 'CORNER'); a.data.foreach_set('color', np.tile([.30, .25, .19, 1.], 4).astype(np.float32)); o = bpy.data.objects.new('g', g); sc.collection.objects.link(o)
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.clip_end = 1500; sc.render.resolution_x = 1400; sc.render.resolution_y = 760; sc.render.image_settings.file_format = 'PNG'
    views = [((-.9, -3.3, 1.55), (1.25, 0, .55), 48), ((5.0, -3.6, 1.8), (6.9, 0, .45), 50), ((9.3, -4.6, 1.7), (10.5, 0, 2.55), 60), ((-6.5, 18.5, 3.2), (0, 30, 2.3), 55), ((-1.8, 24.0, 1.75), (.3, 30, 2.6), 62), ((29.0, -9.5, 1.7), (29.2, 0, 2.55), 66), ((23.0, -3.0, 1.7), (22.3, 0, 2.2), 62), ((70., -8., 3.6), (70., 5., .6), 62)]
    n = 0
    for i, (p, t, f) in enumerate(views):
        cam.location = p; cam.data.angle = math.radians(f); cam.rotation_euler = (Vector(t) - Vector(p)).to_track_quat('-Z', 'Y').to_euler(); sc.render.filepath = out[:-4] + '_%d.png' % i; bpy.ops.render.render(write_still=True); n += 1
    print('SHEET', n, flush=True)

if __name__ == '__main__':
    a = sys.argv[sys.argv.index('--') + 1:]; pic = None
    if '+sheet' in a: i = a.index('+sheet'); pic = a[i + 1]; del a[i:i + 2]
    want = a[1:]; import tempfile
    folder = a[0] if a[0] != '-' else tempfile.mkdtemp(); res = {}
    for i, (n, f) in enumerate(PARTS):
        if want and n not in want: continue
        res[n] = kitlib.make(n, f, folder, seed=131 + i, lods=3, ao=1.2 if n == 'court_font' else .6, samples=18)
    if pic: sheet(res, pic)
