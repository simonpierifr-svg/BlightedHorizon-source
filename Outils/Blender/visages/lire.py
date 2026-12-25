import re,numpy as np
R='/home/user/BlightedHorizon/Assets/Resources/Characters/'
def mesh(n):
    s=open(R+n+'_corps.asset',encoding='utf-8').read()
    nv=int(re.search(r'm_VertexCount: (\d+)',s).group(1)); ch=re.findall(r'- stream: (\d+)\s+offset: (\d+)\s+format: (\d+)\s+dimension: (\d+)',s); raw=bytes.fromhex(re.search(r'_typelessdata: ([0-9a-f]+)',s).group(1))
    fs={0:('f4',4),1:('f2',2),2:('u1',1),3:('i1',1),4:('u2',2),5:('i2',2),6:('u1',1),7:('i1',1),8:('u2',2),9:('i2',2),10:('u4',4),11:('i4',4)}
    ch=[tuple(map(int,c)) for c in ch]; st={}
    for a,(q,o,f,d) in enumerate(ch):
        d&=15
        if d: st[q]=max(st.get(q,0),o+fs[f][1]*d)
    st={q:(v+3)//4*4 for q,v in st.items()}; base={}; p=0
    for q in sorted(st): base[q]=p; p+=st[q]*nv; p=(p+15)//16*16
    def get(a):
        q,o,f,d=ch[a]; d&=15; t,b=fs[f]; x=np.frombuffer(raw,np.uint8)[base[q]:base[q]+st[q]*nv].reshape(nv,st[q])[:,o:o+b*d].copy().view('<'+t); return x.astype('f4')/(127 if f==3 else 32767 if f==5 else 1)
    fmt=int(re.search(r'm_IndexFormat: (\d+)',s).group(1)); ib=bytes.fromhex(re.search(r'm_IndexBuffer: ([0-9a-f]+)',s).group(1)); I=np.frombuffer(ib,'<u4' if fmt else '<u2').reshape(-1,3).astype(int)
    return get(0),get(1),get(4),I,ch
if __name__=='__main__':
    for n in ('Rodeur','Ouvrier','Femme','Ecorche','Soldat','Hazmat'):
        P,N,U,I,ch=mesh('Infecte_'+n); print(n,len(P),len(I),P.min(0),P.max(0),U.min(0),U.max(0),np.linalg.norm(N,axis=1).mean())
