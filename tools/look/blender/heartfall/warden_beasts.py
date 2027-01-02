"""Run 9, Heartfall: the Wardens' beasts over the skeletons of our grown pets (format LKB1), and the loose plates that fly off (LKM1).
blender -b --factory-startup -t 4 -P warden_beasts.py -- [brall siv mael | kit | pics | black]
Brall: a low wide ram with a wall of glass for a brow (ash_warden, stage 3). Siv: a lean eyeless hunter on stilts with blade wings and a
whip tail (violet_wyvern, stage 3). Nothing of the pets' own heads, domes or crowns is used."""
import os, sys, math, pickle
sys.dont_write_bytecode = True
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy
import wardens as Wd
from wardens import *
import kitlib
RAW6 = Wd.ROOT + '/Builds/LookTools/run6/bodies/raw'
KIT = Wd.WORK + '/Assets/NeonSyndicate/Resources/Look/Kit'
GLASSB = dict(Wd.GLASS_); STORMB = dict(Wd.STORM_); STORMB[MEMBRANE] = (.20, .33, .60); VOIDB = dict(Wd.VOID_)


def line(P, bones, lo, hi):
    """the bone whose stretch along y a point lies in"""
    return bones[int(np.clip(np.searchsorted(lo, P[1]) - 1, 0, len(bones) - 1))]


def brall(m):
    b = m.b; S = m.soft; g = m.g
    S.append(tube([(0, -1.75, 1.25), (0, -1.2, 1.32), (0, -.3, 1.42), (0, .6, 1.50), (0, 1.4, 1.55), (0, 1.95, 1.55)], [.35, .62, .74, .80, .80, .58], 24, (1.22, .86))); S.append(ball((0, 1.15, 1.95), (.78, .85, .42)))
    S.append(tube([(0, 1.7, 1.60), (0, 2.3, 1.66), (0, 2.9, 1.66), (0, 3.3, 1.58)], [.58, .52, .50, .40], 20, (1.15, .9))); S.append(tube([(0, -1.5, 1.35), b['Tail1'], b['Tail2'], b['Tail3']], [.36, .25, .16, .07], 12))
    for s in (-1, 1):
        q = SD(s); P, R = curve([A(s * .62, 1.40, 1.50), b['ForeUpper.' + q], b['ForeLower.' + q], b['ForeFoot.' + q], b['ForeToe.' + q] + A(0, 0, .06)], [.44, .40, .31, .26, .27], 3); S.append(tube(P, R, 14))
        P, R = curve([A(s * .60, -1.15, 1.35), b['HindUpper.' + q], b['HindLower.' + q], b['HindFoot.' + q], b['HindToe.' + q] + A(0, 0, .06)], [.48, .42, .31, .25, .26], 3); S.append(tube(P, R, 14))
    # the brow: a wall of thick glass, leaning forward, with cracks of light and two plates over its upper half
    H = Smith(m, 'Head'); y0 = 3.50; bend = .12; lean = .13; z0, z1 = 1.12, 2.62; hw = 1.28; yat = lambda x, z: y0 - bend * (x / hw) ** 2 + (z - z0) * lean
    G = board(-hw, hw, z0, z1, y0, bend, 7, 9, clip=.22); G[:, :, 1] += (G[:, :, 2] - z0) * lean; H.plate(G, .24, CRYSTAL, GROWN, (0, 0, 1.8), inner=True)
    for i in range(7):
        x = g.uniform(-1.05, 1.05); z = g.uniform(1.3, 1.75); P = []
        for j in range(6): P.append((x, yat(x, z) + .246, z)); x = float(np.clip(x + g.uniform(-.22, .22), -1.15, 1.15)); z += g.uniform(.12, .24)
        H.put(tube(P, .013, 3), GLOW, LIGHT)
    for s in (-1, 1):
        x0, x1 = sorted((s * .10, s * 1.20)); G2 = board(x0, x1, 1.92, 2.58, y0 + .245, 0., 4, 5, clip=.0); G2[:, :, 1] += -bend * (G2[:, :, 0] / hw) ** 2 + (G2[:, :, 2] - z0) * lean; G2[:, :, 2] -= .20 * (np.abs(G2[:, :, 0]) / hw) ** 3
        H.plate(G2, .07, HIDE, STONE, (0, 0, 1.8), trim=.024, bed=.05, glow=.012)
        H.put(bar((s * .42, 2.95, 1.75), (s * .62, yat(.6, 1.75) + .02, 1.80), .16, .14), BELLY, IRON, smooth=False); H.put(bar((s * .40, 2.95, 1.40), (s * .70, yat(.7, 1.3) + .02, 1.30), .14, .12), BELLY, IRON, smooth=False)
        Wd.ramhorn(m, A(0, 2.88, 1.98), s, 3.7)
    H.put(bar((-hw * .97, y0 - bend + .10, z0 + .02), (hw * .97, y0 - bend + .10, z0 + .02), .30, .10, (0, 0, 1)), BELLY, IRON, smooth=False); H.put(box((0, yat(0, 1.55) + .245, 1.55), (.34, 0, 0), (0, .012, 0), (0, 0, .018)), GLOW, LIGHT, smooth=False)
    # the back: four great slabs like roof tiles, the front one highest
    for bone, ya, yb, zc, r in (('Pelvis', -1.78, -.70, 1.30, .80), ('Root', -.86, .22, 1.40, .90), ('Spine', .08, 1.12, 1.50, .99), ('Chest', .98, 2.02, 1.60, 1.08)):
        Sm = Smith(m, bone); Sm.plate(wrapG((0, ya, zc - .05), (0, yb, zc), r * .93, r, -64, 64, front=(0, 0, 1), sq=(1.30, .80), rows=3, cols=5), .10, HIDE, STONE, (0, (ya + yb) / 2, 1.2), trim=.028)
        Sm.put(tube([(s_ * r * 1.30 * math.sin(q) * .93, ya + .06, zc - .05 + r * .80 * .93 * math.cos(q) + .03) for s_ in (1,) for q in np.radians(np.linspace(-60, 60, 9))], .016, 3), GLOW, LIGHT)
    for s in (-1, 1):
        q = SD(s); Smith(m, 'Scapula.' + q).plate(wrapG((s * .98, 1.45, .98), (s * .74, 1.40, 1.80), .55, .46, -72, 72, front=(s, 0, 0), rows=3, cols=5), .08, HIDE, STONE, (s * .7, 1.4, 1.4), trim=.024)
        Smith(m, 'Pelvis').plate(wrapG((s * 1.0, -1.15, .98), (s * .72, -1.15, 1.62), .56, .44, -72, 72, front=(s, 0, 0), rows=3, cols=5), .08, HIDE, STONE, (s * .7, -1.15, 1.3), trim=.024)
        for fo, lo, to in (('ForeFoot.', 'ForeLower.', 'ForeToe.'), ('HindFoot.', 'HindLower.', 'HindToe.')):
            f, l, t = b[fo + q], b[lo + q], b[to + q]; Smith(m, lo + q).plate(wrapG(f + A(0, 0, .05), l, .30, .36, -65, 65, front=(s * .5, 1, 0), rows=3, cols=4), .06, BELLY, IRON, (f + l) / 2, trim=.018, trimslot=ACCENT)
            T = Smith(m, to + q); T.put(tube([(t[0], t[1], -.005), (t[0], t[1], .06), (t[0], t[1], .24)], [.30, .32, .27], 8), CLAW, HORN, smooth=False); T.ring((t[0], t[1], .25), (0, 0, 1), .275, .022, GLOW, LIGHT, 10)
    T3 = Smith(m, 'Tail3'); T3.put(gem(b['Tail3'] + A(0, .1, 0), (0, -1, .3), .10, .45, g, sides=5, chips=0), CRYSTAL, GROWN, edge=.9)

    def slots(cc, n, jaw): low = n[:, 2] < -.35; return np.where(low, CLAW, HIDE), np.where(low, SCALES, STONE)
    return dict(slots=slots, fill=1.2, soft=3, vox=.034)


def siv(m):
    b = m.b; S = m.soft; g = m.g; hd = b['Head']
    tz = [(-1.35, 1.60, .20), (-.9, 1.68, .34), (0, 1.62, .36), (.7, 1.60, .46), (1.25, 1.66, .42), (1.55, 1.90, .28)]; S.append(tube([(0, y, z) for y, z, r in tz], [r for y, z, r in tz], 20, (.78, 1.12)))
    P, R = curve([A(0, 1.2, 1.62), b['Neck1'], b['Neck2'], b['Neck3'], b['Neck4'], hd], [.34, .27, .21, .18, .165, .16], 4); S.append(tube(P, R, 14))
    S.append(tube([hd + A(0, -.40, .30), hd + A(0, -.05, .10), hd + A(0, .45, -.08), hd + A(0, 1.0, -.28), hd + A(0, 1.60, -.44)], [.04, .21, .19, .11, .015], 14, (.58, 1.)))
    J = [b['Tail%d' % i] for i in range(1, 9)]; E = J[-1] + (J[-1] - J[-2]) * 1.0; P, R = curve([A(0, -1.1, 1.64)] + J + [E], [.22, .19, .16, .13, .105, .085, .065, .05, .035, .02], 3); S.append(tube(P, R, 10))
    for s in (-1, 1):
        q = SD(s); P, R = curve([A(s * .36, -.82, 1.66), b['HindUpper.' + q], b['HindLower.' + q], b['HindFoot.' + q], b['HindToe.' + q] + A(0, .05, .05)], [.30, .27, .15, .10, .09], 4); S.append(tube(P, R, 12)); S.append(ball(b['HindUpper.' + q] + A(0, .05, -.12), (.20, .30, .36)))
        t = b['HindToe.' + q]; T = Smith(m, 'HindToe.' + q)
        for dx in (-.16, 0, .16): T.put(clay.claw(t + A(dx, .10, .05), (dx * 2.5, 1, -.05), (0, 0, 1), .52, .065, 6, .45), CLAW, HORN)
        T.put(clay.claw(t + A(0, -.08, .06), (0, -1, .1), (0, 0, 1), .30, .05, 6, .5), CLAW, HORN); Smith(m, 'HindFoot.' + q).put(clay.claw(b['HindFoot.' + q] + A(0, -.06, 0), (0, -1, .6), (0, 0, -1), .42, .055, 6, .3), CLAW, HORN)
        Smith(m, 'HindLower.' + q).plate(wrapG(b['HindFoot.' + q], b['HindLower.' + q], .13, .19, -50, 50, front=(s * .4, 1, 0), rows=3, cols=4), .03, BELLY, IRON, (b['HindFoot.' + q] + b['HindLower.' + q]) / 2)
        n0 = len(m.hard); m.wing(s, b['WingArm.R'], b['WingFore.R'], b['WingHand.R'], [A(5.95, .95, 1.98), A(5.60, .30, 1.90), A(4.85, -.20, 1.78)], A(.42, .50, 1.62), tuple(n + q for n in ('WingArm.', 'WingFore.', 'WingHand.', 'WingFinger1.', 'WingFinger2.', 'WingFinger3.')) + ('Spine',), r=(.115, .085, .06, .038), sag=.22); Wd.recolour(m, n0, ACCENT, IRON)
        Smith(m, 'WingHand.' + q).put(gem(b['WingHand.R'] * A(s, 1, 1), (s * .2, 1, .3), .07, .5, g, sides=4, chips=0), CRYSTAL, GROWN, edge=.9)
    # bronze ribs outside, light between them
    ys = np.array([y for y, z, r in tz]); zs = np.array([z for y, z, r in tz]); rs = np.array([r for y, z, r in tz])
    for i, y in enumerate(np.linspace(-.72, 1.28, 9)):
        zc = float(np.interp(y, ys, zs)); r = float(np.interp(y, ys, rs)); bone = 'Pelvis' if y < -.45 else 'Root' if y < .42 else 'Spine' if y < .95 else 'Chest'; Sm = Smith(m, bone)
        for s in (-1, 1):
            arc = lambda e, dy, a0=8, a1=152: [(s * (r * .78 + e) * math.sin(q), y + dy - .10 * math.sin(q), zc + (r * 1.12 + e) * math.cos(q)) for q in np.radians(np.linspace(a0, a1, 9))]
            Sm.put(tube(arc(.022, 0), [.040, .040, .038, .036, .034, .032, .028, .022, .012], 5), BELLY, IRON)
            if i < 8: Sm.put(tube(arc(.006, .125, 25, 140), .009, 3), GLOW, LIGHT)
        Sm.put(clay.claw((0, y, zc + r * 1.12), (0, -.8, 1), (0, -1, 0), .30 + .10 * math.sin(i * 1.3), .05, 5, .3), ACCENT, IRON)
    nk = [b['Neck1'], b['Neck2'], b['Neck3'], b['Neck4'], hd]
    for i in range(4):
        for f in (.3, .75): Smith(m, 'Neck%d' % (i + 1)).ring(nk[i] + (nk[i + 1] - nk[i]) * f, nk[i + 1] - nk[i], float(np.interp(i + f, range(5), [.27, .21, .18, .165, .16])) + .02, .018, BELLY, IRON, 10)
    H = Smith(m, 'Head'); H.put(clay.claw(hd + A(0, -.12, .26), (0, -1, .50), (0, 0, -1), 1.25, .085, 6, .18), ACCENT, IRON); H.put(tube([hd + A(0, -.02, .315), hd + A(0, .45, .115), hd + A(0, 1.0, -.165), hd + A(0, 1.5, -.395)], .016, 4), GLOW, LIGHT)
    for s in (-1, 1): H.plate(wrapG(hd + A(0, -.1, .08), hd + A(0, .95, -.27), .215, .125, s * 25, s * 120, front=(0, 0, 1), sq=(.60, 1.), rows=4, cols=4), .018, BELLY, IRON, hd + A(0, .4, -.1), trim=.008, trimslot=ACCENT)
    T8 = Smith(m, 'Tail8'); d = unit(J[-1] - J[-2]); T8.put(gem(E - d * .12, d, .105, .80, g, sides=4, chips=0), GLOW, GROWN, edge=.9)
    for s in (-1, 1): T8.put(clay.claw(E - d * .05, d * .45 + A(s, 0, .1), -d, .50, .05, 6, .55), CLAW, HORN)
    for i in range(1, 8): Smith(m, 'Tail%d' % i).ring((J[i - 1] + J[i]) / 2, J[i] - J[i - 1], float(np.interp(i + .5, range(10), [.22, .19, .16, .13, .105, .085, .065, .05, .035, .02])) + .015, .015, BELLY, IRON, 8)

    def slots(cc, n, jaw): return np.full(len(cc), CLAW), np.full(len(cc), CHITIN)
    return dict(slots=slots, fill=1.2, soft=3, vox=.028)


def mael(m):
    b = m.b; S = m.soft; g = m.g; hd = b['Head']
    S.append(tube([(0, -1.8, 1.15), (0, -1.2, 1.25), (0, -.3, 1.32), (0, .6, 1.36), (0, 1.4, 1.36), (0, 2.0, 1.28)], [.40, .66, .78, .84, .84, .66], 24, (1.45, .62))); S.append(ball((0, 1.9, 1.05), (.62, .42, .50)))
    S.append(tube([(0, 1.7, 1.45), b['Neck2'] + A(0, 0, -.12), hd + A(0, 0, -.15), hd + A(0, .75, -.25), hd + A(0, 1.35, -.42)], [.50, .44, .42, .36, .10], 18, (1.35, .55)))
    J = [b['Tail%d' % i] for i in range(1, 7)]; E = J[-1] + (J[-1] - J[-2]); P, R = curve([A(0, -1.5, 1.25)] + J + [E], [.40, .32, .27, .22, .18, .14, .10, .03], 3); S.append(tube(P, R, 12, (1.5, .55)))
    for s in (-1, 1):
        q = SD(s)
        for names, top, rr in ((('ForeUpper.', 'ForeLower.', 'ForeFoot.', 'ForeToe.'), A(s * .62, 1.40, 1.35), [.38, .32, .23, .18, .20]), (('HindUpper.', 'HindLower.', 'HindFoot.', 'HindToe.'), A(s * .60, -1.15, 1.25), [.40, .34, .24, .18, .20])):
            pts = [top] + [b[n + q] for n in names]; pts[-1] = pts[-1] + A(0, 0, .06); P2, R2 = curve(pts, rr, 3); S.append(tube(P2, R2, 12)); t = b[names[3] + q]; T = Smith(m, names[3] + q)
            for dx in (-.17, 0, .17): T.put(clay.claw(t + A(dx, .10, .10), (dx * 2 + s * .3, 1, -.1), (0, 0, 1), .50, .075, 6, .6), CLAW, HORN)
            Smith(m, names[1] + q).plate(wrapG(b[names[2] + q] + A(0, 0, .05), b[names[1] + q], .24, .30, -70, 70, front=(s * .6, .8, 0), rows=3, cols=4), .05, ACCENT, IRON, (b[names[2] + q] + b[names[1] + q]) / 2, trim=.016, trimslot=BELLY)
    # the back: low wide lames of black bronze, light in the seam under each
    for i, (bone, ya, yb, zc, r) in enumerate((('Pelvis', -1.85, -1.05, 1.18, .70), ('Pelvis', -1.18, -.40, 1.26, .80), ('Root', -.52, .26, 1.32, .86), ('Spine', .14, .92, 1.36, .90), ('Spine', .80, 1.50, 1.38, .90), ('Chest', 1.38, 2.10, 1.40, .86))):
        Sm = Smith(m, bone); G = wrapG((0, ya, zc - .04), (0, yb, zc), r * .95, r, -72, 72, front=(0, 0, 1), sq=(1.52, .60), rows=3, cols=7); Sm.plate(G, .07, ACCENT, IRON, (0, (ya + yb) / 2, 1.0), trim=.020, trimslot=BELLY); Sm.put(tube(G[0] + A(0, .05, .035), .013, 3), GLOW, LIGHT)
        Sm.put(gem((0, (ya + yb) / 2, zc + r * .60 + .02), (0, -.7, 1), .07, .30 + .08 * (i % 2), g, sides=4, chips=0), CRYSTAL, GROWN, edge=.9)
    H = Smith(m, 'Head'); H.plate(wrapG(hd + A(0, -.35, -.15), hd + A(0, 1.25, -.40), .50, .17, -78, 78, front=(0, 0, 1), sq=(1.35, .58), rows=5, cols=7), .05, ACCENT, IRON, hd + A(0, .4, -.5), trim=.016, trimslot=BELLY)
    H.put(tube([hd + A(x, 1.12 - .5 * abs(x), -.40 + .05) for x in np.linspace(-.30, .30, 7)], .014, 3), GLOW, LIGHT)
    Wd.chestmaw(m, (0, 2.32, 1.00), .42, 'Chest')
    for i in (2, 4, 6): Smith(m, 'Tail%d' % i).put(clay.claw(J[i - 1] + A(0, 0, .05), (0, -.7, 1), (0, -1, 0), .34, .06, 5, .3), ACCENT, IRON)
    T6 = Smith(m, 'Tail6'); T6.put(gem(E - unit(J[-1] - J[-2]) * .1, J[-1] - J[-2], .09, .5, g, sides=4, chips=0), CRYSTAL, GROWN, edge=.9)

    def slots(cc, n, jaw): return np.full(len(cc), CLAW), np.full(len(cc), CHITIN)
    return dict(slots=slots, fill=1.2, soft=3, vox=.034)


BEASTS = dict(brall=('ash_warden', brall, GLASSB, 21000), siv=('violet_wyvern', siv, STORMB, 21000), mael=('ash_warden', mael, VOIDB, 20500))


def build(key):
    arch, fn, look, total = BEASTS[key]; m = pets.Pet(os.path.join(RAW6, 'raw_%s_3.bin' % arch), 950 + len(key)); kw = fn(m); hard = sum(len(q['F']) for q in m.hard); path = os.path.join(Wd.OUT, 'beast_%s.bytes' % key)
    L = m.finish(path, want=int(np.clip(total - hard, 5000, 16000)), **kw); V = L['V']; line_ = 'beast_%s.bytes  triangles %d (hard %d)  %d KB  bones %d  size x %.2f y %.2f to %.2f z %.2f' % (key, len(L['T']), hard, os.path.getsize(path) // 1024, len(m.names), V[:, 0].max() * 2, V[:, 1].min(), V[:, 1].max(), V[:, 2].max())
    print('BEAST', line_, 'outward %.3f' % pets.outward(L), flush=True); pickle.dump(L, open(os.path.join(Wd.PIC, 'cache_%s.pkl' % key), 'wb'))
    rd = os.path.join(Wd.PIC, 'READY.txt'); old = [x for x in (open(rd).read().splitlines() if os.path.exists(rd) else []) if not x.startswith('beast_%s.bytes' % key)]; open(rd, 'w').write('\n'.join(old + [line_]) + '\n')


# ---------------------------------------------------------------- the loose plates (LKM1, around their own middle, metres of the game)
def kadd(k, parts, slot, smooth=True):
    for V, F in parts: k.add(V, F if Wd.CONV > 0 else np.asarray(F)[:, ::-1], None, smooth, slot)


def kplate(k, G, t, slot, bed=0., trim=0., mid=None):
    c = G.reshape(-1, 3).mean(0) if mid is None else mid; G = G - c; away = (0, -3., 0); parts, loop = slab(G, t, away, inner=True); kadd(k, parts, slot)
    if trim: V, F = tube(np.concatenate([loop, loop[:1]]), trim, 4, ends=False); kadd(k, [(V, F)], 'metal')
    if bed: kadd(k, slab(grow(G, bed) - A(0, t * .5, 0), t * .45, away, inner=True)[0], 'crystal')


def plate_1(k): kplate(k, wrapG((0, -.36, -.26), (0, -.36, .26), .36, .30, -40, 40, rows=5, cols=6, bulge=.07), .03, 'metal', bed=.03, trim=.009)      # a chest plate, 0.5 m


def plate_2(k): kplate(k, wrapG((0, -.2, 0), (0, .2, 0), .21, .21, -95, 85, front=(.3, 1, 0), rows=4, cols=6, bulge=.10) @ np.array([[1, 0, 0], [0, 0, 1], [0, 1, 0.]]), .033, 'metal', bed=.028, trim=.01)      # a shoulder, 0.55 m


def plate_3(k):      # the shield's face, 1.3 m high
    G = board(-.40, .40, -.65, .65, 0, .06, 7, 5, clip=.07); kplate(k, G, .035, 'metal', bed=.04, trim=.011, mid=A(0, 0, 0))
    for z in (-.32, .32): kadd(k, slab(board(-.44, .44, z - .05, z + .05, .04, .07, 2, 5), .022, (0, -3, 0), inner=True)[0], 'rock')


def plate_4(k):      # one slab of a door leaf, 0.9 by 0.75 m
    G = board(-.45, .45, -.37, .37, 0, .03, 4, 5); kplate(k, G, .09, 'rock', trim=.022, mid=A(0, 0, 0)); kadd(k, slab(board(-.45, .45, -.39, -.27, .092, .03, 2, 5), .03, (0, -3, 0), inner=True)[0], 'metal'); kadd(k, slab(board(-.30, .30, -.16, .26, .092, .015, 2, 3), .02, (0, -3, 0), inner=True)[0], 'crystal')


def view(L): q = dict(L); q['kind'] = L['kind'] % 32; return q


if __name__ == '__main__':
    arg = sys.argv[sys.argv.index('--') + 1:]; load = lambda k: pickle.load(open(os.path.join(Wd.PIC, 'cache_%s.pkl' % k), 'rb'))
    for a in arg:
        try:
            if a in BEASTS: bpy.ops.wm.read_factory_settings(use_empty=True); build(a)
            elif a == 'kit':
                for i, fn in enumerate((plate_1, plate_2, plate_3, plate_4)): kitlib.make('warden_plate_%d' % (i + 1), fn, KIT, seed=7, lods=1, ao=1.2, samples=16, ground=False)
            elif a == 'pics':
                for k in BEASTS:
                    if os.path.exists(os.path.join(Wd.PIC, 'cache_%s.pkl' % k)): L = view(load(k)); O.stage([(L, -35, BEASTS[k][2]), (L, 90, BEASTS[k][2]), (L, 150, BEASTS[k][2]), (O.man(), -35, Wd.GLASS_)], os.path.join(Wd.PIC, 'sheet_%s.jpg' % k), 1500, elev=14.)
        except Exception:
            import traceback; traceback.print_exc(); print('FAILED', a, flush=True)
