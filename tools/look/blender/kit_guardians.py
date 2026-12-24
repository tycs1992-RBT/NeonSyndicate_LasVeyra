"""Look Revamp, sprint F3: the dress of the six guardians of the hidden places (read in the game by GuardianLook.cs).

blender -b --factory-startup -t 4 -P kit_guardians.py -- bake <out folder for the .bytes>
blender -b --factory-startup -t 4 -P kit_guardians.py -- show <kit folder> <picture folder> [sheets] [outline] [rows]

A guardian is a captain of the crystal crews (the people rig at Height 1.2, the whole body scaled to 1.3) who wears three
rigid parts on his bones, so his arms stay free:
  guard_<place>_crown  on the Head bone       what nobody else wears on his head
  guard_<place>_torso  on the Chest bone      shoulders and the piece on his back (they do not ride on the arms)
  guard_<place>_arm    on the right Forearm   the weapon grown over his right arm, pointing past the hand
and one part all six share: guard_seal, the crystal casket he stands in until his ward is broken.
Slots: rock, stone, iron, gild, crystal, lamp (five materials a guardian at most). One level of detail: there is one guardian.
Numbers are in the game's space (x right, y up, z forward, metres) on the rig at rest; every part is written around its bone.
Every piece is a closed solid whose faces look outwards (the game draws one side of a face only).
The pictures of `show` stand in for the game: colours for materials, flat shapes for the signs. The game was not run.
"""
import sys, os, math, struct
import numpy as np
sys.dont_write_bytecode = True
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import kitlib
import horde_boss_parts as hb
from horde_boss_parts import A, U, PI, frame

PLACES = ['kiln', 'choir', 'tide', 'cage', 'rime', 'well']
TITLES = ['Slag Warden', 'Bell Warden', 'Drowned Warden', 'Cage Warden', 'Rime Warden', 'Well Warden']
FAMILY = ['ember', 'glass', 'void', 'storm', 'ember', 'ember']
# The people rig at Height 1.2, Bulk 1.4 (RigLayout.From): where the three bones stand at rest.
HEAD, CHEST, FORE = (0, 1.956, 0), (0, 1.548, 0), (0.2514, 1.428, 0)
BODY = 1.3 / 1.2            # the whole body is scaled by this in the game
# Parts of older bosses a guardian also wears: file, level, bone, place, turn (degrees about x, y, z), size, mirrored too.
BORROWED = {
    'tide': [('boss_castellan_mantle', 1, 'chest', (0, .16, .02), (0, 0, 180), .55, True)],
    'cage': [('boss_valve_valve', 1, 'chest', (0, .10, -.36), (0, 180, 0), .50, False)],
}


class G(hb.Grow):
    """The piece helpers of the horde boss parts, and a few more."""

    def box(s, slot, c, size, turn=0., lean=0., rnd=None):
        """a block around c; turn about y and lean about z in degrees"""
        x, y, z = np.asarray(size, float) / 2; V = np.array([(i * x, j * y, k * z) for i in (-1, 1) for j in (-1, 1) for k in (-1, 1)])
        a = math.radians(lean); V = np.stack([V[:, 0] * math.cos(a) - V[:, 1] * math.sin(a), V[:, 0] * math.sin(a) + V[:, 1] * math.cos(a), V[:, 2]], 1)
        a = math.radians(turn); V = np.stack([V[:, 0] * math.cos(a) + V[:, 2] * math.sin(a), V[:, 1], -V[:, 0] * math.sin(a) + V[:, 2] * math.cos(a)], 1)
        F = [(0, 1, 3), (0, 3, 2), (4, 6, 7), (4, 7, 5), (0, 4, 5), (0, 5, 1), (2, 3, 7), (2, 7, 6), (0, 2, 6), (0, 6, 4), (1, 5, 7), (1, 7, 3)]
        s.put(slot, np.asarray(c, float) + np.array([A(*v) for v in V]), F)

    def turn(s, slot, p, d, prof, n=10, smooth=True):
        """a turned piece: the outline prof of (radius, height along d) goes once round the axis from p along d"""
        d, a, b = frame(d); an = np.arange(n) * 2 * PI / n; m = len(prof); p = np.asarray(p, float)
        V = np.array([p + d * h + (math.cos(q) * a + math.sin(q) * b) * r for r, h in prof for q in an]); F = []
        for i in range(m - 1):
            for j in range(n):
                e, f, g, h2 = i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n, (i + 1) * n + j; F += [(e, f, g), (e, g, h2)]
        F = np.array(F); nrm = np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]]); mid = V[F].mean(1) - p; rad = mid - np.outer(mid @ d, d)
        far = np.argmax(np.linalg.norm(rad, axis=1) * (np.linalg.norm(nrm, axis=1) > 1e-9))
        if nrm[far] @ rad[far] < 0: F = F[:, ::-1]
        s.k.add(V - s.o, F, None, smooth, slot)

    def hoop(s, slot, c, d, R, r, n=14, seg=5):
        """a closed ring of radius R around c, lying across d"""
        d, a, b = frame(d); c = np.asarray(c, float); s.turn(slot, c, d, [(R + r * math.cos(q), r * math.sin(q)) for q in np.linspace(0, 2 * PI, seg + 1)], n)

    def bell(s, slot, top, h, mouth, n=10):
        """a hanging bell with a thick wall: top is its crown, h its height, mouth the radius of its lip"""
        m = mouth; s.turn(slot, top, A(0, -1, 0), [(0, 0), (.30 * m, .02 * h), (.50 * m, .16 * h), (.62 * m, .55 * h), (m, h), (.84 * m, .98 * h), (.50 * m, .55 * h), (.36 * m, .22 * h), (0, .16 * h)], n)

    def post(s, slot, p, d, L, r, n=6):
        """a plain column from p along d with flat ends (basalt, a mast, a stack)"""
        s.turn(slot, p, d, [(0, 0), (r, 0), (r, L), (0, L)], n, False)


# ---------------------------------------------------------------------- 1. Kiln: the Slag Warden (slag and fire)

def kiln_crown(k):
    g = G(k, HEAD)
    g.turn('rock', A(0, 2.02, -.01), A(0, 1, -.06), [(.185, 0), (.205, .06), (.19, .16), (.13, .25), (.115, .34), (.135, .37), (.085, .37), (.08, .30), (0, .30)], 9, False)   # a furnace hood with a short stack
    g.turn('lamp', A(0, 2.02, -.01), A(0, 1, -.06), [(0, .31), (.078, .31), (0, .335)], 8, False)                                                               # the fire in its mouth
    for x in (-1, 1):
        g.limb('rock', [A(x * .15, 2.10, 0), A(x * .31, 2.17, -.02), A(x * .41, 2.33, -.04), A(x * .43, 2.52, -.05)], (.075, .068, .055, .04), 6)                # two horn vents
        g.gem('lamp', A(x * .43, 2.55, -.05), (.045, .05, .045), 6)
        for i, (q, l) in enumerate(((35, .13), (75, .19), (120, .15), (160, .11))):                                                                             # slag that ran and froze
            a = math.radians(q); g.shard('rock', A(x * .19 * math.sin(a), 2.05, -.19 * math.cos(a) * .9 - .01 if q > 90 else .19 * math.cos(a) * .2), A(x * .1, -1, 0), l, .032, 5, .6, .9)
    g.gem('lamp', A(0, 2.115, .178), (.05, .022, .02), 6)                                                                                                        # a slit of fire for a visor


def kiln_torso(k):
    g = G(k, CHEST)
    g.blob('rock', A(0, 1.62, -.27), (.36, .37, .19), 2, .26)                                                                                                    # the furnace on his back
    g.turn('rock', A(-.24, 1.55, -.31), A(-.05, 1, -.03), [(0, 0), (.19, 0), (.17, .7), (.14, 1.30), (.18, 1.36), (.185, 1.47), (.12, 1.47), (.11, 1.30), (0, 1.30)], 9, False)   # the tall stack
    g.turn('lamp', A(-.24, 1.55, -.31) + A(-.05, 1, -.03) * 1.31, A(-.05, 1, -.03), [(0, 0), (.108, 0), (0, .05)], 8, False)
    for h in (.42, .95): g.hoop('iron', A(-.24, 1.55, -.31) + A(-.05, 1, -.03) * h / math.sqrt(1.0034), A(-.05, 1, -.03), .185 - .03 * h, .022, 9, 4)
    g.turn('rock', A(.22, 1.6, -.30), A(.08, 1, -.02), [(0, 0), (.14, 0), (.12, .55), (.145, .60), (.15, .68), (.09, .68), (.085, .56), (0, .56)], 8, False)                      # the short stack
    g.turn('lamp', A(.22, 1.6, -.30) + A(.08, 1, -.02) * .565, A(.08, 1, -.02), [(0, 0), (.083, 0), (0, .04)], 7, False)
    g.pane('lamp', A(-.215, 1.95, -.165), A(-.05, 1, -.03), A(1, 0, 0), .62, .05, .03)                                                                                            # a crack of fire up the stack
    g.blob('rock', A(-.42, 1.87, .0), (.26, .18, .24), 2, .3); g.blob('rock', A(.39, 1.84, .0), (.20, .15, .20), 2, .3)                                           # slag heaped on the shoulders
    for p, d, l, r in (((-.50, 1.96, .05), (-.7, 1, .2), .34, .07), ((-.38, 2.0, -.08), (-.2, 1, -.3), .26, .06), ((-.60, 1.86, -.04), (-1, .35, -.1), .30, .065),
                       ((.47, 1.92, .04), (.8, .8, .2), .24, .055), ((.52, 1.82, -.06), (1, .2, -.2), .20, .05)):
        g.shard('crystal', A(*p), A(*d), l, r, 5, .45, .8)
    for x, y, l in ((-.52, 1.74, .16), (-.34, 1.72, .12), (.46, 1.72, .13)): g.shard('rock', A(x, y, .12), A(0, -1, .1), l, .04, 5, .6, .9)
    g.gem('lamp', A(0, 1.60, -.475), (.11, .13, .03), 6)                                                                                                         # the furnace door, seen from behind


def kiln_arm(k):
    g = G(k, FORE); x = FORE[0]
    g.turn('rock', A(x, 1.40, 0), A(0, -1, 0), [(0, 0), (.125, 0), (.14, .14), (.12, .30), (0, .30)], 7, False)                                                   # slag over the forearm
    g.blob('rock', A(x + .02, .80, .0), (.20, .27, .18), 2, .22, 2.2, False)                                                                                    # the maul: one great clinker
    g.box('iron', A(x + .02, 1.04, 0), (.30, .07, .27), 12); g.box('iron', A(x + .02, .60, 0), (.28, .06, .25), -8)
    for p, d, l, r in (((x + .16, .86, .05), (1, .2, .2), .22, .06), ((x + .12, .68, -.08), (.8, -.6, -.3), .20, .055), ((x - .02, .58, .10), (0, -1, .5), .24, .06),
                       ((x + .05, .92, -.14), (.2, .3, -1), .18, .05), ((x - .10, .74, .13), (-.5, -.2, 1), .16, .045)):
        g.shard('crystal', A(*p), A(*d), l, r, 5, .45, .8)
    g.gem('lamp', A(x + .215, .80, 0), (.03, .12, .09), 6)


# ---------------------------------------------------------------------- 2. Choir: the Bell Warden (bells and glass)

def choir_crown(k):
    g = G(k, HEAD)
    g.hoop('gild', A(0, 2.10, 0), A(0, 1, 0), .168, .022, 12, 4)
    g.turn('gild', A(0, 2.18, 0), A(0, 1, 0), [(0, 0), (.10, 0), (.075, .05), (.03, .07), (.03, .13), (0, .13)], 8, False)                                       # the stem of a tuning fork
    g.limb('gild', [A(-.085, 2.40, 0), A(-.07, 2.33, 0), A(0, 2.30, 0), A(.07, 2.33, 0), A(.085, 2.40, 0)], .028, 5)
    for x in (-1, 1):
        g.box('crystal', A(x * .085, 2.68, 0), (.05, .62, .075)); g.shard('crystal', A(x * .085, 2.97, 0), A(0, 1, 0), .13, .042, 4, .9, 1, 1, PI / 4)           # its two prongs of glass
        g.pane('crystal', A(x * .16, 2.08, -.03), A(x * .55, 1, -.25), A(x, -.5, 0), .30, .11, .02)                                                             # small wings of glass at the temples
    g.gem('lamp', A(0, 2.28, .03), (.035, .04, .03), 6)


def choir_torso(k):
    g = G(k, CHEST)
    g.blob('stone', A(0, 1.66, -.25), (.30, .30, .13), 1, .12)
    g.limb('gild', [A(-.80, 1.97, -.10), A(-.42, 2.02, -.13), A(0, 2.05, -.15), A(.42, 2.02, -.13), A(.80, 1.97, -.10)], (.04, .05, .06, .05, .04), 6)           # the yoke across his shoulders
    for x in (-1, 1):
        g.turn('gild', A(x * .78, 1.95, -.10), A(0, -1, 0), [(0, -.02), (.05, -.02), (.05, .03), (.025, .05), (.025, .09), (0, .09)], 6, False)
        g.bell('crystal', A(x * .78, 1.87, -.10), .36, .185, 10)                                                                                                 # a bell of glass on each end
        g.hoop('gild', A(x * .78, 1.535, -.10), A(0, 1, 0), .178, .016, 10, 4)
        g.gem('lamp', A(x * .78, 1.49, -.10), (.045, .06, .045), 6)                                                                                              # its clapper
        g.blob('stone', A(x * .37, 1.86, 0), (.17, .10, .17), 1, .1); g.hoop('gild', A(x * .37, 1.80, 0), A(x * .25, 1, 0), .165, .02, 10, 4)                    # plain round shoulders
    for q, l, w in ((-64, 1.12, .26), (-42, 1.30, .28), (-21, 1.02, .24), (21, 1.02, .24), (42, 1.30, .28), (64, 1.12, .26)):                                   # the organ fan of glass on his back
        a = math.radians(q); g.pane('crystal', A(.10 * math.sin(a), 1.62, -.30), A(math.sin(a), math.cos(a), -.10), A(math.cos(a), -math.sin(a), 0), l, w, .028)
        g.limb('gild', [A(.10 * math.sin(a), 1.62, -.275), A(.5 * l * math.sin(a), 1.62 + .5 * l * math.cos(a), -.31)], .016, 4)
    g.gem('lamp', A(0, 1.70, -.39), (.09, .09, .03), 8)


def choir_arm(k):
    g = G(k, FORE); x = FORE[0]
    g.turn('gild', A(x, 1.40, 0), A(0, -1, 0), [(0, 0), (.105, 0), (.115, .05), (.10, .09), (.10, .22), (.12, .26), (.105, .30), (0, .30)], 8)
    g.bell('crystal', A(x + .13, 1.22, 0), .15, .075, 8); g.gem('lamp', A(x + .13, 1.06, 0), (.02, .03, .02), 6)                                                # a small bell at the wrist
    g.pane('crystal', A(x, 1.13, 0), A(0, -1, 0), A(0, 0, 1), .86, .19, .035, .3)                                                                              # the long blade of glass
    g.limb('gild', [A(x, 1.12, 0), A(x, .72, 0)], .017, 4)
    g.box('gild', A(x, 1.09, 0), (.07, .035, .25))


# ---------------------------------------------------------------------- 3. Tide: the Drowned Warden (wet stone and undertow)

def tide_crown(k):
    g = G(k, HEAD); c = np.array([0, 2.20, -.10]); tilt = math.radians(24)

    def P(q, R=.37): a = math.radians(q); return A(c[0] + R * math.cos(a), c[1] + R * math.sin(a) * math.cos(tilt), c[2] - R * math.sin(a) * math.sin(tilt))
    arc = np.linspace(205, 28, 10)                                                                                                                              # a broken ring arch, open below, one end gone
    for i in range(len(arc) - 1):
        p, q = P(arc[i]), P(arc[i + 1]); g.post('rock', p, q - p, np.linalg.norm(q - p) * .97, .075 - .0025 * i, 6)
    for q, l in ((28, .22), (40, .16), (20, .12)): g.shard('crystal', P(q), P(q - 30) - P(q) + A(0, .05, 0), l, .045, 5, .5, .8)
    g.gem('lamp', P(205, .37) + A(0, -.07, 0), (.04, .06, .04), 6)                                                                                               # a drop of light hangs from the low end
    g.hoop('iron', A(0, 2.08, 0), A(0, 1, 0), .168, .024, 10, 4)
    for x in (-1, 1): g.post('rock', A(x * .17, 2.07, -.04), P(205 if x < 0 else 335, .33) - A(x * .17, 2.07, -.04), .16, .04, 5)


def tide_torso(k):
    g = G(k, CHEST)
    for x in (-1, 1):                                                                                                                                           # basalt columns that droop from the shoulders
        for i, (y, z, l, r, dy) in enumerate(((1.90, .04, .50, .085, -.38), (1.93, -.10, .62, .095, -.30), (1.84, -.02, .42, .075, -.62), (1.80, .11, .34, .065, -.75), (1.97, .0, .34, .08, -.05))):
            g.post('rock', A(x * .27, y, z), A(x, dy, -.12 + .1 * i), l, r, 6)
        g.shard('crystal', A(x * .62, 1.72, -.06), A(x * .5, -1, 0), .26, .05, 5, .5, .8); g.shard('crystal', A(x * .50, 1.60, .08), A(x * .2, -1, .1), .18, .04, 5, .5, .8)
    g.blob('rock', A(0, 1.68, -.26), (.33, .30, .15), 1, .2)
    for i, x in enumerate((-.30, -.15, 0, .15, .30)):                                                                                                           # chains and weed that hang to the knee
        end = .78 + .08 * (i % 2); g.limb('iron', [A(x, 1.55, -.30), A(x * 1.25, 1.15, -.36), A(x * 1.5, end, -.33)], (.032, .028, .022), 5)
        g.gem('lamp' if i == 2 else 'crystal', A(x * 1.5, end - .05, -.33), (.04, .07, .04), 6)
    g.gem('lamp', A(0, 1.70, -.415), (.07, .10, .03), 6)


def tide_arm(k):
    g = G(k, FORE); x = FORE[0]
    g.turn('rock', A(x, 1.40, 0), A(0, -1, 0), [(0, 0), (.115, 0), (.125, .16), (.10, .30), (0, .30)], 6, False)
    g.hoop('iron', A(x, 1.13, 0), A(1, 0, 0), .06, .018, 9, 4)                                                                                                   # the ring of the anchor
    g.post('iron', A(x, 1.10, 0), A(0, -1, 0), .66, .04, 6)                                                                                                      # its shank
    g.box('iron', A(x, .98, 0), (.34, .045, .05))                                                                                                               # its stock
    for d in ((1, 0), (0, 1), (0, -1)):                                                                                                                         # three flukes: out, ahead, behind
        g.limb('iron', [A(x, .46, 0), A(x + d[0] * .15, .43, d[1] * .15), A(x + d[0] * .27, .52, d[1] * .27), A(x + d[0] * .31, .66, d[1] * .31)], (.045, .045, .038, .028), 5)
        g.shard('crystal', A(x + d[0] * .31, .64, d[1] * .31), A(d[0] * .3, 1, d[1] * .3), .16, .05, 4, .8, .9, .5)
    g.gem('lamp', A(x, .42, 0), (.06, .06, .06), 6)


# ---------------------------------------------------------------------- 4. Cage: the Cage Warden (storm engine and coil)

def cage_crown(k):
    g = G(k, HEAD)
    for y, R in ((2.02, .285), (2.30, .255)): g.hoop('iron', A(0, y, 0), A(0, 1, 0), R, .018, 14, 4)                                                             # a ring cage round his head
    for i in range(6):
        a = i * PI / 3 + PI / 6; g.limb('iron', [A(.285 * math.sin(a), 2.02, .285 * math.cos(a)), A(.255 * math.sin(a), 2.30, .255 * math.cos(a)), A(.02 * math.sin(a), 2.46, .02 * math.cos(a))], .014, 4)
    g.post('iron', A(0, 2.44, 0), A(0, 1, 0), .84, .02, 5)                                                                                                       # the lightning rod
    for y, w in ((2.86, .22), (3.02, .14)): g.box('gild', A(0, y, 0), (w, .022, .022))
    g.shard('crystal', A(0, 3.24, 0), A(0, 1, 0), .22, .04, 4, .7, .8)
    g.gem('lamp', A(0, 2.50, 0), (.045, .05, .045), 6)


def cage_torso(k):
    g = G(k, CHEST)
    g.box('iron', A(0, 1.63, -.27), (.50, .48, .17))                                                                                                            # the engine on his back
    for x in (-1, 1):
        base = A(x * .40, 1.84, -.04); d = U(A(x * .36, 1, -.05)); prof = [(0, 0), (.15, 0), (.15, .05)]                                                         # a coil tower on each shoulder
        for i in range(5): h = .09 + .095 * i; prof += [(.065, h - .02), (.065, h + .01), (.14 - .012 * i, h + .025), (.14 - .012 * i, h + .055)]
        prof += [(.05, .58), (.05, .64), (0, .64)]; g.turn('gild', base, d, prof, 9, False)
        g.blob('lamp', base + d * .73, (.105, .105, .105), 1, 0.)                                                                                               # the ball on top of it
        g.box('iron', A(x * .40, 1.80, -.04), (.30, .09, .30), 0, x * -14)
        g.limb('iron', [A(x * .20, 1.80, -.33), A(x * .30, 2.02, -.26), base + d * .40 + A(0, 0, -.10)], .026, 5)                                                # a lead from engine to coil
        g.shard('crystal', A(x * .22, 1.44, -.36), A(x * .4, -1, -.2), .30, .05, 4, .7, .9)
    for y in (1.50, 1.76): g.box('gild', A(0, y, -.365), (.40, .035, .03))


def cage_arm(k):
    g = G(k, FORE); x = FORE[0]
    g.turn('iron', A(x, 1.40, 0), A(0, -1, 0), [(0, 0), (.10, 0), (.10, .30), (0, .30)], 7, False)
    for h in (.04, .12, .20): g.turn('gild', A(x, 1.40 - h, 0), A(0, -1, 0), [(0, 0), (.135, 0), (.135, .035), (0, .035)], 9, False)                             # coil discs round the forearm
    g.box('iron', A(x, 1.08, 0), (.09, .07, .30))                                                                                                               # the root of the fork
    for z, l in ((-.115, .52), (0, .76), (.115, .52)):
        g.shard('crystal', A(x, 1.07, z), A(0, -1, z * .25), l, .036, 4, .35, 1, 1, PI / 4)                                                                     # three prongs
    g.gem('lamp', A(x + .06, 1.08, 0), (.03, .045, .06), 6)


# ---------------------------------------------------------------------- 5. Rime: the Rime Warden (ice over one fire)

def rime_crown(k):
    g = G(k, HEAD)
    g.hoop('rock', A(0, 2.09, 0), A(0, 1, 0), .172, .026, 10, 4)
    for i, (x, l, r, lean) in enumerate(((0, .78, .075, -.62), (-.10, .58, .06, -.75), (.10, .62, .06, -.70), (-.17, .40, .05, -.95), (.17, .44, .05, -.90), (0, .46, .055, -1.3))):   # a plume of ice blown back
        g.shard('crystal', A(x, 2.16, -.04 - .03 * (i % 2)), A(x * 1.2, 1, lean), l, r, 5, .55, .85, 1, i)
    for q, l in ((95, .15), (130, .22), (165, .17), (-165, .20), (-130, .14), (-95, .18)):                                                                      # icicles from the band, never over the face
        a = math.radians(q); g.shard('crystal', A(.172 * math.sin(a), 2.08, .172 * math.cos(a)), A(0, -1, 0), l, .026, 4, .85, 1)


def rime_torso(k):
    g = G(k, CHEST)
    for x in (-1, 1):                                                                                                                                           # square blocks of ice for shoulders
        g.box('crystal', A(x * .47, 1.90, .0), (.40, .27, .38), x * 9, x * -7); g.box('crystal', A(x * .53, 2.08, -.04), (.24, .17, .25), x * -16, x * 6)
        g.slab('rock', [A(x * .24, 1.76, .20), A(x * .68, 1.74, .22), A(x * .70, 1.73, -.20), A(x * .24, 1.75, -.20)][::x], .04)
    g.box('rock', A(0, 2.00, -.27), (.84, .14, .20))                                                                                                            # the lip of the fall
    for x, w, l in ((-.27, .25, 1.30), (0, .27, 1.48), (.27, .25, 1.22)):                                                                                       # the frozen fall down his back
        g.pane('crystal', A(x, 1.98, -.31), A(x * .08, -1, -.05), A(1, 0, 0), l, w, .05, .2)
    for x, l in ((-.40, .34), (.40, .30), (-.14, .22), (.14, .26)): g.shard('crystal', A(x, 1.94, -.30), A(0, -1, -.04), l, .035, 4, .85, 1)
    g.gem('lamp', A(0, 1.63, .215), (.075, .10, .05), 8)                                                                                                         # the one fire, held on his chest
    for q in range(5):
        a = q * 2 * PI / 5 + .3; g.shard('crystal', A(.16 * math.sin(a), 1.63 + .19 * math.cos(a), .17), A(-math.sin(a) * .55, -math.cos(a) * .55, 1), .17, .034, 4, .6, .9)


def rime_arm(k):
    g = G(k, FORE); x = FORE[0]
    g.box('crystal', A(x, 1.27, 0), (.25, .22, .25), 20); g.box('crystal', A(x + .02, 1.11, 0), (.19, .14, .20), -15)
    g.shard('crystal', A(x, 1.10, 0), A(0, -1, 0), 1.0, .062, 5, .32, .9)                                                                                       # the lance
    g.slab('crystal', [A(x + .04, .80, 0), A(x + .30, .90, 0), A(x + .37, .66, 0), A(x + .26, .40, 0), A(x + .04, .50, 0)], .035)                               # its axe blade of ice
    g.post('rock', A(x, .83, 0), A(0, -1, 0), .07, .078, 6); g.post('rock', A(x, .49, 0), A(0, -1, 0), .06, .07, 6)


# ---------------------------------------------------------------------- 6. Well: the Well Warden (a keeper of all four)

def well_crown(k):
    g = G(k, HEAD)
    g.hoop('gild', A(0, 2.11, 0), A(0, 1, 0), .255, .02, 12, 4)
    hs = (.34, .27, .38, .25, .36, .29)                                                                                                                         # a circle of standing stones round his brow
    for i in range(6):
        a = i * PI / 3 + PI / 6; g.box('stone', A(.255 * math.sin(a), 2.11 + hs[i] / 2, .255 * math.cos(a)), (.085, hs[i], .05), math.degrees(a), (i % 3 - 1) * 5)
    a0, a1 = 7 * PI / 6, 3 * PI / 2                                                                                                                             # one lintel, at the back left
    p0, p1 = A(.255 * math.sin(a0), 2.11 + hs[3] + .02, .255 * math.cos(a0)), A(.255 * math.sin(a1), 2.11 + hs[3] + .02, .255 * math.cos(a1)); g.box('stone', (p0 + p1) / 2, (.34, .05, .07), math.degrees((a0 + a1) / 2) + 90)
    for x in (-1, 1): g.limb('gild', [A(x * .17, 2.09, 0), A(x * .255, 2.11, 0)], .018, 4)
    g.gem('lamp', A(0, 2.14, .25), (.035, .045, .03), 6)


def well_torso(k):
    g = G(k, CHEST); c = np.array([0, 1.63, -.31]); R = .74
    g.hoop('stone', A(*c), A(0, 0, 1), R, .068, 20, 6)                                                                                                           # the great wheel behind him
    for q in (45, 135, 225, 315):                                                                                                                               # its four sockets
        a = math.radians(q); p = A(c[0] + R * math.cos(a), c[1] + R * math.sin(a), c[2]); g.turn('gild', p + A(0, 0, -.085), A(0, 0, 1), [(0, 0), (.115, 0), (.115, .17), (0, .17)], 8, False)
        g.gem('lamp', p + A(0, 0, .095), (.075, .075, .035), 6)
    for q in (0, 90, 180, 270):                                                                                                                                 # four spokes of crystal
        a = math.radians(q); g.shard('crystal', A(c[0] + .16 * math.cos(a), c[1] + .16 * math.sin(a), c[2]), A(math.cos(a), math.sin(a), 0), R - .2, .05, 4, .25, .9, .6)
    g.blob('stone', A(0, 1.63, -.27), (.22, .24, .11), 1, .12)
    for x in (-1, 1):                                                                                                                                           # a standing stone on each shoulder
        g.box('stone', A(x * .40, 2.02, -.02), (.19, .50, .13), x * 12, x * -11); g.box('stone', A(x * .37, 1.80, 0), (.30, .08, .30), 0, x * -10)
        g.shard('crystal', A(x * .50, 1.84, .06), A(x, .5, .3), .20, .045, 5, .5, .8)


def well_arm(k):
    g = G(k, FORE); x = FORE[0]
    for h in (.02, .14, .26): g.box('stone', A(x, 1.40 - h - .04, 0), (.24, .075, .24), 22 * (h * 10 % 3))
    g.turn('gild', A(x, 1.10, 0), A(0, -1, 0), [(0, 0), (.09, 0), (.09, .05), (0, .05)], 4, False)
    g.shard('crystal', A(x, 1.06, 0), A(0, -1, 0), .76, .082, 4, .22, .95, 1, PI / 4)                                                                           # a four sided prism for a staff
    g.turn('gild', A(x, .70, 0), A(0, -1, 0), [(0, 0), (.10, 0), (.10, .04), (0, .04)], 4, False)
    g.gem('lamp', A(x + .075, 1.075, 0), (.03, .04, .04), 6)


# ---------------------------------------------------------------------- the seal all six stand in

def seal(k):
    g = G(k, (0, 0, 0))
    g.turn('rock', A(0, 0, 0), A(0, 1, 0), [(1.02, 0), (1.34, 0), (1.30, .12), (1.20, .16), (1.02, .16)], 12, False)                                             # a kerb of rock on the floor
    for i in range(6):
        a = i * PI / 3; ca, sa = math.cos(a), math.sin(a); p = A(sa * 1.16, .10, ca * 1.16); h = 3.05 + .28 * (i % 2)
        g.pane('crystal', p, A(-sa * .085, 1, -ca * .085), A(ca, 0, -sa), h, .66, .07, .16, .12 * (1 if i % 2 else -1))                                          # six tall panes that lean in over him
        g.shard('crystal', A(sa * 1.22 + ca * .36, .1, ca * 1.22 - sa * .36), A(sa * .2, 1, ca * .2), .55 + .2 * (i % 3), .09, 5, .5, .8)
        g.gem('lamp', A(sa * 1.17, .34, ca * 1.17), (.07, .10, .07), 6)                                                                                         # a lock stone at the foot of each pane


PARTS = {}
for _i, _p in enumerate(PLACES):
    for _kind, _bone in (('crown', HEAD), ('torso', CHEST), ('arm', FORE)): PARTS['guard_%s_%s' % (_p, _kind)] = (_i, _bone, globals()['%s_%s' % (_p, _kind)])
PARTS['guard_seal'] = (-1, (0, 0, 0), seal)


def raw(name, seed=7):
    """the pieces of one part without the baked shade: points (builder space, around the bone), triangles and the slot of each"""
    k = kitlib.Kit(seed, 0); PARTS[name][2](k); V, T, rnd, sm, sl, uv, pc = k.arrays()
    e = np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]]); ok = np.linalg.norm(e, axis=1) > 1e-9; return V, T[ok], sl[ok], k.slots


def read_kit(path, level):
    """one level of a baked part: points (builder space), triangles, the slot of each triangle, the slot names"""
    d = open(path, 'rb').read(); at = 8; levels = struct.unpack_from('<i', d, 4)[0]
    for l in range(levels):
        nv, ns = struct.unpack_from('<ii', d, at); at += 8; names = []; first = []; count = []
        for i in range(ns):
            n = struct.unpack_from('<i', d, at)[0]; names.append(d[at + 4:at + 4 + n].decode()); at += 4 + n; f, c = struct.unpack_from('<ii', d, at); at += 8; first.append(f); count.append(c)
        rec = np.frombuffer(d, np.dtype([('p', '<f4', 3), ('n', 'i1', 4), ('c', 'u1', 4), ('u', '<f2', 2)]), nv, at); at += nv * 24; tot = sum(count)
        I = np.frombuffer(d, '<u4', tot, at).reshape(-1, 3); at += tot * 4
        if l == min(level, levels - 1):
            sl = np.zeros(len(I), int)
            for i in range(ns): sl[first[i] // 3:(first[i] + count[i]) // 3] = i
            return rec['p'].astype(float), I.astype(int), sl, names
    raise ValueError(path)


def bake(out):
    total = {}
    for name, (place, bone, fn) in PARTS.items():
        res = kitlib.make(name, fn, out, seed=7, lods=1, ao=1.2, samples=16, ground=False); total[place] = total.get(place, 0) + len(res[0][1])
    kit = out
    for i, p in enumerate(PLACES):
        old = 0
        for file, level, bone, at, turn, size, both in BORROWED.get(p, []):
            path = os.path.join(kit, file + '.bytes')
            if os.path.exists(path): old += len(read_kit(path, level)[1]) * (2 if both else 1)
        print('GUARDIAN', i, p, 'new triangles', total[i], 'borrowed', old, 'dress in all', total[i] + old, flush=True)
    print('SEAL triangles', total[-1], flush=True)


# ---------------------------------------------------------------------- the pictures (no part of the game)

FAMS = ['ember', 'glass', 'void', 'storm']
CRY = {'ember': ((.34, .03, .02), (1.0, .16, .02), 1.6, .25), 'storm': ((.10, .62, .62), (.03, .50, .52), .9, .2), 'void': ((.05, .02, .10), (.30, .05, .85), .28, .18), 'glass': ((.40, .62, .78), (.12, .30, .42), .5, .06),
       'ice': ((.72, .86, .95), (.20, .45, .70), .35, .08)}
LAMPS = {'ember': (1.0, .26, .03), 'storm': (.04, .85, .80), 'void': (.55, .10, 1.0), 'glass': (.30, .72, 1.0)}
# The colours that stand in for the game's materials, by place: body, rock, stone, iron, gild, the crystal's own look.
PAL = [
    {'body': (.06, .05, .05), 'rock': (.075, .06, .055), 'stone': (.2, .18, .16), 'iron': (.12, .11, .11), 'gild': (.3, .2, .1), 'cry': 'ember'},
    {'body': (.42, .46, .52), 'rock': (.3, .3, .32), 'stone': (.66, .65, .62), 'iron': (.3, .32, .36), 'gild': (.78, .56, .18), 'cry': 'glass'},
    {'body': (.04, .09, .10), 'rock': (.05, .085, .09), 'stone': (.1, .14, .14), 'iron': (.10, .15, .13), 'gild': (.10, .15, .13), 'cry': 'void'},
    {'body': (.30, .17, .10), 'rock': (.12, .11, .12), 'stone': (.2, .2, .2), 'iron': (.09, .09, .11), 'gild': (.72, .38, .16), 'cry': 'storm'},
    {'body': (.55, .60, .66), 'rock': (.16, .17, .20), 'stone': (.5, .55, .6), 'iron': (.3, .33, .38), 'gild': (.6, .65, .7), 'cry': 'ice'},
    {'body': (.50, .45, .36), 'rock': (.3, .27, .22), 'stone': (.56, .51, .42), 'iron': (.2, .2, .2), 'gild': (.72, .55, .20), 'cry': None},
]
GREAT = [('Kiln Walk', 'Slip'), ('Choir Fan', 'Catch'), ('Undertow', 'Guard'), ('Cage Cross', 'Parry'), ('Rime Rain', 'Slip'), ('Well Fan', 'by family')]
SHOULDER = np.array([.30, 1.78, 0.])


def show(args):
    import bpy
    import horde_boss_show as hs
    sc = bpy.context.scene; kit, out = args[0], args[1]; os.makedirs(out, exist_ok=True); what = args[2:] or ['sheets', 'outline', 'rows']

    def place_xf(Vg, at, yaw, kneel, arm=0., isarm=False):
        """game space points of the rig at rest -> where they stand in the picture (builder space)"""
        V = np.array(Vg, float)
        if isarm and arm:
            d = V - SHOULDER; c, s = math.cos(arm), math.sin(arm); V = SHOULDER + np.stack([d[:, 0], d[:, 1] * c - d[:, 2] * s, d[:, 1] * s + d[:, 2] * c], 1)
        V[:, 1] -= kneel * .52; V *= BODY; c, s = math.cos(yaw), math.sin(yaw)
        V = np.stack([V[:, 0] * c + V[:, 2] * s, V[:, 1], -V[:, 0] * s + V[:, 2] * c], 1) + np.asarray(at, float); return V[:, [0, 2, 1]]

    def body(k, kneel, part):
        """a stand-in for the captain's body (the game builds the real one): heavy, at Height 1.2"""
        g = G(k, (0, 0, 0))
        if part == 'arm':
            g.limb('rock', [A(.30, 1.78, 0), A(.27, 1.43, 0), A(.255, 1.13, .02)], (.085, .07, .06), 6); g.blob('rock', A(.255, 1.04, .03), (.06, .09, .06), 1, 0.); return
        g.blob('rock', A(0, 2.075, .01), (.125, .15, .14), 2, 0.); g.blob('rock', A(0, 1.60, 0), (.29, .34, .19), 2, 0.); g.blob('rock', A(0, 1.22, 0), (.23, .20, .16), 1, 0.)
        g.limb('rock', [A(-.30, 1.78, 0), A(-.31, 1.43, 0), A(-.31, 1.13, .04)], (.085, .07, .06), 6); g.blob('rock', A(-.31, 1.04, .05), (.06, .09, .06), 1, 0.)
        for x in (-1, 1):
            if kneel > .3 and x > 0: g.limb('rock', [A(x * .13, 1.14, 0), A(x * .15, .86, .42), A(x * .15, .58, .40)], (.115, .095, .07), 6); g.blob('rock', A(x * .15, .56, .47), (.07, .05, .15), 1, 0.)
            elif kneel > .3: g.limb('rock', [A(x * .13, 1.14, 0), A(x * .14, .62, .12), A(x * .14, .60, -.38)], (.115, .095, .07), 6); g.blob('rock', A(x * .14, .60, -.44), (.07, .13, .05), 1, 0.)
            else: g.limb('rock', [A(x * .13, 1.14, 0), A(x * .14, .60, .02), A(x * .14, .08, 0)], (.115, .095, .07), 6); g.blob('rock', A(x * .14, .05, .07), (.07, .05, .15), 1, 0.)

    def mats(i, fam, lit, black):
        if black: return {s: black for s in ('body', 'rock', 'stone', 'iron', 'gild', 'crystal', 'lamp')}
        pal = PAL[i]; cry = pal['cry'] or fam; cb, ce, cs, cr = CRY[cry]; lamp = LAMPS[fam]; m = {}
        for s in ('body', 'rock', 'stone', 'iron', 'gild'): m[s] = hs.mat('%s %d' % (s, i), pal[s], rough=.3 if (i == 2 or s == 'gild') else .75)
        m['crystal'] = hs.mat('cry %s %.2f' % (cry, lit), tuple(np.array(cb) * (.35 + .65 * lit)), ce, cs * lit, cr)
        m['lamp'] = hs.mat('lamp %s %.2f' % (fam, lit), tuple(np.array(lamp) * max(lit, .04)), lamp, 2.6 * lit, .3); return m

    def guardian(i, at=(0, 0, 0), yaw=0., arm=0., kneel=0., lit=1., hands=None, fam=None, black=None):
        """one guardian in the picture. arm: the weapon arm raised (radians). hands: how lit the weapon arm is, if not as the rest."""
        fam = fam or FAMILY[i]; p = PLACES[i]; M = mats(i, fam, lit, black); MH = mats(i, fam, lit if hands is None else hands, black)
        for part in ('core', 'arm'):
            k = kitlib.Kit(3, 0); body(k, kneel, part); V, T, rnd, sm, sl, uv, pc = k.arrays(); hs.mesh('body', place_xf(V[:, [0, 2, 1]], at, yaw, kneel, arm, part == 'arm'), T, M['body'], True)
        for kind, bone in (('crown', HEAD), ('torso', CHEST), ('arm', FORE)):
            V, T, sl, slots = raw('guard_%s_%s' % (p, kind)); Vg = (V + A(*bone))[:, [0, 2, 1]]; W = place_xf(Vg, at, yaw, kneel, arm, kind == 'arm')
            for j, s in enumerate(slots):
                if (sl == j).any(): hs.mesh(kind + s, W, T[sl == j], (MH if kind == 'arm' else M)[s], False)
        for file, level, bone, off, turn, size, both in BORROWED.get(p, []):
            P, I, sl, slots = read_kit(os.path.join(kit, file + '.bytes'), level)
            for side in ((1, -1) if both else (1,)):
                V = P * size * np.array([side, 1, 1.])
                for ax, deg in ((2, turn[2]), (0, turn[0]), (1, turn[1])):
                    if not deg: continue
                    c, s = math.cos(math.radians(deg)), math.sin(math.radians(deg)); a, b = [(1, 2), (2, 0), (0, 1)][ax]; x, y = V[:, a] * c - V[:, b] * s, V[:, a] * s + V[:, b] * c; V[:, a], V[:, b] = x, y
                W = place_xf(V + np.array(CHEST) + np.array(off), at, yaw, kneel); T = I if side < 0 else I[:, ::-1]
                for j, s in enumerate(slots):
                    key = {'gem': 'lamp', 'brass': 'gild'}.get(s, s)
                    if (sl == j).any(): hs.mesh(file + s, W, T[sl == j], M[key], False)

    def casket(i, at=(0, 0, 0), black=None, lit=1.):
        V, T, sl, slots = raw('guard_seal'); M = mats(i, FAMILY[i], lit, black)
        for j, s in enumerate(slots):
            if (sl == j).any(): hs.mesh('seal' + s, V + A(*at), T[sl == j], M[s], False)

    def burst(i, at, n, r0, r1, y0, y1, size, seed=1, fam=None, lit=1.):
        """loose shards in the air: a stand-in for BattleFx.Shards and Shatter"""
        rng = np.random.default_rng(seed); M = mats(i, fam or FAMILY[i], lit, None)

        def f(g):
            for q in range(n):
                a = rng.uniform(0, 2 * PI); r = rng.uniform(r0, r1); g.shard('crystal', A(at[0] + math.sin(a) * r, at[1] + rng.uniform(y0, y1), at[2] + math.cos(a) * r), A(math.sin(a), rng.uniform(-.2, 1.2), math.cos(a)), size * rng.uniform(.6, 1.5), size * .22, 4, .5, .6)
        return hs.solid(f, M['crystal'])

    def night_ground(day): bpy.data.materials['ground 0.30'].node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (.30, .27, .24, 1) if day else (.10, .10, .12, 1)

    def shot(path, w, h): hs.render(path, w, h); a = hs.pixels(path); os.remove(path); return a

    tmp = os.path.join(out, '_tmp.png')
    if 'sheets' in what:
        for day in (True, False):
            rows = []
            for view in ('front', 'back'):
                tiles = []
                for half in (0, 1):
                    hs.clear(); hs.ground(); hs.light(day); night_ground(day)
                    for j in range(3):
                        i = half * 3 + j; x = (1 - j) * 4.4; guardian(i, (x, 0, 0), 0 if view == 'front' else PI * .80); hs.man(A(x - 1.75, 0, .2))
                    cam = hs.camera(A(0, 1.9, 17.5), A(0, 1.75, 0), 50.)
                    for j in range(3): hs.label('%d %s' % (half * 3 + j + 1, TITLES[half * 3 + j]), cam, -.52 + j * .50 - .2, -.27, .020)
                    tiles.append(shot(tmp, 1500, 640))
                rows.append(np.concatenate(tiles, 1))
            hs.save(os.path.join(out, 'guardians_%s.png' % ('day' if day else 'night')), np.concatenate(rows[::-1], 0)); print('SHEET', day, flush=True)
    if 'close' in what:
        for i in [int(a[6:]) for a in what if a.startswith('place=')] or range(6):
            hs.clear(); hs.ground(); hs.light(True); night_ground(True); guardian(i, (-1.6, 0, 0), .5); guardian(i, (1.6, 0, 0), PI + .6); hs.man(A(0, 0, .6))
            hs.camera(A(0, 2.1, 9.6), A(0, 1.85, 0), 50.); hs.save(os.path.join(out, 'close_%d_%s.png' % (i + 1, PLACES[i])), shot(tmp, 1300, 800)); print('CLOSE', i, flush=True)
    if 'outline' in what:
        rows = []
        for view in ('front', 'side'):
            hs.clear(); hs.light(True); black = hs.flat('black', (0, 0, 0)); sc.world.node_tree.nodes['Background'].inputs[0].default_value = (.62, .72, .86, 1)
            for o in [o for o in bpy.data.objects if o.type == 'LIGHT']: bpy.data.objects.remove(o)
            for i in range(6): guardian(i, ((i - 3) * 3.3, 0, 0), 0 if view == 'front' else PI / 2, black=black)
            hs.man(A(3 * 3.3, 0, 0), black)       # a captain of the crews stands about as this man does: 1.8 m, no dress
            hs.camera((0.0, -60, 2.0), (0.0, 0, 2.0), ortho=24.5); rows.append(shot(tmp, 2100, 360))
        big = np.concatenate(rows[::-1], 0); small = big[::4, ::4][:, :, :]         # 21.4 px a metre: the size on a 1080 line screen from 25 m
        pad = np.broadcast_to(big[:1, :1], (small.shape[0], big.shape[1] - small.shape[1], 4)); hs.save(os.path.join(out, 'guardians_outline_25m.png'), np.concatenate([np.concatenate([small, pad], 1), big], 0)); print('OUTLINE', flush=True)
    if 'rows' in what:
        col = {f: tuple(np.array(v) * .8) for f, v in LAMPS.items()}
        # The entrance: sealed, the seal breaks, the name.
        for i in (0, 3):
            tiles = []
            for step in range(3):
                hs.clear(); hs.ground(); hs.light(True); night_ground(True); c = col[FAMILY[i]]
                if step == 0: casket(i); guardian(i, lit=.25)
                elif step == 1: guardian(i, arm=-1.2); burst(i, (0, 0, 0), 46, 1.3, 3.4, .2, 3.2, .42, 5); hs.ring((0, 0, 0), 1.6, 2.1, c, power=7.); hs.ring((0, 0, 0), 0, 1.3, c, power=1.2)
                else: guardian(i, arm=-2.7); burst(i, (0, 0, 0), 24, 4.5, 8., .0, .5, .3, 6); hs.ring((0, 0, 0), 5.6, 5.85, c, power=5.)
                hs.man(A(1.4, 0, 8.), facing=-1.); cam = hs.camera(A(4.6, 2.5, 14.5), A(0, 1.7, 1.), 38.)
                hs.label(('0.0 s  sealed: six panes and their lock stones', '0.0 to 0.6 s  Unward: the seal bursts outward', '0.6 to 2.6 s  he lifts his weapon, his name is called')[step], cam, -.92, -.56, .024)
                if step == 2: hs.label(TITLES[i].upper(), cam, -.30, .42, .05, c)
                tiles.append(shot(tmp, 900, 640))
            hs.save(os.path.join(out, 'entrance_%d_%s.png' % (i + 1, PLACES[i])), np.concatenate(tiles, 1)); print('ENTRANCE', i, flush=True)
        # The great attack of each: the sign, then the hit.
        rows = []
        for i in range(6):
            fam = FAMILY[i] if i != 5 else 'storm'; c = col[fam]; pl = np.array([0, 0, 8.5]); tiles = []
            for step in range(2):
                hs.clear(); hs.ground(); hs.light(True); night_ground(True); guardian(i, arm=-2.6 if step == 0 else -.9, fam=fam); hs.man(A(*pl), facing=-1.); p0, p1 = (.3, 3.) if step == 0 else (.6, 3.2); bpy.data.materials['ground 0.30'].node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (.13, .12, .115, 1)

                def circle(at, r, strong=True):
                    hs.ring(at, r - .12, r, c, power=2.6); hs.ring(at, 0, r - .12, c, power=p0 if not strong or step == 0 else 1.3) if strong or step == 1 else None
                    if step == 1 and strong: hs.beam(np.array(at) + (0, .1, 0), np.array(at) + (0, 2.2, 0), min(r * .3, .5), c, p1) if r < 3 else [hs.beam(turn(q * 45) * 3. + (0, .1, 0), turn(q * 45) * 3. + (0, 1.8, 0), .4, c, p1) for q in range(8)]

                def lane(at, d, half, length, strong=True):
                    at = np.array(at, float); d = np.array(d, float); hs.lane(at, at + d * length, half, c, p0 if not strong or step == 0 else 1.3)
                    if step == 1 and strong: hs.beam(at + (0, .9, 0), at + d * length + (0, .9, 0), half * .3, c, p1)

                def turn(deg): a = math.radians(deg); return np.array([math.sin(a), 0, math.cos(a)])
                if i == 0:
                    for row in (-1, 0, 1):
                        for q in range(5): circle(turn(row * 38) * (3.7 + q * 2.9), 1.6, step == 0 or q < 3)
                elif i in (1, 5):
                    n = 3 if i == 1 else 5
                    for q in range(n): lane(turn((q - (n - 1) / 2) * (34 if i == 1 else 30)) * 3.1, turn((q - (n - 1) / 2) * (34 if i == 1 else 30)), 1.05, 15.)
                elif i == 2:
                    circle((0, 0, 0), 4.5, True)
                    for q in range(9): circle(turn(q * 40) * 7.5, 2.7, False)
                elif i == 3:
                    for w in range(2):
                        for q in range(2): d = turn(w * 45 + q * 90); lane(pl - d * 9, d, .95, 18., w == 0)
                else:
                    rng = np.random.default_rng(4)
                    for q in range(5): d = turn(30 + q * 90 + rng.uniform(-12, 12)); circle(pl + d * (0 if q == 0 else rng.uniform(3.6, 6.8)), 1.75)
                hs.beam(np.array([.3, 3.3, .2]), np.array([.3, 3.5, .2]), .16, c, 9.) if step == 0 else None       # the flare on his raised weapon
                cam = hs.camera(A(8.5, 7., 17.5), A(0, 1.3, 3.6), 30.)
                hs.label(('%d. %s: %s. sign 0.8 s, answer over his head: %s' % (i + 1, TITLES[i], GREAT[i][0], GREAT[i][1])) if step == 0 else 'the hit (the right answer opens him for 1.6 s or more)', cam, -.94, .58, .022)
                tiles.append(shot(tmp, 760, 520))
            rows.append(np.concatenate(tiles, 1)); print('GREAT', i, flush=True)
        hs.save(os.path.join(out, 'great_a.png'), np.concatenate(rows[2::-1], 0)); hs.save(os.path.join(out, 'great_b.png'), np.concatenate(rows[:2:-1], 0))
        # The fall: the crystal goes out from the hands inward, he kneels, he breaks, a light rises to the Artifact.
        for i in (4, 5):
            tiles = []; fam = FAMILY[i] if i != 5 else 'void'; c = col[fam]
            for step in range(4):
                hs.clear(); hs.ground(); hs.light(True); night_ground(True)
                if step == 0: guardian(i, hands=.0, lit=.8, fam=fam)
                elif step == 1: guardian(i, kneel=1., hands=0., lit=.12, fam=fam, arm=-.35)
                elif step == 2: burst(i, (0, .0, 0), 60, .2, 2.6, .1, 2.6, .4, 9, fam); hs.ring((0, 0, 0), 2.2, 2.5, c, power=5.); hs.beam(np.array([0, .4, 0]), np.array([0, 3.2, 0]), .22, c, 9.)
                else:
                    burst(i, (0, 0, 0), 30, .6, 3.4, .0, .12, .3, 9, fam, .15); P = [np.array([0, 4.2 + 1.2 * math.sin(t * PI), -t * 9.]) for t in np.linspace(0, 1, 9)]
                    for a, b in zip(P[:-1], P[1:]): hs.beam(a, b, .07, c, 7.)
                    hs.beam(P[-1] + (0, -.25, 0), P[-1] + (0, .25, 0), .3, c, 10.)

                    def plinth(g): G.box(g, 'stone', A(0, .5, -9.), (1.2, 1., 1.2))
                    hs.solid(plinth, hs.mat('plinth', (.4, .38, .35)))
                hs.man(A(1.6, 0, 6.5), facing=-1.); cam = hs.camera(A(6.2, 3.2, 15.5), A(0, 1.8, -1.5), 32.)
                hs.label(('0.0 to 0.9 s  the crystal goes out from the hands inward', '0.9 to 1.7 s  he kneels, the last light in his chest', '1.7 s  he breaks into shards of his family', '1.7 to 3.2 s  a light rises and goes to where the Artifact waits, then Fell')[step], cam, -.92, -.56, .022)
                tiles.append(shot(tmp, 760, 560))
            hs.save(os.path.join(out, 'fall_%d_%s.png' % (i + 1, PLACES[i])), np.concatenate([np.concatenate(tiles[:2], 1), np.concatenate(tiles[2:], 1)][::-1], 0)); print('FALL', i, flush=True)




if __name__ == '__main__':
    args = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    if not args or args[0] == 'bake': bake(args[1] if len(args) > 1 else os.path.join(HERE, '..', '..', '..', 'Assets', 'NeonSyndicate', 'Resources', 'Look', 'Kit'))
    else:
        show(args[1:])
