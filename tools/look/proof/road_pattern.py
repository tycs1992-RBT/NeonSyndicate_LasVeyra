"""The road stone pattern of LookRoad.shader, written once more in numpy (same maths, same numbers, same names),
so the pattern can be judged in pictures without Unity. Units are metres. Used by road_proof.py."""
import numpy as np

def frac(a): return a - np.floor(a)
def sat(a): return np.clip(a, 0.0, 1.0)
def lerp(a, b, t): return a + (b - a) * t
def smooth(e0, e1, x):
    t = sat((x - e0) / (e1 - e0)); return t * t * (3 - 2 * t)

def hash2(px, py):
    """LookHash of LookCommon.hlsl."""
    x = frac(px * 0.1031); y = frac(py * 0.1030)
    d = x * (y + 33.33) + y * (x + 33.33)
    x = x + d; y = y + d
    return frac((x + y) * x)

def vnoise(x, y):
    """Smooth value noise -1..1 (stands in for one channel of the game's 3D noise texture)."""
    ix = np.floor(x); iy = np.floor(y); fx = x - ix; fy = y - iy
    fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy)
    a = hash2(ix, iy); b = hash2(ix + 1, iy); c = hash2(ix, iy + 1); d = hash2(ix + 1, iy + 1)
    return (lerp(lerp(a, b, fx), lerp(c, d, fx), fy)) * 2 - 1

def cover(d, fw):
    """Share of a pixel of width fw that lies inside an edge at signed distance d (positive is inside)."""
    return sat(d / np.maximum(fw, 1e-5) + 0.5)

class Cell:
    pass

def bond(u, v, cu, cv, fwu, fwv, seed, jw=0.007, jit=0.0):
    """Stones in courses: courses run along u, each course shifted by its own amount and cut to its own stone length
    (jit), so no two courses match. Returns the joint share, the slope of the stone's edge along u and v, and one number
    per stone."""
    j = np.floor(v / cv)
    hj = hash2(j + seed, j * 0.37 + 1.7)
    cu = cu * (1.0 + jit * (hash2(j * 1.3 + 7.7, seed) - 0.5))
    uu = u / cu + hj * 7.0
    i = np.floor(uu)
    fu = (uu - i - 0.5) * cu; fv = (v / cv - j - 0.5) * cv
    h = hash2(i + seed * 3.1, j + 17.0 + seed)
    du = cu * 0.5 - np.abs(fu); dv = cv * 0.5 - np.abs(fv)
    # worn corners: the joint is wider where two joints meet
    jw2 = jw + 0.012 * sat(1.0 - np.maximum(du, dv) / 0.035)
    visu = sat(1.6 - fwu / (cu * 0.5)); visv = sat(1.6 - fwv / (cv * 0.5))
    ju = (1 - cover(du - jw2, fwu)) * visu
    jv = (1 - cover(dv - jw2, fwv)) * visv
    joint = np.maximum(ju, jv)
    mean = (1 - visu) * (2 * jw / cu) + (1 - visv) * (2 * jw / cv)       # what the joints darken once they are too small to see
    bev = 0.03
    su = np.where((du < dv) & (du < jw + bev), -np.sign(fu), 0.0) * visu + (h - 0.5) * 0.14 * visu
    sv = np.where((dv <= du) & (dv < jw + bev), -np.sign(fv), 0.0) * visv + (frac(h * 7.3) - 0.5) * 0.14 * visv
    c = Cell(); c.joint = joint; c.mean = mean; c.h = h; c.su = su; c.sv = sv; c.i = i; c.j = j
    return c

def lozenge(dx, dz, ax, az, fw):
    """A flat cut crystal lozenge (rhombus) with a brass collar. Returns crystal share, brass share, facet number."""
    r = np.abs(dx) / ax + np.abs(dz) / az
    k = fw / np.minimum(ax, az)
    cr = cover(1.0 - r, k); br = cover(1.28 - r, k) - cr
    facet = (dx > 0) * 1.0 + (dz > 0) * 2.0
    return cr, sat(br), facet

STONE = np.array([0.62, 0.545, 0.43])        # pale worn stone (the bridge masonry)
JOINT = np.array([0.20, 0.175, 0.14])
BRASS = np.array([0.74, 0.55, 0.26])
SAND = np.array([0.50, 0.40, 0.27])
GRASS = np.array([0.20, 0.27, 0.10])
FAMILY = {  # deep colours of the four families (Ember, Storm, Void, Glass)
    0: np.array([1.0, 0.33, 0.06]), 1: np.array([0.12, 0.86, 0.78]), 2: np.array([0.50, 0.20, 1.0]), 3: np.array([0.30, 0.66, 1.0])}

def pick(P, name, default):
    return P[name] if name in P else default

def road(x, z, wx, wz, fwx, fwz, P):
    """One road strip. x across (0 in the middle), z along, wx wz world place (for variation), fw pixel size in metres.
    P: hw half width, lanes per side, med median width, lw lane width, kind 0 street 1 avenue 2 boulevard 3 highway 4 country."""
    hw = P['hw']; lanes = P['lanes']; med = P['med']; lw = P['lw']; kind = P['kind']
    rural = kind == 4
    big = 1.6 if kind == 3 else (1.2 if rural else 1.0)
    ax = np.abs(x)
    n1 = vnoise(wx / 3.25, wz / 3.25); n2 = vnoise(wx / 1.6 + 9.0, wz / 1.6 + 4.0); n3 = vnoise(wx / 15.0 + 3.0, wz / 15.0)
    n4 = vnoise(wx / 0.8 + 2.0, wz / 0.8 + 7.0)
    o = Cell()
    # --- setts between and beside the tracks: courses across the road, hand laid (they wander a little)
    zz = z + 0.05 * n1 + 0.02 * n2
    s = bond(x + 0.03 * n2, zz, 0.26 * big, 0.17 * big, fwx, fwz, 1.0, jit=0.35)
    tone = 0.80 + 0.34 * s.h * s.h + 0.12 * (s.h > 0.93) - 0.14 * (s.h < 0.06); smoothv = 0.22 + 0.1 * s.h; joint = s.joint; mean = s.mean; su = s.su; sv = s.sv; hsh = s.h
    nx_from_u = True
    # a repair every now and then: a field of other, darker or paler setts
    patch = smooth(0.42, 0.5, n3 * 0.6 + n1 * 0.25 + 0.18)
    tone = tone * lerp(1.0, 0.86 + 0.2 * hash2(np.floor(wx / 7.0), np.floor(wz / 7.0)), patch)
    zone = np.zeros_like(x)
    # --- standing strip of a street: the same setts laid on the slant
    if kind == 0:
        park = (ax > lw + 0.09) & (ax < hw - 0.95)
        r2 = 0.70710678
        fwd = (fwx + fwz) * r2
        d = bond((x + z) * r2, (x - z) * r2 + 0.04 * n1, 0.26, 0.17, fwd, fwd, 7.0, jit=0.35)
        tone = np.where(park, 0.82 + 0.24 * d.h, tone); joint = np.where(park, d.joint, joint); mean = np.where(park, d.mean, mean)
        su = np.where(park, (d.su + d.sv) * r2, su); sv = np.where(park, (d.su - d.sv) * r2, sv); hsh = np.where(park, d.h, hsh)
    # --- the wheel tracks: one per lane, two rows of long slabs polished dark by hover keels
    lane = np.clip(np.floor((ax - med * 0.5) / lw), 0, lanes - 1)
    cx = med * 0.5 + (lane + 0.5) * lw
    tx = ax - cx
    if not rural:
        intrack = np.abs(tx) < 0.62
        t = bond(z, tx + 0.62, 2.1 * big, 0.62, fwz, fwx, 3.0 + lane, jw=0.006, jit=0.5)
        keel = 0.5 + 0.5 * vnoise(wx / 0.21, wz / 6.0)              # long scuffs along the way
        ttone = (0.50 + 0.12 * t.h) * (0.93 + 0.14 * keel) * (1.0 - 0.10 * smooth(0.45, 0.0, np.abs(tx)))
        tone = np.where(intrack, ttone, tone); joint = np.where(intrack, t.joint, joint); mean = np.where(intrack, t.mean, mean)
        su = np.where(intrack, t.sv * np.sign(x), su); sv = np.where(intrack, t.su, sv); hsh = np.where(intrack, t.h, hsh)
        smoothv = np.where(intrack, 0.50 + 0.14 * keel, smoothv)
        zone = np.where(intrack, 1.0, zone)
    else:
        # country road: ruts instead of slabs, setts missing, sand and grass between them
        rut = smooth(0.20, 0.05, np.abs(np.abs(tx) - 0.62) + 0.05 * n2)
        ragged = hw - 0.9 - 0.8 * (n1 * 0.5 + 0.5) - 0.3 * n2
        gone = sat((n3 * 0.7 + n1 * 0.5 + (hsh - 0.5) * 0.7 + rut * 0.55 + smooth(ragged - 0.9, ragged, ax) * 1.4 - 0.52) * 10.0)
        gone = np.maximum(gone, (ax > ragged) * 1.0)
        tone = tone * (1.0 - 0.25 * rut) * 0.94
        o.gone = gone; o.rut = rut
    # --- lane courses: one pale stretcher course between two lanes of a side (and beside a street's standing strip)
    if lanes > 1 or kind == 0:
        k = np.clip(np.round((ax - med * 0.5) / lw), 1, lanes if kind == 0 else lanes - 1)
        dv_ = ax - (med * 0.5 + k * lw)
        inl = np.abs(dv_) < 0.085
        c = bond(z, dv_ + 0.085, 0.62, 0.17, fwz, fwx, 11.0, jit=0.3)
        tone = np.where(inl, 1.14 + 0.12 * c.h, tone); joint = np.where(inl, c.joint, joint); mean = np.where(inl, c.mean, mean)
        su = np.where(inl, 0.0, su); sv = np.where(inl, c.su, sv); smoothv = np.where(inl, 0.3, smoothv); zone = np.where(inl, 2.0, zone)
        # a small square crystal stud every 7 m
        zc = (np.floor(z / 7.0) + 0.5) * 7.0
        stud = cover(0.055 - np.maximum(np.abs(dv_), np.abs(z - zc)), np.maximum(fwx, fwz)) * (kind != 4)
    else:
        stud = np.zeros_like(x)
    # --- the middle: a pale band of long stones, a brass strip, a cut crystal lozenge every 9 m
    mid = np.maximum(med * 0.5, 0.20)
    inm = ax < mid
    c = bond(z, x + mid, 0.78, max(mid * 2 / max(1, round(mid * 2 / 0.3)), 0.2), fwz, fwx, 13.0, jit=0.3)
    tone = np.where(inm, (1.0 if rural else 1.16) + 0.12 * c.h, tone); joint = np.where(inm, c.joint, joint); mean = np.where(inm, c.mean, mean)
    su = np.where(inm, c.sv, su); sv = np.where(inm, c.su, sv); smoothv = np.where(inm, 0.3, smoothv); zone = np.where(inm, 2.0, zone)
    sx = 0.0 if med < 0.5 else med * 0.5 - 0.07                    # one strip in the middle, or one on each rim of a median
    brass = cover(0.028 - np.abs(ax - sx), fwx)
    step = 18.0 if rural else 9.0
    zc = (np.floor(z / step) + 0.5) * step
    cr, br, facet = lozenge(x, z - zc, 0.13, 0.42, np.maximum(fwx, fwz * 0.31))
    if med > 1.5: cr = cr * 0; br = br * 0                          # a wide median is planted or walled: nothing to inlay
    if rural:
        left = smooth(-0.1, 0.25, n3 + 0.3 * n1)                   # most of the old brass is gone
        brass = brass * left; cr = cr * (hash2(np.floor(z / step), 3.0) > 0.45); br = br * left
    # --- the gutter: three courses of long stones along the kerb, dished and damp
    e = hw - ax
    ine = (e < 0.95) & (not rural)
    g = bond(z, e, 0.95, 0.3167, fwz, fwx, 19.0, jit=0.3)
    dish = smooth(0.95, 0.3, e)
    tone = np.where(ine, (0.60 + 0.14 * g.h) * (1.0 - 0.18 * dish), tone); joint = np.where(ine, g.joint, joint); mean = np.where(ine, g.mean, mean)
    su = np.where(ine, -g.sv * np.sign(x) + 0.25 * dish * np.sign(x) * 0, su); sv = np.where(ine, g.su, sv)
    smoothv = np.where(ine, 0.34, smoothv); zone = np.where(ine, 3.0, zone); hsh = np.where(ine, g.h, hsh)
    if rural: joint = joint * (1 - o.gone); brass = brass * (1 - o.gone); br = br * (1 - o.gone)
    o.tone = tone; o.joint = joint; o.mean = mean; o.su = su; o.sv = sv; o.smooth = smoothv; o.h = hsh
    o.brass = sat(brass + br); o.crystal = sat(cr + stud); o.facet = facet; o.zone = zone
    o.dish = np.where(ine, dish, 0.0)
    if not rural: o.gone = np.zeros_like(x); o.rut = np.zeros_like(x)
    return o

def junction(x, z, hx, hz, fw, P):
    """Where ways meet: a rim course, rings of setts, a star of polished slabs with a crystal at its heart."""
    r = np.sqrt(x * x + z * z) + 1e-5
    a = np.arctan2(z, x)
    R = min(hx, hz) - 0.9
    o = Cell()
    n1 = vnoise(x / 3.25 + 31.0, z / 3.25 + 11.0)
    # rings of setts round the middle; beyond the great ring plain courses
    arc = a * r
    ring = bond(a * np.floor(r / 0.17 + 1.0) * 0.17 * 1.0, r + 0.03 * n1, 0.26, 0.17, fw, fw, 23.0, jit=0.35)
    plain = bond(x, z + 0.05 * n1, 0.26, 0.17, fw, fw, 29.0, jit=0.35)
    inr = r < R
    tone = np.where(inr, 0.88 + 0.26 * ring.h, 0.86 + 0.26 * plain.h)
    joint = np.where(inr, ring.joint, plain.joint); mean = np.where(inr, ring.mean, plain.mean); hsh = np.where(inr, ring.h, plain.h)
    ca = np.cos(a); sa = np.sin(a)
    su = np.where(inr, ring.sv * ca - ring.su * sa, plain.su); sv = np.where(inr, ring.sv * sa + ring.su * ca, plain.sv)
    smoothv = 0.22 + 0.1 * hsh
    zone = np.zeros_like(x)
    # the great ring: a band of long curved slabs with a brass strip on its inner edge
    band = (r > R - 0.5) & inr
    seg = np.floor(a / 6.2831853 * 24.0 + 0.5 * 0)
    fa = (frac(a / 6.2831853 * 24.0) - 0.5) * (6.2831853 / 24.0) * r
    dj = (6.2831853 / 24.0) * r * 0.5 - np.abs(fa)
    bj = (1 - cover(dj - 0.009, fw)); be = (1 - cover(np.minimum(r - (R - 0.5), R - r) - 0.009, fw))
    hb = hash2(seg + 41.0, 5.0)
    tone = np.where(band, 1.12 + 0.14 * hb, tone); joint = np.where(band, np.maximum(bj, be), joint); mean = np.where(band, 0.0, mean)
    su = np.where(band, 0.0, su); sv = np.where(band, 0.0, sv); zone = np.where(band, 2.0, zone)
    brass = cover(0.03 - np.abs(r - (R - 0.58)), fw)
    # the star: eight points of polished slabs, every point split down its middle into a darker and a paler half
    Rs = (R - 0.9)
    w = np.abs(frac(a / 6.2831853 * 8.0 + 0.5) - 0.5) * 2.0          # 0 on the axis of a point, 1 between two points
    long_pt = (np.floor(a / 6.2831853 * 8.0 + 0.5) % 2) == 0         # every second point is the longer one
    tip = np.where(long_pt, 1.0, 0.68) * Rs
    inner = 0.30 * Rs
    edge = tip - (tip - inner) * w                                  # straight in polar terms; reads as a star
    ins = r < edge
    half = frac(a / 6.2831853 * 8.0 + 0.5) > 0.5
    stone_s = (0.56 + 0.20 * half) * (0.94 + 0.12 * hash2(np.floor(a / 6.2831853 * 8.0 + 0.5) + 3.0, half * 1.0))
    sj = np.maximum(1 - cover(np.abs(w) * r * 0.39 - 0.008, fw), 1 - cover((edge - r) - 0.009, fw))
    # cross joints of the slabs in a point
    cj = 1 - cover(np.abs(frac(r / 1.3 + 0.37 * np.floor(a / 6.2831853 * 16.0)) - 0.5) * 1.3 - 0.008, fw)
    tone = np.where(ins, stone_s, tone); joint = np.where(ins, np.maximum(sj, cj * 0.8), joint); mean = np.where(ins, 0.0, mean)
    su = np.where(ins, 0.0, su); sv = np.where(ins, 0.0, sv); smoothv = np.where(ins, 0.56, smoothv); zone = np.where(ins, 1.0, zone)
    brass = np.maximum(brass, cover(0.02 - np.abs(edge - r), fw) * (r > inner * 0.9))
    # the heart: a round cut crystal in a brass ring, and a small lozenge beyond each long point
    cr = cover(0.30 - r, fw); brass = np.maximum(brass, cover(0.40 - r, fw) - cr)
    a8 = (np.floor(a / 6.2831853 * 4.0 + 0.5)) * 6.2831853 / 4.0
    lx = x - np.cos(a8) * (Rs + 0.42); lz = z - np.sin(a8) * (Rs + 0.42)
    dr = lx * np.cos(a8) + lz * np.sin(a8); dt = -lx * np.sin(a8) + lz * np.cos(a8)
    c2, b2, _ = lozenge(dt, dr, 0.11, 0.30, fw)
    cr = sat(cr + c2); brass = sat(brass + b2)
    # rim course along the square edge
    e = np.minimum(hx - np.abs(x), hz - np.abs(z))
    rim = e < 0.32
    alongrim = np.where(hx - np.abs(x) < hz - np.abs(z), z, x)
    g = bond(alongrim, e, 0.95, 0.32, fw, fw, 37.0, jit=0.3)
    tone = np.where(rim, 1.04 + 0.14 * g.h, tone); joint = np.where(rim, g.joint, joint); mean = np.where(rim, g.mean, mean); zone = np.where(rim, 2.0, zone)
    o.tone = tone; o.joint = joint; o.mean = mean; o.su = su; o.sv = sv; o.smooth = smoothv; o.h = hsh
    o.brass = brass; o.crystal = cr; o.facet = (x > 0) * 1.0 + (z > 0) * 2.0; o.zone = zone
    o.gone = np.zeros_like(x); o.rut = np.zeros_like(x); o.dish = np.zeros_like(x)
    return o

def crossing(x, t, width, fwx, fwt, P):
    """A place to cross: a band of long slabs laid across the road between two brass strips, a row of lozenges in it."""
    o = Cell()
    rows = 8.0
    c = bond(x, t, 1.25, width / rows, fwx, fwt, 43.0, jw=0.009, jit=0.4)
    o.tone = 1.10 + 0.14 * c.h; o.joint = c.joint; o.mean = c.mean; o.su = c.su; o.sv = c.sv; o.smooth = 0.30 + 0.1 * c.h; o.h = c.h
    o.brass = np.maximum(cover(0.03 - np.abs(t - 0.09), fwt), cover(0.03 - np.abs(t - (width - 0.09)), fwt))
    xc = (np.floor(x / 1.75) + 0.5) * 1.75
    cr, br, facet = lozenge(x - xc, t - width * 0.5, 0.15, 0.52, np.maximum(fwx, fwt * 0.3))
    o.crystal = cr; o.brass = sat(o.brass + br); o.facet = facet; o.zone = np.full_like(x, 2.0)
    o.gone = np.zeros_like(x); o.rut = np.zeros_like(x); o.dish = np.zeros_like(x)
    return o
