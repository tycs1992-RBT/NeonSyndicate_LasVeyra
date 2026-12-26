"""Look Revamp, run 5: proof pictures of the twelve named pairs of gauntlets on the family gauntlet they sit on.

blender -b --factory-startup -t 4 -P hand_named_show.py -- <folder of family .bytes> <folder of named .bytes> <folder for pictures> [numbers]
Writes near_<i>.png (the right arm from 1 m, outside and behind) and far_<i>.png (both arms on a plain body from a camera
4 m behind him, true size for a 1080p picture, on bright stone). hand_named_sheet.py lays them out with their names.
The colours are the table of Core/Look/LookGloveNamed.cs (metal, first crystal, second crystal, dark body).
"""
import sys
sys.dont_write_bytecode = True
import bpy, os, math
import numpy as np
from mathutils import Vector, Matrix
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import hand_gloves_show as hs

FAMS = ('ember', 'storm', 'void', 'glass')
# metal, first crystal, second crystal (light), dark body
LOOK = (((.86, .60, .24), (1., .50, .10), (1., .86, .42), (.20, .07, .03)),
        ((.18, .24, .32), (.07, .20, .26), (.45, .95, 1.), (.03, .05, .07)),
        ((.085, .07, .11), (.10, .05, .20), (.66, .22, 1.), (.012, .01, .016)),
        ((.80, .88, .97), (.80, .89, .95), (.62, .88, 1.), (.20, .30, .42)),
        ((.32, .30, .28), (.50, .05, .02), (1., .32, .04), (.035, .03, .03)),
        ((.10, .42, .28), (.08, .66, .46), (.50, 1., .72), (.03, .10, .08)),
        ((.30, .08, .30), (.62, .30, .98), (.98, .40, .88), (.006, .004, .012)),
        ((.22, .38, .66), (.22, .62, 1.), (.78, .95, 1.), (.05, .09, .18)),
        ((.46, .22, .12), (.85, .16, .03), (1., .70, .15), (.07, .04, .03)),
        ((.66, .42, .16), (.10, .78, .62), (.60, .92, 1.), (.05, .05, .06)),
        ((.24, .48, .40), (.20, .12, .62), (.46, .34, 1.), (.02, .02, .05)),
        ((.74, .62, .82), (.38, .42, 1.), (.55, .95, 1.), (.05, .08, .40)))
# the same pivots as hand_named.py prints (LIVE lines), in the axes of the forearm bone
PIVOT = ((0.0696, -0.2278, 0), (0.0655, -0.2198, 0), (0.0953, -0.1340, 0), (0.0775, -0.2198, 0), (0.1246, -0.1810, 0), (0.0896, -0.1554, 0), (0.1009, -0.2223, 0), (0.0895, -0.2198, 0), (0.0898, -0.1729, 0), (0.1204, -0.1394, 0), (0.0755, -0.1647, 0), (0.0735, -0.2445, 0))


def named(kit, i, geo):
    c = dict(nm=LOOK[i][0], na=LOOK[i][1], nb=LOOK[i][2], nk=LOOK[i][3])
    for part, m in (('cuff', np.eye(4)), ('hand', hs.tr((0, -hs.L, 0))), ('live', hs.tr(PIVOT[i]))):
        p = os.path.join(kit, 'glove_named_%d_%s.bytes' % (i, part))
        if not os.path.exists(p): print('MISSING', p); continue
        V, T, ao, names, sl = hs.read(p); W = (np.c_[V, np.ones(len(V))] @ m.T)[:, :3]; lit = np.array([n in ('nb',) for n in names])[sl]
        col = np.repeat(np.array([c.get(n, (.5, .5, .5)) for n in names])[sl], 3, 0) * np.where(np.repeat(lit, 3)[:, None], 1., (.40 + .60 * ao[T].reshape(-1, 1) ** 1.2))
        geo.append((W, T, col))


def arm(fam_kit, kit, i):
    fam = FAMS[i % 4]; old = dict(hs.TINT); hs.TINT['steel'] = LOOK[i][0]; hs.TINT['rim'] = tuple(min(1, x * 1.5 + .04) for x in LOOK[i][0])
    hs.TINT[fam] = LOOK[i][1]
    if fam == 'glass': hs.TINT['ice'] = tuple(min(1, x * 1.15 + .05) for x in LOOK[i][1])
    hs.TINT['gap'] = hs.TINT[{'ember': 'hot', 'storm': 'spark', 'void': 'voidlit', 'glass': 'crack'}[fam]]
    geo = hs.scene(fam_kit, fam, 'palm', 0)
    for part, m in (('glove_%s_heart' % fam, hs.tr((0, -hs.L, 0)) @ hs.tr((.0262, -.042, 0))),):      # the forged heart crystal in its socket, full size
        p = os.path.join(fam_kit, part + '.bytes')
        if os.path.exists(p):
            V, T, ao, names, sl = hs.read(p); W = (np.c_[V, np.ones(len(V))] @ m.T)[:, :3]; geo.append((W, T, np.repeat(np.array([hs.TINT.get(n, (.5, .5, .5)) for n in names])[sl], 3, 0) * (.5 + .5 * ao[T].reshape(-1, 1))))
    hs.TINT.clear(); hs.TINT.update(old); named(kit, i, geo); return geo


def box(lo, hi, col):
    V, T = hs.box(lo, hi); return (V, T, np.tile(col, (len(T) * 3, 1)))


def shot(geo, path, eye, look, px, fov=None, ortho=None, world=(.50, .47, .43), up=(0, 1, 0), flat=False):
    s = bpy.context.scene
    for o in list(s.objects): bpy.data.objects.remove(o)
    s.render.engine = 'BLENDER_WORKBENCH'; sh = s.display.shading; sh.light = 'STUDIO'; sh.color_type = 'VERTEX'; sh.show_cavity = True; sh.cavity_type = 'BOTH'; sh.show_shadows = False
    if flat: sh.light = 'FLAT'; sh.show_cavity = False
    if s.world is None: s.world = bpy.data.worlds.new('w')
    s.world.color = world; s.view_settings.view_transform = 'Standard'
    V = []; T = []; C = []; n = 0
    for W, t, c in geo: V.append(W[:, [0, 2, 1]]); T.append(t[:, [0, 2, 1]] + n); C.append(np.asarray(c).reshape(-1, 3, 3)[:, [0, 2, 1]].reshape(-1, 3)); n += len(W)
    me = bpy.data.meshes.new('m'); me.from_pydata(np.concatenate(V).tolist(), [], np.concatenate(T).tolist()); me.update(); a = me.color_attributes.new('Col', 'FLOAT_COLOR', 'CORNER'); c = np.ones((len(me.loops), 4)); c[:, :3] = np.concatenate(C); a.data.foreach_set('color', c.astype(np.float32).ravel())
    s.collection.objects.link(bpy.data.objects.new('m', me)); cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); s.collection.objects.link(cam); s.camera = cam
    sw = lambda v: Vector((v[0], v[2], v[1])); e = sw(eye); d = (e - sw(look)).normalized(); x = sw(up).cross(d).normalized(); y = d.cross(x)
    cam.matrix_world = Matrix(((x.x, y.x, d.x, e.x), (x.y, y.y, d.y, e.y), (x.z, y.z, d.z, e.z), (0, 0, 0, 1)))
    if ortho: cam.data.type = 'ORTHO'; cam.data.ortho_scale = ortho
    else: cam.data.sensor_fit = 'VERTICAL'; cam.data.angle_y = math.radians(fov)
    cam.data.clip_start = .05; s.render.resolution_x, s.render.resolution_y = px; s.render.filepath = path; bpy.ops.render.render(write_still=True)


def far(geo, black=False):
    """both arms hanging on a plain dark body: bone axes become the world (x right, y up, z forward); black = outline only"""
    out = []
    if black: geo = [(W, T, np.zeros((len(T) * 3, 3))) for W, T, c in geo]
    for side in (1, -1):
        for W, T, c in geo:
            Q = W.copy(); Q[:, 0] = side * (Q[:, 0] + .245); Q[:, 1] += 1.06; out.append((Q, T if side > 0 else T[:, ::-1], c if side > 0 else np.asarray(c).reshape(-1, 3, 3)[:, ::-1].reshape(-1, 3)))
    coat = (0, 0, 0) if black else (.085, .08, .095); out += [box((-.20, .98, -.11), (.20, 1.48, .11), coat), box((-.17, .0, -.09), (-.02, .98, .09), (.07, .07, .08)), box((.02, .0, -.09), (.17, .98, .09), (.07, .07, .08)), box((-.09, 1.52, -.10), (.09, 1.76, .10), (.16, .11, .09))]
    for side in (1, -1): out.append(box((min(side * .20, side * .30), 1.04, -.055), (max(side * .20, side * .30), 1.46, .055), coat))
    out.append(box((-30, -.02, -30), (30, 0, 30), (1, 1, 1) if black else (.64, .60, .54))); return out


if __name__ == '__main__':
    args = sys.argv[sys.argv.index('--') + 1:]; fam_kit, kit, pics = args[0], args[1], args[2]; want = [int(a) for a in args[3:]] or list(range(12)); os.makedirs(pics, exist_ok=True)
    for i in want:
        geo = arm(fam_kit, kit, i); mid = (0.02, -.235, 0); d = np.array([.66, .0, -.75]); d /= np.linalg.norm(d)
        # 1 m: the arm lies across the picture, the fingers to the right; the camera stands outside and behind him
        shot(geo, os.path.join(pics, 'near_%d.png' % i), tuple(np.array(mid) + d * 1.0), mid, (960, 720), fov=30, up=(.75, 0, .66))
        shot(far(geo), os.path.join(pics, 'far_%d.png' % i), (0, 1.75, -4.0), (0, 1.05, 0), (1920, 1080), fov=60, world=(.66, .70, .76))
        shot(far(geo, True), os.path.join(pics, 'black_%d.png' % i), (0, 1.75, -4.0), (0, 1.05, 0), (1920, 1080), fov=60, world=(1, 1, 1), flat=True)
