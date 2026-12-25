"""Look Revamp faces: a proof sheet of heads without the game (a small software painter).

blender -b --factory-startup -P faces_proof.py -- <out.png> <light: sun | shade> <head> [<head> ...]
A head is "<file.bytes>[,<folder of the picture>[,<file.body>]]": face_<key>_<name>.bytes (LKF1) or kids_<name>.bytes (LKK1).

It reads exactly what the game reads (the .bytes of a head and its .jpg), builds the hair ribbons the way Core/Look/LookFaces.cs
does, and paints every pixel with the formulas of LookSkin.shader, LookHair.shader and LookLight (the lit model of URP), written
out again in numpy. The camera stands 1.2 m from the face with the 35 degree lens of view 25, on a 1080 picture: one pixel of the
sheet is one pixel of the game (drawn at twice the size and halved, which stands in for the game's edge smoothing).
Top row from the front, bottom row three quarter. What it cannot show: the shadow map, the pore map (a noise stands in), bloom,
the colour grade of the game. It also counts triangles that face the wrong way, since the game draws one side of the skin only.
"""
import bpy, math, os, struct, sys
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

A = sys.argv[sys.argv.index('--') + 1:]
SS = 2
PXM = 1080 / (2 * 1.2 * math.tan(math.radians(17.5)))     # pixels of the game per metre at 1.2 m
FAR = 1.2
CELL = (.30, .38)                                           # metres a cell shows at the face
HAIRWIDE, ONEHAIR = .022, .0009
unit = lambda a: np.asarray(a, float) / np.maximum(np.linalg.norm(a, axis=-1, keepdims=True), 1e-9)
sat = lambda x: np.clip(x, 0, 1)
frac = lambda x: x - np.floor(x)
lerp = lambda a, b, t: a + (b - a) * t
dot = lambda a, b: (a * b).sum(-1)
K = np.array([.3, .6, .1])
SUN = unit(np.array([-.42, -.50, .76])); SUNC = np.array([1., .95, .86]) * 1.25; UP = np.array([0, 0, 1.])


def smooth(a, b, x): t = sat((x - a) / (b - a)); return t * t * (3 - 2 * t)
def lin(c): c = np.asarray(c, float); return np.where(c <= .04045, c / 12.92, ((np.maximum(c, 0) + .055) / 1.055) ** 2.4)
def srgb(c): c = sat(np.asarray(c, float)); return np.where(c <= .0031308, c * 12.92, 1.055 * np.maximum(c, 1e-9) ** (1 / 2.4) - .055)


def sky(n):
    """The light of the sky and the ground from one direction (stands in for the game's ambient probe at noon)."""
    t = n[..., 2:3]; s, h, g = np.array([.34, .42, .56]), np.array([.46, .47, .48]), np.array([.25, .22, .18]); return np.where(t > 0, h + (s - h) * t, h + (g - h) * -t) * SKYK[0]


def picture(path):
    im = bpy.data.images.load(path); w, h = im.size; a = np.empty(w * h * im.channels, 'f4'); im.pixels.foreach_get(a); a = lin(a.reshape(h, w, im.channels)[..., :3].astype(float)); bpy.data.images.remove(im); return a


def tap(im, uv):
    h, w = im.shape[:2]; x = uv[..., 0] * w - .5; y = uv[..., 1] * h - .5; x0 = np.floor(x).astype(int); y0 = np.floor(y).astype(int); fx = (x - x0)[..., None]; fy = (y - y0)[..., None]
    g = lambda a, b: im[np.clip(b, 0, h - 1), np.clip(a, 0, w - 1)]
    return (g(x0, y0) * (1 - fx) + g(x0 + 1, y0) * fx) * (1 - fy) + (g(x0, y0 + 1) * (1 - fx) + g(x0 + 1, y0 + 1) * fx) * fy


def names(r, o):
    n = struct.unpack_from('<i', r, o)[0]; o += 4; q = []
    for _ in range(n): k = struct.unpack_from('<i', r, o)[0]; q.append(r[o + 4:o + 4 + k].decode()); o += 4 + k
    return q, o


POINT = [('p', '<f4', 3), ('n', 'i1', 4), ('t', 'i1', 4), ('uv', '<f4', 2), ('c', 'u1', 4), ('i', 'u1', 4), ('w', 'u1', 4)]


def adult(path):
    """One head as LookFaces.Read builds it for an outfit that covers nothing: skin, then the ribbons of the strands."""
    r = open(path, 'rb').read(); assert r[:4] == b'LKF1'; tone = np.array(struct.unpack_from('<3f', r, 4)); hair = np.array(struct.unpack_from('<3f', r, 16)); _, o = names(r, 28); _, o = names(r, o); o += 4
    points, triangles, strands, dots = struct.unpack_from('<iiii', r, o); o += 16; a = np.frombuffer(r, POINT, points, o); o += points * 40; T = np.frombuffer(r, '<i4', triangles * 3, o).reshape(-1, 3); o += triangles * 14
    h = np.frombuffer(r, [('s', '<i4'), ('m', '<u2'), ('b', '<u2')], strands, o); o += strands * 8; d = np.frombuffer(r, [('p', '<f4', 3), ('n', 'i1', 4), ('c', 'u1', 4), ('i', 'u1', 4), ('w', 'u1', 4)], dots, o)
    P = [a['p'].astype(float)]; N = [unit(a['n'][:, :3] / 127.)]; TG = [np.concatenate([unit(a['t'][:, :3] / 127.), np.where(a['t'][:, 3:] < 0, -1., 1.)], 1)]; UV = [a['uv'].astype(float)]; C = [a['c'] / 255.]; H = []; at = points
    p, n, roll, c = d['p'].astype(float), unit(d['n'][:, :3] / 127.), d['n'][:, 3] / 127., d['c'].astype(float)
    for s0, m, _ in h:
        if m < 2: continue
        q = p[s0:s0 + m]; i = np.arange(m); dd = unit(q[np.minimum(i + 1, m - 1)] - q[np.maximum(i - 1, 0)]); side = unit(np.cross(dd, n[s0:s0 + m])); up = np.cross(side, dd); turn = roll[s0:s0 + m, None] * .55; half = c[s0:s0 + m, 3:] / 255 * HAIRWIDE * .5
        side = side * np.cos(turn) + up * np.sin(turn); fine = max(1., round(c[s0:s0 + m, 3].max() / 255 * HAIRWIDE / ONEHAIR)); long = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(q, axis=0), axis=1))])
        P.append(np.stack([q - side * half, q + side * half], 1).reshape(-1, 3)); N.append(np.repeat(n[s0:s0 + m], 2, 0)); TG.append(np.repeat(np.concatenate([dd, np.ones((m, 1))], 1), 2, 0)); UV.append(np.repeat(np.stack([np.full(m, fine), long], 1), 2, 0))
        C.append(np.concatenate([np.repeat(c[s0:s0 + m, :3] / 255, 2, 0), np.tile([0., 1.], m)[:, None]], 1))
        k = at + np.arange(1, m) * 2; H.append(np.stack([k - 2, k, k - 1], 1)); H.append(np.stack([k - 1, k, k + 1], 1)); at += 2 * m
    key = os.path.basename(path).split('_')[1]; M = np.array([[1., 0, 0], [0, 0, 1], [0, 1, 0]]) if key in ('men', 'women') else np.diag([-1., 1, 1])
    P, N, TG, UV, C = (np.concatenate(x) for x in (P, N, TG, UV, C)); H = np.concatenate(H) if H else np.zeros((0, 3), int)
    return dict(P=P @ M.T, N=N @ M.T, T=np.concatenate([TG[:, :3] @ M.T, TG[:, 3:]], 1), UV=UV, C=C, skin=T, hair=H, cloth=np.zeros((0, 3), int), tint=hair, key=key, name=os.path.basename(path)[5:-6])


def child(path):
    """A child (LKK1) as LookKids.Read builds it: cloth, skin and hair are three lists of triangles on the same points."""
    r = open(path, 'rb').read(); assert r[:4] == b'LKK1'; hair = np.array(struct.unpack_from('<3f', r, 20)); o = 36 + 17 * 12; _, o = names(r, o); o += 4
    points, n0, n1, n2 = struct.unpack_from('<iiii', r, o); o += 16; a = np.frombuffer(r, POINT, points, o); o += points * 40; I = np.frombuffer(r, '<u2', n0 + n1 + n2, o).astype(int)
    M = np.array([[1., 0, 0], [0, 0, -1], [0, 1, 0]]); P = a['p'].astype(float) @ M.T
    return dict(P=P, N=unit(a['n'][:, :3] / 127.) @ M.T, T=np.concatenate([unit(a['t'][:, :3] / 127.) @ M.T, np.where(a['t'][:, 3:] < 0, -1., 1.)], 1), UV=a['uv'].astype(float), C=a['c'] / 255.,
                cloth=I[:n0].reshape(-1, 3), skin=I[n0:n0 + n1].reshape(-1, 3), hair=I[n0 + n1:].reshape(-1, 3), tint=hair, key='kids', name=os.path.basename(path)[5:-6])


def thin(c, uv, fw):
    """LookThin of LookHair.shader: which pixels of a ribbon are hair. fw is fwidth(c.a) in pixels of the game."""
    r, g, a = c[..., 0], c[..., 1], c[..., 3]; ux, uy = uv[..., 0], uv[..., 1]
    phase = (a * ux + frac(g * 37.31) + np.sin(uy * 95. + g * 61.) * .16) * 6.2831853; hair = .5 + .5 * np.sin(phase); ribbon = 1. / np.maximum(fw, 1e-4); wide = ribbon / np.maximum(ux, 1e-4)
    fine = 1 - sat(ux * .2 - 1.); keep = hair - sat(wide * .5 - .6) * (.10 + lerp(.55, .80, fine) * smooth(lerp(.35, .15, fine), 1., r)) * sat(ux - 1.5) >= 0
    locks = np.maximum(1., np.floor(ux / 3.5 + .5)); shift = np.where(locks < 1.5, .5, frac(g * 17.3) + np.sin(uy * 23. + g * 40.) * .10); lock = .5 + .5 * np.cos((a * locks + shift) * 6.2831853)
    own = frac(np.sin(np.floor(a * locks + shift + .5) * 12.9898 + g * 78.233) * 43758.5453); tip = smooth(lerp(.50, .25, fine) - .22 * own, lerp(1., .74, own), r); tip = lerp(tip, np.sqrt(tip), fine) * (1 + .12 * (own >= .35))
    each = ribbon / locks; wide2 = sat(ux * .2 - 1.); root = 1 - smooth(0., .10, r); ends = np.maximum(tip * tip, root * root * wide2) * .96 * sat(each * .5 - .6); keep &= lock + .04 - ends - .13 * sat(each * .25 - 1.) * wide2 >= 0
    wander = .5 + .5 * np.sin(uy * 210. + g * 77.) * np.sin(uy * 57. + g * 31.); return keep & (1. - np.abs(a - .5) * 2. - .24 * wander * wide2 * sat(ribbon * .1 - .5) >= 0), phase


def widen(P, TG, N, UV, C, eye, f):
    """LookWiden of LookHair.shader: fine ribbons are at least a pixel and a quarter wide."""
    to = eye - P; away = np.maximum(np.linalg.norm(to, axis=1), 1e-4); pixel = away / (f / SS); lack = .62 * pixel - UV[:, 0] * .00045; side = np.cross(TG[:, :3], to / away[:, None]); ln = np.linalg.norm(side, axis=1)
    k = (UV[:, 0] <= 3.5) & (lack > 0) & (ln > 1e-3); side = side / np.maximum(ln, 1e-9)[:, None] * np.where(dot(side, np.cross(TG[:, :3], N)) < 0, -1., 1.)[:, None]; out = P.copy(); out[k] += (side * ((C[:, 3] * 2 - 1) * lack)[:, None])[k]; return out


def lit(col, n, smooth_, ao, emission, v, shadow):
    """LookLight: the lit model of URP for one sun and the ambient probe, plus the light the ground throws back."""
    col = sat(col); diffuse = col * .96; pr = 1 - sat(smooth_); rough = np.maximum(pr * pr, .0078); r2 = rough * rough; nv = sat(dot(n, v)); refl = 2 * dot(n, v)[..., None] * n - v
    out = sky(n) * ao[..., None] * diffuse + sky(unit(refl)) * 1.1 * ao[..., None] * (1 / (r2 + 1))[..., None] * lerp(.04, sat(sat(smooth_) + .04), (1 - nv) ** 4)[..., None]
    h = unit(SUN + v); nh = sat(dot(n, h)); lh = sat(dot(SUN, h)); d = nh * nh * (r2 - 1) + 1.00001; spec = r2 / (d * d * np.maximum(.1, lh * lh) * (rough * 4 + 2))
    out = out + (diffuse + .04 * spec[..., None]) * SUNC * (sat(dot(n, SUN)) * shadow)[..., None] + emission
    down = sat(.5 - .5 * n[..., 2]); return out + col * ao[..., None] * BOUNCE[0] * SUNC * SUN[2] * np.array([.36, .31, .24]) * (np.where(down < .12, 0, down) * lerp(.22, 1., shadow))[..., None]


BOUNCE = [.6]
PORE = None


def pores(uv):
    """A stand-in for the pore map (the game uses its leather normal map): small bumps, the same for every head."""
    global PORE
    if PORE is None:
        g = np.random.default_rng(3).random((256, 256)); g = (g + np.roll(g, 1, 0) + np.roll(g, 1, 1) + np.roll(g, (1, 1), (0, 1))) / 4; PORE = np.stack([np.roll(g, -1, 1) - g, np.roll(g, -1, 0) - g], -1) * 1.2
    q = frac(uv) * 256; return PORE[np.clip(q[..., 1].astype(int), 0, 255), np.clip(q[..., 0].astype(int), 0, 255)]


def skin(pic, P, N, TG, UV, C, eye, shadow, flip):
    """Frag of LookSkin.shader with _Face 1, _Tone (1, 1, 1, 1), _Lift 0.92, _Smoothness 0.46, _Pores 17."""
    lift, sm0, rep = .92, .46, 17.
    base = tap(pic, UV); eyeg, shade = C[..., 1], C[..., 0]
    made = (C[..., 3] <= .985) * 1.; form = lerp(1., sat(C[..., 3] / .97), made); lip = smooth(.55, .90, C[..., 2]) * (1 - eyeg) * made; oil = sat(C[..., 2] / .35) * (1 - smooth(.38, .52, C[..., 2])) * made; ball = smooth(.85, 1., eyeg)
    l0 = base @ K; base = lerp(l0[..., None], base, .88) * lerp(lerp(.70, .56, sat((l0 - .30) * 2.4)), .92, eyeg)[..., None]
    el = base @ K; base = base * lerp(1., (lerp(.60, 1., smooth(.04, .50, shade)) * lerp(lerp(1., 1.55, smooth(.008, .03, el)), 1.22, smooth(.06, .16, el)))[..., None] * np.array([1., .95, .91]), ball[..., None])
    n = unit(N); t = unit(TG[..., :3]); b = np.cross(n, t) * TG[..., 3:] * flip; near = sat(1.6 - np.linalg.norm(P - eye, axis=-1) * .22)
    close = sat(1.9 - np.linalg.norm(P - eye, axis=-1) * .9) * (1 - eyeg); fwu = 2.5 * FAR / F0; cell, dot2, furrow = UV * 420., UV * 1100., UV * [1500., 90.]
    seen1 = sat(1.3 - fwu * 420. * .8) * close; seen2 = sat(1.3 - fwu * 1100. * .8) * close; g0, g1, f0 = grain(cell), grain(dot2), grain(furrow)
    lean = np.stack([grain(cell + [.35, 0]) - g0, grain(cell + [0, .35]) - g0], -1) * (.32 * seen1 * (1 - .6 * lip))[..., None]; lean[..., 0] += (grain(furrow + [.4, 0]) - f0) * .45 * lip * seen2
    lines = smooth(.60, .80, grain(UV * [160., 1300.])) * (1 - lip); base = base * ((1 + (g0 - .5) * .15 * seen1 + (g1 - .5) * .12 * seen2) * (1 - .05 * lines * seen2) * (1 - .14 * smooth(.55, .75, f0) * lip * seen2))[..., None]; blotch = grain(UV * 46.) * .6 + grain(UV * 113.) * .4; talk = sat(2.6 - np.linalg.norm(P - eye, axis=-1) * .7) * made * (1 - eyeg) * (1 - lip); base = base * lerp(1., (1 + (blotch - .5) * .13)[..., None] * lerp(np.ones(3), np.array([1.03, .94, .92]), smooth(.50, .20, blotch)[..., None]), talk[..., None])
    pore = pores(UV * rep) * (.38 * near * (1 - eyeg) * (1 - .6 * lip))[..., None] + lean; nt = np.concatenate([pore, np.ones(pore.shape[:-1] + (1,))], -1)
    h = base @ K; hx = tap(pic, UV + [.0012, 0]) @ K; hy = tap(pic, UV + [0, .0012]) @ K; rel = np.clip(np.stack([hx - h, hy - h], -1) / np.maximum(h, .04)[..., None], -.6, .6) * (.8 * near * (1 - eyeg))[..., None]
    nt = unit(np.concatenate([nt[..., :2] - rel, nt[..., 2:]], -1)); nn = unit(t * nt[..., :1] + b * nt[..., 1:2] + n * nt[..., 2:]); v = unit(eye - P); ndv = sat(dot(nn, v))
    lum = base @ K; col = sat(base * lerp(lerp(lift * 1.28, 1., sat(lum * 2.6)), .92, eyeg)[..., None])
    sm = sat(sm0 - .14 - (pore[..., 0] + pore[..., 1]) * .25 + .15 * lip + .22 * oil); sm = lerp(sm, .93, eyeg); ao = np.maximum(shade * lerp(.55, 1., form), .5); ao = lerp(ao, np.maximum(ao, .82), ball)
    nl = dot(unit(lerp(nn, n, .6)), SUN); wrap = sat((nl + .5) / 1.5); bleed = np.maximum(0, wrap * wrap - sat(nl)); through = np.array([.95, .34, .20]) * (.35 + col)
    extra = col * through * SUNC * (bleed * lerp(.45, 1., shadow) * 1.15)[..., None]
    extra = extra + col * through * SUNC * (sat(dot(v, -unit(SUN + n * .35))) ** 5 * (1 - ndv) ** 2 * .8)[..., None]
    extra = extra + col * (sky(UP) * np.array([.62, .56, .48])) * (.34 + .30 * sat(dot(nn, unit(v + [0, 0, -.25]))))[..., None]
    extra = extra + (col * .8 + .03) * sky(nn) * ((1 - ndv) ** 3 * .45)[..., None]
    extra = extra * lerp(.62, 1., form)[..., None]
    extra = extra + col * (SUNC * .10 + sky(UP) * .35) * ((1 - shadow) * sat(SUN[2] * 3 + .2))[..., None]
    across = unit(np.cross(UP, v) + [1e-4, 0, 0]); aim = sat(dot(n, unit(v + UP * .26 + across * .20))); day = SUNC * (.25 + .75 * np.asarray(shadow)[..., None]) * sat(SUN[2] * 4 + .3) + sky(UP) * 1.5
    glint = day * ((aim ** 520 + .025 * aim ** 30) * ball * smooth(.06, .30, shade) * .9)[..., None]; wetlow = smooth(.05, .15, shade) * (1 - smooth(.15, .32, shade)) * smooth(.12, .38, v[..., 2] - n[..., 2]); glint = (glint + day * (.07 * wetlow * ball)[..., None]) * EYEDIM[0]
    BOUNCE[0] = .6; return lit(col, nn, sm, ao, extra * (lerp(1., .35, eyeg) * lerp(.60, 1., shade))[..., None] + glint, v, shadow)


def hair(tone, P, N, TG, UV, C, eye, shadow, fw, phase):
    """Frag of LookHair.shader for a townsperson (_Tone.w 1, _Shine 1, dry, day)."""
    idn, along, ao, across = C[..., 1], C[..., 0], C[..., 2], C[..., 3]; v = unit(eye - P); d = unit(TG[..., :3]); n = unit(N); n = unit(n - d * (dot(n, d) * .8)[..., None]); n = np.where((dot(n, v) < -.15)[..., None], -n, n); side = unit(np.cross(n, d))
    r1, r2, r3 = frac(idn * 91.7), frac(idn * 37.31 + .31), frac(idn * 173.1 + .7); hairs = .5 + .5 * np.sin(phase); seen = sat(1. / np.maximum(fw * np.maximum(UV[..., 0], 1.), 1e-4) - .5)
    one = frac(np.sin(np.floor(phase / 6.2831853) * 12.9898 + idn * 78.233) * 43758.5453)
    few = sat(1.3 - UV[..., 0] * .05); r2 = r2 * few
    col = tone * ((1 + (lerp(.84, 1.14, r1) - 1) * few) * lerp(.93, (.74 + .38 * hairs) * (.80 + .40 * one), seen) * (1 - .10 * np.abs(across - .5) ** 3 * 8 * sat(UV[..., 0] - 1.5)))[..., None]; fine = 1 - sat(UV[..., 0] * .2 - 1.); dark = 1 - smooth(.03, .14, float(tone @ np.array([.3, .59, .11]))); col = col * lerp(1., lerp(.80, 1.30, r3 * r3), fine)[..., None] + np.array([.050, .038, .028]) * (smooth(.55, .95, r3) * dark * fine)[..., None]
    col = lerp(col, col * np.array([1.10, .97, .82]), (r2 * .7)[..., None]); col = col * lerp(.70, 1., smooth(0., .16, along))[..., None] * lerp(1., np.array([1.16, 1.10, 1.]), smooth(.55, 1., along)[..., None]); col = col * .92
    n = unit(n + side * (np.cos(phase) * .55 + (across - .5) * .5)[..., None]); col = sat(col * lerp(.42, 1., ao)[..., None]); off = (one - .5) * seen
    d1 = unit(d + n * (-.09 + (r3 - .5) * .20 + off * .16)[..., None]); d2 = unit(d + n * (.13 + (r1 - .5) * .24 + off * .22)[..., None]); h = unit(SUN + v)
    def band(dd, power): th = dot(dd, h); return np.sqrt(sat(1 - th * th)) ** power * sat(1 - .6 * np.abs(th))
    light = SUNC * (shadow * sat(dot(n, SUN) * .7 + .35) * ao)[..., None]; extra = light * (band(d1, 80.)[..., None] * (.045 + col * .55) * (.4 + r2)[..., None] + band(d2, 20.)[..., None] * col * .85)
    ndv = sat(dot(n, v)); extra = extra + col * SUNC * (shadow * sat(dot(-v, SUN)) ** 5 * .5)[..., None] + col * sky(n) * ((1 - ndv) ** 3 * .7 * ao)[..., None]
    pale = smooth(.10, .30, float(tone @ np.array([.3, .59, .11]))); ao2 = lerp(sat(ao * 1.05), np.maximum(sat(ao * 1.05), .72), pale); col = lerp(col, sat(col * lerp(1.25, 1., ao)[..., None]), pale)
    BOUNCE[0] = .6; return lit(col, unit(unit(N) * 1.6 + n * .4), np.full(ao.shape, .22), ao2, extra, v, shadow)


def paint(head, pic, yaw, shadow, body=None):
    """One cell: the head from 1.2 m, turned by yaw degrees."""
    W, H = int(CELL[0] * PXM) * SS, int(CELL[1] * PXM) * SS; f = PXM * FAR * SS; P, N, TG, UV, C = head['P'], head['N'], head['T'], head['UV'], head['C']
    used = np.unique(head['skin']); top = P[used][:, 2].max(); mid = np.array([0, P[used][P[used][:, 2] > top - .2][:, 1].mean(), top - .125]); a = math.radians(yaw); back = np.array([math.sin(a), -math.cos(a), 0.]); eye = mid + back * FAR
    X, Z = np.array([math.cos(a), math.sin(a), 0.]), UP; flip = -1. if head['key'] != 'kids' else 1.
    Pw = widen(P, TG, N, UV, C, eye, f) if len(head['hair']) and head['key'] != 'kids' else P
    def cam(Q): q = Q - eye; z = -(q @ back); return np.stack([W / 2 + f * (q @ X) / z, H / 2 - f * (q @ Z) / z], 1), z
    S, D = cam(Pw); depth = np.full((H, W), 1e9); tid = np.full((H, W), -1); bar = np.zeros((H, W, 3)); kind = np.zeros((H, W), int); FW = np.zeros((H, W)); PH = np.zeros((H, W)); lists = [(head['skin'], 1), (head['hair'], 2), (head['cloth'], 3)]; wrong = 0
    if body is not None: S2, D2 = cam(body[0])
    def fill(S, D, T, k, C=None, UV=None):
        nonlocal wrong
        for j, t in enumerate(T):
            a, b, c = S[t]; za, zb, zc = D[t]
            if min(za, zb, zc) < .05: continue
            d = (b[1] - c[1]) * (a[0] - c[0]) + (c[0] - b[0]) * (a[1] - c[1])
            if abs(d) < 1e-9: continue
            if k == 1 and d * SIGN[0] < 0: continue
            x0, y0 = np.maximum(np.floor(np.minimum(np.minimum(a, b), c)).astype(int), 0); x1, y1 = np.minimum(np.ceil(np.maximum(np.maximum(a, b), c)).astype(int) + 1, [W, H])
            if x1 <= x0 or y1 <= y0: continue
            Xs, Ys = np.meshgrid(np.arange(x0, x1) + .5, np.arange(y0, y1) + .5); p = ((b[1] - c[1]) * (Xs - c[0]) + (c[0] - b[0]) * (Ys - c[1])) / d; q = ((c[1] - a[1]) * (Xs - c[0]) + (a[0] - c[0]) * (Ys - c[1])) / d; r = 1 - p - q; m = (p >= 0) & (q >= 0) & (r >= 0)
            if not m.any(): continue
            w = np.stack([p / za, q / zb, r / zc], -1); zi = 1 / w.sum(-1); w = w * zi[..., None]; fw = 0.; ph = 0.
            if k == 2:
                e = np.array([[b[0] - a[0], b[1] - a[1]], [c[0] - a[0], c[1] - a[1]]]); g = np.linalg.solve(e, [C[t[1], 3] - C[t[0], 3], C[t[2], 3] - C[t[0], 3]]); fw = (abs(g[0]) + abs(g[1])) * SS
                ok, ph = thin((C[t] * w[..., None]).sum(-2), (UV[t] * w[..., None]).sum(-2), fw); m &= ok
            m &= zi < depth[y0:y1, x0:x1]
            depth[y0:y1, x0:x1][m] = zi[m]; tid[y0:y1, x0:x1][m] = j; bar[y0:y1, x0:x1][m] = w[m]; kind[y0:y1, x0:x1][m] = k; FW[y0:y1, x0:x1][m] = fw
            if k == 2: PH[y0:y1, x0:x1][m] = ph[m]
    # which way round a triangle of the skin faces the eye: the way most of them do when their normals look at it
    t = head['skin']; a, b, c = S[t[:, 0]], S[t[:, 1]], S[t[:, 2]]; d = (b[:, 1] - c[:, 1]) * (a[:, 0] - c[:, 0]) + (c[:, 0] - b[:, 0]) * (a[:, 1] - c[:, 1]); to = dot(N[t].mean(1), unit(eye - P[t].mean(1))); SIGN[0] = 1. if (np.sign(d) * (to > .2)).sum() > 0 else -1.
    wrong = int(((d * SIGN[0] < 0) & (to > .3)).sum()); seen = int((to > .3).sum())
    for T, k in lists: fill(S, D, T, k, C, UV)
    if body is not None: fill(S2, D2, body[1], 4)
    out = np.tile(lin(np.array([.50, .51, .52])) * BACK[0], (H, W, 1)); sh = np.full(1, float(shadow))
    for k in (1, 2, 3, 4):
        m = kind == k
        if not m.any(): continue
        if k == 4: t = body[1][tid[m]]; w = bar[m]; n = unit(np.cross(body[0][t[:, 1]] - body[0][t[:, 0]], body[0][t[:, 2]] - body[0][t[:, 0]])); p = (body[0][t] * w[..., None]).sum(1); v = unit(eye - p); n = np.where((dot(n, v) < 0)[:, None], -n, n); out[m] = lit(np.tile(body[2], (len(p), 1)), n, np.full(len(p), .15), np.ones(len(p)), 0., v, sh); continue
        t = lists[k - 1][0][tid[m]]; w = bar[m][..., None]; g = lambda a: (a[t] * w).sum(1)
        if k == 1:
            shk = sh
            # a hat is only its shade here: a brim of 19 cm a little above the brow
            if head.get('hat'): p = g(P); tt = (top - .075 - p[:, 2]) / SUN[2]; hx = p + SUN * tt[:, None]; shk = np.where((tt > 0) & (np.hypot(hx[:, 0] - mid[0], hx[:, 1] - mid[1]) < .19), 0., 1.)
            out[m] = skin(pic, g(P), g(N), g(TG), g(UV), g(C), eye, shk, flip)
        elif k == 2: out[m] = hair(head['tint'], g(Pw), g(N), g(TG), g(UV), g(C), eye, sh, FW[m], PH[m])
        else: n = unit(g(N)); v = unit(eye - g(P)); out[m] = lit(np.tile([.16, .13, .11], (m.sum(), 1)), n, np.full(m.sum(), .15), np.ones(m.sum()), 0., v, sh)
    out = out.reshape(H // SS, SS, W // SS, SS, 3).mean((1, 3)); x = out * EXPO[0]; out = sat(x * (2.51 * x + .03) / (x * (2.43 * x + .59) + .14))
    z = int(os.environ.get('LOOK_ZOOM', '1')); out = srgb(out); return np.repeat(np.repeat(out, z, 0), z, 1), wrong, seen


SIGN = [1.]


F0 = 1080 / (2 * math.tan(math.radians(17.5)))              # the lens of the game in pixels
SKYK = [.70]; EXPO = [.9]; BACK = [1.]; EYEDIM = [1.]


def light(mode, far):
    """Noon sun, or one warm lamp from the side at night with the eye of the picture opened wide; and how far the camera stands."""
    global SUN, SUNC, FAR, PXM
    FAR = far; PXM = F0 / far
    EYEDIM[0] = 1. if mode == 'day' else 3.5 ** -.8
    if mode == 'day': SUN = unit(np.array([-.42, -.50, .76])); SUNC = np.array([1., .95, .86]) * 1.25; SKYK[0] = .70; EXPO[0] = .9; BACK[0] = 1.
    else: SUN = unit(np.array([.70, -.62, .34])); SUNC = np.array([1., .60, .28]) * .34; SKYK[0] = .045; EXPO[0] = 2.6; BACK[0] = .02


def dot1(p): p = frac(p * [.1031, .1030]); p = p + (p * (p[..., ::-1] + 33.33)).sum(-1, keepdims=True); return frac((p[..., 0] + p[..., 1]) * p[..., 1])


def grain(p):
    """SkinGrain of LookSkin.shader."""
    c = np.floor(p); f = p - c; f = f * f * (3 - 2 * f); a, b_, c_, d = dot1(c), dot1(c + [1, 0]), dot1(c + [0, 1]), dot1(c + [1, 1]); return lerp(lerp(a, b_, f[..., 0]), lerp(c_, d, f[..., 0]), f[..., 1])


def save(a, path):
    a = a[::-1]; h, w = a.shape[:2]; im = bpy.data.images.new('sheet', w, h); im.pixels.foreach_set(np.concatenate([a, np.ones((h, w, 1))], 2).astype('f4').ravel()); im.filepath_raw = path; im.file_format = 'JPEG'
    bpy.context.scene.view_settings.view_transform = 'Standard'; bpy.context.scene.render.image_settings.quality = 92; im.save(); bpy.data.images.remove(im)


def main():
    """faces_proof.py -- <sheet.jpg> <head.bytes,picture folder,file.body[,hat]> ...: every head from 0.6 m by day and by lamp light,
    the same head from 2 m set into the upper left corner at its true size. The sheet is also saved in parts of two heads."""
    out = A[0]; cells = []
    for spec in A[1:]:
        q = spec.split(','); path = q[0]; kid = os.path.basename(path).startswith('kids_'); head = child(path) if kid else adult(path); folder = q[1] if len(q) > 1 and q[1] else os.path.dirname(path)
        pic = picture(os.path.join(folder, ('face_kids_%s.jpg' % head['name']) if kid else os.path.basename(path)[:-6] + '.jpg')); body = None; head['hat'] = len(q) > 3 and q[3] == 'hat'
        if len(q) > 2 and q[2]:
            from wardrobe import read
            B = [p for p in read(q[2]) if 'Skin' in p['name'] or p['name'] == 'Body'][0]; V = B['V']; gone = (B['W'][:, B['bones'].index('Head')] + B['W'][:, B['bones'].index('neck_01')]) >= .55; T = B['T'][0]; body = (V[:, [0, 2, 1]] if abs(np.ptp(V[:, 1])) > abs(np.ptp(V[:, 2])) else V * [-1., 1, 1], T[~gone[T].all(1)], np.array([.20, .17, .14]))
        col = []
        # LOOK_PROOF_FAR=<metres>: four rows instead of two (front and three quarter, by day and by lamp), without the small far head
        far = float(os.environ.get('LOOK_PROOF_FAR', '0'))
        for mode in ('day', 'lamp'):
            if far:
                for yaw in (0., 38.): light(mode, far); col.append(paint(head, pic, yaw, 1., body)[0])
                print('PAINT %s %s' % (head['name'], mode), flush=True); continue
            light(mode, .6); big, wrong, seen = paint(head, pic, 14., 1., body); light(mode, 2.); small = paint(head, pic, 14., 1., body)[0]; big[:small.shape[0], :small.shape[1]] = small; col.append(big)
            print('PAINT %s %s: skin %d triangles, hair %d, %d of %d wound the wrong way' % (head['name'], mode, len(head['skin']), len(head['hair']), wrong, seen), flush=True)
        cells.append(np.concatenate(col, 0))
    save(np.concatenate(cells, 1), out)
    for i in range(0, len(cells), 2): save(np.concatenate(cells[i:i + 2], 1), out[:-4] + '_%d.jpg' % (i // 2))
    print('SHEET', out)


main()
