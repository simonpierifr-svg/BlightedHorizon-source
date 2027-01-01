from mains import *
D,Ga=Main(".R"),Main(".L")
def rot(m): return m
YAW=lambda a:axe([0,1,0],a)
MOD={"fusil":("fusil_assaut",1.0,np.eye(3)),"pistolet":("pistolet",1.0,YAW(90)),"pompe":("fusil_pompe",1/9.4,YAW(180))}
class Arme:
    def __init__(s,n):
        g,e,R=MOD[n]; s.g=G(g); s.n=n; s.pr=[(p["POSITION"].astype(float)*e@R.T,p["NORMAL"].astype(float)@R.T,p) for p in s.g.prims]
        s.tri=np.vstack([v[p["idx"]].reshape(-1,9) for v,_,p in s.pr]); s.tri=s.tri[np.linalg.norm(np.cross(s.tri[:,3:6]-s.tri[:,:3],s.tri[:,6:9]-s.tri[:,:3]),axis=1)>1e-10]
    def pres(s,c,r):
        c=np.array(c); m=(np.minimum(np.minimum(s.tri[:,:3],s.tri[:,3:6]),s.tri[:,6:9])<c+r).all(1)&(np.maximum(np.maximum(s.tri[:,:3],s.tri[:,3:6]),s.tri[:,6:9])>c-r).all(1); return np.ascontiguousarray(s.tri[m],np.float32)
def dessine(v,ar,gl,mains=True,arme=True):
    if mains:
        for k,((P,N),p) in enumerate(bras_mesh(gl)): v.mesh(P,N,p["TEXCOORD_0"],p["idx"],TX[k],(1,1,1),id=2)
    if arme:
        for P,N,p in ar.pr: v.mesh(P,N,p["TEXCOORD_0"],p["idx"],p["tex"],p["teinte"]*1.5,id=1)
def controle(ar,gl,c,f,t=0.3,vues=None,oeil=None,oeil_vise=None,taille=(640,480)):
    c=np.array(c); l=[]
    vv={"droite":((1,0,0),(0,1,0)),"gauche":((-1,0,0),(0,1,0)),"dessus":((0,1,0.01),(0,0,-1)),"dessous":((0,-1,0.01),(0,0,-1)),"devant":((0,0,-1),(0,1,0)),"arriere-gauche":((-.7,.5,.8),(0,1,0)),"avant-droite":((.7,-.2,-.8),(0,1,0)),"avant-gauche":((-.8,-.1,-.7),(0,1,0)),"derriere":((0,.2,1),(0,1,0))}
    for k in (vues or ["droite","gauche","dessus","dessous","devant","arriere-gauche"]):
        d,h=vv[k]; d=nz(d); v=Vue(*taille,c+d*3,c,h,taille=t,lum=(d+np.array([.3,.8,.2]))); dessine(v,ar,gl); l.append(v.image(k))
    for nm,o in (("vue joueur",oeil),("visee",oeil_vise)):
        if o is not None:
            o,ci,fv=o; v=Vue(*taille,o,ci,(0,1,0),fov=fv,lum=(.3,.8,.6)); dessine(v,ar,gl); l.append(v.image(nm))
    planche(l,3,f)
def penetre(mn,M,tri):
    r={}
    for n,q in mn.pts.items():
        if n not in M: continue
        p=(np.c_[q[::3],np.ones(len(q[::3]))]@M[n].T)[:,:3]; d=dist(p,tri); r[BR.noms[n][:10]]=(round(float(d.min())*1000,1),int((d<-0.002).sum()))
    return r
GRIS=np.full((2,2,3),90,np.uint8)
def tour(profil,n=20,c=(0,0,0),axe_=(0,0,-1)):
    """solide de révolution : profil [(long,rayon)]"""
    a=nz(axe_); u=nz(np.cross(a,(0,1,0.01))); v=np.cross(a,u); P=[];I=[]
    for l,r in profil: P+= [np.array(c)+a*l+(u*np.cos(t)+v*np.sin(t))*r for t in np.linspace(0,2*np.pi,n,endpoint=False)]
    for i in range(len(profil)-1):
        for k in range(n): a0,b0,a1,b1=i*n+k,i*n+(k+1)%n,(i+1)*n+k,(i+1)*n+(k+1)%n; I+=[(a0,b0,a1),(b0,b1,a1)]
    return np.array(P),np.array(I)
def boite(c,t,R=np.eye(3)):
    s=np.array([[x,y,z] for x in(-1,1) for y in(-1,1) for z in(-1,1)])*np.array(t)/2@R.T+np.array(c); I=[(0,1,3),(0,3,2),(4,6,7),(4,7,5),(0,4,5),(0,5,1),(2,3,7),(2,7,6),(0,2,6),(0,6,4),(1,5,7),(1,7,3)]; return s,np.array(I)
class Forme(Arme):
    def __init__(s,n,ms):
        s.n=n; s.pr=[]
        for P,I in ms:
            Pp=P[I].reshape(-1,3); N=np.repeat(np.cross(P[I[:,1]]-P[I[:,0]],P[I[:,2]]-P[I[:,0]]),3,0); s.pr.append((Pp,N,dict(TEXCOORD_0=np.zeros((len(Pp),2)),idx=np.arange(len(Pp)).reshape(-1,3),tex=GRIS,teinte=np.array([1,1,1]))))
        s.tri=np.vstack([P[I].reshape(-1,9) for P,I in ms])
class Piece(Arme):
    def __init__(s,ar,n,garde): s.n=n; s.pr=[x for x in ar.pr if garde(x[2]["mat"])]; s.tri=np.vstack([v[p["idx"]].reshape(-1,9) for v,_,p in s.pr])
TORCHE=[(-.085,.0),(-.085,.0145),(.035,.0145),(.05,.021),(.078,.022),(.078,0)]
CARTOUCHE=[(-.035,0),(-.035,.0115),(-.032,.0115),(-.032,.0105),(.035,.0105),(.035,0)]

BOUTEILLE=[(-.085,0),(-.085,.033),(.045,.033),(.075,.014),(.120,.0135),(.120,0)]
