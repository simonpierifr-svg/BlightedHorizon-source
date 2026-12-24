# bras MakeHuman (CC0) recalé dans la pose de repos du squelette existant -> main1.npz
from ajuste import *
J,idx,A,S=cible(); V,VT,F,FT,B,W=charger(); V=V*.1; B={k:(a*.1,b*.1) for k,(a,b) in B.items()}
j=lambda n:J[n+'.L']; b=lambda n,i=0:B[n+'.R'][i]
def base(a,c,n):   # repère : axe a->c, normale n
    y=norm(c-a); z=norm(n-y*(n@y)); return np.stack([np.cross(y,z),y,z],1)
# normale du dos de la main
nT=norm(np.cross(j('Finger_5_1')-j('Finger_2_1'),j('Finger_3_1')-j('Hand_1'))); nM=norm(np.cross(b('finger5-1')-b('finger2-1'),b('finger3-1')-b('wrist')))
def plan(p): # normale moyenne d'un doigt : plan de flexion
    return p
T={}
def ajoute(mh,cib,a,c,ta,tc,nt=None,nm=None,larg=None):
    Rm=base(a,c,nM if nm is None else nm); Rt=base(ta,tc,nT if nt is None else nt); L=np.linalg.norm(tc-ta)/np.linalg.norm(c-a); l=larg or LARG
    M=Rt@np.diag([l,L,l])@Rm.T; T[mh]=(M,ta-M@a,cib)
LARG=1.03
# avant-bras et bras
ajoute('lowerarm01','Arm_2',b('lowerarm01'),b('wrist'),j('Arm_2'),j('Hand_1'),larg=.95); T['lowerarm02']=T['lowerarm01']
ajoute('upperarm01','Arm_1',b('upperarm01'),b('lowerarm01'),j('Arm_1'),j('Arm_2'),larg=.95); T['upperarm02']=T['upperarm01']
ajoute('wrist','Hand_1',b('wrist'),b('finger3-1'),j('Hand_1'),j('Finger_3_1'))
for m,f,h in((1,2,1),(2,3,1),(3,4,2),(4,5,2)):
    ajoute('metacarpal%d'%m,'Hand_%d'%h,b('wrist'),b('finger%d-1'%f),j('Hand_1'),j('Finger_%d_1'%f))
for f in(2,3,4,5):
    pts=[j('Finger_%d_%d'%(f,k)) for k in(1,2,3)]+[J['bout%d'%f]]; mp=[b('finger%d-%d'%(f,k)) for k in(1,2,3)]+[b('finger%d-3'%f,1)]
    for k in range(3): ajoute('finger%d-%d'%(f,k+1),'Finger_%d_%d'%(f,k+1),mp[k],mp[k+1],pts[k],pts[k+1],larg=LARG)
# pouce : l'ongle définit la normale
mp=[b('finger1-%d'%k) for k in(1,2,3)]+[b('finger1-3',1)]
pts=[j('Finger_1_1'),j('Finger_1_3'),j('Finger_1_4'),J['bout1']]
P=A['P']-O
def dos_pouce(P,w,ax):  # direction la plus mince de la dernière phalange
    q=P[w]; q=q-q.mean(0); q=q-np.outer(q@ax,ax); u=np.linalg.svd(q)[2]; return u[1]
wt=(A['W']*(A['B']==idx['Finger_1_4.L'])).sum(1)>.8; nt=dos_pouce(P,wt,norm(pts[3]-pts[2]))
vm=np.array([x[0] for x in W['finger1-3.R'] if x[1]>.8]); nm=dos_pouce(V,vm,norm(mp[3]-mp[2]))
# orienter vers l'extérieur de la paume : côté opposé aux doigts 2-5
noms_,_p=prefab()
nt=-np.linalg.inv(A['BP'][idx['Finger_1_4.L']])[:3,0]; nt/=np.linalg.norm(nt)
from PIL import Image
ong=np.asarray(Image.open(MH+'textures/mpfb_fingernails.jpg').convert('L')); hh,ww=ong.shape
sel=set()
NV=np.zeros_like(V)
for f,t in zip(F,FT):
    p=V[f]; nn=np.cross(p[1]-p[0],p[2]-p[0]); NV[f]+=nn
    if any(v in set(vm) for v in f):
        u=VT[t].mean(0); 
        if ong[min(hh-1,int((1-u[1])*hh)),min(ww-1,int(u[0]*ww))]>128: sel|=set(f)
nm=norm(NV[list(sel)].sum(0)); print('ongle',len(sel),nm)
ct=(j('Finger_3_2')-pts[2]); cm=(b('finger3-2')-mp[2]); 
print('pouce',nt.round(2),nm.round(2),'dos',nT.round(2),nM.round(2))
for k in range(3): ajoute('finger1-%d'%(k+1),['Finger_1_2','Finger_1_3','Finger_1_4'][k],mp[k],mp[k+1],pts[k],pts[k+1],nt,nm,larg=.88)
# poids
n=len(V); PW={}
for k in T:
    w=np.zeros(n)
    for i,x in W[k+'.R']: w[i]=x
    PW[k]=w
tot=sum(PW.values()); bras=tot>.35
garde=[i for i,f in enumerate(F) if all(bras[v] for v in f)]
vs=sorted({v for i in garde for v in F[i]}); r={v:i for i,v in enumerate(vs)}
X=np.zeros((len(vs),3)); 
for k,(M,t,c) in T.items(): X+=(PW[k][vs]/tot[vs])[:,None]*(V[vs]@M.T+t)
noms=sorted({c for _,_,c in T.values()}|{'Finger_1_1'}); Wn=np.zeros((len(vs),len(noms)))
for k,(M,t,c) in T.items():
    w=PW[k][vs]/tot[vs]
    if k=='finger1-1':
        a,cc=mp[0],mp[1]; u=np.clip(((V[vs]-a)@(cc-a))/((cc-a)@(cc-a)),0,1); m=np.clip((u-.25)/.4,0,1); m=m*m*(3-2*m)
        Wn[:,noms.index('Finger_1_1')]+=w*(1-m); Wn[:,noms.index('Finger_1_2')]+=w*m
    else: Wn[:,noms.index(c)]+=w
fa=[[r[v] for v in F[i]] for i in garde]; ft=[FT[i] for i in garde]
np.savez('main1.npz',X=X,W=Wn,noms=np.array(noms),F=np.array([f if len(f)==4 else f+[-1] for f in fa]),FT=np.array([f if len(f)==4 else f+[-1] for f in ft]),VT=VT,joints=json.dumps({k:list(v) for k,v in J.items()}),nT=nT)
print(len(X),len(fa),X.min(0),X.max(0))
