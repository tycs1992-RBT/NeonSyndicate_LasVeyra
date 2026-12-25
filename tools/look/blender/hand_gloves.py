"""Look Revamp, hand moves: the crystal GAUNTLETS he wears at rest, four families, close to the skin.

blender -b --factory-startup -t 4 -P hand_gloves.py -- <folder for .bytes> <folder for pictures or -> [+lib=<folder of kitlib.py>] [ember storm void glass gems]

glove_<f>_cuff  forearm bone, origin at the elbow: a bracer over the last 60 percent of the forearm, open under the arm
glove_<f>_back  hand bone, origin at the wrist: the back plate with one larger cut stone and a knuckle ridge
glove_<f>_seg   one finger bone, origin in the joint: a plate for a segment 0.035 long and 0.018 thick (the code scales it)
glove_<f>_tip   the last joint, slim, ends 4 mm past the finger
glove_gems_1 to _5 (forearm) and glove_gems_1_hand to _5_hand (hand): small flat stones, one more ring for every step
Shapes are laid out for the RIGHT hand in arm axes: a along the arm to the fingertips, b out of the back of the hand, t to
the thumb. In the game's bones that is x = b, y = -a, z = t; the code mirrors x for the left hand. Arm 0.268 m (body 1.03).
Slots: steel, the family's crystal and its light (ember/hot, storm/spark, void/voidlit, glass/ice/crack), rim (takes the
rarity's metal and colour), gem (the small stones of the rarity). REACH lines print how far a part stands off the skin.
"""
import sys
sys.dont_write_bytecode = True
import bpy, os, math
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
for q in sys.argv:
    if q.startswith('+lib='): sys.path.insert(0, q[5:])
import kitlib

L = .268
A = lambda *v: np.array(v, float)
U = lambda v: np.asarray(v, float) / max(1e-9, np.linalg.norm(v))
M = lambda P: np.stack([np.asarray(P, float).reshape(-1, 3)[:, 1], np.asarray(P, float).reshape(-1, 3)[:, 2], -np.asarray(P, float).reshape(-1, 3)[:, 0]], 1)
FAM = {'ember': ('ember', 'hot'), 'storm': ('storm', 'spark'), 'void': ('void', 'voidlit'), 'glass': ('glass', 'crack')}
KNUCKLE = (.028, .009, -.010, -.027)      # where the four fingers leave the hand (RigLayout.SetFingers)
SEG, THICK = .035, .018
REACH = {}


def fore(x, ang, out=0.):
    """the sleeve of the forearm: ang 0 the thumb side, 90 degrees the back of the hand"""
    rt = np.interp(x, [0, .10, .20, L], [.068, .066, .060, .052]); rb = np.interp(x, [0, .10, .20, L], [.068, .066, .058, .046])
    c, s = math.cos(ang), math.sin(ang); n = U(A(0, s / rb, c / rt)); return A(x, rb * s, rt * c) + n * out, n


def back(a, t, out=0.):
    """the back of the hand, gently domed; half as wide as the hand at t = 0.046"""
    k = t / .046; n = U(A(0, 1, k * .45)); return A(a, .0135 + .0035 * (1 - k * k), t) + n * out, n


def fing(a, th, out=0., r=THICK / 2):
    n = A(0, math.cos(th), math.sin(th)); return A(a, 0, 0) + n * (r + out), n


class G:
    def __init__(s, k, name): s.k = k; s.lod = k.lod; s.g = np.random.default_rng(sum(map(ord, name)))
    def put(s, slot, V, F, want, smooth=False):
        V = M(V); T = []; W = []
        for f, w in zip(F, want): T += [(f[0], f[i], f[i + 1]) for i in range(1, len(f) - 1)]; W += [w] * (len(f) - 2)
        T = np.array(T); W = M(W); n = np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]]); bad = (n * W).sum(1) < 0; T[bad] = T[bad][:, ::-1]
        s.k.add(V, T, None, smooth, slot)
    def patch(s, slot, f, u0, u1, v0, v1, nu, nv, out, thick, rough=0., lean=0., cut=None, keep=2, smooth=False):
        """a plate that lies on a skin: f(u, v, out) gives the point. lean lifts the far edge in u (overlapping leaves);
        cut(i/nu, j/nv) narrows it (0 to 1 of the half width in v)"""
        if s.lod > keep: return
        nu, nv = (nu, max(1, nu // 2), 1)[s.lod], (nv, max(1, nv // 2), 1 if s.lod == 2 and nv < 4 else max(2, nv // 3) if s.lod == 2 else nv)[s.lod]
        R = s.g.normal(0, 1, (12, 12)); O = []; I = []; N = []
        for i in range(nu + 1):
            for j in range(nv + 1):
                fu, fv = i / nu, j / nv; k = 1. if cut is None else cut(fu, fv); u = u0 + (u1 - u0) * fu; v = (v0 + v1) / 2 + (v1 - v0) * (fv - .5) * k
                p, n = f(u, v, out + thick + lean * fu + rough * R[i % 12, j % 12] * (s.lod == 0)); O.append(p); I.append(f(u, v, out * .2)[0]); N.append(n)
        m = nv + 1; V = O + I; q = len(O); F = []; W = []; c = np.mean(O, 0)
        for i in range(nu):
            for j in range(nv): F.append((i * m + j, i * m + j + 1, (i + 1) * m + j + 1, (i + 1) * m + j)); W.append(N[i * m + j] + N[(i + 1) * m + j + 1])
        edge = [(i * m, (i + 1) * m) for i in range(nu)] + [(i * m + nv, (i + 1) * m + nv) for i in range(nu)] + [(j, j + 1) for j in range(nv)] + [(nu * m + j, nu * m + j + 1) for j in range(nv)]
        for x, y in edge: F.append((x, y, y + q, x + q)); W.append((V[x] + V[y]) / 2 - c)
        s.put(slot, V, F, W, smooth)
    def gem(s, slot, p, n, r, h, sides=6, long=1., along=(1, 0, 0), keep=2, flat=.55):
        """a low cut stone that sits on p; long stretches it along `along`"""
        if s.lod > keep: return
        sides = (sides, max(3, sides - 2), 3)[s.lod]; n = U(n); u = U(A(*along) - n * (A(*along) @ n)); v = np.cross(n, u); an = s.g.uniform(0, 1) + np.arange(sides) * 2 * math.pi / sides; kk = 1 + s.g.uniform(-.12, .12, 8)[:sides]
        ring = np.cos(an)[:, None] * u * long + np.sin(an)[:, None] * v; V = list(p - n * .0015 + ring * (r * kk)[:, None]) + list(p + n * h * flat + ring * (r * .6 * kk)[:, None]) + [p + n * h]
        F = [(j, (j + 1) % sides, sides + (j + 1) % sides, sides + j) for j in range(sides)] + [(sides + j, sides + (j + 1) % sides, 2 * sides) for j in range(sides)]
        s.put(slot, V, F, [np.mean([V[i] for i in f], 0) - (p - n * r * .5) for f in F])
    def bar(s, slot, P, w, h, up, keep=2, sides=4):
        """a ridge or band through points, w wide and h high, closed at both ends"""
        if s.lod > keep: return
        P = [np.asarray(p, float) for p in P]
        if s.lod == 2 and len(P) > 2: P = [P[0], P[len(P) // 2], P[-1]]
        V = []; n = sides; an = math.pi / n + np.arange(n) * 2 * math.pi / n
        for i, p in enumerate(P):
            d = U(P[min(i + 1, len(P) - 1)] - P[max(i - 1, 0)]); uu = up(p) if callable(up) else np.asarray(up, float); uu = U(uu - d * (uu @ d)); sd = np.cross(d, uu)
            V += list(p + sd * (np.cos(an) * w * .7)[:, None] + uu * (np.sin(an) * h * .7)[:, None])
        F = [(i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n, (i + 1) * n + j) for i in range(len(P) - 1) for j in range(n)] + [tuple(range(n)), tuple((len(P) - 1) * n + j for j in range(n))]
        W = [np.mean([V[i] for i in f], 0) - P[min(k // n, len(P) - 2) if k < (len(P) - 1) * n else 0] for k, f in enumerate(F)]; W[-2] = P[0] - P[1]; W[-1] = P[-1] - P[-2]
        s.put(slot, V, F, W)


def plates(s, fam, f, u0, u1, v0, v1, size=1.):
    """the family's way of covering a skin with worn metal, its light in the seams. size 1 for the cuff, smaller for a finger."""
    cry, lit = FAM[fam]; g = s.g; du, dv = u1 - u0, v1 - v0; th = .0045 * size
    s.patch(lit, f, u0 + du * .03, u1 - du * .03, v0 + dv * .03, v1 - dv * .03, 3, 8, .0006, .0012 * size, keep=1)       # the light under the plates
    if fam == 'ember':      # rough cinder plates, broken in rows, glowing seams between
        rows = 3 if size > .8 else 1; cols = (4, 3, 4) if size > .8 else (2,)
        for i in range(rows):
            a0, a1 = u0 + du * i / rows, u0 + du * (i + 1) / rows; b = np.linspace(v0, v1, cols[i] + 1); b[1:-1] += g.normal(0, .06, cols[i] - 1) * dv / cols[i]
            for j in range(cols[i]): s.patch('steel', f, a0 + du * .007, a1 - du * .007, b[j] + dv * .007, b[j + 1] - dv * .007, 3, 3, .001, th * g.uniform(.9, 1.6), rough=.0013 * size, cut=lambda fu, fv, q=g.uniform(.90, 1.): 1 - (1 - q) * abs(fu - .5) * 2)
    elif fam == 'storm':    # thin bands that coil around the arm, the light runs between them
        n = 7 if size > .8 else 3
        for i in range(n):
            a0 = u0 + du * i / n; sk = du / n * .55
            s.patch('steel', lambda u, v, o, a0=a0: f(a0 + (u - a0) + sk * (v - v0) / dv, v, o), a0 + du * .01, a0 + du / n * .80, v0, v1, 1, 10, .001, th * .8, smooth=True)
    elif fam == 'void':     # dark slabs folded over each other: flat faces, hard edges
        n = 3 if size > .8 else 1; m = 4 if size > .8 else 2
        for i in range(n):
            for j in range(m): a0 = u0 + du * (i / n - (.04 if i else 0)); s.patch('steel', f, a0, u0 + du * (i + 1) / n - du * .015, v0 + dv * j / m + dv * .01, v0 + dv * (j + 1) / m - dv * .01, 1, 2 if size > .8 else 1, .001, th * 1.25, lean=.0035 * size * (1 if (i + j) % 2 else .2))
    else:                   # clear leaves that overlap like scales, pointing to the hand
        rows = 4 if size > .8 else 1; n = 5 if size > .8 else 1
        s.patch('steel', f, u0, u1, v0, v1, 2, 8, .0008, th * .45, smooth=True)
        for i in range(rows):
            for j in range(n + (i % 2) - (0 if size > .8 else i % 2)):
                c = v0 + dv * (j + .5 - .5 * (i % 2)) / n; a0 = u0 + du * (i / rows - .02); s.patch('glass', f, a0, min(u1, a0 + du / rows * 1.22), c - dv / n * .52, c + dv / n * .52, 3, 2, .0022 * size, th * .5, lean=.004 * size, cut=lambda fu, fv: 1 - fu ** 2 * .9)


def cuff(fam):
    def fn(k):
        s = G(k, 'cuff' + fam); cry, lit = FAM[fam]; f = lambda u, v, o: fore(u, v, o); v0, v1 = -.62, math.pi + .62; x0, x1 = L * .40, L * .985
        plates(s, fam, f, x0 + .008, x1 - .008, v0 + .04, v1 - .04)
        for x in (x0, x1): s.patch('rim', f, x - .005, x + .005, v0, v1, 1, 14, .004, .0055, smooth=True)                        # the trim at both ends
        for v in (v0, v1): s.patch('rim', f, x0, x1, v - .035, v + .035, 4, 1, .003, .004)                                       # and along the open side
        p, n = fore(L * .70, math.pi / 2, .006)
        if fam == 'ember':
            s.gem('hot', p, n, .017, .014, 7, 1.25); [s.gem(cry, fore(L * (.50 + .09 * i), math.pi / 2 + (.5 if i % 2 else -.5) * (1.2 + .3 * i), .005)[0], fore(L * .6, math.pi / 2 + (.5 if i % 2 else -.5) * 1.3)[1], .010, .011, 5, 1.5, keep=1) for i in range(5)]
        elif fam == 'storm':
            s.gem(cry, p, n, .012, .012, 6, 2.2)
            for i in range(8): an = math.pi / 2 + (i - 3.5) * .36; q, m = fore(L * (.52 + .05 * (i % 3)), an, .0065); s.bar(cry if i % 2 else lit, [q, fore(L * (.80 + .04 * (i % 2)), an + .10, .0075)[0]], .0034, .0034, m, keep=1, sides=3)
        elif fam == 'void':
            s.gem(cry, p, n, .019, .013, 4, 1.3, flat=.8); [s.gem(lit if i % 2 else cry, fore(L * (.52 + .14 * i), math.pi / 2 + (1.25 if i % 2 else -1.25), .007)[0], fore(L * .6, math.pi / 2 + (1.25 if i % 2 else -1.25))[1], .012, .009, 4, 1.4, flat=.8, keep=1) for i in range(4)]
        else:
            s.gem('ice', p, n, .014, .013, 6, 1.7); [s.bar(lit, [fore(L * .46, math.pi / 2 + q, .0105)[0], fore(L * .70, math.pi / 2 + q * .6, .0125)[0], fore(L * .93, math.pi / 2 + q, .0105)[0]], .0022, .0022, lambda p_: A(0, p_[1], p_[2]), keep=0, sides=3) for q in (-1.0, 1.0)]
    return fn


def backplate(fam):
    def fn(k):
        s = G(k, 'back' + fam); cry, lit = FAM[fam]; wide = lambda a: .034 + .009 * min(1, a / .08)
        f = lambda u, v, o: back(u, v * wide(u), o)
        plates(s, fam, f, .010, .088, -.96, .96, .62)
        s.patch('rim', f, .006, .013, -1, 1, 1, 5, .002, .0042)                                                                  # trim at the wrist
        for v in (-1, 1): s.patch('rim', f, .010, .090, v - .06, v + .05, 3, 1, .002, .0036)
        for i, t in enumerate(KNUCKLE):                                                                                         # the knuckle ridge: one stud over every finger
            p, n = back(.092, t, .003); s.gem('steel', p, n + A(.25, 0, 0), .0085, .0085, 5, 1.15, (0, 0, 1)); s.gem(lit, p + n * .0045, n + A(.25, 0, 0), .0036, .0042, 4, keep=0)
        p, n = back(.050, 0, .0045); r = {'ember': (.0135, .0105, 7, 1.15), 'storm': (.0105, .010, 6, 1.7), 'void': (.014, .0095, 4, 1.2), 'glass': (.012, .011, 6, 1.45)}[fam]
        s.gem('steel', p - n * .001, n, r[0] * 1.32, .0045, 8, r[3], flat=.9); s.gem('hot' if fam == 'ember' else 'ice' if fam == 'glass' else cry, p + n * .002, n, r[0], r[1], r[2], r[3])
    return fn


def segment(fam, tip):
    def fn(k):
        s = G(k, 'seg' + fam + str(tip)); cry, lit = FAM[fam]; end = SEG + .003 if tip else SEG - .0035
        shrink = (lambda a: 1 - .55 * max(0, (a - SEG * .45) / (end - SEG * .45)) ** 1.6) if tip else (lambda a: 1.)
        f = lambda u, v, o: (lambda p, n: (A(p[0], p[1] * shrink(u), p[2] * shrink(u)), n))(*fing(u, v, o))
        plates(s, fam, f, .0035, end, -1.30, 1.30, .36)
        if tip:    # the slim cap over the fingertip, a blunt point 4 mm past it
            q = [f(end - .004, v, .0018)[0] for v in (-.9, 0, .9)]; pt = A(SEG + .004, .0015, 0); V = q + [f(end - .004, -.9, -.004)[0], f(end - .004, .9, -.004)[0], pt]
            F = [(0, 1, 5), (1, 2, 5), (2, 4, 5), (4, 3, 5), (3, 0, 5), (0, 3, 4, 2, 1)]; c = np.mean(V, 0); s.put(cry, V, F, [np.mean([V[i] for i in g], 0) - c for g in F])
        else: s.patch('rim', f, .0025, .0065, -1.34, 1.34, 1, 4, .0008, .0022, keep=1)
        s.bar(lit, [f(.008, 0, .0036)[0], f(end - .006, 0, .0036)[0]], .0016, .0014, (0, 1, 0), keep=0, sides=3)
    return fn


def gems(step, hand):
    def fn(k):
        s = G(k, 'gems%d%d' % (step, hand))
        def stone(p, n, r):
            s.gem('rim', p - n * .0008, n, r * 1.35, .0028, 5, flat=.9, keep=0); s.gem('gem', p + n * .0008, n, r, r * .85, 5)
        if hand:   # around the larger stone of the back plate: 2 stones, then 2 more for every step
            for i in range(2 * step): an = (i + .5) * math.pi / step + (0 if step > 1 else math.pi / 2); p, n = back(.050 + math.cos(an) * .024, math.sin(an) * .021, .0062); stone(p, n, .0032)
        else:      # rings of stones around the cuff: one more ring for every step
            for j, x in enumerate((.985, .40, .70, .55, .85)[:step]):
                for i in range(9): p, n = fore(L * x, -.45 + i * (math.pi + .9) / 8, .0098 if j < 2 else .0072); stone(p, n, .0034)
    return fn


def reach(name, res, skin):
    """how far the part stands off the skin, in metres"""
    V = res[0][0]; D = np.stack([-V[:, 2], V[:, 0], V[:, 1]], 1); REACH[name] = float(max(skin(p) for p in D)); print('REACH', name, round(REACH[name] * 1000, 1), 'mm', flush=True)


SKIN_FORE = lambda p: (lambda a: np.linalg.norm(p[1:]) - np.linalg.norm(fore(min(max(p[0], 0), L), a)[0][1:]))(math.atan2(p[1], p[2]))
SKIN_BACK = lambda p: p[1] - back(p[0], p[2])[0][1]
SKIN_FING = lambda p: max(np.linalg.norm(p[1:]) - THICK / 2, p[0] - SEG)

if __name__ == '__main__':
    args = sys.argv[sys.argv.index('--') + 1:]; out = args[0]; pics = None if args[1] == '-' else args[1]; want = [a for a in args[2:] if not a.startswith('+')] or list(FAM) + ['gems']
    mk = lambda name, fn, skin: reach(name, kitlib.make(name, fn, out, seed=3, ao=.03, samples=16, ground=False, preview=pics), skin)
    for fam in FAM:
        if fam not in want: continue
        mk('glove_%s_cuff' % fam, cuff(fam), SKIN_FORE); mk('glove_%s_back' % fam, backplate(fam), SKIN_BACK); mk('glove_%s_seg' % fam, segment(fam, False), SKIN_FING); mk('glove_%s_tip' % fam, segment(fam, True), SKIN_FING)
    if 'gems' in want:
        for step in range(1, 6): mk('glove_gems_%d' % step, gems(step, False), SKIN_FORE); mk('glove_gems_%d_hand' % step, gems(step, True), SKIN_BACK)
