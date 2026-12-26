"""Look Revamp, run 5: the FORGED gauntlets he wears at rest. Fitted armour instead of a can, four outlines.

blender -b --factory-startup -t 4 -P hand_forge.py -- <folder for .bytes> <folder for proof pictures or -> [+lib=<folder of kitlib.py>] [ember storm void glass gems]

glove_<f>_cuff   forearm bone, origin at the elbow: four or five overlapping lames (wide at the elbow, narrow at the wrist,
                 a thin flat panel on the inside), worked lips, rivets, light at the foot of every lip, and on the outside the
                 seats: the mastery row and the core stone on the back, a seam of light along the elbow edge, a padded mouth
glove_<f>_crest  hung like the cuff, the family's one big part growing out of splits in the plates: EMBER three coals
                 leaning back, STORM two thick forked prongs swept back past the elbow, VOID a crescent that wraps the
                 arm, GLASS one broad flat pane with a squared top
glove_<f>_back   hand bone, origin at the wrist: two lames, a knuckle guard with four knuckles, the socket of the heart
glove_<f>_heart  the heart crystal, origin in its socket, full size (the code shrinks it for lower core levels)
glove_<f>_seg, glove_<f>_tip   a finger plate for a segment 0.035 long and 0.018 thick (the code scales it), and the tip
glove_stud       one stud of the mastery row, origin in its seat, looks along +b (the code hangs five and lights some)
glove_gems_1 to _5 (wrist band of the cuff) and glove_gems_1_hand to _5_hand (round the heart): the stones of a rarity
Axes as in hand_gloves.py: a along the arm to the fingertips, b out of the back of the hand, t to the thumb; in the
game's bones x = b, y = -a, z = t. Slots: steel, rim (elbow mouth, wrist band, heart socket), lip (the worn bright edge of every other plate), pad (dark
leather), gem, the family's crystal and light, and "gap": the light between the plates (on the cuff gap0, gap1, gap2: wrist, middle and elbow third, for the climbing charge). REACH lines print how far a part stands off the skin, STUDS lines the seats of the mastery row for the rules.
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


def fore(x, ang, out=0.):
    """the sleeve of the forearm as he really is: no wider at the elbow than at the wrist, so the cuffs follow the arm"""
    rt = np.interp(x, [0, .10, .20, L], [.047, .047, .049, .052]); rb = np.interp(x, [0, .10, .20, L], [.046, .046, .046, .046])
    c, s = math.cos(ang), math.sin(ang); n = U(A(0, s / rb, c / rt)); return A(x, rb * s, rt * c) + n * out, n


hg.fore = fore
V0, V1 = -.48, PI + .48                  # the lames cover the arm from here to here, the rest is the flat inside
SA = math.radians(168.)                  # the mastery row: on the back of the cuff, where the camera behind him sees it
STUD_X = (.40, .47, .54, .61, .68)       # along the forearm from the elbow, shares of its length
CORE_X = .86                             # the core stone on the back of the cuff, near the wrist
HEART_A = .042                           # the heart crystal on the back of the hand
ea, eb, et = A(1, 0, 0), A(0, 1, 0), A(0, 0, 1)
CUFF = {
    'ember': dict(top=.30, n=4, fat0=.006, fat1=.004, th=.0065, lean=(.004, .005, .005, .006), rough=.0016, zig=.024, teeth=-1, nv=16, smooth=False, riv=6, bulge=0., mouth=.005),
    'storm': dict(top=.36, n=5, fat0=.003, fat1=.002, th=.0046, lean=(.004, .004, .004, .004, .005), rough=0., zig=.014, teeth=5, nv=20, smooth=False, riv=4, bulge=0.),
    'void': dict(top=.34, n=4, fat0=.006, fat1=.002, th=.0050, lean=(.003, .003, .004, .004), rough=0., zig=.012, teeth=-2, nv=16, smooth=True, riv=3, bulge=.0050),
    'glass': dict(top=.34, n=5, fat0=.003, fat1=.002, th=.0046, lean=(.005, .005, .005, .005, .006), rough=0., zig=.020, teeth=-3, nv=8, smooth=False, riv=4, bulge=0.),
}
def third(x):
    """the light zone of a place along the forearm: 0 the wrist third of the cuff, 1 the middle, 2 the elbow"""
    return 0 if x >= L * .76 else 1 if x >= L * .55 else 2


REACH = {}
SEATS = {}
CORE = {}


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

    def torn(s, p, d, r, n=7, h=.005):
        """the torn lip of a split in the plate round p: teeth of bright metal bent up along d"""
        if s.lod > 1: return
        d = U(d); ref = et if abs(d @ et) < .9 else ea; u = U(ref - d * (ref @ d)); v = np.cross(d, u)
        for j in range(n if s.lod == 0 else (n + 1) // 2):
            an = (j + s.g.uniform(-.25, .25)) * 2 * PI / (n if s.lod == 0 else (n + 1) // 2); o = math.cos(an) * u + math.sin(an) * v
            s.shard('lip', p + o * r - d * .003, U(d + o * s.g.uniform(.5, 1.)), h * s.g.uniform(.8, 1.4) + .003, r * .42, 3, mid=.35, fat=.8, keep=1)

    def sprinkle(s, slot, fam, x, n=6, spread=.05, v0=PI / 2):
        """small shards in the seams near a crystal"""
        if s.lod > 0: return
        for j in range(n):
            xx = L * x + s.g.uniform(-spread, spread); vv = v0 + s.g.uniform(-.55, .55); p, nn = fore(xx, vv, top(fam, xx, vv) - .0015)
            s.shard(slot, p, U(nn + A(*s.g.uniform(-.4, .4, 3))), s.g.uniform(.007, .013), .0030, 4, keep=0)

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
        for x in (x0 + (x1 - x0) * .3, x0 + (x1 - x0) * .78): s.bar('pad', [f(x, v, .0032)[0] for v in np.linspace(V1 - .05, V0 + 2 * PI + .05, 5)], .007, .0022, rad, keep=1)   # two straps
        for i, (uw, ue, lean, g) in enumerate(ls):
            s.shell('steel', g, uw, ue, V0, V1, 3, P['nv'], .001, th, lean, P['rough'], P['smooth'])
            m = 2 * P['teeth'] + 1 if P['teeth'] > 0 else P['nv'] + 1
            s.bar('rim' if i == len(ls) - 1 else 'lip', [g(ue, v, .001 + th * .55 + lean)[0] for v in np.linspace(V0 + .02, V1 - .02, m)], .0056, th * .5 + .0016, rad, keep=1)    # the worked lip
            if i < len(ls) - 1 and fam != 'void': nx = ls[i + 1]; s.patch('gap%d' % third(nx[0]), nx[3], nx[0] + .004, nx[0] - .016, V0 + .10, V1 - .10, 1, P['nv'], .001 + th + .0004, .0008, lean=nx[2] * .4, keep=1)   # light on the next lame, under the lip
            for v in np.linspace(.35, PI - .35, P['riv']):
                p, n = g(uw + (ue - uw) * .30, v + .11 * (i % 2), .001 + th + lean * .30); s.gem('lip', p, n, .0030, .0024, 5, keep=0)
        s.patch('rim', lambda u, v, o: fore(u, v, o), x1 - .005, x1 + .005, V0, V1, 1, 14, .004, .0055, smooth=True)   # the band at the wrist, where the stones sit
        uw, ue, lean, g = ls[-1]; Pp = []; R = []                                                                       # the dark padded lip that closes the mouth against the sleeve
        for v in np.linspace(V0, V1, 15):
            po = g(ue, v, .001 + lean)[0]; pi_ = f(ue - P['zig'] * tri(v, P['teeth']), v, .0004)[0]; Pp.append((po + pi_) / 2 + ea * .004); R.append(np.linalg.norm(po - pi_) / 2 + .0014)
        s.horn('pad', Pp, R, 5, keep=1)
        s.patch('gap2', g, ue + .0090, ue + .0035, 1.75, V1 - .05, 1, max(4, P['nv'] // 2), .001 + th + lean * (1 - .009 / (uw - ue)) + .0004, .0011, lean=lean * .0055 / (uw - ue))   # the seam of light along the elbow edge, on the back
        if fam == 'ember':                                                                                              # the notched top edge: merlons of steel with coals between them
            vs = np.linspace(V0 + .25, V1 - .25, 9)
            for j, v in enumerate(vs):
                p = g(ue, v, .001 + th * .5 + lean)[0]; n = U(A(0, p[1], p[2]))
                if j % 2 == 0: s.shard('steel', p + ea * .004, U(-ea + n * .12), .020, .0085, 4, mid=.75, fat=1., jag=.04)
                else: s.shard('hot', p + ea * .004 - n * .002, U(-ea + n * .25), .012, .0060, 4, keep=1)
        for va in (math.radians(196.), math.radians(140.)):                                                             # two channels of light from the wrist to the elbow, in three zones: the charge climbs them
            xs = np.linspace(L * .965, x0 + .012, 26); pts = [fore(x, va, top(fam, x, va) + .0006)[0] for x in xs]
            for z in range(3):
                run = [p_ for x, p_ in zip(xs, pts) if third(x) == z]
                if len(run) > 1: s.bar('gap%d' % z, run, .0075, .0020, rad, keep=2 if va > 3. else 1)
        seat = []
        for x in STUD_X:                                                                                               # the seats of the mastery row
            h = top(fam, L * x, SA) + .0006; p, n = fore(L * x, SA, h); seat.append(h); s.gem('lip', p - n * .001, n, .0105, .0028, 8, flat=.9, keep=1)
        SEATS[fam] = seat
        h = top(fam, L * CORE_X, SA) + .0006; p, n = fore(L * CORE_X, SA, h); CORE[fam] = h; s.gem('lip', p - n * .001, n, .0200, .0034, 8, flat=.88, keep=1); s.torn(p, n, .0175, 8, .004)   # the split the core stone grows out of
    return fn


def crest(fam):
    """the family's one big part, on its own so that a named pair can hang another in its place"""
    def fn(k):
        s = F(k, 'crest' + fam); cry, lit = FAM[fam]; P, f, prof, x0, x1, ls = lames(fam)
        base = lambda x, o=0.: fore(L * x, PI / 2, top(fam, L * x) + o)
        if fam == 'ember':      # three thick coals lean back out of splits in the plates, the top lame is the furnace mouth
            for i, (x, ln, r) in enumerate(((.47, .074, .025), (.63, .066, .022), (.79, .054, .019))):
                p, n = base(x); d = U(eb * .78 - ea * .62)
                s.torn(p, d, r * 1.12, 8, .005); s.shard(cry, p - d * .010, d, ln + .010, r, 6, mid=.70, fat=1.02, jag=.2)
                for q in (-1, 1): s.shard('hot', p + et * q * r * .95 + d * .002, U(d + et * q * .45), ln * .46, r * .42, 4, keep=1)
                s.sprinkle('hot', fam, x, 2, .03)
            s.patch('gap2', f, x0 + .030, x0 + .008, V0 + .05, V1 - .05, 1, 12, .0016, .0012, keep=1)
        elif fam == 'storm':    # ONE long spike swept back far past the elbow, broad from behind and thin from the side
            x, ln, r = .56, .285, .0165; p, n = base(x, -.002); d = U(-ea * .981 + eb * .195); side = np.cross(et, d)
            s.torn(p, U(eb * .8 + d * .5), r * 1.1, 7, .004); s.shard(cry, p - d * .010, d, ln + .010, r, 5, mid=.22, fat=.95, squash=.5, wide=side, jag=.05)
            for q in (-1, 1): s.bar(lit, [p + d * .012 + et * q * (r * .5), p + d * ln * .85 + et * q * .0024], .0026, .0018, et * q, keep=1 if q < 0 else 0, sides=3)
            for x in (.72, .83, .93): p, n = base(x); s.shard(cry, p - n * .004, U(eb * .75 - ea * .66), .026, .0065, 4, mid=.3, squash=.4, wide=ea, jag=.05, keep=1)
            s.sprinkle(cry, fam, .50, 5, .05)
        elif fam == 'void':     # a round crescent moon stands on the outside, horns up, its belly sunk in the plate
            Rc = .062; pc = base(.58, -.007)[0]; C = pc + eb * Rc; ths = np.linspace(-1.45, 1.45, 15)
            Pp = [C + Rc * (-ea * math.sin(t_) - eb * math.cos(t_)) for t_ in ths]; R = [.0025 + .0200 * math.cos(t_ / 1.45 * PI / 2) for t_ in ths]
            s.horn(cry, Pp, R, 7); s.horn(lit, [p_ + U(C - p_) * r * .9 for p_, r in zip(Pp[2:13], R[2:13])], [r * .2 for r in R[2:13]], 3, keep=1, smooth=False)
            s.torn(pc + eb * .006, eb, .020, 8, .004)
            s.sprinkle(cry, fam, .56, 7, .05)
        else:                   # one broad flat shield fin on the outside, no spike
            ln, th_, xa, xb = .056, .0055, .90, .90 - .140 / L; d = U(-ea * .30 + eb * .954)
            pA = base(xa, -.010)[0]; pB = base(xb, -.010)[0]; V = []; h = ln + .010
            for z in (th_ / 2, -th_ / 2): V += [pA + et * z, pB + et * z, pB + d * h * .68 - ea * .010 + et * z * .8, pB + d * h + ea * .020 + et * z * .6, pA + d * h - ea * .026 + et * z * .6, pA + d * h * .68 + et * z * .8]
            Fc = [(0, 1, 2, 3, 4, 5), (6, 7, 8, 9, 10, 11)] + [(j, (j + 1) % 6, 6 + (j + 1) % 6, 6 + j) for j in range(6)]; c = np.mean(V, 0)
            s.put('glass', V, Fc, [et, -et] + [np.mean([V[i] for i in g_], 0) - c for g_ in Fc[2:]])
            tA, tB = pA + d * h - ea * .026, pB + d * h + ea * .020
            s.bar(lit, [tB, tA], .0062, .0022, d, keep=1)
            for z in (-1, 1): s.bar(lit, [pA + d * .020 + et * z * th_ / 2, pA * .5 + pB * .5 + d * h * .5 + et * z * th_ * .45, tB - d * .006 + et * z * th_ * .32], .0024, .0012, et * z, keep=1 if z < 0 else 0, sides=3)
            for j in range(9):
                xx = xa + (xb - xa) * j / 8
                for q in (-1, 1): pq, nq = base(xx); s.shard('lip', pq + et * q * .0058 - nq * .002, U(nq + et * q * .7), .0068, .0034, 3, mid=.35, fat=.8, keep=1)
            s.sprinkle('ice', fam, .68, 6, .05)
    return fn


def hand_top(a):
    """how high the metal of the back plate stands over the hand at a"""
    return .001 + .0040 + .0040 * (.072 - a) / .062


def backplate(fam):
    def fn(k):
        s = F(k, 'forgeback' + fam); cry, lit = FAM[fam]; wide = lambda a: .034 + .009 * min(1, a / .08)
        f = lambda u, v, o: back(u, v * wide(u), o * (1. - .6 * min(1., abs(v)) ** 3)); rough = .0009 if fam == 'ember' else 0.
        s.patch('pad', f, .004, .094, -1.06, 1.06, 2, 6, .0003, .0011, smooth=True, cut=lambda a, b: 1. - .2 * abs(2 * a - 1) ** 3)                                                  # dark leather under the plates
        s.patch('steel', f, .072, .010, -.96, .96, 3, 7, .001, .0040, rough=rough, lean=.0040, smooth=True, cut=lambda a, b: 1. - .2 * a ** 3)                 # the long lame over the hand, round at the wrist                 # the long lame over the hand
        s.patch('steel', f, .094, .066, -.99, .99, 2, 7, .001, .0040, rough=rough, lean=.0045, smooth=True, cut=lambda a, b: 1. - .16 * (1 - a) ** 2)                 # the short one behind the knuckles
        for u, h, w in ((.010, .0098, .77), (.066, .0103, .97)): s.bar('lip', [f(u, v, h)[0] for v in np.linspace(-w, w, 7)], .0040, .0030, eb, keep=1)
        s.patch('gap', f, .064, .057, -.85, .85, 1, 4, .001 + .0040 + .0012, .0008, keep=1)
        for v in (-.62, .62): p, n = f(.058, v, hand_top(.058)); s.gem('lip', p, n, .0026, .0020, 5, keep=0)
        for i, t in enumerate(KNUCKLE):                                                                                             # four real knuckles
            p, n = back(.093, t, .0062); n = U(n - ea * .40 - et * .45)                                                           # domed stones of light, seen from behind and above when the arm hangs
            s.gem('steel', p, n, .0100, .0042, 6, flat=.8)
            if fam in ('ember', 'glass'): s.gem('gap', p + n * .0022, n, .0082, .0105, 6, flat=.45)
            else: s.dome('gap', p + n * .0022, n, .0082, .0105, 7, 3)
        p, n = back(HEART_A, 0, hand_top(HEART_A) - .0006); s.gem('rim', p, n, .0205, .0040, 8, 1.12, flat=.88); s.torn(p + n * .002, n, .0172, 8, .0035)   # the socket of the heart, torn open
    return fn


def heart(fam):
    def fn(k):
        s = F(k, 'heart' + fam); cry, lit = FAM[fam]; p = A(0, -.004, 0); n = eb; main = 'hot' if fam == 'ember' else 'ice' if fam == 'glass' else lit if fam == 'void' else cry
        r = {'ember': (.0165, .0230, 7, 1.12, .55), 'storm': (.0130, .0235, 6, 1.5, .5), 'void': (.0165, .0190, 4, 1.15, .8), 'glass': (.0140, .0245, 6, 1.4, .6)}[fam]
        s.gem(main, p, n, r[0], r[1], r[2], r[3], flat=r[4])
        for q, an in ((1, .6), (-1, 2.4), (1, 4.3)):
            c = p + (ea * math.cos(an) * r[3] + et * math.sin(an)) * r[0] * .78; s.shard(lit if fam != 'glass' else 'ice', c, U(n + (c - p) * 55), r[1] * .62, r[0] * .30, 4, keep=1)
    return fn


def stud(k):
    s = F(k, 'stud'); s.gem('lip', A(0, -.0006, 0), eb, .0088, .0034, 6, flat=.85, keep=1); s.gem('gap', A(0, .0014, 0), eb, .0064, .0068, 6, flat=.6)


def segment(fam, tip):
    def fn(k):
        s = F(k, 'forgeseg' + fam + str(tip)); cry, lit = FAM[fam]; end = SEG + .003 if tip else SEG - .0035
        shrink = (lambda a: 1 - .55 * max(0, (a - SEG * .45) / (end - SEG * .45)) ** 1.6) if tip else (lambda a: 1.)
        f = lambda u, v, o: (lambda p, n: (A(p[0], p[1] * shrink(u), p[2] * shrink(u)), n))(*fing(u, v, o))
        s.patch('steel', f, end, .0040, -1.28, 1.28, 2, 5, .0006, .0024, lean=.0020, rough=.0005 if fam == 'ember' else 0., smooth=fam == 'void')
        s.bar('lip', [f(.0040, v, .0050)[0] for v in (-1.2, -.6, 0, .6, 1.2)], .0022, .0018, lambda p_: A(0, p_[1], p_[2]), keep=1)
        s.patch('gap', f, .0034, .0004, -.85, .85, 1, 3, .0008, .0010, keep=1)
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
SKIN_FORE = lambda p: (lambda a: np.linalg.norm(p[1:]) - np.linalg.norm(fore(min(max(p[0], 0), L), a)[0][1:]))(math.atan2(p[1], p[2]))

if __name__ == '__main__':
    args = sys.argv[sys.argv.index('--') + 1:]; out = args[0]; pics = None if args[1] == '-' else args[1]; want = [a for a in args[2:] if not a.startswith('+')] or list(FAM) + ['gems']
    ALL = {}
    def mk(name, fn, skin):
        res = kitlib.make(name, fn, out, seed=3, ao=.03, samples=16, ground=False, preview=None); ALL[name] = res; reach(name, res, skin)
        bad = turned(res)
        if bad: print('TURNED', name, bad, flush=True)
    for fam in FAM:
        if fam not in want: continue
        mk('glove_%s_cuff' % fam, cuff(fam), SKIN_FORE); mk('glove_%s_crest' % fam, crest(fam), SKIN_FORE); mk('glove_%s_back' % fam, backplate(fam), hg.SKIN_BACK); mk('glove_%s_heart' % fam, heart(fam), SKIN_FREE)
        mk('glove_%s_seg' % fam, segment(fam, False), hg.SKIN_FING); mk('glove_%s_tip' % fam, segment(fam, True), hg.SKIN_FING)
        print('STUDS', fam, ', '.join('%.4ff' % h for h in SEATS[fam]), 'CORE %.4ff' % CORE[fam], flush=True)
    mk('glove_stud', stud, SKIN_FREE)
    if 'gems' in want:
        for step in range(1, 6): mk('glove_gems_%d' % step, gems(step, False), SKIN_FORE); mk('glove_gems_%d_hand' % step, gems(step, True), hg.SKIN_BACK)
    for fam in FAM:
        if fam not in want: continue
        full = [len(ALL['glove_%s_%s' % (fam, q)][l][1]) * m for l in range(3) for q, m in (('cuff', 1), ('crest', 1), ('back', 1), ('heart', 1), ('seg', 10), ('tip', 5))]
        tot = [sum(full[l * 6:l * 6 + 6]) + 5 * len(ALL['glove_stud'][l][1]) + (len(ALL['glove_gems_5'][l][1]) + len(ALL['glove_gems_5_hand'][l][1]) if 'gems' in want else 0) for l in range(3)]
        print('FULL', fam, 'triangles of one gauntlet at mythic, three levels:', tot, flush=True)
    if pics:
        import hand_forge_proof
        hand_forge_proof.run(ALL, [f for f in FAM if f in want], pics)
