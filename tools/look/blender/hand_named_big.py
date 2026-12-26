"""Look Revamp, run 5, second round: the ONE BIG CREST of every named pair of gauntlets.

hand_named.py draws it into glove_named_<i>_cuff. It stands on the outside of the ELBOW half of the cuff, where the family
crest sat (the game hides that one while a named pair is worn), flat in the plane (a, b), so that a camera 4 m behind him
sees its whole outline. Nothing reaches further than 8 cm from the arm (9 cm at a tip). BIG = the twelve crests,
SKIP = pairs whose small first crest at the wrist is left out, PIV = new pivots of living things, HANDX = extras of the hand.
"""
import math
import numpy as np
import hand_named as hn
from hand_named import Fr, circ, pol, leaf, zig, wing, A, L, PI, fore, HND

rad = math.radians


def brd(x=.52, out=.012, su=1., sv=1., sz=1.): return Fr(fore(L * x, PI / 2, out)[0], (su, 0, 0), (0, sv, 0), (0, 0, sz))


E = brd()
ANVIL = brd(.50, .012, -1.3, 1.25, 1.3)         # the first anvil, bigger, its horn to the elbow
ANCHOR = brd(.38)
WING = brd(.62)
HEAD = brd(.72, .010)
KILN = brd(.42)
RING = brd(.80)
COMB = brd(.64)
SUN_C, KILN_C = (-.012, .032), (.000, .028)


def big0(s):        # Dawnsplitter: a flat sun disc cut in two halves, light in the gap, short rays
    c = SUN_C; R = .031; g = .007
    for sg in (-1, 1):
        s.poly('nm', E, [(c[0] + sg * (g + R * math.cos(a)), c[1] + R * math.sin(a)) for a in np.linspace(-PI / 2, PI / 2, 9)], .012, 0, .12)
        s.poly('na', E, [(c[0] + sg * (g + .004 + (R - .010) * math.cos(a)), c[1] + (R - .010) * math.sin(a)) for a in np.linspace(-PI / 2, PI / 2, 7)], .017, 0, .3)
        for ang in (-58, -29, 0, 29, 58):
            a = ang if sg > 0 else 180 - ang; Lp, Rp = leaf((c[0] + sg * g + R * math.cos(rad(a)), c[1] + R * math.sin(rad(a))), a, .014, .012, 3); s.strip('nb', E, Lp, Rp, .007, 0, .4)
    s.strip('nb', E, [(c[0] - .003, c[1] - R), (c[0] - .003, c[1] + R + .004)], [(c[0] + .003, c[1] - R), (c[0] + .003, c[1] + R + .004)], .006, 0, .0)


def big1(s):        # Thunderhead: a flat cloud cap of five round lobes over the elbow, one bolt hangs from it
    for c, r in (((-.082, .046), .020), ((-.056, .044), .024), ((-.028, .047), .021), ((-.002, .044), .024), ((.024, .049), .018)): s.disc('na', E, c, r, .030, n=10, bev=.4)
    s.strip('nm', E, [(-.100, .030), (.042, .030)], [(-.096, -.004), (.038, -.004)], .026, 0, .12)
    s.rib('nb', E, zig((.036, .052), (.112, .030), 3, .012), [.026, .024, .019, .004], .008, 0, .3)


def big2(s):        # Null Anvil: a square black anvil block, its horn points back, the violet seam round its waist
    old = hn.FIN; hn.FIN = ANVIL
    try: hn.cuff2(s)
    finally: hn.FIN = old


def big3(s):        # Pale Aegis: a tall kite shield stands off the forearm, its point to the hand
    K = [(-.100, .030), (-.085, .060), (-.050, .068), (-.010, .062), (.060, .040), (.105, .018), (.060, .004), (-.060, .000), (-.095, .008)]; c = np.mean(K, 0)
    s.poly('nm', E, K, .012, 0, .15); s.poly('na', E, [tuple(c + (A(*p) - c) * .74) for p in K], .016, 0, .3)
    s.strip('nm', E, [(-.088, c[1] + .008), (.090, c[1] - .014)], [(-.088, c[1] + .014), (.090, c[1] - .010)], .019, 0, .1)
    s.disc('nb', E, (c[0] - .020, c[1] + .012), .0095, .025, n=8, bev=.35)


def big4(s):        # Cinder Kin: the head of the coal beast in profile, its jaw open to the hand, fire in its throat
    T = .030; H = HEAD
    s.strip('nk', H, [(-.074, .046), (-.052, .066), (-.020, .066), (.020, .060), (.066, .050)], [(-.074, .026), (-.052, .036), (-.020, .042), (.020, .046), (.066, .046)], T, 0, .25)
    s.strip('nk', H, [(-.074, .026), (-.044, .024), (-.012, .021), (.050, .016)], [(-.074, .002), (-.044, .002), (-.012, .004), (.050, .008)], T * .85, 0, .25)
    s.strip('nb', H, [(-.070, .037), (-.040, .038), (-.022, .038)], [(-.070, .022), (-.040, .022), (-.022, .024)], T * .5, 0, .0)
    for z in (-1, 1):
        for u in (.000, .018, .036, .054): s.strip('na', H, [(u - .0055, .047), (u, .031)], [(u + .0055, .047), (u, .031)], .007, z * .009, .3, keep=1 if z < 0 else 2)
        for u in (.008, .026, .042): s.strip('na', H, [(u - .005, .017), (u, .030)], [(u + .005, .017), (u, .030)], .007, z * .008, .3, keep=1 if z < 0 else 2)
        for ang, ln in ((104, .018), (136, .017)): Lp, Rp = leaf((-.052 + (ang - 104) * -.0004, .060), ang, ln, .015, 3); s.strip('nm', H, Lp, Rp, .008, z * .009, .35)
    s.strip('nm', H, [(-.080, .050), (-.080, .002)], [(-.072, .048), (-.072, .002)], T + .006, 0, .15)       # the collar it grows out of


def claws4(s):      # three claws of coal over the knuckles
    for t in (-.024, 0, .024):
        P = [HND.p(.034, t, .002), HND.p(.050, t, .010), HND.p(.068, t, .011), HND.p(.084, t * 1.05, .004)]
        s.tube('na', P, [.0078, .0066, .0045, .0012], 5); s.ball('nk', P[0], .0095, axis=tuple(HND.n))


def big5(s):        # Skein's Tongue: one big ring of wire stands over the wrist half, a bright bead on its top (Thunderhead is a cloud at the elbow)
    c = (0, .035)
    s.hoop('na', RING, c, .028, .0080, .010, n=16); s.hoop('nm', RING, c, .0195, .004, .013, n=12)
    s.ball('nb', RING.p(0, .065), .0060, axis=(0, 1, 0)); s.strip('nm', RING, [(-.022, -.004), (-.018, .012)], [(.022, -.004), (.018, .012)], .022, 0, .15)


def big6(s):        # Harrow: a comb of six tall thin teeth along the whole outer side, swept to the elbow (Null Anvil is one block)
    s.strip('nk', COMB, [(-.074, -.004), (-.074, .010)], [(.076, -.004), (.076, .010)], .022, 0, .15)
    for i, u in enumerate((-.060, -.036, -.012, .012, .036, .060)):
        h = .060 - .0035 * i; Lp, Rp = leaf((u, .006), 112, h, .0125, 4); s.strip('na' if i % 2 == 0 else 'nk', COMB, Lp, Rp, .009, 0, .35)


def big7(s):        # Long Winter: a straight wall of five ice teeth, every one of another height
    s.base(E, -.080, .046, .008); tips = []
    for i, (u, h) in enumerate(zip((-.064, -.040, -.016, .008, .031), (.046, .074, .056, .077, .040))):
        w = .0108; tips.append((u, h - .005)); s.strip('na', E, [(u - w, .002), (u - w * .8, h * .68), (u, h)], [(u + w, .002), (u + w * .8, h * .68), (u, h)], .015 - .0015 * (i % 3), (i % 2 - .5) * .004, .5)
    for t in tips: s.ball('nb', E.p(t[0], t[1], 0), .0034, keep=1, axis=(0, 0, 1))


def big8(s):        # Kiln Heart: a tall lantern stands over the elbow, fire in its window, a ring to carry it (Cinder Kin is a long head)
    c = KILN_C; T = .030; K = KILN
    s.strip('nm', K, [(-.030, .000), (-.030, .048)], [(.030, .000), (.030, .048)], T, 0, .12)
    s.strip('nk', K, [(-.040, .046), (0, .060)], [(.040, .046), (0, .060)], T + .004, 0, .2)
    for z in (-1, 1): s.strip('nb', K, [(-.020, c[1] - .016), (-.020, c[1] + .014)], [(.020, c[1] - .016), (.020, c[1] + .014)], .003, z * (T / 2 + .0012), .2)
    s.hoop('nm', K, (0, .0655), .0065, .0032, .006, n=10)
    for x in (.50, .56): s.tube('nb', [fore(L * x, 2 * PI * j / 16, .0195)[0] for j in range(17)], [.0052] * 17, 5)       # its lantern light as a full bright band round the cuff
    s.strip('nk', K, [(-.038, -.005), (-.038, .003)], [(.038, -.005), (.038, .003)], T + .006, 0, .1)


def big9(s):        # Rod of Nine: three upright rods, three separate dark rings on each, a ball head
    s.strip('nm', E, [(-.050, .010), (.050, .010)], [(-.054, -.006), (.054, -.006)], .024, 0, .15)
    for u in (-.036, 0, .036):
        s.tube('nm', [E.p(u, .006), E.p(u, .058)], [.0046, .0040], 6)
        for v in (.018, .032, .046): s.tube('nk', [E.p(u, v - .003), E.p(u, v + .003)], [.0125, .0125], 8)
        s.ball('na', E.p(u, .062), .0088, axis=(0, 1, 0))


def big10(s):       # Undertow: a chain wound three times round the cuff, an anchor whose flukes stand off at the elbow
    for k, x in enumerate((.56, .68, .80)):
        P = [fore(L * x + .007 * math.cos(2 * PI * i / 14 + k), PI / 2 + 2 * PI * i / 14, .024)[0] for i in range(15)]
        for i in range(14): s.tube('nm', [P[i] + (P[i + 1] - P[i]) * -.08, P[i] + (P[i + 1] - P[i]) * 1.08], .0068 if i % 2 else .0046, 5, keep=1 if i % 2 == 0 else 2)
    F = ANCHOR; c = (0, .022)
    s.rib('nm', F, [(0, .0), (0, .067)], .011, .012, 0, .2)
    s.rib('nm', F, circ(c, .045, 10, rad(25), rad(155)), [.006 + .005 * math.sin(PI * i / 10) for i in range(11)], .011, 0, .25)
    for sg, ang in ((1, 240), (-1, 300)): e = pol(.045, 25 if sg > 0 else 155, c); Lp, Rp = leaf((e[0], e[1] + .008), ang, .028, .021, 3); s.strip('na', F, Lp, Rp, .010, 0, .35)


def big11(s):       # Mirage Wings: one spread wing of six glass feathers
    wing(s, WING, (.030, .004), (98, 112, 126, 140, 154, 168), (.066, .074, .084, .094, .100, .094), .021, .005)
    s.disc('nm', WING, (.030, .006), .012, .022, n=8, bev=.3)


BIG = (big0, big1, big2, big3, big4, big5, big6, big7, big8, big9, big10, big11)
SKIP = (1, 2, 4, 7, 8, 9)
HANDX = {4: claws4}
# living things that moved with their crest: the anvil's grit, the beast's eye, the kiln's fire, the arc between the rods
PIV = {2: (ANVIL, (0, .016, 0)), 4: (brd(.72, .010, .45, 1., 1.3), (-.012 / .45, .054, 0)), 8: (brd(.42, .012, 1., 1., 1.05), (KILN_C[0] - .004, KILN_C[1] - .004, 0)),
       9: (Fr(E.p(0, .0455), (1.24, 0, 0), (0, .3, 0), (0, 0, 1)), (0, 0, 0))}
