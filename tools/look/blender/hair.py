"""Look Revamp hair: thousands of fine strands laid along the locks of the player's sculpted hair.

blender --background --python hair.py -- <file.body> <out file.bytes> <preview folder>

The old hair is 27 thick locks whose texture runs from the root to the tip. So a line of equal u is one hair. This script
walks those lines over the surface, lifts them a little, lets them wave, stray and end at different lengths, and writes them
as thin ribbons with the skin weights of the lock under them. The old locks stay below as a darker filling.

The result (LKH1): bone names, then position, normal, direction, old uv, colour (r root 0 to tip 1, g one number per strand
or 0 for the filling, b shade, a across the ribbon), four bones with weights, and the triangles.
"""
import bpy, math, os, struct, sys, time
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from wardrobe import read, unit, edges, smooth, obj

A = sys.argv[sys.argv.index('--') + 1:]
rng = np.random.default_rng(17); SIZE = 1536; SPACE = .0017


def locks(V, F):
    """The loose pieces of the mesh, by triangle."""
    _, inv = np.unique(np.round(V * 20000).astype(int), axis=0, return_inverse=True); T = inv.ravel()[F]; n = T.max() + 1; lab = np.arange(n)
    while True:
        m = lab[T].min(1); new = lab.copy(); np.minimum.at(new, T.ravel(), np.repeat(m, 3)); new = new[new]
        if (new == lab).all(): return lab[T[:, 0]]
        lab = new


def chart(uv):
    """Which triangle and which place in it lies under each pixel of the piece's own map."""
    lo = np.floor(uv.min((0, 1))) - 1; w, h = (np.ceil(uv.max((0, 1))) + 2 - lo).astype(int); tri = np.full((w, h), -1); bar = np.zeros((w, h, 3))
    for j, (a, b, c) in enumerate(uv - lo):
        x0, y0 = np.floor(np.minimum(np.minimum(a, b), c)).astype(int); x1, y1 = np.ceil(np.maximum(np.maximum(a, b), c)).astype(int) + 1
        X, Y = np.meshgrid(np.arange(x0, x1) + .5, np.arange(y0, y1) + .5, indexing='ij'); d = (b[1] - c[1]) * (a[0] - c[0]) + (c[0] - b[0]) * (a[1] - c[1])
        if abs(d) < 1e-9: continue
        p = ((b[1] - c[1]) * (X - c[0]) + (c[0] - b[0]) * (Y - c[1])) / d; q = ((c[1] - a[1]) * (X - c[0]) + (a[0] - c[0]) * (Y - c[1])) / d; r = 1 - p - q; m = (p > -.02) & (q > -.02) & (r > -.02)
        tri[x0:x1, y0:y1][m] = j; bar[x0:x1, y0:y1][m] = np.stack([p, q, r], -1)[m]
    return lo, tri, bar


def main():
    t0 = time.time(); P = read(A[0]); h = [p for p in P if 'hair' in p['mat'].lower()][0]; V, N, UV, W, F = h['V'], unit(h['N']), h['UV'], h['W'], h['T'][0]
    # shade: how much sky each point of the old hair sees past the other locks and the body
    vs = []; fs = []; o = 0
    for p in P:
        if 'Mask' in p['name']: continue
        vs.append(p['V']); fs.append(p['T'][0] + o); o += len(p['V'])
    world = BVHTree.FromPolygons(np.concatenate(vs).tolist(), np.concatenate(fs).tolist()); k = np.arange(36) + .5; ph = np.arccos(1 - k / 36); th = np.pi * (1 + 5 ** .5) * k; H = np.stack([np.cos(th) * np.sin(ph), np.sin(th) * np.sin(ph), np.cos(ph)], 1)
    # the front and the back of a lock lie on the same place of the map: they are told apart by the way the map turns
    lab = locks(V, F); u = UV[F]; turn = (u[:, 1, 0] - u[:, 0, 0]) * (u[:, 2, 1] - u[:, 0, 1]) - (u[:, 2, 0] - u[:, 0, 0]) * (u[:, 1, 1] - u[:, 0, 1]); lab = lab * 2 + (turn < 0)
    ao = np.empty(len(V))
    for i in range(len(V)):
        up = np.array([0., 0, 1]) if abs(N[i, 2]) < .9 else np.array([1., 0, 0]); X = unit(np.cross(up, N[i])); Y = np.cross(N[i], X); s = 0.; p = Vector(V[i] + N[i] * .004)
        for d in H:
            q = world.ray_cast(p, Vector(d[0] * X + d[1] * Y + d[2] * N[i]), .10)[3]; s += 0 if q is None else 1 - q / .10 * .7
        ao[i] = 1 - s / 36
    ao = np.clip(smooth(ao[:, None], edges(F), 2)[:, 0] * 1.12, 0, 1); print('SHADE %.0f s' % (time.time() - t0))
    vmax = np.zeros(len(V)); out = dict(p=[], n=[], t=[], uv=[], c=[], w=[]); tri = []; count = 0; strands = 0; hidden = 0; skull = np.array([0, -.03, 1.70])
    under = dict(t=np.zeros(len(V)))
    for l in np.unique(lab):
        f = F[lab == l]; ids = np.unique(f); v0, v1 = UV[ids, 1].min(), UV[ids, 1].max(); under['t'][ids] = (v1 - UV[ids, 1]) / max(v1 - v0, 1e-6)
        # some locks lie across their map: the hair always runs along the long way of the lock, from its higher end
        lo, T, B = chart(UV[f] * SIZE); M = (V[f[np.maximum(T, 0)]] * B[..., None]).sum(2); ok = T >= 0; way = lambda ax: float(np.median([x for x in ((np.linalg.norm(np.diff(M, axis=ax), axis=2) * (ok[1:] & ok[:-1] if ax == 0 else ok[:, 1:] & ok[:, :-1])).sum(ax)) if x > .004] or [0])); down, across = way(1), way(0); flat = across > down
        uvl = UV[f][:, :, ::-1] if flat else UV[f]; long = UV[:, 0] if flat else UV[:, 1]; top = np.corrcoef(long[ids], V[ids, 2])[0, 1] >= 0; uvl = uvl if top else np.stack([uvl[:, :, 0], 1 - uvl[:, :, 1]], 2); long = long if top else 1 - long; v0, v1 = long[ids].min(), long[ids].max(); under['t'][ids] = (v1 - long[ids]) / max(v1 - v0, 1e-6)
        run = lambda a, b: np.stack([b if flat else a, a if flat else b], 1) if top else np.stack([1 - b if flat else a, a if flat else 1 - b], 1)
        lo, T, B = chart(uvl * SIZE); ok = T >= 0; made = strands; q = f[np.maximum(T, 0)]; mix = lambda a: (a[q] * B[..., None]).sum(2); M = mix(V); Q = mix(N); S = (ao[q] * B).sum(2)
        step = np.linalg.norm(M[1:] - M[:-1], axis=2); both = ok[1:] & ok[:-1]; wide = np.where(both.any(1), (step * both).sum(1) / np.maximum(both.sum(1), 1), 0); cum = np.concatenate([[0], np.cumsum(wide)]); n = int(cum[-1] / SPACE)
        for g in (np.arange(n) + rng.random(n)) * SPACE:
            i = int(np.searchsorted(cum, g)); i = min(max(i, 0), len(cum) - 1); col = ok[i]; e = np.flatnonzero(np.diff(np.concatenate([[0], col.astype(int), [0]])))
            for a, b in zip(e[::2], e[1::2]):
                if b - a < 10: continue
                y = np.arange(b - 1, a - 1, -1); path = M[i, y]; seg = np.linalg.norm(np.diff(path, axis=0), axis=1); s = np.concatenate([[0], np.cumsum(seg)]); L = s[-1]
                if L < .03: continue
                if S[i, y].mean() < .13: hidden += 1; continue
                r = rng.random(8); whole = r[0] < .6; s0 = L * r[1] * .02; s1 = L * (1 if whole else .72 + .28 * r[2]); ext = (.006 + .045 * r[2] ** 2) * min(1, L / .2) if whole else 0; m = int(np.clip(round((s1 + ext - s0) / .021), 5, 18)); at = np.linspace(s0, s1 + ext, m); u = np.minimum(at, L)
                lerp = lambda z: np.stack([np.interp(u, s, z[:, j]) for j in range(z.shape[1])], 1); p = lerp(path); nn = unit(lerp(Q[i, y])); tail = unit(path[-1] - path[np.searchsorted(s, max(0, L - .03))] + [0, 0, -.004]); over = (at - u)[:, None]; p = p + tail * over + np.array([0, 0, -1.]) * over ** 2 * 3.
                d = unit(np.gradient(p, axis=0)); side = unit(np.cross(d, nn)); x = (at - s0) / max(at[-1] - s0, 1e-6)
                lift = (.0010 + .0018 * r[3] if r[4] < .55 else .0025 + .003 * r[3] if r[4] < .9 else .0045 + .005 * r[3]) * (.55 + .45 * np.minimum(1, x * 3)) + abs(rng.normal()) * .0035 * x ** 2
                amp = .0006 + .0030 * r[5] ** 2; wavy = amp * np.sin(6.283 * (at / (.075 + .07 * r[6]) + r[7])) * np.clip(x * 3, 0, 1); p = p + nn * lift[:, None] + side * wavy[:, None]; d = unit(np.gradient(p, axis=0)); side = unit(np.cross(d, nn))
                tilt = rng.uniform(-.42, .42); face = side * math.cos(tilt) + nn * math.sin(tilt); size = rng.uniform(.0030, .0064) * np.minimum(1, .7 + x * 6) * (1 - np.clip((x - .5) / .5, 0, 1) ** 1.7 * .90)
                w = (W[q[i, y]] * B[i, y][:, :, None]).sum(1); w = np.stack([np.interp(u, s, w[:, j]) for j in range(w.shape[1])], 1); sh = np.interp(u, s, S[i, y]); vv = np.interp(u, s, (y + .5 + lo[1]) / SIZE); uu = (i + .5 + lo[0]) / SIZE
                ball = unit(p - skull); high = np.clip((p[:, 2:3] - 1.58) / .1, 0, 1) * .35; light = unit(nn * (1 - high) + ball * high); num = .02 + .98 * rng.random(); prog = np.clip((v1 - vv) / max(v1 - v0, 1e-6), 0, 1)
                for sgn, ac in ((-.5, 0.), (.5, 1.)):
                    out['p'].append(p + face * (size * sgn)[:, None]); out['n'].append(light); out['t'].append(d); out['uv'].append(run(np.full(m, uu), vv)); out['c'].append(np.stack([prog, np.full(m, num), np.clip(sh * (.86 + .30 * r[4]), 0, 1), np.full(m, ac)], 1)); out['w'].append(w)
                j = np.arange(m - 1) + count; tri.append(np.stack([j, j + 1, j + m], 1)); tri.append(np.stack([j + 1, j + m + 1, j + m], 1)); count += 2 * m; strands += 1
        print('LOCK %d triangles %d wide %.3f long %.3f across %.3f %s %s strands %d out %.2f' % (l, len(f), cum[-1], down, across, 'turned' if flat else '', '' if top else 'upside down', strands - made, float((N[ids] * unit(V[ids] - V[ids].mean(0))).sum(1).mean())))
    # the old locks below, a little thinner; their direction is where the map runs
    q = under['t']; e = V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]]; no = np.cross(e[0], e[1]); dv = np.cross(no, -((q[F[:, 1]] - q[F[:, 0]])[:, None] * e[1] - (q[F[:, 2]] - q[F[:, 0]])[:, None] * e[0]))
    D = np.zeros_like(V); [np.add.at(D, F[:, j], unit(dv)) for j in range(3)]; D = unit(D); thin = .0046 * (1 - under["t"][:, None] * .6)
    out['p'].append(V - N * thin); out['n'].append(N); out['t'].append(D); out['uv'].append(UV); out['c'].append(np.stack([under['t'], np.zeros(len(V)), ao, np.full(len(V), .5)], 1)); out['w'].append(W); tri.append(F + count); count += len(V)
    p, n, t, uv, c, w = (np.concatenate(out[a]) for a in ('p', 'n', 't', 'uv', 'c', 'w')); T = np.concatenate(tri); top = np.argsort(-w, 1)[:, :4]; q = np.take_along_axis(w, top, 1); q /= q.sum(1, keepdims=True); q = np.floor(q * 255 + .5).astype(int); q[:, 0] += 255 - q.sum(1)
    a = np.zeros(len(p), dtype=[('p', '<f4', 3), ('n', 'i1', 4), ('t', 'i1', 4), ('uv', '<f4', 2), ('c', 'u1', 4), ('i', 'u1', 4), ('w', 'u1', 4)]); a['p'] = p; a['n'][:, :3] = np.round(n * 127); a['t'][:, :3] = np.round(t * 127); a['uv'] = uv; a['c'] = np.round(np.clip(c, 0, 1) * 255); a['i'] = top; a['w'] = q
    ws = lambda s: struct.pack('<i', len(s)) + s.encode(); buf = b'LKH1' + struct.pack('<i', len(h['bones'])) + b''.join(ws(b) for b in h['bones']) + struct.pack('<ii', len(p), len(T)) + a.tobytes() + T.astype('<u4').tobytes()
    open(A[1], 'wb').write(buf); print('HIDDEN', hidden); print('HAIR strands %d points %d triangles %d kb %d bones %d in %.0f s' % (strands, len(p), len(T), len(buf) // 1024, len(h['bones']), time.time() - t0))
    # a quick look
    bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene; ob = obj(p, T, 'hair'); me = ob.data; at = me.color_attributes.new('c', 'BYTE_COLOR', 'POINT'); root, tip = np.array([.62, .47, .33]), np.array([.36, .13, .13]); x = c[:, :1]; tone = (root * (1 - x) + tip * x) * (.65 + .6 * ((c[:, 1:2] * 91.7) % 1)) * np.where(c[:, 1:2] < .01, .35, 1) * (.3 + .7 * c[:, 2:3])
    at.data.foreach_set('color', np.concatenate([tone, np.ones((len(p), 1))], 1).ravel()); me.color_attributes.active_color = at
    for z in P:
        if z['name'].endswith(('Skin', 'Suit')): b = obj(z['V'], z['T'][0], z['name']); ca = b.data.color_attributes.new('c', 'BYTE_COLOR', 'POINT'); ca.data.foreach_set('color', np.tile([.10, .12, .14, 1.] if 'Suit' in z['name'] else [.36, .22, .15, 1.], len(z['V'])))
    sc.render.engine = 'BLENDER_WORKBENCH'; s = sc.display.shading; s.light = 'STUDIO'; s.color_type = 'VERTEX'; s.show_shadows = True; s.show_cavity = True; s.background_type = 'VIEWPORT'; s.background_color = (.55, .60, .66); sc.render.resolution_x = sc.render.resolution_y = 900
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.type = 'ORTHO'; cam.data.ortho_scale = .78
    for i, g in enumerate((180, 125, 30)):
        r = math.radians(g); d = Vector((math.sin(r), -math.cos(r), .12)).normalized(); cam.location = Vector((0, 0, 1.62)) + d * 4; cam.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler(); sc.render.filepath = os.path.join(A[2], 'hair_%d.png' % i); bpy.ops.render.render(write_still=True)


main()
