"""Refait le feuillage des résineux dans les maillages Unity (.asset) existants, à nombre de triangles égal.
arbres_unity.py <Resources/Vegetation d'origine> <dossier de sortie> <dossier des planches (aiguilles.py)> <glTF Poly Haven de fir_sapling_medium> [nom ...]
- pins et sapins à grandes cartes : tronc allégé, cartes recalées sur la planche double, pliées le long de la tige, doublées d'une petite carte croisée, normales de houppier arrondi
- epicea : tronc allégé, rameaux multipliés autour du tronc
- fir_sapling_medium : tronc et rameaux posés sur les branches de l'original (l'ancien import avait perdu les aiguilles et les coordonnées de texture)"""
import re, os, sys, math, json
import numpy as np
def lire(p):
    t=open(p).read(); vd=t[t.index('m_VertexData:'):]
    n=int(re.search(r'm_VertexCount: (\d+)',vd).group(1))
    ch=[tuple(int(x) for x in c) for c in re.findall(r'- stream: (\d+)\n\s+offset: (\d+)\n\s+format: (\d+)\n\s+dimension: (\d+)',vd)]
    raw=bytes.fromhex(re.search(r'_typelessdata: ([0-9a-f]*)',vd).group(1))
    ns=max(c[0] for c in ch if c[3])+1
    # taille des lots (streams), alignés à 16
    sz={0:4,1:2,2:1,3:1,4:2,5:2}
    st=[0]*ns
    for s,o,f,d in ch:
        if d: st[s]=max(st[s],o+sz.get(f,4)*(d&15))
    off=[];a=0
    for s in st: off.append(a); a+=s*n; a=(a+15)//16*16
    R=np.frombuffer(raw,'u1'); out={}
    for name,i in (('pos',0),('nor',1),('tan',2),('col',3),('uv',4),('uv2',5)):
        s,o,f,d=ch[i]
        if not d: continue
        d&=15; w=sz[f]*d
        b=R[off[s]:off[s]+st[s]*n].reshape(n,st[s])[:,o:o+w]
        dt={0:'<f4',1:'<f2',2:'u1',3:'i1',4:'<u2',5:'<i2'}[f]
        v=np.frombuffer(b.tobytes(),dt).reshape(n,d).astype('f4')
        out[name]=v
    ib=bytes.fromhex(re.search(r'm_IndexBuffer: ([0-9a-f]*)',t).group(1))
    f32=int(re.search(r'm_IndexFormat: (\d)',t).group(1)); idx=np.frombuffer(ib,'<u4' if f32 else '<u2').astype(int)
    sub=[]
    for fb,ic,bv in re.findall(r'firstByte: (\d+)\n\s+indexCount: (\d+)\n\s+topology: 0\n\s+baseVertex: (\d+)',t):
        a=int(fb)//(4 if f32 else 2); sub.append(idx[a:a+int(ic)].reshape(-1,3)+int(bv))
    out['sub']=sub; out['st']=st; out['ch']=ch; return out

def tangentes(m,k):
    """tangentes du sous-maillage k d'après les uv, orthogonales aux normales"""
    P,U,N=m['pos'],m['uv'],m['nor'][:,:3]; f=m['sub'][k]; e1,e2=P[f[:,1]]-P[f[:,0]],P[f[:,2]]-P[f[:,0]]; d1,d2=U[f[:,1]]-U[f[:,0]],U[f[:,2]]-U[f[:,0]]
    r=d1[:,0]*d2[:,1]-d2[:,0]*d1[:,1]; r=np.where(abs(r)<1e-9,1e-9,r); T=(e1*d2[:,1:2]-e2*d1[:,1:2])/r[:,None]; B=(e2*d1[:,0:1]-e1*d2[:,0:1])/r[:,None]
    a=np.zeros((len(P),3));b=np.zeros((len(P),3))
    for i in range(3): np.add.at(a,f[:,i],T/(np.linalg.norm(T,axis=1)[:,None]+1e-9)); np.add.at(b,f[:,i],B/(np.linalg.norm(B,axis=1)[:,None]+1e-9))
    t=a-N*(a*N).sum(1)[:,None]; l=np.linalg.norm(t,axis=1); bad=l<1e-4; t[bad]=np.cross(N[bad],[0,0,1.]); t/=np.linalg.norm(t,axis=1)[:,None]+1e-9
    s=np.where((np.cross(N,t)*b).sum(1)<0,-1.,1.); v=np.unique(f); m['tan'][v]=np.c_[t,s][v]
def compacte(m):
    """retire les sommets inutilisés, regroupe par sous-maillage"""
    o={k:[] for k in('pos','nor','tan','uv')}; subs=[]; n=0; m['deb']=[]
    for s in m['sub']:
        u,i=np.unique(s,return_inverse=True); subs.append(i.reshape(-1,3)+n); m['deb'].append((n,len(u))); n+=len(u)
        for k in o: o[k].append(m[k][u])
    r={k:np.concatenate(v) for k,v in o.items()}; r['sub']=subs; r['deb']=m['deb']; return r
def ecrire(m,modele,sortie,nom=None):
    """écrit m (pos,nor3/4,tan4,uv,sub) au format de vertex pos f32x3, nor f16x4, tan f16x4, uv f16x2 (32 octets) en gardant l'enveloppe YAML de modele"""
    m=compacte(m); t=open(modele).read(); n=len(m['pos']); assert n<65536
    nor=np.zeros((n,4),'f4'); nor[:,:3]=m['nor'][:,:3]
    raw=np.concatenate([m['pos'].astype('<f4').view('u1').reshape(n,12),nor.astype('<f2').view('u1').reshape(n,8),m['tan'].astype('<f2').view('u1').reshape(n,8),m['uv'].astype('<f2').view('u1').reshape(n,4)],1).tobytes()
    ib=np.concatenate(m['sub']).astype('<u2').tobytes()
    f=lambda v:'{x: %s, y: %s, z: %s}'%tuple(repr(round(float(a),7)) for a in v)
    sm='  m_SubMeshes:\n'; fb=0
    for s,(d,c) in zip(m['sub'],m['deb']):
        p=m['pos'][d:d+c]; a,b=p.min(0),p.max(0)
        sm+=f"  - serializedVersion: 2\n    firstByte: {fb}\n    indexCount: {s.size}\n    topology: 0\n    baseVertex: 0\n    firstVertex: {d}\n    vertexCount: {c}\n    localAABB:\n      m_Center: {f((a+b)/2)}\n      m_Extent: {f((b-a)/2)}\n"; fb+=s.size*2
    t=re.sub(r'  m_SubMeshes:\n.*?(?=  m_Shapes:)',lambda _:sm,t,count=1,flags=re.S)
    t=re.sub(r'm_IndexFormat: \d','m_IndexFormat: 0',t); t=re.sub(r'm_IndexBuffer: [0-9a-f]*',lambda _:'m_IndexBuffer: '+ib.hex(),t)
    ch=[(0,0,0,3),(0,12,1,52),(0,20,1,4),(0,0,0,0),(0,28,1,2)]+[(0,0,0,0)]*9
    vd=f'm_VertexCount: {n}\n    m_Channels:\n'+''.join(f'    - stream: {a}\n      offset: {b}\n      format: {c}\n      dimension: {d}\n' for a,b,c,d in ch)+f'    m_DataSize: {len(raw)}\n    _typelessdata: {raw.hex()}\n'
    t=re.sub(r'm_VertexCount: \d+\n    m_Channels:\n.*?_typelessdata: [0-9a-f]*\n',lambda _:vd,t,count=1,flags=re.S)
    a,b=m['pos'].min(0),m['pos'].max(0); t=re.sub(r'  m_LocalAABB:\n    m_Center: .*\n    m_Extent: .*\n',lambda _:f'  m_LocalAABB:\n    m_Center: {f((a+b)/2)}\n    m_Extent: {f((b-a)/2)}\n',t)
    li=''.join('    - serializedVersion: 2\n      m_Levels:\n      - m_IndexStart: 0\n        m_IndexCount: 0\n' for _ in m['sub'])
    i=t.index('m_MeshLodInfo:'); q=t[i:]; j=q.index('    m_SubMeshes:\n')+len('    m_SubMeshes:\n'); e=re.match(r'(?:    [- ] .*\n)*',q[j:]).end(); t=t[:i]+q[:j]+li+q[j+e:]
    if nom: t=re.sub(r'  m_Name: .*',f'  m_Name: {nom}',t,count=1)
    open(sortie,'w').write(t); return n,[len(s) for s in m['sub']]
def houppier(m,k,plan=.35,haut=.45,axe=None):
    """normales du feuillage : celles d'une masse arrondie autour du tronc, un peu de l'orientation de chaque rameau"""
    P=m['pos']; f=m['sub'][k]; v=np.unique(f); y0,y1=P[v,1].min(),P[v,1].max()
    g=np.cross(P[f[:,1]]-P[f[:,0]],P[f[:,2]]-P[f[:,0]]); g/=np.linalg.norm(g,axis=1)[:,None]+1e-9; g*=np.where(g[:,1:2]<0,-1,1)
    c=np.zeros((len(P),3)); 
    for i in range(3): np.add.at(c,f[:,i],g)
    c/=np.linalg.norm(c,axis=1)[:,None]+1e-9
    ax=np.median(P[v][:,[0,2]],0) if axe is None else np.array(axe); r=P[:,[0,2]]-ax; R=np.percentile(np.linalg.norm(r[v],axis=1),92); h=(P[:,1]-(y0+y1)/2)/((y1-y0)/2)
    o=np.c_[r[:,0]/R,h*.45+haut,r[:,1]/R]; o/=np.linalg.norm(o,axis=1)[:,None]+1e-9; n=o*(1-plan)+c*plan; n/=np.linalg.norm(n,axis=1)[:,None]+1e-9
    if m['nor'].shape[1]==4: m['nor'][v,:3]=n[v]
    else: m['nor'][v]=n[v]
    tangentes(m,k)

def allege(m, k, cible):
    """réduit le sous-maillage k à « cible » triangles en gardant ses coordonnées de texture"""
    import bpy
    f = m['sub'][k]; q, inv = np.unique(m['pos'][f.ravel()].round(4), axis=0, return_inverse=True); g = inv.reshape(-1, 3)
    ok = (g[:, 0] != g[:, 1]) & (g[:, 1] != g[:, 2]) & (g[:, 0] != g[:, 2]); g, fo = g[ok], f[ok]
    me = bpy.data.meshes.new('t'); me.from_pydata(q.tolist(), [], g.tolist()); u = me.uv_layers.new(name='uv')
    n0 = len(me.polygons); assert n0 == len(g); u.data.foreach_set('uv', m['uv'][fo.ravel()].astype('f4').ravel())
    o = bpy.data.objects.new('t', me); bpy.context.collection.objects.link(o); d = o.modifiers.new('d', 'DECIMATE'); d.ratio = cible / len(g); d.use_collapse_triangulate = True
    e = o.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh(); e.calc_loop_triangles(); L = np.array([t.loops for t in e.loop_triangles]).ravel()
    vi = np.empty(len(e.loops), 'i4'); e.loops.foreach_get('vertex_index', vi); P = np.empty(len(e.vertices) * 3, 'f4'); e.vertices.foreach_get('co', P); P = P.reshape(-1, 3)[vi[L]]
    U = np.empty(len(e.loops) * 2, 'f4'); e.uv_layers[0].data.foreach_get('uv', U); U = U.reshape(-1, 2)[L]
    bpy.data.objects.remove(o)
    return soude(P, U)

def soude(P, U):
    """sommets partagés (position et uv) et normales lissées par position"""
    q, k = np.unique(P.round(4), axis=0, return_inverse=True); k = k.ravel(); T = P.reshape(-1, 3, 3); g = np.repeat(np.cross(T[:, 1] - T[:, 0], T[:, 2] - T[:, 0]), 3, 0)
    n = np.zeros_like(q); np.add.at(n, k, g); n /= np.linalg.norm(n, axis=1)[:, None] + 1e-12
    c, a, i = np.unique(np.c_[k, U.round(4)], axis=0, return_index=True, return_inverse=True)
    r = dict(pos=P[a].astype('f4'), nor=n[k[a]].astype('f4'), uv=U[a].astype('f4'), sub=[i.reshape(-1, 3)]); r['tan'] = np.zeros((len(a), 4), 'f4'); tangentes(r, 0); return r

def reunit(*ms):
    o = {k: np.concatenate([m[k][:, :3] if k == 'nor' else m[k] for m in ms]) for k in ('pos', 'nor', 'tan', 'uv')}; n = 0; o['sub'] = []
    for m in ms: o['sub'] += [s + n for s in m['sub']]; n += len(m['pos'])
    return o

def morceaux(m, k):
    from scipy.sparse import coo_matrix; from scipy.sparse.csgraph import connected_components as cc
    s = m['sub'][k]; q, inv = np.unique(np.c_[m['pos'].round(4), m['uv'].round(3)], axis=0, return_inverse=True); f = inv.ravel()[s]; N = len(q)
    c = cc(coo_matrix((np.ones(len(f) * 2), (np.r_[f[:, 0], f[:, 1]], np.r_[f[:, 1], f[:, 2]])), (N, N)), directed=False)[1][f[:, 0]]
    return [s[c == i] for i in np.unique(c)]

class Cartes:
    """rameaux plats posés un par un ; la planche contient deux rameaux côte à côte"""
    def __init__(s, g): s.r = np.random.default_rng(g); s.P, s.U, s.F, s.n = [], [], [], 0
    def pose(s, base, L, W, N, plis=1, chute=.06, pli=(8, 28)):
        """base : pied de la tige ; L : vecteur tige ; W : vecteur largeur ; N : dessus du rameau ; plis = nombre de tronçons (0 : carte plate)"""
        r = s.r; v = r.integers(2); mir = r.random() < .5; ln = np.linalg.norm(L); w = np.linalg.norm(W); a = math.radians(r.uniform(*pli)) if plis else 0
        cols = (0, .5, 1) if plis else (0, 1); P, U = [], []; m = max(1, plis)
        for i in range(m + 1):
            t = i / m; c = base + L * t - N * (chute * ln * t * t)
            for u in cols:
                e = (u - .5) * 2; P.append(c + W * (e / 2 * math.cos(a)) - N * (abs(e) * w / 2 * math.sin(a))); uu = 1 - u if mir else u; U.append((((.004 + .992 * uu) + v) / 2, .002 + .996 * t))
        k = len(cols)
        for i in range(m):
            for j in range(k - 1):
                A = s.n + i * k + j; s.F += [(A, A + 1, A + k + 1), (A, A + k + 1, A + k)]
        s.P += P; s.U += U; s.n += len(P)
    def fini(s, **k):
        n = s.n; m = dict(pos=np.array(s.P, 'f4'), uv=np.array(s.U, 'f4'), nor=np.zeros((n, 3), 'f4'), tan=np.zeros((n, 4), 'f4'), sub=[np.array(s.F)]); houppier(m, 0, **k); return m

def unit(v): return v / (np.linalg.norm(v) + 1e-9)

def grandes_cartes(m, tronc, extra, graine):
    """pin_sylvestre, sapin_haut, sapin_noble : une carte de l'ancien modèle = un rameau plié, plus « extra » petits rameaux croisés"""
    c = Cartes(graine); ms = morceaux(m, 1); ch = set(c.r.choice(len(ms), min(extra, len(ms)), replace=False).tolist())
    for i, f in enumerate(ms):
        v = np.unique(f); X = np.linalg.lstsq(np.c_[np.ones(len(v)), m['uv'][v]], m['pos'][v].astype(float), rcond=None)[0]; W, L = X[1], X[2]; b = X[0] + W * .5
        N = unit(np.cross(W, L)); N = N if N[1] > 0 else -N; c.pose(b, L, W, N)
        if i in ch:
            a = math.radians(c.r.uniform(45, 80)) * (1 if c.r.random() < .5 else -1); W2 = W * math.cos(a) + N * np.linalg.norm(W) * math.sin(a); k = c.r.uniform(.6, .85); d = unit(L + W * c.r.uniform(-.5, .5)) * np.linalg.norm(L)
            W2 -= unit(d) * np.dot(W2, unit(d)); N2 = unit(np.cross(W2, d)); c.pose(b + L * c.r.uniform(.05, .3), d * k, W2 * k, N2 if N2[1] > 0 else -N2, plis=0)
    return reunit(allege(m, 0, tronc), c.fini())

def epicea(m, tronc, extra, graine=5):
    r = np.random.default_rng(graine); T = allege(m, 0, tronc); ms = morceaux(m, 2); P, U, F, n = [], [], [], 0; ax = np.median(m['pos'][np.unique(m['sub'][0])][:, [0, 2]], 0)
    H = np.array([m['pos'][np.unique(f)][:, 1].mean() for f in ms]); y0, y1 = H.min(), H.max(); C = np.array([ax[0], 0, ax[1]])
    def ajoute(f, a=0., dy=0., k=1., bas=0.):
        nonlocal n
        v, i = np.unique(f, return_inverse=True); p = m['pos'][v] - C; h = p[:, 1].mean(); q = p.copy(); q[:, 1] -= h; q *= k; d = np.linalg.norm(q[:, [0, 2]], axis=1); q[:, 1] -= bas * d
        c, s = math.cos(a), math.sin(a); q = np.c_[c * q[:, 0] + s * q[:, 2], q[:, 1] + h + dy, -s * q[:, 0] + c * q[:, 2]] + C; P.append(q); U.append(m['uv'][v]); F.append(i.reshape(-1, 3) + n); n += len(v)
    for f in ms: ajoute(f)
    for j in range(extra):
        i = r.integers(len(ms)); t = (H[i] - y0) / (y1 - y0); ajoute(ms[i], r.uniform(0, 2 * math.pi), r.uniform(-.55, .55), r.uniform(.72, 1.05), r.uniform(.0, .22))
    n = len(np.concatenate(P)); f = dict(pos=np.concatenate(P).astype('f4'), uv=np.concatenate(U).astype('f4'), nor=np.zeros((n, 3), 'f4'), tan=np.zeros((n, 4), 'f4'), sub=[np.concatenate(F)]); houppier(f, 0)
    s = m['sub'][1]; v, i = np.unique(s, return_inverse=True); B = dict(pos=m['pos'][v], nor=m['nor'][v], tan=m['tan'][v], uv=m['uv'][v], sub=[i.reshape(-1, 3)])
    return reunit(T, B, f)

def tube(pts, rayons, n):
    """bois simple : tube à n côtés, écorce déroulée (elle se répète tous les 0,6 m)"""
    A = np.asarray(pts, float); T = np.gradient(A, axis=0); T /= np.linalg.norm(T, axis=1)[:, None] + 1e-9; ref = np.array([0, 0, 1.]) if abs(T[0][1]) > .7 else np.array([0, 1., 0]); X = np.cross(T, ref); X /= np.linalg.norm(X, axis=1)[:, None]; Y = np.cross(T, X)
    d = np.r_[0, np.cumsum(np.linalg.norm(np.diff(A, axis=0), axis=1))] / .6; a = np.arange(n + 1) / n * 2 * math.pi; P, N, U, F = [], [], [], []
    for i, r in enumerate(rayons):
        k = np.cos(a)[:, None] * X[i] + np.sin(a)[:, None] * Y[i]; P.append(A[i] + k * r); N.append(k); U.append(np.c_[np.arange(n + 1) / n * .3, np.full(n + 1, d[i])])
    for i in range(len(A) - 1):
        for j in range(n): q = i * (n + 1) + j; F += [(q, q + 1, q + n + 2), (q, q + n + 2, q + n + 1)]
    m = dict(pos=np.concatenate(P).astype('f4'), nor=np.concatenate(N).astype('f4'), uv=np.concatenate(U).astype('f4'), sub=[np.array(F)]); t = m['pos'][m['sub'][0]]; g = np.cross(t[:, 1] - t[:, 0], t[:, 2] - t[:, 0])
    if (g * m['nor'][m['sub'][0][:, 0]]).sum() < 0: m['sub'][0] = m['sub'][0][:, ::-1]
    m['tan'] = np.zeros((len(m['pos']), 4), 'f4'); tangentes(m, 0); return m

def jeunes(gltf, cotes, seg, garde, graine=9):
    fin = cotes > 5
    """trois jeunes sapins : branches de l'original et un rameau plié par branche ; repère du maillage Unity : z en haut (le prefab le redresse)"""
    g = json.load(open(gltf)); B = open(os.path.dirname(gltf) + '/' + g['buffers'][0]['uri'], 'rb').read()
    def acc(i):
        a = g['accessors'][i]; b = g['bufferViews'][a['bufferView']]; d = {5126: '<f4', 5125: '<u4', 5123: '<u2'}[a['componentType']]; c = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3}[a['type']]
        o = b.get('byteOffset', 0) + a.get('byteOffset', 0); return np.frombuffer(B, d, a['count'] * c, o).reshape(-1, c) if c > 1 else np.frombuffer(B, d, a['count'], o)
    tr = []; ca = Cartes(graine); cs = []
    for no in g['nodes']:
        if 'mesh' not in no: continue
        dx = np.array(no.get('translation', [0, 0, 0]), float); pr = {g['materials'][p['material']]['name'][19:]: p for p in g['meshes'][no['mesh']]['primitives']}
        def m_(p):
            i = acc(p['indices']).astype(int).reshape(-1, 3); a = p['attributes']; u = acc(a['TEXCOORD_0']).astype('f4').copy(); u[:, 1] = 1 - u[:, 1]
            return dict(pos=(acc(a['POSITION']) * [-1, 1, 1]).astype('f4'), nor=(acc(a['NORMAL']) * [-1, 1, 1]).astype('f4'), uv=u, tan=np.zeros((len(u), 4), 'f4'), sub=[i[:, ::-1]])
        b = m_(pr['branches']); dd = dx * [-1, 1, 1]; H = b['pos'][:, 1].max(); c = Cartes(graine + len(cs))
        q, inv = np.unique(b['pos'].round(4), axis=0, return_inverse=True)
        from scipy.sparse import coo_matrix; from scipy.sparse.csgraph import connected_components as cc
        f = inv.ravel()[b['sub'][0]]; lab = cc(coo_matrix((np.ones(len(f) * 2), (np.r_[f[:, 0], f[:, 1]], np.r_[f[:, 1], f[:, 2]])), (len(q),) * 2), directed=False)[1]; nb = 0
        tw = acc(pr['twigs']['attributes']['POSITION']) * [-1, 1, 1]
        for i in np.unique(lab):
            p = q[lab == i]; e = np.ptp(p, axis=0)
            if e[1] > .6 * H: axe = p; continue
        ay = np.array(sorted(axe.tolist(), key=lambda v: v[1])); cx = lambda y: np.array([np.interp(y, ay[:, 1], ay[:, 0]), y, np.interp(y, ay[:, 1], ay[:, 2])])
        ry = np.array([.05, .9, 1.8, 3, 4.4, 5.6, 6.6, 99]); ry = np.r_[ry[ry < H - .3], H]; ra = [max(.012, np.percentile(np.linalg.norm((axe - [cx(v[1]) for v in axe])[:, [0, 2]][abs(axe[:, 1] - y) < .5], axis=1), 80) if (abs(axe[:, 1] - y) < .5).any() else .012) for y in ry]; bo = [tube([cx(y) for y in ry], ra, cotes)]
        for i in np.unique(lab):
            p = q[lab == i]
            if np.ptp(p, axis=0)[1] > .6 * H or len(p) < 5: continue
            r = np.array([np.linalg.norm(v[[0, 2]] - cx(v[1])[[0, 2]]) for v in p]); a, z = p[r.argmin()], p[r.argmax()]; L = z - a; l = np.linalg.norm(L)
            if l < .12: continue
            L = L * (1.18 if l > .5 else 1.35); l = np.linalg.norm(L); W = unit(np.cross(L, [0, 1, 0])) * min(l * .92, 1.5); N = unit(np.cross(W, L)); N = N if N[1] > 0 else -N; nb += 1
            if nb % 10 < garde: c.pose(a + L * .04, L, W, N, plis=seg, chute=.10)
            if fin and l > .7:
                bo.append(tube([a, a + L * .45, a + L * .9], [.016 * l, .010 * l, .003], 3)); e = 1 if nb % 2 else -1; d = unit(L + W * e * .55) * l * .62; W2 = unit(np.cross(d, [0, 1, 0])) * l * .55; N2 = unit(np.cross(W2, d)); c.pose(a + L * .2 - [0, .10 * l, 0], d, W2, N2 if N2[1] > 0 else -N2, plis=0)
        top = cx(H)
        for k in range(9):  # flèche : couronnes de petits rameaux relevés, de plus en plus courts vers la pointe
            w = np.array([math.cos(k * 2.4), 0, math.sin(k * 2.4)]); lg = .95 - .075 * k; d = unit(w + [0, .35 + .13 * k, 0]) * lg; c.pose(top + [0, -.95 + .125 * k, 0], d, unit(np.cross(d, [0, 1, 0])) * lg * .62, unit(np.cross(np.cross(d, [0, 1, 0]), d)), plis=0)
        c.pose(top - [0, .1, 0], np.array([.03, .5, 0]), np.array([.16, 0, .16]), np.array([.7, 0, -.7]), plis=0, chute=0)
        f = c.fini(axe=(top[0], top[2]), plan=.4); t = reunit(*bo); t['sub'] = [np.concatenate(t['sub'])]; print(no['name'], 'branches garnies', nb, 'aiguilles', tw.min(0).round(2), tw.max(0).round(2), 'rameaux', f['pos'].min(0).round(2), f['pos'].max(0).round(2))
        for x in (t, f): x['pos'] += dd.astype('f4')
        tr.append(t); cs.append(f)
    def un(l): m = reunit(*l); m['sub'] = [np.concatenate(m['sub'])]; return m
    m = reunit(un(tr), un(cs))
    for k in ('pos', 'nor', 'tan'): x = m[k]; m[k] = np.c_[x[:, 0], -x[:, 2], x[:, 1], x[:, 3:]] if k == 'tan' else np.c_[x[:, 0], -x[:, 2], x[:, 1]]
    return m

if __name__ == '__main__':
    import bpy
    from PIL import Image
    V, S, PL, GL = sys.argv[1:5]; noms = sys.argv[5:] or ['pin_sylvestre', 'sapin_haut', 'sapin_noble', 'epicea', 'fir_sapling_medium']; bpy.ops.wm.read_factory_settings(use_empty=True)
    def sort(n, l, m): p = f'{n}/{n}_LOD{l}.asset'; os.makedirs(f'{S}/{n}', exist_ok=True); o = lire(f'{V}/{p}'); r = ecrire(m, f'{V}/{p}', f'{S}/{p}.tmp'); os.replace(f'{S}/{p}.tmp', f'{S}/{p}'); print(p, 'sommets', len(o['pos']), '->', r[0], 'triangles', [len(s) for s in o['sub']], '->', r[1])
    G = {'pin_sylvestre': (3250, 100, 3), 'sapin_haut': (4900, 440, 4), 'sapin_noble': (4900, 470, 6)}
    for n in noms:
        if n in G: sort(n, 0, grandes_cartes(lire(f'{V}/{n}/{n}_LOD0.asset'), *G[n]))
        if n == 'epicea': sort(n, 0, epicea(lire(f'{V}/{n}/{n}_LOD0.asset'), 3300, 115))
        if n == 'fir_sapling_medium':
            for l, a in enumerate(((6, 1, 10), (5, 1, 10), (4, 0, 7))): sort(n, l, jeunes(GL, *a))
    def planche(a, b, sortie):
        for k in ('diff', 'nor'):
            x, y = Image.open(f'{PL}/{a}_{k}.png'), Image.open(f'{PL}/{b}_{k}.png'); o = Image.new(x.mode, (x.width * 2, x.height)); o.paste(x, (0, 0)); o.paste(y, (x.width, 0)); os.makedirs(os.path.dirname(f'{S}/{sortie}'), exist_ok=True); o.save(f'{S}/{sortie}_{k}.png', optimize=True)
    if os.path.exists(f'{PL}/pin2_diff.png'): planche('pin', 'pin2', 'pin_sylvestre/pin_sylvestre_leaves')
    if os.path.exists(f'{PL}/sapin2_diff.png'): planche('sapin', 'sapin2', 'sapin_noble/sapin_noble_leaves')
    for k in ('diff', 'nor'):
        if os.path.exists(f'{PL}/epicea_{k}.png'): os.makedirs(f'{S}/epicea', exist_ok=True); Image.open(f'{PL}/epicea_{k}.png').save(f'{S}/epicea/epicea_twigs_{k}.png', optimize=True)
