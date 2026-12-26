import sys, os; sys.path.insert(0, 'C:/games/NeonSyndicate_LookRevamp/Builds/LookTools/run6/bodies')
import bpy, stage_raw; pets = stage_raw.hook(); from clay import *
H = 'C:/games/NeonSyndicate_LookRevamp/Builds/LookTools/run6/bodies/'; bpy.ops.wm.read_factory_settings(use_empty=True)
m = pets.Pet(H + 'raw/raw_neon_jackal_2.bin', 3); b = m.b; print('SMOKE bones', {k: [round(float(x), 2) for x in v] for k, v in b.items()})
m.soft.append(cap(b['Pelvis'], b['Chest'], .22, .28)); m.soft.append(cap(b['Chest'], b['Head'], .16, .12)); m.soft.append(ball(b['Head'], .17)); m.gems(b['Chest'] + A(0, 0, .25), (0, -.2, 1), .05, .3)
L = m.finish(H + 'smoke.bytes', want=4000); print('SMOKE', len(L['T']), 'triangles', os.path.getsize(H + 'smoke.bytes'), 'bytes')
