"""Pictures of kit parts with every face that shows its back in red: a hole is where red can be seen.
Run: blender -b --factory-startup -P leakshot.py -- <kit folder> <picture.png> <part>[@x,y,z] [...]   (x,y,z = the side it is seen from, Unity axes)"""
import sys, os, math, bpy, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from leaks import read
from mathutils import Vector

A = sys.argv[sys.argv.index('--') + 1:]; kit, out, parts = A[0], A[1], A[2:]
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene; sc.render.engine = 'CYCLES'; sc.cycles.samples = 12; sc.cycles.use_denoising = False; sc.cycles.max_bounces = 1
w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.35, .45, .6, 1); w.node_tree.nodes['Background'].inputs[1].default_value = .9
m = bpy.data.materials.new('two'); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear(); o = nt.nodes.new('ShaderNodeOutputMaterial'); mix = nt.nodes.new('ShaderNodeMixShader'); g = nt.nodes.new('ShaderNodeNewGeometry'); d = nt.nodes.new('ShaderNodeBsdfDiffuse'); e = nt.nodes.new('ShaderNodeEmission')
d.inputs[0].default_value = (.55, .53, .5, 1); e.inputs[0].default_value = (1, .02, .02, 1); e.inputs[1].default_value = 1.6; nt.links.new(g.outputs['Backfacing'], mix.inputs[0]); nt.links.new(d.outputs[0], mix.inputs[1]); nt.links.new(e.outputs[0], mix.inputs[2]); nt.links.new(mix.outputs[0], o.inputs[0])
S = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN')); S.data.energy = 2.6; S.rotation_euler = (math.radians(50), 0, math.radians(35)); sc.collection.objects.link(S)
cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.type = 'ORTHO'; cam.data.clip_end = 5000; sc.render.resolution_x = sc.render.resolution_y = 520; pics = []
for n, q in enumerate(parts):
    name, _, way = q.partition('@'); way = np.array([float(x) for x in way.split(',')]) if way else np.array((.6, .4, -.7)); way /= np.linalg.norm(way)
    V, T, N, kind, names = read(kit + '/' + name + '.bytes'); a, b, c = V[T[:, 0]], V[T[:, 1]], V[T[:, 2]]; s = np.sign((np.cross(b - a, c - a) * N[T[:, 0]]).sum())
    P = V[:, (0, 2, 1)]                               # Unity x, y up, z -> Blender x, y, z up: the axes swap, so the winding turns
    F = T if s < 0 else T[:, ::-1]; me = bpy.data.meshes.new(name); me.from_pydata(P.tolist(), [], F.tolist()); me.materials.append(m); ob = bpy.data.objects.new(name, me); sc.collection.objects.link(ob)
    lo, hi = P.min(0), P.max(0); mid = (lo + hi) / 2; R = np.linalg.norm(hi - lo); d3 = Vector((way[0], way[2], way[1])); cam.location = Vector(mid) + d3 * R * 2; cam.rotation_euler = (-d3).to_track_quat('-Z', 'Y').to_euler(); cam.data.ortho_scale = R * .95
    sc.render.filepath = out + '.%d.png' % n; bpy.ops.render.render(write_still=True); pics.append(sc.render.filepath); bpy.data.objects.remove(ob)
print('SHOTS', len(pics))
