# Étiquettes imprimées des objets (bandeaux de 1024 x 256 empilés), dessinées ici.
import numpy as np, os, glob
from PIL import Image, ImageDraw, ImageFont
from scipy.ndimage import gaussian_filter
T=os.path.dirname(os.path.abspath(__file__))+"/../textures/"; rng=np.random.default_rng(3)
P=[p for p in glob.glob("/usr/share/fonts/**/*.ttf",recursive=True)]; g=next((p for p in P if "Bold" in p and "Sans" in p and "Oblique" not in p),P[0]); f=lambda t:ImageFont.truetype(g,t)
im=Image.new("RGB",(1024,1024)); d=ImageDraw.Draw(im)
def c(x,y,t,s,col): d.text((x,y),t,font=f(s),fill=col,anchor="mm")
# alcool
d.rectangle((0,0,1024,256),fill=(206,203,190)); d.rectangle((0,0,1024,34),fill=(43,78,96)); d.rectangle((0,224,1024,256),fill=(43,78,96))
for x in (256,768): c(x,100,"ALCOOL",86,(38,60,74)); c(x,172,"70 %  USAGE EXTERNE",30,(90,40,34))
# conserve
d.rectangle((0,256,1024,512),fill=(121,38,27)); d.rectangle((0,284,1024,300),fill=(206,172,98)); d.rectangle((0,468,1024,484),fill=(206,172,98))
for x in (256,768): d.ellipse((x-190,312,x+190,456),fill=(212,196,160)); c(x,368,"HARICOTS",58,(92,30,20)); c(x,418,"400 g",32,(92,30,20))
# eau
d.rectangle((0,512,1024,768),fill=(178,196,204)); d.rectangle((0,700,1024,768),fill=(44,92,128))
for x in (256,768): c(x,594,"EAU",104,(32,78,116)); c(x,664,"DE SOURCE",32,(32,78,116)); c(x,734,"50 cl",36,(210,220,222))
# poudre
d.rectangle((0,768,1024,1024),fill=(66,62,44)); d.rectangle((0,800,1024,992),fill=(186,164,108))
for x in (256,768): c(x,868,"POUDRE",78,(40,34,24)); c(x,940,"À RECHARGER",36,(120,34,22))
a=np.asarray(im).astype(float); n=rng.normal(0,1,(1024,1024)); b=sum(gaussian_filter(n,s,mode="wrap")*s*w for s,w in ((30,1),(8,.7),(2,.5))); k=np.clip(1-.16*np.clip(b,-1,3),.45,1.08)[...,None]; u=(b>1.25)[...,None]*.35
Image.fromarray((a*k*(1-u)+np.array([150,138,116])*u).clip(0,255).astype(np.uint8)).save(T+"etiquettes.jpg",quality=92); print("ok")
