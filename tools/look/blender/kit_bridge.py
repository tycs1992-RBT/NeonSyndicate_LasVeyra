"""Stone bridges and quays for the canal, laid stone by stone in the manner of the reference picture.
usage: blender -b --factory-startup -P kit_bridge.py -- <out folder> <preview folder or -> <part> [part ...]"""
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import numpy as np, math
from kitlib import make
# One wide arch from quay to quay (32 m), so nothing stands in the water where the old bridge had nothing.
HALF=16.; CROWN=-.93; SPRING=-4.30; RISE=CROWN-SPRING; R=(HALF**2+RISE**2)/(2*RISE); CZ=CROWN-R; A0=math.acos(HALF/R); TOP=math.pi/2
RO=R+.74; RD=RO+.15
def over(x,r=RD): return CZ+np.sqrt(np.maximum(r*r-np.asarray(x,float)**2,0))
def clear(V):
    V=V.copy(); V[:,2]=np.maximum(V[:,2],over(V[:,0])-.03); return V
def frame(k,cx,cz,hx,hz,w,y0,y1,**kw):
    for a,b,c,d in((cx-hx,cx+hx,cz+hz-w,cz+hz),(cx-hx,cx+hx,cz-hz,cz-hz+w),(cx-hx,cx-hx+w,cz-hz+w,cz+hz-w),(cx+hx-w,cx+hx,cz-hz+w,cz+hz-w)):
        k.block((a,y0,c),(b,y1,d),faces='xXyYzZ',r=.022,cell=.24,amt=.008,chip=.5,**kw)

def bridge_face(k):
    """one side of a bridge: x along the bridge, wall face at y = 0 looking to -y, deck level at z = 0"""
    k.ring(0,CZ,R,RO,-.18,.60,30,a0=A0,a1=TOP,faces='yzZ',cell=.34,r=.04,amt=.016,chip=.9,gap=.00018)
    k.ring(0,CZ,RO-.02,RD,-.32,.08,24,a0=A0,a1=TOP,faces='yzZ',cell=.4,r=.03,keep=1,gap=.00018)
    zs=np.linspace(-5.2,-.05,12 if k.lod==0 else 6 if k.lod==1 else 3); far=HALF+.25
    for z0,z1 in zip(zs,zs[1:]):
        x=-far-(k.rng.uniform(0,.8) if k.lod==0 else 0)
        while x<far-1e-3:
            b=min(x+k.rng.uniform(.75,1.6)*(1 if k.lod==0 else 2.4),far); a=max(x,-far); x=b
            if b-a<.12 or z1<=over(max(abs(a),abs(b)))+.02: continue
            d=k.rng.uniform(-.02,.02) if k.lod==0 else 0
            k.block((a+.003,d,z0+.003),(b-.003,.5,z1-.003),faces='xXyzZ',r=.03,cell=.34,amt=.014,chip=.7,warp=clear)
    for s in(1,-1):
        for cx,cz,h in((13.72,-1.17,.82),(11.62,-.85,.53),(10.14,-.61,.33)):
            frame(k,s*cx,cz,h,h,h*.25,-.19,.08,keep=1)
            if k.lod==0:
                frame(k,s*cx,cz,h*.60,h*.60,h*.15,-.13,.08); k.block((s*cx-h*.28,-.16,cz-h*.28),(s*cx+h*.28,.08,cz+h*.28),faces='xXyzZ',r=.03,cell=.24)
        for z0,z1,p in((-5.5,-4.15,.66),(-4.15,-3.85,.56),(-3.85,-2.65,.42),(-2.65,-1.45,.42),(-1.45,-.44,.42),(-.44,-.22,.52),(-.22,-.05,.62)):
            a,b=sorted((s*15.05,s*16.45)); k.block((a,-p,z0+.004),(b,.3,z1-.004),faces='xXyzZ',r=.05,cell=.36,amt=.018,chip=1.1)
    k.block((-.36,-.46,CROWN-.07),(.36,.5,.0),faces='xXyzZ',r=.05,cell=.3,chip=1)
    L=21.05
    k.course(-L,L,-.26,.45,-.06,.10,1.5,faces='yYzZ',r=.035,cell=.35); k.course(-L,L,-.44,.45,.10,.26,1.4,faces='yYzZ',r=.045,cell=.35,chip=1.1); k.course(-L,L,-.32,.45,.26,.36,1.5,faces='yYzZ',r=.03,cell=.4)
    ps=[-21,-18.5,-16,-12.8,-9.6,-6.4,-3.2,0,3.2,6.4,9.6,12.8,16,18.5,21]
    for p in ps:
        big=abs(abs(p)-16)<.01; w,t,y0,y1=(.46,1.56,-.38,.52) if big else(.29,1.26,-.24,.42)
        k.block((p-w,y0,.34),(p+w,y1,t),faces='xXyYZ',r=.04,cell=.3,chip=1); k.block((p-w-.09,y0-.09,t),(p+w+.09,y1+.09,t+.15),faces='xXyYzZ',r=.045,cell=.3,chip=1.3)
        frame(k,p,(.40+t)/2,w*.70,(t-.40)*.40,.07,y0-.035,y0+.04,keep=0)
        if big: k.lathe(p,.07,[(.36,t+.14),(.40,t+.24),(.20,t+.32),(.15,t+.42),(.27,t+.52),(.33,t+.68),(.29,t+.84),(.16,t+.98),(.05,t+1.08),(.0,t+1.14)],14,keep=2)
    for a,b in zip(ps,ps[1:]):
        a+=.34;b-=.34
        if abs(abs(a-.34)-16)<.01 : a+=.12
        if abs(abs(b+.34)-16)<.01 : b-=.12
        n=max(1,int(round((b-a)/1.0))) if k.lod<2 else 1; w=(b-a)/n
        k.course(a,b,-.12,.32,.36,.48,.9,faces='yYzZ',r=.025,cell=.35)
        for i in range(n):
            p,q=a+i*w,a+(i+1)*w; k.block((p+.003,.0,.47),(q-.003,.22,1.05),faces='yY',r=.02,cell=.35,amt=.012)
            if k.lod==0:
                for y0,y1 in((-.10,.03),(.19,.31)): frame(k,(p+q)/2,.765,w/2-.07,.265,.085,y0,y1)
                k.block(((p+q)/2-w*.20,-.06,.67),((p+q)/2+w*.20,.03,.86),faces='xXyzZ',r=.02,cell=.24)
        k.course(a,b,-.17,.37,1.05,1.22,1.2,faces='yYzZ',r=.045,cell=.35,chip=1.3)

def bridge_vault(k):
    """3 m of the barrel under a bridge, y 0 to 3"""
    m=3 if k.lod==0 else 1
    for i in range(m): k.ring(0,CZ,R+.012,R+.30,3*i/m+.003,3*(i+1)/m-.003,26,a0=A0,a1=TOP,faces='z',cell=.5,r=.025,amt=.016,chip=.6,gap=.00018)

def quay_wall(k):
    """6 m of quay: big worn courses that lean back as they rise, wall face at y = 0, z -5.5 to -.62"""
    zs=[-5.5,-4.72,-4.02,-3.40,-2.82,-2.26,-1.72,-1.18,-.62] if k.lod<2 else [-5.5,-2.82,-.62]
    for i,(z0,z1) in enumerate(zip(zs,zs[1:])):
        p=.30-.030*i if k.lod<2 else .22-.12*i; x=-3-(k.rng.uniform(0,.8) if k.lod==0 else 0)
        while x<3-1e-3:
            b=min(x+k.rng.uniform(.8,1.7),3) if k.lod==0 else min(x+3,3); a=max(x,-3); x=b
            if b-a<.12: continue
            d=k.rng.uniform(-.035,.035) if k.lod==0 else 0
            k.block((a+.004,-p-d,z0+.004),(b-.004,.03,z1-.004),faces='xXyZ' if k.lod==0 else 'yZ',r=.055,cell=.32,amt=.026,chip=1.2)

PARTS=dict(bridge_face=(bridge_face,51,.9),bridge_vault=(bridge_vault,52,.3),quay_wall=(quay_wall,53,.5))
if __name__=='__main__':
    a=sys.argv[sys.argv.index('--')+1:]
    for p in a[2:]:
        fn,seed,ao=PARTS[p]; make(p,fn,a[0],seed,ao=ao,ground=False,preview=None if a[1]=='-' else a[1])
