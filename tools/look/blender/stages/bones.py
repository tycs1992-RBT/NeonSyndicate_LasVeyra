import sys, numpy as np; sys.path.insert(0, 'C:/games/NeonSyndicate_LookRevamp/Builds/LookTools/run6/bodies')
import struct
def rd(path):
    b = open(path, 'rb').read(); nv, nt, nb = struct.unpack_from('<3i', b, 0); o = 12 + nv * (12 + 8 + 4 + 16 + 16) + nt * 12; d = {}
    for _ in range(nb): p, x, y, z, n = struct.unpack_from('<ifffi', b, o); o += 20; d[b[o:o + n].decode()] = (x, y, z); o += n
    return d
for k in ('quartz_guide', 'ash_warden', 'storm_skimmer', 'neon_jackal', 'violet_wyvern'):
    for s in range(4):
        d = rd('C:/games/NeonSyndicate_LookRevamp/Builds/LookTools/run6/bodies/raw/raw_%s_%d.bin' % (k, s)); print(k, s, ' '.join('%s %.2f/%.2f' % (n, abs(d[n][0]), d[n][1]) for n in ('ForeUpper.L', 'ForeFoot.L', 'HindUpper.L', 'HindFoot.L', 'WingArm.L') if n in d))
