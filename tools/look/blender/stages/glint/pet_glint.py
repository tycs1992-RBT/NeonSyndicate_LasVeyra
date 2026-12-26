"""Run 6, pets that grow: GLINT the quartz drakeling in four bodies (0 baby, 1 junior, 2 senior, 3 master) and its sire.
Every part is placed from the bones of the stage's own skeleton. Scale shingles of clear ice blue over a dark skin, a warm
pearl belly, wings of thin ice, crystal in the slots CRYSTAL and GLOW only. Senior and master carry a grown seat.
blender -b --factory-startup -t 4 -P pet_glint.py -- <raw folder> <out folder> <picture folder> [stage numbers or "sire"]"""
import os, sys, math, json
import numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, os.path.dirname(HERE))
import bpy, stage_raw
pets = stage_raw.hook()
from clay import *
import clay
from mathutils import Vector
from mathutils.bvhtree import BVHTree
KEY = 'quartz_guide'; LOOK = pets.KEYS['glint'][2]
sm = lambda x: float(np.clip(x, 0, 1)) ** 2 * (3 - 2 * float(np.clip(x, 0, 1)))


def spike(p, d, up, L, r, bend=.55, n=5): d = unit(A(*d)); up = unit(A(*up)); t = np.linspace(0, 1, 5)[:, None]; P = A(*p) + d * L * t - up * L * bend * t ** 2; return tube(P, r * (1 - t[:, 0] ** 1.4 * .97), n)


def eye2(m, c, out, r, iris, pup, sparks, near='Head'):
    """a wet dark eyeball with a clean round iris and a clean pupil (half angles across and upright), and sparks of light"""
    c = A(*c); d = unit(A(*out)); up = unit(A(0, 0, 1) - d * d[2]); hz = np.cross(up, d); m.put(ball(c, r, 14, 10), MOUTH, WETBLACK, c, near=near)

    def patch(ax, ay, rad, rings, slot, kind, e0, e1):
        V = [c + d * rad]; ed = [e0]; n = 20
        for i in range(1, rings + 1):
            for j in range(n): a = j * 2 * math.pi / n; x = ax * i / rings * math.cos(a); y = ay * i / rings * math.sin(a); q = max(math.hypot(x, y), 1e-9); V.append(c + (d * math.cos(q) + (hz * x + up * y) / q * math.sin(q)) * rad); ed.append(e0 + (e1 - e0) * i / rings)
        F = [(0, 1 + j, 1 + (j + 1) % n) for j in range(n)] + [t for i in range(rings - 1) for j in range(n) for t in ((1 + i * n + j, 1 + (i + 1) * n + j, 1 + (i + 1) * n + (j + 1) % n), (1 + i * n + j, 1 + (i + 1) * n + (j + 1) % n, 1 + i * n + (j + 1) % n))]
        V = np.array(V); F = np.array(F); nn = np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]]); fl = (nn * (V[F].mean(1) - c)).sum(1) < 0; F[fl] = F[fl][:, ::-1]; m.put((V, F, np.array(ed)), slot, kind, c, near=near)
    patch(iris, iris, r * 1.03, 3, GLOW, GROWN, .9, 1.); patch(pup[0], pup[1], r * 1.06, 2, MOUTH, WETBLACK, .5, .5)
    for dx, dz, sz in sparks: k_ = unit(d + up * dz + hz * dx); m.put(ball(c + k_ * r * 1.05, r * sz, 6, 4), GLOW, LIGHT, c, near=near)


def dseg(p, a, b): t = float(np.clip((p - a) @ (b - a) / ((b - a) @ (b - a)), 0, 1)); return float(np.linalg.norm(p - a - (b - a) * t))


class Drake(pets.Pet):
    def gems(s, p, d, r, h, slot=None, near=None, tint=None, **k): slot = s.dslot if slot is None else slot; k.setdefault('sides', s.sides); k.setdefault('chips', 0); s.put(gem(p, d, r, h, s.g, **k), slot, GROWN, p, near=near, tint=tint)

    def fused(s, vox, fill, soft): return B.fuse(s.soft, vox, vox * fill, soft)

    def shingles(s, bv, line, span, w0, reach, tint='ice', skip=None, back=None, shade=None):
        """rows of overlapping scale shingles round a line through the body (from the tail end to the head end)"""
        line = np.array(line, float); seg = np.linalg.norm(np.diff(line, axis=0), axis=1); cum = np.concatenate([[0], np.cumsum(seg)]); at = lambda q: np.array([np.interp(q, cum, line[:, k]) for k in range(3)])
        V = []; F = []; ed = []; dm = []; P = []; q = 0.; row = 0; k0 = w0 / .029; e = cum[-1] * .01
        while q < cum[-1]:
            c = at(q); t = unit(at(min(q + e, cum[-1])) - at(max(q - e, 0))); side = np.cross(t, A(0, 0, 1)); side = unit(side) if np.linalg.norm(side) > .3 else A(1., 0, 0); up = np.cross(side, t); rad = []
            for th in np.linspace(-span, span, 9):
                d = up * math.cos(th) + side * math.sin(th); h = bv.ray_cast(Vector(c + d * reach), Vector(-d), reach)
                if h[0] is not None: rad.append(np.linalg.norm(np.array(h[0]) - c))
            if not rad: q += w0; continue
            rho = float(np.median(rad)); n = int(np.clip(round(2 * span * rho / w0), 3, 40)); w = 2 * span * rho / n * 1.45; ln = w * 1.45
            for j in range(n):
                th = -span + 2 * span * (j + .5 + (.5 if row % 2 else 0)) / n
                if th > span: continue
                d = up * math.cos(th) + side * math.sin(th); h = bv.ray_cast(Vector(c + d * reach), Vector(-d), reach)
                if h[0] is None: continue
                p = np.array(h[0]); nn = unit(np.array(h[1]))
                if nn @ d < 0: nn = -nn
                if nn @ d < .35 or (skip is not None and skip(p, nn)): continue
                bk = -t if back is None else back(p, nn, -t); bk = bk - nn * (bk @ nn)
                if np.linalg.norm(bk) < .2: continue
                bk = unit(bk); x = np.cross(bk, nn); k = s.g.uniform(.9, 1.1); lift = w * .065 * k
                v = [p - bk * ln * .34 - nn * .0022 * k0, p - x * w * .5 + bk * ln * .05 + nn * lift * .4, p + x * w * .5 + bk * ln * .05 + nn * lift * .4, p - x * w * .24 + bk * ln * .62 * k + nn * lift, p + x * w * .24 + bk * ln * .62 * k + nn * lift, p + bk * ln * .16 + nn * (lift * .7 + w * .07)]
                o = len(V); V += v
                for a, b, e_ in [(0, 2, 5), (0, 5, 1), (1, 5, 3), (5, 2, 4), (5, 4, 3)]:
                    if np.cross(v[b] - v[a], v[e_] - v[a]) @ nn < 0: b, e_ = e_, b
                    F.append((o + a, o + b, o + e_))
                sd = 1. if shade is None else shade(p, nn); ed += [.10, .45, .45, 1., 1., .70]; dm += [.40 * sd, .85 * sd, .85 * sd, sd, sd, sd]; P += [p] * 6
            q += ln * .46; row += 1
        if not V: return 0
        V = np.array(V); F = np.array(F); i = F.ravel(); t_, w_ = B.onto(s.src, np.array(P)); wt = (s.r['W'][t_] * w_[:, :, None]).sum(1)
        s.put((V[i], np.arange(len(i)).reshape(-1, 3), np.array(ed)[i]), HIDE, SCALES, wt=wt[i], tint=tint, dim=np.array(dm)[i]); s.shingled = np.concatenate([getattr(s, 'shingled', np.zeros((0, 3))), np.array(P[::6])]); return len(V) // 6


def glint(raw, st, sire=False):
    sr = 1.8 if sire else 1.; m = Drake(raw, 11 + st + (40 if sire else 0)); S = m.soft; g = m.g; b = m.b; m.sides = (4, 4, 5, 6)[st]; m.dslot = GLOW; m.tints[CLAW] = TINT['coal']
    P, C, Hd = b['Pelvis'], b['Chest'], b['Head']; u = float(np.linalg.norm(C - P)); RV = m.r['V']; k = float(RV[np.abs(RV[:, 0]) < .2 * u][:, 1].max() - Hd[1])      # head length of the plain body
    hs = k / .145 * (1.0, 1.0, 1.12, 1.22)[st]; mz = (.60, .92, 1.18, 1.28)[st]; dg = (0, .5, 1., 1.)[st]; sk = (1.24, 1.08, 1.0, .98)[st]; o = A(0, .385, .420)
    tilt = .30 if st == 0 else 0.; H = lambda x, y, z: Hd + (A(x, (.40 + (y - .40) * mz if y > .40 else y) + .012, z + tilt * (y - .40) * mz + (.010 if st == 0 else 0)) - o) * hs; h = lambda q: np.array(q) * hs
    fat = (1.42, 1.04, 1.08, 1.12)[st]; lg = (2.0, 1.22, 1.40, 1.50)[st]; big = (.8, 1., 1.15, 1.3)[st]; chest = (1.0, 1.06, 1.20, 1.28)[st]; waist = (1.05, .96, .90, .86)[st]
    yb = lambda t: P[1] + t * (C[1] - P[1]); zb = lambda t: P[2] + min(1., max(0., t)) * (C[2] - P[2])
    tab = [(-.42, -.02, .05, 1), (-.30, -.03, .165, 1), (-.10, -.04, .22, 1), (.22, -.06, .215, waist), (.55, -.075, .225, (waist + chest) / 2), (.86, -.08, .245, chest), (1.06, -.06, .215, chest), (1.20, -.01, .10, 1)]
    body = [A(0, yb(t), zb(t) + (dz - (.035 * (chest - 1) * 4 if .5 < t < 1.1 else 0)) * u) for t, dz, r, f in tab]; S.append(tube(body, np.array([r * f for t, dz, r, f in tab]) * u * fat, 28, (.97, 1.04)))
    if st == 0: S.append(ball(A(0, yb(.35), zb(.35) - .06 * u), A(.33, .43, .30) * u))      # the baby's round belly
    nk = [C + A(0, -.14, .0) * u, b['Neck1'] + A(0, -.03, .0) * u, b['Neck2'], b['Neck3'], b['Neck4'], Hd + A(0, .0, .01) * u]; he = .70 * .055 * hs * sk * (1.15 if st == 0 else 1); nb = max(.205 * u * fat * chest, he * 1.1)
    nr = [nb * 1.02, nb * .96] + list(np.linspace(nb * .80, he, 4)); S.append(tube(*curve(nk, nr, 3), 22))
    tl = [P + A(0, -.08, -.02) * u] + [b['Tail%d' % i] for i in range(1, 9)]; tl.append(tl[-1] + (tl[-1] - tl[-2]) * 1.0 * sr); tl.append(tl[-1] + (tl[-1] - tl[-2]) * .8)
    if st == 0: tl = [q + A(0, .30 * u * (i / 10.) ** 2.2, .62 * u * (i / 10.) ** 1.8) for i, q in enumerate(tl)]      # the baby carries its tail curled up
    tr = np.array([.215, .195, .168, .142, .118, .096, .076, .057, .040, .024, .006]) * u * (1.2, 1., 1.04, 1.08)[st]; S.append(tube(tl, tr, 20))
    sides = [(-1, 'L'), (1, 'R')]; W_ = {}
    for s, n in sides:      # legs and feet
        ox = A(.045 * s, 0, 0) * u * (1.9 if st == 0 else 1); FU, FL, FF, FT = (b[q + n] + ox for q in ('ForeUpper.', 'ForeLower.', 'ForeFoot.', 'ForeToe.')); HU, HL, HF, HT = (b[q + n] + ox for q in ('HindUpper.', 'HindLower.', 'HindFoot.', 'HindToe.')); r = u * lg
        S.append(ball(FU + A(.0, -.02, .07) * u, A(.105, .14, .165) * u * (lg * .5 + .5) * chest)); S.append(cap(FU + A(0, 0, .03) * u, FL, .105 * r, .078 * r)); S.append(ball(FU * .45 + FL * .55 + A(0, .035, 0) * r, A(.075, .085, .11) * r)); S.append(ball(FL + A(0, -.015, 0) * u, .072 * r)); S.append(cap(FL, FF, .070 * r, .050 * r)); S.append(ball(FL * .7 + FF * .3 + A(0, -.022, 0) * r, A(.058, .07, .10) * r)); S.append(ball(FT + A(.004 * s, .028, .016) * u, A(.078, .092, .046) * r))
        S.append(ball(HU + A(-.01 * s, .03, -.01) * u, A(.115, .185, .190) * u * (lg * .5 + .5))); S.append(cap(HU + A(0, .02, -.02) * u, HL, .140 * r, .095 * r)); S.append(ball(HU * .5 + HL * .5 + A(.01 * s, .05, .0) * r, A(.10, .13, .15) * r)); S.append(cap(HL, HF, .084 * r, .052 * r)); S.append(ball(HL * .72 + HF * .28 + A(0, -.03, 0) * r, A(.062, .085, .10) * r)); S.append(ball(HF, .054 * r)); S.append(cap(HF, HT + A(0, 0, .02) * u, .050 * r, .050 * r)); S.append(ball(HT + A(.004 * s, .030, .012) * u, A(.076, .096, .044) * r))
        for dx in (-.052, 0, .052):
            for T_, nm in ((FT, 'ForeToe.'), (HT, 'HindToe.')):
                a = T_ + A(dx * r, .075 * u * lg, .012 * u); e = a + A(dx * .45 * r, (.085 if st == 0 else .125) * r, -.010 * u); S.append(cap(a, e, .034 * r, .026 * r, 10, 3)); S.append(ball((a + e) / 2 + A(0, 0, .014 * r), (.030 if st else .001) * r)); m.put(spike(e + A(0, .010 * r, .004 * u), (dx * 5, 1, .15), (0, 0, 1), (.075, .070, .078, .085)[st] * r, .020 * r), CLAW, HORN, near=nm + n)
        # the face: cheek, brow, a big wet eye with its lid, a nostril
        S.append(ball(H(.029 * s, .418, .428), h(.029) * sk)); S.append(cap(H(.021 * s, .470, .471), H(.054 * s, .415, .489 - (0, 0, .004, .006)[st]), h(.0090) * (1, 1, 1.0, 1.0)[st], h(.0105) * (1, 1, 1.1, 1.15)[st]))
        if st >= 1:      # the dragon's face: the edge of the flat muzzle top, cheekbone, jaw muscle, a lip that falls to the corner, nostril ridge, teeth, chin spikes
            S.append(cap(H(.018 * s, .505, .4500), H(.034 * s, .438, .470), h(.005 + .003 * dg), h(.008 + .004 * dg))); S.append(cap(H(.036 * s, .458, .431), H(.055 * s, .392, .441), h(.008 + .004 * dg), h(.011 + .006 * dg)))
            S.append(ball(H(.041 * s, .404, .418), h((.016, .022, .020)) * (.8 + .35 * dg))); L0 = H(.016 * s, .512, .4270); L1 = H(.041 * s, .428, .4165 - .003 * dg); S.append(cap(L0, L1, h(.0060), h(.0085 + .002 * dg))); S.append(ball(H(.0105 * s, .519, .4400), h((.007, .010, .0065))))
            nt = (0, 5, 7, 8)[st]
            for i in range(nt): t = (i + .5) / nt; p = L0 + (L1 - L0) * t + A(.003 * s, 0, -.004) * hs; Lt = (.007 + .004 * dg) * hs * (1.35 if i % 3 == 0 else 1); rt = .0030 * hs; m.put(tube([p, p + A(0, 0, -Lt * .6), p + A(0, -Lt * .12, -Lt)], [rt, rt * .62, rt * .05], 4), CLAW, HORN, near='Head', tint='ivory')
            for i in range((0, 1, 3, 3)[st]): m.put(spike(H((.008 + .007 * i) * s, .485 - .022 * i, .397 - .004 * dg), (.35 * s, -.5, -1), (0, 1, 0), (.016 + .006 * i) * hs * dg, .0045 * hs, .2, 4), CLAW, HORN, near='Jaw', tint='ivory')
        if st >= 2:      # muscle: chest, shoulder, upper arm, thigh, the cords of the neck, the wrist
            S.append(ball(C + A(.10 * s, .17, -.13) * u, A(.11, .12, .13) * u * chest)); S.append(ball(FU + A(.035 * s, 0, .10) * u, A(.07, .10, .12) * u * lg * .8)); S.append(ball(FU * .6 + FL * .4 + A(.01 * s, -.06, 0) * r, A(.06, .07, .10) * r))
            S.append(ball(HU * .55 + HL * .45 + A(.02 * s, .075, 0) * r, A(.075, .085, .14) * r)); S.append(ball(HU * .6 + HL * .4 + A(.01 * s, -.085, .01) * r, A(.065, .075, .13) * r)); S.append(cap(b['Neck1'] + A(.09 * s, -.02, .06) * u, b['Neck4'] + A(.040 * s, -.03, 0) * u, .055 * u, .034 * u)); S.append(ball(FF, .058 * r))
        e = H((.0425 if st else .0370) * s * sk, .443 + (.012 if st == 0 else .004 * dg), .459 + (.006 if st == 0 else 0)); out = (A(.80 * s, .56, .12), A(.66 * s, .74, .12), A(.66 * s, .74, .12))[st - 1] if st else A(.42 * s, .90, .10); er = (.0345, .0215, .0150, .0135)[st] * hs; m.lids(e, out, er, (.15, .22, .22, .22)[st], (1.10, 1.12, 1.18, 1.20)[st]); W_[n] = (e, out, er)
        if st == 0: S.append(cap(e + A(-.010 * s, .012, .022) * hs * er / (.024 * hs), e + A(.010 * s, -.018, .018) * hs * er / (.024 * hs), .0072 * hs, .0082 * hs, 10, 3))
        else: S.append(cap(e + A(-.45 * s, 1.5, .70 + .12 * (1 - dg)) * er, e + A(.50 * s, -1.5, 1.08) * er, (.45 + .2 * dg) * er, (.6 + .3 * dg) * er, 10, 3))      # the bony brow, angled down to the front
    # the head: skull, muzzle, the tip of the nose
    S.append(ball(H(0, .392, .456), h((.055, .066, .053)) * sk)); S.append(cap(H(0, .425, .440), H(0, .498, .428), h(.039) * (1.1 if st == 0 else 1), h((.029, .025, .023, .023)[st]), 18, 5, (1, .80))); S.append(ball(H(0, .514, .431), h((.0215, .014, .0135)) * (1.15 if st == 0 else 1)))
    m.jaw.append(cap(H(0, .412, .412 - .003 * dg), H(0, .493, .4075 - .004 * dg), h(.031 + .003 * dg), h(.0205 + .003 * dg), 16, 4, (1, .46 + .14 * dg)))
    if st: S.append(cap(H(0, .432, .4640), H(0, .508, .4480), h(.027), h(.016), 16, 4, (1, .42))); m.jaw.append(ball(H(0, .490, .401 - .004 * dg), h((.018, .016, .011)) * (1 + .2 * dg)))
    vox = (.0150, .0140, .0135, .0130)[st] * u; kw = dict(vox=vox, fill=1.1, soft=3)
    # the grown seat of the big ones: a hollow over the withers in front of the wings, his legs go round the base of the neck
    seat = None
    if st >= 2:
        ys = C[1] - .01 * u; a, f = m.fused(vox, 1.1, 3); bv0 = BVHTree.FromPolygons(a.tolist(), [tuple(int(i) for i in x) for x in f]); zt = float(bv0.ray_cast(Vector((0, ys, 50)), Vector((0, 0, -1)))[0][2]); seat = dict(y=ys, z=zt, full=.30, fall=(.62, .85)[st - 2])

    def carve(V):
        if seat is None: return V
        V = V.copy(); wy = np.array([1 - sm((abs(y - seat['y']) - seat['full']) / (seat['fall'] - seat['full'])) for y in V[:, 1]]); d = seat['z'] - V[:, 2]; hw = .205 + .26 * np.array([sm((q - .32) / .45) for q in d]) + np.clip(d - .78, 0, None) * 2.2
        ok = (d > -.6) & (wy > 0) & (d < 1.6); lim = np.where(ok, np.minimum(1, hw / np.maximum(np.abs(V[:, 0]), 1e-6)), 1); V[:, 0] *= 1 + (lim - 1) * wy; top = (d < .25) & (d > -.6); V[top, 2] -= .05 * wy[top] * np.clip(1 - np.abs(V[top, 1] - seat['y']) / .3, 0, 1); return V
    a, f = m.fused(vox, 1.1, 3); a = carve(a); bv = BVHTree.FromPolygons(a.tolist(), [tuple(int(i) for i in x) for x in f])

    def hit(o_, d, far=100.):
        q = bv.ray_cast(Vector(A(*o_)), Vector(unit(A(*d))), far); return (np.array(q[0]), unit(np.array(q[1]))) if q[0] is not None else (A(*o_), -unit(A(*d)))
    topz = lambda y, x=0.: hit((x, y, 60.), (0, 0, -1))[0]
    for s, n in sides:
        e, out, er = W_[n]; eye2(m, e, out, er, (1.05, 1.0, .95, .95)[st], ((.80, .80), (.40, .64), (.15, .80), (.13, .80))[st], ([(-.30, .50, .20), (.32, -.22, .09)], [(-.3, .5, .13)], [(-.3, .5, .10)], [(-.3, .5, .10)])[st]); m.put(ball(H(.0095 * s, .522, .4335), h((.0038, .0030, .0026)), 6, 4), MOUTH, WETBLACK, near='Head')
        # head fins that turn with the head
        fn = [(.75 * s, -.25, .85), (.85 * s, -.55, .52), (.88 * s, -.75, .12), (.80 * s, -.80, -.25)]; m.fin(H(.046 * s * sk, .400, .442), fn[:(3, 4, 4, 4)[st]], np.array([.085, .105, .095, .070]) * hs * (.42, .95, 1.1, 1.25)[st], MEMBRANE, near='Head', r=.0032 * hs)
        # the crown: brow crystals, then horns of clear crystal, at the master a high crown over brow and neck
        nc = (3, 5, 7, 9)[st]
        for i in range(nc): a_ = i / (nc - 1.); p = H((.008 + .012 * (i % 3) + .022 * a_) * s * sk, .445 - .086 * a_, .496 + (sk - 1) * .05 - .030 * a_ ** 2); m.gems(p, (.34 * s + .5 * s * a_, -.40 - .5 * a_ - (.7 if st == 3 else 0), 1 - .35 * a_ - (.35 if st == 3 else 0)), (.0055, .0095, .0125, .0150)[st] * hs * (1 - a_ * .4), (.018, .040, .060, .058)[st] * hs * g.uniform(.8, 1.25) * (1.25 - .5 * abs(a_ - .45)), near='Head')
        if st: m.gems(H(.036 * s, .372, .488), (.42 * s, -.85, .55), (0, .0125, .0150, .0170)[st] * hs * (1.5 if sire else 1), (0, .095, .135, .170)[st] * hs * (2.6 if sire else 1), near='Head', jag=.18, sides=6)      # the horn
        if st >= 2: m.gems(H(.050 * s, .385, .468), (.75 * s, -.80, .25), (0, 0, .0110, .0135)[st] * hs, (0, 0, .085, .150)[st] * hs, near='Head', jag=.18); m.gems(H(.040 * s, .410, .418), (.80 * s, -.55, -.35), .0085 * hs, (0, 0, .045, .075)[st] * hs, near='Head')
        if st == 3:
            for i, (x_, L_, lean) in enumerate(((.016, .215, .62), (.037, .150, .40))):      # thick main crystals from the brow, swept back over the neck, small ones round their feet
                m.gems(H(x_ * s, .400 - .014 * i, .494), (.10 * s + .32 * s * i, -.90, lean), .034 * hs * (1 - .2 * i), L_ * hs * (1.08 if s > 0 else .94), near='Head', jag=.1, sides=6)
                for j in range(3): m.gems(H((x_ + .012 * (j - 1)) * s, .414 - .014 * i + .008 * j, .492), (.3 * s * (j - 1) + .1 * s, -.55, .8), .010 * hs, g.uniform(.035, .055) * hs, near='Head')
            for j, nm in enumerate(('Neck4', 'Neck3')):      # the crown goes on down the neck
                q, nn = hit(b[nm] + A(.10 * s * u, -.5 * u, .5 * u), b[nm] - (b[nm] + A(.10 * s * u, -.5 * u, .5 * u))); m.gems(q - nn * .02 * u, nn + A(.25 * s, -.5, .2), .034 * u, (.26, .20)[j] * u * g.uniform(.9, 1.1), near=nm, sides=6)
        # shoulder crystals
        sh = b['ForeUpper.' + n] + A(.10 * s, -.03, .16) * u
        for i in range((1, 3, 4, 6)[st]): a_ = i * 2.4; q, nn = hit(sh + A(s * u, .05 * u * math.sin(a_), .5 * u + .05 * u * math.cos(a_)), (-s, 0, -.5)); m.gems(q - nn * .01 * u, nn + A(.2 * s, -.35 + .3 * math.sin(a_), .5), (.016, .020, .024, .027)[st] * u, (.04, .09, .12, .17)[st] * u * g.uniform(.75, 1.2))
        # wings of thin ice
        Sh, E, Cw = b['WingArm.' + n] * A(s, 1, 1), b['WingFore.' + n] * A(s, 1, 1), b['WingHand.' + n] * A(s, 1, 1); L = float(np.linalg.norm(Cw - E)) * (.80, 1., 1., 1.04)[st] * (1.3 if sire else 1); tips = [Cw + A(1.26, .50, .16) * L, Cw + A(1.16, -.46, .06) * L, Cw + A(.58, -1.06, -.04) * L]
        Hh = A(.10 * u, yb(.22), zb(.2) + .10 * u) if st < 2 else A(.14 * u, yb(.30), zb(.3) + .12 * u); bn = ['WingArm.' + n, 'WingFore.' + n, 'WingHand.' + n, 'WingFinger1.' + n, 'WingFinger2.' + n, 'WingFinger3.' + n, 'Spine']; wr = np.array((.019, .014, .010, .0075)) * u / .36 * (1.25, 1., 1., 1.05)[st]
        (pets.Pet.wing if st < 2 else Model.wing)(m, s, Sh, E, Cw, tips, Hh, bn, tuple(wr), .16); tw = [t * A(s, 1, 1) for t in tips]; Cs = Cw * A(s, 1, 1); Es = E * A(s, 1, 1)
        if st == 3:      # light in the veins
            for i, t in enumerate(tw): m.bolt(Cs + A(0, 0, wr[3] * 1.2), t + A(0, 0, wr[3] * 1.2), wr[3] * .26, wt='WingFinger%d.' % (i + 1) + n, bend=.003, kind=LIGHT, group=i)
            m.bolt(Es + A(0, 0, wr[1] * 1.2), Cs + A(0, 0, wr[2] * 1.3), wr[3] * .3, wt='WingFore.' + n, bend=.003, kind=LIGHT)
        if st == 3:      # crystal cuffs on the legs
            for nm, lo, hi_, cnt, sc in (('ForeLower.', 'ForeLower.', 'ForeFoot.', 7, 1.), ('HindLower.', 'HindLower.', 'HindFoot.', 7, 1.1)):
                A0 = b[lo + n] + A(.045 * s * u, 0, 0); B0 = b[hi_ + n] + A(.045 * s * u, 0, 0)
                for i in range(cnt): a_ = -1.9 + 3.8 * i / (cnt - 1.); c_ = A0 + (B0 - A0) * (.50 + .12 * (i % 2)); d = A(math.cos(a_) * s, -math.sin(a_) * .9 - .1, 0); m.gems(c_ + d * .050 * u * lg, d * .8 + A(0, -.25, 1.0), .028 * u * sc, (.20 - .06 * abs(a_) / 1.9) * u * sc * g.uniform(.85, 1.15), near=nm + n, sides=5, slot=(GLOW if i % 2 else CRYSTAL))
        if st >= 2:      # the seat: horns to hold and a ledge for each foot
            m.dslot = CRYSTAL; ys, zs = seat['y'], seat['z']; q = topz(ys + .40, .14 * s); m.gems(q - A(0, 0, .05), (.30 * s, .15, 1), .040, .36, near='Neck1', sides=6, jag=.08); m.gems(q + A(.03 * s, -.06, -.04), (.6 * s, -.3, 1), .028, .16, near='Neck1')
            fy = ys + .10; fz = zs - .78; q, nn = hit((s * 3., fy, fz), (-s, 0, 0))
            for dy, hh in ((-.10, .25), (.03, .30), (.15, .24)): m.gems(q + A(-.05 * s, dy, -.03), (s, dy * .8, .10), .075, hh + .05, near='Chest', sides=6, jag=.06, tip=(.5, .8))
            m.dslot = GLOW; seat['foot' + n] = q + A(.12 * s, .03, .05); seat['hold' + n] = q * 0 + topz(ys + .40, .14 * s) + A(.08 * s, .04, .27)
        # what the heart grows, one step for each level
        m.step(2)
        for i in range(4): a_ = i * 1.7 + 1; q, nn = hit(sh + A(s * u, .09 * u * math.sin(a_), .5 * u + .08 * u * math.cos(a_)), (-s, 0, -.5)); m.gems(q - nn * .01 * u, nn + A(.2 * s, -.35 + .3 * math.sin(a_), .5), .024 * u * big, g.uniform(.11, .16) * u * big)
        m.step(4)
        for i in range(3): a_ = i / 2.; m.gems(H((.020 + .016 * a_) * s, .392 - .030 * a_, .492 - .012 * a_), (.30 * s + .35 * s * a_, -.95, .62 - .25 * a_), .0125 * hs, (.115 - .028 * a_) * hs * big * g.uniform(.9, 1.1), near='Head', jag=.18)
        el = b['ForeLower.' + n] + A(.045 * s * u, 0, 0)
        for i in range(3): a_ = i * 2.1; m.gems(el + A(math.cos(a_) * s, -.6, .3) * .05 * u * lg, (.9 * s * (1 if math.cos(a_) > -.5 else .4), -.75, .35 + .3 * math.sin(a_)), .022 * u * big, g.uniform(.10, .15) * u * big, near='ForeUpper.' + n)
        m.step(5)
        for i in range(3): t = (i + .5) / 3; p = Es * (1 - t) + Cs * t; m.gems(p + A(0, 0, wr[1] * .5), (0, .45, 1), .020 * u * big, g.uniform(.09, .13) * u * big, near='WingFore.' + n)
        hp = b['HindUpper.' + n] + A(.06 * s, .02, .10) * u
        for i in range(3): a_ = i * 2.1; q, nn = hit(hp + A(s * u, .06 * u * math.sin(a_), .4 * u + .06 * u * math.cos(a_)), (-s, 0, -.4)); m.gems(q - nn * .01 * u, nn + A(.2 * s, -.45 + .3 * math.sin(a_), .5), .024 * u * big, g.uniform(.12, .17) * u * big, near='HindUpper.' + n)
        m.step(1)
    # the clear ridge along neck, back and tail: blades that lean back and catch the light
    line = tl[::-1][1:] + [A(0, yb(t), zb(t)) for t in (.0, .3, .6, .9)] + nk[1:]; line = np.array(line); seg = np.linalg.norm(np.diff(line, axis=0), axis=1); cum = np.concatenate([[0], np.cumsum(seg)]); at = lambda q: np.array([np.interp(q, cum, line[:, i]) for i in range(3)])

    def ridge(q, off=0.):
        c = at(q); t = unit(at(min(q + .02 * u, cum[-1])) - at(max(q - .02 * u, 0))); up = np.cross(A(1, 0, 0), t); up = up if up[2] > 0 else -up; p, nn = hit(c + up * 1.2 * u + A(off, 0, 0), -up, 1.2 * u); return p, up, t
    nr_ = 16 if sire else (9, 18, 26, 34)[st]; inseat = lambda p: seat is not None and abs(p[1] - seat['y']) < .52; hy = Hd[1] - .06 * hs
    for i in range(nr_):
        t = (i + .5) / nr_; p, up, tn = ridge(cum[-1] * (.04 + .93 * t)); tt = 1 - t      # tt 0 at the head, 1 at the tail's end
        if inseat(p) or p[1] > hy: continue
        m.gems(p - up * .012 * u, up - tn * (.55 if tt > .4 else .8) + A(g.uniform(-.08, .08), 0, 0), (.022, .026, .027, .028)[st] * u * (1 - tt * .5) * sr, (.05, .11, .13, .16)[st] * u * (1.15 - .60 * tt) * sr * (1.25 if sire else 1) * g.uniform(.85, 1.2), sides=4, jag=.2)
    if seat is not None:      # a low pommel in front and a small rest behind
        m.dslot = CRYSTAL; ys = seat['y']; q = topz(ys + .34); m.gems(q - A(0, 0, .04), (0, .25, 1), .060, .17, near='Neck1', sides=6, jag=.06, tip=(.6, 1.)); m.gems(q + A(0, .09, -.03), (0, .5, 1), .045, .20, near='Neck1')
        q = topz(ys - .36); m.gems(q - A(0, 0, .04), (0, -.35, 1), .070, .24, near='Chest', sides=6, jag=.06, tip=(.6, 1.)); m.gems(q + A(0, -.10, -.03), (0, -.6, 1), .05, .26, near='Chest')
        seat['seat'] = topz(ys) + A(0, 0, .0); m.dslot = GLOW
    # the chest crystal: the heart's lantern
    p, nn = hit((0, C[1] + 1.5 * u, C[2] - .06 * u), (0, -1, -.06)); cr = (.040, .046, .058, .085)[st] * u; m.burst(p - nn * cr * .6, (0, .90, -.12), cr, cr * (2.6, 3.0, 3.2, 3.4)[st], (3, 5, 7, 10)[st], 1.05, GLOW, near='Chest')
    if st == 3:
        for i in range(8): a_ = i * .785; m.gems(p + A(math.cos(a_) * 1.25, 0, math.sin(a_) * 1.1 - .2) * cr * 1.5, (math.cos(a_) * .9, .7, math.sin(a_) * .9), cr * .55, cr * g.uniform(1.6, 2.4), CRYSTAL, near='Chest')
    if st >= 1: ttip = tl[-1]; m.burst(ttip + A(0, .04 * u, 0), (0, -1, .12), (0, .016, .022, .042)[st] * u, (0, .07, .11, .30)[st] * u, (0, 3, 5, 11)[st], 1.15, GLOW, near='Tail8')
    m.step(2)
    for i in range(4): a_ = i * 1.57 + .5; m.gems(p + A(math.cos(a_), 0, math.sin(a_)) * cr * 1.3, (math.cos(a_) * .8, .75, math.sin(a_) * .8 - .2), cr * .6, cr * g.uniform(2.0, 2.8) * big, GLOW, near='Chest')
    m.step(3)
    for i in range((5, 7, 9, 11)[st]):
        t = (i + .5) / (5, 7, 9, 11)[st]; q, up, tn = ridge(cum[-1] * (.30 + .52 * t), g.uniform(-.015, .015) * u)
        if inseat(q): continue
        m.gems(q - up * .015 * u, up - tn * .5 + A(g.uniform(-.2, .2), 0, 0), .034 * u * big, (.22 - .03 * abs(t - .5)) * u * big * g.uniform(.9, 1.12), sides=4, jag=.2)
    m.step(5)
    for i in range(6): a_ = i * 2.4; m.gems(tl[-2] + A(0, -.006 * u * (i % 3), 0), (math.cos(a_), -.35 + .22 * (i % 4), math.sin(a_)), .026 * u * big, g.uniform(.13, .22) * u * big, near='Tail8')
    m.step(1)
    # scale shingles over back, flanks, neck and tail
    w0 = (.100, .085, .062, .050)[st] * u; legs = [(b[a_ + n] + A(.045 * s * u, 0, 0), b[b_ + n] + A(.045 * s * u, 0, 0), rr * u * lg) for s, n in sides for a_, b_, rr in (('HindUpper.', 'HindLower.', .17), ('ForeUpper.', 'ForeLower.', .12))]; zl = min(b['ForeLower.L'][2], b['HindLower.L'][2]) * .9; skip = lambda q, nn: nn[2] < -.25 or q[2] < zl or (st >= 1 and min(dseg(q, a_, b_) - rr for a_, b_, rr in legs) < 0) or q[1] > Hd[1] - .03 * hs + (q[2] - Hd[2]) * .5 or (seat is not None and abs(q[1] - seat['y']) < .36 and abs(q[0]) < .30 and seat['z'] - q[2] < .9)
    count = 0 if sire or st == 0 else m.shingles(bv, line, 2.25, w0, .50 * u, skip=skip, shade=lambda q, nn: 1 - .52 * float(np.clip((nn[2] + .05) / .45, 0, 1))); m.shingled = getattr(m, 'shingled', np.zeros((1, 3)))
    if st >= 1 and not sire:      # scales down the outside of the legs
        for s, n in sides:
            for nm in (('ForeFoot.', 'ForeLower.', 'ForeUpper.'), ('HindFoot.', 'HindLower.', 'HindUpper.')):
                ln_ = [b[q + n] + A(.045 * s * u, 0, 0) for q in nm]; ln_.append(ln_[-1] + A(0, 0, .16 * u)); count += m.shingles(bv, ln_, 3.1, w0 * .9, .30 * u * lg, skip=lambda q, nn, s=s: q[2] < .09 * u or nn[0] * s < .12 or nn[2] < -.5, shade=lambda q, nn: .55)
    if False:
        eyes = [W_[n][0] for s, n in sides]; count += m.shingles(bv, [b['Neck4'], Hd + A(0, 0, .02 * hs), H(0, .47, .45), H(0, .515, .44)], 1.45, w0 * (.75, .75, .62, .58)[st], .13 * hs, skip=lambda q, nn: min(np.linalg.norm(q - e_) for e_ in eyes) < W_['L'][2] * 1.9 or q[1] < Hd[1] - .035 * hs + (q[2] - Hd[2]) * .5 or nn[2] < -.1)
    if seat is not None:
        for d_ in (.1, .3, .5, .75): print('SEAT half width at depth', d_, round(float(hit((3., seat['y'], seat['z'] - d_), (-1, 0, 0))[0][0]), 3), flush=True)
    print('GLINT stage', st, 'u %.3f head %.3f shingles' % (u, k), count, flush=True)
    xo = lambda V: V[:, 0] * .36 / u; yo = lambda V: .215 + (V[:, 1] - C[1]) * .36 / u; zo = lambda V: .26 + (V[:, 2] - C[2]) * .36 / u; am = u / .36; ny = (Hd[1] - .10 * u)

    def sculpt(V, F, N, jaw):
        if jaw: return V
        V = carve(V); x, y, z = xo(V), yo(V), zo(V); front = np.clip(-N[:, 2] * 1.2 + np.clip((y - .22) * 9, 0, 1) * N[:, 1] * 1.3 - .25, 0, 1) * np.clip(1.25 - np.abs(x) / .055, 0, 1) * (V[:, 1] < ny); s_ = (y * .8 + z * np.clip((y - .2) * 12, 0, 1)) * (46, 46, 60, 70)[st]; saw = np.abs(np.modf(np.abs(s_))[0])
        V = V + N * (front * (saw - .4) * .0052 * am * (1, 1, .8, .7)[st])[:, None]; return V + N * (fbm(V / am, 22, 2, 5) * .0018 * am * (.4 if st == 0 else 1))[:, None]

    def slots(c, n, jaw):
        if jaw: return np.where(n[:, 2] > .55, MOUTH, BELLY), np.full(len(c), SCALES), np.where(n[:, 2] > .55, 0, TINT['ivory'])
        x, y, z = xo(c), yo(c), zo(c); bl = ((-n[:, 2] > .52) & (np.abs(x) < .050) & (c[:, 2] > zl * .8)) | ((y > .235) & (c[:, 1] < ny) & (n[:, 1] - n[:, 2] > .75) & (np.abs(n[:, 0]) < .58) & (np.abs(x) < .06))
        sh_ = m.shingled; under = np.array([((sh_ - q) ** 2).sum(1).min() < (w0 * .55) ** 2 for q in c]) & ~bl & (c[:, 1] < Hd[1] - .05 * hs)
        return np.where(bl, BELLY, HIDE), np.full(len(c), SCALES), np.where(bl, TINT['ivory'], np.where((n[:, 2] > .35) & (c[:, 1] < Hd[1] - .05 * hs) & (st > 0), TINT['frost'], TINT['ice']))
    kw.update(want=(2400, 3600, 6000, 7600)[st], sculpt=sculpt, slots=slots)
    if sire:      # the ancient father: all of it crystal and light
        for q in m.hard:
            kd = int(q['kind'][0]) % 32; sl = int(q['slot'][0]); lit = kd in (WING, LIGHT, IRIS, ARC) or sl in (GLOW, MEMBRANE); q['slot'] = np.full(len(q['V']), GLOW if lit else CRYSTAL); q['kind'] = np.full(len(q['V']), LIGHT if kd in (WING, LIGHT, IRIS, ARC) else GROWN); q['tint'] = np.zeros(len(q['V']), int)
        kw.update(want=3200, facet=True, sculpt=lambda V, F, N, jaw: V if jaw else carve(V), slots=lambda c, n, jaw: (np.full(len(c), CRYSTAL), np.full(len(c), GROWN)))
    return m, kw, seat


def man():
    """a plain grey standing man of 1.85 m, for the measure"""
    P = [cap((s * .10, 0, .08), (s * .11, 0, .95), .065, .085, 10, 3) for s in (-1, 1)] + [cap((0, 0, .95), (0, 0, 1.42), .15, .17, 12, 3, (1, .62)), cap((0, 0, 1.50), (0, 0, 1.62), .055, .05, 8, 2), ball((0, .01, 1.735), (.095, .105, .115), 12, 8)]
    P += [cap((s * .235, 0, 1.44), (s * .27, .02, .84), .052, .042, 8, 3) for s in (-1, 1)] + [ball((s * .11, .06, .04), (.05, .13, .04), 8, 5) for s in (-1, 1)]; V, F = W.join(*P); N = W.normals(V, F); n = len(V)
    return dict(V=V, N=N, T=np.asarray(F)[:, ::-1], show=np.full(n, HIDE), kind=np.full(n, clay.SKIN), tint=np.full(n, TINT['granite']), ao=np.ones(n), edge=np.full(n, .5))


def pictures(made, folder, tag=''):
    for k_, c in pets.GAME.items(): clay.TONES[TINT[k_]] = c
    os.makedirs(folder, exist_ok=True); M = man(); row = []; ks = sorted(made)
    for s in ks[::-1]: row += [(pets.at_level(made[s], 5), 40), (M, 40)]
    if len(ks) > 1:
        pets.stage(row, LOOK, os.path.join(folder, 'sheet%s.jpg' % tag), 105, pad=.35); pets.stage([(pets.at_level(made[s], 5), 180) for s in ks], LOOK, os.path.join(folder, 'outline_back%s.jpg' % tag), 70, black=True, pad=.4)
        pets.stage([(pets.at_level(made[s], 5), 90) for s in ks], LOOK, os.path.join(folder, 'outline_side%s.jpg' % tag), 110, black=True, pad=.4)
    for s in ks:
        L = pets.at_level(made[s], 5 if s != 3 else 1); w = float(np.ptp(L['V'][:, 1])); pets.stage([(L, 40), (L, 150)] + ([(M, 40)] if s >= 2 else []), LOOK, os.path.join(folder, 'close_s%s%s.jpg' % (s, tag)), 1500 / (w * 2.9), pad=.08 * w, elev=14)
        if s in (0, 1, 2, 3): K = dict(L); hd = made[s]['headbox']; keep = (L['V'][L['T']][:, :, 1].min(1) > hd[0]) & (L['V'][L['T']][:, :, 2].min(1) > hd[1]) & (np.abs(L['V'][L['T']][:, :, 0]).max(1) < hd[2]); K['T'] = L['T'][keep]; us_ = np.unique(K['T']); V2 = L['V'].copy(); bad = np.ones(len(V2), bool); bad[us_] = False; V2[bad] = V2[us_[0]]; V2[:, 2] -= V2[us_][:, 2].min(); K['V'] = V2; w = float(np.ptp(V2[us_][:, 1])); pets.stage([(K, 35), (K, 0), (K, 90)], LOOK, os.path.join(folder, 'head_s%s%s.jpg' % (s, tag)), 1500 / (w * 4.6), pad=.25 * w, elev=8)
        if s >= 2: sy = made[s]['seaty']; keep = (np.abs(L['V'][L['T']][:, :, 1].mean(1) - sy) < 1.3) & (np.abs(L['V'][L['T']][:, :, 0]).max(1) < 1.3); K = dict(L); K['T'] = L['T'][keep]; us_ = np.unique(K['T']); V2 = L['V'].copy(); bad = np.ones(len(V2), bool); bad[us_] = False; V2[bad] = V2[us_[0]]; K['V'] = V2; pets.stage([(K, 50), (K, 0), (K, 140), (M, 40)], LOOK, os.path.join(folder, 'seat_s%s%s.jpg' % (s, tag)), 150, pad=.3, elev=30)


if __name__ == '__main__':
    arg = sys.argv[sys.argv.index('--') + 1:]; raw, out, pic = arg[:3]; want = arg[3:] or ['0', '1', '2', '3']; os.makedirs(out, exist_ok=True); made = {}; apath = os.path.join(HERE, 'anchors.json'); anch = json.load(open(apath)) if os.path.exists(apath) else {}
    if 'sire' in want:
        bpy.ops.wm.read_factory_settings(use_empty=True); m, kw, seat = glint(os.path.join(raw, 'raw_%s_3.bin' % KEY), 3, True); path = os.path.join(out, 'pet_%s_sire.bytes' % KEY); L = m.finish(path, **kw); print('GLINT sire: triangles %s, outward %.3f, file %d KB, slots %s kinds %s' % ([pets.count(L, k_) for k_ in range(1, 6)], pets.outward(L), os.path.getsize(path) // 1024, np.unique(L['show']), np.unique(L['kind'] % 32)), flush=True)
        for k_, c in pets.GAME.items(): clay.TONES[TINT[k_]] = c
        K = pets.at_level(L, 5); M = man(); pets.stage([(K, 40), (K, 90), (M, 40)], LOOK, os.path.join(pic, 'sire.jpg'), 60, pad=.4); pets.stage([(K, 180), (K, 90)], LOOK, os.path.join(pic, 'sire_outline.jpg'), 45, black=True, pad=.4)
    for st in [int(x) for x in want if x != 'sire' and x != 'nopic']:
        bpy.ops.wm.read_factory_settings(use_empty=True); m, kw, seat = glint(os.path.join(raw, 'raw_%s_%d.bin' % (KEY, st)), st); path = os.path.join(out, 'pet_%s_s%d.bytes' % (KEY, st)); L = m.finish(path, **kw); made[st] = L; L['seaty'] = seat['y'] if seat else 0; Hd = m.b['Head']; L['headbox'] = (float(m.b['Neck4'][1] - .25 * (Hd[1] - m.b['Neck4'][1])), float(m.b['Neck4'][2]) - .3 * float(np.linalg.norm(Hd - m.b['Neck4'])), 6.5 * float(np.linalg.norm(Hd - m.b['Jaw'])))
        print('GLINT stage %d: triangles at heart level 1 to 5: %s, outward %.3f, file %d KB, height %.2f m' % (st, [pets.count(L, k_) for k_ in range(1, 6)], pets.outward(L), os.path.getsize(path) // 1024, L['V'][:, 2].max()), flush=True)
        if seat is not None:
            ga = lambda bone, p: [bone, round(float(p[0]), 3), round(float(p[2]), 3), round(float(p[1]), 3)]      # game axes: x side, y up, z forward
            anch[str(st)] = dict(seat=ga('Chest', seat['seat']), hold_l=ga('Neck1', seat['holdL']), hold_r=ga('Neck1', seat['holdR']), foot_l=ga('Chest', seat['footL']), foot_r=ga('Chest', seat['footR'])); json.dump(anch, open(apath, 'w'), indent=1)
    if made and 'nopic' not in want: pictures(made, pic, '' if len(made) == 4 else '_part')
