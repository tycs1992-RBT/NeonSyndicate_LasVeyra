"""Basalt columns: a field of upright columns grown from a cut up plane (uneven cells that fit without a gap), each as
high as the zone it stands in, with joints, broken heads and cushions for the snow. Only faces one can see are made, and
corners that two columns share never move, so no light shows between them. Used by place_rime.py.
Frame of the places: x across, y up, z goes in; a zone is (x0, x1, z0, z1, foot, top) in metres."""
import math, numpy as np


def comb(g, x0, x1, z0, z1, R, first, jit=.17):
    """points of an uneven honeycomb over the rectangle and two rows more; 'first' is the middle of a row (so a row can
    stand just behind a front face): rows lie 1.5 R apart, points in a row 1.73 R"""
    dx, dz = math.sqrt(3.) * R, 1.5 * R; a = int(math.floor((z0 - first) / dz)) - 2; b = int(math.ceil((z1 - first) / dz)) + 2; P = []
    for k in range(a, b + 1):
        n = int(math.ceil((x1 - x0) / dx)) + 5
        for i in range(n): P.append((x0 + (i - 2 + .5 * (k & 1)) * dx + g.uniform(-jit, jit) * R, first + k * dz + g.uniform(-jit, jit) * R * .8))
    return np.array(P)


def cells(P, want, reach):
    """for every wanted point the corners of its cell (against the clock seen from above, x and z) and who lives over each side"""
    out = {}
    for i in np.nonzero(want)[0]:
        c = P[i]; d = P - c; r2 = (d ** 2).sum(1); near = np.argsort(r2)[1:19]
        poly = [np.array(q, float) for q in ((-reach, -reach), (reach, -reach), (reach, reach), (-reach, reach))]; lab = [-1] * 4
        for j in near:
            s = [float(q @ d[j]) - r2[j] / 2 for q in poly]
            if max(s) <= 1e-9: continue
            np_, nl = [], []; m = len(poly)
            for k in range(m):
                a, b = poly[k], poly[(k + 1) % m]; sa, sb = s[k], s[(k + 1) % m]
                if sa <= 0:
                    np_.append(a); nl.append(lab[k])
                    if sb > 0: np_.append(a + (b - a) * (sa / (sa - sb))); nl.append(int(j))
                elif sb <= 0: np_.append(a + (b - a) * (sa / (sa - sb))); nl.append(lab[k])
            poly, lab = np_, nl
        out[int(i)] = (np.array(poly) + c, lab)
    return out


def spans_of(zones, x, z):
    """the heights that stone fills over a point: the zones there, joined where they meet"""
    S = sorted((q[4], q[5]) for q in zones if q[0] <= x < q[1] and q[2] <= z < q[3]); out = []
    for a, b in S:
        if out and a <= out[-1][1] + .01: out[-1] = (out[-1][0], max(out[-1][1], b))
        else: out.append((a, b))
    return out


def minus(span, others, e):
    """what is left of a span when the neighbour's stone is taken away (a little is kept behind it, so no gap opens)"""
    left = [span]
    for a, b in others:
        a, b = a + e if a > .5 else a - 1., b - e   # both stand on the ground: nothing to see there
        if b <= a: continue
        nxt = []
        for p, q in left:
            if b <= p or a >= q: nxt.append((p, q)); continue
            if a > p: nxt.append((p, a))
            if b < q: nxt.append((b, q))
        left = nxt
    return [(p, q) for p, q in left if q - p > .05]


def grow(p, zones, R, first, drum=2.8, slot='stone', jit=.17, far=False, uneven=lambda g, x, z, a, b, edge: 0., hang=None, hide=None, soft=None, collar=None, lip=.06):
    """the columns of the zones. drum: middle height between two joints; uneven: what is added to a head; hang: how much a
    column that ends in the air is shorter or longer at its foot; hide: faces nobody sees; soft: heads with a round
    cushion; collar: columns that wear ice round their heads. Returns the heads (x, z, height, corners)."""
    g = p.g; zones = list(zones)
    x0, x1, z0, z1 = min(q[0] for q in zones), max(q[1] for q in zones), min(q[2] for q in zones), max(q[3] for q in zones)
    P = comb(g, x0, x1, z0, z1, R, first, jit); S = {}; raw = [spans_of(zones, x, z) for x, z in P]; crest = np.array([s[-1][1] if s else -99. for s in raw])
    for i, (x, z) in enumerate(P):
        if not raw[i]: continue
        t = []; edge = bool((crest[((P - P[i]) ** 2).sum(1) < (2.1 * R) ** 2] < crest[i] - .9).any())   # inside a roof all heads lie level
        for a, b in raw[i]:
            if a > .5 and hang is not None: a += hang(g, x, z, a)
            b += uneven(g, x, z, a, b, edge)
            if b - a > .3: t.append((a, b))
        if t: S[i] = t
    want = np.zeros(len(P), bool); want[list(S)] = True; C = cells(P, want, 4. * R); heads = []
    for i, (poly, lab) in C.items():
        n = len(poly); c = poly.mean(0); rnd = g.random(); V = []; F = []; W = []; FW = []
        seen = []
        for k in range(n):
            other = S.get(lab[k], []); e = []
            for q in S[i]: e += [(a, b) for a, b in minus(q, other, .14) if not any(b <= o[1] + .012 and a >= o[0] for o in other)]
            seen.append(e)
        def shown(k, a, b): return any(q[0] <= a + .01 and q[1] >= b - .01 for q in seen[k % n])
        for (ya, yb) in S[i]:
            # the joints of this column, and how far each drum stands out
            J = [ya]
            if not far:
                y = ya + drum * g.uniform(.35, 1.3)
                while y < yb - .55: J.append(y); y += drum * g.uniform(.6, 1.4)
            J.append(yb); D = g.uniform(-.55, .55, len(J)) * lip; top = len(J) - 2; ct = 0. if far else min(.16, .13 * R + .02); gap = .07
            out = [(q - c) / (np.linalg.norm(q - c) + 1e-9) for q in poly]
            head = [bool(not far and shown(k - 1, yb - .3, yb) and shown(k, yb - .3, yb)) for k in range(n)]                 # the corners of the head that stand free
            free = [[bool(not far and shown(k - 1, J[m], J[m + 1]) and shown(k, J[m], J[m + 1])) for k in range(n)] for m in range(top + 1)]   # and those of every drum
            def off(m, y, full): return D[m] - lip * (1. - min(1., max(0., (y - J[m] - gap * (m > 0)) / max(.1, full - J[m] - gap * (m > 0)))))
            for k in range(n):
                u = (k + 1) % n; v0, v1 = poly[k], poly[u]; t = v1 - v0; L = np.linalg.norm(t)
                if L < 1e-5: continue
                nrm = np.array((t[1], -t[0])) / L; mid = (v0 + v1) / 2
                for (lo, hi) in seen[k]:
                    if hi <= ya or lo >= yb: continue
                    for m in range(top + 1):
                        a, b = max(lo, J[m]), min(hi, J[m + 1])
                        if b - a < .03: continue
                        if hide is not None and hide(mid[0], (a + b) / 2, mid[1], nrm[0], nrm[1]): continue
                        f0, f1 = free[m][k], free[m][u]; flat = not (f0 or f1); full = J[m + 1] - (ct if m == top else 0.); rows = []
                        def row(y, o0, o1): rows.append((y, v0 + out[k] * o0, v1 + out[u] * o1))
                        if flat: row(a, 0., 0.)
                        else: y0 = J[m] + gap if m > 0 and abs(a - J[m]) < 1e-6 else a; row(y0, off(m, y0, full) * f0, off(m, y0, full) * f1)
                        if abs(b - J[m + 1]) > 1e-6: row(b, off(m, b, full) * f0, off(m, b, full) * f1)
                        elif m == top:   # the rim of the head: the very corners the head is laid on
                            if not (flat and not head[k] and not head[u]) and full > rows[0][0] + .02: row(full, D[m] * f0, D[m] * f1)
                            row(yb, (D[m] - ct) * head[k], (D[m] - ct) * head[u])
                        else:            # the joint: up to the very corners the next drum starts from
                            w0, w1 = free[m + 1][k], free[m + 1][u]; row(b, D[m] * f0, D[m] * f1)
                            if not (flat and not w0 and not w1): row(b + gap, (D[m + 1] - lip) * w0, (D[m + 1] - lip) * w1)
                        base = len(V)
                        for y, q0, q1 in rows: V += [(q0[0], y, q0[1]), (q1[0], y, q1[1])]
                        for r in range(len(rows) - 1): F.append((base + 2 * r, base + 2 * r + 1, base + 2 * r + 3, base + 2 * r + 2))
            # the head
            ring = np.array([poly[k] + out[k] * (D[top] - ct) * head[k] for k in range(n)]); heads.append((c[0], c[1], yb, ring, head))
            if hide is None or not hide(c[0], yb, c[1], 0., 0.):
                if far or soft is None or not soft(c[0], c[1], yb):
                    b0 = len(V); V += [(q[0], yb, q[1]) for q in ring]; F += [(b0, b0 + k, b0 + k + 1) for k in range(1, n - 1)]
                else:
                    r2 = c + (ring - c) * .62; h = .085 * R + .03; b0 = len(W); W += [(q[0], yb, q[1]) for q in ring] + [(q[0], yb + h, q[1]) for q in r2] + [(c[0], yb + h * 1.35, c[1])]
                    for k in range(n): u = (k + 1) % n; FW += [(b0 + k, b0 + u, b0 + n + u), (b0 + k, b0 + n + u, b0 + n + k), (b0 + n + k, b0 + n + u, b0 + 2 * n)]
            # the foot of a column that hangs
            if ya > .5 and (hide is None or not hide(c[0], ya, c[1], 0., 0.)):
                b0 = len(V); V += [(q[0], ya, q[1]) for q in (poly[k] + out[k] * off(0, ya, 1e9) * free[0][k] for k in range(n))]; F += [(b0, b0 + k + 1, b0 + k) for k in range(1, n - 1)]
            # ice round the head of a column that carries a ledge
            if collar is not None and collar(c[0], c[1], yb):
                A = []; B = []; deep = g.choice((.24, .34, .5, .8)) * g.uniform(.85, 1.2)
                for k in range(n):
                    if not shown(k, yb - .3, yb): continue
                    v0, v1 = poly[k], poly[(k + 1) % n]; t = v1 - v0; nrm = np.array((t[1], -t[0])) / (np.linalg.norm(t) + 1e-9)
                    def way(vv, fr): return (vv - c) / (np.linalg.norm(vv - c) + 1e-9) if fr else np.array((0., -1.))
                    q0, q1 = way(v0, shown(k - 1, yb - .3, yb)), way(v1, shown(k + 1, yb - .3, yb)); b0 = len(A)
                    for y, o in ((yb - deep, -.02), (yb - deep + .03, .07), (yb - .05, .07), (yb + .035, -.02)):
                        for vv, w in ((v0, q0), (v1, q1)): u = vv + w * o; A.append((u[0], y, u[1]))
                    B += [(b0 + 2 * r, b0 + 2 * r + 1, b0 + 2 * r + 3, b0 + 2 * r + 2) for r in range(3)]
                if A: p.add(A, B, 'crystal', False, rnd=rnd, free=np.full(len(A), .88))
        if F: p.add(V, F, slot, False, rnd=rnd)
        if FW: p.add(W, FW, slot, True, rnd=rnd)
    return heads


def piece(p, x, y, z, r, long, yaw, pitch=90., slot='stone', sides=6):
    """a broken drum that lies in the snow: middle of its foot, radius, length, turn and tilt (0 upright, 90 lying)"""
    g = p.g; a = np.arange(sides) * 2 * math.pi / sides + g.uniform(0, 1.); rr = r * g.uniform(.86, 1.12, sides); c = np.stack([np.cos(a) * rr, np.sin(a) * rr], 1)
    yw, pt = math.radians(yaw), math.radians(pitch); ax = np.array((math.sin(yw) * math.sin(pt), math.cos(pt), math.cos(yw) * math.sin(pt))); s = np.array((math.cos(yw), 0., -math.sin(yw))); u = np.cross(ax, s)
    V = []; ch = min(.1, r * .16)
    for h, k in ((0., .88), (ch, 1.), (long - ch, 1.), (long, .88)): V += [np.array((x, y, z)) + ax * h + (s * q[0] + u * q[1]) * k for q in c]
    F = [(m * sides + i, m * sides + (i + 1) % sides, (m + 1) * sides + (i + 1) % sides, (m + 1) * sides + i) for m in range(3) for i in range(sides)]
    F += [(0, i + 1, i) for i in range(1, sides - 1)] + [(3 * sides, 3 * sides + i, 3 * sides + i + 1) for i in range(1, sides - 1)]
    mid = np.array((x, y, z)) + ax * long / 2; p.add(V, F, slot, False, out=tuple(mid), rnd=g.random())
