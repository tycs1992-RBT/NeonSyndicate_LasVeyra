"""Heartfall (Run 9), job C part 2: the three Echoes, heroes of crystal light on the hero's own skeleton (62 bones, LKB1).

blender -b --factory-startup -t 4 -P one_echoes.py -- <raw folder> <out folder> <picture folder> [ashka virel onn] [sheet]

Made the same way as the merged beings of Run 7 (stages/one/one_bodies.py, whose body, gauntlet, heart and picture tools are
used here): soft shapes are fused into one skin, cut down to few large flat facets, and hard crystals follow one bone each.
Slots: HIDE the body, CRYSTAL the facets that catch light, GLOW heart, gauntlet cores and mask line, CLAW the dark stones.
Wing, tail and jaw bones stay in the list and carry no weights.
"""
import os, sys, math, pickle
sys.dont_write_bytecode = True
import numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, os.path.join(HERE, '..', 'stages', 'one'))
import bpy
import one_bodies as ob
from clay import *
import clay

SD = ob.SD; putw = ob.putw
LOOKS = dict(
    ashka={HIDE: (.50, .27, .09), BELLY: (.5, .3, .1), CRYSTAL: (1., .67, .31), GLOW: (1., .88, .55), CLAW: (.03, .03, .04), MEMBRANE: (.5, .3, .1), MOUTH: (.1, .1, .1), ACCENT: (.5, .3, .1), 'scale': 30},
    virel={HIDE: (.22, .40, .58), BELLY: (.2, .4, .6), CRYSTAL: (.59, .82, 1.), GLOW: (.85, .95, 1.), CLAW: (.03, .03, .04), MEMBRANE: (.2, .4, .6), MOUTH: (.1, .1, .1), ACCENT: (.2, .4, .6), 'scale': 30},
    onn={HIDE: (.22, .13, .45), BELLY: (.2, .1, .4), CRYSTAL: (.59, .39, .94), GLOW: (.82, .70, 1.), CLAW: (.012, .008, .02), MEMBRANE: (.2, .1, .4), MOUTH: (.1, .1, .1), ACCENT: (.2, .1, .4), 'scale': 30})


def dressed(m, p, gaunt=1.25, boot=1.1, crest=None):
    """the shared build: the strong body without claws, and the soft shapes that make it read as armour and cloth, not as skin"""
    real = m.put; m.put = lambda vf, slot, *a, **k: None if slot == CLAW else real(vf, slot, *a, **k); c = ob.body(m, p); del m.put
    S = m.soft; bk, ar, lg = p['bk'], p['ar'], p['lg']; sx, ax, tx, rx = p['sx'], p['ax'], p['tx'], p['rx']
    S.append(ball(c, (.090, .106, .108))); S.append(cap(c + A(0, .025, -.02), c + A(0, .052, -.105), .074, .040, 12, 3, (1, .8)))      # a smooth mask, no features
    S.append(cap((0, .005, 1.005), (0, .005, 1.07), .150 * bk, .146 * bk, 16, 3, (min(1., (rx + .01) / (.150 * bk)), .86)))           # belt
    S.append(ball((0, .075 * bk, 1.40), (rx * .88, .10 * bk, .135))); S.append(ball((0, -.09 * bk, 1.42), (rx * .9, .08 * bk, .15)))      # breast and back plate
    S.append(ball((0, .062 * bk, 1.17), (min(rx * .80, .135 * bk), .105 * bk, .17)))                                                    # a plain cuirass over the belly
    S.append(cap((0, -.02, 1.585), (0, -.02, 1.64), .082 * p['nk'], .074 * p['nk'], 12, 2))                                            # collar
    for s in (-1, 1):
        S.append(ball((s * (sx + .028), 0, 1.545), (.112 * ar, .112 * ar, .088 * ar)))                                                # pauldron
        S.append(cap((s * ax, 0, 1.225), (s * sx, 0, 1.025), .074 * ar * gaunt, .062 * ar * gaunt, 12, 3)); S.append(ball((s * (ax + .012), -.012, 1.225), (.078 * ar * gaunt, .082 * ar * gaunt, .05)))      # gauntlet and its cuff
        S.append(ball((s * (tx + .02), .0, .87), (.100 * lg, .108 * lg, .13)))                                                        # tasset
        S.append(cap((s * tx, 0, .44), (s * tx, 0, .14), .066 * lg * boot, .052 * lg * boot, 12, 3)); S.append(ball((s * tx, .015, .455), (.074 * lg * boot, .078 * lg * boot, .04)))                       # boot and its cuff
        S.append(ball((s * tx, .07, .052), (.056, .135, .05)))
    return c


def regions(p, c):
    """which facets of the fused skin are CRYSTAL (they catch the light): mask, breast, pauldrons, belt, gauntlets, boots"""
    sx, rx = p['sx'], p['rx']

    def slots(cc, n, jaw):
        x = np.abs(cc[:, 0]); y = cc[:, 1]; z = cc[:, 2]
        cr = (z > c[2] - .10) & (y > c[1] + .015) | (z > 1.29) & (z < 1.50) & (y > .05) & (x < rx * .8) | (z > 1.50) & (z < 1.66) & (x > sx * .72)
        cr |= (z > 1.0) & (z < 1.075) & (x < rx + .02) | (z < 1.27) & (z > .97) & (x > sx - .10) | (z < .47)
        return np.where(cr, CRYSTAL, HIDE), np.full(len(cc), GROWN)
    return slots


def heart(m, sf, z, r):
    """the heart crystal: a standing cut stone in the breast, with six shards round it"""
    h = sf((0, 1., z), (0, -1, 0)); p0 = h[0] if h else A(0, .17, z); v, f = flat(*ball(p0 + A(0, .008, 0), (r * .72, r * .55, r * 1.25), 6, 4)); m.put((v, f), GLOW, GROWN, near='Chest', edge=.05)
    for i in range(6): a = i * math.pi / 3 + .52; d = A(math.cos(a), .22, math.sin(a)); m.gems(p0 + A(math.cos(a) * .9, -.25, math.sin(a) * 1.25) * r * 1.2, d, r * .36, r * (1.5 if i % 3 else 2.3), CRYSTAL, 'Chest', sides=4)


def finish_up(m, p, c, heart_r=.058, core=True, thigh=False):
    """what every Echo wears: the mask line, the heart, a core of light on each forearm"""
    sf = ob.Surf(m); P = []
    for z in np.linspace(c[2] + .085, c[2] - .10, 8):
        h = sf((0, 1., z), (0, -1, 0))
        if h: P.append(h[0] + A(0, .004, 0))
    if len(P) > 2: m.put(tube(P, .0055, 4), GLOW, LIGHT, near='Head')
    heart(m, sf, 1.415, heart_r); ob.guard(m, p, sf, CRYSTAL, GROWN, .135, thigh=thigh, shin=True, hips=True)
    for s in (-1, 1):      # a loin plate in front and a knee stone
        h = sf((s * .06, 1., .93), (0, -1, 0))
        if h: m.put(plate(h[0] + h[1] * .006, h[1], (0, 0, -1), .13, .22, .012, .022, m.g), CRYSTAL, GROWN, h[0], near='Hips')
        h = sf((s * p['tx'], 1., .50), (0, -1, 0))
        if h: m.gems(h[0] - A(0, .015, .03), (0, .55, 1), .034, .11, CRYSTAL, 'Shin.' + SD(s), sides=4)
    if core:
        for s in (-1, 1):
            h = sf(A(s * (p['ax'] + .4), 0, 1.13), (-s, 0, 0))
            if h: v, f = flat(*ball(h[0] + h[1] * .004, (.012, .026, .05), 8, 6)); m.put((v, f), GLOW, GROWN, near='Forearm.' + SD(s), edge=.05)
    return sf


def ashka(m):
    """broad, heavy blunt gauntlets with glowing knuckles, a short cloak of shards from the shoulders"""
    p = dict(bk=1.16, ar=1.22, lg=1.12, nk=1.2, fist=1.25, cover=GROWN); c = dressed(m, p, 1.45, 1.2); b = m.b; g = m.g
    m.soft.append(cap(c + A(0, .07, .10), c + A(0, -.09, .085), .030, .022, 8, 3))      # a low blunt ridge on the helm
    sf = finish_up(m, p, c, .060, True, True); sx = p['sx']; hs = p['hs']
    for s in (-1, 1):
        ob.gauntlet(m, p, sf, s, 1, 1.25)
        for fn in ('Index', 'Middle', 'Ring', 'Little'):
            k = b['%s.1.%s' % (fn, SD(s))]; v, f = flat(*ball(k + A(s * .016 * hs, 0, .004), .017 * hs, 6, 4)); m.put((v, f), GLOW, GROWN, near='Hand.' + SD(s), edge=.05)
        m.gems((s * (sx + .05), -.01, 1.60), (s * .8, -.1, .55), .05, .16, CRYSTAL, 'UpperArm.' + SD(s), sides=5)
    for row, (n, z0, L, r, out) in enumerate(((7, 1.575, .62, .072, .42), (6, 1.60, .40, .062, .62), (5, 1.615, .22, .045, .9))):
        for i in range(n):
            u = (i + .5) / n * 2 - 1; x = u * (sx + .02); y = -.105 - .03 * row - .05 * (1 - u * u)
            m.gems((x, y, z0 - .02 * abs(u)), (u * .30, -out, -1), r * (1 - .2 * abs(u)), L * (1 - .22 * abs(u)) * (1 + .1 * g.uniform(-1, 1)), CRYSTAL, 'Chest', sides=4)
    return dict(p=p, slots=regions(p, c), want=7300)


def virel(m):
    """thin and quick, slim gauntlets with long finger blades, a mane of light streaming back from the helm"""
    p = dict(bk=.92, ar=.90, lg=1.0, nk=.95, fist=.95, cover=GROWN); c = dressed(m, p, 1.12, 1.0); b = m.b; g = m.g
    sf = finish_up(m, p, c, .046)
    for s in (-1, 1):
        ob.gauntlet(m, p, sf, s, 2, .85)
        for fn in ('Index', 'Middle', 'Ring', 'Little'):
            q2, q3 = b['%s.2.%s' % (fn, SD(s))], b['%s.3.%s' % (fn, SD(s))]; d = unit(q3 - q2); m.gems(q3 + d * .012, d, .0085, .12, CRYSTAL, '%s.3.%s' % (fn, SD(s)), sides=4)
        m.gems((s * (p['sx'] + .03), -.02, 1.585), (s * .5, -.75, .45), .022, .20, CRYSTAL, 'UpperArm.' + SD(s), sides=4)
    for i, (x, z, L, r, dz) in enumerate(((0, .10, .62, .034, -.10), (.045, .085, .54, .030, -.22), (-.045, .085, .56, .030, -.18), (.075, .04, .44, .026, -.34), (-.075, .04, .46, .026, -.30),
                                          (0, .045, .52, .030, -.42), (.05, -.01, .36, .024, -.58), (-.05, -.01, .38, .024, -.55), (.025, .115, .40, .022, .08), (-.025, .115, .36, .022, .12), (0, -.04, .30, .022, -.8))):
        m.gems(c + A(x, -.05, z), (x * 2.2, -1, dz), r, L, CRYSTAL, 'Head', sides=4)
        if i % 2 == 0: m.gems(c + A(x, -.07, z - .015), (x * 2.2, -1, dz - .05), r * .45, L * 1.12, GLOW, 'Head', sides=4)
    return dict(p=p, slots=regions(p, c), want=7300)


def onn(m):
    """tall and still: a high crest and collar, wide open hands with a dark stone in each palm"""
    p = dict(bk=1.0, ar=1.0, lg=1.06, nk=1.05, fist=1.32, cover=GROWN); c = dressed(m, p, 1.2, 1.05); b = m.b
    for s in (-1, 1): m.soft.append(cap((s * .07, -.05, 1.60), (s * .13, -.075, 1.74), .034, .014, 8, 3))      # the high collar's horns
    sf = finish_up(m, p, c, .052); sx = p['sx']; hs = p['hs']
    for i, (y, L, r) in enumerate(((.045, .17, .020), (0, .27, .026), (-.05, .22, .024), (-.09, .15, .020))): m.gems(c + A(0, y, .085), (0, -.18 - .1 * i, 1), r, L, CRYSTAL, 'Head', sides=4)
    for s in (-1, 1):
        ob.gauntlet(m, p, sf, s, 1, 1.05)
        px = s * (sx - .004 - .030 * hs * p['fist'])
        v, f = flat(*ball((px, .004, .893), (.014, .034 * hs, .036 * hs), 8, 6)); m.put((v, f), CLAW, GROWN, near='Hand.' + SD(s), edge=.5)
        m.ringlet((px - s * .004, .004, .893), (s, 0, 0), .043 * hs, .0045, 'Hand.' + SD(s))
        for k in range(3): m.gems((s * (sx + .035), -.03 + .03 * k, 1.60), (s * .25, -.1 + .1 * k, 1), .022, .19 - .04 * abs(k - 1), CRYSTAL, 'UpperArm.' + SD(s), sides=4)
        for k in range(3): m.gems((s * (p['tx'] + .075 * p['lg']), -.02 + .025 * k, .93 - .02 * k), (s * .35, -.2, -1), .030, .30 - .05 * k, CRYSTAL, 'Thigh.' + SD(s), sides=4)
    return dict(p=p, slots=regions(p, c), want=7300)


ECHO = dict(ashka=('ash_warden', ashka), virel=('neon_jackal', virel), onn=('neon_jackal', onn))


def marks(L):
    """what the game's shader reads from each part: the body is clear dark glass with lit edges, the plates are lit crystal
    that is brighter than the body, the dark stones are black, heart and lines stay the brightest"""
    slot = L['slot']; kind = L['kind'] % 32; skin = np.abs(L['edge'] - .85) < 1e-6; body = (slot == HIDE) & (kind == GROWN)
    L['kind'] = np.where(body, GLASS, np.where(slot == CLAW, WETBLACK, L['kind'])); L['edge'] = np.where(body, .5, np.where(skin & (slot == CRYSTAL), .45, L['edge']))


def build(key, raw, out, keep):
    src, fn = ECHO[key]; m = ob.pets.Pet(os.path.join(raw, 'raw_one_%s.bin' % src), 90 + list(ECHO).index(key)); kw = fn(m); p = kw.pop('p'); want = kw.pop('want'); orig = B.pack

    def pack2(r, items, size, path, levels):
        for Lv in levels: ob.fixw(m, p, Lv); marks(Lv)
        return orig(r, items, size, path, levels)
    B.pack = pack2; hard = sum(len(q['F']) for q in m.hard); path = os.path.join(out, 'one_echo_%s.bytes' % key)
    L = m.finish(path, want=want, fill=1.0, soft=4, facet=True, cover=GROWN, **kw); B.pack = orig
    added = [i for i, n in enumerate(m.names) if n.startswith(('Wing', 'Tail', 'Jaw'))]
    print('ECHO %s: triangles %d (hard %d), file %d KB, outward %.3f, bones %d, weight on wing, tail and jaw bones %.2f, height %.2f' % (key, len(L['T']), hard, os.path.getsize(path) // 1024, ob.pets.outward(L), len(m.names), L['W'][:, added].sum(), L['V'][:, 2].max()), flush=True)
    pickle.dump(L, open(os.path.join(keep, 'cache_%s.pkl' % key), 'wb')); return L


if __name__ == '__main__':
    arg = sys.argv[sys.argv.index('--') + 1:]; raw, out, pic = [os.path.abspath(x_) for x_ in arg[:3]]; os.makedirs(out, exist_ok=True); os.makedirs(pic, exist_ok=True)
    for a in arg[3:]:
        try:
            if a in ECHO: bpy.ops.wm.read_factory_settings(use_empty=True); build(a, raw, out, pic)
            elif a == 'sheet':
                rows = []
                for pose, turn in (('ready', 28), ('punch', -32)):
                    items = []
                    for k in ECHO:
                        L = pickle.load(open(os.path.join(pic, 'cache_%s.pkl' % k), 'rb')); P = ob.poses(os.path.join(raw, 'poses_%s.bin' % ECHO[k][0])); items.append((ob.posed(L, P[pose]), turn, LOOKS[k]))
                        if pose == 'ready': items.append((ob.posed(L, P['stand']), 180, LOOKS[k]))
                    items.append((ob.man(), turn, LOOKS['virel'])); path = os.path.join(pic, '_row_%s.jpg' % pose); ob.stage(items, path, 1500); rows.append(path)
                ob.stack(rows, os.path.join(pic, 'echoes_sheet.jpg'))
                for r in rows: os.remove(r)
        except Exception:
            import traceback; traceback.print_exc(); print('FAILED', a, flush=True)
