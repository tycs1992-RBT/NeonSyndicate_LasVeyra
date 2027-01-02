"""Heartfall (Run 9), job C: offline pictures of the battlefield parts (no part of the game: a check of shape and size).

blender -b --factory-startup -t 4 -P field_show.py -- <picture folder>

Writes field_sheet.png (all parts beside a grey 1.85 m man, four tiles) and field_view.png (the field from 1.7 m height,
46 m south of the shard). Rendered on the processor. The colours stand in for the game's materials.
"""
import sys, os, math
sys.dont_write_bytecode = True
import numpy as np
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import bpy
from mathutils import Vector
import field_parts as fp

PI = math.pi
sc = bpy.context.scene
COL = {'rock': ((.50, .46, .38), None, 0, .85, 0), 'iron': ((.30, .19, .08), None, 0, .45, .9), 'crystal': ((.045, .025, .085), (.35, .12, .8), .05, .10, 0),
       'lamp': ((1, .7, .3), (1., .62, .22), 6., .3, 0), 'slate': ((.02, .018, .03), None, 0, .2, 0), 'man': ((.45, .45, .45), None, 0, .8, 0), 'ground': ((.09, .08, .075), None, 0, .9, 0)}
_RAW = {}


def mat(slot):
    m = bpy.data.materials.get(slot)
    if m: return m
    base, emit, strength, rough, metal = COL[slot]
    m = bpy.data.materials.new(slot); m.use_nodes = True; b = m.node_tree.nodes['Principled BSDF']
    b.inputs['Base Color'].default_value = (*base, 1); b.inputs['Roughness'].default_value = rough; b.inputs['Metallic'].default_value = metal
    if emit: b.inputs['Emission Color'].default_value = (*emit, 1); b.inputs['Emission Strength'].default_value = strength
    return m


def clear():
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
    for m in list(bpy.data.meshes): bpy.data.meshes.remove(m)


def mesh(V, T, slot, at=(0, 0, 0), M=None, smooth=False):
    V = np.asarray(V, float)
    if M is not None: V = V @ np.asarray(M).T
    me = bpy.data.meshes.new(slot); me.from_pydata((V + np.asarray(at, float)).tolist(), [], np.asarray(T, int).tolist()); me.update()
    if smooth: me.polygons.foreach_set('use_smooth', np.ones(len(me.polygons), bool))
    me.materials.append(mat(slot)); o = bpy.data.objects.new(slot, me); sc.collection.objects.link(o); return o


def part(name, at=(0, 0, 0), M=None, pre=None, scale=1.):
    """a part at a place; pre moves it before it is turned (for a shell on its hinge)"""
    if name not in _RAW: _RAW[name] = fp.raw(name)
    V, T, sl, slots = _RAW[name]; V = V * scale
    if pre is not None: V = V @ np.asarray(pre).T
    for i, s in enumerate(slots):
        if (sl == i).any(): mesh(V, T[sl == i], s, at, M, name == 'heart_crater' and s == 'rock')


def man(at):
    x, y, z = at
    for c, h in (((0, 0, .45), (.09, .08, .45)), ((0, 0, 1.2), (.21, .12, .32)), ((0, 0, 1.69), (.10, .11, .16)), ((.29, 0, 1.15), (.055, .06, .36)), ((-.29, 0, 1.15), (.055, .06, .36))):
        P = fp.box(c, h); V, F = fp.hull(P); mesh(V, F, 'man', (x, y, z))
        if c[2] == .45: mesh(V + np.array([.11, 0, 0]), F, 'man', (x - .0, y, z)); mesh(V - np.array([.11, 0, 0]), F, 'man', (x, y, z))


def stage(sun=2.5, sky=(.05, .06, .09), ground=True, size=400.):
    if sc.world is None: sc.world = bpy.data.worlds.new('w')
    sc.world.use_nodes = True; bg = sc.world.node_tree.nodes['Background']; bg.inputs[0].default_value = (*sky, 1); bg.inputs[1].default_value = 1.
    l = bpy.data.lights.new('sun', 'SUN'); l.energy = sun; l.angle = .1; o = bpy.data.objects.new('sun', l); o.rotation_euler = (math.radians(55), 0, math.radians(-35)); sc.collection.objects.link(o)
    if ground: mesh([(-size, -size, 0), (size, -size, 0), (size, size, 0), (-size, size, 0)], [(0, 1, 2), (0, 2, 3)], 'ground')


def shoot(path, loc, look, lens, w, h):
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam
    cam.location = loc; d = Vector(look) - Vector(loc); cam.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler(); cam.data.lens = lens; cam.data.clip_start = .005; cam.data.clip_end = 2000
    sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = 16; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 3
    sc.render.resolution_x = w; sc.render.resolution_y = h; sc.render.resolution_percentage = 100; sc.view_settings.view_transform = 'Standard'
    sc.render.filepath = path; bpy.ops.render.render(write_still=True)


def anchor_whole(at):
    x, y, z = at; part('heart_anchor', at); part('heart_anchor_tip', (x, y, z + fp.ANCHOR_TIP_Y))
    for h, s, tilt in ((6.1, 1.0, .10), (6.8, .86, -.14), (7.4, .72, .18)): part('heart_anchor_ring', (x, y, z + h), fp.rx(tilt) @ fp.ry(tilt * .6), scale=s)


def chest(at, open_=0.):
    x, y, z = at; part('heart_chest_foot', at); part('heart_chest_heart', at)
    for i in range(4):
        M = fp.rz(i * PI / 2); part('heart_chest_shell', np.array(at) + M @ fp.HINGE, M, pre=fp.rx(-open_))


def shard(at, apart=0.):
    for i in range(7):
        s = fp.SEEDS[i]; push = np.array([s[0], s[1], (s[2] - 10) * .35]) * apart
        part('heart_shard_%d' % (i + 1), np.array(at) + fp.LEAN_M @ push)


def field():
    shard((0, 0, 0)); part('heart_crater')
    for deg in (0, 120, 240):
        a = math.radians(deg); anchor_whole((34 * math.sin(a), 34 * math.cos(a), 0)) if deg != 240 else part('heart_anchor_ruin', (34 * math.sin(a), 34 * math.cos(a), 0))
    for deg, h in ((180, 6), (60, 14), (300, 22)):
        a = math.radians(deg); r = math.sqrt(900 - h * h); M = fp.rz(-a)
        part('heart_seal', (r * math.sin(a), r * math.cos(a), h), M); part('heart_seal_knot', (r * math.sin(a), r * math.cos(a), h), M)
    chest((0, -12, 0)); man((2.5, -30, 0))


if __name__ == '__main__':
    args = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    out = args[0]; what = args[1:] or ['sheet', 'view']; os.makedirs(out, exist_ok=True)
    if 'sheet' in what:
        tiles = []
        clear(); stage(sky=(.12, .13, .17)); shard((0, 0, 0)); shard((24, 0, 0), 1.); anchor_whole((-13, 0, 0)); part('heart_anchor_ruin', (-24, 0, 0)); man((-8, -3, 0)); man((9, -6, 0))
        p = os.path.join(out, '_a.png'); shoot(p, (2, -95, 17), (2, 0, 12.5), 50, 750, 520); tiles.append(p)
        clear(); stage(); part('heart_seal', (-4.3, 0, 1.9)); part('heart_seal_knot', (-4.3, 0, 1.9)); part('heart_seal_dead', (-.7, 0, 1.9)); part('heart_seal_knot', (-2.5, -1.5, .7))
        chest((2.2, 0, 0)); chest((4.6, 0, 0), 1.25); part('heart_anchor_ring', (2.3, -2.4, .2)); part('heart_anchor_tip', (4.6, -2.2, .65)); man((.8, -1.2, 0))
        p = os.path.join(out, '_b.png'); shoot(p, (.3, -19, 4.2), (.3, 0, 1.5), 50, 750, 520); tiles.append(p)
        clear(); stage(sky=(.12, .13, .17)); part('heart_crater'); shard((0, 0, 0)); man((0, -21.5, 0)); man((6, -17, .9))
        p = os.path.join(out, '_c.png'); shoot(p, (0, -62, 26), (0, -3, 3), 35, 750, 520); tiles.append(p)
        clear(); stage(ground=True, size=1.)
        for i in range(5):
            a = i * 2 * PI / 5; part('heart_petal', (-.03 + math.sin(a) * .007, math.cos(a) * .007, 0), fp.rz(-a))
        part('heart_core', (-.03, 0, 0)); part('heart_petal', (.02, -.012, 0)); part('heart_core', (.045, 0, 0))
        p = os.path.join(out, '_d.png'); shoot(p, (0, -.11, .12), (0, 0, 0), 50, 750, 520); tiles.append(p)
        px = []
        for t in tiles:
            im = bpy.data.images.load(t); w, h = im.size; a = np.empty(w * h * 4, np.float32); im.pixels.foreach_get(a); px.append(a.reshape(h, w, 4)); bpy.data.images.remove(im); os.remove(t)
        big = np.concatenate([np.concatenate([px[2], px[3]], 1), np.concatenate([px[0], px[1]], 1)], 0)
        im = bpy.data.images.new('sheet', big.shape[1], big.shape[0]); im.pixels.foreach_set(big.ravel()); im.filepath_raw = os.path.join(out, 'field_sheet.png'); im.file_format = 'PNG'; im.save()
    if 'view' in what:
        clear(); stage(sun=1.6, sky=(.06, .07, .11)); field()
        shoot(os.path.join(out, 'field_view.png'), (0, -58, 1.7), (0, 0, 11), 17, 1500, 760)
    print('SHOWN', out, flush=True)
