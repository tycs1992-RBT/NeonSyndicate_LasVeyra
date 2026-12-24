"""Offline preview of the F4 sky (NOT game pictures): a numpy port of the maths of Resources/Look/Shaders/LookSky.shader
(scatter, clouds, the ribbons of light, the rain ceiling, dither) and of Core/Look/LookClouds.cs, with the crystal islands
of kit_sky.py (read from the written kit file, placed by the mirror of SkyDriftRules) drawn by a small triangle painter
that ports the main terms of the landmark crystal shader, and a plain skyline of Gothic towers for scale. The light numbers
per state are hand set stand-ins for what Atmosphere feeds the shaders; the state "day" is a plain sky in the colour of a
bright day photograph. Run inside Blender (it brings numpy):
  blender -b --factory-startup -P tools/look/sky_preview.py -- <out folder> [tag] [+nosights] [+<picture name> ...]
Keep the port in step with the shaders when their maths change."""
import sys, os, math, zlib, struct, numpy as np
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), 'blender'))
import kit_sky

PI = math.pi
def sat(x): return np.clip(x, 0., 1.)
def lerp(a, b, t): return a + (b - a) * t
def sstep(a, b, x): t = sat((x - a) / (b - a)); return t * t * (3 - 2 * t)
def frac(x): return x - np.floor(x)
def dot(a, b): return (a * b).sum(-1)
def nrm(v): return v / np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-12)
def v3(*a): return np.array(a, float)

# ---------------------------------------------------------------- LookClouds.Build
def _hash(x, y, seed):
    h = (x.astype(np.uint64) * 374761393 + y.astype(np.uint64) * 668265263 + np.uint64((seed * 1274126177) & 0xffffffff)) & 0xffffffff
    h = ((h ^ (h >> 13)) * 1274126177) & 0xffffffff
    return h ^ (h >> 16)
def _corner(xi, yi, cx, cy, seed, dx, dy):
    a = (_hash(np.mod(xi, cx), np.mod(yi, cy), seed) & 0xffff) / 65535. * PI * 2; return np.cos(a) * dx + np.sin(a) * dy
def _stretched(u, v, cx, cy, seed):
    x = u * cx; y = v * cy; xi = np.floor(x).astype(np.int64); yi = np.floor(y).astype(np.int64); fx = x - xi; fy = y - yi
    sx = fx * fx * fx * (fx * (fx * 6 - 15) + 10); sy = fy * fy * fy * (fy * (fy * 6 - 15) + 10)
    a = lerp(_corner(xi, yi, cx, cy, seed, fx, fy), _corner(xi + 1, yi, cx, cy, seed, fx - 1, fy), sx)
    b = lerp(_corner(xi, yi + 1, cx, cy, seed, fx, fy - 1), _corner(xi + 1, yi + 1, cx, cy, seed, fx - 1, fy - 1), sx)
    return lerp(a, b, sy)
def _grad(u, v, c, seed): return _stretched(u, v, c, c, seed)
def _cells(u, v, cells, seed):
    x = u * cells; y = v * cells; xi = np.floor(x).astype(np.int64); yi = np.floor(y).astype(np.int64); best = np.full(u.shape, 9.)
    for j in (-1, 0, 1):
        for i in (-1, 0, 1):
            h = _hash(np.mod(xi + i, cells), np.mod(yi + j, cells), seed)
            dx = xi + i + (h & 0xff) / 255. - x; dy = yi + j + ((h >> 8) & 0xff) / 255. - y; best = np.minimum(best, dx * dx + dy * dy)
    return 1 - sat(np.sqrt(best))
def cloud_map(n):
    v, u = np.meshgrid((np.arange(n) + .5) / n, (np.arange(n) + .5) / n, indexing='ij')
    p = 0; k = .5; s = 0
    for o in range(6): p = p + _grad(u, v, 5 << o, 11 + o) * k; s += k; k *= .52
    p = sat(p / s * 1.55 + .5)
    w = _cells(u, v, 9, 71) * .6 + _cells(u, v, 19, 72) * .27 + _cells(u, v, 41, 73) * .13
    puffy = sat((p - (w - 1) * .55 - .30) / .95)
    fine = _cells(u, v, 37, 81) * .55 + _cells(u, v, 79, 82) * .30 + _cells(u, v, 157, 83) * .15
    bx = u + _grad(u, v, 4, 91) * .09; by = v + _grad(u, v, 5, 92) * .07
    wisp = 0; k = .5; s = 0
    for o in range(5): wisp = wisp + (1 - np.abs(_stretched(bx, by, 3 << o, 9 << o, 101 + o)) * 2.1) * k; s += k; k *= .55
    wisp = sat((wisp / s - .42) * 2.1)
    broad = sat(_grad(u, v, 3, 121) * .9 + _grad(u, v, 7, 122) * .4 + .5)
    return np.round(np.stack([puffy, fine, wisp, broad], -1) * 255) / 255.

class Tex:
    """the cloud map with its mip chain; lod counts as on the game's 1024 map"""
    def __init__(s, n=512):
        m = cloud_map(n); s.shift = math.log2(1024 / n); s.mips = [m]
        while m.shape[0] > 1: m = (m[0::2, 0::2] + m[1::2, 0::2] + m[0::2, 1::2] + m[1::2, 1::2]) / 4; s.mips.append(m)
    def one(s, uv, l):
        m = s.mips[int(min(max(l, 0), len(s.mips) - 1))]; n = m.shape[0]
        x = uv[..., 0] * n - .5; y = uv[..., 1] * n - .5; x0 = np.floor(x).astype(np.int64); y0 = np.floor(y).astype(np.int64); fx = (x - x0)[..., None]; fy = (y - y0)[..., None]
        a = m[y0 % n, x0 % n]; b = m[y0 % n, (x0 + 1) % n]; c = m[(y0 + 1) % n, x0 % n]; d = m[(y0 + 1) % n, (x0 + 1) % n]
        return lerp(lerp(a, b, fx), lerp(c, d, fx), fy)
    def lod(s, uv, l):
        l = l - s.shift
        if np.isscalar(l):
            l = max(l, 0.); a = s.one(uv, math.floor(l)); f = l - math.floor(l); return a if f < 1e-3 else lerp(a, s.one(uv, math.floor(l) + 1), f)
        l = np.clip(np.round(l), 0, len(s.mips) - 1).astype(int); out = np.zeros(uv.shape[:-1] + (4,))
        for q in np.unique(l): k = l == q; out[k] = s.one(uv[k], q)
        return out
    def grad(s, uv, gx, gy):
        r = np.maximum(np.linalg.norm(gx, axis=-1), np.linalg.norm(gy, axis=-1)) * 1024; return s.lod(uv, np.log2(np.maximum(r, 1.)))

# ---------------------------------------------------------------- LookSky.shader
PR, AT, RH, MH = 6371000., 6451000., 8000., 1200.
RB = v3(5.8e-6, 13.5e-6, 33.1e-6); MB, MG, MSG, BLOCKED = 2.1e-5, .76, 3., 1e9

def chapman(X, h, c):
    cc = np.sqrt(1.5707963 * (X + h)); up = cc / (cc * np.maximum(c, 0) + 1) * np.exp(-h)
    x0 = np.sqrt(np.maximum(0, 1 - c * c)) * (X + h); c0 = np.sqrt(1.5707963 * x0)
    dn = 2 * c0 * np.exp(np.minimum(X - x0, 50)) - cc / (1 - cc * np.minimum(c, 0)) * np.exp(-h)
    return np.where(c >= 0, up, np.where(x0 < X, BLOCKED, dn))
def ray_phase(c): return 3 / (16 * PI) * (1 + c * c)
def mie_phase(c, g): g2 = g * g; d = 1 + g2 - 2 * g * c; return 3 / (8 * PI) * (1 - g2) * (1 + c * c) / ((2 + g2) * d * np.sqrt(np.maximum(1e-6, d)))
def transmittance(c, U):
    h = max(0., U['cam']); tR = RH * chapman(PR / RH, h / RH, np.asarray(c, float)); tM = MH * chapman(PR / MH, h / MH, np.asarray(c, float))
    return np.where((tR >= BLOCKED) | (tM >= BLOCKED), 0., np.exp(-(RB * tR[..., None] + MB * U['haze'] * tM[..., None])))
def scatter(view, sun, U):
    r0 = PR + max(1., U['cam']); b = r0 * view[..., 1]; disc = b * b - (r0 * r0 - AT * AT); ds = (-b + np.sqrt(np.maximum(0, disc))) / 8
    XR = PR / RH; XM = PR / MH; mie = MB * U['haze']; tvR = 0; tvM = 0; sumR = 0; sumM = 0
    for i in range(8):
        t = (i + .5) * ds; p = np.stack([view[..., 0] * t, r0 + view[..., 1] * t, view[..., 2] * t], -1); r = np.linalg.norm(p, axis=-1); h = np.maximum(0, r - PR)
        rhoR = np.exp(-h / RH); rhoM = np.exp(-h / MH); tvR = tvR + rhoR * ds * .5; tvM = tvM + rhoM * ds * .5
        cs = dot(p, sun) / r; tsR = RH * chapman(XR, h / RH, cs); tsM = MH * chapman(XM, h / MH, cs); ok = (tsR < BLOCKED) & (tsM < BLOCKED)
        T = np.exp(-(RB * np.minimum(tvR + tsR, 1e12)[..., None] + mie * np.minimum(tvM + tsM, 1e12)[..., None])) * ok[..., None]
        sumR = sumR + T * (rhoR * ds)[..., None]; sumM = sumM + T * (rhoM * ds)[..., None]
        tvR = tvR + rhoR * ds * .5; tvM = tvM + rhoM * ds * .5
    c = dot(view, sun)[..., None]
    return (RB * ray_phase(c) * sumR + mie * mie_phase(c, MG) * sumM * U['mie']) * MSG

def hash31(p): p = frac(p * v3(.1031, .1030, .0973)); p = p + dot(p, p[..., [1, 0, 2]] + 33.33)[..., None]; return frac((p[..., 0] + p[..., 1]) * p[..., 2])
def hash33(p): p = frac(p * v3(.1031, .1030, .0973)); p = p + dot(p, p[..., [1, 0, 2]] + 33.33)[..., None]; return frac((p[..., [0, 0, 1]] + p[..., [1, 0, 0]]) * p[..., [2, 1, 0]])
def rot_axis(v, ax, an): s, c = math.sin(an), math.cos(an); return v * c + np.cross(np.broadcast_to(ax, v.shape), v) * s + ax * dot(v, ax)[..., None] * (1 - c)
def stars(d, vis, U, T):
    sd = rot_axis(d, nrm(v3(0, .64, .77)), U['starrot']); out = np.zeros(d.shape)
    for k in (0, 1):
        p = sd * (95. if k == 0 else 190.); cell = np.floor(p); f = p - cell; h = hash31(cell + k * 31.); mag = frac(h * 57.)
        dist = np.linalg.norm(f - (hash33(cell + 7.) * .6 + .2), axis=-1)
        core = (1 - sstep(0, .085 if k == 0 else .12, dist)) * lerp(.12, 1., mag ** 5) * (1. if k == 0 else .35)
        tw = .8 + .2 * np.sin(U['time'] * (2 + mag * 4) + h * 40)
        out = out + (core * (h >= .80) * tw)[..., None] * lerp(v3(.75, .85, 1.), v3(1., .92, .8), frac(h * 13.)[..., None])
    along = dot(sd, nrm(v3(.3, .55, -.78))); grain = T.lod(np.stack([np.arctan2(sd[..., 0], sd[..., 2]) * .55, sd[..., 1] * .9], -1), 1.)[..., 0]
    gal = (np.exp(-along * along * 26.) * (.15 + .85 * grain * grain))[..., None] * v3(.24, .22, .34) * .10
    return (out * 1.5 + gal) * vis[..., None]
def moon_disc(d, moon, sun, U):
    c = dot(d, moon); size = .013; ang = np.arccos(np.clip(c, -1, 1)); glow = sat(c) ** 900. * .10 + sat(c) ** 60. * .018
    halo = v3(.7, .8, 1.) * glow[..., None] * U['moondisc']; rr = sat(ang / size); disc = 1 - sstep(.94, 1., rr)
    off = d - moon * c[..., None]; lit = dot(nrm(off + 1e-5), nrm(sun - moon * (sun @ moon) + 1e-5))
    shade = sat((lit * np.sqrt(np.maximum(0, 1 - rr * rr)) * 1.3 + math.cos(U['phase'] * 6.2831853)) * .5 + .5)
    face = v3(.95, .94, .90) * (.85 * (1 - .3 * (1 - np.sqrt(np.maximum(0, 1 - rr * rr)))) * lerp(.03, 1., shade))[..., None]
    return np.where((ang > size * 1.2)[..., None], halo, face * disc[..., None] * U['moondisc'] + halo)

def cloud_at(T, uv, gx, gy, cover):
    m = T.grad(uv, gx, gy); broad = T.grad(uv * .31 + .37, gx * .31, gy * .31)[..., 3]
    c = sat(cover + (broad - .5) * .85 * (1 - cover * .8)); d = sat((m[..., 0] - (1 - c)) / np.maximum(c, .12)); fine = T.grad(uv * 2.7 + .11, gx * 2.7, gy * 2.7)[..., 1]
    return sat(d - (1 - fine) * .42 * (1 - d))
def ddxy(uv): return np.gradient(uv, axis=1), np.gradient(uv, axis=0)
def clouds(d, sun, air, U, T):
    cover = sat(U['basecover'] + U['cloud'] * (1 - U['basecover']) * 1.05); wind = v3(.0021, .0013)[:2] * U['time'] * U['wind']
    y = np.maximum(d[..., 1], .004); uv = d[..., [0, 2]] / (y + .13)[..., None] * .155 + wind; gx, gy = ddxy(uv); lim = .02; gx = np.clip(gx, -lim, lim); gy = np.clip(gy, -lim, lim)
    dens = cloud_at(T, uv, gx, gy, cover); sd = nrm(sun[[0, 2]] + 1e-4) * lerp(.016, .006, sat(sun[1])); s = 0
    for i in range(1, 6): s = s + cloud_at(T, uv + sd * i, gx * 1.6, gy * 1.6, cover) * (1.2 - i * .12)
    lit = lerp(np.exp(-s * .95), np.exp(-s * .28) * .62, .45); cosT = dot(d, sun); lit = lit * (1 - .55 * np.exp(-dens * 7.) * (1 - sat(cosT)))
    col = lerp(U['shade'] * 1.35 + air * .35, np.broadcast_to(U['ccol'] * 1.12, air.shape), sat(lit * 1.35)[..., None])
    col = col + U['ccol'] * (mie_phase(cosT, .72) * (1 - dens) * sat(sun[1] * 4. + .3) * .55)[..., None]
    a = sstep(0., .42, dens) * .96 * (dens > .002); col = col * (dens > .002)[..., None]
    hu = d[..., [0, 2]] / (y + .3)[..., None] * .085 + wind * .45; hx, hy = ddxy(hu); wisp = T.grad(hu, np.clip(hx, -lim, lim), np.clip(hy, -lim, lim))[..., 2]
    wa = sstep(.05, 1., wisp) * .17 * (1 - U['cloud']); wc = lerp(U['ccol'], air, .35)
    rgb = (col * a[..., None] + wc * (wa * (1 - a))[..., None]) / np.maximum(a + wa * (1 - a), 1e-4)[..., None]; a = a + wa * (1 - a)
    a = a * sstep(.015, .20, d[..., 1]) * (d[..., 1] > .004)
    return rgb, a

def ribbon(d, pole, lift, width, t, seed, T):
    ax = nrm(np.cross(pole, v3(0, 0, 1))); az = np.cross(pole, ax); lon = np.arctan2(dot(d, az), dot(d, ax)); lat = dot(d, pole) - lift
    sway = .050 * np.sin(lon * 3. + t * .021 + seed) + .028 * np.sin(lon * 7. - t * .034 + seed * 2.7) + .012 * np.sin(lon * 16. + t * .055 + seed * 5.1)
    x = (lat - sway) / width
    m = T.lod(np.stack([x * .030 + t * .0006 + seed * .31, lon * .63661977 + t * .0009 + seed * .17], -1), 1.)
    rays = sstep(.12, .80, m[..., 2] * .85 + m[..., 1] * .30); blot = .25 + .75 * sstep(.22, .66, m[..., 3])
    hem = sstep(-.40, 0., x) * np.exp(-np.maximum(x, 0.) * lerp(2.6, .75, rays)); edge = np.exp(-x * x * 14.) * .40
    return (hem * (.22 + .78 * rays) + edge) * blot * ((x >= -.5) & (x <= 6.)), sat(x * .30)
def ribbons(d, sun, day, skylum, U, T):
    on = U['sights'][0] * sstep(.02, .20, d[..., 1]); t = U['sights'][1]; dusk = sat(1 - abs(sun[1] - .03) * 4.5)
    teal = lerp(v3(.08, .95, .74), v3(1., .46, .07), dusk * .92); violet = lerp(v3(.50, .22, 1.), v3(1., .26, .34), dusk * .85)
    ax_, ay_ = ribbon(d, nrm(v3(.15, .83, -.54)), .02, .060, t, 0., T); bx_, by_ = ribbon(d, nrm(v3(-.45, .62, .64)), -.04, .050, t * .8 + 40., 3.1, T)
    light = lerp(teal, violet, (ay_ * .85)[..., None]) * ax_[..., None] + lerp(violet, teal, (by_ * .7)[..., None]) * (bx_ * .9)[..., None]
    gain = lerp(.40, .15 * (.25 + skylum * 1.6), day) + dusk * .24
    return light * (gain * on)[..., None]

LUM = v3(.2126, .7152, .0722)
def sky(d, U, T, px=None, old=False):
    """the fragment program: d are unit directions (H, W, 3) in Unity axes. old=True gives the lid as it stood before F4."""
    sun = nrm(U['sun']); moon = nrm(U['moon']); skydir = nrm(np.stack([d[..., 0], np.maximum(d[..., 1], .002), d[..., 2]], -1)); day = sat(sun[1] * 5. + .35)
    s = scatter(skydir, sun, U) * U['irr']; sl = dot(s, LUM)[..., None]; s = lerp(s, sl * v3(1.03, 1.03, .98) * 1.12, U['milk'] * day)
    hz = (1 - sat(d[..., 1])) ** 3; s = s + lerp(U['nzen'], U['nhor'], hz[..., None]) * (1 + U['cloud'] * .6) * U['night']
    skylum = dot(s, LUM); s = s + stars(d, U['stars'] * U['dark'] * sat(1 - skylum * 6.) * (1 - U['cloud']) * sstep(-.02, .1, d[..., 1]), U, T)
    cs = dot(d, sun); thr = transmittance(max(sun[1], .01), U) if sun[1] > -.05 else v3(0, 0, 0)
    s = s + thr * day * (sat(cs) ** 700. * 1.8 + sat(cs) ** 40. * .30 + sat(cs) ** 6. * .10)[..., None] * v3(1., .90, .74)
    ang = np.arccos(np.clip(cs, -1, 1))
    if sun[1] > -.02:
        rr = ang / U['sunsize']; mu = np.sqrt(np.maximum(0, 1 - rr * rr)); s = s + thr * U['sundisc'] * ((1 - .6 * (1 - mu)) * (1 - sstep(.9, 1., rr)) * (ang < U['sunsize']))[..., None]
    if moon[1] > -.05: s = s + moon_disc(d, moon, sun, U) * transmittance(max(moon[1], 0.), U) * U['dark']
    veil = 0.; belly = .5
    if old:
        lid = float(sstep(.55, .88, U['cloud'])); crgb, ca = clouds(d, sun, s, U, T)
        lu = d[..., [0, 2]] / (np.maximum(d[..., 1], 0) + .24)[..., None] * .075 + v3(.0021, .0013)[:2] * U['time'] * U['wind'] * .8
        belly = T.lod(lu, 2.)[..., 3] * .62 + T.lod(lu * 2.6 + .31, 1.)[..., 0] * .38
        grey = lerp(U['shade'] * 1.05, U['ccol'] * .86, sat(belly * 1.35 - .18 + hz * .22)[..., None]); s = lerp(s, grey, (lid * .95 * sstep(-.02, .06, d[..., 1]))[..., None])
        s = lerp(s, crgb, (ca * lerp(1., .5, lid))[..., None])
    else:
        lid = float(sstep(.45, .80, U['cloud']))
        if lid < .999: s = s + ribbons(d, sun, day, dot(s, LUM), U, T)
        crgb, ca = clouds(d, sun, s, U, T)
        if lid > .001:
            lw = v3(.0021, .0013)[:2] * U['time'] * U['wind']; lu = d[..., [0, 2]] / (np.maximum(d[..., 1], 0) + .24)[..., None] * .075
            low = T.lod(lu + lw * .8, 2.)[..., 3] * .60 + T.lod(lu * 2.6 + .31 + lw * 1.7, 1.)[..., 0] * .40; high = T.lod(lu * 1.45 + .53 - lw[::-1] * 1.15, 2.)[..., 0]
            belly = sat(low * .66 + high * .34); roll = sstep(.30, .70, belly) * (.72 + .28 * sstep(-.25, .25, high - low))
            dark = U['shade'] * v3(.76, .84, .98); mid = U['ccol'] * v3(.31, .34, .38); pale = U['ccol'] * .58; grey = lerp(dark, mid, roll[..., None])
            hem = sstep(.80, 1., 1 - sat(d[..., 1])); grey = grey * (1 - .22 * sstep(.55, .85, 1 - sat(d[..., 1])) * (1 - hem))[..., None]; grey = lerp(grey, pale, (hem * hem * .35)[..., None])
            gap = sat(cs) ** 5. * sat(sun[1] * 6. + .2) * sstep(.30, .80, belly); grey = lerp(grey, U['ccol'] * .82, (gap * .55)[..., None])
            hd = nrm(d[..., [0, 2]] + 1e-5); hd = nrm(hd + np.stack([hd[..., 1], -hd[..., 0]], -1) * d[..., 1:2] * .7); turn = U['time'] * .0035 * U['wind']
            side = np.stack([hd @ v3(math.sin(turn + .6), math.cos(turn + .6))[:2], hd @ v3(math.sin(1.65 - turn * .7), math.cos(1.65 - turn * .7))[:2], hd @ v3(math.sin(turn * .5 + 2.69), math.cos(turn * .5 + 2.69))[:2]], -1)
            band = np.abs(side) ** v3(22., 34., 16.) * v3(1., .85, .7)
            streak = T.lod(np.stack([np.arctan2(hd[..., 0], hd[..., 1]) * 1.2732395 + d[..., 1] * .9, d[..., 1] * .35 - U['time'] * .004], -1), 1.)[..., 2]
            rain = sat(band.sum(-1)) * sstep(.44, .14, d[..., 1]) * (.50 + .50 * streak)
            grey = lerp(grey, dark * .72, (rain * .78)[..., None]); s = lerp(s, grey, (lid * sstep(-.02, .06, d[..., 1]))[..., None])
        s = lerp(s, crgb, (ca * (1 - lid * .88))[..., None])
    fog = U['fog'] * lerp(v3(1, 1, 1), U['air'][:3], (U['air'][3] * sat(cs) ** 4.)[..., None]); haze = sat((1 - sat(d[..., 1] * (1.35 if old else lerp(1.35, 2.0, lid)))) ** 5. * (U['hazeblend'] + .28))
    s = lerp(s, fog, haze[..., None]); ground = lerp(U['ground'], fog, .5 * U['hazeblend']); col = lerp(s, ground, sstep(0., .08, -d[..., 1])[..., None])
    if px is not None and not old:
        dth = frac(52.9829189 * frac(px[..., 0] * .06711056 + px[..., 1] * .00583715)) - .5; col = col + (dth * (.0086 * np.maximum(dot(col, LUM), 0) ** .55 + .0004))[..., None]
    return np.maximum(col * U['exposure'], 0.)

# ---------------------------------------------------------------- the four states (stand-ins for what Atmosphere feeds)
def sundir(yaw, el): y, e = math.radians(yaw), math.radians(el); return v3(math.sin(y) * math.cos(e), math.sin(e), math.cos(y) * math.cos(e))
BASE = dict(irr=4.555, sundisc=40., sunsize=.0095, haze=1., mie=v3(1, 1, 1), cam=2., moon=sundir(215., -30.), phase=.42, moondisc=2.2, night=0., dark=0., nzen=v3(.06, .06, .12), nhor=v3(.16, .15, .30),
            stars=1., starrot=0., cloud=0., wind=1., ground=v3(.3, .26, .2), hazeblend=.55, exposure=1., basecover=.40, milk=.06, time=140., sights=(1., 140.), air=v3(1.25, 1.0, .78, .5))
STATES = {
    'noon': dict(BASE, sun=sundir(35., 62.), ccol=v3(1.25, 1.28, 1.32), shade=v3(1.25, 1.28, 1.32) * .32, fog=v3(.66, .72, .74), density=.001033, sunlight=v3(1.45, 1.40, 1.30), amb=v3(.36, .42, .52), key=.20),
    'dusk': dict(BASE, sun=sundir(292., 3.), ccol=v3(.50, .30, .22), shade=v3(.50, .30, .22) * .32, fog=v3(.40, .29, .28), night=.30, dark=.04, starrot=5.1, air=v3(1.5, .9, .55, .8), ground=v3(.10, .08, .07), density=.00115,
                 sunlight=v3(.62, .30, .13), amb=v3(.14, .13, .19), key=.13),
    'night': dict(BASE, sun=sundir(330., -38.), moon=sundir(318., 34.), ccol=v3(.21, .20, .40), shade=v3(.21, .20, .40) * .32, fog=v3(.085, .09, .125), night=1., dark=1., starrot=5.76, ground=v3(.02, .02, .03), density=.00145,
                  sunlight=v3(.055, .065, .09), amb=v3(.035, .037, .06), key=.055),
    'rain': dict(BASE, sun=sundir(18., 31.), ccol=v3(.57, .59, .64), shade=v3(.57, .59, .64) * .20, fog=v3(.40, .42, .45), cloud=.945, haze=1.6, sundisc=13., stars=.2, wind=2.5, hazeblend=.75, ground=v3(.12, .12, .12), density=.00245,
                 sunlight=v3(.30, .30, .31), amb=v3(.20, .21, .23), key=.12),
}

STATES['day'] = dict(STATES['noon'], sun=sundir(100., 48.), sunlight=v3(1.50, 1.38, 1.18), amb=v3(.30, .38, .52))
DAY_SKY = (.55, .70, .88); KIT = [None]

# ---------------------------------------------------------------- cameras
def persp(w, h, yaw, pitch, fov):
    y, p = math.radians(yaw), math.radians(pitch); f = v3(math.sin(y) * math.cos(p), math.sin(p), math.cos(y) * math.cos(p)); r = nrm(np.cross(v3(0, 1, 0), f)); u = np.cross(f, r)
    t = math.tan(math.radians(fov) / 2); py, px = np.meshgrid(np.arange(h) + .5, np.arange(w) + .5, indexing='ij')
    return nrm(f + r * (((px / w) * 2 - 1) * t * w / h)[..., None] + u * ((1 - (py / h) * 2) * t)[..., None]), np.stack([px, py], -1), (f, r, u, t)
def pano(w, h, yaw, span, el0, el1):
    py, px = np.meshgrid(np.arange(h) + .5, np.arange(w) + .5, indexing='ij'); az = np.radians(yaw + (px / w - .5) * span); el = np.radians(el1 + (el0 - el1) * py / h)
    return np.stack([np.sin(az) * np.cos(el), np.sin(el), np.cos(az) * np.cos(el)], -1), np.stack([px, py], -1), None

# ---------------------------------------------------------------- a plain skyline of Gothic towers, in azimuth and elevation
def towers(seed=7):
    rng = np.random.default_rng(seed); out = []
    for layer, (n, w0, w1, h0, h1) in enumerate(((26, .9, 2.2, 1.6, 5.5), (16, 1.6, 3.6, 3., 11.), (7, 3., 5.5, 7., 19.))):
        for i in range(n): out.append((layer, rng.uniform(-180, 180), rng.uniform(w0, w1), rng.uniform(h0, h1) * (1.45 if rng.random() < .18 else 1.), int(rng.integers(0, 3)), rng.random()))
    return out
def skyline(d, T0):
    """per pixel: layer on top (-1 none), and a lit-window mask"""
    az = np.degrees(np.arctan2(d[..., 0], d[..., 2])); el = np.degrees(np.arcsin(np.clip(d[..., 1], -1, 1))); lay = np.full(az.shape, -1); win = np.zeros(az.shape)
    for layer, c, w, h, kind, r in T0:
        x = ((az - c + 180) % 360 - 180) / w; ax = np.abs(x); m = ax < 1
        if not m.any(): continue
        body = np.where(ax < .8, .60, .46) * h
        if kind == 0: top = np.maximum(body, np.where(ax < .5, h * (.60 + .40 * (1 - ax / .5)), 0))
        elif kind == 1: top = np.maximum(body * .8, np.where(np.abs(ax - .58) < .30, h * (.55 + .45 * (1 - np.abs(ax - .58) / .30)), 0)); top = np.maximum(top, np.where(ax < .3, h * (.48 + .2 * (1 - ax / .3)), 0))
        else: top = np.maximum(body * 1.25, np.where(ax < .28, h * (.75 + .25 * (1 - ax / .28)), 0))
        top = np.maximum(top, np.where(np.abs(ax - .88) < .09, body + h * .16 * (1 - np.abs(ax - .88) / .09), 0)); inside = m & (el < top) & (el > -1.) & (layer >= lay)
        lay = np.where(inside, layer, lay)
        gx = np.floor((x + 1) * (3 + kind) ); gy = np.floor(el / (h * .09 + .25)); hh = frac(np.sin(gx * 12.9898 + gy * 78.233 + r * 40) * 43758.5453)
        lit = (hh > .62) & (frac((x + 1) * (3 + kind)) > .3) & (frac((x + 1) * (3 + kind)) < .7) & (frac(el / (h * .09 + .25)) > .25) & (frac(el / (h * .09 + .25)) < .8) & (el < body * .92) & (el > .2)
        win = np.where(inside, lit * 1., win)
    return lay, win

# ---------------------------------------------------------------- the crystal islands, painted triangle by triangle
# The same numbers as LookSkyDrift.cs gives the landmark crystal shader: body, deep, light of the core, light through edges.
FAM = ((v3(.13, .055, .34), v3(.022, .008, .07), v3(.62, .22, 1.0), v3(.85, .55, 1.0)), (v3(.028, .21, .25), v3(.006, .045, .08), v3(.12, .85, .90), v3(.55, 1.0, .95)),
       (v3(.40, .12, .028), v3(.08, .015, .008), v3(1.0, .45, .08), v3(1.0, .72, .30)))
CRUST = v3(.085, .08, .12); HEART = (.03, .20); DAYGLOW = .06; CRUST_M = .5
def load_kit(path):
    """the shapes of a kit file (LKM1) in Unity axes: positions, normals, colours, triangles"""
    b = open(path, 'rb').read(); assert b[:4] == b'LKM1'; n, = struct.unpack_from('<i', b, 4); o = 8; out = []; dt = np.dtype([('p', '<f4', 3), ('n', 'i1', 4), ('c', 'u1', 4), ('u', '<f2', 2)])
    for _ in range(n):
        nv, ns = struct.unpack_from('<ii', b, o); o += 8; cnt = 0
        for k in range(ns):
            l, = struct.unpack_from('<i', b, o); o += 4 + l; first, c = struct.unpack_from('<ii', b, o); o += 8; cnt += c
        rec = np.frombuffer(b, dt, nv, o); o += nv * dt.itemsize; I = np.frombuffer(b, '<u4', cnt, o).reshape(-1, 3); o += cnt * 4
        out.append((rec['p'].astype(float), rec['n'][:, :3] / 127., rec['c'] / 255., I))
    return out
def paint_isles(img, depth, proj, eye, U, kit, gain=1., view=1500., clock=0.):
    """a port of the main terms of LookLandmark.shader (skin, crust, edge, light through thin parts, the core at night) with a
    plain sun and sky light standing in for the game's lighting, then the haze of the air"""
    h, w = depth.shape; night = U['night']; sun = nrm(U['sun']) if U['sun'][1] > -.05 else nrm(U['moon']); dim = (1 + 2.5 * U['dark']) ** -.7 * gain; tris = 0
    for i, (shp, fam, size, _, _, _, _, yaw) in enumerate(kit_sky.ISLES):
        P0, N0, C, I = kit[shp]; cy, sy = math.cos(math.radians(yaw)), math.sin(math.radians(yaw)); tris += len(I)
        def rot(A): return np.stack([A[:, 0] * cy + A[:, 2] * sy, A[:, 1], -A[:, 0] * sy + A[:, 2] * cy], 1)
        P = rot(P0 * size) + kit_sky.position(i, view, clock) - v3(0, kit_sky.UNDER[shp] * size, 0); N = rot(N0); sx, sy_, dist = proj(P - eye); body, deep, glowc, rim = FAM[fam]
        for a, b, c in I:
            if not (np.isfinite(sx[[a, b, c]]).all()): continue
            x0, x1 = int(max(0, math.floor(min(sx[a], sx[b], sx[c])))), int(min(w - 1, math.ceil(max(sx[a], sx[b], sx[c])))); y0, y1 = int(max(0, math.floor(min(sy_[a], sy_[b], sy_[c])))), int(min(h - 1, math.ceil(max(sy_[a], sy_[b], sy_[c]))))
            if x1 < x0 or y1 < y0 or (x1 - x0) > w * .6: continue
            n = nrm(N[a]); cen = (P[a] + P[b] + P[c]) / 3; v = nrm(eye - cen); nv = float(n @ v)
            if nv <= 0: continue
            yy, xx = np.mgrid[y0:y1 + 1, x0:x1 + 1] + .5; den = (sy_[b] - sy_[c]) * (sx[a] - sx[c]) + (sx[c] - sx[b]) * (sy_[a] - sy_[c])
            if abs(den) < 1e-9: continue
            l0 = ((sy_[b] - sy_[c]) * (xx - sx[c]) + (sx[c] - sx[b]) * (yy - sy_[c])) / den; l1 = ((sy_[c] - sy_[a]) * (xx - sx[c]) + (sx[a] - sx[c]) * (yy - sy_[c])) / den; l2 = 1 - l0 - l1
            dd = l0 * dist[a] + l1 * dist[b] + l2 * dist[c]; m = (l0 >= 0) & (l1 >= 0) & (l2 >= 0) & (dd < depth[y0:y1 + 1, x0:x1 + 1])
            if not m.any(): continue
            L0, L1, L2 = l0[m], l1[m], l2[m]
            def f(X): return L0 * X[a] + L1 * X[b] + L2 * X[c]
            shade = f(C[:, 0]); edge = sat((f(C[:, 1]) - .56) * 2.6); idv = C[a, 2]; tip = sat(f(C[:, 3]) * 4 - 3); up = f(P0[:, 1]); omy = up * size
            tone = .5 + (idv - .5) * .55
            col = lerp(deep, body, sat(tone + tip * .35 - .12)[:, None]) * (lerp(.70, 1.15, tip) * lerp(.50, 1., shade) * lerp(1., .35, night))[:, None]
            crust = sstep(.15, .75, sat(1.15 - omy / CRUST_M)) * (1 - tip); col = lerp(col, CRUST * .95, (crust * .9)[:, None])
            back = max(float(v @ -nrm(sun + n * .35)), 0.) ** 3; thin = sat(edge * .6 + tip * .5 + (1 - nv) ** 3 * .5) * (1 - crust)
            col = col + (edge * .55 * (1 - crust))[:, None] * body
            through = rim * U['sunlight'] * ((.10 + .55 * back) * thin * lerp(.6, 1., shade))[:, None]
            hh = (sat(up) - kit_sky.UNDER[shp] - HEART[0]) / HEART[1]; band = np.exp(-hh * hh); cleft = sat((.58 - shade) * 3)
            inner = band * (cleft * (.45 + .55 * nv) * 1.05 + nv ** 3 * .14 * .8) + (edge * .20 + tip * tip * .34) * (.30 + .70 * nv)
            inner = inner * (1 - crust) * sstep(0., .30, sat(up)) * lerp(DAYGLOW, 1., night); glow = np.minimum(glowc * dim * inner[:, None], 1.5)
            light = U['sunlight'] * max(float(n @ sun), 0.) + U['amb'] * (.45 + .55 * (n[1] * .5 + .5)); spec = U['sunlight'] * max(float(n @ nrm(sun + v)), 0.) ** 60 * .30
            out = sat(col) * light * lerp(.5, 1., shade)[:, None] + spec * (1 - crust)[:, None] + glow + np.minimum(through, .9)
            keep = np.exp(-(U['density'] * dd[m]) ** 2); cs = max(float(nrm(cen - eye) @ nrm(U['sun'])), 0.); fog = U['fog'] * lerp(v3(1, 1, 1), U['air'][:3], U['air'][3] * cs ** 4); out = lerp(fog, out, keep[:, None])
            sub = img[y0:y1 + 1, x0:x1 + 1]; sub[m] = out; dsub = depth[y0:y1 + 1, x0:x1 + 1]; dsub[m] = dd[m]
    return tris
def isle_gain(state, U, img):
    """the islands' own light is set in the game's units, where the open eye (1 by day, 3.5 on a dark night) brightens the
    picture; here the picture is exposed by its own mean, so that light is scaled to come out as bright as in the game"""
    return 1. if state == 'day' else (1 + 2.5 * U['dark']) / (U['key'] / math.exp(np.log(dot(img, LUM) + 1e-4).mean()))
def unaces(t):
    """the light that the picture shows as the screen colour t (0 to 1, sRGB)"""
    t = np.asarray(t, float); lin = np.where(t <= .04045, t / 12.92, ((t + .055) / 1.055) ** 2.4); lo = np.zeros(3); hi = np.full(3, 20.)
    for _ in range(60):
        mid = (lo + hi) / 2; over = aces(mid) > lin; hi = np.where(over, mid, hi); lo = np.where(over, lo, mid)
    return lo

# ---------------------------------------------------------------- picture
def aces(x): return sat(x * (2.51 * x + .03) / (x * (2.43 * x + .59) + .14))
def save(path, img):
    img = np.where(img <= .0031308, img * 12.92, 1.055 * np.maximum(img, 1e-9) ** (1 / 2.4) - .055); b = (sat(img) * 255 + .5).astype(np.uint8); h, w, _ = b.shape
    raw = b''.join(b'\x00' + b[y].tobytes() for y in range(h))
    def ch(t, dta): return struct.pack('>I', len(dta)) + t + dta + struct.pack('>I', zlib.crc32(t + dta) & 0xffffffff)
    open(path, 'wb').write(b'\x89PNG\r\n\x1a\n' + ch(b'IHDR', struct.pack('>IIBBBBB', w, h, 8, 2, 0, 0, 0)) + ch(b'IDAT', zlib.compress(raw, 6)) + ch(b'IEND', b''))
def render(state, T, cam, w, h, sights=True, old=False, ss=2, towers0=None):
    U = dict(STATES[state]); U['sights'] = (1. if sights and not old else 0., U['time']); W, H = w * ss, h * ss; eye = v3(6.56, 1.65, 10.12)
    if cam[0] == 'persp':
        d, px, (f, r, u, t) = persp(W, H, cam[1], cam[2], cam[3])
        def proj(rel):
            z = rel @ f; ok = z > 1.; x = (rel @ r) / np.where(ok, z, 1.) / (t * W / H); y = (rel @ u) / np.where(ok, z, 1.) / t
            return np.where(ok, (x + 1) * .5 * W, np.nan), np.where(ok, (1 - y) * .5 * H, np.nan), np.linalg.norm(rel, axis=-1)
    else:
        d, px, _ = pano(W, H, cam[1], cam[2], cam[3], cam[4])
        def proj(rel):
            az = np.degrees(np.arctan2(rel[:, 0], rel[:, 2])); el = np.degrees(np.arcsin(rel[:, 1] / np.linalg.norm(rel, axis=-1))); da = (az - cam[1] + 180) % 360 - 180; ok = np.abs(da) < cam[2] / 2
            return np.where(ok, (da / cam[2] + .5) * W, np.nan), np.where(ok, (cam[4] - el) / (cam[4] - cam[3]) * H, np.nan), np.linalg.norm(rel, axis=-1)
    up = np.stack([d[..., 0], np.abs(d[..., 1]), d[..., 2]], -1); img = sky(nrm(up), U, T, px / ss, old); depth = np.full((H, W), 1e9)
    if state == 'day': img = np.broadcast_to(unaces(DAY_SKY), img.shape).copy()   # a plain bright day sky, the colour of a photograph
    if sights and not old and state != 'rain': print('   islands', paint_isles(img, depth, proj, eye, U, KIT[0], isle_gain(state, U, img)), 'triangles', flush=True)   # in rain they have risen out of sight (SkyDriftRules.RainRise)
    # skyline and ground: plain stand-ins, the ground mirrors what stands above it when it is wet
    lay, win = skyline(up, towers0); day = sat(nrm(U['sun'])[1] * 5 + .35); stone = v3(.30, .28, .25) * (U['sunlight'] * .45 + U['amb'])
    hazek = (.72, .42, .12); lampcol = v3(2.2, 1.25, .5) * (.9 if state != 'noon' else 0.)
    b = lay >= 0; hk = np.choose(np.maximum(lay, 0), hazek)[..., None]; bcol = lerp(stone * .75, U['fog'], hk) + lampcol * (win * (1 - hk[..., 0]))[..., None]
    img = np.where(b[..., None], bcol, img)
    below = d[..., 1] < 0; wet = .85 if state == 'rain' else .06; el = np.abs(d[..., 1]); fres = .04 + .96 * (1 - el) ** 5; dist = 1.65 / np.maximum(el, 1e-4); keep = np.exp(-(U['density'] * 2.2 * np.minimum(dist, 4000)) ** 2)
    rough = frac(np.sin(np.floor(d[..., 0] / np.maximum(el, 1e-3) * 1.2) * 12.9898 + np.floor(d[..., 2] / np.maximum(el, 1e-3) * 1.2) * 78.233) * 43758.5453)
    gcol = stone * (.55 + .2 * rough)[..., None] * (1 - wet * .45); mirror = img * sat(fres * (1.6 if wet > .5 else .12) + wet * .10 * rough)[..., None]
    gr = lerp(np.broadcast_to(U['fog'], img.shape), gcol * (1 - sat(fres)[..., None] * wet) + mirror, keep[..., None]); img = np.where(below[..., None], gr, img)
    img = img.reshape(h, ss, w, ss, 3).mean((1, 3)); lum = dot(img, LUM); expo = 1. if state == 'day' else U['key'] / math.exp(np.log(lum + 1e-4).mean()); print('  ', state, 'exposure', round(expo, 2), flush=True)
    return aces(img * expo)

if __name__ == '__main__':
    a = sys.argv[sys.argv.index('--') + 1:]; out = a[0]; tag = a[1] if len(a) > 1 and not a[1].startswith('+') else 'r1'; sights = '+nosights' not in a; os.makedirs(out, exist_ok=True)
    want = [x[1:] for x in a if x.startswith('+') and x != '+nosights']; T = Tex(512); tw = towers(); KIT[0] = load_kit(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets', 'NeonSyndicate', 'Resources', 'Look', 'Kit', kit_sky.FILE))
    STATES['day']['fog'] = unaces((.64, .76, .87))
    great = ('persp', 33., 22., 56.); wide = ('persp', 205., 24., 56.); tele = ('persp', 20., 24.5, 17.)
    shots = (('day', 'day', great), ('dusk', 'dusk', great), ('night', 'night', great), ('day_near', 'day', tele), ('dusk_near', 'dusk', tele), ('night_near', 'night', tele), ('day_wide', 'day', wide), ('dusk_round', 'dusk', ('pano', 75., 170., -4., 52.)), ('night_wide', 'night', wide), ('rain', 'rain', ('persp', 352., 9., 55.)))
    for name, st, cam in shots:
        if want and name not in want: continue
        big = cam[0] == 'pano'; save(os.path.join(out, 'sky_%s_%s%s.png' % (tag, name, '' if sights else '_nosights')), render(st, T, cam, 1700 if big else 1280, 560 if big else 720, sights, towers0=tw)); print('PICTURE', name, flush=True)
    print('DONE', flush=True)
