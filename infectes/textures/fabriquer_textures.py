# Textures de sang et de bruit, entièrement calculées (aucune source extérieure). python3 fabriquer_textures.py
import numpy as np, os
from PIL import Image, ImageFilter
D=os.path.dirname(os.path.abspath(__file__)); r=np.random.default_rng(7)
def fbm(n,f0,oct=5,g=.5):
    a=np.zeros((n,n)); w=1; t=0
    for o in range(oct):
        f=f0*2**o; k=r.random((f,f)); x=np.arange(n)*f/n; i=x.astype(int); u=x-i; u=u*u*(3-2*u); j=(i+1)%f
        X=k[np.ix_(i,i)]*(1-u)[:,None]*(1-u)[None]+k[np.ix_(j,i)]*u[:,None]*(1-u)[None]+k[np.ix_(i,j)]*(1-u)[:,None]*u[None]+k[np.ix_(j,j)]*u[:,None]*u[None]
        a+=X*w; t+=w; w*=g
    return a/t
def worley(n,f):
    p=(np.stack(np.meshgrid(np.arange(f),np.arange(f),indexing='ij'),-1)+r.random((f,f,2)))/f; q=np.arange(n)/n; m=np.full((n,n),9.)
    for a in p.reshape(-1,2):
        dx=abs(q-a[0]); dx=np.minimum(dx,1-dx); dy=abs(q-a[1]); dy=np.minimum(dy,1-dy); m=np.minimum(m,dx[:,None]**2+dy[None]**2)
    return np.clip(np.sqrt(m)*f,0,1)
def etale(a): return (a-a.min())/(a.max()-a.min())
n=512
b=np.stack([etale(fbm(n,4,6)),etale(fbm(n,16,5,.7)),worley(n,24),etale(fbm(n,3,4))],-1)
Image.fromarray((b*255).astype('uint8')).save(D+'/bruit.png')
def eclabousure(n,genre):
    y,x=np.mgrid[0:n,0:n]/n-.5; h=np.zeros((n,n))
    N=fbm(n,5,5); N2=fbm(n,14,4)
    def disque(cx,cy,ra,al=1,an=0,force=1):
        nonlocal h
        c,s=np.cos(an),np.sin(an); u=(x-cx)*c+(y-cy)*s; v=-(x-cx)*s+(y-cy)*c
        d=np.sqrt((u/al)**2+v**2)/ra; h=np.maximum(h,force*np.clip(1.25-d,0,1))
    if genre=='flaque':
        d=np.hypot(x,y)*(1+.9*(N-.5)+.35*(N2-.5)); h=np.clip((.33-d)*7,0,1)
        for i in range(50):
            a=r.random()*6.28; R=.3+.17*r.random(); disque(R*np.cos(a),R*np.sin(a),r.uniform(.003,.012))
    elif genre=='jet': # traînée orientée vers +x
        for i in range(190):
            t=r.random()**1.4; X=-.4+.85*t; Y=r.normal(0,.03+.13*t); ra=r.uniform(.004,.024)*(1.15-t*.8); disque(X,Y,ra,r.uniform(1,3.4),np.arctan2(Y,X+.5)+r.normal(0,.12),1)
        for i in range(14): disque(-.36+r.random()*.18,r.normal(0,.03),r.uniform(.02,.045),1.5)
    else: # gouttes
        for i in range(11): disque(r.normal(0,.07),r.normal(0,.07),r.uniform(.03,.09))
        for i in range(150):
            a=r.random()*6.28; R=.08+.38*r.random()**1.5; disque(R*np.cos(a),R*np.sin(a),r.uniform(.003,.018)*(1.2-R),r.uniform(1,2.6),a)
    h=np.clip(h+.35*(N2-.5)*(h>0),0,1)
    al=np.clip((h-.22)*9,0,1); al*=np.clip((.5-np.maximum(abs(x),abs(y)))*30,0,1)
    ep=np.clip((h-.2)/.8,0,1)
    c=np.stack([.13-.095*ep+.03*N,.008-.004*ep,.006-.003*ep],-1)
    c=np.clip(c,0,1)
    rgb=np.where(c<=.0031308,c*12.92,1.055*c**(1/2.4)-.055)
    im=np.concatenate([rgb,(al*.96)[...,None]],-1); Image.fromarray((im*255).astype('uint8')).save(f'{D}/sang_{genre}.png')
    # normale depuis l'épaisseur
    H=np.array(Image.fromarray((ep*255).astype('uint8')).filter(ImageFilter.GaussianBlur(2)))/255.
    gy,gx=np.gradient(H); k=9; nn=np.stack([-gx*k,gy*k,np.ones_like(H)],-1); nn/=np.linalg.norm(nn,axis=-1,keepdims=True)
    Image.fromarray(((nn*.5+.5)*255).astype('uint8')).save(f'{D}/sang_{genre}_n.png')
for g in ['flaque','jet','gouttes']: eclabousure(512,g)
o=np.zeros((8,8,3),'uint8'); o[...,0]=255; o[...,1]=95; Image.fromarray(o).save(D+'/sang_orm.png')
# grumes de sang en vol : 4 formes sur une bande
A=np.zeros((128,512))
for k in range(4):
    y,x=np.mgrid[0:128,0:128]/128-.5; N=fbm(128,4,4); h=np.zeros((128,128))
    for i in range(9):
        cx,cy=r.normal(0,.13,2); h=np.maximum(h,np.clip(1.3-np.hypot(x-cx,y-cy)/r.uniform(.03,.13),0,1))
    h*=np.clip((.5-np.hypot(x,y))*8,0,1); A[:,k*128:k*128+128]=np.clip((h+.8*(N-.5)*(h>0)-.2)*3,0,1)
im=np.zeros((128,512,4),'uint8'); im[...,:3]=255; im[...,3]=A*255; Image.fromarray(im).save(D+'/gerbe.png')
