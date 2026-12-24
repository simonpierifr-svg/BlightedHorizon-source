# réécrit la table des matières d'un FBX binaire : fbxmat.py fichier début:matière...
import struct,zlib,sys,numpy as np
f=sys.argv[1]; d=open(f,'rb').read(); ver=struct.unpack_from('<I',d,23)[0]; L=ver>=7500; H=struct.Struct('<QQQB' if L else '<IIIB')
def lire(o):
    e,n,pl,nl=H.unpack_from(d,o); o+=H.size
    if e==0: return None,o
    nom=d[o:o+nl]; o+=nl; props=d[o:o+pl]; o+=pl; en=[]
    while o<e:
        k,o=lire(o)
        if k is None: en.append(None); break
        en.append(k)
    return [nom,n,props,en],e
def ecrire(k,o):
    if k is None: return b'\0'*H.size
    nom,n,props,en=k; b=nom+props; q=o+H.size+len(b); c=b''
    for x in en: y=ecrire(x,q); c+=y; q+=len(y)
    return H.pack(q,n,len(props),len(nom))+b+c
o=27; top=[]
while True:
    k,o=lire(o)
    if k is None: break
    top.append(k)
pied=d[o:]
S=lambda s:b'S'+struct.pack('<I',len(s))+s
def cherche(k,nom):
    if k is None: return
    if k[0]==nom: yield k
    for x in k[3]: yield from cherche(x,nom)
def arr(p): t=p[:1]; n,e,l=struct.unpack_from('<III',p,1); r=p[13:13+l]; r=zlib.decompress(r) if e else r; return np.frombuffer(r,'<i4')
for g in [x for t in top for x in cherche(t,b'Geometry')]:
    idx=arr(next(cherche(g,b'PolygonVertexIndex'))[2]); np_=int((idx<0).sum()); m=np.zeros(np_,'<i4')
    for a in sys.argv[2:]: s,k=a.split(':'); m[int(s):]=int(k)
    le=next(cherche(g,b'LayerElementMaterial'))
    print('polygones',np_,[ (x[0],x[2][:40]) for x in le[3] if x])
    for x in le[3]:
        if x is None: continue
        if x[0]==b'MappingInformationType': x[2]=S(b'ByPolygon')
        if x[0]==b'ReferenceInformationType': x[2]=S(b'IndexToDirect')
        if x[0]==b'Materials': r=m.tobytes(); z=zlib.compress(r,1); x[2]=b'i'+struct.pack('<III',np_,1,len(z))+z
b=d[:27]
for k in top: b+=ecrire(k,len(b))
b+=b'\0'*H.size
# pied : identifiant, alignement, version, magie
i=pied.find(b'\xf8\x5a\x8c\x6a'); pd=pied[:16]; b+=pd; b+=b'\0'*4 if pied[16:20]==b'\0'*4 else b''; al=(-len(b))%16 or 16; b+=b'\0'*al+struct.pack('<I',ver)+b'\0'*120+pied[i:i+16]
open(f,'wb').write(b); print(f,len(d),'->',len(b))
