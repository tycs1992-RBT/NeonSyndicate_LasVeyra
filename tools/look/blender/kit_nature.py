"""Rocks, rock pillars, mesas, crystals, grass, plants and trees.
usage: blender -b --factory-startup -P kit_nature.py -- <out folder> <preview folder or -> <part> [part ...]
Scanned shapes come from the free CC0 models listed in CREDITS_surfaces.txt (folder below); everything else is made here."""
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import bpy, bmesh, numpy as np, math
from kitlib import Kit,make,fbm,ridge,noise
SRC=os.environ.get('LOOK_MODELS','C:/games/LookLab/Downloads/models/')
_c={}
def load(model):
    """every mesh object of a scan: positions in metres, triangles, uv, material index, material names"""
    if model in _c: return _c[model]
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=SRC+'%s/%s.gltf'%(model,model)); out={}
    for o in bpy.data.objects:
        if o.type!='MESH': continue
        m=o.data; m.calc_loop_triangles(); nv=len(m.vertices); nt=len(m.loop_triangles)
        co=np.empty(nv*3,np.float32); m.vertices.foreach_get('co',co); mw=np.array(o.matrix_world); co=co.reshape(-1,3)@mw[:3,:3].T+mw[:3,3]
        t=np.empty(nt*3,np.int32); m.loop_triangles.foreach_get('vertices',t); l=np.empty(nt*3,np.int32); m.loop_triangles.foreach_get('loops',l); mi=np.empty(nt,np.int32); m.loop_triangles.foreach_get('material_index',mi)
        uv=np.zeros((nv,2),np.float32)
        if m.uv_layers: u=np.empty(len(m.loops)*2,np.float32); m.uv_layers[0].data.foreach_get('uv',u); uv[t]=u.reshape(-1,2)[l]
        out[o.name]=(co.astype(float),t.reshape(-1,3),uv.astype(float),mi,[s.material.name if s.material else '' for s in o.material_slots])
    _c[model]=out; return out
def cut(V,T,target,uv=None,weld=1e-4):
    """collapse a mesh to a triangle budget; without uv the seams are welded first"""
    me=bpy.data.meshes.new('c'); used,inv=np.unique(T,return_inverse=True); me.from_pydata(V[used].tolist(),[],inv.reshape(-1,3).tolist())
    if uv is not None: me.uv_layers.new(name='u'); me.uv_layers[0].data.foreach_set('uv',uv[used][inv.reshape(-1)].astype(np.float32).ravel())
    else: b=bmesh.new(); b.from_mesh(me); bmesh.ops.remove_doubles(b,verts=b.verts,dist=weld); b.to_mesh(me); b.free()
    o=bpy.data.objects.new('c',me); bpy.context.scene.collection.objects.link(o); bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active=o
    have=len(me.polygons)
    if have>target*1.05: d=o.modifiers.new('d','DECIMATE'); d.ratio=target/have; bpy.ops.object.modifier_apply(modifier='d')
    me=o.data; me.calc_loop_triangles(); nv,nt=len(me.vertices),len(me.loop_triangles); co=np.empty(nv*3); me.vertices.foreach_get('co',co); t=np.empty(nt*3,np.int32); me.loop_triangles.foreach_get('vertices',t); r=(co.reshape(-1,3),t.reshape(-1,3))
    if uv is not None:
        l=np.empty(nt*3,np.int32); me.loop_triangles.foreach_get('loops',l); u=np.empty(len(me.loops)*2,np.float32); me.uv_layers[0].data.foreach_get('uv',u); w=np.zeros((nv,2)); w[t]=u.reshape(-1,2)[l]; r=r+(w,)
    bpy.data.objects.remove(o); return r
def unit(V,lo=None,hi=None):
    lo=V.min(0) if lo is None else lo; hi=V.max(0) if hi is None else hi; return (V-[(lo[0]+hi[0])/2,(lo[1]+hi[1])/2,lo[2]])/(hi-lo)
def islands(nv,T):
    lab=np.arange(nv); e=np.concatenate([T[:,[0,1]],T[:,[1,2]]])
    for _ in range(500):
        a=np.minimum(lab[e[:,0]],lab[e[:,1]]); n=lab.copy(); np.minimum.at(n,e[:,0],a); np.minimum.at(n,e[:,1],a); n=n[n]
        if (n==lab).all(): break
        lab=n
    return lab

# ---------------------------------------------------------------- rocks
def scan_rock(model,name,budget=(2400,620,130),sink=.06):
    keep={}
    def fn(k):
        V,T,_,_,_=load(model)[name]; V,T=cut(V,T,budget[k.lod]); lo,hi=V.min(0),V.max(0); lo=lo.copy(); lo[2]+=(hi[2]-lo[2])*sink
        k.add(unit(V,lo,hi),T,.5,True,'rock')
    return fn
def front_depth(V,T,N=120):
    """how far back the surface lies behind every point of a front view (x, z); nan where the sky shows"""
    D=np.full((N,N),np.inf)
    for t in T:
        a,b,c=V[t]; x=(np.array([a[0],b[0],c[0]])+.5)*N-.5; z=np.array([a[2],b[2],c[2]])*N-.5
        i0,i1,j0,j1=max(0,math.ceil(x.min())),min(N-1,math.floor(x.max())),max(0,math.ceil(z.min())),min(N-1,math.floor(z.max()))
        if i1<i0 or j1<j0: continue
        d=(z[1]-z[2])*(x[0]-x[2])+(x[2]-x[1])*(z[0]-z[2])
        if abs(d)<1e-9: continue
        G,H=np.meshgrid(np.arange(i0,i1+1),np.arange(j0,j1+1),indexing='ij'); w0=((z[1]-z[2])*(G-x[2])+(x[2]-x[1])*(H-z[2]))/d; w1=((z[2]-z[0])*(G-x[2])+(x[0]-x[2])*(H-z[2]))/d; w2=1-w0-w1
        ok=(w0>=-1e-6)&(w1>=-1e-6)&(w2>=-1e-6); y=w0*a[1]+w1*b[1]+w2*c[1]; S=D[i0:i1+1,j0:j1+1]; S[ok]=np.minimum(S[ok],y[ok])
    return np.where(np.isfinite(D),D,np.nan)
def closed_face(model,name,budget,sink,seed):
    """A scanned rock face has a front only. A core of rock behind it closes its back, its sides, its top and the holes under its
    overhangs, so a wall can be walked round. The scan keeps the front three quarters of the depth."""
    keep={}
    def around(A,n,f): return f(np.stack([np.roll(np.pad(A,n,mode='edge'),(i,j),(0,1))[n:-n,n:-n] for i in range(-n,n+1) for j in range(-n,n+1)]),0)
    def fn(k):
        V,T,_,_,_=load(model)[name]; V,T=cut(V,T,budget[k.lod]); lo,hi=V.min(0),V.max(0); lo=lo.copy(); lo[2]+=(hi[2]-lo[2])*sink
        U=unit(V,lo,hi); U[:,1]=(U[:,1]+.5)*.76-.5; k.add(U,T,.5,True,'rock')
        if not keep:
            D=front_depth(U,T); N=len(D); seen=np.isfinite(D); high=np.array([(np.nonzero(c)[0].max()+1)/N if c.any() else 0. for c in seen])
            high=np.where(high<.1,.1,high); high=np.min([np.roll(np.pad(high,3,mode='edge'),i)[3:-3] for i in range(-3,4)],0); high=np.convolve(np.pad(high,3,mode='edge'),np.ones(7)/7,'valid')
            G=D.copy()
            while np.isnan(G).any(): G=np.where(np.isnan(G),around(G,1,lambda a,x:np.nanmean(np.where(np.isnan(a).all(0),np.nan,a),x)),G)
            keep.update(D=around(G,2,np.max)+.03,seen=around(seen,2,np.min).astype(bool),high=high,N=N)
        N,D=keep['N'],keep['D']; n,m=((46,20),(22,9),(10,4))[k.lod]; X=np.linspace(-.49,.49,n+1); H=np.interp((X+.5)*N-.5,np.arange(N),keep['high'])*.985; W=np.linspace(0,1,m+1)
        x=np.broadcast_to(X[:,None],(n+1,m+1)); z=H[:,None]*W[None]-.03*(W[None]==0); a=np.clip(((x+.5)*N-.5).round().astype(int),0,N-1); b=np.clip((z*N-.5).round().astype(int),0,N-1); front=D[a,b]; hid=keep['seen'][a,b]
        P=np.stack([x*2.4,0*x+seed,z*2.4],2).reshape(-1,3); rib=ridge(P*[1,1,.35],1.7,3,seed).reshape(x.shape); lump=fbm(P,1.3,3,seed+1).reshape(x.shape); ledge=np.round(z*6+.7*lump)/6
        back=.5-.15*np.clip(ledge,0,1)**1.4-.30*np.abs(2*x)**5-.10*np.clip(rib-.25,0,1)-.05*np.abs(lump); back=np.clip(np.maximum(back,front+.08),-.45,.5)
        S=(7,3,1)[k.lod]; w=np.linspace(0,1,S+2)[1:-1][:,None]
        def rough(Q,amt=.034): O=Q.reshape(-1,3)*[1,1,1.6]+seed*3.1; return np.clip(Q+amt*np.stack([1.5*fbm(O,4.1,3,7),fbm(O,4.1,3,29),.45*fbm(O,4.1,2,53)],1).reshape(Q.shape),[-.5,-.5,-.05],[.5,.5,.995])
        side=lambda i,sg: np.stack([0*w+X[i]-sg*.05*(1-(2*w-1)**2)*(1+0*z[i][None]),front[i][None]*(1-w)+back[i][None]*w,np.broadcast_to(z[i][None],(S,m+1))],2)
        R=rough(np.concatenate([np.stack([x,front,z],2),side(n,1),np.stack([x,back,z],2)[::-1],side(0,-1)[::-1]],0)); L=len(R); q=np.arange(L*(m+1)).reshape(L,m+1); F=[]
        for i in range(L):
            for j in range(m):
                t=(i+1)%L
                if i<n and hid[i,j] and hid[i+1,j] and hid[i,j+1] and hid[i+1,j+1]: continue
                F.append((q[i,j],q[t,j],q[t,j+1],q[i,j+1]))
        k.add(R.reshape(-1,3),F,.5,True,'rock')
        # the top: a worn back between the front edge and the back edge
        A,B=R[:n+1,m],R[n+1+S:2*n+2+S,m][::-1]; g=np.concatenate([[0],w[:,0],[1]]); ends=(R[n+1:n+1+S,m],R[2*n+2+S:,m][::-1]); E=A[:,None]*(1-g[None,:,None])+B[:,None]*g[None,:,None]
        E[:,1:-1]=rough(E[:,1:-1],.03); E[n,1:-1]=ends[0]; E[0,1:-1]=ends[1]; e=np.arange((S+2)*(n+1)).reshape(n+1,S+2)
        k.add(E.reshape(-1,3),[(e[i,j],e[i+1,j],e[i+1,j+1],e[i,j+1]) for i in range(n) for j in range(S+1)],.5,True,'rock')
    return fn
def dirs(a): return np.cos(a),np.sin(a)
def skin(k,na,z,rad,axis=None,top=True,slot='rock',rnd=.5,smooth=True):
    """a closed skin round an upright axis: rad(angle grid, height grid) -> radius x, radius y"""
    a=np.arange(na)*2*math.pi/na; A,Z=np.meshgrid(a,z); rx,ry,dz=rad(A,Z); ax=np.zeros((len(z),2)) if axis is None else np.stack(axis(z),1)
    V=np.stack([ax[:,:1]+rx*np.cos(A),ax[:,1:2]+ry*np.sin(A),Z+dz],2).reshape(-1,3); n=len(z)
    F=[(i*na+j,i*na+(j+1)%na,(i+1)*na+(j+1)%na,(i+1)*na+j) for i in range(n-1) for j in range(na)]
    if top:
        c=V[-na:].mean(0)+[0,0,.004]; V=np.concatenate([V,(V[-na:]*.55+c*.45)+[0,0,.004],[c]]); b=(n-1)*na; r=n*na; F+=[(b+j,b+(j+1)%na,r+(j+1)%na,r+j) for j in range(na)]; F+=[(r+j,r+(j+1)%na,r+na,r+na) for j in range(na)]
    k.add(V,F,rnd,smooth,slot)
def hoodoo(seed,cap=True):
    """a rain-carved pillar: soft waisted layers, hard ledges, gullies and a cap stone (unit: radius .5 at the foot, height 1)"""
    def fn(k):
        g=np.random.default_rng(seed); na,nh=[(64,96),(30,44),(12,15)][k.lod]; off=g.random(3)*40
        kz=[0,.05,.18,.38,.55,.71,.82]; kr=[.66,.56,.49+g.uniform(-.03,.03),.37+g.uniform(-.03,.04),.43+g.uniform(-.03,.04),.32+g.uniform(-.03,.03),.27]
        nl=g.integers(9,14); lz=np.sort(g.uniform(.08,.80,nl)); lh=g.uniform(-1,1,nl)
        def layer(z):   # every layer keeps its own hardness, with quick steps between them
            i=np.searchsorted(lz,z)-1; h=np.where(i>=0,lh[np.clip(i,0,nl-1)],0.); f=np.clip((z-np.where(i>=0,lz[np.clip(i,0,nl-1)],0))/.018,0,1); p=np.where(i>=1,lh[np.clip(i-1,0,nl-1)],0.); f=f*f*(3-2*f); return p+(h-p)*f
        def rad(A,Z):
            c,s=np.cos(A),np.sin(A); P=np.stack([c*1.1,s*1.1,Z*3.4],2).reshape(-1,3)+off; r=np.interp(Z,kz,kr); soft=np.clip(.5-layer(Z)*.5,0,1)
            r=r*(1+.16*fbm(P,1.1,3).reshape(Z.shape))+layer(Z)*.034
            r-=.085*np.clip(ridge(P*[1.5,1.5,.25],1.3,2,7).reshape(Z.shape)-.45,0,1)*(.35+.65*soft)
            r+=.020*fbm(P,5.,3,3).reshape(Z.shape)+.0065*np.sin(Z*150+3*fbm(P,1.2,2,9).reshape(Z.shape))*soft
            return r,r,.010*fbm(P,2.,2,11).reshape(Z.shape)
        ax=lambda z:(.05*np.sin(z*3+off[0]),.05*np.cos(z*2.6+off[1])-.05); skin(k,na,np.linspace(-.03,.83,nh),rad,ax)
        if cap:   # the harder stone that kept the pillar standing
            n2=[26,14,6][k.lod]; o2=off+9
            def rc(A,Z):
                t=(Z-.79)/.19; c,s=np.cos(A),np.sin(A); P=np.stack([c,s,Z*5],2).reshape(-1,3)+o2; r=.50*np.sqrt(np.clip(1-np.abs(t*2-1)**3.2,0.02,1))*(1+.20*fbm(P,1.2,3).reshape(Z.shape))+.018*fbm(P,5,3,2).reshape(Z.shape); return r,r*.92,.02*fbm(P,1.5,2,5).reshape(Z.shape)
            skin(k,[56,26,10][k.lod],np.linspace(.79,.98,n2),rc,lambda z:(z*0+.05*np.sin(.83*3+off[0]),z*0+.05*np.cos(.83*2.6+off[1])-.05),rnd=.62)
    return fn
def butte(seed):
    """a table mountain: a talus apron, a ledge, then a fluted wall with a broken rim (unit box)"""
    def fn(k):
        g=np.random.default_rng(seed); off=g.random(3)*40; na,nh=[(190,58),(84,26),(30,10)][k.lod]
        z=np.concatenate([np.linspace(-.03,.36,int(nh*.36),endpoint=False),np.linspace(.36,.985,nh-int(nh*.36))])
        kz=[-.03,.08,.22,.355,.37,.62,.635,.74,.76,.97,.985]; kr=[.555,.53,.50,.455,.447,.436,.421,.412,.398,.385,.372]
        def rad(A,Z):
            c,s=np.cos(A),np.sin(A); P=np.stack([c*2.2,s*2.2,Z*1.3],2).reshape(-1,3)+off; sh=Z.shape; cliff=np.clip((Z-.33)/.06,0,1)
            r=np.interp(Z,kz,kr)*(1+.055*fbm(P*[1,1,.3],.8,2).reshape(sh)); fl=ridge(P*[1,1,.10],2.3,3,4).reshape(sh); r-=.030*np.clip(fl-.35,0,1)*cliff
            gully=np.clip(ridge(P*[1,1,.2],1.1,2,8).reshape(sh)-.45,0,1); r-=.05*gully*(1-cliff)*np.clip((Z-.02)/.1,0,1); r-=.028*gully*cliff
            r+=.010*fbm(P,4.5,3,3).reshape(sh)+.0035*np.sin(Z*130+2*fbm(P,1,2,5).reshape(sh))*cliff
            return r,r,(.030*fbm(P*[1,1,0],1.6,2,6).reshape(sh))*np.clip((Z-.5)/.4,0,1)
        skin(k,na,z,rad)
    return fn
def rock_arch(seed):
    """a natural arch (unit box; drawn for a depth of about .22 of the span)"""
    def fn(k):
        g=np.random.default_rng(seed); off=g.random(3)*40; n,na=[(64,34),(30,16),(13,8)][k.lod]; t=np.linspace(0,1,n); an=math.pi*np.clip((t-.17)/.66,0,1)
        # centre line up one leg, over and down the other, in the unit box (x is .22 as deep as wide)
        x=np.where(t<.17,-.41,np.where(t>.83,.41,-.41*np.cos(an))); z=np.where(t<.17,-.05+t/.17*.53,np.where(t>.83,-.05+(1-t)/.17*.53,.48+.36*np.sin(an)))
        P0=np.stack([x,0*x,z],1); T=np.gradient(P0*[1,1,.65],axis=0); T/=np.linalg.norm(T,axis=1,keepdims=True); N=np.stack([-T[:,2],0*x,T[:,0]],1)
        w=np.interp(t,[0,.05,.17,.35,.5,.65,.83,.95,1],[.205,.165,.128,.112,.098,.112,.128,.165,.205])
        a=np.arange(na)*2*math.pi/na; A,I=np.meshgrid(a,np.arange(n)); c,s=np.cos(A),np.sin(A); D=N[I]*c[...,None]+np.array([0,1.,0])*s[...,None]
        Q=(P0[I]*[2.4,1,1.8]+D*[.5,.5,.5]).reshape(-1,3)+off; r=w[I]*(1+.20*fbm(Q,1.6,3).reshape(A.shape))-.028*np.clip(ridge(Q,2.4,2,5).reshape(A.shape)-.4,0,1)+.010*fbm(Q,6,3,3).reshape(A.shape)
        V=P0[I]+D*r[...,None]*np.array([1,4.3,1/.65]); V=V.reshape(-1,3); F=[(i*na+j,i*na+(j+1)%na,(i+1)*na+(j+1)%na,(i+1)*na+j) for i in range(n-1) for j in range(na)]
        k.add(V,F,.5,True,'rock',flip=True)
    return fn

# ---------------------------------------------------------------- crystals
def prism(k,p,d,r,h,g,rnd=None,steps=True,tip=None):
    """a six-sided quartz point with uneven faces, growth steps and an off-centre tip"""
    d=np.array(d,float);d/=np.linalg.norm(d); u=np.cross(d,[0,1,0] if abs(d[1])<.9 else [1,0,0]);u/=np.linalg.norm(u);w=np.cross(d,u); a=np.sort(np.arange(6)*math.pi/3+g.uniform(-.24,.24,6))+g.uniform(0,6); rr=r*g.uniform(.80,1.16,6)
    tl=(tip or g.uniform(1.5,2.5))*r; tl=min(tl,h*.45); b=h-tl; lv=[(0,1.0)]
    if steps and k.lod==0:
        for t in np.sort(g.uniform(.15,.92,g.integers(2,5))): lv+= [(t*b,lv[-1][1]*.995),(t*b+r*.02,lv[-1][1]*.995-g.uniform(.02,.055))]
    lv+=[(b,lv[-1][1]*.985)]; n=len(lv); uv=[]; V=[]
    top=p+d*h+(u*g.uniform(-.28,.28)+w*g.uniform(-.28,.28))*r
    # faces are separate so every one stays flat; the shoulder rises and falls from face to face
    sh=g.uniform(-.55,.35,6)*r
    pt=lambda i,j:np.array(p)+(u*math.cos(a[j%6])+w*math.sin(a[j%6]))*rr[j%6]*lv[i][1]+d*(lv[i][0]+(sh[j%6] if i==n-1 else 0))
    rnd=g.random() if rnd is None else rnd
    for j in range(6):
        V=[];F=[];U=[]
        for i in range(n): V+=[pt(i,j),pt(i,j+1)]; U+=[(j/6.,lv[i][0]/max(h,1e-3)),((j+1)/6.,lv[i][0]/max(h,1e-3))]
        F=[(i*2,i*2+1,i*2+3,i*2+2) for i in range(n-1)]; k.add(V,F,(rnd+j*.13)%1,False,'crystal',uv=U)
        k.add([pt(n-1,j),pt(n-1,j+1),top],[(0,1,2)],(rnd+j*.13+.07)%1,False,'crystal',uv=[(0,.8),(1,.8),(.5,1)])
def lump(k,c,s,g,n=None):
    """a small rough stone"""
    na,nh=[(18,9),(10,5),(6,3)][k.lod]; off=g.random(3)*50; th=np.linspace(-.35,math.pi/2-.05,nh); a=np.arange(na)*2*math.pi/na; A,H=np.meshgrid(a,th); D=np.stack([np.cos(A)*np.cos(H),np.sin(A)*np.cos(H),np.sin(H)],2); r=1+.30*fbm(D.reshape(-1,3)+off,1.3,3).reshape(A.shape)+.08*fbm(D.reshape(-1,3)+off,5,2,3).reshape(A.shape)
    V=(np.array(c)+D*r[...,None]*np.array(s)).reshape(-1,3); F=[(i*na+j,i*na+(j+1)%na,(i+1)*na+(j+1)%na,(i+1)*na+j) for i in range(nh-1) for j in range(na)]; V=np.concatenate([V,[V[-na:].mean(0)+[0,0,s[2]*.03]]]); F+=[((nh-1)*na+j,(nh-1)*na+(j+1)%na,nh*na,nh*na) for j in range(na)]; k.add(V,F,.3,True,'rock')
def axes(d):
    d=np.array(d,float);d/=np.linalg.norm(d);u=np.cross(d,[0,1,0] if abs(d[1])<.9 else [1,0,0]);u/=np.linalg.norm(u);return u,np.cross(d,u),d
def gem(k,p,d,r,h,g,sides=6,tip=(1.2,1.7),jag=.10,chips=3,turn=None,q=None,slot='crystal'):
    """a cut crystal: flat side planes, flat tip planes and a few broken corners taken off a block.
    The spare vertex channel tells how far along its own length a corner sits (.75 foot, 1 tip)."""
    u,w,d=axes(d); b=bmesh.new(); bmesh.ops.create_cube(b,size=1.)
    for v in b.verts: v.co=(v.co.x*r*3.4,v.co.y*r*3.4,(v.co.z+.5)*h*1.02)
    def off(n,dist):
        n=np.array(n,float);n/=np.linalg.norm(n); res=bmesh.ops.bisect_plane(b,geom=b.verts[:]+b.edges[:]+b.faces[:],plane_co=(n*dist).tolist(),plane_no=n.tolist(),clear_outer=True)
        ed=[e for e in res['geom_cut'] if isinstance(e,bmesh.types.BMEdge)]
        if len(ed)>2: bmesh.ops.contextual_create(b,geom=ed)
    t0=g.uniform(0,6.3) if turn is None else turn; an=[t0+(i+g.uniform(-.5,.5)*jag*1.6)*2*math.pi/sides for i in range(sides)]; rr=r*g.uniform(1-jag*1.5,1+jag*.5,sides); L=r*g.uniform(*tip); lean=g.uniform(-.25,.25,2)*r
    for a,q0 in zip(an,rr): off((math.cos(a),math.sin(a),.045),q0)
    for a,q0 in zip(an,rr):
        l=min(L*g.uniform(1-jag*2,1+jag*2),h*.5); n=np.array([l*math.cos(a),l*math.sin(a),q0]); n/=np.linalg.norm(n); off(n,float(n@np.array([lean[0],lean[1],h])))
    for i in range(chips if k.lod==0 else 0):
        a=g.uniform(0,6.3); n=np.array([math.cos(a),math.sin(a),g.uniform(-.1,1.5)]); n/=np.linalg.norm(n); far=max(float(n@np.array(v.co)) for v in b.verts); off(n,far-g.uniform(.05,.30)*r)
    base=g.random(); M=np.stack([u,w,d]); q=np.ones(3) if q is None else np.array(q)
    for f in b.faces:
        V=np.array([v.co for v in f.verts])
        if len(V)<3 or V[:,2].max()<h*.02: continue
        k.add((np.array(p)+V@M)*q,[(0,i,i+1) for i in range(1,len(V)-1)],(base+g.uniform(0,.35))%1,False,slot,free=.75+.25*np.clip(V[:,2]/h,0,1))
    b.free()
def needle(k,p,d,r,h,rnd,sides=5,q=None):
    """a slim point, cheap enough for hundreds"""
    u,w,d=axes(d); a=np.arange(sides)*2*math.pi/sides+rnd*6; C=np.cos(a)[:,None]*u+np.sin(a)[:,None]*w; p=np.array(p,float); q=np.ones(3) if q is None else np.array(q)
    A=p+C*r*.72; B=p+C*r+d*h*.74; T=p+d*h; V=[];F=[];W=[]
    for i in range(sides): j=(i+1)%sides; n=len(V); V+=[A[i],A[j],B[j],B[i],B[i],B[j],T]; F+=[(n,n+1,n+2),(n,n+2,n+3),(n+4,n+5,n+6)]; W+=[.75,.75,.935,.935,.935,.935,1.]
    k.add(np.array(V)*q,F,rnd,False,'crystal',free=np.array(W))
def base_rock(k,g,s,q=None,stones=7,seed=0):
    """the dark broken rock the crystals grow from"""
    na,nh=[(44,17),(20,9),(9,5)][k.lod]; o=g.random(3)*50; th=np.linspace(-.45,math.pi/2-.04,nh); a=np.arange(na)*2*math.pi/na; A,H=np.meshgrid(a,th); D=np.stack([np.cos(A)*np.cos(H),np.sin(A)*np.cos(H),np.sin(H)],2); X=D.reshape(-1,3)+o
    # flat broken faces: the nearest of a few dozen random planes in every direction, then a little roughness
    P=g.normal(0,1,(34,3)); P/=np.linalg.norm(P,axis=1,keepdims=True); far=g.uniform(.74,1.06,34); r=np.min(far[None]/np.maximum(D.reshape(-1,3)@P.T,.12),axis=1).reshape(A.shape)
    r=np.minimum(r,1.22)*(1+.10*fbm(X,1.25,3).reshape(A.shape)+.045*fbm(X,6.5,2,3).reshape(A.shape)+.03*fbm(X,15,2,4).reshape(A.shape)); s=np.array(s)*(1,1,1.28)
    if q is not None: s=s*(.72,.72,1.6)
    q=np.ones(3) if q is None else np.array(q); V=(D*r[...,None]*np.array(s)).reshape(-1,3); F=[(i*na+j,i*na+(j+1)%na,(i+1)*na+(j+1)%na,(i+1)*na+j) for i in range(nh-1) for j in range(na)]; V=np.concatenate([V,[V[-na:].mean(0)]]); F+=[((nh-1)*na+j,(nh-1)*na+(j+1)%na,nh*na,nh*na) for j in range(na)]; k.add(V*q,F,.3,k.lod>0,'rock')
    class S:
        lod=k.lod
        def add(z,V,*a,**w): k.add(np.asarray(V,float)*q,*a,**w)
    for i in range([stones,4,0][k.lod]): a=i*2.4+g.uniform(0,.6); z=g.uniform(.16,.34)*s[0]; lump(S(),(math.cos(a)*s[0]*.98,math.sin(a)*s[1]*.98,-.02*s[2]),(z,z*g.uniform(.7,1),z*.75),np.random.default_rng(seed*17+i))
def arcs(k,g,tips,rad,q=None):
    """lightning between the tips: three sets, the shader lets one at a time flash up"""
    if k.lod==2 or len(tips)<4: return
    q=np.ones(3) if q is None else np.array(q); T=np.array(tips)
    for i in range(12 if k.lod==0 else 6):
        a=T[g.integers(len(T))]; dist=np.linalg.norm((T-a)*[1,1,.7],axis=1); near=[j for j in np.argsort(dist)[2:9]]; b=T[near[g.integers(len(near))]]; n=9; t=np.linspace(0,1,n)[:,None]; P=a+(b-a)*t; l=np.linalg.norm(b-a); out=(a+b)*[.5,.5,0]; out/=np.linalg.norm(out)+1e-6
        P+=out*np.sin(t*math.pi)*l*.22+g.normal(0,.075*l,(n,3))*np.sin(t*math.pi)**.5; an=np.arange(3)*2.094; X,Y,_=axes(b-a+1e-6); w=rad*(1-.55*np.abs(t-.35)); V=(P[:,None]+w[:,None]*(np.cos(an)[None,:,None]*X+np.sin(an)[None,:,None]*Y)).reshape(-1,3)
        k.add(V*q,[(m*3+j,m*3+(j+1)%3,(m+1)*3+(j+1)%3,(m+1)*3+j) for m in range(n-1) for j in range(3)],g.random(),True,'crystal',occ=np.ones(len(V)),free=np.full(len(V),(.1,.3,.5)[i%3]))
def ember(seed,q=None,tall=1.,wide=1.):
    """jagged: splintered red points with broken tips around a molten heart"""
    def fn(k):
        g=np.random.default_rng(seed); H,W=tall,wide; it=[((0,0,-.02),(.03,.05,1),.155*W,1.0*H,9)]
        for i in range(5): a=i*1.257+g.uniform(-.3,.3); l=g.uniform(.22,.52)/H**.8; it.append(((math.cos(a)*.10*W,math.sin(a)*.10*W,-.03),(math.cos(a)*l,math.sin(a)*l,1),g.uniform(.085,.125)*W,g.uniform(.50,.80)*H,6))
        for i in range(15): a=i*2.4+g.uniform(-.3,.3); l=g.uniform(.4,1.1)/H**.6; R=(.13,.20,.26)[i%3]*W; it.append(((math.cos(a)*R,math.sin(a)*R,.06),(math.cos(a)*l,math.sin(a)*l,1),g.uniform(.035,.065)*W,g.uniform(.20,.40)*(1+(H-1)*.25),4))
        gs=[int(g.integers(1<<30)) for _ in it]
        for i,(p,d,r,h,c) in enumerate(it):
            if i>5 and (k.lod==2 or (k.lod==1 and i%2)): continue
            gem(k,p,d,r,h,np.random.default_rng(gs[i]),6 if k.lod<2 else 5,(.85,1.5),.22,c,None,q)
        for i in range([26,9,0][k.lod]): a=g.uniform(0,6.3); R=g.uniform(.10,.32)*W; l=g.uniform(.3,1.3); needle(k,(math.cos(a)*R,math.sin(a)*R,.10),(math.cos(a)*l,math.sin(a)*l,1),g.uniform(.008,.022)*W,g.uniform(.10,.34)*(1+(H-1)*.3),g.random(),3,q)
        base_rock(k,np.random.default_rng(seed+3),(.37*W,.37*W,.21*(1+(H-1)*.2)),q,seed=seed)
    return fn
def storm(seed,q=None,tall=1.,wide=1.):
    """branching: stems covered in slim young points, lightning between the tips"""
    def fn(k):
        g=np.random.default_rng(seed); H,W=tall,wide; keep=[1,3,9][k.lod]; fat=[1.,1.45,2.1][k.lod]; n=[0]; tips=[]
        def stem(p,d,l,r,whorls,reach,lo=.22):
            u,w,d=axes(d); p=np.array(p,float); needle(k,p,d,r*(1 if k.lod<2 else 1.4),l,g.random(),6 if k.lod==0 else 4,q); tips.append(p+d*l)
            for i in range(whorls):
                t=lo+(.95-lo)*i/max(1,whorls-1); a0=i*.9+g.uniform(0,.5); c=5 if l>.6*H else 4
                for j in range(c):
                    n[0]+=1; f=g.uniform(.72,1.2); a=a0+j*2*math.pi/c+g.uniform(-.2,.2)
                    if n[0]%keep: continue
                    e=g.uniform(.55,1.05); L=reach*(1.12-t*.72)*f; o=u*math.cos(a)+w*math.sin(a); needle(k,p+d*l*t,o+d*e,L*.145*fat**.6,L,g.random(),[5,4,3][k.lod],q)
        stem((0,0,-.02),(.02,.03,1),1.0*H,.060*W,[12,12,9][k.lod],.27*W,.24)
        for i in range(8):
            a=i*2.4+g.uniform(-.25,.25); l=g.uniform(.42,.95)/H**.7; h=g.uniform(.40,.72)*(1+(H-1)*.45); stem((math.cos(a)*.06*W,math.sin(a)*.06*W,.02),(math.cos(a)*l,math.sin(a)*l,1),h,.040*W,8,.19*W,.30)
        for i in range(5):   # spiky roses at the foot
            a=i*1.257+.5; c=np.array([math.cos(a)*.27*W,math.sin(a)*.27*W,.10])
            for j in range(18):
                n[0]+=1
                if n[0]%keep: continue
                v=g.normal(0,1,3); v+=np.array([math.cos(a),math.sin(a),.9]); needle(k,c,v,g.uniform(.014,.024)*W*fat**.6,g.uniform(.10,.20)*W,g.random(),[5,4,3][k.lod],q)
        arcs(k,np.random.default_rng(seed+9),tips,.0042*W,q)
        base_rock(k,np.random.default_rng(seed+3),(.35*W,.35*W,.18*(1+(H-1)*.2)),q,seed=seed)
    return fn
def void(seed,q=None,tall=1.,wide=1.):
    """heavy and blocky: broad dark blocks grown side by side, stones that float beside them"""
    def fn(k):
        g=np.random.default_rng(seed); H,W=tall,wide; turn=g.uniform(0,6.3); s=6 if k.lod<2 else 5; G=lambda i:np.random.default_rng(seed*101+i)
        gem(k,(0,0,-.03),(.02,-.03,1),.205*W,1.0*H,G(0),s,(.62,.95),.16,4,turn,q)
        for i in range(4): a=turn+i*1.571+g.uniform(-.2,.2); r=g.uniform(.095,.140)*W; gem(k,(math.cos(a)*(.215*W-r*.35),math.sin(a)*(.215*W-r*.35),-.03),(.02,-.03,1),r,g.uniform(.52,.88)*H,G(1+i),s,(.55,.9),.16,5,turn,q)
        for i in range(4): a=turn+.8+i*1.571+g.uniform(-.25,.25); l=g.uniform(.26,.50)/H**.8; gem(k,(math.cos(a)*.17*W,math.sin(a)*.17*W,-.02),(math.cos(a)*l,math.sin(a)*l,1),g.uniform(.095,.135)*W,g.uniform(.36,.60)*(1+(H-1)*.6),G(9+i),s,(.6,1.0),.18,5,None,q)
        for i in range([18,7,0][k.lod]): a=i*2.4; R=g.uniform(.22,.36)*W; l=g.uniform(.4,1.1); gem(k,(math.cos(a)*R,math.sin(a)*R,.06),(math.cos(a)*l,math.sin(a)*l,1),g.uniform(.026,.050)*W,g.uniform(.09,.19)*W,G(20+i),5,(.8,1.2),.15,1,None,q)
        class S:
            lod=min(2,k.lod+1); 
            def add(z,V,*a,**w): k.add(np.asarray(V,float)*(np.ones(3) if q is None else np.array(q)),*a,**w)
        for i in range([9,5,0][k.lod]): a=i*2.4+1; R=g.uniform(.42,.50)*W; z=g.uniform(.016,.052)*W; lump(S(),(math.cos(a)*R,math.sin(a)*R,g.uniform(.60,1.0)*H),(z,z*.8,z*.8),G(50+i)); lump(S(),(math.cos(a)*R,math.sin(a)*R,g.uniform(.60,1.0)*H),(z*.5,z*.4,z*.45),G(70+i))
        base_rock(k,np.random.default_rng(seed+3),(.40*W,.40*W,.22*(1+(H-1)*.2)),q,seed=seed)
    return fn
def glass(seed,q=None,tall=1.,wide=1.):
    """smooth and clear: long clean six-sided points"""
    def fn(k):
        g=np.random.default_rng(seed); H,W=tall,wide; s=6 if k.lod<2 else 5; G=lambda i:np.random.default_rng(seed*103+i)
        gem(k,(0,0,-.03),(.02,.02,1),.150*W,1.0*H,G(0),s,(1.35,1.75),.05,1,None,q)
        for i in range(3): a=i*2.09+g.uniform(-.3,.3); l=g.uniform(.16,.32)/H**.8; gem(k,(math.cos(a)*.15*W,math.sin(a)*.15*W,-.03),(math.cos(a)*l,math.sin(a)*l,1),g.uniform(.085,.120)*W,g.uniform(.54,.74)*H,G(1+i),s,(1.4,1.9),.05,1,None,q)
        for i in range([7,5,2][k.lod]): a=i*2.4+.6; l=g.uniform(.35,.8)/H**.6; gem(k,(math.cos(a)*.21*W,math.sin(a)*.21*W,.0),(math.cos(a)*l,math.sin(a)*l,1),g.uniform(.045,.070)*W,g.uniform(.22,.42)*(1+(H-1)*.3),G(9+i),s,(1.2,1.7),.06,1,None,q)
        for i in range([11,4,0][k.lod]): a=i*2.4; R=g.uniform(.22,.33)*W; gem(k,(math.cos(a)*R,math.sin(a)*R,.05),(math.cos(a)*.5,math.sin(a)*.5,1),g.uniform(.040,.062)*W,g.uniform(.12,.20)*W,G(20+i),6,(.6,.9),.08,1,None,q)
        base_rock(k,np.random.default_rng(seed+3),(.38*W,.38*W,.20*(1+(H-1)*.2)),q,seed=seed)
    return fn
SQ=(1,1,1/5.5)   # solos are laid out in metres of a 1 x 1 x 5.5 crystal, then squeezed to the unit box

# ---------------------------------------------------------------- grass
def blades(k,g,x,y,h,w,lean,lev,yaw=None,rnd=None,dark=.34,curve=1.,seed_head=0,slot='leaf',tone=None):
    """curved tapering blades, all at once. lev: heights along the blade where it is cut"""
    n=len(x); yaw=g.uniform(0,2*math.pi,n) if yaw is None else yaw; c,s=np.cos(yaw),np.sin(yaw); D=np.stack([c,s,0*c],1); S=np.stack([-s,c,0*c],1); m=len(lev); V=[];N=[];O=[];W=[];U=[]
    f=g.uniform(-.5,.5,n)
    for i,t in enumerate(lev):
        o=lean*h*t**(1+curve); z=h*(t-.22*np.minimum(1,lean)*t**2); ww=w*(1-t**2.2)*(.75+.5*min(1,t*4)) if i<m-1 else 0*w; P=np.stack([x,y,0*x],1)+D*o[:,None]+np.array([0,0,1.])*z[:,None]
        nn=np.array([0,0,1.])*.80+D*-.30+S*f[:,None]*.5; nn/=np.linalg.norm(nn,axis=1,keepdims=True)
        for e in((-1,1) if i<m-1 else (0,)): V.append(P+S*(ww*e*.5)[:,None]); N.append(nn+S*e*.25); O.append(np.full(n,dark+(1-dark)*min(1,t*1.15))); W.append(np.full(n,t**1.4)*h); U.append(np.stack([np.full(n,(e+1)/2),np.full(n,t)],1))
    V=np.stack(V,1).reshape(-1,3); q=2*m-1; b=np.arange(n)*q; F=[]
    for i in range(m-2): F.append(np.stack([b+i*2,b+i*2+1,b+i*2+3],1)); F.append(np.stack([b+i*2,b+i*2+3,b+i*2+2],1))
    F.append(np.stack([b+(m-2)*2,b+(m-2)*2+1,b+(m-1)*2],1)); N=np.stack(N,1).reshape(-1,3); N/=np.linalg.norm(N,axis=1,keepdims=True)
    k.add(V,np.concatenate(F),np.repeat(g.random(n) if rnd is None else rnd,q),True,slot,uv=np.stack(U,1).reshape(-1,2),nrm=N,occ=np.stack(O,1).reshape(-1),free=np.clip(np.stack(W,1).reshape(-1),0,1))
def lawn(seed,size=1.0,n=(300,110,34),h=(.05,.15),w=.0055,widen=(1,1.9,3.6),lean=(.2,.9),patch=.5):
    def fn(k):
        g=np.random.default_rng(seed); m=n[k.lod]; x,y=g.uniform(-size/2,size/2,(2,m)); q=np.stack([x*3,y*3,0*x+seed],1); q[:,:2]-=size*1.5*0
        hh=g.uniform(*h,m)*(1+patch*fbm(np.stack([x,y,0*x+seed*3.1],1),3.1,2)); lv=[(0,.35,.7,1),(0,.5,1),(0,1)][k.lod]
        blades(k,g,x,y,hh,np.full(m,w*widen[k.lod])*g.uniform(.7,1.3,m),g.uniform(*lean,m),lv)
        if k.lod==0:   # a few small round leaves between the blades
            for i in range(int(10*size*size)):
                a,b=g.uniform(-size/2,size/2,2); r=g.uniform(.008,.016); z=g.uniform(.02,.05); t=np.arange(3)*2.09+g.uniform(0,6)
                for e in t: c=np.array([a+math.cos(e)*r,b+math.sin(e)*r,z]); u=np.array([math.cos(e),math.sin(e),.25]); v=np.array([-math.sin(e),math.cos(e),0]); k.add([c-u*r,c+v*r*.8,c+u*r,c-v*r*.8],[(0,1,2,3)],g.random(),True,'leaf',uv=[(.5,.5)]*4,nrm=[(0,0,1)]*4,occ=[.6]*4,free=[.02]*4)
    return fn
def tuft(seed,n=(70,30,12),R=.12,h=(.35,.75),w=.006,widen=(1,1.7,2.8),lean=(.15,.95),heads=0,dry=False):
    """a bunch of long blades from one root, with seed heads"""
    def fn(k):
        g=np.random.default_rng(seed); m=n[k.lod]; a=g.uniform(0,2*math.pi,m); r=R*np.sqrt(g.random(m)); hh=g.uniform(*h,m); lv=[(0,.25,.5,.75,1),(0,.4,.75,1),(0,.55,1)][k.lod]
        blades(k,g,np.cos(a)*r,np.sin(a)*r,hh,np.full(m,w*widen[k.lod])*g.uniform(.7,1.3,m),g.uniform(*lean,m)*(.4+r/R*.8),lv,yaw=a+g.uniform(-.5,.5,m),dark=.28)
        for i in range(heads if k.lod==0 else heads//2 if k.lod==1 else heads//4):
            a0=g.uniform(0,6.3); l=g.uniform(.1,.4); H=h[1]*g.uniform(1.0,1.3); P=[np.array([math.cos(a0)*(R*.3+l*H*t*t),math.sin(a0)*(R*.3+l*H*t*t),H*t]) for t in((0,.4,.75,.9) if k.lod==0 else (0,.8))]
            blades(k,g,np.array([math.cos(a0)*R*.3]),np.array([math.sin(a0)*R*.3]),np.array([H]),np.array([w*.6*widen[k.lod]]),np.array([l]),(0,.4,.75,1) if k.lod==0 else (0,.6,1),yaw=np.array([a0]),dark=.3,rnd=np.array([.95]))
            e=P[-1]; m2=[14,6,2][k.lod]; t=np.linspace(0,1,m2); sx=e[0]+math.cos(a0)*t*.03; sy=e[1]+math.sin(a0)*t*.03
            Z=e[2]-.10*H*(1-t); V=[];F=[]
            for j in range(m2):
                b=g.uniform(0,6.3); u=np.array([math.cos(b)*.5,math.sin(b)*.5,.85])*.030*[1,1.5,3][k.lod]*(1.15-t[j]*.6); v=np.array([-math.sin(b),math.cos(b),0])*.0055*[1,2,4][k.lod]; c=np.array([sx[j],sy[j],Z[j]]); q=len(V); V+=[c-v,c+v,c+u+v*.6,c+u-v*.6]; F.append((q,q+1,q+2,q+3))
            k.add(V,F,.97,True,'leaf',uv=[(.5,.9)]*len(V),nrm=[(0,0,1)]*len(V),occ=[1]*len(V),free=[H]*len(V))
    return fn
def reeds(seed): return tuft(seed,(46,22,9),.35,(1.0,1.9),.016,(1,1.5,2.6),(.05,.5),heads=8)

# ---------------------------------------------------------------- scanned plants
def scan_plant(model,names,budget=(3000,900,220),grow=1.,puff=.55,copies=((0,0,0,1),),slot='leaf'):
    """a scanned plant (or a few of them side by side) thinned to a budget, leaves kept whole and grown a little to fill in"""
    def fn(k):
        g=np.random.default_rng(3); per=budget[k.lod]//len(copies)
        for ci,(cx,cy,yaw,sc) in enumerate(copies):
            V,T,uv,_,_=load(model)[names[ci%len(names)]]; V=V-[(V[:,0].min()+V[:,0].max())/2,(V[:,1].min()+V[:,1].max())/2,0]
            lab=islands(len(V),T); u,inv,cnt=np.unique(lab,return_inverse=True,return_counts=True); have=len(T); V=V.copy()
            if have>per*1.4 and len(u)>12:
                keep=max(.10 if k.lod<2 else .03,min(1,per*1.8/have)); zl=np.full(len(u),1e9); zh=-zl; np.minimum.at(zl,inv,V[:,2]); np.maximum.at(zh,inv,V[:,2]); big=(zh-zl)>.42*V[:,2].max(); live=big|(g.random(len(u))<keep)
                c=np.stack([np.bincount(inv,V[:,i]) for i in range(3)],1)/cnt[:,None]; f=np.where(big,1,min(2.3,keep**-.42)); V=c[inv]+(V-c[inv])*f[inv][:,None]; T=T[live[inv[T[:,0]]]]
            V,T,uv=cut(V,T,per,uv) if len(T)>per*1.1 else (V,T,uv)
            c,s=math.cos(yaw),math.sin(yaw); V=V@np.array([[c,s,0],[-s,c,0],[0,0,1]])*sc*grow+[cx,cy,0]; H=V[:,2].max(); R=np.hypot(V[:,0]-cx,V[:,1]-cy).max()+1e-3
            e=np.cross(V[T[:,1]]-V[T[:,0]],V[T[:,2]]-V[T[:,0]]); n=np.zeros_like(V)
            for i in range(3): np.add.at(n,T[:,i],e)
            n/=np.linalg.norm(n,axis=1,keepdims=True)+1e-9; n=np.where(n[:,2:]<0,-n,n); o=np.stack([(V[:,0]-cx)/R*.8,(V[:,1]-cy)/R*.8,.55+0*V[:,0]],1); n=n*(1-puff)+o*puff; n/=np.linalg.norm(n,axis=1,keepdims=True)+1e-9
            d=np.hypot(V[:,0]-cx,V[:,1]-cy)/R; occ=np.clip(.40+.45*V[:,2]/H+.30*d,0,1); lab=islands(len(V),T); rnd=((lab*2654435761)%1000)/1000.
            k.add(V,T,rnd,True,slot,uv=np.stack([uv[:,0],uv[:,1]],1),nrm=n,occ=occ,free=np.clip(V[:,2]*1.2,0,1))
    return fn

# ---------------------------------------------------------------- trees
# picture tiles of plants.jpg (kit_sprays.py): column, row of a 4 x 2 sheet
TILE={'jaca_a':(0,0),'jaca_b':(1,0),'broad_a':(2,0),'broad_b':(3,0),'beech':(0,1),'ivy':(1,1),'pine_a':(2,1),'pine_b':(3,1)}
def cards(k,C,D,UP,size,tiles,g,crown,rnd=None,wind=1.,bend=.18,fold=True,occ=None):
    """leafy branch pictures: C foot of each spray, D the way it grows, UP its leaf side. crown=(centre, half size) shapes the soft shading"""
    n=len(C); D=D/np.linalg.norm(D,axis=1,keepdims=True); S=np.cross(D,UP); S/=np.linalg.norm(S,axis=1,keepdims=True)+1e-9; U=np.cross(S,D); size=np.broadcast_to(size,(n,)); t=[TILE[x] for x in tiles]; pick=g.integers(len(t),size=n); tu=np.array(t)[pick]
    cc,ch=crown; V=[];N=[];O=[];W=[];T2=[]
    rows=(0,.5,1) if fold else (0,1)
    for r in rows:
        for e in(-.5,.5):
            p=C+D*(size*r)[:,None]+S*(size*e)[:,None]-U*(size*(bend*r*r+ (.10 if fold else 0)*abs(e)*2*0))[:,None]; V.append(p); q=(p-cc)/ch; q=q/np.maximum(np.linalg.norm(q,axis=1,keepdims=True),1e-6); nn=q*.72+U*.30+np.array([0,0,.28]); N.append(nn/np.linalg.norm(nn,axis=1,keepdims=True))
            l=np.linalg.norm((p-cc)/ch,axis=1); hgt=(p[:,2]-(cc[2]-ch[2]))/(2*ch[2]); O.append(np.clip(.22+.55*np.clip(l,0,1)**1.6+.32*hgt,0,1) if occ is None else occ); W.append(np.full(n,wind*(.35+.65*r))); T2.append(np.stack([(tu[:,0]+.01+.98*(e+.5))/4,1-(tu[:,1]+1-(.01+.98*r))/2],1))
    q=len(rows)*2; V=np.stack(V,1).reshape(-1,3); b=np.arange(n)*q; F=[]
    for i in range(len(rows)-1): F.append(np.stack([b+i*2,b+i*2+1,b+i*2+3],1)); F.append(np.stack([b+i*2,b+i*2+3,b+i*2+2],1))
    rr=g.random(n) if rnd is None else rnd; k.add(V,np.concatenate(F),np.repeat(rr,q),True,'leaf',uv=np.stack(T2,1).reshape(-1,2),nrm=np.stack(N,1).reshape(-1,3),occ=np.stack(O,1).reshape(-1),free=np.stack(W,1).reshape(-1))
_t={}
def trunk(V,T,budget):
    """the longest branches first, then cut to the budget (tiny twigs would eat it all)"""
    lab=islands(len(V),T); L=lab[T[:,0]]; u,inv,cnt=np.unique(L,return_inverse=True,return_counts=True); lo=np.full((len(u),3),1e9); hi=-lo
    for i in range(3): np.minimum.at(lo,inv,V[T[:,i]]); np.maximum.at(hi,inv,V[T[:,i]])
    o=np.argsort(-np.linalg.norm(hi-lo,axis=1)); keep=np.zeros(len(u),bool); c=np.cumsum(cnt[o]); keep[o[:max(1,int((c<budget*3.2).sum()))]]=True; return cut(V,T[keep[inv]],budget,weld=.004)
def scan_tree(model,name,leafmat,tiles,scale=1.,bark=(5200,1500,300,60),count=(2300,1000,300,80),size=(.95,1.35,2.3,4.2)):
    """the trunk and branches of a scanned tree cut to a budget, its leaves replaced by leafy sprays where the scan has leaves"""
    def fn(k):
        g=np.random.default_rng(11)
        if model not in _t:
            V,T,uv,mi,names=load(model)[name]; V=V*scale; V=V-[np.median(V[V[:,2]<.4*scale,0]),np.median(V[V[:,2]<.4*scale,1]),0]; lf=np.isin(mi,[i for i,q in enumerate(names) if leafmat in q]); L=T[lf]; lab=islands(len(V),L); used=np.unique(L); ll=lab[used]; u,inv,cnt=np.unique(ll,return_inverse=True,return_counts=True); c=np.stack([np.bincount(inv,V[used,i]) for i in range(3)],1)/cnt[:,None]; B=cut(V,T[~lf],24000); _t[model]=(c,B); print('leaves',len(c),'wood',len(B[1]),'height',V[:,2].max(),flush=True)
        c,(BV,BT)=_t[model]; V,T=trunk(BV,BT,bark[k.lod]); H=c[:,2].max(); lo,hi=np.percentile(c,1,0),np.percentile(c,99,0); cc=(lo+hi)/2; ch=(hi-lo)/2*1.12
        d=np.linalg.norm((V-cc)/ch,axis=1); occ=np.clip(.42+.35*np.clip(d,0,1),0,1); occ=np.where(V[:,2]<lo[2],np.clip(.62+.38*V[:,2]/max(lo[2],.1),0,1),occ); k.add(V,T,.5,True,'bark',occ=occ,free=np.clip((V[:,2]/H)**2*.10,0,1))
        # one spray per small cube of leaves, so the crown keeps the clumps and gaps of the real tree
        n=count[k.lod]; s=(np.prod(hi-lo)/n)**(1/3)
        for _ in range(18):
            q=np.floor((c-lo)/s).astype(int); key=q[:,0]*73856093^q[:,1]*19349663^q[:,2]*83492791; u,inv,cnt=np.unique(key,return_inverse=True,return_counts=True); m=(cnt>=max(1,np.median(cnt)*.25)).sum(); s*=(m/n)**(1/3) if m else .8
        ok=cnt>=max(1,np.median(cnt)*.25); p=np.stack([np.bincount(inv,c[:,i]) for i in range(3)],1)/cnt[:,None]; p=p[ok]+g.normal(0,s*.18,(ok.sum(),3)); out=(p-cc)/ch; o=out/np.maximum(np.linalg.norm(out,axis=1,keepdims=True),1e-6); D=o*[1,1,.55]+g.normal(0,.42,p.shape)+[0,0,-.05]; UP=np.array([0,0,1.])+o*.45+g.normal(0,.30,p.shape); z=size[k.lod]*scale**.0
        cards(k,p-D/np.linalg.norm(D,axis=1,keepdims=True)*z*.45,D,UP,z*g.uniform(.75,1.2,len(p)),tiles,g,(cc,ch),fold=k.lod<2,wind=.8)
    return fn
def limb(k,p,d,l,r,depth,g,out,bendy=.25,kids=(2,4),slot='bark',maxd=3,up=.15,segs=7,taper=.55):
    """one branch and its children; the ends go into out for leaves"""
    p=np.array(p,float);d=np.array(d,float)/np.linalg.norm(d); P=[p.copy()]; q=p.copy(); e=d.copy()
    for i in range(segs): e=e+g.normal(0,bendy,3)*.35+[0,0,up*.25]; e/=np.linalg.norm(e); q=q+e*l/segs; P.append(q.copy())
    P=np.array(P); t=np.linspace(0,1,len(P)); R=r*(1-t*taper); R[-1]=R[-1] if depth<maxd else r*.12
    if not(k.lod==1 and depth>=3) and not(k.lod>=2 and depth>=2):
        seg=[8,7,5,4][min(depth,3)] if k.lod==0 else 5 if k.lod==1 else 4
        V=k_tube(P,R,seg if k.lod<2 else 3); k.add(V[0],V[1],.5,True,slot,occ=None,free=np.clip(V[0][:,2]*.012,0,.3))
    if depth>=maxd: out.append((P[len(P)//2],P[-1],e)); return
    for i in range(int(g.integers(kids[0],kids[1]+1))):
        u=g.uniform(.35,1.0) if i else 1.0; j=u*(len(P)-1); a=int(min(len(P)-2,math.floor(j))); o=P[a]+(P[a+1]-P[a])*(j-a); s=g.normal(0,1,3); s-=d*(s@d); s/=np.linalg.norm(s); nd=e*(.75 if i else 1)+s*g.uniform(.45,.95)+[0,0,up]
        limb(k,o,nd,l*g.uniform(.55,.78),r*(1-u*taper)*g.uniform(.55,.8),depth+1,g,out,bendy,kids,slot,maxd,up,segs,taper)
def k_tube(P,R,seg):
    T=np.gradient(P,axis=0); T/=np.linalg.norm(T,axis=1,keepdims=True)+1e-9; up=np.array([0,1.,0]) if abs(T[0,1])<.9 else np.array([1.,0,0]); A=[]
    for t in T: up=up-t*(up@t); up/=np.linalg.norm(up)+1e-9; A.append(up.copy())
    A=np.array(A); B=np.cross(T,A); an=np.arange(seg)*2*math.pi/seg; n=len(P); V=(P[:,None]+R[:,None,None]*(np.cos(an)[None,:,None]*A[:,None]+np.sin(an)[None,:,None]*B[:,None])).reshape(-1,3)
    V=V+(V-np.repeat(P,seg,0))*(.22*fbm(V+7,3.1,2)[:,None]); return V,[(i*seg+j,i*seg+(j+1)%seg,(i+1)*seg+(j+1)%seg,(i+1)*seg+j) for i in range(n-1) for j in range(seg)]
def dead_tree(seed):
    """a storm-broken, sun-bleached tree (unit height 1, about .55 wide: placed with one even scale)"""
    def fn(k):
        g=np.random.default_rng(seed); out=[]; q=np.random.default_rng(seed+5)
        for i in range(6): a=i*1.05+q.uniform(0,.4); V=k_tube(np.array([[0,0,.09],[math.cos(a)*.05,math.sin(a)*.05,.03],[math.cos(a)*.13,math.sin(a)*.13,-.02]]),np.array([.030,.022,.008]),5 if k.lod<2 else 3); k.add(V[0],V[1],.5,True,'bark')
        limb(k,(0,0,-.02),(g.uniform(-.12,.12),g.uniform(-.12,.12),1),.52,.045,0,g,out,.45,(2,4),'bark',3,.06,8,.42)
    return fn
def pine(seed,h=11.,r=2.3,layers=21,bare=.10):
    """a spruce: whorls of sagging boughs, each a few needle sprays"""
    def fn(k):
        g=np.random.default_rng(seed); H=h; V=k_tube(np.array([[g.normal(0,.03)*t,g.normal(0,.03)*t,H*t-.2*(t==0)] for t in np.linspace(0,1,9 if k.lod<2 else 4)]),np.linspace(.024*H,.004*H,9 if k.lod<2 else 4),[9,6,4,3][k.lod]); k.add(V[0],V[1],.5,True,'bark',free=np.clip(V[0][:,2]*.01,0,.2))
        n=[layers,layers,int(layers*.62),int(layers*.36)][k.lod]; C=[];D=[];S=[]; 
        for i in range(n):
            t=bare+(1-bare)*(i+.5)/n; L=r*(1-t)**.80*g.uniform(.86,1.12)+.22; m=max(3,int([9,7,5,3][k.lod]*(1-t*.45))); a0=g.uniform(0,6.3)
            for j in range(m):
                a=a0+j*2*math.pi/m+g.uniform(-.25,.25); l=L*g.uniform(.78,1.1); dr=-.28+.55*t; d=np.array([math.cos(a),math.sin(a),dr]); p=np.array([0,0,H*t]); q=[1,1,1,1][k.lod]
                C.append(p+d*l*.05); D.append(d); S.append(l*1.05)
                if k.lod<2 and l>.8:
                    for e in(-1,1): d2=np.array([math.cos(a+e*.42),math.sin(a+e*.42),dr-.10]); C.append(p+d*l*.34); D.append(d2); S.append(l*.66)
        C,D,S=np.array(C),np.array(D),np.array(S); z=C[:,2]/H; cc=np.array([0,0,H*.5]);ch=np.array([r,r,H*.55]); up=np.array([0,0,1.])+D*[.3,.3,0]; cards(k,C,D,up,S*(1. if k.lod<2 else 1.25 if k.lod==2 else 1.5),['pine_a','pine_b'],g,(cc,ch),bend=.16,fold=k.lod<2,wind=.35)
        top=np.array([[0,0,H*.90]]*2); cards(k,top,np.array([[0,.02,1.],[.02,0,1.]]),np.array([[1.,0,0],[0,1.,0]]),np.full(2,H*.085),['pine_a'],g,(cc,ch),fold=False,wind=.4)
    return fn
def broad(seed,h=7.5,w=3.2,tiles=('broad_a','broad_b'),kids=(3,4),size=(.95,1.35,2.2,3.9),count=(1700,760,240,70),trunk=.36,r=.17,depth=3):
    """a street tree grown branch by branch: a clear stem, spreading limbs, sprays at the ends"""
    def fn(k):
        g=np.random.default_rng(seed); out=[]; real=k.lod; limb(k,(0,0,-.15),(g.uniform(-.06,.06),g.uniform(-.06,.06),1),h*trunk,r,0,g,out,.22,kids,'bark',depth,.20,6,.34)
        q=np.random.default_rng(seed+5)
        for i in range(6 if k.lod<2 else 0): a=i*1.05+q.uniform(0,.4); V=k_tube(np.array([[0,0,.42],[math.cos(a)*r*.9,math.sin(a)*r*.9,.13],[math.cos(a)*r*2.2,math.sin(a)*r*2.2,-.05]]),np.array([r*.8,r*.5,r*.2]),5); k.add(V[0],V[1],.5,True,'bark',free=np.zeros(len(V[0])))
        E=np.array([o[1] for o in out]); M=np.array([o[0] for o in out]); s=h/max(E[:,2].max(),.1); G=np.random.default_rng(seed+9); n=count[k.lod]; i=G.integers(len(E),size=n); f=G.random(n)[:,None]; base=M[i]*(1-f)+E[i]*f
        lo,hi=E.min(0)-.5,E.max(0)+.5; cc=(lo+hi)/2; ch=(hi-lo)/2; o=(base-cc)/ch; o/=np.maximum(np.linalg.norm(o,axis=1,keepdims=True),1e-6); D=o*[1,1,.5]+G.normal(0,.6,(n,3)); D/=np.linalg.norm(D,axis=1,keepdims=True); UP=np.array([0,0,1.])+o*.4+G.normal(0,.35,(n,3)); z=size[k.lod]*G.uniform(.7,1.2,n); cards(k,base-D*z[:,None]*.15+G.normal(0,.22,(n,3)),D,UP,z,list(tiles),G,(cc,ch),fold=k.lod<2,wind=.8)
    return fn
def bush(seed,h=1.3,w=1.0,tiles=('beech','broad_b'),count=(210,90,30),size=(.42,.62,1.05)):
    """a rounded shrub: a few stems and leafy sprays over a lumpy dome"""
    def fn(k):
        g=np.random.default_rng(seed); n=count[k.lod]; a=g.uniform(0,2*math.pi,n); e=np.arcsin(g.uniform(-.05,1,n)); R=np.stack([np.cos(a)*np.cos(e),np.sin(a)*np.cos(e),np.sin(e)],1); lump=1+.28*fbm(R+seed,1.7,2); dep=g.uniform(.45,1,n)**.6
        P=R*np.array([w*.5,w*.5,h*.80])*(lump*dep)[:,None]+[0,0,h*.10]; D=R*[1,1,.8]+g.normal(0,.35,(n,3))+[0,0,.25]; UP=np.array([0,0,1.])+R*.6+g.normal(0,.25,(n,3)); cc=np.array([0,0,h*.35]); ch=np.array([w*.62,w*.62,h*.72]); z=size[k.lod]*g.uniform(.75,1.2,n)*max(h,w)/1.3; D/=np.linalg.norm(D,axis=1,keepdims=True)
        cards(k,P-D*z[:,None]*.5,D,UP,z,list(tiles),g,(cc,ch),fold=k.lod==0,wind=.6)
        for i in range([7,3,0][k.lod]): b=i*.95; V=k_tube(np.array([[math.cos(b)*.03,math.sin(b)*.03,-.03],[math.cos(b)*w*.14,math.sin(b)*w*.14,h*.3],[math.cos(b)*w*.30,math.sin(b)*w*.30,h*.62]]),np.array([.022,.014,.006]),4); k.add(V[0],V[1],.5,True,'bark')
    return fn
def ivy(seed,w=1.7,h=2.4,hang=False,count=(150,60,22),size=(.46,.66,1.05)):
    """ivy: a climbing patch on a wall face (y=0, growing towards -y), or trails hanging from a ledge at z=0"""
    def fn(k):
        g=np.random.default_rng(seed); n=count[k.lod]; ns=[9,5,0][k.lod]; paths=[]
        for i in range(11):
            x=g.uniform(-w*.34,w*.34); L=h*g.uniform(.45,1.)*(1-abs(x/w)*.9); p=[np.array([x*(1 if hang else .35),-.03,0.])]; d=g.normal(0,.16)
            for j in range(8): d+=g.normal(0,.12); q=p[-1]+np.array([d*(L/8)+(0 if hang else (x-x*.35)/8),(-.02 if j<1 and hang else 0),(-1 if hang else 1)*L/8]); p.append(q)
            paths.append(np.array(p))
        for i in range(ns): V=k_tube(paths[i],np.linspace(.013,.004,9),4); k.add(V[0],V[1],.5,True,'bark',free=np.full(len(V[0]),.05 if not hang else .1))
        i=g.integers(11,size=n); t=g.random(n)**.8*7.99; j=t.astype(int); f=(t-j)[:,None]; A=np.array(paths); P=A[i,j]*(1-f)+A[i,np.minimum(j+1,8)]*f; P[:,2]=np.clip(P[:,2],-h,h*.92); P=P+np.stack([g.normal(0,.10,n),-np.abs(g.normal(.05,.05,n)),g.normal(0,.05,n)],1); D=np.stack([g.normal(0,.45,n),g.uniform(-.28,.02,n),-np.ones(n)],1); D/=np.linalg.norm(D,axis=1,keepdims=True); UP=np.stack([g.normal(0,.3,n),-np.ones(n),np.full(n,.35)],1); z=size[k.lod]*g.uniform(.7,1.2,n)
        cc=np.array([0,1.2,-h*.5 if hang else h*.5]); ch=np.array([w,1.6,h*.8]); occ=np.clip(.55+.45*g.random(n),0,1); cards(k,P-D*z[:,None]*.3,D,UP,z,['ivy'],g,(cc,ch),bend=.10,fold=k.lod==0,wind=.35 if hang else .12,occ=occ)
    return fn
def palm(seed,h=9.,fr=(20,16,11,8)):
    """a tall palm: ringed trunk with old boots, arching fronds of separate leaflets"""
    def fn(k):
        g=np.random.default_rng(seed); n=[26,12,6,4][k.lod]; t=np.linspace(0,1,n); b=g.uniform(.4,1.1); P=np.stack([b*t**2,0*t,h*t-.2*(t==0)],1); R=.19*(1-.42*t)*(1+(.05*np.cos(t*n*math.pi) if k.lod==0 else 0))+.07*np.exp(-t*14); V=k_tube(P,R,[12,8,5,4][k.lod]); k.add(V[0],V[1],.5,True,'bark',free=np.clip(V[0][:,2]*.012,0,.2)); top=P[-1]; m=fr[k.lod]
        VV=[];FF=[];NN=[];OO=[];WW=[];RR=[];UU=[]
        for i in range(m):
            a=i*2.39996; el=1.15-1.5*(i/m)**.9; L=g.uniform(2.6,3.4); nl=[34,14,5,2][k.lod]; d=np.array([math.cos(a),math.sin(a),0]); s=np.array([-d[1],d[0],0]); C=[];p=top.copy();e=el
            for j in range(nl+1): C.append(p.copy()); p=p+(d*math.cos(e)+np.array([0,0,1.])*math.sin(e))*L/nl; e-=2.0/nl*(1.0+.4*g.random()*0)
            C=np.array(C); rr=g.random()
            if k.lod<2: q=k_tube(C[::2 if k.lod==0 else 4],np.linspace(.028,.006,len(C[::2 if k.lod==0 else 4])),4); k.add(q[0],q[1],.8,True,'leaf',uv=np.full((len(q[0]),2),.5),free=np.linspace(.1,.9,len(q[0])))
            for j in range(1,nl+1 if k.lod<3 else nl+1):
                u=j/nl; ll=(.62*math.sin(math.pi*min(1,u*.86+.12))**.7)*(1 if k.lod<2 else 1.05); tt=C[j]-C[j-1]; tt/=np.linalg.norm(tt); upv=np.cross(tt,s)*-1; upv=upv if upv[2]>0 else -upv; wd=[.045,.10,.34,1.1][k.lod]
                for sd in(-1,1):
                    o=s*sd*.86+tt*.55+np.array([0,0,-.30-.25*u]); o/=np.linalg.norm(o); q=len(VV); mid=C[j]+o*ll*.55; tip=C[j]+o*ll+np.array([0,0,-ll*.22]); VV+=[C[j]-tt*wd*.5,C[j]+tt*wd*.5,mid+tt*wd*.45,mid-tt*wd*.45,tip]; FF+=[(q,q+1,q+2),(q,q+2,q+3),(q+3,q+2,q+4)]
                    nn=upv*.8+np.array([0,0,.3])+s*sd*.25; nn/=np.linalg.norm(nn); NN+=[nn]*5; OO+=[.45+.3*u,.45+.3*u,.75+.2*u,.75+.2*u,1.]; WW+=[.3+.5*u]*2+[.5+.5*u]*2+[1.]; RR+=[rr]*5; UU+=[(.5,.2),(.5,.2),(.5,.6),(.5,.6),(.5,1.)]
        k.add(VV,FF,np.array(RR),True,'leaf',uv=UU,nrm=NN,occ=OO,free=np.clip(WW,0,1))
        if k.lod<2:   # a skirt of dead fronds under the crown
            for i in range(10 if k.lod==0 else 5):
                a=i*2.4; d=np.array([math.cos(a),math.sin(a),0]); s=np.array([-d[1],d[0],0]); z=top-[0,0,.15+.05*i]; q=[z+d*.12-s*.05,z+d*.12+s*.05,z+d*.42-[0,0,.75]+s*.12,z+d*.42-[0,0,.75]-s*.12]; k.add(q,[(0,1,2,3)],.1,False,'bark')
    return fn
def pebbles(seed):
    def fn(k):
        g=np.random.default_rng(seed)
        for i in range([16,9,4][k.lod]): a=g.uniform(0,6.3); R=.5*g.random()**.6; s=g.uniform(.03,.11)*(1.25 if k.lod else 1); lump(k,(math.cos(a)*R,math.sin(a)*R,0),(s,s*g.uniform(.6,1),s*g.uniform(.45,.75)),np.random.default_rng(seed*50+i))
    return fn

P={}
for i,(m,n) in enumerate((('namaqualand_boulder_05','namaqualand_boulder_05'),('rock_moss_set_02','rock_moss_set_02_rock07'),('rock_moss_set_02','rock_moss_set_02_rock08'),('rock_moss_set_02','rock_moss_set_02_rock10'),('rock_moss_set_02','rock_moss_set_02_rock12'),('rock_moss_set_01','rock_moss_set_01_rock02'),('rock_moss_set_01','rock_moss_set_01_rock05'),('rock_moss_set_01','rock_moss_set_01_rock06'))): P['rock_%d'%(i+1)]=(scan_rock(m,n,sink=(.14,.06,.05,.13,.06,.20,.20,.20)[i]),dict(ao=.45))
P['outcrop_1']=(scan_rock('coast_rocks_05','coast_rocks_05',(8000,2000,420),.10),dict(ao=.35)); P['cliff_1']=(closed_face('rock_face_01','rock_face_01',(6000,1600,340),.02,3),dict(ao=.35)); P['cliff_2']=(closed_face('rock_face_02','rock_face_02',(6000,1600,340),.04,8),dict(ao=.35))
for i in range(3): P['hoodoo_%d'%(i+1)]=(hoodoo(21+i*7,cap=i<2),dict(ao=.35)); P['cluster_%d'%(i+1)]=(void(5+i*3),dict(ao=.30)); P['solo_%d'%(i+1)]=(void(41+i,SQ,5.5,2.2),dict(ao=.60)); P['grass_%d'%(i+1)]=(lawn(60+i),dict()); P['meadow_%d'%(i+1)]=(lawn(70+i,1.,(170,70,24),(.16,.46),.0062,(1,1.8,3.2),(.25,1.0),.7),dict())
for i in range(2):   # the other three families: storm 4 and 5, glass 6 and 7, ember 8 and 9
    for n,(f,w) in enumerate(((storm,2.0),(glass,2.6),(ember,2.4))): P['cluster_%d'%(4+n*2+i)]=(f(31+n*10+i*3),dict(ao=.30)); P['solo_%d'%(4+n*2+i)]=(f(61+n*10+i*3,SQ,5.5,w),dict(ao=.60))
for i in range(2): P['butte_%d'%(i+1)]=(butte(80+i),dict(ao=.22)); P['rockarch_%d'%(i+1)]=(rock_arch(90+i),dict(ao=.22)); P['dead_%d'%(i+1)]=(dead_tree(100+i*3),dict(ao=.15)); P['pine_%d'%(i+1)]=(pine(110+i,(11.,14.)[i],(2.3,2.5)[i],(21,27)[i]),dict(lods=4)); P['tuft_%d'%(i+1)]=(tuft(120+i,heads=(0,9)[i]),dict()); P['palm_%d'%(i+1)]=(palm(130+i,(8.5,10.5)[i]),dict(lods=4)); P['bush_%d'%(i+1)]=(bush(140+i,(1.3,.9)[i],(1.2,1.4)[i],(('beech',),('broad_b','beech'))[i]),dict()); P['ivywall_%d'%(i+1)]=(ivy(150+i),dict()); P['ivyhang_%d'%(i+1)]=(ivy(160+i,1.6,(1.2,2.0)[i],True),dict()); P['pebbles_%d'%(i+1)]=(pebbles(170+i),dict(ao=.15))
P['grassfar']=(lawn(65,3.,(330,150,70),(.09,.22),.024,(1,1.5,2.2)),dict()); P['reeds_1']=(reeds(125),dict()); P['tree_1']=(broad(200),dict(lods=4)); P['tree_2']=(broad(207,6.2,2.6,('beech','broad_a'),(3,4),(.85,1.2,2.,3.5)),dict(lods=4)); P['tree_3']=(broad(214,9.,4.,('broad_a','beech'),(3,5),(1.1,1.5,2.5,4.4),(2100,900,280,80),.32,.22),dict(lods=4))
P['jacaranda']=(scan_tree('jacaranda_tree','jacaranda_tree_LOD0','leaves',['jaca_a','jaca_b'],.62,count=(2600,1100,330,90),size=(1.25,1.8,3.1,5.4)),dict(lods=4)); P['island']=(scan_tree('island_tree_02','island_tree_02_LOD0','leaves',['broad_a','broad_b'],2.1,count=(1500,700,220,70),size=(.95,1.35,2.3,3.9)),dict(lods=4))
P['fern_1']=(scan_plant('fern_02',['fern_02_b'],(2384,700,180),1.3,.35),dict()); P['fern_2']=(scan_plant('fern_02',['fern_02_c'],(2248,700,180),1.3,.35),dict()); P['weed_1']=(scan_plant('weed_plant_02',['weed_plant_02_a_LOD0','weed_plant_02_b_LOD0','weed_plant_02_d_LOD0'],(3600,900,200),1.6,.4,((0,0,0,1),(.22,.13,2,1),(-.18,.2,4,1.1))),dict()); P['celandine_1']=(scan_plant('celandine_01',['celandine_01_c_LOD0','celandine_01_d_LOD0','celandine_01_a_LOD0'],(4200,1100,240),1.4,.4,((0,0,0,1),(.2,.1,1,1),(-.16,.17,3,1))),dict())
P['nettle_1']=(scan_plant('nettle_plant',['nettle_plant_tall_a_LOD0','nettle_plant_tall_b_LOD0','nettle_plant_medium_a_LOD0'],(6600,1700,330),3.2,.4,((0,0,0,1),(.05,.03,1,1),(-.04,.05,3,1.1),(.02,-.05,4,.9),(-.05,-.03,5,1))),dict()); P['periwinkle_1']=(scan_plant('periwinkle_plant',['periwinkle_plant_01_LOD0','periwinkle_plant_02_LOD0','periwinkle_plant_03_LOD0'],(7200,2000,420),1.45,.45,((0,0,0,1),(.17,.08,1,1),(-.13,.15,3,1.1),(.05,-.16,4.2,1.),(-.17,-.08,5.3,.9))),dict())
P['shrub_1']=(scan_plant('shrub_04',['shrub_04'],(5200,1500,320),2.2,.45,((0,0,0,1),(.16,.10,2.1,.9),(-.10,.14,4.0,1.0))),dict()); P['shrub_2']=(scan_plant('shrub_03',['shrub_03_a','shrub_03_b','shrub_03_c','shrub_03_d'],(6000,1700,360),1.9,.45,((0,0,0,1),(.12,.06,1.4,1),(-.09,.11,3.0,1.1),(.03,-.12,4.4,1))),dict())
if __name__=='__main__':
    a=sys.argv[sys.argv.index('--')+1:]; out,pv=a[0],a[1]
    for n in a[2:]:
        try:
            fn,kw=P[n]; make(n,fn,out,seed=abs(hash(n))%9999 if False else sum(map(ord,n)),preview=None if pv=='-' else pv,**kw)
        except Exception as e:
            import traceback; traceback.print_exc(); print('Error in',n,e,flush=True)
