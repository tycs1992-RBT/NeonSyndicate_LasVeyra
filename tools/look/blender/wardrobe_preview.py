"""Offline pictures of the townspeople's clothes, without the game and without Blender (plain Python, numpy and PIL).

python wardrobe_preview.py <folder with the baked .bytes> <folder with men.body and women.body> <folder with the cloth scans> <out folder>

It reads the baked outfits (LKW3 with the block TELL, wardrobe_trades.py), lets the arms hang, draws them with a small
depth-buffer rasteriser and shades them with a port of the cloth maths of LookCloth.shader (dye, scanned weave, thread by
cloth kind, creases, folds at the joints, patches, grime, seams, fuzz and sheen). The dye and weave tables are read from
LookClothRules.cs, so the pictures cannot drift from the game's tables. It is a check of shape, outline, colour and
pattern scale. It is NOT the game's renderer: light, shadow, fog and grading of the game are not in it.
"""
import os, re, struct, sys
import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
RULES = os.path.join(HERE, '..', '..', '..', 'Assets', 'NeonSyndicate', 'Scripts', 'Runtime', 'Core', 'Look', 'LookClothRules.cs')
FOV, SCREEN = 60.0, 1080
LAYER = {'Leather': 0, 'Denim': 1, 'Linen': 2}
CLOTHS = {'denim': (1, .34, .20, 0, 0), 'linen': (2, .30, .16, 0, 0), 'cloth': (2, .24, .13, 0, 0), 'cloth2': (1, .26, .15, 0, 0), 'coat': (1, .30, .34, 0, 1), 'vest': (1, .20, .24, 0, 0),
          'scarf': (2, .27, .13, 0, 0), 'leather': (0, .44, .40, 0, 1), 'leather2': (0, .36, .44, 0, 1), 'metal': (0, .50, .62, .9, 2), 'steel': (0, .80, .60, .95, 2), 'crystal': (0, 1, .93, 0, 4),
          'hair': (0, 1, .42, 0, 3), 'straw': (2, .28, .30, 0, 0)}
WEAR = dict(worker=.8, trader=.45, artisan=.9, traveler=.7, robe=.3, guard=.25, raider=.9, dress=.6, gown=.1, gardener=.8)


def tables():
    src = open(RULES, encoding='utf-8').read(); out = {}
    for name, body in re.findall(r'ClothDye\[\] (\w+) =\s*\{(.*?)\};', src, re.S): out[name] = [tuple(float(x) for x in m) for m in re.findall(r'new ClothDye\("[^"]*", ([\d.]+)f, ([\d.]+)f, ([\d.]+)f\)', body)]
    for name, r, g, b in re.findall(r'(\w+) = new ClothDye\("[^"]*", ([\d.]+)f, ([\d.]+)f, ([\d.]+)f\)', src): out[name] = (float(r), float(g), float(b))
    return out


T = tables()


def weave(outfit, slot):
    if slot == 'linen': return 1
    if slot == 'denim': return 3
    if slot == 'straw': return 6
    if slot == 'coat': return 3 if outfit == 'traveler' else 2
    if slot == 'vest': return 3 if outfit == 'raider' else 2
    if slot == 'cloth': return 5 if outfit == 'gown' else 1 if outfit == 'dress' else 3 if outfit == 'gardener' else 2
    if slot == 'cloth2': return 2 if outfit == 'dress' else 4
    if slot == 'scarf': return 5 if outfit in ('gown', 'robe', 'guard') else 1 if outfit in ('worker', 'artisan', 'gardener', 'raider') else 2
    return 0


def dye(outfit, slot, seed):
    pick = lambda t, i: np.array(T[t][i % len(T[t])])
    if slot == 'cloth': return pick('Gowns', seed) if outfit == 'gown' else pick('Linens', seed // 5) * .82 if outfit == 'gardener' else pick('Mains', seed)
    if slot == 'cloth2': return pick('Mains', seed + 5 + seed // 12 % 3)
    if slot == 'vest': return pick('Mains', seed + 3)
    if slot == 'scarf': return pick('Brights', seed // 2)
    if slot == 'linen': return pick('Linens', seed)
    if slot == 'denim': return pick('Trousers', seed // 3)
    if slot == 'coat': return pick('Coats', seed // 2)
    if slot == 'leather': return pick('Leathers', seed)
    if slot == 'leather2': return np.array(T['DarkHide'])
    if slot == 'straw': return np.array(T['Straw'])
    if slot == 'metal': return np.array(T['Brass'])
    if slot == 'steel': return np.array(T['Steel'])
    if slot == 'crystal': return np.array(T['Amber']) * .92
    return np.array([.16, .10, .07])


def lin(c): c = np.asarray(c, float); return np.where(c <= .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4)


def dip(c, woven):
    g = c @ np.array([.30, .59, .11]); c = (c + (g - c) * .24) * (1.2 if woven else 1.0); top = c.max()
    return c * (.74 / top) if top > .74 else c


def slots_of(outfit, names, seed):
    """Per slot: linear dye, layer, tile, smooth, metal, kind, and the weave vector (weave, worn, patches, folds)."""
    rows = []
    for s in names:
        layer, tile, smooth, metal, kind = CLOTHS.get(s, CLOTHS['cloth']); w = weave(outfit, s); c = dye(outfit, s, seed)
        if w: layer, tile, smooth, kind = 2, {2: .30, 3: .42, 5: .20}.get(w, .28), {1: .14, 2: .08, 3: .34, 4: .05, 5: .52, 6: .30}[w], 0
        worn = WEAR.get(outfit, .6); fold = 1 if s == 'denim' else 2 if s in ('linen', 'coat', 'vest', 'cloth') else 0
        patch = 0 if (s in ('scarf', 'cloth2') or w in (0, 4, 5, 6)) else min(1, max(0, worn * 1.1 - .1))
        rows.append(dict(c=lin(c if kind in (3, 4) else dip(c, kind < 2)), layer=layer, tile=tile, smooth=smooth, metal=metal, kind=kind, wv=(w, max(.05, worn), patch, fold) if kind < 2 else (0, 0, 0, 0)))
    return rows


# ---------------------------------------------------------------- files

def rstr(d, o): n, = struct.unpack_from('<i', d, o); return d[o + 4:o + 4 + n].decode(), o + 4 + n


def outfit_file(path):
    d = open(path, 'rb').read(); o = 16; bones = []; slots = []
    for lst in (bones, slots):
        n, = struct.unpack_from('<i', d, o); o += 4
        for _ in range(n): s, o = rstr(d, o); lst.append(s)
    n, = struct.unpack_from('<i', d, o); o += 4; levels = []
    vt = np.dtype([('p', '<f4', 3), ('n', 'i1', 4), ('c', 'u1', 4), ('b', 'u1', 4), ('w', 'u1', 4)])
    for _ in range(n):
        nv, nf = struct.unpack_from('<ii', d, o); o += 8
        v = np.frombuffer(d, vt, nv, o); o += nv * 28; f = np.frombuffer(d, '<u2', nf * 3, o).reshape(-1, 3).astype(int); o += nf * 6
        levels.append((v, f))
    kept = {}; n, = struct.unpack_from('<i', d, o); o += 4
    for _ in range(n):
        name, o = rstr(d, o); kind, a, b = struct.unpack_from('<iii', d, o); o += 12
        if kind == 0: kept[name] = (a, np.frombuffer(d, '<u4', b, o).astype(int)); o += b * 4
        else:
            sv = np.frombuffer(d, np.dtype([('p', '<f4', 3), ('n', '<f4', 3), ('uv', '<f4', 2), ('b', 'u1', 4), ('w', 'u1', 4)]), a, o); o += a * 40
            kept[name] = (-1, (sv, np.frombuffer(d, '<u2', b * 3, o).reshape(-1, 3).astype(int))); o += b * 6
    return bones, slots, levels, kept


def body_file(path):
    f = open(path, 'rb'); I = lambda: struct.unpack('<i', f.read(4))[0]; out = []
    def S():
        n = sh = 0
        while True:
            b = f.read(1)[0]; n |= (b & 127) << sh; sh += 7
            if b < 128: return f.read(n).decode()
    for _ in range(I()):
        n = I()
        if n == 0: continue
        p = dict(name=S(), mat=S(), V=np.frombuffer(f.read(n * 12), '<f4').reshape(n, 3).astype(float), N=np.frombuffer(f.read(n * 12), '<f4').reshape(n, 3).astype(float)); f.read(n * 8)
        raw = np.frombuffer(f.read(n * 32), dtype=[('i', '<i4', 4), ('w', '<f4', 4)]); Tr = []
        for s in range(I()): k = I(); Tr.append(np.frombuffer(f.read(k * 4), '<i4').reshape(-1, 3))
        nb = I(); names = []; B = []
        for b in range(nb): names.append(S()); S(); B.append(np.frombuffer(f.read(64), '<f4').reshape(4, 4).T.astype(float))
        p.update(I=raw['i'], W=raw['w'], T=np.concatenate(Tr), bones=names, B=B); out.append(p)
    return out


ARM = ('upperarm', 'lowerarm', 'hand', 'thumb', 'index', 'middle', 'ring', 'pinky')


def hang(P, N, idx, wgt, names, J, angle=72.0):
    """Lets the arms hang: every point turns about its shoulder by its share of arm weight. Returns points, normals and the turn."""
    P = P.copy(); N = N.copy(); turn = np.zeros(len(P))
    for side, sign in (('_l', 1), ('_r', -1)):
        arm = np.array([any(a in n.lower() for a in ARM) and n.lower().endswith(side) for n in names]); sh = J['upperarm' + side]
        w = (arm[idx] * wgt).sum(1) / np.maximum(wgt.sum(1), 1e-6); a = np.radians(angle) * w * (-1 if sh[0] > 0 else 1); c, s = np.cos(a), np.sin(a)
        q = P - sh; P[:, 0] = sh[0] + q[:, 0] * c - q[:, 1] * s; P[:, 1] = sh[1] + q[:, 0] * s + q[:, 1] * c
        nx = N[:, 0] * c - N[:, 1] * s; N[:, 1] = N[:, 0] * s + N[:, 1] * c; N[:, 0] = nx; turn += a
    return P, N, turn


# ---------------------------------------------------------------- noise and scans

_lat = {}


def vnoise(p, cells, seed):
    key = (cells, seed)
    if key not in _lat: _lat[key] = np.random.default_rng(seed * 977 + cells).random((cells, cells, cells)) * 2 - 1
    L = _lat[key]; q = p * cells; i = np.floor(q).astype(int); f = q - i; f = f * f * (3 - 2 * f); i0 = i % cells; i1 = (i + 1) % cells
    x0, y0, z0, x1, y1, z1 = i0[..., 0], i0[..., 1], i0[..., 2], i1[..., 0], i1[..., 1], i1[..., 2]; fx, fy, fz = f[..., 0], f[..., 1], f[..., 2]
    a = L[x0, y0, z0] * (1 - fx) + L[x1, y0, z0] * fx; b = L[x0, y1, z0] * (1 - fx) + L[x1, y1, z0] * fx; c = L[x0, y0, z1] * (1 - fx) + L[x1, y0, z1] * fx; e = L[x0, y1, z1] * (1 - fx) + L[x1, y1, z1] * fx
    return (a * (1 - fy) + b * fy) * (1 - fz) + (c * (1 - fy) + e * fy) * fz


def look_n(p, ch='rgba'):
    """The game's tiling noise picture: r 4 cells and 3 octaves, g 8 and 3, b 4 and 3, a 16 and 2; values about -1 to 1."""
    spec = dict(r=(4, 3, 1), g=(8, 3, 2), b=(4, 3, 3), a=(16, 2, 4)); out = []
    for k in ch:
        cells, octs, seed = spec[k]; v = 0; amp = 1; tot = 0
        for o in range(octs): v = v + amp * vnoise(p, cells << o, seed + o * 10); tot += amp; amp *= .5
        out.append(np.clip(v / tot * 1.9, -1, 1))
    return np.stack(out, -1)


class Scans:
    def __init__(s, folder):
        s.mips = {}
        for name, layer in LAYER.items():
            for kind in 'CN':
                im = Image.open(os.path.join(folder, name + '_' + kind + '.jpg')).convert('RGB'); lv = []
                for size in (1024, 512, 256, 128, 64, 32, 16, 8, 4, 2, 1): lv.append(np.asarray(im.resize((size, size), Image.BOX), float) / 255)
                s.mips[(layer, kind)] = lv
            s.mips[(layer, 'mean')] = lin(s.mips[(layer, 'C')][-1][0, 0])

    def get(s, layer, kind, uv, px_per_tile):
        lv = s.mips[(layer, kind)]; m = int(np.clip(np.round(np.log2(max(px_per_tile * 1024, 1))), 0, len(lv) - 1)); a = lv[m]; n = a.shape[0]
        i = np.floor(uv * n).astype(int) % n; c = a[n - 1 - i[..., 1], i[..., 0]]
        return lin(c) if kind == 'C' else c * 2 - 1


# ---------------------------------------------------------------- drawing

def camera(eye, target, w, h, fov=FOV):
    f = target - eye; f /= np.linalg.norm(f); r = np.cross(f, [0, 1, 0]); r /= np.linalg.norm(r); u = np.cross(r, f); k = (h / 2) / np.tan(np.radians(fov) / 2)
    def project(P): q = P - eye; z = q @ f; return np.stack([w / 2 + (q @ r) / z * k, h / 2 - (q @ u) / z * k, z], 1)
    return project, eye, k


def raster(S, F, w, h, zb, ib, bb, base):
    """Depth buffer over triangles on the screen; writes the triangle number and the weights of its corners."""
    a, b, c = S[F[:, 0]], S[F[:, 1]], S[F[:, 2]]
    lo = np.floor(np.minimum(np.minimum(a, b), c)[:, :2]).astype(int); hi = np.ceil(np.maximum(np.maximum(a, b), c)[:, :2]).astype(int)
    for t in range(len(F)):
        x0, y0 = max(lo[t, 0], 0), max(lo[t, 1], 0); x1, y1 = min(hi[t, 0], w - 1), min(hi[t, 1], h - 1)
        if x0 > x1 or y0 > y1 or min(a[t, 2], b[t, 2], c[t, 2]) < .05: continue
        A, B, C = a[t], b[t], c[t]; den = (B[1] - C[1]) * (A[0] - C[0]) + (C[0] - B[0]) * (A[1] - C[1])
        if abs(den) < 1e-9: continue
        xs = np.arange(x0, x1 + 1) + .5; ys = (np.arange(y0, y1 + 1) + .5)[:, None]
        l0 = ((B[1] - C[1]) * (xs - C[0]) + (C[0] - B[0]) * (ys - C[1])) / den; l1 = ((C[1] - A[1]) * (xs - C[0]) + (A[0] - C[0]) * (ys - C[1])) / den; l2 = 1 - l0 - l1
        z = 1 / (l0 / A[2] + l1 / B[2] + l2 / C[2]); zw = zb[y0:y1 + 1, x0:x1 + 1]; m = (l0 >= 0) & (l1 >= 0) & (l2 >= 0) & (z < zw)
        if not m.any(): continue
        zw[m] = z[m]; ib[y0:y1 + 1, x0:x1 + 1][m] = base + t
        p0, p1 = l0 * z / A[2], l1 * z / B[2]; bw = bb[y0:y1 + 1, x0:x1 + 1]; bw[m, 0] = p0[m]; bw[m, 1] = p1[m]


def sm(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def sat(x): return np.clip(x, 0, 1)
def nrm(v): return v / np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-9)
def crease(p): c = 1 - np.abs(look_n(p, 'r')[..., 0]); return c * c
def gather(a): s = np.sin(a); return np.abs(s), np.cos(a) * np.where(s < 0, -1, 1)
def lum(c): return c @ np.array([.3, .59, .11])


def cloth(p0, n0, ao, cur, hem, own, k, rows, px, joints, scans):
    """The cloth maths of LookCloth.shader for points in the rest pose. Returns colour, rest normal, smoothness, metal, fuzz, sheen, light of its own."""
    n = len(p0); col = np.zeros((n, 3)); r0 = n0.copy(); smooth = np.zeros(n); metal = np.zeros(n); fuzz = np.zeros(n); sheen = np.zeros(n); extra = np.zeros((n, 3))
    big = look_n(p0 * 1.7 + own[:, None] * 3.1); fine = look_n(p0 * 9.0 + own[:, None]); edge = sat((cur - .5) * 2.2); dent = sat((.5 - cur) * 2.2); up = p0[:, 1]
    w = np.abs(n0) ** 5; w /= w.sum(1, keepdims=True); knee, waist, elbow, arm = joints
    for si, row in enumerate(rows):
        m = k == si
        if not m.any(): continue
        P, N, O, B, Fi, W, PX = p0[m], n0[m], own[m], big[m], fine[m], w[m], px[m]; c = np.tile(row['c'], (len(P), 1)); s = np.full(len(P), row['smooth']); kind = row['kind']; R = N.copy(); fz = np.zeros(len(P)); sh = np.zeros(len(P))
        if kind == 3: c = c * (.75 + .3 * Fi[:, :1]); s = s * 0 + .35
        elif kind == 4: extra[m] = c * .3 * (1 - .7)
        elif kind == 2: c = c * (1 + .1 * B[:, :1])
        else:
            wv, worn, patchy, fold = row['wv']; ck = int(wv) if kind == 0 else 0; q = P / row['tile'] + O[:, None] * 7.3; ppt = float(np.median(PX)) / row['tile']; scan = {4: .30, 5: .35, 6: .5}.get(ck, 1.0)
            tex = sum(scans.get(row['layer'], 'C', q[:, ax], ppt) * W[:, i:i + 1] for i, ax in enumerate(([2, 1], [0, 2], [0, 1])))
            tn = [scans.get(row['layer'], 'N', q[:, ax], ppt) for ax in ([2, 1], [0, 2], [0, 1])]; z = np.zeros(len(P))
            bump = np.stack([z, tn[0][:, 1], tn[0][:, 0]], 1) * W[:, :1] + np.stack([tn[1][:, 0], z, tn[1][:, 1]], 1) * W[:, 1:2] + np.stack([tn[2][:, 0], tn[2][:, 1], z], 1) * W[:, 2:]
            R = nrm(N + bump * scan); wl = tex @ np.array([.3, .5, .2]) / max(scans.mips[(row['layer'], 'mean')] @ np.array([.3, .5, .2]), .02)
            c = c * ((1 + (np.clip(wl, .25, 2.2) - 1) * scan) * (1 + .17 * B[:, 0] + .08 * Fi[:, 1]) * (.90 + .20 * O))[:, None]; lum0 = lum(c)
            cp = P * (3.1 if kind == 1 else 1.5 if ck == 5 else 2.9 if ck == 1 else 2.2) + B[:, [1, 2, 0]] * .045 + O[:, None] * 5.3; d = .02; h0 = crease(cp)
            g = np.stack([crease(cp + [d, 0, 0]), crease(cp + [0, d, 0]), crease(cp + [0, 0, d])], 1) - h0[:, None]
            deep = .85 if kind == 1 else {1: 1.35, 3: 1.25, 4: .45, 5: .8, 6: .15}.get(ck, 1.0)
            R = nrm(R - (g - N * (g * N).sum(1, keepdims=True)) * deep); c = c * (1.03 + (.80 - 1.03) * h0 * h0)[:, None]
            U = np.where(W[:, :1] > .5, P[:, [2, 1]], np.where(W[:, 1:2] > .5, P[:, [0, 2]], P[:, [0, 1]])); rubbed = np.zeros(len(P))
            def tilt3(t): return np.where(W[:, :1] > .5, np.stack([t[:, 0] * 0, t[:, 1], t[:, 0]], 1), np.where(W[:, 1:2] > .5, np.stack([t[:, 0], t[:, 0] * 0, t[:, 1]], 1), np.stack([t[:, 0], t[:, 1], t[:, 0] * 0], 1)))
            if fold > .5:
                legs = 1.0 if (fold < 1.5 or fold > 2.5) else 0.0; body = 1.0 if fold > 1.5 else 0.0; turn = B[:, 0] * 3 + O * 4; y = P[:, 1]
                sk = y - knee; gk = np.exp(-sk * sk / .0121) * legs * sat((waist - .10 - y) / .06); sw = y - waist - .04; gw = np.exp(-sw * sw / .0036) * body * (np.abs(P[:, 0]) < .26)
                qe = np.stack([np.abs(P[:, 0]), P[:, 1], P[:, 2]], 1) - elbow; se = qe @ arm; ge = np.exp(-se * se / .0081) * sat((.105 - np.linalg.norm(qe - arm * se[:, None], axis=1)) / .03) * body
                (fkx, fky), (fwx, fwy), (fex, fey) = gather(sk * 88 + turn), gather(sw * 105 + turn * 1.3), gather(se * 92 + turn)
                lean = np.array([0, 1, 0]) * (gk * fky + gw * fwy * .8)[:, None] + np.stack([np.where(P[:, 0] < 0, -arm[0], arm[0]), z + arm[1], z + arm[2]], 1) * (ge * fey)[:, None]
                R = nrm(R - (lean - N * (lean * N).sum(1, keepdims=True)) * (.30 if kind == 1 else .35 if ck == 4 else .55)); c = c * (1 - .24 * (gk * (1 - fkx) + gw * .8 * (1 - fwx) + ge * (1 - fex)))[:, None]
                rubbed = sat(gk * 1.15 + np.exp(-(qe * qe).sum(1) / .0049) * body) * sat(.35 + .9 * Fi[:, 2] + .5 * B[:, 1])
            near = sat((.006 / PX - 2.2) / 1.6)
            if kind == 0:
                UU = U.copy(); thr = np.zeros(len(P))
                if patchy > .01:
                    cell = np.floor(U / .17); f = U / .17 - cell; rnd = look_n(np.concatenate([cell * .137 + O[:, None] * .61, (.31 + O)[:, None]], 1))
                    half = np.stack([.20 + rnd[:, 3] * .10, .16 + rnd[:, 2] * .08], 1); e2 = np.abs(f - .5 - rnd[:, [1, 2]] * .30) - half; inside = -e2.max(1) * .17; there = (rnd[:, 0] >= .80 - .22 * patchy) * near
                    patched = there * sm(0, .0012, inside); way = np.where(e2[:, 0] > e2[:, 1], f[:, 1], f[:, 0]) * .17
                    thr = there * (1 - sm(.0009, .0016, np.abs(inside - .0042))) * ((way / .0062) % 1 >= .42); c = c * (1 - .30 * there * (1 - sm(0, .0022, np.abs(inside))))[:, None]
                    other = lum0[:, None] * np.where(rnd[:, 3:] > 0, [1.42, 1.28, 1.05], [.74, .62, .52]); mixed = c * np.where(rnd[:, 3:] > 0, 1.25, .72); mixed = mixed + (other - mixed) * .55
                    c = c + (mixed - c) * patched[:, None]; UU = np.where(patched[:, None] > .5, np.stack([U[:, 0] + U[:, 1], U[:, 0] - U[:, 1]], 1) * .7071, U)
                    cell2 = np.floor(U / .23 + .37); f2 = (U / .23 + .37 - cell2 - .5) * .23; rnd2 = look_n(np.concatenate([cell2 * .171 + O[:, None] * .43, (.77 + O)[:, None]], 1)); dr = nrm(rnd2[:, [2, 3]] + [.013, .007])
                    al = (f2 * dr).sum(1); ac = f2[:, 0] * -dr[:, 1] + f2[:, 1] * dr[:, 0]; torn = (rnd2[:, 1] >= .82 - .20 * patchy) * (np.abs(al) < .034) * near
                    c = c * (1 - .55 * torn * (1 - sm(.0003, .0011, np.abs(ac))))[:, None]; thr = np.maximum(thr, torn * (np.abs(ac) < .005) * (1 - sm(.0006, .0012, np.abs((al / .0068) % 1 - .5) * .0068)))
                pitch = {1: .0024, 2: .0032, 3: .0030, 5: .0016, 6: .0085}.get(ck, .0026); seen = sat((pitch / PX - 2.2) / 1.6); qq = UU * (6.2831853 / pitch); o = np.sin(qq); tl = np.zeros((len(P), 2)); th = np.full(len(P), .5); lo, hi = .66, 1.22
                if ck == 2:
                    a = qq[:, 0] + qq[:, 1]; th = np.sin(a) * .36 + .5 + .14 * o[:, 0]; tl = np.stack([.30 * np.cos(a), .30 * np.cos(a)], 1); lo, hi = .72, 1.20
                    fleck = look_n(P * 37 + O[:, None], 'a')[:, 0]; c = c * ((1 + .11 * Fi[:, 1]) * (1 + .55 * sat(fleck * 2.4 - .55) * near))[:, None]; fz += 1.3
                elif ck == 4:
                    mat = look_n(P * 23 + O[:, None] * 2)[:, :3]; R = nrm(R + (mat - N * (mat * N).sum(1, keepdims=True)) * (.16 * near)[:, None]); c = c * (1 + .13 * (B[:, 2] + (mat[:, 2] - B[:, 2]) * near) + .07 * Fi[:, 0])[:, None]; seen = seen * 0; fz += 1.5
                elif ck == 5: th = o[:, 1] * .5 + .5; tl = np.stack([z, .12 * np.cos(qq[:, 1])], 1); lo, hi = .90, 1.08; sh += 1
                elif ck == 6:
                    rowi = np.floor(UU[:, 1] / pitch); t2 = np.where((rowi * .5) % 1 < .25, 1.0, -1.0); a = (UU[:, 0] + t2 * UU[:, 1]) * (6.2831853 / (pitch * .62)); th = np.abs(np.sin(a * .5))
                    tl = np.stack([.45 * np.cos(a * .5) * np.where(np.sin(a * .5) < 0, -1, 1), z], 1); lo, hi = .58, 1.20; c = c * (1 + .16 * np.sin(rowi * 12.9898 + np.floor(a / 6.2831853) * 4.1))[:, None]; s = s + .10 * th * seen
                else:
                    over = (np.sin(qq[:, 0] * .5) * np.sin(qq[:, 1] * .5)) >= 0; th = np.where(over, o[:, 1], o[:, 0]) * .5 + .5; tl = np.stack([np.cos(qq[:, 0]) * ~over, np.cos(qq[:, 1]) * over], 1) * (.50 if ck == 3 else .36)
                    slub = (look_n(np.stack([UU[:, 0] * 5, UU[:, 1] * 95, .37 + O], 1), 'r')[:, 0] + look_n(np.stack([UU[:, 0] * 95, UU[:, 1] * 5, .71 + O], 1), 'g')[:, 0]) * near; c = c * (1 + (.17 if ck == 1 else .06) * slub)[:, None]
                    if ck == 3: br = h0 ** 2; c = c * (.80 + .10 * B[:, 1:2]) + (c * 1.5 + .018 - c * (.80 + .10 * B[:, 1:2])) * (br * .70)[:, None]; s = s * 1.25 + (s * .5 - s * 1.25) * br; lo, hi = .60, 1.20
                    else: fz += .30 if ck else 1.1
                c = c * (1 + (lo + (hi - lo) * th - 1) * seen)[:, None]; R = nrm(R + tilt3(tl * seen[:, None]))
                c = c + (lum0[:, None] * [1.75, 1.62, 1.36] + .03 - c) * (thr * near)[:, None]; s = s * .85
            else:
                grain = look_n(P * 61 + O[:, None] * 3)[:, :3]; R = nrm(R + (grain - N * (grain * N).sum(1, keepdims=True)) * (.18 * near)[:, None]); c = c * (1 - .34 * h0 ** 4)[:, None]
                scuff = sat(B[:, 2] * 1.7 - .22) * worn * sat(.5 + Fi[:, 1]); c = c + (lum0[:, None] * [1.55, 1.36, 1.12] + .02 - c) * (scuff * .26)[:, None]; s = s + sat(edge[m] * 1.4) * .20 + rubbed * .16 - scuff * .16 - h0 * h0 * .10
            rub = sat(edge[m] * 1.5) * sat(.45 + .7 * Fi[:, 2]); amt = sat(rub * (.42 if kind == 1 else .30) + rubbed * worn * (.30 if kind == 1 else .42)); c = c + (lum(c)[:, None] * [1.55, 1.48, 1.38] + .012 - c) * amt[:, None]
            care = .50 + .75 * worn; grime = sat(1.05 - hem[m] * 1.25) * sat(.62 + .55 * B[:, 1] + .3 * Fi[:, 0]) + sat(B[:, 2] * 1.5 - .62) * .6; c = c + (c * [.56, .47, .38] - c) * (sat(grime * care) * .62)[:, None]
            seam = np.abs(hem[m] * .05 - .0115); c = c * (1 - .42 * (1 - sm(.0012, .0036, seam)))[:, None]
            dash = ((P @ np.array([1.0, 1.27, .83]) * 165) % 1 >= .42); c = c + (c * 2.1 + .02 - c) * (dash * (1 - sm(.0006, .0014, seam)) * sat(1.6 - PX / .0010))[:, None]
        dust = sat(1 - P[:, 1] / .52) * sat(.42 + .55 * B[:, 2] + .25 * Fi[:, 2]) * (0 if kind in (3, 4) else 1); c = c * ((1 - .32 * dent[m]) * (.5 + .5 * ao[m]))[:, None]; c = c + (np.array([.150, .115, .080]) - c) * (dust * .5)[:, None]
        col[m] = c; r0[m] = R; smooth[m] = s; metal[m] = row['metal']; fuzz[m] = fz; sheen[m] = sh
    return col, r0, smooth, metal, fuzz, sheen, extra


SUN = nrm(np.array([-.55, .62, -.56])); SUNC = np.array([1.0, .93, .82]) * 2.6
def sky(n): t = (n[:, 1:2] * .5 + .5); return (np.array([.30, .27, .24]) * (1 - t) + np.array([.62, .70, .86]) * t) * .95


def light(col, n, v, smooth, metal, fuzz, sheen, extra, ao, sun=SUN):
    ndl = sat(n @ sun); amb = sky(n) * ao[:, None]; h = nrm(sun + v); ndh = sat((n * h).sum(1)); a = np.maximum((1 - smooth) ** 2, .03); spec = ((a * a) / (np.pi * ((ndh * ndh) * (a * a - 1) + 1) ** 2 + 1e-9)) * .04 * ndl
    f0 = .04 + (col - .04) * metal[:, None]; ndv = sat((n * v).sum(1)); out = col * (1 - metal[:, None]) * (SUNC * ndl[:, None] / np.pi * 1.9 + amb) + f0 / .04 * np.minimum(spec, 6)[:, None] * SUNC + f0 * sky(n) * metal[:, None] * 2
    out += (col + .03) * amb * ((1 - ndv) ** 3 * fuzz)[:, None] + col * amb * ((1 - ndv) ** 2 * sheen * .65)[:, None] + extra
    return out


def tone(x): x = np.maximum(x, 0) * .95; y = (x * (2.51 * x + .03)) / (x * (2.43 * x + .59) + .14); y = np.clip(y, 0, 1); return np.where(y <= .0031308, y * 12.92, 1.055 * y ** (1 / 2.4) - .055)


class Person:
    def __init__(s, key, outfit, seed, bytes_dir, bodies, level=0):
        s.key, s.outfit = key, outfit; bones, s.slots, levels, s.kept = outfit_file(os.path.join(bytes_dir, key + '_' + outfit + '.bytes')); s.levels = levels; s.bones = bones
        parts = bodies[key]; ref = max(parts, key=lambda p: len(p['bones'])); s.J = {n: np.linalg.inv(m)[:3, 3] for n, m in zip(ref['bones'], ref['B'])}; s.parts = parts; s.rows = slots_of(outfit, s.slots, seed)
        el = s.J['lowerarm_l'] if s.J['lowerarm_l'][0] > 0 else s.J['lowerarm_r']; sh = s.J['upperarm_l'] if s.J['upperarm_l'][0] > 0 else s.J['upperarm_r']; s.joints = (s.J['calf_l'][1], s.J['pelvis'][1], el, nrm(el - sh))
        s.height = s.J['Head'][1] + .12 if 'Head' in s.J else 1.75

    def draw(s, eye, target, w, h, level=0, ss=2, fov=FOV, skin=True, bg=(.55, .52, .48), sun=SUN):
        W, H = w * ss, h * ss; project, eye, kf = camera(np.asarray(eye, float), np.asarray(target, float), W, H, fov); zb = np.full((H, W), 1e9); ib = np.full((H, W), -1); bb = np.zeros((H, W, 2))
        v, F = s.levels[level]; P0 = v['p'].astype(float); N0 = nrm(v['n'][:, :3].astype(float)); P, N, turn = hang(P0, N0, v['b'].astype(int), v['w'].astype(float), s.bones, s.J)
        raster(project(P), F, W, H, zb, ib, bb, 0); nf = len(F); skins = []
        if skin:
            for p in s.parts:
                if any(x in p['name'] for x in ('_Wool', '_Leather', '_Bronze', '_Steel')) and 'Merged' not in p['name']: continue
                TT = p['T']; whole, keep = s.kept.get(p['name'], (0, None))
                if keep is not None and whole == len(TT): TT = TT[keep]   # the game leaves out the skin the clothes cover
                if len(TT) == 0: continue
                if whole == -1:   # the outfit brings the skin that still shows
                    sv, TT = keep; SP, SN, _ = hang(sv['p'].astype(float), nrm(sv['n'].astype(float)), sv['b'].astype(int), sv['w'].astype(float), s.bones, s.J)
                else: SP, SN, _ = hang(p['V'], nrm(p['N']), p['I'], p['W'], p['bones'], s.J); raster(project(SP), TT, W, H, zb, ib, bb, nf + sum(len(x[2]) for x in skins)); skins.append((SP, SN, TT))
        img = np.tile(np.array(bg) * np.linspace(1.08, .86, H)[:, None, None], (1, W, 1)); hit = ib >= 0; ids = ib[hit]; l0 = bb[hit][:, 0]; l1 = bb[hit][:, 1]; l2 = 1 - l0 - l1; out = np.zeros((len(ids), 3)); depth = zb[hit]
        cm = ids < nf
        if cm.any():
            f = F[ids[cm]]; mix = lambda A: A[f[:, 0]] * l0[cm, None] + A[f[:, 1]] * l1[cm, None] + A[f[:, 2]] * l2[cm, None]
            p0 = mix(P0); n0 = nrm(mix(N0)); nw = nrm(mix(N)); pw = mix(P); C = v['c'].astype(float); cc = mix(C[:, [0, 1, 3]]) / 255; code = C[:, 2][f[:, 0]]; k = np.clip(((code + .5) / 25).astype(int), 0, 9); own = sat((code - k * 25) / 24)
            px = depth[cm] * 2 * np.tan(np.radians(fov) / 2) / h * (SCREEN / SCREEN); tr = mix(turn[:, None])[:, 0]
            col, r0, smooth, metal, fuzz, sheen, extra = cloth(p0, n0, cc[:, 0], cc[:, 1], cc[:, 2], own, k, s.rows, px, s.joints, scans=s.scans)
            dl = r0 - n0; c_, s_ = np.cos(tr), np.sin(tr); dl = np.stack([dl[:, 0] * c_ - dl[:, 1] * s_, dl[:, 0] * s_ + dl[:, 1] * c_, dl[:, 2]], 1); vv = nrm(eye - pw); back = (nw * vv).sum(1) < 0; nw = np.where(back[:, None], -nw, nw); col = np.where(back[:, None], col * .55, col)
            out[cm] = light(col, nrm(nw + dl), vv, smooth, metal, fuzz, sheen, extra, cc[:, 0] * .5 + .5, sun)
        if (~cm).any():
            AP = np.concatenate([x[0] for x in skins]); AN = np.concatenate([x[1] for x in skins]); off = np.cumsum([0] + [len(x[0]) for x in skins]); AF = np.concatenate([x[2] + off[i] for i, x in enumerate(skins)])
            f = AF[ids[~cm] - nf]; mm = ~cm; n = nrm(AN[f[:, 0]] * l0[mm, None] + AN[f[:, 1]] * l1[mm, None] + AN[f[:, 2]] * l2[mm, None]); pw = AP[f[:, 0]] * l0[mm, None] + AP[f[:, 1]] * l1[mm, None] + AP[f[:, 2]] * l2[mm, None]
            sc = np.tile(lin([.60, .44, .35]), (len(n), 1)); one = np.ones(len(n)); out[mm] = light(sc, n, nrm(eye - pw), one * .3, one * 0, one * 0, one * 0, 0, one * .8, sun)
        img[hit] = out; img = tone(img).reshape(h, ss, w, ss, 3).mean((1, 3))
        return img


def save(img, path): Image.fromarray((np.clip(img, 0, 1) * 255 + .5).astype(np.uint8)).save(path); print('PICTURE', path, img.shape[1], 'x', img.shape[0])
def up(img, k): return np.repeat(np.repeat(img, k, 0), k, 1)


def swatches(scans, out):
    """A sheet of cloth samples, each a hanging piece 26 cm wide with soft folds, lit from the side and seen from half a metre."""
    kinds = [('linen', 'worker', 'linen'), ('wool', 'worker', 'coat'), ('waxed canvas', 'worker', 'denim'), ('felt', 'robe', 'cloth2'), ('silk', 'gown', 'cloth'), ('straw', 'gardener', 'straw'), ('leather', 'worker', 'leather'), ('old plain cloth', None, 'cloth')]
    n = 150; gx, gy = np.meshgrid(np.linspace(-.13, .13, n), np.linspace(.87, 1.13, n)); gz = .012 * np.sin(gx * 46) + .006 * np.sin(gx * 91 + gy * 20); P = np.stack([gx.ravel(), gy.ravel(), gz.ravel()], 1)
    dzx = .012 * 46 * np.cos(gx * 46) + .006 * 91 * np.cos(gx * 91 + gy * 20); dzy = .006 * 20 * np.cos(gx * 91 + gy * 20); N = nrm(np.stack([dzx.ravel(), dzy.ravel(), -np.ones(n * n)], 1))
    i = np.arange(n * n).reshape(n, n); F = np.concatenate([np.stack([i[:-1, :-1].ravel(), i[1:, :-1].ravel(), i[:-1, 1:].ravel()], 1), np.stack([i[1:, :-1].ravel(), i[1:, 1:].ravel(), i[:-1, 1:].ravel()], 1)])
    hemv = sat((gy.ravel() - .87) / .05); tiles = []; sun = nrm(np.array([-.86, .30, -.42]))
    for label, outfit, slot in kinds:
        row = slots_of(outfit, [slot], 4)[0] if outfit else dict(c=lin(dip(np.array(T['Mains'][0]), True)), layer=2, tile=.24, smooth=.13, metal=0, kind=0, wv=(0, .6, 0, 0))
        if outfit is None: row['wv'] = (0, .6, 0, 0)
        w = h = 440; ss = 2; W, H = w * ss, h * ss; eye = np.array([0, 1.0, -.5]); project, eye, kf = camera(eye, np.array([0, 1.0, 0.]), W, H, 30.0); zb = np.full((H, W), 1e9); ib = np.full((H, W), -1); bb = np.zeros((H, W, 2)); raster(project(P), F, W, H, zb, ib, bb, 0)
        hit = ib >= 0; f = F[ib[hit]]; l0 = bb[hit][:, 0]; l1 = bb[hit][:, 1]; l2 = 1 - l0 - l1; mix = lambda A: A[f[:, 0]] * l0[:, None] + A[f[:, 1]] * l1[:, None] + A[f[:, 2]] * l2[:, None]
        p0 = mix(P); n0 = nrm(mix(N)); px = zb[hit] * 2 * np.tan(np.radians(30.0) / 2) / h; one = np.ones(len(p0)); cur = .5 + sat(-mix(gz.ravel()[:, None])[:, 0] * 22) * .4
        col, r0, smooth, metal, fuzz, sheen, extra = cloth(p0, n0, one, cur, mix(hemv[:, None])[:, 0], one * .3, np.zeros(len(p0), int), [row], px, (0.0, 0.0, np.array([9., 9, 9]), np.array([1., 0, 0])), scans)
        img = np.full((H, W, 3), .2); img[hit] = light(col, r0, nrm(eye - p0), smooth, metal, fuzz, sheen, extra, one, sun); tiles.append(tone(img).reshape(h, ss, w, ss, 3).mean((1, 3))); print('SWATCH', label)
    save(np.concatenate([np.concatenate(tiles[:4], 1), np.concatenate(tiles[4:], 1)]), os.path.join(out, 'cloth_samples.png'))


def main():
    bytes_dir, body_dir, scan_dir, out = sys.argv[1:5]; what = sys.argv[5:] or ['people', 'samples', 'far']; os.makedirs(out, exist_ok=True); scans = Scans(scan_dir); Person.scans = scans
    bodies = {k: body_file(os.path.join(body_dir, k + '.body')) for k in ('men', 'women')}
    six = [('men', 'artisan', 40), ('women', 'traveler', 77), ('men', 'gardener', 114), ('women', 'dress', 151), ('men', 'robe', 188), ('women', 'worker', 225)]
    if 'samples' in what: swatches(scans, out)
    if 'people' in what:
        for n in range(0, 6, 2):
            rows = []
            for key, outfit, seed in six[n:n + 2]:
                p = Person(key, outfit, seed, bytes_dir, bodies); hh = p.height; chest = p.J['spine_03'][1] if 'spine_03' in p.J else hh * .75
                a = p.draw([.12, chest + .12, -1.2], [0, chest + .02, 0], 620, 720, fov=38.0); d = 2.7; b = p.draw([0, hh * .55, -d], [0, hh * .5, 0], 380, 720, fov=40.0); c = p.draw([-d, hh * .55, 0], [0, hh * .5, 0], 380, 720, fov=40.0)
                rows.append(np.concatenate([a, b, c], 1)); print('PERSON', key, outfit)
            save(np.concatenate(rows), os.path.join(out, 'town_%d_%s_%s.png' % (n // 2 + 1, six[n][1], six[n + 1][1])))
    if 'far' in what:
        for dist in (25.0, 40.0):
            cells = []
            for key, outfit, seed in six:
                p = Person(key, outfit, seed, bytes_dir, bodies); tall = int(round(SCREEN * 2.1 / (2 * dist * np.tan(np.radians(FOV) / 2)))); wide = int(tall * .62); pair = []
                for level in ((0, 1) if dist < 30 else (0, 1, 2)): pair.append(up(p.draw([.25 * dist, .95 + .12 * dist, -dist * .96], [0, .95, 0], wide, tall, level=level, ss=4, fov=np.degrees(2 * np.arctan(1.05 / dist))), 6 if dist < 30 else 8))
                cells.append(np.concatenate(pair, 1)); print('FAR', dist, key, outfit, tall, 'px tall on a 1080 screen')
            save(np.concatenate(cells, 1), os.path.join(out, 'near_thin_%dm.png' % int(dist)))


if __name__ == '__main__': main()
