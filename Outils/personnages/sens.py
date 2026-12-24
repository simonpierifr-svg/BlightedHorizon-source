import sys,glob,re,os; sys.path.insert(0,'/tmp/claude-0/s/856564966519/scratchpad/mha')
from lire import *
R='/home/user/BlightedHorizon/Assets/Resources/'
guid={}
for d in('Characters/','Animals/','FirstPerson/'):
    for f in glob.glob(R+d+'*.asset.meta'): guid[re.search(r'guid: (\w+)',open(f).read()).group(1)]=f[:-5]
def q2m(q):
    x,y,z,w=q; return np.array([[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],[2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],[2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]])
for p in sorted(glob.glob(R+'Characters/*.prefab')+glob.glob(R+'Animals/*.prefab')):
    s=open(p).read()
    blocs=re.split(r'--- !u!',s); T={}
    for b in blocs:
        m=re.match(r'(4|224) &(-?\d+)',b)
        if m:
            g=lambda k,b=b:[float(x) for x in re.findall(r'[xyzw]: (-?[\d.eE+-]+)',re.search(k+r': \{(.*?)\}',b).group(1))]
            f=re.search(r'm_Father: \{fileID: (-?\d+)',b); T[m.group(2)]=(g('m_LocalPosition'),g('m_LocalRotation'),g('m_LocalScale'),f.group(1))
    def M(t):
        if t=='0' or t not in T: return np.eye(4)
        P,Q,S,f=T[t]; m=np.eye(4); m[:3,:3]=q2m(Q)*np.array(S); m[:3,3]=P; return M(f)@m
    for b in blocs:
        if not b.startswith('137 &'): continue
        g=re.search(r'm_Mesh: \{fileID: -?\d+, guid: (\w+)',b)
        if not g or g.group(1) not in guid: print(os.path.basename(p),'?'); continue
        f=guid[g.group(1)]
        m=lire(f.replace(R+'Characters/','') if 'Characters' in f else '../'+f[len(R):])
        I=np.concatenate([m['I'][a//m['bs']:a//m['bs']+c]+v for a,c,v in m['subs']]).reshape(-1,3)
        P=m['ch'][0]; N=m['ch'][1]
        n=np.cross(P[I[:,1]]-P[I[:,0]],P[I[:,2]]-P[I[:,0]]); a=(n*N[I].mean(1)).sum(1); ok=np.linalg.norm(n,axis=1)>0
        root=re.search(r'm_RootBone: \{fileID: (-?\d+)',b).group(1); bones=re.findall(r'- \{fileID: (-?\d+)\}',b[b.index('m_Bones'):b.index('m_BlendShapeWeights')])
        bp=re.findall(r'- e00: .*?(?=\n  - e00|\n  m_)',m['s'][m['s'].index('m_BindPose'):],re.S)
        dets=[]
        for k,x in enumerate(bones[:len(bp)]):
            B=np.array([float(v) for v in re.findall(r'e\d\d: (-?[\d.eE+-]+)',bp[k])]).reshape(4,4); dets.append(np.sign(np.linalg.det((M(x)@B)[:3,:3])))
        print(os.path.basename(p),'faces vers normale: %.2f'%((a>0)[ok].mean()),'os miroir: %.2f'%((np.array(dets)<0).mean() if dets else -1))
