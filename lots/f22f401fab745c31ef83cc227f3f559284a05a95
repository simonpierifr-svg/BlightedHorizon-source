import numpy as np,json,sys
from PIL import Image,ImageDraw,ImageFilter
from scipy.ndimage import map_coordinates,distance_transform_edt,gaussian_filter
from scipy.spatial import cKDTree
R=int(sys.argv[1]) if len(sys.argv)>1 else 4096
D=np.load('geo.npz'); J={k:np.array(v) for k,v in json.loads(str(D['joints'])).items()}; j=lambda n:J[n+'.L']; norm=lambda v:v/np.linalg.norm(v)
nT=D['dT'];AX=D['AX'];C=D['COTE'];H=D['H']; rng=np.random.default_rng(11); K=R/4096
vol=rng.random((64,64,64),dtype='f4')
def bruit(p,f,o=1,g=.5):
    r=0;a=1;t=0
    for i in range(o): r=r+a*map_coordinates(vol,((p*f*2**i)+i*7.3).T%64,order=1,mode='grid-wrap',output='f4'); t+=a; a*=g
    return r/t
def lisse(x,a,b): t=np.clip((x-a)/(b-a),0,1); return t*t*(3-2*t)
def raster(n):
    P,T,U=D[n+'P'],D[n+'T'],D[n+'U']; N=np.zeros_like(P); f=np.cross(P[T[:,1]]-P[T[:,0]],P[T[:,2]]-P[T[:,0]])
    for k in range(3): np.add.at(N,T[:,k],f)
    N/=np.maximum(np.linalg.norm(N,axis=1,keepdims=True),1e-12)
    pos=np.zeros((R,R,3),'f4'); nor=np.zeros((R,R,3),'f4'); m=np.zeros((R,R),bool)
    for t,u in zip(T,U):
        q=np.c_[u[:,0]*R,(1-u[:,1])*R]; x0,y0=np.maximum(np.floor(q.min(0)).astype(int)-1,0); x1,y1=np.minimum(np.ceil(q.max(0)).astype(int)+1,R)
        if x1<=x0 or y1<=y0: continue
        d=(q[1,1]-q[2,1])*(q[0,0]-q[2,0])+(q[2,0]-q[1,0])*(q[0,1]-q[2,1])
        if abs(d)<1e-9: continue
        gx,gy=np.meshgrid(np.arange(x0,x1)+.5,np.arange(y0,y1)+.5)
        a=((q[1,1]-q[2,1])*(gx-q[2,0])+(q[2,0]-q[1,0])*(gy-q[2,1]))/d; b=((q[2,1]-q[0,1])*(gx-q[2,0])+(q[0,0]-q[2,0])*(gy-q[2,1]))/d; c=1-a-b; k=(a>-.02)&(b>-.02)&(c>-.02)
        if not k.any(): continue
        w=np.stack([a[k],b[k],c[k]],1); s=(slice(y0,y1),slice(x0,x1)); pos[s][k]=w@P[t]; nor[s][k]=w@N[t]; m[s]|=k
    return pos,nor,m
def ecrire(nom,m,col,h,lis,ao,ech,met=None):
    # col sRGB 0-1, h en mètres, ech = mètres par pixel
    ii=distance_transform_edt(~m,return_distances=False,return_indices=True); 
    e=lambda a:a[ii[0],ii[1]]
    Image.fromarray((np.clip(e(col),0,1)*255+.5).astype('u1')).save(nom+'_diff.png')
    h=e(h); gx=np.gradient(h,axis=1)/ech; gy=-np.gradient(h,axis=0)/ech; n=np.stack([-gx,-gy,np.ones_like(gx)],-1); n/=np.linalg.norm(n,axis=-1,keepdims=True)
    Image.fromarray(((n*.5+.5)*255+.5).astype('u1')).save(nom+'_normal.png')
    mk=np.zeros((R,R,4),'f4'); mk[...,0]=0 if met is None else e(met); mk[...,1]=e(ao); mk[...,2]=.5; mk[...,3]=e(lis)
    Image.fromarray((np.clip(mk,0,1)*255+.5).astype('u1'),'RGBA').resize((R//2,R//2),Image.BOX).save(nom+'_mask.png'); print(nom,'ok',flush=True)
def plein(m,v,d=0.): a=np.full(m.shape+v.shape[1:],d,'f4'); a[m]=v; return a
def tissage(p,n): pass
def peau():
    P,N,m=raster('tout'); p=P[m]; n=N[m]; ys,xs=np.nonzero(m); vv=1-(ys+.5)/R; bras=vv>.72
    em,ea=float(D['em'])/10,float(D['ea'])/10
    ech_main=1/(em*0+3.0); 
    # échelle réelle
    ech=np.linalg.norm(np.gradient(P,axis=1),axis=-1)[m]; e1=np.median(ech[~bras]); e2=np.median(ech[bras]); print('mm/px',e1*1e3,e2*1e3)
    dors=n@nT; base=np.array([.70,.515,.415]); 
    tache=bruit(p,45,4); fin=bruit(p,420,3); h=np.zeros(len(p),'f4')
    rouge=np.zeros(len(p),'f4'); pli=np.zeros(len(p),'f4'); ongle=np.zeros(len(p),'f4')
    # articulations : plis sur le dessus, sillons dessous, rougeur
    for f in '12345':
        ks=['1_2','1_3','1_4'] if f=='1' else [f+'_1',f+'_2',f+'_3']; pts=[j('Finger_'+k) for k in ks]+[J['bout'+f]]
        for i in (1,2):
            q=pts[i]; a=norm(norm(pts[i+1]-q)+norm(q-pts[i-1])); r=p-q; t=r@a; lat=np.linalg.norm(r-t[:,None]*a,axis=1); z=(np.abs(t)<.013)&(lat<.013)
            rz=r[z]; tz=t[z]; nd=norm(nT-a*(nT@a)) if f!='1' else norm(np.array([.16,.58,.8])-a*(np.array([.16,.58,.8])@a)); cd=(n[z]@nd); cote=rz@np.cross(a,nd)
            on=.0013*np.sin(cote*260+i*2+int(f))+.0042*(bruit(p[z],170,3)-.5)
            dz=lisse(cd,.05,.6); pz=0
            for k,(o,am,la) in enumerate([(-.0062,.05,.0005),(-.0039,.11,.0005),(-.0018,.22,.0006),(.0001,.13,.0004),(.0016,.24,.0006),(.0037,.10,.0005),(.0056,.05,.0005)]):
                pz=pz+am*np.exp(-((tz-o*(1+.25*np.abs(cote/.007)**2)-on*(.4+.2*k%3))/la)**2)
            sz=lisse(-cd,.0,.5); ps=.30*np.exp(-((tz-.35*on)/.0010)**2)+.12*np.exp(-((tz-.0024-.4*on)/.0008)**2)
            bosse=np.exp(-(tz/.006)**2)*dz; h[z]+=(.00045*bosse-.0008*(pz*dz+ps*sz)).astype('f4'); pli[z]+=(pz*dz+ps*sz).astype('f4'); rouge[z]+=(.8*np.exp(-(tz/.0055)**2)*dz).astype('f4')
        b=J['bout'+f]; d=np.linalg.norm(p-b,axis=1); rouge+=.55*np.exp(-(d/.011)**2)
    # cellules de la peau
    tk=[]; 
    for sel,ec in((~bras,.00055),(bras,.0011)):
        q=p[sel]; g=rng.choice(len(q),min(len(q),int(sel.sum()*(np.median(ech[sel])/ec)**2*1.3)),replace=False); kd=cKDTree(q[g]); dd=np.empty((len(q),2),'f4')
        for s in range(0,len(q),2000000): dd[s:s+2000000]=kd.query(q[s:s+2000000]+ (rng.random((len(q[s:s+2000000]),3))-.5)*ec*.10,k=2,workers=4)[0]
        ar=np.clip((dd[:,1]-dd[:,0])/(ec*.45),0,1); hh=np.zeros(len(q)); h[sel]+=((ar**.6-1)*(.000045 if ec<.001 else .00006)).astype('f4')
    # veines et tendons
    veine=np.zeros(len(p),'f4'); s=(H-p)@AX; ang=np.arctan2((p-H)@C,(p-H)@nT)
    for k,(a0,am,fr,o,la,amp) in enumerate([(.35,.30,28,0,.0021,.0010),(-.5,.35,22,2,.0018,.0008),(1.2,.25,30,1,.0016,.0007),(2.6,.25,26,4,.0019,.0009),(-2.3,.35,20,3,.0016,.0007),(0.0,.5,16,5,.0012,.0005)]):
        c=a0+am*np.sin(s*fr+o)+.12*np.sin(s*fr*2.7+k); da=np.abs((ang-c+np.pi)%(2*np.pi)-np.pi)*.027; v=np.exp(-(da/la)**2)*lisse(s,-.02,.03); veine=np.maximum(veine,v*amp/.001); h+=(v*amp*.55).astype('f4')
    # ongles : îlot d'origine
    o=Image.open('/tmp/claude-0/s/856564966519/scratchpad/hbm/mpfb2/src/mpfb/data/textures/mpfb_fingernails.jpg').convert('L'); oa=np.asarray(o,'f4')/255; M0=np.load('main1.npz'); 
    mt=M0['FT'];VT=M0['VT']; il=np.array([VT[[i for i in t if i>=0]].mean(0)[1]>.5 for t in mt]); am=VT[[i for t in mt[~il] for i in t if i>=0]].min(0)
    uo=((xs+.5)/R-.005)/float(D['em'])+am[0]; vo=(vv-.005)/float(D['em'])+am[1]; ongle=np.where(bras,0,map_coordinates(oa,[(1-vo)*oa.shape[0]-.5,uo*oa.shape[1]-.5],order=1,mode='nearest')); ongle=lisse(ongle,.4,.75)
    oimg=plein(m,ongle.astype('f4')); d_in=(distance_transform_edt(oimg>.5)*e1)[m]; d_out=(distance_transform_edt(oimg<.5)*e1)[m]*(~bras)+bras
    # assombrissement libre : bord côté bout du doigt
    kb=cKDTree(np.array([J['bout'+f] for f in '12345'])); db,ib=kb.query(p)
    col=np.tile(base,(len(p),1)).astype('f4'); paume=lisse(-dors,.05,.7)
    col*=(1+.16*(tache-.5)*2)[:,None]; col+=np.outer(tache-.5,[.07,-.03,-.03])
    col=col*(1-paume[:,None]*.55)+np.array([.78,.575,.475])*(paume[:,None]*.55)
    r=np.clip(rouge,0,1)[:,None]*.55; col=col*(1-r)+col*np.array([1.04,.80,.76])*r
    v=veine[:,None]*.30; col=col*(1-v)+col*np.array([.80,.90,.96])*v
    tr=.6*lisse(bruit(p,420,2),.72,.80)*lisse(dors,-.2,.4); col*=1-tr[:,None]*np.array([.22,.32,.38])   # taches de rousseur
    col*=(1+.10*(fin-.5)*2)[:,None]; cr=np.clip(-h/.00035,0,1); col*=1-cr[:,None]*np.array([.30,.42,.46])
    # terre et crasse dans les creux et par plaques
    sale=np.clip(lisse(bruit(p,60,4),.47,.66)*.55+lisse(bruit(p+3,160,3),.5,.7)*.25+pli*.22,0,1); sale=np.clip(sale+.25*np.exp(-(db/.012)**2),0,1)*(1-.55*bras); col=col*(1-.52*sale[:,None])+np.array([.23,.17,.12])*(.52*sale[:,None])
    # ongle : rose pâle, lunule, liseré terreux
    on=ongle[:,None]; lun=0; co=np.array([.78,.60,.52])*(1+.08*(fin-.5))[:,None]; strie=.5+.5*np.sin((p@C)*9000); co=co*(1-.05*strie[:,None]); bordn=np.exp(-(d_in/.00045)**2)[:,None]; co=co*(1-.55*bordn)+np.array([.16,.11,.08])*.55*bordn; co=co*(1-.18*sale[:,None])
    col=col*(1-on)+co*on; h=h*(1-ongle)+ongle*(.00012*np.minimum(d_in/.0008,1)); cut=np.exp(-(d_out/.0007)**2)*(1-ongle); h-=(.00016*cut).astype('f4'); col*=1-.20*cut[:,None]*np.array([.7,1,1])
    # poils de l'avant-bras
    im=Image.new('L',(R,R),0); dr=ImageDraw.Draw(im); sel=np.nonzero(bras&(dors>-.5))[0]; sel=np.concatenate([sel,np.nonzero(~bras&(s>-.01)&(dors>0))[0]])
    PU=None
    for i in rng.choice(sel,int(4200)):
        x,y=xs[i],ys[i]; L=(rng.uniform(3.,8.)/1000/e2 if bras[i] else rng.uniform(3.,6.)/1000/e1); a=(rng.normal(np.pi+.25,.35) if bras[i] else rng.normal(np.pi*.5,.4)); c=rng.normal(0,.35); pt=[(x+L*t*np.cos(a+c*t),y+L*t*np.sin(a+c*t)) for t in np.linspace(0,1,6)]; dr.line(pt,fill=int(rng.uniform(60,190)),width=1)
    po=np.asarray(im,'f4')[m]/255; po*=lisse(dors,-.6,.1); col=col*(1-.45*po[:,None])+np.array([.17,.115,.075])*(.45*po[:,None]); h+=(po*.00005).astype('f4')
    # sang séché : éclaboussures et coulures
    g=bruit(p*[1,1,1],75,4)*.72+bruit(p,300,2)*.28; zo=lisse(bruit(p+9,18,2),.50,.70); zo=zo*(.35+.65*(~bras)); sg=lisse(g,.57,.70)*zo; gout=lisse(bruit(p+5,240,1),.90,.96)*.5*(~bras); sg=np.clip(sg*(.6+.6*bruit(p+1,700,2))+gout*zo,0,1)*(1-.5*ongle); col=col*(1-.86*sg[:,None])+np.array([.225,.052,.034])*(.86*sg*(.75+.5*fin))[:,None]; h+=(sg*.00005).astype('f4')
    lis=.40+.10*(tache-.5)-.12*sale+.05*rouge.clip(0,1)+.22*ongle*(1-.5*sale)+.18*sg-.12*cr+.05*(fin-.5); ao=1-.45*cr
    E=np.full((R,R),e1,'f4'); E[:int(R*.28)]=e2
    ecrire('Bras_peau',m,plein(m,np.clip(col,0,1).astype('f4')),plein(m,h),plein(m,lis.astype('f4')),plein(m,ao.astype('f4'),1),E)
def gant():
    P,N,m=raster('gant'); p=P[m]; n=N[m]; e=np.median(np.linalg.norm(np.gradient(P,axis=1),axis=-1)[m]); print('gant mm/px',e*1e3); s=(H-p)@AX
    dors=(n@nT); dors=gaussian_filter(np.where(m,plein(m,dors.astype('f4')),0),9*K)/np.maximum(gaussian_filter(m.astype('f4'),9*K),1e-3); dv=dors[m]
    db=(distance_transform_edt(m)*e)[m]; ys,xs=np.nonzero(m)
    # couture : distance à la limite dos / paume
    cuir=dors<.12; dc=np.where(cuir,distance_transform_edt(cuir),-distance_transform_edt(~cuir))[m]*e; cu=dc>0
    x=(p@C); y=(p@AX); fin=bruit(p,500,3); gros=bruit(p,40,4)
    w=.00062; t1=np.sin(xs*e/w*2*np.pi*.5+np.floor(ys*e/w)*np.pi)*.5+.5; t2=np.sin(ys*e/w*2*np.pi)*.5+.5
    toile=.55*t1*t2+.45*np.maximum(t1*.8,t2*.6)
    q=p; g=rng.choice(len(q),int(len(q)*(e/.0008)**2*1.2),replace=False); dd=cKDTree(q[g]).query(q,k=2,workers=4)[0]; grain=np.clip((dd[:,1]-dd[:,0])/.00045,0,1)**.5
    h=np.where(cu,grain*.00010,toile*.00016).astype('f4'); col=np.where(cu[:,None],np.array([.255,.205,.150])*(1+.30*(gros-.5)*2)[:,None]*(.80+.25*grain)[:,None],np.array([.150,.155,.140])*(.62+.55*toile)[:,None]*(1+.22*(gros-.5)*2)[:,None])
    def couture(d,o,le,pas=.0030):   # points de fil le long d'une ligne d=0
        t=(le/pas)%1; k=np.exp(-((d-o)/.00042)**2)*lisse(np.minimum(t,1-t),.10,.2); return k
    le=y+.35*x
    h-=(.00035*np.exp(-(dc/.0005)**2)).astype('f4'); col*=(1-.45*np.exp(-(dc/.0006)**2))[:,None]
    fils=np.maximum(couture(dc,.0018,le),couture(dc,.0034,le+.0012))*(np.abs(s-.018)>.0105); 
    # ourlets
    ang=np.arctan2(p@C-(H@C),p@nT-(H@nT))
    fils=np.maximum(fils,couture(db,.0042,x+ys*e*.7)); h+=(.00022*lisse(.0050-db,-.0006,.0006)).astype('f4'); 
    # renfort de paume
    r=p-(H+AX*.052+C*.004-nT*.02); el=np.sqrt(((r@AX)/.030)**2+((r@C)/.030)**2); dr=(el-1)*.030; rp=cu&(dv<-.35); k=rp*lisse(-dr,-.0003,.0004); h+=(k*.00035).astype('f4'); col=col*(1-.30*k[:,None]); fils=np.maximum(fils,rp*couture(-dr,.0018,np.arctan2(r@C,r@AX)*.030))
    # coque des jointures, caoutchouc strié
    kn=[j('Finger_%d_1'%f) for f in(2,3,4,5)]; seg=np.full(len(p),9.,'f4'); 
    for a,b in zip(kn[:-1],kn[1:]): t=np.clip(((p-a)@(b-a))/((b-a)@(b-a)),0,1); z=p-a-t[:,None]*(b-a); z-=np.outer(z@nT,nT); seg=np.minimum(seg,np.linalg.norm(z,axis=1))
    co=(dv>.35)*lisse(.0105-seg,-.0002,.0004); bosse=np.min([np.linalg.norm((p-a)-np.outer((p-a)@nT,nT),axis=1) for a in kn],0); rain=np.zeros(len(p)); 
    for a in kn: z=p-a; ly=z@AX; lx=z@C; rain=np.maximum(rain,np.max([np.exp(-((ly-o)/.00055)**2) for o in(-.0044,0.,.0044)],0)*lisse(.0062-np.abs(lx),0,.0012))
    hc=.0011-.00045*rain+.00004*fin; h=np.where(co>.02,h*(1-co)+hc*co,h).astype('f4'); col=col*(1-co[:,None])+np.array([.070,.070,.072])*(.85+.4*fin)[:,None]*co[:,None]; col*=(1-.5*np.exp(-((seg-.0107)/.0006)**2)*(dv>.35))[:,None]; fils=np.maximum(fils*(1-co),(dv>.35)*couture(seg,.0124,x)*(co<.02))
    # sangle velcro du poignet
    sa=lisse(.0095-np.abs(s-.018),-.0003,.0004); h+=(sa*.00070).astype('f4'); cv=np.array([.085,.087,.080])*(.7+.5*np.abs(np.sin((x+ys*e)/.0007*np.pi)))[:,None]; col=col*(1-sa[:,None])+cv*sa[:,None]; fils=np.maximum(fils*(1-sa),couture(np.abs(s-.018),.0076,x+ys*e*.5)*sa); et=sa*(np.abs(s-.018)<.0055)*(np.abs(x-(H@C)-.004)<.011)*(dv>.3); col=col*(1-et[:,None])+np.array([.30,.27,.19])*(.8+.3*fin)[:,None]*et[:,None]
    h+=(fils*.00030).astype('f4'); col=col*(1-fils[:,None])+np.array([.40,.35,.26])*(.7+.5*fin)[:,None]*fils[:,None]
    # usure, poussière, sang
    us=lisse(gros+.25*fin,.60,.75)*cu; col=col*(1+.45*us[:,None]); pou=lisse(bruit(p+2,28,4),.42,.68); col=col*(1-.34*pou[:,None])+np.array([.34,.28,.20])*(.34*pou*(1-.5*co))[:,None]
    g=bruit(p+4,70,4)*.7+bruit(p,280,2)*.3; sg=lisse(g,.55,.70)*lisse(bruit(p+9,18,2),.48,.68); col=col*(1-.75*sg[:,None])+np.array([.120,.034,.024])*(.75*sg)[:,None]
    pl=np.zeros(len(p),'f4')
    for f in '2345': 
        a=j('Finger_%s_1'%f); d=norm(j('Finger_%s_2'%f)-a); t=(p-a)@d; pl+=(np.exp(-((t-.004+.002*(gros-.5)*4)/.0009)**2)+.7*np.exp(-((t-.009)/.0008)**2))*(dv<-.1)*(np.linalg.norm(p-a,axis=1)<.02)
    h-=pl*.0004; col*=(1-.35*np.clip(pl,0,1))[:,None]
    lis=np.where(cu,.36+.14*us,.13)*(1-co)+co*(.46-.1*rain); lis=lis-.12*pou+.12*sg; ao=1-.4*np.exp(-(dc/.0008)**2)-.3*(1-toile)*(~cu)*(1-co)
    ecrire('Bras_gant',m,plein(m,np.clip(col,0,1).astype('f4')),plein(m,h),plein(m,lis.astype('f4')),plein(m,ao.astype('f4'),1),np.full((R,R),e,'f4'))
def manche():
    P,N,m=raster('manche'); p=P[m]; ys,xs=np.nonzero(m); L=float(D['LONG']); ex=.30/R; ey=L/R; x=xs*ex; y=(R-ys)*ey   # le tissu : trame droite
    w=.00078; a=x/w; b=y/w; t1=np.abs(np.sin(np.pi*a)); t2=np.abs(np.sin(np.pi*b)); d=((np.floor(a)+np.floor(b))%2)<1; ser=np.where(d,t1*(.75+.25*t2),t2*(.75+.25*t1)); 
    g=bruit(p,30,5); f=bruit(p,600,2); fil=bruit(np.c_[a*.9,b*.05,b*0].astype('f4'),1.,1)*.5+bruit(np.c_[a*.05,b*.9,b*0+9].astype('f4'),1.,1)*.5
    rip=(lisse(np.abs((x/.0062)%1-.5),.44,.47)+lisse(np.abs((y/.0062)%1-.5),.44,.47)).clip(0,1)
    col=np.array([.275,.275,.195])*(.66+.42*ser+.14*(fil-.5)*2)[:,None]*(1+.18*(g-.5)*2)[:,None]*(1+.10*rip)[:,None]; h=(ser*.00016+rip*.00007).astype('f4')
    ds=np.minimum(x,.30-x); 
    def pts(q,o,le,pas=.0032): t=(le/pas)%1; return np.exp(-((q-o)/.00045)**2)*lisse(np.minimum(t,1-t),.12,.22)
    h-=(.0003*np.exp(-(ds/.0007)**2)).astype('f4'); fi=np.maximum(pts(ds,.0030,y),pts(ds,.0085,y)); prof=[.0]
    # bord du retroussis : deux rangs de points
    for yo in (.0385,.0445): fi=np.maximum(fi,pts(np.abs(y-yo),.0,x))
    h+=(fi*.00028).astype('f4'); col=col*(1-.8*fi[:,None])+np.array([.36,.35,.25])*(.8*fi)[:,None]
    pou=lisse(bruit(p+2,22,5),.42,.66); col=col*(1-.42*pou[:,None])+np.array([.36,.30,.215])*(.42*pou)[:,None]
    so=lisse(bruit(p+6,15,5),.55,.68); col*=(1-.40*so)[:,None]
    q=bruit(p+4,48,5); sg=lisse(q,.54,.66)*lisse(bruit(p+9,14,2),.46,.60)*lisse(.24-y,0,.08); col=col*(1-.82*sg[:,None])+np.array([.145,.024,.018])*(.82*sg*(.7+.6*ser))[:,None]; bo=np.exp(-((q-.575)/.006)**2)*lisse(bruit(p+9,14,2),.46,.60)*lisse(.24-y,0,.08); col*=(1-.35*bo)[:,None]
    usure=lisse(np.abs(y-.012)*-1+.004,-.003,.002)*(.4+f); col=col*(1+.35*usure[:,None])
    lis=.12+.10*sg-.05*pou; ao=.72+.28*ser
    e=np.full((R,R),(ex+ey)/2,'f4'); ecrire('Bras_manche',m,plein(m,np.clip(col,0,1).astype('f4')),plein(m,h),plein(m,lis.astype('f4')),plein(m,ao.astype('f4'),1),e)
def montre():
    from PIL import ImageFont; r=1024; im=Image.new('RGB',(r,r),(26,27,28)); d=ImageDraw.Draw(im); lis=np.full((r,r),.35,'f4'); met=np.zeros((r,r),'f4'); h=np.zeros((r,r),'f4')
    c=r*.25; cy=r*(1-.25); ra=r*.24; d.ellipse([c-ra,cy-ra,c+ra,cy+ra],fill=(13,14,15))
    fo=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf',40)
    pt=lambda a,q:(c+np.sin(a)*q*ra,cy-np.cos(a)*q*ra)
    for k in range(60):
        a=k*np.pi/30; d.line([pt(a,.95),pt(a,.86 if k%5 else .78)],fill=(200,205,190),width=2 if k%5 else 7)
    for k in range(1,13): d.text(pt(k*np.pi/6,.62),str(k),font=fo,fill=(208,214,190),anchor='mm')
    for a,l,w in((np.pi*2*(10+9/60)/12,.45,15),(np.pi*2*9/60,.70,9)): d.line([pt(a+np.pi,.10),pt(a,l)],fill=(225,228,214),width=w)
    d.line([pt(np.pi*1.2+np.pi,.18),pt(np.pi*1.2,.80)],fill=(190,60,30),width=3); d.ellipse([c-10,cy-10,c+10,cy+10],fill=(190,60,30)); lis[int(cy-ra):int(cy+ra),int(c-ra):int(c+ra)]=.93
    a=np.asarray(im,'f4')/255; a=a.copy(); yy,xx=np.mgrid[0:r,0:r]; nz=gaussian_filter(rng.random((r,r)),1.2); nz=(nz-nz.min())/np.ptp(nz)
    b=(yy<r*.48); w=np.sin(xx/7*np.pi)*np.sin(yy/7*np.pi); a[b]=(np.array([.115,.12,.105])*(.8+.35*w+.3*nz)[...,None])[b]; h[b]=(w*.00008)[b]; lis[b]=.14
    k=(yy>r*.53)&(xx>r*.51); a[k]=(np.array([.16,.16,.165])*(.75+.5*nz)[...,None])[k]; met[k]=.0; lis[k]=(.42+.2*nz)[k]; ec=(gaussian_filter(rng.random((r,r)),6)>.512)&k; a[ec]=[.40,.40,.41]; met[ec]=1; lis[ec]=.55
    Image.fromarray((a.clip(0,1)*255).astype('u1')).save('Bras_montre_diff.png'); gx=np.gradient(h,axis=1)/.00012; gy=-np.gradient(h,axis=0)/.00012; n=np.stack([-gx,-gy,np.ones_like(gx)],-1); n/=np.linalg.norm(n,axis=-1,keepdims=True); Image.fromarray(((n*.5+.5)*255+.5).astype('u1')).save('Bras_montre_normal.png')
    Image.fromarray((np.stack([met,np.ones_like(met),met*0+.5,lis],-1)*255).astype('u1'),'RGBA').save('Bras_montre_mask.png'); print('montre ok')
for f in (sys.argv[2].split(',') if len(sys.argv)>2 else ['peau','gant','manche','montre']): globals()[f]()
