"""Pictures of the four crystal gliders (and outlines of the seven skiffs), read back from the .bytes files the game reads,
with the parts the game adds in code drawn the same way: the two skate crystals, the horn grips, prow and tail crystals,
and a plain 1.8 m rider standing in for the player on the game's anchors (seat, grips, foot rests).
blender -b --factory-startup -t 4 -P gliders_show.py -- <parts folder> <picture folder> <job> ...
Jobs: sil:g:<glider>:<side|tq>  sil:c:<hull>:<side|tq>  day:<glider>  night:<glider>  far:<glider>:<level>"""
import sys,os
_here=os.path.dirname(os.path.abspath(__file__))
exec(open(os.path.join(_here,'hulls_show.py')).read().split('\nfor job in a[2:]:')[0],globals())
import kit_gliders as KG
from kit_metal import lerp
GP=dict(racer=(.42,.035,.03),hauler=(.07,.12,.19),courier=(.55,.36,.04),warden=(.15,.18,.22));GN=dict(racer=(.25,.75,1.),hauler=(1.,.42,.10),courier=(.2,.9,.8),warden=(.55,.8,1.))
def tube(P,R,col,par,me=0.,ro=.6,m=10,emit=0.):
    P=np.array(P,float);R=np.broadcast_to(np.asarray(R,float),(len(P),));T=np.gradient(P,axis=0);T/=np.linalg.norm(T,axis=1,keepdims=True);V=[];F=[]
    for p,t,r in zip(P,T,R):
        u=np.cross(t,[0,0,1.] if abs(t[2])<.9 else [1.,0,0]);u/=np.linalg.norm(u);v=np.cross(t,u);V+=[p+(u*math.cos(j*2*math.pi/m)+v*math.sin(j*2*math.pi/m))*r for j in range(m)]
    for i in range(len(P)-1): F+=[(i*m+j,i*m+(j+1)%m,(i+1)*m+(j+1)%m,(i+1)*m+j) for j in range(m)]
    F+=[tuple(range(m))[::-1],tuple(range((len(P)-1)*m,len(P)*m))];me_=bpy.data.meshes.new('t');me_.from_pydata([list(x) for x in V],[],F);me_.polygons.foreach_set('use_smooth',[True]*len(F))
    ma=bpy.data.materials.new('t');ma.use_nodes=True;t=ma.node_tree;B=t.nodes['Principled BSDF']
    if SIL: e=t.nodes.new('ShaderNodeEmission');e.inputs[0].default_value=(0,0,0,1);t.links.new(e.outputs[0],t.nodes['Material Output'].inputs[0])
    else: B.inputs['Base Color'].default_value=(*col,1);B.inputs['Metallic'].default_value=me;B.inputs['Roughness'].default_value=ro
    me_.materials.append(ma);ob=bpy.data.objects.new('t',me_);bpy.context.collection.objects.link(ob);ob.parent=par;return ob
def bars(s):
    a=math.radians(-22);ca,sa=math.cos(a),math.sin(a);return lambda x,y,z:np.array([x,s['bz']+y*sa+z*ca,s['by']-.06+y*ca-z*sa])
def rider(s,par):
    f=bars(s);grip=lambda sd:f(sd*(s['bh']-.05),.06,-s['bs']);pel=np.array([0,lerp(s['s0'],s['s1'],.45),s['sy']+.10]);best=None
    for th in np.linspace(0,1.2,60):
        d=np.array([0,math.sin(th),math.cos(th)]);sh=pel+.50*d;e=abs(np.linalg.norm(sh+[.19,0,0]-grip(1))-.57)
        if best is None or e<best[0]: best=(e,sh,d)
    _,sh,d=best;c=(.30,.23,.20);tube([pel-d*.08,pel+d*.2,sh],[.14,.15,.17],c,par);tube([sh+d*.05,sh+d*.12+[0,.02,.02],sh+d*.24+[0,.03,.03],sh+d*.34+[0,.035,.035]],[.06,.105,.105,.05],c,par);tube([pel+[-.10,0,-.03],pel+[.10,0,-.03]],.10,c,par)
    for sd in(1,-1):
        sho=sh+[sd*.19,0,0];g=grip(sd);el=(sho+g)/2+[sd*.04,0,-.07];tube([sho,el,g],[.05,.045,.04],c,par)
        hip=pel+[sd*.09,0,-.05];an=np.array([sd*s['px'],s['pz'],s['pgy']+.09]);dv=an-hip;L=min(np.linalg.norm(dv),.89);dn=dv/np.linalg.norm(dv);po=np.array([sd*.35,1.,.45]);po-=po.dot(dn)*dn;po/=np.linalg.norm(po)
        kn=hip+dn*L/2+po*math.sqrt(max(.45**2-(L/2)**2,0));tube([hip,kn],[.085,.065],c,par);tube([kn,an],[.062,.046],c,par);tube([an+[0,-.06,-.045],an+[0,.17,-.05]],.042,c,par)
    print('RIDER head top %.2f knee %s'%(sh[2]+d[2]*.34+.05,np.round(kn,2)))
def glider(g,lod=0,at=(0,0,0),yaw=0.,night=False,ride=False):
    s=KG.G[g];pr,lf,lr=KG.POD[g];neon=GN[g];par,n=place('glider_'+g,lod,GP[g],neon,at,yaw);on=1. if night else .06;lz=lerp(s['nb'],s['nt'],.62);f=bars(s);br=(.62,.44,.17)
    shard((0,s['zf']-lf*.55,s['py']),(0,s['zf']+lf*.55,s['py']),pr*.42,neon,4.,par);shard((0,s['zr']-lr*.55,s['py']+.02),(0,s['zr']+lr*.55,s['py']+.02),pr*.445,neon,4.,par)
    for sd in(1,-1):
        bh,bs=s['bh'],s['bs'];C=np.array([KG.horn(i/8,sd,bh,bs) for i in range(9)]);tube([f(*p) for p in C],np.linspace(.034,.020,9),br,par,1.,.3)
        tube([f(sd*(bh-.11),.06,-bs),f(sd*bh,.06,-bs)],.022,(.05,.04,.04),par)
    shard((0,s['nz']-.04,lz-.03),(0,s['nz']+.10,lz+.045),.034,(1.,.74,.36),14*on,par);shard((-.07,s['tz']-.012,s['ttp']-.07),(.07,s['tz']-.012,s['ttp']-.07),.03,(1.,.28,.08),6*on+1,par)
    if g=='warden':
        for sd,col in((1,(.3,.5,1.)),(-1,(1.,.75,.3))):
            for x,y,z in((sd*(s['hw']+.01),s['t1']+.18,.69),(sd*.06,s['tz']+.1,s['ttp']+.17)): shard((x,y,z-.055),(x,y,z+.055),.028,col,10*on+1,par)
    if night:
        sp=bpy.data.lights.new('b','SPOT');sp.energy=500;sp.spot_size=math.radians(30);sp.color=(1,.9,.7);o=bpy.data.objects.new('b',sp);bpy.context.collection.objects.link(o);o.parent=par;o.location=(0,s['nz']+.1,lz);o.rotation_euler=(math.radians(82),0,0)
    if ride: rider(s,par)
    return n
for job in a[2:]:
    q=job.split(':');kind=q[0];bpy.ops.wm.read_factory_settings(use_empty=True);SIL=kind=='sil';night=kind=='night';CHK=False;world(night,SIL);Z=(600,400)
    if kind=='sil' and q[1]=='g':
        glider(q[2])
        if q[3]=='side': shoot('sil_g_%s_side'%q[2],(40,0,.72),(0,0,.72),size=Z,ortho=3.2,samples=4)
        else: shoot('sil_g_%s_tq'%q[2],(2.5,3.2,1.3),(0,0,.68),lens=50,size=Z,samples=4)
    elif kind=='sil':
        hull(q[2])
        if q[3]=='side': shoot('sil_c_%s_side'%q[2],(60,0,1.0),(0,0,1.0),size=Z,ortho=6.4,samples=4)
        else: shoot('sil_c_%s_tq'%q[2],(4.6,7.4,1.8),(0,.1,.85),lens=42,size=Z,samples=4)
    elif kind in('day','night'):
        glider(q[1],night=night,ride=True);shoot('%s_%s'%(kind,q[1]),(2.5,3.1,1.35),(0,-.05,.80),lens=40,size=Z,samples=24)
    elif kind=='far':
        n=glider(q[1],int(q[2]));shoot('far%s_%s'%(q[2],q[1]),(2.5,3.1,1.35),(0,-.05,.80),lens=40,size=(300,200),samples=10);print('TRIS',q[1],q[2],n)
