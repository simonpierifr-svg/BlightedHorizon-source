import sys,glob,os; sys.path.insert(0,'/tmp/claude-0/s/856564966519/scratchpad/mha')
from lire import *
ecrit='--ecrit' in sys.argv
R='/home/user/BlightedHorizon/Assets/Resources/'
for f in sorted(glob.glob(D+'*.asset')+glob.glob(R+'Animals/*.asset')+glob.glob(R+'FirstPerson/*.asset')):
    s=open(f,errors='ignore').read(3000)
    if '!u!43 ' not in s: continue
    try: m=lire(os.path.relpath(f,D))
    except Exception as e: print(os.path.basename(f),'illisible',type(e).__name__); continue
    if 1 not in m['ch']: continue
    I=np.concatenate([m['I'][a//m['bs']:a//m['bs']+c]+v for a,c,v in m['subs']]).reshape(-1,3)
    P=m['ch'][0][:,:3]; N=m['ch'][1][:,:3]
    n=np.cross(P[I[:,1]]-P[I[:,0]],P[I[:,2]]-P[I[:,0]]); a=(n*N[I].mean(1)).sum(1); ok=np.linalg.norm(n,axis=1)>0
    p=(a>0)[ok].mean()
    vol=(P[I[:,0]]*np.cross(P[I[:,1]],P[I[:,2]])).sum()/6
    if p<.9: print(os.path.relpath(f,R),'accord %.2f'%p,'volume signé %.3g'%vol)
    if ecrit and p<.1:
        J=m['I'].copy()
        for a0,c,v in m['subs']:
            k=a0//m['bs']; t=J[k:k+c].reshape(-1,3); t[:]=t[:,[0,2,1]]
        t=m['s']; h=J.tobytes().hex(); old=re.search(r'm_IndexBuffer: ([0-9a-f]*)',t).group(1); assert len(h)==len(old)
        open(f,'w').write(t.replace('m_IndexBuffer: '+old,'m_IndexBuffer: '+h,1)); print('  -> faces retournées')
