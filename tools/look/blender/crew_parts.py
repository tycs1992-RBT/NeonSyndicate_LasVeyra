"""Look Revamp: plain, cheap gauntlets for the crews of the four families, after the owner's picture 39 (built by arm_forms.py).

One forearm piece and one shoulder piece for each family: crew_<ember|storm|void|glass>_arm and crew_<family>_shoulder, under 900
triangles near and 300 far. Axes as for the arm parts (along the arm +x, thumb +y, outside +z); the game mirrors them for the left.
Ember: dark iron (slot iron) with burning cracks and spikes. Storm: copper bands, coils and prisms. Void: heavy riveted brass around a violet
lens. Glass: steel plates overgrown with ice. The same pivots stand in LookArmRules.Forms.cs (Crew).
"""
import math
import numpy as np
from arm_forms import A, U, L, PI, surf, LEAF, THORN, PRISM, CHUNK
from arm_ranks import sleeve


def shell(s, slot, fn, xs, a0, a1, out, n=7, keep=2):
    """a bent plate over the sleeve from xs[0] to xs[-1], between two angles"""
    if s.lod > keep: return
    n = (n, max(4, n * 2 // 3), 3)[s.lod]; xs = xs if s.lod == 0 else (xs[0], xs[-1]); an = np.linspace(a0, a1, n); V = np.array([fn(x, a, out)[0] for x in xs for a in an]); W = np.array([fn(x, a, out)[1] for x in xs for a in an])
    F = [(i * n + j, i * n + j + 1, (i + 1) * n + j + 1, (i + 1) * n + j) for i in range(len(xs) - 1) for j in range(n - 1)]; s.put(slot, V, F, True, want=[W[list(f)].mean(0) for f in F])
    if s.lod == 0:          # a rim, so the plate has a thickness
        for x in (xs[0], xs[-1]): s.cord(slot, [fn(x, a, out - .003)[0] for a in an], (.0045, .0045), 4, n, straight=False)


def rivets(s, slot, fn, x, angles, out, r=.0065):
    for a in angles: p, q = fn(x, a, out); s.prism(slot, p - q * .004, p + q * .008, r, 5, (.2, .4), 0)


def band(s, slot, fn, x, out, r=.0075, n=12, a0=0., a1=2 * PI, keep=1): s.cord(slot, [fn(x, a, out)[0] for a in np.linspace(a0, a1, n)], (r, r), 4, n, keep=keep)


def arm(fam):
    def f(s):
        g = s.g; top = PI / 2
        if fam == 'ember':
            shell(s, 'iron', surf, (L * .22, L * .50, L * .86), -.35, PI + .35, .012, 8); shell(s, 'iron', surf, (L * .80, L * 1.02), .15, PI - .15, .020, 5, 1)
            for i in range(4): x = L * (.84 - .19 * i); p, q = surf(x, top + .22 * (1 if i % 2 else -1), .010); s.shard('ember', p, q + A(-.9, 0, 0), q, .0200, .0130, .085 + .012 * i, LEAF, 4, 2 if i % 2 == 0 else 1, .12)
            for i in range(3): s.cord('hot', [surf(L * (.30 + .50 * t), top + (i - 1) * .75 + math.sin(t * 7 + i * 2) * .22, .014)[0] for t in np.linspace(0, 1, 6)], (.0034, .0040, .0016), 4, 6, keep=1)
        elif fam == 'storm':
            for x in (L * .26, L * .56, L * .88): band(s, 'copper', surf, x, .010, .0090, 11, keep=2)
            s.cord('copper', [surf(L * (.28 + .58 * t), -.6 + t * 3 * 2 * PI, .008)[0] for t in np.linspace(0, 1, 26)], (.0052, .0052), 4, 26, keep=1)
            for i in range(4): x = L * (.80 - .18 * i); p, q = surf(x, top + .30 * (1 if i % 2 else -1), .008); s.shard('storm', p, q + A(-.35, 0, 0), q, .0125, .0115, .075 + .010 * (i % 2), PRISM, 6, 2 if i % 2 == 0 else 1); s.prism('copper', p + q * .004, p + q * .016, .0165, 6, (.2, .2), 0)
            p, q = surf(L * .56, top, .012); s.prism('spark', p, p + q * .020, .0130, 6, (.3, .5), 1)
        elif fam == 'void':
            shell(s, 'brass', surf, (L * .16, L * .52), -.6, PI + .6, .016, 9); shell(s, 'brass', surf, (L * .46, L * .78, L * 1.00), -.5, PI + .5, .022, 9)
            rivets(s, 'brass', surf, L * .22, np.linspace(-.3, PI + .3, 6), .017); rivets(s, 'brass', surf, L * .94, np.linspace(-.2, PI + .2, 6), .023)
            p, q = surf(L * .66, top, .022); s.prism('brass', p - q * .004, p + q * .012, .0340, 8, (.15, .30), 1); s.shard('voidlit', p + q * .004, q, A(1, 0, 0), .0220, .0220, .026, CHUNK, 6, 2, 0, .04)
            for i in range(3): x = L * (.30 + .10 * i); p, q = surf(x, top - .9 + .9 * i, .016); s.shard('void', p, q + A(-.5, 0, 0), q, .0190, .0160, .050, CHUNK, 5, 1 if i == 1 else 0)
        else:
            shell(s, 'steel', surf, (L * .20, L * .52, L * .88), -.30, PI + .30, .011, 8); band(s, 'steel', surf, L * .54, .013, .0060, 11, -.3, PI + .3, 0)
            for i in range(7): x = L * (.90 - .11 * i); p, q = surf(x, top + (.50 if i % 3 == 0 else -.35 if i % 3 == 1 else .05), .009); s.shard('ice' if i % 2 else 'glass', p, q + A(-.55 - .2 * (i % 2), 0, 0), q, .0165, .0135, (.105 if i % 2 == 0 else .070) * g.uniform(.9, 1.15), PRISM, 5, 2 if i % 3 == 0 else 1, .04)
            for i in range(5): x = L * (.84 - .15 * i); p, q = surf(x, top + 1.1 * (1 if i % 2 else -1), .009); s.shard('ice', p, q + A(-.8, 0, 0), q, .0100, .0085, .050, THORN, 4, 0)
    return f


def shoulder(fam):
    def f(s):
        g = s.g; top = PI * .5; rows = ((-.045, -.012, .030), (.018, .060), (.050, .096))
        metal = {'ember': 'iron', 'storm': 'copper', 'void': 'brass', 'glass': 'steel'}[fam]
        for j, xs in enumerate(rows): shell(s, metal, sleeve, xs, PI * (.02 + .03 * j), PI * (.98 - .03 * j), (.030 if fam == 'void' else .022) - .005 * j, 8, 2 if j < 2 else 1)
        if fam == 'ember':
            for i, (x, a, h) in enumerate(((-.030, .50, .150), (-.020, .28, .105), (-.020, .72, .115), (.030, .40, .085), (.034, .62, .090))): p, q = sleeve(x, PI * a, .020); s.shard('ember', p, q + A(-.55, 0, 0), q, h * .20, h * .13, h, LEAF, 4, 2 if i < 3 else 1, .10)
            for i in range(3): s.cord('hot', [sleeve(-.03 + .11 * t, PI * (.30 + .20 * i) + math.sin(t * 6 + i) * .20, .025 - .010 * t)[0] for t in np.linspace(0, 1, 6)], (.0036, .0042, .0016), 4, 6, keep=1)
        elif fam == 'storm':
            for i, (x, a, h) in enumerate(((-.028, .50, .165), (-.018, .30, .125), (-.018, .70, .135), (.036, .50, .090))):
                p, q = sleeve(x, PI * a, .020); d = U(q + A(-.35, 0, 0)); s.prism('copper', p, p + d * h, .0085, 5, (.05, .25), 2 if i < 3 else 1)
                for k in range(3): c = p + d * h * (.22 + .22 * k); s.prism('copper', c - d * .007, c + d * .007, .0200 - .0035 * k, 6, (.3, .3), 1 if k == 0 else 0)
                s.shard('storm', p + d * h * .80, d, q, .0090, .0090, h * .42, PRISM, 5, 1)
            p, q = sleeve(.040, PI * .5, .012); s.prism('spark', p, p + q * .016, .0120, 6, (.3, .5), 1)
        elif fam == 'void':
            rivets(s, 'brass', sleeve, -.030, np.linspace(PI * .15, PI * .85, 5), .031, .0075); rivets(s, 'brass', sleeve, .088, np.linspace(PI * .15, PI * .85, 5), .021, .0070)
            p, q = sleeve(.012, top, .028); s.prism('brass', p - q * .004, p + q * .014, .0420, 8, (.15, .30), 1); s.shard('voidlit', p + q * .006, q, A(1, 0, 0), .0280, .0280, .030, CHUNK, 6, 2, 0, .04)
            for i in range(4): a = PI * (.22 + .19 * i); p, q = sleeve(-.040, a, .028); s.shard('void', p, q + A(-.7, 0, 0), q, .0220, .0180, .060, CHUNK, 5, 1 if i % 2 else 0)
        else:
            for i, (x, a, h) in enumerate(((-.030, .50, .190), (-.022, .30, .135), (-.022, .70, .150), (.020, .42, .120), (.026, .62, .105), (.062, .52, .085), (-.036, .86, .095))): p, q = sleeve(x, PI * a, .016); s.shard('glass' if i % 2 == 0 else 'ice', p, q + A(-.60, 0, 0), q, h * .15, h * .12, h, PRISM, 5 if i < 3 else 4, 2 if i < 3 else 1, .03)
            for i in range(6): w = i * PI / 3; p, q = sleeve(.010 + .050 * math.cos(w), PI * .5 + .6 * math.sin(w), .016); s.shard('ice', p, q + A(-.3, 0, 0), q, .0095, .0085, .050, THORN, 4, 0)
    return f


FAMILIES = ('ember', 'storm', 'void', 'glass')
PIVOT = {**{'crew_%s_arm' % f: A(L * .55, 0, .03) for f in FAMILIES}, **{'crew_%s_shoulder' % f: A(.020, 0, .040) for f in FAMILIES}}
PARTS = {**{'crew_%s_arm' % f: arm(f) for f in FAMILIES}, **{'crew_%s_shoulder' % f: shoulder(f) for f in FAMILIES}}
GROUPS = {'crew': 'crew_'}
