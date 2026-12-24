import sys; sys.path.insert(0,'/tmp/claude-0/s/856564966519/scratchpad/mha')
from vue import *
from scipy import ndimage as nd
import uuid
m=lire('Object_11_1.asset'); P=m['ch'][0];N=m['ch'][1];T=m['ch'][2];U=m['ch'][4];W=m['ch'][12];B=m['ch'][13]
def tri(q): a,c,v=m['subs'][q]; return (m['I'][a//m['bs']:a//m['bs']+c]+v).reshape(-1,3).astype(int)
H=tri(2); h=P[np.unique(H)]
# os de la tete / du cou : ceux qui portent le crane et la gorge
def os_de(z0,z1):
    i=np.unique(H); i=i[(P[i,2]>z0)&(P[i,2]<z1)]; c=np.zeros(200)
    for k in range(4): np.add.at(c,B[i,k].astype(int),W[i,k])
    return int(c.argmax())
TETE,COU=os_de(1400,1600),os_de(900,1085)
print('tete',TETE,'cou',COU,'crane',h.min(0),h.max(0))
A,Bv,C=P[H[:,0]],P[H[:,1]],P[H[:,2]]
def rayon(o,d,exclure=None):
    """distance de sortie de la tete depuis o (n,3) vers d (n,3)"""
    r=np.zeros(len(o)); e1,e2=Bv-A,C-A
    for k in range(len(o)):
        p=np.cross(d[k],e2); det=(e1*p).sum(1); ok=abs(det)>1e-9; inv=np.where(ok,1/np.where(ok,det,1),0)
        s=o[k]-A; u=(s*p).sum(1)*inv; q=np.cross(s,e1); v=(q*d[k]).sum(1)*inv; t=(e2*q).sum(1)*inv
        ok&=(u>=0)&(v>=0)&(u+v<=1)&(t>0); r[k]=t[ok].max() if ok.any() else np.nan
    return r
haut=h[:,2].max(); cx=(h[h[:,2]>1350][:,0].min()+h[h[:,2]>1350][:,0].max())/2; print('haut',haut,'cx',cx)
def grille(X,ferme=False):
    """X (lignes, colonnes, 3) fermee en colonnes -> sommets, normales, tangentes, uv, triangles"""
    a,b=X.shape[:2]; Y=np.concatenate([X,X[:,:1]],1); dv=np.gradient(Y,axis=0); Z=np.concatenate([Y[:,-2:-1],Y,Y[:,1:2]],1); du=(Z[:,2:]-Z[:,:-2])/2
    n=np.cross(du,dv); n/=np.linalg.norm(n,axis=2,keepdims=True)+1e-9
    return Y,n,du/(np.linalg.norm(du,axis=2,keepdims=True)+1e-9)
NC=56
az=np.linspace(0,2*np.pi,NC,endpoint=False); dirh=np.stack([-np.cos(az),np.sin(az),0*az],1)   # 0 = visage (-x)
def bord(d): return 1352-(d[:,0]+1)*30          # hauteur du bord : front -> nuque
def bonnet():
    c=np.array([cx,0,1375.]); L=[]
    bz=bord(dirh)
    # rayon horizontal du crane au bord, sans les oreilles
    def rh(z):
        o=np.tile([cx,0,0.],(NC,1)); o[:,2]=z; r=rayon(o,dirh); return r
    base=np.nanmin([rh(bz+18),rh(bz+40)],0)+4; base=nd.gaussian_filter1d(base,1.2,mode='wrap')
    prof=[(0,10),(-3,30),(12,40),(50,42),(88,38),(100,27),(97,22)]     # revers (hauteur, epaisseur)
    for dz,e in prof:
        p=np.tile([cx,0,0.],(NC,1))+dirh*(base+e)[:,None]; p[:,2]=bz+dz; L.append(p)
    # calotte : du revers au sommet
    y0=bz+97; som=haut+58
    for t in np.linspace(.08,1,14):
        a=t*np.pi/2; r=(base+22)*np.cos(a)**.62 if t<1 else 0*base+.5
        p=np.tile([cx,0,0.],(NC,1))+dirh*r[:,None]; p[:,2]=y0+(som-y0)*np.sin(a)**1.0
        p[:,0]+=34*t**2          # retombe vers l'arriere
        p[:,2]+=5*np.sin(az*5+t*4)*np.sin(np.pi*t); L.append(p)
    return np.array(L)
def foulard():
    L=[]; zs=np.linspace(0,1,17)
    top=1236-(dirh[:,0]+1)*48; bas=1040+(dirh[:,0]+1)*28
    for t in zs:
        z=bas+(top-bas)*t; o=np.tile([cx,0,0.],(NC,1)); o[:,2]=np.maximum(z,1062); r=rayon(o,dirh); r=np.where(np.isnan(r),np.nanmedian(r),r)
        o[:,2]=np.maximum(z+22,1062); r=np.fmax(r,rayon(o,dirh)); r=nd.maximum_filter1d(r,3,mode='wrap'); r=nd.gaussian_filter1d(r,1.6,mode='wrap')
        e=20+16*np.sin(np.pi*min(1,t*1.15+.05))-16*(1-t)**3+(8*np.sin(t*19+az*1.0)*(1-t*.6)+4*np.sin(az*7+t*9)*(1-t))*min(1,t*3.5)+20*np.exp(-(np.minimum(az,2*np.pi-az)/.3)**2)*t
        p=np.tile([cx,0,0.],(NC,1))+dirh*(r+e)[:,None]; p[:,2]=z; L.append(p)
    p=L[-1].copy(); r=np.linalg.norm(p[:,:2]-[cx,0],axis=1,keepdims=True); q=p.copy(); q[:,:2]=[cx,0]+(p[:,:2]-[cx,0])*(r-17)/r; q[:,2]-=2; L.append(q); q=q.copy(); q[:,2]-=26; L.append(q)
    return np.array(L)
CO=np.concatenate([tri(3),tri(4)])
from scipy.sparse import coo_matrix; from scipy.sparse.csgraph import connected_components
_,uu=np.unique(P.round(1),axis=0,return_inverse=True); uu=uu.ravel(); tt=uu[CO]
_,lab=connected_components(coo_matrix((np.ones(len(tt)*2),(np.r_[tt[:,0],tt[:,1]],np.r_[tt[:,1],tt[:,2]])),shape=(uu.max()+1,)*2),False); lab=lab[tt[:,0]]
bas=lab==lab[P[CO][:,:,2].min(1).argmin()]          # pantalon et bottes : la piece qui touche le sol
sub=[CO[~bas],CO[bas],tri(5),H]; V=[P,];NN=[N];TT=[T];UU=[U];WW=[W];BB=[B]; base=len(P)
for X,rep,zone in((bonnet(),(7,2.6),'b'),(foulard(),(6,2.2),'f')):
    Y,n,t=grille(X); a,b=Y.shape[:2]; c=np.array([cx,0,1300.])
    if ((Y-c)*n).sum()<0: n=-n
    long=np.concatenate([[0],np.cumsum(np.linalg.norm(np.diff(Y,axis=0),axis=2).mean(1))]); long/=long[-1]
    uv=np.stack(np.broadcast_arrays(np.linspace(0,rep[0],b)[None],(long*rep[1])[:,None]),2)
    i=(np.arange(a-1)[:,None]*b+np.arange(b-1)[None]).ravel(); F=np.concatenate([np.stack([i,i+1,i+b],1),np.stack([i+1,i+b+1,i+b],1)])
    v=Y.reshape(-1,3); nn=n.reshape(-1,3); fn=np.cross(v[F[:,1]]-v[F[:,0]],v[F[:,2]]-v[F[:,0]])
    if (fn*nn[F].mean(1)).sum()<0: F=F[:,[0,2,1]]
    w=np.zeros((len(v),4)); bi=np.zeros((len(v),4)); k=np.clip((v[:,2]-1040)/130,0,1) if zone=='f' else np.ones(len(v)); w[:,0]=k; w[:,1]=1-k; bi[:,0]=TETE; bi[:,1]=COU
    V.append(v);NN.append(nn);TT.append(np.concatenate([t.reshape(-1,3),np.ones((len(v),1))],1));UU.append(uv.reshape(-1,2));WW.append(w);BB.append(bi); sub.append(F+base); base+=len(v)
V,NN,TT,UU,WW,BB=[np.concatenate(x) for x in(V,NN,TT,UU,WW,BB)]
util=np.unique(np.concatenate([s.ravel() for s in sub])); nou=np.full(len(V),-1); nou[util]=np.arange(len(util))
V,NN,TT,UU,WW,BB=[x[util] for x in(V,NN,TT,UU,WW,BB)]; sub=[nou[s] for s in sub]; n=len(V); assert n<65536
# ---- ecriture
s0=np.concatenate([V,NN,TT],1).astype('<f4').tobytes(); s1=UU.astype('<f4').tobytes(); s2=np.zeros(n,[('w','<f4',4),('b','<u4',4)]); s2['w']=WW; s2['b']=BB; s2=s2.tobytes()
pad=lambda b:b+b'\0'*(-len(b)%16); data=pad(s0)+pad(s1)+s2
s=m['s']; I=np.concatenate([x.ravel() for x in sub]).astype('<u2'); bl='';fb=0
for x in sub:
    p=V[np.unique(x)]; c=(p.min(0)+p.max(0))/2; e=(p.max(0)-p.min(0))/2; vv=np.unique(x)
    f=lambda q:'{x: %.5g, y: %.5g, z: %.5g}'%tuple(q)
    bl+=f"""  - serializedVersion: 2
    firstByte: {fb}
    indexCount: {x.size}
    topology: 0
    baseVertex: 0
    firstVertex: {vv.min()}
    vertexCount: {vv.max()-vv.min()+1}
    localAABB:
      m_Center: {f(c)}
      m_Extent: {f(e)}
"""; fb+=x.size*2
s=re.sub(r'(  m_SubMeshes:\n).*?(?=  m_Shapes:)',lambda k:k.group(1)+bl,s,flags=re.S)
s=re.sub(r'm_IndexBuffer: [0-9a-f]*','m_IndexBuffer: '+I.tobytes().hex(),s); s=re.sub(r'm_VertexCount: \d+','m_VertexCount: %d'%n,s,1)
s=re.sub(r'm_DataSize: \d+','m_DataSize: %d'%len(data),s,1); s=re.sub(r'_typelessdata: [0-9a-f]*','_typelessdata: '+data.hex(),s); s=re.sub(r'm_Name: Object_11\b','m_Name: Soldat_Garde_civil',s,1)
open(D+'Soldat_Garde_civil.asset','w').write(s); print(n,'sommets',[len(x) for x in sub])
