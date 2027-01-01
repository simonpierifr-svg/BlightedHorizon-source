"""Pose les textures des modèles exportés par ExportGodot : matieres.py <brut> <sortie>. Masque HDRP (R métal, V occlusion, A lissé) -> ORM glTF (R occlusion, V rugosité, B métal)."""
import sys, os, json, glob, shutil
from concurrent.futures import ProcessPoolExecutor
from PIL import Image
R = '/home/user/BlightedHorizon/Assets/Resources'
brut, sortie = sys.argv[1], sys.argv[2]
MAX = 2048
index = {}
for d, _, fs in os.walk(R):
    if '/Textures' in d or '/Kenney' in d: continue
    for f in fs:
        if f.lower().endswith(('.png', '.jpg')): index.setdefault(os.path.basename(d), []).append(os.path.join(d, f))

def trouve(nom, mat, quoi, seul):
    suf = {'base': ['diff'], 'normale': ['nor', 'normal', 'nor_gl'], 'masque': ['mask']}[quoi]
    dossier = nom if nom in index else {'Bras': 'FirstPerson'}.get(nom, 'Characters' if nom.startswith('Infecte') else nom)
    fs = index.get(dossier, [])
    pre = {'Bras': {'bras': 'Bras_peau', 'gant': 'Bras_gant'}.get(mat)}.get(nom) or nom + '_' + mat
    for p in [pre] + ([nom, nom + '_base'] if seul else []):
        for s in suf:
            for h in ['_hd', '']:
                for e in ['.png', '.jpg']:
                    for f in fs:
                        if os.path.basename(f).lower() == (p + '_' + s + h + e).lower(): return f
    if seul:
        for s in suf:
            for f in fs:
                if ('_' + s) in os.path.basename(f) and 'billboard' not in f and os.path.basename(f).startswith(nom): return f
    return None

def un(g):
    nom = os.path.basename(g)[:-5]; d = os.path.join(sortie, nom); os.makedirs(d, exist_ok=True)
    G = json.load(open(g)); M = json.load(open(g[:-5] + '.mat.json'));
    if not M:
        M = [{'name': 'matiere'}]; G['materials'] = [{'name': 'matiere'}]
        for me in G['meshes']:
            for q in me['primitives']: q['material'] = 0
    shutil.copy(g[:-5] + '.bin', d); im, tx, manque = [], [], []
    def pose(img, n, ext):
        if max(img.size) > MAX: img.thumbnail((MAX, MAX), Image.LANCZOS)
        img.save(os.path.join(d, n + ext), **({'quality': 93} if ext == '.jpg' else {})); im.append({'uri': n + ext}); tx.append({'source': len(im) - 1, 'sampler': 0}); return {'index': len(tx) - 1}
    for m, j in zip(G.get('materials', []), M):
        seul = len(M) == 1; p = {'metallicFactor': 0.0, 'roughnessFactor': 0.8}; m['pbrMetallicRoughness'] = p; k = nom + '_' + m['name']
        b = trouve(nom, m['name'], 'base', seul)
        if b:
            i = Image.open(b); a = i.mode in ('RGBA', 'LA', 'P') and i.convert('RGBA').getchannel('A').getextrema()[0] < 128 and ('Vegetation' in b or 'shrub' in b or 'plant' in b)
            p['baseColorTexture'] = pose(i.convert('RGBA' if a else 'RGB'), k + '_base', '.png' if a else '.jpg')
            if a: m['alphaMode'] = 'MASK'; m['alphaCutoff'] = 0.4; m['doubleSided'] = True
        else: manque.append(m['name'])
        n = trouve(nom, m['name'], 'normale', seul)
        if n: m['normalTexture'] = pose(Image.open(n).convert('RGB'), k + '_normal', '.jpg' if os.path.getsize(n) > 3e6 else '.png')
        q = trouve(nom, m['name'], 'masque', seul)
        if q:
            r, v, _, a = Image.open(q).convert('RGBA').split(); o = Image.merge('RGB', (v, a.point(lambda x: 255 - x), r)); t = pose(o, k + '_orm', '.jpg'); p['metallicRoughnessTexture'] = t; m['occlusionTexture'] = t; p['metallicFactor'] = 1.0; p['roughnessFactor'] = 1.0
    if im: G['images'], G['textures'], G['samplers'] = im, tx, [{'magFilter': 9729, 'minFilter': 9987, 'wrapS': 10497, 'wrapT': 10497}]
    json.dump(G, open(os.path.join(d, nom + '.gltf'), 'w')); return nom, manque
with ProcessPoolExecutor(4) as x:
    for n, m in x.map(un, sorted(glob.glob(brut + '/*.gltf'))):
        if m: print('sans texture', n, m)
