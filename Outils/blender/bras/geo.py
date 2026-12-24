# peau, mitaine, manche retroussée et montre -> geo.npz (repère bras gauche, mètres)
import bpy,bmesh,json,numpy as np,math
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from scipy.spatial import cKDTree
bpy.ops.wm.read_factory_settings(use_empty=True)
D=np.load('main1.npz'); X=D['X']; W=D['W']; noms=[str(n) for n in D['noms']]; F=D['F']; FT=D['FT']; VT=D['VT']; J={k:np.array(v) for k,v in json.loads(str(D['joints'])).items()}
j=lambda n:J[n+'.L']; norm=lambda v:v/np.linalg.norm(v)
H,E,EP=j('Hand_1'),j('Arm_2'),j('Arm_1'); AX=norm(H-E); nT=norm(D['nT']-AX*(D['nT']@AX)); COTE=np.cross(AX,nT)
# --- rangement des deux îlots UV
ilot=np.array([VT[[i for i in t if i>=0]].mean(0)[1]>.5 for t in FT]); uv=[]
def boite(m): a=VT[[i for t in FT[m] for i in t if i>=0]]; return a.min(0),a.max(0)
visible=np.array([(H-X[[i for i in f if i>=0]].mean(0))@AX for f in F])<.118+.034
(m0,m1),(a0,a1)=boite(~ilot),boite(ilot&visible); em=.71/(m1-m0).max(); ea=min(.265/(a1-a0)[1],.97/(a1-a0)[0]); print('bras',a1-a0,ea,em)
def place(i,bras): return (VT[i]-a0)*ea+[.01,.725] if bras else (VT[i]-m0)*em+[.005,.005]
print('px/m main',em)
def maille(X,F,U,W):
    me=bpy.data.meshes.new('m'); me.from_pydata(X.tolist(),[],F); lu=me.uv_layers.new(name='uv'); lu.data.foreach_set('uv',np.array(U,'f4').ravel())
    o=bpy.data.objects.new('m',me); bpy.context.scene.collection.objects.link(o)
    for k,n in enumerate(noms):
        g=o.vertex_groups.new(name=n)
        for v in np.nonzero(W[:,k]>1e-4)[0]: g.add([int(v)],float(W[v,k]),'REPLACE')
    return o
def eval_(o):
    dg=bpy.context.evaluated_depsgraph_get(); me=bpy.data.meshes.new_from_object(o.evaluated_get(dg),preserve_all_data_layers=True,depsgraph=dg); o2=bpy.data.objects.new('e',me); bpy.context.scene.collection.objects.link(o2)
    for n in noms:
        if n not in o2.vertex_groups: o2.vertex_groups.new(name=n)
    return o2
def sortir(me):
    n=len(me.vertices); P=np.empty(n*3); me.vertices.foreach_get('co',P); P=P.reshape(-1,3); w=np.zeros((n,len(noms)))
    for v in me.vertices:
        for g in v.groups: w[v.index,g.group]=g.weight
    w/=np.maximum(w.sum(1,keepdims=True),1e-9); me.calc_loop_triangles(); T=np.array([t.vertices[:] for t in me.loop_triangles]); L=np.array([t.loops[:] for t in me.loop_triangles])
    U=np.empty(len(me.loops)*2); me.uv_layers[0].data.foreach_get('uv',U); return P,w,T,U.reshape(-1,2)[L]
Fl=[[int(v) for v in f if v>=0] for f in F]; Ul=[place(i,b) for t,b in zip(FT,ilot) for i in t if i>=0]
peau=maille(X,Fl,Ul,W); s=peau.modifiers.new('s','SUBSURF'); s.levels=1; s.render_levels=1; s.uv_smooth='PRESERVE_BOUNDARIES'
fin=eval_(peau); Xf,Wf,Tf,Uf=sortir(fin.data)
# la torsion du poignet se répartit sur l'avant-bras (6 cm) au lieu de vriller la peau
so=(H-Xf)@AX; k=np.clip(1-so/.075,0,1)**1.6*.55*(so>0); ia,ih=noms.index('Arm_2'),noms.index('Hand_1'); d=np.maximum(0,k*(Wf[:,ia]+Wf[:,ih])-Wf[:,ih]); d=np.minimum(d,Wf[:,ia]); Wf[:,ih]+=d; Wf[:,ia]-=d
for v in fin.data.vertices:
    if d[v.index]>0: fin.vertex_groups[ih].add([v.index],float(Wf[v.index,ih]),'REPLACE'); fin.vertex_groups[ia].add([v.index],float(Wf[v.index,ia]),'REPLACE')
bvh=BVHTree.FromPolygons([Vector(p) for p in Xf],[list(map(int,t)) for t in Tf]); kd=cKDTree(Xf)
for n in('Finger_2_1','Finger_2_2','Finger_2_3','Finger_1_3','Finger_1_4','Finger_5_2'):
    q=Xf[Wf[:,noms.index(n)]>.9]; c=q-q.mean(0); u=np.linalg.svd(c,full_matrices=False)[2][0]; print(n,'rayon mm',(np.linalg.norm(c-np.outer(c@u,u),axis=1).mean()*1000).round(1))
# --- mitaine : découpes nettes par plans
COUPES=[]  # (point,axe,noms d'os du doigt)
for f in '2345': a,b=j('Finger_%s_1'%f),j('Finger_%s_2'%f); COUPES.append((a+(b-a)*.80,norm(b-a),['Finger_%s_%d'%(f,k) for k in(1,2,3)]))
a,b=j('Finger_1_3'),j('Finger_1_4'); COUPES.append((a+(b-a)*.42,norm(b-a),['Finger_1_3','Finger_1_4']))
POIG=H-AX*.040; COUPES.append((POIG,-AX,None))
bm=bmesh.new(); bm.from_mesh(fin.data); dl=bm.verts.layers.deform.verify()
def dans(f,ks,s=.45): return all(sum(v[dl].get(k,0) for k in ks)>s for v in f.verts)
for p,a,ns in COUPES:
    ks=[noms.index(n) for n in ns] if ns else None
    fs=[f for f in bm.faces if (dans(f,ks) if ks else True)]
    if ks: # tout le doigt, et sa base
        geom=list({v for f in fs for v in f.verts}|{e for f in fs for e in f.edges})+fs
        r=bmesh.ops.bisect_plane(bm,geom=geom,plane_co=p,plane_no=a,dist=1e-6)
        sup=[f for f in bm.faces if dans(f,ks,.4) and (f.calc_center_median()-Vector(p)).dot(Vector(a))>0]
    else:
        bmesh.ops.bisect_plane(bm,geom=bm.verts[:]+bm.edges[:]+bm.faces[:],plane_co=p,plane_no=a,dist=1e-6)
        sup=[f for f in bm.faces if (f.calc_center_median()-Vector(p)).dot(Vector(a))>0]
    bmesh.ops.delete(bm,geom=sup,context='FACES')
bm.normal_update()
bord={v for e in bm.edges if e.is_boundary for v in e.verts}; P=np.array([v.co for v in bm.verts]); bm.verts.index_update()
db=cKDTree(np.array([v.co for v in bord])).query(P)[0]
jm=[j('Finger_%d_1'%f) for f in(2,3,4,5)]
for v in bm.verts:
    p=np.array(v.co); n=np.array(v.normal); e=.0016+.0007*math.exp(-(db[v.index]/.004)**2)
    dors=n@D['nT']
    if dors>.2:   # coque moulée sur les jointures
        for q in jm:
            r=p-q; r=r-D['nT']*(r@D['nT']); e+=.0022*math.exp(-(np.linalg.norm(r)/.0085)**2)*min(1,(dors-.2)*2)
    v.co=Vector(p+n*e)
be=[e for e in bm.edges if e.is_boundary]; r=bmesh.ops.extrude_edge_only(bm,edges=be); nv=[v for v in r['geom'] if isinstance(v,bmesh.types.BMVert)]
bm.normal_update(); pn={v:np.array(v.co) for v in nv}
for v in nv:
    loc,n,_,_=bvh.find_nearest(v.co); c=np.array(loc)-np.array(n)*.0008
    k=min(COUPES,key=lambda q:np.linalg.norm(q[0]-c)); v.co=Vector(c-k[1]*.0015)
mg=bpy.data.meshes.new('g'); bm.to_mesh(mg); og=bpy.data.objects.new('g',mg); bpy.context.scene.collection.objects.link(og)
for n in noms: og.vertex_groups.new(name=n)
G=sortir(mg)
# --- manche : tube autour du bras, bord retroussé trois fois
rng=np.random.default_rng(7)
from scipy.ndimage import map_coordinates
vol=rng.random((32,32,32))
def bruit(p): return map_coordinates(vol,np.asarray(p,float).reshape(-1,3).T%32,order=1,mode='grid-wrap').reshape(np.asarray(p).shape[:-1])
Lg=np.linalg.norm(H-E); L2=np.linalg.norm(E-EP); AX2=norm(E-EP)
def centre(s): # s : distance au poignet
    k=np.clip((s-Lg+.05)/.10,0,1); k=k*k*(3-2*k); a=H-AX*s; b=E-AX2*(s-Lg); return a*(1-k)+b*k, norm(AX*(1-k)+AX2*k)
N=72; th=np.linspace(0,2*np.pi,N+1); DEB=.118
prof=[(DEB+.030,.0022),(DEB+.012,.0025),(DEB+.0035,.0030),(DEB+.0008,.0042),(DEB,.0060),(DEB+.0012,.0080),(DEB+.004,.0094),(DEB+.009,.0101),(DEB+.015,.0104),(DEB+.0205,.0104),(DEB+.0228,.0111),(DEB+.0245,.0124),(DEB+.028,.0130),(DEB+.034,.0131),(DEB+.041,.0128),(DEB+.046,.0122),(DEB+.049,.0108),(DEB+.050,.0090),(DEB+.0495,.0072)]
s=DEB+.052
while s<Lg+.27: prof.append((s,.0065)); s+=.0042
SV=[];SU=[]; abs_=0; prec=None
for i,(s,ep) in enumerate(prof):
    ligne=[]
    for t in th:
        ss=s+(.004*math.sin(t+1)+.0025*math.sin(2*t+.5)+.0012*math.sin(5*t))*(1 if s<DEB+.06 else max(0,1-(s-DEB-.06)/.05)); c,ax=centre(ss); n0=norm(nT-ax*(nT@ax)); d=n0*math.cos(t)+np.cross(ax,n0)*math.sin(t)
        h=bvh.ray_cast(Vector(c),Vector(d),.12); r=(h[3] if h[0] else .045)
        q=c+d*r; e=ep
        if i>=len(prof)-1-10000 and s>DEB+.051:
            k=min(1,(s-DEB-.05)/.03); st=t+ (s*9)  # plis en biais
            a=abs(bruit([math.cos(t)*1.6+9,math.sin(t)*1.6+3,s*62+math.sin(t*2)*1.1])*2-1); b=bruit([math.cos(st)*2.1+20,math.sin(st)*2.1+5,s*24+2])
            cd=math.exp(-((s-Lg)/.06)**2); e+=k*(.0062*(1-a)**2*(.55+.9*cd)+.0055*b+.003*cd)
        else: e+=.0016*(bruit([math.cos(t)*2+4,math.sin(t)*2+8,s*30])-.5)+(.0010*(1-abs(bruit([math.cos(t)*5+1,math.sin(t)*5+7,s*12])*2-1))**3 if ep>.008 else 0)
        ligne.append(c+d*(r+e))
    ligne=np.array(ligne); ligne[-1]=ligne[0]
    if prec is not None: abs_+=np.linalg.norm(ligne-prec,axis=1).mean()
    prec=ligne; SV.append(ligne); SU.append(np.c_[th/(2*np.pi),np.full(N+1,abs_)])
SV=np.array(SV); SU=np.array(SU); LONG=abs_; print('manche longueur',LONG,'tour',np.linalg.norm(np.diff(SV[30],axis=0),axis=1).sum())
SU[...,1]=.005+SU[...,1]/LONG*.99; SU[...,0]=.002+SU[...,0]*.996
# léger lissage sur les parties libres
n0=20
for _ in range(1):
    a=SV.copy(); SV[n0:-1]=.5*a[n0:-1]+.125*(a[n0-1:-2]+a[n0+1:])+.125*(np.roll(a[:,:-1],1,1)[n0:-1][:,list(range(N))+[0]]+np.roll(a[:,:-1],-1,1)[n0:-1][:,list(range(N))+[0]])
R=len(SV); P=SV.reshape(-1,3); U=SU.reshape(-1,2); T=[]
for i in range(R-1):
    for k in range(N): a=i*(N+1)+k; T+=[(a,a+1,a+N+2),(a,a+N+2,a+N+1)]
T=np.array(T)[:,::-1]; dd,ii=kd.query(P,k=12); ww=(Wf[ii]*(1/(dd+.004))[...,None]).sum(1); ww/=ww.sum(1,keepdims=True)
S=(P,ww,T,U[T])
# --- montre (poignet gauche)
MP=[];MU=[];MT=[]
def anneau(profil,u0,v0,du,dv,n=48,fermé=True):
    b=sum(map(len,MP)); 
    for i,(a,e) in enumerate(profil):
        for k in range(n+1):
            t=2*np.pi*k/n; c,ax=centre(.070+a); n_=norm(nT-ax*(nT@ax)); d=n_*math.cos(t)+np.cross(ax,n_)*math.sin(t); h=bvh.ray_cast(Vector(c),Vector(d),.12); MP.append([c+d*(h[3]+e)]); MU.append([[u0+du*k/n,v0+dv*i/(len(profil)-1)]])
    for i in range(len(profil)-1):
        for k in range(n): q=b+i*(n+1)+k; MT.extend([(q,q+1,q+n+2),(q,q+n+2,q+n+1)])
anneau([(-.0100,.0004),(-.0103,.0020),(-.0090,.0030),(0,.0032),(.0090,.0030),(.0103,.0020),(.0100,.0004)],.01,.52,.98,.46)
c,ax=centre(.070); n_=norm(nT-ax*(nT@ax)); lat=np.cross(ax,n_); h=bvh.ray_cast(Vector(c),Vector(n_),.12)[3]; base=c+n_*(h+.0018)
def tour(profil,uvf,n=56):
    b=sum(map(len,MP))
    for i,(r,z) in enumerate(profil):
        for k in range(n+1): t=2*np.pi*k/n; MP.append([base+(ax*math.cos(t)+lat*math.sin(t))*r+n_*z]); MU.append([uvf(i,r,t)])
    for i in range(len(profil)-1):
        for k in range(n): q=b+i*(n+1)+k; MT.extend([(q,q+1,q+n+2),(q,q+n+2,q+n+1)])
bp=[(.0195,-.001),(.0212,.0008),(.0215,.0060),(.0208,.0074),(.0200,.0078),(.0198,.0096),(.0190,.0102),(.0172,.0102),(.0166,.0092)]
tour(bp,lambda i,r,t:[.52+.46*(t/2/np.pi),.02+.44*i/(len(bp)-1)])
tour([(.0166,.0092),(.0100,.0093),(.00001,.0093)],lambda i,r,t:[.25+.24*(r/.0166)*math.cos(t),.25-.24*(r/.0166)*math.sin(t)])
MP=np.array(MP)[:,0]; MU=np.array(MU)[:,0]; MT=np.array(MT); wm=np.zeros((len(MP),len(noms))); wm[:,noms.index('Arm_2')]=1
# faces tournées vers l'extérieur (bracelet : vers le dehors du bras ; boîtier et cadran : vers le haut ou loin de son axe)
mc=MP[MT].mean(1); mf=np.cross(MP[MT[:,1]]-MP[MT[:,0]],MP[MT[:,2]]-MP[MT[:,0]]); nb=7*49; br=MT[:,0]<nb; ca=np.array([centre(.070)[0]]*len(MT)); d1=mc-ca; d1-=np.outer(d1@ax,ax); d2=mc-base; d2=d2+0; d2-=np.outer(d2@n_,n_)*.0; ref=np.where(br[:,None],d1,d2-n_*.0)
inv=(mf*ref).sum(1)<0
MT[inv]=MT[inv][:,::-1]
M=(MP,wm,MT,MU[MT])
# --- peau : on retire ce qui est caché
c=Xf[Tf].mean(1); cache=np.zeros(len(Tf),bool); main=np.ones(len(Tf),bool)
for p,a,ns in COUPES: 
    cote=(c-p)@a
    if ns is None: main&=cote<-.006
    else: main&=~((Wf[Tf][:,:,[noms.index(n) for n in ns]].sum(2).mean(1)>.4)&(cote>-.006))
sm=(H-c)@AX; cache=main|(sm>DEB+.022); Pk=(Xf,Wf,Tf[~cache],Uf[~cache]); vu=sm<DEB+.03; tout=(Xf,Wf,Tf[vu],Uf[vu])
np.savez('geo.npz',noms=np.array(noms),nT=nT,dT=D['nT'],AX=AX,COTE=COTE,H=H,E=E,EP=EP,DEB=DEB,LONG=LONG,em=em,ea=ea,coupes=np.array([np.r_[p,a] for p,a,_ in COUPES]),joints=D['joints'],
  **{n+k:v for n,q in(('peau',Pk),('tout',tout),('gant',G),('manche',S),('montre',M)) for k,v in zip('PWTU',q)})
for n,q in(('peau',Pk),('gant',G),('manche',S),('montre',M)): print(n,len(q[2]),'triangles')
