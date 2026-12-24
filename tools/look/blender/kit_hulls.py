"""Crystal skiffs and carriages: the seven street hulls of the Look Revamp, all original. They replace the car bodies of
kit_metal.py on the same numbers (length, width, height, clearance, cabin, door cut, hinge), so the game drives them as before.
blender -b --factory-startup -t 4 -P kit_hulls.py -- <out folder> <part> [<part> ...]      (no part = all fourteen)
Space: x right, y forward, z up, metres. Slots: paint glass chrome (brass) dark leather glow.
Three levels: near at most 9,000 triangles with both doors, middle 1,600, far 350."""
import sys,os,math; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import numpy as np, kitlib, kit_metal
from kitlib import *
from kit_metal import Skin,mono,lerp,turn,loop,CARS

def res(k,*n): return n[min(k.lod,len(n)-1)]
def rows(k,a,b,n,*must):
    n=max(3,res(k,*n));h=(b-a)/(n-1);m=np.array(sorted({a,b,*[q for q in must if a+.02<q<b-.02]}))
    return np.array(sorted([*m,*[x for x in np.linspace(a,b,n) if np.abs(m-x).min()>.45*h]]))
def curve(pts,n):
    P=np.array(pts,float);t=np.concatenate([[0],np.cumsum(np.linalg.norm(np.diff(P,axis=0),axis=1))]);u=np.linspace(0,t[-1],n)
    return np.stack([mono(t,P[:,c],u) for c in range(3)],1)
def rod(k,path,rad,slot='chrome',seg=(5,3,3),keep=0,cap=True,skip=(1,2,3)):
    """a bar along a path; fewer sides and points far away"""
    if k.lod>keep: return
    P=np.asarray(path,float);R=np.broadcast_to(np.asarray(rad,float),(len(P),));i=np.unique(np.r_[np.arange(0,len(P),res(k,*skip)),len(P)-1]);s=res(k,*seg);l=k.lod;k.lod=0
    try: k.tube(P[i],R[i],s,slot,cap=cap,rnd=.5)
    finally: k.lod=l
def box(k,lo,hi,slot,keep=0,faces='xXyYzZ'):
    if k.lod>keep: return
    a=np.array(lo,float);b=np.array(hi,float);lo=np.minimum(a,b);hi=np.maximum(a,b);c=np.array([(lo[0] if a==0 else hi[0],lo[1] if b==0 else hi[1],lo[2] if d==0 else hi[2]) for a in(0,1) for b in(0,1) for d in(0,1)])
    q={'x':(0,1,3,2),'X':(4,6,7,5),'y':(0,4,5,1),'Y':(2,3,7,6),'z':(0,2,6,4),'Z':(1,5,7,3)};k.add(c,[q[f] for f in faces],.5,False,slot)
def convex(k,V,F,slot):
    """a convex cut stone: every face is turned away from the middle"""
    V=np.array(V,float);c=V.mean(0);k.add(V,[f if np.cross(V[f[1]]-V[f[0]],V[f[2]]-V[f[0]])@(V[list(f)].mean(0)-c)>0 else f[::-1] for f in F],.5,False,slot)
def plate(k,f,nu,nv,slot,off=.009,rim=None,keep=2):
    """a thin plate with both faces: f(a, b) gives the point, a and b from 0 to 1; rim = (radius, slot) lays a bead round it (near only)"""
    if k.lod>keep: return
    nu=res(k,*nu);nv=res(k,*nv);P=np.array([[f(a,b) for b in np.linspace(0,1,nv)] for a in np.linspace(0,1,nu)],float)
    N=np.cross(np.gradient(P,axis=0),np.gradient(P,axis=1));N/=np.maximum(np.linalg.norm(N,axis=2,keepdims=True),1e-9);n=N.reshape(-1,3)
    F=np.array([(i*nv+j,(i+1)*nv+j,(i+1)*nv+j+1,i*nv+j+1) for i in range(nu-1) for j in range(nv-1)])
    k.add((P+N*off).reshape(-1,3),F,.5,True,slot,nrm=n);k.add((P-N*off).reshape(-1,3),F,.5,True,slot,flip=True,nrm=-n)
    ring=[(i,0) for i in range(nu)]+[(nu-1,j) for j in range(1,nv)]+[(i,nv-1) for i in range(nu-2,-1,-1)]+[(0,j) for j in range(nv-2,0,-1)]
    if k.lod==0:
        R=np.array([i*nv+j for i,j in ring]);m=len(R);E=np.concatenate([(P+N*off).reshape(-1,3)[R],(P-N*off).reshape(-1,3)[R]]);k.add(E,[(a,m+a,m+(a+1)%m,(a+1)%m) for a in range(m)],.5,False,slot)
    if rim and k.lod==0:
        rod(k,[P[i,j] for i,j in ring]+[P[0,0]],rim[0],rim[1],(4,),cap=False)
def strim(k,skin,pts,rad,slot='chrome',off=.004,keep=0,sides=(1,-1),seg=(4,3,3)):
    P=np.array([skin.at(y,S,off) for y,S in pts])
    for x in sides: rod(k,P*[x,1,1],rad,slot,seg,keep)
def sail(k,root,ang,ln,wd,cant=0.,n=3,slot='paint',keep=2,rib=.011):
    """a folded sail: n narrow blades fanned from one root, leaning back; cant leans the fan sideways"""
    root=np.array(root,float)
    for i in range(n):
        a=math.radians(ang[0]+(ang[1]-ang[0])*i/max(n-1,1));l=ln*(1-.13*i);d=np.array([math.sin(cant)*math.sin(a),-math.cos(a),math.cos(cant)*math.sin(a)]);e=np.array([math.sin(cant)*math.cos(a),math.sin(a),math.cos(cant)*math.cos(a)])
        plate(k,lambda u,v:root+d*l*u+e*(v-.62)*2*wd*(.25+.75*math.sin(math.pi*min(1,u*1.15)**.8))*(1-.55*u*u),(6,3,2),(3,2,2),slot,.007,keep=keep)
        rod(k,[root+d*l*u for u in np.linspace(0,1.04,5)],[rib,rib,rib*.8,rib*.6,rib*.3],'chrome',keep=1)
def blade(k,yc,half,z,root,xout,sweep=.20,tip=.30,up=.0,curl=.0,slot='paint',keep=2):
    """a side blade over a hover pod: from the flank out to the full width, its rear corner drawn out to a point"""
    for x in(1,-1):
        def f(a,b,x=x):
            w=(1-.55*(1-a)**3)*(1-.25*max(0,a-.75)/.25);xin=root(yc+half-2*half*a);xx=xin+(xout-xin)*b*w;y=yc+half-2*half*a-sweep*b**1.4-tip*b*a**3
            return np.array([x*xx,y,z+up*b*w-.03*(2*a-1)**2+curl*(1-a)**4*b])
        plate(k,f,(8,4,2),(4,2,2),slot,.012,(.011,'chrome'),keep)

# ---------------------------------------------------------------- the seven hulls
# st: stations of the hull (y, half width, sheer, keel). can: the canopy (y, share of the cabin width, top, roundness).
# lamp: one slim lantern crystal (x, y, z; the other is mirrored). stern: the ember crystal (half length, y, z). fin: the highest a fin may stand.
def _can(q,pts,m):
    b0,t0,t1,b1=q['cab'];lo=q['belt']-.035;h=q['H']-lo;return [((b0+p[0],p[0],b1+p[0])[(i>2)+(i>3)] if i<7 else b1+p[0],p[1],lo+p[2]*h,p[3] if len(p)>3 else m) for i,p in enumerate(pts)]
TYPES=dict(
 sedan=dict(n=2.4,taper=.14,fin=1.09,roof=.80,ends=1,wash=1,lamp=(0,2.2,1.249),stern=(.24,-2.46,.90),ribs=(-1.22,-.42,.10,.63),
  st=[(-2.40,.10,1.06,.86),(-2.27,.46,1.00,.58),(-1.80,.80,.90,.30),(-.90,.845,.87,.20),(.75,.845,.87,.20),(1.55,.78,.90,.26),(2.05,.54,1.00,.44),(2.32,.24,1.14,.70),(2.41,.06,1.24,.94)],
  can=lambda q:_can(q,[(0,.70,.08),(.30,.90,.62),(.95,.98,.90),(-.37,1.,1.),(-.60,.97,.90),(-.22,.80,.46),(0,.50,.05)],3.2)),
 hatch=dict(n=2.2,taper=.20,fin=1.23,roof=.88,lamp=(0,1.75,.961),stern=(.20,-2.03,.84),ribs=(-1.30,-.70,.39),
  st=[(-1.99,.26,.98,.66),(-1.82,.62,.95,.42),(-1.25,.79,.90,.23),(-.75,.79,.89,.20),(.50,.79,.89,.20),(1.25,.72,.84,.28),(1.72,.50,.78,.42),(1.97,.22,.74,.56)],
  can=lambda q:_can(q,[(0,.55,.12),(.22,.88,.68),(.62,.99,.96),(-.72,1.,1.),(-.76,.95,.82),(-.30,.82,.50),(0,.5,.06)],2.6)),
 coupe=dict(n=2.5,taper=.22,fin=.97,roof=.74,ends=2,lamp=(0,2.18,1.188),stern=(.26,-2.52,.70),ribs=(-.62,-.10,.35),
  st=[(-2.47,.26,.80,.56),(-2.25,.64,.80,.33),(-1.50,.88,.80,.18),(-.70,.885,.80,.16),(.62,.885,.84,.16),(1.15,.88,1.05,.19),(1.90,.78,1.05,.28),(2.34,.54,.95,.42),(2.47,.36,.85,.52)],
  can=lambda q:_can(q,[(0,.40,.03),(.50,.70,.20),(1.05,.93,.80),(-.36,1.,1.),(-.50,.96,.86),(-.18,.84,.40),(0,.60,.06)],3.0)),
 wedge=dict(n=2.0,taper=.25,fin=1.07,roof=.88,cwm=.86,lamp=(0,2.2,.645),stern=(.30,-2.40,.70),ribs=(-.42,.76),
  st=[(-2.34,.40,.72,.46),(-2.05,.74,.75,.27),(-1.30,.90,.74,.16),(-.50,.915,.73,.14),(.80,.915,.72,.14),(1.35,.72,.64,.17),(1.85,.44,.54,.23),(2.20,.20,.46,.30),(2.36,.06,.42,.35)],
  can=lambda q:_can(q,[(0,.30,.06),(.40,.60,.55),(.90,.80,.94),(-.12,.86,1.),(-.72,.80,.82),(-.30,.60,.42),(0,.30,.06)],2.6)),
 suv=dict(n=2.6,taper=.10,fin=1.82,roof=.62,ends=1,wash=1,lamp=(0,2.25,1.443),stern=(.26,-2.48,1.06),ribs=(-1.80,-1.28,-.74,-.12,.49),
  st=[(-2.43,.58,1.26,.84),(-2.22,.86,1.18,.50),(-1.45,.905,1.13,.32),(-.80,.905,1.13,.30),(.55,.905,1.13,.30),(1.45,.90,1.13,.33),(2.0,.78,1.16,.50),(2.32,.52,1.30,.76),(2.44,.28,1.42,.98)],
  can=lambda q:_can(q,[(0,.84,.20),(.05,.95,.84),(.41,.99,.96),(-1.05,1.,1.),(-.50,.99,.96),(-.05,.94,.82),(0,.82,.12)],3.6)),
 pickup=dict(n=2.6,taper=.10,fin=1.35,roof=.62,ends=1,wash=1,lamp=(0,2.53,1.407),stern=(.30,-2.76,.98),ribs=(-.22,.69),
  st=[(-2.72,.66,1.16,.80),(-2.50,.88,1.10,.48),(-1.60,.905,1.08,.32),(-.30,.905,1.10,.30),(.85,.905,1.12,.30),(1.60,.90,1.12,.33),(2.20,.80,1.14,.46),(2.58,.56,1.24,.70),(2.72,.32,1.32,.90)],
  can=lambda q:_can(q,[(0,.84,.20),(.05,.95,.86),(.22,.99,.96),(-.05,1.,1.),(-.40,.99,.96),(-.05,.94,.82),(0,.82,.12)],3.6)),
 van=dict(n=2.6,taper=.09,fin=2.26,roof=2.,lamp=(0,2.55,1.389),stern=(.30,-2.78,.90),ribs=(-.42,.78),
  st=[(-2.74,.70,1.20,.70),(-2.52,.90,1.17,.42),(-1.60,.925,1.15,.22),(-.60,.925,1.15,.20),(.90,.925,1.15,.20),(1.70,.91,1.13,.24),(2.25,.80,1.14,.38),(2.60,.56,1.22,.62),(2.74,.30,1.30,.84)],
  can=lambda q:_can(q,[(0,.90,.861,4.6),(.05,.96,.93,4.6),(.10,.97,.957,4.6),(-.80,1.,1.,3.6),(-.90,.97,.97,2.9),(-.35,.80,.80,2.4),(-.08,.50,.45,2.1),(0,.22,.10,2.0)],4.6)))
SEAT=dict(sedan=0.,hatch=-.25,coupe=-.02,wedge=.326,suv=-.255,pickup=.431,van=-.02)

def skiff(k,name,door=False):
    q=CARS[name];t=TYPES[name];L,W,H,c,r,belt=[q[i] for i in('L','W','H','c','r','belt')];b0,t0,t1,b1=q['cab'];d0,d1=q['door'];wd=W/2-.085;lo=belt-.035;wb=wd-.075
    st=[(y,w,a,b,b+.74*(a-b),t['n']) for y,w,a,b in t['st']];y0,y1=st[0][0],st[-1][0];A=np.array(t['st']);keel=lambda y:float(mono(A[:,0],A[:,3],[y])[0]);sheer=lambda y:float(mono(A[:,0],A[:,2],[y])[0]);wide=lambda y:float(mono(A[:,0],A[:,1],[y])[0])
    Sr=np.linspace(0,1,801);ref=Skin(st,[(d0+d1)/2-.01,(d0+d1)/2+.01],Sr).P[0];iw=int(np.argmax(ref[:,0]));Sw=float(Sr[iw])
    S0=float(np.interp(c+.15,ref[:iw+1,2],Sr[:iw+1]));So=float(np.interp(wb*t.get('cwm',1.)+.014,ref[iw:,0][::-1],Sr[iw:][::-1]))
    h0,h1=b0+.15,b1-.12;i0,i1=min(h0,d0)-.03,max(h1,d1)+.03;near=k.lod==0;bed=(-L/2+.22,b0-.10) if name=='pickup' else None
    hull=Skin(st,rows(k,y0,y1,(27,13,7),d0,d1,*((h0,h1,i0,i1)+(bed or ()) if near else ())),rows(k,0,1,(13,7,4),S0,So))
    cs=[(y,wb*f,z,lo-.01,lo,m) for y,f,z,m in t['can'](q)];dy1=min(d1,b1-.25);Sd,Sp=.47,min(.88,t['roof']);ends=((b0+.05,b1-.05) if t.get('ends')==1 else (b0+.52,b0+.60,b1-.12,b1-.05) if t.get('ends') else ()) if k.lod<2 else ()
    cab=Skin(cs,rows(k,b0,b1,(17,9,5),d0,dy1,*ends,*(t['ribs'] if near or (k.lod==1 and name in('suv','sedan')) else ())),rows(k,0,1,(9,5,3),Sd,Sp),t['taper'],True)
    def pc(y,S):
        if name=='van': return 'glass' if .08<S<.47 and y>d0 else 'paint'
        return 'paint' if S>t['roof'] else 'glass'
    isd=lambda y,S:(door or k.lod<2) and d0<y<d1 and S0<S<So
    iscd=lambda y,S:(door or k.lod<2) and d0<y<dy1 and S<Sd
    def jamb(x,off,out):
        I=[i for i,y in enumerate(hull.y) if d0-1e-4<=y<=d1+1e-4];J=[j for j,S in enumerate(hull.S) if S0-1e-4<=S<=So+1e-4]
        ring=[(i,J[0]) for i in I]+[(I[-1],j) for j in J[1:]]+[(i,J[-1]) for i in I[-2::-1]]+[(I[0],j) for j in J[-2:0:-1]];Aq=np.array([hull.P[i,j] for i,j in ring])*[x,1,1];Bq=np.array([hull.P[i,j]-off*hull.N[i,j] for i,j in ring])*[x,1,1];ctr=Aq.mean(0);m=len(Aq)
        for a in range(m):
            b=(a+1)%m;nq=np.cross(Bq[a]-Aq[a],Aq[b]-Aq[a]);k.add([Aq[a],Bq[a],Bq[b],Aq[b]],[(0,1,2,3)],.5,False,'dark',flip=bool(out*(nq@((Aq[a]+Aq[b])/2-ctr))<0))
    if door:
        hull.put(k,lambda y,S:'paint' if isd(y,S) else None,sides=(1,));hull.put(k,lambda y,S:'leather' if isd(y,S) else None,-.035,True,(1,))
        cab.put(k,lambda y,S:pc(y,S) if iscd(y,S) else None,sides=(1,));cab.put(k,lambda y,S:'dark' if iscd(y,S) and pc(y,S)=='paint' else None,-.005,True,(1,))
        if not near: return
        jamb(1,.035,1)
        strim(k,cab,loop(d0+.03,dy1-.03,.03,Sd-.03,5)+[(d0+.03,.03)],.011,'chrome',.003,sides=(1,));strim(k,hull,[(y,Sw) for y in np.linspace(d0+.02,d1-.02,7)],.014,'chrome',.004,sides=(1,))
        strim(k,hull,[(y,lerp(S0,Sw,.25)) for y in np.linspace(d0+.02,d1-.02,5)],.008,'chrome',.003,sides=(1,))
        p=hull.at(d0+.17,lerp(Sw,So,.45),.004);turn(k,p,(1,0,.25),[(.030,0),(.034,.012),(.014,.022),(.014,.040),(.026,.052),(.0,.060)],7,'chrome');return
    hole=lambda y,S:near and S>So and (h0<y<h1 or (bed is not None and bed[0]<y<bed[1]))
    hull.put(k,lambda y,S:None if isd(y,S) or hole(y,S) else 'paint');hull.cap(k,0,'paint',True);hull.cap(k,-1,'paint',False)
    cab.put(k,lambda y,S:None if iscd(y,S) else pc(y,S));cab.cap(k,-1,'glass',False)
    if name!='van': cab.cap(k,0,'glass',True)
    if near:
        hull.put(k,lambda y,S:'leather' if (bed[0] if bed else i0)<y<i1 and .14<S<So and not isd(y,S) else None,-.03,True)
        cab.put(k,lambda y,S:'leather' if pc(y,S)=='paint' and not iscd(y,S) else None,-.005,True)
        for x in(1,-1): jamb(x,.03,-1)
        jo=int(np.argmin(np.abs(hull.S-So)))
        for i in range(len(hull.y)-1):
            ym=(hull.y[i]+hull.y[i+1])/2
            if not((bed[0] if bed else i0)<ym<i1) or d0<ym<d1: continue
            for x in(1,-1):
                Q=[hull.P[i,jo]*[x,1,1],hull.P[i+1,jo]*[x,1,1],(hull.P[i+1,jo]-.03*hull.N[i+1,jo])*[x,1,1],(hull.P[i,jo]-.03*hull.N[i,jo])*[x,1,1]];k.add(Q,[(0,1,2,3)],.5,False,'chrome',flip=bool(np.cross(Q[1]-Q[0],Q[2]-Q[0])@np.array([-x,0,1.])<0))
    # brass: the keel and the stem in one line, the rubbing strakes, the rail and the ribs of the canopy
    stem=[(0,y,keel(y)-.012) for y in np.linspace(y1-1.0,y1-.02,6)]+list(t.get('post',[]))
    rod(k,curve(stem,16),np.interp(np.linspace(0,1,16),[0,.35,1],[.030,.045,t.get('tip',.022)]),'chrome',(6,4,3),2)
    rod(k,[(0,y,keel(y)-.012) for y in np.linspace(y0+.04,y1-1.0,9)],.030,'chrome',(4,3,3),1)
    Sb=lambda y:lerp(Sw,So-.02,min(1.,max(0.,(y-(y1-1.0))/.85))**1.6)   # the strake climbs to the sheer at the bow: no band round the nose
    for a,b in((y0+.12,d0-.02),(d1+.02,y1-.10)):
        strim(k,hull,[(y,Sb(y) if a>0 else Sw) for y in np.linspace(a,b,9)],.014,'chrome',.004,1);strim(k,hull,[(y,lerp(S0,Sw,.25)) for y in np.linspace(a,min(b,y1-.95) if a>0 else b,7)],.015,'glow',.006,0,seg=(3,))   # the crystal keel line one sees from the side
    strim(k,cab,[(y,.03) for y in np.linspace(b0+.04,b1-.04,13)],.013,'chrome',.004,1)
    strim(k,cab,[(y,1.) for y in np.linspace(b0+.06,b1-.02,11)],.016,'chrome',.006,1,(1,))
    if t['roof']<.8: strim(k,cab,[(y,t['roof']) for y in np.linspace(b0+.02,b1-.02,11)],.017,'chrome',.012,1)
    if t.get('wash') and near:
        yb=b1+.16
        def deck(x,y): w,a,b=wide(y),sheer(y),keel(y);zc=b+.74*(a-b);return zc+(a-zc)*max(0.,1-min(1,abs(x)/w)**t['n'])**(1/t['n'])
        for x in(1,-1): plate(k,lambda a,b,x=x:np.array([x*lerp(.0,.66,a),yb+.42*(1-a)**1.3,deck(lerp(.0,.66,a),yb+.42*(1-a)**1.3)-.02+b*.13*(1-.5*a)]),(6,),(2,),'paint',.010,(.010,'chrome'),0)
    for y in t['ribs']:
        if b0+.05<y<b1-.05: strim(k,cab,[(y,s) for s in np.linspace(.03,1,7)],.014 if name=='suv' else .011,'chrome',.004,1 if name in('suv','sedan') else 0)
    # the keel crystal in its two brass shoes, the claws of the two lantern crystals, the cradle of the ember crystal
    kd=.10;ka=.40*L*.5
    if near:
        hd=.07;z0=c+.05;convex(k,[(0,ka,z0),(0,-ka,z0),(0,ka*.45,c-hd),(0,-ka*.45,c-hd),(-.045,ka*.45,z0),(-.045,-ka*.45,z0),(.045,ka*.45,z0),(.045,-ka*.45,z0)],[(0,6,2),(6,7,3),(6,3,2),(7,1,3),(0,2,4),(4,3,5),(4,2,3),(5,3,1),(0,4,6),(4,5,7),(4,7,6),(5,1,7)],'glow')   # a keel blade one sees from the side
        for s in(-1,1): turn(k,(0,s*ka*.92,c-.012),(0,s,0),[(kd*.50,-.10),(kd*.58,-.02),(kd*.40,.06),(.0,.10)],5,'chrome',keep=0)
        lx,ly,lz=t['lamp'];sx,sy,sz=t['stern']
        yl=ly;fz=lz-.17;f=np.array([0,yl,fz]);rod(k,[(0,yl,fz-.12),f],.017,'chrome',(4,));turn(k,f,(0,0,1),[(.014,-.01),(.040,.012),(.046,.035),(.030,.040)],6,'chrome',keep=0)
        for i in range(3): a=i*2.094+.5;rod(k,[f+[.040*math.cos(a),.040*math.sin(a),.03],f+[.052*math.cos(a),.052*math.sin(a),.13],f+[.030*math.cos(a),.030*math.sin(a),.20]],.008,'chrome',(3,),cap=False)
        for x in(1,-1):
            g=np.array([x*sx,sy,sz]);turn(k,g,(-x,0,0),[(.020,-.05),(.052,-.03),(.058,.02),(.040,.03)],6,'chrome',keep=0);rod(k,curve([g+[0,.03,0],g+[-x*.04,.10,-.04],(x*sx*.5,sy+.20,keel(sy+.25)+.05)],5),.013,'chrome',(3,))
    # the two side blades over the pods of each side
    zb=r*1.54+.04;zf=.3*L;u=t.get('blade',{})
    nn=t['n']
    def hx(y,z):
        w,a,b=wide(y),sheer(y),keel(y);zc=b+.74*(a-b)
        if z<=b or z>=a: return 0.
        v=(z-zc)/(a-zc) if z>zc else (zc-z)/(zc-b);return max(0.,w*(1-v**nn)**(1/nn)-.05)
    blade(k,zf+u.get('fy',0),u.get('fh',.44),zb+u.get('fz',0),lambda y:hx(y,zb+u.get('fz',0)),W/2-.012,u.get('fs',.18),u.get('ft',.22),u.get('fu',.0),u.get('fc',.0))
    blade(k,-zf+u.get('ry',0),u.get('rh',.44),zb+u.get('rz',0),lambda y:hx(y,zb+u.get('rz',0)),W/2-.012,u.get('rs',.22),u.get('rt',.34),u.get('ru',.0))
    # inside: floor, bulkheads, seats, the tiller yoke
    if near:
        fl=c+.075;sz=SEAT[name];fy=np.linspace(i0,i1,9);fz=np.array([max(c+.14,keel(y)+.08) for y in fy]);fx=np.array([max(.05,min(wd-.22,hx(y,z)-.02)) for y,z in zip(fy,fz)])
        k.add(np.concatenate([np.stack([-fx,fy,fz],1),np.stack([fx,fy,fz],1)]),[(j,9+j,10+j,j+1) for j in range(8)],.5,False,'dark')
        hull.cap(k,int(np.argmin(np.abs(hull.y-i0))),'dark',False);hull.cap(k,int(np.argmin(np.abs(hull.y-i1))),'dark',True)
        box(k,(-wd+.14,h1-.24,belt-.22),(wd-.14,h1,belt-.02),'leather')
        for x in(-.40,.40): box(k,(x-.23,sz-.30,fl+.09),(x+.23,sz+.24,fl+.25),'leather');box(k,(x-.22,sz-.44,fl+.16),(x+.22,sz-.30,fl+.74),'leather')
        if name in('sedan','hatch','suv'): box(k,(-wd+.16,sz-1.30,fl+.09),(wd-.16,sz-.82,fl+.27),'leather');box(k,(-wd+.16,sz-1.44,fl+.18),(wd-.16,sz-1.30,fl+.74),'leather')
        wh=np.array([-.40,min(h1-.30,sz+.52),belt+.02]);rod(k,[wh+[-.15,0,.10],wh+[-.15,0,0],wh+[.15,0,0],wh+[.15,0,.10]],.013,'chrome',(4,));rod(k,[wh,wh+[0,.26,-.20]],.016,'dark',(4,))
    FEATURES[name](k,dict(q=q,t=t,hull=hull,cab=cab,L=L,W=W,H=H,c=c,r=r,belt=belt,wd=wd,wb=wb,lo=lo,y0=y0,y1=y1,keel=keel,sheer=sheer,wide=wide,b0=b0,b1=b1,d0=d0,d1=d1,Sw=Sw,So=So,bed=bed,near=near))

# ---------------------------------------------------------------- what makes each of the seven its own
def finial(k,p,h=.11,keep=1): turn(k,p,(0,0,1),[(.020,0),(.034,h*.25),(.016,h*.5),(.024,h*.72),(.0,h)],6,'chrome',keep=keep)
def f_sedan(k,e):
    """the city barge: a tall curled stem with a comb, a cabin with upright ends under a lacquer roof, a low scroll and two folded sails at the stern"""
    for i,z in enumerate((1.20,1.27,1.34)): rod(k,[(0,2.48,z),(0,2.58-.02*i,z+.012)],[.020,.008],'chrome',(4,3),1)
    rod(k,curve([(0,-2.38,.96),(0,-2.48,.99),(0,-2.49,1.03),(0,-2.43,1.05)],6),[.035,.032,.030,.026,.022,.018],'chrome',(5,3,3),2)
    sail(k,(0,-1.86,.88),(10,26),.52,.13,0.)
    cab=e['cab']
    for y in(e['b0']+.07,e['b1']-.07): finial(k,cab.at(y,1,0))
def f_hatch(k,e):
    """the beetle: one thick horn with a forked tip, and a lacquer shell in two halves over the back that part at the tail"""
    rod(k,curve([(0,1.86,.74),(0,2.03,.84),(0,2.13,1.00),(0,2.155,1.16)],8),[.075,.070,.062,.054,.046,.040,.034,.030],'chrome',(6,4,3),2)
    for x in(1,-1): rod(k,[(0,2.155,1.14),(x*.07,2.165,1.24),(x*.12,2.14,1.31)],[.030,.020,.006],'chrome',(4,3,3),2)
    cab=e['cab'];b0=e['b0']
    for x in(1,-1):
        def f(a,b,x=x):
            p=cab.at(lerp(-.30,b0+.04,min(1,a*1.25)),lerp(.985,.10,b),.035+.11*a*a);g=max(0,a-.8)/.2;p=p*[1-.30*a**3*(1-b)-.55*g*b,1,1]+[.03+.07*a*a,-.20*g,.05*a*a+.03*g];return p*[x,1,1]
        plate(k,f,(9,5,3),(6,3,2),'paint',.012,(.011,'chrome'))
    rod(k,[(0,y,cab.at(y,1,.02)[2]+.015) for y in np.linspace(-.26,.50,5)],.018,'chrome',(4,3),1)
def f_coupe(k,e):
    """the ram: a broad brow with two horns and a ring, a helm with a slit for a cabin and a comb on it, two low fins on the tail"""
    sail(k,(0,-1.95,.78),(10,25),.50,.12,0.)
    for x in(1,-1):
        rod(k,curve([(x*.36,2.36,.92),(x*.62,2.40,.97),(x*.86,2.50,1.04),(x*.93,2.60,1.13),(x*.90,2.66,1.22)],9),[.085,.080,.070,.060,.050,.040,.028,.016,.006],'chrome',(6,4,3),2)
    cab=e['cab'];plate(k,lambda a,b:np.array([0,lerp(.46,-1.10,a),cab.at(lerp(.46,-1.10,a),1,0)[2]-.02+b*(.02+.055*math.sin(math.pi*a)**.6)]),(9,5,3),(2,),'chrome',.010)
    for s in(.62,.80): strim(k,cab,[(y,s) for y in np.linspace(e['b0']+.62,e['b1']-.13,9)],.012,'chrome',.004,1 if s<.7 else 0)
def f_wedge(k,e):
    """the dart: a long bowsprit, a back fin from the canopy to the tail and two swept tail fins"""
    rod(k,[(0,2.20,.40),(0,2.42,.395),(0,2.55,.39)],[.036,.024,.004],'chrome',(5,4,3),2)
    for x in(1,-1):
        plate(k,lambda a,b,x=x:np.array([x*(.52+.20*b),lerp(-1.20,-1.95,a)-.46*b-.10*b*a,.70+.36*b*(.35+.65*a)]),(6,3,2),(4,2,2),'paint',.010,(.010,'chrome'))
    cab=e['cab'];base=lambda y:(max(cab.at(y,1,0)[2],e['sheer'](y)) if y>e['b0'] else e['sheer'](y))-.03
    plate(k,lambda a,b:np.array([0,lerp(-.35,-2.30,a)-.12*b,lerp(base(lerp(-.35,-2.30,a)),lerp(.96,1.06,a**.7),b)]),(9,5,3),(2,),'paint',.010,(.010,'chrome'))
def f_suv(k,e):
    """the high wagon: an upright stem with a finial, a cage of ribs under a lacquer roof, a lantern at each corner"""
    finial(k,(0,2.455,1.62),.16)
    rod(k,curve([(0,-2.40,1.20),(0,-2.50,1.30),(0,-2.50,1.44),(0,-2.42,1.50)],6),[.034,.030,.026,.022,.018,.012],'chrome',(5,3,3),2)
    cab=e['cab']
    for y in(e['b0']+.07,e['b1']-.07): finial(k,cab.at(y,1,0)-[0,0,.03])
    for y in(e['b1']-.20,e['b0']+.16):
        for x in(1,-1):
            p=cab.at(y,.40,0)*[x,1,1];a=p+[x*.12,0,.06];rod(k,[p,p+[x*.06,0,.07],a],.012,'chrome',(4,3),1);rod(k,[a,a+[0,0,-.07]],.006,'chrome',(3,))
            turn(k,a+[0,0,-.30],(0,0,1),[(.0,0),(.045,.07),(.045,.16),(.0,.23)],5,'glow',smooth=False);turn(k,a+[0,0,-.09],(0,0,1),[(.050,0),(.058,.012),(.012,.03)],6,'chrome',keep=0);turn(k,a+[0,0,-.33],(0,0,1),[(.0,0),(.030,.025),(.050,.035)],6,'chrome',keep=0)
def f_pickup(k,e):
    """the hauler: a wheelhouse, an open bed behind it with slatted sides that rise to the stern, a load of raw crystal, a tow horn at the stem"""
    b0,b1=e['bed'];wd=e['wd'];belt=e['belt'];fz=belt-.30;up=lambda y:.10*((b1-y)/(b1-b0))**2
    box(k,(-wd+.10,b0,fz-.03),(wd-.10,b1,fz),'leather',1,'Z');box(k,(-wd+.10,b1-.02,fz-.02),(wd-.10,b1,belt+.05),'dark',0,'yYZ');box(k,(-wd+.10,b0,fz-.02),(wd-.10,b0+.02,belt+.05),'dark',0,'yYZ')
    for x in(1,-1):
        for z in(1.11,1.20): plate(k,lambda a,b,x=x,z=z:np.array([x*(wd-.05),lerp(b1+.04,b0-.08,a),z+.6*up(lerp(b1+.04,b0-.08,a))+b*.06]),(7,4,2),(2,),'paint',.022)
        for y in np.linspace(b0+.02,b1-.02,6): rod(k,[(x*(wd-.052),y,1.02),(x*(wd-.052),y,1.28+.6*up(y))],.017,'chrome',(4,3),1)
    for z in(1.19,1.28): box(k,(-wd+.05,b0-.06,z),(wd-.05,b0-.02,z+.055),'paint',1)
    if e['near']:
        for p,s,h in(((-.32,-1.95,fz),.15,.46),((.22,-1.62,fz),.19,.60),((-.12,-1.22,fz),.13,.40),((.40,-2.15,fz),.11,.34)): turn(k,p,(.25*p[0],.2,1),[(s*.7,0),(s,h*.35),(s*.8,h*.72),(.0,h)],5,'glow',smooth=False)
        box(k,(-.70,-1.15,fz),(-.10,-.80,fz+.30),'dark');box(k,(.20,-1.25,fz),(.72,-.86,fz+.24),'dark')
    rod(k,curve([(0,2.74,1.22),(0,2.85,1.30),(0,2.89,1.42)],5),[.046,.040,.032,.022,.010],'chrome',(5,3,3),2)
    cab=e['cab']
    for y in(e['b0']+.07,e['b1']-.07): finial(k,cab.at(y,1,0)-[0,0,.03])
def f_van(k,e):
    """the shell carrier: the hold is a turned boat, its bow over the driver, its keel a fin on the roof that ends in a curl, laid strakes on its flanks"""
    cab=e['cab'];b0=e['b0'];b1=e['b1'];H=e['H']
    plate(k,lambda a,b:np.array([0,lerp(b1-.10,b0+.02,a),cab.at(lerp(b1-.10,b0+.02,a),1,0)[2]-.02+b*(.02+.04*math.sin(math.pi*min(1,a*1.6))**.5)]),(11,6,3),(2,),'chrome',.011)
    rod(k,curve([(0,b0+.10,H-.14),(0,b0-.04,H-.08),(0,b0-.11,H-.02),(0,b0-.07,H+.03),(0,b0-.01,H)],7),[.03,.028,.026,.024,.022,.02,.016],'chrome',(5,3,3),2)
    for s in(.17,.31,.45,.62): strim(k,cab,[(y,s) for y in np.linspace(b0+.06,(e['d0']-.06 if s<.5 else b1-.5),9)],.013,'chrome',.004,1 if s in(.31,.62) else 0)
    rod(k,curve([(0,2.76,1.18),(0,2.84,1.24),(0,2.865,1.34),(0,2.82,1.40)],6),[.040,.036,.032,.026,.020,.012],'chrome',(5,3,3),2)
FEATURES=dict(sedan=f_sedan,hatch=f_hatch,coupe=f_coupe,wedge=f_wedge,suv=f_suv,pickup=f_pickup,van=f_van)
TYPES['sedan'].update(post=[(0,2.49,1.12),(0,2.52,1.28),(0,2.46,1.40),(0,2.36,1.43),(0,2.31,1.37),(0,2.35,1.31)],tip=.016)
TYPES['hatch'].update(post=[(0,2.02,.70)],tip=.040,blade=dict(fh=.40,rh=.40,fs=.10,ft=.10,rs=.12,rt=.16,fu=-.05,ru=-.05))
TYPES['coupe'].update(post=[(0,2.50,.60),(0,2.50,.86)],tip=.040,blade=dict(fh=.50,rh=.46,fs=.10,ft=.12,rs=.16,rt=.26))
TYPES['wedge'].update(post=[(0,2.36,.40)],tip=.036,blade=dict(fh=.46,rh=.52,fs=.42,ft=.30,rs=.38,rt=.30,ry=.10,ru=.08))
TYPES['suv'].update(post=[(0,2.47,1.20),(0,2.47,1.45),(0,2.455,1.62)],tip=.022,blade=dict(fs=.14,ft=.18,rs=.16,rt=.26))
TYPES['pickup'].update(post=[(0,2.74,1.10),(0,2.74,1.22)],tip=.046,blade=dict(fs=.12,ft=.16,rs=.14,rt=.22))
TYPES['van'].update(post=[(0,2.76,1.04),(0,2.76,1.18)],tip=.040,blade=dict(fs=.12,ft=.16,rs=.14,rt=.22))

def facing(V,T,sl,names):
    """how many triangles of the outer skin look inward (the lining of the cabin is left out): counted by a ray along each normal"""
    from mathutils.bvhtree import BVHTree
    from mathutils import Vector
    bv=BVHTree.FromPolygons([Vector(v) for v in V],[tuple(int(i) for i in t) for t in T]);bad={};lin=names.index('leather') if 'leather' in names else -1;ctr=V.mean(0)
    P=V[T];fn=np.cross(P[:,1]-P[:,0],P[:,2]-P[:,0]);ar=np.linalg.norm(fn,axis=1);fn/=np.maximum(ar[:,None],1e-12);cc=P.mean(1)
    for i in range(len(T)):
        if sl[i]==lin or ar[i]<4e-4: continue
        n=0;p=Vector(cc[i]+fn[i]*.004);d=Vector(fn[i])
        for _ in range(12):
            h=bv.ray_cast(p,d,20.)
            if h[0] is None: break
            n+=1;p=h[0]+d*.002
        if n%2==1: bad[names[sl[i]]]=bad.get(names[sl[i]],0)+1
    return bad

PARTS={}
for _c in CARS: PARTS['car_'+_c]=(lambda k,c=_c:skiff(k,c),160,.50,3,True);PARTS['car_'+_c+'_door']=(lambda k,c=_c:skiff(k,c,True),161,.30,2,False)
if __name__=='__main__':
    a=sys.argv[sys.argv.index('--')+1:];tot={}
    for p in (a[1:] or list(PARTS)):
        fn,seed,ao,lods,ground=PARTS[p]
        try:
            res_=make(p,fn,a[0],seed,lods=lods,ao=ao,ground=ground,samples=32);V,T,N,C,sl,names,uv=res_[0]
            fnn=np.cross(V[T[:,1]]-V[T[:,0]],V[T[:,2]]-V[T[:,0]]);odd=int(((fnn[:,None]*N).sum(2)<0).any(1).sum())
            print('HULL',p,'tris',[len(r[1]) for r in res_],'winding against normal',odd,'inward',facing(V,T,sl,names) if not p.endswith('_door') else '-','slots',names,flush=True)
        except Exception:
            import traceback;print('Error in',p);traceback.print_exc();sys.stderr.flush()
