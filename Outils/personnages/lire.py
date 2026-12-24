import re,struct,numpy as np,sys
D='/home/user/BlightedHorizon/Assets/Resources/Characters/'
FM={0:('f4',4),1:('f2',2),2:('u1',1),3:('i1',1),4:('u2',2),5:('i2',2),6:('u1',1),7:('i1',1),8:('u2',2),9:('i2',2),10:('u4',4),11:('i4',4)}
def lire(f):
    s=open(D+f).read()
    n=int(re.search(r'm_VertexCount: (\d+)',s).group(1)); idx=bytes.fromhex(re.search(r'm_IndexBuffer: ([0-9a-f]*)',s).group(1))
    i32=int(re.search(r'm_IndexFormat: (\d)',s).group(1))
    I=np.frombuffer(idx,'<u4' if i32 else '<u2')
    subs=[(int(a),int(b),int(c)) for a,b,c in re.findall(r'firstByte: (\d+)\s+indexCount: (\d+)\s+topology: \d+\s+baseVertex: (\d+)',s)]
    ch=[tuple(map(int,x)) for x in re.findall(r'- stream: (\d+)\s+offset: (\d+)\s+format: (\d+)\s+dimension: (\d+)',s)]
    data=bytes.fromhex(re.search(r'_typelessdata: ([0-9a-f]*)',s).group(1))
    st={}
    for a,o,fm,d in ch:
        if d&15: st[a]=max(st.get(a,0),o+FM[fm][1]*(d&15))
    off={};o=0
    for a in sorted(st): st[a]=(st[a]+3)//4*4; off[a]=o; o+=st[a]*n; o=(o+15)//16*16
    out={}
    for k,(a,oo,fm,d) in enumerate(ch):
        d&=15
        if not d: continue
        t,sz=FM[fm]; out[k]=np.ndarray((n,d),'<'+t,data,off[a]+oo,(st[a],sz)).astype('f4' if t[0]=='f' else 'i8')
    return dict(n=n,I=I,subs=subs,ch=out,bs=4 if i32 else 2,off=off,st=st,raw=ch,nd=len(data),s=s)
if __name__=='__main__':
    m=lire(sys.argv[1]); print(m['n'],m['subs'],{k:v.shape for k,v in m['ch'].items()},m['off'],m['st'],m['nd'],m['raw'])
    P=m['ch'][0]
    for q,(fb,c,bv) in enumerate(m['subs']):
        i=np.unique(m['I'][fb//m['bs']:fb//m['bs']+c]+bv); u=m['ch'][4][i]; print(q,c//3,'P',P[i].min(0).round(3),P[i].max(0).round(3),'UV',u.min(0).round(3),u.max(0).round(3))
