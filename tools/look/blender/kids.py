"""Look Revamp children: four dressed town children and Luma, the daughter of the hero, for the game's own child rig.

blender --background --factory-startup -t 4 --python kids.py -- <folder for .bytes> <folder for face .jpg> <preview folder> [names]

kidhead.py makes the heads and hands, kidhair.py the hair, kidtailor.py the clothes, kidpreview.py the pictures.
One child is one file, kids_<name>.bytes (LKK1), all in real metres in the space of the rig (left is -x, front +z, y up):
"LKK1", rig scale, tone (3), hair (3), what the clothes cover (flags of LookKidsRules.KidCover), the 17 joints as sewn, slot names, levels; per level: points, cloth, skin and hair index counts, points of 40
bytes (place 3f, normal 4 sbyte, tangent 4 sbyte with the sign, map 2f, colour 4, four bones, four weights), 16 bit indices.
The bones are numbers of the rig (Hips 0 to Foot.R 16). The picture of the skin is Look/Faces/face_kids_<name>.jpg.
All shapes, clothes and hair are original work of these scripts; the heads start from the free (CC0) MakeHuman base mesh.
"""
import math, os, struct, sys, time, traceback
sys.path.append(os.path.dirname(os.path.abspath(__file__))); sys.path.append('C:/games/NeonSyndicate_LookRevamp/tools/look/blender')
import addon_utils, bpy
import numpy as np
from mathutils import Vector
from mathutils.kdtree import KDTree
import kidhair, kidhead, kidpreview as kp, kidtailor
from faces import SIZE, mesh_of
from wardrobe import border, dec, normals, tris, unit
from kidtailor import NAMES, SPREAD, step, tree

ARGS = sys.argv[sys.argv.index('--') + 1:]
HAIRCUT = dict(wren='braids', tam='cropped', isa='puffs', bram='tousled', luma='bun')
GIRL = dict(wren=True, tam=False, isa=True, bram=False, luma=True)
# the first of the dyes each child can wear; the others are in LookKidsRules.cs
PLAIN = dict(leather=(.40, .28, .18), leather2=(.25, .18, .13), linen=(.72, .66, .56), metal=(.66, .55, .36))
DYES = dict(
    wren=dict(PLAIN, denim=(.36, .31, .27), cloth=(.36, .42, .33), cloth2=(.58, .49, .35), scarf=(.53, .30, .25), crystal=(.40, .80, .92)),
    tam=dict(PLAIN, denim=(.33, .30, .29), cloth=(.35, .39, .43), cloth2=(.55, .47, .35), scarf=(.58, .41, .24), coat=(.40, .33, .27), crystal=(.95, .66, .34)),
    isa=dict(PLAIN, denim=(.31, .29, .30), cloth=(.50, .34, .23), cloth2=(.64, .57, .44), scarf=(.28, .40, .43), crystal=(.66, .56, .94)),
    bram=dict(PLAIN, denim=(.37, .34, .29), vest=(.34, .37, .29), scarf=(.50, .28, .22), crystal=(.42, .84, .70)),
    luma=dict(PLAIN, denim=(.33, .29, .26), cloth=(.50, .25, .20), cloth2=(.60, .53, .41), coat=(.17, .22, .33), scarf=(.17, .35, .55), crystal=(.28, .86, .80)))
CLOTH = dict(wren=(4180, 1160), tam=(6300, 1500), isa=(5480, 1360), bram=(5600, 1500), luma=(4720, 1450)); SKIN = dict(wren=.35, tam=.40, isa=.36, bram=.40, luma=.42); HANDS, FAR = .15, .11
# what the clothes have to close in, all round (LookKidsRules.Zones): flag, from joint, to joint, between these shares of the way
ZONES = ((1, 2, 3, 0, .55), (2, 0, 2, .2, 1), (4, 0, 11, 0, 1), (4, 0, 14, 0, 1), (8, 5, 6, .1, 1), (8, 8, 9, .1, 1), (16, 6, 7, 0, .8), (16, 9, 10, 0, .8), (32, 11, 12, .1, 1), (32, 14, 15, .1, 1), (64, 12, 13, 0, .95), (64, 15, 16, 0, .95), (128, 13, None, 0, 1), (128, 16, None, 0, 1)); CLOSED = .985


def rig(P): return np.stack([-P[..., 0], P[..., 2], -P[..., 1]], -1)


def split(P, N, T, U, C, W):
    """Corners that share a point and a place on the map become one vertex; tangents follow the map."""
    key = np.concatenate([T.reshape(-1, 1), np.round(U.reshape(-1, 2) * 8192).astype(int)], 1); u, first, inv = np.unique(key, axis=0, return_index=True, return_inverse=True); v, inv = u[:, 0], inv.reshape(-1, 3); uv = U.reshape(-1, 2)[first]; G, M = P[v], N[v]; e1, e2 = G[inv[:, 1]] - G[inv[:, 0]], G[inv[:, 2]] - G[inv[:, 0]]; d1, d2 = uv[inv[:, 1]] - uv[inv[:, 0]], uv[inv[:, 2]] - uv[inv[:, 0]]; det = d1[:, 0] * d2[:, 1] - d2[:, 0] * d1[:, 1]; det = np.where(np.abs(det) < 1e-12, 1e-12, det)[:, None]
    tg, bt = (e1 * d2[:, 1:] - e2 * d1[:, 1:]) / det, (e2 * d1[:, :1] - e1 * d2[:, :1]) / det; TG, BT = np.zeros_like(G), np.zeros_like(G); [np.add.at(TG, inv[:, i], unit(tg)) for i in range(3)]; [np.add.at(BT, inv[:, i], unit(bt)) for i in range(3)]; TG = unit(TG - M * (TG * M).sum(1, keepdims=True)); sign = np.where((np.cross(M, TG) * BT).sum(1) < 0, -1., 1.); return G, M, np.concatenate([TG, sign[:, None]], 1), uv, C[v], inv, W[v]


def thin(P, T, U, ratio, keepers=None):
    """Fewer triangles; the map stays, points of the keepers' weight stay denser."""
    me = bpy.data.meshes.new('t'); me.from_pydata(P.tolist(), [], T.tolist()); me.uv_layers.new(name='u').data.foreach_set('uv', U.reshape(-1)); ob = bpy.data.objects.new('t', me); bpy.context.scene.collection.objects.link(ob); m = ob.modifiers.new('d', 'DECIMATE'); m.ratio = ratio; m.use_collapse_triangulate = True
    if keepers is not None:
        g = ob.vertex_groups.new(name='k'); [g.add([i], float(w), 'REPLACE') for i, w in enumerate(keepers) if w > .01]; m.vertex_group = 'k'; m.invert_vertex_group = True; m.vertex_group_factor = 1.
    r = mesh_of(ob); bpy.data.objects.remove(ob, do_unlink=True); return r


def nearest(P, Q): k = KDTree(len(P)); [k.insert(p, i) for i, p in enumerate(P)]; k.balance(); return np.array([k.find(Vector(q))[1] for q in Q])


class Child:
    def __init__(s, name, folder):
        s.name = name; s.h = kidhead.KidHead(name); s.r = kidhair.Hair(s.h, HAIRCUT[name]); s.k = s.h.rig; b = s.b = kidtailor.Kid(s.h, GIRL[name], .06 if s.h.spec['age'] > .15 else 0.); b.ends = [(p / s.k, d, g) for p, d, g in getattr(s.r, 'ends', [])]; b.headlayers = [kidtailor.tree((s.r.capV / s.k, s.r.capF))]; b.flesh = None; b.lay = s.lay
        kidtailor.OUTFITS[name](b); worn = [(v, f) for v, f, hem, own, *_ in b.out.get('coat', []) if own == 'Head']
        if worn: s.r.under(*[x for x in kidtailor.join(*[(v * s.k, f) for v, f in worn])])
        s.slots, cloth = b.finish(os.path.join(folder, 'tmp_%s.lkw' % name), CLOTH[name]); s.levels = [s.level(cloth[i], i) for i in (0, 1)]

    def lay(s):
        """Braids come to lie on what is worn so far."""
        t = tree(*[(v, f) for q in s.b.out.values() for v, f, hem, own, *_ in q if own != 'Head']); hit = lambda x, z: (lambda q: None if q is None else q[1] * s.k)(t.ray_cast(Vector((x / s.k, -.9, z / s.k)), Vector((0, 1, 0)), .95)[0])
        s.r.lay(hit); s.b.ends = [(p / s.k, d, g) for p, d, g in s.r.ends]

    def bodyweights(s, P):
        """Head and neck as the form has them."""
        return s.b.spine(P / s.k)

    def level(s, cloth, far):
        h = s.h; P, N, C, F, W = cloth; P = P * s.k; out = [[(P, N, np.zeros((len(P), 4)), np.zeros((len(P), 2)), C, F, W)], [], []]; allc = kidtailor.tree((P, F))
        # the skin: nothing under the cap of hair or deep in the collar is kept
        T, U = h.T, h.A; mid = h.P[T].mean(1); nn = unit(h.N[T].mean(1)); hid = (h.scalp(h.P[T]) > .9).all(1) & ~h.earof[T].any(1) if s.r is not None else 0; hid = hid & np.array([s.r.tree.ray_cast(Vector(m), Vector(n), .03)[0] is not None for m, n in zip(mid, nn)]); low = mid[:, 2] < h.chin - .012
        for i in np.flatnonzero(low): hid[i] = allc.ray_cast(Vector(mid[i] + nn[i] * .001), Vector(nn[i]), .06)[0] is not None and mid[i, 2] < h.chin - .075 * s.k / .68 + .30 * (mid[i, 1] - h.c[1])
        # the mouth of this look never opens: what lies behind the lips is left out and the lips are joined
        ax, az = np.abs(mid[:, 0]), np.abs(mid[:, 2] - h.mouth)
        behind = lambda i, d: h.tree.ray_cast(Vector(mid[i] + np.array(d) * .0004), Vector(d), .05)[0] is not None
        for i in np.flatnonzero((ax < .036) & (az < .014)): hid[i] |= behind(i, (0, -1., 0))
        for i in np.flatnonzero((ax > .020) & (ax < .056) & (az < .032) & (mid[:, 1] < h.c[1])): hid[i] |= behind(i, (0, -1., 0)) and behind(i, (np.sign(mid[i, 0]), 0, 0)) and behind(i, (0, 0, -1.))
        hid = hid | h.gorge; T, U = T[~hid], U[~hid]
        if True:
            e = np.unique(border(T)); e = e[(np.abs(h.P[e, 0]) < .036) & (np.abs(h.P[e, 2] - h.mouth) < .014)]; m = np.arange(len(h.P)); up = e[h.N[e, 2] < 0]; dn = e[h.N[e, 2] >= 0]; PP = h.P.copy(); k = KDTree(max(len(dn), 1)); [k.insert(h.P[i], int(i)) for i in dn]; k.balance()
            for i in up:
                _, j, d = k.find(h.P[i])
                if j is not None and d < .0065: m[i] = j; PP[j] = (h.P[i] * .5 + h.P[j] * .5) if d > 1e-9 else h.P[j]
            T = m[T]; ok = (T[:, 0] != T[:, 1]) & (T[:, 1] != T[:, 2]) & (T[:, 2] != T[:, 0]); T, U = T[ok], U[ok]
        ear = h.earof.astype(float); face = np.clip(1 - np.linalg.norm((h.P - [0, h.E[0][:, 1].min(), h.eyez - .025]) / [.045, .06, .055], axis=1), 0, 1) ** .5; lip = np.exp(-(((h.P[:, 0]) / .026) ** 4 + ((h.P[:, 2] - h.mouth) / .010) ** 4)); jaw = np.clip(1 - np.linalg.norm((h.P - [0, h.E[0][:, 1].min(), h.chin + .012]) / [.046, .06, .032], axis=1), 0, 1) ** .5 * .55; face = np.maximum(np.maximum(face * .9, jaw), lip * (h.P[:, 1] < h.c[1])); keepers = np.clip(face * (1 - ear) + ear * .20, 0, 1); P2, T2, U2 = thin(PP, T, U, FAR if far else SKIN[s.name], keepers if not far else None); P2 = kidtailor.snap(P2, tree((PP, T)), .0012 if not far else .003); at = nearest(h.P, P2); N2 = normals(P2, T2); N2 = np.where((N2 * h.N[at]).sum(1, keepdims=True) < 0, -N2, N2); N2 = unit(N2 * .15 + h.N[at] * .85)
        out[1].append(split(P2, N2, T2, U2, np.stack([np.maximum(1 - (1 - h.ao[at]) * .52, .62 + .18 * step(h.chin - .012, h.chin + .014, P2[:, 2]) * step(h.c[1] + .012, h.c[1] - .012, P2[:, 1])) * (1 - step(h.chin + .014, h.chin - .004, P2[:, 2]) * (1 - np.clip(.35 + .65 * h.form[at], 0, 1))), 0 * at, h.lips[at] * (.15 if far else .22), np.clip(.45 + .55 * h.form[at], 0, .97)], 1), s.bodyweights(P2)))
        # the eyes: only the part that the lids can show
        EV, EF, EU = h.E; k = EV[EF].mean(1)[:, 1] < np.median(EV[:, 1]) + .005; P2, T2, U2 = thin(EV, EF[k], EU[k], .10 if far else .34); at = nearest(EV, P2); EN = h.EN[at]; g = normals(P2, T2); g = np.where(g[:, 1:2] > 0, -g, g); EN = unit(np.where(np.linalg.norm(EN, axis=1, keepdims=True) < .5, g, EN)); topl = np.clip((P2[:, 2] - h.eyez) / (.008 * h.k), 0, 1); W2 = np.zeros((len(P2), len(NAMES))); W2[:, 4] = 1; out[1].append(split(P2, EN, T2, h.eatlas(U2), np.stack([(.46 + .54 * h.eao[at]) * (1 - .32 * topl), 0 * at + 1., 0 * at, 0 * at + 1.], 1), W2))
        # the hands, turned into the spread of the arm
        P2, T2, U2 = thin(h.HV, h.HF, h.HA, .035 if far else HANDS); at = nearest(h.HV, P2); N2 = unit(normals(P2, T2) * .4 + h.HN[at] * .6); a = math.radians(SPREAD)
        for m, i in ((1, 7), (-1, 10)):
            R = np.array([[math.cos(a), 0, -m * math.sin(a)], [0, 1, 0], [m * math.sin(a), 0, math.cos(a)]]); mir = np.array([m, 1, 1.]); Q = (P2 * mir) @ R.T + s.b.rest[i] * s.k; M = (N2 * mir) @ R.T; W2 = np.zeros((len(Q), len(NAMES))); W2[:, i] = 1; shade = .55 + .45 * step(.004, .030, -P2[:, 2]); out[1].append(split(Q, M, T2 if m > 0 else T2[:, ::-1], U2 if m > 0 else U2[:, ::-1], np.stack([shade, 0 * at, 0 * at, 0 * at + 1.], 1), W2))
        P2, N2, T3, uv, C2, F2, soft = s.r.mesh(far); W2 = np.zeros((len(P2), len(NAMES))); W2[:, 4] = 1 - soft; W2[:, 2] = soft; out[2].append((P2, N2, np.concatenate([T3, np.ones((len(P2), 1))], 1), uv, C2, F2, W2))
        o = 0; res = []; tri = []
        for kind in out:
            fs = []
            for p in kind: res.append(p); fs.append(p[5] + o); o += len(p[0])
            tri.append(np.concatenate(fs))
        L = [np.concatenate([p[i] for p in res]) for i in (0, 1, 2, 3, 4)] + [np.concatenate([p[6] for p in res]), tri]; print('LEVEL %s %d: %d points (cloth %d, skin and hands %d, hair %d), %d triangles' % (s.name, far, len(L[0]), len(P), sum(len(p[0]) for p in out[1]), len(P2), sum(map(len, tri))), flush=True); return L

    def cover(s):
        """Looks from inside every part of the body to all sides: the flags of the parts that are closed in cloth, in both levels."""
        J = rig(s.b.rest * s.k); flags = 255
        for l, (P, _, _, _, _, _, tri) in enumerate(s.levels):
            t = tree((rig(P), tri[0])); say = []
            for flag, a, b, f0, f1 in ZONES:
                A = J[a]; B = J[b] if b is not None else None
                if B is None: A, B, n = A + [0, .012, 0], A + [0, -.004, A[1] * 2.2], 5
                else: A, B, n = A + (B - A) * f0, A + (B - A) * f1, 6
                d = unit(B - A); u = unit(np.cross(d, [0, 1., 0] if abs(d[1]) < .8 else [0, 0, 1.])); v = np.cross(d, u); hit = 0
                for i in range(n):
                    o = A + (B - A) * i / (n - 1)
                    for k in range(24): g = (k + .5 * (i & 1)) * math.pi / 12; hit += t.ray_cast(Vector(o), Vector(u * math.cos(g) + v * math.sin(g)), .6)[0] is not None
                share = hit / (n * 24); say.append('%d:%.3f' % (flag, share)); flags &= 255 if share >= CLOSED else 255 - flag
            print('COVER %s level %d %s' % (s.name, l, ' '.join(say)), flush=True)
        print('COVER %s flags %d %s' % (s.name, flags, 'ALL CLOSED' if flags == 255 else 'SOMETHING IS OPEN')); return flags

    def write(s, folder, pictures):
        ws = lambda x: struct.pack('<i', len(x)) + x.encode(); h = s.h; buf = b'LKK1' + struct.pack('<7f', s.k, *h.tone, *h.spec['hair']) + struct.pack('<i', s.cover()) + rig(s.b.rest * s.k).astype('<f4').tobytes() + struct.pack('<i', len(s.slots)) + b''.join(ws(x) for x in s.slots) + struct.pack('<i', len(s.levels))
        for P, N, T, uv, C, W, tri in s.levels:
            assert len(P) < 65536; top = np.argsort(-W, 1)[:, :4]; w = np.take_along_axis(W, top, 1); w /= np.maximum(w.sum(1, keepdims=True), 1e-9); q = np.floor(w * 255 + .5).astype(int); q[:, 0] += 255 - q.sum(1); a = np.zeros(len(P), dtype=[('p', '<f4', 3), ('n', 'i1', 4), ('t', 'i1', 4), ('u', '<f4', 2), ('c', 'u1', 4), ('i', 'u1', 4), ('w', 'u1', 4)]); a['p'] = rig(P); a['n'][:, :3] = np.round(unit(rig(N)) * 127); a['t'][:, :3] = np.round(unit(rig(T[:, :3]) + 1e-9) * 127); a['t'][:, 3] = np.where(T[:, 3] < 0, 127, -127); a['u'] = uv; a['c'] = np.round(np.clip(C, 0, 1) * 255); a['i'] = top; a['w'] = np.clip(q, 0, 255)
            buf += struct.pack('<4i', len(P), *[len(f) * 3 for f in tri]) + a.tobytes() + b''.join(f[:, ::-1].astype('<u2').tobytes() for f in tri)
        path = os.path.join(folder, 'kids_%s.bytes' % s.name); open(path, 'wb').write(buf); im = bpy.data.images.new('face_kids_' + s.name, SIZE, SIZE); im.pixels.foreach_set(np.concatenate([h.pic, np.ones((SIZE, SIZE, 1))], 2).astype('f4').ravel()); im.filepath_raw = os.path.join(pictures, 'face_kids_%s.jpg' % s.name); im.file_format = 'JPEG'; im.save(quality=92); s.picture = im; print('SAVED %s %d kb, picture %d kb' % (path, len(buf) // 1024, os.path.getsize(im.filepath_raw) // 1024), flush=True)

    # ------------------------------------------------------------ poses for the pictures

    def pose(s, level, turns):
        """The mesh as the rig of the game would bend it. turns: bone number -> (x, y, z) degrees in canonical axes."""
        P, N, T, uv, C, W, tri = s.levels[level]; J = s.b.rest * s.k; par = (-1, 0, 1, 2, 3, 2, 5, 6, 2, 8, 9, 0, 11, 12, 0, 14, 15); a = math.radians(SPREAD); Q = np.zeros_like(P); M = np.zeros_like(N); R = []; X = []; down = {i: (1 if i < 8 else -1) for i in range(5, 11)}; J0 = J.copy()
        for m, r in ((1, (5, 6, 7)), (-1, (8, 9, 10))): J0[r[1]] = J0[r[0]] - [0, 0, .29 * s.k]; J0[r[2]] = J0[r[1]] - [0, 0, .26 * s.k]
        def rot(v): x, y, z = np.radians(v); cx, sx, cy, sy, cz, sz = math.cos(x), math.sin(x), math.cos(y), math.sin(y), math.cos(z), math.sin(z); return np.array([[cz, -sz, 0], [sz, cz, 0], [0, 0, 1]]) @ np.array([[cy, 0, sy], [0, 1, 0], [-sy, 0, cy]]) @ np.array([[1, 0, 0], [0, cx, -sx], [0, sx, cx]])
        for i in range(17):
            l = rot(turns.get(i, (0, 0, 0))); p = par[i]; R.append(l if p < 0 else R[p] @ l); X.append(J0[i] + np.array(turns.get('move', (0, 0, 0))) if p < 0 else X[p] + R[p] @ (J0[i] - J0[p])); B = np.eye(3)
            if i in down: m = down[i]; B = np.array([[math.cos(a), 0, m * math.sin(a)], [0, 1, 0], [-m * math.sin(a), 0, math.cos(a)]])
            Q += W[:, i:i + 1] * ((P - J[i]) @ (R[i] @ B).T + X[i]); M += W[:, i:i + 1] * (N @ (R[i] @ B).T)
        return Q, unit(M), T, uv, C, tri

    def draw(s, turns, at=(0, 0), face=0., level=0, name=''):
        P, N, T, uv, C, tri = s.pose(level, turns); sh = np.array([at[0], 0, at[1]]); Q = kp.turn(P, face) + sh; M = kp.turn(N, face); rest = s.levels[level][0]
        def part(f): u, j = np.unique(f, return_inverse=True); return u, j.reshape(-1, 3)
        kp.cloth(Q, M, tri[0], C, rest, s.slots, DYES[s.name], s.name + name); u, f = part(tri[1]); kp.skin(Q[u], M[u], f, uv[u], C[u], s.picture); u, f = part(tri[2]); kp.hair(Q[u], M[u], f, uv[u], C[u], s.h.spec['hair'])


STAND = {5: (0, -7, 0), 8: (0, 7, 0), 6: (-9, 0, 0), 9: (-9, 0, 0)}
WALK = {5: (26, -8, 0), 8: (-24, 8, 0), 6: (-16, 0, 0), 9: (-26, 0, 0), 11: (-26, 0, 0), 14: (22, 0, 0), 12: (10, 0, 0), 15: (24, 0, 0), 16: (-8, 0, 0)}
SIT = {11: (-82, 0, 0), 14: (-82, 0, 0), 12: (84, 0, 0), 15: (84, 0, 0), 5: (-24, -8, 0), 8: (-24, 8, 0), 6: (-42, 0, 0), 9: (-42, 0, 0)}
WAVE = {5: (0, -7, 0), 6: (-9, 0, 0), 8: (0, 128, 0), 9: (0, 38, 0), 4: (0, 0, -8)}


def sheets(kids, folder):
    """Front, side and back of every child, the poses, and the row of all four."""
    for c in kids:
        kp.scene(72); [c.draw(STAND, (i * .62, 0), a) for i, a in enumerate((-14, 78, 180))]; high = c.k * 1.93; kp.lights((.62, 0, .7)); kp.floor(); kp.shoot(os.path.join(folder, 'kids_%s_sides.png' % c.name), (.62, 0, high / 2 - .02), 1.86, high + .08, 760)
        kp.scene(56); [c.draw(p, (i * .74, 0 if n != 'sit' else -.40 * c.k), a, name=n) for i, (n, p, a) in enumerate((('walk', WALK, -58), ('sit', SIT, -40), ('wave', WAVE, -10)))]; kp.lights((.74, 0, .7)); kp.floor(-.42 * c.k if False else 0.); kp.shoot(os.path.join(folder, 'kids_%s_poses.png' % c.name), (.74, 0, high / 2 - .02), 2.2, high + .12, 640)
    kp.scene(72); n = len(kids); [c.draw(STAND, (i * .56, 0), -12 + 6 * i, name='r') for i, c in enumerate(kids)]; kp.lights((.28 * (n - 1), 0, .7), 1.2); kp.floor(); kp.shoot(os.path.join(folder, 'kids_row.png'), (.28 * (n - 1), 0, .72), .56 * n + .1, 1.56, 760)
    kp.scene(72); [c.draw(STAND, (i * .44, -c.h.eyez), -12 + 6 * i, name='c') for i, c in enumerate(kids)]; kp.lights((.22 * (n - 1), 0, .0), .8); kp.shoot(os.path.join(folder, 'kids_faces.png'), (.22 * (n - 1), 0, -.06), .44 * n, .50, 1050 if n > 1 else 1900)
    kp.scene(48); [c.draw(STAND, (i * .56, 0), -12 + 6 * i, 1, name='f') for i, c in enumerate(kids)]; kp.lights((.28 * (n - 1), 0, .7), 1.2); kp.floor(); kp.shoot(os.path.join(folder, 'kids_far.png'), (.28 * (n - 1), 0, .72), .56 * n + .1, 1.56, 420)


if __name__ == '__main__':
    out, pictures, shots = ARGS[:3]; names = ARGS[3:] or list(kidhead.KIDS); [os.makedirs(x, exist_ok=True) for x in (out, pictures, shots)]; bpy.context.preferences.use_preferences_save = False; addon_utils.enable('bl_ext.blender_org.mpfb', default_set=True, persistent=False); t0 = time.time(); kids = []; tmp = bpy.app.tempdir
    for n in names:
        try: c = Child(n, tmp); c.write(out, pictures); kids.append(c); print('DONE %s %.0f s' % (n, time.time() - t0), flush=True)
        except Exception: traceback.print_exc(); print('FAILED', n, flush=True)
    if kids and not os.environ.get('LOOK_NOSHEETS'): sheets(kids, shots)
