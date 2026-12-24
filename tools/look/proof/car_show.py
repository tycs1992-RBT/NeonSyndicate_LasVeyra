"""Proof pictures of the carriage parts on hover cars and of the stone road lamp post. The car hulls are read back from the
.bytes files the game reads; the brass, crystal and lamp pieces repeat the numbers of Core/Look/LookCarParts.cs and
LookRoadStoneLamp.cs (keep them in step by hand). Pictures only: nothing here is read by the game.
blender -b --factory-startup -t 4 -P car_show.py -- <kit folder> <picture folder> [name ...]"""
import bpy,sys,os,math,struct
import numpy as np
from mathutils import Vector
a=sys.argv[sys.argv.index('--')+1:];KIT,OUT=a[0],a[1];WANT=a[2:]
def read(name):
    b=open(os.path.join(KIT,name+'.bytes'),'rb').read();o=8;res=[]
    for _ in range(struct.unpack_from('<i',b,4)[0]):
        nv,ns=struct.unpack_from('<ii',b,o);o+=8;sl=[]
        for _ in range(ns): n=struct.unpack_from('<i',b,o)[0];o+=4;nm=b[o:o+n].decode();o+=n;f,c=struct.unpack_from('<ii',b,o);o+=8;sl.append((nm,f,c))
        r=np.frombuffer(b,np.dtype([('p','<f4',3),('n','i1',4),('c','u1',4),('u','<f2',2)]),nv,o);o+=nv*24;ni=sum(c for _,_,c in sl);I=np.frombuffer(b,'<u4',ni,o).reshape(-1,3);o+=ni*4;res.append((r,I,sl))
    return res
def eul(x,y,z):
    x,y,z=[math.radians(v) for v in (x,y,z)]
    X=np.array([[1,0,0],[0,math.cos(x),-math.sin(x)],[0,math.sin(x),math.cos(x)]]);Y=np.array([[math.cos(y),0,math.sin(y)],[0,1,0],[-math.sin(y),0,math.cos(y)]]);Z=np.array([[math.cos(z),-math.sin(z),0],[math.sin(z),math.cos(z),0],[0,0,1]])
    return Y@X@Z
I3=np.eye(3)
class Soup:
    def __init__(s): s.parts={}
    def tri(s,mat,V,F): P=s.parts.setdefault(mat,[[],[],0]);P[0].append(np.asarray(V,float));P[1].append(np.asarray(F,int)+P[2]);P[2]+=len(V)
    def box(s,mat,c,size,rot=I3):
        h=np.asarray(size,float)/2;V=np.array([[x,y,z] for x in(-1,1) for y in(-1,1) for z in(-1,1)])*h;V=V@np.asarray(rot).T+np.asarray(c,float)
        s.tri(mat,V,[[0,1,3],[0,3,2],[4,6,7],[4,7,5],[0,4,5],[0,5,1],[2,3,7],[2,7,6],[0,2,6],[0,6,4],[1,5,7],[1,7,3]])
    def cyl(s,mat,base,r0,r1,h,n,rot=I3,caps=True):
        an=np.arange(n)*2*math.pi/n;lo=np.stack([np.cos(an)*r0,np.zeros(n),np.sin(an)*r0],1);hi=np.stack([np.cos(an)*r1,np.full(n,h),np.sin(an)*r1],1)
        V=np.concatenate([lo,hi,[[0,0,0],[0,h,0]]])@np.asarray(rot).T+np.asarray(base,float);F=[]
        for i in range(n):
            j=(i+1)%n;F+=[[i,j,n+j],[i,n+j,n+i]]
            if caps: F+=[[2*n,j,i],[2*n+1,n+i,n+j]]
        s.tri(mat,V,F)
    def limb(s,mat,a,b,w,h):
        a=np.asarray(a,float);b=np.asarray(b,float);d=b-a;L=np.linalg.norm(d);f=d/L;r=np.cross([0,1,0],f)
        r=np.array([1.,0,0]) if np.linalg.norm(r)<1e-5 else r/np.linalg.norm(r);u=np.cross(f,r);s.box(mat,(a+b)/2,(w,h,L+.01),np.stack([r,u,f],1))
    def crystal(s,mat,base,r,h,rot=I3):
        up=np.asarray(rot)@[0,1,0];s.cyl(mat,base,r*.72,r,h*.62,6,rot,True);s.cyl(mat,np.asarray(base)+up*h*.62,r,r*.05,h*.38,6,rot,False)
    def shard(s,mat,c,r,h,rot=I3):
        up=np.asarray(rot)@[0,1,0];c=np.asarray(c,float);s.cyl(mat,c-up*h*.2,r,r,h*.4,6,rot,False);s.cyl(mat,c+up*h*.2,r,r*.05,h*.3,6,rot,False);s.cyl(mat,c-up*h*.2,r,r*.05,h*.3,6,rot@eul(180,0,0),False)
    def objects(s,mats):
        for mat,(V,F,_) in s.parts.items():
            V=np.concatenate(V)[:,[0,2,1]];F=np.concatenate(F);m=bpy.data.meshes.new(mat);m.from_pydata(V.tolist(),[],F.tolist());ca=m.color_attributes.new('C','FLOAT_COLOR','POINT');ca.data.foreach_set('color',np.ones(len(V)*4));m.materials.append(mats(mat));ob=bpy.data.objects.new(mat,m);bpy.context.collection.objects.link(ob)
            bpy.context.view_layer.objects.active=ob;bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.normals_make_consistent(inside=False);bpy.ops.object.mode_set(mode='OBJECT')
FAMILY={'ember':(1,.33,.06),'storm':(.12,.86,.78),'void':(.50,.20,1),'glass':(.30,.66,1)}
def lacquer(p):
    mx,mn=max(p),min(p);sat=(mx-mn)/mx if mx>1e-4 else 0;val=min(max(mx*.62,.16),.46);keep=min(sat,.62)
    if mx<1e-4: return (val,val*.94,val*.86)
    k=keep/sat if sat>1e-4 else 0;r,g,b=[1-(1-c/mx)*k for c in p];return (val*r,val*g*.96,val*b*.88)
def lin(c): return tuple(((v+.055)/1.055)**2.4 if v>.04045 else v/12.92 for v in c)
def mats(paint,fam):
    def make(name):
        key=name+str(paint)+str(fam)
        if key in bpy.data.materials: return bpy.data.materials[key]
        m=bpy.data.materials.new(key);m.use_nodes=True;t=m.node_tree;P=t.nodes['Principled BSDF'];L=t.links.new
        def emit(c,st): P.inputs['Base Color'].default_value=(*[v*.25 for v in c],1);P.inputs['Emission Color'].default_value=(*c,1);P.inputs['Emission Strength'].default_value=st;P.inputs['Roughness'].default_value=.15
        if name in('glow','family'): emit(lin(fam),2.6);return m
        if name=='lamp': emit(lin((1.,.80,.50)),1.5);return m
        if name=='tail': emit(lin((.85,.22,.06)),1.6);return m
        if name=='glass':
            P.inputs['Base Color'].default_value=(.012,.010,.009,1);P.inputs['Roughness'].default_value=.06;P.inputs['Alpha'].default_value=.82;return m
        c,me,ro={'paint':(lin(paint),.0,.30),'accent':(lin(paint),0.,.4),'chrome':(lin((.80,.62,.30)),1.,.30),'brass':(lin((.80,.62,.30)),1.,.30),'dark':((.035,.036,.04),.8,.42),'iron':((.03,.03,.034),.85,.45),'leather':((.10,.055,.03),0.,.62),'stone':(lin((.70,.65,.56)),0.,.85),'ground':(lin((.62,.57,.48)),0.,.8),'cloth':(tuple(v*.5 for v in lin(fam)),0.,.8)}[name]
        v=t.nodes.new('ShaderNodeVertexColor');v.layer_name='C';mx=t.nodes.new('ShaderNodeMixRGB');mx.blend_type='MULTIPLY';mx.inputs[0].default_value=1;mx.inputs[1].default_value=(*c,1);L(v.outputs[0],mx.inputs[2]);L(mx.outputs[0],P.inputs['Base Color']);P.inputs['Metallic'].default_value=me;P.inputs['Roughness'].default_value=ro
        if name=='paint': P.inputs['Coat Weight'].default_value=.6;P.inputs['Coat Roughness'].default_value=.10
        return m
    return make
def place(name,lod,o,make,flip=1):
    R=read(name);r,I,sl=R[min(lod,len(R)-1)];p=r['p'].astype(float)*[flip,1,1]+o;n=r['n'][:,:3].astype(float)*[flip,1,1];nose=r['p'][:,2].max()
    p=p[:,[0,2,1]];n=n[:,[0,2,1]];n/=np.maximum(np.linalg.norm(n,axis=1,keepdims=True),1e-9);T=I[:,[0,2,1]] if flip>0 else I
    m=bpy.data.meshes.new(name);m.from_pydata(p.tolist(),[],T.tolist());m.polygons.foreach_set('use_smooth',[True]*len(T));mi=np.zeros(len(T),int)
    for k,(nm,f,c) in enumerate(sl): m.materials.append(make(nm));mi[f//3:(f+c)//3]=k
    m.polygons.foreach_set('material_index',mi);c=r['c'].astype(float)/255;sh=(.26+.74*c[:,0])*(.84+.16*np.clip((c[:,1]-.5)*2.4,0,1));ca=m.color_attributes.new('C','FLOAT_COLOR','POINT');q=np.ones((len(p),4));q[:,:3]=sh[:,None];ca.data.foreach_set('color',q.ravel())
    m.normals_split_custom_set_from_vertices(n.tolist());ob=bpy.data.objects.new(name,m);bpy.context.collection.objects.link(ob);return nose
MODEL={'sedan':(4.7,1.86,1.45,.20,.34,0),'hatch':(3.9,1.75,1.48,.20,.31,0),'coupe':(4.85,1.94,1.33,.16,.355,0),'suv':(4.75,1.98,1.82,.30,.415,0)}
def car(style,paint,fam,x0=0.,new=True):
    L,W,H,C,R,rise=MODEL[style];make=mats(lacquer(paint) if new else paint,FAMILY[fam] if new else (.2,1.,.5));o=np.array([x0,0,0]);nose=place('car_'+style,0,o,make)
    for sd in (1,-1):
        place('car_'+style+'_door',0,o,make,sd)
    s=Soup();cx=W/2-.205;zf=.3*L;lampZ=min(zf+.70,L/2-.12);cut=R*.92;top=2*R+rise
    head=[np.array([sd*cx,cut+(top-cut)*.60,lampZ+.012])+o for sd in(-1,1)];tail=[np.array([sd*cx,cut+(top-cut)*.55+.007,max(-zf-.80,-L/2+.10)-.072])+o for sd in(-1,1)]
    for sd in (-1,1):   # hover pods
        for z in (zf,-zf): s.cyl('dark',o+[sd*(W/2-.16)-.12,R,z],R*.9,R*.9,.24,14,eul(0,0,-90));s.cyl('glow',o+[sd*(W/2-.16)-.10,.06,z],R*.55,R*.5,.03,10)
    if not new:
        for h in head: s.cyl('lamp',h-[0,0,.02],.09,.07,.04,12,eul(90,0,0))
        for t in tail: s.cyl('tail',t+[0,0,.02],.053,.04,.04,12,eul(-90,0,0))
        s.objects(make);return
    keel=min(max(C*.55,.05),.14);rz=top-C;ah=eul(90,0,0)
    p0=o+[0,C-keel*.3,nose-.60];p1=o+[0,C+.02,nose-.10];p2=o+[0,C+rz*.45,nose+.05];p3=o+[0,top+.04,nose-.02]
    s.limb('brass',p0,p1,.06,.07);s.limb('brass',p1,p2,.05,.10);s.limb('brass',p2,p3,.035,.07);s.cyl('brass',p3-[0,.01,0],.045,.03,.05,6)
    for k in (-1,0,1): s.box('brass',o+[0,C-.005,k*.26*L],(W-.36,.045,.06))
    for sd in (-1,1): s.box('brass',o+[sd*(W/2-.015),C+.05,0],(.03,.045,.46*L));s.box('brass',o+[0,C-keel*.5,sd*.36*L],(.10,keel+.02,.10))
    lr=.091
    for h in head: s.cyl('brass',h-[0,0,.05],lr*1.32,lr*1.32,.05,8,ah);s.cyl('lamp',h-[0,0,.03],lr*.9,lr,.05,6,ah,False);s.cyl('lamp',h+[0,0,.02],lr,lr*.22,.10,6,ah)
    y=C-keel*.5;r=keel*.5;s.cyl('glow',o+[0,y,0],r,r*.18,.36*L,4,ah,False);s.cyl('glow',o+[0,y,0],r,r*.18,.36*L,4,eul(-90,0,0),False)
    s.shard('glow',o+[0,top+.17,nose+.005],.036,.24,eul(14,0,0))
    for t in tail: s.shard('glow',t+[0,.03,0],.05,.26,eul(-24,0,0))
    mid=(tail[0]+tail[1])/2+[0,-.09,0];bk=eul(-90,0,0);s.cyl('tail',mid+[0,0,.03],.075,.075,.03,4,bk,False);s.cyl('tail',mid,.075,.02,.04,4,bk)
    s.objects(make)
def lamppost(pos,fam,hang):
    s=Soup();p=np.asarray(pos,float);up=np.array([0,1.,0]);fw=np.array([0,0,1.]);e8=eul(0,22.5,0)
    s.box('stone',p+up*.09,(.66,.18,.66));s.cyl('stone',p+up*.18,.30,.24,.16,8,e8,False);s.cyl('stone',p+up*.34,.21,.19,.40,8,e8,False);s.cyl('stone',p+up*.74,.26,.26,.08,8,e8);s.cyl('stone',p+up*.82,.20,.12,.10,8,e8)
    prev=None;V=[];F=[]
    for i in range(17):
        y=.92+(7.0-.92)*i/16;t=min(max((y-2.6)/1.8,0),1);t=t*t*(3-2*t);turn=t*90+45;r=.075*1.4142*(1-.18*i/16)
        ring=[p+up*y+eul(0,turn+k*90,0)@fw*r for k in range(4)];V+=ring
        if i: 
            b=(i-1)*4
            for k in range(4): F+=[[b+k,b+4+k,b+4+(k+1)%4],[b+k,b+4+(k+1)%4,b+(k+1)%4]]
    s.tri('iron',V,F)
    for y in (.92,2.5,4.5,6.95): s.cyl('brass',p+up*(y-.04),.115,.115,.08,8,e8)
    last=p+up*7.02;head=p+up*7.18+fw*2.15
    for i in range(1,7):
        t=i/6;at=p+fw*(2.15*t)+up*(7.02+.56*math.sin(t*math.pi*.82)+.20*t);s.limb('iron',last,at,.07,.09);last=at
    s.limb('iron',p+up*6.2+fw*.07,p+up*7.25+fw*.95,.045,.06);cage=head+up*.12;s.limb('iron',last,cage+up*.10,.03,.03)
    s.cyl('brass',cage-up*.02,.25,.06,.14,6);s.cyl('brass',head-up*.70,.20,.20,.035,6);s.crystal('family',head-up*.70,.075,.30,eul(180,0,0))
    for k in range(4): sd=eul(0,45+k*90,0)@fw;s.limb('brass',cage+sd*.21,head-up*.68+sd*.19,.022,.022)
    s.crystal('lamp',head+up*.02,.17,.62,eul(180,0,0));s.shard('family',cage+up*.30,.07,.42)
    hg=p+fw*1.05+up*7.55
    if hang==1:
        for i in range(7): s.box('iron',hg-up*(.10+i*.13),(.05,.12,.015) if i%2==0 else (.015,.12,.05))
        s.cyl('brass',hg-up*1.16,.012,.06,.14,6)
    if hang==2: s.box('brass',hg-up*.06,(.03,.03,.52));s.box('cloth',hg-up*.62,(.012,1.10,.44));s.box('cloth',hg-up*1.25,(.012,.18,.22))
    return s
def scene(night=False):
    bpy.ops.wm.read_factory_settings(use_empty=True);sc=bpy.context.scene;sc.render.engine='CYCLES';sc.cycles.device='CPU';sc.cycles.samples=40;sc.cycles.use_denoising=True;sc.cycles.max_bounces=5;sc.render.resolution_x=1280;sc.render.resolution_y=720;sc.render.threads_mode='FIXED';sc.render.threads=4
    sc.view_settings.view_transform='Filmic' if 'Filmic' in [i.identifier for i in type(sc.view_settings).bl_rna.properties['view_transform'].enum_items] else 'AgX'
    w=bpy.data.worlds.new('w');sc.world=w;w.use_nodes=True;bg=w.node_tree.nodes['Background'];bg.inputs[0].default_value=(.02,.03,.07,1) if night else (.45,.55,.75,1);bg.inputs[1].default_value=.35 if night else 1.1
    su=bpy.data.lights.new('s','SUN');su.energy=.15 if night else 3.4;su.color=(.6,.7,1) if night else (1,.93,.82);su.angle=.03;o=bpy.data.objects.new('s',su);bpy.context.collection.objects.link(o);o.rotation_euler=(math.radians(52),0,math.radians(-40))
    return sc
def ground(make,size=60):
    s=Soup();s.box('ground',(0,-.05,0),(size,.1,size));s.objects(make)
def shoot(sc,name,pos,tgt,lens=42):
    cam=bpy.data.cameras.new('c');cam.lens=lens;c=bpy.data.objects.new('c',cam);bpy.context.collection.objects.link(c);P=Vector((pos[0],pos[2],pos[1]));T=Vector((tgt[0],tgt[2],tgt[1]));c.location=P;c.rotation_euler=(T-P).to_track_quat('-Z','Y').to_euler();sc.camera=c
    sc.render.filepath=os.path.join(OUT,name+'.png');bpy.ops.render.render(write_still=True);print('SHOW',sc.render.filepath,flush=True)
ROW=[('sedan',(.75,.05,.06),'storm'),('hatch',(.05,.10,.35),'ember'),('suv',(.08,.35,.18),'void')]
def want(n): return not WANT or any(n.startswith(w) for w in WANT)
for view,pos,tgt in (('front',(4.2,1.7,9.2),(0,.6,.3)),('side',(11.5,1.5,.2),(0,.6,0)),('back',(-4.2,1.9,-9.2),(0,.6,-.3))):
    if not want('12_cars_'+view): continue
    sc=scene()
    for i,(st,pa,fa) in enumerate(ROW):
        if view=='side': sc2=None
        car(st,pa,fa,(i-1)*3.3 if view!='side' else 0)
        if view=='side': break
    ground(mats((0,0,0),(0,0,0)))
    if view=='side':
        # side view: the three cars nose to tail would hide each other, so one picture each
        shoot(sc,'12_cars_side_sedan',pos,tgt,50)
        for st,pa,fa in ROW[1:]:
            sc=scene();car(st,pa,fa);ground(mats((0,0,0),(0,0,0)));shoot(sc,'12_cars_side_'+st,pos,tgt,50)
    else: shoot(sc,'12_cars_'+view,pos,tgt,40)
if want('13_car_before'):
    sc=scene();car('sedan',(.75,.05,.06),'storm',-1.8,False);car('sedan',(.75,.05,.06),'storm',1.8,True);ground(mats((0,0,0),(0,0,0)));shoot(sc,'13_car_before_after',(3.6,1.7,8.6),(0,.6,.3),40)
for nm,night in (('11_lamp_posts_day',False),('11_lamp_posts_night',True)):
    if not want(nm): continue
    sc=scene(night);make=mats((0,0,0),FAMILY['storm'])
    for i,(x,h) in enumerate(((-3.2,0),(0,2),(3.2,1))): lamppost((x,0,0),'storm',h).objects(make)
    ground(make);shoot(sc,nm,(7.5,3.2,11.5),(0.3,4.1,1.0),30)
if want('11_lamp_head'):
    sc=scene();make=mats((0,0,0),FAMILY['ember']);lamppost((0,0,0),'ember',2).objects(make);ground(make);shoot(sc,'11_lamp_head_near',(2.6,6.2,5.2),(0,6.9,1.6),50)
if want('11_lamp_foot'):
    sc=scene();make=mats((0,0,0),FAMILY['ember']);lamppost((0,0,0),'ember',0).objects(make);ground(make);shoot(sc,'11_lamp_foot_near',(1.6,1.3,2.6),(0,.9,0),40)
