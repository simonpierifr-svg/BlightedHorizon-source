from noyau import *; import sys
S=sys.argv[1]
def grille(v,im,ax,pas):
    d=ImageDraw.Draw(im);  k=v.k
    c=v.o
    for q in np.arange(-0.6,0.61,pas):
        a=v.proj(np.array([[0,-1,q],[0,1,q]]) if ax=="x" else np.array([[-1,0,q],[1,0,q]]))/k; d.line([tuple(a[0][:2]),tuple(a[1][:2])],fill=(90,200,255) if abs(q)<1e-6 else (110,120,150)); d.text((a[0][0]+1 if 0<a[0][0]<im.width else 5,12),"%.2f"%q,fill=(255,255,0))
        if ax=="x":
            a=v.proj(np.array([[0,q,-2],[0,q,2]]))/k; y=a[0][1]
            if 0<y<im.height: d.line([(0,y),(im.width,y)],fill=(90,200,255) if abs(q)<1e-6 else (110,120,150)); d.text((2,y),"%.2f"%q,fill=(255,255,0))
for nom,ech,rot in [("fusil_assaut",1,np.eye(3)),("fusil_pompe",1/9.4,np.eye(3)),("pistolet",1,np.eye(3))]:
    g=G(nom); l=[]
    for ax,dr,h in [("x",(1,0,0),(0,1,0)),("y",(0,1,0),(-1,0,0))]:
        t=0.45 if nom!="pistolet" else 0.17
        if nom=="pistolet" and ax=="x": dr=(0,0,1)
        v=Vue(1400,620,np.array(dr)*1.0,(0,0,0),h,taille=t,k=1)
        for p in g.prims: v.mesh(p["POSITION"]*ech@rot.T,p["NORMAL"]@rot.T,p["TEXCOORD_0"],p["idx"],p["tex"],p["teinte"])
        i=v.image(nom+" vu de "+str(dr))
        if nom!="pistolet": grille(v,i,ax,0.05)
        l.append(i)
    planche(l,1,f"{S}/{nom}.png")
