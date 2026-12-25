"""The crystals that hang in the crowns of the city's towers, one for every family. Run inside Blender:
  blender -b --factory-startup -t 4 -P kit_crowns.py -- <Resources/Look/Kit or -> [+sheet <picture.jpg>]
Parts crown_ember, crown_storm, crown_void, crown_glass, and sign_ember, sign_storm, sign_void, sign_glass for the signs in the
sky over the hidden places: one unit tall, z up, the lowest point at 0, hanging free in the air,
so every crystal ends in a point above and below and has no foot of rock. A sign is seen from a kilometre away: few, large faces. Near level under 420 triangles, far level under 90.
Crystal corners: A 0.75 at the lower end to 1 at the tips. Every face looks outward (counted below by script).
The game hangs them with LookFarLights (Core/Look/LookFarLights.cs) between the flying ribs of part spire_top."""
import bpy, sys, os, math, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import kitlib
import kit_landmarks as KL
from kit_landmarks import B, unit, grow

MID = np.array([0, 0, .5])


def twin(b, at, d, up, down, r, sides=6, wide=1.12, thin=.84, rot=0., tl=2.2, keep=1, a=(.35, 1.), tail=.86):
    """a crystal with a point at both ends: two halves that share their widest ring; the lower half is the slimmer one"""
    at = np.asarray(at, float); d = unit(d)
    h = np.array([0, 1., 0]) if abs(d[1]) < .9 else np.array([1., 0, 0])
    tu = up - r * tail * tl * max(wide, thin) ** .5; td = down - r * tail * tl * max(wide, thin) ** .5
    grow(b, at, at + d * tu, r, r * tail, keep=keep, sides=sides, wide=wide, thin=thin, rot=rot, a0=a[0], a1=a[1], tl=tl, hint=h)
    # the lower half looks the other way round its axis, so its ring is turned to match (same corners, no gap)
    grow(b, at, at - d * td, r, r * tail, keep=keep, sides=sides, wide=wide, thin=thin, rot=-rot, a0=a[0], a1=.15, tl=tl, hint=h)


def ember(b):
    """a jagged heart: one stout crystal and rough plates that burst out of its waist"""
    twin(b, MID, (.03, .02, 1), .50, .50, .112, 6, 1.10, .88, .2, 2.0)
    for i in range(7):
        q = i * 2 * math.pi / 7 + .3; lift = (.55, -.45, .15, .75, -.7, .35, -.1)[i]; d = unit([math.cos(q), math.sin(q), lift]); L = (.36, .28, .40, .33, .30, .37, .30)[i]
        p = MID + np.array([math.cos(q), math.sin(q), 0]) * .07 + np.array([0, 0, lift * .10])
        grow(b, p, p + d * L * .60, .074, .056, sides=5, wide=1.4, thin=.62, rot=i, a0=.4, a1=1., tl=2.0, keep=1 if i % 2 == 0 else 0)


def storm(b):
    """a forked bolt: a slim upright crystal, broken once to the side, with two forks above and one below"""
    twin(b, MID + [.03, 0, .06], (.10, 0, 1), .44, .30, .098, 6, 1.10, .82, .1, 2.6)
    twin(b, MID + [-.07, .01, -.12], (-.10, .05, 1), .30, .38, .082, 6, 1.10, .82, .5, 2.6)
    for i, (z, q, L, lift) in enumerate(((.16, .2, .30, 1.0), (.08, 3.4, .26, 1.25), (-.16, 1.9, .24, -1.1), (.02, 5.0, .18, .7))):
        d = unit([math.cos(q), math.sin(q), lift]); p = MID + [0, 0, z]
        grow(b, p, p + d * L * .66, .046, .034, sides=5, rot=i, a0=.5, a1=1., tl=3., keep=1 if i < 3 else 0)


def void(b):
    """grown cubes round an upright square core, each a little turned: the stepped language of the family"""
    twin(b, MID, (.02, 0, 1), .50, .50, .105, 4, 1.05, 1.05, math.pi / 4, 1.9)
    for i, (q, z, o, r, h, t) in enumerate(((.4, .06, .115, .100, .240, .35), (2.5, -.07, .125, .092, .200, .60), (4.4, .15, .110, .078, .170, .15), (3.3, .235, .070, .066, .150, .80),
                                            (5.6, -.16, .100, .070, .150, .45), (1.4, -.235, .070, .058, .120, .20), (1.2, .27, .080, .046, .100, .95))):
        if b.lod > 0 and i > 3: continue
        c = MID + np.array([math.cos(q) * o, math.sin(q) * o, z]); an = t + np.arange(4) * math.pi / 2; k = r * math.sqrt(2.)
        T = [c + np.array([math.cos(w) * k, math.sin(w) * k, h * .5]) for w in an]; U = [c + np.array([math.cos(w) * k, math.sin(w) * k, -h * .5]) for w in an]; tone = b.g.random()
        for j in range(4):
            m = (j + 1) % 4; b.facet([U[j], U[m], T[m], T[j]], [.45, .45, .80, .80], (tone + j * .23) % 1, c, 'crystal')
        b.facet(T, [.9] * 4, (tone + .4) % 1, c, 'crystal'); b.facet(U, [.40] * 4, (tone + .7) % 1, c, 'crystal', bevel=False)


def glass(b):
    """a fan of thin clear blades that open round one tall blade"""
    twin(b, MID, (0, 0, 1), .50, .46, .118, 4, 1.45, .34, math.pi / 4, 2.8)
    for i in range(6):
        s = 1 if i % 2 == 0 else -1; k = i // 2; q = (.42, .80, 1.22)[k] * s; L = (.42, .34, .25)[k]; d = unit([math.sin(q), (.16, -.20, .10)[k] * s, math.cos(q)])
        p = MID + [0, 0, -.16 - .03 * k]
        grow(b, p, p + d * L * .72, .072 - .010 * k, .054 - .008 * k, sides=4, wide=1.5, thin=.32, rot=math.pi / 4, a0=.4, a1=1., tl=2.6, keep=1 if k < 2 else 0)


# In a sign the light sits in the waist: corners there carry the middle of the scale, and both ends run away from it.
WAIST = (.5, 1., 0.)


def great(b, at, d, up, down, r, sides=6, wide=1.12, thin=.84, rot=0., tl=2.2, keep=1):
    """a double pointed crystal of a sign: dark at both ends, lit in the waist"""
    at = np.asarray(at, float); d = unit(d); h = np.array([0, 1., 0]) if abs(d[1]) < .9 else np.array([1., 0, 0]); m = max(wide, thin) ** .5
    grow(b, at, at + d * (up - r * .84 * tl * m), r, r * .84, keep=keep, sides=sides, wide=wide, thin=thin, rot=rot, a0=WAIST[0], a1=WAIST[1], tl=tl, hint=h)
    grow(b, at, at - d * (down - r * .72 * tl * 1.25 * m), r, r * .72, keep=keep, sides=sides, wide=wide, thin=thin, rot=-rot, a0=WAIST[0], a1=WAIST[2], tl=tl * 1.25, hint=h)


def sign_ember(b):
    """a flame of garnet: one stout crystal, four blades that sweep up from its waist, two short ones below"""
    great(b, MID + [0, 0, -.06], (.02, .01, 1), .56, .44, .125, 6, 1.12, .86, .2, 1.9)
    for i in range(4):
        q = i * math.pi / 2 + .5 + .18 * (i % 2); lift = (1.25, 1.7, 1.05, 1.9)[i]; d = unit([math.cos(q), math.sin(q), lift]); L = (.40, .46, .34, .42)[i]
        great(b, MID + np.array([math.cos(q) * .105, math.sin(q) * .105, -.05 + .03 * (i % 2)]), d, L, L * .42, .066, 5, 1.25, .70, i, 2.1)
    for i in range(2):
        q = i * math.pi + 1.3; d = unit([math.cos(q), math.sin(q), -.9]); great(b, MID + np.array([math.cos(q) * .07, math.sin(q) * .07, -.10]), d, .26, .12, .052, 5, 1.2, .72, i, 2.1, 0)


def sign_storm(b):
    """a bolt that branches: a slim crystal, two more grown out of it to the left and right, each a step further"""
    great(b, MID + [0, 0, .02], (.05, 0, 1), .48, .48, .085, 6, 1.12, .80, .1, 3.0)
    for i, (x, y, z, lean, up, down, r) in enumerate(((.115, .02, .10, .62, .30, .20, .055), (-.115, -.02, -.04, -.58, .34, .22, .060), (.03, .10, -.20, .35, .20, .22, .045), (-.05, -.09, .22, -.30, .20, .14, .040))):
        great(b, MID + [x, y, z], (lean, y * 2., 1), up, down, r, 5, 1.1, .82, i, 3.0, 1 if i < 2 else 0)


def sign_void(b):
    """a broken obelisk: one tall four sided stone and three that stand beside it, each a step up or down"""
    great(b, MID, (0, 0, 1), .50, .50, .128, 4, 1.04, .96, math.pi / 4 + .12, 1.5)
    for i, (q, o, z, up, down, r) in enumerate(((.55, .185, -.10, .27, .25, .080), (2.75, .175, .10, .26, .22, .070), (4.60, .180, -.02, .17, .20, .060))):
        great(b, MID + np.array([math.cos(q) * o, math.sin(q) * o, z]), (.03 * math.cos(q), .03 * math.sin(q), 1), up, down, r, 4, 1.03, .97, math.pi / 4 + .12 + q * .13, 1.5)


def sign_glass(b):
    """three clear blades side by side, the middle one the tallest, and two thin ones that open below"""
    great(b, MID, (0, 0, 1), .50, .50, .135, 4, 1.35, .40, math.pi / 4, 2.4)
    for i, s in enumerate((1, -1)):
        great(b, MID + [.15 * s, .02 * s, -.05], (.26 * s, .05 * s, 1), .36 - .05 * i, .28, .088, 4, 1.35, .40, math.pi / 4, 2.4)
        great(b, MID + [.10 * s, -.05 * s, -.16], (.62 * s, -.10, -1), .24, .12, .055, 4, 1.35, .42, math.pi / 4, 2.4, 0)


MAKE = {'crown_ember': ember, 'crown_storm': storm, 'crown_void': void, 'crown_glass': glass, 'sign_ember': sign_ember, 'sign_storm': sign_storm, 'sign_void': sign_void, 'sign_glass': sign_glass}
LOOKS = {'crown_ember': KL.LOOK['emberbloom'], 'crown_glass': ((.14, .40, .82), (.02, .06, .20), (.30, .68, 1.0), (.62, .85, 1.), .40, .50),
         'crown_storm': ((.04, .46, .44), (.01, .10, .12), (.10, .80, .74), (.40, .95, .90), .40, .50), 'crown_void': ((.20, .08, .42), (.03, .02, .08), (.42, .16, .92), (.62, .42, 1.), .40, .50)}


def build(name):
    KL.EDGE = .012 if name.startswith('crown') else .007; res = []; wrong = 0
    for lod in (0, 1):
        b = B(lod, sum(map(ord, name))); b.slots = ['crystal', 'stone']; MAKE[name](b); V, T, C, sm, sl, U = b.arrays()
        # exactly one unit tall and hung over its own foot point
        lo, hi = V[:, 2].min(), V[:, 2].max()
        if lod == 0: shift, size = lo, hi - lo
        V = V.copy(); V[:, 2] -= shift; V /= size
        e = np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]]); ok = np.linalg.norm(e, axis=1) > 1e-10; T, sm, sl = T[ok], sm[ok], sl[ok]
        N, fn = kitlib._corner(V, T, sm); Cc = C[T].copy(); ao, _ = kitlib.bake(V, T, N, .30, 16 if lod == 0 else 10, False); Cc[..., 0] = .34 + .66 * ao
        res.append((V, T, N, Cc, sl, b.slots, U))
    V, T = res[0][0], res[0][1]; a = res[0][3][..., 3]
    print('CROWN', name, 'tris', len(T), '/', len(res[1][1]), 'lo', V.min(0).round(2), 'hi', V.max(0).round(2), 'alpha', round(float(a.min()), 3), round(float(a.max()), 3), flush=True)
    return res


LOOKS.update({'sign_' + n[6:]: v for n, v in list(LOOKS.items())})


def sheet(parts, out):
    shots = []; size = (1400, 520)
    for mode, sky, ground in (('day', (.50, .66, .88), (.40, .37, .23)), ('night', (.020, .024, .060), (.030, .030, .050))):
        sc, cam = KL.scene(mode, sky)
        for i, n in enumerate(parts):
            for lod in (0, 1):
                V, T, N, C, sl, names, uv = parts[n][lod]; key = '_tmp'; KL.SPEC[key] = (6., 1., 1.); KL.LOOK[key] = LOOKS[n]; KL.ROCK[key] = (.3, .28, .27); KL.CRUST = .001
                KL.mesh_of(key, [(V, T, N, C, sl, names, uv)] * 2, 0, mode, (-18.5 + i * 10.6 + lod * 5., 0, 0), .5, (0, -22., 3.))
        KL.look_at(cam, (0, -23., 3.4), (0, 0, 3.)); cam.data.type = 'PERSP'; cam.data.sensor_fit = 'VERTICAL'; cam.data.angle = math.radians(38)
        sc.render.resolution_x, sc.render.resolution_y = size; sc.render.resolution_percentage = 100; f = os.path.join(bpy.app.tempdir, 'crown.png'); sc.render.filepath = f
        bpy.ops.render.render(write_still=True); im = bpy.data.images.load(f); shots.append(np.array(im.pixels[:], np.float32).reshape(size[1], size[0], 4)[::-1, :, :3].copy()); bpy.data.images.remove(im)
    f = os.path.join(bpy.app.tempdir, 'crown_sheet.png'); KL.save(np.concatenate(shots, 0), f); im = bpy.data.images.load(f); s2 = bpy.context.scene
    s2.render.image_settings.file_format = 'JPEG'; s2.render.image_settings.quality = 90; im.save_render(out, scene=s2); print('SHEET', out, flush=True)


if __name__ == '__main__':
    a = sys.argv[sys.argv.index('--') + 1:]; out = a[0]; parts = {}; want = [x for x in a if x in MAKE]
    for n in MAKE:
        if want and n not in want: continue
        parts[n] = build(n)
        if out != '-':
            os.makedirs(out, exist_ok=True); p = os.path.join(out, n + '.bytes'); kitlib.write(p, parts[n]); print('KIT', n, 'kb', round(os.path.getsize(p) / 1024., 1), flush=True)
    if '+sheet' in a: o = a[a.index('+sheet') + 1]; os.makedirs(os.path.dirname(o), exist_ok=True); sheet(parts, o)
