# chargement glTF, habillage (skinning), rendu de contrôle. Repères glTF/Godot : Y haut, -Z devant.
import json,numpy as np,ctypes,os
from PIL import Image,ImageDraw
ICI=os.path.dirname(os.path.abspath(__file__)); IMP=os.path.join(ICI,"../../import")
L=ctypes.CDLL(os.path.join(ICI,"rast.so")); fp=lambda a:a.ctypes.data_as(ctypes.POINTER(ctypes.c_float))
CT={5120:np.int8,5121:np.uint8,5122:np.int16,5123:np.uint16,5125:np.uint32,5126:np.float32}; NC={"SCALAR":1,"VEC2":2,"VEC3":3,"VEC4":4,"MAT4":16}
def qmat(q):
    x,y,z,w=np.asarray(q,float)/np.linalg.norm(q)
    return np.array([[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],[2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],[2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]])
def mq(m):
    from scipy.spatial.transform import Rotation as R
    return R.from_matrix(m).as_quat()
def trs(t,q,s):
    m=np.eye(4); m[:3,:3]=qmat(q)*np.asarray(s,float); m[:3,3]=t; return m
def axe(a,deg):
    a=np.asarray(a,float); a=a/np.linalg.norm(a); t=np.radians(deg)/2; return qmat([*(a*np.sin(t)),np.cos(t)])
def nz(v): v=np.asarray(v,float); return v/np.linalg.norm(v)
class G:
    def __init__(s,nom):
        d=f"{IMP}/{nom}"; s.g=g=json.load(open(f"{d}/{nom}.gltf")); s.b=open(f"{d}/{g['buffers'][0]['uri']}","rb").read(); s.d=d
        s.noms=[n.get("name") for n in g["nodes"]]; s.par=[-1]*len(s.noms)
        for i,n in enumerate(g["nodes"]):
            for c in n.get("children",[]) or []: s.par[c]=i
        s.T=[np.array(n.get("translation",[0,0,0]),float) for n in g["nodes"]]; s.R=[np.array(n.get("rotation",[0,0,0,1]),float) for n in g["nodes"]]; s.S=[np.array(n.get("scale",[1,1,1]),float) for n in g["nodes"]]
        s.prims=[]
        for ni,n in enumerate(g["nodes"]):
            if n.get("mesh") is None: continue
            for p in g["meshes"][n["mesh"]]["primitives"]:
                a=p["attributes"]; q={k:s.acc(v) for k,v in a.items()}; q["idx"]=s.acc(p["indices"]).reshape(-1,3); q["mat"]=g["materials"][p["material"]]["name"]; q["skin"]=n.get("skin"); q["mi"]=n["mesh"]
                pb=g["materials"][p["material"]]["pbrMetallicRoughness"]; q["teinte"]=np.array(pb.get("baseColorFactor",[1,1,1,1])[:3],np.float32)
                q["tex"]=s.tex(pb["baseColorTexture"]["index"]) if "baseColorTexture" in pb else np.full((2,2,3),255,np.uint8); s.prims.append(q)
    def tex(s,i): return np.ascontiguousarray(np.array(Image.open(os.path.join(s.d,s.g["images"][s.g["textures"][i]["source"]]["uri"])).convert("RGB")))
    def acc(s,i):
        a=s.g["accessors"][i]; v=s.g["bufferViews"][a["bufferView"]]; t=CT[a["componentType"]]; n=NC[a["type"]]; o=v.get("byteOffset",0)+a.get("byteOffset",0); st=v.get("byteStride",0)
        if st and st!=n*np.dtype(t).itemsize: return np.array([np.frombuffer(s.b,t,n,o+k*st) for k in range(a["count"])])
        r=np.frombuffer(s.b,t,a["count"]*n,o); r=r.reshape(-1,n) if n>1 else r
        if a.get("normalized"): r=r/float(np.iinfo(t).max)
        return r
    def globaux(s,R=None,T=None):
        R=R or s.R; T=T or s.T; m=[None]*len(s.noms)
        def f(i):
            if m[i] is None: l=trs(T[i],R[i],s.S[i]); m[i]=l if s.par[i]<0 else f(s.par[i])@l
            return m[i]
        for i in range(len(s.noms)): f(i)
        return m
    def habille(s,p,glob):
        sk=s.g["skins"][p["skin"]]; ib=s.acc(sk["inverseBindMatrices"]).reshape(-1,4,4).transpose(0,2,1); J=np.array([glob[j]@ib[k] for k,j in enumerate(sk["joints"])])
        jo=p["JOINTS_0"].astype(int); w=p["WEIGHTS_0"].astype(float); w=w/w.sum(1,keepdims=True); M=np.einsum("vk,vkij->vij",w,J[jo]); v=np.c_[p["POSITION"],np.ones(len(jo))]
        return np.einsum("vij,vj->vi",M,v)[:,:3],np.einsum("vij,vj->vi",M[:,:3,:3],p["NORMAL"].astype(float))
    def anim(s,nom,t):
        a=[x for x in s.g["animations"] if x["name"]==nom][0]; R=list(s.R);T=list(s.T)
        for c in a["channels"]:
            sm=a["samplers"][c["sampler"]]; ti=s.acc(sm["input"]).ravel(); o=s.acc(sm["output"]); k=min(np.searchsorted(ti,t),len(ti)-1); n=c["target"]["node"]
            if c["target"]["path"]=="rotation": R[n]=o[k].astype(float)
            if c["target"]["path"]=="translation": T[n]=o[k].astype(float)
        return R,T
class Vue:
    def __init__(s,w,h,oeil,cible,haut=(0,1,0),fov=None,taille=None,fond=(140,150,160),k=2,lum=(0.4,0.8,0.5)):
        s.k=k;s.w=w*k;s.h=h*k;s.o=np.array(oeil,float);z=nz(s.o-np.array(cible,float));x=nz(np.cross(haut,z));s.B=np.stack([x,np.cross(z,x),z]);s.fov=fov;s.t=taille
        s.img=np.zeros((s.h,s.w,3),np.uint8);s.img[:]=fond;s.zb=np.full((s.h,s.w),1e-6,np.float32);s.ids=np.zeros((s.h,s.w),np.int32);s.lum=np.array(nz(lum),np.float32)
    def proj(s,v):
        c=(np.asarray(v,float)-s.o)@s.B.T
        if s.fov: f=s.h/2/np.tan(np.radians(s.fov)/2); d=-c[:,2]; iz=np.where(d>0.02,1/np.maximum(d,1e-6),0); return np.c_[s.w/2+c[:,0]*f*iz,s.h/2-c[:,1]*f*iz,iz]
        f=s.h/s.t; return np.c_[s.w/2+c[:,0]*f,s.h/2-c[:,1]*f,1/(100-c[:,2]-0*c[:,0]) if False else 1/np.maximum(1e-3,(10-c[:,2]))]
    def mesh(s,v,n,uv,idx,tex,teinte=(1,1,1),id=1,cull=0):
        P=np.ascontiguousarray(s.proj(v)[idx].reshape(-1,9),np.float32);N=np.ascontiguousarray(np.asarray(n)[idx].reshape(-1,9),np.float32);U=np.ascontiguousarray(np.asarray(uv)[idx].reshape(-1,6),np.float32);t=np.array(teinte,np.float32)
        L.tri(len(idx),fp(P),fp(N),fp(U),tex.ctypes.data_as(ctypes.c_void_p),tex.shape[1],tex.shape[0],fp(t),fp(s.lum),s.w,s.h,fp(s.zb),s.img.ctypes.data_as(ctypes.c_void_p),id,s.ids.ctypes.data_as(ctypes.c_void_p),cull)
    def image(s,txt=""):
        i=Image.fromarray(s.img).resize((s.w//s.k,s.h//s.k),Image.LANCZOS)
        if txt: ImageDraw.Draw(i).text((6,4),txt,fill=(255,255,0))
        return i
def dist(Q,T):
    Q=np.ascontiguousarray(Q,np.float32).reshape(-1,3);T=np.ascontiguousarray(T,np.float32).reshape(-1,9);o=np.zeros(len(Q),np.float32);L.dist(len(Q),fp(Q),len(T),fp(T),fp(o));return o
def planche(l,col,f):
    w,h=l[0].size;r=(len(l)+col-1)//col;p=Image.new("RGB",(w*col,h*r))
    for i,x in enumerate(l): p.paste(x,((i%col)*w,(i//col)*h))
    p.save(f)
