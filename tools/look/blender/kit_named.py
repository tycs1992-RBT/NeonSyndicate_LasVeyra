"""Look Revamp, sprint F2: the twelve NAMED gauntlets, the trophies of the horde bosses (read by Core/Look/LookArmNamed*.cs).

Each named one is a head of its own that takes the place of the weapon of its form: old worked iron, bronze, bone or stone
that grips one clean crystal. The roots and the bracer of the form stay on the arm under it. Files: named_0 to named_11, the
guard pane of the Pale Aegis (named_3_pane) and the loose ends of the two chains (named_5_tip, named_10_head).

blender -b --factory-startup -t 4 -P kit_named.py -- <folder for .bytes> [names, or the start of one] [+table=<file>] [+proof=<folder>] [+old=<kit folder of the ordinary forms>] [+night]
+table writes the points where the crystal lives, as C# rows for LookArmNamed.Table.cs. +proof renders, for every named one
that is asked for, the ordinary form and the named one side by side on a plain arm (lit and as black outlines).

Axes as in arm_forms.py: the arm points along +x (elbow 0, wrist L), +y is the thumb side, +z the back of the hand. Loose parts
point along +y. A part grows out of its pivot (PIVOT, the same numbers as LookArmNamedRules.Heads). The game draws one side of
a face only: every solid here looks outwards and every pane has two sides.
"""
import sys
sys.dont_write_bytecode = True
import os, math, struct
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import arm_parts as ap
import arm_forms as af
import arm_more as am
import arm_f1
from arm_parts import A, U, L, FIST, surf, frame, curve
from arm_forms import PI, LEAF, THORN, PRISM, CHUNK, LEAN, HAFT

af.SEC['sq'] = ((1, 1), (-1, 1), (-1, -1), (1, -1))
af.SEC['oct'] = tuple((math.cos(a), math.sin(a)) for a in np.arange(8) * PI / 4 + PI / 8)
af.SEC['bev'] = ((1, .62), (.62, 1), (-.62, 1), (-1, .62), (-1, -.62), (-.62, -1), (.62, -1), (1, -.62))
X, Y, Z = A(1, 0, 0), A(0, 1, 0), A(0, 0, 1)
OLD_PIVOT = {**ap.PIVOT, **af.PIVOT, **am.PIVOT, **arm_f1.PIVOT}          # the pivots of the ordinary forms, for the proof pictures
ax = lambda x, y=0., z=0.: A(x, y, z)


class Named(af.Form):
    """the shapes of the forms, with clean straight cuts for worked metal"""

    def loft(s, slot, path, up, w, t, sec='blade', n=14, wob=.07, slip=.004, span=(0., 1.), skew=(0., 0.), keep=2, cap=True, m=40):
        if s.lod and sec == 'oct': sec = 'dia'
        if s.lod and sec == 'bev': sec = 'sq'
        super().loft(slot, [np.asarray(p, float) for p in path], up, w, t, sec, n, wob, slip, span, skew, keep, cap, m)

    def bar(s, slot, a, b, w, t, up, sec='bev', keep=2):
        """a straight forged bar"""
        s.loft(slot, [a, b], up, (w, w), (t, t), sec, 2, 0, 0, keep=keep)

    def hoop(s, slot, x, out, w, t, keep=2, n=17, a0=0., a1=2 * PI):
        """a flat strap around the arm at x: w along the arm, t thick"""
        P = [surf(x, a, out)[0] for a in np.linspace(a0, a1, n)]
        s.loft(slot, P, lambda p: U(p * A(0, 1, 1)), np.full(4, w), np.full(4, t), 'sq', n, 0, 0, keep=keep, cap=a1 - a0 < 6.2, m=n * 2)

    def wheel(s, slot, c, nrm, side, r, w, t, n=17, a0=0., a1=2 * PI, keep=2):
        """a strap bent to a circle around c in the plane across nrm: w wide along nrm, t thick"""
        nrm = U(nrm); u = U(np.asarray(side, float) - nrm * (nrm @ side)); v = np.cross(nrm, u)
        P = [c + (u * math.cos(a) + v * math.sin(a)) * r for a in np.linspace(a0, a1, n)]
        s.loft(slot, P, lambda p: U(p - c - nrm * ((p - c) @ nrm)), np.full(4, w), np.full(4, t), 'sq', n, 0, 0, keep=keep, cap=a1 - a0 < 6.2, m=n * 2)

    def rivet(s, slot, p, n, r=.0058): ap.Part.gem(s, slot, np.asarray(p, float) - U(n) * r * .2, n, r, r * 1.3, 5, (.5, .6), .04, True)

    def plate(s, slot, o, ex, ey, Q, thick):
        """a flat plate cut to an outline Q (2D, in the plane of ex and ey around o), with two faces and a rim"""
        from mathutils import Vector
        from mathutils.geometry import delaunay_2d_cdt
        Q = np.asarray(Q, float); n = len(Q); ez = np.cross(ex, ey); r = delaunay_2d_cdt([Vector(p) for p in Q], [(i, (i + 1) % n) for i in range(n)], [], 1, 1e-6)
        W = np.array([tuple(p) for p in r[0]]); F = [tuple(f) for f in r[2]]; m = len(W); P = o + W[:, :1] * ex + W[:, 1:] * ey; V = np.vstack([P + ez * thick * .5, P - ez * thick * .5]); c = W.mean(0)
        idx = [int(np.argmin(np.linalg.norm(W - p, axis=1))) for p in Q]; Fs = list(F) + [tuple(i + m for i in f) for f in F]; want = [ez] * len(F) + [-ez] * len(F)
        for i in range(n): k = (i + 1) % n; e = Q[k] - Q[i]; o2 = A(e[1], -e[0]); o2 = o2 if o2 @ (Q[i] + Q[k] - 2 * c) > 0 else -o2; Fs.append((idx[i], idx[k], idx[k] + m, idx[i] + m)); want.append(U(ex * o2[0] + ey * o2[1]))
        s.put(slot, V, Fs, want=np.array(want))

    def rock(s, slot, c, rad, rough=.10, seed=5, flat=None, keep=2):
        """a boulder: a ball of flat faces pushed in and out; flat = (direction, distance) cuts one side off straight"""
        if s.lod > keep: return
        t = (1 + 5 ** .5) / 2; V = [(-1, t, 0), (1, t, 0), (-1, -t, 0), (1, -t, 0), (0, -1, t), (0, 1, t), (0, -1, -t), (0, 1, -t), (t, 0, -1), (t, 0, 1), (-t, 0, -1), (-t, 0, 1)]
        F = [(0, 11, 5), (0, 5, 1), (0, 1, 7), (0, 7, 10), (0, 10, 11), (1, 5, 9), (5, 11, 4), (11, 10, 2), (10, 7, 6), (7, 1, 8), (3, 9, 4), (3, 4, 2), (3, 2, 6), (3, 6, 8), (3, 8, 9), (4, 9, 5), (2, 4, 11), (6, 2, 10), (8, 6, 7), (9, 8, 1)]
        V = [U(v) for v in V]
        for it in range(2 - s.lod):
            key = {}; G = []
            def mid(a, b):
                k = (min(a, b), max(a, b))
                if k not in key: key[k] = len(V); V.append(U(V[a] + V[b]))
                return key[k]
            for a, b, d in F: ab, bd, da = mid(a, b), mid(b, d), mid(d, a); G += [(a, ab, da), (b, bd, ab), (d, da, bd), (ab, bd, da)]
            F = G
        V = np.array(V); r = np.random.default_rng(seed); k = 1 + rough * (np.sin(V @ r.normal(0, 3.1, (3, 4)) + r.uniform(0, 6, 4)).sum(1) * .5 + r.normal(0, .25, len(V)))
        V = V * k[:, None] * np.asarray(rad, float)
        if flat is not None: d, lim = U(flat[0]), flat[1]; h = V @ d; V = V - d * np.maximum(0, h - lim)[:, None]
        s.put(slot, V + c, F, centre=(c, c + A(1e-6, 0, 0)))


# ---------------------------------------------------------------- 0 Dawnsplitter (Ember blade)

D_TOP = lambda x: np.interp(x, (.10, .30, .55, .80, .93, .985), (.132, .176, .182, .160, .120, .064))          # the cutting edge: a sabre that rises and falls to a clipped point
D_LOW = lambda x: np.interp(x, (.06, .30, .60, .90, .985), (.078, .076, .072, .064, .058))


def dawn(s):
    """a long single edged cleaver that stands on the back of the arm: an iron back, a red body, a white hot edge, and half a sun of iron rays at the wrist"""
    g = s.g; xs = (.10, .24, .40, .56, .72, .86, .94, .985)
    s.loft('n_iron', [ax(x, 0, D_LOW(x) - .004) for x in (.04, .30, .60, .88, .975)], Z, (.0150, .0140, .0125, .0100, .0050), (.0120, .0110, .0100, .0080, .0040), 'bev', 12, 0, 0)
    s.loft('ember', [ax(x, 0, (D_TOP(x) + D_LOW(x)) / 2) for x in xs], Y, [(D_TOP(x) - D_LOW(x)) / 2 for x in xs], (.0090, .0115, .0120, .0115, .0100, .0080, .0060, .0030), 'blade', 16, .03, .002)
    s.loft('n_dawn', [ax(x, 0, D_TOP(x) - .006) for x in xs], Y, (.0130, .0150, .0150, .0145, .0135, .0120, .0100, .0040), (.0050, .0058, .0058, .0055, .0050, .0045, .0040, .0020), 'dia', 18, .10, .003)
    for i, x in enumerate((.20, .33, .47, .61, .75, .87)):          # fullers: iron teeth that bite into the body from the back
        s.shard('n_iron', ax(x, 0, D_LOW(x) + .004), A(.35, 0, 1), Y, .0150, .0128, .050 + .012 * (i % 2), LEAF, 4, 1 if i % 2 else 2, 0, .04)
    for x in (.05, .135, .22):          # three clamps hold the back to the arm
        s.hoop('n_iron', x, .006, .0105, .0045, 1 if x == .135 else 2); p = surf(x, PI / 2, .004)[0]; s.bar('n_iron', p, ax(x, 0, D_LOW(x) - .008), .0095, .0080, X, 'sq', 1)
        for a in (.9, 2.24): q, n = surf(x, a, .010); s.rivet('n_iron', q, n)
    c = ax(L + .010, 0, .058)          # half a sun at the wrist
    s.plate('n_iron', c, Y, Z, [(math.cos(a) * r, math.sin(a) * r) for a, r in zip(np.radians(np.linspace(-12, 192, 14)), (.062, .060) * 7)] + [(-.030, -.022), (.030, -.022)], .010)
    for i, a in enumerate(np.radians(np.linspace(8, 172, 7))): d = Y * math.cos(a) + Z * math.sin(a); s.shard('n_iron', c + d * .052, d, X, .0125, .0055, (.118 if i % 2 == 0 else .074) * g.uniform(.95, 1.05), THORN, 4, 2 if i % 2 == 0 else 1, 0, .03)
    s.prism('n_dawn', c - X * .022 + Z * .022, c + X * .022 + Z * .022, .0200, 6, (.42, .42), 2, .03)
    for i in range(4): x = .93 - i * .05; s.shard('ember', ax(x, 0, D_TOP(x) - .012), A(-.5, (.5 if i % 2 else -.5), .8), X, .0060, .0050, .030, THORN, 4, 0)          # splinters where the edge is chipped


# ---------------------------------------------------------------- 1 Thunderhead (Storm cannon)

T_R = lambda x: np.interp(x, (.19, .25, .36, .47), (.076, .092, .098, .106))


def thunder(s):
    """a barrel of dark cloud glass around the fist, hooped in bronze, with the anvil of a storm cloud standing on it and three rods at its mouth"""
    g = s.g; xs = (.19, .25, .36, .47)
    s.loft('n_cloud', [ax(x) for x in xs], Z, [T_R(x) for x in xs], [T_R(x) * .96 for x in xs], 'oct', 7, .015, 0, cap=False)
    q = np.array(af.SEC['oct' if s.lod == 0 else 'dia']); n = len(q); R = T_R(.47); V = np.array([ax(.47, a * R, b * R * .96) for a, b in q] + [ax(.47, a * R * .72, b * R * .69) for a, b in q] + [ax(.405, 0, 0)] + [ax(.19, a * T_R(.19), b * T_R(.19) * .96) for a, b in q] + [ax(.175, 0, 0)])
    s.put('n_bronze', V, [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)], want=[X] * n)          # the lip of the muzzle
    s.put('n_cloud', V, [(n + i, n + (i + 1) % n, 2 * n) for i in range(n)], want=[X] * n)                      # the throat, looking out
    s.put('n_cloud', V, [(2 * n + 1 + i, 2 * n + 1 + (i + 1) % n, 3 * n + 1) for i in range(n)], want=[-X] * n)
    for x in (.215, .335, .452):
        r = T_R(x) + .0055; s.loft('n_bronze', [ax(x - .011), ax(x + .011)], Z, (r, r), (r * .96, r * .96), 'oct', 2, 0, 0, keep=2, cap=False)
        V = np.array([ax(x + e, a * k, b * k * .96) for e, k in ((-.011, r), (-.011, r - .008), (.011, r), (.011, r - .008)) for a, b in np.array(af.SEC['oct' if s.lod == 0 else 'dia'])]); s.put('n_bronze', V, [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)], want=[-X] * n); s.put('n_bronze', V, [(2 * n + i, 2 * n + (i + 1) % n, 3 * n + (i + 1) % n, 3 * n + i) for i in range(n)], want=[X] * n)
        for i in range(8): a = i * PI / 4; o = A(0, math.cos(a), math.sin(a) * .96); s.rivet('n_bronze', ax(x) + o * (r * .965), o)
    # the anvil of the cloud: a slab that stands on the barrel, sweeps back over the arm and spreads flat at its top
    Q = [(.445, .092), (.425, .150), (.350, .178), (.385, .232), (.330, .285), (.150, .300), (.045, .272), (.120, .236), (.175, .178), (.205, .086)]
    s.plate('n_cloud', ax(0), X, Z, Q, .026)
    top = [ax(x, 0, z) for x, z in ((.388, .236), (.332, .290), (.150, .306), (.040, .274))]; s.loft('n_bronze', top, Y, (.0050, .0050, .0050, .0030), (.0165, .0165, .0165, .0100), 'sq', 8, 0, 0, m=24)
    for sg in (1, -1): s.plate('n_cloud', ax(0, sg * .024, 0), X, U(A(0, sg * .5, 1)), [(.40, .090), (.36, .150), (.25, .185), (.16, .150), (.20, .088)], .012)          # two lower banks of cloud beside it
    for i in range(3):          # three rods at the mouth, each with a point of storm crystal
        a = PI / 2 + i * 2 * PI / 3; o = A(0, math.cos(a), math.sin(a)); P = [ax(.40) + o * (T_R(.40) + .004), ax(.50) + o * .118, ax(.585) + o * .098]
        s.loft('n_bronze', P, o, (.0075, .0070, .0050), (.0075, .0070, .0050), 'sq', 5, 0, 0, m=12); s.prism('spark', P[-1] - X * .012, P[-1] + X * .062 - o * .014, .0100, 4, (.25, .5), 2, .04)
    for i in range(6):          # veins of lightning caught in the glass
        a0 = i * 1.047 + .4; P = []
        for f in np.linspace(0, 1, 7): x = .225 + .215 * f; a = a0 + math.sin(f * 9 + i * 2.1) * .34 + f * .5; P.append(ax(x, math.cos(a) * (T_R(x) + .0015), math.sin(a) * (T_R(x) * .96 + .0015)))
        s.cord('spark', P, (.0014, .0030, .0026, .0012), 4, 12, straight=False, keep=1 if i % 2 else 0)


# ---------------------------------------------------------------- 2 Null Anvil (Void fist)

def anvil(s):
    """a black block with square corners on the fist, split by one violet seam, under the table and the horn of a smith's anvil"""
    g = s.g
    s.loft('void', [ax(.292), ax(.300), ax(.398), ax(.402)], Z, (.080, .090, .090, .084), (.064, .074, .074, .068), 'bev', 4, 0, 0, m=30)
    s.loft('voidlit', [ax(.398), ax(.424)], Z, (.079, .079), (.063, .063), 'bev', 2, 0, 0, cap=False)
    s.loft('void', [ax(.420), ax(.424), ax(.498), ax(.508)], Z, (.084, .090, .090, .078), (.068, .074, .074, .062), 'bev', 4, 0, 0, m=30)
    for i in range(4): y = (i - 1.5) * .043; s.loft('void', [ax(.500, y, 0), ax(.522, y, 0)], Z, (.0165, .0135), (.052, .044), 'sq', 2, 0, 0)          # four square knuckles
    # the table of the anvil over the back of the hand, its heel over the wrist and its horn ahead
    s.loft('n_iron', [ax(.205, 0, .092), ax(.235, 0, .094), ax(.500, 0, .094), ax(.530, 0, .092)], Z, (.052, .074, .074, .060), (.009, .013, .013, .010), 'bev', 4, 0, 0, m=30)
    s.loft('n_iron', [ax(.520, 0, .090), ax(.570, 0, .087), ax(.625, 0, .078), ax(.668, 0, .064)], Z, (.046, .034, .020, .002), (.011, .010, .007, .002), 'oct', 7, 0, 0)
    s.loft('n_iron', [ax(.300, 0, .076), ax(.460, 0, .076)], Z, (.048, .048), (.006, .006), 'sq', 2, 0, 0)          # the waist under the table
    s.loft('n_iron', [ax(.318, 0, -.082), ax(.482, 0, -.082)], Z, (.070, .070), (.008, .008), 'bev', 2, 0, 0)          # the foot
    for x in (.322, .478):          # two straps with their rivets
        s.loft('n_iron', [ax(x - .010), ax(x + .010)], Z, (.094, .094), (.078, .078), 'bev', 2, 0, 0, cap=False)
        V = np.array([ax(x + e, a * k, b * (k - .016)) for e, k in ((-.010, .094), (-.010, .086), (.010, .094), (.010, .086)) for a, b in np.array(af.SEC['bev' if s.lod == 0 else 'sq'])]); n = len(V) // 4
        s.put('n_iron', V, [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)], want=[-X] * n); s.put('n_iron', V, [(2 * n + i, 2 * n + (i + 1) % n, 3 * n + (i + 1) % n, 3 * n + i) for i in range(n)], want=[X] * n)
        for sg in (1, -1):
            for z in (-.040, 0., .040): s.rivet('n_iron', ax(x, sg * .094, z), Y * sg, .0062)
    for i in range(5): a = .5 + i * 1.3; s.shard('voidlit', ax(.411, math.cos(a) * .082, math.sin(a) * .066), A(0, math.cos(a), math.sin(a)), X, .0070, .0050, .020 + .008 * (i % 2), THORN, 4, 0)          # where the seam has cracked
    for sg in (1, -1):          # violet inlay and rivets along the table, cut marks in the flanks
        s.cord('voidlit', [ax(x, sg * .058, .1085) for x in (.245, .33, .42, .495)], (.0030, .0036, .0030), 4, 8, straight=True, keep=1)
        for x in (.250, .300, .350, .400, .450, .495): s.rivet('n_iron', ax(x, sg * .066, .107), Z, .0050)
        for x in (.335, .362, .440, .467): s.prism('voidlit', ax(x, sg * .0905, -.030), ax(x, sg * .0905, .030), .0042, 4, (.4, .4), 1, .02)
    for i in range(4): y = (i - 1.5) * .043; s.prism('voidlit', ax(.520, y, 0), ax(.531, y, 0), .0105, 4, (.4, .4), 1, .03)
    s.shard('void', ax(.250, .030, .104), A(-.3, .2, 1), X, .0150, .0120, .034, CHUNK, 4, 1); s.shard('void', ax(.275, -.034, .104), A(-.1, -.3, 1), X, .0120, .0100, .026, CHUNK, 4, 0)          # two chips left on the heel


# ---------------------------------------------------------------- 3 Pale Aegis (Glass shield)

KN, KW = arm_f1.KN, arm_f1.KW; KC = A(L * .55, 0, 0) + KN * .165
AEGIS = np.array([(-.52, 0), (-.34, -.150), (-.02, -.235), (.30, -.235), (.42, -.200), (.540, -.230), (.425, -.115), (.585, 0), (.425, .115), (.540, .230), (.42, .200), (.30, .235), (-.02, .235), (-.34, .150)])
PANE = np.array([(0, -.69), (-.22, -.50), (-.375, -.18), (-.400, .22), (-.365, .46), (-.405, .66), (-.215, .520), (0, .745), (.215, .520), (.405, .66), (.365, .46), (.400, .22), (.375, -.18), (.22, -.50)])
SBOW = lambda p: -(.13 * (p[..., 0] / .40) ** 2 + .07 * (p[..., 1] / .66) ** 2)


def fern(s, T, lift, long_, wide, n, bow, keep_side=1):
    """frost ferns: a stem down the pane and fronds with barbs to both sides, as raised lines of lit ice. T places (u, v, w) of the pane."""
    for face, sg in ((lift, 1), (-lift, -1)):
        if sg < 0 and s.lod > 0: continue
        P = lambda u, v: T((u, v, bow(np.array((u, v))) + face))
        s.cord('crack', [P(u, 0) for u in np.linspace(-long_ * .92, long_ * .98, 7)], (.0016, .0034, .0034, .0014), 4, 9, straight=True, keep=2)
        for i in range(n):
            u0 = -long_ * .78 + (long_ * 1.6) * i / (n - 1); k = (1 - .5 * abs(i / (n - 1) - .42)) * wide
            for sd in (1, -1):
                if s.lod == 2 and sd * sg < 0 and i % 2: continue
                F = [(u0 + .30 * k * f + .10 * k * f * f, sd * k * (f ** .8) * (1 - .12 * f)) for f in np.linspace(0, 1, 5)]; s.cord('crack', [P(*p) for p in F], (.0030, .0024, .0008), 4, 6, keep=1 if i % 2 else 2)
                for j in (1, 2, 3): b = F[j]; s.cord('crack', [P(*b), P(b[0] + .085 * k, b[1] + sd * .010), P(b[0] + .150 * k, b[1] + sd * .050 * k)], (.0018, .0006), 4, 3, keep=0)


def aegis(s):
    """a tall kite of milk white ice in a frame of black iron, three points at its head, frost ferns grown over it"""
    t = arm_f1.Turned(s, KC, X, KW, KN); bow = arm_f1.KBOW
    ap.slab(t, 'n_milk', AEGIS * .965, .046, .050, 16, bow, True, 0, .006)
    R = [t.T((u, v, bow(np.array((u, v))))) for u, v in AEGIS]; n = len(R)
    for i in range(n): s.loft('n_iron', [R[i], R[(i + 1) % n]], KN, (.0125, .0125), (.031, .031), 'sq', 2, 0, 0, keep=2)
    for i in range(n): s.prism('n_iron', R[i] - KN * .036, R[i] + KN * .036, .0165, 4, (.3, .3), 1 if i % 2 else 2, .02)          # a stud at every corner of the frame
    fern(s, t.T, .026, .47, .185, 6, bow)
    a = PI - arm_f1.KT
    for x in (.045, .145, .245): s.bar('n_iron', surf(x, a, -.006)[0], A(x, 0, 0) + KN * .142, .0100, .0100, X, 'sq', 2 if x == .145 else 1)
    for x in (.045, .245): s.hoop('n_iron', x, .005, .0100, .0045, 1)


def aegis_pane(s):
    """the pane he guards behind: the same milk ice and iron frame, as tall as he is to the chest"""
    M = lambda v: np.stack([np.asarray(v, float)[..., 0], np.asarray(v, float)[..., 2], np.asarray(v, float)[..., 1]], -1); T = lambda p: M(np.asarray(p, float))
    ap.slab(s, 'n_milk', PANE * .97, .056, .060, 26, SBOW, False, 0, .012)
    R = [T((x, y, SBOW(np.array((x, y))))) for x, y in PANE]; n = len(R)
    for i in range(n): s.loft('n_iron', [R[i], R[(i + 1) % n]], Y, (.0160, .0160), (.040, .040), 'sq', 2, 0, 0, keep=2)
    for i in range(n): s.prism('n_iron', R[i] - Y * .048, R[i] + Y * .048, .0210, 4, (.3, .3), 1 if i % 2 else 2, .02)
    fern(s, lambda p: T((p[1], p[0], p[2])), .034, .62, .30, 7, lambda q: SBOW(np.array((q[1], q[0]))))


# ---------------------------------------------------------------- 4 Cinder Kin (Ember claws)

CK = (.84, .98, 1.06, .97, .82)
CTAL = lambda q, k=1.: [A(L + .085, q * .023, .030), A(L + .085 + .075 * k, q * .046, .060 + abs(q) * .003), A(L + .085 + .210 * k, q * .078, .066), A(L + .085 + .340 * k, q * .108, .046), A(L + .085 + .435 * k, q * .128, -.004), A(L + .085 + .490 * k, q * .138, -.058)]


def cinder(s):
    """five long thin talons of coal, lit only at their roots, set in an iron knuckle plate with a spur that sweeps back"""
    g = s.g
    for i in range(5):
        q = i - 2.; P = CTAL(q, CK[i]); dep = (.0125, .0200, .0190, .0150, .0095, .0004); thk = (.0085, .0105, .0098, .0080, .0052, .0003)
        s.loft('hot', P, Z, thk, dep, 'claw', 5, .03, .002, (0., .20), keep=2); s.loft('n_coal', P, Z, thk, dep, 'claw', 12, .05, .003, (.18, 1.), keep=2)
        s.loft('n_iron', [P[0] - X * .020, P[0] + X * .012 + Z * .004], Z, (.0165, .0150), (.0175, .0160), 'oct', 2, 0, 0)          # the socket
        C = curve(P, 30); p, T, u, sd = s.at(C, .46, Z); s.shard('n_coal', p + u * .016, u + T * -.5, sd, .0065, .0050, .034, THORN, 4, 0)
    s.loft('n_iron', [ax(L + .068, y, z) for y, z in ((-.072, .014), (-.040, .036), (0, .043), (.040, .036), (.072, .014))], Z, (.026, .030, .032, .030, .026), (.0075,) * 5, 'bev', 9, 0, 0, m=20)
    for y in (-.058, -.020, .020, .058): s.rivet('n_iron', ax(L + .052, y, .046 - abs(y) * .22), Z)
    s.loft('n_iron', [ax(L + .060, 0, .046), ax(.265, 0, .078), ax(.185, 0, .118), ax(.105, 0, .142)], Y, (.020, .017, .011, .001), (.0080, .0070, .0050, .001), 'blade', 9, .02, .002)          # the spur
    s.loft('hot', [ax(L + .050, 0, .056), ax(.268, 0, .082), ax(.200, 0, .112)], Y, (.0045, .0040, .0015), (.0095, .0085, .0050), 'dia', 6, .04, .002, keep=1)


# ---------------------------------------------------------------- 5 Skein's Tongue (Storm whip)

SK_R = lambda f: .060 * (1 - f) ** 1.3 + .017 + .012 * math.sin(f * PI)


def skein(s):
    """six wires braided to a funnel around the fist, a bright knot wherever two cross, and a forked tongue of wire beside the mouth the lash leaves by"""
    g = s.g; turns = 1.35 * 2 * PI
    for k in range(6):
        d = 1 if k % 2 else -1; a0 = (k // 2) * 2 * PI / 3; P = []
        for f in np.linspace(0, 1, 15): r = SK_R(f) + (.0035 if d > 0 else -.0005); a = a0 + d * f * turns; P.append(ax(.262 + .245 * f, math.cos(a) * r, math.sin(a) * r * .92))
        s.cord('n_wire', P, (.0078, .0074, .0066, .0056), 5, 28, straight=False, keep=2)
    seen = set()
    for i in range(3):
        for j in range(3):
            for n in range(-4, 5):
                f = ((j - i) * 2 * PI / 3 + 2 * PI * n) / (2 * turns)
                if not .03 < f < .97: continue
                a = i * 2 * PI / 3 - f * turns; key = (round(f, 3), round(math.cos(a), 2), round(math.sin(a), 2))
                if key in seen: continue
                seen.add(key); r = SK_R(f) + .006; o = A(0, math.cos(a), math.sin(a) * .92); p = ax(.262 + .245 * f) + o * r; s.prism('spark', p - o * .008, p + o * .010, .0082 * (1.15 - .35 * f), 4, (.45, .45), 1 if len(seen) % 2 else 2, .03)
    for x, r, w in ((.258, .064, .011), (.512, .0245, .012)): s.loft('n_bronze', [ax(x - w), ax(x + w)], Z, (r, r), (r * .92, r * .92), 'oct', 2, 0, 0)
    s.loft('n_bronze', [ax(.500), ax(.548)], Z, (.021, .014), (.0195, .013), 'oct', 2, 0, 0)
    for sg in (1, -1):          # the forked tongue
        P = [ax(.470, sg * .026, .020), ax(.540, sg * .066, .034), ax(.630, sg * .092, .030), ax(.705, sg * .082, .012), ax(.752, sg * .052, -.010)]
        s.loft('n_wire', P, Z, (.0090, .0100, .0085, .0060, .0006), (.0070, .0075, .0062, .0045, .0005), 'dia', 12, .02, .002)
        s.prism('spark', P[1] - Z * .010, P[1] + Z * .012, .0085, 4, (.45, .45), 2, .03)


def skein_tip(s):
    """the end of the lash: a stem of braided wire that splits in two barbed tines, 55 cm"""
    for d in (1, -1): s.cord('n_wire', [A(math.cos(d * f * 7) * .009, .24 * f, math.sin(d * f * 7) * .009) for f in np.linspace(0, 1, 9)], (.0080, .0075), 4, 14, straight=False, keep=2)
    s.prism('spark', A(0, .225, 0), A(0, .262, 0), .0150, 4, (.45, .45), 2, .03)
    for sg in (1, -1):
        P = [A(0, .245, 0), A(sg * .030, .330, 0), A(sg * .052, .440, 0), A(sg * .040, .550, 0)]
        s.loft('n_wire', P, Z, (.0100, .0125, .0090, .0005), (.0080, .0090, .0065, .0004), 'dia', 9, .03, .002)
        s.shard('n_wire', A(sg * .046, .360, 0), A(sg * .8, -.7, 0), Z, .0080, .0060, .060, THORN, 4, 1); s.prism('spark', A(sg * .036, .328, -.010), A(sg * .036, .328, .010), .0070, 4, (.45, .45), 1, .03)


# ---------------------------------------------------------------- 6 Harrow (Void scythe)

H_C = A(.640, .250, 0); H_R = .400; H_N = U(LEAN(HAFT + Z) - HAFT)
H_AT = lambda a, r=H_R: LEAN(A(H_C[0] + r * math.cos(a), H_C[1] + r * math.sin(a), 0))
H_W = lambda f: .003 + .058 * math.sin(min(1., max(0., f)) * PI) ** .8


def harrow(s):
    """a thin sickle moon on the haft: violet in its body, black along its outer edge, and that edge set with teeth like a harrow"""
    g = s.g; a0, a1 = math.radians(-108), math.radians(128); an = np.linspace(a0, a1, 15); wid = [H_W(f) for f in np.linspace(0, 1, 15)]
    s.loft('voidlit', [H_AT(a) for a in an], H_N, wid, [.0030 + .0080 * math.sin(f * PI) ** .5 for f in np.linspace(0, 1, 15)], 'blade', 24, .015, .001, m=60)
    s.loft('void', [H_AT(a, H_R + w * .96) for a, w in zip(an, wid)], H_N, [.0040 + w * .24 for w in wid], [.0020 + .0100 * math.sin(f * PI) ** .5 for f in np.linspace(0, 1, 15)], 'dia', 24, .02, .001, m=60)
    for sg in (1, -1):          # dark veins in the violet
        for r in (.010, .030): s.cord('void', [H_AT(a, H_R + r) + H_N * sg * (.0058 if r < .02 else .0040) for a in np.linspace(a0 + .22, a1 - .22, 12)], (.0016, .0034, .0030, .0014), 4, 24, straight=False, keep=1 if r < .02 else 0)
    for i in range(17):          # the teeth
        f = .10 + .80 * i / 16; a = a0 + (a1 - a0) * f; w = H_W(f); p = H_AT(a, H_R + w * 1.02); d = U(H_AT(a, H_R + 1.) - H_AT(a, H_R)); tng = U(H_AT(a + .01) - H_AT(a))
        s.shard('void', p - d * .008, d * .9 + tng * .45, H_N, .0125, .0048, (.052 + .030 * math.sin(f * PI)) * (1. if i % 2 == 0 else .62), THORN, 4, 2 if i % 2 == 0 else 1, 0, .04)
    hub = LEAN(HAFT + A(-.050, 0, 0)); tip = LEAN(HAFT + A(.022, 0, 0)); d = U(tip - hub)
    s.loft('n_iron', [hub, tip], H_N, (.0245, .0225), (.0245, .0225), 'oct', 2, 0, 0)          # the collar on the haft
    s.loft('n_iron', [tip - d * .020, H_AT(a0 + .18, H_R - .012), H_AT(a0 + .42, H_R - .020)], H_N, (.0165, .0150, .0080), (.0110, .0095, .0060), 'bev', 8, 0, 0, m=20)          # the tang that holds the moon
    s.loft('n_iron', [hub + d * .020, LEAN(HAFT + A(.010, -.110, 0)), LEAN(HAFT + A(.060, -.215, 0))], H_N, (.0150, .0110, .0010), (.0100, .0080, .0010), 'blade', 7, 0, 0, m=16)          # the spike on the other side
    for k in (.25, .75): p = hub + d * .072 * k; s.rivet('n_iron', p + H_N * .0235, H_N); s.rivet('n_iron', p - H_N * .0235, -H_N)


# ---------------------------------------------------------------- 7 Long Winter (Glass bow)

LWL = lambda sg: [A(.205, sg * .034, .080), A(.272, sg * .135, .084), A(.308, sg * .275, .084), A(.288, sg * .425, .082), A(.216, sg * .532, .080), A(.158, sg * .585, .080)]
LWH = lambda sg: [A(.158, sg * .585, .080), A(.138, sg * .650, .080), A(.176, sg * .745, .082), A(.262, sg * .818, .086), A(.345, sg * .842, .090)]


def winter(s):
    """two tall limbs of clear ice that run on past the string into horns, held by a riser of old bone"""
    g = s.g
    for sg in (1, -1):
        P = LWL(sg); s.loft('ice', P, Z, (.0300, .0340, .0310, .0250, .0190, .0140), (.0135, .0140, .0125, .0105, .0085, .0070), 'dia', 16, .04, .003)
        s.loft('ice', LWH(sg), Z, (.0135, .0125, .0100, .0070, .0006), (.0070, .0065, .0055, .0040, .0005), 'dia', 11, .04, .003)
        for fz in (.0105, -.0105): s.cord('crack', [q + Z * fz * (1 - .45 * k / 5) for k, q in enumerate(P)], (.0014, .0030, .0026, .0012), 4, 16, straight=False, keep=1 if fz > 0 else 0)          # a vein of frost down each face
        C = curve(P, 30)
        for j, u in enumerate((.22, .40, .58, .76)): p, T, n, sd = s.at(C, u, Z); o = sd * (1 if sd[0] > 0 else -1); s.shard('ice', p + o * .022, o + T * (.35 * sg), Z, .0085, .0050, (.074, .100, .086, .060)[j], THORN, 4, 1 if j % 2 else 0)          # icicles that grew on the belly
        s.prism('crack', P[-1] - Z * .020, P[-1] + Z * .020, .0115, 4, (.4, .4), 2, .03)          # the nock the string of light hangs in
        for k, y in enumerate((.050, .092)):          # fingers of bone grip the root of the limb
            p = A(.218 + .030 * k, sg * y, .080); s.cord('n_bone', [p - Z * .022 - X * .016, p - X * .034 + Z * .004, p + Z * .024 - X * .016, p + Z * .026 + X * .012], (.0075, .0068, .0052, .0020), 5, 7, straight=False, keep=1 if k else 2)
    s.loft('n_bone', [ax(.196, -.060, .080), ax(.204, -.022, .081), ax(.206, 0, .082), ax(.204, .022, .081), ax(.196, .060, .080)], Z, (.0200, .0235, .0180, .0235, .0200), (.0175, .0200, .0165, .0200, .0175), 'bev', 9, .03, .001, m=20)
    for y in (-.036, 0., .036): s.shard('n_bone', ax(.200, y, .094), A(-.25, y * 2, 1), X, .0110, .0085, .046 if y else .064, LEAF, 4, 2 if y == 0 else 1, .12, .05)          # the spines of the back bone
    for y in (-.030, .030): s.bar('n_bone', ax(.198, y, .066), surf(.198, PI / 2 + y * 9, -.004)[0], .0085, .0085, X, 'sq', 1)
    s.hoop('n_bone', .198, .005, .0120, .0050, 1, 13, .25, PI - .25)


# ---------------------------------------------------------------- 8 Kiln Heart (Ember maul)

MH = arm_f1.MH


def kiln(s):
    """a boulder banded in iron on the haft of the maul: a furnace mouth with a grate in its face, fire in its cracks, a chimney on its top"""
    g = s.g; c = MH; R = A(.150, .158, .146)
    s.rock('n_stone', c, R, .085, 8, (X, .124))
    m = c + X * .1245; n = 10 if s.lod == 0 else 6
    V = np.array([m + X * .012] + [m + X * .002 + (Y * math.cos(a) + Z * math.sin(a)) * .078 for a in np.arange(n) * 2 * PI / n]); s.put('hot', V, [(0, 1 + i, 1 + (i + 1) % n) for i in range(n)], want=[X] * n)          # the fire in the mouth, a hollow that looks out
    s.wheel('n_iron', m + X * .004, X, Z, .084, .014, .0100, 13)
    for y in (-.040, 0., .040): h = math.sqrt(.080 ** 2 - y * y); s.bar('n_iron', m + A(.008, y, -h), m + A(.008, y, h), .0072, .0060, X, 'sq', 1 if y else 2)
    s.wheel('n_iron', c - X * .012, X, Z, .159, .0125, .0050, 17)
    s.wheel('n_iron', c, Y, X, .157, .0125, .0050, 15, .62, 2 * PI - .62)
    for i in range(8): a = i * PI / 4 + .2; o = Y * math.cos(a) + Z * math.sin(a); s.rivet('n_iron', c - X * .012 + o * .163, o, .0068)
    for i in range(7):          # cracks with the fire behind them
        d0 = U(A(g.uniform(-.7, .75), g.normal(), g.normal())); t0 = U(np.cross(d0, g.normal(0, 1, 3))); P = []
        for f in np.linspace(0, 1, 6): d = U(d0 + t0 * (f - .5) * 1.15 + np.cross(d0, t0) * math.sin(f * 7 + i) * .16); r = min(1., .124 / max(1e-6, (d * R) @ X)) if (d * R) @ X > 0 else 1.; P.append(c + d * R * (r * 1.012))
        s.cord('hot', P, (.0016, .0048, .0042, .0014), 4, 10, straight=False, keep=1 if i % 2 else 0)
    k = c + A(-.036, 0, .128)
    s.loft('n_iron', [k, k + Z * .105], X, (.0290, .0270), (.0290, .0270), 'oct', 2, 0, 0); s.loft('n_iron', [k + Z * .092, k + Z * .112], X, (.0350, .0350), (.0350, .0350), 'oct', 2, 0, 0)
    q = k + Z * .1125; V = np.array([q + Z * .006] + [q + (X * math.cos(a) + Y * math.sin(a)) * .026 for a in np.arange(8) * PI / 4]); s.put('hot', V, [(0, 1 + i, 1 + (i + 1) % 8) for i in range(8)], want=[Z] * 8)
    s.loft('n_iron', [c - X * .215, c - X * .128], Z, (.0330, .0400), (.0330, .0400), 'oct', 2, 0, 0)          # the socket the haft sits in


# ---------------------------------------------------------------- 9 Rod of Nine (Storm spear)

ROD_SPLIT = .96; ROD_TIP = FIST[0] + am.SPEAR


def rod(s):
    """an old copper lightning rod with nine rings, split at a yoke into three prongs, each ending in storm crystal"""
    g = s.g
    s.loft('n_copper', [ax(.385), ax(ROD_SPLIT)], Z, (.0135, .0125), (.0135, .0125), 'oct', 3, 0, 0)
    for i in range(9):
        x = .435 + i * .0585; r = .0290 if i % 3 == 2 else .0205
        s.loft('n_copper', [ax(x - .010), ax(x - .005), ax(x + .005), ax(x + .010)], Z, (.0150, r, r, .0150), (.0150, r, r, .0150), 'oct', 4, 0, 0, m=16, keep=2 if i % 3 == 2 else 1)
        if i % 3 == 2: s.prism('spark', ax(x, 0, r - .004), ax(x, 0, r + .016), .0068, 4, (.4, .4), 1, .03); s.prism('spark', ax(x, 0, -r + .004), ax(x, 0, -r - .016), .0068, 4, (.4, .4), 1, .03)
    s.loft('n_copper', [ax(ROD_SPLIT - .012, -.090, 0), ax(ROD_SPLIT + .012, -.045, 0), ax(ROD_SPLIT + .020, 0, 0), ax(ROD_SPLIT + .012, .045, 0), ax(ROD_SPLIT - .012, .090, 0)], Z, (.0150, .0165, .0190, .0165, .0150), (.0125, .0135, .0150, .0135, .0125), 'bev', 9, 0, 0, m=20)          # the yoke
    s.prism('spark', ax(ROD_SPLIT + .010, 0, -.026), ax(ROD_SPLIT + .010, 0, .026), .0135, 6, (.4, .4), 2, .03)
    for y, x1 in ((-.090, ROD_TIP - .15), (0., ROD_TIP), (.090, ROD_TIP - .15)):
        x0 = ROD_SPLIT + (.014 if y == 0 else -.012); xm = x0 + (x1 - x0) * .44; yo = y * 1.06
        s.loft('n_copper', [ax(x0, y, 0), ax(x0 + .06, yo, 0), ax(xm + .02, yo, 0)], Z, (.0105, .0100, .0092), (.0105, .0100, .0092), 'oct', 5, 0, 0, m=12)
        s.loft('storm', [ax(xm - .012, yo, 0), ax(xm + .05, yo, 0), ax((xm + x1) / 2, yo * .97, 0), ax(x1, yo * .90, 0)], Z, (.0100, .0170, .0130, .0006), (.0100, .0135, .0105, .0005), 'dia', 10, .04, .003)
        s.loft('n_copper', [ax(xm - .020, yo, 0), ax(xm + .020, yo, 0)], Z, (.0150, .0150), (.0150, .0150), 'oct', 2, 0, 0, keep=1)
        for sg in (1, -1): s.shard('storm', ax(xm + .085, yo + sg * .012, 0), A(-.75, sg * .7, 0), Z, .0080, .0060, .052, THORN, 4, 1 if sg > 0 else 0)          # barbs
    s.loft('n_copper', [ax(.362), ax(.392)], Z, (.0210, .0170), (.0210, .0170), 'oct', 2, 0, 0)


# ---------------------------------------------------------------- 10 Undertow (Void hook)

def undertow(s):
    """an iron windlass on the fist with a heart of black crystal through its axle, and an anchor laid over the back of the hand"""
    g = s.g; c = FIST + A(.040, 0, 0)
    s.loft('n_iron', [c + Y * y for y in (-.084, -.070, -.064, .064, .070, .084)], X, (.088, .088, .064, .064, .088, .088), (.082, .082, .060, .060, .082, .082), 'oct', 6, 0, 0, m=40)
    s.prism('void', c - Y * .150, c + Y * .150, .0300, 6, (.20, .20), 2, .05)
    for sg in (1, -1): s.prism('voidlit', c + Y * sg * .086, c + Y * sg * .104, .0380, 6, (.45, .45), 1, .04)
    for y in (-.040, -.013, .014, .041): s.wheel('n_iron', c + Y * y, Y, X, .071, .0100, .0070, 13, keep=1 if y > 0 else 2)          # the chain that is wound on it
    for sg in (1, -1):
        for i in range(6): a = i * PI / 3; o = X * math.cos(a) + Z * math.sin(a) * .93; s.rivet('n_iron', c + Y * sg * .0845 + o * .066, Y * sg, .0062)
    z = .094          # the anchor
    s.loft('n_iron', [ax(.250, 0, z), ax(.520, 0, z + .004)], Z, (.0150, .0170), (.0110, .0125), 'bev', 2, 0, 0)
    s.wheel('n_iron', ax(.228, 0, z), Z, X, .0250, .0070, .0070, 11, keep=1)
    s.bar('n_iron', ax(.288, -.070, z + .002), ax(.288, .070, z + .002), .0090, .0080, Z, 'sq', 2)
    s.shard('n_iron', ax(.515, 0, z + .004), X, Z, .0260, .0120, .078, LEAF, 4, 2, 0, .04)
    for sg in (1, -1):
        P = [ax(.515, 0, z + .004), ax(.545, sg * .062, z), ax(.505, sg * .122, z - .008), ax(.425, sg * .150, z - .020), ax(.360, sg * .146, z - .034)]
        s.loft('n_iron', P, Z, (.0150, .0185, .0170, .0130, .0030), (.0110, .0125, .0110, .0085, .0020), 'claw', 10, .02, .002)
        s.shard('n_iron', P[3], A(-.9, sg * .25, -.12), Z, .0350, .0080, .092, LEAF, 4, 2, 0, .04)          # the palm of the fluke
        C = curve(P, 24); s.cord('voidlit', [s.at(C, u, Z)[0] + Z * .0115 for u in np.linspace(.08, .80, 6)], (.0030, .0034, .0012), 4, 8, straight=False, keep=1)
    s.prism('voidlit', ax(.395, 0, z + .006), ax(.445, 0, z + .006), .0150, 6, (.4, .4), 2, .04)


def undertow_head(s):
    """the grapnel at the end of the chain: an iron shank, four flukes, a black heart; 36 cm, its pivot where the last link holds it"""
    g = s.g
    s.wheel('n_iron', A(0, .030, 0), Z, X, .0300, .0090, .0090, 11, keep=2)
    s.loft('n_iron', [A(0, .058, 0), A(0, .285, 0)], Z, (.0160, .0200), (.0160, .0200), 'oct', 2, 0, 0)
    s.prism('void', A(0, .130, 0), A(0, .250, 0), .0330, 6, (.35, .35), 2, .05); s.prism('voidlit', A(0, .176, -.034), A(0, .176, .034), .0120, 4, (.4, .4), 1, .03); s.prism('voidlit', A(-.034, .200, 0), A(.034, .200, 0), .0120, 4, (.4, .4), 1, .03)
    s.shard('n_iron', A(0, .278, 0), Y, Z, .0260, .0260, .082, LEAF, 4, 2, 0, .04)
    for i in range(4):
        o = (X, Z, -X, -Z)[i]; up = np.cross(o, Y); P = [A(0, .280, 0), A(0, .318, 0) + o * .070, A(0, .292, 0) + o * .150, A(0, .215, 0) + o * .200, A(0, .120, 0) + o * .212]
        s.loft('n_iron', P, up, (.0210, .0260, .0240, .0180, .0010), (.0160, .0180, .0160, .0110, .0008), 'claw', 9, .02, .002, keep=2)
        s.shard('n_iron', P[3], A(0, -1, 0) + o * .12, up, .0380, .0085, .100, LEAF, 4, 1 if i % 2 else 2, 0, .04)


# ---------------------------------------------------------------- 11 Mirage Wings (Glass fans)

MW = [(math.radians(-72 + k * 24), .640 - .034 * abs(k - 3)) for k in range(7)]
MW_W = (.20, .26, .40, .72, 1., .78, .012)


def wings(s):
    """seven long feathers of mirror glass on a gilt hub, a dark blue eye near the tip of each, a gilt quill down its middle"""
    E1, E2, NF = am.E1, am.E2, am.NF; c = am.FAN_C; g = s.g
    for k, (th, h) in enumerate(MW):
        d = E1 * math.cos(th) + E2 * math.sin(th); P = [c + d * .020, c + d * h * .45, c + d * h * .80, c + d * h]; w = .058; C = curve(P, 24)
        s.loft('n_mirror', P, NF, [x * w for x in MW_W], (.0060, .0064, .0062, .0056, .0048, .0036, .0005), 'blade', 12, .03, .002, keep=2)
        s.loft('n_gilt', P, NF, (.0050, .0044, .0036, .0026, .0010), (.0090, .0086, .0080, .0070, .0030), 'dia', 8, 0, .001, (0., .86), keep=1 if k % 2 else 2)
        e = c + d * h * .715; s.prism('n_eye', e - NF * .0115, e + NF * .0115, .0270, 6, (.42, .42), 2, .03); s.prism('n_gilt', e - NF * .0155, e + NF * .0155, .0092, 4, (.42, .42), 1, .03)
        sd = np.cross(d, NF)
        for sg in (1, -1): s.cord('n_gilt', [s.at(C, u, NF)[0] + sd * sg * np.interp(u, np.linspace(0, 1, 7), MW_W) * w * 1.01 for u in np.linspace(.50, .985, 6)], (.0020, .0024, .0010), 4, 8, straight=False, keep=0 if sg < 0 else 1)
    s.prism('n_gilt', c - NF * .030, c + NF * .030, .0360, 8, (.34, .34), 2, .02); s.prism('n_eye', c - NF * .037, c + NF * .037, .0150, 6, (.42, .42), 1, .03)
    for i in range(7): a = MW[i][0] + math.radians(12); o = E1 * math.cos(a) + E2 * math.sin(a); s.shard('n_gilt', c + o * .028, o, NF, .0085, .0060, .060, THORN, 4, 1 if i % 2 else 0)


# ---------------------------------------------------------------- tables

PIVOT = {'named_0': A(L * .72, 0, .078), 'named_1': A(L * .70, 0, 0), 'named_2': FIST, 'named_3': A(L * .55, 0, 0), 'named_4': A(L + .085, 0, .030), 'named_5': A(L - .013, 0, 0),
         'named_6': HAFT, 'named_7': A(.205, 0, .080), 'named_8': MH, 'named_9': FIST, 'named_10': FIST, 'named_11': FIST}
PARTS = {'named_0': dawn, 'named_1': thunder, 'named_2': anvil, 'named_3': aegis, 'named_3_pane': aegis_pane, 'named_4': cinder, 'named_5': skein, 'named_5_tip': skein_tip, 'named_6': harrow,
         'named_7': winter, 'named_8': kiln, 'named_9': rod, 'named_10': undertow, 'named_10_head': undertow_head, 'named_11': wings}
HAND = (2, 4, 5, 6, 9, 10, 11)          # the heads that hang on the hand; the others on the forearm


def live_points():
    """where the crystal of each named one lives, in arm axes (the game draws a slow light between or out of these points)"""
    E1, E2 = am.E1, am.E2; c = FIST + A(.040, 0, 0)
    t = lambda u, v, w=.030: KC + X * u + KW * v + KN * (arm_f1.KBOW(np.array((u, v))) + w)
    P = {0: [ax(x, 0, D_TOP(x) + .004) for x in (.16, .32, .48, .64, .78, .90)],
         1: [ax(x, math.cos(a) * (T_R(x) + .004), math.sin(a) * (T_R(x) + .004)) for x, a in ((.22, 1.2), (.30, 2.4), (.42, 1.7), (.34, .5), (.25, -.3), (.40, -.9), (.30, 3.4), (.44, 2.9))],
         2: [ax(.30, .05, .10), ax(.40, -.04, .10), ax(.48, .03, .10), ax(.41, .092, .02), ax(.41, -.092, -.01), ax(.58, 0, .09)],
         3: [t(*p) for p in ((-.36, 0), (-.36, .13), (-.10, 0), (-.02, .19), (.16, 0), (.26, .18), (-.10, 0), (-.02, -.19), (.16, 0), (.26, -.18), (.34, 0), (.52, 0))],
         4: [q for i in range(5) for q in (CTAL(i - 2., CK[i])[0], curve(CTAL(i - 2., CK[i]), 12)[6])],
         5: [ax(.262 + .245 * f, math.cos(f * 8.5) * (SK_R(f) + .008), math.sin(f * 8.5) * (SK_R(f) + .008)) for f in np.linspace(.08, .95, 8)],
         6: [H_AT(a, H_R + .062) for a in np.radians(np.linspace(-80, 105, 8))],
         7: [LWL(1)[2], LWL(1)[4], LWH(1)[3], LWL(-1)[2], LWL(-1)[4], LWH(-1)[3]],
         8: [MH + A(-.036, 0, .245), MH + A(.130, 0, .05), MH + A(.130, .04, 0), MH + A(.130, -.04, 0)],
         9: [ax(ROD_TIP - .15, -.081, 0), ax(ROD_SPLIT + .01, 0, 0), ax(ROD_TIP, 0, 0), ax(ROD_SPLIT + .01, 0, 0), ax(ROD_TIP - .15, .081, 0), ax(ROD_TIP - .30, 0, 0)],
         10: [c + Y * .150, c - Y * .150, ax(.36, .146, .06), ax(.36, -.146, .06), ax(.42, 0, .105)],
         11: [am.FAN_C + (E1 * math.cos(th) + E2 * math.sin(th)) * h * .715 for th, h in MW]}
    return P


def table(path):
    rows = []
    for i, P in live_points().items():
        p = PIVOT['named_%d' % i]; rows.append('            new[] { ' + ', '.join('V(%.4ff, %.4ff, %.4ff)' % (q[2] - p[2], -(q[0] - p[0]), q[1] - p[1]) for q in P) + ' },')
    open(path, 'w').write('\n'.join(rows) + '\n'); print('TABLE', path, flush=True)


# ---------------------------------------------------------------- proof pictures (nothing of this goes into the game)

def proof(folder, kit, old, which, night):
    import bpy
    import arm_show, arm_sheet, kitlib
    from mathutils import Vector
    arm_show.WORN.update({'n_iron': (.070, .066, .064, .85, .52), 'n_bronze': (.40, .28, .13, .92, .40), 'n_bone': (.64, .58, .46, 0., .55), 'n_stone': (.150, .140, .132, 0., .90), 'n_wire': (.050, .27, .30, .92, .34),
                          'n_gilt': (.82, .60, .20, .95, .26), 'n_copper': (.34, .175, .095, .92, .42), 'sleeve': (.055, .045, .042, 0, .7), 'hand': (.30, .19, .14, 0, .5), 'black': (0, 0, 0, 0, 1)})
    arm_show.STONE.update({'n_dawn': ((.98, .62, .22), (.55, .14, .02), (3.2, 1.7, .5), (4.6, 3.4, 1.4), 1.3, .04), 'n_cloud': ((.030, .055, .070), (.004, .008, .012), (.01, .10, .12), (.05, .25, .30), .55, .30), 'n_mirror': ((.10, .30, .42), (.01, .05, .12), (.10, .55, .75), (.5, 1.3, 1.6), .6, .10),
                           'n_coal': ((.030, .024, .022), (.008, .005, .004), (.9, .15, .02), (2.2, .7, .10), 1.3, 0.), 'n_milk': ((.84, .90, .94), (.42, .56, .66), (.06, .12, .16), (.14, .24, .30), .05, .95),
                           'n_eye': ((.06, .08, .52), (.01, .015, .20), (.15, .45, 1.6), (.35, 1.1, 2.3), .7, .04)})
    turn = lambda p: A(p[2], p[1], -p[0]); os.makedirs(folder, exist_ok=True); PIV = OLD_PIVOT
    def arm(st, off):
        k = kitlib.Kit(1, 0); k.lathe(0, 0, [(.045, -L), (.052, -L + .02), (.060, -.20), (.066, -.10), (.068, .0), (.062, .10), (.03, .16)], 22, 'sleeve', 0); k.lathe(0, 0, [(.022, -L - .118), (.040, -L - .10), (.043, -L - .05), (.034, -L)], 16, 'hand', 0)
        V, T, rnd, sm, sl, uv, pc = k.arrays(); st.mesh(V + off, T, ['black'] * len(k.slots) if st.black else k.slots, sl)
    def put(st, r, off, loose=False, grow=1.):
        V, T, N, C, sl, names, uv = r
        ok = (T[:, 0] != T[:, 1]) & (T[:, 1] != T[:, 2]) & (T[:, 0] != T[:, 2]) & (np.linalg.norm(np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]]), axis=1) > 1e-10); T, N, C, sl = T[ok], N[ok], C[ok], sl[ok]
        place = (lambda W: np.stack([W[:, 0], W[:, 2], -W[:, 1]], 1) + off) if loose else (lambda W: W * grow + off)
        st.part((V, T, N, C, sl, ['black'] * len(names) if st.black else names, uv), place)
    for i in which:
        for black in (False, True):
            st = arm_show.Studio(); st.black = black; lo = []; gap = (.70, .62, .55, 1.15, .70, .70, 1.35, 1.80, .75, .62, .62, 1.30)[i]
            for side, off in ((0, A(0, -gap / 2, 0)), (1, A(0, gap / 2, 0))):
                arm(st, off)
                keep = {0: ('arm_ember_roots',), 1: ('arm_storm_roots',), 2: ('arm_void_spikes',), 3: ('arm_glass_grip',), 4: ('arm_claws_roots',), 5: ('arm_whip_roots', 'arm_whip_coil'),
                        6: ('arm_scythe_spikes', 'arm_scythe_fist', 'arm_scythe_haft'), 7: ('arm_bow_grip',), 8: ('arm_maul_roots', 'arm_maul_haft', 'arm_maul_cinders'), 9: ('arm_spear_roots', 'arm_spear_grip'), 10: ('arm_hook_spikes',), 11: ('arm_fans_grip',)}[i]
                for name, bone, a, b, lg in arm_sheet.FORMS[i]:
                    if side == 1 and name not in keep: continue
                    put(st, arm_show.load(os.path.join(old, name + '.bytes')), turn(PIV[name]) + off)
                if side == 1: put(st, arm_show.load(os.path.join(kit, 'named_%d.bytes' % i)), turn(PIVOT['named_%d' % i]) + off)
                if i in (5, 10):
                    t = ('arm_whip_tip', 'named_5_tip') if i == 5 else ('arm_hook_head', 'named_10_head'); put(st, arm_show.load(os.path.join(kit if side else old, t[side] + '.bytes')), off + A(0, 0, -L - (.30 if i == 5 else .22)), True)
            sc = st.sc; mid = Vector((.06, 0, -(.25, .30, .30, .10, .36, .42, .50, .16, .42, .62, .34, .46)[i])); size = (1.30, .95, .95, 1.45, 1.15, 1.25, 2.5, 3.7, 1.30, 1.85, 1.05, 2.5)[i]
            d = Vector((1.25, -.20, .42) if i in (6, 11) else (.55, -1.2, .35) if i in (0, 3) else (1.3, -.05, .40) if i == 7 else (1.0, -.85, .40)).normalized()
            cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.type = 'ORTHO'; cam.data.ortho_scale = size; cam.data.clip_end = 100; cam.location = mid + d * 20; cam.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler()
            sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.render.threads_mode = 'FIXED'; sc.render.threads = 4; sc.render.image_settings.file_format = 'PNG'; sc.render.resolution_percentage = 100
            if black:
                wo = bpy.data.worlds.new('w'); sc.world = wo; wo.use_nodes = True; wo.node_tree.nodes['Background'].inputs[0].default_value = (1, 1, 1, 1); m = st.mat('black'); N = m.node_tree.nodes; e = N.new('ShaderNodeEmission'); e.inputs[0].default_value = (0, 0, 0, 1); m.node_tree.links.new(e.outputs[0], N['Material Output'].inputs[0])
                sc.cycles.samples = 4; sc.cycles.use_denoising = False; sc.cycles.max_bounces = 0; sc.view_settings.view_transform = 'Standard'; px = int(110 * size / 1.0 * 1.6); sc.render.resolution_x = px; sc.render.resolution_y = px       # about what it covers ten metres away, shown larger
                sc.render.filepath = os.path.join(folder, 'outline_%02d.png' % i)
            else:
                if night: st.lights(sky=(.030, .034, .075), ground=(.012, .012, .020), sun=.22, sundir=(.3, -.5, .7), strength=1.)
                else: st.lights(sky=(.50, .62, .82), ground=(.34, .31, .27), sun=3.4, sundir=(.5, -.55, .7), strength=1.0)
                if night:          # the eye opens 3.5 times, and the light of a body goes down by that to the power 0.45
                    sc.view_settings.exposure = 1.8
                    for m in bpy.data.materials:
                        if not m.use_nodes or 'Principled BSDF' not in m.node_tree.nodes: continue
                        q = m.node_tree.nodes['Principled BSDF'].inputs['Emission Strength']
                        if q.is_linked: src = q.links[0].from_socket; mu = m.node_tree.nodes.new('ShaderNodeMath'); mu.operation = 'MULTIPLY'; mu.inputs[1].default_value = .57; m.node_tree.links.new(src, mu.inputs[0]); m.node_tree.links.new(mu.outputs[0], q)
                        else: q.default_value *= .57
                sc.cycles.samples = 28; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 5; sc.cycles.transparent_max_bounces = 14; sc.cycles.sample_clamp_indirect = 3; sc.view_settings.view_transform = 'AgX'; sc.view_settings.look = 'AgX - Medium High Contrast'
                sc.render.resolution_x = 820; sc.render.resolution_y = 820; sc.render.filepath = os.path.join(folder, '%s_%02d.png' % ('night' if night else 'day', i))
            bpy.ops.render.render(write_still=True); print('SHOT', sc.render.filepath, flush=True)


def sheet(folder, prefix, cols, out, quality=88):
    """tiles pictures <prefix>_00.png to _11.png into one sheet"""
    import bpy
    tiles = []
    for i in range(12):
        p = os.path.join(folder, '%s_%02d.png' % (prefix, i))
        if not os.path.exists(p): continue
        im = bpy.data.images.load(p); w, h = im.size; a = np.empty(w * h * 4, np.float32); im.pixels.foreach_get(a); tiles.append(a.reshape(h, w, 4)); bpy.data.images.remove(im)
    if not tiles: return
    h = max(t.shape[0] for t in tiles); w = max(t.shape[1] for t in tiles); rows = (len(tiles) + cols - 1) // cols; big = np.ones((rows * h, cols * w, 4), np.float32)
    for k, t in enumerate(tiles): r, c = k // cols, k % cols; y0 = (rows - 1 - r) * h + (h - t.shape[0]) // 2; x0 = c * w + (w - t.shape[1]) // 2; big[y0:y0 + t.shape[0], x0:x0 + t.shape[1]] = t
    im = bpy.data.images.new('sheet', big.shape[1], big.shape[0]); im.pixels.foreach_set(big.ravel()); sc = bpy.context.scene; sc.view_settings.view_transform = 'Standard'; sc.view_settings.look = 'None'; sc.view_settings.exposure = 0; sc.render.image_settings.file_format = 'JPEG'; sc.render.image_settings.quality = quality
    im.save_render(os.path.join(folder, out)); print('SHEET', out, big.shape, flush=True)


def main():
    arg = sys.argv[sys.argv.index('--') + 1:]; a = [x for x in arg if not x.startswith('+')]; opt = {x[1:].split('=')[0]: (x.split('=', 1)[1] if '=' in x else '1') for x in arg if x.startswith('+')}
    ap.Part = Named; ap.PARTS = dict(PARTS); ap.PIVOT.clear(); ap.PIVOT.update(PIVOT); os.makedirs(a[0], exist_ok=True)
    names = [n for n in PARTS if not a[1:] or any(n == q or (q.endswith('*') and n.startswith(q[:-1])) for q in a[1:])]
    if 'skip' not in opt:
        for n in names: ap.make(n, a[0])
    if 'table' in opt: table(opt['table'])
    if 'proof' in opt:
        which = sorted({int(n.split('_')[1]) for n in names}); proof(opt['proof'], a[0], opt.get('old', a[0]), which, 'night' in opt)
    if 'sheet' in opt:
        for prefix, cols, out in (('day', 4, 'sheet_day.jpg'), ('night', 4, 'sheet_night.jpg'), ('outline', 6, 'sheet_outline.jpg')): sheet(opt['sheet'], prefix, cols, out)


if __name__ == '__main__':
    main()
