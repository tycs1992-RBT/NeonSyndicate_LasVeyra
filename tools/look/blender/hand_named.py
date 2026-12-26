"""Look Revamp, run 5: the crests of the twelve NAMED pairs of gauntlets. They sit on top of the family gauntlet.

blender -b --factory-startup -t 4 -P hand_named.py -- <folder for .bytes> [numbers 0 to 11]

glove_named_<i>_cuff  forearm bone, origin at the elbow: the small crest at the wrist and the ONE BIG crest (hand_named_big.py)
glove_named_<i>_hand  hand bone, origin at the wrist: the crest that frames the heart stone on the back of the hand
glove_named_<i>_live  the one small living thing, built round its own pivot (the code turns, sways, lifts or blinks it)
Arm axes as in hand_gloves.py: a along the arm to the fingertips, b out of the back of the hand, t to the thumb (in the
game's bones x = b, y = -a, z = t). The cuff crest is drawn in the plane (a, b), so it shows its whole outline to a camera
behind him; the hand crest lies flat in (a, t). Slots: nm its own metal, na its first crystal, nb its second crystal (the
light), nk a dark body. Lines: REACH (how far from the skin), TRIS (extra triangles of one gauntlet), LIVE (pivot for C#).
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
from hand_gloves import G, fore, back, A, U, L

PI = math.pi


def fore(x, ang, out=0.):
    """the sleeve of the forearm the tighter cuffs of hand_forge.py are built on (the same numbers)"""
    rt = np.interp(x, [0, .10, .20, L], [.047, .047, .049, .052]); rb = np.interp(x, [0, .10, .20, L], [.046, .046, .046, .046])
    c, s = math.cos(ang), math.sin(ang); n = U(A(0, s / rb, c / rt)); return A(x, rb * s, rt * c) + n * out, n


hg.fore = fore
NAMES = ('Dawnsplitter', 'Thunderhead', 'Null Anvil', 'Pale Aegis', 'Cinder Kin', "Skein's Tongue", 'Harrow', 'Long Winter', 'Kiln Heart', 'Rod of Nine', 'Undertow', 'Mirage Wings')
MAX_OUT, MAX_TRIS = .09, 4500


class Fr:
    """a flat drawing board in the arm: x along u, y along v, z out of the board"""
    def __init__(s, O, u, v, n): s.O = A(*O); s.u = A(*u); s.v = A(*v); s.n = A(*n)
    def p(s, x, y, z=0.): return s.O + s.u * x + s.v * y + s.n * z
    def pivot(s, x, y, z=0.):
        """the same board seen from a pivot: the part is built round (0, 0, 0)"""
        return Fr(s.O - s.p(x, y, z), s.u, s.v, s.n), s.p(x, y, z)


# The forged family cuffs carry their own crest on the outside of the elbow half (coals, prongs, crescent, fan), so the
# crest of a named pair stands on the outside of the WRIST half, where the arm is thin and the lames are low.
XC, OUT0 = L * .82, .011
FINR = Fr(fore(L * .85, PI / 2, OUT0)[0], (.92, 0, 0), (0, .92, 0), (0, 0, .92))     # for the round ones (sun, moon)
FIN = Fr(fore(XC, PI / 2, OUT0)[0], (.95, 0, 0), (0, 1, 0), (0, 0, 1.1))            # stands on the outside of the cuff
TILT = lambda sg, deg=32.: Fr(FIN.O, FIN.u, A(0, math.cos(math.radians(deg)), sg * math.sin(math.radians(deg))), A(0, -sg * math.sin(math.radians(deg)), math.cos(math.radians(deg))) * 1.1)
HND = Fr(back(.042, 0, .0075)[0], (1, 0, 0), (0, 0, 1), (0, 1, 0))             # lies round the heart stone


def circ(c, r, n, a0=0., a1=2 * PI, sx=1.): return [(c[0] + math.cos(a0 + (a1 - a0) * i / n) * r * sx, c[1] + math.sin(a0 + (a1 - a0) * i / n) * r) for i in range(n + 1)]
def pol(r, deg, c=(0, 0)): return (c[0] + r * math.cos(math.radians(deg)), c[1] + r * math.sin(math.radians(deg)))


class B(G):
    def strip(s, slot, fr, Lp, Rp, h, z=0., bev=0., keep=2):
        """a solid between two edges drawn on the board, h thick; bev cuts its edges like a stone"""
        if s.lod > keep: return
        Lp = np.asarray(Lp, float); Rp = np.asarray(Rp, float); C = (Lp + Rp) / 2; n = len(Lp)
        rows = [(h / 2, bev), (0., 0.), (-h / 2, bev)] if bev > 0 and s.lod == 0 else [(h / 2, bev * .5), (-h / 2, bev * .5)]
        V = []
        for dz, ins in rows:
            for P in (Lp, Rp): V += [fr.p(q[0], q[1], z + dz) for q in C + (P - C) * (1 - ins)]
        k = len(rows); ix = lambda r, side, i: r * 2 * n + side * n + i; F = []; W = []
        for i in range(n - 1):
            F.append((ix(0, 0, i), ix(0, 0, i + 1), ix(0, 1, i + 1), ix(0, 1, i))); W.append(fr.n)
            F.append((ix(k - 1, 0, i), ix(k - 1, 0, i + 1), ix(k - 1, 1, i + 1), ix(k - 1, 1, i))); W.append(-fr.n)
            for r in range(k - 1):
                for side, e in ((0, Lp), (1, Rp)):
                    d = (e[i] + e[i + 1]) / 2 - (C[i] + C[i + 1]) / 2
                    F.append((ix(r, side, i), ix(r, side, i + 1), ix(r + 1, side, i + 1), ix(r + 1, side, i))); W.append(fr.u * d[0] + fr.v * d[1] + fr.n * (rows[r][0] + rows[r + 1][0]) / 2)
        for end, other in ((0, 1), (n - 1, n - 2)):
            d = C[end] - C[other]
            for r in range(k - 1): F.append((ix(r, 0, end), ix(r, 1, end), ix(r + 1, 1, end), ix(r + 1, 0, end))); W.append(fr.u * d[0] + fr.v * d[1])
        s.put(slot, V, F, W)

    def rib(s, slot, fr, C, w, h, z=0., bev=0., closed=False, keep=2):
        """a band along a line on the board; w its width (one number or one for each point)"""
        C = np.asarray(C, float); n = len(C); w = np.broadcast_to(np.asarray(w, float), (n,))
        T = np.array([(C[(i + 1) % n if closed else min(i + 1, n - 1)] - C[(i - 1) % n if closed else max(i - 1, 0)]) for i in range(n)])
        if closed: C = np.vstack([C, C[:1]]); T = np.vstack([T, T[:1]]); w = np.append(w, w[0])
        T = T / np.maximum(1e-9, np.linalg.norm(T, axis=1))[:, None]; Pn = np.stack([-T[:, 1], T[:, 0]], 1)
        s.strip(slot, fr, C + Pn * w[:, None] / 2, C - Pn * w[:, None] / 2, h, z, bev, keep)

    def poly(s, slot, fr, P, h, z=0., bev=0., keep=2):
        """a convex plate"""
        if s.lod > keep: return
        P = np.asarray(P, float); c = P.mean(0); n = len(P); rows = [(h / 2, bev), (0., 0.), (-h / 2, bev)] if bev > 0 and s.lod == 0 else [(h / 2, bev * .5), (-h / 2, bev * .5)]
        V = []
        for dz, ins in rows: V += [fr.p(q[0], q[1], z + dz) for q in c + (P - c) * (1 - ins)]
        k = len(rows); F = [tuple(range(n)), tuple((k - 1) * n + i for i in range(n))]; W = [fr.n, -fr.n]
        for r in range(k - 1):
            for i in range(n):
                j = (i + 1) % n; d = (P[i] + P[j]) / 2 - c; F.append((r * n + i, r * n + j, (r + 1) * n + j, (r + 1) * n + i)); W.append(fr.u * d[0] + fr.v * d[1] + fr.n * (rows[r][0] + rows[r + 1][0]) / 2)
        s.put(slot, V, F, W)

    def disc(s, slot, fr, c, r, h, z=0., n=10, bev=.25, sx=1., keep=2): s.poly(slot, fr, circ(c, r, (n, max(6, n - 3), 5)[s.lod], sx=sx)[:-1], h, z, bev, keep)
    def hoop(s, slot, fr, c, r, w, h, z=0., n=14, bev=.3, keep=2): s.rib(slot, fr, circ(c, r, (n, max(8, n - 4), 6)[s.lod])[:-1], w, h, z, bev, True, keep)

    def tube(s, slot, P, R, sides=6, keep=2):
        """a round bar through points in the arm, one radius for each point, closed at both ends"""
        if s.lod > keep: return
        P = [np.asarray(p, float) for p in P]; R = list(np.broadcast_to(np.asarray(R, float), (len(P),)))
        if s.lod == 2 and len(P) > 3: keepi = sorted(set([0, len(P) // 2, len(P) - 1])); P = [P[i] for i in keepi]; R = [R[i] for i in keepi]
        n = (sides, max(4, sides - 1), 3)[s.lod]; V = []; ref = None
        for i, p in enumerate(P):
            d = U(P[min(i + 1, len(P) - 1)] - P[max(i - 1, 0)])
            if ref is None: ref = A(0, 0, 1) if abs(d[2]) < .8 else A(1, 0, 0)
            x = U(ref - d * (ref @ d)); y = np.cross(d, x); ref = x; an = np.arange(n) * 2 * PI / n
            V += list(p + (np.cos(an)[:, None] * x + np.sin(an)[:, None] * y) * R[i])
        F = [(i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n, (i + 1) * n + j) for i in range(len(P) - 1) for j in range(n)]
        W = [np.mean([V[i] for i in f], 0) - (P[k // n] + P[k // n + 1]) / 2 for k, f in enumerate(F)]
        F += [tuple(range(n)), tuple((len(P) - 1) * n + j for j in range(n))]; W += [P[0] - P[1], P[-1] - P[-2]]
        s.put(slot, V, F, W)

    def ball(s, slot, p, r, keep=2, axis=(0, 1, 0)):
        ax = A(*axis); th = (.10, .32, .5, .68, .90) if s.lod == 0 else (.12, .5, .88)
        s.tube(slot, [np.asarray(p, float) - ax * r * math.cos(PI * q) for q in th], [r * math.sin(PI * q) for q in th], 6, keep)

    def link(s, slot, fr, c, rx, ry, thick, turn=False, keep=2):
        """one chain link standing in the board (or across it)"""
        n = (10, 8, 6)[s.lod]; pts = []
        for i in range(n + 1):
            a = 2 * PI * i / n; pts.append(fr.p(c[0] + math.cos(a) * rx, c[1] + (0 if turn else math.sin(a) * ry), math.sin(a) * ry if turn else 0.))
        s.tube(slot, pts, thick, 5, keep)

    def base(s, fr, u0, u1, h=.012, t=.022):
        """the foot every cuff crest stands on: a plate of its own metal with two rivets"""
        s.strip('nm', fr, [(u0 + .004, h), (u1 - .004, h)], [(u0, -.006), (u1, -.006)], t, 0, .18)
        for u in (u0 + .009, u1 - .009):
            for z in (-1, 1): s.ball('nm', fr.p(u, h * .45, z * t * .5), .0032, keep=0, axis=(0, 0, 1))


def leaf(c, ang, ln, w, n=5):
    """a pointed feather or ray on the board from c: its two edges"""
    d = A(math.cos(math.radians(ang)), math.sin(math.radians(ang))); q = A(-d[1], d[0]); Lp = []; Rp = []
    for i in range(n + 1):
        f = i / n; k = math.sin(PI * (.12 + .88 * f) ** .8) * (1 - f * .15) if i < n else 0.; Lp.append(tuple(A(*c) + d * ln * f + q * w * k / 2)); Rp.append(tuple(A(*c) + d * ln * f - q * w * k / 2))
    return Lp, Rp


def zig(p0, p1, n, amp):
    p0 = A(*p0); p1 = A(*p1); d = p1 - p0; q = U(A(-d[1], d[0])); return [tuple(p0 + d * i / n + q * amp * (0 if i in (0, n) else (1 if i % 2 else -1))) for i in range(n + 1)]


# ---------------------------------------------------------------------------------------------------- the twelve
# every entry: cuff(s), hand(s), live(s, fr) and LIVE = (board, pivot on the board (x, y, z))

def cuff0(s):       # Dawnsplitter: a sun that rises over the cuff, split by one white hot edge
    s.base(FINR, -.040, .030)
    s.disc('nk', FINR, (0, .006), .024, .018, n=12, bev=.2); s.disc('nb', FINR, (0, .006), .016, .023, n=10, bev=.35)
    for i, ang in enumerate((46, 68, 112, 134, 158)): Lp, Rp = leaf(pol(.024, ang, (0, .006)), ang, (.034, .038, .038, .034, .028)[i], .012); s.strip('nb', FINR, Lp, Rp, .009, 0, .45)
    s.strip('nb', FINR, [(-.0032, .004), (-.0024, .050), (0, .068)], [(.0032, .004), (.0024, .050), (0, .068)], .011, 0, .5)

def hand0(s):
    s.hoop('nm', HND, (0, 0), .0215, .005, .006)
    for i in range(12):
        ang = i * 30 + 15; Lp, Rp = leaf(pol(.023, ang), ang, .016 if i % 2 else .010, .0075, 4); s.strip('na', HND, Lp, Rp, .005, 0, .45, keep=1 if i % 2 == 0 else 2)
    s.strip('nb', HND, [(.022, -.0022), (.040, -.0012), (.046, 0)], [(.022, .0022), (.040, .0012), (.046, 0)], .006, .001, .5)
    s.strip('nb', HND, [(-.022, -.002), (-.036, 0)], [(-.022, .002), (-.036, 0)], .005, .001, .5)

def live0(s, fr):   # the small rays between the big ones shimmer
    for ang in (57, 90.01, 123, 146):
        if abs(ang - 90) < 1: continue
        Lp, Rp = leaf(pol(.0255, ang), ang, .015, .006, 4); s.strip('na', fr, Lp, Rp, .005, .0, .45)
    for ang in (170,): Lp, Rp = leaf(pol(.0255, ang), ang, .013, .006, 4); s.strip('na', fr, Lp, Rp, .005, 0, .45)


def cuff1(s):       # Thunderhead: a tower of dark cloud glass on a flat base, the bolt across its face
    s.strip('nm', FIN, [(-.044, .006), (.044, .006)], [(-.038, -.006), (.038, -.006)], .022, 0, .15)
    for c, r, h in (((-.027, .022), .017, .022), ((-.005, .036), .022, .030), ((.019, .031), .019, .026), ((.035, .018), .013, .018), ((-.040, .015), .010, .016), ((.002, .016), .021, .026)): s.disc('na', FIN, c, r, h, n=9, bev=.45, sx=1.)
    for z in (-1, 1): s.rib('nb', FIN, zig((.012, .040), (-.010, .002), 4, .0065), [.007, .0065, .006, .005, .0015], .004, z * .0150, .3)

def hand1(s):
    for c, r in ((pol(.027, -50), .0095), (pol(.029, -18), .011), (pol(.029, 18), .011), (pol(.027, 50), .0095)): s.disc('na', HND, c, r, .009, z=.001, n=8, bev=.45)
    s.rib('nm', HND, circ((0, 0), .021, 8, math.radians(70), math.radians(290)), .004, .005, 0, .3)
    s.rib('nb', HND, zig((-.020, .002), (-.046, -.004), 4, .005), [.006, .005, .0045, .0035, .001], .005, .001, .35)

def live1(s, fr):   # a second bolt that only shows for a blink
    for z in (-1, 1):
        s.rib('nb', fr, zig((-.022, .040), (-.030, .006), 3, .006), [.005, .0045, .0035, .001], .004, z * .0125, .3)
        s.rib('nb', fr, zig((.034, .034), (.036, .008), 3, .005), [.0045, .004, .003, .001], .004, z * .0115, .3)


def cuff2(s):       # Null Anvil: a black anvil, one violet seam round its waist
    T = .024
    s.strip('nk', FIN, [(-.032, 0), (-.030, .010), (-.011, .014), (-.011, .026), (-.036, .030), (-.036, .048)], [(.032, 0), (.030, .010), (.011, .014), (.011, .026), (.034, .030), (.034, .048)], T, 0, .0)
    s.strip('nk', FIN, [(.034, .048), (.050, .047), (.064, .044)], [(.034, .032), (.050, .038), (.064, .041)], T * .7, 0, .3)                           # the horn, blunt
    s.strip('nm', FIN, [(-.038, -.006), (-.038, .003)], [(.038, -.006), (.038, .003)], T + .006, 0, .12)
    s.strip('nb', FIN, [(-.0125, .0185), (-.0125, .0215)], [(.0125, .0185), (.0125, .0215)], T + .003, 0, .0)                                           # the seam
    s.strip('nm', FIN, [(-.037, .0465), (-.037, .0495)], [(.035, .0465), (.035, .0495)], T + .002, 0, .0)                                               # the worn face

def hand2(s):
    q = .024
    for a in range(4):
        c, sn = math.cos(a * PI / 2 + PI / 4), math.sin(a * PI / 2 + PI / 4); c2, s2 = math.cos((a + 1) * PI / 2 + PI / 4), math.sin((a + 1) * PI / 2 + PI / 4); r = q * 1.414
        s.strip('nk', HND, [(c * r, sn * r), (c2 * r, s2 * r)], [(c * r * .72, sn * r * .72), (c2 * r * .72, s2 * r * .72)], .009, .001, .0)
    s.strip('nb', HND, [(.0175, -.0014), (.044, -.0014)], [(.0175, .0014), (.044, .0014)], .0105, .001, .0)
    s.strip('nb', HND, [(-.0175, -.0014), (-.036, -.0014)], [(-.0175, .0014), (-.036, .0014)], .0105, .001, .0)
    for sg in (-1, 1): s.poly('nm', HND, [(q * sg - .003, q * sg - .003), (q * sg + .003, q * sg - .003), (q * sg + .003, q * sg + .003), (q * sg - .003, q * sg + .003)], .012, .001, .2, keep=1)

def live2(s, fr):   # grit that floats up from the face of the anvil
    for i, (u, v, r) in enumerate(((-.020, .0, .0042), (-.004, .009, .0032), (.012, .003, .0048), (.024, .012, .0028), (.002, .018, .0022))):
        s.poly('nk' if i != 2 else 'nb', fr, [(u - r, v - r), (u + r, v - r), (u + r, v + r), (u - r, v + r)], r * 2, (i % 3 - 1) * .006, .0, keep=1 if i > 2 else 2)


def kite(k, c=(0, 0)): return [(c[0] - .78 * k, c[1] - .50 * k), (c[0] - .30 * k, c[1] - .62 * k), (c[0] + .45 * k, c[1] - .40 * k), (c[0] + 1.0 * k, c[1]), (c[0] + .45 * k, c[1] + .40 * k), (c[0] - .30 * k, c[1] + .62 * k), (c[0] - .78 * k, c[1] + .50 * k)]

def cuff3(s):       # Pale Aegis: a milk white kite shield lies on the cuff, a boss in its middle, frost growing over it
    f = Fr(fore(L * .78, PI / 2, .020)[0], (1, 0, 0), (0, 0, 1), (0, 1, 0))                                                                           # lies flat, faces out
    s.poly('nm', f, kite(.058), .008, 0, .12); s.poly('na', f, kite(.050), .012, .003, .3)
    s.disc('nm', f, (-.004, 0), .012, .010, .010, n=8, bev=.3); s.gem('nb', f.p(-.004, 0, .014), f.n, .008, .009, 6)
    for sg in (-1, 1):
        s.rib('nb', f, [(-.030, sg * .006), (-.014, sg * .017), (.006, sg * .020), (.026, sg * .010)], [.003, .0035, .003, .001], .003, .0095, .3, keep=1)
        for u in (-.014, .006): s.rib('nb', f, [(u, sg * .018), (u + .008, sg * .027)], [.0026, .0008], .003, .0095, .3, keep=0)
    s.base(FIN, -.030, .034, .010, .012)

def hand3(s):
    P = kite(.036, (-.002, 0)); n = len(P)
    for i in range(n):
        a, b = A(*P[i]), A(*P[(i + 1) % n]); s.strip('na' if i % 2 else 'nm', HND, [tuple(a), tuple(b)], [tuple(a * .74 + A(-.0005, 0)), tuple(b * .74 + A(-.0005, 0))], .007, .001, .25)
    s.gem('nb', HND.p(.031, 0, .004), HND.n, .004, .005, 5, keep=1)

def live3(s, fr):   # one tall pane stands on the shield and folds to both sides
    P = [(-.040, .0), (-.046, .020), (-.030, .046), (-.004, .058), (.026, .044), (.046, .016), (.044, .0)]
    s.poly('na', fr, P, .006, 0, .35); c = np.mean(P, 0)
    for i in range(len(P) - 1): a, b = A(*P[i]), A(*P[i + 1]); s.strip('nm', fr, [tuple(a), tuple(b)], [tuple(c + (a - c) * .88), tuple(c + (b - c) * .88)], .009, 0, .0, keep=1)
    for z in (-1, 1): s.rib('nb', fr, [(0, .006), (-.002, .030), (-.004, .050)], [.004, .003, .001], .002, z * .0036, .3); s.rib('nb', fr, [(-.002, .024), (-.020, .038)], [.003, .001], .002, z * .0036, .3, keep=1); s.rib('nb', fr, [(-.002, .024), (.018, .036)], [.003, .001], .002, z * .0036, .3, keep=1)


def cuff4(s):       # Cinder Kin: the head of the coal beast, two ears up, eyes lit from the roots
    s.base(FIN, -.036, .036)
    s.poly('nk', FIN, [(-.034, .004), (-.036, .024), (-.022, .036), (.022, .036), (.036, .024), (.034, .004), (.012, -.004), (-.012, -.004)], .024, 0, .22)
    for sg in (-1, 1):
        s.strip('nk', FIN, [(sg * .036, .022), (sg * .040, .046), (sg * .034, .064)], [(sg * .012, .034), (sg * .022, .046), (sg * .034, .064)], .016, 0, .3)                # ear
        s.strip('na', FIN, [(sg * .033, .030), (sg * .035, .046), (sg * .033, .057)], [(sg * .021, .036), (sg * .026, .046), (sg * .033, .057)], .019, 0, .5)                # its glowing inside
    for z in (-1, 1):
        s.strip('nm', FIN, [(-.010, .004), (-.008, .016), (0, .020)], [(.010, .004), (.008, .016), (0, .020)], .004, z * .0125, .3)                                         # muzzle
        for u in (-.020, -.012, -.004, .004, .012, .020): s.strip('nb', FIN, [(u - .0022, .000), (u, .0075)], [(u + .0022, .000), (u, .0075)], .003, z * .0122, .3, keep=1)  # fire in the teeth

def hand4(s):       # its paw print: the heart stone is the pad, four toes of coal toward the knuckles
    for ang, r in ((-52, .0085), (-18, .0098), (18, .0098), (52, .0085)):
        c = pol(.0295, ang); s.gem('na', HND.p(c[0], c[1], .0), HND.n, r, .008, 6, 1.35, tuple(HND.u * math.cos(math.radians(ang)) + HND.v * math.sin(math.radians(ang))))
        Lp, Rp = leaf(pol(.040, ang), ang, .009, .004, 3); s.strip('nb', HND, Lp, Rp, .004, .001, .4, keep=1)
    s.rib('nk', HND, circ((0, 0), .0215, 10, math.radians(95), math.radians(265)), .006, .007, 0, .3)

def live4(s, fr):   # the eyes
    for z in (-1, 1):
        for sg in (-1, 1): s.strip('nb', fr, [(sg * .007, -.002), (sg * .014, .0025), (sg * .023, .005)], [(sg * .007, -.002), (sg * .015, -.004), (sg * .023, .005)], .004, z * .0125, .35)


def braid(k, x):
    """strand k of the braid at x along the arm: it weaves round the outside ridge"""
    ph = (x - L * .58) / .034 * PI + k * 2 * PI / 3; return fore(x, PI / 2 + .26 * math.sin(ph), .021 + .006 * math.cos(ph) * (1 if k != 1 else -1))[0]

def cuff5(s):       # Skein's Tongue: three teal wires braided along the ridge, bright knots, a forked tongue at the elbow
    xs = np.linspace(L * .58, L * .97, 19)
    for k in range(3): s.tube('nm', [braid(k, x) for x in xs], .0042, 5)
    for x in np.linspace(L * .58 + .017, L * .58 + .017 + .034 * 2, 3): s.ball('nb', fore(x, PI / 2, .028)[0], .0068, axis=(1, 0, 0))
    p0 = fore(L * .58, PI / 2, .022)[0]
    for sg in (-1, 1):
        pts = [p0 + A(0, 0, sg * .004), p0 + A(-.016, .012, sg * .010), p0 + A(-.030, .030, sg * .020), p0 + A(-.034, .048, sg * .026), p0 + A(-.028, .060, sg * .024)]
        s.tube('na', pts, [.0062, .0058, .0048, .0034, .0012], 5)
    s.tube('nm', [p0 + A(.014, .004, 0), p0 + A(.002, .003, 0), p0 + A(-.008, .008, 0)], [.008, .0085, .007], 6)

def hand5(s):       # a knot of two loops round the stone, the tongue toward the knuckles
    for tilt in (-1, 1):
        pts = []
        for i in range(15): a = 2 * PI * i / 14; x, y = math.cos(a) * .029, math.sin(a) * .020; ca, sa = math.cos(tilt * .6), math.sin(tilt * .6); pts.append(HND.p(x * ca - y * sa, x * sa + y * ca, .002 + .0028 * math.sin(a * 2 + tilt)))
        s.tube('nm', pts, .0030, 5)
    for c in ((.024, 0), (-.024, 0), (0, .0185), (0, -.0185)): s.ball('nb', HND.p(c[0], c[1], .0035), .0048, axis=tuple(HND.n))
    for sg in (-1, 1): s.tube('na', [HND.p(.026, 0, .003), HND.p(.036, sg * .004, .004), HND.p(.046, sg * .011, .003)], [.0038, .003, .001], 5)

def live5(s, fr):   # one bright bead runs down the braid
    s.ball('nb', fr.p(0, 0, 0), .0075, axis=(1, 0, 0)); s.hoop('na', Fr(fr.p(0, 0, 0), (0, 1, 0), (0, 0, 1), (1, 0, 0)), (0, 0), .0105, .0028, .0036, n=8, keep=1)


def moon(c, R, off, r, n, a0, a1):
    """a crescent: its outer and inner edge"""
    out = circ(c, R, n, math.radians(a0), math.radians(a1)); cin = (c[0] + off[0], c[1] + off[1]); inn = []
    for p in out:
        d = U(A(p[0] - cin[0], p[1] - cin[1])); q = A(*cin) + d * r; inn.append(tuple(q) if np.linalg.norm(q - A(*c)) < R * .985 else tuple(A(*c) + (A(*p) - A(*c)) * .97))
    return out, inn

def cuff6(s):       # Harrow: a thin violet moon stands on the cuff, its outer edge black, open toward the elbow
    s.base(FINR, -.030, .030)
    out, inn = moon((.004, .040), .038, (-.015, .002), .0265, 22, -148, 148)
    mid = [tuple((A(*a) * .72 + A(*b) * .28)) for a, b in zip(out, inn)]
    s.strip('nk', FINR, out, mid, .012, 0, .3); s.strip('na', FINR, mid, inn, .008, 0, .45)
    s.strip('nm', FINR, [(-.006, .010), (.014, .010)], [(-.010, -.004), (.018, -.004)], .018, 0, .1)

def hand6(s):
    out, inn = moon((0, 0), .034, (.011, 0), .0265, 18, 35, 325)
    mid = [tuple((A(*a) * .7 + A(*b) * .3)) for a, b in zip(out, inn)]
    s.strip('nk', HND, out, mid, .008, .001, .35); s.strip('na', HND, mid, inn, .0055, .001, .45)
    s.gem('nb', HND.p(.034, 0, .002), HND.n, .0042, .005, 5, keep=1)

def live6(s, fr):   # a small bright moon that goes round inside the hollow and comes back
    out, inn = moon((.0, .015), .0075, (-.004, 0), .0058, 9, -140, 140); s.strip('nb', fr, out, inn, .006, 0, .4)
    s.ball('nb', fr.p(0, -.015, 0), .0028, keep=1, axis=(0, 0, 1))


def cuff7(s):       # Long Winter: a wall of tall clear ice along the cuff, a string of light across its tips
    s.base(FIN, -.046, .046, .008)
    us = (-.038, -.023, -.008, .008, .023, .038); hs = (.034, .052, .066, .046, .060, .036); tips = []
    for i, (u, h) in enumerate(zip(us, hs)):
        lean = -.004 if i % 2 else .003; tips.append((u + lean, h))
        s.strip('na', FIN, [(u - .0075, .002), (u - .0062 + lean * .6, h * .72), (u + lean, h)], [(u + .0075, .002), (u + .0062 + lean * .6, h * .72), (u + lean, h)], .012 - .0012 * (i % 3), (i % 2 - .5) * .004, .5)
    s.rib('nb', FIN, [(t[0], t[1] - .003) for t in tips], .0022, .0022, 0, .0)
    for t in tips: s.ball('nb', FIN.p(t[0], t[1] - .002, 0), .0032, keep=1, axis=(0, 0, 1))

def flake(s, slot, fr, r0, r1, w, h, z, barbs=True):
    for i in range(6):
        ang = i * 60; Lp, Rp = leaf(pol(r0, ang), ang, r1 - r0, w, 3); s.strip(slot, fr, Lp, Rp, h, z, .45)
        if barbs:
            for sg in (-1, 1): Lp, Rp = leaf(pol(r0 + (r1 - r0) * .45, ang), ang + sg * 55, (r1 - r0) * .42, w * .7, 2); s.strip(slot, fr, Lp, Rp, h * .8, z, .45, keep=0)

def hand7(s):
    flake(s, 'na', HND, .020, .043, .007, .006, .001); s.hoop('nm', HND, (0, 0), .0205, .004, .005, n=6)
    for i in range(6): p = pol(.043, i * 60); s.ball('nb', HND.p(p[0], p[1], .002), .0026, keep=1, axis=tuple(HND.n))

def live7(s, fr):   # a snowflake turns slowly in front of the wall, one on each side
    for z in (-1, 1): flake(s, 'nb', fr, .003, .015, .0048, .003, z * .0095, True); s.disc('nm', fr, (0, 0), .0038, .004, z * .0095, n=6)


def cuff8(s):       # Kiln Heart: a small kiln of fired clay, a furnace in its mouth, a chimney, cracks that glow
    T = .032
    dome = [(-.036, -.004)] + [(math.cos(a) * .036, .004 + math.sin(a) * .040) for a in np.linspace(PI, 0, 9)] + [(.036, -.004)]
    s.poly('nm', FIN, dome, T, 0, .16)
    s.strip('nm', FIN, [(-.024, .030), (-.024, .060)], [(-.008, .040), (-.009, .060)], .016, 0, .1); s.strip('nk', FIN, [(-.026, .058), (-.026, .064)], [(-.007, .058), (-.007, .064)], .020, 0, .15)
    arch = [(-.013, .000)] + [(math.cos(a) * .013, .014 + math.sin(a) * .013) for a in np.linspace(PI, 0, 7)] + [(.013, .000)]
    for z in (-1, 1):
        s.poly('nk', FIN, [(p[0] * 1.3 + .004, p[1] * 1.15) for p in arch], .004, z * (T / 2 - .0005), .0); s.poly('nb', FIN, [(p[0] + .004, p[1]) for p in arch], .004, z * (T / 2 + .0012), .3)
        s.rib('na', FIN, [(-.030, .008), (-.024, .020), (-.029, .030)], [.003, .0035, .001], .003, z * (T / 2 * .84), .3, keep=1)
        s.rib('na', FIN, [(.030, .006), (.024, .022), (.026, .034), (.016, .040)], [.003, .0035, .003, .001], .003, z * (T / 2 * .84), .3, keep=1)
    s.strip('nk', FIN, [(-.040, -.006), (-.040, .002)], [(.040, -.006), (.040, .002)], T + .006, 0, .1)

def hand8(s):       # a cracked stone heart round the furnace stone
    H = []
    for i in range(16):
        a = 2 * PI * i / 16; x = 16 * math.sin(a) ** 3; y = 13 * math.cos(a) - 5 * math.cos(2 * a) - 2 * math.cos(3 * a) - math.cos(4 * a); H.append((-y * .0019 - .003, x * .0019))
    n = len(H)
    for i in range(n):
        if i in (3, 8, 12): continue
        a, b = A(*H[i]), A(*H[(i + 1) % n]); ia = U(a) * max(.0195, np.linalg.norm(a) * .62); ib = U(b) * max(.0195, np.linalg.norm(b) * .62); m = (a + b) / 2 * .0
        s.strip('nm', HND, [tuple(a), tuple(a + (b - a) * .92)], [tuple(ia), tuple(ia + (ib - ia) * .92)], .008 + .002 * (i % 3), .001, .2)
    s.hoop('nb', HND, (0, 0), .0225, .012, .003, -.0005, n=12, bev=0, keep=1)

def live8(s, fr):   # the fire in the mouth breathes
    fl = [(-.008, -.008), (-.009, .002), (-.004, .010), (0, .016), (.004, .009), (.009, .002), (.008, -.008)]
    for z in (-1, 1): s.poly('na', fr, fl, .004, z * .0188, .45)


def cuff9(s):       # Rod of Nine: three copper rods with ball heads, nine dark rings
    s.strip('nm', FIN, [(-.032, .012), (.032, .012)], [(-.036, -.006), (.036, -.006)], .022, 0, .15)
    for u, h, lean in ((-.024, .046, -.007), (0, .062, 0), (.024, .046, .007)):
        b = FIN.p(u, .010); tp = FIN.p(u + lean, h); s.tube('nm', [b, b + (tp - b) * .5, tp], [.0050, .0040, .0034], 6)
        for q in (.2, .42, .64): s.tube('nk', [b + (tp - b) * (q - .045), b + (tp - b) * (q + .045)], [.0082, .0082], 7)
        s.ball('na', tp + U(tp - b) * .004, .0078, axis=tuple(U(tp - b)))

def hand9(s):       # nine studs: eight round the stone and one beyond it, joined by thin lines of light
    for i in range(8):
        ang = 22.5 + i * 45; c = pol(.030, ang); s.gem('na', HND.p(c[0], c[1], .0), HND.n, .0052, .0065, 6); a, b = pol(.0215, ang), pol(.026, ang)
        s.rib('nb', HND, [a, b], .0022, .003, .001, .0, keep=1)
    s.gem('na', HND.p(.043, 0, 0), HND.n, .0052, .0065, 6); s.rib('nb', HND, [(.0215, 0), (.039, 0)], .0022, .003, .001, .0); s.hoop('nm', HND, (0, 0), .021, .004, .005, n=8)

def live9(s, fr):   # an arc that jumps between the heads
    s.rib('nb', fr, zig((-.029, .049), (-.002, .064), 4, .0045), [.0012, .004, .0045, .004, .0012], .004, 0, .3)
    s.rib('nb', fr, zig((.002, .068), (.029, .051), 4, .004), [.0012, .0035, .004, .0035, .0012], .004, 0, .3, keep=1)


def cuff10(s):      # Undertow: a chain of heavy sea worn links along the ridge
    for i in range(5):
        u = -.040 + i * .020; s.link('nm', FIN, (u, .016), .0135, .0100, .0040, turn=bool(i % 2))
    s.strip('nk', FIN, [(-.048, .008), (.050, .008)], [(-.052, -.006), (.054, -.006)], .020, 0, .15)
    s.gem('na', FIN.p(.052, .010, 0), FIN.v, .009, .010, 6); s.disc('nm', FIN, (.052, .008), .0125, .022, n=8, bev=.3)

def hand10(s):      # an anchor: its ring round the heart stone, the shank to the knuckles, the arms curling back
    s.hoop('nm', HND, (0, 0), .0215, .0055, .007, n=12)
    s.strip('nm', HND, [(.022, -.0032), (.044, -.0028)], [(.022, .0032), (.044, .0028)], .007, .001, .25)
    s.strip('nm', HND, [(.027, -.014), (.031, -.014)], [(.027, .014), (.031, .014)], .006, .001, .25)                                                    # the stock
    for sg in (-1, 1):
        arc = [(.046 - .020 * (1 - math.cos(a)), sg * .024 * math.sin(a)) for a in np.linspace(0, PI * .62, 7)]
        s.rib('nm', HND, arc, [.0065, .0062, .006, .0058, .0058, .0065, .003], .006, .001, .3)
        e = arc[-1]; s.strip('na', HND, [(e[0] - .002, e[1] - sg * .004), (e[0] - .010, e[1] + sg * .001)], [(e[0] + .004, e[1] + sg * .004), (e[0] - .010, e[1] + sg * .001)], .006, .0015, .4)   # the flukes, blunt
    s.gem('nb', HND.p(.046, 0, .002), HND.n, .0045, .005, 5, keep=1)
    s.rib('na', HND, circ((0, 0), .029, 8, math.radians(110), math.radians(250)), [.001, .003, .004, .0045, .0045, .004, .003, .002, .001], .004, .0, .3, keep=1)

def live10(s, fr):  # the loose end of the chain swings, a dark weight on it
    for i in range(2): s.link('nm', fr, (0, .012 + i * .019), .0085, .0125, .0036, turn=bool(i % 2))
    s.gem('nk', fr.p(0, .044, 0), fr.v, .0085, .012, 6); s.gem('nk', fr.p(0, .044, 0), -fr.v, .0085, .004, 6); s.ball('nb', fr.p(0, .055, 0), .0026, keep=1)


def wing(s, fr, root, angs, lens, w, h, z=0., eyes=True, zf=0., sides=(-1, 1)):
    for i, (ang, ln) in enumerate(zip(angs, lens)):
        Lp, Rp = leaf(root, ang, ln, w, 4); zz = z + zf * (i - len(angs) / 2)
        s.strip('na', fr, Lp, Rp, h, zz, .5)
        mid = [tuple((A(*a) + A(*b)) / 2) for a, b in zip(Lp, Rp)]; s.rib('nm', fr, mid[:-1], .0022, h + .0016, zz, .0, keep=1)
        if eyes:
            e = pol(ln * .70, ang, root)
            for sg in sides: s.disc('nk', fr, e, w * .34, .002, zz + sg * (h / 2 + .0002), n=6, bev=0, keep=1); s.disc('nb', fr, e, w * .18, .002, zz + sg * (h / 2 + .0012), n=5, bev=0, keep=1)

def cuff11(s):      # Mirage Wings: a pair of wings of feather panes opens in a V over the wrist, an eye in every pane
    s.base(FIN, -.012, .044)
    for sg in (-1, 1): wing(s, TILT(sg), (.026, .004), (96, 116, 136, 154), (.064, .076, .080, .070), .029, .005, sides=(sg,))
    s.disc('nm', FIN, (.026, .008), .011, .024, n=8, bev=.3)

def hand11(s):
    for sg in (-1, 1): wing(s, HND, (.006, sg * .021), [sg * a for a in (62, 96, 130)], (.022, .026, .022), .0095, .004, .001, eyes=False); s.gem('nb', HND.p(.006, sg * .040, .003), HND.n, .003, .004, 5, keep=1)
    s.hoop('nm', HND, (0, 0), .021, .004, .005, n=10)
    Lp, Rp = leaf((.022, 0), 0, .022, .008, 4); s.strip('nb', HND, Lp, Rp, .005, .001, .45)

def live11(s, fr):  # the mirror fan: smaller panes between the big ones open and close
    wing(s, fr, (0, 0), (104, 124, 144), (.050, .058, .054), .014, .004, 0, eyes=False)


CUFF = (cuff0, cuff1, cuff2, cuff3, cuff4, cuff5, cuff6, cuff7, cuff8, cuff9, cuff10, cuff11)
HAND = (hand0, hand1, hand2, hand3, hand4, hand5, hand6, hand7, hand8, hand9, hand10, hand11)
LIVES = (live0, live1, live2, live3, live4, live5, live6, live7, live8, live9, live10, live11)
# where the living thing turns: the board and the point on it. The code holds the same numbers (LookGloveNamedRules).
PIVOT = ((FINR, (0, .006, 0)), (FIN, (0, 0, 0)), (FIN, (0, .054, 0)), (FIN, (0, .012, 0)), (FIN, (0, .024, 0)), (Fr(fore(L * .58, PI / 2, .028)[0], (1, 0, 0), (0, 1, 0), (0, 0, 1)), (0, 0, 0)), (FINR, (-.006, .040, 0)), (FIN, (0, .024, 0)),
         (FIN, (.004, .012, 0)), (FIN, (0, 0, 0)), (FIN, (-.058, .010, 0)), (FIN, (.026, .008, 0)))


def checks(name, res, skin, shift):
    """how far the part stands off the skin, and whether every closed piece looks outward"""
    V, T = res[0][0], res[0][1]; D = np.stack([-V[:, 2], V[:, 0], V[:, 1]], 1) + shift; r = float(max(skin(p) for p in D))
    vol = float(np.einsum('ij,ij->i', V[T[:, 0]], np.cross(V[T[:, 1]], V[T[:, 2]])).sum() / 6)
    print('REACH', name, round(r * 1000, 1), 'mm', 'volume', round(vol * 1e6, 2), 'cm3', 'OK' if r <= MAX_OUT and vol > 0 else 'WRONG', flush=True); return len(T)


if __name__ == '__main__':
    args = sys.argv[sys.argv.index('--') + 1:]; out = args[0]; want = [int(a) for a in args[1:] if a.isdigit()] or list(range(12))
    import hand_named_big as big
    PIVOT = tuple(big.PIV.get(i, p) for i, p in enumerate(PIVOT))
    for i in want:
        mk = lambda name, fn: kitlib.make(name, fn, out, seed=5 + i, ao=.03, samples=16, ground=False)
        fr, pv = PIVOT[i][0].pivot(*PIVOT[i][1]); hand_live = PIVOT[i][0] is HND
        n = checks('glove_named_%d_cuff' % i, mk('glove_named_%d_cuff' % i, lambda k: (lambda s: (None if i in big.SKIP else CUFF[i](s), big.BIG[i](s)))(B(k, 'ncuff%d' % i))), hg.SKIN_FORE, 0)
        n += checks('glove_named_%d_hand' % i, mk('glove_named_%d_hand' % i, lambda k: (lambda s: (HAND[i](s), big.HANDX.get(i, lambda q: None)(s)))(B(k, 'nhand%d' % i))), hg.SKIN_BACK, 0)
        n += checks('glove_named_%d_live' % i, mk('glove_named_%d_live' % i, lambda k: LIVES[i](B(k, 'nlive%d' % i), fr)), hg.SKIN_BACK if hand_live else hg.SKIN_FORE, pv)
        print('TRIS', i, NAMES[i], n, 'OK' if n <= MAX_TRIS else 'TOO MANY', flush=True)
        print('LIVE', i, 'hand' if hand_live else 'forearm', 'new Vector3(%.4ff, %.4ff, %.4ff)' % (pv[1], -pv[0], pv[2]), flush=True)
