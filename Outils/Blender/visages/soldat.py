import numpy as np; from PIL import Image,ImageDraw,ImageFilter; from lire import *
T=2048; P,N,U,I,_=mesh('Infecte_Soldat'); V=np.c_[-P[:,0],P[:,1],P[:,2]]/1000; N=np.c_[-N[:,0],N[:,1],N[:,2]]
px=400+(V[:,0]+.0242)/.28*800; py=400-(V[:,2]-1.7090)/.28*800
tri=[t for t in I if py[t].min()<790]; print('triangles tete',len(tri))
# tampon de profondeur vu de face
Z=np.full((800,800),9.); A=np.full((T,T,7),np.nan,'f4')
def raster(p,at,H,W,f):
    x0,y0=np.floor(p.min(0)).astype(int); x1,y1=np.ceil(p.max(0)).astype(int); x0=max(x0,0);y0=max(y0,0);x1=min(x1,W-1);y1=min(y1,H-1)
    if x1<x0 or y1<y0: return
    X,Y=np.meshgrid(np.arange(x0,x1+1),np.arange(y0,y1+1)); a,b,c=p; d=(b[0]-a[0])*(c[1]-a[1])-(c[0]-a[0])*(b[1]-a[1])
    if abs(d)<1e-9: return
    w1=((X-a[0])*(c[1]-a[1])-(c[0]-a[0])*(Y-a[1]))/d; w2=((b[0]-a[0])*(Y-a[1])-(X-a[0])*(b[1]-a[1]))/d; w0=1-w1-w2; m=(w0>=-.02)&(w1>=-.02)&(w2>=-.02)
    f(Y[m],X[m],w0[m][:,None]*at[0]+w1[m][:,None]*at[1]+w2[m][:,None]*at[2])
def fz(y,x,v): Z[y,x]=np.minimum(Z[y,x],v[:,0])
def fa(y,x,v): A[y,x]=v
at=np.c_[px,py,V,N[:,1],N[:,0]]
for t in tri:
    raster(np.c_[px[t],py[t]],V[t][:,1:2],800,800,fz); raster(np.c_[U[t][:,0]*T-.5,(1-U[t][:,1])*T-.5],at[t],T,T,fa)
ok=~np.isnan(A[...,0]); X,Y=A[...,0],A[...,1]
poly=[(215,330),(172,350),(182,480),(230,572),(258,650),(305,715),(380,757),(430,768),(500,757),(562,715),(608,650),(632,577),(702,500),(712,360),(667,338),(642,180),(540,80),(440,58),(330,80),(238,180)]
q=Image.new('L',(800,800),0); ImageDraw.Draw(q).polygon(poly,fill=255); q=np.asarray(q)>0
xi=np.clip(np.nan_to_num(X),0,799).astype(int); yi=np.clip(np.nan_to_num(Y),0,799).astype(int)
vis=ok&(A[...,3]<Z[yi,xi]+.008)&q[yi,xi]; ax=(np.nan_to_num(X)-435)/800*.28; ay=np.nan_to_num(A[...,3])+.10; print('axe y',np.nanmean(A[...,3][vis]),np.nanmin(A[...,3][ok&(Y<300)]),np.nanmax(A[...,3][ok&(Y<300)])); ym=(np.nanmin(A[...,3][ok&(Y<300)])+np.nanmax(A[...,3][ok&(Y<300)]))/2; ay=np.nan_to_num(A[...,3])-ym; tete=(ok&(Y<555))|vis|(ok&(Y<660)&((ax/.080)**2+(ay/.088)**2<1))
# déformation : repères du soldat -> repères de l'écorché (retourné)
D=np.array([(340,436),(535,446),(340,398),(535,400),(420,560),(425,598),(330,668),(420,664),(510,668),(430,762),(440,65),(430,220),(220,350),(665,350),(245,620),(622,620),(300,300),(570,300)],float)
S=np.array([(320,411),(530,416),(320,380),(530,382),(428,540),(430,582),(335,665),(420,664),(495,665),(425,735),(410,65),(420,220),(182,345),(632,345),(243,600),(568,600),(280,290),(560,290)],float)
par=[1,0,3,2,4,5,8,7,6,9,10,11,13,12,15,14,17,16]; S=np.c_[800-S[par,0],S[par,1]]
def K(a,b): r=((a[:,None]-b[None])**2).sum(2); return r*np.log(r+1e-9)
n=len(D); M=np.zeros((n+3,n+3)); M[:n,:n]=K(D,D)+np.eye(n)*50; M[:n,n:]=np.c_[np.ones(n),D]; M[n:,:n]=M[:n,n:].T; co=np.linalg.solve(M,np.r_[S,np.zeros((3,2))])
src=np.asarray(Image.open('plat_Ecorche_0.png').convert('RGB').transpose(Image.FLIP_LEFT_RIGHT),'f4')/255
idx=np.where(tete); pt=np.c_[X[idx],Y[idx]]; q2=np.concatenate([K(p,D)@co[:n]+np.c_[np.ones(len(p)),p]@co[n:] for p in np.array_split(pt,40)])
def bil(im,p):
    x=np.clip(p[:,0],0,798.9); y=np.clip(p[:,1],0,798.9); a=x.astype(int); b=y.astype(int); u=(x-a)[:,None]; v=(y-b)[:,None]; return (im[b,a]*(1-u)+im[b,a+1]*u)*(1-v)+(im[b+1,a]*(1-u)+im[b+1,a+1]*u)*v
def bruit(p,f,g=0):
    p=p*f+g*17.3; i=np.floor(p).astype(np.int64); r=p-i; r=r*r*(3-2*r); s=0
    for k in range(8):
        o=np.array([k&1,k>>1&1,k>>2&1]); j=i+o; h=(j[:,0]*374761393+j[:,1]*668265263+j[:,2]*2147483647+g*1013)&0xffffffff; h=((h^(h>>13))*1274126177)&0xffffffff; h=((h^(h>>16))&0xffff)/65535; s=s+h*np.prod(np.where(o,r,1-r),axis=1)
    return s-.5
pos=A[idx][:,2:5].astype(float); nf=-A[idx][:,5]; w=np.clip((nf-.12)/.35,0,1)*vis[idx]; w=(w*w*(3-2*w))[:,None]
im=np.asarray(Image.open('neuf/Infecte_Soldat_corps_diff.png').convert('RGB'),'f4')/255
ton=np.array([.62,.52,.47]); f=bil(src,q2); fond=ton*(1+.25*bruit(pos,45)[:,None]+.18*bruit(pos,130,1)[:,None])
f=f*w+fond*(1-w)
# peau grise, verdâtre par plaques ; veines ; pores
lum=f@np.array([.3,.59,.11]); f=f*.72+lum[:,None]*np.array([.98,1.0,.93])*.28; f*=np.array([.86,.87,.84]); pl=np.clip(bruit(pos,22,2)*2.2,0,1)[:,None]; f=f*(1-pl*.35)+f*np.array([.72,.80,.66])*pl*.35
v=np.abs(bruit(pos+.006*np.c_[bruit(pos,90,3),bruit(pos,90,4),bruit(pos,90,5)],52,6)); vv=np.clip(1-v/.022,0,1)*np.clip(bruit(pos,14,7)*3,0,1); f*=1-(vv*.13)[:,None]*np.array([1.,.75,.65]); f*=1+.10*bruit(pos,900,8)[:,None]
# coupe militaire : poils ras au-dessus de la ligne des cheveux, tour des oreilles
y=pt[:,1]; x=pt[:,0]; dos=np.clip((pos[:,1]+.115)/.03,0,1); ligne=165+dos*330+14*bruit(pos,120,9)+30*(np.abs(x-440)>175); ch=np.clip((ligne-y)/26,0,1); ch*=1-np.clip(1-np.abs(x-440)/1e3,0,0); ch*=np.where(((x<216)|(x>668))&(y>335),0,1)
gr=np.clip(.62+1.5*bruit(pos*np.array([1,1,.45]),1300,10)+.5*bruit(pos,240,11),0,1); f=f*(1-(ch*gr*.82)[:,None])+np.array([.085,.075,.065])*(ch*gr*.82)[:,None]
# sourcils
so=np.maximum(np.exp(-((x-340)/42)**2-((y-392)/9)**2),np.exp(-((x-532)/42)**2-((y-394)/9)**2))*w[:,0]*np.clip(.6+1.6*bruit(pos,1100,12),0,1); f=f*(1-so[:,None]*.75)+np.array([.10,.085,.07])*so[:,None]*.75
im[idx]=np.clip(f,0,1)
def etale(im,ok,k=6):
    ok=ok.copy()
    for _ in range(k):
        for dy,dx in((0,1),(0,-1),(1,0),(-1,0)):
            o2=np.roll(ok,(dy,dx),(0,1)); m=o2&~ok&libre; im[m]=np.roll(im,(dy,dx),(0,1))[m]; ok|=m
    return im
# texels libres : hors de tout triangle du corps
occ=np.zeros((T,T),bool)
def fo(y,x,v): occ[y,x]=True
for t in I: raster(np.c_[U[t][:,0]*T-.5,(1-U[t][:,1])*T-.5],at[t],T,T,fo)
libre=~occ; im=etale(im,tete)
Image.fromarray((im*255+.5).astype('u1')).save('neuf/Infecte_Soldat_corps_diff.png')
no=np.asarray(Image.open('neuf/Infecte_Soldat_corps_normal.png').convert('RGB'),'f4')/255*2-1
L=(im@np.array([.3,.59,.11],'f4')); b=np.asarray(Image.fromarray((L*255).astype('u1')).filter(ImageFilter.GaussianBlur(7)),'f4')/255; h=np.clip(L-b,-.2,.2)*1.6
gx=(np.roll(h,-1,1)-np.roll(h,1,1)); gy=(np.roll(h,-1,0)-np.roll(h,1,0)); d=np.dstack([-gx*1.3,gy*1.3,np.ones_like(gx)]); 
k=.35; m=tete; nn=no.copy(); nn[m]=np.c_[no[m][:,0]*k+d[m][:,0],no[m][:,1]*k+d[m][:,1],np.ones(m.sum())]; nn/=np.linalg.norm(nn,axis=2,keepdims=True); nn=etale(nn,tete)
Image.fromarray(((nn*.5+.5)*255+.5).astype('u1')).save('neuf/Infecte_Soldat_corps_normal.png'); print('ok',tete.sum(),vis.sum())
