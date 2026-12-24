"""The Glacier Titan in ice (Look Revamp): takes the body that beasts.py made (GlacierTitan.bytes) and turns some of its boulders and all of its
grey crystals into clear ice with white veins, as in the glowing crystals it already has. Nothing moves: only the cover of the points changes.
Run with any Python that has numpy: titan_ice.py <GlacierTitan.bytes> <glacier_titan_ice.bytes>"""
import struct, sys, zlib
import numpy as np

STONE, GROWN = 4, 12              # kinds of cover in NeonCharacterURP.shader: weathered stone, a crystal grown from root (0) to tip (1)
ICE, FROST = 13, 1                # natural colours there
POINT = np.dtype([('p', '<f4', 3), ('n', 'i1', 3), ('tint', 'i1'), ('uv', '<u2', 2), ('slot', 'u1'), ('kind', 'u1'), ('shade', 'u1'), ('along', 'u1'), ('b', 'u1', 4), ('w', 'u1', 4)])


def pieces(V, T):
    """A number for every point: the same for all points of one boulder or crystal."""
    _, m = np.unique(np.round(V * 2000).astype(int), axis=0, return_inverse=True); m = m.ravel(); lab = np.arange(m.max() + 1); F = m[T]
    while True:
        q = lab.copy(); a = lab[F].min(1)
        for j in range(3): np.minimum.at(q, F[:, j], a)
        q = q[q]
        if (q == lab).all(): return lab[m]
        lab = q


def icy(c, size):
    """Which boulders are ice (middle and size in metres, x to its left, y up, z forward): forearm guards, knees, shoulder points, the front
    of the shins, one plate of the chest and every second one of the belly."""
    x, y, z = c; a = abs(x)
    if a > .8: return (2.1 < y < 2.4 and (a > 1.05 or z > .10)) or (3.4 < y < 3.55 and z > .05)
    if 1.0 < y < 1.2: return True
    if .55 < y < .8: return z > .03 and a > .3
    if 3.15 < y < 3.4 and z > .15: return x < 0
    if 1.5 < y < 1.75: return z > .08 and x < 0
    return z > .15 and 2.2 < y < 3 and (x > 0) == (2.4 > y or y > 2.7)


def main(source, target):
    d = zlib.decompress(open(source, 'rb').read(), -15); o = 12; assert d[:4] == b'LKB1'
    for _ in range(struct.unpack_from('<i', d, 8)[0]): o += 16 + struct.unpack_from('<i', d, o)[0]
    assert struct.unpack_from('<i', d, o)[0] == 1; nv, nt = struct.unpack_from('<2i', d, o + 4); o += 12
    v = np.frombuffer(d, POINT, nv, o).copy(); T = np.frombuffer(d, '<u4', nt * 3, o + nv * 32).reshape(-1, 3).astype(int); c = pieces(v['p'], T); g = np.random.default_rng(5); n = [0, 0, 0]
    vein = v['uv'][(v['kind'] == GROWN) & (v['uv'][:, 0] > 35000)][0].copy()          # the palette cell of the crystals that carry light
    for q in np.unique(c):
        i = c == q; kind = np.bincount(v['kind'][i]).argmax(); P = v['p'][i]; lo, hi = P.min(0), P.max(0)
        if kind == GROWN and v['uv'][i][0, 0] < 35000: v['uv'][i] = vein; v['tint'][i] = ICE; v['along'][i] = np.round(135 + v['along'][i] * .47); n[0] += 1
        elif kind == STONE and icy((lo + hi) / 2, hi - lo): t = (P[:, 1] - lo[1]) / (hi[1] - lo[1]); v['kind'][i] = GROWN; v['uv'][i] = vein; v['tint'][i] = ICE; v['along'][i] = np.round(178 + 70 * t); v['shade'][i] = np.clip(v['shade'][i] * 1.15, 0, 255); n[1] += 1
        elif kind == STONE and g.random() < .34: v['tint'][i] = FROST; n[2] += 1
    z = zlib.compressobj(9, zlib.DEFLATED, -15); b = z.compress(d[:o] + v.tobytes() + d[o + nv * 32:]) + z.flush(); open(target, 'wb').write(b); print('crystals', n[0], 'ice boulders', n[1], 'frosted boulders', n[2], len(b) // 1024, 'kb', 'vein', vein)


if __name__ == '__main__': main(sys.argv[1], sys.argv[2])
