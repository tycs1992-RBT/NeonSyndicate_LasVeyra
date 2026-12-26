"""clean_one.py <folder with one_*.bytes> <folder with poses_*.bin> <folder for the result or -> [name ...]

Tidies the five merged bodies after the sculpt: skin that still hangs between two limbs is cut away (a triangle that is drawn out
like a cord as soon as an arm is lifted), and loose plates that float beside the body are laid onto it or taken away. Reads and
writes LKB1 as Core/Look/LookBeast.cs does. Needs only numpy; no Blender.
"""
import os, struct, sys, zlib
import numpy as np

HIDE, BELLY, CRYSTAL, GLOW, CLAW, ACCENT, MEMBRANE, MOUTH = range(8)
ROW = np.dtype([('p', '<f4', 3), ('n', 'i1', 3), ('tint', 'i1'), ('uv', '<u2', 2), ('slot', 'u1'), ('kind', 'u1'), ('ao', 'u1'), ('cu', 'u1'), ('b', 'u1', 4), ('w', 'u1', 4)])


def read(path):
    b = zlib.decompress(open(path, 'rb').read(), -15); assert b[:4] == b'LKB1'; o = 4; unit, bones = struct.unpack_from('<fi', b, o); o += 8; names = []; at = []
    for _ in range(bones):
        l, = struct.unpack_from('<i', b, o); o += 4; names.append(b[o:o + l].decode()); o += l; at.append(struct.unpack_from('<3f', b, o)); o += 12
    head = o; extra, n, t = struct.unpack_from('<3i', b, o); o += 12
    v = np.frombuffer(b, ROW, n, o).copy(); o += n * ROW.itemsize; T = np.frombuffer(b, '<u4', t * 3, o).reshape(t, 3).astype(np.int64).copy(); o += t * 12
    assert o == len(b), (o, len(b)); return dict(head=b[:head], extra=extra, names=names, at=np.array(at), v=v, T=T, unit=unit)


def write(path, d):
    used = np.zeros(len(d['v']), bool); used[d['T'].ravel()] = True; new = np.cumsum(used) - 1; v = d['v'][used]; T = new[d['T']]
    z = zlib.compressobj(9, zlib.DEFLATED, -15); b = z.compress(d['head'] + struct.pack('<3i', d['extra'], len(v), len(T)) + v.tobytes() + T.astype('<u4').tobytes()) + z.flush()
    with open(path, 'wb') as f: f.write(b)
    return len(v), len(T)


def poses(path):
    b = open(path, 'rb').read(); n, nb = struct.unpack_from('<2i', b, 0); o = 8; d = {}
    for _ in range(n):
        l, = struct.unpack_from('<i', b, o); o += 4; nm = b[o:o + l].decode(); o += l; d[nm] = np.frombuffer(b, '<f4', nb * 12, o).reshape(nb, 3, 4).astype(float); o += nb * 48
    return d


def bend(v, M):
    w = v['w'].astype(float); w /= np.maximum(w.sum(1, keepdims=True), 1e-6); P = v['p'].astype(float); out = np.zeros_like(P)
    for j in range(4): R = M[v['b'][:, j]]; out += w[:, j, None] * (np.einsum('nij,nj->ni', R[:, :, :3], P) + R[:, :, 3])
    return out


def edges(P, T): return np.stack([np.linalg.norm(P[T[:, i]] - P[T[:, (i + 1) % 3]], axis=1) for i in range(3)], 1)


def parts(d):
    """which piece every corner belongs to: corners at the same place are one"""
    P = np.round(d['v']['p'], 4); _, same = np.unique(P, axis=0, return_inverse=True); same = same.ravel(); up = np.arange(same.max() + 1)

    def find(a):
        while up[a] != a: up[a] = up[up[a]]; a = up[a]
        return a
    for a, b, c in same[d['T']]:
        ra, rb, rc = find(a), find(b), find(c); r = min(ra, rb, rc); up[ra] = up[rb] = up[rc] = r
    root = np.array([find(a) for a in range(len(up))]); return root[same]


def group(names):
    """0 trunk and legs, 1 left arm, 2 right arm, 3 left wing, 4 right wing, 5 tail"""
    g = np.zeros(len(names), int)
    for i, n in enumerate(names):
        if n.startswith('Wing'): g[i] = 3 if n.startswith('WingL') else 4
        elif n.startswith('Tail'): g[i] = 5
        elif any(k in n for k in ('LowerArm', 'Forearm', 'Hand', 'Thumb', 'Index', 'Middle', 'Ring', 'Pinky', 'Little', 'Finger')): g[i] = 1 if n.endswith(('L', '.L')) or 'Left' in n else 2
    return g


def look(d, M):
    v, T = d['v'], d['T']; rest = edges(v['p'].astype(float), T).max(1); wing = (v['slot'][T] == MEMBRANE).all(1); worst = np.zeros(len(T)); longest = np.zeros(len(T))
    for nm, m in M.items():
        e = edges(bend(v, m), T); worst = np.maximum(worst, (e / np.maximum(edges(v['p'].astype(float), T), 1e-3)).max(1)); longest = np.maximum(longest, e.max(1))
    return rest, longest, worst, wing


def other_side(names):
    """the bone of the other side for every bone (itself for one in the middle)"""
    at = {n: i for i, n in enumerate(names)}; s = np.arange(len(names))
    for i, n in enumerate(names):
        q = n[:-2] + ('.R' if n.endswith('.L') else '.L') if n.endswith(('.L', '.R')) else n
        s[i] = at.get(q, i)
    return s


def right_legs(d):
    """a loose piece that hangs on a bone of the other side is given to the bone of its own side; how many"""
    v = d['v']; pc = parts(d); names = d['names']; swap = other_side(names); vb = v['b'][np.arange(len(v)), v['w'].argmax(1)]; n = 0
    side = np.array([-1 if q.endswith('.L') else 1 if q.endswith('.R') else 0 for q in names]); wrong = side[vb] * v['p'][:, 0] < -.04
    for r in np.unique(pc[wrong]):
        c = np.where(pc == r)[0]
        if len(c) > 400 or wrong[c].mean() < .9: continue
        v['b'][c] = swap[v['b'][c]]; n += 1
    return n


def lay(d, tell=False):
    """a flat plate of hips, thighs or shins that stands off the body like a blade is laid onto the skin under it; how many"""
    v = d['v']; names = d['names']; pc = parts(d); ids, inv, cnt = np.unique(pc, return_inverse=True, return_counts=True); vb = v['b'][np.arange(len(v)), v['w'].argmax(1)]; P = v['p'].astype(float); N = v['n'].astype(float); N /= np.maximum(np.linalg.norm(N, axis=1, keepdims=True), 1e-6)
    lower = np.array([n.split('.')[0] in ('Hips', 'Spine', 'Thigh', 'Shin') for n in names]); legs = np.array([n.split('.')[0] in ('Hips', 'Thigh', 'Shin') for n in names]); skin = (cnt[inv] > 700) & lower[vb]; SP, SN, SB = P[skin], N[skin], vb[skin]; side = np.array([-1 if q.endswith('.L') else 1 if q.endswith('.R') else 0 for q in names]); done = 0
    for r in np.where((cnt >= 12) & (cnt < 160))[0]:
        c = np.where(inv == r)[0]
        if not legs[vb[c]].all() or v['slot'][c[0]] not in (HIDE, CRYSTAL, ACCENT): continue
        Q = P[c]; m = Q.mean(0); e, ax = np.linalg.eigh(np.cov((Q - m).T)); size = 2 * np.sqrt(np.maximum(e, 0))
        if size[2] < .05 or size[0] > .45 * size[1]: continue
        thin = ax[:, 0]; own = np.bincount(vb[c]).argmax(); s = np.sign(m[0]) or 1
        near = np.linalg.norm(SP - m, axis=1); hit = near.argmin(); out = SN[np.linalg.norm(SP - SP[hit], axis=1) < .05].mean(0); out /= max(np.linalg.norm(out), 1e-6)
        if thin @ out < 0: thin = -thin
        tilt = np.degrees(np.arccos(np.clip(thin @ out, -1, 1))); gap = near[hit]
        if tell: print('   plate', names[own], 'corners', len(c), 'at', m.round(2), 'size', size.round(3), 'tilt %.0f' % tilt, 'gap %.3f' % gap)
        if tilt < 55 and gap < .06: continue
        down = np.array([0., -1., 0.]); u0 = down - thin * (down @ thin); u1 = down - out * (down @ out)
        if np.linalg.norm(u0) < .15 or np.linalg.norm(u1) < .15: continue
        u0 /= np.linalg.norm(u0); u1 /= np.linalg.norm(u1); A0 = np.stack([thin, u0, np.cross(thin, u0)], 1); A1 = np.stack([out, u1, np.cross(out, u1)], 1); R = A1 @ A0.T; half = np.abs((Q - m) @ thin).max()
        v['p'][c] = ((Q - m) @ R.T + SP[hit] + out * (half * .5 + .004)).astype(np.float32); n2 = N[c] @ R.T; v['n'][c] = np.clip(np.round(n2 * 127), -127, 127).astype(np.int8); w = v[np.where(skin)[0][hit]]; v['b'][c] = w['b']; v['w'][c] = w['w']; done += 1
    return done


def cut(d, M):
    """takes the cords away and closes the holes they leave; how many cords, holes, caps, rim left open"""
    rest, longest, worst, wing = look(d, M); bad = ~wing & (longest > .09) & (worst > 2.4)
    return close(d, bad)


def close(d, bad):
    """takes these triangles away and closes the holes with a fan"""
    v, T = d['v'], d['T']
    if not bad.any(): return 0, 0, 0, 0
    _, same = np.unique(np.round(v['p'], 4), axis=0, return_inverse=True); same = same.ravel(); keep = T[~bad]; gone = T[bad]
    def sides(F): return [(int(same[a]), int(same[b]), int(a), int(b)) for f in F for a, b in ((f[0], f[1]), (f[1], f[2]), (f[2], f[0]))]
    have = {(a, b) for a, b, _, _ in sides(keep)}; rim = {}; open_ = 0
    for a, b, i, j in sides(gone):
        # the rim of the hole: this side of a triangle that went still has its neighbour
        if (b, a) in have and (a, b) not in have: rim.setdefault(a, []).append((b, i, j))
    # walk along the rim; whenever the walk comes back to a corner it has passed, that round is one hole
    loops = []
    while rim:
        s = next(iter(rim)); path, steps = [s], []
        while True:
            a = path[-1]
            if a not in rim:
                open_ += len(steps); break
            q = rim[a].pop()
            if not rim[a]: del rim[a]
            steps.append(q)
            if q[0] in path:
                k = path.index(q[0]); loops.append(steps[k:]); path = path[:k + 1]; steps = steps[:k]
                if len(path) == 1 and path[0] not in rim: break
            else: path.append(q[0])
    rows, tris, holes = [], [], 0
    for loop in loops:
        if len(loop) < 3: continue
        c = np.array([q[1] for q in loop]); holes += 1; row = v[c[0]].copy(); row['p'] = v['p'][c].mean(0); nm = v['n'][c].astype(float).mean(0); row['n'] = np.clip(nm / max(np.linalg.norm(nm), 1e-6) * 127, -127, 127).astype(np.int8)
        full = np.zeros(len(d['names']))
        for q in range(4): np.add.at(full, v['b'][c, q], v['w'][c, q].astype(float))
        top = np.argsort(-full)[:4]; w = full[top] / max(full[top].sum(), 1e-6) * 255; row['b'] = top; row['w'] = np.round(w).astype(np.uint8); mid = len(v) + len(rows); rows.append(row)
        for b, i, j in loop: tris.append((i, j, mid))
    if rows: d['v'] = np.concatenate([v, np.array(rows, dtype=ROW)]); keep = np.concatenate([keep, np.array(tris)])
    d['T'] = keep; return int(bad.sum()), holes, len(tris), open_


def flaps(d):
    """skin of the hanging hand that was given to the hip and stays there when the arm goes up: a triangle with real skin close under it"""
    v, T = d['v'], d['T']; names = d['names']; pc = parts(d); ids, inv, cnt = np.unique(pc, return_inverse=True, return_counts=True); vb = v['b'][np.arange(len(v)), v['w'].argmax(1)]; P = v['p'].astype(float)
    low = np.array([n.split('.')[0] in ('Hips', 'Thigh', 'Spine') for n in names]); skin = (cnt[inv] > 700) & low[vb]; F = np.where(skin[T].all(1))[0]; A, B, C = P[T[F, 0]], P[T[F, 1]], P[T[F, 2]]; mid = (A + B + C) / 3; n = np.cross(B - A, C - A); n /= np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-9)
    if ((mid - np.array([0, 0, -.03])) * n * np.array([1, 0, 1])).sum(1).mean() < 0: n = -n
    zone = np.where((mid[:, 1] > .62) & (mid[:, 1] < 1.28) & (np.abs(mid[:, 0]) > .13))[0]; axis = np.stack([np.sign(mid[zone, 0]) * .10, mid[zone, 1], np.full(len(zone), -.03)], 1); D = axis - mid[zone]; D /= np.maximum(np.linalg.norm(D, axis=1, keepdims=True), 1e-9); e1, e2 = B - A, C - A; bad = np.zeros(len(T), bool)
    for k in range(0, len(zone), 200):
        z = zone[k:k + 200]; o = mid[z][:, None]; r = D[k:k + 200][:, None]; h = np.cross(r, e2[None]); a = (e1[None] * h).sum(2); a = np.where(np.abs(a) < 1e-12, 1e-12, a); s = o - A[None]; u = (s * h).sum(2) / a; q = np.cross(s, e1[None]); w = (r * q).sum(2) / a; far = (e2[None] * q).sum(2) / a
        hit = (u > -1e-6) & (w > -1e-6) & (u + w < 1 + 1e-6) & (far > .012) & (far < .10) & ((r * n[None]).sum(2) < -.15); bad[F[z[hit.any(1)]]] = True
    return bad


if __name__ == '__main__':
    src, pos, dst = sys.argv[1:4]; keys = sys.argv[4:] or ['quartz_guide', 'ash_warden', 'storm_skimmer', 'neon_jackal', 'violet_wyvern']
    for k in keys:
        d = read(os.path.join(src, 'one_%s.bytes' % k)); M = poses(os.path.join(pos, 'poses_%s.bin' % k)); swapped = right_legs(d); f = flaps(d); told = [('flaps',) + close(d, f)]; laid = lay(d)
        for _ in range(5):
            told.append(cut(d, M))
            if told[-1][0] == 0: break
        rest, longest, worst, wing = look(d, M); left = int((~wing & (longest > .09) & (worst > 2.4)).sum()); size = '-'
        if dst != '-': n, t = write(os.path.join(dst, 'one_%s.bytes' % k), d); read(os.path.join(dst, 'one_%s.bytes' % k)); size = '%d corners %d triangles %d KB' % (n, t, os.path.getsize(os.path.join(dst, 'one_%s.bytes' % k)) // 1024)
        print(k, 'pieces given to their own side', swapped, '| plates laid flat', laid, '| cords, holes, caps, rim left open', told, '| cords left', left, '|', size)
