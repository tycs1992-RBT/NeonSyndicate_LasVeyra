"""Armour, hover cars and hover bikes of the Look Revamp, all original.
blender -b --factory-startup -P kit_metal.py -- <out folder> <preview folder or -> <part> [<part> ...]
Space: x right, y forward, z up, metres. Slots: paint glass chrome dark leather accent glow steel brass."""
import sys,os,math; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import numpy as np, kitlib
from kitlib import *
kitlib._COL.update(paint=(.22,.34,.42),glass=(.05,.07,.09),chrome=(.62,.62,.64),dark=(.07,.07,.08),leather=(.30,.18,.11),accent=(.8,.8,.78),glow=(.3,.9,1),steel=(.42,.44,.47),brass=(.62,.46,.22))

def mono(X,Y,x):
    """a smooth curve through the points that never overshoots"""
    X=np.asarray(X,float);Y=np.asarray(Y,float);x=np.asarray(x,float);h=np.diff(X);d=np.diff(Y)/h;m=np.zeros(len(X))
    with np.errstate(all='ignore'): m[1:-1]=np.where(d[:-1]*d[1:]>0,2*d[:-1]*d[1:]/(d[:-1]+d[1:]),0)
    m[0]=d[0];m[-1]=d[-1];i=np.clip(np.searchsorted(X,x)-1,0,len(h)-1);t=(x-X[i])/h[i]
    return (2*t**3-3*t**2+1)*Y[i]+(t**3-2*t**2+t)*h[i]*m[i]+(-2*t**3+3*t**2)*Y[i+1]+(t**3-t**2)*h[i]*m[i+1]
def grid(k,a,b,n,*must):
    n=max(4,int(n/(1,1.7,2.8)[k.lod]));h=(b-a)/(n-1);m=np.array(sorted({a,b,*[q for q in must if a<q<b]}))
    return np.array(sorted([*m,*[x for x in np.linspace(a,b,n) if np.abs(m-x).min()>.45*h]]))
def lerp(a,b,t): return a+(b-a)*t

class Skin:
    """Half of a mirrored shell: rows along y, columns S from the bottom middle (0) round the side to the top middle (1);
    upper=True starts at the widest line. Stations: y, half width, top, bottom, height of the widest line, roundness."""
    def __init__(s,st,ys,S,taper=0.,upper=False):
        st=np.array(st,float);s.y=np.asarray(ys,float);s.S=np.asarray(S,float);q=[mono(st[:,0],st[:,c],s.y) for c in range(1,6)];P=[]
        a=np.linspace(0 if upper else -math.pi/2,math.pi/2,241)
        for i,y in enumerate(s.y):
            w,zt,zb,zc,n=[c[i] for c in q];x=w*np.abs(np.cos(a))**(2/n);v=np.sign(np.sin(a))*np.abs(np.sin(a))**(2/n);z=zc+np.where(v>0,(zt-zc)*v,(zc-zb)*v)
            if taper: x=x*(1-taper*np.clip((z-zc)/max(zt-zc,1e-6),0,1))
            l=np.concatenate([[0],np.cumsum(np.hypot(np.diff(x),np.diff(z)))]);l/=max(l[-1],1e-9);P.append(np.stack([np.interp(s.S,l,x),np.full(len(s.S),y),np.interp(s.S,l,z)],1))
        s.P=np.array(P);n=np.cross(np.gradient(s.P,axis=0),np.gradient(s.P,axis=1));n[:,-1,0]=0
        if not upper: n[:,0,0]=0
        s.N=n/np.maximum(np.linalg.norm(n,axis=2,keepdims=True),1e-9)
    def at(s,y,S,off=0.):
        i=int(np.clip(np.searchsorted(s.y,y)-1,0,len(s.y)-2));j=int(np.clip(np.searchsorted(s.S,S)-1,0,len(s.S)-2));t=(y-s.y[i])/(s.y[i+1]-s.y[i]);u=(S-s.S[j])/(s.S[j+1]-s.S[j])
        f=lambda A:(A[i,j]*(1-t)+A[i+1,j]*t)*(1-u)+(A[i,j+1]*(1-t)+A[i+1,j+1]*t)*u
        return f(s.P)+f(s.N)*off
    def put(s,k,pick,off=0.,inside=False,sides=(1,-1)):
        """pick(y, S) names the surface of each face, or None for a hole"""
        C=len(s.S);V=(s.P+s.N*off).reshape(-1,3);N=s.N.reshape(-1,3)*(-1 if inside else 1);g={}
        for i in range(len(s.y)-1):
            for j in range(C-1):
                m=pick((s.y[i]+s.y[i+1])/2,(s.S[j]+s.S[j+1])/2)
                if m: g.setdefault(m,[]).append((i*C+j,(i+1)*C+j,(i+1)*C+j+1,i*C+j+1))
        for m,F in g.items():
            for x in sides: k.add(V*[x,1,1],np.array(F),.5,True,m,flip=(x<0)!=inside,nrm=N*[x,1,1])
    def cap(s,k,row,slot,front,sides=(1,-1)):
        P=s.P[row];c=np.array([[0,P[0,1],P[:,2].mean()]])
        for x in sides:
            V=np.concatenate([P*[x,1,1],c]);k.add(V,[(j,j+1,len(P)) for j in range(len(P)-1)],.5,False,slot,flip=(x>0)!=front)
    def trim(s,k,pts,rad,slot,off=.002,keep=1,seg=5,sides=(1,-1),close=False):
        P=np.array([s.at(y,S,off) for y,S in pts]);P=np.concatenate([P,P[:1]]) if close else P
        for x in sides: k.tube(P*[x,1,1],rad,seg,slot,rnd=.5,keep=keep)
def loop(y0,y1,S0,S1,n=9):
    a=np.linspace(0,1,n);return [(lerp(y0,y1,t),S0) for t in a]+[(y1,lerp(S0,S1,t)) for t in a[1:]]+[(lerp(y1,y0,t),S1) for t in a[1:]]+[(y0,lerp(S1,S0,t)) for t in a[1:-1]]
def turn(k,c,d,prof,seg=16,slot='chrome',keep=2,smooth=True):
    """a turned piece round the axis d, its profile (radius, distance along d)"""
    n=len(k.V);k.lathe(0,0,prof,seg,slot,amt=0,keep=keep,smooth=smooth,rnd=.5);d=np.array(d,float);d/=np.linalg.norm(d);u=np.array([0,0,1.]) if abs(d[2])<.9 else np.array([0,1.,0]);u=u-d*(u@d);u/=np.linalg.norm(u);v=np.cross(d,u)
    for i in range(n,len(k.V)): k.V[i]=np.array(c,float)+k.V[i]@np.array([u,v,d])
def both(f):
    for x in(1,-1): f(x)
def pad(k,lo,hi,r=.05,slot='leather',warp=None): k.block(lo,hi,cell=.12,r=r,amt=0,chip=0,jit=0,rot=0,slot=slot,warp=warp)
def panel(k,c,u,v,nu,nv,f,slot,off=.004,edge=None):
    """a thin curved plate: f(a, b) gives the point, a and b from 0 to 1. Both faces and a rim."""
    nu=max(4,int(nu/(1,1.7)[min(k.lod,1)]));nv=max(3,int(nv/(1,1.7)[min(k.lod,1)]));P=np.array([[f(a,b) for b in np.linspace(0,1,nv)] for a in np.linspace(0,1,nu)]);N=np.cross(np.gradient(P,axis=0),np.gradient(P,axis=1));N/=np.maximum(np.linalg.norm(N,axis=2,keepdims=True),1e-9)
    if (N*(P-np.array(c))).sum()<0: N=-N;fl=True
    else: fl=False
    F=np.array([(i*nv+j,(i+1)*nv+j,(i+1)*nv+j+1,i*nv+j+1) for i in range(nu-1) for j in range(nv-1)]);A=(P+N*off).reshape(-1,3);B=(P-N*off).reshape(-1,3);n=N.reshape(-1,3)
    k.add(A,F,.5,True,slot,flip=fl,nrm=n);k.add(B,F,.5,True,slot,flip=not fl,nrm=-n)
    if edge: ring=[(i,0) for i in range(nu)]+[(nu-1,j) for j in range(1,nv)]+[(i,nv-1) for i in range(nu-2,-1,-1)]+[(0,j) for j in range(nv-2,-1,-1)];k.tube([P[i,j] for i,j in ring],edge[0],5,edge[1],cap=False,rnd=.5)
    return P,N

# ---------------------------------------------------------------- armour (the middle of each piece is the game's own pivot)
def helm(k,visor=False):
    R=np.array([.122,.146,.138]);C=np.array([0,-.004,-.004]);d=math.radians
    def P(az,t,g=0.):
        a=d(az)
        if t>=0: e=t*math.pi/2;h=math.cos(e)**.92;z=R[2]*math.sin(e)
        else: h=1-.05*t*t+(.24*t*t if abs(az)>112 else 0)*min(1,(abs(az)-112)/35 if abs(az)>112 else 0);z=.142*t
        return C+np.array([(R[0]+g)*h*math.sin(a),(R[1]+g)*h*math.cos(a),z+(g if t>.8 else 0)])
    face=50;lo=.10
    panel(k,C,0,0,45,12,lambda a,b:P(lerp(-180,180,a),lerp(lo,.999,b)),'steel',.003)                       # bowl
    panel(k,C,0,0,34,10,lambda a,b:P(lerp(face,360-face,a) if lerp(face,360-face,a)<=180 else lerp(face,360-face,a)-360,lerp(-.86+.22*math.exp(-((a-.5)/.16)**2),lo+.02,b)),'steel',.003,(.0042,'brass'))
    k.tube([P(a,lo,.005) for a in np.linspace(-180,180,41)],.0062,6,'brass',cap=False,rnd=.5)               # brow band
    if k.lod==0:
        for a in range(-165,180,22): turn(k,P(a,lo+.09,.002),P(a,lo+.09,1.)-P(a,lo+.09),[(.0052,0),(.0045,.003),(.0,.0052)],7,'brass',keep=0)
    crest=[P(0,t,.004) for t in np.linspace(.16,.98,12)]+[P(180,t,.004) for t in np.linspace(.98,.05,13)]
    k.tube(crest,.0095,6,'steel',rnd=.5);k.tube([p+(p-C)/np.linalg.norm(p-C)*.010 for p in crest],.0045,5,'brass',rnd=.5)
    both(lambda x:k.tube([P(x*(8+34*u),lerp(.18,.86,u),.004) for u in np.linspace(0,1,8)],.0035,5,'brass',keep=0,rnd=.5))
    f=P(0,lo+.13,.012);turn(k,f+[0,-.004,-.004],(0,1,0),[(.020,0),(.020,.004),(.013,.007)],6,'brass');turn(k,f,(0,1,0),[(.012,0),(.013,.006),(.0,.016)],6,'glow',smooth=False)
    for i in range(3): panel(k,C,0,0,16,4,lambda a,b,i=i:P(lerp(118,242,a) if lerp(118,242,a)<=180 else lerp(118,242,a)-360,-.62-.20*i-.24*b,.010+.004*i),'steel',.0022,(.0028,'brass') if i==2 else None)  # neck lames
    if visor:
        snout=lambda az,t:.010+.030*max(0,1-abs(az)/46)*(1 if t<0 else max(0,1-t*5))
        panel(k,C,0,0,25,8,lambda a,b:(lambda az,t:P(az,t,snout(az,t)))(lerp(-60,60,a),lerp(-.93,-.055,b)),'steel',.003,(.0045,'brass'))
        panel(k,C,0,0,25,4,lambda a,b:(lambda az,t:P(az,t,snout(az,t)))(lerp(-60,60,a),lerp(.035,.16,b)),'steel',.003,(.0045,'brass'))
        panel(k,C,0,0,21,3,lambda a,b:P(lerp(-52,52,a),lerp(-.07,.05,b),.004),'glow',.001)
        if k.lod==0:
            for r in range(3):
                for c in range(4+r):
                    for x in(1,-1): az=x*(10+c*8.5);t=-.34-.15*r;turn(k,P(az,t,snout(az,t)+.0025),P(az,t,1.)-P(az,t),[(.0040,0),(.0,.0012)],6,'dark',keep=0)
        both(lambda x:turn(k,P(x*66,.02,.008),(x,.25,0),[(.017,0),(.017,.005),(.010,.009)],10,'brass'))
    else:
        k.tube([P(0,.12,.010),P(0,-.10,.014),P(0,-.32,.018)],[.010,.0085,.0065],6,'steel',rnd=.5)              # nose guard
        both(lambda x:k.tube([P(x*face,t,.001) for t in np.linspace(.09,-.84,9)],.0050,6,'brass',rnd=.5))
def chest(k):
    C=np.array([0,-.115,0])
    def P(az,z,g=0.):
        a=math.radians(az);f=math.cos(a)>0;rx=.196-.030*max(0,(-z-.02)/.16)+.006*math.exp(-((z-.05)/.07)**2);ry=(.176+.020*math.exp(-((z-.045)/.075)**2)-.014*max(0,-z)/.17) if f else .168+.010*math.exp(-((z-.07)/.08)**2)
        ridge=.012*math.exp(-(az/7.)**2) if f else -.006*math.exp(-((180-abs(az))/12.)**2)
        n=2.5;h=(abs(math.cos(a))**n+abs(math.sin(a))**n)**(-1/n);return C+np.array([(rx+g)*h*math.sin(a),(ry+g+ridge)*h*math.cos(a),z])
    top=lambda az:.168-.060*math.exp(-(az/21.)**2)-.115*min(1,max(0,(abs(az)-40)/34.))**1.4
    panel(k,C,0,0,37,17,lambda a,b:(lambda az:P(az,lerp(-.165,top(az),b)))(lerp(-74,74,a)),'steel',.004,(.0058,'brass'))
    back=lambda q:.172-.045*math.exp(-(q/24.)**2)-.110*min(1,max(0,(abs(q)-42)/32.))**1.4
    panel(k,C,0,0,31,13,lambda a,b:(lambda q:P(180+q if q<0 else q-180,lerp(-.165,back(q),b)))(lerp(-72,72,a)),'steel',.004,(.0052,'brass'))
    for i in range(3): panel(k,C,0,0,25,4,lambda a,b,i=i:P(lerp(-70+3*i,70-3*i,a),-.150-.040*i-.050*b+.010*math.cos(lerp(-3.1,3.1,a))*(i==2),.010+.007*i+.004*b),'steel',.003,(.0038,'brass') if i==2 else None)
    both(lambda x:k.tube([P(x*z,lerp(.10,-.13,u),.007) for u,z in zip(np.linspace(0,1,9),[14,17,22,27,31,33,33,30,24])],.0034,5,'brass',keep=0,rnd=.5))
    for x in(1,-1):                                                                                           # shoulder straps and side buckles
        on=lambda s,z:min((P(x*(q if s>0 else 180-q),z,.007) for q in np.linspace(15,60,46)),key=lambda p:abs(abs(p[0])-.108))
        Q=np.array([on(1,.085),on(1,.128),(x*.116,.020,.172),(x*.122,-.040,.196),(x*.124,-.115,.206),(x*.122,-.190,.192),on(-1,.135),on(-1,.095)])
        panel(k,C,0,0,13,3,lambda a,b,Q=Q:np.array([np.interp(a,np.linspace(0,1,len(Q)),Q[:,c]) for c in range(3)])+[(b-.5)*.046,0,0],'leather',.004)
        turn(k,Q[1]+[0,.006,.006],(0,.7,.7),[(.013,0),(.012,.004),(.0,.008)],9,'brass',keep=1)
        for z in(-.03,-.11): panel(k,C,0,0,9,3,lambda a,b,z=z:P(x*lerp(66,112,a),z+(b-.5)*.030,.007),'leather',.003);turn(k,P(x*82,z,.011),(x,.1,0),[(.012,0),(.011,.004),(.0,.006)],4,'brass',keep=0,smooth=False)
    f=P(0,.062,.004);turn(k,f,(0,1,.1),[(.036,0),(.034,.006),(.024,.009)],4,'brass',smooth=False);turn(k,f+[0,.007,0],(0,1,.1),[(.020,0),(.021,.006),(.0,.020)],4,'glow',smooth=False)
def pauldron(k):
    C=np.array([-.012,0,-.03]);rot=math.radians
    def P(az,e,g=0.): a,b=rot(az),rot(e);return C+np.array([(.086+g)*math.cos(b)*math.cos(a),(.098+g)*math.cos(b)*math.sin(a),(.088+g)*math.sin(b)])
    panel(k,C,0,0,25,9,lambda a,b:P(lerp(-104,104,a),lerp(4,84,b)),'steel',.0035,(.0050,'brass'))
    for i in range(3): panel(k,C,0,0,23,4,lambda a,b,i=i:(lambda q:np.array([C[0]+(.090+.005*i+.004*b)*math.cos(q),(.102+.005*i+.004*b)*math.sin(q),C[2]+.012-.036*i-.048*b+.008*math.cos(q*1.0)]))(rot(lerp(-86+6*i,86-6*i,a))),'steel',.003,(.0040,'brass') if i==2 else None)
    k.tube([P(0,e,.004) for e in np.linspace(6,84,8)],.0050,6,'brass',rnd=.5)
    for a in(-58,-29,29,58): turn(k,P(a,16,.003),P(a,16,1.)-P(a,16),[(.0055,0),(.0,.0055)],7,'brass',keep=0)
    f=P(0,34,.005);d=P(0,34,1.)-P(0,34);turn(k,f,d,[(.017,0),(.015,.005)],6,'brass');turn(k,f+d*.004,d,[(.010,0),(.010,.004),(.0,.013)],6,'glow',smooth=False)

# ---------------------------------------------------------------- hover cars. zf is 0.3 of the length, as in the game's own wheel base
CARS=dict(
 sedan =dict(L=4.7,W=1.86,H=1.45,c=.20,r=.34,belt=.80,hn=.80,wn=.27,ht=.74,wt=.44,cab=(-1.62,-.95,.14,.88),door=(-.42,.70),n=2.8,m=3.5,taper=.14),
 hatch =dict(L=3.9,W=1.75,H=1.48,c=.20,r=.31,belt=.82,hn=.80,wn=.25,ht=.88,wt=.58,cab=(-1.84,-1.38,.00,.64),door=(-.70,.46),n=2.8,m=3.5,taper=.14),
 coupe =dict(L=4.85,W=1.94,H=1.33,c=.16,r=.355,belt=.73,hn=.76,wn=.28,ht=.62,wt=.36,cab=(-1.72,-.60,-.10,.60),door=(-.62,.56),n=2.7,m=3.5,taper=.15),
 wedge =dict(L=4.62,W=2.0,H=1.13,c=.14,r=.36,belt=.66,hn=.50,wn=.50,ht=.72,wt=.66,cab=(-1.35,-.45,.12,1.12),door=(-.42,.76),n=3.0,m=3.4,taper=.18),
 suv   =dict(L=4.75,W=1.98,H=1.82,c=.30,r=.415,belt=1.06,hn=1.04,wn=.40,ht=1.02,wt=.74,cab=(-2.26,-2.02,.12,.74),door=(-.74,.50),n=3.6,m=4.2,taper=.13),
 pickup=dict(L=5.3,W=1.98,H=1.83,c=.30,r=.425,belt=1.06,hn=1.04,wn=.40,ht=1.00,wt=.78,cab=(-.64,-.46,.34,.94),door=(-.22,.80),n=3.6,m=4.0,taper=.13),
 van   =dict(L=5.3,W=2.02,H=2.20,c=.20,r=.37,belt=1.08,hn=.96,wn=.48,ht=1.04,wt=.86,cab=(-2.60,-2.50,.92,1.56),door=(-.42,.78),n=3.6,m=4.6,taper=.09))
def car(k,name,door=False):
    q=CARS[name];L,W,H,c,r,belt,n=[q[i] for i in('L','W','H','c','r','belt','n')];b0,t0,t1,b1=q['cab'];d0,d1=q['door'];zf,zr=.3*L,-.3*L;wd=W/2-.085;h=2*r+(.17 if name!='wedge' else .09);cx=W/2-.205;top=belt+.07;mid=lambda a,b:b+.66*(a-b)
    st=[(-L/2,q['wt']*.62,q['ht']-.14,c+.24),(-L/2+.13,q['wt']*.94,q['ht']-.03,c+.12),(zr-.15,lerp(q['wt'],wd,.52),lerp(q['ht'],top,.55),c+.03),(min(d0,-.35),wd,top,c),(max(d1,.35),wd,top,c),(zf-.02,lerp(q['wn'],wd,.42),lerp(q['hn']+.05,top,.6),c+.01),(L/2-.30,q['wn']*1.18,q['hn']+.03,c+.06),(L/2-.07,q['wn'],q['hn']-.02,c+.10),(L/2,q['wn']*.86,q['hn']-.09,c+.15)]
    st=[(y,w,a,b,mid(a,b),n) for y,w,a,b in st];S0,S1=.36,.80
    tub=Skin(st,grid(k,-L/2,L/2,64,d0,d1,b0,b1),grid(k,0,1,30,S0,S1));wb=wd-.075;lo=belt-.035
    cs=[(b0,wb*.50,belt+.035),(lerp(b0,t0,.5),wb*.86,lerp(belt,H,.60)),(t0,wb*.97,H-.05),(lerp(t0,t1,.55),wb,H),(t1,wb*.99,H-.03),(lerp(t1,b1,.5),wb*.94,lerp(belt,H,.60)),(b1,wb*.72,belt+.035)]
    if name=='van': cs[0]=(b0,wb*.90,H-.16);cs[1]=(lerp(b0,t0,.5),wb*.96,H-.08)
    cp=round(d0+.03,4);win=(.10,.40);cab=Skin([(y,w,a,lo-.01,lo,q['m']) for y,w,a in cs],grid(k,b0,b1,46,t0,t1,cp-.03,cp+.03,t1+.06,b1-.06,t0-.05,b0+.10,d0,d1),grid(k,0,1,24,win[0],win[1],.47,.30),q['taper'],True)
    front=min(b1-.10,t1+.34*(b1-t1)+.06)
    def pc(y,S):
        if t1+.06<y<b1-.06 and S>.47: return 'glass'
        if win[0]<S<win[1]:
            if name=='van' and y<d0: return 'paint'
            if cp+.03<y<front: return 'glass'
            if (t0+.03 if t0+.03<cp-.10 else 9)<y<cp-.03: return 'glass'
        if name!='van' and b0+.10<y<t0-.05 and S>.47: return 'glass'
        return 'paint'
    isd=lambda y,S,l:d0<y<d1 and (S0<S<S1 if l=='tub' else S<.47)
    dy1=min(d1,front+.04)
    if door:
        tub.put(k,lambda y,S:'paint' if isd(y,S,'tub') else None,sides=(1,));tub.put(k,lambda y,S:'leather' if isd(y,S,'tub') else None,-.035,True,(1,))
        cab.put(k,lambda y,S:pc(y,S) if d0<y<dy1 and S<.47 else None,sides=(1,));cab.put(k,lambda y,S:'dark' if d0<y<dy1 and S<.47 and pc(y,S)=='paint' else None,-.022,True,(1,))
        cab.trim(k,loop(cp+.03,front,*win),.008,'dark',.002,1,sides=(1,),close=True);tub.trim(k,[(y,.685) for y in np.linspace(d0+.02,d1-.02,9)],.0085,'chrome',.004,sides=(1,))
        p=[tub.at(d0+.12+.14*t,.735,.012+.018*math.sin(math.pi*t)) for t in np.linspace(0,1,7)];k.tube(p,.0085,6,'chrome',rnd=.5);return
    tub.put(k,lambda y,S:None if isd(y,S,'tub') or (b0+.15<y<b1-.12 and S>.90) else 'paint');tub.cap(k,0,'paint',False);tub.cap(k,-1,'dark',True)
    cab.put(k,lambda y,S:None if d0<y<dy1 and S<.47 else pc(y,S));cab.put(k,lambda y,S:'leather' if pc(y,S)=='paint' and not (d0<y<dy1 and S<.47) else None,-.024,True)
    tub.put(k,lambda y,S:'leather' if b0+.1<y<b1+.05 and .30<S<.84 and not isd(y,S,'tub') else None,-.03,True)
    # seams, seals and bright work
    tub.trim(k,loop(d0,d1,S0,S1),.0052,'dark',-.001,close=True);cab.trim(k,[(t1+.06,s) for s in np.linspace(.47,1,8)],.009,'dark');cab.trim(k,[(b1-.06,s) for s in np.linspace(.47,1,8)],.012,'chrome');cab.trim(k,[(y,.47) for y in np.linspace(t1+.06,b1-.06,7)],.009,'dark')
    if name!='van':
        cab.trim(k,[(t0-.05,s) for s in np.linspace(.47,1,7)]+[],.008,'dark');cab.trim(k,[(b0+.10,s) for s in np.linspace(.47,1,7)],.010,'chrome')
        if t0+.03<cp-.10: cab.trim(k,loop(t0+.03,cp-.03,*win),.008,'dark',close=True)
    cab.trim(k,[(y,.02) for y in np.linspace(b0+.05,b1-.03,15)],.009,'chrome',.004)
    hood=np.linspace(b1+.04,L/2-.10,9);tub.trim(k,[(y,.89) for y in hood],.0045,'dark',0.);tub.trim(k,[(b1+.04,s) for s in np.linspace(.89,1,5)],.0045,'dark',0.)
    P=[tub.at(y,1,.006) for y in np.linspace(b1+.06,L/2-.05,9)];k.tube(P,.0085,6,'chrome',rnd=.5)
    if name!='van': P=[tub.at(y,1,.006) for y in np.linspace(-L/2+.03,b0-.05,7)];(k.tube(P,.0075,6,'chrome',rnd=.5) if name!='pickup' else None)
    for a,b in((-L/2+.35,d0-.02),(d1+.02,zf+.15)): tub.trim(k,[(y,.685) for y in np.linspace(a,b,9)],.0085,'chrome',.004)
    for i in range(8): y=d1+.10+i*.052;tub.trim(k,[(y+.028,.745),(y,.80),(y-.012,.845)],.0065,'dark',.001,0)
    # fenders over the hover pads
    cut=r*.92
    def fender(st,side_lamp):
        st=np.array(st,float);ys=grid(k,st[0,0],st[-1,0],30);w=mono(st[:,0],st[:,1],ys);t=mono(st[:,0],st[:,2],ys);a=np.linspace(0,math.pi,(17,11,7)[k.lod]);e=2/2.5
        P=np.stack([cx+w[:,None]*np.sign(np.cos(a))*np.abs(np.cos(a))**e,np.repeat(ys[:,None],len(a),1),cut+(t-cut)[:,None]*np.abs(np.sin(a))**e],2);N=np.cross(np.gradient(P,axis=0),np.gradient(P,axis=1));N/=np.maximum(np.linalg.norm(N,axis=2,keepdims=True),1e-9);C=len(a)
        F=np.array([(i*C+j,(i+1)*C+j,(i+1)*C+j+1,i*C+j+1) for i in range(len(ys)-1) for j in range(C-1)])
        for x in(1,-1):
            k.add(P.reshape(-1,3)*[x,1,1],F,.5,True,'paint',flip=x<0,nrm=N.reshape(-1,3)*[x,1,1]);k.add((P-N*.014).reshape(-1,3)*[x,1,1],F,.5,True,'dark',flip=x>0,nrm=-N.reshape(-1,3)*[x,1,1])
            k.tube(np.concatenate([P[:,0],P[::-1,-1][:1]])*[x,1,1],.0085,5,'chrome',rnd=.5,keep=1)
            m=[P[i,(C-1)//2-1]+N[i,(C-1)//2-1]*.003 for i in range(len(ys)//5,len(ys)*4//5)];k.tube(np.array(m)*[x,1,1],.0055,5,'chrome',rnd=.5,keep=0)
    lampy=min(zf+.70,L/2-.12);lz=lerp(cut,h,.60)
    fender([(zf-.98,.035,cut+.05),(zf-.62,.12,lerp(cut,h,.52)),(zf-.20,.185,lerp(cut,h,.93)),(zf+.08,.20,h),(zf+.40,.195,lerp(cut,h,.95)),(lampy-.10,.165,lerp(cut,h,.86)),(lampy-.01,.115,lerp(cut,h,.72))],1)
    fender([(max(zr-.86,-L/2+.04),.05,cut+.10),(zr-.55,.135,lerp(cut,h,.66)),(zr-.12,.19,lerp(cut,h,.97)),(zr+.12,.195,h),(zr+.48,.165,lerp(cut,h,.80)),(zr+.86,.07,lerp(cut,h,.36)),(zr+1.02,.03,cut+.04)],0)
    both(lambda x:(turn(k,(x*cx,lampy-.16,lz),(0,1,0),[(.055,0),(.095,.05),(.108,.13),(.108,.165),(.098,.180),(.090,.172)],20,'chrome'),turn(k,(x*cx,max(zr-.80,-L/2+.10),lerp(cut,h,.55)),(0,-1,.12),[(.05,0),(.062,.05),(.062,.07),(.052,.076)],16,'chrome')))
    both(lambda x:pad(k,(min(x*(wd-.06),x*(W/2-.005)),zr+.72,cut-.055),(max(x*(wd-.06),x*(W/2-.005)),zf-.74,cut-.02),.012,'dark'))
    both(lambda x:k.tube([(x*(W/2-.002),y,cut-.036) for y in np.linspace(zr+.72,zf-.74,5)],.012,6,'chrome',rnd=.5))
    # the pointed grille, bumpers with small spires, a crystal on the nose
    a,zb,zs,zt=q['wn']*.62,c+.20,lerp(c+.2,q['hn'],.50),q['hn']-.045;y=L/2+.010;R=1.22*a;top0=math.sqrt(R*R-(R-a)**2);arch=lambda x:zs+(zt-zs)*math.sqrt(max(0,R*R-(abs(x)+R-a)**2))/top0
    xs=np.concatenate([np.linspace(a,-a,17)]);k.tube([(a,y,zb)]+[(x,y+.006,arch(x)) for x in xs]+[(-a,y,zb),(a,y,zb)],.0135,7,'chrome',rnd=.5)
    for x in np.linspace(-a,a,9 if a<.25 else 13)[1:-1]: k.tube([(x,y+.004,zb),(x,y+.010,arch(x)-.006)],.0052,5,'chrome',rnd=.5,keep=1)
    k.tube([(0,y+.012,zb),(0,y+.014,zt)],.010,6,'chrome',rnd=.5)
    for s,yb in((1,L/2+.035),(-1,-L/2-.035)):
        t=np.linspace(-1,1,17);bz=c+.13;k.tube([(u*(W/2-.05),s*abs(yb)+s*.085*(1-u*u)-s*.16*max(0,abs(u)-.8)/.2,bz) for u in t],.030,8,'chrome',rnd=.5)
        for x in(-.26,.26): turn(k,(x,s*(abs(yb)+.085),bz-.07),(0,0,1),[(.018,0),(.030,.04),(.030,.10),(.016,.14),(.0,.20)],8,'chrome')
        k.tube([(0,s*(abs(yb)+.06),bz),(0,s*(L/2-.30),bz)],.03,6,'dark',rnd=.5,keep=1)
    m=tub.at(L/2-.16,1,0);turn(k,m,(0,-.35,1),[(.022,-.01),(.022,.012),(.010,.022)],8,'chrome');turn(k,m,(0,-.35,1),[(.0,.018),(.017,.055),(.009,.115),(.0,.165)],5,'glow',smooth=False)
    pad(k,(-.24,-L/2-.045,c+.26),(.24,-L/2+.05,c+.38),.01,'chrome');both(lambda x:(turn(k,(x*q['wt']*.60,-L/2+.10,c+.16),(0,-1,0),[(.055,0),(.075,.10),(.082,.19),(.070,.20),(.058,.12)],14,'chrome'),turn(k,(x*q['wt']*.60,-L/2-.02,c+.16),(0,-1,0),[(.060,0),(.0,.012)],14,'glow')))
    # inside
    fl=c+.075;sz=dict(sedan=0.,hatch=-.25,coupe=-.02,wedge=.326,suv=-.255,pickup=.431,van=-.02)[name]
    k.block((-wd+.07,max(b0,-L/2+.3),fl-.03),(wd-.07,b1+.05,fl),faces='zZ',cell=.4,r=.01,amt=0,chip=0,jit=0,rot=0,slot='dark');k.block((-wd+.06,b1+.02,fl-.05),(wd-.06,b1+.06,belt-.02),faces='yY',cell=.4,r=.01,amt=0,chip=0,jit=0,rot=0,slot='dark');k.block((-wd+.06,max(b0,-L/2+.3)-.02,fl-.05),(wd-.06,max(b0,-L/2+.3)+.02,belt-.04),faces='yY',cell=.4,r=.01,amt=0,chip=0,jit=0,rot=0,slot='dark');pad(k,(-wd+.10,b1-.22,belt-.20),(wd-.10,b1+.02,belt+.015),.05,'leather')
    for x in(-.40,.40):
        pad(k,(x-.23,sz-.30,fl+.09),(x+.23,sz+.24,fl+.25),.05);pad(k,(x-.22,-.055,0),(x+.22,.055,.56),.05,warp=lambda V,x=x:np.stack([V[:,0],V[:,1]+sz-.30-V[:,2]*.26,V[:,2]+fl+.16],1))
    if name in('sedan','hatch','suv'): pad(k,(-wd+.14,sz-1.30,fl+.09),(wd-.14,sz-.82,fl+.27),.05);pad(k,(-wd+.14,sz-1.44,fl+.18),(wd-.14,sz-1.30,fl+.74),.05)
    wh=np.array([-.40,min(b1-.30,sz+.52),belt+.03]);ax=np.array([0,-.82,.57]);u=np.array([1.,0,0]);v=np.cross(ax,u);k.tube([wh+(u*math.cos(t)+v*math.sin(t))*.165 for t in np.linspace(0,2*math.pi,21)],.0115,6,'dark',cap=False,rnd=.5,keep=1);k.tube([wh-u*.16,wh+u*.16],.008,5,'chrome',rnd=.5,keep=0);k.tube([wh,wh-ax*.30],.016,6,'chrome',rnd=.5,keep=1)
    for x in(-.50,-.40,-.30): turn(k,(x,b1-.222,belt-.07),(0,-1,.2),[(.040,0),(.040,.010),(.034,.012)],12,'chrome',keep=0)
    if name=='pickup':
        e0,e1=-L/2+.16,b0-.04;both(lambda x:pad(k,(min(x*(wd-.01),x*(wd-.09)),e0,belt-.06),(max(x*(wd-.01),x*(wd-.09)),e1,belt+.17),.03,'paint'));pad(k,(-wd+.05,e0-.05,belt-.10),(wd-.05,e0+.03,belt+.17),.03,'paint')
        for x in np.linspace(-wd+.10,wd-.24,6): k.block((x,e0+.03,belt+.045),(x+.27,e1,belt+.085),r=.008,cell=.5,amt=.002,chip=0,jit=.001,rot=0,slot='leather')
        both(lambda x:k.tube([(x*(wd-.05),y,belt+.185) for y in np.linspace(e0,e1,5)],.013,6,'chrome',rnd=.5))
    if name in('suv','van'): both(lambda x:k.tube([(x*wb*.70,b0+.45,H-.03),(x*wb*.70,b0+.55,H+.045),(x*wb*.70,t1-.25,H+.045),(x*wb*.70,t1-.12,H-.02)],.014,6,'chrome',rnd=.5))

# ---------------------------------------------------------------- hover bikes, on the numbers of BikeModels.ShapeFor
BIKES=dict(
 sport  =dict(zf=.70,zr=-.66,pr=.19,py=.30,hb=.40,hw=.19,s0=-.52,s1=-.02,sy=.86,p0=-.86,py2=.93,t1=.42,tt=.98,nz=1.05,nt=.66,nb=.46,tz=-1.05,ttp=.98,by=1.0,bz=.36,px=.22,pgy=.44,pz=-.06,scr=1.14),
 cruiser=dict(zf=.86,zr=-.80,pr=.23,py=.32,hb=.36,hw=.24,s0=-.55,s1=.0,sy=.76,p0=-.90,py2=.86,t1=.50,tt=.96,nz=1.20,nt=.78,nb=.48,tz=-1.20,ttp=.86,by=1.12,bz=.42,px=.28,pgy=.40,pz=.25,scr=1.22),
 courier=dict(zf=.62,zr=-.60,pr=.17,py=.29,hb=.40,hw=.17,s0=-.45,s1=.0,sy=.85,p0=-.76,py2=.90,t1=.36,tt=.94,nz=.97,nt=.72,nb=.48,tz=-.97,ttp=.92,by=1.03,bz=.32,px=.21,pgy=.44,pz=-.05,scr=1.08))
def bike(k,name):
    s=BIKES[name];w=s['hw'];n=2.4;mid=lambda a,b,t=.6:b+t*(a-b);sy=s['sy']-.035;hd=np.array([0,s['bz']+.03,s['by']-.10])
    def sk(st,rows=34,cols=18): st=[(y,a,t,b,mid(t,b),n) for y,a,t,b in st];return Skin(st,grid(k,st[0][0],st[-1][0],rows),grid(k,0,1,cols))
    tank=sk([(s['s1']-.10,w*.42,sy+.02,s['hb']+.24),(s['s1']+.02,w*.72,s['tt']-.05,s['hb']+.20),(lerp(s['s1'],s['t1'],.5),w*1.02,s['tt'],s['hb']+.19),(s['t1'],w*.90,s['tt']-.05,s['hb']+.22),(s['t1']+.10,w*.55,s['tt']-.14,s['hb']+.28)]);tank.put(k,lambda y,S:'paint');tank.cap(k,-1,'paint',True)
    tail=sk([(s['tz']+.01,w*.16,s['ttp']-.03,s['ttp']-.13),(s['tz']+.16,w*.42,s['ttp'],s['ttp']-.20),(s['p0'],w*.62,s['py2']-.055,s['sy']-.24),(s['s0'],w*.80,sy-.03,s['hb']+.20),(s['s1'],w*.62,sy-.04,s['hb']+.22)]);tail.put(k,lambda y,S:'paint');tail.cap(k,0,'dark',False)
    nose=sk([(s['t1']-.04,w*.92,s['tt']-.10,s['nb']+.06),(lerp(s['t1'],s['nz'],.4),w*.98,lerp(s['tt'],s['nt'],.45)+.03,s['nb']+.01),(lerp(s['t1'],s['nz'],.8),w*.70,s['nt']+.05,s['nb']),(s['nz']-.03,w*.42,s['nt']-.02,s['nb']+.04),(s['nz'],w*.26,s['nt']-.07,s['nb']+.08)]);nose.put(k,lambda y,S:'paint');nose.cap(k,-1,'dark',True)
    for a,sl in((tank,.60),(nose,.62),(tail,.62)): a.trim(k,[(y,sl) for y in np.linspace(a.y[0]+.03,a.y[-1]-.03,11)],.0050,'chrome',.003)
    tank.trim(k,[(y,.90) for y in np.linspace(s['s1']+.03,s['t1']+.04,7)],.0038,'chrome',.002,0);turn(k,tank.at(s['t1']-.10,1,-.004),(0,.1,1),[(.040,0),(.040,.010),(.030,.018),(.0,.020)],14,'chrome')
    # saddle with a raised rear lip, pillion pad, stitched rolls
    sad=[(s['s0']-.02,w*.70,sy+.085,sy-.07),(s['s0']+.07,w*.80,sy+.035,sy-.07),(lerp(s['s0'],s['s1'],.55),w*.74,sy+.030,sy-.07),(s['s1']-.05,w*.50,sy+.050,sy-.06),(s['s1']+.01,w*.30,sy+.055,sy-.03)];a=sk(sad,20,14);a.put(k,lambda y,S:'leather');a.cap(k,0,'leather',False)
    a=sk([(s['p0'],w*.44,s['py2']-.015,s['py2']-.11),(s['p0']+.05,w*.62,s['py2'],s['py2']-.12),(s['s0']-.03,w*.66,s['py2']-.005,s['py2']-.13)],12,14);a.put(k,lambda y,S:'leather');a.cap(k,0,'leather',False);a.cap(k,-1,'leather',True)
    # frame, forks, engine: a finned crystal core between two chrome drums
    hb=s['hb'];eng=np.array([0,lerp(s['zr'],s['zf'],.52),hb+.06])
    both(lambda x:(k.tube([hd+[x*.05,.02,0],(x*.085,lerp(hd[1],s['zf'],.45),.72),(x*(s['pr']+.022),s['zf']+.02,s['py']+.03)],[.022,.020,.017],8,'chrome',rnd=.5),turn(k,(x*(s['pr']+.006),s['zf']+.02,s['py']+.03),(x,0,0),[(.045,0),(.045,.022),(.026,.034),(.0,.036)],14,'chrome')))
    both(lambda x:(k.tube([(x*w*.62,s['s0']+.10,hb+.20),(x*w*.80,lerp(s['zr'],eng[1],.55),hb+.02),(x*(s['pr']*1.06+.022),s['zr'],s['py']+.04)],[.022,.024,.018],8,'dark',rnd=.5),turn(k,(x*(s['pr']*1.06+.006),s['zr'],s['py']+.04),(x,0,0),[(.050,0),(.050,.024),(.028,.036),(.0,.038)],14,'chrome')))
    both(lambda x:k.tube([(x*w*.55,s['t1']+.02,hb+.30),(x*w*.70,s['t1']-.02,hb+.02),(x*w*.60,eng[1],hb-.085),(x*w*.66,s['s0']+.05,hb-.02)],.017,7,'dark',rnd=.5))
    k.lathe(0,eng[1],[(w*.50,hb-.07),(w*.58,hb-.03),(w*.58,hb+.17),(w*.48,hb+.21)],14,'dark',amt=0,rnd=.5)
    for i in range(6): k.lathe(0,eng[1],[(w*.50,hb-.02+i*.030),(w*.74,hb-.017+i*.030),(w*.74,hb-.010+i*.030),(w*.50,hb-.007+i*.030)],16,'chrome',amt=0,keep=1,rnd=.5)
    both(lambda x:(turn(k,(x*w*.50,eng[1]+.17,hb+.03),(x,0,0),[(.085,0),(.092,w*.22),(.070,w*.40),(.0,w*.44)],18,'chrome'),turn(k,(x*w*.55,eng[1]-.17,hb+.05),(x,0,0),[(.070,0),(.076,w*.22),(.052,w*.36)],16,'chrome'),turn(k,(x*w*.90,eng[1]-.17,hb+.05),(x,0,0),[(.046,0),(.030,.012),(.0,.030)],6,'glow',smooth=False)))
    both(lambda x:(k.tube([(x*w*.62,eng[1]+.17,hb-.05),(x*w*1.02,eng[1]+.05,hb-.085),(x*w*1.10,eng[1]-.30,hb-.075),(x*w*1.06,s['zr']-.05,hb-.005),(x*w*.98,s['tz']+.16,hb+.08)],[.024,.026,.030,.037,.043],10,'chrome',rnd=.5),turn(k,(x*w*.978,s['tz']+.165,hb+.0795),(0,-1,.25),[(.036,0),(.0,.010)],12,'glow')))
    both(lambda x:(k.tube([(x*w*.55,s['pz']+.02,s['pgy']-.01),(x*(s['px']+.035),s['pz'],s['pgy']-.012)],.0135,7,'chrome',rnd=.5),turn(k,(x*(s['px']-.03),s['pz'],s['pgy']-.012),(x,0,0),[(.019,0),(.019,.075)],8,'dark')))
    # lamp, screen, mudguards over the pods
    lz=lerp(s['nb'],s['nt'],.62);turn(k,(0,s['nz']-.09,lz),(0,1,0),[(.050,0),(.080,.04),(.086,.095),(.078,.108),(.070,.100)],18,'chrome')
    def sc(a,b): x=lerp(-1,1,a);return np.array([x*w*(.86-.20*b),lerp(s['t1']+.24,s['t1']+.05,b)-.05*x*x*1.6,lerp(s['tt']-.09,s['scr'],b)-.035*x*x])
    panel(k,(0,-1,.5),0,0,13,7,sc,'glass',.0025,(.0055,'chrome'))
    for zz,f in((s['zf'],1.),(s['zr'],1.06)):
        R=s['pr']*f+.035
        panel(k,(0,zz,s['py']),0,0,17,11,lambda a,b,zz=zz,R=R:np.array([R*math.sin(lerp(-1.25,1.25,b))*(1-.18*(2*a-1)**2),zz+lerp(-.33,.27,a),s['py']+R*math.cos(lerp(-1.25,1.25,b))*(1-.16*(2*a-1)**4)]),'paint',.004,(.0055,'chrome'))
    if name=='courier': pad(k,(-.20,s['tz']+.03,s['ttp']+.02),(.20,s['p0']+.02,s['ttp']+.34),.035,'leather');k.tube([(-.205,s['tz']+.19,s['ttp']+.03),(-.205,s['tz']+.19,s['ttp']+.345),(.205,s['tz']+.19,s['ttp']+.345),(.205,s['tz']+.19,s['ttp']+.03)],.010,5,'dark',rnd=.5)
    if name=='cruiser': both(lambda x:pad(k,(min(x*w*.95,x*(w*.95+.15)),s['zr']-.10,hb+.10),(max(x*w*.95,x*(w*.95+.15)),s['zr']+.27,hb+.36),.04,'leather'))

PARTS=dict(armor_helm_1=(lambda k:helm(k),51,.05,2,False),armor_helm_2=(lambda k:helm(k,True),52,.05,2,False),armor_chest=(chest,53,.07,2,False),armor_pad=(pauldron,54,.05,2,False))
for c in CARS: PARTS['car_'+c]=(lambda k,c=c:car(k,c),60,.50,2,True);PARTS['car_'+c+'_door']=(lambda k,c=c:car(k,c,True),61,.30,1,False)
for c in BIKES: PARTS['bike_'+c]=(lambda k,c=c:bike(k,c),70,.30,2,True)
if __name__=='__main__':
    a=sys.argv[sys.argv.index('--')+1:]
    for p in a[2:]:
        fn,seed,ao,lods,ground=PARTS[p]
        try:
            res=make(p,fn,a[0],seed,lods=lods,ao=ao,ground=ground)
            if a[1]!='-' and not p.endswith('_door'):
                r=res[0];f=1/max(np.ptp(r[0][:,0]),.01) if p.startswith('armor') else 1.;show(p,[(r[0]*f,)+tuple(r[1:])],a[1],views=((.80,1,.30),(-.95,-1,.42)))
        except Exception:
            import traceback;print('Error in',p);traceback.print_exc();sys.stderr.flush()
