"""The city's building parts, remodelled stone by stone at the size and openings of the old ones.
usage: blender -b --factory-startup -P kit_gothic.py -- <out folder> <preview folder or -> <part> [part ...]"""
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import numpy as np, math
from kitlib import Kit,make,fbm,noise
def X(s,a,b): return (a,b) if s>0 else (-b,-a)

def pier(k,x0,x1,y0,y1,z0,z1,course=.62,**kw):
    """a square pier: every course is one or two through stones"""
    n=max(1,int(round((z1-z0)/course))) if k.lod<2 else 1; zs=np.linspace(z0,z1,n+1)
    # a plain core behind the joints, or daylight shines through them
    if k.lod<2 and min(x1-x0,y1-y0)>.3:
        a,b,c,d,h=x0+.05,x1-.05,y0+.05,y1-.05,z1-.02; k.add([(a,c,z0),(b,c,z0),(b,d,z0),(a,d,z0),(a,c,h),(b,c,h),(b,d,h),(a,d,h)],[(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7),(4,5,6,7)],.4,False)
    for i in range(n):
        if (x1-x0)>.7 and i%2 and k.lod==0:
            m=x0+(x1-x0)*k.rng.uniform(.38,.62); k.block((x0,y0,zs[i]+.003),(m-.003,y1,zs[i+1]-.003),faces='xyYZ',**kw);k.block((m+.003,y0,zs[i]+.003),(x1,y1,zs[i+1]-.003),faces='XyYZ',**kw)
        else: k.block((x0,y0,zs[i]+.003),(x1,y1,zs[i+1]-.003),faces='xXyYZ',**kw)
def steps(k,x0,x1,y0,y1,rows,**kw):
    for z0,z1,o in rows: k.block((x0-o,y0-o,z0),(x1+o,y1+o,z1-.003),faces='xXyYzZ',r=.045,**kw)

def portal_bay(k):
    cx,cz=-1.12,6.87;Ri,Ro=5.74,6.57
    for s in(1,-1):
        x0,x1=X(s,4.62,5.50); steps(k,x0,x1,-.70,.70,((0,.40,.17),(.40,.66,.12),(.66,.86,.05)),cell=.4)
        pier(k,*X(s,4.74,5.42),-.60,.60,.86,6.2)
        for px,py in((4.74,-.62),(4.74,.62),(5.42,-.62),(5.42,.62)): k.shaft(s*px,py,.86,6.24,.115)
        k.shaft(s*4.66,0,.86,6.24,.135)
        steps(k,x0,x1,-.72,.72,((6.24,6.42,.02),(6.42,6.66,.10),(6.66,6.86,.16)),cell=.4)
    k.ring(cx,cz,Ri,Ri+.44,-.56,.56,11,cell=.42)
    k.ring(cx,cz,Ri+.40,Ro-.02,-.72,.72,13,cell=.42)
    for y in(-.60,.60): k.arc(cx,cz,Ri+.40,y,.085,amt=.004,keep=1); k.arc(cx,cz,Ri+.03,y*.72,.075,amt=.004,keep=0)
    for y0,y1 in((-.86,-.68),(.68,.86)): k.ring(cx,cz,Ro-.06,Ro+.12,y0,y1,9,cell=.5,r=.045,keep=1)
    k.block((-.26,-.80,12.30),(.26,.80,13.30),r=.05,faces='xXyYzZ')
    for y in(-.78,.78):
        for t in(.16,.34,.52,.70,.86):
            a=t*math.acos(-cx/Ro)
            for s in(1,-1): k.crocket((s*(cx+(Ro+.08)*math.cos(a)),y,cz+(Ro+.08)*math.sin(a)),(s*math.cos(a),0,math.sin(a)),(-s*math.sin(a),0,math.cos(a)),.30)
    k.finial(0,0,13.2,1.1,.20)

def slate_roof(k,D=4.2,posts=True):
    Xe,Zr=5.72,8.22; L=math.hypot(Xe,Zr-.2); ux,uz=-Xe/L,(Zr-.2)/L; nx,nz=uz,-ux
    rows=26 if k.lod==0 else 9 if k.lod==1 else 1; e=L/rows; k.slot='slate'
    for s in(1,-1):
        for i in range(rows):
            y=-D; q0=np.array([Xe+ux*e*i,.2+uz*e*i]); lift=.05 if k.lod==0 else .07 if k.lod==1 else .04
            sag=lambda y,u: -.05*math.cos(y/D*1.4)*math.sin(math.pi*min(1,u))
            while y<D-1e-3:
                w=k.rng.uniform(.34,.60) if k.lod==0 else 2*D/(3 if k.lod==1 else 1); b=min(D,y+w); b=D if D-b<.18 else b
                if not(k.lod==0 and k.rng.random()<.018):
                    dr=k.rng.normal(0,.03) if k.lod==0 else 0; l2=lift+(abs(k.rng.normal(0,.016)) if k.lod==0 else 0); V=[]
                    for u,h in((-.02+dr,l2),(-.02+dr,l2-.035),(1.05,.012)):
                        for yy in(y+.006,b-.006):
                            p=q0+np.array([ux,uz])*e*u+np.array([nx,nz])*(h+sag(yy,(i+u)/rows)); V.append((s*p[0],yy,p[1]))
                    k.add(V,[(0,1,5,4),(2,3,1,0)],None,False,flip=s<0)
                y=b
    # boards and rafters seen from inside, the ridge, the gutter beam
    k.slot='wood'
    for s in(1,-1):
        V=[(s*Xe,-D,.02),(s*Xe,D,.02),(0,-D,Zr-.24),(0,D,Zr-.24)]; k.add(V,[(0,2,3,1)],.4,False,flip=s<0)
        if k.lod==0: k.add([(x,y,z+.10) for x,y,z in V],[(0,2,3,1)],.4,False,flip=s>0)   # their upper side, seen where a slate is missing
        for y in np.linspace(-D+.12,D-.12,7 if k.lod==0 else 3): k.tube([(s*(Xe+.10),y,-.08),(s*.05,y,Zr-.36)],.10,4,smooth=False,twist=.78,keep=1)
        k.block((min(s*5.62,s*5.38),-D,-.12),(max(s*5.62,s*5.38),D,.16),faces='xXyYzZ',cell=1.2)
    k.block((-.12,-D+.1,Zr-.55),(.12,D-.1,Zr-.2),faces='xXyYzZ',cell=1.4,keep=1)
    # carved barge boards at both ends
    for y in(-D-.06,D-.02):
        for s in(1,-1):
            n=9 if k.lod==0 else 1
            for i in range(n):
                a,b=i/n,(i+1)/n; p=lambda t,o:(s*(Xe+.16+(0-Xe-.16)*t),.05+(Zr+.12-.05)*t-o)
                d=.46 if n==1 else .40
                V=[];
                for yy in(y,y+.08):
                    for t in((a,(a+b)/2,b) if n>1 else (a,b)):
                        dd=d+(.16 if n>1 and t==(a+b)/2 else 0); V+= [(p(t,-.10)[0],yy,p(t,-.10)[1]),(p(t,dd)[0],yy,p(t,dd)[1])]
                m=len(V)//2//2; F=[]
                for j in range(m-1): F+=[(j*2,j*2+1,j*2+3,j*2+2),(2*m+j*2+2,2*m+j*2+3,2*m+j*2+1,2*m+j*2),(j*2+1,2*m+j*2+1,2*m+j*2+3,j*2+3)]
                k.add(V,F,.7,False,flip=s>0)
    if not posts: return
    # trusses with wall posts that come down onto the masonry
    for y in((-D+.45,0,D-.45) if k.lod<2 else (-D+.45,D-.45)):
        for s in(1,-1):
            k.block((min(s*5.55,s*5.27),y-.14,-3.3),(max(s*5.55,s*5.27),y+.14,.1),faces='xXyYzZ',cell=1.2,r=.03)
            a=np.linspace(0,math.pi/2,8 if k.lod==0 else 4); k.tube([(s*(5.30-2.45*(1-math.cos(t))),y,-2.7+5.6*math.sin(t)) for t in a],.12,5,keep=1,amt=.01)
            k.tube([(s*5.45,y,.0),(s*.05,y,Zr-.75)],.15,4,smooth=False,twist=.78,keep=1)
        k.block((-2.75,y-.12,3.05),(2.75,y+.12,3.42),faces='xXyYzZ',cell=1.4,keep=1)
        k.block((-.13,y-.13,3.3),(.13,y+.13,Zr-.6),faces='xXyYzZ',cell=1.4,keep=1)
        k.lathe(0,y,[(.02,2.45),(.13,2.62),(.20,2.86),(.12,3.02),(.16,3.10)],8,keep=0)
    k.slot='stone'
    for y in((-D+.45,0,D-.45) if k.lod<2 else ()):
        for s in(1,-1):
            x0,x1=X(s,5.22,5.66); k.block((x0,y-.22,-3.52),(x1,y+.22,-3.28),r=.03,keep=1); k.lathe(s*5.42,y,[(.03,-4.05),(.12,-3.9),(.20,-3.7),(.24,-3.52)],8,keep=1)
    n=11 if k.lod==0 else 1
    for i in range(n): a=-D-.05+(2*D+.1)*i/n;b=-D-.05+(2*D+.1)*(i+1)/n; k.lathe(0,0,[(0,0)],3,keep=-1); k.tube([(0,a+.01,Zr+.02),(0,b-.01,Zr+.02+k.rng.normal(0,.012))],.17,6,amt=.012)
    k.slot='iron'
    if k.lod==0:
        for y in np.linspace(-D+.2,D-.2,19): k.tube([(0,y,Zr+.15),(0,y,Zr+.55)],.018,4); k.lathe(0,y,[(.0,Zr+.50),(.05,Zr+.57),(.0,Zr+.68)],5,amt=0)
        k.tube([(0,-D,Zr+.32),(0,D,Zr+.32)],.016,4)
    k.slot='stone'
    for y in(-D+.02,D-.02): k.finial(0,y,Zr+.05,1.15,.20)

def tracery_wall(k):
    # parapet with blind panels
    k.wall(-2,2,-.27,.27,0,1.55,.52,1.0,'yY')
    for f in(-1,1):
        for i in range(4):
            x=-1.5+i; y0,y1=(-.35,-.25) if f<0 else (.25,.35)
            for q in((x-.40,x+.40,1.30,1.40),(x-.40,x+.40,.30,.40),(x-.40,x-.30,.40,1.30),(x+.30,x+.40,.40,1.30)): k.block((q[0],y0,q[2]),(q[1],y1,q[3]),cell=.5,r=.025,faces='xXyzZ' if f<0 else 'xXYzZ',chip=.3,keep=1)
            if k.lod==0: k.ring(0,0,.10,.17,y0,y1,8,0,math.pi/2,faces='yYzZ') if False else k.tube([(x+.19*math.cos(a),y0*.5+y1*.5+f*.02,.85+.19*math.sin(a)) for a in np.linspace(0,2*math.pi,13)],.045,5,cap=False)
    k.course(-2,2,-.40,.40,1.55,1.68,1.3,r=.05); k.course(-2,2,-.34,.34,1.68,1.80,1.3,r=.05,keep=1)
    # jambs, mullion and their shafts
    for s in(1,-1):
        pier(k,*X(s,1.58,2.0),-.27,.27,1.80,6.55,.60)
        for y in(-.24,.24): k.shaft(s*1.60,y,1.80,5.12,.065,7)
    k.block((-.11,-.20,1.80),(.11,.20,5.1),cell=.9,r=.04,faces='xXyY')
    for y in(-.22,.22): k.shaft(0,y,1.80,5.12,.065,7)
    # two pointed lights with a round eye between them, all moulded in stone
    for c in(-.85,.85):
        for y,r in((0,.10),(-.17,.055),(.17,.055)):
            half=.74; R=1.28; cxx=half-R; a=np.linspace(0,math.acos(-cxx/R),9); p=[(c+cxx+R*math.cos(t),y,5.05+R*math.sin(t)) for t in a]; p2=[(2*c-q[0],q[1],q[2]) for q in p[::-1]][1:]; k.tube(p+p2,r,6 if r>.08 else 5,keep=1 if r>.08 else 0,amt=.004)
    for y,r in((0,.09),(-.17,.05),(.17,.05)): k.tube([(.37*math.cos(a),y,6.12+.37*math.sin(a)) for a in np.linspace(0,2*math.pi,17)],r,6,cap=False,keep=1 if r>.08 else 0)
    if k.lod==0:
        for i in range(4):
            a=i*math.pi/2+math.pi/4; k.tube([(.16*math.cos(a)+.15*math.cos(b),0,6.12+.16*math.sin(a)+.15*math.sin(b)) for b in np.linspace(a-2.2,a+2.2,8)],.035,5)
    # the web above the lights, front and back, cut to the curves
    n=28 if k.lod==0 else 12 if k.lod==1 else 6; xs=np.linspace(-1.60,1.60,n+1)
    def low(x):
        d=abs(abs(x)-.85); z=5.05+math.sqrt(max(0,1.28**2-(d+.54)**2)) if d<.74 else 5.05
        if abs(x)<.37 and z<6.12+math.sqrt(.37**2-x*x): z=max(z,min(6.12+math.sqrt(.37**2-x*x),6.5))
        return z
    for y,f in((-.13,False),(.13,True)):
        V=[];F=[]
        for i,x in enumerate(xs): V+=[(x,y,low(x)),(x,y,6.6)]
        F=[(i*2,i*2+2,i*2+3,i*2+1) for i in range(n)]; k.add(V,F,.5,False,flip=f)
    k.course(-2,2,-.32,.32,6.50,6.66,1.3,r=.05); k.course(-2,2,-.38,.38,6.66,6.88,1.1,r=.05,keep=1); k.course(-2,2,-.30,.30,6.88,7.10,1.0,r=.05)

def reliquary_door(k):
    orders=((1.76,2.04,-.10,1.08,2.21),(2.02,2.32,-.42,.55,2.49),(2.30,2.62,-.78,.20,2.77))
    cz=3.20
    for s in(1,-1):
        for i,(a,b,y0,y1,R) in enumerate(orders):
            x0,x1=X(s,a,b); k.block((x0-(.05 if s<0 else 0),y0-.05,0),(x1+(.05 if s>0 else 0),y1,.36),faces='xXyYZ',r=.04)
            pier(k,x0,x1,y0,y1,.36,3.02,.55); k.block((x0-.05,y0-.08,2.98),(x1+.05,y1+.04,3.20),faces='xXyYzZ',r=.04,keep=1)
            k.shaft(s*(a+.02),y0-.02,.36,3.0,.085,8)
        k.wall(*X(s,2.60,3.02),-.95,.30,0,4.1,.5,.9,'xXyY')
        k.pinnacle(s*2.82,-.60,4.05,3.1,.52)
    for i,(a,b,y0,y1,R) in enumerate(orders):
        c=a-R; k.ring(c,cz,R,R+.30,y0,y1,9+i,cell=.45,faces='yYz' if i<2 else 'yYzZ'); k.arc(c,cz,R+.02,y0-.01,.08,keep=1); k.arc(c,cz,R+.17,y0-.02,.05,keep=0)
    # steep gable over the door, with a sunk trefoil
    Zt,Zb,W=8.1,4.0,2.62
    for s in(1,-1):
        n=7 if k.lod==0 else 2 if k.lod==1 else 1
        for i in range(n):
            a,b=i/n,(i+1)/n; p=lambda t:(W*(1-t),Zb+(Zt-Zb)*t); d=np.array([W,Zt-Zb]);d/=np.linalg.norm(d); (xa,za),(xb,zb)=p(a),p(b); L=math.hypot(xb-xa,zb-za)
            def warp(V,xa=xa,za=za,s=s): return np.stack([s*(xa-V[:,0]*d[0]+V[:,2]*d[1]),V[:,1],za+V[:,0]*d[1]+V[:,2]*d[0]],1)
            k.block((.004,-1.02,-.10),(L-.004,-.42,.16),faces='xXyYzZ',warp=warp,flip=s>0,r=.04)
            if i<n-1 or n==1: q=p(b if n>1 else .5); k.crocket((s*(q[0]+.13),-.72,q[1]+.08),(s*d[1],0,d[0]),(-s*d[0],0,d[1]),.34)
    outer=lambda x: cz+math.sqrt(max(0,(2.77+.30)**2-(abs(x)+.47)**2)); m=20 if k.lod==0 else 8 if k.lod==1 else 4; xs=np.linspace(-W,W,m+1)
    for y,f in((-.82,False),(-.45,True)):
        V=[]
        for x in xs: top=Zb+(Zt-Zb)*(1-abs(x)/W); lo=min(outer(x),top); V+=[(x,y,lo-.05),(x,y,top)]
        k.add(V,[(i*2,i*2+2,i*2+3,i*2+1) for i in range(m)],.35,False,flip=f)
    if k.lod<2:
        for i in range(3): a=math.pi/2+i*2*math.pi/3; k.tube([(.17*math.cos(a)+.19*math.cos(b),-.86,6.75+.17*math.sin(a)+.19*math.sin(b)) for b in np.linspace(a-2.1,a+2.1,8)],.05,5,keep=1)
        k.tube([(.50*math.cos(a),-.84,6.75+.50*math.sin(a)) for a in np.linspace(0,2*math.pi,17)],.06,6,cap=False,keep=1)
    k.finial(0,-.72,8.05,1.25,.20)

def forge_bay(k):
    cz=3.84
    for s in(1,-1):
        k.wall(*X(s,3.02,3.92),-1.62,3.15,0,3.6,.60,1.1,'xXyY') if k.lod==2 else pier(k,*X(s,3.05,3.92),-1.62,-.55,.5,3.6,.62)
        if k.lod<2:
            # long side wall laid along the depth
            ys=np.linspace(-.55,3.15,6 if k.lod==0 else 3); rows=6 if k.lod==0 else 2
            for r in range(rows):
                z0,z1=.5+3.1*r/rows,.5+3.1*(r+1)/rows
                for i in range(len(ys)-1): o=(.25 if r%2 else 0) if k.lod==0 else 0; a,b=(ys[i]+o if i else -.55),min(ys[i+1]+o,3.15); x0,x1=X(s,3.05,3.9); k.block((x0,a+.004,z0+.003),(x1,b-.004,z1-.003),faces='xXYZ',cell=.45)
        x0,x1=X(s,3.0,3.97); k.block((x0,-1.72,0),(x1,3.2,.28),faces='xXyYZ',r=.05,cell=.6); k.block((x0,-1.68,.28),(x1,3.18,.5),faces='xXyYZ',r=.05,cell=.6,keep=1)
        k.block((X(s,2.95,3.97)[0],-1.72,3.6),(X(s,2.95,3.97)[1],3.2,3.86),faces='xXyYzZ',r=.05,cell=.6)
        k.wall(*X(s,3.35,3.95),-1.6,3.1,3.86,5.35,.5,1.0,'xXyY'); k.block((X(s,3.25,3.97)[0],-1.7,5.35),(X(s,3.25,3.97)[1],3.2,5.55),faces='xXyYzZ',r=.05,cell=.6)
        k.slot='iron'
        for z in(1.15,2.75): k.block((X(s,2.98,3.98)[0],-1.67,z),(X(s,2.98,3.98)[1],-1.05,z+.16),r=.015,amt=.002,chip=0,faces='xXyzZ',keep=1)
        if k.lod==0:
            for z in(1.23,2.83):
                for x in(3.15,3.5,3.8): k.lathe(s*x,-1.68,[(.05,z-.04),(.05,z+.04)],6,amt=0) if False else k.block((min(s*x-.045,s*x+.045),-1.72,z-.045),(max(s*x-.045,s*x+.045),-1.66,z+.045),r=.02,amt=0,chip=0)
        k.slot='stone'
    k.ring(0,cz,3.0,3.42,-1.66,1.70,9,cell=.5,r=.045); k.ring(0,cz,3.38,3.62,-1.72,-1.40,11,cell=.5,r=.04,keep=1); k.ring(0,cz,3.0,3.42,1.70,3.10,9,cell=.7,faces='yYzZ')
    k.block((-.36,-1.95,6.70),(.36,-1.10,7.62),r=.06,amt=.02)      # great keystone
    k.slot='iron'; k.ring(0,cz,2.95,3.02,-1.40,-1.22,8,cell=.7,r=.01,amt=0,chip=0,keep=1)
    # a hood under the crown with hanging chains
    k.block((-1.30,-1.35,5.25),(1.30,1.2,5.38),r=.02,amt=.004,chip=0,cell=.9)
    for s in(1,-1):
        for y in(-1.2,1.05): k.tube([(s*1.15,y,5.3),(s*1.7,y,6.32)],.035,5,keep=1)
    V=[(-1.30,-1.35,5.38),(1.30,-1.35,5.38),(1.30,1.2,5.38),(-1.30,1.2,5.38),(-.55,-.6,6.35),(.55,-.6,6.35),(.55,.5,6.35),(-.55,.5,6.35)]; k.add(V,[(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7),(1,0,3,2)],.5,False)
    k.slot='stone'

def ribbed_vault(k):
    c,cz,R=-.80,7.40,6.08; D=2.39
    # stone web between the ribs, in courses that follow the curve
    n=9 if k.lod==0 else 5 if k.lod==1 else 3; a1=math.acos(-c/R)
    for s in(1,-1):
        for i in range(n):
            a,b=a1*i/n,a1*(i+1)/n; m=3 if k.lod==0 else 1
            for j in range(m):
                y0,y1=-D+2*D*j/m,-D+2*D*(j+1)/m; o=k.rng.normal(0,.012) if k.lod==0 else 0; V=[]
                for r in(R-.32+o,R-.04):
                    for t in(a+.002,b-.002):
                        for y in(y0+.004,y1-.004): V.append((s*(c+r*math.cos(t)),y,cz+r*math.sin(t)))
                F=[(0,2,3,1),(4,5,7,6)]
                if j==0: F.append((0,4,6,2))
                if j==m-1: F.append((1,3,7,5))
                k.add(V,F,None,False,flip=s<0)
    for y in(-D+.16,D-.16): k.arc(c,cz,R-.46,y,.17,seg=8,n=18,keep=1 if y<0 else 0,amt=.006); k.arc(c,cz,R-.30,y,.10,seg=6,n=14,keep=0)
    # diagonal ribs crossing at a carved boss
    for s in(1,-1):
        for f in(1,-1):
            t=np.linspace(0,1,14); P=[]
            for u in t: x=s*(4.75*(1-u)); a=math.acos(min(1,(abs(x)-c)/(R-.40))); P.append((x,f*(D-.2)*(1-u),cz+(R-.46)*math.sin(a)))
            k.tube(P,.13,7,keep=1,amt=.006)
    k.lathe(0,0,[(.03,12.25),(.20,12.32),(.34,12.45),(.30,12.6),(.36,12.72),(.22,12.86)],10,keep=1)
    if k.lod==0:
        for i in range(8): a=i*math.pi/4; k.leaf((.26*math.cos(a),.26*math.sin(a),12.36),(math.cos(a),math.sin(a),0),.34,.24)
    for s in(1,-1):
        for y in(-D+.16,D-.16): k.lathe(s*4.92,y,[(.05,6.62),(.15,6.78),(.22,6.98),(.26,7.08),(.26,7.20)],8,keep=1)

def cluster_column(k):
    k.lathe(0,0,[(.72,.02),(.72,.20),(.66,.24),(.70,.34),(.70,.46),(.60,.54),(.56,.62)],12,sq=.55,rot=math.pi/12,amt=.012)
    k.lathe(0,0,[(.40,.5),(.40,6.2)],10,keep=1)
    for i in range(8): a=i*math.pi/4; r=.155 if i%2==0 else .115; k.shaft(.41*math.cos(a),.41*math.sin(a),.56,6.35,r,9,ring=False)
    if k.lod<2: k.lathe(0,0,[(.50,3.30),(.60,3.36),(.62,3.46),(.60,3.56),(.50,3.62)],16,keep=1)
    k.lathe(0,0,[(.52,6.18),(.58,6.28),(.54,6.36),(.58,6.55),(.70,6.78),(.74,6.86)],16,amt=.006,sq=.15)
    if k.lod==0:
        for i in range(12): a=i*math.pi/6; k.leaf((.55*math.cos(a),.55*math.sin(a),6.34),(math.cos(a),math.sin(a),0),.46,.28)
    k.lathe(0,0,[(.75,6.86),(.75,7.0),(.70,7.04),(.74,7.10),(.74,7.16)],12,sq=.75,rot=math.pi/12,amt=.008)

def flying_buttress(k):
    for z0,z1,o in((0,.34,.0),(.34,.60,-.05)): k.block((-.80-o,-.75-o*.5,z0),(.80+o,.75+o*.5,z1),faces='xXyYZ',r=.05)
    pier(k,-.70,.70,-.66,.66,.60,3.15,.60); steps(k,-.70,.70,-.70,.70,((3.15,3.30,.07),(3.30,3.42,.02)))
    pier(k,-.60,.60,-.60,.62,3.42,5.35,.55); steps(k,-.60,.60,-.62,.64,((5.35,5.50,.10),(5.50,5.62,.04)))
    pier(k,-.47,.47,-.50,.60,5.62,6.55,.5)
    for f in(-1,1):   # blind panels on the faces
        for z0,z1,w in((1.0,2.85,.40),(3.75,5.1,.34)):
            y0,y1=(-.72,-.62) if f<0 else (.62,.72)
            if z0>3: y0,y1=(-.66,-.56) if f<0 else (.58,.68)
            for q in((-w,-w+.10,z0,z1),(w-.10,w,z0,z1),(-w,w,z0,z0+.10)): k.block((q[0],y0,q[2]),(q[1],y1,q[3]),r=.02,cell=.6,faces='xXyzZ' if f<0 else 'xXYzZ',keep=0)
            k.tube([(q,(y0+y1)/2,z) for q,z in((-w+.05,z1),(-w*.55,z1+.26),(0,z1+.42),(w*.55,z1+.26),(w-.05,z1))],.055,5,keep=0)
    k.pinnacle(0,.05,6.5,2.75,.86)
    # the flyer: wedge stones under a sloping coping that runs into the wall behind
    P=lambda t:(.55+3.35*t,5.05+2.55*t-.55*math.sin(math.pi*t)*(1-.35*t))
    n=8 if k.lod==0 else 4 if k.lod==1 else 2
    for i in range(n):
        a,b=i/n,(i+1)/n; (ya,za),(yb,zb)=P(a),P(b); V=[]
        for yy,zz in((ya,za),(yb,zb)):
            for x in(-.26,.26): V+=[(x,yy,zz),(x,yy,zz+.62)]
        k.add(V,[(0,2,6,4),(1,5,7,3),(0,4,5,1),(2,3,7,6)],None,False,flip=True)
    q=lambda t:(.55+3.35*t,5.75+2.62*t)
    m=5 if k.lod==0 else 1
    for i in range(m):
        (ya,za),(yb,zb)=q(i/m),q((i+1)/m); L=math.hypot(yb-ya,zb-za); d=((yb-ya)/L,(zb-za)/L)
        k.block((-.34,.004,-.06),(.34,L-.004,.16),r=.04,warp=lambda V,ya=ya,za=za,d=d:np.stack([V[:,0],ya+V[:,1]*d[0]-V[:,2]*d[1],za+V[:,1]*d[1]+V[:,2]*d[0]],1))
    V=[]
    for t in np.linspace(0,1,n+1):
        for x in(-.22,.22): V+=[(x,P(t)[0],P(t)[1]+.60),(x,q(t)[0],q(t)[1])]
    F=[]
    for i in range(n): b=i*4; F+=[(b,b+1,b+5,b+4),(b+2,b+6,b+7,b+3)]
    k.add(V,F,.5,False)

def broken_apse(k):
    # a ruined half round of wall with pilasters, blind arches and a torn top
    R0,R1,cy=5.15,5.80,.86; n=5; tops=[5.4,4.1,6.45,5.2,4.4]
    for i in range(n):
        a0,a1=math.pi*i/n,math.pi*(i+1)/n; rm=(R0+R1)/2; L=(a1-a0)*rm
        def warp(V,a0=a0): a=a0+V[:,0]/rm; r=R0+V[:,1]; return np.stack([-r*np.cos(a),cy+r*np.sin(a)*.93,V[:,2]],1)
        T=tops[i]; ns=k.rng.integers(1000); top=lambda x:T-1.0*abs(math.sin(x*1.7+ns))*(.3+x/L)-.35*math.sin(x*5+ns)
        k.wall(.0,L,0,.62,.35,T+.4,.52,1.0,'yY',top=top,warp=warp)
        k.block((0,-.10,0),(L,.75,.36),warp=warp,r=.05,cell=.5)
        if k.lod<2:   # blind arch on the inner face
            half=L/2-.62; zc=1.9; Ra=half*1.5; c=half-Ra; p=[(L/2+c+Ra*math.cos(t),-.05,zc+Ra*math.sin(t)) for t in np.linspace(0,math.acos(-c/Ra),8)]; p=p+[(L-q[0],q[1],q[2]) for q in p[::-1]][1:]; W=warp(np.array(p)); k.tube(W,.10,6,keep=1)
            for x in(L/2-half,L/2+half): w=warp(np.array([(x,-.06,0)]))[0]; k.shaft(w[0],w[1],.36,1.95,.10,7,ring=False)
        w=warp(np.array([(0,.30,0)]))[0]; pt=[6.3,5.2,6.5,5.9,6.2][i]
        k.lathe(w[0],w[1],[(.52,0),(.52,.4),(.44,.5),(.40,pt*.62),(.46,pt*.64),(.36,pt*.70),(.34,pt)],8,sq=.7,amt=.03)
    w=(R0+.3); k.lathe(w,cy,[(.52,0),(.52,.4),(.44,.5),(.40,3.6),(.30,3.9)],8,sq=.7,amt=.05)
    if k.lod<2:   # fallen stones
        for i in range(26 if k.lod==0 else 8):
            a=k.rng.uniform(.1,3.0); r=k.rng.uniform(3.6,5.0) if k.rng.random()<.6 else k.rng.uniform(5.9,6.4); p=np.array([-r*math.cos(a),cy+r*math.sin(a)*.93,0]); h=k.rng.uniform(.12,.38,3)*[1.3,1,.8]; q=k.rng.uniform(0,6.3); co,si=math.cos(q),math.sin(q)
            k.block(-h,h,cell=.35,r=.05,amt=.03,chip=1.5,warp=lambda V,p=p,co=co,si=si,h=h:np.stack([p[0]+V[:,0]*co-V[:,1]*si,p[1]+V[:,0]*si+V[:,1]*co,h[2]*.7+V[:,2]+V[:,0]*.15],1))

def gallery_rail(k):
    k.course(-2.12,2.12,-.24,.24,0,.16,1.2,r=.04); k.course(-2.12,2.12,-.19,.19,.16,.30,1.2,r=.04,keep=1)
    for x in(-2.0,0,2.0): k.block((x-.13,-.20,.28),(x+.13,.20,1.30),r=.03,faces='xXyY'); 
    for x in np.linspace(-2,2,9)[1:-1]:
        if abs(x)>.1: k.shaft(x,0,.30,.98,.055,7,ring=False)
    for i in range(8):
        c=-1.75+i*.5; h=.21
        for y,r in((0,.065),(-.11,.035),(.11,.035)):
            R=.36;cx=h-R; p=[(c+cx+R*math.cos(t),y,.96+R*math.sin(t)) for t in np.linspace(0,math.acos(-cx/R),5)]; k.tube(p+[(2*c-q[0],q[1],q[2]) for q in p[::-1]][1:],r,6,keep=1 if y==0 else 0)
    k.course(-2.12,2.12,-.20,.20,1.24,1.36,1.2,r=.04); k.course(-2.12,2.12,-.25,.25,1.36,1.51,1.0,r=.05)
    for x in(-2.0,2.0): k.lathe(x,0,[(.10,1.50),(.17,1.54),(.08,1.62),(.15,1.74),(.17,1.84),(.10,1.96),(.01,2.03)],9,keep=1)

def processional_stair(k):
    # eight worn treads and two cheek walls (the walking surface stays the old one)
    for i in range(8):
        z=(i+1)*.125; y=i*.45+.02
        x=-2.0
        while x<2.0-1e-3:
            b=min(2.0,x+(k.rng.uniform(.9,1.6) if k.lod==0 else 9)); b=2.0 if 2.0-b<.5 else b
            k.block((x+.003,y-.04,z-.14),(b-.003,y+.52 if i<7 else 4.0,z),r=.03,faces='xXyZ',cell=.42,amt=.010); x=b
    for s in(1,-1):
        for i in range(4):
            y0,y1=i*1.0,(i+1)*1.0; z=.28+i*.25
            x0,x1=X(s,2.02,2.36); k.block((x0,y0+.004,0),(x1,y1-.004,z+.12),r=.04,cell=.45,faces='xXyYZ'); k.block((x0-.04,y0,z+.12),(x1+.04,y1,z+.24),r=.05,cell=.5,keep=1)
        for y,z in((.18,.50),(3.8,1.28)): k.lathe(s*2.19,y,[(.17,z),(.17,z+.06),(.08,z+.14),(.17,z+.28),(.19,z+.38),(.13,z+.50),(.02,z+.56)],10,keep=1)

# ---- shared shapes for every other street building. Unit sized ones are scaled by the game to the old wall, arch or roof
UF=lambda u: math.sqrt(max(0,1-(1-.5*u)**2))/.8660254   # the game's own pointed curve, u = distance from the wall in half widths
def _ring(k,orders,n,cell):
    n=n if k.lod==0 else max(4,n*2//3) if k.lod==1 else max(3,n//2)
    def P(u,o):
        e=1e-3; d=np.array([-1,(UF(min(1,u+e))-UF(max(0,u-e)))/(min(1,u+e)-max(0,u-e))]); d/=np.linalg.norm(d); nrm=np.array([d[1],-d[0]]); return np.array([1-u,UF(u)])+nrm*o
    e=1e-3; top=np.array([-1,(UF(1)-UF(1-e))/e]); top/=np.linalg.norm(top)
    def Q(u,o,u0):   # the last stone of each half is cut on the middle line, or the arch gapes at its point
        u=min(1,max(0,u)); p=P(u,o)
        if u0 is not None: p=p+top*(P(1,o)[0]/-top[0])*max(0,(u-u0)/(1-u0))
        return p
    if k.lod<2:   # one solid core behind the joints
        o0,o1=.02,max(o[1] for o in orders)-.025; y0,y1=max(o[2] for o in orders)+.03,min(o[3] for o in orders)-.03; us=[(i/n)**1.6 for i in range(n+1)]
        for s in(1,-1):
            V=[]
            for i,u in enumerate(us):
                for o in(o0,o1):
                    for y in(y0,y1): p=Q(u,o,us[n-1] if i==n else None); V.append((s*p[0],y,p[1]))
            k.add(V,[q for i in range(n) for q in((4*i,4*i+1,4*i+5,4*i+4),(4*i+2,4*i+6,4*i+7,4*i+3),(4*i,4*i+4,4*i+6,4*i+2),(4*i+1,4*i+3,4*i+7,4*i+5))],.15,False,flip=s>0)
    for s in(1,-1):
        for i in range(n):
            u0,u1=(i/n)**1.6,((i+1)/n)**1.6
            for o0,o1,y0,y1 in orders:
                def warp(V):
                    out=np.zeros_like(V)
                    for j,v in enumerate(V): p=Q(v[0],v[2],u0 if i==n-1 else None); out[j]=(s*p[0],v[1],p[1])
                    return out
                k.block((u0+.0015,y0,o0),(u1-.0015,y1,o1),cell=cell,r=.010,amt=.003,jit=.001,rot=.001,faces='yYzZ',warp=warp,flip=s>0,chip=.2)
def arch_thin(k):  _ring(k,((0,.045,.12,.88),(.035,.085,0,1)),11,.10)
def arch_mid(k):   _ring(k,((0,.13,.14,.86),(.11,.24,.02,.98)),9,.09)
def arch_thick(k): _ring(k,((0,.20,.16,.84),(.17,.36,.03,.97),(.33,.42,-.03,1.03)),7,.10)
def arch_leg(k):
    """a moulded pier for any arch: x and y -.5 to .5, z 0 to 1"""
    k.block((-.66,-.66,0),(.66,.66,.045),r=.012,faces='xXyYZ',amt=.004,jit=0,rot=0); k.block((-.58,-.58,.045),(.58,.58,.075),r=.012,faces='xXyYZ',amt=.004,jit=0,rot=0,keep=1)
    pier(k,-.45,.45,-.45,.45,.075,.90,.105,amt=.006,jit=.004,rot=.001,r=.010)
    for a in(-1,1):
        for b in(-1,1): k.lathe(a*.42,b*.42,[(.11,.075),(.11,.085),(.075,.095),(.075,.14),(.075,.30),(.075,.49),(.09,.495),(.09,.515),(.075,.52),(.075,.70),(.075,.84),(.075,.86),(.12,.90)] if k.lod<2 else [(.08,.07),(.08,.9)],8,amt=0)
    k.block((-.56,-.56,.90),(.56,.56,.935),r=.010,faces='xXyYzZ',amt=.004,jit=0,rot=0); k.block((-.66,-.66,.935),(.66,.66,1.0),r=.012,faces='xXyYzZ',amt=.004,jit=0,rot=0)
def keel_roof(k):
    """one bay of slated roof over the game's pointed barrel vault: x -.5 to .5, y 0 to 1 (one bay, about 4 m), z 0 to 1"""
    rows=22 if k.lod==0 else 9 if k.lod==1 else 5; us=[(i/rows)**1.7 for i in range(rows+1)]; k.slot='slate'
    N=lambda u:(lambda a:a/np.linalg.norm(a))(np.array([UF(min(1,u+.01))-UF(max(0,u-.01)),.5*(min(1,u+.01)-max(0,u-.01))]))
    for s in(1,-1):
        for i in range(rows):
            y=0.; m=9 if k.lod==0 else 2 if k.lod==1 else 1
            while y<1-1e-4:
                b=min(1,y+(k.rng.uniform(.7,1.3)/m if k.lod==0 else 1/m)); b=1 if 1-b<.4/m else b
                o=(.012+abs(k.rng.normal(0,.004))) if k.lod==0 else .011; dr=k.rng.normal(0,.004) if k.lod==0 else 0
                p0,p1=np.array([.5*(1-us[i]),UF(us[i])]),np.array([.5*(1-us[i+1]),UF(us[i+1])]); d=(p1-p0)/np.linalg.norm(p1-p0); nn=N((us[i]+us[i+1])/2); q0=p0-d*(.012+dr)+nn*(o+.022); q1=p1+d*.004+nn*.022; q2=q0-nn*.011
                V=[(s*q0[0],y+.003,q0[1]),(s*q0[0],b-.003,q0[1]),(s*q1[0],y+.003,q1[1]),(s*q1[0],b-.003,q1[1]),(s*q2[0],y+.003,q2[1]),(s*q2[0],b-.003,q2[1])]
                if not(k.lod==0 and k.rng.random()<.012): k.add(V,[(0,1,3,2),(5,1,0,4)],None,False,flip=s<0)
                y=b
    if k.lod==0:   # the bed under them, seen where one is missing
        for s in(1,-1):
            V=[]
            for u in us: p=np.array([.5*(1-u),UF(u)])+N(u)*.004; V+=[(s*p[0],0,p[1]),(s*p[0],1,p[1])]
            k.add(V,[(2*i,2*i+1,2*i+3,2*i+2) for i in range(rows)],.3,False,flip=s<0)
    k.slot='stone'; m=14 if k.lod==0 else 6 if k.lod==1 else 3
    for s in(1,-1):     # one rib stands proud of the slates
        for i in range(m):
            u0,u1=(i/m)**1.7,((i+1)/m)**1.7; V=[]
            for u in(u0+.001,u1-.001):
                x,z=.5*(1-u),UF(u); n=N(u)
                for o in(-.03,.075):
                    for yy in(-.045,.045): V.append((s*(x+n[0]*o),yy,z+n[1]*o))
            k.add(V,[(2,3,7,6),(0,2,6,4),(1,5,7,3)],None,False,flip=s<0)
    m=5 if k.lod==0 else 1
    for i in range(m): k.block((-.022,i/m+.002,.985),(.022,(i+1)/m-.002,1.075),r=.006,faces='xXyYZ',amt=.002,jit=.001,rot=0,chip=.2)
    k.lathe(0,0,[(.03,1.06),(.034,1.09),(.012,1.11),(.012,1.17),(.026,1.21),(.018,1.25),(.0,1.29)],7,keep=1,amt=0)
    for s in(1,-1):
        k.block((min(s*.485,s*.555),0,-.05),(max(s*.485,s*.555),1,.012),r=.008,faces='xXyYzZ',amt=.003,jit=0,rot=0,cell=.12)
        for y in(np.arange(8)+.5)/8 if k.lod==0 else (): k.block((min(s*.485,s*.535),y-.022,-.10),(max(s*.485,s*.535),y+.022,-.045),r=.006,faces='xXyYz',amt=.001,jit=0,rot=0,chip=0,cell=.2)
def gable_rose(k):
    """open tracery that closes the end of a vault: x -.5 to .5, z 0 to 1, about .1 deep"""
    for y,r in((0,.022),(-.05,.012),(.05,.012)):
        for s in(1,-1): k.tube([(s*.5*(1-u)*.955,y,UF(u)*.955) for u in np.linspace(0,1,14)**1.5],r,6,keep=2 if y==0 else 0)
    for y,r in((0,.016),(-.045,.010),(.045,.010)): k.tube([(.205*math.cos(a),y,.50+.27*math.sin(a)) for a in np.linspace(0,2*math.pi,25)],r,6,cap=False,keep=1 if y==0 else 0)
    k.tube([(.055*math.cos(a),0,.50+.072*math.sin(a)) for a in np.linspace(0,2*math.pi,13)],.014,6,cap=False)
    for i in range(8):
        a=i*math.pi/4; k.tube([(.055*math.cos(a),0,.50+.072*math.sin(a)),(.205*math.cos(a),0,.50+.27*math.sin(a))],.010,5,keep=1)
        if k.lod==0: k.tube([(.205*math.cos(a+t)*.80,0,.50+.27*math.sin(a+t)*.80) if abs(t)<.2 else (.205*math.cos(a+t)*.93,0,.50+.27*math.sin(a+t)*.93) for t in np.linspace(.05,.735,7)],.007,5)
    for x in(-.33,-.165,0,.165,.33): k.tube([(x,0,0),(x,0,min(.22 if abs(x)<.2 else .30,UF(1-abs(x)*2)*.9))],.011,6,keep=1)
    k.block((-.5,-.05,-.03),(.5,.05,.025),r=.008,cell=.12,amt=.002,jit=0,rot=0,faces='xXyYzZ')
def hall_window(k):
    """the dressed frame of the game's own wall opening: 1.8 wide, sill 1.15, springing 2.95, rise 1, wall 0 to .8 deep"""
    for s in(1,-1):
        for i,(z0,z1) in enumerate(zip(np.linspace(1.10,2.95,6)[:-1],np.linspace(1.10,2.95,6)[1:])):
            w=.34 if i%2 else .22; x0,x1=X(s,.86,.90+w)
            for y0,y1 in((-.09,.16),(.64,.89)): k.block((x0,y0,z0+.003),(x1,y1,z1-.003),cell=.2,r=.02,faces='xXyYzZ')
        k.shaft(s*.80,.10,1.17,2.95,.055,7); k.shaft(s*.80,.70,1.17,2.95,.055,7,ring=False)
    def at(o,y,u): 
        x=.9*(1-u);z=2.95+1.0*UF(u); n=np.array([1.0*(UF(min(1,u+.01))-UF(max(0,u-.01))),.9*(min(1,u+.01)-max(0,u-.01))]);n/=np.linalg.norm(n); return x+n[0]*o,y,z+n[1]*o
    def close(o,y,u):   # the last stone of each half is cut on the middle line
        p=at(o,y,u)
        if u<.99: return p
        q=at(o,y,.97); run=(p[2]-q[2])/(p[0]-q[0]) if abs(p[0]-q[0])>1e-6 else 0; return .002,p[1],p[2]+(.002-p[0])*run
    for y0,y1 in((-.12,.14),(.66,.92)):
        n=6 if k.lod==0 else 3
        for s in(1,-1):
            for i in range(n):
                u0,u1=(i/n)**1.5,((i+1)/n)**1.5; V=[]
                for u in(u0+.002,u1-.002):
                    for o in(-.03,.26):
                        for y in(y0,y1): p=close(o,y,u);V.append((s*p[0],p[1],p[2]))
                k.add(V,[(2,3,7,6),(0,2,6,4),(1,5,7,3),(0,4,5,1)],None,False,flip=s<0)
    for y in(.05,.75): k.tube([at(-.02,y,u)[:1]+at(-.02,y,u)[1:] for u in np.linspace(0,1,9)**1.5]+[(-q[0],q[1],q[2]) for q in [at(-.02,y,u) for u in np.linspace(0,1,9)**1.5][::-1]][1:],.045,6,keep=1)
    # mullion, two small lights and a ring
    k.block((-.055,.32,1.17),(.055,.48,2.95),r=.02,cell=.5,faces='xXyY')
    for c in(-.43,.43):
        R=.62;h=.38;cx=h-R;p=[(c+cx+R*math.cos(t),.40,2.88+R*math.sin(t)) for t in np.linspace(0,math.acos(-cx/R),7)];k.tube(p+[(2*c-q[0],q[1],q[2]) for q in p[::-1]][1:],.045,6,keep=1)
    k.tube([(.20*math.cos(a),.40,3.58+.20*math.sin(a)) for a in np.linspace(0,2*math.pi,13)],.04,6,cap=False,keep=1)
    k.course(-1.15,1.15,-.20,1.0,1.02,1.16,.8,r=.03,cell=.25)
    for x in(-.85,.85): k.block((x-.09,-.16,.80),(x+.09,0,1.02),r=.03,cell=.2,faces='xXyzZ',keep=1)
    # leaded glass
    k.slot='glow'; V=[(-.9,.41,1.15),(.9,.41,1.15)]+[(.9*(1-u),.41,2.95+UF(u)) for u in np.linspace(0,1,8)]+[(-.9*(1-u),.41,2.95+UF(u)) for u in np.linspace(1,0,8)[1:]]
    F=[(0,i,i+1) for i in range(1,len(V)-1)]; k.add(V,F,.5,False); k.add(np.array(V)+[0,-.02,0],F,.5,False,flip=False) if False else k.add(np.array(V)-[0,.02,0],F,.5,False)
    k.add(np.array(V)+[0,.02,0],F,.5,False,flip=True); k.slot='stone'
def cornice(k):
    """2 m of wall head: corbels, a roll and a weathered top. Wall face at y = 0, stands out to -.34, z 0 to .62"""
    k.course(-1,1,-.16,.02,0,.12,.9,r=.025,cell=.25,faces='yzZ')
    for i in range(4):
        x=-.75+i*.5; k.block((x-.09,-.27,.12),(x+.09,.02,.33),r=.03,cell=.2,faces='xXyz',keep=1)
        if k.lod==0: k.tube([(x-.085,-.24,.17),(x+.085,-.24,.17)],.055,6)
    k.course(-1,1,-.32,.02,.33,.47,1.0,r=.03,cell=.25,faces='yzZ'); k.course(-1,1,-.26,.10,.47,.62,.8,r=.05,cell=.25,faces='yzZ')
def plinth(k):
    """2 m of wall foot: two courses of big worn stones, wall face at y = 0"""
    k.course(-1,1,-.17,.02,-.05,.34,.8,r=.045,cell=.22,faces='yZ',amt=.02,chip=1); k.course(-1,1,-.09,.02,.34,.60,.7,r=.04,cell=.22,faces='yZ',amt=.015,chip=.8)
def quoin(k):
    """a corner of long and short stones, 3 m high, corner at 0,0 with the walls running +x and +y"""
    z=0;i=0
    while z<3-1e-3:
        h=.38; a,b=(.62,.36) if i%2 else (.36,.62); k.block((-.05,-.05,z+.004),(a,b,z+h-.004),r=.03,cell=.2,faces='xyzZXY',amt=.012); z+=.375; i+=1
        if i>=8: break
def hall_pier(k):
    """a stepped wall buttress in the place of a plain square pier: x -.6 to .6, y -.8 to .8, z 0 to 1 of the pier"""
    k.block((-.70,-.90,0),(.70,.90,.07),r=.02,faces='xXyYZ',amt=.006,jit=0,rot=0,cell=.3); k.block((-.64,-.84,.07),(.64,.84,.11),r=.02,faces='xXyYZ',amt=.006,jit=0,rot=0,cell=.3,keep=1)
    pier(k,-.58,.58,-.78,.78,.11,.62,.11,cell=.3,amt=.010,r=.02); k.block((-.66,-.86,.62),(.66,.86,.66),r=.015,faces='xXyYzZ',cell=.3,jit=0,rot=0)
    pier(k,-.50,.50,-.68,.68,.66,.90,.10,cell=.3,amt=.010,r=.02); k.block((-.60,-.80,.90),(.60,.80,.94),r=.012,faces='xXyYzZ',cell=.3,jit=0,rot=0); k.block((-.68,-.88,.94),(.68,.88,1.0),r=.012,faces='xXyYzZ',cell=.3,jit=0,rot=0)
def rail_post(k):
    """1.4 m of iron railing: posts at the ends, scrolls between, z 0 to 1.05"""
    k.slot='iron'; k.tube([(-.7,0,1.05),(.7,0,1.05)],.045,7); k.tube([(-.7,0,.14),(.7,0,.14)],.028,6)
    for x in(-.7,.7): k.tube([(x,0,0),(x,0,1.05)],.045,7); k.lathe(x,0,[(.045,1.05),(.075,1.09),(.04,1.13),(.07,1.18),(.0,1.28)],8,keep=1,amt=0); k.lathe(x,0,[(.09,0),(.09,.05),(.05,.09)],8,keep=1,amt=0)
    for x in np.linspace(-.7,.7,7)[1:-1]: k.tube([(x,0,.14),(x,0,1.05)],.016,5,keep=1)
    if k.lod==0:
        for c in(-.35,.35):
            for s in(1,-1): k.tube([(c+s*(.03+.10*t)*math.cos(t*7.5),0,.60+.13*t+(.03+.09*t)*math.sin(t*7.5)*.9) for t in np.linspace(0,1,14)],.013,4)
def kerb(k):
    """2 m of kerb stones, top at z = 0, .26 wide, .34 deep"""
    k.course(-1,1,-.13,.13,-.34,0,.75,r=.035,cell=.2,faces='yYZ',amt=.012,chip=1.2)

def gate_roof(k):
    """the same slates over one gate arch: as deep as the arch, resting on gate_wall instead of posts"""
    slate_roof(k,2.45,False)
def open_roof(k):
    """the full roof for arcades whose arches carry it: no hanging posts"""
    slate_roof(k,4.2,False)
def gate_wall(k):
    """masonry that turns an open portal bay into a gatehouse: it fills the corners between the round arch and the roof (portal units)"""
    cx,cz,R,X1,ze,za,T=-1.12,6.87,6.42,5.28,12.1,16.7,.66; low=lambda x: cz+math.sqrt(max(0,R*R-(x-cx)**2)); top=lambda x: ze+(X1-x)/X1*(za-ze)
    n=16 if k.lod==0 else 8 if k.lod==1 else 4; xs=X1*np.linspace(0,1,n+1)**.8
    for y in(-T,T):
        for s in(1,-1):
            V=[]; F=[]
            for x in xs: V+=[(s*x,y,low(x)-.12),(s*x,y,top(x))]
            for i in range(n): F.append((2*i,2*i+2,2*i+3,2*i+1))
            k.add(V,F,.5,False,flip=(s<0)!=(y>0))
    for s in(1,-1):
        k.add([(s*X1,-T,ze),(s*X1,T,ze),(0,T,za),(0,-T,za)],[(0,1,2,3)],.5,False,flip=s<0)   # the coping between both faces
        k.add([(s*X1,-T,6.8),(s*X1,T,6.8),(s*X1,T,ze),(s*X1,-T,ze)],[(0,1,2,3)],.5,False,flip=s<0)
        if k.lod<2:
            for i in range(7): w=.62 if i%2 else .40; z=6.86+i*.75; k.block((min(s*(X1-w),s*(X1+.07)),-T-.07,z),(max(s*(X1-w),s*(X1+.07)),T+.07,z+.74),faces='xXyYZz',r=.04,cell=.5,keep=1)
    for y in(-T,T):
        o=.10 if y>0 else -.10
        for s in(1,-1): k.tube([(s*(X1+.12),y+o,ze+.0),(s*.02,y+o,za+.12)],.13,6 if k.lod==0 else 4,smooth=k.lod<2)
        k.tube([(-X1-.1,y+o*.6,ze-.05),(X1+.1,y+o*.6,ze-.05)],.10,6 if k.lod==0 else 4,keep=1)
        k.tube([(.74*math.cos(a),y+o*.7,14.55+.74*math.sin(a)) for a in np.linspace(0,2*math.pi,19 if k.lod==0 else 11)],.10,6,cap=False,keep=1)
        if k.lod==0:
            for i in range(6): a=i*math.pi/3; k.tube([(.10*math.cos(a),y+o*.5,14.55+.10*math.sin(a)),(.70*math.cos(a),y+o*.5,14.55+.70*math.sin(a))],.045,5)
        m=12; k.slot='glow'; k.add([(0,y+o*.25,14.55)]+[(.72*math.cos(i*2*math.pi/m),y+o*.25,14.55+.72*math.sin(i*2*math.pi/m)) for i in range(m)],[(0,i+1,(i+1)%m+1) for i in range(m)],None,False,flip=y>0); k.slot='stone'
def spire_base(k):
    """the ground storey of a great open tower: the arches are open down to the street, one can walk and drive through"""
    spire_bay(k,True)
def spire_bay(k,ground=False):
    """one storey of a great open tower on four legs: x and y -.5 to .5, z 0 to 1 (a storey about as high as it is wide)"""
    c,h,zs,rise,zt=.345,.088,.50,.33,.885; w=c-h; n=17 if k.lod==0 else 9 if k.lod==1 else 5; q=dict(amt=.0015,jit=0,rot=0)
    U=np.linspace(0,1,(n+1)//2+1)**1.6; pts=[(1-u,zs+rise*UF(u)) for u in U]; pts=pts+[(-x,z) for x,z in pts[::-1][1:]]
    for a in(-1,1):
        for b in(-1,1):
            X0,Y0=a*c,b*c
            k.block((X0-h-.034,Y0-h-.034,0),(X0+h+.034,Y0+h+.034,.034),r=.006,faces='xXyYZ',cell=.09,**q); k.block((X0-h-.016,Y0-h-.016,.034),(X0+h+.016,Y0+h+.016,.058),r=.005,faces='xXyYZ',cell=.09,keep=1,**q)
            pier(k,X0-h,X0+h,Y0-h,Y0+h,.058,zt,.046,r=.0045,amt=.0018,jit=.0012,rot=.0005,cell=.075)
            # a core close behind the courses, or the sky shines through the joints of a great tower
            k.block((X0-h+.004,Y0-h+.004,.05),(X0+h-.004,Y0+h-.004,zt),r=0,faces='xXyY',cell=.5,chip=0,amt=0,jit=0,rot=0)
            for e in(-1,1):
                for f in(-1,1): k.lathe(X0+e*h,Y0+f*h,[(.030,.058),(.030,.070),(.018,.082),(.018,.27),(.025,.276),(.025,.292),(.018,.30),(.018,zs-.035),(.031,zs-.004),(.031,zs+.004),(.018,zs+.010),(.018,zt)] if k.lod<2 else [(.020,.058),(.020,zt)],8 if k.lod==0 else 5,amt=0)
                k.lathe(X0+e*(h+.004),Y0,[(.012,.07),(.012,zs-.02),(.018,zs)],6,amt=0,keep=0); k.lathe(X0,Y0+e*(h+.004),[(.012,.07),(.012,zs-.02),(.018,zs)],6,amt=0,keep=0)
            k.block((X0-h-.030,Y0-h-.030,zs-.004),(X0+h+.030,Y0+h+.030,zs+.012),r=.004,faces='xXyYzZ',cell=.09,keep=1,**q)
    for d in(-1,1):
        for ax in(0,1):
            P=(lambda x,y,z:(x,y,z)) if ax==0 else (lambda x,y,z:(y,x,z))
            for y,r,ww,kp in((d*(c+.060),.016,w-.002,2),(d*(c-.060),.016,w-.002,1),(d*c,.024,w-.026,1),(d*(c+.030),.010,w-.040,0)): k.tube([P(x*ww,y,z-(w-ww)*.9) for x,z in pts],r,6 if k.lod==0 else 4,keep=kp,smooth=k.lod<2)
            for y,out in((d*(c+.050),True),(d*(c-.050),False)):
                V=[]
                for x,z in pts[::-1]: V+=[P(x*w,y,z-.004),P(x*w,y,zt+.01)]
                m=len(pts); want=(d>0)==out; k.add(V,[(2*i,2*i+2,2*i+3,2*i+1) for i in range(m-1)],.5,False,flip=want if ax==0 else not want)
            Z=zs+rise*.40; k.tube([P(.088*math.cos(t),d*c,Z+.082*math.sin(t)) for t in np.linspace(0,2*math.pi,17 if k.lod==0 else 9)],.012,5,cap=False,keep=1)
            if k.lod==0:
                for i in range(4): t=i*math.pi/2+math.pi/4; k.tube([P(.09*math.cos(t),d*c,Z+.084*math.sin(t)),P(.20*math.cos(t),d*c,Z+(.13 if t<math.pi else .10)*math.sin(t))],.007,4)
            lo,hi=min(d*(c-.078),d*(c+.078)),max(d*(c-.078),d*(c+.078))
            def B(x0,x1,y0,y1,z0,z1,**kw): k.block(*(((x0,y0,z0),(x1,y1,z1)) if ax==0 else ((y0,x0,z0),(y1,x1,z1))),**kw)
            B(-.455,.455,lo,hi,zt,zt+.028,r=.004,faces='xXyYzZ',cell=.11,**q); B(-.437,.437,lo+.012,hi-.012,zt+.028,zt+.088,r=.004,faces='xXyY',cell=.10,**q); B(-.475,.475,lo-.022,hi+.022,zt+.088,1.0,r=.005,faces='xXyYzZ',cell=.11,**q)
            if k.lod==0:
                for i in range(11): x=-.40+i*.08; B(x-.014,x+.014,lo-.010,hi+.010,zt+.050,zt+.088,r=.003,faces='xXyYz',cell=.2,chip=0,**q)
            # twin lights on a slim mullion under a pierced web, and a balustrade: a belfry storey, not a frame
            hw=w*.5-.006; zl=zs-.105; top=.150; L=[(x*hw,zl+(z-zs)/rise*top) for x,z in pts[::-1]]; lx=[a for a,_ in L]; lz=[b for _,b in L]; ax_=[x*w for x,_ in pts[::-1]]; az_=[z for _,z in pts[::-1]]
            for s in(-1,1): k.tube([P(s*w*.5+x,d*c,z) for x,z in L],.014,6 if k.lod==0 else 4,smooth=k.lod<2)
            mx,my=(0,d*c) if ax==0 else (d*c,0); foot=[(.034,0),(.034,.020),(.027,.024),(.027,.036),(.0165,.050),(.0135,.060)] if ground else [(.024,.058),(.024,.074),(.0135,.088)]; k.lathe(mx,my,foot+[(.0135,zl-.022),(.023,zl-.002),(.023,zl+.008),(.0135,zl+.018),(.0135,zl+.045)] if k.lod<2 else [(.015,0 if ground else .058),(.015,zl+.03)],8 if k.lod==0 else 4,amt=0)
            def low(x):
                u=abs(x)-w*.5; z=float(np.interp(u,lx,lz)) if abs(u)<hw else zl
                if abs(x)<.080: z=max(z,Z+.076*math.sqrt(1-(x/.080)**2))
                return z
            xs=np.linspace(-w+.003,w-.003,33 if k.lod==0 else 17 if k.lod==1 else 11)
            for y,out in((d*(c+.011),True),(d*(c-.011),False)):
                V=[]
                for x in xs: h1=float(np.interp(x,ax_,az_)); V+=[P(x,y,min(low(x),h1)),P(x,y,h1)]
                m=len(xs); want=(d>0)==out; k.add(V,[(2*i,2*i+2,2*i+3,2*i+1) for i in range(m-1)],.5,False,flip=want if ax==0 else not want)
            if ground: continue
            ya,yb=min(d*(c-.017),d*(c+.017)),max(d*(c-.017),d*(c+.017)); B(-w,w,ya,yb,.142,.160,r=.004,faces='yYzZ',cell=.13,**q); B(-w,w,ya+.004,yb-.004,.058,.070,r=.003,faces='yYZ',cell=.13,**q)
            if k.lod<2:
                for i in range(10):
                    x=-w+.026+i*(2*w-.052)/9
                    if abs(x)>.02: B(x-.0075,x+.0075,ya+.008,yb-.008,.068,.144,r=0,faces='xXyY',cell=.2,chip=0,**q)
    # vault ribs spring from the four legs to a ring under the next floor
    for a in(-1,1):
        for b in(-1,1): k.tube([(a*(w*(1-t)**1.0+.062*t),b*(w*(1-t)+.062*t),.60+.272*math.sin(t*math.pi/2)) for t in np.linspace(0,1,9 if k.lod==0 else 5)],.017,6 if k.lod==0 else 4)
    k.tube([(.085*math.cos(t),.085*math.sin(t),.872) for t in np.linspace(0,2*math.pi,13 if k.lod==0 else 7)],.020,6 if k.lod==0 else 4,cap=False)
def spire_top(k):
    """the crown of the great tower: the landing slab (top at z 0), a parapet, four corner pinnacles and flying ribs that carry a lantern"""
    q=dict(amt=.0015,jit=0,rot=0); k.block((-.5,-.5,-.036),(.5,.5,0),r=.004,cell=.12,faces='xXyYzZ',**q); k.block((-.475,-.475,-.066),(.475,.475,-.036),r=.004,cell=.14,faces='xXyYz',**q)
    for d in(-1,1):
        for ax in(0,1):
            def B(x0,x1,y0,y1,z0,z1,**kw): k.block(*(((x0,y0,z0),(x1,y1,z1)) if ax==0 else ((y0,x0,z0),(y1,x1,z1))),**kw)
            lo,hi=min(d*.470,d*.496),max(d*.470,d*.496); B(-.42,.42,lo,hi,0,.020,r=.003,faces='yYZ',cell=.12,**q); B(-.42,.42,lo-.003,hi+.003,.056,.070,r=.003,faces='yYzZ',cell=.12,**q)
            for i in range(15 if k.lod==0 else 7 if k.lod==1 else 0): x=(i+.5)/(15 if k.lod==0 else 7)*.84-.42; B(x-.014,x+.014,lo+.004,hi-.004,.018,.058,r=.003,faces='xXyY',cell=.2,chip=0,**q)
            if k.lod==2: B(-.42,.42,lo+.006,hi-.006,.02,.056,r=0,faces='yY',cell=1,**q)
    first=len(k.V)
    for a in(-1,1):
        for b in(-1,1):
            X0,Y0=a*.450,b*.450; k.block((X0-.048,Y0-.048,0),(X0+.048,Y0+.048,.165),r=.004,cell=.08,faces='xXyYZ',**q); k.block((X0-.056,Y0-.056,.165),(X0+.056,Y0+.056,.182),r=.004,cell=.1,faces='xXyYzZ',**q)
            k.lathe(X0,Y0,[(.060,.182),(.045,.230),(.024,.345),(.008,.440)],4,smooth=False,rot=math.pi/4,amt=0); k.lathe(X0,Y0,[(.006,.43),(.018,.448),(.005,.462),(.0,.485)],6,amt=0,keep=1)
            for e in((1,0),(-1,0),(0,1),(0,-1)) if k.lod==0 else ():
                for i in range(4): z=.215+i*.055; r=.052-(z-.182)*.20; k.leaf((X0+e[0]*r,Y0+e[1]*r,z),(e[0],e[1],.4),.030,.022)
            path=[(a*(.435*(1-t)**1.25+.060),b*(.435*(1-t)**1.25+.060),.115+.50*math.sin(t*math.pi/2)) for t in np.linspace(0,1,13 if k.lod==0 else 7 if k.lod==1 else 4)]
            k.tube(path,.021,8 if k.lod==0 else 5 if k.lod==1 else 4); k.tube([(x*.985,y*.985,z-.030) for x,y,z in path],.012,6,keep=1)
            if k.lod==0:
                for x,y,z in path[2:-1:2]: k.crocket((x,y,z+.018),(0,0,1),(-a*.7,-b*.7,0),.028)
    k.lathe(0,0,[(.10,.585),(.118,.600),(.118,.622),(.098,.632)],8,smooth=False,amt=0)
    for i in range(8): t=(i+.5)*math.pi/4; k.lathe(.086*math.cos(t),.086*math.sin(t),[(.011,.63),(.011,.775)],6 if k.lod==0 else 4,amt=0,keep=2)
    k.lathe(0,0,[(.098,.770),(.120,.784),(.120,.800),(.090,.812),(.070,.850),(.052,.935),(.034,1.05),(.018,1.18),(.012,1.26)],8,smooth=False,amt=0)
    k.slot='crystal'; k.lathe(0,0,[(.0,.625),(.040,.650),(.046,.720),(.0,.785)],6,smooth=False,amt=0,keep=2); k.lathe(0,0,[(.0,1.245),(.026,1.275),(.021,1.310),(.0,1.375)],6,smooth=False,amt=0,keep=2); k.slot='stone'
    k.stretch(first,.078,1.55)
def merlon(k):
    """one battlement stone with a sloped cap: x and y -.5 to .5, z 0 to 1"""
    k.block((-.5,-.5,-.02),(.5,.5,.40),r=.035,faces='xXyYZ',cell=.3,amt=.012,chip=1); k.block((-.49,-.49,.405),(.49,.49,.76),r=.035,faces='xXyYZ',cell=.3,amt=.012,chip=1)
    k.block((-.58,-.58,.76),(.58,.58,.86),r=.03,faces='xXyYzZ',cell=.35,amt=.008); k.lathe(0,0,[(.78,.86),(.12,1.04),(.0,1.05)],4,smooth=False,rot=math.pi/4,amt=.004)

PARTS=dict(portal_bay=(portal_bay,11,1.6),slate_roof=(slate_roof,12,1.6),tracery_wall=(tracery_wall,13,.9),reliquary_door=(reliquary_door,14,1.2),forge_bay=(forge_bay,15,1.5),ribbed_vault=(ribbed_vault,16,1.4),
    cluster_column=(cluster_column,17,.7),flying_buttress=(flying_buttress,18,1.1),broken_apse=(broken_apse,19,1.4),gallery_rail=(gallery_rail,20,.5),processional_stair=(processional_stair,21,.7),
    arch_thin=(arch_thin,22,.2),arch_mid=(arch_mid,25,.25),arch_thick=(arch_thick,26,.3),arch_leg=(arch_leg,23,.25),keel_roof=(keel_roof,24,.14),gable_rose=(gable_rose,27,.12),hall_window=(hall_window,28,.6),cornice=(cornice,29,.4),plinth=(plinth,30,.4),quoin=(quoin,31,.5),hall_pier=(hall_pier,32,.4),rail_post=(rail_post,33,.4),kerb=(kerb,34,.3),
    open_roof=(open_roof,40,1.2),gate_roof=(gate_roof,35,1.2),gate_wall=(gate_wall,36,1.0),spire_bay=(spire_bay,37,.12),spire_base=(spire_base,37,.12),spire_top=(spire_top,38,.12),merlon=(merlon,39,.4))
if __name__=='__main__':
    a=sys.argv[sys.argv.index('--')+1:]
    for p in a[2:]:
        fn,seed,ao=PARTS[p]; make(p,fn,a[0],seed,ao=ao,ground=p in('portal_bay','reliquary_door','forge_bay','cluster_column','flying_buttress','broken_apse','processional_stair','arch_leg','hall_pier','plinth'),preview=None if a[1]=='-' else a[1])
