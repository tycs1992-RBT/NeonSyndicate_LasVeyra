"""Crystal gliders: the riders' mounts of the Look Revamp, all original. They replace the hover bike bodies of kit_metal.py
on the same numbers (seat, grips, foot rests, nose, tail, hover height), so the game rides them as before.
A glider is ridden like an animal: one long body from beak to tail, a leather saddle laid over the spine, a keel crystal
hanging in brass claws under the rider, two blades at the feet, and a head, a tail and a load that tell the four apart:
racer = needle, hauler = bull with two saddle chests, courier = small swift bird, warden = lantern bearer.
blender -b --factory-startup -t 4 -P kit_gliders.py -- <out folder> [<part> ...]      (no part = all four)
Space: x right, y forward, z up, metres. Slots: paint chrome (brass) dark leather glow.
Three levels: near at most 7,000 triangles, middle 1,200, far 300. Every closed piece is turned outward by its volume."""
import sys,os,math; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import numpy as np, kitlib, kit_metal, kit_hulls
from kitlib import *
from kit_metal import mono,lerp,turn,BIKES
from kit_hulls import res,curve,rod,plate

G=dict(racer=dict(BIKES['sport'],nz=1.075,tz=-1.075,bh=.33,bs=0.,seats=2,W=.78,H=1.30),
       hauler=dict(BIKES['cruiser'],bh=.40,bs=.16,seats=2,W=.95,H=1.35),
       courier=dict(BIKES['courier'],bh=.34,bs=.04,seats=2,W=.72,H=1.30,wing=.345,swp=.34),
       warden=dict(BIKES['sport'],zf=.72,zr=-.68,sy=.88,nz=1.10,tz=-1.10,scr=1.22,bh=.33,bs=0.,seats=1,W=.82,H=1.32))
POD=dict(racer=(.19,.50,.58),hauler=(.23,.55,.66),courier=(.17,.42,.50),warden=(.19,.50,.58))

def itp(X,Y,x): return mono(X,Y,x) if len(X)>2 else np.interp(x,X,Y)
def solid(k,R,slot,smooth=True,caps=(1,1),rnd=.5):
    """a closed body through rings (loops of points); the sign of its volume says which way the faces must be wound"""
    R=np.asarray(R,float);n,m=R.shape[:2];V=R.reshape(-1,3)
    Q=np.array([(i*m+j,i*m+(j+1)%m,(i+1)*m+(j+1)%m,(i+1)*m+j) for i in range(n-1) for j in range(m)])
    T=np.concatenate([Q[:,[0,1,2]],Q[:,[0,2,3]]])
    def cap(i,e): return np.concatenate([R[i],[R[i].mean(0)]]),np.array([(m,(j+1)%m,j) if e==0 else (m,j,(j+1)%m) for j in range(m)])
    vol=np.einsum('ij,ij->',V[T[:,0]],np.cross(V[T[:,1]],V[T[:,2]]))
    for e,i in((0,0),(1,n-1)): cv,cf=cap(i,e);vol+=np.einsum('ij,ij->',cv[cf[:,0]],np.cross(cv[cf[:,1]],cv[cf[:,2]]))
    f=vol<0;k.add(V,T[:,::-1] if f else T,rnd,smooth,slot)
    for e,i in((0,0),(1,n-1)):
        if caps[e]: cv,cf=cap(i,e);k.add(cv,cf[:,::-1] if f else cf,rnd,False,slot)
def sect(m,ex=2.):
    a=math.pi/2+np.arange(m)*2*math.pi/m;c,s=np.cos(a),np.sin(a);return np.sign(c)*np.abs(c)**(2/ex),np.sign(s)*np.abs(s)**(2/ex)
def limb(k,path,w,h,slot,n=(24,10,5),m=(12,8,5),ex=2.,smooth=True,caps=(1,1),up=(0,0,1),keep=2):
    """a body swept along a path: half width w and half height h at every point of the path"""
    if k.lod>keep: return
    C=np.array(path,float);tc=np.concatenate([[0],np.cumsum(np.linalg.norm(np.diff(C,axis=0),axis=1))]);u=np.linspace(0,tc[-1],res(k,*n))
    P=np.stack([itp(tc,C[:,c],u) for c in range(3)],1);W=itp(tc,np.broadcast_to(np.asarray(w,float),(len(C),)),u);H=itp(tc,np.broadcast_to(np.asarray(h,float),(len(C),)),u)
    T=np.gradient(P,axis=0);T/=np.linalg.norm(T,axis=1,keepdims=True);S=np.cross(T,up);S/=np.maximum(np.linalg.norm(S,axis=1,keepdims=True),1e-9);U=np.cross(S,T)
    cx,cz=sect(res(k,*m),ex);solid(k,P[:,None]+S[:,None]*(W[:,None]*cx)[...,None]+U[:,None]*(H[:,None]*cz)[...,None],slot,smooth,caps)
def crystal(k,a,b,r,slot='glow',m=6,flat=1.,up=(0,0,1),t=(.22,.72),keep=2):
    """a cut crystal from a to b, r thick; flat squeezes it to a blade"""
    if k.lod>keep: return
    a=np.array(a,float);b=np.array(b,float);d=b-a;T=d/np.linalg.norm(d);S=np.cross(T,up);S/=np.linalg.norm(S);U=np.cross(S,T);g=math.pi/2+np.arange(m)*2*math.pi/m
    ring=lambda f,q:a+d*f+np.outer(np.cos(g)*r*q*flat,S)+np.outer(np.sin(g)*r*q,U)
    solid(k,[ring(0,.05),ring(t[0],1.),ring((t[0]+t[1])/2,1.1),ring(t[1],.9),ring(1,.05)],slot,False)
def spike(k,p,d,r,slot='chrome',m=4,keep=0):
    if k.lod>keep: return
    p=np.array(p,float);d=np.array(d,float);T=d/np.linalg.norm(d);S=np.cross(T,(1,0,0));S/=np.linalg.norm(S);U=np.cross(S,T);g=np.arange(m)*2*math.pi/m
    solid(k,[p+(np.outer(np.cos(g),S)+np.outer(np.sin(g),U))*r*q+d*f for f,q in((0,1.),(1,.08))],slot,False)
def taper(a,b,n): return np.linspace(a,b,n)
def horn(t,sd,bh,bs):
    """the horn grip in the frame of the handle pivot (x right, y up, z forward, as the game has it): a Catmull-Rom curve
    from the neck ahead of the hands back to where the grip begins; the same numbers as LookGliderRules.Horn"""
    C=np.array([(sd*.07,-.22,.14),(sd*.07,-.22,.14),(sd*bh*.55,-.02,.14),(sd*bh*.85,.07,.05-bs*.5),(sd*(bh-.11),.06,-bs),(sd*(bh-.11),.06,-bs)]);u=min(max(t,0.),1.)*3;i=min(int(u),2);u-=i;p0,p1,p2,p3=C[i:i+4]
    return .5*((2*p1)+(-p0+p2)*u+(2*p0-5*p1+4*p2-p3)*u*u+(-p0+3*p1-3*p2+p3)*u**3)

HEAD=dict(
 racer=lambda s,w,lz:[(s['t1']+.22,s['tt']-.27,w*.55,.10),(s['nz']-.25,lz+.035,w*.22,.045),(s['nz']-.01,lz,.012,.014)],
 hauler=lambda s,w,lz:[(s['t1']+.20,s['tt']-.24,w*.95,.20),(s['nz']-.22,s['nt']-.12,w*.80,.17),(s['nz']-.02,s['nb']+.13,w*.50,.11)],
 courier=lambda s,w,lz:[(s['t1']+.12,s['tt']-.10,w*.60,.11),(s['t1']+.27,s['tt']-.04,w*.50,.08),(s['nz']-.12,lz+.10,w*.26,.045),(s['nz']-.01,lz-.02,.012,.016)],
 warden=lambda s,w,lz:[(s['t1']+.22,s['tt']-.26,w*.60,.12),(s['nz']-.20,lz+.05,w*.34,.07),(s['nz']-.03,lz+.01,w*.14,.035)])
EYE=dict(racer=.27,hauler=.56,courier=.33,warden=.27)

def glider(k,name):
    s=G[name];w,hb,SY=s['hw'],s['hb'],s['sy'];s0,s1,t1,tt=s['s0'],s['s1'],s['t1'],s['tt'];nz,tz,ttp,p0,py2,zf,zr,py=s['nz'],s['tz'],s['ttp'],s['p0'],s['py2'],s['zf'],s['zr'],s['py']
    px,pgy,pz=s['px'],s['pgy'],s['pz'];lz=lerp(s['nb'],s['nt'],.62);wm=lerp(s1,t1,.5);near=k.lod==0
    # ---- the body: tail, haunch, saddle back, wither, neck, head
    B=[(tz+.02,ttp-.07,.016,.022),(tz+.22,ttp-.10,w*.30,.060),(p0,py2-.15,w*.55,.105),(s0,SY-.18,w*.74,.135),(s1,SY-.17,w*.72,.135),(wm,(tt+hb+.20)/2,w,(tt-hb-.20)/2),(t1,tt-.21,w*.86,.17)]+HEAD[name](s,w,lz)
    Y,Z,W,H=[np.array(q) for q in zip(*B)];zc=lambda y:float(np.interp(y,Y,Z));hh=lambda y:float(np.interp(y,Y,H));ww=lambda y:float(np.interp(y,Y,W));top=lambda y:zc(y)+hh(y)
    limb(k,[(0,y,z) for y,z in zip(Y,Z)],W,H,'paint',(44,12,7),(18,8,5),1.7)
    bx,bz_=sect(res(k,14,8),1.7)
    def band(y,r=.009,slot='chrome',keep=1,sc=1.05):
        if k.lod>keep: return
        P=[(ww(y)*sc*a,y,zc(y)+hh(y)*sc*b) for a,b in zip(bx,bz_)];rod(k,P+[P[0]],r,slot,(4,3,3),keep=keep,cap=False,skip=(1,1,1))
    for y in(wm-.09,wm+.01,wm+.11): band(y)
    band(s['bz']+.02,.013);band(lerp(s0,s1,.5),.012,'leather',0)
    rod(k,[(0,y,top(y)+.004) for y in np.linspace(t1+.06,Y[-1]-.01,9)],taper(.013,.005,9),'chrome',(4,3,3),keep=1,skip=(1,2,2))
    for y in np.linspace(t1+.12,lerp(t1,nz,.55),3): spike(k,(0,y,top(y)-.012),(0,-.045,.05),.017)
    if name in('hauler','warden'):
        for y in np.linspace(tz+.14,p0-.05,3): spike(k,(0,y,top(y)-.012),(0,-.035,.055),.018)
    if name=='courier':
        for y in np.linspace(tz+.30,p0-.04,2): crystal(k,(0,y,top(y)-.02),(0,y-.13,top(y)+.10),.022,'glow',5,keep=1)
    ye=t1+EYE[name]*(nz-t1) if name=='hauler' else t1+EYE[name]
    for sd in(1,-1): crystal(k,(sd*ww(ye)*.80,ye-.035,zc(ye)+hh(ye)*.30),(sd*(ww(ye)*.80+.014),ye+.04,zc(ye)+hh(ye)*.34),.024,'glow',6,keep=1)
    # ---- saddle laid over the spine, skirts, the seat behind
    def dome(ys,ws,tops,bot,slot,mm=(9,5,3)):
        a=np.linspace(0,math.pi,res(k,*mm));q=list(zip(ys,ws,tops));q=q if k.lod<2 else [q[0],q[len(q)//2],q[-1]]
        solid(k,[[(wd*math.cos(g),y,bot+(tp-bot)*math.sin(g)**.7) for g in a] for y,wd,tp in q],slot)
    dome([s0-.02,s0+.07,lerp(s0,s1,.55),s1-.05,s1+.02],[w*.62,w*.80,w*.76,w*.52,w*.28],[SY+.05,SY,SY-.005,SY+.015,SY+.02],SY-.10,'leather')
    for sd in(1,-1): plate(k,lambda a,b,sd=sd:(sd*(w*(.80+.20*b)+.014),lerp(s0+.05,s1+.10,a),lerp(SY-.05,SY-.27+.07*(2*a-1)**2,b)),(5,2,2),(3,2,2),'leather',.006,(.006,'chrome'),keep=1)
    if s['seats']>1: dome([p0,p0+.05,s0-.03],[w*.44,w*.62,w*.66],[py2-.015,py2,py2-.005],py2-.14,'leather',(7,4,3))
    # ---- keel crystal under the rider in a dark keelson and brass claws; brass jaws and haunches reach for the two skates
    pr=POD[name][0];y0,y1=zr+pr*1.55,zf-pr*1.40;kz=hb-.06
    crystal(k,(0,y0-.03,kz-.012),(0,y1+.03,kz+.012),.12,'glow',6,.46,t=(.30,.62))
    limb(k,[(0,y0-.05,hb+.10),(0,wm-.2,hb+.12),(0,y1+.06,hb+.15)],[.02,.05,.02],[.03,.05,.03],'dark',(8,3,2),(6,4,3),keep=1)
    for f in(.2,.5,.8):
        yc=lerp(y0,y1,f)
        for sd in(1,-1): rod(k,curve([(sd*.035,yc,hb+.16),(sd*.10,yc,hb+.06),(sd*.088,yc-.01,hb-.08),(sd*.02,yc-.03,hb-.19)],6),taper(.016,.006,6),'chrome',(5,3,3),keep=1,skip=(1,3,3))
    if near:
        for f,r in((.34,.030),(.66,.026)):
            yc=lerp(y0,y1,f)
            for sd in(1,-1): crystal(k,(sd*.03,yc,kz+.02),(sd*.125,yc-.19,kz+.085),r,'glow',5)
    for sd in(1,-1):
        rod(k,curve([(sd*.03,y1-.02,hb+.13),(sd*.09,y1+.10,hb+.06),(sd*.088,zf-.02,py+.02),(sd*.03,zf+.03,py-.065)],6),taper(.019,.006,6),'chrome',(5,3,3),keep=1,skip=(1,2,2))
        rod(k,curve([(sd*.03,y0+.02,hb+.11),(sd*.09,y0-.10,hb+.05),(sd*.092,zr+.02,py+.04),(sd*.03,zr-.03,py-.05)],6),taper(.019,.006,6),'chrome',(5,3,3),keep=1,skip=(1,2,2))
    # ---- blades at the feet (the sole stands on them at the foot anchor), small ones for the second rider
    x1=s.get('wing',px+.075);swp=s.get('swp',.20)
    def foot(a,b,sd): return (sd*lerp(.05,x1,b),lerp(pz+.17-.10*b,pz-.15-swp*b,a),pgy-.002-.05*max(0,(b-.78)/.22)**2)
    for sd in(1,-1):
        plate(k,lambda a,b,sd=sd:foot(a,b,sd),(4,2,2),(5,3,2),'paint',.009,(.008,'chrome'))
        rod(k,[(sd*w*.60,pz+.02,zc(pz)-hh(pz)*.55),(sd*px*.8,pz,pgy+.012)],.010,'chrome',(4,),keep=0)
        if s['seats']>1:
            plate(k,lambda a,b,sd=sd:(sd*lerp(.10,.27,b),lerp(p0+.17,p0+.03-.04*b,a),pgy+.078),(2,2),(2,2),'paint',.008,(.006,'chrome'),keep=1)
            rod(k,[(sd*ww(p0+.1)*.5,p0+.10,zc(p0+.1)-hh(p0+.1)*.8),(sd*.13,p0+.10,pgy+.085)],.011,'chrome',(4,3),keep=1)
    # ---- what tells the four apart
    if name=='racer':
        def fin(a,b): yb=lerp(p0-.02,tz+.08,a);yt=lerp(tz+.05,tz+.0,a);return (0,lerp(yb,yt,b),lerp(top(yb)-.02,ttp+.27-.04*(1-a),b)+.03*math.sin(b*math.pi))
        plate(k,fin,(4,2,2),(4,2,2),'paint',.006,(.008,'chrome'))
        crystal(k,(0,tz+.07,top(tz+.07)+.0),(0,tz+.005,ttp+.25),.016,'glow',4,keep=1)
        for sd in(1,-1): crystal(k,(sd*.03,p0-.06,top(p0-.06)-.03),(sd*.13,tz+.03,ttp+.06),.022,'glow',5,keep=1)
        plate(k,lambda a,b:(0,lerp(t1+.16,nz-.06,a),lerp(top(lerp(t1+.16,nz-.06,a))-2*hh(lerp(t1+.16,nz-.06,a))+.01,lerp(hb+.16,lz-.09,a),b)),(5,2,2),(2,2),'chrome',.004,keep=1)
    if name=='hauler':
        nt=s['nt']
        for sd in(1,-1):
            limb(k,[(sd*.09,nz-.22,nt-.03),(sd*.25,nz-.17,nt+.05),(sd*.35,nz-.05,nt+.20),(sd*.33,nz+.01,nt+.31)],[.046,.038,.024,.007],[.046,.038,.024,.007],'chrome',(10,5,3),(8,5,3))
            xi=w*.95;xo=xi+.15;zb=hb+.10;zt=hb+.31;xm=(xi+xo)/2;zm=(zb+zt)/2;ys=(zr-.10,zr+.27)
            sec=((xi,zb),(xo,zb),(xo,zt),(xo-.02,zt+.03),(xm,zt+.045),(xi+.02,zt+.03),(xi,zt)) if k.lod<2 else ((xi,zb),(xo,zb),(xo,zt+.03),(xi,zt+.03))
            solid(k,[[(sd*x,y,z) for x,z in sec] for y in ys],'leather',False)
            if k.lod<2:
                for y in(ys[0]+.07,ys[1]-.07): P=[(sd*(xm+(x-xm)*1.07),y,zm+(z-zm)*1.07) for x,z in sec];rod(k,P+[P[0]],.011,'chrome',(4,3,3),keep=0,cap=False,skip=(1,1,1))
                rod(k,[(sd*w*.5,ys[1]-.07,zc(ys[1]-.07)),(sd*xm,ys[1]-.07,zt+.05)],.012,'leather',(4,3),keep=1)
            turn(k,(sd*xo,(ys[0]+ys[1])/2,zt-.03),(sd,0,0),[(.024,0),(.024,.008),(.010,.014),(0,.016)],6,'chrome',keep=0)
        g=np.linspace(0,2*math.pi,9);rod(k,[(.04*math.cos(q),nz-.03,s['nb']+.045+.04*math.sin(q)) for q in g],.008,'chrome',(4,),keep=0,cap=False)
        crystal(k,(0,tz+.06,ttp-.09),(0,tz+.0,ttp-.36),.032,'glow',5,keep=1)
    if name=='courier':
        for sd in(1,-1):
            plate(k,lambda a,b,sd=sd:(sd*(lerp(.02,.16,b)+(a-.5)*2*lerp(.045,.014,b)),lerp(tz+.30,tz+.0,b),lerp(ttp-.10,ttp+.03,b)+.02*math.sin(b*math.pi)),(2,2),(4,2,2),'paint',.007,(.007,'chrome'))
            crystal(k,foot(.5,.55,sd),np.array(foot(1.,1.,sd))+(sd*.0,-.10,-.01),.018,'glow',4,keep=1)
        plate(k,lambda a,b:(0,lerp(lerp(t1+.34,t1+.20,a),lerp(t1+.16,t1+.10,a),b),lerp(top(lerp(t1+.34,t1+.20,a))-.02,tt+.13-.02*a,b)),(3,2,2),(3,2,2),'paint',.006,(.006,'chrome'))
        yb=tz+.27;limb(k,[(-.13,yb,top(yb)+.035),(0,yb,top(yb)+.035),(.13,yb,top(yb)+.035)],.05,.05,'leather',(4,3,2),(8,5,4),keep=1)
    if name=='warden':
        scr=s['scr'];P=curve([(0,nz-.12,lz+.03),(0,nz-.10,lz+.22),(0,nz-.15,lz+.42),(0,nz-.19,scr-.06),(0,nz-.12,scr-.005),(0,nz-.03,scr-.06)],12);rod(k,P,taper(.024,.011,12),'chrome',(6,4,3),keep=2,skip=(1,2,3))
        yl,zl=nz-.03,scr-.20;rod(k,[(0,yl,scr-.06),(0,yl,zl+.085)],.006,'chrome',(4,3),keep=1)
        crystal(k,(0,yl,zl-.07),(0,yl,zl+.07),.034,'glow',6,up=(0,1,0))
        for q in(.785,2.356,3.927,5.498): rod(k,[(.012*math.cos(q),yl+.012*math.sin(q),zl+.085),(.05*math.cos(q),yl+.05*math.sin(q),zl),(.012*math.cos(q),yl+.012*math.sin(q),zl-.085)],.006,'chrome',(4,3),keep=0)
        turn(k,(0,yl,zl-.085),(0,0,-1),[(.016,0),(.010,.02),(.0,.045)],6,'chrome',keep=0)
        ya=t1+.18
        for sd in(1,-1):
            rod(k,[(sd*.03,ya,zc(ya)),(sd*(w+.01),ya,.635)],.012,'chrome',(4,3),keep=1);turn(k,(sd*(w+.01),ya,.622),(0,0,1),[(.012,0),(.030,.012),(.034,.022)],6,'chrome',keep=0)
        ym=tz+.10;rod(k,[(0,ym,top(ym)-.02),(0,ym,ttp+.15)],.014,'chrome',(5,4,3),keep=2);rod(k,[(-.075,ym,ttp+.13),(.075,ym,ttp+.13)],.010,'chrome',(4,3),keep=1)
        yb=lerp(p0,s0,.5);limb(k,[(-.17,yb,top(yb)+.05),(0,yb,top(yb)+.05),(.17,yb,top(yb)+.05)],.062,.062,'leather',(4,3,2),(10,6,4),keep=1)
        if near:
            for x in(-.09,.09): g=np.linspace(0,2*math.pi,9);rod(k,[(x,yb+.068*math.cos(q),top(yb)+.05+.068*math.sin(q)) for q in g],.007,'chrome',(4,),cap=False)

PARTS={'glider_'+n:(lambda k,n=n:glider(k,n),170,.40,3,True) for n in G}
if __name__=='__main__':
    a=sys.argv[sys.argv.index('--')+1:]
    for p in (a[1:] or list(PARTS)):
        fn,seed,ao,lods,ground=PARTS[p]
        try:
            r=make(p,fn,a[0],seed,lods=lods,ao=ao,ground=ground,samples=32);V,T,N,C,sl,names,uv=r[0]
            fnn=np.cross(V[T[:,1]]-V[T[:,0]],V[T[:,2]]-V[T[:,0]]);odd=int(((fnn[:,None]*N).sum(2)<0).any(1).sum())
            print('GLIDER',p,'tris',[len(q[1]) for q in r],'winding against normal',odd,'lo',np.round(V.min(0),3),'hi',np.round(V.max(0),3),'slots',names,flush=True)
        except Exception:
            import traceback;print('Error in',p);traceback.print_exc();sys.stderr.flush()
