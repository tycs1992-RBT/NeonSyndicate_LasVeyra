"""Look Revamp faces: real heads for the townspeople, the enemies and the elders, on the game's own skeletons.

blender --background --python faces.py -- <file.body> <key> <outfit folder> <mesh out folder> <picture out folder> <preview.png> [name ...]

Every head starts from the free MakeHuman base mesh and its CC0 skins (the MPFB extension must be installed in Blender),
gets an age, a build and features of its own, and is then laid over the old head of the body: a best fit first, then the
neck is drawn onto the old neck, so collars, helmets and hats still fit. Brows, scalp and beard shadow are painted into the
skin picture. Hair, beards, braids and lashes are ribbons of hair that this script grows over the skull: wide ones for the
body of the hair (the shader draws the single hairs in them), thin ones at the hair line and a few loose ones on the outline,
under 6,000 triangles for one head. faces_more.py adds what a face needs at arm's length: shade, blood, lines, brows of
single hairs, eyes that rest somewhere.

The result, face_<key>_<name>.bytes (LKF1): skin tone, hair colour, bones, the outfits it knows, and two levels of detail.
A level holds the skin (position, normal, tangent, map place, colour, weights), its triangles with one bit per outfit that
hides them (under hats and hoods), and the strands (one record per point) with the same bits.
Colour of the skin: r open sky, g eye or glass, b 1 on the lips and about a third where skin shines, a the soft shade under
brow, nose, lip and chin (never above 0.97: a head with a = 1 was made before this). The hair shapes here are original work
of this script.
"""
import bpy, importlib, math, os, struct, sys, time, traceback
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from mathutils.kdtree import KDTree
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
A = sys.argv[sys.argv.index('--') + 1:]
from wardrobe import read, unit, edges, smooth, obj, tris
from faces_more import More, MORE, UNITS

SIZE = int(os.environ.get('LOOK_FACE', '2048'))   # the side of the face picture (the children are made with 1024)
PX = SIZE / 1024.
EDGE = 70      # thin ribbons along the hair line in front of the ears
from faces_more import WIDE
USER = os.path.join(os.environ['APPDATA'], 'Blender Foundation/Blender/5.2/extensions/.user/blender_org/mpfb/data')
CORE = os.path.join(os.environ['APPDATA'], 'Blender Foundation/Blender/5.2/extensions/blender_org/mpfb/data')
C, B_, F_ = dict(caucasian=1., asian=0., african=0.), dict(caucasian=0., asian=0., african=1.), dict(caucasian=0., asian=1., african=0.)
both = lambda n: ('l-' + n, 'r-' + n)

# gender, age (0.5 is 25 years, 1 is 90), muscle, weight; feature targets; skin, eyes, brows; hair colour, hair style, beard
# What ninety years do to the shape of a head: cheeks and temples sink, lids and nose grow heavy, the folds from the nose to
# the mouth cut in, the lips thin out and the neck grows lean. Names the free base does not have are passed over.
OLD = {'cheek-inner-decr': .7, 'cheek-volume-decr': .55, 'cheek-trans-down': .5, 'cheek-bones-incr': .35, 'forehead-temple-decr': .8, 'eye-bag-incr': .6, 'eye-bag-height-incr': .4, 'eye-eyefold-down': .12,
       'eye-height2-decr': .0, 'nose-width2-incr': .35, 'nose-width3-incr': .45, 'nose-point-down': .5, 'nose-scale-vert-incr': .3, 'mouth-laugh-lines-in': .5, 'mouth-upperlip-volume-decr': .6,
       'mouth-lowerlip-volume-decr': .35, 'mouth-angles-down': .06, 'measure-neck-circ-decr': .5, 'chin-jaw-drop-incr': .3}

PEOPLE = {
    'men': dict(
        smith=dict(g=1., age=.63, mus=.85, wt=.68, race=C, skin='middleage_caucasian_male', eye='brown', brow='eyebrow009', hair=(.090, .056, .037), style='mane', beard='full', tint=(.93, .86, .80),
                   t={'head-rectangular': .5, 'nose-width2-incr': .5, 'nose-hump-incr': .35, 'chin-width-incr': .5, 'forehead-trans-forward': .3, 'cheek-bones-incr': .4, 'eye-scale-decr': .25}),
        scholar=dict(g=1., age=.84, mus=.35, wt=.38, race=C, skin='old_caucasian_male', eye='bluegreen', brow='eyebrow008', hair=(.40, .37, .34), style='back', recede=1., beard='', glasses=True, tint=(1., .95, .91),
                     t={'head-oval': .4, 'head-fat-decr': .5, 'nose-scale-vert-incr': .5, 'nose-hump-incr': .5, 'cheek-inner-decr': .5, 'chin-height-incr': .3, 'mouth-upperlip-volume-decr': .4}),
        miner=dict(g=1., age=.56, mus=.7, wt=.48, race=C, skin='young_caucasian_male', eye='blue', brow='eyebrow004', hair=(.155, .095, .058), style='short', beard='stubble', tint=(.96, .88, .81),
                   t={'head-square': .4, 'nose-width1-decr': .3, 'chin-prominent-incr': .4, 'chin-cleft-incr': .5, 'cheek-bones-incr': .5, 'cheek-inner-decr': .3, 'forehead-temple-incr': .2}),
        kofi=dict(g=1., age=.62, mus=.7, wt=.55, race=B_, skin='middleage_african_male', eye='brown', brow='eyebrow004', hair=(.030, .024, .021), style='crop', beard='short', tint=(1.55, 1.50, 1.42),
                  t={'head-oval': .3, 'cheek-bones-incr': .4, 'chin-width-incr': .3, 'nose-width3-incr': .3}),
        jin=dict(g=1., age=.55, mus=.55, wt=.42, race=F_, skin='young_asian_male', eye='brown', brow='eyebrow012', hair=(.032, .026, .024), style='topknot', beard='goatee', tint=(.95, .89, .82),
                 t={'head-invertedtriangular': .3, 'cheek-bones-incr': .5, 'chin-triangle': .3, 'nose-scale-vert-incr': .2}),
        aldric=dict(g=1., age=.97, mus=.3, wt=.36, race=C, skin='old_caucasian_male', eye='brown', brow='eyebrow008', hair=(.50, .49, .47), style='back', recede=1., beard='short', iris=(.085, .15, .23), tint=(1., .93, .88),
                    t=dict(OLD, **{'head-rectangular': .4, 'nose-hump-incr': .6, 'chin-prominent-incr': .3, 'ear-scale-incr': .4})),
        baako=dict(g=1., age=.95, mus=.4, wt=.5, race=B_, skin='old_african_male', eye='brown', brow='eyebrow004', hair=(.44, .43, .42), style='crop', recede=.7, beard='short', tint=(.85, 1.60, 2.40),
                   t=dict(OLD, **{'mouth-angles-up': .45, 'mouth-angles-down': 0., 'cheek-volume-decr': 0., 'cheek-volume-incr': .4, 'head-oval': .3, 'chin-width-incr': .3, 'ear-scale-incr': .3}))),
    'women': dict(
        seller=dict(g=0., age=.63, mus=.45, wt=.66, race=dict(caucasian=.25, asian=.0, african=.75), skin='middleage_african_female', eye='brown', brow='eyebrow001', hair=(.045, .032, .026), style='curls', beard='', tint=(1.60, 1.62, 1.55),
                    t={'mouth-angles-up': .5, 'mouth-laugh-lines-out': .5, 'cheek-volume-incr': .5, 'head-round': .4, 'nose-width3-incr': .2}),
        docker=dict(g=0., age=.52, mus=.65, wt=.45, race=dict(caucasian=.5, asian=.35, african=.15), skin='young_caucasian_female', eye='brown', brow='eyebrow010', hair=(.040, .027, .021), style='messy', beard='', tint=(.82, .70, .60),
                    t={'cheek-bones-incr': .5, 'mouth-lowerlip-volume-incr': .4, 'mouth-upperlip-volume-incr': .3, 'chin-width-incr': .15, 'head-diamond': .2}),
        noble=dict(g=0., age=.80, mus=.4, wt=.42, race=C, skin='old_caucasian_female', eye='ice', brow='eyebrow002', hair=(.47, .45, .43), style='crown', beard='', tint=(1.02, .97, .94),
                   t={'head-oval': .4, 'cheek-bones-incr': .6, 'nose-width1-decr': .4, 'nose-greek-incr': .2, 'chin-prominent-incr': .2, 'mouth-scale-horiz-decr': .2}),
        amara=dict(g=0., age=.48, mus=.5, wt=.45, race=B_, skin='young_african_female', eye='brown', brow='eyebrow001', hair=(.026, .021, .019), style='puff', beard='', tint=(1.45, 1.42, 1.36),
                   t={'head-oval': .4, 'cheek-bones-incr': .5, 'mouth-lowerlip-volume-incr': .2}),
        mei=dict(g=0., age=.68, mus=.45, wt=.5, race=F_, skin='middleage_asian_female', eye='brown', brow='eyebrow006', hair=(.075, .066, .062), style='bun', beard='', tint=(.98, .93, .88),
                 t={'head-round': .3, 'cheek-volume-incr': .2, 'mouth-angles-up': .25}),
        edda=dict(g=0., age=.97, mus=.25, wt=.36, race=C, skin='old_caucasian_female', eye='brown', brow='eyebrow007', hair=(.56, .55, .53), style='bun', beard='', tint=(1.02, .95, .91),
                  iris=(.10, .15, .12), t=dict(OLD, **{'head-oval': .4, 'nose-hump-incr': .3, 'chin-prominent-incr': .3})),
        lien=dict(g=0., age=.95, mus=.3, wt=.44, race=F_, skin='old_asian_female', eye='brown', brow='eyebrow006', hair=(.46, .45, .44), style='bun', beard='', tint=(.98, .92, .86),
                  t=dict(OLD, **{'mouth-angles-up': .45, 'mouth-angles-down': 0., 'cheek-volume-decr': 0., 'cheek-volume-incr': .4, 'head-round': .3, 'cheek-bones-incr': .4}))),
    'heavy': dict(
        bruno=dict(g=1., age=.60, mus=.95, wt=.75, race=C, skin='middleage_caucasian_male', eye='brownlight', brow='eyebrow009', hair=(.085, .055, .038), style='crop', beard='full', tint=(.93, .85, .79),
                   t={'head-square': .6, 'nose-width2-incr': .6, 'nose-hump-incr': .5, 'chin-width-incr': .6, 'forehead-trans-forward': .5}),
        osei=dict(g=1., age=.58, mus=.95, wt=.7, race=B_, skin='middleage_african_male', eye='brown', brow='eyebrow004', hair=(.026, .021, .019), style='crop', beard='short', tint=(1.40, 1.36, 1.30),
                  t={'head-square': .5, 'chin-width-incr': .5, 'cheek-bones-incr': .3})),
    'elder': dict(
        ada=dict(g=0., age=.97, mus=.3, wt=.45, race=C, skin='old_caucasian_female', eye='brown', brow='eyebrow007', hair=(.54, .52, .49), style='bun', beard='', tint=(1.02, .96, .92),
                 iris=(.09, .15, .24), t=dict(OLD, **{'mouth-angles-up': .45, 'mouth-angles-down': 0., 'cheek-volume-decr': 0., 'cheek-volume-incr': .35})),
        noriko=dict(g=0., age=.96, mus=.3, wt=.5, race=F_, skin='old_asian_female', eye='brown', brow='eyebrow007', hair=(.50, .485, .47), style='bun', beard='', tint=(1., .95, .90),
                    t=dict(OLD, **{'head-round': .3, 'cheek-volume-decr': .2}))),
}
SECTIONS = {}


def section(name):
    if not SECTIONS:
        for d in os.listdir(os.path.join(CORE, 'targets')):
            p = os.path.join(CORE, 'targets', d)
            if os.path.isdir(p):
                for f in os.listdir(p):
                    if f.endswith('.target.gz'): SECTIONS[f[:-10]] = os.path.join(p, f)
    return SECTIONS.get(name)


def mesh_of(ob):
    dg = bpy.context.evaluated_depsgraph_get(); me = ob.evaluated_get(dg).data
    V = np.empty(len(me.vertices) * 3); me.vertices.foreach_get('co', V); M = np.array(ob.matrix_world); V = V.reshape(-1, 3) @ M[:3, :3].T + M[:3, 3]
    n = len(me.polygons); s = np.empty(n, int); me.polygons.foreach_get('loop_total', s); o = np.empty(n, int); me.polygons.foreach_get('loop_start', o)
    L = np.empty(len(me.loops), int); me.loops.foreach_get('vertex_index', L); U = np.empty(len(me.loops) * 2); me.uv_layers[0].data.foreach_get('uv', U); U = U.reshape(-1, 2)
    T = np.concatenate([np.stack([o[s >= k + 2], o[s >= k + 2] + k, o[s >= k + 2] + k + 1], 1) for k in range(1, s.max() - 1)])
    return V, L[T], U[T]


def pixels(path):
    im = bpy.data.images.load(path); w, h = im.size; a = np.empty(w * h * im.channels, 'f4'); im.pixels.foreach_get(a); a = a.reshape(h, w, im.channels).astype(np.float64); bpy.data.images.remove(im)
    return a if a.shape[2] == 4 else np.concatenate([a, np.ones((h, w, 1))], 2)


def tap(im, uv):
    h, w = im.shape[:2]; x = np.clip(uv[..., 0], 0, 1) * w - .5; y = np.clip(uv[..., 1], 0, 1) * h - .5; x0 = np.floor(x).astype(int); y0 = np.floor(y).astype(int); fx = (x - x0)[..., None]; fy = (y - y0)[..., None]
    g = lambda a, b: im[np.clip(b, 0, h - 1), np.clip(a, 0, w - 1)]
    return (g(x0, y0) * (1 - fx) + g(x0 + 1, y0) * fx) * (1 - fy) + (g(x0, y0 + 1) * (1 - fx) + g(x0 + 1, y0 + 1) * fx) * fy


def lin(c): c = np.asarray(c, float); return np.where(c <= .04045, c / 12.92, ((np.maximum(c, 0) + .055) / 1.055) ** 2.4)
def srgb(c): c = np.clip(np.asarray(c, float), 0, 1); return np.where(c <= .0031308, c * 12.92, 1.055 * np.maximum(c, 1e-9) ** (1 / 2.4) - .055)
def step(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)


def field_noise(seed, n=64):
    g = np.random.default_rng(seed).random((n, n, n))

    def f(P, k):
        q = np.asarray(P) * k + 1000.; i = np.floor(q).astype(int); t = q - i; t = t * t * (3 - 2 * t); r = 0
        for a in (0, 1):
            for b in (0, 1):
                for c in (0, 1): r = r + g[(i[..., 0] + a) % n, (i[..., 1] + b) % n, (i[..., 2] + c) % n] * np.abs(1 - a - t[..., 0]) * np.abs(1 - b - t[..., 1]) * np.abs(1 - c - t[..., 2])
        return r
    return f


NOISE = field_noise(5)


def covers(folder, key, flip):
    """What the outfits of this body put on the head: the triangles of hats, hoods and helmets, without their old hair."""
    out = {}
    for f in sorted(os.listdir(folder)):
        if not f.startswith(key + '_') or not f.endswith('.bytes') or 'hair' in f: continue
        r = open(os.path.join(folder, f), 'rb').read(); o = 16
        def names(o):
            n = struct.unpack_from('<i', r, o)[0]; o += 4; q = []
            for _ in range(n): k = struct.unpack_from('<i', r, o)[0]; q.append(r[o + 4:o + 4 + k].decode()); o += 4 + k
            return q, o
        _, o = names(o); slots, o = names(o); o += 4; v, t = struct.unpack_from('<ii', r, o); o += 8
        a = np.frombuffer(r, dtype=[('p', '<f4', 3), ('n', 'i1', 4), ('c', 'u1', 4), ('i', 'u1', 4), ('w', 'u1', 4)], count=v, offset=o); T = np.frombuffer(r, '<u2', t * 3, o + v * 28).reshape(-1, 3).astype(int)
        slot = np.clip((a['c'][:, 2] + .5) // 25, 0, 9).astype(int); P = flip(a['p'].astype(float)); hair = slots.index('hair') if 'hair' in slots else -1
        out[f[len(key) + 1:-6]] = (P, T[slot[T[:, 0]] != hair])
    return out


class Head(More):
    noise = staticmethod(NOISE)

    def __init__(s, key, name, spec, old, flip, cover):
        s.key, s.name, s.spec, s.flip, s.rng = key, name, dict(spec, **MORE.get(name, {})), flip, np.random.default_rng(sum(map(ord, name)) * 7)
        s.build(old); s.fit(old); s.region(old); s.marks(); s.shade(); s.paint(); s.hide(cover); s.strands = []; s.kind = []; s.grow(); s.thin(); s.cull(cover)

    # ------------------------------------------------------------ the person

    def build(s, old):
        q = s.spec; hs = importlib.import_module('bl_ext.blender_org.mpfb.services.humanservice').HumanService; ts = importlib.import_module('bl_ext.blender_org.mpfb.services.targetservice').TargetService
        bpy.ops.object.select_all(action='DESELECT'); [bpy.data.objects.remove(o, do_unlink=True) for o in list(bpy.data.objects)]
        m = ts.get_default_macro_info_dict(); m.update(gender=q['g'], age=q['age'], muscle=q['mus'], weight=q['wt'], proportions=.6, height=.5); m['race'] = dict(q['race'])
        b = hs.create_human(mask_helpers=False, detailed_helpers=True, extra_vertex_groups=True, feet_on_ground=True, scale=.1, macro_detail_dict=m)
        for t, w in q['t'].items():
            for n in ([t] if section(t) else both(t)):
                if section(n): ts.load_target(b, section(n), weight=w)
                else: print('NO TARGET', n)
        for t, w in q.get('x', {}).items():
            n = os.path.join(CORE, UNITS, t + '.target.gz')
            if os.path.exists(n): ts.load_target(b, n, weight=w)
            else: print('NO TARGET', t)
        for k in b.data.shape_keys.key_blocks:
            base = k.name.split('.')[0]
        bpy.context.view_layer.update()
        e = hs.add_mhclo_asset(os.path.join(USER, 'eyes/high-poly/high-poly.mhclo'), b, asset_type='Eyes', subdiv_levels=0, material_type='MAKESKIN')
        w = hs.add_mhclo_asset(os.path.join(USER, 'eyebrows', q['brow'], q['brow'] + '.mhclo'), b, asset_type='Eyebrows', subdiv_levels=0, material_type='MAKESKIN')
        s.V, s.F, s.U = mesh_of(b); s.E, s.B = mesh_of(e), mesh_of(w); mid = s.E[2].mean(1); shell = (mid[:, 0] > .86) & (mid[:, 1] < .14); s.E = (s.E[0], s.E[1][~shell], s.E[2][~shell]); g = {x.name: x.index for x in b.vertex_groups}; s.group = {}
        inv = {i: n for n, i in g.items()}; lists = {n: [] for n in g}
        for v in b.data.vertices:
            for x in v.groups:
                if x.weight > .4: lists[inv[x.group]].append(v.index)
        s.group = {n: np.array(l, int) for n, l in lists.items()}
        body = np.zeros(len(s.V), bool); body[s.group['body']] = True; s.F, s.U = s.F[body[s.F].all(1)], s.U[body[s.F].all(1)]
        d = os.path.join(USER, 'skins', q['skin']); s.map = pixels(os.path.join(d, sorted(x for x in os.listdir(d) if x.endswith('.png') and 'normal' not in x.lower())[0]))[..., :3]
        s.eye = pixels(os.path.join(USER, 'eyes/materials', q['eye'] + '_eye.png'))[..., :3]; d = os.path.join(USER, 'eyebrows', q['brow']); s.brow = pixels(os.path.join(d, [x for x in os.listdir(d) if x.endswith('.png')][0]))
        s.lash = [s.V[s.group[n]] for n in s.group if 'eyelashes' in n]; s.lashf = []
        full = mesh_of(b)[1]
        for n in s.group:
            if 'eyelashes' in n: k = np.zeros(len(s.V), bool); k[s.group[n]] = True; s.lashf.append((n, full[k[full].all(1)]))
        s.apex = s.front(); s.look()

    # ------------------------------------------------------------ laying it over the old head

    def fit(s, old):
        V, T, W, names = old; head = W[:, names.index('Head')]; top = head > .6; OV = V[top]; s.old = BVHTree.FromPolygons(V.tolist(), T.tolist()); s.oldW = W; s.names = names
        s.kd = KDTree(len(V)); [s.kd.insert(p, i) for i, p in enumerate(V)]; s.kd.balance()
        full = np.zeros(len(V), bool); full[top] = True; T2 = T[full[T].all(1)]; ob = BVHTree.FromPolygons(V.tolist(), T2.tolist())
        j = s.V[s.group['joint-head']].mean(0) if 'joint-head' in s.group else None; ez = s.E[0][:, 2].mean(); used = np.unique(s.F); hv = used[s.V[used][:, 2] > ez - .105]; P = s.V[hv]; keep = np.abs(P[:, 0]) < .074; P = P[keep]
        scale = 1.; R = np.eye(3); t = np.array([OV[:, 0].mean(), 0, OV[:, 2].max() - P[:, 2].max()]); t[1] = OV[:, 1].min() - P[:, 1].min(); t[0] = 0
        for it in range(50):
            Q = P * scale @ R.T + t; near = [ob.find_nearest(Vector(p)) for p in Q]; d = np.array([n[3] for n in near]); O = np.array([n[0] for n in near]); k = d <= np.quantile(d, .80); a, b = P[k], O[k]; ma, mb = a.mean(0), b.mean(0)
            U, S, Vt = np.linalg.svd((b - mb).T @ (a - ma)); D = np.diag([1, 1, np.sign(np.linalg.det(U @ Vt))]); R = U @ D @ Vt; ang = math.atan2(R[2, 1], R[1, 1]); R = np.array([[1, 0, 0], [0, math.cos(ang), -math.sin(ang)], [0, math.sin(ang), math.cos(ang)]])
            ra = (a - ma) @ R.T; scale = float((ra * (b - mb)).sum() / ((a - ma) ** 2).sum()); t = mb - scale * (ma @ R.T); t[0] = 0
        s.scale = scale; print('FIT %s scale %.3f tilt %.1f middle %.1f mm worst %.1f mm' % (s.name, scale, math.degrees(ang), np.median(d) * 1000, d.max() * 1000)); go = lambda X: X * scale @ R.T + t
        s.V = go(s.V); s.E = (go(s.E[0]),) + s.E[1:]; s.B = (go(s.B[0]),) + s.B[1:]

    def region(s, old):
        V, T, W, names = old; hn = W[:, names.index('Head')] + W[:, names.index('neck_01')]; used = np.unique(s.F); near = np.zeros(len(s.V)); up = s.E[0][:, 2].mean()
        def touch(p):
            q, n, f, d = s.old.find_nearest(Vector(p)); q = np.array(q); a, b, c = V[T[f]]; v0, v1, v2 = b - a, c - a, q - a; d00, d01, d11, d20, d21 = v0 @ v0, v0 @ v1, v1 @ v1, v2 @ v0, v2 @ v1; k = max(d00 * d11 - d01 * d01, 1e-14); y = (d11 * d20 - d01 * d21) / k; z = (d00 * d21 - d01 * d20) / k
            return q, np.array(n), float(hn[T[f]] @ np.array([1 - y - z, y, z]))
        for i in used:
            if s.V[i, 2] > up - .30: near[i] = touch(s.V[i])[2]
        E = np.unique(np.sort(np.concatenate([s.F[:, [0, 1]], s.F[:, [1, 2]], s.F[:, [2, 0]]]), 1), axis=0); cnt = np.zeros(len(s.V)); [np.add.at(cnt, E[:, j], 1) for j in (0, 1)]
        for _ in range(5): acc = np.zeros(len(s.V)); np.add.at(acc, E[:, 0], near[E[:, 1]]); np.add.at(acc, E[:, 1], near[E[:, 0]]); near = .5 * near + .5 * acc / np.maximum(cnt, 1)
        inside = near > .12; f = inside[s.F].all(1); s.F, s.U = s.F[f], s.U[f]; used = np.unique(s.F); chin = s.V[used][np.abs(s.V[used][:, 0]) < .02]; front = chin[chin[:, 1] < np.median(s.E[0][:, 1]) + .02]; mz = s.V[s.group['helper-lower-teeth']][:, 2].mean() if 'helper-lower-teeth' in s.group else up - .07
        # the chin: the lowest point before the skin turns back under the jaw
        fy = np.array([front[np.abs(front[:, 2] - z) < .005][:, 1].min() if (np.abs(front[:, 2] - z) < .005).any() else 9 for z in np.arange(mz, mz - .07, -.004)]); tip = fy[:5].min(); k = np.argmax(fy > tip + .016) if (fy > tip + .016).any() else 11; s.chin = mz - .004 * k; s.mouth = mz + .004; s.eyez = up
        w = np.maximum(step(s.chin - .004, s.chin - .055, s.V[:, 2]), step(.985, .74, near) * (s.V[:, 2] < up - .03))
        for i in used:
            if w[i] <= 0: continue
            q, n, _ = touch(s.V[i]); low = step(.52, .26, near[i]); s.V[i] = s.V[i] * (1 - w[i]) + (q + n * (.0014 - .0074 * low)) * w[i]
        print('MARKS %s eyes %.3f mouth %.3f chin %.3f neck down to %.3f, %d triangles' % (s.name, up, s.mouth, s.chin, s.V[used][:, 2].min(), len(s.F)))

    def marks(s):
        used = np.unique(s.F); s.new = np.full(len(s.V), -1); s.new[used] = np.arange(len(used)); s.P = s.V[used]; s.T = s.new[s.F]; s.N = np.zeros_like(s.P); c = np.cross(s.P[s.T[:, 1]] - s.P[s.T[:, 0]], s.P[s.T[:, 2]] - s.P[s.T[:, 0]]); [np.add.at(s.N, s.T[:, i], c) for i in range(3)]; s.N = unit(s.N)
        k = s.P[:, 2] > s.eyez - .02; s.c = np.array([0, s.P[k][:, 1].mean() + .004, s.eyez + .022]); s.tree = BVHTree.FromPolygons(s.P.tolist(), s.T.tolist()); ear = s.P[(np.abs(s.P[:, 2] - s.eyez + .02) < .03)]; s.wide = np.abs(ear[:, 0]).max(); s.k = s.scale; s.earof = np.zeros(len(s.P), bool)
        for n in s.group:
            if n.lower() in ('ears', 'ear', 'l-ear', 'r-ear'): q = s.new[s.group[n]]; s.earof[q[q >= 0]] = True
        if not s.earof.any(): s.earof = (np.abs(s.P[:, 0]) > .0735 * s.k) & (s.P[:, 2] < s.eyez + .03) & (s.P[:, 2] > s.eyez - .065) & (np.abs(s.P[:, 1] - s.c[1]) < .05)
        s.lips = np.zeros(len(s.P), bool)
        for n in s.group:
            if n.lower() == 'lips': q = s.new[s.group[n]]; s.lips[q[q >= 0]] = True
        if s.lips.any(): s.mouth = s.P[s.lips][:, 2].mean(); s.lipx = np.abs(s.P[s.lips][:, 0]).max()
        else: s.lipx = .026 * s.k
        e = s.az(s.P[s.earof]); s.ear0, s.ear1 = (np.quantile(e, .06), np.quantile(e, .94)) if len(e) > 8 else (88., 112.); s.eartop = s.P[s.earof][:, 2].max() if len(e) > 8 else s.eyez + .01; print('EAR %s %.0f to %.0f degrees, top %.3f' % (s.name, s.ear0, s.ear1, s.eartop))

    def az(s, P): return np.degrees(np.arctan2(np.abs(P[..., 0]), -(P[..., 1] - s.c[1])))

    def scalp(s, P):
        """1 where hair grows: above a line that runs from the forehead over the temple, round the ear and down to the nape."""
        r = s.spec.get('recede', 0.); k = s.k; m = s.spec['g']; z = (P[..., 2] - s.eyez) / k; a = s.az(P); e0, e1 = s.ear0, s.ear1; t = (s.eartop - s.eyez) / k
        line = np.interp(a, [0, 22, 38, 52, 64, e0 - 13, e0 - 3, e0 + 5, e1 - 3, e1 + 9, 152, 180], [.071 + .016 * r, .070 + .026 * r, .062 + .024 * r, .044 + .010 * r, .024, .002, -.022 if m > .5 else -.008, t + .004, t + .002, -.024, -.066, -.072])
        n = (NOISE(P, 90.) - .5) + .6 * (NOISE(P, 260.) - .5); return step(-.0055, .0055, z - line + n * .014)

    def beard(s, P, kind=None):
        k = s.k; a = s.az(P); z = P[..., 2]; e0 = s.ear0; kind = kind or s.spec['beard']; soft = 2.6 if kind == 'stubble' else 1.
        top = np.interp(a, [0, 16, 24, 40, 58, e0 - 13, e0 - 3, e0 + 4], [s.mouth + .019 * k, s.mouth + .017 * k, s.mouth + .008 * k, s.mouth + .010 * k, s.mouth + .022 * k, s.eyez - .034 * k, s.eyez - .012 * k, s.eyez - .05 * k]); n = ((NOISE(P, 120.) - .5) * .010 + (NOISE(P, 300.) - .5) * .005) * soft
        low = np.interp(a, [0, 40, e0 - 10, e0 + 4], [s.chin - .030 * k, s.chin - .024 * k, s.chin + .004 * k, s.chin + .03 * k]); m = step(-.003 * soft, .004 * soft, top - z + n) * step(-.006 * soft, .008 * soft, z - low + n) * step(e0 + 5, e0 - 3, a)
        lip = step(1.25, .95, np.sqrt((P[..., 0] / (s.lipx + .002)) ** 2 + ((z - s.mouth) / (.0098 * k)) ** 2))
        if kind == 'goatee': m = m * step(.030, .022, np.abs(P[..., 0]))
        return m * (1 - lip)

    # ------------------------------------------------------------ shade and picture

    def shade(s):
        o = len(s.P); EV, EF, EU = s.E; world = BVHTree.FromPolygons(np.concatenate([s.P, EV]).tolist(), np.concatenate([s.T, EF + o]).tolist()); n = 42; i = np.arange(n) + .5; ph = np.arccos(1 - i / n); th = np.pi * (1 + 5 ** .5) * i; H = np.stack([np.cos(th) * np.sin(ph), np.sin(th) * np.sin(ph), np.cos(ph)], 1)
        def ao(P, N, reach):
            r = np.zeros(len(P))
            for j in range(len(P)):
                u = np.array([0, 0, 1.]) if abs(N[j, 2]) < .9 else np.array([1., 0, 0]); X = np.cross(u, N[j]); X /= np.linalg.norm(X); Y = np.cross(N[j], X); p = Vector(P[j] + N[j] * .0008); q = 0.
                for d in H:
                    h = world.ray_cast(p, Vector(d[0] * X + d[1] * Y + d[2] * N[j]), reach)[3]; q += 1 if h is None else h / reach * .55
                r[j] = q / n
            return r
        s.ao = np.clip(ao(s.P, s.N, .045) * 1.08, 0, 1); EN = np.zeros_like(EV); c = np.cross(EV[EF[:, 1]] - EV[EF[:, 0]], EV[EF[:, 2]] - EV[EF[:, 0]]); [np.add.at(EN, EF[:, j], c) for j in range(3)]; s.EN = unit(EN); s.eao = np.clip(ao(EV, s.EN, .02) * 1.25, 0, 1)
        s.form = s.sky(world); gone = (s.ao[s.T] < .06).all(1); s.T, s.U = s.T[~gone], s.U[~gone]; e = (s.eao[EF] < .02).all(1); s.E = (EV, EF[~e], EU[~e])
        # pieces of the map: the inside of the mouth and the sockets are never seen
        key = np.concatenate([s.T.reshape(-1, 1), np.round(s.U.reshape(-1, 2) * 8192).astype(int)], 1); u, inv = np.unique(key, axis=0, return_inverse=True); inv = inv.reshape(-1, 3); lab = np.arange(len(u))
        while True:
            m = lab[inv].min(1); q = lab.copy(); [np.minimum.at(q, inv[:, j], m) for j in range(3)]
            if (q == lab).all(): break
            lab = q
        isl = lab[inv[:, 0]]; keep = np.zeros(len(isl), bool)
        for i in np.unique(isl): k = isl == i; keep |= k & (s.ao[s.T[k]].mean() > .36)
        s.T, s.U, s.isl = s.T[keep], s.U[keep], isl[keep]

    def paint(s):
        """One picture per head: the face, brows, scalp and beard shadow; the eye in the lower corner."""
        ids, n = np.unique(s.isl, return_counts=True); ids = ids[np.argsort(-n)]; s.A = np.zeros_like(s.U); EYE = int(300 * PX); x, y, row = EYE + int(40 * PX), 4, 0
        for j, i in enumerate(ids):
            m = s.isl == i; q = s.U[m].copy(); w, h = np.ptp(q.reshape(-1, 2), axis=0)
            if h > w: q = np.stack([q[..., 1], -q[..., 0]], -1); w, h = h, w
            q -= q.reshape(-1, 2).min(0)
            if j == 0: k = min((SIZE - 8) / w, 640 * PX / h); s.A[m] = (q * k + [4, SIZE - 4 - h * k]) / SIZE; roof = SIZE - 12 - h * k; small = k * .72; continue
            if x + w * small > SIZE - 4: x, y, row = EYE + int(40 * PX), y + row + 4, 0
            fit = min(1., (SIZE - 4 - x) / (w * small), max(roof - y, 8) / (h * small)); s.A[m] = (q * small * fit + [x, y]) / SIZE; x += w * small * fit + 4; row = max(row, h * small * fit)
        u = s.A * SIZE; print('MAP %s %d pieces, %.2f of the source' % (s.name, len(ids), k / s.map.shape[0]))
        tri = np.full((SIZE, SIZE), -1); bar = np.zeros((SIZE, SIZE, 3))
        for j, (a, b, c) in enumerate(u):
            x0, y0 = np.maximum(np.floor(np.minimum(np.minimum(a, b), c)).astype(int) - 1, 0); x1, y1 = np.minimum(np.ceil(np.maximum(np.maximum(a, b), c)).astype(int) + 2, SIZE); X, Y = np.meshgrid(np.arange(x0, x1) + .5, np.arange(y0, y1) + .5); d = (b[1] - c[1]) * (a[0] - c[0]) + (c[0] - b[0]) * (a[1] - c[1])
            if abs(d) < 1e-9: continue
            p = ((b[1] - c[1]) * (X - c[0]) + (c[0] - b[0]) * (Y - c[1])) / d; q = ((c[1] - a[1]) * (X - c[0]) + (a[0] - c[0]) * (Y - c[1])) / d; r = 1 - p - q; e = 1.2 / max(math.sqrt(abs(d)), 1.2); m = (p > -e) & (q > -e) & (r > -e) & ((tri[y0:y1, x0:x1] < 0) | ((p >= 0) & (q >= 0) & (r >= 0)))
            tri[y0:y1, x0:x1][m] = j; bar[y0:y1, x0:x1][m] = np.stack([p, q, r], -1)[m]
        ok = tri >= 0; ids = s.T[tri[ok]]; b = bar[ok]; P = (s.P[ids] * b[..., None]).sum(1); N = unit((s.N[ids] * b[..., None]).sum(1)); L = np.zeros((SIZE, SIZE, 3)); L[ok] = lin(tap(s.map, (s.U[tri[ok]] * b[..., None]).sum(1))) * np.array(s.spec['tint'])
        col = L[ok]; clean = col.copy(); hair = lin(srgb(np.array(s.spec['hair']))) if False else np.array(s.spec['hair']); lum = lambda c: c @ np.array([.3, .59, .11])
        # brows: the painted cards of the free set, laid down onto the skin
        BV, BF, BU = s.B; bt = BVHTree.FromPolygons(BV.tolist(), BF.tolist()); near = np.flatnonzero((np.abs(P[:, 2] - BV[:, 2].mean()) < .022) & (P[:, 1] < s.c[1])); a = np.zeros(len(P)); shade = np.ones(len(P))
        for i in near:
            h = bt.ray_cast(Vector(P[i] + N[i] * .012), Vector(-N[i]), .02)
            if h[0] is None: continue
            f = h[2]; T3 = BV[BF[f]]; v0, v1, v2 = T3[1] - T3[0], T3[2] - T3[0], np.array(h[0]) - T3[0]; d00, d01, d11, d20, d21 = v0 @ v0, v0 @ v1, v1 @ v1, v2 @ v0, v2 @ v1; dn = d00 * d11 - d01 * d01
            if abs(dn) < 1e-14: continue
            y = (d11 * d20 - d01 * d21) / dn; z = (d00 * d21 - d01 * d20) / dn; t = tap(s.brow, (BU[f] * np.array([1 - y - z, y, z])[:, None]).sum(0)[None])[0]; a[i] = t[3]; shade[i] = .55 + 1.3 * lum(lin(t[:3]))
        s.nose(); s.oil = s.gloss(); col = s.flesh(P, ids, b, col); col = s.brows(ok, P, col, a)
        r = s.rng.random(len(P)); r2 = NOISE(P, 900.); streak = .7 + .6 * NOISE(P * [1, 1, .16], 900.)
        g = s.scalp(P); ear = s.earof[ids].any(1); g = g * ~ear; dense = (1. if s.spec['style'] != 'back' else .75) * s.spec.get('sparse', 1.) ** .6; col = col * (1 - g[:, None] * .93 * dense) + (hair * .62 * streak[:, None] + .002) * g[:, None] * .93 * dense
        # Blood shows where the skin is thin: nose, cheeks and ears a little redder, the hollows round the eyes darker.
        kk = s.k; ax = np.abs(P[:, 0]); dz = P[:, 2] - s.eyez; fr = step(s.c[1], s.c[1] - .03, P[:, 1]); tipy = P[:, 1].min()
        red = .9 * np.exp(-(ax / (.017 * kk)) ** 2 - ((dz + .034 * kk) / (.016 * kk)) ** 2) * step(tipy + .030, tipy + .008, P[:, 1]) + .75 * np.exp(-((ax - .043 * kk) / (.020 * kk)) ** 2 - ((dz + .040 * kk) / (.020 * kk)) ** 2) * fr + .8 * ear
        hollow = np.exp(-((ax - .031 * kk) / (.019 * kk)) ** 2 - ((dz + .004 * kk) / (.011 * kk)) ** 2) * fr
        col = col * (1 + np.clip(red, 0, 1)[:, None] * np.array([.05, -.09, -.08])) * (1 - .12 * hollow[:, None] * np.array([.8, 1., 1.05]))
        kind = s.spec['beard']
        if kind: m = s.beard(P) * ~ear * step(s.chin - .020 * s.k, s.chin - .004 * s.k, P[:, 2]) ** (1. if kind == 'stubble' else 0.) * dict(full=.80, short=.80, stubble=.20, goatee=.6)[kind]; m = m * np.clip(.55 + .9 * r2 + .5 * (r - .5), 0, 1.15); col = col * (1 - np.clip(m, 0, .95)[:, None]) + (hair * .55 + .006 * clean / np.maximum(lum(clean)[:, None], .02)) * np.clip(m, 0, .95)[:, None]
        col = s.fuzz(ok, P, col, g, s.beard(P) * ~ear if kind else np.zeros(len(P)), ear)
        L[ok] = col; tone = clean[(g < .05) & (a < .05) & (P[:, 2] < s.eyez - .02) & (P[:, 1] < s.c[1])]; s.tone = np.median(tone, 0); out = np.where(ok[..., None], L, 0); fill = ok.copy()
        for _ in range(int(10 * PX)):
            acc = np.zeros_like(out); cnt = np.zeros(ok.shape)
            for dy, dx in ((0, 1), (0, -1), (1, 0), (-1, 0)): acc += np.roll(out * fill[..., None], (dy, dx), (0, 1)); cnt += np.roll(fill, (dy, dx), (0, 1))
            m = ~fill & (cnt > 0); out[m] = acc[m] / cnt[m][:, None]; fill |= m
        out[~fill] = s.tone; eu = s.E[2].reshape(-1, 2); elo, ehi = eu.min(0), eu.max(0); X, Y = np.meshgrid((np.arange(EYE) + .5) / EYE, (np.arange(EYE) + .5) / EYE); out[2:2 + EYE, 2:2 + EYE] = lin(tap(s.eye, np.stack([X, Y], -1) * (ehi - elo) + elo)) * .90; e = out[2:2 + EYE, 2:2 + EYE]; e[:] = e * .62 + (e @ np.array([.3, .59, .11]))[..., None] * .33; e[:] = s.iris(e, [(a - elo) / (ehi - elo) * EYE for a in s.apex]); s.eatlas = lambda u: ((u - elo) / (ehi - elo) * (EYE - 2) + 3) / SIZE
        out[2:int(226 * PX), EYE + 6:EYE + int(34 * PX)] = lin(np.array([.62, .50, .30])); s.metal = np.array([EYE + 20 * PX, 110 * PX]) / SIZE; s.pic = srgb(out)

    def hide(s, cover):
        """Which outfits cover a piece of the head: seen from the skull outwards, a hat or a hood lies close above it."""
        s.covers = sorted(cover); s.ctree = {}; bits = np.zeros(len(s.T), int); mid = s.P[s.T].mean(1); nn = unit(s.N[s.T].mean(1))
        for b, n in enumerate(s.covers):
            P, T = cover[n]; q = P[T].mean(1); k = (q[:, 2] > s.chin - .06) & (np.linalg.norm(q - s.c, axis=1) < .27)
            if k.sum() < 8: continue
            t = s.ctree[n] = BVHTree.FromPolygons(P.tolist(), T[k].tolist())
            for i in np.flatnonzero(mid[:, 2] > s.eyez + .004):
                if t.ray_cast(Vector(mid[i] - nn[i] * .004), Vector(nn[i]), .045)[0] is not None: bits[i] |= 1 << b
        s.bits = bits

    # ------------------------------------------------------------ hair

    def roots(s, mask, n):
        a = np.linalg.norm(np.cross(s.P[s.T[:, 1]] - s.P[s.T[:, 0]], s.P[s.T[:, 2]] - s.P[s.T[:, 0]]), axis=1) * (mask(s.P[s.T].mean(1)) + .02) * ~s.earof[s.T].any(1); j = s.rng.choice(len(a), n * 2, p=a / a.sum()); r = s.rng.random((n * 2, 2)); f = r.sum(1) > 1; r[f] = 1 - r[f]; b = np.stack([1 - r.sum(1), r[:, 0], r[:, 1]], 1)
        P = (s.P[s.T[j]] * b[..., None]).sum(1); N = unit((s.N[s.T[j]] * b[..., None]).sum(1)); k = mask(P) > .35 + .5 * s.rng.random(len(P)); return P[k][:n], N[k][:n]

    def add(s, p, n, width, lay, num=None, dark=1., taper=1.):
        p = np.asarray(p, float); m = len(p)
        if m < 2: return
        s.__dict__.setdefault('kind', []).append(s.__dict__.get('sort', 0)); x = np.linspace(0, 1, m); w = width * np.minimum(1, .75 + x * 5) * (1 - np.clip((x - .55) / .45, 0, 1) ** 1.6 * .88 * taper); s.strands.append((p, unit(np.asarray(n, float)), x, s.rng.random() * .97 + .02 if num is None else num, np.clip(np.broadcast_to(lay, (m,)) * dark, 0, 1), w))

    def march(s, p, n, way, long, rise, step_=.011, wave=0., free=None):
        """One strand: walks over the skull along the way field, at a height that follows rise, and hangs free below the hair line."""
        q = np.array(p); out = [q + n * rise(0.)]; nn = [n]; r = s.rng.random(6); k = max(2, int(round(long / step_))); loose = 0; d0 = None; lean = s.rng.normal(0, .10, 3)
        for i in range(1, k + 1):
            x = i / k; d = way(q, i * step_)
            if d is None: break
            if not loose:
                h, m, _, _ = s.tree.find_nearest(Vector(q)); m = np.array(m); d = d - m * (d @ m); d = d / max(np.linalg.norm(d), 1e-6); d0 = d if d0 is None else unit(d0 * .35 + d * .65); q2 = q + d0 * step_; h, m, _, _ = s.tree.find_nearest(Vector(q2)); m = np.array(m); q = np.array(h)
                side = np.cross(d0, m); w = side * math.sin(6.283 * (i * step_ / (.05 + .05 * r[0]) + r[1])) * wave * min(1, x * 3); out.append(q + m * rise(x) + w); nn.append(m)
                if free is not None and free(q, m): loose = 1; q = out[-1].copy(); d0 = unit(out[-1] - out[-2])
            else:
                loose += 1; d0 = unit(d0 * .62 + (np.array([0, 0, -1.]) + lean) * .45); q = q + d0 * step_; h, m, _, dist = s.oldt.find_nearest(Vector(q)); h, m = np.array(h), np.array(m); inside = (q - h) @ m; c = .005 + .014 * r[2]
                if inside < c and dist < .06: q = q + m * (c - inside)
                side = unit(np.cross(d0, m) + 1e-6); out.append(q + side * math.sin(6.283 * (i * step_ / (.07 + .05 * r[0]) + r[1])) * wave * 1.6); nn.append(unit(m * .45 + nn[-1] * .55))
        return np.array(out), np.array(nn)

    def coil(s, c, axis, R, r, n, width, turn=(.55, .95), puff=0.):
        """A knot of hair: strands wound round an axis."""
        axis = unit(np.asarray(axis, float)); u = unit(np.cross(axis, [1., .2, 0])); v = np.cross(axis, u)
        for _ in range(n):
            a0 = s.rng.random() * 6.283; span = 6.283 * s.rng.uniform(*turn) * s.rng.choice([-1, 1]); la = s.rng.uniform(-1.45, 1.45); rr = s.rng.random() ** .35; m = 13; t = np.linspace(0, 1, m); a = a0 + span * t; tube = la + (.5 * t - .25) * s.rng.uniform(-1.6, 1.6); rad = R + r * np.cos(tube) * rr; hgt = r * np.sin(tube) * rr * 1.05
            o = (np.cos(a)[:, None] * u + np.sin(a)[:, None] * v); p = c + o * rad[:, None] + axis * hgt[:, None] + s.rng.normal(0, .0006 + puff, (m, 3)); nn = unit(o * np.cos(tube)[:, None] + axis * np.sin(tube)[:, None] * 1.1); s.add(p, nn, width * s.rng.uniform(.8, 1.2), .35 + .65 * rr ** 2, taper=.8)

    def plait(s, path, up, R, r, each, width, turns, ends=True):
        """A braid of three along a path; up is the outward direction at each point."""
        path, up = np.asarray(path, float), unit(np.asarray(up, float)); m = len(path); tg = unit(np.gradient(path, axis=0)); side = unit(np.cross(tg, up)); x = np.linspace(0, 1, m); fade = (1 - .45 * step(.7, 1., x)) if ends else np.ones(m)
        for k in range(3):
            ph = 6.283 * (turns * x + k / 3); cen = path + side * (np.sin(ph) * R * fade)[:, None] + up * (np.sin(2 * ph) * R * .52 * fade)[:, None]; dc = unit(np.gradient(cen, axis=0)); a1 = unit(np.cross(dc, up)); a2 = np.cross(a1, dc)
            for _ in range(each):
                b = s.rng.random() * 6.283; q = r * s.rng.random() ** .4; tw = b + x * s.rng.uniform(-3, 3); o = a1 * np.cos(tw)[:, None] + a2 * np.sin(tw)[:, None]; p = cen + o * (q * fade)[:, None] + s.rng.normal(0, .0004, (m, 3)); deep = .5 + .5 * np.sin(2 * ph); s.add(p, unit(o * .8 + up * .5), width, np.clip(.38 + .5 * deep + .25 * (q / r - .5), .2, 1), taper=.5)

    def grow(s):
        q = s.spec; st = q['style']; k = s.k; R = s.rng; c = s.c; W = c + np.array([0, .050, .080]) * k; s.oldt = BVHTree.FromPolygons(np.concatenate([s.P, s.bodyV]).tolist(), np.concatenate([s.T, s.bodyT + len(s.P)]).tolist())
        U = lambda *a: np.array(a, float); below = lambda p, m: p[2] < s.eyez - .040 * k and p[1] > c[1] - .01; burn = lambda p: s.az(p) < s.ear0 + 3 and p[2] < s.eartop + .012 * k and p[1] < c[1] + .03
        def side(p, n):
            """The short hair in front of the ear lies down on its own."""
            a, b = s.march(p, n, lambda x, l: U(0, .30, -1), R.uniform(.010, .018), lambda x: .0008 + .0016 * x, .005); s.add(a, b, R.uniform(.0022, .0034), .45 + .45 * R.random())
        def fringe(way, n=300):
            """Fine short hair along the hair line, so the line never looks cut."""
            band = lambda P: np.clip(4.2 * s.scalp(P) * (1 - s.scalp(P)) + .12 * (s.scalp(P) > .5), 0, 1) * (s.az(P) < s.ear0 + 6); P, N = s.roots(band, n * 6); P, N = P[:n], N[:n]; s.sort = 1
            for p, m in zip(P, N):
                if burn(p): side(p, m); continue
                a, b = s.march(p, m, lambda x, l, e=R.normal(0, .28, 3): unit(way(x, l) if way(x, l) is not None else U(0, 1, 0)) + e, R.uniform(.012, .034), lambda x: .0006 + .0034 * x, .0055, .0007); s.add(a, b, R.uniform(.0018, .0028), .55 + .4 * R.random())
            s.sort = 0
        def stray(n):
            """A few single hairs that leave the outline."""
            P, N = s.roots(s.scalp, n); s.sort = 2; short = .35 if st in ('crop', 'short') else 1.
            for p, m in zip(P, N):
                L = R.uniform(.018, .042) * short; t = np.linspace(0, 1, 6)[:, None]; d = unit(m * .22 + R.normal(0, .5, 3) + U(0, .25, -.45)); bow = unit(np.cross(d, R.normal(0, 1, 3)))
                a = p + m * .003 + d * L * t + m * (.006 * short * R.uniform(.5, 1.3)) * np.sin(t * 1.57) + bow * (.008 * short) * t * t + U(0, 0, -.010 * short) * t ** 2; s.add(a, np.tile(m, (6, 1)), R.uniform(.0010, .0016), .9, taper=.6)
            s.sort = 0
        if st == 'short':
            P, N = s.roots(s.scalp, 1650)
            for p, n in zip(P, N):
                if burn(p): side(p, n); continue
                f = step(.02, -.05, p[1] - c[1]) * step(.03, .07, p[2] - s.eyez); top = step(.02, .075, p[2] - s.eyez); e = R.random(); d = unit(unit(p - W) * (1 - .35 * f) + U(.45, -.45, .10) * f + R.normal(0, .20, 3)); h = (.20 + .40 * top) * R.uniform(.5, 1.2); a, b = s.march(p, n, lambda x, l, d=d: d, (.012 + .024 * top) * R.uniform(.7, 1.25), lambda x, h=h, t=top: .0010 + .020 * h * x * (.5 + t), .0070, .0010); s.add(a, b, R.uniform(.0030, .0050), .42 + .58 * e)
        elif st == 'crop':
            P, N = s.roots(s.scalp, 1900)
            for p, n in zip(P, N): d = unit(R.normal(0, 1, 3)); a, b = s.march(p, n, lambda x, l, d=d: unit(d + R.normal(0, .8, 3)), .0085, lambda x: .0006 + .0036 * x, .0042); s.add(a, b, R.uniform(.0020, .0032), .45 + .5 * R.random())
        elif st in ('back', 'mane'):
            P, N = s.roots(s.scalp, 720 if st == 'mane' else 800); long = (.26, .36) if st == 'mane' else (.085, .15); flow = lambda x, l: U(-x[0] * 2.2 * (x[1] > c[1]), 1., -.10 - 2.1 * step(-.02, .07, x[1] - c[1]) - .35 * step(.03, -.03, x[2] - s.eyez))
            for p, n in zip(P, N):
                if burn(p): side(p, n); continue
                lay = R.random(); vol = (.004 + .015 * lay) * (1.15 if st == 'mane' else .80); sx = U(np.sign(p[0]) * .12, 0, 0)
                a, b = s.march(p, n, lambda x, l, sx=sx: flow(x, l) + sx, R.uniform(*long), lambda x, v=vol: .0012 + v * math.sin(min(1, x * 2.6 + .12) * 1.57), .0165 if st == 'mane' else .0125, .0022, below if st == 'mane' else None)
                if st == 'back': u = a[:, 2] > s.eyez - R.uniform(.070, .092) * k; a, b = a[u], b[u]
                s.add(a, b, R.uniform(.0050, .0080), .35 + .65 * lay)
            fringe(flow, EDGE)
        elif st in ('messy', 'bun', 'topknot', 'puff', 'crown'):
            K = dict(messy=U(0, .098, .030), bun=U(0, .102, .000), topknot=U(0, .060, .096), puff=U(0, .078, .070), crown=U(0, .100, .015))[st] * k + c; h, m, _, _ = s.tree.find_nearest(Vector(K)); h, m = np.array(h), np.array(m); size = dict(messy=.028, bun=.028, topknot=.023, puff=.052, crown=.024)[st] * k; K = h + m * size * .74; P, N = s.roots(s.scalp, 760)
            flow = lambda x, l: None if np.linalg.norm(x - h) < size * .75 else (h - x) + U(0, 0, .22) * step(.02, .10, np.linalg.norm(x - h)) * np.linalg.norm(h - x)
            for p, n in zip(P, N):
                if burn(p): side(p, n); continue
                lay = R.random(); v = .0022 + .0080 * lay * (1.6 if st in ('messy', 'crown') else 1.); a, b = s.march(p, n, flow, .24, lambda x, v=v: .0012 + v * math.sin(min(1, x * 3.5 + .1) * 1.57), .0135, .0026 if st == 'messy' else .0010); s.add(a, b, R.uniform(.0050, .0078), .38 + .62 * lay, taper=.55)
            fringe(flow, EDGE)
            if st == 'puff':
                for _ in range(1100):
                    d = unit(R.normal(0, 1, 3) + m * .45); r = size * (.50 + .55 * R.random()); p0 = K + d * r * .72; u = unit(np.cross(d, R.normal(0, 1, 3))); v = np.cross(d, u); t = np.linspace(0, 1, 7); w = .0050; p = p0 + d * (t * r * .50)[:, None] + (np.cos(t * 11)[:, None] * u + np.sin(t * 11)[:, None] * v) * w; s.add(p, np.tile(d, (7, 1)), .0040, .30 + .70 * t)
            else: s.coil(K, m if st not in ('bun', 'crown') else m + U(0, 0, .35), size * .56, size * .56, dict(messy=170, bun=170, topknot=130, crown=150)[st], .0058, puff=.0009 if st == 'messy' else 0.); s.coil(K + m * size * .12, m if st not in ('bun', 'crown') else m + U(0, 0, .35), size * .20, size * .42, 70, .0056)
            if st == 'messy':
                for _ in range(120):
                    a = R.uniform(-1, 1); front = R.random() < .6; q0 = c + U(np.sign(a) * (.060 if front else .045), -.050 if front else .075, .045 if front else -.02) * k + R.normal(0, .007, 3); h2, m2, _, _ = s.tree.find_nearest(Vector(q0)); h2, m2 = np.array(h2), np.array(m2); L = R.uniform(.05, .16) if front else R.uniform(.03, .08); t = np.linspace(0, 1, 9); ph = R.random() * 6.28; p = h2 + m2 * .004 + (m2 * U(1, .6, 0) * (.024 * np.sin(t * 2.3))[:, None]) + U(0, .016, -L) * t[:, None] + U(1, .4, 0) * (np.sin(t * 7 + ph) * .005 * t)[:, None]; s.add(p, np.tile(unit(m2), (9, 1)), .0022, .85)
            if st == 'crown':
                a = np.linspace(0, 6.283, 110); tilt = .42; P2 = []; N2 = []
                for x in a:
                    d = U(math.sin(x) * .80, -math.cos(x) * .80, .60 + .05 * math.cos(x)); d = U(d[0], d[1] * math.cos(tilt) + d[2] * math.sin(tilt) * .55, d[2]); f = s.tree.ray_cast(Vector(c + d * .3), Vector(-unit(d)), .4); P2.append(np.array(f[0]) + np.array(f[1]) * .0085); N2.append(np.array(f[1]))
                P2 = smooth(np.array(P2), np.stack([np.arange(109), np.arange(1, 110)], 1), 3)[::2]; s.plait(P2, np.array(N2)[::2], .0105 * k, .0072 * k, 15, .0048, 15, False)
        elif st == 'curls':
            P, N = s.roots(s.scalp, 1150)
            for p, n in zip(P, N):
                L = R.uniform(.028, .058) * (1 + .35 * step(.02, -.05, p[2] - s.eyez)); d = unit(n * .9 + R.normal(0, .30, 3) + U(0, .15, -.40)); u = unit(np.cross(d, R.normal(0, 1, 3))); v = np.cross(d, u); m = 11; t = np.linspace(0, 1, m); ph = R.random() * 6.283; turns = R.uniform(1.4, 2.2); w = R.uniform(.0045, .0075) * np.minimum(1, t * 4); g = U(0, 0, -.018) * (t ** 2)[:, None]
                a = p + n * .001 + d * (L * t)[:, None] + (np.cos(ph + t * turns * 6.283)[:, None] * u + np.sin(ph + t * turns * 6.283)[:, None] * v) * w[:, None] + g; s.add(a, np.tile(unit(n + d), (m, 1)), R.uniform(.0040, .0060), .30 + .70 * t)
        if st in ('short', 'crop', 'curls'): fringe(lambda x, l: x - W, EDGE)
        stray(5 if st == 'crop' else 12)
        b = q['beard']
        if b:
            # Many thin ribbons of four points (the same triangles as the 720 broad ones of six before): each ends in a point, is
            # shorter towards the edge on the cheek, and a full or short beard has a real moustache that parts under the nose.
            n = dict(full=1060, short=1220, stubble=0, goatee=500)[b]; s.sort = 5
            if n:
                P, N = s.roots(s.beard, n); t = np.linspace(0, 1, 4)
                for p, m, mv in zip(P, N, s.beard(P)):
                    if p[2] > s.mouth + .002 and (b == 'goatee' or abs(p[0]) < s.lipx + .006): continue
                    low = step(s.mouth + .01, s.chin, p[2]); e = R.random(); L = dict(full=.012 + .034 * low, short=.007 + .004 * low, goatee=.008 + .012 * low)[b] * R.uniform(.7, 1.25) * (.40 + .60 * float(step(.35, .95, mv)))
                    d = unit(m * (.55 if b == 'full' else .75) + U(np.sign(p[0]) * (.5 if p[2] > s.mouth + .004 else .05), -.10, -1.) + R.normal(0, .20, 3)); u = unit(np.cross(d, m) + 1e-5); ph = R.random() * 6.28
                    a = p + m * .0006 + d * (L * t)[:, None] + m * (.006 * low * np.sin(t * 2.6) * (b == 'full'))[:, None] + u * (np.sin(ph + t * 9) * .0014 * t * (1 + (b == 'full')))[:, None]; s.add(a, np.tile(unit(m * .8 + d * .2), (4, 1)), R.uniform(.0016, .0027), .42 + .58 * t * (.5 + .5 * e))
                if b != 'goatee':
                    P, N = s.roots(lambda Q: s.beard(Q) * step(s.mouth + .006 * k, s.mouth + .010 * k, Q[..., 2]) * step(s.lipx + .008, s.lipx + .002, np.abs(Q[..., 0])), 140)
                    for p, m in zip(P, N):
                        e = R.random(); g = np.sign(p[0]) if abs(p[0]) > .002 else R.choice([-1., 1.]); L = min(R.uniform(.008, .012), max(.005, (p[2] - s.mouth) * .95)); d = unit(m * .40 + U(g * (.55 + 12. * abs(p[0])), -.12, -.75) + R.normal(0, .12, 3))
                        a = p + m * .0005 + d * (L * t)[:, None] + m * (.0016 * np.sin(t * 2.8))[:, None]; s.add(a, np.tile(unit(m * .8 + d * .2), (4, 1)), R.uniform(.0018, .0028), .36 + .64 * t * (.5 + .5 * e))
            s.sort = 0
        for (n, f), pts in zip(s.lashf, s.lash):
            if not len(f) or s.spec.get('old'): continue   # the lashes of the very old are thin and white: as cards they would lie over the eye like a film
            upper = '-1' in n; vv = np.unique(f); near = {int(i): s.tree.find_nearest(Vector(s.V[i]))[3] for i in vv}; cut = np.median(list(near.values())); base = [i for i in vv if near[int(i)] <= cut]; tip = [i for i in vv if near[int(i)] > cut]
            if len(base) < 3 or len(tip) < 3: continue
            # lashes are small cards of a few hairs each; the shader parts their ends
            Bp = s.V[sorted(base, key=lambda i: s.V[i, 0])]; Tp = s.V[sorted(tip, key=lambda i: s.V[i, 0])]; m = 10 if upper else 6; g = lambda X, t: np.stack([np.interp(t, np.linspace(0, 1, len(X)), X[:, j]) for j in range(3)], -1); s.sort = 3
            for t in np.linspace(.05, .95, m): t = np.clip(t + R.normal(0, .008), 0, 1); p0, p1 = g(Bp, t), g(Tp, np.clip(t + R.normal(0, .02), 0, 1)); x = np.linspace(0, 1, 3)[:, None]; L = (.95 if upper else .55) * R.uniform(.75, 1.1); a = p0 + (p1 - p0) * x * L + U(0, 0, .0016 if upper else -.0006) * (x ** 2 - x * .6); s.add(a, np.tile(U(0, -1, .2), (3, 1)), .0034 if upper else .0026, .30, num=s.rng.random() * .9 + .05, taper=.3)
            s.sort = 0
        print('HAIR %s %s %s: %d strands, %d points' % (s.name, st, b, len(s.strands), sum(len(x[0]) for x in s.strands)))

    def cull(s, cover):
        s.sbits = []
        for p, n, x, num, lay, w in s.strands:
            b = 0
            for j, name in enumerate(s.covers):
                t = s.ctree.get(name)
                if t is None: continue
                for i in range(0, len(p)):
                    o = unit(p[i] - s.c) if p[i][2] > s.eyez - .05 else n[i]
                    if t.ray_cast(Vector(p[i] - o * .003), Vector(o), .06 if i == 0 or p[i][2] > s.eyez else .02)[0] is not None or (i and np.linalg.norm(p[i] - p[i - 1]) > 1e-6 and t.ray_cast(Vector(p[i - 1]), Vector(unit(p[i] - p[i - 1])), float(np.linalg.norm(p[i] - p[i - 1])))[0] is not None): b |= 1 << j; break
            s.sbits.append(b)

    # ------------------------------------------------------------ glasses

    def glasses(s):
        """Thin round brass frames in front of the eyes."""
        V = []; F = []; e = s.E[0]
        def tube(path, r, loop):
            path = np.asarray(path, float); m = len(path); tg = unit(np.roll(path, -1, 0) - np.roll(path, 1, 0)) if loop else unit(np.gradient(path, axis=0)); a = unit(np.cross(tg, [0, 1., .01])); b = np.cross(tg, a); o = sum(len(v) for v in V); k = 6; t = np.arange(k) * 6.283 / k
            V.append((path[:, None] + r * (np.cos(t)[None, :, None] * a[:, None] + np.sin(t)[None, :, None] * b[:, None])).reshape(-1, 3))
            for i in range(m if loop else m - 1):
                for j in range(k): p, q = i * k + j, i * k + (j + 1) % k; u, v = ((i + 1) % m) * k + j, ((i + 1) % m) * k + (j + 1) % k; F.extend([[o + p, o + q, o + v], [o + p, o + v, o + u]])
        c = {}; r = .0200 * s.k
        for g in (-1, 1): m = e[np.sign(e[:, 0]) == g]; c[g] = np.array([m[:, 0].mean() * 1.04, m[:, 1].min() - .0125, m[:, 2].mean() - .003]); t = np.linspace(0, 6.283, 28, endpoint=False); tube(np.stack([c[g][0] + r * np.cos(t), c[g][1] + .003 * np.abs(np.cos(t)) * (np.cos(t) * g > 0), c[g][2] + r * .92 * np.sin(t)], 1), .00075, True)
        x = np.linspace(-1, 1, 9); tube(np.stack([x * (c[1][0] - r), np.full(9, c[1][1]) - .003 * (1 - x ** 2), c[1][2] + .004 + .004 * (1 - x ** 2)], 1), .0007, False)
        for g in (-1, 1): a = np.array([c[g][0] + g * r, c[g][1] + .003, c[g][2] + .004]); b = np.array([g * (s.wide * .955), s.c[1] - .006, s.eyez + .004]); t = np.linspace(0, 1, 8)[:, None]; p = a + (b - a) * t; p[:, 0] += g * .006 * np.sin(t[:, 0] * 3.1); tube(p, .0007, False)
        return np.concatenate(V), np.array(F)

    # ------------------------------------------------------------ writing

    def weights(s, P, hard=None):
        out = np.zeros((len(P), len(s.names))); head = s.names.index('Head')
        for i, p in enumerate(P):
            w = np.zeros(len(s.names)); near = s.kd.find_n(Vector(p), 4); t = np.array([1 / (d + .002) for _, _, d in near]); t /= t.sum()
            for (_, j, _), a in zip(near, t): w += s.oldW[j] * a
            h = step(s.chin - .012, s.chin + .012, p[2]) if hard is None else hard[i]; w = w * (1 - h); w[head] += h; out[i] = w
        return out

    def skin(s, share):
        """Corners that share a point and a place on the map become one vertex; the far level is thinned first."""
        P, T, U = s.P, s.T, s.A; ao, bits, lip = s.ao, s.bits, getattr(s, 'oil', s.lips.astype(float)); form = np.clip(getattr(s, 'form', np.ones(len(P))), 0, 1) * .97
        if share < 1:
            me = bpy.data.meshes.new('h'); me.from_pydata(P.tolist(), [], T.tolist()); me.uv_layers.new(name='u').data.foreach_set('uv', U.reshape(-1)); ob = bpy.data.objects.new('h', me); bpy.context.scene.collection.objects.link(ob); m = ob.modifiers.new('d', 'DECIMATE'); m.ratio = share; m.use_collapse_triangulate = True; P2, T2, U2 = mesh_of(ob)
            k = KDTree(len(P)); [k.insert(p, i) for i, p in enumerate(P)]; k.balance(); idx = np.array([k.find(Vector(p))[1] for p in P2]); kb = KDTree(len(T)); [kb.insert(p, i) for i, p in enumerate(P[T].mean(1))]; kb.balance(); bits = bits[np.array([kb.find(Vector(p))[1] for p in P2[T2].mean(1)])]; ao, lip, form = ao[idx], lip[idx], form[idx]; P, T, U = P2, T2, U2; bpy.data.objects.remove(ob, do_unlink=True)
        N = np.zeros_like(P); c = np.cross(P[T[:, 1]] - P[T[:, 0]], P[T[:, 2]] - P[T[:, 0]]); [np.add.at(N, T[:, i], c) for i in range(3)]; N = unit(N); parts = [(P, N, T, U, np.stack([ao, np.zeros(len(P)), lip, form], 1), bits, None)]
        EV, EF, EU = s.E
        if share < 1:
            me = bpy.data.meshes.new('e'); u = np.unique(EF); r = np.zeros(len(EV), int); r[u] = np.arange(len(u)); me.from_pydata(EV[u].tolist(), [], r[EF].tolist()); me.uv_layers.new(name='u').data.foreach_set('uv', EU.reshape(-1)); ob = bpy.data.objects.new('e', me); bpy.context.scene.collection.objects.link(ob); m = ob.modifiers.new('d', 'DECIMATE'); m.ratio = .22; m.use_collapse_triangulate = True; EV2, EF, EU = mesh_of(ob); k = KDTree(len(EV)); [k.insert(p, i) for i, p in enumerate(EV)]; k.balance(); idx = np.array([k.find(Vector(p))[1] for p in EV2]); EV, EN, EA = EV2, s.EN[idx], s.eao[idx]; bpy.data.objects.remove(ob, do_unlink=True)
        else: EN, EA = s.EN, s.eao
        top = np.clip((EV[:, 2] - s.eyez) / (.008 * s.k), 0, 1); parts.append((EV, EN, EF, s.eatlas(EU), np.stack([EA * (1 - .50 * top), np.ones(len(EV)), np.zeros(len(EV)), np.ones(len(EV))], 1), np.zeros(len(EF), int), np.ones(len(EV))))
        if s.spec.get('glasses') and share == 1: GV, GF = s.glasses(); GN = np.zeros_like(GV); c = np.cross(GV[GF[:, 1]] - GV[GF[:, 0]], GV[GF[:, 2]] - GV[GF[:, 0]]); [np.add.at(GN, GF[:, i], c) for i in range(3)]; parts.append((GV, unit(GN), GF, np.tile(s.metal, (len(GF), 3, 1)), np.tile([1., .7, 0, 1], (len(GV), 1)), np.zeros(len(GF), int), np.ones(len(GV))))
        out = [[] for _ in range(6)]; o = 0; tri = []; mask = []
        for P, N, T, U, col, b, hard in parts:
            key = np.concatenate([T.reshape(-1, 1), np.round(U.reshape(-1, 2) * 8192).astype(int)], 1); u, first, inv = np.unique(key, axis=0, return_index=True, return_inverse=True); v = u[:, 0]; inv = inv.reshape(-1, 3); uv = U.reshape(-1, 2)[first]; w = s.weights(P, hard); G = s.flip(P[v]); M = s.flip(N[v]); e1, e2 = G[inv[:, 1]] - G[inv[:, 0]], G[inv[:, 2]] - G[inv[:, 0]]; d1, d2 = uv[inv[:, 1]] - uv[inv[:, 0]], uv[inv[:, 2]] - uv[inv[:, 0]]; det = d1[:, 0] * d2[:, 1] - d2[:, 0] * d1[:, 1]; det = np.where(np.abs(det) < 1e-12, 1e-12, det)[:, None]
            tg = (e1 * d2[:, 1:] - e2 * d1[:, 1:]) / det; bt = (e2 * d1[:, :1] - e1 * d2[:, :1]) / det; TG, BT = np.zeros_like(G), np.zeros_like(G); [np.add.at(TG, inv[:, i], unit(tg)) for i in range(3)]; [np.add.at(BT, inv[:, i], unit(bt)) for i in range(3)]; TG = unit(TG - M * (TG * M).sum(1, keepdims=True)); sign = np.where((np.cross(M, TG) * BT).sum(1) < 0, -1., 1.)
            for a, x in zip(out, (G, M, np.concatenate([TG, sign[:, None]], 1), uv, col[v], w[v])): a.append(x)
            tri.append(inv + o); mask.append(b); o += len(v)
        return [np.concatenate(a) for a in out] + [np.concatenate(tri), np.concatenate(mask)]

    def pack(s, W):
        k = np.argsort(-W, 1)[:, :4]; q = np.take_along_axis(W, k, 1); q /= np.maximum(q.sum(1, keepdims=True), 1e-9); q = np.round(q * 255).astype(int); q[:, 0] += 255 - q.sum(1); return k.astype('u1'), np.clip(q, 0, 255).astype('u1')

    def write(s, folder, pictures):
        ws = lambda x: struct.pack('<i', len(x)) + x.encode(); buf = b'LKF1' + struct.pack('<6f', *s.tone, *s.spec['hair']) + struct.pack('<i', len(s.names)) + b''.join(ws(b) for b in s.names) + struct.pack('<i', len(s.covers)) + b''.join(ws(b) for b in s.covers) + struct.pack('<i', 2); told = []
        for level in (0, 1):
            G, N, TG, uv, col, W, T, M = s.skin(1. if level == 0 else .26); i, w = s.pack(W); a = np.zeros(len(G), dtype=[('p', '<f4', 3), ('n', 'i1', 4), ('t', 'i1', 4), ('uv', '<f4', 2), ('c', 'u1', 4), ('i', 'u1', 4), ('w', 'u1', 4)]); a['p'] = G; a['n'][:, :3] = np.round(N * 127); a['t'] = np.round(TG * 127); a['uv'] = uv; a['c'] = np.round(np.clip(col, 0, 1) * 255); a['i'] = i; a['w'] = w
            body = np.cumsum([k == 0 for k in s.kind]); use = [(k, x) for k, x in enumerate(s.strands) if level == 0 or (s.kind[k] == 0 and body[k] % 2 == 0) or (s.kind[k] == 5 and k % 3 == 0)]; pts = []; heads = []; o = 0
            for k, (p, n, x, num, lay, wd) in use:
                if level: j = np.unique(np.round(np.linspace(0, len(p) - 1, max(3, len(p) // 2))).astype(int)); p, n, x, lay, wd = p[j], n[j], x[j], lay[j], wd[j] * 1.9
                heads.append((o, len(p), s.sbits[k])); o += len(p); pts.append((p, n, x, np.full(len(p), num), lay, wd))
            h = np.zeros(len(heads), dtype=[('s', '<i4'), ('m', '<u2'), ('b', '<u2')]); h['s'], h['m'], h['b'] = zip(*heads) if heads else ((), (), ()); q = [np.concatenate([x[j] for x in pts]) for j in range(6)]; Wh = s.weights(q[0], step(s.chin - .02, s.chin + .03, q[0][:, 2])); i, w = s.pack(Wh)
            r = np.zeros(len(q[0]), dtype=[('p', '<f4', 3), ('n', 'i1', 4), ('c', 'u1', 4), ('i', 'u1', 4), ('w', 'u1', 4)]); r['p'] = s.flip(q[0]); r['n'][:, :3] = np.round(s.flip(q[1]) * 127); tilt = np.repeat(np.array([np.random.default_rng(k).uniform(-1, 1) * (.35 if x[5].max() > .008 else 1.) for k, x in use]), [len(x[0]) for x in pts]); r['n'][:, 3] = np.round(tilt * 127); r['c'] = np.round(np.clip(np.stack([q[2], q[3], q[4], q[5] / WIDE], 1), 0, 1) * 255); r['i'] = i; r['w'] = w
            buf += struct.pack('<iiii', len(a), len(T), len(h), len(r)) + a.tobytes() + T[:, ::-1].astype('<i4').tobytes() + M.astype('<u2').tobytes() + h.tobytes() + r.tobytes(); told.append('%d+%d tri' % (len(T), 2 * (len(r) - len(h))))
        name = 'face_%s_%s' % (s.key, s.name); open(os.path.join(folder, name + '.bytes'), 'wb').write(buf); im = bpy.data.images.new(name, SIZE, SIZE); im.pixels.foreach_set(np.concatenate([s.pic, np.ones((SIZE, SIZE, 1))], 2).astype('f4').ravel()); im.filepath_raw = os.path.join(pictures, name + '.jpg'); im.file_format = 'JPEG'
        bpy.context.scene.render.image_settings.quality = 93; im.save(quality=93); print('SAVED %s %d kb, %s, tone %s, hidden by outfits %s' % (name, len(buf) // 1024, ' / '.join(told), np.round(s.tone, 3), {n: int((s.bits >> j & 1).sum()) for j, n in enumerate(s.covers)})); s.picture = im


def preview(heads, body, path):
    """Every head beside the others on the old shoulders, lit like a studio."""
    [bpy.data.objects.remove(o, do_unlink=True) for o in list(bpy.data.objects)]; sc = bpy.context.scene; sc.render.engine = 'CYCLES'; sc.cycles.samples = 40; sc.cycles.use_denoising = True
    try:
        pr = bpy.context.preferences.addons['cycles'].preferences; pr.compute_device_type = 'OPTIX'; pr.get_devices(); [setattr(d, 'use', True) for d in pr.devices]; sc.cycles.device = 'GPU'
    except Exception as e: print('CPU render', e)
    w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.42, .45, .50, 1); w.node_tree.nodes['Background'].inputs[1].default_value = .55
    for i, h in enumerate(heads):
        x = i * .36; shift = np.array([x, 0, -h.eyez]); me = bpy.data.meshes.new('f'); P = np.concatenate([h.P, h.E[0]]) + shift; T = np.concatenate([h.T, h.E[1] + len(h.P)]); U = np.concatenate([h.A, h.eatlas(h.E[2])]); me.from_pydata(P.tolist(), [], T.tolist()); me.uv_layers.new(name='u').data.foreach_set('uv', U.reshape(-1)); me.polygons.foreach_set('use_smooth', [True] * len(T)); ob = bpy.data.objects.new('f', me); sc.collection.objects.link(ob)
        m = bpy.data.materials.new('skin'); m.use_nodes = True; nt = m.node_tree; b = nt.nodes['Principled BSDF']; t = nt.nodes.new('ShaderNodeTexImage'); t.image = h.picture; nt.links.new(t.outputs[0], b.inputs['Base Color']); b.inputs['Roughness'].default_value = .5; b.inputs['Subsurface Weight'].default_value = .12; b.inputs['Subsurface Scale'].default_value = .01; me.materials.append(m)
        V = []; F = []; o = 0; C_ = []
        for (p, n, a, num, lay, wd) in h.strands:
            d = unit(np.gradient(p, axis=0)); side = unit(np.cross(d, n)); V += [p + side * wd[:, None] / 2 + shift, p - side * wd[:, None] / 2 + shift]; k = len(p); j = np.arange(k - 1) + o; F.append(np.stack([j, j + 1, j + k + 1, j + k], 1)); c = np.array(h.spec['hair']) * (.65 + .7 * ((num * 91.7) % 1)) * (.45 + .55 * lay)[:, None]; C_ += [c, c]; o += 2 * k
        me = bpy.data.meshes.new('h'); me.from_pydata(np.concatenate(V).tolist(), [], np.concatenate(F).tolist()); at = me.color_attributes.new('c', 'FLOAT_COLOR', 'POINT'); at.data.foreach_set('color', np.concatenate([np.concatenate(C_), np.ones((o, 1))], 1).ravel()); ob = bpy.data.objects.new('h', me); sc.collection.objects.link(ob); m = bpy.data.materials.new('hair'); m.use_nodes = True; nt = m.node_tree; b = nt.nodes['Principled BSDF']; t = nt.nodes.new('ShaderNodeVertexColor'); t.layer_name = 'c'; nt.links.new(t.outputs[0], b.inputs['Base Color']); b.inputs['Roughness'].default_value = .42; me.materials.append(m)
        me = bpy.data.meshes.new('b'); V, T, W, names = body; hn = W[:, names.index('Head')] + W[:, names.index('neck_01')] >= .55; me.from_pydata((V + shift).tolist(), [], T[~hn[T].all(1)].tolist()); me.polygons.foreach_set('use_smooth', [True] * len(me.polygons)); ob = bpy.data.objects.new('b', me); sc.collection.objects.link(ob); m = bpy.data.materials.new('b'); m.use_nodes = True; m.node_tree.nodes['Principled BSDF'].inputs[0].default_value = (*np.clip(h.tone, 0, 1), 1); me.materials.append(m)
    for loc, e, sz in (((-1.2, -2.2, 1.6), 60, .8), ((2.6, -1.0, .8), 22, 1.6), ((.6, 1.8, 1.4), 40, .8)): l = bpy.data.lights.new('l', 'AREA'); l.energy = e; l.size = sz; ob = bpy.data.objects.new('l', l); ob.location = loc; ob.rotation_euler = (Vector((.6, 0, 0)) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler(); sc.collection.objects.link(ob)
    cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.type = 'ORTHO'; n = len(heads); cam.data.ortho_scale = .36 * n; sc.render.resolution_x = 380 * n; sc.render.resolution_y = 430; cx = .18 * (n - 1); sc.view_settings.view_transform = 'Standard'
    for tag, ang in (('front', 22), ('side', 112)):
        d = Vector((math.sin(math.radians(ang)) * (1 if tag == 'front' else 1), -math.cos(math.radians(ang)), .05));
        for o in bpy.data.objects:
            if o.type == 'MESH': pass
        cam.location = Vector((cx, 0, -.015)) + Vector((0, -3, .1)); cam.rotation_euler = (Vector((cx, 0, -.015)) - cam.location).to_track_quat('-Z', 'Y').to_euler()
        for i, o in enumerate([o for o in bpy.data.objects if o.type == 'MESH']):
            k = i // 3 if False else None
        for g, h in enumerate(heads):
            for o in [o for o in bpy.data.objects if o.type == 'MESH' and o.get('g', -1) == g]: pass
        sc.render.filepath = path.replace('.png', '_%s.png' % tag); spin(heads, math.radians(-ang)); bpy.ops.render.render(write_still=True); spin(heads, math.radians(ang))
    print('PREVIEW', path)


def spin(heads, a):
    """Turns every head on its own spot."""
    ob = [o for o in bpy.data.objects if o.type == 'MESH']; ob.sort(key=lambda o: 0); c, s = math.cos(a), math.sin(a)
    for o in ob:
        me = o.data; V = np.empty(len(me.vertices) * 3); me.vertices.foreach_get('co', V); V = V.reshape(-1, 3); i = round(float(np.median(V[:, 0])) / .36); x = i * .36; q = V[:, 0] - x; y = V[:, 1] - heads[0].c[1]; V[:, 0] = x + c * q - s * y; V[:, 1] = heads[0].c[1] + s * q + c * y; me.vertices.foreach_set('co', V.ravel()); me.update()


def main():
    import addon_utils
    addon_utils.enable('bl_ext.blender_org.mpfb', default_set=False, persistent=False); t0 = time.time(); file, key, outfits, out, pictures, shot = A[:6]; want = A[6:]; flip = (lambda P: P[..., [0, 2, 1]]) if key in ('men', 'women') else (lambda P: P * np.array([-1., 1, 1])); os.makedirs(out, exist_ok=True); os.makedirs(pictures, exist_ok=True)
    P = [p for p in read(file) if 'Skin' in p['name'] or p['name'] == 'Body'][0]; body = (flip(P['V']), P['T'][0][:, ::-1], P['W'], P['bones']); cover = covers(outfits, key, flip); Head.bodyV, Head.bodyT = body[0], body[1]; heads = []
    for name, spec in PEOPLE[key].items():
        if want and name not in want: continue
        try: h = Head(key, name, spec, body, flip, cover); h.write(out, pictures); heads.append(h); print('DONE %s %.0f s' % (name, time.time() - t0), flush=True)
        except Exception: traceback.print_exc(); print('FAILED', name, flush=True)
    if heads: preview(heads, body, shot)


if __name__ == '__main__': main()
