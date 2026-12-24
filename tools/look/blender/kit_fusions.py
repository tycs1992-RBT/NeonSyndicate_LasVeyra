"""The three fused bike forms and the service parts of cars, all original: drake wings and head of quartz, cracked ember stone, wound storm coils.
blender -b --factory-startup -t 4 -P kit_fusions.py -- <out folder> <part> [<part> ...]      (part 'all' makes every one)
Space: x right, y forward, z up, metres. Pieces that move are made round their own pivot, the others in the space of the sport bike.
Slots: scale crystal membrane glow stone steel brass copper dark chrome lamp. Two levels, near and far. Look at them with fusions_show.py."""
import sys,os,math; sys.dont_write_bytecode=True
HERE=os.path.dirname(os.path.abspath(__file__))
for d in ('C:/games/NeonSyndicate_LookRevamp/tools/look/blender',HERE): sys.path.insert(0,d)
import numpy as np, kit_fleet
from kit_fleet import *
A=np.array
def rnd(*q):
    x=math.sin(sum(v*w for v,w in zip(q,(12.9898,78.233,37.719,91.17,53.3)))+1.7)*43758.5453;return x-math.floor(x)
def solid(k,P,F,slot,c):
    """flat faces turned away from the point c"""
    P=A(P,float);V=[];T=[]
    for f in F:
        q=P[list(f)];n=np.cross(q[1]-q[0],q[2]-q[0]);n=n if np.linalg.norm(n)>1e-10 or len(q)<4 else np.cross(q[2]-q[0],q[3]-q[0])
        if (n*(q.mean(0)-c)).sum()<0: q=q[::-1]
        o=len(V);V+=list(q);T+=[(o,o+i,o+i+1) for i in range(1,len(q)-1)]
    k.add(A(V),A(T),.5,False,slot)
def blade(k,a,b,n,W,H,slot,two=True,keep=1,wide=.42,foot=.34,bend=0.):
    """a cut shard between two points: a kite with a ridge, W wide, H thick along n"""
    if k.lod>keep: return
    a,b=A(a,float),A(b,float);d=b-a;n=unit(A(n,float)-unit(d)*(unit(d)*A(n,float)).sum());w=unit(np.cross(n,d))*W;m=a+d*wide+n*bend;up=n*H
    if k.lod:
        Q=[a,m-w*.5,b,m+w*.5];[solid(k,[p+up*(.45*s) for p in Q],[(0,1,2,3)],slot,m-up*s*3) for s in ((1,-1) if two else (1,))];return
    P=[a-w*foot,a+w*foot,m-w*.5,m+w*.5,b,a+up*.7,m+up,a-up*.4,m-up*.6];F=[(0,5,6,2),(5,1,3,6),(2,6,4),(6,3,4)]+([(0,7,8,2),(7,1,3,8),(2,8,4),(8,3,4)] if two else [])
    solid(k,P,F,slot,a+d*.4-(0 if two else up))
def loft(st,p=.8,lim=100.,chin=9.):
    """half ring sections (forward, half width, top, low) -> point at u along, v round from the left foot over the top to the right foot"""
    st=A(st,float)
    def S(u,v):
        q=[np.interp(st[0,0]+(st[-1,0]-st[0,0])*u,st[:,0] if st[-1,0]>st[0,0] else st[::-1,0],st[:,c] if st[-1,0]>st[0,0] else st[::-1,c]) for c in range(4)];a=math.radians(-lim+2*lim*v);s,c=math.sin(a),math.cos(a)
        return A([q[1]*np.sign(s)*abs(s)**p,q[0],q[3]+(min(chin,q[2]-q[3]) if c<0 else q[2]-q[3])*np.sign(c)*abs(c)**p])
    return S
def nor(S,u,v,mid):
    e=.02;a=S(min(u+e,1),v)-S(max(u-e,0),v);b=S(u,min(v+e,1))-S(u,max(v-e,0));n=unit(np.cross(a,b));p=S(u,v);return n if (n*(p-mid)).sum()>0 else -n
def under(k,S,nu,nv,slot,mid,off=-.004,keep=1,pick=None,lining=False):
    if k.lod>keep: return
    nu,nv=(nu,nv) if not k.lod else (max(2,nu//2),max(3,nv//2));V=[];N=[]
    for i in range(nu+1):
        for j in range(nv+1): n=nor(S,i/nu,j/nv,mid);V.append(S(i/nu,j/nv)+n*off);N.append(n)
    F=[(i*(nv+1)+j,i*(nv+1)+j+1,(i+1)*(nv+1)+j+1,(i+1)*(nv+1)+j) for i in range(nu) for j in range(nv)]
    for s in ({slot} if pick is None else {slot,'dark'}):
        G=[f for q,f in enumerate(F) if pick is None or (s==slot)==pick(q//nv/nu,q%nv/nv)]
        if G: put(k,V,G,N,s)
    if lining:                                                                                            # a dark inside, so an open end never shows the sky
        a,b=max(2,nu//2),max(4,nv//2);V=[];N=[]
        for i in range(a+1):
            for j in range(b+1): n=nor(S,i/a,j/b,mid);V.append(S(i/a,j/b)-n*.010);N.append(-n)
        put(k,V,[(i*(b+1)+j,i*(b+1)+j+1,(i+1)*(b+1)+j+1,(i+1)*(b+1)+j) for i in range(a) for j in range(b)],N,'dark')
def cells(k,S,nu,nv,gap,th,slot,mid,seed=1,bev=.20,keep=1,rough=1.):
    """cracked stone: six-sided plates in rows, every corner shared by its neighbours, so the gaps between them read as cracks"""
    if k.lod>keep: return
    if k.lod: nu,nv,gap,bev=max(1,int(nu*.6+.5)),max(2,int(nv*.6+.5)),.045,.02
    def pt(b,h,i):
        up=((h-i%2)%2)!=0;v=(h*.5+(rnd(b,h,seed)-.5)*.34)/nv;u=(b+(.17 if up else -.17)*(0<b<nu)+(rnd(h,b,seed+3)-.5)*.30*(0<b<nu))/nu;return A([u,v])
    for i in range(nu):
        for j in range(-1,nv):
            h=2*j+i%2;q=[pt(i,h,i+1),pt(i,h+1,i+1),pt(i,h+2,i+1),pt(i+1,h+2,i),pt(i+1,h+1,i),pt(i+1,h,i)];q=A(q);q[:,1]=np.clip(q[:,1],0,1)
            if q[:,1].max()-q[:,1].min()<.22/nv: continue
            c=q.mean(0);t=th*(.72+.6*rnd(i,j,seed+7));o=[];r=[]
            for p in q:
                a=c+(p-c)*(1-gap);b=c+(p-c)*(1-gap-bev);na=nor(S,*np.clip(a,0,1),mid);o.append(S(*np.clip(a,0,1))-na*.004);r.append(S(*np.clip(b,0,1))+nor(S,*np.clip(b,0,1),mid)*t*(1+rough*.5*(rnd(i,j,p[0]*7+p[1]*3)-.5)))
            if k.lod: solid(k,r,[(0,1,2,3,4,5)],slot,S(*np.clip(c,0,1))-nor(S,*np.clip(c,0,1),mid)*.05);continue
            P=o+r;g=int(rnd(i,j,seed)*3);R=[6+(g+x)%6 for x in range(6)]
            solid(k,P,[(x,(x+1)%6,6+(x+1)%6,6+x) for x in range(6)]+[(R[0],R[1],R[2],R[3]),(R[0],R[3],R[4],R[5])],slot,S(*np.clip(c,0,1))-nor(S,*np.clip(c,0,1),mid)*.05)
def scales(k,S,nu,nv,L,W,H,slots,mid,seed=1,back=-1,lift=.30,u0=0.,u1=1.,v0=0.,v1=1.,grow=0.):
    """overlapping plates in rows that point backward"""
    if k.lod: nu,nv,L,W=max(1,nu//2),max(2,nv//2),L*1.8,W*1.8
    for i in range(nu):
        for j in range(nv):
            u=lerp(u0,u1,(i+.5)/nu);v=lerp(v0,v1,(j+.25+.5*(i%2)+.12*(rnd(i,j,seed)-.5))/nv);v=min(max(v,.01),.99);n=nor(S,u,v,mid);p=S(u,v);e=S(min(u+.03,1),v)-S(max(u-.03,0),v);d=unit(e)*back;s=(1+grow*(1-u))*(.85+.3*rnd(j,i,seed))
            blade(k,p-d*L*s*.35,p+d*L*s*.65+n*L*s*lift,n,W*s,H*s,slots[int(rnd(i,j,seed+2)*len(slots))],two=False)
def horn(k,P,r0,slot,seg=6,smooth=False,n=7):
    P=A(P,float);t=np.linspace(0,1,(n,4)[k.lod]);s=np.linspace(0,1,len(P));Q=np.stack([np.interp(t,s,P[:,c]) for c in range(3)],1)
    if len(P)>2: Q[1:-1]=Q[1:-1]*.6+.2*(Q[:-2]+Q[2:])
    k.tube(Q,r0*(1-t**1.5*.94),seg if not k.lod else 3,slot,cap=not k.lod,smooth=smooth or k.lod>0,rnd=.5,keep=1)
def coil(k,a,b,R,wire,turns,slot='copper',seg=5):
    a,b=A(a,float),A(b,float);d=unit(b-a);x=unit(np.cross(d,[0,0,1.] if abs(d[2])<.9 else [1.,0,0]));y=np.cross(d,x)
    if k.lod: n=max(2,int(turns/2));[hoop(k,a+(b-a)*(i+.5)/n,d,[(R*.8,-wire*1.6),(R*1.05,0),(R*.8,wire*1.6)],6,slot,1,False) for i in range(n)];return
    m=int(turns*8);T=np.linspace(0,1,m+1);k.tube(A([a+(b-a)*t+(x*math.cos(t*turns*6.2832)+y*math.sin(t*turns*6.2832))*R for t in T]),wire,seg,slot,cap=False,rnd=.5,keep=0)
def hoop(k,c,d,prof,seg,slot,keep=1,inner=True):
    """a ring with an open middle: its profile (radius, distance along d) is a closed loop"""
    if k.lod>keep: return
    c,d=A(c,float),unit(A(d,float));x=unit(np.cross(d,[0,0,1.] if abs(d[2])<.9 else [1.,0,0]));y=np.cross(d,x);m=A(prof,float).mean(0);T=np.linspace(0,2*math.pi,seg+1);R=[x*math.cos(t)+y*math.sin(t) for t in T]
    for i in range(len(prof)):
        a,b=A(prof[i],float),A(prof[(i+1)%len(prof)],float);n=A([b[1]-a[1],a[0]-b[0]]);n=n/(np.linalg.norm(n)+1e-9);n=n if n@((a+b)/2-m)>0 else -n
        if n[0]<-.9 and not inner: continue
        put(k,[c+u*q[0]+d*q[1] for q in (a,b) for u in R],[(j,j+1,seg+2+j,seg+1+j) for j in range(seg)],[u*n[0]+d*n[1] for _ in (0,1) for u in R],slot,keep)
def ring(k,c,d,r,w,h,slot,seg=12,keep=0,inner=False): hoop(k,c,d,[(r-h,-w/2),(r,-w/2),(r,w/2),(r-h,w/2)],(seg,max(7,seg//2))[k.lod],slot,keep,inner)

# ================================================================== Ventwing: the quartz drake
Q3=('scale','scale','crystal')
def wing(k,ln,c0,c1,sweep,lead,end=False,nf=7,fl=.19,dx=.34,mem='membrane',bone='scale',cry=('crystal','crystal','membrane')):
    le=lambda u:c0*lead+(c1*lead-sweep-c0*lead)*u
    te0=lambda u:-c0*(1-lead)+(-c1*(1-lead)-sweep+c0*(1-lead))*u
    te=lambda u:te0(u)+.030*abs(math.sin(u*math.pi*3))*(1-.5*u);nu,nv=((12,4),(5,2))[k.lod]
    for s in (1,-1):
        P=A([[(ln*u,lerp(le(u),te(u),v),s*.0045+.011*math.sin(math.pi*v)*(.35+abs(math.sin(u*math.pi*3)))) for v in np.linspace(0,1,nv+1)] for u in np.linspace(0,1,nu+1)]);sheet(k,P,mem,(0,0,s*1.),1)
    t=np.linspace(0,1,(6,3)[k.lod]);k.tube(A([(ln*u,le(u)+.006*math.sin(u*math.pi),.004) for u in t]),A([.021-.008*u+.004*(u>.93)+.004*(u<.06) for u in t]),(6,4)[k.lod],bone,rnd=.5,keep=1)
    for a,b in ((.04,.30),(.32,.64),(.62,.985)):                                                           # finger bones with a ridge, running into the scallops
        q=[(ln*a,le(a)-.01,.007),(ln*lerp(a,b,.45),lerp(le(a),te0(b),.45),.018),(ln*b,te0(b)-.012,.004)];horn(k,q,.0115,bone,5,True,5);
        if k.lod==0: blade(k,q[0]+A([0,0,.006]),q[1],(0,0,1),.030,.010,'crystal',False,0)
    n=nf if not k.lod else 4
    for i in range(n):                                                                                     # long feathers of quartz behind the edge
        u=(i+.35)/n;L=fl*(.80+.35*rnd(i,3,n))*(1-.30*u*(1 if end else 0))*(1 if not k.lod else 1.05);b=A([ln*u,te0(u)+.055,.002+.004*(i%2)]);d=unit([dx+.35*u,-1.,.05]);blade(k,b,b+d*(L+.055),(0,0,1),(.070 if not k.lod else .098),.010,cry[i%len(cry)],True,1,.50,.30)
        if k.lod==0 and i%2==0: b=b+[.02,.045,.006];blade(k,b,b+d*L*.60,(0,0,1),.050,.009,bone,False,0,.45,.36)
    for i in range((5,2)[k.lod]):                                                                          # shards that lie along the arm bone
        u=(i+.1)/(5,2)[k.lod];p=A([ln*u,le(u)+.004,.012]);blade(k,p,p+A([ln*(.24,.5)[k.lod],-.012,.012]),(0,.45,1),.044,.014,Q3[(i*2)%3],False,1)
        if k.lod==0: p=p*[1,1,-1];blade(k,p,p+A([ln*.22,-.010,-.008]),(0,.45,-1),.038,.010,'scale',False,0)
    p=A([ln*.98,le(1.),.0]);blade(k,p+[-.02,-.01,0],p+[.055,.075 if not end else .02,.012],(0,0,1),.034,.014,'crystal',True,1)
    if end: blade(k,p-[.05,.02,0],p+[.12,-.12,0],(0,0,1),.05,.014,'crystal',True,1)
    if k.lod==0: gem(k,(0,le(0)-.045,0),(0,le(0)+.03,0),.030,'steel',6,.02)
HEAD=[(.57,.205,.915,.60),(.70,.215,.905,.555),(.84,.200,.855,.53),(.97,.165,.775,.515),(1.10,.128,.710,.505),(1.22,.100,.668,.50),(1.31,.070,.640,.52),(1.345,.030,.605,.545)]
JAW=[(.76,.165,.36,.445),(.95,.130,.338,.43),(1.13,.088,.345,.42),(1.25,.040,.372,.425)]
def venthead(k):
    S=loft(HEAD,.82,98);mid=A([0,.95,.55]);under(k,S,14,12,'scale',mid,0);J=loft(JAW,.8,92);under(k,J,6,8,'scale',A([0,1.,.46]),0)
    scales(k,S,8,10,.095,.070,.017,('scale','scale','scale','crystal'),mid,3,u0=.05,u1=.97,v0=.03,v1=.97,grow=.75);scales(k,J,4,6,.07,.05,.012,('scale','crystal'),A([0,1.,.46]),5,grow=.4)
    for x in (1,-1):
        blade(k,(x*.050,1.20,.690),(x*.185,.80,.905),(x*.4,0,1),.085,.034,'scale',True);blade(k,(x*.085,1.06,.735),(x*.225,.735,.945),(x*.5,0,1),.055,.024,'crystal',True)           # brow
        gem(k,(x*.128,1.045,.672),(x*.182,.930,.712),.021,'glow',6,.05)
        horn(k,[(x*.105,.86,.875),(x*.145,.775,.985),(x*.205,.690,1.090),(x*.275,.590,1.185)],.036,'crystal');horn(k,[(x*.165,.86,.80),(x*.235,.755,.865),(x*.300,.665,.960)],.024,'crystal')
        for i in range(6 if not k.lod else 3):                                                              # mane of quartz behind the cheeks
            t=i/(5. if not k.lod else 2.);b=A([x*lerp(.200,.170,t),lerp(.76,.70,t),lerp(.86,.47,t)]);blade(k,b,b+A([x*lerp(.075,.10,t),-.155+.02*(i%2),lerp(.10,-.055,t)]),(x,.3,.2),.066,.020,('crystal','scale')[i%2],True)
        for i in range(6): t=i/5.;y=lerp(1.02,1.30,t);w=np.interp(y,[h[0] for h in HEAD],[h[1] for h in HEAD]);blade(k,(x*w*.93,y,.515),(x*w*.90,y+.006,.515-lerp(.034,.050,1-abs(2*t-1.2))),(x,0,0),.026,.010,'bone',False,0)
        for i in range(4): t=i/3.;y=lerp(1.00,1.21,t);blade(k,(x*lerp(.112,.050,t),y,.415),(x*lerp(.112,.050,t),y+.008,.462),(x,0,0),.022,.009,'bone',False,0)
        blade(k,(x*.04,1.285,.640),(x*.085,1.215,.690),(x,0,1),.035,.016,'scale',False,0)
    for i in range(4 if not k.lod else 2): t=(i+.2)/(4. if not k.lod else 2.);y=lerp(1.10,.66,t);z=np.interp(y,[h[0] for h in HEAD],[h[2] for h in HEAD]);blade(k,(0,y+.03,z-.01),(0,y-.075,z+lerp(.055,.115,t)),(1,0,0),.075,.018,'crystal',True)
    blade(k,(0,1.33,.615),(0,1.30,.715),(1,0,0),.05,.02,'crystal',True)
def ventflank(k):
    for i in range(11 if not k.lod else 5):
        t=i/(10. if not k.lod else 4.);b=A([.205+.02*math.sin(t*3),lerp(.70,.36,t),lerp(.44,.62,math.sin(t*1.9)*.9)]);L=.15+.06*rnd(i,5);blade(k,b,b+A([.055+.03*(i%2),-L,.02+.09*t]),(1,.2,.2),.072,.022,('crystal','scale','crystal')[i%3],True)
    for i in range(5 if not k.lod else 2): t=i/(4. if not k.lod else 1.);b=A([.20,lerp(.86,.60,t),.40]);blade(k,b,b+A([.035,-.05-.05*t,-.115]),(1,0,.1),.050,.018,('scale','crystal')[i%2],True)   # claws over the front pod
def venttail(k):
    n=(8,4)[k.lod];P=[A([0,-.80*(i/n),.018*math.sin(i/n*3.1)-.095*(i/n)]) for i in range(n+1)]
    for i in range(n):
        t=i/n;r=lerp(.066,.026,t);d=P[i+1]-P[i];turn(k,P[i],d,[(r*.62,-.012),(r*1.02,.012),(r*.96,np.linalg.norm(d)*.62),(r*.60,np.linalg.norm(d)*1.02)],(8,5)[k.lod],'scale',smooth=False,keep=1)
        q=P[i]+d*.35;blade(k,q+[0,.02,r*.6],q+A([0,-.085,r+lerp(.125,.060,t)]),(1,0,0),lerp(.085,.05,t),.018,'crystal',True)
        for x in (1,-1): blade(k,q+[x*r*.6,.015,.0],q+A([x*(r+lerp(.085,.045,t)),-.080,.012]),(0,0,1),lerp(.060,.036,t),.014,('scale','crystal')[i%2],True,1)
    e=P[-1]
    for i,(x,z) in enumerate(((0,.07),(.075,.02),(-.075,.02),(.045,-.045),(-.045,-.045))): blade(k,e+[x*.15,.03,z*.15],e+A([x,-.20+.03*i%2,z]),(1,0,0) if x==0 else (0,0,1),.055,.017,'crystal',True,1 if i<3 else 0)
    ring(k,(0,.01,0),(0,1,0),.078,.05,.014,'steel',10);[box(k,(x*.035,-.03,-.075),(x*.06,.05,.0),'steel',.006) for x in (1,-1)]
def ventfin(k):
    for i,(y,ty,tz,w) in enumerate(((.27,.04,.44,.13),(.19,-.07,.40,.13),(.11,-.15,.31,.12),(.03,-.20,.20,.10))): blade(k,(0,y,.0),(0,ty,tz),(1,0,0),w,.013,('crystal','membrane')[i%2],True,1,.5,.32)
    if k.lod==0: [blade(k,(0,y,.0),(0,y-.09,.17),(1,0,0),.05,.019,'scale',True,0) for y in (.29,.20,.11)]
    box(k,(-.022,-.05,-.02),(.022,.33,.022),'steel',.008)
def ventvane(k):
    for i,(y,tx,ty,w) in enumerate(((.085,.36,-.01,.085),(.03,.33,-.11,.085),(-.03,.25,-.19,.080))): blade(k,(.0,y,0),(tx,ty,.01),(0,0,1),w,.012,('crystal','membrane','crystal')[i],True,1,.48,.32)
    box(k,(-.012,-.06,-.016),(.03,.11,.016),'steel',.006)
def ventorb(k): gem(k,(0,-.035,0),(0,.045,0),.046,'glow',6,.03);ring(k,(0,-.012,0),(0,1,0),.066,.030,.014,'brass',12);[blade(k,(x*.055,0,z*.055),(x*.045,.075,z*.045),(x,0,z),.026,.010,'steel',True,0) for x,z in ((.7,.7),(-.7,.7),(.7,-.7),(-.7,-.7))]
def strut(k):
    [k.tube([(x*.045,.03,0),(x*.030,.0,1.)],.013,6,'steel',rnd=.5,keep=1) for x in (1,-1)];box(k,(-.075,-.05,-.01),(.075,.08,.03),'dark',.004)

# ================================================================== Kilnback: ember under cracked stone
hot=lambda lim=.40,s=0:(lambda u,v:rnd(int(u*4),int(v*5),s)>lim and .06<v<.93)
def spikes(k,P,h,w,slot='stone',n=(1,0,0)):
    for i,(a,b) in enumerate(P): blade(k,a,b,n,w*(.9+.25*rnd(i,2)),w*.42,slot,False,1,.38,.42)
def plate(k,st,nu,nv,seed,th=.034,lim=96,edge=0,iron=True,chin=9.,cold=.38):
    S=loft(st,.80,lim,chin);m=A(st);mid=A([0,m[:,0].mean(),m[:,3].mean()]);under(k,S,nu*2,nv*2,'glow',mid,.002,pick=hot(cold,seed),lining=True);cells(k,S,nu,nv,.050,th,'stone',mid,seed)
    if iron:                                                                                              # a forged band with rivets round the open edge
        E=A([S(edge,v)+nor(S,edge,v,mid)*.012 for v in np.linspace(.02,.98,(13,6)[k.lod])]);N=A([nor(S,edge,v,mid) for v in np.linspace(.02,.98,(13,6)[k.lod])]);bead(k,E,N,.040,.020,'steel',1,raw=True);rivets(k,(E+N*.018)[2::6],N[2::6],.010,'brass')
    return S,mid
def frontplate(k,i):
    st=[(.565,.285,.985,.52),(.68,.285,.955,.50),(.80,.262,.895,.50)] if i==0 else [(.735,.262,.930,.50),(.86,.250,.875,.485),(.985,.215,.800,.475)]
    S,mid=plate(k,st,3,7,11+i);spikes(k,[((x*.05,y+.03,z-.01),(x*.075,y-.075,z+.055)) for x in (1,-1) for y,z in ((.75,.93),(.64,.98))] if i==0 else [((0,.90,.85),(0,.80,.945))],0,.07)
def hump(k,i):
    st=[[(-.675,.245,.985,.52),(-.80,.250,1.045,.56),(-.925,.225,1.085,.62)],[(-.85,.225,1.110,.60),(-.97,.225,1.200,.66),(-1.105,.190,1.225,.73)],[(-1.03,.190,1.150,.66),(-1.17,.165,1.170,.68),(-1.31,.110,1.090,.72),(-1.42,.030,.960,.78)]][i]
    S,mid=plate(k,st,3 if i<2 else 4,7 if i<2 else 5,21+i,.038,cold=.24)
    if i==2: ring(k,(0,-1.385,.850),(0,1,0),.092,.06,.030,'steel',9,1);gem(k,(0,-1.33,.850),(0,-1.445,.850),.058,'glow',6,.03)                              # an ember in an iron ring closes the tail
    for j in range(3 if i!=1 else 4):
        t=(j+.3)/3.4;p=S(t,.5);spikes(k,[(p+[0,.035,-.015],p+A([0,-.085,.085-.02*i]))],0,.088)
        for x in (.27,.73): q=S(min(t+.1,1),x);n=nor(S,min(t+.1,1),x,mid);spikes(k,[(q+[0,.03,0],q+n*.060+A([0,-.080,.02]))],0,.070,'stone',np.cross(n,[0,1.,0])) if k.lod==0 else None
def prow(k):
    st=[(.915,.220,.800,.275),(1.03,.222,.775,.255),(1.16,.195,.705,.255),(1.29,.152,.610,.275),(1.40,.108,.525,.305),(1.455,.060,.470,.350)];S,mid=plate(k,st,5,7,31,.036,lim=112,chin=.10);mid=A([0,1.15,.45])
    for x in (1,-1):
        blade(k,(x*.055,1.33,.620),(x*.215,1.00,.835),(x*.35,.1,1),.115,.050,'stone',True);gem(k,(x*.135,1.255,.600),(x*.196,1.135,.655),.022,'glow',6,.05);blade(k,(x*.17,1.05,.77),(x*.265,.90,.905),(x*.6,0,1),.085,.036,'stone',True)
        blade(k,(x*.215,1.10,.47),(x*.300,.945,.50),(x,0,.2),.10,.040,'stone',True);blade(k,(x*.200,1.16,.34),(x*.265,1.02,.285),(x,0,-.3),.085,.034,'stone',True)
        for j in range(3): y=1.36-j*.09;blade(k,(x*(.075+.028*j),y,.315),(x*(.080+.028*j),y+.012,.235),(x,0,0),.040,.018,'bone',True,0)
    blade(k,(0,1.385,.535),(0,1.475,.735),(1,0,0),.115,.050,'stone',True);blade(k,(0,1.255,.640),(0,1.250,.775),(1,0,0),.080,.036,'stone',True)
    box(k,(-.112,1.425,.300),(.112,1.468,.425),'steel',.012);rivets(k,[(x*.085,1.468,z) for x in (1,-1) for z in (.325,.40)],(0,1,0),.012,'brass');bead(k,line((-.10,1.469,.3625),(.10,1.469,.3625),2),(0,1,0),.03,.012,'dark',0,raw=True)
def skirt(k):
    def S(u,v): y=lerp(-1.0,.965,u);x=np.interp(y,[-1.,-.66,-.3,.2,.6,.965],[.245,.285,.275,.275,.285,.235]);return A([x+.050*math.sin(v*2.6+.25),y,lerp(.392,.185,v)])
    mid=A([0,0,.30]);S2=S;under(k,S2,18,3,'glow',mid,.002,pick=lambda u,v:rnd(int(u*9),1,5)>.40,lining=True);cells(k,S2,9,2,.055,.030,'stone',mid,41,.18)
    q=np.linspace(0,1,(15,6)[k.lod]);k.tube(A([S(u,1.)+[.004,0,-.006] for u in q]),.014,(6,4)[k.lod],'steel',rnd=.5,keep=1);k.tube(A([S(u,0.)+[-.004,0,.006] for u in q]),.010,(5,4)[k.lod],'steel',rnd=.5,keep=1)
    for u in np.linspace(.06,.94,7) if not k.lod else (): p,e=S(u,0.),S(u,1.);bead(k,A([p+[.012,0,.004],S(u,.5)+[.030,0,0],e+[.012,0,-.004]]),(1,0,0),.030,.016,'steel',0,raw=True);rivets(k,[S(u,.5)+[.046,0,0]],(1,0,0),.011,'brass')
def arms(k):
    for x in (1,-1):
        P=[(x*.090,.74,.36),(x*.090,1.14,.36)];k.tube(P,.018,(7,4)[k.lod],'chrome',rnd=.5,keep=1);k.tube([(x*.09,.74,.36),(x*.09,.93,.36)],.030,(7,4)[k.lod],'steel',rnd=.5,keep=1);[ring(k,(x*.09,y,.36),(0,1,0),.036,.020,.012,'brass',10,0) for y in (.77,.91)]
        P=A([(x*.290,.52,.345),(x*.262,.74,.405),(x*.185,.955,.460)]);k.tube(P,.026,(7,4)[k.lod],'dark',rnd=.5,keep=1);[ring(k,p,(0,1,0),.036,.034,.014,'steel',9,0) for p in P]

# ================================================================== Coilrunner: storm in copper
def coiltail(k):
    k.tube([(0,.03,0),(0,-.52,0)],.016,(7,4)[k.lod],'steel',rnd=.5,keep=1)
    for i in range(4): y=-.035-i*.125;gem(k,(0,y+.045,0),(0,y-.065,0),.040-.003*i,'glow',6,.03);coil(k,(0,y+.040,0),(0,y-.060,0),.066-.005*i,.0085,4.5)
    for i in range(5): y=.022-i*.125;turn(k,(0,y,0),(0,1,0),[(.018,-.010),(.078-.005*i,-.010),(.082-.005*i,0),(.078-.005*i,.010),(.018,.010)],(12,6)[k.lod],'brass',keep=1)
    for x in (1,-1): k.tube([(x*.060,.025,-.045),(x*.045,-.49,-.035)],.008,5,'steel',rnd=.5,keep=0)
    if not k.lod: [box(k,(-.030,y-.02,-.10),(.030,y+.02,-.05),'dark',.005) for y in (-.04,-.42)]
def conduit(k):
    Y=[-.955,-.57,.42,.955];X=[.232,.248,.248,.215];f=lambda y:float(np.interp(y,Y,X));q=np.linspace(-.955,.955,(13,5)[k.lod]);k.tube([(f(y),y,.338) for y in q],.013,(6,4)[k.lod],'dark',rnd=.5,keep=1)
    for i,y in enumerate(Y): gem(k,(f(y)+.004,y-.038,.338),(f(y)+.004,y+.038,.338),.026,'glow',6,.02);[ring(k,(f(y),y+s*.034,.338),(0,1,0),.029,.014,.012,'brass',10) for s in (1,-1)]
    for a,b in ((-.86,-.66),(.52,.72)): coil(k,(f(a),a,.338),(f(b),b,.338),.024,.0065,9)
    for y in (-.35,-.05,.25) if not k.lod else (): ring(k,(f(y),y,.338),(0,1,0),.022,.030,.010,'steel',8)
def shock(k):
    a,b=A([.228,.285,.470]),A([.222,.660,.590]);d=unit(b-a);k.tube([a,b],.014,(7,4)[k.lod],'chrome',rnd=.5,keep=1);gem(k,a+d*.05,b-d*.05,.022,'glow',6,.05);coil(k,a+d*.035,b-d*.035,.043,.0088,8)
    for p in (a+d*.018,b-d*.018): turn(k,p,d,[(.012,-.016),(.048,-.016),(.053,0),(.048,.016),(.012,.016)],(12,6)[k.lod],'brass',keep=1)
    for i in range(6 if not k.lod else 3): t=i/(5. if not k.lod else 2.);p=A([.215+.01*(i%2),lerp(.80,.42,t),lerp(.60,.70,t)]);blade(k,p,p+A([.060,-.165,.055+.03*(i%2)]),(1,.2,.4),.068,.020,('crystal','membrane')[i%2],True)
def coilnose(k):
    ring(k,(0,.965,.584),(0,1,0),.128,.040,.020,'steel',16);coil(k,(0,.935,.584),(0,.995,.584),.126,.008,4) if not k.lod else None
    S=loft([(.60,.205,.905,.56),(.76,.200,.850,.53),(.92,.150,.755,.52),(1.05,.085,.680,.56)],.82,86);mid=A([0,.8,.55]);under(k,S,6,8,'membrane',mid,.004);scales(k,S,5,8,.115,.082,.020,('crystal','membrane','crystal'),mid,9,u0=.10,u1=.98,v0=.05,v1=.95,grow=.6)
    O=A([0,1.175,.710])
    for x in (1,-1):
        horn(k,[(x*.060,.97,.700),(x*.150,1.070,.865),(x*.150,1.215,.895),(x*.085,1.300,.835)],.020,'crystal',6);blade(k,(x*.093,1.290,.848),(x*.020,1.345,.770),(x,0,.4),.050,.016,'crystal',True)
        horn(k,[(x*.080,.98,.560),(x*.150,1.090,.500),(x*.140,1.215,.525),(x*.085,1.280,.585)],.017,'crystal',6);blade(k,(x*.090,1.272,.575),(x*.022,1.325,.640),(x,0,-.4),.044,.014,'crystal',True)
        horn(k,[(x*.10,.90,.79),(x*.17,.86,.93),(x*.24,.76,1.045)],.022,'crystal',5);gem(k,(x*.120,.960,.660),(x*.166,.880,.690),.016,'glow',6,.04)
    for i in range(3 if not k.lod else 2): blade(k,(0,.95-.13*i,.745+.055*i),(0,.84-.13*i,.875+.05*i),(1,0,0),.085,.020,'crystal',True)
def coilorb(k):
    n,m=((7,10),(4,6))[k.lod];V=[(math.sin(a)*math.cos(b)*.05,math.sin(a)*math.sin(b)*.05,math.cos(a)*.05) for a in np.linspace(0,math.pi,n) for b in np.linspace(0,2*math.pi,m,endpoint=False)];put(k,V,[(i*m+j,i*m+(j+1)%m,(i+1)*m+(j+1)%m,(i+1)*m+j) for i in range(n-1) for j in range(m)],V,'glow')
    if not k.lod: [hoop(k,(0,0,0),d,[(.054,-.005),(.066,-.005),(.066,.005),(.054,.005)],16,'copper',0) for d in ((1,.3,0),(0,.4,1))]
def spine(k):
    blade(k,(0,.02,-.01),(0,-.165,.30),(1,0,0),.105,.022,'crystal',True,1,.40,.36);[blade(k,(x*.012,.0,-.005),(x*.070,-.130,.185),(x,0,.2),.060,.016,'membrane' if x>0 else 'crystal',True,1) for x in (1,-1)]
    if not k.lod: blade(k,(0,.045,0),(0,.005,.135),(1,0,0),.05,.018,'crystal',True,0);turn(k,(0,0,-.012),(0,0,1),[(.044,-.01),(.046,.008),(.034,.022),(.0,.024)],9,'brass',keep=0)
def coilfin(k):
    wing(k,.52,.36,.10,.30,.40,True,6,.17,.95,'membrane','crystal',('crystal','membrane'))
    if not k.lod: gem(k,(.10,-.02,.012),(.36,-.17,.012),.006,'glow',5,.05);ring(k,(.0,.03,0),(1,0,0),.045,.05,.014,'brass',10);coil(k,(.03,.115,.0),(.17,.055,.0),.027,.006,6)

# ================================================================== service parts of cars
def bar(k):
    """light bar 1.10 wide: open houses for two lenses (their own part), brass ends and a cut stone in the middle"""
    box(k,(-.555,-.115,.0),(.555,.115,.045),'dark',.012);box(k,(-.555,-.105,.170),(.555,.105,.192),'steel',.008)
    for x in (1,-1): box(k,(x*.530,-.112,.03),(x*.575,.112,.186),'brass',.014);box(k,(x*.052,-.108,.03),(x*.070,.108,.18),'steel',.006);[k.tube([(x*q,y,.04),(x*q,y,.178)],.006,5,'steel',rnd=.5,keep=0) for q in (.19,.31,.42) for y in (.112,-.112)];box(k,(x*.36,-.08,-.05),(x*.42,.08,.004),'steel',.008);blade(k,(x*.565,0,.10),(x*.625,0,.215),(0,1,0),.07,.022,'brass',True,1)
    box(k,(-.050,-.10,.04),(.050,.10,.175),'dark',.010)
    for s in (1,-1): gem(k,(0,s*.112,.065),(0,s*.112,.155),.028,'glow',6,.03);bead(k,A([(-.036,s*.102,.06),(-.036,s*.102,.13),(0,s*.102,.172),(.036,s*.102,.13),(.036,s*.102,.06)]),(0,s,0),.014,.010,'brass',0,raw=True)
def lens(k):
    """one ribbed glass, centred: 0.46 wide, 0.12 high, 0.19 deep"""
    n=(11,3)[k.lod];X=np.linspace(-.228,.228,n*2+1);P=[]
    for i,x in enumerate(X): r=1. if i%2 else .90;P.append([(x,y*r,z*(.94 if i%2==0 else 1.)) for y,z in ((-.095,-.058),(-.098,.02),(-.070,.058),(.070,.058),(.098,.02),(.095,-.058))])
    sheet(k,A(P),'lamp',(0,0,1.),1);[solid(k,P[e],[(0,1,2,3,4,5)],'lamp',(0,0,0)) for e in (0,-1)]
def push(k):
    """push bar 1.10 wide, 0.44 high, its middle at the origin, 0.06 in front of the bumper"""
    for z,w in ((.19,.50),(.03,.55),(-.15,.52)): k.tube([(-w,-.07,z),(-w+.05,.0,z),(-w*.4,.022,z),(w*.4,.022,z),(w-.05,.0,z),(w,-.07,z)],.022,(8,5)[k.lod],'steel',rnd=.5,keep=1)
    for x in (1,-1):
        P=[(x*.27,.020,-.215),(x*.255,.030,0),(x*.22,.020,.205),(x*.20,-.02,.245)];k.tube(P,.026,(8,5)[k.lod],'dark',rnd=.5,keep=1);box(k,(x*.235,.030,-.17),(x*.290,.062,.17),'rubber',.010);rivets(k,[(x*.2625,.062,z) for z in (-.12,.0,.12)],(0,1,0),.010,'brass')
        box(k,(x*.24,-.13,-.06),(x*.285,.01,-.02),'steel',.006);ring(k,(x*.52,-.022,.03),(1,0,0),.030,.03,.010,'brass',10,0)
    for i in range(9): x=-.18+.045*i;k.tube([(x,.012,-.15),(x,.022,.03),(x,.012,.19)],.0065,5,'brass',rnd=.5,keep=0)
    gem(k,(0,.040,.0),(0,.040,.075),.026,'glow',6,.02)
def word(k,text,size,y,side,slot):
    import bpy
    c=bpy.data.curves.new('w','FONT');c.body=text;c.size=size;c.align_x='CENTER';c.align_y='CENTER';o=bpy.data.objects.new('w',c);bpy.context.scene.collection.objects.link(o);m=o.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh();m.calc_loop_triangles()
    P=[A([-v.co.x*side,side*y,v.co.y+.0975]) for v in m.vertices];F=[tuple(q.vertices) for q in m.loop_triangles];E=[tuple(e.vertices) for e in m.edges if sum(set(e.vertices)<=set(f) for f in F)==1];d=A([0,-side*.007,0]);V=[];N=[];G=[]
    for f in F: G.append(tuple(range(len(V),len(V)+3)));V+=[P[q] for q in f];N+=[(0,side,0)]*3
    put(k,V,G,N,slot)
    if k.lod==0:
        for a,b in E: q=[P[a],P[b],P[b]+d,P[a]+d];h=[p for f in F if a in f and b in f for p in f if p not in (a,b)][0];n=np.cross(P[b]-P[a],d);n=n if (n*(P[a]-P[h])).sum()>0 else -n;put(k,q,[(0,1,2,3)],[unit(n)]*4,slot)
    bpy.data.objects.remove(o);bpy.data.curves.remove(c)
def taxi(k):
    """roof sign 0.52 wide, 0.24 high, standing on the roof: a small lit chapel roof in brass"""
    box(k,(-.270,-.100,.0),(.270,.100,.030),'dark',.008);box(k,(-.235,-.070,.030),(.235,.070,.165),'lamp',0);[word(k,'TAXI',.135,.077,s,'dark') for s in (1,-1)]
    for x in (1,-1):
        for y in (1,-1): k.tube([(x*.243,y*.078,.02),(x*.243,y*.078,.180)],.012,6,'brass',rnd=.5,keep=1);gem(k,(x*.243,y*.078,.175),(x*.243,y*.078,.245),.014,'brass',6,.02)
        box(k,(x*.250,-.10,-.03),(x*.215,.10,.004),'steel',.006)
    for y in (1,-1): bead(k,line((-.245,y*.072,.040),(.245,y*.072,.040),2),(0,y,0),.020,.012,'brass',1,raw=True);bead(k,line((-.245,y*.072,.162),(.245,y*.072,.162),2),(0,y,0),.020,.012,'brass',1,raw=True)
    solid(k,[(-.262,-.098,.170),(.262,-.098,.170),(.262,.098,.170),(-.262,.098,.170),(-.215,0,.232),(.215,0,.232)],[(0,1,5,4),(2,3,4,5),(0,4,3),(1,2,5),(0,1,2,3)],'dark',A([0,0,.18]));k.tube([(-.215,0,.232),(.215,0,.232)],.010,6,'brass',rnd=.5,keep=1);gem(k,(0,0,.225),(0,0,.300),.018,'glow',6,.03)

W=lambda *q,**w:(lambda k:wing(k,*q,**w));I=lambda f,i:(lambda k:f(k,i))
PARTS={'fuse_vent_head':(venthead,1,.35,False),'fuse_vent_flank':(ventflank,2,.25,False),'fuse_vent_tail':(venttail,3,.25,False),'fuse_vent_fin':(ventfin,4,.25,False),'fuse_vent_vane':(ventvane,5,.2,False),'fuse_vent_orb':(ventorb,6,.15,False),'fuse_strut':(strut,7,.3,False),
 'fuse_vent_wing0':(W(.50,.42,.36,.04,.30),8,.25,False),'fuse_vent_wing1':(W(.48,.36,.28,.05,.30),9,.25,False),'fuse_vent_wing2':(W(.42,.28,.06,.14,.35,True,6,.18),10,.25,False),
 'fuse_kiln_front0':(I(frontplate,0),11,.3,False),'fuse_kiln_front1':(I(frontplate,1),12,.3,False),'fuse_kiln_hump0':(I(hump,0),13,.3,False),'fuse_kiln_hump1':(I(hump,1),14,.3,False),'fuse_kiln_hump2':(I(hump,2),15,.3,False),
 'fuse_kiln_prow':(prow,16,.35,False),'fuse_kiln_skirt':(skirt,17,.25,False),'fuse_kiln_arms':(arms,18,.25,False),
 'fuse_coil_tail':(coiltail,19,.2,False),'fuse_coil_conduit':(conduit,20,.2,False),'fuse_coil_shock':(shock,21,.2,False),'fuse_coil_nose':(coilnose,22,.3,False),'fuse_coil_orb':(coilorb,23,.15,False),'fuse_coil_spine':(spine,24,.2,False),'fuse_coil_fin':(coilfin,25,.25,False),
 'serv_bar':(bar,26,.25,False),'serv_lens':(lens,27,.2,False),'serv_push':(push,28,.25,False),'serv_taxi':(taxi,29,.25,False)}
def only(fn): return lambda k:fn(k) if k.lod<2 else None
kit_fleet.PARTS={n:(only(q[0]),)+q[1:] for n,q in PARTS.items()}
if __name__=='__main__':
    a=sys.argv[sys.argv.index('--')+1:]
    for q in (list(PARTS) if a[1]=='all' else [n for n in PARTS if any(n.startswith(w) for w in a[1:])]):
        try: kit_fleet.made(q,a[0])
        except Exception as e:
            import traceback;print('KIT FAILED',q);traceback.print_exc()
