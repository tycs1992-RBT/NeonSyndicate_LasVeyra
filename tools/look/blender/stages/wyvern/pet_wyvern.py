"""Run 6, pets that grow: the VIOLET WYVERN in its four stages (0 baby, 1 junior, 2 senior, 3 master) and its ancient sire.
A heavy horned head, dark violet hide, wide leathery wings, a ruff of violet crystal, a crystal burst at the tail.
Every part is placed from the bones of the stage it is made for.
blender -b --factory-startup -t 4 -P pet_wyvern.py -- <raw folder> <out folder> <picture folder> [stage numbers or "sire" or "pics"]"""
import os, sys, math, json, pickle
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, os.path.dirname(HERE))
import numpy as np
import bpy, stage_raw
pets = stage_raw.hook()
from clay import *
import clay
from mathutils import Vector
from mathutils.bvhtree import BVHTree
KEY = 'violet_wyvern'
LOOK = {HIDE: (.050, .030, .100), BELLY: (.17, .11, .20), CRYSTAL: (.56, .30, .95), GLOW: (.72, .38, 1.), CLAW: (.045, .035, .055), ACCENT: (.5, .5, .5), MEMBRANE: (.15, .055, .25), MOUTH: (.22, .07, .12), 'scale': 60}
#            baby   junior senior master
PAR = dict(
    fat=(1.10, .84, 1.02, 1.12),        # torso
    neck=(1.25, .80, 1.14, 1.24),       # neck thickness
    tail=(1.20, .85, 1.00, 1.10),
    leg=(1.25, .90, 1.25, 1.40),
    hu=(2.05, 1.40, 1.45, 1.55),        # head size against the body
    sn=(.50, .86, 1.00, 1.06),          # length of the muzzle
    eye=(.092, .060, .050, .046),
    horn=(.17, .36, .95, 1.25),         # length of the main horns
    wl=(.72, 1.00, 1.06, 1.18),         # length of the wing fingers
    arm=(1.25, .85, 1.20, 1.35),
    want=(2600, 4400, 6500, 8000),
    vox=(.0024, .0085, .017, .029),
    res=(5, 7, 9, 11))


class Line:
    """a line through points with a radius at each: place and thickness anywhere along it"""
    def __init__(s, P, R): s.P = np.array(P, float); s.R = np.array(R, float); s.cum = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(s.P, axis=0), axis=1))]); s.len = s.cum[-1]

    def at(s, t):
        q = t * s.len; c = np.array([np.interp(q, s.cum, s.P[:, i]) for i in range(3)]); r = float(np.interp(q, s.cum, s.R)); e = s.len * .02; a = np.array([np.interp(min(q + e, s.len), s.cum, s.P[:, i]) for i in range(3)]); b = np.array([np.interp(max(q - e, 0), s.cum, s.P[:, i]) for i in range(3)]); d = unit(a - b); up = unit(A(0, -d[2], d[1])); up = up if up[2] > 0 else -up; return c, r, d, up


def horn(p, d, bend, L, r, n=7, seg=8, twist=0.):
    """a horn that sweeps along d and curls towards bend"""
    d = unit(A(*d)); bend = A(*bend); t = np.linspace(0, 1, seg)[:, None]; P = A(*p) + d * L * t + bend * L * t ** 2; R = r * (1 - t[:, 0] ** 1.25 * .96) * (1 + .07 * np.cos(t[:, 0] * 40)); return tube(P, R, n)


def wing(m, side, S, E, C, T, H, bones, r, sag, res, k, veins=False, cw=1.):
    """a leather wing: three long fingers, scalloped skin between them and back to the hip, a skin in front of the elbow"""
    s = m; mm = lambda p: A(p[0] * side, p[1], p[2]); S, E, C, H = mm(S), mm(E), mm(C), mm(H); T = [mm(t) for t in T]; arm, fore, hand, f1, f2, f3, body = bones; fb = (f1, f2, f3); ix = s.names.index
    for t, b in zip(T, fb):
        q = np.linspace(0, 1, res)[:, None]; bow = A(0, 0, 1.) * np.linalg.norm(t - C) * .045; P = C + (t - C) * q + bow * np.sin(q * math.pi); v = tube(P, r * (1 - q[:, 0] * .84), 6); s.put(v, HIDE, SCALES, wt=s.bone(b, len(v[0]))); v = clay.claw(t, t - C, (0, 0, 1), r * 3.2 * cw, r * .34, 5); s.put(v, CLAW, HORN, wt=s.bone(b, len(v[0])))
    us = np.linspace(0, 1, res); vs = np.linspace(0, 1, res); n = res * res
    for i in range(2):
        G = np.zeros((res, res, 3)); wt = np.zeros((n, len(s.names)))
        for a, u in enumerate(us):
            for b, v in enumerate(vs): kk = math.sin(v * math.pi); p = C + ((T[i] - C) * (1 - v) + (T[i + 1] - C) * v) * u * (1 - sag * kk * u); G[a, b] = p - A(0, 0, 1) * kk * u * .06 * np.linalg.norm(T[i] - C); h = max(0, 1 - u * 5) * .6; q = a * res + b; wt[q, ix(fb[i])] = (1 - v) * (1 - h); wt[q, ix(fb[i + 1])] = v * (1 - h); wt[q, ix(hand)] = h
        v = sheet(G, r * .12); s.put(v, MEMBRANE, WING, wt=np.concatenate([wt, wt]))
    n2 = res + res // 2; G = np.zeros((res, n2, 3)); wt = np.zeros((res * n2, len(s.names)))
    for b, v in enumerate(np.linspace(0, 1, n2)):
        top = C + (E - C) * v * 2 if v < .5 else E + (S - E) * (v * 2 - 1); low = T[2] * (1 - v) + H * v; kk = math.sin(v * math.pi)
        for a, u in enumerate(us):
            p = top + (low - top) * u * (1 - sag * 1.35 * kk * u); G[a, b] = p - A(0, 0, 1) * kk * math.sin(u * math.pi) * .04 * np.linalg.norm(C - S); q = a * n2 + b; far = u ** .8
            wt[q, ix(fore if v < .5 else arm)] += (1 - far) * (1 - max(0, v * 2 - 1.4)); wt[q, ix(body)] += far * v + (1 - far) * max(0, v * 2 - 1.4); wt[q, ix(f3)] += far * (1 - v) * .8; wt[q, ix(fore)] += far * (1 - v) * .2
    wt /= wt.sum(1, keepdims=True); v = sheet(G, r * .12); s.put(v, MEMBRANE, WING, wt=np.concatenate([wt, wt]))
    # the skin in front of the elbow, from the shoulder to the wrist
    m3 = max(4, res // 2 + 1); G = np.zeros((m3, m3, 3)); wt = np.zeros((m3 * m3, len(s.names))); F0 = S + A(0, .30, .10) * k
    for a, u in enumerate(np.linspace(0, 1, m3)):
        back = S + (E - S) * u * 2 if u < .5 else E + (C - E) * (u * 2 - 1); front = F0 + (C - F0) * u
        for b, v in enumerate(np.linspace(0, 1, m3)): p = back + (front - back) * v * (1 - .5 * math.sin(u * math.pi) * v); G[a, b] = p; q = a * m3 + b; wt[q, ix(arm)] = 1 - u; wt[q, ix(fore)] = u
    v = sheet(G, r * .12); s.put(v, MEMBRANE, WING, wt=np.concatenate([wt, wt]))
    if veins:
        for i, (t, b) in enumerate(zip(T, fb)):
            for z in (-1, 1):
                o = A(0, 0, z * r * 1.1); s.bolt(C + o, C + (t - C) * .93 + o + A(0, 0, .03 * np.linalg.norm(t - C)), r * .26, wt=b, bend=.006, kind=LIGHT, group=i)
                for j, u in enumerate((.35, .6, .8)):
                    p = C + (t - C) * u + o; nx = T[min(i + 1, 2)] if i < 2 else T[2] * .55 + H * .45; q = C + (nx - C) * (u + .12) if i < 2 else p + (nx - p) * .45; s.bolt(p, p + (q - p) * .55, r * .17, wt=b, bend=.018, kind=LIGHT, group=j)


def eye(m, c, out, r, pupil, n=16, mm=14, near='Head'):
    """a wet eyeball with a slit of dark in a ring of colour, and a spark of light"""
    c = A(*c); u, w, d = frame(out); V, F = ball((0, 0, 0), 1, n, mm, np.stack([u, w, d])); q = np.arccos(np.clip(V @ d, -1, 1)); mid = q[F].mean(1); a0, a1 = pupil
    for lo, hi, sl, kd in ((-1, a0, MOUTH, WETBLACK), (a0, a1, GLOW, IRIS), (a1, 9, MOUTH, WETBLACK)):
        k_ = (mid > lo) & (mid <= hi) & (mid < 1.75)
        if k_.any(): v, f = W.keep(V, F, k_); e = np.clip((np.arccos(np.clip(v @ d, -1, 1)) - a0) / (a1 - a0), 0, 1); m.put((c + v * r, f, e), sl, kd, c, near=near)
    m.put(ball(c + unit(d + A(0, 0, .55)) * r * .93, r * .17, 6, 4), GLOW, LIGHT, c, near=near)


def armour(m, bv, c, dirs, reach, w, k, near, glow, back=(0, -1, .25)):
    """keeled plates of horn grown on the hide where rays from c meet it, each with a seam of light round its foot (glow: the heart level it shows from, 0 never)"""
    for d in dirs:
        d = unit(A(*d)); h = bv.ray_cast(Vector(c + d * reach), Vector(-d), reach)
        if h[0] is None: continue
        p = np.array(h[0]); n = unit(np.array(h[1])); n = n if n @ d > 0 else -n; ww = w * m.g.uniform(.9, 1.1); m.put(plate(p + n * .02 * k, n, back, ww, ww * 1.25, .022 * k, .07 * k, m.g), HIDE, HORN, near=near)
        if glow:
            y = A(*back); y = unit(y - n * (y @ n)); x = np.cross(y, n); O = [(-.50, -.28), (-.18, -.52), (.18, -.52), (.50, -.28), (.46, .20), (0, .66), (-.46, .20), (-.50, -.28)]; m.step(glow); m.put(tube([p + (x * a * ww + y * e * ww * 1.25) * 1.07 + n * .012 * k for a, e in O], .013 * k, 3, ends=False), GLOW, LIGHT, near=near); m.step(1)


def scutes(m, bv, line, t0, t1, n, k, glow=0, wide=.92):
    """broad belly shields under a line through the body, each lapping over the next towards the tail; glow: the heart level from which light shows in the seams (0: never)"""
    for i in range(n):
        t = t0 + (t1 - t0) * (i + .5) / n; c, r, d, up = line.at(t); step = line.len * (t1 - t0) / n; reach = r * 1.9; w = wide * (.85 if t > .8 else 1); G = np.zeros((3, 7, 3)); ok = True; lift = .045 * k
        for a, (off, lf) in enumerate(((.62, .15), (0., .75), (-.62, 1.))):
            for j, th in enumerate(np.linspace(-w, w, 7)):
                dr = -up * math.cos(th) + A(math.sin(th), 0, 0); h = bv.ray_cast(Vector(c + d * step * off + dr * reach), Vector(-dr), reach)[0]
                if h is None: ok = False; break
                G[a, j] = np.array(h) + dr * lift * lf * (.25 + .75 * math.cos(th / w * 1.35))
            if not ok: break
        if not ok: continue
        m.put(sheet(G, .010 * k), BELLY, SCALES, root=G[1, 3], edge=.75)
        if glow:
            m.step(glow); P = G[2] - d * step * .05 + np.array([(-up * math.cos(th) + A(math.sin(th), 0, 0)) * lift * .15 for th in np.linspace(-w, w, 7)]); m.put(tube(P[1:6], .017 * k, 3), GLOW, LIGHT, root=G[1, 3]); m.step(1)


def shingles(m, bv, line, span, w0, reach, skip=None):
    """rows of overlapping keeled scales round the top of a line through the body (given from the tail to the head). Returns how many."""
    V = []; F = []; ed = []; dm = []; Pp = []; q = line.len * .04; row = 0; s = m
    while q < line.len:
        c, r_, t, up = line.at(q / line.len); side = A(1, 0, 0); rad = []
        for th in np.linspace(-span, span, 7):
            d = up * math.cos(th) + side * math.sin(th); h = bv.ray_cast(Vector(c + d * reach), Vector(-d), reach)
            if h[0] is not None: rad.append(np.linalg.norm(np.array(h[0]) - c))
        if not rad: q += w0; continue
        rho = float(np.median(rad)); n = int(max(3, round(2 * span * rho / w0))); w = 2 * span * rho / n * 1.25; ln = w * 1.20
        for j in range(n):
            th = -span + 2 * span * (j + .5 + (.5 if row % 2 else 0)) / n
            if th > span: continue
            d = up * math.cos(th) + side * math.sin(th); h = bv.ray_cast(Vector(c + d * reach), Vector(-d), reach)
            if h[0] is None: continue
            p = np.array(h[0]); nn = unit(np.array(h[1]))
            if nn @ d < 0: nn = -nn
            if nn @ d < .35 or (skip is not None and skip(p, nn)): continue
            bk = -t - nn * (-t @ nn)
            if np.linalg.norm(bk) < .2: continue
            bk = unit(bk); x = np.cross(bk, nn); kk = s.g.uniform(.9, 1.1); lift = w * .13 * kk
            v = [p - bk * ln * .34 - nn * w * .03, p - x * w * .5 + bk * ln * .05 + nn * lift * .4, p + x * w * .5 + bk * ln * .05 + nn * lift * .4, p - x * w * .24 + bk * ln * .62 * kk + nn * lift, p + x * w * .24 + bk * ln * .62 * kk + nn * lift, p + bk * ln * .16 + nn * (lift * .7 + w * .09)]
            o = len(V); V += v
            for a, b_, e in [(0, 2, 5), (0, 5, 1), (1, 5, 3), (5, 2, 4), (5, 4, 3)]:
                if np.cross(v[b_] - v[a], v[e] - v[a]) @ nn < 0: b_, e = e, b_
                F.append((o + a, o + b_, o + e))
            ed += [.10, .45, .45, 1., 1., .70]; dm += [.40, .85, .85, 1., 1., 1.]; Pp += [p] * 6
        q += ln * .56; row += 1
    if not V: return 0
    V = np.array(V); F = np.array(F); i = F.ravel(); t_, w_ = B.onto(s.src, np.array(Pp[::6])); wt = np.repeat((s.r['W'][t_] * w_[:, :, None]).sum(1), 6, 0)
    s.put((V[i], np.arange(len(i)).reshape(-1, 3), np.array(ed)[i]), HIDE, SCALES, wt=wt[i], dim=np.array(dm)[i]); return len(V) // 6


def build(raw, st, sire=False):
    m = pets.Pet(raw, 71 + st); b = m.b; S = m.soft; g = m.g; names = m.names; k = float(np.linalg.norm(b['Chest'] - b['Pelvis']) / 2.165); P = {n: v[st] for n, v in PAR.items()}
    if sire: P.update(horn=1.9, wl=1.40, want=4200, res=7, hu=1.62, arm=1.45)
    fat, lg = P['fat'], P['leg']; big = 1.6 if sire else 1.
    X = lambda p, s: A(p[0] * s, p[1], p[2]); K = lambda *q: A(*q) * k
    # ---- the trunk, the neck and the tail, each a line through the bones
    tl = [b['Tail%d' % i] for i in range(1, 9)]; tip = tl[-1] + (tl[-1] - tl[-2]) * (3.4 if sire else 1.6)
    tail = Line([b['Pelvis']] + tl + [tip], np.array([.52, .44, .37, .32, .27, .22, .18, .14, .105, .03]) * k * P['tail'])
    trunk = Line([tl[0], b['Pelvis'], (b['Pelvis'] + b['Spine']) / 2 + K(0, 0, -.05), b['Spine'], b['Chest'] + K(0, 0, -.04), b['Neck1'] + K(0, .05, -.10)], np.array([.40, .57, .60, .61, .66, .46]) * k * fat)
    nk = [b['Chest'] + K(0, -.05, .12), b['Neck1'], b['Neck2'], b['Neck3'], b['Neck4'], b['Head']]; neck = Line(nk, np.array([.56, .50, .385, .31, .265, .24]) * k * P['neck'])
    S.append(tube(tail.P, tail.R, 18, (.92, 1.04))); S.append(tube(trunk.P, trunk.R, 24, (.94, 1.05))); S.append(tube(neck.P, neck.R, 20, ((.90, 1.06), (.86, 1.10), (.74, 1.20), (.84, 1.12))[st]))
    S.append(ball(b['Chest'] + K(0, .12, -.30), np.array((.50, .62, .52)) * k * fat))      # the keel of the breast
    S.append(ball(b['Chest'] + K(0, .40, -.05), np.array((.46, .40, .50)) * k * fat))
    for s_ in (-1, 1):
        S.append(ball(b['Chest'] + K(.33 * s_, -.24, .14), np.array((.30, .44, .36)) * k * fat * (.85, .8, 1.08, 1.12)[st])); S.append(ball(b['Pelvis'] + K(.27 * s_, .05, .26), np.array((.26, .42, .30)) * k * fat)); S.append(ball(b['Chest'] + K(.24 * s_, .30, -.34), np.array((.30, .40, .36)) * k * fat * (.70, .70, 1, 1)[st]))      # shoulder, hip bone, breast muscle
    # ---- head, in its own measure hu, x to the side, y along the muzzle, z up
    hu = P['hu'] * k; sn = P['sn']; hf = unit(A(0, 1, -.10)); hup = unit(A(0, .10, 1)); H = lambda x, y, z: b['Head'] + hu * (A(x, 0, 0) + hf * y + hup * z); hd = lambda x, y, z: unit(A(x, 0, 0) + hf * y + hup * z); nose = .20 + .56 * sn
    S.append(ball(H(0, .02, .06), np.array((.250, .31, .225)) * hu)); S.append(cap(H(0, .16, .03), H(0, nose, -.030), (.215, .215, .232, .240)[st] * hu, (.140, .140, .160, .170)[st] * hu, 18, 5, (1, .84))); S.append(ball(H(0, nose + .03, -.02), np.array(((.125, .125, .145, .155)[st], .095, .090)) * hu))
    m.jaw.append(cap(H(0, .08, -.140), H(0, nose - .06, -.150), (.136, .152, .172, .180)[st] * hu, (.076, .086, .105, .115)[st] * hu, 16, 4, (1, .56)))
    er = P['eye'] * hu; V_, F_ = W.join(*S[-3:]); n0 = len(m.r['V']); wn = np.zeros((len(V_), len(names))); wn[:, names.index('Head')] = 1      # the grown head is larger than the plain one: it follows the head bone, not the neck below it
    m.r['V'] = np.concatenate([m.r['V'], V_]); m.r['W'] = np.concatenate([m.r['W'], wn]); m.r['slot'] = np.concatenate([m.r['slot'], np.full(len(V_), HIDE)]); m.r['uv'] = np.concatenate([m.r['uv'], np.repeat(m.r['uv'][:1], len(V_), 0)]); m.src = (m.r['V'], np.concatenate([m.src[1], F_ + n0])); raw_n = n0

    def side(s, n):
        S.append(ball(H(.15 * s, .0, -.03), .135 * hu)); S.append(cap(H(.085 * s, .34, .165), H(.215 * s, -.02, .240), .050 * hu, .075 * hu, 10, 3))      # cheek, brow
        S.append(ball(H(.075 * s, nose - .02, .045), .045 * hu))      # the hump of the nostril
        e = H((.205 if st else .168) * s, .15 + .02 * sn, .090 if st else .095); out = A(.90 * s, .40, .16); m.lids(e, out, er, .30 if st else .22, 1.16); eye(m, e, out, er, ((.62, .50, .40, .36)[st], 1.0), *((16, 14), (14, 12), (16, 14), (16, 14))[st])
        m.put(ball(H(.070 * s, nose + .035, .060), np.array((.020, .014, .012)) * hu, 8, 5), MOUTH, WETBLACK, near='Head')
        # horns: buds on a baby, a swept pair that grows longer with every stage, cheek spikes on the grown ones
        L = P['horn'] * k * 1.05; m.put(horn(H(.125 * s, -.14, .185), hd(.30 * s, -.85, .45), A(.10 * s, 0, .30) if st else A(0, 0, 0), L, (.050, .060, .085, .100)[st] * hu, 8, 4 if st == 0 else 9), CLAW, HORN, near='Head')
        if st >= 1: m.put(horn(H(.20 * s, -.10, .06), hd(.60 * s, -.80, .10), A(.05 * s, 0, .12), L * .52, .058 * hu, 6, 6), CLAW, HORN, near='Head')
        if st >= 2:
            m.put(horn(H(.19 * s, -.02, -.07), hd(.70 * s, -.70, -.20), A(.0, 0, .10), L * .40, .050 * hu, 6, 5), CLAW, HORN, near='Head')
            for i in range(3): m.put(horn(H(.10 * s, .40 + .13 * i * sn, .135 - .03 * i), hd(.25 * s, -.5, .9), A(0, 0, 0), (.10 - .02 * i) * hu, .022 * hu, 5, 3), CLAW, HORN, near='Head')      # a row of small spikes on the muzzle
        if st >= 2:
            for i in range((0, 0, 3, 5)[st]): t = i / 4.; m.gems(H((.12 + .08 * t) * s, .30 - .34 * t, .20 + .05 * t), hd((.35 + .3 * t) * s, -.55, .8), .030 * hu, (.11 + .09 * t) * hu * (1 if st == 3 else .8), near='Head', sides=5)      # a row of crystal over each brow
        if st == 3:
            for i in range(3): m.gems(H((.05 + .03 * i) * s, .26 + .12 * i, -.20), hd(.3 * s, -.65, -.8), .030 * hu, (.20 - .04 * i) * hu, near='Jaw', sides=5)      # a beard of crystal under the chin
        # teeth
        if st >= 1 and not sire:
            nt = (0, 5, 7, 8)[st]
            for i in range(nt):
                t = (i + .5) / nt; y = .22 + (nose - .20) * t; w = (.175, .175, .190, .198)[st] - (.075, .075, .065, .060)[st] * t; tl_ = (.045 + .03 * (i % 2) + (.05 if i == nt - 2 else 0)) * hu
                m.put(pets.spike(H(w * s, y, -.095), hd(.15 * s, .1, -1), (0, -1, 0), tl_, .016 * hu, .2), CLAW, HORN, near='Head', tint='ivory')
                if i % 2: m.put(pets.spike(H(w * .82 * s, y - .03, -.120), hd(.1 * s, .1, 1), (0, -1, 0), tl_ * .7, .013 * hu, .2), CLAW, HORN, near='Jaw', tint='ivory')
        # ---- hind leg
        hip, knee, ank, toe = (X(b[q + '.R'], s) for q in ('HindUpper', 'HindLower', 'HindFoot', 'HindToe')); o = A(.10 * s, 0, 0) * k
        S.append(ball(hip + K(.06 * s, .04, -.05), np.array((.30, .46, .50)) * k * lg)); S.append(cap(hip + o, knee + o, .33 * k * lg, .215 * k * lg)); S.append(ball(knee + o + K(0, .03, 0), .225 * k * lg))
        S.append(cap(knee + o, ank + o, .205 * k * lg, .115 * k * lg)); S.append(ball((knee * .62 + ank * .38) + o + K(0, -.07, 0), np.array((.15, .19, .21)) * k * lg)); S.append(cap(ank + o, toe + o + K(0, .02, .07), .115 * k * lg, .12 * k * lg)); S.append(ball(toe + o + K(0, .05, .05), np.array((.17, .20, .10)) * k * lg))
        S.append(ball(knee + o + K(0, .13, .02), .135 * k * lg)); S.append(ball(ank + o + K(0, -.07, .02), .125 * k * lg)); S.append(ball(hip + o + K(.10 * s, -.12, -.22), np.array((.20, .30, .34)) * k * lg))
        if st >= 2: m.put(horn(ank + o + K(0, -.14, .04), (0, -1, .45), A(0, 0, .25), .30 * k, .05 * k * lg, 6, 5), CLAW, HORN, near='HindFoot.' + n); m.put(horn(knee + o + K(.05 * s, .22, .04), (.2 * s, 1, .5), A(0, 0, .2), .20 * k, .045 * k * lg, 6, 4), CLAW, HORN, near='HindLower.' + n)
        cl = (.15, .20, .25, .28)[st] * k
        for dx in (-.14, 0, .14):
            a0 = toe + o + K(dx * .7, .10, .045); a1 = toe + o + K(dx * 1.5, .34 - abs(dx) * .35, .05); S.append(cap(a0, a1, .078 * k * lg, .062 * k * lg, 10, 3)); S.append(ball((a0 + a1) / 2 + K(0, 0, .03), .07 * k * lg)); m.put(clay.claw(a1 + K(0, .03, .01), (dx * 2, 1, .12), (0, 0, 1), cl, .048 * k * lg, 6), CLAW, HORN, near='HindToe.' + n)
        a1 = toe + o + K(-.05 * s, -.20, .05); S.append(cap(toe + o + K(0, -.05, .05), a1, .06 * k * lg, .05 * k * lg, 10, 3)); m.put(clay.claw(a1, (-.2 * s, -1, .1), (0, 0, 1), cl * .8, .04 * k * lg, 6), CLAW, HORN, near='HindToe.' + n)
        # ---- wing: shoulder and arm of flesh, fingers and skin of their own
        Sh, El, Ca = (b[q + '.R'] for q in ('WingArm', 'WingFore', 'WingHand')); am = P['arm'] * k; top = m.r['W'][:raw_n].argmax(1); tips = []
        for j in (1, 2, 3):
            v = m.r['V'][:raw_n][top == names.index('WingFinger%d.R' % j)]; f = v[np.argmax(np.linalg.norm(v - Ca, axis=1))]; tips.append(Ca + (f - Ca) * P['wl'])
        tips = [t + K(0, 0, -q) for t, q in zip(tips, (0, .28, .62))]
        if st == 0: tips = [Ca + (t - Ca) * A(1, 1, 1) + K(0, 0, -.25 * (i + 1)) for i, t in enumerate(tips)]      # a baby's wings hang soft
        S.append(ball(X(Sh, s) + K(.12 * s, -.10, .05), np.array((.36, .27, .32)) * am)); S.append(cap(X(Sh, s), X(El, s), .25 * am, .16 * am)); S.append(cap(X(El, s), X(Ca, s), .16 * am, .10 * am)); S.append(ball(X(El, s), .18 * am)); S.append(ball(X(Ca, s), .14 * am))
        S.append(ball(X(Sh, s) * .55 + X(El, s) * .45 + K(0, .04, .05), np.array((.30, .24, .24)) * am))
        if st >= 1: m.put(horn(X(El, s) + K(0, -.10, .02) * P['arm'], (-.25 * s, -1, .15), A(0, 0, .15), (.0, .22, .34, .42)[st] * k, .05 * am, 6, 5), CLAW, HORN, near='WingFore.' + n)
        if st == 3:
            for i in range(4): t = (i + .6) / 5.; p = X(El, s) * (1 - t) + X(Ca, s) * t + K(0, 0, .11) * P['arm']; m.gems(p, (.1 * s, -.45, 1), .045 * k, (.30 - .03 * i) * k * g.uniform(.85, 1.15), near='WingFore.' + n, sides=5)
        m.put(clay.claw(X(Ca, s) + K(0, .08, 0), (.3 * s, 1, -.25), (0, 0, 1), (.20, .30, .34, .34)[st] * am, .055 * am, 6), CLAW, HORN, near='WingHand.' + n); m.put(clay.claw(X(Ca, s) + K(.06 * s, .06, 0), (.8 * s, .7, -.3), (0, 0, 1), (.14, .22, .24, .24)[st] * am, .045 * am, 6), CLAW, HORN, near='WingHand.' + n)
        wing(m, s, Sh, El, Ca, tips, b['Pelvis'] + K(.42, -.25, -.22), [q + n for q in ('WingArm.', 'WingFore.', 'WingHand.', 'WingFinger1.', 'WingFinger2.', 'WingFinger3.')] + ['Spine'], .062 * am, (.30, .24, .23, .23)[st], P['res'], k, veins=st == 3, cw=(.45, .9, 1, 1)[st])
        if st < 3:
            m.step(4)
            tp = [X(t, s) for t in tips]; C_ = X(Ca, s)
            for i, t in enumerate(tp): m.bolt(C_ + K(0, 0, .07), C_ + (t - C_) * .8 + K(0, 0, .09), .018 * am, wt='WingFinger%d.' % (i + 1) + n, bend=.012, kind=LIGHT, group=i)
            m.step(1)
        # ---- crystals of the side: shoulder and thigh
        sh = X(Sh, s) + K(.10 * s, -.02, .30) * P['arm']; hp = hip + K(.20 * s, .0, .34) * lg
        c1 = (0, 2, 4, 6)[st]
        for i in range(c1): a = i * 2.4; m.gems(sh + K(math.cos(a) * .10 * s, math.sin(a) * .12, 0), (.45 * s + .2 * math.cos(a) * s, -.35 + .3 * math.sin(a), 1), (.045 + .012 * st) * k * g.uniform(.8, 1.1), (.14, .20, .30, .46)[st] * k * g.uniform(.7, 1.2), near='Chest')
        m.step(2)
        for i in range(3): a = i * 2.1 + 1; m.gems(sh + K(math.cos(a) * .16 * s, math.sin(a) * .16, -.02), (.6 * s, -.3 + .3 * math.sin(a), .9), .050 * k, (.24, .30, .38, .50)[st] * k * g.uniform(.8, 1.15), near='Chest')
        m.step(4)
        for i in range(3): a = i * 2.1; m.gems(hp + K(math.cos(a) * .10 * s, math.sin(a) * .14, 0), (.6 * s, -.4 + .3 * math.sin(a), .9), .052 * k, (.22, .28, .36, .46)[st] * k * g.uniform(.8, 1.15), near='HindUpper.' + n)
        for i in range(2): t = (i + 1) / 3.; p = X(El, s) * (1 - t) + X(Ca, s) * t + K(0, 0, .10) * P['arm']; m.gems(p, (.1 * s, -.4, 1), .04 * k, .26 * k * g.uniform(.8, 1.2), near='WingFore.' + n)
        m.step(1)
    pets.both(side)
    # ---- the crown on the head: none on a baby, a first ruff, a full ruff, a crown of tall crystal horns
    nc = (0, 5, 7, 9)[st]; ch = (0, .20, .36, .66)[st] * big
    for i in range(nc):
        a = -1.25 + 2.5 * i / max(1, nc - 1); hh = ch * (1.25 - .45 * abs(math.sin(a * 1.3))) * (1.15 if i == nc // 2 else 1) * g.uniform(.9, 1.1)
        m.gems(H(math.sin(a) * .175, -.15, .06 + math.cos(a) * .175), hd(math.sin(a) * .75, -.62, math.cos(a) * .85 + .25), (.045, .056, .072, .092)[st] * hu, hh * hu, near='Head', sides=6 if st == 3 else 5, jag=.16)
    if st == 3:
        for i in range(8): a = -1.4 + 2.8 * i / 7; m.gems(H(math.sin(a) * .21, -.05, .06 + math.cos(a) * .195), hd(math.sin(a) * .9, -.35, math.cos(a) + .2), .056 * hu, .32 * hu * g.uniform(.8, 1.2), near='Head', sides=5)
    m.step(2)
    for i in range(3 if st == 0 else 6): a = (-1.1 + 2.2 * i / 5) if st else (i - 1) * .6; m.gems(H(math.sin(a) * .15, -.20, .06 + math.cos(a) * .145), hd(math.sin(a) * .8, -.8, math.cos(a) * .8 + .1), (.035, .046, .056, .066)[st] * hu, (.075, .24, .34, .50)[st] * hu * g.uniform(.85, 1.15), near='Head', sides=5)
    m.step(1)
    if st == 0: m.gems(H(0, .16, .245), hd(0, -.4, 1), .028 * hu, .075 * hu, near='Head', sides=5)      # the first seed of crystal on the brow
    whole = Line([tip] + tl[::-1] + [b['Pelvis'], (b['Pelvis'] + b['Spine']) / 2 + K(0, 0, -.05), b['Spine'], b['Chest'] + K(0, 0, -.04), b['Neck1'], b['Neck2'], b['Neck3'], b['Neck4']], np.concatenate([np.array([.03, .105, .14, .18, .22, .27, .32, .37, .44]) * P['tail'], np.array([.57, .60, .61, .66]) * fat, np.array([.50, .385, .31, .265]) * P['neck']]) * k)
    # ---- a seat that is grown: a low hump of flesh at the root of the neck in front of the wing shoulders, level on top, a pommel, a rest behind, two crystal horns to hold, a ledge of horn for each foot
    seat = st >= 2 and not sire; anchors = None; sy = sz = 0.; bv = None; cast = lambda bv_, o, d_: bv_.ray_cast(Vector([float(q) for q in o]), Vector([float(q) for q in d_]))[0]
    if seat:
        sy = float(b['Chest'][1] + .10 * k); bv0 = m.skin(P['vox'] * 1.5, 1.2, 3); zs = float(cast(bv0, (0, sy, b['Head'][2] + 1), (0, 0, -1))[2]) + (0. if st == 2 else .18)
        if st == 3: S.append(tube([A(0, sy - .60, zs - .50), A(0, sy - .30, zs - .21), A(0, sy + .05, zs - .21), A(0, sy + .40, zs - .17)], [.15, .19, .19, .17], 14))
        S.append(ball(A(0, sy - .44, float(cast(bv0, (0, sy - .44, b['Head'][2] + 1), (0, 0, -1))[2]) + (.03 if st == 2 else .16)), (.15, .15, .085)))
    if st >= 1 and not sire: bv = m.skin(P['vox'] * 1.4, 1.2, 3)
    if seat:
        sz = float(cast(bv, (0, sy, b['Head'][2] + 1), (0, 0, -1))[2]); fz = sz - .75
        hw = [cast(bv, (3, sy, sz - q), (-1, 0, 0)) for q in (.10, .20, .30, .45, .60)]; print('SEAT stage', st, 'y', round(sy, 3), 'top', round(sz, 3), 'half widths 10 20 30 45 60 cm under the seat', [round(float(h[0]), 3) if h else None for h in hw], flush=True)
        fy = sy + .26; fx = cast(bv, (3, fy, fz + .04), (-1, 0, 0)); fx = float(fx[0]) if fx is not None else .3
        zt = lambda x, y: float(cast(bv, (x, y, b['Head'][2] + 1), (0, 0, -1))[2]); m.gems(A(0, sy + .34, zt(0, sy + .34) - .03), (0, .15, 1), .055, .17, near='Chest', sides=6); m.gems(A(0, sy - .44, zt(0, sy - .44) - .03), (0, -.55, 1), .060, .16, near='Chest', sides=6)
        for s in (-1, 1):
            m.put(horn(A(.14 * s, sy + .42, zt(.14 * s, sy + .42) - .05), (.30 * s, .10, 1), A(.08 * s, .22, 0), .40, .040, 6, 7), CRYSTAL, GROWN, near='Chest', edge=.6)
            S.append(cap(A((fx - .14) * s, fy, fz + .03), A((fx + .09) * s, fy, fz - .03), .10, .075, 12, 3)); m.put(plate(A((fx + .03) * s, fy, fz + .03), (.25 * s, 0, 1), (s, .25, 0), .26, .24, .018, .012, g), HIDE, SCALES, near='Chest')
        gm = lambda p: [round(float(p[0]), 3), round(float(p[2]), 3), round(float(p[1]), 3)]
        hz_ = zt(.14, sy + .42) + .25; anchors = dict(seat=['Chest'] + gm((0, sy, sz)), hold_l=['Chest'] + gm((-.20, sy + .50, hz_)), hold_r=['Chest'] + gm((.20, sy + .50, hz_)), foot_l=['Chest'] + gm((-fx - .07, fy, fz + .055)), foot_r=['Chest'] + gm((fx + .07, fy, fz + .055)))
    # ---- the mane down the neck, the ridge along the back, the ridge of the tail
    mh = (.05, .13, .22, .40)[st] * k * big * (1.3 if sire else 1); mr = (.024, .040, .058, .080)[st] * k * big

    def ridge(line, t0, t1, n, hgt, rad, rows=1, bone=None, skipf=None):
        for i in range(n):
            t = t0 + (t1 - t0) * (i + .5) / n; c, r, d, up = line.at(t); back = -d if d[1] > 0 else d
            if skipf and skipf(c + up * r): continue
            for j in range(rows):
                sx = 0 if rows == 1 else (j - (rows - 1) / 2) * rad * 2.3; t_ = 1 - .30 * abs(j - (rows - 1) / 2); p = c + up * r * (.92 if rows == 1 else .86) + A(sx, 0, 0)
                m.gems(p, up + back * .55 + A(sx / max(rad, 1e-6) * .16, 0, 0) + A(g.uniform(-.1, .1), 0, 0), rad * g.uniform(.85, 1.1) * (t_ if rows > 1 else 1), hgt * (t_ if rows > 1 else 1) * g.uniform(.8, 1.2) * (1 + .35 * math.sin(i * 1.9 + j)), near=bone, sides=5 if st >= 2 else 4, jag=.16)
    free = (lambda c: -.85 < c[1] - sy < .70) if seat else None
    ridge(neck, .20, .95, (3, 7, 11, 15)[st], mh, mr, rows=(1, 1, 2, 3)[st], skipf=free)
    ridge(trunk, .22, .80, (3, 5, 8, 11)[st], mh * .85, mr, rows=(1, 1, 1, 2)[st], skipf=free)
    ridge(tail, .12, .86, (4, 7, 9, 12)[st], mh * .70, mr * .85)
    m.step(3)
    ridge(neck, .25, .90, (3, 4, 5, 6)[st], mh * 1.5, mr * 1.15, skipf=free); ridge(trunk, .25, .78, (2, 3, 4, 5)[st], mh * 1.35, mr * 1.15, skipf=free); ridge(tail, .15, .80, (3, 4, 5, 6)[st], mh * 1.1, mr)
    m.step(1)
    # ---- the burst at the end of the tail (a mace on the master)
    c, r, d, up = tail.at(.955); tb = (.07, .16, .28, .52)[st] * k * big
    m.burst(c, d, (.020, .038, .058, .10)[st] * k, tb, (3, 5, 8, 14)[st], 1.15 if st == 3 else .95, near='Tail8')
    m.step(5)
    c2 = tail.at(.90)[0]
    for i in range(6): a = i * 1.05; m.gems(c2, d * .35 + up * math.cos(a) + A(math.sin(a), 0, 0), (.02, .036, .054, .085)[st] * k, tb * .8 * g.uniform(.8, 1.1), near='Tail8', sides=5)
    m.step(1)
    # ---- belly shields from the throat to the root of the tail (with light in the seams on the master), and rows of keeled scales over neck, back and tail on the grown ones
    if st >= 1 and not sire:
        ti = lambda i: whole.cum[i] / whole.len; n = (0, 22, 30, 38)[st]; scutes(m, bv, whole, ti(6), ti(16) + (1 - ti(16)) * .5, n, k, glow=(0, 0, 3, 1)[st])
    if st >= 2 and not sire:
        gl = (0, 0, 4, 1)[st]; R_ = 1.6 * k
        for s_, nn_ in ((-1, 'L'), (1, 'R')):
            armour(m, bv, b['Chest'] + K(0, -.05, .05), [(s_ * 1., y_, z_) for y_, z_ in ((-.45, .75), (-.05, .85), (-.50, .30), (.30, .62))][:4 if st == 3 else 3], R_, (.26 if st == 3 else .22) * k, k, 'Chest', gl)
            if st == 3:
                armour(m, bv, b['Chest'] + K(0, .15, -.15), [(s_ * a_, .75, z_) for a_, z_ in ((.45, .15), (.95, .05), (.40, -.40), (.90, -.50))], R_, .27 * k, k, 'Chest', gl, back=(0, -.3, -1))
                armour(m, bv, b['HindUpper.' + nn_] + K(.10 * s_, 0, -.05), [(s_ * 1., y_, z_) for y_, z_ in ((.10, .25), (-.25, -.10), (.25, -.35))], R_, .24 * k, k, 'HindUpper.' + nn_, gl, back=(0, -.4, -1))
        hy0 = b['Neck4'][1]; cnt = shingles(m, bv, whole, (0, 0, 1.25, 1.35)[st], (0, 0, .080, .118)[st], 1.6 * k, skip=lambda q, nn: (seat and -.62 < q[1] - sy < .50 and q[2] > sz - .30) or q[1] > hy0); print('WYVERN shingles', cnt, flush=True)
    cy = b['Chest'][1]; hy = b['Head'][1]; hz = b['Head'][2]

    def sculpt(V, F, N, jaw):
        if jaw: return V
        u = V / k; big = fbm(u, 1.6, 2, 5); cord = np.clip(1 - np.abs(fbm(u, 2.6, 2, 9)) * 5, 0, 1) ** 2 * 1.5; fine = fbm(u, 8, 2, 3); mus = (.9, .8, 1.15, 1.3)[st]; flat_ = np.ones(len(V))
        if seat: flat_ = np.clip(np.sqrt(((V[:, 1] - sy) / .55) ** 2 + (V[:, 0] / .30) ** 2 + ((V[:, 2] - sz) / .30) ** 2) - .8, 0, 1)      # the seat stays smooth
        front = np.clip(-N[:, 2] * 1.2 + np.clip((V[:, 1] - cy) / k * .8, 0, 1) * N[:, 1] * 1.3 - .25, 0, 1) * np.clip(1.3 - np.abs(V[:, 0]) / (.30 * k), 0, 1) * (V[:, 1] < hy - .25 * hu) * (st < 1); sw = (V[:, 1] * .8 + V[:, 2] * np.clip((V[:, 1] - cy) / k * 1.2, 0, 1)) / (.16 * k); saw = np.abs(np.modf(np.abs(sw))[0])
        return V + N * ((big * .035 - cord * .012 + fine * .004) * mus * k * flat_ + front * (saw - .4) * .030 * k)[:, None]

    def slots(c, n, jaw):
        if sire: return np.full(len(c), CRYSTAL), np.full(len(c), GROWN)
        if jaw: return np.where(n[:, 2] > .55, MOUTH, BELLY), np.full(len(c), SCALES)
        best = np.full(len(c), 1e9); under = np.zeros(len(c), bool)
        for i in range(len(whole.P) - 1):
            a, e = whole.P[i], whole.P[i + 1]; ra, re = whole.R[i], whole.R[i + 1]; ab = e - a; t = np.clip(((c - a) @ ab) / (ab @ ab), 0, 1); p = a + t[:, None] * ab; r = ra + (re - ra) * t; o = c - p; dist = np.linalg.norm(o, axis=1); d_ = unit(ab); up = unit(A(0, -d_[2], d_[1])); up = up if up[2] > 0 else -up
            q = dist < best; best = np.where(q, dist, best); under = np.where(q, ((o @ up) < -.40 * r) & (np.abs(c[:, 0]) < .66 * r) & (dist < 1.5 * r) & (n @ up < .1), under)
        under &= c[:, 1] < hy - .05 * hu
        return np.where(under, BELLY, HIDE), np.full(len(c), SCALES)
    if sire:      # the ancient father: nothing but crystal and light, every part there from the first heart level on
        for q in m.hard:
            sl = int(q['slot'][0]); kd = int(q['kind'][0]) % 32; lit = sl in (GLOW, CLAW, MOUTH) or kd in (LIGHT, IRIS, WETBLACK, ARC); n_ = len(q['V']); q['slot'] = np.full(n_, GLOW if lit else CRYSTAL); q['kind'] = np.full(n_, LIGHT if kd in (LIGHT, IRIS, WETBLACK, ARC) else GROWN); q['tint'] = np.zeros(n_, int)
    return m, dict(want=P['want'], sculpt=sculpt, slots=slots, vox=P['vox'], fill=1.2, soft=3, facet=sire), anchors


def posed(L, r, turns):
    """the model with bones turned (name: (axis, degrees)), to see how the skin follows"""
    at = r['at']; par = r['par']; names = r['names']; nb = len(names); M = [None] * nb

    def rot(ax, deg):
        a = math.radians(deg); x, y, z = unit(A(*ax)); c, s_ = math.cos(a), math.sin(a); return np.array([[c + x * x * (1 - c), x * y * (1 - c) - z * s_, x * z * (1 - c) + y * s_], [y * x * (1 - c) + z * s_, c + y * y * (1 - c), y * z * (1 - c) - x * s_], [z * x * (1 - c) - y * s_, z * y * (1 - c) + x * s_, c + z * z * (1 - c)]])

    def get(i):
        if M[i] is None:
            R = rot(*turns[names[i]]) if names[i] in turns else np.eye(3); loc = (R, at[i] - R @ at[i]); pr = get(par[i]) if par[i] >= 0 else (np.eye(3), np.zeros(3)); M[i] = (pr[0] @ loc[0], pr[0] @ loc[1] + pr[1])
        return M[i]
    V = np.zeros_like(L['V']); N = np.zeros_like(L['N'])
    for i in range(nb):
        w = L['W'][:, i:i + 1]
        if w.max() > 0: R, t = get(i); V += w * (L['V'] @ R.T + t); N += w * (L['N'] @ R.T)
    q = dict(L); q['V'] = V; q['N'] = unit(N); return q


def man():
    """a plain grey standing man of 1.85 m, to measure the pets against"""
    parts = [ball((0, 0, 1.73), (.10, .115, .12)), cap((0, 0, 1.05), (0, 0, 1.48), .17, .20, 12, 3, (1, .62)), cap((0, 0, 1.52), (0, 0, 1.62), .06, .06, 8, 2)]
    for s in (-1, 1): parts += [cap((.10 * s, 0, .98), (.11 * s, 0, .52), .085, .06, 10, 3), cap((.11 * s, 0, .52), (.11 * s, 0, .08), .058, .045, 10, 3), cap((.11 * s, -.03, .04), (.11 * s, .14, .03), .045, .04, 8, 2), cap((.24 * s, 0, 1.45), (.27 * s, 0, 1.15), .055, .045, 8, 3), cap((.27 * s, 0, 1.15), (.28 * s, .05, .88), .045, .038, 8, 3)]
    V, F = W.join(*parts); n = len(V); return dict(V=V, N=W.normals(V, F), T=F[:, ::-1], show=np.full(n, ACCENT), kind=np.full(n, SKIN), tint=np.zeros(n, int), ao=np.ones(n), edge=np.full(n, .5))


def pictures(made, pic):
    os.makedirs(pic, exist_ok=True); M = man(); lv = {s: pets.at_level(L, 5 if s != 'sire' else 5) for s, L in made.items()}; four = [s for s in (0, 1, 2, 3) if s in lv]
    if len(four) == 4:
        items = []
        for s in four: items += [(lv[s], 38), (M, 38)]
        pets.stage(items, LOOK, os.path.join(pic, 'sheet.jpg'), 78, pad=.35); pets.stage([(lv[s], 180) for s in four], LOOK, os.path.join(pic, 'outline_back.jpg'), 62, black=True, pad=.5); pets.stage([(lv[s], 90) for s in four], LOOK, os.path.join(pic, 'outline_side.jpg'), 62, black=True, pad=.5)
        pets.stage([(pets.at_level(made[s], 1), 38) for s in four], LOOK, os.path.join(pic, 'sheet_level1.jpg'), 78, pad=.35)
    if 'sire' in lv and 3 in lv and 'sire' in WANT: pets.stage([(lv[3], 38), (lv['sire'], 38)], LOOK, os.path.join(pic, 'sire_beside_master.jpg'), 60, pad=.5); pets.stage([(lv['sire'], 180), (lv['sire'], 90)], LOOK, os.path.join(pic, 'sire_outline.jpg'), 50, black=True, pad=.5)
    turns = {'Neck2': ((0, 0, 1), 22), 'Neck3': ((1, 0, 0), -14), 'Head': ((0, 0, 1), 18), 'Jaw': ((1, 0, 0), -24), 'Tail2': ((0, 0, 1), 12), 'Tail4': ((0, 0, 1), 16), 'Tail6': ((0, 0, 1), 18), 'WingArm.R': ((0, 1, 0), -38), 'WingArm.L': ((0, 1, 0), 38), 'WingFore.R': ((0, 1, 0), 30), 'WingFore.L': ((0, 1, 0), -30), 'WingFinger2.R': ((0, 0, 1), -18), 'WingFinger3.R': ((0, 0, 1), -34), 'WingFinger2.L': ((0, 0, 1), 18), 'WingFinger3.L': ((0, 0, 1), 34), 'HindUpper.L': ((1, 0, 0), 28), 'HindLower.L': ((1, 0, 0), -20), 'HindUpper.R': ((1, 0, 0), -22), 'Chest': ((1, 0, 0), 8)}
    for s in lv:
        if s in WANT and s in RAWS: show([posed(lv[s], RAWS[s], turns)], os.path.join(pic, 'pose_%s.jpg' % s), LOOK, view=(-.62, 1., .28), wide=1700, high=1000, zoom=1.25)
    for s in lv:
        if s in WANT: show([lv[s]], os.path.join(pic, 'close_%s.jpg' % s), LOOK, view=(-.62, 1., .28), wide=1700, high=1000, zoom=1. if s == 0 else 1.9); show([lv[s]], os.path.join(pic, 'side_%s.jpg' % s), LOOK, view=(-1., .12, .12), wide=1700, high=900); show([lv[s]], os.path.join(pic, 'top_%s.jpg' % s), LOOK, view=(-.35, -.6, 1.), wide=1500, high=1000, zoom=1. if s == 0 else 2.2)


if __name__ == '__main__':
    RAWS = {}; arg = sys.argv[sys.argv.index('--') + 1:]; raw, out, pic = arg[:3]; what = arg[3:] or ['0', '1', '2', '3']; os.makedirs(out, exist_ok=True); cache = os.path.join(HERE, 'cache'); os.makedirs(cache, exist_ok=True); WANT = [int(x) if x.isdigit() else x for x in what if x.isdigit() or x == 'sire']
    if 'sire' in WANT:
        bpy.ops.wm.read_factory_settings(use_empty=True); m, kw, an = build(os.path.join(raw, 'raw_%s_3.bin' % KEY), 3, True); path = os.path.join(out, 'pet_%s_sire.bytes' % KEY); L = m.finish(path, **kw); pickle.dump(L, open(os.path.join(cache, 'Lsire.pkl'), 'wb')); RAWS['sire'] = m.r
        print('WYVERN sire: triangles %d, slots %s, kinds %s, outward %.3f, file %d KB' % (len(L['T']), np.unique(L['show']), np.unique(L['kind']), pets.outward(L), os.path.getsize(path) // 1024), flush=True)
    for st in [x for x in WANT if x != 'sire']:
        bpy.ops.wm.read_factory_settings(use_empty=True); m, kw, an = build(os.path.join(raw, 'raw_%s_%d.bin' % (KEY, st)), st); path = os.path.join(out, 'pet_%s_s%d.bytes' % (KEY, st)); L = m.finish(path, **kw); pickle.dump(L, open(os.path.join(cache, 'L%d.pkl' % st), 'wb')); RAWS[st] = m.r
        print('WYVERN stage %d: triangles at heart level 1 to 5: %s, outward %.3f, file %d KB' % (st, [pets.count(L, q) for q in range(1, 6)], pets.outward(L), os.path.getsize(path) // 1024), flush=True)
        if an:
            f = os.path.join(HERE, 'anchors.json'); d = json.load(open(f)) if os.path.exists(f) else {}; d[str(st)] = an; json.dump(d, open(f, 'w'), indent=1)
    if 'nopics' not in what:
        made = {}
        for s in (0, 1, 2, 3, 'sire'):
            f = os.path.join(cache, 'L%s.pkl' % s)
            if os.path.exists(f): made[s] = pickle.load(open(f, 'rb'))
        pictures(made, pic)
