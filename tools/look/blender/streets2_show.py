"""Proof pictures of maker streets2 (Cycles on the processor): the three carriers with words, the eight street things,
one street corner by day and by night. Called by kit_streets2.py with the freshly built parts."""
import bpy, math, os
import numpy as np
from mathutils import Vector

FAM = {'ember': (.85, .22, .04), 'storm': (.06, .55, .5), 'void': (.3, .1, .58), 'glass': (.18, .45, .8)}
CLOTH = {'ember': (.56, .17, .10), 'storm': (.12, .42, .40), 'void': (.30, .17, .46), 'glass': (.20, .33, .52)}
SLOT = {'stone': ((.64, .6, .52), .85, 0), 'rock': ((.2, .17, .14), .9, 0), 'vine': ((.16, .3, .1), .8, 0), 'wood': ((.42, .3, .2), .75, 0), 'sack': ((.5, .42, .3), .95, 0), 'rope': ((.45, .38, .26), .95, 0),
        'gild': ((.8, .58, .25), .35, 1), 'iron': ((.12, .12, .13), .5, 1), 'slate': ((.2, .24, .3), .25, 0), 'wax': ((.85, .8, .66), .6, 0)}
NAMES = ('street_trough', 'street_stall', 'street_banner', 'street_bench', 'street_cart', 'street_fountain', 'street_shrine', 'street_crates')
BACK = (.31, .68, .34, 1.06, .57, .48, .5, .47)
FONT = None

def rz(V, a):
    c, s = math.cos(a), math.sin(a); V = np.asarray(V, float)
    return np.stack([V[:, 0] * c - V[:, 1] * s, V[:, 0] * s + V[:, 1] * c, V[:, 2]], 1)

def shader(m):
    try: m.use_nodes = True
    except Exception: pass
    nt = m.node_tree; b = None
    for n in nt.nodes:
        if n.bl_idname == 'ShaderNodeBsdfPrincipled': b = n
    if b is None:
        b = nt.nodes.new('ShaderNodeBsdfPrincipled'); out = nt.nodes.new('ShaderNodeOutputMaterial'); nt.links.new(b.outputs[0], out.inputs[0])
    return nt, b

def flat(name, col, rough=.9, metal=0., emit=0.):
    m = bpy.data.materials.get(name)
    if m: return m
    m = bpy.data.materials.new(name); nt, b = shader(m)
    b.inputs['Base Color'].default_value = (col[0], col[1], col[2], 1); b.inputs['Roughness'].default_value = rough; b.inputs['Metallic'].default_value = metal
    if emit: b.inputs['Emission Color'].default_value = (col[0], col[1], col[2], 1); b.inputs['Emission Strength'].default_value = emit
    return m

def kitmat(slot, night):
    key = 'kit_' + slot + ('_n' if night else '_d'); m = bpy.data.materials.get(key)
    if m: return m
    m = bpy.data.materials.new(key); nt, b = shader(m); at = nt.nodes.new('ShaderNodeVertexColor'); at.layer_name = 'Col'
    nt.links.new(at.outputs['Color'], b.inputs['Base Color'])
    col, rough, metal = SLOT.get(slot, ((.6, .6, .6), .8, 0)); b.inputs['Roughness'].default_value = rough; b.inputs['Metallic'].default_value = metal
    if slot == 'crystal':
        b.inputs['Roughness'].default_value = .15; nt.links.new(at.outputs['Color'], b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = 2.4 if night else .6
    if slot == 'lamp':
        nt.links.new(at.outputs['Color'], b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = 7 if night else 2.5
    return m

def colour(slot, fam, dark):
    if slot == 'crystal': return FAM[fam]
    if slot == 'cloth': return CLOTH[fam]
    if slot == 'lamp': return (1, .55, .14)
    if slot == 'wood' and dark: return (.3, .19, .11)
    return SLOT.get(slot, ((.6, .6, .6), 0, 0))[0]

def place(res, name, loc, yaw=0., scale=(1, 1, 1), fam='storm', night=False, dark=False):
    V, T, N, C, sl, names, uv = res[name][0]
    P = rz(V * np.array(scale, float), yaw) + np.array(loc, float)
    me = bpy.data.meshes.new(name); me.from_pydata(P.tolist(), [], T.tolist()); me.update()
    for n in names: me.materials.append(kitmat(n, night))
    me.polygons.foreach_set('material_index', np.asarray(sl, np.int32))
    a = me.color_attributes.new('Col', 'FLOAT_COLOR', 'CORNER'); base = np.repeat(np.array([colour(n, fam, dark) for n in names], float)[sl], 3, 0)
    cc = np.asarray(C, float).reshape(-1, 4); c = np.ones((len(T) * 3, 4)); c[:, :3] = base * (cc[:, :1] ** 1.2) * (.85 + .3 * cc[:, 2:3])
    cry = np.repeat(np.array([n == 'crystal' for n in names])[sl], 3); c[cry, :3] = base[cry] * (.35 + .9 * np.clip(cc[cry, 3:4], 0, 1) ** 2)
    a.data.foreach_set('color', c.astype(np.float32).ravel())
    o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); return o

def slab(lo, hi, col, rough=.9, emit=0.):
    V = [[x, y, z] for z in (lo[2], hi[2]) for y in (lo[1], hi[1]) for x in (lo[0], hi[0])]
    F = [(0, 2, 3, 1), (4, 5, 7, 6), (0, 1, 5, 4), (2, 6, 7, 3), (0, 4, 6, 2), (1, 3, 7, 5)]
    me = bpy.data.meshes.new('slab'); me.from_pydata(V, [], F); me.update(); me.materials.append(flat('f%.2f%.2f%.2f%.1f' % (col[0], col[1], col[2], emit), col, rough, 0., emit))
    o = bpy.data.objects.new('slab', me); bpy.context.scene.collection.objects.link(o); return o

def words(text, loc, width, height, col, metal=0., lip=None, yaw=0.):
    cu = bpy.data.curves.new('t', 'FONT'); cu.body = text; cu.align_x = 'CENTER'; cu.align_y = 'CENTER'
    if FONT: cu.font = FONT
    cu.small_caps_scale = .78
    for f in cu.body_format: f.use_small_caps = True
    o = bpy.data.objects.new('t', cu); bpy.context.scene.collection.objects.link(o); o.rotation_euler = (math.pi / 2, 0, yaw); o.location = loc
    bpy.context.view_layer.update(); d = o.dimensions; s = min(width / max(d.x, 1e-3), height / max(d.y, 1e-3)); o.scale = (s, s, s)
    cu.materials.append(flat('ink%.2f%.0f' % (col[0], metal), col, .45 if metal else .9, metal))
    if lip:
        c2 = cu.copy(); c2.materials.clear(); c2.materials.append(flat('lip%.2f' % lip[0], lip, .9)); o2 = bpy.data.objects.new('t2', c2); bpy.context.scene.collection.objects.link(o2)
        o2.rotation_euler = o.rotation_euler; o2.scale = o.scale; h = .014 * math.cos(yaw); o2.location = (loc[0] + h, loc[1] + .003, loc[2] - .014)

def reset():
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)

def shoot(path, loc, look, lens, night):
    sc = bpy.context.scene
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.lens = lens
    cam.location = loc; cam.rotation_euler = (Vector(look) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler()
    sun = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN')); sc.collection.objects.link(sun)
    sun.rotation_euler = (math.radians(50), 0, math.radians(-40)); sun.data.energy = .12 if night else 3.2; sun.data.color = (.55, .65, 1) if night else (1, .95, .86)
    if sc.world is None: sc.world = bpy.data.worlds.new('w')
    try: sc.world.use_nodes = True
    except Exception: pass
    nt = sc.world.node_tree; bg = None
    for n in nt.nodes:
        if n.bl_idname == 'ShaderNodeBackground': bg = n
    if bg is None:
        bg = nt.nodes.new('ShaderNodeBackground'); out = nt.nodes.new('ShaderNodeOutputWorld'); nt.links.new(bg.outputs[0], out.inputs[0])
    bg.inputs[0].default_value = (.05, .07, .13, 1) if night else (.4, .55, .85, 1); bg.inputs[1].default_value = .45 if night else .8
    try: sc.view_settings.view_transform = 'Standard'
    except Exception: pass
    sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = 36; sc.cycles.use_denoising = True
    sc.render.resolution_x = 1280; sc.render.resolution_y = 720; sc.render.resolution_percentage = 100
    sc.render.image_settings.file_format = 'JPEG'; sc.render.image_settings.quality = 90; sc.render.filepath = path; bpy.ops.render.render(write_still=True)
    print('SHOT', path, flush=True)

STONE = (.5, .46, .39); PAVE = (.36, .35, .33); ROAD = (.2, .2, .22)

def plate(res, kind, x, y, z, s, fam, text, night, yaw=0.):
    wood = kind == 'plate_scroll'
    place(res, kind, (x, y, z), yaw, (s, 1, s), fam, night, dark=True)
    words(text, (x, y - .012, z), 3 * s * (.84 if wood else .9), s * .74, (.8, .58, .25) if wood else (.07, .055, .045), 1. if wood else 0., (.03, .02, .012) if wood else (.95, .92, .84))

def carriers(res, folder):
    reset(); slab((-10, .3, -.5), (10, .8, 6), STONE); slab((-10, -8, -.6), (10, .8, 0), PAVE)
    plate(res, 'plate_stone', -5.6, .14, 3.0, 1.25, 'void', 'Resonance Archive', False)
    plate(res, 'plate_chain', 0, .1, 2.7, 1.25, 'ember', "Dante Rook's\nCrystal Forge", False)
    plate(res, 'plate_scroll', 5.6, .2, 3.0, 1.25, 'storm', 'Veyra Lofts', False)
    shoot(os.path.join(folder, 'a.jpg'), (0, -15.5, 2.9), (0, 0, 2.8), 32, False)

def parts(res, folder):
    reset(); slab((-16, -12, -.6), (16, 2, 0), PAVE); slab((-16, 1.3, 0), (16, 1.8, 4.6), STONE)
    fams = ('storm', 'ember', 'void', 'glass', 'ember', 'glass', 'void', 'storm')
    for i, n in enumerate(NAMES):
        x = ((i % 4) - 1.5) * (4.4 if i < 4 else 3.7)
        place(res, n, (x, 1.15 - BACK[i] if i < 4 else -4.6, 0), 0, (1, 1, 1), fams[i])
    shoot(os.path.join(folder, 'b.jpg'), (0, -17.5, 4.8), (0, -2, 1.1), 27, False)

def corner(res, folder, night):
    reset(); f = 'storm'
    slab((-45, -30, -.7), (45, -4, -.15), ROAD, .6); slab((9, -30, -.7), (17, 40, -.15), ROAD, .6)
    slab((-45, -4, -.6), (9, 0, 0), PAVE); slab((5, 0, -.6), (9, 40, 0), PAVE); slab((-45, -20.2, -.6), (9, -16.2, 0), PAVE)
    slab((-45, 0, 0), (5, 12, 9.5), STONE); slab((-45, -32, 0), (9, -20.2, 8.5), STONE); slab((17, -32, 0), (40, 40, 7), STONE)
    for x in (0, -17):
        slab((x - 1, -.04, 0), (x + 1, .02, 2.9), (.07, .05, .04)); slab((x - 1.35, -.14, 0), (x - 1, 0, 3.1), (.72, .69, .62)); slab((x + 1, -.14, 0), (x + 1.35, 0, 3.1), (.72, .69, .62)); slab((x - 1.35, -.14, 2.9), (x + 1.35, 0, 3.25), (.72, .69, .62))
    for i in range(9):
        x = -40 + i * 5.2
        if abs(x) < 2.5 or abs(x + 17) < 2.5: continue
        slab((x - .7, -.03, 5.2), (x + .7, .02, 7.4), (1, .6, .25) if night and i % 3 else (.08, .09, .11), .3, 2.2 if night and i % 3 else 0.)
    plate(res, 'plate_stone', 0, -.17, 4.0, .9, f, 'Resonance Archive', night)
    plate(res, 'plate_chain', -17, -.2, 4.3, .9, 'ember', "Dante Rook's\nCrystal Forge", night)
    for i, x in ((1, -12.2), (7, -9.6), (2, -7.9), (5, -5.3), (6, -3.6)): place(res, NAMES[i], (x, -(BACK[i] + .15), 0), 0, (1, 1, 1), f, night)
    for i, x in ((4, -9.5), (3, -5.6), (0, -2.9)): place(res, NAMES[i], (x, -20.2 + BACK[i] + .15, 0), math.pi, (1, 1, 1), f, night)
    shoot(os.path.join(folder, 'd.jpg' if night else 'c.jpg'), (11, -10.1, 3.3), (-10, -10.1, 1.0), 22, night)

def run(res, folder):
    global FONT
    os.makedirs(folder, exist_ok=True)
    # A bold serif font of this machine, given by its path (the game takes its own through UIHead).
    p = os.environ.get('LOOK_SERIF_FONT', '')
    if p and os.path.exists(p): FONT = bpy.data.fonts.load(p)
    carriers(res, folder); parts(res, folder); corner(res, folder, False); corner(res, folder, True)
