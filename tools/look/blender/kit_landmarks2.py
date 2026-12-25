"""Emberbloom and Stormcomb, built again (the other five landmarks stay with kit_landmarks.py). Run inside Blender:
  blender -b --factory-startup -t 4 -P kit_landmarks2.py -- <Resources/Look/Kit or -> <picture folder or -> [+nobake] [+sheet]
(add emberbloom or stormcomb to build only that one)
Same file names, same foot, same height and the same file format as kit_landmarks.py, whose builder, baker, writer and
proof renderer are used here unchanged. Emberbloom: a flower of nine thick petals in two rings (two of them broken, their
tops on the ground), every petal bent along and across, ribbed on its back, with plates of lava crust in the rock slot
that leave glowing cracks, a heart of bright crystals in the throat, a stem of basalt columns and six roots.
Stormcomb: a leaning honeycomb of six sided cells (open, closed by a skin, or broken) with a fin on its back, studs at
the knots, forks of lightning across the open cells and a crown of long spikes.
+sheet writes sheet1.jpg (old above new, 60 m, 250 m and 900 m, day and night, back faces culled as in the game)."""
import bpy, sys, os, math, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
sys.path.append('C:/games/NeonSyndicate_LookRevamp/tools/look/blender')
import kitlib
import kit_landmarks as K
from kit_landmarks import unit

UP = np.array([0., 0., 1.])
RIBS = (0., .55)


def rib(v):
    return np.where(np.isin(np.round(np.abs(v), 2), RIBS), 1., .55)


def petal(b, path, S0, wmax, thick, seed, a0=0., a1=1., u0=0., u1=1., crust=.55, cup=.2, twist=.2, roll=0., cap0=False, cap1=False, rows=(8, 6)):
    """one solid petal: a front that is cupped, a back with three ribs, both meeting in a thin chipped edge and a point.
    path(u) gives the middle line, S0 the side direction; the front looks along cross(tangent, side)."""
    rg = np.random.default_rng(seed); xp = np.linspace(0, 1, 9)
    chl = 1 - (rg.random(9) < .4) * rg.uniform(.08, .24, 9); chr_ = 1 - (rg.random(9) < .4) * rg.uniform(.08, .24, 9); jag = rg.uniform(-1., 1., 9)
    near = b.lod == 0; nu = rows[0] if near else rows[1]; U = np.linspace(u0, u1, nu + 1); Cc = path(U)
    T = path(np.clip(U + .01, 0, 1)) - path(np.clip(U - .01, 0, 1)); T /= np.linalg.norm(T, axis=1, keepdims=True)
    N0 = np.cross(T, unit(S0)); N0 /= np.linalg.norm(N0, axis=1, keepdims=True); S1 = np.cross(N0, T); ang = roll + twist * U
    S = S1 * np.cos(ang)[:, None] + N0 * np.sin(ang)[:, None]; N = np.cross(T, S)
    w = wmax * (.30 * (1 - U) + np.sin(math.pi * U ** .8)) / 1.1; tt = thick * (1 - .8 * U) * np.minimum(1, (1 - U) * 5)
    hl = w / 2 * np.interp(U, xp, chl); hr = w / 2 * np.interp(U, xp, chr_)
    vf = np.array([-1, -.5, 0, .5, 1.]) if near else np.array([-1, 0, 1.]); vb = np.array([-1, -.78, -.55, -.3, 0, .3, .55, .78, 1.]) if near else np.array([-1, -.3, 0, .3, 1.])

    def surf(v, front):
        half = np.where(v[None, :] > 0, hr[:, None], hl[:, None]); lat = v[None, :] * half
        mid = Cc[:, None, :] + S[:, None, :] * lat[..., None] + N[:, None, :] * (cup * w[:, None] * v[None, :] ** 2)[..., None]
        off = .30 * tt[:, None] * (1 - v[None, :] ** 2) if front else -.70 * tt[:, None] * (1 - np.abs(v[None, :]) ** 1.6) * rib(v)[None, :]
        return mid + N[:, None, :] * off[..., None]
    F = surf(vf, True); Bk = surf(vb, False)
    for G, v in ((F, vf), (Bk, vb)):
        if cap1: G[-1] += T[-1] * (np.interp((v + 1) / 2, xp, jag) * 2.2)[:, None]
        if cap0: G[0] += T[0] * (np.interp((v + 1) / 2, xp, jag[::-1]) * 1.6)[:, None]
    au = a0 + (a1 - a0) * U; gc = np.where(rib(vb) == 1., 1., .62); gc[0] = gc[-1] = 1.
    for i in range(nu):
        Nq = unit(N[i] + N[i + 1]); aa = [au[i], au[i], au[i + 1], au[i + 1]]
        for j in range(len(vf) - 1):
            P = np.array([F[i, j], F[i, j + 1], F[i + 1, j + 1], F[i + 1, j]]); f0, f1 = (vf[j] + 1) / 2, (vf[j + 1] + 1) / 2
            b.facet(P, aa, b.g.random(), P.mean(0) - Nq * 1.5, 'crystal', [(U[i], f0), (U[i], f1), (U[i + 1], f1), (U[i + 1], f0)])
        for j in range(len(vb) - 1):
            P = np.array([Bk[i, j], Bk[i, j + 1], Bk[i + 1, j + 1], Bk[i + 1, j]]); f0, f1 = (vb[j] + 1) / 2, (vb[j + 1] + 1) / 2
            b.facet(P, aa, b.g.random(), P.mean(0) + Nq * 1.5, 'crystal', [(U[i], f0), (U[i], f1), (U[i + 1], f1), (U[i + 1], f0)], g=[gc[j], gc[j + 1], gc[j + 1], gc[j]], bevel=False)
    # plates of lava crust from rib to rib on the back; the gaps between them are the glowing cracks
    pr = np.random.default_rng(seed + 77 + b.lod); du = U[1] - U[0]
    for i in range(nu):
        if U[i + 1] > crust + 1e-6: continue
        Nq = unit(N[i] + N[i + 1]); last = U[i + 1] > crust - du - 1e-6
        for j in range(0, len(vb) - 1, 2):
            if pr.random() > (.55 if last else min(.97, .74 + .5 * (crust - U[i + 1]) / max(crust, 1e-6) + .2)): continue
            # every plate is its own broken scale: uneven corners, sometimes one corner missing, uneven height
            q = np.array([Bk[i, j], Bk[i, j + 2], Bk[i + 1, j + 2], Bk[i + 1, j]]); m = q.mean(0); q = m + (q - m) * pr.uniform(.86, 1.02, 4)[:, None]
            if pr.random() < .22: q = np.delete(q, pr.integers(0, 4), 0)
            n = len(q); t = m + (q - m) * .88 - Nq * pr.uniform(.3, 1.3, n)[:, None]; r = pr.random()
            b.facet(t, 1., r, m + Nq, 'rock', bevel=False)
            if near:
                for k in range(n): b.facet([q[k], q[(k + 1) % n], t[(k + 1) % n], t[k]], 1., r, m, 'rock', bevel=False)

    def cap(rf, rb, Tn, a):
        loop = list(rf) + list(rb[::-1][1:-1]); cen = np.mean(loop, 0)
        for k in range(len(loop)): b.facet([loop[k], loop[(k + 1) % len(loop)], cen], a, b.g.random(), cen - Tn * 2., 'crystal', g=[1., 1., .7])
    if cap1: cap(F[-1], Bk[-1], T[-1], min(1., au[-1] + .45))
    if cap0: cap(F[0], Bk[0], -T[0], min(1., au[0] + .45))


def emberbloom2(b):
    """Mirage Strip, Ember, 90 m: see the head of this file"""
    for i in range(10):   # the stem: a ring of basalt columns of uneven height (inside the collider of the foot)
        a = i * .628 + .15; rr = 7.6 + 1.6 * (i % 2); hz = (17, 12, 20, 14, 18, 11, 19, 13, 16, 12)[i]; p = np.array([math.cos(a) * rr, math.sin(a) * rr, 0.])
        K.grow(b, p + [0, 0, -2.5], p * .9 + [0, 0, hz], 3.2, 2.9, sides=6, rot=a, a0=1., a1=1., tip='broken', slot='rock')
    for i in range(6):    # roots that grip the plaza
        rad = (2.7, 2.1, 1.5, .9); P = []
        for k in range(4):
            a = i * 1.047 + .5 + (0, .10, -.06, .12)[k] * (-1) ** i; P.append(np.array([math.cos(a) * (8, 13.5, 19, 24.5)[k], math.sin(a) * (8, 13.5, 19, 24.5)[k], (10, 6.5, 3.2, -1.5)[k]]))
        for k in range(3):
            d = unit(P[k + 1] - P[k]); K.grow(b, P[k] - d * 1.2, P[k + 1], rad[k], rad[k + 1], sides=5, rot=i + k, a0=1., a1=1., tl=.9, hint=(0, 0, 1), slot='rock', keep=1 if k < 2 else 0)
    # the burning heart in the throat
    K.grow(b, [0, 0, 8.], [0, 0, 60.], 5.2, 3.6, sides=6, rot=.3, a0=.55, a1=1., tl=2.)
    for i in range(6):
        a = i * 1.047 + .3; h = (48, 37, 43, 34, 46, 40)[i]; d = unit([math.cos(a) * .22, math.sin(a) * .22, 1.]); p = np.array([math.cos(a) * 4.5, math.sin(a) * 4.5, 9.])
        K.grow(b, p, p + d * h, 3.4, 2.5, sides=6, rot=a, a0=.5, a1=1., tl=1.9, tip='broken' if i == 3 else 'point')
    b.foot(17, 17, 8, 7); b.boulders(17, 17, 5)
    for i in range(5):    # the outer ring opens wide; two of its petals are broken off half way
        a = i * 1.2566 + .35; k = (1., .9, .95, .86, .93)[i]; d = np.array([math.cos(a), math.sin(a), 0.]); cut = i in (1, 3)
        path = lambda U, d=d, k=k: d * (5 + 35 * np.sin(1.65 * U))[:, None] + UP * (11 + 52 * k * U ** 1.4 - 5 * U ** 5)[:, None]
        petal(b, path, (-d[1], d[0], 0.), 30 * k ** .5, 4.6, 900 + i, a1=.95, u1=.5 if cut else 1., cap1=cut, crust=.56, cup=.20, twist=(.18, -.14, .2, -.2, .12)[i], rows=(4, 3) if cut else (8, 6))
    for j in range(4):    # the inner ring stands steep and carries the height
        a = j * 1.5708 + 1.0; k = (1., .93, .97, .9)[j]; d = np.array([math.cos(a), math.sin(a), 0.])
        path = lambda U, d=d, k=k: d * (4 + 19 * np.sin(1.45 * U) + 3 * U)[:, None] + UP * (13 + 77 * k * U ** 1.15)[:, None]
        petal(b, path, (-d[1], d[0], 0.), 16., 3.8, 950 + j, crust=.34, cup=.28, twist=(.15, -.15, .12, -.1)[j])
    for n, a in enumerate((2.06, 4.19)):   # the two broken tops lie back up on the ground, crust and ribs to the sky
        d = np.array([math.cos(a), math.sin(a), 0.]); A = d * 12. + UP * 4.4; Bp = d * 27. + UP * 1.2
        path = lambda U, A=A, Bp=Bp: A + (Bp - A) * ((U - .5) * 2)[:, None] + UP * (1.6 * np.sin(math.pi * (U - .5) * 2))[:, None]
        petal(b, path, (d[1], -d[0], 0.), 15., 3.4, 980 + n, a0=.4, a1=.95, u0=.5, u1=1., cap0=True, crust=.76, cup=.16, twist=0., roll=(.2, -.25)[n], rows=(4, 3))
    K.arch_ruin(b, 13.5, -14.5, -.5)


def hand(b, path, S0, wmax, n, seed, u1=1., cut=False, cup=.16, a0=.05, a1=1., rich=1, start=.02, pieces=3):
    """one petal grown as a hand of long blade crystals side by side: the middle blade is the longest, every blade is turned a
    little on its own axis so that each catches the light at its own moment, and ends in its own point (or broken off)"""
    rg = np.random.default_rng(seed); S0 = unit(S0); mid = (n - 1) / 2.; m = pieces if b.lod == 0 else max(1, pieces - 1)
    for j in range(n):
        o = (j - mid) / max(mid, .5); top = u1 * (rg.uniform(.70, 1.06) if cut else (1. - .34 * abs(o) ** 1.4) * (1. if j == n // 2 else rg.uniform(.92, 1.0))); lean, off = rg.uniform(-.35, .35), rg.uniform(-.5, .5)
        U = np.linspace(start + .05 * abs(o), min(1., top), m + 1); C = path(U); T = path(np.clip(U + .01, 0, 1)) - path(np.clip(U - .01, 0, 1)); T /= np.linalg.norm(T, axis=1, keepdims=True)
        N = np.cross(T, S0); N /= np.linalg.norm(N, axis=1, keepdims=True); w = wmax * (.14 * (1 - U) + np.sin(math.pi * U ** .8)) / 1.1; w = np.maximum(w, wmax * np.where(U < .3, .12, .20))
        P = C + S0 * (o * w * .5)[:, None] + N * (cup * w * o * o + off)[:, None]; rad = np.clip(w / n * .74, 1.3, 3.3); rad[-1] = max(.8, rad[-1] * .62); t = o * .55 + lean; k = m // 2
        b.grown(P, rad, 6, wide=1.12, thin=.58, a0=a0, a1=a1 * (1. if not cut else .8), hint=S0 * math.cos(t) + N[k] * math.sin(t), sats=rich if b.lod == 0 and abs(o) < .5 else 0, over=.20, broken=.25)
        if cut: q = P[-1]; b.prism(q - T[-1] * rad[-1] * 2., q + T[-1] * rad[-1] * .4, rad[-1] * 1.25, rad[-1] * 1.2, 6, 1.12, .58, lean, .7, 1., 'broken', 1.2, S0)


def emberbloom3(b):
    """Mirage Strip, Ember, 90 m: a flower of crystal blades that breaks out of a calyx of basalt columns"""
    for i in range(10):   # the stem: a ring of basalt columns of uneven height (inside the collider of the foot)
        a = i * .628 + .15; rr = 7.6 + 1.6 * (i % 2); hz = (17, 12, 20, 14, 18, 11, 19, 13, 16, 12)[i]; p = np.array([math.cos(a) * rr, math.sin(a) * rr, 0.])
        K.grow(b, p + [0, 0, -2.5], p * .9 + [0, 0, hz], 3.2, 2.9, sides=6, rot=a, a0=1., a1=1., tip='broken', slot='rock')
    for i in range(17):   # the calyx: columns that were pushed outwards and carry the petals from below
        a = i * 6.2832 / 17 + (.10, -.06, .03, -.12)[i % 4]; d = np.array([math.cos(a), math.sin(a), 0.]); hz = (22, 15, 19, 13, 24, 17, 14, 20)[i % 8]; r = (2.6, 2.1, 2.8, 1.9)[i % 4]
        out = 6 + 36 * math.sin(1.65 * ((hz - 11) / 48.) ** .714) + r + .6; K.grow(b, d * 10.2 + [0, 0, .5], d * out + [0, 0, hz], r * 1.1, r * .86, sides=6 if i % 3 else 5, rot=i, a0=1., a1=1., tip='broken' if i % 3 else 'point', tl=1.2, slot='rock', keep=1 if i % 2 == 0 else 0)
    for i in range(6):    # roots that grip the plaza
        rad = (2.7, 2.1, 1.5, .9); P = []
        for k in range(4):
            a = i * 1.047 + .5 + (0, .10, -.06, .12)[k] * (-1) ** i; P.append(np.array([math.cos(a) * (8, 13.5, 19, 24.5)[k], math.sin(a) * (8, 13.5, 19, 24.5)[k], (10, 6.5, 3.2, -1.5)[k]]))
        for k in range(3):
            d = unit(P[k + 1] - P[k]); K.grow(b, P[k] - d * 1.2, P[k + 1], rad[k], rad[k + 1], sides=5, rot=i + k, a0=1., a1=1., tl=.9, hint=(0, 0, 1), slot='rock', keep=1 if k < 2 else 0)
    # the burning heart in the throat
    K.grow(b, [0, 0, 8.], [0, 0, 58.], 5.0, 3.4, sides=6, rot=.3, a0=.30, a1=1., tl=2.)
    for i in range(6):
        a = i * 1.047 + .3; h = (46, 35, 41, 32, 44, 38)[i]; d = unit([math.cos(a) * .22, math.sin(a) * .22, 1.]); p = np.array([math.cos(a) * 4.5, math.sin(a) * 4.5, 9.])
        K.grow(b, p, p + d * h, 3.2, 2.4, sides=6, rot=a, a0=.25, a1=1., tl=1.9, tip='broken' if i == 3 else 'point')
    b.foot(17, 17, 8, 7); b.boulders(17, 17, 5)
    for i in range(5):    # the outer ring opens wide; two of its petals are broken off half way
        a = i * 1.2566 + .35; k = (1., .9, .95, .86, .93)[i]; d = np.array([math.cos(a), math.sin(a), 0.]); cut = i in (1, 3)
        path = lambda U, d=d, k=k: d * (6 + 36 * np.sin(1.65 * U))[:, None] + UP * (11 + 52 * k * U ** 1.4 - 6 * U ** 5)[:, None]
        hand(b, path, (-d[1], d[0], 0.), 31 * k ** .5, 7, 900 + i, u1=.52 if cut else 1., cut=cut, pieces=2 if cut else 3)
    for j in range(4):    # the inner ring stands steep and carries the height
        a = j * 1.5708 + 1.0; k = (1., .93, .97, .9)[j]; d = np.array([math.cos(a), math.sin(a), 0.])
        path = lambda U, d=d, k=k: d * (4 + 18 * np.sin(1.45 * U) + 3 * U)[:, None] + UP * (13 + 77 * k * U ** 1.15)[:, None]
        hand(b, path, (-d[1], d[0], 0.), 19., 5, 950 + j, cup=.24)
    for n, a in enumerate((2.06, 4.19)):   # the two broken tops lie on the ground, spread like fingers
        d = np.array([math.cos(a), math.sin(a), 0.]); A = d * 15. + UP * 3.2; Bp = d * 31. + UP * 1.4
        path = lambda U, A=A, Bp=Bp: A + (Bp - A) * U[:, None] + UP * (1.8 * np.sin(math.pi * U))[:, None]
        hand(b, path, (d[1], -d[0], 0.), 15., 5, 980 + n, a0=.45, cup=.05, rich=0, pieces=1)
    b.cluster(0, 0, 15, 15, 7, 6, 12, lean=.7); b.fallen(24, 24, 7, 4., 9.)
    K.arch_ruin(b, 13.5, -14.5, -.5)


R6 = 8.5; DX = R6 * 3 ** .5; DZ = 1.5 * R6; Z0 = 15.


def warp(v):
    """the comb leans along its row, grows a little narrower upwards and bows in plan"""
    x, y, z = v; return np.array([x * (1 - .10 * z / 100.) + .20 * (z - Z0) - 1.5, y + 6. * (x / 22.) ** 2 - 2.5 - .03 * z, z])


def corner(c, k, r=R6):
    a = math.radians(30 + 60 * k); return np.asarray(c, float) + r * np.array([math.cos(a), math.sin(a)])


def comb(b, cells, to3, hint):
    """walls of a honeycomb: every shared edge once, a stud through every knot, a skin of crystal in the closed cells"""
    E = {}; hv = np.asarray(hint, float)
    for row, xi, st in cells:
        c = (xi * DX, Z0 + row * DZ)
        for k in range(6):
            p, q = corner(c, k), corner(c, k + 1); key = tuple(sorted([tuple(np.round(p * 4).astype(int)), tuple(np.round(q * 4).astype(int))]))
            E.setdefault(key, [p, q, []])[2].append((st, k))
    knots = {}
    for key in sorted(E):
        p, q, own = E[key]
        if all(st == 'broken' and k in (1, 2) for st, k in own): continue
        P0, P1 = to3(p), to3(q); zm = (P0[2] + P1[2]) / 2; D = 6.0 - 2.8 * zm / 100.; th = 2.3 - .6 * zm / 100.; r0 = 1.4; wide = D / r0; a = zm / 105. * .85
        b.prism(P0, P1, r0, r0 * .96, 6 if b.lod == 0 else 4, wide, th / r0, 0., a, min(1., a + .12), 'point', 1.3 / (r0 * wide ** .5), hint, 1, True)
        knots[key[0]] = p; knots[key[1]] = q
    if b.lod == 0:
        for n, key in enumerate(sorted(knots)):
            if n % 2: continue
            c = to3(knots[key]); D = 5.2 - 2.6 * c[2] / 100.
            b.shard(c, hv * (1 if n % 4 else -1) + UP * .15, 2 * D + 4.5, 1.4, 5, 1.5, 1.5, .5, 1., (0, 0, 1), 0)
    for row, xi, st in cells:
        if st != 'skin': continue
        c = (xi * DX, Z0 + row * DZ); mid = to3(np.array(c))
        for sg in (-1, 1):
            ring = [to3(corner(c, k, R6 - 1.9)) + hv * sg * .6 for k in range(6)]; cen = mid + hv * sg * 2.0
            for k in range(6): b.facet([ring[k], ring[(k + 1) % 6], cen], [.45, .45, .8], b.g.random(), mid, 'crystal', g=[.95, .95, .6])


def stormcomb2(b):
    """Whispering Dune Sea, Storm, 110 m: see the head of this file"""
    main = [(0, -1, 'skin'), (0, 0, 'open'), (0, 1, 'skin'), (1, -.5, 'open'), (1, .5, 'skin'), (2, -1, 'open'), (2, 0, 'skin'), (2, 1, 'open'),
            (3, -.5, 'skin'), (3, .5, 'open'), (4, -1, 'broken'), (4, 0, 'open'), (4, 1, 'skin'), (5, -.5, 'open'), (5, .5, 'open')]
    fin = [(2, .5, 'open'), (3, 1., 'skin'), (4, .5, 'open')]
    to_main = lambda p: warp([p[0], 0., p[1]]); to_fin = lambda p: warp([DX / 2, 0., p[1]]) + np.array([0., p[0], 0.])
    comb(b, main, to_main, (0, 1, 0)); comb(b, fin, to_fin, (1, 0, 0))
    # the crown of long spikes and the teeth on the outline: plane place, angle from upright in degrees, length
    zt = Z0 + 5 * DZ
    sp = [(-DX, zt + R6 / 2, -22, 16.), (-DX / 2, zt + R6, -2, 19.), (0., zt + R6 / 2, 11, None), (DX / 2, zt + R6, 22, 18.), (DX, zt + R6 / 2, 42, 17.),
          (-1.5 * DX, Z0 + 2 * DZ + R6 / 2, -50, 12.), (1.5 * DX, Z0 + 2 * DZ + R6 / 2, 60, 13.), (1.5 * DX, Z0 + 4 * DZ + R6 / 2, 56, 12.)]
    for i, (x, z, deg, L) in enumerate(sp):
        base = to_main((x, z)); q = math.radians(deg); d = unit([math.sin(q), (-.06, .05, 0., -.05, .06, .04, -.04, .05)[i], math.cos(q)]); side = unit(np.cross(d, (0, 1, 0)))
        if L is None: L = (110. - 2.2 - base[2]) / d[2]
        K.grow(b, base - d * 3., base + d * L, 2.6 if i < 5 else 1.45, .7, sides=5, rot=i * .7, a0=.55, a1=1., tl=3.)
        e = unit(d + side * (.24 if i % 2 else -.24) + np.array([0, .12 * (-1) ** i, 0])); K.grow(b, base + d * L * .15, base + d * L * .15 + e * L * .55, 1.4, .45, sides=5, rot=i, a0=.6, a1=1., tl=3., keep=0)
    # broken walls of the missing cell lie at the foot
    for p0, p1, tip in (((-15., -15., 1.7), (-7., -19., 1.6), 'point'), ((-7., -19., 1.6), (1.5, -16.5, 1.5), 'point'), ((15., -14., 1.5), (23., -18., 1.3), 'broken')):
        d = unit(np.subtract(p1, p0)); K.grow(b, p0, p1, 3.0, 2.9, sides=6, wide=1.5, thin=.5, a0=.4, a1=.7, tl=.4, hint=(-d[1], d[0], 0.), tip=tip, root=True, keep=0)
    K.arch_ruin(b, -27., -21., .35)
    b.g = np.random.default_rng(4711 + b.lod)
    b.foot(22, 13, 9, 7, rubble=18); b.boulders(22, 13, 5, 1.0, 2.5); b.fallen(23, 15, 4, 2.5, 6.)
    # forks of lightning jump across the open cells
    for n, (row, xi, k) in enumerate(((1, -.5, 0), (2, 1, 1), (3, .5, 2), (4, 0, 0), (5, -.5, 1))):
        c = (xi * DX, Z0 + row * DZ); b.arc(to_main(corner(c, k, R6 - 2.2)), to_main(corner(c, k + 3, R6 - 2.2)), 1.5, .8, n, 2)


NEW = {'emberbloom': emberbloom3, 'stormcomb': stormcomb2}


def inward(res):
    """how many near faces look at the back of another face (a face turned inside out does; so do a few buried open ends)"""
    from mathutils.bvhtree import BVHTree
    from mathutils import Vector
    V, T = res[0][0], res[0][1]; bv = BVHTree.FromPolygons(V.tolist(), T.tolist()); P = V[T]; c = P.mean(1); n = np.cross(P[:, 1] - P[:, 0], P[:, 2] - P[:, 0]); n /= np.linalg.norm(n, axis=1, keepdims=True) + 1e-12
    bad = 0
    for i in range(len(T)):
        hit = bv.ray_cast(Vector(c[i] + n[i] * 2e-4), Vector(n[i]), .5)
        if hit[0] is not None and hit[1].dot(Vector(n[i])) > .05: bad += 1
    return bad, len(T)


_scene = K.scene
def scene_culled(mode, sky):
    sc, cam = _scene(mode, sky); sc.display.shading.show_backface_culling = True; return sc, cam
K.scene = scene_culled


def tile(name, res, mode, dist, turn=0., high=1.7):
    """one view the way the game frames it at 55 degrees; the 900 m view is the middle third of a 1920 x 1080 frame"""
    H, rx, ry = K.SPEC[name]; c, s = math.cos(turn), math.sin(turn); e = lambda x, y: (x * c - y * s, x * s + y * c, high)
    if dist == 60: return K.shot(name, res, mode, e(30., -52.), (0, 0, H * .40), (640, 360), 0, man=e(rx * .6, -ry - 10.)[:2])
    if dist == 250: return K.shot(name, res, mode, e(85., -235.), (0, 0, H * .45), (640, 360), 0)
    return K.shot(name, res, mode, e(308., -846.), (0, 0, H * .5), (1920, 1080), 1)[360:720, 640:1280]


def save_jpg(arr, path):
    """writes a .png beside the wished .jpg name (Blender's own JPEG writer left no file here); run3 style: convert with PIL"""
    Hh, W = arr.shape[:2]; im = bpy.data.images.new('out', W, Hh); px = np.ones((Hh, W, 4), np.float32); px[..., :3] = arr[::-1]; im.pixels.foreach_set(px.ravel())
    im.filepath_raw = os.path.abspath(path)[:-4] + '.png'; im.file_format = 'PNG'; im.save(); bpy.data.images.remove(im)   # the caller turns it into .jpg


def sheets(old, new, folder):
    os.makedirs(folder, exist_ok=True); rows = []
    for n in ('emberbloom', 'stormcomb'):
        T = {(w, d, m): tile(n, r, m, d) for w, r in (('old', old[n]), ('new', new[n])) for d in (60, 250, 900) for m in ('day', 'night')}
        for w in ('old', 'new'): rows.append(np.concatenate([T[(w, d, m)] for d in (60, 250, 900) for m in ('day', 'night')], 1))
        save_jpg(np.concatenate([np.concatenate([T[('old', 60, m)], T[('new', 60, m)]], 1) for m in ('day', 'night')], 0), os.path.join(folder, 'near_' + n + '.jpg'))
    save_jpg(np.concatenate(rows, 0), os.path.join(folder, 'sheet1.jpg'))
    # the new ones from other sides: three more sides from 60 m and one from the air (Emberbloom), end on and from behind (Stormcomb)
    a = [tile('emberbloom', new['emberbloom'], 'day', 60, t) for t in (1.6, 3.1, 4.6)] + [K.shot('emberbloom', new['emberbloom'], 'night', (55., -60., 150.), (0, 0, 35.), (640, 360), 0)]
    c = [tile('stormcomb', new['stormcomb'], 'day', 250, 1.2), tile('stormcomb', new['stormcomb'], 'day', 60, 1.45), tile('stormcomb', new['stormcomb'], 'day', 250, 3.3), tile('stormcomb', new['stormcomb'], 'night', 60, 3.0)]
    save_jpg(np.concatenate([np.concatenate(a, 1), np.concatenate(c, 1)], 0), os.path.join(folder, 'sides.jpg'))


if __name__ == '__main__':
    arg = sys.argv[sys.argv.index('--') + 1:]; out, pv = arg[0], arg[1]; bake = '+nobake' not in arg; sheet = '+sheet' in arg and pv != '-'; only = [n for n in NEW if n in arg] or list(NEW)
    old = {}; new = {}
    for n in only:
        old[n] = K.build(n, bake and sheet); K.MAKE[n] = NEW[n]; new[n] = K.build(n, bake); K.check(n, new[n])
        o = [len(r[1]) for r in old[n]]; t = [len(r[1]) for r in new[n]]; top = float(new[n][0][0][:, 2].max())
        print('TRIS', n, 'old', o, 'new', t, 'limit', int(o[0] * 1.5), 2500, 'OK' if t[0] <= o[0] * 1.5 and t[1] < 2500 else 'TOO MANY', 'top', round(top, 4), 'inward old', inward(old[n]), 'new', inward(new[n]), flush=True)
        if out != '-':
            os.makedirs(out, exist_ok=True); p = os.path.join(out, 'landmark_' + n + '.bytes'); kitlib.write(p, new[n]); print('KIT landmark_' + n, 'kb', round(os.path.getsize(p) / 1024., 1), flush=True)
    if sheet and len(only) == 1:
        n = only[0]; os.makedirs(pv, exist_ok=True); a = [tile(n, new[n], m, d, t) for d, t in ((60, 0.), (250, 0.), (60, 1.9), (250, 3.3)) for m in ('day', 'night')]
        save_jpg(np.concatenate([np.concatenate(a[:4], 1), np.concatenate(a[4:], 1)], 0), os.path.join(pv, n + '.jpg'))
    elif sheet: sheets(old, new, pv)
