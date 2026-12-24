"""Look Revamp, sprint F1: the twelve gauntlet forms on Malik's own clothes in the poses the game's pose solver gives (proof sheets).

Nothing here goes into the game. The bones come from a text file written by Builds/Look/F1/armshapes/tool/bonedump.sh (the real
HumanoidPose, run without the editor): rest, run, guard and walk of every form. The clothes are the game's wardrobe files, skinned
here to those bones; the parts are the .bytes files the game loads, hung by the same tables as LookArmRules (keep FORMS below in
step with LookArmRules.cs and LookArmRules.Forms.cs). The chains hang by the same rule as LookWhip.Rest.

blender -b --factory-startup -t 4 -P arm_sheet.py -- <bones.txt> <kit folder[;second kit folder]> <wardrobe folder> <out folder> <pose: rest run3 guard walk> <black|lit> [mastery 1..5]
Two pictures: <pose>_<black|lit>_back.png (camera behind him) and _side.png (camera on his right, he faces right).
"""
import sys
sys.dont_write_bytecode = True
import bpy, os, math, struct
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import kitlib
import arm_parts as ap
import arm_forms as af
import arm_more as am
import arm_ranks, arm_f1, arm_show
from arm_parts import A, U, L

PIV = {**ap.PIVOT, **af.PIVOT, **am.PIVOT, **arm_ranks.PIVOT, **arm_f1.PIVOT}
F_, H_ = 'F', 'H'
# part, bone, start and end of its growth, long (the same rows as LookArmRules)
FORMS = [
    [('arm_ember_roots', F_, 0, .50, 0), ('arm_ember_blade', F_, .24, .86, 1), ('arm_ember_shards', F_, .48, 1, 0)],
    [('arm_storm_roots', F_, 0, .50, 0), ('arm_storm_crown_b', F_, .24, .80, 1), ('arm_storm_prongs', F_, .36, .90, 1), ('arm_storm_ring', F_, .52, 1, 0)],
    [('arm_void_spikes', F_, 0, .60, 0), ('arm_void_fist', H_, .26, .86, 0), ('arm_void_stones', H_, .50, 1, 0)],
    [('arm_glass_grip', F_, 0, .60, 0), ('arm_glass_kite', F_, .20, .80, 0)],
    [('arm_claws_roots', F_, 0, .34, 0), ('arm_claws_spikes', F_, .16, .50, 0), ('arm_claws_talons', H_, .30, .90, 1)],
    [('arm_whip_roots', F_, 0, .34, 0), ('arm_whip_coil', F_, .16, .50, 0), ('arm_whip_cage', H_, .40, .80, 0), ('arm_whip_ring', H_, .60, 1, 0)],
    [('arm_scythe_spikes', F_, 0, .50, 0), ('arm_scythe_fist', H_, .30, .66, 0), ('arm_scythe_haft', H_, .50, .78, 1), ('arm_scythe_blade', H_, .66, 1, 0), ('arm_scythe_stones', H_, .60, 1, 0)],
    [('arm_bow_grip', F_, 0, .50, 0), ('arm_bow_heart', F_, .36, .66, 0), ('arm_bow_limb_a', F_, .55, 1, 0), ('arm_bow_limb_b', F_, .55, 1, 0)],
    [('arm_maul_roots', F_, 0, .40, 0), ('arm_maul_haft', F_, .14, .50, 1), ('arm_maul_head', F_, .24, .54, 0), ('arm_maul_crown', F_, .60, 1, 0), ('arm_maul_cinders', H_, .74, 1, 0)],
    [('arm_spear_roots', F_, 0, .34, 0), ('arm_spear_grip', H_, .22, .62, 0), ('arm_spear_shaft', H_, .50, 1, 1), ('arm_spear_ring', H_, .80, 1, 0)],
    [('arm_hook_spikes', F_, 0, .50, 0), ('arm_hook_fist', H_, .30, .76, 0), ('arm_hook_spool', H_, .60, 1, 0)],
    [('arm_fans_grip', F_, 0, .50, 0), ('arm_fans_front_a', H_, .40, .90, 1), ('arm_fans_front_b', H_, .50, 1, 1)]]
NAMES = ['Ember blade', 'Storm cannon', 'Void fist', 'Glass shield', 'Ember claws', 'Storm whip', 'Void scythe', 'Glass bow', 'Ember maul', 'Storm spear', 'Void hook', 'Glass fans']
FAMILY = ['ember', 'storm', 'void', 'glass']
# the chains as LookWhip lays them at rest: link, tip, where they leave the hand, links, step, length of the tip
CHAIN = {5: ('arm_whip_link', 'arm_whip_tip', (0, -.235, 0), 8, .180, .55, 1.), 10: ('arm_hook_link', 'arm_hook_head', (0, -.160, 0), 2, .115, .36, .85)}
HIPS, SPINE, CHEST, NECK, HEAD, UAL, FAL, HL, UAR, FAR, HR, THL, SHL, FTL, THR, SHR, FTR = range(17)
P = lambda v: np.asarray(v, float)[..., [0, 2, 1]]                 # the game's axes (y up) to these (z up) and back


def quat(q): x, y, z, w = q; return np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)], [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)], [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])


def bones(path, form, pose):
    """bind places, and place and turn of every bone of a form in a pose, all in the game's axes"""
    bind = None; out = None
    for ln in open(path):
        t = ln.split()
        if t[0] == 'bind': bind = np.array(t[2:], float).reshape(-1, 3)
        elif int(t[0]) == form and t[1] == pose: v = np.array(t[2:], float).reshape(-1, 7); out = (v[:, :3], [quat(q) for q in v[:, 3:]])
    return bind, out[0], out[1]


def part(kits, name):
    """a part as the game reads it: points in the game's axes, faces, slot of every face, slot names"""
    for k in kits:
        p = os.path.join(k, name + '.bytes')
        if os.path.exists(p): break
    b = open(p, 'rb').read(); I = lambda o: struct.unpack_from('<i', b, o)[0]; at = 8; nv, ns = I(at), I(at + 4); at += 8; names = []; run = []
    for k in range(ns): n = I(at); names.append(b[at + 4:at + 4 + n].decode()); at += 4 + n; run.append((I(at), I(at + 4))); at += 8
    d = np.frombuffer(b, np.dtype([('p', '<f4', 3), ('n', 'i1', 4), ('c', 'u1', 4), ('t', '<f2', 2)]), nv, at); at += nv * 24; T = np.frombuffer(b, '<u4', sum(c for _, c in run), at).reshape(-1, 3).astype(int)
    return d['p'].astype(float), T, np.concatenate([np.full(c // 3, k) for k, (_, c) in enumerate(run)]), names


def grow(g, a, b):
    t = min(1., max(0., (g - a) / max(.01, b - a)))
    if t <= 0: return 0.
    u = t - 1; return 1 + 2.2 * u ** 3 + 1.2 * u * u


def at_of(name, bone):
    p = PIV[name]; return A(p[2], -(p[0] - (L if bone == H_ else 0)), p[1])          # in the game's axes of the bone: x back of the hand, -y along, z thumb


def look(along, up):
    f = U(along); r = U(np.cross(up, f)); return np.stack([r, np.cross(f, r), f], 1)


def hang(pos, rot, start, links, step, head, floor=0., rounds=500):
    """the points of a chain at rest: LookWhip.Rest without the wind, settled"""
    n = links + 2; s0 = pos[HR] + rot[HR] @ A(*start); along = -rot[HR][:, 1]; p = np.array([s0 + U(along + A(0, -.25 * i, 0)) * step * i for i in range(n)]); old = p.copy(); dt = 1 / 60.
    for it in range(rounds):
        v = (p - old) * .955; old = p.copy(); p[1:] += v[1:] + A(0, -9.81 * .8, 0) * dt * dt
        for i in range(2, n):          # the curl: what lies on the floor is pushed to turn one way
            if p[i][1] < floor + .06: d = p[i] - p[i - 1]; p[i] += U(np.cross(A(0, 1, 0), d) + A(1e-6, 0, 0)) * (2.2 * dt * dt)
        p[1] = p[1] + (s0 + along * step - p[1]) * .55
        for k in range(5):
            for i in range(n - 1):
                want = head if i == n - 2 else step; d = p[i + 1] - p[i]; ln = np.linalg.norm(d)
                if ln < 1e-4: continue
                fix = d * ((ln - want) / ln)
                if i == 0: p[i + 1] -= fix
                else: p[i] += fix * .5; p[i + 1] -= fix * .5
            p[1:, 1] = np.maximum(p[1:, 1], floor + .03)
    return p


def figure(st, bonefile, form, pose, kits, wear, off, black, level):
    bind, pos, rot = bones(bonefile, form, pose); add = lambda V, T, slots, sl=None: st.mesh(P(V) + off, T, ['coat'] if black else slots, None if black else sl, None, None, False)
    # the clothes
    Rb = [P(P(r).T).T for r in rot]; pb = P(pos); jb = P(bind); mapn = {'pelvis': HIPS, 'root': HIPS, 'spine_01': SPINE, 'spine_02': CHEST, 'spine_03': CHEST, 'clavicle_l': CHEST, 'clavicle_r': CHEST, 'neck_01': NECK, 'Head': HEAD, 'thigh_l': THL, 'calf_l': SHL, 'foot_l': FTL, 'ball_l': FTL, 'thigh_r': THR, 'calf_r': SHR, 'foot_r': FTR, 'ball_r': FTR}
    for name in ('malik_base_shell', 'malik_base_hands', 'malik_base_legs'):
        V, sl, slots, F, W, names = arm_show.lkw(os.path.join(wear, name + '.bytes'), 0); acc = np.zeros_like(V)
        for k, bn in enumerate(names):
            w = W[:, k]
            if not w.any(): continue
            if bn in mapn: b = mapn[bn]; new = (V - jb[b]) @ Rb[b].T + pb[b]
            else:
                sd = 1 if bn.endswith('_r') else -1; E, H = A(.3625 * sd, .0285, 1.3040), A(.5116 * sd, .2299, 1.1657); up = U(A(.186 * sd, .020, 1.532) - E); S = E + up * arm_show.UPPER; down = A(0, 0, -1)
                J, R0, b = (S, arm_show.arc(E - S, down), UAR if sd > 0 else UAL) if bn.startswith('upperarm') else (E, arm_show.arc(H - E, down), FAR if sd > 0 else FAL) if bn.startswith('lowerarm') else (H, arm_show.arc(H - E, down), HR if sd > 0 else HL)
                new = (V - J) @ (Rb[b] @ R0).T + pb[b]
            acc += w[:, None] * new
        for k, n in enumerate(slots):
            f = F[(sl[F] == k).all(1)]
            if len(f): st.mesh(acc + off, f, ['coat'] if black else [n], None, None, None, True)
    h = kitlib.Kit(1, 0); h.lathe(0, .02, [(.03, 1.60), (.085, 1.66), (.108, 1.76), (.098, 1.84), (.05, 1.885)], 16, 'hair', 0); V, T, rnd, sm, sl, uv, pc = h.arrays(); st.mesh((V - jb[HEAD]) @ Rb[HEAD].T + pb[HEAD] + off, T, ['coat'] if black else h.slots, None if black else sl)
    # the gauntlet of the main hand, at mastery level
    def wear_part(name, bone, size, left=False, at=None):
        V, T, sl, slots = part(kits, name); b = {F_: FAL if left else FAR, H_: HL if left else HR, 'U': UAL if left else UAR}[bone]; V = V * size + (at_of(name, bone) if at is None else at)
        if left: V = V * [-1, 1, 1]; T = T[:, ::-1]
        add(V @ rot[b].T + pos[b], T, slots, sl)
    g = 1. if pose != 'walk' else .55
    for name, bone, a, b, lg in FORMS[form]:
        k = grow(g, a, b)
        if k > .001: w = min(1., max(0., .35 + .65 * k)) if lg else k; wear_part(name, bone, A(w, k, w))
    for r in range(2, level + 1):
        name = 'arm_%s_rank_%d' % (FAMILY[form % 4], r); k = grow(g, .02 * (r - 2), .34 + .03 * (r - 2)); wear_part(name, 'U' if name in arm_ranks.UPPER else F_, A(k, k, k))
    if form == 11 and pose != 'walk':          # the twin fan in the palm of the off hand
        for name in ('arm_fans_front_a', 'arm_fans_front_b'): wear_part(name, H_, A(.82, .82, .82), True)
    if form in CHAIN and g > .34:
        link, tip, start, n, step, head, cs = CHAIN[form]; q = hang(pos, rot, start, n, step * cs, head * cs); lv = part(kits, link); tv = part(kits, tip)
        for i in range(n + 1):
            d = q[i + 1] - q[i]; R = look(d, A(1, 0, 0) if abs(U(d)[1]) > .95 else A(0, 1, 0)); c, s = (math.cos(i * math.pi / 2), math.sin(i * math.pi / 2)) if i < n else (1, 0); R = R @ np.array([[c, -s, 0], [s, c, 0], [0, 0, 1]])
            V, T, sl, slots = lv if i < n else tv; add(V * cs @ R.T + ((q[i] + q[i + 1]) / 2 if i < n else q[i]), T, slots, sl)
    if form == 7:                               # the string of the bow, as LookBow lays it
        k = kitlib.Kit(1, 0); e = [pos[FAR] + rot[FAR] @ A(.080, -.158, z) for z in (.585, 0, -.585)]
        for a, b in ((e[0], e[1]), (e[1], e[2])): k.tube([P(a), P(b)], .0055, 5, 'crack', cap=False)
        V, T, rnd, sm, sl, uv, pc = k.arrays(); st.mesh(V + off, T, ['coat'] if black else k.slots, None if black else sl)
    lo = min(float(P(pos)[:, 2].min()), 0)
    return lo


def main():
    a = sys.argv[sys.argv.index('--') + 1:]; bonefile, kits, wear, out, pose, kind = a[0], a[1].split(';'), a[2], a[3], a[4], a[5]; level = int(a[6]) if len(a) > 6 else 5; black = kind == 'black'; os.makedirs(out, exist_ok=True)
    for view in ('back', 'side'):
        st = arm_show.Studio(); dx = 2.5 if view == 'back' else 3.0; sc = st.sc
        if black:
            m = bpy.data.materials.new('coat'); m.use_nodes = True; N = m.node_tree.nodes; e = N.new('ShaderNodeEmission'); e.inputs[0].default_value = (0, 0, 0, 1); m.node_tree.links.new(e.outputs[0], N['Material Output'].inputs[0]); st.mats['coat'] = m
        for f in range(12):
            c, r = f % 6, f // 6; off = A((c - 2.5) * dx, 0, -r * 2.6) if view == 'back' else A(0, (c - 2.5) * dx, -r * 2.6); figure(st, bonefile, f, pose, kits, wear, off, black, level)
            if not black:
                k = kitlib.Kit(1, 0); q = off + A(0, 0, -.002); k.add(np.array([q + A(-1.2, -1.4, 0), q + A(1.2, -1.4, 0), q + A(1.2, 1.4, 0), q + A(-1.2, 1.4, 0)]), [(0, 1, 2, 3)], None, False, 'floor'); V, T, rnd, sm, sl, uv, pc = k.arrays(); st.mesh(V, T, k.slots, sl)
        cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.type = 'ORTHO'; cam.data.ortho_scale = 6 * dx; cam.data.clip_start = .1; cam.data.clip_end = 100
        from mathutils import Vector
        mid = Vector((0, 0, -.35)); cam.location = mid + (Vector((0, -30, 0)) if view == 'back' else Vector((30, 0, 0))); cam.rotation_euler = (mid - cam.location).to_track_quat('-Z', 'Y').to_euler()
        px = 210; sc.render.resolution_x = int(6 * dx * px); sc.render.resolution_y = int(5.4 * px); sc.render.resolution_percentage = 100; sc.render.image_settings.file_format = 'PNG'; sc.render.filepath = os.path.join(out, '%s_%s_%s.png' % (pose, kind, view))
        if black:
            wo = bpy.data.worlds.new('w'); sc.world = wo; wo.use_nodes = True; wo.node_tree.nodes['Background'].inputs[0].default_value = (1, 1, 1, 1); wo.node_tree.nodes['Background'].inputs[1].default_value = 1
            sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = 4; sc.cycles.use_denoising = False; sc.cycles.max_bounces = 0; sc.render.threads_mode = 'FIXED'; sc.render.threads = 4; sc.view_settings.view_transform = 'Standard'; sc.cycles.filter_width = .6
        else:
            st.lights(sun=3.2, sundir=(.5, -.55, .75) if view == 'back' else (.6, -.3, .75)); sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = 14; sc.cycles.use_denoising = True; sc.render.threads_mode = 'FIXED'; sc.render.threads = 4; sc.cycles.max_bounces = 4; sc.cycles.transparent_max_bounces = 12; sc.cycles.sample_clamp_indirect = 3
            sc.view_settings.view_transform = 'AgX'; sc.view_settings.look = 'AgX - Medium High Contrast'
        bpy.ops.render.render(write_still=True); print('SHOT', sc.render.filepath, flush=True)


if __name__ == '__main__':
    main()
