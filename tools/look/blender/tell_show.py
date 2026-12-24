# Proof pictures of the battle signs (BattleFx.Tell.cs, LookTell.shader) without the game.
# It runs the same maths as the shader, pixel for pixel, on a flat ground seen from the fight camera
# (eye 2 m high, 5 m behind the hero, 12 degrees down), with a 1.8 m figure and three swarmers in the sign.
# Needs numpy only (Blender's Python has it):
#   "C:/Program Files/Blender Foundation/Blender 5.2/5.2/python/bin/python.exe" tools/look/blender/tell_show.py <out folder> [what]
#   or: blender -b --factory-startup -t 4 -P tools/look/blender/tell_show.py -- <out folder> [what]
# what: all (default), ring, line, cone, boss, one.
# Change LookTell.shader and this file together.
import sys, os, math, zlib, struct
import numpy as np

PI = math.pi
TINT = [(1.0, 0.20, 0.03), (0.06, 0.86, 0.80), (0.50, 0.13, 1.0), (0.30, 0.72, 1.0)]
HOT = [(1.0, 0.55, 0.12), (0.70, 1.0, 0.96), (0.72, 0.42, 1.0), (0.92, 0.97, 1.0)]
NAMES = ["Ember", "Storm", "Void", "Glass"]
LINE, RING, CONE = 0, 1, 2

# ---------------------------------------------------------------- shader helpers (same names as in LookTell.shader)
def frac(x): return x - np.floor(x)
def sat(x): return np.clip(x, 0.0, 1.0)
def lerp(a, b, t): return a + (b - a) * t
def smooth(a, b, x):
    t = sat((x - a) / np.maximum(b - a, 1e-9))
    return t * t * (3.0 - 2.0 * t)
def H1(x, y):
    px = frac(x * 0.1031); py = frac(y * 0.1030)
    d = px * (py + 33.33) + py * (px + 33.33)
    px = px + d; py = py + d
    return frac((px + py) * px)
def Jit(cx, cy): return np.sin(cx * 2.4 + cy * 1.7), np.cos(cx * 1.3 - cy * 2.9)
def Tri(x): return np.abs(frac(x) - 0.5) * 4.0 - 1.0

class Sign:
    def __init__(s, shape, fam, a, b, fill, snap=0.0, gone=0.0, time=1.0, origin=(0.0, 0.0), ahead=(0.0, 1.0), calm=0.0, eye=1.0):
        s.shape, s.fam, s.a, s.b = shape, fam, a, (math.radians(b) if shape == CONE else b)
        s.fill, s.snap, s.gone, s.time, s.calm = fill, snap, gone, time, calm
        s.origin, s.ahead = origin, ahead
        s.inner = inner_size(shape, s.a, s.b)
        s.band = min(max(0.45 * s.inner, 0.35), 1.6)
        s.appear = 1.0
        s.E = max(eye, 1.0) ** -0.7
        s.tint = np.array(TINT[fam]); s.hot = np.array(HOT[fam])

def inner_size(shape, a, b):
    if shape == LINE: return min(b * 0.5, a * 0.5)
    if shape == RING: return a
    k = math.sin(min(b, PI * 0.5))
    return a * k / (1.0 + k)

def sign_edge(S, px, py):
    a, b = S.a, S.b
    if S.shape == LINE:
        h = b * 0.5
        q = px + h; s = py + 0.0 * px
        for qq, ss in ((h - px, py + 97.3), (a - py, px + h + 211.7), (py, px + h + 331.1)):
            m = qq < q
            q = np.where(m, qq, q); s = np.where(m, ss, s)
        return q, s, py / a, np.zeros_like(px), py
    r = np.hypot(px, py)
    if S.shape == RING:
        return a - r, (np.arctan2(px, py) + PI) * a, r / a, np.zeros_like(px), np.zeros_like(px)
    phi = np.arctan2(px, py)
    w = np.clip(b - np.abs(phi), -PI * 0.5, PI * 0.5)
    q = a - r; s = (phi + b) * a
    qs = r * np.sin(w)
    m = qs < q
    q = np.where(m, qs, q); s = np.where(m, r * np.cos(w) + np.where(phi > 0.0, 97.3, 211.7), s)
    return q, s, r / a, np.zeros_like(px), np.full_like(px, 0.6 * a)

def lay(o, c, a):
    a = sat(a)
    o[0] = o[0] * (1.0 - a)[:, None] + np.asarray(c) * a[:, None]
    o[1] = o[1] + a * (1.0 - o[1])

def cracks(gx, gy):
    nx, ny = np.floor(gx), np.floor(gy)
    fx, fy = gx - nx, gy - ny
    f1 = np.full_like(gx, 9.0); f2 = np.full_like(gx, 9.0); idn = np.zeros_like(gx)
    for j in (-1, 0, 1):
        for i in (-1, 0, 1):
            cx, cy = nx + i, ny + j
            rx = i + H1(cx, cy) - fx; ry = j + H1(cx + 17.31, cy + 17.31) - fy
            dd = rx * rx + ry * ry
            m1 = dd < f1
            m2 = (~m1) & (dd < f2)
            f2 = np.where(m1, f1, np.where(m2, dd, f2))
            idn = np.where(m1, H1(cx + 5.7, cy + 5.7), idn)
            f1 = np.where(m1, dd, f1)
    return np.sqrt(f2) - np.sqrt(f1), idn

def node(cx, cy):
    jx, jy = Jit(cx, cy)
    return (cx + 0.5 + 0.3 * jx) * 0.8, (cy + 0.5 + 0.3 * jy) * 0.8

def cell_of(S, cell):
    if S.shape == RING:
        per = 2.0 * PI * S.a
        return per / max(1.0, round(per / cell))
    return cell

def ember(S, o, px, py, parx, pary, u, w, lit, pix):
    e0, idn = cracks(px / 0.7, py / 0.7); e0 = e0 * 0.35
    e1, _ = cracks((px + parx) / 0.7, (py + pary) / 0.7); e1 = e1 * 0.35
    wide = lerp(0.3, 1.0, w) * sat(vnoise(px * 1.3 + 3.1, py * 1.3 + 7.7) * 3.0 - 0.75 - (1.0 - w) * 1.3) * 1.25
    lay(o, (0.02, 0.006, 0.0), 0.30 * idn * w)
    opened = (1.0 - smooth(0.022 * wide, 0.022 * wide + pix, e0)) * sat(wide * 8.0)
    lay(o, (0.012, 0.004, 0.0), opened * 0.9 * (0.3 + 0.7 * w))
    heat = 0.62 + 0.38 * np.sin(u * S.a * 5.0 - S.time * 8.0 + idn * 2.0)
    k = lerp(0.30, 1.0, lit) * heat * (0.2 + 0.8 * w)
    halo = np.exp(-e1 / (0.045 * wide + 0.004)) * sat(wide * 8.0)
    body = (1.0 - smooth(0.011 * wide, 0.030 * wide + pix, e1)) * sat(wide * 8.0)
    core = (1.0 - smooth(0.006 * wide, 0.010 * wide + pix, e1)) * sat(wide * 8.0)
    lay(o, np.array((0.9, 0.08, 0.01)) * S.E, halo * 0.42 * k * w)
    lay(o, S.tint * 2.0 * S.E, body * k)
    lay(o, S.hot * 2.3 * S.E, core * k * lerp(0.4, 1.0, lit))

def storm(S, o, px, py, w, lit, pix):
    nx, ny = np.floor(px / 0.8), np.floor(py / 0.8)
    fil = np.full_like(px, 9.0); dot0 = np.full_like(px, 9.0)
    tick = math.floor(S.time * lerp(10.0, 4.0, S.calm))
    for j in (-1, 0, 1):
        for i in (-1, 0, 1):
            cx, cy = nx + i, ny + j
            ax, ay = node(cx, cy)
            dot0 = np.minimum(dot0, np.hypot(px - ax, py - ay))
            for k in (0, 1):
                bx, by = node(cx + (1.0 if k == 0 else 0.0), cy + (0.0 if k == 0 else 1.0))
                there = (H1(cx * 1.7 + k * 31.0, cy * 1.7 + k * 31.0) <= lerp(-0.25, 0.85, w)).astype(float)
                on = (H1(cx + k * 13.0 + tick * 0.37, cy + k * 13.0 + tick * 0.37) <= lerp(0.10, 0.6, lit)).astype(float)
                abx, aby = bx - ax, by - ay
                ln = np.maximum(np.hypot(abx, aby), 0.001)
                dx, dy = abx / ln, aby / ln
                rx, ry = px - ax, py - ay
                along = rx * dx + ry * dy; side = dx * ry - dy * rx
                t = sat(along / ln)
                ph = H1(cx + k * 5.0 + tick, cy + k * 5.0 + tick) * 6.0
                off = (0.045 * Tri(t * ln * 2.3 + ph) + 0.03 * Tri(t * ln * 6.1 + ph * 1.7)) * smooth(0.0, 0.15, t) * (1.0 - smooth(0.85, 1.0, t))
                ex = np.maximum(np.maximum(-along, along - ln), 0.0)
                dd = np.sqrt((side - off) ** 2 + ex * ex)
                fil = np.minimum(fil, dd + (1.0 - there * on) * 9.0)
    glow = lerp(0.6, 1.0, lit)
    lay(o, S.tint * 1.5 * S.E, np.exp(-fil / 0.045) * 0.6 * glow)
    lay(o, S.hot * 2.5 * S.E, (1.0 - smooth(0.010, 0.014 + pix, fil)) * glow)
    lay(o, S.tint * 1.5 * S.E, np.exp(-dot0 / 0.08) * 0.6 * lerp(0.35, 1.0, lit) * sat((w - 0.25) / 0.75))
    rad = lerp(0.03, 0.045, lit)
    c = S.tint[None, :] * 0.9 * (1.0 - lit)[:, None] + S.hot[None, :] * 2.5 * lit[:, None]
    a = sat(1.0 - smooth(rad, rad + pix, dot0)) * sat((w - 0.25) / 0.75)
    o[0] = o[0] * (1.0 - a)[:, None] + c * S.E * a[:, None]
    o[1] = o[1] + a * (1.0 - o[1])

SLAB_ROWS = ((0.10, 0.62, 0.75, 1.0), (0.72, 1.10, 0.60, 0.75), (1.18, 1.48, 0.46, 0.45))

def slabs(S, o, q, s, lit, pix, row):
    q0, q1, cell, chance = SLAB_ROWS[row]
    rs = min(max(S.band / 1.2, 0.45), 1.0)
    q0 *= rs; q1 *= rs
    cell = cell_of(S, cell * rs)
    if q1 > S.inner * 0.85: return
    sr = s + row * 0.37 * cell
    i = np.floor(sr / cell); f = sr - i * cell
    ok = (H1(i, np.full_like(i, row * 7.0 + 1.0)) <= chance).astype(float)
    gap = 0.03
    if row > 0:
        q1 = q1 - (q1 - q0) * 0.4 * H1(i + 11.0, np.full_like(i, row * 3.0))
    in_s = np.minimum(f - gap, cell - gap - f); in_q = np.minimum(q - q0, q1 - q)
    m = smooth(0.0, pix, np.minimum(in_s, in_q)) * ok
    deep = sat((q - q0) / (q1 - q0))
    lay(o, (0.012, 0.006, 0.022), m * lerp(0.78, 0.96, deep))
    if row > 0:
        rim = (1.0 - smooth(0.014, 0.014 + pix, q - q0)) + 0.5 * (1.0 - smooth(0.008, 0.008 + pix, in_s))
        lay(o, S.tint * 1.8 * S.E, m * sat(rim) * lerp(0.3, 1.0, lit))

def void(S, o, px, py, q, s, midx, midy, w, lit, pix):
    for row in (0, 1, 2): slabs(S, o, q, s, lit, pix, row)
    tx, ty = midx - px, midy - py
    tl = np.maximum(np.hypot(tx, ty), 0.05)
    pax = px + tx / tl * (-S.time * 0.35); pay = py + ty / tl * (-S.time * 0.35)
    cx, cy = np.floor(pax / 0.2), np.floor(pay / 0.2)
    there = ((H1(cx, cy) < 0.16) & (q > 0.08)).astype(float) * (0.1 + 0.9 * sat((w - 0.25) / 0.75))
    atx = (cx + 0.25 + 0.5 * H1(cx + 3.0, cy + 3.0)) * 0.2; aty = (cy + 0.25 + 0.5 * H1(cx + 9.0, cy + 9.0)) * 0.2
    r = np.hypot(pax - atx, pay - aty)
    h = H1(cx + 1.0, cy + 1.0)
    c = S.tint[None, :] * 1.2 * (1.0 - h)[:, None] + S.hot[None, :] * 1.6 * h[:, None]
    a = sat((1.0 - smooth(0.011, 0.013 + pix, r)) * 0.85 * there)
    o[0] = o[0] * (1.0 - a)[:, None] + c * S.E * a[:, None]
    o[1] = o[1] + a * (1.0 - o[1])

def glass(S, o, q, s, lit, pix):
    cell = cell_of(S, 0.5)
    i0 = np.floor(s / cell); qq = q - 0.07
    best = np.full_like(q, 9.0)
    for d in (-1, 0, 1):
        ci = i0 + d
        s0 = (ci + 0.5 + 0.3 * np.sin(ci * 7.3)) * cell
        ln = np.minimum(min(S.band, 1.0) * (0.5 + 0.5 * H1(ci, np.full_like(ci, 3.1))), S.inner * 0.8)
        a = np.abs(s - s0)
        ok = (qq >= 0.0) & (qq <= ln)
        best = np.where(ok, np.minimum(best, a), best)
        kq = np.floor(qq / 0.10)
        for m in (0, 1, 2):
            qk = (kq - m) * 0.10
            reach = np.minimum(0.2, 0.5 * (ln - qk)) * 0.707
            along = qq - qk
            ok2 = ok & (qk >= 0.0) & (along <= reach)
            best = np.where(ok2, np.minimum(best, np.abs(a - along) * 0.707), best)
    lay(o, (0.01, 0.03, 0.06), 0.5 * (1.0 - smooth(0.5 * S.band, 1.3 * S.band, q)))
    lay(o, S.tint * 1.1 * S.E, 0.25 * np.exp(-np.maximum(q, 0.0) / 0.10))
    fern = 1.0 - smooth(0.005, 0.007 + pix, best)
    c = S.tint[None, :] * 1.2 * (1.0 - lit)[:, None] + S.hot[None, :] * 2.1 * lit[:, None]
    a = sat(fern * lerp(0.55, 1.0, lit))
    o[0] = o[0] * (1.0 - a)[:, None] + c * S.E * a[:, None]
    o[1] = o[1] + a * (1.0 - o[1])

def frag_ground(S, px, py, pix, fwq_of, view):
    """px, py: metres in the sign; pix: size of a pixel in metres; view: unit vectors to the eye (n,3) in world axes."""
    q, s, u, midx, midy = sign_edge(S, px, py)
    front = (u - S.fill) * S.a
    lit = 1.0 - smooth(-0.02, 0.02, front)
    away = (1.0 - S.gone) ** 2 * S.appear
    o = [np.zeros((px.size, 3)), np.zeros(px.size)]
    band = S.band
    w = 1.0 - 0.75 * smooth(0.6 * band, 1.4 * band, q)
    inside = smooth(-pix, 0.0, q)
    bed_a = (0.42, 0.62, 0.40, 0.40)[S.fam]
    fq = fwq_of(q)
    we = np.clip(np.maximum(0.07, 2.0 * fq), 0.07, 0.6) * (1.0 + 1.5 * S.snap)
    dark_in = (1.0 - smooth(we, we + np.maximum(0.22, 3.0 * fq), q)) * 0.65
    bed = ((0.03, 0.008, 0.0), (0.004, 0.02, 0.03), (0.012, 0.004, 0.03), (0.01, 0.03, 0.06))[S.fam]
    lay(o, bed, inside * np.maximum(bed_a * (0.35 + 0.65 * w), dark_in))
    lay(o, S.tint * 0.9 * S.E, inside * lit * 0.05)
    ahx, ahz = S.ahead
    vlx = view[:, 0] * ahz - view[:, 2] * ahx; vlz = view[:, 0] * ahx + view[:, 2] * ahz
    k = -0.025 / np.maximum(view[:, 1], 0.25)
    parx, pary = vlx * k, vlz * k
    sc = np.minimum(1.0, 0.045 / np.maximum(np.hypot(parx, pary), 0.0001))
    parx, pary = parx * sc, pary * sc
    o2 = [o[0].copy(), o[1].copy()]
    if S.fam == 0: ember(S, o2, px, py, parx, pary, u, w, lit, pix)
    elif S.fam == 1: storm(S, o2, px, py, w, lit, pix)
    elif S.fam == 2: void(S, o2, px, py, q, s, midx, midy, w, lit, pix)
    else: glass(S, o2, q, s, lit, pix)
    m = q > 0.0
    o[0] = np.where(m[:, None], o2[0], o[0]); o[1] = np.where(m, o2[1], o[1])
    if 0.001 < S.fill < 0.999:
        lay(o, S.tint * 1.4 * S.E, inside * 0.25 * np.exp(np.minimum(front, 0.0) * 7.0) * (front <= 0.0))
        lay(o, S.tint * 1.8 * S.E, inside * (1.0 - smooth(0.025, 0.03 + pix, np.abs(front))))
        lay(o, S.hot * 2.2 * S.E, inside * (1.0 - smooth(0.006, 0.01 + pix, np.abs(front))))
    lay(o, (0.0, 0.0, 0.0), 0.8 * smooth(-0.06, -0.01, q) * (1.0 - inside))
    edge = inside * (1.0 - smooth(we, we + pix, q))
    ec = lerp(S.tint * 1.6, lerp(S.tint, S.hot, 0.45) * 2.0, S.snap) * S.E
    lay(o, ec, edge)
    outside = q < -0.06
    o[0][outside] = 0.0; o[1][outside] = 0.0
    return o[0] * away, o[1] * away

def frag_raised(S, px, py, tip, side, seed):
    q, s, u, midx, midy = sign_edge(S, px, py)
    lit = 1.0 - smooth(-0.02, 0.02, (u - S.fill) * S.a)
    away = (1.0 - S.gone) ** 2 * S.appear
    o = [np.zeros((px.size, 3)), np.zeros(px.size)]
    E = S.E
    if S.fam == 0:
        c = S.hot[None, :] * 2.3 * (1.0 - tip)[:, None] + S.tint[None, :] * 1.6 * tip[:, None]
        a = sat((1.0 - tip * tip) * lerp(0.5, 1.0, lit))
        o[0] = c * E * a[:, None]; o[1] = a
    elif S.fam == 1:
        mid2 = 1.0 - np.abs(side * 2.0 - 1.0)
        c = S.tint[None, :] * 1.6 * (1.0 - mid2)[:, None] + S.hot[None, :] * 2.6 * mid2[:, None]
        a = sat(mid2 * (1.0 - 0.6 * tip) * lerp(0.25, 1.0, lit))
        o[0] = c * E * a[:, None]; o[1] = a
    elif S.fam == 2:
        lay(o, (0.02, 0.012, 0.035), np.ones_like(px))
        rim = np.maximum(smooth(0.955, 0.975, tip), 0.6 * smooth(0.46, 0.49, np.abs(side - 0.5)))
        lay(o, S.tint * 1.9 * E, rim * lerp(0.35, 1.0, lit))
    else:
        lay(o, S.tint * 0.8 * E, 0.7 * (1.0 - 0.4 * tip))
        lay(o, S.hot * 2.3 * E, (side <= 0.22).astype(float))
    return o[0] * away, o[1] * away

# ---------------------------------------------------------------- raised pieces (the same rules as BattleFx.TellShape / TellBody)
def edge_pieces(S):
    """Each piece of the edge: (length, offset of s in the shader, function s -> (x, z, inward x, inward z, tangent x, tangent z))."""
    a, b = S.a, S.b
    if S.shape == RING:
        def f(s):
            th = s / a - PI
            return a * math.sin(th), a * math.cos(th), -math.sin(th), -math.cos(th), math.cos(th), -math.sin(th)
        return [(2 * PI * a, 0.0, f)]
    if S.shape == LINE:
        h = b * 0.5
        return [(a, 0.0, lambda s: (-h, s, 1.0, 0.0, 0.0, 1.0)), (a, 97.3, lambda s: (h, s, -1.0, 0.0, 0.0, 1.0)),
                (b, 211.7, lambda s: (s - h, a, 0.0, -1.0, 1.0, 0.0)), (b, 331.1, lambda s: (s - h, 0.0, 0.0, 1.0, 1.0, 0.0))]
    def arc(s):
        phi = s / a - b
        return a * math.sin(phi), a * math.cos(phi), -math.sin(phi), -math.cos(phi), math.cos(phi), -math.sin(phi)
    def side(sign):
        def f(s):
            dx, dz = math.sin(sign * b), math.cos(sign * b)
            return dx * s, dz * s, -sign * dz, sign * dx, dx, dz
        return f
    return [(2 * b * a, 0.0, arc), (a, 97.3, side(1.0)), (a, 211.7, side(-1.0))]

def owner_q(S, x, z):
    q, s, u, mx, my = sign_edge(S, np.array([x]), np.array([z]))
    return float(q[0])

def raised(S):
    """Triangles of the raised pieces: lists of (world offset xyz in sign axes, base p, tip, side, seed)."""
    tris = []
    def vert(x, z, up, bx, bz, tip, side, seed): return (x, up, z, bx, bz, tip, side, seed)
    fam, fill, snap, time = S.fam, S.fill, S.snap, S.time
    live = 1.0 - S.gone
    for (length, off, f) in edge_pieces(S):
        if fam == 0:
            n = max(1, int(length / 0.2))
            for k in range(n):
                seed = frac(np.float64(k * 0.618 + off * 0.01))
                s = (k + 0.5 + 0.3 * math.sin(k * 5.1)) * length / n
                x, z, nx, nz, tx, tz = f(s)
                x += nx * 0.035; z += nz * 0.035
                if owner_q(S, x, z) < 0.02: continue
                h = (0.05 + 0.05 * seed) * (0.4 + 0.6 * fill) * (0.6 + 0.4 * math.sin(time * (9.0 + 7.0 * seed) + seed * 40.0)) * live
                wd = 0.03
                for (ux, uz) in ((tx, tz), (nx, nz)):
                    tris.append((vert(x - ux * wd, z - uz * wd, 0, x, z, 0, 0, seed), vert(x + ux * wd, z + uz * wd, 0, x, z, 0, 1, seed), vert(x, z, h, x, z, 1, 0.5, seed)))
        elif fam == 3:
            cell = cell_of(S, 0.5)
            c0 = int(math.floor(off / cell)); c1 = int(math.floor((off + length) / cell))
            for ci in range(c0, c1 + 1):
                s = (ci + 0.5 + 0.3 * math.sin(ci * 7.3)) * cell - off
                if s < 0.03 or s > length - 0.03: continue
                seed = 0.5 + 0.5 * math.sin(ci * 12.9)
                x, z, nx, nz, tx, tz = f(s)
                x += nx * 0.035; z += nz * 0.035
                if owner_q(S, x, z) < 0.02: continue
                h = (0.07 + 0.05 * seed) * (0.3 + 0.7 * fill + 0.2 * snap) * live
                wd = 0.028
                lx, lz = -nx * 0.25 * h, -nz * 0.25 * h
                for (ux, uz) in ((tx, tz), (nx, nz)):
                    tris.append((vert(x - ux * wd, z - uz * wd, 0, x, z, 0, 0, seed), vert(x + ux * wd, z + uz * wd, 0, x, z, 0, 1, seed), vert(x + lx, z + lz, h, x, z, 1, 0.5, seed)))
        elif fam == 2:
            q0, q1, cell, chance = SLAB_ROWS[0]
            rs = min(max(S.band / 1.2, 0.45), 1.0)
            q0 *= rs; q1 *= rs
            cell = cell_of(S, cell * rs)
            if q1 > S.inner * 0.85: continue
            c0 = int(math.floor(off / cell)); c1 = int(math.floor((off + length) / cell))
            lift = 0.09 * rs * (0.25 + 0.75 * fill) * (1.0 - snap * snap) * live
            for ci in range(c0, c1 + 1):
                sa = ci * cell + 0.03 - off; sb = (ci + 1) * cell - 0.03 - off
                if sa < 0.0 or sb > length: continue
                pts = []
                bad = False
                for (ss, qq) in ((sa, q0), (sb, q0), (sb, q1), (sa, q1)):
                    x, z, nx, nz, tx, tz = f(ss)
                    x += nx * qq; z += nz * qq
                    if abs(owner_q(S, x, z) - qq) > 0.03: bad = True
                    pts.append((x, z))
                if bad: continue
                seed = frac(np.float64(ci * 0.37))
                o0, o1, i1, i0 = pts
                A0 = vert(o0[0], o0[1], 0, o0[0], o0[1], 0, 0, seed); A1 = vert(o1[0], o1[1], 0, o1[0], o1[1], 0, 1, seed)
                B1 = vert(i1[0], i1[1], lift, i1[0], i1[1], 1, 1, seed); B0 = vert(i0[0], i0[1], lift, i0[0], i0[1], 1, 0, seed)
                G1 = vert(i1[0], i1[1], 0, i1[0], i1[1], 0.9, 1, seed); G0 = vert(i0[0], i0[1], 0, i0[0], i0[1], 0.9, 0, seed)
                tris += [(A0, A1, B1), (A0, B1, B0), (B0, B1, G1), (B0, G1, G0), (A0, B0, G0), (A1, B1, G1)]
    if fam == 1:
        reach = S.a + (S.b if S.shape == LINE else 0.0)
        n = int(math.ceil(reach / 0.8)) + 1
        tick = math.floor(time * 10.0)
        for cj in range(-n, n + 1):
            for ci in range(-n, n + 1):
                jx, jy = math.sin(ci * 2.4 + cj * 1.7), math.cos(ci * 1.3 - cj * 2.9)
                x, z = (ci + 0.5 + 0.3 * jx) * 0.8, (cj + 0.5 + 0.3 * jy) * 0.8
                q = owner_q(S, x, z)
                if q < 0.05 or q > 1.4 * S.band: continue
                seed = frac(np.float64(ci * 0.618 + cj * 0.414))
                g = 0.7 + 0.3 * (1.0 if float(H1(np.float64(seed * 91.0), np.float64(tick))) >= 0.5 else 0.0)
                h = (0.09 + 0.03 * seed) * g * live
                wd = 0.02
                for (ux, uz) in ((1.0, 0.0), (0.0, 1.0)):
                    a0 = vert(x - ux * wd, z - uz * wd, 0, x, z, 0, 0, seed); a1 = vert(x + ux * wd, z + uz * wd, 0, x, z, 0, 1, seed)
                    b1 = vert(x + ux * wd, z + uz * wd, h, x, z, 1, 1, seed); b0 = vert(x - ux * wd, z - uz * wd, h, x, z, 1, 0, seed)
                    tris += [(a0, a1, b1), (a0, b1, b0)]
    return tris

# ---------------------------------------------------------------- the camera, the ground, the bodies
class Cam:
    def __init__(c, w, h, eye=(0.0, 2.0, -5.0), pitch=12.0, fov=55.0, yaw=0.0):
        c.w, c.h, c.eye = w, h, np.array(eye)
        p, y = math.radians(pitch), math.radians(yaw)
        c.f = np.array([math.sin(y) * math.cos(p), -math.sin(p), math.cos(y) * math.cos(p)])
        c.r = np.array([math.cos(y), 0.0, -math.sin(y)])
        c.u = np.cross(c.f, c.r)
        c.k = (h * 0.5) / math.tan(math.radians(fov) * 0.5)
    def rays(c):
        xs = (np.arange(c.w) + 0.5 - c.w * 0.5) / c.k; ys = (c.h * 0.5 - np.arange(c.h) - 0.5) / c.k
        X, Y = np.meshgrid(xs, ys)
        d = c.f[None, None, :] + X[:, :, None] * c.r[None, None, :] + Y[:, :, None] * c.u[None, None, :]
        return d / np.linalg.norm(d, axis=2, keepdims=True)
    def project(c, p):
        v = np.asarray(p) - c.eye
        z = v @ c.f
        return c.w * 0.5 + (v @ c.r) / z * c.k, c.h * 0.5 - (v @ c.u) / z * c.k, z

GROUNDS = {
    "sand": dict(col=(0.62, 0.46, 0.27), var=0.10, sky=((0.35, 0.55, 0.95), (0.75, 0.82, 0.95)), sun=1.0, eye=1.0, far=(0.55, 0.42, 0.30)),
    "grass": dict(col=(0.13, 0.30, 0.07), var=0.25, sky=((0.35, 0.55, 0.95), (0.75, 0.82, 0.95)), sun=1.0, eye=1.0, far=(0.2, 0.32, 0.16)),
    "night": dict(col=(0.016, 0.017, 0.021), var=0.25, sky=((0.002, 0.003, 0.008), (0.006, 0.008, 0.016)), sun=1.0, eye=3.5, far=(0.008, 0.009, 0.014)),
}

def vnoise(x, y):
    xi, yi = np.floor(x), np.floor(y)
    fx, fy = x - xi, y - yi
    fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy)
    a = H1(xi, yi); b = H1(xi + 1, yi); c = H1(xi, yi + 1); d = H1(xi + 1, yi + 1)
    return lerp(lerp(a, b, fx), lerp(c, d, fx), fy)

def aces(x):
    return sat((x * (2.51 * x + 0.03)) / (x * (2.43 * x + 0.59) + 0.14))

def blur(img, r):
    out = img
    for axis in (0, 1):
        c = np.cumsum(np.insert(out, 0, 0.0, axis=axis), axis=axis)
        n = out.shape[axis]
        lo = np.clip(np.arange(n) - r, 0, n); hi = np.clip(np.arange(n) + r + 1, 0, n)
        out = (np.take(c, hi, axis=axis) - np.take(c, lo, axis=axis)) / (hi - lo).reshape((-1, 1, 1) if axis == 0 else (1, -1, 1))
    return out

BODIES = [("hero", 0.0, 0.0, 1.8), ("swarm", -0.9, 0.9, 0.42), ("swarm", 0.8, 1.6, 0.42), ("swarm", 0.5, -0.5, 0.42)]

def render(S, ground="sand", w=640, h=360, bodies=True, cam=None):
    G = GROUNDS[ground]
    S.E = max(G["eye"], 1.0) ** -0.7
    cam = cam or Cam(w, h)
    d = cam.rays()
    t = np.where(d[:, :, 1] < -1e-4, -cam.eye[1] / np.minimum(d[:, :, 1], -1e-4), 1e9)
    hit = t < 400.0
    wx = cam.eye[0] + d[:, :, 0] * t; wz = cam.eye[2] + d[:, :, 2] * t
    n = 0.5 * vnoise(wx * 1.3, wz * 1.3) + 0.3 * vnoise(wx * 6.0, wz * 6.0) + 0.2 * vnoise(wx * 31.0, wz * 31.0)
    col = np.array(G["col"])[None, None, :] * (1.0 + G["var"] * (n[:, :, None] * 2.0 - 1.0)) * G["sun"]
    fog = sat(t / 140.0)[:, :, None] ** 1.5
    col = col * (1 - fog) + np.array(G["far"])[None, None, :] * fog
    up = sat(d[:, :, 1] * 3.0)[:, :, None]
    sky = np.array(G["sky"][1])[None, None, :] * (1 - up) + np.array(G["sky"][0])[None, None, :] * up
    img = np.where(hit[:, :, None], col, sky)
    # the sign on the ground
    ox, oz = S.origin; ahx, ahz = S.ahead
    rx, rz = ahz, -ahx
    lx = (wx - ox) * rx + (wz - oz) * rz; lz = (wx - ox) * ahx + (wz - oz) * ahz
    pix = 0.5 * (np.hypot(np.gradient(lx, axis=1), np.gradient(lz, axis=1)) + np.hypot(np.gradient(lx, axis=0), np.gradient(lz, axis=0)))
    shape2 = lx.shape
    def fwq(q):
        q2 = q.reshape(shape2)
        return (np.abs(np.gradient(q2, axis=1)) + np.abs(np.gradient(q2, axis=0))).ravel()
    view = -d.reshape(-1, 3)
    rgb, a = frag_ground(S, lx.ravel(), lz.ravel(), pix.ravel(), fwq, view)
    a = a * hit.ravel()
    img = img * (1.0 - a.reshape(h, w, 1)) + (rgb * hit.ravel()[:, None]).reshape(h, w, 3)
    # raised pieces, far ones first
    tris = raised(S)
    def world(v): return np.array([ox + rx * v[0] + ahx * v[2], v[1] + 0.0, oz + rz * v[0] + ahz * v[2]])
    order = sorted(tris, key=lambda tr: -float((world(tr[0]) - cam.eye) @ cam.f))
    ys, xs = np.mgrid[0:h, 0:w]
    for tr in order:
        P = [cam.project(world(v)) for v in tr]
        if min(p[2] for p in P) < 0.2: continue
        x0, y0 = P[0][0], P[0][1]; x1, y1 = P[1][0], P[1][1]; x2, y2 = P[2][0], P[2][1]
        mnx, mxx = int(max(0, math.floor(min(x0, x1, x2)))), int(min(w - 1, math.ceil(max(x0, x1, x2))))
        mny, mxy = int(max(0, math.floor(min(y0, y1, y2)))), int(min(h - 1, math.ceil(max(y0, y1, y2))))
        if mnx > mxx or mny > mxy: continue
        den = (y1 - y2) * (x0 - x2) + (x2 - x1) * (y0 - y2)
        if abs(den) < 1e-9: continue
        bx = xs[mny:mxy + 1, mnx:mxx + 1] + 0.5; by = ys[mny:mxy + 1, mnx:mxx + 1] + 0.5
        cov = np.zeros(bx.shape); acc = [np.zeros(bx.shape) for _ in range(5)]
        for (sx, sy) in ((-0.25, -0.25), (0.25, -0.25), (-0.25, 0.25), (0.25, 0.25)):
            l0 = ((y1 - y2) * (bx + sx - x2) + (x2 - x1) * (by + sy - y2)) / den
            l1 = ((y2 - y0) * (bx + sx - x2) + (x0 - x2) * (by + sy - y2)) / den
            l2 = 1.0 - l0 - l1
            m = (l0 >= 0) & (l1 >= 0) & (l2 >= 0)
            cov += m * 0.25
            for k in range(5): acc[k] += m * 0.25 * (l0 * tr[0][3 + k] + l1 * tr[1][3 + k] + l2 * tr[2][3 + k])
        m = cov > 0
        if not m.any(): continue
        at = [acc[k][m] / cov[m] for k in range(5)]
        rgb2, a2 = frag_raised(S, at[0], at[1], at[2], at[3], at[4])
        a2 = a2 * cov[m]; rgb2 = rgb2 * cov[m][:, None]
        sub = img[mny:mxy + 1, mnx:mxx + 1]
        sub[m] = sub[m] * (1.0 - a2[:, None]) + rgb2
    # bodies standing in the sign
    if bodies:
        for (kind, bx_, bz_, tall) in sorted(BODIES, key=lambda b: -b[2]):
            base = np.array([bx_, 0.0, bz_])
            sxp, syp, zz = cam.project(base); _, syt, _ = cam.project(base + np.array([0, tall, 0]))
            scale = cam.k / zz
            ws = (0.24 if kind == "hero" else 0.30) * scale
            hs = (syp - syt) * 0.5
            cy = (syp + syt) * 0.5
            # a soft shadow on the ground first
            sh = sat(1.0 - np.hypot((xs + 0.5 - sxp) / (ws * 1.5), (ys + 0.5 - syp) / (ws * 0.32)))
            img *= (1.0 - 0.45 * sh)[:, :, None]
            e = np.hypot((xs + 0.5 - sxp) / ws, (ys + 0.5 - cy) / hs)
            if kind == "hero":
                body = (np.abs(xs + 0.5 - sxp) / ws) ** 2.5 + (np.abs(ys + 0.5 - (cy + hs * 0.12)) / (hs * 0.88)) ** 2.5 < 1.0
                head = np.hypot((xs + 0.5 - sxp) / (ws * 0.48), (ys + 0.5 - (syt + ws * 0.5)) / (ws * 0.5)) < 1.0
                m = body | head
                shade = 0.55 + 0.45 * sat(0.5 - (xs + 0.5 - sxp) / (ws * 2.0))
                c = np.array((0.10, 0.20, 0.22)) * G["sun"] if G["eye"] < 2 else np.array((0.012, 0.02, 0.024))
                img[m] = c[None, :] * shade[m][:, None]
                img[head] = (np.array((0.36, 0.22, 0.15)) if G["eye"] < 2 else np.array((0.03, 0.02, 0.016)))[None, :] * shade[head][:, None]
            else:
                m = e < 1.0
                shade = 0.5 + 0.5 * sat(1.0 - e)
                c = np.array((0.16, 0.09, 0.05)) if G["eye"] < 2 else np.array((0.016, 0.011, 0.009))
                img[m] = c[None, :] * shade[m][:, None]
                back = np.hypot((xs + 0.5 - sxp) / (ws * 0.55), (ys + 0.5 - (cy - hs * 0.35)) / (hs * 0.5)) < 1.0
                img[back] = (np.array((0.9, 0.42, 0.08)) if G["eye"] < 2 else np.array((0.5, 0.2, 0.04)) / 3.5)[None, :] * shade[back][:, None]
    # the eye, a little bloom, the film curve
    img = img * G["eye"]
    glow = np.maximum(img - 1.0, 0.0)
    img = img + 0.22 * blur(blur(glow, max(2, w // 160)), max(2, w // 160))
    out = aces(img * 0.8) ** (1.0 / 2.2)
    return out

# ---------------------------------------------------------------- sheets
FONT = {"0": "111101101101111", "1": "010110010010111", "2": "111001111100111", "3": "111001111001111", "4": "101101111001001", "5": "111100111001111",
        "6": "111100111101111", "7": "111001001001001", "8": "111101111101111", "9": "111101111001111", ".": "000000000000010", " ": "000000000000000",
        "E": "111100111100111", "S": "111100111001111", "V": "101101101101010", "G": "111100101101111", "s": "011100010001110", "h": "100100111101101",
        "l": "010010010010010", "a": "000111101101111", "t": "010111010010011", "d": "001001111101111", "n": "000110101101101", "g": "111101111001111",
        "r": "000111100100100", "i": "010000010010010", "f": "011010111010010", "m": "000101111101101", "b": "100100111101111", "o": "000111101101111",
        "e": "111101111100111", "c": "000111100100111", "y": "101101111001111", "k": "100101110101101", "w": "000101101111101", "p": "111101111100100", "u": "000101101101111"}

def label(img, text, x=4, y=4, s=2):
    for ch in text:
        g = FONT.get(ch, FONT.get(ch.lower(), FONT[" "]))
        for i, bit in enumerate(g):
            if bit == "1":
                cx, cy = x + (i % 3) * s, y + (i // 3) * s
                img[cy:cy + s, cx:cx + s] = (1.0, 1.0, 0.3)
        x += 4 * s

def save_png(path, img):
    a = (np.clip(img, 0, 1) * 255.0 + 0.5).astype(np.uint8)
    h, w = a.shape[:2]
    raw = b"".join(b"\x00" + a[y].tobytes() for y in range(h))
    def chunk(t, d): return struct.pack(">I", len(d)) + t + d + struct.pack(">I", zlib.crc32(t + d) & 0xffffffff)
    with open(path, "wb") as f:
        f.write(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 2, 0, 0, 0)) + chunk(b"IDAT", zlib.compress(raw, 6)) + chunk(b"IEND", b""))

def grey(img):
    g = img[:, :, 0] * 0.299 + img[:, :, 1] * 0.587 + img[:, :, 2] * 0.114
    return np.repeat(g[:, :, None], 3, axis=2)

MOMENTS = (("start", 0.06, 0.0), ("half", 0.5, 0.0), ("last 0.1 s", 0.95, 0.58))

def make(shape, fam, fill, snap, time=1.37):
    if shape == RING: return Sign(RING, fam, 2.5, 0.0, fill, snap, time=time, origin=(0.3, 1.0))
    if shape == LINE: return Sign(LINE, fam, 9.0, 1.2, fill, snap, time=time, origin=(-0.25, -2.0))
    return Sign(CONE, fam, 5.0, 30.0, fill, snap, time=time, origin=(0.2, 4.3), ahead=(0.0, -1.0))

def sheet(out, shape, ground, w=640, h=360):
    name = ("line", "ring", "cone")[shape]
    rows = []
    for fam in range(4):
        row = []
        for (mname, fill, snap) in MOMENTS:
            img = render(make(shape, fam, fill, snap), ground, w, h)
            label(img, NAMES[fam] + " " + mname)
            row.append(img)
        rows.append(np.concatenate(row, axis=1))
    full = np.concatenate(rows, axis=0)
    save_png(os.path.join(out, "sheet_%s_%s.png" % (name, ground)), full)
    if ground == "sand": save_png(os.path.join(out, "sheet_%s_%s_grey.png" % (name, ground)), grey(full))
    print("wrote", name, ground)

def boss(out, w=640, h=360):
    rows = []
    for fam in range(4):
        row = []
        for (kind, fill, snap) in (("ring", 0.5, 0.0), ("ring", 0.95, 0.58), ("lane", 0.5, 0.0)):
            if kind == "ring": S = Sign(RING, fam, 14.0, 0.0, fill, snap, time=1.37, origin=(0.0, 10.0))
            else: S = Sign(LINE, fam, 20.0, 6.0, fill, snap, time=1.37, origin=(0.5, -3.0))
            img = render(S, "sand", w, h)
            label(img, NAMES[fam] + " boss " + kind)
            row.append(img)
        rows.append(np.concatenate(row, axis=1))
    full = np.concatenate(rows, axis=0)
    save_png(os.path.join(out, "sheet_boss_sand.png"), full)
    save_png(os.path.join(out, "sheet_boss_sand_grey.png"), grey(full))
    print("wrote boss")

def one(out):
    """One big close picture of each family (ring, half way), to judge the drawing itself."""
    row = []
    for fam in range(4):
        S = Sign(RING, fam, 2.5, 0.0, 0.6, 0.0, time=1.37, origin=(0.0, 0.2))
        img = render(S, "sand", 720, 540, bodies=False, cam=Cam(720, 540, eye=(0.0, 2.6, -3.6), pitch=38.0))
        label(img, NAMES[fam])
        row.append(img)
    save_png(os.path.join(out, "close_ring_sand.png"), np.concatenate([np.concatenate(row[:2], axis=1), np.concatenate(row[2:], axis=1)], axis=0))
    print("wrote close")

def main():
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else sys.argv[1:]
    out = args[0] if args else "."
    what = args[1] if len(args) > 1 else "all"
    os.makedirs(out, exist_ok=True)
    if what in ("all", "one"): one(out)
    for (shape, name) in ((RING, "ring"), (LINE, "line"), (CONE, "cone")):
        if what in ("all", name):
            for ground in (args[2:] or ("sand", "grass", "night")): sheet(out, shape, ground)
    if what in ("all", "boss"): boss(out)

main()
