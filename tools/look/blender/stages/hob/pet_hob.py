"""Run 6: HOB, the ashshell warden, in four stages (0 baby, 1 junior, 2 senior, 3 master) and its sire.
A low, broad four legged beast under a high dome of stone plates with molten seams. Every part is placed from the
bones of the stage it is made for; k is the size of the stage (1 = junior).
blender -b --factory-startup -t 4 -P pet_hob.py -- <raw folder> <out folder> <picture folder> [0 1 2 3 | sire | pics]"""
import sys, os, math, json, pickle
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, os.path.dirname(HERE))
import numpy as np
import bpy, stage_raw
pets = stage_raw.hook()
from clay import *
import clay
claw = pets.claw
WANT = (3800, 6000, 8500, 11500)


def both(f):
    for s in (-1, 1): f(s, 'L' if s < 0 else 'R')


def build(raw, st):
    m = pets.Pet(raw, 23 + st); b = m.b; S = m.soft; g = m.g; k = float(b['Head'][1] - b['Pelvis'][1]) / 1.34
    J = lambda bone, x=0, y=0, z=0: b[bone] + k * A(x, y, z)
    hs = (1.55, 1.30, 1.25, 1.25)[st]; lf = (1.22, 1.0, 1.05, 1.10)[st]; big = (1.0, 1.15, 1.3, 1.5)[st]; fine = (1., 1., 1.25, 1.5)[st]
    Pv, C, Hd = b['Pelvis'], b['Chest'], b['Head']
    # ---- the soft body under the shell
    S.append(tube([J('Pelvis', 0, -.36, .08), J('Pelvis', 0, -.26, .07), J('Pelvis', 0, -.08, .05), J('Root', 0, 0, -.04), J('Chest', 0, -.12, 0), J('Chest', 0, .10, .01), J('Chest', 0, .22, .04)], np.array([.10, .24, .33, .40, .38, .30, .20]) * k, 26, (1.3, .78)))
    S.append(tube([J('Chest', 0, 0, .04), J('Neck1', 0, .08, 0), J('Neck2', 0, .04, -.01), J('Head', 0, -.02, -.01)], np.array([.27, .24, .215, .195]) * k * (1.08 if st == 0 else 1), 20))
    tl = [J('Pelvis', 0, -.20, .09)] + [b['Tail%d' % i] for i in range(1, 7)]; tl.append(tl[-1] + (tl[-1] - tl[-2]) * 1.4); tr = [.24, .20, .16, .125, .095, .068, .042, .008]
    if st == 0: tl = tl[:6]; tr = [.24, .19, .14, .10, .06, .01]
    S.append(tube(tl, np.array(tr) * k, 18, (1, .88)))
    # ---- the head: a blunt beaked skull
    H = lambda x, y, z: Hd + A(x, y, z) * hs * k; h = lambda q: np.array(q, float) * hs * k
    S.append(ball(H(0, .02, 0), h((.20, .20, .16)))); ny = .72 if st == 0 else 1.; S.append(cap(H(0, .08, -.02), H(0, .27 * ny, -.07), h(.165), h(.125 if st else .14), 20, 5, (1, .82))); S.append(ball(H(0, .345 * ny, -.08), h((.10, .075, .078))))
    m.jaw.append(cap(H(0, .06, -.13), H(0, .30 * ny, -.155), h(.145), h(.10), 18, 4, (1, .42)))

    def limbs(s, n):
        Sc, U, Lw, Ft = (b[x + n] for x in ('Scapula.', 'ForeUpper.', 'ForeLower.', 'ForeFoot.'))
        S.append(ball((U + Sc) / 2 + k * A(.01 * s, 0, -.02), k * lf * A(.15, .18, .19))); S.append(cap(U + k * A(0, 0, .03), Lw, .185 * k * lf, .16 * k * lf)); S.append(cap(Lw, Ft + k * A(0, 0, .02), .15 * k * lf, .145 * k * lf)); S.append(ball(A(Ft[0], Ft[1] + .03 * k, .08 * k), k * A(.165, .18, .082) * lf))
        HU, HL, HF = (b[x + n] for x in ('HindUpper.', 'HindLower.', 'HindFoot.'))
        S.append(ball(HU + k * A(-.04 * s, 0, .03), k * lf * A(.16, .20, .20))); S.append(cap(HU, HL, .19 * k * lf, .16 * k * lf)); S.append(cap(HL, HF + k * A(0, 0, .0), .15 * k * lf, .14 * k * lf)); S.append(ball(A(HF[0], HF[1] + .05 * k, .08 * k), k * A(.16, .175, .082) * lf))
        for dx in (-.11, -.038, .038, .11):
            for F_, ty, nm in ((Ft, Ft[1] + .10 * k, 'ForeToe.'), (HF, HF[1] + .12 * k, 'HindToe.')):
                d = dx * k * lf; q = abs(d) * .4; S.append(cap((F_[0] + d, ty - q, .05 * k), (F_[0] + d * 1.2, ty + .055 * k - q, .038 * k), .048 * k * lf, .038 * k * lf, 12, 3))
                m.put(claw((F_[0] + d * 1.22, ty + .068 * k - q, .042 * k), (dx * 3, 1, .05), (0, 0, 1), (.05 if st == 0 else .09) * k, .032 * k), CLAW, HORN, near=nm + n)
        # the face
        S.append(ball(H(.12 * s, .09, -.03), h(.10)))
        if st: S.append(cap(H(.055 * s, .24, .075), H(.165 * s, .04, .125), h(.038), h(.050)))
        else: S.append(cap(H(.06 * s, .22, .085), H(.15 * s, .08, .12), h(.026), h(.030)))
        er = (.060, .040, .034, .030)[st]; e = H(.148 * s, .175, (.02, .03, .03, .03)[st]); out = A(.80 * s, .58, .08); m.lids(e, out, er * hs * k, .30, 1.20); m.eye(e, out, er * hs * k, pupil=((.66, 1.08) if st == 0 else (.38, 1.0)))
        m.put(ball(H(.042 * s, .405 * (.72 if st == 0 else 1), -.055), h((.014, .011, .010)), 8, 5), MOUTH, WETBLACK, near='Head')
        hl = (.45, 1., 1.1, 1.25)[st]      # cheek horns
        for i, (x, y, z, L) in enumerate(((.15, -.065, .095, .12), (.185, -.015, .03, .10), (.185, .035, -.06, .08), (.10, -.11, .13, .10))[:(2, 4, 4, 4)[st]]): m.put(claw(H(x * s, y, z), (.62 * s, -.62, .50 - i * .12), (0, 0, -1), L * hl * hs * k, .030 * hs * k, 8, .25), CLAW, HORN, near='Head')
        if st >= 2:      # armour on shoulder, forearm and thigh
            segs = (((U + Sc) / 2, U, .17, 'ForeUpper.'), (U, Lw, .15, 'ForeUpper.'), (Lw, Ft, .125, 'ForeLower.'), (HU + k * A(0, 0, .12), HU, .19, 'HindUpper.'), (HU, HL, .15, 'HindUpper.'), (HL, HF, .12, 'HindLower.'))
            for a_, b_, r_, nm in segs:
                cnt = 1 if st == 2 else 2
                for j in range(cnt):
                    for side_a in ((0.,) if st == 2 else (-.7, .5)):
                        t = (j + .5) / cnt; c = a_ * (1 - t) + b_ * t; no = unit(A(s * math.cos(side_a), math.sin(side_a) * .9 + .15, .25)); w = r_ * k * lf * (1.35 if st == 2 else 1.0); m.put(plate(c + no * r_ * k * lf * .93, no, (0, -.4, .9), w, w * 1.15 / cnt ** .4, .016 * k, .045 * k, g), HIDE, STONE, near=nm + n)
        if st == 3:      # fists of rock: heavy knuckle plates round the fore foot and wrist
            for i in range(5): a = -1.3 + i * .65; no = unit(A(math.sin(a) * .9 + s * .25, math.cos(a), .35)); c = A(Ft[0], Ft[1] + .03 * k, .10 * k) + no * .135 * k * lf; m.put(plate(c, no, (0, 0, 1), .13 * k, .13 * k, .028 * k, .05 * k, g), HIDE, STONE, near='ForeFoot.' + n)
            for i in range(4): a = -1.2 + i * .8; no = unit(A(math.sin(a) * .9 + s * .3, math.cos(a), .1)); c = (Lw * .35 + Ft * .65) + no * .12 * k * lf; m.put(plate(c, no, (0, 0, 1), .12 * k, .14 * k, .024 * k, .05 * k, g), HIDE, STONE, near='ForeLower.' + n)
    both(limbs)
    # ---- the shell
    yf = C[1] + (.25, .30, .30, .30)[st] * k; yb = Pv[1] - (.30, .38, .38, .38)[st] * k; Ld = yf - yb; z0 = (.44, .50, .50, .50)[st] * k; wd = (.58, .57, .60, .61)[st] * k; hd = (.68, .58, .60, .62)[st] * k
    bell = lambda v: np.sin(np.pi * np.clip(.075 + .85 * v, 0, 1)) ** .52

    def dome(v, th, up=0.): q = bell(v); return A((wd * q + up) * math.sin(th), yf - Ld * v, z0 + (hd * q + up) * math.cos(th) * (1 if math.cos(th) > 0 else .95))
    seat = None
    if st >= 2:
        vs_ = (.07, .05)[st - 2]; ys = yf - Ld * vs_; q = bell(vs_); top = z0 + hd * q; xl = .46; zl = z0 + hd * q * math.sqrt(max(0, 1 - ((xl + .10) / (wd * q)) ** 2)) + .03; zs = zl + .72; seat = (ys, zs, zl, xl)
    nv = (10, 13, 16, 20)[st]; nt = (15, 19, 23, 27)[st]; vs = np.linspace(0, 1, nv); ts = np.linspace(-2.0, 2.0, nt); G = np.array([[dome(v, t, -.005 * k) for t in ts] for v in vs]); e0 = (G[0] - A(0, yf, z0)) * .25 + A(0, yf + .05 * Ld, z0 + .05 * k); e1 = (G[-1] - A(0, yb, z0)) * .25 + A(0, yb - .05 * Ld, z0 + .05 * k); G = np.concatenate([[e0], G, [e1]]); vs = np.concatenate([[0], vs, [1]]); V = G.reshape(-1, 3); n = len(ts)
    F = np.array([f for i in range(len(vs) - 1) for j in range(n - 1) for f in ((i * n + j, i * n + j + 1, (i + 1) * n + j + 1), (i * n + j, (i + 1) * n + j + 1, (i + 1) * n + j))]); c = V[F].mean(1); N = W.normals(V, F)
    if (N[:, 2].mean()) < 0: F = F[:, ::-1]
    hot = (np.abs(c[:, 0]) < (.14, .34, .50, .75)[st] * k) & (c[:, 1] > yb + (.45, .25, .15, .05)[st] * Ld) & (c[:, 1] < yf - (.30, .15, .12, .04)[st] * Ld) & (c[:, 2] > z0 + (.10 if st < 3 else -.02) * k) & ~((np.abs(c[:, 1] - (seat[0] if seat else 0)) < .95) & (np.abs(c[:, 0]) < .85) & (seat is not None))
    for q, sl, kd in ((hot, GLOW, MOLTEN), (~hot, HIDE, STONE)):
        if not q.any(): continue
        v, f = W.keep(V, F, q); t_, w_ = B.onto(m.src, v); m.put((v, f), sl, kd, wt=(m.r['W'][t_] * w_[:, :, None]).sum(1))
    rows = (6, 9, 12, 15)[st]; c0 = (5, 7, 9, 11)[st]; pk = (.45, .85, 1.05, 1.30)[st]
    for i in range(rows):
        v = (i + .5) / rows; cnt = c0 if i % 2 else c0 + 1; a = 1.90 * (.72 + .28 * bell(v))
        for j in range(cnt):
            th = -a + 2 * a * (j + .5) / cnt; p = dome(v, th, .012 * k)
            if seat and abs(p[0]) < seat[3] + .30 and abs(p[1] - seat[0] - .03) < .85 and p[2] > seat[2] - .30: continue
            no = unit(A(math.sin(th) * 1.0, (.5 - v) * .5, math.cos(th) * 1.05)); w = 2 * a * wd * bell(v) / cnt * (1.06, 1.01, .985, .99)[st]
            m.put(plate(p, no, (0, -1, .18), w * g.uniform(.97, 1.04), Ld / rows * (1.62, 1.55, 1.48, 1.5)[st], .022 * k * (9 / rows) ** .5, (.034 + .060 * max(0, math.cos(th)) ** 2) * k * (9 / rows) ** .5 * pk * g.uniform(.8, 1.2), g), HIDE, STONE)
    # brow and skull plates, the collar round the neck, plates down the tail
    for i, (x, y, z, w, no) in enumerate(((0, .26, .10, .12, (0, .45, 1)), (.09, .20, .135, .12, (.35, .2, 1)), (-.09, .20, .135, .12, (-.35, .2, 1)), (0, .13, .165, .14, (0, 0, 1)), (.11, .07, .15, .13, (.45, -.1, 1)), (-.11, .07, .15, .13, (-.45, -.1, 1)), (0, .0, .165, .15, (0, -.2, 1)), (0, .36, .0, .10, (0, .8, 1)))):
        if st == 0 and i in (1, 2, 7): continue
        m.put(plate(H(x, y, z), no, (0, -1, .2), w * hs * k, w * 1.12 * hs * k, .015 * k, (.012, .03, .034, .04)[st] * k, g), HIDE, STONE, near='Head')
    if st:
        m.put(claw(H(0, .405, -.035), (0, .55, -.85), (0, -1, 0), .13 * hs * k, .062 * hs * k, 8, .35), CLAW, HORN, near='Head')      # the beak
        for s in (-1, 1):
            for x, y, z, w, no in ((.205, .06, .03, .13, (1, -.1, .3)), (.185, .12, -.09, .12, (1, .1, -.35)), (.07, .31, .045, .095, (.4, .5, 1)), (.125, .30, -.04, .10, (.9, .5, .1)), (.16, -.07, .10, .13, (.7, -.4, .7)), (.20, -.07, -.03, .12, (1, -.5, 0))):
                m.put(plate(H(x * s, y, z), (no[0] * s, no[1], no[2]), (0, -1, .2), w * hs * k, w * 1.1 * hs * k, .014 * k, (.03, .034, .04)[st - 1] * k, g), HIDE, STONE, near='Head')
    nc = (b['Neck1'] + b['Neck2']) / 2 + k * A(0, .02, -.01)
    for i in range((7, 9, 11, 13)[st]):
        a = -1.35 + 2.7 * i / ((7, 9, 11, 13)[st] - 1)
        if seat and abs(math.sin(a)) * .25 * k < .30 and nc[1] < seat[0] + .75: continue
        m.put(plate(nc + k * A(.25 * math.sin(a), 0, .22 * math.cos(a)), (math.sin(a), .55, math.cos(a)), (math.sin(a) * .5, -.8, math.cos(a) * .9), .12 * k * 9 / (7, 9, 11, 13)[st], .16 * k, .016 * k, (.02, .05, .055, .06)[st] * k, g), HIDE, STONE, near='Neck1')
    tp = np.array(tl); trr = np.array(tr) * k; nb_ = (6, 8, 10, 13)[st]
    for i in range(nb_):
        a = -1.5 + 3.0 * i / (nb_ - 1); p = dome(1.0, a, .0) * A(.72, 1, 0) + A(0, -.01 * Ld, z0 + (dome(1.0, a, 0)[2] - z0) * .72); m.put(plate(p, (math.sin(a), -.9, math.cos(a)), (0, -.6, -math.cos(a) - .2), 2.6 * wd * bell(1.0) * .72 / nb_ * 1.25, .17 * k * (9 / rows) ** .5 * 1.3, .016 * k, .04 * k, g), HIDE, STONE)
    for i in range(1, len(tl) - 1 if st else 3):
        for half in ((0,) if st < 2 else (0, .5)):
            t = i + half
            if t > len(tl) - 2: continue
            i0 = int(t); f_ = t - i0; p = tp[i0] * (1 - f_) + tp[i0 + 1] * f_; r = trr[i0] * (1 - f_) + trr[i0 + 1] * f_
            for a in (-1.05, 0, 1.05): m.put(plate(p + A(r * 1.02 * math.sin(a), 0, r * .90 * math.cos(a)), (math.sin(a), 0, math.cos(a)), (0, -1, .15), max(.04 * k, r * 1.05), (.165 if st < 2 else .10) * k, .012 * k, (.040 if a == 0 else .024) * k * pk, g), HIDE, STONE, near='Tail%d' % min(6, max(1, i0)))
    # ---- vents: stone chimneys with ember crystals in them
    vent = ((), ((.30, .78), (.50, .86), (.70, .78)), ((.24, .74), (.38, .86), (.52, .90), (.66, .86), (.80, .74), (.48, .36)), ((.20, .72), (.32, .86), (.44, .92), (.56, .92), (.68, .86), (.80, .74), (.40, .40), (.62, .40)))[st]
    for s in (-1, 1):
        for i, (v, th) in enumerate(vent):
            p = dome(v, th * s, .024 * k); no = unit(A(math.sin(th * s), 0, math.cos(th)) + A(0, 0, .35)); q = np.linspace(0, 1, 3)[:, None]; R = .048 * k * (1 if th > .5 else .8) * (1, 1.45, 1.0, .8)[st]; hh = .075 * k * (1, 1.3, 1., .8)[st]
            m.put(tube(np.concatenate([p + no * hh * q, p + no * (hh - hh * .5 * q[1:])]), np.concatenate([R * (1.15 - .35 * q[:, 0]), R * (.62 - .1 * q[1:, 0])]), 6, ends=False), HIDE, STONE, smooth=False)
            for j in range(3 if st < 3 else 4): a = j * 2.094 + i; u, w, d = frame(no); m.gems(p + no * hh * .35 + (u * math.cos(a) + w * math.sin(a)) * R * .30, no + (u * math.cos(a) + w * math.sin(a)) * .3, R * .30, g.uniform(.060, .090) * k * (1, 1.4, 1.2, 1.9)[st], GLOW, chips=0)
    # ---- the grown seat (senior, master): a stone saddle behind the neck with a crystal pommel, two crystal horns to hold and a ledge for each foot
    anchors = None
    if seat:
        ys, zs, zl, xl = seat; prof = [(0, 0), (.11, -.006), (.19, -.04), (.235, -.13), (.27, -.32), (.33, -.52), (xl - .03, -.66), (xl + .12, -.72), (xl + .20, -.86), (xl + .22, -1.02)]; ring = [(-x, z) for x, z in prof[:0:-1]] + prof; tsr = np.linspace(-1.05, .80, 21); V = []
        sm = lambda x: float(np.clip(x, 0, 1)) ** 2 * (3 - 2 * float(np.clip(x, 0, 1)))
        for t in tsr:
            lift = .12 * sm((t - .20) / .22) + .10 * sm((-t - .16) / .22); E = 1 - sm((abs(t - .03) - .40) / (.62 if t < .03 else .34))
            for x, z in ring: hgt = max(.72 + z, 0); low = min(.72 + z, 0); V.append((x * (.55 + .45 * E) if z > -.70 else x * (.35 + .65 * E), ys + t, zs - .72 + (hgt + lift * sm(1 + z / .3)) * E + low * (.3 + .7 * E)))
        V = np.array(V); nr = len(ring); F = [f for i in range(len(tsr) - 1) for j in range(nr - 1) for f in ((i * nr + j, (i + 1) * nr + j + 1, i * nr + j + 1), (i * nr + j, (i + 1) * nr + j, (i + 1) * nr + j + 1))]; F = np.array(F)
        if (W.normals(V, F)[np.abs(V[:, 0]) < .12][:, 2].mean()) < 0: F = F[:, ::-1]
        m.put((V, F), HIDE, STONE, near='Chest', edge=.35); NN = W.normals(V, F); np_ = len(prof) - 1
        for i in range(1, len(tsr) - 1):
            t = tsr[i]
            for j in range(nr):
                pi_ = abs(j - np_)      # 0 is the top of the ridge
                if pi_ > 7 or (i + pi_) % 2 or (pi_ < 4 and abs(t - .03) < .52) or (pi_ in (5, 6, 7) and abs(t - .10) < .26) or NN[i * nr + j][2] < -.1: continue
                w = (.26, .30)[st - 2] * (1.25 if pi_ >= 7 else 1); m.put(plate(V[i * nr + j] + NN[i * nr + j] * .01, NN[i * nr + j] + A(0, 0, .15), (0, -1 if t < .03 or pi_ > 3 else 1, .3), w, w * 1.25, .022, .05, g), HIDE, STONE, near='Chest')
        for s in (-1, 1):
            m.put(plate((s * (xl + .08), ys + .10, zl - .012), (s * .10, 0, 1), (0, -1, 0), .30, .42, .035, .0, g, 0), HIDE, STONE, near='Chest')
            m.gems((s * .15, ys + .40, zs + .0), (s * .42, .40, 1), .040, .36, CRYSTAL, near='Chest', sides=6, jag=.1)
            m.gems((s * .09, ys - .47, zs + .03), (s * .3, -.5, 1), .045, .15, CRYSTAL, near='Chest', sides=5)
        m.gems((0, ys + .50, zs + .04), (0, .45, 1), .060, .16, CRYSTAL, near='Chest', sides=6)
        hd_ = unit(A(.42, .40, 1)) * .20
        anchors = dict(seat=['Chest', 0, round(zs, 3), round(ys, 3)], hold_l=['Chest', round(-.15 - hd_[0], 3), round(zs + hd_[2], 3), round(ys + .40 + hd_[1], 3)], hold_r=['Chest', round(.15 + hd_[0], 3), round(zs + hd_[2], 3), round(ys + .40 + hd_[1], 3)],
                       foot_l=['Chest', round(-(xl + .08), 3), round(zl + .03, 3), round(ys + .10, 3)], foot_r=['Chest', round(xl + .08, 3), round(zl + .03, 3), round(ys + .10, 3)])
    # ---- the master's crown: tall crystal horns over brow, skull and neck, great clusters on the shoulders of the shell, a crystal ridge
    if st == 3:
        for i in range(9): a = -1.45 + 2.9 * i / 8; m.gems(H(.185 * math.sin(a), -.07 - .03 * math.cos(a), .02 + .145 * math.cos(a)), (math.sin(a) * .6, -.25 + .1 * (i % 3), math.cos(a) * .9 + .45), .040 * k * g.uniform(.85, 1.2), (.26 + .22 * math.cos(a) ** 2) * k * g.uniform(.85, 1.15), (CRYSTAL, GLOW)[i % 2], near='Head', sides=6, jag=.2)
        for s in (-1, 1):
            m.gems(H(.12 * s, .13, .13), (.35 * s, .15, 1), .028 * k, .17 * k, CRYSTAL, near='Head', sides=6); m.gems(H(.07 * s, .20, .12), (.2 * s, .4, 1), .020 * k, .10 * k, GLOW, near='Head', sides=5)
            for i in range(4): a = (.80 + i * .22) * s; m.gems(b['Neck2'] + k * A(.24 * math.sin(a), -.02 - .02 * i, .20 * math.cos(a)), (math.sin(a) * .7, .05, math.cos(a) + .7), .050 * k * g.uniform(.85, 1.15), (.58 - .08 * i) * k * g.uniform(.85, 1.15), (GLOW, CRYSTAL)[i % 2], near='Neck2', sides=6, jag=.2)
            p = dome(.13, .80 * s, .01 * k); m.burst(p, (.55 * s, .15, 1), .050 * k, .34 * k, 6, .8, CRYSTAL); p = dome(.30, .55 * s, .01 * k); m.burst(p, (.4 * s, -.1, 1), .040 * k, .24 * k, 4, .8, GLOW)
        for i in range(7): v = .26 + i * .10; p = dome(v, g.uniform(-.06, .06), .012 * k); m.gems(p, (g.uniform(-.2, .2), -.30, 1), .032 * k, g.uniform(.13, .19) * k * (1.15 - .5 * abs(v - .5)), (GLOW, CRYSTAL)[i % 2], sides=6, jag=.22)
    elif st == 2:
        for i in range(5): v = .34 + i * .12; p = dome(v, g.uniform(-.05, .05), .012 * k); m.gems(p, (g.uniform(-.2, .2), -.30, 1), .024 * k, g.uniform(.07, .10) * k, GLOW, jag=.22)
    # ---- what the heart grows, one step for each level: embers that push up between the plates
    v0 = .30 if seat else .22
    m.step(2)
    for i in range(6): v = v0 + .04 + i * .10; p = dome(v, g.uniform(-.10, .10) + (.22 if st >= 2 else 0) * (-1) ** i, .012 * k); m.gems(p, (g.uniform(-.25, .25), -.25, 1), .026 * k * big, g.uniform(.11, .155) * k * big, GLOW, jag=.22)
    m.step(3)
    for s in (-1, 1):
        for i in range(4): v = .26 + i * .15; p = dome(v, .62 * s, .012 * k); m.gems(p, (.75 * s, -.2, .8), .023 * k * big, g.uniform(.10, .135) * k * big, GLOW, jag=.22)
    m.step(4)
    for i in range(7): a = -1.2 + 2.4 * i / 6; m.gems(H(.165 * math.sin(a), -.10 - .03 * math.cos(a), .03 + .125 * math.cos(a)), (math.sin(a) * .75, -.45, math.cos(a) * .9 + .25), .022 * k * big, (.10 + .07 * math.cos(a) ** 2) * k * big * (.6 if st == 0 else 1), GLOW, near='Head', jag=.2)
    m.step(5)
    for i in range(1, len(tl) - 2): p = tp[i]; r = trr[i]; m.gems(p + A(0, 0, r * .8), (g.uniform(-.2, .2), -.45, 1), .021 * k * big, (.13 - i * .014) * k * big, GLOW, near='Tail%d' % min(6, i), jag=.2)
    for s in (-1, 1):
        for i in range(3): p = dome(.30 + i * .2, 1.15 * s, .012 * k); m.gems(p, (s, -.2, .45), .021 * k * big, g.uniform(.09, .125) * k * big, GLOW, jag=.22)
    m.step(1)

    def sculpt(V, F, N, jaw):
        if jaw: return V
        f = fine / k; a, c, o_, cen = B.worley(V, 13 * f, 4); wr = np.sin(V[:, 2] * 115 * f + fbm(V, 7 * f, 2, 3) * 5) * np.clip((.40 * k - V[:, 2]) * 6 / k, 0, 1) * (np.abs(V[:, 0]) > .22 * k)
        return V + N * ((-np.clip(1 - (c - a) * 4, 0, 1) ** 2 * .0085 + fbm(V, 5.4 * f, 3, 9) * .010 + wr * .0034) * k / fine ** .5 * (.5 if st == 0 else 1))[:, None]

    def slots(c, n, jaw):
        if jaw: return np.where(n[:, 2] > .55, MOUTH, BELLY), np.full(len(c), SCALES)
        leg = (np.abs(c[:, 0]) > .22 * k) & (c[:, 2] < .33 * k) & (c[:, 2] > .085 * k) & (st == 3); chest = (c[:, 1] > C[1] + .12 * k) & (c[:, 1] < b['Neck2'][1]) & (c[:, 2] < C[2] - .02 * k) & (np.abs(c[:, 0]) < .2 * k) & (st == 3)
        bl = (-n[:, 2] > .45) & (np.abs(c[:, 0]) < .25 * k) & ~chest; hotq = leg | chest; return np.where(hotq, GLOW, np.where(bl, BELLY, HIDE)), np.where(hotq, CRACKED, SCALES)
    return m, dict(want=WANT[st], sculpt=sculpt, slots=slots, fill=1.2), anchors


def sire(raw):
    """the ancient father of the kind, pure crystal: a dome of great blades, long brow horns, a crown, a tail that ends in a mace"""
    m = pets.Pet(raw, 77); b = m.b; S = m.soft; g = m.g; k = float(b['Head'][1] - b['Pelvis'][1]) / 1.34; J = lambda bone, x=0, y=0, z=0: b[bone] + k * A(x, y, z); Pv, C, Hd = b['Pelvis'], b['Chest'], b['Head']; hs = 1.3
    S.append(tube([J('Pelvis', 0, -.36, .08), J('Pelvis', 0, -.26, .07), J('Pelvis', 0, -.08, .05), J('Root', 0, 0, -.04), J('Chest', 0, -.12, 0), J('Chest', 0, .10, .01), J('Chest', 0, .22, .04)], np.array([.10, .24, .33, .40, .38, .30, .20]) * k, 20, (1.3, .78)))
    S.append(tube([J('Chest', 0, 0, .04), J('Neck1', 0, .08, 0), J('Neck2', 0, .04, -.01), J('Head', 0, -.02, -.01)], np.array([.27, .24, .215, .195]) * k, 14))
    tl = [J('Pelvis', 0, -.20, .09)] + [b['Tail%d' % i] for i in range(1, 7)]; d = tl[-1] - tl[-2]; tl += [tl[-1] + d * 1.2, tl[-1] + d * 2.4]; S.append(tube(tl, np.array([.24, .20, .16, .125, .10, .085, .075, .07, .06]) * k, 12, (1, .88))); end = tl[-1]; S.append(ball(end, k * A(.17, .20, .13)))
    H = lambda x, y, z: Hd + A(x, y, z) * hs * k; h = lambda q: np.array(q, float) * hs * k
    S.append(ball(H(0, .02, 0), h((.20, .20, .16)), 14, 9)); S.append(cap(H(0, .08, -.02), H(0, .27, -.07), h(.165), h(.125), 14, 4, (1, .82))); S.append(ball(H(0, .345, -.08), h((.10, .075, .078)), 12, 8)); m.jaw.append(cap(H(0, .06, -.13), H(0, .30, -.155), h(.145), h(.10), 12, 3, (1, .42)))
    for s, n in ((-1, 'L'), (1, 'R')):
        Sc, U, Lw, Ft = (b[x + n] for x in ('Scapula.', 'ForeUpper.', 'ForeLower.', 'ForeFoot.')); HU, HL, HF = (b[x + n] for x in ('HindUpper.', 'HindLower.', 'HindFoot.'))
        S.append(ball((U + Sc) / 2, k * A(.15, .18, .19), 12, 8)); S.append(cap(U + k * A(0, 0, .03), Lw, .185 * k, .16 * k, 12, 3)); S.append(cap(Lw, Ft + k * A(0, 0, .02), .15 * k, .145 * k, 12, 3)); S.append(ball(A(Ft[0], Ft[1] + .03 * k, .08 * k), k * A(.165, .18, .082), 12, 8))
        S.append(ball(HU + k * A(-.04 * s, 0, .03), k * A(.16, .20, .20), 12, 8)); S.append(cap(HU, HL, .19 * k, .16 * k, 12, 3)); S.append(cap(HL, HF, .15 * k, .14 * k, 12, 3)); S.append(ball(A(HF[0], HF[1] + .05 * k, .08 * k), k * A(.16, .175, .082), 12, 8))
        for F_, nm in ((Ft, 'ForeToe.'), (HF, 'HindToe.')):
            for dx in (-.09, 0, .09): m.gems((F_[0] + dx * k, F_[1] + .15 * k, .05 * k), (dx * 3, 1, .12), .04 * k, .16 * k, CRYSTAL, near=nm + n)
        m.put(ball(H(.15 * s, .175, .03), .05 * hs * k, 8, 6), GLOW, LIGHT, near='Head')
        t = np.linspace(0, 1, 7)[:, None]; P = H(.12 * s, .16, .12) + A(.55 * s, .75, .55) * 1.05 * k * t + A(.25 * s, -.35, 1) * .55 * k * t ** 2.2; m.put(tube(P, .085 * k * (1 - t[:, 0] ** 1.3 * .96), 5), CRYSTAL, GROWN, near='Head', smooth=False, edge=.8)      # the long brow horns
        for i in range(3): a = (.95 + .32 * i) * s; p = J('Root', 0, .25 - .55 * i, 0) + k * A(.56 * math.sin(a), 0, .30 * math.cos(a)); m.gems(p, (s, -.35, .35 + .2 * i), .085 * k, (.80 - .12 * i) * k, (CRYSTAL, GLOW)[i % 2], sides=5, jag=.15)
    m.gems(H(0, .36, -.01), (0, .55, 1), .06 * k, .40 * k, GLOW, near='Head', sides=5)
    for i in range(7): a = -1.35 + 2.7 * i / 6; m.gems(H(.19 * math.sin(a), -.08, .02 + .14 * math.cos(a)), (math.sin(a) * .75, -.45, math.cos(a) * .9 + .45), .075 * k, (.55 + .40 * math.cos(a) ** 2) * k, (CRYSTAL, GLOW)[i % 2], near='Head', sides=5, jag=.15)
    yf = C[1] + .30 * k; yb = Pv[1] - .38 * k; Ld = yf - yb; z0 = .50 * k; wd = .58 * k; hd = .56 * k; bell = lambda v: np.sin(np.pi * np.clip(.075 + .85 * v, 0, 1)) ** .52
    dome = lambda v, th, up=0.: A((wd * bell(v) + up) * math.sin(th), yf - Ld * v, z0 + (hd * bell(v) + up) * math.cos(th) * (1 if math.cos(th) > 0 else .95))
    vs = np.linspace(0, 1, 9); ts = np.linspace(-2.0, 2.0, 13); G = np.array([[dome(v, t) for t in ts] for v in vs]); G = np.concatenate([[(G[0] - A(0, yf, z0)) * .25 + A(0, yf + .05 * Ld, z0)], G, [(G[-1] - A(0, yb, z0)) * .25 + A(0, yb - .05 * Ld, z0)]]); V = G.reshape(-1, 3); n = len(ts)
    F = np.array([f for i in range(len(G) - 1) for j in range(n - 1) for f in ((i * n + j, i * n + j + 1, (i + 1) * n + j + 1), (i * n + j, (i + 1) * n + j + 1, (i + 1) * n + j))])
    if W.normals(V, F)[:, 2].mean() < 0: F = F[:, ::-1]
    t_, w_ = B.onto(m.src, V); m.put((V, F), GLOW, LIGHT, wt=(m.r['W'][t_] * w_[:, :, None]).sum(1))
    rows = 6
    for i in range(rows):
        v = (i + .5) / rows; cnt = 5 if i % 2 else 6; a = 1.75 * (.72 + .28 * bell(v))
        for j in range(cnt):
            th = -a + 2 * a * (j + .5) / cnt; p = dome(v, th, -.03 * k); no = unit(A(math.sin(th), 0, math.cos(th))); c2 = max(0, math.cos(th)) ** 2
            m.gems(p, no + A(0, -.85, .25 * c2), .19 * k * g.uniform(.9, 1.1), (.52 + .50 * c2) * k * g.uniform(.85, 1.15) * (1.15 - .5 * abs(v - .45)), (CRYSTAL, GLOW)[(i + j) % 3 == 0], sides=5, jag=.18)
    for i in range(6): a = i * 1.047; m.gems(end + k * A(.13 * math.cos(a), 0, .10 * math.sin(a)), (math.cos(a), -.25, math.sin(a)), .07 * k, g.uniform(.30, .42) * k, (CRYSTAL, GLOW)[i % 2], near='Tail6', sides=5)
    for i in range(1, 7): p = tl[i]; m.gems(p + A(0, 0, .12 * k), (0, -.5, 1), .06 * k, (.42 - .04 * i) * k, CRYSTAL, near='Tail%d' % i, sides=5)
    slots = lambda c, n_, jaw: (np.full(len(c), CRYSTAL), np.full(len(c), GROWN))
    return m, dict(want=4200, slots=slots, fill=1.2, facet=True)


def man():
    """a plain grey standing man of 1.85 m, for the measure"""
    P = [ball((0, 0, 1.73), (.095, .105, .12)), cap((0, 0, 1.56), (0, 0, 1.60), .055, .055), cap((0, 0, 1.05), (0, 0, 1.42), .15, .17, sq=(1, .62))]
    for s in (-1, 1): P += [cap((.10 * s, 0, .95), (.11 * s, 0, .52), .085, .06), cap((.11 * s, 0, .50), (.11 * s, 0, .09), .058, .045), cap((.11 * s, -.02, .04), (.11 * s, .14, .035), .045, .04), cap((.22 * s, 0, 1.45), (.27 * s, 0, 1.15), .055, .045), cap((.27 * s, 0, 1.13), (.28 * s, .03, .86), .043, .036)]
    V, F = W.join(*P); N = W.normals(V, F); n = len(V); return dict(V=V, N=N, T=F[:, ::-1], show=np.full(n, HIDE), slot=np.full(n, HIDE), kind=np.full(n, SKIN), tint=np.full(n, TINT['snow']), ao=np.full(n, .9), edge=np.full(n, .5))


LOOK = pets.KEYS['hob'][2]


def pics(folder, which=(0, 1, 2, 3)):
    os.makedirs(folder, exist_ok=True); Ls = {s: pickle.load(open(os.path.join(HERE, 'cache_s%d.pkl' % s), 'rb')) for s in range(4) if os.path.exists(os.path.join(HERE, 'cache_s%d.pkl' % s))}; M = man(); lv = pets.at_level
    if len(Ls) == 4 and len(which) == 4:
        row = []
        for s in (3, 2, 1, 0): row += [(M, 40), (lv(Ls[s], 3), 40)]
        pets.stage(row, LOOK, os.path.join(folder, 'sheet.jpg'), 100, pad=.35)
        pets.stage([(lv(Ls[s], 3), 90) for s in (3, 2, 1, 0)] + [(lv(Ls[s], 3), 180) for s in (3, 2, 1, 0)], LOOK, os.path.join(folder, 'outline.jpg'), 60, black=True, pad=.4)
    for s in which:
        if s in Ls: ppm = (1300, 430, 240, 140)[s]; pets.stage([(lv(Ls[s], 5), 150), (lv(Ls[s], 5), 90), (lv(Ls[s], 5), 40), (lv(Ls[s], 1), 40)], LOOK, os.path.join(folder, 'close_s%d.jpg' % s), ppm, pad=.12 * (.3, 1, 1.85, 3.1)[s], elev=14)


if __name__ == '__main__':
    arg = sys.argv[sys.argv.index('--') + 1:]; raw, out, pic = arg[:3]; todo = arg[3:] or ['0', '1', '2', '3']; os.makedirs(out, exist_ok=True)
    for t in todo:
        if t == 'pics': pics(pic); continue
        if t.startswith('pic'): pics(pic, [int(x) for x in t[3:]]); continue
        if t == 'sire':
            bpy.ops.wm.read_factory_settings(use_empty=True); m, kw = sire(os.path.join(raw, 'raw_ash_warden_3.bin')); path = os.path.join(out, 'pet_ash_warden_sire.bytes'); L = m.finish(path, **kw); print('HOB sire: triangles %d, outward %.3f, file %d KB, slots %s kinds %s' % (len(L['T']), pets.outward(L), os.path.getsize(path) // 1024, np.unique(L['show']), np.unique(L['kind'] % 32)), flush=True)
            L3 = pickle.load(open(os.path.join(HERE, 'cache_s3.pkl'), 'rb')); pets.stage([(L, 150), (L, 90), (L, 40), (pets.at_level(L3, 5), 40), (man(), 40)], LOOK, os.path.join(pic, 'sire.jpg'), 110, pad=.4, elev=12); pets.stage([(L, 90), (L, 180), (L, 0)], LOOK, os.path.join(pic, 'sire_outline.jpg'), 60, black=True, pad=.4); continue
        st = int(t); bpy.ops.wm.read_factory_settings(use_empty=True); m, kw, an = build(os.path.join(raw, 'raw_ash_warden_%d.bin' % st), st); path = os.path.join(out, 'pet_ash_warden_s%d.bytes' % st); L = m.finish(path, **kw)
        print('HOB stage %d: triangles at heart level 1 to 5: %s, outward %.3f, file %d KB' % (st, [pets.count(L, q) for q in range(1, 6)], pets.outward(L), os.path.getsize(path) // 1024), flush=True)
        pickle.dump(L, open(os.path.join(HERE, 'cache_s%d.pkl' % st), 'wb'))
        if an:
            p = os.path.join(HERE, 'anchors.json'); d = json.load(open(p)) if os.path.exists(p) else {}; d[str(st)] = an; json.dump(d, open(p, 'w'), indent=1)
