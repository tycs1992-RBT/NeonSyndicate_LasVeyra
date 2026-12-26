"""Run 7, becoming one: the five beings the hero and a Master pet become, on the hero's own skeleton (62 bones).
blender -b --factory-startup -t 4 -P one_bodies.py -- <raw folder> <out folder> <picture folder> [archetype ... | first | sheet:<archetype>]
Soft skin is fused and takes its weights from the hero's plain body; tail and wings get their weights from the chain of their bones."""
import os, sys, math, struct, pickle
import numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, 'C:/games/NeonSyndicate_LookRevamp/tools/look/blender/stages')
import bpy, stage_raw
pets = stage_raw.hook()
from clay import *
import clay
from mathutils import Vector
from mathutils.bvhtree import BVHTree
sm = lambda x: float(np.clip(x, 0, 1)) ** 2 * (3 - 2 * float(np.clip(x, 0, 1)))
SD = lambda s: 'R' if s > 0 else 'L'
LOOKS = dict(
    quartz_guide={HIDE: (.50, .66, .86), BELLY: (.72, .74, .76), CRYSTAL: (.45, .80, .97), GLOW: (.25, .85, 1.), CLAW: (.05, .05, .06), MEMBRANE: (.40, .68, .88), MOUTH: (.35, .16, .17), ACCENT: (.6, .7, .8), 'scale': 105},
    ash_warden={HIDE: (.24, .19, .15), BELLY: (.20, .16, .13), CRYSTAL: (.75, .35, .12), GLOW: (1., .33, .05), CLAW: (.20, .16, .13), MEMBRANE: (.3, .2, .2), MOUTH: (.12, .05, .04), ACCENT: (.3, .25, .2), 'scale': 34},
    storm_skimmer={HIDE: (.62, .70, .80), BELLY: (.84, .86, .90), CRYSTAL: (.45, .86, .92), GLOW: (.15, .92, .90), CLAW: (.20, .27, .36), MEMBRANE: (.45, .62, .78), MOUTH: (.10, .05, .08), ACCENT: (.4, .5, .6), 'scale': 90},
    neon_jackal={HIDE: (.030, .031, .036), BELLY: (.060, .060, .068), CRYSTAL: (.04, .62, .60), GLOW: (.25, 1., .92), CLAW: (.015, .015, .017), ACCENT: (.75, .38, .08), MOUTH: (.22, .05, .06), MEMBRANE: (.1, .1, .1), 'scale': 30},
    violet_wyvern={HIDE: (.050, .030, .100), BELLY: (.17, .11, .20), CRYSTAL: (.56, .30, .95), GLOW: (.72, .38, 1.), CLAW: (.045, .035, .055), ACCENT: (.5, .5, .5), MEMBRANE: (.15, .055, .25), MOUTH: (.22, .07, .12), 'scale': 60})
ORDER = ['quartz_guide', 'ash_warden', 'storm_skimmer', 'neon_jackal', 'violet_wyvern']
TIP = A(2.15, -.68, 1.35); TEND = A(0, -1.42, .47)


def spike(p, d, up, L, r, bend=.55, n=6): d = unit(A(*d)); up = unit(A(*up)); t = np.linspace(0, 1, 6)[:, None]; P = A(*p) + d * L * t - up * L * bend * t ** 2; return tube(P, r * (1 - t[:, 0] ** 1.4 * .97), n)


def chainw(m, P, J, names, root, rb=.7):
    """weights along a chain of bones: each stretch follows its bone, eased over the joints, the first one eased into the root bone"""
    P = np.atleast_2d(np.array(P, float)); J = np.array(J, float); Wt = np.zeros((len(P), len(m.names))); best = np.full(len(P), 1e9); seg = np.zeros(len(P), int); fr = np.zeros(len(P)); idx = [m.names.index(n) for n in names]; ri = m.names.index(root); last = len(J) - 2
    for i in range(len(J) - 1):
        a, e = J[i], J[i + 1]; ab = e - a; t = ((P - a) @ ab) / (ab @ ab); tc = np.clip(t, 0, 1); d = np.linalg.norm(P - (a + tc[:, None] * ab), axis=1); q = d < best; best[q] = d[q]; seg[q] = i; fr[q] = (t if i == 0 else tc)[q]
    for k in range(len(P)):
        i = seg[k]; f = fr[k]; w = {idx[i]: 1.}
        if i > 0 and f < .25: w[idx[i - 1]] = .5 * (1 - f / .25)
        if i < last and f > .75: w[idx[i + 1]] = .5 * (f - .75) / .25
        tot = sum(w.values()); wr = (1 - sm(f / rb)) if i == 0 else 0.
        for j, x in w.items(): Wt[k, j] += x / tot * (1 - wr)
        Wt[k, ri] += wr
    return Wt


def skinw(m, V):
    t, w = B.onto(m.src, np.array(V, float)); return (m.r['W'][t] * w[:, :, None]).sum(1)


def proxy(m, VF, Wt):
    """adds a piece with its own weights to the body the skin weights are read from"""
    V, F = VF; n = len(m.r['V']); m.r['V'] = np.concatenate([m.r['V'], V]); m.r['W'] = np.concatenate([m.r['W'], Wt]); m.src = (m.r['V'], np.concatenate([m.src[1], np.asarray(F) + n]))


def putw(m, vf, slot, kind, wrow, **k): m.put(vf, slot, kind, wt=np.repeat(np.array(wrow)[None], len(vf[0]), 0), **k)


class Surf:
    def __init__(s, m): v = float((m.r['V'].max(0) - m.r['V'].min(0)).max() * .8) / 120; s.bv = m.skin(v, 1.2, 3)

    def __call__(s, o, d):
        d = unit(A(*d)); h = s.bv.ray_cast(Vector(A(*o)), Vector(d), 4.)
        if h[0] is None: return None
        n = np.array(h[1]); return np.array(h[0]), (n if n @ d < 0 else -n)


# ---------------------------------------------------------------- the body all five share
def body(m, p):
    b = m.b; S = m.soft; bk, ar, lg, nk = p['bk'], p['ar'], p['lg'], p['nk']; sx = float(b['UpperArm.R'][0]); tx = float(b['Thigh.R'][0]); hs = (float(b['Hand.R'][2]) - float(b['Index.1.R'][2])) / .129; ax = sx + .012; rx = sx - .066 * ar - .022; p.update(sx=sx, tx=tx, hs=hs, rx=rx, ax=ax)
    S += [ball((0, -.005, .965), (min(.150 * bk, tx + .07 * lg), .118 * bk, .125)), cap((0, .005, 1.03), (0, 0, 1.22), .118 * bk, .122 * bk, 16, 4, (min(1., rx / (.122 * bk)), .80), (0, 1, 0)), ball((0, 0, 1.37), (rx, .165 * bk, .19)), ball((0, -.025, 1.48), (rx + .02, .130 * bk, .11)),
          cap((-sx * .9, -.01, 1.53), (sx * .9, -.01, 1.53), .075 * ar, .075 * ar, 12, 3)]
    for s in (-1, 1):
        S += [ball((s * rx * .50, .105 * bk, 1.445), (rx * .58, .052 * bk, .085)), cap((s * rx * .9, -.06, 1.45), (s * .10 * bk, -.05, 1.12), .085 * bk, .05, 10, 3), cap((s * .05, -.03, 1.63), (s * sx * .8, -.02, 1.56), .05 * nk, .06 * ar, 10, 3),
              ball((s * (sx + .015), 0, 1.525), (.088 * ar, .092 * ar, .095 * ar)), cap((s * ax, 0, 1.49), (s * ax, 0, 1.26), .066 * ar, .055 * ar, 14, 4), ball((s * ax, .022, 1.39), (.058 * ar, .060 * ar, .09)), ball((s * ax, -.025, 1.40), (.055 * ar, .055 * ar, .10)),
              cap((s * ax, 0, 1.215), (s * sx, 0, 1.035), .058 * ar, .046 * ar, 14, 4), ball((s * ax, 0, 1.16), (.060 * ar, .064 * ar, .085)),
              ball((s * tx * .9, -.075, .965), (.095 * bk, .095 * bk, .105)), cap((s * (tx + .01), 0, .89), (s * tx, .005, .50), min(.094 * lg, sx - .05 - tx), .064 * lg, 16, 4), ball((s * (tx + .01), .035, .74), (.080 * lg, .080 * lg, .15)), ball((s * tx, -.04, .72), (.070 * lg, .070 * lg, .14)),
              ball((s * tx, .02, .485), .062 * lg), cap((s * tx, 0, .46), (s * tx, -.005, .10), .060 * lg, .042 * lg, 14, 4), ball((s * tx, -.04, .37), (.055 * lg, .062 * lg, .11)), ball((s * tx, .06, .048), (.050 * lg, .125, .045)), ball((s * tx, -.035, .055), (.042, .05, .05))]
        v = ball((s * (sx - .004), .004, .888), (.028 * hs * p['fist'], .050 * hs * p['fist'], .074 * hs), 14, 8); m.put(v, HIDE, p['cover'], wt=m.bone('Hand.' + SD(s), len(v[0]))); v = cap((s * sx, 0, 1.045), (s * sx, 0, .975), .045 * ar, .040 * ar, 12, 3); m.put(v, HIDE, p['cover'], wt=m.bone('Forearm.' + SD(s), len(v[0])))
        for z in (1.07, 1.15, 1.23): S.append(ball((s * .042, .104 * bk, z), (.040, .036, .037)))
        for dx in (-.032, 0, .032): m.put(clay.claw((s * tx + dx, .15, .04), (dx * 3, 1, -.2), (0, 0, 1), .085, .017), CLAW, HORN, near='Foot.' + SD(s))
        m.put(clay.claw((s * tx, -.07, .06), (0, -1, .1), (0, 0, 1), .05, .014), CLAW, HORN, near='Foot.' + SD(s))
        fr = .0118 * hs * p['fist']
        for fn in ('Index', 'Middle', 'Ring', 'Little', 'Thumb'):
            q = [b['%s.%d.%s' % (fn, i, SD(s))] for i in (1, 2, 3)]; d = unit(q[2] - q[1]); tip = q[2] + d * np.linalg.norm(q[2] - q[1]) * .85; q.append(tip); k = 1.12 if fn == 'Thumb' else 1.
            for i in range(3): v = cap(q[i], q[i + 1], fr * k * (1.08 - .08 * i), fr * k * (1. - .1 * i), 8, 2); m.put(v, HIDE, p['cover'], wt=m.bone('%s.%d.%s' % (fn, i + 1, SD(s)), len(v[0])))
            v = clay.claw(tip - d * .006, d, (s, -.3 if fn != 'Thumb' else .6, 0), .038 * hs, fr * .95, 6, .45); m.put(v, CLAW, HORN, wt=m.bone('%s.3.%s' % (fn, SD(s)), len(v[0])))
    c = b['Head'] + A(0, -.015, .125) + A(*p.get('hoff', (0, 0, 0))); p['c'] = c; S.append(cap((0, -.015, 1.56), c + A(0, -.03, -.07), .082 * nk, .068 * nk, 14, 4)); return c


def head(m, c, ml, mr, sk=(.085, .105, .092), jawr=.034, brow=.020, eye=.018, eo=None, teeth=5, fang=.030, jawl=.93):
    eo = eo or (sk[0] * .59, sk[1] * .70, .030); S = m.soft; S.append(ball(c, sk)); S.append(cap(c + A(0, .06, -.020), c + A(0, .06 + ml, -.045), mr, mr * .64, 14, 4, (1, .82))); S.append(ball(c + A(0, .075 + ml, -.035), (mr * .52, mr * .5, mr * .42)))
    for s in (-1, 1):
        S.append(ball(c + A(s * sk[0] * .72, .015, -.045), (.040, .050, .045))); S.append(cap(c + A(s * .022, .100, .040), c + A(s * sk[0] * .98, .045, .052), brow, brow * 1.2, 10, 3))
        ec = c + A(s * eo[0], eo[1], eo[2]); out = (s * .55, .8, .05); m.eye(ec, out, eye); m.lids(ec, out, eye, .45, 1.15)
        for i in range(teeth):
            f = (i + .5) / teeth; y = c[1] + .085 + ml * f * .95; x = mr * (.80 - .30 * f); L = fang if i == teeth - 1 else .016 + .004 * (i % 2)
            m.put(spike((s * x, y, c[2] - .062 + .012 * f), (s * .1, .05, -1), (0, -1, 0), L, L * .26, .2, 5), CLAW, HORN, near='Head', tint='ivory'); m.put(spike((s * x * .8, y - .012, c[2] - .088 + .006 * f), (s * .1, .05, 1), (0, -1, 0), L * .8, L * .22, .2, 5), CLAW, HORN, near='Jaw', tint='ivory')
    m.jaw.append(cap(c + A(0, .02, -.094), c + A(0, .05 + ml * jawl, -.086), jawr * 1.2, jawr * .78, 12, 3, (1.05, .62)))


def gauntlet(m, p, sf, s, spikes=3, big=1.):
    b = m.b; g = m.g; sx, ax, ar, hs = p['sx'], p['ax'], p['ar'], p['hs']; fa = 'Forearm.' + SD(s); hd = 'Hand.' + SD(s)
    for a, zc, w in ((0, 1.10, 1.), (55, 1.085, .9), (-55, 1.085, .9), (110, 1.11, .8), (-110, 1.11, .8)):
        q = math.radians(a); d = A(s * math.cos(q), math.sin(q), 0); h = sf(A(s * ax, 0, zc) + d * .4, -d)
        if h: m.put(plate(h[0] + h[1] * .004, h[1], (0, 0, 1), .075 * ar * w, .21 * big, .009, .020, g), CRYSTAL, GROWN, h[0], near=fa)
    for i in range(spikes): m.gems(A(s * (ax + .045 * ar), -.035 - .02 * i, 1.06 + .05 * i), (s * (.45 + .1 * i), -.35, 1), .020 * big, (.20 - .035 * i) * big, CRYSTAL, fa, sides=5)
    m.burst(A(s * (ax + .05 * ar), -.03, 1.17), (s * .6, -.45, .8), .022 * big, .15 * big, 5, .9, CRYSTAL, fa)
    for i in range(4): m.gems(A(s * (ax + .048 * ar - .004 * i), .02 - .012 * i, 1.13 - .035 * i), (s * 1, -.1 + .1 * i, .55), .014 * big, (.09 - .012 * i) * big, CRYSTAL, fa)
    m.ringlet((s * sx, 0, 1.005), (0, 0, 1), .052 * ar, .0055, fa); m.ringlet((s * ax, 0, 1.20), (0, 0, 1), .066 * ar, .0055, fa)
    hx = s * (sx - .004 + .030 * hs * p['fist']); m.put(plate((hx, .004, .895), (s, 0, 0), (0, 0, 1), .086 * hs, .125 * hs, .007, .012, g), CRYSTAL, GROWN, near=hd)
    v, f = flat(*ball((hx + s * .010, .004, .893), (.011, .023 * hs, .023 * hs), 8, 6)); m.put((v, f), GLOW, GROWN, near=hd, edge=.05); m.ringlet((hx + s * .008, .004, .893), (s, 0, 0), .030 * hs, .004, hd)
    for i, fn in enumerate(('Index', 'Middle', 'Ring', 'Little')): k = b['%s.1.%s' % (fn, SD(s))]; m.gems(k + A(s * .012 * hs, 0, .012), (s * .8, 0, -.5), .009 * hs, .035 * hs, CRYSTAL, hd)


def heart(m, sf, z=1.415, r=.046):
    h = sf((0, 1., z), (0, -1, 0)); p0 = h[0] if h else A(0, .17, z); v, f = flat(*ball(p0 + A(0, .004, 0), (r, r * .42, r), 10, 6)); m.put((v, f), GLOW, GROWN, near='Chest', edge=.05); m.ringlet(p0 + A(0, .006, 0), (0, 1, 0), r * 1.22, .006, 'Chest')
    for i in range(6): a = i * math.pi / 3 + .52; d = A(math.cos(a), .22, math.sin(a)); m.gems(p0 + A(math.cos(a), -.25, math.sin(a)) * r * 1.2, d, r * .34, r * (1.5 if i % 3 else 2.1), CRYSTAL, 'Chest', sides=4)
    return p0


def tail(m, R, used=6, end=None):
    b = m.b; J = [b['Tail.%d' % i] for i in range(1, used + 1)]; E = TEND if end is None else A(*end); P0 = [A(0, -.07, .985)] + J + [E]; P, Rr = curve(P0, R, 4); m.soft.append(tube(P, Rr, 14))
    Jc = J + [E]; nm = ['Tail.%d' % i for i in range(1, used + 1)]; vf = tube(P, Rr * .9, 8); proxy(m, vf, chainw(m, vf[0], Jc, nm, 'Hips')); return P, Rr


def wing(m, s, spar, ts, lens, ribs=(), scal=0., ribr=.012, ribslot=HIDE, ribkind=SCALES, lean=.22, glow=()):
    b = m.b; nm = ['Wing.%d.%s' % (i, SD(s)) for i in (1, 2, 3, 4)]; J = [b[n] for n in nm] + [A(s * TIP[0], TIP[1], TIP[2])]; P, R = curve(J, spar, 10); v = tube(P, R, 8); m.put(v, HIDE, SCALES, wt=chainw(m, v[0], J, nm, 'Chest', .5))
    dr = unit(J[1] - J[0]); m.soft.append(cap(J[0] - dr * .06 + A(0, .03, 0), J[0] + dr * .24, .085, .052, 12, 3)); m.soft.append(ball(J[0] + A(-s * .03, .04, -.03), (.085, .07, .12))); vf = cap(J[0] - dr * .02, J[0] + dr * .24, .06, .045, 8, 2); proxy(m, vf, chainw(m, vf[0], J, nm, 'Chest', .9)); K = len(P); seg = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))]); t = seg / seg[-1]; ln = np.interp(t, ts, lens); rb = [0.] + list(ribs) + [1.]
    if scal:
        for i in range(len(rb) - 1): q = (t >= rb[i]) & (t <= rb[i + 1]); ln[q] *= 1 - scal * np.sin(math.pi * (t[q] - rb[i]) / (rb[i + 1] - rb[i]))
    dirs = np.stack([s * (.05 + .45 * t ** 2), -lean - 0 * t, -1 + .25 * t ** 3], 1); dirs /= np.linalg.norm(dirs, axis=1, keepdims=True); Wc = chainw(m, P, J, nm, 'Chest', .5); rows = 9; u = np.linspace(0, 1, rows)
    G = np.array([[P[k] + dirs[k] * ln[k] * u[a] + A(0, -1, 0) * .05 * math.sin(math.pi * u[a]) * math.sin(math.pi * t[k]) for k in range(K)] for a in range(rows)]); wt = np.tile(Wc, (rows, 1)); m.put(sheet(G, .002), MEMBRANE, WING, wt=np.concatenate([wt, wt]))
    for tr in ribs: k = int(np.argmin(np.abs(t - tr))); putw(m, tube(G[:, k], ribr * (1 - u * .82), 6), ribslot, ribkind, Wc[k])
    for tr in glow: k = int(np.argmin(np.abs(t - tr))); putw(m, tube(G[:, k] + A(0, -.004, 0), .0045, 4), GLOW, LIGHT, Wc[k])
    return P, R, Wc, G, t


def crest(m, sf, zs, r, h, d=(0, -1, .55), slot=CRYSTAL, wob=.15, sides=4):
    for i, z in enumerate(zs):
        q = sf((0, -1., z), (0, 1, 0))
        if q: k = 1 + wob * math.sin(i * 2.1); m.gems(q[0] + A(0, .012, 0), A(*d) + A(m.g.uniform(-.08, .08), 0, m.g.uniform(-.1, .1)), r * k, h * k, slot, None, sides=sides)


def tailcrest(m, P, R, ks, r, h, slot=CRYSTAL, horn=False):
    for k in ks:
        p = P[k] + A(0, 0, R[k] * .8); d = unit(P[min(k + 1, len(P) - 1)] - P[k - 1]); dd = A(0, 0, 1) - d * .5; w = skinw(m, [P[k]])[0]; f = 1 - .5 * k / len(P)
        if horn: putw(m, spike(p, dd, -d, h * f, r * f, .3, 5), CLAW, HORN, w)
        else: putw(m, gem(p - unit(dd) * r, dd, r * f, h * f, m.g, sides=4, chips=0), slot, GROWN, w)


def guard(m, p, sf, slot, kind, w=.15, thigh=True, shin=False, hips=True):
    """overlapping plates over hips, seat, thighs (and shins): no bare seat"""
    g = m.g
    for s in (-1, 1):
        if hips:
            for o, d in (((s * .6, 0, .99), (-s, 0, 0)), ((s * .6, -.5, .96), (-s, .8, 0)), ((s * .11, -.8, 1.0), (0, 1, 0)), ((s * .12, -.8, .88), (0, 1, 0)), ((s * .6, .45, .98), (-s, -.7, 0))):
                h = sf(o, d)
                if h: m.put(plate(h[0] + h[1] * .005, h[1], (0, 0, -1), w * 1.1, w * 1.25, .012, .022, g), slot, kind, h[0], near='Hips')
        for on, zs, bone, k in ((thigh, (.78, .64), 'Thigh.', 1.), (shin, (.36, .24), 'Shin.', .75)):
            if not on: continue
            for zc in zs:
                for a in (20, 90, 160, -150) if bone == 'Thigh.' else (0, 80, -80):
                    q = math.radians(a); d = A(math.sin(q) * s, math.cos(q), 0); h = sf(A(s * p['tx'], 0, zc) + d * .5, -d)
                    if h: m.put(plate(h[0] + h[1] * .005, h[1], (0, 0, -1), w * k, w * 1.3 * k, .011, .020, g), slot, kind, h[0], near=bone + SD(s))


def fixw(m, p, L):
    """parts keep to their own bones: nothing of hips, legs, belly or tail follows an arm, nothing of forearm and hand follows hips or legs"""
    nm = m.names; arm = [i for i, n in enumerate(nm) if n.split('.')[0] in ('Forearm', 'Hand', 'Index', 'Middle', 'Ring', 'Little', 'Thumb')]; bod = [i for i, n in enumerate(nm) if n.split('.')[0] in ('Hips', 'Spine', 'Thigh', 'Shin', 'Foot', 'Tail')]; V = L['V']; Wt = L['W'].copy(); isarm = np.zeros(len(V), bool)
    for s in (-1, 1): a = A(s * p['ax'], 0, 1.30); e = A(s * p['sx'], 0, 1.0); ab = e - a; t = np.clip(((V - a) @ ab) / (ab @ ab), 0, 1); isarm |= np.linalg.norm(V - (a + t[:, None] * ab), axis=1) < .075 * p['ar']
    ua = [i for i, n in enumerate(nm) if n.startswith('UpperArm')]; asum = Wt[:, arm].sum(1); bsum = Wt[:, bod].sum(1); low = V[:, 2] < 1.3; toarm = low & (asum > 1e-3) & (bsum > 1e-3) & isarm & (asum + Wt[:, ua].sum(1) >= bsum); tobody = low & (asum > 1e-3) & (bsum > 1e-3) & ~toarm
    Wt[np.ix_(toarm, bod)] = 0; Wt[np.ix_(tobody, arm)] = 0; L['W'] = Wt / np.maximum(Wt.sum(1, keepdims=True), 1e-9); fa = L['W'][:, arm].sum(1) > .5; fb = L['W'][:, bod].sum(1) > .5; T = L['T']; bad = fa[T].any(1) & fb[T].any(1); L['T'] = T[~bad]; print('fixw: triangles cut that tied an arm to hips or legs: %d' % bad.sum(), flush=True); mixed = int(((L['W'][:, arm].sum(1) > 1e-3) & (L['W'][:, bod].sum(1) > 1e-3)).sum()); print('fixw: kept to the arm %d, kept to the body %d, corners still mixing arm and hip %d' % (toarm.sum(), tobody.sum(), mixed), flush=True)


def shoulder(m, p, s, r, h, n=4): m.burst((s * (p['sx'] + .03), -.01, 1.60), (s * .55, -.2, 1), r, h, n, .9, CRYSTAL, 'UpperArm.' + SD(s))


def shingles(m, bv, line, span, w0, upv, reach=.3, tint=None, skip=None):
    """rows of overlapping scale shingles round a line through a part (given from where the free edges point to): after pets.Pet.shingles, for upright parts"""
    line = np.array(line, float); seg = np.linalg.norm(np.diff(line, axis=0), axis=1); cum = np.concatenate([[0], np.cumsum(seg)]); at = lambda q: np.array([np.interp(q, cum, line[:, k]) for k in range(3)]); V = []; F = []; ed = []; dm = []; P = []; q = 0.; row = 0
    while q < cum[-1]:
        c = at(q); t = unit(at(min(q + .01, cum[-1])) - at(max(q - .01, 0))); side = unit(np.cross(t, A(*upv))); up = np.cross(side, t); rad = []
        for th in np.linspace(-span, span, 9):
            d = up * math.cos(th) + side * math.sin(th); h = bv.ray_cast(Vector(c + d * reach), Vector(-d), reach)
            if h[0] is not None: rad.append(np.linalg.norm(np.array(h[0]) - c))
        if not rad: q += w0; continue
        rho = float(np.median(rad)); n = int(np.clip(round(2 * span * rho / w0), 3, 15)); w = 2 * span * rho / n * 1.25; ln = w * 1.20
        for j in range(n):
            th = -span + 2 * span * (j + .5 + (.5 if row % 2 else 0)) / n
            if th > span: continue
            d = up * math.cos(th) + side * math.sin(th); h = bv.ray_cast(Vector(c + d * reach), Vector(-d), reach)
            if h[0] is None: continue
            pp = np.array(h[0]); nn = unit(np.array(h[1]))
            if nn @ d < 0: nn = -nn
            if nn @ d < .35 or (skip is not None and skip(pp, nn)): continue
            bk = -t - nn * (-t @ nn)
            if np.linalg.norm(bk) < .2: continue
            bk = unit(bk); x = np.cross(bk, nn); k = m.g.uniform(.9, 1.1); lift = w * .11 * k
            v = [pp - bk * ln * .34 - nn * .0022, pp - x * w * .5 + bk * ln * .05 + nn * lift * .4, pp + x * w * .5 + bk * ln * .05 + nn * lift * .4, pp - x * w * .24 + bk * ln * .62 * k + nn * lift, pp + x * w * .24 + bk * ln * .62 * k + nn * lift, pp + bk * ln * .16 + nn * (lift * .7 + w * .07)]
            o = len(V); V += v
            for a, b_, e in [(0, 2, 5), (0, 5, 1), (1, 5, 3), (5, 2, 4), (5, 4, 3)]:
                if np.cross(v[b_] - v[a], v[e] - v[a]) @ nn < 0: b_, e = e, b_
                F.append((o + a, o + b_, o + e))
            ed += [.10, .45, .45, 1., 1., .70]; dm += [.40, .85, .85, 1., 1., 1.]; P += [pp] * 6
        q += ln * .56; row += 1
    if not V: return 0
    V = np.array(V); F = np.array(F); i = F.ravel(); wt = skinw(m, P); m.put((V[i], np.arange(len(i)).reshape(-1, 3), np.array(ed)[i]), HIDE, SCALES, wt=wt[i], tint=tint, dim=np.array(dm)[i]); return len(V) // 6


def scaled(m, p, sf, P, w0):
    """the dragon's shingles on back, neck, outer arms, outer legs and tail"""
    bel = lambda q, n: q[1] > .02 and n[1] > .25; n = shingles(m, sf.bv, [(0, 0, .84), (0, 0, 1.62)], 1.5, w0, (0, -1, 0), .5, skip=bel) + shingles(m, sf.bv, [(0, 0, 1.60), (0, .03, 1.86)], 1.2, w0 * .8, (0, -1, 0), .25) + shingles(m, sf.bv, P[::-1], 1.25, w0 * .85, (0, 0, 1), .2)
    for s in (-1, 1): n += shingles(m, sf.bv, [(s * p['tx'], 0, .50), (s * (p['tx'] + .01), 0, .92)], 2.5, w0, (s, -.3, 0), .22) + shingles(m, sf.bv, [(s * p['tx'], 0, .12), (s * p['tx'], 0, .47)], 1.45, w0 * .8, (s, -.4, 0), .16) + shingles(m, sf.bv, [(s * p['ax'], 0, 1.24), (s * p['ax'], 0, 1.56)], 1.5, w0 * .85, (s, -.25, 0), .18)
    print('shingles', n, flush=True)


# ---------------------------------------------------------------- the five
def quartz_guide(m):
    p = dict(bk=1.08, ar=1.10, lg=1.08, nk=1.1, fist=1.05, cover=SCALES); c = body(m, p); head(m, c, .18, .062, sk=(.092, .115, .098), jawr=.038, teeth=5, fang=.028); P, R = tail(m, [.085, .08, .07, .06, .05, .04, .03, .02]); g = m.g
    W_ = [wing(m, s, [.040, .032, .026, .018, .006], [0, .12, .4, .7, .9, 1], [.38, .62, 1.0, 1.0, .6, .03], ribs=(.3, .52, .74), scal=.22, ribr=.010, ribslot=CRYSTAL, ribkind=GROWN) for s in (-1, 1)]; sf = Surf(m)
    for s in (-1, 1):
        gauntlet(m, p, sf, s); m.gems(c + A(s * .045, -.03, .075), (s * .28, -1, .50), .026, .34, CRYSTAL, 'Head', sides=5); m.gems(c + A(s * .072, -.02, .035), (s * .62, -1, .18), .020, .20, CRYSTAL, 'Head', sides=5); m.gems(c + A(s * .078, .0, -.02), (s * .8, -.8, -.2), .014, .11, CRYSTAL, 'Head')
        for i in range(3): m.gems((s * (p['sx'] + .03 + .02 * i), -.02 + .03 * i, 1.58), (s * (.5 + .3 * i), -.2, 1), .022, .15 - .03 * i, CRYSTAL, 'UpperArm.' + SD(s), sides=5)
        Pw, Rw, Wc, G, t = W_[0 if s < 0 else 1]
        for k in range(5, len(Pw) - 2, 4): putw(m, gem(Pw[k], (s * .3, .1, 1), .016, .10 + .04 * math.sin(k), g, sides=4, chips=0), CRYSTAL, GROWN, Wc[k])
        putw(m, gem(Pw[20], (s * .2, .8, .5), .018, .14, g, sides=4, chips=0), CRYSTAL, GROWN, Wc[20])
    scaled(m, p, sf, P, .036); guard(m, p, sf, CRYSTAL, GROWN, .13)
    for s in (-1, 1): shoulder(m, p, s, .024, .17, 4)
    m.gems(c + A(0, .0, .085), (0, -.8, .7), .018, .16, CRYSTAL, 'Head'); heart(m, sf); crest(m, sf, np.arange(1.74, 1.02, -.075), .016, .13); tailcrest(m, P, R, range(3, len(P) - 3, 2), .014, .10)
    w6 = m.bone('Tail.6', 1)[0]; e = P[-1]; d = unit(P[-1] - P[-3]); putw(m, gem(e - d * .05, d, .042, .34, g, sides=4, chips=0), CRYSTAL, GROWN, w6)
    for s in (-1, 1): putw(m, gem(e - d * .03, d + A(s * .7, 0, 0), .022, .16, g, sides=4, chips=0), CRYSTAL, GROWN, w6)
    rx = p['rx']

    def slots(cc, n, jaw):
        if jaw: return np.where(n[:, 2] > .5, MOUTH, BELLY), np.full(len(cc), SCALES)
        bl = (n[:, 1] > .25) & (np.abs(cc[:, 0]) < rx * .85) & (cc[:, 2] > .93) & (cc[:, 2] < 1.72) & (cc[:, 1] > .02) | (n[:, 2] < -.45) & (cc[:, 1] < -.25) & (np.abs(cc[:, 0]) < .1); return np.where(bl, BELLY, HIDE), np.full(len(cc), SCALES)
    return dict(p=p, slots=slots, mus=1.)


def ash_warden(m):
    p = dict(bk=1.42, ar=1.5, lg=1.38, nk=1.5, fist=1.3, cover=SCALES); c = body(m, p); head(m, c, .105, .072, sk=(.10, .11, .095), jawr=.048, brow=.028, eo=(.060, .082, .030), teeth=4, fang=.034); g = m.g; b = m.b; S = m.soft
    J = [b['Tail.%d' % i] for i in (1, 2, 3, 4)]; P, R = tail(m, [.11, .105, .10, .09, .085, .10], 4, J[3] + (J[3] - J[2]) * .55); S.append(ball(P[-1], (.115, .12, .105)))
    S.append(ball((0, -.20, 1.42), (.36, .24, .40))); sf = Surf(m)
    for s in (-1, 1):
        gauntlet(m, p, sf, s, 2, 1.25); putw(m, clay.claw(c + A(s * .085, -.01, .045), (s * 1, -.1, .45), (0, 0, -1), .17, .036, 8, .35), CLAW, HORN, m.bone('Head', 1)[0])
        for a, zc, w in ((20, 1.56, 1.2), (80, 1.55, 1.1), (140, 1.56, 1.), (50, 1.45, 1.), (115, 1.45, .9)):
            q = math.radians(a); d = A(s * math.sin(q) * .9, -math.cos(q) * .2 + .1, .75 if zc > 1.5 else .1); h = sf(A(s * (p['sx'] + .02), 0, zc - .02) + unit(d) * .5, -d)
            if h: m.put(plate(h[0] + h[1] * .006, h[1], (0, 0, -1), .15 * w, .17 * w, .018, .03, g), HIDE, STONE, h[0], near='UpperArm.' + SD(s))
        for a, zc in ((0, .78), (60, .76), (-60, .76), (0, .60), (180, .74), (120, .70), (-120, .70), (180, .56)):
            q = math.radians(a); d = A(s * math.sin(q) * (1 if a >= 0 else -1) if a else 0, math.cos(q), 0); d = A(math.sin(q) * s, math.cos(q), 0); h = sf(A(s * p['tx'], 0, zc) + d * .5, -d)
            if h: m.put(plate(h[0] + h[1] * .006, h[1], (0, 0, -1), .14, .20, .016, .028, g), HIDE, STONE, h[0], near='Thigh.' + SD(s))
        h = sf((s * .11, 1., 1.47), (0, -1, 0))
        if h: m.put(plate(h[0] + h[1] * .006, h[1], (s * .3, 0, -1), .20, .19, .018, .03, g), HIDE, STONE, h[0], near='Chest')
        h = sf((s * p['tx'], 1., .30), (0, -1, 0))
        if h: m.put(plate(h[0] + h[1] * .005, h[1], (0, 0, -1), .12, .22, .014, .024, g), HIDE, STONE, h[0], near='Shin.' + SD(s))
    heart(m, sf, 1.36, .055)
    for k in range(2, len(P) - 1, 2):
        for a in (-1., 0, 1.):
            d = A(math.sin(a), 0, math.cos(a)); h = sf(P[k] + d * .4, -d)
            if h: m.put(plate(h[0] + h[1] * .006, h[1], (0, -1, -.3), .14, .16, .016, .03, g), HIDE, STONE, h[0])
    guard(m, p, sf, HIDE, STONE, .17, thigh=False)
    for i in range(70):
        a = g.uniform(-1.3, 1.3); zz = g.uniform(1.08, 1.80) if i > 5 else 1.2 + i * .1; o = A(math.sin(a) * 1., -1., zz); h = sf(o, A(0, -.15, 1.42) - o)
        if h is None or h[0][1] > -.12: continue
        m.put(plate(h[0] + h[1] * .008, h[1], (0, 0, -1), g.uniform(.15, .20), g.uniform(.16, .21), .022, .04, g), HIDE, STONE, h[0], near='Chest')
    for a, zz, k in ((0, 1.76, 1.), (-.7, 1.62, .8), (.7, 1.62, .8), (-.35, 1.40, .7), (.4, 1.30, .75), (0, 1.52, .9), (-1., 1.38, .6), (1., 1.42, .6)):
        o = A(math.sin(a), -1., zz); h = sf(o, A(0, -.15, 1.42) - o)
        if h is None: continue
        m.burst(h[0] - h[1] * .01, h[1] + A(0, 0, .5), .034 * k, .24 * k, 4, .8, CRYSTAL, 'Chest'); m.put(ball(h[0], .05 * k, 8, 5), GLOW, MOLTEN, near='Chest')
    for i in range(5): a = i * 1.257; putw(m, gem(P[-1], (math.cos(a) * .9, -.5, math.sin(a) * .9), .032, .16, g, sides=4, chips=0), CRYSTAL, GROWN, m.bone('Tail.4', 1)[0])
    rx = p['rx']

    def slots(cc, n, jaw):
        if jaw: return np.where(n[:, 2] > .5, MOUTH, HIDE), np.full(len(cc), SCALES)
        hot = (np.abs(cc[:, 0]) < rx * .9) & (cc[:, 1] > .0) & (cc[:, 2] > 1.02) & (cc[:, 2] < 1.52) & (n[:, 1] > .2) | (cc[:, 2] > .52) & (cc[:, 2] < .88) & (n[:, 1] > .3) & (np.abs(cc[:, 0]) > .05) | (cc[:, 1] < -.2) & (cc[:, 2] > 1.05)
        return np.where(hot, GLOW, HIDE), np.where(hot, CRACKED, SCALES)
    return dict(p=p, slots=slots, mus=1.6)


def storm_skimmer(m):
    p = dict(bk=1.0, ar=.98, lg=1.0, nk=.95, fist=1., cover=SCALES); c = body(m, p); head(m, c, .14, .056, sk=(.088, .120, .096), brow=.014, teeth=4, fang=.018); P, R = tail(m, [.07, .06, .045, .034, .026, .019, .013, .008]); g = m.g; b = m.b
    m.soft.append(cap(c + A(0, .02, .07), c + A(0, -.20, .16), .05, .012, 12, 3, (.55, 1)))
    W_ = [wing(m, s, [.034, .028, .022, .014, .005], [0, .1, .35, .65, .88, 1], [.6, .9, 1.15, 1.1, .7, .03], lean=.30, glow=(.2, .4, .6, .8)) for s in (-1, 1)]; sf = Surf(m)
    hw = m.bone('Head', 1)[0]; putw(m, leaf(c + A(0, .0, .07), (0, -1, .42), (1, 0, 0), .40, .085, .0, .0), MEMBRANE, WING, hw)
    for s in (-1, 1):
        gauntlet(m, p, sf, s, 2, .9); shoulder(m, p, s, .016, .11, 3); putw(m, leaf(c + A(s * .075, -.01, .02), (s * .55, -1, .15), (0, 0, 1), .24, .05), MEMBRANE, WING, hw)
        putw(m, leaf((s * (p['ax'] + .02), -.045, 1.23), (s * .25, -1, .55), (s, 0, 0), .26, .06, .0, .0), MEMBRANE, WING, m.bone('Forearm.' + SD(s), 1)[0]); putw(m, leaf((s * p['tx'], -.05, .42), (s * .15, -1, .45), (s, 0, 0), .26, .06, .0, .0), MEMBRANE, WING, m.bone('Shin.' + SD(s), 1)[0])
        for path in ([(s * (p['ax'] + .3), 0, z) for z in np.linspace(1.50, 1.24, 8)], [(s * .5, .02, z) for z in np.linspace(.88, .52, 9)], [(s * .5, 0, z) for z in np.linspace(.44, .12, 8)]):
            H = [sf(o, (-s, 0, 0)) for o in path]; H = [h[0] + h[1] * .003 for h in H if h]
            if len(H) > 2: v = tube(np.array(H), .0045, 4); m.put(v, GLOW, LIGHT, wt=skinw(m, v[0]))
        H = [sf((s * .045, -1., z), (0, 1, 0)) for z in np.linspace(1.70, 1.02, 16)]; H = [h[0] + h[1] * .003 for h in H if h]; v = tube(np.array(H), .0045, 4); m.put(v, GLOW, LIGHT, wt=skinw(m, v[0]))
        H = [sf((s * .075, 1., z), (0, -1, 0)) for z in np.linspace(1.30, 1.02, 8)]; H = [h[0] + h[1] * .003 for h in H if h]; v = tube(np.array(H), .004, 4); m.put(v, GLOW, LIGHT, wt=skinw(m, v[0]))
    guard(m, p, sf, CRYSTAL, GROWN, .13, shin=True); heart(m, sf, 1.415, .040); w6 = m.bone('Tail.6', 1)[0]; e = P[-1]; d = unit(P[-1] - P[-3]); putw(m, gem(e - d * .03, d, .026, .26, g, sides=4, chips=0), CRYSTAL, GROWN, w6)
    for s in (-1, 1): putw(m, leaf(e - d * .02, d * .6 + A(s, 0, 0), (0, 0, 1), .16, .04), MEMBRANE, WING, w6)
    for s in (-1, 1): Pt = P + A(s * 1, 0, 0) * (R * .85)[:, None]; v = tube(Pt[2:-1], .004, 4); m.put(v, GLOW, LIGHT, wt=skinw(m, v[0]))
    rx = p['rx']

    def slots(cc, n, jaw):
        if jaw: return np.where(n[:, 2] > .5, MOUTH, BELLY), np.full(len(cc), SCALES)
        bl = (n[:, 1] > .2) & (np.abs(cc[:, 0]) < rx * .9) & (cc[:, 2] > .93) & (cc[:, 2] < 1.80) & (cc[:, 1] > .0) | (n[:, 2] < -.4) & (cc[:, 1] < -.25) & (np.abs(cc[:, 0]) < .1); return np.where(bl, BELLY, HIDE), np.full(len(cc), SCALES)
    return dict(p=p, slots=slots, mus=.6)


def neon_jackal(m):
    p = dict(bk=1.06, ar=1.10, lg=1.2, nk=1.15, fist=1.05, cover=FUR); c = body(m, p); head(m, c, .235, .052, sk=(.088, .112, .095), jawr=.034, teeth=6, fang=.032); P, R = tail(m, [.07, .075, .085, .09, .085, .07, .05, .025]); g = m.g; S = m.soft
    for s in (-1, 1): S.append(cap(c + A(s * .055, -.03, .06), c + A(s * .105, -.06, .25), .066, .012, 12, 4, (1, .42), (0, 1, 0)))
    sf = Surf(m); hw = m.bone('Head', 1)[0]; putw(m, ball(c + A(0, .075 + .235, -.028), (.020, .018, .016), 8, 6), CLAW, WETBLACK, hw)
    for s in (-1, 1):
        gauntlet(m, p, sf, s); shoulder(m, p, s, .024, .16, 4)
        for i in range(4): m.gems((s * (.07 + p['sx'] * .25 * i), -.07 + .015 * i, 1.60 - .012 * i), (s * (.25 + .25 * i), -.7, 1), .024, .19 - .025 * i, CRYSTAL, 'Chest' if i < 3 else 'UpperArm.' + SD(s), sides=5)
    guard(m, p, sf, CRYSTAL, GROWN, .12, thigh=False, shin=True, hips=False); heart(m, sf); crest(m, sf, np.arange(1.72, 1.04, -.065), .020, .17, (0, -1, .7), wob=.3, sides=5); tailcrest(m, P, R, (6, 10, 14, 18, 22), .020, .15)
    rx = p['rx']; sx = p['sx']

    def slots(cc, n, jaw):
        if jaw: return np.where(n[:, 2] > .5, MOUTH, HIDE), np.full(len(cc), SKIN)
        x = np.abs(cc[:, 0]); z = cc[:, 2]; y = cc[:, 1]; bl = (n[:, 1] > .25) & (x < rx * .85) & (z > .93) & (z < 1.55) & (y > .02)
        bare = bl | (z < .16) | (z > 1.70) & (y > .13)
        return np.where(bl, BELLY, HIDE), np.where(bare, SKIN, FUR)
    return dict(p=p, slots=slots, mus=1., coat=(4200, .046, 1.3))


def violet_wyvern(m):
    p = dict(bk=1.12, ar=1.15, lg=1.12, nk=1.15, fist=1.08, cover=SCALES); c = body(m, p); head(m, c, .28, .058, sk=(.090, .115, .095), jawr=.038, brow=.026, teeth=7, fang=.036); P, R = tail(m, [.09, .085, .075, .064, .052, .04, .028, .016]); g = m.g
    W_ = [wing(m, s, [.046, .038, .030, .020, .007], [0, .1, .38, .68, .9, 1], [.38, .65, 1.05, 1.05, .65, .03], ribs=(.18, .38, .58, .78), scal=.42, ribr=.015) for s in (-1, 1)]; sf = Surf(m); hw = m.bone('Head', 1)[0]
    for s in (-1, 1):
        gauntlet(m, p, sf, s); putw(m, clay.claw(c + A(s * .045, -.04, .07), (s * .22, -1, .55), (0, 0, -1), .36, .028, 8, .30), CLAW, HORN, hw); putw(m, clay.claw(c + A(s * .075, -.03, .03), (s * .7, -1, .15), (0, 0, -1), .22, .022, 7, .25), CLAW, HORN, hw)
        putw(m, clay.claw(c + A(s * .07, .01, -.05), (s * .8, -.5, -.3), (0, 0, 1), .11, .016, 6, .3), CLAW, HORN, hw); m.gems(c + A(s * .022, -.01, .08), (s * .15, -.7, .8), .016, .13, CRYSTAL, 'Head', sides=5)
        for i in range(3): putw(m, clay.claw((s * (p['sx'] + .01 + .03 * i), -.02 + .02 * i, 1.585 - .01 * i), (s * (.35 + .35 * i), -.25, 1), (-s, 0, 0), .19 - .03 * i, .028, 7, .3), CLAW, HORN, m.bone('UpperArm.' + SD(s), 1)[0])
        m.gems((s * (p['sx'] * .55), -.06, 1.60), (s * .3, -.6, 1), .020, .14, CRYSTAL, 'Chest', sides=5)
        Pw, Rw, Wc, G, t = W_[0 if s < 0 else 1]; putw(m, clay.claw(Pw[20], (s * .3, .7, .6), (0, 0, 1), .16, .020, 7, .5), CLAW, HORN, Wc[20]); putw(m, clay.claw(Pw[10], (s * .2, -.2, 1), (0, 1, 0), .10, .016, 6, .4), CLAW, HORN, Wc[10])
    scaled(m, p, sf, P, .042); guard(m, p, sf, HIDE, SCALES, .16)
    for s in (-1, 1): shoulder(m, p, s, .018, .12, 3)
    heart(m, sf); crest(m, sf, np.arange(1.74, 1.02, -.08), .014, .10, (0, -1, .6), slot=CRYSTAL); tailcrest(m, P, R, range(2, len(P) - 3, 2), .016, .11, horn=True)
    w6 = m.bone('Tail.6', 1)[0]; e = P[-1]; d = unit(P[-1] - P[-3]); putw(m, clay.claw(e - d * .04, d + A(0, 0, .5), (0, 0, 1), .34, .040, 8, .9), CLAW, HORN, w6); putw(m, gem(e - d * .03, d + A(0, 0, .9), .024, .17, g, sides=4, chips=0), CRYSTAL, GROWN, w6)
    rx = p['rx']

    def slots(cc, n, jaw):
        if jaw: return np.where(n[:, 2] > .5, MOUTH, BELLY), np.full(len(cc), SCALES)
        bl = (n[:, 1] > .25) & (np.abs(cc[:, 0]) < rx * .85) & (cc[:, 2] > .93) & (cc[:, 2] < 1.72) & (cc[:, 1] > .02) | (n[:, 2] < -.45) & (cc[:, 1] < -.25) & (np.abs(cc[:, 0]) < .1); return np.where(bl, BELLY, HIDE), np.full(len(cc), SCALES)
    return dict(p=p, slots=slots, mus=1.1)


MAKE = dict(quartz_guide=quartz_guide, ash_warden=ash_warden, storm_skimmer=storm_skimmer, neon_jackal=neon_jackal, violet_wyvern=violet_wyvern)


def build(key, raw, out):
    m = pets.Pet(os.path.join(raw, 'raw_one_%s.bin' % key), 70 + ORDER.index(key)); m.tints[CLAW] = TINT['coal'] if key != 'ash_warden' else 0; kw = MAKE[key](m); mus = kw.pop('mus'); coat = kw.get('coat'); p = kw.pop('p'); orig = B.pack

    def pack2(r, items, size, path, levels):
        for Lv in levels: fixw(m, p, Lv)
        return orig(r, items, size, path, levels)
    B.pack = pack2

    def sculpt(V, F, N, jaw):
        if jaw: return V
        lim = np.clip((1.75 - V[:, 2]) * 8, 0, 1) * np.clip((V[:, 2] - .12) * 8, 0, 1); return V + N * ((fbm(V, 4.6, 2, 7) * .011 + fbm(V, 12, 2, 3) * .004) * mus * lim)[:, None]
    hard = sum(len(q['F']) for q in m.hard); want = int(np.clip(30800 - hard - (coat[0] * 3 if coat else 0), 7000, 26000)); path = os.path.join(out, 'one_%s.bytes' % key); L = m.finish(path, want=want, sculpt=sculpt, fill=1.0, soft=4, **kw); B.pack = orig
    wing_ = [i for i, n in enumerate(m.names) if n.startswith(('Wing', 'Tail', 'Jaw'))]; print('ONE %s: triangles %d (hard %d), file %d KB, outward %.3f, bones %d, weight on added bones %.1f' % (key, len(L['T']), hard, os.path.getsize(path) // 1024, pets.outward(L), len(m.names), L['W'][:, wing_].sum()), flush=True)
    pickle.dump(L, open(os.path.join(HERE, 'cache_%s.pkl' % key), 'wb')); return L


# ---------------------------------------------------------------- posing and pictures
def poses(path):
    b = open(path, 'rb').read(); n, nb = struct.unpack_from('<2i', b, 0); o = 8; d = {}
    for _ in range(n): l, = struct.unpack_from('<i', b, o); o += 4; nm = b[o:o + l].decode(); o += l; d[nm] = np.frombuffer(b, '<f4', nb * 12, o).reshape(nb, 3, 4).astype(float); o += nb * 48
    return d


def posed(L, M):
    """the body as the game bends it: the four strongest bones of each corner"""
    q = dict(L); Vg = L['V'][:, [0, 2, 1]]; Ng = L['N'][:, [0, 2, 1]]; top = np.argsort(-L['W'], axis=1)[:, :4]; w = np.take_along_axis(L['W'], top, 1); w = w / np.maximum(w.sum(1, keepdims=True), 1e-6); V = np.zeros_like(Vg); N = np.zeros_like(Ng)
    for j in range(4): R = M[top[:, j]]; V += w[:, j, None] * (np.einsum('nij,nj->ni', R[:, :, :3], Vg) + R[:, :, 3]); N += w[:, j, None] * np.einsum('nij,nj->ni', R[:, :, :3], Ng)
    q['V'] = V[:, [0, 2, 1]]; q['N'] = unit(N[:, [0, 2, 1]]); q['kind'] = L['kind'] % 32; return q


def man():
    P = [cap((s * .10, 0, .08), (s * .11, 0, .95), .065, .085, 10, 3) for s in (-1, 1)] + [cap((0, 0, .95), (0, 0, 1.42), .15, .17, 12, 3, (1, .62)), cap((0, 0, 1.50), (0, 0, 1.62), .055, .05, 8, 2), ball((0, .01, 1.735), (.095, .105, .115), 12, 8)]
    P += [cap((s * .235, 0, 1.44), (s * .27, .02, .84), .052, .042, 8, 3) for s in (-1, 1)] + [ball((s * .11, .06, .04), (.05, .13, .04), 8, 5) for s in (-1, 1)]; V, F = W.join(*P); N = W.normals(V, F); n = len(V)
    return dict(V=V, N=N, T=np.asarray(F)[:, ::-1], show=np.full(n, HIDE), kind=np.full(n, clay.SKIN), tint=np.full(n, TINT['granite']), ao=np.ones(n), edge=np.full(n, .5))


def bust(L, zc=1.22, k=2.1):
    q = dict(L); keep = (L['V'][L['T']][:, :, 2] > zc).all(1); q['T'] = L['T'][keep]; u = np.unique(q['T']); V = L['V'].copy(); bad = np.ones(len(V), bool); bad[u] = False; V[bad] = V[u[0]]; q['V'] = V * k; return q


def stack(paths, out):
    arrs = []
    for pth in paths: im = bpy.data.images.load(pth); w, h = im.size; a = np.empty(w * h * 4, np.float32); im.pixels.foreach_get(a); arrs.append(a.reshape(h, w, 4))
    wd = max(a.shape[1] for a in arrs); arrs = [np.pad(a, ((0, 0), (0, wd - a.shape[1]), (0, 0))) for a in arrs]; full = np.concatenate(arrs[::-1], 0); im = bpy.data.images.new('s', wd, full.shape[0]); im.pixels.foreach_set(full.ravel()); im.filepath_raw = out; im.file_format = 'JPEG'; im.save(); print('SHEET', out, wd, full.shape[0], flush=True)


def stage(items, path, wide_px=1500, elev=10., pad=.25, eevee=False):
    """a row of models on a ground; items: (model, turn in degrees, look). Drawn on the processor unless eevee is asked for."""
    bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene; x = 0.; lo = []; hi = []; allm = {}
    for L, turn, look in items:
        mats = allm.setdefault(id(look), {}); a = math.radians(turn); R = np.array([[math.cos(a), -math.sin(a), 0], [math.sin(a), math.cos(a), 0], [0, 0, 1]]); V = L['V'] @ R.T; N = L['N'] @ R.T; w = V[:, 0].max() - V[:, 0].min(); at = A(x - V[:, 0].min(), 0, -V[:, 2].min()); x += w + pad
        ky = L['show'] * 4096 + L['kind'] % 32 * 64 + L['tint']; tk = ky[L['T'][:, 0]]
        for u in np.unique(tk):
            mk = tk == u; sl, kd, tn = u // 4096, u // 64 % 64, u % 64; F = L['T'][mk][:, ::-1]; i, y = np.unique(F, return_inverse=True); me = bpy.data.meshes.new('m'); me.from_pydata((V[i] + at).tolist(), [], y.reshape(-1, 3).tolist()); me.normals_split_custom_set_from_vertices(N[i].tolist())
            c = me.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT'); c.data.foreach_set('color', np.stack([L['ao'][i], L['edge'][i], 0 * i, 0 * i + 1.], 1).astype(np.float32).ravel()); ob = bpy.data.objects.new('m', me); sc.collection.objects.link(ob); me.materials.append(clay._mat(mats, look, int(sl), int(kd), int(tn)))
        lo.append((V + at).min(0)); hi.append((V + at).max(0))
    lo = np.min(lo, 0); hi = np.max(hi, 0); mid = (lo + hi) / 2; wide_m = hi[0] - lo[0] + pad * 2; high_m = (hi[2] - lo[2]) * 1.12 + pad; q = max(wide_m, 12.)
    fl = bpy.data.meshes.new('f'); fl.from_pydata([(mid[0] - q, -q, 0), (mid[0] + q, -q, 0), (mid[0] + q, q, 0), (mid[0] - q, q, 0)], [], [(0, 1, 2, 3)]); fo = bpy.data.objects.new('f', fl); sc.collection.objects.link(fo); fm = bpy.data.materials.new('floor'); fm.use_nodes = True
    fm.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (.40, .33, .25, 1); fm.node_tree.nodes['Principled BSDF'].inputs['Roughness'].default_value = .85; fl.materials.append(fm)
    w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; bg = w.node_tree.nodes['Background']; bg.inputs[0].default_value = (.42, .56, .80, 1); bg.inputs[1].default_value = 1.
    for d, e, col in (((-.55, .75, .8), 4.2, (1., .95, .86)), ((.9, .4, .35), .9, (.6, .75, 1.))):
        l = bpy.data.lights.new('l', 'SUN'); l.energy = e; l.color = col; l.angle = .05; o = bpy.data.objects.new('l', l); o.rotation_euler = Vector(d).to_track_quat('Z', 'Y').to_euler(); sc.collection.objects.link(o)
    cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.type = 'ORTHO'; e = math.radians(elev); d = A(0, math.cos(e), math.sin(e)); ppm = wide_px / wide_m; wide = int(wide_m * ppm) // 2 * 2; high = int(high_m * ppm) // 2 * 2
    cam.data.ortho_scale = max(wide_m, high_m * wide / high) if wide >= high else high_m; cam.location = A(mid[0], 0, (hi[2] - lo[2]) * .52) + d * 20; cam.rotation_euler = Vector(-d).to_track_quat('-Z', 'Y').to_euler(); cam.data.clip_end = 100
    if eevee:
        en = {x_.identifier for x_ in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items}; sc.render.engine = 'BLENDER_EEVEE' if 'BLENDER_EEVEE' in en else 'BLENDER_EEVEE_NEXT'
    else:
        sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = 14; sc.cycles.max_bounces = 4; sc.cycles.transmission_bounces = 4; sc.cycles.glossy_bounces = 2; sc.cycles.diffuse_bounces = 2; sc.render.threads_mode = 'FIXED'; sc.render.threads = 4
        try: sc.cycles.use_denoising = True; sc.cycles.denoiser = 'OPENIMAGEDENOISE'; sc.cycles.denoising_use_gpu = False
        except Exception: sc.cycles.use_denoising = False
    sc.render.resolution_x = wide; sc.render.resolution_y = high; sc.view_settings.view_transform = 'AgX'; sc.render.filepath = path; sc.render.image_settings.file_format = 'JPEG'; sc.render.image_settings.quality = 88; bpy.ops.render.render(write_still=True); print('PICTURE', path, wide, high, flush=True)


if __name__ == '__main__':
    arg = sys.argv[sys.argv.index('--') + 1:]; raw, out, pic = [os.path.abspath(x_) for x_ in arg[:3]]; os.makedirs(out, exist_ok=True); os.makedirs(pic, exist_ok=True); ee = os.environ.get('ONE_EEVEE') == '1'
    load = lambda k: pickle.load(open(os.path.join(HERE, 'cache_%s.pkl' % k), 'rb')); ps = lambda k: poses(os.path.join(raw, 'poses_%s.bin' % k))
    for a in arg[3:]:
        try:
            if a in MAKE: bpy.ops.wm.read_factory_settings(use_empty=True); build(a, raw, out)
            elif a == 'first': stage([(posed(load(k), ps(k)['ready']), 35, LOOKS[k]) for k in ORDER if os.path.exists(os.path.join(HERE, 'cache_%s.pkl' % k))] + [(man(), 35, LOOKS['quartz_guide'])], os.path.join(pic, 'first.jpg'), 1500, eevee=ee)
            elif a.startswith('sheet:'):
                k = a[6:]; L = load(k); P = ps(k); tag = os.environ.get('ONE_TAG', ''); a1 = os.path.join(pic, 'row_a.jpg'); a2 = os.path.join(pic, 'row_b.jpg'); stage([(posed(L, P['stand']), 180, LOOKS[k]), (posed(L, P['ready']), 20, LOOKS[k])], a1, 1500, eevee=ee); stage([(posed(L, P['hover' if k not in ('ash_warden', 'neon_jackal') else 'run']), 145, LOOKS[k]), (bust(posed(L, P['ready'])), 25, LOOKS[k])], a2, 1500, eevee=ee); stack([a1, a2], os.path.join(pic, 'sheet_%s%s.jpg' % (k, tag)))
        except Exception:
            import traceback; traceback.print_exc(); print('FAILED', a, flush=True)
