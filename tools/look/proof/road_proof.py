"""Proof pictures of the road stone (numpy, no Unity): the pattern of road_pattern.py under a simple sun, sky, lamps and rain.
Run: python road_proof.py <folder for the pictures> [surfaces folder]"""
import sys, os
import numpy as np
from PIL import Image
import road_pattern as rp
from road_pattern import sat, lerp, smooth, frac

OUT = sys.argv[1] if len(sys.argv) > 1 else "."
SURF = sys.argv[2] if len(sys.argv) > 2 else "C:/games/NeonSyndicate_LookRevamp/Assets/NeonSyndicate/Resources/Look/Surfaces"
W, H = 1280, 720

def load(name):
    t = np.asarray(Image.open(os.path.join(SURF, name)).convert("RGB").resize((512, 512), Image.LANCZOS)).astype(np.float32) / 255.0
    t = t ** 2.2
    return t / t.reshape(-1, 3).mean(0)
SCAN = load("StoneTrim_C.jpg")
SCAN_LOW = SCAN.reshape(64, 8, 64, 8, 3).mean((1, 3))

def tex(u, v, fw):
    """The scan at u v (in tiles); far away the small copy."""
    hi = SCAN[(np.floor(frac(v) * 512).astype(int)) % 512, (np.floor(frac(u) * 512).astype(int)) % 512]
    lo = SCAN_LOW[(np.floor(frac(v) * 64).astype(int)) % 64, (np.floor(frac(u) * 64).astype(int)) % 64]
    k = sat((fw * 512 - 0.7) / 6.0)[..., None]
    return hi * (1 - k) + (lo * 0.5 + 0.5) * k

def shade(view):
    cam = np.array(view['cam'], float); at = np.array(view['at'], float); fov = view.get('fov', 55.0)
    f = at - cam; f /= np.linalg.norm(f); r = np.cross([0, 1, 0], f); r /= np.linalg.norm(r); u = np.cross(f, r)
    t = np.tan(np.radians(fov) * 0.5)
    px = (np.arange(W) + 0.5) / W * 2 - 1; py = 1 - (np.arange(H) + 0.5) / H * 2
    PX, PY = np.meshgrid(px * t * W / H, py * t)
    d = f[None, None, :] + PX[..., None] * r + PY[..., None] * u
    d /= np.linalg.norm(d, axis=2, keepdims=True)
    hit = d[..., 1] < -1e-4
    tt = np.where(hit, -cam[1] / np.minimum(d[..., 1], -1e-4), 1e5)
    wx = cam[0] + d[..., 0] * tt; wz = cam[2] + d[..., 2] * tt
    fwx = np.abs(np.gradient(wx, axis=1)) + np.abs(np.gradient(wx, axis=0)); fwz = np.abs(np.gradient(wz, axis=1)) + np.abs(np.gradient(wz, axis=0))
    S = view['scene']; hw = S['hw']; P = S
    fam = rp.FAMILY[S.get('family', 3)]
    night = view.get('night', 0.0); wet = view.get('wet', 0.0)
    # which thing lies where
    zj = S.get('junction', None); hj = S.get('cross_hw', hw)
    o = rp.road(wx, wz, wx, wz, fwx, fwz, P)
    def put(mask, q):
        for k in ('tone', 'joint', 'mean', 'su', 'sv', 'smooth', 'h', 'brass', 'crystal', 'facet', 'zone', 'gone', 'rut', 'dish'):
            setattr(o, k, np.where(mask, getattr(q, k), getattr(o, k)))
    kind_other = np.zeros_like(wx)                                  # 0 road, 1 pavement, 2 grass
    if zj is not None:
        injz = np.abs(wz - zj) < hj
        P2 = dict(S); P2.update(S.get('cross', {}))
        cross = rp.road(wz - zj, wx, wx, wz, fwz, fwx, P2)
        cross.su, cross.sv = cross.sv, cross.su
        put(injz & (np.abs(wx) >= hw), cross)
        jn = rp.junction(wx, wz - zj, hw, hj, np.maximum(fwx, fwz), P)
        put(injz & (np.abs(wx) < hw), jn)
        if S.get('crossings', True):
            for sgn in (-1.0, 1.0):
                tloc = (wz - zj) * sgn - hj - 0.4
                m = (tloc > 0) & (tloc < 3.4) & (np.abs(wx) < hw)
                put(m, rp.crossing(wx, tloc, 3.4, fwx, fwz, P))
                tloc = wx * sgn - hw - 0.4
                m = (tloc > 0) & (tloc < 3.4) & injz
                c = rp.crossing(wz - zj, tloc, 3.4, fwz, fwx, P); c.su, c.sv = c.sv, c.su
                put(m, c)
        onroad = (np.abs(wx) < hw) | injz
    else:
        onroad = np.abs(wx) < hw
    side = S.get('side', 'pavement')
    # the stone itself
    off = o.h
    micro = tex(wx / 1.7 + off * 5.3, wz / 1.7 + frac(off * 3.7) * 4.1, np.maximum(fwx, fwz) / 1.7)
    micro = lerp(micro.mean(2, keepdims=True), micro, 0.55)
    micro = 1.0 + (micro - 1.0) * 1.5
    col = rp.STONE * micro * o.tone[..., None]
    col = col * (1.0 - 0.7 * o.mean[..., None])
    col = lerp(col, rp.JOINT * (1.0 + 0.0 * col), (o.joint * 0.9)[..., None])
    n1 = rp.vnoise(wx / 13.0, wz / 13.0); n2 = rp.vnoise(wx / 61.0 + 3.7, wz / 61.0)
    col = col * (1.0 + 0.9 * (n1 * 0.20 + n2 * 0.26))[..., None]      # LookWeathering macro
    col = col * lerp(np.array([0.93, 0.98, 1.05]), np.array([1.08, 1.0, 0.88]), sat(n2 * 0.7 + 0.5)[..., None])
    smoothv = o.smooth * (1.0 - 0.5 * o.joint)
    metal = np.zeros_like(wx)
    # sand and grass where setts are gone
    g = o.gone[..., None]
    gr = sat(rp.vnoise(wx / 0.9, wz / 0.9) * 1.5 + rp.vnoise(wx / 5.0, wz / 5.0) + S.get('green', 0.0))[..., None]
    earth = lerp(rp.SAND * (0.85 + 0.3 * rp.vnoise(wx / 0.35, wz / 0.35)[..., None] * 0.5), rp.GRASS, gr * 0.8)
    col = lerp(col, earth, g); smoothv = smoothv * (1 - o.gone * 0.8)
    # brass and crystal
    b = o.brass[..., None]
    col = lerp(col, rp.BRASS * (0.75 + 0.35 * micro.mean(2, keepdims=True)), b); metal = lerp(metal, 0.9, o.brass); smoothv = lerp(smoothv, 0.68, o.brass)
    c = o.crystal[..., None]
    fac = (0.55 + 0.15 * o.facet)[..., None]
    col = lerp(col, fam * 0.20 * fac, c); smoothv = lerp(smoothv, 0.92, o.crystal)
    eye = 1.0 + 2.5 * night
    emis = fam * c * fac * (0.10 + 0.9 * night) * eye ** -0.7
    slope = 0.75
    nx = -o.su * slope * (1 - o.gone); nz = -o.sv * slope * (1 - o.gone)
    nx = nx + np.sign(wx) * o.dish * 0.10
    # pavement or grass beside the road
    if side == 'pavement':
        pv = rp.bond(wx, wz, 0.9, 0.6, fwx, fwz, 71.0, jw=0.008)
        pcol = np.array([0.50, 0.495, 0.485]) * tex(wx / 3.4, wz / 3.4, np.maximum(fwx, fwz) / 3.4) * (0.9 + 0.2 * pv.h[..., None]) * (1 - 0.7 * pv.joint[..., None])
        kerb = (np.abs(np.abs(wx) - hw) < 0.16) if zj is None else ((np.abs(np.abs(wx) - hw) < 0.16) & ~injz) | ((np.abs(np.abs(wz - zj) - hj) < 0.16) & (np.abs(wx) > hw))
        pcol = np.where(kerb[..., None], np.array([0.56, 0.54, 0.50]) * micro, pcol)
    else:
        gn = rp.vnoise(wx / 0.5, wz / 0.5) * 0.5 + rp.vnoise(wx / 7.0, wz / 7.0) * 0.5
        pcol = lerp(np.array([0.16, 0.26, 0.07]), np.array([0.36, 0.33, 0.14]), sat(gn + 0.4)[..., None]) * np.ones_like(col)
    notroad = ~onroad
    col = np.where(notroad[..., None], pcol, col); smoothv = np.where(notroad, 0.2, smoothv); metal = np.where(notroad, 0, metal)
    emis = np.where(notroad[..., None], 0, emis); nx = np.where(notroad, 0, nx); nz = np.where(notroad, 0, nz)
    # the lit kerb channel that is there already (teal seam on one side)
    if S.get('conduit', True) and side == 'pavement':
        cd = cover = rp.cover(0.06 - np.abs(wx - (-(hw - 0.6))), fwx) * (onroad if zj is None else (onroad & ~injz))
        body = rp.cover(0.175 - np.abs(wx - (-(hw - 0.6))), fwx) * (onroad if zj is None else (onroad & ~injz))
        col = lerp(col, np.array([0.05, 0.06, 0.07]), body[..., None])
        emis = emis + rp.FAMILY[1] * cd[..., None] * (0.5 + 1.6 * night) * eye ** -0.7
    # rain: dark pores, a film of water, pools in the hollows
    pool = np.zeros_like(wx)
    if wet > 0:
        hollow = rp.vnoise(wx / 3.8 + 5.0, wz / 3.8) * 0.55 + n1 * 0.45 + o.dish * 0.5 + (o.zone == 1) * 0.12
        pool = smooth(0.18, 0.34, hollow + 0.18) * wet * onroad
        damp = sat(wet + pool)
        col = col * lerp(1.0, 0.52, damp * (1 - metal))[..., None]
        smoothv = lerp(smoothv, lerp(np.maximum(smoothv, 0.62), 0.93, pool), damp)
        nx = nx * (1 - pool); nz = nz * (1 - pool)
    N = np.stack([nx, np.ones_like(nx), nz], 2); N /= np.linalg.norm(N, axis=2, keepdims=True)
    V = -d
    # light
    sun = np.array(view['sun'], float); sun /= np.linalg.norm(sun); sunc = np.array(view['sunc'], float); amb = np.array(view['amb'], float)
    def brdf(L, Lc):
        ndl = sat((N * L).sum(2))[..., None]
        Hh = L + V; Hh /= np.linalg.norm(Hh, axis=2, keepdims=True)
        ndh = sat((N * Hh).sum(2)); vdh = sat((V * Hh).sum(2))
        a = np.maximum((1 - smoothv) ** 2, 0.002); p = 2.0 / (a * a) - 2.0
        F0 = lerp(np.full(3, 0.04), col, metal[..., None])
        F = F0 + (1 - F0) * ((1 - vdh) ** 5)[..., None]
        spec = F * (np.minimum((p + 2) / 8.0 * ndh ** p, 400.0))[..., None]
        return (col * (1 - metal[..., None]) + spec) * ndl * Lc
    out = brdf(np.broadcast_to(sun, d.shape), sunc) + col * (1 - metal[..., None]) * amb
    # sky mirrored in polished and wet stone
    R = d - 2 * (d * N).sum(2, keepdims=True) * N
    def sky(dir_):
        up = sat(dir_[..., 1])[..., None]
        hz = np.array(view['horizon'], float); zn = np.array(view['zenith'], float)
        s = lerp(hz, zn, up ** 0.5)
        sd = sat((dir_ * sun).sum(2))[..., None]
        return s + sunc * 0.25 * sd ** 24
    ndv = sat((N * V).sum(2))[..., None]
    F0 = lerp(np.full(3, 0.04), col, metal[..., None])
    Fr = F0 + (np.maximum(smoothv[..., None], F0) - F0) * (1 - ndv) ** 5
    out = out + sky(R) * Fr * (smoothv ** 2)[..., None] * 1.0
    # lamps along the kerbs (the real lights of the game stand there already)
    lamps = view.get('lamps', None)
    glow = np.zeros_like(out)
    if lamps is not None:
        for (lx, ly, lz, lc) in lamps:
            Lv = np.array([lx, ly, lz]) - np.stack([wx, np.zeros_like(wx), wz], 2)
            dist = np.linalg.norm(Lv, axis=2, keepdims=True); Lv = Lv / dist
            fall = 1.0 / (1.0 + (dist / 3.0) ** 2) * sat(1 - dist / 38.0) ** 2
            out = out + brdf(Lv, np.array(lc) * fall * 14.0)
            # the lamp crystal itself, as a soft dot in the picture
            rel = np.array([lx, ly, lz]) - cam; zc = rel @ f
            if zc > 0.5:
                sx = (rel @ r) / zc / (t * W / H); sy = (rel @ u) / zc / t
                dd = np.sqrt(((PX / (t * W / H)) - sx) ** 2 * (W / H) ** 2 + ((PY / t) - sy) ** 2)
                glow += np.array(lc)[None, None, :] * (np.exp(-(dd * zc / 0.22) ** 2) * 2.0 + np.exp(-(dd * zc / 1.1) ** 2) * 0.12)[..., None]
    out = out + emis * 3.0
    # haze and sky
    dist = np.where(hit, tt, 1e5)[..., None]
    fogc = np.array(view['horizon'], float)
    keep = np.exp(-dist * view.get('fog', 0.0016))
    out = out * keep + fogc * (1 - keep)
    out = np.where(hit[..., None], out, sky(d))
    out = out + glow
    out = out * view.get('expose', 1.0) * (eye if night > 0 else 1.0)
    out = (out * (2.51 * out + 0.03)) / (out * (2.43 * out + 0.59) + 0.14)       # filmic curve
    img = (sat(out) ** (1 / 2.2) * 255).astype(np.uint8)
    Image.fromarray(img).save(os.path.join(OUT, view['name'] + ".png"))
    print("wrote", view['name'])

DAY = dict(sun=(0.35, 0.80, 0.30), sunc=(1.55, 1.45, 1.28), amb=(0.20, 0.25, 0.34), horizon=(0.50, 0.60, 0.74), zenith=(0.12, 0.24, 0.52), expose=0.62)
DUSK = dict(sun=(-0.55, 0.16, 0.80), sunc=(1.5, 0.78, 0.38), amb=(0.13, 0.12, 0.21), horizon=(0.80, 0.42, 0.26), zenith=(0.10, 0.10, 0.28), expose=0.6, night=0.45)
NIGHT = dict(sun=(0.3, 0.7, -0.4), sunc=(0.05, 0.07, 0.12), amb=(0.012, 0.014, 0.026), horizon=(0.02, 0.022, 0.045), zenith=(0.006, 0.007, 0.02), expose=0.9, night=1.0)
STREET = dict(hw=6.1, lanes=1, med=0.0, lw=3.5, kind=0, junction=62.0, cross_hw=7.5, cross=dict(hw=7.5, lanes=2, med=1.0, kind=1), family=3)
AVENUE = dict(hw=7.5, lanes=2, med=1.0, lw=3.5, kind=1, family=0)
COUNTRY = dict(hw=5.0, lanes=1, med=0.0, lw=3.5, kind=4, side='grass', green=0.2, family=1, conduit=False)
HIGH = dict(hw=13.0, lanes=3, med=2.0, lw=3.7, kind=3, side='grass', family=2, conduit=False)
def lamps(hw, n=7, c=(1.0, 0.72, 0.38)):
    return [(s * (hw + 1.2 - 2.15), 7.2, 12.0 + i * 30.0 + (15 if s > 0 else 0), c) for i in range(n) for s in (-1, 1)]

VIEWS = [
    dict(name="01_driver_day", cam=(1.75, 2.1, 0), at=(1.75, 0.6, 30), scene=STREET, **DAY),
    dict(name="02_driver_dusk", cam=(1.75, 2.1, 0), at=(1.75, 0.6, 30), scene=STREET, lamps=lamps(6.1), **DUSK),
    dict(name="03_driver_wet_night", cam=(1.75, 2.1, 0), at=(1.75, 0.6, 30), scene=STREET, lamps=lamps(6.1), wet=1.0, **NIGHT),
    dict(name="04_pavement_day", cam=(8.2, 1.7, 30), at=(0.5, 0.0, 41), scene=STREET, **DAY),
    dict(name="05_pavement_night", cam=(8.2, 1.7, 30), at=(0.5, 0.0, 41), scene=STREET, lamps=lamps(6.1), **NIGHT),
    dict(name="06_junction_40m", cam=(0.5, 40, 44), at=(0, 0, 62), scene=STREET, fov=50, **DAY),
    dict(name="07_country_road", cam=(1.4, 1.9, 0), at=(1.2, 0.5, 26), scene=COUNTRY, **DAY),
    dict(name="08_far_200m", cam=(1.75, 2.1, -200), at=(1.75, 1.0, 0), scene=dict(AVENUE), fov=30, **DAY),
    dict(name="09_avenue_air", cam=(-30, 60, 0), at=(0, 0, 45), scene=AVENUE, **DAY),
    dict(name="10_highway_day", cam=(5.5, 2.1, 0), at=(5.0, 0.6, 30), scene=HIGH, **DAY),
]
if __name__ == "__main__":
    only = sys.argv[3:] if len(sys.argv) > 3 else None
    for v in VIEWS:
        if only and not any(v['name'].startswith(o) for o in only): continue
        shade(v)
