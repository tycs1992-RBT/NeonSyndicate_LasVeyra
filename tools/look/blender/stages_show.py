"""Loading pictures, proof renders (Look Revamp, sprint F4). Nothing here goes into the game.
Reads the stage layouts straight out of Core/LoadingStages.*.cs (the calls P, P3, T, B, Sun, Lamp, Glow, Floor and Shot, one
per line), loads the same kit files, and renders each stage twice (calm and bright) with the lights, fog, ambient and eye of
the code. Light units are converted (Unity point light I -> Blender watts I * 4 pi^3, sun I -> I * pi). Surfaces only imitate
the game's shaders, so colours are a guide and shapes, layers and layout are exact.
blender -b --factory-startup -t 4 -P stages_show.py -- <Runtime/Core folder> <kit folder> <out folder> [stage ...] [+sheet name ...]"""
import bpy, sys, os, re, math, struct
import numpy as np
from mathutils import Vector, Matrix

PI = math.pi
ROCKISH = ('ember', 'storm', 'void', 'glass', 'teal', 'violet', 'veil', 'quartz', 'ice', 'amethyst')
# body, inner light of the game's crystal families (LookMats.FamilyCrystal) and of the stage's own (LoadingStages.Skin)
CRYSTAL = {'ember': ((.34, .026, .022), (1.0, .16, .02)), 'storm': ((.36, .80, .80), (.06, .44, .48)), 'glass': ((.36, .55, .66), (.08, .18, .24)), 'quartz': ((.50, .47, .63), (.08, .16, .22)),
           'void': ((.034, .020, .058), (.25, .05, .62)), 'violet': ((.034, .020, .058), (.25, .05, .62)), 'veil': ((.05, .02, .07), (.9, .14, 1.0)), 'amethyst': ((.30, .15, .50), (.20, .06, .42)),
           'dawn': ((.80, .84, .96), (.30, .26, .34))}
OWN = {'hot': ((.62, .095, .02), (1.0, .30, .05)), 'pearl': ((.62, .66, .72), (.03, .05, .07)), 'membrane': ((.66, .50, .56), (.03, .02, .03)), 'heart': ((.50, .82, .92), (.22, .68, .86)),
       'rift': ((.30, .05, .45), (.80, .16, 1.0)), 'riftcore': ((.9, .6, 1.), (1., .72, 1.)), 'lid': ((.05, .05, .07), (0, 0, 0)), 'coals': ((.10, .085, .08), (1., .38, .08)), 'lamp': ((.5, .35, .2), (1., .62, .26))}
FLAT = {'stone': (.27, .28, .30, 0, .8), 'rock': (.25, .25, .255, 0, .85), 'slate': (.17, .18, .21, 0, .6), 'wood': (.26, .20, .15, 0, .75), 'iron': (.20, .20, .21, .8, .45), 'gild': (.86, .60, .26, .9, .35), 'bark': (.25, .21, .18, 0, .9),
        'leaf': (.2, .3, .12, 0, .7), 'glow': (.05, .06, .07, 0, .2)}
ALIAS = {'steel': 'iron', 'brass': 'gild', 'dark': 'iron', 'hot': 'coals', 'signal': 'lamp', 'glass': 'glow'}


def load(path, level=0):
    """a kit file: points, faces, normals and colours per corner, slot per face, slot names (Unity axes)"""
    b = open(path, 'rb').read(); at = 4; I = lambda o: struct.unpack_from('<i', b, o)[0]; lv = I(at); at += 4
    for l in range(lv):
        nv, ns = I(at), I(at + 4); at += 8; names = []; run = []
        for k in range(ns): n = I(at); names.append(b[at + 4:at + 4 + n].decode()); at += 4 + n; run.append((I(at), I(at + 4))); at += 8
        tot = sum(c for _, c in run)
        if l == min(level, lv - 1):
            d = np.frombuffer(b, np.dtype([('p', '<f4', 3), ('n', 'i1', 4), ('c', 'u1', 4), ('t', '<f2', 2)]), nv, at); T = np.frombuffer(b, '<u4', tot, at + nv * 24).reshape(-1, 3).astype(int)
            sl = np.concatenate([np.full(c // 3, k) for k, (_, c) in enumerate(run)]) if tot else np.zeros(0, int)
            ok = (T[:, 0] != T[:, 1]) & (T[:, 1] != T[:, 2]) & (T[:, 0] != T[:, 2]); T, sl = T[ok], sl[ok]     # a coarse level may hold faces folded to a line
            return d['p'].astype(float), T, d['n'][:, :3] / 127., d['c'] / 255., sl, names
        at += nv * 24 + tot * 4


def euler(pitch, yaw, roll):
    """Unity's Quaternion.Euler as a matrix: roll about z first, then pitch about x, then yaw about y"""
    a, b, c = (math.radians(v) for v in (pitch, yaw, roll)); ca, sa, cb, sb, cc, sc = math.cos(a), math.sin(a), math.cos(b), math.sin(b), math.cos(c), math.sin(c)
    return np.array([[cb, 0, sb], [0, 1, 0], [-sb, 0, cb]]) @ np.array([[1, 0, 0], [0, ca, -sa], [0, sa, ca]]) @ np.array([[cc, -sc, 0], [sc, cc, 0], [0, 0, 1]])


def lin(c): c = np.asarray(c, float); return np.where(c <= .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4)


def to_b(V): return np.asarray(V, float)[..., [0, 2, 1]]


def read_stage(core, name):
    """the calls of one stage method, in the order they are written"""
    text = ''.join(open(os.path.join(core, f), encoding='utf-8').read() for f in sorted(os.listdir(core)) if f.startswith('LoadingStages.') and f.endswith('.cs'))
    m = re.search(r'private static void ' + name + r'\(Transform t\)\s*\{(.*?)\n        \}', text, re.S); body = m.group(1); calls = []
    for c in re.finditer(r'\b(P3|P|T|B|Sun|Lamp|Glow|Floor)\(t, ([^;]*)\);', body):
        args = [a.strip() for a in c.group(2).split(',')]; calls.append((c.group(1), [a.strip('"') if a.startswith('"') else (a == 'true') if a in ('true', 'false') else float(a.rstrip('f')) for a in args]))
    s = re.search(r'(?:case \d+|default): return Shot\(([^;]*?)\)\.With[^;]*; *// ' + name, text); shot = [float(a.strip().rstrip('f')) for a in s.group(1).split(',')]
    return calls, shot


class Scene:
    def __init__(s, kit):
        for o in list(bpy.data.objects): bpy.data.objects.remove(o, do_unlink=True)
        s.kit = kit; s.mats = {}; s.sc = bpy.context.scene; s.cache = {}; s.tris = 0; s.lamps = []; s.breath = []; s.cards = []

    def mat(s, slot, style):
        slot = ALIAS.get(slot, slot); key = slot + '/' + style
        if key in s.mats: return s.mats[key]
        m = bpy.data.materials.new(key); m.use_nodes = True; N = m.node_tree.nodes; L = m.node_tree.links.new; I = N['Principled BSDF'].inputs
        col = N.new('ShaderNodeVertexColor'); col.layer_name = 'Col'; sep = N.new('ShaderNodeSeparateColor'); L(col.outputs[0], sep.inputs[0])
        cry = CRYSTAL.get(style) if slot == 'crystal' else OWN.get(slot)
        if cry:
            body, light = cry; I['Base Color'].default_value = (*lin(body), 1); I['Roughness'].default_value = .5 if slot in ('pearl', 'membrane') else .14; I['Coat Weight'].default_value = .3
            tc = N.new('ShaderNodeTexCoord'); no = N.new('ShaderNodeTexNoise'); no.inputs['Scale'].default_value = 3.; L(tc.outputs['Object'], no.inputs['Vector']); mx = N.new('ShaderNodeMath'); mx.operation = 'MULTIPLY_ADD'; mx.inputs[1].default_value = .9 if slot != 'crystal' else .45; mx.inputs[2].default_value = .25 if slot != 'crystal' else .06; L(no.outputs[0], mx.inputs[0])
            I['Emission Color'].default_value = (*light, 1); L(mx.outputs[0], I['Emission Strength'])
            if slot in ('rift', 'riftcore', 'coals', 'lamp', 'hot'): I['Emission Strength'].default_value = 1.; [m.node_tree.links.remove(l) for l in list(I['Emission Strength'].links)]
        else:
            r, g, b, metal, rough = FLAT.get(slot, (.3, .3, .3, 0, .8))
            if slot == 'rock' and style not in ROCKISH: r, g, b = (.42, .30, .24) if style == 'red' else (.25, .25, .255)
            q = N.new('ShaderNodeMix'); q.data_type = 'RGBA'; q.blend_type = 'MULTIPLY'; q.inputs[0].default_value = 1; q.inputs[6].default_value = (r, g, b, 1); sh = N.new('ShaderNodeMath'); sh.operation = 'MULTIPLY_ADD'; sh.inputs[1].default_value = .7; sh.inputs[2].default_value = .3; L(sep.outputs[0], sh.inputs[0]); L(sh.outputs[0], q.inputs[7]); L(q.outputs[2], I['Base Color']); I['Metallic'].default_value = metal; I['Roughness'].default_value = rough
        s.mats[key] = m; return m

    def part(s, name, style, level, pos, R, scale):
        key = (name, level)
        if key not in s.cache: s.cache[key] = load(os.path.join(s.kit, name + '.bytes'), level)
        V, T, Nn, C, sl, names = s.cache[key]; S = np.asarray(scale, float); W = (V * S) @ R.T + np.asarray(pos, float); s.tris += len(T)
        me = bpy.data.meshes.new(name); me.from_pydata(to_b(W).tolist(), [], T[:, ::-1].tolist()); me.update()
        for n in names: me.materials.append(s.mat(n, style))
        me.polygons.foreach_set('material_index', sl.astype(np.int32)); a = me.color_attributes.new('Col', 'FLOAT_COLOR', 'CORNER'); a.data.foreach_set('color', C[T[:, ::-1]].reshape(-1).astype(np.float32))
        nn = to_b((Nn / np.maximum(S, 1e-6)) @ R.T); nn /= np.maximum(np.linalg.norm(nn, axis=1, keepdims=True), 1e-9); me.polygons.foreach_set('use_smooth', [True] * len(T)); me.normals_split_custom_set(nn[T[:, ::-1]].reshape(-1, 3).tolist())
        o = bpy.data.objects.new(name, me); s.sc.collection.objects.link(o); return o

    def build(s, calls):
        sc = s.sc
        for kind, a in calls:
            if os.environ.get('STAGE_TRACE'): print('CALL', kind, a, flush=True)
            if kind == 'P': s.part(a[0], a[1], int(a[2]), a[3:6], euler(0, a[6], 0), [a[7]] * 3)
            elif kind == 'P3': s.part(a[0], a[1], int(a[2]), a[3:6], euler(0, a[6], 0), a[7:10])
            elif kind == 'T': s.part(a[0], a[1], int(a[2]), a[3:6], euler(a[6], a[7], a[8]), [a[9]] * 3)
            elif kind == 'B': o = s.part(a[0], a[1], int(a[2]), a[3:6], euler(a[6], a[7], a[8]), [a[9]] * 3); s.breath.append((o, a[3:6], a[10:13]))
            elif kind == 'Sun':
                l = bpy.data.lights.new('sun', 'SUN'); l.energy = a[5] * PI; l.color = lin(a[2:5]); l.angle = .02; l.use_shadow = bool(a[6]); o = bpy.data.objects.new('sun', l); d = euler(a[0], a[1], 0) @ np.array([0, 0, 1.]); o.rotation_euler = Vector(to_b(-d)).to_track_quat('Z', 'Y').to_euler(); sc.collection.objects.link(o)
            elif kind == 'Lamp':
                l = bpy.data.lights.new('lamp', 'POINT'); l.energy = a[6] * 4 * PI ** 3; l.color = lin(a[3:6]); l.shadow_soft_size = .05; l.use_custom_distance = True; l.cutoff_distance = a[7]; o = bpy.data.objects.new('lamp', l); o.location = to_b(a[0:3]); sc.collection.objects.link(o); s.lamps.append(l)
            elif kind == 'Glow':
                x, y, z, w, h, r, g, b_, al = a; me = bpy.data.meshes.new('glow'); me.from_pydata([(x - w / 2, z, y - h / 2), (x + w / 2, z, y - h / 2), (x + w / 2, z, y + h / 2), (x - w / 2, z, y + h / 2)], [], [(0, 1, 2, 3)]); me.update(); me.uv_layers.new(name='uv'); [setattr(me.uv_layers[0].data[i], 'uv', v) for i, v in enumerate(((0, 0), (1, 0), (1, 1), (0, 1)))]
                key = 'glow%.3f%.3f%.3f%.3f' % (r, g, b_, al); m = bpy.data.materials.new(key); m.use_nodes = True; N = m.node_tree.nodes; L = m.node_tree.links.new; N.remove(N['Principled BSDF']); tc = N.new('ShaderNodeTexCoord'); gr = N.new('ShaderNodeTexGradient'); gr.gradient_type = 'SPHERICAL'; mp = N.new('ShaderNodeMapping'); mp.inputs['Location'].default_value = (-1, -1, 0); mp.inputs['Scale'].default_value = (2, 2, 1)
                L(tc.outputs['UV'], mp.inputs[0]); L(mp.outputs[0], gr.inputs[0]); p2 = N.new('ShaderNodeMath'); p2.operation = 'POWER'; p2.inputs[1].default_value = 1.6; L(gr.outputs['Fac'], p2.inputs[0]); mu = N.new('ShaderNodeMath'); mu.operation = 'MULTIPLY'; mu.inputs[1].default_value = al; L(p2.outputs[0], mu.inputs[0])
                em = N.new('ShaderNodeEmission'); em.inputs[0].default_value = (*lin((r, g, b_)), 1); tr = N.new('ShaderNodeBsdfTransparent'); mix = N.new('ShaderNodeMixShader'); L(mu.outputs[0], mix.inputs[0]); L(tr.outputs[0], mix.inputs[1]); L(em.outputs[0], mix.inputs[2]); L(mix.outputs[0], N['Material Output'].inputs[0]); me.materials.append(m)
                o = bpy.data.objects.new('glow', me); o.visible_shadow = False; sc.collection.objects.link(o); s.cards.append(o)
            elif kind == 'Floor':
                slot, style, x, y, z, sx, sz = a; me = bpy.data.meshes.new('floor'); me.from_pydata([(x - 5 * sx, z - 5 * sz, y), (x + 5 * sx, z - 5 * sz, y), (x + 5 * sx, z + 5 * sz, y), (x - 5 * sx, z + 5 * sz, y)], [], [(0, 1, 2, 3)]); me.update(); me.materials.append(s.mat(slot, style)); a_ = me.color_attributes.new('Col', 'FLOAT_COLOR', 'CORNER'); a_.data.foreach_set('color', [1.] * 16); sc.collection.objects.link(bpy.data.objects.new('floor', me)); s.tris += 2

    def shoot(s, shot, path, size=(960, 540), spp=20):
        ex, ey, ez, pitch, yaw, fov, far, fr, fg, fb, dens, ar, ag, ab, br, bg, bb, swell = shot; sc = s.sc; ar, ag, ab = lin((ar, ag, ab)); br, bg, bb = lin((br, bg, bb))
        cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.sensor_fit = 'VERTICAL'; cam.data.angle_y = math.radians(fov); cam.data.clip_start = .3; cam.data.clip_end = far
        R = euler(pitch, yaw, 0); d = to_b(R @ np.array([0, 0, 1.])); up = to_b(R @ np.array([0, 1., 0])); rgt = np.cross(d, up); cam.matrix_world = Matrix(((rgt[0], up[0], -d[0], ex), (rgt[1], up[1], -d[1], ez), (rgt[2], up[2], -d[2], ey), (0, 0, 0, 1)))
        wo = bpy.data.worlds.new('w'); sc.world = wo; wo.use_nodes = True; T = wo.node_tree; N = T.nodes; lp = N.new('ShaderNodeLightPath'); mix = N.new('ShaderNodeMixRGB'); mix.inputs[1].default_value = (ar, ag, ab, 1); mix.inputs[2].default_value = (br, bg, bb, 1); T.links.new(lp.outputs['Is Camera Ray'], mix.inputs[0]); T.links.new(mix.outputs[0], N['Background'].inputs[0]); N['Background'].inputs[1].default_value = 1.
        sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = spp; sc.cycles.use_denoising = True; sc.render.threads_mode = 'FIXED'; sc.render.threads = 4; sc.cycles.max_bounces = 1; sc.cycles.diffuse_bounces = 0; sc.cycles.glossy_bounces = 1; sc.cycles.transparent_max_bounces = 8
        sc.render.resolution_x, sc.render.resolution_y = size; sc.render.resolution_percentage = 100; sc.view_settings.view_transform = 'Raw'
        vl = sc.view_layers[0]; vl.use_pass_mist = True; wo.mist_settings.start = 0; wo.mist_settings.depth = far; wo.mist_settings.falloff = 'LINEAR'
        st = sc.render.image_settings; out = []
        if hasattr(st, 'media_type'): st.media_type = 'MULTI_LAYER_IMAGE'
        st.file_format = 'OPEN_EXR_MULTILAYER'; st.color_depth = '32'
        for k, hide in enumerate((True, False)):       # once without the light cards (this one is fogged), once with them
            for o in s.cards: o.hide_render = hide
            tmp = path + '_tmp%d.exr' % k; sc.render.filepath = tmp; bpy.ops.render.render(write_still=True); out.append(tmp)
        return out


def passes(exr):
    import OpenImageIO as oiio
    inp = oiio.ImageInput.open(exr); got = {}; n = 0
    while inp.seek_subimage(n, 0):      # every pass is an image of its own in the file
        spec = inp.spec(); px = np.asarray(inp.read_image(n, 0, 0, spec.nchannels, 'float')).reshape(spec.height, spec.width, spec.nchannels)
        for i, c in enumerate(spec.channelnames): got[c] = px[..., i]
        n += 1
    inp.close(); ch = lambda end: [v for k, v in got.items() if k.endswith(end) and 'Noisy' not in k][0]; os.remove(exr)
    return np.stack([ch('Combined.R'), ch('Combined.G'), ch('Combined.B')], 2), ch('Mist.Z')


def finish(exr, shot, path, calls):
    """fog of the code (exponential squared, by distance, on solid things only), no tone curve (the game's loading camera has
    none), then the dark edges, the bar and the lines of text of LoadingLook as plain blocks, so the place of the words can be judged"""
    import OpenImageIO as oiio
    ex, ey, ez, pitch, yaw, fov, far, fr, fg, fb, dens, ar, ag, ab, br, bg, bb, swell = shot; fr, fg, fb = lin((fr, fg, fb))
    rgb, mist = passes(exr[0]); lit, _ = passes(exr[1]); dist = mist * far; spec = oiio.ImageSpec(rgb.shape[1], rgb.shape[0], 3, 'uint8')
    f = np.exp(-(dist * dens) ** 2)[..., None]; hit = (mist < .999)[..., None]; rgb = np.where(hit, rgb * f + np.array([fr, fg, fb]) * (1 - f), rgb) + (lit - rgb)
    rgb = np.clip(rgb, 0, 1); srgb = np.where(rgb <= .0031308, rgb * 12.92, 1.055 * rgb ** (1 / 2.4) - .055)
    out = oiio.ImageOutput.create(path); sp = oiio.ImageSpec(spec.width, spec.height, 3, 'uint8'); out.open(path, sp); out.write_image((srgb * 255 + .5).astype(np.uint8)); out.close()
    # with the page of LoadingLook over it
    h, w = srgb.shape[:2]; y = np.linspace(0, 1, h)[:, None, None]; sm = lambda v: v * v * (3 - 2 * v)
    page = srgb * (1 - TOP * sm(np.clip(1 - y / TOP_H, 0, 1))) * (1 - FOOT * sm(np.clip((y - (1 - FOOT_H)) / FOOT_H, 0, 1)))
    def block(x0, y0, x1, y1, c, a=1.): page[int(y0 * h):int(y1 * h), int(x0 * w):int(x1 * w)] = page[int(y0 * h):int(y1 * h), int(x0 * w):int(x1 * w)] * (1 - a) + np.array(c) * a
    block(.24, .895, .76, .901, (.93, .72, .36), .35); block(.24, .895, .50, .901, (.93, .72, .36)); block(.30, .095, .70, .185, (1., .86, .56), .9); block(.42, .20, .58, .235, (.8, .7, 1.), .8); block(.36, .752, .64, .778, (.95, .76, .42), .9); block(.22, .80, .78, .822, (.94, .93, .97), .85); block(.30, .832, .70, .854, (.94, .93, .97), .85)
    p2 = path.replace('.png', '_page.png'); out = oiio.ImageOutput.create(p2); out.open(p2, sp); out.write_image((np.clip(page, 0, 1) * 255 + .5).astype(np.uint8)); out.close()


TOP, TOP_H, FOOT, FOOT_H = .62, .34, .82, .44      # the dark edges of LoadingLook.OnGUI (strength, share of the height)


def sheet(kit, names, folder):
    """a plain look at kit parts side by side, with a 1 m pole beside each"""
    s = Scene(kit); x = 0
    for n in names:
        V = load(os.path.join(kit, n + '.bytes'))[0]; w = V[:, 0].max() - V[:, 0].min(); s.part(n, 'dark', 0, (x - V[:, 0].min(), 0, 0), np.eye(3), [1, 1, 1]); x += w + 1.0
    sc = s.sc; sc.render.engine = 'BLENDER_WORKBENCH'; sh = sc.display.shading; sh.light = 'STUDIO'; sh.color_type = 'MATERIAL'; sh.show_cavity = True; sh.show_shadows = True
    for m in s.mats.values(): m.diffuse_color = (*((FLAT.get(m.name.split('/')[0]) or (.5, .3, .6))[:3]), 1)
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.type = 'ORTHO'; cam.data.ortho_scale = x * 1.02; d = Vector((-.35, -1, .35)).normalized(); cam.location = Vector((x / 2, 0, 3)) + d * 300; cam.data.clip_end = 900; cam.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler()
    sc.render.resolution_x = 1800; sc.render.resolution_y = 620; sc.render.filepath = os.path.join(folder, 'sheet_' + names[0] + '.png'); bpy.ops.render.render(write_still=True)


STAGES = ['Hall', 'Needle', 'Forge', 'Glint', 'Breach']

if __name__ == '__main__':
    a = sys.argv[sys.argv.index('--') + 1:]; core, kit, folder = a[:3]; os.makedirs(folder, exist_ok=True); rest = a[3:]
    if '+sheet' in rest: sheet(kit, rest[rest.index('+sheet') + 1:], folder); sys.exit(0)
    only = '+calm' in rest; rest = [r for r in rest if not r.startswith('+')]
    for name in rest or STAGES:
        calls, shot = read_stage(core, name)
        for bright in ((False,) if only else (False, True)):
            s = Scene(kit); s.build(calls)
            if bright:
                for l in s.lamps: l.energy *= shot[-1]
                for o, pivot, k in s.breath:
                    V = np.array([v.co[:] for v in o.data.vertices]); p = to_b(pivot); V = (V - p) * to_b(k) + p; o.data.vertices.foreach_set('co', V.reshape(-1)); o.data.update()
            path = os.path.join(folder, '%d_%s_%s.png' % (STAGES.index(name), name.lower(), 'bright' if bright else 'calm')); exr = s.shoot(shot, path); finish(exr, shot, path, calls)
            print('STAGE', name, 'bright' if bright else 'calm', 'triangles', s.tris, 'lights', sum(1 for k, _ in calls if k in ('Sun', 'Lamp')), flush=True)
