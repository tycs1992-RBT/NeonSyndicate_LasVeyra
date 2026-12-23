"""The large vehicles of the Look Revamp, all original: a freight truck in three loads, a passenger coach, a hover pod and small add-ons.
blender -b --factory-startup -t 4 -P kit_fleet.py -- <out folder> <part> [<part> ...]      (part 'all' makes every one)
Space: x right, y forward, z up, metres. Slots: paint glass chrome dark leather accent steel brass canvas glow (engine crystal) lamp (warm glass).
Three levels of detail, about 15,000, 3,500 and 500 triangles for a whole vehicle. Look at the results with fleet_show.py."""
import sys,os,math; sys.dont_write_bytecode=True
HERE=os.path.dirname(os.path.abspath(__file__))
for d in (HERE,'C:/games/NeonSyndicate_LookRevamp/tools/look/blender'):
    if os.path.exists(os.path.join(d,'kitlib.py')): sys.path.insert(0,d); break
import numpy as np, kitlib
from kitlib import *
from kit_metal import turn,both,lerp
A=np.array

# ---------------------------------------------------------------- small tools
def unit(v): v=np.asarray(v,float); return v/np.maximum(np.linalg.norm(v,axis=-1,keepdims=True),1e-9)
def put(k,V,F,N,slot,keep=2):
    """ready-made normals; every face is turned to look along them"""
    if k.lod>keep: return
    V=np.asarray(V,float);N=np.asarray(N,float);F=np.asarray(F,int)
    if F.shape[1]==4: F=np.concatenate([F[:,[0,1,2]],F[:,[0,2,3]]])
    e=np.cross(V[F[:,1]]-V[F[:,0]],V[F[:,2]]-V[F[:,0]]);bad=(e*N[F].sum(1)).sum(1)<0;F=np.where(bad[:,None],F[:,::-1],F)
    N=unit(N);dead=np.linalg.norm(N,axis=1)<.5
    if dead.any():                                                                                        # a point without a direction takes that of its faces
        e=np.cross(V[F[:,1]]-V[F[:,0]],V[F[:,2]]-V[F[:,0]]);S=np.zeros_like(V)
        for c in range(3): np.add.at(S,F[:,c],e)
        S[np.linalg.norm(S,axis=1)<1e-12]=(0,0,1.);N=np.where(dead[:,None],unit(S),N)
    k.add(V,F,.5,True,slot,nrm=N)
def box(k,lo,hi,slot,b=.012,keep=2,skip='',M=None):
    """a box with one small chamfer; the faces keep flat light and the edges catch it. M: 3x4 matrix or None"""
    if k.lod>keep: return
    lo,hi=np.minimum(lo,hi).astype(float),np.maximum(lo,hi).astype(float);b=min(b,(hi-lo).min()*.42) if k.lod==0 else 0.
    names='xXyYzZ';V=[];N=[];ids={}
    for f in range(6):
        if names[f] in skip: continue
        ax,s=f//2,f%2;u,w=[a for a in range(3) if a!=ax]
        for i in (0,1):
            for j in (0,1):
                p=np.zeros(3);p[ax]=hi[ax] if s else lo[ax];p[u]=(hi[u]-b) if i else (lo[u]+b);p[w]=(hi[w]-b) if j else (lo[w]+b);n=np.zeros(3);n[ax]=1 if s else -1
                c=[0,0,0];c[ax]=s;c[u]=i;c[w]=j;ids[(f,tuple(c))]=len(V);V.append(p);N.append(n)
    F=[]
    for f in range(6):
        if names[f] in skip: continue
        q=[v for (g,c),v in ids.items() if g==f];F+=[(q[0],q[1],q[3]),(q[0],q[3],q[2])]
    if b>0:
        for c in [(i,j,l) for i in (0,1) for j in (0,1) for l in (0,1)]:
            fs=[a*2+c[a] for a in range(3)]
            if all((f,c) in ids for f in fs): F.append(tuple(ids[(f,c)] for f in fs))
        for ax in range(3):
            u,w=[a for a in range(3) if a!=ax]
            for i in (0,1):
                for j in (0,1):
                    c0=[0,0,0];c0[u]=i;c0[w]=j;c1=list(c0);c1[ax]=1;fu,fw=u*2+i,w*2+j
                    if (fu,tuple(c0)) in ids and (fw,tuple(c0)) in ids: a,b2,c,d=ids[(fu,tuple(c0))],ids[(fu,tuple(c1))],ids[(fw,tuple(c1))],ids[(fw,tuple(c0))];F+=[(a,b2,c),(a,c,d)]
    V=A(V);N=A(N)
    if M is not None: V=V@M[:3,:3].T+M[:3,3];N=N@M[:3,:3].T
    put(k,V,F,N,slot)
def turnz(a,at=(0,0,0),ax='z'):
    """rotation by a degrees round one axis, then a move"""
    a=math.radians(a);c,s=math.cos(a),math.sin(a);R={'z':[[c,-s,0],[s,c,0],[0,0,1]],'x':[[1,0,0],[0,c,-s],[0,s,c]],'y':[[c,0,s],[0,1,0],[-s,0,c]]}[ax];M=np.eye(4)[:3];M[:3,:3]=R;M[:3,3]=at;return M
def sheet(k,P,slot,out,keep=2,back=None,off=0.):
    """a curved surface from a grid of points, seen from the side that looks away from (or along) out"""
    if k.lod>keep: return
    P=np.asarray(P,float);n,m=P.shape[:2];N=unit(np.cross(np.gradient(P,axis=0),np.gradient(P,axis=1)));o=np.asarray(out,float)
    d=(N*(P-o)).sum() if o.shape==(3,) and np.abs(o).max()>1.5 or o.shape!=(3,) else (N*o).sum()
    if d<0: N=-N
    F=[(i*m+j,(i+1)*m+j,(i+1)*m+j+1,i*m+j+1) for i in range(n-1) for j in range(m-1)];put(k,(P+N*off).reshape(-1,3),F,N.reshape(-1,3),slot)
    if back: put(k,(P-N*.008).reshape(-1,3),F,-N.reshape(-1,3),back)
def thin(P,k,n0=1.3,n1=3.):
    if k.lod==0: return P
    n=len(P);m=max(2,int(round(n/(n0 if k.lod==1 else n1))));return P[np.unique(np.linspace(0,n-1,m).round().astype(int))]
def bead(k,P,N,w,h,slot,keep=1,close=False,raw=False):
    """a raised moulding that lies on a surface: path, the surface's normals, width, height"""
    if k.lod>keep: return
    P=np.asarray(P,float);N=np.broadcast_to(np.asarray(N,float),P.shape)
    if not raw and not close: q=thin(np.arange(len(P)),k);P,N=P[q],N[q]
    if close: P=np.concatenate([P,P[:1]]);N=np.concatenate([N,N[:1]])
    T=np.gradient(P,axis=0)
    if close: T[0]=T[-1]=P[1]-P[-2]
    T=unit(T);N=unit(N);B=unit(np.cross(N,T));n=len(P)
    if k.lod==0: pr=[(-.5,0,-1,.1),(-.34,1,-.45,.9),(.34,1,.45,.9),(.5,0,1,.1)]
    else: pr=[(-.5,.7,-.2,1),(.5,.7,.2,1)]
    m=len(pr);V=np.stack([P+B*(a*w)+N*(c*h) for a,c,_,_ in pr],1).reshape(-1,3);Q=np.stack([B*a+N*c for _,_,a,c in pr],1).reshape(-1,3)
    put(k,V,[(i*m+j,(i+1)*m+j,(i+1)*m+j+1,i*m+j+1) for i in range(n-1) for j in range(m-1)],Q,slot)
def rivets(k,P,d,r=.016,slot='steel',keep=0):
    """flat round heads: six triangles each"""
    if k.lod>keep: return
    P=np.atleast_2d(np.asarray(P,float));d=np.broadcast_to(unit(d),P.shape);V=[];N=[];F=[]
    for p,n in zip(P,d):
        u=unit(np.cross(n,[0,0,1.] if abs(n[2])<.9 else [0,1.,0]));w=np.cross(n,u);o=len(V)
        for i in range(6): a=i*math.pi/3;e=u*math.cos(a)+w*math.sin(a);V.append(p+e*r);N.append(e*.8+n*.6);F.append((o+i,o+(i+1)%6,o+6))
        V.append(p+n*r*.62);N.append(n)
    put(k,V,F,N,slot)
def line(a,b,n): return np.linspace(np.asarray(a,float),np.asarray(b,float),n)
def pipe(k,P,r,slot,seg=6,keep=1,cap=False): k.tube(P,r,seg,slot,cap=cap,rnd=.5,keep=keep)
def gem(k,a,b,r,slot='glow',seg=6,tip=.22,keep=2):
    """a cut crystal between two points, every face flat"""
    if k.lod>keep: return
    a,b=np.asarray(a,float),np.asarray(b,float);L=np.linalg.norm(b-a);seg=seg if k.lod<2 else 4
    turn(k,a,b-a,[(.0,0),(r*.92,min(tip,L*.3)),(r,L*.5),(r*.9,L-min(tip,L*.3)),(.0,L)] if k.lod==0 else [(.0,0),(r,min(tip,L*.3)),(r,L-min(tip,L*.3)),(.0,L)],seg,slot,smooth=False)
def arch(w,rise,n=9,c=.28):
    """right half of a pointed arch of half width w, from the spring to the point: x and height"""
    R=w+c*w*2;x=w*np.cos(np.linspace(0,1,n)*math.pi/2)**1.0;z=np.sqrt(np.maximum(R*R-(x+c*w*2)**2,0));return x,z/z[-1]*rise

class Drum:
    """Half of a mirrored shell, stacked from plan outlines. A row: height, half width, front, back, depth of the round front and back, their
    roundness, coarsest level. Stations round one half: ('b', 0 at the back middle .. 1 at the side), ('s', y in the reference row), ('f', 0 at the
    side .. 1 at the front middle), each with its coarsest level."""
    def __init__(s,k,rows,sts,ref):
        s.all=A([r[:8] for r in rows],float);s.r=A([r[:8] for r in rows if r[8]>=k.lod],float);s.st=[t for t in sts if t[2]>=k.lod];q=s.par(ref);s.y0,s.y1=q[3]+q[5],q[2]-q[4]
        s.P=A([[s.on(r,t[0],t[1]) for t in s.st] for r in s.r]);gi=np.gradient(s.P,s.r[:,0],axis=0);gj=np.gradient(s.P,axis=1);s.N=unit(np.cross(gj,gi))
        flat=np.linalg.norm(np.cross(gj,gi),axis=2)<1e-7;s.N[flat]=[0,0,1.]
        for j,t in enumerate(s.st):
            if t[1]==0 and t[0]=='b' or t[1]==1 and t[0]=='f': s.N[:,j,0]=0;s.N[:,j]=unit(s.N[:,j])
    def par(s,z): return A([np.interp(z,s.all[:,0],s.all[:,c]) for c in range(8)])
    def on(s,r,kind,u):
        z,w,f,b,df,db,nf,nb=r
        if kind=='s': return [w,lerp(b+db,f-df,(u-s.y0)/(s.y1-s.y0)),z]
        a=u*math.pi/2
        if kind=='b': return [w*max(math.sin(a),0)**(2/nb),b+db-db*max(math.cos(a),0)**(2/nb),z]
        return [w*max(math.cos(a),0)**(2/nf),f-df+df*max(math.sin(a),0)**(2/nf),z]
    def at(s,z,kind,u,off=0.,side=1):
        p=A(s.on(s.par(z),kind,u));e=.004;n=s.nor(z,kind,u);return (p+n*off)*[side,1,1]
    def nor(s,z,kind,u,side=1):
        e=.01;lo,hi=s.all[0,0],s.all[-1,0];a,b=A(s.on(s.par(max(z-e,lo)),kind,u)),A(s.on(s.par(min(z+e,hi)),kind,u))
        lim=(0,1) if kind!='s' else (-99,99);c,d=A(s.on(s.par(z),kind,max(u-e,lim[0]))),A(s.on(s.par(z),kind,min(u+e,lim[1])));return unit(np.cross(d-c,b-a))*[side,1,1]
    def put(s,k,pick,off=0.,inside=False,sides=(1,-1)):
        """pick(height, kind, place, side) names the surface of a face, or None for a hole"""
        C=len(s.st);V=(s.P+s.N*off).reshape(-1,3);N=s.N.reshape(-1,3)*(-1 if inside else 1)
        for x in sides:
            g={}
            for i in range(len(s.r)-1):
                for j in range(C-1):
                    a,b=s.st[j],s.st[j+1];kind=b[0] if a[0]!=b[0] and b[0]=='f' else a[0]
                    if a[0]=='b' and b[0]=='s': kind='s';u=(s.y0+b[1])/2
                    elif a[0]=='s' and b[0]=='f': kind,u=('s',(a[1]+s.y1)/2) if b[1]<=.02 else ('f',u)
                    else: u=(a[1]+b[1])/2
                    m=pick((s.r[i,0]+s.r[i+1,0])/2,kind,u,x)
                    if m: g.setdefault(m,[]).append((i*C+j,i*C+j+1,(i+1)*C+j+1,(i+1)*C+j))
            for m,F in g.items(): F=A(F);u,inv=np.unique(F,return_inverse=True);put(k,V[u]*[x,1,1],inv.reshape(F.shape),N[u]*[x,1,1],m)
    def path(s,pts,off=.0,side=1): return A([s.at(z,q,u,off,side) for z,q,u in pts]),A([s.nor(z,q,u,side) for z,q,u in pts])
    def trim(s,k,pts,w,h,slot,keep=1,sides=(1,-1),close=False,off=0.):
        for x in sides: P,N=s.path(pts,off,x);bead(k,P,N,w,h,slot,keep,close)
    def lid(s,k,row,slot,up,sides=(1,-1)):
        P=s.P[row];c=A([[0,P[:,1].mean(),P[0,2]]]);n=A([0,0,1. if up else -1.])
        for x in sides: V=np.concatenate([P*[x,1,1],c]);put(k,V,[(j,j+1,len(P)) for j in range(len(P)-1)],np.tile(n,(len(V),1)),slot)
def fender(k,cx,cut,st,slot='paint',lip='brass',sides=(1,-1),e=2/2.6):
    """the bulge over a hover pod; st: y, half width, top"""
    st=A(st,float);n=(12,7,4)[k.lod];ys=np.interp(np.linspace(0,1,n),np.linspace(0,1,len(st)),st[:,0]);w=np.interp(ys,st[:,0],st[:,1]);t=np.interp(ys,st[:,0],st[:,2]);a=np.linspace(0,math.pi,(8,5,4)[k.lod])
    P=np.stack([cx+w[:,None]*np.sign(np.cos(a))*np.abs(np.cos(a))**e,np.repeat(ys[:,None],len(a),1),cut+(t-cut)[:,None]*np.abs(np.sin(a))**e],2);N=unit(np.cross(np.gradient(P,axis=0),np.gradient(P,axis=1)))
    if (N*(P-[cx,ys.mean(),cut])).sum()<0: N=-N
    C=len(a);F=[(i*C+j,(i+1)*C+j,(i+1)*C+j+1,i*C+j+1) for i in range(n-1) for j in range(C-1)]
    for x in sides:
        put(k,P.reshape(-1,3)*[x,1,1],F,N.reshape(-1,3)*[x,1,1],slot);put(k,(P-N*.016).reshape(-1,3)*[x,1,1],F,-N.reshape(-1,3)*[x,1,1],'dark',1)
        for i,d in ((0,-1),(-1,1)): put(k,np.concatenate([P[i],P[i].mean(0,keepdims=True)])*[x,1,1],[(j,j+1,C) for j in range(C-1)],[(0,d,0)]*(C+1),slot,1)
        bead(k,P[:,0]*[x,1,1]+[0,0,.02],A([[x,0,0]]*n),.05,.014,lip,1,raw=True)
        if k.lod==0: m=P[1:-1,(C-1)//2]*[x,1,1];bead(k,m,N[1:-1,(C-1)//2]*[x,1,1],.022,.009,lip,0)
def lamp(k,p,r,slot='brass',d=(0,1,0),keep=2,deep=.16):
    """a big round lamp house; the glass itself is drawn by the game"""
    turn(k,p,d,[(r*.45,-deep),(r*.92,-deep*.62),(r*1.10,-.03),(r*1.12,.012),(r*1.0,.024),(r*.93,.010)],16,slot,keep=keep)
    if k.lod<2: turn(k,A(p)+unit(A(d,float))*.004,d,[(r*.94,0),(.0,-.018)],12,'chrome',keep=1)
def marker(k,p,d=(0,1,0),r=.036,keep=1):
    """a small warm marker lamp in a brass cup"""
    d=unit(A(d,float));turn(k,A(p)-d*r*1.4,d,[(r*.5,0),(r*1.05,r*.9),(r*1.12,r*1.5)],8,'brass',keep=min(keep,0));turn(k,A(p)-d*.004,d,[(r,-.01),(r*.9,r*.55),(.0,r*.95)],8 if k.lod==0 else 5,'lamp',keep=keep)
def lantern(k,p,s=1.,side=1,keep=1):
    """a pointed side lantern on a bracket: brass cage, warm glass"""
    p=A(p,float);x=side;pipe(k,[p+[-x*.13*s,0,.02*s],p+[-x*.06*s,0,.17*s],p+[0,0,.155*s]],.010*s,'brass',5,0)
    if k.lod: turn(k,p,(0,0,1),[(.05*s,-.09*s),(.045*s,.06*s)],5,'lamp',keep=keep,smooth=False);turn(k,p,(0,0,1),[(.060*s,.055*s),(.0,.17*s)],5,'brass',keep=keep,smooth=False);return
    turn(k,p,(0,0,1),[(.034*s,-.12*s),(.052*s,-.09*s),(.052*s,-.075*s)],6,'brass',keep=keep,smooth=False);turn(k,p,(0,0,1),[(.040*s,-.078*s),(.046*s,0),(.036*s,.062*s)],6,'lamp',keep=keep,smooth=False);turn(k,p,(0,0,1),[(.060*s,.055*s),(.048*s,.085*s),(.012*s,.15*s),(.0,.17*s)],6,'brass',keep=keep,smooth=False)
    if k.lod==0:
        for i in range(6): a=i*math.pi/3;e=A([math.cos(a)*.050*s,math.sin(a)*.050*s,0]);k.tube([p+e+[0,0,-.08*s],p+e+[0,0,.06*s]],.0045*s,3,'brass',cap=False,rnd=.5,keep=0)
def canister(k,p,d=(0,1,0),L=.62,r=.115):
    """a spare engine crystal in a brass cage"""
    p=A(p,float);d=unit(A(d,float));gem(k,p-d*L*.46,p+d*L*.46,r*.62,tip=.10)
    for t in (-.5,.40): turn(k,p+d*L*t,d,[(r*.55,0),(r*1.02,.012),(r*1.02,L*.10-.012),(r*.55,L*.10)],10,'brass')
    if k.lod<2: turn(k,p-d*.02,d,[(r*.98,0),(r*1.04,.010),(r*1.04,.030),(r*.98,.04)],10,'brass',keep=0)
    u=unit(np.cross(d,[0,0,1.] if abs(d[2])<.9 else [1.,0,0]));w=np.cross(d,u)
    for i in range(6): a=(i+.5)*math.pi/3;e=(u*math.cos(a)+w*math.sin(a))*r*.92;k.tube([p+e-d*L*.45,p+e+d*L*.45],.0085,4,'steel',cap=False,rnd=.5,keep=0)
def trunk(k,c,size,yaw=0,slot='leather',keep=2):
    """a travelling trunk: hide, brass corners, two straps"""
    c=A(c,float);h=A(size,float)/2;M=turnz(yaw,c);box(k,-h,h,slot,.018,keep,M=M,skip='z')
    if k.lod<2:
        for x in (-.52,.52): box(k,(x*h[0]-.022,-h[1]-.006,-h[2]),(x*h[0]+.022,h[1]+.006,h[2]+.006),'dark',.004,1,M=M,skip='z')
    if k.lod==0:
        for x in (-1,1):
            for y in (-1,1): box(k,(x*(h[0]-.05),y*(h[1]-.05),h[2]-.05),(x*(h[0]+.006),y*(h[1]+.006),h[2]+.007),'brass',.004,0,M=M,skip='z')
def roll(k,a,b,r,slot='canvas',keep=2):
    """a rolled bundle with two straps"""
    a,b=A(a,float),A(b,float);d=b-a;L=np.linalg.norm(d);turn(k,a,d,[(r*.35,.02),(r*.80,0),(r,.03),(r*.97,L*.3),(r*1.02,L*.5),(r*.96,L*.7),(r,L-.03),(r*.8,L),(r*.35,L-.02)] if k.lod==0 else [(r*.9,0),(r,L*.5),(r*.9,L)],10,slot,keep=keep)
    for t in (.24,.76): turn(k,a+d*t,d,[(r*.99,-.022),(r*1.05,-.018),(r*1.05,.018),(r*.99,.022)],10,'leather' if slot!='leather' else 'dark',keep=0)
def crate(k,lo,hi,slot='leather',keep=2):
    lo,hi=A(lo,float),A(hi,float);box(k,lo+.012,hi-.012,slot,.006,keep,skip='z');w=.05
    if k.lod>0: return
    for x in (lo[0],hi[0]-w): box(k,(x,lo[1],lo[2]),(x+w,hi[1],hi[2]),'dark',.005,0,skip='z')
def mirror(k,side):
    """a tall mirror on two brass arms at the front corner of the cab"""
    x=side;p=A([x*1.205,-.36,1.78]);box(k,(x*1.185,-.395,1.60),(x*1.255,-.355,1.96),'brass',.014,2);box(k,(x*1.192,-.401,1.615),(x*1.248,-.396,1.945),'chrome',.002,0)
    for z in (1.66,1.90): pipe(k,[(x*.99,-.40,z-.03),(x*1.12,-.36,z),(x*1.20,-.37,z)],.011,'dark',5,0)
def stack(k,x,y,z0,z1,r=.055):
    """an exhaust stack: riveted heat shield below, pointed crown above"""
    turn(k,(x,y,z0),(0,0,1),[(r*.8,0),(r,.02),(r,z1-z0-.42),(r*1.30,z1-z0-.40),(r*1.30,z1-z0-.35),(r*.95,z1-z0-.33),(r*.95,z1-z0-.10),(r*1.35,z1-z0),(r*1.05,z1-z0-.01)] if k.lod<2 else [(r,0),(r,z1-z0)],9,'chrome')
    turn(k,(x,y,z0+.35),(0,0,1),[(r*1.05,0),(r*1.38,.02),(r*1.38,.86),(r*1.05,.88)],9,'brass',keep=1)
    for z in (.44,.78,1.13): turn(k,(x,y,z0+z),(0,0,1),[(r*1.38,-.012),(r*1.5,-.006),(r*1.5,.006),(r*1.38,.012)],9,'dark',keep=0)

def grille(k,y,w,zb,zs,rise):
    """a pointed radiator with brass bars and a crystal in its crest"""
    ax,az=arch(w,rise,9);out=[(w,y,zb),(w,y,(zb+zs)/2)]+[(a,y,zs+h) for a,h in zip(ax,az)];out+=[(-p[0],p[1],p[2]) for p in out[::-1][1:]];n=len(out)
    put(k,out+[(0,y,(zb+zs+rise)/2)],[(i,(i+1)%n,n) for i in range(n)],[(0,1,0)]*(n+1),'dark')
    ring=A(out)+[0,.004,0]
    if k.lod<2: bead(k,ring,(0,1,0),.075,.052,'brass',2,close=True)
    if k.lod==0: c=A([0,0,(zb+zs)/2]);bead(k,(ring-c)*[1.17,1,1.10]+c+[0,-.006,0],(0,1,0),.030,.026,'chrome',0)
    for x in np.linspace(-w,w,13 if k.lod==0 else 6)[1:-1]:
        t=zs+np.interp(abs(x),ax[::-1],az[::-1]);bead(k,line((x,y,zb),(x,y+.004,t-.01),2),(0,1,0),.020 if k.lod==0 else .05,.034,'brass' if k.lod==0 else 'chrome',1,raw=True)
    for z in ((zb+zs)/2-.03,zs): bead(k,line((-w,y+.022,z),(w,y+.022,z),2),(0,1,0),.030,.022,'chrome',0,raw=True)
    turn(k,(0,y+.040,zs+.055),(0,1,0),[(.085,0),(.080,.020),(.062,.026),(.050,.016)],12,'brass',keep=0);turn(k,(0,y+.055,zs+.055),(0,1,0),[(.048,0),(.030,.030),(.0,.042)],6,'glow',smooth=False,keep=1)

# ---------------------------------------------------------------- the cab: y = 0 is the front plane, the back wall stands at -2.05
CAB=[(.50,1.00,-.06,-2.05,.42,.12,3.0,3.,2),(.64,1.05,-.01,-2.05,.44,.12,3.0,3.,1),(.84,1.075,.0,-2.05,.45,.12,3.0,3.,0),(1.02,1.09,-.005,-2.05,.45,.12,2.9,3.,1),(1.20,1.10,-.02,-2.05,.45,.12,2.8,3.,0),
 (1.35,1.10,-.05,-2.05,.45,.12,2.7,3.,2),(1.43,1.093,-.10,-2.05,.45,.12,2.7,3.,2),(1.75,1.06,-.23,-2.05,.47,.12,2.6,3.,0),(2.06,1.01,-.37,-2.05,.49,.13,2.5,3.,2),(2.14,.985,-.42,-2.05,.49,.15,2.5,2.8,1),
 (2.25,.92,-.53,-2.03,.50,.20,2.4,2.6,0),(2.35,.80,-.70,-1.97,.46,.26,2.3,2.4,2),(2.42,.56,-.94,-1.80,.34,.26,2.2,2.2,0),(2.45,.0,-1.18,-1.50,.02,.02,2.,2.,2)]
CABST=[('b',0,2),('b',.5,1),('b',1,2),('s',-1.62,1),('s',-1.54,2),('s',-1.09,0),('s',-.64,2),('s',-.56,1),('f',0,1),('f',.15,0),('f',.30,2),('f',.48,0),('f',.66,1),('f',.83,0),('f',.994,2),('f',1,2)]
def cabdrum(k): return Drum(k,CAB,CABST,1.35)
def cabpick(z,q,u):
    if 1.43<z<2.06 and (q=='s' and -1.54<u<-.64 or q=='f' and .30<u<.994): return 'glass'
    return 'paint'
isdoor=lambda z,q,u:1.02<z<2.14 and q=='s' and -1.62<u<-.56
def cab(k):
    D=cabdrum(k);far=k.lod==2
    D.put(k,lambda z,q,u,x:None if isdoor(z,q,u) and not far else cabpick(z,q,u));D.lid(k,0,'dark',False)
    if not far: D.put(k,lambda z,q,u,x:'leather' if z>.84 and cabpick(z,q,u)=='paint' and not isdoor(z,q,u) else None,-.035,True)
    if k.lod==0: D.put(k,lambda z,q,u,x:'dark' if 1.02<z<2.14 and (q=='s' and -1.75<u<-1.62) else None,-.02)
    # window frames, belt and foot lines
    wind=[(1.43,'f',u) for u in (.30,.42,.55,.68,.80,.90,.97,.994)]+[(z,'f',.994) for z in (1.60,1.83)]+[(2.06,'f',u) for u in (.994,.97,.90,.80,.68,.55,.42,.30)]+[(z,'f',.30) for z in (1.85,1.63)]
    D.trim(k,wind,.040,.022,'brass',1,close=True)
    for z,sl,w in ((1.352,'brass',.034),(1.02,'chrome',.022)):
        for a in ([(z,'b',1.),(z,'s',-1.78),(z,'s',-1.625)],[(z,'s',-.555),(z,'f',0.),(z,'f',.10),(z,'f',.22),(z,'f',.36),(z,'f',.52),(z,'f',.70)]+([(z,'f',.86),(z,'f',1.)] if z>1.3 else [])): D.trim(k,a,w,.016,sl,1)
    if not far:
        for u in (-1.62,-.56): D.trim(k,[(z,'s',u) for z in (1.02,1.35,1.75,2.14)],.012,.003,'dark',0)
        D.trim(k,[(2.14,'s',u) for u in (-1.62,-1.1,-.56)],.012,.003,'dark',0)
        rivets(k,[D.at(z,'s',-1.79,.0,x) for x in (1,-1) for z in np.arange(1.10,2.12,.145)],[(x,0,0) for x in (1,-1) for z in np.arange(1.10,2.12,.145)],.014,'brass')
    grille(k,.010,.41,.64,1.02,.30)
    turn(k,(0,-.045,1.375),(0,.12,1),[(.050,-.02),(.046,.02),(.022,.045)],8,'brass',keep=0);gem(k,(0,-.040,1.41),(0,-.010,1.62),.030,tip=.10,keep=1)
    # fenders with their lamps, steps, a caged spare crystal behind each
    fender(k,.945,.53,[(-1.50,.05,.62),(-1.33,.155,.84),(-1.06,.235,1.02),(-.78,.262,1.08),(-.46,.250,1.05),(-.20,.215,.96),(-.07,.150,.82)])
    both(lambda x:lamp(k,(x*.905,.015,.905),.145))
    both(lambda x:turn(k,(x*.905,-.05,1.075),(0,.3,1),[(.030,-.03),(.030,.0),(.012,.03),(.0,.10)],6,'brass',keep=0))
    both(lambda x:(box(k,(x*.98,-2.04,.47),(x*1.19,-1.56,.51),'steel',.008,1),box(k,(x*1.17,-2.04,.44),(x*1.195,-1.56,.535),'brass',.006,0)))
    both(lambda x:canister(k,(x*1.075,-1.80,.70),L=.44,r=.085)) if k.lod<2 else None
    # bumper: a dark beam with brass ends and a small prow
    box(k,(-1.08,.0,.37),(1.08,.105,.59),'dark',.022);both(lambda x:box(k,(x*1.02,-.03,.355),(x*1.185,.118,.605),'brass',.020,1))
    box(k,(-.13,.06,.345),(.13,.135,.615),'brass',.03,0);bead(k,line((-1.0,.105,.48),(1.0,.105,.48),2),(0,1,0),.045,.012,'chrome',0,raw=True);rivets(k,[(x,.105,z) for x in (-.9,-.72,-.54,-.36,.36,.54,.72,.9) for z in (.41,.55)],(0,1,0),.013,'chrome')
    for x in (-1.10,0,1.10): turn(k,(x,.12 if x else .137,.48),(0,1,0),[(.085,0),(.080,.008),(.0,.058)],4,'brass',smooth=False,keep=0,)
    # sun visor, roof lamps, two horns
    us=[.10,.24,.40,.58,.78,1.]
    for x in (1,-1):
        V=A([[D.at(2.125,'f',u,-.01,x) for u in us],[D.at(2.115,'f',u,.10,x)+[0,0,-.005] for u in us],[D.at(2.10,'f',u,.19,x)+[0,0,-.035] for u in us]]);sheet(k,V,'paint',(0,.2,1.),1,'dark');bead(k,V[2],(0,.4,1),.022,.016,'brass',0,raw=True)
    for u,x in ((1.,1),(.80,1),(.80,-1),(.56,1),(.56,-1)): marker(k,D.at(2.30,'f',u,.02,x),(0,1,.12),.034)
    if k.lod<2:
        for x in (-.30,.30): turn(k,(x,-1.52,2.53),(0,1,0),[(.030,-.05),(.034,0),(.016,.03),(.017,.28),(.030,.40),(.062,.47),(.056,.468)],8,'brass',keep=1);k.tube([(x,-1.45,2.44),(x,-1.45,2.53)],.012,4,'dark',cap=False,rnd=.5,keep=0)
        both(lambda x:mirror(k,x))
    # inside
    if far: return
    box(k,(-1.02,-1.98,.86),(1.02,-.12,.90),'dark',0,1,skip='xXyYz');box(k,(-1.0,-1.50,.98),(1.0,-.99,1.22),'leather',.05,1,skip='z');box(k,(-1.0,-.055,0),(1.0,.055,.66),'leather',.05,1,M=turnz(9,(0,-1.53,1.21),'x'));box(k,(-1.0,-.58,1.18),(1.0,-.27,1.40),'dark',.04,1,skip='z')
    if k.lod==0:
        for x in (-.86,-.72,-.58): turn(k,(x,-.582,1.325),(0,-1,0),[(.048,0),(.048,.008),(.040,.010),(.0,.006)],10,'brass',keep=0)
        c=A([-.72,-.82,1.60]);n=unit(A([0,-.82,.57]));u=A([1.,0,0]);v=np.cross(n,u);k.tube([c+(u*math.cos(t)+v*math.sin(t))*.20 for t in np.linspace(0,2*math.pi,15)],.014,4,'dark',cap=False,rnd=.5,keep=0);k.tube([c-u*.19,c+u*.19],.010,4,'brass',rnd=.5,keep=0);k.tube([c,c-n*.42],.020,5,'brass',rnd=.5,keep=0)
def cabdoor(k):
    D=Drum(k,CAB,CABST,1.35);S=(1,);D.put(k,lambda z,q,u,x:cabpick(z,q,u) if isdoor(z,q,u) else None,sides=S);D.put(k,lambda z,q,u,x:'leather' if isdoor(z,q,u) and cabpick(z,q,u)=='paint' else None,-.035,True,S)
    fr=[(1.43,'s',u) for u in (-1.52,-1.3,-.9,-.66)]+[(z,'s',-.64) for z in (1.46,1.75,2.02)]+[(2.06,'s',u) for u in (-.68,-1.1,-1.48)]+[(z,'s',-1.54) for z in (2.0,1.75,1.48)];D.trim(k,fr,.036,.020,'brass',1,S,True)
    D.trim(k,[(1.352,'s',u) for u in (-1.61,-1.1,-.57)],.034,.016,'brass',1,S);D.trim(k,[(1.025,'s',u) for u in (-1.61,-1.1,-.57)],.022,.012,'chrome',1,S)
    k.tube([D.at(1.265,'s',u,o) for u,o in ((-1.53,.0),(-1.52,.035),(-1.38,.042),(-1.27,.035),(-1.26,.0))],.011,5,'brass',rnd=.5);k.tube([D.at(1.50+.0,'s',-1.57,.0),D.at(1.55,'s',-1.57,.04),D.at(1.95,'s',-1.57,.04),D.at(2.0,'s',-1.57,.0)],.010,5,'chrome',rnd=.5)
    c=[(1.10,'s',-1.52),(1.10,'s',-.66),(1.24,'s',-.66),(1.24,'s',-1.52)];D.trim(k,c,.016,.008,'paint',1,S,True)

# ---------------------------------------------------------------- the load: y = 0 is the back of the truck, 5.40 the front of the box; below .62 the chassis
def chassis(k):
    both(lambda x:box(k,(x*.36,.05,.44),(x*.50,7.25,.61),'dark',.01,2,skip='yY'))
    for y in (.35,1.55,3.25,5.0) if k.lod==0 else (): box(k,(-.36,y,.47),(.36,y+.10,.58),'dark',0,0,skip='xXZ')
    for x in (1,-1):                                                                                      # the engine: a long crystal in brass rings on each side
        a,b=A([x*.90,3.12,.455]),A([x*.90,5.22,.455]);gem(k,a,b,.098,seg=6,tip=.24)
        for y in ((3.24,3.90,4.50,5.10) if k.lod==0 else (3.3,5.04) if k.lod==1 else ()): turn(k,(x*.90,y-.035,.455),(0,1,0),[(.092,0),(.135,.006),(.135,.064),(.092,.07)],10,'brass',keep=1)
        for i in range(4): e=math.pi/4+i*math.pi/2;k.tube([(x*.90+math.cos(e)*.128,3.20,.455+math.sin(e)*.128),(x*.90+math.cos(e)*.128,5.14,.455+math.sin(e)*.128)],.010,4,'steel',cap=False,rnd=.5,keep=0)
        for y in (3.02,5.20): box(k,(x*.74,y,.33),(x*1.06,y+.11,.60),'steel',.016,1)
        k.tube([(x*1.165,2.98,.60),(x*1.165,3.02,.45),(x*1.165,5.28,.45),(x*1.165,5.32,.60)],.017,5,'dark',rnd=.5,keep=1)
        box(k,(x*.88,.42,.36),(x*1.165,1.50,.60),'steel',.016,1)
        if k.lod==0:
            for y in (.68,1.24): box(k,(x*1.16,y-.03,.47),(x*1.182,y+.03,.55),'brass',.005,0)
            bead(k,line((x*1.165,.46,.575),(x*1.165,1.46,.575),2),(x,0,0),.02,.012,'brass',0,raw=True)
        box(k,(x*.80,1.66,.30),(x*1.18,1.675,.64),'dark',.002,1)
        lamp(k,(x*.93,-.105,.515),.074,'brass',(0,-1,0),1,.05)
    box(k,(-1.08,-.10,.42),(1.08,.0,.61),'dark',.018);both(lambda x:box(k,(x*1.05,-.115,.405),(x*1.19,.02,.625),'brass',.018,1));box(k,(-.26,-.112,.455),(.26,-.098,.575),'chrome',.004,0)
def deflector(k,slot='paint'):
    """the wind shield over the cab roof with a pointed crest"""
    n=6;Y=np.interp(np.linspace(0,1,n),[0,.35,.7,1],[5.38,5.74,6.08,6.38]);Z=np.interp(np.linspace(0,1,n),[0,.35,.7,1],[3.03,2.93,2.72,2.46]);xs=np.linspace(-1,1,9)
    P=A([[(x*(1.04-.16*i/(n-1)),Y[i]-.10*abs(x)**3,Z[i]-.10*abs(x)**4*(i/(n-1))+.075*(1-x*x)*(1-i/(n-1))**2) for x in xs] for i in range(n)]);sheet(k,thin(P,k),slot,(0,.6,1.),1)
    for x in (0,-1): e=P[:,x];q=np.stack([e,e*[1,0,0]+[0,5.38,0]+e*[0,0,1]],1);sheet(k,thin(q,k),slot,(1 if x else -1,0,0),1);bead(k,e,(1 if x else -1,0,.5),.03,.018,'brass',1)
    bead(k,P[-1],(0,1,.3),.03,.02,'brass',1);bead(k,P[:,4],(0,.6,1),.035,.022,'brass',0)
    for x in (-.55,0,.55): marker(k,(x,6.10-.10*abs(x),2.735),(0,1,.35),.034,0)
def medal(k,c,d,r):
    """a brass medallion with a cut crystal in a pointed star"""
    c,d=A(c,float),unit(A(d,float));turn(k,c,d,[(r,0),(r*.97,.022),(r*.84,.026),(r*.80,.010),(.0,.010)],18 if k.lod==0 else 14,'brass',keep=1);u=unit(np.cross([0,0,1.],d));w=A([0,0,1.])
    if k.lod==0:
        for i in range(8): a=i*math.pi/4;e=u*math.cos(a)+w*math.sin(a);f=u*-math.sin(a)+w*math.cos(a);L=r*(.76 if i%2==0 else .5);p=c+d*.012;V=A([p+e*L,p+f*r*.10+e*r*.12,p+d*.03+e*r*.14,p-f*r*.10+e*r*.12]);put(k,V,[(0,1,2),(0,2,3)],[d+f*.6,d+f*.6,d,d-f*.6],'chrome')
        turn(k,c+d*.03,d,[(r*.20,0),(r*.17,.025),(.0,.05)],6,'glow',smooth=False,keep=0)
def archpanel(k,o,u,n,w,z0,z1,rise,fill='accent',edge='brass',bw=.045):
    """a pointed arch on a flat wall: o middle point of the wall at height 0, u along, n outwards"""
    o,u,n=A(o,float),A(u,float),A(n,float);ax,az=arch(w,rise,(8,5,3)[k.lod]);P=[(w,z0),(w,(z0+z1-rise)/2)]+[(a,z1-rise+h) for a,h in zip(ax,az)];P=P+[(-a,z) for a,z in P[::-1][1:]];Q=A([o+u*a+A([0,0,z]) for a,z in P]);m=len(Q)
    if fill: put(k,np.concatenate([Q+n*.005,[o+A([0,0,(z0+z1)/2])+n*.005]]),[(i,(i+1)%m,m) for i in range(m)],[n]*(m+1),fill,2)
    if edge: bead(k,Q,n,bw,.024,edge,0 if fill else 1,close=True)
def tracery(k,o,u,n,w,z0,zs,z1):
    """stone-window bars inside a pointed panel: a middle bar that splits, and a small ring in the point"""
    if k.lod: return
    o,u,n=A(o,float),A(u,float),A(n,float);P=lambda a,z:o+u*a+A([0,0,z]);ax,az=arch(w/2,(z1-zs)*.62,6);bead(k,[P(0,z0),P(0,(z0+zs)/2),P(0,zs)],n,.034,.016,'brass',0)
    for g in (1,-1): bead(k,[P(g*w/2-g*a,zs+h) for a,h in zip(ax,az)][::1]+[P(g*w/2+g*a,zs+h) for a,h in zip(ax,az)][::-1][1:],n,.026,.014,'brass',0)
    c=zs+(z1-zs)*.60;bead(k,[P(math.cos(i*math.pi/5)*w*.17,c+math.sin(i*math.pi/5)*w*.17) for i in range(10)],n,.024,.014,'brass',0,close=True)
def near(c,far=.36):
    """grid lines: close beside every post, wide in the open field"""
    r=[c[0]]
    for a,b in zip(c[:-1],c[1:]): r+=[a+.055,a+.13,a+far,(a+b)/2,b-far,b-.13,b-.055,b]
    return r
DENTS=[(.62,1.02,.20,.016),(1.95,.90,.15,.012),(3.36,2.55,.24,.014),(4.75,1.10,.26,.018),(2.35,2.72,.14,.010),(.40,2.45,.22,.012)]
def wall(k,x,yl,zl,slot,bulge=.010,keep=2):
    """a long side of sheet metal between posts: never quite flat, with a few knocks"""
    if k.lod: yl=[yl[0],(yl[0]+yl[-1])/2,yl[-1]] if k.lod==1 else [yl[0],yl[-1]];zl=[zl[0],zl[0]+.16,zl[-1]-.16,zl[-1]] if k.lod==1 else [zl[0],zl[-1]]
    yl,zl=A(yl),A(zl);P=A([[(x,y,z) for z in zl] for y in yl]);s=np.sign(x)
    if k.lod==0:
        q=P.reshape(-1,3);d=fbm(q+[3*x,0,0],1.3,3,9)*.007+bulge*np.abs(np.sin((q[:,1]-POST[0])/1.3225*math.pi))*np.sin(np.clip((q[:,2]-zl[0])/(zl[-1]-zl[0]),0,1)*math.pi)
        for y,z,r,h in DENTS: y=y if s>0 else 5.4-y;d-=h*np.exp(-((q[:,1]-y)**2+(q[:,2]-z)**2)/(r*r))
        P=(q+np.outer(d,[s,0,0])).reshape(P.shape)
    sheet(k,P,slot,(s,0,0),keep)
POST=[.055,1.37,2.70,4.03,5.345]
def boxload(k):
    chassis(k);zb,zt=.74,2.98
    box(k,(-1.2,0,.62),(1.2,5.4,.76),'steel',.014)
    for x in (1,-1):
        wall(k,x*1.155,near(POST),[zb,.80,.91,1.18,1.55,1.95,2.35,2.68,2.86,2.93,zt],'paint')
        for y in POST:
            for lo,hi in (((zb,1.17),(1.65,zt)) if y==POST[2] else ((zb,zt),)): bead(k,line((x*1.155,y,lo),(x*1.155,y,hi),2),(x,0,0),.105,.040,'steel',2 if y in (POST[0],POST[-1]) else 1,raw=True)
        box(k,(x*1.10,0,2.955),(x*1.2,5.4,3.055),'steel',.014);bead(k,line((x*1.2,.05,3.005),(x*1.2,5.35,3.005),2),(x,0,0),.03,.014,'brass',1,raw=True);bead(k,line((x*1.2,.05,.69),(x*1.2,5.35,.69),2),(x,0,0),.03,.014,'brass',1,raw=True)
        for y0,y1 in ((0,1),(3,4)): archpanel(k,(x*1.158,(POST[y0]+POST[y1])/2,0),(0,1,0),(x,0,0),.46,.98,2.74,.62);tracery(k,(x*1.166,(POST[y0]+POST[y1])/2,0),(0,1,0),(x,0,0),.46,.98,2.12,2.74)
        medal(k,(x*1.158,2.70+.0,2.22),(x,0,0),.40)
        bead(k,A([(x*1.158,1.56,1.18),(x*1.158,3.84,1.18),(x*1.158,3.84,1.64),(x*1.158,1.56,1.64)]),(x,0,0),.035,.018,'brass',1,close=True)
        put(k,[(x*1.170,1.56,1.18),(x*1.170,3.84,1.18),(x*1.170,3.84,1.64),(x*1.170,1.56,1.64)],[(0,1,2,3)],[(x,0,0)]*4,'dark',1)
        rivets(k,[(x*1.195,y,z) for y in POST for z in np.linspace(.90,2.86,8)],(x,0,0),.017,'steel');rivets(k,[(x*1.155,y,2.90) for y in np.linspace(.25,5.15,17)],(x,0,0),.012,'paint')
    R=A([[(u*1.13,y,3.03+.075*(1-u*u)) for u in np.linspace(-1,1,7 if k.lod==0 else 3)] for y in np.linspace(.02,5.38,8 if k.lod==0 else 2)]);sheet(k,R,'paint',(0,0,1.))
    for y in np.linspace(.35,5.05,6): bead(k,[(u*1.12,y,3.03+.075*(1-u*u)) for u in np.linspace(-1,1,7)],(0,0,1),.07,.022,'steel',0)
    if k.lod<2:
        for x in (1,-1):
            for y in (0,5.4):
                for z in (.62,3.06): box(k,(x*1.10,y-(.012 if y==0 else .12),z-(.012 if z<1 else .13)),(x*1.212,y+(.12 if y==0 else .012),z+(.15 if z<1 else .012)),'brass',.016,1)
    sheet(k,A([[(x,5.40,z) for z in (zb,2.0,zt)] for x in (-1.15,0,1.15)]),'paint',(0,1.,0));deflector(k)
    # back doors: one big pointed arch over both leaves, bars, hinges
    sheet(k,A([[(x,-.0,z) for z in ([zb,.80,.90,1.3,1.8,2.3,2.7,2.86,2.93,zt] if k.lod==0 else [zb,zt])] for x in ([-1.15,-1.09,-1.0,-.6,-.12,0,.12,.6,1.0,1.09,1.15] if k.lod==0 else [-1.15,1.15])]),'paint',(0,-1.,0));box(k,(-1.2,-.02,2.93),(1.2,.05,3.05),'steel',.012,1)
    archpanel(k,(0,-.002,0),(1,0,0),(0,-1,0),.92,.92,2.80,.80,'accent','brass',.055);bead(k,line((0,-.004,zb),(0,-.004,2.93),2),(0,-1,0),.05,.016,'steel',1,raw=True)
    if k.lod<2:
        for x in (-.52,-.16,.16,.52):
            k.tube([(x,-.045,.70),(x,-.045,2.98)],.016,5,'chrome',cap=False,rnd=.5,keep=1)
            for z in (.86,1.86,2.86): box(k,(x-.035,-.062,z-.03),(x+.035,-.0,z+.03),'dark',.006,0,skip='Y')
        both(lambda x:box(k,(x*.18,-.066,1.42),(x*.46,-.046,1.47),'brass',.006,0))
        both(lambda x:[box(k,(x*.98,-.035,z-.035),(x*1.19,-.0,z+.035),'brass',.008,0,skip='Y') for z in (1.0,1.85,2.7)])
    roll(k,(-.62,4.40,3.215),(.62,4.40,3.215),.105);canister(k,(0,3.75,3.20),(1,0,0),.90,.10) if k.lod<2 else None
def canvas_at(y,s,H0=1.40,zs=2.30,zt=3.13,hw=1.175,bays=5,L=5.38):
    """the tarp: s runs from the hem over the top to the other hem (0..1); it sags between the hoops and pleats at the hem"""
    t=abs(2*s-1);sg=1 if s>=.5 else -1;up=zs-H0;arcl=hw*1.42;tot=up+arcl
    d=t*tot
    if d>arcl: x,z=hw,zs-(d-arcl);nx,nz=1.,0.
    else: a=d/arcl*math.pi/2;e=2/2.7;x,z=hw*math.sin(a)**e,zs+(zt-zs)*math.cos(a)**e;nx,nz=math.sin(a),math.cos(a)
    b=(y/L*bays)%1.;sag=math.sin(math.pi*b)**2*(.045 if d<arcl else .030);hem=max(0,1-(z-H0)/.55) if d>arcl else 0
    fold=.016*hem*math.sin(y*31+3*sg)+.010*math.sin(y*9+z*5+sg);return A([sg*(x-nx*sag+nx*fold),y,z-nz*sag+nz*.006*math.sin(y*13+x*6)])
def tarpload(k):
    chassis(k);L=5.38;box(k,(-1.2,0,.62),(1.2,5.4,.78),'steel',.014);box(k,(-1.16,.03,.775),(1.16,5.37,.79),'leather',0,1,skip='xXyYz')
    for x in (1,-1):
        bead(k,line((x*1.2,.05,.70),(x*1.2,5.35,.70),2),(x,0,0),.035,.014,'brass',1,raw=True)
        if k.lod==0:
            for z in (.83,1.04,1.25): box(k,(x*1.13,.04,z),(x*1.175,5.36,z+.185),'leather',.010,0)
        else: box(k,(x*1.13,.04,.80),(x*1.175,5.36,1.44),'leather',0,2,skip='z')
        for y in np.linspace(.06,5.34,6 if k.lod==0 else 3): box(k,(x*1.17,y-.045,.66),(x*1.205,y+.045,1.47),'steel',.008,1)
        rivets(k,[(x*1.205,y,z) for y in np.linspace(.06,5.34,6) for z in (.92,1.13,1.34)],(x,0,0),.016,'brass')
    ny,ns=(31,19) if k.lod==0 else (11,11) if k.lod==1 else (4,7);G=A([[canvas_at(y,s) for s in np.linspace(0,1,ns)] for y in np.linspace(.0,L,ny)]);sheet(k,G,'canvas',(0,2.7,1.2),2)
    if k.lod==0:                                                                                           # hem rope, zigzag to the hooks, two broad straps with ratchets
        for sg in (0,1):
            x=1 if sg else -1;ys=np.linspace(.05,5.33,34);k.tube([canvas_at(y,sg)+[x*.012,0,(.05 if i%2 else -.12)] for i,y in enumerate(ys)],.0085,3,'leather',cap=False,rnd=.5,keep=0)
    for y in (1.62,3.76):
        q=np.linspace(.02,.98,19);S=A([canvas_at(y,s) for s in q]);n=unit(np.stack([S[:,0]*.9,S[:,0]*0,(S[:,2]-2.15)*(np.abs(2*q-1)<.72)+.001],1));bead(k,S+n*.006,n,.075,.012,'dark',1)
        for x in (1,-1): box(k,(x*1.17,y-.055,1.52),(x*1.225,y+.055,1.68),'brass',.010,1);bead(k,line((x*1.18,y,1.54),(x*1.21,y,.72),2),(x,0,0),.06,.008,'dark',1,raw=True)
    # both ends: the canvas is gathered to a pointed opening, crates behind it
    for y,d in ((.0,-1),(L,1)):
        s=np.linspace(0,1,ns);O=A([canvas_at(y,q) for q in s]);w=.50 if d<0 else .02;ax,az=arch(.55,.75,ns//2+1);I=[]
        for i,q in enumerate(s):
            j=abs(i-ns//2);hx=ax[::-1][j] if d<0 else .02*j/ns;hz=1.72+az[::-1][j] if d<0 else 2.2-j*.05
            if d<0 and abs(O[i,2])<2.31: hz=np.interp(O[i,2],[1.40,2.31],[1.40,1.80]);hx=.55+.06*(1.8-hz)
            I.append((np.sign(q-.5)*hx,y+d*.0,hz))
        I=A(I);M=O*.5+I*.5+A([[0,d*(.02+.02*math.sin(i*2.1)),0] for i in range(ns)]);sheet(k,A([O,M,I]),'canvas',(0,float(d),0),2 if d<0 else 2)
        if d<0: bead(k,I,(0,-1,0),.05,.018,'leather',1)
    if k.lod<2:
        sheet(k,A([[(x,.95,z) for z in (.8,2.6)] for x in (-1.1,1.1)]),'dark',(0,-1.,0),1);crate(k,(-.95,.12,.79),(-.30,.80,1.42),keep=1);crate(k,(-.22,.16,.79),(.42,.76,1.30),keep=1);crate(k,(.48,.10,.79),(1.02,.70,1.52),keep=1);crate(k,(-.62,.22,1.42),(-.08,.78,1.86),keep=1);roll(k,(.0,.45,1.42),(.46,.45,1.42),.12,keep=1);canister(k,(.80,.38,1.62),(1,0,0),.5,.09)
        box(k,(-1.17,-.02,.80),(1.17,.03,1.36),'leather',.012,1);[box(k,(x-.03,-.035,.70),(x+.03,.0,1.38),'steel',.006,0) for x in (-1.0,-.35,.35,1.0)];both(lambda x:box(k,(x*1.10,-.04,1.22),(x*1.20,.04,1.34),'brass',.010,0))
    if k.lod<2: both(lambda x:lantern(k,(x*1.13,5.48,1.92),1.15,x))
    for z in (2.18,2.40,2.62) if k.lod==0 else (): box(k,(-1.06,5.40,z),(1.06,5.45,z+.19),'leather',.010,0)
    if k.lod<2: both(lambda x:box(k,(x*.62,5.39,1.5),(x*.72,5.475,2.86),'steel',.008,1));box(k,(-1.08,5.385,2.17),(1.08,5.47,2.21),'brass',.008,1)
def vaultload(k):
    chassis(k);zb,zt=.62,3.10
    box(k,(-1.15,.02,zb),(1.15,5.38,zt),'paint',.09)
    for x in (1,-1):
        for i,(y0,y1) in enumerate(((.12,1.72),(1.90,3.50),(3.68,5.28))):
            box(k,(x*1.13,y0,.80),(x*1.178,y1,2.88),'paint',.030,1)
            if k.lod==0: wall(k,x*1.1805,[y0+.035,y0+.10,y0+.2,y0+.5,(y0+y1)/2,y1-.5,y1-.2,y1-.10,y1-.035],[.835,.90,1.0,1.35,1.85,2.35,2.68,2.78,2.845],'paint',.004)
            rivets(k,[(x*1.178,y,z) for y in (y0+.09,y1-.09) for z in np.linspace(.92,2.76,7)]+[(x*1.178,y,z) for y in np.linspace(y0+.36,y1-.36,4) for z in (.90,2.78)],(x,0,0),.024,'steel')
        for y in (.05,1.81,3.59,5.35): bead(k,line((x*1.150,y,zb+.02),(x*1.150,y,zt-.06),2),(x,0,0),.13,.058,'steel',1,raw=True)
        for z in (.70,2.99): bead(k,line((x*1.150,.03,z),(x*1.150,5.37,z),2),(x,0,0),.12,.062,'brass',1,raw=True)
        for y in (.92,4.48):                                                                              # gun ports
            turn(k,(x*1.176,y,2.18),(x,0,0),[(.135,0),(.130,.022),(.085,.026),(.070,.004)],12,'brass',keep=1);turn(k,(x*1.178,y,2.18),(x,0,0),[(.072,.002),(.0,.002)],8,'dark',keep=1);box(k,(x*1.18,y-.075,2.165),(x*1.205,y+.075,2.195),'steel',.005,0)
        medal(k,(x*1.176,2.70,1.98),(x,0,0),.42);bead(k,A([(x*1.18,2.02,1.12),(x*1.18,3.38,1.12),(x*1.18,3.38,1.42),(x*1.18,2.02,1.42)]),(x,0,0),.03,.014,'brass',0,close=True)
    both(lambda x:(box(k,(x*.10,5.37,2.50),(x*1.04,5.415,3.0),'steel',.02,1),lantern(k,(x*.98,5.52,2.80),1.1,x)));rivets(k,[(x*g,5.415,z) for x in (1,-1) for g in (.18,.57,.96) for z in (2.57,2.93)],(0,1,0),.024,'brass')
    for y in (.9,2.7,4.5): bead(k,[(-1.08,y,zt),(1.08,y,zt)],(0,0,1),.16,.03,'steel',1,raw=True)
    turn(k,(0,3.55,zt),(0,0,1),[(.42,0),(.42,.06),(.36,.085),(.0,.10)],14,'steel',keep=1);turn(k,(0,3.55,zt+.09),(0,0,1),[(.13,0),(.13,.03),(.0,.05)],10,'brass',keep=0);roll(k,(-.5,1.75,zt+.10),(.5,1.75,zt+.10),.09,keep=1)
    # the round vault door
    y=.0;box(k,(-1.05,-.012,.74),(1.05,.05,2.98),'steel',.02,1);turn(k,(0,-.01,1.88),(0,-1,0),[(.86,0),(.86,.028),(.78,.040),(.76,.020)],24,'brass',keep=1);turn(k,(0,-.01,1.88),(0,-1,0),[(.76,.012),(.74,.055),(.40,.075),(.36,.060),(.0,.062)] if k.lod==0 else [(.76,.012),(.72,.055),(.0,.07)],24,'steel')
    if k.lod==0:
        for i in range(10): a=i*math.pi/5;e=A([math.cos(a),0,math.sin(a)]);turn(k,A([0,-.055,1.88])+e*.60,(0,-1,0),[(.055,0),(.050,.022),(.0,.032)],7,'brass',keep=0)
        for i in range(5): a=i*math.pi*2/5+.3;e=A([math.cos(a),0,math.sin(a)]);k.tube([A([0,-.115,1.88])+e*.03,A([0,-.115,1.88])+e*.27],.013,4,'brass',cap=False,rnd=.5,keep=0)
        k.tube([(math.cos(t)*.27,-.115,1.88+math.sin(t)*.27) for t in np.linspace(0,2*math.pi,17)],.017,5,'brass',cap=False,rnd=.5,keep=0);turn(k,(0,-.065,1.88),(0,-1,0),[(.06,0),(.05,.05),(.0,.065)],8,'brass',keep=0)
        rivets(k,[(x,-.014,z) for x in (-.97,.97) for z in np.linspace(.84,2.88,8)]+[(x,-.014,z) for z in (.84,2.88) for x in (-.65,-.32,0,.32,.65)],(0,-1,0),.024,'brass')
    both(lambda x:[box(k,(x*.80,-.05,z-.09),(x*1.02,-.005,z+.09),'brass',.012,1,skip='Y') for z in (1.35,2.41)]);marker(k,(0,-.03,2.90),(0,-1,0),.05,0)

# ---------------------------------------------------------------- the coach: y = 0 is the middle, the front stands at 5.5
BUS=[(.42,1.13,5.40,-5.42,.80,.40,3.0,3.2,2),(.62,1.22,5.50,-5.50,.85,.42,3.0,3.2,1),(.90,1.245,5.53,-5.52,.87,.42,3.0,3.2,0),(1.22,1.25,5.51,-5.52,.88,.42,2.9,3.2,1),(1.32,1.245,5.47,-5.51,.88,.42,2.8,3.2,2),
 (1.85,1.225,5.35,-5.47,.90,.42,2.7,3.2,0),(2.05,1.215,5.28,-5.45,.90,.42,2.7,3.2,0),(2.46,1.185,5.10,-5.40,.92,.44,2.6,3.0,2),(2.60,1.16,5.01,-5.36,.92,.46,2.6,3.0,0),(2.74,1.10,4.88,-5.28,.90,.50,2.5,2.8,0),
 (2.86,.98,4.66,-5.12,.85,.54,2.4,2.6,1),(2.94,.70,4.30,-4.80,.70,.50,2.2,2.4,2),(2.965,.0,3.6,-4.2,.02,.02,2.,2.,2)]
PIL=[-4.95+1.1*i for i in range(9)];HP=.085
BAYS=[(PIL[i]+HP,PIL[i+1]-HP) for i in range(8)]                                                          # the last one on the right is the door
BUSST=[('b',0,2),('b',.35,2),('b',.7,1),('b',1,2)]+[('s',y,2 if y==BAYS[0][0] else 1) for b in BAYS[:7] for y in b]+[('s',2.835,1),('s',3.28,1),('s',3.32,1),('s',3.765,1),('s',3.935,1),('s',4.50,2),('f',0,1),('f',.18,0),('f',.34,2),('f',.52,0),('f',.70,1),('f',.86,0),('f',.994,2),('f',1,2)]
ENG=(-.95,2.15)
def busglass(k,z,q,u):
    if not 1.32<z<2.46: return False
    if q=='s': return u>BAYS[0][0] if k.lod==2 else any(a<u<b for a,b in BAYS) or 3.935<u<4.50
    return u<.35 if q=='b' else .34<u<.994
busdoor=lambda z,q,u,x:x>0 and q=='s' and 2.835<u<3.765 and .62<z<2.46
def lancet(k,D,y0,y1,side,zb=1.35,zs=2.03,zt=2.46,frame='brass',off=.0,kind='s'):
    """turns a square window hole into a pointed one: two fillets of body colour and a frame"""
    m=(y0+y1)/2;w=(y1-y0)/2;ax,az=arch(w,zt-.035-zs,(6,4,3)[k.lod])
    for g in (1,-1): P=A([[D.at(zs+h,kind,m+g*a,off+.004,side),D.at(zt+.003,kind,m+g*a,off+.004,side)] for a,h in zip(ax,az)]);sheet(k,P,'accent',(side,0,0) if kind=='s' else (0,-1.,0),1)
    r=[(zs+h,m+a) for a,h in zip(ax,az)];path=[(zb,m-w*.02),(zb,y1),((zb+zs)/2,y1)]+r+[(z,2*m-y) for z,y in r[::-1][1:]]+[((zb+zs)/2,y0),(zb,y0)]
    P,N=D.path([(z,kind,y) for z,y in path],off+.003,side);bead(k,P,N,.036,.022,frame,1,close=True)
def bus(k):
    D=Drum(k,BUS,BUSST,1.32);far=k.lod==2
    def pick(z,q,u,x):
        if busdoor(z,q,u,x) and not far: return None
        if z<.62 and q=='s' and ENG[0]<u<ENG[1] and not far: return None
        return 'glass' if busglass(k,z,q,u) else 'accent' if 1.32<z<2.60 else 'paint'
    D.put(k,pick);D.lid(k,0,'dark',False)
    if k.lod==0: D.put(k,lambda z,q,u,x:None if busglass(k,z,q,u) or busdoor(z,q,u,x) or z<.85 else 'leather',-.04,True)
    if k.lod==1:                                                                                          # far away five plain walls are enough
        for x in (1,-1): sheet(k,A([[(x*1.19,y,z) for z in (.85,1.32)] for y in (-5.1,4.9)]),'leather',(-x,0,0))
        sheet(k,A([[(x,-5.2,z) for z in (.85,1.32)] for x in (-1.1,1.1)]),'leather',(0,1.,0));sheet(k,A([[(x,y,2.62) for y in (-5.2,4.8)] for x in (-1.1,1.1)]),'leather',(0,0,-1.))
    if far:                                                                                               # the window posts as flat strips
        for x in (1,-1):
            for y in PIL: sheet(k,A([[D.at(z,'s',y+g*.11,.012,x) for z in (1.32,2.46)] for g in (-1,1)]),'accent',(x,0,0))
            sheet(k,A([[D.at(z,'s',y,.012,x) for z in (2.24,2.46)] for y in (PIL[0],PIL[8])]),'accent',(x,0,0))
    # windows, belts, seams
    for x in (1,-1):
        for i,(a,b) in enumerate(BAYS):
            if i<7 or x<0: lancet(k,D,a,b,x)
    D.trim(k,[(1.35,'s',3.96),(1.35,'s',4.48),(1.75,'s',4.48),(2.10,'s',4.46),(2.42,'s',4.30),(2.42,'s',4.05),(2.2,'s',3.96)],.034,.020,'brass',1,close=True)
    ws=[(1.33,'f',u) for u in (.35,.47,.60,.73,.86,.95,.994)]+[(z,'f',.994) for z in (1.65,2.05)]+[(2.40,'f',u) for u in (.994,.95,.86,.73,.60,.47,.36)]+[(z,'f',.34) for z in (2.05,1.65)];D.trim(k,ws,.044,.024,'brass',1,close=True)
    along=lambda z,a,b:[(z,'s',y) for y in np.linspace(a,b,6)]
    for z,sl,w,h in ((1.262,'brass',.050,.020),(2.545,'brass',.050,.030)):
        for x in (1,-1):
            cut=[(-5.05,2.80),(3.80,4.55)] if x>0 and z<2.4 else [(-5.05,4.55)]
            for i,(a,b) in enumerate(cut): D.trim(k,([(z,'b',u) for u in (0,.3,.6,.85)] if i==0 else [])+along(z,a,b)+([(z,'f',u) for u in (.06,.2,.36,.52,.7,.86,1.)] if i==len(cut)-1 else []),w,h,sl,1,(x,))
    if not far:
        for x in (1,-1):
            for a,b in ((-5.05,-2.95),(-1.36,2.80 if x>0 else 3.88)): D.trim(k,along(.72,a,b),.026,.014,'chrome',1,(x,))
            for y in PIL[1:8]+([] if x>0 else [PIL[8]]):
                if abs(y+2.152)>.75: D.trim(k,[(.74,'s',y),(1.0,'s',y),(1.235,'s',y)],.018,.006,'paint',0,(x,))
            rivets(k,[D.at(z,'s',y,.0,x) for y in PIL[:8]+([] if x>0 else [PIL[8]]) for z in (1.42,2.0)],(x,0,0),.013,'brass')
            rivets(k,[D.at(z,'s',y+g*.05,.0,x) for y in PIL[1:7] if abs(y+2.152)>.75 for g in (1,-1) for z in (.80,1.18)],(x,0,0),.011,'steel')
            medal(k,D.at(.97,'s',.55,.004,x),(x,0,0),.17)
    # the folding door: two leaves with tall pointed glass
    if not far:
        S=(1,);D.put(k,lambda z,q,u,x:None if not busdoor(z,q,u,x) else 'dark' if 3.28<u<3.32 else 'glass' if z>.90 else 'paint',-.045,sides=S);D.put(k,lambda z,q,u,x:'leather' if busdoor(z,q,u,x) and z<.90 else None,-.075,True,S)
        for a,b in ((2.835,3.28),(3.32,3.765)):
            lancet(k,D,a+.045,b-.045,1,.98,2.10,2.42,'brass',-.045)
            P,N=D.path([(z,'s',y) for z,y in ((.66,a+.03),(.66,b-.03),(1.5,b-.03),(2.43,b-.03),(2.43,a+.03),(1.5,a+.03))],-.045);bead(k,P,N,.055,.018,'paint',1,close=True)
        k.tube([D.at(1.05,'s',3.235,-.04),D.at(1.09,'s',3.235,.0),D.at(1.72,'s',3.235,.0),D.at(1.76,'s',3.235,-.04)],.013,5,'brass',rnd=.5,keep=0);k.tube([D.at(1.05,'s',3.365,-.04),D.at(1.09,'s',3.365,.0),D.at(1.72,'s',3.365,.0),D.at(1.76,'s',3.365,-.04)],.013,5,'brass',rnd=.5,keep=0)
        D.trim(k,[(.63,'s',2.82),(1.5,'s',2.815),(2.47,'s',2.82),(2.475,'s',3.3),(2.47,'s',3.78),(1.5,'s',3.785),(.63,'s',3.78)],.05,.026,'brass',1,S)
        box(k,(1.0,2.86,.40),(1.285,3.74,.455),'steel',.010,1);box(k,(1.265,2.86,.395),(1.295,3.74,.46),'brass',.008,0)
    # hoods over the pads, lamps, bumpers, grille
    fender(k,1.03,.55,[(3.90,.06,.68),(4.05,.19,.92),(4.32,.275,1.11),(4.62,.300,1.17),(4.92,.285,1.13),(5.20,.235,1.03),(5.42,.170,.90)]);fender(k,1.03,.55,[(-2.94,.06,.66),(-2.78,.20,.92),(-2.48,.280,1.10),(-2.152,.300,1.15),(-1.82,.280,1.10),(-1.52,.20,.92),(-1.36,.06,.66)])
    both(lambda x:lamp(k,(x*.975,5.50,.87),.145))
    D.trim(k,[(.545,'s',4.55)]+[(.545,'f',u) for u in (.12,.26,.42,.6,.8,1.)],.25,.11,'dark',2);D.trim(k,[(.545,'f',u) for u in (.08,.17,.27,.36)],.28,.135,'brass',1);D.trim(k,[(.545,'f',u) for u in (.40,.55,.72,.88,1.)],.05,.124,'chrome',0)
    if k.lod==0: P,N=D.path([(.545+g*.085,'f',u) for u in (.44,.54,.64,.74) for g in (1,-1)],.112);rivets(k,P,N,.014,'chrome');rivets(k,P*[-1,1,1],N*[-1,1,1],.014,'chrome')
    D.trim(k,[(.53,'b',u) for u in (0,.35,.65,.9)]+[(.53,'s',-5.0)],.22,.09,'dark',2);D.trim(k,[(.53,'b',u) for u in (.62,.75,.88,1.)],.25,.115,'brass',1)
    grille(k,5.545,.37,.60,.92,.27)
    turn(k,(0,5.47,1.285),(0,.12,1),[(.046,-.02),(.042,.02),(.020,.045)],8,'brass',keep=0);gem(k,(0,5.475,1.31),(0,5.50,1.48),.026,tip=.09,keep=1)
    for x in (-.52,.52): k.tube([D.at(1.36,'f',1-abs(x)*.62,.03,np.sign(x)),D.at(1.98,'f',1-abs(x)*.36,.03,np.sign(x))],.009,4,'dark',cap=False,rnd=.5,keep=0)
    # route board with a gothic crest, corner markers
    box(k,(-.74,4.80,2.425),(.74,5.175,2.715),'dark',.012);bead(k,A([(-.725,5.176,2.44),(.725,5.176,2.44),(.725,5.176,2.70),(-.725,5.176,2.70)]),(0,1,0),.040,.022,'brass',1,close=True)
    ax,az=arch(.34,.20,6);cr=[(a,5.13,2.715+h) for a,h in zip(ax,az)];cr+=[(-p[0],p[1],p[2]) for p in cr[::-1][1:]]
    if k.lod<2: put(k,cr+[(0,5.13,2.73)],[(i,i+1,len(cr)) for i in range(len(cr)-1)],[(0,1,0)]*(len(cr)+1),'dark',1);bead(k,cr,(0,1,.2),.036,.026,'brass',1);marker(k,(0,5.135,2.80),(0,1,0),.040,1)
    for x in (1,-1):
        marker(k,D.at(2.66,'f',.30,.0,x),(x*.7,.7,.2),.038);marker(k,D.at(2.66,'b',.80,.0,x),(x*.5,-.8,.2),.036,0);lamp(k,(x*1.075,-5.50,1.02),.074,'brass',(0,-1,0),1,.06)
        if k.lod<2: lantern(k,D.at(2.12,'s',3.85,.090,x),.82,x);lantern(k,D.at(2.12,'s',-4.99,.090,x),.82,x)
    # stern: louvres, split window, ladder
    if not far:
        y=-5.525;box(k,(-.62,y-.012,.64),(.62,y+.03,1.14),'dark',.01,1)
        for z in np.linspace(.70,1.08,6): box(k,(-.58,-.012,-.022),(.58,.012,.022),'brass' if k.lod==0 else 'steel',.004,1 if z in (.70,) else 0,M=turnz(-35,(0,y-.022,z),'x'))
        for g in (1,-1):
            ax,az=arch(.375,.38,6);zz=[(.375*1.0,1.36),(.375,1.7)]+[(a,2.04+h) for a,h in zip(ax,az)];pp=[(g*.415+a,z) for a,z in zz]+[(g*.415-a,z) for a,z in zz[::-1][1:]];ys=lambda z:np.interp(z,[1.32,1.85,2.05,2.46],[-5.515,-5.475,-5.455,-5.405])
            bead(k,A([(a,ys(z)-.004,z) for a,z in pp]),(0,-1,0),.036,.022,'brass',1,close=True)
            for h in (1,-1): sheet(k,A([[(g*.415+h*a,ys(2.04+q)-.006,2.04+q),(g*.415+h*a,ys(2.46)-.006,2.462)] for a,q in zip(ax,az)]),'accent',(0,-1.,0),1)
        box(k,(-.04,-5.50,1.33),(.04,-5.40,2.46),'accent',.006,1)
    if k.lod==0:
        for u in (.70,.93): k.tube([D.at(.80,'b',u,.0),D.at(.86,'b',u,.065),D.at(1.5,'b',u,.065),D.at(2.2,'b',u,.065),D.at(2.62,'b',u,.075),D.at(2.80,'b',u,.12),D.at(2.90,'b',u,.12)],.013,5,'chrome',cap=False,rnd=.5,keep=0)
        for z in np.linspace(.98,2.70,8): k.tube([D.at(z,'b',.70,.066),D.at(z,'b',.815,.068),D.at(z,'b',.93,.066)],.010,4,'chrome',cap=False,rnd=.5,keep=0)
    # engine: a long crystal in brass rings in the open skirt on each side
    for x in (1,-1):
        a,b=A([x*1.10,ENG[0]+.12,.50]),A([x*1.10,ENG[1]-.12,.50]);gem(k,a,b,.092,seg=6,tip=.24)
        if far: continue
        box(k,(x*.94,ENG[0],.42),(x*.96,ENG[1],.64),'dark',0,1);box(k,(x*.95,ENG[0],.60),(x*1.22,ENG[1],.625),'dark',0,1)
        for y in (np.linspace(ENG[0]+.35,ENG[1]-.35,5) if k.lod==0 else (ENG[0]+.4,ENG[1]-.4)): turn(k,(x*1.10,y-.035,.50),(0,1,0),[(.088,0),(.128,.006),(.128,.064),(.088,.07)],10,'brass',keep=1)
        for y in (ENG[0]-.0,ENG[1]-.10): box(k,(x*.98,y,.385),(x*1.235,y+.10,.625),'steel',.014,1)
        for z in (.415,.585) if k.lod==0 else (): k.tube([(x*1.225,ENG[0]+.05,z),(x*1.225,ENG[1]-.05,z)],.010,4,'steel',cap=False,rnd=.5,keep=0)
        box(k,(x*1.0,-4.75,.36),(x*1.20,-3.15,.52),'steel',.016,1)
    # inside
    if not far:
        box(k,(-1.18,-5.2,.84),(1.18,4.9,.88),'dark',0,1,skip='xXyYz')
        for x in (1,-1):
            for i in range(8):
                y=-4.45+i*.92
                if x>0 and y>2.3: continue
                box(k,(x*.36,y-.20,1.12),(x*1.10,y+.24,1.26),'leather',0,0,skip='z');box(k,(x*.36,y-.26,1.12),(x*1.10,y-.16,1.88),'leather',0,1,skip='z')
                if k.lod==0: k.tube([(x*.38,y-.21,1.80),(x*.38,y-.21,1.93),(x*1.05,y-.21,1.93)],.013,4,'brass',cap=False,rnd=.5,keep=0)
            box(k,(x*.55,-4.6,2.80),(x*.66,3.4,2.83),'lamp',0,1)
        for y in (-3.3,-.6,2.6) if k.lod==0 else (): both(lambda x:k.tube([(x*.33,y,.88),(x*.33,y,2.86)],.014,5,'brass',cap=False,rnd=.5,keep=0))
        box(k,(-1.05,4.62,1.05),(1.05,5.0,1.38),'dark',.03,1,skip='z');box(k,(-1.05,3.86,.88),(-.30,3.94,1.95),'leather',.02,1,skip='z');box(k,(-1.02,3.98,1.10),(-.50,4.40,1.22),'leather',.02,1,skip='z')
        if k.lod==0:
            c=A([-.765,4.50,1.60]);n=unit(A([0,-.82,.57]));u=A([1.,0,0]);v=np.cross(n,u);k.tube([c+(u*math.cos(t)+v*math.sin(t))*.22 for t in np.linspace(0,2*math.pi,15)],.015,4,'dark',cap=False,rnd=.5,keep=0);k.tube([c-u*.2,c+u*.2],.010,4,'brass',rnd=.5,keep=0);k.tube([c,c-n*.42],.020,5,'brass',rnd=.5,keep=0)
    # roof: a long rail with the passengers' luggage
    deck=2.985
    for x in (1,-1):
        k.tube([(x*.72,-4.42,2.93),(x*.80,-4.40,3.06),(x*.82,-4.3,3.17),(x*.82,3.72,3.17),(x*.80,3.86,3.06),(x*.70,3.90,2.95)],.018,5,'brass',cap=False,rnd=.5,keep=1);bead(k,line((x*.82,-4.3,3.06),(x*.82,3.75,3.06),2),(x,0,0),.022,.010,'brass',0,raw=True)
        for y in np.linspace(-4.0,3.5,7) if k.lod==0 else (): k.tube([(x*.80,y,2.90),(x*.82,y,3.17)],.013,4,'brass',cap=False,rnd=.5,keep=0)
    for y in np.linspace(-4.1,3.6,9): box(k,(-.80,y-.035,deck-.035),(.80,y+.035,deck-.005),'dark',.005,1,skip='z')
    both(lambda x:k.tube([(x*.82,-4.33,3.17),(0,-4.38,3.17)],.016,5,'brass',cap=False,rnd=.5,keep=0));both(lambda x:k.tube([(x*.82,3.75,3.17),(0,3.80,3.17)],.016,5,'brass',cap=False,rnd=.5,keep=0))
    g=deck+.0;trunk(k,(-.36,3.15,g+.14),(.72,.50,.27),4);trunk(k,(.42,3.10,g+.12),(.58,.44,.23),-6,'canvas',1);trunk(k,(.36,2.30,g+.15),(.80,.56,.29),2,'dark');roll(k,(-.70,2.52,g+.11),(.0-.10,2.50,g+.11),.11);roll(k,(-.68,2.24,g+.10),(-.10,2.26,g+.10),.10,'leather',1)
    crate(k,(-.72,1.05,g),(-.08,1.70,g+.30));trunk(k,(.38,1.36,g+.13),(.66,.46,.25),90,'leather',1);canister(k,(.02,.42,g+.12),(1,0,0),1.1,.105);trunk(k,(-.40,-.32,g+.14),(.70,.48,.27),-3);trunk(k,(.40,-.36,g+.12),(.60,.5,.23),5,'canvas',1)
    n=9 if k.lod==0 else 5;ys=np.linspace(-3.95,-1.05,n);xs=np.linspace(-1,1,9 if k.lod==0 else 5);hump=lambda y,x:g-.02+(.31+.03*math.sin(y*5+x*2))*max(0,(1-abs(x)**3.4))*min(1,(1.0-abs((y+2.5)/1.45)**6)+.0)
    sheet(k,A([[(x*.78,y,hump(y,x)) for x in xs] for y in ys]),'canvas',(0,0,1.))
    for y in (-3.2,-2.5,-1.8): bead(k,[(x*.78,y,hump(y,x)+.006) for x in xs],(0,0,1),.05,.010,'leather',0)

# ---------------------------------------------------------------- shared small parts; origin where they are fixed
def pod(k):
    """the hover pod under a fender, made for a wheel radius of 0.5: a long oval housing, the light burns between slats below"""
    n=(16,12,8)[k.lod];a=np.linspace(0,2*math.pi,n,endpoint=False);e=2/2.7;ox=.165*np.sign(np.cos(a))*np.abs(np.cos(a))**e;oy=.44*np.sign(np.sin(a))*np.abs(np.sin(a))**e
    prof=[(.55,.11,0),(.88,.09,0),(1.0,.03,0),(1.0,-.06,0),(.94,-.09,0),(.92,-.13,0),(.82,-.138,0)] if k.lod==0 else [(.6,.11,0),(1.,.03,0),(1.,-.08,0),(.86,-.14,0),(.80,-.125,0)] if k.lod==1 else [(.6,.11,0),(1.,.0,0),(.84,-.14,0)]
    P=A([[(x*s,y*(1-(1-s)*.4),z) for x,y in zip(ox,oy)] for s,z,_ in prof]);N=np.cross(np.roll(P,-1,1)-np.roll(P,1,1),np.gradient(P,axis=0));N=unit(N);N*=np.where((N[...,:2]*P[...,:2]).sum(2).sum()<0,-1,1);m=len(prof)
    put(k,P.reshape(-1,3),[(i*n+j,i*n+(j+1)%n,(i+1)*n+(j+1)%n,(i+1)*n+j) for i in range(m-1) for j in range(n)],N.reshape(-1,3),'dark')
    put(k,np.concatenate([P[0],[[0,0,.11]]]),[(j,(j+1)%n,n) for j in range(n)],[(0,0,1)]*(n+1),'dark')
    q=P[-1]*[1,1,0]+[0,0,-.10 if k.lod<2 else -.14];put(k,np.concatenate([q,[[0,0,-.10 if k.lod<2 else -.14]]]),[(j,(j+1)%n,n) for j in range(n)],[(0,0,-1)]*(n+1),'glow')
    if k.lod<2:
        for y in np.linspace(-.27,.27,5 if k.lod==0 else 3): box(k,(-.135,y-.014,-.135),(.135,y+.014,-.105),'dark',0,1,skip='xXZ')
        box(k,(-.016,-.36,-.14),(.016,.36,-.105),'dark',.004,1,skip='yYZ');turn(k,(0,0,.10),(0,0,1),[(.085,0),(.080,.06),(.055,.07),(.055,.17)],8,'dark',keep=1)
        for y in (-.30,.30): turn(k,(0,y,.075),(0,0,1),[(.04,0),(.04,.03),(.0,.045)],6,'dark',keep=0)
        P2=np.stack([ox*1.012,oy*1.005,np.full(n,-.015)],1);bead(k,P2,unit(P2*[1,.12,0]),.030,.012,'glow',0,close=True)
def rack(k):
    """a roof rack 1.36 wide and 2.0 long with its bundles; origin in the middle of the roof"""
    for x in (1,-1):
        k.tube([(x*.62,-.98,-.03),(x*.68,-.98,.05),(x*.68,-.95,.14),(x*.68,.95,.14),(x*.68,.98,.05),(x*.62,.98,-.03)],.016,5,'brass',cap=False,rnd=.5,keep=1)
        for y in (-.5,0,.5) if k.lod==0 else (): k.tube([(x*.66,y,-.03),(x*.68,y,.14)],.012,4,'brass',cap=False,rnd=.5,keep=0)
    for y in np.linspace(-.85,.85,6): box(k,(-.68,y-.03,.0),(.68,y+.03,.025),'dark',.005,1,skip='z')
    for y in (-.95,.95): k.tube([(-.68,y,.14),(.68,y,.14)],.014,5,'brass',cap=False,rnd=.5,keep=0)
    g=.03;trunk(k,(-.28,.56,g+.13),(.68,.46,.25),3);trunk(k,(.36,.54,g+.11),(.46,.40,.21),-5,'canvas',1);roll(k,(-.60,.12,g+.10),(.58,.12,g+.10),.10);trunk(k,(.26,-.36,g+.14),(.74,.52,.27),-2,'dark');crate(k,(-.62,-.62,g),(-.14,-.12,g+.24));roll(k,(-.52,-.80,g+.085),(.50,-.80,g+.085),.085,'leather',1)
def vanback(k):
    """two back doors for the vans, whose body part ends in an open arch; same space as car_van (middle of the van on the road)"""
    y=-2.606;Z=[1.02,1.15,1.36,1.55,1.80,1.88,1.95,2.01,2.065];W=[.757,.757,.743,.725,.662,.605,.555,.50,.42];X=[0,.03,.13,.49,.57,1.]
    if k.lod: Z,W=[Z[i] for i in (0,2,4,6,8)],[W[i] for i in (0,2,4,6,8)];X=[0,.13,.49,1.]
    hole=lambda a,b,c,d:a>=.13 and b<=.49 and c>=1.36 and d<=1.80
    for x in (1,-1):
        g={'paint':[],'in':[]};V=[(x*min(q,w),y,z) for z,w in zip(Z,W) for q in X];m=len(X)
        F=[(i*m+j,i*m+j+1,(i+1)*m+j+1,(i+1)*m+j) for i in range(len(Z)-1) for j in range(m-1) if not hole(X[j],X[j+1],Z[i],Z[i+1])];put(k,V,F,[(0,-1,0)]*len(V),'paint')
        if k.lod==0: put(k,A(V)+[0,.03,0],F,[(0,1,0)]*len(V),'leather')
        c=x*.31;w=.18;ax,az=arch(w,.17,(7,4,3)[k.lod]);zs=1.60;Q=[(w,1.375),(w,1.49)]+[(a,zs+h) for a,h in zip(ax,az)];Q+=[(-a,z) for a,z in Q[::-1][1:]];R=A([(c+a,y-.002,z) for a,z in Q]);n=len(R)
        put(k,np.concatenate([R,[(c,y-.002,1.56)]]),[(i,(i+1)%n,n) for i in range(n)],[(0,-1,0)]*(n+1),'glass')
        for h in (1,-1): sheet(k,A([[(c+h*a,y-.004,zs+q),(c+h*a,y-.004,1.803)] for a,q in zip(ax,az)]),'paint',(0,-1.,0),1)
        bead(k,R,(0,-1,0),.030,.020,'brass',1,close=True)
        E=A([(x*w,y-.002,z) for z,w in zip(Z,W)]);bead(k,E,(0,-1,0),.045,.022,'chrome',1)
        for z in (1.22,1.50,1.76) if k.lod==0 else (): w2=np.interp(z,Z,W);box(k,(x*(w2-.12),y-.030,z-.018),(x*(w2+.015),y,z+.018),'brass',.006,0,skip='Y')
        k.tube([(x*.075,y-.030,1.10),(x*.075,y-.030,1.98)],.011,5,'chrome',cap=False,rnd=.5,keep=0)
        for z in (1.16,1.56,1.94) if k.lod==0 else (): box(k,(x*.050,y-.042,z-.02),(x*.100,y,z+.02),'dark',.005,0,skip='Y')
        k.tube([(x*.075,y-.034,1.40),(x*.105,y-.055,1.40),(x*.20,y-.055,1.39)],.010,5,'brass',rnd=.5,keep=0)
        rivets(k,[(x*a,y,z) for a in (.62,) for z in (1.12,1.30,1.58)]+[(x*a,y,1.09) for a in (.16,.31,.46)],(0,-1,0),.011,'steel')
        box(k,(x*.36,-2.76,1.045),(x*.42,-2.60,1.075),'steel',.006,1)
    bead(k,line((0,y,1.03),(0,y,2.06),2),(0,-1,0),.05,.016,'steel',1,raw=True);bead(k,line((-.42,y,2.062),(.42,y,2.062),2),(0,-1,0),.045,.022,'chrome',1,raw=True)
PARTS={ # name: function, seed, occlusion reach, stands on the ground
 'fleet_cab':(cab,11,.9,True),'fleet_cab_door':(cabdoor,12,.5,False),'fleet_box':(boxload,13,.9,True),'fleet_tarp':(tarpload,14,.9,True),'fleet_vault':(vaultload,15,.9,True),'fleet_bus':(bus,16,.9,True),
 'fleet_pod':(pod,17,.4,False),'fleet_rack':(rack,18,.4,False),'fleet_vanback':(vanback,23,.4,False),'fleet_canister':(lambda k:canister(k,(0,0,0)),19,.3,False),'fleet_lantern':(lambda k:lantern(k,(0,0,0)),20,.3,False),
 'fleet_stack':(lambda k:stack(k,0,0,0,1.60),21,.4,False),'fleet_mirror':(lambda k:mirror(k,1),22,.3,False)}

def smooth(a,b,x): t=np.clip((x-a)/(b-a),0,1);return t*t*(3-2*t)
def made(name,outdir):
    """like kitlib.make, with road dust, rain streaks and patchy paint in the shade and broken wear on the edges"""
    fn,seed,reach,road=PARTS[name];res=[]
    for lod in range(3):
        k=Kit(seed,lod);fn(k)
        if not k.V: break
        V,T,rnd,sm,sl,uv,pc=k.arrays();nm=np.concatenate(k.nm)
        e=np.cross(V[T[:,1]]-V[T[:,0]],V[T[:,2]]-V[T[:,0]]);ok=np.linalg.norm(e,axis=1)>1e-9;T,sm,sl,pc=T[ok],sm[ok],sl[ok],pc[ok]
        N,_=kitlib._corner(V,T,sm);own=np.isfinite(nm[T[:,0],0]);N[own]=nm[T[own]];a,w=bake(V,T,N,reach,20 if lod==0 else 14,road,None);a=a if lod==0 else .25+.75*a
        if lod==0: s,_=bake(V,T,N,.15,14,False,None);a=a*(.42+.58*s)
        P=V[T].reshape(-1,3);n=N.reshape(-1,3);R=a.reshape(-1);G=w.reshape(-1);names=np.array(k.slots)[np.repeat(sl,3)];f=fbm(P+seed,1.7,3,seed);g=fbm(P*[1,1,.16]+seed*3,7.,2,seed+5);bright=np.isin(names,['glow','lamp','glass'])
        up=np.clip(n[:,2],0,1);side=1-np.abs(n[:,2]);R=R*(1+.10*np.clip(f*2,-1,1))*(1-.13*side*np.clip(g*2.2,0,1))*(1-.10*up*np.clip(.4+f*2,0,1))
        if road: R=R*(.70+.30*smooth(.40,1.15+.25*f,P[:,2]))
        cv=np.isin(names,['canvas','leather']);R=np.where(cv,R*(1+.14*np.clip(fbm(P+9,5.,2,3)*2.4,-1,1)),R)
        G=.5+(G-.5)*np.clip(.55+fbm(P+4,6.,2,8)*2.2,.15,1.5);R=R*(.86+.22*np.clip((G-.52)*5,0,1));G=np.where(np.isin(names,['paint','accent'])&(fbm(P+2,3.1,3,6)>.30),np.maximum(G,.66),G)
        R=np.where(bright,1.,np.clip(R,.02,1));G=np.where(bright,.5,np.clip(G,0,1)) if lod==0 else np.where(bright,.5,.5+(np.clip(G,0,1)-.5)*.5)
        C=np.ones((len(T),3,4));C[...,0]=R.reshape(-1,3);C[...,1]=G.reshape(-1,3);C[...,2]=.5;C[...,3]=0;res.append((V,T,N,C,sl,k.slots,np.zeros((len(V),2))))
    os.makedirs(outdir,exist_ok=True);p=os.path.join(outdir,name+'.bytes');write(p,res)
    print('KIT',name,'tris',[len(r[1]) for r in res],'kb',os.path.getsize(p)//1024,'lo',res[0][0].min(0).round(3),'hi',res[0][0].max(0).round(3),res[0][5],flush=True)
if __name__=='__main__':
    a=sys.argv[sys.argv.index('--')+1:]
    for q in (list(PARTS) if a[1]=='all' else a[1:]): made(q,a[0])
