from base import *
def charger():
    V=[];VT=[];F=[];FT=[];G={};g=None;S=[]
    for l in open(MH+'3dobjs/base.obj'):
        p=l.split()
        if not p: continue
        if p[0]=='v': V.append([float(x) for x in p[1:4]])
        elif p[0]=='vt': VT.append([float(x) for x in p[1:3]])
        elif p[0]=='g': g=p[1]
        elif p[0]=='f':
            a=[x.split('/') for x in p[1:]]; f=[int(x[0])-1 for x in a]
            G.setdefault(g,set()).update(f)
            if g=='body': F.append(f); FT.append([int(x[1])-1 for x in a])
    V=np.array(V)
    def cible(f,k):
        for l in gzip.open(MH+'targets/'+f,'rt'):
            q=l.split()
            if len(q)==4 and q[0].isdigit(): V[int(q[0])]+=k*np.array([float(x) for x in q[1:]])
    cible('macrodetails/caucasian-male-young.target.gz',1); cible('macrodetails/universal-male-young-averagemuscle-averageweight.target.gz',.45); cible('macrodetails/universal-male-young-maxmuscle-averageweight.target.gz',.55)
    cible('arms/r-lowerarm-muscle-incr.target.gz',.35)
    R=json.load(open(MH+'rigs/standard/rig.default.json')); R=R.get('bones',R)
    def pos(e):
        if e['strategy']=='CUBE': return V[list(G[e['cube_name']])].mean(0)
        if e['strategy']=='MEAN': return V[e['vertex_indices']].mean(0)
        return V[e['vertex_index']]
    B={k:(pos(R[k]['head']),pos(R[k]['tail'])) for k in R if k.endswith('.R') and any(x in k for x in('arm','finger','wrist','meta'))}
    W=json.load(open(MH+'rigs/standard/weights.default.json'))['weights']
    return V,np.array(VT),F,FT,B,{k:W[k] for k in B}
if __name__=='__main__':
    V,VT,F,FT,B,W=charger()
    for k in B: print(k,B[k][0].round(3),B[k][1].round(3),len(W[k]))
