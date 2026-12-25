"""Look Revamp children, part 5: what a child's face needs at two metres (used by kidhead.py).

features paints into the skin picture what the soft wash of kidhead.paint leaves out: a dark edge on the upper lid with the
shade of the lashes above it, the fold of the lid, nostrils, a dark line between the lips, an upper lip that turns from the
sky, and the shade under the jaw (without it the neck was lighter than the face and showed as a seam).
crisp sharpens the picture round eyes, nose and mouth only; the cheeks stay soft. All colours are linear light, one row per
pixel of the picture. Original work of this script.
"""
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from faces import step

ON = True


def features(s, P, N, col, tone, face, front, lipm, aoP, head=None, neck=None):
    col = match(s, P, col, head, neck); k = s.k; s.nose(); tip = s.tip; x, z = P[:, 0], P[:, 2]; ax = np.abs(x); fr = (face & front).astype(float); sharp = np.zeros(len(P))
    tree = BVHTree.FromPolygons(s.E[0].tolist(), [list(map(int, q)) for q in s.E[1]])
    for c in s.ec:
        e = (P - c) / k; r = np.sqrt((e[:, 0] / .020) ** 2 + (e[:, 2] / .0135) ** 2 + (np.minimum(e[:, 1], 0) / .03) ** 2 + (np.maximum(e[:, 1], 0) / .012) ** 2)
        d = np.full(len(P), 1.)
        for i in np.flatnonzero((r < 1.7) & (fr > 0)): d[i] = tree.find_nearest(Vector(P[i]))[3]
        line = step(.0022 * k, .0006 * k, d); top = e[:, 2] > -.0010; lash = step(.0052 * k, .0012 * k, d) * top
        col = col * (1 - (line * np.where(top, .76, .20))[:, None]) * (1 + (line * ~top * .10)[:, None] * np.array([1., -.5, -.5]))
        col = col * (1 - (lash * .17)[:, None] * np.array([.9, 1.05, 1.]))
        fold = np.exp(-((r - 1.04) / .075) ** 2) * step(.0035, .0075, e[:, 2]) * step(1.2, .8, np.abs(e[:, 0]) / .020) * fr
        col = col * (1 - (fold * .17)[:, None] * np.array([.85, 1., 1.05])); sharp = np.maximum(sharp, step(1.9, 1.3, r) * fr)
    # nostrils: the deep places under the tip of the nose
    nz = (z - tip[2]) / k; nose = np.exp(-(ax / (.0135 * k)) ** 2) * step(-.016, -.007, nz) * step(.003, -.002, nz) * fr
    col = col * (1 - (nose * .55 * step(.70, .36, aoP))[:, None] * np.array([.80, 1., 1.05]))
    # lips: a dark warm line where they meet, the upper one a shade darker, both a little redder
    lw = np.clip(lipm, 0, 1); box = np.exp(-((ax / (s.lipx + .002)) ** 4 + ((z - s.mouth) / (.0095 * k)) ** 4)) * fr
    seam = np.maximum(np.clip(lw * 1.6, 0, 1) * step(.66, .36, aoP), box * step(.50, .28, aoP)) * fr
    col = col * (1 - seam[:, None] * .78) + (tone * np.array([.30, .13, .12]))[None] * seam[:, None] * .78
    full = step(.3, .9, lw) * fr; col = col * (1 - (full * step(.10, -.40, N[:, 2]) * .15)[:, None]) * (1 + full[:, None] * np.array([0., 0., 0.]))
    # a child's lips: hardly darker and rosier than the skin round them, never painted
    own = step(.05, .6, lw) * fr * .72; col = col * (1 - own[:, None]) + (tone * np.array([.86, .73, .71]))[None] * own[:, None] * (1 - seam[:, None] * .6)
    # under the jaw the sky is hidden: the neck is darker than the face
    under = step(s.chin + .010, s.chin - .012, z) * face; col = col * (1 - (under * .20)[:, None] * np.array([.86, 1., 1.04]))
    s.sharp = np.clip(np.maximum(sharp, np.maximum(box, nose)), 0, 1); return col


def match(s, P, col, head, neck):
    """The neck is a piece of its own in the picture and came out paler than the face: its colour is drawn to the face's
    where the two meet, so no line shows under the jaw."""
    if head is None or neck is None or not neck.any(): return col
    z = P[:, 2]; zq = np.quantile(z[neck], .9); a = head & (z < zq + .012) & (z > zq - .020); b = neck & (z > zq - .016)
    if a.sum() < 50 or b.sum() < 50: print('NECK %s not matched' % s.name); return col
    r = np.clip(np.median(col[a], 0) / np.maximum(np.median(col[b], 0), 1e-4), .6, 1.5); col = col.copy(); col[neck] = col[neck] * r; print('NECK %s colour times %s' % (s.name, np.round(r, 3))); return col


def crisp(L, ok, w, gain=.8):
    """An unsharp mask over the picture, weighted by w (one value per painted pixel)."""
    W = np.zeros(ok.shape); W[ok] = w; m = ok.astype(float)[..., None]; acc = L * m; cn = m.copy()
    for dy, dx in ((0, 1), (0, -1), (1, 0), (-1, 0), (1, 1), (1, -1), (-1, 1), (-1, -1)): acc += np.roll(L * m, (dy, dx), (0, 1)); cn += np.roll(m, (dy, dx), (0, 1))
    blur = np.where(cn > 0, acc / np.maximum(cn, 1), L); return np.where(ok[..., None], np.clip(L + (L - blur) * (gain * W)[..., None], 0, 1), L)
