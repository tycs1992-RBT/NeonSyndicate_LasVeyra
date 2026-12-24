"""The police helicopter in three pieces: body, main rotor and tail rotor (each rotor round its own hub), in the style of the city: dark lacquer, cream panels, brass frames, violet crystal engines.
blender -b --factory-startup -t 4 -P kit_police_air.py -- <out folder>
Space: x right, y forward, z up, metres. Slots: paint cream glass brass steel dark chrome glow lamp. Two levels."""
import sys,os; sys.dont_write_bytecode=True; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from kit_fusions import *
import kit_fleet
AIR=[(2.42,.06,1.22,1.04,1.13),(2.34,.30,1.42,.86,1.13),(2.10,.58,1.72,.66,1.15),(1.75,.80,2.02,.52,1.20),(1.30,.95,2.24,.44,1.25),(.70,1.02,2.32,.40,1.28),(0.,1.02,2.32,.42,1.30),(-.60,.92,2.24,.52,1.35),(-1.10,.68,2.08,.78,1.42),(-1.60,.42,1.92,1.08,1.50),(-2.20,.28,1.80,1.27,1.54),(-3.20,.20,1.74,1.38,1.56),(-4.30,.14,1.70,1.42,1.56)]
Q=A(AIR)[::-1]
def at(y): return [float(np.interp(y,Q[:,0],Q[:,c])) for c in range(1,5)]
def S(y,v):
    w,t,l,c=[(f*2+g+h)/4 for f,g,h in zip(at(y),at(y+.10),at(y-.10))];a=2*math.pi*v;s,q=math.sin(a),-math.cos(a);return A([w*np.sign(s)*abs(s)**.85,y,c+(t-c if q>0 else c-l)*np.sign(q)*abs(q)**.85])
def N(y,v): a=S(y+.02,v)-S(y-.02,v);b=S(y,v+.01)-S(y,v-.01);n=unit(np.cross(a,b));p=S(y,v);return n if (n*(p-[0,y,at(y)[3]])).sum()>0 else -n
def slot(y,v):
    u=min(v,1-v)
    if .95<y<2.30 and u>.285: return 'glass'
    if -.15<y<.72 and .295<u<.405: return 'glass'
    return 'cream' if -.30<y<.86 and .115<u<.285 else 'paint'
def body(k):
    Y=[2.415,2.38,2.30,2.10,1.85,1.60,1.30,.95,.86,.72,.50,.28,.06,-.15,-.30,-.60,-.90,-1.15,-1.45,-1.80,-2.4,-3.3,-4.35] if not k.lod else [2.415,2.30,1.90,1.45,.95,.72,-.15,-.60,-1.15,-1.8,-4.35];V=(list(np.linspace(0,.115,4))+[.17,.23,.285,.295,.35,.405,.45])if not k.lod else [0,.115,.2,.29,.40]
    V=V+[.5]+[1-v for v in V[::-1]];n=len(V);P=[S(y,v) for y in Y for v in V];M=[N(y,v) for y in Y for v in V];G={}
    for i in range(len(Y)-1):
        for j in range(n-1): G.setdefault(slot((Y[i]+Y[i+1])/2,(V[j]+V[j+1])/2),[]).append((i*n+j,i*n+j+1,(i+1)*n+j+1,(i+1)*n+j))
    for s,F in G.items(): put(k,P,F,M,s,1)
    def line2(p,w=.045,h=.022,s='brass',keep=1): bead(k,A([S(*q) for q in p]),A([N(*q) for q in p]),w,h,s,keep,raw=True)
    m=(9,4)[k.lod]
    for x in (0,1):
        e=lambda v:1-v if x else v
        line2([(y,e(.285)) for y in np.linspace(.95,2.30,m)]);line2([(y,e(.115)) for y in np.linspace(-.30,.86,(6,3)[k.lod])],.03,.014,'brass',0)
        for y in (-.15,.72): line2([(y,e(v)) for v in np.linspace(.295,.405,(5,3)[k.lod])],.035,.016)
        for v in (.295,.405): line2([(y,e(v)) for y in np.linspace(-.15,.72,(6,3)[k.lod])],.035,.016)
        for y in (-.30,.86): line2([(y,e(v)) for v in np.linspace(.115,.285,5)],.02,.010,'dark',0)
        for y in (.95,1.62): line2([(y,e(v)) for v in np.linspace(.285,.5,(7,4)[k.lod])],.05,.022)
        s=-1 if x else 1
        for y in np.linspace(-.24,.80,5) if not k.lod else (): rivets(k,[S(y,e(.14))],N(y,e(.14)),.014,'brass')
        turn(k,(s*.44,0,2.33),(0,1,0),[(.05,-1.02),(.17,-.98),(.25,-.55),(.27,.10),(.24,.56),(.26,.62),(.22,.66),(.17,.60),(.0,.40)],(14,7)[k.lod],'paint',keep=1);ring(k,(s*.44,-.98,2.33),(0,1,0),.215,.10,.05,'brass',14,1);ring(k,(s*.44,.63,2.33),(0,1,0),.285,.06,.05,'brass',14,1);gem(k,(s*.44,-.90,2.33),(s*.44,-1.36,2.33),.13,'glow',6,.10)
        for i in range(5): box(k,(s*.44-.17,-.42+.17*i,2.555),(s*.44+.17,-.36+.17*i,2.612),'steel',.008,0)
        P2=[(s*.98,-1.30,.09),(s*.98,1.25,.08),(s*.98,1.55,.13),(s*.98,1.78,.32)];k.tube(P2,.045,(8,5)[k.lod],'steel',rnd=.5,keep=1);[box(k,(s*.98-.05,y-.10,.02),(s*.98+.05,y+.10,.06),'dark',.01,0) for y in (-.9,.0,.9)]
        for y in (-.55,1.05): k.tube([(s*.45,y,.55),(s*.74,y,.40),(s*.98,y,.10)],.038,(7,4)[k.lod],'dark',rnd=.5,keep=1);ring(k,(s*.90,y,.215),(s*.62,0,-.78),.056,.05,.018,'brass',10,0)
        box(k,(min(s*.12,s*.95),-3.66,1.555),(max(s*.12,s*.95),-3.28,1.600),'paint',.018,1);solid(k,[(s*.95,-3.24,1.42),(s*.95,-3.62,1.30),(s*.95,-3.86,1.92),(s*.95,-3.66,1.98),(s*.985,-3.24,1.42),(s*.985,-3.62,1.30),(s*.985,-3.86,1.92),(s*.985,-3.66,1.98)],[(0,1,2,3),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],'cream',A([s*.967,-3.6,1.65]))
        word_side(k,'LVPD',.36,.28,1.10,s,'dark')
    line2([(y,.5) for y in np.linspace(.95,2.30,m)],.05,.024);line2([(y,.5) for y in np.linspace(-1.5,-4.1,(8,3)[k.lod])],.035,.035);[ring(k,(0,y,1.555),(0,1,0),r,.07,.03,'brass',16,0) for y,r in ((-1.9,.36),(-3.0,.235),(-4.0,.185))]
    box(k,(-.24,-.85,2.20),(.24,.72,2.47),'paint',.05,1);turn(k,(0,.20,0),(0,0,1),[(.30,2.42),(.24,2.50),(.13,2.54),(.10,2.70)],(14,7)[k.lod],'steel',keep=1);[blade(k,(0,.62-.32*i,2.45),(0,.40-.32*i,2.58),(1,0,0),.10,.03,'brass',True,0) for i in (0,1,3,4)]
    c=A([0,-4.40,2.05]);hoop(k,c,(1,0,0),[(.86,-.13),(.96,-.09),(.985,0),(.96,.09),(.86,.13),(.84,0)],(30,14)[k.lod],'paint',1);ring(k,c+[.115,0,0],(1,0,0),.925,.03,.05,'brass',30,1);ring(k,c-[.115,0,0],(1,0,0),.925,.03,.05,'brass',30,1);turn(k,c,(1,0,0),[(.0,-.13),(.12,-.12),(.13,.05),(.0,.07)],(12,6)[k.lod],'steel',keep=1)
    for q in (90,210,330): d=A([0,math.cos(math.radians(q)),math.sin(math.radians(q))]);k.tube([c-[.06,0,0]+d*.10,c-[.06,0,0]+d*.88],.032,(6,4)[k.lod],'steel',rnd=.5,keep=1)
    solid(k,[(x,y,z) for x in (-.035,.035) for y,z in ((-4.02,2.92),(-4.62,3.62),(-4.92,3.62),(-4.78,2.90))],[(0,1,2,3),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],'paint',A([0,-4.6,3.2]));blade(k,(0,-4.75,3.58),(0,-4.86,3.98),(1,0,0),.10,.03,'brass',True,1);gem(k,(0,-4.98,3.30),(0,-4.98,3.46),.04,'glow',6,.03)
    a,d=A([0,1.80,.36]),unit(A([0,.80,-.60]));turn(k,a,d,[(.0,-.20),(.12,-.17),(.165,0),(.195,.10),(.17,.11)],(16,8)[k.lod],'dark',keep=1);turn(k,a,d,[(.172,.085),(.10,.105),(.0,.112)],(16,8)[k.lod],'lamp',keep=1);ring(k,a+d*.09,d,.205,.03,.03,'brass',16,1);k.tube([(0,1.70,.62),(0,1.76,.42)],.05,6,'steel',rnd=.5,keep=1)
    blade(k,(0,2.36,1.13),(0,2.72,1.13),(1,0,0),.09,.05,'brass',True,1);ring(k,(0,2.40,1.13),(0,1,0),.11,.06,.05,'brass',14,1)
def on(y,z,side):
    """the point of the flank at this height, a finger's width off the paint"""
    a,b=.10,.40
    for _ in range(20): a,b=((a+b)/2,b) if S(y,(a+b)/2)[2]<z else (a,(a+b)/2)
    return A([side*(abs(S(y,a)[0])+.016),y,z])
def word_side(k,text,size,y,z,side,sl):
    import bpy
    if k.lod: return
    c=bpy.data.curves.new('w','FONT');c.body=text;c.size=size;c.align_x='CENTER';c.align_y='CENTER';o=bpy.data.objects.new('w',c);bpy.context.scene.collection.objects.link(o);m=o.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh();m.calc_loop_triangles();P=[on(y+v.co.x*side,z+v.co.y,side) for v in m.vertices]
    put(k,P,[tuple(q.vertices) for q in m.loop_triangles],[(side,0,0)]*len(P),sl);bpy.data.objects.remove(o);bpy.data.curves.remove(c)
def blades(k,n,r0,r1,c0,c1,th,ax,sl='dark'):
    """n tapered blades with a ridge and a brass tip, turning round ax (2 = up, 0 = sideways)"""
    for i in range(n):
        a=2*math.pi*i/n;c,s=math.cos(a),math.sin(a);R=(lambda p:A([p[0]*c-p[1]*s,p[0]*s+p[1]*c,p[2]])) if ax==2 else (lambda p:A([p[2],p[0]*c-p[1]*s,p[0]*s+p[1]*c]))
        for x0,x1,q in ((r0,r1*.93,sl),(r1*.93,r1,'brass')):
            f=lambda x:lerp(c0,c1,(x-r0)/(r1-r0));P=[]
            for x in (x0,x1): w=f(x);P+=[(x,w*.42,-th*.3),(x,w*.10,th*.6),(x,-w*.58,th*.1),(x,w*.05,-th*.6)]
            solid(k,[R(p) for p in P],[(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7),(0,1,2,3),(4,5,6,7)],q,R((lerp(x0,x1,.5),0,0)))
def rotor(k):
    blades(k,4,.42,5.25,.40,.30,.060,2);turn(k,(0,0,0),(0,0,1),[(.0,-.10),(.20,-.09),(.24,.0),(.16,.09),(.10,.13),(.0,.20)],(14,7)[k.lod],'steel',keep=1);ring(k,(0,0,.03),(0,0,1),.255,.05,.04,'brass',14,1);gem(k,(0,0,.14),(0,0,.36),.065,'glow',6,.05)
    for i in range(4): a=math.pi*i/2;d=A([math.cos(a),math.sin(a),0]);k.tube([d*.15,d*.62],.055,(8,4)[k.lod],'steel',rnd=.5,keep=1);ring(k,d*.50,d,.075,.06,.02,'brass',10,0)
def tail(k): blades(k,5,.10,.80,.17,.12,.030,0,'chrome');turn(k,(0,0,0),(1,0,0),[(.0,-.06),(.11,-.05),(.12,.03),(.07,.09),(.0,.12)],(12,6)[k.lod],'brass',keep=1)
AIRPARTS={'air_body':(body,31,.5,False),'air_rotor':(rotor,32,.4,False),'air_tail':(tail,33,.3,False)}
if __name__=='__main__':
    kit_fleet.PARTS.clear();kit_fleet.PARTS.update({n:(only(q[0]),)+q[1:] for n,q in AIRPARTS.items()})
    for q in AIRPARTS:
        try: kit_fleet.made(q,sys.argv[sys.argv.index('--')+1])
        except Exception:
            import traceback;print('KIT FAILED',q);traceback.print_exc()
