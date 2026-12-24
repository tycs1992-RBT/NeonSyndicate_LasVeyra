"""Look Revamp children, part 4: preview pictures (used by kids.py). Draws the finished meshes with materials that follow the
shaders of the game closely enough to judge shape, colour and fit: LookCloth (box laid scans times a dye), LookSkin, LookHair."""
import math, os
import bpy
import numpy as np
from mathutils import Vector
from faces import lin, step, unit

SURF = 'C:/games/NeonSyndicate_LookRevamp/Assets/NeonSyndicate/Resources/Look/Surfaces'


def scene(samples=56, sky=(.46, .49, .54), power=.62):
    for o in list(bpy.data.objects): bpy.data.objects.remove(o, do_unlink=True)
    sc = bpy.context.scene; sc.render.engine = 'CYCLES'; sc.cycles.samples = samples; sc.cycles.use_denoising = True
    try:
        pr = bpy.context.preferences.addons['cycles'].preferences; pr.compute_device_type = 'OPTIX'; pr.get_devices(); [setattr(d, 'use', True) for d in pr.devices]; sc.cycles.device = 'GPU'
    except Exception as e: print('CPU render', e)
    w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; b = w.node_tree.nodes['Background']; b.inputs[0].default_value = (*sky, 1); b.inputs[1].default_value = power; sc.view_settings.view_transform = 'Standard'; return sc


def mesh(P, F, name, N=None):
    me = bpy.data.meshes.new(name); me.from_pydata(np.asarray(P).tolist(), [], np.asarray(F).tolist()); me.polygons.foreach_set('use_smooth', [True] * len(F))
    if N is not None: me.normals_split_custom_set_from_vertices(np.asarray(N).tolist())
    ob = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(ob); return ob


def colour(me, name, C): a = me.color_attributes.new(name, 'FLOAT_COLOR', 'POINT'); a.data.foreach_set('color', np.asarray(C, 'f4').ravel())


def material(name):
    m = bpy.data.materials.new(name); m.use_nodes = True; return m, m.node_tree, m.node_tree.nodes['Principled BSDF']


def skin(P, N, F, uv, C, picture, name='skin'):
    """One mesh for skin and eyes: the green of the vertex colour says eye."""
    ob = mesh(P, F, name, N); me = ob.data; u = me.uv_layers.new(name='u'); u.data.foreach_set('uv', np.asarray(uv)[np.asarray(F).ravel()].astype('f4').ravel()); colour(me, 'c', C); m, nt, b = material(name); t = nt.nodes.new('ShaderNodeTexImage'); t.image = picture; a = nt.nodes.new('ShaderNodeVertexColor'); a.layer_name = 'c'; s = nt.nodes.new('ShaderNodeSeparateColor'); nt.links.new(a.outputs[0], s.inputs[0])
    mul = nt.nodes.new('ShaderNodeMix'); mul.data_type = 'RGBA'; mul.blend_type = 'MULTIPLY'; mul.inputs[0].default_value = 1.; g = nt.nodes.new('ShaderNodeMath'); g.operation = 'MULTIPLY_ADD'; g.inputs[1].default_value = .65; g.inputs[2].default_value = .35; nt.links.new(s.outputs[0], g.inputs[0]); nt.links.new(t.outputs[0], mul.inputs[6]); nt.links.new(g.outputs[0], mul.inputs[7]); nt.links.new(mul.outputs[2], b.inputs['Base Color'])
    r = nt.nodes.new('ShaderNodeMath'); r.operation = 'MULTIPLY_ADD'; r.inputs[1].default_value = -.42; r.inputs[2].default_value = .54; nt.links.new(s.outputs[1], r.inputs[0]); nt.links.new(r.outputs[0], b.inputs['Roughness']); b.inputs['Subsurface Weight'].default_value = .12; b.inputs['Subsurface Scale'].default_value = .006; me.materials.append(m); return ob


def hair(P, N, F, uv, C, tone, name='hair'):
    ob = mesh(P, F, name, N); me = ob.data; tone = np.asarray(tone); num = C[:, 1]; under = num < .01; fr = lambda x: x - np.floor(x); r1, r2 = fr(num * 91.7), fr(num * 37.31 + .31); col = tone * (.66 + .64 * r1)[:, None]; col = col * (1 - .7 * r2[:, None]) + col * np.array([1.10, .97, .82]) * .7 * r2[:, None]; col = col * (.62 + .38 * np.clip(C[:, 0] * 3.5 + .12, 0, 1))[:, None] * np.where(under, .6, 1.)[:, None] * .92 * (.42 + .58 * C[:, 2])[:, None]
    par = np.stack([C[:, 3] * uv[:, 0] + fr(num * 37.31), uv[:, 1] * 95 + num * 61, np.where(under, 0, .10 + .55 * step(.35, 1., C[:, 0])), np.ones(len(P))], 1); colour(me, 'base', np.concatenate([col, np.ones((len(P), 1))], 1)); colour(me, 'par', par); m, nt, b = material(name)
    def node(op, *a):
        n = nt.nodes.new('ShaderNodeMath'); n.operation = op
        for i, x in enumerate(a): (nt.links.new(x, n.inputs[i]) if not isinstance(x, (int, float)) else setattr(n.inputs[i], 'default_value', x))
        return n.outputs[0]
    q = nt.nodes.new('ShaderNodeVertexColor'); q.layer_name = 'par'; s = nt.nodes.new('ShaderNodeSeparateColor'); nt.links.new(q.outputs[0], s.inputs[0]); ph = node('MULTIPLY', node('ADD', s.outputs[0], node('MULTIPLY', node('SINE', s.outputs[1]), .16)), 6.28318); hr = node('MULTIPLY_ADD', node('SINE', ph), .5, .5); k = node('MULTIPLY_ADD', hr, .62, .62)
    c = nt.nodes.new('ShaderNodeVertexColor'); c.layer_name = 'base'; mx = nt.nodes.new('ShaderNodeVectorMath'); mx.operation = 'SCALE'; nt.links.new(c.outputs[0], mx.inputs[0]); nt.links.new(k, mx.inputs[3]); nt.links.new(mx.outputs[0], b.inputs['Base Color']); nt.links.new(node('GREATER_THAN', hr, s.outputs[2]), b.inputs['Alpha']); b.inputs['Roughness'].default_value = .46; b.inputs['Specular IOR Level'].default_value = .35; me.materials.append(m); return ob


# kind of cloth per slot as LookWardrobe has it: scan, metres per tile, smoothness, metal, kind
CLOTHS = dict(denim=('Denim', .30, .22, 0, 0), linen=('Linen', .26, .20, 0, 0), cloth=('Linen', .30, .20, 0, 0), cloth2=('Linen', .30, .20, 0, 0), coat=('Denim', .34, .2, 0, 0), vest=('Denim', .30, .2, 0, 0), scarf=('Linen', .24, .2, 0, 0), leather=('Leather', .32, .42, 0, 1), leather2=('Leather', .26, .42, 0, 1), metal=('MetalPainted', .3, .6, .9, 2), steel=('MetalPainted', .3, .6, .9, 2), crystal=(None, .3, .8, 0, 4), hair=(None, .3, .4, 0, 3))


def dye(c, kind): c = np.array(c); g = c @ np.array([.30, .59, .11]); c = c * .76 + g * .24; return lin(np.clip(c * (1.2 if kind < 2 else 1.), 0, 1))


def cloth(P, N, F, C, rest, slots, dyes, name='cloth'):
    """rest: the place of every point in the rest pose, so the weave does not swim when the picture shows a pose."""
    k = np.clip(np.floor((C[:, 2] * 255 + .5) / 25).astype(int), 0, 9); obs = []
    for i, slot in enumerate(slots):
        f = np.asarray(F)[k[np.asarray(F)[:, 0]] == i]
        if not len(f): continue
        u, j = np.unique(f, return_inverse=True); ob = mesh(P[u], j.reshape(-1, 3), name + slot, N[u]); me = ob.data; scan, tile, smooth, metal, kind = CLOTHS[slot]; edge = np.clip((C[u, 1] - .5) * 2.2, 0, 1); dent = np.clip((.5 - C[u, 1]) * 2.2, 0, 1); sh = (.45 + .55 * C[u, 0]) * (1 + .30 * edge) * (1 - .28 * dent); hem = C[u, 3]; seam = np.exp(-((hem - .23) / .05) ** 2) if kind < 2 else 0 * hem
        c = dye(dyes[slot], kind)[None] * (sh * (1 - .22 * seam))[:, None]; colour(me, 'base', np.concatenate([c, np.ones((len(u), 1))], 1)); at = me.attributes.new('rest', 'FLOAT_VECTOR', 'POINT'); at.data.foreach_set('vector', (rest[u] / tile).astype('f4').ravel()); m, nt, b = material(name + slot); q = nt.nodes.new('ShaderNodeVertexColor'); q.layer_name = 'base'
        if scan:
            t = nt.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load([os.path.join(SURF, x) for x in os.listdir(SURF) if x.lower().startswith(scan.lower() + '_c') and not x.endswith('.meta')][0], check_existing=True); t.projection = 'BOX'; t.projection_blend = .3; a = nt.nodes.new('ShaderNodeAttribute'); a.attribute_name = 'rest'; nt.links.new(a.outputs['Vector'], t.inputs[0]); im = t.image; small = np.empty(len(im.pixels), 'f4'); im.pixels.foreach_get(small); mean = lin(small.reshape(-1, 4)[::97, :3]).mean(0)
            v = nt.nodes.new('ShaderNodeVectorMath'); v.operation = 'DIVIDE'; g = nt.nodes.new('ShaderNodeRGBToBW'); nt.links.new(t.outputs[0], g.inputs[0]); lum = float(mean @ np.array([.3, .59, .11])); s = nt.nodes.new('ShaderNodeMath'); s.operation = 'MULTIPLY_ADD'; s.inputs[1].default_value = .8 / max(lum, .02); s.inputs[2].default_value = .2; nt.links.new(g.outputs[0], s.inputs[0]); mx = nt.nodes.new('ShaderNodeVectorMath'); mx.operation = 'SCALE'; nt.links.new(q.outputs[0], mx.inputs[0]); nt.links.new(s.outputs[0], mx.inputs[3]); nt.links.new(mx.outputs[0], b.inputs['Base Color']); bp = nt.nodes.new('ShaderNodeBump'); bp.inputs['Strength'].default_value = .35; bp.inputs['Distance'].default_value = .002; nt.links.new(g.outputs[0], bp.inputs['Height']); nt.links.new(bp.outputs[0], b.inputs['Normal'])
        else: nt.links.new(q.outputs[0], b.inputs['Base Color'])
        b.inputs['Roughness'].default_value = 1 - smooth * .75; b.inputs['Metallic'].default_value = metal
        if kind == 4: b.inputs['Emission Color'].default_value = (*dye(dyes[slot], 4), 1); b.inputs['Emission Strength'].default_value = .5
        me.materials.append(m); obs.append(ob)
    return obs


def lights(at, k=1.):
    for loc, e, sz in (((-1.6, -2.6, 2.4), 105, 1.0), ((2.8, -1.8, 1.4), 38, 2.0), ((.8, 2.4, 2.4), 75, 1.0)):
        l = bpy.data.lights.new('l', 'AREA'); l.energy = e * k; l.size = sz; ob = bpy.data.objects.new('l', l); ob.location = Vector(at) + Vector(loc); ob.rotation_euler = (Vector(at) - ob.location).to_track_quat('-Z', 'Y').to_euler(); bpy.context.scene.collection.objects.link(ob)


def floor(z=0.): ob = mesh([(-9, -9, z), (9, -9, z), (9, 9, z), (-9, 9, z)], [(0, 1, 2, 3)], 'floor'); m, nt, b = material('floor'); b.inputs['Base Color'].default_value = (.20, .20, .21, 1); b.inputs['Roughness'].default_value = .9; ob.data.materials.append(m)


def shoot(path, at, wide, high, px, elev=4.):
    sc = bpy.context.scene; cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.type = 'ORTHO'; cam.data.ortho_scale = max(wide, high); sc.render.resolution_x, sc.render.resolution_y = int(wide * px), int(high * px); e = math.radians(elev); cam.location = Vector(at) + Vector((0, -5 * math.cos(e), 5 * math.sin(e))); cam.rotation_euler = (math.pi / 2 - e, 0, 0); sc.render.filepath = path; bpy.ops.render.render(write_still=True); print('PICTURE', path, flush=True)


def turn(P, a, c=(0, 0)): a = math.radians(a); P = np.asarray(P, float); x, y = P[..., 0] - c[0], P[..., 1] - c[1]; return np.stack([c[0] + x * math.cos(a) - y * math.sin(a), c[1] + x * math.sin(a) + y * math.cos(a), P[..., 2]], -1)
