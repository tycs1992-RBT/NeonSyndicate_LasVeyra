"""Look Revamp, hand moves: the ECHO HANDS. A left hand with a forearm stump as one crystal sculpture, 1 unit long from the
wrist to the tip of the middle finger, in five poses (hand_fist, hand_palm, hand_spread, hand_claw, hand_grip). The game
throws them out of Malik's real hand, as big as it needs, and breaks them piece by piece.

blender -b --factory-startup -t 4 -P hand_echo.py -- <folder for .bytes> <folder for pictures or -> [+lib=<folder of kitlib.py>] [fist palm ...]

Axes while modelling: +y the fingers, +z the back of the hand, +x the thumb (it is a LEFT hand), the wrist at 0. kitlib
writes Unity axes: fingers +Z, back of the hand +Y, thumb +X. The code mirrors x for the right hand.
Every crystal is a closed body of its own. Corner colour: red shade, green edge wear, blue the piece number
((number + 0.5) / 64, the same for every corner of one piece), alpha 0.75 at the stump to 1.0 at the fingertips.
Slots: crystal (the body) and hot (the light in the gaps: one gem in every joint, a slab inside the palm and the stump).
"""
import sys
sys.dont_write_bytecode = True
import bpy, os, math
import numpy as np
from mathutils import Vector
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
for q in sys.argv:
    if q.startswith('+lib='): sys.path.insert(0, q[5:])
import kitlib

A = lambda *v: np.array(v, float)
U = lambda v: np.asarray(v, float) / max(1e-9, np.linalg.norm(v))
PIECES = 64.
X, Y, Z = A(1, 0, 0), A(0, 1, 0), A(0, 0, 1)
# how a crystal is cut across: a wide flat table with bevels, or (fingers) a ridge down the back; fewer sides far away
CUT = {(8, False): [(1, .36), (.60, 1), (-.60, 1), (-1, .36), (-1, -.36), (-.60, -1), (.60, -1), (1, -.36)],
       (8, True): [(1, .12), (.70, .74), (0, 1), (-.70, .74), (-1, .12), (-.74, -.82), (0, -1), (.74, -.82)],
       (6, False): [(1, 0), (.56, 1), (-.56, 1), (-1, 0), (-.56, -1), (.56, -1)], (4, False): [(1, 1), (-1, 1), (-1, -1), (1, -1)]}

# knuckle (x, y), the three bone lengths, width and height of the first bone: index, middle, ring, little finger
FINGERS = [(A(.212, .520, 0), (.190, .125, .105), .138, .112), (A(.072, .540, 0), (.205, .140, .115), .142, .116),
           (A(-.068, .515, 0), (.190, .130, .110), .134, .110), (A(-.198, .470, 0), (.150, .100, .090), .120, .100)]
D = math.pi / 180
# per pose: splay of the four fingers (degrees towards the thumb), the three bends, the thumb as four points, the thumb's back
POSES = {
    'palm': dict(splay=(5, 0, -5, -10), bend=(4, 5, 4), thumb=[(0.175, 0.080, -0.030), (0.326, 0.263, -0.079), (0.403, 0.414, -0.096), (0.455, 0.555, -0.096)], up=(.6, -.25, .75)),
    'spread': dict(splay=(19, 3, -14, -33), bend=(-7, 3, 2), thumb=[(0.175, 0.080, -0.030), (0.379, 0.200, -0.066), (0.524, 0.288, -0.075), (0.644, 0.378, -0.068)], up=(.25, -.5, .8)),
    'claw': dict(splay=(16, 3, -12, -27), bend=(-14, 62, 58), thumb=[(0.175, 0.080, -0.030), (0.355, 0.212, -0.114), (0.449, 0.323, -0.199), (0.434, 0.413, -0.319)], up=(.7, -.3, .6)),
    'fist': dict(splay=(1, 0, -1, -2), bend=(86, 100, 76), thumb=[(0.195, 0.100, -0.050), (0.290, 0.300, -0.160), (0.220, 0.445, -0.265), (0.085, 0.505, -0.290)], up=(.5, .6, -.6)),
    'grip': dict(splay=(8, 1, -6, -15), bend=(30, 50, 32), thumb=[(0.195, 0.100, -0.050), (0.265, 0.140, -0.270), (0.245, 0.220, -0.470), (0.175, 0.360, -0.580)], up=(.6, -.75, -.2)),
}


class Hand:
    def __init__(s, k): s.k = k; s.lod = k.lod; s.count = 0

    def crystal(s, slot, num, a, b, up, w, h, t=(0., 1.), small=False, point=.5, w1=None, jag=.09, keep=2, ridge=False):
        """one cut crystal from a to b: a prism with cut ends, w wide, h high. num is its piece number. t: how far along the
        hand it lies (0 the stump, 1 the fingertips) at a and b."""
        g = np.random.default_rng(900 + num); J = 1 + g.uniform(-jag, jag, (6, 10)); SL = g.uniform(-.035, .035, (6, 10)); tw = g.normal(0, .06)
        if s.lod > keep or (s.lod == 2 and small): return
        a, b = np.asarray(a, float), np.asarray(b, float); d = U(b - a); L = np.linalg.norm(b - a); up = np.asarray(up, float); up = U(up - d * (up @ d)); side = np.cross(d, up)
        n = (8, 6, 4)[s.lod]; rings = ([(0, point), (.12, .96), (.5, 1.04), (.88, .92), (1, point * .9)], [(0, point * 1.1), (.5, 1.03), (1, point)], [(0, .92), (1, .8)])[s.lod]
        w1 = w if w1 is None else w1; V = []; al = []; PR = np.array(CUT[(n, ridge and n == 8)], float)
        for i, (f, q) in enumerate(rings):
            ww = (w + (w1 - w) * f) * .5 * q; hh = h * .5 * q; jj = J[i, :n] if s.lod < 2 else np.ones(n); c, q = math.cos(tw * f), math.sin(tw * f); ca, sa = PR[:, 0] * c - PR[:, 1] * q * h / w, PR[:, 1] * c + PR[:, 0] * q * w / h; k = 1.
            sl = SL[i, :n] * L if (0 < i < len(rings) - 1 and s.lod == 0) else 0.
            V += list(a + d * (L * f) + (side * (ca * k * ww * jj)[:, None] + up * (sa * k * hh * jj)[:, None]) + d * np.reshape(sl, (-1, 1)))
            al += [t[0] + (t[1] - t[0]) * f] * n
        m = len(rings); F = []
        for i in range(m - 1):
            for q in range(n):
                o, p = i * n + q, i * n + (q + 1) % n
                F += [(o, p, p + n), (o, p + n, o + n)] if (i + q) % 2 else [(o, p, o + n), (p, p + n, o + n)]
        if s.lod == 0:
            V += [a - d * L * .05, b + d * L * .06]; al += [t[0], t[1]]; c0, c1 = len(V) - 2, len(V) - 1
            F += [(q, (q + 1) % n, c0) for q in range(n)] + [((m - 1) * n + q, (m - 1) * n + (q + 1) % n, c1) for q in range(n)]
        else:
            F += [(0, q, q + 1) for q in range(1, n - 1)] + [((m - 1) * n, (m - 1) * n + q, (m - 1) * n + q + 1) for q in range(1, n - 1)]
        V = np.array(V); T = np.array(F); c = V.mean(0); nn = np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]]); bad = (nn * (V[T].mean(1) - c)).sum(1) < 0; T[bad] = T[bad][:, ::-1]
        s.k.add(V, T, (num + .5) / PIECES, False, slot, free=.75 + .25 * np.clip(al, 0, 1)); s.count = max(s.count, num + 1)

    def finger(s, num, mcp, lens, w, h, splay, bend, t0=.5):
        """three bones from the knuckle on; a gem of light lies in every joint. Pieces num to num + 5."""
        d = A(math.sin(splay * D), math.cos(splay * D), 0); up = Z.copy(); side = np.cross(d, up); p = mcp + A(0, 0, -.004); tt = [t0, t0 + .22, t0 + .38, 1.]
        for i in range(3):
            f = bend[i] * D; d, up = d * math.cos(f) - up * math.sin(f), up * math.cos(f) + d * math.sin(f); k = (1, .9, .8)[i]; gap = lens[i] * (.085 if i else .11)
            s.crystal('hot', num + 3 + i, p - side * w * k * .40, p + side * w * k * .40, d, h * k * .62, h * k * .62, (tt[i], tt[i]), small=True, point=.45, keep=1)
            s.crystal('crystal', num + i, p + d * gap, p + d * (lens[i] - (gap * .8 if i < 2 else 0)), up, w * k, h * k, (tt[i], tt[i + 1]), point=(.5, .5, .36)[i], w1=w * k * (.94 if i < 2 else .70), ridge=True)
            p = p + d * lens[i]

    def thumb(s, num, P, up):
        P = [A(*p) for p in P]; ws = (.160, .146, .130); tt = (.34, .52, .66, .78)
        for i in range(3):
            d = U(P[i + 1] - P[i]); L = np.linalg.norm(P[i + 1] - P[i]); u = U(A(*up) - d * (A(*up) @ d)); side = np.cross(d, u)
            if i: s.crystal('hot', num + 3 + i, P[i] - side * ws[i] * .40, P[i] + side * ws[i] * .40, d, ws[i] * .56, ws[i] * .56, (tt[i], tt[i]), small=True, point=.45, keep=1)
            s.crystal('crystal', num + i, P[i] + d * L * (.10 if i else .22), P[i + 1] - d * L * (.07 if i < 2 else 0), u, ws[i], ws[i] * .84, (tt[i], tt[i + 1]), point=(.5, .5, .36)[i], w1=ws[i] * (.92 if i < 2 else .70), ridge=True)

    def palm(s, num):
        """back plates (one for every finger), knuckle stones, three pads on the palm side and the slab of light between"""
        wx = (.138, .048, -.048, -.135)
        for i, (mcp, lens, w, h) in enumerate(FINGERS):
            a = A(wx[i], .035, .024); b = mcp + A(0, -.075, .022); s.crystal('crystal', num + i, a, b, Z, w * .66, .062, (.30, .48), point=.7, w1=w * .98)
            s.crystal('crystal', num + 4 + i, mcp + A(0, -.070, .026), mcp + A(0, .048, .020), Z, w * .86, .074, (.48, .52), small=True, point=.42)
        s.crystal('crystal', num + 8, A(.115, .045, -.048), A(.235, .355, -.052), -Z, .185, .095, (.30, .44), point=.55, w1=.165)       # ball of the thumb
        s.crystal('crystal', num + 9, A(-.105, .040, -.042), A(-.200, .400, -.042), -Z, .150, .078, (.30, .46), point=.55, w1=.125)     # heel on the little finger's side
        s.crystal('crystal', num + 10, A(-.262, .452, -.042), A(.280, .478, -.044), -Z, .160, .074, (.46, .50), point=.55)               # the pad under the knuckles
        s.crystal('crystal', num + 12, A(.010, .090, -.040), A(.012, .420, -.040), -Z, .150, .052, (.32, .46), point=.45, w1=.19)                          # the hollow of the palm
        s.crystal('hot', num + 11, A(0, .030, -.010), A(.004, .500, -.010), Z, .330, .044, (.30, .5), point=.7, w1=.46)

    def stump(s, num):
        """the forearm: six long crystals broken off at different lengths, a rim of shards at the wrist, light inside"""
        g = np.random.default_rng(31)
        for i in range(6):
            an = (i + .5) * math.pi / 3; c, q = math.cos(an), math.sin(an); ln = .20 + .14 * g.random(); o = A(c * .150, 0, q * .074 - .008)
            s.crystal('crystal', num + i, o * 1.22 + A(g.normal(0, .012), -ln, g.normal(0, .010)), o + A(0, .045, 0), A(c * .6, 0, q), .170, .092, (0., .30), small=i % 2 == 1, point=.58, w1=.105, jag=.11)
        for i in range(7):
            an = i * 2 * math.pi / 7 + .2; c, q = math.cos(an), math.sin(an); o = A(c * .205, -.012, q * .105 - .008); out = U(A(c, 0, q * 1.3)); ln = .11 + .07 * g.random()
            s.crystal('crystal', num + 6 + i, o + A(0, -.045, 0) - out * .02, o + out * (ln * .42) + A(0, ln, 0), out, .105, .062, (.22, .32), small=True, point=.34, jag=.14, keep=1)
        s.crystal('hot', num + 13, A(0, -.27, -.008), A(0, .02, -.008), Z, .250, .120, (0., .3), point=.6, w1=.15)


def build(pose):
    def fn(k):
        h = Hand(k); p = POSES[pose]
        for i, (mcp, lens, w, hh) in enumerate(FINGERS): h.finger(i * 6, mcp, lens, w, hh, p['splay'][i], p['bend'])
        h.thumb(24, p['thumb'], p['up']); h.palm(30); h.stump(43)
        fn.count = h.count
    return fn


def check(name, res):
    """every face must look away from the middle of its own piece; every piece is closed and shares no corner"""
    V, T, N, C, sl, names, uv = res[0]; blue = np.round(C[:, 0, 2] * PIECES - .5).astype(int); bad = 0; open_ = 0
    for b in np.unique(blue):
        t = T[blue == b]; v = V[np.unique(t)]; c = v.mean(0); n = np.cross(V[t[:, 1]] - V[t[:, 0]], V[t[:, 2]] - V[t[:, 0]]); bad += int(((n * (V[t].mean(1) - c)).sum(1) < 0).sum())
        e = np.concatenate([t[:, [0, 1]], t[:, [1, 2]], t[:, [2, 0]]]); e.sort(1); u, cnt = np.unique(e, axis=0, return_counts=True); open_ += int((cnt != 2).sum())
    al = C[..., 3]; print('CHECK', name, 'pieces', len(np.unique(blue)), 'faces looking in', bad, 'open edges', open_, 'alpha', al.min().round(2), al.max().round(2), 'size', V.min(0).round(3), V.max(0).round(3), flush=True)


VIEWS = [('back', (0, 0, 1), (0, 1, 0)), ('palm', (0, 0, -1), (0, 1, 0)), ('side', (1, 0, .12), (0, 0, 1)), ('front', (.55, 1, .45), (0, 0, 1))]
TINT = {'crystal': (.05, .42, .50), 'hot': (1., .78, .30)}


def shots(name, res, folder, lod=0, px=360):
    """four sides of one hand against pale stone, with the baked shade"""
    sc = bpy.context.scene
    for o in list(sc.objects): bpy.data.objects.remove(o)
    sc.render.engine = 'BLENDER_WORKBENCH'; sh = sc.display.shading; sh.light = 'STUDIO'; sh.color_type = 'VERTEX'; sh.show_cavity = True; sh.cavity_type = 'WORLD'; sh.show_shadows = False; sh.show_specular_highlight = True
    if sc.world is None: sc.world = bpy.data.worlds.new('w')
    sc.world.color = (.62, .58, .52); sc.render.film_transparent = False; sc.view_settings.view_transform = 'Standard'
    V, T, N, C, sl, names, uv = res[lod]; me = bpy.data.meshes.new(name); me.from_pydata(V.tolist(), [], T.tolist()); me.update()
    a = me.color_attributes.new('Col', 'FLOAT_COLOR', 'CORNER'); base = np.array([TINT[n] for n in names])[sl]; cc = C.reshape(-1, 4); hot = np.repeat(np.array([n == 'hot' for n in names])[sl], 3)
    c = np.ones((len(T) * 3, 4)); c[:, :3] = np.repeat(base, 3, 0) * np.where(hot, 1., (.25 + .95 * cc[:, 0] ** 1.4) * (.7 + .6 * ((cc[:, 2] * 977) % 1)))[:, None]; a.data.foreach_set('color', c.astype(np.float32).ravel())
    o = bpy.data.objects.new(name, me); sc.collection.objects.link(o)
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.type = 'ORTHO'; cam.data.ortho_scale = 1.6; cam.data.clip_end = 100
    sc.render.resolution_x = px; sc.render.resolution_y = px; os.makedirs(folder, exist_ok=True)
    for vn, d, up in VIEWS:
        d = Vector(d).normalized(); z = d; x = Vector(up).cross(z).normalized(); y = z.cross(x)
        from mathutils import Matrix
        cam.matrix_world = Matrix(((x.x, y.x, z.x, .05 + d.x * 20), (x.y, y.y, z.y, .33 + d.y * 20), (x.z, y.z, z.z, -.10 + d.z * 20), (0, 0, 0, 1)))
        sc.render.filepath = os.path.join(folder, '%s_%s%s.png' % (name, vn, '' if lod == 0 else '_lod%d' % lod)); bpy.ops.render.render(write_still=True)


if __name__ == '__main__':
    args = sys.argv[sys.argv.index('--') + 1:]; out = args[0]; pics = None if args[1] == '-' else args[1]; want = [a for a in args[2:] if a in POSES] or list(POSES)
    for pose in want:
        name = 'hand_' + pose; res = kitlib.make(name, build(pose), out, seed=5, ao=.22, samples=20, ground=False); check(name, res)
        if pics:
            shots(name, res, pics, 0); shots(name, res, pics, 2, 360)
