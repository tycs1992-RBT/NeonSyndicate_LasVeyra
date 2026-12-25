"""Look Revamp, hand moves: proof pictures of the rest gauntlets on a plain right hand in three poses (palm, spread, fist).
The parts are hung exactly as Core/Look/LookGloveRules.cs says (the same numbers), on a hand built from RigLayout's bones.

blender -b --factory-startup -t 4 -P hand_gloves_show.py -- <folder of .bytes> <folder for pictures> [gem step 0 to 5]
"""
import sys
sys.dont_write_bytecode = True
import bpy, os, math, struct
import numpy as np
from mathutils import Vector, Matrix

S = 1.03; L = .26 * S
LEN = (.072, .08, .076, .06); ROOTZ = (.028, .009, -.010, -.027); SHARE = (.44, .32, .24); THICKS = (.017, .018, .017, .015, .020); TAPER = (1., .92, .85)
THUMB = (.024, .01728, .0152); TDIR = np.array([-.55, -.62, .5]) / np.linalg.norm([-.55, -.62, .5])
TINT = {'steel': (.26, .26, .28), 'ember': (.42, .06, .03), 'hot': (1., .42, .06), 'storm': (.10, .50, .54), 'spark': (.3, .95, 1.), 'void': (.07, .04, .13), 'voidlit': (.62, .22, 1.), 'glass': (.45, .74, .92), 'ice': (.62, .86, 1.), 'crack': (.85, .97, 1.), 'rim': (.78, .60, .22), 'gem': (.95, .25, .55), 'skin': (.20, .13, .10), 'cloth': (.12, .12, .15)}


def read(path):
    d = open(path, 'rb').read(); o = 8; n, ns = struct.unpack_from('<ii', d, o); o += 8; slots = []
    for i in range(ns): ln = struct.unpack_from('<i', d, o)[0]; o += 4; name = d[o:o + ln].decode(); o += ln; a, c = struct.unpack_from('<ii', d, o); o += 8; slots.append((name, a, c))
    rec = np.frombuffer(d, np.dtype([('p', '<f4', 3), ('n', 'i1', 4), ('c', 'u1', 4), ('u', '<f2', 2)]), n, o); o += n * 24; idx = np.frombuffer(d, '<u4', sum(c for _, a, c in slots), o).reshape(-1, 3)
    sl = np.concatenate([np.full(c // 3, i) for i, (nm, a, c) in enumerate(slots)]) if slots else np.zeros(0, int)
    return rec['p'].astype(float), idx[:, [0, 2, 1]], rec['c'][:, 0] / 255., [s[0] for s in slots], sl


def rz(deg): c, s = math.cos(math.radians(deg)), math.sin(math.radians(deg)); return np.array([[c, -s, 0, 0], [s, c, 0, 0], [0, 0, 1, 0], [0, 0, 0, 1.]])
def rx(deg): c, s = math.cos(math.radians(deg)), math.sin(math.radians(deg)); return np.array([[1, 0, 0, 0], [0, c, -s, 0], [0, s, c, 0], [0, 0, 0, 1.]])
def tr(v): m = np.eye(4); m[:3, 3] = v; return m
def sc(v): return np.diag([v[0], v[1], v[2], 1.])
def aim(d):
    """turns straight down (0, -1, 0) into d the short way"""
    a = np.array([0, -1., 0]); v = np.cross(a, d); c = a @ d; k = np.array([[0, -v[2], v[1]], [v[2], 0, -v[0]], [-v[1], v[0], 0]]); m = np.eye(4); m[:3, :3] = np.eye(3) + k + k @ k / (1 + c); return m


def box(lo, hi): c = [(x, y, z) for x in (lo[0], hi[0]) for y in (lo[1], hi[1]) for z in (lo[2], hi[2])]; return np.array(c), np.array([(0, 1, 3), (0, 3, 2), (4, 6, 7), (4, 7, 5), (0, 4, 5), (0, 5, 1), (2, 3, 7), (2, 7, 6), (0, 2, 6), (0, 6, 4), (1, 5, 7), (1, 7, 3)])


def scene(kit, fam, pose, gems):
    out = []   # (points in world, triangles, colour per corner)
    def add(m, V, T, col, shade=None):
        W = (np.c_[V, np.ones(len(V))] @ m.T)[:, :3]; c = np.repeat(np.asarray(col, float).reshape(-1, 3), 3 if np.ndim(col) > 1 else len(T) * 3, 0) if np.ndim(col) > 1 else np.tile(col, (len(T) * 3, 1))
        if shade is not None: c = c * (.35 + .65 * shade[T].reshape(-1, 1) ** 1.2)
        out.append((W, T, c))
    def part(m, name):
        p = os.path.join(kit, name + '.bytes')
        if not os.path.exists(p): print('MISSING', name); return
        V, T, ao, names, sl = read(p); hot = np.array([n in ('hot', 'spark', 'voidlit', 'crack', 'gem') for n in names])[sl]; add(m, V, T, np.array([TINT.get(n, (.5, .5, .5)) for n in names])[sl], np.where(np.repeat(hot, 1)[:, None], 1., ao[T]).reshape(-1)[np.arange(len(T) * 3)].reshape(-1, 3)[:, 0].repeat(1) if False else None)
        out[-1] = (out[-1][0], T, np.repeat(np.array([TINT.get(n, (.5, .5, .5)) for n in names])[sl], 3, 0) * np.where(np.repeat(hot, 3)[:, None], 1., (.35 + .65 * ao[T].reshape(-1, 1) ** 1.2)))
    fore = np.eye(4); hand = tr((0, -L, 0))
    # the arm: sleeve, hand, fingers
    an = np.linspace(0, 2 * math.pi, 17)[:-1]; ring = lambda x, k=1.: np.stack([np.interp(x, [0, .10, .20, .268], [.068, .066, .058, .046]) * np.sin(an) * k, np.full(16, -x), np.interp(x, [0, .10, .20, .268], [.068, .066, .060, .052]) * np.cos(an) * k], 1)
    V = np.concatenate([ring(.06), ring(.268)]); T = np.array([(i, (i + 1) % 16, 16 + (i + 1) % 16) for i in range(16)] + [(i, 16 + (i + 1) % 16, 16 + i) for i in range(16)]); add(fore, V, T, TINT['cloth'])
    add(hand, *box((-.0125 * S, -.098 * S, -.042 * S), (.0145 * S, 0, .040 * S)), TINT['skin'])
    part(fore, 'glove_%s_cuff' % fam); part(hand, 'glove_%s_back' % fam)
    if gems: part(fore, 'glove_gems_%d' % gems); part(hand, 'glove_gems_%d_hand' % gems)
    curl = {'palm': (2, 3, 2), 'spread': (-4, 2, 2), 'fist': (82, 96, 70)}[pose]; splay = {'palm': (3, 0, -3, -6), 'spread': (17, 3, -12, -27), 'fist': (0, 0, 0, 0)}[pose]
    for f in range(5):
        if f < 4: m = hand @ tr(np.array([-.004, -.096, ROOTZ[f]]) * S) @ rx(-splay[f]); lens = [LEN[f] * S * q for q in SHARE]; bends = curl; d = np.array([0, -1., 0])
        else: m = hand @ tr(np.array([-.008, -.032, .03]) * S) @ (rx(-28) if pose == 'spread' else rz(-35) @ rx(-25) if pose == 'fist' else np.eye(4)); lens = [q * S for q in THUMB]; bends = (0, 0, 0) if pose != 'fist' else (0, 20, 45); d = TDIR
        for j in range(3):
            m = m @ rz(-bends[j]) if f < 4 else m @ rx(-bends[j]); th = THICKS[f] * TAPER[j] * S; a = m @ aim(d)
            add(a, *box((-th / 2, -lens[j], -th / 2), (th / 2, 0, th / 2)), TINT['skin'])
            part(a @ sc((th / .018, lens[j] / .035, th / .018)), 'glove_%s_%s' % (fam, 'tip' if j == 2 else 'seg')); m = m @ tr(d * lens[j])
    return out


def shot(geo, path, px=(420, 600)):
    s = bpy.context.scene
    for o in list(s.objects): bpy.data.objects.remove(o)
    s.render.engine = 'BLENDER_WORKBENCH'; sh = s.display.shading; sh.light = 'STUDIO'; sh.color_type = 'VERTEX'; sh.show_cavity = True; sh.cavity_type = 'BOTH'; sh.show_shadows = False
    if s.world is None: s.world = bpy.data.worlds.new('w')
    s.world.color = (.50, .47, .43); s.view_settings.view_transform = 'Standard'
    V = []; T = []; C = []; n = 0
    for W, t, c in geo: V.append(W[:, [0, 2, 1]]); T.append(t[:, [0, 2, 1]] + n); C.append(np.asarray(c).reshape(-1, 3, 3)[:, [0, 2, 1]].reshape(-1, 3)); n += len(W)
    me = bpy.data.meshes.new('m'); me.from_pydata(np.concatenate(V).tolist(), [], np.concatenate(T).tolist()); me.update(); a = me.color_attributes.new('Col', 'FLOAT_COLOR', 'CORNER'); c = np.ones((len(me.loops), 4)); c[:, :3] = np.concatenate(C); a.data.foreach_set('color', c.astype(np.float32).ravel())
    s.collection.objects.link(bpy.data.objects.new('m', me)); cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); s.collection.objects.link(cam); s.camera = cam; cam.data.type = 'ORTHO'; cam.data.ortho_scale = .34
    d = Vector((1, .42, .25)).normalized(); up = Vector((0, 0, -1)); x = up.cross(d).normalized(); y = d.cross(x); c0 = Vector((0, 0, -.305))
    cam.matrix_world = Matrix(((x.x, y.x, d.x, c0.x + d.x * 5), (x.y, y.y, d.y, c0.y + d.y * 5), (x.z, y.z, d.z, c0.z + d.z * 5), (0, 0, 0, 1)))
    s.render.resolution_x, s.render.resolution_y = px; s.render.filepath = path; bpy.ops.render.render(write_still=True)


if __name__ == '__main__':
    args = sys.argv[sys.argv.index('--') + 1:]; kit, pics = args[0], args[1]; gems = int(args[2]) if len(args) > 2 else 0; os.makedirs(pics, exist_ok=True)
    for i, fam in enumerate(('ember', 'storm', 'void', 'glass')):
        for pose in ('palm', 'spread', 'fist'): shot(scene(kit, fam, pose, (gems + i) % 6 if gems else 0), os.path.join(pics, 'glove_%s_%s.png' % (fam, pose)))
