"""Pictures of the fused bike forms and the service parts, put together from the .bytes files the game reads (sport bike, same places as LookFusionRules).
blender -b --factory-startup -t 4 -P fusions_show.py -- <parts folder> <picture folder> <what>[:<view>[:<level>]] ...
What: vent vent_fold kiln coil service cars air. Views: rear front side top."""
import bpy,sys,os,math,struct,warnings; sys.dont_write_bytecode=True; warnings.simplefilter('ignore')
import numpy as np
from mathutils import Vector
a=sys.argv[sys.argv.index('--')+1:];KIT,OUT=a[0],a[1];GAME='C:/games/NeonSyndicate_LookRevamp/Assets/NeonSyndicate/Resources/Look/Kit'
def read(name):
    b=open(os.path.join(KIT if os.path.exists(os.path.join(KIT,name+'.bytes')) else GAME,name+'.bytes'),'rb').read();o=8;res=[]
    for _ in range(struct.unpack_from('<i',b,4)[0]):
        nv,ns=struct.unpack_from('<ii',b,o);o+=8;sl=[]
        for _ in range(ns): n=struct.unpack_from('<i',b,o)[0];o+=4;nm=b[o:o+n].decode();o+=n;f,c=struct.unpack_from('<ii',b,o);o+=8;sl.append((nm,f,c))
        r=np.frombuffer(b,np.dtype([('p','<f4',3),('n','i1',4),('c','u1',4),('u','<f2',2)]),nv,o);o+=nv*24;ni=sum(c for _,_,c in sl);I=np.frombuffer(b,'<u4',ni,o).reshape(-1,3);o+=ni*4;res.append((r,I,sl))
    return res
C={'scale':((.42,.42,.55),.42,0,0),'crystal':((.10,.62,.66),.12,0,.35),'membrane':((.16,.44,.48),.25,0,.10),'stone':((.19,.165,.145),.85,0,0),'steel':((.17,.175,.185),.38,.9,0),'brass':((.40,.24,.075),.32,1,0),'copper':((.55,.20,.09),.28,1,0),'dark':((.022,.022,.025),.45,.5,0),
 'chrome':((.55,.56,.58),.12,1,0),'bone':((.55,.50,.42),.5,0,0),'glow':((.3,.9,1.),.2,0,4.),'lamp':((1.,.80,.42),.2,0,2.),'paint':((.02,.02,.024),.22,.3,0),'leather':((.05,.03,.02),.6,0,0),'glass':((.03,.035,.04),.05,0,0),'rubber':((.02,.02,.02),.7,0,0),'cream':((.60,.58,.53),.28,.1,0)}
def mat(slot,tone):
    if (slot,tone) in MT: return MT[(slot,tone)]
    col,ro,me,em=C.get(slot,C['steel'])
    if tone in('red','blue') and slot=='lamp': col,em=((1.,.04,.03) if tone=='red' else (.04,.12,1.)),3.
    if slot=='glow': col={'kiln':(1.,.30,.05),'coil':(.25,.80,1.),'vent':(.35,.95,1.)}.get(tone,(.55,.35,1.))
    if tone=='coil' and slot in('crystal','membrane'): col=(.045,.36,.50) if slot=='crystal' else (.06,.22,.36)
    m=bpy.data.materials.new(slot);m.use_nodes=True;t=m.node_tree;P=t.nodes['Principled BSDF'];L=t.links.new;v=t.nodes.new('ShaderNodeVertexColor');v.layer_name='C';x=t.nodes.new('ShaderNodeMix');x.data_type='RGBA';x.blend_type='MULTIPLY';x.inputs[0].default_value=1.;x.inputs[6].default_value=(*col,1);L(v.outputs[0],x.inputs[7]);L(x.outputs[2],P.inputs['Base Color'])
    P.inputs['Roughness'].default_value=ro;P.inputs['Metallic'].default_value=me;P.inputs['Emission Color'].default_value=(*col,1);P.inputs['Emission Strength'].default_value=em
    if slot in('crystal','membrane'): P.inputs['Coat Weight'].default_value=.6
    if slot in('stone','scale'): n=t.nodes.new('ShaderNodeTexNoise');n.inputs['Scale'].default_value=38;b=t.nodes.new('ShaderNodeBump');b.inputs['Strength'].default_value=.45 if slot=='stone' else .2;b.inputs['Distance'].default_value=.004;L(n.outputs[0],b.inputs['Height']);L(b.outputs[0],P.inputs['Normal'])
    MT[(slot,tone)]=m;return m
def Rx(d): d=math.radians(d);c,s=math.cos(d),math.sin(d);return np.array([[1,0,0],[0,c,-s],[0,s,c]])
def Ry(d): d=math.radians(d);c,s=math.cos(d),math.sin(d);return np.array([[c,0,s],[0,1,0],[-s,0,c]])
def Rz(d): d=math.radians(d);c,s=math.cos(d),math.sin(d);return np.array([[c,-s,0],[s,c,0],[0,0,1]])
def put(name,lod,tone,at=(0,0,0),s=(1,1,1),R=None,par=None):
    """scale, turn and move in the axes of the game, then the parent (3x3 turn, move)"""
    r,I,sl=(lambda q:q[min(lod,len(q)-1)])(read(name));s=np.array(s,float);R=np.eye(3) if R is None else R;p=(r['p']*s)@R.T+np.array(at,float);n=(r['n'][:,:3]/s)@R.T
    if par is not None: p=p@par[0].T+par[1];n=n@par[0].T
    p=p[:,[0,2,1]];n=n[:,[0,2,1]];n=n/np.maximum(np.linalg.norm(n,axis=1,keepdims=True),1e-9);T=I[:,[0,2,1]] if np.prod(s)>0 else I
    m=bpy.data.meshes.new(name);m.from_pydata(p.tolist(),[],T.tolist());m.polygons.foreach_set('use_smooth',[True]*len(T));mi=np.zeros(len(T),int)
    for k,(nm,f,c) in enumerate(sl): m.materials.append(mat(nm,tone));mi[f//3:(f+c)//3]=k
    m.polygons.foreach_set('material_index',mi);c=r['c'].astype(float)/255;sh=(.26+.74*c[:,0])*(.84+.16*np.clip((c[:,1]-.5)*2.4,0,1));ca=m.color_attributes.new('C','FLOAT_COLOR','POINT');q=np.ones((len(p),4));q[:,:3]=sh[:,None];ca.data.foreach_set('color',q.ravel())
    m.normals_split_custom_set_from_vertices(n.tolist());ob=bpy.data.objects.new(name,m);bpy.context.collection.objects.link(ob);COUNT[0]+=len(r);COUNT[1]+=len(T)
def slerp(A,B,t):
    M=A.T@B;an=math.acos(max(-1,min(1,(np.trace(M)-1)/2)))
    if an<1e-5: return A
    ax=np.array([M[2,1]-M[1,2],M[0,2]-M[2,0],M[1,0]-M[0,1]])/(2*math.sin(an)+1e-9);K=np.array([[0,-ax[2],ax[1]],[ax[2],0,-ax[0]],[-ax[1],ax[0],0]]);h=an*t;return A@(np.eye(3)+math.sin(h)*K+(1-math.cos(h))*K@K)
def scene(what,lod):
    put('bike_sport',0,'bike');COUNT[:]=[0,0]
    if what.startswith('vent'):
        put('fuse_vent_head',lod,'vent');[put('fuse_vent_flank',lod,'vent',s=(x,1,1)) for x in (1,-1)];put('fuse_vent_tail',lod,'vent',(0,1.01,-.795));put('fuse_strut',lod,'vent',(0,.90,-.765),(1,.105,1));put('fuse_vent_fin',lod,'vent',(0,.94,-1.515));put('fuse_vent_orb',lod,'vent',(0,.584,1.352))
        [put('fuse_vent_vane',lod,'vent',(x*.03,.90,-1.475),(x,1,1)) for x in (1,-1)];sp=.3 if what.endswith('fold') else 1.;q=sp*sp*(3-2*sp);fold=np.array([[0,-1,0],[0,0,1],[-1,0,0]],float)
        for x in (1,-1):
            F=np.diag([x,1,1]);A0=slerp(fold,Ry(14)@Rz(6),q);A1=Ry(-172+178*q);A2=Ry(172-162*q)
            P0=(F@A0@F if x<0 else A0,np.array([x*.176,.66,-.78]));B1=F@A1@F if x<0 else A1;P1=(P0[0]@B1,P0[1]+P0[0]@np.array([x*.5,-.03*(1-sp),-.04]));B2=F@A2@F if x<0 else A2;P2=(P1[0]@B2,P1[1]+P1[0]@np.array([x*.48,-.03*(1-sp),-.05]))
            for i,P in enumerate((P0,P1,P2)): put('fuse_vent_wing%d'%i,lod,'vent',s=(x,1,1),par=P)
    elif what=='kiln':
        [put('fuse_kiln_'+n,lod,'kiln') for n in ('front0','front1','hump0','hump1','hump2','prow','arms')];[put('fuse_kiln_skirt',lod,'kiln',s=(x,1,1)) for x in (1,-1)]
    elif what=='coil':
        put('fuse_coil_tail',lod,'coil',(0,.915,-.665),(1,1,1),Rx(13.7));[put('fuse_coil_'+n,lod,'coil',s=(x,1,1)) for n in ('conduit','shock') for x in (1,-1)];put('fuse_coil_nose',lod,'coil');put('fuse_coil_orb',lod,'coil',(0,.71,1.175))
        top=lambda z:np.interp(-z,[.52,.86,1.075],[.83,.90,.98])
        for i in range(6): s=i/5.;z=-.68-.445*s;h=.18+.14*math.sin(math.pi*min(1,.15+.8*s));put('fuse_coil_spine',lod,'coil',(0,top(z)+.03,z),(h/.3,)*3,Rx(-8))
        [put('fuse_coil_fin',lod,'coil',(x*.162,.738,-.82),(x,1,1),Rz(-16*x)) for x in (1,-1)]
for job in a[2:]:
    q=job.split(':');what=q[0];view=q[1] if len(q)>1 else 'rear';lod=int(q[2]) if len(q)>2 else 0;MT={};COUNT=[0,0]
    bpy.ops.wm.read_factory_settings(use_empty=True)
    if what=='service':
        put('serv_bar',lod,'car',(-.75,.9,0));put('serv_lens',lod,'red',(-.75-.3,1.005,0));put('serv_lens',lod,'blue',(-.75+.3,1.005,0));put('serv_push',lod,'car',(.75,.9,.0));put('serv_taxi',lod,'car',(0,.35,.3))
    elif what=='cars':                                                                                        # the police cruiser and the cab with their real sizes, parts where LookService puts them
        for x,L,W,H,cab in ((1.3,4.95,1.90,1.45,0),(-1.3,4.70,1.84,1.46,1)):
            ky=(H-.2)/1.25;f=(W/1.86,ky,L/4.7);C['paint']=((.55,.38,.05) if cab else (.02,.02,.024),.22,.3,0);t='cab' if cab else 'cop';y0=.2-.2*ky;put('car_sedan',lod,t,(x,y0,0),f)
            for s in (1,-1): put('car_sedan_door',lod,t,(x,y0,0),(s*f[0],f[1],f[2]))
            if cab: put('serv_taxi',lod,t,(x,H+.02,-.07*L))
            else: put('serv_bar',lod,t,(x,H+.012,-.07*L));put('serv_lens',lod,'red',(x-.3,H+.12,-.07*L));put('serv_lens',lod,'blue',(x+.3,H+.12,-.07*L));put('serv_push',lod,t,(x,.6,L/2+.17),(W*.6/1.1,1,1))
    elif what=='air': put('air_body',lod,'car');put('air_rotor',lod,'car',(0,2.7,.2),(1,1,1),Ry(28));put('air_tail',lod,'car',(.15,2.05,-4.4))
    else: scene(what,lod)
    sc=bpy.context.scene;sc.render.engine='CYCLES';sc.cycles.device='CPU';sc.cycles.samples=26;sc.cycles.use_denoising=True;sc.cycles.max_bounces=4;sc.render.resolution_x=720;sc.render.resolution_y=460;sc.render.threads_mode='FIXED';sc.render.threads=4
    try: sc.view_settings.view_transform='AgX';sc.view_settings.look='AgX - Medium High Contrast'
    except Exception: pass
    w=bpy.data.worlds.new('w');sc.world=w;w.use_nodes=True;w.node_tree.nodes['Background'].inputs[0].default_value=(.42,.47,.55,1);w.node_tree.nodes['Background'].inputs[1].default_value=.75
    bpy.ops.mesh.primitive_plane_add(size=60);g=bpy.data.materials.new('g');g.use_nodes=True;g.node_tree.nodes['Principled BSDF'].inputs[0].default_value=(.20,.19,.18,1);g.node_tree.nodes['Principled BSDF'].inputs['Roughness'].default_value=.8;bpy.context.object.data.materials.append(g)
    az,el,d={'rear':(205,17,3.5),'front':(38,10,3.5),'side':(92,8,3.5),'top':(180,58,3.6),'back':(180,16,3.4)}[view];d=2.9 if what=='service' else 8.4 if what=='cars' else 11.5 if what=='air' else d;tgt=Vector((0,-1.1,1.75)) if what=='air' else Vector((0,-.1 if what!='service' else 0,.68));az,el=math.radians(az),math.radians(el)
    s=bpy.data.lights.new('s','SUN');s.energy=4.6;s.angle=.03;s.color=(1,.91,.78);o=bpy.data.objects.new('s',s);bpy.context.collection.objects.link(o);q=az+.85;o.rotation_euler=Vector((-math.sin(q)*.7,-math.cos(q)*.7,-.75)).to_track_quat('-Z','Y').to_euler()
    cam=bpy.data.cameras.new('c');cam.lens=46;c=bpy.data.objects.new('c',cam);bpy.context.collection.objects.link(c);c.location=tgt+Vector((math.sin(az)*math.cos(el)*d,math.cos(az)*math.cos(el)*d,math.sin(el)*d));c.rotation_euler=(tgt-c.location).to_track_quat('-Z','Y').to_euler();sc.camera=c
    os.makedirs(OUT,exist_ok=True);sc.render.filepath=os.path.join(OUT,what+'_'+view+('_far' if lod else '')+'.png');bpy.ops.render.render(write_still=True);print('SHOW',sc.render.filepath,'points',COUNT[0],'tris',COUNT[1],flush=True)
