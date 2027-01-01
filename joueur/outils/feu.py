# Ressources du cocktail, toutes calculées ici (aucune source extérieure) : flammes animées, sol brûlé, sons du feu et du verre.
import numpy as np, os, wave
from PIL import Image
from scipy.ndimage import map_coordinates, gaussian_filter, zoom
ICI=os.path.dirname(os.path.abspath(__file__)); T=ICI+"/../textures/"; S=ICI+"/../sons/"; rng=np.random.default_rng(7)
# --- flammes : petit fluide chaud, 16 images (4 x 4)
W,H=96,176; u=np.zeros((H,W)); v=np.zeros((H,W)); c=np.zeros((H,W)); yy,xx=np.mgrid[0:H,0:W].astype(float); im=[]
ky=np.fft.fftfreq(H)[:,None]*2*np.pi; kx=np.fft.rfftfreq(W)[None]*2*np.pi; k2=kx**2+ky**2; k2[0,0]=1
def adv(f,dt): return map_coordinates(f,[yy-v*dt,xx-u*dt],order=1,mode="constant")
ph=rng.uniform(0,6.28,6)
for pas in range(360):
    t=pas*.05; src=np.zeros((H,W))
    for i in range(6): x=W/2+(i-2.5)*7+4*np.sin(t*(1.1+.37*i)+ph[i]); r=4.2+2.2*np.sin(t*(1.9+.3*i)+2*ph[i]); src+=np.exp(-((xx-x)**2+(yy-9)**2)/(2*r*r))*(.62+.42*np.sin(t*(2.3+.5*i)+ph[i]*3))
    c=np.maximum(c,np.clip(src,0,1)); v+=c*.62; w=np.gradient(v,axis=1)-np.gradient(u,axis=0); g=np.abs(w); gy,gx=np.gradient(gaussian_filter(g,1)); n=np.hypot(gx,gy)+1e-4; u+=.55*gy/n*w; v-=.55*gx/n*w
    u+=gaussian_filter(rng.normal(0,1,(H,W)),5)*1.6*(c>.05)
    a,b=np.fft.rfft2(u),np.fft.rfft2(v); d=(a*kx+b*ky)/k2; u=np.fft.irfft2(a-d*kx,(H,W)); v=np.fft.irfft2(b-d*ky,(H,W))
    u,v,c=adv(u,.5)*.985,adv(v,.5)*.985,adv(c,.5); c=np.clip(c*.962-.0035-.02*np.clip((yy-45)/70,0,1)-.006*np.abs(w)*(yy>14),0,1)
    if pas>=200 and pas%10==0 and len(im)<16: im.append(c.copy())
H=128; im=[c[:H] for c in im]; yy,xx=yy[:H],xx[:H]
pl=np.zeros((4*256,4*192,4))
for i,c in enumerate(im):
    bord=np.clip(np.minimum(xx,W-1-xx)/10,0,1)*np.clip((H-1-yy)/14,0,1)*np.clip(yy/7,0,1); q=np.clip(zoom(gaussian_filter(c,.6)*bord,2,order=3),0,1)[::-1]
    r=np.clip(q*2.6,0,1); ve=np.clip(q*1.45-.16,0,1)**1.45; bl=np.clip(q*1.5-.72,0,1)**2; al=np.clip(q*2.2-.06,0,1)
    a,b=i//4*256,i%4*192; pl[a:a+256,b:b+192]=np.stack([r,ve,bl,al],-1)
Image.fromarray((pl*255).astype(np.uint8)).save(T+"flammes.png")
# --- sol brûlé
n=512; y,x=np.mgrid[0:n,0:n]/n*2-1; r=np.hypot(x,y); b=sum(gaussian_filter(rng.normal(0,1,(n,n)),s,mode="wrap")*s*w for s,w in ((40,1.),(16,.8),(6,.6),(2,.5)))*.5
al=np.clip((.80+b*.16-r)*3.2,0,1)*np.clip(.9+b*.25,0,1); g=np.clip(.035+.03*b+.05*np.clip(r-.4,0,1),.01,.16)
Image.fromarray((np.stack([g*1.1,g,g*.92,al],-1).clip(0,1)*255).astype(np.uint8)).save(T+"brule.png")
# --- sons
F=44100
def ecrit(nom,s,p=.9): s=s/np.abs(s).max()*p; w=wave.open(S+nom+".wav","wb"); w.setparams((1,2,F,0,"NONE","")); w.writeframes((s*32767).astype("<i2").tobytes()); w.close()
def bande(n,a,b): f=np.fft.rfft(rng.normal(0,1,n)); q=np.fft.rfftfreq(n,1/F); return np.fft.irfft(f*np.exp(-(a/np.maximum(q,1))**2)*np.exp(-(q/b)**2),n)
n=4*F; t=np.arange(n)/F; s=bande(n,45,210); s/=s.std(); s*=.75+.25*np.sin(2*np.pi*t*.75)*np.sin(2*np.pi*t*1.25+1)+.2*np.sin(2*np.pi*t*3.25); h=bande(n,700,3200); s+=h/h.std()*.16*(1+.5*np.sin(2*np.pi*t*1.5))
for i in range(150):
    d=rng.integers(0,n); l=int(F*rng.uniform(.002,.012)); z=rng.normal(0,1,l)*np.exp(-np.arange(l)/l*6)*rng.exponential(1.)*2.1; s[(d+np.arange(l))%n]+=z
ecrit("feu",np.tanh(s*.32))
n=int(1.5*F); t=np.arange(n)/F; a=bande(n,60,700); b=bande(n,300,2600); ecrit("embrase",(a/a.std()*np.minimum(t/.05,1)*np.exp(-t*2.6)+.35*b/b.std()*np.minimum(t/.09,1)*np.exp(-t*4.5)))
n=int(.9*F); t=np.arange(n)/F; s=bande(n,1800,9000); s=s/s.std()*np.exp(-t*55)*1.6
for i in range(46): d=int(F*rng.exponential(.07)); f=rng.uniform(1900,9500); m=n-d; \
    s[d:]+=(np.sin(2*np.pi*f*t[:max(m,0)]+rng.uniform(0,6))*np.exp(-t[:max(m,0)]*rng.uniform(18,70))*rng.uniform(.1,.6)) if m>0 else 0
ecrit("verre",s)
n=int(.55*F); t=np.arange(n)/F; s=bande(n,900,5200)*(.25+np.abs(np.sin(2*np.pi*t*5.2))**3)*np.sin(np.pi*t/.55); ecrit("gaze",s,.6)
print("ok")
