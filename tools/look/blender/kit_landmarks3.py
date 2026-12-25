"""Prism Gate, Hollow Tusk and Dawnneedle, built again. Run inside Blender:
  blender -b --factory-startup -t 4 -P kit_landmarks3.py -- <Resources/Look/Kit or -> <picture folder or -> [+nobake] [names]
Same file names, same foot, same height and the same file format as kit_landmarks.py, whose builder, baker, writer and proof
renderer are used here unchanged. All three are grown from long clear blades with a point at each end, because the game now
draws them with the shader of its small crystals (LookLandmarks.Giant): that one shows cut faces, not painted stone.
Prism Gate: a wheel of overlapping blades that leaves a round window open, with rays round it like a sun of glass; one
stretch of it is broken out and hangs in the air beside the gap.
Hollow Tusk: two claws, each a braid of dark strands that ends in one point, and between them a black heart that floats in a
belt of stones.
Dawnneedle: a tall needle in a bud of blades that lean against it, and shards that climb round its upper half."""
import bpy, sys, os, math, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
sys.path.append('C:/games/NeonSyndicate_LookRevamp/tools/look/blender')
import kitlib
import kit_landmarks as K
import kit_landmarks2 as K2
from kit_landmarks import unit, grow

UP = np.array([0., 0., 1.])


def blade(b, a, z, r, wide=1.3, thin=.45, rot=0., hint=(0, 1, 0), share=(0., 1.), waist=.42, tl=2.6, keep=1, sides=6):
    """one long crystal from point a to point z with a tip at both ends; its widest place lies at the share `waist`"""
    a = np.asarray(a, float); z = np.asarray(z, float); d = unit(z - a); m = a + (z - a) * waist; k = max(wide, thin) ** .5; s0, s1 = share; sm = s0 + (s1 - s0) * waist
    grow(b, m, z - d * r * .62 * tl * k, r, r * .62, keep=keep, sides=sides, wide=wide, thin=thin, rot=rot, a0=sm, a1=s1, tl=tl, hint=hint)
    grow(b, m, a + d * r * .62 * tl * k, r, r * .62, keep=keep, sides=sides, wide=wide, thin=thin, rot=-rot, a0=sm, a1=s0, tl=tl, hint=hint)


def lit(b, c, ax, up, down, r, rot=0., sides=4, keep=1, tl=1.8):
    """a floating stone whose waist carries the lowest share of the scale, where the game keeps the light, with dark ends"""
    for s, h, end, t in ((1, up, .95, tl), (-1, down, .70, tl * 1.25)):
        k = r * (.82 if s > 0 else .72); grow(b, c, c + ax * s * (h - k * t), r, k, keep=keep, sides=sides, wide=1.04, thin=.98, rot=rot * s, a0=.04, a1=end, tl=t)


def prism_gate2(b):
    """Glasslight Barrens, Glass, 100 m: a sun of glass standing on its edge, with a round window in its middle"""
    g = b.g; b.foot(24, 12, 7, 4, rubble=26); b.boulders(24, 12, 7); b.fallen(24, 12, 9, 6., 14.)
    cz = 51.; at = lambda q, r, y=0.: np.array([math.cos(q) * r, y, cz + math.sin(q) * r]); out = lambda q: (math.cos(q), 0., math.sin(q)); along = lambda q: (-math.sin(q), 0., math.cos(q))
    gap = math.radians(47.); n = 13; w = 2 * math.pi / n      # the broken stretch: one blade of the wheel is missing there
    for i in range(n):                   # the wheel: every blade starts inside the one before it and ends outside the next
        q = gap + i * w
        if i == 0: continue
        y = 1.5 * (-1) ** i; r = (5.0, 4.4, 5.4, 4.7)[i % 4]
        blade(b, at(q - w * .98, 28.5 + .9 * (i % 3), y), at(q + w * .98, 38.0 + 1.6 * (i % 2), -y), r, 1.22, .62, 0., out(q), (.10, .62), .42, 1.7)
        if b.lod == 0:                   # a thin one lies against it, closer to the window
            blade(b, at(q - w * .55, 27.6, y * 2.4), at(q + w * .70, 32.0, y * 1.6), r * .40, 1.2, .6, .1, out(q), (.05, .45), .45, 2.2, 0)
    m = 17
    for i in range(m):                   # the rays: broad blades, a long one and a short one in turn, none below
        q = i * 2 * math.pi / m + .02; off = (q - gap + math.pi) % (2 * math.pi) - math.pi; up = math.sin(q)
        if abs(off) < .20 or up < -.62: continue
        L = (17.0, 8.5)[i % 2] * (1. + .22 * abs(math.cos(q)) ** 3); L = min(L, 11.4 if up > .90 else L); y = (.8, -1.8)[i % 2] * (1 if i % 4 < 2 else -.7)
        blade(b, at(q, 29.5, y), at(q + .03 * (-1) ** (i // 2), 37.8 + L, y * .3), (3.9, 2.7)[i % 2], 1.42, .40, 0., along(q), (.22, 1.), .42, 2.3)
        if b.lod == 0 and i % 2 == 0:    # two slim ones at the foot of every long ray
            for s in (-1, 1): blade(b, at(q + s * .055, 33., -y * 1.4), at(q + s * .13, 38.5 + L * .42, -y), 1.35, 1.3, .5, 0., along(q), (.25, .9), .42, 2.6, 0)
    c = at(gap, 43.)                     # what broke out hangs beside its place, turned away
    for i, (p, d, L, r) in enumerate((((-3, 0, -5), (.78, .10, -.70), 22., 4.4), ((7, 2.4, 3), (.62, -.30, -.78), 18., 3.6), ((-1, -2.6, 9), (.35, .25, .9), 13., 2.5), ((12, -.5, -4), (.9, .2, .35), 9., 1.8), ((2, 1.5, -12), (.2, -.5, .85), 7., 1.4), ((15, 2, 7), (-.3, .4, .8), 6., 1.2), ((8, -2, 14), (.7, .1, .7), 5., 1.))):
        if b.lod > 0 and i > 2: continue
        p = c + np.array(p, float); d = unit(d); blade(b, p - d * L * .5, p + d * L * .5, r, 1.25, .55, 0., (d[2], .3, -d[0]), (.15, .85), .5, 1.8)
    b.cluster(-17, 0, 10, 8, 7, 11, 24, lean=.50, r=.095); b.cluster(17, 0, 10, 8, 7, 11, 24, lean=.50, r=.095, start=.5)


def hollow_tusk2(b):
    """Redspire Badlands, Void, 120 m: two claws of braided dark crystal, and the heart they do not let go of"""
    g = b.g; b.foot(36, 14, 7, 4, rubble=34); b.boulders(36, 14, 8, 1.5, 3.5); b.fallen(34, 14, 8)
    for sd, tall, base, lean in ((-1, 116., 25., 1.), (1, 101., 24., .92)):
        def mid(u): return np.array([sd * (base + 19. * math.sin(math.pi * min(u * .98, 1.)) - (base - 3.) * u ** 2.3), sd * -5. * u, .5 + (tall - .5) * math.sin(u * math.pi / 2) ** .94])
        strands = 6
        for j in range(strands):         # the strands wind round the middle of the claw and end one after the other
            end = (1., .80, .90, .70, .84, .62)[j]; ph = j * 2 * math.pi / strands + (.4 if sd < 0 else 0.); k = 6 if b.lod == 0 else 4; P = []; R = []
            for i in range(k):
                u = end * (i / (k - 1.)) ** .92; c = mid(u); t = unit(mid(min(1., u + .02)) - mid(max(0., u - .02))); A = unit(np.cross(t, (0, 1, 0))); Bn = np.cross(t, A)
                a = ph + sd * 1.9 * u; o = 8.6 * (1 - u) ** .60 * (0. if j == 0 else 1.) + (0. if j == 0 else .35); P.append(c + (A * math.cos(a) + Bn * math.sin(a) * .82) * o); R.append((7.2 if j == 0 else 4.7) * (1 - u / end * .82) ** .72 + .30)
            P[0] = P[0] - UP * 3.
            b.grown(np.array(P), R, 6, wide=1.06, thin=.80, a0=.0, a1=1. if j == 0 else .9, sats=0, over=.12, keep=1 if j < 5 else 0, broken=.12)
        for i in range(5):               # thorns on the back of the claw
            u = (.16, .32, .47, .62, .76)[i]; p = mid(u); out = unit([sd * 1., .30 * (-1) ** i, .85 + u * .4]); h = (18, 21, 17, 13, 9)[i]
            blade(b, p, p + out * (h + 7.), h * .115, 1.05, .8, i, (0, 1, 0), (.25, 1.), .40, 2.6, 0 if i % 2 else 1)
    c = np.array([0., 0., 66.])          # the heart: a black obelisk with a lit waist, turned a little, with two smaller ones
    ax = unit([.16, .05, 1.]); lit(b, c, ax, 22., 20., 6.2, .6)
    for i, (o, L, r) in enumerate((((9.5, 1., 6.), 15., 2.2), ((-9., -1.5, -5.), 13., 2.0), ((-7.5, 2., 12.), 9., 1.4), ((8., -2., -10.), 8., 1.3))):
        lit(b, c + np.array(o), ax, L * .52, L * .48, r, .6 + i, 4, 1 if i < 2 else 0)
    for i in range(20 if b.lod == 0 else 8):   # the belt of stones round it
        a = i * 2 * math.pi / (20 if b.lod == 0 else 8) + g.uniform(-.12, .12); R0 = g.uniform(15.5, 19.5); r = g.uniform(.8, 2.6) * (1.3 if b.lod else 1.); p = c + np.array([math.cos(a) * R0, math.sin(a) * R0 * .75, math.cos(a + .5) * 5.5 + g.uniform(-1, 1)])
        b.lump(p, [r, r * .8, r * g.uniform(.7, 1.3)], 'rock', 1., fine=r > 1.5)
    b.cluster(-26, 0, 13, 11, 6, 7, 18, lean=.8, r=.09); b.cluster(26, 0, 13, 11, 6, 7, 18, lean=.8, r=.09, start=1.)


def dawnneedle2(b):
    """Core, Glass, 140 m: a needle in a bud of long blades, and shards that climb round it"""
    g = b.g; b.foot(16, 16, 7, 6, rubble=22); b.boulders(16, 16, 6); b.fallen(16, 16, 8)
    # the needle itself: three stretches, each grown out of the one below it
    grow(b, [0, 0, -2.], [.4, .2, 62.], 7.4, 6.0, sides=6, wide=1.06, thin=.92, rot=.2, a0=0., a1=.55, tl=1.6)
    grow(b, [.6, -.4, 46.], [-.3, .3, 96.], 5.2, 4.1, sides=6, wide=1.06, thin=.92, rot=.7, a0=.30, a1=.80, tl=2.0)
    grow(b, [-.3, .3, 84.], [0, 0, 124.5], 3.7, 2.2, sides=6, wide=1.06, thin=.92, rot=.1, a0=.55, a1=1., tl=7.0)
    rows = ((8, 9.6, .0, (70, 48, 62, 40, 76, 52, 66, 44), 4.3, .155), (6, 6.4, .45, (96, 78, 104, 84, 91, 72), 3.3, .075))
    for n, (count, R, ph, tops, r, lean) in enumerate(rows):       # two rings of blades that lean against it like a bud
        for i in range(count):
            a = ph + i * 2 * math.pi / count; h = tops[i]; d = np.array([math.cos(a), math.sin(a), 0.]); t = np.array([-d[1], d[0], 0.])
            foot = d * R + t * 1.6; top = d * (R * .50 + (2.4 if n == 0 else 1.6)) + t * (-3.4 if n == 0 else -2.6) + UP * h
            blade(b, foot - UP * 3., top, r * (.86 + .28 * ((i * 5) % 3) / 2.), 1.35, .56, .0, t, (0., .55 + .35 * h / 104.), .46, 3.0, 1 if n == 0 or i % 2 == 0 else 0)
    for i in range(12):                  # the shards climb once round it and grow smaller
        q = i / 11.; a = .6 + q * 5.6; R = 14.5 - 7.5 * q; z = 70. + 56. * q; L = 15. - 9. * q; p = np.array([math.cos(a) * R, math.sin(a) * R, z]); d = unit([math.cos(a) * .16, math.sin(a) * .16, 1.])
        blade(b, p - d * L * .5, p + d * L * .5, L * .105, 1.15, .72, i, (0, 1, 0), (.35, 1.), .42, 2.6, 1 if i % 2 == 0 else 0)
    b.cluster(0, 0, 14, 14, 9, 8, 21, lean=.62, r=.09)


NEW = {'prism_gate': prism_gate2, 'hollow_tusk': hollow_tusk2, 'dawnneedle': dawnneedle2}

if __name__ == '__main__':
    arg = sys.argv[sys.argv.index('--') + 1:]; out, pv = arg[0], arg[1]; bake = '+nobake' not in arg; only = [n for n in NEW if n in arg] or list(NEW)
    for n in only:
        old = K.build(n, False); K.MAKE[n] = NEW[n]; new = K.build(n, bake); K.check(n, new); V = new[0][0]
        print('TRIS', n, 'old', [len(r[1]) for r in old], 'new', [len(r[1]) for r in new], 'top', round(float(V[:, 2].max()), 4), 'inward', K2.inward(new), flush=True)
        if out != '-':
            os.makedirs(out, exist_ok=True); p = os.path.join(out, 'landmark_' + n + '.bytes'); kitlib.write(p, new); print('KIT landmark_' + n, 'kb', round(os.path.getsize(p) / 1024., 1), flush=True)
        if pv != '-':
            os.makedirs(pv, exist_ok=True); a = [K2.tile(n, new, m, d, t) for d, t in ((250, 0.), (60, 0.), (250, 1.1), (900, 0.)) for m in ('day', 'night')]
            K2.save_jpg(np.concatenate([np.concatenate(a[:4], 1), np.concatenate(a[4:], 1)], 0), os.path.join(pv, n + '.jpg'))
