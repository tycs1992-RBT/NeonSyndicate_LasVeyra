"""Street life and name plate carriers (maker streets2). Eight things for the pavements of the gothic crystal city and three
carriers for names. Axes while modelling: X along the street, Y depth (front = -Y, the back stands against the wall), Z up.
A plate is modelled for a field of letters 3 m wide and 1 m high around the origin; its face is the plane y = 0.
Run: blender -b --factory-startup -t 4 -P kit_streets2.py -- <kit folder> [show <picture folder>]"""
import sys, os, math
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy, kitlib

def rz(V, a):
    c, s = math.cos(a), math.sin(a); V = np.asarray(V, float)
    return np.stack([V[:, 0] * c - V[:, 1] * s, V[:, 0] * s + V[:, 1] * c, V[:, 2]], 1)

def put(k, V, F, slot, smooth=False, free=None, fix=True):
    """Adds a convex piece; fix turns every face outward (the game draws one side only)."""
    V = np.asarray(V, float); T = []; mid = V.mean(0)
    for f in F:
        f = list(f)
        if fix:
            p = V[f]; n = np.cross(p[1] - p[0], p[2] - p[0])
            if n @ (p.mean(0) - mid) < 0: f = f[::-1]
        T.append(f[:3])
        if len(f) == 4: T.append([f[0], f[2], f[3]])
    k.add(V, np.array(T, int), smooth=smooth, slot=slot, free=free)

def box(k, lo, hi, slot, yaw=0., tx=1., ty=1., keep=2):
    if k.lod > keep: return
    lo = np.array(lo, float); hi = np.array(hi, float); c = (lo + hi) / 2; h = (hi - lo) / 2
    V = np.array([[sx * h[0] * (tx if sz > 0 else 1), sy * h[1] * (ty if sz > 0 else 1), sz * h[2]] for sz in (-1, 1) for sy in (-1, 1) for sx in (-1, 1)])
    put(k, rz(V, yaw) + c, [(0, 1, 3, 2), (4, 5, 7, 6), (0, 1, 5, 4), (2, 3, 7, 6), (0, 2, 6, 4), (1, 3, 7, 5)], slot)

def cyl(k, c, r0, r1, z0, z1, seg, slot, keep=2, axis='z', sy=1., caps=(True, True), fixed=False):
    if k.lod > keep: return
    if not fixed: seg = max(3, seg if k.lod == 0 else (seg * 2 + 2) // 3 if k.lod == 1 else (seg + 1) // 2)
    a = np.arange(seg) * 2 * math.pi / seg
    ring = lambda r, z: np.stack([r * np.cos(a), r * sy * np.sin(a), np.full(seg, z)], 1)
    V = np.concatenate([ring(r0, z0), ring(r1, z1), [[0, 0, z0], [0, 0, z1]]])
    if axis == 'y': V = V[:, [0, 2, 1]]
    V = V + np.array(c, float)
    put(k, V[:2 * seg], [(i, (i + 1) % seg, seg + (i + 1) % seg, seg + i) for i in range(seg)], slot, smooth=True)
    F = []
    if caps[0]: F += [(i, (i + 1) % seg, 2 * seg) for i in range(seg)]
    if caps[1]: F += [(seg + i, seg + (i + 1) % seg, 2 * seg + 1) for i in range(seg)]
    if F: put(k, V, F, slot)

def shard(k, base, h, r, lean=(0, 0), seg=5, slot='crystal', keep=2, rot=0., down=False):
    """A grown crystal: a prism with a point. The fourth colour value runs from 0 at the root to 1 at the tip."""
    if k.lod > keep: return
    seg = seg if k.lod == 0 else max(3, seg - 1) if k.lod == 1 else 3
    d = np.array([lean[0], lean[1], -1. if down else 1.]); d /= np.linalg.norm(d); u = np.cross(d, [0, 1., 0]); u /= np.linalg.norm(u); w = np.cross(d, u)
    a = np.arange(seg) * 2 * math.pi / seg + rot; b = np.array(base, float)
    ring = lambda rr, t: b + d * h * t + rr * (np.cos(a)[:, None] * u + np.sin(a)[:, None] * w)
    V = np.concatenate([ring(r, 0), ring(r * .82, .68), [b + d * h]]); fr = np.concatenate([np.zeros(seg), np.full(seg, .68), [1.]])
    put(k, V, [(i, (i + 1) % seg, seg + (i + 1) % seg, seg + i) for i in range(seg)] + [(seg + i, seg + (i + 1) % seg, 2 * seg) for i in range(seg)], slot, free=fr)

def sheet(k, P, slot, keep=2):
    """Cloth and leaves: a grid drawn from both sides."""
    if k.lod > keep: return
    P = np.asarray(P, float); n, m = P.shape[:2]; V = P.reshape(-1, 3)
    F = [(i * m + j, i * m + j + 1, (i + 1) * m + j + 1, (i + 1) * m + j) for i in range(n - 1) for j in range(m - 1)]
    put(k, V, F, slot, smooth=True, fix=False); put(k, V, [f[::-1] for f in F], slot, smooth=True, fix=False)

def rope(k, path, rad, slot, seg=3, keep=0, cap=False):
    k.tube(np.array(path, float), rad, seg=seg, slot=slot, cap=cap, keep=keep)

# ---------------------------------------------------------------- the three carriers
def plate_stone(k):
    box(k, (-1.72, 0, -.66), (1.72, .16, .66), 'stone')
    for z in (-.66, .66): rope(k, [(-1.72, -.02, z), (0, -.02, z), (1.72, -.02, z)], .075, 'stone', seg=6, keep=1, cap=True)
    for x in (-1.72, 1.72): rope(k, [(x, -.02, -.66), (x, -.02, 0), (x, -.02, .66)], .075, 'stone', seg=6, keep=1, cap=True)
    for x in (-1.72, 1.72):
        for z in (-.66, .66): box(k, (x - .12, -.13, z - .12), (x + .12, .1, z + .12), 'stone', keep=1)
    for z in (-.53, .5): box(k, (-1.52, -.008, z), (1.52, .004, z + .03), 'gild', keep=0)
    box(k, (-1.5, .04, .72), (1.5, .16, .86), 'stone', tx=.9, keep=1)
    box(k, (1.8, -.02, -.5), (2.14, .14, -.42), 'iron', keep=1)
    cyl(k, (2.0, .05, 0), .1, .13, -.42, -.3, 6, 'gild', keep=1)
    shard(k, (2.0, .05, -.32), .62, .085, lean=(.05, -.08))
    shard(k, (2.06, .02, -.32), .3, .05, lean=(.5, -.2), keep=1); shard(k, (1.94, .03, -.32), .24, .045, lean=(-.5, -.3), keep=0)

def plate_chain(k):
    L = k.lod
    box(k, (-1.68, 0, -.62), (1.68, .12, .62), 'stone')
    box(k, (-1.74, -.035, .52), (1.74, .15, .64), 'stone', keep=1); box(k, (-1.74, -.035, -.64), (1.74, .15, -.52), 'stone', keep=1)
    for x in (-1.6, 1.6):
        box(k, (x - .06, -.045, -.67), (x + .06, .16, .67), 'iron', keep=1)
        if L == 2: box(k, (x - .025, .035, .62), (x + .025, .085, 1.6), 'iron')
        else:
            for i in range(7):
                z = .66 + i * .13; a, b = (.045, .013) if i % 2 == 0 else (.013, .045)
                box(k, (x - a, .06 - b, z), (x + a, .06 + b, z + .16), 'iron')
        box(k, (x - .03, .03, 1.56), (x + .03, .34, 1.64), 'iron', keep=1)
    rope(k, [(-1.75, .06, 1.6), (0, .06, 1.6), (1.75, .06, 1.6)], .04, 'iron', seg=5, keep=2, cap=True)
    cyl(k, (0, .06, 0), .09, .12, -.76, -.64, 6, 'gild', keep=1)
    shard(k, (0, .06, -.74), .5, .08, down=True)
    shard(k, (.06, .05, -.74), .26, .045, lean=(.5, -.1), down=True, keep=1); shard(k, (-.06, .05, -.74), .2, .04, lean=(-.5, -.2), down=True, keep=0)

def plate_scroll(k):
    box(k, (-1.5, 0, -.56), (1.5, .09, .56), 'wood')
    for x in (-1.6, 1.6):
        cyl(k, (x, .02, 0), .15, .15, -.66, .66, 8, 'wood')
        for z0, z1 in ((-.72, -.62), (.62, .72)): cyl(k, (x, .02, 0), .175, .175, z0, z1, 8, 'gild', keep=1)
        cyl(k, (x, .02, 0), .03, .08, -.82, -.72, 6, 'gild', keep=0)
        if x < 0: cyl(k, (x, .02, 0), .08, .03, .72, .82, 6, 'gild', keep=0)
        box(k, (x * .6 - .03, .0, .56), (x * .6 + .03, .2, .78), 'iron', keep=1)
    for z in (-.56, .56): rope(k, [(-1.48, -.01, z), (0, -.01, z), (1.48, -.01, z)], .035, 'gild', seg=5, keep=1, cap=True)
    for x in (-1.38, 1.38):
        for z in (-.44, .44): cyl(k, (x, 0, z), .035, .02, -.02, .0, 5, 'gild', keep=0, axis='y')
    shard(k, (1.6, .02, .72), .52, .075, lean=(.04, -.06))
    shard(k, (1.66, 0, .72), .26, .045, lean=(.5, -.2), keep=1); shard(k, (1.54, 0, .72), .2, .04, lean=(-.5, -.3), keep=0)

# ---------------------------------------------------------------- the eight things of the street
def trough(k):
    L = k.lod
    box(k, (-.95, -.31, .1), (.95, -.22, .58), 'stone'); box(k, (-.95, .22, .1), (.95, .31, .58), 'stone')
    box(k, (-.95, -.22, .1), (-.86, .22, .58), 'stone'); box(k, (.86, -.22, .1), (.95, .22, .58), 'stone')
    box(k, (-.86, -.22, .1), (.86, .22, .5), 'rock')
    box(k, (-1., -.35, .5), (1., -.29, .62), 'stone', keep=1)
    for x in (-.7, .7): box(k, (x - .13, -.27, 0), (x + .13, .27, .1), 'stone', keep=1)
    for i, (x, y, h, rr, lx, ly) in enumerate(((-.62, .02, .5, .075, -.2, .05), (-.3, -.05, .34, .055, .25, -.2), (-.05, .06, .72, .09, .05, .1), (.22, -.04, .42, .06, -.3, -.15), (.5, .05, .56, .07, .3, .1), (.72, -.06, .28, .05, .4, -.3), (-.45, .1, .26, .045, -.4, .3))):
        shard(k, (x, y, .49), h, rr, lean=(lx, ly), keep=2 if i % 2 == 0 else (1 if i < 5 else 0), rot=i)
    for i, x in enumerate((-.78, -.38, .08, .4, .8)):
        s = .04 * math.sin(i * 2.1); low = .16 + .1 * ((i * 7) % 3)
        rope(k, [(x, -.1, .5), (x + s, -.24, .61), (x + 2 * s, -.37, .56), (x + s, -.385, .4), (x - s, -.37, low)], .016, 'vine', keep=1)
        if L == 0:
            for j, z in enumerate(np.linspace(.52, low, 4)):
                c = np.array([x + s + .05 * (-1) ** j, -.40, z]); w = .055
                sheet(k, [[c + [-w, 0, 0], c + [0, -.01, w]], [c + [0, -.01, -w * 1.3], c + [w, 0, 0]]], 'vine', keep=0)

def stall(k):
    L = k.lod
    for x in (-1.15, 1.15):
        box(k, (x - .045, -.62, 0), (x + .045, -.53, 2.0), 'wood'); box(k, (x - .045, .53, 0), (x + .045, .62, 2.45), 'wood')
    box(k, (-1.2, -.63, 1.92), (1.2, -.55, 2.0), 'wood', keep=1); box(k, (-1.2, .55, 2.37), (1.2, .63, 2.45), 'wood', keep=1)
    box(k, (-1.12, -.55, 0), (1.12, -.05, .8), 'wood'); box(k, (-1.2, -.66, .8), (1.2, .0, .87), 'wood')
    n = (7, 5, 3)[L]; m = (4, 3, 2)[L]; xs = np.linspace(-1.32, 1.32, n); ts = np.linspace(0, 1, m)
    sheet(k, np.array([[(x, .68 - 1.75 * t, 2.5 - .58 * t - .1 * math.sin(math.pi * t) - .05 * math.cos(x * 2.4) * t) for x in xs] for t in ts]), 'cloth')
    if L < 2:
        xz = np.linspace(-1.32, 1.32, 13 if L == 0 else 7)
        top = [(x, -1.07, 1.92 - .05 * math.cos(x * 2.4)) for x in xz]; bot = [(x, -1.09, 1.92 - .05 * math.cos(x * 2.4) - (.2 if i % 2 else .06)) for i, x in enumerate(xz)]
        sheet(k, np.array([top, bot]), 'cloth', keep=1)
    for i, x in enumerate((-.78, 0, .78)):
        cyl(k, (x, -.32, 0), .15, .22, .87, 1.07, 7, 'sack', caps=(False, True), keep=1)
        for j in range((4, 2, 1)[L]):
            a = j * 1.7 + i; o = 1. if j > 0 else 0.
            shard(k, (x + .08 * math.cos(a) * o, -.32 + .08 * math.sin(a) * o, 1.04), .3 - .04 * j, .06, lean=(.5 * math.cos(a) * o, .5 * math.sin(a) * o), seg=4, rot=a)
    cyl(k, (0, -.59, 0), .05, .07, 1.74, 1.92, 5, 'gild', keep=1)
    shard(k, (0, -.59, 1.76), .3, .06, down=True, keep=1)
    box(k, (-1.05, .22, .0), (-.5, .6, .5), 'wood', yaw=.15, keep=1)

def banner(k):
    L = k.lod
    cyl(k, (0, 0, 0), .34, .28, 0, .22, 8, 'stone'); cyl(k, (0, 0, 0), .2, .15, .22, .62, 8, 'stone', keep=1)
    cyl(k, (0, 0, 0), .055, .04, .62 if L < 2 else .22, 3.5, 6, 'wood')
    cyl(k, (0, 0, 0), .09, .09, .62, .68, 6, 'gild', keep=0)
    shard(k, (0, 0, 3.5), .28, .05, seg=4, slot='gild', keep=1)
    rope(k, [(-.1, 0, 3.22), (.4, 0, 3.22), (.86, 0, 3.22)], .025, 'iron', seg=4, keep=1, cap=True)
    rope(k, [(0, 0, 2.85), (.25, 0, 3.05), (.5, 0, 3.2)], .018, 'iron', keep=0)
    n = (8, 5, 3)[L]; P = []
    for i, z in enumerate(np.linspace(3.2, .95, n)):
        t = i / (n - 1); w = .05 * math.sin(t * 7) * t
        P.append([(.14, w, z), (.48, w * .5 + .02 * t, z + (.26 if i == n - 1 else 0)), (.82, w, z)])
    sheet(k, np.array(P), 'cloth')
    cyl(k, (.48, 0, 2.55), .16, .16, -.06, .06, 4, 'gild', keep=0, axis='y', fixed=True)

def bench(k):
    L = k.lod
    if L == 2: cyl(k, (0, 0, 0), 1., 1., 0, .47, 8, 'stone', fixed=True, caps=(False, True))
    else:
        for i in range(8):
            a = i * math.pi / 4 + math.pi / 8; c = np.array([.8 * math.cos(a), .8 * math.sin(a), 0])
            box(k, c + [-.36, -.2, .38], c + [.36, .2, .47], 'stone', yaw=a + math.pi / 2)
            box(k, c + [-.3, -.13, 0], c + [.3, .13, .38], 'stone', yaw=a + math.pi / 2)
    cyl(k, (0, 0, 0), .3, .24, 0, 1.15, 8, 'stone'); box(k, (-.3, -.3, 1.15), (.3, .3, 1.25), 'stone', keep=1)
    for j in range(4):
        a = j * math.pi / 2 + math.pi / 4; c, s = math.cos(a), math.sin(a)
        rope(k, [(.26 * c, .26 * s, 1.25), (.32 * c, .32 * s, 1.6), (.22 * c, .22 * s, 2.0), (.03 * c, .03 * s, 2.2)], .02, 'gild', keep=1)
    shard(k, (0, 0, 1.25), .85, .15, seg=6)
    for j in range(3):
        a = j * 2.1 + .4; shard(k, (.1 * math.cos(a), .1 * math.sin(a), 1.25), .36, .06, lean=(.5 * math.cos(a), .5 * math.sin(a)), keep=1, rot=a)
    cyl(k, (0, 0, 0), .06, .02, 2.18, 2.3, 5, 'gild', keep=1)

def cart(k):
    box(k, (-.8, -.42, .58), (.8, .42, .65), 'wood')
    box(k, (-.8, -.42, .65), (.8, -.37, .92), 'wood', keep=1); box(k, (-.8, .37, .65), (.8, .42, .92), 'wood', keep=1); box(k, (-.8, -.37, .65), (-.75, .37, .92), 'wood', keep=1)
    for y in (-.5, .5):
        cyl(k, (-.15, y, .42), .42, .42, -.035, .035, 10, 'wood', axis='y'); cyl(k, (-.15, y, .42), .08, .08, -.07, .07, 6, 'iron', axis='y', keep=1)
    rope(k, [(-.15, -.5, .42), (-.15, 0, .42), (-.15, .5, .42)], .03, 'iron', seg=4, keep=1)
    for y in (-.36, .36):
        rope(k, [(.7, y, .6), (1.2, y, .72), (1.65, y, .86)], .03, 'wood', seg=4, keep=1, cap=True)
        box(k, (.62, y - .03, 0), (.68, y + .03, .58), 'wood', keep=1)
    for i, (x, y, h, rr, lx, ly) in enumerate(((-.5, -.1, .75, .1, -.5, .1), (-.2, .12, .6, .085, .1, .4), (.1, -.12, .82, .11, .3, -.2), (.4, .1, .5, .08, .6, .3), (-.35, .2, .4, .06, -.6, .6), (.55, -.2, .36, .06, .8, -.5), (0, .05, .45, .07, -.1, -.6))):
        shard(k, (x, y, .64), h, rr, lean=(lx, ly), keep=(2, 2, 2, 1, 0, 1, 0)[i], rot=i * 1.3)
    box(k, (.2, -.3, .65), (.7, .3, .8), 'sack', yaw=.2, keep=1)

def fountain(k):
    box(k, (-.72, .22, 0), (.72, .45, 1.75), 'stone'); box(k, (-.72, .22, 1.75), (.72, .45, 2.3), 'stone', tx=.06)
    for x in (-.62, .62): box(k, (x - .1, .1, 0), (x + .1, .24, 1.75), 'stone', keep=1)
    box(k, (-.8, .08, 1.68), (.8, .47, 1.8), 'stone', keep=1); box(k, (-.8, .05, 0), (.8, .47, .16), 'stone', keep=1)
    cyl(k, (0, -.12, 0), .2, .3, 0, .5, 8, 'stone', keep=1)
    cyl(k, (0, -.12, 0), .36, .6, .5, .8, 8, 'stone', fixed=True, caps=(True, False))
    cyl(k, (0, -.12, 0), .55, .56, .74, .75, 8, 'slate', fixed=True, caps=(False, True), keep=1)
    box(k, (-.14, .12, 1.0), (.14, .24, 1.28), 'gild', keep=1)
    rope(k, [(0, .14, 1.1), (0, -.02, 1.12), (0, -.1, 1.02)], .03, 'gild', seg=4, keep=1, cap=True)
    rope(k, [(0, -.1, 1.02), (0, -.14, .9), (0, -.16, .76)], .012, 'slate', keep=0)
    shard(k, (0, .2, 1.42), .34, .07, lean=(0, -.5))
    shard(k, (0, .33, 2.26), .32, .055, keep=1)
    for x in (-.62, .62): shard(k, (x, .16, 1.8), .24, .045, lean=(x * .4, -.2), keep=0)

def shrine(k):
    box(k, (-.52, -.08, 0), (.52, .46, .5), 'stone'); box(k, (-.58, -.14, .5), (.58, .48, .58), 'stone', keep=1)
    box(k, (-.46, .36, .58), (.46, .46, 1.5), 'stone')
    for x in (-.39, .39): box(k, (x - .08, -.04, .58), (x + .08, .36, 1.5), 'stone')
    box(k, (-.6, -.14, 1.5), (.6, .5, 1.95), 'slate', tx=.08); box(k, (-.5, -.1, 1.44), (.5, .48, 1.52), 'stone', keep=1)
    shard(k, (0, .18, 1.93), .22, .04, seg=4, slot='gild', keep=1)
    shard(k, (0, .22, .58), .5, .085, lean=(0, -.1))
    shard(k, (-.12, .26, .58), .26, .05, lean=(-.4, 0), keep=1); shard(k, (.13, .27, .58), .22, .045, lean=(.4, -.1), keep=0)
    for i, (x, y, h) in enumerate(((-.24, .05, .2), (-.1, -.02, .12), (.06, .04, .26), (.2, -.01, .15), (.27, .12, .1))):
        kp = 1 if i % 2 == 0 else 0
        cyl(k, (x, y, 0), .03, .026, .58, .58 + h, 5, 'wax', keep=kp, caps=(False, True))
        shard(k, (x, y, .58 + h + .01), .075, .017, seg=4, slot='lamp', keep=kp)

def crates(k):
    def crate(lo, hi, yaw):
        box(k, lo, hi, 'wood', yaw=yaw); lo = np.array(lo, float); hi = np.array(hi, float)
        for z in (lo[2] + .06, hi[2] - .12): box(k, (lo[0] - .015, lo[1] - .015, z), (hi[0] + .015, hi[1] + .015, z + .06), 'wood', yaw=yaw, keep=0)
    def sack(c, kp):
        cyl(k, c, .1, .27, 0, .14, 7, 'sack', sy=.8, caps=(True, False), keep=kp); cyl(k, c, .27, .24, .14, .4, 7, 'sack', sy=.8, caps=(False, False), keep=kp)
        cyl(k, c, .24, .07, .4, .54, 7, 'sack', sy=.8, caps=(False, True), keep=kp)
    crate((-.75, -.3, 0), (.05, .4, .62), .06); crate((.15, -.35, 0), (.75, .25, .56), -.3); crate((-.62, -.22, .62), (-.08, .32, 1.12), .08)
    sack((.42, -.56, 0), 2); sack((-.25, -.58, 0), 1)
    for x in (-.6, -.44, -.28, -.12):
        rope(k, [(x, -.36, .05), (x, -.34, .64), (x, -.27, 1.15), (x, .05, 1.16), (x, .37, 1.15), (x, .45, .64), (x, .46, .05)], .012, 'rope')
    for z in (.3, .5): rope(k, [(-.8, -.35, z), (-.35, -.36, z), (.1, -.35, z)], .012, 'rope')
    for y in (-.1, .2): rope(k, [(-.68, y, 1.16), (-.35, y, 1.165), (-.02, y, 1.16)], .012, 'rope')
    shard(k, (.45, -.05, .5), .36, .06, lean=(.3, .2), keep=1); shard(k, (.3, .0, .5), .25, .045, lean=(-.4, -.2), keep=0)

PLATES = (('plate_stone', plate_stone), ('plate_chain', plate_chain), ('plate_scroll', plate_scroll))
THINGS = (('street_trough', trough), ('street_stall', stall), ('street_banner', banner), ('street_bench', bench), ('street_cart', cart), ('street_fountain', fountain), ('street_shrine', shrine), ('street_crates', crates))

def make_all(out):
    res = {}
    for i, (n, f) in enumerate(PLATES + THINGS):
        res[n] = kitlib.make(n, f, out, seed=40 + i, lods=3, samples=18, ground=i >= 3)
        t = [len(r[1]) for r in res[n]]
        if t[0] > 700 or t[2] > 150: print('TOO MANY', n, t, flush=True)
    return res

if __name__ == '__main__':
    a = sys.argv[sys.argv.index('--') + 1:]
    res = make_all(a[0])
    if len(a) > 2 and a[1] == 'show':
        import streets2_show
        streets2_show.run(res, a[2])
