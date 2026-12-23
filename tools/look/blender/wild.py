"""Look Revamp: the wild creatures and the bosses, built on the game's own skeletons (sizes, bones and names stay).
blender --background --python wild.py -- <folder with .raw bodies> <out folder> <preview folder> <key> <key> ..."""
import os, sys, math
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from clay import *
SIDES = ((-1, 'L'), (1, 'R'))


def many(m, pre): return sorted([n for n in m.names if n.startswith(pre)], key=lambda n: int(''.join(c for c in n if c.isdigit()) or 0))


def quad(m, fat=1., leg=1., out=.04, sq=(.86, 1.05), tail=(.075, .012), neck=(.17, .12), talon=False, toes=4, sprawl=False, low=0.):
    """a four-legged body on the shared skeleton: ribs, waist, haunches, shoulders, legs, paws"""
    b = m.b; h = b['Pelvis'][2]; S = m.soft; ne = [b[n] for n in many(m, 'Neck')]; tl = [b[n] for n in many(m, 'Tail')]; z = A(0, 0, low * h); a = b['Pelvis']; c = b['Chest']
    S.append(tube(*curve([a * .45 + tl[0] * .55 + z, a + z, a * .55 + c * .45 + z + A(0, 0, .015 * h), a * .25 + c * .75 + z - A(0, 0, .02 * h), c + z - A(0, 0, .01 * h), c + A(0, .10 * h, .03 * h) + z], np.array([.11, .195, .168, .222, .215, .12]) * h * fat), 26, sq))
    S.append(tube(*curve([c + z * .5 + A(0, -.04 * h, .02 * h)] + ne[1:] + [b['Head']], np.linspace(neck[0], neck[1], len(ne) + 1) * h * fat), 20))
    e = tl[-1] + unit(tl[-1] - tl[-2]) * np.linalg.norm(tl[-1] - tl[-2]) * 1.0; S.append(tube(*curve([a * .5 + tl[0] * .5 + z] + tl[1:] + [e], np.linspace(tail[0] ** .5, tail[1] ** .5, len(tl) + 1) ** 2 * h), 14))
    k = leg * h
    for s, n in SIDES:
        x = A(out * h * s, 0, 0); q = lambda nm, *d: b[nm + '.' + n] + x + A(d[0] * s, d[1], d[2]) * k; U, L, F, T = [q('Fore' + p, 0, 0, 0) for p in ('Upper', 'Lower', 'Foot', 'Toe')]; F[2] = max(F[2], .10 * k)
        S.append(ball(b['Scapula.' + n] * .5 + b['ForeUpper.' + n] * .5 + x * .7, np.array([.080, .15, .19]) * k)); S.append(cap(U, L, .094 * k, .064 * k)); S.append(ball(L * .72 + F * .28, np.array([.058, .064, .115]) * k)); S.append(cap(L, F, .058 * k, .039 * k))
        U2, L2, F2, T2 = [q('Hind' + p, 0, 0, 0) for p in ('Upper', 'Lower', 'Foot', 'Toe')]
        S.append(ball(U2 + A(-.01 * s, -.01, -.01) * k, np.array([.095, .175, .205]) * k)); S.append(cap(U2, L2, .125 * k, .068 * k)); S.append(ball(L2 * .70 + F2 * .30, np.array([.050, .066, .110]) * k)); S.append(cap(L2, F2, .062 * k, .035 * k)); S.append(cap(F2, A(T2[0], T2[1] - .02 * k, .05 * k), .035 * k, .034 * k))
        for t, bone in ((T, 'ForeToe.'), (T2, 'HindToe.')):
            S.append(ball((t[0], t[1] + .035 * k, .047 * k), np.array([.066, .085, .046]) * k))
            for i in range(toes):
                u = (i - (toes - 1) / 2) / (toes - 1) * 2; p0 = A(t[0] + u * .046 * k, t[1] + .085 * k - abs(u) * .012 * k, .034 * k); p1 = p0 + A(u * .018 * k, (.052 if not talon else .085) * k, -.010 * k); S.append(cap(p0, p1, .027 * k, .021 * k, 10, 3)); m.put(claw(p1 + A(0, .012 * k, .004 * k), (u * .3, 1, .12), (0, 0, 1), (.052 if not talon else .10) * k, .0145 * k, bend=.55), CLAW, HORN, near=bone + n)
    return h


def coat_ice(m, n, h, near=None):
    pass


def teeth(m, line, down, L, r, near='Head', slot=CLAW):
    for p in line: m.put(claw(p, down, (0, -1, 0), L * m.g.uniform(.75, 1.2), r, 6, .18), slot, HORN, near=near, tint='ivory')


def cat(m, u, long=1., ear=.10, point=.35, fang=.045, broad=1., eye=1., ruff=0):
    """a big cat's (or a jackal's) head, sized by its skull"""
    C = m.b['Head']; k = u / .105; H = lambda x, y, z: C + A(x, y * (long if y > .1 else 1), z) * k; S = m.soft
    S.append(ball(H(0, .035, .022), np.array([.104, .115, .094]) * k)); S.append(cap(H(0, .095, -.012), H(0, .195, -.030), .061 * k * broad, .047 * k * broad, 18, 5, (1.08, .84))); S.append(cap(H(0, .06, .054), H(0, .205, .006), .036 * k, .025 * k)); m.jaw.append(cap(H(0, .055, -.072), H(0, .170, -.084), .047 * k, .030 * k, 16, 4, (1.05, .56)))
    m.put(ball(H(0, .238, -.004), np.array([.021, .012, .014]) * k, 12, 8), MOUTH, WETBLACK, near='Head')
    for s, n in SIDES:
        S.append(ball(H(.058 * s * broad, .065, -.022), .056 * k * broad)); S.append(ball(H(.025 * s * broad, .192, -.036), .033 * k * broad)); S.append(cap(H(.026 * s, .142, .046), H(.078 * s, .068, .056), .015 * k, .022 * k)); e = H(.050 * s, .128, .020); out = A(.55 * s, .82, .12); m.lids(e, out, .0180 * k * eye, .33 / eye ** 2, 1.26); m.eye(e, out, .0180 * k * eye, pupil=(.34, 1.12)); S.append(cap(H(.020 * s, .150, .052), H(.082 * s, .100, .050), .013 * k * eye, .015 * k * eye))
        for i in range(ruff):      # the mane of fur behind the jaw
            v = i / max(1, ruff - 1.); q = H((.098 - .030 * v) * s * broad, .010 - .02 * (i % 2), .030 - .125 * v); d = unit(A((.75 - .45 * v) * s, -.80, .10 - .75 * v)); t = np.linspace(0, 1, 5)[:, None]; m.put(tube(q + d * .085 * k * t + A(0, 0, -.022) * k * t * t, np.array([.017, .019, .014, .008, .001]) * k, 7, (1, .5)), HIDE if i % 3 else BELLY, FUR, near='Head')
        ep = H(.066 * s, .005, .082); t = np.linspace(0, 1, 7)[:, None]; P = ep + A(.028 * s, -.020, ear) * k * t; v = tube(P, np.array([.040, .042, .038, .031, .022, .012, .003])[:, ] * k * (1 if point < .5 else 1.1), 12, (1, .34), (0, 1, 0)); m.put(v, HIDE, FUR, near='Ear.' + n); v = tube(P + A(0, .006, .004) * k, np.array([.026, .029, .026, .021, .014, .007, .002]) * k, 10, (1, .30), (0, 1, 0)); m.put(v, BELLY, SKIN, near='Ear.' + n, dim=.45)
        teeth(m, [H(.026 * s, .200, -.050)], (0, .08, -1), fang * k, .0088 * k); teeth(m, [H(.021 * s, .182, -.068)], (0, .1, 1), fang * .7 * k, .0070 * k, 'Jaw'); teeth(m, [H((.030 + .008 * i) * s, .175 - .022 * i, -.052) for i in range(4)], (0, 0, -1), .012 * k, .0042 * k)


def lizard(m, u):
    C = m.b['Head']; k = u / .13; H = lambda x, y, z: C + A(x, y, z) * k; S = m.soft; g = m.g
    S.append(ball(H(0, .03, .02), np.array([.150, .165, .098]) * k)); S.append(cap(H(0, .12, .005), H(0, .35, -.022), .108 * k, .060 * k, 20, 5, (1, .72))); S.append(ball(H(0, .375, -.008), np.array([.055, .040, .036]) * k)); m.jaw.append(cap(H(0, .02, -.064), H(0, .345, -.078), .118 * k, .054 * k, 18, 5, (1, .42)))
    for s, n in SIDES:
        S.append(ball(H(.105 * s, .02, -.012), np.array([.066, .10, .066]) * k)); S.append(cap(H(.058 * s, .235, .056), H(.128 * s, .075, .092), .023 * k, .032 * k)); e = H(.099 * s, .168, .046); out = A(.86 * s, .48, .14); m.lids(e, out, .0225 * k, .28, 1.25); m.eye(e, out, .0225 * k, pupil=(.26, 1.05)); m.put(ball(H(.026 * s, .404, .006), np.array([.011, .009, .008]) * k, 8, 5), MOUTH, WETBLACK, near='Head')
        teeth(m, [H((.098 - .0062 * i) * s, .120 + .034 * i, -.044) for i in range(8)], (.12 * s, 0, -1), .034 * k, .0098 * k); teeth(m, [H((.090 - .0060 * i) * s, .140 + .034 * i, -.066) for i in range(7)], (.10 * s, 0, 1), .028 * k, .0085 * k, 'Jaw')
        for i in range(5): m.put(claw(H((.120 + .016 * (i % 2)) * s, .055 - .038 * i, .060 - .026 * i), (.62 * s, -.70, .25 - .1 * i), (0, 0, -1), (.095 - .008 * i) * k, .026 * k, 8, .22), HIDE, HORN, near='Head')
    for i in range(9): x = (i % 3 - 1) * .062; y = .19 - .085 * (i // 3); m.put(plate(H(x, y, .098 - abs(x) * .35 - .012 * (i // 3 == 0)), (x * 5, .1, 1), (0, -1, .1), .085 * k, .115 * k, .010 * k, .026 * k, g), HIDE, STONE, near='Head')


def dragon(m, u):
    C = m.b['Head']; k = u / .16; H = lambda x, y, z: C + A(x, y, z) * k; S = m.soft
    S.append(ball(H(0, .05, .03), np.array([.142, .19, .130]) * k)); S.append(cap(H(0, .18, .008), H(0, .545, -.052), .112 * k, .066 * k, 20, 5, (1, .80))); S.append(cap(H(0, .15, .085), H(0, .56, .002), .044 * k, .034 * k)); m.jaw.append(cap(H(0, .08, -.098), H(0, .525, -.135), .090 * k, .048 * k, 18, 5, (1, .48)))
    for s, n in SIDES:
        S.append(ball(H(.045 * s, .575, -.010), np.array([.030, .040, .026]) * k)); S.append(cap(H(.052 * s, .300, .088), H(.128 * s, .110, .118), .022 * k, .032 * k)); S.append(ball(H(.098 * s, .05, -.045), np.array([.058, .11, .066]) * k)); e = H(.098 * s, .205, .062); out = A(.88 * s, .44, .10); m.lids(e, out, .0270 * k, .26, 1.24); m.eye(e, out, .0270 * k, pupil=(.24, 1.05)); m.put(ball(H(.034 * s, .610, .004), np.array([.012, .010, .009]) * k, 8, 5), MOUTH, WETBLACK, near='Head')
        P, R = curve([H(.075 * s, .02, .115), H(.105 * s, -.16, .215), H(.150 * s, -.36, .285), H(.175 * s, -.54, .395)], np.array([.047, .038, .024, .003]) * k); m.put(tube(P, R, 10), CLAW, HORN, near='Head')
        for i in range(4): m.put(claw(H(.128 * s, .02 - .03 * i, .045 - .052 * i), (.70 * s, -.80, .10 - .1 * i), (0, 0, -1), (.17 - .025 * i) * k, .026 * k, 8, .2), CLAW, HORN, near='Head')
        teeth(m, [H((.095 - .0062 * i) * s, .20 + .049 * i, -.060 - .003 * i) for i in range(8)], (.12 * s, 0, -1), .050 * k, .0125 * k); teeth(m, [H((.080 - .0055 * i) * s, .22 + .046 * i, -.105 - .003 * i) for i in range(7)], (.12 * s, 0, 1), .040 * k, .0105 * k, 'Jaw')


def eagle(m, u):
    C = m.b['Head']; k = u / .11; H = lambda x, y, z: C + A(x, y, z) * k; S = m.soft
    S.append(ball(H(0, .015, .030), np.array([.098, .118, .100]) * k)); S.append(cap(H(0, .075, .025), H(0, .115, .018), .062 * k, .048 * k)); P, R = curve([H(0, .095, .022), H(0, .180, .034), H(0, .250, .010), H(0, .285, -.050), H(0, .278, -.090)], np.array([.054, .044, .031, .016, .002]) * k); m.put(tube(P, R, 14, (.80, 1.05)), CLAW, HORN, near='Head', tint='coal'); P, R = curve([H(0, .080, -.034), H(0, .160, -.042), H(0, .222, -.056)], np.array([.036, .025, .004]) * k); m.put(tube(P, R, 12, (.9, .55)), CLAW, HORN, near='Jaw', tint='coal')
    for s, n in SIDES:
        S.append(cap(H(.022 * s, .130, .074), H(.086 * s, .020, .086), .014 * k, .021 * k)); e = H(.064 * s, .088, .046); out = A(.80 * s, .58, .05); m.lids(e, out, .0225 * k, .20, 1.16); m.eye(e, out, .0225 * k, pupil=(.42, 1.10)); m.put(ball(H(.026 * s, .150, .050), np.array([.007, .012, .006]) * k, 8, 5), MOUTH, WETBLACK, near='Head')
        for i in range(4): m.put(leaf(H((.058 + .008 * i) * s, -.015 - .012 * i, .092 - .012 * i), (.36 * s, -.80, .85 - .28 * i), (0, .5, 1), (.15 - .018 * i) * k, .021 * k), HIDE, FUR, near='Ear.' + n)


def plume(m, dark='umber', pale='tan', fade=.55):
    """feathered wings: arm, flight feathers and two rows of coverts"""
    b = m.b; g = m.g
    for s, n in SIDES:
        w = {p: b[p + '.' + n] for p in ('WingArm', 'WingFore', 'WingHand', 'WingFinger1')}; a, e, c, t = [w[p] for p in ('WingArm', 'WingFore', 'WingHand', 'WingFinger1')]; u = np.linalg.norm(c - e); r = u * .075
        for p, q, ra, rb, bn in ((a, e, 1.25, .85, 'WingArm.'), (e, c, .85, .60, 'WingFore.'), (c, t, .60, .30, 'WingHand.')): m.put(cap(p, q, r * ra, r * rb, 12, 4), HIDE, FUR, near=bn + n, tint=pale)
        dim = lambda L: np.tile(np.concatenate([np.full(3, x) for x in (1, 1, .95, .80, fade + .1, fade)]), 2)
        for i in range(10): v = i / 9.; p = c + (t - c) * (1 - v) * 1.0; d = A(s * (1.0 * (1 - v) + .10 * v), .16 * (1 - v) - 1.0 * v ** .8, .02); m.put(leaf(p, d, (0, 0, 1), u * (1.32 - .50 * v), u * .070, .05), ACCENT, FUR, near='WingFinger%d.' % (1 + min(2, i // 4)) + n, tint=dark, dim=dim(1))
        for i in range(13): v = (i + .5) / 13; p = c + (e - c) * v + A(0, 0, -.004); m.put(leaf(p, (s * (.16 - .24 * v), -1, -.05), (0, 0, 1), u * (.80 - .10 * v), u * .066, .07), ACCENT, FUR, near='WingFore.' + n, tint=dark, dim=dim(1))
        for i in range(8): v = (i + .3) / 8; p = e + (a - e) * v; m.put(leaf(p, (-s * .08, -1, -.10), (0, 0, 1), u * (.68 - .14 * v), u * .068, .10), ACCENT, FUR, near='WingArm.' + n, tint=dark, dim=dim(1))
        for row, (L, up, cnt) in enumerate(((.44, .018, 13), (.27, .034, 14), (.15, .046, 15))):
            for i in range(cnt):
                v = (i + .5 * (row % 2)) / cnt; p = (t + (c - t) * v * 4 if v < .25 else c + (e - c) * (v - .25) * 2.5 if v < .65 else e + (a - e) * (v - .65) / .35); bn = 'WingHand.' if v < .25 else 'WingFore.' if v < .65 else 'WingArm.'; m.put(leaf(p + A(0, .02 * u * row, up * u), (s * (.45 - .6 * v), -1, .02), (0, 0, 1), u * L * g.uniform(.9, 1.1), u * .052, .10), HIDE, FUR, near=bn + n, tint=pale if row else dark, dim=.9)


def scutes(m, y0, y1, n, wide, z, peak, near=None, cols=(-1, 0, 1), slot=HIDE, kind=STONE):
    for i in range(n):
        y = y0 + (y1 - y0) * i / (n - 1.); w = np.interp(i / (n - 1.), *wide); zz = np.interp(y, *z)
        for c in cols: a = c * .62; m.put(plate((w * 1.55 * math.sin(a), y + .3 * w * (abs(c) % 2), zz - w * 1.55 * (1 - math.cos(a))), (math.sin(a), 0, math.cos(a)), (0, -1, .12), w * .98, abs(y1 - y0) / n * 1.55, w * .10, peak * w * (1 if c == 0 else .7), m.g), slot, kind, near=near)


def fine(freq, amp, big=7., bump=.008, seed=3):
    def f(V, F, N, jaw):
        if jaw: return V
        k = 1 / np.ptp(V[:, 1]); a, c, o, cen = B.worley(V, freq * k, seed); p = V * k; cord = np.clip(1 - np.abs(fbm(p, 16, 2, seed + 5)) * 5, 0, 1) ** 2; return V + N * ((-np.clip(1 - (c - a) * 4, 0, 1) ** 2 * amp + fbm(p, big, 2, seed) * bump - cord * bump * .55) / k)[:, None]
    return f


def under(limit=.45, kind=SCALES, belly='none', hide='none', wide=.6):
    def f(c, n, jaw):
        if jaw: return np.where(n[:, 2] > .55, MOUTH, BELLY), np.where(n[:, 2] > .55, SKIN, kind), np.where(n[:, 2] > .55, TINT['flesh'], TINT[belly])
        b = (-n[:, 2] > limit) & (np.abs(n[:, 0]) < wide + .2); return np.where(b, BELLY, HIDE), np.full(len(c), kind), np.where(b, TINT[belly], TINT[hide])
    return f


# ------------------------------------------------------------------ the creatures

def neon_jackal(m):
    m.tints = {HIDE: 15, CLAW: 8}; h = quad(m, 1.05, 1.02, .045, tail=(.062, .008), neck=(.185, .135)); cat(m, .080, 1.22, .165); g = m.g; b = m.b
    for i in range(9): y = b['Chest'][1] + .06 - i * .052; m.gems((g.uniform(-.012, .012), y, .605 + .012 * math.sin(i)), (g.uniform(-.25, .25), -.75, 1), .013 * g.uniform(.8, 1.2), (.075 - .004 * i) * g.uniform(.8, 1.25))
    for s, n in SIDES:
        for i in range(8): a = i * 2.4; m.gems((.082 * s + .010 * math.cos(a) * s, .30 + .052 * math.sin(a), .555 + .038 * math.cos(a * 1.3)), (.75 * s, -.55 + .25 * math.sin(a), .8), .0125 * g.uniform(.75, 1.25), g.uniform(.055, .095))
        m.stage = 1
        for i in range(13): a = i * 2.4; m.gems((.075 * s + .025 * math.cos(a) * s, .33 + .085 * math.sin(a), .575 + .055 * math.cos(a * 1.7)), (.70 * s, -.75 + .3 * math.sin(a), .95), .017 * g.uniform(.75, 1.3), g.uniform(.10, .17))
        for i in range(7): p = b['ForeLower.' + n] * (1 - i / 6.) + b['ForeFoot.' + n] * (i / 6.); m.gems(p + A(.024 * s, -.010, .012), (.8 * s, -.55, .8), .0125, g.uniform(.055, .095), near='ForeLower.' + n)
        for i in range(6): m.gems((.050 * s, .50 - .030 * i, .665 - .016 * i), (.55 * s, -.9, .75), .0115, g.uniform(.06, .10))
        m.stage = 0
    m.stage = 1
    for i in range(14): y = .50 - i * .062; m.gems((g.uniform(-.03, .03), y, np.interp(y, [-.4, -.1, .3, .4, .52], [.595, .600, .610, .640, .705])), (g.uniform(-.3, .3), -.7, 1), .017, g.uniform(.09, .15) * (1.2 - i * .072))
    m.burst((0, .425, .455), (0, .85, -.35), .014, .045, 7, 1., GLOW, near='Chest'); m.stage = 0
    return dict(want=9000, cover=FUR, sculpt=fine(60, .0008, 8, .010), slots=under(.6, FUR, 'coal', 'coal'), coat=(1500, .017, .5))


def frost_stalker(m):
    m.tints = {HIDE: 1, BELLY: 3, CLAW: 8, ACCENT: 8}; h = quad(m, 1.40, 1.42, .035, (.92, 1.02), (.092, .040), (.23, .19)); cat(m, .146, 1.0, .072, .6, .066, 1.30, 1.62, 9); g = m.g; b = m.b
    for s, n in SIDES:
        for i in range(17):      # the ice stands up from the shoulders and leans back
            v = i / 16.; a = i * 2.4; m.gems((.125 * s + .045 * math.cos(a) * s, .52 + .13 * math.sin(a) - .10 * v, .905 + .045 * math.cos(a * 1.6)), (.42 * s + .25 * math.cos(a) * s, -.95 - .25 * math.sin(a), .75 + .35 * math.cos(a)), .030 * g.uniform(.7, 1.25), g.uniform(.20, .46) * (1.1 - .35 * abs(v - .5)), jag=.06, tip=(2.2, 3.6), chips=0)
        for i in range(4):
            t = np.linspace(0, 1, 5)[:, None]; P = b['Head'] + A(.052 * s, .225, -.045 - .010 * i) + A(.9 * s, .10 - .16 * i, .10 - .09 * i) * .17 * t - A(0, 0, .03) * t * t; m.put(tube(P, .0016 * (1 - t[:, 0] * .8), 3), CRYSTAL, HORN, near='Head', tint='ivory')
        m.stage = 1
        for i in range(12): a = i * 2.4; m.gems((.120 * s + .05 * math.cos(a) * s, .60 + .16 * math.sin(a), .93 + .04 * math.cos(a)), (.6 * s, -.5 + .5 * math.sin(a), 1), .036, g.uniform(.30, .52), jag=.06, tip=(2.2, 3.6), chips=0)
        for i in range(6): p = b['ForeLower.' + n] * (1 - i / 5.) + b['ForeFoot.' + n] * (i / 5.); m.gems(p + A(.046 * s, 0, .02), (.9 * s, -.4, .8), .020, g.uniform(.09, .15), near='ForeLower.' + n)
        m.stage = 0
    for i in range(8): m.gems((g.uniform(-.02, .02), .34 - i * .105, .925 - .004 * i), (g.uniform(-.2, .2), -.8, 1), .016, g.uniform(.05, .10))
    U = under(.45, FUR, 'snow', 'frost')

    def tiger(c, n, jaw):
        sl, kd, tn = U(c, n, jaw)
        if jaw: return sl, kd, tn
        w = fbm(c, 3.2, 2, 5) * .55; leg = c[:, 2] < .52; head = c[:, 1] > .88; tail = c[:, 1] < -.72; s = np.where(leg, c[:, 2] * 15, np.where(head, np.abs(c[:, 0]) * 26 + c[:, 2] * 14, np.where(tail, c[:, 1] * 7.5, c[:, 1] * 9.5 + np.abs(c[:, 2] - .8) * 3))) + w * 2.2; band = np.abs(np.modf(np.abs(s))[0] - .5) < np.where(head, .13, .17) * (1.1 - np.clip(.62 - c[:, 2], 0, .3)); dark = band & (sl == HIDE) & ~(head & (c[:, 1] > 1.02)); return np.where(dark, ACCENT, sl), kd, np.where(dark, TINT['slate'], tn)
    def striped(c, n, jaw):
        """stripes run over the skull and cheeks too, and leave the muzzle pale"""
        sl, kd, tn = tiger(c, n, jaw); q = c - b['Head']; tn = np.array(tn); on = (q[:, 1] > -.12) & (q[:, 1] < .250) & (np.linalg.norm(q, axis=1) < .36); w = np.abs(np.arctan2(q[:, 0], q[:, 2] + .03)); face = np.clip(q[:, 1] / .25, 0, 1); band = np.sin(q[:, 1] * 62 - w * (3.2 + 5 * face) + 1.1 * np.sin(w * 5)) > .30 + .45 * face; band &= ~((q[:, 2] < -.035) & (q[:, 1] > .10)); tn[on & band & (np.asarray(kd) == FUR)] = 8; return sl, kd, tn
    return dict(want=13000, cover=FUR, sculpt=fine(60, .0006, 8, .008), slots=striped, coat=(1500, .013, .5))


def crystal_basilisk(m):
    m.tints = {HIDE: 7, BELLY: 7, CLAW: 8}; h = quad(m, 2.25, 1.95, .0, (1.14, .84), (.46, .035), (.185, .165), toes=4, low=.05); lizard(m, .145); g = m.g; b = m.b; zs = ([-1.75, -1.4, -1.0, -.6, -.35, 0, .3, .5, .68], [.30, .345, .46, .585, .605, .60, .625, .625, .615])
    scutes(m, .60, -1.70, 27, ([0, .3, .6, 1], [.085, .100, .070, .024]), zs, .42)
    for s, n in SIDES:
        for i in range(15): y = .56 - i * .15; w = np.interp(y, [-1.6, -.9, -.3, .1, .5], [.025, .075, .135, .14, .125]); m.gems((w * s, y, np.interp(y, *zs) - .012), (.40 * s, -.35, 1), .021 * np.interp(y, [-1.6, 0, .5], [.45, 1, 1.05]), np.interp(y, [-1.6, -.4, .1, .5], [.045, .10, .14, .16]) * g.uniform(.8, 1.25))
        for i in range(6): m.gems(b['ForeUpper.' + n] + A(.055 * s + .02 * s * math.cos(i * 2.4), -.02 + .055 * math.sin(i * 2.4), .10), (.7 * s, -.3, .8), .014, g.uniform(.045, .08))
        for i in range(5): m.gems(b['Head'] + A((.045 + .022 * i) * s, .02 - .035 * i, .100 - .012 * i), (.35 * s, -.75, .9), .016, g.uniform(.06, .11), near='Head')
        m.stage = 1
        for i in range(10): y = .52 - i * .12; m.gems((g.uniform(.03, .09) * s, y, np.interp(y, *zs)), (.30 * s, -.4, 1), .030, g.uniform(.17, .27))
        for i in range(8): p = b['ForeLower.' + n] * (1 - i / 7.) + b['ForeFoot.' + n] * (i / 7.); m.gems(p + A(.040 * s, 0, .02), (.85 * s, -.3, .8), .016, g.uniform(.07, .12), near='ForeLower.' + n)
        m.stage = 0
    return dict(want=11000, cover=SCALES, sculpt=fine(46, .0035, 7, .008), slots=under(.45, SCALES, 'dust', 'dust'))


def quartz_drake(m):
    m.tints = {HIDE: 15, BELLY: 6, CLAW: 12, MEMBRANE: 6}; h = quad(m, 1.32, 1.36, .045, (.92, 1.02), (.185, .012), (.190, .125), low=.0); dragon(m, .20); g = m.g; b = m.b
    zs = ([-3.8, -3.1, -2.2, -1.5, -.9, -.2, .5, 1.0, 1.25], [.93, .985, 1.10, 1.28, 1.475, 1.47, 1.465, 1.50, 1.60]); scutes(m, .95, -3.70, 30, ([0, .25, .6, 1], [.085, .095, .065, .018]), zs, .85)
    N = [b[n] for n in many(m, 'Neck')] + [b['Head']]
    for i in range(12):
        v = i / 11. * (len(N) - 1.01); j = int(v); p = N[j] * (1 - v + j) + N[j + 1] * (v - j); d = unit(N[j + 1] - N[j]); up = unit(A(0, -d[2], d[1])); m.gems(p + up * .125, up + A(g.uniform(-.2, .2), -.35, .1), .030, g.uniform(.13, .22), chips=0)
        m.put(plate(p - up * .118, -up + A(0, .1, 0), (0, -d[1], -d[2]), .15, .165, .016, .012, g), BELLY, MOLTEN if i % 2 else STONE)
    for s, n in SIDES:
        m.wing(s, tuple(b['WingArm.R'] + A(0, .02, .03)), tuple(b['WingFore.R']), tuple(b['WingHand.R']), [(4.30, 1.36, 1.66), (4.18, .42, 1.60), (3.52, -.38, 1.54)], (.20, -.62, 1.36), ['WingArm.' + n, 'WingFore.' + n, 'WingHand.' + n, 'WingFinger1.' + n, 'WingFinger2.' + n, 'WingFinger3.' + n, 'Chest'], (.098, .068, .048, .034), .17)
        for i in range(9): a = i * 2.4; m.gems(b['Scapula.' + n] + A((.12 + .05 * math.cos(a)) * s, .02 + .12 * math.sin(a), .02 + .06 * math.cos(a * 1.4)), (.6 * s, -.55, .85), .036 * g.uniform(.7, 1.2), g.uniform(.15, .30))
        m.stage = 1
        for i in range(12): a = i * 2.4; m.gems(b['Scapula.' + n] + A((.12 + .07 * math.cos(a)) * s, .05 + .2 * math.sin(a), .04), (.6 * s, -.5, 1), .050, g.uniform(.32, .55))
        for i in range(7): p = b['ForeLower.' + n] * (1 - i / 6.) + b['ForeFoot.' + n] * (i / 6.); m.gems(p + A(.075 * s, 0, .02), (.9 * s, -.45, .8), .030, g.uniform(.14, .24), near='ForeLower.' + n)
        m.stage = 0
    for i in range(18): y = .85 - i * .26; m.gems((0, y, np.interp(y, *zs) + .02), (g.uniform(-.12, .12), -.6, 1), .036 * (1.1 - i * .035), .24 * (1.1 - i * .045) * g.uniform(.8, 1.2), jag=.18)
    for i in range(16): a = i * 2.4; m.gems((0, -4.02 - .02 * (i % 3), .915), (math.cos(a), -.5 + .25 * (i % 4), math.sin(a)), .034, g.uniform(.17, .30), near='Tail9')
    for i in range(6): y = 1.05 - i * .27; m.put(plate((0, y, 1.19 - .235 * h * 1.02), (0, .1 if i else .8, -1), (0, -1, 0), .30, .30, .02, .02, g), BELLY, MOLTEN if i % 2 else STONE)
    return dict(want=12000, cover=SCALES, sculpt=fine(62, .0022, 8, .006), slots=under(.5, SCALES, 'lava', 'coal'))


def griffin(m, body, dark, pale, ice):
    m.tints = {HIDE: TINT[body], BELLY: TINT[pale], CLAW: 8, ACCENT: TINT[dark]}; h = quad(m, 1.12, 1.10, .035, (.90, 1.05), (.050, .016), (.235, .165), talon=True); eagle(m, .125); plume(m, dark, body if ice else dark, .45 if ice else .7); g = m.g; b = m.b
    e = b[many(m, 'Tail')[-1]]
    for i in range(9): u = (i - 4) / 4.; m.put(leaf(e + A(0, .06, 0), (u * .55, -1, -.12), (0, 0, 1), .34 - .05 * abs(u), .038), ACCENT, FUR, near=many(m, 'Tail')[-1], dim=.85)
    for s, n in SIDES:
        for i in range(9): a = i * 2.4; m.gems(b['Scapula.' + n] + A((.12 + .035 * math.cos(a)) * s, .10 + .075 * math.sin(a), .0 + .06 * math.cos(a * 1.6)), (.7 * s, -.2 + .3 * math.sin(a), .8), .022 * g.uniform(.7, 1.25), g.uniform(.08, .16))
        for i in range(5): m.gems(b['WingFore.' + n] + A((-.08 + .05 * i) * s, .035, .03), (.2 * s, .55, 1), .018, g.uniform(.06, .12), near='WingFore.' + n)
        for i in range(4): m.gems(b['Head'] + A((.03 + .016 * i) * s, -.02 - .03 * i, .135 - .010 * i), (.3 * s, -.8, .9), .014, g.uniform(.06, .11), near='Head')
        m.stage = 1
        for i in range(12): a = i * 2.4; m.gems(b['Scapula.' + n] + A((.12 + .05 * math.cos(a)) * s, .06 + .13 * math.sin(a), .05), (.6 * s, -.4, 1), .030, g.uniform(.18, .32))
        for i in range(6): m.gems(b['WingFore.' + n] + A((-.2 + .10 * i) * s, .03, .03), (.15 * s, .3, 1), .024, g.uniform(.12, .20), near='WingFore.' + n)
        m.stage = 0
    U = under(.5, FUR, pale, body)

    def two(c, n, jaw):
        sl, kd, tn = U(c, n, jaw); front = c[:, 1] > .38 + fbm(c, 6, 2, 3) * .12; tn = np.where(front & (sl == HIDE) & (c[:, 2] > .55), TINT[pale], tn); return sl, np.where((c[:, 2] < .38) & (c[:, 1] > .2), SCALES, kd), np.where((c[:, 2] < .38) & (c[:, 1] > .2), TINT['slate'] if ice else TINT['dust'], tn)
    return dict(want=9500, cover=FUR, sculpt=fine(60, .0006, 8, .006), slots=two, coat=(3400, .030, 2.4))


def sun_griffin(m): return griffin(m, 'tan', 'umber', 'cream', False)
def rime_griffin(m): return griffin(m, 'frost', 'slate', 'snow', True)


def kiln_crab(m):
    m.tints = {HIDE: 6, BELLY: 15, CLAW: 15}; g = m.g; b = m.b; S = m.soft; S.append(ball((0, -.005, .205), (.190, .165, .078))); S.append(ball((0, .125, .205), (.105, .070, .050)))
    V, F = ball((0, -.01, .222), (.212, .182, .104), 30, 18); m.put((V, F), GLOW, MOLTEN)
    for i in range(5):      # broken shell plates with fire between them
        el = 1.42 - i * .335; cnt = (1, 6, 10, 13, 15)[i]
        for j in range(cnt): a = (j + .5 * (i % 2)) * 2 * math.pi / cnt + g.uniform(-.05, .05); n = A(math.cos(a) * math.cos(el), math.sin(a) * math.cos(el), math.sin(el)); p = A(0, -.01, .222) + n * (.212, .182, .104); w = (.15, .115, .115, .100, .092)[i]; m.put(plate(p, n / A(.212, .182, .104), (n[0], n[1], -.55), w * g.uniform(.74, .86), w * g.uniform(.76, .90), .013, g.uniform(.012, .034) + (.022 if i > 2 else 0), g), HIDE, STONE)
    for i in range(9): a = i * 2.4; m.gems((.045 * math.cos(a) * (i > 0), -.02 + .045 * math.sin(a) * (i > 0), .322), (.6 * math.cos(a), .6 * math.sin(a), 1), .011, g.uniform(.030, .062), GLOW)
    for s, n in SIDES:
        P = A(.034 * s, .188, .232); m.put(cap((.030 * s, .165, .215), P + A(0, .012, .030), .011, .008, 8, 3), HIDE, CHITIN, near='Head'); m.eye(P + A(0, .014, .040), (.4 * s, 1, .15), .0135, pupil=(.35, 1.2))
        for i in range(3): m.put(claw((.016 * s + .016 * i * s, .190 - .006 * i, .196 - .006 * i), (-.1 * s, .5, -1), (0, -1, 0), .040, .0085, 6, .3), CLAW, HORN, near='Jaw')
        arm = [(.125 * s, .115, .195), (.232 * s, .150, .205), (.225 * s, .225, .150)]; m.put(cap(arm[0], arm[1], .031, .034, 10, 3), HIDE, STONE, near='Scapula.' + n, smooth=False); m.put(cap(arm[1], arm[2], .036, .042, 10, 3), HIDE, STONE, near='Scapula.' + n, smooth=False); m.put(ball((.212 * s, .268, .125), (.058, .066, .048), 12, 8), HIDE, STONE, near='Scapula.' + n, smooth=False); m.put(ball((.212 * s, .268, .125), (.0592, .060, .046), 12, 8), GLOW, CRACKED, near='Scapula.' + n)
        for (x, y, z), d, L, r, bd in (((.232, .315, .125), (-.05, 1, -.02), .115, .036, -.32), ((.176, .310, .118), (.10, 1, -.05), .098, .025, .30)):
            t = np.linspace(0, 1, 8)[:, None]; q = A(x * s, y, z) + unit(A(d[0] * s, d[1], d[2])) * L * t + A(-s * bd * L * .8, 0, 0) * t ** 2 * (1 if bd < 0 else -1) * -1; m.put(tube(q, r * (1 - t[:, 0] ** 1.5 * .93), 9, (1, .85)), CLAW, STONE, near='Scapula.' + n, tint='lava')
        for i in range(5): m.gems((.225 * s + .012 * i * s, .255 + .016 * i, .168 - .004 * i), (.4 * s, -.1, 1), .0075, g.uniform(.022, .042), GLOW, near='Scapula.' + n)
        for y, pre, ang in ((.085, 'Fore', .30), (.020, 'Fore', .02), (-.050, 'Hind', -.25), (-.115, 'Hind', -.60)):
            d = A(math.cos(ang) * s, math.sin(ang), 0); r0 = A(.135 * s, y, .195); k1 = r0 + d * .085 + A(0, 0, .055); k2 = k1 + d * .050 - A(0, 0, .105); ft = k2 + d * .012 - A(0, 0, k2[2])
            for p, q, ra, rb, bn in ((r0, k1, .020, .023, 'Upper.'), (k1, k2, .023, .016, 'Lower.')): m.put(cap(p, q, ra, rb, 8, 3, (1, 1.25)), HIDE, STONE, near=pre + bn + n, smooth=False)
            m.put(claw(k2, ft - k2, d, np.linalg.norm(ft - k2) * 1.0, .0155, 7, .06), CLAW, HORN, near=pre + 'Foot.' + n); m.put(ball(k1, .0245, 8, 6), GLOW, CRACKED, near=pre + 'Lower.' + n)
    return dict(want=3000, cover=STONE, slots=under(.3, STONE, 'coal', 'lava'), vox=.0045)


def glass_mite(m):
    m.tints = {ACCENT: 15}; g = m.g; S = m.soft; S.append(ball((0, -.018, .040), (.0125, .026, .0125))); S.append(ball((0, .014, .041), (.0095, .012, .0095))); S.append(ball((0, .034, .038), (.0088, .009, .0082)))
    for c, r, cnt, sz in (((0, -.018, .041), (.0125, .025, .012), 30, .0062), ((0, .013, .042), (.009, .011, .009), 13, .0050)):
        for i in range(cnt): z = 1 - 1.35 * (i + .5) / cnt; a = i * 2.4; q = math.sqrt(max(0, 1 - z * z)); n = A(q * math.cos(a), q * math.sin(a), z); m.gems(A(*c) + n * r * .82, n / r * .01 + A(0, -.25, 0), sz * g.uniform(.8, 1.15), sz * g.uniform(1.3, 2.1), GLOW if i % 5 == 0 else HIDE, near='Body', sides=5, chips=0, tip=(.8, 1.2))
    for s, n in SIDES:
        m.put(flat(*ball((.0062 * s, .0385, .0405), (.0052, .0060, .0062), 8, 5)), GLOW, GLASS, near='Body'); t = np.linspace(0, 1, 6)[:, None]; m.put(tube(A(.003 * s, .042, .044) + A(.010 * s, .020, .012) * t + A(0, .004, -.012) * t * t, .0009 * (1 - t[:, 0] * .7), 4), HIDE, CHITIN, near='Body')
        for i, (y, yy) in enumerate(((.022, .040), (.010, .008), (-.002, -.034))):
            a, k1, k2, f = A(.007 * s, y, .036), A(.021 * s, (y + yy) / 2, .046), A(.031 * s, yy * .95, .022), A(.036 * s, yy * 1.08, .0)
            for p, q, r0, r1 in ((a, k1, .0019, .0016), (k1, k2, .0017, .0011), (k2, f, .0011, .0004)): m.put(tube([p, q], [r0, r1], 5), ACCENT, CHITIN, near='Body')
        for d, L, w, y in (((.80 * s, -.62, .34), .056, .0105, .016), ((.62 * s, -.80, .22), .040, .0085, .008)): m.put(leaf((.004 * s, y, .050), d, (0, 0, 1), L, w, -.03, .05), MEMBRANE, WING, near='Wing.' + n)
    return dict(want=420, cover=CHITIN, vox=.0011, fill=0, soft=1, slots=lambda c, n, j: (np.full(len(c), ACCENT), np.full(len(c), CHITIN)))


def hollow_shade(m):
    m.tints = {HIDE: 15}; g = m.g; b = m.b; S = m.soft; C = A(0, 0, 1.30); S.append(ball(C, (.20, .17, .22)))

    def wisp(p, d, L, r, n=11, curl=2.6):
        d = unit(A(*d)); u, w, _ = frame(d); ph = g.uniform(0, 6.3); t = np.linspace(0, 1, n); P = A(*p) + d * L * t[:, None] + (np.cos(ph + t * curl * 2)[:, None] * u + np.sin(ph + t * curl * 2)[:, None] * w) * (L * .20 * t ** .7)[:, None]; return tube(P, r * np.clip(1 - t, .03, 1) ** .75 * (1 + .35 * np.sin(ph + t * 9)), 10)
    for i in range(34):
        z = 1 - 2 * (i + .5) / 34; a = i * 2.4; q = math.sqrt(1 - z * z); n = A(q * math.cos(a), q * math.sin(a), z)
        if n[1] > .72: continue
        S.append(wisp(C + n * (.15, .12, .17), n * (.9, .7, .8) + A(0, -.1, .55), g.uniform(.24, .46), g.uniform(.050, .078)))
    for i in range(1, 8):
        P = [b['Tendril%d.%d' % (i, j)] for j in range(1, 6)]; e = P[-1] * 1.5 - P[-2] * .5
        for k in range(2): off = g.normal(0, .022, (6, 3)); q, r = curve(np.array([C * .4 + P[0] * .6] + P[1:] + [e]) + off * np.array([.3, .6, 1, 1.4, 1.6, 1.8])[:, None], np.array([.085, .066, .052, .040, .026, .006]) * (1 if k == 0 else .72)); S.append(tube(q, r * (1 + .28 * np.sin(np.arange(len(r)) * 1.1 + i)), 10))
    e = C + A(0, .215, .02); m.eye(e, (0, 1, .05), .078, near='Core', pupil=(.0, .98)); m.put(ball(e + A(0, .070, .003), (.011, .012, .040), 10, 8), GLOW, LIGHT, near='Core'); m.ringlet(e + A(0, .050, .003), (0, 1, .05), .058, .0035, near='Core')
    for i in range(11):
        a = math.radians(-14 + 208 * i / 10.); d = A(math.cos(a), 0, math.sin(a)); p = C + A(0, -.06, .06) + d * .56; L = (.10 + .075 * math.sin(max(0, a)) ** 2) * (1.15 if i % 2 == 0 else .75)
        for k in (1, -1): m.gems(p, d * k, .024 * (1.2 if i % 2 == 0 else .8), L * (1 if k > 0 else .6), GLOW, near='Core', chips=0, tip=(2.4, 3.4))
    m.stage = 1
    for i in range(12): a = i * 2.4; m.gems(C + A(.17 * math.cos(a), -.10, .17 * math.sin(a)), (math.cos(a), -.7, math.sin(a) + .3), .026, g.uniform(.12, .24), near='Core')
    m.stage = 0
    return dict(want=9500, cover=SMOKE, vox=.014, fill=.6, soft=3, headbone='Core')


def dune_wyrm(m):
    m.tints = {HIDE: 4, BELLY: 7, CLAW: 12, CRYSTAL: 16}; g = m.g; S = m.soft; R = lambda y: np.interp(y, [-13.1, -12.2, -10.5, -7, -3, -.6, .30], [.04, .30, .58, .80, .90, .92, .84]); ys = np.linspace(.30, -13.05, 46); zc = lambda y: np.minimum(.88, R(y) + .04) if y < -6 else .90
    S.append(tube([(0, y, zc(y)) for y in ys], [R(y) * .95 for y in ys], 26))
    y = .20; i = 0
    while y > -12.7:
        r = R(y); st = max(.20, r * .52)
        for j in range(11):
            a = -2.15 + 4.3 * (j + .5 * (i % 2)) / 10.5
            if abs(a) > 2.25: continue
            n = A(math.sin(a), 0, math.cos(a)); m.put(plate(A(0, y, zc(y)) + n * r * .97, n + A(0, .10, 0), (0, -1, .10), r * .50 * g.uniform(.95, 1.05), st * 1.62, .035 * r, (.085 + .11 * max(0, math.cos(a)) ** 2) * r * g.uniform(.8, 1.2), g), HIDE, STONE)
            if (i + j) % 4 == 0 and abs(a) < 1.9: m.gems(A(0, y - st * .1, zc(y)) + n * r * .93 + A(0, 0, 0), n + A(g.uniform(-.2, .2), -.5, 0), .055 * r, g.uniform(.20, .34) * r, GLOW if (i + j) % 8 == 0 else CRYSTAL)
        y -= st; i += 1
    C = A(0, .42, .90); t = np.linspace(0, 1, 9); V, F = tube([C + A(0, .10 - 1.3 * k, 0) for k in t], .82 - .50 * t ** .8, 26, ends=False); m.put((V, F[:, ::-1]), MOUTH, SKIN, near='Head', tint='flesh', dim=np.repeat(1 - t * .75, 26)); m.put(ball(C - A(0, 1.15, 0), (.36, .05, .36), 14, 8), MOUTH, WETBLACK, near='Head')
    for k, (yy, rr, cnt, L) in enumerate(((.10, .78, 17, .34), (-.16, .66, 15, .26), (-.44, .55, 13, .20), (-.72, .46, 11, .15))):
        for j in range(cnt): a = (j + .5 * (k % 2)) * 2 * math.pi / cnt; n = A(math.cos(a), 0, math.sin(a)); m.put(claw(C + n * rr + A(0, yy, 0), -n * .85 + A(0, .62, 0), n, L * g.uniform(.8, 1.2), .050 - .008 * k, 7, .30), CLAW, HORN, near='Head', tint='ivory')
    for i in range(1, 6):
        p = m.b['Maw%d' % i]; n = unit(p - A(0, p[1], .88)); P, r = curve([p - A(0, .25, 0) + n * .02, p + n * .16 + A(0, .22, 0), p + n * .14 + A(0, .58, 0), p - n * .10 + A(0, .86, 0)], [.26, .235, .155, .012]); m.put(tube(P, r, 12, (1.05, .62), n), HIDE, STONE, near='Maw%d' % i)
        for j in range(4): q = P[3 + j * 3]; m.put(plate(q + n * r[3 + j * 3] * .56, n + A(0, .1, 0), (0, -1, 0), r[3 + j * 3] * 1.7, .30, .03, .07, g), HIDE, STONE, near='Maw%d' % i)
        x = np.cross(n, A(0, 1, 0))
        for j in range(5):
            for s in (-1, 1): q = P[4 + j * 2]; m.put(claw(q + x * s * r[4 + j * 2] * .85, -n + A(0, .35, 0), n, .17 - .015 * j, .030, 6, .2), CLAW, HORN, near='Maw%d' % i, tint='ivory')
    return dict(want=5000, cover=SCALES, vox=.075, sculpt=fine(120, .0006, 20, .001), slots=lambda c, n, j: (np.where(-n[:, 2] > .55, BELLY, HIDE), np.full(len(c), SCALES), np.where(-n[:, 2] > .55, TINT['dust'], TINT['umber'])), headbone='Head')


# ------------------------------------------------------------------ those that walk like people

def man(m, w=1., arm=1., leg=1., ribs=True, hand=1., feet=True, claws=.05):
    b = m.b; S = m.soft; H = b['Hips']; C = b['Chest']; u = (C[2] - H[2]) / .39
    S.append(tube(*curve([H - A(0, 0, .10 * u), H, b['Spine'], C * .5 + b['Spine'] * .5, C + A(0, 0, .02 * u), C + A(0, .01 * u, .17 * u), b['Neck'] + A(0, 0, -.02 * u)], np.array([.09, .128, .105, .130, .165, .135, .060]) * u * w), 24, (1.08, .74))); S.append(tube(*curve([b['Neck'] - A(0, .02 * u, .05 * u), b['Neck'], b['Head'] + A(0, 0, .02 * u)], np.array([.068, .056, .052]) * u * w ** .5), 14))
    for s, n in SIDES:
        a, e, c = b['UpperArm.' + n], b['Forearm.' + n], b['Hand.' + n]; S.append(ball(a + A(-.02 * s, 0, .0) * u, np.array([.070, .066, .074]) * u * w)); S.append(cap(A(.06 * s * u * w, -.01 * u, C[2] + .16 * u), a, .050 * u * w, .052 * u * w)); S.append(cap(a, e, .050 * u * arm, .036 * u * arm)); S.append(ball(a * .55 + e * .45 + A(0, .012 * u, 0), np.array([.046, .050, .105]) * u * arm)); S.append(ball(e * .72 + c * .28, np.array([.043, .046, .095]) * u * arm)); S.append(cap(e, c, .038 * u * arm, .025 * u * arm))
        q = u * hand; S.append(ball(c - A(0, -.004, .045) * q, np.array([.024, .046, .055]) * q))
        for i in range(4): y = (.030 - .020 * i) * q; p0 = c + A(0, y, -.085 * q); p1 = p0 + A(-.006 * s, .006 + .004 * (1.5 - i), -.050) * q; p2 = p1 + A(-.016 * s, .012, -.036) * q; S.append(cap(p0, p1, .0115 * q, .0100 * q, 8, 3)); S.append(cap(p1, p2, .0100 * q, .0085 * q, 8, 3)); claws and m.put(claw(p2, p2 - p1 + A(-.004 * s, .004, -.004) * q, (s, 0, 0), claws * u * hand, .0092 * q, 7, -.2), CLAW, HORN, near='Hand.' + n)
        p0 = c + A(-.004 * s, .040, -.035) * q; p1 = p0 + A(-.006 * s, .030, -.045) * q; S.append(cap(p0, p1, .014 * q, .011 * q, 8, 3)); claws and m.put(claw(p1, p1 - p0, (s, 0, 0), claws * .9 * u * hand, .0095 * q, 7, -.2), CLAW, HORN, near='Hand.' + n)
        if not feet: continue
        a, e, c = b['Thigh.' + n], b['Shin.' + n], b['Foot.' + n]; S.append(ball(a + A(.01 * s, -.02, -.02) * u, np.array([.085, .088, .105]) * u * w)); S.append(cap(a - A(0, 0, .02 * u), e, .082 * u * leg, .048 * u * leg)); S.append(ball(e * .70 + c * .30 - A(0, .016 * u, 0), np.array([.047, .056, .115]) * u * leg)); S.append(cap(e, c + A(0, 0, .02 * u), .046 * u * leg, .029 * u * leg)); S.append(cap(c + A(0, -.03 * u, -c[2] + .034 * u), c + A(.008 * s * u, .12 * u, -c[2] + .026 * u), .036 * u, .032 * u, 14, 4, (1.15, .8)))
        for i in range(4): x = (.030 - .021 * i) * s * u; p0 = c + A(x, .135 * u, -c[2] + .020 * u); S.append(cap(p0, p0 + A(0, .030 * u, -.004 * u), .0150 * u, .0120 * u, 8, 3)); claws and m.put(claw(p0 + A(0, .038 * u, 0), (0, 1, .1), (0, 0, 1), claws * .8 * u, .0100 * u, 6), CLAW, HORN, near='Foot.' + n)
    return u


def skull(m, u, k=1., jaw=.0, horns=None, eye=.0150):
    """a gaunt face: sockets, cheekbones, open mouth with teeth"""
    C = m.b['Head']; H = lambda x, y, z: C + A(x, y, z) * u * k; S = m.soft; S.append(ball(H(0, -.005, .135), np.array([.078, .098, .092]) * u * k)); S.append(cap(H(0, .045, .085), H(0, .072, .040), .058 * u * k, .040 * u * k, 16, 4, (1, .9))); S.append(cap(H(0, .092, .118), H(0, .108, .078), .013 * u * k, .017 * u * k)); S.append(cap(H(0, .020, .030 - jaw), H(0, .080, .012 - jaw), .050 * u * k, .030 * u * k, 14, 4, (1, .62)))
    for s in (-1, 1):
        S.append(cap(H(.052 * s, .070, .094), H(.074 * s, .020, .086), .0165 * u * k, .017 * u * k)); S.append(cap(H(.014 * s, .094, .142), H(.066 * s, .066, .150), .0135 * u * k, .015 * u * k)); m.eye(H(.034 * s, .076, .122), (.25 * s, 1, -.05), eye * u * k, near='Head', pupil=(.0, 1.25)); teeth(m, [H((.008 + .012 * i) * s, .104 - .005 * i * i, .052) for i in range(3)], (0, .1, -1), .024 * u * k, .0052 * u * k); teeth(m, [H((.007 + .011 * i) * s, .100 - .005 * i * i, .020 - jaw) for i in range(3)], (0, .1, 1), .020 * u * k, .0048 * u * k)
        if horns: P, R = curve([H(x * s, y, z) for x, y, z in horns], np.linspace(.026, .003, len(horns)) * u * k); m.put(tube(P, R * (1 + .10 * np.sin(np.arange(len(R)) * 2.2)), 10), CLAW, HORN, near='Head')


def SnowHollow(m):
    m.person = True; c = {HIDE: 299, BELLY: 299, CRYSTAL: 302, GLOW: 301, CLAW: 302, ACCENT: 300, MEMBRANE: 299, MOUTH: 300}; m.cell = {k: m.r['uv'][m.r['slot'] == v][0] for k, v in c.items()}; m.tints = {HIDE: 13, BELLY: 13, CLAW: 1, ACCENT: 8}; g = m.g; b = m.b
    u = man(m, .88, .82, .80, hand=1.35, claws=.115); skull(m, u, 1.10, .030, [(.045, .03, .20), (.095, .0, .275), (.150, -.07, .300), (.170, -.14, .260), (.150, -.165, .205)], .0165); C = b['Chest']
    m.burst(C + A(0, .118, .02) * u, (0, 1, .1), .016 * u, .050 * u, 9, 1.1, GLOW, near='Chest')
    P = np.array([(math.cos(a) * .118 * u, math.sin(a) * .094 * u, b['Hips'][2] + .035 * u) for a in np.linspace(0, 2 * math.pi, 25)]); m.put(tube(P, .017 * u, 8, (1, 1.5)), ACCENT, SKIN, near='Hips', tint='slate')
    for i in range(7): z = C[2] + (.13 - .05 * i) * u; m.gems((0, -.105 * u, z), (g.uniform(-.2, .2), -1, .75), .017 * u, g.uniform(.09, .17) * u, near='Chest' if i < 5 else 'Spine')
    for s, n in SIDES:
        for i in range(12): a = i * 2.4; m.gems(b['UpperArm.' + n] + A((-.035 + .035 * math.cos(a)) * s, -.02 + .035 * math.sin(a), .040) * u, ((.35 + .4 * math.cos(a)) * s, -.45 + .4 * math.sin(a), 1), .017 * u * g.uniform(.7, 1.2), g.uniform(.08, .20) * u, near='UpperArm.' + n if i % 2 else 'Chest', tip=(2.2, 3.4), chips=0)
        for i in range(7): p = b['Forearm.' + n] * (1 - i / 7.) + b['Hand.' + n] * (i / 7.); m.gems(p + A(.022 * s, -.022, 0) * u, (.5 * s, -.9, .55), .011 * u, g.uniform(.05, .12) * u, near='Forearm.' + n); m.gems(p + A(0, .004, -.02) * u, (.15 * s, -.1, -1), .0065 * u, g.uniform(.05, .11) * u, near='Forearm.' + n, tip=(3, 5), chips=0)
        for i in range(9): v = (i + .5) / 9. * math.pi - math.pi / 2; d = A(math.cos(v) * s, math.sin(v), 0); m.put(leaf(b['Hips'] + d * (.112, .088, 0) * u + A(0, 0, .035) * u, d * .16 + A(0, 0, -1), d, (.30 + .10 * g.random()) * u, .046 * u, .02, .10), ACCENT, SKIN, near='Hips', tint='slate', dim=.9)

    def bony(V, F, N, jaw):
        z = (V[:, 2] - C[2]) / u; rib = np.sin((z + np.abs(V[:, 0]) / u * .35) * 118) * np.clip(1 - (np.abs(z - .01) / .15) ** 4, 0, 1) * (np.abs(V[:, 0]) < .19 * u) * np.clip(np.abs(N[:, 1]) * .6 + np.abs(N[:, 0]) * .8, 0, 1); p = V / u; cord = np.clip(1 - np.abs(fbm(p * (1, 1, .35), 26, 2, 5)) * 4, 0, 1) ** 2; belly = np.clip(1 - ((z + .20) / .10) ** 2, 0, 1) * (N[:, 1] > 0); return V + N * ((rib * .0070 - cord * .0048 - belly * .022 + fbm(p, 9, 2, 3) * .008) * u)[:, None]
    return dict(want=9500, cover=SKIN, sculpt=bony, vox=.0125, fill=.7, soft=2)


def WraithQueen(m):
    m.person = True; c = {HIDE: 282, BELLY: 281, CRYSTAL: 282, GLOW: 284, CLAW: 282, ACCENT: 281, MEMBRANE: 282, MOUTH: 280}; m.cell = {k: m.r['uv'][m.r['slot'] == v][0] for k, v in c.items()}; m.tints = {HIDE: 14, BELLY: 14, CRYSTAL: 14, CLAW: 14, ACCENT: 14}; g = m.g; b = m.b; S = m.soft; C = b['Chest']; Hp = b['Hips']
    u = man(m, .90, .74, .8, hand=.95, feet=False, claws=.055); H = b['Head']; S.append(ball(H + A(0, .005, .115) * u, np.array([.066, .080, .100]) * u)); S.append(cap(H + A(0, .062, .125) * u, H + A(0, .070, .030) * u, .036 * u, .018 * u)); S.append(ball(C + A(.062, .075, .045) * u, np.array([.060, .050, .062]) * u)); S.append(ball(C + A(-.062, .075, .045) * u, np.array([.060, .050, .062]) * u))
    for s in (-1, 1): m.put(ball(H + A(.027 * s, .078, .112) * u, np.array([.015, .006, .0055]) * u, 10, 6), GLOW, LIGHT, near='Head')

    def pane(a, bb, w, nrm, t=.010, mid=.42, near=None, kind=GROWN, edge=.92):
        """a long cut pane of crystal: six edges, a ridge down the middle"""
        a, bb = np.array(a, float), np.array(bb, float); d = bb - a; n = unit(np.array(nrm, float) - d * (np.array(nrm) @ d) / (d @ d)); x = unit(np.cross(d, n)); P = [a - x * w * .30, a + x * w * .30, a + d * mid + x * w * .5, a + d * .90 + x * w * .34, bb, a + d * .88 - x * w * .38, a + d * mid - x * w * .5]; R = [a + d * .03 + n * t, a + d * mid + n * t * 2.6 + x * w * .05, a + d * .88 + n * t * 1.2]; V = np.array(P + R + [p - n * t for p in P]); F = [(0, 1, 7), (1, 2, 8), (1, 8, 7), (2, 3, 9), (2, 9, 8), (3, 4, 9), (4, 5, 9), (5, 6, 8), (5, 8, 9), (6, 0, 7), (6, 7, 8)] + [(10, 10 + i + 1, 10 + i) for i in range(1, 6)] + [(i, 10 + i, 10 + (i + 1) % 7) for i in range(7)] + [(i, 10 + (i + 1) % 7, (i + 1) % 7) for i in range(7)]; V, F = flat(V, np.array(F)); m.put((V, F), CRYSTAL, kind, a, edge=edge, near=near)
    for ring, (z0, z1, r0, r1, cnt, w) in enumerate(((1.26, .015, .13, .70, 14, .34), (1.32, .28, .15, .54, 12, .29), (1.38, .62, .155, .37, 10, .235), (1.50, 1.12, .120, .215, 9, .135))):
        for j in range(cnt): a = (j + .5 * (ring % 2)) * 2 * math.pi / cnt + g.uniform(-.06, .06); n = A(math.cos(a), math.sin(a), 0); k = 1 + .10 * g.random(); back = 1 + .45 * max(0, -n[1]) * (ring == 0); s = 'R' if n[0] > 0 else 'L'; pane(n * r0 * (1, .8, 1) + A(0, 0, z0), n * r1 * k * (1, back, 1) + A(0, 0, z1 * g.uniform(.8, 1.3)), w * g.uniform(.85, 1.1), n + A(0, 0, .3), near='Hips' if ring or abs(n[0]) < .4 else 'Thigh.' + s)
    for s, n in SIDES:
        a = b['UpperArm.' + n]
        for i in range(8):      # the blade collar: one ring of long shards behind the neck, from shoulder to shoulder
            v = (i + .5 * (n == 'R')) / 7.5; an = v * 1.75; k = 1 + .22 * math.sin(i * 2.9 + (n == 'R')); d = unit(A(math.sin(an) * 1.05 * s, -.62 * math.cos(an) - .12, .95 - .38 * v)); q = C + A((.030 + .150 * v) * s, -.080 + .035 * v, .205 - .060 * v) * u; m.gems(q, d, .034 * u * g.uniform(.8, 1.2), (.40 + .10 * math.sin(v * 3.1)) * k * u, near='Chest', tip=(2.6, 4.2), chips=0, sides=4, jag=.05)
        for i in range(5): v = i / 4.; pane(a * (1 - v) + b['Forearm.' + n] * v + A(.02 * s, -.02, .02) * u, a * (1 - v) + b['Forearm.' + n] * v + A(.10 * s, -.17, -.26) * u, .10 * u, A(s, -.2, .1), near='UpperArm.' + n)
        for i in range(4): v = i / 3.; p = b['Forearm.' + n] * (1 - v) + b['Hand.' + n] * v; pane(p + A(.02 * s, -.02, .0) * u, p + A((.09 + .10 * v) * s, -.16, -.36 - .20 * v + .05 * (i % 2)) * u, .150 * u, A(s, -.3, .1), near='Forearm.' + n)
    for i in range(11): v = (i - 5) / 5.; p = H + A(.066 * math.sin(v * 1.5), .062 * math.cos(v * 1.5), .165) * u; m.gems(p, (v * .42, .10, 1), .0125 * u, (.30 - .15 * abs(v) + (.05 if i % 2 else 0)) * u, near='Head', tip=(3, 5), chips=0, sides=5)
    m.gems(H + A(0, .070, .175) * u, (0, .12, 1), .018 * u, .40 * u, GLOW, near='Head', tip=(3, 5), chips=0); m.burst(C + A(0, .115, .10) * u, (0, 1, .15), .014 * u, .040 * u, 7, 1., GLOW, near='Chest')
    return dict(want=760, cover=GROWN, vox=.0125, fill=.7, soft=3, facet=True)


def MirageDjinn(m):
    m.person = True; c = {HIDE: 288, BELLY: 296, CRYSTAL: 287, GLOW: 287, CLAW: 289, ACCENT: 286, MEMBRANE: 288, MOUTH: 285}; m.cell = {k: m.r['uv'][m.r['slot'] == v][0] for k, v in c.items()}; m.tints = {HIDE: 4, BELLY: 3, CLAW: 7}; g = m.g; b = m.b; C = b['Chest']; Hp = b['Hips']; S = m.soft
    u = man(m, 1.62, 1.75, 1., hand=1.55, feet=False, claws=.045); skull(m, u, 1.12, .0, [(.055, .02, .19), (.135, .0, .215), (.190, -.01, .275), (.185, -.005, .355), (.150, .005, .400)], .0140)
    for s, n in SIDES:
        S.append(ball(C + A(.085 * s, .095, .055) * u, np.array([.095, .050, .070]) * u))
        for i in range(3): S.append(ball(C + A(.040 * s, .108 - .012 * i, -.075 - .068 * i) * u, np.array([.040, .028, .036]) * u))
        for i in range(12): v = i / 11.; p = b['Forearm.' + n] * (1 - v) + b['Hand.' + n] * v; a = i * 1.9; m.gems(p + A(math.cos(a) * .055, math.sin(a) * .055, 0) * u, (math.cos(a) * .8 + .3 * s, math.sin(a) * .8, .75), .020 * u * g.uniform(.7, 1.2), g.uniform(.08, .17) * u, GLOW if i % 3 == 0 else CRYSTAL, near='Forearm.' + n, jag=.2)
        for i in range(7): a = i * .9 - 1.4; m.put(plate(b['UpperArm.' + n] + A(.055 * s * math.cos(a * .5), .06 * math.sin(a), .055 * math.cos(a)) * u, (s * .7, math.sin(a), math.cos(a) + .3), (s, 0, -.8), .13 * u, .15 * u, .014 * u, .028 * u, g), HIDE, STONE, near='UpperArm.' + n)
        for i in range(5): m.put(plate(b['Forearm.' + n] + A(.05 * s, .02 * (i - 2), .02 - .035 * i) * u, (s, .3 * (i - 2) * .5, .2), (0, 0, 1), .10 * u, .12 * u, .012 * u, .024 * u, g), HIDE, STONE, near='Forearm.' + n)
    top = Hp[2] + .06 * u
    for k in range(7):      # a whirl of sand in place of legs
        t = np.linspace(0, 1, 26); a = k * 2 * math.pi / 7 + t * 5.6; r = np.interp(t, [0, .25, .6, .85, 1], [.115, .150, .085, .10, .19]) * u; P = np.stack([np.cos(a) * r, np.sin(a) * r * .9, top + (.17 - top) * t], 1); S.append(tube(P, np.interp(t, [0, .3, .8, 1], [.070, .062, .040, .012]) * u, 10, (1, 1.35)))
    for k in range(5): t = np.linspace(0, 1, 22); a = k * 1.3 + t * 3.4; r = np.interp(t, [0, 1], [.21, .30]) * u; z = np.interp(t, [0, 1], [.10 + .55 * k / 5, .30 + .55 * k / 5]) * u + top - .05 * u; m.put(tube(np.stack([np.cos(a) * r, np.sin(a) * r * .8, z], 1), np.sin(np.linspace(.08, 1, 22) * math.pi) * .016 * u, 6, (1, 2.2)), HIDE, SKIN, near='Spine' if k > 1 else 'Hips', tint='sand')

    def rock(V, F, N, jaw):
        p = V / u; up = V[:, 2] > top - .02 * u; a, c2, o, cen = B.worley(p, 9.5, 4); f = fbm(p * (1, 1, .5), 30, 3, 6); return V + N * (np.where(up, -np.clip(1 - (c2 - a) * 5, 0, 1) ** 2 * .013 + (o - .5) * .010, f * .010) * u)[:, None]
    return dict(want=12500, cover=STONE, sculpt=rock, vox=.0165, fill=.6, soft=2, slots=lambda c2, n, j: (np.where(c2[:, 2] > top - .02 * u, HIDE, BELLY), np.where(c2[:, 2] > top - .02 * u, STONE, SKIN), np.where(c2[:, 2] > top - .02 * u, TINT['sand'], TINT['sand'])))


def boulder(c, r, g, cuts=17, tilt=.25):
    """a broken rock: a ball cut flat from many sides"""
    b = bmesh.new(); bmesh.ops.create_cube(b, size=2.3); off = g.uniform(0, 6.3)
    for i in range(cuts):
        z = 1 - 2 * (i + .5) / cuts; a = i * 2.4 + off; q = math.sqrt(1 - z * z); n = unit(A(q * math.cos(a), q * math.sin(a), z) + g.normal(0, .16, 3)); d = g.uniform(.74, 1.0); res = bmesh.ops.bisect_plane(b, geom=b.verts[:] + b.edges[:] + b.faces[:], plane_co=(n * d).tolist(), plane_no=n.tolist(), clear_outer=True); ed = [e for e in res['geom_cut'] if isinstance(e, bmesh.types.BMEdge)]
        if len(ed) > 2: bmesh.ops.contextual_create(b, geom=ed)
    ax = g.normal(0, tilt, 3); K = np.array([[0, -ax[2], ax[1]], [ax[2], 0, -ax[0]], [-ax[1], ax[0], 0]]); R = np.eye(3) + K + K @ K / 2; R, _ = np.linalg.qr(R); R = R * np.sign(np.diag(R)); V = []; F = []
    for f in b.faces: Q = [v.co for v in f.verts]; o = len(V); V += [tuple(v) for v in Q]; F += [(o, o + i, o + i + 1) for i in range(1, len(Q) - 1)]
    b.free(); return (np.array(V) * np.array(r, float)) @ R.T + A(*c), np.array(F)


def board(c, n, up, w, h, t, bevel=.18):
    """a bent-edged steel plate"""
    n = unit(A(*n)); up = unit(A(*up) - n * (A(*up) @ n)); x = np.cross(up, n); c = A(*c); k = bevel; O = [(-1, -1 + k), (-1 + k, -1), (1 - k, -1), (1, -1 + k), (1, 1 - k), (1 - k, 1), (-1 + k, 1), (-1, 1 - k)]; V = [c + x * a * w / 2 + up * b * h / 2 - n * t * (.9 + 1.6 * abs(a)) for a, b in O] + [c + x * a * w * .43 + up * b * h * .43 + n * t * (1 - .7 * abs(a)) for a, b in O] + [c + n * t * 1.05]; F = [f for i in range(8) for f in ((i, (i + 1) % 8, 8 + (i + 1) % 8), (i, 8 + (i + 1) % 8, 8 + i), (8 + i, 8 + (i + 1) % 8, 16))]; V = np.array(V); F = np.array(F); e = np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]]); o = (e @ n) + (e * (V[F].mean(1) - c)).sum(1) < 0; F[o] = F[o][:, ::-1]; return flat(V, F)


def golem(m, cells, tint, core, big=1.27):
    m.person = True; far = B.read(os.path.join(RAW, 'MirageDjinn.raw')); m.cell = {k: (m.r if v < 1000 else far)['uv'][(m.r if v < 1000 else far)['slot'] == v % 1000][0] for k, v in cells.items()}; m.tints = {HIDE: TINT[tint], ACCENT: 9, BELLY: 15, CLAW: TINT[tint]}; g = m.g; b = m.b; S = m.soft; C = b['Chest']; Hp = b['Hips']; Hd = b['Head']; U = b['UpperArm.R'][0]
    rock = lambda c, r, near, tn=None: m.put(boulder(np.array([c[0] * (1.42 if near == 'Chest' else 1.22 if near in ('Spine', 'Hips') else 1), c[1], c[2]]), np.array(r) * U * (1.12 if near == 'Head' else big * (1.12 if near == 'Chest' else 1)), g), HIDE, STONE, near=near, tint=tn)
    S.append(tube(*curve([Hp - A(0, 0, .12 * U), b['Spine'], C, C + A(0, 0, .34 * U)], np.array([.24, .27, .40, .22]) * U), 20, (1.1, .75))); S.append(cap(C + A(0, .05, .25) * U, Hd + A(0, 0, .05 * U), .16 * U, .12 * U))
    rock(Hd + A(0, .03, .13) * U, (.155, .165, .185), 'Head'); rock(Hd + A(0, .135, .205) * U, (.150, .070, .055), 'Head'); rock(Hd + A(0, .125, .035) * U, (.115, .090, .075), 'Head'); rock(Hd + A(0, .175, .115) * U, (.040, .040, .055), 'Head')
    for s in (-1, 1): m.put(ball(Hd + A(.068 * s, .165, .138) * U, np.array([.034, .022, .017]) * U, 10, 6), GLOW, LIGHT, near='Head'); rock(Hd + A(.115 * s, .085, .085) * U, (.062, .085, .085), 'Head')
    rock(C + A(0, -.27, .10) * U, (.30, .20, .34), 'Chest'); rock(C + A(0, -.05, -.02) * U, (.36, .24, .30), 'Chest'); rock(Hp + A(0, 0, -.02) * U, (.34, .24, .17), 'Hips'); rock(Hp + A(0, .13, -.12) * U, (.17, .12, .16), 'Hips')
    for s, n in SIDES:
        rock(C + A(.235 * s, .215, .175) * U, (.255, .165, .200), 'Chest'); rock(C + A(.30 * s, -.18, .20) * U, (.26, .20, .28), 'Chest'); rock(C + A(.27 * s, .02, .40) * U, (.24, .18, .15), 'Chest'); rock(C + A(.40 * s, .03, -.10) * U, (.17, .22, .23), 'Chest')
        for i in range(3): rock((C * (1 - (i + .6) / 3.2) + Hp * ((i + .6) / 3.2)) + A(.115 * s, .205 - .012 * i, -.05) * U, (.120, .095, .115), 'Spine'); rock((C * (1 - (i + .6) / 3.2) + Hp * ((i + .6) / 3.2)) + A(.285 * s, .02, -.08) * U, (.13, .19, .14), 'Spine')
        a, e, h = b['UpperArm.' + n], b['Forearm.' + n], b['Hand.' + n]; N = 'UpperArm.' + n; S.append(cap(a, e, .15 * U, .12 * U)); S.append(cap(e, h, .13 * U, .10 * U)); rock(a + A(.05 * s, 0, .07) * U, (.265, .275, .235), N); rock(a + A(.15 * s, .13, -.08) * U, (.16, .16, .18), N); rock(a + A(.10 * s, -.16, -.06) * U, (.17, .15, .20), N)
        for i in range(3): q = i * 2.1; rock(a * .42 + e * .58 + A(.10 * math.cos(q), .11 * math.sin(q), .03 * (i - 1)) * U, (.115, .125, .215), N)
        N = 'Forearm.' + n; rock(e + A(0, -.09, 0) * U, (.13, .12, .13), N)
        for i in range(5): q = i * 1.257; rock(e * .52 + h * .48 + A(.125 * math.cos(q), .135 * math.sin(q), .05 * math.sin(i * 2.1)) * U, (.105, .115, .290), N)
        N = 'Hand.' + n; rock(h + A(0, .01, -.13) * U, (.120, .175, .145), N)
        for i in range(4): y = .125 - .083 * i; rock(h + A(.030 * s, y, -.265) * U, (.066, .046, .080), N); rock(h + A(-.040 * s, y, -.310) * U, (.066, .044, .058), N)
        rock(h + A(-.055 * s, .155, -.17) * U, (.055, .060, .095), N)
        a, e, h = b['Thigh.' + n], b['Shin.' + n], b['Foot.' + n]; N = 'Thigh.' + n; S.append(cap(a, e, .17 * U, .12 * U)); S.append(cap(e, h, .13 * U, .11 * U)); f = a * .5 + e * .5
        for i in range(4): q = i * 1.571 + .5; rock(f + A(.105 * math.cos(q) + .02 * s, .125 * math.sin(q), .05 + .04 * math.cos(i * 2.)) * U, (.125, .135, .300), N)
        N = 'Shin.' + n; rock(e + A(0, .085, .01) * U, (.125, .105, .125), N); f = e * .52 + h * .48
        for i in range(4): q = i * 1.571 + .8; rock(f + A(.105 * math.cos(q), .110 * math.sin(q) - .02, .03 * math.cos(i * 2.3)) * U, (.120, .125, .285), N)
        N = 'Foot.' + n; z = -h[2] + .085 * U; rock(h + A(0, .03 * U, z), (.170, .220, .100), N)
        for i in range(3): rock(h + A((i - 1) * .105 * U, .235 * U, z - .012 * U), (.066, .105, .078), N)
    q = C + A(0, .245, .085) * U; m.burst(q, (0, 1, .15), .036 * U, .115 * U, 9, 1.1, GLOW, near='Chest'); return dict(want=2600, cover=CRACKED, vox=.022 * U, fill=.4, soft=2, slots=lambda c, n, j: (np.full(len(c), GLOW if core else BELLY), np.full(len(c), CRACKED if core else STONE))), U


def shoulders(m, U, h, count, slot=CRYSTAL, spike=(1.4, 2.4), lift=.18):
    g = m.g
    for s, n in SIDES:
        for i in range(count): a = i * 2.4; m.gems(m.b['UpperArm.' + n] + A((.02 + .13 * math.cos(a)) * s, -.04 + .12 * math.sin(a), lift) * U, ((.25 + .55 * math.cos(a)) * s, -.25 + .5 * math.sin(a), 1), .062 * U * g.uniform(.65, 1.25), h * U * g.uniform(.45, 1.) * (1.1 - .035 * i), slot if i % 3 else GLOW, near='UpperArm.' + n, tip=spike, jag=.10)


def GlacierTitan(m):
    kw, U = golem(m, {HIDE: 300, BELLY: 305, CRYSTAL: 299, GLOW: 301, CLAW: 302, ACCENT: 300, MOUTH: 305}, 'granite', True); g = m.g; b = m.b; Hd = b['Head']; shoulders(m, U, .62, 15); m.tints[CRYSTAL] = 0
    for i in range(13): v = (i - 6) / 6.; m.gems(Hd + A(.125 * math.sin(v * 1.6), -.02 + .07 * math.cos(v * 1.6), .235) * U, (v * .62, -.25 + .15 * (i % 2), 1), .040 * U, (.40 - .20 * abs(v)) * g.uniform(.75, 1.1) * U, near='Head', tip=(2, 3), chips=0)
    for i in range(11): v = (i - 5) / 5.; m.gems(Hd + A(.105 * v, .165 - .05 * v * v, .015) * U, (v * .25, .25, -1), .024 * U, (.24 - .11 * abs(v)) * g.uniform(.8, 1.1) * U, near='Head', tip=(3, 5), chips=0)
    for s, n in SIDES:
        for i in range(9): v = i / 8.; m.gems(b['Forearm.' + n] * (1 - v) + b['Hand.' + n] * v + A(.145 * s, .06 * math.cos(i * 2.4), .02) * U, (.75 * s, .5 * math.cos(i * 2.4), .95), .048 * U, g.uniform(.18, .36) * U, near='Forearm.' + n)
        for i in range(7): v = i / 7.; m.gems(b['Shin.' + n] * (1 - v) + b['Foot.' + n] * v + A(.09 * s * math.cos(i * 2.4), .145, .02) * U, (.35 * s * math.cos(i * 2.4), .55, 1), .046 * U, g.uniform(.16, .30) * U, near='Shin.' + n)
        for i in range(6): m.gems(b['UpperArm.' + n] + A((.20 - .06 * i) * s, .17, -.16) * U, (0, .1, -1), .017 * U, g.uniform(.12, .26) * U, near='UpperArm.' + n, tip=(3, 5), chips=0)
    return kw


def GolemForeman(m):
    kw, U = golem(m, {HIDE: 293, BELLY: 307, CRYSTAL: 1287, GLOW: 1287, CLAW: 293, ACCENT: 306, MOUTH: 307}, 'dust', True); g = m.g; b = m.b; C = b['Chest']; shoulders(m, U, .36, 8, GLOW, lift=.24); m.tints[CRYSTAL] = 16
    steel = lambda c, n, up, w, h, near: m.put(board(c, n, up, w * U, h * U, .020 * U), ACCENT, IRON, near=near)
    bolt = lambda c, near: m.put(ball(c, .017 * U, 8, 5), BELLY, IRON, near=near, tint='slate')
    for s, n in SIDES:
        for i in range(4): a = .15 + i * .42; q = A(math.sin(a) * s, 0, math.cos(a)); steel(b['UpperArm.' + n] + A(.05 * s, 0, .05) * U + q * (.350, .350, .335) * U, q, (0, 1, 0), .175, .46, 'UpperArm.' + n); [bolt(b['UpperArm.' + n] + A(.05 * s, .17 * k, .05) * U + q * (.378, .365, .362) * U, 'UpperArm.' + n) for k in (-1, 1)]
        steel(C + A(.30 * s, .445, .175) * U, (.30 * s, 1, .15), (0, 0, 1), .52, .38, 'Chest'); [bolt(C + A((.12 + .36 * k) * s, .475 - .07 * k, .31) * U, 'Chest') for k in (0, 1)]; steel(C + A(.30 * s, -.395, .20) * U, (.25 * s, -1, .1), (0, 0, 1), .42, .44, 'Chest')
        steel(b['Forearm.' + n] * .5 + b['Hand.' + n] * .5 + A(.290 * s, 0, .02) * U, (s, 0, .05), (0, 0, 1), .26, .40, 'Forearm.' + n)
        for i in range(4): m.gems(b['Forearm.' + n] + A(.16 * s, .10 - .07 * i, .10) * U, (.7 * s, .2, 1), .038 * U, g.uniform(.13, .24) * U, GLOW, near='Forearm.' + n)
        P = np.array([C + A(x * s, y, z) * U for x, y, z in ((.36, .36, .10), (.41, .20, .47), (.38, -.10, .56), (.36, -.38, .40))]); m.put(tube(*curve(P, [.034 * U] * 4), 6, (1.5, .5)), BELLY, SKIN, near='Chest', tint='umber')
    for i in range(7): m.gems(b['Head'] + A((i - 3) * .045, -.03, .285) * U, ((i - 3) * .16, -.3, 1), .030 * U, g.uniform(.13, .25) * U, GLOW, near='Head')
    return kw


def ShardGolem(m):
    c = [int(x) for x in np.unique(m.r['slot'])]; k = {HIDE: 293, BELLY: 292, CRYSTAL: 294, GLOW: 295, CLAW: 293, ACCENT: 293, MOUTH: 292}; kw, U = golem(m, {a: v if v in c else c[0] for a, v in k.items()}, 'granite', True); shoulders(m, U, .50, 12); return kw


def SandGolem(m):
    s = m.r['slot']; e = m.r['col'][:, 5:].max(1); hot = int(s[e.argmax()]); base = int(np.bincount(s).argmax()); kw, U = golem(m, {HIDE: base, BELLY: base, CRYSTAL: hot, GLOW: hot, CLAW: base, ACCENT: base, MOUTH: base}, 'sand', True); shoulders(m, U, .40, 10); return kw


if __name__ == '__main__':
    raw, out, prev = sys.argv[sys.argv.index('--') + 1:][:3]; RAW = raw
    for key in sys.argv[sys.argv.index('--') + 4:]:
        try:
            bpy.ops.wm.read_factory_settings(use_empty=True); m = Model(os.path.join(raw, key + '.raw'), sum(map(ord, key))); kw = globals()[key](m); L = m.finish(os.path.join(out, key + '.bytes'), **kw); look = {}
            for s, uv in m.cell.items(): c = m.r['col'][np.abs(m.r['uv'] - uv).sum(1).argmin()][:3]; look[s] = tuple(np.where(c <= .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4))
            look['scale'] = 26 / max(.3, np.ptp(L['V'][:, 2])); two = [L] if not (L['kind'] >= 32).any() else [dict(L, grown=False), dict(L, grown=True)]; show(two, os.path.join(prev, key + '.jpg'), look, wide=760 * len(two) if len(two) > 1 else 760, high=620)
        except Exception:
            import traceback; print('FAIL', key); traceback.print_exc()
