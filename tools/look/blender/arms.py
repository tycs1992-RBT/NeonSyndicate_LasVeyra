"""Arm weapons (owner pictures 26 to 31, planned): studio renders only, nothing here goes into the game.

blender -b --python arms.py -- <out folder> [steps ember storm void glass both]
The arm is the free MakeHuman base mesh with a CC0 skin (the MPFB extension must be installed in Blender).
"""
import bpy, bmesh, sys, os, math, importlib
import numpy as np
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from clay import gem, tube, curve, ball, flat
A = lambda *v: np.array(v, float); U = lambda v: v / max(1e-9, np.linalg.norm(v)); G = np.random.default_rng(7)


def human():
    """the right arm of the base mesh, fist closed, laid along +x from the elbow (0) to the wrist, back of the hand up"""
    P = 'bl_ext.blender_org.mpfb.services.'; hs = importlib.import_module(P + 'humanservice').HumanService; ts = importlib.import_module(P + 'targetservice').TargetService; ls = importlib.import_module(P + 'locationservice').LocationService
    m = ts.get_default_macro_info_dict(); m.update(gender=1., age=.55, muscle=.92, weight=.55); b = hs.create_human(mask_helpers=False, detailed_helpers=True, extra_vertex_groups=True, feet_on_ground=True, scale=.1, macro_detail_dict=m)
    rig = hs.add_builtin_rig(b, 'default', import_weights=True); bpy.context.view_layer.update(); pb = rig.pose.bones; j = lambda n, e='head': np.array(rig.matrix_world @ getattr(pb[n], e))
    fore = [n for n in pb.keys() if n.lower().startswith('lowerarm') and n.endswith('.R')]; E = j(fore[0]); W = j('wrist.R'); knuck = [j('finger%d-1.R' % i) for i in range(2, 6)]
    for i in range(2, 6):
        for k, a in ((1, 72), (2, 92), (3, 58)):
            n = pb['finger%d-%d.R' % (i, k)]; n.rotation_mode = 'XYZ'; tip = 'finger%d-3.R' % i; best = None
            for ax in (0, 2):
                for sg in (1, -1): n.rotation_euler = [0, 0, 0]; n.rotation_euler[ax] = math.radians(a * sg); bpy.context.view_layer.update(); d = np.linalg.norm(j(tip, 'tail') - (W * .45 + knuck[i - 2] * .55)); best = min(best or (9, 0, 0), (d, ax, sg))
            n.rotation_euler = [0, 0, 0]; n.rotation_euler[best[1]] = math.radians(a * best[2]); bpy.context.view_layer.update()
    for k, a in ((2, 38), (3, 48)):
        n = pb['finger1-%d.R' % k]; n.rotation_mode = 'XYZ'; best = None
        for ax in (0, 2):
            for sg in (1, -1): n.rotation_euler = [0, 0, 0]; n.rotation_euler[ax] = math.radians(a * sg); bpy.context.view_layer.update(); d = np.linalg.norm(j('finger1-3.R', 'tail') - j('finger3-2.R', 'tail')); best = min(best or (9, 0, 0), (d, ax, sg))
        n.rotation_euler = [0, 0, 0]; n.rotation_euler[best[1]] = math.radians(a * best[2]); bpy.context.view_layer.update()
    dg = bpy.context.evaluated_depsgraph_get(); me = b.evaluated_get(dg).to_mesh(); V = np.array([b.matrix_world @ v.co for v in me.vertices]); body = b.vertex_groups['body'].index; keep = np.array([any(g.group == body for g in v.groups) for v in me.vertices]); uvl = me.uv_layers.active.data
    x = U(W - E); K = np.mean(knuck, 0); side = U(knuck[3] - knuck[0]); up = U(np.cross(x, side)); mid = (W + K) / 2; hand = V[keep & (np.linalg.norm(V - mid, axis=1) < .05)]; curl = np.mean([j('finger%d-3.R' % i, 'tail') for i in range(2, 6)], 0); up = up if (curl - K) @ up < 0 else -up; y = np.cross(up, x); R = np.stack([x, y, up]); V = (V - E) @ R.T; L = np.linalg.norm(W - E)
    F = []; T = []
    for f in me.polygons:
        i = list(f.vertices)
        if keep[i].all() and (V[i, 0] > -.17).all() and (np.linalg.norm(V[i, 1:], axis=1) < .16).all(): F.append(i); T.append([tuple(uvl[l].uv) for l in f.loop_indices])
    used = np.unique(np.concatenate(F)); mp = np.full(len(V), -1); mp[used] = np.arange(len(used)); d = os.path.join(ls.get_user_data(), 'skins', 'middleage_caucasian_male'); png = None
    if os.path.isdir(d): png = [os.path.join(d, n) for n in sorted(os.listdir(d)) if n.endswith('.png') and 'normal' not in n.lower()][0]
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
    return V[used], [[int(mp[k]) for k in f] for f in F], T, L, png


class Build:
    def __init__(s, arm, mirror=False): s.V, s.F, s.T, s.L, s.png = arm; s.parts = {}; s.arm(); s.mirror = mirror; s.lift = 0
    def add(s, mat, V, F, smooth=False): s.parts.setdefault((mat, smooth), []).append((np.asarray(V), [list(map(int, f)) for f in F]))
    def arm(s):
        me = bpy.data.meshes.new('n'); me.from_pydata(s.V.tolist(), [], s.F); me.update(); s.N = np.array([v.normal for v in me.vertices]); s.tree = BVHTree.FromPolygons(s.V.tolist(), s.F)
        x = s.V[:, 0]; L = s.L; w = lambda k, a: (np.sin(x * k + s.V[:, 1] * 31) * .5 + np.sin(x * k * .63 + s.V[:, 2] * 40 + 1) * .5) * a
        s.shell('leather', (x < L * .22), .011 + w(95, .0042) * (x < L * .16)); s.shell('hide', (x > L * .15) & (x < L * .93), .0065 + w(60, .0008)); s.shell('steel', (x > L * .22) & (x < L * .86) & (s.N[:, 2] > -.35), .0115)
        for u in (.30, .55, .79): s.ring('hide', L * u, .0145, .0062, (2.6, .5)); s.stud(L * u)
        for u in (.225, .855): s.ring('steel', L * u, .0125, .0030, (1.4, 1), -.35)
    def shell(s, mat, m, grow):
        P = s.V + s.N * np.reshape(np.broadcast_to(grow, len(s.V)), (-1, 1)); s.add(mat, P, [f for f in s.F if m[f].all()], True)
    def surf(s, x, a, out=.0):
        d = Vector((0, math.cos(a), math.sin(a))); h = s.tree.ray_cast(Vector((x, 0, 0)) + d * .3, -d); p = np.array(h[0]) if h[0] else A(x, 0, 0) + np.array(d) * .04; n = np.array(d) if h[1] is None else U(np.array(h[1]) * .5 + np.array(d) * .7); return p + n * out, n
    def ring(s, mat, x, out, r, sq, low=-9):
        P = [s.surf(x, a, out)[0] for a in np.linspace(math.asin(max(-1, low)) if low > -1 else 0, (math.pi - math.asin(low)) if low > -1 else 2 * math.pi, 40)]; s.add(mat, *tube(*curve(P, [r] * len(P), 1), 8, sq), True)
    def stud(s, x):
        for a in (.5, 2.6, 1.55): s.add('steel', *ball(s.surf(x, a, .0185)[0], .0042, 10, 6), True)
    def root(s, mat, pts, r0, r1, out=.013): P = [s.surf(x, a, out)[0] if x < s.L + .11 else s.surf(s.L + .10, a, out)[0] + A(x - s.L - .10, 0, 0) for x, a in pts]; s.add(mat, *tube(*curve(P, np.linspace(r0, r1, len(P))), 9), True)
    def gem(s, mat, p, d, r, h, **k): s.add(mat, *gem(p, U(A(*d)), r, h, G, **k)[:2])
    def scales(s, mat, x0, x1, count, r, h, lean=.45, back=1, out=.010, arc=(0, 6.283), jit=.14):
        for i in range(count): f = (i + .5) / count; x = x0 + (x1 - x0) * f; a = arc[0] + (i * 2.39996 % 6.283) / 6.283 * (arc[1] - arc[0]); p, n = s.surf(min(x, s.L + .115), a, out - .006); s.gem(mat, p, A(back * (1 - lean * .4), 0, 0) + n * lean + G.normal(0, jit * .35, 3), r * G.uniform(.75, 1.3), h * G.uniform(.7, 1.3), sides=5, tip=(1.3, 2.2), jag=.16, chips=0)
    def spike(s, mat, a, b, w, t, up, n=15, wob=.13):
        a, b, up = A(*a), A(*b), U(A(*up)); d = U(b - a); y = np.cross(up, d); V = []; F = []
        for i in range(n):
            f = i / (n - 1); k = (math.sin(min(1, f * 3.2 + .22) * math.pi / 2)) * (1 - f ** 2.6) + .01
            for q in range(6): c = q * math.pi / 3; V.append(a + (b - a) * f + (y * math.cos(c) * w + up * math.sin(c) * t) * k * (1 + G.normal(0, wob)) + d * G.normal(0, .010) * (0 < i < n - 1))
        for i in range(n - 1):
            for q in range(6): o, p = i * 6 + q, i * 6 + (q + 1) % 6; F += [(o, p, p + 6), (o, p + 6, o + 6)] if (i + q) % 2 else [(o, p, o + 6), (p, p + 6, o + 6)]
        s.add(mat, *flat(V, F))
    def bolt(s, a, b, r=.0016, wild=.12):
        P = [A(*a) * (1 - f) + A(*b) * f + G.normal(0, wild * np.linalg.norm(A(*b) - A(*a)) * math.sin(f * math.pi) * .6, 3) for f in np.linspace(0, 1, 9)]; s.add('arc', *tube(np.array(P), np.linspace(r, r * .35, 9), 5))
    def place(s, mats, M):
        M = Matrix(M) @ (Matrix.Scale(-1, 4, (0, 1, 0)) if s.mirror else Matrix()); me = bpy.data.meshes.new('skin'); me.from_pydata(s.V.tolist(), [], s.F); uv = me.uv_layers.new(name='uv'); uv.data.foreach_set('uv', np.array([c for t in s.T for c in t]).ravel()); me.polygons.foreach_set('use_smooth', [True] * len(me.polygons)); L = [(me, mats['skin'])]
        for (k, sm), ps in s.parts.items():
            V = []; F = []; o = 0
            for v, f in ps: V.append(v); F += [[i + o for i in q] for q in f]; o += len(v)
            me = bpy.data.meshes.new(k); me.from_pydata(np.concatenate(V).tolist(), [], F); me.polygons.foreach_set('use_smooth', [sm] * len(me.polygons)); L.append((me, mats[k]))
        for me, mt in L:
            me.materials.append(mt); ob = bpy.data.objects.new(me.name, me); ob.matrix_world = M; bpy.context.scene.collection.objects.link(ob)
            if mt.name in ('skin', 'leather', 'hide', 'steel'): sub = ob.modifiers.new('s', 'SUBSURF'); sub.levels = sub.render_levels = 2


def materials(png):
    M = {}
    def mk(n, col, rough=.5, metal=0., trans=0., emit=None, power=0., bump=(0, 0), cells=None, coat=0., ior=1.45):
        m = bpy.data.materials.new(n); m.use_nodes = True; t = m.node_tree; b = t.nodes['Principled BSDF']; I = b.inputs; new = t.nodes.new; ln = t.links.new; I['Base Color'].default_value = (*col, 1); I['Roughness'].default_value = rough; I['Metallic'].default_value = metal; I['Transmission Weight'].default_value = trans; I['IOR'].default_value = ior; I['Coat Weight'].default_value = coat; co = new('ShaderNodeTexCoord').outputs['Object']
        if emit: I['Emission Color'].default_value = (*emit, 1); I['Emission Strength'].default_value = power
        if bump[0]:
            no = new('ShaderNodeTexNoise'); no.inputs['Scale'].default_value = bump[0]; no.inputs['Detail'].default_value = 8; ln(co, no.inputs['Vector']); bp = new('ShaderNodeBump'); bp.inputs['Strength'].default_value = bump[1]; bp.inputs['Distance'].default_value = .002; ln(no.outputs[0], bp.inputs['Height']); ln(bp.outputs[0], I['Normal']); mx = new('ShaderNodeMix'); mx.data_type = 'RGBA'; mx.inputs[6].default_value = (*[c * .45 for c in col], 1); mx.inputs[7].default_value = (*[min(1, c * 1.5) for c in col], 1); ln(no.outputs[0], mx.inputs[0]); ln(mx.outputs[2], I['Base Color'])
        if cells:
            v = new('ShaderNodeTexVoronoi'); v.feature = 'DISTANCE_TO_EDGE'; v.inputs['Scale'].default_value = cells[0]; wn = new('ShaderNodeTexNoise'); wn.inputs['Scale'].default_value = cells[0] * .6; ln(co, wn.inputs['Vector']); add = new('ShaderNodeVectorMath'); add.operation = 'MULTIPLY_ADD'; add.inputs[1].default_value = (.05,) * 3; ln(wn.outputs[1], add.inputs[0]); ln(co, add.inputs[2]); ln(add.outputs[0], v.inputs['Vector']); r = new('ShaderNodeValToRGB'); r.color_ramp.elements[0].color = (*cells[2], 1); r.color_ramp.elements[0].position = 0; r.color_ramp.elements[1].position = cells[1]; r.color_ramp.elements[1].color = (*cells[3], 1); ln(v.outputs[0], r.inputs[0]); ln(r.outputs[0], I['Emission Color']); I['Emission Strength'].default_value = power
        m.use_screen_refraction = True if hasattr(m, 'use_screen_refraction') else False; M[n] = m; return m
    sk = mk('skin', (.52, .33, .24), .48); sk.node_tree.nodes['Principled BSDF'].inputs['Subsurface Weight'].default_value = .12; sk.node_tree.nodes['Principled BSDF'].inputs['Subsurface Radius'].default_value = (.012, .004, .002)
    if png: im = sk.node_tree.nodes.new('ShaderNodeTexImage'); im.image = bpy.data.images.load(png); sk.node_tree.links.new(im.outputs[0], sk.node_tree.nodes['Principled BSDF'].inputs['Base Color'])
    mk('leather', (.040, .027, .020), .52, bump=(170, .75)); mk('hide', (.075, .040, .022), .58, bump=(240, .6)); mk('steel', (.34, .33, .32), .34, 1., bump=(120, .28))
    mk('ember', (.42, .020, .016), .12, trans=.30, emit=(1, .1, .02), power=1.1, cells=(24, .060, (1., .30, .03), (.10, .003, .001)), coat=.35); mk('ruby', (.40, .018, .022), .10, trans=.35, emit=(.55, .006, .008), power=.28, coat=.35); mk('hot', (.5, .05, .01), .15, trans=.25, emit=(1, .3, .03), power=1.7, cells=(17, .13, (1., .46, .06), (.62, .040, .003)), coat=.35)
    mk('storm', (.16, .66, .64), .10, trans=.55, emit=(.02, .50, .50), power=.34, coat=.4); mk('void', (.016, .012, .022), .34, coat=.25, bump=(60, .35)); mk('voidlit', (.014, .010, .022), .24, emit=(.4, .1, 1.), power=2.6, cells=(19, .030, (.40, .08, 1.), (0, 0, 0)), coat=.25); mk('glass', (.74, .90, .97), .06, trans=.86, emit=(.25, .60, .85), power=.055, ior=1.22, coat=.8)
    mk('crack', (.9, .97, 1), .3, emit=(.70, .90, 1.), power=1.1); mk('arc', (.8, .95, 1), .3, emit=(.30, .72, 1.), power=3.4); mk('white', (1, 1, 1), .3, emit=(.62, .90, 1.), power=5.); mk('violet', (.5, .2, 1), .3, emit=(.50, .16, 1.), power=5.); mk('spark', (1, .7, .3), .3, emit=(1., .50, .14), power=6.); return M


def stage(eye, look, out, lens=50, light=(1, 1, 1), power=1., glows=(), size=(1500, 850), back=(.055, .060, .070)):
    sc = bpy.context.scene; look = Vector(look); cam = bpy.data.cameras.new('c'); cam.lens = lens; co = bpy.data.objects.new('c', cam); co.location = eye; co.rotation_euler = (look - Vector(eye)).to_track_quat('-Z', 'Y').to_euler(); sc.collection.objects.link(co); sc.camera = co; V = Vector(eye) - look; D = V.length; V.normalize(); R = V.cross(Vector((0, 0, 1))).normalized() * -1; Z = R.cross(V) * -1
    if Z.z < 0: Z = -Z
    for d, e, z, c in ((V * .5 - R * .9 + Z * .9, 15, .55, (1, .90, .78)), (V * .4 + R * 1.1 + Z * .1, 4.5, 1., (.62, .78, 1)), (-V * .9 + R * .3 + Z * .8, 26, .45, (.72, .86, 1))): l = bpy.data.lights.new('l', 'AREA'); l.energy = e * D * D * power; l.size = z * D; l.color = c; l.specular_factor = .16 if e > 20 else .5; o = bpy.data.objects.new('l', l); o.location = look + d.normalized() * D; o.rotation_euler = (look - o.location).to_track_quat('-Z', 'Y').to_euler(); sc.collection.objects.link(o)
    for p, c, e in glows: l = bpy.data.lights.new('g', 'POINT'); l.energy = e; l.color = c; l.shadow_soft_size = .03; o = bpy.data.objects.new('g', l); o.location = p; sc.collection.objects.link(o)
    w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; t = w.node_tree; bg = t.nodes['Background']; sky = t.nodes.new('ShaderNodeTexGradient'); mp = t.nodes.new('ShaderNodeValToRGB'); tc = t.nodes.new('ShaderNodeTexCoord'); sx = t.nodes.new('ShaderNodeSeparateXYZ'); t.links.new(tc.outputs['Generated'], sx.inputs[0]); mr = t.nodes.new('ShaderNodeMapRange'); mr.inputs[1].default_value = -1; t.links.new(sx.outputs[2], mr.inputs[0]); t.links.new(mr.outputs[0], mp.inputs[0]); mp.color_ramp.elements[0].color = (*[c * .16 for c in back], 1); mp.color_ramp.elements[1].color = (*[c * 1.15 for c in back], 1); t.links.new(mp.outputs[0], bg.inputs[0])
    en = {e.identifier for e in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items}; sc.render.engine = 'BLENDER_EEVEE' if 'BLENDER_EEVEE' in en else 'BLENDER_EEVEE_NEXT'; sc.render.resolution_x, sc.render.resolution_y = size
    try: sc.eevee.use_raytracing = True; sc.eevee.taa_render_samples = 48; sc.eevee.ray_tracing_options.resolution_scale = '1'
    except Exception: pass
    sc.view_settings.view_transform = 'Khronos PBR Neutral'; sc.render.image_settings.file_format = 'JPEG'; sc.render.image_settings.quality = 92; sc.render.filepath = out; bpy.ops.render.render(write_still=True); glow(out); print('ARMS', os.path.basename(out), flush=True)


def glow(path):
    """a soft halo around what shines, added to the finished picture"""
    im = bpy.data.images.load(path); w, h = im.size; P = np.array(im.pixels[:], np.float32).reshape(h, w, -1); C = P[..., :3] ** 2.2; H = np.pad(np.maximum(C - .55, 0) * 1.6, ((0, 256), (0, 256), (0, 0))); fx = np.fft.fftfreq(w + 256)[None, :]; fy = np.fft.fftfreq(h + 256)[:, None]
    for r, k in ((5, .35), (22, .45), (75, .42)): m = np.exp(-2 * (math.pi * r) ** 2 * (fx ** 2 + fy ** 2)); C = C + k * np.stack([np.fft.ifft2(np.fft.fft2(H[..., i]) * m).real for i in range(3)], -1)[:h, :w]
    P[..., :3] = np.clip(C, 0, 1) ** (1 / 2.2); im.pixels[:] = P.ravel(); im.filepath_raw = path; im.file_format = 'JPEG'; im.save()


def rows(x, y, z, at=(0, 0, 0)):
    """a pose from where the arm's axis, thumb side and hand back point"""
    x = U(A(*x)); z = U(A(*z) - x * (A(*z) @ x)); y = np.cross(z, x); m = np.eye(4); m[:3, 0] = x; m[:3, 1] = y; m[:3, 2] = z; m[:3, 3] = at; return m.tolist()


def mount(b, mat): p, n = b.surf(b.L * .55, math.pi / 2, .0125); b.add('steel', *ball(p, A(.030, .019, .006), 18, 8), True); V = [p + A(.027, 0, 0), p + A(.008, .013, .002), p + A(-.012, .012, .002), p + A(-.027, 0, 0), p + A(-.012, -.012, .002), p + A(.008, -.013, .002), p + A(.008, 0, .015), p + A(-.012, 0, .015)]; b.add(mat, *flat(V, [(0, 1, 6), (1, 2, 7), (1, 7, 6), (2, 3, 7), (3, 4, 7), (4, 5, 6), (4, 6, 7), (5, 0, 6)]))


def roots(b, mat, n, x0, x1, r, seed=0, wind=.55):
    for i in range(n): a = 1.57 + (i - (n - 1) / 2) * (4.6 / n) * .35; e = 1.57 + (i - (n - 1) / 2) * (4.6 / n); k = [(x0 + (x1 * G.uniform(.75, 1) - x0) * f, a + (e - a) * min(1, f * 1.6) + math.sin(f * 7 + i * 1.9 + seed) * wind * f) for f in np.linspace(0, 1, 8)]; b.root(mat, k, r, r * .28)


def void_fist(arm):
    b = Build(arm); L = b.L; b.scales('void', -.02, L * .95, 92, .0175, .086, .40, -1, .012); b.scales('void', L * .78, L + .115, 60, .017, .044, 1.0, 1, .004, jit=.3); c = b.surf(L + .055, math.pi / 2, .020)[0]
    b.add('violet', *ball(c, .017, 18, 10), True); b.scales('voidlit', L * .25, L + .10, 26, .017, .034, 1.1, 1, .006, jit=.5)
    for i in range(11): a = i * .571; b.gem('void', c + A(math.cos(a) * .030, math.sin(a) * .030, -.010), (math.cos(a) * .8, math.sin(a) * .8, .75), .014, .034, sides=5, chips=0)
    for i in range(22): d = U(G.normal(0, 1, 3) + A(.5, 0, .5)); b.gem('void' if i % 3 else 'voidlit', c + d * G.uniform(.11, .25), G.normal(0, 1, 3), G.uniform(.005, .014), G.uniform(.016, .038), sides=5, chips=0)
    return b, c


def shield(arm, mirror=False):
    b = Build(arm, mirror); L = b.L; from mathutils.geometry import delaunay_2d_cdt as cdt; O = [(-.40, -.02), (-.36, .17), (-.16, .235), (.08, .245), (.30, .215), (.50, .12), (.565, -.03), (.47, -.17), (.24, -.225), (-.02, -.235), (-.25, -.185)]; n = len(O); I = [(G.uniform(-.34, .50), G.uniform(-.17, .18)) for _ in range(34)]; r = cdt([Vector(p) for p in O + I], [(i, (i + 1) % n) for i in range(n)], [], 1, 1e-5); P = np.array([tuple(p) for p in r[0]]); F = [list(f) for f in r[2]]; edge = np.arange(len(P)) < n; h = .105; dome = .055 * (1 - (P[:, 0] - .08) ** 2 / .25 - P[:, 1] ** 2 / .07)
    top = np.c_[P, h + np.where(edge, -.012, dome * .8 + G.normal(0, .007, len(P)))]; bot = np.c_[P * .97, h - .030 + np.where(edge, 0, dome * .55 + G.normal(0, .005, len(P)))]; m = len(P); Q = [tuple(f) for f in F] + [tuple(i + m for i in f[::-1]) for f in F] + [q for i in range(n) for q in ((i, i + m, (i + 1) % n + m), (i, (i + 1) % n + m, (i + 1) % n))]; b.add('glass', *flat(np.concatenate([top, bot]), Q)); hit = A(.20, .045, h + .050); z = lambda x, y: h + .049 * (1 - (x - .08) ** 2 / .25 - y ** 2 / .07) + .004
    for i in range(13): a = i * .483 + G.uniform(-.12, .12); q = [A(*(hit[:2] + A(math.cos(a + G.normal(0, .10)), math.sin(a + G.normal(0, .10))) * f * G.uniform(.10, .19)), 0) for f in (0, .3, .6, 1.)]; q = [A(p[0], p[1], z(p[0], p[1])) for p in q]; b.add('crack', *tube(np.array(q), np.array([.0020, .0014, .0010, .0004]), 5))
    for k in (.028, .058, .095): q = [hit[:2] + A(math.cos(a), math.sin(a)) * k * G.uniform(.85, 1.15) for a in np.linspace(0, 6.283, 14)]; q[-1] = q[0]; b.add('crack', *tube(np.array([A(p[0], p[1], z(*p)) for p in q]), np.full(14, .0008), 4))
    for i in range(15): x = L * G.uniform(.05, .95); p, nn = b.surf(x, 1.57 + G.uniform(-1.2, 1.2), .008); b.gem('glass', p, nn + A(G.normal(0, .5), 0, .5), G.uniform(.006, .012), G.uniform(.045, .085), sides=5, chips=0)
    roots(b, 'glass', 7, L * .1, L * 1.0, .006, 3)
    for i in range(16): d = U(G.normal(0, 1, 3) + A(0, 0, 1.6)); b.gem('glass', hit + d * G.uniform(.05, .26), G.normal(0, 1, 3), G.uniform(.003, .008), G.uniform(.012, .034), sides=4, chips=0)
    for i in range(14): d = U(G.normal(0, 1, 3) + A(0, 0, .9)); q = hit + d * G.uniform(.01, .10); b.add('spark', *tube(np.array([q, q + d * G.uniform(.012, .040)]), np.array([.0011, .0003]), 4))
    b.add('spark', *ball(hit, .006, 10, 6), True); rim = [top[i] for i in range(n)] + [top[0]]; b.add('crack', *tube(np.array(rim), np.full(n + 1, .0016), 5)); rim = [bot[i] for i in range(n)] + [bot[0]]; b.add('crack', *tube(np.array(rim), np.full(n + 1, .0012), 5)); return b, hit


def main():
    a = sys.argv[sys.argv.index('--') + 1:]; out = a[0]; want = a[1:] or ['steps', 'ember', 'storm', 'void', 'glass', 'both']; bpy.ops.wm.read_factory_settings(use_empty=True)
    try: bpy.ops.preferences.addon_enable(module='bl_ext.blender_org.mpfb')
    except Exception as e: print('MPFB', e)
    arm = human(); L = arm[3]; at = lambda M, p: tuple(np.array(M)[:3, :3] @ A(*p) + np.array(M)[:3, 3])
    for k in want:
        bpy.ops.wm.read_factory_settings(use_empty=True); mats = materials(arm[4]); p = os.path.join(out, 'arm_%s.jpg' % k)
        if k == 'steps':
            glows = []
            for i in range(5):
                b = Build(arm); M = rows((.10, 0, -1), 0, (-.25, -1, 0), ((i - 2) * .30, 0, 0))
                if i < 3: mount(b, 'ruby')
                if i in (1, 2): roots(b, 'ruby', 11, L * .55, L + .10, .0042); [b.root('ruby', [(L * .55 - f * L * .5, 1.57 + s * f * 1.3 + math.sin(f * 6 + s) * .2) for f in np.linspace(0, 1, 6)], .0042, .001) for s in (-1, -.3, .5, 1.1)]
                if i == 2: b.scales('ruby', L * .02, L + .10, 84, .0085, .046, .26, 1, .013, (.2, 2.9))
                if i > 2: m = 'ruby' if i == 3 else 'ember'; b.scales(m, -.10, L + .11, 240, .0115, .066, .24, 1, .015); [b.gem(m, *(lambda q: (q[0], A(1, 0, .1) + q[1] * .15))(b.surf(L + .10, u, 0)), .015, .07 + .06 * (i - 3), sides=5) for u in (.4, 1.2, 2.0, 2.8, 4.0, 5.2)]; b.spike(m if i == 3 else 'hot', (L + .06, 0, .005), (L + .23 + .11 * (i - 3), 0, .010), .026, .022, (0, 0, 1))
                b.place(mats, M)
                if i > 2: glows.append((at(M, (L + .16, 0, .09)), (1, .25, .06), .5 + 1.6 * (i - 3)))
            stage((.04, -2.45, -.10), (.04, 0, -.125), p, 50, glows=glows)
        elif k == 'ember':
            b = Build(arm); mount(b, 'hot'); q = A(L + .10, 0, .092)
            for i in range(11): a0 = .35 + i * .245; s0 = b.surf(L * G.uniform(.25, .75), a0, .010)[0]; mid = (s0 + q) / 2 + A(0, math.cos(a0) * .030, .022 + .012 * math.sin(i * 2.2)); e = q + A(.05 + .03 * (i % 3), math.cos(i * 1.9) * .020, math.sin(i * 1.9) * .014); P = [s0, s0 * .6 + mid * .4 + A(0, 0, .010), mid, mid * .4 + q * .6 + A(0, math.sin(i * 2.4) * .024, math.cos(i * 1.7) * .012), e]; b.add('ember' if i % 3 else 'hot', *tube(*curve(np.array(P), np.array([.0035, .0070, .0085, .0078, .0045]) * G.uniform(.7, 1.15))), True)
            for i in range(9): b.root('ember', [(L * .8 + f * (.05 + .06 * G.random()), .5 + i * .27 + math.sin(f * 5 + i) * .3) for f in np.linspace(0, 1, 6)], .0032, .0007, .003)
            b.spike('hot', (L * .92, 0, .088), (L + .47, 0, .060), .034, .023, (0, 0, 1), 19, .10); b.spike('ember', (L * .95, .012, .100), (L + .30, .014, .096), .020, .014, (0, 0, 1), 12, .14); b.scales('ember', L * .55, L * .95, 16, .008, .036, .8, 1, .010, (.6, 2.5)); M = rows((.90, -.25, -.28), 0, (.25, -.10, 1)); b.place(mats, M); stage((.36, -1.46, .20), at(M, (L + .10, 0, .02)), p, 52, glows=[(at(M, (L + .20, -.05, .16)), (1, .28, .06), 3.2), (at(M, (L + .30, -.05, -.03)), (1, .28, .06), 2.2)])
        elif k == 'storm':
            b = Build(arm); roots(b, 'storm', 9, -.06, L * .98, .0068, 1, .9); c = A(L + .225, 0, .0)
            for i in range(30): a0 = i * 2.39996; s0, n = b.surf(L * (.78 + .20 * (i % 3) / 2), a0, .006); f = G.uniform(.55, 1.15); b.gem('storm', s0, A(1, 0, 0) + n * G.uniform(.18, .62), .0165 * f, .215 * f, sides=6, tip=(1.5, 2.6), jag=.12)
            b.scales('storm', L * .35, L * .85, 26, .009, .045, .7, 1, .010); b.add('white', *ball(c, .021, 20, 12), True)
            for i in range(17): d = U(G.normal(0, 1, 3) + A(.5, 0, 0)); b.bolt(c, c + d * G.uniform(.07, .13), .0011, .16)
            for i in range(9): d = U(A(.55, G.normal(0, .8), G.normal(0, .8))); b.bolt(c, c + d * G.uniform(.20, .42), .0021, .11)
            for i in range(7): s0 = b.surf(L * G.uniform(.2, .8), i * .9, .02)[0]; b.bolt(s0, s0 + A(G.uniform(.08, .16), G.normal(0, .06), G.normal(0, .06)), .0011, .16)
            M = rows((.99, -.10, .05), 0, (0, -.45, 1)); b.place(mats, M); stage((.25, -1.42, .16), at(M, (L + .06, 0, 0)), p, 50, glows=[(at(M, (L + .225, -.03, .03)), (.45, .85, 1), 5.5), (at(M, (L + .08, -.10, .10)), (.10, .95, .90), 1.2)])
        elif k == 'void': b, c = void_fist(arm); M = rows((.88, -.30, .32), 0, (-.30, -.55, 1)); b.place(mats, M); stage((.28, -1.30, .22), at(M, (L * .80, 0, .02)), p, 52, power=2.4, glows=[(at(M, tuple(c + A(0, 0, .055))), (.50, .18, 1), 4.5), (at(M, tuple(c + A(.10, -.12, .10))), (.45, .15, 1), 1.6)])
        elif k == 'glass': b, h = shield(arm); M = rows((.42, .10, .88), 0, (.62, .74, -.36)); b.place(mats, M); stage((.10, -1.95, .30), at(M, (.09, 0, .06)), p, 50, power=1.6, glows=[(at(M, tuple(h + A(0, 0, .05))), (1, .70, .40), 1.2)], back=(.085, .10, .12))
        else:
            b, h = shield(arm, True); M = rows((.10, .62, .70), 0, (-.25, 1, -.75), (-.20, .16, -.16)); b.place(mats, M); v, c = void_fist(arm); N = rows((.16, .85, .50), 0, (-.30, -.55, .75), (.21, .10, -.23)); v.place(mats, N); stage((0, -.62, .12), (.02, .60, .00), p, 34, power=1.5, glows=[(at(N, tuple(c + A(0, 0, .06))), (.50, .18, 1), 4.), (at(M, (h[0], -h[1], h[2] + .05)), (1, .7, .4), 1.)], back=(.075, .070, .10))


main()
