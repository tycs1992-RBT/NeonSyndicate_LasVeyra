"""Pictures of the finished fleet parts, read back from the .bytes files the game reads, shaded with the same rule as LookGear.
blender -b --factory-startup -t 4 -P fleet_show.py -- <parts folder> <picture folder> <vehicle>[:<view>[:<level>]] ...
Vehicles: box tarp vault bus van ambulance addons. Views: front rear side low left close."""
import bpy,sys,os,math,struct,warnings; sys.dont_write_bytecode=True; warnings.simplefilter('ignore')
import numpy as np
from mathutils import Vector
a=sys.argv[sys.argv.index('--')+1:];KIT,OUT=a[0],a[1]
GAME='C:/games/NeonSyndicate_LookRevamp/Assets/NeonSyndicate/Resources/Look/Kit'
def read(name):
    b=open(os.path.join(KIT if os.path.exists(os.path.join(KIT,name+'.bytes')) else GAME,name+'.bytes'),'rb').read();o=8;res=[]
    for _ in range(struct.unpack_from('<i',b,4)[0]):
        nv,ns=struct.unpack_from('<ii',b,o);o+=8;sl=[]
        for _ in range(ns): n=struct.unpack_from('<i',b,o)[0];o+=4;nm=b[o:o+n].decode();o+=n;f,c=struct.unpack_from('<ii',b,o);o+=8;sl.append((nm,f,c))
        r=np.frombuffer(b,np.dtype([('p','<f4',3),('n','i1',4),('c','u1',4),('u','<f2',2)]),nv,o);o+=nv*24;ni=sum(c for _,_,c in sl);I=np.frombuffer(b,'<u4',ni,o).reshape(-1,3);o+=ni*4;res.append((r,I,sl))
    return res
COL={'paint':((.05,.13,.16),.25,.30),'accent':((.42,.38,.29),.0,.42),'chrome':((.72,.72,.70),1.,.16),'dark':((.050,.052,.060),.75,.42),'leather':((.13,.070,.040),0.,.62),'steel':((.24,.24,.25),.9,.40),'brass':((.52,.34,.13),1.,.30),'canvas':((.24,.21,.15),0.,.92)}
def mat(slot,paint,accent):
    n=slot+str(paint)+str(accent)
    if n in bpy.data.materials: return bpy.data.materials[n]
    m=bpy.data.materials.new(n);m.use_nodes=True;t=m.node_tree;P=t.nodes['Principled BSDF'];L=t.links.new
    if slot in ('glow','lamp'): P.inputs['Base Color'].default_value=(0,0,0,1);P.inputs['Emission Color'].default_value=(.36,.10,1.,1) if slot=='glow' else (1.,.55,.18,1);P.inputs['Emission Strength'].default_value=5. if slot=='glow' else 3.;return m
    if slot=='glass':
        g=t.nodes.new('ShaderNodeBsdfTransparent');g.inputs[0].default_value=(.42,.46,.48,1);x=t.nodes.new('ShaderNodeMixShader');f=t.nodes.new('ShaderNodeFresnel');f.inputs[0].default_value=1.6;P.inputs['Base Color'].default_value=(.02,.025,.03,1);P.inputs['Roughness'].default_value=.05;add=t.nodes.new('ShaderNodeMath');add.inputs[1].default_value=.16;L(f.outputs[0],add.inputs[0]);L(add.outputs[0],x.inputs[0]);L(g.outputs[0],x.inputs[1]);L(P.outputs[0],x.inputs[2]);L(x.outputs[0],t.nodes['Material Output'].inputs[0]);return m
    c,me,ro=COL[slot];c=paint if slot=='paint' else accent if slot=='accent' else c;v=t.nodes.new('ShaderNodeVertexColor');v.layer_name='C';mx=t.nodes.new('ShaderNodeMixRGB');mx.blend_type='MULTIPLY';mx.inputs[0].default_value=1;mx.inputs[1].default_value=(*c,1);L(v.outputs[0],mx.inputs[2]);L(mx.outputs[0],P.inputs['Base Color']);P.inputs['Metallic'].default_value=me
    co=t.nodes.new('ShaderNodeTexCoord');no=t.nodes.new('ShaderNodeTexNoise');no.inputs['Scale'].default_value=9;no.inputs['Detail'].default_value=6;L(co.outputs['Object'],no.inputs['Vector']);r=t.nodes.new('ShaderNodeMapRange');r.inputs[3].default_value=ro-.14;r.inputs[4].default_value=ro+.18;L(no.outputs[0],r.inputs[0]);L(r.outputs[0],P.inputs['Roughness'])
    if slot=='paint': P.inputs['Coat Weight'].default_value=.5;P.inputs['Coat Roughness'].default_value=.12
    return m
def place(name,lod,s,o,paint,accent,flip=1):
    R=read(name);r,I,sl=R[min(lod,len(R)-1)];p=r['p'].astype(float)*[flip,1,1]*[s[0],s[1],s[2]]+[o[0],o[1],o[2]];n=r['n'][:,:3].astype(float)*[flip,1,1]/[s[0],s[1],s[2]]
    p=p[:,[0,2,1]];n=n[:,[0,2,1]];n/=np.maximum(np.linalg.norm(n,axis=1,keepdims=True),1e-9);T=I[:,[0,2,1]] if flip>0 else I
    m=bpy.data.meshes.new(name);m.from_pydata(p.tolist(),[],T.tolist());m.polygons.foreach_set('use_smooth',[True]*len(T));mi=np.zeros(len(T),int)
    for k,(nm,f,c) in enumerate(sl): m.materials.append(mat(nm,paint,accent));mi[f//3:(f+c)//3]=k
    m.polygons.foreach_set('material_index',mi);c=r['c'].astype(float)/255;sh=(.26+.74*c[:,0])*(.84+.16*np.clip((c[:,1]-.5)*2.4,0,1));ca=m.color_attributes.new('C','FLOAT_COLOR','POINT');q=np.ones((len(p),4));q[:,:3]=sh[:,None];ca.data.foreach_set('color',q.ravel())
    m.normals_split_custom_set_from_vertices(n.tolist());ob=bpy.data.objects.new(name,m);bpy.context.collection.objects.link(ob);return ob,len(T)
def lampglass(pts,r,col,st):
    m=bpy.data.materials.new('l');m.use_nodes=True;P=m.node_tree.nodes['Principled BSDF'];P.inputs['Emission Color'].default_value=(*col,1);P.inputs['Emission Strength'].default_value=st
    for x,h,z in pts: bpy.ops.mesh.primitive_uv_sphere_add(radius=r,location=(x,z,h),scale=(1,.28,1));bpy.context.object.data.materials.append(m)
def words(s,size,at,yaw):
    t=bpy.data.curves.new('t','FONT');t.body=s;t.size=size;t.align_x='CENTER';t.align_y='CENTER';o=bpy.data.objects.new('t',t);bpy.context.collection.objects.link(o);o.location=(at[0],at[2],at[1]);o.rotation_euler=(math.pi/2,0,yaw);m=bpy.data.materials.new('t');m.use_nodes=True;P=m.node_tree.nodes['Principled BSDF'];P.inputs['Base Color'].default_value=(.9,.62,.25,1);P.inputs['Emission Color'].default_value=(1,.62,.25,1);P.inputs['Emission Strength'].default_value=.8;t.materials.append(m)
def vehicle(v,lod):
    n=0;S=lambda *q:place(*q)[1]
    if v in ('box','tarp','vault'):
        L,W,c=(6.6,2.35,.5) if v=='vault' else (7.6,2.4,.5);paint,accent={'box':((.055,.115,.10),(.36,.31,.22)),'tarp':((.20,.030,.022),(.36,.31,.22)),'vault':((.075,.095,.078),(.09,.09,.10))}[v];w=W/2.4;h=.905 if v=='vault' else 1.
        n+=S('fleet_cab',lod,(w,1,1),(0,0,L/2),paint,accent);[S('fleet_cab_door',lod,(w,1,1),(0,0,L/2),paint,accent,f) for f in (1,-1)];z=(L-2.2)/5.4;hy=h;n+=S('fleet_'+v,lod,(w,hy,z),(0,.32*(1-hy),-L/2),paint,accent)
        if lod<2: [S('fleet_stack',lod,(1,1,1),(x*1.0,1.70*h if v=='vault' else 1.68,L/2-2.13),paint,accent) for x in (1,-1)]
        zr={'box':-1.408,'tarp':-1.408,'vault':-1.328}[v];wx=W/2-.16
        for x in (wx,-wx): [place('fleet_pod',lod,(1,1,1),(x,.5,zz),paint,accent) for zz in (L/2-.8,zr)]
        lampglass([(x*(W/2-.295),.905,L/2+.02) for x in (1,-1)],.125,(1,.86,.62),6);lampglass([(x*(W/2-.27),.515*h+.03,-L/2-.13) for x in (1,-1)],.06,(1,.03,.02),4)
        if v=='box': words('VEYRA FREIGHT',.30,(1.2-.024,1.41,L*-.5+2.70),math.pi/2)
    elif v=='bus':
        paint,accent=(.035,.16,.24),(.44,.40,.31);n+=S('fleet_bus',lod,(1,1,1),(0,0,0),paint,accent)
        for x in (1.115,-1.115): [place('fleet_pod',lod,(1.04,1.04,1.04),(x,.52,zz),paint,accent) for zz in (4.668,-2.152)]
        lampglass([(x*.975,.87,5.515) for x in (1,-1)],.125,(1,.86,.62),6);lampglass([(x*1.075,1.02,-5.53) for x in (1,-1)],.06,(1,.03,.02),4)
        words('HARBOR ROW',.20,(0,2.57,5.19),math.pi)
    elif v in ('van','ambulance'):
        L,W,H,C=(5.4,2.05,2.3,.2) if v=='van' else (5.8,2.15,2.6,.2);paint,accent=((.30,.27,.21),(.30,.27,.21)) if v=='van' else ((.62,.60,.56),(.30,.03,.02));w=W/2.02;up=(H-C)/2.;al=L/5.3;ft=C-.2*up;n+=S('car_van',min(lod,1),(w,up,al),(0,ft,0),paint,accent);[S('car_van_door',0,(w,up,al),(0,ft,0),paint,accent,f) for f in (1,-1)]
        for x in (1,-1): n+=S('fleet_lantern',lod,(.8,.8,.8),(x*.93*w,ft+1.62*up,-.18*al),paint,accent,x)
        n+=S('fleet_vanback',lod,(w,up,al),(0,ft,0),paint,accent);o,c=place('fleet_canister',lod,(1,1,1.4),(0,0,0),paint,accent);o.rotation_euler=(0,0,math.pi/2);o.location=(0,-2.685*al,ft+1.155*up);n+=c
        if v=='van': n+=S('fleet_rack',lod,(.75*w,.46,al),(0,ft+2.20*up,-.75*al),paint,accent)
        for x in (W/2-.16,-W/2+.16): [place('fleet_pod',lod,(.38/.5*1.3,.38/.5,.38/.5),(x,.38,z),paint,accent) for z in (L*.3,-L*.3)]
    else:
        for i,q in enumerate(('fleet_rack','fleet_canister','fleet_lantern','fleet_stack','fleet_mirror','fleet_pod')): n+=S(q,lod,(1,1,1) if q!='fleet_lantern' else (2,2,2),((i-2.5)*1.05-(1.2 if q=='fleet_mirror' else 0)-(0.5 if i==0 else 0),(.06,.14,.30,.0,-1.3,.16)[i],0),(.1,.1,.1),(.1,.1,.1))
    return n
VIEW={'front':(35,-8,.72),'rear':(214,-9,.74),'side':(88,-4,.80),'low':(20,3,.66),'left':(-38,-8,.72),'close':(30,-6,.36)}
for job in a[2:]:
    q=job.split(':');v=q[0];view=q[1] if len(q)>1 else 'front';lod=int(q[2]) if len(q)>2 else 0
    bpy.ops.wm.read_factory_settings(use_empty=True);n=vehicle(v,lod);sc=bpy.context.scene;sc.render.engine='CYCLES';sc.cycles.device='CPU';sc.cycles.samples=28;sc.cycles.use_denoising=True;sc.cycles.max_bounces=5;sc.render.resolution_x=640;sc.render.resolution_y=420;sc.render.threads_mode='FIXED';sc.render.threads=4
    try: sc.view_settings.view_transform='AgX';sc.view_settings.look='AgX - Medium High Contrast'
    except Exception: pass
    w=bpy.data.worlds.new('w');sc.world=w;w.use_nodes=True;t=w.node_tree;co=t.nodes.new('ShaderNodeTexCoord');se=t.nodes.new('ShaderNodeSeparateXYZ');ra=t.nodes.new('ShaderNodeValToRGB');t.links.new(co.outputs['Generated'],se.inputs[0]);t.links.new(se.outputs[2],ra.inputs[0]);t.links.new(ra.outputs[0],t.nodes['Background'].inputs[0]);e=ra.color_ramp.elements;e[0].position=.0;e[0].color=(.62,.52,.44,1);e[1].position=.6;e[1].color=(.16,.27,.50,1);t.nodes['Background'].inputs[1].default_value=1.25
    az,el,k=VIEW[view];s=bpy.data.lights.new('s','SUN');s.energy=5.2;s.angle=.02;s.color=(1,.90,.76);o=bpy.data.objects.new('s',s);bpy.context.collection.objects.link(o);q=math.radians(az+(48 if view!='rear' else -48));o.rotation_euler=Vector((-math.sin(q)*.75,-math.cos(q)*.75,-.66)).to_track_quat('-Z','Y').to_euler()
    def slab(lo,hi,c,ro,bump):
        bpy.ops.mesh.primitive_cube_add(size=1,location=[(x+y)/2 for x,y in zip(lo,hi)],scale=[y-x for x,y in zip(lo,hi)]);m=bpy.data.materials.new('g');m.use_nodes=True;tt=m.node_tree;P=tt.nodes['Principled BSDF'];P.inputs['Roughness'].default_value=ro;b=tt.nodes.new('ShaderNodeTexBrick');b.inputs['Scale'].default_value=1.;b.inputs['Color1'].default_value=(*c,1);b.inputs['Color2'].default_value=(*[q*.72 for q in c],1);b.inputs['Mortar'].default_value=(*[q*.3 for q in c],1);b.inputs['Brick Width'].default_value=bump;b.inputs['Row Height'].default_value=bump*.5;b.inputs['Mortar Size'].default_value=.02;cc=tt.nodes.new('ShaderNodeTexCoord');mp=tt.nodes.new('ShaderNodeMapping');tt.links.new(cc.outputs['Object'],mp.inputs[0]);mp.inputs['Scale'].default_value=[y-x for x,y in zip(lo,hi)];mp.inputs['Rotation'].default_value=(0,0,0) if hi[2]<.1 else (math.pi/2,0,0) if hi[0]-lo[0]>hi[1]-lo[1] else (math.pi/2,0,math.pi/2);tt.links.new(mp.outputs[0],b.inputs[0]);tt.links.new(b.outputs[0],P.inputs['Base Color']);bpy.context.object.data.materials.append(m)
    slab((-60,-60,-.1),(60,60,0),(.30,.29,.275),.6,.45);slab((-14,-40,0),(-11,40,13),(.34,.31,.27),.8,1.2);slab((12,-40,0),(14,40,9),(.30,.28,.26),.8,1.2)
    sz={'bus':11.,'addons':6.,'vault':6.8,'van':5.4,'ambulance':5.8}.get(v,7.6);az,el,k=VIEW[view];az=math.radians(az);d=sz*1.55*k+1.5;tgt=np.array([0,0 if view!='close' else sz*.40,1.45 if v!='addons' else .7]);el=math.radians(-el);cam=bpy.data.cameras.new('c');cam.lens=42;c=bpy.data.objects.new('c',cam);bpy.context.collection.objects.link(c);D=np.array([math.sin(az)*math.cos(el),math.cos(az)*math.cos(el),math.sin(el)]);pos=tgt+D*d;pos[2]=max(pos[2],.35);c.location=pos
    c.rotation_euler=Vector((tgt-pos).tolist()).to_track_quat('-Z','Y').to_euler();sc.camera=c;sc.render.filepath=os.path.join(OUT,'%s_%s%s.png'%(v,view,'' if lod==0 else '_far%d'%lod));bpy.ops.render.render(write_still=True);print('SHOW',sc.render.filepath,n,flush=True)
