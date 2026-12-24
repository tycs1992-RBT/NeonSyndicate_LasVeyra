"""Name signs over doors and on buildings (Look Revamp): oak boards in an iron frame, with a crystal lantern at both ends.
Drawn in the game by LookSign.cs through the shared field of building parts. The board is one unit high and is stretched to the length of the name; the ends keep their shape.
blender -b --factory-startup -t 4 -P kit_signs.py -- <out folder> <picture folder or -> [part ...] [+fast]
Space: x right, y forward (the side that is read), z up; the origin is the middle of the board."""
import sys, os, struct
import numpy as np
sys.dont_write_bytecode = True
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import kit_props as kp
from kit_props import A, X, Y, Z, bx, boards, tube, curve, stud, shard, lathe, lantern, rad


def sign_mid(b):
    """One unit of the board: four planks, two rails, a line of light under the upper rail on both sides."""
    boards(b, (0, 0, 0), (1.0, .86, .070), 4, ax=[X, Z, -Y], gap=.010, jit=.0, r=.008)
    for s in (1, -1):
        bx(b, (0, 0, s * .465), (1.0, .125, .085), 'wood', r=.014); bx(b, (0, 0, s * .513), (1.0, .150, .016), 'steel', r=.004)
        for q in (1, -1): bx(b, (0, q * .058, s * .447), (1.0, .016, .022), 'brass', r=.004)
    for q in (1, -1): bx(b, (0, q * .047, .398), (1.0, .016, .018), 'glow', r=.004); bx(b, (0, q * .047, -.398), (1.0, .016, .018), 'glow', r=.004)


def sign_end(b):
    """The right end: a post in iron shoes, a scroll that carries a crystal lantern, three crystals on top. Turned half round it is the left end."""
    bx(b, (.055, 0, .02), (.125, .165, 1.16), 'wood', r=.018)
    for z, h in ((-.50, .16), (.50, .16)): bx(b, (.055, 0, z), (.150, .190, h), 'steel', r=.012); [stud(b, A(.055 + x, q * .096, z), A(0, q, 0), .013, 'brass') for x in (-.045, .045) for q in (1, -1)]
    lathe(b, (.055, 0, -.585), -Z, [(.060, 0), (.060, .020), (.036, .045), (.046, .070), (.030, .105), (0, .130)], 'brass')
    lathe(b, (.055, 0, .595), Z, [(.075, 0), (.075, .022), (.046, .040), (.052, .060)], 'brass')
    for i, (d, r, h) in enumerate((((.05, 0, 1), .046, .30), ((-.42, .10, 1), .028, .17), ((.52, -.08, 1), .030, .19))): shard(b, A(.055, 0, .640), A(*d), r, h, 11 + i)
    # The scroll: out from the post, up and over, with a curl at its end.
    P = [A(.11, 0, .16), A(.22, 0, .20), A(.33, 0, .30), A(.44, 0, .36), A(.53, 0, .31), A(.52, 0, .22), A(.45, 0, .21), A(.43, 0, .27)]
    tube(b, curve(P, 22), .0145, 'steel', 7); tube(b, curve([A(.11, 0, .40), A(.20, 0, .37), A(.28, 0, .30), A(.33, 0, .30)], 9), .0105, 'steel', 6); tube(b, curve([A(.11, 0, -.02), A(.17, 0, .06), A(.20, 0, .14), A(.22, 0, .20)], 8), .0105, 'steel', 6)
    b.at((.345, 0, -.16), np.eye(3) * 1.05); lantern(b); b.at((0, 0, 0))
    tube(b, [A(.345, 0, .312), A(.345, 0, .212)], .006, 'steel', 5)


# The surfaces of the building parts (LookKit). The lantern's panes are left out: from the street only the crystal in it counts.
SLOT = {'wood': 'wood', 'steel': 'iron', 'dark': 'iron', 'brass': 'gild', 'gem': 'lamp', 'glow': 'lamp', 'core': 'lamp', 'glass': None}


def to_kit(src, dst):
    """Rewrites a part file with the surface names of the building parts and one range for each surface."""
    d = open(src, 'rb').read(); levels, = struct.unpack_from('<i', d, 4); at = 8; out = [d[:8]]; seen = []
    for _ in range(levels):
        n, m = struct.unpack_from('<ii', d, at); at += 8; ranges = []
        for _s in range(m):
            q, = struct.unpack_from('<i', d, at); name = d[at + 4:at + 4 + q].decode(); at += 4 + q; ranges.append((name, *struct.unpack_from('<ii', d, at))); at += 8
        verts = d[at:at + n * 24]; at += n * 24; total = sum(r[2] for r in ranges); idx = np.frombuffer(d, '<i4', total, at); at += total * 4; new = {}
        for name, first, count in ranges:
            to = SLOT.get(name, 'iron')
            if name not in SLOT: print('UNKNOWN SURFACE', name)
            if to and count: new.setdefault(to, []).append(idx[first:first + count])
        out.append(struct.pack('<ii', n, len(new))); first = 0; tail = []
        for to, parts in new.items():
            a = np.concatenate(parts); out.append(struct.pack('<i', len(to)) + to.encode() + struct.pack('<ii', first, len(a))); first += len(a); tail.append(a.astype('<i4').tobytes())
        out.append(verts); out += tail; seen.append([(k, sum(len(x) for x in v) // 3) for k, v in new.items()])
    open(dst, 'wb').write(b''.join(out)); print('SIGN', os.path.basename(dst), seen, flush=True)


kp.PARTS = {'sign_mid': (sign_mid, '#ffc25a', *kp.MID), 'sign_end': (sign_end, '#ffc25a', *kp.MID)}

if __name__ == '__main__':
    a = sys.argv[sys.argv.index('--') + 1:]; todo = [x for x in a[2:] if not x.startswith('+')] or list(kp.PARTS)
    for n in todo:
        r = kp.make(n, a[0], 8 if '+fast' in a else 16); raw = os.path.join(a[0], 'prop_' + n + '.bytes'); to_kit(raw, os.path.join(a[0], n + '.bytes')); os.remove(raw)
        if a[1] != '-': os.makedirs(a[1], exist_ok=True); kp.picture(n, r, a[1])
    print('DONE', len(todo), flush=True)
