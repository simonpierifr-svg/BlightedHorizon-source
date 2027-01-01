import numpy as np,os
from PIL import Image,ImageFilter
from scipy.ndimage import gaussian_filter as gf, zoom
O=os.path.dirname(os.path.abspath(__file__))+"/../textures/"; R=np.random.default_rng(7)
def bruit(n,oct=5,p=.55,per=4):
    r=np.zeros((n,n));a=1
    for o in range(oct):
        k=per*2**o; g=R.random((k,k)); g=np.pad(g,2,mode="wrap"); z=zoom(g,n/k,order=3)[int(2*n/k):int(2*n/k)+n,int(2*n/k):int(2*n/k)+n]; r+=a*z[:n,:n]; a*=p
    return (r-r.min())/(r.max()-r.min())
def sauve(n,rgb,a=None):
    x=np.clip(rgb,0,1)*255; x=np.repeat(x[...,None],3,2) if x.ndim==2 else x
    if a is not None: x=np.dstack([x,np.clip(a,0,1)*255])
    Image.fromarray(x.astype(np.uint8)).save(O+n)
n=256; y,x=np.mgrid[-1:1:n*1j,-1:1:n*1j]; r=np.hypot(x,y); th=np.arctan2(y,x)
# fumée / poussière : planche 2x2
A=np.zeros((2*n,2*n)); C=np.ones((2*n,2*n))
for k in range(4):
    b=bruit(n); d=np.clip(1-r*1.15+(b-.5)*.9,0,1); d=gf(d,2)**1.3*np.clip((1-r)*3,0,1); i,j=divmod(k,2); A[i*n:i*n+n,j*n:j*n+n]=d; C[i*n:i*n+n,j*n:j*n+n]=.72+.28*bruit(n)
sauve("fumee.png",C,A)
# éclair de bouche : planche 2x2
F=np.zeros((2*n,2*n,3))
for k in range(4):
    b=bruit(n,5,.6,5); nb=R.integers(4,7); ph=R.random()*6; et=0
    lob=sum(np.exp(-((np.angle(np.exp(1j*(th-ph-2*np.pi*q/nb-R.normal()*.25)))/R.uniform(.10,.22))**2))*np.clip(1-r/R.uniform(.45,.95),0,1) for q in range(nb))
    c=np.exp(-(r/.23)**2)*1.5+lob*(.35+.9*b)*1.1; c=np.clip(c*(.6+.7*b),0,2)*np.clip((1-r)*4,0,1); f=np.dstack([np.clip(c*1.6,0,1),np.clip(c**1.5*1.0,0,1),np.clip(c**2.6*.7,0,1)]); i,j=divmod(k,2); F[i*n:i*n+n,j*n:j*n+n]=f
sauve("eclair.png",F)
# impacts : couleur+alpha et relief
def relief(nom,h,f=3.0):
    gy,gx=np.gradient(gf(h,1)*f*n/32); q=np.sqrt(gx**2+gy**2+1); sauve(nom,np.dstack([(-gx/q)*.5+.5,(gy/q)*.5+.5,(1/q)*.5+.5]))
def impact(nom,trou,cr,cc,ce,irr,fis=0,metal=0):
    b=bruit(n,5,.6,5); b2=bruit(n,5,.7,10); rr=r*(1+irr*(b-.5)*2)
    if fis: rr=rr*(1-.45*np.clip(np.cos(th*fis+6*b)**12,0,1))
    A=np.clip((cr-rr)/.12,0,1); T=np.clip((trou-rr)/.05,0,1); col=np.array(ce)*(.7+.6*b2[...,None]); mid=np.clip((cr*.62-rr)/.1,0,1)[...,None]; col=col*(1-mid)+np.array(cc)*(.6+.7*b2[...,None])*mid; col=col*(1-T[...,None])+.015*T[...,None]
    ale=np.maximum(A*(.55+.45*b2),T); 
    if metal: an=np.exp(-((rr-trou*1.35)/.07)**2)[...,None]; col=col*(1-an*.8)+.62*an*.8; ale=np.maximum(ale,an[...,0])
    ale*=np.clip((1-r)*5,0,1); sauve(nom+".png",col,ale); relief(nom+"_n.png",-1.0*np.clip((cr-rr)/cr,0,1)**.7+.5*np.exp(-((rr-trou*1.4)/.09)**2)*(1+metal)+.25*b2*A)
impact("impact_pierre",.16,.75,(.62,.60,.56),(.45,.43,.40),.45,7)
impact("impact_bois",.15,.52,(.55,.38,.22),(.20,.13,.08),.55,5)
impact("impact_metal",.17,.42,(.12,.11,.10),(.10,.09,.085),.12,0,1)
impact("impact_terre",.14,.85,(.09,.065,.045),(.13,.10,.07),.6)
# faisceau de la lampe
b=bruit(n,3,.5,3); g=.55*np.exp(-(r/.22)**2)+.55*np.clip(1-r/.9,0,1)**.8*(.85+.15*np.cos(r*34)*np.exp(-r*3))+.10*np.exp(-((r-.78)/.05)**2); g*=np.clip((.97-r)*9,0,1)*(.93+.07*b); sauve("faisceau.png",np.dstack([g,g*.975,g*.9]))
sauve("vignette.png",np.ones((n,n)),np.clip(gf(np.clip(r-.45,0,1)**1.5*1.6*(.7+.5*bruit(n)),3),0,1))
# voile de blessure : arc dirigé vers le haut de l'image
an=np.abs(np.angle(np.exp(1j*(th+np.pi/2)))); q=np.exp(-(an/.62)**2)*np.clip((r-.52)/.42,0,1)**1.4*(.55+.7*bruit(n)); sauve("blessure.png",np.ones((n,n)),np.clip(gf(q,2),0,1))
