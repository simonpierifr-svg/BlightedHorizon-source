# Micro-relief de peau (pores, sillons) et de tissu (trame), entièrement calculés. python3 -I fabriquer_detail.py <dossier de sortie>
# puis : ../godot --headless --path . -s infectes/textures/detail_en_res.gd -- <même dossier>
# rouge, vert : pente ; bleu : hauteur. Peau : tuile de 6 cm. Tissu : tuile de 4 cm (32 fils).
import numpy as np, sys
from PIL import Image
D=sys.argv[1]; r=np.random.default_rng(11); n=512
def flou(a,s):
    f=np.fft.fftfreq(n); g=np.exp(-2*(np.pi*s)**2*(f[:,None]**2+f[None]**2)); return np.fft.ifft2(np.fft.fft2(a)*g).real
def bruit(s): a=flou(r.random((n,n)),s); return (a-a.mean())/a.std()
def norme(a): a=a-np.percentile(a,1); return np.clip(a/np.percentile(a,99),0,1)
def cellules(f):
    p=(np.stack(np.meshgrid(np.arange(f),np.arange(f),indexing='ij'),-1)+.5+(r.random((f,f,2))-.5)*.9)/f
    q=(np.arange(n)+.5)/n; a=np.full((n,n),9.); b=a.copy(); ci=(q*f).astype(int)
    for i in range(-2,3):
        for j in range(-2,3):
            P=p[(ci[:,None]+i)%f,(ci[None]+j)%f]
            dx=abs(q[:,None]-P[...,0]); dx=np.minimum(dx,1-dx); dy=abs(q[None]-P[...,1]); dy=np.minimum(dy,1-dy); d=np.hypot(dx,dy)*f
            b=np.where(d<a,a,np.minimum(b,d)); a=np.minimum(a,d)
    return a,b
def sortir(h,force,nom):
    dx=(np.roll(h,-1,1)-np.roll(h,1,1))*force; dy=(np.roll(h,-1,0)-np.roll(h,1,0))*force
    k=1/np.sqrt(1+dx*dx+dy*dy); im=np.stack([-dx*k*.5+.5,dy*k*.5+.5,h],-1); print(nom,'pente moyenne',np.hypot(dx,dy).mean().round(3),'hauteur',h.mean().round(2))
    Image.fromarray((np.clip(im,0,1)*255).astype('uint8')).save(D+'/'+nom)
# peau : réseau de sillons entre cellules d'environ 1,2 mm, pores ouverts, grain
a,b=cellules(48); a2,b2=cellules(20)
sillon=np.clip((b-a)*2.6,0,1)**.6; large=np.clip((b2-a2)*4,0,1)**.5
pores=np.clip(1-a2*4.2,0,1)
h=.55*sillon+.22*large-.75*flou(pores,1.2)+.10*bruit(1.2)+.12*bruit(9)
sortir(norme(flou(h,.8)),2.6,'detail_peau.png')
# tissu : armure toile, fils irréguliers
y,x=np.mgrid[0:n,0:n]/n*32; x=x+bruit(14)*.10; y=y+bruit(14)*.10
s=np.where((np.floor(x)+np.floor(y))%2==0,1.,-1.)
fx=np.sqrt(np.clip(1-((x%1)*2-1)**2*.95,0,1)); fy=np.sqrt(np.clip(1-((y%1)*2-1)**2*.95,0,1))
h=np.where(s>0,fx*(.55+.45*np.sin(np.pi*(y%1))),fy*(.55+.45*np.sin(np.pi*(x%1))))
h=h*(1+.10*bruit(7))+.05*bruit(.8)
sortir(norme(flou(h,1.0)),2.0,'detail_tissu.png')
