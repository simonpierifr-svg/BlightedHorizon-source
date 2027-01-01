# prises.json -> ../prises.gd
from mains import *
D,Ga=Main(".R"),Main(".L"); O=json.load(open(ICI+"/prises.json")); m={"d":D,"g":Ga}
def ordre(h): return [h.h2]+h.pc+sum(h.d[1:],[])
def q4(R): q=mq(R); return "Quaternion(%.5f, %.5f, %.5f, %.5f)"%tuple(q)
def b3(T): T=np.array(T); return "Transform3D(Vector3(%.5f, %.5f, %.5f), Vector3(%.5f, %.5f, %.5f), Vector3(%.5f, %.5f, %.5f), Vector3(%.5f, %.5f, %.5f))"%tuple(T[:3,:4].T.ravel())
L=["# Fichier calculé par outils/exporte.py : prises en main (poignet dans le repère de l'objet, puis 17 os de la main).","class_name PrisesMain","extends RefCounted",""]
L.append("const NOMS := %s"%json.dumps([BR.noms[n].split(".R")[0] for n in ordre(D)]))
P={}
def ajoute(nom,h,T,fl,po,ec):
    h.pose(T,np.array(fl,float),po,ec); P[nom]=(T,[h.r[n] for n in ordre(h)])
for n,o in O.items():
    h=Ga if n in("fusil_g","pistolet_g","pompe_g","fusil_charg","pistolet_charg","pistolet_culasse","cartouches") else D; fl=np.array(o["fl"])
    if n=="fusil_armer": fl[1:]=[[22,38,25],[48,60,30],[62,72,35]]; o["po"]=[0,0,20,10,25,20]
    ajoute(n,h,np.array(o["T"]),fl,o["po"],o["ec"])
for c,h in m.items(): ajoute("ouverte_"+c,h,np.eye(4),[[14,20,12],[18,24,14],[22,28,16],[26,30,18]],[0,0,18,6,12,8],[4,1,-2,-4]); ajoute("poing_"+c,h,np.eye(4),[[74,98,50],[78,98,52],[80,98,52],[82,95,52]],[-10,0,35,20,40,40],[0]*4)
L.append("static var PRISES: Dictionary = {"); 
for n,(T,r) in P.items(): L.append('\t"%s": [%s, [%s]],'%(n,b3(T),", ".join(q4(x) for x in r)))
L.append("}")
for c,h in m.items(): L.append("static var LIE_%s: Array[Basis] = [%s, %s]  # avant-bras, poignet dans la pose de liaison"%(c.upper(),*["Basis(%s)"%q4(h.loc[n]) for n in (h.co,h.po)]))
open(ICI+"/../prises.gd","w").write("\n".join(L)+"\n"); print(list(P))
