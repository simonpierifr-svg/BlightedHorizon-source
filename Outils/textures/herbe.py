#!/usr/bin/env python3
"""Rend aux plantes scannées (Poly Haven, CC0) leur découpe d'origine et fabrique l'herbe sèche. herbe.py <Resources/Props> <dossier des cartes de découpe>"""
import sys,os,re,uuid,numpy as np
from PIL import Image
from scipy import ndimage as nd
P,A=sys.argv[1:3]
def reglages(src,dst,neuf=False):
    t=open(src).read()
    for k,v in (('alphaIsTransparency',1),('mipMapsPreserveCoverage',1),('alphaTestReferenceValue',.5),('alphaUsage',1),('textureCompression',2)): t=re.sub(rf'(\n\s+{k}): \S+',rf'\1: {v}',t)
    if neuf: t=re.sub(r'guid: \w+','guid: '+uuid.uuid4().hex,t,1)
    open(dst,'w').write(t)
for i in ('grass_medium_01','shrub_02','shrub_03','shrub_04','weed_plant_02'):
    j=f'{P}/{i}/{i}_diff_hd.jpg'; d=np.asarray(Image.open(j).convert('RGB')); h,w=d.shape[:2]
    a=np.asarray(Image.open(f'{A}/{i}.png')).astype(float); a=(a/ (65535. if a.max()>255 else 255.))*255
    if a.ndim==3: a=a[...,0]
    a=np.asarray(Image.fromarray(a.astype('f4')).resize((w,h),Image.LANCZOS)).clip(0,255)
    # couleur des brins étendue dans le vide : plus de liseré sombre au loin
    idx=nd.distance_transform_edt(a<128,return_distances=False,return_indices=True); d=d[idx[0],idx[1]]
    def ecrire(c,n): Image.fromarray(np.dstack([c,a.astype('u1')])).save(n)
    ecrire(d,j[:-4]+'.png'); reglages(j+'.meta',j[:-4]+'.png.meta'); os.remove(j); os.remove(j+'.meta')
    if i=='grass_medium_01':
        f=d.astype(float)/255; L=f@[.3,.55,.15]; b=nd.gaussian_filter(np.random.default_rng(3).normal(size=L.shape),40); b/=b.std()
        t=np.stack([1.0+0*b,.83+.02*b,.50+.03*b],2); s=np.clip((L**.8)[...,None]*1.55*t,0,1); s=s*.88+f*.12
        n=f'{P}/{i}/{i}_sec_diff_hd.png'; ecrire((s*255).astype('u1'),n); reglages(j[:-4]+'.png.meta',n+'.meta',True)
    print(i,d.shape,'plein %.0f %%'%(100*(a>127).mean()))
