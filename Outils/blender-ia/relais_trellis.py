"""Relais local : fait marcher l'option « Hunyuan3D, Local API » du module Blender avec TRELLIS.2.
Blender -> 127.0.0.1:8081/generate (image) -> TRELLIS.2 sur 127.0.0.1:7960 -> objet GLB rendu à Blender.
Usage : python relais_trellis.py [--port 8081] [--trellis http://127.0.0.1:7960] [--resolution 1024]"""
import argparse, base64, io, json, threading, urllib.error, urllib.parse, urllib.request
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer

from PIL import Image

MAX_OCTETS = 40 * 1024 * 1024
verrou = threading.Lock()


def resolution(octree, defaut):
    # le module envoie 256 par défaut : on garde alors le réglage du relais
    return defaut if octree <= 256 else 1024 if octree <= 384 else 1536


def fond(image64):
    # image déjà détourée : on garde sa transparence ; sinon le fond uni devient transparent
    im = Image.open(io.BytesIO(base64.b64decode(image64.split("base64,")[-1])))
    if im.mode == "P" or "transparency" in im.info:
        im = im.convert("RGBA")
    return "" if "A" in im.getbands() and im.getchannel("A").getextrema()[0] < 255 else "auto"


def generer(base, d, defaut):
    if not d.get("image"):
        raise ValueError("Il faut une image : TRELLIS.2 ne sait pas partir d'un texte seul.")
    champs = {
        "image_base64": d["image"],
        "resolution": resolution(int(d.get("octree_resolution") or 0), defaut),
        "guidance_scale": min(10.0, max(1.0, float(d.get("guidance_scale") or 7.5))),
        "num_inference_steps": 12,          # réglage prévu pour TRELLIS.2, pas celui de Hunyuan3D
        "mesh_simplify": 100,               # en milliers de faces
        "texture_size": 2048,
        "chroma_key": fond(d["image"]),     # sans le modèle de détourage non commercial
    }
    corps = urllib.parse.urlencode(champs).encode()
    with urllib.request.urlopen(urllib.request.Request(base + "/generate_no_preview", corps), timeout=580) as r:
        rep = json.load(r)
    if rep.get("status") != "COMPLETE":
        raise RuntimeError(rep.get("message") or "génération échouée")
    with urllib.request.urlopen(base + "/download/model", timeout=60) as r:
        glb = r.read()
    if glb[:4] != b"glTF":
        raise RuntimeError("le générateur n'a pas rendu un fichier GLB")
    return glb


def serveur(port, base, defaut):
    class Relais(BaseHTTPRequestHandler):
        def repond(self, code, corps, genre):
            self.send_response(code)
            self.send_header("Content-Type", genre)
            self.send_header("Content-Length", str(len(corps)))
            self.end_headers()
            self.wfile.write(corps)

        def do_POST(self):
            n = int(self.headers.get("Content-Length") or 0)
            # JSON exigé : une page web ouverte dans le navigateur ne peut pas l'envoyer sans autorisation
            if self.path != "/generate" or "application/json" not in (self.headers.get("Content-Type") or ""):
                return self.repond(404, b"POST /generate en JSON uniquement", "text/plain")
            if not 0 < n <= MAX_OCTETS:
                return self.repond(413, b"image absente ou trop grosse", "text/plain")
            if not verrou.acquire(blocking=False):
                return self.repond(503, "un objet est déjà en cours".encode(), "text/plain; charset=utf-8")
            try:
                self.repond(200, generer(base, json.loads(self.rfile.read(n)), defaut), "model/gltf-binary")
            except urllib.error.HTTPError as e:
                self.repond(502, e.read()[:2000], "text/plain; charset=utf-8")
            except (urllib.error.URLError, OSError) as e:
                self.repond(502, f"TRELLIS.2 ne répond pas : {e}".encode(), "text/plain; charset=utf-8")
            except (ValueError, RuntimeError) as e:
                self.repond(400, str(e).encode(), "text/plain; charset=utf-8")
            finally:
                verrou.release()

    return ThreadingHTTPServer(("127.0.0.1", port), Relais)


if __name__ == "__main__":
    p = argparse.ArgumentParser()
    p.add_argument("--port", type=int, default=8081)
    p.add_argument("--trellis", default="http://127.0.0.1:7960")
    p.add_argument("--resolution", type=int, default=1024, choices=(512, 1024, 1536))
    a = p.parse_args()
    print(f"Relais prêt sur http://127.0.0.1:{a.port} -> {a.trellis}", flush=True)
    serveur(a.port, a.trellis.rstrip("/"), a.resolution).serve_forever()
