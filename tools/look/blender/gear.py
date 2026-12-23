"""Look Revamp: the nine named gear sets, made for Malik. Run:
blender --background --python gear.py -- <drop-in_Malik.body> <out folder> <preview folder> <set> ...
Every set is cut in four files (helm, shell, hands, legs) for the four gear slots that show. The colours stand in the slot names
after the '#' and are read by LookWardrobe.Gear.cs. The parts every armour shares are in armory.py, the plate tools in gearlib.py."""
import os, sys, time
sys.path.append(os.path.dirname(os.path.abspath(__file__)))
from armory import *


def longsight(b):
    """Precision: a dark long coat over lit lines, an angular mask with one round scope, three-lame shoulders, lit cartridges."""
    G = 'glow#2a9dff'; S = 'steel#434a51'; M = 'trim#7d868f'; L = 'leather#573f2f'; L2 = 'leather2#40312a'; C = 'coat#48403a'; K = 'dark#121417'
    b.part = 'legs'; wd.trousers(b, 'cloth#313136', .010, 1.27, .012, loose=.004, frames=0); wd.boots(b, 'leather#3b322d', L2, 1.10, straps=(1.93,), cuff=False, metal=M)
    b.part = 'shell'; wd.top(b, 'cloth#313136', .007, .30, b.hip + .02, .013, frames=0, neck=.045, foldamp=.002); wd.top(b, 'leather#3b322d', .014, .04, b.hip - .05, .012, frames=0, gap=.005, foldamp=0); vest = b.P[-1]
    sk = b.skirt(b.hip + .17, b.knee + .03, .030, .125, 9, .018); wd.top(b, C, .019, 1.80, b.knee + .03, .0125, sk, .02, front=(.066, .230), vent=b.hip - .06, frames=44, stiff=20, bend=1.6, gap=.008, wide=.012, arm_ease=.014, waistpin=b.hip + .05); coat = b.P[-1]; wd.collar(b, C, .115, .050, .50, .004, ease=.014)
    b.part = 'hands'; wd.gloves(b, 'leather#352c27', .0032, 1.52); b.stand(); f = Fit(b); neck(b, 'dark#121417')
    # coat: lit seams down both edges, lapels, back lines
    b.part = 'shell'; T = f.T; low = b.body(.32, 1.62, hull=0, blur=1); V = Laid(b, T, vest); W = Laid(b, low, coat)
    for m in (1, -1):
        line(b, W, edge(b, low, coat, m, .56, 1.24, .018), .0036, G, K); line(b, W, [(m * 62, 1.45), (m * 58, 1.30), (m * 70, 1.12), (m * 66, .98), (m * 78, .84), (m * 74, .66)], .0032, G, K); line(b, W, [(m * 140, 1.50), (m * 155, 1.36), (m * 150, 1.16), (m * 162, 1.02), (m * 156, .80), (m * 160, .60)], .0036, G, K); line(b, W, [(m * 155, 1.36), (m * 172, 1.30)], .003, G, K)
        lo, hi = (lambda t, m=m: m * (21 + 5 * (1 - t))), (lambda t, m=m: m * np.interp(t, [0, .52, .70, .74, 1], [32, 58, 68, 52, 58])); q = plate(b, T, (lo, hi) if m > 0 else (hi, lo), (1.215, 1.585), L2, 'spine_03', .018, 12, 16, trim=C, rim_=(.0055, .0018), bulge=.004, thick=.006); p, n = q.hit(m * 42, 1.47); disc(b, p, n, .008, .003, M, q.own, 12)
    for i in range(5): z = 1.43 - i * .058; h = .036 - i * .002; line(b, V, [(-19 + i, z + h), (0, z), (19 - i, z + h)], .0084 - .0006 * i, G, K)
    line(b, V, [(0, 1.475), (0, 1.405)], .0036, G, K); p, n = V.hit(0, 1.478); star(b, p + n * .002, n, Z, .013, G, 'spine_03', 4, .6, .006)
    B = belt(b, b.hip + .075, .046, L, M); belt(b, b.hip + .030, .034, L2, M, tilt=.16, lift=.006, buckle=False)
    cartridges(b, B, np.radians(np.r_[np.arange(15, 62, 5.2), np.arange(-15, -58, -5.2)]), L2, M, G); bag(b, *on_belt(B, 76), (.075, .10, .045), L, M); bag(b, *on_belt(B, -74), (.085, .10, .045), L, M); bag(b, *on_belt(B, 160), (.12, .09, .05), L, M); holster(b, B, 98, L, M, G)
    bandolier(b, f, -1, .036, L, M, buckles=(.16, .34))
    for sd in 'lr':
        c, P = pauldron(b, sd, C, S, A=.108, B=.098, D=.120, n=4, point=.14, flare=.016, ridge=(.007, .22), step=.42); own = P[0].own
        for i, q in enumerate(P[:2]): line(b, q, [q.uv(.10, .50 - .1 * i), q.uv(.34, .30), q.uv(.5, .42), q.uv(.66, .30), q.uv(.90, .50 - .1 * i)], .0060, G, K)
        line(b, P[0], [P[0].uv(.5, .42), P[0].uv(.5, .86)], .0060, G, K); rivets(b, P[2], [(.08, .5), (.92, .5)], .005, M)
        b.part = 'hands'; q = vambrace(b, f, sd, S, M, L, v=(.030, .232), flare=.012); line(b, q, [q.uv(.5, .10), q.uv(.62, .32), q.uv(.62, .62), q.uv(.5, .90)], .0042, G, K); line(b, q, [q.uv(.5, .10), q.uv(.38, .32), q.uv(.38, .62), q.uv(.5, .90)], .0042, G, K); line(b, q, [q.uv(.62, .32), q.uv(.86, .22)], .0034, G, K)
        for s in (.24, .74): limb_strap(b, f, 'arm_' + sd, 'lowerarm_' + sd, 'hand_' + sd, s, .020, L2, M, lift=.010)
        knuckles(b, f, sd, S, M); b.part = 'legs'
        q = knee(b, sd, S, M, wing=0, point=.036, cut=True); line(b, q, [q.uv(.25, .72), q.uv(.5, .44), q.uv(.75, .72)], .0036, G, K)
        g = greave(b, f, sd, S, M, v=(.055, .345), ridge=(.006, .22), back=L2); p, n = g.hit(0, .085); star(b, p, n, Z, .017, G, g.own, 4, .62, .007); line(b, g, [g.uv(.5, .14), g.uv(.66, .30), g.uv(.62, .66), g.uv(.72, .92)], .004, G, K); line(b, g, [g.uv(.5, .14), g.uv(.34, .30), g.uv(.38, .66), g.uv(.28, .92)], .004, G, K); line(b, g, [g.uv(.62, .66), g.uv(.86, .56)], .003, G, K)
        sabaton(b, f, sd, S, M, n=2, toe=False); limb_strap(b, f, 'leg_' + sd, 'thigh_' + sd, 'calf_' + sd, .42, .026, L2, M); b.part = 'shell'
    # mask
    b.part = 'helm'; D = dome([(-80, .108), (-52, .150), (-30, .146), (-8, .137), (12, .132), (30, .137), (60, .142), (90, .136), (130, .139), (172, .136), (-155, .132), (-132, .130), (-105, .110)], p=lambda a: np.interp(a, [-90, -60, 5, 40, 120, 180], [1.0, 1.35, 1.20, .95, .92, .95]))
    plate(b, D, (26, 200), (-.30, .30), S, 'Head', .005, 26, 6, trim=M, ridge=(.011, .5), rim_=(.004, .0014))
    for m in (1, -1): plate(b, D, (18, 196), (*sorted((m * .26, m * .92)),), S, 'Head', .001, 24, 7, rim_=(.005, .0014)); q = plate(b, D, (-64, 2), (*sorted((m * .005, m * .84)),), S, 'Head', .0035, 13, 10, trim=M, shape=lambda x, t, m=m: -.004 * bell((t if m > 0 else 1 - t) - .55, .16)); line(b, q, [(-12, m * .30), (-34, m * .22), (-52, m * .30)], .0026, M); plate(b, D, (-62, 16), (*sorted((m * .80, m * .97)),), M, 'Head', .003, 10, 3)
    plate(b, D, (196, 236), (-.88, .88), S, 'Head', .003, 7, 18, rim_=(.005, .0014)); q = plate(b, D, (-2, 40), (-.93, .93), K, 'Head', -.004, 8, 22, rim_=None); plate(b, D, (22, 33), (-.86, .86), M, 'Head', lambda x, t: .006 + .004 * bell(t - .5, .12), 4, 20)
    line(b, q, [(15, -.20), (13, -.40), (18, -.70)], lambda z: .013 * (1 - .6 * np.abs(2 * z - 1) ** 2), G); scope(b, D, 14, .40, .029, S, M, G, K)
    for m in (1, -1): p = D.at(20, m * .999); disc(b, p - np.array([m * .004, 0, 0]), (m, 0, 0), .034, .014, S, 'Head'); disc(b, p + np.array([m * .008, 0, 0]), (m, 0, 0), .019, .009, M, 'Head'); lathe(b, p + np.array([m * .004, .018, .0]), (0, .25, 1), [(.0035, 0), (.0035, .05), (.0018, .055), (.0018, .10), (0, .101)], M, 'Head', 8)


def stoneward(b):
    """Armor: a walking keep. Thick stone-grey plate with lit amber cracks, gothic windows, organ pipes on the shoulders."""
    G = 'glow#ff8a14'; S = 'stone#787670'; M = 'steel#7a7872'; D_ = 'dark#42413e'; L = 'leather#59301f'; K = 'dark#1b1a19'; N = 'mail#6a6966'
    b.part = 'legs'; wd.trousers(b, N, .013, 1.60, .013, loose=.002, frames=0); wd.boots(b, D_, D_, 1.30, straps=(), cuff=False, metal=M)
    b.part = 'shell'; wd.top(b, N, .014, 1.70, b.hip - .10, .013, frames=0, neck=.045, foldamp=0); b.part = 'hands'; wd.gloves(b, D_, .0045, 1.60); b.stand(spread=13, legs=3); f = Fit(b, hipflare=.30); T = f.T; neck(b, N); b.part = 'shell'; seed = 0
    # breast and back
    q = plate(b, T, (-66, 66), (lambda x: 1.330 - .040 * (1 - np.abs(x)), lambda x: 1.578 - .045 * bell(x, .4)), S, 'spine_03', .030, 26, 11, bulge=.034, ridge=(.010, .16), trim=M, rim_=(.011, .005), dent=.0016); breast = q
    for m in (1, -1): window(b, q, m * 15, 1.420, 1.500, 7.5, M, K);
    for a, t, an, ln in ((.14, .30, 65, .060), (.86, .34, 118, .066)): seed += 1; gash(b, q, a, t, an, ln, .015, G, K, seed, 3)
    for a, t, an, ln in ((.30, .78, 230, .11), (.72, .80, -50, .12), (.5, .16, 160, .10)): seed += 1; crack(b, q, a, t, an, ln, .0035, K, seed)
    for m in (1, -1): u = sorted((m * 16, m * 96)); plate(b, T, u, (1.515, 1.612), S, 'spine_03', .020, 14, 6, trim=M, rim_=(.008, .0035), dent=.001)
    q = plate(b, T, (112, 248), (1.24, lambda x: 1.590 - .02 * bell(x, .5)), S, 'spine_03', .026, 26, 12, bulge=.018, ridge=(.008, .10), trim=M, rim_=(.010, .004), dent=.0010); window(b, q, 180, 1.40, 1.51, 13, M, K)
    for a, t, an, ln in ((.20, .56, 70, .085), (.80, .30, 118, .075)): seed += 1; gash(b, q, a, t, an, ln, .016, G, K, seed, 3)
    for i, (z0, z1) in enumerate(((1.245, 1.345), (1.175, 1.275), (1.075, 1.205))): q = plate(b, T, (-70, 70), (lambda x, z0=z0: z0 - .030 * (1 - np.abs(x)), z1), S, {'spine_02': .6, 'spine_01': .4}, tuck(.027 - i * .003, .009), 22, 4, trim=M, rim_=(.008, .003), ridge=(.005, .14), dent=.0008); gash(b, q, .12 + .76 * (i % 2), .5, 25 if i % 2 == 0 else 155, .050, .012, G, K, 40 + i, 2) if i < 2 else None; plate(b, T, (110, 250), (z0, z1), S, {'spine_02': .6, 'spine_01': .4}, tuck(.027 - i * .003, .009), 20, 4, trim=M, rim_=(.008, .003))
    # collar like a parapet
    for a0, a1 in ((-88, 88), (92, 268)): plate(b, Shape(lambda u, v: np.stack([np.sin(rad(u)) * (.112 + .16 * (v - 1.56)), -.004 - np.cos(rad(u)) * (.112 + .16 * (v - 1.56)), v - .03 * np.cos(rad(u))], -1), lambda u, v: np.stack([0 * u, 0 * u, v], -1), 2., .01), (a0, a1), (1.555, 1.672), M, {'spine_03': .8, 'neck_01': .2}, .0, 22, 4, rim_=(.010, .0045))
    # belt and hips
    B = belt(b, b.hip + .085, .060, M, None, lift=.012, thick=.012); p, n = f.T.on(0, b.hip + .080, .034), np.array([0, -1., .1]); disc(b, p - unit(n) * .012, n, .062, .016, M, 'pelvis', 8); star(b, p + unit(n) * .003, n, Z, .056, S, 'pelvis', 8, .5, .020)
    for m in (1, -1): p, n = f.T.on(m * 38, b.hip + .083, .030), f.T.nrm(m * 38, b.hip + .083); disc(b, p - n * .008, n, .026, .012, M, 'pelvis', 8); star(b, p + n * .003, n, Z, .022, S, 'pelvis', 8, .5, .009)
    H = f.H
    for sd in 'lr':
        m = side_of(sd)
        for i, (z0, z1, a0, a1, w) in enumerate(((.905, 1.080, 26, 132, .25), (.815, .945, 30, 128, .5), (.725, .850, 36, 122, .7))): q = splate(b, H, m, (a0, a1), (lambda x, z0=z0: z0 - .022 * (1 - np.abs(x)), z1), S, {'pelvis': 1 - w, 'thigh_' + sd: w}, .030 - i * .006, 16, 5, trim=M, rim_=(.009, .0035), bulge=.006, dent=.0008); rivets(b, q, [(.07, .8), (.93, .8)], .007, M); gash(b, q, .30 + .2 * i, .45, 60 + 40 * i, .050, .012, G, K, 60 + i + (sd == 'l') * 7, 2) if i != 1 else crack(b, q, .6, .5, 220, .09, .0035, K, 61)
        q = splate(b, H, m, (136, 178), (.79, 1.085), S, {'pelvis': .6, 'thigh_' + sd: .4}, .022, 8, 8, trim=M, rim_=(.009, .0035))
    q = plate(b, H, (-26, 26), (lambda x: .885 - .035 * (1 - np.abs(x)), 1.075), S, 'pelvis', .040, 14, 6, trim=M, rim_=(.009, .0035), ridge=(.008, .3)); q = plate(b, H, (-20, 20), (lambda x: .800 - .035 * (1 - np.abs(x)), .93), S, {'pelvis': .8, 'thigh_l': .1, 'thigh_r': .1}, .032, 12, 5, trim=M, rim_=(.009, .0035), ridge=(.008, .3))
    for u, z in ((-15, .735), (-5, .700), (6, .690), (16, .728)): q = plate(b, H, (u - 4.4, u + 4.4), (lambda x, z=z: z - .016 * (1 - np.abs(x)), .87), L, {'pelvis': .6, 'thigh_l': .2, 'thigh_r': .2}, .020, 4, 7, rim_=(.004, .0010), thick=.003); rivets(b, q, [(.5, .10)], .0055, M)
    for sd in 'lr':
        m = side_of(sd); b.part = 'shell'; c, P = pauldron(b, sd, S, M, A=.150, B=.128, D=.150, n=3, v0=.20, v1=1.34, step=.50, over=.2, point=.05, flare=.026, lap=.007, bulge=.014, rise=.004, rim_=(.010, .0042), dent=.0012, share=(.6, .3, .1), u=(-86, 86), nu=22)
        for i, q in enumerate(P): gash(b, q, .24 + .5 * (i % 2), .5, 70 + 50 * i, .060, .013, G, K, 80 + i + (sd == 'l') * 5, 2) if i != 1 else crack(b, q, .7, .5, 160, .10, .0035, K, 83); rivets(b, q, [(.06, .25), (.94, .25)], .0085, M)
        pipes(b, c, m, S, M, K, P[0].own, r=.0145, R=.172, up=.085); p = np.array([m * .150, -.128, 1.500]); n = unit(np.array([m * .35, -1, .1])); disc(b, p - n * .014, n, .046, .020, M, 'spine_03', 8); star(b, p + n * .005, n, Z, .041, S, 'spine_03', 8, .5, .016)
        for i, (u0, u1) in enumerate(((-58, -8), (8, 58))): plate(b, wall(m, .150, 1.545, u0, u1), (0, 1), (0, lambda x: 1 - .25 * np.abs(x)), S, 'spine_03', 0, 8, 6, thick=.012, rim_=(.008, .003))
        for i, s in enumerate((.42, .60, .78)): plate(b, f.UA[sd], (-100, 130), (s * .299 - .034, s * .299 + .034), D_ if i % 2 else M, 'upperarm_' + sd, .020 - .001 * i, 20, 3, rim_=(.007, .0035), bulge=.007, thick=.008)
        b.part = 'hands'; elbow(b, sd, S, M, A=.076, H=.074, D=.088, star_=S)
        q = vambrace(b, f, sd, S, M, D_, v=(.030, .246), flare=.030, lift=.024, u=(-98, 98), rim_=(.011, .0045), dent=.001, bulge=.012, cuff=.012); w = q.hit(0, .125); disc(b, w[0] - w[1] * .004, w[1], .034, .012, M, q.own, 4); star(b, w[0] + w[1] * .004, w[1], b.J['lowerarm_' + sd] - b.J['hand_' + sd], .030, G, q.own, 4, .60, .010)
        gash(b, q, .20, .45, 80, .055, .012, G, K, 91 + (sd == 'l') * 3, 2); crack(b, q, .84, .6, 250, .09, .0035, K, 95)
        gauntlet(b, f, sd, S, M, lift=.007, thick=.006, big=1.25); b.part = 'legs'
        q = cuisse(b, f, sd, S, M, v=(.13, .385), u=(-72, 100), lift=.027, bulge=.018, rim_=(.011, .005), dent=.0016, ridge=(.008, .2), thick=.010)
        gash(b, q, .34, .42, 118, .105, .018, G, K, 101 + (sd == 'l') * 3, 3); crack(b, q, .74, .55, 60, .12, .0035, K, 105)
        q = knee(b, sd, S, M, wing=.040, point=.060, A=.096, H=.104, D=.120, lames=2, rim_=(.010, .0042), cut=True); g = greave(b, f, sd, S, M, v=(.050, .350), ridge=(.014, .24), lift=.022, bulge=.018, back=S, rim_=(.010, .004), dent=.0012, u=(-86, 86), flare=.014); window(b, g, 0, .20, .105, 24, M, K, inv=True)
        gash(b, g, .70, .62, 80, .060, .014, G, K, 111 + (sd == 'l') * 3, 3); crack(b, g, .24, .5, 60, .11, .0035, K, 115)
        sabaton(b, f, sd, S, M, n=4, grow=.016, rim_=(.008, .0035)); b.part = 'shell'
    # great helm
    b.part = 'helm'; D = dome([(-84, .116), (-56, .160), (-34, .154), (-8, .143), (12, .139), (30, .140), (58, .150), (80, .168), (90, .174), (102, .164), (125, .150), (160, .145), (190, .142), (-152, .138), (-130, .140), (-105, .116)], W=.105, p=lambda a: np.interp(a, [-90, -60, 5, 40, 70, 90, 110, 150, 180], [.95, 1.20, 1.10, 1.0, 1.35, 1.6, 1.35, 1.0, .95]))
    for m in (1, -1): q = plate(b, D, (34, 200), (*sorted((m * .004, m * .93)),), S, 'Head', .004, 26, 12, trim=M, rim_=(.009, .0035), dent=.001); [crack(b, q, a, .5, an, .07, .004, D_, 120 + i, .3) for i, (a, an) in enumerate(((.25, 80), (.6, 250)))]
    plate(b, D, (30, 205), (-.055, .055), M, 'Head', .011, 28, 3, rim_=(.004, .003)); plate(b, D, (200, 240), (-.93, .93), S, 'Head', .005, 8, 20, trim=M, rim_=(.008, .003))
    q = plate(b, D, (0, 46), (-.95, .95), K, 'Head', -.012, 9, 24, rim_=None); line(b, q, [(13, -.66), (12, -.34), (11, -.10)], lambda z: .0095 * (1 - .4 * z), G); line(b, q, [(13, .66), (12, .34), (11, .10)], lambda z: .0095 * (1 - .4 * z), G)
    q = plate(b, D, (18, 40), (-.94, .94), M, 'Head', lambda x, t: .010 + .010 * bell(t - .5, .16), 6, 24, rim_=(.007, .003)); rivets(b, q, [(.5, t) for t in (.12, .24, .36, .64, .76, .88)], .006, S)
    for m in (1, -1):
        q = plate(b, D, (lambda t: -66, lambda t, m=m: 5 - 9 * (1 - abs(2 * t - 1)) * 0), (*sorted((m * .004, m * .94)),), S, 'Head', .008, 16, 14, trim=M, rim_=(.009, .0035), dent=.0008)
        for v in (.12, .27, .42): line(b, q, [(-10 - v * 6, m * v), (-46 + v * 22, m * v)], lambda z: .0085 * (1 - .35 * z), G, K)
        p = D.at(8, m * .999); disc(b, p - np.array([m * .006, 0, 0]), (m, 0, 0), .036, .022, M, 'Head', 8); star(b, p + np.array([m * .016, 0, 0]), (m, 0, 0), Z, .028, S, 'Head', 8, .5, .010)
    plate(b, D, (-66, 8), (-.050, .050), M, 'Head', .016, 14, 3, rim_=(.004, .003))


def gearwright(b):
    """Gadgets: brown leather and worn brass, a breathing mask with round lit goggles, hoses, gauges, gears and tools."""
    G = 'glow#ff8210'; L = 'leather#5b4030'; L2 = 'leather2#3d2a20'; B_ = 'trim#c4954a'; S = 'steel#8c8883'; K = 'rubber#231e1b'; T_ = 'leather#46362b'
    b.part = 'legs'; wd.trousers(b, T_, .013, 1.27, .013, loose=.012, frames=24); wd.boots(b, L, L2, 1.10, straps=(1.35, 1.60, 1.93), metal=B_)
    b.part = 'shell'; wd.top(b, 'linen#3a2d25', .007, .30, b.hip + .02, .013, frames=0, neck=.045, foldamp=.002); wd.top(b, L, .019, 1.86, b.hip - .02, .0125, frames=30, gap=.007, wide=.010, foldamp=.007, waistpin=b.hip + .06); jack = b.P[-1]; wd.collar(b, L2, .060, .014, .20, 0)
    b.part = 'hands'; wd.gloves(b, L2, .0032, 1.60); b.stand(); f = Fit(b); T = f.T; neck(b, K); b.part = 'shell'; J = Laid(b, T, jack)
    for m in (1, -1): line(b, J, [(m * 24, 1.545), (m * 30, 1.40), (m * 26, 1.10)], .0050, L2); line(b, J, [(m * 60, 1.52), (m * 56, 1.38), (m * 62, 1.12)], .0050, L2)
    line(b, J, [(180, 1.54), (180, 1.02)], .006, L2); line(b, J, [(138, 1.50), (180, 1.46), (222, 1.50)], .006, L2)
    # chest: laced straps, tubes of light, gauge
    for i, z in enumerate((1.250, 1.205, 1.160)): s = band_of(b, T, z, .024, L2, -75, 75, .006); buckle_on(b, s, .5, B_, None, .030, .032); buckle_on(b, s, .32, B_, None, .022, .026)
    for m in (1, -1): s = strap(b, [T.on(m * 26, 1.585, .02), T.on(m * 27, 1.50, .02), T.on(m * 30, 1.40, .02), T.on(m * 36, 1.28, .02), T.on(m * 44, 1.10, .02)], [b.trunk] + b.cloth('trunk'), .034, L2, None, .005, .004, inward=[-T.nrm(m * 28, z) for z in (1.585, 1.50, 1.40, 1.28, 1.10)]); buckle_on(b, s, .25, B_); buckle_on(b, s, .72, B_)
    q = plate(b, T, (-66, 66), (lambda x: 1.300 + .055 * x * x, lambda x: 1.535 - .030 * bell(x, .5)), L, 'spine_03', .014, 26, 11, rim_=(.008, .0026), bulge=.010, thick=.006); rivets(b, q, round_(q, 9, .05, .05), .0045, B_)
    for m in (1, -1): hose(b, [T.on(m * 78, 1.405, .026), T.on(m * 60, 1.335, .036), T.on(m * 34, 1.312, .040), T.on(4 + m * 9, 1.333, .042)], .0125, K, 'spine_03', ribs=.12); t = T.on(m * 22 + 2, 1.322, .040); lathe(b, t, unit(T.on(4, 1.335, .042) - t), [(.017, -.016), (.020, -.014), (.020, .012), (.015, .020), (0, .020)], B_, 'spine_03', 16)
    hub = T.on(4, 1.335, .036); hn = T.nrm(4, 1.335); gear(b, hub, hn, .034, .012, B_, 'spine_03', 12); disc(b, hub + hn * .010, hn, .013, .010, S, 'spine_03'); lamp(b, hub + hn * .012, hn, .009, .012, B_, G, 'spine_03')
    for i, (u, z, tl) in enumerate(((-12, 1.425, .75), (-24, 1.450, .55), (-34, 1.475, .4))): p = T.on(u, z, .040); n = T.nrm(u, z); d = unit(np.cross(n, [0, 0, 1.]) * -.45 + Z); tube_lamp(b, p, d, .014, .085, B_, G, 'spine_03')
    p = T.on(33, 1.445, .030); n = T.nrm(33, 1.445); gauge(b, p, n, .031, B_, 'linen#d8cfb4', K, 'spine_03'); valve(b, hub + hn * .016, hn, .019, B_, 'spine_03')
    B = belt(b, b.hip + .070, .052, L, B_); belt(b, b.hip + .022, .036, L2, B_, tilt=-.12, lift=.006, buckle=False)
    bag(b, *on_belt(B, 52), (.085, .105, .05), L, B_); bag(b, *on_belt(B, 160), (.13, .10, .06), L, B_); bag(b, *on_belt(B, -52), (.07, .09, .045), L, B_); p, o = on_belt(B, 22); gear(b, p + o * .012 - Z * .055, o, .024, .008, B_, 'pelvis', 10); gear(b, p + o * .016 - Z * .090, o, .017, .007, S, 'pelvis', 9)
    p, o = on_belt(B, 92); holder(b, p, o, L, B_, S); p, o = on_belt(B, -26); wrench(b, p + o * .016 - Z * .10, o, (0.12, 0, 1.), .165, S, {'pelvis': .5, 'thigh_l': .5})
    for i, a in enumerate((-70, -84, -98)): p, o = on_belt(B, a); canister(b, p + o * .022 - Z * .075, Z, .017, .105, B_, S, {'pelvis': .5, 'thigh_l': .5})
    # back: two tanks, a box of works, hoses
    for m in (1, -1): p = T.on(180 - m * 24, 1.36, .050); tank(b, p, Z, .046, .27, B_, S, 'spine_03'); hose(b, [p + Z * .15, p + Z * .20 + [0, -.01, 0], T.on(180 - m * 30, 1.55, .04), np.array([m * .10, .02, 1.63]), np.array([m * .098, -.055, 1.66]), np.array([m * .085, -.085, 1.725])], .0125, K, None, ribs=.14)
    p = T.on(180, 1.36, .038); b.wear(*wd.rbox(p, np.eye(3), (.075, .05, .20), .010, 5), S, layer=False, hemmed=False, own='spine_03'); gear(b, p + [0, .030, .045], (0, 1, 0), .034, .010, B_, 'spine_03', 12); gear(b, p + [.022, .032, -.012], (0, 1, 0), .022, .010, B_, 'spine_03', 10); band_of(b, T, 1.43, .030, L2, 130, 230, .056); band_of(b, T, 1.30, .030, L2, 130, 230, .056)
    for sd in 'lr':
        m = side_of(sd); b.part = 'shell'; c, P = pauldron(b, sd, L, L2, A=.090, B=.085, D=.106, n=3, point=.02, flare=.010, bulge=.008, rim_=(.007, .0022), step=.50); [rivets(b, q, [(.06, .2), (.28, .14), (.5, .12), (.72, .14), (.94, .2)], .0055, B_) for q in P]
        if m < 0: p = c.on(-18, .62, .018); n = c.nrm(-18, .62); gear(b, p, n, .046, .012, B_, P[0].own, 14); disc(b, p + n * .010, n, .017, .009, S, P[0].own); q = c.on(28, .42, .022); gear(b, q, c.nrm(28, .42), .030, .010, B_, P[0].own, 11)
        else: p = c.on(8, .75, .016); n = c.nrm(8, .75); valve(b, p, n, .026, B_, P[0].own)
        fa = f.FA[sd]; b.part = 'hands'; q = vambrace(b, f, sd, L, L2, L2, v=(.030, .240), flare=.006, rim_=(.006, .002)); rivets(b, q, round_(q, 5), .0045, B_)
        for s in (.16, .50, .88): limb_strap(b, f, 'arm_' + sd, 'lowerarm_' + sd, 'hand_' + sd, s, .022, B_ if s != .5 else L2, B_, lift=.011, buckle=s == .5)
        a, z = fa.on(-28, .060, .026), fa.on(-28, .215, .026); d = unit(z - a); tube_lamp(b, (a + z) / 2, d, .0135, .125, B_, G, 'lowerarm_' + sd); hose(b, [a - d * .012, a - d * .05 + fa.nrm(-28, .05) * .022, f.UA[sd].on(-20, .16, .045), f.UA[sd].on(-34, .05, .062), np.array([m * .165, -.105, 1.545])], .0095, B_, None, ribs=.12); hose(b, [z + d * .01, z + d * .035 + fa.nrm(-28, .2) * .010, f.HA[sd].on(-20, .03, .024), f.HA[sd].on(-20, .06, .012)], .006, K, None)
        gauntlet(b, f, sd, B_, L2, lift=.004, thick=.0035, big=1.0, thumb=True); b.part = 'legs'
        q = knee(b, sd, L, B_, wing=0, point=0, A=.070, H=.080, D=.080, bulge=.006); rivets(b, q, round_(q, 4, .12, .12), .0055, B_)
        for s in (.40, .56): limb_strap(b, f, 'leg_' + sd, 'thigh_' + sd, 'calf_' + sd, s, .030, L2, B_)
        g = greave(b, f, sd, L, B_, v=(.070, .325), lift=.006, back=None, rim_=(.006, .002), u=(-62, 62), flare=.004); rivets(b, g, [(.08, .1), (.92, .1), (.08, .5), (.92, .5), (.08, .9), (.92, .9)], .0055, B_); sabaton(b, f, sd, B_, B_, n=0, toe=True, grow=.004); sabaton(b, f, sd, L, L2, n=2, toe=False, grow=.002)
    # breathing mask
    b.part = 'helm'; D = dome([(-80, .108), (-50, .140), (-28, .132), (-8, .124), (14, .122), (34, .126), (60, .130), (90, .130), (130, .134), (172, .132), (-155, .128), (-132, .126), (-105, .106)], W=.098, p=lambda a: np.interp(a, [-60, 10, 60], [.85, .85, .9]))
    for i in range(4): v0, v1 = -.92 + i * .46, -.92 + (i + 1) * .46; plate(b, D, (30, 232), (v0, v1), L, 'Head', .004, 28, 4, rim_=(.004, .0016), bulge=.003, thick=.005)
    for v in (-.46, 0, .46): q = plate(b, D, (30, 215), (v - .055, v + .055), L2, 'Head', .008, 28, 3, rim_=None, thick=.003); rivets(b, q, [(a, .5) for a in np.linspace(.04, .96, 9)], .0045, B_)
    q = plate(b, D, (24, 38), (-.95, .95), B_, 'Head', .008, 4, 24, rim_=(.004, .0016)); rivets(b, q, [(.5, t) for t in np.linspace(.08, .92, 9)], .0045, S); plate(b, D, (-68, 26), (-.94, .94), K, 'Head', .002, 14, 20, rim_=(.006, .002), bulge=.004)
    for m in (1, -1):
        goggle(b, D, 15, m * .36, .036, B_, S, G, K); p = D.on(-34, m * .50, .004); n = unit(D.nrm(-34, m * .50) + [0, 0, -.25]); lathe(b, p, n, [(.024, 0), (.024, .020), (.027, .022), (.027, .032), (.023, .034), (.023, .040), (0, .040)], B_, 'Head', 18); lathe(b, p, n, [(.017, .040), (.017, .043), (0, .043)], K, 'Head', 14); [disc(b, p + n * .041 + (turn(n, k * 60) @ unit(np.cross(n, [1, .2, .1]))) * .010, n, .0032, .004, S, 'Head', 6) for k in range(6)]
        disc(b, D.at(18, m * .999) - np.array([m * .004, 0, 0]), (m, 0, 0), .030, .014, B_, 'Head'); disc(b, D.at(18, m * .999) + np.array([m * .008, 0, 0]), (m, 0, 0), .015, .008, S, 'Head'); strap_v(b, D, m, L2)
    p = D.on(-30, 0, .003); n = unit(D.nrm(-30, 0) + [0, 0, -.1]); lathe(b, p, n, [(.031, 0), (.031, .016), (.034, .018), (.034, .026), (.029, .029), (.029, .026), (0, .024)], B_, 'Head', 20); [b.wear(*wd.rbox(p + n * .027 + Z * k * .010, [np.cross(Z, n), Z, n], (.048 - abs(k) * .008, .004, .004), .0015, 3), S, layer=False, hemmed=False, own='Head') for k in (-2, -1, 0, 1, 2)]
    p = D.on(70, -.62, .002); n = D.nrm(70, -.62); lamp(b, p, unit(n + Z * .6), .013, .034, B_, G, 'Head'); lamp(b, D.on(52, .66, .002), unit(D.nrm(52, .66) + Z), .010, .024, B_, G, 'Head')


def base(b, slim=False):
    """Malik's own coat, vest, gloves, trousers and boots, cut into the same parts, so mixed gear shows mixed. slim: the coat with close
    sleeves and without cuffs, worn when the gauntlets come from a set."""
    J = b.J; hip, knee, chest = b.hip, b.knee, J['spine_03'][2]; b.part = 'legs'; wd.trousers(b, 'denim', .010, 1.27, .012, loose=.006); wd.boots(b, 'leather', 'leather2', 1.16)
    b.part = 'shell'; wd.top(b, 'linen', .007, .30, hip + .02, .013, frames=0, neck=.03, foldamp=.002); V, F = wd.top(b, 'vest', .013, .04, hip - .045, .012, vneck=(chest + .015, .115), frames=0, gap=.005, foldamp=0); wd.buttons(b, V, F, 'metal', .022, hip + .06, chest - .01, 6)
    sk = b.skirt(hip + .17, knee - .03, .028, .085, 9, .018); V, F = wd.top(b, 'coat', .019, 1.80 if slim else 1.88, knee - .02, .0125, sk, .02, front=(.062, .125), vent=hip - .06, frames=44, stiff=20, bend=1.6, gap=.008, wide=-.004 if slim else .008, arm_ease=.012 if slim else .016, waistpin=hip + .05)
    wd.patch(b, V, F, [((0, 0, J['upperarm_l'][2] - .075), (0, 0, -1), None)] + b.sleeve(.40), 'leather', .0035)
    if not slim: wd.cuffs(b, V, F, 'leather', 1.60)
    wd.belt(b, 'leather2', 'metal', hip + .05, .048, bags=((-1.0, (.085, .10, .042)), (2.45, (.11, .085, .05)), (3.75, (.07, .12, .04)), (1.25, (.06, .09, .036)))); wd.baldric(b, 'leather2', 'metal', 1); wd.scarf(b, 'scarf', 2, .027, .27)
    p, n = b.on(-.088, chest + .055); wd.crystal(b, 'crystal', p + n * .009, n, unit(np.array([0, .1, 1.]) - n * n[2]), .017, 'spine_03'); b.part = 'hands'; wd.gloves(b, 'leather2'); b.stand()


from gear_b import resonant, alley, vanta
from gear_c import revenant, frostline, rift
SETS = dict(longsight=longsight, stoneward=stoneward, gearwright=gearwright, resonant=resonant, alley=alley, vanta=vanta, revenant=revenant, frostline=frostline, rift=rift, base=base, slim=lambda b: base(b, True))

if __name__ == '__main__':
    a = sys.argv[sys.argv.index('--') + 1:]; opts = [x for x in a if x.startswith('+')]; a = [x for x in a if not x.startswith('+')]
    for k in a[3:]:
        t0 = time.time(); b = Suit(a[0]); b.hip, b.knee = b.J['pelvis'][2], b.J['calf_l'][2]; SETS[k](b); t1 = time.time(); b.bake(); b.save(a[1], k); t2 = time.time()
        if '+nopic' not in opts: studio(b, os.path.join(a[2], k + '.jpg'), threads=int(next((o[2:] for o in opts if o[1] == 't'), 4)), spp=14, size=(1200, 1080))
        print('DONE', k, 'built %.0f s, baked %.0f s, picture %.0f s' % (t1 - t0, t2 - t1, time.time() - t2))
