"""Proof pictures of maker swarm2: old and new bodies near and at 12 m, poses, colours in flight, crowds on the four
breach floors by day and by night. Colours follow the numbers of SwarmDraw.cs and the maths of NeonSwarmURP.shader
(per corner, so thin things are subdivided first). Cycles on the processor only.
Run: blender -b --factory-startup -P swarm2_show.py -- <old kit> <new kit> <folder for the panels> <bodies|floors> <far from>"""
import os, sys, math
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
from swarm_common import *
A = sys.argv[sys.argv.index('--') + 1:]; OLDK, NEWK, TMP, WHAT, FARFROM = A[0], A[1], A[2], A[3], float(A[4])
GB = np.array([(0.030, 0.026, 0.026), (0.022, 0.030, 0.035), (0.018, 0.016, 0.028), (0.020, 0.040, 0.075)])
GC = np.array([(0.55, 0.10, 0.03), (0.07, 0.48, 0.47), (0.22, 0.08, 0.45), (0.035, 0.17, 0.50)])
GL = np.array([(1.45, 0.34, 0.045), (0.23, 1.3, 1.2), (0.72, 0.25, 1.45), (0.035, 0.21, 0.80)])
GH = np.array([(4.5, 2.6, 0.7), (2.6, 4.2, 4.0), (3.0, 1.9, 4.4), (0.16, 0.85, 1.9)])
LAND = np.array([0.40, 0.235, 0.225]); FLOATS = .95
try:
    import swarm2_floor as FL
except Exception as ex:
    FL = None
old = [read(os.path.join(OLDK, 'swarm_%s.bytes' % n)) for n in NAMES]; new = [read(os.path.join(NEWK, 'swarm_%s.bytes' % n)) for n in NAMES]


def wave3(p, seed, f=7.):
    k = p * f + seed * 17.
    return np.sin(k[:, 0] + 1.7 * np.sin(k[:, 1] * .9)) + np.sin(k[:, 2] + 1.3 * np.sin(k[:, 0] * .8)) + np.sin(k[:, 1] * 1.3 + 1.1 * np.sin(k[:, 2] * .7))


def look(D, night, dead=False, dying=0., hurt=0., oldway=False, rest=None):
    k = D['kind']; c = D['col']; cr = c[:, 0:1]; crease = c[:, 1:2]; tone = c[:, 2:3]; n = float(night); rim = .35
    col = GB[k] * (.8 + .4 * tone) * (.5 + .5 * crease) * (1 - cr) + GC[k] * (.75 + .5 * tone) * .85 * cr; hot = cr * (tone >= .95)
    e = GL[k] * (cr * .85 * (.16 + .55 * n) * (.55 + .45 * crease)) + GL[k] * (hot * (.9 + .5 * n) * .95) + GH[k] * (hot * .10 + cr * .024)
    if dead:
        p = D['pos'] if rest is None else rest
        if oldway:
            if dying <= 0: col = col + (np.clip(GL[k] * .55 + .01, 0, 1) - col) * hurt * (.10 + .30 * rim); e = e + (GL[k] * .855 + GH[k] * .05) * (hurt * (.10 + .70 * rim + .45 * cr))
            else:
                vein = (np.clip(1 - np.abs(wave3(p, .3, 9.)) * 1.15, 0, 1) ** 2)[:, None]
                e = e + (GL[k] * 1.5 * (1 - vein * .5) + GH[k] * vein * .5) * ((1 - dying) * (.03 + .55 * cr + .9 * vein))
        else:
            crack = (np.clip(1 - np.abs(wave3(p, .37)) * 3.2, 0, 1) ** 2)[:, None]
            col = col + (GC[k] * (.7 + .5 * tone) - col) * min(dying * 4, 1) * .6; col = col * (1 - .6 * min(rim * 1.6 + .15, 1))
            e = e * .5 + GL[k] * (hurt * (.25 * cr + .45 * rim)) + (GL[k] * 2.2 + GH[k] * .12) * (crack * (1 - .7 * dying))
    return col, e * (.44 if n > 0 else 1.)


def subdiv(D, times=2):
    keys = ['pos', 'col', 'uv0', 'uv1', 'uv2']; w = [D[k].shape[1] for k in keys]; S = np.concatenate([D[k] for k in keys], 1); S = S.reshape(len(S) // 3, 3, -1)
    for t in range(times):
        a, b, c = S[:, 0], S[:, 1], S[:, 2]; ab, bc, ca = (a + b) / 2, (b + c) / 2, (c + a) / 2
        for q in (ab, bc, ca): q[:, 3:7] = a[:, 3:7]; q[:, 7:] = np.where(np.arange(q.shape[1] - 7)[None, :] >= 8, a[:, 7:], q[:, 7:])
        S = np.concatenate([np.stack(x, 1) for x in ((a, ab, ca), (ab, b, bc), (ca, bc, c), (ab, bc, ca))], 0)
    S = S.reshape(-1, S.shape[2]); out = dict(D); at = 0
    for k, n in zip(keys, w): out[k] = S[:, at:at + n].copy(); at += n
    return out


def pose(D, walked=0., lid=0., look_=0., orbit=.4):
    """the body as the shader would stand it: steps, lids and tails (jaws with side 2), the floating eye lifted"""
    pos = bend(D, walked, 0., look_, orbit); part = np.round(D['uv2'][:, 1]).astype(int); side = D['uv2'][:, 2]
    sel = (part == JAW) & (np.abs(side) > 1.5)
    if sel.any():
        j = D['uv1'][sel, :3]; a = -np.sign(side[sel]) * lid; p = pos[sel] - j; c, s = np.cos(a), np.sin(a)
        pos[sel] = j + np.stack([p[:, 0], p[:, 1] * c - p[:, 2] * s, p[:, 1] * s + p[:, 2] * c], 1)
    if D['kind'] == 3: pos[part != SHADE, 1] += FLOATS
    return pos


def tumble(pos, kind, angle, lift):
    mid = np.array([0, TALL[kind] * .45, 0]); p = pos - mid; c, s = math.cos(angle), math.sin(angle)
    return mid + np.stack([p[:, 0], p[:, 1] * c - p[:, 2] * s, p[:, 1] * s + p[:, 2] * c], 1) + np.array([0, lift, 0])


class Panel:
    def __init__(s): s.P = []; s.C = []; s.E = []
    def add(s, pos, col, e, at=(0, 0), yaw=0.):
        c, sn = math.cos(yaw), math.sin(yaw); p = np.stack([pos[:, 0] * c + pos[:, 2] * sn + at[0], pos[:, 1], -pos[:, 0] * sn + pos[:, 2] * c + at[1]], 1)
        s.P.append(p); s.C.append(col); s.E.append(e)
    def body(s, D, at=(0, 0), yaw=0., night=0, walked=0., lid=0., **kw):
        col, e = look(D, night, **kw); s.add(pose(D, walked, lid), col, e, at, yaw)


def setup():
    sc = bpy.context.scene
    for o in list(sc.objects): bpy.data.objects.remove(o)
    sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = 20; sc.cycles.use_denoising = False; sc.cycles.max_bounces = 2
    sc.render.threads_mode = 'FIXED'; sc.render.threads = 4; sc.view_settings.view_transform = 'AgX'; sc.render.image_settings.file_format = 'JPEG'; sc.render.image_settings.quality = 90
    sc.world = bpy.data.worlds.new('w'); sc.world.use_nodes = True
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.clip_start = .05; cam.data.clip_end = 400
    sun = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN')); sc.collection.objects.link(sun); sun.rotation_euler = (math.radians(48), 0, math.radians(35)); sun.data.angle = .03
    m = bpy.data.materials.new('V'); m.use_nodes = True; nt = m.node_tree; pb = nt.nodes['Principled BSDF']; out = nt.nodes['Material Output']
    ca = nt.nodes.new('ShaderNodeAttribute'); ca.attribute_name = 'Col'; ea = nt.nodes.new('ShaderNodeAttribute'); ea.attribute_name = 'Emi'
    nt.links.new(ca.outputs['Color'], pb.inputs['Base Color']); nt.links.new(ea.outputs['Color'], pb.inputs['Emission Color']); pb.inputs['Emission Strength'].default_value = 1.; pb.inputs['Roughness'].default_value = .42
    geo = nt.nodes.new('ShaderNodeNewGeometry'); tr = nt.nodes.new('ShaderNodeBsdfTransparent'); mix = nt.nodes.new('ShaderNodeMixShader')
    nt.links.new(geo.outputs['Backfacing'], mix.inputs[0]); nt.links.new(pb.outputs[0], mix.inputs[1]); nt.links.new(tr.outputs[0], mix.inputs[2]); nt.links.new(mix.outputs[0], out.inputs['Surface'])
    g = bpy.data.materials.new('G'); g.use_nodes = True; nt = g.node_tree; pb = nt.nodes['Principled BSDF']; pb.inputs['Roughness'].default_value = .7; pb.inputs['Emission Strength'].default_value = 1.
    ti = nt.nodes.new('ShaderNodeTexImage'); te = nt.nodes.new('ShaderNodeTexImage'); ti.name = 'alb'; te.name = 'emi'
    nt.links.new(ti.outputs['Color'], pb.inputs['Base Color']); nt.links.new(te.outputs['Color'], pb.inputs['Emission Color'])
    return sc, cam, sun, m, g


def image(name, a):
    h, w = a.shape[:2]; im = bpy.data.images.new(name, w, h, alpha=False, float_buffer=True); im.colorspace_settings.name = 'Linear Rec.709'
    px = np.ones((h, w, 4), np.float32); px[:, :, :3] = a[::-1]; im.pixels.foreach_set(px.ravel()); return im


def render(tag, panel, target, direction, distance, night=0, fov=55., floor=-1, crop=False, size=40.):
    sc, cam, sun, mat, gmat = ST
    for o in [o for o in sc.objects if o.type == 'MESH']: bpy.data.objects.remove(o)
    pos = np.concatenate(panel.P); col = np.concatenate(panel.C); emi = np.concatenate(panel.E); n = len(pos) // 3
    me = bpy.data.meshes.new('b'); me.from_pydata(pos[:, [0, 2, 1]].tolist(), [], [(3 * i, 3 * i + 2, 3 * i + 1) for i in range(n)]); me.update()
    for nm, v in (('Col', col), ('Emi', emi)):
        a = me.color_attributes.new(nm, 'FLOAT_COLOR', 'POINT'); c = np.ones((len(pos), 4), np.float32); c[:, :3] = v; a.data.foreach_set('color', c.ravel())
    o = bpy.data.objects.new('b', me); sc.collection.objects.link(o); me.materials.append(mat)
    res = 1536; half = size / 2; ax = (np.arange(res) + .5) / res * size - half; X, Z = np.meshgrid(ax, -ax)
    alb = np.ones((res, res, 3)) * LAND * (.92 + .16 * np.sin(X * .9 + 1.3 * np.sin(Z * .7))[:, :, None] * .5); em = np.zeros((res, res, 3))
    if floor >= 0 and FL is not None:
        d = unit(direction); c2, e2, al = FL.floor(floor, X, Z, night, (d[0] / max(d[1], .2), d[2] / max(d[1], .2))); alb = alb * (1 - al[:, :, None]) + c2 * al[:, :, None]; em = e2 * al[:, :, None] * (.5 if night else 1.)
    gm = bpy.data.meshes.new('g'); gm.from_pydata([(-half, -half, 0), (half, -half, 0), (half, half, 0), (-half, half, 0)], [], [(0, 1, 2, 3)]); uv = gm.uv_layers.new(name='uv')
    for i, c in enumerate(((0, 0), (1, 0), (1, 1), (0, 1))): uv.data[i].uv = c
    go = bpy.data.objects.new('g', gm); sc.collection.objects.link(go); gm.materials.append(gmat)
    for im in list(bpy.data.images):
        if im.users == 0 or im.name in ('alb', 'emi'): bpy.data.images.remove(im)
    gmat.node_tree.nodes['alb'].image = image('alb', alb); gmat.node_tree.nodes['emi'].image = image('emi', em)
    bg = sc.world.node_tree.nodes['Background']
    if night: bg.inputs[0].default_value = (.035, .05, .11, 1); bg.inputs[1].default_value = .5; sun.data.energy = .22; sun.data.color = (.55, .7, 1.); sc.view_settings.exposure = 1.6
    else: bg.inputs[0].default_value = (.55, .68, .95, 1); bg.inputs[1].default_value = 1.1; sun.data.energy = 4.2; sun.data.color = (1., .95, .86); sc.view_settings.exposure = -1.1
    d = Vector((direction[0], direction[2], direction[1])).normalized(); cam.location = Vector((target[0], target[2], target[1])) + d * distance; cam.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler()
    cam.data.sensor_fit = 'VERTICAL'; cam.data.angle_y = math.radians(fov)
    sc.render.resolution_x, sc.render.resolution_y = (1600, 900) if crop else (800, 450); sc.render.use_border = crop; sc.render.use_crop_to_border = crop
    if crop: sc.render.border_min_x, sc.render.border_max_x, sc.render.border_min_y, sc.render.border_max_y = .25, .75, .2, .7
    sc.render.filepath = os.path.join(TMP, tag + '.jpg'); bpy.ops.render.render(write_still=True); print('panel', tag, n, 'triangles')


ST = setup(); VIEW = (.5, .42, 1.)
if WHAT == 'bodies':
    for tag, D, ty in (('a1_grasp_old_3m', old[2][0], .45), ('a2_grasp_new_3m', new[2][0], .45), ('a3_eye_old_3m', old[3][0], 1.3), ('a4_eye_new_3m', new[3][0], 1.3)):
        p = Panel(); p.body(D, walked=.2); render(tag, p, (0, ty, 0), VIEW, 3.)
    lv = 1 if 12. > FARFROM else 0
    for tag, S in (('b1_all_old_12m', old), ('b2_all_new_12m', new)):
        p = Panel()
        for k in range(4): p.body(S[k][lv], ((k - 1.5) * 1.7, 0), walked=.3 * k)
        render(tag, p, (0, .7, 0), (.25, .3, 1.), 12., crop=True)
    p = Panel(); p.body(new[0][0], (-.75, 0), walked=.2); p.body(new[1][0], (.75, 0), walked=.5); render('b3_mite_hound_3m', p, (0, .5, 0), VIEW, 3.6)
    p = Panel(); p.body(new[3][0], (-1.5, 0), lid=-.63); p.body(new[3][0], (-.3, 0), lid=.6); p.body(new[2][0], (1.0, 0), walked=.55, lid=.6); render('b4_poses_shut_wide_reared', p, (0, .8, 0), VIEW, 4.2)
    for tag, S, ow in (('c1_flight_old', old, True), ('c2_flight_new', new, False)):
        p = Panel()
        for i, k in enumerate((2, 3, 1, 0)):
            D = subdiv(S[k][0]); col, e = look(D, 0, True, 0., .6, ow); p.add(tumble(D['pos'], k, -1.1 - .4 * i, .7 + .2 * i), col, e, ((i - 2) * 1.5, 0), .5)
        D = subdiv(S[1][0]); rest = D['pos']; col, e = look(D, 0, True, .35, 0., ow, rest); p.add(explode(D, .45) + np.array([0, .5, 0]), col, e, (3.2, 0), .4)
        render(tag, p, (.4, .9, 0), (.2, .3, 1.), 6.5)
else:
    r = random.Random(5); spots = []
    while len(spots) < 30:
        x, z = r.uniform(-6, 6), r.uniform(-5, 5)
        if all((x - a) ** 2 + (z - b) ** 2 > 1.5 for a, b, _ in spots): spots.append((x, z, (0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 1, 1, 1, 1, 1, 1, 1, 2, 2, 2, 2, 2, 2, 3, 3, 3, 3)[len(spots)]))
    for night in (0, 1):
        for fam in range(4):
            p = Panel()
            for x, z, k in spots: p.body(new[k][0], (x, z), r.uniform(-.6, .6), night, walked=r.random() * 2, lid=r.choice((0., 0., .6)))
            render('%s%d_crowd_%s_%s' % ('e' if night else 'd', fam, ('ember', 'storm', 'void', 'glass')[fam], 'night' if night else 'day'), p, (0, .3, 0), (.15, .42, 1.), 12.5, night, floor=fam)
