"""Look Revamp: the gear sets Resonant Circuit, Alley Saint and Vanta Shroud (see gear.py for how to run them)."""
from armory import *


def pair(m, a, c): return tuple(sorted((m * a, m * c)))


def studs(b, pl, pts, prof, slot, own=None, n=8):
    """Small turned pieces (studs, spikes) on a plate or on cloth; places beside it are left out."""
    for u, v in pts:
        h = pl.hit(u, v)
        if h is not None: lathe(b, h[0], h[1], prof, slot, own or pl.own, n)


STUD = [(.0058, -.001), (.0056, .0022), (.0034, .0040), (0, .0044)]


def resonant(b):
    """Powers: dark steel grown through by one big stone in the chest; its light runs over the shoulders, down the arms and the skirt."""
    G = 'glow#0fdccb'; X = 'crystal#22e6d6'; S = 'steel#585d64'; M = 'trim#8d939a'; C = 'cloth#2b2d32'; L = 'leather#523b2b'; L2 = 'leather2#3a322d'; K = 'dark#0d1012'
    b.part = 'legs'; wd.trousers(b, 'cloth#3a322d', .012, 1.40, .012, loose=.010, frames=18); wd.boots(b, L2, K, 1.12, straps=(), cuff=False, metal=M)
    b.part = 'shell'; wd.top(b, C, .011, 1.76, b.hip + .02, .013, frames=0, neck=.045, foldamp=.002); b.part = 'hands'; wd.gloves(b, L2, .0036, 1.55); b.stand(); f = Fit(b, hipflare=.20); T = f.T; H = f.H; neck(b, K); b.part = 'shell'
    for a0, a1 in ((-90, 90), (90, 270)): plate(b, Shape(lambda u, v: np.stack([np.sin(rad(u)) * (.090 + .16 * (v - 1.56)), -.004 - np.cos(rad(u)) * (.092 + .16 * (v - 1.56)), v - .026 * np.cos(rad(u))], -1), lambda u, v: np.stack([0 * u, 0 * u, v], -1), 2., .01), (a0, a1), (1.560, 1.655), S, {'spine_03': .6, 'neck_01': .4}, .0, 20, 4, trim=M, rim_=(.007, .003))
    # breast: two halves meeting at the stone, a dark belly of points
    for m in (1, -1):
        q = plate(b, T, pair(m, 2, 82), (lambda x, m=m: 1.330 - .045 * (1 - (x * m + 1) / 2), lambda x: 1.578 - .020 * bell(x, .5)), S, 'spine_03', .022, 18, 12, bulge=.020, trim=M, rim_=(.008, .003), dent=.0010)
        for P, w in (([(m * 7, 1.470), (m * 20, 1.505), (m * 44, 1.525), (m * 66, 1.560)], .0085), ([(m * 9, 1.425), (m * 30, 1.420), (m * 46, 1.385), (m * 72, 1.395)], .0085), ([(m * 6, 1.375), (m * 18, 1.352), (m * 30, 1.330)], .007), ([(m * 30, 1.420), (m * 38, 1.460), (m * 62, 1.470)], .0045)): line(b, q, P, lambda z, w=w: w * (1 - .55 * z), G, K)
        plate(b, T, pair(m, 18, 92), (1.520, 1.610), S, 'spine_03', .020, 14, 5, trim=M, rim_=(.006, .0026)); s = strap(b, [T.on(m * 34, 1.610, .03), T.on(m * 32, 1.56, .03), T.on(m * 31, 1.50, .03)], [b.trunk] + b.cloth('trunk'), .030, L, 'spine_03', .004, .003, inward=[-T.nrm(m * 32, z) for z in (1.61, 1.56, 1.50)]); buckle_on(b, s, .6, M)
        for a, z in ((56, 1.31), (60, 1.22), (54, 1.14)): line(b, plate(b, T, pair(m, 30, 84), (z - .060, z + .045), 'dark#42474e', {'spine_02': .6, 'spine_01': .4}, .010, 12, 4, rim_=(.004, .0014)), [(m * a, z + .040), (m * (a - 8), z), (m * (a + 2), z - .055)], .0065, G, K)
    for i, z in enumerate((1.300, 1.240, 1.180, 1.120)): plate(b, T, (-36 + 2 * i, 36 - 2 * i), (lambda x, z=z: z - .040 * (1 - np.abs(x)) - .030, lambda x, z=z: z + .045 - .03 * (1 - np.abs(x))), S, {'spine_02': .6, 'spine_01': .4}, tuck(.020 - .002 * i, .008), 16, 5, trim=M, rim_=(.005, .002), ridge=(.006, .2))
    p, n = T.on(0, 1.425, .046), T.nrm(0, 1.425); gem(b, p, n, Z, .084, .172, .046, X, 'spine_03', 4, .12)
    for m in (1, -1):
        for a0, a1 in ((12, 78), (102, 168)): V = [p - n * .004 + (T.nrm(m * 80, 1.425) * [1, 1, 0] * math.sin(rad(a)) * .050 + Z * math.cos(rad(a)) * .088) for a in np.linspace(a0, a1, 7)]; hose(b, V, .0085, M, 'spine_03', 6, soft=0)
    # back: a row of small stones in a lit spine
    q = plate(b, T, (100, 260), (1.13, lambda x: 1.590 - .02 * bell(x, .5)), S, 'spine_03', .018, 26, 14, bulge=.012, ridge=(.008, .10), trim=M, rim_=(.008, .003), dent=.001); line(b, q, [(180, 1.55), (180, 1.16)], .008, G, K)
    for i, z in enumerate((1.50, 1.41, 1.32, 1.24)): h = q.hit(180, z); gem(b, h[0], h[1], Z, .034 - .004 * i, .062 - .006 * i, .022, X, 'spine_03'); [line(b, q, [(180 + m * 4, z), (180 + m * (24 - i * 3), z + .035), (180 + m * (44 - i * 5), z + .030)], lambda t: .006 * (1 - .5 * t), G, K) for m in (1, -1)]
    # belts, tassets, a skirt of dark leather with lit seams
    B = belt(b, b.hip + .075, .050, L, M); belt(b, b.hip + .030, .032, L, M, tilt=.20, lift=.006, buckle=False); belt(b, b.hip + .030, .032, L, M, tilt=-.20, lift=.010, buckle=False)
    for a in (58, 84, -58, -84): bag(b, *on_belt(B, a), (.070, .090, .042), L, M)
    own2 = {'pelvis': .56, 'thigh_l': .22, 'thigh_r': .22}; q = plate(b, H, (-20, 20), (lambda x: .745 - .070 * (1 - np.abs(x)), 1.03), L2, own2, .014, 14, 16, rim_=(.006, .0014), thick=.004)
    for m in (1, -1): line(b, q, [(m * 9, 1.00), (m * 12, .91), (m * 7, .85), (m * 10, .77)], .0050, G, K); line(b, q, [(m * 12, .91), (m * 16, .85), (m * 15, .79)], .0038, G, K)
    for m in (1, -1):
        sd = 'r' if side_of('r') == m else 'l'; W = lambda w: {'pelvis': 1 - w, 'thigh_' + sd: w}
        q = splate(b, H, m, (lambda t: 30 + 10 * (1 - t), 66), (.600, 1.03), L2, W(.55), .008, 12, 16, rim_=(.006, .0014), thick=.004); line(b, q, [(q.uv(.5, .92)), q.uv(.42, .6), q.uv(.55, .35), q.uv(.46, .06)], .0060, G, K); splate(b, H, m, (62, 128), (.585, 1.02), L2, W(.6), .006, 14, 16, rim_=(.006, .0014), thick=.004); splate(b, H, m, (124, 176), (.600, 1.03), L2, W(.5), .010, 12, 16, rim_=(.006, .0014), thick=.004)
        for i, (z0, z1) in enumerate(((.940, 1.060), (.865, .975), (.790, .900))): splate(b, H, m, (44 + 3 * i, 120 - 3 * i), (lambda x, z0=z0: z0 - .018 * (1 - np.abs(x)), z1), S, W(.25 + .2 * i), .026 - .004 * i, 14, 4, trim=M, rim_=(.006, .0026))
    for sd in 'lr':
        m = side_of(sd); b.part = 'shell'; c, P = pauldron(b, sd, S, M, A=.112, B=.104, D=.128, n=4, point=.10, flare=.022, ridge=(.008, .2), step=.42, v1=1.46, rim_=(.007, .003))
        line(b, P[0], [P[0].uv(.42, .96), P[0].uv(.52, .66), P[0].uv(.44, .40), P[0].uv(.54, .08)], .0085, G, K); line(b, P[0], [P[0].uv(.52, .66), P[0].uv(.72, .56), P[0].uv(.80, .30)], .0055, G, K); line(b, P[0], [P[0].uv(.44, .40), P[0].uv(.24, .30)], .0050, G, K); plate(b, wall(m, .140, 1.560, -46, 40, .070, .030), (0, 1), (0, lambda x: 1 - .3 * np.abs(x)), S, 'spine_03', 0, 12, 6, thick=.008, trim=M, rim_=(.006, .0026)); p = T.on(m * 58, 1.500, .044); disc(b, p, T.nrm(m * 58, 1.500), .023, .012, M, 'spine_03'); disc(b, p + T.nrm(m * 58, 1.5) * .012, T.nrm(m * 58, 1.5), .012, .006, S, 'spine_03')
        q = plate(b, f.UA[sd], (-84, 84), (.105, .285), S, 'upperarm_' + sd, .006, 18, 7, trim=M, rim_=(.006, .0026)); line(b, q, [q.uv(.34, .96), q.uv(.42, .6), q.uv(.32, .3), q.uv(.42, .04)], .0085, G, K); line(b, q, [q.uv(.42, .6), q.uv(.62, .45)], .005, G, K)
        b.part = 'hands'; elbow(b, sd, S, M, A=.058, H=.060, D=.066, spike=.02); q = vambrace(b, f, sd, S, M, L2, v=(.030, .240), flare=.018, lift=.010, u=(-94, 94), rim_=(.008, .003)); h = q.hit(-8, .110); gem(b, h[0], h[1], b.J['lowerarm_' + sd] - b.J['hand_' + sd], .034, .086, .024, X, q.own); line(b, q, [q.uv(.40, .96), q.uv(.34, .7), q.uv(.42, .52)], .0075, G, K); line(b, q, [q.uv(.44, .34), q.uv(.36, .2), q.uv(.42, .04)], .0075, G, K); line(b, q, [q.uv(.52, .5), q.uv(.72, .42), q.uv(.76, .2)], .005, G, K); gauntlet(b, f, sd, S, M, lift=.005, thick=.004)
        b.part = 'legs'; knee(b, sd, S, M, wing=.034, point=.074, A=.078, H=.105, D=.096, lames=1, rim_=(.008, .003), cut=True); q = greave(b, f, sd, S, M, v=(.060, .350), ridge=(.012, .20), lift=.010, bulge=.008, back=S, rim_=(.008, .003), flare=.010); rivets(b, q, [(.06, .2), (.94, .2), (.06, .8), (.94, .8)], .006, M); sabaton(b, f, sd, S, M, n=4, grow=.006)
    # helm: a keel, cheek plates and two slanted lit eyes
    b.part = 'helm'; D = dome([(-84, .108), (-54, .150), (-32, .146), (-8, .137), (12, .131), (30, .137), (60, .146), (84, .148), (100, .144), (130, .140), (172, .136), (-155, .132), (-132, .130), (-105, .110)], p=lambda a: np.interp(a, [-90, -60, 5, 40, 80, 120, 180], [1.0, 1.35, 1.20, .95, 1.15, .95, .95]))
    for m in (1, -1):
        plate(b, D, (22, 200), pair(m, .05, .92), S, 'Head', .003, 26, 10, trim=M, rim_=(.006, .0022), dent=.0008); q = plate(b, D, (lambda t, m=m: -66, lambda t, m=m: 4 + 6 * (t if m > 0 else 1 - t)), pair(m, .015, .90), S, 'Head', .006, 14, 12, trim=M, rim_=(.006, .0024), shape=lambda x, t, m=m: -.007 * bell((t if m > 0 else 1 - t) - .55, .15)); line(b, q, [(4, m * .24), (-22, m * .16), (-44, m * .24)], .0050, G, K); line(b, q, [(3, m * .52), (-16, m * .44), (-30, m * .50)], .0040, G, K)
        p = D.at(16, m * .999); disc(b, p - np.array([m * .004, 0, 0]), (m, 0, 0), .032, .015, S, 'Head'); disc(b, p + np.array([m * .009, 0, 0]), (m, 0, 0), .018, .008, M, 'Head'); plate(b, D, (10, 62), pair(m, .80, .99), M, 'Head', .010, 8, 4, rim_=(.004, .002))
    plate(b, D, (20, 204), (-.075, .075), M, 'Head', lambda x, t: .007 + .004 * np.sin(np.pi * np.clip((x + 1) / 2, 0, 1)), 28, 3, rim_=(.003, .002)); plate(b, D, (196, 238), (-.90, .90), S, 'Head', .004, 7, 18, trim=M, rim_=(.006, .0022))
    q = plate(b, D, (-3, 40), (-.93, .93), K, 'Head', -.006, 9, 24, rim_=None); [line(b, q, [(7, m * .10), (13, m * .34), (21, m * .70)], lambda z: .0145 * (1 - .75 * z), G) for m in (1, -1)]; plate(b, D, (18, 32), (-.86, .86), S, 'Head', lambda x, t: .008 + .005 * bell(t - .5, .10), 5, 22, trim=M, rim_=(.004, .002))


def alley(b):
    """Close range: an open biker coat over a steel breastplate, a pot helm with a halo of iron, spikes on one shoulder, wrapped fists."""
    S = 'steel#8d8a84'; M = 'trim#aaa69d'; L = 'leather#4d372b'; L2 = 'leather2#37291f'; W = 'linen#6a5140'; K = 'dark#121010'; G = 'glow#ffb45a'; C = 'cloth#2d2826'
    b.part = 'legs'; wd.trousers(b, 'leather#3c2f28', .013, 1.40, .012, loose=.012, frames=26); wd.boots(b, L, L2, 1.24, straps=(1.36, 1.60, 1.93), metal=M)
    b.part = 'shell'; wd.top(b, C, .008, .30, b.hip + .02, .013, frames=0, neck=.045, foldamp=.002); wd.top(b, L, .021, 1.70, b.hip + .015, .0125, front=(.092, .118), frames=34, stiff=22, bend=2.0, gap=.012, wide=.010, foldamp=.008); coat = b.P[-1]
    b.part = 'hands'; wd.gloves(b, L2, .0034, 1.60); b.stand(); f = Fit(b); T = f.T; neck(b, K); b.part = 'shell'
    J = Laid(b, T, coat); q = plate(b, T, (-46, 46), (1.300, lambda x: 1.580 - .040 * bell(x, .5)), S, 'spine_03', .013, 16, 12, bulge=.014, ridge=(.010, .22), trim=M, rim_=(.007, .003), dent=.0016)
    for i, z in enumerate((1.245, 1.180, 1.115)): plate(b, T, (-44, 44), (lambda x, z=z: z - .014 * (1 - np.abs(x)), z + .080), S, {'spine_02': .6, 'spine_01': .4}, tuck(.013 - .0005 * i, .009), 14, 4, trim=M, rim_=(.005, .0024), ridge=(.005, .2), dent=.001)
    plate(b, Shape(lambda u, v: np.stack([np.sin(rad(u)) * (.082 + .10 * (v - 1.56)), -.004 - np.cos(rad(u)) * (.084 + .10 * (v - 1.56)), v - .02 * np.cos(rad(u))], -1), lambda u, v: np.stack([0 * u, 0 * u, v], -1), 2., .01), (-100, 100), (1.555, 1.660), S, {'spine_03': .5, 'neck_01': .5}, .0, 20, 5, trim=M, rim_=(.006, .0026))
    for m in (1, -1):
        lo, hi = (lambda t, m=m: m * (25 + 12 * (1 - t))), (lambda t, m=m: m * np.interp(t, [0, .50, .68, .72, 1], [42, 72, 88, 64, 64])); q = plate(b, T, (lo, hi) if m > 0 else (hi, lo), (1.270, 1.600), L, 'spine_03', .030, 14, 16, rim_=(.006, .0020), bulge=.004, thick=.006); studs(b, q, [(m * 58, 1.488), (m * 36, 1.42), (m * 40, 1.565)], STUD, M)
        plate(b, Shape(lambda u, v, m=m: np.stack([np.sin(rad(u)) * (.100 + .42 * (v - 1.56)), .010 - np.cos(rad(u)) * (.100 + .40 * (v - 1.56)), v - .10 * np.cos(rad(u)) * (v - 1.50)], -1), lambda u, v: np.stack([0 * u, 0 * u, v], -1), 2., .01), pair(m, 40, 180), (1.575, 1.650), L, {'spine_03': .85, 'neck_01': .15}, .0, 18, 5, rim_=(.006, .0016), thick=.006)
        line(b, J, [(m * 30, 1.26), (m * 31, 1.18), (m * 30, 1.05)], .009, M, K); line(b, J, [(m * 96, 1.45), (m * 92, 1.25), (m * 96, 1.04)], .0045, L2); studs(b, J, [(m * a, 1.065) for a in (44, 60, 76)], STUD, M, {'pelvis': .5, 'spine_01': .5})
        q = plate(b, T, pair(m, 48, 78), (1.115, 1.165), L, 'spine_01', .030, 8, 4, rim_=(.005, .0016)); line(b, J, [(m * 48, 1.31), (m * 72, 1.37)], .008, M, K)
    line(b, J, [(180, 1.56), (180, 1.05)], .005, L2); line(b, J, [(110, 1.50), (180, 1.47), (250, 1.50)], .005, L2)
    # the saint on his back: a ring of studs round an iron face plate with seven rays
    ez = 1.355; px = lambda a, r: (180 + math.degrees(r * math.sin(rad(a)) / .118), ez + r * math.cos(rad(a))); studs(b, J, [px(a, .098) for a in np.arange(0, 360, 15)], STUD, M, 'spine_03')
    for i, a in enumerate(np.linspace(-108, 108, 7)): line(b, J, [px(a, .056), px(a, .084 - .006 * (i % 2))], lambda z: .0085 * (1 - .85 * z), S, K)
    plate(b, T, (lambda t: 180 - 13 - 9 * np.sin(np.pi * np.clip(t * .8 + .15, 0, 1)), lambda t: 180 + 13 + 9 * np.sin(np.pi * np.clip(t * .8 + .15, 0, 1))), (lambda x: ez - .058 + .030 * np.abs(x) ** 1.5, lambda x: ez + .046 - .014 * np.abs(x) ** 2), S, 'spine_03', .030, 10, 9, trim=M, rim_=(.004, .002), ridge=(.006, .5), dent=.001)
    B = belt(b, b.hip + .045, .046, L2, M); belt(b, b.hip - .004, .042, L, M, tilt=.16, lift=.008); holster(b, B, 96, L, M, L2); bag(b, *on_belt(B, 150), (.10, .09, .045), L, M); bag(b, *on_belt(B, -66), (.07, .085, .04), L, M)
    for sd in 'lr':
        m = side_of(sd); b.part = 'shell'
        if m > 0:
            c, P = pauldron(b, sd, L, S, A=.112, B=.104, D=.128, n=4, point=.03, flare=.012, bulge=.006, step=.40, rim_=(.009, .003), v1=1.40)
            for i, q in enumerate(P): own = q.own; studs(b, q, [q.uv(a, .45 if i else .5) for a in ((.18, .42, .66, .88) if i else (.25, .5, .75))], [(.0105, -.002), (.0105, .003), (.0075, .005), (.0008, .036 - .004 * i), (0, .0362 - .004 * i)], M, own, 9)
        else:
            plate(b, f.UA[sd], (-70, 80), (-.010, .040), L, 'upperarm_' + sd, .014, 14, 4, rim_=(.006, .002)); [limb_strap(b, f, 'arm_' + sd, 'upperarm_' + sd, 'lowerarm_' + sd, s, .026, L2, M, lift=.004) for s in (.42, .58)]
        b.part = 'hands'
        for i in range(8): s = .06 + i * .118; limb_strap(b, f, 'arm_' + sd, 'lowerarm_' + sd, 'hand_' + sd, s, .040, W if i % 3 else L2, M, lift=.003 + .0025 * (i % 2), buckle=False)
        if m < 0: q = plate(b, f.FA[sd], (-70, 60), (.045, .225), S, 'lowerarm_' + sd, .018, 14, 8, trim=M, rim_=(.007, .003), dent=.0016); studs(b, q, [q.uv(.5, t) for t in (.2, .5, .8)], [(.009, 0), (.006, .006), (0, .026)], M)
        knuckles(b, f, sd, S, M); hc = f.HA[sd]; [lathe(b, hc.on(u, .078, .009), hc.nrm(u, .078), [(.0085, -.003), (.0080, .004), (.0010, .020), (0, .0202)], M, 'hand_' + sd, 8) for u in (-36, -14, 10, 32)]
        b.part = 'legs'; q = knee(b, sd, S, M, wing=0, point=0, A=.080, H=.088, D=.100, bulge=.006, rim_=(.010, .0045), dent=.0020); rivets(b, q, [(.10, .5), (.90, .5), (.5, .93)], .006, M) if q is not None else None
        for s in (.30,): limb_strap(b, f, 'leg_' + sd, 'thigh_' + sd, 'calf_' + sd, s, .034, L, M)
        sabaton(b, f, sd, S, S, n=0, toe=True, grow=.003)
    # pot helm, slit and halo
    b.part = 'helm'; D = dome([(-84, .100), (-54, .142), (-32, .141), (-8, .136), (12, .134), (30, .137), (60, .140), (90, .140), (130, .138), (172, .134), (-155, .130), (-132, .128), (-105, .108)], W=.101, p=lambda a: np.interp(a, [-90, -60, 5, 60, 120, 180], [1.0, 1.15, 1.0, .95, .95, .95]))
    for i in range(4): v0, v1 = -.90 + i * .45, -.90 + (i + 1) * .45; plate(b, D, (24, 206), (v0, v1), S, 'Head', .003, 26, 5, rim_=(.004, .0014), dent=.0016)
    for v in (-.45, 0, .45): q = plate(b, D, (22, 206), (v - .050, v + .050), M, 'Head', .006, 26, 3, rim_=None, thick=.003); rivets(b, q, [(a, .5) for a in np.linspace(.03, .97, 10)], .0050, S)
    q = plate(b, D, (17, 33), (-.96, .96), M, 'Head', .008, 5, 26, rim_=(.004, .0018)); rivets(b, q, [(.5, t) for t in np.linspace(.05, .95, 11)], .0052, S); plate(b, D, (196, 236), (-.92, .92), S, 'Head', .004, 7, 18, rim_=(.005, .002)); q = plate(b, D, (-1, 38), (-.94, .94), K, 'Head', -.006, 8, 24, rim_=None); line(b, q, [(11, -.70), (12, -.36), (11.5, -.08)], lambda z: .0055 * np.sin(np.pi * np.clip(z, .05, .95)) + .0006, G); line(b, q, [(11, .70), (12, .36), (11.5, .08)], lambda z: .0055 * np.sin(np.pi * np.clip(z, .05, .95)) + .0006, G)
    for m in (1, -1): q = plate(b, D, (-72, 6), pair(m, .004, .94), S, 'Head', .004, 15, 12, trim=M, rim_=(.006, .0024), dent=.0016, ridge=None); [disc(b, D.on(a, m * v, .0066), D.nrm(a, m * v), .0042, .0012, K, 'Head', 8) for a, v in ((-22, .20), (-22, .32), (-22, .44), (-32, .26), (-32, .38), (-42, .20), (-42, .32))]
    c = np.array([0, -.050, 1.893]); n = unit(np.array([0, -.76, .65])); lathe(b, c, n, [(.138, -.005), (.168, -.005), (.172, 0), (.168, .006), (.138, .006), (.134, 0), (.138, -.005)], S, 'Head', 56)
    for a in np.arange(0, 360, 30): x, y, _ = frame(n); e = x * math.cos(rad(a)) + y * math.sin(rad(a)); disc(b, c + e * .153 + n * .005, n, .0050, .003, M, 'Head', 8)
    for m in (1, -1): e = unit(np.cross(n, [0, 0, 1.])) * m; hose(b, [D.at(30, m * .96), c + e * .132, c + e * .156], .0075, M, 'Head', 8, soft=0); lathe(b, c + e * .158, e, [(.011, 0), (.011, .010), (.004, .040), (0, .041)], M, 'Head', 8)


def vanta(b):
    """Scanning: a black hood and a blind smooth mask with one thin violet line, a torn cloak, dark ribbed plates with violet seams."""
    G = 'glow#6a3cff'; S = 'steel#4b4b53'; M = 'trim#7d7d8a'; C = 'cloth#48484c'; C2 = 'cape#4b4b50'; L = 'leather#41362f'; K = 'dark#08080a'
    b.part = 'legs'; wd.trousers(b, C, .010, 1.40, .012, loose=.006, frames=0); wd.boots(b, 'leather#302e32', K, 1.12, straps=(), cuff=False, metal=M)
    b.part = 'shell'; wd.top(b, C, .010, 1.76, b.hip + .02, .013, frames=0, neck=.045, foldamp=.002); b.part = 'hands'; wd.gloves(b, 'leather#2e2c2f', .0036, 1.55); b.stand(); f = Fit(b, hipflare=.14); T = f.T; H = f.H; neck(b, K); b.part = 'shell'
    for m in (1, -1):
        q = plate(b, T, pair(m, 3, 74), (lambda x, m=m: 1.375 + .030 * (x * m + 1) / 2, lambda x: 1.560), S, 'spine_03', .015, 16, 9, bulge=.016, trim=M, rim_=(.005, .002), layer=True); line(b, q, [(m * 5, 1.545), (m * 14, 1.50), (m * 12, 1.42), (m * 30, 1.392)], .0040, G, K); line(b, q, [(m * 14, 1.50), (m * 40, 1.52), (m * 60, 1.49)], .0034, G, K)
        for i, z in enumerate((1.315, 1.245, 1.175, 1.110)): q = plate(b, T, pair(m, 4, 66 - 4 * i), (lambda x, z=z, m=m: z - .018 * (1 - (x * m + 1) / 2), lambda x, z=z, m=m: z + .070 - .012 * (1 - (x * m + 1) / 2)), S, {'spine_02': .6, 'spine_01': .4}, tuck(.0145 - .001 * i, .005), 12, 5, bulge=.006, rim_=(.004, .0018)); line(b, q, [q.uv(.12 if m > 0 else .88, .16), q.uv(.5, .30), q.uv(.86 if m > 0 else .14, .62)], .0030, G, K) if i < 3 else None
    line(b, plate(b, T, (-4.5, 4.5), (1.10, 1.50), M, 'spine_02', .012, 3, 14, rim_=None), [(0, 1.49), (0, 1.38)], .0045, G, K)
    B = belt(b, b.hip + .070, .044, L, M); belt(b, b.hip + .024, .032, L, M, tilt=.20, lift=.006, buckle=False); belt(b, b.hip + .024, .032, L, M, tilt=-.20, lift=.010, buckle=False); bag(b, *on_belt(B, 74), (.065, .085, .038), L, M); bag(b, *on_belt(B, -74), (.065, .085, .038), L, M)
    # ragged waist cloths
    for i, (a0, a1, ln, sd_) in enumerate(((-34, 30, .50, 11), (26, 96, .46, 12), (-96, -28, .52, 13), (92, 178, .50, 14), (182, 268, .48, 15))): u = np.linspace(a0, a1, 16); sheet(b, np.array([T.on(x, b.hip + .045, .016 + .003 * (i % 2)) for x in u]), ln, C, seed=sd_, deep=.56, notch=6, flare=.35, frames=16, out=np.array([T.nrm(x, b.hip + .045) * [1, 1, 0] for x in u]), nv=22, gap=.010)
    for sd in 'lr':
        m = side_of(sd); b.part = 'shell'
        for i, s in enumerate((.36, .52, .68, .84)): plate(b, f.UA[sd], (-86, 96), (s * .299 - .034, s * .299 + .030), S, 'upperarm_' + sd, .010 - .001 * i, 18, 4, trim=M, rim_=(.005, .002), bulge=.004, thick=.005)
        b.part = 'hands'; elbow(b, sd, S, M, A=.054, H=.056, D=.060); q = vambrace(b, f, sd, S, M, L, v=(.025, .242), flare=.018, lift=.009, u=(-94, 94), rim_=(.006, .0022), point=.030); line(b, q, [q.uv(.5, .06), q.uv(.62, .24), q.uv(.60, .66), q.uv(.5, .94)], .0036, G, K); line(b, q, [q.uv(.5, .06), q.uv(.38, .24), q.uv(.40, .66), q.uv(.5, .94)], .0036, G, K); line(b, q, [q.uv(.62, .24), q.uv(.84, .16)], .003, G, K); gauntlet(b, f, sd, S, M, lift=.0045, thick=.0035, claw=.022)
        b.part = 'legs'; q = cuisse(b, f, sd, S, M, v=(.14, .375), u=(-64, 92), lift=.009, bulge=.008, rim_=(.006, .0022)); knee(b, sd, S, M, wing=.020, point=.048, A=.070, H=.086, D=.086, lames=1, cut=True); q = greave(b, f, sd, S, M, v=(.060, .350), ridge=(.008, .2), lift=.007, bulge=.006, back=S, rim_=(.006, .0022), flare=.006); line(b, q, [q.uv(.62, .30), q.uv(.74, .52)], .0042, G, K); line(b, q, [q.uv(.38, .30), q.uv(.26, .52)], .0042, G, K); line(b, q, [q.uv(.5, .90), q.uv(.62, .74)], .0032, G, K); sabaton(b, f, sd, S, M, n=4, grow=.002)
    # cloak on the back, wrap over the shoulders
    b.part = 'shell'; u = np.linspace(66, 294, 44); r = lambda a: np.array([math.sin(rad(a)) * .200, .030 - math.cos(rad(a)) * .135, 1.560 - .02 * abs(math.sin(rad(a)))]); sheet(b, np.array([r(a) for a in u]), 1.36, C2, seed=21, deep=.40, notch=11, flare=.62, wave_=.036, folds=5.5, frames=26, out=np.array([unit(np.array([math.sin(rad(a)) * .7, -math.cos(rad(a)), 0])) for a in u]), nv=46, gap=.014, stiff=14, soft=10)
    wrap(b, C, seed=5, fold=.020, hem=(1.500, 1.385, 1.33), gap=.014); wd.scarf(b, C, 2, .038, None, 5, 1.42)
    # hood and mask
    b.part = 'helm'; D = dome([(-82, .098), (-54, .136), (-32, .133), (-8, .128), (12, .126), (30, .128), (60, .130), (90, .128), (130, .128), (172, .124), (-155, .120), (-132, .118), (-105, .100)], W=.090, p=lambda a: np.interp(a, [-90, -60, 5, 60], [.95, 1.05, .95, .95]))
    plate(b, D, (-72, 74), (-.93, .93), S, 'Head', .002, 26, 26, rim_=(.004, .0012), ridge=None, shape=lambda x, t: .003 * bell(t - .5, .10)); q = plate(b, D, (9.0, 14.5), (-.74, .74), K, 'Head', .0050, 3, 24, rim_=None, thick=.003); line(b, q, [(11.8, -.66), (11.8, 0), (11.8, .66)], lambda z: .0052 * np.minimum(1, 6 * np.minimum(z, 1 - z) + .15), G)
    Hd = dome([(-62, .150), (-40, .160), (-10, .172), (15, .178), (35, .180), (60, .182), (84, .186), (104, .188), (130, .176), (172, .172), (-155, .180), (-130, .190), (-104, .180)], W=.126, p=lambda a: np.interp(a, [-60, 0, 40, 90, 180], [.8, .85, 1.05, 1.15, .95]))
    hood(b, Hd, C2)


def wrap(b, slot, seed=5, hem=(1.375, 1.40, 1.36), nu=120, nv=34, fold=.011, deep=.30, start=.090, gap=.010):
    """A big torn cloth laid round neck and shoulders: rings from the neck over the shoulders down to a ragged hem, with slanting folds."""
    a = np.linspace(-180, 180, nu); t = np.linspace(0, 1, nv); sx, cy = np.sin(rad(a)), -np.cos(rad(a)); side = np.abs(sx) ** 1.5; low = np.where(cy < 0, lerp(hem[0], hem[1], side), lerp(hem[2], hem[1], side)); V = []
    for i, q in enumerate(t):
        k = np.interp(q, [0, .10, .30, .50, .64, 1], [0, .12, .48, .82, .97, 1.02]); R = start + (np.where(cy < 0, .186, .165) - start) * k; X = start + (.268 - start) * k; z = lerp(np.interp(q, [0, .10, .30, .50, .64, 1], [1.655, 1.660, 1.625, 1.575, 1.520, 1.520]), np.interp(q, [0, .10, .30, .50, .64, 1], [1.650, 1.650, 1.590, 1.530, 1.480, 1.480]), 1 - side); z = np.where(q > .64, lerp(z, low, (q - .64) / .36), z)
        w = fold * np.sin(rad(a) * 1.0 * 3 + q * 13 + seed) * np.minimum(1, q * 4) + fold * .55 * np.sin(rad(a) * 7 - q * 9 + seed * 2) * np.minimum(1, q * 3); V.append(np.stack([sx * (X + w), cy * (R + w) + .012, z + w * .6], 1))
    V = np.concatenate(V); G = V.reshape(nv, nu, 3); lowr = G[int(nv * .64):]; m = len(lowr); G[int(nv * .64):] = tear(lowr.reshape(-1, 3), nu, m, seed, deep, 5).reshape(m, nu, 3); V = G.reshape(-1, 3)
    F = np.array([(i * nu + j, i * nu + j + 1, (i + 1) * nu + j + 1, (i + 1) * nu + j) for i in range(nv - 1) for j in range(nu - 1)]); c = np.array([0, 0, 1.40])
    if ((V - c) * normals(V, F)).sum() < 0: F = F[:, ::-1]
    V = b.clear(V, gap); return b.wear(V, F, slot, layer=False, soft=8)


def hood(b, Hd, slot, start=26, depth=.010, nu=46, nv=40, own=None):
    """A deep cloth hood: a skin round the head, open in front, with a thick rolled edge and folds running to the nape."""
    v = np.linspace(-.999, .999, nv); lo = lambda q: np.interp(np.abs(q), [0, .35, .62, .82, 1.], [start + 8, start + 2, start - 14, start - 46, start - 92]); V = []
    for i in range(nu):
        t = i / (nu - 1); a = lo(v) + (252 - lo(v)) * t; P = Hd.at(a, v); N = Hd.nrm(a, v); w = .0045 * np.sin(v * 9 + a * .05) * np.minimum(1, t * 3) + .006 * np.sin(a * .11 + np.abs(v) * 5) * np.clip(t * 2 - .3, 0, 1); V.append(P + N * (w + .010 * bell(t, .05))[:, None])
    V = np.concatenate(V); F = np.array([(i * nv + j, i * nv + j + 1, (i + 1) * nv + j + 1, (i + 1) * nv + j) for i in range(nu - 1) for j in range(nv - 1)]); c = np.array([0, .01, 1.80])
    if ((V - c) * normals(V, F)).sum() < 0: F = F[:, ::-1]
    return b.wear(V, F, slot, layer=False, soft=6, own=own or {'Head': .75, 'neck_01': .25})
