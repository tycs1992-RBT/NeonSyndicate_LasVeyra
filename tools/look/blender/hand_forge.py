"""Look Revamp, run 5: the FORGED gauntlets he wears at rest. Fitted armour instead of a can, four outlines.

blender -b --factory-startup -t 4 -P hand_forge.py -- <folder for .bytes> <folder for proof pictures or -> [+lib=<folder of kitlib.py>] [ember storm void glass gems]

glove_<f>_cuff   forearm bone, origin at the elbow: four or five overlapping lames (wide at the elbow, narrow at the wrist,
                 a thin flat panel on the inside), worked lips, rivets, light at the foot of every lip, and the family's crest
                 on the outside: EMBER a furnace mouth and three coals leaning back, STORM two prongs swept back past the
                 elbow and zigzag lips, VOID a crescent that wraps the arm and smooth domes, GLASS a folded fan of panes
glove_<f>_back   hand bone, origin at the wrist: two lames, a knuckle guard with four knuckles, the socket of the heart
glove_<f>_heart  the heart crystal, origin in its socket, full size (the code shrinks it for lower core levels)
glove_<f>_seg, glove_<f>_tip   a finger plate for a segment 0.035 long and 0.018 thick (the code scales it), and the tip
glove_stud       one stud of the mastery row, origin in its seat, looks along +b (the code hangs five and lights some)
glove_gems_1 to _5 (wrist band of the cuff) and glove_gems_1_hand to _5_hand (round the heart): the stones of a rarity
Axes as in hand_gloves.py: a along the arm to the fingertips, b out of the back of the hand, t to the thumb; in the
game's bones x = b, y = -a, z = t. Slots: steel, rim, gem, the family's crystal and light, and "gap": the light between
the plates. REACH lines print how far a part stands off the skin, STUDS lines the seats of the mastery row for the rules.
"""
import sys
sys.dont_write_bytecode = True
import bpy, os, math
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
for q in sys.argv:
    if q.startswith('+lib='): sys.path.insert(0, q[5:])
import kitlib
import hand_gloves as hg
from hand_gloves import L, A, U, FAM, KNUCKLE, SEG, THICK, fore, back, fing, G

PI = math.pi
V0, V1 = -.48, PI + .48                  # the lames cover the arm from here to here, the rest is the flat inside
SA = math.radians(140.)                  # the mastery row: outside and back, where the camera behind him sees it
STUD_X = (.56, .65, .74, .83, .92)       # along the forearm, shares of its length
HEART_A = .042                           # the heart crystal on the back of the hand
ea, eb, et = A(1, 0, 0), A(0, 1, 0), A(0, 0, 1)
CUFF = {
    'ember': dict(top=.30, n=4, fat0=.012, fat1=.004, th=.0065, lean=(.008, .010, .013, .014), rough=.0016, zig=.024, teeth=-1, nv=16, smooth=False, riv=6, bulge=0., mouth=.030),
    'storm': dict(top=.36, n=5, fat0=.003, fat1=.002, th=.0038, lean=(.006, .006, .006, .006, .008), rough=0., zig=.014, teeth=5, nv=20, smooth=False, riv=4, bulge=0.),
    'void': dict(top=.34, n=4, fat0=.006, fat1=.003, th=.0050, lean=(.005, .005, .006, .008), rough=0., zig=.016, teeth=-2, nv=16, smooth=True, riv=3, bulge=.005),
    'glass': dict(top=.34, n=5, fat0=.003, fat1=.002, th=.0035, lean=(.007, .007, .007, .007, .009), rough=0., zig=.020, teeth=-3, nv=8, smooth=False, riv=4, bulge=0.),
}
REACH = {}
SEATS = {}


class F(G):
    """the smith's tools on top of the old ones: shards, domes, horns and panes"""
    def shard(s, slot, p, d, ln, r, sides=5, mid=.62, fat=.85, squash=1., wide=None, keep=2, jag=.12):
        """a crystal that grows out of p along d; squash flattens it across `wide`"""
        if s.lod > keep: return
        sides = (sides, max(4, sides - 1), 3)[s.lod]; d = U(d); ref = et if wide is None else np.asarray(wide, float)
        u = U(ref - d * (ref @ d)); v = np.cross(d, u); an = s.g.uniform(0, 1) + np.arange(sides) * 2 * PI / sides; kk = 1 + s.g.uniform(-jag, jag, 8)[:sides]
        ring = np.cos(an)[:, None] * u + np.sin(an)[:, None] * v * squash
        V = list(p - d * .003 + ring * (r * kk)[:, None]) + list(p + d * ln * mid + ring * (r * fat * kk)[:, None]) + [p + d * ln]
        Fc = [(j, (j + 1) % sides, sides + (j + 1) % sides, sides + j) for j in range(sides)] + [(sides + j, sides + (j + 1) % sides, 2 * sides) for j in range(sides)]
        W = []
        for f in Fc: c = np.mean([V[i] for i in f], 0); W.append(c - (p + d * ((c - p) @ d)) + d * r * .15)
        s.put(slot, V, Fc, W)

    def dome(s, slot, p, n, r, h, sides=8, rings=3, long=1., along=(1, 0, 0), keep=2):
        """a smooth round boss on p"""
        if s.lod > keep: return
        sides = (sides, max(5, sides - 2), 6)[s.lod]; rings = (rings, 2, 2 if r > .012 else 1)[s.lod]; n = U(n); al = np.asarray(along, float); u = U(al - n * (al @ n)); v = np.cross(n, u)
        an = np.arange(sides) * 2 * PI / sides; V = []
        for k in range(rings):
            ph = k / rings * PI / 2; V += list(p - n * (.002 if k == 0 else 0.) + (np.cos(an)[:, None] * u * long + np.sin(an)[:, None] * v) * r * math.cos(ph) + n * h * math.sin(ph))
        V.append(p + n * h)
        Fc = [(k * sides + j, k * sides + (j + 1) % sides, (k + 1) * sides + (j + 1) % sides, (k + 1) * sides + j) for k in range(rings - 1) for j in range(sides)]
        Fc += [((rings - 1) * sides + j, (rings - 1) * sides + (j + 1) % sides, rings * sides) for j in range(sides)]
        s.put(slot, V, Fc, [np.mean([V[i] for i in f], 0) - (p - n * r * .3) for f in Fc], True)

    def horn(s, slot, P, R, sides=6, keep=2, smooth=True):
        """a round body through points with its own thickness at each of them, closed at both ends"""
        if s.lod > keep: return
        idx = list(range(0, len(P), 1 + s.lod))
        if idx[-1] != len(P) - 1: idx.append(len(P) - 1)
        P = [np.asarray(P[i], float) for i in idx]; R = [R[i] for i in idx]; n = (sides, max(4, sides - 2), 4 if sides > 4 else 3)[s.lod]; an = np.arange(n) * 2 * PI / n; V = []
        for i, p in enumerate(P):
            d = U(P[min(i + 1, len(P) - 1)] - P[max(i - 1, 0)]); up = A(0, p[1], p[2]); up = U(up - d * (up @ d)); sd = np.cross(d, up)
            V += list(p + (np.cos(an)[:, None] * sd + np.sin(an)[:, None] * up) * R[i])
        Fc = [(i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n, (i + 1) * n + j) for i in range(len(P) - 1) for j in range(n)]
        W = [np.mean([V[i] for i in f], 0) - (P[k // n] + P[k // n + 1]) / 2 for k, f in enumerate(Fc)]
        Fc += [tuple(range(n)), tuple((len(P) - 1) * n + j for j in range(n))]; W += [P[0] - P[1], P[-1] - P[-2]]
        s.put(slot, V, Fc, W, smooth)

    def shell(s, slot, f, u0, u1, v0, v1, nu, nv, base, th, lean, rough=0., smooth=False):
        """a real plate: a skin of its own thickness that lifts off the arm towards u1, open underneath, both sides drawn"""
        nu, nv = (nu, max(1, nu // 2), 1)[s.lod], (nv, max(2, nv // 2), max(2, nv // 3))[s.lod]
        R = s.g.normal(0, 1, (12, 12)); O = []; I = []; N = []
        for i in range(nu + 1):
            for j in range(nv + 1):
                fu, fv = i / nu, j / nv; u = u0 + (u1 - u0) * fu; v = v0 + (v1 - v0) * fv; h = base + lean * fu
                p, n = f(u, v, h + th + rough * R[i % 12, j % 12] * (s.lod == 0)); O.append(p); I.append(f(u, v, h)[0]); N.append(n)
        m = nv + 1; V = O + I; q = len(O); Fc = []; W = []; c = np.mean(O, 0)
        for i in range(nu):
            for j in range(nv):
                a = (i * m + j, i * m + j + 1, (i + 1) * m + j + 1, (i + 1) * m + j); w = N[a[0]] + N[a[2]]; Fc.append(a); W.append(w)
                if s.lod < 2: Fc.append(tuple(x + q for x in a)); W.append(-w)
        edge = [(i * m, (i + 1) * m) for i in range(nu)] + [(i * m + nv, (i + 1) * m + nv) for i in range(nu)] + [(j, j + 1) for j in range(nv)] + [(nu * m + j, nu * m + j + 1) for j in range(nv)]
        for x, y in edge: Fc.append((x, y, y + q, x + q)); W.append((V[x] + V[y]) / 2 - c)
        s.put(slot, V, Fc, W, smooth)

    def pane(s, slot, p, d, ln, w, nrm, th=.003, keep=2):
        """a thin clear kite that leaves p along d, flat across nrm"""
        if s.lod > keep: return
        d = U(d); nrm = U(np.asarray(nrm, float) - d * (np.asarray(nrm, float) @ d)); sd = np.cross(nrm, d); V = []
        for z in (th / 2, -th / 2):
            V += [p - sd * w * .16 + nrm * z, p + sd * w * .16 + nrm * z, p + d * ln * .68 + sd * w + nrm * z, p + d * ln + nrm * z * .3, p + d * ln * .74 - sd * w + nrm * z]
        Fc = [(0, 1, 2, 3, 4), (5, 6, 7, 8, 9)] + [(j, (j + 1) % 5, 5 + (j + 1) % 5, 5 + j) for j in range(5)]; c = np.mean(V, 0)
        s.put(slot, V, Fc, [nrm, -nrm] + [np.mean([V[i] for i in f], 0) - c for f in Fc[2:]])


def tri(v, teeth):
    """the line of a lip round the arm, 0 to 1: teeth > 0 a zigzag, -1 one broad tongue on the outside, -2 a round scallop, -3 two folds"""
    k = (v - V0) / (V1 - V0)
    if teeth > 0: return abs((k * teeth) % 1. - .5) * 2.
    if teeth == -1: return max(0., 1. - abs(k - .60) * 2.4)
    if teeth == -2: return .5 + .5 * math.cos((k - .60) * 2 * PI)
    return abs((k * 2 + .25) % 1. - .5) * 2.


def lames(fam):
    """the lames of a cuff from the wrist to the elbow: (wrist end, elbow end, lean, skin function)"""
    P = CUFF[fam]; x0, x1 = L * P['top'], L * .985
    prof = lambda u: float(np.interp(u, [x0, x1], [P['fat0'], P['fat1']]))
    f = lambda u, v, o: fore(u, v, o + prof(u))
    b = np.linspace(x1 - .006, x0, P['n'] + 1); out = []
    for i in range(P['n']):
        uw, ue = b[i] + (.010 if i else 0.), b[i + 1]
        def g(u, v, o, uw=uw, ue=ue, last=i == P['n'] - 1):
            fu = min(1., max(0., (u - uw) / (ue - uw)))
            flare = P.get('mouth', 0.) * fu * fu * min(1., max(.2, (v - V0) / 1.5)) if last else 0.
            return f(u - P['zig'] * tri(v, P['teeth']) * fu if P['zig'] else u, v, o + P['bulge'] * math.sin(PI * fu) + flare)
        out.append((uw, ue, P['lean'][i], g))
    return P, f, prof, x0, x1, out


def top(fam, x, v=PI / 2):
    """how high the metal of a cuff stands over the bare sleeve at x along the arm, on the line v round it"""
    P, f, prof, x0, x1, ls = lames(fam); h = prof(x) + .001; z = P['zig'] * tri(v, P['teeth']) if P['zig'] else 0.
    for uw, ue, lean, g in ls:
        u = (x - z * uw / (ue - uw)) / (1. - z / (ue - uw)); fu = (u - uw) / (ue - uw)
        if 0. <= fu <= 1.: h = max(h, prof(u) + .001 + P['th'] + lean * fu + P['bulge'] * math.sin(PI * fu))
    return h


def cuff(fam):
    def fn(k):
        s = F(k, 'forge' + fam); cry, lit = FAM[fam]; P, f, prof, x0, x1, ls = lames(fam); th = P['th']; rad = lambda p_: A(0, p_[1], p_[2])
        s.patch('steel', f, x0 + .004, x1 - .004, V0 + .03, V1 - .03, 2, 10, .0003, .0009, smooth=True)                 # the dark sleeve under the lames
        s.patch('steel', f, x0 + .012, x1 - .004, V1, V0 + 2 * PI, 2, 4, .0003, .0022, smooth=True)                   # the thin flat inside
        for x in (x0 + (x1 - x0) * .3, x0 + (x1 - x0) * .78): s.bar('rim', [f(x, v, .0032)[0] for v in np.linspace(V1 - .05, V0 + 2 * PI + .05, 5)], .007, .0022, rad, keep=1)   # two straps
        for i, (uw, ue, lean, g) in enumerate(ls):
            s.shell('steel', g, uw, ue, V0, V1, 3, P['nv'], .001, th, lean, P['rough'], P['smooth'])
            m = 2 * P['teeth'] + 1 if P['teeth'] > 0 else P['nv'] + 1
            s.bar('rim', [g(ue, v, .001 + th + lean + .0008)[0] for v in np.linspace(V0 + .02, V1 - .02, m)], .0042, .0032, rad, keep=1)    # the worked lip
            if i < len(ls) - 1: nx = ls[i + 1]; s.patch('gap', nx[3], nx[0] + .004, nx[0] - .016, V0 + .10, V1 - .10, 1, P['nv'], .001 + th + .0004, .0008, lean=nx[2] * .4, keep=1)   # light on the next lame, under the lip
            for v in np.linspace(.35, PI - .35, P['riv']):
                p, n = g(uw + (ue - uw) * .30, v + .11 * (i % 2), .001 + th + lean * .30); s.gem('rim', p, n, .0030, .0024, 5, keep=0)
        s.patch('rim', lambda u, v, o: fore(u, v, o), x1 - .005, x1 + .005, V0, V1, 1, 14, .004, .0055, smooth=True)   # the band at the wrist, where the stones sit
        seat = []
        for x in STUD_X:                                                                                               # the seats of the mastery row
            h = top(fam, L * x, SA) + .0006; p, n = fore(L * x, SA, h); seat.append(h); s.gem('rim', p - n * .001, n, .0105, .0028, 8, flat=.9, keep=1)
        SEATS[fam] = seat
        base = lambda x, o=0.: fore(L * x, PI / 2, top(fam, L * x) + o)
        if fam == 'ember':      # three thick coals lean back out of torn collars, the top lame is the furnace mouth
            for i, (x, ln, r) in enumerate(((.47, .060, .024), (.63, .054, .021), (.79, .044, .018))):
                p, n = base(x); d = U(eb * .78 - ea * .62)
                s.gem('steel', p, d, r * 1.55, .009, 7, 1.1, flat=.75); s.shard(cry, p + d * .003, d, ln, r, 6, mid=.70, fat=1.02, jag=.2)
                for q in (-1, 1): s.shard('hot', p + et * q * r * .95 + d * .002, U(d + et * q * .45), ln * .46, r * .42, 4, keep=1)
            s.patch('gap', f, x0 + .030, x0 + .008, V0 + .05, V1 - .05, 1, 12, .0016, .0012, keep=1)
            for v in np.linspace(.15, PI - .15, 6): p, n = fore(x0 + .022, v, .014); s.shard('hot', p, U(n - ea * .8), .014, .006, 4, keep=0)   # embers in the mouth
        elif fam == 'storm':    # two prongs swept back past the elbow, small fins behind them
            for x, dd, ln, r in ((.56, (-.97, .24), .190, .017), (.39, (-.84, .54), .126, .015)):
                p, n = base(x, -.002); d = U(ea * dd[0] + eb * dd[1]); side = np.cross(et, d)
                s.gem('steel', p, U(eb * .8 + d * .5), .016, .008, 6, 1.5, (1, 0, 0), flat=.8); s.shard(cry, p, d, ln, r, 4, mid=.30, fat=.92, squash=.38, wide=side, jag=.05)
                for q in (-1, 1): s.bar(lit, [p + d * ln * .10 + et * q * (r * .40), p + d * ln * .78 + et * q * .0022], .0020, .0016, et * q, keep=0, sides=3)
            for x in (.72, .83, .93): p, n = base(x); s.shard(cry, p, U(eb * .75 - ea * .66), .030, .0065, 4, mid=.3, squash=.4, wide=ea, jag=.05, keep=1)
        elif fam == 'void':     # a crescent wraps the arm like a horn, smooth dark domes
            Pp = []; R = []
            for j in range(19):
                ph = math.radians(-50 + j * 280 / 18); w = math.cos((ph - PI / 2) / math.radians(140) * PI / 2); x = L * (.37 + .24 * w)
                Pp.append(fore(x, ph, top(fam, x, ph) + .001 + .024 * w)[0]); R.append(.003 + .023 * w ** 1.3)
            s.horn(cry, Pp, R, 7); s.horn(lit, [p_ + U(A(0, p_[1], p_[2])) * r * .86 - ea * r * .5 for p_, r in zip(Pp[4:15], R[4:15])], [r * .16 for r in R[4:15]], 3, keep=1, smooth=False)
            for x, an, r, h in ((.86, PI / 2, .024, .019), (.40, PI / 2, .040, .030), (.50, PI / 2 + 1.15, .022, .015), (.50, PI / 2 - 1.15, .022, .015), (.74, PI / 2 + 1.0, .017, .012), (.90, PI / 2 + 1.1, .012, .008)):
                p, n = fore(L * x, an, top(fam, L * x, an) - .001); s.dome('steel', p, n, r, h, 9, 3); s.dome(lit, p + n * h * .93, n, r * .22, r * .12, 5, 1, keep=1)
        else:                   # a folded fan of clear panes on the outside, tall and flat
            p0, n0 = base(.83, .002); s.gem('steel', p0 - n0 * .002, n0, .017, .008, 6, 1.5, flat=.8); s.gem('ice', p0 + n0 * .004, n0, .0105, .011, 6, 1.5)
            for i, deg in enumerate((8, 22, 38, 54, 72)):
                th_ = math.radians(deg); d = U(-ea * math.cos(th_) + eb * math.sin(th_)); ln = min(.250, .058 / math.sin(th_)); q = 1 if i % 2 else -1
                pp = p0 + et * q * .0035 + d * .004; s.pane('glass', pp, d, ln, min(.034, ln * .185), et + np.cross(et, d) * q * .30, .0032)
                for z in (-1, 1): s.bar(lit, [pp + d * .012 + et * z * .0026, pp + d * ln * .93 + et * z * .0012], .0020, .0014, et * z, keep=1 if z < 0 else 0, sides=3)
    return fn


def hand_top(a):
    """how high the metal of the back plate stands over the hand at a"""
    return .001 + .0040 + .0040 * (.072 - a) / .062


def backplate(fam):
    def fn(k):
        s = F(k, 'forgeback' + fam); cry, lit = FAM[fam]; wide = lambda a: .034 + .009 * min(1, a / .08)
        f = lambda u, v, o: back(u, v * wide(u), o); rough = .0009 if fam == 'ember' else 0.
        s.patch('steel', f, .008, .092, -.98, .98, 2, 4, .0003, .0009)
        s.patch('steel', f, .072, .010, -.96, .96, 3, 5, .001, .0040, rough=rough, lean=.0040, smooth=fam == 'void')                 # the long lame over the hand
        s.patch('steel', f, .094, .066, -.99, .99, 2, 5, .001, .0040, rough=rough, lean=.0045, smooth=fam == 'void')                 # the short one behind the knuckles
        for u, h in ((.010, .0098), (.066, .0103)): s.bar('rim', [f(u, v, h)[0] for v in np.linspace(-.97, .97, 5)], .0034, .0026, eb, keep=1)
        s.patch('gap', f, .064, .057, -.85, .85, 1, 4, .001 + .0040 + .0012, .0008, keep=1)
        for v in (-1, 1): s.patch('rim', f, .012, .092, v - .07, v + .04, 3, 1, .002, .0040)
        for v in (-.62, .62): p, n = f(.058, v, hand_top(.058)); s.gem('rim', p, n, .0026, .0020, 5, keep=0)
        for i, t in enumerate(KNUCKLE):                                                                                             # four real knuckles
            p, n = back(.093, t, .0062); n = U(n + ea * .30)
            if fam == 'ember': s.gem('steel', p, n, .0100, .0070, 5, 1.1, (0, 0, 1), flat=.7); s.shard('hot', p + n * .004, n, .0125, .0056, 5, mid=.6, fat=.95, jag=.2)
            elif fam == 'storm': s.gem('steel', p, n, .0092, .0060, 4, 1.25, (1, 0, 0), flat=.6); s.shard(cry, p + n * .003, U(n * .75 - ea * .65), .017, .0042, 4, mid=.3, squash=.5, wide=ea, jag=.05)
            elif fam == 'void': s.dome('steel', p, n, .0102, .0088, 8, 3); s.dome(lit, p + n * .0082, n, .0034, .0022, 5, 1, keep=1)
            else: s.gem('steel', p, n, .0092, .0055, 6, 1.1, (0, 0, 1), flat=.7); s.gem('ice', p + n * .0035, n, .0054, .0105, 6, 1.5, (1, 0, 0), flat=.75)
        p, n = back(HEART_A, 0, hand_top(HEART_A) - .0006); s.gem('rim', p, n, .0205, .0040, 8, 1.12, flat=.88)                      # the socket of the heart
    return fn


def heart(fam):
    def fn(k):
        s = F(k, 'heart' + fam); cry, lit = FAM[fam]; p = A(0, 0, 0); n = eb; main = 'hot' if fam == 'ember' else 'ice' if fam == 'glass' else lit if fam == 'void' else cry
        r = {'ember': (.0165, .0230, 7, 1.12, .55), 'storm': (.0130, .0235, 6, 1.5, .5), 'void': (.0165, .0190, 4, 1.15, .8), 'glass': (.0140, .0245, 6, 1.4, .6)}[fam]
        s.gem(main, p, n, r[0], r[1], r[2], r[3], flat=r[4])
        for q, an in ((1, .6), (-1, 2.4), (1, 4.3)):
            c = p + (ea * math.cos(an) * r[3] + et * math.sin(an)) * r[0] * .78; s.shard(lit if fam != 'glass' else 'ice', c, U(n + (c - p) * 55), r[1] * .62, r[0] * .30, 4, keep=1)
    return fn


def stud(k):
    s = F(k, 'stud'); s.gem('rim', A(0, -.0006, 0), eb, .0088, .0034, 6, flat=.85, keep=1); s.gem('gap', A(0, .0014, 0), eb, .0064, .0068, 6, flat=.6)


def segment(fam, tip):
    def fn(k):
        s = F(k, 'forgeseg' + fam + str(tip)); cry, lit = FAM[fam]; end = SEG + .003 if tip else SEG - .0035
        shrink = (lambda a: 1 - .55 * max(0, (a - SEG * .45) / (end - SEG * .45)) ** 1.6) if tip else (lambda a: 1.)
        f = lambda u, v, o: (lambda p, n: (A(p[0], p[1] * shrink(u), p[2] * shrink(u)), n))(*fing(u, v, o))
        s.patch('steel', f, end, .0040, -1.28, 1.28, 2, 5, .0006, .0024, lean=.0020, rough=.0005 if fam == 'ember' else 0., smooth=fam == 'void')
        s.bar('rim', [f(.0040, v, .0050)[0] for v in (-1.2, -.6, 0, .6, 1.2)], .0022, .0018, lambda p_: A(0, p_[1], p_[2]), keep=1)
        s.patch('gap', f, .0034, .0004, -1.05, 1.05, 1, 3, .0008, .0010, keep=1)
        if tip:    # a blunt crystal cap over the fingertip, 4 mm past it
            q = [f(end - .004, v, .0018)[0] for v in (-.9, 0, .9)]; pt = A(SEG + .004, .0015, 0); V = q + [f(end - .004, -.9, -.004)[0], f(end - .004, .9, -.004)[0], pt]
            Fc = [(0, 1, 5), (1, 2, 5), (2, 4, 5), (4, 3, 5), (3, 0, 5), (0, 3, 4, 2, 1)]; c = np.mean(V, 0); s.put(cry, V, Fc, [np.mean([V[i] for i in g], 0) - c for g in Fc])
        else: s.bar('steel', [f(.010, 0, .0042)[0], f(end - .004, 0, .0034)[0]], .0030, .0022, eb, keep=0, sides=3)
    return fn


def gems(step, hand):
    def fn(k):
        s = F(k, 'gems%d%d' % (step, hand))
        def stone(p, n, r):
            s.gem('rim', p - n * .0008, n, r * 1.35, .0028, 5, flat=.9, keep=0); s.gem('gem', p + n * .0008, n, r, r * .85, 5)
        if hand:   # round the socket of the heart: 2 stones, then 2 more for every step
            for i in range(2 * step):
                an = (i + .5) * PI / step + (0 if step > 1 else PI / 2); a = HEART_A + math.cos(an) * .0265; p, n = back(a, math.sin(an) * .0245, hand_top(a) + .0002); stone(p, n, .0030)
        else:      # on the band at the wrist: 3 stones, then 2 more for every step, spreading from the outside
            for i in range(2 * step + 1): p, n = fore(L * .985, PI * .62 + (i - step) * .27, .0096); stone(p, n, .0040)
    return fn


def reach(name, res, skin):
    V = res[0][0]; D = np.stack([-V[:, 2], V[:, 0], V[:, 1]], 1); REACH[name] = float(max(skin(p) for p in D)); print('REACH', name, round(REACH[name] * 1000, 1), 'mm', flush=True)


def turned(res):
    """every face of a part must look away from its inside: count the triangles whose stored normal disagrees with their winding"""
    V, T, N = res[0][0], res[0][1], res[0][2]; n = np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]]); return int(((n * N.mean(1)).sum(1) < 0).sum())


SKIN_FREE = lambda p: float(np.linalg.norm(p))

if __name__ == '__main__':
    args = sys.argv[sys.argv.index('--') + 1:]; out = args[0]; pics = None if args[1] == '-' else args[1]; want = [a for a in args[2:] if not a.startswith('+')] or list(FAM) + ['gems']
    ALL = {}
    def mk(name, fn, skin):
        res = kitlib.make(name, fn, out, seed=3, ao=.03, samples=16, ground=False, preview=None); ALL[name] = res; reach(name, res, skin)
        bad = turned(res)
        if bad: print('TURNED', name, bad, flush=True)
    for fam in FAM:
        if fam not in want: continue
        mk('glove_%s_cuff' % fam, cuff(fam), hg.SKIN_FORE); mk('glove_%s_back' % fam, backplate(fam), hg.SKIN_BACK); mk('glove_%s_heart' % fam, heart(fam), SKIN_FREE)
        mk('glove_%s_seg' % fam, segment(fam, False), hg.SKIN_FING); mk('glove_%s_tip' % fam, segment(fam, True), hg.SKIN_FING)
        print('STUDS', fam, ', '.join('%.4ff' % h for h in SEATS[fam]), flush=True)
    mk('glove_stud', stud, SKIN_FREE)
    if 'gems' in want:
        for step in range(1, 6): mk('glove_gems_%d' % step, gems(step, False), hg.SKIN_FORE); mk('glove_gems_%d_hand' % step, gems(step, True), hg.SKIN_BACK)
    for fam in FAM:
        if fam not in want: continue
        full = [len(ALL['glove_%s_%s' % (fam, q)][l][1]) * m for l in range(3) for q, m in (('cuff', 1), ('back', 1), ('heart', 1), ('seg', 10), ('tip', 5))]
        tot = [sum(full[l * 5:l * 5 + 5]) + 5 * len(ALL['glove_stud'][l][1]) + (len(ALL['glove_gems_5'][l][1]) + len(ALL['glove_gems_5_hand'][l][1]) if 'gems' in want else 0) for l in range(3)]
        print('FULL', fam, 'triangles of one gauntlet at mythic, three levels:', tot, flush=True)
    if pics:
        import hand_forge_proof
        hand_forge_proof.run(ALL, [f for f in FAM if f in want], pics)
