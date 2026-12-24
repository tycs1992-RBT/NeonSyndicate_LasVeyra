"""Look Revamp: pictures of the gauntlet forms, mastery clusters and Bond Form pieces on Malik's own coat (used by arm_forms.py).

Nothing here goes into the game. The coat comes from the game's wardrobe files; its arms are first hung straight down as the
game's rig does at rest and then posed. World axes: +x his right, +y ahead, +z up, the same as the parts have before they are
written (in the game that is x, z, y). The surfaces imitate the game's own crystal, glass and worn metal materials.
"""
import bpy, os, math, struct
import numpy as np
from mathutils import Vector
import kitlib
from arm_parts import A, U, L

S_ = 1.03                                   # body scale of the game's Malik
SHOULDER = A(.2065, 0, 1.5244); UPPER, FORE = .29 * S_, .26 * S_
CHEST = A(0, 0, 1.29 * S_)
# body, deep, light of the heart, hottest light, strength of the cracks, cloudiness: the numbers of LookArmShape.Lit
STONE = {'ember': ((.40, .030, .020), (.075, .004, .005), (1.9, .26, .025), (3.1, 1.10, .14), 1.05, .04), 'hot': ((.62, .095, .020), (.20, .018, .006), (2.7, .70, .07), (4.2, 2.1, .40), 1.20, .05),
         'storm': ((.34, .80, .80), (.05, .30, .34), (.05, .55, .58), (.12, .60, .66), .20, .50), 'void': ((.020, .017, .028), (.004, .003, .008), (.05, .010, .15), (.16, .05, .36), .10, 0.),
         'voidlit': ((.16, .05, .34), (.05, .012, .12), (.95, .26, 2.3), (1.6, .70, 3.2), .60, .05), 'quartz': ((.70, .84, .90), (.30, .46, .56), (.16, .42, .55), (.40, .85, 1.0), .22, .45),
         'core': ((.86, .80, .95), (.36, .28, .52), (.70, .50, 1.1), (1.5, 1.3, 1.9), .30, .10)}
LIGHT = {'spark': (.80, .88, 1., 3.2), 'crack': (.70, .93, 1., 1.5), 'coal': (1., .42, .08, 2.6)}
CLEAR = {'glass': (.62, .87, 1., .36), 'ice': (.66, .89, 1., .58)}
WORN = {'steel': (.36, .35, .35, .85, .38), 'brass': (.60, .45, .22, .9, .34), 'iron': (.105, .095, .090, .8, .50), 'gold': (.86, .62, .22, .95, .26), 'copper': (.66, .36, .20, .92, .32), 'brick': (.27, .125, .085, 0., .88), 'coat': (.060, .062, .068, 0., .75), 'linen': (.20, .17, .14, 0, .9), 'vest': (.10, .075, .06, 0, .8), 'metal': (.5, .4, .25, 1, .4),
        'leather': (.115, .070, .045, 0., .62), 'leather2': (.085, .055, .038, 0., .60), 'scarf': (.13, .10, .09, 0, .9), 'denim': (.07, .075, .09, 0, .85), 'skin': (.42, .27, .20, 0, .5), 'hair': (.10, .045, .025, 0, .6), 'crystal': (.3, .1, .5, 0, .2), 'floor': (.115, .110, .105, 0., .70)}


def lkw(path, level=0):
    """a wardrobe file: points, normals, slot per point, faces, weights and bone names"""
    b = open(path, 'rb').read(); at = 16

    def i4(): nonlocal at; v = struct.unpack_from('<i', b, at)[0]; at += 4; return v
    def word(): nonlocal at; n = i4(); t = b[at:at + n].decode(); at += n; return t
    names = [word() for _ in range(i4())]; slots = [word() for _ in range(i4())]; lv = i4()
    for l in range(lv):
        nv, nf = i4(), i4(); a = np.frombuffer(b, np.dtype([('p', '<f4', 3), ('n', 'i1', 4), ('c', 'u1', 4), ('i', 'u1', 4), ('w', 'u1', 4)]), nv, at); at += nv * 28; f = np.frombuffer(b, '<u2', nf * 3, at).reshape(-1, 3).astype(int); at += nf * 6
        if l == min(level, lv - 1): break
    W = np.zeros((nv, len(names))); [np.add.at(W, (np.arange(nv), a['i'][:, k]), a['w'][:, k] / 255.) for k in range(4)]
    return a['p'].astype(float) * [1, -1, 1], np.minimum(a['c'][:, 2] // 25, len(slots) - 1), slots, f, W, names


def turn(axis, deg):
    a = U(axis); c, s = math.cos(math.radians(deg)), math.sin(math.radians(deg)); K = np.array([[0, -a[2], a[1]], [a[2], 0, -a[0]], [-a[1], a[0], 0]]); return np.eye(3) + s * K + (1 - c) * K @ K


def arc(a, b):
    a, b = U(a), U(b); v = np.cross(a, b); c = a @ b; K = np.array([[0, -v[2], v[1]], [v[2], 0, -v[0]], [-v[1], v[0], 0]]); return np.eye(3) + K + K @ K / (1 + c)


class Pose:
    """where the arm bones stand: turns of upper arm, forearm and hand per side (1 right, -1 left)"""
    def __init__(s, right, left):
        s.R = {}; s.P = {}
        for sd, (out, ahead, roll, bend, wr) in ((1, right), (-1, left)):
            u = turn((0, 1, 0), -sd * out) @ turn((1, 0, 0), ahead) @ turn((0, 0, 1), sd * roll); f = u @ turn((1, 0, 0), bend); h = f @ turn((0, 1, 0), 0) @ turn((1, 0, 0), wr); p = SHOULDER * [sd, 1, 1]; e = p + u @ A(0, 0, -UPPER); w = e + f @ A(0, 0, -FORE)
            s.R[sd] = (u, f, h); s.P[sd] = (p, e, w)
    def put(s, V, bone, sd):
        """points of a part in the axes of its bone (0 upper arm, 1 forearm, 2 hand, 3 chest) to the world"""
        V = np.asarray(V, float) * [sd, 1, 1]
        return V + CHEST if bone == 3 else V @ s.R[sd][bone].T + s.P[sd][bone]


def dressed(folder, pose, files=('malik_base_shell', 'malik_base_hands', 'malik_base_legs'), level=1):
    """Malik's clothes, hung on the game's bones and posed: list of (points, faces, slot)"""
    out = []
    for name in files:
        p = os.path.join(folder, name + '.bytes')
        if not os.path.exists(p): continue
        V, sl, slots, F, W, names = lkw(p, level); ix = names.index; new = V.copy(); acc = np.zeros_like(V); tot = np.zeros(len(V))
        for sd, q in ((1, '_r'), (-1, '_l')):
            E, H = A(.3625 * sd, .0285, 1.3040), A(.5116 * sd, .2299, 1.1657); up = U(A(.186 * sd, .020, 1.532) - E); S = E + up * UPPER; kn = H + (H - E) * .35 + A(0, .012, -.012)
            Ru, Rf = arc(E - S, A(0, 0, -1)), arc(H - E, A(0, 0, -1)); Rh = Rf; u, f, h = pose.R[sd]; ps, pe, pw = pose.P[sd]
            for bones, J, R0, R1, P1 in ((['upperarm' + q], S, Ru, u, ps), (['lowerarm' + q], E, Rf, f, pe), ([n for n in names if n.endswith(q) and n.split('_')[0] in ('hand', 'index', 'middle', 'ring', 'pinky', 'thumb')], H, Rh, h, pw)):
                w = W[:, [ix(b) for b in bones]].sum(1); acc += w[:, None] * ((V - J) @ (R1 @ R0).T + P1); tot += w
        new = acc + (1 - tot)[:, None] * V
        for k, n in enumerate(slots): f = F[(sl[F] == k).all(1)]; out.append((new, f, n)) if len(f) else None
    return out


class Studio:
    def __init__(s):
        for o in list(bpy.data.objects): bpy.data.objects.remove(o, do_unlink=True)
        s.mats = {}; s.sc = bpy.context.scene

    def mat(s, n):
        if n in s.mats: return s.mats[n]
        m = bpy.data.materials.new(n); m.use_nodes = True; T = m.node_tree; N = T.nodes; P = N['Principled BSDF']; I = P.inputs; k = T.links.new; col = N.new('ShaderNodeVertexColor'); col.layer_name = 'Col'; sep = N.new('ShaderNodeSeparateColor'); k(col.outputs[0], sep.inputs[0])

        def math_(op, a, b): q = N.new('ShaderNodeMath'); q.operation = op; [k(v, q.inputs[i]) if hasattr(v, 'is_linked') else setattr(q.inputs[i], 'default_value', v) for i, v in enumerate((a, b))]; return q.outputs[0]
        def mix(f, a, b): q = N.new('ShaderNodeMix'); q.data_type = 'RGBA'; k(f, q.inputs[0]); q.inputs[6].default_value = (*a, 1); q.inputs[7].default_value = (*b, 1); return q.outputs[2]
        if n in STONE:
            body, deep, light, hot, crack, cloud = STONE[n]; geo = N.new('ShaderNodeTexCoord'); noise = N.new('ShaderNodeTexNoise'); noise.inputs['Scale'].default_value = 26; noise.inputs['Detail'].default_value = 2; k(geo.outputs['Object'], noise.inputs['Vector']); band = N.new('ShaderNodeTexNoise'); band.inputs['Scale'].default_value = 15; k(geo.outputs['Object'], band.inputs['Vector']); wear = math_('MULTIPLY', math_('SUBTRACT', sep.outputs[1], .56), 2.6); wear.node.use_clamp = True
            r = math_('POWER', math_('SUBTRACT', 1., math_('MULTIPLY', math_('ABSOLUTE', math_('SUBTRACT', noise.outputs[0], .5), 0), 21.)), 3.); r.node.inputs[0].links[0].from_node.use_clamp = True; c = mix(math_('ADD', band.outputs[0], math_('MULTIPLY', wear, .5)), deep, tuple(min(1, b * 1.25) for b in body)); k(c, I['Base Color'])
            shade = math_('ADD', .55, math_('MULTIPLY', sep.outputs[0], .45)); em = N.new('ShaderNodeEmission'); v = mix(r, tuple(a * .11 + b * .02 for a, b in zip(light, hot)), tuple(a * (.12 + .34 * crack) + b * (.02 + .12 * crack) for a, b in zip(light, hot))); k(v, I['Emission Color']); k(shade, I['Emission Strength']); I['Roughness'].default_value = .07 + cloud * .22; I['Coat Weight'].default_value = .35; I['Coat Roughness'].default_value = .05; N.remove(em)
        elif n in LIGHT: r, g, b, e = LIGHT[n]; I['Base Color'].default_value = (r * .5, g * .5, b * .5, 1); I['Emission Color'].default_value = (r, g, b, 1); I['Emission Strength'].default_value = e
        elif n in CLEAR:
            r, g, b, a = CLEAR[n]; tr = N.new('ShaderNodeBsdfTransparent'); gl = N.new('ShaderNodeBsdfGlossy'); gl.inputs['Roughness'].default_value = .06; di = N.new('ShaderNodeEmission'); di.inputs[0].default_value = (r, g, b, 1); di.inputs[1].default_value = .62; fr = N.new('ShaderNodeFresnel'); fr.inputs[0].default_value = 1.35; m1 = N.new('ShaderNodeMixShader'); m1.inputs[0].default_value = a; k(tr.outputs[0], m1.inputs[1]); k(di.outputs[0], m1.inputs[2]); m2 = N.new('ShaderNodeMixShader'); k(math_('ADD', .05, math_('MULTIPLY', fr.outputs[0], .75)), m2.inputs[0]); k(m1.outputs[0], m2.inputs[1]); k(gl.outputs[0], m2.inputs[2]); k(m2.outputs[0], N['Material Output'].inputs[0])
        else:
            r, g, b, metal, rough = WORN.get(n, (.4, .4, .4, 0, .7)); shade = math_('ADD', .26, math_('MULTIPLY', sep.outputs[0], .74)); q = N.new('ShaderNodeMix'); q.data_type = 'RGBA'; q.blend_type = 'MULTIPLY'; q.inputs[0].default_value = 1; q.inputs[6].default_value = (r, g, b, 1); k(shade, q.inputs[7]); k(q.outputs[2], I['Base Color']); I['Metallic'].default_value = metal; I['Roughness'].default_value = rough
            if n in ('coat', 'leather', 'leather2', 'brick', 'floor'): bump = N.new('ShaderNodeBump'); tx = N.new('ShaderNodeTexNoise'); tx.inputs['Scale'].default_value = 90 if n != 'floor' else 9; tx.inputs['Detail'].default_value = 5; bump.inputs['Strength'].default_value = .30; bump.inputs['Distance'].default_value = .004 if n != 'floor' else .03; k(tx.outputs[0], bump.inputs['Height']); k(bump.outputs[0], I['Normal'])
        s.mats[n] = m; return m

    def mesh(s, V, T, slots, sl=None, N=None, C=None, smooth=True):
        me = bpy.data.meshes.new('m'); me.from_pydata(np.asarray(V).tolist(), [], np.asarray(T).tolist()); me.update(); [me.materials.append(s.mat(n)) for n in slots]
        if sl is not None: me.polygons.foreach_set('material_index', np.asarray(sl).astype(np.int32))
        a = me.color_attributes.new('Col', 'FLOAT_COLOR', 'CORNER'); a.data.foreach_set('color', (np.ones((len(T) * 3, 4)) if C is None else C.reshape(-1, 4)).astype(np.float32).ravel()); me.polygons.foreach_set('use_smooth', [smooth] * len(T))
        if N is not None: me.normals_split_custom_set(np.asarray(N).reshape(-1, 3).tolist())
        o = bpy.data.objects.new('o', me); s.sc.collection.objects.link(o); return o

    def part(s, r, place, flip=False):
        """a finished part; place moves its points into the world"""
        V, T, N, C, sl, names, uv = r; W = place(V); n = place(V[T].reshape(-1, 3) + N.reshape(-1, 3) * 1e-3) - W[T].reshape(-1, 3); n = n / np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-9); n = n.reshape(-1, 3, 3)
        if flip: T, n, C = T[:, ::-1], n[:, ::-1], C[:, ::-1]
        return s.mesh(W, T, names, sl, n, C)

    def lights(s, sky=(.36, .42, .52), ground=(.10, .095, .09), sun=3.2, sundir=(.45, .35, .8), strength=.75):
        wo = bpy.data.worlds.new('w'); s.sc.world = wo; wo.use_nodes = True; T = wo.node_tree; N = T.nodes; tc = N.new('ShaderNodeTexCoord'); sp = N.new('ShaderNodeSeparateXYZ'); T.links.new(tc.outputs['Generated'], sp.inputs[0]); cr = N.new('ShaderNodeValToRGB'); e = cr.color_ramp.elements; e[0].position = .38; e[0].color = (*ground, 1); e[1].position = .62; e[1].color = (*sky, 1); q = cr.color_ramp.elements.new(.5); q.color = tuple((a + b) * .62 for a, b in zip(sky, ground)) + (1,); mp = N.new('ShaderNodeMath'); mp.operation = 'MULTIPLY_ADD'; mp.inputs[1].default_value = .5; mp.inputs[2].default_value = .5; T.links.new(sp.outputs[2], mp.inputs[0]); T.links.new(mp.outputs[0], cr.inputs[0]); T.links.new(cr.outputs[0], N['Background'].inputs[0]); N['Background'].inputs[1].default_value = strength
        l = bpy.data.lights.new('sun', 'SUN'); l.energy = sun; l.angle = .03; l.color = (1, .95, .88); o = bpy.data.objects.new('sun', l); o.rotation_euler = Vector(sundir).to_track_quat('Z', 'Y').to_euler(); s.sc.collection.objects.link(o)

    def shoot(s, path, eye, look, lens=50, size=(760, 640), spp=24):
        sc = s.sc; cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.lens = lens; cam.data.clip_start = .01; cam.location = Vector(eye); cam.rotation_euler = (Vector(look) - Vector(eye)).to_track_quat('-Z', 'Y').to_euler(); sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = spp; sc.cycles.use_denoising = True; sc.render.threads_mode = 'FIXED'; sc.render.threads = 4; sc.cycles.max_bounces = 5; sc.cycles.transparent_max_bounces = 16; sc.cycles.sample_clamp_indirect = 3
        sc.render.resolution_x, sc.render.resolution_y = size; sc.view_settings.view_transform = 'AgX' if 'AgX' in [v.name for v in bpy.types.ColorManagedViewSettings.bl_rna.properties['view_transform'].enum_items] else 'Filmic'; sc.view_settings.look = 'AgX - Medium High Contrast' if sc.view_settings.view_transform == 'AgX' else 'None'; sc.render.image_settings.file_format = 'JPEG'; sc.render.image_settings.quality = 90; sc.render.filepath = path; bpy.ops.render.render(write_still=True); print('SHOT', path, flush=True)


# upper arm out, ahead, roll; bend of the elbow; bend of the wrist
FIGHT = Pose((40, 46, -20, 34, 0), (46, 40, -26, 44, 0)); REST = Pose((9, 2, 0, 16, 0), (9, 2, 0, 16, 0)); HELD = Pose((62, 70, -30, 14, 0), (14, 12, 0, 40, 0)); AIM = Pose((8, 84, 0, 6, 0), (10, 40, -20, 78, 0))


def bone_of(name, pivots):
    """bone and place of a part's pivot, in the axes of the parts; both sides or not"""
    import arm_ranks, bond_parts
    if name in bond_parts.HANG and bond_parts.HANG[name][1]: b, at, two = bond_parts.HANG[name]; return b, A(*at), two
    p = pivots[name]; return 0 if name in arm_ranks.UPPER or name.endswith('_shoulder') else 1, A(p[2], p[1], -p[0]), True


def load(path):
    """a finished part from its file (finest level), in the same shape make() gives it back"""
    b = open(path, 'rb').read(); at = 4; I = lambda o: struct.unpack_from('<i', b, o)[0]; at += 4; nv, ns = I(at), I(at + 4); at += 8; names = []; run = []
    for k in range(ns): n = I(at); names.append(b[at + 4:at + 4 + n].decode()); at += 4 + n; run.append((I(at), I(at + 4))); at += 8
    d = np.frombuffer(b, np.dtype([('p', '<f4', 3), ('n', 'i1', 4), ('c', 'u1', 4), ('t', '<f2', 2)]), nv, at); at += nv * 24; T = np.frombuffer(b, '<u4', sum(c for _, c in run), at).reshape(-1, 3).astype(int)[:, ::-1]; sl = np.concatenate([np.full(c // 3, k) for k, (_, c) in enumerate(run)]); flip = lambda q: q[:, [0, 2, 1]]
    return flip(d['p'].astype(float)), T, flip(d['n'][:, :3] / 127.)[T], (d['c'] / 255.)[T], sl, names, None


def chain(st, link, tip, start, ahead, side, n=10, step=.180):
    """the whip as the game lays it: links along a curve that swings to the side and curls at its end"""
    p = np.array(start); d = U(ahead); ax = U(np.cross(d, side))
    for i in range(n + 1):
        d = turn(ax, 2.0 + i * 3.1) @ d; q = turn(ax, 2) @ d; R = np.stack([U(np.cross(d, ax)), d, ax], 1)
        if np.linalg.det(R) < 0: R[:, 0] *= -1
        if i < n: c = p + d * step * .5; st.part(link, lambda V, R=R, c=c: V @ R.T + c); p = p + d * step
        else: st.part(tip, lambda V, R=R, c=p: V @ R.T + c)


def string(st, pose, a, b, nock, bone=1, sd=1, r=.0022):
    k = kitlib.Kit(1, 0)
    for q in (a, b): k.tube([q, nock], r, 5, 'crack', cap=False)
    V, T, rnd, sm, sl, uv, pc = k.arrays(); st.mesh(pose.put(V, bone, sd), T, k.slots, sl)


def body(st, pose, wear, level=0, x=0., head=True):
    """Malik in his coat, with a plain head"""
    if wear: [st.mesh(V + A(x, 0, 0), F, [n]) for V, F, n in dressed(wear, pose, level=level)]
    else: k = kitlib.Kit(1, 0); k.lathe(0, 0, [(.045, -L), (.052, -L + .02), (.060, -.20), (.066, -.10), (.068, .0), (.062, .10), (.03, .16)], 22, 'coat', 0); k.lathe(0, 0, [(.022, -L - .118), (.040, -L - .10), (.043, -L - .05), (.034, -L)], 16, 'skin', 0); V, T, rnd, sm, sl, uv, pc = k.arrays(); st.mesh(pose.put(V, 1, 1) + A(x, 0, 0), T, k.slots, sl)
    if head: h = kitlib.Kit(1, 0); h.lathe(x, .02, [(.03, 1.60), (.085, 1.66), (.108, 1.76), (.098, 1.84), (.05, 1.885)], 16, 'hair', 0); V, T, rnd, sm, sl, uv, pc = h.arrays(); st.mesh(V, T, h.slots, sl)


def ground(st): k = kitlib.Kit(1, 0); k.add(A(-9, -9, 0, 9, -9, 0, 9, 9, 0, -9, 9, 0).reshape(4, 3), [(0, 1, 2, 3)], None, False, 'floor'); V, T, rnd, sm, sl, uv, pc = k.arrays(); st.mesh(V, T, k.slots, sl)


def hang(st, res, pivots, pose, sides=(1, -1), x=0.):
    for n, r in res.items():
        if n not in pivots and not n.startswith('bond_'): continue
        bone, at, two = bone_of(n, pivots)
        for sd in sides if two else (1,): st.part(r, lambda V, at=at, bone=bone, sd=sd: pose.put(V + at, bone, sd) + A(x, 0, 0), sd < 0)


def picture(kind, res, pivots, folder, wear=None, kit=None, views=None):
    """a close look and the player's view of one form"""
    import arm_ranks
    os.makedirs(folder, exist_ok=True); short = kind.replace('arm_', '')
    if kind == 'ranks':                 # the four families side by side at rest, from behind on the outside; the roots of the first forms with them
        for view in ('ranks', 'ranks_front'):
            st = Studio(); ground(st)
            for i, f in enumerate(arm_ranks.FAMILIES): x = (i - 1.5) * 1.05; body(st, REST, wear, 1, x); hang(st, {n: r for n, r in res.items() if f in n}, pivots, REST, x=x); p = os.path.join(kit or '', 'arm_%s_roots.bytes' % ('glass' if f == 'glass' else f))
            st.lights(sun=3.2, sundir=(.55, -.45, .75) if view == 'ranks' else (.45, .55, .75)); s_ = -1 if view == 'ranks' else 1; st.shoot(os.path.join(folder, view + '.jpg'), A(1.3 if s_ < 0 else -.6, s_ * 4.3, 1.75), A(0, 0, 1.18), 45, (1300, 620), 20)
        return
    if kind == 'core':
        st = Studio(); body(st, HELD, wear, 0, 0, False); roots = ap_make_cache.get('roots') or {}; hang(st, {**roots, 'arm_core_gem': res['arm_core_gem']}, pivots, HELD, (1,)); g = arm_ranks.GEM
        for i in range(10): a = math.pi / 2 - i * 2 * math.pi / 10; o = A(math.cos(a), math.sin(a), 0); d = U(o * .80 + A(0, 0, .60)); p = g + o * .0262 + A(0, 0, .002); side = U(np.cross(d, (0, 0, 1))); R = np.stack([side, d, np.cross(side, d)], 1); st.part(res['arm_core_shard'], lambda V, R=R, p=p: HELD.put((V @ R.T + p)[:, [2, 1, 0]] * A(1, 1, -1), 1, 1))
        c = HELD.put(A(g[2], g[1], -g[0]), 1, 1); b = HELD.R[1][1] @ A(1, 0, 0); t = HELD.R[1][1] @ A(0, 1, 0); st.lights(sun=2.4, sundir=tuple(b * .8 + A(0, 0, .8) + t * .4)); st.shoot(os.path.join(folder, 'core_close.jpg'), c + U(b + t * .45 + A(0, 0, .2)) * .42, c, 50, (640, 560)); return
    if any(n.startswith('bond_') for n in res):
        for view in ('back', 'front'):
            st = Studio(); ground(st); body(st, REST, wear, 0); hang(st, res, pivots, REST); s_ = -1 if view == 'back' else 1; st.lights(sun=3.2, sundir=(.55 * -s_, .5 * s_, .75)); st.shoot(os.path.join(folder, 'bond_%s_%s.jpg' % (short, view)), A(.75 if view == 'back' else -.85, s_ * 2.55, 1.72), A(0, 0, 1.30), 38 if short != 'glint' else 32, (860, 700)); st = None
        return
    for view in views or ('close', 'play'):
        st = Studio(); bow = 'bow' in kind; pose = AIM if bow else HELD if view == 'close' else FIGHT; body(st, pose, wear, 0 if view == 'close' else 1, 0, view != 'close'); hang(st, res, pivots, pose, (1,) if view == 'close' or bow else (1, -1))
        for lk, tp in (('arm_whip_link', 'arm_whip_tip'), ('arm_hook_link', 'arm_hook_head')):
            if lk in res: a = pose.put(A(0, 0, -(L + .235)), 1, 1); f = pose.R[1][1] @ A(0, 0, -1); chain(st, res[lk], res[tp], a, f, A(-.6, .1, .5) if view == 'close' else A(1, .2, -.35), **({} if 'whip' in lk else dict(n=12, step=.115)))
        if 'arm_bow_arrow' in res: k = A(.080, 0, -.02); string(st, pose, A(.080, .585, -.158), A(.080, -.585, -.158), k); R = pose.R[1][1]; M = np.stack([R @ A(1, 0, 0), R @ A(0, 0, -1), R @ A(0, 1, 0)], 1); o = pose.put(k, 1, 1); st.part(res['arm_bow_arrow'], lambda V: V @ M.T + o)
        if view == 'close':
            c = pose.put(A(.02, 0, -.40 if bow else -.42), 1, 1); f = pose.R[1][1] @ A(0, 0, -1); b = pose.R[1][1] @ A(1, 0, 0); t = pose.R[1][1] @ A(0, 1, 0); far = {'whip': 2.0, 'bow': 2.3, 'scythe': 2.05, 'maul': 1.7, 'spear': 2.7, 'hook': 2.0, 'fans': 1.7}.get(short, 1.45); st.lights(sun=2.2, sundir=tuple(b * .8 + A(0, 0, .9) + t * .5)); st.shoot(os.path.join(folder, short + '_close.jpg'), c + U(b * 1. + t * .42 + f * .12 + A(0, 0, .25)) * far, c + f * {'whip': .32, 'hook': .30, 'spear': .45}.get(short, .10), 50)
        else: ground(st); st.lights(sun=3.4, sundir=(-.5, -.35, .75)); st.shoot(os.path.join(folder, short + '_play.jpg'), A(.62, -2.35, 1.98), A(.10, .9, 1.16), 30, (900, 600))


ap_make_cache = {}


def grown(cs):
    """when each piece grows (start, end, long), read from the game's own tables so the pictures cannot drift from them"""
    import re; out = {}
    for f in ('LookArmRules.Forms.cs', 'LookArmRules.cs'):
        p = os.path.join(cs, f)
        if not os.path.exists(p): continue
        t = open(p).read()
        for m in re.finditer(r'(?:Arm|Fist)\("(\w+)", [^,]+, [^,]+, [^,]+, ([\d.]+)f?, ([\d.]+)f?, (true|false)', t): out[m[1]] = (float(m[2]), float(m[3]), m[4] == 'true')
        for m in re.finditer(r'On\("(\w+)", [^,]+, [^,]+, ([\d.]+)f?, ([\d.]+)f?, (true|false)', t): out[m[1]] = (float(m[2]), float(m[3]), m[4] == 'true')
    return out


def pair(done, right, left, g, pivots, folder, wear, cs):
    """two different forms, one on each arm, at a growth g (0.55 is how he walks about): the view the player has all the time"""
    tab = grown(cs); st = Studio(); pose = REST if g < .9 else FIGHT; ground(st); body(st, pose, wear, 0)
    for sd, kind in ((1, right), (-1, left)):
        for n, r in done[kind].items():
            if n not in pivots: continue
            a, b, lg = tab.get(n, (0., 1., False)); t = min(1., max(0., (g - a) / max(.01, b - a))); u = t - 1; k = 0. if t <= 0 else 1 + 2.2 * u ** 3 + 1.2 * u * u
            if k <= .001: continue
            w = min(1., max(0., .35 + .65 * k)) if lg else k; bone, at, two = bone_of(n, pivots); st.part(r, lambda V, at=at, bone=bone, sd=sd, sc=A(w, w, k): pose.put(V * sc + at, bone, sd), sd < 0)
    st.lights(sun=3.4, sundir=(-.5, -.35, .75)); far = g < .9
    st.shoot(os.path.join(folder, 'pair_%s_%s_%02d.jpg' % (right, left, round(g * 100))), A(.55, -1.95, 1.95) if far else A(.62, -2.35, 1.98), A(.0, .5, 1.02) if far else A(.10, .9, 1.16), 38 if far else 30, (900, 600))
