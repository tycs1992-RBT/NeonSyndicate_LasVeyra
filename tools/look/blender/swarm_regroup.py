"""Joins the many shards of a baked swarm body into a few big pieces (5 to 8), so a body that dies breaks into pieces
one can see instead of a cloud of crumbs. Only the shard number of every corner, the middle of its shard and the random
number of the shard change; places, normals, limbs and triangle counts stay as they are.
Run (plain python with numpy): python swarm_regroup.py <in.bytes> <out.bytes> [pieces, 7]"""
import sys, struct
import numpy as np

REC = np.dtype([('p', '<f4', 3), ('n', '<f4', 3), ('c', 'u1', 4), ('a', '<f4', 4), ('b', '<f4', 4), ('d', '<f4', 4)])


def regroup(src, dst, want=7):
    raw = open(src, 'rb').read(); assert raw[:4] == b'SWM2'; kind, shards, count, _ = struct.unpack_from('<4i', raw, 4); at = 20; levels = []
    for l in range(count):
        n = struct.unpack_from('<i', raw, at)[0]; at += 4; levels.append(np.frombuffer(raw, REC, n, at).copy()); at += n * REC.itemsize
    def tris(L):
        P = L['p'].reshape(-1, 3, 3).astype(float); area = np.linalg.norm(np.cross(P[:, 1] - P[:, 0], P[:, 2] - P[:, 0]), axis=1) / 2
        return P.mean(1), area, L['c'][::3, 3].astype(int)
    C, area, sh = tris(levels[0]); mids = {}; mass = {}
    for L in reversed(levels):
        c2, a2, s2 = tris(L)
        for s in set(s2.tolist()):
            w = a2 * (s2 == s); mids[s] = (c2 * w[:, None]).sum(0) / max(w.sum(), 1e-12); mass[s] = w.sum()
    ids = sorted(mids); X = np.array([mids[s] for s in ids]); Wt = np.array([mass[s] for s in ids]); want = min(want, len(ids))
    cen = [X[int(np.argmax(Wt))]]
    while len(cen) < want: cen.append(X[int(np.argmax(np.min([np.linalg.norm(X - c, axis=1) for c in cen], axis=0)))])
    cen = np.array(cen)
    for it in range(12):
        lab = np.argmin(np.linalg.norm(X[:, None] - cen[None], axis=2), axis=1)
        for g in range(want):
            if (lab == g).any(): cen[g] = (X[lab == g] * Wt[lab == g, None]).sum(0) / Wt[lab == g].sum()
    used = sorted(set(lab.tolist())); to = {s: used.index(int(lab[i])) for i, s in enumerate(ids)}; pieces = len(used)
    new0 = np.array([to[s] for s in sh]); mid = np.zeros((pieces, 3))
    for g in range(pieces):
        w = area * (new0 == g); mid[g] = (C * w[:, None]).sum(0) / max(w.sum(), 1e-12)
    rnd = [((i * 7919 + kind * 104729 + 13) * 2654435761 % 4294967296) / 4294967296. for i in range(pieces)]
    with open(dst, 'wb') as f:
        f.write(b'SWM2'); f.write(struct.pack('<4i', kind, pieces, len(levels), 0))
        for L in levels:
            g = np.array([to[int(s)] for s in L['c'][:, 3]]); L['c'][:, 3] = g; L['a'][:, :3] = mid[g]; L['a'][:, 3] = np.array(rnd)[g]
            f.write(struct.pack('<i', len(L))); f.write(L.tobytes())
    print('%s: kind %d, %d shards joined into %d pieces, triangles %s' % (dst, kind, shards, pieces, [len(L) // 3 for L in levels]))


if __name__ == '__main__': regroup(sys.argv[1], sys.argv[2], int(sys.argv[3]) if len(sys.argv) > 3 else 7)
