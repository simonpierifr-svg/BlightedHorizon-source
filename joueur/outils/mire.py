from armes import *
def prof(A,z0,z1,pas=.001,w=.012):
    # profil haut vu de derrière : y max par colonne x (échantillonnage des triangles)
    t=A.tri.reshape(-1,3,3); t=t[(t[:,:,2].max(1)>z0)&(t[:,:,2].min(1)<z1)&(t[:,:,1].max(1)>.03)]; u=np.array([(i/12,j/12) for i in range(13) for j in range(13-i)]); b=np.c_[1-u.sum(1),u]; P=np.einsum("kb,tbc->tkc",b,t).reshape(-1,3); P=P[(P[:,2]>z0)&(P[:,2]<z1)]
    return [(round(x*1000,1),round(P[abs(P[:,0]-x)<pas/2][:,1].max()*1000,1)) if (abs(P[:,0]-x)<pas/2).any() else None for x in np.arange(-w,w+1e-9,pas)]
A=Arme("fusil")
for z in ((-.42,-.40),(-.40,-.385)): print("ak avant",z,prof(A,*z))
for z in ((-.02,-.012),(-.012,-.004),(-.004,.004),(.004,.012),(.012,.02),(.02,.03)): print("ak arr",z,prof(A,*z))
P=Arme("pistolet")
for z in ((-.11,-.105),(-.105,-.095),(-.095,-.085),(.04,.05),(.05,.055),(.055,.06),(.06,.065),(.065,.075)): print("p",z,prof(P,*z))
S=Arme("pompe")
for z in ((-.49,-.48),(-.48,-.47),(-.47,-.46),(-.05,-.04),(-.04,-.03)): print("s",z,prof(S,*z))
