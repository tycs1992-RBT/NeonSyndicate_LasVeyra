"""Pictures of the seven skiff hulls, read back from the .bytes files the game reads. The game draws one side of a face:
the pictures leave the back of a face out the same way, and the job chk paints every back in a loud colour instead
(magenta paint, red brass, green lining, blue iron) from eight sides and one close view, for counting.
blender -b --factory-startup -t 4 -P hulls_show.py -- <parts folder> <picture folder> <job> ...
Jobs: sil:<hull>:<side|front>  day:<hull>  night:<hull>  far:<hull>:<level>  street  street_night  driver:<hull>  back:<hull>  chk:<hull>"""
import bpy,sys,os,math,struct,warnings; sys.dont_write_bytecode=True; warnings.simplefilter('ignore')
import numpy as np
from mathutils import Vector
a=sys.argv[sys.argv.index('--')+1:];KIT,OUT=a[0],a[1]
GAME='C:/games/NeonSyndicate_LookRevamp/Assets/NeonSyndicate/Resources/Look/Kit'
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import kit_hulls
DIM={h:(q['L'],q['W'],q['H'],q['r']) for h,q in kit_hulls.CARS.items()};LAMP={h:t['lamp'] for h,t in kit_hulls.TYPES.items()};STERN={h:t['stern'] for h,t in kit_hulls.TYPES.items()}
PAINT=dict(sedan=(.035,.085,.16),hatch=(.20,.035,.03),coupe=(.22,.11,.025),wedge=(.05,.13,.09),suv=(.13,.115,.10),pickup=(.16,.14,.085),van=(.09,.05,.12))
NEON=dict(sedan=(.25,.75,1.),hatch=(1.,.42,.10),coupe=(1.,.42,.10),wedge=(.2,.9,.8),suv=(.55,.3,1.),pickup=(.2,.9,.8),van=(.25,.75,1.))
def read(name):
    b=open(os.path.join(KIT if os.path.exists(os.path.join(KIT,name+'.bytes')) else GAME,name+'.bytes'),'rb').read();o=8;res=[]
    for _ in range(struct.unpack_from('<i',b,4)[0]):
        nv,ns=struct.unpack_from('<ii',b,o);o+=8;sl=[]
        for _ in range(ns): n=struct.unpack_from('<i',b,o)[0];o+=4;nm=b[o:o+n].decode();o+=n;f,c=struct.unpack_from('<ii',b,o);o+=8;sl.append((nm,f,c))
        r=np.frombuffer(b,np.dtype([('p','<f4',3),('n','i1',4),('c','u1',4),('u','<f2',2)]),nv,o);o+=nv*24;ni=sum(c for _,_,c in sl);I=np.frombuffer(b,'<u4',ni,o).reshape(-1,3);o+=ni*4;res.append((r,I,sl))
    return res
COL={'brass':((.62,.44,.17),1.,.24),'steel':((.3,.3,.32),1.,.35),'paint':(None,.30,.28),'chrome':((.62,.44,.17),1.,.24),'dark':((.050,.052,.060),.75,.42),'leather':((.045,.040,.040),0.,.62)}
SIL=False;CHK=False
def mat(slot,paint,neon):
    n=slot+str(paint)+str(neon)
    if n in bpy.data.materials: return bpy.data.materials[n]
    m=bpy.data.materials.new(n);m.use_nodes=True;t=m.node_tree;P=t.nodes['Principled BSDF'];L=t.links.new;out=t.nodes['Material Output']
    if SIL: e=t.nodes.new('ShaderNodeEmission');e.inputs[0].default_value=(0,0,0,1);L(e.outputs[0],out.inputs[0]);return m
    if CHK:
        geo=t.nodes.new('ShaderNodeNewGeometry');e=t.nodes.new('ShaderNodeEmission');e.inputs[0].default_value={'paint':(.1,.3,.6,1),'chrome':(.6,.5,.1,1),'glow':(.1,.7,.7,1),'dark':(.15,.15,.15,1),'leather':(.3,.2,.15,1)}.get(slot,(.4,.4,.4,1));b=t.nodes.new('ShaderNodeEmission');b.inputs[0].default_value={'paint':(1,0,1,1),'chrome':(1,0,0,1),'leather':(0,1,0,1),'dark':(0,0,1,1)}.get(slot,(1,1,0,1));tr=t.nodes.new('ShaderNodeBsdfTransparent');mix=t.nodes.new('ShaderNodeMixShader');L(geo.outputs['Backfacing'],mix.inputs[0]);L((tr if slot=='glass' else e).outputs[0],mix.inputs[1]);L((tr if slot=='glass' else b).outputs[0],mix.inputs[2]);L(mix.outputs[0],out.inputs[0]);return m
    if slot=='glow': P.inputs['Base Color'].default_value=(0,0,0,1);P.inputs['Emission Color'].default_value=(*neon,1);P.inputs['Emission Strength'].default_value=4.
    elif slot=='glass':
        g=t.nodes.new('ShaderNodeBsdfTransparent');g.inputs[0].default_value=(.50,.36,.20,1);x=t.nodes.new('ShaderNodeMixShader');f=t.nodes.new('ShaderNodeFresnel');f.inputs[0].default_value=1.5;P.inputs['Base Color'].default_value=(.03,.02,.012,1);P.inputs['Roughness'].default_value=.06;ad=t.nodes.new('ShaderNodeMath');ad.inputs[1].default_value=.42;L(f.outputs[0],ad.inputs[0]);L(ad.outputs[0],x.inputs[0]);L(g.outputs[0],x.inputs[1]);L(P.outputs[0],x.inputs[2]);P=x
    else:
        c,me,ro=COL[slot];c=paint if c is None else c;v=t.nodes.new('ShaderNodeVertexColor');v.layer_name='C';mx=t.nodes.new('ShaderNodeMixRGB');mx.blend_type='MULTIPLY';mx.inputs[0].default_value=1;mx.inputs[1].default_value=(*c,1);L(v.outputs[0],mx.inputs[2]);L(mx.outputs[0],P.inputs['Base Color']);P.inputs['Metallic'].default_value=me;P.inputs['Roughness'].default_value=ro
        if slot=='paint': P.inputs['Coat Weight'].default_value=.6;P.inputs['Coat Roughness'].default_value=.10
    # the back of a face is not drawn, as in the game
    geo=t.nodes.new('ShaderNodeNewGeometry');mix=t.nodes.new('ShaderNodeMixShader');L(geo.outputs['Backfacing'],mix.inputs[0]);L(P.outputs[0],mix.inputs[1]);L(t.nodes.new('ShaderNodeBsdfTransparent').outputs[0],mix.inputs[2]);L(mix.outputs[0],out.inputs[0]);return m
def place(name,lod,paint,neon,at=(0,0,0),yaw=0.,flip=1,s=(1,1,1),swing=None):
    R=read(name);r,I,sl=R[min(lod,len(R)-1)];p=r['p'].astype(float)*[flip*s[0],s[1],s[2]];n=r['n'][:,:3].astype(float)*[flip,1,1]
    p=p[:,[0,2,1]];n=n[:,[0,2,1]];n/=np.maximum(np.linalg.norm(n,axis=1,keepdims=True),1e-9);T=I[:,[0,2,1]] if flip>0 else I
    m=bpy.data.meshes.new(name);m.from_pydata(p.tolist(),[],T.tolist());m.polygons.foreach_set('use_smooth',[True]*len(T));mi=np.zeros(len(T),int)
    for k,(nm,f,c) in enumerate(sl): m.materials.append(mat(nm,paint,neon));mi[f//3:(f+c)//3]=k
    m.polygons.foreach_set('material_index',mi);c=r['c'].astype(float)/255;sh=(.26+.74*c[:,0])*(.84+.16*np.clip((c[:,1]-.5)*2.4,0,1));ca=m.color_attributes.new('C','FLOAT_COLOR','POINT');q=np.ones((len(p),4));q[:,:3]=sh[:,None];ca.data.foreach_set('color',q.ravel())
    m.normals_split_custom_set_from_vertices(n.tolist());ob=bpy.data.objects.new(name,m);bpy.context.collection.objects.link(ob)
    par=bpy.data.objects.new('e',None);bpy.context.collection.objects.link(par);par.location=at;par.rotation_euler=(0,0,yaw)
    if swing:
        h=bpy.data.objects.new('h',None);bpy.context.collection.objects.link(h);h.parent=par;h.location=(swing[0],swing[1],0);h.rotation_euler=(0,0,swing[2]);ob.parent=h;ob.location=(-swing[0],-swing[1],0)
    else: ob.parent=par;ob.location=(0,0,s[3] if len(s)>3 else 0)
    return par,len(T)
def shard(a,b,r,col,st,par):
    """a six sided crystal from a to b"""
    a=np.array(a,float);b=np.array(b,float);d=b-a;l=np.linalg.norm(d);d/=l;u=np.cross(d,[0,0,1.] if abs(d[2])<.9 else [1.,0,0]);u/=np.linalg.norm(u);v=np.cross(d,u);V=[a]
    for t in(.28,.72): V+=[a+d*l*t+(u*math.cos(i*1.047)+v*math.sin(i*1.047))*r for i in range(6)]
    V.append(b);F=[(0,1+(i+1)%6,1+i) for i in range(6)]+[(1+i,1+(i+1)%6,7+(i+1)%6,7+i) for i in range(6)]+[(13,7+i,7+(i+1)%6) for i in range(6)]
    m=bpy.data.meshes.new('s');m.from_pydata([list(x) for x in V],[],F);ma=bpy.data.materials.new('l');ma.use_nodes=True;P=ma.node_tree.nodes['Principled BSDF'];P.inputs['Base Color'].default_value=(0,0,0,1) if SIL else (*col,1);P.inputs['Emission Color'].default_value=(*col,1);P.inputs['Emission Strength'].default_value=0 if SIL else st;P.inputs['Roughness'].default_value=1;P.inputs['Specular IOR Level'].default_value=0;m.materials.append(ma);o=bpy.data.objects.new('s',m);bpy.context.collection.objects.link(o);o.parent=par
def hull(h,lod=0,at=(0,0,0),yaw=0.,night=False,paint=None,neon=None,swing=0.):
    L,W,H,r=DIM[h];paint=paint or PAINT[h];neon=neon or NEON[h];par,n=place('car_'+h,lod,paint,neon,at,yaw)
    d1=dict(sedan=.70,hatch=.46,coupe=.56,wedge=.76,suv=.50,pickup=.80,van=.78)[h]
    for f in(1,-1):
        o,c=place('car_'+h+'_door',0,paint,neon,(0,0,0),0,f,swing=(f*(W/2-.085),d1,f*swing if f>0 else 0));o.parent=par;n+=c
    s=r/.5
    for i,(x,z) in enumerate(((-1,1),(1,1),(-1,-1),(1,-1))):
        o,c=place('fleet_pod',min(lod,2),paint,neon,(x*(W/2-.16),z*.3*L,r),0,-x,(1.3*s,s,s));o.parent=par
    lx,ly,lz=LAMP[h];sx,sy,sz=STERN[h];on=1. if night else .06
    for x in(1,-1): shard((x*lx,ly-.02,lz-.13),(x*lx,ly+.02,lz+.15),.036,(1.,.74,.36),14*on,par)
    shard((-sx,sy,sz),(sx,sy,sz),.05,(1.,.28,.08),6*on+1,par)
    if h=='van': o,c=place('fleet_vanback',lod,paint,neon);o.parent=par
    if night:
        for x in(1,-1):
            sp=bpy.data.lights.new('b','SPOT');sp.energy=900;sp.spot_size=math.radians(26);sp.color=(1,.9,.7);sp.shadow_soft_size=.05;o=bpy.data.objects.new('b',sp);bpy.context.collection.objects.link(o);o.parent=par;o.location=(x*lx,ly+.1,lz);o.rotation_euler=(math.radians(84),0,0)
    return n
def figure(at):
    m=bpy.data.materials.new('f');m.use_nodes=True;m.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value=(0,0,0,1) if SIL else (.32,.24,.20,1)
    for z,r,h in((.45,.13,.90),(1.20,.19,.62),(1.66,.11,.24)):
        bpy.ops.mesh.primitive_cylinder_add(radius=r,depth=h,location=(at[0],at[1],z),vertices=12);bpy.context.object.data.materials.append(m);bpy.context.object.scale=(1,.62,1)
def world(night,sil=False):
    sc=bpy.context.scene;w=bpy.data.worlds.new('w');sc.world=w;w.use_nodes=True;t=w.node_tree;bg=t.nodes['Background']
    if sil: bg.inputs[0].default_value=(1,1,1,1);bg.inputs[1].default_value=1;return
    bg.inputs[0].default_value=(.012,.018,.045,1) if night else (.50,.62,.86,1);bg.inputs[1].default_value=.35 if night else 1.1
    s=bpy.data.lights.new('s','SUN');s.energy=.10 if night else 4.6;s.angle=.03;s.color=(.6,.7,1) if night else (1,.92,.80);o=bpy.data.objects.new('s',s);bpy.context.collection.objects.link(o);o.rotation_euler=Vector((-.55,.45,-.70)).to_track_quat('-Z','Y').to_euler()
    bpy.ops.mesh.primitive_plane_add(size=160);m=bpy.data.materials.new('g');m.use_nodes=True;tt=m.node_tree;P=tt.nodes['Principled BSDF'];P.inputs['Roughness'].default_value=.55;b=tt.nodes.new('ShaderNodeTexBrick');b.inputs['Scale'].default_value=44.;b.inputs['Color1'].default_value=(.52,.48,.42,1);b.inputs['Color2'].default_value=(.44,.41,.36,1);b.inputs['Mortar'].default_value=(.20,.19,.17,1);b.inputs['Mortar Size'].default_value=.03;tt.links.new(b.outputs[0],P.inputs['Base Color']);bpy.context.object.data.materials.append(m)
def shoot(name,pos,tgt,lens=42,size=(640,420),ortho=None,samples=24):
    sc=bpy.context.scene;sc.render.engine='CYCLES';sc.cycles.device='CPU';sc.cycles.samples=samples;sc.cycles.use_denoising=not CHK;sc.cycles.max_bounces=4;sc.cycles.transparent_max_bounces=6;sc.render.resolution_x,sc.render.resolution_y=size;sc.render.threads_mode='FIXED';sc.render.threads=4
    try: sc.view_settings.view_transform='Standard' if SIL or CHK else 'AgX'
    except Exception: pass
    cam=bpy.data.cameras.new('c');cam.lens=lens;c=bpy.data.objects.new('c',cam);bpy.context.collection.objects.link(c);c.location=pos
    if ortho: cam.type='ORTHO';cam.ortho_scale=ortho
    c.rotation_euler=(Vector(tgt)-Vector(pos)).to_track_quat('-Z','Y').to_euler();sc.camera=c;os.makedirs(OUT,exist_ok=True);sc.render.filepath=os.path.join(OUT,name+'.png');bpy.ops.render.render(write_still=True);print('SHOW',sc.render.filepath,flush=True)
for job in a[2:]:
    q=job.split(':');kind=q[0];h=q[1] if len(q)>1 else '';bpy.ops.wm.read_factory_settings(use_empty=True);SIL=kind=='sil';night=kind in('night','street_night')
    CHK=kind=='chk';world(night,SIL or CHK)
    if kind=='sil':
        hull(h)
        if q[2]=='side': shoot('sil_%s_side'%h,(60,0,1.0),(0,0,1.0),size=(760,330),ortho=6.6,samples=4)
        else: shoot('sil_%s_front'%h,(4.6,7.4,1.8),(0,.1,.85),lens=46,size=(760,430),samples=4)
    elif kind=='chk':
        hull(h,swing=math.radians(50))
        for i,pos in enumerate(((6,7,3),(-6,-7,3),(9,0,.9),(0,9,1.2),(0,-9,1.2),(3,2,-6),(-5,6,.4),(1,-4,7))): shoot('chk_%s_%d'%(h,i),pos,(0,0,.8),lens=45,size=(520,330),samples=1)
        shoot('chkz_%s'%h,(3.2,3.6,2.6),(0,-.3,1.0),lens=70,size=(1000,640),samples=1)
    elif kind in('day','night'):
        n=hull(h,night=night);figure((DIM[h][1]/2+.75,.2,0));shoot('%s_%s'%(kind,h),(4.6,5.6,1.7),(0,.1,.85),lens=40,size=(760,480))
    elif kind=='back':
        n=hull(h,swing=math.radians(55));figure((-DIM[h][1]/2-.8,-.4,0));shoot('back_%s'%h,(4.6,-6.6,2.3),(0,0,.8),lens=40,size=(760,480))
    elif kind=='far':
        n=hull(h,int(q[2]));shoot('far%s_%s'%(q[2],h),(5.6,6.6,1.75),(0,.2,.85),lens=40,size=(380,240),samples=12);print('TRIS',h,q[2],n)
    elif kind in('street','street_night'):
        for i,(hh,x,y,yaw) in enumerate((('sedan',-2.2,4,0),('coupe',2.4,9,math.pi),('suv',-2.2,13,0),('hatch',2.3,18,math.pi),('pickup',-2.2,23,0),('van',2.6,29,math.pi),('wedge',-2.3,-3.5,0))): hull(hh,0 if y<16 else 1,(x,y,0),yaw+math.pi,night)
        figure((-5.2,7,0));figure((5.4,15,0));shoot(kind,(.4,-9.5,1.65),(0,12,1.0),lens=30,size=(1280,560),samples=28)
    elif kind=='driver':
        hull(h);hull('coupe',0,(3.6,14,0),math.pi);shoot('driver_%s'%h,(0,-DIM[h][0]/2-4.6,2.75),(0,3.5,1.1),lens=24,size=(760,430))
