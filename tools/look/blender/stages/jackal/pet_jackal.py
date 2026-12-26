"""Run 6: the Neon Jackal in its four stages (0 baby pup, 1 lean junior, 2 great wolf to ride, 3 crowned king of packs) and its sire.
Every part is placed from the bones of the stage's own skeleton; k (the height of the Root bone) is the measure of the stage.
blender -b --factory-startup -t 4 -P pet_jackal.py -- <raw folder> <out folder> <picture folder> [stage numbers, "sire", "pics"]
A stage that was made is also kept in cache_s<n>.pkl beside this script, so "pics" can draw the sheets without making them again."""
import sys, os, math, json, pickle
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, os.path.dirname(HERE))
import numpy as np
import bpy, stage_raw
pets = stage_raw.hook()
from clay import *
import clay
from mathutils import Vector
from mathutils.bvhtree import BVHTree

LOOK = {HIDE: (.030, .031, .036), BELLY: (.050, .050, .056), CRYSTAL: (.04, .62, .60), GLOW: (.25, 1., .92), CLAW: (.015, .015, .017), ACCENT: (.75, .38, .08), MOUTH: (.22, .05, .06), 8: (.42, .42, .43), 'scale': 30}
WANT = (2600, 4200, 7600, 9200); TUFTS = (1150, 1600, 3150, 2700); LONG = (.055, .068, .042, .034)


def loft(rings, n=28, k=4):
    """a body from rings (rear to front): centre y, centre z, half width, height above, depth below, egg (how much the top narrows)"""
    R = np.array(rings, float); a, r = curve(np.stack([R[:, 0], R[:, 1], R[:, 2]], 1), R[:, 3], k); c, _ = curve(np.stack([R[:, 4], R[:, 5], R[:, 5]], 1), 0 * R[:, 0], k); Q = np.concatenate([a, r[:, None], c[:, :2]], 1)
    t = np.arange(n) * 2 * math.pi / n; ca, sa = np.cos(t), np.sin(t); V = []; m = len(Q)
    for y, z, w, hu, hd, e in Q: V.append(np.stack([ca * w * (1 - e * np.clip(sa, 0, 1)), 0 * t + y, z + sa * np.where(sa > 0, hu, hd)], 1))
    V = np.concatenate(V + [[[0, Q[0, 0], Q[0, 1]]], [[0, Q[-1, 0], Q[-1, 1]]]]); F = W.tris(np.array([(i * n + (j + 1) % n, i * n + j, (i + 1) * n + j, (i + 1) * n + (j + 1) % n) for i in range(m - 1) for j in range(n)])); q = m * n
    F = np.concatenate([F, [(j, (j + 1) % n, q) for j in range(n)], [((m - 1) * n + (j + 1) % n, (m - 1) * n + j, q + 1) for j in range(n)]]); return V, F


def man(h=1.85):
    """a plain grey standing man for scale"""
    P = [ball((0, 0, h * .935), (h * .050, h * .058, h * .065)), cap((0, 0, h * .80), (0, 0, h * .55), h * .095, h * .080, sq=(1, .62), up=(0, 1, 0)), cap((0, 0, h * .85), (0, 0, h * .88), h * .03, h * .03)]
    for s in (-1, 1): P += [cap((s * h * .05, 0, h * .52), (s * h * .055, 0, h * .03), h * .045, h * .028), cap((s * h * .055, .03, h * .015), (s * h * .055, .11, h * .012), h * .025, h * .02), cap((s * h * .115, 0, h * .80), (s * h * .14, 0, h * .47), h * .028, h * .022)]
    V, F = W.join(*P); N = W.normals(V, F); n = len(V); return dict(V=V, N=N, T=F[:, ::-1], show=np.full(n, 8), kind=np.zeros(n, int), tint=np.zeros(n, int), ao=np.ones(n), edge=np.full(n, .5))


def build(raw, st, sire=False):
    m = pets.Pet(raw, 31 + st); b = m.b; g = m.g; S = m.soft; k = float(b['Root'][2]); m.tints[CLAW] = TINT['coal']; m.tints[ACCENT] = TINT['amber']
    P = lambda n, x=0., y=0., z=0.: b[n] + A(x, y, z) * k
    pick = lambda *v: v[st]
    # ---- the trunk: rings from the rump to the breast (y from bones, heights in k)
    yp, yr, ys, yc = b['Pelvis'][1], b['Root'][1], b['Spine'][1], b['Chest'][1]; ysc = b['Scapula.R'][1]; yt = b['Tail1'][1]
    cw = pick(.34, .24, .375, .43); egg = pick(.05, .22, .34, .38)
    top = pick(1.40, 1.40, 1.50, 1.58); cb = pick(.50, .70, .55, .50)      # top of the withers, bottom of the chest
    seat_y = yr + .20 * k
    rings = [  # y, top, bottom, half width, egg
        (yt - .02 * k, 1.30, 1.08, pick(.13, .09, .13, .15), .0),
        (yp - .04 * k, pick(1.37, 1.375, 1.40, 1.43), pick(.64, .93, .88, .85), pick(.30, .185, .30, .345), egg * .5),
        (yr - .22 * k, pick(1.37, 1.365, 1.385, 1.415), pick(.53, .93, .89, .85), pick(.33, .175, .28, .325), egg * .6),
        (seat_y, pick(1.365, 1.355, 1.365, 1.395), pick(.50, .84, .68, .66), pick(.345, .205, .31, .255), egg * pick(1, 1, 1.1, 1.45)),
        (ys + .02 * k, pick(1.365, 1.375, 1.40, 1.44), pick(.50, .76, .58, .53), cw * .98, egg),
        (ysc + .03 * k, top, cb, cw, egg * 1.1),
        (yc + .03 * k, top - .03, cb + .03, cw * .88, egg),
        (yc + .17 * k, pick(1.26, 1.28, 1.30, 1.32), pick(.80, .88, .80, .76), cw * .50, egg * .5)]
    R = []
    for y, t, bo, w, e in rings: c = pick(1.02, 1.08, 1.06, 1.05) * .5 + .5 * (t + bo) / 2 * 1.; c = (t * .56 + bo * .44); R.append((y, c * k, w * k, (t - c) * k, (c - bo) * k, e))
    S.append(loft(R))
    if st >= 2: S.append(ball(A(0, ysc + .02 * k, (top - .13) * k), A(cw * .62, .30, .15) * k))        # the hump of the withers
    # ---- neck and head
    hs = pick(2.20, 1.10, 1.36, 1.55); hw = pick(1.10, 1.0, 1.03, 1.07); mz = pick(.36, .98, .95, .93); nr = pick((.22, .21, .22), (.21, .17, .14), (.37, .31, .24), (.46, .40, .31))
    Hd = b['Head']; skull = Hd + A(0, .085, .030) * k * (hs if st else 1.0) + A(0, 0, pick(.05, 0, .01, .02)) * k
    npts = [P('Chest', 0, .02, pick(.14, .16, .16, .17)), P('Neck1', 0, .08, pick(.16, .17, .19, .20)), P('Neck2', 0, .03, .07), skull - A(0, .10, .03) * k * hs]
    q, r = curve(npts, [nr[0] * k, nr[0] * k * .92, nr[1] * k, nr[2] * k], 4); S.append(tube(q, r, 20, (pick(1.0, .88, 1.0, 1.05), 1.0)))
    S.append(ball(skull, A(pick(.112, .100, .098, .098) * hw, .150, pick(.112, .104, .100, .100)) * k * hs))
    S.append(ball(skull + A(0, -.02, .045) * k * hs, A(pick(.095, .082, .080, .080) * hw, .11, pick(.09, .082, .078, .078)) * k * hs))       # the crown of the skull between the ears
    mu0 = skull + A(0, .10, -.032) * k * hs; mu1 = skull + A(0, .10 + .265 * mz, pick(-.060, -.074, -.076, -.078)) * k * hs; mr = pick((.078, .066), (.062, .034), (.064, .036), (.068, .040))
    S.append(cap(mu0, mu1, mr[0] * k * hs, mr[1] * k * hs, 18, 4, (hw * pick(.92, .84, .84, .86), pick(1.0, .96, .96, 1.0))))
    if st == 0:
        for s in (-1, 1): S.append(ball(skull + A(s * .072 * hw, .045, -.045) * k * hs, A(.055, .085, .065) * k * hs))        # round cheeks of the pup
        S.append(ball(skull + A(0, .115, .050) * k * hs, A(.060 * hw, .070, .040) * k * hs))
    else:
        for s in (-1, 1):
            S.append(cap(skull + A(s * .060 * hw, .125, -.022) * k * hs, skull + A(s * .098 * hw, .010, -.004) * k * hs, .020 * k * hs, .026 * k * hs, 10, 3))       # a high thin cheekbone
            S.append(cap(skull + A(s * .022 * hw, .160, .046) * k * hs, skull + A(s * .090 * hw, .092, .068) * k * hs, .013 * k * hs, .017 * k * hs, 10, 3))       # a sharp brow over each eye, the two split by a furrow
        S.append(cap(skull + A(0, .10, .030) * k * hs, mu0 * .45 + mu1 * .55 + A(0, 0, mr[0] * .55) * k * hs, .030 * k * hs, .016 * k * hs, 10, 3))       # the bridge of the nose
    nose = mu1 + A(0, mr[1] * .80, .010) * k * hs; m.put(ball(nose, A(.019, .017, .015) * k * hs * pick(1.45, 1, 1, 1), 10, 7), MOUTH, WETBLACK, near='Head')
    j0 = skull + A(0, .05, -.105) * k * hs; j1 = mu1 + A(0, -.025, -.048 + pick(0, .016, .012, -.040)) * k * hs; m.jaw.append(cap(j0, j1, pick(.046, .038, .038, .040) * k * hs * hw, pick(.034, .024, .025, .027) * k * hs, 14, 4, (1, .62)))
    if st == 3:
        for s in (-1, 1): m.put(pets.spike(j1 + A(s * .026 * hw, -.015, .012) * k * hs, (0, .05, 1), (0, -1, 0), .060 * k * hs, .011 * k * hs, .2), CLAW, HORN, near='Jaw', tint='ivory')
    er = pick(.036, .0320, .0325, .0350) * k * hs
    for s in (-1, 1):
        e = skull + A(s * pick(.066, .055, .055, .056) * hw, pick(.136, .146, .146, .146), pick(.022, .012, .012, .014)) * k * hs; out = A(s * .40, .90, .12); m.lids(e, out, er, pick(.30, .42, .40, .38), 1.12)
        m.eye(e, out, er, iris=GLOW, pupil=(.30, 1.15) if st else (.42, 1.20))       # the bright crystal slot: the eyes are seen first
        # the ear: tall, a little cupped, thick enough to stay
        eb = b['Ear.R' if s > 0 else 'Ear.L']; el = pick(.58, .43, .43, .46) * k; ew = pick(.160, .100, .104, .112) * k
        base = skull + A(s * .062 * hw, -.035, .085) * k * hs; base = base * .6 + (eb + A(s * .03, -.05, -.02) * k) * .4; d = unit(A(s * pick(.52, .42, .44, .46), -.10, 1)); f = A(s * .70, .71, 0); f = unit(f - d * (f @ d)); x = np.cross(d, f)
        V = []; tt = (0, .16, .38, .62, .82, 1.); ww = (.62, .95, 1., .78, .46, .06); nn = 10
        for t, w_ in zip(tt, ww):
            for a in np.arange(nn) * 2 * math.pi / nn: V.append(base + d * el * t + x * math.cos(a) * ew * w_ + f * (math.sin(a) * ew * .30 * (.5 + .5 * w_) - abs(math.cos(a)) ** 2 * ew * .22 * w_ + ew * .1))
        V = np.array(V + [base, base + d * el * 1.03]); mm = len(tt); F = W.tris(np.array([(i * nn + (j + 1) % nn, i * nn + j, (i + 1) * nn + j, (i + 1) * nn + (j + 1) % nn) for i in range(mm - 1) for j in range(nn)])); F = np.concatenate([F, [(j, (j + 1) % nn, mm * nn) for j in range(nn)], [((mm - 1) * nn + (j + 1) % nn, (mm - 1) * nn + j, mm * nn + 1) for j in range(nn)]])
        if np.cross(V[F[0, 1]] - V[F[0, 0]], V[F[0, 2]] - V[F[0, 0]]) @ (V[F[0]].mean(0) - (base + d * el * .1)) < 0: F = F[:, ::-1]
        S.append((V, F))
    if st >= 2:
        for s in (-1, 1): m.put(pets.spike(mu1 + A(s * .034 * hw, -.035, -.045) * k * hs, (0, .12, -1), (0, -1, 0), .052 * k * hs * pick(0, 0, .85, 1.1), .010 * k * hs, .25), CLAW, HORN, near='Head', tint='ivory'); m.put(pets.spike(mu1 + A(s * .030 * hw, -.085, -.050) * k * hs, (0, .1, -1), (0, -1, 0), .028 * k * hs, .007 * k * hs, .2), CLAW, HORN, near='Head', tint='ivory')
    # ---- legs
    lt = pick(1.90, 1.0, 1.65, 1.95); ox = pick(.05, 0., .06, .10) * k; pw = pick(1.80, 1.0, 1.45, 1.65)
    for s, n in ((-1, 'L'), (1, 'R')):
        o = A(s * ox, 0, 0); U = b['ForeUpper.' + n] + o; E = b['ForeLower.' + n] + o; Wr = b['ForeFoot.' + n] + o; T = b['ForeToe.' + n] + o
        S.append(ball(U + A(-s * .035, -.09, .16) * k, A(pick(.13, .075, .17, .20), pick(.15, .15, .19, .21), pick(.22, .25, .29, .31)) * k))                       # shoulder blade and its muscle
        S.append(ball(U + A(s * .01, -.02, .02) * k, A(.105, .125, .13) * k * lt * pick(.8, 1, 1, 1.05)))               # point of the shoulder
        S.append(cap(U, E, .098 * k * lt, .074 * k * lt, 14, 4)); S.append(ball(E + A(0, -.035, .01) * k, .062 * k * lt, 12, 8))            # upper arm, elbow
        S.append(cap(E, Wr + A(0, 0, .03) * k, .066 * k * lt, .040 * k * lt, 14, 4)); S.append(ball((E * .7 + Wr * .3) + A(s * .012, -.02, 0) * k, A(.060, .070, .12) * k * lt, 12, 8))      # forearm and its belly
        S.append(cap(Wr + A(0, 0, .03) * k, T + A(0, 0, .035) * k, .040 * k * lt, .043 * k * lt, 12, 3))
        H = b['HindUpper.' + n] + o; K = b['HindLower.' + n] + o; Hk = b['HindFoot.' + n] + o; T2 = b['HindToe.' + n] + o
        S.append(ball(H + A(-s * .04, -.01, .07) * k, A(pick(.14, .09, .15, .17), pick(.18, .20, .22, .24), pick(.18, .20, .22, .24)) * k))                           # croup over the hip
        S.append(cap(H + A(0, .01, 0) * k, K, .118 * k * lt * pick(.85, 1, 1, 1), .064 * k * lt, 14, 4, (.74, 1.18)))                                                    # the flat of the thigh
        hm = H * .60 + K * .40; S.append(ball(hm + A(s * .050, -.095, .0) * k * lt, A(.050, .070, .150) * k * lt, 14, 9))                                               # the great muscle at the back of the thigh
        S.append(ball(H * .52 + K * .48 + A(s * .042, .060, .0) * k * lt, A(.044, .058, .135) * k * lt, 14, 9))                                                          # the muscle in front, a furrow between the two
        S.append(ball(K + A(s * .008, .042, .0) * k * lt, A(.050, .056, .060) * k * lt, 12, 8))                                                                           # the knee
        S.append(cap(hm + A(0, -.070, -.11) * k * lt, Hk + A(0, -.026, .030) * k, .030 * k * lt, .022 * k * lt, 8, 2))                                                   # the cord to the hock, a hollow before it
        lt = max(lt, 1.08); S.append(cap(K, Hk, .074 * k * lt, .038 * k * lt, 14, 4)); S.append(ball(K * .72 + Hk * .28 + A(0, -.022, 0) * k, A(.050, .056, .095) * k * lt, 12, 8)); S.append(ball(Hk + A(0, -.026, .012) * k, .041 * k * lt, 10, 6))
        S.append(cap(Hk, T2 + A(0, 0, .035) * k, .036 * k * lt, .042 * k * lt, 12, 3))
        for toe, nm in ((T, 'ForeToe.'), (T2, 'HindToe.')):
            S.append(ball(toe + A(0, .030, .022) * k * pw, A(.058, .072, .040) * k * pw, 14, 8))
            for dx in (-.040, -.014, .014, .040):
                c = toe + A(dx, .078 - abs(dx) * .6, .008) * k * pw; S.append(ball(c, A(.021, .034, .024) * k * pw, 10, 6))
                m.put(pets.spike(c + A(0, .028, .004) * k * pw, (dx * 4, 1, -.1), (0, 0, 1), .040 * k * pw * pick(.7, 1, 1.15, 1.3), .0105 * k * pw, .5), CLAW, HORN, near=nm + n)
    # ---- tail
    tb = [b['Tail%d' % i] for i in range(1, 6)]; tb = [P('Pelvis', 0, -.10, .06)] + tb + [tb[-1] + (tb[-1] - tb[-2]) * 1.0]
    if st == 0: tb = tb[:3] + [tb[2] + (tb[2] - tb[1]) * .7]; tr = [.080, .082, .070, .024]
    else: tr = [x * pick(1, 1.25, 1.55, 1.70) for x in (.080, .072, .100, .122, .125, .100, .026)]
    q, r = curve(tb, np.array(tr) * k, 3); S.append(tube(q, r, 14))
    if sire:
        # the ancient sire: the master's body as one cut crystal, long swept horns, a crest of great blades, a long bladed tail
        for q in m.hard:
            eye = np.isin(q['kind'] % 32, (IRIS, WETBLACK)); q['slot'] = np.where(eye, GLOW, CRYSTAL); q['kind'] = np.where(eye, LIGHT, GROWN); q['tint'] = q['tint'] * 0
        neck = lambda t: np.array([np.interp(t, [0, .33, .66, 1], [q[i] for q in npts]) for i in range(3)])
        for s in (-1, 1):
            base = skull + A(s * .065 * hw, -.05, .09) * k * hs; d = unit(A(s * .38, -.80, .70)); m.gems(base, d, .075 * k, 1.35 * k, GLOW, near='Head', sides=6, tip=(7, 10), jag=.06)
            m.gems(base + d * .50 * k, (s * .55, -.15, 1.), .050 * k, .62 * k, GLOW, near='Head', sides=5, tip=(6, 9)); m.gems(base + d * .82 * k, (s * .25, -1., .15), .042 * k, .48 * k, GLOW, near='Head', sides=5, tip=(6, 9)); m.gems(base + d * .20 * k, (s * .8, .35, .6), .040 * k, .36 * k, GLOW, near='Head', sides=5, tip=(5, 8))
            m.gems(skull + A(s * .10 * hw, .0, -.03) * k * hs, (s * .9, -.6, -.1), .045 * k, .42 * k, near='Head', sides=5, tip=(5, 8))
            for nm2, at_, dd, h in (('ForeUpper.', b['ForeLower.' + ('R' if s > 0 else 'L')] + A(s * ox, 0, 0), (s * .2, -1, .45), .60), ('HindLower.', b['HindFoot.' + ('R' if s > 0 else 'L')] + A(s * ox, 0, 0), (s * .1, -.9, .6), .55)): m.gems(at_ + A(0, -.04, .0) * k, dd, .055 * k, h * k, near=nm2 + ('R' if s > 0 else 'L'), sides=5, tip=(6, 9))
            sh = b['Scapula.R' if s > 0 else 'Scapula.L'] + A(s * .22, -.02, .05) * k
            for i, (dd, h) in enumerate((((s * .75, -.45, .75), .85), ((s * .9, -.75, .35), .65), ((s * .55, -.9, .55), .55))): m.gems(sh + A(0, -i * .12, -i * .06) * k, dd, .075 * k, h * k, sides=6, tip=(5, 8))
        for t, cnt, h, r, lb, span in ((.86, 7, 1.05, .105, .25, 1.75), (.50, 5, .80, .095, .65, 1.4)):
            for i in range(cnt):
                a = -span + 2 * span * i / (cnt - 1); c = neck(t); ax = unit(neck(min(1, t + .1)) - neck(max(0, t - .1))); up = unit(np.cross(A(1, 0, 0), ax)); up = up if up[2] > 0 else -up; d = up * math.cos(a) + A(1, 0, 0) * math.sin(a); dd = unit(d - ax * lb)
                m.gems(c + d * nr[1] * k * .75, dd, r * k, h * k * (1 - .30 * abs(a) / span), near='Neck2' if t > .6 else 'Neck1', sides=6, tip=(5, 8), jag=.10)
        for i in range(6): y = ysc - .05 * k - i * (ysc - yp) / 5.2; m.gems(A(0, y, (top - .10) * k), (0, -.55, 1), .085 * k, (.80 - i * .075) * k, sides=6, tip=(5, 8), jag=.10)
        e = tb[-1]; dt = unit(tb[-1] - tb[-2])
        for i in range(5): d = unit(dt * (1 - i * .16) + A(0, -1, .25) * i * .30); m.gems(e - d * .08 * k, d + A((i % 2 - .5) * .25, 0, 0), (.075 - i * .008) * k, (.75 - i * .06) * k, near='Tail5', sides=5, tip=(6, 9)); e = e + d * .42 * k
        br = P('Chest', 0, .20, -.14); m.gems(br, (0, 1, .15), .11 * k, .22 * k, GLOW, near='Chest', sides=6, tip=(.9, 1.2)); m.hard[-1]['kind'][:] = LIGHT
        slots = lambda c, n, jaw: (np.full(len(c), CRYSTAL), np.full(len(c), GROWN))
        return m, dict(want=6500, slots=slots, cover=GROWN, facet=True)
    # ---- the skin as it will come out, to stand crystals on
    size = float((m.r['V'].max(0) - m.r['V'].min(0)).max() * .8); bv = m.skin(size / 150, 1.5, 4)

    def hit(o, d, far=None):
        h = bv.ray_cast(Vector(o), Vector(unit(A(*d))), far or 6 * k)
        return (np.array(h[0]), np.array(h[1])) if h[0] is not None else (None, None)

    def ring(c, ang, axis=None):
        """the skin seen from outside at an angle round a centre (0 is up, plus to the right)"""
        d = A(math.sin(ang), 0, math.cos(ang)) if axis is None else axis; p, n = hit(A(*c) + d * 3 * k, -d); return (p, n if n @ d > 0 else -n) if p is not None else (None, None)

    def grow(p, n, lean, r, h, near=None, slot=CRYSTAL, sides=4, jag=.14, tip=(1.2, 1.9)):
        if p is None: return
        d = unit(n + A(*lean)); sink = r * 1.15 + h * .05; m.gems(p - d * sink, d, r, h + sink * .5, slot, near=near, sides=sides, jag=jag, tip=tip); root(p, n, r, h, d, near)

    def root(p, n, r, h, d, near=None, splinters=True):
        """where a crystal breaks through: the hide swells round its foot, a dark bare rim stands up, a few splinters come with it"""
        S.append(ball(p - n * r * .50, r * 1.80, 12, 8))
        if r < .027 * k: return
        u, w_, _ = frame(n); t = np.arange(6) * 1.0472 + g.uniform(0, 1); ring_ = lambda rad, up: p + n * up + (np.cos(t)[:, None] * u + np.sin(t)[:, None] * w_) * rad; V = np.concatenate([ring_(r * 2.05, r * .55), ring_(r * 1.30, r * 1.45)]); F = np.array([f for i in range(6) for f in ((i, (i + 1) % 6, 6 + (i + 1) % 6), (i, 6 + (i + 1) % 6, 6 + i))])
        m.put((V, F, np.concatenate([np.full(6, .15), np.full(6, .6)])), HIDE, SKIN, p, near=near, tint='coal', dim=.55)
        if splinters:
            for i in range(2): a = g.uniform(0, 6.28); o = u * math.cos(a) + w_ * math.sin(a); m.gems(p + o * r * 1.55 - n * r * .5, unit(n * .7 + o * .75 + d * .4), r * .30, h * g.uniform(.16, .28) + r * .5, near=near, sides=4)

    def cluster(c, ang, lean, r, h, cnt, spread, near=None, slot=CRYSTAL, sides=4):
        """one large crystal with smaller ones round its foot"""
        p, n = ring(c, ang)
        if p is None: return
        grow(p, n, lean, r, h, near, slot, max(sides, 5)); u, w_, _ = frame(n)
        for i in range(cnt):
            a = i * 2.4 + g.uniform(-.3, .3); o = (u * math.cos(a) + w_ * math.sin(a)); q, nq = hit(p + o * spread * g.uniform(.6, 1.) + n * .5 * k, -n, 1.5 * k)
            if q is None: continue
            nq = nq if nq @ n > 0 else -nq; grow(q, nq, A(*lean) * .8 + o * .45, r * g.uniform(.5, .75), h * g.uniform(.35, .65), near, slot, sides)

    def seam(a_, b_, r, near=None, bend=.10, kind=LIGHT, n=14):
        """a glowing seam that runs over the skin"""
        a_, b_ = A(*a_), A(*b_); t = np.linspace(0, 1, n)[:, None]; l = np.linalg.norm(b_ - a_); Q = a_ + (b_ - a_) * t + np.cumsum(g.normal(0, bend * l * .35, (n, 3)), 0) * np.sin(t * math.pi) ** .5; out = []
        for q in Q:
            h = bv.find_nearest(Vector(q)); out.append(np.array(h[0]) + np.array(h[1]) * r * .45 if h[0] is not None else q)
        v = tube(np.array(out), r * (1 - .55 * np.abs(t[:, 0] - .35)), 3); m.put(v, GLOW, kind, a_, edge=.3, near=near)

    cz = lambda y: float(np.interp(y, [q[0] for q in R], [q[1] for q in R])); ctr = lambda y: A(0, y, cz(y))
    wy = ysc + .02 * k      # the withers
    anchors = None
    if st == 0:
        for s in (-1, 1): p, n = ring(ctr(wy), s * .50); grow(p, n, (s * .15, -.35, .3), .030 * k, .17 * k, sides=5)
        m.step(2)
        for s in (-1, 1): p, n = ring(ctr(wy - .10 * k), s * .38); grow(p, n, (s * .1, -.45, .3), .022 * k, .12 * k)
        m.step(3); p, n = ring(ctr(wy + .06 * k), 0); grow(p, n, (0, -.3, .5), .026 * k, .15 * k, sides=5)
        for s in (-1, 1): p, n = ring(ctr(wy + .02 * k), s * .85); grow(p, n, (s * .3, -.3, .2), .020 * k, .10 * k)
        m.step(4)
        for i in range(3): p, n = ring(ctr(ys - i * .16 * k), g.uniform(-.1, .1)); grow(p, n, (0, -.5, .4), .020 * k, (.12 - i * .015) * k)
        m.step(5); e = tb[-1]; m.gems(e - A(0, 0, .01) * k, unit(tb[-1] - tb[-2]) + A(0, 0, .2), .028 * k, .13 * k, near='Tail3', sides=5)
        for s in (-1, 1): p, n = ring(ctr(yp), s * .6); grow(p, n, (s * .2, -.4, .3), .020 * k, .10 * k)
    if st == 1:
        # the ruff on the shoulders: tall crystals leaning back, thick at the withers, thinning down the shoulder
        for s in (-1, 1):
            for i, (dy, ang, h, r) in enumerate(((.02, .22, .34, .040), (-.08, .30, .27, .034), (.10, .42, .25, .032), (-.02, .62, .22, .030), (-.16, .50, .19, .026), (.06, .85, .17, .026), (.15, .70, .15, .022), (-.10, .90, .13, .020), (.04, 1.12, .15, .024), (.14, 1.28, .12, .020), (-.06, 1.30, .10, .018), (.20, 1.00, .13, .020))):
                p, n = ring(ctr(wy + dy * k), s * ang); grow(p, n, (s * (.20 + ang * .45), -.28, .45), r * k * 1.35, h * k * g.uniform(1.35, 1.65), sides=5 if i < 3 else 4)
        p, n = ring(ctr(wy - .05 * k), 0); grow(p, n, (0, -.4, .6), .046 * k, .42 * k, sides=5)
        m.step(2)
        for i in range(5): y = ys - .06 * k - i * .15 * k; p, n = ring(ctr(y), g.uniform(-.12, .12)); grow(p, n, (0, -.6, .3), .022 * k, (.15 - i * .015) * k)
        for s in (-1, 1): p, n = ring(ctr(wy + .12 * k), s * 1.10); grow(p, n, (s * .5, -.5, .1), .022 * k, .14 * k); p, n = ring(ctr(wy - .20 * k), s * .75); grow(p, n, (s * .3, -.6, .2), .020 * k, .12 * k)
        m.step(3)
        for s in (-1, 1):
            for dy, ang in ((.22, .35), (.30, .60), (.34, .15)): p, n = ring(P('Neck1', 0, dy - .10, .10), s * ang); grow(p, n, (s * .2, -.5, .4), .024 * k, .16 * k)
            cluster(ctr(wy + .05 * k), s * 1.25, (s * .7, -.5, .0), .024 * k, .15 * k, 3, .06 * k)
        m.step(4)
        for s in (-1, 1): cluster(ctr(yp + .02 * k), s * .55, (s * .25, -.6, .3), .028 * k, .18 * k, 4, .07 * k)
        m.step(5); e = tb[-1]; m.burst(e - unit(tb[-1] - tb[-2]) * .03 * k, unit(tb[-1] - tb[-2]), .026 * k, .16 * k, 3, .7, near='Tail5')
        for s, nm in ((-1, 'L'), (1, 'R')):
            Wr = b['ForeLower.' + nm] * .45 + b['ForeFoot.' + nm] * .55
            for a in (-.6, .5, 1.6): d = A(math.sin(a) * s, -math.cos(a), 0); p, n = hit(Wr + d * k, -d, 2 * k); grow(p, None if p is None else (n if n @ d > 0 else -n), (0, -.2, .9), .016 * k, .10 * k, near='ForeLower.' + nm)
        for i in range(4): a_, n_ = ring(ctr(wy + g.uniform(-.1, .1) * k), g.uniform(-.5, .5)); b2, n2 = ring(ctr(wy + g.uniform(-.15, .1) * k), g.uniform(-.7, .7)); m.bolt(a_ + n_ * .16 * k, b2 + n2 * .12 * k, .0045 * k, group=i, bend=.08) if a_ is not None and b2 is not None else None
    if st >= 2:
        big = st == 3; sy = seat_y; p_seat, _ = ring(ctr(sy), 0); seat_z = float(p_seat[2])
        # the shoulder crystals in front of the seat: a low pommel in the middle, a horn to hold on each side
        pom_y = sy + pick(0, 0, .27, .25) * k; p, n = ring(ctr(pom_y), 0); grow(p, n, (0, .25, .9), .060 * k, .16 * k, sides=6, jag=.08, tip=(.9, 1.2)); pom = p
        holds = {}
        for s in (-1, 1):
            p, n = ring(ctr(pom_y + .03 * k), s * pick(0, 0, .42, .36)); d = unit(A(s * .35, .10, 1.)); r = .034; h = .27; m.gems(p - d * .03 * k, d, r, h, near=None, sides=6, jag=.06, tip=(1.0, 1.4)); holds[s] = p + d * h * .62
            # the ruff / shoulder mass round the pommel
            for i, (dy, ang, hh, rr) in enumerate(((.12, .30, .36, .050), (.22, .50, .30, .044), (.10, .68, .26, .040), (.26, .20, .30, .042), (.20, .88, .22, .036), (.32, .62, .20, .032), (.08, 1.02, .17, .030), (.34, .98, .15, .026))):
                q, nq = ring(ctr(pom_y + dy * k), s * ang); grow(q, nq, (s * (.25 + ang * .5), -.05, .30), rr * k, hh * k * g.uniform(.9, 1.1), sides=5 if i < 4 else 4)
        q, nq = ring(ctr(pom_y + .20 * k), 0); grow(q, nq, (0, -.10, .8), .048 * k, .34 * k, sides=6)
        # the rest behind the seat: a small raised ridge of low crystal
        rest_y = sy - pick(0, 0, .30, .27) * k
        for s in (-1, 0, 1): q, nq = ring(ctr(rest_y - abs(s) * .02 * k), s * .22); grow(q, nq, (s * .2, -.45, .6), .040 * k, (.13 if s == 0 else .09) * k, sides=5, jag=.08, tip=(.9, 1.3))
        # a ledge on each side for his feet, about 0.75 m below the seat
        feet = {}; fz = max(seat_z - .75, pick(0, 0, .64, .60) * k); fy = sy + .10 * k
        for s in (-1, 1):
            q, nq = hit(A(s * 3 * k, fy, fz + .03), (-s, 0, 0)); q = q if q is not None else A(s * cw * k, fy, fz); x0 = float(q[0]); wd = .13; ln = .30; th = .035
            V = np.array([(x0 - s * .06, fy - ln * .5, fz - th), (x0 + s * wd, fy - ln * .40, fz - th * .6), (x0 + s * wd * 1.05, fy + ln * .40, fz - th * .6), (x0 - s * .06, fy + ln * .55, fz - th), (x0 - s * .06, fy - ln * .45, fz), (x0 + s * wd * .9, fy - ln * .34, fz), (x0 + s * wd * .95, fy + ln * .34, fz), (x0 - s * .06, fy + ln * .5, fz), (x0 - s * .05, fy, fz - .16)])
            F = [(4, 5, 6), (4, 6, 7), (0, 1, 5), (0, 5, 4), (1, 2, 6), (1, 6, 5), (2, 3, 7), (2, 7, 6), (8, 1, 0), (8, 2, 1), (8, 3, 2)]; F = np.array([f if np.cross(V[f[1]] - V[f[0]], V[f[2]] - V[f[0]]) @ (V[list(f)].mean(0) - A(x0 + s * .03, fy, fz - .04)) > 0 else f[::-1] for f in F]); v, f = flat(V, F); m.put((v, f, np.full(len(v), .55)), CRYSTAL, GROWN, q, smooth=True)
            for dy in (-.5, .5): m.gems(A(x0 - s * .03, fy + dy * ln * .9, fz - .05), (s * .5, dy * .6, .7), .030, .12, sides=4)
            feet[s] = A(x0 + s * .07, fy, fz)
        game = lambda p, bone: [bone, round(float(p[0]), 3), round(float(p[2]), 3), round(float(p[1]), 3)]
        anchors = dict(seat=game(p_seat, 'Spine'), hold_l=game(holds[-1], 'Chest'), hold_r=game(holds[1], 'Chest'), foot_l=game(feet[-1], 'Spine'), foot_r=game(feet[1], 'Spine'))
        ws, _ = hit(A(3 * k, sy, seat_z - .12), (-1, 0, 0)); wf, _ = hit(A(3 * k, sy, seat_z - .40), (-1, 0, 0)); print('JACKAL seat stage %d: z %.2f, width 0.12 below %.2f m, 0.40 below %.2f m, foot ledge at x %.2f z %.2f (drop %.2f)' % (st, seat_z, 2 * ws[0], 2 * wf[0], feet[1][0], fz, seat_z - fz), flush=True)
        neck = lambda t: np.array([np.interp(t, [0, .33, .66, 1], [q[i] for q in npts]) for i in range(3)])

        def mane(t, ang, lean_back, r, h, sides=5):
            """a blade on the neck: t along the neck (0 chest, 1 skull), the angle round it"""
            c = neck(t); ax = unit(neck(min(1, t + .1)) - neck(max(0, t - .1))); sidev = A(1, 0, 0); up = unit(np.cross(sidev, ax)); up = up if up[2] > 0 else -up; d = up * math.cos(ang) + sidev * math.sin(ang)
            p, n = hit(c + d * 3 * k, -d)
            if p is None: return
            dd = unit(d * 1. - ax * lean_back); m.gems(p - dd * r * 1.5, dd, r, h + r * .7, near='Neck2' if t > .45 else 'Neck1', sides=sides, jag=.16, tip=(1.6, 2.6)); root(p, d, r, h, dd, 'Neck2' if t > .45 else 'Neck1', splinters=False)
        if not big:
            for t, cnt, h in ((.30, 5, .22), (.62, 5, .18)):
                for i in range(cnt): a = -1.0 + 2.0 * i / (cnt - 1); mane(t, a, .9, .030 * k, h * k * (1 - .25 * abs(a)) * g.uniform(.9, 1.1), 4)
            m.step(2)
            for i in range(6): y = rest_y - .12 * k - i * .15 * k; q, nq = ring(ctr(y), g.uniform(-.08, .08)); grow(q, nq, (0, -.6, .4), .032 * k, (.20 - i * .018) * k, sides=5)
            m.step(3)
            for s in (-1, 1):
                cluster(ctr(yp + .04 * k), s * .60, (s * .3, -.6, .3), .038 * k, .24 * k, 5, .09 * k, sides=4)
                E = b['ForeLower.' + ('R' if s > 0 else 'L')] + A(s * ox, 0, 0); m.gems(E + A(s * .02, -.06, .02) * k, (s * .2, -1, .35), .026 * k, .17 * k, near='ForeUpper.' + ('R' if s > 0 else 'L'), sides=5)
            m.step(4)
            for s, nm in ((-1, 'L'), (1, 'R')):
                Wr = (b['ForeLower.' + nm] * .40 + b['ForeFoot.' + nm] * .60) + A(s * ox, 0, 0)
                for a in np.arange(5) * 1.2566 + .3: d = A(math.sin(a), -math.cos(a), 0); p, n = hit(Wr + d * k, -d, 2 * k); grow(p, None if p is None else -n if n @ d < 0 else n, (0, -.15, 1.0), .020 * k, g.uniform(.10, .15) * k + .02 * k, near='ForeLower.' + nm)
                m.gems(skull + A(s * .085 * hw, .02, .075) * k * hs, (s * .5, -.6, .6), .018 * k, .12 * k, near='Head')
            for i in range(4): mane(.82, -.9 + 1.8 * i / 3, .9, .026 * k, .16 * k, 4)
            m.step(5); e = tb[-1]; m.burst(e - unit(tb[-1] - tb[-2]) * .04 * k, unit(tb[-1] - tb[-2]), .030 * k, .20 * k, 4, .7, near='Tail5')
            br = P('Chest', 0, .16, -.12)
            for i in range(7): a = g.uniform(0, 6.28); seam(br + A(0, .2 * k, 0), br + A(math.cos(a) * .22, .1, math.sin(a) * .26) * k, .008 * k, bend=.12)
            for s in (-1, 1):
                for i in range(3): q, nq = ring(ctr(ys - i * .2 * k), s * 1.0); grow(q, nq, (s * .5, -.6, .1), .024 * k, .14 * k)
        else:
            # the crown: rows of great blades round the neck and behind the head, the tallest on top
            for t, cnt, h, r, lb, span in ((.90, 11, .58, .070, .22, 2.15), (.68, 11, .50, .062, .45, 2.2), (.44, 9, .42, .054, .70, 2.0)):
                for i in range(cnt): a = -span + 2 * span * i / (cnt - 1); mane(t, a + g.uniform(-.05, .05), lb, r * k * g.uniform(.8, 1.25), h * k * (1 - .28 * abs(a) / span) * g.uniform(.75, 1.2), 6 if t > .8 else 5); mane(t - .05, a + g.uniform(.08, .14), lb + .1, r * k * .5, h * k * g.uniform(.28, .42), 4)
            for s in (-1, 1):       # two brow blades and the cheeks
                m.gems(skull + A(s * .055 * hw, .06, .09) * k * hs, (s * .35, -.55, .8), .026 * k, .26 * k, near='Head', sides=5, tip=(1.6, 2.6)); m.gems(skull + A(s * .105 * hw, .00, -.02) * k * hs, (s * .8, -.65, .0), .024 * k, .20 * k, near='Head', sides=5)
            # crystal along the back from the rest to the root of the tail
            for i in range(9): y = rest_y - .10 * k - i * .135 * k; q, nq = ring(ctr(y), g.uniform(-.06, .06)); grow(q, nq, (0, -.6, .45), .040 * k, (.30 - i * .018) * k * g.uniform(.9, 1.1), sides=5, tip=(1.5, 2.4))
            for s in (-1, 1):
                for i in range(6): y = rest_y - .14 * k - i * .19 * k; q, nq = ring(ctr(y), s * .30); grow(q, nq, (s * .3, -.6, .3), .026 * k, .15 * k * g.uniform(.8, 1.1))
            # cuffs of crystal at the forelegs, pointing up the leg
            for s, nm in ((-1, 'L'), (1, 'R')):
                E = b['ForeLower.' + nm] + A(s * ox, 0, 0); F_ = b['ForeFoot.' + nm] + A(s * ox, 0, 0)
                for row, (t, h, cnt) in enumerate(((.78, .20, 7), (.52, .24, 6), (.28, .20, 5))):
                    c = E * (1 - t) + F_ * t
                    for a in (np.arange(cnt) + .5 * row) * 6.283 / cnt:
                        d = A(math.sin(a), -math.cos(a), 0)
                        if d[0] * s < -.55: continue
                        p, n = hit(c + d * k, -d, 2 * k)
                        if p is not None: dd = unit(d * .55 + A(0, 0, 1)); m.gems(p - dd * .055 * k, dd, .024 * k * g.uniform(.85, 1.15), h * k * g.uniform(.8, 1.15) + .035 * k, near='ForeLower.' + nm, sides=4, tip=(1.5, 2.4)); S.append(ball(p - d * .012 * k, A(.040, .040, .050) * k, 10, 6))
                m.gems(E + A(s * .03, -.07, .03) * k, (s * .25, -1, .45), .034 * k, .26 * k, near='ForeUpper.' + nm, sides=5)
                # seams in the legs
                U = b['ForeUpper.' + nm] + A(s * (ox + .10 * k), 0, 0)
                for i in range(3): seam(U + A(s * .05, g.uniform(-.05, .05), .05) * k, E * .5 + F_ * .5 + A(s * .08, g.uniform(-.06, .06), 0) * k, .0075 * k, bend=.07)
                H = b['HindUpper.' + nm] + A(s * (ox + .14 * k), 0, 0); K = b['HindLower.' + nm] + A(s * (ox + .08 * k), 0, 0)
                for i in range(2): seam(H + A(0, g.uniform(-.08, .08), .05) * k, K + A(0, g.uniform(-.05, .05), -.08) * k, .0075 * k, bend=.08)
            # seams in the chest, from a bright heart
            br = P('Chest', 0, .17, -.14); hp, hn = hit(br + A(0, 2 * k, 0), (0, -1, 0)); hp = hp if hp is not None else br
            m.gems(hp - A(0, .05, 0) * k, (0, 1, .1), .050 * k, .10 * k, GLOW, near='Chest', sides=6, tip=(.8, 1.1))
            for i in range(11): a = i * 6.283 / 11 + g.uniform(-.2, .2); seam(hp, hp + A(math.cos(a) * .30, -.10, math.sin(a) * .34) * k, .009 * k, bend=.10, n=11)
            # the crystal tail tip
            e = tb[-1]; dt = unit(tb[-1] - tb[-2]); m.burst(e - dt * .05 * k, dt, .036 * k, .30 * k, 5, .8, near='Tail5')
            for i in range(4): c = tb[-2] * (1 - i * .22) + tb[-3] * (i * .22); m.gems(c + A(0, -.05, .04) * k, (g.uniform(-.3, .3), -.8, .6), .024 * k, .16 * k, near='Tail5' if i < 2 else 'Tail4')
            m.step(2)
            for i in range(8): a = -1.9 + 3.8 * i / 7; mane(.22, a, 1.0, .042 * k, .26 * k * g.uniform(.85, 1.1), 5)
            for i in range(5): mane(1.0, -1.1 + 2.2 * i / 4, .2, .034 * k, .28 * k, 5)
            m.step(3)
            for s, nm in ((-1, 'L'), (1, 'R')):
                cluster(ctr(yp + .04 * k), s * .62, (s * .3, -.6, .3), .042 * k, .30 * k, 6, .10 * k, sides=4)
                K = b['HindLower.' + nm] + A(s * ox, 0, 0); Hk = b['HindFoot.' + nm] + A(s * ox, 0, 0); c = Hk * .75 + b['HindToe.' + nm] * .25 + A(s * ox * .25, 0, 0)
                for a in np.arange(6) * 1.047: d = A(math.sin(a), -math.cos(a), 0); p, n = hit(c + d * k, -d, 2 * k); (m.gems(p - A(0, 0, .02) * k, unit(d * .5 + A(0, 0, 1)), .020 * k, .15 * k * g.uniform(.8, 1.1), near='HindFoot.' + nm) if p is not None and d[0] * s > -.55 else None)
                m.gems(Hk + A(0, -.03, .02) * k, (0, -.9, .6), .026 * k, .20 * k, near='HindLower.' + nm, sides=5)
            m.step(4)
            for s in (-1, 1):
                for i in range(5): q, nq = ring(ctr(ys + .1 * k - i * .24 * k), s * (1.0 + .1 * (i % 2))); grow(q, nq, (s * .5, -.65, .1), .028 * k, .18 * k * g.uniform(.8, 1.15))
                cluster(ctr(wy + .10 * k), s * 1.20, (s * .8, -.3, .1), .036 * k, .24 * k, 4, .09 * k)
            m.step(5)
            for i in range(4): c = neck(.80); a = g.uniform(-1.5, 1.5); a2 = a + g.uniform(.25, .45) * (1 if g.random() < .5 else -1); f_ = lambda q: c + A(math.sin(q) * .60, g.uniform(-.15, .05), .10 + math.cos(q) * .66) * k; m.bolt(f_(a), f_(a2), .006 * k, near='Neck2', group=i, bend=.10)
            for i in range(8): a = i * .785 + .3; seam(hp + A(math.cos(a) * .28, -.08, math.sin(a) * .30) * k, hp + A(math.cos(a + .3) * .50, -.30, math.sin(a + .3) * .50) * k, .007 * k, bend=.10)
            for s in (-1, 1):
                for i in range(4): q, nq = ring(ctr(ys - i * .22 * k), s * 1.35); q2, _ = ring(ctr(ys - i * .22 * k - .1 * k), s * .8); (seam(q, q2, .0065 * k, bend=.10) if q is not None and q2 is not None else None)
    m.step(1)
    # ---- longer hair down the back of each thigh and a fuller tail: flat locks that lie with the coat
    def lock(p, n, d, L, w, near=None):
        d = unit(A(*d)); x = unit(np.cross(n, d)); V = np.array([p - x * w - n * .004 * k, p + x * w - n * .004 * k, p + d * L * .55 + n * L * .14 + x * w * .7, p + d * L * .55 + n * L * .14 - x * w * .7, p + d * L + n * L * .08]); F = np.array([(0, 1, 2), (0, 2, 3), (3, 2, 4)])
        if np.cross(V[1] - V[0], V[2] - V[0]) @ n < 0: F = F[:, ::-1]
        m.put((V, F, np.array([.42, .42, .8, .8, 1.])), HIDE, FUR, p, near=near)
    if st:
        for s, nm in ((-1, 'L'), (1, 'R')):
            H = b['HindUpper.' + nm] + A(s * ox, 0, 0); Hk = b['HindFoot.' + nm] + A(s * ox, 0, 0)
            for i in range(pick(0, 5, 7, 8)):
                z = H[2] + .04 * k - (H[2] - Hk[2] - .10 * k) * i / pick(1, 4, 6, 7)
                for dx in (-.07, -.025, .025, .07):
                    q, nq = hit(A(H[0] + (dx + g.uniform(-.012, .012)) * k * lt, H[1] - 2 * k, z + g.uniform(-.02, .02) * k), (0, 1, 0), 3 * k)
                    if q is not None: nq = nq if nq[1] < 0 else -nq; lock(q, nq, (dx * 1.5, -.40, -1), pick(0, .20, .19, .18) * k * g.uniform(.8, 1.2), pick(0, .022, .020, .018) * k)
        ts, tr_ = curve(tb, np.array(tr) * k, 2)
        for i in range(1, len(ts) - 1):
            ax = unit(ts[i + 1] - ts[i - 1]); u_, w2, _ = frame(ax)
            for a in (np.arange(5) + .5 * (i % 2)) * 1.2566: o = u_ * math.cos(a) + w2 * math.sin(a); lock(ts[i] + o * tr_[i] * .92, o, ax + o * .35, pick(0, .22, .24, .24) * k * g.uniform(.8, 1.2), pick(0, .024, .024, .022) * k, near='Tail%d' % min(5, max(1, 1 + i * 5 // len(ts))))
    fb = b['Chest'][1]

    def sculpt(V, F, N, jaw):
        if jaw: return V
        u = 1 / k; body = np.clip((V[:, 2] * u - .55) * 4, 0, 1); mus = fbm(V, 4.2 * u, 2, 7) * .016 + fbm(V, 11 * u, 2, 3) * .006; rib = np.sin(V[:, 1] * u * 42) * .004 * np.clip(np.abs(N[:, 0]) * 1.5 - .5, 0, 1) * np.clip(1 - np.abs((V[:, 1] - (ys + fb) / 2) * u) * 3.2, 0, 1) * (st >= 1) * pick(0, 1.2, .8, .7)
        return V + N * ((mus * pick(.4, .9, 1.7, 1.9) * (.5 + .5 * body) + rib) * k)[:, None]

    def slots(c, n, jaw):
        if jaw: return np.where(n[:, 2] > .5, MOUTH, HIDE), np.where(n[:, 2] > .5, SKIN, FUR)
        under = (-n[:, 2] > .55) & (np.abs(c[:, 0]) < cw * k * .7) & (c[:, 2] > .5 * k); return np.where(under, BELLY, HIDE), np.full(len(c), FUR)
    return m, dict(want=WANT[st], sculpt=sculpt, slots=slots, cover=FUR, coat=(TUFTS[st], LONG[st], pick(1.25, 1.0, .8, .7))), anchors


def sire_build(raw): return build(raw, 3, True)


def pictures(folder):
    os.makedirs(folder, exist_ok=True); made = []
    for st in range(4):
        p = os.path.join(HERE, 'cache_s%d.pkl' % st)
        if os.path.exists(p): made.append((st, pickle.load(open(p, 'rb'))))
    M = man(); row = []
    for st, L in made: row = [(pets.at_level(L, 5), -40), (M, -40)] + row
    pets.stage(row, LOOK, os.path.join(folder, 'sheet.jpg'), 150, pad=.18, elev=12)
    for st, L in made:
        w = float(np.ptp(L['V'], 0).max()); pets.stage([(pets.at_level(L, 5), -40), (pets.at_level(L, 1), 0), (pets.at_level(L, 5), 180), (pets.at_level(L, 1), 90)], LOOK, os.path.join(folder, 'close_s%d.jpg' % st), min(4000, 900 / (w * 1.25)), pad=w * .06, elev=12)
    pets.stage([(pets.at_level(L, 5), 0) for st, L in made] + [(M, 0)] + [(pets.at_level(L, 5), 90) for st, L in made] + [(M, 90)], LOOK, os.path.join(folder, 'outline.jpg'), 100, black=True, pad=.2)
    p = os.path.join(HERE, 'cache_sire.pkl')
    if os.path.exists(p): L = pickle.load(open(p, 'rb')); pets.stage([(pets.at_level(L, 5), 140), (pets.at_level(L, 5), 90), (M, 90)], LOOK, os.path.join(folder, 'sire.jpg'), 110, night=True, pad=.3); pets.stage([(pets.at_level(L, 5), 90), (pets.at_level(L, 5), 0)], LOOK, os.path.join(folder, 'sire_outline.jpg'), 80, black=True, pad=.3)


if __name__ == '__main__':
    arg = sys.argv[sys.argv.index('--') + 1:]; raw, out, pic = arg[:3]; todo = arg[3:] or ['0', '1', '2', '3', 'pics']; os.makedirs(out, exist_ok=True); ap = os.path.join(HERE, 'anchors.json'); anc = json.load(open(ap)) if os.path.exists(ap) else {}
    for t in todo:
        if t == 'pics': pictures(pic); continue
        if t == 'sire':
            bpy.ops.wm.read_factory_settings(use_empty=True); m, kw = sire_build(os.path.join(raw, 'raw_neon_jackal_3.bin')); path = os.path.join(out, 'pet_neon_jackal_sire.bytes'); L = m.finish(path, **kw); pickle.dump(L, open(os.path.join(HERE, 'cache_sire.pkl'), 'wb'))
            print('JACKAL sire: triangles %d, outward %.3f, file %d KB' % (pets.count(L, 5), pets.outward(L), os.path.getsize(path) // 1024), flush=True); continue
        st = int(t); bpy.ops.wm.read_factory_settings(use_empty=True); m, kw, a = build(os.path.join(raw, 'raw_neon_jackal_%d.bin' % st), st); path = os.path.join(out, 'pet_neon_jackal_s%d.bytes' % st); L = m.finish(path, **kw); pickle.dump(L, open(os.path.join(HERE, 'cache_s%d.pkl' % st), 'wb'))
        if a: anc[str(st)] = a; json.dump(anc, open(ap, 'w'), indent=1)
        print('JACKAL stage %d: triangles at heart level 1 to 5: %s, outward %.3f, file %d KB' % (st, [pets.count(L, q) for q in range(1, 6)], pets.outward(L), os.path.getsize(path) // 1024), flush=True)
