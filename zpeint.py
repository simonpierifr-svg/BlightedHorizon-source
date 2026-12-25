"""Zombies peints par-dessus le gabarit du squelette (SDXL image vers image), en local.
python zpeint.py corps <n>            -> c_<nom>_<g>.png
python zpeint.py detail c_nom_g ...   -> d_<nom>_<g>.png : 2x plus grand, visage et mains repris de près"""
import os, sys, time
R = r"C:\Users\yoyo_\IA-3D"; S = os.path.join(R, "zombies"); G = r"C:\Users\yoyo_\Downloads\BlightedHorizon-essai-code\zinit"
os.environ.update(HF_HOME=os.path.join(R, "images", "modeles"), HF_HUB_DISABLE_TELEMETRY="1", HF_HUB_OFFLINE="1", PYTHONUTF8="1")
log = open(os.path.join(S, "zpeint.txt"), "a", encoding="utf-8")
def dire(*a): log.write(time.strftime("%H:%M:%S ") + " ".join(map(str, a)) + "\n"); log.flush()
f0 = os.path.join(S, "images.log")
while os.path.exists(f0) and "IMAGES_FINIES" not in open(f0, encoding="utf-8", errors="ignore").read() and time.time() - os.path.getmtime(f0) < 240: time.sleep(5)
import numpy as np, torch
from PIL import Image, ImageFilter
from diffusers import StableDiffusionXLImg2ImgPipeline
Z = {
 "rodeur": ("zombie old man, grey rotten skin, sunken eyes, thin grey hair, dirty torn blue work shirt untucked, brown stained trousers, worn leather shoes", "zombie old man face, thin grey hair"),
 "femme": ("zombie woman, pale grey rotten skin, dark tied hair, dirty torn grey wool sweater, faded blue jeans, dirty sneakers", "zombie woman face, dark messy tied hair"),
 "soldat": ("zombie soldier, pale rotten skin, bald wounded head, torn muddy olive army uniform, tactical vest with pouches, black combat boots", "bald zombie soldier face with deep wounds"),
 "hazmat": ("zombie wearing dirty torn yellow hazmat suit with hood, black rubber gas mask, black rubber gloves, black rubber boots", "person in dirty yellow hazmat hood wearing black rubber gas mask with round glass lenses"),
 "ouvrier": ("zombie construction worker, grey rotten skin, short dark beard, dirty orange high visibility vest, torn dark hoodie sleeves, cargo trousers, work boots", "zombie man face, short dark beard, dark hair"),
 "ecorche": ("emaciated zombie man, bare chest, visible ribs, peeling grey skin, dark red flesh wounds, bald, torn dark trousers, bare feet", "emaciated bald zombie face, peeling grey skin, exposed teeth"),
}
FIN = ", dried blood, full body, A-pose, photorealistic film makeup, natural muted colors, plain grey studio background"
NON = "cropped, cartoon, drawing, 3d render, plastic, doll, smooth skin, extra limbs, extra fingers, text, watermark, weapon, nude, strong shadow, blurry"
p = StableDiffusionXLImg2ImgPipeline.from_pretrained("stabilityai/stable-diffusion-xl-base-1.0", torch_dtype=torch.float16, variant="fp16", use_safetensors=True)
p.enable_model_cpu_offload(); p.vae.enable_slicing(); p.vae.enable_tiling(); p.set_progress_bar_config(disable=True)
def go(im, pr, st, g, n=34, cfg=6.5): return p(prompt=pr, negative_prompt=NON, image=im, strength=st, num_inference_steps=n, guidance_scale=cfg, generator=torch.Generator("cpu").manual_seed(g)).images[0]
def reprise(A, boite, pr, st, g):
    x0, y0, x1, y1 = boite; c = A.crop(boite).resize((1024, 1024), Image.LANCZOS); d = go(c, pr, st, g, 40).resize((x1 - x0, y1 - y0), Image.LANCZOS)
    b = int((x1 - x0) * .1); m = Image.new("L", d.size, 0); m.paste(255, (b, b, d.width - b, d.height - b)); A.paste(d, (x0, y0), m.filter(ImageFilter.GaussianBlur(b * .45)))
if sys.argv[1] == "corps":
    N = int(sys.argv[2])
    for n, (t, _) in Z.items():
        im = Image.open(os.path.join(G, f"i_{n}.png")).convert("RGB")
        im = Image.fromarray(np.clip(np.asarray(im, np.float32) + np.random.default_rng(1).normal(0, 9, (im.height, im.width, 1)), 0, 255).astype(np.uint8))
        for g in range(N):
            f = os.path.join(S, f"c_{n}_{g}.png")
            if os.path.exists(f): continue
            go(im, "full body photo of a " + t + FIN, (.70, .78, .84)[g % 3], 40 + g).save(f); dire("corps", n, g)
        pl = Image.new("RGB", (416 * N, 608))
        for g in range(N): pl.paste(Image.open(os.path.join(S, f"c_{n}_{g}.png")).resize((416, 608)), (416 * g, 0))
        pl.save(os.path.join(S, f"p_{n}.jpg"), quality=88)
    dire("CORPS_FINI")
else:
    for a in sys.argv[2:]:
        n = a.split("_")[1]; A = Image.open(os.path.join(S, a + ".png")).convert("RGB").resize((1664, 2432), Image.LANCZOS)
        w, h = A.size; cx = w // 2
        reprise(A, (cx - 330, 640, cx + 330, 1300), "close photo of the torso of a " + Z[n][0] + ", detailed fabric, dried blood, photorealistic", .32, 3)
        reprise(A, (cx - 330, 1180, cx + 330, 1840), "close photo of dirty stained trousers, detailed fabric folds, photorealistic", .30, 4)
        reprise(A, (cx - 360, 1740, cx + 360, 2432), "close photo of trousers and worn dirty footwear, photorealistic", .30, 5)
        reprise(A, (cx - 210, 40, cx + 210, 460), "close-up portrait photo of a " + Z[n][1] + ", looking at camera, front view, cloudy dead eyes, wounds, dried blood, photorealistic film makeup, sharp skin pores", .48, 6)
        A.save(os.path.join(S, a.replace("c_", "d_", 1) + ".png")); dire("detail", a)
    dire("DETAIL_FINI")
