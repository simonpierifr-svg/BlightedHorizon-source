import base64, json, sys, threading, urllib.error, urllib.parse, urllib.request
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
sys.path.insert(0, sys.argv[1]); import relais_trellis as R
recu = {}
class Faux(BaseHTTPRequestHandler):
    def log_message(self, *a): pass
    def sortie(self, b): self.send_response(200); self.send_header("Content-Length", str(len(b))); self.end_headers(); self.wfile.write(b)
    def do_POST(self):
        recu.update(urllib.parse.parse_qsl(self.rfile.read(int(self.headers["Content-Length"])).decode())); recu["chemin"] = self.path
        self.sortie(json.dumps({"status": recu.get("force", "COMPLETE"), "progress": 100, "message": "ok"}).encode())
    def do_GET(self): self.sortie(b"glTF" + b"\0" * 50)
f = ThreadingHTTPServer(("127.0.0.1", 0), Faux); threading.Thread(target=f.serve_forever, daemon=True).start()
def relais(base):
    r = R.serveur(0, base, 1024); r.RequestHandlerClass.log_message = lambda *a: None
    threading.Thread(target=r.serve_forever, daemon=True).start(); return f"http://127.0.0.1:{r.server_port}"
u = relais(f"http://127.0.0.1:{f.server_port}")
def appel(u, d, genre="application/json", chemin="/generate"):
    try:
        with urllib.request.urlopen(urllib.request.Request(u + chemin, json.dumps(d).encode(), {"Content-Type": genre})) as r: return r.status, r.read()
    except urllib.error.HTTPError as e: return e.code, e.read()
import io; from PIL import Image
def png(mode, coul, trou=False):
    im = Image.new(mode, (64, 64), coul)
    if trou: im.putpixel((0, 0), (0, 0, 0, 0))
    b = io.BytesIO(); im.save(b, "PNG"); return base64.b64encode(b.getvalue()).decode()
img = png("RGB", (200, 200, 200))
c, b = appel(u, {"octree_resolution": 256, "num_inference_steps": 20, "guidance_scale": 5.5, "texture": True, "image": img})
assert c == 200 and b[:4] == b"glTF", (c, b); assert recu["image_base64"] == img and recu["resolution"] == "1024" and recu["guidance_scale"] == "5.5" and recu["chemin"] == "/generate_no_preview", recu
assert appel(u, {"text": "une hache"})[0] == 400
assert appel(u, {"image": img}, "text/plain")[0] == 404 and appel(u, {"image": img}, chemin="/x")[0] == 404
assert appel(relais("http://127.0.0.1:9"), {"image": img})[0] == 502
assert appel(u, {"image": img, "octree_resolution": 512})[0] == 200 and recu["resolution"] == "1536"
assert recu["chroma_key"] == "auto"
recu.clear(); assert appel(u, {"image": png("RGBA", (9, 9, 9, 255), True)})[0] == 200 and not recu.get("chroma_key"), recu
recu.clear(); assert appel(u, {"image": png("RGBA", (9, 9, 9, 255))})[0] == 200 and recu["chroma_key"] == "auto"
assert appel(u, {"image": "AAAA"})[0] in (400, 502)
print("relais : 9 contrôles passés (faux générateur)")
