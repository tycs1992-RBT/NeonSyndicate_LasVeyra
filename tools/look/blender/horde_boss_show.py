"""Look Revamp, sprint F2: offline pictures of the five horde bosses (no part of the game: a check of shape, size and colour).

blender -b --factory-startup -t 4 -P horde_boss_show.py -- <folder with the body dumps> <picture folder> [sheets] [outline] [strips] [tiers=1,2]

The body dumps (body<tier>_v.txt: x y z, colour, light of every point; body<tier>_f.txt: triangles) are written from the
game's own code (HordeBossRules.Look and CreatureBuilder.Build), at rest. The parts come from horde_boss_parts.py.
  sheets   horde_boss_<n>_<name>.png: front and side, by day and by night, beside a 1.8 m man and three swarmers
  outline  horde_bosses_outline_20m.png: the five as plain shapes, at the size they have on a 1080 line screen from 20 m
  strips   horde_boss_<n>_<name>_move.png: the signature move as three stills (sign, hit, end)
The colours stand in for the game's materials, and the ground shapes for the signs BattleFx draws: the game itself was not run.
"""
import sys, os, math
import numpy as np
sys.dont_write_bytecode = True
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import bpy
from mathutils import Vector
import horde_boss_parts as hp
from horde_boss_parts import A, U, PI

FAM = {1: 'ember', 2: 'storm', 3: 'void', 4: 'glass', 5: 'void'}
CRYSTAL = {'ember': ((.34, .03, .02), (1.0, .16, .02), 1.6, .25), 'storm': ((.10, .62, .62), (.03, .50, .52), .9, .2), 'void': ((.05, .02, .10), (.30, .05, .85), .28, .18), 'glass': ((.40, .62, .78), (.12, .30, .42), .5, .06)}
LAMP = {'ember': (1.0, .26, .03), 'storm': (.04, .85, .80), 'void': (.55, .10, 1.0), 'glass': (.30, .72, 1.0)}
MOVES = {
    1: ('Glean, then Kiln Belch', 'sign 1.3 s + 0.85 s: it drags four swarmers into the kiln', 'hit: the belch rolls out as a wave. answer: Slip', 'end: 2.2 s rest, the swarm presses in'),
    2: ('Live Wire', 'sign 0.9 s: five lit swarmers, a circle under each', 'hit: they burst. answer: Guard (or kill them first)', 'end: 2 s rest, the swarm presses in'),
    3: ('Inhale, then Hollow Breath', 'sign 1.4 s + 0.85 s: it swallows six swarmers', 'hit: the ray. answer: Catch', 'end: 2.4 s rest, the swarm presses in'),
    4: ('Mirror Court', 'sign 1 s + 0.8 s: six swarmers stand as her ward', 'hit: her lance. answer: Catch', 'end: three of the court broken, the ward is gone'),
    5: ('Pour', 'sign 0.9 s: it pours eight swarmers in a ring', 'hit: the ring closes. answer: Slip', 'end: 2.2 s rest, the swarm presses in'),
}
sc = bpy.context.scene


def clear():
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
    for m in list(bpy.data.meshes): bpy.data.meshes.remove(m)


def mat(name, base, emit=None, strength=0., rough=.6, attr=False):
    m = bpy.data.materials.get(name)
    if m: return m
    m = bpy.data.materials.new(name); m.use_nodes = True; b = m.node_tree.nodes['Principled BSDF']
    b.inputs['Base Color'].default_value = (*base, 1); b.inputs['Roughness'].default_value = rough
    if attr:
        for key, sock, k in (('Col', 'Base Color', 1.), ('Em', 'Emission Color', 1.)):
            n = m.node_tree.nodes.new('ShaderNodeAttribute'); n.attribute_name = key; m.node_tree.links.new(n.outputs['Color'], b.inputs[sock])
        b.inputs['Emission Strength'].default_value = 1.6
    elif emit:
        b.inputs['Emission Color'].default_value = (*emit, 1); b.inputs['Emission Strength'].default_value = strength
    return m


def flat(name, c):
    m = bpy.data.materials.get(name)
    if m: return m
    m = bpy.data.materials.new(name); m.use_nodes = True; t = m.node_tree; t.nodes.clear(); e = t.nodes.new('ShaderNodeEmission'); o = t.nodes.new('ShaderNodeOutputMaterial')
    e.inputs['Color'].default_value = (*c, 1); t.links.new(e.outputs[0], o.inputs[0]); return m


def mesh(name, V, T, m, smooth=False, at=(0, 0, 0), cols=None):
    me = bpy.data.meshes.new(name); me.from_pydata(np.asarray(V, float).tolist(), [], np.asarray(T, int).tolist()); me.update()
    if cols is not None:
        loops = np.zeros(len(me.loops), int); me.loops.foreach_get('vertex_index', loops)
        for key, c in cols.items():
            a = me.color_attributes.new(key, 'FLOAT_COLOR', 'CORNER'); d = np.ones((len(loops), 4), np.float32); d[:, :3] = c[loops]; a.data.foreach_set('color', d.ravel())
    if smooth:
        me.polygons.foreach_set('use_smooth', np.ones(len(me.polygons), bool))
    me.materials.append(m); o = bpy.data.objects.new(name, me); o.location = at; sc.collection.objects.link(o); return o


def solid(g_fn, m, at=(0, 0, 0), smooth=False):
    """one loose piece made with the part builder's own helpers"""
    k = hp.kitlib.Kit(3, 0); g = hp.Grow(k, (0, 0, 0)); g_fn(g); V, T, rnd, sm, sl, uv, pc = k.arrays(); return mesh('piece', V, T, m, smooth, at)


def boss(tier, folder, at=(0, 0, 0), black=None, family=None):
    """the body and its three parts, standing at a point of the builder's space, looking along +y"""
    fam = family or FAM[tier]; v = np.loadtxt(os.path.join(folder, 'body%d_v.txt' % tier)); f = np.loadtxt(os.path.join(folder, 'body%d_f.txt' % tier), dtype=int)
    V = v[:, [0, 2, 1]]; out = []
    out.append(mesh('body', V, f[:, ::-1], black or mat('body', (.1, .1, .1), attr=True, rough=.55), True, at, None if black else {'Col': v[:, 3:6], 'Em': v[:, 6:9]}))
    cb, ce, cs, cr = CRYSTAL[fam]
    mats = {'rock': mat('rock', (.035, .032, .036), rough=.8), 'crystal': mat('crystal ' + fam, cb, ce, cs, cr), 'lamp': mat('lamp ' + fam, LAMP[fam], LAMP[fam], 2.6, .3)}
    for name, (t, bone, fn) in hp.PARTS.items():
        if t != tier: continue
        Vp, Tp, sl, slots = hp.raw(name); o = A(*hp.BONES[tier][bone])
        for i, s in enumerate(slots):
            if (sl == i).any(): out.append(mesh(name + ' ' + s, Vp + o, Tp[sl == i], black or mats[s], s == 'rock', at))
    return out


def man(at, black=None, facing=1.):
    m = black or mat('man', (.42, .40, .38), rough=.8); at = np.asarray(at, float)

    def f(g):
        g.blob('rock', A(0, 1.66, 0), (.105, .125, .115), 2, 0.)                                   # head
        g.blob('rock', A(0, 1.22, 0), (.21, .31, .13), 2, 0.); g.blob('rock', A(0, .92, 0), (.17, .16, .12), 1, 0.)   # chest, hips
        for s in (-1, 1):
            g.limb('rock', [A(s * .10, .90, 0), A(s * .11, .48, .02), A(s * .11, .06, 0)], (.085, .065, .05), 6)        # leg
            g.limb('rock', [A(s * .24, 1.44, 0), A(s * .29, 1.12, .0), A(s * .30, .84, .05)], (.055, .045, .04), 6)     # arm
            g.blob('rock', A(s * .11, .04, .06 * facing), (.055, .04, .12), 1, 0.)
    return solid(f, m, at, True)


def swarmer(at, fam, black=None, lit=False, yaw=0., size=1.):
    """a stand-in for one swarmer: a low dark body with the crystal of its family on its back"""
    at = np.asarray(at, float); cb, ce, cs, cr = CRYSTAL[fam]; c, s_ = math.cos(yaw), math.sin(yaw)

    def R(x, y, z): return A((x * c + z * s_) * size, y * size, (-x * s_ + z * c) * size)

    def body(g):
        g.blob('rock', R(0, .34, 0), (.22 * size, .2 * size, .40 * size) if abs(c) > .7 else (.40 * size, .2 * size, .22 * size), 1, .12); g.blob('rock', R(0, .42, .40), (.15 * size, .14 * size, .15 * size), 1, .1)
        for x in (-1, 1):
            for z in (-.25, .25): g.limb('rock', [R(x * .14, .30, z), R(x * .30, .22, z), R(x * .30, 0, z + .04)], (.06 * size, .05 * size, .035 * size), 4)

    def back(g):
        for i, (z, l) in enumerate(((.12, .40), (-.08, .50), (-.28, .34))): g.shard('crystal', R(0, .46, z), R(.15 * (i - 1), 1., -.4), l * size, .08 * size, 5, .45, .7)
    out = [solid(body, black or mat('swarm body', (.05, .045, .05), rough=.7), at, True)]
    out.append(solid(back, black or (mat('lamp ' + fam, LAMP[fam], LAMP[fam], 2.6, .3) if lit else mat('crystal ' + fam, cb, ce, cs, cr)), at))
    return out


def ground(size=60., c=(.30, .27, .24)):
    V = [(-size, -size, 0), (size, -size, 0), (size, size, 0), (-size, size, 0)]; return mesh('ground', V, [(0, 1, 2), (0, 2, 3)], mat('ground %.2f' % c[0], c, rough=.95))


def light(day):
    for o in [o for o in bpy.data.objects if o.type == 'LIGHT']: bpy.data.objects.remove(o)
    if sc.world is None: sc.world = bpy.data.worlds.new('w')
    sc.world.use_nodes = True; bg = sc.world.node_tree.nodes['Background']
    bg.inputs[0].default_value = (.50, .66, .92, 1) if day else (.012, .016, .04, 1); bg.inputs[1].default_value = 1.0 if day else 1.0
    L = bpy.data.lights.new('sun', 'SUN'); L.energy = 4.2 if day else .22; L.color = (1, .95, .86) if day else (.55, .65, 1.); L.angle = .03
    o = bpy.data.objects.new('sun', L); o.rotation_euler = (math.radians(52), 0, math.radians(-140 if day else 150)); sc.collection.objects.link(o)


def camera(eye, look, lens=50., ortho=None):
    cam = sc.camera
    if cam is None: cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam
    elif cam.name not in sc.collection.objects: sc.collection.objects.link(cam)
    cam.location = Vector(eye); d = Vector(look) - Vector(eye); cam.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler(); cam.data.clip_end = 400
    if ortho: cam.data.type = 'ORTHO'; cam.data.ortho_scale = ortho
    else: cam.data.type = 'PERSP'; cam.data.lens = lens
    return cam


def render(path, w, h, engine='BLENDER_EEVEE'):
    sc.render.engine = engine; sc.render.resolution_x = w; sc.render.resolution_y = h; sc.render.resolution_percentage = 100; sc.render.filepath = path
    sc.render.image_settings.file_format = 'PNG'; sc.view_settings.view_transform = 'Standard'
    try: sc.eevee.taa_render_samples = 24
    except Exception: pass
    bpy.ops.render.render(write_still=True)


def pixels(path):
    im = bpy.data.images.load(path); w, h = im.size; a = np.empty(w * h * 4, np.float32); im.pixels.foreach_get(a); bpy.data.images.remove(im); return a.reshape(h, w, 4)


def save(path, a):
    h, w = a.shape[:2]; im = bpy.data.images.new('out', w, h, alpha=False); im.pixels.foreach_set(np.ascontiguousarray(a, np.float32).ravel()); im.filepath_raw = path; im.file_format = 'PNG'; im.save(); bpy.data.images.remove(im)


def label(text, cam, x, y, size=.022, c=(1, 1, 1)):
    """words fixed to the picture: x, y from the middle of the frame (half the width is 1), in front of the camera"""
    cu = bpy.data.curves.new('t', 'FONT'); cu.body = text; cu.size = size; o = bpy.data.objects.new('t', cu); sc.collection.objects.link(o); o.parent = cam
    half = 18. / cam.data.lens; o.location = (x * half, y * half, -1.); cu.size = size * half / .36; cu.materials.append(flat('words %.1f' % c[0], c)); return o


def cast(tier, folder, black=None):
    """the boss, the man on its right hand and three swarmers on its left, as the brief asks"""
    v = np.loadtxt(os.path.join(folder, 'body%d_v.txt' % tier)); half = max(abs(v[:, 0]).max() * .55, 1.6); boss(tier, folder, black=black)
    front = v[:, 2].max(); man(A(-half - 1.2, 0, front + .9), black)
    for i in range(3): swarmer(A(half + .7 + .95 * i, 0, front + 1.6 + .75 * i), FAM[tier], black, yaw=.4 * i)
    return half, front, v[:, 2].min()


def sheets(tiers, folder, out):
    for tier in tiers:
        clear(); ground(); half, front, rear = cast(tier, folder); tiles = []; top = {1: 4.9, 2: 5.6, 3: 5.2, 4: 5.6, 5: 7.2}[tier]; wide = max(2 * half + 7.4, 9.); long = front + 5.6 - rear
        for day in (True, False):
            light(day); bpy.data.materials['ground 0.30'].node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (.30, .27, .24, 1) if day else (.10, .10, .12, 1)
            for name in ('front', 'side'):
                span = max(wide if name == 'front' else long, top * 1.65) * 1.08; dist = span * 50. / 36.; mid = (front + 5.6 + rear) / 2
                eye = A(1.2, 2.4, front + dist) if name == 'front' else A(-dist - half, 2.4, mid); camera(eye, A(0, top * .47, 0) if name == 'front' else A(0, top * .47, mid), 50.); p = os.path.join(out, '_tmp_%d_%s_%d.png' % (tier, name, day)); render(p, 1100, 700); tiles.append(pixels(p)); os.remove(p)
        save(os.path.join(out, 'horde_boss_%d_%s.png' % (tier, hp.NAMES[tier])), np.concatenate([np.concatenate(tiles[2:], 1), np.concatenate(tiles[:2], 1)], 0))
        print('SHEET', tier, flush=True)


def outline(tiers, folder, out):
    rows = []
    for view, eye in (('front', (0, 1, 0)), ('side', (-1, 0, 0))):
        tiles = []
        for tier in tiers:
            clear(); light(True); black = flat('black', (0, 0, 0)); hh, hf, hr = cast(tier, folder, black); sc.world.use_nodes = True; sc.world.node_tree.nodes['Background'].inputs[0].default_value = (.62, .72, .86, 1); sc.world.node_tree.nodes['Background'].inputs[1].default_value = 1.
            for o in [o for o in bpy.data.objects if o.type == 'LIGHT']: bpy.data.objects.remove(o)
            w, h = ((11.6, 7.6) if view == 'front' else (17., 7.6)); px = 47; mid = (0, (hf + 5.6 + hr) / 2, h / 2 - .2) if view == 'side' else (0, 0, h / 2 - .2); camera(Vector(eye) * 60 + Vector(mid), mid, ortho=w)
            p = os.path.join(out, '_tmp_o.png'); render(p, int(w * px), int(h * px)); tiles.append(pixels(p)); os.remove(p)
        rows.append(np.concatenate(tiles, 1))
    w = max(r.shape[1] for r in rows); rows = [np.concatenate([r, np.broadcast_to(r[:1, :1], (r.shape[0], w - r.shape[1], 4))], 1) if r.shape[1] < w else r for r in rows]
    save(os.path.join(out, 'horde_bosses_outline_20m.png'), np.concatenate(rows[::-1], 0)); print('OUTLINE', flush=True)


# ---------------------------------------------------------------------- the signs on the ground (stand-ins for BattleFx)

def ring(c, r0, r1, col, n=48, a0=0., a1=2 * PI, y=.04, power=4.):
    an = np.linspace(a0, a1, n + 1); V = [A(c[0] + math.sin(a) * r, y, c[2] + math.cos(a) * r) for a in an for r in (r0, r1)]
    T = [(2 * i, 2 * i + 1, 2 * i + 3) for i in range(n)] + [(2 * i, 2 * i + 3, 2 * i + 2) for i in range(n)]
    V, T = np.array(V), np.array(T); nz = np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]])[:, 2]; T[nz < 0] = T[nz < 0][:, ::-1]
    return mesh('ring', V, T, mat('sign %s %.1f' % (str(col), power), col, col, power, .5))


def lane(a, b, half, col, power=4., y=.04):
    a = np.array(a, float); b = np.array(b, float); d = U(b - a); s = np.array([d[2], 0, -d[0]]) * half
    V = np.array([A(*(a - s + (0, y, 0))), A(*(a + s + (0, y, 0))), A(*(b + s + (0, y, 0))), A(*(b - s + (0, y, 0)))]); T = np.array([(0, 1, 2), (0, 2, 3)])
    nz = np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]])[:, 2]; T[nz < 0] = T[nz < 0][:, ::-1]
    return mesh('lane', V, T, mat('sign %s %.1f' % (str(col), power), col, col, power, .5))


def beam(a, b, r, col, power=9.):
    def f(g): g.limb('rock', [A(*a), A(*((np.array(a) + np.array(b)) / 2)), A(*b)], r, 8)
    return solid(f, mat('beam %s %.1f' % (str(col), power), col, col, power, .4), smooth=True)


def strips(tiers, folder, out):
    for tier in tiers:
        fam = FAM[tier]; col = LAMP[fam]; tiles = []; pl = np.array([0, 0, 9.5]); v = np.loadtxt(os.path.join(folder, 'body%d_v.txt' % tier)); mouth = np.array([0, v[:, 1].max() * .62, v[:, 2].max() * .8])
        if tier == 1: mouth = np.array([0, 4.2, -.2])
        if tier == 5: mouth = np.array([0, 4.0, .5])
        rng = np.random.default_rng(tier); crowd = [np.array([math.sin(a) * r, 0, math.cos(a) * r + 2.]) for a, r in zip(rng.uniform(-2.2, 2.2, 12), rng.uniform(5.5, 10., 12))]
        for step in range(3):
            clear(); ground(); light(True); boss(tier, folder); man(A(*pl), facing=-1.); used = []
            if tier in (1, 3):
                n = 4 if tier == 1 else 6
                if step == 0:
                    for i in range(n):
                        t = .25 + .6 * i / n; g0 = crowd[i]; at = g0 + (mouth - g0) * t + np.array([0, 1.6 * math.sin(t * PI), 0]); swarmer(A(*at), fam, lit=True, yaw=i); beam(at + (0, .4, 0), mouth, .035, col, 5.)
                    ring((0, 0, 0), 0, 9. if tier == 1 else 1.7, col, a0=-.7 if tier == 1 else 0, a1=.7 if tier == 1 else 2 * PI, power=1.2) if tier == 1 else lane((0, 0, 3.), (0, 0, 22.), 1.0, col, 1.2)
                elif step == 1:
                    if tier == 1:
                        for r in (7.6, 8.4, 9.0): ring((0, 0, 0), r - .35, r, col, a0=-.75, a1=.75, power=9., y=.3 + (r - 7.6) * .5)
                        ring((0, 0, 0), 2.5, 7.6, col, a0=-.75, a1=.75, power=1.5)
                    else: beam(mouth, pl + (0, 1.2, 0), .42, col, 10.); lane((0, 0, 3.), (0, 0, 22.), 1.0, col, 2.5)
                used = list(range(n))
                rest = [c for i, c in enumerate(crowd) if i not in used]
                for i, c in enumerate(rest): at = c if step < 2 else pl + (c - pl) * .32; swarmer(A(*at), fam, yaw=i * 1.3)
            elif tier == 2:
                near = [pl + np.array([math.sin(a) * 2.6, 0, math.cos(a) * 2.6]) for a in np.linspace(0, 2 * PI, 6)[:5] + .4]
                for i, c in enumerate(near):
                    if step < 2: swarmer(A(*c), fam, lit=True, yaw=i)
                    if step == 0: ring(c, 2.45, 2.6, col, power=7.); ring(c, 0, 2.45, col, power=.8); beam(c + (0, .6, 0), np.array([0, 4.6, 2.2]), .025, col, 6.)
                    if step == 1: ring(c, 0, 2.6, col, power=7.); beam(c + (0, .2, 0), c + (0, 3.2, 0), .5, col, 10.)
                for i, c in enumerate(crowd[5:]): at = c if step < 2 else pl + (c - pl) * .32; swarmer(A(*at), fam, yaw=i * 1.3)
            elif tier == 4:
                court = [np.array([math.sin(a) * 4.5, 0, math.cos(a) * 4.5]) for a in np.linspace(0, 2 * PI, 7)[:6] + .5]
                for i, c in enumerate(court):
                    if step == 2 and i % 2 == 0: continue
                    swarmer(A(*c), fam, lit=True, yaw=i)
                    if step < 2: beam(c + (0, .7, 0), np.array([0, 2.6, .4]), .03, col, 5.)
                if step < 2: ring((0, 0, 0), 4.35, 4.6, col, power=5.)
                if step == 0: lane((0, 0, 4.), (0, 0, 24.), .45, col, 1.5)
                if step == 1: beam(np.array([0, 2.3, 4.2]), pl + (0, 1.2, 0), .16, col, 10.); lane((0, 0, 4.), (0, 0, 24.), .45, col, 3.)
                for i, c in enumerate(crowd[6:]): at = c + (0, 0, 2.) if step < 2 else pl + (c - pl) * .4; swarmer(A(*at), fam, yaw=i * 1.3)
            else:
                r = (7.5, 1.6, 0)[step]
                if step < 2:
                    for i, a in enumerate(np.linspace(0, 2 * PI, 9)[:8]): swarmer(A(*(pl + np.array([math.sin(a) * r, 0, math.cos(a) * r]))), fam, lit=True, yaw=a + PI)
                    ring(pl, r - .2, r + .2, col, power=7.); ring(pl, 0, 7.5, col, power=.7 if step == 0 else 1.6)
                    if step == 0:
                        for a in np.linspace(0, 2 * PI, 9)[:8:2]: beam(np.array([0, 4.0, .4]), pl + np.array([math.sin(a) * r, .5, math.cos(a) * r]), .03, col, 5.)
                for i, c in enumerate(crowd[8:]): at = c if step < 2 else pl + (c - pl) * .35; swarmer(A(*at), fam, yaw=i * 1.3)
                if step == 2:
                    for i, a in enumerate(np.linspace(0, 2 * PI, 9)[:8]): swarmer(A(*(pl + np.array([math.sin(a) * 4.5, 0, math.cos(a) * 4.5]))), fam, yaw=a)
                if step == 1: bpy.data.objects.remove([o for o in bpy.data.objects if o.name.startswith('piece')][0]); man(A(*(pl + np.array([6.2, 0, 3.4]))), facing=-1.)
            cam = camera(A(9.5, 8.5, 21.5), A(0, 1.6, 5.2), 30.)
            label(('%d. %s' % (tier, MOVES[tier][0])) if step == 0 else '', cam, -.92, .50, .030, (1, 1, 1)); label(MOVES[tier][1 + step], cam, -.92, -.56, .024, (1, 1, 1))
            p = os.path.join(out, '_tmp_s.png'); render(p, 900, 640); tiles.append(pixels(p)); os.remove(p)
        save(os.path.join(out, 'horde_boss_%d_%s_move.png' % (tier, hp.NAMES[tier])), np.concatenate(tiles, 1)); print('STRIP', tier, flush=True)


if __name__ == '__main__':
    args = sys.argv[sys.argv.index('--') + 1:]; folder, out = args[0], args[1]; os.makedirs(out, exist_ok=True); what = [a for a in args[2:] if '=' not in a] or ['sheets', 'outline', 'strips']
    tiers = [1, 2, 3, 4, 5]
    for a in args[2:]:
        if a.startswith('tiers='): tiers = [int(x) for x in a[6:].split(',')]
    clear()
    if 'sheets' in what: sheets(tiers, folder, out)
    if 'outline' in what: outline([1, 2, 3, 4, 5], folder, out)
    if 'strips' in what: strips(tiers, folder, out)
