"""The parts of the Kiln Regent for kit_bosses.py: a furnace king eight metres high on an octagonal plinth, his glowing regulator in a gothic
niche behind a cage, a mask with a slit of light, a crown of six gems, arms that end in kiln hammers. One function per part, on the old pivots."""
import math, sys
import numpy as np
M_ = sys.modules.get('kit_bosses_big')
for n in ('spandrel', 'prism', 'prism_y', 'gothic', 'framed', 'FRONT', 'BACK', 'side', 'limbbox', 'knuckle', 'B', 'nut', 'stud', 'studs', 'shell', 'drumplate', 'panel', 'ringband', 'pipe', 'bars', 'lathe_arc', 'cutball', 'foot', 'on', 'out', 'row', 'lathe', 'rod', 'ball', 'torus', 'bx', 'tube', 'curve', 'X', 'Y', 'Z', 'A', 'rad', 'unit', 'kp', 'ar', 'PI'): globals()[n] = getattr(M_, n)


def king_pedestal(b):
    prism(b, [(3.10, 0), (3.10, .86), (2.62, .90), (2.46, 1.60), (1.6, 1.62)], 'dark'); prism(b, [(3.36, -.01), (3.36, .16), (3.26, .24), (3.12, .25)], 'iron'); prism(b, [(3.05, .76), (3.28, .78), (3.33, .83), (3.33, .90), (3.24, .95), (2.7, .96)], 'brass'); prism(b, [(2.40, 1.50), (2.62, 1.52), (2.62, 1.62), (2.50, 1.68), (1.7, 1.69)], 'iron')
    for i in range(8):
        b.at((0, 0, 0), kp.turn(Z, 45 * i)); k = math.tan(PI / 8)
        for s in (1, -1): panel(b, [(s * .05, -.24), (s * 1.18, -.24), (s * 1.18, .22), (s * .05, .22)], .12, (0, 3.10, .51), FRONT, .06); studs(b, [A(-s * u, 3.225, z) for u in (.16, .62, 1.07) for z in (.36, .64)], Y, .050)
        a = kp.turn(X, 12.5); ax = np.array(FRONT) @ a; O = np.array([(-.60, -.17), (.60, -.17), (.60, .05), (.44, .17), (-.44, .17), (-.60, .05)]); framed(b, O, .10, .16, .04, (0, 2.60, 1.23), ax, 'iron', 'coals', .05); bars(b, [A(x, 2.735, 1.05) for x in (-.40, -.20, 0, .20, .40)], A(0, -.075, .36), .036, 'iron', 6)
        c = out(22.5) * (3.33 / math.cos(PI / 8)); d = out(22.5); s_ = np.cross(Z, d); bx(b, c - d * .10 + Z * .47, (.44, .34, .86), 'iron', [s_, d, Z], .06, taper=(.86, .80)); bx(b, c - d * .12 + Z * .93, (.44, .38, .14), 'brass', [s_, d, Z], .04); nut(b, c + d * .055 + Z * .48, d, .085, 'brass'); c = out(22.5) * (2.62 / math.cos(PI / 8)); bx(b, c - d * .03 + Z * 1.26, (.26, .20, .60), 'brass', [s_, unit(d + Z * .22), unit(Z - d * .22)], .04)
    b.at((0, 0, 0))


def king_torso(b):
    # waist: a ribbed drum with fire between the front ribs
    lathe(b, (0, 0, 0), Z, [(1.66, 0), (1.62, .10), (1.62, 1.0), (1.74, 1.2)], 'dark', 24); ringband(b, (0, 0, .10), Z, 1.68, .20, .12, 'brass', 30); ringband(b, (0, 0, 1.06), Z, 1.80, .20, .14, 'iron', 30)
    for i in range(16):
        a = 11.25 + i * 22.5; d = out(a); s_ = np.cross(Z, d); tube(b, [on(a, 1.68, .16), on(a, 1.76, .55), on(a, 1.86, 1.02)], .075, 'iron', 7); nut(b, on(a, 1.80, .10), d, .05, 'steel')
        if 3 < i < 12: drumplate(b, 1.62, a + 3.5, a + 19, .24, .93, .07, 2, 1, 'iron', .04, 1.70)
    for a in (-56, -33, -11, 11, 33): lathe_arc(b, 1.655, a + 1, a + 22, .24, .94, 'coals', 3)
    # the chest: a box with a gothic niche; the regulator hangs in it
    bx(b, (0, -.32, 2.25), (3.70, 1.60, 2.45), 'dark', None, .06)
    for s in (1, -1):
        bx(b, (s * 1.60, .55, 2.25), (.62, .90, 2.45), 'dark', None, .04); O = [(-.44, -1.12), (.40, -1.22), (.40, 1.20), (-.20, 1.20), (-.44, .30)] if s < 0 else [(.44, -1.12), (-.40, -1.22), (-.40, 1.20), (.20, 1.20), (.44, .30)]; panel(b, O, .14, (s * 1.58, 1.02, 2.22), FRONT, .07); studs(b, [A(s * 1.58 + s * u, 1.165, 2.22 + v) for u, v in ((.30, -1.06), (.30, -.60), (.30, -.14), (.30, .32), (.30, .78), (-.02, 1.08), (.28, 1.08), (-.02, -1.02))], Y, .055)
        bx(b, (s * 1.98, 1.02, 2.22), (.16, .22, 2.56), 'brass', None, .05); bx(b, (s * 1.98, -1.10, 2.22), (.16, .22, 2.56), 'brass', None, .05); [nut(b, A(s * 2.06, y, z), X * s, .055, 'steel') for y in (1.02, -1.10) for z in (1.15, 1.9, 2.6, 3.3)]
        for y, w in ((.45, .84), (-.52, .84)):
            for z, h in ((1.58, .98), (2.80, 1.18)): panel(b, [(-w / 2, -h / 2), (w / 2, -h / 2), (w / 2, h / 2 - .14), (w / 2 - .14, h / 2), (-w / 2 + .14, h / 2), (-w / 2, h / 2 - .14)], .12, (s * 1.86, y, z), side(s), .06); studs(b, [A(s * 1.985, y + q * (w / 2 - .12), z + v * (h / 2 - .20)) for q in (1, -1) for v in (1, -1)], X * s, .050)
        framed(b, gothic(.34, .80, 4), .09, .12, .02, (s * .92, -1.12, 1.55), BACK, 'iron', 'coals', .04); panel(b, [(-.38, -.42), (.38, -.42), (.38, .42), (-.38, .42)], .10, (s * .96, -1.12, 2.98), BACK, .05); studs(b, [A(s * .96 + u * .28, -1.225, 2.98 + v * .32) for u in (1, -1) for v in (1, -1)], -Y, .05)
        # chimneys with a crowned cap
        p, q = A(s * .9, -.9, 3.55), A(s * .95, -1.05, 5.68); d = unit(q - p); L = np.linalg.norm(q - p); lathe(b, p, d, [(.48, 0), (.50, .12), (.42, .20), (.35, .26), (.325, .34), (.315, L - .42), (.35, L - .38), (.35, L - .30), (.32, L - .26), (.33, L - .16), (.42, L - .02), (.435, L + .08), (.39, L + .12), (.32, L + .08), (.28, L - .16)], 'iron', 20); lathe(b, p, d, [(.30, L - .02), (0, L - .10)], 'coals', 12); [ringband(b, p + d * z, d, .315, .10, .05, 'brass', 20) for z in (.62, 1.18)]
        for i in range(6): a = i * PI / 3; e = A(math.cos(a), math.sin(a), 0); bx(b, p + d * (L + .16) + e * .40, (.13, .10, .22), 'iron', [np.cross(Z, e), e, Z], .03, taper=(.5, .7)); nut(b, p + d * .14 + e * .47, Z, .045)
        # pauldrons: three lames over the shoulder, each with a brass lip
        for j, (e0, e1, g) in enumerate(((52, 88, .10), (22, 56, .05), (-8, 26, 0))):
            f = lambda u, v, h, e0=e0, e1=e1, g=g: np.stack([s * (2.10 + np.cos(np.radians(e0 + (e1 - e0) * v)) * (.80 + g + h) * np.cos(np.radians(-78 + 156 * u)) ** .5), np.sin(np.radians(-78 + 156 * u)) * (.98 + g + h) * np.cos(np.radians(e0 + (e1 - e0) * v)) ** .35, 3.05 + np.sin(np.radians(e0 + (e1 - e0) * v)) * (.62 + g + h)], -1)
            shell(b, f, 8, 2, 'iron', .09, .05); C = np.array([f(np.array([u]), np.array([.06]), .10)[0] for u in np.linspace(.03, .97, 11)]); tube(b, C, .042, 'brass', 7); studs(b, [f(np.array([u]), np.array([.5]), .09)[0] for u in (.14, .38, .62, .86)], X * s, .05)
    # niche: brass gothic frame, a bed of fire at its back, dark ribs; under it the slit of the ash door
    G_ = gothic(2.10, 2.42, 7); framed(b, G_, .17, .20, .62, (0, 1.08, 1.02), FRONT, 'brass', None, .06); V = np.array([(x, .46, 1.02 + z) for x, z in G_]); V = np.concatenate([V, [V.mean(0)]]); n = len(G_); F = np.array([(n, (i + 1) % n, i) for i in range(n)]); g = np.cross(V[F[0, 1]] - V[F[0, 0]], V[F[0, 2]] - V[F[0, 0]]); b.wear(V, F if g[1] > 0 else F[:, ::-1], 'coals')
    spandrel(b, [(x, 1.02 + z) for x, z in G_ * (1.08, 1.03)], -1.36, 1.36, .98, 3.46, 1.09, 'iron')
    for x in (-.70, -.35, 0, .35, .70): tube(b, [A(x, .52, 1.02), A(x, .55, 2.2), A(x * .72, .52, 3.15)], .055, 'iron', 6)
    studs(b, [A(x, 1.29, 1.02 + z) for x, z in ((-1.14, .3), (1.14, .3), (-1.14, .95), (1.14, .95), (-1.0, 1.55), (1.0, 1.55), (-.62, 2.12), (.62, 2.12))], Y, .05); bx(b, (0, 1.12, .93), (2.60, .34, .20), 'brass', None, .06)
    # shoulder deck with a moulding, a gabled back between the chimneys
    bx(b, (0, 0, 3.60), (4.30, 2.42, .26), 'iron', None, .07); bx(b, (0, 0, 3.44), (4.04, 2.30, .10), 'brass', None, .035); [nut(b, A(x, s * 1.10, 3.73), Z, .06, 'brass') for x in (-1.3, -.45, .45, 1.3) for s in (1, -1)]
    framed(b, gothic(1.05, 1.25, 6), .15, .12, .12, (0, -1.0, 3.72), FRONT, 'brass', None, .05); [tube(b, [A(x, -1.0, 3.74), A(x, -1.0, 4.60 - abs(x) * .3)], .035, 'iron', 6) for x in (-.26, 0, .26)]; [pipe(b, [A(s * 1.25, -1.20, 3.70), A(s * 1.52, -1.30, 3.4), A(s * 1.58, -1.32, 2.4), A(s * 1.58, -1.30, 1.4), A(s * 1.45, -1.10, 1.05)], .10, 'brass', 9, True, 12, (.4, .7)) for s in (1, -1)]
    bx(b, (0, -1.16, 2.2), (.50, .14, 2.50), 'iron', None, .05); [nut(b, A(0, -1.24, z), -Y, .08, 'brass') for z in (1.2, 1.85, 2.5, 3.15)]


def king_regulator(b):
    """The weak point: a cut heart of fire in a brass gimbal."""
    cutball(b, (0, 0, 0), (.80, .56, .80), 14, seed=7); torus(b, (0, 0, 0), Y, .93, .085, 'brass', 34, 8); torus(b, (0, 0, 0), Z, .78, .055, 'iron', 26, 6)
    for i in range(8): a = i * PI / 4 + PI / 8; d = A(math.cos(a), 0, math.sin(a)); t = np.cross(Y, d); bx(b, d * .93, (.13, .22, .22), 'iron', [t, Y, d], .035); nut(b, d * .93 + Y * .11, Y, .055, 'steel')
    for i in range(4): a = i * PI / 2 + PI / 4; d = A(math.cos(a), 0, math.sin(a)); tube(b, curve([d * .92 + Y * .06, d * .80 + Y * .36, d * .52 + Y * .56], 6), [.065, .06, .05, .04, .03, .02], 'brass', 7)


def king_cage(b):
    for k in range(7): x = -.9 + k * .3; tube(b, [A(x, 0, -1.02), A(x, .05, 0), A(x, 0, 1.02)], .058, 'iron', 8); lathe(b, (x, .045, -.12), Z, [(.05, 0), (.088, .03), (.088, .21), (.05, .24)], 'brass', 10); lathe(b, (x, 0, 1.05), Z, [(.05, 0), (.075, .05), (.03, .16), (0, .18)], 'iron', 7)
    for z in (1, -1): bx(b, (0, 0, z), (2.12, .20, .15), 'brass', None, .045); [nut(b, A(-.75 + k * .3, .10, z), Y, .042, 'steel') for k in range(6)]
    for s in (1, -1): bx(b, (s * 1.04, -.02, 0), (.10, .16, 1.90), 'iron', None, .035); lathe(b, (s * 1.08, 0, .60), Z, [(.06, 0), (.10, .02), (.10, .22), (.06, .24)], 'brass', 10); lathe(b, (s * 1.08, 0, -.84), Z, [(.06, 0), (.10, .02), (.10, .22), (.06, .24)], 'brass', 10)


def king_head(b):
    lathe(b, (0, 0, 0), Z, [(.86, -.02), (.88, .08), (.80, .14), (.80, .20), (.72, .28), (.45, .29)], 'brass', 24); [nut(b, on(a, .87, .04), out(a), .05, 'steel') for a in np.arange(0, 360, 30)]; bx(b, (0, -.05, .68), (1.06, .98, .92), 'dark', None, .08)
    for s in (1, -1):   # the mask: two bent halves that meet in a ridge
        w = np.array(FRONT) @ kp.turn(Z, -s * 22); f = -s; panel(b, np.array([(.02, -.30), (.30, -.24), (.62, .06), (.66, .46), (.34, .46), (.02, .40)]) * (f, 1), .10, (0, .62, .24), w, .045)
        panel(b, np.array([(.02, .60), (.66, .56), (.60, .86), (.34, .98), (.02, 1.02)]) * (f, 1), .10, (0, .62, .24), w, .045); bx(b, A(s * .34, .60, .80), (.72, .16, .10), 'brass', kp.turn(Z, -s * 22), .035)
        panel(b, [(-.46, -.46), (.42, -.40), (.46, .30), (.20, .44), (-.46, .44)] if s > 0 else [(.46, -.46), (-.42, -.40), (-.46, .30), (-.20, .44), (.46, .44)], .10, (s * .55, -.05, .70), side(s), .05); lathe(b, (s * .64, -.06, .70), X * s, [(.24, 0), (.24, .05), (.18, .09), (.10, .10), (.10, .15), (0, .16)], 'brass', 16); studs(b, [A(s * .655, y, z) for y, z in ((-.38, .36), (.28, .36), (-.38, 1.0), (.24, 1.0))], X * s, .042)
        for i in range(4): p = A(s * (.10 + i * .13), .66 - i * .055, .05); tube(b, [p, p + A(0, .06, .13), p + A(0, .0, .27)], .034, 'iron', 6)
        [studs(b, [A(0, .62, .24) + w[0] * f * u + w[1] * v + w[2] * .10], w[2], .036) for u, v in ((.52, .12), (.54, .38), (.20, -.14), (.50, .68), (.28, .88))]
    bx(b, (0, .555, .77), (1.02, .06, .13), 'core', None, .006); bx(b, (0, .52, .12), (.98, .36, .16), 'iron', None, .05); tube(b, [A(0, .735, -.02), A(0, .765, .30), A(0, .75, .66)], .045, 'brass', 7); tube(b, [A(0, .75, .86), A(0, .70, 1.10), A(0, .40, 1.24), A(0, -.30, 1.24)], .055, 'brass', 7)
    panel(b, [(-.52, -.44), (.52, -.44), (.52, .40), (-.52, .40)], .09, (0, -.50, .72), BACK, .05); panel(b, [(-.50, -.50), (.50, -.50), (.50, .46), (-.50, .46)], .08, (0, -.02, 1.10), [X, Y, Z], .05)


def king_crown(b):
    lathe(b, (0, 0, 0), Z, [(.66, -.12), (.78, -.12), (.82, -.08), (.80, .02), (.84, .09), (.80, .14), (.68, .14), (.66, -.12)], 'brass', 30)
    for i in range(6):
        b.at((0, 0, 0), kp.turn(Z, 60 * i)); a = kp.turn(X, -14); ax = np.array(FRONT) @ a; c = A(0, .72, .10)
        panel(b, [(-.12, -.06), (.12, -.06), (.085, .46), (0, .62), (-.085, .46)], .07, c, ax, .025); panel(b, [(-.12, -.06), (.12, -.06), (.085, .46), (0, .62), (-.085, .46)], .05, c, np.array(BACK) @ a, .025)
        for s in (1, -1): tube(b, curve([c + ax[0] * s * .10 + ax[1] * .02, c + ax[0] * s * .24 + ax[1] * .16, c + ax[0] * s * .22 + ax[1] * .32], 5), [.035, .034, .03, .024, .014], 'brass', 6)
        g = A(0, .72, .10) + ax[1] * .66; lathe(b, g - ax[1] * .10, ax[1], [(.03, 0), (.085, .05), (.095, .09), (.07, .10)], 'brass', 8); kp.crystal(b, g + ax[1] * .06, ax[1], .105, .30, i + 3, 6, .42, 1., 'gem'); kp.crystal(b, A(0, .82, .0), Y, .075, .09, i, 6, .5, 1., 'gem')
        d = out(30); nut(b, d * .82 - Z * .0, d, .045, 'steel')
    b.at((0, 0, 0))


def king_arm(b):
    knuckle(b, (0, 0, 0), X, .55, .84, caps=(1,)); limbbox(b, (0, 0, -.34), (0, 0, -1.90), X, .76, .76, .64, .64, .09, .055, .050, (.10, .90)); [(rod(b, A(s * .22, -.44, -.42), A(s * .22, -.44, -1.15), .085, 'iron', 9), rod(b, A(s * .22, -.44, -1.1), A(s * .20, -.36, -1.95), .048, 'bare', 7)) for s in (1, -1)]
    framed(b, gothic(.24, .62, 4), .07, .11, .02, (0, .36, -1.42), FRONT, 'brass', 'coals', .03); bars(b, [A(x, .43, -1.40) for x in (-.05, .05)], A(0, 0, .46), .022, 'iron', 5)


def king_fore(b):
    knuckle(b, (0, 0, 0), X, .45, .80); q = A(0, .42, -1.56); limbbox(b, q * .22, q, X, .64, .64, .80, .80, .09, .055, .050, (.22, .62, .97)); c = A(0, .5, -2.10)
    prism(b, [(.52, -.55), (.62, -.50), (.66, -.40), (.66, -.12), (.60, -.06), (.60, .20), (.66, .26), (.66, .42), (.56, .54), (.30, .58)], 'iron', 8, c); prism(b, [(.60, -.06), (.69, -.02), (.69, .16), (.60, .20)], 'brass', 8, c)
    for i in range(8): a = 45. * i; d = out(a); nut(b, c + d * .69 + Z * .07, d, .055, 'steel'); stud(b, c + d * .66 - Z * .26, d, .055); stud(b, c + d * .66 + Z * .34, d, .045)
    lathe(b, c - Z * .57, -Z, [(.52, -.02), (0, 0)], 'coals', 8); [bx(b, c + A(x, 0, -.575), (.09, 1.06, .07), 'iron', None, .02) for x in (-.36, -.12, .12, .36)]; bx(b, c + A(0, 0, -.575), (1.10, .10, .075), 'iron', None, .02)
    for s in (1, -1): [bx(b, c + A(s * .42, y, .56), (.16, .16, .16), 'brass', None, .04) for y in (-.42, .42)]


KING = {'pedestal': (king_pedestal, .9), 'torso': (king_torso, .9), 'regulator': (king_regulator, .6), 'cage': (king_cage, .3), 'head': (king_head, .5), 'crown': (king_crown, .3), 'arm': (king_arm, .6), 'fore': (king_fore, .6)}
KING_AT = [('pedestal', (0, 0, 0), 0), ('torso', (0, 0, 1.6), 0), ('regulator', (0, 1.2, 3.8), 0), ('cage', (0, 1.95, 3.8), 0), ('head', (0, .1, 5.5), 0), ('crown', (0, .1, 6.65), 0), ('arm', (2.5, 0, 4.6), 0), ('arm', (-2.5, 0, 4.6), 1), ('fore', (2.5, 0, 2.4), 0), ('fore', (-2.5, 0, 2.4), 1)]
BOSSES = {'king': (KING, KING_AT, .125)}
