from noyau import *; import sys
g=G("Bras"); S=sys.argv[1]; sk=g.g["skins"][0]; ib=g.acc(sk["inverseBindMatrices"]).reshape(-1,4,4).transpose(0,2,1); print("skins",len(g.g["skins"]),[p["mat"] for p in g.prims],[p["skin"] for p in g.prims], [p["idx"].shape for p in g.prims])
print(np.linalg.norm(np.linalg.inv(ib[3])[:3,:3],axis=0))
glob0=g.globaux(); G0=[None]*len(g.noms); 
for k,j in enumerate(sk["joints"]): G0[j]=np.linalg.inv(ib[k])
def rend(gl,t,oeil,cib,ta,h=(0,1,0),fov=None):
    v=Vue(700,560,oeil,cib,h,taille=ta,fov=fov)
    for p in g.prims:
        P,N=g.habille(p,gl); v.mesh(P,N,p["TEXCOORD_0"],p["idx"],p["tex"],p["teinte"])
    return v.image(t)
b=[np.array(m)[:3,3] for m in glob0]
for i,n in enumerate(g.noms):
    if n and ("Arm" in n or "Hand" in n): print(n,b[i].round(3))
l=[]
for an in ["idle","gunidle","aim"]:
    R,T=g.anim(an,0.0); gl=g.globaux(R,T)
    for i,n in enumerate(g.noms):
        if n and ("Hand_1" in n or "Arm_1" in n): print(an,n,gl[i][:3,3].round(3))
    l.append(rend(gl,an+" caméra",(0,0,0.0),(0,-0.1,-1),1,fov=70)); l.append(rend(gl,an+" dessus",(0,3,-0.3),(0,0,-0.3),1.0,(0,0,-1)))
planche(l,2,S+"/bras.png")
# pose de liaison
H=G0[31]; O=H[:3,3]; print("poignet lié",O, "echelle",np.linalg.norm(H[:3,:3],axis=0))
P=np.vstack([g.habille(p,G0) [0] for p in g.prims]); print("liaison",P.min(0),P.max(0))
F=G0[41][:3,3]; f=nz(F-O); ax=nz(G0[37][:3,3]-G0[50][:3,3]); bk=nz(np.cross(ax,f)); e=np.linalg.norm(F-O)/0.1
l=[rend(G0,"liaison dos",O+f*.06*e+bk*3,O+f*.06*e,0.32*e,f),rend(G0,"liaison paume",O+f*.06*e-bk*3,O+f*.06*e,0.32*e,f),rend(G0,"liaison index",O+f*.06*e+ax*3,O+f*.06*e,0.32*e,f),rend(G0,"tout",O+bk*5,O*[0,1,1],2,(0,1,0))]
planche(l,2,S+"/liaison.png")
