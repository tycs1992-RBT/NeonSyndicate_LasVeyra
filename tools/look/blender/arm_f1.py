"""Look Revamp, sprint F1: the outlines of the gauntlet forms that could not be read from six metres (built by arm_forms.py).

New parts: the kite pane of the Glass shield on the forearm, the haft and counterweight of the Ember maul, the four talons of the
Ember claws, the three prongs of the Storm cannon. Changed parts (same file names): the needle link and the tip of the Storm whip,
the ring link and the anchor of the Void hook, the head and crown of the maul, the two halves of the Glass fan, the Ember blade
and the knuckles of the Void fist.

Axes as in arm_forms.py: the arm points along +x (elbow 0, wrist L), +y is the thumb side, +z the back of the hand. Loose parts
(links, tip, anchor) point along +y. The pivots stand in LookArmRules.Forms.cs too. The game draws one side of a face only:
every pane here has two sides and every solid looks outwards.

blender -b --factory-startup -t 4 -P arm_forms.py -- <folder for .bytes> - arm_glass_kite arm_whip_link ... (any names of PARTS below)
"""
import math
import numpy as np
import arm_parts as ap
import arm_forms as af
import arm_more as am
from arm_forms import A, U, L, PI, FIST, surf, curve, LEAF, THORN, PRISM, CHUNK


class Turned:
    """lets the pane maker of arm_parts (slab) draw into any plane of the arm: o is the middle, ex, ey lie in the pane, ez looks out of it"""
    def __init__(s, part, o, ex, ey, ez): s.p = part; s.g = part.g; s.lod = part.lod; s.M = np.stack([ex, ey, ez], 1); s.o = np.asarray(o, float)
    def T(s, V): return np.asarray(V, float) @ s.M.T + s.o
    def put(s, slot, V, F, smooth=False, want=None, centre=None): s.p.put(slot, s.T(V), F, smooth, None if want is None else np.asarray(want, float) @ s.M.T, centre)
    def cord(s, slot, P, r, seg=7, m=12, flat=False, straight=False): s.p.cord(slot, s.T(P), r, seg, m, flat, straight)


# ---------------------------------------------------------------- Glass shield: the kite pane on the forearm

KT = math.radians(25)                                   # the pane looks out past the little finger, turned a little to the back of the hand
KN = A(0, -math.cos(KT), math.sin(KT)); KW = A(0, math.sin(KT), math.cos(KT))
KC = A(L * .55, 0, 0) + KN * .165                       # 0.08 m of air between the sleeve and the inner face
KITE = np.array([(-.47, 0), (-.22, -.19), (.10, -.35), (.35, -.28), (.43, 0), (.35, .28), (.10, .35), (-.22, .19)])          # 0.90 long, 0.70 wide, the point towards the elbow
KBOW = lambda p: -.05 * (p[..., 1] / .35) ** 2


def glass_kite(s):
    """a kite of clear ice, 6 cm thick, cut in facets, with a bright edge, a ridge down its middle and three struts of ice that hold it"""
    t = Turned(s, KC, A(1, 0, 0), KW, KN)
    ap.slab(t, 'glass', KITE, .060, .050, 22, KBOW, True, .0065, .012)
    s.loft('ice', [t.T((u, 0, .030)) for u in (-.42, -.15, .12, .40)], KN, (.014, .034, .030, .010), (.010, .016, .013, .004), 'dia', 8, .05, .003, keep=1)
    s.loft('ice', [t.T((.10, v, .030 + KBOW(np.array((.10, v))))) for v in (-.31, -.10, .10, .31)], KN, (.008, .020, .020, .008), (.006, .012, .012, .006), 'dia', 6, .05, .003, keep=0)
    a = PI - KT
    for x in (.045, .145, .245): s.prism('ice', surf(x, a, -.006)[0], A(x, 0, 0) + KN * .142, .0165, 5, (.12, .10), 2 if x == .145 else 1)
    for i in range(6): x = .02 + i * .045; s.shard('ice', surf(x, a + (.5 if i % 2 else -.5), -.002)[0], KN + A(.3 if i % 2 else -.3, 0, 0), A(1, 0, 0), .010, .009, .060 * s.g.uniform(.8, 1.2), THORN, 4, 0)


# ---------------------------------------------------------------- Storm whip: a lash of needles

def whip_link(s):
    """one needle of the lash: 17 cm long, 3 cm thick, a bead where it joins the next; one slot only, so a link is one draw call"""
    s.prism('storm', A(0, -.086, 0), A(0, .086, 0), .0150, 6, (.30, .30), 2, jag=.05)
    for y in (-.086, .086): s.prism('storm', A(0, y - .013, 0), A(0, y + .013, 0), .0080, 4, (.45, .45), 1)
    for i in range(2): a = 1.1 + i * PI; o = A(math.cos(a), 0, math.sin(a)); s.shard('storm', A(0, -.030 + .050 * i, 0) + o * .010, A(0, -.8, 0) + o * .7, o, .0055, .0050, .040, THORN, 4, 0)


def whip_tip(s):
    """the last needle: a long barbed point, 55 cm, its pivot where the last link holds it"""
    s.loft('storm', [A(0, 0, 0), A(0, .13, 0), A(0, .34, 0), A(0, .55, 0)], (0, 0, 1), (.0120, .0250, .0160, .0005), (.0120, .0165, .0110, .0005), 'dia', 10, .05, .003)
    for sg in (1, -1): s.shard('storm', A(sg * .014, .160, 0), A(sg * .75, -.8, 0), (0, 0, 1), .0090, .0070, .075, THORN, 4, 1)
    s.prism('spark', A(0, -.016, 0), A(0, .016, 0), .0095, 4, (.45, .45), 1)
    for sg in (1, -1): s.cord('spark', [A(sg * np.interp(f, (0, .25, .62, 1), (.012, .0255, .0165, .001)), f * .55, 0) for f in np.linspace(.06, 1, 6)], (.0024, .0026, .0008), 4, 8, keep=0)


# ---------------------------------------------------------------- Void hook: dark links and a real anchor

def hook_link(s):
    """one link of the chain: an oval ring of black crystal, 11.5 cm from joint to joint (the game turns every second one a quarter); one slot, one draw call"""
    ring = [A(math.cos(a) * .027, math.sin(a) * .062, 0) for a in np.linspace(0, 2 * PI, 11)]; ring[-1] = ring[0]
    s.cord('void', ring, (.0105, .0105), 5, 11, flat=True, straight=True, keep=2)


def hook_head(s):
    """the anchor: a ring to hang by, a stock across, a shank, and two flukes of a quarter metre that curve back to broad palms"""
    g = s.g; up = (0, 0, 1)
    ring = [A(math.cos(a) * .030, .030 + math.sin(a) * .034, 0) for a in np.linspace(0, 2 * PI, 11)]; ring[-1] = ring[0]
    s.cord('void', ring, (.0100, .0100), 5, 11, flat=True, straight=True, keep=2)
    s.prism('void', A(0, .082, -.085), A(0, .082, .085), .0135, 5, (.20, .20), 1, jag=.10)                      # the stock, across the flukes
    s.loft('void', [A(0, .055, 0), A(0, .14, 0), A(0, .24, 0), A(0, .315, 0)], up, (.0170, .0185, .0215, .0260), (.0160, .0175, .0200, .0230), 'hex', 7, .06, .004)
    s.shard('void', A(0, .300, 0), A(0, 1, 0), up, .0300, .0240, .062, LEAF, 5, 2, 0, .10)                      # the crown point
    for sg in (1, -1):
        P = [A(0, .305, 0), A(sg * .080, .328, 0), A(sg * .160, .292, 0), A(sg * .210, .212, 0), A(sg * .226, .128, 0)]; wid = (.0260, .0320, .0300, .0240, .0100); thk = (.0200, .0220, .0200, .0160, .0080); C = curve(P, 30)
        s.loft('void', P, up, wid, thk, 'claw', 10, .06, .004)
        s.shard('void', A(sg * .226, .150, 0), A(sg * .10, -1, 0), up, .0460, .0110, .105, LEAF, 4, 2, 0, .06)          # the palm of the fluke
        s.cord('voidlit', [s.at(C, u, up)[0] + A(0, 0, 1) * np.interp(u, np.linspace(0, 1, 5), thk) * .98 for u in np.linspace(.06, .94, 7)], (.0034, .0030, .0010), 4, 9, keep=1)
    for i in range(5): a = i * 2 * PI / 5; o = A(math.cos(a), 0, math.sin(a)); s.shard('voidlit' if i % 3 == 0 else 'void', A(0, .300, 0) + o * .016, A(0, -.5, 0) + o * .8, o, .0150, .0130, .046 * g.uniform(.85, 1.2), CHUNK, 5, 1 if i % 2 else 0)
    s.prism('voidlit', A(0, .262, 0), A(0, .318, 0), .0175, 6, (.4, .4), 1)


# ---------------------------------------------------------------- Ember maul: haft along the forearm and a hand past the fist

MZ = .100                                               # the haft lies over the back of the arm, clear of the stone of the bracer
MH = A(.700, 0, MZ)                                     # the middle of the head, 0.2 m of haft past the knuckles; its far face is the tip (0.82 from the elbow)
HY = (-.150, -.118, -.058, 0., .058, .118, .150); HW = (.106, .124, .098, .090, .098, .124, .106); HT = (.098, .116, .092, .084, .092, .116, .098)


def maul_haft(s):
    """three strands of dark rock twisted around a glowing core, half a metre from behind the elbow to the head, and the counterweight stone"""
    g = s.g; x0, x1 = -.150, MH[0] - .100
    for k in range(3): s.loft('ember', [A(x0 + (x1 - x0) * f, math.cos(k * 2.094 + f * 5.2) * .0125, MZ + math.sin(k * 2.094 + f * 5.2) * .0125) for f in np.linspace(0, 1, 9)], (0, 0, 1), (.0155, .0150, .0150, .0155), (.0145, .0140, .0140, .0145), 'hex', 12, .07, .004, keep=2)
    s.cord('hot', [A(x0 + .01, 0, MZ), A(x1, 0, MZ)], (.0165, .0165), 5, 4, flat=True, straight=True, keep=1)
    for x in (.030, .225):                              # two bands of rock that tie the haft to the arm
        p = surf(x, PI / 2, -.004)[0]; s.prism('ember', p, A(x, 0, MZ + .012), .0240, 5, (.10, .16), 2, jag=.12)
        for i in range(4): a = i * PI / 2 + .5; o = A(0, math.cos(a), math.sin(a)); s.shard('ember' if i % 2 else 'hot', A(x, 0, MZ) + o * .016, o + A(-.5, 0, 0), A(1, 0, 0), .0150, .0120, .050 * g.uniform(.85, 1.2), CHUNK, 5, 1 if i % 2 else 0)
    for i in range(5): a = i * 2 * PI / 5; o = A(0, math.cos(a), math.sin(a)); s.shard('ember', A(.100 + .06 * (i % 2), 0, MZ) + o * .014, o * .8 + A(.8, 0, 0), o, .0110, .0100, .050 * g.uniform(.85, 1.2), THORN, 4, 0)
    c = A(-.205, 0, MZ)                                  # the counterweight behind the elbow
    s.prism('ember', c - A(.080, 0, 0), c + A(.070, 0, 0), .0640, 6, (.30, .22), 2, jag=.14)
    s.prism('hot', c - A(.050, 0, 0), c + A(.045, 0, 0), .0530, 6, (.48, .48), 1, jag=.04)
    for i in range(6): a = i * PI / 3 + .3; o = A(0, math.cos(a), math.sin(a)); s.shard('ember', c + o * .040 + A(.02 * (i % 2), 0, 0), o + A(-.55, 0, 0), A(1, 0, 0), .0260, .0220, .070 * g.uniform(.85, 1.2), CHUNK, 5, 2 if i % 3 == 0 else 1, jag=.16)


def maul_head(s):
    """the hammer: 30 cm of cracked rock across the haft, a striking face on each side, the fire showing in its seams"""
    g = s.g; c = MH; up = A(0, 0, 1); P = [c + A(0, y, 0) for y in HY]
    s.loft('hot', P, up, [w * .88 for w in HW], [t * .88 for t in HT], 'hex', 9, .02, .002)
    cut = [0., .22, .41, .59, .78, 1.]
    for i in range(len(cut) - 1): a, b = cut[i] + (.016 if i else 0), cut[i + 1] - .016 * (i < len(cut) - 2); q = [g.uniform(.10, .30) * (1 if j % 2 else -1) for j in (i, i + 1)]; s.loft('ember', P, up, HW, HT, 'hex', 5, .05, .005, (a, b), (q[0] if i else 0, q[1] if i < len(cut) - 2 else 0))
    for sg in (1, -1):
        f = c + A(0, sg * .150, 0); s.shard('hot', f - A(0, sg * .015, 0), A(0, sg, 0), up, .046, .042, .034, CHUNK, 6, 2, 0, .06)
        s.loft('ember', [f - A(0, sg * .034, 0), f - A(0, sg * .014, 0), f + A(0, sg * .004, 0)], up, (.128, .134, .124), (.120, .126, .116), 'hex', 4, .03, .003)
    for i in range(6): a = i * PI / 3; o = A(0, math.cos(a), math.sin(a)); s.shard('ember', A(MH[0] - .115, 0, MZ) + o * .020, o * .9 + A(-.7, 0, 0), o, .0180, .0150, .058 * g.uniform(.85, 1.2), CHUNK, 5, 1 if i % 2 else 0)          # the socket the haft sits in


def maul_crown(s):
    """teeth on top of the head and on its far side"""
    g = s.g; c = MH; W = lambda y: np.interp(y, HY, HW); T = lambda y: np.interp(y, HY, HT)
    for i in range(3): y = -.085 + i * .085; s.shard('ember', c + A(-.01, y, T(y) * .86), A(-.30, y * .9, 1.), A(1, 0, 0), .0300, .0240, (.075 if i % 2 == 0 else .100) * g.uniform(.92, 1.1), LEAF, 5, 2 if i % 2 == 0 else 1, .04)
    for i in range(3): y = -.10 + i * .10; s.shard('ember' if i % 2 else 'hot', c + A(W(y) * .86, y, 0), A(1., y * .8, .10 * (1 if i % 2 else -1)), A(0, 0, 1), .0280, .0240, (.050 if i % 2 else .070) * g.uniform(.9, 1.1), CHUNK if i % 2 else LEAF, 5, 2 if i % 2 == 0 else 1, .0)
    for i in range(3): y = -.10 + i * .10; s.shard('hot', c + A(.02, y, -T(y) * .84), A(.1, y * .5, -1.), A(1, 0, 0), .0130, .0110, .045 * g.uniform(.8, 1.2), THORN, 4, 0)


# ---------------------------------------------------------------- Ember claws: four talons

TLEN = (.80, 1., .94, .74)                             # unequal, and spread like a hand, so four points show from the side too
TALON = lambda q, k=1.: [A(L + .085, q * .030, .030), A(L + .085 + .065 * k, q * .046, .052 + q * .006), A(L + .085 + .175 * k, q * .066, .050 + q * .016), A(L + .085 + .285 * k, q * .086, .026 + q * .026), A(L + .085 + .370 * k, q * .100, -.022 + q * .034), A(L + .085 + .415 * k, q * .108, -.066 + q * .040)]
TDEP = (.0150, .0270, .0275, .0225, .0140, .0005); TTHK = (.0090, .0135, .0130, .0110, .0070, .0004)


def claws_talons(s):
    """four sabre talons from the knuckles, 38 cm past them: burning at the root, red in the middle, black at the point"""
    g = s.g; up0 = (0, 0, 1)
    for i in range(4):
        P = TALON(i - 1.5, TLEN[i])
        for slot, span in (('hot', (0., .36)), ('ember', (.34, .70)), ('iron', (.68, 1.))): s.loft(slot, P, up0, TTHK, TDEP, 'claw', 6, .05, .004, span, keep=2)
        p = P[0]; s.shard('hot', p - A(.030, 0, .004), A(.6, 0, .8), (1, 0, 0), .0120, .0110, .040 * g.uniform(.9, 1.15), CHUNK, 5, 1)          # the glowing socket on the knuckle
        C = curve(P, 30); q = s.at(C, .30, up0); s.shard('ember', q[0] + q[2] * .022, q[1] + q[2] * .35, q[2], .0100, .0090, .060, LEAF, 4, 0)


# ---------------------------------------------------------------- Ember blade: one long clean edge

def ember_blade(s):
    """90 cm from the back of the wrist to the point, smooth along its whole edge; the broken crystal stays at its root"""
    s.blade('hot', (.080, 0, .084), (.980, 0, .046), .062, .034, (0, 0, 1), 24, .045, .20)
    s.blade('ember', (L * .66, .022, .094), (L + .30, .030, .086), .034, .024, (.0, .25, 1), 12, .12); s.blade('ember', (L * .66, -.024, .090), (L + .22, -.038, .080), .032, .022, (0, -.3, 1), 10, .12)
    g = s.g
    for i in range(8): f = i / 8; x = L * .80 + .22 * f; side = 1 if i % 2 else -1; w = .060 * (1 - f * .3); s.gem('ember' if i % 3 else 'hot', A(x, side * w * .72, .082 + g.normal(0, .008)), A(1, side * .34, g.normal(0, .22)), .0105 * (1.15 - f * .4), .055 * (1.2 - f * .4), 5, (.5, .75), small=i % 3 == 0)


# ---------------------------------------------------------------- Storm cannon: three prongs around an open muzzle

def storm_prongs(s):
    """three long prongs of storm crystal that stand off the fist and lean in at their points; the ball of lightning hangs between them"""
    g = s.g
    for i in range(3):
        a = PI / 2 + i * 2 * PI / 3; o = A(0, math.cos(a), math.sin(a)); side = np.cross(A(1, 0, 0), o)
        P = [surf(L * .78, a, -.004)[0], A(L + .060, 0, 0) + o * .118, A(L + .260, 0, 0) + o * .138, A(L + .440, 0, 0) + o * .092]
        s.loft('storm', P, o, (.0400, .0500, .0400, .0006), (.0220, .0270, .0200, .0005), 'blade', 10, .05, .004)
        C = curve(P, 30); s.cord('spark', [s.at(C, u, o)[0] - o * np.interp(u, (0, .33, .66, 1), (.018, .022, .016, .001)) * .98 for u in np.linspace(.25, .97, 6)], (.0030, .0034, .0010), 4, 8, keep=1)
        for j in range(2): u = .30 + j * .28; q = s.at(C, u, o); s.shard('storm', q[0] + q[2] * .016, q[2] + q[1] * -.6, side, .0080, .0075, .050 * g.uniform(.85, 1.2), PRISM, 5, 0)


# ---------------------------------------------------------------- Void fist: square knuckles

def void_fist(s):
    """the fist of arm_parts with four blunt blocks for knuckles, so its front is square"""
    ap.void_fist(s); c = s.piv
    for i in range(4): y = (i - 1.5) * .056; s.prism('void', c + A(.070, y, .034), c + A(.176, y * 1.06, .040), .0330, 4, (.08, .10), 2, jag=.06)


# ---------------------------------------------------------------- Glass fans: a half disc of nine blades

DISH = math.radians(14)                                  # the blades stand a little out of the plane, so the fan is never only a line
FAN9 = [(math.radians(-80 + k * 20), .55 - .012 * abs(k - 4)) for k in range(9)]


def fan9(s, k, c=None, base=None, keep=2, fine=True):
    e1, e2, nf = base or (am.E1, am.E2, am.NF); th, h = FAN9[k]; d = U((e1 * math.cos(th) + e2 * math.sin(th)) * math.cos(DISH) + nf * math.sin(DISH)); n = U(nf - d * (nf @ d))
    am.fan_blade(s, am.FAN_C if c is None else c, 0., h, .072, (d, np.cross(n, d), n), keep, fine)


def fans_front(odd):
    def f(s):
        for k in range(9):
            if k % 2 == odd: fan9(s, k, fine=k in (0, 4, 8))
        if not odd:
            s.prism('ice', am.FAN_C - am.NF * .034, am.FAN_C + am.NF * .034, .0260, 6, (.3, .3), 2); s.prism('crack', am.FAN_C - am.NF * .040, am.FAN_C + am.NF * .040, .0105, 4, (.4, .4), 1)
            for i in range(8): a = i * PI / 4; o = am.E1 * math.cos(a) + am.E2 * math.sin(a); s.shard('ice', am.FAN_C + o * .020, o + am.NF * (.5 if i % 2 else -.5), am.NF, .0110, .0090, .058 * s.g.uniform(.85, 1.2), THORN, 5, 1 if i % 2 else 0)
    return f


# ---------------------------------------------------------------- tables

PIVOT = {'arm_glass_kite': A(L * .55, 0, 0), 'arm_maul_haft': A(L * .90, 0, MZ), 'arm_maul_head': MH, 'arm_maul_crown': MH, 'arm_claws_talons': A(L + .085, 0, .030),
         'arm_storm_prongs': A(L * .80, 0, 0), 'arm_ember_blade': A(L * .72, 0, .078), 'arm_void_fist': FIST, 'arm_fans_front_a': FIST, 'arm_fans_front_b': FIST}
PARTS = {'arm_glass_kite': glass_kite, 'arm_whip_link': whip_link, 'arm_whip_tip': whip_tip, 'arm_hook_link': hook_link, 'arm_hook_head': hook_head,
         'arm_maul_haft': maul_haft, 'arm_maul_head': maul_head, 'arm_maul_crown': maul_crown, 'arm_claws_talons': claws_talons, 'arm_ember_blade': ember_blade,
         'arm_storm_prongs': storm_prongs, 'arm_void_fist': void_fist, 'arm_fans_front_a': fans_front(0), 'arm_fans_front_b': fans_front(1)}
