from noyau import *; import sys
g=G("Bras"); S=sys.argv[1]; R,T=g.anim("gunidle",0); gl=g.globaux(R,T)
cols=[(255,120,80),(80,255,80),(80,120,255),(255,255,60)]
def rend(q,txt,oe,ci,t,h=(0,1,0),plat=True):
    v=Vue(700,520,oe,ci,h,taille=t)
    for i in q:
        p=g.prims[i]; P,N=g.habille(p,gl); tx=np.zeros((2,2,3),np.uint8); tx[:]=cols[i]; v.mesh(P,N,p["TEXCOORD_0"],p["idx"],tx if plat else p["tex"],p["teinte"])
    return v.image(txt)
print(gl[31][:3,3],gl[6][:3,3])
c=(gl[31][:3,3]+gl[6][:3,3])/2
l=[rend([0,1,2,3],"tout dessus",c+[0,3,0],c,.7,(0,0,1)),rend([0,1,2,3],"tout face",c+[0,0,3],c,.4),rend([0],"0",c+[0,3,0],c,.7,(0,0,1)),rend([1],"1",c+[0,3,0],c,.7,(0,0,1)),rend([2],"2",c+[0,3,0],c,.7,(0,0,1)),rend([3],"3",c+[0,3,0],c,.7,(0,0,1)),rend([0,1,2,3],"tex dessus",c+[0,3,0],c,.7,(0,0,1),False),rend([0,1,2,3],"tex droite",c+[-3,0.5,0],c,.7,(0,1,0),False)]
planche(l,2,S+"/b2.png")
