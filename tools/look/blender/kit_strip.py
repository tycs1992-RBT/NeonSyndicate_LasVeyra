"""The parts of the Strip field (the lit way from the road to the Emberbloom) and its proof pictures. Run inside Blender:
  blender -b --factory-startup -t 4 -P kit_strip.py -- <Resources/Look/Kit or -> [+sheet <plan.csv> <picture.jpg>]
Parts, all in metres, x across, y along (Unity z), z up, slots crystal and stone:
  strip_way         a slab of inlaid stone, 4 x 5 m, with a crystal seam and a crystal diamond set into it
  strip_lamp        a stone post with a crystal on it, 3.4 m
  strip_arch        a low pointed arch over the way with a hanging crystal, 4.6 m
  strip_ruin_arch, strip_ruin_wall, strip_ruin_stair     places to stop
  strip_ember_s, _m, _l   Ember growths (rough plates and cinder), 0.9, 3.4 and 11 m
  strip_glass_s, _m, _l   Glass growths (thin clear blades and fans), the same sizes
The sizes and solid shapes are mirrored in StripFieldPlan.cs (Heights, Rooms, Solids): change both together.
Crystal corners: A 0.75 at the root to 1 at the tip. Every face looks outward (checked below by script)."""
import bpy, sys, os, math, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import kitlib
import kit_landmarks as KL
from kit_landmarks import B, unit, block, grow, arch_ruin

HEIGHT = {'strip_way': .06, 'strip_lamp': 3.4, 'strip_arch': 4.6, 'strip_ruin_arch': 6.5, 'strip_ruin_wall': 3.0, 'strip_ruin_stair': 2.4,
          'strip_ember_s': .9, 'strip_ember_m': 3.4, 'strip_ember_l': 11., 'strip_glass_s': .9, 'strip_glass_m': 3.4, 'strip_glass_l': 11.}
UP = np.array([0, 0, 1.])


def flat(b, x0, y0, x1, y1, z, slot, a=1., rnd=None):
    """a flat face that looks up"""
    b.facet([(x0, y0, z), (x1, y0, z), (x1, y1, z), (x0, y1, z)], a, b.g.random() if rnd is None else rnd, np.array([(x0 + x1) / 2, (y0 + y1) / 2, z - 1.]), slot, bevel=False)

def way(b):
    # flags of stone left and right of the seam, each its own tone
    for sx in (-1, 1):
        for k in range(3 if b.lod == 0 else 1):
            n = 3 if b.lod == 0 else 1; y0 = -2.5 + 5. * k / n; y1 = -2.5 + 5. * (k + 1) / n
            flat(b, sx * .17 if sx > 0 else -1.78, y0, 1.78 if sx > 0 else -.17, y1, .06, 'stone')
        block(b, (sx * 1.89, 0, .05), (.11, 2.5, .07), 0., slot='stone')     # kerb
    # the seam of crystal down the middle and a diamond set into it
    flat(b, -.17, -2.5, .17, 2.5, .064, 'crystal', a=.9)
    d = .78; P = [(-d, 0, .07), (0, -d * 1.5, .07), (d, 0, .07), (0, d * 1.5, .07)]
    b.facet(P, [.95, .95, .95, .95], b.g.random(), np.array([0, 0, -1.]), 'crystal', bevel=False)

def lamp(b):
    block(b, (0, 0, .2), (.30, .30, .22), 0., slot='stone'); block(b, (0, 0, 1.5), (.16, .16, 1.12), .0, slot='stone'); block(b, (0, 0, 2.66), (.26, .26, .08), 0., slot='stone')
    grow(b, [0, 0, 2.70], [0, 0, 3.12], .19, .15, sides=6, a0=.5, a1=1., tl=1.9)
    grow(b, [.13, .05, 2.72], [.30, .10, 3.00], .08, .06, sides=5, a0=.5, a1=1., tl=2., keep=0)
    grow(b, [-.12, -.08, 2.72], [-.26, -.20, 2.94], .07, .05, sides=5, a0=.5, a1=1., tl=2., keep=0)

def arch(b):
    for sx in (-1, 1):
        block(b, (sx * 3., 0, 1.5), (.42, .42, 1.6), 0., slot='stone'); block(b, (sx * 3., 0, .18), (.55, .55, .2), 0., slot='stone')
        # a pointed arch: each side is a piece of a circle about a point beyond the middle
        cx = -sx * 1.1; R = 4.1
        for t in np.arange(6., 66., 12. if b.lod == 0 else 20.):
            q = math.radians(t); p = np.array([cx + sx * R * math.cos(q), 0, 3.0 + R * math.sin(q) * .46])
            block(b, p, (.47 if b.lod == 0 else .78, .36, .26), 0., (math.pi / 2 - q) * -sx * .62, slot='stone')
    block(b, (0, 0, 4.42), (.34, .40, .30), 0., slot='stone')
    grow(b, [0, 0, 4.15], [0, 0, 3.62], .17, .12, sides=6, a0=.5, a1=1., tl=2.2)
    grow(b, [0, 0, 4.7], [0, 0, 5.0], .13, .10, sides=5, a0=.5, a1=1., tl=2., keep=0)

def ruin_arch(b):
    arch_ruin(b, 0., 0., 0., span=2.6, h=4.2, w=1.2, upto=112., slot='stone', low=.6)
    for i in range(4): b.lump([-.6 + i * 1.1, 1.4 - .7 * i, .25], [.55, .45, .35], slot='stone', fine=False)
    grow(b, [1.2, -.9, -.2], [1.5, -1.1, 1.5], .22, .16, sides=6, a0=0., a1=1., tl=2., keep=0)

def ruin_wall(b):
    for i, (x, h) in enumerate(((-3., 2.6), (-1.5, 2.9), (0., 2.0), (1.1, 1.3))):
        block(b, (x, 0, h / 2 - .2), (.76 if i < 3 else .4, .4, h / 2 + .2), .0, slot='stone')
    block(b, (2.5, 0, .5), (1., .4, .7), 0., slot='stone'); block(b, (-3.3, .75, .9), (.35, .45, 1.1), 0., slot='stone')   # low piece, buttress
    block(b, (-1.5, 0, 2.96), (.9, .48, .1), 0., slot='stone')
    for i in range(5): b.lump([-.5 + i * .9, (-1.1, .9, -1.4, 1.2, -.8)[i], .22], [.5, .4, .3], slot='stone', fine=False)
    grow(b, [.6, -.7, -.2], [.8, -.9, 1.2], .2, .14, sides=6, a0=0., a1=1., tl=2., keep=0)

def ruin_stair(b):
    n = 7
    for i in range(n):
        h = .3 * (i + 1); block(b, (0, -2. + 3.6 * (i + .5) / n, h / 2 - .1), (1.2, 1.8 / n, h / 2 + .1), 0., slot='stone')
    block(b, (0, 2.6, .95), (1.2, 1., 1.15), 0., slot='stone')
    block(b, (-.9, 3.2, 2.75), (.22, .22, .65), 0., slot='stone'); block(b, (.9, 3.2, 2.4), (.22, .22, .3), .2, slot='stone')
    for i in range(3): b.lump([1.7, -1. + i * 1.3, .2], [.45, .4, .3], slot='stone', fine=False)

def ember(b, H):
    """rough plates of lava crystal leaning out of cinder rock, one stout one in the middle"""
    g = b.g; n = 3 if H < 2 else 6 if H < 5 else 9
    grow(b, [0, 0, -.1 * H], [.04 * H, .02 * H, H * .62], H * .15, H * .11, sides=6, wide=1.25, thin=.8, rot=g.uniform(0, 6.3), a0=0., a1=1., tl=2.2)
    for i in range(n):
        a = i * 2 * math.pi / n + g.uniform(-.3, .3); h = H * g.uniform(.38, .72); lean = g.uniform(.25, .6); t = (-math.sin(a), math.cos(a), 0)
        p = np.array([math.cos(a), math.sin(a), 0]) * H * g.uniform(.10, .19) + [0, 0, -.05 * H]; d = unit([math.cos(a) * lean, math.sin(a) * lean, 1.])
        grow(b, p, p + d * h * .72, h * .15, h * .11, sides=6, wide=1.45, thin=.50, rot=g.uniform(-.2, .2), a0=0., a1=.9, tip='broken' if i % 3 == 2 else 'point', tl=1.6, hint=t, keep=1 if i % 2 == 0 else 0)
    for i in range(2 if H < 2 else 4):
        a = g.uniform(0, 6.3); b.lump([math.cos(a) * H * .2, math.sin(a) * H * .2, H * .03], [H * .15, H * .13, H * .09], slot='stone', fine=False)

def glass(b, H):
    """thin clear blades in two fans that cross"""
    g = b.g
    for f in range(2):
        yaw = g.uniform(0, 3.14) + f * 1.3; X = np.array([math.cos(yaw), math.sin(yaw), 0]); Y = np.array([-X[1], X[0], 0]); n = max(2, (4 if H < 2 else 5 if H < 5 else 7) - f * 2); top = H * (1. if f == 0 else .62)
        for i in range(n):
            q = (i / (n - 1.) - .5) * 1.5 + g.uniform(-.08, .08); h = top * (1. - .55 * abs(q) ** 1.3) * g.uniform(.9, 1.); d = unit(X * math.sin(q) + UP * math.cos(q) + Y * g.uniform(-.08, .08))
            p = X * math.sin(q) * H * .07 + Y * (f - .5) * H * .08 + [0, 0, -.05 * H]; r = h * .085
            grow(b, p, p + d * (h - r * 2.6 * 1.26), r, r * .7, sides=4, wide=1.6, thin=.30, rot=math.pi / 4, a0=0., a1=1., tl=2.6, hint=Y, keep=1 if i % 2 == 0 and f == 0 else 0)
    for i in range(2 if H < 2 else 3):
        a = g.uniform(0, 6.3); b.lump([math.cos(a) * H * .14, math.sin(a) * H * .14, H * .02], [H * .13, H * .11, H * .07], slot='stone', fine=False)

MAKE = {'strip_way': way, 'strip_lamp': lamp, 'strip_arch': arch, 'strip_ruin_arch': ruin_arch, 'strip_ruin_wall': ruin_wall, 'strip_ruin_stair': ruin_stair}
for nm, fn in (('ember', ember), ('glass', glass)):
    for sz, H in (('s', .9), ('m', 3.4), ('l', 11.)): MAKE['strip_%s_%s' % (nm, sz)] = (lambda b, fn=fn, H=H: fn(b, H))


def build(name):
    H = max(HEIGHT[name], .5); res = []; wrong = 0
    for lod in (0, 1):
        b = B(lod, sum(map(ord, name))); b.slots = ['crystal', 'stone']; MAKE[name](b); V, T, C, sm, sl, U = b.arrays()
        e = np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]]); ok = np.linalg.norm(e, axis=1) > 1e-9; T, sm, sl = T[ok], sm[ok], sl[ok]
        N, fn = kitlib._corner(V, T, sm); Cc = C[T].copy()
        ao, _ = kitlib.bake(V, T, N, H * .35, 16 if lod == 0 else 10, True); Cc[..., 0] = .30 + .70 * ao
        if name == 'strip_way':   # every face of the slab must look up or sideways, never down
            e = np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]]); wrong += int((e[:, 2] < -1e-9).sum())
        res.append((V, T, N, Cc, sl, b.slots, U))
    V, T = res[0][0], res[0][1]; a = res[0][3][res[0][4] == 0][..., 3]
    print('STRIP', name, 'tris', len(T), '/', len(res[1][1]), 'crystal', int((res[0][4] == 0).sum()), 'lo', V.min(0).round(2), 'hi', V.max(0).round(2), 'alpha', (round(float(a.min()), 2), round(float(a.max()), 2)) if a.size else '-', 'bottom faces', wrong, flush=True)
    return res


# ---------------------------------------------------------------- pictures

LOOKS = {'ember': KL.LOOK['emberbloom'], 'glass': ((.14, .40, .82), (.02, .06, .20), (.30, .68, 1.0), (.62, .85, 1.), .40, .50)}
STONE = (.30, .285, .27)

def family(name): return 'glass' if 'glass' in name else 'ember'

def shaded(name, res, lod, mode, yaw):
    """the mesh of a part lit the way kit_landmarks lights a landmark (LookLandmark / LookCrystal maths per facet)"""
    H = max(HEIGHT[name], .5); V, T, N, C, sl, names, uv = res[lod]; key = '_tmp'
    KL.SPEC[key] = (H, 1., 1.); KL.LOOK[key] = LOOKS[family(name)]; KL.ROCK[key] = STONE; KL.CRUST = .01 if name == 'strip_way' else H * .16
    o = KL.mesh_of(key, [(V / H, T, N, C, sl, names, uv)] * 2, 0, mode, (0, 0, 0), yaw); me = o.data; bpy.data.objects.remove(o); KL.CRUST = 12.
    return me

def put(me, x, y, z=0., s=1.):
    o = bpy.data.objects.new(me.name, me); o.location = (x, y, z); o.scale = (s, s, s); bpy.context.scene.collection.objects.link(o); return o

def pool(x, y, r, glow, base, k):
    """the pool of family light on the ground at night (LookNight draws it in the game)"""
    n = 20; V = [(x, y, .02 + k * .0004)] + [(x + math.cos(i * 6.2832 / n) * r, y + math.sin(i * 6.2832 / n) * r, .02 + k * .0004) for i in range(n)]
    F = [(0, 1 + i, 1 + (i + 1) % n) for i in range(n)]; me = bpy.data.meshes.new('pool'); me.from_pydata(V, [], F)
    c0 = np.clip(np.array(base) + np.array(glow) * .42, 0, 1); col = []
    for f in F: col += [list(c0) + [1], list(base) + [1], list(base) + [1]]
    a = me.color_attributes.new('Col', 'FLOAT_COLOR', 'CORNER'); a.data.foreach_set('color', np.array(col, np.float32).ravel()); put(me, 0, 0)

def render(sc, cam, eye, to, size):
    KL.look_at(cam, eye, to); cam.data.type = 'PERSP'; cam.data.sensor_fit = 'VERTICAL'; cam.data.angle = math.radians(55)
    sc.render.resolution_x, sc.render.resolution_y = size; sc.render.resolution_percentage = 100; f = os.path.join(bpy.app.tempdir, 'strip_shot.png'); sc.render.filepath = f
    bpy.ops.render.render(write_still=True); im = bpy.data.images.load(f); px = np.array(im.pixels[:], np.float32).reshape(size[1], size[0], 4)[::-1, :, :3].copy(); bpy.data.images.remove(im); return px

def field(parts, plan, mode, lod_far=160., eye=(0, 0, 0)):
    """the planned field round the Emberbloom at the origin; pieces farther than lod_far from the eye use the far level"""
    cache = {}; night = mode == 'night'; base = (.030, .030, .050); k = 0
    for name, x, z, yaw, s, along, blk in plan:
        far = math.hypot(x - eye[0], z - eye[1]) > lod_far; q = int(round(yaw / 45.)) % 8; key = (name, q, far)
        if key not in cache: cache[key] = shaded(name, parts[name], 1 if far else 0, mode, -math.radians(q * 45.))
        put(cache[key], x, z, 0., s)
        if night and ('_m' in name or '_l' in name or name == 'strip_lamp'):
            k += 1; pool(x, z, (3. + HEIGHT[name] * s * 1.5), LOOKS[family(name)][2], base, k)

def sheet(parts, plan, out):
    size = (960, 540); lm = {n: KL.build(n) for n in ('emberbloom', 'stormcomb')}; shots = []
    road = np.array(plan[0][1:3]); d = unit(np.array([-road[0], -road[1], 0.]))[:2]; side = np.array([d[1], -d[0]])
    skies = {'day': (.50, .66, .88), 'night': (.020, .024, .060), 'dusk': (.26, .18, .30)}
    grounds = {'day': (.40, .37, .23), 'night': (.030, .030, .050), 'dusk': (.050, .045, .060)}
    views = [('day', 'day', tuple(road - d * 9 + side * 1.2) + (2.3,), (0, 0, 26.), tuple(road + d * 8 - side * 2.6)),
             ('night', 'night', tuple(road - d * 9 + side * 1.2) + (2.3,), (0, 0, 26.), tuple(road + d * 8 - side * 2.6)),
             ('dusk', 'night', tuple(road * 1.12 + side * 45) + (105.,), (road[0] * .3, road[1] * .3, 8.), None)]
    for sky, mode, eye, to, man in views:
        sc, cam = KL.scene(mode, skies[sky]); KL.ground(grounds[sky]); field(parts, plan, mode, 160., eye)
        o = KL.mesh_of('emberbloom', lm['emberbloom'], 0, mode, (0, 0, 0), 0., eye)
        if man: KL.hero(man)
        px = render(sc, cam, eye, to, size)
        if sky == 'dusk': px = np.clip(px * 1.25 + np.array([.03, .02, .04]), 0, 1)
        shots.append(px)
    # the dunes by day: the Stormcomb from 300 m with a man at 25 m, from 1 km, and both landmarks side by side at 800 m
    for dist, man in ((300., 25.), (1000., None)):
        sc, cam = KL.scene('day', (.66, .76, .90)); KL.ground((.62, .50, .34)); eye = (dist * .26, -dist * .966, 1.8)
        KL.mesh_of('stormcomb', lm['stormcomb'], 0 if dist < 420 else 1, 'day', (0, 0, 0), 0., eye)
        if man: KL.hero((eye[0] * (1 - man / dist), eye[1] * (1 - man / dist)))
        shots.append(render(sc, cam, eye, (0, 0, 40. if dist < 500 else 30.), size))
    sc, cam = KL.scene('day', (.66, .76, .90)); KL.ground((.55, .46, .32)); eye = (0, -800., 1.8)
    KL.mesh_of('emberbloom', lm['emberbloom'], 1, 'day', (-95., 0, 0), 0., eye); KL.mesh_of('stormcomb', lm['stormcomb'], 1, 'day', (95., 0, 0), 0., eye)
    shots.append(render(sc, cam, eye, (0, 0, 60.), size))
    img = np.concatenate([np.concatenate(shots[:3], 1), np.concatenate(shots[3:], 1)], 0)
    f = os.path.join(bpy.app.tempdir, 'strip_sheet.png'); KL.save(img, f); im = bpy.data.images.load(f); s2 = bpy.context.scene; s2.render.image_settings.file_format = 'JPEG'; s2.render.image_settings.quality = 90
    im.save_render(out, scene=s2); print('SHEET', out, flush=True)


if __name__ == '__main__':
    a = sys.argv[sys.argv.index('--') + 1:]; out = a[0]; parts = {}
    for n in MAKE:
        parts[n] = build(n)
        if out != '-':
            os.makedirs(out, exist_ok=True); p = os.path.join(out, n + '.bytes'); kitlib.write(p, parts[n]); print('KIT', n, 'kb', round(os.path.getsize(p) / 1024., 1), flush=True)
    if '+sheet' in a:
        i = a.index('+sheet'); plan = []
        for line in open(a[i + 1]):
            c = line.strip().split(',')
            if len(c) == 7: plan.append((c[0],) + tuple(float(v) for v in c[1:6]) + (int(c[6]),))
        os.makedirs(os.path.dirname(a[i + 2]), exist_ok=True); sheet(parts, plan, a[i + 2])
