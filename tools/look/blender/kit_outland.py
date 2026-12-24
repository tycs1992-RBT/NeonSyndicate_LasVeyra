"""The houses of the outer lands (Fable F4, maker outland): steep slate roofs, the timber gallery, the lantern tower, the
carved board and the quartz growth of the wayhouse, the gable, window wall, arches, stair, drums and ivy of the manor
ruins, and the crowns of the low boxes. Read in the game by World/LookLife/LookOutland*.cs, laid out by
Core/Look/LookOutlandRules.cs.
blender -b --factory-startup -t 4 -P kit_outland.py -- <out folder> <picture folder or -> [part ...] [+fast]
Space while modelling: x right, y to the front (the game's z), z up, metres. Roofs are made for a span of 10 and a length
of 10 and are scaled by the game: the length freely, span and height together (so every slope keeps its true normal).
Slots: stone slate wood iron gild glow (lit window), crystal (alpha 0.75 root to 1 tip), lamp_amber, turf, ivy."""
import sys, os, math
import numpy as np
sys.dont_write_bytecode = True
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import bpy
import kitlib
import kit_wayside as kw

PI = math.pi
X, Y, Z = np.eye(3)
rotx, roty, rotz = kw.rotx, kw.roty, kw.rotz
STEEP, LOW, TURF = .45, .16, .15     # height of a roof against its span; the same numbers stand in LookOutlandRules
HS, LEN = 5., 10.


class O(kw.P):
    """The pieces of kit_wayside and a plain slab of twelve triangles."""
    def slab(s, c, size, slot, M=None, keep=1, occ=None):
        if s.lod > keep: return
        h = np.asarray(size, float) / 2; V = np.array([[a, b, z] for z in (-1, 1) for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1))], float) * h
        if M is not None: V = V @ M
        s.put(V + np.asarray(c, float), [(0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7), (3, 2, 1, 0), (4, 5, 6, 7)], slot, occ=occ)


def slates(p, rise, n, side, x0=-LEN / 2 - .35, x1=LEN / 2 + .35, rows=None, lift=.10):
    """The courses of one slope, from the ridge down to the eave; rows picks single courses (a broken roof)."""
    run = HS + .45; deg = math.degrees(math.atan2(rise, HS)); full = math.hypot(run, rise * run / HS)
    if not p.near and rows is None:
        t = run / 2; p.slab(((x0 + x1) / 2, side * t, rise * (1 - t / HS) + lift), (x1 - x0, full, .12), 'slate', M=rotx(-side * deg)); return
    for i in range(n):
        if rows is not None and i not in rows: continue
        t = (i + .5) / n * run; a, b = x0 - .05 * (i % 2), x1 + .06 * ((i + 1) % 2)
        if rows is not None: a, b = rows[i]
        p.slab(((a + b) / 2, side * t, rise * (1 - t / HS) + lift), (b - a, full / n * 1.2, .09), 'slate', M=rotx(-side * (deg - 2.6)))


def gable_end(p, rise, sx, outline=None, window=True):
    o = outline or [(-HS, 0), (HS, 0), (0, rise)]
    p.prism(o, (sx * (LEN / 2 - .02), 0, 0), .5, 'stone', a=Y, b=Z)
    if window and rise > 2.5:
        p.slab((sx * (LEN / 2 + .22), 0, rise * .36), (.12, 1.0, 1.7), 'stone', keep=0); p.slab((sx * (LEN / 2 + .27), 0, rise * .36), (.08, .66, 1.36), 'glow')
        p.slab((sx * (LEN / 2 + .30), 0, rise * .36), (.06, .07, 1.36), 'wood', keep=0); p.slab((sx * (LEN / 2 + .30), 0, rise * .36 + .2), (.06, .66, .07), 'wood', keep=0)


def roof(p, rise=STEEP * 10, n=8):
    """Steep slate roof over a span of 10: stone gable walls with a lit window, barge boards, a stone ridge."""
    for side in (1, -1): slates(p, rise, n, side)
    p.prism([(-HS, 0), (HS, 0), (0, rise)], (0, 0, 0), LEN - .2, 'wood', a=Y, b=Z)
    for sx in (-1, 1): gable_end(p, rise, sx)
    deg = math.degrees(math.atan2(rise, HS)); run = HS + .45; full = math.hypot(run, rise * run / HS)
    for sx in (-1, 1):
        for side in (1, -1): p.slab((sx * (LEN / 2 + .33), side * run / 2, rise * (1 - run / 2 / HS) + .04), (.1, full + .1, .3), 'wood', M=rotx(-side * deg), keep=0)
    p.slab((0, 0, rise + .17), (LEN + .8, .36, .24), 'stone')


def roof_low(p): roof(p, LOW * 10, 4)


def roof_broken(p):
    """The same roof after the storm: one slope has lost most of its slates, the rafters stand bare, one gable has fallen in."""
    rise = STEEP * 10; n = 8; deg = math.degrees(math.atan2(rise, HS)); run = HS + .45; full = math.hypot(run, rise * run / HS)
    slates(p, rise, n, 1, rows={0: (-5.35, -2.6), 1: (-5.35, -3.3), 5: (-5.35, -.6), 6: (-5.35, 1.4), 7: (-5.35, 3.1)})
    slates(p, rise, n, -1, rows={0: (-5.35, 5.35), 1: (-5.35, 5.3), 2: (-5.35, .8), 3: (-5.35, .1), 4: (-5.35, 1.2), 5: (-5.35, 5.35), 6: (-5.3, 5.35), 7: (-5.35, 5.35)})
    for side in (1, -1):
        for k in range(9):
            x = -4.6 + k * 1.15; cut = .62 if (side > 0 and k in (6, 7)) else 1.
            p.slab((x, side * run * cut / 2, rise * (1 - run * cut / 2 / HS) - .08), (.14, full * cut, .2), 'wood', M=rotx(-side * deg), keep=1 if k % 3 == 0 else 0)
        for f in (.3, .62, .92): p.slab((0, side * run * f, rise * (1 - run * f / HS) - .2), (LEN - .3, .16, .16), 'wood', keep=0)
    p.slab((-1.2, 0, rise - .12), (LEN - 2.6, .2, .24), 'wood')
    gable_end(p, rise, -1); gable_end(p, rise, 1, [(-HS, 0), (HS, 0), (HS * .45, rise * .55), (-HS * .2, rise * .62), (-HS * .6, rise * .4)], False)
    p.slab((4.2, 1.2, .25), (1.1, .8, .5), 'stone', M=rotz(24), keep=0); p.slab((3.6, -2.2, .2), (.9, .7, .4), 'stone', M=rotz(-31), keep=0)


def turf(p):
    """Grass roof: a low green back between stone kerbs, held down by field stones."""
    g = np.random.default_rng(7); nx, ny = (6, 10) if p.near else (2, 4); h = TURF * 10
    xs = np.linspace(-LEN / 2, LEN / 2, nx + 1); ys = np.linspace(-HS, HS, ny + 1); V = []
    for x in xs:
        for y in ys: V.append((x, y, .12 + h * math.cos(y / HS * PI / 2) ** .8 * (1 + .10 * math.sin(x * 1.7 + y * .9)) if abs(y) < HS else .12))
    m = len(V); V += [(x, y, 0.) for x in xs for y in ys]; i = lambda a, b: a * (ny + 1) + b; F = []
    for a in range(nx):
        for b in range(ny): F += [(i(a, b), i(a + 1, b), i(a + 1, b + 1), i(a, b + 1)), (m + i(a, b), m + i(a, b + 1), m + i(a + 1, b + 1), m + i(a + 1, b))]
    for a in range(nx): F += [(i(a, 0), m + i(a, 0), m + i(a + 1, 0), i(a + 1, 0)), (i(a, ny), i(a + 1, ny), m + i(a + 1, ny), m + i(a, ny))]
    for b in range(ny): F += [(i(0, b), i(0, b + 1), m + i(0, b + 1), m + i(0, b)), (i(nx, b), m + i(nx, b), m + i(nx, b + 1), i(nx, b + 1))]
    p.put(V, F, 'turf', smooth=True)
    for sy in (-1, 1): p.slab((0, sy * (HS + .05), .2), (LEN + .5, .45, .4), 'stone')
    prof = [(y, .16 + h * 1.1 * math.cos(y / HS * PI / 2) ** .8) for y in np.linspace(HS, -HS, 7)]
    for sx in (-1, 1): p.prism([(-HS, 0), (HS, 0)] + prof[1:-1] if False else [(HS, 0)] + prof + [(-HS, 0)], (sx * LEN / 2, 0, 0), .5, 'stone', a=Y, b=Z)
    for k in range(9):
        x, y = g.uniform(-4.2, 4.2), g.uniform(-3.6, 3.6); r = g.uniform(.25, .5); z = .12 + h * math.cos(y / HS * PI / 2) ** .8
        p.lathe((x, y, z - .08), [(r * .8, 0), (r, r * .3), (r * .6, r * .62), (r * .1, r * .7)], 6, 'stone', keep=0 if k > 3 else 1, rot=k * 23, smooth=False)
    for k in range(16):
        x, y = g.uniform(-4.6, 4.6), g.uniform(-4., 4.); z = .1 + h * math.cos(y / HS * PI / 2) ** .8; a = rotz(g.uniform(0, 180))[0]
        p.prism([(-.12, 0), (.12, 0), (g.uniform(-.1, .1), g.uniform(.35, .6))], (x, y, z), .03, 'turf', a=a, b=Z, keep=0)


def chimney(p):
    """Stone stack with a cap and two clay pots; its foot goes 1.5 under the ridge it stands on."""
    p.box((0, 0, .4), (1.15, .85, 3.8), 'stone', taper=.93); p.slab((0, 0, 2.22), (1.3, 1.0, .14), 'stone', keep=0); p.slab((0, 0, 2.38), (1.42, 1.12, .18), 'stone')
    for sx in (-1, 1): p.lathe((sx * .3, 0, 2.47), [(.17, 0), (.14, .5), (.18, .55), (.18, .64)], 8, 'slate', far=[(.17, 0), (.18, .64)])


def gallery(p):
    """One bay of the timber gallery, four metres of it, the house wall at y 0: deck, posts, braces, a lean-to of slate, a
    room door in a stone frame, a lit window with shutters and a hanging lantern."""
    p.box((0, 1.4, .07), (4.0, 2.8, .14), 'wood', keep=0)
    for sx in (-1, 1):
        p.box((sx * 1.85, 2.6, 1.6), (.2, .2, 3.0), 'wood', keep=1 if sx > 0 else 0); p.slab((sx * 1.85, 2.6, .24), (.36, .36, .28), 'stone', keep=0)
        p.slab((sx * 1.52, 2.6, 2.66), (.95, .12, .12), 'wood', M=roty(sx * 47), keep=0)
    p.box((0, 2.6, 3.12), (4.0, .22, .26), 'wood'); p.slab((-.97, 2.6, 1.0), (1.56, .1, .1), 'wood', keep=0)
    for k in range(4): p.slab((-1.55 + k * .4, 2.6, .57), (.07, .07, .86), 'wood', keep=0)
    if p.near:
        for i in range(3): t = (i + .5) / 3; p.slab((0, 3.1 * t, 4.25 - 1.05 * t + .07), (4.0 + .04 * (i % 2), 1.27, .08), 'slate', M=rotx(-16.4))
    else: p.slab((0, 1.55, 3.78), (4.0, 3.3, .1), 'slate', M=rotx(-18.7))
    for x in (-1.5, 0, 1.5): p.slab((x, 1.5, 3.6), (.1, 3.1, .14), 'wood', M=rotx(-18.7), keep=0)
    p.slab((-.95, .09, 1.15), (1.5, .18, 2.3), 'stone', keep=0); p.prism([(-.75, 0), (.75, 0), (0, .55)], (-.95, .09, 2.3), .18, 'stone', a=X, b=Z, keep=0)
    p.slab((-.95, .2, 1.08), (1.1, .08, 2.1), 'wood')
    for z in (.55, 1.6): p.slab((-.95, .25, z), (1.0, .02, .08), 'iron', keep=0)
    p.slab((-.55, .26, 1.1), (.06, .05, .16), 'gild', keep=0)
    p.slab((1.0, .07, 1.75), (1.1, .14, 1.5), 'stone', keep=0); p.slab((1.0, .15, 1.75), (.8, .04, 1.2), 'glow')
    p.slab((1.0, .18, 1.75), (.06, .03, 1.2), 'wood', keep=0); p.slab((1.0, .18, 1.9), (.8, .03, .06), 'wood', keep=0)
    for sx in (-1, 1): p.slab((1.0 + sx * .56, .17, 1.75), (.3, .04, 1.2), 'wood', keep=0)
    lantern_body(p, (.2, 2.6, 2.99), .55, 1.)


def lantern_body(p, hook, drop, k):
    """A hanging lantern under a hook: chain, brass cap and foot, four bars and the lit stone between them."""
    x, y, z = hook; top = z - drop
    p.slab((x, y, z - drop / 2), (.02 * k, .02 * k, drop), 'iron', keep=0)
    p.lathe((x, y, top - .12 * k), [(.16 * k, 0), (.1 * k, .06 * k), (.03 * k, .12 * k)], 6, 'gild', keep=0)
    p.lathe((x, y, top - .50 * k), [(.03 * k, 0), (.1 * k, .03 * k), (.12 * k, .06 * k)], 6, 'gild', keep=0)
    p.gem((x, y, top - .46 * k), Z, .11 * k, .34 * k, 'lamp_amber', seed=5)
    for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1)): p.slab((x + a * .1 * k, y + b * .1 * k, top - .29 * k), (.015 * k, .015 * k, .32 * k), 'iron', keep=0)


def tower(p):
    """Round lantern tower, 14 m to the tip of its slate cap: a stone shaft with lit slits, an open head of eight piers,
    hanging lamps between them and the big crystal that is seen from far."""
    p.lathe((0, 0, -.3), [(2.75, 0), (2.75, .9), (2.5, 1.1), (2.38, 5.3), (2.5, 5.3), (2.5, 5.6), (2.36, 5.6), (2.28, 8.6), (2.36, 8.7), (2.85, 9.2), (2.85, 9.6)], 14, 'stone',
            far=[(2.75, 0), (2.4, 1.1), (2.28, 8.7), (2.85, 9.2), (2.85, 9.6)])
    p.lathe((0, 0, 9.3), [(2.8, 0), (2.8, .7), (2.55, .7), (2.55, .05)], 14, 'stone', keep=0, smooth=False)
    for k in range(8):
        a = math.radians(k * 45 + 22.5); p.box((2.5 * math.cos(a), 2.5 * math.sin(a), 10.35), (.42, .42, 2.1), 'stone', M=rotz(k * 45 + 22.5), keep=1 if k % 2 == 0 else 0)
        b = math.radians(k * 45); p.gem((2.4 * math.cos(b), 2.4 * math.sin(b), 10.45), Z, .15, .55, 'lamp_amber', seed=k, keep=1 if k % 2 == 0 else 0)
        p.lathe((2.4 * math.cos(b), 2.4 * math.sin(b), 11.0), [(.17, 0), (.05, .1), (.02, .42)], 6, 'gild', keep=0)
    p.lathe((0, 0, 11.4), [(2.6, 0), (2.9, .12), (2.9, .4), (2.6, .5)], 14, 'stone')
    p.lathe((0, 0, 11.8), [(3.1, 0), (2.1, .8), (.95, 1.7), (.14, 2.4)], 14, 'slate', far=[(3.1, 0), (.14, 2.4)])
    p.lathe((0, 0, 14.15), [(.14, 0), (.22, .12), (.05, .3), (.1, .4), (.01, .75)], 6, 'gild', keep=0)
    p.gem((0, 0, 9.3), (.04, .03, 1), 1.15, 2.6, 'crystal', sides=6, seed=3)
    for k in range(4): a = math.radians(k * 90 + 30); p.gem((.7 * math.cos(a), .7 * math.sin(a), 9.3), (.3 * math.cos(a), .3 * math.sin(a), 1), .3, 1.1 + .15 * k, 'crystal', seed=20 + k, keep=0)
    for k in range(8):
        deg = k * 45 + (20 if k % 2 == 0 else 0); a = math.radians(deg); z = 3.4 if k % 2 == 0 else 6.9; r = 2.42 if k % 2 == 0 else 2.33
        p.slab(((r - .07) * math.cos(a), (r - .07) * math.sin(a), z), (.8, .2, 1.95), 'stone', M=rotz(deg - 90), keep=0)
        p.slab((r * math.cos(a), r * math.sin(a), z), (.42, .2, 1.5), 'glow', M=rotz(deg - 90))


def board(p):
    """The inn's board on an iron bracket, the wall at the origin, the arm along +y: an oak board with a brass star on both
    faces, a crystal drop under it and a lantern at the tip of the arm."""
    p.box((0, 1.0, 0), (.07, 2.0, .07), 'iron'); p.tube([(0, .05, -.8), (0, .5, -.5), (0, 1.0, -.12), (0, 1.3, -.1)], .03, 4, 'iron', keep=0); p.slab((0, .04, -.35), (.3, .08, 1.1), 'iron', keep=0)
    for y in (.72, 1.68): p.slab((0, y, -.2), (.02, .02, .36), 'iron', keep=0)
    p.slab((0, 1.2, -1.0), (.1, 1.5, 1.2), 'wood'); p.slab((0, 1.2, -.38), (.16, 1.62, .08), 'wood', keep=0); p.slab((0, 1.2, -1.62), (.16, 1.62, .08), 'wood', keep=0)
    for sx in (-1, 1):
        c = (sx * .06, 1.2, -1.0); pts = [(math.cos(math.radians(90 + 36 * k)) * (.42 if k % 2 == 0 else .17), math.sin(math.radians(90 + 36 * k)) * (.42 if k % 2 == 0 else .17)) for k in range(10)]
        p.prism(pts[1::2], c, .05, 'gild', a=Y, b=Z)
        for k in range(5): p.prism([pts[(2 * k - 1) % 10], pts[2 * k], pts[(2 * k + 1) % 10]], c, .05, 'gild', a=Y, b=Z)
    p.gem((0, 1.2, -1.66), -Z, .09, .42, 'crystal', seed=2); lantern_body(p, (0, 1.96, -.03), .22, .9)


def quartz(p):
    """The quartz growth that broke through a house: one trunk of 9.6 m, eight leaning arms, small points, thrown stones and
    snapped rafters at its foot."""
    g = np.random.default_rng(31)
    p.gem((0, 0, -1.2), (.06, .04, 1), 1.2, 10.8, 'crystal', sides=7, seed=1, belly=.5)
    for k in range(8):
        a = math.radians(k * 45 + g.uniform(-14, 14)); dist = g.uniform(.8, 1.5); lean = math.radians(g.uniform(12, 34)); r = g.uniform(.45, .85); h = g.uniform(4.2, 8.2)
        p.gem((dist * math.cos(a), dist * math.sin(a), -.8), (math.sin(lean) * math.cos(a), math.sin(lean) * math.sin(a), math.cos(lean)), r, h, 'crystal', seed=40 + k, belly=g.uniform(.4, .6))
    for k in range(10):
        a = g.uniform(0, 2 * PI); dist = g.uniform(1.5, 2.5); lean = math.radians(g.uniform(15, 45))
        p.gem((dist * math.cos(a), dist * math.sin(a), -.2), (math.sin(lean) * math.cos(a), math.sin(lean) * math.sin(a), math.cos(lean)), g.uniform(.15, .3), g.uniform(.9, 2.0), 'crystal', seed=60 + k, keep=0)
    for k in range(9):
        a = math.radians(k * 40 + g.uniform(-12, 12)); d = g.uniform(1.9, 2.7)
        p.slab((d * math.cos(a), d * math.sin(a), g.uniform(.15, .4)), (g.uniform(.8, 1.4), g.uniform(.6, .9), g.uniform(.35, .55)), 'stone', M=rotx(g.uniform(-28, 28)) @ rotz(g.uniform(0, 180)), keep=1 if k % 3 == 0 else 0)
    for k in range(3):
        a = k * 120 + 40.; p.slab((1.7 * math.cos(math.radians(a)), 1.7 * math.sin(math.radians(a)), 1.1), (.16, 3.2, .18), 'wood', M=rotx(48 + 8 * k) @ rotz(a - 90), keep=0)


def flags(p):
    """Twelve metres square of old flagstones, the glass splinters of the badlands standing in the joints."""
    g = np.random.default_rng(5)
    if not p.near: p.slab((0, 0, .02), (11.6, 11.6, .04), 'stone', occ=.9); return
    for i in range(6):
        for j in range(7):
            if g.uniform() < .08: continue
            w, d = 2.0 * g.uniform(.8, .95), 12 / 7 * g.uniform(.8, .95)
            p.slab((-5 + i * 2.0 + g.uniform(-.06, .06), -6 + 6 / 7 + j * 12 / 7 + g.uniform(-.05, .05), .02 + g.uniform(0, .012)), (w, d, .05), 'stone', M=rotz(g.uniform(-4, 4)), occ=g.uniform(.82, .95))
    for k in range(16):
        x, y = -5 + 2.0 * g.integers(0, 6) + 1.0 + g.uniform(-.1, .1), g.uniform(-5.8, 5.8); a = g.uniform(0, 2 * PI); lean = g.uniform(.1, .6)
        p.gem((x, y, -.02), (lean * math.cos(a), lean * math.sin(a), 1), g.uniform(.03, .06), g.uniform(.10, .30), 'crystal', sides=4, seed=k, keep=0)


def ray_out(o, ang, c):
    """Where a ray from c leaves a polygon that is seen whole from c."""
    d = np.array([math.cos(ang), math.sin(ang)]); best = 1e9
    for i in range(len(o)):
        a = np.array(o[i], float); e = np.array(o[(i + 1) % len(o)], float) - a; den = d[0] * e[1] - d[1] * e[0]
        if abs(den) < 1e-9: continue
        w = a - c; t = (w[0] * e[1] - w[1] * e[0]) / den; u = (w[0] * d[1] - w[1] * d[0]) / den
        if t > 1e-6 and -1e-6 <= u <= 1 + 1e-6: best = min(best, t)
    return c + d * best


def gable(p):
    """The manor's gable, 14 m wide, 8 m above the wall it stands on: the round hole of the rose window with what is left of
    its stone spokes, one shoulder broken away, a pinnacle on the other."""
    o = [(-7, 0), (7, 0), (7, 2.2), (.6, 8.0), (-.8, 7.6), (-2.2, 5.9), (-4.6, 4.6), (-5.0, 2.9), (-7, 2.0)]; c = np.array([0, 3.6]); R = 2.2; t = .55
    ang = sorted(set([round(k * 2 * PI / (36 if p.near else 12), 5) for k in range(36 if p.near else 12)] + [round(math.atan2(q[1] - c[1], q[0] - c[0]) % (2 * PI), 5) for q in o])); n = len(ang)
    inn = [c + R * np.array([math.cos(a), math.sin(a)]) for a in ang]; out = [ray_out(o, a, c) for a in ang]
    V = [(q[0], t, q[1]) for q in inn] + [(q[0], t, q[1]) for q in out] + [(q[0], -t, q[1]) for q in inn] + [(q[0], -t, q[1]) for q in out]; F = []
    for i in range(n):
        j = (i + 1) % n; F += [(i, n + i, n + j, j), (2 * n + i, 2 * n + j, 3 * n + j, 3 * n + i), (n + i, 3 * n + i, 3 * n + j, n + j), (i, j, 2 * n + j, 2 * n + i)]
    p.put(V, F, 'stone')
    p.hoop((0, 0, 3.6), 2.2, 2.2, .2, 20, 'stone', a=X, b=Z); p.hoop((0, 0, 3.6), .75, .75, .13, 10, 'stone', a=X, b=Z, keep=0)
    for k in (0, 1, 2, 4, 5, 7): p.slab((1.47 * math.cos(k * PI / 4), 0, 3.6 + 1.47 * math.sin(k * PI / 4)), (1.5, .18, .16), 'stone', M=roty(-k * 45), keep=0)
    p.box((6.6, 0, 1.6), (1.3, 1.5, 3.2), 'stone'); p.lathe((6.6, 0, 3.2), [(.85, 0), (.12, 1.8)], 4, 'stone', rot=45, smooth=False); p.box((-6.6, 0, .9), (1.3, 1.5, 1.8), 'stone')
    p.slab((-5.6, 0, 3.1), (.9, 1.0, .5), 'stone', M=roty(18), keep=0); p.slab((-3.2, 0, 5.5), (.8, 1.0, .45), 'stone', M=roty(-30), keep=0); p.slab((0, 0, .1), (14.3, 1.3, .2), 'stone', keep=0)


def lancet(p):
    """A wall of 13 m with three tall pointed window holes, the last of them without its head."""
    p.box((0, 0, .4), (13, 1.0, .8), 'stone')
    for x0, x1, top in ((-6.5, -4.95, 5.7), (-3.05, -.95, 5.7), (.95, 3.05, 5.7), (4.95, 6.5, 3.3)): p.box(((x0 + x1) / 2, 0, (top + .8) / 2), (x1 - x0, 1.0, top - .8), 'stone')
    for xc in (-4, 0, 4):
        for sg in (1, -1):
            if xc == 4 and sg == -1: continue
            x0 = xc - sg * .95
            p.prism([(x0, 3.9), (x0 + sg * .24, 4.8), (x0, 4.8)], (0, 0, 0), 1.0, 'stone', a=X, b=Z); p.prism([(x0, 4.8), (x0 + sg * .24, 4.8), (xc, 5.35), (xc, 5.7), (x0, 5.7)] if xc != 4 else [(x0, 4.8), (x0 + sg * .24, 4.8), (x0 + sg * .5, 5.2), (x0, 5.5)], (0, 0, 0), 1.0, 'stone', a=X, b=Z)
    p.box((-4.4, 0, 6.05), (4.2, 1.0, .7), 'stone'); p.box((-.6, 0, 6.15), (3.2, .95, .9), 'stone', lean=(.0, 0)); p.slab((1.9, 0, 5.95), (1.8, 1.0, .5), 'stone'); p.slab((-1.0, 0, 5.78), (9.6, 1.12, .16), 'stone', keep=0)
    p.slab((-5.9, 0, 6.6), (1.0, .9, .45), 'stone', M=roty(8), keep=0); p.slab((5.9, 0, 3.5), (.9, .9, .45), 'stone', M=roty(-14), keep=0)


def arch(p):
    """A pointed arch that still stands, 7.7 m: two piers, fourteen wedge stones, the stub of the wall it carried."""
    for sx in (-1, 1): p.box((sx * 2.6, 0, 2.1), (1.1, 1.1, 4.2), 'stone'); p.slab((sx * 2.6, 0, .2), (1.4, 1.4, .4), 'stone', keep=0); p.slab((sx * 2.6, 0, 4.1), (1.32, 1.32, .26), 'stone', keep=0)
    n = 7 if p.near else 3; a0, a1 = 180., 107.4; step = (a0 - a1) / n; ln = math.radians(step) * 3.35 * 1.04
    for k in range(n):
        a = a0 - (k + .5) * step; ra = math.radians(a)
        for sx in (1, -1): p.slab((sx * (1.0 + 3.35 * math.cos(ra)), 0, 4.2 + 3.35 * math.sin(ra)), (ln, .95 + .04 * (k % 2), .62), 'stone', M=roty(-sx * (a + 90)))
    p.box((3.95, 0, 1.5), (1.6, .9, 3.0), 'stone'); p.slab((4.9, 0, .5), (1.2, .9, 1.0), 'stone', M=rotz(6)); p.slab((0, 0, 7.75), (.5, 1.0, .5), 'stone', M=roty(45), keep=0)


def stair(p):
    """A stair of twelve steps that climbs four metres along +y and ends in the air."""
    for i in range(12): p.box((0, .25 + i * .5, (i + 1) * .165), (2.2, .5, (i + 1) * .33), 'stone', keep=1 if i % 2 == 1 else 0)
    p.box((0, 6.6, 1.98), (2.2, 1.2, 3.96), 'stone'); p.slab((.6, 7.35, 3.6), (.9, .5, .5), 'stone', M=rotx(20), keep=0); p.slab((-.5, 7.3, 2.9), (.8, .4, .6), 'stone', keep=0)
    for i in range(0, 12, 3): p.slab((-1.0, .75 + i * .5, (i + 2) * .33 + .35), (.22, 1.5, .7), 'stone', keep=0)


def drum(p):
    """The stump of a column and three of its drums in the grass, the capital beside them."""
    p.lathe((0, 0, 0), [(.78, 0), (.78, .25), (.62, .35), (.56, 1.5), (.5, 1.56)], 10, 'stone', far=[(.78, 0), (.56, 1.56)])
    for c, d, r, l in (((1.6, .3, .56), (1, .3, 0), .55, 1.1), ((-.6, 1.9, .5), (.2, 1, 0), .5, .95), ((2.2, 2.2, .5), (-.6, 1, 0), .5, 1.0)): p.lathe(c, [(r, 0), (r, l)], 10, 'stone', d=d)
    p.slab((-1.7, .2, .3), (.95, .95, .42), 'stone', M=rotx(14) @ rotz(25))


def ivy(p):
    """Ivy that hangs four metres wide down a wall from the origin, the wall at y 0."""
    g = np.random.default_rng(17); p.slab((0, .12, -.15), (4.2, .3, .5), 'ivy')
    for k in range(6):
        x = -1.75 + k * .7; L = (3.0, 4.8, 2.2, 4.1, 3.4, 1.9)[k]
        p.lathe((x, .14, 0), [(.1, 0), (.42, .25), (.5, L * .45), (.34, L * .8), (.05, L)], 8, 'ivy', d=-Z, sq=(1, .3), smooth=True, far=[(.1, 0), (.5, L * .45), (.05, L)], keep=1 if k % 2 == 0 else 0)
    for k in range(46):
        x, z = g.uniform(-2.3, 2.3), -g.uniform(0, 4.6); a = rotz(g.uniform(-50, 50))[0]; s = g.uniform(.18, .3)
        p.prism([(-s * .5, 0), (s * .5, 0), (0, s)], (x, .2 + g.uniform(0, .15), z), .02, 'ivy', a=a, b=np.array([0, g.uniform(-.3, .3), -1.]), keep=0)


def bell(p):
    """Small bell gable for the end of a roof: two piers, a pediment under two slates, the bell and its beam, an iron cross."""
    p.slab((0, 0, .1), (3.0, .8, .2), 'stone')
    for sx in (-1, 1): p.box((sx * .95, 0, 1.3), (.7, .6, 2.2), 'stone')
    p.slab((0, 0, 2.65), (2.6, .6, .5), 'stone'); p.prism([(-1.45, 0), (1.45, 0), (0, 1.0)], (0, 0, 2.9), .7, 'stone', a=X, b=Z)
    for sx in (-1, 1): p.slab((sx * .78, 0, 3.48), (1.95, .95, .08), 'slate', M=roty(sx * 34.6))
    p.slab((0, 0, 2.3), (1.3, .14, .14), 'wood'); p.lathe((0, 0, 2.25), [(.03, 0), (.16, -.08), (.22, -.4), (.34, -.62), (.36, -.72)], 8, 'gild', far=[(.03, 0), (.22, -.4), (.36, -.72)])
    p.slab((0, 0, 4.3), (.05, .05, .8), 'iron', keep=0); p.slab((0, 0, 4.42), (.42, .05, .05), 'iron', keep=0)


def lantern(p):
    """Lantern post for a roof corner: a stone foot, an oak post with an arm, a big hanging lantern."""
    p.box((0, 0, .25), (.7, .7, .5), 'stone'); p.box((0, 0, 2.3), (.2, .2, 3.6), 'wood'); p.box((0, .5, 3.85), (.12, 1.3, .12), 'wood')
    p.slab((0, .42, 3.4), (.08, .08, 1.0), 'wood', M=rotx(45), keep=0); p.lathe((0, 0, 4.1), [(.16, 0), (.05, .2), (.02, .5)], 4, 'wood', keep=0, smooth=False)
    lantern_body(p, (0, 1.05, 3.79), .3, 2.1)


PARTS = {'roof': roof, 'roof_low': roof_low, 'roof_broken': roof_broken, 'turf': turf, 'chimney': chimney, 'gallery': gallery, 'tower': tower, 'board': board, 'quartz': quartz,
         'flags': flags, 'gable': gable, 'lancet': lancet, 'arch': arch, 'stair': stair, 'drum': drum, 'ivy': ivy, 'bell': bell, 'lantern': lantern}
LIT = ('crystal', 'lamp_amber')


def build(name, fn, out, fast):
    """Bakes one part, then checks by numbers what the eye cannot: the outward faces and the crystal alpha."""
    res = kitlib.make(name, lambda k: fn(O(k)), out, seed=sum(map(ord, name)), lods=2, ao=1.2, samples=8 if fast else 18)
    for l, (V, T, N, C, sl, slots, uv) in enumerate(res):
        f = np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]]); f /= np.maximum(np.linalg.norm(f, axis=1, keepdims=True), 1e-12)
        if ((N * f[:, None]).sum(2) < .0).any(): print('NORMAL AGAINST FACE', name, l, flush=True)
        for k, s in enumerate(slots):
            if s in LIT and (sl == k).any():
                a = C[sl == k][..., 3]
                if a.min() < .749 or a.max() > 1.001: print('ALPHA', name, s, a.min(), a.max(), flush=True)
    return res


if __name__ == '__main__':
    a = sys.argv[sys.argv.index('--') + 1:]; out = a[0]; pics = a[1] if len(a) > 1 else '-'; fast = '+fast' in a; todo = [x for x in a[2:] if not x.startswith('+') and not x.startswith('=')] or list(PARTS)
    done = {}
    for kind in todo: done['out_' + kind] = build('out_' + kind, PARTS[kind], out, fast)
    if pics != '-':
        # The picture maker is no part of the game: it lies in the picture folder (Builds/Look/F4/outland/outland_pics.py).
        sys.path.insert(0, pics); import outland_pics as op; op.run(sys.modules[__name__], done, pics, a)
