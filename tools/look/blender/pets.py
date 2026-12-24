"""Look Revamp: the three pets, each in its growth stages (0 bonded, 1 harmonized, 2 awakened), built on the game's own skeletons.
Every stage also carries four more steps of crystal, one for each level of the heart it wears (levels 2 to 5): their corners are
marked with the step in the high bits of the kind, and LookBeast.cs draws only the steps the heart has reached.
The skeleton and the skin weights are read from the body that is in the game today (pet_<key>_0.bytes), so bones, sizes and
sockets stay exactly as they are.
blender -b --factory-startup -P pets.py -- <folder with today's pet .bytes> <out folder> <preview.jpg> <glint|hob|skein> [sheets folder]"""
import os, sys, math, struct, zlib
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from clay import *
import clay


def both(f):
    for s in (-1, 1): f(s, 'L' if s < 0 else 'R')


def lkb(path):
    """today's body from an LKB1 file, in the shape beasts.read gives: skeleton, palette cells and the skin that carries the weights"""
    b = zlib.decompress(open(path, 'rb').read(), -15); unit, nb = struct.unpack_from('<fi', b, 4); o = 12; names = []; at = []
    for _ in range(nb):
        n, = struct.unpack_from('<i', b, o); o += 4; names.append(b[o:o + n].decode()); o += n; x, y, z = struct.unpack_from('<3f', b, o); o += 12; at.append((x, z, y))
    lv, nv, nt = struct.unpack_from('<3i', b, o); o += 12
    d = np.frombuffer(b, dtype=[('p', '<f4', 3), ('n', 'i1', 4), ('uv', '<u2', 2), ('s', 'u1', 4), ('b', 'u1', 4), ('w', 'u1', 4)], count=nv, offset=o); T = np.frombuffer(b, '<u4', nt * 3, o + nv * 32).reshape(-1, 3).astype(int)
    V = d['p'][:, [0, 2, 1]].astype(float); slot = d['s'][:, 0].astype(int); kind = d['s'][:, 1] % 32; w = np.zeros((nv, nb)); np.add.at(w, (np.arange(nv)[:, None], d['b'].astype(int)), d['w'] / 255.)
    skin = (kind == SCALES) & np.isin(slot, (HIDE, BELLY)); ok = skin[T].all(1); T = T[ok]; used = np.zeros(nv, bool); used[T.ravel()] = True; size = 1.4 / unit; free = np.where(~used)[0]
    V[free] = V[T[0, 0]]; lo, hi = V[used].min(0), V[used].max(0); ax = int(np.argmax(hi - lo)); want = size / .8      # two loose corners keep the old measure, so the scale of every texture stays
    if hi[ax] - lo[ax] > want: print('PETS: the skin is wider than the old measure', hi - lo, want, flush=True)
    else: c = (hi[ax] + lo[ax]) / 2; V[free[0], ax] = c - want / 2; V[free[1], ax] = c + want / 2
    return dict(V=V, T=T, slot=np.where(slot < 9, slot, 255), uv=d['uv'] / 65535., W=w / np.maximum(w.sum(1, keepdims=True), 1e-6), names=names, at=np.array(at, float), par=np.zeros(nb, int))


B.read = lkb


def spike(p, d, up, L, r, bend=.55):
    """a claw of few faces: four sides, bent to its point"""
    d = unit(A(*d)); up = unit(A(*up)); t = np.linspace(0, 1, 4)[:, None]; P = A(*p) + d * L * t - up * L * bend * t ** 2; return tube(P, r * (1 - t[:, 0] ** 1.4 * .97), 4)


class Pet(Model):
    """the same shapes as Model with fewer faces, so a whole pet stays under 9,000 triangles"""

    def gems(s, p, d, r, h, slot=CRYSTAL, near=None, tint=None, **k): k.setdefault('sides', 4); k.setdefault('chips', 0); s.put(gem(p, d, r, h, s.g, **k), slot, GROWN, p, near=near, tint=tint)

    def step(s, level):
        """what is put from now on shows from this heart level on (1: always)"""
        s.stage = max(0, min(4, level - 1))

    def eye(s, c, out, r, up=(0, 0, 1), near='Head', iris=GLOW, pupil=(.40, 1.0), spark=True):
        """a wet eyeball: dark rim, coloured iris, pupil, and a small spark of light high in it"""
        c = A(*c); u, w, d = frame(out); V, F = ball((0, 0, 0), 1, 12, 11, np.stack([u, w, d])); q = np.arccos(np.clip(V @ d, -1, 1)); mid = q[F].mean(1); a0, a1 = pupil
        for lo, hi, sl, kd in ((-1, a0, MOUTH, WETBLACK), (a0, a1, iris, IRIS), (a1, 9, MOUTH, WETBLACK)):
            m = (mid > lo) & (mid <= hi) & (mid < 1.75)
            if m.any(): v, f = W.keep(V, F, m); e = np.clip((np.arccos(np.clip(v @ d, -1, 1)) - a0) / (a1 - a0), 0, 1); s.put((c + v * r, f, e), sl, kd, c, near=near)
        if spark: k = unit(d + A(0, 0, 1) * .55 + u * .0); s.put(ball(c + k * r * .93, r * .17, 6, 4), GLOW, LIGHT, c, near=near)

    def fin(s, root, dirs, L, rs, slot=MEMBRANE, spine=CLAW, near=None, sag=.22, kind=WING, r=.004):
        P = [np.array(root, float) if np.ndim(root) == 1 else np.array(q, float) for q in (root if np.ndim(root) == 2 else [root] * len(dirs))]; T = [p + unit(A(*d)) * l for p, d, l in zip(P, dirs, L)]
        for p, t in zip(P, T): q = np.linspace(0, 1, 3)[:, None]; s.put(tube(p + (t - p) * q, r * (1 - q[:, 0] * .85), 4), spine, HORN, p, near=near)
        for i in range(len(T) - 1):
            G = np.array([[(P[i] * (1 - v) + P[i + 1] * v) * (1 - u) + (T[i] * (1 - v) + T[i + 1] * v) * u for v in np.linspace(0, 1, 4)] for u in np.linspace(0, 1, 3)]); base = (P[i] + P[i + 1]) / 2; q = np.sin(np.linspace(0, 1, 4) * math.pi)
            for a, u in enumerate(np.linspace(0, 1, 3)): G[a] = G[a] - (G[a] - base) * (sag * u * q)[:, None]
            s.put(sheet(G, r * .22), slot, kind, P[i], near=near)

    def wing(s, side, S, E, C, T, H, bones, r=(.019, .014, .010, .0075), sag=.16, slot=MEMBRANE):
        """a skin wing: arm, forearm, fingers, scalloped skin between them and back to the hip"""
        m = lambda p: A(p[0] * side, p[1], p[2]); S, E, C, H = m(S), m(E), m(C), m(H); T = [m(t) for t in T]; arm, fore, hand, f1, f2, f3, body = bones; fb = (f1, f2, f3)
        for a, b, ra, rb, bn in ((S, E, r[0], r[1], arm), (E, C, r[1], r[2], fore)): v = cap(a, b, ra, rb, 6, 2); s.put(v, HIDE, SCALES, wt=s.bone(bn, len(v[0])), tint=s.tints.get('arm'))
        v = spike(C, (side * .35, .75, .45), (0, 0, 1), r[2] * 5.0, r[2] * .62); s.put(v, CLAW, HORN, wt=s.bone(hand, len(v[0])))
        for t, b in zip(T, fb):
            q = np.linspace(0, 1, 5)[:, None]; bow = np.array([0, 0, 1.]) * np.linalg.norm(t - C) * .045; P = C + (t - C) * q + bow * np.sin(q * math.pi); v = tube(P, r[3] * (1 - q[:, 0] * .86), 4); s.put(v, HIDE, SCALES, wt=s.bone(b, len(v[0])), tint=s.tints.get('arm'))
        us = np.linspace(0, 1, 5); vs = np.linspace(0, 1, 5); n = 25
        for i in range(2):
            G = np.zeros((5, 5, 3)); wt = np.zeros((n, len(s.names)))
            for a, u in enumerate(us):
                for b, v in enumerate(vs): k = math.sin(v * math.pi); p = C + ((T[i] - C) * (1 - v) + (T[i + 1] - C) * v) * u * (1 - sag * k * u); G[a, b] = p - A(0, 0, 1) * k * u * .05 * np.linalg.norm(T[i] - C); h = max(0, 1 - u * 5) * .6; q = a * 5 + b; wt[q, s.names.index(fb[i])] = (1 - v) * (1 - h); wt[q, s.names.index(fb[i + 1])] = v * (1 - h); wt[q, s.names.index(hand)] = h
            v = sheet(G, r[3] * .16); s.put(v, slot, WING, wt=np.concatenate([wt, wt]))
        G = np.zeros((5, 7, 3)); wt = np.zeros((35, len(s.names)))
        for b, v in enumerate(np.linspace(0, 1, 7)):
            top = C + (E - C) * v * 2 if v < .5 else E + (S - E) * (v * 2 - 1); low = T[2] * (1 - v) + H * v; k = math.sin(v * math.pi)
            for a, u in enumerate(us):
                p = top + (low - top) * u * (1 - sag * 1.35 * k * u); G[a, b] = p - A(0, 0, 1) * k * math.sin(u * math.pi) * .03 * np.linalg.norm(C - S); q = a * 7 + b; far = u ** .8
                wt[q, s.names.index(fore if v < .5 else arm)] += (1 - far) * (1 - max(0, v * 2 - 1.4)); wt[q, s.names.index(body)] += far * v + (1 - far) * max(0, v * 2 - 1.4); wt[q, s.names.index(f3)] += far * (1 - v) * .8; wt[q, s.names.index(fore)] += far * (1 - v) * .2
        wt /= wt.sum(1, keepdims=True); v = sheet(G, r[3] * .16); s.put(v, slot, WING, wt=np.concatenate([wt, wt]))

    def ringlet(s, c, n, R, r, near=None, turns=1., kind=LIGHT):
        u, w, d = frame(n); q = np.linspace(0, 2 * math.pi * turns, int(14 * turns) + 1); P = np.array(c, float) + R * (np.cos(q)[:, None] * u + np.sin(q)[:, None] * w); s.put(tube(P, r, 4), GLOW, kind, c, near=near)

    def skin(s, vox, fill, soft):
        """the fused soft body as it will come out, to stand things on before it is finished"""
        from mathutils.bvhtree import BVHTree
        a, f = B.fuse(s.soft, vox, vox * fill, soft); return BVHTree.FromPolygons(a.tolist(), [tuple(int(i) for i in x) for x in f])

    def shingles(s, bv, line, span, w0, tint='ice', skip=None, back=None):
        """rows of overlapping scale shingles round a line through the body (given from the tail to the head): each one a small
        keeled shield whose root sinks into the skin (dark) and whose free edge stands off it (bright). Returns how many."""
        from mathutils import Vector
        line = np.array(line, float); seg = np.linalg.norm(np.diff(line, axis=0), axis=1); cum = np.concatenate([[0], np.cumsum(seg)]); at = lambda q: np.array([np.interp(q, cum, line[:, k]) for k in range(3)])
        V = []; F = []; ed = []; dm = []; P = []; q = 0.; row = 0
        while q < cum[-1]:
            c = at(q); t = unit(at(min(q + .01, cum[-1])) - at(max(q - .01, 0))); side = unit(np.cross(t, A(0, 0, 1))); up = np.cross(side, t); rad = []
            hits = []
            for th in np.linspace(-span, span, 9):
                d = up * math.cos(th) + side * math.sin(th); h = bv.ray_cast(Vector(c + d * .30), Vector(-d), .30)
                if h[0] is not None: rad.append(np.linalg.norm(np.array(h[0]) - c))
            if not rad: q += w0; continue
            rho = float(np.median(rad)); n = int(np.clip(round(2 * span * rho / w0), 3, 15)); w = 2 * span * rho / n * 1.25; ln = w * 1.20
            for j in range(n):
                th = -span + 2 * span * (j + .5 + (.5 if row % 2 else 0)) / n
                if th > span: continue
                d = up * math.cos(th) + side * math.sin(th); h = bv.ray_cast(Vector(c + d * .30), Vector(-d), .30)
                if h[0] is None: continue
                p = np.array(h[0]); nn = unit(np.array(h[1]))
                if nn @ d < 0: nn = -nn
                if nn @ d < .35 or (skip is not None and skip(p, nn)): continue
                bk = -t if back is None else back(p, nn, -t); bk = bk - nn * (bk @ nn)
                if np.linalg.norm(bk) < .2: continue
                bk = unit(bk); x = np.cross(bk, nn); k = s.g.uniform(.9, 1.1); lift = w * .11 * k
                v = [p - bk * ln * .34 - nn * .0022, p - x * w * .5 + bk * ln * .05 + nn * lift * .4, p + x * w * .5 + bk * ln * .05 + nn * lift * .4, p - x * w * .24 + bk * ln * .62 * k + nn * lift, p + x * w * .24 + bk * ln * .62 * k + nn * lift, p + bk * ln * .16 + nn * (lift * .7 + w * .07)]
                o = len(V); V += v; f = [(0, 2, 5), (0, 5, 1), (1, 5, 3), (5, 2, 4), (5, 4, 3)]
                for a, b, e in f:
                    if np.cross(v[b] - v[a], v[e] - v[a]) @ nn < 0: b, e = e, b
                    F.append((o + a, o + b, o + e))
                ed += [.10, .45, .45, 1., 1., .70]; dm += [.40, .85, .85, 1., 1., 1.]; P += [p] * 6
            q += ln * .56; row += 1
        if not V: return 0
        V = np.array(V); F = np.array(F); i = F.ravel(); t_, w_ = B.onto(s.src, np.array(P)); wt = (s.r['W'][t_] * w_[:, :, None]).sum(1)
        s.put((V[i], np.arange(len(i)).reshape(-1, 3), np.array(ed)[i]), HIDE, SCALES, wt=wt[i], tint=tint, dim=np.array(dm)[i]); s.shingled = np.array(P[::6]); return len(V) // 6


claw = lambda p, d, up, L, r, n=7, bend=.55: spike(p, d, up, L, r, bend)      # every claw and horn of a pet has four sides


def glint(raw, st):
    """Glint, the quartz drakeling: a small dragon in rows of quartz shingles over a dark skin, a clear ridge along the spine,
    a slim head with big eyes and head fins, wings of thin ice, a warm pearl belly."""
    m = Pet(raw, 11); S = m.soft; g = m.g; hs = (1.36, 1.22, 1.14)[st]; o = A(0, .385, .420); H = lambda x, y, z: o + (A(x, y + .012, z) - o) * hs; h = lambda q: tuple(np.array(q) * hs) if np.ndim(q) else q * hs
    fat = (1.20, 1.15, 1.12)[st]; lg = (1.30, 1.27, 1.25)[st]; big = (1.15, 1.35, 1.6)[st]; m.tints[CLAW] = TINT['coal']
    body = [(0, -.26, .262), (0, -.22, .264), (0, -.15, .256), (0, -.05, .236), (0, .07, .234), (0, .17, .248), (0, .235, .268), (0, .27, .285)]; neck = [(0, .20, .262), (0, .255, .296), (0, .297, .343), (0, .335, .388), (0, .375, .425)]
    T = [(0, -.20, .262), (0, -.30, .250), (0, -.40, .236), (0, -.50, .222), (0, -.60, .213), (0, -.70, .212), (0, -.80, .222)]
    S.append(tube(body, np.array([.030, .066, .080, .088, .087, .083, .068, .03]) * fat, 24, (.96, 1.04))); S.append(ball((0, .215, .240), (.066 * fat, .066, .070)))
    S.append(tube(neck, np.array([.070, .054, .045, .042, .040]) * fat, 20)); S.append(tube(T, np.array([.066, .049, .038, .029, .021, .013, .004]) * fat, 18))

    def limbs(s, n):
        x = .058 * s; S.append(ball((x, .222, .242), (.036 * fat, .048, .056))); S.append(cap((x, .236, .222), (.055 * s, .200, .156), .034 * lg, .029 * lg)); S.append(cap((.055 * s, .198, .158), (.053 * s, .208, .045), .0285 * lg, .0245 * lg)); S.append(ball((.053 * s, .222, .023), (.038, .044, .024)))
        S.append(ball((.062 * s, -.165, .224), (.041 * fat, .066, .072))); S.append(cap((.064 * s, -.16, .200), (.067 * s, -.120, .150), .047 * lg, .034 * lg)); S.append(cap((.067 * s, -.124, .154), (.065 * s, -.204, .074), .031 * lg, .023 * lg)); S.append(cap((.065 * s, -.205, .075), (.063 * s, -.198, .030), .027, .025)); S.append(ball((.063 * s, -.182, .021), (.036, .047, .022)))
        for dx in (-.024, 0, .024):
            for y, bx, nm in ((.243, .053, 'ForeToe.'), (-.150, .063, 'HindToe.')): S.append(cap((bx * s + dx, y, .018), (bx * s + dx * 1.35, y + .027, .0125), .0145, .0115, 10, 3)); m.put(spike((bx * s + dx * 1.38, y + .031, .0135), (dx * 6, 1, .1), (0, 0, 1), .021 + .004 * st, .0062), CLAW, HORN, near=nm + n)
        # the face: cheek, brow, a big wet eye with its lid, a nostril
        S.append(ball(H(.029 * s, .418, .428), h(.029))); S.append(cap(H(.021 * s, .470, .471), H(.052 * s, .420, .489), h(.0090), h(.0105)))
        e = H(.0425 * s, .443, .459); out = A(.80 * s, .56, .12); r = (.0265, .0240, .0200)[st] * hs; m.lids(e, out, r, .15, 1.10); m.eye(e, out, r, pupil=((.56, .50, .40)[st], (1.06, 1.02, .98)[st]))
        S.append(cap(e + A(-.010 * s, .012, .022) * hs, e + A(.010 * s, -.018, .018) * hs, .0072 * hs, .0082 * hs, 10, 3)); m.put(ball(H(.0095 * s, .522, .4335), h((.0038, .0030, .0026)), 6, 4), MOUTH, WETBLACK, near='Head')
        # head fins that turn with the head, and the first small crystals of the brow
        m.fin(H(.046 * s, .400, .442), [(.75 * s, -.25, .85), (.85 * s, -.55, .52), (.88 * s, -.75, .12), (.80 * s, -.80, -.25)][:(3, 4, 4)[st]], np.array([.085, .105, .095, .070]) * (.75, 1, 1.2)[st], MEMBRANE, near='Head', r=.0032)
        for i in range((4, 6, 8)[st]): a = i / (3., 5., 7.)[st]; p = H((.008 + .012 * (i % 3) + .022 * a) * s, .445 - .086 * a, .498 - .030 * a ** 2); m.gems(p, (.34 * s + .5 * s * a, -.40 - .5 * a, 1 - .35 * a), .0066 + .004 * st * (1 - a * .5), (.026, .044, .066)[st] * g.uniform(.8, 1.25) * (1.25 - .5 * abs(a - .45)), near='Head')
        if st: m.gems(H(.036 * s, .372, .488), (.42 * s, -.85, .55), (0, .0115, .0135)[st] * hs, (0, .082, .120)[st], near='Head', jag=.18)
        for i in range((2, 3, 4)[st]): a = i * 2.4; m.gems((.066 * s + .012 * math.cos(a) * s, .205 + .030 * math.sin(a), .290 + .010 * math.cos(a * 1.7)), (.8 * s, -.25 + .3 * math.sin(a), .75), .0070 + .0022 * st, (.020, .032, .046)[st] * g.uniform(.8, 1.25))
        m.wing(s, (.042, .165, .302), (.22, .135, .348), (.465, .190, .356), [(.79, .300, .366), (.775, .120, .350), (.655, .000, .340)], (.040, -.09, .286), ['WingArm.' + n, 'WingFore.' + n, 'WingHand.' + n, 'WingFinger1.' + n, 'WingFinger2.' + n, 'WingFinger3.' + n, 'Chest'])
        # what the heart grows, one step for each level
        m.step(2)
        for i in range(4): a = i * 1.7; m.gems((.070 * s + .010 * math.cos(a) * s, .200 + .034 * math.sin(a), .296), (.85 * s, -.30 + .35 * math.sin(a), .80), .0095 * big, g.uniform(.052, .074) * big)
        m.step(4)
        for i in range(3): a = i / 2.; m.gems(H((.020 + .016 * a) * s, .392 - .030 * a, .492 - .012 * a), (.30 * s + .35 * s * a, -.95, .62 - .25 * a), .0125 * big, (.115 - .028 * a) * big * g.uniform(.9, 1.1), near='Head', jag=.18)
        for i in range(3): a = i * 2.1; m.gems(A(.053 * s, .200, .150) + A(math.cos(a) * s, -.6, .3) * .016, (.9 * s * (1 if math.cos(a) > -.5 else .4), -.75, .35 + .3 * math.sin(a)), .0080 * big, g.uniform(.040, .058) * big, near='ForeUpper.' + n)
        m.step(5)
        for i in range(3): t = (i + .5) / 3; p = A(.22 * s, .135, .356) * (1 - t) + A(.465 * s, .19, .364) * t; m.gems(p, (0, .45, 1), .0078 * big, g.uniform(.036, .052) * big, near='WingFore.' + n)
        for i in range(3): a = i * 2.1; m.gems(A(.066 * s, -.165, .262) + A(math.cos(a) * s, math.sin(a), 0) * .016, (.75 * s, -.45 + .3 * math.sin(a), .8), .0090 * big, g.uniform(.046, .066) * big, near='HindUpper.' + n)
        m.step(1)
    both(limbs)
    # a slim head: skull, a longer muzzle, the tip of the nose
    S.append(ball(H(0, .392, .456), h((.055, .066, .053)))); S.append(cap(H(0, .425, .440), H(0, .498, .428), h(.039), h((.026, .024, .023)[st]), 18, 5, (1, .80))); S.append(ball(H(0, .514, .431), h((.0195, .014, .0135))))
    m.jaw.append(cap(H(0, .412, .409), H(0, .494, .4045), h(.031), h(.0205), 16, 4, (1, .46)))
    top = lambda y: float(np.interp(y, [-.80, -.6, -.4, -.25, -.1, .1, .22, .28, .33], [.226, .235, .274, .318, .322, .320, .325, .352, .412]))
    n = (14, 16, 18)[st]      # the clear ridge along neck, back and tail: blades that lean back and catch the light
    for i in range(n):
        t = i / (n - 1.); y = .33 - t * 1.08; m.gems((0, y, top(y) - .006), (g.uniform(-.08, .08), -.55 if y < .25 else -.8, 1), (.0085 + .003 * st) * (1 - t * .55), (.034, .044, .056)[st] * (1.15 - .60 * t) * g.uniform(.85, 1.2), sides=4, jag=.2)
    p = (0, .3225, .2935); m.burst(p, (0, .86, -.20), (.0135, .0165, .021)[st], (.046, .058, .078)[st], (4, 5, 6)[st], 1.05, GLOW, near='Neck2')      # the lantern stays at the throat
    m.step(2)
    for i in range(4): a = i * 1.57 + .5; m.gems(A(*p) + A(math.cos(a), 0, math.sin(a)) * .020, (math.cos(a) * .8, .75, math.sin(a) * .8 - .2), .0085 * big, g.uniform(.040, .056) * big, GLOW, near='Neck2')
    m.step(3)
    for i in range(7): y = .18 - i * .060; m.gems((g.uniform(-.006, .006), y, top(y) - .008), (g.uniform(-.2, .2), -.50, 1), .0125 * big, (.092 - .004 * abs(i - 3)) * big * g.uniform(.9, 1.12), sides=4, jag=.2)
    m.step(5)
    for i in range(6): a = i * 2.4; m.gems((0, -.740 - .006 * (i % 3), .218), (math.cos(a), -.35 + .22 * (i % 4), math.sin(a)), .0098 * big, g.uniform(.052, .088) * big, near='Tail8')
    m.step(1)
    bv = m.skin(.0052, 1.1, 3); line = T[::-1] + body[2:7] + neck[1:4]
    count = m.shingles(bv, line, 2.25, .029, skip=lambda q, nn: nn[2] < -.42 or q[2] < .105 or q[1] > .352 + (q[2] - .40) * .5)
    print('PETS glint shingles', count, flush=True)

    def sculpt(V, F, N, jaw):
        if jaw: return V
        front = np.clip(-N[:, 2] * 1.2 + np.clip((V[:, 1] - .22) * 9, 0, 1) * N[:, 1] * 1.3 - .25, 0, 1) * np.clip(1.25 - np.abs(V[:, 0]) / .055, 0, 1) * (V[:, 1] < .36); s = (V[:, 1] * .8 + V[:, 2] * np.clip((V[:, 1] - .2) * 12, 0, 1)) * 46; saw = np.abs(np.modf(np.abs(s))[0]); V = V + N * (front * (saw - .4) * .0052)[:, None]; big_ = fbm(V, 22, 2, 5); return V + N * (big_ * .0018)[:, None]

    def slots(c, n, jaw):
        if jaw: return np.where(n[:, 2] > .55, MOUTH, BELLY), np.full(len(c), SCALES), np.where(n[:, 2] > .55, 0, TINT['ivory'])
        b = ((-n[:, 2] > .52) & (np.abs(c[:, 0]) < .050)) | ((c[:, 1] > .235) & (c[:, 1] < .36) & (n[:, 1] - n[:, 2] > .75) & (np.abs(n[:, 0]) < .58))
        under = np.array([((m.shingled - q) ** 2).sum(1).min() < .026 ** 2 for q in c]) & ~b      # the skin under the shingles is dark, so the gaps between them read
        return np.where(b, BELLY, HIDE), np.full(len(c), SCALES), np.where(b, TINT['ivory'], np.where(under, TINT['slate'], TINT['ice']))
    return m, dict(want=1900, sculpt=sculpt, slots=slots, vox=.0052, fill=1.1, soft=3)


def hob(raw, st):
    m = Pet(raw, 23); big = (1.1, 1.3, 1.5)[st]; S = m.soft; g = m.g; k2 = (1., 1.05, 1.1)[st]
    S.append(tube([(0, -.60, .37), (0, -.52, .37), (0, -.40, .36), (0, -.15, .345), (0, .15, .35), (0, .38, .37), (0, .50, .39), (0, .58, .41)], [.09, .19, .25, .285, .285, .25, .19, .09], 26, (1.02, .80))); S.append(tube([(0, .40, .40), (0, .56, .435), (0, .70, .455)], [.19, .165, .135], 20))
    S.append(ball((0, .765, .470), (.130, .130, .098))); S.append(cap((0, .80, .455), (0, .925, .425), .104, .080, 20, 5, (1, .82))); S.append(ball((0, .985, .418), (.060, .046, .047))); m.jaw.append(cap((0, .79, .385), (0, .945, .372), .092, .062, 18, 4, (1, .42)))
    S.append(tube([(0, -.46, .38), (0, -.60, .385), (0, -.76, .362), (0, -.93, .336), (0, -1.10, .316), (0, -1.28, .302), (0, -1.46, .304)], [.19, .145, .112, .084, .056, .032, .008], 18, (1, .88)))

    def limbs(s, n):
        S.append(ball((.215 * s, .455, .33), (.105, .125, .135))); S.append(cap((.232 * s, .465, .29), (.287 * s, .410, .195), .100, .084)); S.append(cap((.287 * s, .408, .20), (.302 * s, .402, .07), .083, .074)); S.append(ball((.302 * s, .425, .046), (.088, .100, .047)))
        S.append(ball((.215 * s, -.365, .30), (.108, .145, .145))); S.append(cap((.238 * s, -.345, .26), (.300 * s, -.290, .175), .108, .084)); S.append(cap((.300 * s, -.292, .18), (.318 * s, -.340, .07), .080, .070)); S.append(ball((.320 * s, -.318, .046), (.084, .097, .047)))
        for dx in (-.060, -.021, .021, .060):
            for y, bx, nm in ((.475, .302, 'ForeToe.'), (-.265, .320, 'HindToe.')): S.append(cap((bx * s + dx, y - abs(dx) * .4, .034), (bx * s + dx * 1.2, y + .036 - abs(dx) * .4, .026), .028, .022, 12, 3)); m.put(claw((bx * s + dx * 1.22, y + .046 - abs(dx) * .4, .029), (dx * 3, 1, .05), (0, 0, 1), .052, .0175), CLAW, HORN, near=nm + n)
        S.append(ball((.074 * s, .815, .432), .062)); S.append(cap((.038 * s, .905, .497), (.104 * s, .790, .528), .024, .030)); e = A(.092 * s, .872, .468); out = A(.82 * s, .55, .06); m.lids(e, out, .0250, .30, 1.20); m.eye(e, out, .0250, pupil=(.38, 1.0)); m.put(ball((.026 * s, 1.022, .432), (.010, .008, .007), 10, 6), MOUTH, WETBLACK, near='Head')
        for i, (x, y, z, L) in enumerate(((.105, .720, .535, .085), (.128, .755, .490, .070), (.128, .790, .430, .055), (.070, .690, .560, .070))): m.put(claw((x * s, y, z), (.62 * s, -.62, .50 - i * .12), (0, 0, -1), L * k2, .021, 8, .25), CLAW, HORN, near='Head')
        if st == 2:      # armour on shoulder, forearm and thigh
            for i, (x, y, z, w, nm) in enumerate(((.315, .47, .345, .13, 'ForeUpper.'), (.345, .43, .255, .11, 'ForeUpper.'), (.372, .425, .165, .095, 'ForeLower.'), (.372, .42, .100, .08, 'ForeLower.'), (.325, -.36, .32, .14, 'HindUpper.'), (.375, -.30, .20, .10, 'HindLower.'))): m.put(plate((x * s, y, z), (s, .25, .30), (0, -.5, .9), w, w * 1.15, .012, .034, g), HIDE, STONE, near=nm + n)
    both(limbs)
    # the shell: a glowing under-shell with rows of overlapping keeled plates
    bell = lambda v: np.sin(np.pi * np.clip(.075 + .85 * v, 0, 1)) ** .52
    def dome(v, th, up=0.): y = .60 - 1.24 * v; q = bell(v); return A((.372 * q + up) * math.sin(th), y, .365 + (.350 * q + up) * math.cos(th) * (1 if math.cos(th) > 0 else .55))
    vs = np.linspace(0, 1, 13); ts = np.linspace(-1.92, 1.92, 19); G = np.array([[dome(v, t, -.004) for t in ts] for v in vs]); V = G.reshape(-1, 3); n = len(ts); F = np.array([f for i in range(len(vs) - 1) for j in range(n - 1) for f in ((i * n + j, i * n + j + 1, (i + 1) * n + j + 1), (i * n + j, (i + 1) * n + j + 1, (i + 1) * n + j))]); c = V[F].mean(1); N = W.normals(V, F)
    if (N[:, 2].mean()) < 0: F = F[:, ::-1]
    hot = (np.abs(c[:, 0]) < (.30, .42, .60)[st]) & (c[:, 1] > (-.50, -.60, -.9)[st]) & (c[:, 1] < (.45, .50, .9)[st]) & (c[:, 2] > .4)      # the ember heart shows through the cracks between the plates
    for q, sl, kd in ((hot, GLOW, MOLTEN), (~hot, HIDE, STONE)):
        v, f = W.keep(V, F, q); t_, w_ = B.onto(m.src, v); m.put((v, f), sl, kd, wt=(m.r['W'][t_] * w_[:, :, None]).sum(1))
    rows = 9
    for i in range(rows):
        v = (i + .5) / rows; cnt = 7 if i % 2 else 8; a = 1.74 * (.72 + .28 * bell(v))
        for j in range(cnt):
            th = -a + 2 * a * (j + .5) / cnt; p = dome(v, th, .010); no = unit(A(math.sin(th) * 1.0, (.5 - v) * .5, math.cos(th) * 1.05)); w = 2 * a * .372 * bell(v) / cnt * (.97, .955, .94)[st]; m.put(plate(p, no, (0, -1, .18), w * g.uniform(.97, 1.04), 1.24 / rows * 1.42, .018, (.026 + .046 * max(0, math.cos(th)) ** 2) * (.62, .92, 1.30)[st] * g.uniform(.8, 1.2), g), HIDE, STONE)
    for i, (x, y, z, w, no) in enumerate(((0, .885, .535, .085, (0, .45, 1)), (.066, .845, .548, .085, (.35, .2, 1)), (-.066, .845, .548, .085, (-.35, .2, 1)), (0, .800, .570, .095, (0, 0, 1)), (.075, .765, .560, .09, (.45, -.1, 1)), (-.075, .765, .560, .09, (-.45, -.1, 1)), (0, .725, .572, .10, (0, -.2, 1)), (0, .965, .470, .075, (0, .8, 1)))): m.put(plate((x, y, z), no, (0, -1, .2), w, w * 1.12, .011, .022 * k2, g), HIDE, STONE, near='Head')
    for i in range(9): a = -1.35 + 2.7 * i / 8; m.put(plate((.175 * math.sin(a), .585, .425 + .150 * math.cos(a)), (math.sin(a), .55, math.cos(a)), (math.sin(a) * .5, -.8, math.cos(a) * .9), .085, .115, .012, .035 * k2, g), HIDE, STONE, near='Neck1')
    for i in range(5):
        y = -.68 - i * .150; z = np.interp(-y, [.6, .76, .93, 1.1, 1.28, 1.46], [.385, .362, .336, .316, .302, .304]); r = np.interp(-y, [.6, .76, .93, 1.1, 1.28, 1.46], [.145, .112, .084, .056, .032, .008])
        for a in (-1.05, 0, 1.05): m.put(plate((r * 1.02 * math.sin(a), y, z + r * .90 * math.cos(a)), (math.sin(a), 0, math.cos(a)), (0, -1, .15), max(.03, r * 1.05), .125, .009, (.030 if a == 0 else .018) * (1 - i * .09), g), HIDE, STONE)
    if st:
        for s in (-1, 1):
            for i, (v, th) in enumerate(((.22, .72), (.36, .84), (.50, .88), (.64, .84), (.78, .74)) + (((.46, .36),) if st == 2 else ())):
                p = dome(v, th * s, .020); no = unit(A(math.sin(th * s), 0, math.cos(th)) + A(0, 0, .35)); q = np.linspace(0, 1, 3)[:, None]; R = .036 * (1 if th > .5 else .8); m.put(tube(np.concatenate([p + no * .058 * q, p + no * (.058 - .03 * q[1:])]), np.concatenate([R * (1.15 - .35 * q[:, 0]), R * (.62 - .1 * q[1:, 0])]), 6, ends=False), HIDE, STONE, smooth=False)
                for j in range(3): a = j * 2.094 + i; u, w, d = frame(no); m.gems(p + no * .022 + (u * math.cos(a) + w * math.sin(a)) * R * .30, no + (u * math.cos(a) + w * math.sin(a)) * .3, .0105, g.uniform(.046, .070) * (1, 1, 1.2)[st], GLOW, chips=0)
    if st == 2:      # the kiln crown
        for i in range(9): a = -1.5 + 3.0 * i / 8; m.gems((.128 * math.sin(a), .735 - .03 * math.cos(a), .475 + .092 * math.cos(a)), (math.sin(a) * .75, -.35 + .1 * (i % 3), math.cos(a) * .9 + .25), .0165 * g.uniform(.85, 1.2), (.105 + .075 * math.cos(a) ** 2) * g.uniform(.75, 1.15), GLOW, near='Head', jag=.2)
    # what the heart grows, one step for each level: embers that push up between the plates
    m.step(2)
    for i in range(6): v = .22 + i * .11; p = dome(v, g.uniform(-.10, .10), .012); m.gems(p, (g.uniform(-.25, .25), -.25, 1), .020 * big, g.uniform(.085, .120) * big, GLOW, jag=.22)
    m.step(3)
    for s in (-1, 1):
        for i in range(4): v = .26 + i * .15; p = dome(v, .62 * s, .012); m.gems(p, (.75 * s, -.2, .8), .018 * big, g.uniform(.075, .105) * big, GLOW, jag=.22)
    m.step(4)
    for i in range(7): a = -1.2 + 2.4 * i / 6; m.gems((.120 * math.sin(a), .700 - .03 * math.cos(a), .500 + .085 * math.cos(a)), (math.sin(a) * .75, -.45, math.cos(a) * .9 + .25), .017 * big, (.085 + .06 * math.cos(a) ** 2) * big, GLOW, near='Head', jag=.2)
    m.step(5)
    for i in range(5): y = -.70 - i * .14; r = float(np.interp(-y, [.6, .76, .93, 1.1, 1.28, 1.46], [.145, .112, .084, .056, .032, .008])); z = float(np.interp(-y, [.6, .76, .93, 1.1, 1.28, 1.46], [.385, .362, .336, .316, .302, .304])); m.gems((0, y, z + r * .8), (g.uniform(-.2, .2), -.45, 1), .016 * big, (.10 - i * .012) * big, GLOW, near='Tail%d' % min(7, 1 + i), jag=.2)
    for s in (-1, 1):
        for i in range(3): p = dome(.30 + i * .2, 1.15 * s, .012); m.gems(p, (s, -.2, .45), .016 * big, g.uniform(.07, .095) * big, GLOW, jag=.22)
    m.step(1)

    def sculpt(V, F, N, jaw):
        if jaw: return V
        a, c, o_, cen = B.worley(V, 17, 4); wr = np.sin(V[:, 2] * 150 + fbm(V, 9, 2, 3) * 5) * np.clip((.30 - V[:, 2]) * 8, 0, 1) * (np.abs(V[:, 0]) > .17); return V + N * (-np.clip(1 - (c - a) * 4, 0, 1) ** 2 * .0065 + fbm(V, 7, 3, 9) * .008 + wr * .0026)[:, None]

    def slots(c, n, jaw):
        if jaw: return np.where(n[:, 2] > .55, MOUTH, BELLY), np.full(len(c), SCALES)
        leg = (np.abs(c[:, 0]) > .17) & (c[:, 2] < .215) & (c[:, 2] > .06) & (st == 2); b = (-n[:, 2] > .45) & (np.abs(c[:, 0]) < .19); return np.where(leg, GLOW, np.where(b, BELLY, HIDE)), np.where(leg, CRACKED, SCALES)
    return m, dict(want=1950, sculpt=sculpt, slots=slots, fill=1.2)



def skein(raw, st):
    m = Pet(raw, 37); big = (1.3, 1.5, 1.7)[st]; S = m.soft; g = m.g; f = (.92, 1., 1.08)[st]
    B_ = [(0, .275, .325), (0, .235, .306), (0, .17, .294), (0, .06, .296), (0, -.08, .306), (0, -.20, .304), (0, -.31, .282), (0, -.45, .250), (0, -.60, .226), (0, -.78, .206), (0, -.95, .200), (0, -1.10, .200), (0, -1.20, .200)]; S.append(tube(B_, np.array([.030, .058, .070, .064, .050, .046, .042, .036, .030, .022, .015, .009, .003]) * f, 20, (.92, 1.06)))
    S.append(tube([(0, .215, .305), (0, .272, .352), (0, .322, .404), (0, .368, .450), (0, .402, .476)], np.array([.056, .042, .035, .033, .033]) * f, 16)); H = lambda x, y, z: A(0, .41, .48) + (A(x, y, z) - A(0, .41, .48)) * (1.18, 1.15, 1.2)[st]; q = (1.18, 1.15, 1.2)[st]
    S.append(ball(H(0, .412, .487), np.array((.037, .046, .033)) * q)); S.append(cap(H(0, .440, .482), H(0, .528, .4635), .0290 * q, .0135 * q, 16, 4, (1, .80))); S.append(ball(H(0, .533, .466), np.array((.0115, .010, .0085)) * q)); m.jaw.append(cap(H(0, .432, .4635), H(0, .518, .4530), .0215 * q, .0105 * q, 14, 4, (1, .46)))

    def side(s, n):
        S.append(ball(H(.022 * s, .425, .478), .021 * q)); S.append(cap(H(.014 * s, .474, .496), H(.034 * s, .424, .508), .0062 * q, .0078 * q)); e = H(.0265 * s, .446, .4905); out = A(.84 * s, .50, .10); r = (.0140, .0125, .0118)[st] * q; m.lids(e, out, r, .32, 1.18); m.eye(e, out, r, pupil=((.55, .42, .34)[st], 1.0)); m.put(ball(H(.0060 * s, .5395, .4690), (.0028, .0022, .0020), 8, 5), MOUTH, WETBLACK, near='Head')
        L = (.055, .080, .105)[st]      # swept crest with skin between the spines
        m.fin(np.array([H(.012 * s, .428, .515), H(.022 * s, .408, .512), H(.030 * s, .394, .500), H(.034 * s, .392, .482), H(.030 * s, .396, .466)]), [(.10 * s, -.90, .75), (.30 * s, -1., .52), (.55 * s, -1., .28), (.70 * s, -1., 0), (.62 * s, -1., -.35)], np.array([1.15, 1.2, 1.05, .85, .60]) * L, 0, near='Head', r=.0030, spine=CRYSTAL)
        for i in range((3, 4, 6)[st]): t = i / (2., 3., 5.)[st]; m.gems(H((.008 + .022 * t) * s, .462 - .075 * t, .505 + .012 * math.sin(t * 3)), (.25 * s + .4 * s * t, -.9, .8 - .3 * t), .0042 + .0015 * st, (.016, .026, .046)[st] * g.uniform(.8, 1.3), near='Head', chips=0)
        if st:      # antennae
            t = np.linspace(0, 1, 12)[:, None]; P = H(.016 * s, .440, .512) + A(.35 * s, .05, 1) * .155 * t + A(.10 * s, -.75, -.25) * .150 * t ** 2.2; m.put(tube(P[::2], .0044 * (1 - t[::2, 0] * .8), 4), CRYSTAL, HORN, near='Head'); m.put(ball(P[-1], .0062, 10, 6), GLOW, LIGHT, near='Head')
        m.wing(s, (.044, .222, .318), (.28, .175, .350), (.64, .250, .344), [(1.08, .410, .342), (1.05, .165, .336), (.900, -.010, .322)], (.034, -.13, .304), ['WingArm.' + n, 'WingFore.' + n, 'WingHand.' + n, 'WingFinger1.' + n, 'WingFinger2.' + n, 'WingFinger3.' + n, 'Chest'], (.021, .015, .011, .0080), .20)
        # fins where hind legs would be, streaming back
        m.fin(np.array([(.034 * s, -.12, .292), (.036 * s, -.145, .286), (.036 * s, -.17, .280), (.034 * s, -.195, .280)]), [(.95 * s, -.55, -.55), (.80 * s, -.90, -.55), (.55 * s, -1.1, -.50), (.30 * s, -1.2, -.35)], np.array([.115, .165, .175, .120]) * (.95, 1.05, 1.2)[st], 0, near='HindUpper.' + n, r=.0040)
        if st == 2: m.fin(np.array([(.026 * s, -.42, .252), (.026 * s, -.45, .247), (.024 * s, -.48, .243)]), [(.9 * s, -.7, -.45), (.7 * s, -1., -.45), (.4 * s, -1.2, -.3)], [.085, .115, .095], 0, near='Tail3', r=.0032)
        m.fin(np.array([(.004 * s, -1.03, .200), (.005 * s, -1.05, .200), (.005 * s, -1.07, .200), (.004 * s, -1.09, .200)]), [(.95 * s, -.75, .12), (.80 * s, -1.0, .10), (.45 * s, -1.2, .05), (.12 * s, -1.0, 0)], np.array([.150, .220, .205, .110]) * (.8, 1., 1.25)[st], 0, near='Tail9', r=.0036)
        if st == 2:
            for i, (a, b, bn) in enumerate((((.86, .335, .348), (1.10, .425, .350), 'WingFinger1.'), ((1.08, .41, .345), (1.16, .30, .365), 'WingFinger1.'), ((1.08, .41, .345), (1.05, .54, .37), 'WingFinger1.'), ((.88, .20, .345), (1.10, .16, .345), 'WingFinger2.'), ((.80, .06, .335), (.95, -.04, .33), 'WingFinger3.'))): m.bolt((a[0] * s, a[1], a[2] + .006), (b[0] * s, b[1], b[2] + .006), .0030, wt=bn + n, group=i)
        if st:
            for i, (tip, bn) in enumerate((((.98, .37, .346), 'WingFinger1.'), ((.94, .17, .342), 'WingFinger2.'), ((.82, .03, .330), 'WingFinger3.'), ((.50, .06, .322), 'WingFore.'))): m.bolt((.62 * s, .235, .350), (tip[0] * s, tip[1], tip[2] + .004), .0021, wt=bn + n, bend=.035, kind=LIGHT)
    both(side)
    ns = 11; ys = np.linspace(.33, -.92, ns); zs = np.interp(ys, [-1.1, -.95, -.78, -.6, -.45, -.31, -.2, -.08, .06, .17, .25, .33], [.206, .213, .226, .253, .283, .321, .347, .355, .360, .366, .385, .437])
    m.fin(np.stack([0 * ys, ys, zs - .005], 1), [(0, -1.1, .75)] * ns, (.034 + .030 * np.sin(np.linspace(.15, 1, ns) * math.pi)) * (.9, 1.1, 1.4)[st], 0, r=.0028, spine=CRYSTAL, sag=.30)
    if False:
        for i in range(9): y = .30 - i * .055; m.gems((0, y, np.interp(y, [-.2, .06, .17, .25, .33], [.347, .360, .366, .385, .437]) - .004), (g.uniform(-.2, .2), -.8, 1), .0085, g.uniform(.045, .072), chips=0)
    if st:
        for i, y in enumerate((-.50, -.58, -.66, -.90, -.96) if st == 1 else (-.48, -.60, -.86, -.96)): m.ringlet((0, y, np.interp(y, [-1.1, -.95, -.78, -.6, -.45], [.2, .2, .206, .226, .25])), (g.uniform(-.15, .15), 1, g.uniform(-.25, .05)), np.interp(y, [-1.1, -.45], [.026, .058]) * (1, 1, 1.15)[st], .0026, near='Tail%d' % min(9, 3 + i if i < 3 else 5 + i))
    if st == 2: c = H(0, .405, .585); m.ringlet(c, (.10, -.12, 1), .066, .0034, near='Head'); m.ringlet(c - A(0, 0, .006), (.05, .16, 1), .061, .0018, near='Head')
    # what the heart grows, one step for each level: thin spikes and forks, and rings of light
    zt = lambda y: float(np.interp(y, [-1.1, -.95, -.78, -.6, -.45, -.31, -.2, -.08, .06, .17, .25, .33], [.206, .213, .226, .253, .283, .321, .347, .355, .360, .366, .385, .437]))
    m.step(2)
    for s in (-1, 1):
        for i in range(2): m.gems(H((.014 + .010 * i) * s, .400 - .018 * i, .508), (.30 * s + .2 * s * i, -1., .55 - .15 * i), .0048 * big, (.085 - .02 * i) * big, near='Head', sides=4, tip=(2.5, 4.))
    m.ringlet((0, -.36, zt(-.36) - .04), (.1, 1, -.2), .060, .0026, near='Tail2')
    m.step(3)
    for i in range(7): y = .26 - i * .075; m.gems((0, y, zt(y) - .006), (g.uniform(-.15, .15), -.75, 1), .0050 * big, g.uniform(.070, .100) * big, sides=4, tip=(2.5, 4.))
    m.step(4)
    for s in (-1, 1):
        for i, d in enumerate(((.2, .8, .6), (.7, .5, .6), (.5, -.4, .8))): m.gems((.64 * s, .250, .348), (d[0] * s, d[1], d[2]), .0050 * big, (.095 - .015 * i) * big, near='WingHand.' + ('L' if s < 0 else 'R'), sides=4, tip=(2.5, 4.))
        m.bolt((.30 * s, .185, .356), (.60 * s, .245, .352), .0026, wt='WingFore.' + ('L' if s < 0 else 'R'), bend=.05)
    m.step(5)
    c = H(0, .405, .560 if st == 2 else .585); m.ringlet(c, (-.08, .10, 1), .052 if st == 2 else .066, .0030, near='Head')
    for i in range(5): a = i * 1.257; m.gems((0, -1.12, .200), (math.cos(a) * .8, -1, math.sin(a) * .8), .0045 * big, g.uniform(.07, .10) * big, near='Tail9', sides=4, tip=(2.5, 4.))
    m.step(1)

    def sculpt(V, F, N, jaw):
        if jaw: return V
        b = np.clip(-N[:, 2] * 1.3 - .3, 0, 1) * (V[:, 1] < .30); saw = np.abs(np.modf(np.abs(V[:, 1] * 44))[0]); rib = np.sin(V[:, 1] * 150) * np.clip(np.abs(N[:, 0]) * 1.4 - .5, 0, 1) * (V[:, 1] > -.05) * (V[:, 1] < .22); return V + N * (b * (saw - .4) * .0042 + rib * .0010 + fbm(V, 24, 2, 5) * .0014)[:, None]

    def slots(c, n, jaw):
        if jaw: return np.where(n[:, 2] > .55, MOUTH, BELLY), np.full(len(c), SCALES)
        return np.where((-n[:, 2] > .50) | ((c[:, 1] > .24) & (c[:, 1] < .39) & (n[:, 1] - n[:, 2] > .8) & (np.abs(n[:, 0]) < .55)), BELLY, HIDE), np.full(len(c), SCALES)
    return m, dict(want=2100, sculpt=sculpt, slots=slots)



KEYS = dict(glint=('quartz_guide', glint, {HIDE: (.50, .66, .86), BELLY: (.62, .61, .58), CRYSTAL: (.45, .80, .97), GLOW: (.25, .85, 1.), CLAW: (.05, .05, .06), MEMBRANE: (.40, .68, .88), MOUTH: (.35, .16, .17), 'scale': 105}),
            hob=('ash_warden', hob, {HIDE: (.24, .19, .15), BELLY: (.20, .16, .13), CRYSTAL: (.75, .35, .12), GLOW: (1., .33, .05), CLAW: (.20, .16, .13), MEMBRANE: (.3, .2, .2), MOUTH: (.12, .05, .04), 'scale': 34}),
            skein=('storm_skimmer', skein, {HIDE: (.16, .25, .36), BELLY: (.34, .46, .56), CRYSTAL: (.30, .70, .86), GLOW: (.18, .80, 1.), CLAW: (.16, .24, .34), MEMBRANE: (.16, .46, .56), MOUTH: (.10, .05, .08), 'scale': 90}))
# what NeonCharacterURP.shader makes of Glint's tints (its pet block, see there), so the pictures here show the game's colours
GAME = {'ice': (.50, .66, .86), 'ivory': (.62, .61, .58)}


def at_level(L, level):
    """the model as the game draws it at a heart level (1 to 5)"""
    keep = L['kind'][L['T'][:, 0]] // 32 < level; q = dict(L); q['T'] = L['T'][keep]; q['kind'] = L['kind'] % 32; return q


def count(L, level=5): return int((L['kind'][L['T'][:, 0]] // 32 < level).sum())


def outward(L):
    """the share of triangles whose face looks the way their corners' normals do (the game draws that side only)"""
    T = L['T'][:, ::-1]; V = L['V']; n = np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]]); return float(((n * L['N'][T].sum(1)).sum(1) > 0).mean())


def stage(items, look, path, ppm, night=False, black=False, elev=10., pad=.25):
    """a row of models on a ground, drawn as the game shows them from the given distance: ppm is pixels for one metre.
    items: (model, turn about the upright axis in degrees)"""
    bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene; mats = {}; x = 0.; lo = []; hi = []
    ink = bpy.data.materials.new('ink'); ink.use_nodes = True; ink.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (0, 0, 0, 1); ink.node_tree.nodes['Principled BSDF'].inputs['Roughness'].default_value = 1; ink.node_tree.nodes['Principled BSDF'].inputs['Specular IOR Level'].default_value = 0
    for L, turn in items:
        a = math.radians(turn); R = np.array([[math.cos(a), -math.sin(a), 0], [math.sin(a), math.cos(a), 0], [0, 0, 1]]); V = L['V'] @ R.T; N = L['N'] @ R.T; w = V[:, 0].max() - V[:, 0].min(); at = A(x - V[:, 0].min(), 0, -V[:, 2].min()); x += w + pad
        ky = L['show'] * 4096 + L['kind'] % 32 * 64 + L['tint']; tk = ky[L['T'][:, 0]]
        for u in np.unique(tk):
            m = tk == u; sl, kd, tn = u // 4096, u // 64 % 64, u % 64; F = L['T'][m][:, ::-1]; i, y = np.unique(F, return_inverse=True); me = bpy.data.meshes.new('m'); me.from_pydata((V[i] + at).tolist(), [], y.reshape(-1, 3).tolist()); me.normals_split_custom_set_from_vertices(N[i].tolist())
            c = me.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT'); c.data.foreach_set('color', np.stack([L['ao'][i], L['edge'][i], 0 * i, 0 * i + 1.], 1).astype(np.float32).ravel()); ob = bpy.data.objects.new('m', me); sc.collection.objects.link(ob)
            mt = ink if black else clay._mat(mats, look, int(sl), int(kd), int(tn)); mt.use_backface_culling = True; me.materials.append(mt)
        lo.append((V + at).min(0)); hi.append((V + at).max(0))
    lo = np.min(lo, 0); hi = np.max(hi, 0); mid = (lo + hi) / 2; wide_m = hi[0] - lo[0] + pad * 2; high_m = (hi[2] - lo[2]) * 1.25 + pad; q = max(wide_m, 12.)
    fl = bpy.data.meshes.new('f'); fl.from_pydata([(mid[0] - q, -q, 0), (mid[0] + q, -q, 0), (mid[0] + q, q, 0), (mid[0] - q, q, 0)], [], [(0, 1, 2, 3)]); fo = bpy.data.objects.new('f', fl); sc.collection.objects.link(fo); fm = bpy.data.materials.new('floor'); fm.use_nodes = True
    fm.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (.86, .84, .80, 1) if black else (.030, .032, .040, 1) if night else (.46, .37, .25, 1); fm.node_tree.nodes['Principled BSDF'].inputs['Roughness'].default_value = .85; fl.materials.append(fm)
    w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; bg = w.node_tree.nodes['Background']; bg.inputs[0].default_value = (.86, .84, .80, 1) if black else (.010, .014, .030, 1) if night else (.42, .56, .80, 1); bg.inputs[1].default_value = 1.6 if black else 1.
    if not black:
        for d, e, col in (((-.55, .75, .8), .22 if night else 4.2, (.55, .68, 1.) if night else (1., .95, .86)), ((.9, .4, .35), .05 if night else .9, (.6, .75, 1.))):
            l = bpy.data.lights.new('l', 'SUN'); l.energy = e; l.color = col; l.angle = .05; o = bpy.data.objects.new('l', l); o.rotation_euler = Vector(d).to_track_quat('Z', 'Y').to_euler(); sc.collection.objects.link(o)
    cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.type = 'ORTHO'; e = math.radians(elev); d = A(0, math.cos(e), math.sin(e)); wide = int(wide_m * ppm) // 2 * 2; high = int(high_m * ppm) // 2 * 2
    cam.data.ortho_scale = max(wide_m, high_m * wide / high) if wide >= high else high_m; cam.location = A(mid[0], 0, (hi[2] - lo[2]) * .52) + d * 20; cam.rotation_euler = Vector(-d).to_track_quat('-Z', 'Y').to_euler(); cam.data.clip_end = 100
    en = {x_.identifier for x_ in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items}; sc.render.engine = 'BLENDER_EEVEE' if 'BLENDER_EEVEE' in en else 'BLENDER_EEVEE_NEXT'; sc.render.resolution_x = wide; sc.render.resolution_y = high; sc.view_settings.view_transform = 'AgX'
    try: sc.eevee.use_raytracing = True; sc.eevee.taa_render_samples = 16
    except Exception: pass
    sc.render.filepath = path; sc.render.image_settings.file_format = 'JPEG'; sc.render.image_settings.quality = 90; bpy.ops.render.render(write_still=True)


def sheets(who, made, look, folder):
    """the pictures for judging: the turn of the grown pet by day and night as the game shows it from 2.2 m (drawn at twice
    that size), its black outline from 6 m, and the five heart levels in a row"""
    os.makedirs(folder, exist_ok=True); L = made[1]; turn = [(at_level(L, 3), a) for a in (180, 90, 0, 140)]      # front, side, back, three quarter
    stage(turn, look, os.path.join(folder, '%s_turn_day.jpg' % who), 850); stage(turn, look, os.path.join(folder, '%s_turn_night.jpg' % who), 850, night=True)
    stage(turn, look, os.path.join(folder, '%s_outline_6m.jpg' % who), 156 * 2, black=True); stage([(at_level(L, k), 140) for k in range(1, 6)], look, os.path.join(folder, '%s_levels.jpg' % who), 850)
    stage([(at_level(made[s], 1), 140) for s in range(3)] + [(at_level(made[2], 5), 140)], look, os.path.join(folder, '%s_growth.jpg' % who), 600)


if __name__ == '__main__':
    arg = sys.argv[sys.argv.index('--') + 1:]; raw, out, prev, who = arg[:4]; key, fn, look = KEYS[who]; made = []; os.makedirs(out, exist_ok=True)
    for st in range(3):
        bpy.ops.wm.read_factory_settings(use_empty=True); m, kw = fn(os.path.join(raw, 'pet_%s_0.bytes' % key), st); L = m.finish(os.path.join(out, 'pet_%s_%d.bytes' % (key, st)), **kw); made.append(L)
        print('PETS %s stage %d: triangles at heart level 1 to 5: %s, faces that look outward %.3f, file %d KB' % (who, st, [count(L, k) for k in range(1, 6)], outward(L), os.path.getsize(os.path.join(out, 'pet_%s_%d.bytes' % (key, st))) // 1024), flush=True)
        if st == 2: import shutil; shutil.copyfile(os.path.join(out, 'pet_%s_2.bytes' % key), os.path.join(out, 'pet_%s_3.bytes' % key))
    if who == 'glint':
        for k, c in GAME.items(): clay.TONES[TINT[k]] = c
    if len(arg) > 4: sheets(who, made, look, arg[4])
    else: show([at_level(L, 5) for L in made], prev, look)
