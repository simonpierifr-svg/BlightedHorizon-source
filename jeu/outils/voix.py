"""Outil : fabrique les voix françaises du jeu (sons/voix/fr). Ne sert pas au jeu lui-même.
Modèle : Qwen3-TTS (Apache 2.0). Les voix de référence sont inventées par le modèle à partir d'une description ; aucune personne réelle n'est imitée.
usage : voix.py <dossier de travail> <modèle Base> <modèle whisper> [fichiers,à,refaire]
dossier de travail : rep.json (repliques.gd), choix.json {qui: [fichier de référence, texte de référence]}"""
import json,os,re,subprocess,sys,time
import numpy as np,soundfile as sf,torch
from scipy.signal import resample_poly
from difflib import SequenceMatcher
from num2words import num2words
W,BASE,ASR=sys.argv[1:4]; ICI=os.path.join(os.path.dirname(__file__),'../../sons/voix/fr/')
def propre(t):
    t=t.replace('S. Varenne','Sacha Varenne').replace('\n\n','\n').replace('« ','').replace(' »','').replace('«','').replace('»','')
    t=re.sub(r'\d+',lambda m:num2words(int(m[0]),lang='fr'),t); return re.sub(r'\s*\n\s*','\n',t).strip().lstrip('… ')
def morceaux(x):
    """[(qui, texte)] : une même ligne peut passer du récit à une parole"""
    t=x['texte']
    if t.startswith('Jour 43'): return [('narration','Jour quarante-trois. Canal trois.'),('sacha','Ici Sacha Varenne. Qui m\'entend ?')]
    m=re.match(r'^[^«»]{3,30} : « (.+) »$',t,re.S)
    if m and x['effet'] in('radio','onde'): t=m[1]
    return [(x['qui'],p) for p in propre(t).split('\n') if p]
def mots(t): return re.sub(r'[^a-zàâäéèêëîïôöùûüçœ ]',' ',propre(t).lower().replace("'",' ').replace('’',' ').replace('-',' ')).split()
def coupe(w,sr):
    e=np.abs(w); k=int(sr*.02); n=len(e)//k; r=np.sqrt((w[:n*k].reshape(n,k)**2).mean(1)); ou=np.where(r>max(r.max()*.02,1e-4))[0]
    a=max(0,ou[0]*k-int(sr*.04)); b=min(len(w),ou[-1]*k+int(sr*.16)); w=w[a:b].copy(); f=int(sr*.012); w[:f]*=np.linspace(0,1,f); w[-f*4:]*=np.linspace(1,0,f*4); return w
SOUFFLE="anoisesrc=color=pink:amplitude=%s:sample_rate=44100"
EFFETS={'':"highpass=f=70,loudnorm=I=-19:TP=-2:LRA=7",
 'radio':"highpass=f=380,lowpass=f=3100,acompressor=threshold=-26dB:ratio=5:attack=4:release=90:makeup=3,acrusher=bits=9:mode=log:mix=0.25,lowpass=f=3400,loudnorm=I=-19:TP=-2:LRA=5",
 'onde':"highpass=f=420,lowpass=f=2600,acompressor=threshold=-26dB:ratio=5:attack=4:release=90,tremolo=f=0.4:d=0.35,acrusher=bits=8:mode=log:mix=0.3,lowpass=f=2900,loudnorm=I=-20:TP=-2:LRA=6",
 'bande':"highpass=f=170,lowpass=f=5200,vibrato=f=0.8:d=0.035,loudnorm=I=-19:TP=-2:LRA=7"}
BRUIT={'radio':.022,'onde':.045,'bande':.010}
def effet(src,dst,e):
    c=['ffmpeg','-v','error','-y','-i',src]
    if e: c+=['-f','lavfi','-i',SOUFFLE%BRUIT[e],'-filter_complex',f"[0]aresample=44100,{EFFETS[e]},aresample=44100,apad=pad_dur=0.15[v];[1]highpass=f=500,lowpass=f=4000[b];[v][b]amix=inputs=2:duration=first:normalize=0[o]",'-map','[o]']
    else: c+=['-af','aresample=44100,'+EFFETS[e]]
    subprocess.run(c+['-ar','44100','-ac','1','-c:a','libvorbis','-q:a','4',dst],check=True)
if __name__=='__main__':
    from qwen_tts import Qwen3TTSModel; from faster_whisper import WhisperModel
    torch.set_num_threads(4); rep=json.load(open(W+'/rep.json')); choix=json.load(open(W+'/choix.json')); os.makedirs(ICI,exist_ok=True); os.makedirs(W+'/brut',exist_ok=True)
    f=W+'/notes.json'; notes=json.load(open(f)) if os.path.exists(f) else {}
    if len(sys.argv)>4:
        for k in sys.argv[4].split(','): notes.pop(k,None)
    m=Qwen3TTSModel.from_pretrained(BASE,device_map='cpu',dtype=torch.bfloat16); asr=WhisperModel(ASR,device='cpu',compute_type='int8',cpu_threads=4); inv={}
    for x in rep:
        nom=x['fichier']
        if nom in notes and notes[nom]['texte']==x['texte'] and os.path.exists(ICI+nom): continue
        t0=time.time(); bouts=[]; score=1.
        for i,(q,t) in enumerate(morceaux(x)):
            if q not in inv: inv[q]=m.create_voice_clone_prompt(ref_audio=choix[q][0],ref_text=choix[q][1])
            best=(-1,None)
            for essai in range(4):
                torch.manual_seed(essai*31+len(nom)+i+(1000 if len(sys.argv)>4 else 0)); w,sr=m.generate_voice_clone(text=t,language='French',voice_clone_prompt=inv[q],max_new_tokens=int(60+len(t)*2.2))
                w=coupe(np.asarray(w[0],dtype=np.float32),sr)
                lu=' '.join(s.text for s in asr.transcribe(resample_poly(w,16000,sr).astype('f4'),language='fr',beam_size=3)[0]); s=SequenceMatcher(None,''.join(mots(t)),''.join(mots(lu))).ratio()
                deb=len(t)/(len(w)/sr)                       # lettres par seconde : ni traînant, ni avalé
                if not 7<deb<22: s-=.2
                if s>best[0]: best=(s,w,lu)
                if s>=.93: break
            bouts+=[best[1],np.zeros(int(sr*.42),np.float32)]; score=min(score,best[0]); dernier=best[2]
        w=np.concatenate(bouts[:-1]); b=W+'/brut/'+nom[:-4]+'.wav'; sf.write(b,w,sr)
        effet(b,ICI+nom,x['effet']); notes[nom]={'texte':x['texte'],'qui':x['qui'],'score':round(score,3),'duree':round(len(w)/sr,2),'entendu':dernier}; json.dump(notes,open(f,'w'),ensure_ascii=False,indent=1)
        print(len(notes),'/',len(rep),x['qui'],notes[nom]['duree'],'s',notes[nom]['score'],round(time.time()-t0),'s',x['texte'][:50].replace('\n',' '),flush=True)
