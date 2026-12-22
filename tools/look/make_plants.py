"""Leaf pictures with a cut-out for the trees, bushes, ivy and small plants of the Look Revamp.
usage: python make_plants.py <out folder> [preview.jpg]
The sprays are laid out here from single scanned leaves (free CC0 scans, see CREDITS_surfaces.txt); pine needles are drawn."""
import sys,math,numpy as np
from concurrent.futures import ThreadPoolExecutor,ProcessPoolExecutor
from PIL import Image,ImageDraw,ImageFilter
Image.MAX_IMAGE_PIXELS=None
M='C:/games/LookLab/Downloads/models/'; A='C:/games/LookLab/Downloads/alpha/'; G='C:/games/LookLab/Downloads/acg/'
SETS={'jaca':(M+'jacaranda_tree/textures/jacaranda_tree_leaves_diff_2k.jpg',A+'jacaranda_tree__leaves_alpha.jpg',M+'jacaranda_tree/textures/jacaranda_tree_leaves_nor_gl_2k.jpg',480,[(72,6,478,228,'r'),(0,152,208,336,'r'),(116,278,480,478,'l')]),
 'island':(M+'island_tree_02/textures/island_tree_02_leaves_diff_2k.jpg',A+'island_tree_02__leaves_alpha.jpg',M+'island_tree_02/textures/island_tree_02_leaves_nor_gl_2k.jpg',480,[(4,8,72,192,'u'),(78,8,164,190,'u'),(172,12,234,176,'u'),(247,20,316,176,'u'),(332,8,394,200,'u'),(6,300,90,470,'u'),(103,276,172,480,'u'),(202,288,272,475,'u')]),
 'beech':(G+'LeafSet024/LeafSet024_2K-JPG_Color.jpg',G+'LeafSet024/LeafSet024_2K-JPG_Opacity.jpg',G+'LeafSet024/LeafSet024_2K-JPG_NormalGL.jpg',256,[(12,2,74,84,'u'),(100,1,156,83,'u'),(184,2,243,83,'u'),(14,88,72,168,'u'),(100,90,158,169,'u'),(184,87,241,169,'u'),(98,173,158,254,'u')]),
 'ivy':(G+'LeafSet029/LeafSet029_2K-JPG_Color.jpg',G+'LeafSet029/LeafSet029_2K-JPG_Opacity.jpg',G+'LeafSet029/LeafSet029_2K-JPG_NormalGL.jpg',256,[(11,11,77,76,'r'),(92,13,166,79,'r'),(181,12,247,73,'r'),(18,95,75,163,'r'),(90,91,167,165,'r'),(178,89,251,168,'r'),(4,175,81,253,'r')])}
def leaves(name):
    """every single leaf of a sheet as floats: colour, alpha, normal xy, turned so it grows upwards"""
    c,a,n,s,boxes=SETS[name]; C=np.asarray(Image.open(c).convert('RGB'),np.float32)/255; al=Image.open(a).convert('L').resize((C.shape[1],C.shape[0])); al=np.asarray(al,np.float32)/255; N=np.asarray(Image.open(n).convert('RGB').resize((C.shape[1],C.shape[0])),np.float32)/127.5-1; k=C.shape[0]/s; out=[]
    for x0,y0,x1,y1,g in boxes:
        q=slice(int(y0*k),int(y1*k)),slice(int(x0*k),int(x1*k)); cc,aa,nn=C[q],al[q],N[q][...,:2]
        if g=='r': cc,aa=np.rot90(cc),np.rot90(aa); nn=np.rot90(nn); nn=np.stack([-nn[...,1],nn[...,0]],2)
        if g=='l': cc,aa=np.rot90(cc,-1),np.rot90(aa,-1); nn=np.rot90(nn,-1); nn=np.stack([nn[...,1],-nn[...,0]],2)
        out.append((cc,aa,nn))
    return out
class Sheet:
    def __init__(s,n): s.n=n; s.c=np.zeros((n,n,3),np.float32); s.a=np.zeros((n,n),np.float32); s.v=np.zeros((n,n,2),np.float32)
    def over(s,x0,y0,c,a,v,shadow=.45):
        h,w=a.shape; X0,Y0=max(0,x0),max(0,y0); X1,Y1=min(s.n,x0+w),min(s.n,y0+h)
        if X1<=X0 or Y1<=Y0: return
        q=slice(Y0-y0,Y1-y0),slice(X0-x0,X1-x0); d=slice(Y0,Y1),slice(X0,X1); al=a[q][...,None]
        if shadow:   # the leaf darkens what lies just under it
            r=max(2,int(max(h,w)*.05)); sh=np.asarray(Image.fromarray((a*255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(r)),np.float32)/255; s.c[d]*=1-sh[q][...,None]*shadow
        s.c[d]=s.c[d]*(1-al)+c[q]*al; s.v[d]=s.v[d]*(1-al)+v[q]*al; s.a[d]=1-(1-s.a[d])*(1-al[...,0])
    def leaf(s,L,x,y,ang,size,shade,g,tilt=.45):
        """x,y: the foot of the leaf (0..1, y up); ang: degrees from straight up, positive to the right; size: length as a share of the sheet"""
        c,a,v=L; H=max(4,int(size*s.n)); W=max(3,int(H*a.shape[1]/a.shape[0]*g.uniform(.85,1.1)))
        if g.random()<.5: c,a=c[:,::-1],a[:,::-1]; v=v[:,::-1]*[-1,1]
        P=np.concatenate([c*a[...,None],a[...,None],v*a[...,None]],2); P=np.ascontiguousarray(P,np.float32); R=math.radians(ang); D=int(math.hypot(H,W)*2)+4; out=[]
        co,si=math.cos(R),math.sin(R); sx,sy=a.shape[1]/W,a.shape[0]/H; cx=D/2
        # output pixel -> source pixel; the foot sits in the middle of the output
        T=(co*sx,si*sx,(-cx*co-cx*si+W/2)*sx, -si*sy,co*sy,(cx*si-cx*co+H)*sy); red=max(1,int(min(sx,sy)))
        for i in range(6):
            im=Image.fromarray(P[...,i],'F')
            if red>1: im=im.resize((max(1,a.shape[1]//red),max(1,a.shape[0]//red)),Image.BOX)
            out.append(np.asarray(im.transform((D,D),Image.AFFINE,(T[0]/red,T[1]/red,T[2]/red,T[3]/red,T[4]/red,T[5]/red),Image.BILINEAR),np.float32))
        o=np.stack(out,2); al=np.clip(o[...,3],0,1); w=np.maximum(al,1e-3)[...,None]; col=o[...,:3]/w; n=o[...,4:]/w; n=np.stack([n[...,0]*co+n[...,1]*si,-n[...,0]*si+n[...,1]*co],2)+g.normal(0,tilt,2); col=col*shade*g.uniform(.86,1.10,1)*np.array([g.uniform(.94,1.08),1,g.uniform(.86,1.08)])
        s.over(int(x*s.n-cx),int((1-y)*s.n-cx),np.clip(col,0,1).astype(np.float32),al,n.astype(np.float32))
    def twig(s,P,r0,r1,col=(.24,.19,.12)):
        """a round stem through points (0..1, y up)"""
        k=2; im=Image.new('L',(s.n*k,s.n*k)); d=ImageDraw.Draw(im); P=np.asarray(P); n=len(P)
        for i in range(n-1): w=r0+(r1-r0)*i/(n-1); d.line([(P[i][0]*s.n*k,(1-P[i][1])*s.n*k),(P[i+1][0]*s.n*k,(1-P[i+1][1])*s.n*k)],fill=255,width=max(1,int(w*s.n*k*2)))
        a=np.asarray(im.resize((s.n,s.n),Image.BOX),np.float32)/255; s.over(0,0,np.ones((s.n,s.n,3),np.float32)*np.array(col,np.float32),a,np.zeros((s.n,s.n,2),np.float32),0)
def curve(a,b,bend,n=10):
    a,b=np.array(a),np.array(b); d=b-a; s=np.array([d[1],-d[0]]); t=np.linspace(0,1,n)[:,None]; return a+d*t+s*bend*np.sin(t*math.pi)
def spray(kind,seed,n=1024):
    g=np.random.default_rng(seed); S=Sheet(n)
    if kind=='jaca':
        L=leaves('jaca'); f=[(-78,.05,.52),(76,.06,.52),(-58,.13,.60),(54,.15,.62),(-36,.10,.70),(38,.13,.72),(-15,.10,.80),(17,.14,.78),(0,.18,.80),(-66,.30,.46),(63,.33,.46),(-44,.42,.44),(42,.45,.44)]; g.shuffle(f[:5]); S.twig(curve((.5,0),(.5,.62),.02),.008,.003)
        for i,(a,y,l) in enumerate(f): S.leaf(L[int(g.integers(3))],.5+g.uniform(-.01,.01),y+g.uniform(-.02,.02),a+g.uniform(-9,9),l*g.uniform(.86,1.04),.58+.42*i/(len(f)-1),g,.22)
    elif kind in('broad','beech'):
        L=leaves('island' if kind=='broad' else 'beech'); sz=(.165,.215) if kind=='broad' else (.125,.165); tw=[((.5,0),(.5+g.uniform(-.03,.03),.93),.03)]
        for i in range(7): y=.10+i*.105; e=-1 if i%2 else 1; l=.42*(1-abs(y-.42)*.9); tw.append(((.5+.01*e,y),(.5+e*l,min(.95,y+l*g.uniform(.45,.95))),e*g.uniform(.02,.14)))
        items=[]
        for i,(a,b,c) in enumerate(tw):
            P=curve(a,b,c); S.twig(P,.007 if i==0 else .0045,.002); m=15 if i==0 else 11
            for j in range(m):
                t=(j+.6)/m; q=t*(len(P)-1); k=int(q); p=P[k]+(P[min(k+1,len(P)-1)]-P[k])*(q-k); d=P[min(k+1,len(P)-1)]-P[max(0,k-1)]; h=math.degrees(math.atan2(d[0],d[1])); e=-1 if j%2 else 1
                if i==0 and t<.12: continue
                items.append((p[0],p[1],h+(e*g.uniform(28,74) if j<m-1 else g.uniform(-15,15)),g.uniform(*sz)*(1.08-.28*t)))
        o=g.permutation(len(items))
        for r,i in enumerate(o): x,y,a,l=items[i]; S.leaf(L[int(g.integers(len(L)))],x,y,a,l,.55+.45*(r/len(o))**.8,g)
    elif kind=='ivy':
        L=leaves('ivy'); items=[]
        for i in range(5):
            x=.5+(i-2)*.17+g.uniform(-.03,.03); P=curve((.5+(i-2)*.07,0),(x,g.uniform(.78,.96)),g.uniform(-.09,.09)); S.twig(P,.0045,.002,(.22,.17,.11))
            for j in range(11): t=(j+.8)/11.5; q=t*(len(P)-1); k=int(q); p=P[k]+(P[k+1]-P[k])*(q-k); items.append((p[0]+g.uniform(-.03,.03),p[1]-.03,g.uniform(-70,70),g.uniform(.125,.185)*(1.12-.45*t)))
        for r,i in enumerate(g.permutation(len(items))): x,y,a,l=items[i]; S.leaf(L[int(g.integers(len(L)))],x,y,a,l,.60+.40*(r/len(items))**.8,g)
    else:   # a flat spruce bough
        k=3; im=Image.new('RGB',(n*k,n*k)); al=Image.new('L',(n*k,n*k)); nm=Image.new('RGB',(n*k,n*k),(128,128,255)); d,da,dn=ImageDraw.Draw(im),ImageDraw.Draw(al),ImageDraw.Draw(nm); tw=[(np.array([.5,0]),np.array([.5,.97]),0)]
        for i in range(19): y=.05+i*.047; e=-1 if i%2 else 1; l=.47*(1-y)**.72*g.uniform(.82,1.08)+.03; a=math.radians(g.uniform(44,62)); o=np.array([.5,y]); tw.append((o,o+np.array([e*math.sin(a),math.cos(a)])*l,1)); 
        sub=[]
        for o,b,dep in tw[1:]:
            v=b-o; l=np.linalg.norm(v)
            for j in range(int(l/.05)):
                t=.22+.7*j/max(1,int(l/.05)); e=-1 if j%2 else 1; h=math.atan2(v[0],v[1])+e*math.radians(g.uniform(38,56)); q=l*(1-t)*.62+.02; p=o+v*t; sub.append((p,p+np.array([math.sin(h),math.cos(h)])*q,2))
        N=[]
        for o,b,dep in tw+sub:
            v=b-o; l=np.linalg.norm(v); h=math.atan2(v[0],v[1])
            for j in range(int(l/.0042)):
                t=j*.0042/l; p=o+v*t; e=-1 if j%2 else 1; an=h+e*math.radians(g.uniform(30,64)); q=g.uniform(.020,.031)*(1 if t<.94 else .75); N.append((g.random()+(.25 if dep==2 else 0),p,p+np.array([math.sin(an),math.cos(an)])*q,an,t))
            N.append((-1,o,b,None,dep))
        N.sort(key=lambda q:q[0]); P=lambda p:(p[0]*n*k,(1-p[1])*n*k)
        for z,a,b,an,t in N:
            if an is None: w=max(2,int((.0050,.0032,.0022)[t]*n*k*1.4)); d.line([P(a),P(b)],fill=(74,56,38),width=w); da.line([P(a),P(b)],fill=255,width=w)
            else: s=(.42+.50*z)*g.uniform(.80,1.15); c=(int(66*s+18*t),int(98*s+30*t),int(50*s+8*t)); w=max(2,int(.0026*n*k)); d.line([P(a),P(b)],fill=c,width=w); da.line([P(a),P(b)],fill=255,width=w); dn.line([P(a),P(b)],fill=(int(128+60*g.uniform(-1,1)),int(128+60*g.uniform(-1,1)),215),width=w)
        c=np.asarray(im,np.float32)/255; a=np.asarray(al,np.float32)/255; v=np.asarray(nm,np.float32)[...,:2]/127.5-1; f=lambda q:q.reshape(n,k,n,k,-1).mean((1,3)); a2=f(a[...,None])[...,0]; w=np.maximum(a2,1e-3)[...,None]; S.c=f(c*a[...,None])/w; S.v=f(v*a[...,None])/w; S.a=a2; return bleed(S.c,S.a,S.v)
    return bleed(S.c/np.maximum(S.a,1e-3)[...,None],S.a,S.v/np.maximum(S.a,1e-3)[...,None])
def bleed(c,a,v):
    """spread the leaf colour under the empty parts so edges never turn dark or white in the distance"""
    P=np.concatenate([c,v],2)*a[...,None]; W=a.copy(); out=np.concatenate([c,v],2)*(a>.02)[...,None]; have=(a>.02).astype(np.float32)
    for r in(2,6,18,60,200):
        q=[np.asarray(Image.fromarray(P[...,i].astype(np.float32),'F').resize((max(1,P.shape[1]//r),max(1,P.shape[0]//r)),Image.BOX).resize((P.shape[1],P.shape[0]),Image.BILINEAR)) for i in range(5)]; w=np.asarray(Image.fromarray(W.astype(np.float32),'F').resize((max(1,P.shape[1]//r),max(1,P.shape[0]//r)),Image.BOX).resize((P.shape[1],P.shape[0]),Image.BILINEAR)); k=(have<.5)&(w>.004); out[k]=(np.stack(q,2)/np.maximum(w,1e-4)[...,None])[k]; have[k]=1
    out[have<.5]=[.16,.22,.08,0,0]; return np.clip(out[...,:3],0,1),a,np.clip(out[...,3:],-1,1)
def pack(c,a,v):
    z=np.sqrt(np.clip(1-(v**2).sum(2)*.9,.05,1)); n=np.stack([v[...,0],v[...,1],z],2); n/=np.linalg.norm(n,axis=2,keepdims=True); return np.dstack([(c*255+.5).astype(np.uint8),(np.clip(a,0,1)*255+.5).astype(np.uint8)]),((n*.5+.5)*255+.5).astype(np.uint8)
TILES=[('jaca',3),('jaca',9),('broad',5),('broad',12),('beech',7),('ivy',4),('pine',8),('pine',21)]
def tile(t): return pack(*spray(*t))
PLANTS={'Fern':('fern_02','fern_02__Alpha'),'Weed':('weed_plant_02','weed_plant_02__Alpha'),'Celandine':('celandine_01','celandine_01__Alpha'),'Nettle':('nettle_plant','nettle_plant__Alpha'),'Periwinkle':('periwinkle_plant','periwinkle_plant__opacity'),'ShrubA':('shrub_04','shrub_04__Alpha'),'ShrubB':('shrub_03','shrub_03__Alpha')}
def plant(k):
    i,al=PLANTS[k]; s=1024; f=lambda p,m:np.asarray(Image.open(p).convert(m).resize((s,s),Image.LANCZOS),np.float32); c=f(M+'%s/textures/%s_diff_2k.jpg'%(i,i),'RGB')/255; a=f(A+al+'.jpg','L')/255; v=f(M+'%s/textures/%s_nor_gl_2k.jpg'%(i,i),'RGB')[...,:2]/127.5-1; return k,pack(*bleed(c,a,v))
if __name__=='__main__':
    out=sys.argv[1].rstrip('/\\')+'/'
    with ProcessPoolExecutor(8) as ex: T=list(ex.map(tile,TILES)); P=list(ex.map(plant,PLANTS))
    W=np.zeros((2048,4096,4),np.uint8); N=np.zeros((2048,4096,3),np.uint8)
    for i,(c,n) in enumerate(T): q=slice((i//4)*1024,(i//4)*1024+1024),slice((i%4)*1024,(i%4)*1024+1024); W[q]=c; N[q]=n
    Image.fromarray(W).save(out+'Sprays_A.png'); Image.fromarray(N).save(out+'Sprays_N.png')
    for k,(c,n) in P: Image.fromarray(c).save(out+k+'_A.png'); Image.fromarray(n).save(out+k+'_N.png')
    print('mean of the sprays',[tuple(int(v) for v in c[c[...,3]>128][:,:3].mean(0)) for c,n in T],'cover',[round(float((c[...,3]>100).mean()),2) for c,n in T])
    if len(sys.argv)>2: b=Image.new('RGB',(4096,2048),(120,130,150)); im=Image.fromarray(W); b.paste(im,(0,0),im); b.resize((2048,1024),Image.LANCZOS).save(sys.argv[2],quality=90)
