"""The two walking bosses for kit_bosses.py: the Veilglass Castellan (dark steel, gilded edges, violet-white glass, a broken gothic crown) and the
Stormroot Sovereign (old stone and twisted roots with moss and teal crystal). Rigid parts, one per bone of the golem rig (RigLayout, standing with
hanging arms), over a thin dark body that bends with the joints (LKB1, written by body()). The origin of a part is its bone; right side only, the
left one is mirrored. Slots: iron, gild, stone, root, moss (tones as in kit_bosses.py), crystal (grown), heart (the lit weak point and eyes)."""
import math, sys, struct, zlib, os
import numpy as np
M_ = sys.modules.get('kit_bosses_big')
for n in ('spandrel', 'prism', 'gothic', 'framed', 'FRONT', 'BACK', 'side', 'B', 'nut', 'stud', 'studs', 'shell', 'panel', 'ringband', 'bars', 'cutball', 'on', 'out', 'row', 'lathe', 'rod', 'ball', 'torus', 'bx', 'tube', 'curve', 'X', 'Y', 'Z', 'A', 'rad', 'unit', 'kp', 'ar', 'PI'): globals()[n] = getattr(M_, n)
K_ = M_.M_; K_.TONE.update(gild=.62, stone=.70, root=.62, moss=.80)
import kitlib


def bones(s):
    """Rest places of the 17 bones for a golem of scale s (RigLayout.ForCreature), in Blender axes."""
    p = dict(Hips=(0, 0, .845)); at = lambda n, q, x, y, z: p.__setitem__(n, (p[q][0] + x, p[q][1] + y, p[q][2] + z)); at('Spine', 'Hips', 0, 0, .13); at('Chest', 'Spine', 0, 0, .25); at('Neck', 'Chest', 0, .07, .13); at('Head', 'Neck', 0, .04, .07)
    for n, x in (('L', -1), ('R', 1)): at('UpperArm.' + n, 'Chest', x * .4, 0, .17); at('Forearm.' + n, 'UpperArm.' + n, 0, 0, -.34); at('Hand.' + n, 'Forearm.' + n, 0, 0, -.35)
    for n, x in (('L', -1), ('R', 1)): at('Thigh.' + n, 'Hips', x * .14, 0, -.06); at('Shin.' + n, 'Thigh.' + n, 0, 0, -.36); at('Foot.' + n, 'Shin.' + n, 0, 0, -.35)
    return {n: np.array(q) * s for n, q in p.items()}


def barrel(b, a0, a1, z0, z1, R0, R1, t=.05, nu=6, nv=2, slot='iron', bev=.022, bulge=0., c=(0, 0), ridge=0., trim=None):
    """A bent plate on an oval barrel: angles from the front to the right, R = (half width, half depth) below and above; trim gilds its lower (v=0) or upper (v=1) edge."""
    def f(u, v, h): a = np.radians(a0 + (a1 - a0) * u); r = np.asarray(v, float); w = bulge * np.sin(PI * np.clip(r, 0, 1)) + h; k = ridge * np.exp(-(np.degrees(a) / 9.) ** 2); return np.stack([c[0] + np.sin(a) * (R0[0] + (R1[0] - R0[0]) * r + w), c[1] + np.cos(a) * (R0[1] + (R1[1] - R0[1]) * r + w) + k, z0 + (z1 - z0) * r + 0 * a], -1)
    shell(b, f, nu, nv, slot, t, bev)
    for e in ([] if trim is None else np.atleast_1d(trim)): tube(b, np.array([f(np.array([u]), np.array([abs(e - .03)]), t + .004)[0] for u in np.linspace(.02, .98, nu + 1)]), .017, 'gild', 5)
    return f


def leafplate(b, w, h, t, c, ax, slot='iron', bev=.024, gild=True, tip=-1, sharp=.5):
    """A pointed arch plate hanging (tip -1) or standing (1), with a gilded border."""
    O = np.array([(-w / 2, 0), (w / 2, 0), (w * .56, h * (1 - sharp)), (w * .34, h * (1 - sharp * .42)), (0, h), (-w * .34, h * (1 - sharp * .42)), (-w * .56, h * (1 - sharp))]) * (1, tip); panel(b, O, t, c, ax, bev, slot, 1.); M = np.asarray(ax, float)
    if gild: P = [np.asarray(c, float) + M[0] * q[0] * .97 + M[1] * q[1] * .98 + M[2] * (t * .72) for q in O[1:]] + [np.asarray(c, float) + M[0] * O[0][0] * .97 + M[2] * (t * .72)]; tube(b, P, .015, 'gild', 5)


def shard(b, p, d, r, h, seed=0, slot='crystal'):
    """One crystal; far away it has five sides and no chipped edges."""
    if b.small: return kp.shard(b, p, d, r, h, seed, slot)
    g = np.random.default_rng(seed); d = unit(np.asarray(d, float)); x = unit(np.cross(d, [.36, .48, .80])); y = np.cross(d, x); n = 5; a = g.uniform(0, 6.28) + np.arange(n) * 2 * PI / n; q = (x * np.cos(a)[:, None] + y * np.sin(a)[:, None] * .82) * r; p = np.asarray(p, float); j = lambda i: (i + 1) % n
    b.wear(np.concatenate([p + q * .84 - d * h * .10, p + q * .94 + d * h * (.60 + g.uniform(-.12, .10, (n, 1))), [p + d * h]]), np.array([f for i in range(n) for f in ((i, j(i), n + j(i)), (i, n + j(i), n + i), (n + i, n + j(i), 2 * n))]), slot)


def cluster(b, p, d, size, n, seed, spread=.7, slot='crystal', slim=.15):
    """A tuft of crystals: the tall one in the middle, small ones leaning out of its foot."""
    seed = abs(int(seed)); g = np.random.default_rng(seed); p = np.asarray(p, float); d = unit(np.asarray(d, float)); x, y, _ = ar.frame(d)
    for i in range(n if b.small else max(1, n // 2)): a = i * 2.4 + g.uniform(0, .8); k = 0 if i == 0 else spread * g.uniform(.55, 1.1); h = size * (1 if i == 0 else g.uniform(.38, .74)); o = x * math.cos(a) + y * math.sin(a); shard(b, p + o * size * .10 * (i > 0) - d * h * .06, unit(d + o * k), h * slim * g.uniform(.85, 1.2), h, seed * 7 + i, slot)


# ================================================================ Veilglass Castellan (scale 2.2)

def cast_hips(b):
    barrel(b, -178, 178, .04, .16, (.40, .29), (.41, .30), .045, 14, 1, 'gild', .02); barrel(b, -178, 178, -.10, .05, (.40, .29), (.38, .275), .035, 12, 1, 'iron', .02)
    leafplate(b, .27, .62, .045, (0, .30, .02), FRONT, 'iron'); cutball(b, (0, .365, -.12), (.055, .03, .085), 7, 'crystal'); tube(b, [A(0, .352, -.22), A(0, .352, -.52)], .014, 'gild', 5); lathe(b, (0, .335, .10), Y, [(.075, 0), (.075, .03), (.055, .05), (0, .055)], 'gild', 12)
    for s in (1, -1):
        for a, w, h, z in ((38, .27, .50, .02), (78, .28, .58, .02), (118, .26, .52, .02), (158, .24, .46, .02)): d = out(s * a); r = A(math.sin(rad(a)) * s * .41, math.cos(rad(a)) * .30, z); t = np.cross(d, Z); q = kp.turn(t, 9 if True else 0); n = unit(d + Z * .16); v = np.cross(np.cross(n, Z), n); leafplate(b, w, h, .04, r, [np.cross(v, n), v, n], 'iron'); stud(b, r + n * .045 - v * .07, n, .020, 'gild')
    leafplate(b, .24, .50, .04, (0, -.30, .02), BACK, 'iron')


def cast_spine(b):
    for i in range(4): z = -.10 + i * .145; barrel(b, -88, 88, z, z + .165, (.355 + .018 * i, .255 + .02 * i), (.345 + .018 * i, .245 + .02 * i), .04, 8, 1, 'iron', .02, ridge=.03, trim=1); barrel(b, 92, 268, z, z + .165, (.355 + .018 * i, .24 + .015 * i), (.345 + .018 * i, .23 + .015 * i), .04, 7, 1, 'iron', .02)
    for i in range(3): bx(b, (0, -.31, -.03 + i * .17), (.11, .10, .12), 'gild', kp.turn(X, 12), .025, taper=(.7, .7))


def cast_chest(b):
    # cuirass: two breast plates that leave a gothic window open for the heart, side and back plates, a high collar
    for s in (1, -1):
        a0, a1 = (21, 92) if s > 0 else (-92, -21); barrel(b, a0, a1, -.14, .34, (.47, .34), (.58, .40), .055, 6, 3, 'iron', .028, .05); barrel(b, *((93, 178) if s > 0 else (-178, -93)), -.14, .40, (.47, .31), (.57, .33), .05, 5, 2, 'iron', .026, .03)
        f = barrel(b, *((14, 100) if s > 0 else (-100, -14)), .33, .50, (.60, .42), (.36, .27), .05, 6, 1, 'iron', .025, trim=0); [stud(b, A(s * math.sin(rad(a)) * .655, math.cos(rad(a)) * .465, .30), out(s * a), .020, 'gild') for a in (34, 52, 70, 86)]
        tube(b, curve([A(s * .17, .43, -.15), A(s * .215, .475, .06), A(s * .16, .46, .24), A(0, .44, .39)], 9), .026, 'gild', 6); tube(b, curve([A(s * .30, .40, -.13), A(s * .42, .40, .06), A(s * .46, .35, .28)], 7), .016, 'gild', 5)
        for i in range(3): p = A(s * (.40 + .05 * i), -.30 + .02 * i, .10 + .13 * i); shard(b, p, unit(A(s * .75, -.75, .55 + .3 * i)), .040 + .008 * i, .30 + .09 * i, 40 + i)
    G_ = gothic(.30, .50, 6); framed(b, G_, .035, .03, .10, (0, .405, -.13), FRONT, 'iron', None, .012); V = np.array([(x, .33, -.13 + z) for x, z in G_]); bx(b, (0, .22, .06), (.40, .14, .56), 'dark', None, .02)
    cutball(b, (0, .37, .10), (.105, .075, .155), 9, 'heart', 4); [shard(b, A(q[0], .35, q[1]), unit(A(q[0] * 3, .55, (q[1] - .1) * 3)), .030, .13, 60 + i, 'heart') for i, q in enumerate(((-.07, -.03), (.07, -.02), (-.06, .22), (.06, .23)))]
    for x in (-.055, .055): tube(b, [A(x, .425, -.12), A(x, .435, .08), A(x * .5, .425, .27)], .010, 'gild', 5)
    tube(b, [A(-.14, .43, .10), A(.14, .43, .10)], .010, 'gild', 5)
    for a0, a1 in ((-150, -52), (-48, 48), (52, 150)): barrel(b, a0, a1, .42, .66, (.27, .25), (.34, .31), .035, 5, 1, 'iron', .02, c=(0, .07), trim=1)
    for i in range(5): z = -.08 + i * .13; bx(b, (0, -.40 - .02 * math.sin(i * .8), z), (.10, .13, .10), 'gild', kp.turn(X, 14), .022, taper=(.6, .6))
    cluster(b, (0, -.36, .34), (0, -.6, 1), .46, 5, 11, .6)


def cast_neck(b): lathe(b, (0, -.02, -.12), Z, [(.17, 0), (.18, .06), (.165, .08), (.18, .14), (.165, .16), (.175, .24)], 'dark', 14)


def cast_head(b):
    """A tall helm: a pointed face of two halves with a cross of light, cheek guards, a gilded crown whose spires are broken."""
    barrel(b, -178, 178, .02, .42, (.185, .215), (.17, .20), .03, 14, 2, 'iron', .015, .012); lathe(b, (0, 0, .42), Z, [(.205, 0), (.17, .09), (.10, .15), (0, .17)], 'iron', 14)
    for s in (1, -1):
        w = np.array(FRONT) @ kp.turn(Z, -s * 30); f = -s; panel(b, np.array([(.012, -.12), (.10, -.03), (.17, .10), (.17, .235), (.012, .215)]) * (f, 1), .035, (0, .262, .02), w, .014, step=2.); panel(b, np.array([(.012, .262), (.17, .280), (.165, .44), (.08, .52), (.012, .58)]) * (f, 1), .035, (0, .262, .02), w, .014, step=2.)
        for i in range(3): tube(b, [A(s * (.045 + .035 * i), .285 - .02 * i, .04), A(s * (.045 + .035 * i), .292 - .02 * i, .13)], .006, 'dark', 4)
        bx(b, A(s * .075, .232, .273), (.135, .03, .022), 'heart', kp.turn(Z, -s * 30), .001); leafplate(b, .20, .34, .03, (s * .195, -.03, .36), side(s), 'iron', .014); stud(b, (s * .235, -.03, .31), X * s, .026, 'gild')
    tube(b, [A(0, .30, -.10), A(0, .312, .12), A(0, .306, .24)], .013, 'gild', 5); tube(b, [A(0, .306, .29), A(0, .30, .46), A(0, .24, .60)], .013, 'gild', 5)


def cast_crown(b):
    """The gilded crown: nine gothic spires, some whole, some broken off, with splinters of glass between them."""
    b.at((0, .01, .44)); lathe(b, (0, 0, 0), Z, [(.205, -.02), (.232, -.015), (.238, .02), (.232, .055), (.205, .06)], 'gild', 20); g = np.random.default_rng(8)
    for i in range(9):
        a = i * 40.; d = out(a); full = {0: .52, 1: .34, 2: .13, 3: .30, 4: .24, 5: .09, 6: .36, 7: .40, 8: .20}[i]; broken = i in (2, 5, 8, 3); u = unit(Z + d * .16); s_ = np.cross(u, d); p = d * .222 + Z * .03; k = .034 if i else .044; ar.loops(b, [np.array([p + u * full * t + (s_ * x + d * y) * k * w for x, y in ((1, 0), (0, 1), (-1, 0), (0, -1))]) + (np.array([[0, 0, z] for z in g.uniform(-.03, .03, 4)]) if broken and t == 1 else 0) for t, w in ((0, 1.), (.35, .80), (.40, 1.05), (.46, .72), (1, .55 if broken else .05))], 'iron' if i % 2 else 'gild', None)
        if not broken: [tube(b, [p + u * full * t, p + u * full * t + (s_ * q * .75 + Z * .5) * .05, p + u * full * t + (s_ * q * .55 + Z * 1.5) * .05], [.011, .010, .004], 'gild', 4) for t in (.42, .68) for q in (1, -1)] if b.small else None
        cutball(b, d * .240 + Z * .018, (.024, .024, .024), 6, 'heart' if i == 0 else 'crystal', i)
    for i, a in enumerate((60, 140, 200, 260)): shard(b, out(a) * .20 + Z * .04, unit(Z + out(a) * .35), .028, .20 + .05 * (i % 2), 80 + i)
    b.at((0, 0, 0))


def cast_arm(b):
    for i, (e0, e1, g) in enumerate(((44, 96, .05), (14, 50, .025), (-20, 18, 0))):   # pauldron
        f = lambda u, v, h, e0=e0, e1=e1, g=g: np.stack([-.02 + np.cos(np.radians(e0 + (e1 - e0) * v)) * np.cos(np.radians(-128 + 256 * u)) * (.32 + g + h), np.sin(np.radians(-128 + 256 * u)) * (.33 + g + h) * np.cos(np.radians(e0 + (e1 - e0) * v) * .7), .0 + np.sin(np.radians(e0 + (e1 - e0) * v)) * (.30 + g + h)], -1); shell(b, f, 9, 2, 'iron', .04, .022); tube(b, np.array([f(np.array([u]), np.array([.03]), .045)[0] for u in np.linspace(.02, .98, 11)]), .017, 'gild', 5)
    ball(b, (-.03, 0, .10), .29, 'dark', 12, (1, 1, .95)); f = lambda u, v, h: np.stack([-.02 + np.cos(np.radians(92 - 40 * v)) * np.sin(2 * PI * u) * (.38 + h), np.cos(2 * PI * u) * np.cos(np.radians(92 - 40 * v)) * (.38 + h), .02 + np.sin(np.radians(92 - 40 * v)) * (.355 + h)], -1)
    lathe(b, (-.02, 0, .30), Z, [(.24, 0), (.20, .035), (.12, .062), (0, .072)], 'iron', 14); lathe(b, (-.02, 0, .295), Z, [(.255, -.02), (.262, .01), (.24, .025)], 'gild', 16)
    # a small gothic turret on the shoulder and glass growing out behind it
    p = A(.17, 0, .30); ar.loops(b, [np.array([p + Z * z + A(x, y, 0) * w for x, y in ((1, 1), (-1, 1), (-1, -1), (1, -1))]) for z, w in ((-.06, .075), (.10, .070), (.11, .088), (.14, .088), (.15, .060), (.40, .006))], 'iron', None); [leafplate(b, .085, .15, .012, p + d * .072 + Z * -.03, [np.cross(Z, d), Z, d], 'gild', .006, False, 1) for d in (X, Y, -Y)]; ball(b, p + Z * .41, .022, 'gild', 6)
    for i, (q, d, h, r) in enumerate(((A(.20, -.14, .24), (.8, -.55, 1.0), .60, .065), (A(.27, -.05, .16), (1, -.25, .55), .46, .055), (A(.16, -.24, .14), (.5, -1, .55), .42, .05), (A(.10, -.18, .28), (.1, -.5, 1), .40, .045))): shard(b, q, d, r, h, 90 + i)
    lathe(b, (0, 0, -.18), -Z, [(.15, -.10), (.17, 0), (.165, .30), (.15, .40)], 'dark', 12); [barrel(b, a, a + 112, -.56, -.22, (.150, .155), (.185, .19), .035, 4, 1, 'iron', .018, trim=0) for a in (-56, 64, 184)]


def cast_fore(b):
    ball(b, (0, 0, 0), .165, 'dark', 10); lathe(b, (.12, 0, 0), X, [(.15, -.05), (.15, .02), (.10, .06), (.05, .07), (0, .11)], 'gild', 12)     # elbow
    for s in (1, -1): panel(b, np.array([(0, -.05), (.20, -.14), (.27, 0), (.20, .14), (0, .05)]) * (s, 1), .025, (.15, 0, 0), [Y, Z, X], .012, 'iron', 2.)
    [barrel(b, a, a + 86, -.68, -.12, (.235, .225), (.165, .17), .04, 4, 2, 'iron', .020, -.012, trim=0) for a in (-43, 47, 137, 227)]; barrel(b, -178, 178, -.72, -.64, (.245, .235), (.25, .24), .03, 12, 1, 'gild', .014); barrel(b, -178, 178, -.80, -.71, (.19, .20), (.21, .215), .03, 10, 1, 'iron', .014); lathe(b, (0, 0, -.15), -Z, [(.15, 0), (.20, .50), (.20, .60), (0, .60)], 'dark', 12)
    leafplate(b, .20, .52, .05, (.215, 0, -.62), [Y, unit(Z + X * .11), unit(X - Z * .11)], 'iron', .02, True, 1)
    for i, (z, h) in enumerate(((-.20, .34), (-.32, .46), (-.46, .56), (-.60, .44))): shard(b, A(.25 - .01 * i, -.10, z), (.75, -.65, .55 - .22 * i), .044 + .005 * (i % 2), h, 110 + i)
    cutball(b, (.275, 0, -.44), (.03, .05, .08), 7, 'crystal')


def fingers(b, s, slot='iron', joint='dark', k=1.):
    """Four curled fingers and a thumb below the hand's bone; s = size."""
    for i in range(4):
        y = (.115 - i * .078) * s; P = [A(.02 * s, y, -.20 * s), A(.035 * s, y * 1.05, -.33 * s), A(-.03 * s, y * 1.05, -.43 * s), A(-.115 * s, y, -.44 * s)]; w = .037 * s * k
        for j in range(3): d = unit(P[j + 1] - P[j]); m = np.array([np.cross(Y, d), Y, d]); bx(b, (P[j] + P[j + 1]) / 2, (w * 2 * (1 - .08 * j), w * 2 * (1 - .08 * j), np.linalg.norm(P[j + 1] - P[j]) * .94), slot, m, w * .45, taper=(.84, .84)); 
    P = [A(-.03 * s, .15 * s, -.10 * s), A(-.09 * s, .20 * s, -.22 * s), A(-.13 * s, .15 * s, -.32 * s)]
    for j in range(2): d = unit(P[j + 1] - P[j]); a = unit(np.cross(d, X)); bx(b, (P[j] + P[j + 1]) / 2, (.080 * s * k, .080 * s * k, np.linalg.norm(P[j + 1] - P[j])), slot, np.array([np.cross(a, d), a, d]), .018 * s, taper=(.84, .84))


def cast_hand(b): bx(b, (0, 0, -.10), (.19, .34, .25), 'iron', None, .035, taper=(.86, .84)); bx(b, (.085, 0, -.10), (.03, .25, .17), 'gild', None, .01); [stud(b, (.10, y, -.18), X, .020, 'steel') for y in (-.11, -.035, .04, .11)]; fingers(b, 1.02)


def cast_thigh(b):
    ball(b, (0, 0, 0), .17, 'dark', 10); [barrel(b, a, a + 86, -.66, -.06, (.165, .175), (.205, .215), .04, 4, 2, 'iron', .02, .012, trim=0) for a in (-43, 47, 137, 227)]; leafplate(b, .20, .40, .03, (0, .235, -.10), FRONT, 'iron', .016); [barrel(b, -96, 96, z, z + .10, (.205 - .010 * i, .225 - .010 * i), (.195 - .010 * i, .215 - .010 * i), .03, 6, 1, 'iron', .014, trim=0) for i, z in enumerate((-.70, -.77))]; lathe(b, (0, 0, -.05), -Z, [(.15, 0), (.14, .70)], 'dark', 10)


def cast_shin(b):
    ball(b, (0, 0, 0), .15, 'dark', 10)
    for s in (1, -1): w = np.array(FRONT) @ kp.turn(Z, -s * 28); panel(b, np.array([(.008, -.20), (.12, -.10), (.17, .02), (.10, .13), (.008, .20)]) * (-s, 1), .045, (0, .185, .02), w, .016, 'iron', 2.); panel(b, np.array([(0, -.04), (.15, -.12), (.21, 0), (.15, .12), (0, .04)]) * (s, 1), .022, (s * .17, 0, .0), side(s), .010, 'gild', 2.)
    lathe(b, (0, .245, .02), Y, [(.045, -.02), (.045, .01), (.02, .04), (0, .15)], 'gild', 8)
    barrel(b, -92, 92, -.70, -.12, (.165, .17), (.195, .20), .042, 6, 2, 'iron', .022, .02, ridge=.045, trim=(0, 1)); barrel(b, 96, 264, -.70, -.12, (.16, .16), (.19, .20), .04, 5, 2, 'iron', .02, .035); tube(b, [A(0, .285, -.14), A(0, .305, -.38), A(0, .265, -.68)], .014, 'gild', 5); [stud(b, A(s * .215, 0, z), X * s, .018, 'gild') for s in (1, -1) for z in (-.24, -.42, -.60)]; lathe(b, (0, 0, -.1), -Z, [(.14, 0), (.13, .66)], 'dark', 10)


def cast_foot(b):
    bx(b, (0, .06, -.150), (.27, .56, .035), 'dark', None, .012); barrel(b, -178, 178, -.12, .06, (.165, .19), (.150, .16), .03, 10, 1, 'iron', .015, trim=1); g = [(.13, .23, .145), (.21, .215, .115), (.29, .19, .085), (.37, .15, .058)]
    for y, w, h in g: f = lambda u, v, t, y=y, w=w, h=h: np.stack([np.cos(PI * u) * (w * .62 + t) * (1 - .12 * v), y - .05 + .125 * v + 0 * u, -.160 + np.sin(PI * u) * (h * 1.18 + t) * (1 - .16 * v)], -1); shell(b, f, 6, 1, 'iron', .025, .012)
    ar.loops(b, [np.array([A(x * w, y, -.165 + z * h) for x, z in ((1, 0), (.7, .8), (0, 1), (-.7, .8), (-1, 0))]) for y, w, h in ((.40, .085, .07), (.50, .05, .05), (.60, .008, .02))], 'gild', None); bx(b, (0, -.20, -.10), (.20, .12, .13), 'iron', None, .025, taper=(.8, .7)); [lathe(b, (s * .16, -.02, -.02), X * s, [(.05, 0), (.05, .02), (0, .03)], 'gild', 8) for s in (1, -1)]


def cast_mantle(b):
    """Half of a broken rose window behind the shoulders, on the vane the fight spreads as it goes on. Origin: the chest."""
    c = A(.10, -.36, .42); n = unit(A(.20, 1, 0)); u = unit(np.cross(n, Z)); at = lambda a, r: c + (u * math.sin(rad(a)) + Z * math.cos(rad(a))) * r; g = np.random.default_rng(4); AN = [2, 26, 50, 74, 98]; end = [1.22, 1.06, 1.16, .84, .96]
    tube(b, [A(.12, -.30, -.10), A(.16, -.40, .10), at(50, .30)], .048, 'iron', 7); tube(b, [at(a, .34) for a in np.linspace(-2, 104, 9)], .032, 'gild', 6); tube(b, [at(a, .72) for a in np.linspace(-2, 80, 9)], .026, 'gild', 6); tube(b, [at(a, 1.0) for a in np.linspace(-2, 34, 6)], .024, 'gild', 5)
    for a, e in zip(AN, end):
        d = unit(at(a, 1) - at(a, 0)); s = np.cross(n, d); L = e - .30; whole = e > 1.; ar.loops(b, [np.array([at(a, .30 + L * t) + (s * x + n * y) * w for x, y in ((1, 0), (0, 1), (-1, 0), (0, -1))]) for t, w in ((0, .045), (.6, .038), (.68, .055), (.74, .036), (1, .004 if whole else .024))], 'iron', None)
        if whole and b.small: [tube(b, [at(a, e - o), at(a, e - o) + (s * q * .8 + d * .4) * .07, at(a, e - o) + (s * q * .6 + d * 1.5) * .06], [.014, .013, .005], 'gild', 4) for o in (.30, .17) for q in (1, -1)]
        stud(b, at(a, .72) + n * .035, n, .040, 'gild'); stud(b, at(a, .72) - n * .035, -n, .040, 'gild')
    for i in range(4):
        for r0, r1, skip in ((.36, .70, ()), (.745, .98, (2, 3)), (1.02, 1.14, (1, 2, 3))):
            if i in skip: continue
            a0, a1 = AN[i] + 3.2, AN[i + 1] - 3.2; am = (a0 + a1) / 2; hub = at(am, (r0 + r1) / 2) + n * .035; back = hub - n * .07; P = [at(a0, r0), at(a1, r0), at(a1, r1 * .98), at(am, r1 * (1.05 if r1 < 1 else 1.0)), at(a0, r1 * .98)]; m = len(P)
            if (i, r0) == (3, .36): P[2] = at(a1 - 6, r0 + .16); P[3] = at(am, r0 + .27)
            V = np.array(P + [hub, back]); kp.cut(b, V, [f for j in range(m) for f in ((j, (j + 1) % m, m), (j, (j + 1) % m, m + 1))], 'crystal')
    for i, (a, r, h) in enumerate(((62, .78, .44), (86, .74, .36), (108, .42, .40), (38, 1.02, .30))): shard(b, at(a, r) - n * .02, unit(at(a, 1) - at(a, 0) + n * g.uniform(-.3, .3)), .045, h, 130 + i)


# ================================================================ Stormroot Sovereign (scale 2.8)

def stone(b, c, size, seed, cuts=11, k=6, ax=None, moss=.0, slot='stone', rough=.045):
    """A weathered boulder: broken along flat planes, rough in between, with a cushion of moss on its upper side."""
    seed = abs(int(seed)) + 1; g = np.random.default_rng(seed); k = max(2, k - (1 if max(size) > .62 else 2)) if b.small else 2; V, F = [], []
    for a in range(3):
        for s in (-1, 1):
            o = len(V); u, v = [i for i in range(3) if i != a]
            for i in range(k + 1):
                for j in range(k + 1): p = np.zeros(3); p[a] = s; p[u], p[v] = 2 * i / k - 1, 2 * j / k - 1; V.append(p)
            for i in range(k):
                for j in range(k): q = [o + i * (k + 1) + j, o + (i + 1) * (k + 1) + j, o + (i + 1) * (k + 1) + j + 1, o + i * (k + 1) + j + 1]; F.append(q if s * (1 if a != 1 else -1) > 0 else q[::-1])
    V = np.array(V); V = V * .50 + V / np.linalg.norm(V, axis=1, keepdims=True) * .52; _, i = np.unique(np.round(V * 1e4).astype(int), axis=0, return_inverse=True); i = i.ravel(); W = np.zeros((i.max() + 1, 3)); W[i] = V; V = W; F = kp.gl.tris(i[np.array(F)])
    for _ in range(cuts): n = unit(g.normal(size=3)); h = g.uniform(.60, .84); e = V @ n - h; V = V - np.maximum(e, 0)[:, None] * n
    V = V * (1 + rough * kitlib.fbm(V + seed * 3.1, 2.3, 3, seed))[:, None]; M = np.eye(3) if ax is None else np.asarray(ax, float); P = (V * np.asarray(size, float) * .60) @ M + np.asarray(c, float); q = P[F]; ok = np.linalg.norm(np.cross(q[:, 1] - q[:, 0], q[:, 2] - q[:, 0]), axis=1) > 1e-6; F = F[ok]; b.wear(P, F, slot)
    if moss:
        N = np.zeros_like(P); e = np.cross(P[F[:, 1]] - P[F[:, 0]], P[F[:, 2]] - P[F[:, 0]]); [np.add.at(N, F[:, j], e) for j in range(3)]; N /= np.linalg.norm(N, axis=1, keepdims=True) + 1e-9; up = N[:, 2] + .30 * kitlib.fbm(P + seed, 4.5, 2, seed + 5); w = np.clip((up - (1 - moss)) / .30, 0, 1); keep = (w[F] > 0).any(1)
        if keep.sum() > 3: F2 = F[keep]; m = P + N * (w * (.045 + .030 * kitlib.noise(P + seed, 9., seed)) - .012)[:, None]; b.k.add(m @ b.R.T + b.o, F2, .55 + .4 * w, True, 'moss')


def root(b, P, r0, r1, seed, n=6, k=14, knots=.18, slot='root'):
    """A gnarled root along a line, thick to thin."""
    seed = abs(int(seed)); k = max(5, int(k * .72)) if b.small else max(4, k // 2); C = curve(P, k); L = np.linspace(0, 1, k); q = np.linalg.norm(np.asarray(P[-1], float) - P[0]); C = C + np.stack([kitlib.fbm(C + 9 * a + seed, 2.2, 2, seed + a) for a in range(3)], 1) * np.sin(PI * np.clip(L * 1.1, 0, 1))[:, None] * q * .05; tube(b, C, (r0 + (r1 - r0) * L ** .85) * (1 + knots * kitlib.fbm(C + seed, 6., 2, seed + 7)), slot, n)


def coil(b, z0, z1, R0, R1, turns, a0, r0, r1, seed, c=(0, 0), k=22, n=6):
    """A root that winds round a limb."""
    from mathutils.bvhtree import BVHTree
    from mathutils import Vector
    seed = abs(int(seed)); g = np.random.default_rng(seed); m = 26; T = np.linspace(0, 1, m); R = np.array(R0, float) + (np.array(R1, float) - R0) * T[:, None] if np.ndim(R0) else np.stack([R0 + (R1 - R0) * T] * 2, 1); a = np.radians(a0) + turns * 2 * PI * T + .22 * np.sin(T * 9 + seed); r = r0 + (r1 - r0) * T; V, F, _r, _s, sl, _u, _p = b.k.arrays(); F = F[np.isin(sl, [i for i, q in enumerate(b.k.slots) if q == 'stone'])]; V = (V - b.o) @ b.R
    bv = BVHTree.FromPolygons([Vector(v) for v in V], [tuple(int(i) for i in t) for t in F]) if len(F) else None; far_ = np.zeros(m)
    for i in range(m):
        d = A(np.sin(a[i]), np.cos(a[i]), 0); o = A(c[0], c[1], z0 + (z1 - z0) * T[i]); far_[i] = np.linalg.norm(R[i] * (np.sin(a[i]), np.cos(a[i]))) * .80
        hit = bv.ray_cast(Vector(o + d * 1.5), Vector(-d), 1.5) if bv else (None, None, None, None)
        if hit[3] is not None: far_[i] = min(1.5 - hit[3], far_[i] * 1.6)
    q = np.pad(far_, 2, 'edge'); top = np.max([q[i:i + m] for i in range(5)], 0); q = np.pad(top * .55 + far_ * .45, 2, 'edge'); far_ = np.mean([q[i:i + m] for i in range(5)], 0) + r * .30; sink = np.minimum(T, 1 - T) / .10; far_ -= np.clip(1 - sink, 0, 1) * r * 2.4
    P = np.stack([c[0] + np.sin(a) * far_, c[1] + np.cos(a) * far_, z0 + (z1 - z0) * T], 1); j = np.unique(np.round(np.linspace(0, m - 1, (k if b.small else max(6, k // 2)))).astype(int)); rr = r * (1 + .30 * kitlib.fbm(P + seed, 5., 2, seed + 7)) * np.clip(.45 + sink * .8, .45, 1); tube(b, P[j], rr[j], 'root', n if b.small else 4)
    if b.small:      # a thinner root beside it
        P2 = P + np.stack([np.sin(a + 1.4), np.cos(a + 1.4), 0 * a], 1) * (r * .35)[:, None] + Z * (r * (1.05 + .5 * np.sin(T * 12)))[:, None]; tube(b, P2[j], rr[j] * .45, 'root', 5)


def beard(b, P, length, n, seed, out_=(0, 0, 0), r=.018):
    """Strands of hanging moss below the points P."""
    g = np.random.default_rng(abs(int(seed))); P = np.asarray(P, float); n = int(n * .5) if b.small else 0; r *= 1.3
    for i in range(n): t = g.uniform(0, len(P) - 1.001); j = int(t); p = P[j] + (P[j + 1] - P[j]) * (t - j) + g.normal(0, .02, 3); h = length * g.uniform(.45, 1.1); w = np.asarray(out_, float) * h * .3 + g.normal(0, .07, 3) * h; tube(b, [p, p + w - Z * h * .5, p + w * .6 - Z * h], [r * g.uniform(.8, 1.5), r, r * .25], 'moss', 4)


def sov_hips(b):
    stone(b, (0, .02, -.02), (.92, .66, .44), 3, moss=.35); stone(b, (0, -.20, -.10), (.62, .36, .40), 8, 9, 5, moss=.3); stone(b, (0, .26, -.16), (.40, .26, .40), 4)
    for s in (1, -1): stone(b, (s * .36, .02, -.06), (.38, .56, .42), 5 + s, moss=.3); coil(b, .16, .02, .50, .52, .5 * s, 20 * s, .055, .030, 12 + s, k=12)
    for i, a in enumerate((-62, -36, -12, 14, 40, 66, 120, 160, 200, 240)): d = out(a); root(b, [d * (.42, .34, 0) + Z * .04, d * (.50, .42, 0) - Z * .22, d * (.46, .40, 0) - Z * (.52 + .10 * (i % 3))], .046, .012, 30 + i, 5, 7)
    beard(b, [on(a, .42, -.05) * (1.1, .85, 1) for a in np.linspace(-70, 70, 8)], .36, 26, 6, (0, .3, 0))


def sov_spine(b):
    stone(b, (0, .04, .12), (.80, .60, .40), 21); stone(b, (.02, .06, .44), (.88, .66, .42), 22, moss=.3); stone(b, (.10, -.20, .10), (.62, .34, .44), 24, 9, 5); stone(b, (-.12, -.22, .42), (.60, .36, .42), 25, 9, 5, moss=.3); [coil(b, -.08, .66, (.42, .33), (.50, .38), .65 * s, a, .085 - .010 * i, .060, 63 + a, (0, .03), 14) for i, (s, a) in enumerate(((1, 30), (-1, -40), (1, 160), (-1, 210), (1, 290)))]


def sov_chest(b):
    stone(b, (0, -.04, .16), (1.42, .92, .92), 31, 12, 8, moss=.35)
    for s in (1, -1):
        stone(b, (s * .40, .30, .20), (.62, .46, .58), 33 + s, 10, 6, kp.turn(Z, -s * 12), moss=.3); stone(b, (s * .32, -.36, .34), (.64, .52, .70), 36 + s, 10, 6, moss=.4); stone(b, (s * .66, .02, .36), (.56, .66, .50), 39 + s, moss=.5); root(b, [A(s * .34, .40, .50), A(s * .66, .34, .62), A(s * .98, .16, .50)], .075, .050, 245 + s, 6, 10); root(b, [A(s * .30, -.40, .56), A(s * .66, -.36, .66), A(s * .98, -.18, .52)], .070, .045, 247 + s, 6, 10)
        root(b, [A(s * .62, .26, .52), A(s * .46, .52, .26), A(s * .28, .54, .0), A(s * .18, .44, -.24)], .085, .045, 41 + s, 7, 12); root(b, [A(s * .20, .42, .58), A(s * .26, .56, .34), A(s * .22, .58, .14), A(s * .34, .46, -.20)], .060, .030, 43 + s, 6, 12); root(b, [A(s * .66, -.10, .56), A(s * .40, -.60, .40), A(s * .14, -.62, .02), A(s * .20, -.44, -.34)], .080, .040, 45 + s, 7, 12)
        cluster(b, (s * .30, -.46, .60), (s * .45, -.55, 1), .92, 7, 50 + s, .65, slim=.13); cluster(b, (s * .56, -.36, .26), (s * .9, -.9, .35), .52, 5, 53 + s, .7)
    cutball(b, (0, .50, .15), (.155, .10, .20), 9, 'heart', 4); [shard(b, A(q[0], .47, q[1]), unit(A(q[0] * 3, .55, (q[1] - .15) * 3)), .042, .19, 60 + i, 'heart') for i, q in enumerate(((-.11, .02), (.11, .03), (-.10, .30), (.09, .32), (0, -.06)))]
    cluster(b, (0, -.56, .16), (0, -1, .45), .60, 6, 57, .6); beard(b, [A(x, .40 - abs(x) * .3, .52) for x in (-.62, -.4, -.2, 0, .2, .4, .62)], .34, 30, 61, (0, .6, 0)); beard(b, [A(x, -.50, .50) for x in (-.6, 0, .6)], .42, 18, 62, (0, -.6, 0))


def sov_neck(b): stone(b, (0, -.02, .02), (.42, .40, .34), 71); [coil(b, -.16, .20, .24, .20, .5 * s, a, .045, .035, 72 + a, k=8) for s, a in ((1, 40), (-1, 150), (1, 260))]


def sov_head(b):
    """A face of split stone: a heavy brow over two teal eyes, a root beard, antlers of root with crystal in the forks."""
    stone(b, (0, -.03, .24), (.46, .52, .52), 81, 9, 7, moss=.45); stone(b, (0, .17, .37), (.50, .26, .16), 82, 7, 5, kp.turn(X, -14), moss=.35); stone(b, (0, .22, .20), (.12, .16, .24), 83, 6, 4); stone(b, (0, .15, .04), (.34, .28, .20), 84, 8, 5)
    for s in (1, -1):
        stone(b, (s * .165, .16, .16), (.17, .22, .20), 85 + s, 7, 4); cutball(b, (s * .105, .225, .272), (.046, .03, .030), 7, 'heart', 3); stone(b, (s * .25, -.02, .26), (.14, .30, .34), 88 + s, 7, 4)
    for i, x in enumerate((-.15, -.09, -.03, .03, .09, .15)): root(b, [A(x, .24, .03), A(x * 1.3, .32, -.14), A(x * 1.1 + .02 * (-1) ** i, .28, -.34 - .05 * (i % 3))], .030, .008, 104 + i, 5, 7)
    beard(b, [A(x, .24, .02) for x in (-.18, 0, .18)], .32, 16, 111, (0, .3, 0))


def sov_crown(b):
    """Antlers of root with crystal in the forks."""
    for s in (1, -1):
        P = [A(s * .14, -.02, .44), A(s * .34, -.10, .70), A(s * .62, -.14, .86), A(s * .72, -.10, 1.22)]; root(b, P, .075, .020, 91 + s, 7, 14); root(b, [A(s * .34, -.10, .68), A(s * .30, -.06, .94), A(s * .40, .0, 1.20)], .050, .012, 93 + s, 6, 9); root(b, [A(s * .60, -.14, .84), A(s * .86, -.20, .92), A(s * .98, -.16, 1.12)], .042, .010, 95 + s, 5, 8); root(b, [A(s * .20, -.05, .55), A(s * .14, .04, .78), A(s * .20, .10, .95)], .036, .010, 97 + s, 5, 7)
        cluster(b, (s * .60, -.13, .86), (s * .1, 0, 1), .34, 4, 98 + s, .6); shard(b, (s * .33, -.08, .70), (s * .2, .35, 1), .035, .26, 99 + s); beard(b, [A(s * .34, -.10, .70), A(s * .62, -.14, .86), A(s * .84, -.18, .92)], .26, 9, 100 + s)
    cluster(b, (0, .02, .50), (0, -.1, 1), .30, 4, 112, .55)


def sov_arm(b):
    stone(b, (.06, -.02, .10), (.80, .84, .66), 121, 12, 8, moss=.55); stone(b, (.22, .10, -.14), (.52, .60, .46), 122, 9, 6, moss=.3); stone(b, (0, 0, -.52), (.46, .50, .60), 123, 10, 6); stone(b, (-.16, 0, .06), (.52, .56, .50), 125, 9, 5, moss=.4)
    [coil(b, -.10, -.92, .32, .27, .9 * s, a, .080 - .012 * i, .046, 124 + a, k=16) for i, (s, a) in enumerate(((1, 20), (-1, 140), (1, 250), (-1, 330)))]; root(b, [A(-.20, .30, .30), A(.10, .46, .22), A(.36, .36, -.02), A(.34, .16, -.40)], .075, .035, 131, 7, 12)
    cluster(b, (.12, -.14, .38), (.35, -.35, 1), .95, 8, 132, .70, slim=.13); cluster(b, (.38, -.16, .20), (1, -.45, .55), .58, 5, 133, .65); cluster(b, (.24, .18, .34), (.5, .5, 1), .36, 4, 134, .6); beard(b, [A(.12, .40, .14), A(.38, .26, .10), A(.46, -.05, .06), A(.36, -.34, .10)], .40, 26, 135, (.5, 0, 0))


def sov_fore(b):
    stone(b, (0, 0, .0), (.44, .46, .36), 141, 8, 5, moss=.35); stone(b, (.03, 0, -.40), (.58, .60, .66), 142, 11, 7, moss=.25); stone(b, (.02, .02, -.78), (.64, .62, .40), 143, 10, 6, moss=.3); [coil(b, -.02, -.94, .29, .36, 1.0 * s, a, .075 - .010 * i, .052, 144 + a, k=17) for i, (s, a) in enumerate(((1, 60), (-1, 170), (1, 300)))]
    cluster(b, (.26, -.06, -.36), (1, -.25, .75), .66, 6, 151, .55); cluster(b, (.24, -.22, -.62), (.7, -.8, .35), .46, 4, 152, .6); shard(b, (.30, .10, -.58), (1, .5, .5), .05, .34, 153); beard(b, [A(.30, .1, -.20), A(.32, -.14, -.22)], .30, 9, 154)


def sov_hand(b):
    stone(b, (0, .0, -.13), (.32, .46, .32), 161, 9, 5, moss=.2); g = np.random.default_rng(6)
    for i in range(4):
        y = .165 - i * .11; P = [A(.02, y, -.24), A(.05, y * 1.08, -.42), A(-.03, y * 1.08, -.56), A(-.15, y, -.58)]
        for j in range(3): d = unit(P[j + 1] - P[j]); stone(b, (P[j] + P[j + 1]) / 2, (.125 - .012 * j, .115 - .010 * j, np.linalg.norm(P[j + 1] - P[j]) * 1.12), 165 + i * 3 + j, 6, 3, np.array([np.cross(Y, d), Y, d]))
    for j, (p, q) in enumerate(((A(-.04, .21, -.12), A(-.12, .29, -.30)), (A(-.12, .29, -.30), A(-.17, .22, -.44)))): d = unit(q - p); a = unit(np.cross(d, X)); stone(b, (p + q) / 2, (.13, .13, np.linalg.norm(q - p) * 1.1), 181 + j, 6, 3, np.array([np.cross(a, d), a, d]))
    coil(b, .02, -.26, .22, .20, .7, 30, .040, .022, 185, k=9)


def sov_thigh(b):
    stone(b, (.02, 0, -.18), (.56, .60, .60), 191, 10, 7, moss=.25); stone(b, (.0, -.10, -.46), (.44, .40, .50), 194, 9, 5); stone(b, (.02, .03, -.64), (.48, .52, .56), 192, 10, 6); [coil(b, .06, -.94, .33, .27, .8 * s, a, .085 - .012 * i, .055, 193 + a, k=15) for i, (s, a) in enumerate(((1, 0), (-1, 120), (1, 230), (-1, 300)))]


def sov_shin(b):
    stone(b, (0, .10, .02), (.40, .34, .36), 201, 8, 5, moss=.45); stone(b, (0, 0, -.38), (.52, .54, .66), 202, 11, 7, moss=.2); stone(b, (.02, -.06, -.74), (.44, .42, .40), 204, 9, 5); [coil(b, .02, -.92, .28, .30, .8 * s, a, .070 - .010 * i, .078, 203 + a, k=15) for i, (s, a) in enumerate(((1, 40), (-1, 160), (1, 280), (-1, 20)))]; cluster(b, (.22, .10, -.24), (1, .5, .9), .34, 4, 209, .6); beard(b, [A(-.12, .26, -.04), A(.14, .27, -.04)], .22, 7, 210, (0, .5, 0))


def sov_foot(b):
    stone(b, (0, .04, -.10), (.50, .66, .24), 211, 9, 6, moss=.3); [stone(b, (x, .38, -.13), (.16, .24, .17), 212 + i, 6, 4, moss=.2) for i, x in enumerate((-.17, 0, .17))]
    for i, a in enumerate((-70, -35, 35, 70, 125, 180, 235)): d = out(a); root(b, [d * .16 + Z * .10, d * .30 - Z * .06, d * .42 - Z * .175, d * .52 - Z * .20], .055, .014, 215 + i, 5, 8)


def sov_mantle(b):
    """A great root behind the shoulder with crystal in its forks, on the vane the fight spreads. Origin: the chest."""
    root(b, [A(.20, -.42, .10), A(.46, -.62, .52), A(.78, -.60, .96), A(.70, -.46, 1.46)], .125, .030, 221, 8, 16); root(b, [A(.50, -.62, .58), A(.92, -.72, .72), A(1.22, -.66, 1.02)], .075, .018, 222, 7, 11); root(b, [A(.74, -.60, .92), A(1.02, -.56, 1.24), A(1.08, -.44, 1.52)], .055, .014, 223, 6, 9); root(b, [A(.36, -.54, .36), A(.34, -.66, .74), A(.46, -.60, 1.10)], .058, .014, 224, 6, 9)
    cluster(b, (.76, -.60, .94), (.15, -.1, 1), .62, 6, 225, .5); cluster(b, (.50, -.64, .56), (.3, -.7, .8), .46, 5, 226, .6); cluster(b, (.98, -.70, .78), (.7, -.2, 1), .36, 4, 227, .5); beard(b, [A(.46, -.62, .52), A(.80, -.68, .68), A(1.14, -.68, .96)], .42, 20, 228); stone(b, (.34, -.52, .26), (.36, .34, .34), 229, 8, 5, moss=.5)


WALK = {'castellan': (2.2, dict(hips=cast_hips, spine=cast_spine, chest=cast_chest, neck=cast_neck, head=cast_head, crown=cast_crown, arm=cast_arm, fore=cast_fore, hand=cast_hand, thigh=cast_thigh, shin=cast_shin, foot=cast_foot, mantle=cast_mantle)),
        'sovereign': (2.8, dict(hips=sov_hips, spine=sov_spine, chest=sov_chest, neck=sov_neck, head=sov_head, crown=sov_crown, arm=sov_arm, fore=sov_fore, hand=sov_hand, thigh=sov_thigh, shin=sov_shin, foot=sov_foot, mantle=sov_mantle))}
BONE = dict(hips='Hips', spine='Spine', chest='Chest', neck='Neck', head='Head', crown='Head', mantle='Chest', arm='UpperArm', fore='Forearm', hand='Hand', thigh='Thigh', shin='Shin', foot='Foot')
BOSSES = {}
for key, (s, P) in WALK.items():
    W = bones(s); at = []
    for n in P:
        if BONE[n] in W and n != 'mantle': at.append((n, W[BONE[n]], 0))
        elif n == 'mantle': at += [(n, W['Chest'], 0), (n, W['Chest'], 1)]
        else: at += [(n, W[BONE[n] + '.R'], 0), (n, W[BONE[n] + '.L'], 1)]
    BOSSES[key] = ({n: (f, .30 * s / 2.2) for n, f in P.items()}, at, .034 if key == 'castellan' else .0)


NAMES = ['Hips', 'Spine', 'Chest', 'Neck', 'Head', 'UpperArm.L', 'Forearm.L', 'Hand.L', 'UpperArm.R', 'Forearm.R', 'Hand.R', 'Thigh.L', 'Shin.L', 'Foot.L', 'Thigh.R', 'Shin.R', 'Foot.R']


def body(key, path):
    """The bending body under the parts: one dark tube per limb, bound softly at the joints (LKB1, see LookBeast.cs)."""
    s = WALK[key][0]; W = bones(s); thin = .60 if key == 'sovereign' else 1.; V, N, T, Q, C = [], [], [], [], []; idx = {n: i for i, n in enumerate(NAMES)}; o = 0; cell = (.5 / 16, .5 / 16)

    def limb(pts, own, R, n=14, sq=(1., 1.)):
        """pts: places along the limb; own: per place {bone: weight}; R: radius per place."""
        nonlocal o
        P = np.array(pts, float); D = np.gradient(P, axis=0); D /= np.linalg.norm(D, axis=1, keepdims=True); a = np.arange(n) * 2 * PI / n
        for p, d, w, r in zip(P, D, own, R):
            x = unit(np.cross(Y, d)) if abs(d[1]) < .9 else X; y = np.cross(d, x); e = np.cos(a)[:, None] * x * sq[0] + np.sin(a)[:, None] * y * sq[1]; V.append(p + e * r * thin); N.append(e / np.linalg.norm(e, axis=1, keepdims=True)); q = np.zeros((n, 17)); [q.__setitem__((slice(None), idx[k]), f) for k, f in w.items()]; Q.append(q)
        m = len(P); T.extend([f for i in range(m - 1) for j in range(n) for j1 in [(j + 1) % n] for f in ((o + i * n + j, o + i * n + j1, o + (i + 1) * n + j1), (o + i * n + j, o + (i + 1) * n + j1, o + (i + 1) * n + j))]); T.extend([(o, o + j + 1, o + j) for j in range(1, n - 1)] + [(o + (m - 1) * n, o + (m - 1) * n + j, o + (m - 1) * n + j + 1) for j in range(1, n - 1)]); o += m * n
    k = s / 2.2; z = lambda n, d=0.: W[n] + A(0, 0, d * k)
    limb([z('Hips', -.16), z('Hips', .05), z('Spine', -.02), z('Spine', .22), z('Chest', -.10), z('Chest', .20), z('Chest', .44)], [{'Hips': 1}, {'Hips': 1}, {'Hips': .5, 'Spine': .5}, {'Spine': 1}, {'Spine': .5, 'Chest': .5}, {'Chest': 1}, {'Chest': 1}], np.array([.28, .34, .33, .33, .38, .46, .26]) * k, 16, (1., .72))
    limb([z('Neck', -.14), z('Neck', .02), z('Head', .0), z('Head', .12)], [{'Chest': .6, 'Neck': .4}, {'Neck': 1}, {'Neck': .5, 'Head': .5}, {'Head': 1}], np.array([.19, .16, .15, .12]) * k, 12)
    for S in 'LR':
        u, f, h = 'UpperArm.' + S, 'Forearm.' + S, 'Hand.' + S; sx = -1 if S == 'L' else 1
        limb([W[u] - X * sx * .34 * k - Z * .02, W[u] - X * sx * .12 * k, W[u] - Z * .14 * k, W[u] * .5 + W[f] * .5, z(f, .10), z(f, 0), z(f, -.10), W[f] * .5 + W[h] * .5, z(h, .06), z(h, -.10)], [{'Chest': 1}, {'Chest': .4, u: .6}, {u: 1}, {u: 1}, {u: .85, f: .15}, {u: .5, f: .5}, {u: .15, f: .85}, {f: 1}, {f: .7, h: .3}, {h: 1}], np.array([.17, .19, .17, .15, .145, .15, .145, .15, .13, .10]) * k, 12)
        t, c, g = 'Thigh.' + S, 'Shin.' + S, 'Foot.' + S
        limb([W[t] + A(-sx * .10 * k, 0, .12 * k), z(t, 0), W[t] * .5 + W[c] * .5, z(c, .12), z(c, 0), z(c, -.12), W[c] * .5 + W[g] * .5, z(g, .10), z(g, -.03)], [{'Hips': 1}, {'Hips': .4, t: .6}, {t: 1}, {t: .85, c: .15}, {t: .5, c: .5}, {t: .15, c: .85}, {c: 1}, {c: .7, g: .3}, {g: 1}], np.array([.18, .19, .165, .15, .15, .145, .14, .12, .13]) * k, 12)
    V, N, Q, T = np.concatenate(V), np.concatenate(N), np.concatenate(Q), np.array(T); nv = len(V); size = float(np.ptp(V, 0).max() * .92); tint = 10 if key == 'sovereign' else 15
    e = np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]]); inward = (e * N[T].mean(1)).sum(1) < 0; T[inward] = T[inward][:, ::-1]; T = T[:, ::-1]      # the game draws the other winding
    b = bytearray(b'LKB1') + struct.pack('<fi', 1.4 / size, 17)
    for n in NAMES: q = n.encode(); p = W[n]; b += struct.pack('<i', len(q)) + q + struct.pack('<3f', p[0], p[2], p[1])
    b += struct.pack('<3i', 1, nv, len(T)); d = np.zeros(nv, dtype=[('p', '<f4', 3), ('n', 'i1', 4), ('uv', '<u2', 2), ('s', 'u1', 4), ('b', 'u1', 4), ('w', 'u1', 4)]); d['p'] = V[:, [0, 2, 1]]; d['n'][:, :3] = np.round(N[:, [0, 2, 1]] * 127); d['n'][:, 3] = tint; d['uv'] = np.round(np.array(cell) * 65535); d['s'] = (255, 4 if key == 'sovereign' else 8, 120, 100); top = np.argsort(-Q, axis=1)[:, :4]; w = np.round(np.take_along_axis(Q, top, 1) * 255).astype(int); w[:, 0] += 255 - w.sum(1); d['b'] = top; d['w'] = w
    b += d.tobytes() + T.astype('<u4').tobytes(); z_ = zlib.compressobj(9, zlib.DEFLATED, -15); b = z_.compress(bytes(b)) + z_.flush(); os.makedirs(os.path.dirname(path), exist_ok=True); open(path, 'wb').write(b); print('BODY', key, 'points', nv, 'triangles', len(T), len(b) // 1024, 'kb', flush=True); return V, N, T


def plain(r):
    """The bending body for the pictures, in the dark metal of the parts."""
    V, N, T = r; T = T[:, ::-1]; C = np.ones((len(T), 3, 4)); C[..., 0] = .10; return V, T, N[T], C, np.zeros(len(T), int), ['iron'], np.zeros((len(V), 2))
