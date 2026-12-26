"""Proof pictures of the forged gauntlets (called by hand_forge.py): the four families from 4 m behind at the size of the
game's camera, once plain black on grey and once in colour, and close views from behind, outside and above. The arm is a
plain stand-in (sleeve, hand, straight fingers, no thumb plates); the parts hang by the numbers of LookGloveRules."""
import bpy, math
import numpy as np
from mathutils import Vector
import hand_gloves as hg
from hand_gloves import L, A, U, KNUCKLE, SEG, THICK, back
fore = lambda *a, **k: hg.fore(*a, **k)
import sys
hf = sys.modules["__main__"] if hasattr(sys.modules["__main__"], "SEATS") else __import__("hand_forge")

STEEL = {'ember': (.20, .10, .08), 'storm': (.10, .22, .24), 'void': (.10, .075, .16), 'glass': (.14, .22, .32)}
LIGHT = {'ember': (1., .42, .06), 'storm': (.15, .92, 1.), 'void': (.62, .22, 1.), 'glass': (.55, .85, 1.)}
SLOT = {'ember': (.50, .09, .04), 'hot': (1., .42, .06), 'storm': (.22, .70, .72), 'spark': (.15, .92, 1.), 'void': (.07, .04, .14), 'voidlit': (.62, .22, 1.),
        'glass': (.50, .78, .95), 'ice': (.42, .72, .98), 'crack': (.75, .95, 1.)}
BODY = (.13, .13, .14)
LOD = 0                                  # which level of detail the parts are shown at
FOV = 60.


class Scene:
    def __init__(s): s.V = []; s.T = []; s.C = []; s.n = 0
    def add(s, V, T, C):
        V = np.asarray(V, float); s.V.append(V); s.T.append(np.asarray(T, int) + s.n); s.C.append(np.asarray(C, float)); s.n += len(V)
    def box(s, lo, hi, col=BODY):
        lo = np.asarray(lo, float); hi = np.asarray(hi, float); V = np.array([[(lo, hi)[i][0], (lo, hi)[j][1], (lo, hi)[k][2]] for i in (0, 1) for j in (0, 1) for k in (0, 1)])
        T = [(0, 1, 3), (0, 3, 2), (4, 6, 7), (4, 7, 5), (0, 4, 5), (0, 5, 1), (2, 3, 7), (2, 7, 6), (0, 2, 6), (0, 6, 4), (1, 5, 7), (1, 7, 3)]
        s.add(V, T, np.tile(np.asarray(col, float), (12 * 3, 1)))
    def obox(s, P, col, flip=False):
        """a box from its eight corners in the order of box()"""
        T = [(0, 1, 3), (0, 3, 2), (4, 6, 7), (4, 7, 5), (0, 4, 5), (0, 5, 1), (2, 3, 7), (2, 7, 6), (0, 2, 6), (0, 6, 4), (1, 5, 7), (1, 7, 3)]
        s.add(P, [t[::-1] for t in T] if flip else T, np.tile(np.asarray(col, float), (36, 1)))
    def part(s, res, fam, place, lit=True):
        """place: arm coordinates (a, b, t) of the part's points to the world"""
        V, T, N, C, sl, names, uv = res[min(LOD, len(res) - 1)]; arm = np.stack([-V[:, 2], V[:, 0], V[:, 1]], 1); W = place(arm); base = []
        for n in names:
            if n == 'steel': base.append(STEEL[fam])
            elif n == 'rim': base.append(tuple(min(1., c * 2.1 + .05) for c in STEEL[fam]))
            elif n in ('gap', 'gem', 'gap0', 'gap1', 'gap2'): base.append(LIGHT[fam] if lit else tuple(c * .35 for c in STEEL[fam]))
            else: base.append(SLOT.get(n, (.6, .6, .6)))
        base = np.array(base)[sl]; dark = np.array([n in ('steel', 'rim') for n in names])[sl]
        c = np.repeat(base, 3, 0) * np.where(np.repeat(dark, 3)[:, None], (C.reshape(-1, 4)[:, :1] ** 1.3) * (.75 + .5 * C.reshape(-1, 4)[:, 1:2]), .85 + .15 * C.reshape(-1, 4)[:, :1])
        s.add(W, T, c)
    def build(s, black):
        sc = bpy.context.scene
        for o in list(sc.objects): bpy.data.objects.remove(o)
        V = np.concatenate(s.V); T = np.concatenate(s.T); C = np.concatenate(s.C); me = bpy.data.meshes.new('proof'); me.from_pydata(V.tolist(), [], T.tolist()); me.update()
        a = me.color_attributes.new('Col', 'FLOAT_COLOR', 'CORNER'); c = np.ones((len(T) * 3, 4)); c[:, :3] = 0. if black else C; a.data.foreach_set('color', c.astype(np.float32).ravel())
        sc.collection.objects.link(bpy.data.objects.new('proof', me))
        sc.render.engine = 'BLENDER_WORKBENCH'; sh = sc.display.shading; sh.light = 'FLAT' if black else 'STUDIO'; sh.color_type = 'VERTEX'; sh.show_cavity = not black; sh.cavity_type = 'WORLD'; sh.show_shadows = not black
        sh.show_backface_culling = True
        if sc.world is None: sc.world = bpy.data.worlds.new('w')
        sc.world.color = (.5, .5, .5) if black else (.30, .31, .33); sc.view_settings.view_transform = 'Standard'


def arm(s, ALL, fam, E, side, mastery=3, core=3, rarity=3, bend=0.):
    """a forearm, a hand and the whole gauntlet; E the elbow in the world, side 1 right, -1 left, bend the elbow in degrees"""
    cb, sb = math.cos(math.radians(bend)), math.sin(math.radians(bend))
    def world(P): P = np.asarray(P, float).reshape(-1, 3); return np.stack([E[0] + side * P[:, 1], E[1] + P[:, 2] * cb + P[:, 0] * sb, E[2] + P[:, 2] * sb - P[:, 0] * cb], 1)
    def brick(lo, hi, col): s.obox(world([[(lo, hi)[i][0], (lo, hi)[j][1], (lo, hi)[k][2]] for i in (0, 1) for j in (0, 1) for k in (0, 1)]), col, side < 0)
    def put(name, place=lambda P: P, lit=True):
        if name not in ALL: return
        res = ALL[name] if side > 0 else [(r_[0], r_[1][:, ::-1]) + tuple(r_[2:]) for r_ in ALL[name]]
        s.part(res, fam, lambda P: world(place(P)), lit)
    xs = np.linspace(-.02, L, 9); an = np.linspace(0, 2 * math.pi, 17)[:-1]; R = [fore(x, a_)[0] for x in xs for a_ in an]; T = []
    for i in range(8):
        for j in range(16):
            q = (i * 16 + j, i * 16 + (j + 1) % 16, (i + 1) * 16 + (j + 1) % 16, (i + 1) * 16 + j); q = q if side < 0 else q[::-1]; T += [(q[0], q[1], q[2]), (q[0], q[2], q[3])]
    s.add(world(R), T, np.tile(BODY, (len(T) * 3, 1)))
    brick((L, -.012, -.046), (L + .10, .0135, .046), (.10, .08, .07))
    put('glove_%s_cuff' % fam); put('glove_%s_crest' % fam); put('glove_%s_back' % fam, lambda P: P + A(L, 0, 0))
    hp = back(hf.HEART_A, 0, hf.hand_top(hf.HEART_A) + .0024)[0] + A(L, 0, 0); k = (.56, .67, .78, .89, 1.)[core - 1]; put('glove_%s_heart' % fam, lambda P: hp + P * k)
    if rarity: put('glove_gems_%d' % rarity); put('glove_gems_%d_hand' % rarity, lambda P: P + A(L, 0, 0))
    for i, x in enumerate(hf.STUD_X):
        p, n = fore(L * x, hf.SA, hf.SEATS[fam][i]); t2 = np.cross(A(1, 0, 0), n)
        put('glove_stud', lambda P, p=p, n=n, t2=t2: p + P[:, :1] * A(1, 0, 0) + P[:, 1:2] * n + P[:, 2:3] * t2, i < mastery)
    p, n = fore(L * hf.CORE_X, hf.SA, hf.CORE[fam]); t2 = np.cross(A(1, 0, 0), n); put('glove_%s_heart' % fam, lambda P, p=p, n=n, t2=t2: p + (P[:, :1] * A(1, 0, 0) + P[:, 1:2] * n + P[:, 2:3] * t2) * k * 1.3)
    FL = (.072, .08, .076, .06); TH = (.017, .018, .017, .015); TA = (1., .92, .85); SH = (.44, .32, .24)
    for fi in range(4):
        a0 = L + .096 * 1.03
        for j in range(3):
            ln = FL[fi] * 1.03 * SH[j]; th = TH[fi] * TA[j] * 1.03; al = ln / SEG * 1.02 * (1.5 if j == 2 else 1.); ac = th / THICK * 1.22
            brick((a0, .004 - th / 2, KNUCKLE[fi] - th / 2), (a0 + ln * (1.3 if j == 2 else 1.), .004 + th / 2, KNUCKLE[fi] + th / 2), (.10, .08, .07))
            put('glove_%s_%s' % (fam, 'tip' if j == 2 else 'seg'), lambda P, a0=a0, al=al, ac=ac, fi=fi: np.stack([a0 + P[:, 0] * al, .004 + P[:, 1] * ac, KNUCKLE[fi] + P[:, 2] * ac], 1))
            a0 += ln


def man(s, ALL, fam, x, bend=0., y=0.):
    s.box((x - .20, y - .12, .95), (x + .20, y + .12, 1.50)); s.box((x - .10, y - .11, 1.55), (x + .10, y + .11, 1.80)); s.box((x - .05, y - .05, 1.48), (x + .05, y + .05, 1.56))
    for q in (-1, 1):
        s.box((x + q * .11 - .085, y - .10, .0), (x + q * .11 + .085, y + .10, .96)); s.box((x + q * .27 - .062, y - .065, 1.13), (x + q * .27 + .062, y + .065, 1.47))
        arm(s, ALL, fam, A(x + q * .27, y, 1.15), q, bend=bend)


def shoot(path, at, d, w, h, ortho=None, far=4.):
    sc = bpy.context.scene; cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam; d = Vector(d).normalized()
    if ortho: cam.data.type = 'ORTHO'; cam.data.ortho_scale = ortho; cam.location = Vector(at) + d * 20
    else: cam.data.sensor_fit = 'VERTICAL'; cam.data.angle_y = math.radians(FOV); cam.location = Vector(at) + d * far
    cam.data.clip_start = .05; cam.data.clip_end = 100; cam.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler()
    sc.render.resolution_x = w; sc.render.resolution_y = h; sc.render.resolution_percentage = 100; sc.render.filepath = path; bpy.ops.render.render(write_still=True); print('PROOF', path, flush=True)


def run(ALL, fams, pics):
    import os
    os.makedirs(pics, exist_ok=True)
    s = Scene(); s.box((-6, -3, -.02), (6, 8, 0), (.42, .40, .37)); d = np.array((.80, .52, .22)); r = U(np.cross(-d, (0, 0, 1)))       # forearms raised, seen from his right and a little from the front, 2.6 m away
    for i, fam in enumerate(fams): c = r * (i - (len(fams) - 1) / 2) * .80; man(s, ALL, fam, c[0], 100., c[1])
    s.build(False); shoot(os.path.join(pics, 'posed_colour.png'), (0, .15, 1.18), d, 1920, 1080, far=2.6)
    for fam in fams:        # mastery 1 to 5 and core 1 to 5 side by side, seen from where the studs look
        s = Scene(); d = (.64, -.77, .30); r = U(np.cross(-np.array(d), (0, 0, 1)))
        for i in range(5): arm(s, ALL, fam, r * (i - 2) * .34 + A(0, 0, .22), 1, mastery=i + 1, core=i + 1, rarity=0)
        s.build(False); shoot(os.path.join(pics, 'levels_%s.png' % fam), (0, 0, 0), d, 1920, 800, 1.72)
    for black in (True, False):
        s = Scene()
        if not black: s.box((-6, -1, -.02), (6, 8, 0), (.42, .40, .37))
        for i, fam in enumerate(fams): man(s, ALL, fam, (i - (len(fams) - 1) / 2) * .95)
        s.build(black); shoot(os.path.join(pics, 'behind_4m_%s.png' % ('black' if black else 'colour')), (0, 0, 1.12), (0, -1, .16), 1920, 1080)
    for name, d in (('behind', (0, -1, 0)), ('outside', (1, 0, 0)), ('above', (.50, -.60, .62))):
        for black in (True, False):
            s = Scene(); dv = np.array(d, float); r = U(np.cross(-dv, (0, 0, 1)))
            for i, fam in enumerate(fams): arm(s, ALL, fam, r * (i - (len(fams) - 1) / 2) * .42 + A(0, 0, .22), 1, mastery=3, core=i + 2 if name != 'behind' else 3)
            s.build(black); shoot(os.path.join(pics, 'close_%s_%s.png' % (name, 'black' if black else 'colour')), (0, 0, 0), d, 1920, 800, 1.72)
    global LOD
    for LOD in (1, 2):      # the two lower levels of detail, as the game shows them from further away
        s = Scene(); r = A(1, 0, 0)
        for i, fam in enumerate(fams): arm(s, ALL, fam, r * (i - (len(fams) - 1) / 2) * .42 + A(0, 0, .22), 1)
        s.build(False); shoot(os.path.join(pics, 'close_behind_lod%d.png' % LOD), (0, 0, 0), (.25, -1, .2), 1920, 800, 1.72)
    LOD = 0
