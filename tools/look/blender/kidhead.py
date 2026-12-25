"""Look Revamp children, part 1: heads, hands and hair (used by kids.py).

A child's head and hands start from the free MakeHuman base mesh with its child ages and CC0 skins (the MPFB extension must be
installed in Blender). Only the head with the neck and the hands are kept, everything else of the base is thrown away at once:
under the clothes of a child there is no body, the clothes are the body (kidtailor.py). The skin picture is painted anew: soft,
no make-up, warm cheeks, freckles for some. Hair is a sculpted cap with grown strands on top, cheap enough for a crowd.
All sizes here are real metres. Canonical space: x side (the child's left is +x), front is -y, z up.
"""
import math, os, sys
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
import faces, kidface
from faces import CORE, SIZE, NOISE, lin, srgb, step, tap, unit, section, pixels
from wardrobe import edges, normals, smooth, tris

C, A_, F_ = dict(caucasian=1., asian=0., african=0.), dict(caucasian=.15, asian=.85, african=0.), dict(caucasian=.25, asian=0., african=.75)
L_ = dict(caucasian=.35, asian=.25, african=.40)

# g gender, age (0.10 about six, 0.21 about eleven), size (chin to crown in metres), rig scale the child is made for, features
KIDS = {
    'wren': dict(g=0., age=.105, tall=.213, rig=.68, race=C, skin='young_caucasian_female', eye='green', brow='eyebrow010', hair=(.185, .078, .036), tint=(.96, .87, .80), freckles=.75, blush=.55,
                 t={'cheek-volume-incr': .45, 'head-round': .35, 'nose-point-up': .4, 'eye-scale-incr': .35, 'mouth-angles-up': .35}, smile=.30),
    'tam': dict(g=1., age=.105, tall=.214, rig=.68, race=A_, skin='young_asian_female', eye='brown', brow='eyebrow001', hair=(.026, .021, .019), tint=(.93, .85, .77), freckles=0., blush=.45,
                t={'cheek-volume-incr': .55, 'head-round': .5, 'eye-scale-incr': .30, 'ear-wing-incr': .3, 'mouth-angles-up': .38}, smile=.30),
    'isa': dict(g=0., age=.205, tall=.210, rig=.75, race=F_, skin='young_african_female', eye='brown', brow='eyebrow001', hair=(.030, .021, .017), tint=(1.62, 1.50, 1.36), freckles=0., blush=.30,
                t={'cheek-bones-incr': .3, 'head-oval': .35, 'eye-scale-incr': .35, 'mouth-angles-up': .38, 'cheek-volume-incr': .2}, smile=.28),
    'bram': dict(g=1., age=.205, tall=.211, rig=.75, race=C, skin='young_caucasian_female2', eye='bluegreen', mute=.62, brow='eyebrow010', hair=(.225, .140, .072), tint=(.95, .86, .78), freckles=.55, blush=.40,
                 t={'head-round': .2, 'cheek-volume-incr': .30, 'nose-width1-incr': .15, 'nose-point-up': .2, 'eye-scale-incr': .50, 'mouth-angles-up': .36}, smile=.28),
    # Luma, the daughter of the hero: warm brown skin of his family, large dark eyes, calm and awake; made for her alone (rig .72, about nine)
    'luma': dict(g=0., age=.150, tall=.212, rig=.72, race=L_, skin='young_asian_female', eye='brown', deep=.55, brow='eyebrow001', hair=(.024, .019, .017), tint=(.47, .345, .255), freckles=0., blush=.34, line=-.010, lash=.62,
                 t={'cheek-volume-incr': .34, 'head-oval': .30, 'eye-scale-incr': .72, 'eye-height2-incr': .22, 'nose-point-up': .28, 'nose-scale-horiz-decr': .28, 'mouth-scale-horiz-decr': .18, 'mouth-angles-up': .30, 'chin-width-decr': .25, 'eyebrows-trans-up': .35, 'eyebrows-angle-up': .30}, smile=.17),
}
# Round two, the four town children (Luma stays as she is): the hair comes down over the upper brow, the eyes sit a little
# closer and darker with a soft rim, the nose is short, the mouth small and full, the smile light so its corners hold.
for _n in ('wren', 'tam', 'isa', 'bram'):
    KIDS[_n]['t'] = dict(KIDS[_n]['t'], **{'forehead-scale-vert-decr': .5, 'nose-scale-vert-decr': .35, 'mouth-scale-horiz-decr': .25, 'eye-scale-incr': .22})
    KIDS[_n].setdefault('line', -.020); KIDS[_n]['deep'] = .5; KIDS[_n]['eye'] = {'bluegreen': 'brownlight'}.get(KIDS[_n]['eye'], KIDS[_n]['eye']); KIDS[_n]['smile'] = .17; KIDS[_n]['freckles'] = KIDS[_n]['freckles'] * .4
# Round three: each child is a person. Skin tones differ, two smile, two look about with raised brows, one is serious;
# freckles show on two; every eye gets a soft lash line.
CURIOUS = {'eyebrows-left-up': .45, 'eyebrows-right-extern-up': .5, 'eyebrows-right-inner-up': .25, 'eye-left-opened-up': .3, 'eye-right-opened-up': .3}
KIDS['wren'].update(smile=.25, freckles=.75, iris=(.09, .16, .06), tint=(1.0, .88, .80), lash=.45, blush=.62)
KIDS['tam'].update(smile=.23, iris=(.075, .036, .016), tint=(.80, .67, .53), lash=.5, blush=.5)
KIDS['isa'].update(smile=.08, x=dict(CURIOUS), iris=(.07, .034, .016), lash=.4, blush=.36)
KIDS['bram'].update(smile=.07, x={'eyebrows-left-extern-up': .5, 'eyebrows-right-up': .45, 'eyebrows-left-inner-up': .25, 'eye-left-opened-up': .25, 'eye-right-opened-up': .25}, freckles=.65, iris=(.13, .085, .03), tint=(.97, .86, .77), lash=.45, blush=.5)
KIDS['luma'].update(smile=.06, iris=(.07, .033, .015))
EYE = 300


class KidHead(faces.Head):
    def __init__(s, name):
        s.key, s.name, s.spec, s.flip = 'kid', name, dict(KIDS[name], mus=.45, wt=.52, style='', beard=''), None
        s.rng = np.random.default_rng(sum(map(ord, name)) * 7); s.rig = s.spec['rig']; s.strands = []; s.solid = []; s.covers = []
        s.smiling(); s.build(None); s.place(); s.part(); s.marks(); s.middle(); s.shade(); s.hands(); s.paint(); s.bits = np.zeros(len(s.T), int)

    # ------------------------------------------------------------ the person

    def smiling(s):
        """The smile comes from the free set of mouth movements; they are added to the list of features."""
        d = os.path.join(CORE, 'targets/expression/units/caucasian')
        for n in ('mouth-corner-puller', 'eye-left-slit', 'eye-right-slit', 'eye-left-closure', 'eye-right-closure'): faces.SECTIONS or section('x'); faces.SECTIONS['kid-' + n] = os.path.join(d, n + '.target.gz')
        k = s.spec['smile']; s.spec['t'] = dict(s.spec['t'], **{'kid-mouth-corner-puller': k, 'kid-eye-left-slit': k * .18, 'kid-eye-right-slit': k * .18, 'kid-eye-left-closure': s.spec.get('lid', .15), 'kid-eye-right-closure': s.spec.get('lid', .15)})

    def joint(s, n): return s.V[s.group['joint-' + n]].mean(0)

    def place(s):
        """Scales the head to its real size and sets it on the head bone of the rig; all else of the base is forgotten here."""
        jh, jn = s.joint('head'), s.joint('neck'); used = np.unique(s.F); eye = s.E[0][:, 2].mean(); P = s.V[used]; crown = P[P[:, 2] > eye][:, 2].max()
        front = P[(np.abs(P[:, 0]) < .006) & (P[:, 1] < s.E[0][:, 1].min() + .05) & (P[:, 2] < eye - .02) & (P[:, 2] > jn[2])]; low = eye
        for z in np.arange(eye - .045, jn[2], -.0015):
            m = front[np.abs(front[:, 2] - z) < .004]
            if not len(m): continue
            y = m[:, 1].min()
            if y > s.E[0][:, 1].min() + .022: break
            low = z
        k = s.spec['tall'] / (crown - low); s.scale = k * .97; to = np.array([0, -.010, 1.63 * s.rig - .050]); at = np.array([0, jh[1], low]); go = lambda X: (X - at) * k + to
        s.head = to; s.V = go(s.V); s.E = (go(s.E[0]),) + s.E[1:]; s.B = (go(s.B[0]),) + s.B[1:]; s.chin = to[2]; s.eyez = s.E[0][:, 2].mean(); s.mouth = s.V[s.group['lips']][:, 2].mean(); s.neck = go(jn[None])[0]
        # a child's cheek has no crease from the nose to the mouth: the skin beside the lips is drawn smooth
        lips = np.zeros(len(s.V)); lips[s.group['lips']] = 1; L = s.V[s.group['lips']]; E = edges(s.F); near = np.zeros(len(s.V)); lips = smooth(lips[:, None], E, 1, .5)[:, 0]
        for sg in (1, -1): c = L[np.argmax(L[:, 0] * sg)] + [sg * .010, 0, .007]; near = np.maximum(near, np.exp(-(np.linalg.norm((s.V - c) * [1, .7, .85], axis=1) / .017) ** 2.))
        near = near * np.clip(1 - lips * 2.2, 0, 1) * step(.006, .013, np.abs(s.V[:, 0])); used = np.zeros(len(s.V), bool); used[np.unique(s.F)] = True; near = near * used; s.V = s.V + (smooth(s.V, E, 10, .5) - s.V) * near[:, None]
        print('PLACE %s scale %.3f chin %.3f eyes %.3f crown %.3f' % (s.name, k, s.chin, s.eyez, go(P)[:, 2].max()))

    def part(s):
        """Keeps the head with the neck, and the left hand (the right one is its mirror picture)."""
        V, F = s.V, s.F; g = s.rig / .68; r = np.linalg.norm(V[:, :2] - np.array([0, s.neck[1] - .006 * g]), axis=1); head = (V[:, 2] > s.chin - .004) & (np.abs(V[:, 0]) < .13) | ((V[:, 2] > s.neck[2] - .036 * g + .30 * (V[:, 1] - s.neck[1])) & (r < .075 * g + .5 * np.clip(V[:, 2] - s.chin + .03, 0, .1)))
        w, m = s.joint('l-hand'), s.joint('l-finger-3-1'); s.arm = unit(w - s.joint('l-elbow')); s.fing = {(i, j): s.joint('l-finger-%d-%d' % (i, j)) for i in range(1, 6) for j in range(1, 5)}; s.wrist = w
        t = (V - w) @ s.arm; hand = (t > -.058) & (np.linalg.norm(V - w, axis=1) < .19) & (V[:, 0] > .1); s.HF, s.HU = F[hand[F].all(1)], s.U[hand[F].all(1)]; s.HV = V.copy()
        k = head[F].all(1); s.F, s.U = F[k], s.U[k]; gone = np.ones(len(V), bool); gone[np.unique(s.F)] = False; gone[np.unique(s.HF)] = False; keep = np.unique(np.concatenate([x for n, x in s.group.items() if 'eyelashes' in n] + [np.zeros(0, int)])).astype(int); gone[keep] = False; s.V[gone] = 0; s.HV[gone] = 0
        u, i = np.unique(s.HF, return_inverse=True); s.HV, s.HF = s.HV[u], i.reshape(-1, 3)

    def middle(s):
        """The middle of the head and the place of the ears, measured on the skull itself (the face has most of the points)."""
        s.hk = s.spec['tall'] / .222; k = (s.P[:, 2] > s.eyez + .012) & ~s.earof; y = s.P[k][:, 1]; s.c = np.array([0, (y.min() + y.max()) / 2 + .004, s.eyez + .020 * s.hk]); e = s.az(s.P[s.earof]); s.ear0, s.ear1 = np.quantile(e, .06), np.quantile(e, .94); print('MIDDLE %s y %.3f ears %.0f to %.0f degrees' % (s.name, s.c[1], s.ear0, s.ear1))

    # ------------------------------------------------------------ hands

    def hands(s):
        """A relaxed hand: turned to hang from the wrist with the thumb in front, every finger a little bent."""
        V, F = s.HV.copy(), s.HF; J = s.fing; ax = unit(J[3, 1] - s.wrist); across = J[2, 1] - J[5, 1]; across = unit(across - ax * (across @ ax)); out = np.cross(ax, across); knee = np.array([J[i, 1] for i in (2, 3, 4, 5)])
        inner = unit(J[3, 4] - J[3, 1]); palm = -out if ((s.HV[:, None] - knee).mean(1) @ out).mean() * 0 + (J[3, 3] - J[3, 1]) @ out < 0 else out
        base = V.copy(); done = np.zeros(len(V)); new = V.copy()
        for f, bend in ((2, 7), (3, 10), (4, 12), (5, 14), (1, 5)):
            P = [J[f, j] for j in range(1, 5)]; d = unit(P[3] - P[0]); ln = np.linalg.norm(P[3] - P[0]); side = unit(np.cross(d, palm)) if f > 1 else unit(np.cross(d, unit(palm + across * .6)))
            rel = base - P[0]; t = rel @ d; off = np.linalg.norm(rel - t[:, None] * d, axis=1); others = np.min([np.linalg.norm(base - J[g, 1] - np.clip((base - J[g, 1]) @ unit(J[g, 4] - J[g, 1]), 0, 9)[:, None] * unit(J[g, 4] - J[g, 1]), axis=1) for g in range(1, 6) if g != f], axis=0)
            w = step(-.004, .010, t) * (off < others + .0015) * (off < .020); a = 0.; Q = base.copy()
            seg = [np.linalg.norm(P[j + 1] - P[j]) for j in range(3)]; at = np.cumsum([0] + seg); R = np.eye(3); o = P[0].copy(); pos = np.zeros_like(base); wt = np.zeros(len(base))
            for j in range(3):
                g = math.radians(bend * (1., 1.15, .8)[j]); K = np.array([[0, -side[2], side[1]], [side[2], 0, -side[0]], [-side[1], side[0], 0]]); R = R @ (np.eye(3) + math.sin(g) * K + (1 - math.cos(g)) * K @ K)
                q = o + (base - P[j]) @ R.T; k = step(at[j] - .006, at[j] + .006, t) * (1 - step(at[j + 1] - .006, at[j + 1] + .006, t) if j < 2 else 1.); pos += q * k[:, None]; wt += k; o = o + R @ (P[j + 1] - P[j])
            k = wt > 1e-6; pos[k] /= wt[k][:, None]; w = w * np.clip(wt, 0, 1); new = new * (1 - w[:, None]) + pos * w[:, None]
        V = new; E = edges(F); V = smooth(V, E, 1, .25)
        # hand space: down the arm, thumb to the front, palm to the body; the size follows the rig
        M = np.stack([-palm if palm @ out else out, across, -ax], 1); L = np.linalg.norm(J[3, 4] - s.wrist); k = .172 * s.rig / L; q = (V - s.wrist) @ M * k; q[:, 1] *= -1; q[:, 0] = -((V - s.wrist) @ palm) * k
        s.HV = q; N = normals(q, F); c = q.mean(0)
        if (N * (q - c)).sum() < 0: s.HF = F[:, ::-1]; s.HU = s.HU[:, ::-1]
        s.HN = normals(s.HV, s.HF); print('HAND %s %d points, length %.3f' % (s.name, len(q), -q[:, 2].min()))

    # ------------------------------------------------------------ the skin picture

    def scalp(s, P):
        """1 where hair grows. A child's brow is high and round, so the line sits higher than a grown-up's and is softer."""
        k = s.hk; z = (P[..., 2] - s.eyez) / k; a = s.az(P); e0, e1 = s.ear0, s.ear1; t = (s.eartop - s.eyez) / k
        line = np.interp(a, [0, 20, 36, 50, 62, e0 - 12, e0 - 3, e0 + 4, e1 - 2, e1 + 10, 156, 180], [.071, .070, .062, .046, .026, .008, -.006, t + .003, t + .001, -.026, -.062, -.068]) + s.spec.get('line', 0.) * (1 - step(42., 66., a))
        n = (NOISE(P, 90.) - .5) + .6 * (NOISE(P, 260.) - .5); return step(-.007, .007, z - line + n * .012)

    def paint(s):
        """One picture per child: face on top, eyes in the lower corner, the hand beside them, small pieces in the last row."""
        S = SIZE; n0 = len(s.T); T = np.concatenate([s.T, s.HF + len(s.P)]); U = np.concatenate([s.U, s.HU]); P0 = np.concatenate([s.P, s.HV + [9., 0, 0]]); N0 = np.concatenate([s.N, s.HN]); hand = np.arange(len(T)) >= n0
        key = np.round(U.reshape(-1, 2) * 8192).astype(int); u, inv = np.unique(np.concatenate([T.reshape(-1, 1), key], 1), axis=0, return_inverse=True); inv = inv.reshape(-1, 3); lab = np.arange(len(u))
        while True:
            m = lab[inv].min(1); q = lab.copy(); [np.minimum.at(q, inv[:, j], m) for j in range(3)]
            if (q == lab).all(): break
            lab = q
        isl = lab[inv[:, 0]]; A = np.zeros_like(U); ids, cnt = np.unique(isl[~hand], return_counts=True); ids = ids[np.argsort(-cnt)]; hid = np.unique(isl[hand])
        def lay(i, box, grow=1e9):
            m = isl == i; q = U[m].copy(); w, h = np.ptp(q.reshape(-1, 2), axis=0); x0, y0, x1, y1 = box
            if (h > w) != (y1 - y0 > x1 - x0): q = np.stack([q[..., 1], -q[..., 0]], -1); w, h = h, w
            q -= q.reshape(-1, 2).min(0); k = min((x1 - x0) / w, (y1 - y0) / h, grow); A[m] = (q * k + [x0, y0]) / S; return k, w * k, h * k
        kf, w, h = lay(ids[0], (4, 470, S - 4, S - 4)); m = isl == ids[0]; A[m] += [0, (S - 4 - 470 - h) / S]
        hw = (S - 8 - (EYE + 44)) / max(len(hid), 1)
        for j, i in enumerate(hid): lay(i, (EYE + 44 + j * hw, 200, EYE + 44 + (j + 1) * hw - 6, 456), kf * 2.2)
        x, row = EYE + 44, (S - 8 - EYE - 44) / max(len(ids) - 1, 1)
        for i in ids[1:]: lay(i, (x, 4, x + row - 4, 190), kf); x += row
        s.A, s.HA = A[:n0], A[n0:]; s.gorge = isl[:n0] == ids[1]  # the inside of the mouth is the largest piece after the face
        tri = np.full((S, S), -1); bar = np.zeros((S, S, 3))
        for j, (a, b, c) in enumerate(A * S):
            x0, y0 = np.maximum(np.floor(np.minimum(np.minimum(a, b), c)).astype(int) - 1, 0); x1, y1 = np.minimum(np.ceil(np.maximum(np.maximum(a, b), c)).astype(int) + 2, S); X, Y = np.meshgrid(np.arange(x0, x1) + .5, np.arange(y0, y1) + .5); d = (b[1] - c[1]) * (a[0] - c[0]) + (c[0] - b[0]) * (a[1] - c[1])
            if abs(d) < 1e-9: continue
            p = ((b[1] - c[1]) * (X - c[0]) + (c[0] - b[0]) * (Y - c[1])) / d; q = ((c[1] - a[1]) * (X - c[0]) + (a[0] - c[0]) * (Y - c[1])) / d; r = 1 - p - q; e = 1.2 / max(math.sqrt(abs(d)), 1.2); m = (p > -e) & (q > -e) & (r > -e) & ((tri[y0:y1, x0:x1] < 0) | ((p >= 0) & (q >= 0) & (r >= 0)))
            tri[y0:y1, x0:x1][m] = j; bar[y0:y1, x0:x1][m] = np.stack([p, q, r], -1)[m]
        ok = tri >= 0; f = tri[ok]; b = np.clip(bar[ok], 0, None); b = b / b.sum(1, keepdims=True) * (1 - 1e-6); P = (P0[T[f]] * b[..., None]).sum(1); N = unit((N0[T[f]] * b[..., None]).sum(1)); isHand = hand[f]; face = ~isHand
        lum = lambda c: c @ np.array([.3, .59, .11]); full = np.zeros((S, S, 3)); full[ok] = lin(tap(s.map, (U[f] * b[..., None]).sum(1))) * np.array(s.spec['tint'])
        # soft skin: the fine lines and spots of the grown-up picture are washed out, its broad colours stay
        soft = full.copy(); w = ok.astype(float)
        for r in (1, 2, 3, 4):
            acc, cw = soft * w[..., None], w.copy()
            for dy, dx in ((0, r), (0, -r), (r, 0), (-r, 0)): acc += np.roll(soft * w[..., None], (dy, dx), (0, 1)); cw += np.roll(w, (dy, dx), (0, 1))
            soft = np.where(cw[..., None] > 0, acc / np.maximum(cw, 1)[..., None], soft)
        col = soft[ok] * .52 + full[ok] * .48; z = P[:, 2]; ax = np.abs(P[:, 0]); front = face & (P[:, 1] < s.c[1] - .02); calm = face & (z < s.eyez - .015) & (z > s.mouth + .015) & (ax > .02) & front; tone = np.median(col[calm], 0); s.tone = tone
        k = s.k; col = col * .55 + tone * (lum(col) / lum(tone))[:, None] * .45
        # no make-up: lips a shade warmer than the skin, lids as light as the cheek
        lipw = np.zeros(len(P0)); lipw[:len(s.P)] = s.lips; red = (full[ok][:, 0] / np.maximum(full[ok][:, 1], 1e-3)) / (tone[0] / tone[1]); lw = step(.30, .95, (lipw[T[f]] * b).sum(1)) * (.35 + .65 * step(1.02, 1.20, red)); want = tone * np.array([.84, .49, .49]); lcol = want * np.clip(lum(col) / max(np.median(lum(col)[lw > .8]) if (lw > .8).any() else 1, 1e-3), .62, 1.25)[:, None]; col = col * (1 - lw[:, None] * .75) + lcol * lw[:, None] * .75
        # the small planes of a face: what the lid fold, the side of the nose, the groove of the lip and the ear leave in shade
        aoP = (np.concatenate([s.ao, np.ones(len(s.HV))])[T[f]] * b).sum(1); fmP = (np.concatenate([s.form, np.ones(len(s.HV))])[T[f]] * b).sum(1); up = (.5 + .5 * step(s.chin + .006, s.chin + .022, z)) * face
        col = col * (1 - (step(.62, .28, aoP) * .42 * up)[:, None] * np.array([.78, 1., 1.06])) * (1 - (((1 - fmP) ** 1.5) * .14 * up * step(s.c[1] + .005, s.c[1] - .035, P[:, 1]))[:, None] * np.array([.74, 1., 1.10]))
        col = col * (1 + ((NOISE(P, 140.) - .5) * .045 + (NOISE(P, 520.) - .5) * .025)[:, None] * np.array([.5, 1., 1.15]) * face[:, None])
        eye = np.zeros(len(P))
        for sg in (-1, 1): e = s.E[0][np.sign(s.E[0][:, 0]) == sg]; c0 = e.mean(0); eye = np.maximum(eye, face * np.exp(-(((P[:, 0] - c0[0]) / (.023 * k)) ** 2 + ((z - c0[2] - .002) / (.017 * k)) ** 2) ** 1.5))
        dark = np.clip(1 - lum(col) / lum(tone), 0, 1); col = col * (1 - eye[:, None] * .62 * (dark > .08)[:, None]) + tone * np.array([1.0, .93, .90]) * (1 - .45 * dark)[:, None] * eye[:, None] * .62 * (dark > .08)[:, None]
        col = col * (1 - (eye * .11)[:, None] * np.array([1.25, 1.0, .70]))
        # the lashes of the upper lid: a soft dark line where the lid touches the eye, for a child whose dark eyes should look awake
        if s.spec.get('lash') and not kidface.ON:
            et = BVHTree.FromPolygons(s.E[0].tolist(), [list(map(int, q)) for q in s.E[1]]); mid = np.interp(P[:, 0], *zip(*sorted((s.E[0][np.sign(s.E[0][:, 0]) == sg].mean(0)[0], s.E[0][np.sign(s.E[0][:, 0]) == sg].mean(0)[2]) for sg in (-1, 1)))); ln = np.zeros(len(P))
            for i in np.flatnonzero((eye > .5) & (z > mid - .001)): q = et.find_nearest(Vector(P[i]), .01); ln[i] = 0. if q[0] is None else math.exp(-(q[3] / (.0016 * k)) ** 2)
            ln = ln * step(-.001, .003, z - mid) * s.spec['lash']; col = col * (1 - ln[:, None]) + tone * .10 * ln[:, None]
        col = kidface.features(s, P, N, col, tone, face, front, (lipw[T[f]] * b).sum(1), aoP, face & (isl[f] == ids[0]), face & ~np.isin(isl[f], ids[:2]))
        # warm cheeks, nose and ears, warm finger tips and knuckles
        bl = np.zeros(len(P))
        for sg in (-1, 1): bl += np.exp(-(((P[:, 0] - sg * .036 * k) / (.017 * k)) ** 2 + ((z - s.eyez + .034 * k) / (.014 * k)) ** 2)) * front
        nose = np.exp(-((ax / (.010 * k)) ** 2 + ((z - s.eyez + .036 * k) / (.010 * k)) ** 2)) * front; ear = np.zeros(len(P0)); ear[:len(s.P)] = s.earof; bl = np.clip(bl + nose * .55 + (ear[T[f]] * b).sum(1) * .45, 0, 1) * s.spec['blush']; hz = -P[:, 2] * isHand / (.172 * s.rig); bl = np.maximum(bl, isHand * (.30 * np.exp(-((hz - .95) / .10) ** 2) + .16 * np.exp(-((hz - .55) / .06) ** 2)))
        col = col * (1 - np.clip(bl * 1.25, 0, 1)[:, None] * np.array([.0, .33, .29]))
        if s.spec['freckles']:
            q = P * np.array([1, 1, 1.]); a1, a2 = NOISE(q, 420.), NOISE(q + 3.1, 760.); fr = step(.70, .80, a1) * .8 + step(.76, .86, a2) * .6; zone = np.exp(-((z - s.eyez + .023 * k) / (.011 * k)) ** 2) * np.exp(-(ax / (.042 * k)) ** 4) * front; col = col * (1 - (np.clip(fr * zone * s.spec['freckles'], 0, .8))[:, None] * np.array([.26, .42, .50]))
        # brows from the free painted cards, thinner and lighter than a grown-up's
        hair = np.array(s.spec['hair']); BV, BF, BU = s.B; bt = BVHTree.FromPolygons(BV.tolist(), BF.tolist()); near = np.flatnonzero(front & (np.abs(z - BV[:, 2].mean()) < .022)); al = np.zeros(len(P)); sh = np.ones(len(P))
        for i in near:
            h = bt.ray_cast(Vector(P[i] + N[i] * .012), Vector(-N[i]), .02)
            if h[0] is None: continue
            t3 = BV[BF[h[2]]]; v0, v1, v2 = t3[1] - t3[0], t3[2] - t3[0], np.array(h[0]) - t3[0]; d00, d01, d11, d20, d21 = v0 @ v0, v0 @ v1, v1 @ v1, v2 @ v0, v2 @ v1; dn = d00 * d11 - d01 * d01
            if abs(dn) < 1e-14: continue
            y = (d11 * d20 - d01 * d21) / dn; x = (d00 * d21 - d01 * d20) / dn; t = tap(s.brow, (BU[h[2]] * np.array([1 - y - x, y, x])[:, None]).sum(0)[None])[0]; al[i] = t[3]; sh[i] = .55 + 1.3 * lum(lin(t[:3]))
        al *= .95; col = col * (1 - al[:, None] * .88) + (hair * .9 + tone * .06) * np.clip(sh, .6, 1.4)[:, None] * al[:, None] * .88
        g = s.scalp(P) * face * ((ear[T[f]] * b).sum(1) < .5); streak = .7 + .6 * NOISE(P * [1, 1, .16], 900.); col = col * (1 - g[:, None] * .93) + (hair * .60 * streak[:, None] + .002) * g[:, None] * .93
        L = np.zeros((S, S, 3)); L[ok] = col; L = kidface.crisp(L, ok, s.sharp); fill = ok.copy(); out = L.copy()
        for _ in range(10):
            acc = np.zeros_like(out); cn = np.zeros(ok.shape)
            for dy, dx in ((0, 1), (0, -1), (1, 0), (-1, 0)): acc += np.roll(out * fill[..., None], (dy, dx), (0, 1)); cn += np.roll(fill, (dy, dx), (0, 1))
            m = ~fill & (cn > 0); out[m] = acc[m] / cn[m][:, None]; fill |= m
        out[~fill] = tone; eu = s.E[2].reshape(-1, 2); elo, ehi = eu.min(0), eu.max(0); X, Y = np.meshgrid((np.arange(EYE) + .5) / EYE, (np.arange(EYE) + .5) / EYE); e = lin(tap(s.eye, np.stack([X, Y], -1) * (ehi - elo) + elo)); g = lum(e)[..., None]; q = s.spec.get('mute', .26); e = e * (1 - q) + g * q * .92; e = e * (1 - s.spec.get('deep', 0.) * np.clip((e.max(2) - e.min(2)) / np.maximum(e.max(2), 1e-3) * 2.4 - .25, 0, 1))[..., None]; e = s.iris(e, [(a - elo) / (ehi - elo) * EYE for a in s.apex]); out[2:2 + EYE, 2:2 + EYE] = np.clip(e * 1.05, 0, .82)
        s.eatlas = lambda u: ((u - elo) / (ehi - elo) * (EYE - 2) + 3) / S; s.pic = srgb(out)
