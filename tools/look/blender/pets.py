"""Look Revamp: the three pets, each in its growth stages (0 bonded, 1 harmonized, 2 awakened), built on the game's own skeletons.
blender --background --python pets.py -- <folder with .raw bodies> <out folder> <preview.jpg> <glint|hob|skein>"""
import os, sys, math
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from clay import *


def both(f):
    for s in (-1, 1): f(s, 'L' if s < 0 else 'R')


def glint(raw, st):
    m = Model(raw, 11); S = m.soft; g = m.g; hs = (1.46, 1.28, 1.18)[st]; o = A(0, .385, .420); H = lambda x, y, z: o + (A(x, y + .012, z) - o) * hs; h = lambda q: tuple(np.array(q) * hs) if np.ndim(q) else q * hs; fat = (1.24, 1.17, 1.13)[st]; lg = (1.32, 1.28, 1.26)[st]
    S.append(tube([(0, -.26, .262), (0, -.22, .264), (0, -.15, .256), (0, -.05, .236), (0, .07, .234), (0, .17, .248), (0, .235, .268), (0, .27, .285)], np.array([.030, .066, .080, .088, .087, .083, .068, .03]) * fat, 24, (.96, 1.04))); S.append(ball((0, .215, .240), (.066 * fat, .066, .070)))
    S.append(tube([(0, .20, .262), (0, .255, .296), (0, .297, .343), (0, .335, .388), (0, .375, .425)], np.array([.072, .056, .048, .046, .044]) * fat, 20)); T = [(0, -.20, .262), (0, -.30, .250), (0, -.40, .236), (0, -.50, .222), (0, -.60, .213), (0, -.70, .212), (0, -.80, .222)]; S.append(tube(T, np.array([.066, .049, .038, .029, .021, .013, .004]) * fat, 18))

    def limbs(s, n):
        x = .058 * s; S.append(ball((x, .222, .242), (.036 * fat, .048, .056))); S.append(cap((x, .236, .222), (.055 * s, .200, .156), .034 * lg, .029 * lg)); S.append(cap((.055 * s, .198, .158), (.053 * s, .208, .045), .0285 * lg, .0245 * lg)); S.append(ball((.053 * s, .222, .023), (.038, .044, .024)))
        S.append(ball((.062 * s, -.165, .224), (.041 * fat, .066, .072))); S.append(cap((.064 * s, -.16, .200), (.067 * s, -.120, .150), .047 * lg, .034 * lg)); S.append(cap((.067 * s, -.124, .154), (.065 * s, -.204, .074), .031 * lg, .023 * lg)); S.append(cap((.065 * s, -.205, .075), (.063 * s, -.198, .030), .027, .025)); S.append(ball((.063 * s, -.182, .021), (.036, .047, .022)))
        for dx in (-.027, -.009, .009, .027):
            for y, bx, nm in ((.243, .053, 'ForeToe.'), (-.150, .063, 'HindToe.')): S.append(cap((bx * s + dx, y, .018), (bx * s + dx * 1.35, y + .027, .0125), .0145, .0115, 10, 3)); m.put(claw((bx * s + dx * 1.38, y + .031, .0135), (dx * 6, 1, .1), (0, 0, 1), .019 + .004 * st, .0058), CLAW, HORN, near=nm + n)
        S.append(ball(H(.034 * s, .418, .427), h(.033))); S.append(cap(H(.024 * s, .468, .470), H(.058 * s, .418, .487), h(.0095), h(.011)))
        e = H(.0475 * s, .441, .458); out = A(.80 * s, .56, .10); r = (.0255, .0230, .0185)[st] * hs; m.lids(e, out, r, .17, 1.115); m.eye(e, out, r, pupil=((.74, .62, .34)[st], (1.00, .98, .94)[st])); S.append(cap(e + A(-.010 * s, .012, .021) * hs, e + A(.010 * s, -.018, .017) * hs, .0075 * hs, .0085 * hs, 10, 3)); m.put(ball(H(.0105 * s, .508, .4335), h((.0040, .0032, .0028)), 10, 6), MOUTH, WETBLACK, near='Head')
        # crystals of the head, cheeks and shoulders
        k = (.024, .044, .072)[st]
        for i in range((9, 13, 18)[st]): a = i / (8., 12., 17.)[st]; p = H((.006 + .013 * (i % 3) + .026 * a) * s, .447 - .088 * a, .503 - .030 * a ** 2); m.gems(p, (.34 * s + .5 * s * a, -.40 - .5 * a, 1 - .35 * a), .0062 + .004 * st * (1 - a * .5), k * g.uniform(.75, 1.3) * (1.25 - .5 * abs(a - .45)), near='Head', chips=0)
        if st: m.gems(H(.040 * s, .372, .492), (.42 * s, -.85, .55), (0, .0115, .0135)[st] * hs, (0, .082, .128)[st], near='Head', jag=.18); m.fin(H(.052 * s, .400, .440), [(.75 * s, -.25, .85), (.85 * s, -.55, .52), (.88 * s, -.75, .12), (.80 * s, -.80, -.25), (.62 * s, -.80, -.50)], np.array([.060, .072, .070, .056, .040]) * (1, 1, 1.22)[st], 0, near='Head', r=.0030)
        for i in range((2, 5, 9)[st]): a = i * 2.4; m.gems((.066 * s + .012 * math.cos(a) * s, .205 + .030 * math.sin(a), .286 + .010 * math.cos(a * 1.7)), (.8 * s, -.25 + .3 * math.sin(a), .75), .0065 + .0022 * st, (.016, .030, .050)[st] * g.uniform(.7, 1.3), chips=0)
        if st == 2:
            for i in range(11): a = i * .571; p = A(.053 * s, .206, .070) + A(math.cos(a), math.sin(a), 0) * .021; m.gems(p, (math.cos(a), math.sin(a), .95), .0075, g.uniform(.028, .052), near='ForeLower.' + n, chips=0)
            for i in range(7): a = i * .9; p = A(.065 * s, -.200, .080) + A(math.cos(a), math.sin(a), 0) * .018; m.gems(p, (math.cos(a), math.sin(a) - .5, 1.), .0060, g.uniform(.022, .038), near='HindFoot.' + n, chips=0)
        m.wing(s, (.042, .165, .302), (.22, .135, .348), (.465, .190, .356), [(.79, .300, .366), (.775, .120, .350), (.655, .000, .340)], (.040, -.09, .286), ['WingArm.' + n, 'WingFore.' + n, 'WingHand.' + n, 'WingFinger1.' + n, 'WingFinger2.' + n, 'WingFinger3.' + n, 'Chest'])
        if st:
            for i in range((0, 3, 6)[st]): t = (i + .5) / (1, 3, 6)[st]; p = A(.22 * s, .135, .356) * (1 - t) + A(.465 * s, .19, .364) * t; m.gems(p, (0, .55, 1), .0062, g.uniform(.020, .036) * (1, 1, 1.35)[st], near='WingFore.' + n, chips=0)
    both(limbs)
    S.append(ball(H(0, .392, .456), h((.064, .068, .059)))); S.append(cap(H(0, .425, .440), H(0, .483, .428), h(.044), h((.031, .028, .026)[st]), 18, 5, (1, .80))); S.append(ball(H(0, .500, .431), h((.0225, .015, .0145))))
    m.jaw.append(cap(H(0, .412, .408), H(0, .480, .4035), h(.036), h(.0235), 16, 4, (1, .46)))
    n = (18, 22, 26)[st]      # ridge along neck, back and tail
    for i in range(n):
        t = i / (n - 1.); y = .33 - t * 1.08; z = np.interp(y, [-.80, -.6, -.4, -.25, -.1, .1, .22, .28, .33], [.226, .235, .274, .318, .322, .320, .325, .352, .412]); m.gems((0, y, z - .004), (g.uniform(-.12, .12), -.55 if y < .25 else -.8, 1), .0062 + .003 * st * (1 - t * .6), (.018, .032, .046)[st] * (1.1 - .55 * t) * g.uniform(.8, 1.25), chips=0)
    if st == 2:
        for i in range(17): a = i * 2.4; m.gems((0, -.735 - .006 * (i % 3), .216), (math.cos(a), -.35 + .22 * (i % 4), math.sin(a)), .0098, g.uniform(.055, .098), near='Tail8', chips=0)
    p = (0, .3225, .2935); m.burst(p, (0, .86, -.20), (.0135, .0165, .021)[st], (.046, .058, .078)[st], (9, 12, 16)[st], 1.05, GLOW, near='Neck2')      # the lantern stays at the throat

    def sculpt(V, F, N, jaw):
        if jaw: return V
        front = np.clip(-N[:, 2] * 1.2 + np.clip((V[:, 1] - .22) * 9, 0, 1) * N[:, 1] * 1.3 - .25, 0, 1) * np.clip(1.25 - np.abs(V[:, 0]) / .055, 0, 1) * (V[:, 1] < .36); s = (V[:, 1] * .8 + V[:, 2] * np.clip((V[:, 1] - .2) * 12, 0, 1)) * 46; saw = np.abs(np.modf(np.abs(s))[0]); V = V + N * (front * (saw - .4) * .0052)[:, None]; big = fbm(V, 22, 2, 5); return V + N * (big * .0022)[:, None]

    def slots(c, n, jaw):
        if jaw: return np.where(n[:, 2] > .55, MOUTH, BELLY), np.full(len(c), SCALES)
        b = ((-n[:, 2] > .52) & (np.abs(c[:, 0]) < .050)) | ((c[:, 1] > .235) & (c[:, 1] < .36) & (n[:, 1] - n[:, 2] > .75) & (np.abs(n[:, 0]) < .58)); return np.where(b, BELLY, HIDE), np.full(len(c), SCALES)
    return m, dict(want=11500, sculpt=sculpt, slots=slots, vox=.0052, fill=1.1, soft=3)


def hob(raw, st):
    m = Model(raw, 23); S = m.soft; g = m.g; k2 = (1., 1.05, 1.1)[st]
    S.append(tube([(0, -.60, .37), (0, -.52, .37), (0, -.40, .36), (0, -.15, .345), (0, .15, .35), (0, .38, .37), (0, .50, .39), (0, .58, .41)], [.09, .19, .25, .285, .285, .25, .19, .09], 26, (1.02, .80))); S.append(tube([(0, .40, .40), (0, .56, .435), (0, .70, .455)], [.19, .165, .135], 20))
    S.append(ball((0, .765, .470), (.130, .130, .098))); S.append(cap((0, .80, .455), (0, .925, .425), .104, .080, 20, 5, (1, .82))); S.append(ball((0, .985, .418), (.060, .046, .047))); m.jaw.append(cap((0, .79, .385), (0, .945, .372), .092, .062, 18, 4, (1, .42)))
    S.append(tube([(0, -.46, .38), (0, -.60, .385), (0, -.76, .362), (0, -.93, .336), (0, -1.10, .316), (0, -1.28, .302), (0, -1.46, .304)], [.19, .145, .112, .084, .056, .032, .008], 18, (1, .88)))

    def limbs(s, n):
        S.append(ball((.215 * s, .455, .33), (.105, .125, .135))); S.append(cap((.232 * s, .465, .29), (.287 * s, .410, .195), .100, .084)); S.append(cap((.287 * s, .408, .20), (.302 * s, .402, .07), .083, .074)); S.append(ball((.302 * s, .425, .046), (.088, .100, .047)))
        S.append(ball((.215 * s, -.365, .30), (.108, .145, .145))); S.append(cap((.238 * s, -.345, .26), (.300 * s, -.290, .175), .108, .084)); S.append(cap((.300 * s, -.292, .18), (.318 * s, -.340, .07), .080, .070)); S.append(ball((.320 * s, -.318, .046), (.084, .097, .047)))
        for dx in (-.060, -.021, .021, .060):
            for y, bx, nm in ((.475, .302, 'ForeToe.'), (-.265, .320, 'HindToe.')): S.append(cap((bx * s + dx, y - abs(dx) * .4, .034), (bx * s + dx * 1.2, y + .036 - abs(dx) * .4, .026), .028, .022, 12, 3)); m.put(claw((bx * s + dx * 1.22, y + .046 - abs(dx) * .4, .029), (dx * 3, 1, .05), (0, 0, 1), .052, .0175), CLAW, HORN, near=nm + n)
        S.append(ball((.074 * s, .815, .432), .062)); S.append(cap((.038 * s, .905, .497), (.104 * s, .790, .528), .024, .030)); e = A(.092 * s, .872, .468); out = A(.82 * s, .55, .06); m.lids(e, out, .0215, .34, 1.24); m.eye(e, out, .0215, pupil=(.34, 1.0)); m.put(ball((.026 * s, 1.022, .432), (.010, .008, .007), 10, 6), MOUTH, WETBLACK, near='Head')
        for i, (x, y, z, L) in enumerate(((.105, .720, .535, .085), (.128, .755, .490, .070), (.128, .790, .430, .055), (.070, .690, .560, .070))): m.put(claw((x * s, y, z), (.62 * s, -.62, .50 - i * .12), (0, 0, -1), L * k2, .021, 8, .25), CLAW, HORN, near='Head')
        if st == 2:      # armour on shoulder, forearm and thigh
            for i, (x, y, z, w, nm) in enumerate(((.315, .47, .345, .13, 'ForeUpper.'), (.345, .43, .255, .11, 'ForeUpper.'), (.372, .425, .165, .095, 'ForeLower.'), (.372, .42, .100, .08, 'ForeLower.'), (.325, -.36, .32, .14, 'HindUpper.'), (.375, -.30, .20, .10, 'HindLower.'))): m.put(plate((x * s, y, z), (s, .25, .30), (0, -.5, .9), w, w * 1.15, .012, .034, g), HIDE, STONE, near=nm + n)
    both(limbs)
    # the shell: a glowing under-shell with rows of overlapping keeled plates
    bell = lambda v: np.sin(np.pi * np.clip(.075 + .85 * v, 0, 1)) ** .52
    def dome(v, th, up=0.): y = .60 - 1.24 * v; q = bell(v); return A((.372 * q + up) * math.sin(th), y, .365 + (.325 * q + up) * math.cos(th) * (1 if math.cos(th) > 0 else .55))
    vs = np.linspace(0, 1, 29); ts = np.linspace(-1.92, 1.92, 41); G = np.array([[dome(v, t, -.004) for t in ts] for v in vs]); V = G.reshape(-1, 3); n = len(ts); F = np.array([f for i in range(len(vs) - 1) for j in range(n - 1) for f in ((i * n + j, i * n + j + 1, (i + 1) * n + j + 1), (i * n + j, (i + 1) * n + j + 1, (i + 1) * n + j))]); c = V[F].mean(1); N = W.normals(V, F)
    if (N[:, 2].mean()) < 0: F = F[:, ::-1]
    hot = (np.abs(c[:, 0]) < (.15, .25, .60)[st]) & (c[:, 1] > (-.32, -.45, -.9)[st]) & (c[:, 1] < (.34, .45, .9)[st]) & (c[:, 2] > .4)
    for q, sl, kd in ((hot, GLOW, MOLTEN), (~hot, HIDE, STONE)):
        v, f = W.keep(V, F, q); t_, w_ = B.onto(m.src, v); m.put((v, f), sl, kd, wt=(m.r['W'][t_] * w_[:, :, None]).sum(1))
    rows = 9
    for i in range(rows):
        v = (i + .5) / rows; cnt = 7 if i % 2 else 8; a = 1.74 * (.72 + .28 * bell(v))
        for j in range(cnt):
            th = -a + 2 * a * (j + .5) / cnt; p = dome(v, th, .010); no = unit(A(math.sin(th) * 1.0, (.5 - v) * .5, math.cos(th) * 1.05)); w = 2 * a * .372 * bell(v) / cnt * (1.04, 1.02, .99)[st]; m.put(plate(p, no, (0, -1, .18), w * g.uniform(.97, 1.04), 1.24 / rows * 1.42, .018, (.026 + .046 * max(0, math.cos(th)) ** 2) * (.62, .92, 1.30)[st] * g.uniform(.8, 1.2), g), HIDE, STONE)
    for i, (x, y, z, w, no) in enumerate(((0, .885, .535, .085, (0, .45, 1)), (.066, .845, .548, .085, (.35, .2, 1)), (-.066, .845, .548, .085, (-.35, .2, 1)), (0, .800, .570, .095, (0, 0, 1)), (.075, .765, .560, .09, (.45, -.1, 1)), (-.075, .765, .560, .09, (-.45, -.1, 1)), (0, .725, .572, .10, (0, -.2, 1)), (0, .965, .470, .075, (0, .8, 1)))): m.put(plate((x, y, z), no, (0, -1, .2), w, w * 1.12, .011, .022 * k2, g), HIDE, STONE, near='Head')
    for i in range(9): a = -1.35 + 2.7 * i / 8; m.put(plate((.175 * math.sin(a), .585, .425 + .150 * math.cos(a)), (math.sin(a), .55, math.cos(a)), (math.sin(a) * .5, -.8, math.cos(a) * .9), .085, .115, .012, .035 * k2, g), HIDE, STONE, near='Neck1')
    for i in range(7):
        y = -.68 - i * .108; z = np.interp(-y, [.6, .76, .93, 1.1, 1.28, 1.46], [.385, .362, .336, .316, .302, .304]); r = np.interp(-y, [.6, .76, .93, 1.1, 1.28, 1.46], [.145, .112, .084, .056, .032, .008])
        for a in (-1.05, 0, 1.05): m.put(plate((r * 1.02 * math.sin(a), y, z + r * .90 * math.cos(a)), (math.sin(a), 0, math.cos(a)), (0, -1, .15), max(.03, r * 1.05), .125, .009, (.030 if a == 0 else .018) * (1 - i * .09), g), HIDE, STONE)
    if st:
        for s in (-1, 1):
            for i, (v, th) in enumerate(((.22, .72), (.36, .84), (.50, .88), (.64, .84), (.78, .74)) + (((.30, .32), (.46, .36), (.62, .34)) if st == 2 else ())):
                p = dome(v, th * s, .020); no = unit(A(math.sin(th * s), 0, math.cos(th)) + A(0, 0, .35)); q = np.linspace(0, 1, 5)[:, None]; R = .036 * (1 if th > .5 else .8); m.put(tube(np.concatenate([p + no * .058 * q, p + no * (.058 - .03 * q[1:])]), np.concatenate([R * (1.15 - .35 * q[:, 0]), R * (.62 - .1 * q[1:, 0])]), 11, ends=False), HIDE, STONE, smooth=False)
                for j in range(4): a = j * 1.571 + i; u, w, d = frame(no); m.gems(p + no * .022 + (u * math.cos(a) + w * math.sin(a)) * R * .30, no + (u * math.cos(a) + w * math.sin(a)) * .3, .0105, g.uniform(.046, .070) * (1, 1, 1.2)[st], GLOW, chips=0)
    if st == 2:      # the kiln crown
        for i in range(15): a = -1.5 + 3.0 * i / 14; m.gems((.128 * math.sin(a), .735 - .03 * math.cos(a), .475 + .092 * math.cos(a)), (math.sin(a) * .75, -.35 + .1 * (i % 3), math.cos(a) * .9 + .25), .0165 * g.uniform(.85, 1.2), (.105 + .075 * math.cos(a) ** 2) * g.uniform(.75, 1.15), GLOW, near='Head', jag=.2)

    def sculpt(V, F, N, jaw):
        if jaw: return V
        a, c, o_, cen = B.worley(V, 17, 4); wr = np.sin(V[:, 2] * 150 + fbm(V, 9, 2, 3) * 5) * np.clip((.30 - V[:, 2]) * 8, 0, 1) * (np.abs(V[:, 0]) > .17); return V + N * (-np.clip(1 - (c - a) * 4, 0, 1) ** 2 * .0065 + fbm(V, 7, 3, 9) * .008 + wr * .0026)[:, None]

    def slots(c, n, jaw):
        if jaw: return np.where(n[:, 2] > .55, MOUTH, BELLY), np.full(len(c), SCALES)
        leg = (np.abs(c[:, 0]) > .17) & (c[:, 2] < .215) & (c[:, 2] > .06) & (st == 2); b = (-n[:, 2] > .45) & (np.abs(c[:, 0]) < .19); return np.where(leg, GLOW, np.where(b, BELLY, HIDE)), np.where(leg, CRACKED, SCALES)
    return m, dict(want=9000, sculpt=sculpt, slots=slots, fill=1.2)


def skein(raw, st):
    m = Model(raw, 37); S = m.soft; g = m.g; f = (.92, 1., 1.08)[st]
    B_ = [(0, .275, .325), (0, .235, .306), (0, .17, .294), (0, .06, .296), (0, -.08, .306), (0, -.20, .304), (0, -.31, .282), (0, -.45, .250), (0, -.60, .226), (0, -.78, .206), (0, -.95, .200), (0, -1.10, .200), (0, -1.20, .200)]; S.append(tube(B_, np.array([.030, .058, .070, .064, .050, .046, .042, .036, .030, .022, .015, .009, .003]) * f, 20, (.92, 1.06)))
    S.append(tube([(0, .215, .305), (0, .272, .352), (0, .322, .404), (0, .368, .450), (0, .402, .476)], np.array([.056, .042, .035, .033, .033]) * f, 16)); H = lambda x, y, z: A(0, .41, .48) + (A(x, y, z) - A(0, .41, .48)) * (1.18, 1.15, 1.2)[st]; q = (1.18, 1.15, 1.2)[st]
    S.append(ball(H(0, .412, .487), np.array((.037, .046, .033)) * q)); S.append(cap(H(0, .440, .482), H(0, .528, .4635), .0290 * q, .0135 * q, 16, 4, (1, .80))); S.append(ball(H(0, .533, .466), np.array((.0115, .010, .0085)) * q)); m.jaw.append(cap(H(0, .432, .4635), H(0, .518, .4530), .0215 * q, .0105 * q, 14, 4, (1, .46)))

    def side(s, n):
        S.append(ball(H(.022 * s, .425, .478), .021 * q)); S.append(cap(H(.014 * s, .474, .496), H(.034 * s, .424, .508), .0062 * q, .0078 * q)); e = H(.0265 * s, .446, .4905); out = A(.84 * s, .50, .10); r = (.0140, .0125, .0118)[st] * q; m.lids(e, out, r, .32, 1.18); m.eye(e, out, r, pupil=((.55, .42, .34)[st], 1.0)); m.put(ball(H(.0060 * s, .5395, .4690), (.0028, .0022, .0020), 8, 5), MOUTH, WETBLACK, near='Head')
        L = (.055, .080, .105)[st]      # swept crest with skin between the spines
        m.fin(np.array([H(.012 * s, .428, .515), H(.022 * s, .408, .512), H(.030 * s, .394, .500), H(.034 * s, .392, .482), H(.030 * s, .396, .466)]), [(.10 * s, -.90, .75), (.30 * s, -1., .52), (.55 * s, -1., .28), (.70 * s, -1., 0), (.62 * s, -1., -.35)], np.array([1.15, 1.2, 1.05, .85, .60]) * L, 0, near='Head', r=.0030, spine=CRYSTAL)
        for i in range((3, 6, 10)[st]): t = i / (2., 5., 9.)[st]; m.gems(H((.008 + .022 * t) * s, .462 - .075 * t, .505 + .012 * math.sin(t * 3)), (.25 * s + .4 * s * t, -.9, .8 - .3 * t), .0042 + .0015 * st, (.016, .026, .046)[st] * g.uniform(.8, 1.3), near='Head', chips=0)
        if st:      # antennae
            t = np.linspace(0, 1, 12)[:, None]; P = H(.016 * s, .440, .512) + A(.35 * s, .05, 1) * .155 * t + A(.10 * s, -.75, -.25) * .150 * t ** 2.2; m.put(tube(P, .0044 * (1 - t[:, 0] * .8), 7), CRYSTAL, HORN, near='Head'); m.put(ball(P[-1], .0062, 10, 6), GLOW, LIGHT, near='Head')
        m.wing(s, (.044, .222, .318), (.28, .175, .350), (.64, .250, .344), [(1.08, .410, .342), (1.05, .165, .336), (.900, -.010, .322)], (.034, -.13, .304), ['WingArm.' + n, 'WingFore.' + n, 'WingHand.' + n, 'WingFinger1.' + n, 'WingFinger2.' + n, 'WingFinger3.' + n, 'Chest'], (.021, .015, .011, .0080), .20)
        # fins where hind legs would be, streaming back
        m.fin(np.array([(.034 * s, -.12, .292), (.036 * s, -.145, .286), (.036 * s, -.17, .280), (.034 * s, -.195, .280)]), [(.95 * s, -.55, -.55), (.80 * s, -.90, -.55), (.55 * s, -1.1, -.50), (.30 * s, -1.2, -.35)], np.array([.115, .165, .175, .120]) * (.95, 1.05, 1.2)[st], 0, near='HindUpper.' + n, r=.0040)
        if st == 2: m.fin(np.array([(.026 * s, -.42, .252), (.026 * s, -.45, .247), (.024 * s, -.48, .243)]), [(.9 * s, -.7, -.45), (.7 * s, -1., -.45), (.4 * s, -1.2, -.3)], [.085, .115, .095], 0, near='Tail3', r=.0032)
        m.fin(np.array([(.004 * s, -1.03, .200), (.005 * s, -1.05, .200), (.005 * s, -1.07, .200), (.004 * s, -1.09, .200)]), [(.95 * s, -.75, .12), (.80 * s, -1.0, .10), (.45 * s, -1.2, .05), (.12 * s, -1.0, 0)], np.array([.150, .220, .205, .110]) * (.8, 1., 1.25)[st], 0, near='Tail9', r=.0036)
        if st == 2:
            for i, (a, b, bn) in enumerate((((.86, .335, .348), (1.10, .425, .350), 'WingFinger1.'), ((1.08, .41, .345), (1.16, .30, .365), 'WingFinger1.'), ((1.08, .41, .345), (1.05, .54, .37), 'WingFinger1.'), ((.88, .20, .345), (1.10, .16, .345), 'WingFinger2.'), ((1.05, .165, .34), (1.13, .06, .36), 'WingFinger2.'), ((.80, .06, .335), (.95, -.04, .33), 'WingFinger3.'))): m.bolt((a[0] * s, a[1], a[2] + .006), (b[0] * s, b[1], b[2] + .006), .0030, wt=bn + n, group=i)
        if st:
            for i, (tip, bn) in enumerate((((.98, .37, .346), 'WingFinger1.'), ((.94, .17, .342), 'WingFinger2.'), ((.82, .03, .330), 'WingFinger3.'), ((.50, .06, .322), 'WingFore.'))): m.bolt((.62 * s, .235, .350), (tip[0] * s, tip[1], tip[2] + .004), .0021, wt=bn + n, bend=.035, kind=LIGHT)
    both(side)
    ns = 15; ys = np.linspace(.33, -.92, ns); zs = np.interp(ys, [-1.1, -.95, -.78, -.6, -.45, -.31, -.2, -.08, .06, .17, .25, .33], [.206, .213, .226, .253, .283, .321, .347, .355, .360, .366, .385, .437])
    m.fin(np.stack([0 * ys, ys, zs - .005], 1), [(0, -1.1, .75)] * ns, (.034 + .030 * np.sin(np.linspace(.15, 1, ns) * math.pi)) * (.9, 1.1, 1.4)[st], 0, r=.0028, spine=CRYSTAL, sag=.30)
    if st == 2:
        for i in range(9): y = .30 - i * .055; m.gems((0, y, np.interp(y, [-.2, .06, .17, .25, .33], [.347, .360, .366, .385, .437]) - .004), (g.uniform(-.2, .2), -.8, 1), .0085, g.uniform(.045, .072), chips=0)
    if st:
        for i, y in enumerate((-.50, -.58, -.66, -.90, -.96) if st == 1 else (-.48, -.56, -.64, -.86, -.93, -1.0)): m.ringlet((0, y, np.interp(y, [-1.1, -.95, -.78, -.6, -.45], [.2, .2, .206, .226, .25])), (g.uniform(-.15, .15), 1, g.uniform(-.25, .05)), np.interp(y, [-1.1, -.45], [.026, .058]) * (1, 1, 1.15)[st], .0026, near='Tail%d' % min(9, 3 + i if i < 3 else 5 + i))
    if st == 2: c = H(0, .405, .585); m.ringlet(c, (.10, -.12, 1), .066, .0034, near='Head'); m.ringlet(c + A(0, 0, .006), (-.14, .08, 1), .072, .0018, near='Head'); m.ringlet(c - A(0, 0, .006), (.05, .16, 1), .061, .0018, near='Head')

    def sculpt(V, F, N, jaw):
        if jaw: return V
        b = np.clip(-N[:, 2] * 1.3 - .3, 0, 1) * (V[:, 1] < .30); saw = np.abs(np.modf(np.abs(V[:, 1] * 44))[0]); rib = np.sin(V[:, 1] * 150) * np.clip(np.abs(N[:, 0]) * 1.4 - .5, 0, 1) * (V[:, 1] > -.05) * (V[:, 1] < .22); return V + N * (b * (saw - .4) * .0042 + rib * .0010 + fbm(V, 24, 2, 5) * .0014)[:, None]

    def slots(c, n, jaw):
        if jaw: return np.where(n[:, 2] > .55, MOUTH, BELLY), np.full(len(c), SCALES)
        return np.where((-n[:, 2] > .50) | ((c[:, 1] > .24) & (c[:, 1] < .39) & (n[:, 1] - n[:, 2] > .8) & (np.abs(n[:, 0]) < .55)), BELLY, HIDE), np.full(len(c), SCALES)
    return m, dict(want=8500, sculpt=sculpt, slots=slots)


KEYS = dict(glint=('quartz_guide', glint, {HIDE: (.60, .66, .72), BELLY: (.74, .72, .72), CRYSTAL: (.62, .86, .95), GLOW: (.25, .85, 1.), CLAW: (.62, .60, .62), MEMBRANE: (.66, .56, .56), MOUTH: (.35, .16, .17), 'scale': 105}),
            hob=('ash_warden', hob, {HIDE: (.24, .19, .15), BELLY: (.20, .16, .13), CRYSTAL: (.75, .35, .12), GLOW: (1., .33, .05), CLAW: (.20, .16, .13), MEMBRANE: (.3, .2, .2), MOUTH: (.12, .05, .04), 'scale': 34}),
            skein=('storm_skimmer', skein, {HIDE: (.16, .25, .36), BELLY: (.34, .46, .56), CRYSTAL: (.30, .70, .86), GLOW: (.18, .80, 1.), CLAW: (.16, .24, .34), MEMBRANE: (.16, .46, .56), MOUTH: (.10, .05, .08), 'scale': 90}))
if __name__ == '__main__':
    raw, out, prev, who = sys.argv[sys.argv.index('--') + 1:][:4]; key, fn, look = KEYS[who]; made = []
    for st in range(3):
        bpy.ops.wm.read_factory_settings(use_empty=True); m, kw = fn(os.path.join(raw, 'pet_%s_1.raw' % key), st); L = m.finish(os.path.join(out, 'pet_%s_%d.bytes' % (key, st)), **kw); made.append(L)
        if st == 2: import shutil; shutil.copyfile(os.path.join(out, 'pet_%s_2.bytes' % key), os.path.join(out, 'pet_%s_3.bytes' % key))
    show(made, prev, look)
