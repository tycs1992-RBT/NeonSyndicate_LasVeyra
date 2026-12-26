"""Skein, the stormskimmer, in its four growth stages (baby, junior, senior, master) and its ancient sire.
A slender winged serpent dragon: silver blue hide, skin wings with lit veins, two hind legs, a long finned tail.
Every part is placed from the bones of the stage, so each stage has its own body on its own skeleton.
blender -b --factory-startup -t 4 -P pet_skein.py -- <raw folder> <out folder> <picture folder> [stage numbers or "sire"] [nopics]"""
import os, sys, math, json
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, os.path.dirname(HERE))
import numpy as np
import bpy, stage_raw
pets = stage_raw.hook()
from clay import *
import clay
from pets import Pet, spike, at_level, count, outward
import wardrobe as W
import beasts as B

LOOK = {HIDE: (.80, .84, .90), BELLY: (.84, .86, .90), CRYSTAL: (.45, .86, .92), GLOW: (.15, .92, .90), CLAW: (.20, .27, .36), MEMBRANE: (.78, .88, .95), MOUTH: (.10, .05, .08), 'scale': 90, 99: (.45, .45, .45)}
O = A(0, .402, .476)      # where the head bone sat in the head drawing these numbers come from


def etube(P, RX, RZ, n=20):
    """a tube whose rings are ovals: RX across, RZ along the upright"""
    P = np.array(P, float); T = unit(np.gradient(P, axis=0)); V = []; m = len(P); a = np.arange(n) * 2 * math.pi / n
    for p, rx, rz, t in zip(P, RX, RZ, T): x = unit(np.cross(t, A(0, 0, 1))); y = np.cross(x, t); V.append(p + np.cos(a)[:, None] * x * rx + np.sin(a)[:, None] * y * rz)
    V = np.concatenate(V); F = W.tris(np.array([(i * n + (j + 1) % n, i * n + j, (i + 1) * n + j, (i + 1) * n + (j + 1) % n) for i in range(m - 1) for j in range(n)]))
    V = np.concatenate([V, P[:1], P[-1:]]); k = m * n; F = np.concatenate([F, [(j, (j + 1) % n, k) for j in range(n)], [((m - 1) * n + (j + 1) % n, (m - 1) * n + j, k + 1) for j in range(n)]]); return V, F


def smooth3(P, RX, RZ, k=3):
    P2, a = curve(P, RX, k); _, c = curve(P, RZ, k); return P2, a, c


def horn(base, d1, d2, L, r, n=6, k=7, p=2.0):
    """a horn that starts along d1 and bends over to d2"""
    t = np.linspace(0, 1, k)[:, None]; P = A(*base) + A(*d1) * L * t + A(*d2) * L * .6 * t ** p; return tube(P, r * (1 - t[:, 0] ** 1.2 * .93), n)


def ribbon(m, P, wd, x, near, slot=MEMBRANE, thick=.002):
    """a streamer: a band along a line"""
    P = np.array(P, float); x = unit(A(*x)); wd = np.broadcast_to(np.array(wd, float), (len(P),)); G = np.array([[p - x * w, p, p + x * w] for p, w in zip(P, wd)]); m.put(sheet(G, thick), slot, WING, P[0], near=near)


def wing(s, side, S, E, C, Fr, T, H, bones, r, sag=.30, n=7, slot=MEMBRANE, flank=None, veins=0, vr=.01):
    """a skin wing: arm, forearm, hand, four finger bones that stand as ridges, scalloped skin between them, skin back to the flank
    down to the hip, and veins of light in the skin that end at the fingertips"""
    mm = lambda p: A(p[0] * side, p[1], p[2]); S, E, C, Fr, H = mm(S), mm(E), mm(C), mm(Fr), mm(H); T = [mm(t) for t in T]; arm, fore, hand, f1, f2, f3, body, hip = bones; ix = s.names.index; plain = getattr(s, 'plain', False)
    DK, MD, PL = TINT['slate'], TINT['ice'], TINT['frost']; tt = lambda a: None if plain else s.hard[-1].__setitem__('tint', np.asarray(a, int))
    T4 = [T[0], T[1], Fr + ((T[1] - Fr) * .5 + (T[2] - Fr) * .5) * 1.05, T[2]]; FW = [{f1: 1.}, {f2: 1.}, {f2: .5, f3: .5}, {f3: 1.}]; nb = len(s.names)
    def row(d):
        w = np.zeros(nb)
        for k, x in d.items(): w[ix(k)] += x
        return w
    for a, b, ra, rb, bn in ((S, E, r[0], r[1], arm), (E, C, r[1], r[2], fore), (C, Fr, r[2], r[2] * .9, hand)): v = cap(a, b, ra, rb, 8, 3); s.put(v, HIDE, SCALES, wt=s.bone(bn, len(v[0]))); tt(np.full(len(v[0]), DK))
    v = ball(E, r[1] * 1.25, 8, 6); s.put(v, HIDE, SCALES, wt=s.bone(fore, len(v[0]))); tt(np.full(len(v[0]), DK))
    v = spike(C, (side * .35, .75, .45), (0, 0, 1), r[2] * 5.0, r[2] * .62); s.put(v, CLAW, HORN, wt=s.bone(hand, len(v[0])))
    for t, d in zip(T4, FW):      # the finger bones: ridges that stand out of the skin on both sides
        q = np.linspace(0, 1, n)[:, None]; bow = np.array([0, 0, 1.]) * np.linalg.norm(t - Fr) * .02; P = Fr + (t - Fr) * q + bow * np.sin(q * math.pi); v = tube(P, r[3] * 1.35 * (1 - q[:, 0] * .80), 5); s.put(v, HIDE, SCALES, wt=np.tile(row(d), (len(v[0]), 1))); tt(np.full(len(v[0]), DK))
        v = spike(t, t - Fr, (0, 0, 1), r[3] * 4, r[3] * .42); s.put(v, CLAW, HORN, wt=np.tile(row(d), (len(v[0]), 1)))
    def surf(i, u, v):
        """a point of the skin between finger i and the next, and what moves it"""
        k = math.sin(v * math.pi); p = Fr + ((T4[i] - Fr) * (1 - v) + (T4[i + 1] - Fr) * v) * u * (1 - sag * k * u ** 1.5) - A(0, 0, 1) * k * u * .03 * np.linalg.norm(T4[i] - Fr); h = max(0, 1 - u * 5) * .6
        return p, (row(FW[i]) * (1 - v) + row(FW[i + 1]) * v) * (1 - h) + row({hand: 1.}) * h
    us = np.linspace(0, 1, n); vs = np.linspace(0, 1, n)
    for i in range(3):
        G = np.zeros((n, n, 3)); wt = np.zeros((n * n, nb)); tn = np.zeros(n * n, int)
        for a, u in enumerate(us):
            for b, v in enumerate(vs): G[a, b], wt[a * n + b] = surf(i, u, v); tn[a * n + b] = DK if u > .93 else MD if u < .22 else PL
        v = sheet(G, r[3] * .16); s.put(v, slot, WING, wt=np.concatenate([wt, wt])); tt(np.concatenate([tn, tn]))
    n2 = n + 2 + (n % 2 == 0); G = np.zeros((n, n2, 3)); wt = np.zeros((n * n2, nb)); tn = np.zeros(n * n2, int)
    for b, v in enumerate(np.linspace(0, 1, n2)):
        top = Fr + (E - Fr) * v * 2 if v < .5 else E + (S - E) * (v * 2 - 1); low = T[2] * (1 - v) + H * v; k = .50 * math.sin(v * math.pi) + .50 * abs(math.sin(v * 2 * math.pi)); wv = np.clip((v - .62) / .38, 0, 1) ** 1.6
        for a, u in enumerate(us):
            p = top + (low - top) * u * (1 - sag * 1.1 * k * u ** 1.5); p = p - A(0, 0, 1) * k * math.sin(u * math.pi) * .02 * np.linalg.norm(C - S)
            if flank is not None: p = p * (1 - wv) + mm(flank(u)) * wv
            G[a, b] = p; q = a * n2 + b; far = u ** .8; tn[q] = DK if u > .93 else MD if u < .18 else PL
            wt[q, ix(fore if v < .5 else arm)] += (1 - far) * (1 - max(0, v * 2 - 1.4)); bw = far * v + (1 - far) * max(0, v * 2 - 1.4); wt[q, ix(body)] += bw * (1 - u * .8); wt[q, ix(hip)] += bw * u * .8; wt[q, ix(f3)] += far * (1 - v) * .8; wt[q, ix(fore)] += far * (1 - v) * .2
    wt /= wt.sum(1, keepdims=True); v = sheet(G, r[3] * .16); s.put(v, slot, WING, wt=np.concatenate([wt, wt])); tt(np.concatenate([tn, tn]))
    def vein(i, uv, rr):
        P = []; Wt = []
        for u, v in uv: p, w = surf(i, u, v); P.append(p + A(0, 0, 1) * rr * .2); Wt.append(w)
        k = len(P); R = rr * (1 - .65 * np.linspace(0, 1, k)); V = tube(P, R, 4); w = np.concatenate([np.repeat(np.array(Wt), 4, 0), Wt[:1], Wt[-1:]]); s.put(V, GLOW, LIGHT, wt=w, edge=.3)
    if veins:      # one vein beside each outer finger and the last one, running out to the fingertip, with branches into the skin
        for i, v0, sg_ in ((0, .13, 1), (1, .13, 1), (2, .87, -1)):
            tu = np.linspace(.06, .985, 9); vv = [v0 + (((1 if sg_ < 0 else 0) - v0) * t ** 4 if True else 0) + .02 * math.sin(t * 11 + i) * (1 - t) for t in tu]; vv = [(v0 + .02 * math.sin(t * 11 + i)) * (1 - t ** 4) if sg_ > 0 else 1 - (1 - v0 + .02 * math.sin(t * 11 + i)) * (1 - t ** 4) for t in tu]; vein(i, list(zip(tu, vv)), vr)
            for bi, (u0, du, dv) in enumerate(((.34, .26, .30), (.60, .24, .24))[:veins]):
                tb = np.linspace(0, 1, 5); st_ = v0 if sg_ > 0 else v0; vein(i, [(u0 + du * t, (v0 + sg_ * (dv * t ** .8 + .03 * math.sin(t * 7)))) for t in tb], vr * .75)
                if veins > 1 and bi == 0: vein(i, [(u0 + du * .55 + .16 * t, v0 + sg_ * (dv * .62 + .16 * t)) for t in np.linspace(0, 1, 4)], vr * .55)


VOX = (.0026, .0065, .012, .019)


def shingles(s, bv, line, span, w0, reach=.3, skip=None, tone=None):
    """rows of overlapping scale shingles over the back, round a line through the body (given from the tail to the head)"""
    from mathutils import Vector
    line = np.array(line, float); seg = np.linalg.norm(np.diff(line, axis=0), axis=1); cum = np.concatenate([[0], np.cumsum(seg)]); at = lambda q: np.array([np.interp(q, cum, line[:, k]) for k in range(3)])
    V = []; F = []; ed = []; dm = []; P = []; NN = []; q = 0.; row = 0; e = w0 * .35
    while q < cum[-1]:
        c = at(q); t = unit(at(min(q + e, cum[-1])) - at(max(q - e, 0))); sd = unit(np.cross(t, A(0, 0, 1))); up = np.cross(sd, t); rad = []
        for th in np.linspace(-span, span, 9):
            d = up * math.cos(th) + sd * math.sin(th); h = bv.ray_cast(Vector(c + d * reach), Vector(-d), reach)
            if h[0] is not None: rad.append(np.linalg.norm(np.array(h[0]) - c))
        if not rad: q += w0; continue
        rho = float(np.median(rad)); n = int(np.clip(round(2 * span * rho / w0), 3, 40)); w = 2 * span * rho / n * 1.25; ln = w * 1.20
        for j in range(n):
            th = -span + 2 * span * (j + .5 + (.5 if row % 2 else 0)) / n
            if th > span: continue
            d = up * math.cos(th) + sd * math.sin(th); h = bv.ray_cast(Vector(c + d * reach), Vector(-d), reach)
            if h[0] is None: continue
            p = np.array(h[0]); nn = unit(np.array(h[1]))
            if nn @ d < 0: nn = -nn
            if nn @ d < .35 or (skip is not None and skip(p, nn)): continue
            bk = -t - nn * (-t @ nn)
            if np.linalg.norm(bk) < .2: continue
            bk = unit(bk); x = np.cross(bk, nn); k = s.g.uniform(.9, 1.1); lift = w * .11 * k
            v = [p - bk * ln * .34 - nn * w * .07, p - x * w * .5 + bk * ln * .05 + nn * lift * .4, p + x * w * .5 + bk * ln * .05 + nn * lift * .4, p - x * w * .24 + bk * ln * .62 * k + nn * lift, p + x * w * .24 + bk * ln * .62 * k + nn * lift, p + bk * ln * .16 + nn * (lift * .7 + w * .07)]
            o = len(V); V += v
            for a, b_, e_ in [(0, 2, 5), (0, 5, 1), (1, 5, 3), (5, 2, 4), (5, 4, 3)]:
                if np.cross(v[b_] - v[a], v[e_] - v[a]) @ nn < 0: b_, e_ = e_, b_
                F.append((o + a, o + b_, o + e_))
            ed += [.10, .45, .45, 1., 1., .70]; dm += [.40, .85, .85, 1., 1., 1.]; P += [p] * 6; NN += [nn] * 6
        q += ln * .56; row += 1
    if not V: return 0
    V = np.array(V); F = np.array(F); i = F.ravel(); t_, w_ = B.onto(s.src, np.array(P)); wt = (s.r['W'][t_] * w_[:, :, None]).sum(1)
    s.put((V[i], np.arange(len(i)).reshape(-1, 3), np.array(ed)[i]), HIDE, SCALES, wt=wt[i], dim=np.array(dm)[i])
    if tone is not None: s.hard[-1]['tint'] = tone(np.array(P), np.array(NN))[i]
    return len(V) // 6


def eye(s, c, out, r, pupil, n=14):
    """a wet eyeball: black pupil, a ring of coloured iris, dark rim, and a spark of light high in it"""
    c = A(*c); u, w, d = frame(out); V, F = ball((0, 0, 0), 1, n, n - 1, np.stack([u, w, d])); q = np.arccos(np.clip(V @ d, -1, 1)); md = q[F].max(1) - .02; a0, a1 = pupil
    for lo, hi, sl, kd in ((-1, a0, MOUTH, WETBLACK), (a0, a1, GLOW, IRIS), (a1, 9, MOUTH, WETBLACK)):
        k = (md > lo) & (md <= hi) & (md < 1.75)
        if k.any(): v, f = W.keep(V, F, k); e = np.clip((np.arccos(np.clip(v @ d, -1, 1)) - a0) / (a1 - a0), 0, 1); s.put((c + v * r, f, e), sl, kd, c, near='Head')
    s.put(ball(c + unit(d + A(0, 0, 1) * .55) * r * .93, r * .17, 6, 4), GLOW, LIGHT, c, near='Head')


def build(raw, st, path, sire=False):
    bpy.ops.wm.read_factory_settings(use_empty=True); m = Pet(raw, 37 + st); b = m.b; S = m.soft; g = m.g; RV = m.r['V']; RW = m.r['W']
    u = float(np.linalg.norm(b['Chest'] - b['Pelvis'])); hb = b['Head']; hl = float(RV[:, 1].max() - hb[1]); q = hl / .131 * (1.22, 1.06, 1.12, 1.15)[st]; big = (1.0, 1.15, 1.3, 1.5)[st]; sg = 1.6 if sire else 1.
    m.plain = sire; m.tints[CLAW] = TINT['coal']; eyes = []
    if sire:      # the ancient father: the same beast as pure crystal light, with larger horns, mane, wings and tail
        put0 = m.put
        def put(VF, slot, kind, *a, **k): lit = kind in (LIGHT, ARC, IRIS) or (slot == GLOW and kind != GROWN); k.pop('tint', None); return put0(VF, GLOW if lit or slot == GLOW else CRYSTAL, LIGHT if lit else GROWN, *a, **k)
        m.put = put; m.step = lambda level: None
    rp = (.20, .165, .17, .185)[st] * u; rcx = (.27, .215, .180, .225)[st] * u; rcz = (.27, .23, .30, .32)[st] * u; rn = (.15, .115, .112, .105)[st] * u; dz = A(0, 0, -.04 * u)
    # the body line from the chest to the tip of the tail
    ch, sp, ro, pe = b['Chest'] + dz, b['Spine'] + dz, b['Root'] + dz, b['Pelvis'] + dz; tl = [b['Tail%d' % i] for i in range(1, 10)]; tip = tl[8] + (tl[8] - tl[7]) * 1.2
    P = [ch + A(0, .80 * rcz, .04 * u), ch + A(0, .42 * rcz, 0), ch, sp, ro, pe] + tl + [tip]
    wa = (.50, .47, .42, .41)[st]
    RX = [rcx * .30, rcx * .86, rcx, rcx * .97, (rcx + rp) * wa, rp * .98] + [rp * .88 * (1 - i / 10.3) ** .85 for i in range(1, 10)] + [rp * .03]
    RZ = [rcz * .30, rcz * .86, rcz, rcz * .93, (rcz + rp) * wa, rp * 1.08] + [rp * .98 * (1 - i / 10.3) ** .85 for i in range(1, 10)] + [rp * .03]
    P2, RX2, RZ2 = smooth3(P, RX, RZ); S.append(etube(P2, RX2, RZ2, 22)); S.append(ball(ch + A(0, .18 * rcz, -.42 * rcz), (rcx * .74, rcz * .80, rcz * .66))); ys = P2[::-1, 1]
    top = lambda y: float(np.interp(y, ys, (P2[:, 2] + RZ2)[::-1])); half = lambda y: float(np.interp(y, ys, RX2[::-1])); mid = lambda y: float(np.interp(y, ys, P2[::-1, 2]))
    # the neck
    NP = [ch + A(0, .05 * u, .02 * u)] + [b['Neck%d' % i] for i in range(1, 5)] + [hb + A(0, .04 * hl, 0)]; NR = np.array([1.45, 1.22, 1.06, .96, .90, .86]) * rn
    if st == 0: NR = NR * A(1, 1, 1, 1, 1.05, 1.1)
    if st == 3: NR = NR * A(.78, .88, .96, 1, 1, 1)
    N2, NR2 = curve(NP, NR, 3); S.append(etube(N2, NR2 * (.94 if st >= 2 else 1), NR2 * 1.08, 18)); nt = unit(np.gradient(N2, axis=0)); nup = np.cross(np.cross(nt, A(0, 0, 1)), nt) * -1; nup = np.where(nup[:, 2:3] < 0, -nup, nup)
    def nk(t, lift=0.):
        i = int(np.clip(t * (len(N2) - 1), 0, len(N2) - 1)); return N2[i] + nup[i] * (NR2[i] * 1.08 + lift), nup[i], nt[i], NR2[i]
    # the head, drawn round the head bone
    sn = (.52, .88, 1., 1.06)[st]      # the baby has a short muzzle
    def H(x, y, z):
        y = .44 + (y - .44) * sn if y > .44 else y; return hb + (A(x, y, z) - O) * q
    S.append(ball(H(0, .412, .487), np.array((.037, .046, .033)) * q * (A(1.25, 1.12, 1.30) if st == 0 else 1))); S.append(cap(H(0, .440, .482), H(0, .528, .4635), .0290 * q, (.0165 if st == 0 else .0135) * q, 16, 4, (1, .80))); S.append(ball(H(0, .533, .466), np.array((.0115, .010, .0085)) * q))
    m.jaw.append(cap(H(0, .432, .4635), H(0, .518, .4530), .0215 * q, .0105 * q, 14, 4, (1, .46)))
    if st: S.append(cap(H(0, .526, .4665), H(0, .560, .4555), .0105 * q, .0030 * q, 12, 3)); S.append(cap(H(0, .470, .4925), H(0, .530, .4735), .0075 * q, .0050 * q, 10, 3))      # a pointed beak tip and a ridge down the nose
    # shoulders and the grown seat of the big stages
    seat = None
    if st >= 2 and not sire:
        sy = ch[1] - .06 * u; sz = top(sy); seat = A(0, sy, sz - .02)
        S.append(ball((0, sy - .46, top(sy - .46) - .05), (.085, .24, .095)))      # the rest behind
        S.append(ball((0, sy + .30, top(sy + .30) - .02), (.10, .10, .07)))      # the root of the pommel
        if st == 3:
            pass
    R4 = [np.linalg.norm(b['WingHand.R'] - b['WingArm.R']) * k for k in (.034, .025, .018, .012)]; tips = []
    for k in (1, 2, 3):
        i = m.names.index('WingFinger%d.R' % k); fr = b['WingFinger1.R']; ok = (RW[:, i] > .5) & (RV[:, 0] > fr[0] - .01 * u); V = RV[ok]; tips.append(V[np.argmax(((V - fr) ** 2).sum(1))])
    tips = [A(*t) for t in tips]; L1 = float(np.linalg.norm(tips[0] - b['WingFinger1.R'])); wb = (.10, .22, .26, .28)[st]; tips[1] = tips[1] + A(0, -wb * L1, 0); tips[2] = tips[2] + A(-.04 * L1, -wb * 1.9 * L1, 0); tips = [b['WingFinger1.R'] + (t - b['WingFinger1.R']) * (1.3 if sire else 1) for t in tips]; lr = (.086, .068, .070, .072)[st] * u

    def side(s, n):
        S.append(ball(H(.022 * s, .425, .478), .021 * q)); bk = (.75, 1.25, 1.45, 1.6)[st]; S.append(cap(H(.015 * s, .478, .497), H(.039 * s, .426, .5075), .0062 * q * bk, .0078 * q * bk)); e = H((.0300 if st == 0 else .0265) * s, .446, .4905 + (.003 if st == 0 else 0)); out = A(.84 * s, .50, .10); r = (.0215, .0140, .0120, .0108)[st] * q
        eyes.append((e, r)); m.lids(e, out, r, .50 if st == 0 else .32, 1.06 if st == 0 else 1.18); eye(m, e, out, r, ((.80, .50, .42, .38)[st], 1.02), 18 if st == 0 else 14)
        m.put(ball(H(.0072 * s, .533, .4700), np.array((.0013, .0030, .0012)) * q, 8, 5), MOUTH, WETBLACK, near='Head')      # a slit of a nostril
        sr = lambda y: float(np.interp(y, [.44, .528], [.0290, .0165 if st == 0 else .0135])); sz_ = lambda y: float(np.interp(y, [.44, .528], [.482, .4635]))
        yl = np.linspace(.436 if st else .470, .533, 8); m.put(tube([H(s * sr(y) * (.93 if y < .52 else .55), y, sz_(y) - sr(y) * .50 + (.004 * (1 - (y - .436) / .1) ** 2 if st == 0 else 0)) for y in yl], .0017 * q, 4), MOUTH, WETBLACK, near='Head')      # the line of the mouth
        for y in np.linspace(.458, .520, (0, 5, 6, 7)[st]): m.put(spike(H(s * sr(y) * .80, y, sz_(y) - sr(y) * .56), (.15 * s, 0, -1), (0, 1, 0), (.0062 + .003 * (y < .47)) * q, .0019 * q, .3), CLAW, HORN, near='Head', tint='ivory')
        if st: m.fin(np.array([H(.0295 * s, .420, .472), H(.0305 * s, .412, .463), H(.0285 * s, .405, .455), H(.024 * s, .402, .449)]), [(.80 * s, -.75, -.10), (.70 * s, -.85, -.50), (.45 * s, -.80, -.85), (.15 * s, -.55, -1.)], np.array([.050, .064, .056, .036]) * q * (.8, .8, 1., 1.1)[st], 0, near='Head', r=.0028 * q, spine=CRYSTAL)      # cheek frill
        # the crest of the head: a soft fin for the young, horns for the grown
        L = (.036, .075, .085, .080)[st] * q
        m.fin(np.array([H(.012 * s, .428, .515), H(.022 * s, .408, .512), H(.030 * s, .394, .500), H(.034 * s, .392, .482), H(.030 * s, .396, .466)]), [(.10 * s, -.90, .75), (.30 * s, -1., .52), (.55 * s, -1., .28), (.70 * s, -1., 0), (.62 * s, -1., -.35)], np.array([1.15, 1.2, 1.05, .85, .60]) * L, 0, near='Head', r=.0030 * q, spine=CLAW if st == 0 else CRYSTAL)
        if st:
            hL = (0, .085, .150, .185)[st] * q * sg; m.put(horn(H(.017 * s, .425, .512), (.30 * s, -.30, .85), (.18 * s, -.85, -.05), hL, hL * .085, 6, 7), CRYSTAL, HORN, near='Head')
        if st >= 2: hL = (.085, .11)[st - 2] * q * sg; m.put(horn(H(.030 * s, .410, .498), (.70 * s, -.45, .45), (.20 * s, -.9, .1), hL, hL * .08, 5, 6), CRYSTAL, HORN, near='Head')
        # shoulder, wing
        sh = b['WingArm.' + n]; S.append(ball(sh * A(.82, 1, 1), (R4[0] * 1.5, R4[0] * 2.0, R4[0] * 1.5)))
        Hh = A(half(pe[1] + .05 * u) * .8, pe[1] + .05 * u, mid(pe[1] + .05 * u) + .05 * u); S0 = b['WingArm.R']
        def flank(t):
            y = S0[1] + (Hh[1] - S0[1]) * t; z = S0[2] + (Hh[2] - S0[2]) * t; rz_ = float(np.interp(y, ys, RZ2[::-1])); return A(half(y) * math.sqrt(max(.2, 1 - ((z - mid(y)) / rz_) ** 2)) * .93, y, z)
        wing(m, s, b['WingArm.R'], b['WingFore.R'], b['WingHand.R'], b['WingFinger1.R'], tips, Hh, ['WingArm.' + n, 'WingFore.' + n, 'WingHand.' + n, 'WingFinger1.' + n, 'WingFinger2.' + n, 'WingFinger3.' + n, 'Chest', 'Pelvis'], R4, .30, (5, 6, 7, 8)[st], flank=flank, veins=(0, 1, 2, 2)[st], vr=R4[3] * (.7, .7, .62, .58)[st])
        if st == 3:      # arcs along the wing edges
            E3 = [b['WingFore.R'], b['WingHand.R'], tips[0], tips[1], tips[2]]; bn3 = ['WingFore.', 'WingHand.', 'WingFinger1.', 'WingFinger2.', 'WingFinger3.']
            for i in range(4):
                for j in range(2): a = E3[i] * (1 - j * .5) + E3[i + 1] * j * .5; e2 = E3[i] * (.5 - j * .5) + E3[i + 1] * (.5 + j * .5); o = A(0, .06, .05) * u * g.uniform(.4, 1.); m.bolt((a[0] * s, a[1], a[2]) + o * .3, (e2[0] * s, e2[1], e2[2]) + o, R4[3] * .20, wt=bn3[i + j] + n, bend=.09, group=i + j)
        # hind leg
        hu, hk, hf, ht = (b[k + n] for k in ('HindUpper.', 'HindLower.', 'HindFoot.', 'HindToe.')); fw = unit(A(0, 1, 0)); S.append(ball(hu * A(.86, 1, 1) + (hk - hu) * .12, (lr * 1.45, lr * 2.6, lr * 2.4)))
        S.append(cap(hu, hk, lr * 1.95, lr * 1.05)); S.append(ball(hu + (hk - hu) * .40 + A(lr * .25 * s, -lr * .7, 0), (lr * 1.45, lr * 1.8, lr * 2.0))); S.append(ball(hk + A(0, lr * .25, 0), lr * 1.12))      # thigh and knee
        S.append(cap(hk, hf, lr * .92, lr * .46)); S.append(ball(hk + (hf - hk) * .25 + A(0, -lr * .40, 0), (lr * .80, lr * .95, lr * 1.15))); S.append(ball(hf + A(0, -lr * .25, 0), lr * .66))      # shank, calf and hock
        ft = ht + A(0, 0, lr * .42); S.append(cap(hf, ft, lr * .46, lr * .44)); S.append(ball(ft + A(0, lr * .35, -lr * .10), (lr * .80, lr * 1.0, lr * .42)))
        for dx in (-.62, 0, .62):      # three long toes that curl down to their claws, and one behind
            p0 = ft + A(dx * lr * .55, lr * .7, -lr * .12); p1 = ft + A(dx * lr * 1.55, lr * 2.1, lr * .12); p2 = p1 + A(dx * lr * .5, lr * .95, -lr * .30); S.append(cap(p0, p1, lr * .30, lr * .25, 8, 3)); S.append(cap(p1, p2, lr * .25, lr * .19, 8, 3)); S.append(ball(p1 + A(0, 0, lr * .06), lr * .30, 8, 6))
            m.put(spike(p2, (dx * .5, 1, .25), (0, 0, 1), lr * 1.5, lr * .21, .8), CLAW, HORN, near='HindToe.' + n)
        p1 = ft + A(-lr * .25 * s, -lr * 1.1, lr * .0); S.append(cap(ft, p1, lr * .30, lr * .20, 8, 3)); m.put(spike(p1, (0, -1, .25), (0, 0, 1), lr * 1.2, lr * .19, .8), CLAW, HORN, near='HindToe.' + n)
        # fins at the hip, streaming back
        fy = pe[1] + .10 * u; fz = mid(fy) + .10 * u; fx = half(fy) * .85; k = (.75, 1., 1.1, 1.15)[st] * u
        m.fin(np.array([(fx * s, fy + .06 * u, fz), (fx * s, fy, fz - .02 * u), (fx * s, fy - .07 * u, fz - .03 * u), (fx * s * .95, fy - .14 * u, fz - .03 * u)]), [(.95 * s, -.45, -.25), (.85 * s, -.85, -.30), (.60 * s, -1.1, -.30), (.32 * s, -1.2, -.22)], np.array([.30, .46, .50, .34]) * k, 0, near='Pelvis', r=.010 * u)
        for j, ti in enumerate(((), (), (3,), (2, 5))[st]):      # wing fins along the tail of the grown
            c = b['Tail%d' % ti]; d = unit(b['Tail%d' % (ti + 1)] - c); rr = half(c[1]) * .8; kk = u * (.9 - .22 * j) * (1, 1, 1, 1.05)[st]
            m.fin(np.array([c + A(rr * s, 0, 0) - d * .08 * u, c + A(rr * s, 0, 0), c + A(rr * s, 0, 0) + d * .08 * u]), [(.9 * s, -.6, -.22), (.72 * s, -1., -.25), (.4 * s, -1.2, -.15)], np.array([.30, .42, .34]) * kk, 0, near='Tail%d' % ti, r=.009 * u)
        # the end of the tail
        c = tl[8]; d = unit(tl[8] - tl[7])
        if st == 0:
            t = np.linspace(0, 1, 9); L = 1.0 * u; Pp = [c + d * L * a + A(s * (.10 * a + .05 * math.sin(a * 7)) * u, 0, (.05 * math.sin(a * 6 + s)) * u - .10 * u * a * a) for a in t]; ribbon(m, Pp, .028 * u * (.4 + np.sin(t * math.pi) * .9), (.3 * s, 0, 1), 'Tail9', thick=.0012)
        else:
            k = (0, .85, .95, 1.15)[st] * u * (1.5 if sire else 1); rr = half(c[1]) * .7
            m.fin(np.array([c + A(rr * s, 0, 0) - d * .10 * u, c + A(rr * s, 0, 0) - d * .03 * u, c + A(rr * s, 0, 0) + d * .04 * u, c + A(rr * s * .5, 0, 0) + d * .10 * u]), [(.95 * s, -.75, .12), (.80 * s, -1.0, .10), (.45 * s, -1.2, .05), (.12 * s, -1.0, 0)], np.array([.42, .66, .62, .36]) * k, 0, near='Tail9', r=.009 * u)
        if seat is not None:      # horns to hold on to and ledges for the feet, grown from the body
            hy = seat[1] + .42; pz = top(hy)
            hp, hn, _, hr = nk(.16); hp = A(.105 * s + hn[0], seat[1] + .45, 0); hp[2] = seat[2] + .16
            m.put(horn((.11 * s, seat[1] + .36, seat[2] + .02), (.30 * s, .10, 1), (.10 * s, .75, -.25), .30, .040, 6, 7), CRYSTAL, HORN, near='Chest'); hold[n] = A(.20 * s, seat[1] + .50, seat[2] + .26)
            fy2 = seat[1] + .45; fz2 = seat[2] - .75; fx2 = max(half(fy2) * math.sqrt(max(.05, 1 - ((fz2 - mid(fy2)) / (rcz * 1.0)) ** 2)), .12) + .02
            m.put(plate((fx2 * s + .04 * s, fy2, fz2 - .025), (.30 * s, 0, 1), (0, -1, 0), .19, .32, .014, .012, g), CRYSTAL, GROWN, near='Chest'); foot[n] = A(fx2 * s + .07 * s, fy2, fz2)
            S.append(ball((fx2 * s - .05 * s, fy2, fz2 - .03), (.10, .20, .09)))
    hold = {}; foot = {}
    for s, n in ((-1, 'L'), (1, 'R')): side(s, n)
    # the fin along the back (it leaves the seat free)
    y0 = (seat[1] - .50) if seat is not None else ch[1] + .10 * u; y1 = tl[6][1]; ns = (9, 12, 15, 20)[st]; yy = np.linspace(y0, y1, ns); f = (.8, 1., .85, .75)[st]
    m.fin(np.stack([0 * yy, yy, np.array([top(y) for y in yy]) - .012 * u], 1), [(0, -1.1, .75)] * ns, (.08 + .09 * np.sin(np.linspace(.12, 1, ns) * math.pi)) * u * f, 0, r=.008 * u, spine=CLAW if st == 0 else CRYSTAL, sag=.30)
    # crystal along the neck: nubs for the junior, spines for the senior, the crown of blades for the master
    if st == 1:
        for i in range(5): p, up_, t_, r_ = nk(.25 + i * .15, -.01 * u); m.gems(p, up_ - t_ * .7, .012 * u, g.uniform(.05, .075) * u, near='Neck%d' % min(4, 1 + i))
    if st == 2:
        for i in range(8): p, up_, t_, r_ = nk(.30 + i * .085, -.01 * u); m.gems(p, up_ - t_ * .7, .013 * u, g.uniform(.07, .11) * u, near='Neck%d' % min(4, 1 + i // 2), sides=5)
    if st == 3:
        for i in range(13):      # down the back of the neck
            p, up_, t_, r_ = nk(.22 + i * .058, -.02 * u); a = (i % 3 - 1) * .32; sd = A(1, 0, 0) * a; m.gems(p + sd * r_ * .6, up_ + sd * .7 - t_ * .55, (.026 + .007 * (i % 2)) * u, g.uniform(.20, .30) * u * (.70 + .6 * i / 12) * sg, near='Neck%d' % min(4, 1 + i // 3), sides=5, jag=.2)
        for i in range(11):      # the crown over the skull
            a = -1.25 + 2.5 * i / 10; p = H(.030 * math.sin(a), .405 - .012 * math.cos(a), .487 + .030 * math.cos(a)); m.gems(p, (math.sin(a) * .8, -.55 - .15 * (i % 2), math.cos(a) * .9 + .2), .0075 * q * g.uniform(.85, 1.2), (.085 + .075 * math.cos(a) ** 2) * q * g.uniform(.85, 1.15) * (1.35 if sire else 1), near='Head', sides=5, jag=.2)
        for i in range(5): p = H(0, .455 - i * .013, .512 + i * .002); m.gems(p, (g.uniform(-.1, .1), -.5, 1), .0045 * q, (.030 + .012 * i) * q, near='Head', sides=5)
        c = hb + A(0, .05 * hl, 1.20 * hl); m.ringlet(c, (.0, -.10, 1), .50 * hl, .024 * hl, near='Head'); m.ringlet(c - A(0, 0, .03 * hl), (.04, .12, 1), .45 * hl, .011 * hl, near='Head')      # the halo
    # rings of light round the tail
    def ring(ti, k=1., turn=0.):
        c = b['Tail%d' % ti]; d = unit(b['Tail%d' % min(9, ti + 1)] - b['Tail%d' % max(1, ti - 1)]); m.ringlet(c, d + A(g.uniform(-.12, .12), 0, g.uniform(-.12, .12) + turn), half(c[1]) * 1.9 * k + .02 * u, .013 * u * (1., 1., .85, .75)[st], near='Tail%d' % ti)
    for ti in ((), (4,), (3, 6), (2, 4, 6, 8))[st]: ring(ti)
    if st == 3: ring(4, 1.25, .3); ring(6, 1.3, -.3)
    if seat is not None:
        m.gems(seat + A(0, .33, -.03), (0, .25, 1), .050, .15, near='Chest', sides=5); m.gems(seat + A(0, -.36, -.03), (0, -.45, 1), .040, .10, near='Chest', sides=5)
    # what the heart grows, one step for each level
    m.step(2)
    for s in (-1, 1):
        for i in range(2): m.gems(H((.014 + .010 * i) * s, .400 - .018 * i, .508), (.30 * s + .2 * s * i, -1., .55 - .15 * i), .0046 * q * big, (.075 - .02 * i) * q * big, near='Head', tip=(2.5, 4.))
    if st == 0: [m.gems(tl[8], (sx * .5, -1, .5), .012 * u, .12 * u, near='Tail9') for sx in (-1, 1)]
    elif st < 3: ring(5, 1.1)
    else: ring(7, 1.2, .2)
    m.step(3)
    for i in range((5, 7, 8, 10)[st]):
        y = y0 - .05 * u - i * (.24, .25, .26, .22)[st] * u; m.gems((0, y, top(y) - .02 * u), (g.uniform(-.15, .15), -.75, 1), .016 * u * big, g.uniform(.22, .32) * u * (.8, .9, .8, .7)[st] * sg, tip=(2.5, 4.))
    m.step(4)
    for s in (-1, 1):
        n = 'L' if s < 0 else 'R'; c = b['WingHand.R'] * A(s, 1, 1)
        for i, d in enumerate(((.2, .8, .6), (.7, .5, .6), (.5, -.4, .8))): m.gems(c, (d[0] * s, d[1], d[2]), .016 * u * big, (.30 - .05 * i) * u, near='WingHand.' + n, tip=(2.5, 4.))
        a = b['WingFore.R'] * A(s, 1, 1); m.bolt(a + A(0, 0, R4[1]), c + A(0, 0, R4[2]), R4[3] * .28, wt='WingFore.' + n, bend=.05)
    m.step(5)
    c = hb + A(0, .10 * hl, (1.08 if st == 3 else .95) * hl); m.ringlet(c, (-.08, .10, 1), (.64 if st == 3 else .40) * hl, .016 * hl, near='Head')
    for i in range(5): a = i * 1.257; m.gems(tl[8], (math.cos(a) * .8, -1, math.sin(a) * .8), .014 * u * big, g.uniform(.22, .32) * u, near='Tail9', tip=(2.5, 4.))
    m.step(1)
    ank = b['HindFoot.R'][2] + lr; hx = abs(b['HindUpper.R'][0])

    def tone(c, n):
        """the pattern that reads from afar: slate along the back and the neck, storm blue on the upper sides, a paler flank, dark bands on the tail, dark feet, a mask round the eyes"""
        c = np.atleast_2d(c); n = np.atleast_2d(n); t = np.full(len(c), TINT['snow']); neck = c[:, 1] > ch[1] + .12 * u; upn = np.where(neck, n[:, 2] * .75 - n[:, 1] * .65, n[:, 2]); wob = fbm(c / u * .3, 9, 2, 3) * (.0 if st == 0 else .22)
        t[upn + wob > .10] = TINT['ice']; t[upn + wob > .66] = TINT['slate']; d = pe[1] - c[:, 1]; t[(d > .25 * u) & (np.sin(d / (.46 * u) * 2 * math.pi + wob * 3) > .15) & (n[:, 2] > -.50)] = TINT['slate']
        t[(np.abs(c[:, 0]) > hx * .45) & (c[:, 2] < ank) & (c[:, 1] < pe[1] + .6 * u) & (c[:, 1] > pe[1] - .6 * u)] = TINT['slate']
        for e, r in eyes:
            dd = np.linalg.norm(c - e, axis=1); t[dd < r * (1.5 if st == 0 else 2.0)] = TINT['slate']; t[(st > 0) & (np.abs(c[:, 0] - e[0]) < r * 1.6) & (np.abs(c[:, 2] - e[2] - (e[1] - c[:, 1]) * .25) < r * 1.25) & (c[:, 1] < e[1]) & (c[:, 1] > e[1] - r * 7)] = TINT['slate']
        return t
    if st and not sire: bv = m.skin(VOX[st], 1.2, 3); line = tl[5::-1] + [pe, ro, sp, ch] + [N2[i] for i in range(2, len(N2) - 1)]; sk = (lambda p, nn: abs(p[0]) < .30 and seat[1] - .62 < p[1] < seat[1] + .50 and nn[2] > .3) if seat is not None else None; print('SKEIN shingles', shingles(m, bv, line, (0, 1.15, 1.25, 1.30)[st], (0, .034, .047, .062)[st], reach=.5 * u, skip=sk, tone=tone), flush=True)
    fr = (15., 17., 24., 32.)[st] / u; am = (.013, .012, .008, .006)[st] * u

    def sculpt(V, F, N, jaw):
        if jaw or sire: return V
        bl = np.clip(-N[:, 2] * 1.3 - .3, 0, 1) * (V[:, 1] < ch[1] + .3 * u); saw = np.abs(np.modf(np.abs(V[:, 1] * fr))[0]); return V + N * (bl * (saw - .4) * am + fbm(V / u * .3, 24, 2, 5) * .004 * u)[:, None]

    def slots(c, n, jaw):
        if sire: return np.full(len(c), CRYSTAL), np.full(len(c), GROWN)
        if jaw: return np.where(n[:, 2] > .55, MOUTH, BELLY), np.full(len(c), SCALES)
        bl = (-n[:, 2] > .50) & (np.abs(c[:, 0]) < rcx * 1.05); return np.where(bl, BELLY, HIDE), np.full(len(c), SCALES), np.where(bl, 0, tone(c, n))
    L = m.finish(path, want=3600 if sire else (2000, 3300, 8000, 9200)[st], sculpt=sculpt, slots=slots, vox=VOX[st], fill=1.2, soft=3)
    print('SKEIN sire: slots %s kinds %s' % (np.unique(L['show']), np.unique(L['kind'] % 32)), flush=True) if sire else None; print('SKEIN stage %d: triangles at heart level 1 to 5: %s, outward %.3f, file %d KB' % (st, [count(L, k) for k in range(1, 6)], outward(L), os.path.getsize(path) // 1024), flush=True)
    if seat is not None:
        gm = lambda p: ['Chest', round(float(p[0]), 3), round(float(p[2]), 3), round(float(p[1]), 3)]; ap = os.path.join(HERE, 'anchors.json'); d = json.load(open(ap)) if os.path.exists(ap) else {}
        d[str(st)] = dict(seat=gm(seat), hold_l=gm(hold['L']), hold_r=gm(hold['R']), foot_l=gm(foot['L']), foot_r=gm(foot['R'])); json.dump(d, open(ap, 'w'), indent=1); print('SKEIN anchors', st, d[str(st)], flush=True)
    L['info'] = dict(ch=ch, u=u, hb=hb, hl=hl); return L


def man():
    """a plain grey standing man of 1.85 m, for scale"""
    P = [cap((.10, 0, .06), (.10, 0, .92), .065, .085), cap((-.10, 0, .06), (-.10, 0, .92), .065, .085), cap((0, 0, .98), (0, 0, 1.42), .15, .18, sq=(1, .62)), ball((0, 0, 1.735), .115), cap((0, 0, 1.5), (0, 0, 1.62), .06, .055), cap((.26, 0, 1.44), (.29, 0, .86), .052, .042), cap((-.26, 0, 1.44), (-.29, 0, .86), .052, .042), ball((.10, .06, .04), (.05, .13, .04)), ball((-.10, .06, .04), (.05, .13, .04))]
    V, F = W.join(*P); n = len(V); return dict(V=V, N=W.normals(V, F), T=F[:, ::-1], show=np.full(n, 99), kind=np.zeros(n, int), tint=np.zeros(n, int), ao=np.ones(n), edge=np.full(n, .5))


def part(L, keep):
    """a piece of a model (the triangles whose middle passes keep), for a close picture"""
    T = L['T'][keep(L['V'][L['T']].mean(1))]; i, x = np.unique(T, return_inverse=True); q = {k: L[k][i] for k in ('V', 'N', 'show', 'kind', 'tint', 'ao', 'edge')}; q['T'] = x.reshape(-1, 3); return q


def pictures(made, folder):
    os.makedirs(folder, exist_ok=True); M = man(); st = sorted(made); lv = lambda k: at_level(made[k], 3)
    row = [x for k in st[::-1] for x in ((lv(k), 140), (M, 140))]; pets.stage(row, LOOK, os.path.join(folder, 'sheet.jpg'), min(60, 2600 / sum(np.ptp(made[k]['V'][:, 0]) * .9 + 1 for k in st)), elev=24, pad=.3)
    for k in st: sz = np.ptp(made[k]['V'][:, 1]); pets.stage([(lv(k), 140), (lv(k), 90)], LOOK, os.path.join(folder, 'close_%d.jpg' % k), min(1500, 1700 / (sz * 2.1)), elev=22, pad=sz * .05)
    for k in st:
        I = made[k]['info']; u = I['u']; hd = part(lv(k), lambda c: (c[:, 1] > I['ch'][1] - .55 * u) & (np.abs(c[:, 0]) < .75 * u)); pets.stage([(hd, 140), (hd, 180), (hd, 35)], LOOK, os.path.join(folder, 'head_%d.jpg' % k), 1500 / (u * 5.2 + 1e-3), elev=20, pad=u * .1)
    for nm, tn in (('outline_back.jpg', 0), ('outline_side.jpg', 90)): pets.stage([x for k in st[::-1] for x in ((lv(k), tn), (M, tn))], LOOK, os.path.join(folder, nm), min(50, 2600 / sum(np.ptp(made[k]['V'][:, 0 if tn == 0 else 1]) + 1 for k in st)), black=True, elev=8, pad=.3)


if __name__ == '__main__':
    arg = sys.argv[sys.argv.index('--') + 1:]; raw, out, pics = (os.path.abspath(a) for a in arg[:3]); what = [a for a in arg[3:] if a != 'nopics'] or ['0', '1', '2', '3']; os.makedirs(out, exist_ok=True); made = {}
    for a in what:
        if a == 'sire':
            L = build(os.path.join(raw, 'raw_storm_skimmer_3.bin'), 3, os.path.join(out, 'pet_storm_skimmer_sire.bytes'), True); os.makedirs(pics, exist_ok=True); pets.stage([(at_level(L, 5), 140), (man(), 140), (at_level(L, 5), 90)], LOOK, os.path.join(pics, 'sire.jpg'), 62, elev=22, pad=.3); pets.stage([(at_level(L, 5), 0), (man(), 0), (at_level(L, 5), 90)], LOOK, os.path.join(pics, 'sire_outline.jpg'), 50, black=True, elev=8, pad=.3); continue
        k = int(a); made[k] = build(os.path.join(raw, 'raw_storm_skimmer_%d.bin' % k), k, os.path.join(out, 'pet_storm_skimmer_s%d.bytes' % k))
    if made and 'nopics' not in arg: pictures(made, pics)
