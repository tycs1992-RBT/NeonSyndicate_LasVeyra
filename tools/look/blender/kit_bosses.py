"""The bodies of the three machine bosses (Look Revamp): Valve Guardian, Vaultbreaker and Kiln Regent, made piece by piece on the pivots of
UnderBossShapes04E.cs, so the fights move, open, light and break them as before. Read in the game by LookBossBodies.cs.
blender -b --factory-startup -t 4 -P kit_bosses.py -- <out folder> <picture folder or -> [valve vault regent] [+fast] [+only=part,part]
Space: x right, y forward (the game's z), z up, metres; the origin of every part is its pivot.
Slots: iron and brass (metal: the baked shade runs from black iron to bare bright edges), glass, and the lit ones the fights drive:
coals (fire behind bars), core (plain light), gem (cut crystal). The two walking bosses are in kit_bosses_walk.py."""
import sys, os, math
import numpy as np
sys.dont_write_bytecode = True
HERE = os.path.dirname(os.path.abspath(__file__))
for p in ('C:/games/NeonSyndicate_LookRevamp/tools/look/blender', HERE):
    if os.path.isdir(p): sys.path.insert(0, p)
import bpy
from mathutils import Vector
import kitlib, gearlib as gl, armory as ar, kit_props as kp
from gearlib import unit, crease, Z
from gadgets import G, X, Y, A, rad
from kit_props import curve

PI = math.pi
LIT = ('coals', 'core', 'gem')
TONE = dict(iron=.17, brass=.50)
FIX = 2.          # a tone above this is meant as it is: no worn edges are added
RIM = 8.          # and this one is a beaten edge: bare metal with chips of black left on it


class Kit(kitlib.Kit):
    """Turns the easy slot names into the few real ones and gives every piece its tone (0 black iron, 1 bare metal)."""

    def add(s, V, F, rnd=None, smooth=True, slot=None, **k):
        t = None if rnd is None or np.isscalar(rnd) else np.asarray(rnd, float)
        if slot == 'dark': slot, t = 'iron', FIX + .03
        elif slot == 'steel': slot, t = 'iron', FIX + .62
        elif slot == 'bare': slot, t = 'iron', FIX + .92
        elif slot in TONE and t is None: t = TONE[slot] + s.rng.uniform(-.05, .05)
        super().add(V, F, t if t is not None else .5, smooth, slot, **k)


SIZE = [1.]      # how coarse the boss is: 1 for the small one, more for the great ones; tiny things on a giant stay simple


def bx(b, c, size, slot, ax=None, r=.012, taper=None, keep=1):
    if b.small or max(size) > .15 * SIZE[0]: kp.bx(b, c, size, slot, ax, 0. if max(size) < .17 * SIZE[0] else r, taper, keep)


class B(G):
    """The part under construction."""

    def __init__(s, k): super().__init__(k); s.q = .999
    def n(s, n): return max(5, int((n if n < 10 else 9 + (n - 9) * .80) + .5)) if s.small else max(5, int(n * .36 + .5))
    def wear(s, V, F, slot, hard=False, **k):
        V = np.asarray(V, float) @ s.R.T + s.o; t = k.get('tone'); i, F, N = crease(V, gl.tris(np.asarray(F)), 40 if s.small else 62); s.k.add(V[i], F, None if t is None else np.asarray(t)[i], True, slot, nrm=N)


def steps(r, tol):
    """Which points of an outline are needed to stay within tol of it."""
    if len(r) < 3: return list(range(len(r)))
    w = r[-1] - r[0]; t = np.clip((r - r[0]) @ w / max(w @ w, 1e-12), 0, 1); d = np.linalg.norm(r - r[0] - t[:, None] * w, axis=1); i = int(d.argmax())
    return [0, len(r) - 1] if d[i] <= tol or i in (0, len(r) - 1) else steps(r[:i + 1], tol) + [i + k for k in steps(r[i:], tol)[1:]]


def lathe(b, p, d, prof, slot, n=18, hard=True):
    """A turned part; far away only its main steps are left."""
    prof = [tuple(q) for q in prof]
    if len(prof) > 4: r = np.array(prof, float); wide = r[:, 0].max(); big = max(np.ptp(r[:, 1]), wide); prof = [prof[i] for i in steps(r, .008 * big if b.small else .075 * min(big, 2 * wide))]
    gl.lathe(b, np.asarray(p, float), d, prof, slot, None, b.n(n), hard)


def rod(b, p, q, r, slot, n=8, bev=.12):
    d = np.asarray(q, float) - p; L = np.linalg.norm(d); e = min(r * bev * 2, L * .3); lathe(b, p, d, [(0, 0), (r - e * .6, 0), (r, e), (r, L - e), (r - e * .6, L), (0, L)] if b.small and r > .045 else [(r, 0), (r, L), (0, L)], slot, n)


def ball(b, p, r, slot, n=12, sq=(1, 1, 1)):
    n = b.n(n); m = max(4, n // 2 + 1); a = np.linspace(0, PI, m); t = np.arange(n) * 2 * PI / n; V = np.array([[math.sin(i) * math.cos(j), math.sin(i) * math.sin(j), -math.cos(i)] for i in a for j in t]) * r * np.array(sq) + np.asarray(p, float); F = np.array([(i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n, (i + 1) * n + j) for i in range(m - 1) for j in range(n)]); F = gl.tris(F); q = V[F]; F = F[np.linalg.norm(np.cross(q[:, 1] - q[:, 0], q[:, 2] - q[:, 0]), axis=1) > 1e-10]; b.wear(V, F, slot)


def torus(b, p, n, R, r, slot, k=24, m=6): k, m = b.n(k), m if b.small else 4; gl.lathe(b, np.asarray(p, float), n, [(R + r * math.cos(a), r * math.sin(a)) for a in np.linspace(0, 2 * PI, m + 1)], slot, None, k, False)


def tube(b, P, r, slot, n=7, keep=1):
    """A round bar along points; far away it keeps a third of them, and a wire is left out."""
    if not b.small:
        P = np.asarray(P, float)
        if np.max(r) < .010 * SIZE[0]: return
        if len(P) > 3: i = np.unique(np.round(np.linspace(0, len(P) - 1, max(3, len(P) // 3 + 1))).astype(int)); r = np.asarray(r)[i] if np.size(r) == len(P) else r; P = P[i]
    kp.tube(b, P, r, slot, n, keep)


def seat(b, p=(0, 0, 0), ax=None): b.at(p, ax)
def on(deg, r, z): return A(math.sin(rad(deg)) * r, math.cos(rad(deg)) * r, z)     # a place on a drum: 0 = front, 90 = right
def out(deg): return A(math.sin(rad(deg)), math.cos(rad(deg)), 0)
def row(p, q, n): return [np.asarray(p, float) + (np.asarray(q, float) - p) * t for t in np.linspace(0, 1, n)]


def stud(b, p, n, r=.03, slot='steel', sides=6):
    """A rivet head."""
    if not b.small: return
    x, y, n = ar.frame(np.asarray(n, float)); a = np.arange(sides) * 2 * PI / sides; d = np.cos(a)[:, None] * x + np.sin(a)[:, None] * y; p = np.asarray(p, float); m = sides
    N = np.concatenate([d * .8 + n * .6, [n]]); b.k.add(np.concatenate([p + d * r - n * .003, [p + n * r * .55]]) @ b.R.T + b.o, [(i, (i + 1) % m, m) for i in range(m)], None, True, slot, nrm=(N / np.linalg.norm(N, axis=1, keepdims=True)) @ b.R.T)


def studs(b, P, n, r=.03, slot='steel'): [stud(b, p, n, r, slot) for p in P]


def nut(b, p, n, r=.05, slot='steel', h=.6):
    """A hexagon bolt head on a washer."""
    if not b.small and r < .07: return
    x, y, n = ar.frame(np.asarray(n, float)); a = np.arange(6) * PI / 3; d = np.cos(a)[:, None] * x + np.sin(a)[:, None] * y; p = np.asarray(p, float); V = np.concatenate([p + d * r * 1.14 - n * .003, p + d * r * .98 + n * r * h, [p + n * r * h * 1.12]])
    b.wear(V, np.array([f for i in range(6) for j in [(i + 1) % 6] for f in ((i, j, 6 + j), (i, 6 + j, 6 + i), (6 + i, 6 + j, 12))]), slot)


def shell(b, f, nu, nv, slot='iron', t=.07, bev=.034):
    """An armour plate over any surface: f(u, v, h) for u, v in 0..1 and the height h over it. Its rim is beaten uneven, so the bare edge is too."""
    nu, nv = (nu, nv) if b.small else (max(1, (nu + 1) // 2), max(1, (nv + 1) // 2)); one = lambda u, v, h: f(np.array([float(u)]), np.array([float(v)]), h)[0]
    Lu = sum(np.linalg.norm(one((i + 1) / 6, .5, 0) - one(i / 6, .5, 0)) for i in range(6)); Lv = sum(np.linalg.norm(one(.5, (i + 1) / 6, 0) - one(.5, i / 6, 0)) for i in range(6)); eu, ev = min(bev / Lu, .3), min(bev / Lv, .3); g = b.k.rng
    u, v = np.meshgrid(np.linspace(0, 1, nu + 1), np.linspace(0, 1, nv + 1), indexing='ij'); u, v = u.ravel(), v.ravel(); at = lambda i, j: i * (nv + 1) + j
    L = [at(i, 0) for i in range(nu)] + [at(nu, j) for j in range(nv)] + [at(i, nv) for i in range(nu, 0, -1)] + [at(0, j) for j in range(nv, 0, -1)]; m = len(L); w = g.uniform(.55, 1.6, len(u)) if b.small else np.ones(len(u))
    ui, vi = np.clip(u, eu * w, 1 - eu * w), np.clip(v, ev * w, 1 - ev * w); k = len(u); F = [q for i in range(nu) for j in range(nv) for q in ((at(i, j), at(i + 1, j), at(i + 1, j + 1)), (at(i, j), at(i + 1, j + 1), at(i, j + 1)))]
    layers(b, f(ui, vi, t), F, f(ui[L], vi[L], t), f(u[L], v[L], t - bev * .75), f(u[L], v[L], 0.), slot, one(.5, .5, 1) - one(.5, .5, 0))


def layers(b, top, F, a, c, e, slot, up):
    """A plate in three layers: its dark face, the beaten rim, the shadowed side."""
    F = np.array(F); m = len(a); q = top[F]; g = np.cross(q[:, 1] - q[:, 0], q[:, 2] - q[:, 0]).sum(0); flip = g @ up < 0; base = TONE[slot] + b.k.rng.uniform(-.04, .05); S = np.array([f for i in range(m) for j in [(i + 1) % m] for f in ((i, m + i, m + j), (i, m + j, j))])
    b.wear(top, F[:, ::-1] if flip else F, slot, tone=np.full(len(top), FIX + base)); r = np.concatenate([a, c]) if b.small else np.concatenate([a, e]); w = np.concatenate([c, e]); b.wear(r, S[:, ::-1] if flip else S, slot, tone=np.full(2 * m, RIM if b.small else FIX + min(.9, base * 1.5)))
    if b.small: b.wear(w, S[:, ::-1] if flip else S, slot, tone=np.full(2 * m, FIX + base * .6))
    else: pass


def drumplate(b, r, a0, a1, z0, z1, t=.07, nu=5, nv=1, slot='iron', bev=.034, r1=None):
    """A bent plate on a drum between two angles and two heights (r1: the radius at the top)."""
    r1 = r if r1 is None else r1; shell(b, lambda u, v, h: np.stack([np.sin(np.radians(a0 + (a1 - a0) * u)) * (r + (r1 - r) * v + h), np.cos(np.radians(a0 + (a1 - a0) * u)) * (r + (r1 - r) * v + h), z0 + (z1 - z0) * v], -1), nu, nv, slot, t, bev)


def panel(b, O, t=.06, c=(0, 0, 0), ax=None, bev=.03, slot='iron', step=.5):
    """A flat armour plate cut along a drawn outline (convex; metres along the first two axes of ax), t thick along the third."""
    M = np.array([X, Z, -Y]) if ax is None else np.asarray(ax, float); O = np.asarray(O, float); P = []; n = len(O); g = b.k.rng; step = step * 1.45 * SIZE[0] ** .6
    if sum(O[i][0] * O[(i + 1) % n][1] - O[(i + 1) % n][0] * O[i][1] for i in range(n)) < 0: O = O[::-1]
    for i in range(n):
        p, q = O[i], O[(i + 1) % n]; k = max(1, int(round(np.linalg.norm(q - p) / step))) if b.small else 1; P += [(p + (q - p) * j / k, i, j == 0) for j in range(k)]
    E = [unit(np.r_[O[(i + 1) % n] - O[i], 0])[:2] for i in range(n)]; I = []; out_ = np.array([p for p, _, _ in P])
    for p, i, corner in P:
        w = bev * (g.uniform(.55, 1.6) if b.small else 1.); nrm = np.array([-E[i][1], E[i][0]])
        if corner: a = np.array([-E[i - 1][1], E[i - 1][0]]); s = a + nrm; I.append(p + s / max(s @ nrm, .3) * w)
        else: I.append(p + nrm * w)
    I = np.array(I); m = len(P); at = lambda q, h: np.asarray(c, float) + q @ M[:2] + M[2] * h; layers(b, np.concatenate([at(I, t), at(I.mean(0)[None], t)]), [(m, i, (i + 1) % m) for i in range(m)], at(I, t), at(out_, t - bev * .75), at(out_, 0.), slot, M[2])


def ringband(b, p, n, r, h, w=.06, slot='brass', k=30):
    """A flat hoop round a drum: h high, w proud."""
    lathe(b, np.asarray(p, float) - unit(np.asarray(n, float)) * h / 2, n, [(r - .02, 0), (r + w * .7, 0), (r + w, h * .22), (r + w, h * .78), (r + w * .7, h), (r - .02, h)] if b.small else [(r, 0), (r + w, h * .2), (r + w, h * .8), (r, h)], slot, k)


def pipe(b, P, r, slot='brass', n=8, ends=True, k=12, rings=()):
    """A bent pipe with a collar at both ends and wherever rings (0..1) says."""
    C = curve(P, k); tube(b, C, r, slot, n)
    if not b.small: return
    for t in ([.02, .98] if ends else []) + list(rings): i = min(int(t * (len(C) - 1)), len(C) - 2); d = unit(C[i + 1] - C[i]); lathe(b, C[i] - d * r * .45, d, [(r, 0), (r * 1.45, 0), (r * 1.45, r * .9), (r, r * .9)], slot, 8)


def bars(b, P, d, r, slot='iron', n=7):
    """Round bars through the points P along the vector d."""
    for p in P: p = np.asarray(p, float); tube(b, [p, p + np.asarray(d, float) * .5, p + d], r, slot, n)


# ================================================================ Valve Guardian: a walking boiler

def valve_hull(b):
    lathe(b, (0, 0, 0), Z, [(.50, -.03), (.92, 0), (1.05, .10), (1.05, 1.68), (.98, 1.76)], 'dark', 20)
    lathe(b, (0, 0, 0), Z, [(.52, -.05), (.94, -.03), (1.10, .07), (1.13, .13), (1.13, .17), (1.05, .18)], 'iron', 30)
    # two courses of bent plates with broken joints; the lower one is open left and right of the nozzle: fire behind bars
    for z0, z1, off, skip in ((.27, .73, -22.5, (0, 1, 7)), (.87, 1.33, 0., ())):
        for i in range(8):
            if i in skip: continue
            a0, a1 = off + i * 45 + 1.3, off + i * 45 + 43.7; drumplate(b, 1.05, a0, a1, z0, z1, .075, 5)
            for a in (a0 + 4, a1 - 4): studs(b, [on(a, 1.122, z) for z in np.linspace(z0 + .07, z1 - .07, 4)], out(a), .026)
    drumplate(b, 1.05, -20, 20, .27, .73, .075, 4)
    for s in (1, -1):
        lathe_arc(b, 1.075, s * 24, s * 66, .28, .72, 'coals'); [tube(b, [on(s * a, 1.115, .24), on(s * a, 1.13, .50), on(s * a, 1.115, .76)], .030, 'iron', 7) for a in np.linspace(27, 63, 7)]; tube(b, [on(s * a, 1.128, .50) for a in np.linspace(23, 67, 7)], .024, 'iron', 6)
    for z in (.20, .80, 1.40):
        ringband(b, (0, 0, z), Z, 1.12, .125, .075, 'brass', 40); [stud(b, on(a, 1.193, z), out(a), .024, 'steel') for a in np.arange(7.5, 360, 15)]
        for a in (90, 270) if z < 1 else (45, 135, 225, 315): d = out(a); s_ = np.cross(Z, d); [bx(b, on(a, 1.21, z) + s_ * q * .045, (.05, .07, .15), 'brass', [s_, d, Z], .014) for q in (1, -1)]; rod(b, on(a, 1.225, z) - s_ * .11, on(a, 1.225, z) + s_ * .11, .021, 'steel', 7)
    # the domed lid: eight gores, a rib over every joint, a hand wheel on the hatch
    lathe(b, (0, 0, 1.46), Z, [(1.04, 0), (1.17, 0), (1.20, .05), (1.20, .13), (1.15, .18), (1.02, .20)], 'iron', 30); [nut(b, on(a, 1.135, 1.635), Z, .034) for a in np.arange(0, 360, 30)]
    dome = lambda a, e, h: np.stack([np.sin(np.radians(a)) * np.cos(np.radians(e)) * (1.06 + h), np.cos(np.radians(a)) * np.cos(np.radians(e)) * (1.06 + h), 1.63 + np.sin(np.radians(e)) * (.50 + h)], -1)
    lathe(b, (0, 0, 1.62), Z, [(1.05, 0), (.93, .22), (.70, .36), (.3, .47), (0, .49)], 'dark', 24)
    for i in range(8): shell(b, lambda u, v, h, i=i: dome(i * 45 + 2.5 + 40 * u, 4 + 62 * v, h), 3, 4, 'iron', .045, .024); C = np.array([dome(np.array([i * 45.]), np.array([e]), .035)[0] for e in np.linspace(2, 66, 5)]); tube(b, C, .034, 'brass', 5)
    lathe(b, (0, 0, 2.08), Z, [(.46, -.05), (.46, .03), (.40, .06), (.30, .065), (.30, .10), (.20, .12), (0, .125)], 'brass', 28); [nut(b, on(a, .38, 2.145), Z, .028) for a in np.arange(0, 360, 45)]
    torus(b, (0, 0, 2.255), Z, .20, .026, 'iron', 22, 7); [rod(b, (0, 0, 2.255), on(a, .20, 2.255), .018, 'iron', 6) for a in (0, 120, 240)]; rod(b, (0, 0, 2.18), (0, 0, 2.285), .042, 'steel', 8)
    # the gauge: brass housing, a lit dial with black strokes, a needle, domed glass
    c = A(0, 1.06, 1.25); lathe(b, c, Y, [(.43, -.06), (.43, .05), (.40, .075), (.385, .075), (.385, .13), (.36, .155), (.325, .155), (.305, .085)], 'brass', 28); lathe(b, c, Y, [(.31, .083), (0, .083)], 'core', 24, hard=True)
    for i in range(19):
        a = rad(-135 + i * 15); d = A(math.sin(a), 0, math.cos(a)); big = i % 3 == 0
        if big or b.small: bx(b, c + d * (.268 - .02 * big) + Y * .090, (.017 if big else .009, .010, .066 if big else .034), 'dark', [np.cross(Y, d), Y, d], .001)
    d = A(math.sin(rad(38)), 0, math.cos(rad(38))); bx(b, c + d * .085 + Y * .102, (.026, .010, .29), 'dark', [np.cross(Y, d), Y, d], .003, taper=(.25, 1)); lathe(b, c + Y * .09, Y, [(.05, 0), (.05, .02), (.03, .035), (0, .036)], 'brass', 14); bx(b, c + A(0, .092, -.17), (.15, .012, .05), 'dark', None, .003)
    lathe(b, c, Y, [(.325, .130), (.27, .160), (.15, .182), (0, .19)], 'glass', 20, hard=False); [nut(b, c + A(math.sin(rad(a)), 0, math.cos(rad(a))) * .405 + Y * .06, Y, .024) for a in np.arange(22.5, 360, 45)]
    # the nozzle under it: ribbed brass with fire in its throat
    c = A(0, 1.03, .50); d = unit(A(0, 1, .02)); lathe(b, c, d, [(.33, 0), (.33, .09), (.29, .12), (.275, .20), (.30, .215), (.30, .25), (.265, .265), (.25, .37), (.275, .385), (.275, .42), (.24, .435), (.225, .54), (.215, .60), (.27, .66), (.285, .73), (.27, .755), (.215, .755), (.195, .70), (.19, .60)], 'brass', 20); lathe(b, c, d, [(.20, .63), (0, .66)], 'coals', 14)
    [nut(b, c + d * .095 + A(math.sin(rad(a)), 0, math.cos(rad(a))) * .30, Y, .024) for a in np.arange(0, 360, 45)]
    # stacks, shoulder bearings, pipes, the seat of the valve
    for s in (1, -1):
        p, q = A(s * .45, -.30, 1.86), A(s * .45, -.35, 2.70); d = unit(q - p); L = np.linalg.norm(q - p); lathe(b, p, d, [(.22, -.12), (.24, 0), (.19, .05), (.158, .08), (.158, .34), (.185, .35), (.185, .41), (.158, .42), (.155, L - .12), (.205, L - .02), (.215, L + .05), (.19, L + .07), (.15, L + .05), (.135, L - .08)], 'iron', 16); lathe(b, p, d, [(.14, L - .02), (0, L - .06)], 'coals', 10); ringband(b, p + d * .60, d, .155, .05, .02, 'brass', 18); [nut(b, p + d * .03 + A(math.cos(a), math.sin(a), 0) * .205, Z, .02) for a in np.arange(6) * PI / 3]
        lathe(b, A(s * .98, .20, 1.30), X * s, [(.36, 0), (.36, .10), (.33, .14), (.25, .15), (.25, .20), (.22, .23), (.10, .235)], 'iron', 20); ringband(b, A(s * 1.09, .20, 1.30), X * s, .33, .05, .035, 'brass', 20); [nut(b, A(s * 1.125, .20 + math.cos(a) * .29, 1.30 + math.sin(a) * .29), X * s, .026) for a in np.arange(8) * PI / 4]
        pipe(b, [on(s * 118, .92, 1.80), on(s * 118, 1.16, 1.72), on(s * 120, 1.23, 1.40), on(s * 122, 1.23, .80), on(s * 124, 1.22, .40), on(s * 126, 1.08, .24)], .050, 'brass', 7, True, 12, (.40, .68)); pipe(b, [on(s * 134, .92, 1.80), on(s * 134, 1.14, 1.72), on(s * 134, 1.20, 1.45), on(s * 134, 1.20, 1.06), on(s * 134, 1.08, .98)], .034, 'steel', 6, True, 9)
    lathe(b, (0, -1.02, 1.05), -Y, [(.44, -.04), (.44, .07), (.40, .10), (.26, .11), (.22, .16), (.20, .30), (.12, .31)], 'iron', 20); [nut(b, A(math.cos(a) * .35, -1.13, 1.05 + math.sin(a) * .35), -Y, .032, 'brass') for a in np.arange(8) * PI / 4 + .39]; ringband(b, (0, -1.24, 1.05), Y, .205, .06, .035, 'brass', 20)


def lathe_arc(b, r, a0, a1, z0, z1, slot, k=8):
    """A bent sheet (the fire bed behind the bars)."""
    k = k if b.small else 3; V = np.array([on(a, r, z) for a in np.linspace(a0, a1, k + 1) for z in (z0, z1)]); F = np.array([(2 * i, 2 * i + 2, 2 * i + 3, 2 * i + 1) for i in range(k)]); n = np.cross(V[2] - V[0], V[3] - V[0]); b.wear(V, F if n @ out(a0) > 0 else F[:, ::-1], slot)


def valve_wheel(b):
    """The weak point: a hand wheel whose rim holds light between its clamps."""
    torus(b, (0, 0, 0), Y, .70, .062, 'gem', 36, 6)
    for i in range(12):
        a = i * PI / 6 + PI / 12; d = A(math.cos(a), 0, math.sin(a)); t = np.cross(Y, d); lathe(b, d * .70 - t * .060, t, [(.066, 0), (.095, .012), (.095, .108), (.066, .120)], 'brass', 8)
    for i in range(6):
        a = i * PI / 3; d = A(math.cos(a), 0, math.sin(a)); t = np.cross(Y, d); bx(b, d * .39, (.52, .070, .088), 'brass', [d, Y, t], .018, taper=None); bx(b, d * .39 - Y * .045, (.40, .02, .035), 'iron', [d, Y, t], .006); nut(b, d * .58 - Y * .036, -Y, .024); lathe(b, d * .60, d, [(.075, 0), (.095, .02), (.095, .05), (.07, .07)], 'brass', 8)
    lathe(b, (0, .10, 0), -Y, [(.13, 0), (.20, .02), (.215, .05), (.215, .11), (.19, .15), (.165, .16), (.155, .13)], 'brass', 24); [nut(b, A(math.cos(a) * .19, -.05, math.sin(a) * .19), -Y, .018) for a in np.arange(6) * PI / 3 + .5]; cutball(b, (0, -.05, 0), (.15, .10, .15), 9)


def cutball(b, p, r, n=10, slot='gem', seed=2):
    """A cut stone, round all over: every face flat."""
    n = n if b.small else max(6, n * 2 // 3); g = np.random.default_rng(seed); m = max(3, n // 2); V = [[0, 0, -1.]]; F = []
    for i in range(1, m): e = -PI / 2 + PI * i / m; V += [[math.cos(e) * math.cos(a), math.cos(e) * math.sin(a), math.sin(e)] for a in (np.arange(n) + .5 * (i % 2)) * 2 * PI / n]
    V.append([0, 0, 1.]); V = np.array(V); V *= 1 + g.uniform(-.035, .035, (len(V), 1)); k = len(V) - 1
    for j in range(n): F += [(0, 1 + (j + 1) % n, 1 + j), (k, k - n + j, k - n + (j + 1) % n)]
    for i in range(m - 2):
        for j in range(n): o, q, j1 = 1 + i * n, 1 + (i + 1) * n, (j + 1) % n; F += [(o + j, o + j1, q + j), (o + j1, q + j1, q + j)] if i % 2 else [(o + j, o + j1, q + j1), (o + j, q + j1, q + j)]
    kp.cut(b, np.asarray(p, float) + V[:, [0, 2, 1]] * r, F, slot)


def valve_arm(b):
    e = A(.2, .55, -.60); d = unit(e); s = unit(np.cross(d, X)); ball(b, (0, 0, 0), .235, 'steel', 12)
    dome = lambda a, h_, h: np.stack([np.sin(np.radians(h_)) * (.27 + h), np.cos(np.radians(h_)) * np.sin(np.radians(a)) * (.27 + h), np.cos(np.radians(h_)) * np.cos(np.radians(a)) * (.27 + h)], -1)
    for a0, a1 in ((-78, -27), (-25, 25), (27, 78)): shell(b, lambda u, v, h: dome(a0 + (a1 - a0) * u, -8 + 74 * v, h), 3, 3, 'iron', .05, .022)
    lathe(b, (.24, 0, 0), X, [(.13, -.03), (.13, .05), (.10, .08), (0, .085)], 'brass', 16); torus(b, (0, 0, 0), X, .275, .026, 'brass', 20, 5)
    lathe(b, d * .12, d, [(.12, 0), (.17, .10), (.17, .16), (.145, .18), (.145, .40), (.17, .42), (.17, .50), (.13, .56), (.12, .70)], 'iron', 14); [ringband(b, d * z, d, .15, .05, .035, 'brass', 14) for z in (.24, .60)]
    for q in (1, -1): o = s * .20 + X * q * .05; rod(b, d * .18 + o, d * .46 + o, .042, 'iron', 9); rod(b, d * .44 + o, d * .70 + o * .9, .024, 'bare', 8)
    lathe(b, e - X * .19, X, [(.10, 0), (.19, .01), (.205, .04), (.205, .34), (.19, .37), (.10, .38)], 'iron', 16); [ringband(b, e + X * q * .13, X, .195, .05, .025, 'brass', 16) for q in (1, -1)]; [nut(b, e + X * q * .19, X * q, .05, 'brass') for q in (1, -1)]


def valve_fore(b):
    d = unit(A(0, .75, -.10)); u = unit(np.cross(X, d)); lathe(b, (0, 0, 0), d, [(.10, 0), (.13, .06), (.14, .12), (.185, .20), (.195, .30), (.18, .52), (.16, .60)], 'dark', 18); M = [X, d, u]
    for i in range(4): a0 = i * 90 + 4; shell(b, lambda p, q, h, a0=a0: d * (.17 + .42 * q)[:, None] + (np.cos(np.radians(a0 + 82 * p)) * (.185 - .02 * q + h))[:, None] * X + (np.sin(np.radians(a0 + 82 * p)) * (.185 - .02 * q + h))[:, None] * u, 4, 1, 'iron', .035, .018); a = rad(a0 + 41); w = X * math.cos(a) + u * math.sin(a); studs(b, [d * .22 + w * .222, d * .53 + w * .205], w, .018)
    ringband(b, d * .66, d, .165, .11, .045, 'brass', 22); [nut(b, d * .66 + (X * math.cos(a) + u * math.sin(a)) * .205, X * math.cos(a) + u * math.sin(a), .02) for a in np.arange(8) * PI / 4]
    lathe(b, d * .72, d, [(.15, 0), (.175, .02), (.17, .05), (.15, .05), (.145, .02)], 'iron', 18); lathe(b, d * .72, d, [(.15, .025), (0, .025)], 'coals', 14)
    for q in (1, -1):   # a pair of heavy jaws
        for z in (.075, -.075):
            P = [d * .66 + X * q * .16 + u * z, d * .80 + X * q * .215 + u * z, d * .96 + X * q * .19 + u * z, d * 1.10 + X * q * .075 + u * z]; C = curve(P, 7 if b.small else 4); T = np.gradient(C, axis=0); L = [np.array([c + np.cross(unit(t), u) * k0 * w + u * k1 * .052 for k0, k1 in ((1, 1), (-1, 1), (-1, -1), (1, -1))]) for c, t, w in zip(C, T, np.linspace(.062, .034, len(C)))]; ar.loops(b, L, 'iron', None)
        rod(b, d * .82 + X * q * .205 - u * .15, d * .82 + X * q * .205 + u * .15, .042, 'brass', 9); [bx(b, d * z + X * q * w, (.03, .05, .20), 'bare', M, .008) for z, w in ((.93, .13), (1.02, .085))]


def valve_leg(b):
    ball(b, (0, 0, 0), .225, 'steel', 12); lathe(b, (.14, 0, 0), X, [(.17, 0), (.17, .06), (.14, .10), (0, .105)], 'brass', 16); lathe(b, (-.14, 0, 0), -X, [(.15, 0), (.15, .06), (0, .08)], 'iron', 14); nut(b, (.245, 0, 0), X, .04)
    bx(b, (0, 0, -.42), (.24, .24, .80), 'dark', None, .03); O = [(-.13, -.24), (.13, -.24), (.175, .08), (.12, .20), (-.12, .20), (-.175, .08)]; panel(b, O, .06, (0, .115, -.22), [-X, Z, Y], .022); panel(b, O, .05, (0, -.115, -.22), None, .022)
    for q in (1, -1): panel(b, [(-.13, -.30), (.13, -.30), (.15, .10), (-.15, .10)], .05, (q * .115, 0, -.22), [Y * q, Z, X * q], .02); studs(b, [A(q * .165, y, z) for y in (-.10, .10) for z in (-.15, -.33, -.47)], X * q, .018)
    studs(b, [A(x, .175, z) for x in (-.10, .10) for z in (-.10, -.40)], Y, .02); ringband(b, (0, 0, -.52), Z, .165, .09, .045, 'brass', 18); lathe(b, (0, 0, -.60), Z, [(.13, -.20), (.15, -.10), (.165, 0), (.165, .05)], 'iron', 16)
    for q in (1, -1): rod(b, (q * .13, -.17, -.20), (q * .13, -.19, -.52), .035, 'iron', 8); rod(b, (q * .13, -.185, -.50), (q * .12, -.17, -.80), .020, 'bare', 7)
    rod(b, (-.19, 0, -.78), (.19, 0, -.78), .085, 'brass', 14, .2); foot(b, .56, .72, .06, -.95)


def foot(b, w, l, y, z, h=.27):
    """A heavy iron foot: a thick sole, two broad toes, a heel and an instep plate. z is the ground."""
    k = h / .20; bx(b, (0, y, z + .03 * k), (w, l, .06 * k), 'iron', None, .02 * k); bx(b, (0, y - l * .08, z + .125 * k), (w * .80, l * .58, .15 * k), 'iron', None, .035 * k, taper=(.72, .66))
    for q in (1, -1): bx(b, (q * w * .245, y + l * .33, z + .092 * k), (w * .45, l * .34, .17 * k), 'iron', kp.turn(X, 7), .036 * k, taper=(.80, .62)); nut(b, (q * w * .245, y + l * .30, z + .176 * k), Z, .026 * k, 'brass'); bx(b, (q * w * .245, y + l * .485, z + .05 * k), (w * .36, .05 * k, .07 * k), 'bare', None, .015 * k)
    bx(b, (0, y - l * .40, z + .09 * k), (w * .62, l * .18, .14 * k), 'iron', None, .03 * k, taper=(.85, .7)); studs(b, [A(q * w * .44, y + l * t, z + .075 * k) for q in (1, -1) for t in (-.38, -.13, .12)], Z, .018 * k)


VALVE = {'hull': (valve_hull, .55), 'valve': (valve_wheel, .3), 'arm': (valve_arm, .3), 'fore': (valve_fore, .25), 'leg': (valve_leg, .3)}
VALVE_AT = [('hull', (0, 0, .95), 0), ('valve', (0, -1.42, 2.0), 0), ('arm', (1.22, .2, 2.25), 0), ('arm', (-1.22, .2, 2.25), 1), ('fore', (1.42, .75, 1.65), 0), ('fore', (-1.42, .75, 1.65), 1), ('leg', (.8, .55, .95), 0), ('leg', (.8, -.55, .95), 0), ('leg', (-.8, .55, .95), 1), ('leg', (-.8, -.55, .95), 1)]

BOSSES = {'valve': (VALVE, VALVE_AT, .054)}
try:
    import kit_bosses_big as big; BOSSES.update(big.BOSSES)
    import kit_bosses_walk as walk; BOSSES.update(walk.BOSSES)
except ImportError as e: print('NOTE only the first boss:', e)


def buried(V, T, sl, slots, near=.05, rays=14):
    """Triangles nobody can ever see: every ray from seven places on them starts inside another solid or stops at once."""
    from mathutils.bvhtree import BVHTree
    solid = ~np.isin(sl, [i for i, n in enumerate(slots) if n == 'glass']); S = T[solid]; bv = BVHTree.FromPolygons([Vector(v) for v in V], [tuple(int(i) for i in t) for t in S]); cast = bv.ray_cast; P = V[T]; n = np.cross(P[:, 1] - P[:, 0], P[:, 2] - P[:, 0]); n /= np.linalg.norm(n, axis=1, keepdims=True) + 1e-12; c = P.mean(1)
    up = np.where(np.abs(n[:, 2:]) < .9, np.array([[0, 0, 1.]]), np.array([[1., 0, 0]])); x = np.cross(up, n); x /= np.linalg.norm(x, axis=1, keepdims=True); y = np.cross(n, x); z = .06 + .92 * (np.arange(rays) + .5) / rays; f = np.arange(rays) * 2.39996; L = np.stack([np.sqrt(1 - z * z) * np.cos(f), np.sqrt(1 - z * z) * np.sin(f), z], 1); hid = np.zeros(len(T), bool)
    for i in range(len(T)):
        D = [Vector(d) for d in L[:, :1] * x[i] + L[:, 1:2] * y[i] + L[:, 2:] * n[i]]; o = c[i] + n[i] * .002; ok = True
        for q in (c[i], *(P[i] * .55 + c[i] * .45), *(P[i] * .92 + c[i] * .08)):
            p = Vector(q + n[i] * .002)
            for d in D:
                r = cast(p, d)
                if r[3] is None or (r[1].dot(d) < 0 and r[3] > near): ok = False; break
            if not ok: break
        hid[i] = ok
    return hid


def tips(V, T, sl, pc, slots, uv):
    """Where a point lies on its crystal, 0 at the foot and 1 at the tip, as the second uv: the game draws the foot milky and the tip clear."""
    uv = np.array(uv, float)
    if 'crystal' not in slots: return uv
    mine = sl == list(slots).index('crystal')
    for c in np.unique(pc[mine]):
        i = np.unique(T[mine & (pc == c)]); P = V[i] - V[i].mean(0); ax = np.linalg.svd(P, full_matrices=False)[2][0]; h = P @ ax; t = (h - h.min()) / max(np.ptp(h), 1e-6); r = np.linalg.norm(P - np.outer(h, ax), axis=1); uv[i, 1] = 1 - t if r[t > .8].mean() > r[t < .2].mean() else t
    return uv


def make(boss, name, folder, samples=16):
    """Builds both levels of a part, bakes its shade and writes the file."""
    fn, reach = BOSSES[boss][0][name]; res = []; SIZE[0] = max(BOSSES[boss][2], .034) / .054
    for lod in range(2):
        k = Kit(3, lod); b = B(k); fn(b); V, T, rnd, sm, sl, uv, pc = k.arrays(); nm = np.concatenate(k.nm); e = np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]]); ok = np.linalg.norm(e, axis=1) > 1e-8; T, sm, sl, pc, e = T[ok], sm[ok], sl[ok], pc[ok], e[ok]
        N, _n = kitlib._corner(V, T, sm); own = np.isfinite(nm[T[:, 0], 0]); N[own] = nm[T[own]]; N = np.nan_to_num(N); see = ~buried(V, T, sl, k.slots, near=BOSSES[boss][3] if len(BOSSES[boss]) > 3 else .05); T, sm, sl, pc, e, N = T[see], sm[see], sl[see], pc[see], e[see], N[see]; _a, w = kitlib.bake(V, T, N, .02, 1, False, pc); a = kp.shade(V, T, N, reach, samples if lod == 0 else 8, pc)
        ln = np.max([np.linalg.norm(V[T[:, i]] - V[T[:, (i + 1) % 3]], axis=1) for i in range(3)], 0); thin = np.linalg.norm(e, axis=1) / ln; base = rnd[T]; fix = base >= FIX; P = V[T].reshape(-1, 3)
        rim = base > RIM - 1; base = np.where(rim, np.array([TONE.get(q, .5) for q in k.slots])[sl][:, None], np.where(base >= FIX, base - FIX, base)); fix &= ~rim; edge = rim | ((thin < BOSSES[boss][2])[:, None] & (w.max(1) > .60)[:, None] & ~fix & (lod == 0)); ei = np.argmax([np.linalg.norm(V[T[:, i]] - V[T[:, (i + 1) % 3]], axis=1) for i in range(3)], 0); q_ = np.sort(np.stack([T[np.arange(len(T)), ei], T[np.arange(len(T)), (ei + 1) % 3]], 1), 1); _, g_ = np.unique(q_[:, 0] * len(V) + q_[:, 1], return_inverse=True); g_ = g_.ravel(); no = np.zeros(g_.max() + 1, bool); np.logical_or.at(no, g_, ~edge[:, 0]) if edge.shape[1] == 1 else np.logical_or.at(no, g_, ~edge.any(1)); edge = edge & ~no[g_][:, None]; chip = np.clip(.62 + 1.9 * kitlib.fbm(P, 3.1, 3, 4), .06, 1).reshape(-1, 3); blot = np.clip(1. + .55 * kitlib.fbm(P, 1.3, 3, 9), .6, 1.5).reshape(-1, 3); tone = np.where(edge, base + (1 - base) * chip * (1. if lod == 0 else .6), base * blot)
        C = np.ones((len(T), 3, 4)); C[..., 0] = np.clip(tone * (.30 + .70 * a ** 1.15), 0, 1); C[..., 1] = np.where(edge | (base > .9), .95, .56) if lod == 0 else .75; C[..., 2] = .35; res.append((V, T, N, C, sl, k.slots, tips(V, T, sl, pc, k.slots, uv)))
    os.makedirs(folder, exist_ok=True); p = os.path.join(folder, 'boss_%s_%s.bytes' % (boss, name)); kitlib.write(p, res); count(p, boss, name); lo, hi = res[0][0].min(0), res[0][0].max(0)
    print('PART', boss, name, 'tris', [len(r[1]) for r in res], 'kb', os.path.getsize(p) // 1024, 'lo', lo.round(2), 'hi', hi.round(2), k.slots, flush=True); return res


PTS = {}


def count(path, boss, name):
    """Reads back how many points each level really has."""
    import struct; d = open(path, 'rb').read(); o = 8
    for l in range(struct.unpack_from('<i', d, 4)[0]):
        nv, ns = struct.unpack_from('<ii', d, o); o += 8; k = 0
        for _ in range(ns): n = struct.unpack_from('<i', d, o)[0]; o += 4 + n; k += struct.unpack_from('<i', d, o + 4)[0]; o += 8
        o += nv * 24 + k * 4; PTS[(boss, name, l)] = nv


WHO = ['']; INNER = [None]
COLOUR = dict(iron=(.50, .51, .53), brass=(.60, .41, .17), gild=(.80, .56, .20), stone=(.36, .35, .33), root=(.20, .135, .085), moss=(.17, .23, .06))


def paint(slot):
    """Stand-ins for the game's surfaces, only for the pictures."""
    m = bpy.data.materials.new(slot); m.use_nodes = True; t = m.node_tree; q = t.nodes['Principled BSDF']; new = t.nodes.new; link = t.links.new; at = new('ShaderNodeVertexColor'); at.layer_name = 'c'; sep = new('ShaderNodeSeparateColor'); link(at.outputs[0], sep.inputs[0])
    co = new('ShaderNodeTexCoord'); no = new('ShaderNodeTexNoise'); no.inputs['Scale'].default_value = 5; no.inputs['Detail'].default_value = 8; link(co.outputs['Object'], no.inputs['Vector'])
    if slot in COLOUR:
        k = new('ShaderNodeMath'); k.operation = 'MULTIPLY_ADD'; link(sep.outputs[0], k.inputs[0]); k.inputs[1].default_value, k.inputs[2].default_value = .74 * .92, .26 * .92; n2 = new('ShaderNodeMapRange'); link(no.outputs[0], n2.inputs[0]); n2.inputs[3].default_value, n2.inputs[4].default_value = .62, 1.35; mu = new('ShaderNodeMath'); mu.operation = 'MULTIPLY'; link(k.outputs[0], mu.inputs[0]); link(n2.outputs[0], mu.inputs[1])
        mix = new('ShaderNodeVectorMath'); mix.operation = 'SCALE'; mix.inputs[0].default_value = COLOUR[slot]; link(mu.outputs[0], mix.inputs['Scale']); link(mix.outputs[0], q.inputs['Base Color']); q.inputs['Metallic'].default_value = .92 if slot in ('iron', 'brass', 'gild') else 0.; n2.inputs[3].default_value, n2.inputs[4].default_value = (.62, 1.35) if slot in ('iron', 'brass', 'gild') else (.35, 1.6); r = new('ShaderNodeMapRange'); link(no.outputs[0], r.inputs[0]); r.inputs[3].default_value, r.inputs[4].default_value = .30, .62; link(r.outputs[0], q.inputs['Roughness'])
        bu = new('ShaderNodeBump'); bu.inputs['Strength'].default_value = .12 if slot in ('iron', 'brass', 'gild') else .75; link(no.outputs[0], bu.inputs['Height']); link(bu.outputs[0], q.inputs['Normal'])
    elif slot == 'crystal':
        c = (.78, .72, .95, 1) if WHO[0] == 'castellan' else (.20, .62, .62, 1); q.inputs['Base Color'].default_value = c; q.inputs['Roughness'].default_value = .10; q.inputs['Emission Color'].default_value = c; q.inputs['Emission Strength'].default_value = .16; q.inputs['Coat Weight'].default_value = .6
    elif slot == 'heart': c = (.72, .58, 1, 1) if WHO[0] == 'castellan' else (.15, 1, .90, 1); q.inputs['Base Color'].default_value = c; q.inputs['Emission Color'].default_value = c; q.inputs['Emission Strength'].default_value = 2.2; q.inputs['Roughness'].default_value = .2
    elif slot == 'glass': q.inputs['Base Color'].default_value = (.8, .9, .95, 1); q.inputs['Roughness'].default_value = .05; q.inputs['Alpha'].default_value = .16
    else:
        cr = new('ShaderNodeValToRGB'); link(no.outputs[0], cr.inputs[0]); hot = (1, .36, .08, 1) if slot == 'coals' else (1, .60, .22, 1); cr.color_ramp.elements[0].position, cr.color_ramp.elements[1].position = (.38, .62) if slot == 'coals' else (0, 1); cr.color_ramp.elements[0].color = (.10, .012, .002, 1) if slot == 'coals' else hot; cr.color_ramp.elements[1].color = hot; link(cr.outputs[0], q.inputs['Emission Color']); q.inputs['Emission Strength'].default_value = 3.2; q.inputs['Base Color'].default_value = (.05, .04, .04, 1)
    return m


def stage(low, high, view, px, py, eye=1.7, far=2.6, spp=24, lens=50):
    """Floor, sky, three lamps and a camera at the height of the player's eyes."""
    sc = bpy.context.scene; look = Vector((0, 0, (low[2] + high[2]) / 2)); k = float(max(high - low)) * .62; fl = bpy.data.meshes.new('f'); fl.from_pydata([(-60, -60, 0), (60, -60, 0), (60, 60, 0), (-60, 60, 0)], [], [(0, 1, 2, 3)]); sc.collection.objects.link(bpy.data.objects.new('f', fl)); m = bpy.data.materials.new('fl'); m.use_nodes = True; q = m.node_tree.nodes['Principled BSDF']; q.inputs['Base Color'].default_value = (.15, .15, .155, 1); q.inputs['Roughness'].default_value = .5; fl.materials.append(m)
    wo = bpy.data.worlds.new('w'); sc.world = wo; wo.use_nodes = True; wo.node_tree.nodes['Background'].inputs[0].default_value = (.30, .31, .33, 1)
    for loc, e, sz, col in (((1.7, 2.3, 2.7), 60, .9, (1, .95, .88)), ((-2.5, 1.5, 1.5), 26, 1.4, (.75, .85, 1)), ((-.6, -2.4, 2.3), 60, 1., (.85, .9, 1))): l = bpy.data.lights.new('l', 'AREA'); l.energy = e * k * k; l.size = sz * k; l.color = col; o = bpy.data.objects.new('l', l); o.location = Vector(loc) * k + look; o.rotation_euler = (look - o.location).to_track_quat('-Z', 'Y').to_euler(); sc.collection.objects.link(o)
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.lens = lens; v = Vector((view[0], view[1], 0)).normalized() * k * far; cam.location = (v.x, v.y, eye); cam.rotation_euler = (look - cam.location).to_track_quat('-Z', 'Y').to_euler()
    sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = spp; sc.cycles.use_denoising = True; sc.render.threads_mode = 'FIXED'; sc.render.threads = 4; sc.cycles.max_bounces = 4; sc.render.resolution_x, sc.render.resolution_y = px, py; sc.view_settings.view_transform = 'Standard'; sc.render.image_settings.file_format = 'JPEG'; sc.render.image_settings.quality = 90; return cam, look, k * far


def lay(r, at, mirror, skins, yaw=0.):
    """Puts one built part into the picture."""
    V, T, N, C, sl, names, uv = r; M = np.array([-1 if mirror else 1, 1, 1.]); V = V * M + np.asarray(at, float); N = N * M; T2 = T[:, ::-1] if mirror else T; me = bpy.data.meshes.new('m'); me.from_pydata(V.tolist(), [], T2.tolist()); me.update(); me.polygons.foreach_set('use_smooth', [True] * len(T)); a = me.color_attributes.new('c', 'FLOAT_COLOR', 'CORNER'); a.data.foreach_set('color', (C[:, ::-1] if mirror else C).reshape(-1, 4).astype(np.float32).ravel())
    for n in names: me.materials.append(skins.setdefault(n, None) or skins.update({n: paint(n)}) or skins[n])
    me.polygons.foreach_set('material_index', sl.astype(np.int32)); me.normals_split_custom_set((N[:, ::-1] if mirror else N).reshape(-1, 3).tolist()); bpy.context.scene.collection.objects.link(bpy.data.objects.new('o', me)); return V.min(0), V.max(0)


def picture(boss, res, folder, views=(('front', (.55, 1)), ('back', (-.6, -1))), px=900, spp=24, lod=0):
    for o in list(bpy.data.objects): bpy.data.objects.remove(o, do_unlink=True)
    skins = {}; WHO[0] = boss; box = [lay(res[n][lod], at, mir, skins) for n, at, mir in BOSSES[boss][1] if n in res] + ([lay(sys.modules['kit_bosses_walk'].plain(INNER[0]), (0, 0, 0), 0, skins)] if INNER[0] else []); lo, hi = np.min([q[0] for q in box], 0), np.max([q[1] for q in box], 0); cam = None
    for tag, v in views:
        if cam is None: cam, look, away = stage(lo, hi, v, px, int(px * 1.05), spp=spp)
        w = Vector((v[0], v[1], 0)).normalized() * away; cam.location = (w.x, w.y, 1.7); cam.rotation_euler = (look - cam.location).to_track_quat('-Z', 'Y').to_euler(); bpy.context.scene.render.filepath = os.path.join(folder, '%s_%s.jpg' % (boss, tag)); bpy.ops.render.render(write_still=True)


if __name__ == '__main__':
    import time
    a = sys.argv[sys.argv.index('--') + 1:]; todo = [x for x in a[2:] if not x.startswith('+')] or list(BOSSES); only = [x[6:].split(',') for x in a if x.startswith('+only=')]
    for boss in todo:
        t = time.time(); res = {}
        INNER[0] = None
        if boss in ('castellan', 'sovereign'): INNER[0] = sys.modules['kit_bosses_walk'].body(boss, os.path.join(os.path.dirname(os.path.normpath(a[0])), 'Beasts', dict(castellan='veilglass_castellan', sovereign='stormroot_sovereign')[boss] + '.bytes'))
        for n in BOSSES[boss][0]:
            if only and n not in only[0]: continue
            try: res[n] = make(boss, n, a[0], 6 if '+fast' in a else 16)
            except Exception as e: import traceback; print('FAIL', boss, n, repr(e), traceback.format_exc()[-1200:], flush=True)
        whole = [sum(len(res[n][l][1]) for n, _, _ in BOSSES[boss][1] if n in res) for l in (0, 1)]; print('BOSS', boss, 'triangles near and far', whole, 'points', [sum(PTS[(boss, n, l)] for n, _, _ in BOSSES[boss][1] if n in res) for l in (0, 1)], 'kb', sum(os.path.getsize(os.path.join(a[0], 'boss_%s_%s.bytes' % (boss, n))) for n in res) // 1024, 'seconds', round(time.time() - t), flush=True)
        if a[1] != '-': picture(boss, res, a[1], spp=12 if '+fast' in a else 28); picture(boss, res, a[1], (('far', (.55, 1)),), 420, 12, 1); print('PICTURE', boss, round(time.time() - t), flush=True)
    print('DONE', flush=True)
