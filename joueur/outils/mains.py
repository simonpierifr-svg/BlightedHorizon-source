# Cinématique des mains : pose de liaison, charnières, fermeture des doigts sur le vrai maillage de l'arme.
from noyau import *
from scipy.spatial.transform import Rotation as Ro
from scipy.optimize import minimize
BR=G("Bras"); SK=BR.g["skins"][0]; IB=BR.acc(SK["inverseBindMatrices"]).reshape(-1,4,4).transpose(0,2,1); JI={j:k for k,j in enumerate(SK["joints"])}
LIE={j:np.linalg.inv(IB[k]) for j,k in JI.items()}
def noeud(pre): 
    return [i for i,n in enumerate(BR.noms) if n and n.startswith(pre) and "_end" not in n][0]
MAXB=[78,100,62]; EVENT=[0,4,0,-3,-7]
IDLE=BR.anim("idle",0.0)[0]
class Main:
    def __init__(s,suf):
        s.suf=suf; s.sg=1 if suf==".R" else -1
        s.ep,s.co,s.po=[noeud(x+suf) for x in ("Arm_1","Arm_2","Hand_1")]; s.h2=noeud("Hand_2"+suf)
        s.pc=[noeud(f"Finger_1_{j}{suf}") for j in (1,2,3,4)]; s.d=[None]+[[noeud(f"Finger_{i}_{j}{suf}") for j in (1,2,3)] for i in (2,3,4,5)]
        W=LIE; O=W[s.po][:3,3]; ix=W[s.d[1][0]][:3,3]; au=W[s.d[4][0]][:3,3]
        f=nz((ix+au)/2-O); ax=nz(ix-au); bk=-s.sg*nz(np.cross(ax,f)); ax=nz(np.cross(f,bk))*s.sg*-1; ax=ax if ax@(ix-au)>0 else -ax
        Rp=W[s.po][:3,:3]; s.f,s.ax,s.bk=[Rp.T@v for v in (f,ax,bk)]   # repère de la main dans l'os du poignet
        s.loc={}  # rotations locales par défaut (main ouverte)
        for n in LIE:
            p=BR.par[n]; s.loc[n]=(LIE[p][:3,:3].T@LIE[n][:3,:3]) if p in LIE else None
        s.droit={};s.char={};s.lat={}
        for i in range(1,5):
            fi=axe(bk,-s.sg*EVENT[i]*-1)@f; h=nz(np.cross(bk,fi)); par=W[BR.par[s.d[i][0]]][:3,:3]; s.lat[i]=par.T@bk
            for n in s.d[i]:
                q=W[n][:3,:3]; v=q[:,1]; c=np.cross(v,fi); a=np.degrees(np.arctan2(np.linalg.norm(c),v@fi)); nn=(axe(c,a)@q) if a>1e-3 else q
                s.droit[n]=par.T@nn; s.char[n]=par.T@h; par=nn
        # pouce : axes de flexion mesurés entre la main ouverte et le poing de l'animation
        s.ph={}
        for n in s.pc[1:]:
            r=Ro.from_matrix(s.loc[n].T@qmat(IDLE[n])).as_rotvec(); s.ph[n]=nz(r)
        n=s.pc[0]; par=W[s.po][:3,:3]; s.p1a=par.T@f; s.p1b=par.T@bk; s.p1c=par.T@ax
        # points de peau de chaque os (repère de l'os)
        s.pts={}
        for p in BR.prims[2:4]:
            j=p["JOINTS_0"].astype(int); w=p["WEIGHTS_0"].astype(float); u=np.unique(p["idx"]); k=w.argmax(1)
            for n in [s.po,s.h2]+s.pc+sum(s.d[1:],[]):
                m=[x for x in u if j[x,k[x]]==JI[n]]
                if m: s.pts.setdefault(n,[]).append((np.c_[p["POSITION"][m],np.ones(len(m))]@IB[JI[n]].T)[:,:3])
        s.pts={n:np.vstack(v) for n,v in s.pts.items()}
        # axe et rayon de chaque phalange
        s.lon={}; s.ray={}; s.dec={}
        for ch in [s.pc]+s.d[1:]:
            for k,n in enumerate(ch):
                q=s.pts[n]; L0=np.linalg.norm(BR.T[ch[k+1]]) if k+1<len(ch) else q[:,1].max()-0.007
                m=q[(q[:,1]>0.15*L0)&(q[:,1]<0.95*L0)]; m=m if len(m)>5 else q; c=np.array([(m[:,0].min()+m[:,0].max())/2,0,(m[:,2].min()+m[:,2].max())/2]); s.dec[n]=c; s.lon[n]=L0; s.ray[n]=np.median(np.hypot(m[:,0]-c[0],m[:,2]-c[2]))
    def pose(s,T,fl,po,ec=None):
        """T: 4x4 du poignet ; fl: 4x3 degrés ; po: [torsion, écart, flex1, flex2, flex3, flex4] ; renvoie matrices monde des os de la main"""
        M={s.po:T}; ec=ec if ec is not None else [0]*4
        def add(n,R): M[n]=M[BR.par[n]]@trs(BR.T[n],[0,0,0,1],[1,1,1])@np.block([[R,np.zeros((3,1))],[np.zeros((1,3)),1]])
        add(s.h2,s.loc[s.h2]); s.r={s.h2:s.loc[s.h2]}
        for i in range(1,5):
            for j,n in enumerate(s.d[i]):
                R=axe(s.char[n],fl[i-1][j])@s.droit[n]
                if j==0: R=axe(s.lat[i],s.sg*ec[i-1])@R
                add(n,R); s.r[n]=R
        n=s.pc[0]; R=axe(s.p1a,po[0]*s.sg)@axe(s.p1b,po[1]*s.sg)@axe(s.p1c,po[2]*s.sg)@s.loc[n]; add(n,R); s.r[n]=R
        for k,n in enumerate(s.pc[1:]): R=s.loc[n]@axe(s.ph[n],po[3+k]); add(n,R); s.r[n]=R
        return M
    def poignet(s,point,axis,back,av=0.0,pa=0.0,la=0.0):
        """main dont l'axe auriculaire->index suit axis, dos vers back ; point = contact au creux de la paume ; av: avance vers les doigts, pa: éloigne la paume, la: vers l'index"""
        a=nz(axis); b=np.asarray(back,float); b=nz(b-a*(a@b)); f=np.cross(b,a) if s.sg<0 else np.cross(a,b); 
        Rw=np.stack([f,a,b],1)@np.stack([s.f,s.ax,s.bk],1).T
        c=s.f*(0.058-av)-s.bk*(0.018+pa)-s.ax*la
        T=np.eye(4);T[:3,:3]=Rw;T[:3,3]=np.asarray(point,float)-Rw@c; return T
    def capsules(s,M,n,us=(0.25,0.5,0.75,1.0)):
        m=M[n]; return np.array([(m@np.r_[s.dec[n]+[0,u*s.lon[n],0],1])[:3] for u in us])
    def ecart(s,M,n,tri,us=(0.25,0.5,0.75,1.0)): return dist(s.capsules(M,n,us),tri).__abs__().min()-s.ray[n]
    def ferme(s,T,tri,po,doigts=(1,2,3,4),fl=None,ec=None,mou=0.0012,maxi=1.05,ratio=(1,1,1)):
        """plie chaque doigt jusqu'au contact : une phalange qui touche arrête celles qui la portent"""
        fl=np.zeros((4,3)) if fl is None else np.array(fl,float)
        for i in doigts:
            stop=[False]*3; a=np.zeros(3)
            for st in np.linspace(0.05,1,58):
                b=np.array([a[j] if stop[j] else MAXB[j]*maxi*ratio[j]*st for j in range(3)]); fl[i-1]=b; M=s.pose(T,fl,po,ec)
                for j in (2,1,0):
                    if stop[j]: continue
                    if s.ecart(M,s.d[i][j],tri,(0.5,0.75,1.0) if j==0 else (0.2,0.5,0.8,1.0))<-mou:
                        for m in range(j+1): stop[m]=True
                for j in range(3):
                    if not stop[j]: a[j]=b[j]
                fl[i-1]=a
                if all(stop): break
        return fl
    def vise(s,T,tri,po,fl,ec,i,cible,normale=None,bout=0.6,x0=None,autres=None):
        """index : amène la pulpe du doigt i sur cible sans traverser ; ajuste flexions et écart"""
        fl=np.array(fl,float); ec=list(ec); n3=s.d[i][2]
        def f(x):
            F=fl.copy();F[i-1]=x[:3];E=list(ec);E[i-1]=x[3];M=s.pose(T,F,po,E); p=(M[n3]@np.r_[s.dec[n3]+[0,bout*s.lon[n3],0],1])[:3]
            c=(np.linalg.norm(p-cible)*1000)**2
            for j,n in enumerate(s.d[i]):
                g=np.abs(dist(s.capsules(M,n,(0.1,0.3,0.5,0.7,0.9,1.0)),tri))-s.ray[n]+0.0008; c+=(np.minimum(g,0)*1000).__pow__(2).sum()*3
            return c+0.002*((x[:3]-[30,45,25])**2).sum()+0.02*x[3]**2+10*sum(max(0,-v)**2 for v in x[:3])+ (max(0,abs(x[3])-14))**2
        r=min((minimize(f,x,method="Nelder-Mead",options=dict(maxiter=500,xatol=.05,fatol=.01)) for x in ([x0] if x0 else [[20,40,20,0],[45,20,20,0],[10,60,30,5]])),key=lambda q:q.fun); fl[i-1]=r.x[:3]; ec[i-1]=r.x[3]; return fl,ec,r.fun
    def pouce(s,T,tri,fl,ec,cible,x0=(0,0,0,10,20,15),autres=None,bout=0.6):
        n=s.pc[3]
        def f(x):
            M=s.pose(T,fl,x,ec); p=(M[n]@np.r_[s.dec[n]+[0,bout*s.lon[n],0],1])[:3]; c=(np.linalg.norm(p-cible)*1000)**2
            for nn in s.pc[1:]:
                q=s.capsules(M,nn,(0.1,0.4,0.7,1.0)); g=np.abs(dist(q,tri))-s.ray[nn]+0.0008; c+=((np.minimum(g,0)*1000)**2).sum()*3
                if autres is not None: g=np.linalg.norm(q[:,None]-autres[None,:,:3],axis=2)-autres[None,:,3]-s.ray[nn]+0.001; c+=((np.minimum(g,0)*1000)**2).sum()*2
            x=np.array(x); return c+0.01*(x[0]**2+x[1]**2+x[2]**2)+0.004*((x[3:]-[12,20,15])**2).sum()+5*(np.minimum(x[3:]+8,0)**2).sum()+(np.maximum(x[3:]-65,0)**2).sum()+(np.maximum(np.abs(x[:3])-35,0)**2).sum()
        r=min((minimize(f,x,method="Nelder-Mead",options=dict(maxiter=900,xatol=.05,fatol=.01)) for x in (x0,(20,10,10,10,20,15),(-15,-10,10,5,10,10))),key=lambda q:q.fun); return r.x,r.fun
    def boules(s,M,ch=None):
        o=[]
        for c in (s.d[1:] if ch is None else ch):
            for n in c:
                for p in s.capsules(M,n): o.append([*p,s.ray[n]])
        q=(M[s.po]@np.r_[s.f*0.06,1])[:3]; return np.array(o)
def os_bras(cote_mains,racine=np.eye(4),ik=None):
    pass
def globaux(poses,racine,epaules,poles):
    """poses {main:(T poignet, M os)} -> matrices de tous les os, bras plié par IK"""
    gl={}
    base=racine@BR.globaux()[3]
    for i in LIE: gl[i]=racine@BR.globaux()[i]
    for mn,M in poses.items():
        S=np.array(epaules[mn.suf]); W=M[mn.po][:3,3]; a=np.linalg.norm(BR.T[mn.co]); b=np.linalg.norm(BR.T[mn.po]); v=W-S; d0=np.linalg.norm(v); dr=v/d0; d=min(d0,a+b-1e-3)
        pl=np.array(poles[mn.suf],float); pl=nz(pl-dr*(pl@dr)); ca=(a*a+d*d-b*b)/(2*a*d); E=S+a*(ca*dr+np.sqrt(max(0,1-ca*ca))*pl)
        def os(o,y,ref):
            y=nz(y); z=nz(ref-y*(ref@y)); return np.block([[np.stack([np.cross(y,z),y,z],1),np.array(o).reshape(3,1)],[np.zeros((1,3)),1]])
        # orientation de référence : celle de liaison transportée (torsion minimale depuis le poignet)
        Rw=M[mn.po][:3,:3]@mn.loc[mn.po].T   # avant-bras tel qu'il serait dans la pose de liaison
        q=Rw[:,2]; Fo=os(E,S+dr*d-E,q)
        U=Fo[:3,:3]@mn.loc[mn.co].T; Ar=os(S,E-S,U[:,2]); gl[mn.ep]=Ar; gl[mn.co]=Fo
        for n,m in M.items(): gl[n]=m
        mn.info=(d0,a+b,np.degrees(np.arccos(np.clip(Fo[:3,1]@(M[mn.po][:3,:3]@mn.f),-1,1))))
    return gl
def bras_mesh(gl): return [(BR.habille(p,[gl.get(i,np.eye(4)) for i in range(len(BR.noms))]),p) for p in BR.prims]
TEXU="/home/user/BlightedHorizon/Assets/Resources/FirstPerson/"
TX=[np.ascontiguousarray(np.array(Image.open(f"{TEXU}Bras_{n}_diff.{e}").convert("RGB"))) for n,e in (("manche","jpg"),("montre","jpg"),("gant","jpg"),("peau","jpg"))] if os.path.exists(TEXU+"Bras_manche_diff.jpg") else None
