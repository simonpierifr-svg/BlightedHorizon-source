from solve import *; import sys
S=sys.argv[1]; A=Arme("fusil"); C=Champ(A,(-.09,-.12,.03),(.10,.12,.30)); best=None
for z in (.206,.216):
  for b in ((.97,0,.2),(.9,0,.42),(1,0,0)):
    for y in (.0,-.012):
      T=D.poignet((.016,y,z),(0,.95,-.31),b)
      for p0 in ([0,0,48,0,5,20],[-15,-15,50,0,0,40]):
        d=resous(D,C,T,{1:np.array([-.001,.027,.1115])},pouce=np.array([-.023,.012,.165]),po0=p0,avb=(-.35,.45,-.8),verb=False,libre=.4,n=40); 
        th=min(float((C(D.capsules(d["M"],n))-D.ray[n]).min()*1000) for n in D.pc[1:]); r=D.pc[3]; px=(d["M"][r]@np.r_[D.dec[r]+[0,.01,0],1])[:3]; e=np.linalg.norm(px-[-.023,.012,.165])*1000
        print(z,b,y,p0[0],"pen pouce",round(th,1),"écart cible",round(e,1)); 
        k=e-3*min(0,th+1)
        if best is None or k<best[0]: best=(k,d,px)
d=best[1]; print(best[0],best[2]); bilan(D,d,C); print(d["fl"].round(),d["po"].round(),d["ec"].round(), d["T"])
gl=globaux({D:d["M"]},np.eye(4),{".R":np.array([.19,-.02,.42])},{".R":(.7,-1,0)})
for m in Ga.pts: gl[m]=np.eye(4)*1e-6
gl[Ga.ep]=gl[Ga.co]=np.eye(4)*1e-6
controle(A,gl,(0,0,.17),S+"/p1.png",.2,vues=["droite","gauche","dessus","dessous","derriere","arriere-gauche"])
