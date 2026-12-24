import re,struct,json,gzip,numpy as np
FP='/home/user/BlightedHorizon/Assets/Resources/FirstPerson/'
MH='/tmp/claude-0/s/856564966519/scratchpad/hbm/mpfb2/src/mpfb/data/'
def prefab():
    s=open(FP+'Bras.prefab').read(); docs=re.split(r'\n--- ',s); go={};tr={}
    for d in docs:
        m=re.match(r'(?:--- )?!u!(\d+) &(-?\d+)',d)
        if not m: continue
        t,i=m.groups()
        if t=='1': go[i]=re.search(r'm_Name: (.*)',d).group(1)
        if t=='4': tr[i]=re.search(r'm_GameObject: \{fileID: (-?\d+)',d).group(1)
        if t=='4': tr[i]=(tr[i],re.search(r'm_Father: \{fileID: (-?\d+)',d).group(1))
    b=re.findall(r'- \{fileID: (-?\d+)\}',s[s.index('m_Bones:'):].split('m_BlendShape')[0])
    return [go[tr[i][0]] for i in b],[ [go[tr[x][0]] if x in tr else None for x in [tr[i][1]]][0] for i in b]
def asset(f):
    f='/tmp/claude-0/s/856564966519/scratchpad/bras2/sauve/'+f
    s=open(f).read(); n=int(re.search(r'm_VertexCount: (\d+)',s).group(1))
    raw=bytes.fromhex(re.search(r'_typelessdata: ([0-9a-f]+)',s).group(1)); ib=np.frombuffer(bytes.fromhex(re.search(r'm_IndexBuffer: ([0-9a-f]+)',s).group(1)),'<u2').reshape(-1,3)
    ch=re.findall(r'- stream: (\d+)\s+offset: (\d+)\s+format: (\d+)\s+dimension: (\d+)',s); dim=int(ch[12][3]); 
    a=np.frombuffer(raw,'<f4',n*10,0).reshape(n,10); o=n*40; o=(o+15)//16*16
    st1=24; b=np.frombuffer(raw,'<f4',n*6,o).reshape(n,6); o+=n*24; o=(o+15)//16*16
    w=np.zeros((n,4)); bi=np.zeros((n,4),int)
    for i in range(n):
        p=o+i*dim*8; w[i,:dim]=struct.unpack_from('<%df'%dim,raw,p); bi[i,:dim]=struct.unpack_from('<%dI'%dim,raw,p+4*dim)
    bp=[]; t=s[s.index('m_BindPose:'):s.index('m_BoneNameHashes')]; v=[float(x) for x in re.findall(r'e\d\d: (\S+)',t)]
    bp=np.array(v).reshape(-1,4,4)
    return dict(P=a[:,:3].astype(float),N=a[:,3:6],UV=b[:,:2],T=ib,W=w,B=bi,BP=bp,n=n)
if __name__=='__main__':
    noms,par=prefab(); A=asset('Object_8.asset'); S=asset('Object_7.asset')
    J=np.array([np.linalg.inv(m)[:3,3] for m in A['BP']])
    for i,(n,p) in enumerate(zip(noms,par)): print(i,n,p,J[i].round(2),'gant',round(A['W'][A['B']==i].sum()),'manche',round(S['W'][S['B']==i].sum()))
    for m in(A,S): print(m['P'].min(0),m['P'].max(0),m['W'].sum(1).min(),m['UV'].min(0),m['UV'].max(0))
    print(np.linalg.norm(A['BP'][10][:3,:3],axis=0))
