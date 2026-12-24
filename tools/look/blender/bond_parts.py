"""Look Revamp: the Bond Form: the crystals of a pet grown over Malik, after the owner's pictures 5 to 10 (built by arm_forms.py).

Glint, the quartz drakeling: bond_glint_wing, _shoulder, _crest. Hob, the kiln golem: bond_hob_shoulder, _chest, _back, _arm.
Skein, the storm wyvern: bond_skein_coil, _shoulder, _arm.

Pieces for the chest stand in their own axes with the pivot on the body: x to his right, y ahead, z up (in the game x, z, y).
Pieces for the upper arm and the forearm use the axes of the arm parts (along the arm +x, ahead or thumb +y, outside or back of
the hand +z) and hang on the right side; the game mirrors them for the left. The same numbers stand in BondFormParts.cs.
"""
import math
import numpy as np
from arm_forms import A, U, L, PI, surf, curve, LEAF, THORN, PRISM, CHUNK
from arm_ranks import sleeve, crystal, ARM

away = lambda p: p * A(0, 1, 1)                 # the way out of an arm, for rings around it
AHEAD = A(0, 1, 0)


def cluster(s, p, d, up, sizes, spread, slots=('quartz', 'glass'), r=.024, keep=2, seed=0.):
    """a star of clear points: the first stands in the middle, the others lean out around it"""
    g = s.g; d = U(d); u = U(np.cross(d, up)); v = np.cross(u, d); n = len(sizes) - 1
    for i, h in enumerate(sizes):
        w = i * 2 * PI / max(1, n) + seed; o = A(0, 0, 0) if i == 0 else u * math.cos(w) + v * math.sin(w); q = p + o * r * g.uniform(.8, 1.2); e = d + o * spread * g.uniform(.8, 1.25); slot = slots[i % len(slots)]; s.shard(slot, q, e, up, h * .120, h * .105, h, PRISM, 6, keep if i % 3 == 0 else 1 if i % 3 == 1 else 0, .02)
        if slot == 'glass': s.shard('ice', q, e, up, h * .066, h * .056, h * .72, PRISM, 4, 0)
        if i % 2 == 0: s.shard('ice', q - d * h * .02, e + o * .55, up, h * .070, h * .062, h * .42, THORN, 5, 0)


# ---------------------------------------------------------------- Glint

WING = [A(0, 0, 0), A(.095, -.085, .105), A(.230, -.150, .215), A(.385, -.185, .275)]


def glint_wing(s):
    """the right wing, half open: a limb of quartz and nine long clear feathers with a lit spine"""
    g = s.g; B = curve(WING, 40)
    for a, b, r in ((0, 13, .036), (11, 26, .031), (24, 39, .025)): s.prism('quartz', B[a], B[b], r, 6, (.12, .16)); s.prism('quartz', B[a] + A(.006, .020, .018), B[b] + A(-.010, .012, .012), r * .55, 5, (.16, .30), 0)
    for k in range(9):
        f = k / 8; p, T, up, sd = s.at(B, .16 + .82 * f, AHEAD); a = math.radians(-82 + 126 * f); d = U(A(math.cos(a), -.16 - .16 * (1 - f), math.sin(a))); h = (.36 + .31 * f ** .8) * g.uniform(.97, 1.03) * (.94 if k == 8 else 1); dr = A(.02, -.03, -.055) * (.4 + f); P = [p - d * .02, p + d * h * .34 + dr * .10, p + d * h * .70 + dr * .45, p + d * h + dr]; w = .043 - .004 * abs(k - 5); wid = (.35 * w, w, .95 * w, .60 * w, .0006); thk = (.0085, .0105, .0085, .0055, .0004); C = curve(P, 24); W = lambda u: np.interp(u, np.linspace(0, 1, 5), wid)
        s.loft('glass', P, AHEAD, wid, thk, 'dia', 8, .06, .006, keep=2); s.cord('crack', [s.at(C, u, AHEAD)[0] for u in np.linspace(.02, .96, 6)], (.0046, .0036, .0010), 4, 8, keep=1)
        for sg in (1, -1): s.cord('crack', [s.at(C, u, AHEAD)[0] + s.at(C, u, AHEAD)[3] * sg * W(u) for u in np.linspace(.10, 1, 7)], (.0019, .0017, .0008), 3, 9, keep=0)
        s.shard('quartz', p + A(0, .014, 0), d, AHEAD, w * .74, .0110, h * .40, LEAF, 4, 1, .0)          # the short feathers over the roots
    for q, h, d in ((.02, .15, A(-.10, -.75, .8)), (.33, .19, A(-.25, -.35, 1)), (.34, .12, A(.1, .5, .9)), (.68, .17, A(-.12, -.30, 1)), (.98, .21, A(.35, -.10, 1))): p = s.at(B, q, AHEAD)[0]; cluster(s, p, d, AHEAD, (h, h * .62, h * .55, h * .48), .55, r=.018, keep=1)


def glint_shoulder(s):
    p, q = sleeve(.002, PI * .54, -.012); up = A(1, 0, 0)
    cluster(s, p, q * .9 + A(-.75, -.18, 0), up, (.215, .165, .120, .150, .105, .160, .115, .140), .62, r=.036)
    for i in range(12): w = i * 2 * PI / 12; x, a = .016 + .056 * math.cos(w), PI * .56 + .058 * math.sin(w) / .080; c, n = sleeve(x, a, -.012); s.shard('ice' if i % 2 else 'quartz', c, n * .5 + A(math.cos(w) - .2, 0, 0) + np.cross(n, (1, 0, 0)) * math.sin(w) * -.9, n, .0135, .0105, .062 * s.g.uniform(.85, 1.25), PRISM, 5, 1 if i % 2 else 0)


def glint_crest(s):
    """a fan of points behind the neck with a row of plates down the spine"""
    for i in range(9):
        k = i - 4; a = k * .30; h = (.275 - .034 * abs(k)) * (1 if i % 2 == 0 else .82); c = A(math.sin(a) * .058, -.012 * (i % 2), -.045 + math.cos(a) * .030); d = A(math.sin(a) * 1.05, -.42 - .10 * (i % 2), math.cos(a)); s.shard('glass' if i % 2 == 0 else 'quartz', c, d, AHEAD, .0290 if i % 2 == 0 else .0230, .0180, h, PRISM, 6, 2 if i % 2 == 0 else 1, -.04)
        if i % 2 == 0: s.shard('ice', c, d, AHEAD, .0150, .0100, h * .74, PRISM, 4, 0); s.prism('crack', c + U(d) * h * .02, c + U(d) * h * .82, .0030, 3, (.1, .1), 1)
        s.shard('ice', c + A(0, .012, -.012), d + A(0, .35, -.3), AHEAD, .0130, .0110, .070, THORN, 5, 0)
    for i in range(4): z = -.075 - .058 * i; s.shard('quartz', A(0, .006, z), A(0, -.80, .75), A(0, 1, .6), .0290 - .004 * i, .0130, .092 - .012 * i, LEAF, 5, 1); [s.shard('ice', A(sg * .020, .004, z - .012), A(sg * .75, -.6, .45), AHEAD, .0110, .0090, .050 - .006 * i, THORN, 5, 0) for sg in (1, -1)]


# ---------------------------------------------------------------- Hob

def bricks(s, at, a0, a1, n, w, t, gap=.05, off=0., keep=2):
    """a course of keeled kiln bricks along at(angle) with fire in the joints"""
    g = s.g; cut = [a0] + [a0 + (a1 - a0) * (i + off) / n for i in range(1 if off < .5 else 0, n + 1) if 0 < (i + off) / n < 1] + [a1]
    for i in range(len(cut) - 1): b, c = cut[i] + (gap if i else 0), cut[i + 1] - (gap if i < len(cut) - 2 else 0); lift = g.uniform(-.0015, .0025); P = np.array([at(a, lift) for a in np.linspace(b, c, 9)]); s.loft('brick', P, s.way, (w * g.uniform(.96, 1.03),) * 2, (t, t), 'slab', 4, .06, .002, keep=keep, skew=(g.uniform(-.12, .12), g.uniform(-.12, .12)))


def hob_shoulder(s):
    """four courses like the shell of a tortoise, brass between them, fire in the gaps and on top"""
    s.way = away
    for j in range(4):
        x = -.040 + .052 * j; out = .030 - .004 * j; a0, a1 = PI * (-.10 + .02 * j), PI * (1.12 - .02 * j); at = lambda a, l=0., x=x, out=out: sleeve(x, a, out)[0] * A(0, 1, 1) + A(x, 0, 0) + away(sleeve(x, a, 0)[1]) * l
        s.loft('hot', [at(a, -.012) for a in np.linspace(a0, a1, 12)], away, (.0265,) * 2, (.0090,) * 2, 'dia', 7, .02, .001, keep=1); bricks(s, at, a0, a1, 5 if j % 2 else 4, .0235, .0155, .045, .5 * (j % 2))
        if j < 3: y = x + .026; s.loft('brass', [sleeve(y, a, out + .008)[0] * A(0, 1, 1) + A(y, 0, 0) for a in np.linspace(a0, a1, 14)], away, (.0072,) * 2, (.0075,) * 2, 'dia', 8, .0, .0, keep=1)
        for a in (a0 + .10, a1 - .10): p, q = at(a), away(sleeve(x, a, 0)[1]); s.prism('brass', p, p + U(q) * .024, .0095, 6, (.1, .22), 0)
    for i, (x, a, h) in enumerate(((-.020, .50, .175), (-.012, .30, .125), (-.012, .72, .140), (.030, .42, .105), (.034, .62, .118), (.078, .52, .085), (-.030, .92, .095))): p, q = sleeve(x, PI * a, .030); crystal(s, 'ember', p, q + A(-.75, 0, 0), q, h, i < 5, 2 if i < 3 else 1); s.shard('coal', p, q + A(-.4, 0, 0), q, .0140, .0120, .034, CHUNK, 5, 0)


def hob_chest(s):
    """the door of the kiln on his chest: an arch of bricks around a burning heart behind brass bars"""
    c = A(0, .012, 0); s.way = AHEAD; bow = lambda x, z: -.62 * x * x / .30 - .10 * z * z / .30; ring = lambda r, y=0.: (lambda a, l=0.: c + A(math.cos(a) * r, y + l + bow(math.cos(a) * r, math.sin(a) * r), math.sin(a) * r))
    at = ring(.098); n = 9
    for i in range(n): a, b = i * 2 * PI / n + .05, (i + 1) * 2 * PI / n - .05; s.loft('brick', [at(q, s.g.uniform(0, .003)) for q in np.linspace(a, b, 7)], AHEAD, (.0290,) * 2, (.0200,) * 2, 'slab', 4, .05, .002, keep=2)
    s.loft('hot', [ring(.098, -.012)(a) for a in np.linspace(0, 2 * PI, 19)], AHEAD, (.0270,) * 2, (.0100,) * 2, 'dia', 14, .0, .0, keep=1, cap=False)
    for r, y, w, k in ((.066, .012, .0075, 2), (.130, .006, .0085, 1)): s.loft('brass', [ring(r, y)(a) for a in np.linspace(0, 2 * PI, 25)], AHEAD, (w,) * 2, (w * 1.15,) * 2, 'dia', 18, .0, .0, keep=k, cap=False)
    s.shard('hot', c + A(0, -.030, 0), AHEAD, (0, 0, 1), .0520, .0520, .066, CHUNK, 6, 2, 0, .06); s.shard('coal', c + A(0, -.010, 0), AHEAD, (0, 0, 1), .0260, .0260, .052, CHUNK, 6, 1, 0, .08)
    for x in (-.030, 0, .030): z = math.sqrt(.066 ** 2 - x * x); s.cord('brass', [c + A(x, .014 + .020 * math.cos(q), z * math.sin(q)) for q in np.linspace(-PI / 2, PI / 2, 6)], (.0052, .0052), 5, 8, keep=0)
    for sx, sz, r1 in ((1, 1, .235), (-1, 1, .235), (1, -1, .215), (-1, -1, .215)):          # straps to the shoulders and the hips, with a brick and a fire on each
        d = U(A(sx * 1., 0, sz * .92)); P = [c + d * r + A(0, bow(d[0] * r, d[2] * r) + .004, 0) for r in np.linspace(.122, r1, 6)]; s.loft('brass', P, AHEAD, (.0165, .0140), (.0070, .0060), 'slab', 7, .02, .001, keep=1); q = P[3]; s.loft('brick', [q - d * .026 + A(0, .009, 0), q + A(0, .013, 0), q + d * .026 + A(0, .007, 0)], AHEAD, (.0200,) * 2, (.0110,) * 2, 'slab', 3, .05, .001, keep=1)
        if sz > 0: crystal(s, 'ember', P[4], A(sx * .75, .35, .9), AHEAD, .085, True, 1)
    for i in range(5): a = PI * (.18 + .16 * i); crystal(s, 'ember', ring(.118, .004)(a), A(math.cos(a), .55, math.sin(a)), AHEAD, .058 if i % 2 else .078, i % 2 == 0, 1)


def hob_back(s):
    """the kiln itself on his back: a bowed wall of bricks with fire in every joint, the furnace mouth low between the shoulder blades (below
    the dreadlocks), and a short chimney behind each shoulder that burns at ear height. The middle above the neck stays free."""
    BEHIND = A(0, -1, 0); s.way = BEHIND; bow = lambda x: -.050 + .85 * x * x; half = lambda z: .168 + .20 * min(z, 0) - 1.6 * max(z - .02, 0) ** 2; mouth = .072
    for j, z in enumerate((-.004, -.066, -.128, -.190, -.248)):
        h = half(z); at = lambda x, l=0., z=z: A(x, bow(x) - l, z); runs = ((-h, -mouth - .012), (mouth + .012, h)) if j in (1, 2) else ((-h, h),)
        s.loft('hot', [at(x, -.014) for x in np.linspace(-h + .006, h - .006, 7)], BEHIND, (.0330,) * 2, (.0080,) * 2, 'dia', 6, .02, .001, keep=1)
        for a, b in runs: n = max(1, int(round((b - a) / .078))); bricks(s, at, a, b, n, .0238, .0175, .0065, .5 * (j % 2) if len(runs) == 1 and n > 1 else 0., 2)
    c = A(0, bow(0) + .012, -.097)                                                      # the mouth: a burning heart, coal, an arch and two bars of brass
    s.shard('hot', c + A(0, .016, 0), BEHIND, (0, 0, 1), mouth * .98, .072, .050, CHUNK, 6, 2, 0, .06); s.shard('coal', c + A(0, -.006, -.022), BEHIND, (0, 0, 1), .036, .030, .046, CHUNK, 6, 1, 0, .08)
    arch = [c + A(mouth * 1.08, -.030, -.066)] + [c + A(mouth * 1.08 * math.cos(q), -.030, .066 * math.sin(q)) for q in np.linspace(0, PI, 9)] + [c + A(-mouth * 1.08, -.030, -.066)]
    s.loft('brass', arch, BEHIND, (.0100,) * 2, (.0095,) * 2, 'dia', 13, .0, .0, keep=1)
    for x in (-.036, 0, .036): s.cord('brass', [c + A(x, -.026 - .012 * math.cos(q), .064 * math.sqrt(1 - (x / .080) ** 2) * math.sin(q)) for q in np.linspace(-PI / 2, PI / 2, 5)], (.0058, .0058), 5, 6, keep=0)
    for sx in (-1, 1):
        a, b = A(sx * .150, -.092, -.050), A(sx * .214, -.118, .292); d = U(b - a); out = lambda p, a=a, d=d: (p - a) - d * ((p - a) @ d); ring = lambda f, r, a=a, b=b, d=d, sx=sx: [a + (b - a) * f + (U(np.cross(d, BEHIND)) * math.cos(q) + np.cross(d, U(np.cross(d, BEHIND))) * math.sin(q)) * r for q in np.linspace(0, 2 * PI, 9)]
        s.loft('hot', [a + (b - a) * .03, b + d * .012], BEHIND, (.0480, .0440), (.0480, .0440), 'hex', 3, .0, .0, keep=2)                 # the fire inside shows in the joints
        for i, (f0, f1) in enumerate(((0., .285), (.345, .625), (.685, .97))): r = .0590 - .0030 * i; s.loft('brick', [a + (b - a) * f0, a + (b - a) * f1], BEHIND, (r, r * .97), (r, r * .97), 'hex', 3, .035, .002, keep=2)
        s.loft('brass', ring(.93, .0590), out, (.0090,) * 2, (.0080,) * 2, 'dia', 9, .0, .0, keep=1, cap=False); s.loft('brass', ring(.315, .0630), out, (.0075,) * 2, (.0070,) * 2, 'dia', 9, .0, .0, keep=0, cap=False)
        s.shard('hot', b - d * .020, d, BEHIND, .0450, .0450, .085, CHUNK, 6, 2, 0, .06); s.shard('coal', b - d * .010, d + A(0, -.3, 0), BEHIND, .0210, .0210, .050, CHUNK, 5, 0)
        for i, (e, h) in enumerate(((A(sx * .10, -.05, 1), .185), (A(sx * .62, -.20, 1), .130), (A(-sx * .30, -.45, 1), .105))): crystal(s, 'ember', b + U(e * A(1, 1, 0)) * .020, e, BEHIND, h, i == 0, 2 if i == 0 else 1)
        for i, (z, e, h) in enumerate(((-.030, A(sx * .95, -.62, .42), .170), (-.105, A(sx * 1., -.62, -.05), .215), (-.200, A(sx * .90, -.60, -.60), .175))):        # the fan: out, back and down, clear of the arms
            p = A(sx * (half(z) - .012), bow(half(z)) - .010, z); crystal(s, 'ember', p, e, BEHIND, h, i in (1, 2), 2 if i == 1 else 1); s.shard('coal', p, e + A(0, 0, .5), BEHIND, .0170, .0150, .040, CHUNK, 5, 0)


def hob_arm(s):
    s.way = away
    for j in range(3):
        x = .052 + .066 * j; out = .006 + .002 * j; a0, a1 = -.55, PI + .55; at = lambda a, l=0., x=x, out=out: surf(x, a, out + l)[0]; s.loft('hot', [at(a, -.011) for a in np.linspace(a0, a1, 12)], away, (.0325,) * 2, (.0080,) * 2, 'dia', 10, .02, .001, keep=1); bricks(s, at, a0, a1, 4 + j % 2, .0270, .0135, .055, .5 * (j % 2))
        for i, a in enumerate((PI * .5, PI * .82)): p, q = surf(x - .018, a + .10 * (j % 2), out + .008); crystal(s, 'ember', p, q + A(-.85, 0, 0), q, (.090 - .014 * j) * (1 if i else .8), True, 1)
    for j in range(4): y = .019 + .066 * j; s.loft('brass', [surf(y, a, .011)[0] for a in np.linspace(0, 2 * PI, 19)], away, (.0078,) * 2, (.0070,) * 2, 'dia', 10, .0, .0, keep=2 if j in (0, 3) else 1, cap=False); [s.prism('brass', surf(y, a, .012)[0], surf(y, a, .026)[0], .0075, 6, (.1, .25), 0) for a in (-.45, PI / 2, PI + .45)]


# ---------------------------------------------------------------- Skein

RING_C = A(0, -.085, .070); RING_R = .285


def skein_ring(s):
    """the ring of storm crystal itself, 60 cm, wound with copper; it turns, so its pivot is its middle"""
    g = s.g; c = A(0, 0, 0); R = RING_R; at = lambda a, r=R, y=0.: c + A(math.sin(a) * r, y - .05 * math.cos(a) * r / R, math.cos(a) * r); n = 10
    for i in range(n):
        a, b = (i + .09) * 2 * PI / n, (i + .91) * 2 * PI / n; P = [at(q) for q in np.linspace(a, b, 7)]; s.loft('storm', P, AHEAD, (.0090, .0340, .0390, .0340, .0090), (.0090, .0310, .0350, .0310, .0090), 'hex', 6, .07, .004, keep=2); m = (a + b) / 2
        if i % 2 == 0: H = 3 * 2 * PI; s.cord('copper', [at(a + (b - a) * (.20 + .60 * f), R + math.cos(f * H) * .0445, math.sin(f * H) * .0420) for f in np.linspace(0, 1, 28)], (.0062, .0062), 4, 26, keep=1)
        else: s.shard('storm', at(m, R + .016), A(math.sin(m), -.30, math.cos(m)), AHEAD, .0190, .0160, .150 if math.cos(m) > .2 else .095, PRISM, 6, 1); s.shard('storm', at(m + .10, R + .012), A(math.sin(m + .35), -.55, math.cos(m + .35)), AHEAD, .0120, .0100, .085, PRISM, 6, 0)
        e = at((i + 1) * 2 * PI / n); q = U(np.cross(AHEAD, e - c)); s.prism('spark', e - q * .030, e + q * .030, .0110, 4, (.45, .45), 1)


def skein_coil(s):
    """the copper hub on his back and its three arms that carry the ring"""
    g = s.g; c = RING_C; R = RING_R; at = lambda a, r=R, y=0.: c + A(math.sin(a) * r, y - .05 * math.cos(a) * r / R, math.cos(a) * r); n = 0
    for i in range(n):
        a, b = (i + .11) * 2 * PI / n, (i + .89) * 2 * PI / n; P = [at(q) for q in np.linspace(a, b, 7)]; s.loft('storm', P, AHEAD, (.0070, .0240, .0270, .0240, .0070), (.0070, .0230, .0255, .0230, .0070), 'hex', 6, .07, .004, keep=2); m = (a + b) / 2
        if i % 2 == 0: H = 3 * 2 * PI; s.cord('copper', [at(a + (b - a) * (.20 + .60 * f), R + math.cos(f * H) * .0325, math.sin(f * H) * .0320) for f in np.linspace(0, 1, 28)], (.0052, .0052), 4, 26, keep=1)
        else: s.shard('storm', at(m, R + .012), A(math.sin(m), -.30, math.cos(m)), AHEAD, .0150, .0130, .120 if math.cos(m) > .2 else .075, PRISM, 6, 1); s.shard('storm', at(m + .10, R + .010), A(math.sin(m + .35), -.55, math.cos(m + .35)), AHEAD, .0100, .0090, .070, PRISM, 6, 0)
        e = at((i + 1) * 2 * PI / n); q = U(np.cross(AHEAD, e - c)); s.prism('spark', e - q * .024, e + q * .024, .0085, 4, (.45, .45), 1)
    for a in (PI, .95, -.95): s.cord('copper', [A(math.sin(a) * .030, -.010, math.cos(a) * .030), A(math.sin(a) * .120, -.050, .030 + math.cos(a) * .110), at(a, R - .100, .010), at(a, R - .052)], (.0110, .0095, .0085, .0100), 6, 9, keep=1); p = at(a, R - .050); s.prism('copper', p - AHEAD * .022, p + AHEAD * .022, .0150, 6, (.2, .2), 1)
    s.prism('copper', A(0, .020, 0), A(0, -.034, 0), .0450, 8, (.10, .22), 2); s.shard('storm', A(0, -.020, 0), A(0, -1, .10), (0, 0, 1), .0260, .0260, .078, PRISM, 6, 2); [s.shard('storm', A(math.cos(w) * .024, -.016, math.sin(w) * .024), A(math.cos(w) * .9, -.8, math.sin(w) * .9), (0, 0, 1), .0110, .0100, .062, PRISM, 6, 1 if i % 2 else 0) for i, w in enumerate(np.arange(6) * PI / 3)]


def fin(s, p, d, back, up, h, w, keep=1):
    """a swept fin of storm crystal"""
    d = U(d); back = np.asarray(back, float); s.loft('storm', [p - d * .012, p + d * h * .38 + back * h * .10, p + d * h * .74 + back * h * .42, p + d * h * .92 + back * h * .92], up, (w * .8, w, w * .66, .0005), (w * .42, w * .46, w * .30, .0004), 'blade', 8, .07, .004, keep=keep); s.cord('spark', [p + d * h * .05, p + d * h * .38 + back * h * .10, p + d * h * .74 + back * h * .42, p + d * h * .90 + back * h * .86], (.0030, .0036, .0008), 4, 9, keep=0)


def skein_shoulder(s):
    for i, (x, a, h) in enumerate(((-.022, .42, .215), (.004, .60, .270), (.034, .76, .230), (.066, .90, .180), (.030, .46, .150), (.074, .62, .130))): p, q = sleeve(x, PI * a, -.004); t = np.cross(q, (1, 0, 0)); fin(s, p, q + A(-.55, 0, 0), A(-.45, -.80, 0) + q * .1, t, h, .0310 * (h / .22) ** .5, 2 if i < 3 else 1)
    for x in (.052, .106): s.loft('copper', [sleeve(x, a, .010)[0] for a in np.linspace(-.35, PI + .55, 14)], away, (.0095,) * 2, (.0065,) * 2, 'dia', 12, .0, .0, keep=1); [s.prism('copper', sleeve(x, a, .008)[0], sleeve(x, a, .026)[0], .0080, 6, (.1, .25), 0) for a in (-.25, PI + .45)]
    for i in range(10): w = i * 2 * PI / 10; x, a = .020 + .062 * math.cos(w), PI * .56 + .080 * math.sin(w) / .080; p, q = sleeve(x, a, -.004); s.shard('storm' if i % 4 else 'spark', p, q * .8 + A(math.cos(w) * .8 - .2, 0, 0) + np.cross(q, (1, 0, 0)) * math.sin(w) * -.8, q, .0085, .0080, .055 * s.g.uniform(.8, 1.3), PRISM, 6 if i % 2 else 5, 1 if i % 2 else 0)


def skein_arm(s):
    n = 46; T = 3.5 * 2 * PI; s.cord('copper', [surf(.030 + .185 * f, -.6 + f * T, .007)[0] for f in np.linspace(0, 1, n)], (.0062, .0062), 5, 42, keep=1)
    for x in (.024, .222): s.loft('copper', [surf(x, a, .008)[0] for a in np.linspace(0, 2 * PI, 17)], away, (.0095,) * 2, (.0070,) * 2, 'dia', 12, .0, .0, keep=2, cap=False)
    for i in range(5): x = .200 - .040 * i; p, q = surf(x, PI * (.60 + .045 * i), .000); fin(s, p, q + A(-.45, 0, 0), A(-.85, -.18, 0), np.cross(q, (1, 0, 0)), .095 + .022 * i, .0200 + .0018 * i, 2 if i % 2 == 0 else 1)
    for i in range(9): f = (i + .5) / 9; x = .040 + .170 * f; a = -.6 + (f * 3.5 % 1) * 2 * PI + .8; p, q = surf(x, a, -.002); s.shard('storm' if i % 3 else 'spark', p, q + A(-.6, 0, 0), q, .0075, .0070, .046, PRISM, 6 if i % 3 else 4, 1 if i % 2 else 0)


# ---------------------------------------------------------------- tables: pivot of the arm pieces, the bone and place of all of them

PIVOT = {'bond_glint_shoulder': A(.002, 0, .050), 'bond_hob_shoulder': A(.020, 0, .030), 'bond_hob_arm': A(.120, 0, .020), 'bond_skein_shoulder': A(.020, 0, .040), 'bond_skein_arm': A(.120, 0, .020)}
PARTS = {'bond_glint_wing': glint_wing, 'bond_glint_shoulder': glint_shoulder, 'bond_glint_crest': glint_crest, 'bond_hob_shoulder': hob_shoulder, 'bond_hob_chest': hob_chest, 'bond_hob_back': hob_back, 'bond_hob_arm': hob_arm,
         'bond_skein_coil': skein_coil, 'bond_skein_ring': skein_ring, 'bond_skein_shoulder': skein_shoulder, 'bond_skein_arm': skein_arm}
GROUPS = {'glint': 'bond_glint_', 'hob': 'bond_hob_', 'skein': 'bond_skein_'}
# bone (0 upper arm, 1 forearm, 3 chest), place from the bone (x right, y ahead, z up; None: from the pivot), on both sides
HANG = {'bond_glint_wing': (3, (.065, -.125, .130), True), 'bond_glint_shoulder': (0, None, True), 'bond_glint_crest': (3, (0, -.100, .215), False), 'bond_hob_shoulder': (0, None, True), 'bond_hob_chest': (3, (0, .165, .065), False), 'bond_hob_back': (3, (0, -.130, .100), False), 'bond_hob_arm': (1, None, True),
        'bond_skein_coil': (3, (0, -.115, .110), False), 'bond_skein_ring': (3, (0, -.200, .180), False), 'bond_skein_shoulder': (0, None, True), 'bond_skein_arm': (1, None, True)}
