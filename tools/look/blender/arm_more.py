"""Look Revamp: the last four forms of the crystal gauntlets (built by arm_forms.py): Ember maul, Storm spear, Void hook, Glass fans.

Axes, slots, levels and pivots as in arm_forms.py: the arm points along +x (elbow 0, wrist L), +y is the thumb side, +z the back
of the hand. Loose parts (the thrown spear, the link and the head of the hook, the flying fan) point along +y, which is ahead in
the game. The same pivots stand in LookArmRules.Forms.cs.
"""
import math
import numpy as np
import arm_forms as af
from arm_forms import A, U, L, PI, FIST, surf, curve, cover, LEAF, THORN, PRISM, CHUNK

SWAP = np.array([[0., 1, 0], [1, 0, 0], [0, 0, 1]])          # along the arm becomes ahead, for loose parts


# ---------------------------------------------------------------- Ember maul

HEAD = FIST + A(.050, 0, 0)
HW = (.118, .140, .104, .092, .104, .140, .118); HT = (.112, .134, .100, .088, .100, .134, .112); HY = (-.300, -.235, -.115, 0., .115, .235, .300)


def maul_roots(s):
    s.bracer('hot'); g = s.g
    for i in range(5): b = (i - 2) * .46; s.root('ember' if i % 2 else 'hot', [(L * .52 - f * L * .50, PI / 2 + b * (.45 + f * 1.2) + math.sin(f * 7 + i * 2.1) * .14) for f in np.linspace(0, 1, 6)], .0078, .0018, .004, 11, 6, 1)
    cover(s, 'ember', L * .70, L * 1.00, 10, .0260, .070, .34, (0, 6.283), t=.62, prof=CHUNK, sides=5, jit=.14, keep=lambda i: 2 if i % 3 == 0 else 1, bend=.06)
    cover(s, 'ember', L * .04, L * .38, 9, .0200, .072, .42, (.05, 3.09), prof=LEAF, jit=.12); cover(s, 'hot', L * .66, L * .96, 5, .0100, .050, .80, (0, 6.283), prof=THORN, keep=lambda i: 0, seed=2)


def maul_head(s):
    """the hammer: a block of burning rock across the fist, a striking face on each side, the fire showing in its joints"""
    g = s.g; c = HEAD; up = A(0, 0, 1); P = [c + A(0, y, 0) for y in HY]
    s.loft('hot', P, up, [w * .88 for w in HW], [t * .88 for t in HT], 'hex', 9, .02, .002)
    cut = [0., .15, .34, .50, .66, .85, 1.]
    for i in range(len(cut) - 1): a, b = cut[i] + (.012 if i else 0), cut[i + 1] - .012 * (i < len(cut) - 2); q = [g.uniform(.10, .30) * (1 if j % 2 else -1) for j in (i, i + 1)]; s.loft('ember', P, up, HW, HT, 'hex', 5, .05, .005, (a, b), (q[0] if i else 0, q[1] if i < len(cut) - 2 else 0))
    for sg in (1, -1):          # the two faces: a ring of teeth around a hot heart
        f = c + A(0, sg * .300, 0); s.shard('hot', f - A(0, sg * .02, 0), A(0, sg, 0), up, .056, .052, .050, CHUNK, 6, 2, 0, .06)
        s.loft('ember', [f - A(0, sg * .060, 0), f - A(0, sg * .030, 0), f + A(0, sg * .004, 0)], up, (.150, .156, .146), (.142, .148, .138), 'hex', 4, .03, .003)          # the rim of the face
        for i in range(3): w = i * PI / 3; o = A(math.cos(w), 0, math.sin(w)); s.cord('hot', [f + A(0, sg * .008, 0) - o * A(.120, 0, .112), f + A(0, sg * .012, 0), f + A(0, sg * .008, 0) + o * A(.120, 0, .112)], (.0050, .0080, .0050), 4, 5, keep=1)
    for i in range(6):         # scales that run back from the block over the wrist
        a = i * 2 * PI / 6 + .2; s.scale('ember' if i % 3 else 'hot', L * .98 - .012 * (i % 2), a, .0230, .090 * g.uniform(.85, 1.2), .50, -1, .6, .010, LEAF, 1 if i % 2 else 2, .10, 5)


def maul_crown(s):
    """spikes on top of the block and on its front, so a blow has teeth"""
    g = s.g; c = HEAD; W = lambda y: np.interp(y, HY, HW); T = lambda y: np.interp(y, HY, HT)
    for i in range(3): y = -.14 + i * .14; h = (.120 if i % 2 == 0 else .150) * (1.15 - 1.4 * abs(y)); s.shard('ember', c + A(-.01, y, T(y) * .86), A(-.38, y * .9, 1.), A(1, 0, 0), .0400, .0300, h * g.uniform(.92, 1.1), LEAF, 5, 2 if i % 2 == 0 else 1, .04)
    for i in range(3): y = -.20 + i * .20; s.shard('ember' if i % 2 else 'hot', c + A(W(y) * .86, y, 0), A(1., y * .8, .10 * (1 if i % 2 else -1)), A(0, 0, 1), .0340, .0300, (.085 if i % 2 else .120) * g.uniform(.9, 1.1), CHUNK if i % 2 else LEAF, 5, 2 if i % 2 == 0 else 1, .0)
    for i in range(3): y = -.19 + i * .19; s.shard('hot', c + A(.02, y, -T(y) * .84), A(.1, y * .5, -1.), A(1, 0, 0), .0150, .0130, .060 * g.uniform(.8, 1.2), THORN, 4, 0)
    for i in range(2): y = -.10 + i * .20; s.shard('hot', c + A(-.03, y + .02, T(y) * .84), A(-.5, 0, 1.), A(1, 0, 0), .0110, .0100, .075, THORN, 4, 0)


def maul_cinders(s):
    """glowing stones that circle the forearm behind the hammer"""
    g = s.g
    for i in range(12): a = i * 2.39996; r = g.uniform(.120, .185); s.shard('hot' if i % 3 == 0 else 'ember', s.piv + A(g.uniform(-.21, -.09), math.cos(a) * r, math.sin(a) * r), g.normal(0, 1, 3), g.normal(0, 1, 3), g.uniform(.011, .020), g.uniform(.010, .017), g.uniform(.030, .055), CHUNK, 5, 2 if i % 4 == 0 else 1 if i % 2 else 0, jag=.2)


# ---------------------------------------------------------------- Storm spear

SPEAR = 1.15          # from the fist to the point


def spear_body(s, x0, tail):
    """shaft, branching head and point along +x from x0; tail: how far the shaft runs back behind x0"""
    g = s.g; n = 6; xs = np.linspace(x0 - tail, x0 + .80, n + 1)
    for i in range(n):
        a, b = A(xs[i], 0, 0), A(xs[i + 1], 0, 0); s.prism('storm', a + A(.006, 0, 0), b - A(.006, 0, 0), .0210 if i % 2 else .0180, 6, (.10, .10), 2)
        s.prism('spark', b - A(.016, 0, 0), b + A(.016, 0, 0), .0125, 4, (.45, .45), 1)
        for k in range(2): w = i * 1.3 + k * PI; o = A(0, math.cos(w), math.sin(w)); s.shard('storm', a + A(.03 + .05 * k, 0, 0) + o * .012, A(.9, 0, 0) + o * .55, o, .0085, .0080, .058 * g.uniform(.8, 1.2), PRISM, 6, 0)
    h0 = x0 + .78; P = [A(h0, 0, 0), A(h0 + .08, 0, 0), A(h0 + .20, 0, 0), A(x0 + SPEAR, 0, 0)]
    s.loft('storm', P, (0, 0, 1), (.0200, .0620, .0480, .0005), (.0200, .0360, .0280, .0005), 'dia', 10, .05, .004)
    for sg in (1, -1): s.cord('spark', [A(h0 + .02 + f * .34, sg * np.interp(f, (0, .25, .6, 1), (.021, .063, .046, .002)), 0) for f in np.linspace(0, 1, 7)], (.0030, .0034, .0010), 4, 9, keep=1)
    for i in range(4):          # the branches: storm crystal forks
        w = i * PI / 2 + PI / 4; o = A(0, math.cos(w), math.sin(w)); b = A(h0 - .02, 0, 0) + o * .016; h = .23 if i % 2 == 0 else .16
        s.loft('storm', [b, b + A(.03, 0, 0) + o * h * .30, b + A(h * .55, 0, 0) + o * h * .42, b + A(h * 1.05, 0, 0) + o * h * .36], np.cross(o, (1, 0, 0)), (.0125, .0150, .0105, .0004), (.0125, .0150, .0105, .0004), 'dia', 7, .06, .003, keep=2 if i % 2 == 0 else 1)
    for i in range(8): w = i * PI / 4; o = A(0, math.cos(w), math.sin(w)); s.shard('storm', A(h0 - .03, 0, 0) + o * .018, A(-.75, 0, 0) + o * .7, o, .0100, .0095, .066 * g.uniform(.8, 1.25), PRISM, 6, 1 if i % 2 else 0)


def spear_roots(s):
    s.bracer('storm'); g = s.g
    for i in range(5): a = PI / 2 + (i - 2) * .60; s.root('storm', [(-.015 + (L * 1.02 + .015) * f, a + math.sin(f * 6.5 + i * 1.9) * .40 * (1 - .6 * abs(f - .5))) for f in np.linspace(0, 1, 7)], .0072, .0036, .004, 13, 6, 2 if i % 2 else 1)
    cover(s, 'storm', L * .04, L * .98, 18, .0100, .062, .80, (-.4, 3.54), back=1, t=1., prof=PRISM, sides=6, jit=.2, keep=lambda i: 1 if i % 2 else 0)


def spear_grip(s):
    """prisms that close over the fist and hold the shaft"""
    g = s.g; n = 7; tip = FIST + A(.150, 0, 0)
    for i in range(n):
        a = i * 2 * PI / n + .2; o = A(0, math.cos(a), math.sin(a)); side = A(0, -math.sin(a), math.cos(a)); belly = FIST + A(.020 + .012 * (i % 2), 0, 0) + o * .086; foot = surf(L * .90, a, -.002)[0]
        s.prism('storm', foot, belly + A(.026, 0, 0) + o * .004, .0165, 6, (.10, .20)); s.prism('storm', belly - A(.030, 0, 0) + o * .002, tip - A(.020, 0, 0) + o * .024, .0145, 6, (.20, .14)); s.shard('storm', belly, o + A(-.45, 0, 0), side, .0120, .0120, .070 * g.uniform(.85, 1.25), PRISM, 6, 1 if i % 2 else 0)
    s.prism('spark', tip - A(.03, 0, 0), tip + A(.02, 0, 0), .0300, 6, (.42, .42), 1)


def spear_shaft(s): spear_body(s, FIST[0] + .10, .0)


def spear_ring(s):
    n = 6
    for i in range(n): a = i * 2 * PI / n; o = A(0, math.cos(a), math.sin(a)); q = np.cross(A(1, 0, 0), o); c = s.piv + o * .070; s.prism('storm', c - q * .030, c + q * .030, .0105, 6, (.26, .26), 2 if i % 2 else 1); s.shard('spark' if i % 2 else 'storm', c + o * .004, o + A(.8, 0, 0), q, .0065, .0065, .050, PRISM, 4, 0)


def spear_loose(s):
    """the thrown spear: pivot where the fist held it, pointing ahead"""
    s.fix = (SWAP, A(0, 0, 0)); spear_body(s, .10, .34)


# ---------------------------------------------------------------- Void hook

def hook_spikes(s):
    s.bracer('voidlit'); g = s.g
    cover(s, 'void', L * .96, -.015, 36, .0250, .090, .46, (0, 6.283), t=.62, prof=CHUNK, sides=5, jit=.18, keep=lambda i: 2 if i % 4 == 0 else 1 if i % 4 < 3 else 0, grow=lambda x, a: .62 + .38 * max(0, math.sin(a)) ** .5, bend=.06); cover(s, 'voidlit', L * .92, L * .06, 6, .0080, .040, .95, (0, 6.283), t=.8, prof=THORN, sides=4, jit=.3, keep=lambda i: 0, seed=3)
    for i in range(4):          # barbs that curl back like small anchors
        x = L * (.84 - .20 * i); p, n = surf(x, PI / 2 + .25 * (1 if i % 2 else -1), .002); h = .105 + .012 * i; s.loft('void', [p - n * .010, p + n * h * .55 + A(h * .10, 0, 0), p + n * h * .92 - A(h * .30, 0, 0), p + n * h * .70 - A(h * .85, 0, 0)], np.cross(n, (1, 0, 0)), (.0230, .0260, .0190, .0004), (.0210, .0220, .0150, .0003), 'claw', 7, .08, .004, keep=2)


def hook_fist(s):
    af.scythe_fist(s); g = s.g; c = s.piv
    for i in range(7): a = i * 2 * PI / 7; o = A(0, math.cos(a), math.sin(a)); s.shard('void', c + A(.050, 0, 0) + o * .040, A(1., 0, 0) + o * .30, o, .0260, .0230, .074 * g.uniform(.9, 1.15), CHUNK, 5, 2 if i % 2 else 1)          # the mouth the chain runs out of
    s.prism('voidlit', c + A(.060, 0, 0), c + A(.098, 0, 0), .0300, 6, (.3, .3), 1)


def hook_spool(s):
    """the winch: black stones and violet light that turn around the wrist"""
    g = s.g; n = 8
    for i in range(n):
        a = i * 2 * PI / n; o = A(0, math.cos(a), math.sin(a)); q = np.cross(A(1, 0, 0), o); c = s.piv + A(-.090, 0, 0) + o * .100
        s.shard('void', c - q * .020, q + o * .25, o, .0260, .0220, .078 * g.uniform(.9, 1.15), CHUNK, 5, 2 if i % 2 else 1, jag=.16)
        if i % 2: s.prism('voidlit', c - q * .030 - o * .012, c + q * .020 - o * .012, .0085, 4, (.3, .3), 1)
    s.cord('voidlit', [s.piv + A(-.090, math.cos(a) * .088, math.sin(a) * .088) for a in np.linspace(0, 2 * PI, 13)], (.0050, .0050), 4, 13, keep=0)


def hook_link(s):
    """one link of the chain: 11.5 cm of black crystal, light in its joints"""
    s.prism('void', A(0, -.050, 0), A(0, .052, 0), .0260, 6, (.22, .30), 2, jag=.14)
    for i, (a, y0, y1, r) in enumerate(((.6, -.040, .020, .0150), (2.7, -.018, .044, .0140), (4.6, -.036, .010, .0160))): o = A(math.cos(a), 0, math.sin(a)); s.prism('void', A(0, y0, 0) + o * .017, A(0, y1, 0) + o * .028, r, 5, (.2, .34), 1 if i < 2 else 0, jag=.14)
    for y in (-.056, .058): s.prism('voidlit', A(0, y - .012, 0), A(0, y + .012, 0), .0105, 4, (.45, .45), 1)


def hook_head(s):
    """the anchor: pivot where the last link holds it, a shank, a point ahead and two flukes that curve back"""
    g = s.g; up = (0, 0, 1)
    s.loft('void', [A(0, -.01, 0), A(0, .09, 0), A(0, .20, 0), A(0, .275, 0)], up, (.0200, .0260, .0300, .0340), (.0190, .0230, .0260, .0280), 'hex', 7, .08, .005)
    s.shard('void', A(0, .245, 0), A(0, 1, 0), up, .0340, .0270, .115, LEAF, 5, 2, 0, .12)
    for sg in (1, -1):
        P = [A(0, .245, 0), A(sg * .070, .285, 0), A(sg * .145, .262, 0), A(sg * .196, .190, 0), A(sg * .212, .095, 0)]; dep = (.0300, .0380, .0360, .0270, .0006); thk = (.0240, .0260, .0230, .0160, .0005); C = curve(P, 30)
        s.loft('void', P, up, dep, thk, 'claw', 10, .08, .005)
        s.cord('voidlit', [s.at(C, u, up)[0] + A(0, 0, 1) * np.interp(u, np.linspace(0, 1, 5), thk) * .98 for u in np.linspace(.06, .94, 7)], (.0034, .0030, .0010), 4, 9, keep=1)
        for j in range(3): u = .25 + j * .22; p, T, n, sd = s.at(C, u, up); o = sd * (1 if sd[1] > 0 else -1); s.shard('void', p + o * .020, o + T * -.4, up, .0190, .0150, .060 * g.uniform(.85, 1.15), CHUNK, 5, 1 if j == 1 else 0)
    for i in range(6): a = i * PI / 3; o = A(math.cos(a), 0, math.sin(a)); s.shard('voidlit' if i % 3 == 0 else 'void', A(0, .020, 0) + o * .016, A(0, -.55, 0) + o * .8, o, .0180, .0150, .058 * g.uniform(.85, 1.2), CHUNK, 5, 1 if i % 2 else 0)
    s.prism('voidlit', A(0, .215, 0), A(0, .275, 0), .0200, 6, (.4, .4), 1)


# ---------------------------------------------------------------- Glass fans

RF = math.radians(58); RR = math.radians(14); E1 = A(math.cos(RF), 0, math.sin(RF)); E2 = A(0, math.cos(RR), math.sin(RR)); E2 = U(E2 - E1 * (E1 @ E2)); NF = np.cross(E1, E2)          # the fans open out to the side of the arm, like the scythe: the player behind him sees their faces
B1 = A(-math.cos(RF), 0, math.sin(RF)); B2 = U(A(0, math.cos(RR), math.sin(RR)) - B1 * (B1 @ A(0, math.cos(RR), math.sin(RR)))); BACKBASE = (B1, B2, np.cross(B1, B2))


def fan_blade(s, c, th, h, w, base=(E1, E2, NF), keep=2, fine=True):
    """one blade of mirror glass from c, at an angle th in the plane of the fan"""
    e1, e2, nf = base; g = s.g; d = e1 * math.cos(th) + e2 * math.sin(th); P = [c + d * .015, c + d * h * .40, c + d * h * .80, c + d * h]; wid = (.22 * w, .62 * w, .92 * w, w, .62 * w, .0006); thk = (.0085, .0090, .0080, .0070, .0050, .0004); C = curve(P, 24); W = lambda u: np.interp(u, np.linspace(0, 1, 6), wid)
    s.loft('glass', P, nf, wid, thk, 'blade', 10, .04, .004, keep=keep); s.loft('ice', P, nf, [x * .24 for x in wid], [t * 1.5 for t in thk], 'dia', 7, .06, .003, (0., .90), keep=1)
    for sg in (1, -1): s.cord('crack', [s.at(C, u, nf)[0] + s.at(C, u, nf)[3] * sg * W(u) * 1.01 for u in np.linspace(.04, 1, 8)], (.0024, .0022, .0010), 4, 10, keep=1 if sg > 0 else 0)
    if fine: p, T, n, sd = s.at(C, .80, nf); [s.shard('ice', p + sd * sg * W(.8) * .9, sd * sg * .7 + T, nf, .0095, .0060, .050 * g.uniform(.85, 1.2), THORN, 4, 0) for sg in (1, -1)]


FRONT = [(math.radians(-58 + k * 26), .43 - .014 * abs(k - 3) ** 1.5) for k in range(7)]
BACK = [(math.radians(-30 + k * 28), .33 - .020 * abs(k - 2)) for k in range(5)]
FAN_C = FIST + A(.030, 0, 0); FAN_B = A(L * .80, 0, .030)


def fans_grip(s):
    s.bracer('glass'); g = s.g
    cover(s, 'ice', L * .02, L * .34, 12, .0125, .070, .95, (.1, 3.04), t=.8, prof=THORN, sides=5, jit=.35, keep=lambda i: 1 if i % 2 else 0); cover(s, 'glass', L * .70, L * 1.04, 12, .0190, .074, .55, (0, 6.283), t=.5, prof=LEAF, sides=5, jit=.2, keep=lambda i: 2 if i % 3 == 0 else 1)
    for i in range(6): s.root('ice', [(L * f, PI / 2 + (i - 2.5) * .42 * (1.25 - f * .45) + math.sin(f * 6 + i) * .24) for f in np.linspace(.0, 1.04, 6)], .0068, .0026, .003, 10, 6, 1 if i % 2 else 2)


def fans_front(odd):
    def f(s):
        for k, (th, h) in enumerate(FRONT):
            if k % 2 == odd: fan_blade(s, FAN_C, th, h, .078, keep=2)
        if not odd:         # the pin the blades turn on, and frost around it
            s.prism('ice', FAN_C - NF * .034, FAN_C + NF * .034, .0260, 6, (.3, .3), 2); s.prism('crack', FAN_C - NF * .040, FAN_C + NF * .040, .0105, 4, (.4, .4), 1)
            for i in range(8): a = i * PI / 4; o = E1 * math.cos(a) + E2 * math.sin(a); s.shard('ice', FAN_C + o * .020, o + NF * (.5 if i % 2 else -.5), NF, .0110, .0090, .058 * s.g.uniform(.85, 1.2), THORN, 5, 1 if i % 2 else 0)
    return f


def fans_back(s):
    for k, (th, h) in enumerate(BACK): fan_blade(s, FAN_B, th, h, .066, BACKBASE, 2 if k % 2 == 0 else 1)
    for i in range(5): a = -.4 + i * .5; o = B1 * math.cos(a) + B2 * math.sin(a); s.shard('ice', FAN_B + o * .050, o, BACKBASE[2], .0110, .0090, .060, THORN, 5, 1 if i % 2 else 0)


def fans_loose(s):
    """a fan that flies: a wide open half wheel of blades lying flat, its pivot in the middle"""
    base = (A(0, 1, 0), A(1, 0, 0), A(0, 0, 1)); c = A(0, 0, 0)
    for k in range(9): fan_blade(s, c, math.radians(-104 + k * 26), .42 - .012 * abs(k - 4), .078, base, 2, k % 2 == 0)
    s.prism('ice', c - A(0, 0, .034), c + A(0, 0, .034), .0260, 6, (.3, .3), 2); s.prism('crack', c - A(0, 0, .040), c + A(0, 0, .040), .0105, 4, (.4, .4), 1)


# ---------------------------------------------------------------- tables

PIVOT = {'arm_maul_roots': A(L * .55, 0, .05), 'arm_maul_head': FIST, 'arm_maul_crown': FIST, 'arm_maul_cinders': FIST,
         'arm_spear_roots': A(L * .55, 0, .05), 'arm_spear_grip': FIST, 'arm_spear_shaft': FIST, 'arm_spear_ring': FIST + A(.45, 0, 0),
         'arm_hook_spikes': A(L * .60, 0, .03), 'arm_hook_fist': FIST, 'arm_hook_spool': FIST,
         'arm_fans_grip': A(L * .5, 0, .05), 'arm_fans_front_a': FIST, 'arm_fans_front_b': FIST, 'arm_fans_back': A(L * .80, 0, .03)}
PARTS = {'arm_maul_roots': maul_roots, 'arm_maul_head': maul_head, 'arm_maul_crown': maul_crown, 'arm_maul_cinders': maul_cinders,
         'arm_spear_roots': spear_roots, 'arm_spear_grip': spear_grip, 'arm_spear_shaft': spear_shaft, 'arm_spear_ring': spear_ring, 'arm_spear_loose': spear_loose,
         'arm_hook_spikes': hook_spikes, 'arm_hook_fist': hook_fist, 'arm_hook_spool': hook_spool, 'arm_hook_link': hook_link, 'arm_hook_head': hook_head,
         'arm_fans_grip': fans_grip, 'arm_fans_front_a': fans_front(0), 'arm_fans_front_b': fans_front(1), 'arm_fans_back': fans_back, 'arm_fans_loose': fans_loose}
GROUPS = {'maul': 'arm_maul_', 'spear': 'arm_spear_', 'hook': 'arm_hook_', 'fans': 'arm_fans_'}
