"""Voix et musiques de l'histoire. usage : voix.py <Resources/Histoire> <modèle siwis .onnx>
Voix : synthèse Piper, modèle fr siwis (corpus SIWIS, CC BY 4.0). Musiques : composées ici."""
import sys, os, json, wave, subprocess, re
import numpy as np
D, MOD = sys.argv[1:3]
from piper import PiperVoice, SynthesisConfig
v = PiperVoice.load(MOD); os.makedirs(D + "/voix", exist_ok=True)
H = json.load(open(D + "/histoire.json", encoding="utf-8"))
def ogg(p, x, sr, filtre):
    t = p + ".wav"
    x = np.clip(x, -1, 1)
    with wave.open(t, "wb") as w: w.setnchannels(1 if x.ndim == 1 else 2); w.setsampwidth(2); w.setframerate(sr); w.writeframes((x * 32000).astype("<i2").tobytes())
    subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-i", t, "-af", filtre, "-ar", "44100", "-c:a", "libvorbis", "-q:a", "5", p + ".ogg"], check=True); os.remove(t)
# bande magnétique : bande passante réduite, léger écho de pièce, compression
BANDE = "asetrate=22050*0.97,aresample=44100,atempo=1.0,highpass=f=170,lowpass=f=7800,acompressor=threshold=-20dB:ratio=3:attack=8:release=120,aecho=0.8:0.35:38|61:0.1|0.06,loudnorm=I=-17:TP=-1.5"
for s in H["scenes"]:
    for i, p in enumerate(s["plans"]):
        t = p["texte"].replace("…", "...")
        morceaux = []
        for ph in re.split(r"(?<=[.?!:])\s+", t):
            a = np.concatenate([c.audio_float_array for c in v.synthesize(ph, SynthesisConfig(length_scale=1.16, noise_scale=.6, noise_w_scale=.75))])
            morceaux += [a, np.zeros(int(22050 * (.42 if ph[-1] in ".?!" else .25)), "f4")]
        x = np.concatenate([np.zeros(3300, "f4")] + morceaux)
        rng = np.random.default_rng(i); x = x + rng.normal(0, .0009, len(x)).astype("f4")    # souffle de la bande
        ogg(f"{D}/voix/{s['id']}_{i}", x * .9, 22050, BANDE)
# --- musiques
SR = 44100
def salle(x, d=3.2, seed=1):
    r = np.random.default_rng(seed); n = int(SR * d); ir = r.normal(0, 1, (n, 2)) * np.exp(-np.linspace(0, 6.5, n))[:, None]
    ir = np.cumsum(ir, 0) * .02 + ir * .3; ir -= ir.mean(0); ir /= np.sqrt((ir ** 2).sum(0))
    N = 1 << int(np.ceil(np.log2(len(x) + n))); F = np.fft.rfft
    return np.stack([np.fft.irfft(F(x[:, c], N) * F(ir[:, c], N), N)[:len(x)] for c in (0, 1)], 1)
def hz(m): return 440 * 2 ** ((m - 69) / 12)
def piano(m, d=7., v=1.):
    t = np.arange(int(SR * d)) / SR; f = hz(m); o = 0
    for k in range(1, 9):
        fk = f * k * np.sqrt(1 + .0004 * k * k)
        if fk < 9000: o = o + np.sin(2 * np.pi * fk * t + k) * np.exp(-t * (.55 + .33 * k) * (f / 260) ** .4) / k ** 1.7
    return o * np.minimum(1, t / .006) * np.minimum(1, (d - t) / .4) * v * .3
def nappe(notes, d, v=1., seed=0):
    t = np.arange(int(SR * d)) / SR; r = np.random.default_rng(seed); o = np.zeros((len(t), 2))
    for m in notes:
        for _ in range(5):
            f = hz(m) * 2 ** (r.normal(0, .055) / 12); g = r.uniform(.25, .75); lfo = 1 + .25 * np.sin(2 * np.pi * r.uniform(.04, .15) * t + r.uniform(0, 6))
            s = sum(np.sin(2 * np.pi * f * k * t + r.uniform(0, 6)) / k ** 2.1 for k in range(1, 6)) * lfo
            o[:, 0] += s * g; o[:, 1] += s * (1 - g)
    e = np.minimum(1, t / (d * .35)) * np.minimum(1, (d - t) / (d * .35)); return o * e[:, None] * v * .03
def morceau(nom, accords, melodie, duree, grave):
    x = np.zeros((int(SR * (duree + 4)), 2))
    def poser(a, t0, pan=.5):
        i = int(t0 * SR); a = a if a.ndim == 2 else np.stack([a * (1 - pan), a * pan], 1) * 1.4
        n = min(len(a), len(x) - i)
        if n > 0: x[i:i + n] += a[:n]
    for i, (t0, d, n) in enumerate(accords): poser(nappe(n, d, seed=i), t0); poser(nappe([n[0] - 12], d, grave, seed=50 + i), t0)
    for k, (t0, m, vel) in enumerate(melodie): poser(piano(m, v=vel), t0, .35 + .3 * ((k * 7) % 5) / 4)
    # battement sourd et vent
    r = np.random.default_rng(3); b = r.normal(0, 1, len(x)); B = np.fft.rfft(b); f = np.fft.rfftfreq(len(x), 1 / SR); b = np.fft.irfft(B * np.exp(-((np.log(np.maximum(f, 1)) - np.log(320)) / .5) ** 2), len(x))
    t = np.arange(len(x)) / SR; x += (b / np.abs(b).max() * .1 * (1 + .6 * np.sin(2 * np.pi * t / 11)))[:, None]
    x = x * .75 + salle(x) * .55; x *= (np.minimum(1, t / 2.5) * np.clip((duree + 4 - t) / 5, 0, 1))[:, None]
    x /= np.abs(x).max() * 1.08; ogg(f"{D}/{nom}", x, SR, "loudnorm=I=-20:TP=-1.5")
# ré mineur, lent : quatre notes qui descendent, jamais résolues
AC = [[38, 50, 57, 65], [34, 50, 58, 65], [31, 50, 55, 62], [33, 49, 57, 64]]
mel = [(0, 74), (3.1, 72), (6.0, 69), (9.4, 65), (12, 70), (15.2, 69), (18, 65), (21.5, 62), (24, 67), (27, 65), (30.2, 62), (33.4, 58), (36, 69), (39, 67), (42, 64), (45.3, 61)]
morceau("theme_ouverture", [(i * 11.6, 16, AC[i % 4]) for i in range(7)], [(4 + t * 1.0, m, .8) for t, m in mel] + [(54 + t * .9, m - 12, .55) for t, m in mel[:8]], 82, 1.7)
AF = [[34, 53, 58, 62], [41, 53, 57, 60], [43, 50, 58, 62], [39, 51, 58, 67]]
mf = [(0, 65), (2, 70), (4, 74), (7.5, 72), (10, 69), (12, 72), (14.5, 77), (18.5, 74), (21, 70), (23, 74), (25.4, 79), (29, 77), (32, 75), (34.5, 74), (37.5, 70), (41, 70), (44, 74), (47, 82)]
morceau("theme_fin", [(i * 10.6, 15, AF[i % 4]) for i in range(6)], [(3 + t, m, .85) for t, m in mf] + [(3 + t, m - 24, .5) for t, m in mf[::3]], 66, 1.2)
