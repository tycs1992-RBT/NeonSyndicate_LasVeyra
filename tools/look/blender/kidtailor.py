"""Look Revamp children, part 2: the clothes (used by kids.py).

The clothes of a child are its body: they are cut and draped over a plain dressmaker's form, smooth rings on the skeleton of
the game's own rig, which is never saved and never drawn. All sizes in this file are rig units (the rig of a grown-up is 1),
so every rule of wardrobe.py holds; saving multiplies with the size of the child. The arms stand SPREAD degrees away from the
body while sewing; the game knows that angle (LookKidsRules.ArmSpread).
Canonical space: x side (the child's left is +x), front is -y, z up.
"""
import math, os, struct
import numpy as np
from mathutils import Vector
import undercloth, wardrobe
from wardrobe import (Body, UP, at_belt, belt, boots, buttons, closed, crystal, cut, dec, edges, fix, fold, join, keep, laces, normals, pack, panel, pouch, ring, sash, satchel, scarf, shell, smooth,
                      stud, top, tree, tris, tube, unit, voxel)

SPREAD = 28.
RIM = wardrobe.rim
NAMES = ('pelvis', 'spine_01', 'spine_03', 'neck_01', 'Head', 'upperarm_l', 'lowerarm_l', 'hand_l', 'upperarm_r', 'lowerarm_r', 'hand_r', 'thigh_l', 'calf_l', 'foot_l', 'thigh_r', 'calf_r', 'foot_r')
ALIAS = {'spine_02': 'spine_01'}
GROUPS = dict(arm=('upperarm', 'lowerarm'), hand=('hand',), leg=('thigh', 'calf'), foot=('foot',), head=('Head',), neck=('neck',), torso=('pelvis', 'spine'))
step = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(np.clip((np.asarray(x, float) - a) / (b - a), 0, 1))


def rest(girl):
    """The joints of the rig (RigLayout.From with size 1, bulk 0.875) with the arms spread."""
    sx = .2 * (.88 if girl else 1.) * .96875; hx = .108 if girl else .1; a = math.radians(SPREAD); J = [(0, 0, .95), (0, 0, 1.05), (0, 0, 1.29), (0, 0, 1.54), (0, 0, 1.63)]
    for m in (1, -1): d = np.array([m * math.sin(a), 0, -math.cos(a)]); s = np.array([m * sx, 0, 1.48]); J += [s, s + d * .29, s + d * .55]
    for m in (1, -1): J += [(m * hx, 0, .90), (m * hx, 0, .47), (m * hx, 0, .05)]
    return np.array(J, float)


def calmed(V, F):
    """A single point that was pushed far away from all its neighbours (by the end of a trouser leg, say) goes back between them."""
    V = np.array(V, float); E = edges(F); far = max(.008, 1.1 * float(np.median(np.linalg.norm(V[E[:, 0]] - V[E[:, 1]], axis=1)))); n = np.zeros(len(V)); np.add.at(n, E.ravel(), 1); moved = 0
    for _ in range(12):
        A = np.zeros_like(V); np.add.at(A, E[:, 0], V[E[:, 1]]); np.add.at(A, E[:, 1], V[E[:, 0]]); A /= np.maximum(n, 1)[:, None]; bad = (np.linalg.norm(V - A, axis=1) > far) & (n > 2)
        if not bad.any(): break
        V[bad] = A[bad]; moved += int(bad.sum())
    if moved: print('   CALMED', moved)
    return V


def snap(P, t, far):
    """Thinning can throw a point far off; such a point goes back to the nearest place of the full shape."""
    P = np.array(P, float)
    for i, p in enumerate(P):
        q, _, _, d = t.find_nearest(Vector(p))
        if q is not None and d > far: P[i] = q
    return P


def loft(C, X, Y, R, n=40):
    """A closed tube of ovals: centres C, axes X and Y per ring, R rows of (width, front, back)."""
    th = np.linspace(0, 2 * np.pi, n, endpoint=False); c, s = np.cos(th), np.sin(th); V = []
    for o, x, y, (w, f, b) in zip(C, X, Y, R): V.append(np.asarray(o) + (c * w)[:, None] * np.asarray(x) + (s * np.where(s < 0, f, b))[:, None] * np.asarray(y))
    m = len(V); V = np.concatenate(V + [[C[0]], [C[-1]]]); F = [(i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n, (i + 1) * n + j) for i in range(m - 1) for j in range(n)]; F = np.concatenate([tris(np.array(F)), [(m * n, (j + 1) % n, j) for j in range(n)], [(m * n + 1, (m - 1) * n + j, (m - 1) * n + (j + 1) % n) for j in range(n)]])
    if (normals(V, F) * (V - V.mean(0))).sum() < 0: F = F[:, ::-1]
    return V, F


class Kid(Body):
    """The dressmaker's form and everything the tailor of wardrobe.py asks of a body."""

    def __init__(s, head, girl, slim=0.):
        s.fem, s.names, s.mir, s.turn, s.whole, s.bareable, s.layers, s.out, s.worn = girl, list(NAMES), False, False, False, False, [], {}, (); s.shares = {}; s.bands = []; s.still = {}; s.calm = s.cuff = s.even = s.supple = None; s.side = .150 * (.95 if girl else 1.); wardrobe.dec = s.thin; wardrobe.rim = lambda V, F, thick=.004, fold=.016: RIM(V, F, .0035, .009); s.rest = rest(girl); J = {n: p.copy() for n, p in zip(NAMES, s.rest)}; J['spine_03'][2] = 1.335; J['spine_02'] = np.array([0, 0, 1.17]); s.J = J; s.head = head; k = 1 / head.rig; q = 1 - slim
        rows = [(.80, .080, .066, .078), (.86, .130, .090, .104), (.92, .148, .098, .116), (1.0, .146, .104 * q, .106), (1.08, .138, .108 * q, .092), (1.16, .136, .110 * q, .090), (1.24, .141, .107, .094), (1.32, .148, .102, .100), (1.40, .150, .094, .101), (1.45, .143, .084, .097), (1.485, .124, .071, .087), (1.512, .092, .059, .075), (1.540, .066, .051, .064), (1.60, .057, .048, .058), (1.66, .054, .046, .056)]
        if girl: rows = [(z, w * (.95 if z > 1.2 else 1.02 if z < 1.05 else .97), f, b) for z, w, f, b in rows]
        torso = loft([(0, 0, r[0]) for r in rows], [(1, 0, 0)] * len(rows), [(0, 1, 0)] * len(rows), [r[1:] for r in rows], 48); parts = [torso]; W = [s.spine(torso[0])]
        for sd, m in (('l', 1), ('r', -1)):
            a, b, c = J['upperarm_' + sd], J['lowerarm_' + sd], J['hand_' + sd]; d = unit(b - a); x = np.cross([0, 1., 0], d); t = np.array([-.045, -.02, .02, .08, .16, .25, .29, .33, .42, .50, .55, .585, .63, .67, .705]); r = np.array([.018, .031, .039, .042, .040, .037, .036, .0365, .034, .028, .0255, .030, .033, .027, .012]); flat = step(.55, .60, t)
            p = loft([a + d * u + np.array([0, 0, -.014]) * (1 - step(0, .13, u)) for u in t], [x] * len(t), [(0, 1, 0)] * len(t), [(v * (1 - .45 * f), v * (1 + .25 * f), v * (1 + .25 * f)) for v, f in zip(r, flat)], 28); u = (p[0] - a) @ d; w = np.zeros((len(u), len(NAMES))); i = NAMES.index('upperarm_' + sd); up = step(-.045, .045, u); fore = step(.255, .325, u); hand = step(.53, .57, u); w[:, 2] = 1 - up; w[:, i] = up * (1 - fore); w[:, i + 1] = up * fore * (1 - hand); w[:, i + 2] = up * hand; parts.append(p); W.append(w)
            q0 = np.linspace(0, 1, 7); ax = abs(a[0]); xs = .035 + (ax - .037) * q0; rv = .046 - .010 * q0; y = loft(np.stack([m * xs, 0 * xs + .002, 1.545 - (xs - .045) * .29 - rv], 1), [(0, 0, 1.)] * 7, [(0, 1., 0)] * 7, [(v, h, h * 1.08) for v, h in zip(rv, .056 - .016 * q0)], 24); w = np.zeros((len(y[0]), len(NAMES))); u = step(ax - .06, ax + .02, np.abs(y[0][:, 0])) * .45; w[:, 2] = 1 - u; w[:, i] = u; parts.append(y); W.append(w)
        for sd, m in (('l', 1), ('r', -1)):
            hx = J['thigh_' + sd][0]; z = np.array([.955, .90, .82, .72, .60, .52, .47, .42, .34, .24, .14, .085, .045]); r = np.array([.070, .079, .078, .071, .061, .054, .052, .051, .054, .048, .038, .036, .036]); inn = np.interp(z, [.5, .9], [0, -.012]); p = loft([(hx + m * i, .004 * (v < .4), v) for v, i in zip(z, inn)], [(1, 0, 0)] * len(z), [(0, 1, 0)] * len(z), [(v, v, v * 1.04) for v in r], 32)
            y = np.array([.058, .040, .010, -.03, -.07, -.11, -.145, -.172, -.186]); wd = np.array([.018, .034, .039, .041, .045, .049, .047, .036, .016]); hi = np.array([.05, .078, .090, .088, .072, .056, .046, .038, .028]); f = loft([(hx + m * .004 * i, v, .016 + h / 2) for i, (v, h) in enumerate(zip(y, hi))], [(1, 0, 0)] * len(y), [(0, 0, 1)] * len(y), [(a, h / 2, h / 2) for a, h in zip(wd, hi)], 28)
            for q2 in (p, f):
                V = q2[0]; w = np.zeros((len(V), len(NAMES))); i = NAMES.index('thigh_' + sd); th = step(.965, .85, V[:, 2]); sh = step(.51, .43, V[:, 2]); ft = np.maximum(step(.10, .055, V[:, 2]), step(-.03, -.06, V[:, 1])) if q2 is f else step(.10, .055, V[:, 2]); w[:, 0] = 1 - th; w[:, i] = th * (1 - sh); w[:, i + 1] = th * sh * (1 - ft); w[:, i + 2] = th * sh * ft; parts.append(q2); W.append(w)
        used = np.unique(head.T); r = np.zeros(len(head.P), int); r[used] = np.arange(len(used)); hv, hf = closed(head.P[used] * k, r[head.T]); parts.append((hv, hf)); W.append(s.spine(hv)); V, Q = voxel(*join(*parts), .012); E = edges(Q); V = smooth(V, E, 3); trees = [(tree(p), p, w) for p, w in zip(parts, W)]; A = np.zeros((len(V), len(NAMES)))
        for i, v in enumerate(V):
            best = min(((t.find_nearest(Vector(v)), p, w) for t, p, w in trees), key=lambda h: h[0][3]); A[i] = best[2][best[1][1][best[0][2]]].mean(0)
        A = smooth(A, E, 7); s.V, s.F, s.W = V, tris(Q), A / A.sum(1, keepdims=True); s.N = normals(s.V, s.F); s.cV, s.cF = s.V, s.F; s.bvh = tree((s.V, s.F)); s.oV, s.oN, s.oW, s.oF, s.parts, s.UV = s.V[:3], s.N[:3], s.W[:3], np.array([[0, 1, 2]]), [], np.zeros((3, 2))
        s.g = {n: s.W[:, [i for i, b in enumerate(NAMES) if b.startswith(pre)]].sum(1) for n, pre in GROUPS.items()}; s.trunk = tree(keep(s.V, s.F, (s.g['arm'] + s.g['hand'] < .35)[s.F].all(1))); s.cy, s.h = 0., 1.63; s.headlayers = []; H = head.P[head.P[:, 2] > head.eyez]; s.skullat = (head.c * k + [0, 0, .004], H[:, 2].max() * k); wardrobe.skull = lambda b: b.skullat
        print('FORM %s %d points, crown %.3f' % (head.name, len(s.V), s.skullat[1]))

    def spine(s, P):
        """Weights of the trunk, the neck and the head."""
        z = P[:, 2]; w = np.zeros((len(P), len(NAMES))); a, b, c = step(.99, 1.11, z), step(1.20, 1.36, z), step(1.50, 1.565, z); h = step(-.020, .012, (P[:, 1] - .02) * -.35 + (z - 1.588) * .94); w[:, 0] = 1 - a; w[:, 1] = a * (1 - b); w[:, 2] = b * (1 - c); w[:, 3] = c * (1 - h); w[:, 4] = c * h; return w / np.maximum(w.sum(1, keepdims=True), 1e-9)

    def weights(s, V, F, own, soft): return Body.weights(s, V, F, ALIAS.get(own, own), soft)

    def wear(s, V, F, slot, gap=.004, layer=True, soft=6, own=None, hemmed=True, flat=False):
        """As in wardrobe.py; open edges are drawn straight first, so a hem never folds into itself."""
        B = wardrobe.border(F) if hemmed else []; V = calmed(V, F) if hemmed else V; soft = s.supple or soft
        if len(B) and s.even is None:
            hold = np.ones(len(V)); hold[np.unique(B)] = 0; V = smooth(V, B, 5, .5, hold); low = V[:, 2] < (V[:, 2].max() + V[:, 2].min()) / 2
            lift = np.where(low & (hold == 0), smooth(V, B, 30, .5, hold)[:, 2] - V[:, 2], 0)[:, None]; V = V + smooth(lift, edges(F), 5, .5, 1 - hold) * [0, 0, 1.]
        return Body.wear(s, V, F, slot, gap, layer, soft, own, hemmed, flat)

    def drape(s, V, F, pin, *a, **k):
        """As in wardrobe.py; where a skirt begins below the waist (s.calm) it may not bunch up, and the end of a sleeve (s.cuff) keeps its round shape.
        Below s.even only the large movement of the cloth stays: the free corners of an open coat would curl up."""
        for sd in 'lr' if s.cuff else '': t, d = s.arm(V, sd); pin = np.maximum(pin, (d < .10) * np.clip((t - s.cuff + .30) / .12, 0, 1))
        V0 = V; V = Body.drape(s, V, F, pin, *a, **k)
        if s.even: V = V + (V0 + smooth(V - V0, edges(F), 90, .5) - V) * (1 - step(s.even, s.even + .08, V0[:, 2]))[:, None]
        if s.calm is None: return V
        w = (step(s.calm - .27, s.calm - .13, V[:, 2]) * (1 - step(s.calm, s.calm + .05, V[:, 2])))[:, None]; return V * (1 - w) + smooth(V, edges(F), 24, .5) * w

    def share(s, slot, k):
        """The last piece of a slot keeps k times as many triangles as the others (0 = it is never thinned)."""
        s.shares[id(s.out[slot][-1][0])] = k

    def thin(s, V, F, ratio):
        k = s.shares.get(id(V), 1.)
        if k == 0 and ratio > .05: return V, tris(F)
        P, G = dec(V, F, min(1., ratio * (k or 1.))); return snap(P, tree((V, F)), .003), G

    def sleeve(s, t):
        """Two cuts that end both sleeves at t. The arms hang close to the body here, so only cloth right at the arm is cut."""
        r = []
        for sd in 'lr':
            p, d = s.along(('upperarm_' + sd, 'lowerarm_' + sd, 'hand_' + sd), max(t, .001)); sx = np.sign(s.J['lowerarm_' + sd][0]); far = .30 if t < .3 else .095
            if t < .3:
                r.append((np.array([sx * (s.side + .028), 0, 0]), np.array([sx, 0, 0]), lambda C, sd=sd, sx=sx: (C[:, 0] * sx > s.side) & (((C[:, 2] > 1.28) & (s.arm(C, sd)[1] < .30)) | ((s.arm(C, sd)[1] < .085) & (C[:, 0] * sx > s.side + .045))))); continue
            r.append((p, d, lambda C, sd=sd, sx=sx, t=t, far=far: (C[:, 0] * sx > abs(s.J['upperarm_' + sd][0]) * .55) & (s.arm(C, sd)[1] < far) & (s.arm(C, sd)[0] > t - .6)))
        return r

    def finish(s, path, levels):
        """Saves through wardrobe.py, cuts hidden cloth away and hands the levels back as arrays in rig units."""
        s.save(path, levels); undercloth.strip(path); b = open(path, 'rb').read(); o = 16; names = []
        for _ in range(2):
            n = struct.unpack_from('<i', b, o)[0]; o += 4; row = []
            for _ in range(n): k = struct.unpack_from('<i', b, o)[0]; row.append(b[o + 4:o + 4 + k].decode()); o += 4 + k
            names.append(row)
        out = []; count = struct.unpack_from('<i', b, o)[0]; o += 4
        for _ in range(count):
            nv, nf = struct.unpack_from('<2i', b, o); o += 8; a = np.frombuffer(b, dtype=[('p', '<f4', 3), ('n', 'i1', 4), ('c', 'u1', 4), ('i', 'u1', 4), ('w', 'u1', 4)], count=nv, offset=o); o += nv * 28; F = np.frombuffer(b, '<u2', nf * 3, o).reshape(nf, 3).astype(int); o += nf * 6; W = np.zeros((nv, len(NAMES))); np.add.at(W, (np.arange(nv)[:, None], a['i'].astype(int)), a['w'] / 255.)
            P = a['p'].astype(float); P[:, 2] += .016 * (1 - step(.0, .14, P[:, 2])); N = unit(a['n'][:, :3].astype(float)); g = np.cross(P[F[:, 1]] - P[F[:, 0]], P[F[:, 2]] - P[F[:, 0]]); back = (g * N[F].sum(1)).sum(1) < 0; F[back] = F[back][:, ::-1]; slots = names[1]; [slots.append(q[1]) for q in s.bands if q[1] not in slots]; C = a['c'] / 255.; of = ((C[:, 2] * 255 + .5) // 25).astype(int)
            for slot, k in s.still.items(): m = of == slots.index(slot); W[m, 2] += W[m, 5:11].sum(1) * (1 - k); W[m, 5:11] *= k
            out.append(s.divide((P, N, C, F, W), slots))
        assert len(slots) <= 10, slots; return slots, out

    def divide(s, level, slots):
        """Hems, yokes, cuffs, pockets and patches: the finished cloth is divided along clean lines and one side becomes another
        cloth, a hair thicker. Nothing lies on top of anything, so nothing can show through and it costs next to nothing."""
        P, N, C, F, W = level; slot_of = lambda: ((C[:, 2] * 255 + .5) // 25).astype(int)
        for base, slot, planes, only, lift in s.bands:
            i, k = slots.index(base), slots.index(slot); planes = [(np.asarray(c, float), unit(np.asarray(n, float))) for c, n in planes]
            for co, no in planes:
                mine = slot_of()[F[:, 0]] == i; mine &= only(P[F].mean(1)) if only is not None else True; d = (P - co) @ no; d[np.abs(d) < 5e-4] = 0; hit = mine & (d[F].max(1) > 0) & (d[F].min(1) < 0); made, new, tri = {}, [], []
                def mid(a, b):
                    q = (min(a, b), max(a, b))
                    if q not in made: made[q] = len(P) + len(new); new.append((q[0], q[1], d[q[0]] / (d[q[0]] - d[q[1]])))
                    return made[q]
                for f in F[hit]:
                    g = np.sign(d[f]); zero = np.flatnonzero(g == 0); j = int(zero[0]) if len(zero) else int(np.flatnonzero(g == -np.sign(g.sum()))[0]); a, b, c = f[j], f[(j + 1) % 3], f[(j + 2) % 3]
                    if len(zero): m = mid(b, c); tri += [(a, b, m), (a, m, c)]
                    else: m, n = mid(a, b), mid(a, c); tri += [(a, m, n), (m, b, c), (m, c, n)]
                if tri: a, b, x = np.array([q[0] for q in new]), np.array([q[1] for q in new]), np.array([q[2] for q in new])[:, None]; P, N, C, W = [np.concatenate([Z, Z[a] * (1 - x) + Z[b] * x]) for Z in (P, N, C, W)]; N = unit(N); F = np.concatenate([F[~hit], tri])
            M = P[F].mean(1); of = slot_of()[F[:, 0]]; g = of == i; g &= only(M) if only is not None else True
            for co, no in planes: g &= (M - co) @ no < 0
            if not g.any(): print('   BAND %s on %s is empty' % (slot, base)); continue
            u, j = np.unique(F[g], return_inverse=True); G = j.reshape(-1, 3); rest_ = {(min(a, b), max(a, b)) for f in F[~g & (of == i)] for a, b in ((f[0], f[1]), (f[1], f[2]), (f[2], f[0]))}; seam = [(a, b) for f in G for a, b in ((f[0], f[1]), (f[1], f[2]), (f[2], f[0])) if (min(u[a], u[b]), max(u[a], u[b])) in rest_]; n = len(P)
            C2 = C[u].copy(); C2[:, 2] = (k * 25 + np.round((C2[:, 2] * 255 - i * 25 + 9) % 24)) / 255; strip = [t for a, b in seam for t in ((n + b, n + a, u[a]), (n + b, u[a], u[b]))]; e = np.unique([a for q in seam for a in q]).astype(int)
            if len(e): C2[e, 1] = .74; C[u[e], 1] = .24; C[u[e], 0] *= .78
            P, N, C, W = np.concatenate([P, P[u] + N[u] * lift]), np.concatenate([N, N[u]]), np.concatenate([C, C2]), np.concatenate([W, W[u]]); F = np.concatenate([F[~g], G + n] + ([np.array(strip)] if strip else []))
        u, j = np.unique(F, return_inverse=True); return P[u], N[u], C[u], j.reshape(-1, 3), W[u]


# ---------------------------------------------------------------- small things


def breeches(b, slot, low, ease=.014, loose=.020, frames=22, under=False):
    """Loose trousers that are gathered where the boots begin. low: where they end (1 knee, 2 ankle). under: narrow at the hips, for below a skirt."""
    z = b.J['pelvis'][2] + .06; zl = b.along(('thigh_l', 'calf_l', 'foot_l'), low)[0][2]; e = lambda P: np.where(P[:, 2] > zl + .02, ease, .006) * step(zl - .02, zl + .05, P[:, 2]) + .005 + loose * np.clip((b.J['thigh_l'][2] - P[:, 2]) / .3, 0, 1) * step(zl + .01, zl + .15, P[:, 2]); V, F = b.inflate((lambda P: e(P) - (.013 * step(.72, .86, P[:, 2]))) if under else e, .0145)
    pl = [((0, 0, z), (0, 0, 1), None), ((0, 0, zl), (0, 0, -1), None)] + b.hands_off(z); V, F = cut(V, F, pl); pin = np.clip((V[:, 2] - z + (.24 if under else .07)) / .05, 0, 1) + np.clip((zl + .05 - V[:, 2]) / .04, 0, 1); V = b.drape(V, F, pin, frames, 14, .8); V = fold(b, V, F, .002 if under else .006, 5, ('leg',)); V = b.clear(V, .004); b.wear(V, F, slot); b.share(slot, .75); return V, F


def sew(b, base, slot, planes, only=None, lift=.003):
    """The part of a garment behind all the planes becomes another cloth (see Kid.divide)."""
    b.bands.append((base, slot, planes, only, lift))


def wrists(b, base, slot, t0=1.76):
    for sd in 'lr': p, d = b.along(('upperarm_' + sd, 'lowerarm_' + sd, 'hand_' + sd), t0); sew(b, base, slot, [(p, -d)], lambda C, sd=sd: (b.arm(C, sd)[1] < .10) & (b.arm(C, sd)[0] > t0 - .2) & (C[:, 0] * np.sign(b.J['hand_' + sd][0]) > 0))


def square(b, base, slot, x, z, w, h, turn=0.):
    """A pocket or a mended place on the front of a garment."""
    a = math.radians(turn); X, Z = np.array([math.cos(a), 0, math.sin(a)]), np.array([-math.sin(a), 0, math.cos(a)]); c = np.array([x, 0, z]); sew(b, base, slot, [(c + X * w, X), (c - X * w, -X), (c + Z * h, Z), (c - Z * h, -Z)], lambda C: (C[:, 1] < -.01) & (np.abs(C[:, 0] - x) < w + .05) & (np.abs(C[:, 2] - z) < h + .05), .0025)


def tassels(b, V, F, slot, n, length=.034, every=1, seed=3):
    """A fringe for a crowd: one thin triangle per tassel along the lower edge of a shawl."""
    r = np.random.default_rng(seed); N = normals(V, F); R, Q, M = V[-n:], V[-2 * n:-n], N[-n:]; P = []
    for i in range(0, n - every, every): d = unit(R[i] - Q[i]); s = R[i + every] - R[i]; L = length * r.uniform(.8, 1.15); a = R[i] - d * .003 + M[i] * .002; P += [a + s * .14, a + s * .80, a + s * (.47 + r.normal(0, .20)) + d * L + M[i] * r.uniform(.0, .006)]
    b.wear(np.array(P), np.arange(len(P)).reshape(-1, 3), slot, layer=False, hemmed=False, soft=0); b.share(slot, 0)


def shawl(b, slot, reach, front, length=.034, seed=4, z=1.556, start=.078, gap=.008):
    """A short cloth round the shoulders, open in front: it walks from the neck outwards over all that is worn and hangs down where nothing
    carries it. It starts low, because a child has a short neck."""
    n, m = 96, 20; th = np.linspace(-np.pi / 2 + front * 2.2, 1.5 * np.pi - front * 2.2, n); d = np.stack([np.cos(th), np.sin(th), 0 * th], 1); P = np.stack([np.cos(th) * start * 1.04, np.sin(th) * start + .006, z + .010 * np.sin(th)], 1); ds = reach / (m - 1); rows = [P]; side = np.stack([np.arange(n - 1), np.arange(1, n)], 1)
    for i in range(1, m): Q = b.clear(P + unit(d * .70 + np.array([0, 0, -.30])) * ds, gap); d = unit(Q - P); d = unit(smooth(d, side, 2, .5)); P = P + d * ds; rows.append(P)
    V = np.concatenate(rows); F = np.array([(i * n + j, (i + 1) * n + j, (i + 1) * n + j + 1, i * n + j + 1) for i in range(m - 1) for j in range(n - 1)]); F = F if normals(V, F)[:, 2].sum() > 0 else F[:, ::-1]; E = edges(F); hold = (np.arange(len(V)) // n == 0).astype(float); V = b.clear(smooth(V, E, 4, .5, hold), gap)
    q = np.repeat(np.linspace(0, 1, m), n); a = np.tile(th, m); wave = (.5 + .5 * np.sin(8 * a + seed)) * .60 + (.5 + .5 * np.sin(13 * a + 2.1 * seed + 1)) * .40; V = V + normals(V, F) * (.013 * q ** 1.4 * wave)[:, None]; b.wear(V, F, slot, layer=False, soft=8); b.share(slot, 1.2); tassels(b, V, F, slot, n, length, seed=seed)


def tail(b, x0, x1, length):
    """The end of a neck cloth on the chest."""
    z = b.J['neck_01'][2] - .012; panel(b, 'scarf', x0, x1, z, z - length, .015, ripple=.002, nx=6, flare=.25)


def shoes(b, high, straps=(1.93,), cuff=.042):
    """Leather boots with a soft sole and a turned cuff."""
    n = len(b.worn); boots(b, 'leather', 'leather2', high, straps=straps, vox=.0120, cuff=False)
    for sd, (V, F) in zip('lr', b.worn[n:n + 2]):
        p, d = b.along(('thigh_' + sd, 'calf_' + sd, 'foot_' + sd), high)
        if cuff: R, G, _, _ = ring(b, [tree((V, F))], p + d * cuff * .42, -d, cuff, .0045, n=56, reach=.3); b.wear(R, G, 'leather2', layer=False, hemmed=False, soft=2); b.share('leather2', .8)
    for i, piece in enumerate(b.out['leather'][-2:]): b.shares[id(piece[0])] = 1.3


def bow(b, slot, p, d, size, bone='Head'):
    """A small ribbon tied round the end of a braid or at the root of a puff. p, d in rig units."""
    d = unit(np.asarray(d, float)); u = unit(np.cross(d, [0, 1., .2])); v = np.cross(d, u); th = np.linspace(0, 2 * np.pi, 8, endpoint=False); A = [tube(p + np.outer(np.cos(th), u) * size * .60 + np.outer(np.sin(th), v) * size * .60, size * .34, 4, True)]
    for g in (-1, 1):
        t = np.linspace(0, 1, 5); C = p - v * size * .55 + np.outer(np.sin(t * np.pi) * size * 1.7 * g, u) + np.outer((t - .5) * size * 1.1, d); A.append(tube(C, size * (.16 + .16 * np.sin(t * np.pi)), 4)); A.append(tube([p - v * size * .6, p - v * size * .8 + u * g * size * .5 + d * size * .9, p - v * size * .7 + u * g * size * .75 + d * size * 1.9], [size * .15, size * .2, size * .14], 4))
    fix(b, pack(*A), slot, bone); b.share(slot, 0)


def pendant(b, c, out, size=.013, slot='leather2', bone='spine_03', cord=3.4, neck=None, metal='metal'):
    """A small crystal on a cord. neck: (half width, height) of the neckline when it hangs from the neck."""
    crystal(b, 'crystal', c, out, unit(UP - out * (UP @ out)), size, bone, metal); b.share('crystal', 0)
    if neck is None: fix(b, tube([c + UP * size * 1.4, c + UP * size * cord + out * .001], .0022, 4), slot, bone); b.share(slot, 0); return
    for sx in (1, -1):
        z0 = c[2] + size * 1.3; at = [b.on(sx * neck[0] * q, z0 + (neck[1] - z0) * q) for q in (.35, .7, 1.)]; fix(b, tube([c + UP * size * 1.3] + [p + n * .007 for p, n in at], .0020, 4), slot, bone); b.share(slot, 0)


def girdle(b, z, width): V, F, P, D = ring(b, [tree(keep(v, f, (np.minimum(b.arm(v, 'l')[1], b.arm(v, 'r')[1]) > .105)[np.asarray(f)].all(1))) for v, f in b.worn] + [b.trunk], np.array([0, 0, z]), np.array([0, 0, 1.]), width, .010, n=96); return P, D


# ---------------------------------------------------------------- five outfits


def lines(b): return b.J['pelvis'][2], b.J['calf_l'][2], b.J['spine_03'][2]


def smock(b):
    """Girl of six: linen blouse, a woollen pinafore to the shins over loose trousers, ankle boots, a fringed shawl with a crystal pin, ribbons in the braids."""
    hip, knee, chest = lines(b); breeches(b, 'denim', 1.56, under=True); shoes(b, 1.48); b.cuff = 1.99; top(b, 'linen', .013, 1.99, hip - .02, .0145, frames=26, neck=.022, wide=.018, foldamp=.006); b.cuff = None; wrists(b, 'linen', 'scarf', 1.88)
    b.calm = hip + .13; sk = b.skirt(hip + .20, knee - .13, .024, .125, 10, .018, 3); V, F = top(b, 'cloth', .021, .0, knee - .12, .015, sk, .0, vneck=(chest + .045, .080), frames=34, stiff=12, bend=.7, gap=.007, waistpin=hip + .13); b.calm = None; b.share('cloth', 1.15); b.still['cloth'] = .3; sew(b, 'cloth', 'cloth2', [((0, 0, knee - .060), UP)]); sew(b, 'cloth', 'cloth2', [((0, 0, hip + .152), UP), ((0, 0, hip + .115), -UP)])
    buttons(b, V, F, 'metal', .0, hip + .19, chest + .01, 3, .008); square(b, 'cloth', 'cloth2', .078, hip - .015, .034, .040); shawl(b, 'scarf', .190, .11); p, n = b.on(0., chest + .085); pendant(b, p + n * .012, n, .014, neck=(.026, 1.525))
    b.lay()
    for p, d, g in b.ends: bow(b, 'scarf', p, d, .017, 'spine_03' if p[2] < 1.5 else 'Head')


def tunic(b):
    """Boy of six: a belted tunic with a yoke over loose trousers, cuffed boots, a neck scarf and a felt cap."""
    hip, knee, chest = lines(b); breeches(b, 'denim', 1.40, under=True); shoes(b, 1.32); top(b, 'linen', .008, .3, hip + .12, .015, frames=0, neck=.022)
    b.calm = hip + .07; sk = b.skirt(hip + .15, knee + .17, .022, .060, 8, .014, 5); top(b, 'cloth', .018, 1.98, knee + .18, .0145, sk, .010, vneck=(chest + .075, .036), frames=32, stiff=16, bend=1., gap=.007, wide=.014, waistpin=hip + .07); b.calm = None; b.share('cloth', 1.15); sew(b, 'cloth', 'cloth2', [((0, 0, b.J['upperarm_l'][2] - .060), -UP)], lambda C: C[:, 2] > 1.3); wrists(b, 'cloth', 'cloth2', 1.84); sew(b, 'cloth', 'cloth2', [((0, 0, knee + .225), UP)], lambda C: C[:, 2] < hip)
    square(b, 'denim', 'coat', b.J['calf_l'][0] + .004, knee + .010, .036, .040, 6.); B = belt(b, 'leather', 'metal', hip + .07, .036, bags=((1.15, (.062, .074, .034)), (-1.35, (.050, .060, .030)))); b.J['neck_01'][2] -= .012; scarf(b, 'scarf', 2, .023, 0); tail(b, .008, .074, .17); i, p, out, side = at_belt(*B, .55); pendant(b, p + out * .010 - UP * .055, out, .013, bone='pelvis')
    wardrobe.LINES['cap'] = (47, 49, 66, 84, 98, 103); V, F = shell(b, 'coat', 'cap', .010, taper=False, hemmed=True, high=.012, back=.006); c, zt = b.skullat; R, G, _, _ = ring(b, [tree((V, F))], c + np.array([0, .018, .044]), unit(np.array([0, .53, 1.])), .036, .009, n=56, reach=.3); b.wear(R, G, 'coat', layer=False, hemmed=False, own='Head'); fix(b, stud(c + UP * (zt - c[2] + .024), UP, .011), 'cloth2', 'Head')


def apron(b):
    """Girl of eleven: shirt, a knee-long dress with an apron over trousers, tall boots, a wide sash with a pouch and a crystal charm, a small shawl."""
    hip, knee, chest = lines(b); breeches(b, 'denim', 1.30, loose=.016, under=True); shoes(b, 1.22, (1.50, 1.93)); b.cuff = 1.99; top(b, 'linen', .012, 1.99, hip - .02, .0145, frames=26, neck=.024, wide=.016, foldamp=.006); b.cuff = None; wrists(b, 'linen', 'cloth2', 1.87)
    b.calm = hip + .11; sk = b.skirt(hip + .18, knee + .03, .022, .110, 11, .018, 7); top(b, 'cloth', .018, .50, knee + .04, .015, sk, .0, vneck=(chest + .030, .072), frames=34, stiff=13, bend=.8, gap=.007, waistpin=hip + .11); b.calm = None; b.share('cloth', 1.15); sew(b, 'cloth', 'cloth2', [((0, 0, knee + .090), UP)]); panel(b, 'cloth2', -.105, .105, hip + .082, knee + .125, .010, nx=14, flare=.28, ripple=.004)
    B = girdle(b, hip + .105, .03); sash(b, 'scarf', hip + .122, .080, 0); panel(b, 'scarf', .040, .106, hip + .120, hip - .140, .020, ripple=.003, nx=6, flare=.3)
    m, st = pouch(*B, at_belt(*B, 1.40)[0], -.030, UP, (.066, .080, .036)); fix(b, m, 'leather'); fix(b, st, 'metal'); i, p, out, side = at_belt(*B, -.95); pendant(b, p + out * .012 - UP * .085, out, .016, bone='pelvis', cord=5.0); shawl(b, 'scarf', .145, .13, .028, 7)
    for p, d, g in b.ends: bow(b, 'scarf', p, d, .020)


def vest(b):
    """Boy of eleven: shirt, buttoned vest, mended trousers, laced boots, a neck cloth and a satchel."""
    hip, knee, chest = lines(b); breeches(b, 'denim', 1.30, loose=.018); shoes(b, 1.22); b.cuff = 1.99; top(b, 'linen', .014, 1.99, hip - .06, .0145, frames=26, neck=.018, wide=.016, foldamp=.006); b.cuff = None; wrists(b, 'linen', 'vest', 1.87); square(b, 'denim', 'vest', b.J['calf_l'][0] + .004, knee + .012, .038, .044, 5.)
    V, F = top(b, 'vest', .022, .03, hip - .045, .0135, vneck=(chest + .0, .070), frames=20, gap=.008, foldamp=0); b.still['vest'] = .25; sew(b, 'vest', 'leather', [((0, 0, hip - .018), UP)]); buttons(b, V, F, 'metal', .016, hip + .09, chest - .03, 4, .008); B = belt(b, 'leather2', 'metal', hip + .055, .036, bags=((1.0, (.060, .072, .034)),)); satchel(b, B, -1.75, 'leather', 'leather2', 'metal', (.150, .125, .050), -.080); wardrobe.baldric(b, 'leather2', 'metal', 1, .030); laces(b); scarf(b, 'scarf', 1, .024, 0); tail(b, .008, .070, .15)
    i, p, out, side = at_belt(*B, .45); pendant(b, p + out * .010 - UP * .055, out, .014, bone='pelvis')


def coat(b):
    """Luma, about nine: a dark blue travel coat to the knee with leather edges, open over a warm red tunic, the blue neck cloth of her father, trousers,
    laced boots, a teal crystal on a cord. Nothing of metal: the buckle and the toggles are horn."""
    hip, knee, chest = lines(b); breeches(b, 'denim', 1.30, loose=.014, under=True); shoes(b, 1.22, ())
    # the tunic ends inside the coat: no sleeves and no shoulders, so nothing can come through when an arm swings
    b.sleeve = lambda q: Kid.sleeve(b, q) + [((sx * .090, 0, 0), (sx, 0, 0), lambda C, sx=sx: (C[:, 0] * sx > .05) & (C[:, 2] > chest - .07)) for sx in (1, -1)]
    b.calm = hip + .07; sk = b.skirt(hip + .15, knee + .17, .016, .040, 8, .010, 5); top(b, 'cloth', .012, .0, knee + .18, .0145, sk, .034, frames=30, stiff=16, bend=1., gap=.006, waistpin=hip + .07); b.calm = None; b.still['cloth'] = .3; b.share('cloth', .85); del b.sleeve; sew(b, 'cloth', 'cloth2', [((0, 0, knee + .220), UP)], lambda C: C[:, 2] < hip); old = {k: len(v) for k, v in b.out.items()}; belt(b, 'leather', 'leather2', hip + .075, .034, bags=())
    for slot in ('leather', 'leather2'):  # only the front of the belt: the rest lies under the coat and would come through when she sits
        for i in range(old.get(slot, 0), len(b.out[slot])): Q, F, h, *more = b.out[slot][i]; C = Q[F].mean(1); u, j = np.unique(F[(np.abs(C[:, 0]) < .100) & (C[:, 1] < b.cy)], return_inverse=True); b.out[slot][i] = (Q[u], j.reshape(-1, F.shape[1]), h[u], *more)
    b.even, b.cuff, b.supple = hip + .06, 1.98, 14; hem = knee + .04; zn = b.J['neck_01'][2]; sk = b.skirt(hip + .16, knee + .03, .026, .085, 9, .014, 3); V, F = top(b, 'coat', .021, 1.98, hem, .0145, sk, .016, front=(.044, .110), vent=hip - .10, frames=34, stiff=19, bend=1.4, gap=.009, wide=.014, waistpin=hip + .06); b.even = b.cuff = b.supple = None; b.share('coat', 1.45); wrists(b, 'coat', 'cloth2', 1.86)
    for sx in (1, -1):  # leather along both edges, where the finished cloth really ends, and three toggles on her left
        side = V[(V[:, 1] < b.cy) & (V[:, 0] * sx > -.01)]; zs = np.linspace(hem + .03, zn - .10, 12); k0, k1 = np.polyfit(zs, [(side[np.abs(side[:, 2] - z) < .012, 0] * sx).min() for z in zs], 1); print('   EDGE %.3f at the hem, %.3f at the neck' % (k0 * hem + k1, k0 * zn + k1))
        sew(b, 'coat', 'leather', [((sx * (k0 * hem + k1 + .013), 0, hem), unit(np.array([sx, 0, -k0])))], lambda C, sx=sx: (C[:, 1] < b.cy) & (C[:, 0] * sx > -.01))
        for z in np.linspace(hip + .10, chest - .01, 3) if sx > 0 else (): buttons(b, V, F, 'leather2', k0 * z + k1 + .026, z, z, 1, .010)
    laces(b); scarf(b, 'scarf', 2, .023, 0)
    for piece in b.out['scarf'][-2:]: b.shares[id(piece[0])] = 1.8
    z = b.J['neck_01'][2] - .014; panel(b, 'scarf', .030, .088, z, z - .215, .016, ripple=.005, nx=8, flare=.30); b.share('scarf', 2.4); p, n = b.on(-.012, chest + .055); pendant(b, p + n * .012, n, .015, neck=(.030, 1.510), metal='leather2')


OUTFITS = dict(wren=smock, tam=tunic, isa=apron, bram=vest, luma=coat)
