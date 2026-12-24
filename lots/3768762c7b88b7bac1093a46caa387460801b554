import sys,numpy as np; sys.path.insert(0,'/tmp/claude-0/s/856564966519/scratchpad/mha')
from lire import *; from PIL import Image
def rendu(m,subs,ax,sg,zmin,taille,tex,flip=False,centre=None):
    P=m['ch'][0]; U=m['ch'][4]; im=np.zeros((taille,taille,3)); zb=np.full((taille,taille),-1e9)
    h=1-ax if ax<2 else 0
    zmax=P[:,2].max(); e=(zmax-zmin)/taille
    for q in subs:
        fb,c,bv=m['subs'][q]; T=(m['I'][fb//m['bs']:fb//m['bs']+c]+bv).reshape(-1,3); t=tex[q]; H,W=t.shape[:2]
        for a in T:
            p=P[a]
            if p[:,2].max()<zmin: continue
            x=(p[:,h]*(sg if ax==0 else -sg)-(centre or 0))/e+taille/2; y=(zmax-p[:,2])/e; d=p[:,ax]*sg
            x0,x1=int(max(0,x.min())),int(min(taille-1,x.max()+1)); y0,y1=int(max(0,y.min())),int(min(taille-1,y.max()+1))
            if x1<=x0 or y1<=y0: continue
            X,Y=np.meshgrid(np.arange(x0,x1+1),np.arange(y0,y1+1))
            D=(x[1]-x[0])*(y[2]-y[0])-(x[2]-x[0])*(y[1]-y[0])
            if abs(D)<1e-9: continue
            b=((X-x[0])*(y[2]-y[0])-(x[2]-x[0])*(Y-y[0]))/D; c2=((x[1]-x[0])*(Y-y[0])-(X-x[0])*(y[1]-y[0]))/D; a0=1-b-c2
            ok=(a0>=-1e-3)&(b>=-1e-3)&(c2>=-1e-3); z=a0*d[0]+b*d[1]+c2*d[2]; ok&=z>zb[Y,X]
            u=U[a]; uu=a0*u[0,0]+b*u[1,0]+c2*u[2,0]; vv=a0*u[0,1]+b*u[1,1]+c2*u[2,1]
            if not flip: vv=1-vv
            col=t[(vv%1*H).astype(int)%H,(uu%1*W).astype(int)%W]
            zb[Y[ok],X[ok]]=z[ok]; im[Y[ok],X[ok]]=col[ok]
    return Image.fromarray(im.astype('u1'))
