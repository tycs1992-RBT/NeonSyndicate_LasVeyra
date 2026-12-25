"""Look Revamp kit builder (runs inside Blender, numpy only). Parts are laid stone by stone: every block is chipped and
slightly out of true, then occlusion, edge wear and a random number per stone are baked into the vertex colours.
Axes while modelling: X along, Y depth (front = -Y), Z up. The .bytes file is written in Unity axes (x, z up, y forward)."""
import bpy, numpy as np, math, struct, os
from mathutils.bvhtree import BVHTree
from mathutils import Vector

def _hash(i,j,k,s):
    n=(i*374761393+j*668265263+k*2147483647+s*974711)&0xffffffff
    n=((n^(n>>13))*1274126177)&0xffffffff
    return ((n^(n>>16))&0xffff)/65535.0
def noise(p,f,s=0):
    q=np.asarray(p,float)*f; i=np.floor(q).astype(np.int64); t=q-i; t=t*t*(3-2*t); r=0
    for a in(0,1):
        for b in(0,1):
            for c in(0,1):
                w=(t[:,0] if a else 1-t[:,0])*(t[:,1] if b else 1-t[:,1])*(t[:,2] if c else 1-t[:,2])
                r=r+w*_hash(i[:,0]+a,i[:,1]+b,i[:,2]+c,s)
    return r*2-1
def fbm(p,f,o=3,s=0):
    r=0;a=1;t=0
    for n in range(o): r=r+a*noise(p,f*2**n,s+n*17); t+=a; a*=.5
    return r/t
def ridge(p,f,o=4,s=0):
    r=0;a=1;t=0
    for n in range(o): r=r+a*(1-np.abs(noise(p,f*2**n,s+n*31))*2); t+=a; a*=.5
    return r/t

def _axis(lo,hi,r,cell):
    n=max(1,int(round((hi-lo-2*r)/cell))); return np.concatenate([[lo],np.linspace(lo+r,hi-r,n+1),[hi]])

class Kit:
    """One level of detail of one part. Slots: stone, slate, wood, iron, crystal, glow, leaf, rock."""
    def __init__(s,seed,lod):
        s.rng=np.random.default_rng(seed); s.lod=lod; s.V=[];s.T=[];s.C=[];s.sm=[];s.sl=[];s.pc=[];s.n=0; s.slot='stone'; s.slots=[]
        s.uv=[];s.nm=[];s.oc=[];s.fr=[]
    def add(s,V,F,rnd=None,smooth=True,slot=None,flip=False,uv=None,nrm=None,occ=None,free=None):
        """nrm, occ, free: ready-made normals, shade and wind weight per vertex (leaves and grass); otherwise they are baked"""
        V=np.asarray(V,float); F=np.asarray(F,int)
        if len(F)==0: return
        if F.shape[1]==4: F=np.concatenate([F[:,[0,1,2]],F[:,[0,2,3]]])
        if flip: F=F[:,::-1]
        slot=slot or s.slot
        if slot not in s.slots: s.slots.append(slot)
        s.V.append(V); s.T.append(F+s.n); s.C.append(np.full(len(V),s.rng.random()) if rnd is None else np.broadcast_to(np.asarray(rnd,float),(len(V),)))
        s.sm.append(np.full(len(F),smooth)); s.sl.append(np.full(len(F),s.slots.index(slot))); s.pc.append(np.full(len(F),len(s.pc))); s.n+=len(V)
        s.uv.append(np.zeros((len(V),2)) if uv is None else np.asarray(uv,float))
        s.nm.append(np.full((len(V),3),np.nan) if nrm is None else np.asarray(nrm,float)); s.oc.append(np.full(len(V),np.nan) if occ is None else np.asarray(occ,float)); s.fr.append(np.ones(len(V)) if free is None else np.asarray(free,float))
    # ---- stones
    def block(s,lo,hi,cell=.32,r=.03,faces='xXyYzZ',amt=.012,chip=.5,jit=.006,rot=.004,warp=None,slot=None,flip=False,keep=2):
        """keep: the coarsest level of detail that still has this stone"""
        if s.lod>keep: return
        lo=np.array(lo,float);hi=np.array(hi,float)
        if min(hi-lo)<=.015: return
        if s.lod>0:
            c=[(lo[0] if a==0 else hi[0],lo[1] if b==0 else hi[1],lo[2] if d==0 else hi[2]) for a in(0,1) for b in(0,1) for d in(0,1)]
            q={'x':(0,1,3,2),'X':(4,6,7,5),'y':(0,4,5,1),'Y':(2,3,7,6),'z':(0,2,6,4),'Z':(1,5,7,3)}
            V=np.array(c)
            if warp is not None and s.lod==1:   # one extra cut so bent stones keep their curve
                pass
            if warp is not None: V=warp(V)
            s.add(V,[q[f] for f in faces],None,False,slot,flip); return
        r=min(r,(hi-lo).min()*.3); A=[_axis(lo[k],hi[k],r,cell) for k in range(3)]; N=[len(a) for a in A]
        ids={};V=[];F=[]
        def vid(i,j,k):
            t=(i,j,k)
            if t not in ids: ids[t]=len(V); V.append((A[0][i],A[1][j],A[2][k]))
            return ids[t]
        for ax in range(3):
            u,w=[(1,2),(2,0),(0,1)][ax]
            for side in(0,1):
                if ('xyz'[ax].upper() if side else 'xyz'[ax]) not in faces: continue
                fix=(N[ax]-1)*side
                for a in range(N[u]-1):
                    for b in range(N[w]-1):
                        q=[]
                        for(da,db) in((0,0),(1,0),(1,1),(0,1)):
                            t=[0,0,0]; t[ax]=fix;t[u]=a+da;t[w]=b+db; q.append(vid(*t))
                        F.append(q if side else q[::-1])
        V=np.array(V);q=np.clip(V,lo+r,hi-r);d=V-q;l=np.linalg.norm(d,axis=1,keepdims=True); V=np.where(l>1e-9,q+r*d/np.maximum(l,1e-9),V)
        V=s.weather(V,lo,hi,amt,chip)
        c=(lo+hi)/2;a=s.rng.normal(0,rot,3);D=V-c;V=c+D+np.cross(a,D)+s.rng.normal(0,jit,3)*[.5,1,.5]
        if warp is not None: V=warp(V)
        s.add(V,F,None,True,slot,flip)
    def weather(s,V,lo,hi,amt=.012,chip=.5):
        rng=s.rng;c=(lo+hi)/2;off=rng.random(3)*50;P=V+off
        d=V-c;h=(hi-lo)/2;nd=d/np.maximum(h,1e-6);k=np.abs(nd)>.93;nn=np.where(k,np.sign(nd),0);nl=np.linalg.norm(nn,axis=1,keepdims=True);nn=nn/np.maximum(nl,1e-6)
        V=V+nn*(fbm(P,2.6,3)*amt+np.minimum(0,fbm(P,1.4,2,5)+.15)*amt*2.2)[:,None]
        for _ in range(rng.poisson(chip*2)):
            sg=rng.choice([-1,1],3);e=c+sg*h;ax=rng.integers(3);e[ax]=c[ax]+rng.uniform(-1,1)*h[ax]
            R=rng.uniform(.08,.28)*min(1,np.median(h)*3);w=np.clip(1-np.linalg.norm(V-e,axis=1)/R,0,1);V=V-(sg*w[:,None]*R*.42)*(np.arange(3)!=ax)*(1+.5*noise(P,9)[:,None])
        return V
    def wall(s,x0,x1,y0,y1,z0,z1,course=.45,length=.95,faces='yY',top=None,**kw):
        """courses of stones, every row broken at other places. top(x) cuts the wall to a ruined or sloping line."""
        if x1-x0<.05 or z1-z0<.05: return
        if s.lod==2 and top is None: s.block((x0,y0,z0),(x1,y1,z1),faces=faces+'xXZ'); return
        if s.lod==1: course*=1.9;length*=1.9
        if s.lod==2: course*=3;length*=2
        rows=max(1,int(round((z1-z0)/course)));zs=np.linspace(z0,z1,rows+1)
        if rows>2 and s.lod==0: zs[1:-1]+=s.rng.uniform(-.06,.06,rows-1)*course
        for i in range(rows):
            x=x0-s.rng.uniform(0,length*.8) if s.lod==0 else x0
            while x<x1-1e-3:
                b=x+s.rng.uniform(.6,1.4)*length;a=max(x,x0);x=b;b=min(b,x1)
                if b-a<.14: continue
                if top is not None and top((a+b)/2)<(zs[i]+zs[i+1])/2: continue
                f=faces+('x' if a<=x0+1e-3 else '')+('X' if b>=x1-1e-3 else '')
                if top is not None or i==rows-1: f+='Z'
                if top is not None: f=''.join(sorted(set(f+'xX')))
                d=s.rng.normal(0,.008) if s.lod==0 else 0
                s.block((a+.003,y0+d,zs[i]+.003),(b-.003,y1+d,zs[i+1]-.003),faces=f,**kw)
    def course(s,x0,x1,p0,p1,z0,z1,length=1.3,faces='yYzZ',**kw):
        """a moulding laid from separate stones"""
        x=x0
        if s.lod>0: length=99
        while x<x1-1e-3:
            b=min(x+s.rng.uniform(.75,1.35)*length,x1); b=x1 if x1-b<.35*length else b
            f=faces+('x' if x<=x0+1e-3 else '')+('X' if b>=x1-1e-3 else '')
            s.block((x+.003,p0,z0),(b-.003,p1,z1),faces=f,**kw); x=b
    def ring(s,cx,cz,R0,R1,y0,y1,n,a0=0.,a1=None,faces='yYzZ',gap=.002,miss=0,**kw):
        """wedge stones of a pointed arch, both halves. cx is the centre of the right half's circle (0 = round arch)."""
        rm=(R0+R1)/2; a1=math.acos(max(-1,min(1,-cx/rm))) if a1 is None else a1
        if s.lod==1: n=max(3,int(n*.62))
        if s.lod==2: n=max(3,n//3)
        for side in(1,-1):
            for i in range(n):
                if miss and s.rng.random()<miss: continue
                b0,b1=a0+(a1-a0)*i/n+gap,a0+(a1-a0)*(i+1)/n-gap
                def warp(V,side=side):
                    a=V[:,0]/rm;r=V[:,2];return np.stack([side*(cx+r*np.cos(a)),V[:,1],cz+r*np.sin(a)],1)
                s.block((b0*rm,y0,R0),(b1*rm,y1,R1),faces=faces,warp=warp,flip=side>0,**kw)
    def tube(s,path,rad,seg=8,slot=None,cap=True,smooth=True,rnd=None,amt=0,keep=2,twist=0):
        if s.lod>keep: return
        P=np.asarray(path,float); n=len(P); rad=np.broadcast_to(np.asarray(rad,float),(n,)).copy()
        if s.lod==1: seg=max(5,int(seg*.65))
        if s.lod==2: seg=4; idx=np.unique(np.linspace(0,n-1,max(2,(n+1)//2)).astype(int));P=P[idx];rad=rad[idx];n=len(P)
        T=np.gradient(P,axis=0);T/=np.linalg.norm(T,axis=1,keepdims=True)+1e-9
        up=np.array([0,1.,0]) if abs(T[0,1])<.9 else np.array([1.,0,0]); A=[]
        for t in T: up=up-t*(up@t); up/=np.linalg.norm(up)+1e-9; A.append(up.copy())
        A=np.array(A);B=np.cross(T,A); an=np.arange(seg)*2*math.pi/seg
        V=(P[:,None]+rad[:,None,None]*(np.cos(an+twist)[None,:,None]*A[:,None]+np.sin(an+twist)[None,:,None]*B[:,None])).reshape(-1,3)
        if amt: V=V+(fbm(V+s.rng.random(3)*30,2.2,3)*amt)[:,None]*np.repeat((V.reshape(n,seg,3)-P[:,None]).reshape(-1,3)/np.repeat(rad,seg)[:,None],1,0)
        F=[(i*seg+j,i*seg+(j+1)%seg,(i+1)*seg+(j+1)%seg,(i+1)*seg+j) for i in range(n-1) for j in range(seg)]
        s.add(V,F,rnd,smooth,slot)
        if cap:
            for e,fl in((0,True),(n-1,False)):
                c=np.concatenate([V[e*seg:(e+1)*seg],P[e:e+1]]); f=np.array([(j,(j+1)%seg,seg) for j in range(seg)]); s.add(c,f,rnd,False,slot,flip=fl)
    def arc(s,cx,cz,R,y,rad,n=26,seg=7,a0=0.,**kw):
        """a roll moulding that follows a pointed arch"""
        a1=math.acos(max(-1,min(1,-cx/R)));a=np.linspace(a0,a1,n)
        r=np.stack([cx+R*np.cos(a),np.full(n,y),cz+R*np.sin(a)],1);l=r[::-1][1:]*[-1,1,1]
        s.tube(np.concatenate([r,l]),rad,seg,**kw)
    def lathe(s,cx,cy,prof,seg=12,slot=None,amt=.004,keep=2,sq=0.,smooth=True,rot=0.,rnd=None):
        """turned shape: prof is (radius, height) from the bottom up. sq bends the circle towards a square."""
        if s.lod>keep: return
        if s.lod==1: seg=max(6,int(seg*.6))
        if s.lod==2: seg=max(4,int(seg*.4)); prof=[prof[0]]+[p for p in prof[1:-1] if s.rng.random()<.5]+[prof[-1]]
        p=np.array(prof,float); a=np.arange(seg)*2*math.pi/seg+rot; c,q=np.cos(a),np.sin(a)
        k=1/np.maximum(np.maximum(np.abs(c),np.abs(q)),1e-6)*sq+(1-sq)
        V=np.stack([cx+(p[:,:1]*(c*k)[None]),cy+(p[:,:1]*(q*k)[None]),np.repeat(p[:,1:2],seg,1)],2).reshape(-1,3)
        if amt and s.lod==0: V=V+fbm(V+s.rng.random(3)*30,3.,3)[:,None]*amt*np.concatenate([np.tile(np.stack([c,q],1),(len(p),1)),np.zeros((len(V),1))],1)
        F=[(i*seg+j,i*seg+(j+1)%seg,(i+1)*seg+(j+1)%seg,(i+1)*seg+j) for i in range(len(p)-1) for j in range(seg)]
        s.add(V,F,rnd,smooth,slot)
        top=np.concatenate([V[-seg:],[[cx,cy,p[-1,1]]]]); s.add(top,[(j,(j+1)%seg,seg) for j in range(seg)],rnd,False,slot)
    def shaft(s,cx,cy,z0,z1,r,seg=9,base=True,cap=True,ring=True,**kw):
        """a slender column with a moulded foot, a ring half way up and a leafy head"""
        b=r*1.75
        if base: s.lathe(cx,cy,[(b,z0),(b,z0+r*.5),(b*.86,z0+r*.75),(b*.92,z0+r*1.1),(r*1.05,z0+r*1.6)],seg,keep=1,**kw)
        zm=(z0+z1)/2
        s.lathe(cx,cy,[(r,z0),(r,z0+r*1.9),(r,z0+r*4),(r*.99,zm-r*1.2),(r*.985,zm),(r*.99,zm+r*1.2),(r*.975,z1-r*6),(r*.97,z1-r*3.6),(r*.97,z1)] if s.lod<2 else [(r,z0),(r*.97,z1)],seg,**kw)
        if ring: s.lathe(cx,cy,[(r*1.02,zm-r*.7),(r*1.4,zm-r*.35),(r*1.4,zm+r*.35),(r*1.02,zm+r*.7)],seg,keep=0,**kw)
        if cap:
            s.lathe(cx,cy,[(r*1.02,z1-r*3.4),(r*1.3,z1-r*3.1),(r*1.05,z1-r*2.8),(r*1.25,z1-r*1.6),(r*1.95,z1-r*.6),(r*2.0,z1)],seg,keep=1,**kw)
            if s.lod==0:
                for i in range(6):
                    a=i*math.pi/3+.3;d=np.array([math.cos(a),math.sin(a),0]);c=np.array([cx,cy,0])
                    s.leaf(c+d*r*1.12+[0,0,z1-r*2.7],d,r*2.3,r*1.0)
    def leaf(s,p,d,h,w,slot=None):
        """a carved leaf that grows up and curls outwards"""
        if s.lod>0: return
        d=np.array(d,float);t=np.array([-d[1],d[0],0]); tone=s.rng.random()
        F=[(i*3+j,i*3+j+1,i*3+j+4,i*3+j+3) for i in range(4) for j in range(2)]
        for rib,turn in((.13,False),(-.06,True)):   # the back with its rib, seen from outside, and the hollow side: both meet at the rim
            V=[]
            for u,o,ww in((0,0,.55),(.4,.10,.95),(.72,.34,.8),(.86,.62,.45),(.70,.80,.2)):
                c=np.array(p)+[0,0,u*h]+d*o*h*.8
                for k,e in((-1,0),(0,rib if u!=.70 else 0),(1,0)): V.append(c+t*k*ww*w*.5+d*e*h*.6)
            s.add(V,F,tone,True,slot,flip=turn)
    def crocket(s,p,d,up,size):
        """a curled knob on the edge of a gable or spire"""
        if s.lod>0: return
        p=np.array(p,float);d=np.array(d,float);up=np.array(up,float)
        P=[p,p+d*size*.45+up*size*.12,p+d*size*.85+up*size*.42,p+d*size*.80+up*size*.80,p+d*size*.45+up*size*.88]
        s.tube(P,[size*.20,size*.17,size*.23,size*.27,size*.10],6,amt=.01)
    def finial(s,cx,cy,z,h,r):
        s.lathe(cx,cy,[(r,z),(r*1.15,z+h*.06),(r*.55,z+h*.12),(r*.42,z+h*.45),(r*.75,z+h*.50),(r*.40,z+h*.56),(r*.30,z+h*.70),(r*.95,z+h*.82),(r*.7,z+h*.92),(.01,z+h)],8)
        for i in range(4):
            a=i*math.pi/2+math.pi/4; s.crocket((cx+math.cos(a)*r*.4,cy+math.sin(a)*r*.4,z+h*.62),(math.cos(a),math.sin(a),0),(0,0,1),h*.22)
    def pinnacle(s,cx,cy,z,h,w):
        """a small square turret with four gables and a leafy spire"""
        hw=w/2
        s.block((cx-hw,cy-hw,z),(cx+hw,cy+hw,z+h*.30),faces='xXyYZ',r=.02)
        s.block((cx-hw*1.25,cy-hw*1.25,z+h*.28),(cx+hw*1.25,cy+hw*1.25,z+h*.33),r=.02,keep=1)
        n=6 if s.lod==0 else 2
        prof=[(hw*1.0*(1-t)+.02,z+h*.33+h*.60*t) for t in np.linspace(0,1,n)]
        s.lathe(cx,cy,prof,8 if s.lod==0 else 6,sq=.8,rot=math.pi/8,smooth=False)
        for t in(.12,.34,.56,.76):
            for i in range(4):
                a=i*math.pi/2+math.pi/4;R=hw*(1-t)*1.25+.02
                s.crocket((cx+math.cos(a)*R,cy+math.sin(a)*R,z+h*.33+h*.6*t),(math.cos(a),math.sin(a),0),(0,0,1),w*.30*(1-t*.5))
        s.lathe(cx,cy,[(.02,z+h*.9),(w*.16,z+h*.93),(w*.2,z+h*.96),(.01,z+h)],6,keep=0)
    # ---- result
    def stretch(s,first,z0,k):
        """everything added since the piece `first` grows k times taller above the height z0"""
        for i in range(first,len(s.V)): z=s.V[i][:,2]; s.V[i][:,2]=np.where(z>z0,z0+(z-z0)*k,z)
    def arrays(s):
        return np.concatenate(s.V),np.concatenate(s.T),np.concatenate(s.C),np.concatenate(s.sm),np.concatenate(s.sl),np.concatenate(s.uv),np.concatenate(s.pc)

def _corner(V,T,sm):
    """per corner normals: area weighted for smooth faces, the face normal for flat ones"""
    e=np.cross(V[T[:,1]]-V[T[:,0]],V[T[:,2]]-V[T[:,0]]);fn=e/np.maximum(np.linalg.norm(e,axis=1,keepdims=True),1e-12)
    vn=np.zeros_like(V)
    for k in range(3): np.add.at(vn,T[sm,k],e[sm])
    vn/=np.maximum(np.linalg.norm(vn,axis=1,keepdims=True),1e-12)
    N=np.repeat(fn[:,None],3,1); N[sm]=vn[T[sm]]
    bad=(N*fn[:,None]).sum(2)<.05; N=np.where(bad[...,None],np.repeat(fn[:,None],3,1),N)
    return N,fn

def bake(V,T,N,dist,samples,ground=True,pc=None):
    """occlusion per corner position and normal (R) and edge wear (G)"""
    P=V[T].reshape(-1,3);n=N.reshape(-1,3)
    key=np.round(np.concatenate([P*500,n*8],1)).astype(np.int64);_,first,inv=np.unique(key,axis=0,return_index=True,return_inverse=True);inv=inv.ravel()
    bv=BVHTree.FromPolygons([Vector(v) for v in V],[tuple(int(i) for i in t) for t in T])
    z=(np.arange(samples)+.5)/samples;ph=np.arange(samples)*2.39996
    L=np.stack([np.sqrt(z)*np.cos(ph),np.sqrt(z)*np.sin(ph),np.sqrt(1-z)],1)
    ao=np.empty(len(first)); hid=np.zeros(len(first),bool); cast=bv.ray_cast; lo=V[:,2].min()
    for q,i in enumerate(first):
        nn=n[i];up=(0,0,1.) if abs(nn[2])<.9 else (1.,0,0);t=np.cross(up,nn);t/=np.linalg.norm(t)+1e-9;b=np.cross(nn,t);p=Vector(P[i]+nn*.012*min(1,dist));h=0;bk=0
        D=L[:,:1]*t+L[:,1:2]*b+L[:,2:]*nn
        for d in D:
            r=cast(p,Vector(d),dist)
            if r[3] is not None:
                h+=1-.6*r[3]/dist
                if r[1].dot(Vector(d))>0: bk+=1
            elif ground and d[2]<0 and (p[2]-lo)/-d[2]<dist: h+=.6*(1-(p[2]-lo)/-d[2]/dist)
        ao[q]=1-h/samples; hid[q]=bk>samples*.3
    AO=ao[inv];HD=hid[inv]
    if pc is not None:
        cp=np.repeat(pc,3);order=np.argsort(cp,kind='stable');cs=cp[order];b=np.concatenate([[0],np.nonzero(np.diff(cs))[0]+1,[len(cs)]])
        for i in range(len(b)-1):
            ix=order[b[i]:b[i+1]];hh=HD[ix]
            if not hh.any(): continue
            if hh.all(): AO[ix]=.8;continue
            vis=ix[~hh];h2=ix[hh];w=1/(((P[h2][:,None]-P[vis][None])**2).sum(2)+1e-3) if len(vis)*len(h2)<4e6 else None
            AO[h2]=(w*AO[vis][None]).sum(1)/w.sum(1) if w is not None else AO[vis].mean()
    AO=AO.reshape(-1,3)
    # convexity from shared edges, spread to vertices by position
    kv=np.round(V*400).astype(np.int64);_,vi=np.unique(kv,axis=0,return_inverse=True);vi=vi.ravel();m=vi.max()+1
    vn=np.zeros((m,3)); 
    for k in range(3): np.add.at(vn,vi[T[:,k]],N[:,k])
    vn/=np.maximum(np.linalg.norm(vn,axis=1,keepdims=True),1e-9); cu=np.zeros(m);ct=np.zeros(m); pos=np.zeros((m,3)); pos[vi]=V
    for a,b in((0,1),(1,2),(2,0)):
        i,j=vi[T[:,a]],vi[T[:,b]];d=pos[j]-pos[i];l=np.linalg.norm(d,axis=1)+1e-6
        c=((vn[j]-vn[i])*d).sum(1)/l; np.add.at(cu,i,c);np.add.at(ct,i,1);np.add.at(cu,j,c);np.add.at(ct,j,1)
    cu/=np.maximum(ct,1); wear=np.clip(.5+cu[vi][T]*.55,0,1)
    return AO,wear

def write(path,lods):
    """LKM1: int lods; per lod int vertices, int slots, per slot (int name length, name, int first index, int count), then
    vertices (float3 position, snorm8x4 normal, unorm8x4 colour, half2 uv) and uint32 indices."""
    out=[b'LKM1',struct.pack('<i',len(lods))]
    for V,T,N,C,sl,names,uv in lods:
        # The crystal shader draws every corner under 0.7 of the fourth value as flat lightning (0.1, 0.3, 0.5 are its three
        # flickering sets). Anything else that a part script wrote there means root 0 to tip 1 and is lifted into 0.75 to 1.
        C=np.array(C,float)
        for k,name in enumerate(names):
            if name not in ('crystal','scale','membrane'): continue
            w=np.nonzero(sl==k)[0];a=C[w][...,3];low=a<.7;arc=np.min(np.abs(a[...,None]-np.array([.1,.3,.5])),-1)<.02
            if low.any() and not arc[low].all(): C[w,:,3]=.75+.25*np.clip(a,0,1)
        c=T.reshape(-1);P=V[c].astype(np.float32);n=N.reshape(-1,3);col=C.reshape(-1,4);u=uv[c]
        P=P[:,[0,2,1]];n=n[:,[0,2,1]]
        q=np.concatenate([np.round(P*4000).astype(np.int64),np.round(n*60).astype(np.int64),np.round(col*40).astype(np.int64),np.round(u*2000).astype(np.int64)],1)
        _,first,inv=np.unique(q,axis=0,return_index=True,return_inverse=True);inv=inv.ravel()
        I=inv.reshape(-1,3)[:,[0,2,1]]
        order=np.argsort(sl,kind='stable');I=I[order];so=sl[order]
        out.append(struct.pack('<ii',len(first),len(names)))
        for k,name in enumerate(names):
            w=np.nonzero(so==k)[0];b=name.encode();out.append(struct.pack('<i',len(b))+b+struct.pack('<ii',int(w[0])*3 if len(w) else 0,len(w)*3))
        rec=np.zeros(len(first),np.dtype([('p','<f4',3),('n','i1',4),('c','u1',4),('u','<f2',2)]))
        rec['p']=P[first];rec['n'][:,:3]=np.clip(np.round(n[first]*127),-127,127);rec['c']=np.clip(np.round(col[first]*255),0,255);rec['u']=u[first]
        out.append(rec.tobytes());out.append(I.astype('<u4').tobytes())
    open(path,'wb').write(b''.join(out))

def make(name,fn,outdir,seed=1,lods=3,ao=1.4,samples=22,ground=True,preview=None,extra=None):
    res=[]
    for lod in range(lods):
        k=Kit(seed,lod); fn(k)
        V,T,rnd,sm,sl,uv,pc=k.arrays(); nm,oc,fr=np.concatenate(k.nm),np.concatenate(k.oc),np.concatenate(k.fr)
        e=np.cross(V[T[:,1]]-V[T[:,0]],V[T[:,2]]-V[T[:,0]]);ok=np.linalg.norm(e,axis=1)>1e-9;T,sm,sl,pc=T[ok],sm[ok],sl[ok],pc[ok]
        N,fnorm=_corner(V,T,sm); own=np.isfinite(nm[T[:,0],0]); N[own]=nm[T[own]]; given=np.isfinite(oc[T[:,0]]); AO=np.ones((len(T),3)); wear=np.full((len(T),3),.5)
        if (~given).any():
            b=~given; a,w=bake(V,T[b],N[b],ao,samples if lod==0 else 14,ground,pc[b]); AO[b]=a if lod==0 else .38+.62*a; wear[b]=w
        AO[given]=oc[T[given]]
        C=np.ones((len(T),3,4));C[...,0]=AO;C[...,1]=wear if lod==0 else .5+(wear-.5)*.4;C[...,2]=rnd[T];C[...,3]=fr[T]
        if extra: C[...,3]=extra(V,T)
        res.append((V,T,N,C,sl,k.slots,uv))
    os.makedirs(outdir,exist_ok=True);p=os.path.join(outdir,name+'.bytes');write(p,res)
    print('KIT',name,'tris',[len(r[1]) for r in res],'kb',os.path.getsize(p)//1024,'lo',res[0][0].min(0).round(2),'hi',res[0][0].max(0).round(2),flush=True)
    if preview: show(name,res,preview)
    return res

_COL={'stone':(.58,.54,.47),'slate':(.33,.36,.40),'wood':(.36,.25,.16),'iron':(.22,.22,.24),'crystal':(.45,.25,.62),'glow':(1,.7,.3),'leaf':(.28,.42,.15),'rock':(.50,.44,.38),'bark':(.32,.25,.18),'snow':(.9,.92,.95)}
def show(name,res,folder,views=((-.75,-1,.38),)):
    """a quick look at every level of detail, side by side, with the baked colours"""
    sc=bpy.context.scene
    for o in list(sc.objects): bpy.data.objects.remove(o)
    sc.render.engine='BLENDER_WORKBENCH';sh=sc.display.shading;sh.light='STUDIO';sh.color_type='VERTEX';sh.show_cavity=True;sh.cavity_type='WORLD';sh.show_shadows=True
    if sc.world is None: sc.world=bpy.data.worlds.new('w')
    sc.world.color=(.10,.12,.14); lo=res[0][0].min(0);hi=res[0][0].max(0);size=hi-lo;gap=max(size[0],1)*1.25
    for i,(V,T,N,C,sl,names,uv) in enumerate(res):
        me=bpy.data.meshes.new(name);me.from_pydata((V+[gap*i*.8,-gap*i*.6,0]).tolist(),[],T.tolist());me.update()
        a=me.color_attributes.new('Col','FLOAT_COLOR','CORNER');base=np.array([_COL.get(n,(.6,.6,.6)) for n in names])[sl]
        c=np.ones((len(T)*3,4));c[:,:3]=np.repeat(base,3,0)*(C.reshape(-1,4)[:,:1]**1.3)*(.8+.4*C.reshape(-1,4)[:,2:3])*(.75+.5*C.reshape(-1,4)[:,1:2]);a.data.foreach_set('color',c.astype(np.float32).ravel())
        me.normals_split_custom_set(N.reshape(-1,3).tolist()); o=bpy.data.objects.new(name,me);sc.collection.objects.link(o)
    cam=bpy.data.objects.new('cam',bpy.data.cameras.new('cam'));sc.collection.objects.link(cam);sc.camera=cam;cam.data.type='ORTHO'
    c=Vector(((lo[0]+hi[0])/2+gap*(len(res)-1)/2*.8,(lo[1]+hi[1])/2-gap*(len(res)-1)/2*.6,(lo[2]+hi[2])/2))
    for i,v in enumerate(views):
        d=Vector(v).normalized();cam.location=c+d*200;cam.data.clip_end=500;cam.rotation_euler=(-d).to_track_quat('-Z','Y').to_euler()
        w=gap*len(res)+size[1];h=size[2]+size[1]*.7;sc.render.resolution_x=1500;sc.render.resolution_y=int(min(1100,max(380,1500*h/w)));cam.data.ortho_scale=max(w,h*1500/sc.render.resolution_y)*1.0
        os.makedirs(folder,exist_ok=True);sc.render.filepath=os.path.join(folder,name+('' if i==0 else '_%d'%i)+'.png');bpy.ops.render.render(write_still=True)
