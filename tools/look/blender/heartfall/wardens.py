"""Run 9, Heartfall: the Wardens. Armoured fighters with closed helmets on the hero's own 62 bones (format LKB1, like the five
merged beings of Run 7), and the one body each pair becomes.
blender -b --factory-startup -t 4 -P wardens.py -- [kaerd gate threnn hunt dask vault | row | sheet:<name> | black]
Soft parts (dark mail, obsidian) are fused into one skin with smooth weights; every hard plate follows ONE bone."""
import os, sys, math, struct, pickle
sys.dont_write_bytecode = True
import numpy as np
ROOT = 'C:/games/NeonSyndicate_LookRevamp'
sys.path.insert(0, ROOT + '/tools/look/blender/stages'); sys.path.insert(0, ROOT + '/tools/look/blender/stages/one')
import bpy
import one_bodies as O
from clay import *
import clay
pets = O.pets
RAW = ROOT + '/Builds/LookTools/run7/one/raw'
WORK = ROOT + '/Builds/wt/story2'
OUT = WORK + '/Assets/NeonSyndicate/Resources/Look/Beasts'
PIC = ROOT + '/Builds/Look/run9/wardens'
SD = O.SD
_v, _f = ball((0, 0, 0), 1, 8, 6); CONV = 1. if (np.cross(_v[_f[:, 1]] - _v[_f[:, 0]], _v[_f[:, 2]] - _v[_f[:, 0]]) * _v[_f].mean(1)).sum() > 0 else -1.
BONE = (.66, .60, .49); BRONZE = (.27, .155, .06); OBSID = (.012, .011, .016); DARKBR = (.085, .06, .035)
GLASS_ = {HIDE: BONE, BELLY: BRONZE, CRYSTAL: (.72, .88, .96), GLOW: (.67, .92, 1.), CLAW: OBSID, ACCENT: DARKBR, MEMBRANE: (.55, .50, .42), MOUTH: (.004, .004, .005), 'scale': 40}
STORM_ = {HIDE: BONE, BELLY: BRONZE, CRYSTAL: (.35, .58, .95), GLOW: (.59, .78, 1.), CLAW: OBSID, ACCENT: DARKBR, MEMBRANE: (.56, .51, .43), MOUTH: (.004, .004, .005), 'scale': 40}
HUNT_ = dict(STORM_); HUNT_[MEMBRANE] = (.20, .33, .60)
VOID_ = {HIDE: (.05, .045, .06), BELLY: (.06, .045, .04), CRYSTAL: (.40, .25, .85), GLOW: (.59, .39, .94), CLAW: OBSID, ACCENT: (.04, .03, .03), MEMBRANE: (.10, .07, .16), MOUTH: (.004, .004, .005), 'scale': 40}


# ---------------------------------------------------------------- small shapes
def orient(V, F, want):
    F = np.array(F); n = np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]]); bad = (n * want).sum(1) * CONV < 0; F[bad] = F[bad][:, ::-1]; return F


def box(c, hx, hy, hz):
    """a block round c with three half edges (vectors)"""
    c = A(*c); hx, hy, hz = A(*hx), A(*hy), A(*hz); V = np.array([c + a * hx + b * hy + d * hz for a in (-1, 1) for b in (-1, 1) for d in (-1, 1)])
    F = [(0, 1, 3), (0, 3, 2), (4, 6, 7), (4, 7, 5), (0, 4, 5), (0, 5, 1), (2, 3, 7), (2, 7, 6), (0, 2, 6), (0, 6, 4), (1, 5, 7), (1, 7, 3)]; return V, orient(V, F, V[np.array(F)].mean(1) - c)


def bar(a, b, w, t, up=(0, 0, 1)):
    """a straight beam from a to b, w wide across, t thick along up"""
    a, b = A(*a), A(*b); d = b - a; u = A(*up); u = unit(u - d * (u @ d) / (d @ d)); x = unit(np.cross(d, u)); return box((a + b) / 2, d / 2, x * w / 2, u * t / 2)


def wrapG(a, b, ra, rb, a0, a1, front=(0, 1, 0), sq=(1, 1), rows=4, cols=7, bulge=0.):
    """a grid bent round the line a to b: angle 0 looks to front, radius ra at a and rb at b"""
    a, b = A(*a), A(*b); d = unit(b - a); f = A(*front); f = unit(f - d * (f @ d)); x = np.cross(f, d); G = np.zeros((rows, cols, 3))
    for i, u in enumerate(np.linspace(0, 1, rows)):
        r = (ra + (rb - ra) * u) * (1 + bulge * math.sin(math.pi * u))
        for j, q in enumerate(np.radians(np.linspace(a0, a1, cols))): G[i, j] = a + (b - a) * u + r * (f * math.cos(q) * sq[1] + x * math.sin(q) * sq[0])
    return G


def board(x0, x1, z0, z1, y, bend, rows, cols, clip=0., fwd=1.):
    """an upright board that looks forward (y), bent back at its sides, with cut upper corners"""
    G = np.zeros((rows, cols, 3)); xc = (x0 + x1) / 2; hw = (x1 - x0) / 2
    for i, v in enumerate(np.linspace(0, 1, rows)):
        for j, u in enumerate(np.linspace(-1, 1, cols)): top = z1 - clip * max(0, abs(u) - .55) / .45; G[i, j] = (xc + u * hw, y - fwd * bend * u * u, z0 + (top - z0) * v)
    return G


def grow(G, e):
    """the same grid with its border pushed outwards by e"""
    H = G.copy(); H[0] += unit(G[0] - G[1]) * e; H[-1] += unit(G[-1] - G[-2]) * e; H[:, 0] += unit(G[:, 0] - G[:, 1]) * e; H[:, -1] += unit(G[:, -1] - G[:, -2]) * e; return H


def slab(G, t, away, inner=False):
    """a plate from a grid: its face (pushed out by t, away from the point), its rim and, if asked, its back; and the loop of its border"""
    m_, n_ = G.shape[:2]; N = unit(np.cross(np.gradient(G, axis=0), np.gradient(G, axis=1)))
    if ((G - A(*away)) * N).sum() < 0: N = -N
    Ov = (G + N * t).reshape(-1, 3); Iv = G.reshape(-1, 3).copy(); F = np.array([f for i in range(m_ - 1) for j in range(n_ - 1) for f in ((i * n_ + j, i * n_ + j + 1, (i + 1) * n_ + j + 1), (i * n_ + j, (i + 1) * n_ + j + 1, (i + 1) * n_ + j))]); Nf = N.reshape(-1, 3)[F].mean(1)
    per = [(0, j) for j in range(n_)] + [(i, n_ - 1) for i in range(1, m_)] + [(m_ - 1, j) for j in range(n_ - 2, -1, -1)] + [(i, 0) for i in range(m_ - 2, 0, -1)]; k = len(per); idx = np.array([i * n_ + j for i, j in per])
    od = np.array([G[i, j] - G[1 if i == 0 else m_ - 2 if i == m_ - 1 else i, 1 if j == 0 else n_ - 2 if j == n_ - 1 else j] for i, j in per]); Vr = np.concatenate([Ov[idx], Iv[idx]]); Fr = np.array([f for a in range(k) for f in ((a, (a + 1) % k, k + (a + 1) % k), (a, k + (a + 1) % k, k + a))]); wr = np.repeat((od + np.roll(od, -1, 0)) / 2, 2, 0)
    out = [(Ov, orient(Ov, F, Nf)), (Vr, orient(Vr, Fr, wr))]
    if inner: out.append((Iv, orient(Iv, F, -Nf)))
    return out, Ov[idx]


def unpose(P, M):
    """from the place in a pose back to the rest place of one bone (M: 3 by 4 of that bone, game axes)"""
    g = np.asarray(P, float)[..., [0, 2, 1]]; r = (g - M[:, 3]) @ np.linalg.inv(M[:, :3]).T; return r[..., [0, 2, 1]]


def pose_at(P, M): g = np.asarray(P, float)[..., [0, 2, 1]]; r = g @ M[:, :3].T + M[:, 3]; return r[..., [0, 2, 1]]


class Smith:
    """puts hard parts on one bone; xf moves them first (from a pose back to rest)"""

    def __init__(s, m, bone, xf=None): s.m = m; s.bone = bone; s.xf = xf

    def put(s, vf, slot, kind, smooth=True, edge=.5):
        V = np.asarray(vf[0], float); V = s.xf(V) if s.xf else V; s.m.put((V, np.asarray(vf[1])), slot, kind, wt=s.m.bone(s.bone, len(V)), smooth=smooth, edge=edge)

    def plate(s, G, t, slot, kind, away, inner=False, trim=0., trimslot=None, bed=0., glow=0.):
        parts, loop = slab(G, t, away, inner)
        for i, vf in enumerate(parts): s.put(vf, slot, kind, edge=.5 if i != 1 else .8)
        if trim: s.put(tube(np.concatenate([loop, loop[:1]]), trim, 4, ends=False), trimslot if trimslot is not None else (BELLY if slot != BELLY else ACCENT), IRON)
        if bed:
            pb, lp = slab(grow(G, bed), t * .4, away)
            for vf in pb: s.put(vf, CRYSTAL, GROWN, edge=.9)
            if glow: s.put(tube(np.concatenate([lp, lp[:1]]), glow, 4, ends=False), GLOW, LIGHT)

    def ring(s, c, axis, R, r, slot=BELLY, kind=IRON, n=14, sq=(1, 1)):
        u, w, d = frame(axis); q = np.linspace(0, 2 * math.pi, n + 1); s.put(tube(A(*c) + R * (np.cos(q)[:, None] * u * sq[0] + np.sin(q)[:, None] * w * sq[1]), r, 4, ends=False), slot, kind)


def recolour(m, n0, slot, kind):
    """what the shared body put as bare hide (hands, cuffs, wing arms) becomes armour"""
    for q in m.hard[n0:]:
        if q['slot'][0] == HIDE: q['slot'][:] = slot; q['kind'][:] = kind


def hangw(m, V):
    """a hanging strip: chest at the top, hips below"""
    z = np.asarray(V)[:, 2]; wc = np.clip((z - 1.18) / .22, 0, 1); wh = np.clip((1.12 - z) / .16, 0, 1); Wt = np.zeros((len(z), len(m.names))); Wt[:, m.names.index('Chest')] = wc; Wt[:, m.names.index('Hips')] = wh; Wt[:, m.names.index('Spine')] = 1 - wc - wh; return Wt


# ---------------------------------------------------------------- the heavy warden (Kaerd, the Shut Gate)
def heavy(m, p, k=1., loose=True):
    """bone stone plates with bronze rims over dark mail; the two chest plates and the two shoulders are bronze on a bed of pale crystal"""
    sx, ax, tx, ar, bk, lg, rx = p['sx'], p['ax'], p['tx'], p['ar'], p['bk'], p['lg'], p['rx']; ex = rx + .04; ey = .165 * bk + .04; C = Smith(m, 'Chest'); Sp = Smith(m, 'Spine'); H = Smith(m, 'Hips'); mid = (0, 0, 1.4)
    for s in (-1, 1): C.plate(wrapG((0, -.01, 1.24), (0, -.01, 1.57), 1, .80, s * 5, s * 80, sq=(ex, ey), rows=5, cols=6, bulge=.07), .024, BELLY, IRON, mid, trim=.007, bed=.024, glow=.0032)
    C.plate(wrapG((0, -.01, 1.24), (0, -.01, 1.58), 1, .84, 100, 260, sq=(ex, ey + .02), rows=5, cols=9, bulge=.06), .022, HIDE, STONE, mid, trim=.007)
    C.plate(wrapG((0, .01, 1.56), (0, .02, 1.66), .20 * k, .135 * k, -178, 178, rows=3, cols=13), .016, HIDE, STONE, (0, 0, 1.6), trim=.006)
    wx = min(.122 * bk, rx) + .035; wy = .098 * bk + .04
    for z0, z1, e in ((1.03, 1.13, 0.), (1.12, 1.225, .012)): Sp.plate(wrapG((0, 0, z0), (0, 0, z1), 1, 1.04, -176, 176, sq=(wx + e, wy + e), rows=3, cols=15), .014, HIDE, STONE, (0, 0, 1.1), trim=.005 if e else 0.)
    hx = tx + min(.094 * lg, sx - .05 - tx) + .05; hy = .118 * bk + .075
    for a in (-152, -90, -30, 30, 90, 152): H.plate(wrapG((0, -.01, .76), (0, -.01, 1.035), 1.16, .98, a - 27, a + 27, sq=(hx, hy), rows=4, cols=4), .02, HIDE, STONE, (0, 0, .9), trim=.006)
    H.plate(wrapG((0, -.01, .62), (0, -.01, 1.04), 1.12, 1.0, -11, 11, sq=(hx + .025, hy + .025), rows=4, cols=3), .018, BELLY, IRON, (0, 0, .9), trim=.005)
    H.ring((0, -.01, 1.03), (0, 0, 1), 1., .017, BELLY, IRON, 16, (hx + .005, hy + .005))
    for s in (-1, 1):
        U = Smith(m, 'UpperArm.' + SD(s)); Fa = Smith(m, 'Forearm.' + SD(s)); T = Smith(m, 'Thigh.' + SD(s)); Sh = Smith(m, 'Shin.' + SD(s)); Ft = Smith(m, 'Foot.' + SD(s)); sh = A(s * (sx + .015), 0, 1.50)
        U.plate(wrapG(sh + A(0, -.155 * k, 0), sh + A(0, .155 * k, 0), .165 * k, .165 * k, -100, 80, front=(s * .5, 0, 1), rows=4, cols=6, bulge=.10), .026, BELLY, IRON, sh, trim=.008, bed=.022 if loose else 0., glow=.0032 if loose else 0.)
        U.plate(wrapG(sh + A(0, -.12 * k, -.01), sh + A(0, .12 * k, -.01), .205 * k, .205 * k, 35, 100, front=(s * .5, 0, 1), rows=3, cols=4), .018, HIDE, STONE, sh, trim=.006)
        U.plate(wrapG((s * ax, 0, 1.27), (s * ax, 0, 1.42), .066 * ar + .018, .070 * ar + .022, -125, 125, front=(s, 0, 0), rows=3, cols=7), .014, HIDE, STONE, (s * ax, 0, 1.35))
        Fa.put(ball((s * ax, -.035, 1.225), (.052 * ar, .058 * ar, .060 * ar), 10, 6), BELLY, IRON)
        Fa.plate(wrapG((s * sx, 0, 1.0), (s * ax, 0, 1.19), .048 * ar + .016, .060 * ar + .020, -178, 178, front=(s, 0, 0), rows=3, cols=13), .015, HIDE, STONE, (s * sx, 0, 1.1), trim=.0055)
        T.plate(wrapG((s * tx, 0, .56), (s * (tx + .01), 0, .87), .072 * lg + .020, min(.094 * lg, sx - .05 - tx) + .028, -118, 118, front=(s * .35, 1, 0), rows=4, cols=8, bulge=.04), .016, HIDE, STONE, (s * tx, 0, .7), trim=.0055)
        Sh.put(ball((s * tx, .052, .485), (.066 * lg, .060 * lg, .078 * lg), 10, 6), BELLY, IRON)
        Sh.plate(wrapG((s * tx, 0, .11), (s * tx, 0, .43), .045 * lg + .018, .063 * lg + .020, -178, 178, rows=4, cols=13, bulge=.05), .016, HIDE, STONE, (s * tx, 0, .3), trim=.0055)
        Ft.put(ball((s * tx, .065, .058), (.066 * lg, .155, .062), 10, 6), HIDE, STONE); Ft.put(ball((s * tx, .17, .05), (.058 * lg, .06, .05), 8, 5), BELLY, IRON)


def bucket(m, c, k=1.):
    """a flat topped helm with one slit of light and a brow plate"""
    Hd = Smith(m, 'Head'); a = math.radians(22.5); up = (math.sin(a), math.cos(a), 0); R = np.array([.085, .126, .138, .143, .137]) * k
    Hd.put(tube([c + A(0, 0, z * k) for z in (-.20, -.175, -.04, .125, .15)], R, 8, (1, 1), up), HIDE, STONE, smooth=False)
    Hd.put(tube([c + A(0, 0, .118 * k), c + A(0, 0, .162 * k)], .152 * k, 8, (1, 1), up), BELLY, IRON, smooth=False)
    Hd.put(tube([c + A(0, 0, -.185 * k), c + A(0, 0, -.150 * k)], .140 * k, 8, (1, 1), up), BELLY, IRON, smooth=False)
    y = .1385 * k * math.cos(a); Hd.put(box(c + A(0, y - .002, .022 * k), (.050 * k, 0, 0), (0, .004, 0), (0, 0, .017 * k)), MOUTH, WETBLACK, smooth=False); Hd.put(box(c + A(0, y + .001, .022 * k), (.046 * k, 0, 0), (0, .004, 0), (0, 0, .0065 * k)), GLOW, LIGHT, smooth=False)
    for s in (-1, 1): Hd.put(box(c + A(s * .088 * k, y - .036 * k, .022 * k), (.030 * k * .7, -s * .030 * k * .7, 0), (.004 * .7, s * .004 * .7, 0), (0, 0, .0065 * k)), GLOW, LIGHT, smooth=False)
    G = np.array([[c + A(.146 * k * math.sin(q), .146 * k * math.cos(q), z * k) for q in np.radians([-67.5, -22.5, 22.5, 67.5])] for z in (.048, .09, .132)]); Hd.plate(G, .014 * k, BELLY, IRON, c, trim=.005, trimslot=ACCENT, bed=.014, glow=.003)
    return Hd


def ramhorn(m, c, s, k):
    T = np.linspace(0, 1, 22); th = np.radians(-35 + 410 * T); Rr = .155 * k * (1 - .5 * T); P = np.stack([c[0] + s * (.095 * k + .23 * k * T ** 1.3), c[1] - .03 - Rr * np.sin(th), c[2] + .03 * k + Rr * np.cos(th) - .07 * k * T], 1)
    Hd = Smith(m, 'Head'); Hd.put(tube(P, .060 * k * (1 - T) ** .75 + .004, 8), HIDE, HORN)
    for i in (2, 5, 8, 11, 14): d = P[i + 1] - P[i - 1]; Hd.ring(P[i], d, (.060 * k * (1 - T[i]) ** .75 + .004) * 1.08, .006 * k, BELLY, IRON, 10)


def shield(m, ps):
    """Kaerd's tower shield on the left forearm: upright in front of his left side in the pose 'ready'"""
    i = m.names.index('Forearm.L'); M = ps['ready'][i]; xf = lambda V: unpose(V, M); S = Smith(m, 'Forearm.L', xf); el = pose_at(m.b['Forearm.L'], M); wr = pose_at(m.b['Hand.L'], M); xc = (el[0] + wr[0]) / 2 - .08; yf = max(el[1], wr[1]) + .15; hw = .525; bend = .11; back = (xc, yf - 2, 1.)
    S.plate(board(xc - hw, xc + hw, .03, 1.96, yf, bend, 9, 7, clip=.09), .045, HIDE, STONE, back, inner=True, trim=.019)
    f = .70; S.plate(board(xc - hw * f, xc + hw * f, .30, 1.70, yf + .045, bend * f * f, 7, 5, clip=.06), .026, CRYSTAL, GROWN, back, trim=.010, trimslot=BELLY, bed=.030, glow=.005)
    lp = slab(board(xc - hw * .93, xc + hw * .93, .08, 1.905, yf + .047, bend * .93 ** 2, 9, 7, clip=.085), .0, back)[1]; S.put(tube(np.concatenate([lp, lp[:1]]), .0038, 4, ends=False), GLOW, LIGHT)
    for z in (.60, 1.40):
        S.plate(board(xc - hw * .80, xc + hw * .80, z - .045, z + .045, yf + .071, bend * .64, 2, 7), .018, HIDE, STONE, back, trim=.0)
        for u in (-.7, -.35, 0, .35, .7): S.put(box((xc + u * hw * .8, yf + .071 + .02 - bend * .64 * u * u, z), (.016, 0, 0), (0, .012, 0), (0, 0, .016)), BELLY, IRON, smooth=False)
    S.put(bar((xc, yf + .07, .36), (xc, yf + .07, 1.64), .05, .03, (0, 1, 0)), ACCENT, IRON, smooth=False)
    for q in (el, wr): yb = yf - bend * ((q[0] - xc) / hw) ** 2; S.put(bar((q[0], q[1] - .02, q[2]), (q[0], yb + .01, q[2]), .07, .07), BELLY, IRON, smooth=False)
    S.put(bar(el + A(0, yf - el[1] - .03, -.05), wr + A(0, yf - wr[1] - .03, .05), .05, .03, (0, 1, 0)), ACCENT, IRON, smooth=False)


def doors(m, ps):
    """the Shut Gate's two door leaves, one on each forearm: closed side by side in the pose 'ready', light in the gap"""
    for s in (-1, 1):
        i = m.names.index('Forearm.' + SD(s)); M = ps['ready'][i]; S = Smith(m, 'Forearm.' + SD(s), (lambda M_: lambda V: unpose(V, M_))(M)); el = pose_at(m.b['Forearm.' + SD(s)], M); wr = pose_at(m.b['Hand.' + SD(s)], M); yf = .50; x0, x1 = sorted((s * .014, s * .505)); back = ((x0 + x1) / 2, yf - 2, 1.3); z0, z1 = .73, 1.95
        G = board(x0, x1, z0, z1, yf, .0, 8, 5); u = np.abs(G[:, :, 0]) / .505; G[:, :, 2] = z0 + (G[:, :, 2] - z0) * (1 - .17 * u ** 2)[:, :]; G[:, :, 1] -= .05 * u ** 2
        S.plate(G, .05, HIDE, STONE, back, inner=True, trim=.016)
        for zc in (z0 + .41, z0 + .80):
            g2 = board(x0 + .004, x1 - .004, zc - .04, zc + .04, yf + .052, 0., 2, 5); g2[:, :, 1] -= .05 * (np.abs(g2[:, :, 0]) / .505) ** 2; S.plate(g2, .02, BELLY, IRON, back)
            for xx in np.linspace(x0 + .05, x1 - .05, 4): S.put(box((xx, yf + .075 - .05 * (abs(xx) / .505) ** 2, zc), (.014, 0, 0), (0, .01, 0), (0, 0, .014)), ACCENT, IRON, smooth=False)
        for zc, hh in ((z0 + .20, .11), (z0 + .605, .10), (z0 + 1.0, .10)):
            g2 = board(x0 + .10, x1 - .10, zc - hh, zc + hh, yf + .05, 0., 2, 3); g2[:, :, 1] -= .05 * (np.abs(g2[:, :, 0]) / .505) ** 2; S.plate(g2, .024, CRYSTAL, GROWN, back, trim=.008, bed=.022, glow=.005)
        S.put(bar((s * .007, yf + .022, z0 + .01), (s * .007, yf + .022, z1 - .01), .05, .012, (s, 0, 0)), GLOW, LIGHT, smooth=False)
        for q in (el, wr): S.put(bar((q[0], q[1] - .02, q[2]), (q[0], yf - .03, q[2]), .08, .08), BELLY, IRON, smooth=False)
        S.put(bar((el[0], yf - .02, el[2] - .06), (wr[0], yf - .02, wr[2] + .06), .06, .03, (0, 1, 0)), ACCENT, IRON, smooth=False)


def mail(kind):
    def slots(cc, n, jaw): return np.full(len(cc), CLAW), np.full(len(cc), kind)
    return slots


def kaerd(m, ps):
    p = dict(bk=1.34, ar=1.32, lg=1.30, nk=1.3, fist=1.2, cover=IRON); n0 = len(m.hard); c = O.body(m, p); recolour(m, n0, ACCENT, IRON); heavy(m, p, 1.); bucket(m, c, 1.); shield(m, ps); return dict(p=p, slots=mail(SCALES), mus=.5)


def gate(m, ps):
    p = dict(bk=1.50, ar=1.55, lg=1.45, nk=1.5, fist=1.35, cover=IRON); n0 = len(m.hard); c = O.body(m, p); recolour(m, n0, ACCENT, IRON); heavy(m, p, 1.18); bucket(m, c, 1.12)
    for s in (-1, 1): ramhorn(m, c, s, 1.5)
    C = Smith(m, 'Chest'); C.put(bar((0, .165 * p['bk'] + .058, 1.25), (0, .165 * p['bk'] + .050, 1.55), .030, .02, (0, 1, 0)), GLOW, LIGHT, smooth=False)
    C.plate(wrapG((0, -.06, 1.36), (0, -.06, 1.72), .24, .13, 150, 210, sq=(1, 1), rows=4, cols=5, bulge=.25), .03, HIDE, STONE, (0, 0, 1.5), trim=.008)
    doors(m, ps); return dict(p=p, slots=mail(SCALES), mus=.5)


# ---------------------------------------------------------------- the thin warden (Nhalia Threnn, the Long Hunt)
def thin(m, p):
    """obsidian limbs in dark bronze wire: a ribbed breast, long splints, rings, spikes at elbow, knee and shoulder"""
    sx, ax, tx, ar, bk, lg, rx = p['sx'], p['ax'], p['tx'], p['ar'], p['bk'], p['lg'], p['rx']; ex = rx + .022; ey = .165 * bk + .024; C = Smith(m, 'Chest'); Sp = Smith(m, 'Spine'); H = Smith(m, 'Hips'); mid = (0, 0, 1.4)
    C.plate(wrapG((0, -.01, 1.26), (0, -.01, 1.585), .92, .78, -78, 78, sq=(ex, ey), rows=5, cols=9, bulge=.06), .014, ACCENT, IRON, mid, trim=.005, trimslot=BELLY)
    C.put(bar((0, ey * .93 + .012, 1.27), (0, ey * .80 + .012, 1.57), .016, .012, (0, 1, 0)), GLOW, LIGHT, smooth=False)
    for z in (1.31, 1.38, 1.45, 1.52): C.ring((0, -.01, z), (0, 0, 1), 1., .0055, BELLY, IRON, 16, (ex + .018, ey + .020))
    C.plate(wrapG((0, .01, 1.56), (0, .03, 1.70), .125, .085, -178, 178, rows=3, cols=11), .010, ACCENT, IRON, (0, 0, 1.6), trim=.004, trimslot=BELLY)
    wx = min(.122 * bk, rx) + .016; wy = .098 * bk + .018
    for z in (1.05, 1.10, 1.15, 1.20): Sp.ring((0, 0, z), (0, 0, 1), 1., .0055, BELLY, IRON, 14, (wx, wy))
    hx = tx + .094 * lg + .03; hy = .118 * bk + .05
    for a in (-90, 90, -32, 32): H.plate(wrapG((0, -.01, .70 if abs(a) > 60 else .80), (0, -.01, 1.03), 1.08, .98, a - 20, a + 20, sq=(hx, hy), rows=4, cols=3), .012, ACCENT, IRON, (0, 0, .9), trim=.004, trimslot=BELLY)
    H.ring((0, -.01, 1.02), (0, 0, 1), 1., .009, BELLY, IRON, 14, (hx * .98, hy * .98))
    for s in (-1, 1):
        U = Smith(m, 'UpperArm.' + SD(s)); Fa = Smith(m, 'Forearm.' + SD(s)); T = Smith(m, 'Thigh.' + SD(s)); Sh = Smith(m, 'Shin.' + SD(s)); Ft = Smith(m, 'Foot.' + SD(s)); sh = A(s * (sx + .01), 0, 1.51)
        U.plate(wrapG(sh + A(0, -.085, 0), sh + A(0, .085, 0), .098, .098, -95, 70, front=(s * .5, 0, 1), rows=3, cols=6, bulge=.10), .012, ACCENT, IRON, sh, trim=.004, trimslot=BELLY)
        U.put(clay.claw(sh + A(s * .05, -.01, .07), (s * .75, -.25, 1), (s, 0, -.3), .26, .024, 6, .25), CLAW, HORN)
        U.plate(wrapG((s * ax, 0, 1.27), (s * ax, 0, 1.43), .066 * ar + .012, .068 * ar + .014, -40, 40, front=(s, 0, 0), rows=3, cols=3), .009, ACCENT, IRON, (s * ax, 0, 1.35))
        for z in (1.29, 1.35, 1.41): U.ring((s * ax, 0, z), (0, 0, 1), .066 * ar + .010, .0045, BELLY, IRON, 10)
        Fa.put(clay.claw((s * ax, -.045, 1.215), (s * .15, -1, .25), (0, 0, -1), .17, .020, 6, .3), CLAW, HORN)
        Fa.plate(wrapG((s * sx, 0, 1.0), (s * ax, 0, 1.19), .046 * ar + .012, .058 * ar + .014, -55, 55, front=(s, -.3, 0), rows=3, cols=4), .010, ACCENT, IRON, (s * sx, 0, 1.1), trim=.004, trimslot=BELLY)
        for z in (1.02, 1.07, 1.12, 1.17): Fa.ring((s * (sx + (ax - sx) * (z - 1.0) / .19), 0, z), (0, 0, 1), .05 * ar + .012, .0045, BELLY, IRON, 10)
        T.plate(wrapG((s * tx, 0, .55), (s * (tx + .01), 0, .88), .070 * lg + .012, .092 * lg + .014, -40, 40, front=(s * .5, 1, 0), rows=4, cols=4), .010, ACCENT, IRON, (s * tx, 0, .7), trim=.004, trimslot=BELLY)
        for z in (.58, .66, .74, .82): T.ring((s * (tx + .005), .002, z), (0, 0, 1), .066 * lg + .012 + (.094 - .066) * lg * (z - .5) / .39, .0045, BELLY, IRON, 12)
        Sh.put(clay.claw((s * tx, .055, .47), (0, .55, 1), (0, 1, 0), .16, .022, 6, .3), CLAW, HORN)
        Sh.plate(wrapG((s * tx, 0, .11), (s * tx, 0, .44), .044 * lg + .012, .060 * lg + .013, -60, 60, rows=4, cols=5, bulge=.04), .010, ACCENT, IRON, (s * tx, 0, .3), trim=.004, trimslot=BELLY)
        for z in (.15, .22, .29, .36): Sh.ring((s * tx, 0, z), (0, 0, 1), .046 * lg + .012 + .016 * lg * (z - .1) / .36, .0045, BELLY, IRON, 10)
        Ft.put(ball((s * tx, .07, .052), (.050 * lg, .15, .05), 10, 6), ACCENT, IRON); Ft.put(clay.claw((s * tx, .17, .06), (0, 1, .1), (0, 0, 1), .10, .03, 6, .2), CLAW, HORN)


def needle(m, c, L=.47, sweep=.10, fins=False):
    """a narrow helm drawn up to a point, one line of light down its face"""
    Hd = Smith(m, 'Head'); zs = np.array([-.19, -.14, -.02, .09, .20, .32, L]); R = np.array([.062, .086, .097, .084, .056, .030, .003]); P = np.array([c + A(0, -sweep * max(0, z) ** 2 / L ** 2, z) for z in zs])
    Hd.put(tube(P, R, 10, (.84, 1.10)), ACCENT, IRON)
    Hd.put(tube([P[i] + A(0, R[i] * 1.10 + .0015, 0) for i in range(1, 7)], .0055, 4), GLOW, LIGHT)
    for i in (1, 2, 3, 4): Hd.ring(P[i], (0, 0, 1), R[i] * 1.02, .0045, BELLY, IRON, 12, (.84, 1.10))
    if fins:
        for s in (-1, 1): Hd.put(leaf(c + A(s * .07, -.03, .02), (s * .45, -1, .55), (0, 0, 1), .40, .05, .05, .1), ACCENT, IRON); Hd.put(clay.claw(c + A(s * .06, -.02, .10), (s * .3, -1, .8), (0, 0, -1), .34, .02, 6, .3), CLAW, HORN)
    return P, R


def mantle(m, p, n=7, top=1.585, length=1.22, width=.078, spread=.215, fall=.30):
    """a mantle in strips of thin bone stone scales hanging from a yoke over the shoulders"""
    bk = p['bk']; y0 = -(.165 * bk + .035); C = Smith(m, 'Chest'); C.put(tube([(x, y0 + .012 + .03 * abs(x) / spread, top + .012 - .03 * (abs(x) / spread) ** 2) for x in np.linspace(-spread - .05, spread + .05, 9)], .016, 6), BELLY, IRON)
    for i in range(n):
        f = (i - (n - 1) / 2) / max(1, (n - 1) / 2); L = length * (1 - .20 * abs(f)) * (1.0 if i % 2 == 0 else .88); rows = 12; G = np.zeros((rows, 3, 3))
        for a, u in enumerate(np.linspace(0, 1, rows)):
            z = top - .03 * f * f - L * u; x = f * spread * (1 + .45 * u); y = y0 + .03 * abs(f) - fall * u ** 2.3 - .012 * (i % 2); w = width / 2 * (1 - .92 * u ** 5); G[a] = [(x - w, y + .012, z), (x, y, z), (x + w, y + .012, z)]
        V, F = sheet(G, .0035); m.put((V, F), MEMBRANE, SCALES, wt=hangw(m, V))


def blades(m, L=1.26, sign=1.):
    """two long needle blades in the fists: they leave the fist on the thumb side (sign = -1: on the little finger's side)"""
    b = m.b
    for s in (-1, 1):
        S = SD(s); Hd = Smith(m, 'Hand.' + S); i1, l1 = b['Index.1.' + S], b['Little.1.' + S]; d = unit(i1 - l1) * sign; c0 = (i1 + l1) / 2 + A(-s * .022, 0, .012); x = unit(np.cross(d, A(s, 0, 0))); t = np.array([.03, .10, .5, .88, 1.]) * L; Rr = np.array([.010, .026, .021, .014, .0015]); P = np.array([c0 + d * q for q in t])
        Hd.put(tube(P, Rr, 4, (1, .24), up=A(s, 0, 0)), CLAW, WETBLACK)
        for e in (-1, 1): Hd.put(tube(P + x[None] * (Rr * 1.03 * e)[:, None], .0032, 3), GLOW, LIGHT)
        Hd.put(bar(c0 + d * .035 - x * .045, c0 + d * .035 + x * .045, .018, .018, d), BELLY, IRON, smooth=False); Hd.put(tube([c0 - d * .10, c0 + d * .04], [.006, .011], 6), ACCENT, IRON); Hd.put(ball(c0 - d * .105, .014, 8, 5), BELLY, IRON)
    Fa = Smith(m, 'Forearm.L'); w = b['Hand.L'] + A(-.03, 0, .04); Fa.put(gem(w, (-1, 0, .2), .016, .05, m.g, sides=4, chips=0), GLOW, GROWN, edge=.9); Fa.ring(w + A(-.01, 0, 0), (1, 0, 0), .024, .004, GLOW, LIGHT, 8)


def threnn(m, ps):
    p = dict(bk=.84, ar=.80, lg=.88, nk=.78, fist=.9, cover=IRON); n0 = len(m.hard); c = O.body(m, p); recolour(m, n0, ACCENT, IRON); thin(m, p); needle(m, c); mantle(m, p); blades(m); return dict(p=p, slots=mail(CHITIN), mus=.3)


def hunt(m, ps):
    p = dict(bk=.96, ar=.90, lg=1.0, nk=.85, fist=1.0, cover=IRON); n0 = len(m.hard); c = O.body(m, p); b = m.b; g = m.g
    P, R = O.tail(m, [.060, .052, .042, .033, .025, .018, .012, .006]); old = O.TIP; O.TIP = A(1.84, -.62, 1.52)
    for s in (-1, 1): O.wing(m, s, [.036, .030, .024, .016, .005], [0, .12, .4, .7, .9, 1], [.26, .46, .78, .82, .5, .03], ribs=(.2, .4, .6, .8), scal=.40, ribr=.011, ribslot=ACCENT, ribkind=IRON, lean=.26, glow=(.1, .3, .5, .7, .9))
    O.TIP = old; recolour(m, n0, ACCENT, IRON); thin(m, p); needle(m, c, .56, .20, fins=True); mantle(m, p, 5, 1.585, .50, .07, .17, .10)
    for s in (-1, 1):
        for fn in ('Index', 'Middle', 'Ring', 'Little', 'Thumb'):
            q = [b['%s.%d.%s' % (fn, i, SD(s))] for i in (1, 2, 3)]; d = unit(q[2] - q[1]); tip = q[2] + d * np.linalg.norm(q[2] - q[1]) * .7; Smith(m, '%s.3.%s' % (fn, SD(s))).put(clay.claw(tip, d, (s, -.4 if fn != 'Thumb' else .6, 0), .46 if fn != 'Thumb' else .30, .013, 6, .22), CLAW, WETBLACK)
    J = [b['Tail.%d' % i] for i in range(1, 7)]
    for i in range(6): d = (J[i + 1] if i < 5 else O.TEND) - J[i]; Smith(m, 'Tail.%d' % (i + 1)).ring(J[i] + d * .5, d, float(np.interp(i + .5, range(8), [.060, .052, .042, .033, .025, .018, .012, .006])) + .008, .005, BELLY, IRON, 10)
    T6 = Smith(m, 'Tail.6'); e = P[-1]; d = unit(P[-1] - P[-3]); T6.put(gem(e - d * .03, d, .030, .26, g, sides=4, chips=0), GLOW, GROWN, edge=.9)
    for s in (-1, 1): T6.put(clay.claw(e, d * .5 + A(s * 1., 0, .1), -d, .16, .016, 6, .5), CLAW, HORN)
    Smith(m, 'Hand.R').put(gem(b['Hand.R'] + A(.035, 0, -.06), (1, 0, 0), .016, .05, g, sides=4, chips=0), GLOW, GROWN, edge=.9)
    return dict(p=p, slots=mail(CHITIN), mus=.4)


# ---------------------------------------------------------------- the hunched warden (Orrun Dask, the Low Vault)
DARK = {(HIDE, STONE): (ACCENT, IRON)}


def remap(m, n0, table):
    for q in m.hard[n0:]:
        k = (int(q['slot'][0]), int(q['kind'][0]) % 32)
        if k in table: q['slot'][:] = table[k][0]; q['kind'][:] = table[k][1]


def hunch(m, p, k=1., crystals=False):
    """the hump: three lames of black bronze over the back, higher than the head, light under each edge"""
    C = Smith(m, 'Chest'); mid = A(0, -.20, 1.56); m.soft.append(ball(mid, (.33 * k, .27 * k, .33 * k))); a = mid - A(.30 * k, 0, 0); e = mid + A(.30 * k, 0, 0)
    for q0, q1, r in ((38, -18, .352), (-12, -66, .342), (-60, -120, .332)):
        G = wrapG(a, e, r * k, r * k, q0, q1, front=(0, 0, 1), rows=5, cols=5, bulge=.05); C.plate(G, .03, ACCENT, IRON, mid, trim=.009, trimslot=BELLY); C.put(tube(G[:, -1] + unit(G[:, -1] - mid) * .010, .006, 4), GLOW, LIGHT)
    if crystals:
        for x, y, z, h in ((0, -.30, .36, .34), (-.16, -.36, .28, .26), (.17, -.34, .30, .28), (.05, -.46, .16, .22), (-.08, -.12, .40, .20)): m.burst(mid + A(x, y + .20, z) * k, (x * 2, y, 1), .030 * k, h * k, 3, .8, CRYSTAL, 'Chest')


def dial(m, c, k=1.):
    """a low round helm sunk between the shoulders: a black face with one ring of light"""
    Hd = Smith(m, 'Head'); Hd.put(ball(c + A(0, 0, -.02), (.128 * k, .148 * k, .125 * k), 12, 8), ACCENT, IRON); Hd.put(tube([c + A(0, .09 * k, -.03), c + A(0, .156 * k, -.03)], [.088 * k, .074 * k], 10), CLAW, WETBLACK, smooth=False)
    Hd.ring(c + A(0, .158 * k, -.03), (0, 1, 0), .048 * k, .0045, GLOW, LIGHT, 12); Hd.put(box(c + A(0, .158 * k, -.03), (.0045, 0, 0), (0, .004, 0), (0, 0, .030 * k)), GLOW, LIGHT, smooth=False)
    Hd.plate(wrapG(c + A(0, -.01, -.16 * k), c + A(0, -.01, -.03), .175 * k, .155 * k, -178, 178, rows=3, cols=11), .014, ACCENT, IRON, c, trim=.005, trimslot=BELLY)
    Hd.put(tube([c + A(0, .06 * k, .10 * k), c + A(0, -.02, .125 * k), c + A(0, -.13 * k, .07 * k)], [.012, .02, .012], 5), BELLY, IRON)


def hook(m, p, s=1, k=1.):
    """one huge hook for a hand: a sickle of obsidian from the fist, light on its inside"""
    sx, ax, ar = p['sx'], p['ax'], p['ar']; Fa = Smith(m, 'Forearm.' + SD(s)); Hn = Smith(m, 'Hand.' + SD(s)); U = Smith(m, 'UpperArm.' + SD(s))
    Fa.plate(wrapG((s * sx, 0, .965), (s * ax, 0, 1.21), .078 * ar * k, .098 * ar * k, -178, 178, front=(s, 0, 0), rows=4, cols=13, bulge=.12), .024, ACCENT, IRON, (s * sx, 0, 1.1), trim=.008, trimslot=BELLY)
    U.plate(wrapG((s * ax, 0, 1.25), (s * ax, 0, 1.46), .085 * ar * k, .095 * ar * k, -150, 150, front=(s, 0, 0), rows=3, cols=9, bulge=.10), .022, ACCENT, IRON, (s * ax, 0, 1.35), trim=.007, trimslot=BELLY)
    P0 = np.array([(0, -.02, 0.), (0, -.08, .17), (0, -.05, .35), (0, .09, .48), (0, .27, .49), (0, .41, .39), (0, .47, .22)]) * k; P0 = np.stack([np.full(len(P0), s * sx), P0[:, 1], .95 - P0[:, 2]], 1); P, R = curve(P0, np.array([.070, .085, .082, .072, .056, .036, .005]) * k, 4)
    Hn.put(tube(P, R, 8, (1., .30), up=A(s, 0, 0)), CLAW, WETBLACK); cen = A(s * sx, .17 * k, .95 - .20 * k); Hn.put(tube([P[i] + unit(cen - P[i]) * R[i] * .98 for i in range(3, len(P) - 1)], .006, 4), GLOW, LIGHT)
    Hn.put(tube([(s * sx, -.01, .97), (s * sx, -.02, .86)], [.075 * k, .09 * k], 8), BELLY, IRON, smooth=False)


def chestmaw(m, c0, R, bone='Chest'):
    """a round maw: a bronze ring, teeth pointing in, a black throat with light deep in it"""
    S = Smith(m, bone); c0 = A(*c0); S.ring(c0, (0, 1, 0), R, R * .16, BELLY, IRON, 16); S.put(ball(c0 - A(0, R * .16, 0), (R * .94, R * .22, R * .94), 14, 6), MOUTH, WETBLACK); S.put(ball(c0 - A(0, R * .06, 0), (R * .45, R * .16, R * .45), 10, 6), GLOW, MOLTEN)
    for i in range(10): a = i * math.pi / 5; d = A(math.cos(a), 0, math.sin(a)); S.put(clay.claw(c0 + d * R * .90 + A(0, R * .05, 0), -d + A(0, .45, 0), (0, -1, 0), R * .55, R * .10, 5, .3), CLAW, HORN)


def dask(m, ps):
    p = dict(bk=1.42, ar=1.38, lg=1.22, nk=1.6, fist=1.2, cover=IRON, hoff=(0, .05, -.09)); n0 = len(m.hard); c = O.body(m, p); recolour(m, n0, ACCENT, IRON); n1 = len(m.hard); heavy(m, p, 1., loose=False); remap(m, n1, DARK); dial(m, c, 1.); hunch(m, p, 1.); hook(m, p, 1, 1.); return dict(p=p, slots=mail(CHITIN), mus=.6)


def vault(m, ps):
    p = dict(bk=1.58, ar=1.55, lg=1.36, nk=1.7, fist=1.35, cover=IRON, hoff=(0, .06, -.11)); n0 = len(m.hard); c = O.body(m, p); recolour(m, n0, ACCENT, IRON); n1 = len(m.hard); heavy(m, p, 1.15, loose=False); remap(m, n1, DARK); dial(m, c, 1.1); hunch(m, p, 1.28, True); hook(m, p, 1, 1.3)
    chestmaw(m, (0, .165 * p['bk'] + .085, 1.39), .15); return dict(p=p, slots=mail(CHITIN), mus=.6)


SPEC = dict(kaerd=('ash_warden', kaerd, GLASS_, 24500), gate=('ash_warden', gate, GLASS_, 26500), threnn=('neon_jackal', threnn, STORM_, 22500), hunt=('neon_jackal', hunt, HUNT_, 26500), dask=('ash_warden', dask, VOID_, 24500), vault=('ash_warden', vault, VOID_, 27000))
ORDER = ['kaerd', 'gate', 'threnn', 'hunt', 'dask', 'vault']


def build(key):
    arch, fn, look, total = SPEC[key]; ps = O.poses(os.path.join(RAW, 'poses_%s.bin' % arch)); m = pets.Pet(os.path.join(RAW, 'raw_one_%s.bin' % arch), 900 + ORDER.index(key)); kw = fn(m, ps); mus = kw.pop('mus'); p = kw.pop('p'); orig = B.pack

    def pack2(r, items, size, path, levels):
        for Lv in levels: O.fixw(m, p, Lv)
        return orig(r, items, size, path, levels)
    B.pack = pack2

    def sculpt(V, F, N, jaw):
        lim = np.clip((1.75 - V[:, 2]) * 8, 0, 1) * np.clip((V[:, 2] - .12) * 8, 0, 1); return V + N * ((fbm(V, 4.6, 2, 7) * .008 + fbm(V, 12, 2, 3) * .003) * mus * lim)[:, None]
    hard = sum(len(q['F']) for q in m.hard); want = int(np.clip(total - hard, 4500, 14000)); path = os.path.join(OUT, 'one_warden_%s.bytes' % key)
    try: L = m.finish(path, want=want, sculpt=sculpt, fill=1.0, soft=4, **kw)
    finally: B.pack = orig
    added = [i for i, n in enumerate(m.names) if n.startswith(('Wing', 'Tail', 'Jaw'))]; line = 'one_warden_%s.bytes  triangles %d (hard %d)  %d KB  bones %d' % (key, len(L['T']), hard, os.path.getsize(path) // 1024, len(m.names))
    print('WARDEN', line, 'outward %.3f' % pets.outward(L), 'weight on wings and tail %.1f' % L['W'][:, added].sum(), flush=True); pickle.dump(L, open(os.path.join(PIC, 'cache_%s.pkl' % key), 'wb'))
    rd = os.path.join(PIC, 'READY.txt'); old = [x for x in (open(rd).read().splitlines() if os.path.exists(rd) else []) if not x.startswith('one_warden_%s.bytes' % key)]; open(rd, 'w').write('\n'.join(old + [line]) + '\n'); return L


def black(L):
    q = dict(L); n = len(L['V']); q['show'] = np.full(n, MOUTH); q['kind'] = np.full(n, WETBLACK); q['tint'] = np.zeros(n, int); return q


if __name__ == '__main__':
    arg = sys.argv[sys.argv.index('--') + 1:]; os.makedirs(OUT, exist_ok=True); os.makedirs(PIC, exist_ok=True)
    load = lambda k: pickle.load(open(os.path.join(PIC, 'cache_%s.pkl' % k), 'rb')); ps = lambda k: O.poses(os.path.join(RAW, 'poses_%s.bin' % SPEC[k][0])); have = lambda: [k for k in ORDER if k in SPEC and os.path.exists(os.path.join(PIC, 'cache_%s.pkl' % k))]
    for a in arg:
        try:
            if a in SPEC: bpy.ops.wm.read_factory_settings(use_empty=True); build(a)
            elif a == 'row': O.stage([(O.posed(load(k), ps(k)['ready']), -32, SPEC[k][2]) for k in have()] + [(O.man(), -32, GLASS_)], os.path.join(PIC, 'row.jpg'), 1500)
            elif a == 'black': O.stage([(black(O.posed(load(k), ps(k)['ready'])), -32, SPEC[k][2]) for k in have()], os.path.join(PIC, 'black.jpg'), 700)
            elif a.startswith('sheet:'): k = a[6:]; L = load(k); Pz = ps(k); O.stage([(O.posed(L, Pz['ready']), -32, SPEC[k][2]), (O.posed(L, Pz['stand']), 180, SPEC[k][2]), (O.posed(L, Pz['punch']), 90, SPEC[k][2]), (O.man(), 32, GLASS_)], os.path.join(PIC, 'sheet_%s.jpg' % k), 1500)
        except Exception:
            import traceback; traceback.print_exc(); print('FAILED', a, flush=True)
