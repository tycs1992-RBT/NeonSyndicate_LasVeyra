"""Proof sheet of maker fight3, drawn offline with the same maths as the game code:
the ward shell (a port of WardShellRules.cs, painted the way LookTell.shader lays paint over the picture: colour times
cover times 2.2, the ground behind times one minus cover), the crown of a clash (ClashCrownRules.cs; the streams are
drawn as plain splinters), the fan of a parry (ParryFanRules.cs) and the panels of the new Grasp made by
fight3_hand_show.py. Bright day ground and sky on purpose: that is where added light used to turn white.
Run: python fight3_sheet.py <folder with hand_*.png> <sheet.jpg>"""
import math, os, sys
import numpy as np
from PIL import Image, ImageDraw

TINT = [(1, .27, .05), (.20, .93, .86), (.56, .22, 1.), (.68, .90, 1.)]
NAMES = ['Ember', 'Storm', 'Void', 'Glass']
COUNT = [8, 9, 6, 8]; ROWS = [2, 3, 2, 2]; SPAN = [.96, .84, 1.20, .80]; TALL = [.40, .36, .38, .46]; FOLD = [.10, .06, .36, .14]
BENT = .75; BUILT = 1.8; COLS = 8; RIM = .03; BAND = .10; FLY = .35; REACH = 1.5; SS = 2


def saw(x): return abs((x % 1.) * 2 - 1)
def top(f, u): a = abs(u); return [(.20 + .30 * saw(u * 1.5 + .25)) * (1 - .35 * u * u), .02 + .48 * max(0, 1 - abs(a - .75) / .30), .5 - .16 * a, .5 - .44 * a ** 1.3][f]
def bottom(f, u): a = abs(u); return [-.5 + .20 * u * u + .07 * saw(u * 1.5 + .6), -.5 + .52 * a ** .7, -.5 + .16 * a, -.5 + .47 * a ** .9][f]
def point(f, x, y): a = x / BENT; return (math.sin(a) * BENT, y, math.cos(a) * BENT - BENT - FOLD[f] * y * y)
def lift(i, rows): return .78 - .26 * (i % 3) if rows >= 3 else (.70 if i % 2 == 0 else .32)
def gone(share, count): return count if share <= .001 else max(0, min(int(math.floor((1 - min(1, max(0, share))) * 4 + .0001)), count - 3))
def order(k, count):
    if count == 6: return 1 + 2 * k if k < 3 else 2 * (k - 3)
    step = 3 if count % 5 == 0 else 5 if count % 2 == 0 else 4 if count % 3 == 0 else 3
    return (1 + k * step) % count


def ink(c, bright, alpha):
    mx = max(c)
    if mx <= 1e-4: return (0, 0, 0, alpha)
    r, g, b = [v / mx for v in c]; mn = min(r, g, b)
    if mn > .1:
        s = .9 / max(.02, 1 - mn); r, g, b = [min(1, max(0, .1 + (v - mn) * s)) for v in (r, g, b)]
    k = min(1, max(0, bright)) * .36
    return (r * k, g * k, b * k, min(1, max(0, alpha)))


def inside(f, x, y):
    half = SPAN[f] * .5 * BENT; tall = TALL[f] * BUILT; u = x / half
    return -1 <= u <= 1 and bottom(f, u) * tall <= y <= top(f, u) * tall


def build(f, state):
    """the port of WardShellRules.Build: a list of quads (four corners, four colours)"""
    Q = []; tint = TINT[f]; hot = state == 1
    face = ink(tint, .70, .62) if hot else ink(tint, .30, .46); low = ink(tint, .55, .66) if hot else ink(tint, .14, .56)
    rim = ink(tint, 1, 1 if hot else .96); band = ink(tint, .95, .80) if hot else ink(tint, .60, .58); cut = ink(tint, 1 if hot else .5, .6)
    tall = TALL[f] * BUILT; half = SPAN[f] * .5 * BENT; n = COLS + 1
    T = [np.array((u * half, top(f, u) * tall)) for u in [-1 + 2 * j / COLS for j in range(n)]]
    B = [np.array((u * half, bottom(f, u) * tall)) for u in [-1 + 2 * j / COLS for j in range(n)]]

    def quad(a, b, d, e, ca, cb, cd, ce): Q.append(([point(f, *a), point(f, *b), point(f, *d), point(f, *e)], [ca, cb, cd, ce]))

    def inw(a, to, m):
        w = to - a; l = np.linalg.norm(w)
        return a if l < 1e-4 else a + w * (min(m, l * .45) / l)

    def line(a, b, wide, ca, cb):
        w = b - a
        if np.dot(w, w) < 1e-8: return
        w = w / np.linalg.norm(w); s = np.array((-w[1], w[0])) * wide * .5
        quad(a - s, a + s, b + s * .4, b - s * .4, ca, ca, cb, cb)
    for j in range(COLS): quad(T[j], T[j + 1], B[j + 1], B[j], face, face, low, low)
    m = n * 2; ring = [None] * m; goal = [None] * m
    for j in range(n):
        mid = np.array((T[j][0] * .7, (T[j][1] + B[j][1]) * .5)); ring[j] = T[j]; goal[j] = mid; ring[m - 1 - j] = B[j]; goal[m - 1 - j] = mid
    clear = face[:3] + (0,)
    for k in range(m):
        j = (k + 1) % m
        a1 = inw(ring[k], goal[k], RIM); b1 = inw(ring[j], goal[j], RIM); a2 = inw(ring[k], goal[k], RIM + BAND); b2 = inw(ring[j], goal[j], RIM + BAND)
        quad(a1, b1, b2, a2, band, band, clear, clear); quad(ring[k], ring[j], b1, a1, rim, rim, rim, rim)
    h = COLS // 2; c0 = np.array((0, (T[h][1] + B[h][1]) * .5))
    line(T[h], B[h], .012, cut, cut); line(c0, inw(B[1], goal[1], RIM), .010, cut, clear); line(c0, inw(B[n - 2], goal[n - 2], RIM), .010, cut, clear)
    if state != 2: return Q
    crack = ink(tint, 1, 1); frm = np.array((half * .08, c0[1] + tall * .04))
    for k in range(5):
        a = k * 1.31 + .4; reach = 0.; d = np.array((math.cos(a), math.sin(a)))
        while reach < .6 and inside(f, *(frm + d * (reach + .05))): reach += .02
        if reach < .06: continue
        side = np.array((-d[1], d[0])); was = frm
        for s in (1, 2, 3):
            jog = 0 if s == 3 else (.12 if (k * 3 + s) % 2 == 0 else -.12) * reach
            at = frm + d * (reach * s / 3) + side * jog; line(was, at, .020 - .004 * s, crack, crack); was = at
    return Q


class Shot:
    """a small painter: solid things with depth first, then paint laid over the picture, far to near"""

    def __init__(s, w, h, eye, target, fov, sky=True):
        s.w, s.h = w * SS, h * SS; s.eye = np.array(eye, float); f = np.array(target, float) - s.eye; s.f = f / np.linalg.norm(f)
        s.r = np.cross((0, 1., 0), s.f); s.r /= np.linalg.norm(s.r); s.u = np.cross(s.f, s.r); s.foc = s.h * .5 / math.tan(math.radians(fov) * .5)
        yy = np.linspace(0, 1, s.h)[:, None, None]; hor = s.h * .5 + s.foc * s.f[1] / max(.2, math.hypot(s.f[0], s.f[2]))
        skyc = np.array((.58, .74, .93)) * (1 - yy) + np.array((.86, .90, .95)) * yy; gr = np.array((.74, .70, .63)) * (.92 + .16 * yy)
        s.img = np.where(np.arange(s.h)[:, None, None] < hor, skyc, gr) * np.ones((s.h, s.w, 3)); s.z = np.full((s.h, s.w), 1e9); s.paint = []

    def proj(s, P):
        P = np.asarray(P, float) - s.eye; z = P @ s.f
        return np.stack([s.w * .5 + s.foc * (P @ s.r) / np.maximum(z, .05), s.h * .5 - s.foc * (P @ s.u) / np.maximum(z, .05), z], -1)

    def tri(s, p, c, solid):
        x0 = max(int(math.floor(p[:, 0].min())), 0); x1 = min(int(math.ceil(p[:, 0].max())) + 1, s.w); y0 = max(int(math.floor(p[:, 1].min())), 0); y1 = min(int(math.ceil(p[:, 1].max())) + 1, s.h)
        if x0 >= x1 or y0 >= y1 or p[:, 2].min() < .1: return
        X, Y = np.meshgrid(np.arange(x0, x1) + .5, np.arange(y0, y1) + .5); d = (p[1, 1] - p[2, 1]) * (p[0, 0] - p[2, 0]) + (p[2, 0] - p[1, 0]) * (p[0, 1] - p[2, 1])
        if abs(d) < 1e-9: return
        a = ((p[1, 1] - p[2, 1]) * (X - p[2, 0]) + (p[2, 0] - p[1, 0]) * (Y - p[2, 1])) / d; b = ((p[2, 1] - p[0, 1]) * (X - p[2, 0]) + (p[0, 0] - p[2, 0]) * (Y - p[2, 1])) / d; g = 1 - a - b
        m = (a >= 0) & (b >= 0) & (g >= 0); z = a * p[0, 2] + b * p[1, 2] + g * p[2, 2]; zb = s.z[y0:y1, x0:x1]; m &= z < zb
        if not m.any(): return
        col = a[..., None] * c[0] + b[..., None] * c[1] + g[..., None] * c[2]; view = s.img[y0:y1, x0:x1]
        if solid: view[m] = col[m][:, :3]; zb[m] = z[m]
        else: al = col[..., 3:4]; view[m] = (col[..., :3] * al * 2.2 + view * (1 - al))[m]

    def solid(s, tris, cols):
        for t, c in zip(tris, cols): s.tri(s.proj(t), np.array([tuple(c) + (1,)] * 3), True)

    def quads(s, Q, depth=None):
        """painted quads in the world: kept, and laid on far to near by End"""
        for P, C in Q:
            pp = s.proj(P); s.paint.append((pp[:, 2].mean() if depth is None else depth, pp, np.array(C, float)))

    def end(s):
        for d, pp, C in sorted(s.paint, key=lambda q: -q[0]):
            s.tri(pp[[0, 1, 2]], C[[0, 1, 2]], False); s.tri(pp[[0, 2, 3]], C[[0, 2, 3]], False)
        im = Image.fromarray((np.clip(s.img, 0, 1) ** (1 / 1.0) * 255).astype(np.uint8)); return im.resize((s.w // SS, s.h // SS), Image.LANCZOS)

    def ribbon(s, a, b, wa, wb, ca, cb, depth=None):
        """a line that faces the eye, as the sheet of the moments paints them"""
        a = np.array(a, float); b = np.array(b, float); w = np.cross(b - a, s.eye - (a + b) * .5); n = np.linalg.norm(w)
        if n < 1e-9: return
        w /= n; s.quads([([a - w * wa * .5, a + w * wa * .5, b + w * wb * .5, b - w * wb * .5], [ca, ca, cb, cb])], depth)


LIGHT = np.array((-.45, .8, -.4)); LIGHT = LIGHT / np.linalg.norm(LIGHT)


def box(c, size, col, yaw=0.):
    c = np.array(c, float); h = np.array(size, float) * .5; cs, sn = math.cos(yaw), math.sin(yaw); T = []; C = []
    V = [c + np.array((cs * x * h[0] + sn * z * h[2], y * h[1], -sn * x * h[0] + cs * z * h[2])) for x in (-1, 1) for y in (-1, 1) for z in (-1, 1)]
    for f in ((0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)):
        n = np.cross(V[f[1]] - V[f[0]], V[f[2]] - V[f[0]]); n /= np.linalg.norm(n); k = .45 + .55 * abs(float(n @ LIGHT))
        T += [[V[f[0]], V[f[1]], V[f[2]]], [V[f[0]], V[f[2]], V[f[3]]]]; C += [tuple(np.array(col) * k)] * 2
    return T, C


def fighter(at, facing=0., lean=0., cloth=(.20, .19, .23)):
    """a plain man of boxes, 1.8 m: enough to judge whether he stays readable behind the plates"""
    x, z = at; T = []; C = []
    for c, sz, col in (((0, 1.25, 0), (.44, .62, .25), cloth), ((0, .88, 0), (.38, .2, .23), (.13, .13, .16)), ((0, 1.68, 0), (.2, .24, .21), (.62, .45, .36)),
                       ((-.11, .42, 0), (.15, .84, .17), (.15, .15, .19)), ((.11, .42, 0), (.15, .84, .17), (.15, .15, .19)),
                       ((-.3, 1.2, .02), (.12, .62, .13), cloth), ((.3, 1.2, .02), (.12, .62, .13), cloth)):
        cs, sn = math.cos(facing), math.sin(facing); cc = (x + cs * c[0] + sn * c[2] + lean * (c[1] - .9) * sn, c[1], z - sn * c[0] + cs * c[2] + lean * (c[1] - .9) * cs)
        t, k = box(cc, sz, col, facing); T += t; C += k
    return T, C


def shard(at, d, thick, length, roll=0.):
    """a plain four sided splinter (the streams of the clash use LookGear.Shard in the game)"""
    at = np.array(at, float); d = np.array(d, float); d /= np.linalg.norm(d); x = np.cross(d, (0, 1., 0) if abs(d[1]) < .9 else (1., 0, 0)); x /= np.linalg.norm(x); y = np.cross(d, x)
    ring = [at + d * length * .3 + (x * math.cos(roll + k * 1.5708) + y * math.sin(roll + k * 1.5708)) * thick for k in range(4)]; tip = at + d * length; T = []
    for k in range(4): T += [[at, ring[k], ring[(k + 1) % 4]], [ring[k], tip, ring[(k + 1) % 4]]]
    return T


def crystal(T, f, to_eye):
    """the colours of solid crystal: a dark heart, the faces that look at the light in the colour of the family"""
    C = []; dark = np.array([(.10, .04, .03), (.03, .09, .10), (.035, .02, .06), (.04, .09, .16)][f]); tint = np.array(ink(TINT[f], 1, 1)[:3]) * 2.2
    for t in T:
        n = np.cross(t[1] - t[0], t[2] - t[0]); l = np.linalg.norm(n); n = n / l if l > 1e-12 else n
        if n @ to_eye < 0: n = -n
        k = max(0., float(n @ LIGHT)) ** 1.5; C.append(tuple(dark + (tint - dark) * (.12 + .88 * k)))
    return C


def hsh(k, salt): return (math.sin(k * 12.9898 + salt * 78.233) * 43758.5453) % 1.


def ward(s, f, at, turn, share=1., hits=(), flash=(), burst=-1., t=0.):
    """one shell as WardBody places it: plates lost by the fixed order, struck ones lit or cracked, a burst flying"""
    n = COUNT[f]; rows = ROWS[f]; lost = [order(k, n) for k in range(gone(share, n))]; radius = .82; x0, z0 = at
    for i in range(n):
        a = turn + i * 2 * math.pi / n; out = np.array((math.sin(a), 0, math.cos(a))); right = np.array((math.cos(a), 0, -math.sin(a))); up = np.array((0, 1., 0))
        r = radius; y = lift(i, rows) * 1.8; size = 1.; state = 1 if i in flash else 2 if i in hits else 0
        fly = burst if burst >= 0 else (t if lost and i == lost[-1] and t > 0 else -1)
        if i in lost and fly < 0: continue
        if fly >= 0:
            u = min(1, fly / FLY); r += (1 - (1 - u) ** 2) * REACH; y += .35 * u; size = 1 - u * u; state = 1
        if i in flash: r -= .08
        Q = []; ro = math.radians(150 * (u if fly >= 0 else 0) * (1 if i % 2 == 0 else -1)); cr, sr = math.cos(ro), math.sin(ro)
        for P, C in build(f, state):
            W = [np.array((x0, 0, z0)) + out * r + up * y + right * ((p[0] * cr - p[1] * sr) * (radius / BENT) * size) + up * ((p[0] * sr + p[1] * cr) * size) + out * (p[2] * (radius / BENT) * size) for p in P]
            Q.append((W, C))
        s.quads(Q, float((np.array((x0, y, z0)) + out * r - s.eye) @ s.f))


def label(im, text):
    d = ImageDraw.Draw(im); d.rectangle((0, 0, im.width, 15), fill=(20, 20, 24)); d.text((4, 2), text, fill=(235, 235, 235)); return im


def ward_panels():
    near = []; far = []
    cases = ((0, 'whole', dict()), (1, 'struck: one plate lit, one cracked', dict(hits=(4,), flash=(0,))), (2, 'half strength: two gone, one flying', dict(share=.5, t=.12, hits=(0,))), (3, 'the break: plates fly out', dict(burst=.13)))
    for f, what, kw in cases:
        s = Shot(400, 420, (0, 1.55, -4.2), (0, 1.0, 0), 34); T, C = fighter((0, 0), .5); s.solid(T, C); ward(s, f, (0, 0), .35 + f * .2, **kw); near.append(label(s.end(), 'WARD %s near, %s' % (NAMES[f], what)))
    for f in range(4):
        # 15 m away with the lens of the game at 1080 lines (60 degrees upright), the true pixels doubled
        s = Shot(200, 120, (0, 2.2, -15), (0, .95, 0), 2 * math.degrees(math.atan(60 / 935.)), ); T, C = fighter((-.9, 0), .3); s.solid(T, C); T, C = fighter((1.0, .4), -.4, cloth=(.30, .22, .18)); s.solid(T, C)
        ward(s, f, (-.9, 0), .9 + f * .3, share=1. if f != 2 else .5); far.append(label(s.end().resize((400, 240), Image.NEAREST), 'WARD %s at 15 m (true pixels x2), right man has none' % NAMES[f]))
    return near, far


def clash_panel(b, mine, theirs, what):
    s = Shot(533, 300, (0, 1.75, -5.0), (0, 1.1, 0), 34); to_eye = -s.f
    for x, face, lean, cl in ((-1.6, 1.5708, .12, (.20, .19, .23)), (1.6, -1.5708, .12, (.30, .22, .18))):
        T, C = fighter((x, 0), face, lean * (1 if x < 0 else 1), cl); s.solid(T, C)
    A = np.array((-1.22, 1.25, 0)); B = np.array((1.22, 1.25, 0)); meet = A + (B - A) * (.5 + .36 * b); way = np.array((1., 0, 0))

    def frame(v, sign): return np.array((v[2] * sign, v[1], v[0] * 0)) + np.array((0, 0, 0))

    def loc(v, fwd):
        """local x, y across and z along the way fwd (a unit vector along world x)"""
        return np.array((v[2] * fwd, v[1], -v[0] * fwd))
    for f, fist, sign, strong in ((mine, A, 1., 1 + .15 * b), (theirs, B, -1., 1 - .15 * b)):
        span = abs(meet[0] - fist[0]); count = max(1, min(24, round(span / .07))); thick = [.05, .034, .075, .044][f] * strong; longer = [1, 1.1, .8, 1][f]; T = []; zs = span / (count * .07)
        for k in range(6):
            a = k * 1.0472 + .3; o = np.array((math.cos(a), math.sin(a), 0)); d = o + np.array((0, 0, .25 + .3 * hsh(k, f))); T += shard(fist + loc(o * .05 * strong, sign), loc(d, sign), thick * .9, (.15 + .1 * hsh(k, f + 1)) * longer, a)
        for k in range(count):
            a = k * 2.39996; o = np.array((math.cos(a), math.sin(a), 0)); d = np.array((0, 0, 1.)) + o * (.38 + .2 * hsh(k, f + 2)); T += shard(fist + loc(o * .04 * strong + np.array((0, 0, k * .07 * zs)), sign), loc(d, sign), thick, min((.15 + .3 * hsh(k, f + 3)) * longer, .45) * strong, a)
        s.solid(T, crystal(T, f, to_eye))
    # the crown: a half of each family, both swept towards the loser (ClashCrownRules.Size and Sweep)
    for f, side in ((mine, 1), (theirs, -1)):
        size = min(1.5, max(.5, 1 + .5 * b * side)); sw = .25 * side + 1.5 * b; sw = (-.08 if sw < 0 else .08) if abs(sw) < .08 else sw; thick = [.058, .038, .085, .050][f]; longer = [1, 1.15, .85, 1][f]; T = []
        for k in range(9):
            a = k * 2 * math.pi / 9 + .2 + (.35 if side < 0 else 0); o = np.array((math.cos(a), math.sin(a), 0)); d = o + np.array((0, 0, .42)); L = (.36 + .14 * hsh(k, 57 + f * 7)) * longer
            base = o * .07 * size; d = d / np.linalg.norm(d); tipv = base + d * L * size; base[2] *= sw; tipv = np.array((tipv[0], tipv[1], (.07 * 0 + d[2] * L * size) * sw)); dd = tipv - base
            T += shard(meet + loc(base, 1.), loc(dd, 1.), thick * size, float(np.linalg.norm(dd)), a)
        s.solid(T, crystal(T, f, to_eye))
    lead = mine if b >= 0 else theirs; push = way if b >= 0 else -way; toe = s.eye - meet; toe /= np.linalg.norm(toe); across = np.cross(way, toe); across /= np.linalg.norm(across)
    s.ribbon(meet - across * .16 + toe * .3, meet + across * .16 + toe * .3, .012, .012, ink(TINT[lead], 1, 1), ink(TINT[lead], 1, 1))
    marks = 0 if abs(b) < .12 else 1 if abs(b) < .45 else 2 if abs(b) < .8 else 3
    for k in range(marks):
        tip = meet + push * (.34 + .30 * k + .14 * .4) + toe * .32; arm = .36 - .05 * k
        for sg in (-1, 1):
            end = tip - push * arm + across * arm * sg; s.ribbon(tip, end, .11, .05, (0, 0, 0, .8), (0, 0, 0, .8), 1.); s.ribbon(tip, end, .065, .022, ink(TINT[lead], 1, .95 - .2 * k), ink(TINT[lead], 1, .95 - .2 * k), .9)
    return label(s.end(), 'CLASH %s (left, me) against %s: %s' % (NAMES[mine], NAMES[theirs], what))


def parry_panel(t, mine, theirs):
    s = Shot(266, 300, (0, 1.6, -3.2), (0, 1.2, 0), 36)
    T, C = fighter((-.75, 0), 1.5708); s.solid(T, C); T, C = fighter((.75, 0), -1.5708, 0, (.30, .22, .18)); s.solid(T, C)
    at = np.array((.05, 1.3, -.2)); alpha = 0 if t >= .35 else 1 - (t / .35) ** 2; u = min(1, t / .05); op = 1 - (1 - u) ** 3; mid = math.pi
    for k in range(8):
        f = mine if k % 2 == 0 else theirs; a = mid + math.radians(-62 + 124 * k / 7) * op; d = s.r * math.cos(a) + s.u * math.sin(a); n = np.cross(d, s.f)
        L = (.66 - .20 * abs(2 * k / 7 - 1) + .07 * ((k * 5) % 3 - 1)) * (.3 + .7 * op)
        for grow, wide, c0, c1 in ((1.05, .032 * 2.2, (0, 0, 0, .75 * alpha), (0, 0, 0, .75 * alpha)), (1., .032, ink(TINT[f], 1, alpha), ink(TINT[f], .7, alpha))):
            a0 = at - d * (.02 if grow > 1 else 0); m = a0 + d * L * grow * .22; tp = a0 + d * L * grow
            s.quads([([a0, m + n * wide * .5, tp, m - n * wide * .5], [c0, c0, c1, c0])], 2. if grow > 1 else 1.9)
    ring = .10 + .50 * (1 - (1 - min(1, t / .35)) ** 2)
    for k in range(20):
        a0 = mid - 1.5708 + k * math.pi / 10; a1 = a0 + math.pi / 10; f = theirs if k < 10 else mine; c = ink(TINT[f], 1, alpha)
        p0 = at + (s.r * math.cos(a0) + s.u * math.sin(a0)) * ring; p1 = at + (s.r * math.cos(a1) + s.u * math.sin(a1)) * ring; s.ribbon(p0, p1, .014, .014, c, c, 1.8)
    return label(s.end(), 'PARRY at %.2f s' % t)


def hand_outline(w, h):
    """the outline of a real right hand from above, fingers pointing up the picture, for the comparison"""
    im = Image.new('RGB', (w, h), (128, 133, 140)); d = ImageDraw.Draw(im); cx = w * .5; k = h / 300.
    pts = [(-52, 120), (-56, 20), (-58, -70), (-40, -74), (-36, 0), (-30, -96), (-10, -100), (-8, -2), (0, -108), (20, -106), (20, 2), (28, -84), (46, -80), (44, 30), (78, 0), (92, 14), (56, 70), (50, 120)]
    d.line([(cx - x * k, h * .5 - y * k + 10) for x, y in pts + pts[:1]], fill=(20, 20, 24), width=3); return label(im, 'a real hand from above (outline)')


def main():
    tmp, out = sys.argv[1], sys.argv[2]; near, far = ward_panels()
    cl = [clash_panel(0., 3, 0, 'even: no chevrons, halves alike'), clash_panel(.7, 3, 0, 'I am winning: crown and chevrons at him'), clash_panel(-.7, 1, 2, 'I am losing: crown and chevrons at me')]
    pa = [parry_panel(t, 3, 0) for t in (.02, .10, .26)]
    hp = {n: Image.open(os.path.join(tmp, 'hand_%s.png' % n)).convert('RGB') for n in ('front', 'quarter', 'top', 'side', 'far12', 'near12')}
    sheet = Image.new('RGB', (1600, 420 + 240 + 300 + 300 + 300), (10, 10, 12)); y = 0
    for i, p in enumerate(near): sheet.paste(p, (i * 400, y))
    y += 420
    for i, p in enumerate(far): sheet.paste(p, (i * 400, y))
    y += 240
    for i, p in enumerate(cl): sheet.paste(p, (i * 533, y))
    y += 300
    for i, p in enumerate(pa): sheet.paste(p, (i * 266, y))
    sheet.paste(label(hp['top'].resize((400, 300)), 'GRASP from above, fingers point down the picture'), (800, y)); sheet.paste(hand_outline(400, 300), (1200, y)); y += 300
    for i, (n, text) in enumerate((('front', 'GRASP near, from the front'), ('quarter', 'GRASP near, walking'), ('side', 'GRASP from its side'))): sheet.paste(label(hp[n].resize((400, 300)), text), (i * 400, y))
    sheet.paste(label(hp['far12'].resize((200, 150)).resize((400, 300)), 'GRASP far body at 12 m (lens 24 degrees)'), (1200, y))
    os.makedirs(os.path.dirname(out), exist_ok=True); sheet.save(out, quality=90); print('sheet', out, sheet.size)


if __name__ == '__main__': main()
