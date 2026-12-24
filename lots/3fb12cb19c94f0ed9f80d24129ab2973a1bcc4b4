# Planche des enseignes : 24 panneaux peints et usés (2 colonnes x 12 lignes), dessinés ici, aucun fichier externe.
import numpy as np, sys
from PIL import Image, ImageDraw, ImageFont, ImageFilter
GRAS=sys.argv[1]; SERIF=sys.argv[2]; out=sys.argv[3]
SEUL=sys.argv[4] if len(sys.argv)>4 else None                # un seul panneau, dans son propre fichier (ex. MÉTRO)
L=[("MAIRIE",(226,220,204),(38,44,62),1),("CAFÉ DU CENTRE",(120,28,26),(238,226,196),1),
("BANQUE DE L'ÎLE",(34,58,48),(222,204,150),1),("BOULANGERIE",(196,150,84),(60,30,18),1),
("CINÉMA REX",(24,24,30),(226,60,44),0),("PHARMACIE",(232,234,230),(28,122,62),0),
("HÔTEL BELLEVUE",(40,54,86),(230,220,196),1),("ÉPICERIE",(58,96,54),(240,232,208),0),
("GARAGE MOREL",(214,176,44),(28,28,28),0),("POSTE",(228,196,40),(24,50,110),0),
("POMPIERS",(166,30,24),(240,238,230),0),("GENDARMERIE",(30,48,92),(236,236,232),0),
("ÉCOLE",(222,216,200),(128,40,30),1),("HARLOW",(236,236,232),(30,30,32),0),
("CRIÉE",(38,86,120),(238,238,230),0),("PÊCHERIE",(226,222,208),(26,66,96),1),
("BASE DE LA GARDE",(70,78,54),(232,226,200),0),("ZONE MILITAIRE",(196,40,32),(244,240,232),0),
("AÉRODROME DE VALMONT",(232,232,226),(26,56,104),0),("RANCH DES TROIS-CHÊNES",(98,66,38),(236,214,164),1),
("FERME DES AULNES",(236,228,206),(60,84,42),1),("MORVAN",(236,236,232),(30,30,32),0),
("CAPITAINERIE",(236,234,226),(24,60,108),0),("GARE DE TRIAGE",(28,58,108),(238,238,234),0)]
if SEUL: L=[(SEUL,(22,58,122),(240,240,236),0)]
W,H=1024,170; img=Image.new("RGB",(2048,2048),(90,86,80)); rng=np.random.default_rng(7)
def bruit(w,h,ech):
    a=rng.random((max(2,h//ech),max(2,w//ech)))
    return np.asarray(Image.fromarray((a*255).astype("uint8")).resize((w,h),Image.BICUBIC)).astype(float)/255
for i,(t,f,c,serif) in enumerate(L):
    p=Image.new("RGB",(W,H),f); d=ImageDraw.Draw(p)
    d.rectangle((10,10,W-11,H-11),outline=c,width=5)
    s=118
    while True:
        F=ImageFont.truetype(SERIF if serif else GRAS,s); b=d.textbbox((0,0),t,font=F)
        if b[2]-b[0]<W-90: break
        s-=4
    d.text(((W-b[2]-b[0])/2,(H-b[3]-b[1])/2),t,font=F,fill=c)
    a=np.asarray(p).astype(float)
    n=bruit(W,H,90)*.5+bruit(W,H,24)*.3+bruit(W,H,5)*.2
    v=np.linspace(0,1,H)[:,None]
    a*=(.80+.22*n)[...,None]
    ecaille=np.clip((n-.70)*14,0,1)                       # peinture partie : tôle rouillée dessous
    rouille=np.stack([92+50*bruit(W,H,7),54+24*bruit(W,H,7),34+12*bruit(W,H,7)],-1)
    a=a*(1-ecaille[...,None])+rouille*ecaille[...,None]
    coul=np.clip((bruit(W,2,16)[:1]-.6)*3,0,1)*np.clip(1-v,0,1)*.45
    a=a*(1-coul[...,None])+np.array([84,52,34])*coul[...,None]
    img.paste(Image.fromarray(np.clip(a,0,255).astype("uint8")),((i%2)*1024,(i//2)*170))
if SEUL: img=img.crop((0,0,1024,170)).resize((1024,256))
img.save(out,quality=93)
