"""Tops and middles for the city's towers and two more gables for rows of houses. Run inside Blender:
  blender -b --factory-startup -t 4 -P kit_towers.py -- <Resources/Look/Kit or -> [+sheet <folder for the pictures>]
Tops (frame of spire_top: x and y -.5 to .5, z 0 the landing, 1 the crown height): spire_top_step, spire_top_stump,
spire_top_terrace, spire_top_needle, spire_top_horns. Middles (frame of spire_bay, z 0 to 1 one storey): spire_mid_butt,
spire_mid_ring. Roofs (frame of out_roof): out_roof_step, out_roof_tall. All plain stone, no crystal corners: the crystals
come from the crown_ parts in the game (TowerLookRules.CrownCrystal). Only library shapes are used, which all look outward."""
import bpy, sys, os, math, numpy as np
from mathutils import Vector
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import kitlib
import kit_gothic as KG

Q = dict(amt=.0015, jit=0, rot=0)
PI = math.pi


def landing(k):
    k.block((-.5, -.5, -.036), (.5, .5, 0), r=.004, cell=.12, **Q); k.block((-.475, -.475, -.066), (.475, .475, -.036), r=.004, cell=.14, faces='xXyYz', **Q)


def pin(k, x, y, z0, h, w, keep=2):
    k.block((x - w, y - w, z0), (x + w, y + w, z0 + h * .42), r=.004, cell=.08, faces='xXyYZ', keep=keep, **Q)
    # kitlib leaves out any stone thinner than .015, and these parts are one unit tall: a thinner cap left the roof hanging in the air
    c = z0 + h * .42 + max(h * .05, .017)
    k.block((x - w * 1.18, y - w * 1.18, z0 + h * .42), (x + w * 1.18, y + w * 1.18, c), r=.004, cell=.1, keep=keep, **Q)
    k.lathe(x, y, [(w * 1.6, c), (w * 1.25, max(c + h * .06, z0 + h * .56)), (w * .6, z0 + h * .82), (.004, z0 + h)], 4, smooth=False, rot=PI / 4, amt=0, keep=keep)


def parapet(k, h=.06, merlons=7):
    for d in (-1, 1):
        for ax in (0, 1):
            def B(x0, x1, y0, y1, z0, z1, **kw): k.block(*(((x0, y0, z0), (x1, y1, z1)) if ax == 0 else ((y0, x0, z0), (y1, x1, z1))), **kw)
            lo, hi = min(d * .462, d * .496), max(d * .462, d * .496); B(-.496, .496, lo, hi, 0, h, r=.003, cell=.12, faces='xXyYZ', **Q)
            for i in range(merlons if k.lod < 2 else 0): x = (i + .5) / merlons * .92 - .46; B(x - .036, x + .036, lo, hi, h, h + .045, r=.003, cell=.2, chip=0, faces='xXyYZ', keep=1, **Q)


def top_step(k):
    """a stepped spire: four shrinking square stages with corner pinnacles and a short pyramid"""
    landing(k)
    for i, (hw, z0) in enumerate(((.42, 0), (.31, .34), (.21, .66), (.13, .96))):
        k.block((-hw, -hw, z0), (hw, hw, z0 + .30), r=.004, cell=.12, faces='xXyYZ', **Q)
        k.block((-hw - .022, -hw - .022, z0 + .30), (hw + .022, hw + .022, z0 + .345), r=.004, cell=.14, **Q)
        if i < 3:
            for a in (-1, 1):
                for b in (-1, 1): pin(k, a * (hw - .02), b * (hw - .02), z0 + .345, .27, .026, keep=1)
    k.lathe(0, 0, [(.18, 1.305), (.14, 1.37), (.05, 1.75), (.0, 1.9)], 4, smooth=False, rot=PI / 4, amt=0)


def top_stump(k):
    """a broken stump: what is left of the walls of a fallen storey, highest at one corner"""
    landing(k)
    hs = [.62, .74, .58, .40, .46, .30, .22, .16, .10, .14, .08, .12, .18, .12, .24, .20, .34, .30, .44, .52, .40, .56, .50, .66]; n = 0; lo, hi = .40, .5
    for side in range(4):
        for i in range(6):
            a = -.5 + i / 6; b = a + 1 / 6; h = hs[n]; n += 1
            box = (((a, -hi, 0), (b, -lo, h)), ((lo, a, 0), (hi, b, h)), ((-b, lo, 0), (-a, hi, h)), ((-hi, -b, 0), (-lo, -a, h)))[side]
            k.block(box[0], box[1], r=.006, cell=.15, amt=.004, chip=1, jit=.003, rot=.003)
    k.block((-.30, .12, 0), (-.16, .26, .36), r=.006, cell=.09, amt=.004, chip=1)
    for x, y, s in ((.2, .22, .06), (.05, -.28, .05), (-.22, -.15, .045), (.28, -.1, .04)): k.block((x - s, y - s, 0), (x + s, y + s, s * 1.2), r=.01, cell=.2, amt=.006, chip=1, keep=1)


def top_terrace(k):
    """a flat terrace with battlements, four tall pinnacles and a plinth for the crystal"""
    landing(k); parapet(k)
    for a in (-1, 1):
        for b in (-1, 1): pin(k, a * .44, b * .44, 0, 1.25, .052)
    k.block((-.10, -.10, 0), (.10, .10, .11), r=.004, cell=.1, faces='xXyYZ', **Q); k.block((-.125, -.125, .11), (.125, .125, .15), r=.004, cell=.1, **Q)


def top_needle(k):
    """a tall needle on a square drum with four small pinnacles"""
    landing(k)
    k.block((-.26, -.26, 0), (.26, .26, .26), r=.004, cell=.12, faces='xXyYZ', **Q); k.block((-.285, -.285, .26), (.285, .285, .30), r=.004, cell=.14, **Q)
    for a in (-1, 1):
        for b in (-1, 1): pin(k, a * .40, b * .40, 0, .55, .045)
    k.lathe(0, 0, [(.27, .30), (.20, .62), (.125, 1.25), (.062, 2.0), (.018, 2.68), (.0, 2.8)], 8, smooth=False, amt=0)
    k.lathe(0, 0, [(.20, .60), (.225, .625), (.20, .65)], 8, smooth=False, amt=0, keep=1); k.lathe(0, 0, [(.125, 1.23), (.15, 1.255), (.125, 1.28)], 8, smooth=False, amt=0, keep=1)


def top_horns(k):
    """twin horns that bend towards each other over the landing"""
    landing(k); parapet(k, .05, 5)
    for s in (-1, 1):
        k.block((s * .36 - .11, -.13, 0), (s * .36 + .11, .13, .20), r=.004, cell=.1, faces='xXyYZ', **Q)
        P = [(s * (.36 + .10 * math.sin(t * PI) - .30 * t * t), 0., .18 + 1.55 * t ** .85) for t in np.linspace(0, 1, 13)]
        for r, i0, i1 in ((.085, 0, 4), (.066, 3, 7), (.047, 6, 10), (.028, 9, 13)): k.tube(P[i0:i1], r, 8 if k.lod == 0 else 5)


def mid_butt(k):
    """four heavy corner buttresses for one storey, set back half way up"""
    for a in (-1, 1):
        for b in (-1, 1):
            X, Y = a * .44, b * .44
            k.block((X - .07, Y - .07, 0), (X + .07, Y + .07, .58), r=.005, cell=.10, **Q); k.block((X - .058, Y - .058, .58), (X + .058, Y + .058, 1.0), r=.005, cell=.10, faces='xXyYZ', **Q)
            k.lathe(X, Y, [(.099, .58), (.082, .66)], 4, smooth=False, rot=PI / 4, amt=0)


def mid_ring(k):
    """a balcony all round the foot of a storey, on corbels, with a low wall"""
    for d in (-1, 1):
        for ax in (0, 1):
            def B(x0, x1, y0, y1, z0, z1, **kw): k.block(*(((x0, y0, z0), (x1, y1, z1)) if ax == 0 else ((y0, x0, z0), (y1, x1, z1))), **kw)
            lo, hi = min(d * .5, d * .6), max(d * .5, d * .6); B(-.60, .60, lo, hi, -.035, 0, r=.004, cell=.12, **Q)
            lo, hi = min(d * .578, d * .6), max(d * .578, d * .6); B(-.60, .60, lo, hi, 0, .055, r=.003, cell=.12, faces='xXyYZ', **Q)
            lo, hi = min(d * .5, d * .57), max(d * .5, d * .57)
            for i in range(9): x = -.48 + i * .12; B(x - .018, x + .018, lo, hi, -.085, -.035, r=.003, cell=.2, chip=0, keep=1, **Q)


def mid_lift(k):
    """a closed lantern storey with corner piers and blind strips: cheap, it carries a top higher"""
    k.block((-.46, -.46, 0), (.46, .46, .93), r=.004, cell=.14, faces='xXyY', **Q)
    k.block((-.5, -.5, .93), (.5, .5, 1.0), r=.004, cell=.14, **Q); k.block((-.5, -.5, 0), (.5, .5, .05), r=.004, cell=.14, faces='xXyYZ', **Q)
    for a in (-1, 1):
        for b in (-1, 1): k.block((a * .44 - .06, b * .44 - .06, .05), (a * .44 + .06, b * .44 + .06, .93), r=.004, cell=.12, faces='xXyY', keep=1, **Q)
    for d in (-1, 1):
        for ax in (0, 1):
            def B(x0, x1, y0, y1, z0, z1, **kw): k.block(*(((x0, y0, z0), (x1, y1, z1)) if ax == 0 else ((y0, x0, z0), (y1, x1, z1))), **kw)
            lo, hi = min(d * .455, d * .485), max(d * .455, d * .485)
            for x in (-.2, 0., .2): B(x - .022, x + .022, lo, hi, .05, .80, r=.003, cell=.2, chip=0, faces='xXyY', keep=1, **Q)
            B(-.38, .38, lo, hi, .80, .86, r=.003, cell=.2, chip=0, keep=1, **Q)


PARTS = dict(spire_mid_lift=mid_lift, spire_top_step=top_step, spire_top_stump=top_stump, spire_top_terrace=top_terrace, spire_top_needle=top_needle, spire_top_horns=top_horns, spire_mid_butt=mid_butt, spire_mid_ring=mid_ring)


def roofs(out):
    import kit_outland as KO
    def roof_step(p):
        KO.roof(p); rise = KO.STEEP * 10; HS = KO.HS; L = KO.LEN
        for sx in (-1, 1):
            for j in range(5):
                top = rise * (j + 1) / 5 + .38; bot = rise * j / 5 - .1
                for side in (-1, 1): p.slab((sx * (L / 2 + .06), side * HS * (1 - (j + .5) / 5), (top + bot) / 2), (.6, HS / 5 + .04, top - bot), 'stone')
            p.slab((sx * (L / 2 + .06), 0, rise + .75), (.6, .8, .8), 'stone')
    def roof_tall(p):
        KO.roof(p, 6.2, 9)
        for sx in (-1, 1): p.slab((sx * (KO.LEN / 2 + .1), 0, 6.2 + .7), (.2, .2, 1.1), 'stone')
    KO.build('out_roof_step', roof_step, out, False); KO.build('out_roof_tall', roof_tall, out, False)


# ---- the same rules as Core/Look/TowerLookRules.cs, for the picture and as a check of the tests
M32 = 0xffffffff
def H(a, b):
    h = (((a & M32) * 2654435761) & M32) ^ (((b & M32) * 2246822519) & M32); h ^= h >> 15; h = h * 2246822519 & M32; h ^= h >> 13; h = h * 3266489917 & M32; h ^= h >> 16
    return h & 0x7fffffff
def roll(s, top, level, mid, lm): return dict(top=top, mid=mid, level=level, lm=lm, turn=(s >> 20) & 3, lift=1 / 3 if lm else level * .25 / 4)
def plan(x, z, h, q):
    n = len(x); look = [None] * n; gap = [min(math.hypot(x[i] - x[j], z[i] - z[j]) for j in range(n) if j != i) for i in range(n)]
    near = lambda i, j: math.hypot(x[i] - x[j], z[i] - z[j]) <= 1.6 * max(gap[i], gap[j]) + 1e-6
    for i in range(n):
        if q[i] >= 0 and not any(j != i and q[j] == q[i] and (h[j] > h[i] or (h[j] == h[i] and j < i)) for j in range(n)): s = H(round(x[i]), round(z[i])); look[i] = roll(s, 0, 5, (s >> 16) % 4, True)
    def free(i, start, count, key):
        best, far = start, -1
        for t in range(count):
            k = (start + t) % count; d = [math.hypot(x[i] - x[j], z[i] - z[j]) for j in range(n) if j != i and look[j] and look[j][key] == k and near(i, j)]
            if not d: return k
            if min(d) > far: far = min(d); best = k
        return best
    for i in range(n):
        if look[i]: continue
        s = H(round(x[i]), round(z[i])); t = free(i, s % 6, 6, 'top'); l = free(i, (s >> 8) % 5, 5, 'level'); m = free(i, (s >> 16) % 4, 4, 'mid'); look[i] = roll(s, t, l, m, False)
    return look, near
def storeys(w, d, height, lift):
    m = min(w, d); crown = min(max(m * .62, 7.), 15.); n = max(1, round((height - .5) / (m * 1.08))); st = (height - crown * .066) / n; up = max(0, lift) * height
    extra = 0 if up < .45 * st else min(max(round(up / (st * .8)), 1), 4); return n, st, crown, extra, (up / extra if extra else 0.), (1. if extra else 1 + min(.5, up / crown))


TOPS = ['spire_top', 'spire_top_step', 'spire_top_stump', 'spire_top_terrace', 'spire_top_needle', 'spire_top_horns']
CRY = {'spire_top': (.26, 1.), 'spire_top_stump': (-.25, 2.), 'spire_top_terrace': (.16, 1.2), 'spire_top_horns': (.55, 1.)}


def sheet(folder):
    import kit_landmarks as KL, kit_crowns as KC
    X = [c * 70. - 300 for r in range(2) for c in range(10)]; Z = [120. + r * 105 for r in range(2) for c in range(10)]; Hh = [88.] * 20; Hh[3] = 96.; Hh[17] = 99.; Qq = [0 if c < 5 else 1 for r in range(2) for c in range(10)]
    look, near = plan(X, Z, Hh, Qq)
    for i in range(20):
        for j in range(i + 1, 20):
            if near(i, j) and not (look[i]['lm'] and look[j]['lm']): assert look[i]['top'] != look[j]['top'] and look[i]['level'] != look[j]['level'], (i, j)
    assert len({l['top'] for l in look}) >= 4 and look[3]['lm'] and look[17]['lm'] and sum(l['lm'] for l in look) == 2
    print('PLAN', [(l['top'], l['mid'], l['level'], l['turn']) for l in look], flush=True)
    raw = {}
    def arrays(name):
        if name not in raw:
            fn = PARTS.get(name) or getattr(KG, name); k = kitlib.Kit(37, 1); fn(k); a = k.arrays(); raw[name] = (a[0], a[1], a[4], list(k.slots))
        return raw[name]
    def crystal(name):
        if name not in raw:
            b = KC.B(0, sum(map(ord, name))); b.slots = ['crystal', 'stone']; KC.MAKE[name](b); V, T, C, sm, sl, U = b.arrays(); V = V.copy(); V[:, 2] -= V[:, 2].min(); V /= V[:, 2].max(); raw[name] = (V, T, sl, list(b.slots))
        return raw[name]
    for old in (True, False):
        for mode in ('day', 'night'):
            sc, cam = KL.scene(mode, (.50, .66, .88) if mode == 'day' else (.020, .024, .060)); KL.ground((.10, .14, .06) if mode == 'day' else (.03, .035, .04))
            mats = {}; meshes = {}; tris = [0]
            def mat(key, col, glow=0.):
                if key in mats: return mats[key]
                m = bpy.data.materials.new(key); m.use_nodes = True; b = m.node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value = (*col, 1); b.inputs['Roughness'].default_value = .85 if not glow else .25
                if glow: b.inputs['Emission Color'].default_value = (*col, 1); b.inputs['Emission Strength'].default_value = glow
                mats[key] = m; return m
            stone = mat('stone', (.36, .32, .27)); fam = [mat('ember', (1., .30, .04), 2.5 if mode == 'day' else 5.), mat('storm', (.06, .80, .72), 2.5 if mode == 'day' else 5.)]
            def put(name, at, scale, turn=0., cm=None, tilt=None):
                key = name + (cm.name if cm else '')
                if key not in meshes:
                    V, T, sl, slots = crystal(name) if name.startswith('crown_') else arrays(name); me = bpy.data.meshes.new(key); me.from_pydata(V.tolist(), [], T.tolist())
                    for s in slots: me.materials.append(cm if (cm and s == 'crystal') else stone)
                    me.polygons.foreach_set('material_index', [int(v) for v in sl]); me.update(); meshes[key] = me
                o = bpy.data.objects.new(key, meshes[key]); o.location = at; o.scale = scale; o.rotation_euler = (tilt[0], tilt[1], math.radians(turn)) if tilt else (0, 0, math.radians(turn)); sc.collection.objects.link(o); tris[0] += len(meshes[key].polygons)
            for i in range(20):
                l = look[i]; w = 18.; n, st, crown, extra, est, rise = storeys(w, w, Hh[i], 0. if old else l['lift']); turn = 0 if old else l['turn'] * 90; x, y = X[i], Z[i]; f = fam[Qq[i]]; cn = 'crown_ember' if Qq[i] == 0 else 'crown_storm'
                for s in range(n): put('spire_base' if s == 0 else 'spire_bay', (x, y, s * st), (w, w, st), turn)
                k = KW if (extra and not old) else 1.
                for s in range(extra): put('spire_mid_lift', (x, y, Hh[i] + s * est), (w * k, w * k, est), turn)
                top = 'spire_top' if old else TOPS[l['top']]; foot = Hh[i] + extra * est; ch = crown * rise * (1.35 if (l['lm'] and not old) else 1.)
                put(top, (x, y, foot), (w * k, w * k, ch), turn)
                if top in CRY: tall = min(max(min(ch * .6, w * k * .72), 2.5), 9.) * CRY[top][1]; put(cn, (x, y, foot + CRY[top][0] * ch), (tall, tall, tall), 40. * i, f)
                if old: continue
                mid = max(1, min(n // 2, n - 1))
                if l['mid'] == 1:
                    for s in range(mid + 1): put('spire_mid_butt', (x, y, s * st), (w, w, st), turn)
                elif l['mid'] == 2: put('spire_mid_ring', (x, y, mid * st), (w, w, st), turn)
                elif l['mid'] == 3:
                    # stand-ins for the game's own leaning crystals (part family solo), on the face that looks to the camera
                    for q in range(4): ln = st * (.75 + .2 * (q & 1)); th = w * (.10 + .02 * q) * 1.3; put(cn, (x + (q - 1.5) * .16 * w, y - w * .40, min((mid + .15 + q * .42) * st, (n - .6) * st)), (th, th, ln), 0., f, (math.radians(30), math.radians(8 * (q - 1.5))))
            print('TRIS', 'old' if old else 'new', tris[0], flush=True)
            wd = bpy.data.worlds.new('sky'); wd.use_nodes = True; bg = wd.node_tree.nodes['Background']; bg.inputs[0].default_value = ((.50, .66, .88, 1) if mode == 'day' else (.020, .024, .060, 1)); bg.inputs[1].default_value = .55 if mode == 'day' else 1.6; sc.world = wd
            for o in list(sc.objects):
                if o.type == 'LIGHT': bpy.data.objects.remove(o)
            sun = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN')); sun.data.energy = 2.4 if mode == 'day' else .12; sun.data.color = (1., .95, .86) if mode == 'day' else (.6, .7, 1.); sun.rotation_euler = (math.radians(52), 0, math.radians(-38)); sc.collection.objects.link(sun)
            sc.view_settings.view_transform = 'Standard'; sc.view_settings.exposure = 0; sc.view_settings.gamma = 1
            sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = 20; sc.cycles.use_denoising = True; sc.render.resolution_x, sc.render.resolution_y = 960, 430; sc.render.resolution_percentage = 100
            cam = bpy.data.objects.new('eye', bpy.data.cameras.new('eye')); sc.collection.objects.link(cam); cam.rotation_mode = 'QUATERNION'; cam.data.type = 'PERSP'; cam.data.sensor_fit = 'HORIZONTAL'; cam.data.clip_end = 5000
            for view, eye, to, ang in (('air', (15., -250., 150.), (15., 170., 52.), 80), ('street', (-352., 78., 1.8), (-60., 160., 58.), 84)):
                if mode == 'night' and view == 'street': continue
                cam.location = eye; cam.rotation_quaternion = (Vector(to) - Vector(eye)).to_track_quat('-Z', 'Y'); cam.data.angle = math.radians(ang); sc.camera = cam; sc.render.filepath = os.path.join(folder, '%s_%s_%s.png' % ('old' if old else 'new', mode, view)); bpy.ops.render.render(write_still=True, scene=sc.name); print('SHOT', sc.render.filepath, flush=True)


KW = .74
if __name__ == '__main__':
    a = sys.argv[sys.argv.index('--') + 1:]; out = a[0]
    if out != '-':
        for name, fn in PARTS.items(): kitlib.make(name, fn, out, sum(map(ord, name)) % 97, ao=.12, ground=False)
        roofs(out)
    if '+sheet' in a: f = a[a.index('+sheet') + 1]; os.makedirs(f, exist_ok=True); sheet(f)
