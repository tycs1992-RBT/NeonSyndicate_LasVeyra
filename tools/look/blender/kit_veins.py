"""The veins of crystal that grow down through the open storeys of the city's towers, one shape for every family. Run in Blender:
  blender -b --factory-startup -t 4 -P kit_veins.py -- <Resources/Look/Kit or -> [+sheet <picture.jpg>]
Parts vein_<family>: one storey, 1 high and in units of the storey's width (part spire_bay: free inside to .25 from the middle, the
vault ring at .872 lets .075 through). It starts below the floor and ends above the ring, so storeys grow into each other.
Parts veintip_<family>: the lowest storey, the vein ends in a point that hangs free at about .30.
Near level under 330 triangles, far level under 90. Corner alpha: the body holds one value, so the light runs through all storeys."""
import bpy, sys, os, math, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import kitlib
import kit_landmarks as KL
from kit_landmarks import B, unit, grow

BODY = .46


def limb(b, p0, p1, r0, r1, sides=6, wide=1.05, thin=.92, rot=0., tl=2.2, keep=1, a=(BODY, BODY), tip='point'):
    grow(b, p0, p1, r0, r1, keep=keep, sides=sides, wide=wide, thin=thin, rot=rot, a0=a[0], a1=a[1], tl=tl, tip=tip)


def out(b, z, q, lift, L, r, sides=5, wide=1.2, thin=.7, keep=0, rot=0., start=.05, tl=2.4):
    """a smaller crystal that leaves the vein sideways"""
    d = unit([math.cos(q), math.sin(q), lift]); p = np.array([math.cos(q) * start, math.sin(q) * start, z])
    grow(b, p, p + d * L * .68, r, r * .78, keep=keep, sides=sides, wide=wide, thin=thin, rot=rot, a0=BODY, a1=.95, tl=tl)


def ember(b, tip):
    if tip:
        limb(b, (0, 0, 1.03), (.012, 0, .52), .066, .092, 6, 1.1, .9, .2, 1.9); limb(b, (.05, .02, .74), (.075, .03, .50), .046, .040, 5, keep=1, rot=1., tl=2.2); limb(b, (-.05, -.03, .80), (-.09, -.045, .60), .044, .036, 5, keep=0, rot=2., tl=2.2)
        for i in range(4): out(b, .80 - i * .07, i * 1.7 + .4, -.5 if i % 2 else .3, .20, .036, wide=1.4, thin=.6, keep=1 if i == 0 else 0, rot=i)
        return
    limb(b, (0, 0, -.05), (.014, 0, .50), .062, .098, 6, 1.1, .9, .2, 1.6); limb(b, (.008, .006, .40), (0, 0, .93), .090, .060, 6, 1.05, .92, .75, 2.0)
    for i in range(6): out(b, .30 + i * .075, i * 1.9 + .3, (.6, -.3, .9, .1, .7, -.2)[i], (.20, .17, .22, .18, .16, .15)[i], .038, wide=1.45, thin=.60, keep=1 if i in (0, 2) else 0, rot=i)


def storm(b, tip):
    if tip:
        limb(b, (0, 0, 1.03), (-.018, .010, .42), .058, .060, 6, rot=.1, tl=3.2); limb(b, (.03, 0, .86), (.070, -.02, .58), .036, .030, 5, keep=1, rot=1., tl=3.2)
        out(b, .74, 2.6, -1.2, .24, .026, keep=1, tl=3.2); out(b, .64, 5.1, -1.5, .20, .022, keep=0, tl=3.2); return
    limb(b, (0, 0, -.05), (.030, .012, .56), .056, .066, 6, rot=.1, tl=2.4); limb(b, (.024, .010, .44), (0, 0, .94), .062, .054, 6, rot=.6, tl=2.4)
    for i, (z, q, lift, L) in enumerate(((.30, .4, 1.5, .27), (.44, 3.5, 1.9, .29), (.22, 2.2, -1.3, .20), (.56, 5.3, 1.4, .23), (.66, 1.5, 1.9, .20))): out(b, z, q, lift, L, .027, keep=1 if i < 2 else 0, rot=i, tl=3.2)


def cube(b, c, r, h, turn, keep):
    if b.lod > keep: return
    c = np.asarray(c, float); an = turn + np.arange(4) * math.pi / 2; k = r * math.sqrt(2.); tone = b.g.random()
    T = [c + np.array([math.cos(w) * k, math.sin(w) * k, h * .5]) for w in an]; U = [c + np.array([math.cos(w) * k, math.sin(w) * k, -h * .5]) for w in an]
    for j in range(4):
        m = (j + 1) % 4; b.facet([U[j], U[m], T[m], T[j]], [BODY, BODY, .62, .62], (tone + j * .23) % 1, c, 'crystal')
    b.facet(T, [.72] * 4, (tone + .4) % 1, c, 'crystal'); b.facet(U, [BODY] * 4, (tone + .7) % 1, c, 'crystal', bevel=False)


def void(b, tip):
    if tip:
        limb(b, (0, 0, 1.03), (0, 0, .50), .052, .064, 4, 1, 1, math.pi / 4, 1.7)
        for i, (z, q, o, r, h) in enumerate(((.90, .6, .050, .052, .14), (.76, 3.2, .060, .046, .13), (.64, 1.6, .056, .036, .10), (.56, 4.6, .050, .028, .08))): cube(b, (math.cos(q) * o, math.sin(q) * o, z), r, h, i * .5, 1 if i < 2 else 0)
        return
    limb(b, (0, 0, -.05), (0, 0, .93), .054, .050, 4, 1, 1, math.pi / 4, 1.7)
    for i, (z, q, o, r, h) in enumerate(((.16, .5, .060, .050, .15), (.30, 2.7, .070, .060, .18), (.45, 4.8, .064, .066, .17), (.58, 1.3, .072, .052, .15), (.70, 3.5, .058, .044, .13), (.38, 5.7, .110, .030, .08), (.52, 3.0, .118, .028, .07))):
        cube(b, (math.cos(q) * o, math.sin(q) * o, z), r, h, .2 + i * .45, 1 if i in (1, 2, 3) else 0)


def glass(b, tip):
    if tip:
        limb(b, (0, 0, 1.03), (0, 0, .48), .064, .074, 4, 1.5, .55, math.pi / 4, 2.8)
        for i, s in enumerate((1, -1, 1)): out(b, .84 - .08 * i, (0, math.pi, .5)[i], -1.6 + .3 * i, .28 - .04 * i, .040, 4, 1.5, .34, 1 if i < 2 else 0, math.pi / 4, .045, 2.8)
        return
    limb(b, (0, 0, -.05), (.010, 0, .54), .062, .080, 4, 1.45, .58, math.pi / 4, 2.2); limb(b, (0, 0, .40), (0, 0, .94), .076, .056, 4, .70, 1.30, math.pi / 4, 2.2)
    for i, (z, q, lift, L) in enumerate(((.26, 0, 1.6, .30), (.30, math.pi, 1.8, .27), (.50, 1.6, 1.7, .26), (.54, 4.7, 1.9, .23), (.20, 2.4, -1.4, .18))): out(b, z, q, lift, L, .040, 4, 1.5, .34, 1 if i < 2 else 0, math.pi / 4, .050, 2.8)


MAKE = {'ember': ember, 'storm': storm, 'void': void, 'glass': glass}


def build(name, tip):
    KL.EDGE = .010; res = []
    for lod in (0, 1):
        b = B(lod, sum(map(ord, name)) + tip); b.slots = ['crystal', 'stone']; MAKE[name](b, tip); V, T, C, sm, sl, U = b.arrays()
        e = np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]]); ok = np.linalg.norm(e, axis=1) > 1e-10; T, sm, sl = T[ok], sm[ok], sl[ok]
        N, fn = kitlib._corner(V, T, sm); Cc = C[T].copy(); ao, _ = kitlib.bake(V, T, N, .20, 16 if lod == 0 else 10, False); Cc[..., 0] = .40 + .60 * ao
        res.append((V, T, N, Cc, sl, b.slots, U))
    V = res[0][0]; a = res[0][3][..., 3]; rad = np.hypot(V[:, 0], V[:, 1]); ring = rad[abs(V[:, 2] - .872) < .05]
    print('VEIN', name, 'tip' if tip else '', 'tris', len(res[0][1]), '/', len(res[1][1]), 'z', round(V[:, 2].min(), 2), round(V[:, 2].max(), 2), 'reach', round(rad.max(), 3), 'at the ring', round(float(ring.max()), 3) if len(ring) else '-', 'alpha', round(float(a.min()), 3), round(float(a.max()), 3), flush=True)
    return res


def sheet(parts, out_):
    import kit_crowns as KC
    shots = []; size = (1500, 760)
    for mode, sky in (('day', (.50, .66, .88)), ('night', (.020, .024, .060))):
        sc, cam = KL.scene(mode, sky)
        for i, n in enumerate(MAKE):
            for lod in (0, 1):
                for k in range(3):
                    V, T, N, C, sl, names, uv = parts[('vein_' if k else 'veintip_') + n][lod]; key = '_tmp'; KL.SPEC[key] = (6., 1., 1.); KL.LOOK[key] = KC.LOOKS['crown_' + n]; KL.ROCK[key] = (.3, .28, .27); KL.CRUST = .001
                    KL.mesh_of(key, [(V, T, N, C, sl, names, uv)] * 2, 0, mode, (-17.5 + i * 10. + lod * 4.6, 0, k * 6.), .5, (0, -22., 9.))
        KL.look_at(cam, (0, -42., 9.), (0, 0, 9.)); cam.data.type = 'PERSP'; cam.data.sensor_fit = 'VERTICAL'; cam.data.angle = math.radians(27)
        sc.render.resolution_x, sc.render.resolution_y = size; sc.render.resolution_percentage = 100; f = os.path.join(bpy.app.tempdir, 'vein.png'); sc.render.filepath = f
        bpy.ops.render.render(write_still=True); im = bpy.data.images.load(f); shots.append(np.array(im.pixels[:], np.float32).reshape(size[1], size[0], 4)[::-1, :, :3].copy()); bpy.data.images.remove(im)
    f = os.path.join(bpy.app.tempdir, 'vein_sheet.png'); KL.save(np.concatenate(shots, 0), f); im = bpy.data.images.load(f); s2 = bpy.context.scene
    s2.render.image_settings.file_format = 'JPEG'; s2.render.image_settings.quality = 90; im.save_render(out_, scene=s2); print('SHEET', out_, flush=True)


if __name__ == '__main__':
    a = sys.argv[sys.argv.index('--') + 1:]; out_ = a[0]; parts = {}
    for n in MAKE:
        for tip in (0, 1):
            p = ('veintip_' if tip else 'vein_') + n; parts[p] = build(n, tip)
            if out_ != '-':
                os.makedirs(out_, exist_ok=True); f = os.path.join(out_, p + '.bytes'); kitlib.write(f, parts[p]); print('KIT', p, 'kb', round(os.path.getsize(f) / 1024., 1), flush=True)
    if '+sheet' in a: o = a[a.index('+sheet') + 1]; os.makedirs(os.path.dirname(o), exist_ok=True); sheet(parts, o)
