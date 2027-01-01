# calcule toutes les prises en main -> prises.json. usage : prises.py dossier_images [nom...]
from solve import *; import sys
S=sys.argv[1]; Q=sys.argv[2:]; F=os.path.join(ICI,"prises.json"); O=json.load(open(F)) if os.path.exists(F) else {}
PO=([-15,-15,50,0,0,40],[-27,8,16,0,40,16],[-10,-30,30,5,20,10]); PGP=([-3,-17,55,39,19,35],[0,0,50,0,0,0],[10,-20,50,20,0,10],[-20,-25,30,0,0,0],[-30,-10,52,0,10,10]); PG=([5,-24,33,30,15,20],[0,0,20,10,20,10])
def garde(n,m,b):
    if os.path.exists(F): O.update(json.load(open(F)))
    O[n]=dict(T=b["T"].tolist(),q={BR.noms[k]:mq(R).tolist() for k,R in b["r"].items()},fl=b["fl"].tolist(),ec=b["ec"].tolist(),po=b["po"].tolist()); json.dump(O,open(F,"w"))
def relit(n,m): o=O[n]; T=np.array(o["T"]); return m.pose(T,np.array(o["fl"]),o["po"],o["ec"])
cache=lambda m:{k:np.eye(4)*1e-6 for k in list(m.pts)+[m.ep,m.co]}
def voir(A,n,mains,c,t,ep,vues,**k):
    gl=globaux(mains,np.eye(4),ep,{".R":(.7,-1,0.2),".L":(-.6,-1,0.2)})
    for m in (D,Ga):
        if m not in mains: gl.update(cache(m))
    for m in mains: print("  ",n,m.suf,"bras",np.round(m.info,2))
    controle(A,gl,c,f"{S}/{n}.png",t,vues=vues,**k)
V6=["droite","gauche","dessus","dessous","devant","arriere-gauche","avant-gauche","avant-droite","derriere"]
fait=lambda n: not Q or n in Q
AVD=(-.2,.3,-.9); AVG=(.35,.4,-.8)
if fait("fusil"):
    A=Arme("fusil"); C=Champ(A,(-.09,-.12,.03),(.10,.12,.30)); C2=Champ(A,(-.12,-.09,-.28),(.12,.2,.04))
    Ts=[D.poignet((.016,-.012,z),(0,.95,-.31),b) for z in (.206,.214) for b in ((.9,0,.42),(1,0,.1))]
    d=meilleur(D,C,Ts,{1:np.array([-.001,.027,.1115])},np.array([-.023,.012,.165]),PO,avb=AVD,libre=.4); garde("fusil_d",D,d)
    Ts=[Ga.poignet((0,.045,z),(-.25,0,-.95),b) for z in (-.10,-.115) for b in ((-.35,-.93,0),(-.6,-.8,0))]
    g=meilleur(Ga,C2,Ts,{},np.array([-.034,.082,-.135]),PG,contact=(1,2,3,4),avb=AVG); garde("fusil_g",Ga,g)
    ep={".R":(.12,-.18,.68),".L":(-.22,-.16,.38)}
    voir(A,"fusil_1",{D:d["M"],Ga:g["M"]},(0,0,.17),.24,ep,V6); voir(A,"fusil_2",{D:d["M"],Ga:g["M"]},(0,.06,-.11),.24,ep,V6)
if fait("pistolet"):
    A=Arme("pistolet"); C=Champ(A,(-.09,-.12,-.07),(.09,.10,.2))
    Ts=[D.poignet((.016,y,z),(0,.98,-.17),b) for z in (.098,.106) for y in (-.016,-.024) for b in ((.9,0,.42),(1,0,.1))]
    d=meilleur(D,C,Ts,{1:np.array([-.001,.006,.004])},np.array([-.022,.020,.045]),PO,avb=(-.25,.25,-.95),libre=.4); garde("pistolet_d",D,d)
    B=D.boules(d["M"],[D.pc[1:]]+D.d[1:]); 
    Ts=[Ga.poignet((-.024,y,z),(0,.95,-.3),b) for z in (.075,.06) for y in (-.03,-.02) for b in ((-.9,-.1,-.4),(-.8,0,-.7),(-1,0,0))]
    g=meilleur(Ga,C,Ts,{},np.array([-.025,.026,-.002]),PG,contact=(1,2,3,4),avb=(.4,.25,-.9),libre=.4,autres=B); garde("pistolet_g",Ga,g)
    voir(A,"pistolet_1",{D:d["M"],Ga:g["M"]},(0,-.01,.05),.22,{".R":(.2,-.2,.62),".L":(-.2,-.2,.5)},V6)
    voir(A,"pistolet_2",{D:d["M"]},(0,-.01,.05),.22,{".R":(.2,-.2,.62)},V6)
if fait("pompe"):
    A=Arme("pompe"); C=Champ(A,(-.09,-.10,.03),(.10,.15,.32)); C2=Champ(A,(-.12,-.09,-.30),(.12,.17,.0))
    PX=([-20,0,0,0,10,10],[-30,-20,-20,0,10,10],[0,-25,-20,0,0,0],[20,-25,10,0,5,5],[-10,25,-20,0,10,5],[30,0,-30,0,5,5],[-30,30,20,0,10,10],[0,-30,40,0,10,20])
    # pouce allongé à droite de la poignée : rien ne dépasse au-dessus de la crosse en visée
    Ts=[D.poignet((.018,0,.195),(0,.88,-.47),b) for b in ((.9,0,.42),(1,0,.1))]
    d=meilleur(D,C,Ts,{1:np.array([-.001,.006,.0915])},np.array([.027,.045,.125]),PX+PO,avb=(-.25,.6,-.75),libre=.9); garde("pompe_d",D,d)
    Ts=[Ga.poignet((0,.022,z),(-.25,0,-.95),b) for z in (-.15,-.17) for b in ((-.35,-.93,0),(-.6,-.8,0))]
    g=meilleur(Ga,C2,Ts,{},np.array([-.028,.058,-.178]),PGP,contact=(1,2,3,4),avb=AVG); garde("pompe_g",Ga,g)
    ep={".R":(.12,-.18,.68),".L":(-.22,-.18,.36)}
    voir(A,"pompe_1",{D:d["M"],Ga:g["M"]},(0,.02,.16),.24,ep,V6); voir(A,"pompe_2",{D:d["M"],Ga:g["M"]},(0,.04,-.15),.24,ep,V6)

if fait("fusil_charg"):
    A=Arme("fusil"); M_=Piece(A,"chargeur",lambda m:"chargeur" in m); C=Champ(M_,(-.12,-.2,-.14),(.12,.10,.12))
    Ts=[Ga.poignet(p,(0,.86,.5),b) for p in ((-.012,-.06,-.045),(-.012,-.075,-.05)) for b in ((-.45,-.45,-.75),(-.8,-.3,-.5))]
    g=meilleur(Ga,C,Ts,{},np.array([-.021,-.035,.012]),PGP,contact=(1,2,3,4),avb=(.3,.75,-.6),libre=.4); garde("fusil_charg",Ga,g)
    voir(A,"fusil_charg",{Ga:g["M"]},(0,-.03,0),.3,{".L":(-.22,-.3,.3)},V6)
if fait("fusil_armer"):
    A=Arme("fusil"); C=Champ(A,(-.09,-.06,-.12),(.16,.2,.16))
    Ts=[D.poignet((.045,y,z),(0,1,-.1),b) for z in (.045,.06) for y in (.07,.085) for b in ((1,.2,0),(.8,.6,0))]
    d=meilleur(D,C,Ts,{1:np.array([.036,.088,-.037])},None,PO,contact=(),avb=(-.5,.5,-.7),libre=.3,wpaume=0); garde("fusil_armer",D,d)
    voir(A,"fusil_armer",{D:d["M"]},(0.02,.08,0),.3,{".R":(.2,-.2,.5)},V6)
if fait("pistolet_charg"):
    h=nz((0,.988,-.155)); R=axe((1,0,0),np.degrees(np.arctan2(h[2],h[1]))); P_=Forme("chargeur_p",[boite(np.array([0,-.018,.0665]),(.017,.098,.028),R),boite(np.array([0,-.018,.0665])-h*.05,(.021,.006,.034),R)]); C=Champ(P_,(-.12,-.18,-.05),(.12,.09,.2),exclu=None)
    Ts=[Ga.poignet((-.004,-.062,.075),h,b) for b in ((-.8,-.1,-.6),(-.9,0,.3),(-.6,0,-.8))]
    g=meilleur(Ga,C,Ts,{},np.array([-.016,-.025,.085]),PGP,contact=(1,2,3),avb=(.35,.6,-.7),libre=.4); garde("pistolet_charg",Ga,g)
    voir(P_,"pistolet_charg",{Ga:g["M"]},(0,-.04,.07),.24,{".L":(-.2,-.2,.45)},V6)
if fait("pistolet_culasse"):
    A=Arme("pistolet"); C=Champ(A,(-.12,-.05,-.08),(.12,.18,.2))
    Ts=[Ga.poignet((x,.066,.055),(.25,0,.97),(-.15,1,0)) for x in (-.008,.004)]
    g=meilleur(Ga,C,Ts,{},np.array([-.021,.047,.075]),PGP,contact=(1,2,3,4),avb=(.8,.2,-.5),libre=.4); garde("pistolet_culasse",Ga,g)
    voir(A,"pistolet_culasse",{Ga:g["M"]},(0,.05,.05),.24,{".L":(-.25,-.15,.45)},V6)
if fait("cartouches"):
    P_=Forme("cartouches",[tour(CARTOUCHE,c=(0,.0107,0)),tour(CARTOUCHE,c=(0,-.0107,0))]); C=Champ(P_,(-.14,-.14,-.14),(.14,.14,.14))
    Ts=[Ga.poignet((-.03,-.01,.02),(-.1,.5,-.85),b) for b in ((-.7,-.6,-.2),(-.3,-.9,0))]
    g=meilleur(Ga,C,Ts,{1:np.array([.0195,.008,-.004]),2:np.array([.0195,-.010,.004])},np.array([-.0195,.005,-.005]),PGP,contact=(),avb=(.5,.45,-.7),libre=.2,wpaume=0); garde("cartouches",Ga,g)
    voir(P_,"cartouches",{Ga:g["M"]},(0,0,0),.24,{".L":(-.25,-.25,.4)},V6)
if fait("torche_d"):
    P_=Forme("torche",[tour(TORCHE)]); C=Champ(P_,(-.12,-.12,-.13),(.12,.12,.16))
    Ts=[D.poignet((0,-.0145,z),(.35,.1,-.93),b) for z in (.02,.035) for b in ((.25,-.95,0),(.7,-.7,0))]
    d=meilleur(D,C,Ts,{},np.array([-.004,.0245,-.02]),PO+([0,0,30,10,10,10],),contact=(1,2,3,4),avb=(-.25,.35,-.9),libre=.4); garde("torche_d",D,d)
    voir(P_,"torche_d",{D:d["M"]},(0,0,0),.24,{".R":(.12,-.18,.5)},V6)
if fait("bandage_d"):
    P_=Forme("bandage",[tour([(-.026,0),(-.026,.022),(.026,.022),(.026,0)])]); C=Champ(P_,(-.14,-.14,-.14),(.14,.14,.14))
    Ts=[D.poignet((.03,-.01,z),(.1,.5,-.85),b) for z in (.01,.03) for b in ((.7,-.6,-.2),(.9,0,.3))]
    d=meilleur(D,C,Ts,{1:np.array([.004,-.022,-.012]),2:np.array([.004,-.022,.008])},np.array([.002,.022,-.002]),PGP,contact=(),avb=(-.6,.25,-.7),libre=.2,wpaume=0); garde("bandage_d",D,d)
    voir(P_,"bandage_d",{D:d["M"]},(0,0,0),.24,{".R":(.3,-.2,.35)},V6)
if fait("bouteille_d"):
    P_=Forme("bouteille",[tour(BOUTEILLE,axe_=(0,1,0))]); C=Champ(P_,(-.14,-.16,-.14),(.14,.20,.14))
    Ts=[D.poignet((.034,y,z),(0,1,-.05),b) for y in (.0,) for z in (.0,.008) for b in ((1,0,.1),(.9,0,.42))]
    d=meilleur(D,C,Ts,{},np.array([-.030,.022,-.014]),PGP,contact=(1,2,3,4),avb=(-.2,.45,-.85),libre=.4); garde("bouteille_d",D,d)
    voir(P_,"bouteille_d",{D:d["M"]},(0,.02,0),.3,{".R":(.15,-.3,.45)},V6)
