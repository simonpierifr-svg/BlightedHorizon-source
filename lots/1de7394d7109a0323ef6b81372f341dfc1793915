# geo.npz -> Object_7.asset (manche + montre) et Object_8.asset (mitaine + peau)
from base import *
from ajuste import O
D=np.load('geo.npz'); noms=[str(n) for n in D['noms']]; B,_=prefab(); court=[b.rsplit('_',1)[0] if 'end' not in b else b for b in B]
def souder(n):
    P,W,T,U=[D[n+k] for k in 'PWTU']; f=np.cross(P[T[:,1]]-P[T[:,0]],P[T[:,2]]-P[T[:,0]]); 
    # normales lisses, même aux coutures UV
    cle=np.round(P/1e-6).astype(np.int64); _,inv=np.unique(cle,axis=0,return_inverse=True); inv=inv.ravel(); N=np.zeros((inv.max()+1,3))
    for k in range(3): np.add.at(N,inv[T[:,k]],f)
    N/=np.maximum(np.linalg.norm(N,axis=1,keepdims=True),1e-15); N=N[inv]
    a=T.ravel(); u=U.reshape(-1,2); q=np.c_[a,np.round(u*1e6)].astype(np.int64); _,i0,iv=np.unique(q,axis=0,return_index=True,return_inverse=True)
    p=P[a[i0]]; nn=N[a[i0]]; uu=u[i0]; w=W[a[i0]]; t=iv.reshape(-1,3)
    e1=p[t[:,1]]-p[t[:,0]]; e2=p[t[:,2]]-p[t[:,0]]; d1=uu[t[:,1]]-uu[t[:,0]]; d2=uu[t[:,2]]-uu[t[:,0]]; r=d1[:,0]*d2[:,1]-d2[:,0]*d1[:,1]; r=np.sign(r)/np.maximum(abs(r),1e-14)
    tu=(e1*d2[:,1:2]-e2*d1[:,1:2])*r[:,None]; tv=(e2*d1[:,0:1]-e1*d2[:,0:1])*r[:,None]; tu=np.sign(1)*tu/np.maximum(np.linalg.norm(tu,axis=1,keepdims=True),1e-12); tv=tv/np.maximum(np.linalg.norm(tv,axis=1,keepdims=True),1e-12)
    TA=np.zeros_like(p);TB=np.zeros_like(p)
    for k in range(3): np.add.at(TA,t[:,k],tu); np.add.at(TB,t[:,k],tv)
    TA-=nn*(TA*nn).sum(1,keepdims=True); TA/=np.maximum(np.linalg.norm(TA,axis=1,keepdims=True),1e-9); s=np.sign((np.cross(nn,TA)*TB).sum(1)); s[s==0]=1
    o=np.argsort(-w,1)[:,:4]; ww=np.take_along_axis(w,o,1); ww/=ww.sum(1,keepdims=True)
    return p,nn,np.c_[TA,s],uu,ww,o,t
def cote(m,g):
    p,n,ta,u,w,b,t=m; k=np.array([court.index(x if g else x.replace('.L','.R')) for x in [y+'.L' for y in noms]]); s=np.array([1,1,1]) if g else np.array([-1,1,1])
    p=(p+O)*s; n=n*s; ta=ta.copy(); ta[:,:3]*=s
    if not g: ta[:,3]*=-1; t=t[:,::-1]
    return p,n,ta,u,w,k[b],t
def ecrire(f,parts):
    A=asset(f); s=open('sauve/'+f).read(); T=A['T'][:4000]; fn=np.cross(A['P'][T[:,1]]-A['P'][T[:,0]],A['P'][T[:,2]]-A['P'][T[:,0]]); sens_old=np.sign((fn*A['N'][T[:,0]]).sum(1)).mean()
    a0=re.search(r'_typelessdata: ([0-9a-f]+)',s).group(1); 
    st0=[];st1=[];st2=[];ib=[];sub=[];base=0
    for ms in parts:
        d=len(ib) and sum(len(x) for x in ib); v0=base; deb=sum(x.size for x in ib)
        for p,n,ta,u,w,b,t in ms:
            fn=np.cross(p[t[:,1]]-p[t[:,0]],p[t[:,2]]-p[t[:,0]]); so=np.sign((fn*n[t[:,0]]).sum(1)).mean()
            if so*sens_old<0: t=t[:,::-1]
            st0.append(np.c_[p,n,ta].astype('<f4')); st1.append(np.c_[u,u,u].astype('<f4')); q=np.zeros(len(p),dtype=[('w','<f4',4),('b','<u4',4)]); q['w']=w; q['b']=b; st2.append(q); ib.append((t+base).astype('<u4')); base+=len(p)
        allp=np.concatenate([m[0] for m in ms]); sub.append((deb,sum(x.size for x in ib)-deb,v0,base-v0,(allp.min(0)+allp.max(0))/2,(allp.max(0)-allp.min(0))/2))
    pad=lambda b:b+b'\0'*(-len(b)%16)
    raw=pad(np.concatenate(st0).tobytes())+pad(np.concatenate(st1).tobytes())+np.concatenate(st2).tobytes(); I=np.concatenate([x.ravel() for x in ib]).astype('<u4').tobytes()
    v=lambda x:'{x: %r, y: %r, z: %r}'%tuple(float(np.float32(y)) for y in x)
    S='  m_SubMeshes:\n'+''.join(f"""  - serializedVersion: 2
    firstByte: {a*4}
    indexCount: {c}
    topology: 0
    baseVertex: 0
    firstVertex: {fv}
    vertexCount: {vc}
    localAABB:
      m_Center: {v(ce)}
      m_Extent: {v(ex)}
""" for a,c,fv,vc,ce,ex in sub)
    s=re.sub(r'  m_SubMeshes:\n.*?(?=  m_Shapes:)',lambda m:S,s,count=1,flags=re.S)
    s=re.sub(r'm_IndexFormat: \d','m_IndexFormat: 1',s); s=re.sub(r'm_IndexBuffer: [0-9a-f]+',lambda m:'m_IndexBuffer: '+I.hex(),s); s=re.sub(r'm_VertexCount: \d+','m_VertexCount: %d'%base,s); s=re.sub(r'm_DataSize: \d+','m_DataSize: %d'%len(raw),s); s=re.sub(r'_typelessdata: [0-9a-f]+',lambda m:'_typelessdata: '+raw.hex(),s)
    # canal 12/13 : 4 poids, 4 os
    ch=list(re.finditer(r'- stream: (\d+)\s+offset: (\d+)\s+format: (\d+)\s+dimension: (\d+)',s)); 
    for i,(o,fo) in ((13,(16,10)),(12,(0,0))): m=ch[i]; s=s[:m.start()]+f'- stream: 2\n      offset: {o}\n      format: {fo}\n      dimension: 4'+s[m.end():]
    P=np.concatenate([x[:,:3] for x in st0]); lo,hi=P.min(0),P.max(0); s=re.sub(r'(m_LocalAABB:\n    m_Center: )\{.*?\}(\n    m_Extent: )\{.*?\}',lambda m:m.group(1)+v((lo+hi)/2)+m.group(2)+v((hi-lo)/2),s)
    # boîtes par os
    q=np.concatenate(st2); L=[]
    for i,bp in enumerate(A['BP']):
        k=((q['b']==i)&(q['w']>.01)).any(1)
        if k.any(): z=np.c_[P[k],np.ones(k.sum())]@bp.T; L.append((v(z[:,:3].min(0)),v(z[:,:3].max(0))))
        else: L.append(('{x: Infinity, y: Infinity, z: Infinity}','{x: -Infinity, y: -Infinity, z: -Infinity}'))
    s=re.sub(r'  m_BonesAABB:\n.*?(?=  m_VariableBoneCountWeights)',lambda m:'  m_BonesAABB:\n'+''.join('  - m_Min: %s\n    m_Max: %s\n'%x for x in L),s,flags=re.S)
    open(FP+f,'w').write(s); print(f,base,'sommets',[c//3 for _,c,*_ in sub],'triangles')
M={n:souder(n) for n in('peau','gant','manche','montre')}; d=lambda n:[cote(M[n],True),cote(M[n],False)]
ecrire('Object_8.asset',[d('gant'),d('peau')]); ecrire('Object_7.asset',[d('manche'),[cote(M['montre'],True)]])
