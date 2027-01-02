"""Heartfall, job A: the poses of Ombral the Titan as numbers (plain Python, no numpy, runs with or without Blender).

python titan_pose.py check          prints what every move reaches (hands, feet, heart) so the keys can be judged
python titan_pose.py write <cs>     writes the key table between the marks "// <keys>" and "// </keys>" of TitanPose.cs

The same formulas stand in Gameplay/Heartfall/TitanPose.cs: a move is a row of keys, a key is 43 numbers (where the hips are,
how the trunk bends, where both wrists and both ankles are), and the solver turns a key into a place and a rotation for every
bone. Arms and legs are two bone chains solved towards their targets, so the feet stay where the key puts them.
Space: the game's (x right, y up, z forward, metres), the Titan looks along +z, its left side is -x, its feet stand at 0.
"""
import sys, math
sys.dont_write_bytecode = True

BONES = ['pelvis', 'spine', 'chest', 'head', 'upperarm_l', 'upperarm_r', 'forearm_l', 'forearm_r', 'hand_l', 'hand_r',
         'thigh_l', 'thigh_r', 'shin_l', 'shin_r', 'foot_l', 'foot_r', 'heart']
MOVES = ['Stand', 'Rise', 'TidePulse', 'CrownLances', 'GraspL', 'GraspR', 'BackhandL', 'BackhandR', 'LowBackhandL', 'LowBackhandR',
         'Footfall', 'HeartBeam', 'ShardRain', 'FallToHands', 'OnHands', 'PushUp', 'KneeDown', 'Kneel', 'RecallPull', 'RecallSlam',
         'Roar', 'Flinch', 'Fall']
NF = 43


# ---------------------------------------------------------------- small maths (3 by 3 matrices as rows)
def add(a, b): return (a[0] + b[0], a[1] + b[1], a[2] + b[2])
def sub(a, b): return (a[0] - b[0], a[1] - b[1], a[2] - b[2])
def mul(a, k): return (a[0] * k, a[1] * k, a[2] * k)
def dot(a, b): return a[0] * b[0] + a[1] * b[1] + a[2] * b[2]
def cross(a, b): return (a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0])
def length(a): return math.sqrt(dot(a, a))
def unit(a):
    l = length(a); return mul(a, 1 / l) if l > 1e-9 else (0., 0., 1.)
def mm(A, B): return [[sum(A[i][k] * B[k][j] for k in range(3)) for j in range(3)] for i in range(3)]
def mv(A, v): return tuple(A[i][0] * v[0] + A[i][1] * v[1] + A[i][2] * v[2] for i in range(3))
def tr(A): return [[A[j][i] for j in range(3)] for i in range(3)]
IDENT = [[1., 0, 0], [0, 1., 0], [0, 0, 1.]]


def euler(x, y, z):
    """the same as QMath.Euler: about z, then x, then y (degrees)"""
    x, y, z = math.radians(x), math.radians(y), math.radians(z)
    cx, sx, cy, sy, cz, sz = math.cos(x), math.sin(x), math.cos(y), math.sin(y), math.cos(z), math.sin(z)
    Rx = [[1, 0, 0], [0, cx, -sx], [0, sx, cx]]; Ry = [[cy, 0, sy], [0, 1, 0], [-sy, 0, cy]]; Rz = [[cz, -sz, 0], [sz, cz, 0], [0, 0, 1]]
    return mm(Ry, mm(Rx, Rz))


def basis(along, normal):
    """columns: side, along the bone, normal of the plane the limb bends in"""
    a = unit(along); s = cross(a, normal); s = unit(s); n = cross(s, a)
    return [[s[0], a[0], n[0]], [s[1], a[1], n[1]], [s[2], a[2], n[2]]]


def two_bone(root, target, l1, l2, pole):
    """the joint in the middle, the end that is reached, and the normal of the plane"""
    d = sub(target, root); L = length(d); dn = unit(d)
    L = max(abs(l1 - l2) + 0.05, min(L, (l1 + l2) * 0.999))
    x = (l1 * l1 - l2 * l2 + L * L) / (2 * L); h = math.sqrt(max(0., l1 * l1 - x * x))
    perp = sub(pole, mul(dn, dot(pole, dn)))
    if length(perp) < 1e-4: perp = sub((0.3, 0.2, 1.), mul(dn, dot((0.3, 0.2, 1.), dn)))
    perp = unit(perp)
    return add(add(root, mul(dn, x)), mul(perp, h)), add(root, mul(dn, L)), unit(cross(dn, perp))


# ---------------------------------------------------------------- the body at rest (the hunched stand)
def X(p): return (-p[0], p[1], p[2])


SHOULDER_R, ELBOW_R, WRIST_R = (3.0, 13.3, 0.8), (3.9, 8.8, 0.2), (3.9, 2.6, 3.0)
HIP_R, ANKLE_R = (1.9, 6.3, 0.0), (2.4, 0.9, -0.1)
L_UP, L_FORE = length(sub(ELBOW_R, SHOULDER_R)), length(sub(WRIST_R, ELBOW_R))
L_THIGH, L_SHIN = 2.914, 2.722
KNEE_POLE_R = (0.25, 0.0, 1.0)
KNEE_R = two_bone(HIP_R, ANKLE_R, L_THIGH, L_SHIN, KNEE_POLE_R)[0]
REST = {
    'pelvis': (0, 6.6, 0), 'spine': (0, 7.6, 0), 'chest': (0, 10.6, 0.9), 'head': (0, 14.5, 3.1), 'heart': (0, 11.5, 1.6),
    'upperarm_r': SHOULDER_R, 'forearm_r': ELBOW_R, 'hand_r': WRIST_R, 'thigh_r': HIP_R, 'shin_r': KNEE_R, 'foot_r': ANKLE_R,
    'upperarm_l': X(SHOULDER_R), 'forearm_l': X(ELBOW_R), 'hand_l': X(WRIST_R), 'thigh_l': X(HIP_R), 'shin_l': X(KNEE_R), 'foot_l': X(ANKLE_R),
}
# Points of the body measured from their bone at rest (TitanBody uses the same numbers).
PALM = (0.0, -1.25, 0.15)          # from the wrist, right and left alike
SOLE = (0.0, -0.9, 0.5)
SLIT = (0.0, 1.1, 2.55)            # from the chest bone
HORN_TIP_R = (1.4, 3.6, 0.1)       # from the head bone


def _rest_frames():
    F = {}
    for s, side in ((1, 'r'), (-1, 'l')):
        sh, el, wr = REST['upperarm_' + side], REST['forearm_' + side], REST['hand_' + side]
        mid, end, n = two_bone(sh, wr, L_UP, L_FORE, sub(el, sh))
        F['upperarm_' + side] = basis(sub(mid, sh), n); F['forearm_' + side] = basis(sub(end, mid), n)
        hip, an = REST['thigh_' + side], REST['foot_' + side]
        mid, end, n = two_bone(hip, an, L_THIGH, L_SHIN, (s * KNEE_POLE_R[0], KNEE_POLE_R[1], KNEE_POLE_R[2]))
        F['thigh_' + side] = basis(sub(mid, hip), n); F['shin_' + side] = basis(sub(end, mid), n)
    return F


FRAMES = _rest_frames()

# ---------------------------------------------------------------- keys
FIELDS = [('pel', 3), ('pelr', 3), ('spi', 3), ('che', 3), ('hea', 3), ('hl', 3), ('hr', 3), ('pl', 3), ('pr', 3), ('hle', 3), ('hre', 3),
          ('fl', 3), ('fr', 3), ('flr', 2), ('frr', 2)]
STAND = {'pel': (0, 6.6, 0), 'pelr': (0, 0, 0), 'spi': (0, 0, 0), 'che': (0, 0, 0), 'hea': (0, 0, 0),
         'hl': X(WRIST_R), 'hr': WRIST_R, 'pl': X(sub(ELBOW_R, SHOULDER_R)), 'pr': sub(ELBOW_R, SHOULDER_R), 'hle': (0, 0, 0), 'hre': (0, 0, 0),
         'fl': X(ANKLE_R), 'fr': ANKLE_R, 'flr': (0, 0), 'frr': (0, 0)}
OUT_L, OUT_R = (-1.0, -0.4, -0.8), (1.0, -0.4, -0.8)      # elbows out and back


def K(base=None, **m):
    k = dict(STAND if base is None else base); k.update(m); return k


def both(base=None, h=None, p=None, e=None, **m):
    """a key with both arms alike: h is the right wrist, p the right pole, e the right hand's turn"""
    k = K(base, **m)
    if h is not None: k['hr'] = h; k['hl'] = X(h)
    if p is not None: k['pr'] = p; k['pl'] = X(p)
    if e is not None: k['hre'] = e; k['hle'] = (e[0], -e[1], -e[2])
    return k


def mirror(k):
    def t(e): return (e[0], -e[1], -e[2])
    return {'pel': X(k['pel']), 'pelr': t(k['pelr']), 'spi': t(k['spi']), 'che': t(k['che']), 'hea': t(k['hea']),
            'hl': X(k['hr']), 'hr': X(k['hl']), 'pl': X(k['pr']), 'pr': X(k['pl']), 'hle': t(k['hre']), 'hre': t(k['hle']),
            'fl': X(k['fr']), 'fr': X(k['fl']), 'flr': (k['frr'][0], -k['frr'][1]), 'frr': (k['flr'][0], -k['flr'][1])}


def pack(k):
    out = []
    for name, n in FIELDS: out += [float(v) for v in k[name]]
    return out


SMOOTH, FAST, SLOW, LINE = 0, 1, 2, 3       # how a key is arrived at: eased both ways, speeding up (a blow), slowing down, even

S = STAND
# The low bodies the others are built on.
CROUCH = K(pel=(0, 4.9, -0.9), pelr=(26, 0, 0), spi=(13, 0, 0), che=(12, 0, 0), hea=(-32, 0, 0))
ONHANDS = both(pel=(0, 4.6, 1.5), pelr=(50, 0, 0), spi=(14, 0, 0), che=(10, 0, 0), hea=(-52, 0, 0),
               h=(7.6, 1.75, 9.4), p=(1.0, 0.5, -0.5), e=(-66, 0, 0))
KNEEL_LEGS = dict(pel=(0, 2.45, -1.0), fl=(-2.4, 0.9, -1.1), fr=(2.4, 0.9, -1.1), flr=(0, 0), frr=(0, 0))
KNEEL = both(K(**KNEEL_LEGS), pelr=(-4, 0, 0), spi=(-8, 0, 0), che=(-10, 0, 0), hea=(-14, 0, 0),
             h=(7.6, 14.2, 1.2), p=(1.0, -0.6, -0.6), e=(-40, 0, -30))
KNEEDOWN = K(pel=(0.5, 4.0, 0.3), pelr=(16, -6, -4), spi=(10, 0, 0), che=(10, 0, 0), hea=(-24, 0, 0),
             fr=(2.5, 1.55, -2.9), frr=(25, 0), fl=(-2.5, 0.9, 1.9),
             hr=(5.6, 1.75, 4.6), pr=(1.0, 0.3, -0.6), hre=(-55, 0, 0), hl=(-4.2, 4.6, 4.4), pl=(-1.0, -0.2, -0.7))


def backhand_l(base, y, far):
    """the left arm is drawn across the body and struck outwards to the left, the back of the hand leading"""
    b = base
    def t(k, yaw): return (b[k][0], b[k][1] + yaw, b[k][2])
    return [
        (0.0, b, SMOOTH),
        (0.42, K(b, pelr=t('pelr', 8), spi=t('spi', 12), che=t('che', 28), hl=(3.0, y - 0.6, 5.8 + far), pl=(-0.5, -0.6, -1.0), hr=(5.4, b['hr'][1] + 0.8, b['hr'][2] - 2.4), hle=(-20, 0, 0)), SMOOTH),
        (0.55, K(b, pelr=t('pelr', 10), spi=t('spi', 14), che=t('che', 34), hl=(3.6, y, 5.2 + far), pl=(-0.5, -0.6, -1.0), hr=(5.4, b['hr'][1] + 0.8, b['hr'][2] - 2.6), hle=(-25, 0, 0)), SMOOTH),
        (0.62, K(b, pelr=t('pelr', 0), spi=t('spi', -2), che=t('che', -6), hl=(-4.0, y + 0.4, 9.4 + far), pl=(-0.8, -0.6, -0.6), hle=(-30, 0, 0)), FAST),
        (0.72, K(b, pelr=t('pelr', -10), spi=t('spi', -14), che=t('che', -32), hl=(-10.6, y - 0.4, 2.6 + far), pl=(-0.4, -0.7, -1.0), hr=(4.6, b['hr'][1] + 0.6, b['hr'][2] + 1.0), hle=(-20, 0, 0)), SLOW),
        (0.80, K(b, pelr=t('pelr', -10), spi=t('spi', -14), che=t('che', -32), hl=(-10.2, y - 1.4, 2.2 + far), pl=(-0.4, -0.7, -1.0), hle=(-20, 0, 0)), SMOOTH),
        (1.0, b, SMOOTH),
    ]


def grasp_l():
    return [
        (0.0, S, SMOOTH),
        (0.40, K(che=(-4, -16, 0), spi=(0, -8, 0), hl=(-7.2, 8.6, -1.6), pl=(-1.0, -0.2, -0.8), hle=(-40, 0, 0), hea=(-14, 0, 0)), SMOOTH),
        (0.52, K(che=(-6, -18, 0), spi=(0, -8, 0), hl=(-7.4, 9.2, -2.0), pl=(-1.0, -0.2, -0.8), hle=(-60, 0, 0), hea=(-18, 0, 0)), SMOOTH),
        (0.62, K(che=(2, 14, 0), spi=(2, 8, 0), hl=(-2.4, 15.4, 8.6), pl=(-1.0, -0.5, -0.4), hle=(-35, 0, 0), hea=(-26, 0, 0)), FAST),
        (0.74, K(che=(4, 14, 0), spi=(2, 8, 0), hl=(-2.2, 14.2, 8.2), pl=(-1.0, -0.5, -0.4), hle=(20, 0, 0), hea=(-22, 0, 0)), SLOW),
        (1.0, S, SMOOTH),
    ]


def moves():
    M = {}
    M['Stand'] = [(0.0, S, SMOOTH)]
    fold = both(pel=(0, 3.1, -1.6), pelr=(38, 0, 0), spi=(24, 0, 0), che=(20, 0, 0), hea=(34, 0, 0), h=(3.4, 1.75, 4.6), p=(1.0, 0.2, -0.6), e=(-50, 0, 0))
    M['Rise'] = [(0.0, fold, SMOOTH), (0.18, fold, SMOOTH),
                 (0.55, both(pel=(0, 4.6, -0.8), pelr=(24, 0, 0), spi=(18, 0, 0), che=(14, 0, 0), hea=(10, 0, 0), h=(4.6, 2.0, 4.4), p=(1.0, 0.0, -0.8), e=(-30, 0, 0)), SMOOTH),
                 (0.82, both(pel=(0, 6.9, 0.1), pelr=(-4, 0, 0), spi=(-6, 0, 0), che=(-8, 0, 0), hea=(-22, 0, 0), h=(6.4, 5.0, 0.4), p=OUT_R), SMOOTH),
                 (1.0, S, SMOOTH)]
    M['TidePulse'] = [(0.0, S, SMOOTH),
                      (0.50, both(pel=(0, 5.6, -0.4), pelr=(14, 0, 0), spi=(10, 0, 0), che=(10, 0, 0), hea=(6, 0, 0), h=(6.8, 4.4, 1.6), p=OUT_R), SMOOTH),
                      (0.62, both(pel=(0, 6.9, 0.2), pelr=(-4, 0, 0), spi=(-8, 0, 0), che=(-12, 0, 0), hea=(-20, 0, 0), h=(8.2, 9.6, 0.2), p=(0.6, -1.0, -0.6), e=(-30, 0, 0)), FAST),
                      (0.78, both(pel=(0, 6.8, 0.1), pelr=(-3, 0, 0), spi=(-6, 0, 0), che=(-10, 0, 0), hea=(-16, 0, 0), h=(8.4, 9.0, 0.0), p=(0.6, -1.0, -0.6), e=(-30, 0, 0)), SLOW),
                      (1.0, S, SMOOTH)]
    M['CrownLances'] = [(0.0, S, SMOOTH),
                        (0.48, both(pelr=(-3, 0, 0), spi=(-6, 0, 0), che=(-8, 0, 0), hea=(-26, 0, 0), h=(5.2, 3.6, 0.6), p=OUT_R), SMOOTH),
                        (0.62, both(pel=(0, 6.3, 0.3), pelr=(6, 0, 0), spi=(10, 0, 0), che=(14, 0, 0), hea=(42, 0, 0), h=(5.6, 3.4, -0.8), p=OUT_R), FAST),
                        (0.78, both(pel=(0, 6.3, 0.3), pelr=(6, 0, 0), spi=(9, 0, 0), che=(12, 0, 0), hea=(38, 0, 0), h=(5.6, 3.4, -0.6), p=OUT_R), SLOW),
                        (1.0, S, SMOOTH)]
    M['GraspL'] = grasp_l(); M['GraspR'] = [(t, mirror(k), e) for t, k, e in M['GraspL']]
    M['BackhandL'] = backhand_l(S, 13.0, 0.0); M['BackhandR'] = [(t, mirror(k), e) for t, k, e in M['BackhandL']]
    M['LowBackhandL'] = backhand_l(CROUCH, 2.3, 0.7); M['LowBackhandR'] = [(t, mirror(k), e) for t, k, e in M['LowBackhandL']]
    M['Footfall'] = [(0.0, S, SMOOTH),
                     (0.30, K(pel=(-1.0, 6.5, 0.0), pelr=(0, 0, 4), spi=(2, 0, -3), fr=(2.5, 3.2, 0.6), frr=(-10, 0), hr=(5.2, 4.0, 2.2), hl=(-5.2, 3.2, 2.6)), SMOOTH),
                     (0.40, K(pel=(-1.2, 6.6, 0.0), pelr=(-2, 0, 5), spi=(0, 0, -4), fr=(2.6, 4.4, 1.0), frr=(-14, 0), hr=(5.6, 5.0, 1.8), hl=(-5.4, 3.4, 2.4)), SMOOTH),
                     (0.55, K(pel=(-1.2, 6.7, 0.0), pelr=(-3, 0, 5), spi=(-2, 0, -4), fr=(2.6, 4.5, 1.2), frr=(-16, 0), hr=(5.8, 5.4, 1.6), hl=(-5.4, 3.4, 2.4)), SMOOTH),
                     (0.62, K(pel=(0.5, 5.9, 0.5), pelr=(8, 0, -2), spi=(6, 0, 1), che=(4, 0, 0), fr=(2.7, 0.9, 1.7), hr=(4.4, 2.0, 3.8), hl=(-4.6, 2.2, 3.4)), FAST),
                     (0.74, K(pel=(0.4, 6.0, 0.5), pelr=(7, 0, -2), spi=(5, 0, 1), che=(3, 0, 0), fr=(2.7, 0.9, 1.7), hr=(4.4, 2.2, 3.6), hl=(-4.6, 2.3, 3.4)), SLOW),
                     (1.0, S, SMOOTH)]
    beam = both(pel=(0, 6.5, 0.3), pelr=(-5, 0, 0), spi=(-8, 0, 0), che=(-14, 0, 0), hea=(-14, 0, 0), h=(7.0, 7.6, -2.0), p=(0.8, -0.8, -0.6), e=(-20, 0, 0))
    M['HeartBeam'] = [(0.0, S, SMOOTH), (0.16, both(pel=(0, 6.2, -0.2), pelr=(8, 0, 0), spi=(8, 0, 0), che=(8, 0, 0), h=(3.0, 6.4, 4.0), p=OUT_R), SMOOTH),
                      (0.30, beam, SMOOTH), (0.88, beam, SMOOTH), (1.0, S, SMOOTH)]
    M['ShardRain'] = [(0.0, S, SMOOTH),
                      (0.50, both(pel=(0, 6.1, -0.2), pelr=(8, 0, 0), spi=(8, 0, 0), che=(8, 0, 0), hea=(20, 0, 0), h=(4.6, 5.0, 4.6), p=OUT_R), SMOOTH),
                      (0.62, both(pel=(0, 6.8, 0.1), pelr=(-4, 0, 0), spi=(-6, 0, 0), che=(-10, 0, 0), hea=(-38, 0, 0), h=(6.4, 16.0, 2.4), p=(1.0, -0.4, -0.6), e=(-40, 0, 0)), FAST),
                      (0.80, both(pel=(0, 6.8, 0.1), pelr=(-4, 0, 0), spi=(-6, 0, 0), che=(-9, 0, 0), hea=(-34, 0, 0), h=(6.8, 15.4, 2.0), p=(1.0, -0.4, -0.6), e=(-40, 0, 0)), SLOW),
                      (1.0, S, SMOOTH)]
    M['FallToHands'] = [(0.0, S, SMOOTH),
                        (0.38, both(pel=(0, 6.0, 0.6), pelr=(16, 0, 0), spi=(8, 0, 0), che=(6, 0, 0), hea=(-10, 0, 0), h=(5.0, 5.4, 6.0), p=(1.0, 0.0, -0.6), e=(-30, 0, 0)), SMOOTH),
                        (0.62, both(ONHANDS, pel=(0, 4.1, 1.6), pelr=(54, 0, 0)), FAST),
                        (0.78, both(ONHANDS, pel=(0, 4.8, 1.5), pelr=(48, 0, 0)), SLOW),
                        (1.0, ONHANDS, SMOOTH)]
    M['OnHands'] = [(0.0, ONHANDS, SMOOTH)]
    M['PushUp'] = [(0.0, ONHANDS, SMOOTH),
                   (0.30, both(ONHANDS, pel=(0, 4.3, 0.9), pelr=(52, 0, 0)), SMOOTH),
                   (0.62, both(pel=(0, 4.8, -0.8), pelr=(26, 0, 0), spi=(14, 0, 0), che=(12, 0, 0), hea=(-20, 0, 0), h=(5.0, 2.0, 5.4), p=(1.0, 0.0, -0.8), e=(-40, 0, 0)), SMOOTH),
                   (1.0, S, SMOOTH)]
    M['KneeDown'] = [(0.0, S, SMOOTH),
                     (0.10, K(pel=(0.3, 5.6, 0.2), pelr=(8, -3, -5), spi=(6, 0, 0), che=(4, 0, 0), fr=(2.5, 1.1, -1.4), frr=(30, 0), hr=(5.4, 2.4, 3.6)), FAST),
                     (0.20, K(KNEEDOWN, pel=(0.5, 3.8, 0.4)), FAST), (0.32, KNEEDOWN, SLOW), (1.0, KNEEDOWN, SMOOTH)]
    M['Kneel'] = [(0.0, S, SMOOTH),
                  (0.35, both(K(**KNEEL_LEGS), pel=(0, 3.4, -0.4), pelr=(14, 0, 0), spi=(8, 0, 0), che=(6, 0, 0), h=(4.6, 1.9, 4.4), p=(1.0, 0.0, -0.8), e=(-50, 0, 0)), SMOOTH),
                  (0.60, both(K(**KNEEL_LEGS), pelr=(2, 0, 0), spi=(0, 0, 0), che=(-2, 0, 0), hea=(-6, 0, 0), h=(6.0, 5.0, 3.4), p=(1.0, -0.4, -0.7)), SMOOTH),
                  (1.0, KNEEL, SMOOTH)]
    M['RecallPull'] = [(0.0, KNEEL, SMOOTH),
                       (0.30, both(KNEEL, pelr=(4, 0, 0), spi=(4, 0, 0), che=(6, 0, 0), hea=(-4, 0, 0), h=(5.0, 11.0, 8.4), p=(1.0, -0.6, -0.4), e=(-70, 0, 0)), SMOOTH),
                       (0.85, both(KNEEL, pelr=(-6, 0, 0), spi=(-8, 0, 0), che=(-8, 0, 0), hea=(-12, 0, 0), h=(2.6, 9.4, 4.4), p=(1.0, -0.5, -0.5), e=(-110, 0, 0)), SLOW),
                       (1.0, both(KNEEL, pelr=(-6, 0, 0), spi=(-8, 0, 0), che=(-8, 0, 0), hea=(-12, 0, 0), h=(2.4, 9.2, 4.2), p=(1.0, -0.5, -0.5), e=(-110, 0, 0)), SMOOTH)]
    M['RecallSlam'] = [(0.0, KNEEL, SMOOTH),
                       (0.45, both(KNEEL, pelr=(-8, 0, 0), spi=(-10, 0, 0), che=(-12, 0, 0), hea=(-20, 0, 0), h=(1.6, 16.6, 2.0), p=(1.0, -0.2, -0.6), e=(-30, 0, 0)), SMOOTH),
                       (0.55, both(KNEEL, pelr=(-9, 0, 0), spi=(-11, 0, 0), che=(-13, 0, 0), hea=(-22, 0, 0), h=(1.6, 17.0, 1.6), p=(1.0, -0.2, -0.6), e=(-30, 0, 0)), SMOOTH),
                       (0.62, both(KNEEL, pel=(0, 2.45, -0.6), pelr=(22, 0, 0), spi=(18, 0, 0), che=(16, 0, 0), hea=(-30, 0, 0), h=(2.0, 1.9, 8.2), p=(1.0, 0.2, -0.5), e=(-60, 0, 0)), FAST),
                       (0.76, both(KNEEL, pel=(0, 2.45, -0.6), pelr=(20, 0, 0), spi=(17, 0, 0), che=(15, 0, 0), hea=(-30, 0, 0), h=(2.0, 1.9, 8.2), p=(1.0, 0.2, -0.5), e=(-60, 0, 0)), SLOW),
                       (1.0, KNEEL, SMOOTH)]
    M['Roar'] = [(0.0, S, SMOOTH),
                 (0.40, both(pel=(0, 5.7, -0.3), pelr=(12, 0, 0), spi=(10, 0, 0), che=(10, 0, 0), hea=(16, 0, 0), h=(4.4, 3.4, 3.8), p=OUT_R), SMOOTH),
                 (0.62, both(pel=(0, 6.8, 0.3), pelr=(-6, 0, 0), spi=(-8, 0, 0), che=(-12, 0, 0), hea=(-36, 0, 0), h=(7.8, 5.6, -2.2), p=(0.8, -0.6, -0.8), e=(-40, 0, 0)), FAST),
                 (0.86, both(pel=(0, 6.8, 0.3), pelr=(-5, 0, 0), spi=(-7, 0, 0), che=(-11, 0, 0), hea=(-32, 0, 0), h=(7.8, 5.4, -2.0), p=(0.8, -0.6, -0.8), e=(-40, 0, 0)), SLOW),
                 (1.0, S, SMOOTH)]
    M['Flinch'] = [(0.0, S, SMOOTH),
                   (0.22, K(pel=(0.2, 6.4, -0.6), pelr=(-6, 5, 2), spi=(-6, 4, 0), che=(-8, 6, 3), hea=(-16, -8, 0), hr=(5.0, 3.6, 1.6), hl=(-5.2, 3.8, 1.4)), FAST),
                   (0.45, K(pel=(0.2, 6.4, -0.5), pelr=(-5, 4, 2), spi=(-5, 3, 0), che=(-6, 5, 2), hea=(-10, -6, 0), hr=(4.8, 3.2, 2.0), hl=(-5.0, 3.4, 1.8)), SLOW),
                   (1.0, S, SMOOTH)]
    flat = both(pel=(0, 2.5, 2.6), pelr=(80, 0, 0), spi=(4, 0, 0), che=(4, 0, 0), hea=(-10, 0, 14), h=(5.0, 1.7, 9.8), p=(1.0, 0.6, -0.2), e=(-70, 0, 0))
    M['Fall'] = [(0.0, S, SMOOTH),
                 (0.25, both(pel=(0, 6.3, 0.2), pelr=(6, 0, 0), spi=(8, 0, 0), che=(10, 0, 0), hea=(34, 0, 0), h=(4.2, 2.2, 3.6), p=(0.6, -1.0, -0.4)), SMOOTH),
                 (0.50, both(pel=(0, 4.6, 0.6), pelr=(26, 0, 0), spi=(12, 0, 0), che=(12, 0, 0), hea=(40, 0, 0), h=(4.4, 2.0, 5.0), p=(0.8, -0.4, -0.6)), SLOW),
                 (0.86, flat, FAST), (1.0, flat, SMOOTH)]
    return M


def ease(kind, u):
    if kind == FAST: return u * u
    if kind == SLOW: return 1 - (1 - u) * (1 - u)
    if kind == LINE: return u
    return u * u * (3 - 2 * u)


def sample(rows, t):
    """the 43 numbers of a move at its time 0..1"""
    t = max(0., min(1., t))
    if t <= rows[0][0]: return pack(rows[0][1])
    for i in range(1, len(rows)):
        if t <= rows[i][0]:
            a, b = pack(rows[i - 1][1]), pack(rows[i][1]); u = ease(rows[i][2], (t - rows[i - 1][0]) / max(1e-6, rows[i][0] - rows[i - 1][0]))
            return [a[j] + (b[j] - a[j]) * u for j in range(NF)]
    return pack(rows[-1][1])


def solve(k):
    """place (game space, from the feet) and rotation (3 by 3) of every bone for the 43 numbers of a key"""
    P, R = {}, {}
    pel = tuple(k[0:3]); Rp = euler(*k[3:6]); Rs = mm(Rp, euler(*k[6:9])); Rc = mm(Rs, euler(*k[9:12])); Rh = mm(Rc, euler(*k[12:15]))
    P['pelvis'], R['pelvis'] = pel, Rp
    P['spine'], R['spine'] = add(pel, mv(Rp, sub(REST['spine'], REST['pelvis']))), Rs
    P['chest'], R['chest'] = add(P['spine'], mv(Rs, sub(REST['chest'], REST['spine']))), Rc
    P['head'], R['head'] = add(P['chest'], mv(Rc, sub(REST['head'], REST['chest']))), Rh
    P['heart'], R['heart'] = add(P['chest'], mv(Rc, sub(REST['heart'], REST['chest']))), Rc
    for side, h, p, e, f, fr, s in (('l', 15, 21, 27, 33, 39, -1), ('r', 18, 24, 30, 36, 41, 1)):
        sh = add(P['chest'], mv(Rc, sub(REST['upperarm_' + side], REST['chest'])))
        mid, end, n = two_bone(sh, tuple(k[h:h + 3]), L_UP, L_FORE, tuple(k[p:p + 3]))
        P['upperarm_' + side], R['upperarm_' + side] = sh, mm(basis(sub(mid, sh), n), tr(FRAMES['upperarm_' + side]))
        P['forearm_' + side], R['forearm_' + side] = mid, mm(basis(sub(end, mid), n), tr(FRAMES['forearm_' + side]))
        P['hand_' + side], R['hand_' + side] = end, mm(R['forearm_' + side], euler(*k[e:e + 3]))
        hip = add(pel, mv(Rp, sub(REST['thigh_' + side], REST['pelvis'])))
        mid, end, n = two_bone(hip, tuple(k[f:f + 3]), L_THIGH, L_SHIN, (s * KNEE_POLE_R[0], KNEE_POLE_R[1], KNEE_POLE_R[2]))
        P['thigh_' + side], R['thigh_' + side] = hip, mm(basis(sub(mid, hip), n), tr(FRAMES['thigh_' + side]))
        P['shin_' + side], R['shin_' + side] = mid, mm(basis(sub(end, mid), n), tr(FRAMES['shin_' + side]))
        P['foot_' + side], R['foot_' + side] = end, euler(k[fr], k[fr + 1], 0)
    return P, R


def pose(move, t):
    return solve(sample(moves()[move], t))


def check():
    M = moves()
    for name in MOVES:
        rows = M[name]; worst_h = worst_f = 0; lines = []
        for i in range(0, 101, 2):
            t = i / 100.; k = sample(rows, t); P, R = solve(k)
            worst_h = max(worst_h, length(sub(P['hand_l'], tuple(k[15:18]))), length(sub(P['hand_r'], tuple(k[18:21]))))
            worst_f = max(worst_f, length(sub(P['foot_l'], tuple(k[33:36]))), length(sub(P['foot_r'], tuple(k[36:39]))))
        for t in (0.55, 0.62, 0.72, 1.0):
            k = sample(rows, t); P, R = solve(k)
            pl = add(P['hand_l'], mv(R['hand_l'], PALM)); pr = add(P['hand_r'], mv(R['hand_r'], PALM))
            lines.append('t%.2f palmL(%.1f %.1f %.1f) palmR(%.1f %.1f %.1f) chest %.1f heart %.1f head %.1f kneeR %.1f' % (t, pl[0], pl[1], pl[2], pr[0], pr[1], pr[2], P['chest'][1], P['heart'][1], P['head'][1], P['shin_r'][1]))
        print('%-13s keys %d  hand miss %.2f  foot miss %.2f' % (name, len(rows), worst_h, worst_f))
        for l in lines: print('     ' + l)


def cs_table():
    """the generated part of TitanPose.cs"""
    M = moves(); keys = []; first = []; count = []; times = []; eases = []
    for name in MOVES:
        first.append(len(times)); count.append(len(M[name]))
        for t, k, e in M[name]: times.append(t); eases.append(e); keys.append(pack(k))
    def f(v): return ('%.4f' % v).rstrip('0').rstrip('.') + 'f'
    def v3(p): return 'new Vector3(%s, %s, %s)' % (f(p[0]), f(p[1]), f(p[2]))
    o = ['        // <keys> written by tools/look/blender/heartfall/titan_pose.py, do not edit by hand']
    o.append('        private const int NF = %d;' % NF)
    o.append('        private const float LUp = %s, LFore = %s, LThigh = %s, LShin = %s;' % (f(L_UP), f(L_FORE), f(L_THIGH), f(L_SHIN)))
    o.append('        private static readonly Vector3[] RestAt =')
    o.append('        {')
    for b in BONES: o.append('            %s,   // %s' % (v3(REST[b]), b))
    o.append('        };')
    o.append('        private static readonly Vector3 KneePole = %s, RestPoleR = %s;' % (v3(KNEE_POLE_R), v3(sub(ELBOW_R, SHOULDER_R))))
    o.append('        /// <summary>The palm from the wrist, the sole from the ankle, the slit from the chest bone, the right horn tip from the head bone.</summary>')
    o.append('        public static readonly Vector3 PalmAt = %s, SoleAt = %s, SlitAt = %s, HornTipR = %s;' % (v3(PALM), v3(SOLE), v3(SLIT), v3(HORN_TIP_R)))
    o.append('        private static readonly int[] MoveFirst = { %s };' % ', '.join(str(x) for x in first))
    o.append('        private static readonly int[] MoveCount = { %s };' % ', '.join(str(x) for x in count))
    o.append('        private static readonly float[] KeyTime = { %s };' % ', '.join(f(x) for x in times))
    o.append('        private static readonly byte[] KeyEase = { %s };' % ', '.join(str(x) for x in eases))
    o.append('        private static readonly float[] Keys =')
    o.append('        {')
    for k in keys: o.append('            ' + ', '.join(f(x) for x in k) + ',')
    o.append('        };')
    o.append('        // </keys>')
    return '\n'.join(o)


if __name__ == '__main__':
    a = sys.argv[1:]
    if a and a[0] == 'write':
        src = open(a[1], encoding='ascii').read(); i = src.index('        // <keys>'); j = src.index('// </keys>') + len('// </keys>')
        open(a[1], 'w', encoding='ascii', newline='\n').write(src[:i] + cs_table() + src[j:]); print('keys written', len(moves()))
    else:
        check()
