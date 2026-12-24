"""Parts of the two great machines for kit_bosses.py: the Vaultbreaker (a furnace on four legs with hammer arms and a vault door over its
core) and the Kiln Regent (a throned furnace king). The same rules and slots as there; one function per part, on the old pivots."""
import math, sys
import numpy as np
M_ = sys.modules.get('kit_bosses') or sys.modules['__main__']
for n in ('B', 'nut', 'stud', 'studs', 'shell', 'drumplate', 'panel', 'ringband', 'pipe', 'bars', 'lathe_arc', 'cutball', 'foot', 'on', 'out', 'row', 'lathe', 'rod', 'ball', 'torus', 'bx', 'tube', 'curve', 'X', 'Y', 'Z', 'A', 'rad', 'unit', 'kp', 'ar', 'PI'): globals()[n] = getattr(M_, n)


def spandrel(b, O, x0, x1, z0, z1, y, slot='iron'):
    """The wall round an opening: from its outline O (across, up) to a square."""
    O = np.asarray(O, float); c = O.mean(0); d = O - c; k = np.min([np.where(d[:, 0] > 0, (x1 - c[0]) / np.maximum(d[:, 0], 1e-6), (x0 - c[0]) / np.minimum(d[:, 0], -1e-6)), np.where(d[:, 1] > 0, (z1 - c[1]) / np.maximum(d[:, 1], 1e-6), (z0 - c[1]) / np.minimum(d[:, 1], -1e-6))], 0); W = c + d * k[:, None]; n = len(O); V = np.array([(x, y, z) for x, z in np.concatenate([O, W])]); F = np.array([(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)]); g = np.cross(V[F[2, 1]] - V[F[2, 0]], V[F[2, 2]] - V[F[2, 0]]); b.wear(V, F if g[1] > 0 else F[:, ::-1], slot)
    for i in range(n):        # the corners of the square, where two rays leave through different sides
        p, q = W[i], W[(i + 1) % n]; up = lambda w: min(abs(w[0] - x0), abs(w[0] - x1)) < 1e-6
        if up(p) != up(q) and abs(p[0] - q[0]) > 1e-4 and abs(p[1] - q[1]) > 1e-4: k_ = (p[0], q[1]) if up(p) else (q[0], p[1]); T = np.array([(x, y, z) for x, z in (p, k_, q)]); g = np.cross(T[1] - T[0], T[2] - T[0]); b.wear(T if g[1] > 0 else T[::-1], np.array([(0, 1, 2)]), slot)


def prism(b, prof, slot, n=8, p=(0, 0, 0)):
    """A turned part with n flat sides, one of them straight to the front; prof = (distance of the flats, height)."""
    a = (np.arange(n) + .5) * 2 * PI / n; k = 1 / math.cos(PI / n); L = [np.stack([np.sin(a) * r * k, np.cos(a) * r * k, np.full(n, z)], 1) + np.asarray(p, float) for r, z in prof]; ar.loops(b, L, slot, None)


def gothic(w, h, k=6):
    """Outline of a pointed arch, w wide and h high, standing on (0, 0)."""
    r = w; s = h - r * math.sin(math.acos(.5)); a = np.linspace(0, math.acos(.5), k); R = [(-w / 2 + r * math.cos(t), s + r * math.sin(t)) for t in a]; return np.array([(-w / 2, 0), (w / 2, 0)] + R + [(-x, y) for x, y in R[::-1][1:]])


def framed(b, O, wide, t, deep, c, ax, slot='brass', fill='coals', bev=.03):
    """A raised frame round an opening with its reveal, and something at the bottom of it."""
    O = np.asarray(O, float); M = np.asarray(ax, float); m = O.mean(0); n = len(O); at = lambda q, h: np.asarray(c, float) + q @ M[:2] + M[2] * h; E = np.roll(O, -1, 0) - O; E /= np.linalg.norm(E, axis=1, keepdims=True); N = np.stack([E[:, 1], -E[:, 0]], 1); s = N + np.roll(N, 1, 0); W = O + s / np.maximum((s * N).sum(1, keepdims=True), .3) * wide; i_ = O + (W - O) * .2; o_ = O + (W - O) * .8
    L = [at(W, -.02), at(W, t - bev), at(o_, t), at(i_, t), at(O, t - bev), at(O, -deep)]; V = np.concatenate(L); F = np.array([(j * n + i, j * n + (i + 1) % n, (j + 1) * n + (i + 1) % n, (j + 1) * n + i) for j in range(5) for i in range(n)]); q = V[F[2 * n]]; g = np.cross(q[1] - q[0], q[2] - q[0]); up = g @ M[2] > 0; b.wear(V, F if up else F[:, ::-1], slot)
    if fill: V = np.concatenate([at(O, -deep + .01), [at(m[None], -deep + .01)[0]]]); F = np.array([(n, i, (i + 1) % n) for i in range(n)]); g = np.cross(V[0] - V[n], V[1] - V[n]); b.wear(V, F if g @ M[2] > 0 else F[:, ::-1], fill)


FRONT, BACK = [-X, Z, Y], [X, Z, -Y]      # axes of a plate seen from the front and from behind (across, up, out)


def side(s): return [Y * s, Z, X * s]


# ================================================================ Vaultbreaker

def vault_hull(b):
    bx(b, (0, 0, 0), (2.72, 4.1, 1.86), 'dark', None, .05)
    for s in (1, -1):
        for y in (-2.06, -1.04, 0, 1.04, 2.06): bx(b, (s * 1.42, y, 0), (.20, .20, 1.96), 'iron', None, .045); studs(b, [A(s * 1.525, y, z) for z in (-.84, -.62, -.40, .42, .62, .84)], X * s, .034)
        for i in range(4):
            y = -1.55 + i * 1.033; a = kp.turn(Y, -s * 7); ax = np.array(side(s)) @ a; panel(b, [(-.40, -.30), (.40, -.30), (.40, .24), (.28, .36), (-.28, .36), (-.40, .24)], .10, (s * 1.37, y, .60), ax, .05); panel(b, [(-.40, -.36), (.40, -.36), (.40, .34), (-.40, .34)], .10, (s * 1.40, y, -.53), side(s), .05)
            studs(b, [A(s * 1.505, y + u * .32, z) for u in (-1, 0, 1) for z in (-.81, -.26)], X * s, .032); studs(b, [A(s * 1.47, y + u * .33, .38) for u in (-1, 1)], X * s, .032)
        bx(b, (s * 1.54, 0, -1.0), (.17, 4.36, .17), 'iron', None, .045); [nut(b, A(s * 1.63, y, -1.0), X * s, .05) for y in np.linspace(-1.95, 1.95, 7)]
        tube(b, row(A(s * 1.50, -2.16, 1.03), A(s * 1.50, 2.16, 1.03), 2), .060, 'brass', 8); [lathe(b, (s * 1.50, y - .05, 1.03), Y, [(.06, 0), (.095, .01), (.095, .09), (.06, .10)], 'brass', 8) for y in (-2.06, -1.04, 0, 1.04, 2.06)]
        panel(b, [(-.31, -1.9), (.31, -1.9), (.31, 1.9), (-.31, 1.9)], .06, (s * 1.12, .05, .96), [X, Y, Z], .035); studs(b, [A(s * 1.12 + u * .25, y, 1.02) for u in (-1, 1) for y in np.linspace(-1.7, 1.75, 6)], Z, .03)
        pipe(b, [(s * 1.10, -2.0, 1.02), (s * 1.10, -2.0, 1.22), (s * 1.10, -1.5, 1.24), (s * 1.10, .2, 1.24), (s * 1.02, .75, 1.24), (s * .80, .95, 1.10)], .070, 'brass', 7, True, 10, (.45,)); pipe(b, [(s * .95, -2.10, .95), (s * .98, -2.30, .70), (s * 1.02, -2.32, .2), (s * 1.02, -2.32, -.5), (s * .98, -2.12, -.86)], .065, 'brass', 7, True, 9, (.5,))
        # corner armour, cheeks beside the vault door
        panel(b, [(-.24, -.95), (.24, -.95), (.24, .72), (.10, .92), (-.24, .92)], .09, (s * 1.22, -2.10, 0), BACK, .045); panel(b, [(-.30, -.98), (.30, -.98), (.30, .30), (-.30, .30)], .12, (s * 1.20, 2.10, -.05), FRONT, .05); studs(b, [A(s * 1.20 + u * .22, 2.225, z) for u in (-1, 1) for z in (-.90, -.62, -.34, -.06)], Y, .034); studs(b, [A(s * 1.22 + u * .16, -2.195, z) for u in (-1, 1) for z in (-.82, -.4, .02, .44)], -Y, .032)
        for y0, k in ((-1.6, 0), (-.9, 1)):
            p, q = A(s * .6, y0, .95), A(s * .6, y0 - .15, 2.28); d = unit(q - p); L = np.linalg.norm(q - p); lathe(b, p, d, [(.30, 0), (.30, .18), (.25, .22), (.195, .25), (.195, .62), (.225, .64), (.225, .74), (.195, .76), (.19, L - .22), (.245, L - .06), (.265, L + .03), (.24, L + .07), (.19, L + .05), (.165, L - .10)], 'iron', 14); lathe(b, p, d, [(.175, L - .03), (0, L - .09)], 'coals', 10); ringband(b, p + d * .46, d, .19, .07, .03, 'brass', 14)
    # the boiler on the back, four hoops, a domed front with a hand wheel
    lathe(b, (0, -2.0, .96), Y, [(0, -.10), (.34, -.08), (.50, .02), (.56, .12), (.56, 3.10), (.52, 3.22), (.38, 3.34), (0, 3.42)], 'iron', 22); [ringband(b, (0, y, .96), Y, .555, .12, .05, 'brass', 22) for y in (-1.86, -1.25, -.30, .62)]
    for a in np.arange(-60, 61, 20): studs(b, [A(math.sin(rad(a)) * .565, y, .96 + math.cos(rad(a)) * .565) for y in (-.86, .10)], out(0) * 0 + A(math.sin(rad(a)), 0, math.cos(rad(a))), .028)
    lathe(b, (0, .18, 1.51), Z, [(.24, -.08), (.24, .05), (.20, .08), (.12, .09), (0, .10)], 'brass', 18); torus(b, (0, .18, 1.68), Z, .17, .024, 'iron', 16, 6); [rod(b, (0, .18, 1.68), A(math.cos(a) * .17, .18 + math.sin(a) * .17, 1.68), .017, 'iron', 6) for a in (0, 2.1, 4.2)]; rod(b, (0, .18, 1.58), (0, .18, 1.71), .036, 'steel', 7)
    # furnace mouth at the back: a frame, thick bars, fire
    framed(b, [(-.86, -.50), (.86, -.50), (.86, .32), (.62, .52), (-.62, .52), (-.86, .32)], .13, .12, .10, (0, -2.16, .06), BACK, 'iron', 'coals', .04); bars(b, [A(x, -2.25, -.46) for x in np.linspace(-.70, .70, 7)], A(0, 0, .98), .050, 'iron', 8); tube(b, row(A(-.86, -2.27, .10), A(.86, -2.27, .10), 3), .042, 'iron', 7); [nut(b, A(x, -2.29, z), -Y, .040, 'brass') for x in (-.92, .92) for z in (-.40, .26)]
    for z in (-.25, .22): bx(b, (-.98, -2.29, z), (.20, .08, .13), 'brass', None, .02)
    # the belly: a keel, cross ribs, pipes; the niche of the core with a brass sill
    bx(b, (0, -.1, -1.08), (2.0, 3.7, .38), 'iron', None, .07, taper=(1.18, 1.05)); [bx(b, (0, y, -1.14), (2.2, .16, .34), 'iron', None, .04) for y in (-1.5, -.5, .5, 1.5)]; [tube(b, row(A(x, -1.9, -1.30), A(x, 1.8, -1.30), 3), .055, 'brass', 7) for x in (-.35, .35)]
    bx(b, (0, 1.86, -.55), (1.74, .34, 1.06), 'dark', None, .03); bx(b, (0, 2.14, -1.02), (1.84, .22, .13), 'brass', None, .03); bx(b, (0, 2.14, -.04), (1.84, .20, .12), 'brass', None, .03); [bx(b, (s * .90, 2.14, -.53), (.12, .20, .92), 'brass', None, .03) for s in (1, -1)]; [nut(b, A(x, 2.26, -1.02), Y, .034, 'steel') for x in (-.8, -.4, 0, .4, .8)]


def vault_head(b):
    bx(b, (0, .02, .22), (.92, .74, .48), 'dark', None, .04); panel(b, [(-.52, -.30), (.52, -.30), (.42, .32), (-.42, .32)], .07, (0, .04, .50), [X, Y, Z], .035); lathe(b, (0, -.05, -.10), Z, [(.40, 0), (.40, .08), (.34, .12), (.34, .18)], 'iron', 20)
    for s in (1, -1):
        panel(b, [(-.34, -.05), (.40, -.02), (.32, .22), (.05, .50), (-.34, .50)] if s > 0 else [(.34, -.05), (-.40, -.02), (-.32, .22), (-.05, .50), (.34, .50)], .08, (s * .46, .05, 0), side(s), .035); studs(b, [A(s * .55, y, z) for y, z in ((-.22, .06), (-.22, .42), (.0, .42), (.0, .06), (.22, .08))], X * s, .024)
        lathe(b, (s * .54, -.02, .24), X * s, [(.15, 0), (.15, .04), (.11, .06), (.11, .09), (0, .095)], 'brass', 16); lathe(b, (s * .30, .46, .12), Y, [(.13, -.06), (.13, .05), (.11, .075), (.095, .075), (.09, .04)], 'brass', 16); cutball(b, (s * .30, .50, .12), (.088, .05, .088), 8)
        C = [A(s * .40, -.12, .52), A(s * .44, -.17, .72), A(s * .52, -.27, 1.0 if s > 0 else 1.1)]; tube(b, C, .030, 'brass', 7); lathe(b, C[0] - Z * .02, Z, [(.07, 0), (.07, .05), (.04, .08)], 'iron', 10); ball(b, C[-1], .050, 'steel', 8); [lathe(b, C[1] + (C[2] - C[1]) * t, unit(C[2] - C[1]), [(.03, 0), (.05, .008), (.05, .022), (.03, .03)], 'iron', 8) for t in (.2, .45, .7)]
    # visor: a lit slit under a heavy brow, chin plate with a third lamp
    bx(b, (0, .44, .32), (.90, .05, .15), 'core', None, .006); [bx(b, (x, .485, .32), (.035, .05, .19), 'iron', None, .008) for x in (-.30, -.10, .10, .30)]; bx(b, (0, .47, .455), (1.06, .20, .10), 'iron', kp.turn(X, -16), .03); bx(b, (0, .46, .215), (1.0, .14, .05), 'iron', None, .015)
    panel(b, [(-.46, -.14), (.46, -.14), (.36, .12), (-.36, .12)], .08, (0, .40, .06), FRONT, .03); lathe(b, (0, .47, .06), Y, [(.15, -.04), (.15, .05), (.13, .085), (.11, .085), (.10, .05)], 'brass', 18); cutball(b, (0, .52, .06), (.105, .06, .105), 8); studs(b, [A(s * .40, .485, -.03) for s in (1, -1)], Y, .022); bx(b, (0, -.02, .585), (.10, .60, .07), 'brass', None, .025)


def vault_plates(b):
    a = kp.turn(X, 14); ax = np.array(FRONT) @ a; c = A(0, 0, .15); bx(b, c, (3.2, .10, .94), 'dark', a, .03)
    for s in (1, -1):
        w = np.array(FRONT) @ kp.turn(Z, s * -7) @ a; O = np.array([(.02, -.52), (.02, .50), (.98, .50), (1.60, .24), (1.66, -.30), (1.52, -.52)]) * (-s, 1); panel(b, O, .17, c + Y * .05, w, .055); O2 = np.array([(.04, -.40), (.04, .36), (.60, .30), (.80, -.02), (.66, -.40)]) * (-s, 1); panel(b, O2, .10, c + w[2] * .16 + Y * .05, w, .045)
        studs(b, [c + Y * .05 + w[2] * .17 + w[0] * (-s) * u + w[1] * v for u, v in ((1.02, .38), (1.34, .24), (1.52, .02), (1.52, -.26), (1.36, -.42), (1.06, -.42))], w[2], .040); [nut(b, c + Y * .05 + w[2] * .26 + w[0] * (-s) * u + w[1] * v, w[2], .046, 'brass') for u, v in ((.18, .26), (.54, .22), (.64, -.02), (.54, -.30), (.18, -.30))]
        bx(b, (s * 1.60, -.36, 0), (.12, .86, 1.24), 'dark', kp.turn(Z, -s * 20), .03); f = np.array(side(s)) @ kp.turn(Z, -s * 20); panel(b, [(-.46, -.66), (.46, -.66), (.46, .44), (.24, .68), (-.46, .68)] if s > 0 else [(.46, -.66), (-.46, -.66), (-.46, .44), (-.24, .68), (.46, .68)], .11, A(s * 1.62, -.36, 0), f, .05); studs(b, [A(s * 1.62, -.36, 0) + f[2] * .11 + f[0] * u + f[1] * v for u in (-.34, .34) for v in (-.52, -.18, .16)], f[2], .036)
        torus(b, c + Y * .30 + A(s * 1.15, 0, -.46), X, .12, .032, 'steel', 14, 6); bx(b, c + Y * .22 + A(s * 1.15, 0, -.36), (.14, .12, .10), 'iron', None, .025)
    p = c + ax[2] * .30; bx(b, p + ax[1] * .0, (.12, .10, .92), 'brass', a, .035); tube(b, row(c + ax[1] * -.52 + ax[2] * .20 - X * 1.45, c + ax[1] * -.52 + ax[2] * .20 + X * 1.45, 5), .055, 'brass', 9)


def vault_core(b):
    """The weak point: a cut heart of fire in a brass iris."""
    cutball(b, (0, 0, 0), (.45, .45, .45), 12, seed=5); torus(b, (0, 0, 0), Y, .50, .060, 'brass', 30, 8); torus(b, (0, -.12, 0), Y, .52, .05, 'iron', 24, 6)
    for i in range(6): a = i * PI / 3 + PI / 6; d = A(math.cos(a), 0, math.sin(a)); C = [d * .54 + Y * .02, d * .50 + Y * .20, d * .36 + Y * .345]; tube(b, curve(C, 6), [.050, .046, .040, .034, .026, .016], 'iron', 7); nut(b, d * .53 + Y * .055, Y, .036, 'steel')


def vault_hatch(b):
    """The right half of the vault door: thick layers, locking bars and half of the hand wheel."""
    panel(b, [(-.42, -.37), (.36, -.37), (.42, -.28), (.42, .28), (.36, .37), (-.42, .37)], .09, (0, -.05, 0), [X, Z, Y], .035); panel(b, [(-.40, -.27), (.20, -.27), (.31, -.14), (.31, .14), (.20, .27), (-.40, .27)], .05, (0, .04, 0), [X, Z, Y], .025); bx(b, (.02, -.055, 0), (.76, .05, .66), 'dark', None, .01)
    tube(b, [A(-.42 + math.sin(a) * .22, .135, math.cos(a) * .22) for a in np.linspace(.06, PI - .06, 9)], .030, 'brass', 8); [tube(b, [A(-.40, .125, 0), A(-.42 + math.sin(a) * .22, .135, math.cos(a) * .22)], .022, 'brass', 6) for a in (.5, PI / 2, PI - .5)]; lathe(b, (-.36, .085, 0), Y, [(.075, 0), (.075, .05), (.05, .07), (0, .072)], 'brass', 12)
    for z in (-.20, 0, .20): rod(b, (.08, .105, z), (.44, .105, z), .028, 'bare', 8); bx(b, (.22, .10, z), (.10, .06, .09), 'iron', None, .015)
    studs(b, [A(x, .045, z) for x, z in ((-.30, .32), (-.05, .32), (.20, .32), (.36, .22), (.36, -.22), (.20, -.32), (-.05, -.32), (-.30, -.32))], Y, .024); bx(b, (-.395, .06, .26), (.05, .09, .20), 'brass', None, .015); bx(b, (-.395, .06, -.26), (.05, .09, .20), 'brass', None, .015)


def vault_seam(b, w=3.2, h=.28, k=7):
    """A glowing seam behind bars (right side): it lies in a shallow frame."""
    bx(b, (0, 0, 0), (.06, w, h), 'coals', None, .004); [bx(b, (.035, 0, s * (h / 2 + .035)), (.10, w + .10, .075), 'brass', None, .022) for s in (1, -1)]; [bx(b, (.035, s * (w / 2 + .03), 0), (.10, .08, h + .14), 'brass', None, .022) for s in (1, -1)]
    for i in range(k): y = (i - (k - 1) / 2) * w / (k - .6); tube(b, [(.045, y, -h / 2 - .02), (.075, y, 0), (.045, y, h / 2 + .02)], .034, 'iron', 7); [nut(b, A(.085, y, s * (h / 2 + .035)), X, .026, 'steel') for s in (1, -1)]


def vault_rear(b): b.at((0, 0, 0), kp.turn(Z, -90)); vault_seam(b, 2.2, .26, 6); b.at((0, 0, 0))


def limbbox(b, p, q, side_, w0, d0, w1, d1, t=.07, bev=.04, r=.034, belts=(.12, .88), slot='iron', rows=3):
    """An armoured limb from p to q: a dark core, four plates over it, brass belts and rivets. side_ = its width axis; w and d = width and depth at both ends."""
    p, q = np.asarray(p, float), np.asarray(q, float); d = q - p; L = np.linalg.norm(d); d = d / L; s = unit(np.asarray(side_, float) - d * (np.asarray(side_, float) @ d)); f = np.cross(d, s); M = np.array([s, f, d]); bx(b, (p + q) / 2, (w0 - t, d0 - t, L), 'dark', M, .02, taper=((w1 - t) / (w0 - t), (d1 - t) / (d0 - t)))
    for n, u, a0, a1, h0, h1 in ((f, s, w0, w1, d0, d1), (-f, -s, w0, w1, d0, d1), (s, -f, d0, d1, w0, w1), (-s, f, d0, d1, w0, w1)):
        tilt = math.atan2((h1 - h0) / 2, L); n2 = unit(n * math.cos(tilt) - d * math.sin(tilt)); v = np.cross(n2, u); v = v if v @ d > 0 else -v; c = (p + q) / 2 + n * ((h0 + h1) / 4 - t * .5); k0, k1 = a0 / 2 - .012, a1 / 2 - .012; e = L * .40; O = [(-k0, -e), (k0, -e), (k1, e), (-k1, e)]; panel(b, O, t, c, [u, v, n2], bev, slot); studs(b, [c + n2 * t + u * g * (k0 + (k1 - k0) * (z / e + 1) / 2 - bev * 1.9) + v * z for g in (1, -1) for z in np.linspace(-e * .8, e * .8, rows)], n2, r)
    for z in belts: w, h = w0 + (w1 - w0) * z + t * .9, d0 + (d1 - d0) * z + t * .9; bx(b, p + d * L * z, (w, h, .13), 'brass', M, .03); [stud(b, p + d * L * z + n * k, n, r * 1.3, 'steel') for n, k in ((s, w / 2), (-s, w / 2), (f, h / 2), (-f, h / 2))]


def knuckle(b, p, ax, r, w, cap='brass', caps=(1, -1)):
    """A big joint: a drum between two bolted caps."""
    ax = np.asarray(ax, float); p = np.asarray(p, float); lathe(b, p - ax * w / 2, ax, [(r * .5, 0), (r * .92, 0), (r * .92, w), (r * .5, w)], 'steel', 12)
    for s in caps: lathe(b, p + ax * s * w / 2, ax * s, [(r, -w * .16), (r, .02), (r * .86, r * .17), (r * .40, r * .21), (r * .36, r * .35), (0, r * .37)], cap, 12); x, y, n = ar.frame(ax * s); [stud(b, p + ax * s * (w / 2 + r * .14) + (x * math.cos(a) + y * math.sin(a)) * r * .70, n, r * .10) for a in np.arange(6) * PI / 3]


def vault_thigh(b):
    q = A(1., 0, -.5); knuckle(b, (0, 0, 0), Y, .36, .52); limbbox(b, q * .16, q * .92, Y, .50, .46, .42, .36, .06, .035, .032, (.30, .80), rows=2); [(rod(b, A(.10, s * .30, -.30), A(.55, s * .30, -.50), .050, 'iron', 8), rod(b, A(.50, s * .30, -.48), A(.92, s * .30, -.62), .030, 'bare', 7)) for s in (1, -1)]


def vault_shin(b):
    knuckle(b, (0, 0, 0), Y, .30, .50); limbbox(b, (0, 0, -.14), (0, 0, -1.24), X, .44, .44, .38, .38, .06, .035, .032, (.14, .90), rows=2); O = [(-.17, -.36), (.17, -.36), (.22, .22), (.12, .38), (-.12, .38), (-.22, .22)]
    framed(b, [(-.10, -.25), (.10, -.25), (.10, .20), (0, .30), (-.10, .20)], .075, .10, .03, (0, .20, -.42), FRONT, 'iron', 'coals', .025); bars(b, [A(x, .27, -.68) for x in (-.05, .05)], A(0, 0, .52), .018, 'iron', 6); foot(b, .82, 1.06, .15, -1.5, .34); rod(b, (-.24, 0, -1.20), (.24, 0, -1.20), .13, 'brass', 10); [rod(b, A(s * .17, -.24, -.30), A(s * .17, -.32, -.80), .045, 'iron', 8) for s in (1, -1)]; [rod(b, A(s * .17, -.31, -.76), A(s * .17, -.22, -1.22), .026, 'bare', 7) for s in (1, -1)]


def vault_arm(b):
    q = A(0, .8, -1.2); knuckle(b, (0, 0, 0), X, .44, .60, caps=(1,)); limbbox(b, q * .20, q * .88, X, .56, .56, .46, .46, .07, .04, .034, (.16, .84)); n = unit(A(0, 1.2, .8)); [(rod(b, q * .16 - n * .36 + X * s * .16, q * .55 - n * .36 + X * s * .16, .060, 'iron', 9), rod(b, q * .52 - n * .36 + X * s * .16, q * .92 - n * .24 + X * s * .16, .034, 'bare', 7)) for s in (1, -1)]
    dome = lambda u, v, h: np.stack([-.36 + .72 * v, np.sin(np.radians(-75 + 130 * u)) * (.50 + h), np.cos(np.radians(-75 + 130 * u)) * (.50 + h)], -1); shell(b, dome, 6, 2, 'iron', .07, .045); studs(b, [dome(np.array([u]), np.array([v]), .07)[0] for u in (.1, .37, .63, .9) for v in (.12, .88)], Z, .032)


def vault_fore(b):
    knuckle(b, (0, 0, 0), X, .34, .56); limbbox(b, (0, .22, -.04), (0, 1.02, -.16), X, .50, .50, .56, .56, .07, .04, .032, (.30,)); c = A(0, 1.50, -.20); ringband(b, c - Y * .50, Y, .36, .14, .06, 'brass', 24)
    prism_y(b, c, [(.36, -.50), (.43, -.42), (.43, -.10), (.39, -.06), (.39, .20), (.43, .24), (.475, .36), (.475, .52), (.42, .57)], 'iron')
    for y in (-.26, .06): prism_y(b, c + Y * y, [(.42, -.06), (.475, -.04), (.475, .04), (.42, .06)], 'brass')
    for i in range(8): a = i * PI / 4; d = A(math.sin(a), 0, math.cos(a)); [nut(b, c + Y * y + d * .475, d, .034, 'steel') for y in (-.26, .06)]; stud(b, c + Y * .44 + d * .475, d, .036)
    framed(b, [(-.30, -.055), (.30, -.055), (.30, .055), (-.30, .055)], .05, .05, .02, c + Y * .565, FRONT, 'iron', 'coals', .02); [bx(b, c + A(x, .585, z), (.17, .10, .17), 'bare', None, .035, taper=None) for x in (-.24, 0, .24) for z in (-.24, .24)]
    [rod(b, c + A(s * .30, -.62, .34), c + A(s * .30, .20, .42), .055, 'brass', 9) for s in (1, 0, -1)]


def prism_y(b, c, prof, slot, n=8):
    a = (np.arange(n) + .5) * 2 * PI / n; k = 1 / math.cos(PI / n); ar.loops(b, [np.asarray(c, float) + np.stack([np.sin(a) * r * k, np.full(n, y), np.cos(a) * r * k], 1) for r, y in prof], slot, None)


VAULT = {'hull': (vault_hull, .7), 'head': (vault_head, .3), 'plates': (vault_plates, .5), 'core': (vault_core, .4), 'hatch': (vault_hatch, .25), 'seam': (vault_seam, .3), 'rear': (vault_rear, .3), 'thigh': (vault_thigh, .4), 'shin': (vault_shin, .4), 'arm': (vault_arm, .45), 'fore': (vault_fore, .45)}
VAULT_AT = [('hull', (0, 0, 2.6), 0), ('head', (0, 2, 3.6), 0), ('plates', (0, 2.2, 2.95), 0), ('core', (0, 1.85, 2.05), 0), ('hatch', (.75, 2.42, 2.05), 0), ('hatch', (-.75, 2.42, 2.05), 1), ('seam', (1.53, 0, 2.65), 0), ('seam', (-1.53, 0, 2.65), 1), ('rear', (0, -2.23, 3.35), 0)] + [(n, (s * x, y, z), int(s < 0)) for s in (1, -1) for y in (1.5, -1.5) for n, x, z in (('thigh', 1.5, 2.0), ('shin', 2.5, 1.5))] + [(n, (s * 1.75, y, z), int(s < 0)) for s in (1, -1) for n, y, z in (('arm', 1.5, 3.1), ('fore', 2.3, 1.9))]

BOSSES = {'vault': (VAULT, VAULT_AT, .080)}
try:
    import kit_bosses_king as king; BOSSES.update(king.BOSSES)
except ImportError as e: print('NOTE no third machine:', e)
