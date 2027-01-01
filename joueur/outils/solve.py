from armes import *
from scipy.spatial import cKDTree
from scipy.optimize import least_squares
class Champ:
    """distance non signée à la surface, sur une grille"""
    def __init__(s,ar,lo,hi,pas=0.002,exclu=None):
        s.lo=np.array(lo,float);s.pas=pas; import hashlib; fc='/tmp/claude-0/s/856564966519/scratchpad/ch_%s.npy'%hashlib.md5(repr((ar.n,lo,hi,pas,exclu is None)).encode()).hexdigest()
        if os.path.exists(fc): s.g=np.load(fc); return
        n=np.ceil((np.array(hi)-lo)/pas).astype(int)+1; t=ar.tri.reshape(-1,3,3)
        k=(t.min(1)<np.array(hi)+.03).all(1)&(t.max(1)>s.lo-.03).all(1)
        if exclu is not None: k&=~exclu(t.mean(1))
        t=t[k]; L=np.linalg.norm(t[:,[1,2,0]]-t,axis=2).max(1); pts=[t.reshape(-1,3)]
        for nb in (2,4,8,16,32,64):
            m=t[(L>nb/2*0.0024)&((L<=nb*0.0024)|(nb==64))]
            if len(m)==0: continue
            u=[(i/nb,j/nb) for i in range(nb+1) for j in range(nb+1-i)]; u=np.array(u); b=np.c_[1-u.sum(1),u]; pts.append(np.einsum("kb,tbc->tkc",b,m).reshape(-1,3))
        P=np.unique((np.vstack(pts)/0.001).round(),axis=0)*0.001; P=P[((P>s.lo-.03)&(P<np.array(hi)+.03)).all(1)]
        g=np.stack(np.meshgrid(*[s.lo[i]+np.arange(n[i])*pas for i in range(3)],indexing="ij"),-1); s.g=cKDTree(P).query(g.reshape(-1,3),workers=4)[0].reshape(n).astype(np.float32); np.save(fc,s.g)
    def __call__(s,p):
        q=(np.asarray(p)-s.lo)/s.pas; q=np.clip(q,0,np.array(s.g.shape)-1.001); i=q.astype(int); f=q-i; r=0
        for a in (0,1):
            for b in (0,1):
                for c in (0,1): r=r+s.g[i[:,0]+a,i[:,1]+b,i[:,2]+c]*(f[:,0] if a else 1-f[:,0])*(f[:,1] if b else 1-f[:,1])*(f[:,2] if c else 1-f[:,2])
        return r
PR=0.0135
def resous(m,ch,T0,cib={},contact=(2,3,4),pouce=None,indexlibre=False,fl0=None,po0=None,autres=None,avb=None,n=60,wpaume=1.0,libre=1.0,verb=True,contactpouce=1,tol=.0008,sans=()):
    """cib={doigt:point visé par la pulpe}; pouce=point visé; autres=boules [x,y,z,r] de l'autre main ; avb=direction souhaitée de l'avant-bras (coude->poignet)"""
    fl0=np.array(fl0 if fl0 is not None else [[30,45,20]]+[[50,60,35]]*3,float); po0=np.array(po0 if po0 is not None else [0,0,0,10,20,15],float); x0=np.r_[np.zeros(6),fl0.ravel(),np.zeros(4),po0]
    def dec(x):
        T=T0.copy(); T[:3,:3]=T0[:3,:3]@Ro.from_rotvec(np.radians(x[3:6]*10)).as_matrix(); T[:3,3]=T0[:3,3]+x[:3]*0.01; return T,x[6:18].reshape(4,3),x[18:22],x[22:28]
    lateral={i:[BR.T[k[0]] for k in [m.d[i]]][0] for i in range(1,5)}
    def res(x):
        T,fl,ec,po=dec(x); M=m.pose(T,fl,po,ec); r=[]; P=[];R=[]
        for i in range(1,5):
            for j,nn in enumerate(m.d[i]): P.append(m.capsules(M,nn,(0.3,0.65,1.0) if j==0 else (0.0,0.35,0.7,1.0))); R.append(np.full(len(P[-1]),m.ray[nn]))
        for nn in m.pc[1:]: P.append(m.capsules(M,nn,(0.1,0.5,1.0))); R.append(np.full(3,m.ray[nn]*(0.85 if nn==m.pc[1] else 1)))
        nd=len(P); W=T[:3,3]
        for i in range(1,5):
            K=M[m.d[i][0]][:3,3]; P.append(np.array([W+(K-W)*u for u in (0.3,.45,.6,.75,.9)])); R.append(np.full(5,PR))
        A=np.vstack(P); B=np.concatenate(R); g=(ch(A)-B)*1000
        if autres is not None: ga=((np.linalg.norm(A[:,None]-autres[None,:,:3],axis=2)-autres[None,:,3]).min(1)-B)*1000; r.append(2*np.minimum(ga+1.0,0)); g0=g; g=np.minimum(g,ga)
        r.append(3*np.minimum((g0 if autres is not None else g)+tol*1000,0))
        k=0; dep=[]
        for q in P: dep.append(k); k+=len(q)
        e=0
        for i in range(1,5):
            for j in range(3):
                a=dep[e]; b=a+len(P[e]); e+=1
                if i in contact: v=g[a:b].min(); r.append([ (0.8 if j else .4)*np.clip(v,-1,25)])
                else: r.append([0])
        pg=g[dep[nd]:]; r.append([wpaume*np.clip(pg.min(),-1,30), 0.5*wpaume*np.clip(np.sort(pg)[4],-1,30)])
        if pouce is not None:
            nn=m.pc[3]; p=(M[nn]@np.r_[m.dec[nn]+[0,.6*m.lon[nn],0],1])[:3]; r.append((p-pouce)*1000*.6); 
            if contactpouce: r.append([.6*np.clip(g[dep[14]:dep[15]].min(),-1,20)])
        for i,c in cib.items():
            nn=m.d[i][2]; p=(M[nn]@np.r_[m.dec[nn]+[0,.6*m.lon[nn],0],1])[:3]; r.append((p-c)*1000*1.2)
        r.append(libre*.35*x[:3]*3); r.append(libre*.5*x[3:6]*2)
        r.append(.06*(fl[:,2]-.6*fl[:,1])); r.append(.03*(fl[:,1]-1.1*fl[:,0])); r.append(.35*np.asarray(ec)); r.append(.6*np.minimum(fl,0).ravel()); r.append(.6*np.maximum(fl-np.array([88,105,65]),0).ravel())
        r.append(.12*np.diff(fl[1:],axis=0).ravel()); r.append([.07,.09,.05]*po[:3]); r.append(.04*(po[3:]-[8,20,15])); r.append(.8*np.minimum(po[3:]+6,0)); r.append(.8*np.maximum(po[3:]-[40,60,65],0)); r.append(.5*np.maximum(np.abs(po[:3])-[30,32,52],0))
        if avb is not None: a=nz(avb); f=T[:3,:3]@m.f; b=T[:3,:3]@m.bk; an=np.degrees(np.arccos(np.clip(f@a,-1,1))); r.append([.18*max(0,an-28)])
        return np.concatenate([np.ravel(z) for z in r]).astype(float)
    r=least_squares(res,x0,method="trf",diff_step=1e-3,x_scale=np.r_[np.full(6,.3),np.full(22,12.)],max_nfev=n); T,fl,ec,po=dec(r.x); M=m.pose(T,fl,po,ec)
    s_=dict(cout=r.cost)
    if verb: print(m.suf,"coût",round(r.cost,1),"dT cm",r.x[:3].round(2),"rot°",(r.x[3:6]*10).round(0),"\n doigts",fl.round(0).tolist(),"écart",np.round(ec),"pouce",po.round(0), "avant-bras",None if avb is None else round(float(np.degrees(np.arccos((T[:3,:3]@m.f)@nz(avb))))))
    return dict(cout=r.cost,T=T,fl=fl,ec=ec,po=po,M=M,r=dict(m.r))
def bilan(m,s,ch):
    M=s["M"]; o=[]
    for i in range(1,5): o.append([round(float((ch(m.capsules(M,n))-m.ray[n]).min()*1000),1) for n in m.d[i]])
    print("  jeu (mm) index..auriculaire",o,"pouce",[round(float((ch(m.capsules(M,n))-m.ray[n]).min()*1000),1) for n in m.pc[1:]])

def meilleur(m,ch,Ts,cib,pouce,p0s,**k):
    b=None
    for T in Ts:
        for p0 in p0s:
            d=resous(m,ch,T,cib,pouce=pouce,po0=p0,verb=False,**k)
            if b is None or d["cout"]<b["cout"]: b=d
    M=b["M"]; n=m.pc[3]; px=(M[n]@np.r_[m.dec[n]+[0,.6*m.lon[n],0],1])[:3]
    av=k.get("avb"); print(m.suf,"coût",round(b["cout"],1),"doigts",b["fl"].round().tolist(),"écarts",b["ec"].round().tolist(),"pouce",b["po"].round().tolist(),"err pouce mm",None if pouce is None else round(np.linalg.norm(px-pouce)*1000,1),"poignet°",None if av is None else round(float(np.degrees(np.arccos((b["T"][:3,:3]@m.f)@nz(av)))))); bilan(m,b,ch); return b
