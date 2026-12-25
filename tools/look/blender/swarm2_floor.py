"""The four breach floors in numpy, with the maths of NeonBreachFloorURP.shader and the pattern of BreachFloorRules.cs."""
import numpy as np


def h2(ix, iy, s):
    v = np.sin(ix * 127.1 + iy * 311.7 + s * 74.7) * 43758.5453
    return v - np.floor(v)


def vnoise(u, v, per, s):
    x, y = u * per, v * per; ix, iy = np.floor(x), np.floor(y); fx, fy = x - ix, y - iy; fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy)
    g = lambda a, b: h2(np.mod(ix + a, per), np.mod(iy + b, per), s)
    return (g(0, 0) * (1 - fx) + g(1, 0) * fx) * (1 - fy) + (g(0, 1) * (1 - fx) + g(1, 1) * fx) * fy


def pattern(size=256, cells=8):
    ax = (np.arange(size) + .5) / size; U, V = np.meshgrid(ax, ax); x, y = U * cells, V * cells; ix, iy = np.floor(x), np.floor(y)
    f1 = np.full(U.shape, 9.); f2 = np.full(U.shape, 9.); rid = np.zeros(U.shape)
    for dy in (-1, 0, 1):
        for dx in (-1, 0, 1):
            cx, cy = ix + dx, iy + dy; wx, wy = np.mod(cx, cells), np.mod(cy, cells)
            d = np.hypot(cx + .15 + .7 * h2(wx, wy, 1.) - x, cy + .15 + .7 * h2(wx, wy, 2.) - y); r = h2(wx, wy, 3.)
            nearer = d < f1; f2 = np.where(nearer, f1, np.minimum(f2, d)); rid = np.where(nearer, r, rid); f1 = np.where(nearer, d, f1)
    n = (vnoise(U, V, 4, 5.) * 2 + vnoise(U, V, 8, 6.)) / 3; m = (vnoise(U, V, 6, 7.) * 2 + vnoise(U, V, 12, 8.)) / 3
    return np.stack([np.clip((f2 - f1) * 2., 0, 1), rid, n, np.clip(1 - np.abs(m - .5) * 9., 0, 1)], 2)


PAT = pattern()


def tex(u, v):
    s = PAT.shape[0]; return PAT[np.mod(np.floor(v * s), s).astype(int), np.mod(np.floor(u * s), s).astype(int)]


def ss(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)


def floor(kind, X, Z, night, view=(0, 0), radius=9.):
    c3 = lambda v: np.array(v)[None, None, :]; g = lambda a: a[:, :, None]
    r = np.hypot(X, Z) / radius; t1 = tex(X / 5., Z / 5.); t2 = tex(X / 1.7 + .37, Z / 1.7 + .37)
    edge = 1 - ss(.55, 1., r + (t1[:, :, 2] - .5) * .5); cell = ss(0., .1, edge - t1[:, :, 1] * .7 + .05)
    if kind == 0:
        seam = 1 - ss(0., .10, t1[:, :, 0]); fine = 1 - ss(0., .08, t2[:, :, 0])
        col = c3((.075, .055, .05)) * g((.75 + .5 * t1[:, :, 1]) * (1 - .45 * fine) * (1 - .7 * seam)); e = c3((1.9, .42, .05)) * g(seam * seam * ss(.35, .6, t2[:, :, 2]) * .85); al = cell * .92
    elif kind == 1:
        burn = np.clip(t1[:, :, 3] * ss(.3, .6, t1[:, :, 2]) + t2[:, :, 3] * .5 * ss(.5, .7, t1[:, :, 2]), 0, 1)
        col = c3((.16, .25, .25)) * g(.85 + .3 * t2[:, :, 2]); col = col + (c3((.015, .02, .02)) - col) * g(burn); e = c3((.2, 1.2, 1.1)) * g(burn ** 4 * .25); al = edge * (.6 + .4 * t2[:, :, 2]) * .9
    elif kind == 2:
        s1 = tex((X + view[0] * .1) / 5., (Z + view[1] * .1) / 5.); slab = ss(.10, .16, s1[:, :, 0]) * ss(0., .1, edge - s1[:, :, 1] * .7 + .05)
        col = c3((.01, .005, .02)) * g(1 - slab) + c3((.085, .07, .12)) * g((.75 + .5 * s1[:, :, 1]) * slab); e = c3((.55, .2, 1.2)) * g((1 - ss(0., .25, t1[:, :, 0])) * .5 * (1 - slab) * cell); al = np.maximum(.55 * edge * cell, slab)
    else:
        pud = ss(.45, .55, t1[:, :, 2] + (t2[:, :, 2] - .5) * .2); frost = ss(.36, .47, t1[:, :, 2]) * (1 - pud); fine = 1 - ss(0., .05, t2[:, :, 0])
        col = c3((.10, .24, .40)) * g(.85 + .3 * t2[:, :, 1]) + c3((.35, .5, .6)) * g(fine * .5 * pud); col = col + (c3((.55, .68, .78)) - col) * g(frost); e = np.zeros(col.shape); al = edge * np.maximum(np.maximum(pud * .9, frost * .7), .18)
    return col, e * (.6 if night else 1.), al
