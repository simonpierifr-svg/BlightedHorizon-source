from mh import *
O=np.array([25.65,2.61,128.87])
def norm(v): return v/np.linalg.norm(v)
def cible():
    noms,_=prefab(); A=asset('Object_8.asset'); S=asset('Object_7.asset')
    J={n.rsplit('_',1)[0]:np.linalg.inv(m)[:3,3]-O for n,m in zip(noms,A['BP']) if '.L' in n and 'end' not in n}
    idx={n.rsplit('_',1)[0]:i for i,n in enumerate(noms) if 'end' not in n}
    P=A['P']-O; g=P[:,0]>-10
    for f in '12345':
        d='Finger_%s_%s.L'%(f,'4' if f=='1' else '3'); k=idx[d]; w=(A['W']*(A['B']==k)).sum(1); q=P[w>.5]
        a=norm(J[d]-J['Finger_%s_%s.L'%(f,'3' if f=='1' else '2')]); c=q@a; J['bout'+f]=J[d]+a*(c.max()-J[d]@a)
    return J,idx,A,S
if __name__=='__main__':
    J,idx,A,S=cible()
    V,VT,F,FT,B,W=charger()
    for f in '12345':
        ks=(['1_2','1_3','1_4'] if f=='1' else [f+'_1',f+'_2',f+'_3']); t=[J['Finger_%s.L'%k] for k in ks]+[J['bout'+f]]
        m=[B['finger%s-%d.R'%(f,i)][0] for i in(1,2,3)]+[B['finger%s-3.R'%f][1]]
        print(f,'cible',np.linalg.norm(np.diff(t,axis=0),axis=1).round(4),'mh',np.linalg.norm(np.diff(m,axis=0),axis=1).round(4)*100//1/100, [ (np.linalg.norm(t[i+1]-t[i])/np.linalg.norm(m[i+1]-m[i])).round(4) for i in range(3)])
    print('avant-bras',np.linalg.norm(J['Hand_1.L']-J['Arm_2.L'])/np.linalg.norm(B['wrist.R'][0]-B['lowerarm01.R'][0]), 'main', np.linalg.norm(J['Finger_3_1.L']-J['Hand_1.L'])/np.linalg.norm(B['finger3-1.R'][0]-B['wrist.R'][0]))
    # rayon des phalanges dans la main actuelle
    P=A['P']-O
    for n in ['Finger_2_1','Finger_2_2','Finger_2_3','Finger_3_2','Finger_5_2','Finger_1_3','Finger_1_4','Hand_1','Arm_2']:
        k=idx[n+'.L']; w=(A['W']*(A['B']==k)).sum(1)>.8; q=P[w]
        if len(q)<5: continue
        c=q-q.mean(0); u=np.linalg.svd(c)[2][0]; r=np.linalg.norm(c-np.outer(c@u,u),axis=1); print(n,len(q),'rayon mm',(r.mean()*1000).round(1),(r.max()*1000).round(1))
