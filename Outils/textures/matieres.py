#!/usr/bin/env python3
"""Refait les textures « damier » des objets bh_* à partir de matières photo CC0 (Poly Haven), à l'échelle réelle.
matieres.py <dossier Resources/Props> <dossier des photos> <ph_tex.json> <décodeur de maillage> [--ecrire]"""
import sys,os,glob,json,re,hashlib
import numpy as np
from PIL import Image
from scipy import ndimage as nd
P,PH,JS,DEC=sys.argv[1:5]; ECRIRE='--ecrire' in sys.argv
sys.path.insert(0,DEC); import dec
ph=json.load(open(JS)); N=1024
def damier(f):
    a=np.asarray(Image.open(f).convert('RGB')).astype(float).mean(2); dx=np.abs(np.diff(a,axis=1)); dy=np.abs(np.diff(a,axis=0))
    if min(a.shape)<32: return 1
    for p in(16,8,4,32):
        i=np.arange(dx.shape[1]); j=np.arange(dy.shape[0])
        if dx[:,(i+1)%p==0].mean()>1.45*dx[:,(i+1)%p!=0].mean()+.05 and dy[(j+1)%p==0].mean()>1.45*dy[(j+1)%p!=0].mean()+.05: return p
    return 0
def fbm(seed,k0=4,octs=7,g=.55):
    r=np.random.default_rng(seed); o=np.zeros((N,N))
    F=np.fft.fft2(r.normal(size=(N,N))); fy,fx=np.meshgrid(np.fft.fftfreq(N)*N,np.fft.fftfreq(N)*N,indexing='ij'); f=np.hypot(fx,fy)
    A=np.where(f>=k0,1/np.maximum(f,1)**(1+g),0); o=np.fft.ifft2(F*A).real; return (o-o.mean())/o.std()
def rayures(seed,n=90):
    from PIL import ImageDraw
    r=np.random.default_rng(seed); im=Image.new('L',(N,N),0); d=ImageDraw.Draw(im)
    for _ in range(n):
        x,y=r.uniform(0,N,2); a=r.normal(0,.5); l=r.uniform(20,220); d.line((x,y,x+l*np.cos(a),y+l*np.sin(a)),fill=int(r.uniform(40,200)),width=1)
    return nd.gaussian_filter(np.asarray(im)/255.,.6)
def photo(nom,k):
    """luminance normalisée (moyenne 1) et relief d'une photo répétée k fois (k<1 : gros plan rendu répétable)"""
    d=np.asarray(Image.open(f'{PH}/{nom}_diff.jpg').convert('RGB')).astype(float)/255; n=np.asarray(Image.open(f'{PH}/{nom}_nor.jpg').convert('RGB')).astype(float)
    if k>=1:
        k=int(round(k)); m=N//k; f=lambda x:np.tile(np.asarray(Image.fromarray(x).resize((m,m),Image.LANCZOS)),(k,k,1))
        d=f((d*255).astype('u1')); n=f(n.astype('u1')); d=np.asarray(Image.fromarray(d).resize((N,N)))/255.; n=np.asarray(Image.fromarray(n).resize((N,N))).astype(float)
    else:
        c=min(d.shape[0]*4//5,max(256,int(d.shape[0]*max(k,.25)))); e=c//4
        def rep(x):
            y=x[:c+e,:c+e].copy(); w=np.linspace(0,1,e)[:,None,None]; o=y[:c,:c].copy(); o[:e]=y[:e,:c]*w+y[c:c+e,:c]*(1-w); w=w.transpose(1,0,2); t=y[:c+e,c:c+e].copy(); tt=t[:c].copy(); ww=np.linspace(0,1,e)[:,None,None]; tt[:e]=t[:e]*ww+t[c:c+e]*(1-ww); o[:,:e]=o[:,:e]*w+tt*(1-w); return o
        d=np.asarray(Image.fromarray((rep(d)*255).astype('u1')).resize((N,N),Image.LANCZOS))/255.; n=np.asarray(Image.fromarray(rep(n).astype('u1')).resize((N,N),Image.LANCZOS)).astype(float)
    return d,n
def relief(h,f):
    gx=(np.roll(h,-1,1)-np.roll(h,1,1))*f; gy=(np.roll(h,-1,0)-np.roll(h,1,0))*f; z=np.ones_like(h); l=np.sqrt(gx*gx+gy*gy+1); return np.stack([-gx/l,gy/l,z/l],2)*127.5+127.5
# pièce -> (photo ou procédé, contraste, part de la couleur de la photo, taille réelle du motif en m, force du relief)
R=[(r'^(pierre|roche|filon)',('marble_rock_01',.8,.25,.35)),(r'charbon',('dark_rock',1.,.1,.3)),(r'soufre',('dry_ground_rocks',1.2,.0,.35)),(r'poudre',('dense_sand',1.6,.1,.25)),
 (r'^(os|dents)$',('marble_rock_02',.45,.2,.45)),(r'^(graisse|gras|material_023)$','gras'),(r'^viande',"viande"),(r'^(peau|dos)$','ecaille'),
 (r'tissu|bandana|motif|toile|bache|laine|^fil|nylon|chiffon|sangle|corde|cordon|laniere|harnais|fermeture|poignet$|ceinture|paquetage|suspente|bobine|lacets|empennage',('rough_linen',1.6,0,.12)),(r'plume','plume'),(r'liege',('clay_plaster',1.4,.1,.3)),
 (r'acier|lame|metal|culots|moulinet|poignee|oeillet|clous|laiton|aiguille|puce$|^or$','metal'),(r'manche|bouton|plastique|danger|voyant|ecran|blanc|noir|sombre|baie|feuille|liquide|verre|visiere|vitres|oeil|grille','lisse'),
 (r'm_liquid','lisse'),(r'pochoir|papier|etiquette|carton|carte|trait|texte|tube|ceramique','papier')]
def densite(o,piece):
    """nombre de mètres couverts par une répétition de texture"""
    v=[]
    for a in glob.glob(f'{P}/{o}/*.asset'):
        try: m=dec.load(a)
        except Exception: continue
        if 'uv0' not in m: continue
        p,u,t=m['pos'].astype(float),m['uv0'].astype(float),m['idx']
        t=t[(t<len(p)).all(1)]
        A=np.linalg.norm(np.cross(p[t[:,1]]-p[t[:,0]],p[t[:,2]]-p[t[:,0]]),axis=1)/2; e1=u[t[:,1]]-u[t[:,0]]; e2=u[t[:,2]]-u[t[:,0]]; U=np.abs(e1[:,0]*e2[:,1]-e1[:,1]*e2[:,0])/2
        ok=(U>1e-9)&(A>1e-10); v.append(np.sqrt(A[ok].sum()/max(U[ok].sum(),1e-9)))
    return float(np.median(v)) if v else .3
fait=[]
for f in sorted(glob.glob(P+'/bh_*/*_diff.*')):
    if f.endswith('.meta'): continue
    o=os.path.basename(os.path.dirname(f)); piece=re.sub(r'_diff\..*','',os.path.basename(f))[len(o)+1:]; b=damier(f)
    if not b: continue
    regle=next((r for k,r in R if re.search(k,piece)),None)
    if regle is None: print('SANS REGLE',o,piece,b); continue
    src=np.asarray(Image.open(f).convert('RGB')).astype(float)/255; c=src.reshape(-1,3).mean(0); M=densite(o,piece); s=int(hashlib.md5((o+piece).encode()).hexdigest()[:6],16)
    nor=None
    if isinstance(regle,tuple):
        nom,ct,coul,dim=regle; d,n=photo(nom,M/dim); L=d.mean(2); L=L/L.mean(); L=1+(L-1)*ct*(min(1,.28/max(L.std()*ct,.01)))
        teinte=d/np.maximum(d.mean(2,keepdims=True),.02); teinte/=teinte.reshape(-1,3).mean(0); img=c*L[...,None]*(1+(teinte-1)*coul); nor=n
        if piece=='filon':
            w=np.clip(fbm(s,5)*.7+.45,0,1)[...,None]; img=img*w*.92+(np.array([.33,.32,.31])*L[...,None])*(1-w)
    else:
        b1=fbm(s,3); fin=fbm(s+1,40,g=.1)
        if regle=='metal':
            tr=nd.uniform_filter1d(np.random.default_rng(s).normal(size=(N,N)),61,axis=1,mode='wrap'); tr/=tr.std(); ry=rayures(s)
            L=1+.05*tr+.07*b1+.03*fin+.22*ry; sale=(1/(1+np.exp(-(fbm(s+2,3,g=.9)-1.1)*2.5)))[...,None]*.28; img=c*L[...,None]; img=img*(1-sale)+np.array([.2,.15,.1])*img.mean(2,keepdims=True)*2*sale; h=tr*.25+ry*-2
        elif regle=='papier':
            fi=nd.gaussian_filter(np.random.default_rng(s).normal(size=(N,N)),(.7,2.2),mode='wrap'); fi/=fi.std(); L=1+.035*fi+.05*b1; img=c*L[...,None]; t=np.clip(fbm(s+3,2)-.9,0,1)[...,None]*.25; img=img*(1-t)+img*np.array([.8,.66,.45])*t; h=fi*.5+b1
        elif regle=='lisse':
            ry=rayures(s,40); L=1+.05*b1+.02*fin+.10*ry; img=c*L[...,None]; h=fin*.12-ry
        elif regle=='gras':
            L=1+.09*b1+.03*fin; img=c*L[...,None]*np.stack([1+0*b1,1-.008*b1,1-.02*b1],2); h=b1*1.5
        elif regle=='viande':
            u=np.arange(N)/N; w=np.sin(2*np.pi*(u[None,:]*14)+2.2*fbm(s,2)); g=np.clip(np.abs(fbm(s+1,5))*-6+.75,0,1); g=nd.gaussian_filter(g,1); L=1+.13*w+.12*b1+.04*fin; img=c*L[...,None]; gr=np.array([.86,.72,.6]) if c[1]<.2 and c[0]>.5 else np.array([.55,.4,.27]); img=img*(1-g[...,None]*.7)+gr*g[...,None]*.7; h=w*2+g*3
        elif regle=='plume':
            u=np.arange(N)/N; yy,xx=np.meshgrid(u,u,indexing='ij'); w=np.sin(2*np.pi*(xx*48+np.abs(yy-.5)*40+.35*fbm(s,3))); L=1+.09*w+.09*b1; img=c*L[...,None]; h=w*2
        else:
            q=32; yy,xx=np.meshgrid(np.arange(N)/N*q*2,np.arange(N)/N*q,indexing='ij'); best=np.full((N,N),9.); 
            row=np.floor(yy)
            for dr in(0,1):
                rr=row-dr; cx=np.floor(xx-(rr%2)*.5)+.5+(rr%2)*.5; dd=np.hypot((xx-cx),(yy-rr)*.55); best=np.where((dr==0)&(dd<.62)|(best>.62)&(dd<.62),np.minimum(best,dd),best)
            e=np.clip(best/.62,0,1); L=1.14-.38*e**3+.07*b1; img=c*L[...,None]; h=-e**2*3
        nor=relief(nd.gaussian_filter(h,.8,mode='wrap'),.35)
    if piece!='filon': img*=c/np.maximum(img.reshape(-1,3).mean(0),1e-3)
    img=np.clip(img,0,1); fait.append((o,piece,regle if isinstance(regle,str) else regle[0],b,round(M,3)))
    dst=os.path.splitext(f)[0]+'.png' if ECRIRE else f"/tmp/claude-0/s/856564966519/scratchpad/matieres/{o}_{piece}_diff.png"
    os.makedirs(os.path.dirname(dst),exist_ok=True)
    Image.fromarray((img*255+.5).astype('u1')).save(dst)
    if ECRIRE and dst!=f: os.rename(f+'.meta',dst+'.meta'); os.remove(f)
    if nor is not None: Image.fromarray(np.clip(nor,0,255).astype('u1')).save(dst.replace('_diff.','_normal.'))
for x in fait: print(*x)
print(len(fait),'textures refaites')
