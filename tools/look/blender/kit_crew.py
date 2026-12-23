"""Blender: armour for the four crews (picture 39): a helmet, a breastplate and a shoulder piece each, on the pivots and in the sizes of
kit_metal's plates, so the game wears them and breaks them off exactly as before.
blender --background --python kit_crew.py -- <out folder> <picture folder or -> <part>..."""
import sys,os,math
import numpy as np
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from kitlib import *
from kit_metal import turn,both,panel,lerp
rad=math.radians;import kitlib;kitlib._COL['canvas']=(.36,.39,.36)
def unit(v): v=np.array(v,float);return v/max(np.linalg.norm(v),1e-9)
def call(f): return f if callable(f) else (lambda *a:f)
def out(P,a,t): return unit(P(a,t,.05)-P(a,t))
def spike(k,p,d,r,l,slot='steel',seg=4): d=unit(d);turn(k,np.array(p)-d*r*.5,d,[(r,0),(r*.60,l*.45),(.0,l)],seg,slot,keep=1,smooth=False)
def bolt(k,P,a,t,r=.0050,g=.003,slot='brass'): turn(k,P(a,t,g),out(P,a,t),[(r,0),(r*.9,r*.6),(.0,r)],7,slot,keep=0)
def plate(k,c,P,a0,a1,t0,t1,nu,nv,slot='steel',g=.003,off=.003,edge=None):
    """a plate lying on the surface P from a0 to a1 degrees; its lower and upper edge and its lift may change with the angle"""
    t0,t1,g=call(t0),call(t1),call(g)
    def f(a,b): q=lerp(a0,a1,a);s=(q+180)%360-180;t=lerp(t0(s),t1(s),b);return P(s,t,g(s,t))
    panel(k,c,0,0,nu,nv,f,slot,off,edge)
def curve(P,n=15):
    """the same few points as one smooth line (or smooth run of widths)"""
    P=np.array(P,float);Q=np.concatenate([[2*P[0]-P[1]],P,[2*P[-1]-P[-2]]]);R=[]
    for t in np.linspace(0,len(P)-1-1e-6,n): i=int(t);u=t-i;a,b,c,d=Q[i:i+4];R.append(.5*(2*b+(c-a)*u+(2*a-5*b+4*c-d)*u*u+(3*b-a-3*c+d)*u**3))
    return np.array(R)
torn=lambda a,w,h:h*abs((a/w)%2-1)
# ---------------------------------------------------------------- the three surfaces everything lies on
HC=np.array([0,-.004,-.004]);CC=np.array([0,-.115,0]);PC=np.array([-.012,0,-.03])
def skull(peak=0.,fat=0.):
    R=np.array([.122,.146,.138])+fat
    def P(az,t,g=0.):
        a=rad(az);far=abs(az)>112
        if t>=0: e=t*math.pi/2;h=math.cos(e)**.92;z=R[2]*math.sin(e)*(1+peak*t**4)
        else: h=1-.05*t*t+(.24*t*t*min(1,(abs(az)-112)/35) if far else 0);z=.142*t
        return HC+np.array([(R[0]+g)*h*math.sin(a),(R[1]+g)*h*math.cos(a),z+(g if t>.8 else 0)])
    return P
def trunk(fat=0.,ridge=.012,flute=0.):
    def P(az,z,g=0.):
        a=rad(az);f=math.cos(a)>0;rx=fat+.196-.030*max(0,(-z-.02)/.16)+.006*math.exp(-((z-.05)/.07)**2);ry=fat+((.176+.020*math.exp(-((z-.045)/.075)**2)-.014*max(0,-z)/.17) if f else .168+.010*math.exp(-((z-.07)/.08)**2))
        r=ridge*math.exp(-(az/7.)**2) if f else -.006*math.exp(-((180-abs(az))/12.)**2);g+=flute*abs(math.sin(rad(az)*9.))*(1 if f else .4)
        h=(abs(math.cos(a))**2.5+abs(math.sin(a))**2.5)**(-1/2.5);return CC+np.array([(rx+g)*h*math.sin(a),(ry+g+r)*h*math.cos(a),z])
    return P
def cup(fat=0.): return lambda az,e,g=0.:PC+np.array([(.086+fat+g)*math.cos(rad(e))*math.cos(rad(az)),(.098+fat+g)*math.cos(rad(e))*math.sin(rad(az)),(.088+fat+g)*math.sin(rad(e))])
neck=lambda az:.168-.060*math.exp(-(az/21.)**2)-.115*min(1,max(0,(abs(az)-40)/34.))**1.4
nape=lambda az:.172-.045*math.exp(-((180-abs(az))/24.)**2)-.110*min(1,max(0,((180-abs(az))-42)/32.))**1.4
def shell(k,P,slot='steel',edge='brass'):
    plate(k,CC,P,-74,74,-.165,neck,37,17,slot,0,.004,(.0056,edge));plate(k,CC,P,108,252,-.165,nape,31,13,slot,0,.004,(.0050,edge))
    for x in(1,-1):
        on=lambda s,z:min((P(x*(q if s>0 else 180-q),z,.007) for q in np.linspace(15,60,46)),key=lambda p:abs(abs(p[0])-.108))
        Q=np.array([on(1,.085),on(1,.128),(x*.116,.020,.172),(x*.122,-.040,.196),(x*.124,-.115,.206),(x*.122,-.190,.192),on(-1,.135),on(-1,.095)])
        panel(k,CC,0,0,13,3,lambda a,b,Q=Q:np.array([np.interp(a,np.linspace(0,1,len(Q)),Q[:,c]) for c in range(3)])+[(b-.5)*.046,0,0],'leather',.004)
        for z in(-.03,-.11): panel(k,CC,0,0,9,3,lambda a,b,z=z:P(x*lerp(66,112,a),z+(b-.5)*.030,.007),'leather',.003)
def hoop(k,c,rx,ry,r,slot,seg=7,n=33,tilt=0.): k.tube([np.array(c)+[rx*math.cos(q),ry*math.sin(q),tilt*math.sin(q)] for q in np.linspace(0,2*math.pi,n)],r,seg,slot,cap=False,rnd=.5)
def dial(k,p,d,R,r,slot,n=25,seg=6):
    d=unit(d);u=unit(np.cross(d,[0,0,1.]) if abs(d[2])<.9 else [1.,0,0]);v=np.cross(d,u);k.tube([np.array(p)+u*R*math.cos(q)+v*R*math.sin(q) for q in np.linspace(0,2*math.pi,n)],r,seg,slot,cap=False,rnd=.5)
# ---------------------------------------------------------------- Ember Court: burnt iron, a beaked mask, horns, torn edges
def helm_ember(k):
    P=skull(.20);beak=lambda a,t:.009+.060*max(0,1-abs(a)/46)**1.3*(1 if t<-.1 else max(0,1-(t+.1)*3.2))
    plate(k,HC,P,-180,180,.10,.999,45,12);plate(k,HC,P,58,302,lambda a:-.90+torn(a,13,.16),.13,41,8,edge=(.0034,'brass'))
    plate(k,HC,P,-68,68,lambda a:-1.04+.20*abs(a)/68+torn(a,17,.10),lambda a:-.10+.20*abs(a)/60,33,9,g=beak,edge=(.0040,'brass'))
    plate(k,HC,P,-68,68,lambda a:.01+.22*abs(a)/60,.40,27,5,g=lambda a,t:.011+.022*max(0,1-abs(a)/40),edge=(.0042,'brass'))
    plate(k,HC,P,-58,58,lambda a:-.13+.20*abs(a)/60,lambda a:.05+.22*abs(a)/60,21,3,'glow',.006,.001)
    for i,t in enumerate((.42,.58,.74,.90)): spike(k,P(0,t,.001),out(P,0,t)+[0,-.55,.30],.0205,.058+.016*i)
    for i,t in enumerate((.80,.56,.32)): spike(k,P(180,t,.001),out(P,180,t)+[0,-.35,.45],.0195,.094-.014*i)
    for x in(1,-1):
        for q,t,d,w,l in((66,.22,(.75,-.35,.55),.019,.085),(84,.40,(.70,-.60,.70),.017,.074),(104,.24,(.85,-.75,.30),.016,.062)): spike(k,P(x*q,t,.001),(x*d[0],d[1],d[2]),w,l)
        for w in(((12,.42),(20,.52),(16,.64),(27,.78)),((20,.52),(34,.56),(43,.50)),((70,-.30),(80,-.44),(76,-.58),(88,-.74)),((96,.30),(108,.46),(103,.62))): k.tube([P(x*q,t,.0062) for q,t in w],.0036,4,'glow',keep=0)
        for r in range(3): a=x*(15+10*r);k.tube([P(a,-.34-.03*r,beak(a,-.4)+.003),P(a*1.12,-.72,beak(a*1.12,-.7)+.003)],.0036,4,'glow',keep=0)
def chest_ember(k):
    P=trunk(.002,.030);shell(k,P)
    for i in range(3): plate(k,CC,P,-72+3*i,72-3*i,lambda a,i=i:-.186-.044*i-torn(a,11,.030),-.138-.042*i,37,4,g=lambda a,t,i=i:.010+.008*i,edge=(.0032,'brass'))
    both(lambda x:[spike(k,P(x*q,neck(q)-.012,.004),(x*.35,.75,1.),.0125,.050) for q in(13,26,39)])
    both(lambda x:[k.tube([P(x*a,z,.005) for a,z in w],.0034,4,'glow',keep=0) for w in(((7,.075),(20,.035),(30,-.020),(24,-.085)),((20,.035),(38,.060),(52,.040)))])
    both(lambda x:plate(k,CC,P,*sorted((x*12,x*62)),lambda a:-.02+.0009*abs(a),lambda a:.020+.0016*abs(a),15,4,g=.010,edge=(.0032,'brass')))
    turn(k,P(0,.030,.004),(0,1,.1),[(.020,0),(.021,.006),(.0,.026)],4,'glow',smooth=False)
def pad_ember(k):
    P=cup(.004);plate(k,PC,P,-104,104,4,84,25,8,edge=(.0044,'brass'))
    for i in range(3): panel(k,PC,0,0,31,4,lambda a,b,i=i:(lambda q:np.array([PC[0]+(.096+.007*i+.006*b)*math.cos(rad(q)),(.108+.007*i+.006*b)*math.sin(rad(q)),PC[2]+.012-.036*i-(.040+torn(q,14,.026))*b]))(lerp(-86+6*i,86-6*i,a)),'steel',.003,(.0032,'brass'))
    for a,e,r,l in((0,26,.019,.105),(-46,22,.015,.074),(46,22,.015,.074),(0,60,.014,.062)): spike(k,P(a,e),out(P,a,e)+[.1,0,.55],r,l)
# ---------------------------------------------------------------- Storm raiders: a hood, a copper mask with two lenses, coils
def helm_storm(k):
    P=skull(.05);rim=lambda a:lerp(-1.12,.70,math.sqrt(max(0,1-(a/64.)**2))) if abs(a)<64 else -9.
    fold=lambda a,t:.019+.007*math.sin(rad(a)*7+t*4)*max(0,.75-t)+.004*math.sin(rad(a)*13)*max(0,.4-t)+(.022*(-.35-t) if t<-.35 else 0)
    plate(k,HC,P,48,312,lambda a:max(rim(a),-1.22+.07*math.sin(rad(a)*5)),.12,53,11,'canvas',fold,.004);plate(k,HC,P,-180,180,lambda a:max(rim(a),.10),.999,49,10,'canvas',fold,.004)
    k.tube([P(a,max(rim(a),-1.12),.027) for a in np.linspace(-63.6,63.6,41)],.0095,6,'canvas',rnd=.5)
    plate(k,HC,P,-66,66,.10,.78,29,8,g=.007);k.tube([P(0,t,.013) for t in np.linspace(.08,.74,8)],.0070,6,'brass',rnd=.5)
    nose=lambda a,t:.007+.026*max(0,1-abs(a)/24)*max(0,1-abs(t+.40)*1.4)
    plate(k,HC,P,-58,58,lambda a:-1.02+.30*(a/58.)**2,.12,31,12,g=nose,edge=(.0044,'brass'))
    for x in(1,-1):
        k.tube([P(x*a,.035+.10*(a/54.)**1.5,.016+.010*max(0,1-a/30.)) for a in np.linspace(3,54,10)],[.0090]*9+[.004],6,'steel',rnd=.5)
        panel(k,HC,0,0,13,4,lambda a,b:(lambda q,t:P(x*q,t,nose(q,t)+.0045))(lerp(9,40,a),-.115+.085*a+(b-.5)*(.030+.095*math.sin(math.pi*a))),'glow',.0015,(.0032,'dark'))
        for r in range(3): k.tube([P(x*(9+6*r),-.50,nose(9+6*r,-.5)+.003),P(x*(8+5*r),-.86,.011)],.0032,5,'dark',keep=0)
        for q,t in((50,-.30),(50,-.62),(30,-.92)): bolt(k,P,x*q,t,.0062,.009)
def chest_storm(k):
    P=trunk(-.003,.0);shell(k,P,'leather','leather')
    for z in(.095,-.045,-.120): both(lambda x:plate(k,CC,P,*sorted((x*(24 if z>0 else 3),x*106)),z-.016,z+.016,19,3,g=.006,edge=(.0030,'brass')))
    p,d=P(0,.030,.006),unit((0,1,.10));turn(k,p-d*.004,d,[(.078,0),(.078,.008),(.070,.012)],20,'steel')
    for i,r in enumerate((.068,.055,.042,.029)): dial(k,p+d*(.012+.004*i),d,r,.0058,'brass' if i%2 else 'steel')
    turn(k,p+d*.016,d,[(.022,0),(.020,.010),(.0,.022)],6,'glow',smooth=False)
    both(lambda x:k.tube(list(curve([P(x*18,.060,.014),P(x*27,.105,.013),P(x*32,.146,.010),np.array([x*.098,-.020,.186]),np.array([x*.102,-.115,.206]),np.array([x*.098,-.205,.182]),P(x*156,.095,.010),P(x*162,.020,.010)],29)),.0072,6,'brass',rnd=.5))
    plate(k,CC,P,-70,70,lambda a:-.235-.018*math.sin(rad(a)*4),-.150,29,5,'leather',lambda a,t:.012+.006*math.sin(rad(a)*9),.004)
def pad_storm(k):
    P=cup(.002);plate(k,PC,P,-104,104,-22,84,25,9,'leather',off=.005,edge=(.0050,'leather'))
    for e in(-10,8,26,44,60): k.tube([P(a,e,.009) for a in np.linspace(-100,100,21)],.0066,6,'steel' if e%4 else 'brass',rnd=.5)
    q,d=P(-24,40,.004),unit((.75,-.35,1.));k.tube([q+d*l for l in(0,.05,.115)],[.0085,.0068,.0050],7,'steel',rnd=.5)
    for l in(.030,.052,.074): turn(k,q+d*l,d,[(.0,0),(.021,0),(.021,.007),(.0,.009)],10,'brass',keep=0)
    turn(k,q+d*.112,d,[(.0,0),(.013,.007),(.0,.026)],6,'glow',smooth=False)
# ---------------------------------------------------------------- Brass Tower Union: a diver's helmet and a boiler of a chest
def helm_void(k):
    P=skull(.0,.022);plate(k,HC,P,-180,180,-.55,.999,49,17);turn(k,HC+[0,-.006,-.118],(0,0,1),[(.150,0),(.176,.004),(.180,.018),(.172,.030),(.150,.034)],30,'brass',keep=2)
    for a in range(-170,180,20): turn(k,HC+[.166*math.sin(rad(a)),-.006+.166*math.cos(rad(a)),-.090],(0,0,1),[(.0070,0),(.0070,.005),(.0,.008)],6,'steel',keep=0)
    p,d=P(0,-.10,-.006),unit((0,1,.02));turn(k,p,d,[(.084,-.02),(.084,.016),(.074,.026),(.064,.024),(.062,.010)],26,'brass');turn(k,p,d,[(.064,.006),(.040,.017),(.0,.021)],18,'dark',keep=2)
    dial(k,p+d*.012,d,.050,.0045,'glow',21,5)
    for x in(-.030,0,.030): k.tube([p+[x,.024,-math.sqrt(.070**2-x*x)],p+[x,.034,0],p+[x,.024,math.sqrt(.070**2-x*x)]],.0052,6,'brass',rnd=.5)
    for a in range(0,360,45): turn(k,p+[.074*math.sin(rad(a)),.022,.074*math.cos(rad(a))],d,[(.0062,0),(.0,.0065)],6,'steel',keep=0)
    for x in(1,-1): q,e=P(x*88,-.05,-.004),unit((x,0,.05));turn(k,q,e,[(.046,-.01),(.046,.010),(.038,.016),(.034,.008)],18,'brass');turn(k,q,e,[(.036,.004),(.0,.010)],12,'dark',keep=1);k.tube([q+e*.014+[0,s*.040,0] for s in(-1,0,1)],.0042,5,'brass',keep=0)
    k.tube([P(0,t,.003) for t in np.linspace(.30,.98,9)]+[P(180,t,.003) for t in np.linspace(.98,.0,12)],.0085,6,'brass',rnd=.5);turn(k,P(0,.999,.0),(0,0,1),[(.030,-.004),(.030,.012),(.020,.018),(.020,.030),(.0,.032)],12,'brass')
def chest_void(k):
    P=trunk(.024,.0);shell(k,P);hoop(k,(0,-.104,.158),.134,.132,.0235,'brass',8,37,.010)
    p,d=P(0,.028,-.004),unit((0,1,.08));turn(k,p,d,[(.090,-.012),(.090,.014),(.078,.022),(.066,.020),(.064,.008)],26,'brass');turn(k,p,d,[(.066,.002),(.050,.016),(.026,.024),(.0,.026)],16,'glow',keep=2)
    dial(k,p+d*.022,d,.038,.0055,'steel',21,5)
    for a in range(0,360,60): k.tube([p+d*.024+[.036*math.sin(rad(a)),0,.036*math.cos(rad(a))],p+d*.022+[.070*math.sin(rad(a)),0,.070*math.cos(rad(a))]],.0050,5,'steel',keep=0,rnd=.5)
    for a in range(30,390,45): turn(k,p+d*.018+[.079*math.sin(rad(a)),0,.079*math.cos(rad(a))],d,[(.0065,0),(.0,.007)],6,'steel',keep=0)
    for i in range(3):
        z=-.112-.050*i;plate(k,CC,P,-78+4*i,78-4*i,z-.030,z+.022,31,4,g=.008+.004*(i%2),edge=(.0048,'brass'))
        for a in range(-60,61,20): bolt(k,P,a,z-.004,.0062,.012+.004*(i%2))
    both(lambda x:[bolt(k,P,x*62,z,.0065,.004) for z in(.05,.0,-.05)])
def pad_void(k):
    P=cup(.026);plate(k,PC,P,-112,112,2,86,29,11,off=.004);k.tube([P(a,2,.003) for a in np.linspace(-112,112,29)],.0110,7,'brass',rnd=.5)
    plate(k,PC,P,-94,94,-34,4,25,5,g=-.004,off=.004,edge=(.0066,'brass'));k.tube([P(0,e,.003) for e in np.linspace(4,86,10)],.0088,6,'brass',rnd=.5)
    for a in(-84,-56,-28,28,56,84): bolt(k,P,a,15,.0072)
    for a in(-66,-22,22,66): bolt(k,P,a,-20,.0062,.001)
# ---------------------------------------------------------------- Glass champions: a knight in fluted silver with an ice plume
def helm_glass(k):
    P=skull(.10);prow=lambda a,t:.008+.046*max(0,1-abs(a)/58)**1.15*(max(0,1-(t+.05)*2.6) if t>-.05 else max(.25,1+(t+.05)*.75))
    plate(k,HC,P,-180,180,.10,.999,45,12);plate(k,HC,P,56,304,lambda a:-.98+.10*math.cos(rad(a-180)*2),.12,37,9,edge=(.0044,'brass'))
    plate(k,HC,P,-62,62,-.13,lambda a:.42-.10*abs(a)/62,29,7,g=prow,edge=(.0040,'brass'));plate(k,HC,P,-62,62,lambda a:-1.02+.12*abs(a)/62,-.24,29,8,g=lambda a,t:prow(a,t)-.004,edge=(.0040,'brass'))
    plate(k,HC,P,-60,60,-.26,-.11,23,3,'dark',lambda a,t:prow(a,t)-.010,.001)
    for x in(1,-1):
        for r in range(5): a=x*(9+7*r);k.tube([P(a,-.46,prow(a,-.46)-.001),P(a,-.80,prow(a,-.80)-.001)],.0026,4,'dark',keep=0)
        turn(k,P(x*68,.06,.006),(x,.2,0),[(.021,0),(.021,.006),(.012,.011)],12,'brass');[k.tube([P(x*(10+q*16),lerp(.46,.96,u),.004) for u in np.linspace(0,1,7)],.0034,5,'steel',keep=0,rnd=.5) for q in(1,2,3,4)]
    k.tube([P(0,t,.006) for t in np.linspace(.40,.98,9)]+[P(180,t,.006) for t in np.linspace(.98,.30,10)],.0090,6,'brass',rnd=.5)
    for i,(a,t) in enumerate(((0,.56),(0,.66),(0,.76),(0,.86),(0,.95),(180,.96),(180,.87),(180,.78),(180,.69),(180,.60),(180,.50),(180,.40))): spike(k,P(a,t,.002),out(P,a,t)*.9+[.10*(-1)**i,-.50,.62],.0215-.0006*i,1.32*(.075,.098,.118,.136,.150,.158,.152,.142,.128,.112,.094,.076)[i],'glow',5)
def chest_glass(k):
    P=trunk(.002,.020,.0045);shell(k,P)
    for i in range(2): plate(k,CC,lambda a,t,g=0.:np.array([0,-.098,0])+np.array([(.128-.026*i-.018*t+g)*math.sin(rad(a)),(.118-.022*i-.016*t+g)*math.cos(rad(a)),.150+.030*i+.036*t-.018*math.cos(rad(a))]),-180,180,0,1,33,4,edge=(.0036,'brass'))
    plate(k,CC,P,-76,76,-.172,-.128,31,4,g=.010,edge=(.0042,'brass'));both(lambda x:[plate(k,CC,P,*sorted((x*6,x*66)),lambda a,i=i:-.222-.040*i+.022*((abs(a)-36)/30.)**2,-.160-.040*i,17,4,g=lambda a,t,i=i:.012+.006*i,edge=(.0034,'brass')) for i in range(2)])
    turn(k,P(0,.040,.003),(0,1,.1),[(.036,0),(.034,.007),(.022,.010)],4,'brass',smooth=False);turn(k,P(0,.040,.010),(0,1,.1),[(.021,0),(.022,.006),(.0,.024)],4,'glow',smooth=False)
def pad_glass(k):
    P=cup(.006);plate(k,PC,P,-108,108,6,84,27,9,edge=(.0046,'brass'))
    for i in range(4): panel(k,PC,0,0,25,4,lambda a,b,i=i:(lambda q:np.array([PC[0]+(.098+.004*i+.005*b)*math.cos(q),(.110+.004*i+.005*b)*math.sin(q),PC[2]+.012-.030*i-.044*b+.010*math.cos(q*2)]))(rad(lerp(-88+5*i,88-5*i,a))),'steel',.0028,(.0034,'brass'))
    panel(k,PC,0,0,19,6,lambda a,b:(lambda q:np.array([-.022+.010*b-.022*(q/62.)**2,.104*math.sin(rad(q))*(1-.12*b),.020+.086*b*math.cos(rad(q))**.6]))(lerp(-62,62,a)),'steel',.003,(.0042,'brass'))
    for a in(-60,-30,0,30,60): k.tube([P(a,e,.003) for e in np.linspace(10,72,6)],.0032,5,'steel',keep=0,rnd=.5)
PARTS={p+'_'+c:(globals()[f+'_'+c],80+4*i+j,.05 if j else .05,2,False) for i,c in enumerate(('ember','storm','void','glass')) for j,(p,f) in enumerate((('armor_helm','helm'),('armor_chest','chest'),('armor_pad','pad')))}
if __name__=='__main__':
    a=sys.argv[sys.argv.index('--')+1:]
    for p in a[2:] or list(PARTS):
        fn,seed,ao,lods,ground=PARTS[p]
        try:
            res=make(p,fn,a[0],seed,lods=lods,ao=ao,ground=ground)
            if a[1]!='-': r=res[0];f=1/max(np.ptp(r[0][:,0]),.01);show(p,[(r[0]*f,)+tuple(r[1:])],a[1],views=((.80,1,.30),(-.95,-1,.42)))
        except Exception:
            import traceback;print('Error in',p);traceback.print_exc();sys.stderr.flush()
