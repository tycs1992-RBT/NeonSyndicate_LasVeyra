"""The ruins of the Crystal Manor, where a new game begins and the story ends: a roofless Gothic hall, laid stone by stone, that
crystal has grown through. Run inside Blender:
  blender -b --factory-startup -t 4 -P kit_manor.py -- <Resources/Look/Kit or -> [+sheet <picture.jpg>] [names...]
Axes while modelling: X along the wall, Y across it (the side that is looked at is -Y), Z up; metres.
  manor_door     the middle of the great front up to 7.4 m, x +-7.5: three arches one behind the other, closed by crystal
  manor_rose     what stands on it: the rose window, its lower side broken out, and half a gable
  manor_wing     the whole wall beside it, x +-3.75, with a tall window
  manor_wing_low the same, fallen: high on its left side, low on its right
  manor_bay      one bay of the side arcade, x +-4: arch, two upper windows, a flying arch to a pier behind it
  manor_bay_worn its upper wall torn off, high on its left side
  manor_bay_low  two piers and the start of the arch
  manor_tower    the stair tower, broken off, with the great crystal in its top
  manor_aisle    9 m of a side aisle filled with what fell from its vault, 5.3 m thick, 6 m high: it swallows the low walls of the
                 old plan, sunk where those are lower
The sizes are mirrored in ManorRules.cs: change both together."""
import bpy, sys, os, math, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import kitlib
from kit_viaduct import solid, gem
from kitlib import fbm

RC, RR = 12.6, 4.3                     # the great rose: height of its middle, radius of the opening
sin, cos, pi = math.sin, math.cos, math.pi

# ------------------------------------------------------------------ tools

def circ(s, h):
    """the circles of a pointed arch with half span s and rise h: how far a centre lies past the middle, and the radius"""
    c = max(0., (h * h - s * s) / (2 * s)); return c, s + c

def span(s, spring, h, z):
    """half the opening of a pointed arch at a height, 0 above its tip"""
    if z <= spring: return s
    c, R = circ(s, h); d = R * R - (z - spring) ** 2
    return max(0., math.sqrt(d) - c) if d > 0 else 0.

def disc(cx, cz, r):
    """a round opening as a hole of a wall"""
    def f(z):
        d = r * r - (z - cz) ** 2; w = math.sqrt(d) if d > 0 else 0
        return (cx - w, cx + w) if w > .05 else None
    return f

def door(cx, s, spring, h, sill=-9.):
    def f(z):
        w = span(s, spring, h, z) if z > sill else 0
        return (cx - w, cx + w) if w > .05 else None
    return f

def parts(x0, x1, holes, z):
    """what is left of a course beside its openings; a third value tells which ends look into an opening"""
    L = [(x0, x1, '')]
    for h in holes:
        q = h(z)
        if q is None: continue
        M = []
        for a, b, e in L:
            if q[1] <= a or q[0] >= b: M.append((a, b, e)); continue
            if q[0] > a: M.append((a, q[0], e + 'X'))
            if q[1] < b: M.append((q[1], b, e + 'x'))
        L = M
    return [p for p in L if p[1] - p[0] > .12]

def carried(a, b, below):
    """how much of a stone from a to b lies on something"""
    return sum(max(0., min(b, q) - max(a, p)) for p, q in below) / (b - a)

def lay(k, x0, x1, z0, z1, y0, y1, holes=(), top=None, course=.62, length=1.35, cell=.75, ends='', sides='yY', fine='y'):
    """a wall of dressed stones round its openings; top(x) cuts it to a ruined line, and no stone hangs in the air. fine: the
    side with the small stones, the other one has large ones"""
    L = k.lod
    def one(side, course, length, cell, ya, yb):
        h = course * (1, 1.9, 3.4)[L]; le = length * (1, 1.8, 3.2)[L]; n = max(1, int(round((z1 - z0) / h))); zs = np.linspace(z0, z1, n + 1)
        if L == 0 and n > 2: zs[1:-1] += k.rng.uniform(-.07, .07, n - 1) * h
        below = [(x0, x1)]; sg = -1 if side == 'y' else 1; ys = ya + .08 if side == 'y' else yb - .08
        for i in range(n):
            za, zb = zs[i], zs[i + 1]; m = (za + zb) / 2; kept = [q for q in (f(m) for f in holes) if q]; runs = []
            for a, b, e in parts(x0, x1, holes, m):
                x = a
                while x < b - 1e-3:
                    c = x + k.rng.uniform(.65, 1.35) * le; c = b if b - c < le * .45 else c
                    if top is None or (min(top(x + .1 * (c - x)), top(c - .1 * (c - x))) >= m - h * .3 and carried(x, c, below) > .62):
                        if runs and abs(runs[-1][1] - x) < 1e-3: runs[-1][1] = c
                        else: runs.append([x, c])
                        kept.append((x, c)); f = side + ('X' if ('X' in e or 'X' in ends) and c >= b - 1e-3 else '') + ('x' if ('x' in e or 'x' in ends) and x <= a + 1e-3 else '')
                        # near the ragged line the other half of the wall may be lower: there a stone shows its back as well
                        if top is not None: f = ''.join(sorted(set(f + 'xXZ' + (('Y' if side == 'y' else 'y') if min(top(x), top(c)) < zb + 2. else ''))))
                        d = k.rng.normal(0, .012) if L == 0 else 0
                        k.block((x + .003, ya + (d if side == 'y' else 0), za + .003), (c - .003, yb + (d if side == 'Y' else 0), zb - .003), cell=cell, faces=f, chip=.7 if top is None else 1.1)
                    x = c
            below = kept
            if top is not None:      # a ruined wall gets its plain skin course by course, only where stones lie
                for a, b in runs:
                    z = za - (.04 if i else 0); V = np.array([(a + .02, ys, z), (b - .02, ys, z), (b - .02, ys, zb - .03), (a + .02, ys, zb - .03)]); k.add(V, np.array([(0, 1, 2, 3) if sg < 0 else (0, 3, 2, 1)]), .4, False)
                    for x, e in ((a + .07, -1), (b - .07, 1)): V = np.array([(x, ya + .03, z), (x, yb - .03, z), (x, yb - .03, zb - .03), (x, ya + .03, zb - .03)]); k.add(V, np.array([(0, 1, 2, 3) if e > 0 else (0, 3, 2, 1)]), .4, False)
    m = (y0 + y1) / 2 if len(sides) > 1 else None
    for q in sides:
        a, b = (y0, y1) if m is None else (y0, m) if q == 'y' else (m, y1); g = q == fine
        one(q, course * (1 if g else 1.5), length * (1 if g else 1.6), cell if g else 1.3, a, b)
        if top is None: behind(k, x0, x1, z0, z1, y0 + .08 if q == 'y' else y1 - .08, -1 if q == 'y' else 1, holes, top)

def behind(k, x0, x1, z0, z1, y, sg, holes, top):
    """a plain skin just behind the stones, so no daylight comes through a joint"""
    n = max(1, int(round((z1 - z0) / (.6 if k.lod == 0 else 1.3)))); zs = np.linspace(z0, z1, n + 1); V, F = [], []
    for i in range(n):
        for a, b, e in parts(x0, x1, holes, (zs[i] + zs[i + 1]) / 2):
            cut = max(1, int((b - a) / .8)) if top is not None else 1; xs = np.linspace(a, b, cut + 1)
            for j in range(cut):
                if top is not None and min(top(xs[j]), top(xs[j + 1])) < zs[i + 1] + 1.0: continue
                o = len(V); V += [(xs[j], y, zs[i]), (xs[j + 1], y, zs[i]), (xs[j + 1], y, zs[i + 1]), (xs[j], y, zs[i + 1])]; F.append((o, o + 1, o + 2, o + 3) if sg < 0 else (o, o + 3, o + 2, o + 1))
    if F: k.add(np.array(V), np.array(F), .4, False)

def arch(k, cx, s, spring, h, t, y0, y1, n, sides=(-1, 1), upto=1., faces='yYz', cell=.6, roll=0., rolls=None):
    """wedge stones of a pointed arch, both halves or one, whole or fallen"""
    c, R = circ(s, h); a1 = math.acos(min(1., c / (R + t))) * upto; m = max(2, int(round(n * (1, .55, .3)[k.lod]))); rm = R + t / 2
    for sx in sides:
        for i in range(m):
            b0, b1 = a1 * i / m, a1 * (i + 1) / m; end = upto < 1 and i == m - 1
            def warp(V, sx=sx):
                a = V[:, 0] / rm; r = V[:, 2]; x = np.maximum(-c + r * np.cos(a), -.004); return np.stack([cx + sx * x, V[:, 1], spring + r * np.sin(a)], 1)
            k.block((b0 * rm + .003, y0, R), (b1 * rm - .003, y1, R + t), cell=cell, faces=faces + ('XZ' if end else ''), warp=warp, flip=sx > 0, jit=.003)
        if roll and k.lod < 2:
            a = np.linspace(0, math.acos(min(1., c / R)) * upto * (.95 if upto < 1 else 1), 13 if k.lod == 0 else 6)
            for y in rolls or (y0 + .05, y1 - .05): k.tube(np.stack([cx + sx * np.maximum(-c + (R - .01) * np.cos(a), 0), np.full(len(a), y), spring + (R - .01) * np.sin(a)], 1), roll, 6, keep=1, cap=False)

        n = (14, 7, 4)[k.lod]; a = np.linspace(0, a1 * (1 if upto == 1 else .93), n + 1); x = lambda r: cx + sx * np.maximum(-c + r * np.cos(a), 0); z = lambda r: spring + r * np.sin(a)
        strip(k, x(R + .06), z(R + .06), y0 + .05, x(R + .06), z(R + .06), y1 - .05, (cx - sx * .0, spring))
        if 'y' in faces: strip(k, x(R + .05), z(R + .05), y0 + .08, x(R + t), z(R + t), y0 + .08, -1)
        if 'Y' in faces: strip(k, x(R + .05), z(R + .05), y1 - .08, x(R + t), z(R + t), y1 - .08, 1)

def strip(k, xa, za, ya, xb, zb, yb, look):
    """a plain band between two lines, just behind the stones; look: -1 or 1 for a face that looks along y, or the point (x, z) it looks at"""
    n = len(xa); V = np.concatenate([np.stack([xa, np.full(n, ya), za], 1), np.stack([xb, np.full(n, yb), zb], 1)]); F = np.array([(i, i + 1, n + i + 1, n + i) for i in range(n - 1)]); q = V[F[n // 2 - 1]]; m = np.cross(q[1] - q[0], q[2] - q[0])
    w = np.array([0, look, 0]) if not isinstance(look, tuple) else np.array([look[0], 0, look[1]]) - q.mean(0) * [1, 0, 1]; k.add(V, F if m @ w > 0 else F[:, ::-1], .4, False)

def hoop(k, cx, cz, r, r1, y0, y1):
    """the same for a round opening"""
    a = np.linspace(0, 2 * pi, (45, 23, 13)[k.lod]); c, s = np.cos(a), np.sin(a); f = lambda q: (cx + q * c, cz + q * s)
    strip(k, *f(r + .06), y0 + .05, *f(r + .06), y1 - .05, (cx, cz)); strip(k, *f(r + .05), y0 + .08, *f(r1), y0 + .08, -1); strip(k, *f(r + .05), y1 - .08, *f(r1), y1 - .08, 1)

def loop(k, cx, y, cz, r, rad, n, seg=5, keep=2, a0=0., a1=2 * pi):
    a = np.linspace(a0, a1, max(5, n)); k.tube(np.stack([cx + r * np.cos(a), np.full(len(a), y), cz + r * np.sin(a)], 1), rad, seg, keep=keep, cap=False)

def heap(k, items, z=0.):
    """dressed stones lying about, half sunk: (x, y, half height, turn)"""
    for x, y, h, a in items:
        first = len(k.V); k.block((-h * 1.25, -h * .9, -h * .7), (h * 1.25, h * .9, h * .7), cell=.35, faces='xXyYZ', chip=1.2, r=.07)
        for i in range(first, len(k.V)):
            V = k.V[i]; c, s = cos(a), sin(a); t = .22 * sin(a * 7); V = np.stack([V[:, 0], V[:, 1] * cos(t) - V[:, 2] * sin(t), V[:, 1] * sin(t) + V[:, 2] * cos(t)], 1); k.V[i] = np.stack([x + V[:, 0] * c - V[:, 1] * s, y + V[:, 0] * s + V[:, 1] * c, z + h * .35 + V[:, 2]], 1)

def lens(k, cx, y, cz, r, th, n=8, turn=0., keep=2, lean=0.):
    """a pane of cut crystal: flat, thicker in its middle, looked at from both sides"""
    if k.lod > keep: return
    n = n if k.lod == 0 else 6; a = np.arange(n) * 2 * pi / n + turn; V = [(cx + r * cos(q), y, cz + r * sin(q)) for q in a] + [(cx + r * .55 * cos(q + .2), y - th * .8, cz + r * .55 * sin(q + .2)) for q in a] + [(cx, y - th, cz), (cx, y + th, cz)]
    F = [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)] + [(n + i, n + (i + 1) % n, 2 * n) for i in range(n)] + [(i, (i + 1) % n, 2 * n + 1) for i in range(n)]
    solid(k, V, F, 'crystal', free=np.array([.93] * n + [.99] * n + [1., .96]))

def buttress(k, cx, y, w, steps, d=-1, pin=0., torn=False):
    """stepped buttress against a wall whose face lies at y; steps: (from, to, how far it stands out)"""
    for q, (a, b, out) in enumerate(steps):
        n = max(1, int(round((b - a) / (.85, 2.2, 9.)[k.lod]))); zs = np.linspace(a, b, n + 1); lo, hi = sorted((y - d * .05, y + d * out)); f = 'xX' + ('y' if d < 0 else 'Y')
        for i in range(n):
            last = i == n - 1; r = k.rng.uniform(.0, .35) if torn and last and q == len(steps) - 1 else 0
            k.block((cx - w / 2 + r * .3, lo, zs[i] + .003), (cx + w / 2 - r, hi, zs[i + 1] - .003), cell=.6, faces=f + ('Z' if last else ''), chip=.8)
        if k.lod < 2 and not (torn and q == len(steps) - 1):      # the sloping stone that throws the rain off
            lo, hi = sorted((y - d * .02, y + d * (out + .08))); k.block((cx - w / 2 - .07, lo, b - .02), (cx + w / 2 + .07, hi, b + .16), cell=.6, faces=f + 'zZ', r=.05)
    if pin: k.pinnacle(cx, y + d * steps[-1][2] * .55, steps[-1][1] + .1, pin, w * .86) if k.lod < 2 else k.lathe(cx, y + d * steps[-1][2] * .5, [(w * .55, steps[-1][1]), (w * .42, steps[-1][1] + pin * .4), (.03, steps[-1][1] + pin)], 4, smooth=False, rot=pi / 4)

def string(k, x0, x1, y0, y1, z, out=.2, high=.28, corbels=0., ends=''):
    """a moulded course that stands out on both sides, on small corbels in front"""
    k.course(x0, x1, y0 - out, y1 + out, z, z + high, 1.5, faces='yYzZ' + ends, cell=.8)
    if k.lod == 0: k.course(x0, x1, y0 - out * .55, y1 + out * .55, z - .13, z, 1.9, faces='yYz' + ends, cell=.9)
    if corbels and k.lod < 2:
        for x in np.arange(x0 + corbels / 2, x1, corbels * (1 if k.lod == 0 else 2)): k.block((x - .12, y0 - out * .95, z - .42), (x + .12, y0 + .02, z - .10), cell=.5, faces='xXyz', r=.05)

def plinth(k, x0, x1, y0, y1, holes=(), ends=''):
    for a, b, e in parts(x0, x1, holes, .3):
        f = 'yYZ' + ''.join(sorted(set(e + ends))); k.course(a, b, y0 - .30, y1 + .30, -.45, .48, 1.6, faces=f, cell=.8); k.course(a, b, y0 - .15, y1 + .15, .48, .92, 1.5, faces=f, cell=.8)

def shard(k, items, y=0.):
    """crystals: (x, y, z, dx, dy, dz, length, radius, keep)"""
    for x, yy, z, dx, dy, dz, h, r, kp in items: gem(k, (x, y + yy, z), (dx, dy, dz), h, r, 6, keep=kp)

# ------------------------------------------------------------------ the great front

def manor_door(k):
    L = k.lod; X, Y0, Y1 = 7.5, -1., 1.; c, R = circ(1.75, 2.9); order = lambda i: (R + .42 * i - c, math.sqrt((R + .42 * i) ** 2 - c * c))
    so, ho = R + 1.17 - c, math.sqrt((R + 1.17) ** 2 - c * c); gate = door(0, so, 3.1, ho); plinth(k, -X, X, Y0, Y1, (gate,), 'xX'); lay(k, -X, X, .9, 7.1, Y0, Y1, (gate,), ends='xX')
    # the door: three arches, each a step deeper, on slim columns
    deep = ((-.30, .55), (-.66, -.22), (-1.05, -.58))
    for i, (a, b) in enumerate(deep):
        s, h = order(i); arch(k, 0, s, 3.1, h, .42, a, b if L == 0 else .3, (9, 10, 11)[i], faces='yz', cell=.7, roll=.085, rolls=(a + .02,))
        for sx in (-1, 1):
            lo, hi = sorted((sx * s, sx * (s + .42))); n = 4 if L == 0 else 1; zs = np.linspace(.0, 2.9, n + 1)
            for j in range(n): k.block((lo, a, zs[j] + .003), (hi, .6, zs[j + 1] - .003), cell=.7, faces='y' + ('x' if sx > 0 else 'X'))
            k.block((lo - .05, a - .07, 2.9), (hi + .05, .6, 3.12), cell=.6, faces='yzZxX', keep=1)
            if L < 2: k.shaft(sx * (s - .02), a - .02, .42, 2.9, .115, 8, ring=False)
    # behind the door stands the crystal that closed it
    k.block((-2., .30, 0), (2., .42, 6.6), cell=1.2, faces='y')
    shard(k, ((0., -.2, -.2, .02, -.05, 1, 5.3, .62, 2), (-.95, -.25, -.2, -.10, -.08, 1, 4.2, .50, 2), (.98, -.2, -.2, .12, -.05, 1, 3.9, .48, 2), (-.45, -.75, -.2, -.12, -.35, 1, 2.6, .34, 1), (.55, -.8, -.2, .16, -.40, 1, 2.2, .32, 1),
        (1.45, -.7, -.2, .35, -.45, 1, 1.7, .26, 1), (-1.5, -.8, -.2, -.38, -.5, 1, 1.5, .25, 1), (.05, -1.25, -.2, .05, -.7, 1, 1.35, .22, 0), (-.9, -1.3, -.2, -.3, -.8, 1, 1.0, .17, 0), (1.0, -1.35, -.2, .3, -.9, 1, .9, .16, 0)))
    string(k, -X, X, Y0, Y1, 7.1, corbels=.94, ends='xX'); front(k, 0)
    if L < 2: heap(k, ((3.4, -3.3, .42, .5), (4.6, -2.9, .30, 1.3), (5.4, -4.2, .50, 2.2), (2.6, -4.6, .28, .2), (-4.2, -3.0, .30, .9)))

def front(k, part):
    """the four buttresses of the front, their lowest step with the door, the others with the rose"""
    for sx, d, steps, pin in ((-1, -1, ((-.4, 6.3, 1.45), (6.3, 11.8, 1.10), (11.8, 17.0, .75)), 5.2), (1, -1, ((-.4, 6.3, 1.45), (6.3, 11.0, 1.10)), 0.), (-1, 1, ((-.4, 6.3, 1.0), (6.3, 15.6, .6)), 0.), (1, 1, ((-.4, 6.3, 1.0), (6.3, 13.0, .6)), 0.)):
        buttress(k, sx * 6.85, d * 1., 1.25, steps[:1] if part == 0 else steps[1:], d=d, pin=0. if part == 0 else pin, torn=part > 0 and not pin and d < 0)

def manor_rose(k):
    L = k.lod; X, Y0, Y1 = 7.5, -1., 1.; rose = disc(0, RC, RR + .60); high = disc(0, 20.4, .95)
    rake = lambda x: 18.1 + 6.5 * (1 - abs(x) / X); wild = lambda x: 21.6 - x * .85 + .7 * sin(x * 2.1) + .35 * sin(x * 5.1 + 1); top = lambda x: rake(x) if x < .5 else min(rake(x), wild(x))
    lay(k, -X, X, 7.1, 18., Y0, Y1, (rose,), ends='xX', cell=.95, course=.68, length=1.45); lay(k, -X, X, 18., 24.6, Y0, Y1, (high,), top)
    # the rose: a ring of wedge stones, two mouldings, twelve petals round a heart; its lower right side is broken out
    k.ring(0, RC, RR, RR + .74, Y0 - .06, Y1 + .04, (22, 24, 14)[L], a0=-pi / 2, faces='yYz', cell=1.4); hoop(k, 0, RC, RR, RR + .7, Y0 - .06, Y1 + .04)
    if L < 2: loop(k, 0, Y0 - .02, RC, RR + .76, .13, (51, 25)[L], 6); loop(k, 0, Y0 + .02, RC, RR + .02, .17, (51, 25)[L], 6); loop(k, 0, Y1 - .02, RC, RR + .02, .13, (41, 25)[L], 5, keep=0)
    broken = lambda a: -80 < (math.degrees(a) + 180) % 360 - 180 < -8; y = -.42
    if L < 2: loop(k, 0, y, RC, RR - .34, .13, (45, 21)[L], 6, a0=math.radians(-6), a1=math.radians(278)); loop(k, 0, y, RC, 1.08, .16, (25, 13)[L], 6)
    lens(k, 0, y, RC, .98, .30, 10)
    for j in range(12):
        a = j * pi / 6; b = a + pi / 12
        if not broken(b): k.tube([(1.12 * cos(b), y, RC + 1.12 * sin(b)), (2.2 * cos(b), y, RC + 2.2 * sin(b)), ((RR - .3) * cos(b), y, RC + (RR - .3) * sin(b))], [.115, .09, .10], 6, keep=1)
        if broken(a): continue
        px, pz = 2.86 * cos(a), RC + 2.86 * sin(a)
        if L < 2: loop(k, px, y, pz, .72, .075, (17, 9)[L], 5)
        if j not in (4, 9): lens(k, px, y, pz, .66 if L < 2 else .8, .15, 8, a)
        if L == 0 and not broken(b): lens(k, 3.62 * cos(b), y, RC + 3.62 * sin(b), .20, .09, 6, b, keep=0)
    shard(k, ((2.3, -.2, 8.9, .15, -.45, 1, 3.6, .50, 2), (3.3, -.3, 9.9, -.35, -.5, .8, 2.9, .42, 2), (1.3, -.35, 8.5, -.25, -.55, 1, 2.6, .36, 1), (3.9, -.5, 11.2, -.75, -.75, .35, 2.1, .32, 1), (2.9, -.6, 9.3, .35, -1, .25, 1.9, .30, 1), (3.6, -.8, 10.3, .6, -1, .1, 1.5, .24, 0), (1.9, -.7, 8.6, .1, -1, .3, 1.4, .22, 0), (2.6, .5, 9.2, .2, .9, .5, 2.0, .32, 1)))
    string(k, -X, X, Y0, Y1, 17.8, .24, .32, corbels=.94, ends='xX')
    # the gable: its left side whole, with a sloping coping, crockets and the last finial
    if L < 2: k.ring(0, 20.4, .95, 1.34, Y0 - .05, Y1, 7, a0=-pi / 2, faces='yYz', cell=1.1); hoop(k, 0, 20.4, .95, 1.3, Y0 - .05, Y1)
    gem(k, (0, 0, 19.6), (.04, 0, 1), 1.65, .30, both=True, keep=1)
    d = np.array([X + .1, 0, 6.6]); l = np.linalg.norm(d); d /= l; up = np.array([-d[2], 0, d[0]]); n = (8, 4, 2)[L]
    for i in range(n):
        def warp(V): return np.stack([-X - .1 + V[:, 0] * d[0] + V[:, 2] * up[0], V[:, 1], 18.05 + V[:, 0] * d[2] + V[:, 2] * up[2]], 1)
        k.block((l * i / n + .003, -1.24, -.12), (l * (i + 1) / n - .003, 1.24, .30), cell=.8, faces='yYzZ' + ('X' if i == n - 1 else '') + ('x' if i == 0 else ''), warp=warp, r=.06)
    if L == 0:
        for i in range(8): p = np.array([-X - .1, 0, 18.05]) + d * (.7 + i * 1.2) + up * .28; k.crocket((p[0], -.9, p[2]), up * .8 + d * .3, up, .42)
    k.finial(.05, 0, 24.75, 1.9, .42) if L < 2 else k.lathe(.05, 0, [(.3, 24.6), (.34, 25.6), (.03, 26.6)], 4, smooth=False)
    shard(k, tuple((x, y, top(x) - 1.3, dx, dy, 1, h, r, q) for x, y, dx, dy, h, r, q in ((1.9, .1, .30, -.1, 3.9, .44, 2), (2.8, -.2, .5, -.3, 3.0, .34, 1), (1.3, .3, .1, .3, 2.9, .30, 1), (3.8, .1, .6, -.1, 2.5, .28, 1), (4.8, .2, .7, .2, 2.0, .22, 0))))
    front(k, 1)
    shard(k, ((6.7, -1.5, 10.8, .1, -.35, 1, 2.0, .30, 1), (7.1, -1.4, 10.8, .45, -.2, 1, 1.4, .22, 1), (6.4, -1.8, 10.7, -.3, -.5, 1, 1.1, .18, 0)))

def tall(k, whole, top=None):
    """the tall window of a wing: an arch on slim columns, a post with a small round over it, some panes left"""
    s, sill, spring, h = 1.05, 2.7, 8.4, 2.05; Y0, Y1 = -1., 1.; L = k.lod; up = 1. if whole else .0
    k.block((-s - .25, Y0 - .16, sill - .22), (s + .25, Y1 + .10, sill + .04), cell=.8, faces='xXyYzZ', r=.05)
    if whole: arch(k, 0, s, spring, h, .46, Y0 - .06, Y1 + .02, 7, roll=.10, rolls=(Y0 + .04,))
    zt = spring if whole else 6.6; n = (6, 2, 1)[L]; zs = np.linspace(sill, zt, n + 1)
    for sx in (-1, 1):
        e = zt if sx < 0 or whole else 5.1; zs = np.linspace(sill, e, n + 1); lo, hi = sorted((sx * s, sx * (s + .42)))
        for i in range(n): k.block((lo, Y0 - .05, zs[i] + .003), (hi, Y1, zs[i + 1] - .003), cell=.8, faces='yY' + ('x' if sx > 0 else 'X') + ('Z' if not whole and i == n - 1 else ''))
        if L < 2: k.shaft(sx * (s - .03), Y0 + .05, sill, e - .02, .10, 7, ring=False)
    y = -.35
    if L < 2:
        k.tube([(0, y, sill), (0, y, (7.6 if whole else 5.2))], [.09, .08], 6, keep=1)
        for z in np.arange(sill + 1.45, 7.6 if whole else 5.2, 1.45): k.tube([(-s, y, z), (s, y, z)], .05, 5, keep=0)
    if whole:
        if L < 2:
            loop(k, 0, y, 8.75, .52, .07, (17, 9)[L], 5)
            for sx in (-1, 1): a = np.linspace(0, 1, 7); k.tube(np.stack([sx * (s - (s - .0) * a), np.full(7, y), 7.6 + .9 * np.sin(a * pi)], 1), .06, 5, keep=0)
        lens(k, 0, y, 8.75, .47, .14, 8)
    for j, (x, z) in enumerate(((-.52, 3.45), (.52, 3.45), (-.52, 4.9), (.52, 6.35), (-.52, 6.35))):
        if whole or z < 4: solid(k, [(x - .46, y, z - .68), (x + .46, y, z - .68), (x + .46, y, z + .66), (x - .46, y, z + .66), (x, y - .11, z), (x, y + .11, z)], [(0, 1, 4), (1, 2, 4), (2, 3, 4), (3, 0, 4), (0, 1, 5), (1, 2, 5), (2, 3, 5), (3, 0, 5)], 'crystal', free=np.array([.9, .92, .95, .93, 1., .96]))

def manor_wing(k):
    X, Y0, Y1 = 3.75, -1., 1.; win = door(0, 1.40, 8.4, 2.42, 2.6)
    plinth(k, -X, X, Y0, Y1, ends='xX'); lay(k, -X, X, .9, 14., Y0, Y1, (win,), ends='xX'); tall(k, True); string(k, -X, X, Y0, Y1, 13.9, .24, .34, corbels=.94, ends='xX')
    # a pierced parapet
    k.course(-X, X, -.95, -.6, 14.24, 14.55, 1.5, faces='yYZ', cell=.8); k.course(-X, X, -1.0, -.55, 15.25, 15.52, 1.7, faces='yYzZ', cell=.8)
    if k.lod < 2:
        for x in np.arange(-X + .35, X, .68): k.block((x - .11, -.92, 14.55), (x + .11, -.63, 15.25), cell=.5, faces='xXyY')
    k.course(-X, X, -.55, 1.1, 14.20, 14.30, 1.6, faces='ZY', cell=1.2)

def manor_wing_low(k):
    X, Y0, Y1 = 3.75, -1., 1.; top = lambda x: 9.6 - (x + X) * .82 + .8 * sin(x * 2.7 + .5) + .4 * sin(x * 6.1); win = door(0, 1.40, 30., 2.42, 2.6)
    plinth(k, -X, X, Y0, Y1, ends='xX'); lay(k, -X, X, .9, 11.5, Y0, Y1, (win,), top); tall(k, False)
    shard(k, ((-.2, .0, 2.4, -.15, -.25, 1, 4.4, .50, 2), (.5, -.2, 2.4, .25, -.3, 1, 3.1, .38, 2), (-.75, -.3, 2.5, -.35, -.45, 1, 2.1, .28, 1), (2.9, 0, 4.0, .4, -.2, 1, 2.0, .30, 1), (2.3, -.4, 4.6, -.1, -.5, 1, 1.4, .22, 1), (.1, -.8, 2.6, 0, -1, .5, 1.3, .22, 0)))
    if k.lod < 2: heap(k, ((1.6, -2.4, .45, .4), (2.9, -2.0, .32, 1.6), (.4, -2.9, .30, 2.4), (3.3, -3.3, .50, .1), (4.4, -1.2, .40, .8)))

# ------------------------------------------------------------------ the side arcades

AY0, AY1, AS, ASP, ARI = -.6, .6, 3.12, 4.2, 3.9          # faces of the arcade wall, half span of its arch, spring, rise

def cluster(k, x, top=ASP, sides=(-1, 1)):
    """a pier of the arcade: a square core with half columns; x is its middle, half of it belongs to the next bay"""
    L = k.lod; w = .88; lo, hi = (x, x + w) if x < 0 else (x - w, x)
    k.block((lo, -1.02, -.4), (hi, 1.02, .40), cell=.8, faces='yYZxX', r=.06); k.block((lo, -.86, .40), (hi - (.06 if x < 0 else 0), .86, .74), cell=.8, faces='yYZxX', r=.05, keep=1)
    n = (5, 2, 1)[L]; zs = np.linspace(.7 if L < 2 else .4, top, n + 1)
    for i in range(n): k.block((lo, AY0, zs[i] + .003), (hi, AY1, zs[i + 1] - .003), cell=.8, faces='yYxX' + ('Z' if i == n - 1 else ''))
    if L < 2:
        e = hi if x < 0 else lo
        for y in (AY0 + .12, AY1 - .12): k.shaft(e, y, .72, top - .26, .13, 7, ring=False)
        for y in (AY0, AY1): k.shaft(x + (.34 if x < 0 else -.34), y, .72, top - .26, .15, 7, ring=False)
        k.block((lo, AY0 - .22, top - .26), (hi + (.10 if x < 0 else 0), AY1 + .22, top + .02), cell=.8, faces='yYzZxX', r=.05)

def flyer(k):
    """the flying arch over the aisle and the pier it leans on"""
    L = k.lod; y0, y1, w = AY1 - .05, 4.45, .30; n = (7, 4, 2)[L]
    for i in range(n):
        def warp(V):
            t = V[:, 1]; y = y0 + (y1 - y0) * t; lo = 8.6 + 3.1 * np.sqrt(np.maximum(0, 1 - t ** 2)) - .0 * t; hi = 12.75 - 2.75 * t; return np.stack([V[:, 0], y, lo + (hi - lo) * V[:, 2]], 1)
        k.block((-w, i / n + .0008, 0), (w, (i + 1) / n - .0008, 1), cell=.9, r=.012, faces='xXzZ', warp=warp, chip=0, amt=.002, jit=.001, rot=0)
    zs = np.linspace(-.4, 9.9, (11, 5, 2)[L])
    for i in range(len(zs) - 1): k.block((-.52, y1 - .1, zs[i] + .003), (.52, y1 + 1.0, zs[i + 1] - .003), cell=.7, faces='xXyY' + ('Z' if i == len(zs) - 2 else ''))
    k.pinnacle(0, y1 + .45, 10., 3.6, .92) if L < 2 else k.lathe(0, y1 + .45, [(.55, 9.9), (.4, 11.4), (.03, 13.6)], 4, smooth=False, rot=pi / 4)

def manor_bay(k):
    X = 4.; under = door(0, AS + .40, ASP, circ_out(.40)); wins = tuple(door(s * 1.42, .96, 11.35, 1.62, 9.75) for s in (-1, 1)); L = k.lod
    cluster(k, -X); cluster(k, X); arch(k, 0, AS, ASP, ARI, .5, AY0 - .05, AY1 + .05, 11, roll=.10)
    lay(k, -X, X, ASP, 9.0, AY0, AY1, (under,), ends='xX'); string(k, -X, X, AY0, AY1, 8.95, .18, .26, ends='xX'); lay(k, -X, X, 9.2, 13.3, AY0, AY1, wins, course=.58, length=1.1, ends='xX')
    for s in (-1, 1):
        arch(k, s * 1.42, .66, 11.35, 1.25, .32, AY0 - .04, AY1 + .03, 5, roll=.06, rolls=(AY0 + .02,)); k.block((s * 1.42 - .8, AY0 - .12, 9.62), (s * 1.42 + .8, AY1 + .06, 9.80), cell=.8, faces='yYzZxX', r=.04, keep=1)
        for q in (-1, 1): lo, hi = sorted((s * 1.42 + q * .66, s * 1.42 + q * .96)); k.block((lo, AY0 - .03, 9.8), (hi, AY1, 11.35), cell=.7, faces='yY' + ('x' if q > 0 else 'X'))
        if s < 0: lens(k, s * 1.42, 0, 11.6, .56, .13, 8); solid(k, [(s * 1.42 - .6, 0, 9.85), (s * 1.42 + .6, 0, 9.85), (s * 1.42 + .6, 0, 11.0), (s * 1.42 - .6, 0, 11.0), (s * 1.42, -.12, 10.4), (s * 1.42, .12, 10.4)], [(0, 1, 4), (1, 2, 4), (2, 3, 4), (3, 0, 4), (0, 1, 5), (1, 2, 5), (2, 3, 5), (3, 0, 5)], 'crystal', free=np.array([.9, .92, .95, .93, 1., .96]))
    if L < 2: k.shaft(-X + .02, AY0 - .02, 4.2, 8.95, .11, 7, ring=False)
    string(k, -X, X, AY0, AY1, 13.2, .22, .32, corbels=.8, ends='xX'); k.course(-X, X, AY0 - .1, AY0 + .35, 13.52, 13.95, 1.3, faces='yYZxX', cell=.8); flyer(k)

def circ_out(t):
    """the rise of the arcade's arch, t further out"""
    c, R = circ(AS, ARI); return math.sqrt((R + t) ** 2 - c * c)

def manor_bay_worn(k):
    X = 4.; under = door(0, AS + .40, ASP, circ_out(.40)); top = lambda x: 12.6 - (x + X) * .50 + .7 * sin(x * 2.4 + 1.) + .35 * sin(x * 6.3); win = door(-1.42, .96, 30., 1.62, 9.75)
    cluster(k, -X); cluster(k, X); arch(k, 0, AS, ASP, ARI, .5, AY0 - .05, AY1 + .05, 11, roll=.10); lay(k, -X, X, ASP, 9.0, AY0, AY1, (under,), lambda x: 14. - max(0, x - 1.5) * 2.4); string(k, -X, 1.6, AY0, AY1, 8.95, .18, .26, ends='xX'); lay(k, -X, X, 9.2, 13.0, AY0, AY1, (win,), lambda x: top(x) if x < 1.4 else 0., course=.58, length=1.1)
    shard(k, ((2.2, 0, 8.2, .25, -.15, 1, 2.7, .38, 2), (2.9, .1, 7.6, .55, .1, 1, 2.0, .30, 1), (1.4, -.2, 8.9, -.1, -.35, 1, 1.7, .26, 1), (3.5, -.1, 6.7, .8, -.25, 1, 1.5, .24, 1), (-1.4, 0, 9.6, .05, -.1, 1, 1.9, .26, 1), (2.6, -.4, 7.9, .2, -1, .5, 1.2, .2, 0)))

def manor_bay_low(k):
    X = 4.; L = k.lod; cluster(k, -X, 4.2); cluster(k, X, 2.4)
    arch(k, 0, AS, ASP, ARI, .5, AY0 - .05, AY1 + .05, 11, sides=(-1,), upto=.42, roll=.10)
    under = door(0, AS + .40, ASP, circ_out(.40)); lay(k, -X, X, ASP, 7.4, AY0, AY1, (under,), lambda x: 7.3 - (x + X) * 1.5 + .4 * sin(x * 5) if x < 0 else 0.)
    shard(k, ((3.5, 0, 2.0, -.1, -.1, 1, 2.6, .36, 2), (3.8, -.2, 2.0, .35, -.35, 1, 1.8, .28, 1), (3.2, .3, 2.0, -.45, .3, 1, 1.5, .24, 1), (-2.4, 0, 6.6, .5, -.1, 1, 1.9, .28, 1), (1.6, -.5, -.2, .2, -.2, 1, 1.5, .24, 1), (1.2, -.2, -.2, -.4, .1, 1, .9, .16, 0)))
    if L < 2: heap(k, ((.6, .4, .52, .3), (-.8, -.7, .40, 1.2), (1.9, .9, .36, 2.1), (-1.6, 1.0, .30, .7), (.2, -1.6, .32, 1.9), (2.4, -1.4, .44, .4)))

# ------------------------------------------------------------------ the stair tower

def manor_tower(k):
    L = k.lod; n = 8; r = 2.7; w = 2 * r * math.tan(pi / n); H = 23.; edge = lambda a: 20.6 + 2.2 * sin(a * 1. + .6) + .9 * sin(a * 3 + 2)
    z0 = -.4; rows = np.linspace(z0, H, (29, 13, 6)[L] + 1); slit = {(3, 0), (11, 2), (19, 4), (8, 6), (16, 6), (23, 1)}
    for i in range(len(rows) - 1):
        a0, a1 = rows[i], rows[i + 1]; m = (a0 + a1) / 2; out = .28 if m < 1.2 else 0
        for s in range(n):
            t = s * 2 * pi / n
            if m > edge(t): continue
            c, q = cos(t), sin(t); warp = lambda V, c=c, q=q: np.stack([V[:, 0] * c + V[:, 1] * q, V[:, 0] * q - V[:, 1] * c, V[:, 2]], 1)
            f = 'Y' + ('Z' if a1 > edge(t) - 1.2 else ''); ro = r + out; ww = w / 2 * ro / r
            if L == 0 and (i, s) in slit or L == 0 and (i - 1, s) in slit: k.block((-ww, ro - .6, a0 + .003), (-.16, ro, a1 - .003), cell=.8, faces=f + 'X', warp=warp, flip=True); k.block((.16, ro - .6, a0 + .003), (ww, ro, a1 - .003), cell=.8, faces=f + 'x', warp=warp, flip=True); k.block((-.2, ro - .7, a0), (.2, ro - .42, a1), cell=.8, faces='Y', warp=warp, flip=True); continue
            cut = (0,) if (i + s) % 2 and L == 0 else ()
            if cut: j = k.rng.uniform(-.35, .35); k.block((-ww, ro - .6, a0 + .003), (j - .003, ro, a1 - .003), cell=.8, faces=f, warp=warp, flip=True); k.block((j + .003, ro - .6, a0 + .003), (ww, ro, a1 - .003), cell=.8, faces=f, warp=warp, flip=True)
            else: k.block((-ww, ro - .6, a0 + .003), (ww, ro, a1 - .003), cell=.8, faces=f, warp=warp, flip=True)
    # a skin behind the joints, the inside of the torn top, mouldings, corner rolls
    q = (r - .07) / cos(pi / n)
    for i in range(n):
        t0, t1 = (i - .5) * 2 * pi / n, (i + .5) * 2 * pi / n; zs = np.linspace(z0, edge(i * 2 * pi / n) - .9, 9 if L < 2 else 3); V = np.array([(q * sin(t), -q * cos(t), z) for z in zs for t in (t0, t1)]); F = np.array([(j * 2, j * 2 + 1, j * 2 + 3, j * 2 + 2) for j in range(len(zs) - 1)]); k.add(V, F if outward(V, F[0]) else F[:, ::-1], .4, False)
    a = np.arange(n + 1) * 2 * pi / n + pi / n
    V = np.array([((q - .55) * sin(t), -(q - .55) * cos(t), z) for z in (15.5, edge(0) + .4) for t in a]); F = np.array([(i, i + 1, n + 1 + i + 1, n + 1 + i) for i in range(n)]); k.add(V, F[:, ::-1] if outward(V, F[0]) else F, .4, False)
    k.lathe(0, 0, [(r + .28, 1.3), (r + .30, 1.45), (r + .02, 1.62)], n, smooth=False, rot=pi / n) if L < 2 else None
    for z in (6.4, 12.4, 18.0):
        g = r / cos(pi / n)
        if z < 18.5: k.lathe(0, 0, [(g + .0, z - .16), (g + .20, z), (g + .24, z + .16), (g + .02, z + .34)], n, smooth=False, rot=pi / n, keep=1)
    if L < 2:
        for s in range(n):
            t = (s + .5) * 2 * pi / n; g = r / cos(pi / n); e = min(edge(s * 2 * pi / n), edge((s + 1) * 2 * pi / n)) - .4; k.tube([(g * sin(t), -g * cos(t), 1.5), (g * sin(t), -g * cos(t), e)], .13, 6, keep=1)
    shard(k, ((0, 0, 16.5, .05, -.03, 1, 13.6, 1.35, 2), (-.9, .5, 17.4, -.22, .1, 1, 8.8, .85, 2), (.95, -.4, 17.2, .24, -.12, 1, 8.0, .80, 2), (.2, -1.1, 17.8, .05, -.32, 1, 5.8, .60, 1), (-.7, -.9, 18.0, -.35, -.3, 1, 4.6, .48, 1), (.6, 1.1, 17.8, .2, .36, 1, 5.2, .52, 1), (1.6, .5, 18.6, .6, .15, 1, 3.4, .36, 1), (-1.7, -.2, 19.0, -.7, 0, 1, 2.6, .30, 1), (2.5, -.6, 12.6, 1, -.3, .5, 1.9, .28, 1), (2.6, -.2, 12.2, 1, .1, .1, 1.4, .22, 1), (-1.6, -2.1, 6.5, -.5, -1, .5, 1.7, .26, 1)))

def outward(V, f):
    p = V[list(f)]; n = np.cross(p[1] - p[0], p[2] - p[0]); return n @ (p.mean(0) * [1, 1, 0]) > 0

# ------------------------------------------------------------------ the fallen aisles

def manor_aisle(k):
    L = k.lod; X, YI, YO, T = 4.5, -2.65, 2.65, 6.; nic = tuple(door(s * 2.25, .70 + .30, 2.5, 1.72, .8) for s in (-1, 1)); tip = lambda x: 6.9 + .55 * sin(x * 1.4 + .8) + .35 * sin(x * 3.7)
    # the outer wall: buttress, two blind arches, a moulded course, a torn top
    lay(k, -X, X, .4, 5.3, 2.1, YO, nic, sides='Y', fine='Y', ends='xX'); lay(k, -X, X, 5.3, 7.7, 1.8, YO, (), tip, fine='Y', length=1.2); k.course(-X, X, 2.3, YO + .30, -.45, .48, 1.6, faces='YZxX', cell=.8); k.course(-X, X, 2.3, YO + .20, 5.18, 5.44, 1.5, faces='YzZxX', cell=.8)
    for s in (-1, 1):
        cx = s * 2.25; arch(k, cx, .70, 2.5, 1.35, .32, 2.2, YO + .07, 6, faces='Yz', cell=.7, roll=.07, rolls=(YO + .02,)); k.block((cx - 1.1, 1.9, .3), (cx + 1.1, 2.24, 4.4), cell=1.2, faces='Y'); k.block((cx - .95, 2.2, .62), (cx + .95, YO + .14, .84), cell=.8, faces='YzZxX', r=.04, keep=1)
        for q in (-1, 1): lo, hi = sorted((cx + q * .70, cx + q * 1.02)); k.block((lo, 2.2, .84), (hi, YO + .05, 2.5), cell=.7, faces='Y' + ('x' if q > 0 else 'X'))
    shard(k, ((2.25, 2.45, .7, .05, .15, 1, 2.1, .30, 1), (2.65, 2.5, .7, .3, .3, 1, 1.3, .2, 1), (1.85, 2.5, .7, -.3, .25, 1, 1.1, .18, 0)))
    buttress(k, 0, YO, 1.15, ((-.4, 2.7, 1.15), (2.7, 5.1, .75)), d=1)
    # the side to the court: rough courses, some stones still on top
    lay(k, -X, X, -.4, T, YI, -2.1, (), None, course=.74, length=1.5, sides='y', cell=.9, ends='xX'); lay(k, -X, X, T, 7.0, YI, -1.9, (), lambda x: 6.35 + .75 * sin(x * 1.9 + 2.) + .3 * sin(x * 4.3), course=.5, length=1.1)
    # its ends
    n = (8, 4, 2)[L]; zs = np.linspace(-.4, T + .02, n + 1); m = (5, 3, 1)[L]
    for i in range(n):
        ys = np.linspace(YI + .03, YO - .03, m + 1)
        if L == 0: ys[1:-1] += k.rng.uniform(-.3, .3, m - 1)
        for sx in (-1, 1):
            for j in range(m): lo, hi = sorted((sx * (X - .5), sx * (X + k.rng.uniform(.10, .17)))); k.block((lo, ys[j] + .003, zs[i] + .003), (hi, ys[j + 1] - .003, zs[i + 1] - .003), cell=.9, faces=('X' if sx > 0 else 'x') + ('y' if j == 0 else '') + ('Y' if j == m - 1 else '') + ('Z' if i == n - 1 else ''))
    # what fell from the vault: broken stone with dressed ones on it, never under the old wall's top
    nx, ny = ((19, 11), (10, 6), (5, 3))[L]; gx, gy = np.meshgrid(np.linspace(-X, X, nx), np.linspace(-2.3, 2.0, ny), indexing='ij'); P = np.stack([gx.ravel(), gy.ravel(), np.zeros(gx.size)], 1); z = T + .16 + np.maximum(-.12, .42 * fbm(P + 7, .55, 3, 5) + .16 * fbm(P + 3, 1.9, 3, 9)) + .30 * np.clip((P[:, 1] - .6) / 1.4, 0, 1); P[:, 2] = z
    k.add(P, np.array([(i * ny + j, (i + 1) * ny + j, (i + 1) * ny + j + 1, i * ny + j + 1) for i in range(nx - 1) for j in range(ny - 1)]), .5, False)
    if L < 2: heap(k, tuple((k.rng.uniform(-4., 4.), k.rng.uniform(-1.7, 1.3), k.rng.uniform(.22, .48), k.rng.uniform(0, 6)) for _ in range(11 if L == 0 else 5)), T + .25)
    shard(k, ((-2.6, -.6, 5.9, -.1, -.3, 1, 1.9, .28, 1), (-2.2, -.3, 5.9, .3, -.1, 1, 1.3, .2, 1), (3.0, .4, 5.9, .2, .1, 1, 1.5, .22, 1)))

PARTS = (('manor_door', manor_door), ('manor_rose', manor_rose), ('manor_wing', manor_wing), ('manor_wing_low', manor_wing_low), ('manor_bay', manor_bay), ('manor_bay_worn', manor_bay_worn), ('manor_bay_low', manor_bay_low), ('manor_tower', manor_tower), ('manor_aisle', manor_aisle))
# where they stand round the middle of the court: name, x, y (north), turn against the clock seen from above, how deep they are sunk,
# stretch along the wall; as ManorRules.cs places them
PLACE = [('manor_door', 0, 14.2, 0), ('manor_rose', 0, 14.2, 0), ('manor_wing', -11.25, 14.2, 0), ('manor_wing_low', 11.25, 14.2, 0), ('manor_tower', -17.5, 17.5, 0),
    ('manor_bay', -14.4, 9.2, 90), ('manor_bay', -14.4, 1.2, 90), ('manor_bay', -14.4, -6.8, 90), ('manor_bay_low', -14.4, -14.8, -90), ('manor_bay_worn', 14.4, 9.2, -90), ('manor_bay_worn', 14.4, 1.2, -90), ('manor_bay_low', 14.4, -6.8, -90),
    ('manor_bay_worn', -12.5, -25.5, 180), ('manor_bay_low', 10., -25.5, 180)] + [('manor_aisle', -15 + 10 * i, 17.5, 0, 0., 10 / 9) for i in range(4)] + [('manor_aisle', -17.5, -15.625 + 8.75 * i, 90, 1.5, 8.75 / 9) for i in range(4)] + [('manor_aisle', 17.5, -7.5 + 9 * i, -90, 2.8, 1.) for i in range(3)]

# ------------------------------------------------------------------ proof picture

def sheet(res, out):
    """the ruin as it will stand, drawn one-sided like the game does, with the old low walls behind it"""
    from mathutils import Vector
    sc = bpy.context.scene
    for o in list(sc.objects): bpy.data.objects.remove(o)
    sc.render.engine = 'BLENDER_WORKBENCH'; sh = sc.display.shading; sh.light = 'STUDIO'; sh.color_type = 'VERTEX'; sh.show_cavity = True; sh.cavity_type = 'WORLD'; sh.show_shadows = True; sh.show_backface_culling = True
    if sc.world is None: sc.world = bpy.data.worlds.new('w')
    sc.world.color = (.20, .26, .36); ME = {}; col = dict(kitlib._COL, crystal=(.30, .58, .86), gild=(.70, .48, .18))
    for n, r in res.items():
        for lod, (V, T, N, C, sl, names, uv) in enumerate(r):
            me = bpy.data.meshes.new(n); me.from_pydata(V.tolist(), [], T.tolist()); me.update(); a = me.color_attributes.new('Col', 'FLOAT_COLOR', 'CORNER'); base = np.array([col.get(x, (.6, .6, .6)) for x in names])[sl]
            c = np.ones((len(T) * 3, 4)); q = C.reshape(-1, 4); c[:, :3] = np.repeat(base, 3, 0) * (q[:, :1] ** 1.3) * (.8 + .4 * q[:, 2:3]) * (.75 + .5 * q[:, 1:2]); a.data.foreach_set('color', c.astype(np.float32).ravel()); me.normals_split_custom_set(N.reshape(-1, 3).tolist()); ME[n, lod] = me
    def put(n, x, y=0., turn=0., lod=0, down=0., wide=1.): o = bpy.data.objects.new(n, ME[n, lod]); o.location = (x, y, -down); o.scale = (wide, 1, 1); o.rotation_euler = (0, 0, turn); sc.collection.objects.link(o)
    for q in PLACE:
        if q[0] in res: put(q[0], q[1], q[2], math.radians(q[3]), 0, *q[4:])
    for i, n in enumerate(res):
        for l in (1, 2): put(n, -50 + i * 18, 130 + l * 30, 0, l)
    def box(x0, x1, y0, y1, h, c):
        g = bpy.data.meshes.new('b'); V = [(x, y, z) for x in (x0, x1) for y in (y0, y1) for z in (-.1, h)]; g.from_pydata(V, [], [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)]); a = g.color_attributes.new('Col', 'FLOAT_COLOR', 'CORNER'); a.data.foreach_set('color', np.tile([*c, 1.], 24).astype(np.float32)); sc.collection.objects.link(bpy.data.objects.new('b', g))
    for w in ((-20, 20, 15, 20, 6), (-20, -15, -20, 15, 4.5), (15, 20, -12, 15, 3.2)): box(*w, (.30, .26, .20))
    box(-300, 300, -200, 300, 0, (.42, .33, .20)); box(-.3, .3, -8.2, -7.8, 1.8, (.7, .1, .1))
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.clip_end = 1500; sc.render.resolution_x = 1400; sc.render.resolution_y = 788; sc.render.image_settings.file_format = 'PNG'
    views = [((1.2, -13.5, 2.4), (0, 14, 6.5), 70), ((-30, -46, 6), (0, 6, 8), 55), ((9, -2, 1.7), (-14, 6, 7), 70), ((0, 0, 3), (.5, 14, 11.5), 62), ((34, 44, 15), (0, 8, 8), 60), ((4, 100, 34), (4, 175, 4), 62)]
    n = 0
    for i, (p, t, f) in enumerate(views):
        cam.location = p; cam.data.angle = math.radians(f); cam.rotation_euler = (Vector(t) - Vector(p)).to_track_quat('-Z', 'Y').to_euler(); sc.render.filepath = out[:-4] + '_%d.png' % i; bpy.ops.render.render(write_still=True); n += 1
    print('SHEET', n, flush=True)

if __name__ == '__main__':
    a = sys.argv[sys.argv.index('--') + 1:]; pic = None
    if '+sheet' in a: i = a.index('+sheet'); pic = a[i + 1]; del a[i:i + 2]
    want = a[1:]; import tempfile
    folder = a[0] if a[0] != '-' else tempfile.mkdtemp(); res = {}
    for i, (n, f) in enumerate(PARTS):
        if want and n not in want: continue
        res[n] = kitlib.make(n, f, folder, seed=171 + i, lods=3, ao=1.8, samples=16)
    if pic: sheet(res, pic)
