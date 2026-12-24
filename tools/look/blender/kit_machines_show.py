"""Look Revamp, sprint F4: offline pictures of the machines and the plated beasts (no part of the game: a check of shape and colour).

Called by kit_machines.py when a picture folder is given. The paint of every corner is the same rule the game uses
(LookMachineRules.Paint, written again here as paint()). The beasts stand on the raw body the game's own builder makes
(<species>_body.bin, dumped from CreatureBuilder at rest) in a plain colour: the sculpted hide of the game is not shown.
The surfaces stand in for the game's materials; the game itself was not run.
"""
import os, math, struct
import numpy as np
import bpy
from mathutils import Vector

SOLID = {'iron': (.115, .115, .125), 'brass': (.56, .39, .17), 'enamel': (.88, .66, .10), 'leather': (.25, .15, .09), 'soot': (.045, .045, .045), 'moss': (.20, .27, .08),
         'slag': (.10, .085, .08), 'ash': (.50, .48, .46), 'horn': (.16, .13, .11), 'chitin': (.07, .08, .10)}
SOOT = np.array((.045, .042, .04)); MOSS = np.array((.17, .23, .07)); PRIMER = np.array((.19, .16, .14))
LIGHT = {'machine_sentinel': (1., .42, .07), 'machine_construct': (.08, .85, .80), 'beast2_ash_burrower': (1., .35, .05), 'beast2_glasswing_ambusher': (.35, .75, 1.), 'beast2_furnace_caster': (1., .40, .06)}
CRYSTAL = {'machine_sentinel': ((.34, .03, .02), (1., .16, .02), .5), 'beast2_ash_burrower': ((.34, .03, .02), (1., .16, .02), .5), 'beast2_furnace_caster': ((.34, .03, .02), (1., .16, .02), .5),
           'beast2_glasswing_ambusher': ((.36, .55, .66), (.10, .30, .45), .35), 'machine_construct': ((.10, .62, .62), (.03, .5, .52), .8)}
HIDE = {'beast2_ash_burrower': (.035, .033, .035), 'beast2_glasswing_ambusher': (.06, .065, .085), 'beast2_furnace_caster': (.20, .13, .08)}


def smooth(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)


def paint(slot, ao, wear, up):
    """the colour of a corner (sRGB): bare bright edges on metal, chipped enamel, soot in the creases, moss where a crease looks up"""
    c = np.array(SOLID.get(slot, (.5, .5, .5)))[None] * np.ones((len(ao), 1)); edge = smooth(.80, .98, wear)[:, None]; crease = (1 - smooth(.15, .55, ao))[:, None]
    if slot in ('iron', 'brass', 'horn', 'chitin', 'slag'): c = c * (1 + .25 * edge)
    elif slot == 'enamel': c = c + (PRIMER - c) * edge * .35
    elif slot == 'ash': c = c * (1 - .25 * edge)
    if slot != 'moss':
        c = c + (SOOT - c) * crease * .72
        if slot in ('iron', 'brass', 'enamel'): c = c + (MOSS - c) * crease * np.clip(up, 0, 1)[:, None] * .55
    return np.clip(c * (.62 + .38 * ao)[:, None], 0, 1)


def lin(c):
    c = np.asarray(c, float); return np.where(c <= .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4)


def mat(name, kind, col=(1, 1, 1), emit=None, strength=0.):
    m = bpy.data.materials.new(name); m.use_nodes = True; nt = m.node_tree; bs = nt.nodes['Principled BSDF']

    def put(key, v):
        if key in bs.inputs: bs.inputs[key].default_value = v
    if kind == 'solid':
        a = nt.nodes.new('ShaderNodeAttribute'); a.attribute_name = 'Col'; nt.links.new(a.outputs['Color'], bs.inputs['Base Color']); put('Metallic', .35); put('Roughness', .5)
    elif kind == 'hide':
        put('Base Color', (*lin(col), 1)); put('Roughness', .75)
    elif kind == 'light':
        put('Base Color', (*lin(col) * .6, 1)); put('Emission Color', (*lin(emit), 1)); put('Emission Strength', strength); put('Roughness', .3)
    elif kind == 'crystal':
        put('Base Color', (*lin(col), 1)); put('Emission Color', (*lin(emit), 1)); put('Emission Strength', strength); put('Roughness', .12); put('Metallic', .0); put('Specular IOR Level', .9)
    elif kind == 'glass':
        put('Base Color', (.75, .9, .95, 1)); put('Roughness', .05); put('Alpha', .22); put('Specular IOR Level', 1.); m.blend_method = 'BLEND' if hasattr(m, 'blend_method') else m.blend_method
        try: m.surface_render_method = 'BLENDED'
        except Exception: pass
    return m


def body_mesh(path):
    d = open(path, 'rb').read(); nv, nt = struct.unpack_from('<ii', d, 0); rec = np.frombuffer(d, np.dtype([('p', '<f4', 3), ('b', '<i4'), ('u', '<f4', 2)]), nv, 8)
    T = np.frombuffer(d, '<i4', nt * 3, 8 + nv * rec.itemsize).reshape(-1, 3); return rec['p'][:, [0, 2, 1]].astype(float), T[:, ::-1]


def build(name, lod, at=(0, 0, 0)):
    V, T, N, C, sl, slots, uv = lod; objs = []; col = np.zeros((len(T), 3, 4)); col[..., 3] = 1
    for i, slot in enumerate(slots):
        f = sl == i
        if slot in SOLID or slot not in ('coals', 'lamp', 'crystal', 'glass'): col[f, :, :3] = lin(paint(slot, C[f][..., 0].ravel(), C[f][..., 1].ravel(), N[f][..., 2].ravel())).reshape(-1, 3, 3)
    kinds = {'solid': [i for i, s in enumerate(slots) if s not in ('coals', 'lamp', 'crystal', 'glass')], 'light': [i for i, s in enumerate(slots) if s in ('coals', 'lamp')],
             'crystal': [i for i, s in enumerate(slots) if s == 'crystal'], 'glass': [i for i, s in enumerate(slots) if s == 'glass']}
    for kind, ids in kinds.items():
        f = np.isin(sl, ids)
        if not f.any(): continue
        me = bpy.data.meshes.new(name + kind); W = V[T[f]].reshape(-1, 3) + np.array(at); me.from_pydata(W.tolist(), [], np.arange(len(W)).reshape(-1, 3).tolist()); me.update()
        a = me.color_attributes.new('Col', 'FLOAT_COLOR', 'CORNER'); a.data.foreach_set('color', col[f].reshape(-1, 4).astype(np.float32).ravel())
        me.normals_split_custom_set(N[f].reshape(-1, 3).tolist())
        if kind == 'solid': m = mat(name + 's', 'solid')
        elif kind == 'light': m = mat(name + 'l', 'light', LIGHT[name], LIGHT[name], 3.2)
        elif kind == 'crystal': c = CRYSTAL[name]; m = mat(name + 'c', 'crystal', c[0], c[1], c[2])
        else: m = mat(name + 'g', 'glass')
        me.materials.append(m); o = bpy.data.objects.new(name + kind, me); bpy.context.scene.collection.objects.link(o); objs.append(o)
    return objs


def stand_in(name, dumps, at=(0, 0, 0)):
    key = name.replace('beast2_', '')
    if not dumps or name not in HIDE or not os.path.exists(os.path.join(dumps, key + '_body.bin')): return
    V, T = body_mesh(os.path.join(dumps, key + '_body.bin')); me = bpy.data.meshes.new(name + 'body'); me.from_pydata((V + np.array(at)).tolist(), [], T.tolist()); me.update()
    for p in me.polygons: p.use_smooth = True
    me.materials.append(mat(name + 'h', 'hide', HIDE[name])); bpy.context.scene.collection.objects.link(bpy.data.objects.new(name + 'body', me))


def man(at):
    """a 1.8 m figure for the size"""
    me = bpy.data.meshes.new('man'); bm_v = []; bm_f = []

    def boxm(c, h):
        n = len(bm_v); x, y, z = c; a, b, d = h
        bm_v.extend([(x + i * a, y + j * b, z + k * d) for k in (-1, 1) for j in (-1, 1) for i in (-1, 1)])
        bm_f.extend([(n, n + 1, n + 3, n + 2), (n + 4, n + 6, n + 7, n + 5), (n, n + 4, n + 5, n + 1), (n + 2, n + 3, n + 7, n + 6), (n, n + 2, n + 6, n + 4), (n + 1, n + 5, n + 7, n + 3)])
    boxm((at[0], at[1], 1.68), (.10, .10, .12)); boxm((at[0], at[1], 1.22), (.21, .12, .32)); boxm((at[0] - .1, at[1], .45), (.08, .09, .45)); boxm((at[0] + .1, at[1], .45), (.08, .09, .45))
    me.from_pydata(bm_v, [], bm_f); me.materials.append(mat('man', 'hide', (.32, .34, .38))); bpy.context.scene.collection.objects.link(bpy.data.objects.new('man', me))


def stage(night=False):
    sc = bpy.context.scene
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
    for e in ('BLENDER_EEVEE_NEXT', 'BLENDER_EEVEE'):
        try: sc.render.engine = e; break
        except Exception: pass
    if sc.world is None: sc.world = bpy.data.worlds.new('w')
    sc.world.use_nodes = True; bg = sc.world.node_tree.nodes['Background']; bg.inputs[0].default_value = (.05, .06, .10, 1) if night else (.42, .44, .47, 1); bg.inputs[1].default_value = .25 if night else 1.
    sun = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN')); sun.data.energy = .25 if night else 3.2; sun.data.color = (.6, .7, 1) if night else (1, .96, .9); sun.rotation_euler = (math.radians(52), 0, math.radians(215)); sc.collection.objects.link(sun)
    me = bpy.data.meshes.new('floor'); me.from_pydata([(-30, -30, 0), (30, -30, 0), (30, 30, 0), (-30, 30, 0)], [], [(0, 1, 2, 3)]); me.materials.append(mat('floor', 'hide', (.46, .44, .41))); sc.collection.objects.link(bpy.data.objects.new('floor', me))
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.lens = 60; sc.view_settings.view_transform = 'Standard'
    try: sc.eevee.taa_render_samples = 24
    except Exception: pass
    return sc, cam


def shoot(sc, cam, centre, dist, direction, path, size=(900, 900)):
    d = Vector(direction).normalized(); cam.location = Vector(centre) + d * dist; cam.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler()
    sc.render.resolution_x, sc.render.resolution_y = size; sc.render.filepath = path; bpy.ops.render.render(write_still=True)


def sheets(made, folder, dumps):
    os.makedirs(folder, exist_ok=True)
    for name, whole in made.items():
        V = whole[0][0]; lo = V.min(0); hi = V.max(0); c = (lo + hi) / 2; h = max(hi[2], 1.0); span = max(hi[2], hi[0] - lo[0], hi[1] - lo[1]); centre = (0, c[1], hi[2] * .5); dist = span * 2.3 + .6
        for night in (False, True):
            sc, cam = stage(night); build(name, whole[0]); stand_in(name, dumps); man((-(hi[0] - lo[0]) / 2 - .55, c[1]))
            views = (('front', (.62, 1, .22)), ('side', (1, .08, .12)), ('back', (-.6, -1, .3))) if not night else (('night', (.62, 1, .22)),)
            for tag, d in views: shoot(sc, cam, centre, dist, d, os.path.join(folder, name + '_' + tag + '.png'))
        # the thin level as the player sees it from 25 m on a 1080 line screen (fov 55): shown at four times that size
        sc, cam = stage(False); build(name, whole[1]); stand_in(name, dumps); cam.data.lens = 60
        px = int(max(64, hi[2] / (2 * 25 * math.tan(math.radians(27.5))) * 1080 * 4 * 1.5)); shoot(sc, cam, centre, dist, (.62, 1, .22), os.path.join(folder, name + '_far.png'), (px, px))
        print('SHOWN', name, flush=True)
