"""Look Revamp: the armour parts the gear sets share. All of them work on the standing figure of gearlib.Suit.
Angles on the body: 0 = front, 90 = his own right side (x is up to the right hand). On arms 0 looks outwards and 90 back; on legs 0
looks forwards and 90 outwards, so left and right mirror by themselves."""
from gearlib import *
from mathutils.geometry import tessellate_polygon


def hips(b, T, flare=.14, z0=1.0):
    """The skin hip plates hang on: the hips themselves, going out a little further down."""
    u = np.arange(0, 360, 5.); cy = lambda z: np.interp(z, T.v, T.C[:, 1]); r = lambda z: np.linalg.norm((T.at(u, u * 0 + z) - np.array([0, cy(z), z]))[:, :2], axis=1); a, w = r(z0), r(z0 + .10); c = cy(z0)

    def f(q, v): t = np.clip((v - z0) / .10, 0, 1); R = lerp(np.interp(q % 360, u, a, period=360), np.interp(q % 360, u, w, period=360), t) + np.clip(z0 - v, 0, None) * flare; k = rad(q); return np.stack([np.sin(k) * R, c - np.cos(k) * R, v], -1)
    return Shape(f, lambda q, v: np.stack([0 * q, 0 * q + c, v], -1), 2., .01)


def foot(b, sd, grow=0.):
    """The skin of the boot from the ankle (v = 0) to the tip of the toes (v = 1); u = 0 is the top, 90 the outer sole line."""
    m = side_of(sd); Q = np.concatenate([b.V[(b.g['foot'] > .5) & (b.V[:, 0] * m > 0)]] + [p.V[p.V[:, 0] * m > 0] for p in b.P if p.part == 'legs' and p.layer]); Q = Q[Q[:, 2] < .16]; y0, y1 = b.J['foot_' + sd][1] - .030, Q[:, 1].min(); X, W, H = [], [], []
    for y in np.linspace(y0, y1, 16): q = Q[np.abs(Q[:, 1] - y) < .015]; X.append((q[:, 0].min() + q[:, 0].max()) / 2); W.append(np.ptp(q[:, 0]) / 2); H.append(q[:, 2].max())
    k = np.linspace(0, 1, 16); W, H = np.array(W), np.array(H); H = np.minimum(H, np.interp(k, [0, .25, .5, 1], [.125, .098, .078, .06])); W = np.where(k > .68, W[k <= .68][-1], W); H = np.where(k > .72, H[k <= .72][-1] * .92, H)

    def f(u, v):
        e = np.sqrt(np.clip(1 - np.clip((v - .66) / .3394, 0, 1) ** 2, 0, 1)); w = rad(u); S, C = np.sin(w), np.cos(w); S = np.sign(S) * np.abs(S) ** .72; C = np.sign(C) * np.abs(C) ** .80
        return np.stack([np.interp(v, k, X) + m * S * (np.interp(v, k, W) + .006 + grow) * e ** .9, lerp(y0, y1 - .012 - grow, v), .002 + (np.interp(v, k, H) + .005 + grow) * C * e ** .75], -1)
    return Shape(f, lambda u, v: np.stack([np.interp(v, k, X), lerp(y0 + .03, y1 + .03, v), 0 * v + .01], -1), 2., .01)


class Fit:
    """All the skins of the dressed figure plates are laid on."""

    def __init__(s, b, hipflare=.14, footgrow=0.):
        s.b = b; s.T = b.body(); s.UA, s.FA, s.HA, s.TH, s.SH, s.FT = ({} for _ in range(6)); fr = np.array([0, -1., 0])
        for sd in 'lr':
            o = np.array([side_of(sd), 0, 0.]); s.UA[sd] = b.bone('upperarm_' + sd, 'lowerarm_' + sd, 'arm_' + sd, o); s.FA[sd] = b.bone('lowerarm_' + sd, 'hand_' + sd, 'arm_' + sd, o, v0=-.02, v1=.02); s.HA[sd] = b.bone('hand_' + sd, 'middle_01_' + sd, 'arm_' + sd, o, v0=-.02, v1=.02, reach=.060, nu=48)
            s.TH[sd] = b.bone('thigh_' + sd, 'calf_' + sd, 'leg_' + sd, fr, v0=.02, v1=.03); s.SH[sd] = b.bone('calf_' + sd, 'foot_' + sd, 'leg_' + sd, fr, v1=-.03); s.FT[sd] = foot(b, sd, footgrow)
        s.H = hips(b, s.T, hipflare)


def on_part(b, part):
    """Remembers the present part; used as: old = on_part(b, 'helm'); ...; b.part = old."""
    o = b.part; b.part = part; return o


def grid(ch, u, v, lift=0.):
    """A plain patch of a skin: points and faces, facing out."""
    a, c = np.meshgrid(u, v); P = ch.on(a, c, call(lift)(a, c)); n, k = P.shape[:2]; I = np.arange(n * k).reshape(n, k); V = P.reshape(-1, 3); Q = np.stack([I[:-1, :-1], I[:-1, 1:], I[1:, 1:], I[1:, :-1]], -1).reshape(-1, 4)
    return V, Q if (normals(V, Q) * ch.nrm(a, c).reshape(-1, 3)).sum() > 0 else Q[:, ::-1]


def neck(b, slot, z0=1.575, z1=1.70, lift=.004, back=.045):
    """A close sock round the neck under helmets."""
    o = on_part(b, 'helm'); v = np.linspace(z0, z1 + back, 11); ch = Chart(np.stack([0 * v, np.interp(v, [1.57, 1.673, 1.80], [.012, .004, -.004]), v], 1), v, np.array([0, -1., 0]), np.array([1., 0, 0]), [b.bvh], reach=.095, nu=48, hull=45, blur=2); a = np.linspace(-180, 180, 33); t = np.linspace(0, 1, 10); A, B = np.meshgrid(a, t); Zt = z0 + (z1 - z0 + back * (1 - np.cos(rad(A))) / 2) * B
    P = ch.on(A, Zt, lift + .0012 * np.sin(B * 40)); I = np.arange(P.shape[0] * P.shape[1]).reshape(P.shape[:2]); V = P.reshape(-1, 3); Q = np.stack([I[:-1, :-1], I[:-1, 1:], I[1:, 1:], I[1:, :-1]], -1).reshape(-1, 4); Q = Q if (normals(V, Q) * ch.nrm(A, Zt).reshape(-1, 3)).sum() > 0 else Q[:, ::-1]; b.wear(V, Q, slot, layer=False, hemmed=False, soft=2); b.part = o


def edge(b, ch, p, m, z0, z1, inset=.015, n=26):
    """The open front edge of a coat as points of a skin, a little inside the cloth."""
    V = p.V[(p.hem < .06) & (p.V[:, 0] * m > -.02) & (np.abs(p.V[:, 0]) < .26)]; r = []
    for z in np.linspace(z0, z1, n):
        c = ch.C[np.argmin(np.abs(ch.v - z))]; q = V[(np.abs(V[:, 2] - z) < .025) & (V[:, 1] < c[1] + .02)]
        if len(q): x = q[np.argmin(q[:, 0] * m)]; d = x - c; r.append((math.degrees(math.atan2(d[0], -d[1])) + m * math.degrees(inset / max(.05, np.hypot(d[0], d[1]))), z))
    r = np.array(r)
    for _ in range(3): r[1:-1, 0] = (r[:-2, 0] + r[2:, 0] + 2 * r[1:-1, 0]) / 4
    return [tuple(q) for q in r]


def side_u(m, a, c):
    """An angle range for his right side, or its mirror on the left."""
    if m > 0: return a, c
    return (lambda t: -call(c)(t)), (lambda t: -call(a)(t))


def lapel(b, T, m, slot, trim, z, w=34, lift=.018, start=10, own=None):
    a = lambda t: start + 9 * np.asarray(t); c = lambda t: start + 9 * np.asarray(t) + 3 + w * np.interp(t, [0, .55, .80, .84, 1], [0, .55, 1., .74, .60]); return plate(b, T, side_u(m, a, c), z, slot, own, lift, 8, 14, rim_=(.005, .0018), thick=.005)


def belt(b, z, w, slot, metal, tilt=0., lift=.002, thick=.0055, buckle=True, own='pelvis'):
    V, F, P, D = wd.ring(b, [b.trunk] + b.cloth('trunk'), np.array([0, b.cy, z]), [tilt, 0, 1.], w, thick, lift=lift, n=120, smoothing=4); b.wear(V, F, slot, layer=False, hemmed=False, own=own)
    if buckle and metal: i = int(np.argmin(D[:, 1])); b.wear(*wd.buckle(P[i] + D[i] * .002, unit(D[i]), unit(np.array([tilt, 0, 1.])), w * 1.25, w * 1.2, .0065), metal, layer=False, hemmed=False, own=own)
    return P, D


def on_belt(B, deg): a = np.degrees(np.arctan2(B[1][:, 0], -B[1][:, 1])); i = int(np.argmin(np.abs((a - deg + 180) % 360 - 180))); return B[0][i], unit(B[1][i] * [1, 1, 0])


def cartridges(b, B, angles, slot, metal, glow):
    for a in angles: p, o = on_belt(B, math.degrees(a)); q = p + o * .008; lathe(b, q - Z * .022, Z, [(.0078, 0), (.0078, .024), (.006, .026)], metal, 'pelvis', 9); lathe(b, q + Z * .003, Z, [(.0062, 0), (.0062, .016), (.003, .022), (0, .0225)], glow, 'pelvis', 9); lathe(b, q - Z * .010, Z, [(.0088, 0), (.0088, .012)], slot, 'pelvis', 9)


def holster(b, B, deg, slot, metal, glow):
    p, o = on_belt(B, deg); sd = 'r' if p[0] > 0 else 'l'; own = {'pelvis': .5, 'thigh_' + sd: .5}; ax = [np.cross(Z, o), Z, o]; b.wear(*wd.rbox(p + o * .022 - Z * .095, ax, (.052, .15, .034), .010, 5), slot, layer=False, hemmed=False, own=own); lathe(b, p + o * .024 - Z * .035, Z, [(.012, 0), (.012, .040), (.010, .044), (0, .046)], glow, own, 12); lathe(b, p + o * .024 - Z * .035, Z, [(.0135, .002), (.0135, .010)], metal, own, 12); b.wear(*wd.rbox(p + o * .041 - Z * .12, ax, (.030, .010, .004), .0015, 3), metal, layer=False, hemmed=False, own=own)


def bandolier(b, f, side, w, slot, metal, zb=1.085, thick=.005, buckles=(.16,), lift=.003, hip=86):
    """A strap from his right (side = 1) or left (-1) shoulder over the chest to the belt on the other side, and up the back."""
    T = f.T; m = side; tr = [b.trunk] + b.cloth('trunk'); A = [(m * 40, 1.555), (m * 27, 1.49), (m * 12, 1.40), (-m * 6, 1.30), (-m * 30, 1.19), (-m * 60, 1.115), (-m * hip, zb), (-m * 118, 1.115), (-m * 150, 1.20), (-m * 172, 1.31), (-m * 188, 1.41), (-m * 202, 1.50), (-m * 214, 1.56)]; top = np.array([m * .105, .012, 1.66]); P = [top] + [T.on(u, v, .02) for u, v in A] + [top]; I = [(0, 0, -1.)] + [-T.nrm(u, v) for u, v in A] + [(0, 0, -1.)]; s = strap(b, P, tr, w, slot, None, thick, lift, inward=np.array(I), step=.010)
    for k in buckles: buckle_on(b, s, k, metal, None, w * 1.2, w * .95)
    return s


def pauldron(b, sd, m, t=None, A=.092, B=.088, D=.112, n=3, v0=.30, v1=1.42, step=.55, over=.16, u=(-80, 80), lift=.004, lap=.0045, flare=.012, point=.10, rise=0., ridge=None, bulge=.006, share=(.5, .2, 0, 0), nu=18, nv=6, **k):
    """A shoulder of overlapping plates; the top one belongs half to the chest, the lowest goes with the arm."""
    c = cap(b, sd, A, B, D, rise); r = []
    for i in range(n):
        lo = v0 - step * i; hi = v1 if i == 0 else lo + step + over; w = share[i]; ow = {'upperarm_' + sd: 1 - w, 'spine_03': w} if w else {'upperarm_' + sd: 1.}
        r.append(plate(b, c, u, (lambda x, lo=lo: lo - point * (1 - np.abs(x)) ** 1.2, hi), m, ow, lambda x, q, i=i: lift + lap * (n - 1 - i) + flare * (1 - q) ** 2, nu, nv, ridge=ridge, bulge=bulge, trim=t, **k))
    return c, r


def cop(c, d, up, A, H, D):
    """A knee or elbow bowl: u = degrees sideways, v = degrees up."""
    d = unit(np.asarray(d, float)); up = unit(up - d * (up @ d)); s = np.cross(up, d)

    def f(u, v): u, v = rad(u), rad(v); return c + s * (A * np.sin(u) * np.cos(v))[..., None] + up * (H * np.sin(v))[..., None] + d * (D * np.cos(u) * np.cos(v))[..., None]
    return Shape(f, lambda u, v: np.asarray(c) + 0 * f(u, v), 1., 1.)


def knee(b, sd, m, t, wing=.03, point=.03, A=.070, H=.078, D=.086, lames=0, bulge=.004, lift=.012, keel=.013, cut=False, **k):
    """A forged knee: a keeled shield over the joint, measured on the leg itself so it never sinks into the cloth, pointed above and
    below, with narrow lames that let it bend and a fan at the outer side. cut = flat facets that meet in edges instead of a bowl."""
    if sd not in b.knees: b.knees[sd] = b.bone('thigh_' + sd, 'foot_' + sd, 'leg_' + sd, np.array([0, -1., 0]), v0=.05, v1=-.05, n=60)
    C = b.knees[sd]; c = np.linalg.norm(b.J['calf_' + sd] - b.J['thigh_' + sd]); h = H * .70; both = {'thigh_' + sd: .5, 'calf_' + sd: .5}; cup = .012 + max(0., D - .070) * .55; w = 50 + (A - .056) * 700; k.setdefault('rim_', (.006, .0024))
    side = lambda s: (lambda q: s * np.minimum(88, w * np.sqrt(np.clip(1 - .50 * np.abs(2 * np.asarray(q) - 1) ** 2.4, 0, 1)) + wing * 500 * bell(np.asarray(q) - .5, .20)))
    for i in range(lames): plate(b, C, (-w * .86, w * .86), (lambda x: c - h - .034 - point * .5 * (1 - np.abs(x)), c - h + .022), m, 'thigh_' + sd, lift - .003, 12, 4, trim=t, ridge=(keel * .5, .8), **k); plate(b, C, (-w * .84, w * .84), (c + h - .022, lambda x: c + h + .032 + point * .6 * (1 - np.abs(x))), m, 'calf_' + sd, lift + .001, 12, 4, trim=t, ridge=(keel * .5, .8), **k)
    lo, hi = (lambda x: c - h - point * .75 * (1 - np.abs(x)) ** 1.2), (lambda x: c + h + point * (1 - np.abs(x)) ** 1.2)
    if cut: k.pop('dent', 0); return plate(b, C, (side(-1), side(1)), (lo, hi), m, both, lambda x, q: lift + .003 + cup * 1.25 * np.interp(q, [0, .54, 1], [.12, 1., .10]) * np.interp(np.abs(x), [0, .56, 1], [1., .70, .0]), trim=t, ridge=(keel, .9), cut=([.22, .5, .78], [.54]), **k)
    return plate(b, C, (side(-1), side(1)), (lo, hi), m, both, lambda x, q: lift + .004 * q ** 2 + cup * np.sin(np.pi * np.clip(q, 0, 1)) ** .7 * np.cos(np.clip(np.abs(x), 0, 1) * np.pi / 2) ** .6, 16, 11, trim=t, bulge=bulge, ridge=(keel, .9) if point else None, **k)


def elbow(b, sd, m, t, A=.056, H=.056, D=.064, star_=None, spike=0., **k):
    """A small shield on the elbow: pointed above and below, two flat sides that meet in a keel."""
    x = side_of(sd); up = unit(b.J['upperarm_' + sd] - b.J['hand_' + sd]); c = b.J['lowerarm_' + sd]; both = {'upperarm_' + sd: .5, 'lowerarm_' + sd: .5}; d = unit(np.array([x * .62, .80, 0])); C = cop(c, d, up, A * 1.04, H, D * .90)
    q = plate(b, C, (lambda t: -74 + 26 * np.abs(2 * np.asarray(t) - 1) ** 2, lambda t: 74 - 26 * np.abs(2 * np.asarray(t) - 1) ** 2), (lambda s: -46 - 16 * (1 - np.abs(s)), lambda s: 46 + 16 * (1 - np.abs(s))), m, both, .004, trim=t, ridge=(.010, .85), cut=([.5], [.5]), **k); h = q.hit(0, 0)
    if star_: disc(b, h[0] - h[1] * .003, h[1], .030, .010, t, both, 8); star(b, h[0] + h[1] * .003, h[1], up, .026, star_, both, 8, .5, .010)
    if spike: shard(b, h[0], h[1], spike * .22, spike, t, both, 3, 5)
    return q


def limb_strap(b, f, kind, a, c, s, w, slot, metal, lift=.003, buckle=True, thick=.0040):
    p = b.J[a] + (b.J[c] - b.J[a]) * s; no = unit(b.J[c] - b.J[a]); V, F, P, D = wd.ring(b, [b.hits[kind]] + b.cloth(kind), p, no, w, thick, lift=lift, n=48, smoothing=2, reach=.15); b.wear(V, F, slot, layer=False, hemmed=False, own=a); x = side_of(a[-1]); want = np.array([x, 0, 0]) if kind[:3] == 'arm' else unit(np.array([x * .7, -.7, 0]))
    if buckle: i = int(np.argmax(D @ want)); b.wear(*wd.buckle(P[i] + D[i] * .001, unit(D[i]), no, w * 1.05, w * 1.2, .0042), metal, layer=False, hemmed=False, own=a)


def vambrace(b, f, sd, m, t, inner=None, v=(.03, .24), u=(-88, 88), lift=.006, flare=.012, cuff=.004, nu=16, nv=9, ridge=None, point=.012, **k):
    """The forearm: an outer shell, open to the inside where a second plate or leather closes it."""
    fa = f.FA[sd]; own = 'lowerarm_' + sd
    if inner: plate(b, fa, (84, 276), (v[0] + .012, v[1] - .010), inner, own, lift * .5, 14, 6, rim_=(.005, .0016), thick=.003)
    return plate(b, fa, u, (lambda x: v[0] - point * (1 - np.abs(x)), v[1]), m, own, lambda x, q: lift + flare * .55 * (1 - q) ** 3 + cuff * q ** 5, nu, nv, trim=t, ridge=ridge, **k)


def fingers(b, sd, r=.0098):
    """Round skins along every finger bone: (bone, start, axis, length, skin)."""
    x = side_of(sd); R = []
    for fi in FINGERS:
        J = [b.J['%s_0%d_%s' % (fi, k, sd)] for k in (1, 2, 3)]; d3 = unit(J[2] - J[1]); J.append(J[2] + d3 * (.026 if fi != 'thumb' else .028)); o = np.array([x, 0, 0.]) if fi != 'thumb' else unit(np.array([x * .75, -.65, 0]))
        for k in range(3):
            d = J[k + 1] - J[k]; L = np.linalg.norm(d); d = d / L; oo = unit(o - d * (o @ d)); e = np.cross(d, oo); rr = r * (1.10 if fi == 'thumb' else .92 if fi == 'pinky' else 1.) * (1 - .06 * k)
            R.append(('%s_0%d_%s' % (fi, k + 1, sd), L, Shape(lambda u, v, p=J[k], d=d, oo=oo, e=e, rr=rr: p + v[..., None] * d + (np.cos(rad(u))[..., None] * oo + np.sin(rad(u))[..., None] * e) * rr, lambda u, v, p=J[k], d=d: p + v[..., None] * d, 2., .002), k))
    return R


def gauntlet(b, f, sd, m, t, lift=.005, thick=.004, big=1., thumb=True, claw=0., **k):
    """Hand plates: the back of the hand in two lames, knuckles and three small plates per finger."""
    ha = f.HA[sd]; own = 'hand_' + sd; L = np.linalg.norm(b.J['middle_01_' + sd] - b.J[own]); r = .0098 * big ** .5
    plate(b, ha, (-86, 86), (-.012, .058), m, own, lift + .003, 12, 5, trim=t, rim_=(.005, .0018), thick=thick, bulge=.003); plate(b, ha, (-80, 80), (.046, L - .004), m, own, lift, 12, 4, trim=t, rim_=(.005, .0018), thick=thick, bulge=.003)
    for bone, l, S, i in fingers(b, sd, r):
        th = bone.startswith('thumb')
        if th and not thumb: continue
        if i == 0 and not th: p = S.at(0, .0); n = S.nrm(0, .0); lathe(b, p - n * .008, n, [(.0115 * big, 0), (.0115 * big, .010), (.0080 * big, .0145 * big), (0, .016 * big)], t or m, own, 10)
        plate(b, S, (-84, 84), (-.004 if i else .004, l + .002), m, bone, .0016 + (.0012 if i == 0 else 0), 6, 3, rim_=(.0022, .0008), bev=.0008, thick=thick * .7, bulge=.0012)
        if claw and i == 2: p = S.at(0, l - .004); d = unit(S.at(0, l) - S.at(0, 0)); shard(b, p, unit(d + S.nrm(0, l) * -.1), claw * .24, claw, t or m, bone, 1, 4)


def knuckles(b, f, sd, m, t):
    """A light guard on a leather glove."""
    ha = f.HA[sd]; own = 'hand_' + sd; L = np.linalg.norm(b.J['middle_01_' + sd] - b.J[own]); plate(b, ha, (-62, 62), (.012, L - .016), m, own, .006, 10, 5, trim=t, rim_=(.004, .0014), thick=.004, bulge=.002)
    for bone, l, S, i in fingers(b, sd):
        if i == 0 and not bone.startswith('thumb'): plate(b, S, (-66, 66), (-.008, l * .8), m, bone, .0040, 5, 3, rim_=(.002, .0007), bev=.0008, thick=.003)


def cuisse(b, f, sd, m, t, v=(.08, .36), u=(-66, 92), lift=.008, flare=.0, nu=18, nv=9, point=.015, **k):
    return plate(b, f.TH[sd], u, (v[0], lambda x: v[1] - .02 * bell(x, .45)), m, 'thigh_' + sd, lambda x, q: lift + flare * (1 - q) ** 3, nu, nv, trim=t, **k)


def greave(b, f, sd, m, t, v=(.055, .345), u=(-76, 76), lift=.006, flare=.004, back=None, nu=16, nv=10, point=.020, **k):
    sh = f.SH[sd]; own = 'calf_' + sd
    if back: plate(b, sh, (70, 290), (lambda x: v[0] + .015 + .050 * (1 - np.abs(x)) ** 1.5, lambda x: v[1] - .034 + .030 * (1 - np.abs(x))), back, own, lift * .4 + .004, 16, 8, trim=t, ridge=(.008, .22), rim_=k.get('rim_', (.006, .0018)), thick=.004)
    return plate(b, sh, u, (lambda x: v[0] - point * (1 - np.abs(x)), lambda x: v[1] + .012 * (1 - np.abs(x))), m, own, lambda x, q: lift + flare * (1 - q) ** 3 + flare * .6 * q ** 4, nu, nv, trim=t, **k)


def sabaton(b, f, sd, m, t, n=4, toe=True, grow=.0, u=70, rim_=(.006, .002), **k):
    """The boot plates: narrow lames over the instep, a round cap over the toes."""
    F = f.FT[sd]; e = .66 if toe else .74; h = e / max(n, 1)
    for i in range(n): v0 = i * h - .02; v1 = (i + 1) * h + .05; plate(b, F, (-u, u), (v0, lambda x, v1=v1: v1 + .03 * (1 - np.abs(x))), m, 'foot_' + sd if v1 < .62 else {'foot_' + sd: .5, 'ball_' + sd: .5}, .004 + grow + .0022 * (n - i), 14, 4, trim=t, rim_=rim_, thick=.004, **k)
    if toe: plate(b, F, (-88, 88), (.60, .9992), m, 'ball_' + sd, .003 + grow, 14, 9, rim_=(.004, .0010), thick=.004, bulge=.004, **k)


def gorget(b, m, t, lift=0., high=.095, wide=.0, w=(-90, 90)):
    """A standing collar of two plates between breastplate and helmet."""
    for a0, a1 in (w, (90, 270)): plate(b, Shape(lambda u, v: np.stack([np.sin(rad(u)) * (.092 + wide + .16 * (v - 1.56)), -.004 - np.cos(rad(u)) * (.094 + wide + .16 * (v - 1.56)), v - .026 * np.cos(rad(u))], -1), lambda u, v: np.stack([0 * u, 0 * u, v], -1), 2., .01), (a0, a1), (1.560, 1.560 + high), m, {'spine_03': .6, 'neck_01': .4}, lift, 20, 4, trim=t, rim_=(.007, .003))


def splate(b, H, m, u, v, slot, own, lift=.02, nu=12, nv=5, **k): return plate(b, H, side_u(m, *u), v, slot, own, lift, nu, nv, **k)


def wall(m, r, z, a0, a1, h=.085, lean=.024):
    """A standing plate round the neck on one shoulder; both of its measures run from 0 to 1."""
    def f(a, t): w = rad(m * (90 + lerp(a0, a1, a))); q = r + lean * t; return np.stack([np.sin(w) * q, -np.cos(w) * q * .86, z + h * t], -1)
    return Shape(f, lambda a, t: np.stack([0 * a, 0 * a, z + h * t], -1), .02, .02)


def dome(R, c=(0, -.008, 1.805), W=.100, p=.95, q=.95):
    """The skin of a helmet. u goes round the head from the face (0) over the crown (90) to the nape (180) and under the chin (-90);
    v from the left ear (-1) to the right ear (1). R = (angle, distance from the middle of the head) of the outline seen from the side."""
    c = np.asarray(c, float); A = np.array([r[0] for r in R], float); B = np.array([r[1] for r in R], float); t = np.arange(-180., 180.); r = np.interp(t, A[np.argsort(A)], B[np.argsort(A)], period=360); g = np.exp(-(np.arange(-15, 16) / 6.) ** 2); r = np.convolve(np.r_[r[-15:], r, r[:15]], g / g.sum(), 'valid'); X = np.array([1., 0, 0])

    def f(a, v): a = (a + 180) % 360 - 180; th = np.clip(v, -1, 1) * np.pi / 2; C = np.maximum(np.cos(th), 1e-6) ** call(p)(a); S = np.sin(th); S = np.sign(S) * np.abs(S) ** q; w = rad(a); rr = np.interp(a, t, r, period=360); return c + np.stack([0 * w, -np.cos(w), np.sin(w)], -1) * (rr * C)[..., None] + X * (W * S)[..., None]
    return Shape(f, lambda a, v: c + X * (v * W * .5)[..., None], 1.5, .015)


# ---------------------------------------------------------------- small works


def window(b, pl, u, v0, v1, w, metal, dark, inv=False):
    """A carved pointed window with two lights and a rose, w = half width in degrees, from the sill v0 to the tip v1."""
    h = v1 - v0; sp = .52; th = np.radians(np.linspace(0, 60, 9)); arch = lambda x0, hw, a, c: [(x0 - hw, a)] + [(x0 + hw - 2 * hw * math.cos(t), a + (c - a) * (sp + (1 - sp) * math.sin(t) / math.sin(math.pi / 3))) for t in th] + [(x0 - hw + 2 * hw * math.cos(t), a + (c - a) * (sp + (1 - sp) * math.sin(t) / math.sin(math.pi / 3))) for t in th[::-1]] + [(x0 + hw, a), (x0 - hw, a)]
    q = pl.hit(u, v0 + h * .3); s = pl.hit(u + w, v0 + h * .3)
    if q is None or s is None: return
    mw = np.linalg.norm(q[0] - s[0]); k = 5
    for i in range(k): x = -1 + (2 * i + 1) / k; top = sp + (1 - sp) * math.sqrt(max(0, 1 - abs(x) ** 1.3)); strip(b, path_on(pl, [(u + x * w, v0 + h * .02), (u + x * w, v0 + h * top)]), 2.1 * mw / k, dark, pl.own, lift=.0006)
    z = min(1., mw / .024); bead(b, pl, arch(u, w, v0, v1), .0062 * z, .0036 * z, metal)
    for m in (-1, 1): bead(b, pl, arch(u + m * w * .48, w * .44, v0 + h * .03, v0 + h * .66), .0036 * z, .0024 * z, metal)
    bead(b, pl, [(u + w * .26 * math.cos(a), v0 + h * .72 + h * .10 * math.sin(a)) for a in np.linspace(0, 2 * np.pi, 13)], .0034 * z, .0024 * z, metal)


def pipes(b, c, m, slot, metal, dark, own, n=8, r=.0112, R=.140, up=0.):
    """Organ pipes in a rack round the outside of a shoulder, the tallest towards the head."""
    o = c.mid(np.array(0.), np.array(0.)) + np.array([0, 0, .005]); at = lambda a, q: o + np.array([m * math.cos(a), math.sin(a), 0]) * q
    for i in range(n):
        a = math.radians(-62 + 124 * i / (n - 1)); p = at(a, R) - Z * .045; h = .175 + up + .050 * math.sin(math.pi * (i + .5) / n) - .010 * (i % 2); lathe(b, p, Z, [(r * .6, -.012), (r, 0), (r, h), (r * .72, h + .002), (r * .72, h - .03), (0, h - .03)], slot, own, 10); d = unit(np.array([m * math.cos(a), math.sin(a), 0])); b.wear(*wd.rbox(p + d * r * .86 + Z * .062, [np.cross(Z, d), Z, d], (r * 1.1, .010, .005), .001, 3), dark, layer=False, hemmed=False, own=own); lathe(b, p + Z * (h - .010), Z, [(r * 1.18, 0), (r * 1.18, .007)], metal, own, 10)
    S = Shape(lambda u, v: o + np.stack([m * np.cos(rad(u)) * (R + r + .002), np.sin(rad(u)) * (R + r + .002), v], -1), lambda u, v: o + np.stack([0 * u, 0 * u, v], -1), 2., .01)
    for z0, z1 in ((-.050, -.022), (.052, .072)): plate(b, S, (-72, 72), (z0, z1), metal, own, .001, 16, 2, rim_=(.005, .002), thick=.006)


def edge_loop(n, r): a = np.arange(n) * 2 * np.pi / n; return np.stack([np.cos(a), np.sin(a)], 1) * r


def loops(b, L, slot, own, hard=True):
    """Closes rings of equal length into one skin, capped at both ends; the first ring lies at the bottom."""
    n = len(L[0]); V = np.concatenate([np.concatenate(L), [L[0].mean(0)], [L[-1].mean(0)]]); F = [(j * n + i, j * n + (i + 1) % n, (j + 1) * n + (i + 1) % n, (j + 1) * n + i) for j in range(len(L) - 1) for i in range(n)]; q = (len(L) - 1) * n; F = np.concatenate([tris(np.array(F)), [(len(L) * n, (i + 1) % n, i) for i in range(n)], [(len(L) * n + 1, q + i, q + (i + 1) % n) for i in range(n)]]); T = V[F]; vol = (T[:, 0] * np.cross(T[:, 1], T[:, 2])).sum()
    b.wear(V, F if vol > 0 else F[:, ::-1], slot, layer=False, hemmed=False, own=own, hard=hard)


def frame(n): n = unit(np.asarray(n, float)); x = unit(np.cross([.21, .13, .97] if abs(n[2]) < .9 else [1, .1, 0], n)); return x, np.cross(n, x), n


def gear(b, p, n, r, h, slot, own, teeth=12):
    x, y, n = frame(n); k = teeth * 4; a = np.arange(k) * 2 * np.pi / k; o = np.where(np.isin(np.arange(k) % 4, (0, 1)), 1., .80) * r; ringd = lambda q, z: p + n * z + (np.cos(a) * q)[:, None] * x + (np.sin(a) * q)[:, None] * y
    loops(b, [ringd(o, -.002), ringd(o, h), ringd(r * .66, h), ringd(r * .62, h * .45), ringd(r * .34, h * .45), ringd(r * .30, h * 1.15), ringd(r * .12, h * 1.15)], slot, own)


def lamp(b, p, n, r, h, metal, glow, own):
    lathe(b, p, n, [(r * 1.25, -.003), (r * 1.25, h * .35), (r * 1.02, h * .42)], metal, own, 14); lathe(b, p, n, [(r, h * .3), (r, h * .7), (r * .75, h * .93), (r * .3, h * 1.05), (0, h * 1.07)], glow, own, 14, hard=False, hem=[.25, .42, .62, .85, .9])


def tube_lamp(b, p, d, r, L, metal, glow, own):
    """A glass tube full of light between two metal caps."""
    d = unit(np.asarray(d, float)); h = L / 2; lathe(b, p, d, [(r * .86, -h + .008), (r * .86, -h * .45), (r * .86, 0), (r * .86, h * .45), (r * .86, h - .008)], glow, own, 14, hem=[.20, .46, .66, .40, .16])
    for s in (1, -1): lathe(b, p, d * s, [(r * 1.18, h - .016), (r * 1.18, h + .004), (r * .9, h + .010), (r * .5, h + .012), (r * .5, h + .020), (0, h + .021)], metal, own, 14); lathe(b, p, d * s, [(r * 1.02, h * .22 - .003), (r * 1.10, h * .22), (r * 1.02, h * .22 + .003)], metal, own, 14)
    x, y, _ = frame(d); [hose(b, [p - d * (h - .01) + q * r * 1.02, p + d * (h - .01) + q * r * 1.02], .0016, metal, own, 5) for q in (x, y, -x, -y)]


def gauge(b, p, n, r, metal, face, dark, own):
    x, y, n = frame(n); y = unit(Z - n * n[2]); x = np.cross(y, n); lathe(b, p, n, [(r, -.012), (r, .010), (r * 1.08, .012), (r * 1.08, .018), (r * .92, .021), (r * .88, .014)], metal, own, 22); lathe(b, p, n, [(r * .9, .0135), (r * .80, .0136), (r * .5, .0137), (r * .22, .0137), (0, .0137)], face, own, 22); d = unit(x * .5 + y); b.wear(*wd.rbox(p + n * .0155 + d * r * .25, [np.cross(d, n), d, n], (.0026, r * 1.0, .0012), .0004, 3), dark, layer=False, hemmed=False, own=own); disc(b, p + n * .014, n, r * .14, .003, metal, own, 10)
    for i in range(9): a = math.radians(-120 + 30 * i); q = y * math.cos(a) + x * math.sin(a); b.wear(*wd.rbox(p + n * .0145 + q * r * .74, [np.cross(q, n), q, n], (.0018, r * .16, .0010), .0003, 3), dark, layer=False, hemmed=False, own=own)


def torus(b, p, n, R, r, slot, own, k=22, m=8): lathe(b, p, n, [(R + r * math.cos(a), r * math.sin(a)) for a in np.linspace(0, 2 * np.pi, m + 1)], slot, own, k, hard=False)


def valve(b, p, n, r, metal, own):
    x, y, n = frame(n); lathe(b, p, n, [(r * .22, -.004), (r * .22, r * .75), (0, r * .78)], metal, own, 10); q = p + n * r * .62; torus(b, q, n, r, r * .13, metal, own); [b.wear(*wd.rbox(q, [d, np.cross(n, d), n], (r * 2, r * .16, r * .14), r * .04, 3), metal, layer=False, hemmed=False, own=own) for d in (x, y)]


def extrude(b, pts, p, x, y, h, slot, own):
    """A flat plate cut along a drawn outline (metres along x and y) with thickness h."""
    P = np.asarray(pts, float); n = np.cross(x, y); k = len(P); A = p + P[:, :1] * x + P[:, 1:] * y; T = np.array(tessellate_polygon([[Vector((*q, 0)) for q in P]])); V = np.concatenate([A + n * h / 2, A - n * h / 2]); i = np.arange(k); j = (i + 1) % k; area = (P[i, 0] * P[j, 1] - P[j, 0] * P[i, 1]).sum(); g = np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]]) @ n; T = np.where((g < 0)[:, None], T[:, ::-1], T); W = np.stack([i, i + k, j + k, j], 1); W = W if area > 0 else W[:, ::-1]
    b.wear(V, np.concatenate([T, T[:, ::-1] + k, tris(W)]), slot, layer=False, hemmed=False, own=own, hard=True)


def wrench(b, p, n, d, L, slot, own):
    n = unit(np.asarray(n, float)); d = unit(np.asarray(d, float) - n * (np.asarray(d, float) @ n)); x = np.cross(d, n); w = L * .045; J = L * .13; jaw = lambda s: [(w, s * (L / 2 - J * 1.1)), (J * .85, s * (L / 2 - J * .55)), (J * .9, s * (L / 2 + J * .2)), (J * .45, s * (L / 2 + J * .55)), (J * .36, s * (L / 2 - J * .15)), (-J * .36, s * (L / 2 - J * .15)), (-J * .45, s * (L / 2 + J * .55)), (-J * .9, s * (L / 2 + J * .2)), (-J * .85, s * (L / 2 - J * .55)), (-w, s * (L / 2 - J * 1.1))]
    extrude(b, jaw(1) + jaw(-1)[::-1], p, x, d, .007, slot, own)


def canister(b, p, d, r, L, metal, cap_, own):
    lathe(b, p, d, [(r * .8, -L / 2), (r, -L / 2 + .006), (r, L / 2 - .012), (r * .7, L / 2), (0, L / 2 + .001)], metal, own, 14); lathe(b, p + unit(d) * L / 2, d, [(r * .42, -.002), (r * .42, .012), (r * .6, .013), (r * .6, .020), (0, .021)], cap_, own, 10); [lathe(b, p + unit(d) * L * q, d, [(r * 1.06, -.004), (r * 1.10, 0), (r * 1.06, .004)], cap_, own, 14) for q in (-.30, .22)]


def tank(b, p, d, r, L, metal, band, own):
    lathe(b, p, d, [(0, -L / 2 - r * .5)] + [(r * math.sin(a), -L / 2 - r * .5 * math.cos(a)) for a in np.linspace(.3, 1.57, 5)] + [(r * math.cos(a), L / 2 + r * .5 * math.sin(a)) for a in np.linspace(0, 1.27, 5)] + [(0, L / 2 + r * .5)], metal, own, 20); [lathe(b, p + unit(d) * L * q, d, [(r * 1.01, -.008), (r * 1.06, -.006), (r * 1.06, .006), (r * 1.01, .008)], band, own, 20) for q in (-.38, 0, .38)]; lathe(b, p + unit(d) * (L / 2 + r * .45), d, [(r * .30, 0), (r * .30, .016), (r * .42, .018), (r * .42, .030), (0, .032)], band, own, 12)


def goggle(b, D, a, v, r, metal, steel, glow, dark):
    p = D.on(a, v, -.004); n = unit(D.nrm(a, v) * .35 + np.array([np.sign(v) * .10, -1., 0])); lathe(b, p, n, [(r * 1.10, -.022), (r * 1.10, .012), (r * 1.20, .014), (r * 1.20, .023), (r * 1.02, .029), (r * .84, .027), (r * .80, .016)], metal, 'Head', 26); lathe(b, p, n, [(r * .82, .015), (r * .60, .0195), (r * .3, .0215), (0, .022)], glow, 'Head', 22, hard=False, hem=[.22, .42, .66, .95]); torus(b, p + n * .021, n, r * .50, r * .045, metal, 'Head'); disc(b, p + n * .020, n, r * .14, .004, metal, 'Head', 10); x, y, _ = frame(n); [b.wear(*wd.rbox(p + n * .021 + (x * math.cos(t) + y * math.sin(t)) * r * .30, [x * math.cos(t) + y * math.sin(t), np.cross(n, x * math.cos(t) + y * math.sin(t)), n], (r * .40, r * .05, .002), .0006, 3), metal, layer=False, hemmed=False, own='Head') for t in (0, 2.094, 4.189)]
    for i in range(6): t = i * math.pi / 3; disc(b, p + n * .021 + (x * math.cos(t) + y * math.sin(t)) * r * 1.11, n, .0034, .0036, steel, 'Head', 7)


def scope(b, D, a, v, r, slot, metal, glow, dark):
    """One round lit eye in a turned housing with small knobs."""
    p = D.on(a, v, -.006); n = unit(D.nrm(a, v) * .30 + np.array([np.sign(v) * .12, -1., .02])); lathe(b, p, n, [(r * 1.16, -.020), (r * 1.16, .012), (r * 1.06, .019), (r * .92, .019), (r * .86, .010)], slot, 'Head', 24); lathe(b, p, n, [(r * .88, .010), (r * .84, .016), (r * .72, .016), (r * .68, .009)], metal, 'Head', 24); lathe(b, p, n, [(r * .70, .010), (r * .45, .0135), (r * .20, .0146), (0, .015)], glow, 'Head', 22, hard=False, hem=[.35, .52, .85, 1.]); torus(b, p + n * .0135, n, r * .42, r * .05, dark, 'Head'); x, y, _ = frame(n); [b.wear(*wd.rbox(p + n * .012 + (x * math.cos(t) + y * math.sin(t)) * r * 1.2, [x * math.cos(t) + y * math.sin(t), np.cross(n, x * math.cos(t) + y * math.sin(t)), n], (r * .26, r * .34, .010), .0014, 3), metal, layer=False, hemmed=False, own='Head') for t in (.4, 2.0, 3.6, 5.2)]


def strap_v(b, D, m, slot): plate(b, D, (4, 20), tuple(sorted((m * .56, m * .99))), slot, 'Head', .006, 3, 7, rim_=None, thick=.003)


def band_of(b, T, z, w, slot, u0, u1, lift=.004, own=None, steps=12):
    """A strap lying round part of the trunk at one height. A big lift lets it run free over what stands out there."""
    U = np.linspace(u0, u1, steps); tr = [b.trunk] + b.cloth('trunk')
    if lift < .03: return strap(b, [T.on(u, z, .02) for u in U], tr, w, slot, own, .004, lift, inward=[-T.nrm(u, z) for u in U])
    P = np.array([T.on(u, z, lift + .046) for u in U]); return strap(b, P, [tree(grid(T, np.linspace(u0 - 12, u1 + 12, 24), [z - .03, z, z + .03], lift + .044))], w, slot, own or 'spine_03', .004, .001, inward=[-T.nrm(u, z) for u in U])


def holder(b, p, o, slot, metal, steel):
    sd = 'r' if p[0] > 0 else 'l'; own = {'pelvis': .5, 'thigh_' + sd: .5}; ax = [np.cross(Z, o), Z, o]; b.wear(*wd.rbox(p + o * .020 - Z * .105, ax, (.060, .17, .030), .010, 5), slot, layer=False, hemmed=False, own=own); b.wear(*wd.rbox(p + o * .030 - Z * .06, ax, (.066, .022, .022), .004, 3), metal, layer=False, hemmed=False, own=own); wrench(b, p + o * .020 - Z * .035, o, Z + ax[0] * .08, .14, steel, own); lathe(b, p + o * .022 + ax[0] * .018 - Z * .05, Z, [(.006, 0), (.006, .06), (.009, .062), (.009, .085), (0, .086)], metal, own, 9)


def gem(b, p, n, up, w, h, deep, slot, own, sides=6, table=.18):
    """A cut stone lying on a surface: a long pointed outline, a belt, two rows of slanted faces and a small flat table on top."""
    n = unit(np.asarray(n, float)); up = unit(np.asarray(up, float) - n * (np.asarray(up, float) @ n)); x = np.cross(up, n); k = sides; a = np.arange(k) * 2 * np.pi / k; O = np.stack([np.sin(a) * w / 2 * (1.12 if k == 6 else 1), np.cos(a) * h / 2], 1); O[(np.abs(O[:, 1]) < h * .45), 1] *= .62 / .5; j = lambda i: (i + 1) % k
    at = lambda Q, s, z: p + (x[None] * Q[:, :1] + up[None] * Q[:, 1:]) * s + n * z; M = (O + np.roll(O, -1, 0)) / 2; V = np.concatenate([at(O, 1, -.004), at(O, 1, deep * .28), at(M, .80, deep * .74), at(O, table, deep)])
    facets(b, V, [(i, j(i), k + j(i), k + i) for i in range(k)] + [(k + i, k + j(i), 2 * k + i) for i in range(k)] + [(2 * k + i, k + j(i), 2 * k + j(i)) for i in range(k)] + [(3 * k + i, 2 * k + i, 3 * k + j(i)) for i in range(k)] + [(3 * k + j(i), 2 * k + i, 2 * k + j(i)) for i in range(k)] + [tuple(range(3 * k, 4 * k))], slot, own, np.concatenate([np.zeros(k), np.full(k, .15), np.full(k, .55), np.full(k, .95)]), min(.0028, w * .05))
