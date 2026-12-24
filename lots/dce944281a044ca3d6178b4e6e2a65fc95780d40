import sys; sys.path.insert(0,'/tmp/claude-0/s/856564966519/scratchpad/mha')
from lire import *; from PIL import Image; from scipy import ndimage as nd
r=np.random.RandomState(3); n=512; y,x=np.mgrid[0:n,0:n]/n
# maille jersey : colonnes de V
c=24; l=26; u=x*c%1; v=(y*l+.55*abs(u-.5)*2)%1; bras=np.exp(-((abs(u-.5)-.24)/.17)**2); h=bras*(np.sin(np.pi*v)**.7)
def b(s): a=nd.gaussian_filter(r.randn(n,n),s,mode='wrap'); return a/a.std()
h=nd.gaussian_filter(h+.06*b(1),.8,mode='wrap'); gx=np.roll(h,-1,1)-np.roll(h,1,1); gy=np.roll(h,-1,0)-np.roll(h,1,0)
N=np.stack([-gx*2.4,gy*2.4,np.ones_like(h)],2); N/=np.linalg.norm(N,axis=2,keepdims=True); Image.fromarray(((N*.5+.5)*255).astype('u1')).save(D+'civil_maille_normal.png')
g=np.clip(.42+.5*h+.03*b(.7)+.05*b(14),0,1); COUL=dict(gris=(92,90,86),marine=(44,52,66),rouille=(104,58,38),olive=(74,74,50),noir=(40,38,37),ecru=(140,128,106))
for k,q in COUL.items(): Image.fromarray((g[...,None]*np.array(q)*1.15).clip(0,255).astype('u1')).save(D+f'civil_maille_{k}.jpg',quality=90)
# visages : l'ombre peinte pour le casque est retiree, puis des variantes de peau et de barbe
a=np.asarray(Image.open(D+'Soldat_Garde_m1_diff.png').convert('RGB')).astype('f4')/255; H=a.shape[0]
yy,xx=np.mgrid[0:H,0:H]/H; oeil=((xx<.32)&(yy<.14)); lum=a.mean(2); cible=np.array((.60,.43,.36))
f1=np.stack([nd.gaussian_filter(a[...,k],11) for k in range(3)],2); f2=np.stack([nd.gaussian_filter(a[...,k],60) for k in range(3)],2)
det=(lum/(f1.mean(2)+.01))[...,None]; doux=(f2/f2.mean((0,1)))**.12
visage=nd.gaussian_filter(((((xx-.5)/.105)**2+((yy-.60)/.105)**2)<1).astype('f4'),22)[...,None]
centre=np.median(a[int(.56*H):int(.62*H),int(.40*H):int(.45*H)].reshape(-1,3),0); vis=a*(cible/centre)**.8
o=vis*visage+cible*det*doux*(1-visage); o=np.where(nd.gaussian_filter(oeil.astype('f4'),1)[...,None]>.5,a,o)
# oreille et orbites : details d'origine
oreille=nd.gaussian_filter(((xx>.76)&(yy<.2)).astype('f4'),2)[...,None]; ze=a[int(.03*H):int(.12*H),int(.82*H):int(.95*H)].reshape(-1,3); o=o*(1-oreille)+(a+.04)*(cible*1.02/(np.median(ze,0)+.04))*oreille
def bb(s): q=nd.gaussian_filter(r.randn(H,H),s); return q/q.std()
o*=1+(.02*bb(1)+.025*bb(9))[...,None]
# barbe : machoire et menton (texture renversee : menton en haut)
def zone(cx,cy,rx,ry): return np.clip(1.4-(((xx-cx)/rx)**2+((yy-cy)/ry)**2),0,1)
barbe=np.clip(zone(.5,.33,.24,.14)+.0,0,1)*np.clip((.485-yy)/.03,0,1); lev=zone(.5,.468,.055,.022); barbe*=1-np.clip(lev*2,0,1); mous=zone(.5,.50,.07,.014); barbe=nd.gaussian_filter(np.maximum(barbe,mous*.8),5)
poil=np.clip(.55+.5*nd.gaussian_filter(r.randn(H,H),(2.2,.6))/ .3,0,1)
VAR=dict(clair=((1.0,1.0,1.0),0),hale=((.86,.80,.74),.55),mat=((.56,.49,.44),.25),barbu=((.95,.93,.90),.95))
for k,(t,f) in VAR.items():
    q=o*np.array(t); q=np.where(oeil[...,None],a,q); d=(barbe*poil*f)[...,None]; q=q*(1-d)+np.array((.10,.075,.06))*d; Image.fromarray((q.clip(0,1)*255).astype('u1')).save(D+f'civil_visage_{k}.jpg',quality=92)
