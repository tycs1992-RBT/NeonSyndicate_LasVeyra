"""The Proving Ring outside Hearthspire: floor, rim, standing stones, braziers, banners, the stand of the twelve forms, the
keeper's lectern, four crystal gates and the landmark crystal. Run inside Blender:
  blender -b --factory-startup -t 4 -P ring_place.py -- <Resources/Look/Kit> <picture folder or -> [+nobake] [+round=N]
Parts are written in the ring's own space (x east, y north, z up, metres, centre of the floor at 0). The numbers at the top
mirror Gameplay/Ring/RingLayout.cs: change both together. Gates are written at a quarter of their size and the landmark at a
ninth, so the light in the heart of the crystal shader fits them (RingPlace scales them back)."""
import bpy, sys, os, math, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import kitlib
from kitlib import fbm

# ---------------------------------------------------------------- layout (mirror of RingLayout.cs)
R = 11.0                    # the fighting floor
TOP = 0.07                  # the floor stands this far above the ground
RIM0, RIM1 = 11.75, 12.30   # the low rim
ARC = ((16., 36.), (54., 74.))   # rim arcs inside each quarter, degrees from the quarter's first way
GATE_R, GATE_HALF = 12.0, 1.55
FAMILY = ('ember', 'storm', 'void', 'glass')
GATE_AT = (45., 135., 225., 315.)   # north east, north west, south west, south east
GATE_TALL = (5.2, 5.4, 4.6, 5.0)
STONE_R, STONE_OFF = 12.05, 15.2
BRAZIER = ((64.5, 0), (115.5, 1), (244.5, 2), (295.5, 3))
BANNER = ((25.5, 0), (154.5, 1), (205.5, 2), (334.5, 3))
STAND_R, STAND_A0, STAND_A1 = 14.3, 231., 257.
KEEPER = (4.3, -13.3); KEEPER_YAW = 205.
LECTERN = (KEEPER[0] + .8 * math.sin(math.radians(KEEPER_YAW)), KEEPER[1] + .8 * math.cos(math.radians(KEEPER_YAW)))
MARK_A, MARK_R, MARK_TALL = 112., 15.0, 9.0
GATE_SCALE, MARK_SCALE = 4.0, 9.0


def pol(r, a, z=0.):
    a = math.radians(a); return np.array([r * math.cos(a), r * math.sin(a), z])
def frame(c, ang):
    """a warp that turns a piece by ang degrees about z and moves it to c"""
    a = math.radians(ang); ca, sa = math.cos(a), math.sin(a); c = np.array([c[0], c[1], c[2] if len(c) > 2 else 0.])
    return lambda V: np.stack([c[0] + V[:, 0] * ca - V[:, 1] * sa, c[1] + V[:, 0] * sa + V[:, 1] * ca, c[2] + V[:, 2]], 1)
def bend(V):
    """x is degrees round the ring, y the distance from the centre"""
    a = np.radians(V[:, 0]); return np.stack([V[:, 1] * np.cos(a), V[:, 1] * np.sin(a), V[:, 2]], 1)
def axes(d):
    d = np.array(d, float); d /= np.linalg.norm(d); u = np.cross(d, [0, 1, 0] if abs(d[1]) < .9 else [1, 0, 0]); u /= np.linalg.norm(u); return u, np.cross(d, u), d
def family_at(a):
    return int(((a % 360.) // 90.))


def shard(k, p, d, r, h, slot, sides=6, tip=.28, foot=.8, rnd=None, lean=0.):
    """a crystal point: flat sides, a flat pointed tip. The spare channel runs from .75 at the foot to 1 at the tip."""
    u, w, d = axes(d); rnd = k.rng.random() if rnd is None else rnd; a = np.arange(sides) * 2 * math.pi / sides + rnd * 6
    rr = r * (1 + .18 * np.sin(a * 2.3 + rnd * 9)); C = (np.cos(a) * rr)[:, None] * u + (np.sin(a) * rr)[:, None] * w; p = np.array(p, float)
    A = p + C * foot; B = p + C + d * h * (1 - tip); T = p + d * h + (u * math.cos(rnd * 20) + w * math.sin(rnd * 20)) * r * lean; V = []; F = []; W = []
    for i in range(sides):
        j = (i + 1) % sides; n = len(V); V += [A[i], A[j], B[j], B[i], B[i], B[j], T]; F += [(n, n + 1, n + 2), (n, n + 2, n + 3), (n + 4, n + 5, n + 6)]; m = .75 + .25 * (1 - tip); W += [.75, .75, m, m, m, m, 1.]
    k.add(np.array(V), F, rnd, False, slot, free=np.array(W))


def face_up(V, F):
    """the game draws one side only: every flat piece has to look up"""
    V = np.asarray(V, float); return [tuple(f) if np.cross(V[f[1]] - V[f[0]], V[f[2]] - V[f[0]])[2] >= 0 else tuple(f)[::-1] for f in F]
def flat(k, pts, slot, z, rnd=.5):
    """a flat inlaid shape from a convex outline of (radius, degrees)"""
    V = [pol(r, a, z) for r, a in pts]; n = len(V); k.add(V, face_up(V, [(0, i, i + 1) for i in range(1, n - 1)]), rnd, False, slot, nrm=np.tile([0, 0, 1.], (n, 1)), occ=np.ones(n))
def band(k, r0, r1, a0, a1, slot, z, step=3., rnd=.5):
    n = max(1, int(math.ceil(abs(a1 - a0) / step))); A = np.linspace(a0, a1, n + 1); V = [pol(r0, a, z) for a in A] + [pol(r1, a, z) for a in A]
    F = [(i, i + 1, n + 2 + i, n + 1 + i) for i in range(n)] if a1 > a0 else [(i + 1, i, n + 1 + i, n + 2 + i) for i in range(n)]
    k.add(V, face_up(V, F), rnd, False, slot, nrm=np.tile([0, 0, 1.], (len(V), 1)), occ=np.ones(len(V)))
def stroke(k, pts, width, slot, z, rnd=.5):
    """a line of even width through points of (radius, degrees)"""
    P = np.array([pol(r, a, z) for r, a in pts]); T = np.gradient(P, axis=0); T /= np.linalg.norm(T, axis=1, keepdims=True); N = np.stack([-T[:, 1], T[:, 0], T[:, 2] * 0], 1) * width * .5
    V = np.concatenate([P - N, P + N]); n = len(P); F = [(i, i + 1, n + i + 1, n + i) for i in range(n - 1)]
    k.add(V, F + [f[::-1] for f in F], rnd, False, slot, nrm=np.tile([0, 0, 1.], (len(V), 1)), occ=np.ones(len(V)))


# ---------------------------------------------------------------- the light: inlay, signs, small fires
def motif(k, q, c, r0, r1, slot, z):
    """the sign of a family, drawn outwards from r0 to r1 around the angle c"""
    m = (r0 + r1) / 2; w = math.degrees(.36 / m)
    if q == 0:    # ember: a flame of three tongues
        flat(k, [(r0, c - w), (r0, c + w), (r1, c + w * .25)], slot, z); flat(k, [(r0, c - w * 2.1), (r0, c - w * 1.05), (m + .25, c - w * 1.75)], slot, z); flat(k, [(r0, c + w * 1.05), (r0, c + w * 2.1), (m + .05, c + w * 1.85)], slot, z)
    elif q == 1:  # storm: a forked bolt
        stroke(k, [(r0, c - w * .9), (r0 + (r1 - r0) * .36, c + w * .7), (r0 + (r1 - r0) * .58, c - w * .5), (r1, c + w * .55)], .15, slot, z)
        stroke(k, [(r0 + (r1 - r0) * .36, c + w * .7), (r0 + (r1 - r0) * .62, c + w * 1.9), (r0 + (r1 - r0) * .86, c + w * 1.5)], .10, slot, z)
    elif q == 2:  # void: a closing moon round a dark eye
        band(k, m + .22, m + .42, c - w * 2.4, c + w * 2.4, slot, z, 2.); band(k, m - .42, m - .28, c - w * 1.5, c + w * 1.5, slot, z, 2.); flat(k, [(m - .12, c), (m + .02, c + w * .45), (m + .16, c), (m + .02, c - w * .45)], slot, z)
        flat(k, [(m + .62, c - w * .3), (m + .62, c + w * .3), (r1, c)], slot, z); flat(k, [(r0, c), (m - .62, c + w * .3), (m - .62, c - w * .3)], slot, z)
    else:         # glass: a cut stone with two splinters
        flat(k, [(r0, c), (m, c + w), (r1, c), (m, c - w)], slot, z); flat(k, [(r0 + .2, c + w * 1.5), (m - .1, c + w * 1.95), (m + .55, c + w * 1.5), (m - .1, c + w * 1.05)], slot, z); flat(k, [(r0 + .2, c - w * 1.5), (m - .1, c - w * 1.05), (m + .55, c - w * 1.5), (m - .1, c - w * 1.95)], slot, z)


def banner_sign(k, q, fr, slot):
    """the sign of a family on both faces of a banner (fr turns cloth space, x across, z up, into the ring)"""
    def tri(pts, y):
        V = fr(np.array([(x, y, z) for x, z in pts])); k.add(V, [(0, i, i + 1) for i in range(1, len(pts) - 1)] + [(0, i + 1, i) for i in range(1, len(pts) - 1)], .5, False, slot, occ=np.ones(len(pts)))
    for y in (-.035, .035):
        if q == 0: tri([(-.20, -.30), (.20, -.30), (.05, .42)], y); tri([(-.30, -.30), (-.22, -.30), (-.27, .10)], y); tri([(.22, -.30), (.30, -.30), (.29, .02)], y)
        elif q == 1: tri([(-.20, .42), (.04, .42), (-.02, .04), (-.24, .00)], y); tri([(-.02, .04), (.22, .08), (-.10, -.42), (-.24, .00)], y)
        elif q == 2:
            A = np.linspace(0, 2 * math.pi, 13)
            for i in range(12): tri([(.30 * math.cos(A[i]), .30 * math.sin(A[i])), (.30 * math.cos(A[i + 1]), .30 * math.sin(A[i + 1])), (.07 + .17 * math.cos(A[i + 1]), .17 * math.sin(A[i + 1])), (.07 + .17 * math.cos(A[i]), .17 * math.sin(A[i]))], y)
        else: tri([(0, -.42), (.22, 0), (0, .42), (-.22, 0)], y)


def light(k):
    z = TOP + .012
    for q in range(4):
        c = GATE_AT[q]; s = 'in_' + FAMILY[q]; a0, a1 = c - 43.2, c + 43.2
        band(k, 10.40, 10.60, a0, a1, s, z); band(k, 10.16, 10.22, a0, a1, s, z); band(k, 6.62, 6.74, a0, a1, s, z); band(k, 3.30, 3.40, a0, a1, s, z)
        for i in range(5): motif(k, q, c - 34 + 17 * i, 7.7, 9.5, s, z)
        for i in range(3): motif(k, q, c - 27 + 27 * i, 4.2, 5.9, s, z)
        # the point of the seal and the threshold of the gate
        flat(k, [(.42, c - 38), (.42, c + 38), (.95, c + 20), (1.78, c), (.95, c - 20)], s, z)
        band(k, 10.80, 10.97, c - 7.5, c + 7.5, s, z)
        # small fires on the standing stones of this quarter
        for a in (c - 45 + STONE_OFF, c + 45 - STONE_OFF):
            b = pol(STONE_R, a, 2.52)
            for i in range(3): shard(k, b + [.07 * math.cos(i * 2.1), .07 * math.sin(i * 2.1), -.06], (.25 * math.cos(i * 2.1 + a), .25 * math.sin(i * 2.1 + a), 1), .055 - .01 * i, .42 - .09 * i, s, 5)
            e = pol(1, a)   # studs of crystal set into the stone, towards the floor and away from it
            for sg in (-1, 1):
                for i in range(3): shard(k, pol(STONE_R, a, .78 + .34 * i) + sg * e * .14, sg * e, .075 - .012 * i, .235 - .012 * i, s, 4, tip=.5, foot=1.)
    for a, q in BRAZIER:
        b = pol((RIM0 + RIM1) / 2, a, 1.30); s = 'in_' + FAMILY[q]
        for i in range(6):
            t = i * 1.047 + q; e = .14 if i else 0.
            shard(k, b + [e * math.cos(t), e * math.sin(t), -.08], (.35 * math.cos(t) * (i > 0), .35 * math.sin(t) * (i > 0), 1), .085 if i == 0 else .06, .85 if i == 0 else .38 + .08 * (i % 3), s, 5, tip=.45)
    for a, q in BANNER:
        banner_sign(k, q, frame(pol(RIM1 + .25, a, 3.05), a + 90), 'in_' + FAMILY[q])
    # the seal: the ring round the middle, the heart, and the four ways
    band(k, 2.02, 2.14, 0, 360, 'seal', z, 6.); flat(k, [(.30, i * 45.) for i in range(8)], 'seal', z)
    for a in (0, 90, 180, 270):
        stroke(k, [(2.14, a), (6.5, a), (10.62, a)], .07, 'seal', z)
        flat(k, [(10.62, a - .9), (10.62, a + .9), (10.98, a)], 'seal', z)
    # the glowing slate on the lectern, tilted towards the keeper
    fr = frame((LECTERN[0], LECTERN[1], 1.03), 90 - KEEPER_YAW)
    V = fr(np.array([(-.19, -.25, .13), (-.19, .25, .13), (.19, .25, -.02), (.19, -.25, -.02)])); k.add(V, [(0, 1, 2, 3)], .5, False, 'seal', occ=np.ones(4))


# ---------------------------------------------------------------- stone
def works(k):
    g = k.rng
    # the floor: one polished disc with a sloping kerb, so nothing on the ways is a step
    rings = (0., 2.6, 5.4, 8.2, R); seg = 72; A = np.arange(seg) * 360. / seg
    V = [pol(r, a, TOP) for r in rings[1:] for a in A] + [np.array([0, 0, TOP])]; F = [(i * seg + j, i * seg + (j + 1) % seg, (i + 1) * seg + (j + 1) % seg, (i + 1) * seg + j) for i in range(len(rings) - 2) for j in range(seg)]
    k.add(V, face_up(V, F), .5, True, 'floor', nrm=np.tile([0, 0, 1.], (len(V), 1)), occ=np.ones(len(V))); k.add(V, face_up(V, [(len(V) - 1, j, (j + 1) % seg) for j in range(seg)]), .5, True, 'floor', nrm=np.tile([0, 0, 1.], (len(V), 1)), occ=np.ones(len(V)))
    V = [pol(R, a, TOP) for a in A] + [pol(R + .32, a, TOP - .015) for a in A] + [pol(R + .62, a, -.14) for a in A]
    k.add(V, face_up(V, [(i * seg + j, i * seg + (j + 1) % seg, (i + 1) * seg + (j + 1) % seg, (i + 1) * seg + j) for i in range(2) for j in range(seg)]), .4, True, 'stone', occ=np.full(len(V), .9))
    for q in range(4):
        way = q * 90.
        for a0, a1 in ARC:
            a0 += way; a1 += way; n = 4; E = np.linspace(a0, a1, n + 1)
            for i in range(n): k.block((E[i] + .12, RIM0, -.15), (E[i + 1] - .12, RIM1, .34), cell=.55, r=.035, warp=bend, faces='xXyYZ', chip=.8)
            E = np.linspace(a0 - .5, a1 + .5, 4)
            for i in range(3): k.block((E[i] + .1, RIM0 - .06, .34), (E[i + 1] - .1, RIM1 + .06, .52), cell=.6, r=.04, warp=bend, faces='xXyYzZ', chip=.6)
            Aa = np.linspace(a0 + .4, a1 - .4, 9); S = [pol(RIM0 - .072, a, .395) for a in Aa] + [pol(RIM0 - .072, a, .465) for a in Aa]
            k.add(S, [(i + 1, i, 9 + i, 10 + i) for i in range(8)], .5, False, 'gild')
        # the standing stones beside the ways
        for a in (way + STONE_OFF, way + 90 - STONE_OFF):
            c = pol(STONE_R, a); t = g.uniform(-.06, .06, 2)
            prof = [(.42, -.15), (.42, .15), (.34, .21), (.31, 1.3), (.26, 2.36), (.11, 2.52)]
            k.lathe(c[0], c[1], prof, 8, sq=.82, rot=math.radians(a) + math.pi / 8, amt=.012, smooth=False)
            k.lathe(c[0], c[1], [(.315, 1.78), (.325, 1.80), (.325, 1.88), (.30, 1.90)], 8, sq=.82, rot=math.radians(a) + math.pi / 8, slot='gild', amt=0, smooth=False)
    # gate piers: carved stone the crystal has grown over
    for q in range(4):
        for side in (-1, 1):
            fr = frame(pol(GATE_R, GATE_AT[q]) + side * GATE_HALF * np.array([-math.sin(math.radians(GATE_AT[q])), math.cos(math.radians(GATE_AT[q])), 0]), GATE_AT[q])
            k.block((-.50, -.50, -.15), (.50, .50, .26), cell=.5, r=.04, warp=fr, faces='xXyYZ'); k.block((-.36, -.36, .26), (.36, .36, 1.42), cell=.5, r=.035, warp=fr, faces='xXyY', chip=1.2)
            k.block((-.44, -.44, 1.42), (.44, .44, 1.60), cell=.5, r=.04, warp=fr, faces='xXyYzZ'); k.block((-.375, -.375, 1.10), (.375, .375, 1.18), cell=.6, r=.01, warp=fr, faces='xXyY', slot='gild', amt=0, chip=0)
            for i in range(4):
                a = g.uniform(0, 6.3); V, F = rock(g, .20 + .10 * g.random()); k.add(fr(V * [1, 1, .8] + [.30 * math.cos(a), .30 * math.sin(a) + side * 0., 1.62]), F, .3, True, 'rock')
            for i in range(3):
                a = g.uniform(0, 6.3); V, F = rock(g, .26 + .12 * g.random()); k.add(fr(V * [1, 1, .6] + [side * .52 + .2 * math.cos(a), .25 * math.sin(a), .02]), F, .3, True, 'rock')
    # braziers on the rim
    for a, q in BRAZIER:
        c = pol((RIM0 + RIM1) / 2, a)
        k.lathe(c[0], c[1], [(.30, .50), (.30, .58), (.17, .66), (.13, .92), (.19, 1.00), (.21, 1.05)], 8, amt=.006)
        k.lathe(c[0], c[1], [(.17, 1.04), (.36, 1.14), (.46, 1.27), (.44, 1.29), (.30, 1.22), (.02, 1.20)], 12, slot='iron', amt=0)
        k.lathe(c[0], c[1], [(.455, 1.235), (.475, 1.25), (.475, 1.285), (.455, 1.295)], 12, slot='gild', amt=0)
    # banners: a pole behind the rim, a bar and a hanging cloth with a forked end
    for a, q in BANNER:
        c = pol(RIM1 + .25, a); fr = frame(c, a + 90)
        k.lathe(c[0], c[1], [(.20, -.1), (.20, .22), (.10, .30), (.055, .42), (.05, 4.42), (.09, 4.46), (.02, 4.62)], 7, slot='iron', amt=0)
        k.tube(fr(np.array([(-.52, 0, 4.30), (.52, 0, 4.30)])), .035, 6, slot='iron')
        X = np.linspace(-.43, .43, 5); Z = np.linspace(4.28, 1.75, 8); V = []
        for zi, zz in enumerate(Z):
            for x in X: V.append((x, .06 * math.sin(zi * .9 + q) * (zi / 7.) + .02 * math.sin(x * 7), zz - (.30 * (1 - abs(x) / .43) if zi == 7 else 0)))
        V = fr(np.array(V)); F = [(i * 5 + j, i * 5 + j + 1, (i + 1) * 5 + j + 1, (i + 1) * 5 + j) for i in range(7) for j in range(4)]
        k.add(V, F, .25 * q + .1, True, 'cloth'); k.add(V, F, .25 * q + .1, True, 'cloth', flip=True)
    # the stand of the twelve forms: a low curved bench, slender posts and a beam the forms hang from
    n = 6; E = np.linspace(STAND_A0, STAND_A1, n + 1)
    for i in range(n): k.block((E[i] + .08, STAND_R - .34, -.15), (E[i + 1] - .08, STAND_R + .34, .42), cell=.6, r=.04, warp=bend, faces='xXyYZ', chip=.8)
    E2 = np.linspace(STAND_A0 - .3, STAND_A1 + .3, 5)
    for i in range(4): k.block((E2[i] + .06, STAND_R - .40, .42), (E2[i + 1] - .06, STAND_R + .40, .55), cell=.7, r=.035, warp=bend, faces='xXyYzZ')
    for a in np.linspace(STAND_A0 + .5, STAND_A1 - .5, 5):
        c = pol(STAND_R + .12, a); k.lathe(c[0], c[1], [(.15, .55), (.15, .66), (.10, .72), (.085, 1.95), (.13, 2.02), (.15, 2.06)], 8, sq=.6, rot=math.radians(a), amt=.004)
    E3 = np.linspace(STAND_A0, STAND_A1, 4)
    for i in range(3): k.block((E3[i] + .04, STAND_R - .05, 2.06), (E3[i + 1] - .04, STAND_R + .29, 2.24), cell=.7, r=.03, warp=bend, faces='xXyYzZ')
    Aa = np.linspace(STAND_A0 + .3, STAND_A1 - .3, 14); S = [pol(STAND_R - .062, a, 2.11) for a in Aa] + [pol(STAND_R - .062, a, 2.19) for a in Aa]; k.add(S, [(i + 1, i, 14 + i, 15 + i) for i in range(13)], .5, False, 'gild')
    for i in range(12):
        a = STAND_A0 + (STAND_A1 - STAND_A0) * (i + .5) / 12; c = pol(STAND_R - .02, a); k.tube([(c[0], c[1], 2.07), (c[0], c[1], 1.84)], .012, 4, slot='iron', cap=False)
    # the keeper's place: a low round dais and the lectern
    kc = ((KEEPER[0] + LECTERN[0]) / 2, (KEEPER[1] + LECTERN[1]) / 2)
    k.lathe(kc[0], kc[1], [(1.42, -.15), (1.42, .05), (1.30, .10), (.02, .10)], 20, amt=.004)
    k.lathe(kc[0], kc[1], [(1.20, .101), (1.26, .104), (1.26, .108), (1.20, .110)], 20, slot='gild', amt=0)
    fr = frame((LECTERN[0], LECTERN[1], .10), 90 - KEEPER_YAW)
    k.block((-.20, -.22, 0), (.20, .22, .14), cell=.5, r=.03, warp=fr, faces='xXyYZ'); k.block((-.12, -.13, .14), (.12, .13, .82), cell=.5, r=.03, warp=fr, faces='xXyY', chip=1.)
    V = np.array([(-.24, -.30, .82), (.24, -.30, .82), (.24, .30, .82), (-.24, .30, .82), (-.24, -.30, 1.04), (.24, -.30, .90), (.24, .30, .90), (-.24, .30, 1.04)]); k.add(fr(V), [(0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], .6, False, 'stone')
    # the broken rock the landmark grows from
    c = pol(MARK_R, MARK_A)
    for i in range(7):
        a = i * .9 + .3; d = .55 + .5 * g.random(); V, F = rock(g, .42 + .3 * g.random()); k.add(V * [1, 1, .62] + [c[0] + d * math.cos(a), c[1] + d * math.sin(a), .05], F, .3, True, 'rock')


def rock(g, s):
    na, nh = 9, 5; off = g.random(3) * 50; th = np.linspace(-.3, math.pi / 2 - .08, nh); a = np.arange(na) * 2 * math.pi / na; A, H = np.meshgrid(a, th)
    D = np.stack([np.cos(A) * np.cos(H), np.sin(A) * np.cos(H), np.sin(H)], 2); r = 1 + .32 * fbm(D.reshape(-1, 3) + off, 1.4, 3).reshape(A.shape)
    V = (D * r[..., None] * s).reshape(-1, 3); F = [(i * na + j, i * na + (j + 1) % na, (i + 1) * na + (j + 1) % na, (i + 1) * na + j) for i in range(nh - 1) for j in range(na)]
    V = np.concatenate([V, [V[-na:].mean(0) + [0, 0, s * .04]]]); F += [((nh - 1) * na + j, (nh - 1) * na + (j + 1) % na, nh * na, nh * na) for j in range(na)]; return V, F


# ---------------------------------------------------------------- the four gates (x across, y away from the centre, z up)
def gate(q):
    H = GATE_TALL[q]
    def fn(k):
        g = k.rng; S = 1 / GATE_SCALE
        def sh(p, d, r, h, **kw): shard(k, np.array(p) * S, d, r * S, h * S, 'crystal', **kw)
        def arch(s, side):   # the line of a pointed arch from the pier (s 0) to the point (s 1)
            return np.array([side * GATE_HALF * (1 - s ** 1.7) * (1 + .10 * math.sin(s * 3.1)), 0, 1.45 + (H - 1.45 - .5) * s ** .82])
        for side in (-1, 1):
            if q == 0:      # ember: jagged tongues, every one leaning up and out like fire
                for i in range(15):
                    s = i / 14.; p = arch(s, side); t = arch(min(1, s + .05), side) - arch(max(0, s - .05), side); t /= np.linalg.norm(t)
                    out = np.array([side * (.9 - 1.1 * s), g.uniform(-.5, .5), .55 + .7 * s]); d = t * .55 + out * .75
                    sh(p + [0, g.uniform(-.22, .22), -.1], d, .26 - .09 * s + .04 * g.random(), (1.7 - .7 * s) * g.uniform(.8, 1.25), sides=5, tip=.55, lean=.3); sh(p + [side * -.05, g.uniform(-.3, .3), -.15], t + [0, g.uniform(-.3, .3), .25], .20 - .06 * s, 1.1 - .3 * s, sides=5, tip=.45)
                    if i % 2 == 0: sh(p + [side * .05, g.uniform(-.2, .2), -.05], [side * g.uniform(.2, 1.2), g.uniform(-.9, .9), g.uniform(.2, .9)], .11, g.uniform(.6, 1.1), sides=4, tip=.6)
                for i in range(7): sh([side * (GATE_HALF + g.uniform(.1, .75)), g.uniform(-.55, .55), g.uniform(0, .3)], [side * g.uniform(.1, .6), g.uniform(-.3, .3), 1], g.uniform(.14, .24), g.uniform(1.0, 2.6), sides=5, tip=.5)
            elif q == 1:    # storm: a slender trunk that forks and forks again
                P = [arch(s, side) for s in np.linspace(0, 1, 9)]
                for i in range(8):
                    d = P[i + 1] - P[i]; L = np.linalg.norm(d); sh(P[i] - d * .12, d, .21 - .015 * i, L * 1.5, sides=6, tip=.22); sh(P[i] - d * .2 + [0, (.16 if i % 2 else -.16), 0], d + [0, (.2 if i % 2 else -.2), .1], .13 - .008 * i, L * 1.3, sides=6, tip=.3)
                    for b in range(2):
                        o = np.array([side * g.uniform(.25, 1.), g.uniform(-.9, .9), g.uniform(.25, 1.)]); l = g.uniform(.55, 1.05) * (1.15 - .06 * i); sh(P[i] + d * .5, o, .085, l, sides=5, tip=.3)
                        e = P[i] + d * .5 + o / np.linalg.norm(o) * l * .62
                        for c in range(2): sh(e, o * .6 + [g.uniform(-.6, .6), g.uniform(-.6, .6), g.uniform(.1, .8)], .05, l * .55, sides=4, tip=.4)
                for i in range(6): sh([side * (GATE_HALF + g.uniform(.1, .7)), g.uniform(-.5, .5), g.uniform(0, .3)], [side * g.uniform(0, .35), g.uniform(-.2, .2), 1], g.uniform(.09, .15), g.uniform(1.0, 2.8), sides=6, tip=.2)
            elif q == 2:    # void: heavy dark slabs that lean together, with pieces hanging loose in the air
                for i, (s, r, l) in enumerate(((0., .40, 2.4), (.30, .33, 2.0), (.56, .27, 1.6), (.80, .20, 1.15))):
                    p = arch(s, side); d = arch(min(1, s + .22), side) - p + [side * .12, 0, .3]; sh(p - d / np.linalg.norm(d) * .25 + [0, g.uniform(-.1, .1), 0], d, r, l, sides=4, tip=.2, foot=.92, rnd=.13 + .01 * i)
                    sh(p + [side * .16, g.uniform(-.3, .3), -.1], d + [side * .5, g.uniform(-.4, .4), 0], r * .55, l * .62, sides=4, tip=.25, foot=.9)
                for i in range(5): sh([side * g.uniform(.2, 1.5), g.uniform(-.3, .3), H - g.uniform(-.5, 1.3)], [g.uniform(-.2, .2), g.uniform(-.2, .2), 1], g.uniform(.07, .12), g.uniform(.35, .7), sides=4, tip=.45, foot=.3)
                for i, (s, r, l) in enumerate(((.12, .24, 1.9), (.45, .2, 1.5), (.7, .16, 1.2))):
                    p = arch(s, side) + [side * .22, (.34 if i % 2 else -.34), 0]; d = arch(min(1, s + .25), side) - arch(s, side) + [side * .25, 0, .45]; sh(p - d / np.linalg.norm(d) * .3, d, r, l, sides=4, tip=.22, foot=.9)
                for i in range(6): sh([side * (GATE_HALF + g.uniform(.0, .8)), g.uniform(-.55, .55), g.uniform(0, .3)], [side * g.uniform(0, .25), g.uniform(-.15, .15), 1], g.uniform(.20, .32), g.uniform(1.0, 2.5), sides=4, tip=.18, foot=.95)
            else:           # glass: clear straight columns in steps, like the pipes of an organ
                for i in range(8):
                    s = i / 7.; x = side * (GATE_HALF + .22 - (GATE_HALF + .10) * s ** 1.25); top = 1.45 + (H - 1.45) * s ** .7
                    if s < .55: sh([x, g.uniform(-.10, .10), 1.35 if abs(x) < GATE_HALF + .3 else 0], [side * -.04, 0, 1], .15 - .03 * s, top - 1.35 + .25, sides=6, tip=.16, foot=1.)
                    else:
                        p = arch((s - .1), side); sh(p - [0, 0, .35], [side * -.16 * (1 - s), g.uniform(-.05, .05), 1], .12 - .03 * s, top - p[2] + .35, sides=6, tip=.2, foot=.55)
                for i in range(5): sh([side * (GATE_HALF + .35 + .16 * i), g.uniform(-.3, .3), 0], [side * .05, 0, 1], .13 - .012 * i, 2.5 - .42 * i + g.uniform(-.15, .15), sides=6, tip=.14, foot=1.)
        # the keystone crystal of every gate
        sh([0, 0, H - (1.25 if q != 2 else .95)], [0, .05, 1], (.17, .11, .24, .15)[q], 1.25 if q != 2 else .95, sides=(5, 6, 4, 6)[q], tip=(.55, .3, .3, .22)[q], foot=.5)
    return fn


def mark(k):
    g = k.rng; S = 1 / MARK_SCALE
    def sh(p, d, r, h, **kw): shard(k, np.array(p) * S, d, r * S, h * S, 'crystal', **kw)
    sh([0, 0, -.2], [.05, .03, 1], .62, MARK_TALL + .2, sides=6, tip=.20, foot=.9, rnd=.21)
    for i in range(12):
        a = i * 2.4 + .4; d = .50 + .09 * (i % 4); h = (6.6, 4.4, 5.4, 3.0, 4.9, 2.2, 3.6, 2.6, 1.8, 3.2, 2.0, 1.5)[i]
        sh([d * math.cos(a), d * math.sin(a), -.2], [(.16 + .03 * i) * math.cos(a), (.16 + .03 * i) * math.sin(a), 1], .40 - .02 * i, h, sides=6, tip=.22, foot=.9)
    for i in range(10):
        a = i * .63; d = 1.15 + .35 * g.random(); sh([d * math.cos(a), d * math.sin(a), -.1], [.7 * math.cos(a), .7 * math.sin(a), 1], .15, g.uniform(.7, 1.7), sides=5, tip=.35)


# ---------------------------------------------------------------- pictures
COL = {'floor': (.045, .05, .06), 'stone': (.50, .48, .44), 'rock': (.16, .15, .15), 'gild': (.75, .50, .16), 'iron': (.09, .09, .10), 'cloth': (.10, .09, .13),
       'in_ember': (1., .27, .05), 'in_storm': (.20, .93, .86), 'in_void': (.56, .22, 1.), 'in_glass': (.70, .90, 1.), 'seal': (1., .86, .55)}
CRYSTAL = {'ember': ((.34, .03, .02), (1., .22, .03)), 'storm': (.36, .80, .80), 'void': (.05, .03, .09), 'glass': (.36, .55, .66)}
HEART = {'ember': (1., .25, .03), 'storm': (.10, .75, .78), 'void': (.45, .12, 1.), 'glass': (.55, .80, 1.), 'mark': (1., .90, .70)}
BODY = {'ember': (.34, .03, .02), 'storm': (.36, .80, .80), 'void': (.05, .03, .09), 'glass': (.36, .55, .66), 'mark': (.62, .72, .80)}


def material(name, col, glow=None, power=0., rough=.6, metal=0., alpha=1.):
    m = bpy.data.materials.new(name); m.use_nodes = True; b = m.node_tree.nodes['Principled BSDF']
    b.inputs['Base Color'].default_value = (*col, 1); b.inputs['Roughness'].default_value = rough; b.inputs['Metallic'].default_value = metal
    if glow is not None: b.inputs['Emission Color'].default_value = (*glow, 1); b.inputs['Emission Strength'].default_value = power
    return m


def put(name, res, mats, loc=(0, 0, 0), turn=0., scale=1.):
    V, T, N, C, sl, names, uv = res[0]; me = bpy.data.meshes.new(name); me.from_pydata(V.tolist(), [], T.tolist()); me.update()
    for n in names: me.materials.append(mats[n])
    me.polygons.foreach_set('material_index', sl.astype(np.int32)); me.normals_split_custom_set(N.reshape(-1, 3).tolist())
    o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); o.location = loc; o.rotation_euler = (0, 0, math.radians(turn)); o.scale = (scale,) * 3; return o


def person(at, col, tall=1.8):
    me = bpy.data.meshes.new('p'); import bmesh; b = bmesh.new(); bmesh.ops.create_cone(b, cap_ends=True, segments=10, radius1=.24, radius2=.17, depth=tall - .25)
    for v in b.verts: v.co.z += (tall - .25) / 2
    bmesh.ops.create_uvsphere(b, u_segments=8, v_segments=6, radius=.13, matrix=__import__('mathutils').Matrix.Translation((0, 0, tall - .12))); b.to_mesh(me); b.free()
    me.materials.append(material('person', col, rough=.8)); o = bpy.data.objects.new('p', me); bpy.context.scene.collection.objects.link(o); o.location = (at[0], at[1], TOP); return o


def foe_spot(i, count):
    gate = (0, 1, 0, 1, 3, 2, 0, 1, 3, 2)[i % 10]; row = (0, 0, 1, 1, 0, 0, 2, 2, 1, 1)[i % 10]; a = math.radians(GATE_AT[gate]); r = 8.3 - 1.6 * row; side = (0., .7, -.7)[row] * (1 if gate % 2 == 0 else -1)
    return (r * math.cos(a) - side * math.sin(a), r * math.sin(a) + side * math.cos(a))


def pictures(parts, folder, tag, mood):
    sc = bpy.context.scene
    for o in list(sc.objects): bpy.data.objects.remove(o)
    lit = {'quiet': .9, 'bout': 3.0}[mood]
    for night in (False, True):
        for o in list(sc.objects): bpy.data.objects.remove(o)
        k = 2.2 if night else 1.
        mats = {n: material(n, c, rough=.22 if n == 'floor' else .35 if n in ('gild', 'iron') else .8, metal=1. if n == 'gild' else 0.) for n, c in COL.items() if not n.startswith('in_') and n != 'seal'}
        for n in ('in_ember', 'in_storm', 'in_void', 'in_glass', 'seal'): mats[n] = material(n, tuple(x * .5 for x in COL[n]), COL[n], lit * k * (.6 if n == 'seal' else 1.) * (2.2 if mood == 'bout' and n == 'in_ember' else .35 if mood == 'bout' else 1.), rough=.25)
        put('works', parts['ring_works'], mats); put('light', parts['ring_light'], mats)
        for q in range(4):
            f = FAMILY[q]; m = {'crystal': material('gate ' + f, BODY[f], HEART[f], (1.3 if night else .7) * (2.5 if mood == 'bout' and q == 0 else 1.), rough=.12)}
            c = pol(GATE_R, GATE_AT[q]); put('gate', parts['ring_gate_' + f], m, c, GATE_AT[q] - 90, GATE_SCALE)
        c = pol(MARK_R, MARK_A); put('mark', parts['ring_mark'], {'crystal': material('mark', BODY['mark'], HEART['mark'], 1.6 if night else .8, rough=.1)}, c, 0, MARK_SCALE)
        # the ground as it is at the spot: pale paving with a few lawns, and people for scale
        me = bpy.data.meshes.new('ground'); me.from_pydata([(-70, -70, 0), (70, -70, 0), (70, 70, 0), (-70, 70, 0)], [], [(0, 1, 2, 3)]); me.materials.append(material('ground', (.42, .40, .35), rough=.9)); sc.collection.objects.link(bpy.data.objects.new('ground', me))
        for x, y, w, h in ((-16, 22, 10, 9), (17, 24, 9, 12), (-22, -8, 12, 10), (20, -12, 10, 9)):
            me = bpy.data.meshes.new('lawn'); me.from_pydata([(x - w / 2, y - h / 2, .01), (x + w / 2, y - h / 2, .01), (x + w / 2, y + h / 2, .01), (x - w / 2, y + h / 2, .01)], [], [(0, 1, 2, 3)]); me.materials.append(material('lawn', (.16, .30, .07), rough=.9)); sc.collection.objects.link(bpy.data.objects.new('lawn', me))
        person((0, -6.5), (.10, .30, .32)); person(KEEPER, (.45, .36, .22))
        for i in range(4): person(foe_spot(i, 4), ((.5, .12, .05), (.08, .4, .42))[i % 2])
        if mood == 'bout':   # the curtain
            A = np.linspace(0, 2 * math.pi, 73); V = [(R * math.cos(a), R * math.sin(a), TOP) for a in A] + [(R * math.cos(a), R * math.sin(a), TOP + 1.2) for a in A]
            me = bpy.data.meshes.new('curtain'); me.from_pydata(V, [], [(i, i + 1, 74 + i, 73 + i) for i in range(72)]); m = bpy.data.materials.new('curtain'); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear()
            o = nt.nodes.new('ShaderNodeOutputMaterial'); ad = nt.nodes.new('ShaderNodeAddShader'); tr = nt.nodes.new('ShaderNodeBsdfTransparent'); em = nt.nodes.new('ShaderNodeEmission'); em.inputs['Color'].default_value = (1., .27, .05, 1); em.inputs['Strength'].default_value = .5 * k
            nt.links.new(tr.outputs[0], ad.inputs[0]); nt.links.new(em.outputs[0], ad.inputs[1]); nt.links.new(ad.outputs[0], o.inputs['Surface']); m.surface_render_method = 'BLENDED'; me.materials.append(m); sc.collection.objects.link(bpy.data.objects.new('curtain', me))
        w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; bg = w.node_tree.nodes['Background']; bg.inputs['Color'].default_value = (.012, .016, .04, 1) if night else (.30, .48, .85, 1); bg.inputs['Strength'].default_value = .6 if night else .8
        sun = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN')); sc.collection.objects.link(sun); sun.data.energy = .12 if night else 4.2; sun.data.color = (.6, .7, 1.) if night else (1., .95, .86); sun.rotation_euler = (math.radians(52), 0, math.radians(-125 if not night else 60)); sun.data.angle = .03
        if night:
            for q in range(4):
                l = bpy.data.objects.new('l', bpy.data.lights.new('l', 'POINT')); sc.collection.objects.link(l); l.location = pol(GATE_R - 1.2, GATE_AT[q], 2.4); l.data.color = HEART[FAMILY[q]]; l.data.energy = 900; l.data.shadow_soft_size = .5
        try: sc.render.engine = 'BLENDER_EEVEE'
        except Exception: sc.render.engine = 'BLENDER_EEVEE_NEXT'
        sc.eevee.taa_render_samples = 24; sc.view_settings.view_transform = 'AgX'; sc.view_settings.look = 'AgX - Medium High Contrast'
        try: sc.eevee.use_raytracing = True
        except Exception: pass
        sc.render.resolution_x = 1600; sc.render.resolution_y = 900; cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.sensor_fit = 'VERTICAL'; cam.data.angle_y = math.radians(60); cam.data.clip_end = 400
        views = {'home': ((5, -23.5, 1.7), (0, 0, .9)), 'start': ((1.1, -10.4, 2.0), (-.2, 2, 1.5)), 'south': ((0, -16.5, 1.7), (0, 0, 1.6)), 'top': ((0, -.5, 34), (0, 0, 0)), 'north': ((-2, 21, 1.7), (0, 0, 1.2)), 'keeper': ((1.2, -17.6, 1.7), (2.5, -12.5, 1.3))}
        todo = [v for v in views if ('+' + v) in sys.argv] or (['home', 'start', 'south', 'top'] if not night else ['home', 'start', 'south'])
        from mathutils import Vector
        for v in todo:
            p, t = views[v]; cam.location = p; cam.rotation_euler = (Vector(t) - Vector(p)).to_track_quat('-Z', 'Y').to_euler()
            sc.render.filepath = os.path.join(folder, 'place_%s_%s_%s%s.png' % (tag, v, 'night' if night else 'day', '' if mood == 'quiet' else '_' + mood)); bpy.ops.render.render(write_still=True); print('PICTURE', sc.render.filepath, flush=True)


if __name__ == '__main__':
    a = sys.argv[sys.argv.index('--') + 1:]; out, pv = a[0], a[1]; fast = '+fast' in a
    s = 8 if fast else 18; parts = {}
    parts['ring_works'] = kitlib.make('ring_works', works, out, seed=31, lods=1, ao=1.2, samples=s)
    parts['ring_light'] = kitlib.make('ring_light', light, out, seed=32, lods=1, ao=.6, samples=6)
    for q in range(4): parts['ring_gate_' + FAMILY[q]] = kitlib.make('ring_gate_' + FAMILY[q], gate(q), out, seed=40 + q, lods=1, ao=.5, samples=s)
    parts['ring_mark'] = kitlib.make('ring_mark', mark, out, seed=50, lods=1, ao=.4, samples=s)
    print('TOTAL', sum(len(p[0][1]) for p in parts.values()), flush=True)
    if pv != '-':
        os.makedirs(pv, exist_ok=True); tag = next((x[5:] for x in a if x.startswith('+tag=')), 'r1')
        pictures(parts, pv, tag, 'quiet')
        if '+bout' in a: pictures(parts, pv, tag, 'bout')
    print('DONE', flush=True)
